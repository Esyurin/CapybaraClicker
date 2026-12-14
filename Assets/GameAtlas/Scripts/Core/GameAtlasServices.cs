using System.Threading;
using GameAtlas.Features.Explore;
using GameAtlas.Features.Workspace;
using GameAtlas.Infrastructure.Authentication;
using GameAtlas.Infrastructure.Caching;
using GameAtlas.Infrastructure.Igdb;

namespace GameAtlas.Core
{
    // 앱이 쓰는 서비스 묶음. 부트스트랩이 만들고 UI가 받아 쓴다
    public sealed class GameAtlasServices
    {
        public IgdbCredentials Credentials;
        public TwitchAuthService Auth;
        public IgdbClient Igdb;
        public GameCatalogService Catalog;
        public ImageCache Images;
        public WorkspaceService Workspace;
        public CancellationToken Lifetime;
    }
}
