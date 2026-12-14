using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameAtlas.Infrastructure.Igdb;
using GameAtlas.Models;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // Archive 화면. 조회한 게임의 스크린샷·아트워크 갤러리를 종류별로 보인다
    public sealed class ArchivePresenter : IDisposable
    {
        private const int MaxRecent = 12;

        private readonly GameAtlasUI _ui;
        private readonly VisualElement _grid;
        private readonly ScrollView _scroll;
        private readonly VisualElement _gameBar;
        private readonly VisualElement _thumb;
        private readonly Label _name;
        private readonly DropdownField _recentDropdown;
        private readonly List<(MediaKind? Kind, Button Button)> _tabs = new List<(MediaKind?, Button)>();
        private readonly UiState _state;
        private readonly List<GameDetail> _recent = new List<GameDetail>();

        private GameDetail _game;
        private MediaKind? _filter;
        private CancellationTokenSource _cts;
        private int _version;

        public ArchivePresenter(VisualElement root, GameAtlasUI ui)
        {
            _ui = ui;

            // 요소를 찾는다
            _grid = root.Q("archive-grid");
            _scroll = root.Q<ScrollView>("archive-scroll");
            _gameBar = root.Q("archive-game");
            _thumb = root.Q("archive-thumb");
            _name = root.Q<Label>("archive-name");
            _recentDropdown = root.Q<DropdownField>("archive-recent");
            _state = new UiState(root, "archive", "archive-go-explore");

            // 탭과 버튼을 연결한다
            _tabs.Add((null, root.Q<Button>("archive-tab-all")));
            _tabs.Add((MediaKind.Screenshot, root.Q<Button>("archive-tab-screenshot")));
            _tabs.Add((MediaKind.Artwork, root.Q<Button>("archive-tab-artwork")));
            foreach ((MediaKind? kind, Button button) in _tabs)
            {
                button.clicked += () => SetFilter(kind);
            }

            root.Q<Button>("archive-open-detail").clicked += () =>
            {
                if (_game != null)
                {
                    _ui.OpenDetail(_game.Id);
                }
            };
            root.Q<Button>("archive-go-explore").clicked += _ui.OpenExplore;
            _recentDropdown.RegisterValueChangedCallback(_ => OnRecentChanged());
            UpdateTabs();
            RefreshRecentChoices();
        }

        // 상세에서 본 게임을 최근 목록에 넣는다
        public void Remember(GameDetail detail)
        {
            _recent.RemoveAll(g => g.Id == detail.Id);
            _recent.Insert(0, detail);
            if (_recent.Count > MaxRecent)
            {
                _recent.RemoveAt(_recent.Count - 1);
            }

            RefreshRecentChoices();
        }

        // 게임 ID의 갤러리를 보인다. 0이면 지금 게임을 그대로 보인다
        public void Show(long gameId)
        {
            GameAtlasUI.Run(ShowAsync(gameId));
        }

        public void Dispose()
        {
            _cts?.Cancel();
        }

        private async UniTask ShowAsync(long gameId)
        {
            // 이전 로딩을 취소한다
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;
            int version = ++_version;

            // 보여 줄 게임을 정한다
            if (gameId <= 0)
            {
                gameId = _game?.Id ?? _recent.FirstOrDefault()?.Id ?? 0;
            }

            if (gameId <= 0)
            {
                _game = null;
                _grid.Clear();
                _gameBar.style.display = DisplayStyle.None;
                _state.Empty("선택한 게임이 없습니다", "Explore에서 게임을 고른 뒤 상세 화면의 \"아카이브에서 보기\"를 누르세요.", true);
                return;
            }

            // 상세 정보를 받는다(캐시에 있으면 바로 온다)
            _grid.Clear();
            _state.Loading();
            try
            {
                GameDetail detail = await _ui.Services.Catalog.GetDetailAsync(gameId, token);
                if (version != _version)
                {
                    return;
                }

                if (detail == null)
                {
                    _state.Empty("게임을 찾을 수 없습니다", "", true);
                    return;
                }

                _game = detail;
                Remember(detail);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                if (version == _version)
                {
                    _state.Error(exception.Message, false);
                }

                return;
            }

            // 게임 정보 줄과 갤러리를 그린다
            _gameBar.style.display = DisplayStyle.Flex;
            _name.text = _game.Name;
            UiImage.Bind(_thumb, _ui.Services.Images, _game.CoverImageId, IgdbImage.CoverBig, token);
            _recentDropdown.SetValueWithoutNotify(RecentLabel(_game));
            Render(token);
        }

        // 고른 종류에 맞는 이미지 타일을 그린다
        private void Render(CancellationToken token)
        {
            _grid.Clear();
            _scroll.scrollOffset = Vector2.zero;
            if (_game == null)
            {
                return;
            }

            // 종류 필터를 적용한다
            List<MediaAsset> media = _game.Screenshots.Concat(_game.Artworks)
                .Where(m => _filter == null || m.Kind == _filter)
                .ToList();
            _tabs[0].Button.text = $"전체 {_game.Screenshots.Count + _game.Artworks.Count}";
            _tabs[1].Button.text = $"스크린샷 {_game.Screenshots.Count}";
            _tabs[2].Button.text = $"아트워크 {_game.Artworks.Count}";

            foreach (MediaAsset asset in media)
            {
                _grid.Add(ImageTileFactory.Create(_ui, asset, media, _game.Url, token));
            }

            if (media.Count == 0)
            {
                string kind = _filter == null ? "스크린샷과 아트워크" : ImageTileFactory.KindLabel(_filter.Value);
                _state.Empty("이미지가 없습니다", $"IGDB에 이 게임의 {kind}가 등록되어 있지 않습니다.");
            }
            else
            {
                _state.Hide();
            }

            _ui.SetStatus($"{_game.Name} · 이미지 {media.Count}장{(_ui.Services.Catalog.UseMock ? " (MOCK)" : "")}");
        }

        // 종류 탭을 바꾼다
        private void SetFilter(MediaKind? kind)
        {
            _filter = kind;
            UpdateTabs();
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            Render(_cts.Token);
        }

        private void UpdateTabs()
        {
            foreach ((MediaKind? kind, Button button) in _tabs)
            {
                button.EnableInClassList("selected", kind == _filter);
            }
        }

        // 최근 본 게임 드롭다운에서 고르면 그 게임으로 바꾼다
        private void OnRecentChanged()
        {
            int index = _recentDropdown.index;
            if (index >= 0 && index < _recent.Count && _recent[index].Id != _game?.Id)
            {
                Show(_recent[index].Id);
            }
        }

        private void RefreshRecentChoices()
        {
            _recentDropdown.choices = _recent.Select(RecentLabel).ToList();
            _recentDropdown.SetValueWithoutNotify(_game != null ? RecentLabel(_game) : "최근 본 게임");
        }

        private static string RecentLabel(GameDetail game)
        {
            return $"{game.Name}  #{game.Id}";
        }
    }
}
