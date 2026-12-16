using System;

// 진행 데이터 로드의 재시도 규칙(최대 횟수, 재시도 전 대기 시간, 마지막 실패 판단)을 정하는 클래스.
public class PlayerDataLoadRetryPolicy
{
    // 첫 시도 뒤에 다시 시도하는 최대 횟수.
    public const int MaxRetryCount = 3;

    // 몇 번째 재시도(1부터)인지 받아, 그 재시도 전에 기다릴 시간을 돌려준다. 1초에서 시작해 두 배씩 늘어난다.
    public TimeSpan GetDelayBeforeRetry(int retryNumber)
    {
        // 정해 둔 재시도 횟수 밖이면 잘못 부른 것이므로 예외를 던진다.
        if (retryNumber < 1 || retryNumber > MaxRetryCount)
            throw new ArgumentOutOfRangeException(nameof(retryNumber), retryNumber, $"재시도 번호는 1에서 {MaxRetryCount} 사이여야 합니다.");

        // 1번째는 1초, 2번째는 2초, 3번째는 4초를 기다린다.
        return TimeSpan.FromSeconds(1 << (retryNumber - 1));
    }

    // 지금까지 실패한 시도 수를 받아, 더 다시 시도하지 않고 끝내야 하는지 돌려준다.
    public bool IsFinalFailure(int failedAttemptCount)
    {
        // 첫 시도와 최대 재시도를 모두 실패했으면 마지막 실패다.
        return failedAttemptCount > MaxRetryCount;
    }
}
