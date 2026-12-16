using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 진행 데이터 로드가 실패하면 재시도 정책대로 기다렸다가 다시 불러오는 유스케이스 클래스.
public class LoadPlayerDataUseCase
{
    // 최대 재시도 횟수와 대기 시간을 정하는 정책.
    private readonly PlayerDataLoadRetryPolicy _retryPolicy = new PlayerDataLoadRetryPolicy();

    // 진행 데이터를 불러오고 성공 여부를 돌려준다. 재시도를 기다리기 시작할 때마다 몇 번째 재시도인지 알린다.
    public async UniTask<bool> Execute(Action<int> onRetry, CancellationToken cancellationToken)
    {
        // 아직 실패한 시도는 없다.
        int failedAttemptCount = 0;

        while (true)
        {
            try
            {
                // 진행 데이터를 한 번 불러온다. 성공하면 바로 끝낸다.
                await PlayerDataManager.Instance.LoadAsync();
                return true;
            }
            catch (InvalidOperationException exception)
            {
                // 실패한 시도 수를 늘리고, 몇 번째 시도가 왜 실패했는지 남긴다.
                failedAttemptCount++;
                Debug.LogWarning($"진행 데이터 불러오기 {failedAttemptCount}번째 시도 실패: {exception.Message}");
            }

            // 정해 둔 횟수를 모두 실패했으면 더 시도하지 않는다.
            if (_retryPolicy.IsFinalFailure(failedAttemptCount))
                return false;

            // 기다리기 시작할 때 몇 번째 재시도인지 알린다.
            onRetry(failedAttemptCount);

            // 시간 배율과 상관없이 정해 둔 시간만큼 기다린다. 취소되면 예외로 빠져나간다.
            await UniTask.Delay(_retryPolicy.GetDelayBeforeRetry(failedAttemptCount), ignoreTimeScale: true, cancellationToken: cancellationToken);
        }
    }
}
