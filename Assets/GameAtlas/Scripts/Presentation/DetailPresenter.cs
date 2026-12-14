using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameAtlas.Features.Workspace;
using GameAtlas.Infrastructure.Igdb;
using GameAtlas.Models;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // 게임 상세 화면. 메타데이터, 이미지 미리보기, 유사 게임을 보이고 저장·Archive 이동을 맡는다
    public sealed class DetailPresenter : IDisposable
    {
        private const int MaxPreviewImages = 6;
        private const int MaxKeywords = 24;

        private readonly GameAtlasUI _ui;
        private readonly ScrollView _scroll;
        private readonly VisualElement _cover;
        private readonly Label _name;
        private readonly Label _sub;
        private readonly VisualElement _facts;
        private readonly Label _summary;
        private readonly Label _storylineTitle;
        private readonly Label _storyline;
        private readonly Label _shotsTitle;
        private readonly Label _artsTitle;
        private readonly VisualElement _shots;
        private readonly VisualElement _arts;
        private readonly VisualElement _similar;
        private readonly UiState _state;

        private CancellationTokenSource _cts;
        private long _gameId;
        private int _version;

        public DetailPresenter(VisualElement root, GameAtlasUI ui)
        {
            _ui = ui;

            // 요소를 찾는다
            _scroll = root.Q<ScrollView>("detail-scroll");
            _cover = root.Q("detail-cover");
            _name = root.Q<Label>("detail-name");
            _sub = root.Q<Label>("detail-sub");
            _facts = root.Q("detail-facts");
            _summary = root.Q<Label>("detail-summary");
            _storylineTitle = root.Q<Label>("detail-storyline-title");
            _storyline = root.Q<Label>("detail-storyline");
            _shotsTitle = root.Q<Label>("detail-shots-title");
            _artsTitle = root.Q<Label>("detail-arts-title");
            _shots = root.Q("detail-shots");
            _arts = root.Q("detail-arts");
            _similar = root.Q("detail-similar");
            _state = new UiState(root, "detail", "detail-retry");

            // 헤더 버튼과 다시 시도를 연결한다
            root.Q<Button>("detail-save").clicked += SaveGame;
            root.Q<Button>("detail-archive").clicked += () => _ui.OpenArchive(_gameId);
            root.Q<Button>("detail-open-igdb").clicked += OpenSource;
            root.Q<Button>("detail-retry").clicked += () => Show(_gameId);
        }

        public GameDetail Current { get; private set; }

        // 게임 상세를 불러와 그린다
        public void Show(long gameId)
        {
            _gameId = gameId;
            GameAtlasUI.Run(ShowAsync(gameId));
        }

        public void Dispose()
        {
            _cts?.Cancel();
        }

        private async UniTask ShowAsync(long gameId)
        {
            // 이전 요청과 이미지 로딩을 취소한다
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;
            int version = ++_version;
            if (Current == null || Current.Id != gameId)
            {
                _scroll.style.visibility = Visibility.Hidden;
                _state.Loading();
            }

            // 상세 정보를 받는다
            GameDetail detail;
            try
            {
                detail = await _ui.Services.Catalog.GetDetailAsync(gameId, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                if (version == _version)
                {
                    _state.Error(exception.Message);
                }

                return;
            }

            if (version != _version)
            {
                return;
            }

            if (detail == null)
            {
                _state.Empty("게임을 찾을 수 없습니다", $"ID {gameId}에 해당하는 게임이 없습니다.");
                return;
            }

            // 그리고 Archive가 쓸 수 있게 기억한다
            Current = detail;
            _ui.Archive.Remember(detail);
            Render(detail, token);
            _state.Hide();
            _scroll.style.visibility = Visibility.Visible;
            _scroll.scrollOffset = Vector2.zero;
            _ui.SetStatus($"{detail.Name} 상세 정보{(_ui.Services.Catalog.UseMock ? " (MOCK)" : "")}");
        }

        // 상세 화면 전체를 채운다
        private void Render(GameDetail detail, CancellationToken token)
        {
            // 제목과 부제목을 채운다
            UiImage.Bind(_cover, _ui.Services.Images, detail.CoverImageId, IgdbImage.CoverBig, token);
            _name.text = detail.Name;
            List<string> sub = new List<string>();
            sub.Add(detail.ReleaseDate.HasValue ? detail.ReleaseDate.Value.ToString("yyyy-MM-dd") + " 출시" : "출시일 정보 없음");
            if (detail.Rating.HasValue)
            {
                sub.Add($"평점 {detail.Rating.Value:0}/100");
            }

            sub.Add($"IGDB ID {detail.Id}");
            _sub.text = string.Join("  ·  ", sub);

            // 메타데이터 표를 채운다
            _facts.Clear();
            AddFact("장르", detail.Genres);
            AddFact("테마", detail.Themes);
            AddFact("카메라 시점", detail.PlayerPerspectives);
            AddFact("게임 모드", detail.GameModes);
            AddFact("플랫폼", detail.Platforms);
            AddFact("개발사", detail.Developers);
            AddFact("퍼블리셔", detail.Publishers);
            AddFact("게임 엔진", detail.GameEngines);
            AddFact("키워드", detail.Keywords.Take(MaxKeywords).ToList());

            // 설명과 스토리를 채운다
            _summary.text = string.IsNullOrWhiteSpace(detail.Summary) ? "설명 정보 없음" : detail.Summary;
            bool hasStory = !string.IsNullOrWhiteSpace(detail.Storyline);
            _storylineTitle.style.display = hasStory ? DisplayStyle.Flex : DisplayStyle.None;
            _storyline.style.display = hasStory ? DisplayStyle.Flex : DisplayStyle.None;
            _storyline.text = detail.Storyline ?? "";

            // 이미지 미리보기를 채운다
            List<MediaAsset> all = detail.Screenshots.Concat(detail.Artworks).ToList();
            _shotsTitle.text = $"스크린샷 ({detail.Screenshots.Count})";
            _artsTitle.text = $"아트워크 ({detail.Artworks.Count})";
            FillMedia(_shots, detail.Screenshots, all, token);
            FillMedia(_arts, detail.Artworks, all, token);

            // 유사 게임 카드를 채운다
            _similar.Clear();
            foreach (GameSummary game in detail.SimilarGames.Take(12))
            {
                _similar.Add(CreateSimilarCard(game, token));
            }

            if (detail.SimilarGames.Count == 0)
            {
                _similar.Add(EmptyLabel("유사 게임 정보 없음"));
            }
        }

        // 표에 한 줄을 넣는다. 값이 없으면 "정보 없음"을 보인다
        private void AddFact(string label, List<NamedItem> values)
        {
            VisualElement row = _ui.Templates.FactRow();
            row.Q<Label>("label").text = label;
            VisualElement value = row.Q("value");
            if (values.Count == 0)
            {
                value.Add(EmptyLabel("정보 없음", "fact-empty"));
            }

            foreach (NamedItem item in values)
            {
                Label chip = new Label(item.Name);
                chip.AddToClassList("chip");
                value.Add(chip);
            }

            _facts.Add(row);
        }

        // 이미지 타일을 채운다. 누르면 전체 이미지 목록 안에서 확대 보기를 연다
        private void FillMedia(VisualElement container, List<MediaAsset> media, List<MediaAsset> all, CancellationToken token)
        {
            container.Clear();
            foreach (MediaAsset asset in media.Take(MaxPreviewImages))
            {
                container.Add(ImageTileFactory.Create(_ui, asset, all, Current?.Url, token));
            }

            if (media.Count == 0)
            {
                container.Add(EmptyLabel("IGDB에 등록된 이미지가 없습니다"));
            }
            else if (media.Count > MaxPreviewImages)
            {
                Button more = new Button(() => _ui.OpenArchive(_gameId)) { text = $"Archive에서 {media.Count}장 모두 보기" };
                more.AddToClassList("button");
                more.style.alignSelf = Align.Center;
                container.Add(more);
            }
        }

        // 유사 게임 카드를 만든다
        private VisualElement CreateSimilarCard(GameSummary game, CancellationToken token)
        {
            VisualElement card = _ui.Templates.GameCard();
            card.Q<Label>("title").text = game.Name;
            card.Q<Label>("meta").text = game.ReleaseDate.HasValue ? game.ReleaseDate.Value.Year.ToString() : "정보 없음";
            UiImage.Bind(card.Q("cover"), _ui.Services.Images, game.CoverImageId, IgdbImage.CoverBig, token);
            long id = game.Id;
            card.RegisterCallback<ClickEvent>(_ => _ui.OpenDetail(id));
            return card;
        }

        // 게임 자체를 레퍼런스로 저장한다
        private void SaveGame()
        {
            if (Current == null)
            {
                return;
            }

            bool mock = _ui.Services.Catalog.UseMock;
            Reference draft = ReferenceFactory.ForGame(Current.Id, Current.Name, Current.CoverImageId, Current.Url, mock);
            _ui.SaveDialog.Open(draft, $"게임 · {Current.Name}");
        }

        // IGDB 원문 페이지를 브라우저로 연다
        private void OpenSource()
        {
            if (Current != null && !string.IsNullOrEmpty(Current.Url))
            {
                Application.OpenURL(Current.Url);
            }
            else
            {
                _ui.ShowToast("원문 주소가 없습니다");
            }
        }

        private static Label EmptyLabel(string text, string className = "state-text")
        {
            Label label = new Label(text);
            label.AddToClassList(className);
            return label;
        }
    }
}
