using GameAtlas.Infrastructure.Igdb;
using GameAtlas.Models;

namespace GameAtlas.Features.Workspace
{
    // 게임·이미지 정보로 저장할 레퍼런스 초안을 만드는 도우미
    public static class ReferenceFactory
    {
        // 게임 자체를 가리키는 레퍼런스
        public static Reference ForGame(long gameId, string gameName, string coverImageId, string sourceUrl, bool isMock)
        {
            return new Reference
            {
                Type = ReferenceType.Game,
                GameId = gameId,
                GameName = gameName,
                ImageId = coverImageId,
                ImageKind = string.IsNullOrEmpty(coverImageId) ? (MediaKind?)null : MediaKind.Cover,
                ImageUrl = string.IsNullOrEmpty(coverImageId) || isMock ? null : IgdbImage.BuildUrl(coverImageId, IgdbImage.CoverBig),
                SourceUrl = sourceUrl,
                IsMock = isMock
            };
        }

        // 스크린샷·아트워크 한 장을 가리키는 레퍼런스
        public static Reference ForImage(MediaAsset media, string gameSourceUrl, bool isMock)
        {
            return new Reference
            {
                Type = ReferenceType.Image,
                GameId = media.GameId,
                GameName = media.GameName,
                ImageId = media.ImageId,
                ImageKind = media.Kind,
                ImageUrl = isMock ? null : IgdbImage.BuildUrl(media.ImageId, "original"),
                SourceUrl = gameSourceUrl,
                IsMock = isMock
            };
        }
    }
}
