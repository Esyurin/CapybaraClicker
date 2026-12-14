using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameAtlas.Infrastructure.Igdb;
using GameAtlas.Models;

namespace GameAtlas.Features.Explore
{
    // 인증 정보 없이 화면 흐름을 시연하기 위한 가짜 데이터 소스. 모든 이름에 [MOCK]을 붙인다
    public sealed class MockCatalogSource : IGameCatalogSource
    {
        private const int GameCount = 48;

        private static readonly NamedItem[] MockGenres =
        {
            new NamedItem(1, "[MOCK] Action"), new NamedItem(2, "[MOCK] Puzzle"), new NamedItem(3, "[MOCK] RPG"), new NamedItem(4, "[MOCK] Strategy")
        };

        private static readonly NamedItem[] MockThemes = { new NamedItem(1, "[MOCK] Fantasy"), new NamedItem(2, "[MOCK] Sci-fi") };
        private static readonly NamedItem[] MockPlatforms = { new NamedItem(1, "[MOCK] PC"), new NamedItem(2, "[MOCK] Console") };
        private static readonly NamedItem[] MockPerspectives = { new NamedItem(1, "[MOCK] Side view"), new NamedItem(2, "[MOCK] Top-down") };

        public bool IsMock => true;

        // 이름과 필터로 가짜 목록을 거른다
        public async UniTask<List<GameSummary>> SearchAsync(GameQuery query, CancellationToken cancellationToken)
        {
            // 네트워크처럼 잠깐 기다린다
            await UniTask.Delay(250, cancellationToken: cancellationToken);
            string text = (query.Text ?? "").Trim();
            return Enumerable.Range(1, GameCount)
                .Where(i => text.Length == 0 || Name(i).IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                .Where(i => query.GenreId == 0 || Genre(i).Id == query.GenreId)
                .Where(i => query.ThemeId == 0 || Theme(i).Id == query.ThemeId)
                .Where(i => query.PlatformId == 0 || Platform(i).Id == query.PlatformId)
                .Where(i => query.PerspectiveId == 0 || Perspective(i).Id == query.PerspectiveId)
                .Skip(query.Offset)
                .Take(query.Limit)
                .Select(Summary)
                .ToList();
        }

        // 가짜 상세 정보를 만든다
        public async UniTask<GameDetail> GetDetailAsync(long gameId, CancellationToken cancellationToken)
        {
            // 범위를 벗어나면 없는 게임으로 본다
            await UniTask.Delay(200, cancellationToken: cancellationToken);
            int i = (int)gameId;
            if (i < 1 || i > GameCount)
            {
                return null;
            }

            // 분류와 이미지를 규칙대로 채운다
            GameDetail detail = new GameDetail
            {
                Id = i,
                Name = Name(i),
                Summary = "[MOCK] 시연용 가짜 데이터입니다. 실제 IGDB 데이터가 아닙니다. 설정에서 IGDB 인증 정보를 넣으면 실제 데이터로 바뀝니다.",
                CoverImageId = $"{IgdbImage.MockPrefix}cover-{i}",
                ReleaseDate = new DateTime(2000 + i % 25, 1 + i % 12, 1),
                Rating = 50 + i % 50,
                Genres = new List<NamedItem> { Genre(i) },
                Themes = new List<NamedItem> { Theme(i) },
                Platforms = new List<NamedItem> { Platform(i) },
                PlayerPerspectives = new List<NamedItem> { Perspective(i) },
                Keywords = new List<NamedItem> { new NamedItem(1, "[MOCK] keyword") }
            };
            for (int s = 1; s <= 4; s++)
            {
                detail.Screenshots.Add(Media(MediaKind.Screenshot, i, s, detail.Name));
            }

            if (i % 3 != 0)
            {
                detail.Artworks.Add(Media(MediaKind.Artwork, i, 1, detail.Name));
                detail.Artworks.Add(Media(MediaKind.Artwork, i, 2, detail.Name));
            }

            detail.SimilarGames = new List<GameSummary> { Summary(i % GameCount + 1), Summary((i + 1) % GameCount + 1) };
            return detail;
        }

        // 가짜 필터 목록을 돌려준다
        public UniTask<FilterOptions> GetFilterOptionsAsync(CancellationToken cancellationToken)
        {
            return UniTask.FromResult(new FilterOptions
            {
                Genres = MockGenres.ToList(),
                Themes = MockThemes.ToList(),
                Platforms = MockPlatforms.ToList(),
                PlayerPerspectives = MockPerspectives.ToList()
            });
        }

        private static string Name(int i) => $"[MOCK] Sample Game {i:00}";
        private static NamedItem Genre(int i) => MockGenres[i % MockGenres.Length];
        private static NamedItem Theme(int i) => MockThemes[i % MockThemes.Length];
        private static NamedItem Platform(int i) => MockPlatforms[i % MockPlatforms.Length];
        private static NamedItem Perspective(int i) => MockPerspectives[(i / 2) % MockPerspectives.Length];

        // 목록 카드용 가짜 요약을 만든다
        private static GameSummary Summary(int i)
        {
            return new GameSummary
            {
                Id = i,
                Name = Name(i),
                CoverImageId = $"{IgdbImage.MockPrefix}cover-{i}",
                ReleaseDate = new DateTime(2000 + i % 25, 1 + i % 12, 1),
                Rating = 50 + i % 50,
                Genres = new List<string> { Genre(i).Name }
            };
        }

        // 가짜 이미지 정보를 만든다
        private static MediaAsset Media(MediaKind kind, int game, int index, string name)
        {
            return new MediaAsset
            {
                Kind = kind,
                ImageId = $"{IgdbImage.MockPrefix}{kind.ToString().ToLowerInvariant()}-{game}-{index}",
                Width = 1280,
                Height = 720,
                GameId = game,
                GameName = name
            };
        }
    }
}
