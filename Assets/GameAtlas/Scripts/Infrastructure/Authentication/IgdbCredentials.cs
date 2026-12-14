using System;

namespace GameAtlas.Infrastructure.Authentication
{
    // Twitch 앱의 Client ID와 Secret을 메모리에만 들고 있는 클래스. 디스크에 쓰지 않는다
    public sealed class IgdbCredentials
    {
        public const string ClientIdVariable = "IGDB_CLIENT_ID";
        public const string ClientSecretVariable = "IGDB_CLIENT_SECRET";

        public string ClientId { get; private set; } = "";
        public string ClientSecret { get; private set; } = "";
        public string Source { get; private set; } = "없음";

        public bool IsComplete => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);

        public event Action Changed;

        // 환경 변수에 인증 정보가 있으면 읽어 온다
        public bool TryLoadFromEnvironment()
        {
            // 프로세스·사용자 환경 변수 순으로 찾는다
            string id = ReadVariable(ClientIdVariable);
            string secret = ReadVariable(ClientSecretVariable);
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(secret))
            {
                return false;
            }

            Set(id, secret, "환경 변수");
            return true;
        }

        // 사용자가 화면에서 넣은 값을 이번 실행 동안만 쓴다
        public void Set(string clientId, string clientSecret, string source)
        {
            // 앞뒤 공백을 지우고 바뀌었음을 알린다
            ClientId = (clientId ?? "").Trim();
            ClientSecret = (clientSecret ?? "").Trim();
            Source = source;
            Changed?.Invoke();
        }

        // 메모리에서 인증 정보를 지운다
        public void Clear()
        {
            Set("", "", "없음");
        }

        // 프로세스 환경 변수가 없으면 사용자 환경 변수를 본다
        private static string ReadVariable(string name)
        {
            string value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
            {
                value = Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User);
            }

            return value;
        }
    }
}
