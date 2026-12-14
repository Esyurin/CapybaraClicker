using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameAtlas.Infrastructure.Igdb;
using GameAtlas.Models;
using Newtonsoft.Json;

namespace GameAtlas.Features.Explore
{
    // IGDB에 쿼리를 보내고 응답 DTO를 앱 모델로 바꾸는 데이터 소스
    public sealed class IgdbCatalogSource : IGameCatalogSource
    {
        private const string SummaryFields = "fields name,cover.image_id,first_release_date,total_rating,genres.name;";

        private const string DetailFields =
            "fields name,summary,storyline,url,first_release_date,total_rating,cover.image_id," +
            "genres.name,themes.name,keywords.name,platforms.name,player_perspectives.name,game_modes.name,game_engines.name," +
            "involved_companies.developer,involved_companies.publisher,involved_companies.company.name," +
            "screenshots.image_id,screenshots.width,screenshots.height," +
            "artworks.image_id,artworks.width,artworks.height," +
            "similar_games.name,similar_games.cover.image_id,similar_games.first_release_date;";

        // game_types: 0 본편, 1 DLC, 2 확장팩, 4 단독 확장팩, 6 에피소드, 7 시즌, 8 리메이크, 9 리마스터, 10 확장판
        private static readonly long[] ReferenceGameTypes = { 0, 1, 2, 4, 6, 7, 8, 9, 10 };

        private readonly IgdbClient _client;

        public IgdbCatalogSource(IgdbClient client)
        {
            _client = client;
        }

        public bool IsMock => false;

        // 검색어가 있으면 search, 없으면 평가 수 순으로 인기 게임을 가져온다
        public async UniTask<List<GameSummary>> SearchAsync(GameQuery query, CancellationToken cancellationToken)
        {
            // 필터 조건을 where 절로 모은다
            List<string> conditions = new List<string>();
            AddFilter(conditions, "genres", query.GenreId);
            AddFilter(conditions, "themes", query.ThemeId);
            AddFilter(conditions, "platforms", query.PlatformId);
            AddFilter(conditions, "player_perspectives", query.PerspectiveId);

            // 모드·번들·이식판·포크·팩·업데이트와 에디션(version_parent)은 빼고 본편 계열만 남긴다
            conditions.Add($"game_type = {IgdbQuery.IdList(ReferenceGameTypes)}");
            conditions.Add("version_parent = null");

            // 검색어 유무에 따라 쿼리를 만든다. search는 sort와 함께 쓸 수 없다
            StringBuilder body = new StringBuilder();
            bool hasText = !string.IsNullOrWhiteSpace(query.Text);
            if (hasText)
            {
                body.Append("search ").Append(IgdbQuery.Quote(query.Text)).Append(';');
            }
            else
            {
                conditions.Add("total_rating_count >= 5");
            }

            body.Append(SummaryFields);
            if (conditions.Count > 0)
            {
                body.Append("where ").Append(string.Join(" & ", conditions)).Append(';');
            }

            if (!hasText)
            {
                body.Append("sort total_rating_count desc;");
            }

            body.Append($"limit {Math.Clamp(query.Limit, 1, 500)};offset {Math.Max(0, query.Offset)};");

            // 요청하고 목록 모델로 바꾼다
            string json = await _client.PostAsync("games", body.ToString(), cancellationToken);
            List<IgdbGameDto> games = JsonConvert.DeserializeObject<List<IgdbGameDto>>(json) ?? new List<IgdbGameDto>();
            return games.Select(ToSummary).ToList();
        }

        // 게임 하나의 상세 정보를 가져온다
        public async UniTask<GameDetail> GetDetailAsync(long gameId, CancellationToken cancellationToken)
        {
            // ID로 한 건만 요청한다
            string body = DetailFields + $"where id = {gameId};limit 1;";
            string json = await _client.PostAsync("games", body, cancellationToken);
            List<IgdbGameDto> games = JsonConvert.DeserializeObject<List<IgdbGameDto>>(json);
            if (games == null || games.Count == 0)
            {
                return null;
            }

            return ToDetail(games[0]);
        }

        // 필터 드롭다운에 쓸 목록 네 개를 가져온다
        public async UniTask<FilterOptions> GetFilterOptionsAsync(CancellationToken cancellationToken)
        {
            // 네 엔드포인트를 차례로 부른다. 요청 제한은 클라이언트가 지킨다
            FilterOptions options = new FilterOptions();
            options.Genres = await GetNamedListAsync("genres", cancellationToken);
            options.Themes = await GetNamedListAsync("themes", cancellationToken);
            options.Platforms = await GetNamedListAsync("platforms", cancellationToken);
            options.PlayerPerspectives = await GetNamedListAsync("player_perspectives", cancellationToken);
            return options;
        }

        // 이름 목록 엔드포인트 하나를 이름순으로 가져온다
        private async UniTask<List<NamedItem>> GetNamedListAsync(string endpoint, CancellationToken cancellationToken)
        {
            string json = await _client.PostAsync(endpoint, "fields name;sort name asc;limit 500;", cancellationToken);
            List<IgdbNamedDto> items = JsonConvert.DeserializeObject<List<IgdbNamedDto>>(json) ?? new List<IgdbNamedDto>();
            return items.Where(i => !string.IsNullOrEmpty(i.Name)).Select(i => new NamedItem(i.Id, i.Name)).ToList();
        }

        // 0이 아닌 필터만 where 조건으로 넣는다
        private static void AddFilter(List<string> conditions, string field, long id)
        {
            if (id > 0)
            {
                conditions.Add($"{field} = ({id})");
            }
        }

        // DTO를 목록 카드 모델로 바꾼다
        private static GameSummary ToSummary(IgdbGameDto dto)
        {
            return new GameSummary
            {
                Id = dto.Id,
                Name = dto.Name ?? "(이름 없음)",
                CoverImageId = dto.Cover?.ImageId,
                ReleaseDate = ToDate(dto.FirstReleaseDate),
                Rating = dto.TotalRating,
                Genres = dto.Genres?.Select(g => g.Name).Where(n => n != null).ToList() ?? new List<string>()
            };
        }

        // DTO를 상세 모델로 바꾼다
        private static GameDetail ToDetail(IgdbGameDto dto)
        {
            // 기본 정보와 이름 목록을 옮긴다
            GameDetail detail = new GameDetail
            {
                Id = dto.Id,
                Name = dto.Name ?? "(이름 없음)",
                Summary = dto.Summary,
                Storyline = dto.Storyline,
                Url = dto.Url,
                CoverImageId = dto.Cover?.ImageId,
                ReleaseDate = ToDate(dto.FirstReleaseDate),
                Rating = dto.TotalRating,
                Genres = ToNamed(dto.Genres),
                Themes = ToNamed(dto.Themes),
                Keywords = ToNamed(dto.Keywords),
                Platforms = ToNamed(dto.Platforms),
                PlayerPerspectives = ToNamed(dto.PlayerPerspectives),
                GameModes = ToNamed(dto.GameModes),
                GameEngines = ToNamed(dto.GameEngines)
            };

            // 참여 회사를 개발사와 퍼블리셔로 나눈다
            foreach (IgdbInvolvedCompanyDto involved in dto.InvolvedCompanies ?? new List<IgdbInvolvedCompanyDto>())
            {
                if (involved.Company == null)
                {
                    continue;
                }

                NamedItem company = new NamedItem(involved.Company.Id, involved.Company.Name);
                if (involved.Developer)
                {
                    detail.Developers.Add(company);
                }

                if (involved.Publisher)
                {
                    detail.Publishers.Add(company);
                }
            }

            // 이미지와 유사 게임을 옮긴다
            detail.Screenshots = ToMedia(dto.Screenshots, MediaKind.Screenshot, detail);
            detail.Artworks = ToMedia(dto.Artworks, MediaKind.Artwork, detail);
            detail.SimilarGames = dto.SimilarGames?.Select(ToSummary).ToList() ?? new List<GameSummary>();
            return detail;
        }

        // 이름 DTO 목록을 모델 목록으로 바꾼다
        private static List<NamedItem> ToNamed(List<IgdbNamedDto> items)
        {
            return items?.Where(i => i.Name != null).Select(i => new NamedItem(i.Id, i.Name)).ToList() ?? new List<NamedItem>();
        }

        // 이미지 DTO 목록을 MediaAsset 목록으로 바꾼다
        private static List<MediaAsset> ToMedia(List<IgdbImageDto> images, MediaKind kind, GameDetail game)
        {
            return images?.Where(i => !string.IsNullOrEmpty(i.ImageId)).Select(i => new MediaAsset
            {
                Kind = kind,
                ImageId = i.ImageId,
                Width = i.Width,
                Height = i.Height,
                GameId = game.Id,
                GameName = game.Name
            }).ToList() ?? new List<MediaAsset>();
        }

        // 유닉스 초를 날짜로 바꾼다
        private static DateTime? ToDate(long? unixSeconds)
        {
            if (!unixSeconds.HasValue)
            {
                return null;
            }

            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds.Value).UtcDateTime;
        }
    }
}
