using System.IO;
using UnityEngine;

namespace GameAtlas.Core
{
    // persistentDataPath 아래 GameAtlas 전용 폴더 경로. 사용자 데이터와 캐시를 나눈다
    public static class AppPaths
    {
        public static string Root => Path.Combine(Application.persistentDataPath, "GameAtlas");
        public static string Data => Path.Combine(Root, "Data");
        public static string Cache => Path.Combine(Root, "Cache");
        public static string ImageCache => Path.Combine(Cache, "Images");
        public static string MetadataCache => Path.Combine(Cache, "Metadata");

        // 필요한 폴더를 모두 만든다
        public static void EnsureCreated()
        {
            Directory.CreateDirectory(Data);
            Directory.CreateDirectory(ImageCache);
            Directory.CreateDirectory(MetadataCache);
        }
    }
}
