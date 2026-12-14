using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameAtlas.Infrastructure.Persistence;
using GameAtlas.Models;

namespace GameAtlas.Features.Explore
{
    // 화면이 게임 데이터를 요청하는 단일 창구. 실제/Mock 소스를 고르고 상세·필터 결과를 캐시한다
    public sealed class GameCatalogService
    {
        private const string FilterCacheFile = "filters.json";
        private static readonly TimeSpan FilterCacheLifetime = TimeSpan.FromDays(7);

        private readonly IGameCatalogSource _real;
        private readonly IGameCatalogSource _mock;
        private readonly JsonFileStore _metadataStore;
        private readonly Dictionary<string, GameDetail> _details = new Dictionary<string, GameDetail>();
        private readonly Dictionary<bool, FilterOptions> _filters = new Dictionary<bool, FilterOptions>();

        public GameCatalogService(IGameCatalogSource real, IGameCatalogSource mock, JsonFileStore metadataStore)
        {
            _real = real;
            _mock = mock;
            _metadataStore = metadataStore;
        }

        public bool UseMock { get; private set; }

        public event Action SourceChanged;

        private IGameCatalogSource Current => UseMock ? _mock : _real;

        // 실제 API와 Mock 사이를 바꾼다
        public void SetUseMock(bool useMock)
        {
            if (UseMock == useMock)
            {
                return;
            }

            UseMock = useMock;
            SourceChanged?.Invoke();
        }

        // 검색 조건으로 게임 목록을 가져온다
        public UniTask<List<GameSummary>> SearchAsync(GameQuery query, CancellationToken cancellationToken)
        {
            return Current.SearchAsync(query, cancellationToken);
        }

        // 상세 정보를 가져온다. 한 번 받은 게임은 메모리에서 돌려준다
        public async UniTask<GameDetail> GetDetailAsync(long gameId, CancellationToken cancellationToken)
        {
            // 소스별로 따로 캐시한다
            string key = (UseMock ? "mock:" : "igdb:") + gameId;
            if (_details.TryGetValue(key, out GameDetail cached))
            {
                return cached;
            }

            GameDetail detail = await Current.GetDetailAsync(gameId, cancellationToken);
            if (detail != null)
            {
                _details[key] = detail;
            }

            return detail;
        }

        // 필터 목록을 가져온다. 실제 API 결과는 디스크 메타데이터 캐시에 7일 둔다
        public async UniTask<FilterOptions> GetFilterOptionsAsync(CancellationToken cancellationToken)
        {
            // 메모리에 있으면 그대로 쓴다
            bool mock = UseMock;
            if (_filters.TryGetValue(mock, out FilterOptions options))
            {
                return options;
            }

            // 실제 소스면 디스크 캐시를 먼저 본다
            if (!mock && _metadataStore.TryLoad(FilterCacheFile, out FilterCacheEntry entry, out _) &&
                entry?.Options != null && DateTime.UtcNow - entry.SavedAtUtc < FilterCacheLifetime)
            {
                _filters[false] = entry.Options;
                return entry.Options;
            }

            // 소스에서 받고 저장한다
            options = await Current.GetFilterOptionsAsync(cancellationToken);
            _filters[mock] = options;
            if (!mock)
            {
                _metadataStore.TrySave(FilterCacheFile, new FilterCacheEntry { SavedAtUtc = DateTime.UtcNow, Options = options }, out _);
            }

            return options;
        }

        // 메모리 캐시를 비운다
        public void ClearMemoryCache()
        {
            _details.Clear();
            _filters.Clear();
        }

        // 디스크에 저장하는 필터 캐시 형식
        private sealed class FilterCacheEntry
        {
            public DateTime SavedAtUtc;
            public FilterOptions Options;
        }
    }
}
