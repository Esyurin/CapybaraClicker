using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GameAtlas.Core;
using GameAtlas.Models;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // 화면 이름
    public enum PageId
    {
        Explore,
        Detail,
        Archive,
        Workspace,
        Settings
    }

    // UIDocument를 받아 공통 레이아웃, 페이지 전환, 뒤로 가기, 알림을 맡는 화면 루트
    public sealed class GameAtlasUI : MonoBehaviour
    {
        private const string WindowsKoreanFont = "Malgun Gothic";

        [SerializeField] private UIDocument _document;
        [SerializeField] private GameAtlasBootstrap _bootstrap;
        [SerializeField] private UiTemplates _templates;
        [SerializeField] private Font _fallbackFont;

        private readonly Stack<(PageId Page, long GameId, string ProjectId)> _history = new Stack<(PageId, long, string)>();
        private readonly Dictionary<PageId, VisualElement> _pages = new Dictionary<PageId, VisualElement>();
        private readonly Dictionary<PageId, Button> _navButtons = new Dictionary<PageId, Button>();

        private VisualElement _root;
        private Label _pageTitle;
        private Button _backButton;
        private VisualElement _searchField;
        private Button _searchButton;
        private VisualElement _detailActions;
        private VisualElement _banner;
        private Label _bannerText;
        private Label _modeBadge;
        private Label _statusText;
        private VisualElement _sideProjects;
        private VisualElement _toast;
        private Label _toastLabel;
        private float _toastHideAt;
        private FontAsset _runtimeFont;

        private PageId _currentPage;
        private long _currentGameId;
        private string _currentProjectId;

        public GameAtlasServices Services { get; private set; }
        public UiTemplates Templates => _templates;
        public ExplorePresenter Explore { get; private set; }
        public DetailPresenter Detail { get; private set; }
        public ArchivePresenter Archive { get; private set; }
        public WorkspacePresenter Workspace { get; private set; }
        public SettingsPresenter Settings { get; private set; }
        public ImageViewer Viewer { get; private set; }
        public SaveReferenceDialog SaveDialog { get; private set; }

        private void Start()
        {
            // 서비스와 루트 요소를 받고 폰트를 정한다
            Services = _bootstrap.Services;
            _root = _document.rootVisualElement;
            ApplyKoreanFont();

            // 공통 레이아웃 요소를 찾는다
            BindShell();

            // 페이지별 화면 객체를 만든다
            Viewer = new ImageViewer(_root, this);
            SaveDialog = new SaveReferenceDialog(_root, this);
            Explore = new ExplorePresenter(_root, this);
            Detail = new DetailPresenter(_root, this);
            Archive = new ArchivePresenter(_root, this);
            Workspace = new WorkspacePresenter(_root, this);
            Settings = new SettingsPresenter(_root, this);

            // 데이터 변화에 맞춰 공통 영역을 갱신한다
            Services.Catalog.SourceChanged += RefreshMode;
            Services.Credentials.Changed += RefreshMode;
            Services.Workspace.Changed += RefreshSideProjects;
            RefreshMode();
            RefreshSideProjects();
            if (!string.IsNullOrEmpty(Services.Workspace.LastError))
            {
                ShowToast(Services.Workspace.LastError, true);
            }

            ShowPage(PageId.Explore, false);
            Explore.EnsureLoaded();
        }

        private void Update()
        {
            // 키보드 단축키를 처리한다
            if (WasPressed(Key.Escape))
            {
                if (SaveDialog.IsOpen)
                {
                    SaveDialog.Close();
                }
                else if (Viewer.IsOpen)
                {
                    Viewer.Close();
                }
            }

            if (Viewer.IsOpen && !SaveDialog.IsOpen)
            {
                if (WasPressed(Key.LeftArrow))
                {
                    Viewer.Step(-1);
                }

                if (WasPressed(Key.RightArrow))
                {
                    Viewer.Step(1);
                }
            }

            // 알림을 시간이 지나면 숨긴다
            if (_toast != null && _toast.ClassListContains("visible") && Time.unscaledTime > _toastHideAt)
            {
                _toast.RemoveFromClassList("visible");
            }
        }

        private void OnDestroy()
        {
            // 이벤트 구독을 풀고 런타임 폰트를 해제한다
            if (Services != null)
            {
                Services.Catalog.SourceChanged -= RefreshMode;
                Services.Credentials.Changed -= RefreshMode;
                Services.Workspace.Changed -= RefreshSideProjects;
            }

            Explore?.Dispose();
            Detail?.Dispose();
            Archive?.Dispose();
            Workspace?.Dispose();
            Viewer?.Dispose();
            if (_runtimeFont != null)
            {
                Destroy(_runtimeFont);
            }
        }

        // Explore로 이동한다
        public void OpenExplore()
        {
            Navigate(PageId.Explore);
            Explore.EnsureLoaded();
        }

        // 게임 상세로 이동한다
        public void OpenDetail(long gameId)
        {
            _currentGameId = gameId;
            Navigate(PageId.Detail);
            Detail.Show(gameId);
        }

        // 게임의 Archive로 이동한다. 0이면 마지막으로 본 게임을 보인다
        public void OpenArchive(long gameId = 0)
        {
            if (gameId > 0)
            {
                _currentGameId = gameId;
            }

            Navigate(PageId.Archive);
            Archive.Show(gameId);
        }

        // Workspace로 이동한다
        public void OpenWorkspace(string projectId = null)
        {
            _currentProjectId = projectId;
            Navigate(PageId.Workspace);
            Workspace.Show(projectId);
        }

        // 설정으로 이동한다
        public void OpenSettings()
        {
            Navigate(PageId.Settings);
            Settings.Show();
        }

        // 화면 아래 상태 줄 문구를 바꾼다
        public void SetStatus(string text)
        {
            _statusText.text = text;
        }

        // 잠깐 보였다 사라지는 알림을 띄운다
        public void ShowToast(string text, bool isError = false)
        {
            _toastLabel.text = text;
            _toast.EnableInClassList("error", isError);
            _toast.AddToClassList("visible");
            _toastHideAt = Time.unscaledTime + (isError ? 5f : 2.5f);
        }

        // 지금 화면을 기록하고 새 화면으로 바꾼다
        private void Navigate(PageId page)
        {
            // 같은 목록 화면을 다시 누르면 기록을 쌓지 않는다
            bool samePage = page == _currentPage && page != PageId.Detail && page != PageId.Archive;
            if (samePage)
            {
                ShowPage(page, _history.Count > 0);
                return;
            }

            _history.Push((_currentPage, _currentGameId, _currentProjectId));
            if (_history.Count > 50)
            {
                Trim();
            }

            ShowPage(page, true);
        }

        // 기록이 너무 길면 오래된 것부터 버린다
        private void Trim()
        {
            var items = _history.ToArray();
            _history.Clear();
            for (int i = Math.Min(items.Length, 30) - 1; i >= 0; i--)
            {
                _history.Push(items[i]);
            }
        }

        // 기록에서 하나 꺼내 이전 화면으로 돌아간다
        private void GoBack()
        {
            if (_history.Count == 0)
            {
                return;
            }

            (PageId page, long gameId, string projectId) = _history.Pop();
            _currentGameId = gameId;
            _currentProjectId = projectId;
            ShowPage(page, _history.Count > 0);
            switch (page)
            {
                case PageId.Explore:
                    Explore.EnsureLoaded();
                    break;
                case PageId.Detail:
                    Detail.Show(gameId);
                    break;
                case PageId.Archive:
                    Archive.Show(gameId);
                    break;
                case PageId.Workspace:
                    Workspace.Show(projectId);
                    break;
                case PageId.Settings:
                    Settings.Show();
                    break;
            }
        }

        // 페이지 표시와 헤더 구성을 바꾼다
        private void ShowPage(PageId page, bool canGoBack)
        {
            // 해당 페이지만 보이게 한다
            _currentPage = page;
            foreach (KeyValuePair<PageId, VisualElement> pair in _pages)
            {
                pair.Value.EnableInClassList("active", pair.Key == page);
            }

            // 사이드바 선택 표시를 바꾼다. 상세는 Explore에 속한다
            PageId navPage = page == PageId.Detail ? PageId.Explore : page;
            foreach (KeyValuePair<PageId, Button> pair in _navButtons)
            {
                pair.Value.EnableInClassList("selected", pair.Key == navPage);
            }

            // 헤더 제목과 페이지별 버튼을 바꾼다
            _pageTitle.text = page switch
            {
                PageId.Explore => "Explore",
                PageId.Detail => "게임 상세",
                PageId.Archive => "Archive",
                PageId.Workspace => "Workspace",
                _ => "설정"
            };
            bool searchVisible = page == PageId.Explore || page == PageId.Detail;
            _searchField.style.display = searchVisible ? DisplayStyle.Flex : DisplayStyle.None;
            _searchButton.style.display = searchVisible ? DisplayStyle.Flex : DisplayStyle.None;
            _detailActions.style.display = page == PageId.Detail ? DisplayStyle.Flex : DisplayStyle.None;
            _backButton.style.display = canGoBack && _history.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            RefreshSideProjects();
        }

        // 사이드바·헤더·배너 요소를 찾고 이벤트를 건다
        private void BindShell()
        {
            // 페이지 요소를 찾는다
            _pages[PageId.Explore] = _root.Q("page-explore");
            _pages[PageId.Detail] = _root.Q("page-detail");
            _pages[PageId.Archive] = _root.Q("page-archive");
            _pages[PageId.Workspace] = _root.Q("page-workspace");
            _pages[PageId.Settings] = _root.Q("page-settings");

            // 사이드바 버튼을 연결한다
            _navButtons[PageId.Explore] = _root.Q<Button>("nav-explore");
            _navButtons[PageId.Archive] = _root.Q<Button>("nav-archive");
            _navButtons[PageId.Workspace] = _root.Q<Button>("nav-workspace");
            _navButtons[PageId.Settings] = _root.Q<Button>("nav-settings");
            _navButtons[PageId.Explore].clicked += OpenExplore;
            _navButtons[PageId.Archive].clicked += () => OpenArchive();
            _navButtons[PageId.Workspace].clicked += () => OpenWorkspace(_currentProjectId);
            _navButtons[PageId.Settings].clicked += OpenSettings;

            // 헤더와 배너를 연결한다
            _pageTitle = _root.Q<Label>("page-title");
            _backButton = _root.Q<Button>("back-button");
            _backButton.clicked += GoBack;
            _searchField = _root.Q("search-field");
            _searchButton = _root.Q<Button>("search-button");
            _detailActions = _root.Q("detail-header-actions");
            _banner = _root.Q("banner");
            _bannerText = _root.Q<Label>("banner-text");
            _root.Q<Button>("banner-action").clicked += OpenSettings;
            _modeBadge = _root.Q<Label>("mode-badge");
            _statusText = _root.Q<Label>("status-text");
            _sideProjects = _root.Q("side-projects");
            _toast = _root.Q("toast");
            _toastLabel = _root.Q<Label>("toast-label");
        }

        // 데이터 소스 상태를 배지와 배너에 반영한다
        private void RefreshMode()
        {
            // Mock이면 가짜 데이터임을 분명히 알린다
            bool mock = Services.Catalog.UseMock;
            bool hasCredentials = Services.Credentials.IsComplete;
            _modeBadge.RemoveFromClassList("mock");
            _modeBadge.RemoveFromClassList("live");
            _modeBadge.RemoveFromClassList("offline");
            if (mock)
            {
                _modeBadge.text = "MOCK 데이터 (실제 아님)";
                _modeBadge.AddToClassList("mock");
                _bannerText.text = "Mock 모드: 시연용 가짜 데이터입니다. 실제 IGDB 데이터가 아닙니다. 실제 데이터를 보려면 설정에서 IGDB 인증 정보를 입력하세요.";
                _banner.style.display = DisplayStyle.Flex;
            }
            else if (!hasCredentials)
            {
                _modeBadge.text = "IGDB 인증 필요";
                _modeBadge.AddToClassList("offline");
                _bannerText.text = "IGDB 인증 정보가 없습니다. 설정에서 Client ID와 Client Secret을 입력하거나 환경 변수를 지정하세요.";
                _banner.style.display = DisplayStyle.Flex;
            }
            else
            {
                _modeBadge.text = "IGDB 연결 · " + Services.Credentials.Source;
                _modeBadge.AddToClassList("live");
                _banner.style.display = DisplayStyle.None;
            }
        }

        // 사이드바 프로젝트 목록을 다시 그린다
        private void RefreshSideProjects()
        {
            // 목록을 비우고 프로젝트마다 한 줄씩 넣는다
            _sideProjects.Clear();
            if (Services.Workspace.Projects.Count == 0)
            {
                Label empty = new Label("아직 프로젝트가 없습니다");
                empty.AddToClassList("side-empty");
                _sideProjects.Add(empty);
                return;
            }

            foreach (Project project in Services.Workspace.Projects)
            {
                string id = project.Id;
                Label item = new Label(project.Name);
                item.AddToClassList("side-project");
                item.EnableInClassList("selected", _currentPage == PageId.Workspace && Workspace != null && Workspace.SelectedProjectId == id);
                item.RegisterCallback<ClickEvent>(_ => OpenWorkspace(id));
                _sideProjects.Add(item);
            }
        }

        // Windows 맑은 고딕을 런타임에 불러 쓰고, 없으면 프로젝트의 한국어 폰트를 쓴다
        private void ApplyKoreanFont()
        {
            try
            {
                // 한글 글리프가 많아 샘플 크기를 줄이고 아틀라스를 여러 장 쓰게 한다
                _runtimeFont = FontAsset.CreateFontAsset(WindowsKoreanFont, "Regular", 36, 4, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA);
                if (_runtimeFont != null)
                {
                    _runtimeFont.isMultiAtlasTexturesEnabled = true;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[GameAtlas] 시스템 폰트를 불러오지 못했습니다: {exception.Message}");
            }

            if (_runtimeFont != null)
            {
                _root.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromSDFFont(_runtimeFont));
            }
            else if (_fallbackFont != null)
            {
                _root.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(_fallbackFont));
            }
        }

        // 연결된 키보드 중 하나에서 이번 프레임에 키가 눌렸는지 본다
        private static bool WasPressed(Key key)
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Keyboard keyboard && keyboard[key].wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        // 비동기 작업의 예외를 로그로 남기며 버린다
        public static void Run(UniTask task)
        {
            task.Forget(exception => Debug.LogException(exception));
        }
    }
}
