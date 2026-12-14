using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameAtlas.Models;

namespace GameAtlas.Features.Explore
{
    // 게임 데이터를 가져오는 곳. 실제 IGDB와 시연용 Mock 두 가지가 있다
    public interface IGameCatalogSource
    {
        bool IsMock { get; }

        UniTask<List<GameSummary>> SearchAsync(GameQuery query, CancellationToken cancellationToken);

        UniTask<GameDetail> GetDetailAsync(long gameId, CancellationToken cancellationToken);

        UniTask<FilterOptions> GetFilterOptionsAsync(CancellationToken cancellationToken);
    }
}
