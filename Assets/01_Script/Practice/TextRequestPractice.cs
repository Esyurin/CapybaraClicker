using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// 인터넷 주소에서 글자를 받아 오는 연습 스크립트
public class TextRequestPractice : MonoBehaviour
{
    [SerializeField] private string _url = "https://www.google.com/humans.txt";

    private void Start()
    {
        StartCoroutine(GetText());
    }

    private IEnumerator GetText()
    {
        // 주소로 보낼 GET 요청을 만든다
        using UnityWebRequest request = UnityWebRequest.Get(_url);

        // 요청을 보내고 응답이 올 때까지 기다린다
        yield return request.SendWebRequest();

        // 실패했으면 이유를 남기고 끝낸다
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"글자를 받지 못했습니다: {request.result}, {request.error}");
            yield break;
        }

        // 받은 본문을 글자로 읽어 Console에 찍는다
        Debug.Log($"받은 글자: {request.downloadHandler.text}");
    }
}
