using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;

// 서버에서 출석 보상표 JSON을 받아 파서에 넘기고, 결과를 성공 또는 실패로 알리는 로더
public class ServerAttendanceRewardLoader
{
    private const int TimeoutSeconds = 5;

    private readonly string _url;

    public ServerAttendanceRewardLoader(string url)
    {
        // 받을 주소를 들고 있는다
        _url = url;
    }

    public IEnumerator Load(Action<IReadOnlyList<AttendanceReward>> onLoaded, Action<string> onFailed)
    {
        // 주소가 비어 있으면 요청을 만들지 않고 실패로 알린다
        if (string.IsNullOrWhiteSpace(_url))
        {
            onFailed("주소가 비어 있습니다.");
            yield break;
        }

        // 요청을 만들고 보낸다. 이 순간의 예외만 잡아 실패로 알린다(yield는 try 밖에 둔다)
        UnityWebRequest request = null;
        UnityWebRequestAsyncOperation operation;
        try
        {
            request = UnityWebRequest.Get(_url);
            request.timeout = TimeoutSeconds;
            operation = request.SendWebRequest();
        }
        catch (Exception exception)
        {
            // 만들다 만 요청을 정리하고 실패로 알린다(HTTP 차단, 주소 형식 오류 등)
            request?.Dispose();
            onFailed($"요청을 시작하지 못함: {exception.Message}");
            yield break;
        }

        using (request)
        {
            // 응답이나 시간 초과까지 기다린다
            yield return operation;

            // 서버가 실패 상태 코드로 답했으면 실패로 알린다
            if (request.result == UnityWebRequest.Result.ProtocolError)
            {
                onFailed($"상태 코드 {request.responseCode}");
                yield break;
            }

            // 서버에 닿지 못했으면(꺼짐, 주소 없음, 시간 초과) 실패로 알린다
            if (request.result != UnityWebRequest.Result.Success)
            {
                onFailed($"서버에 닿지 못함: {request.error}");
                yield break;
            }

            // 본문을 보상 7줄로 바꾼다. 형식이 틀리면 실패로 알린다
            if (!AttendanceRewardJsonParser.TryParse(request.downloadHandler.text, out IReadOnlyList<AttendanceReward> rewards, out string error))
            {
                onFailed($"형식 오류: {error}");
                yield break;
            }

            // 보상 7줄로 성공을 알린다
            onLoaded(rewards);
        }
    }
}
