using System;
using System.Collections;
using System.Globalization;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public class CalcRequestPractice : MonoBehaviour
{
    [SerializeField] private string _baseUrl = "http://127.0.0.1:8000";

    [Serializable]
    private class CalcResponse
    {
        public float result;
    }

    public async UniTask<string> GetCalculateAsync(int number1, int number2, string operation)
    {
        string url = $"{_baseUrl}/{operation}?number1={number1}&number2={number2}";

        using UnityWebRequest request = UnityWebRequest.Get(url);

        try
        {
            await request.SendWebRequest();
        }
        catch (UnityWebRequestException)
        {
            Debug.LogError($"Could not calculate: {request.responseCode}, {request.downloadHandler.text}");
            return null;
        }

        return JsonUtility.FromJson<CalcResponse>(request.downloadHandler.text).result
            .ToString(CultureInfo.InvariantCulture);
    }
}
