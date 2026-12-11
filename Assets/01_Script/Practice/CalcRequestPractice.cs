using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class CalcRequestPractice : MonoBehaviour
{
    [SerializeField] private string _baseUrl = "http://127.0.0.1:8000";
    [SerializeField] private string _operation = "add";
    [SerializeField] private int _number1 = 1;
    [SerializeField] private int _number2 = 2;

    [Serializable]
    private class CalcResponse
    {
        public float result;
    }

    private float _result;

    public bool _isCalculated = false;

    private void Start()
    {
        // StartCoroutine(GetResult());
    }

    public IEnumerator Calculate(int number1, int number2, string operation, Action<float> onSuccess)
    {
        _number1 = number1;
        _number2 = number2;
        _operation = operation;
        yield return StartCoroutine(GetResult());
        onSuccess(_result);
    }

    private IEnumerator GetResult()
    {
        string url = $"{_baseUrl}/{_operation}?number1={_number1}&number2={_number2}";

        using UnityWebRequest request = UnityWebRequest.Get(url);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"Could not calculate: {request.responseCode}, {request.downloadHandler.text}");
            yield break;
        }

        Debug.Log($"{url} -> {request.downloadHandler.text}");

        _result = JsonUtility.FromJson<CalcResponse>(request.downloadHandler.text).result;
        _isCalculated = true;
    }
}
