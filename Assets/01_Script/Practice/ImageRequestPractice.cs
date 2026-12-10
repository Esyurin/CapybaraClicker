using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

// 인터넷 주소에서 이미지를 받아 화면에 띄우는 연습 스크립트
public class ImageRequestPractice : MonoBehaviour
{
    [SerializeField] private string _url = "https://www.google.com/images/branding/googlelogo/2x/googlelogo_color_272x92dp.png";
    [SerializeField] private RawImage _rawImage;

    private void Start()
    {
        StartCoroutine(GetImage());
    }

    private IEnumerator GetImage()
    {
        // 본문을 텍스처로 받는 GET 요청을 만든다
        using UnityWebRequest request = UnityWebRequestTexture.GetTexture(_url);

        // 요청을 보내고 응답이 올 때까지 기다린다
        yield return request.SendWebRequest();

        // 실패했으면 이유를 남기고 끝낸다
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"이미지를 받지 못했습니다: {request.result}, {request.error}");
            yield break;
        }

        // 받은 본문을 텍스처로 꺼내 화면의 RawImage에 넣는다
        Texture2D texture = DownloadHandlerTexture.GetContent(request);
        _rawImage.texture = texture;

        // RawImage 크기를 받은 이미지 크기에 맞춘다
        _rawImage.SetNativeSize();
        Debug.Log($"받은 이미지 크기: {texture.width} x {texture.height}");
    }
}
