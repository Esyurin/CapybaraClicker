using System;
using System.Collections.Generic;
using System.Globalization;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class CalcRequestPractice : MonoBehaviour
{
    [Serializable]
    private class CalcResponse
    {
        public float result;
    }

    public async UniTask<string> GetCalculateAsync(int number1, int number2, string operation)
    {
        var path = $"/{operation}";
        var parameters = new Dictionary<string, string>
        {
            { "number1", number1.ToString() },
            { "number2", number2.ToString() },
        };

        ServerResponse response = await ServerApi.GetAsync(path, parameters);
        if (!response.IsSuccess)
            return null;

        return JsonUtility.FromJson<CalcResponse>(response.Body).result.ToString(CultureInfo.InvariantCulture);
    }
}
