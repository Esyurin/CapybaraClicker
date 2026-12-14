using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine.Networking;

namespace GameAtlas.Infrastructure.Authentication
{
    // Twitch OAuth Client Credentials로 IGDB용 Access Token을 받아 만료 전까지 재사용하는 클래스
    public sealed class TwitchAuthService
    {
        private const string TokenUrl = "https://id.twitch.tv/oauth2/token";
        private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(5);

        private readonly IgdbCredentials _credentials;
        private string _accessToken;
        private DateTime _expiresAtUtc;
        private UniTask<string>? _pending;

        public TwitchAuthService(IgdbCredentials credentials)
        {
            _credentials = credentials;
            _credentials.Changed += Invalidate;
        }

        public bool HasValidToken => !string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _expiresAtUtc - RefreshMargin;
        public DateTime ExpiresAtUtc => _expiresAtUtc;

        // 유효한 토큰을 돌려준다. 만료됐거나 없으면 새로 받는다
        public async UniTask<string> GetTokenAsync(CancellationToken cancellationToken)
        {
            // 아직 쓸 수 있으면 그대로 돌려준다
            if (HasValidToken)
            {
                return _accessToken;
            }

            // 이미 받는 중이면 같은 요청을 기다린다
            if (_pending == null)
            {
                _pending = SharedTask.Share(RequestTokenAsync());
            }

            try
            {
                return await _pending.Value.AttachExternalCancellation(cancellationToken);
            }
            finally
            {
                if (_pending != null && _pending.Value.Status != UniTaskStatus.Pending)
                {
                    _pending = null;
                }
            }
        }

        // 서버가 401을 주면 토큰을 버려 다음 요청에서 새로 받게 한다
        public void Invalidate()
        {
            _accessToken = null;
            _expiresAtUtc = DateTime.MinValue;
        }

        // Twitch에 토큰을 요청한다. 비밀 값은 로그에 남기지 않는다
        private async UniTask<string> RequestTokenAsync()
        {
            // 인증 정보가 없으면 설정 방법을 안내하는 오류를 낸다
            if (!_credentials.IsComplete)
            {
                throw new IgdbAuthException("IGDB 인증 정보가 없습니다. 설정에서 Client ID와 Client Secret을 입력하거나 환경 변수를 지정하세요.");
            }

            // 쿼리 문자열 값은 URL 인코딩해 넣는다
            string url = $"{TokenUrl}?client_id={UnityWebRequest.EscapeURL(_credentials.ClientId)}" +
                         $"&client_secret={UnityWebRequest.EscapeURL(_credentials.ClientSecret)}&grant_type=client_credentials";
            using (UnityWebRequest request = UnityWebRequest.PostWwwForm(url, ""))
            {
                request.timeout = 20;
                try
                {
                    await request.SendWebRequest();
                }
                catch (UnityWebRequestException)
                {
                    // 상태 코드로 아래에서 가른다
                }

                // 실패 상태를 사용자에게 보일 문장으로 바꾼다
                if (request.result != UnityWebRequest.Result.Success)
                {
                    if (request.responseCode == 400 || request.responseCode == 401 || request.responseCode == 403)
                    {
                        throw new IgdbAuthException("Twitch 인증에 실패했습니다. Client ID와 Client Secret을 확인하세요.");
                    }

                    throw new IgdbAuthException($"Twitch 인증 서버에 연결하지 못했습니다. ({request.responseCode} {request.error})");
                }

                // 토큰과 만료 시각을 기억한다
                TokenResponse response = JsonConvert.DeserializeObject<TokenResponse>(request.downloadHandler.text);
                if (response == null || string.IsNullOrEmpty(response.AccessToken))
                {
                    throw new IgdbAuthException("Twitch 인증 응답을 읽지 못했습니다.");
                }

                _accessToken = response.AccessToken;
                _expiresAtUtc = DateTime.UtcNow.AddSeconds(response.ExpiresIn);
                return _accessToken;
            }
        }

        // Twitch 토큰 응답
        private sealed class TokenResponse
        {
            [JsonProperty("access_token")]
            public string AccessToken { get; set; }

            [JsonProperty("expires_in")]
            public long ExpiresIn { get; set; }
        }
    }

    // 인증 단계에서 난 오류. 화면에 메시지를 그대로 보여 준다
    public sealed class IgdbAuthException : Exception
    {
        public IgdbAuthException(string message) : base(message)
        {
        }
    }
}
