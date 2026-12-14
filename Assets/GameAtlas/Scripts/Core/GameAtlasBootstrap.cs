using System.Threading;
using GameAtlas.Features.Explore;
using GameAtlas.Features.Workspace;
using GameAtlas.Infrastructure.Authentication;
using GameAtlas.Infrastructure.Caching;
using GameAtlas.Infrastructure.Igdb;
using GameAtlas.Infrastructure.Persistence;
using UnityEngine;

namespace GameAtlas.Core
{
    // GameAtlas 씬의 서비스를 만들고, 씬이 끝날 때 요청 취소와 텍스처 해제를 맡는 컴포넌트
    [DefaultExecutionOrder(-100)]
    public sealed class GameAtlasBootstrap : MonoBehaviour
    {
        [SerializeField] private int _targetFrameRate = 60;

        private CancellationTokenSource _lifetime;

        public GameAtlasServices Services { get; private set; }

        private void Awake()
        {
            // 화면 갱신 빈도를 정하고 저장 폴더를 만든다
            Application.targetFrameRate = _targetFrameRate;
            AppPaths.EnsureCreated();
            _lifetime = new CancellationTokenSource();

            // 인증 정보는 환경 변수에서만 자동으로 읽는다
            IgdbCredentials credentials = new IgdbCredentials();
            bool hasCredentials = credentials.TryLoadFromEnvironment();

            // 서비스를 순서대로 만든다
            TwitchAuthService auth = new TwitchAuthService(credentials);
            IgdbClient igdb = new IgdbClient(auth, credentials, _lifetime.Token);
            GameCatalogService catalog = new GameCatalogService(
                new IgdbCatalogSource(igdb), new MockCatalogSource(), new JsonFileStore(AppPaths.MetadataCache));
            WorkspaceService workspace = new WorkspaceService(new JsonFileStore(AppPaths.Data));
            workspace.Load();

            // 인증 정보가 없으면 Mock 모드로 시작해 화면에 알린다
            catalog.SetUseMock(!hasCredentials);
            Services = new GameAtlasServices
            {
                Credentials = credentials,
                Auth = auth,
                Igdb = igdb,
                Catalog = catalog,
                Images = new ImageCache(AppPaths.ImageCache, _lifetime.Token),
                Workspace = workspace,
                Lifetime = _lifetime.Token
            };
        }

        private void OnDestroy()
        {
            // 진행 중인 요청을 모두 취소하고 텍스처를 해제한다
            _lifetime?.Cancel();
            _lifetime?.Dispose();
            Services?.Images.Dispose();
            Services?.Credentials.Clear();
        }
    }
}
