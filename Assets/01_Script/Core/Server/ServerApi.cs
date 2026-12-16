using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// 게임 서버에 요청을 보내고 응답을 돌려주는 정적 클래스. 서버를 부르는 코드는 모두 이곳을 거친다
public static class ServerApi
{
    // 내 컴퓨터에서 켠 게임 서버의 주소
    private const string BaseUrl = "http://127.0.0.1:8000";

    // GET 요청을 보내고, 답이 오면 상태 코드와 본문을 돌려준다
    // timeoutSeconds: 응답을 기다리는 최대 시간(초). 0이면 제한이 없다
    // logError: false면 실패해도 오류를 남기지 않는다. 이때는 부르는 쪽이 직접 로그를 남긴다
    public static async UniTask<ServerResponse> GetAsync(string path, int timeoutSeconds = 0, bool logError = true)
    {
        // 주소로 GET 요청을 만든다. using이 끝나면 요청이 잡고 있던 메모리를 돌려준다
        using (UnityWebRequest request = UnityWebRequest.Get(BaseUrl + path))
        {
            // 대기 시간을 정했으면 그 시간이 지나도 답이 없을 때 요청을 끊는다. 이때 상태 코드는 0이다
            if (timeoutSeconds > 0)
                request.timeout = timeoutSeconds;

            try
            {
                // 요청을 보내고 답이 올 때까지 기다린다. 그동안 게임은 멈추지 않는다
                await request.SendWebRequest();
            }
            catch (UnityWebRequestException exception)
            {
                // 오류를 남기기로 했을 때만 실패를 오류로 남긴다
                if (logError)
                    Debug.LogError($"서버 요청에 실패했습니다: {path}, {exception.Error}");
            }

            // 상태 코드와 본문을 돌려준다. 서버에 닿지 못했으면 상태 코드가 0이다
            return new ServerResponse(request.responseCode, request.downloadHandler.text);
        }
    }

    public static UniTask<ServerResponse> GetAsync(string path, Dictionary<string, string> parameters)
    {
        foreach (KeyValuePair<string, string> pair in parameters)
        {
            string separator = path.Contains("?") ? "&" : "?";
            string key = UnityWebRequest.EscapeURL(pair.Key);
            string value = UnityWebRequest.EscapeURL(pair.Value);
            path += $"{separator}{key}={value}";
        }

        return GetAsync(path);
    }

    // POST 요청을 보내고, 답이 오면 상태 코드와 본문을 돌려준다
    // expectedStatusCodes: 실패여도 오류를 남기지 않을 상태 코드 목록
    public static UniTask<ServerResponse> PostAsync(string path, string json, params long[] expectedStatusCodes)
    {
        // 오류 로그를 켜고 예상 상태 코드 목록을 넘겨 보낸다
        return SendPostAsync(path, json, true, expectedStatusCodes);
    }

    // POST 요청을 보내고, 답이 오면 상태 코드와 본문을 돌려준다
    // logError: false면 실패해도 오류를 남기지 않는다. 이때는 부르는 쪽이 직접 로그를 남긴다
    public static UniTask<ServerResponse> PostAsync(string path, string json, bool logError)
    {
        // 받은 로그 여부와 빈 예상 상태 코드 목록을 넘겨 보낸다
        return SendPostAsync(path, json, logError, Array.Empty<long>());
    }

    private static async UniTask<ServerResponse> SendPostAsync(string path, string json, bool logError, long[] expectedStatusCodes)
    {
        // 주소로 JSON 본문 POST 요청을 만든다. using이 끝나면 요청이 잡고 있던 메모리를 돌려준다
        string url = BaseUrl + path;
        using (UnityWebRequest request = UnityWebRequest.Post(url, json, "application/json"))
        {
            try
            {
                // 요청을 보내고 답이 올 때까지 기다린다
                await request.SendWebRequest();
            }
            catch (UnityWebRequestException exception)
            {
                // 오류를 남기기로 했고 예상한 상태 코드가 아닐 때만 오류로 남긴다
                if (logError && !expectedStatusCodes.Contains(request.responseCode))
                    Debug.LogError($"서버 요청에 실패했습니다: {path}, {exception.Error}");
            }

            // 상태 코드와 본문을 돌려준다. 서버에 닿지 못했으면 상태 코드가 0이다
            return new ServerResponse(request.responseCode, request.downloadHandler.text);
        }
    }
}
