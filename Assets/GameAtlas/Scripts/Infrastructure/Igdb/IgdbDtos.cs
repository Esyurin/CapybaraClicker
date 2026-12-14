using System.Collections.Generic;
using Newtonsoft.Json;

namespace GameAtlas.Infrastructure.Igdb
{
    // IGDB 응답 JSON을 그대로 받는 DTO 모음. 화면은 이 타입 대신 Models의 타입을 쓴다
    public sealed class IgdbNamedDto
    {
        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }
    }

    // 커버·스크린샷·아트워크 공통 이미지 DTO
    public sealed class IgdbImageDto
    {
        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("image_id")]
        public string ImageId { get; set; }

        [JsonProperty("width")]
        public int Width { get; set; }

        [JsonProperty("height")]
        public int Height { get; set; }
    }

    // 게임 참여 회사 DTO
    public sealed class IgdbInvolvedCompanyDto
    {
        [JsonProperty("developer")]
        public bool Developer { get; set; }

        [JsonProperty("publisher")]
        public bool Publisher { get; set; }

        [JsonProperty("company")]
        public IgdbNamedDto Company { get; set; }
    }

    // 게임 DTO. 요청한 필드만 채워진다
    public sealed class IgdbGameDto
    {
        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("summary")]
        public string Summary { get; set; }

        [JsonProperty("storyline")]
        public string Storyline { get; set; }

        [JsonProperty("url")]
        public string Url { get; set; }

        [JsonProperty("first_release_date")]
        public long? FirstReleaseDate { get; set; }

        [JsonProperty("total_rating")]
        public double? TotalRating { get; set; }

        [JsonProperty("cover")]
        public IgdbImageDto Cover { get; set; }

        [JsonProperty("genres")]
        public List<IgdbNamedDto> Genres { get; set; }

        [JsonProperty("themes")]
        public List<IgdbNamedDto> Themes { get; set; }

        [JsonProperty("keywords")]
        public List<IgdbNamedDto> Keywords { get; set; }

        [JsonProperty("platforms")]
        public List<IgdbNamedDto> Platforms { get; set; }

        [JsonProperty("player_perspectives")]
        public List<IgdbNamedDto> PlayerPerspectives { get; set; }

        [JsonProperty("game_modes")]
        public List<IgdbNamedDto> GameModes { get; set; }

        [JsonProperty("game_engines")]
        public List<IgdbNamedDto> GameEngines { get; set; }

        [JsonProperty("involved_companies")]
        public List<IgdbInvolvedCompanyDto> InvolvedCompanies { get; set; }

        [JsonProperty("screenshots")]
        public List<IgdbImageDto> Screenshots { get; set; }

        [JsonProperty("artworks")]
        public List<IgdbImageDto> Artworks { get; set; }

        [JsonProperty("similar_games")]
        public List<IgdbGameDto> SimilarGames { get; set; }
    }
}
