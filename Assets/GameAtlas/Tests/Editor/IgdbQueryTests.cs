using GameAtlas.Infrastructure.Igdb;
using GameAtlas.Models;
using NUnit.Framework;

namespace GameAtlas.Tests
{
    // 검색어 이스케이프와 이미지 주소 규칙을 확인하는 테스트
    public sealed class IgdbQueryTests
    {
        [Test]
        public void Quote_RemovesCharactersThatBreakQuery()
        {
            string quoted = IgdbQuery.Quote("zelda\"; fields *; \\");

            Assert.AreEqual("\"zelda   fields *   \"", quoted);
        }

        [Test]
        public void Quote_TrimsLongInput()
        {
            string quoted = IgdbQuery.Quote(new string('a', 200));

            Assert.AreEqual(IgdbQuery.MaxSearchLength + 2, quoted.Length);
        }

        [Test]
        public void BuildUrl_UsesOfficialImageHost()
        {
            Assert.AreEqual("https://images.igdb.com/igdb/image/upload/t_cover_big/co1wyy.jpg", IgdbImage.BuildUrl("co1wyy", IgdbImage.CoverBig));
            Assert.AreEqual(IgdbImage.ScreenshotMed, IgdbImage.ThumbnailSize(MediaKind.Artwork));
        }
    }
}
