# GameAtlas 구조

## 폴더

```text
Assets/GameAtlas/
├── GameAtlas.asmdef              # 게임 코드와 분리된 어셈블리 (UniTask, Input System 참조)
├── Scenes/GameAtlas.unity        # Main Camera, EventSystem(InputSystemUIInputModule), GameAtlasBootstrap, GameAtlasUI
├── Settings/GameAtlas Windows.asset   # Windows 빌드 프로필 (GameAtlas 씬만)
├── Scripts/
│   ├── Core/                     # AppPaths, GameAtlasBootstrap, GameAtlasServices
│   ├── Infrastructure/
│   │   ├── Authentication/       # IgdbCredentials(메모리), TwitchAuthService(토큰)
│   │   ├── Igdb/                 # IgdbClient(HTTP·요청 제한·중복 제거·응답 캐시), IgdbQuery, IgdbImage, DTO
│   │   ├── Persistence/          # JsonFileStore(임시 파일 교체, 손상 백업)
│   │   ├── Caching/              # ImageCache(메모리 LRU + 디스크)
│   │   └── SharedTask.cs         # 진행 중 UniTask를 여러 곳에서 기다리게 함
│   ├── Features/
│   │   ├── Explore/              # IGameCatalogSource, IgdbCatalogSource, MockCatalogSource, GameCatalogService
│   │   └── Workspace/            # WorkspaceService, ReferenceFactory
│   ├── Models/                   # GameSummary, GameDetail, MediaAsset, NamedItem, Project, Collection, Reference
│   └── Presentation/             # GameAtlasUI(셸·내비게이션) + 페이지별 Presenter, ImageViewer, SaveReferenceDialog
├── UI/
│   ├── Layouts/GameAtlasMain.uxml
│   ├── Components/               # GameCard, ImageTile, ReferenceItem, ListItem, FactRow
│   ├── Styles/GameAtlas.uss      # :root 색 변수, 다크 테마
│   └── Settings/                 # PanelSettings, 런타임 테마(tss)
└── Tests/Editor/                 # EditMode 테스트
```

## 책임 경계

- **Presentation**은 서비스(`GameCatalogService`, `WorkspaceService`, `ImageCache`)만 부릅니다. IGDB 호출이나 파일 쓰기를 직접 하지 않습니다.
- **Features**는 화면 모델로 바꾼 데이터를 돌려주고, 사용자 데이터 규칙(기본 컬렉션, 중복 방지, 태그 정리)을 맡습니다.
- **Infrastructure**는 HTTP·인증·저장·캐시만 맡습니다.
- IGDB DTO(`IgdbGameDto` 등)는 `IgdbCatalogSource`에서만 쓰고 `Models`로 바꿔 넘깁니다.

## 데이터 흐름

```text
검색 입력 ─▶ ExplorePresenter ─(취소+버전 검사)─▶ GameCatalogService ─▶ IgdbCatalogSource ─▶ IgdbClient
                                                         │                                     │
                                                         └▶ MockCatalogSource                 ├▶ TwitchAuthService (토큰)
                                                                                               └▶ api.igdb.com/v4 (POST, Apicalypse)
카드 커버 ─▶ UiImage.Bind ─▶ ImageCache ─▶ 메모리 LRU ─▶ Cache/Images ─▶ images.igdb.com
저장 버튼 ─▶ SaveReferenceDialog ─▶ WorkspaceService ─▶ JsonFileStore ─▶ Data/workspace.json
```

## API 처리

- 요청 제한: 시작 간격 260ms(초당 4회 미만) + 동시 8개. 429는 1·2·3초 쉬고 다시 보냄. 401은 토큰을 버리고 한 번 다시 보냄.
- 같은 엔드포인트·본문은 진행 중이면 한 요청을 공유하고(`SharedTask`), 성공 응답은 메모리에 캐시(300건).
- 오래된 검색 결과 방지: 새 검색은 이전 `CancellationTokenSource`를 취소하고, 결과가 오면 요청 버전을 비교해 버립니다.
- 검색어는 따옴표·역슬래시·세미콜론·제어 문자를 공백으로 바꾸고 80자로 자릅니다. `search`는 `sort`와 함께 쓰지 않습니다.
- 필드는 목록용(`name, cover.image_id, first_release_date, total_rating, genres.name`)과 상세용을 나눠 필요한 것만 요청합니다.
- 페이지네이션: `limit 30; offset N;`

## 이미지

- 카드: `t_cover_big`, 타일: `t_screenshot_med`, 확대: `t_1080p`, 원본 링크: `t_original`
- 메모리 예산 320MB를 넘으면 오래된 텍스처부터 `Destroy`. 씬 종료 시 전부 해제.
- 디스크 캐시 파일이 깨졌으면 지우고 다시 받습니다. 실패하면 플레이스홀더 문구를 보입니다.

## 수명

- `GameAtlasBootstrap.OnDestroy`에서 앱 전체 `CancellationToken`을 취소(진행 중 요청 중단), 텍스처 해제, 메모리 인증 정보 삭제.
- 페이지별 Presenter는 자기 `CancellationTokenSource`로 다시 그릴 때 이전 이미지 로딩을 취소합니다.

## 폰트

Windows `맑은 고딕`을 런타임 `FontAsset.CreateFontAsset`으로 불러 루트에 적용합니다(36pt 샘플, 다중 아틀라스). 실패하면 프로젝트의 `ONE-Mobile-POP.otf`를 씁니다. 시스템 폰트 파일을 프로젝트에 넣지 않습니다.
