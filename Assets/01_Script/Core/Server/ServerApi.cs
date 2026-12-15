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
    public static async UniTask<ServerResponse> GetAsync(string path)
    {
        // 주소로 GET 요청을 만든다. using이 끝나면 요청이 잡고 있던 메모리를 돌려준다
        using (UnityWebRequest request = UnityWebRequest.Get(BaseUrl + path))
        {
            try
            {
                // 요청을 보내고 답이 올 때까지 기다린다. 그동안 게임은 멈추지 않는다
                await request.SendWebRequest();
            }
            catch (UnityWebRequestException exception)
            {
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

    public static async UniTask<ServerResponse> PostAsync(string path, string json, params long[] expectedStatusCodes)
    {
        string url = BaseUrl + path;
        using (UnityWebRequest request = UnityWebRequest.Post(url, json, "application/json"))
        {
            try
            {
                await request.SendWebRequest();
            }
            catch (UnityWebRequestException exception)
            {
                if (!expectedStatusCodes.Contains(request.responseCode))
                    Debug.LogError($"서버 요청에 실패했습니다: {path}, {exception.Error}");
            }

            return new ServerResponse(request.responseCode, request.downloadHandler.text);
        }
    }
}
