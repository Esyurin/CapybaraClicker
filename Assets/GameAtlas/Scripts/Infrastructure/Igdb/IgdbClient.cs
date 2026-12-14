using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameAtlas.Infrastructure.Authentication;
using UnityEngine;
using UnityEngine.Networking;

namespace GameAtlas.Infrastructure.Igdb
{
    // IGDB v4에 Apicalypse 쿼리를 POST하는 HTTP 클라이언트. 요청 제한, 중복 요청, 응답 캐시를 맡는다
    public sealed class IgdbClient
    {
        private const string BaseUrl = "https://api.igdb.com/v4/";
        private const int MaxOpenRequests = 8;
        private const int MinIntervalMs = 260;
        private const int MaxRetries = 3;
        private const int MaxCachedResponses = 300;

        private readonly TwitchAuthService _auth;
        private readonly IgdbCredentials _credentials;
        private readonly Dictionary<string, string> _responseCache = new Dictionary<string, string>();
        private readonly Dictionary<string, UniTask<string>> _inFlight = new Dictionary<string, UniTask<string>>();
        private readonly CancellationToken _lifetime;
        private int _openRequests;
        private float _nextSlotTime;

        public IgdbClient(TwitchAuthService auth, IgdbCredentials credentials, CancellationToken lifetime)
        {
            _auth = auth;
            _credentials = credentials;
            _lifetime = lifetime;
        }

        // 엔드포인트에 쿼리를 보내고 JSON 본문을 돌려준다. 같은 요청은 한 번만 보낸다
        public async UniTask<string> PostAsync(string endpoint, string body, CancellationToken cancellationToken)
        {
            // 이미 받은 응답이면 바로 돌려준다
            string key = endpoint + "\n" + body;
            if (_responseCache.TryGetValue(key, out string cached))
            {
                return cached;
            }

            // 같은 요청이 진행 중이면 그 결과를 함께 기다린다
            if (!_inFlight.TryGetValue(key, out UniTask<string> task))
            {
                task = SharedTask.Share(SendWithRetryAsync(endpoint, body, key));
                if (task.Status == UniTaskStatus.Pending)
                {
                    _inFlight[key] = task;
                }
            }

            return await task.AttachExternalCancellation(cancellationToken);
        }

        // 메모리 응답 캐시를 비운다
        public void ClearCache()
        {
            _responseCache.Clear();
        }

        // 429와 401을 처리하며 요청을 보낸다
        private async UniTask<string> SendWithRetryAsync(string endpoint, string body, string key)
        {
            try
            {
                for (int attempt = 0; ; attempt++)
                {
                    // 토큰을 받고 요청 슬롯을 얻는다
                    string token = await _auth.GetTokenAsync(_lifetime);
                    await AcquireSlotAsync();
                    long status;
                    string text;
                    string error;
                    try
                    {
                        (status, text, error) = await SendOnceAsync(endpoint, body, token);
                    }
                    finally
                    {
                        _openRequests--;
                    }

                    // 성공하면 캐시에 넣고 돌려준다
                    if (status >= 200 && status < 300)
                    {
                        if (_responseCache.Count >= MaxCachedResponses)
                        {
                            _responseCache.Clear();
                        }

                        _responseCache[key] = text;
                        return text;
                    }

                    // 토큰이 만료됐으면 버리고 한 번 더 시도한다
                    if (status == 401 && attempt < 1)
                    {
                        _auth.Invalidate();
                        continue;
                    }

                    // 요청 제한에 걸리면 잠시 쉬고 다시 보낸다
                    if (status == 429 && attempt < MaxRetries)
                    {
                        await UniTask.Delay(1000 * (attempt + 1), cancellationToken: _lifetime);
                        continue;
                    }

                    throw new IgdbException(DescribeFailure(status, error), status);
                }
            }
            finally
            {
                _inFlight.Remove(key);
            }
        }

        // 초당 4회, 동시 8개 제한을 넘지 않도록 기다린다
        private async UniTask AcquireSlotAsync()
        {
            while (true)
            {
                // 열린 요청 수와 마지막 시작 시각을 함께 본다
                float now = Time.realtimeSinceStartup;
                if (_openRequests < MaxOpenRequests && now >= _nextSlotTime)
                {
                    _openRequests++;
                    _nextSlotTime = now + MinIntervalMs / 1000f;
                    return;
                }

                await UniTask.Delay(50, DelayType.Realtime, cancellationToken: _lifetime);
            }
        }

        // 요청 한 번을 보내고 상태 코드와 본문을 돌려준다
        private async UniTask<(long, string, string)> SendOnceAsync(string endpoint, string body, string token)
        {
            using (UnityWebRequest request = new UnityWebRequest(BaseUrl + endpoint, UnityWebRequest.kHttpVerbPOST))
            {
                // 본문과 IGDB 필수 헤더를 넣는다
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Client-ID", _credentials.ClientId);
                request.SetRequestHeader("Authorization", "Bearer " + token);
                request.SetRequestHeader("Accept", "application/json");
                request.SetRequestHeader("Content-Type", "text/plain");
                request.timeout = 30;
                try
                {
                    await request.SendWebRequest().WithCancellation(_lifetime);
                }
                catch (UnityWebRequestException)
                {
                    // 상태 코드로 호출한 쪽에서 가른다
                }

                return (request.responseCode, request.downloadHandler?.text, request.error);
            }
        }

        // 상태 코드를 사용자에게 보일 문장으로 바꾼다
        private static string DescribeFailure(long status, string error)
        {
            switch (status)
            {
                case 0:
                    return "IGDB 서버에 연결하지 못했습니다. 인터넷 연결을 확인하세요.";
                case 400:
                    return "IGDB가 요청을 거부했습니다. (400 잘못된 쿼리)";
                case 401:
                case 403:
                    return "IGDB 인증이 거부되었습니다. Client ID와 Secret을 확인하세요.";
                case 429:
                    return "IGDB 요청 제한에 걸렸습니다. 잠시 후 다시 시도하세요.";
                default:
                    return $"IGDB 요청이 실패했습니다. ({status} {error})";
            }
        }
    }

    // IGDB 요청 실패. 상태 코드를 함께 가진다
    public sealed class IgdbException : Exception
    {
        public long Status { get; }

        public IgdbException(string message, long status) : base(message)
        {
            Status = status;
        }
    }
}
