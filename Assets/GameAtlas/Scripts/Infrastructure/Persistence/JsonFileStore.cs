using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace GameAtlas.Infrastructure.Persistence
{
    // 한 폴더 안의 JSON 파일을 읽고 쓰는 저장소. 임시 파일에 먼저 쓰고 바꿔치기해 파일이 깨지지 않게 한다
    public sealed class JsonFileStore
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
            DateTimeZoneHandling = DateTimeZoneHandling.Utc,
            Converters = { new Newtonsoft.Json.Converters.StringEnumConverter() }
        };

        public JsonFileStore(string directory)
        {
            Directory = directory;
        }

        public string Directory { get; }

        // 파일을 읽어 객체로 바꾼다. 없으면 false, 깨졌으면 백업하고 오류 문장을 돌려준다
        public bool TryLoad<T>(string fileName, out T value, out string error)
        {
            value = default;
            error = null;
            string path = Path.Combine(Directory, fileName);
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                // 읽고 역직렬화한다
                value = JsonConvert.DeserializeObject<T>(File.ReadAllText(path), Settings);
                return value != null;
            }
            catch (Exception exception) when (exception is JsonException || exception is IOException || exception is UnauthorizedAccessException)
            {
                // 깨진 파일은 덮어쓰지 않도록 이름을 바꿔 남긴다
                error = $"{fileName}을(를) 읽지 못했습니다: {exception.Message}";
                Debug.LogWarning($"[GameAtlas] {error}");
                if (exception is JsonException)
                {
                    TryBackupCorrupted(path);
                }

                return false;
            }
        }

        // 객체를 JSON으로 저장한다. 임시 파일에 쓴 뒤 원본과 바꾼다
        public bool TrySave<T>(string fileName, T value, out string error)
        {
            error = null;
            string path = Path.Combine(Directory, fileName);
            string tempPath = path + ".tmp";
            try
            {
                // 폴더를 만들고 임시 파일에 쓴다
                System.IO.Directory.CreateDirectory(Directory);
                File.WriteAllText(tempPath, JsonConvert.SerializeObject(value, Settings));

                // 원본이 있으면 백업을 남기며 바꾸고, 없으면 옮긴다
                if (File.Exists(path))
                {
                    File.Replace(tempPath, path, path + ".bak");
                }
                else
                {
                    File.Move(tempPath, path);
                }

                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is JsonException)
            {
                error = $"{fileName}을(를) 저장하지 못했습니다: {exception.Message}";
                Debug.LogError($"[GameAtlas] {error}");
                return false;
            }
        }

        // 깨진 파일을 시각을 붙인 이름으로 옮긴다
        private static void TryBackupCorrupted(string path)
        {
            try
            {
                File.Move(path, $"{path}.corrupt-{DateTime.Now:yyyyMMddHHmmss}");
            }
            catch (IOException)
            {
                // 백업에 실패해도 앱은 빈 데이터로 계속 간다
            }
        }
    }
}
