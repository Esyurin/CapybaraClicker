using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public class RewardRequestPractice : MonoBehaviour
{
    [SerializeField] private string _url = "http://127.0.0.1:8000/tables/attendance_reward";

    private async void Start()
    {
        using UnityWebRequest request = UnityWebRequest.Get(_url);

        try
        {
            await request.SendWebRequest();
        }
        catch (UnityWebRequestException)
        {
            Debug.LogError($"보상표를 받지 못했습니다: {request.responseCode}, {request.downloadHandler.text}");
            return;
        }

        string json = $"{{\"rewards\":{request.downloadHandler.text}}}";

        AttendanceRewardTable table = JsonUtility.FromJson<AttendanceRewardTable>(json);

        foreach (AttendanceRewardDTO reward in table.rewards)
        {
            Debug.Log($"{reward.day}일차 보상: {reward.type} {reward.amount}");
        }
    }
}
