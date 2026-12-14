using System;
using System.Collections.Generic;

namespace GameAtlas.Models
{
    // 이미지 종류. IGDB가 주는 구분(커버·스크린샷·아트워크)만 쓴다
    public enum MediaKind
    {
        Cover,
        Screenshot,
        Artwork
    }

    // 이름만 가진 IGDB 항목(장르·테마·키워드·플랫폼·시점·모드·엔진·회사)
    public sealed class NamedItem
    {
        public long Id;
        public string Name;

        public NamedItem(long id, string name)
        {
            Id = id;
            Name = name;
        }
    }

    // 게임의 이미지 한 장. 이미지 ID로 공식 URL을 만든다
    public sealed class MediaAsset
    {
        public MediaKind Kind;
        public string ImageId;
        public int Width;
        public int Height;
        public long GameId;
        public string GameName;
    }

    // 목록 카드에 쓰는 가벼운 게임 정보
    public sealed class GameSummary
    {
        public long Id;
        public string Name;
        public string CoverImageId;
        public DateTime? ReleaseDate;
        public double? Rating;
        public List<string> Genres = new List<string>();
    }

    // 상세 페이지에 쓰는 게임 정보
    public sealed class GameDetail
    {
        public long Id;
        public string Name;
        public string Summary;
        public string Storyline;
        public string Url;
        public string CoverImageId;
        public DateTime? ReleaseDate;
        public double? Rating;
        public List<NamedItem> Genres = new List<NamedItem>();
        public List<NamedItem> Themes = new List<NamedItem>();
        public List<NamedItem> Keywords = new List<NamedItem>();
        public List<NamedItem> Platforms = new List<NamedItem>();
        public List<NamedItem> PlayerPerspectives = new List<NamedItem>();
        public List<NamedItem> GameModes = new List<NamedItem>();
        public List<NamedItem> GameEngines = new List<NamedItem>();
        public List<NamedItem> Developers = new List<NamedItem>();
        public List<NamedItem> Publishers = new List<NamedItem>();
        public List<MediaAsset> Screenshots = new List<MediaAsset>();
        public List<MediaAsset> Artworks = new List<MediaAsset>();
        public List<GameSummary> SimilarGames = new List<GameSummary>();
    }

    // Explore 검색 조건. 필터는 분류마다 하나씩 고른다(0이면 고르지 않음)
    public sealed class GameQuery
    {
        public string Text = "";
        public long GenreId;
        public long ThemeId;
        public long PlatformId;
        public long PerspectiveId;
        public int Offset;
        public int Limit = 30;

        // 같은 조건이면 같은 문자열이 나오도록 키를 만든다
        public string ToKey()
        {
            return $"{Text}|{GenreId}|{ThemeId}|{PlatformId}|{PerspectiveId}|{Offset}|{Limit}";
        }
    }

    // 필터 드롭다운에 채울 목록 묶음
    public sealed class FilterOptions
    {
        public List<NamedItem> Genres = new List<NamedItem>();
        public List<NamedItem> Themes = new List<NamedItem>();
        public List<NamedItem> Platforms = new List<NamedItem>();
        public List<NamedItem> PlayerPerspectives = new List<NamedItem>();
    }
}
