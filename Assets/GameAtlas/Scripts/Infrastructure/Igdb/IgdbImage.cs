using GameAtlas.Models;

namespace GameAtlas.Infrastructure.Igdb
{
    // IGDB 이미지 ID로 공식 이미지 주소를 만드는 도우미
    public static class IgdbImage
    {
        public const string CoverBig = "cover_big";
        public const string ScreenshotMed = "screenshot_med";
        public const string ScreenshotBig = "screenshot_big";
        public const string Hd = "1080p";
        public const string MockPrefix = "mock-";

        // 크기 이름과 이미지 ID로 jpg 주소를 만든다
        public static string BuildUrl(string imageId, string size)
        {
            return $"https://images.igdb.com/igdb/image/upload/t_{size}/{imageId}.jpg";
        }

        // 목록 썸네일에 맞는 크기 이름을 고른다
        public static string ThumbnailSize(MediaKind kind)
        {
            return kind == MediaKind.Cover ? CoverBig : ScreenshotMed;
        }

        // Mock 데이터가 만든 가짜 이미지 ID인지 확인한다
        public static bool IsMock(string imageId)
        {
            return imageId != null && imageId.StartsWith(MockPrefix);
        }
    }
}
