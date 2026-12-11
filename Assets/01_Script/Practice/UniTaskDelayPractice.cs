using System.Collections;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class UniTaskDelayPractice : MonoBehaviour
{
    private async void Start()
    {
        Debug.Log($"시작: {Time.time:F1}초");

        StartCoroutine(WaitWithCoroutine());

        await UniTask.Delay(3000);
        Debug.Log($"UniTask가 기다렸습니다: {Time.time:F1}초");
    }

    private IEnumerator WaitWithCoroutine()
    {
        yield return new WaitForSeconds(3f);
        Debug.Log($"코루틴이 기다렸습니다: {Time.time:F1}초");
    }
}
