using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameAtlas.Features.Explore;
using GameAtlas.Infrastructure.Igdb;
using GameAtlas.Models;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // Explore 화면. 검색·필터·더 불러오기와 게임 카드 그리드를 맡는다
    public sealed class ExplorePresenter : IDisposable
    {
        private const int PageSize = 30;
        private const string AllLabel = "전체";

        private readonly GameAtlasUI _ui;
        private readonly GameCatalogService _catalog;
        private readonly TextField _searchField;
        private readonly VisualElement _grid;
        private readonly ScrollView _scroll;
        private readonly Button _moreButton;
        private readonly Label _info;
        private readonly UiState _state;
        private readonly DropdownField _genre;
        private readonly DropdownField _theme;
        private readonly DropdownField _platform;
        private readonly DropdownField _perspective;

        private FilterOptions _filters = new FilterOptions();
        private GameQuery _query = new GameQuery { Limit = PageSize };
        private CancellationTokenSource _searchCts;
        private CancellationTokenSource _imagesCts = new CancellationTokenSource();
        private int _requestVersion;
        private int _loadedCount;
        private bool _loaded;
        private bool _filtersLoaded;
        private bool _suppressFilterEvents;

        public ExplorePresenter(VisualElement root, GameAtlasUI ui)
        {
            _ui = ui;
            _catalog = ui.Services.Catalog;

            // 요소를 찾는다
            _searchField = root.Q<TextField>("search-field");
            _grid = root.Q("explore-grid");
            _scroll = root.Q<ScrollView>("explore-scroll");
            _moreButton = root.Q<Button>("explore-more");
            _info = root.Q<Label>("explore-info");
            _state = new UiState(root, "explore", "explore-retry");
            _genre = root.Q<DropdownField>("filter-genre");
            _theme = root.Q<DropdownField>("filter-theme");
            _platform = root.Q<DropdownField>("filter-platform");
            _perspective = root.Q<DropdownField>("filter-perspective");

            // 검색은 Enter나 버튼으로만 실행한다
            _searchField.textEdition.placeholder = "게임 이름 검색 (Enter)";
            _searchField.maxLength = IgdbQuery.MaxSearchLength;
            _searchField.RegisterCallback<KeyDownEvent>(OnSearchKey, TrickleDown.TrickleDown);
            root.Q<Button>("search-button").clicked += SubmitSearch;
            _moreButton.clicked += LoadMore;
            root.Q<Button>("explore-retry").clicked += () => Reload();
            root.Q<Button>("filter-reset").clicked += ResetFilters;

            // 필터가 바뀌면 바로 다시 검색한다
            foreach (DropdownField dropdown in new[] { _genre, _theme, _platform, _perspective })
            {
                dropdown.RegisterValueChangedCallback(_ => OnFilterChanged());
            }

            SetFilterChoices();
            _catalog.SourceChanged += OnSourceChanged;
        }

        // 처음 들어왔을 때만 인기 게임 목록을 불러온다
        public void EnsureLoaded()
        {
            if (!_filtersLoaded)
            {
                GameAtlasUI.Run(LoadFiltersAsync());
            }

            if (!_loaded)
            {
                Reload();
            }
        }

        public void Dispose()
        {
            _catalog.SourceChanged -= OnSourceChanged;
            _searchCts?.Cancel();
            _imagesCts.Cancel();
        }

        // 데이터 소스가 바뀌면 필터와 목록을 다시 불러온다
        private void OnSourceChanged()
        {
            _filtersLoaded = false;
            _loaded = false;
            _filters = new FilterOptions();
            ResetFilterValues();
            SetFilterChoices();
            EnsureLoaded();
        }

        // Enter 키로 검색한다
        private void OnSearchKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter || evt.character == '\n')
            {
                SubmitSearch();
                evt.StopPropagation();
            }
        }

        // 검색창 값으로 처음부터 검색한다. 상세 화면에서 검색해도 Explore로 돌아온다
        private void SubmitSearch()
        {
            _query.Text = _searchField.value ?? "";
            _ui.OpenExplore();
            Reload();
        }

        // 필터 값을 쿼리에 옮기고 다시 검색한다
        private void OnFilterChanged()
        {
            if (_suppressFilterEvents)
            {
                return;
            }

            _query.GenreId = SelectedId(_genre, _filters.Genres);
            _query.ThemeId = SelectedId(_theme, _filters.Themes);
            _query.PlatformId = SelectedId(_platform, _filters.Platforms);
            _query.PerspectiveId = SelectedId(_perspective, _filters.PlayerPerspectives);
            Reload();
        }

        // 필터를 모두 풀고 다시 검색한다
        private void ResetFilters()
        {
            ResetFilterValues();
            OnFilterChanged();
        }

        // 그리드를 비우고 첫 페이지를 불러온다
        private void Reload()
        {
            _loaded = true;
            _query.Offset = 0;
            _loadedCount = 0;
            _imagesCts.Cancel();
            _imagesCts = new CancellationTokenSource();
            _grid.Clear();
            _scroll.scrollOffset = Vector2.zero;
            GameAtlasUI.Run(LoadPageAsync(true));
        }

        // 다음 페이지를 이어 붙인다
        private void LoadMore()
        {
            _query.Offset = _loadedCount;
            GameAtlasUI.Run(LoadPageAsync(false));
        }

        // 한 페이지를 요청한다. 늦게 온 이전 요청 결과는 버린다
        private async UniTask LoadPageAsync(bool reset)
        {
            // 이전 요청을 취소하고 버전을 올린다
            _searchCts?.Cancel();
            _searchCts = new CancellationTokenSource();
            CancellationToken token = _searchCts.Token;
            int version = ++_requestVersion;
            GameQuery query = Copy(_query);

            // 로딩 상태를 보인다
            _moreButton.SetEnabled(false);
            _moreButton.style.display = DisplayStyle.None;
            if (reset)
            {
                _state.Loading();
            }

            _info.text = "불러오는 중...";
            List<GameSummary> games;
            try
            {
                games = await _catalog.SearchAsync(query, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                if (version != _requestVersion)
                {
                    return;
                }

                // 오류 문구를 보이고 다시 시도할 수 있게 한다
                _info.text = "";
                _state.Error(exception.Message);
                _ui.SetStatus("검색 실패: " + exception.Message);
                if (!reset)
                {
                    _moreButton.style.display = DisplayStyle.Flex;
                    _moreButton.SetEnabled(true);
                }

                return;
            }

            if (version != _requestVersion)
            {
                return;
            }

            // 카드를 그린다
            foreach (GameSummary game in games)
            {
                _grid.Add(CreateCard(game));
            }

            _loadedCount += games.Count;
            bool hasMore = games.Count >= query.Limit;
            _moreButton.style.display = hasMore ? DisplayStyle.Flex : DisplayStyle.None;
            _moreButton.SetEnabled(hasMore);

            // 결과 상태와 안내 문구를 바꾼다
            string scope = string.IsNullOrWhiteSpace(query.Text) ? "인기 게임" : $"\"{query.Text.Trim()}\" 검색 결과";
            string source = _catalog.UseMock ? " · MOCK 데이터" : " · IGDB";
            _info.text = $"{scope} {_loadedCount}개{(hasMore ? "+" : "")}{source}";
            if (_loadedCount == 0)
            {
                _state.Empty("검색 결과가 없습니다", "다른 이름으로 검색하거나 필터를 풀어 보세요.");
            }
            else
            {
                _state.Hide();
            }

            _ui.SetStatus($"{scope} {games.Count}개 불러옴");
        }

        // 게임 카드 하나를 만든다
        private VisualElement CreateCard(GameSummary game)
        {
            // 템플릿에 값을 채운다
            VisualElement card = _ui.Templates.GameCard();
            card.Q<Label>("title").text = game.Name;
            List<string> meta = new List<string>();
            if (game.ReleaseDate.HasValue)
            {
                meta.Add(game.ReleaseDate.Value.Year.ToString());
            }

            if (game.Genres.Count > 0)
            {
                meta.Add(game.Genres[0]);
            }

            card.Q<Label>("meta").text = meta.Count > 0 ? string.Join(" · ", meta) : "정보 없음";
            card.tooltip = game.Name;

            // 커버를 비동기로 채우고 누르면 상세로 간다
            UiImage.Bind(card.Q("cover"), _ui.Services.Images, game.CoverImageId, IgdbImage.CoverBig, _imagesCts.Token);
            long id = game.Id;
            card.RegisterCallback<ClickEvent>(_ => _ui.OpenDetail(id));
            return card;
        }

        // 필터 목록을 받아 드롭다운을 채운다
        private async UniTask LoadFiltersAsync()
        {
            _filtersLoaded = true;
            try
            {
                _filters = await _catalog.GetFilterOptionsAsync(_ui.Services.Lifetime);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                // 다음에 다시 시도할 수 있게 표시를 되돌린다
                _filtersLoaded = false;
                Debug.LogWarning($"[GameAtlas] 필터 목록 실패: {exception.Message}");
                return;
            }

            SetFilterChoices();
        }

        // 드롭다운 선택지를 지금 필터 목록으로 바꾼다
        private void SetFilterChoices()
        {
            _suppressFilterEvents = true;
            Fill(_genre, "장르", _filters.Genres);
            Fill(_theme, "테마", _filters.Themes);
            Fill(_platform, "플랫폼", _filters.Platforms);
            Fill(_perspective, "카메라 시점", _filters.PlayerPerspectives);
            _suppressFilterEvents = false;
        }

        // 드롭다운 하나를 "분류: 전체" + 이름 목록으로 채운다
        private static void Fill(DropdownField dropdown, string caption, List<NamedItem> items)
        {
            List<string> choices = new List<string> { $"{caption}: {AllLabel}" };
            choices.AddRange(items.Select(i => i.Name));
            string previous = dropdown.value;
            dropdown.choices = choices;
            dropdown.SetValueWithoutNotify(choices.Contains(previous) ? previous : choices[0]);
        }

        // 모든 필터를 "전체"로 되돌린다
        private void ResetFilterValues()
        {
            _suppressFilterEvents = true;
            foreach (DropdownField dropdown in new[] { _genre, _theme, _platform, _perspective })
            {
                if (dropdown.choices.Count > 0)
                {
                    dropdown.SetValueWithoutNotify(dropdown.choices[0]);
                }
            }

            _query.GenreId = 0;
            _query.ThemeId = 0;
            _query.PlatformId = 0;
            _query.PerspectiveId = 0;
            _suppressFilterEvents = false;
        }

        // 드롭다운 선택 위치로 ID를 찾는다. 0번은 "전체"다
        private static long SelectedId(DropdownField dropdown, List<NamedItem> items)
        {
            int index = dropdown.index - 1;
            return index >= 0 && index < items.Count ? items[index].Id : 0;
        }

        private static GameQuery Copy(GameQuery query)
        {
            return new GameQuery
            {
                Text = query.Text,
                GenreId = query.GenreId,
                ThemeId = query.ThemeId,
                PlatformId = query.PlatformId,
                PerspectiveId = query.PerspectiveId,
                Offset = query.Offset,
                Limit = query.Limit
            };
        }
    }
}
