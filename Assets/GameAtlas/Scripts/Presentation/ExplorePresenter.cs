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
    // Explore 화면. 검색·필터·이어 불러오기와 게임 카드 그리드를 맡는다.
    // 그리드는 ListView가 "카드 N개짜리 줄"을 화면에 보이는 만큼만 만들어 재활용한다
    public sealed class ExplorePresenter : IDisposable
    {
        private const int PageSize = 30;
        private const string AllLabel = "전체";

        // 줄과 카드 크기. USS의 .card-row, .game-card와 맞춘다
        private const float RowHeight = 330f;
        private const float RowPaddingLeft = 16f;
        private const float CardWidth = 172f;
        private const float CardMarginRight = 14f;
        private const float ScrollbarWidth = 14f;

        // 끝에서 이만큼 남으면 다음 페이지를 불러온다
        private const float LoadMoreThreshold = RowHeight * 2f;

        private readonly GameAtlasUI _ui;
        private readonly GameCatalogService _catalog;
        private readonly TextField _searchField;
        private readonly ListView _list;
        private readonly Scroller _scroller;
        private readonly Button _moreButton;
        private readonly Label _info;
        private readonly UiState _state;
        private readonly DropdownField _genre;
        private readonly DropdownField _theme;
        private readonly DropdownField _platform;
        private readonly DropdownField _perspective;

        private readonly List<GameSummary> _games = new List<GameSummary>();
        private readonly List<int> _rows = new List<int>();
        private readonly CancellationTokenSource _lifetimeCts = new CancellationTokenSource();

        private FilterOptions _filters = new FilterOptions();
        private GameQuery _query = new GameQuery { Limit = PageSize };
        private CancellationTokenSource _searchCts;
        private int _requestVersion;
        private int _columns = 1;
        private bool _hasMore;
        private bool _pageLoading;
        private bool _pageFailed;
        private bool _loaded;
        private bool _filtersLoaded;
        private bool _suppressFilterEvents;

        public ExplorePresenter(VisualElement root, GameAtlasUI ui)
        {
            _ui = ui;
            _catalog = ui.Services.Catalog;

            // 요소를 찾는다
            _searchField = root.Q<TextField>("search-field");
            _list = root.Q<ListView>("explore-list");
            _scroller = _list.Q<ScrollView>().verticalScroller;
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
            _moreButton.clicked += RetryLoadMore;
            _moreButton.style.display = DisplayStyle.None;
            root.Q<Button>("explore-retry").clicked += () => Reload();

            // 줄 재활용 목록을 준비한다. 끝 근처로 스크롤하거나 너비가 바뀌면 다시 계산한다
            SetupList();
            _scroller.valueChanged += _ => TryLoadMore();
            _list.RegisterCallback<GeometryChangedEvent>(OnListGeometryChanged);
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
            _lifetimeCts.Cancel();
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

        // 목록을 비우고 첫 페이지를 불러온다
        private void Reload()
        {
            _loaded = true;
            _query.Offset = 0;
            _hasMore = false;
            _pageFailed = false;
            _games.Clear();
            RefreshRows();
            _scroller.value = 0f;
            GameAtlasUI.Run(LoadPageAsync(true));
        }

        // 다음 페이지를 이어 붙인다
        private void LoadMore()
        {
            _query.Offset = _games.Count;
            GameAtlasUI.Run(LoadPageAsync(false));
        }

        // 실패한 다음 페이지를 다시 요청한다
        private void RetryLoadMore()
        {
            _pageFailed = false;
            LoadMore();
        }

        // 끝 근처까지 스크롤했으면 다음 페이지를 불러온다. 첫 페이지가 화면을 다 채우지 못해도 이어서 부른다
        private void TryLoadMore()
        {
            // 더 받을 게 없거나 요청 중이거나 방금 실패했으면 멈춘다
            if (!_loaded || !_hasMore || _pageLoading || _pageFailed)
            {
                return;
            }

            // 남은 스크롤 거리를 잰다. 레이아웃 전이면 다음 기회에 본다
            ScrollView scrollView = _list.Q<ScrollView>();
            float contentHeight = scrollView.contentContainer.layout.height;
            float viewportHeight = scrollView.contentViewport.layout.height;
            if (float.IsNaN(contentHeight) || float.IsNaN(viewportHeight) || viewportHeight <= 0f)
            {
                return;
            }

            float remaining = contentHeight - viewportHeight - scrollView.scrollOffset.y;
            if (remaining <= LoadMoreThreshold)
            {
                LoadMore();
            }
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
            _pageLoading = true;

            // 로딩 상태를 보인다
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
                // 취소는 더 새 요청이 시작했다는 뜻이라 로딩 표시는 그쪽에 맡긴다
                return;
            }
            catch (Exception exception)
            {
                if (version != _requestVersion)
                {
                    return;
                }

                // 오류 문구를 보이고, 이어 불러오기 실패면 다시 시도 버튼을 보인다
                _pageLoading = false;
                _info.text = "";
                _ui.SetStatus("검색 실패: " + exception.Message);
                if (reset)
                {
                    _state.Error(exception.Message);
                }
                else
                {
                    _pageFailed = true;
                    _moreButton.style.display = DisplayStyle.Flex;
                }

                return;
            }

            if (version != _requestVersion)
            {
                return;
            }

            // 데이터를 붙이고 보이는 줄만 다시 바인딩한다
            _pageLoading = false;
            _games.AddRange(games);
            _hasMore = games.Count >= query.Limit;
            RefreshRows();

            // 결과 상태와 안내 문구를 바꾼다
            string scope = string.IsNullOrWhiteSpace(query.Text) ? "인기 게임" : $"\"{query.Text.Trim()}\" 검색 결과";
            string source = _catalog.UseMock ? " · MOCK 데이터" : " · IGDB";
            _info.text = $"{scope} {_games.Count}개{(_hasMore ? "+" : "")}{source}";
            if (_games.Count == 0)
            {
                _state.Empty("검색 결과가 없습니다", "다른 이름으로 검색하거나 필터를 풀어 보세요.");
            }
            else
            {
                _state.Hide();
            }

            _ui.SetStatus($"{scope} {games.Count}개 불러옴");
        }

        // ListView에 줄 만들기·바인딩·해제를 연결한다
        private void SetupList()
        {
            _list.itemsSource = _rows;
            _list.fixedItemHeight = RowHeight;
            _list.virtualizationMethod = CollectionVirtualizationMethod.FixedHeight;
            _list.selectionType = SelectionType.None;
            _list.makeItem = MakeRow;
            _list.bindItem = BindRow;
            _list.unbindItem = UnbindRow;

            // 목록이 길어지면(새 페이지가 붙으면) 끝까지 남은 거리를 다시 본다
            _list.Q<ScrollView>().contentContainer.RegisterCallback<GeometryChangedEvent>(_ => TryLoadMore());
        }

        // 너비가 바뀌면 한 줄에 들어갈 카드 수를 다시 계산한다
        private void OnListGeometryChanged(GeometryChangedEvent evt)
        {
            // 카드 폭 + 오른쪽 여백 단위로 몇 개 들어가는지 센다
            float available = evt.newRect.width - RowPaddingLeft - ScrollbarWidth + CardMarginRight;
            int columns = Mathf.Max(1, Mathf.FloorToInt(available / (CardWidth + CardMarginRight)));
            if (columns != _columns)
            {
                _columns = columns;
                RefreshRows();
            }

            TryLoadMore();
        }

        // 데이터 수와 열 수로 줄 수를 맞추고 보이는 줄을 다시 그린다
        private void RefreshRows()
        {
            // 줄 번호 목록을 0..줄 수-1로 맞춘다
            int rowCount = (_games.Count + _columns - 1) / _columns;
            if (_rows.Count > rowCount)
            {
                _rows.RemoveRange(rowCount, _rows.Count - rowCount);
            }

            while (_rows.Count < rowCount)
            {
                _rows.Add(_rows.Count);
            }

            _list.RefreshItems();
        }

        // 카드를 담을 빈 줄 하나를 만든다. 카드는 바인딩할 때 필요한 만큼 채운다
        private VisualElement MakeRow()
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("card-row");
            return row;
        }

        // 줄 하나에 rowIndex번째 줄의 게임들을 채운다
        private void BindRow(VisualElement row, int rowIndex)
        {
            // 열 수만큼 카드를 확보한다
            while (row.childCount < _columns)
            {
                row.Add(CreateCard());
            }

            // 열마다 해당 게임을 채우고, 남는 카드는 숨긴다
            for (int column = 0; column < row.childCount; column++)
            {
                GameCardView view = (GameCardView)row[column].userData;
                int index = rowIndex * _columns + column;
                if (column < _columns && index < _games.Count)
                {
                    view.Element.style.display = DisplayStyle.Flex;
                    BindCard(view, _games[index]);
                }
                else
                {
                    view.Element.style.display = DisplayStyle.None;
                    UnbindCard(view);
                }
            }
        }

        // 화면 밖으로 나간 줄의 이미지 요청을 멈춘다
        private void UnbindRow(VisualElement row, int rowIndex)
        {
            foreach (VisualElement card in row.Children())
            {
                UnbindCard((GameCardView)card.userData);
            }
        }

        // 재활용할 게임 카드 하나를 만든다. 클릭 핸들러는 여기서 한 번만 건다
        private VisualElement CreateCard()
        {
            // 템플릿을 찍고 자주 쓰는 요소를 기억한다
            VisualElement card = _ui.Templates.GameCard();
            GameCardView view = new GameCardView
            {
                Element = card,
                Cover = card.Q("cover"),
                Title = card.Q<Label>("title"),
                Meta = card.Q<Label>("meta")
            };
            card.userData = view;

            // 누르면 지금 바인딩된 게임의 상세로 간다
            card.RegisterCallback<ClickEvent>(_ =>
            {
                if (view.Game != null)
                {
                    _ui.OpenDetail(view.Game.Id);
                }
            });
            return card;
        }

        // 카드에 게임 하나를 채운다. 같은 게임이면 다시 그리지 않는다
        private void BindCard(GameCardView view, GameSummary game)
        {
            if (view.Game == game)
            {
                return;
            }

            // 이전 게임의 이미지 요청을 끊고 글자를 채운다
            UnbindCard(view);
            view.Game = game;
            view.Title.text = game.Name;
            view.Element.tooltip = game.Name;
            List<string> meta = new List<string>();
            if (game.ReleaseDate.HasValue)
            {
                meta.Add(game.ReleaseDate.Value.Year.ToString());
            }

            if (game.Genres.Count > 0)
            {
                meta.Add(game.Genres[0]);
            }

            view.Meta.text = meta.Count > 0 ? string.Join(" · ", meta) : "정보 없음";

            // 커버는 카드마다 따로 취소할 수 있게 비동기로 채운다
            view.ImageCts = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token);
            UiImage.Bind(view.Cover, _ui.Services.Images, game.CoverImageId, IgdbImage.CoverBig, view.ImageCts.Token);
        }

        // 카드의 이미지 요청을 취소하고 비운다
        private static void UnbindCard(GameCardView view)
        {
            view.ImageCts?.Cancel();
            view.ImageCts?.Dispose();
            view.ImageCts = null;
            view.Game = null;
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

        // 재활용되는 카드 하나의 요소와 지금 바인딩된 게임
        private sealed class GameCardView
        {
            public VisualElement Element { get; set; }
            public VisualElement Cover { get; set; }
            public Label Title { get; set; }
            public Label Meta { get; set; }
            public GameSummary Game { get; set; }
            public CancellationTokenSource ImageCts { get; set; }
        }
    }
}
