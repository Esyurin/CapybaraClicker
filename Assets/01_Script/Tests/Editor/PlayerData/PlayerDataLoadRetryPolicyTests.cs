using System;
using NUnit.Framework;

// 진행 데이터 로드 재시도 정책이 정해 둔 횟수와 대기 시간대로 동작하는지 확인하는 테스트.
public class PlayerDataLoadRetryPolicyTests
{
    [TestCase(1, 1)]
    [TestCase(2, 2)]
    [TestCase(3, 4)]
    public void 재시도_번호마다_대기_시간이_1초_2초_4초다(int retryNumber, int expectedSeconds)
    {
        // 준비: 재시도 정책을 만든다.
        PlayerDataLoadRetryPolicy policy = new PlayerDataLoadRetryPolicy();

        // 실행: 이 재시도 전에 기다릴 시간을 묻는다.
        TimeSpan delay = policy.GetDelayBeforeRetry(retryNumber);

        // 확인: 정해 둔 초만큼이어야 한다.
        Assert.That(delay, Is.EqualTo(TimeSpan.FromSeconds(expectedSeconds)));
    }

    [TestCase(0)]
    [TestCase(4)]
    [TestCase(-1)]
    public void 재시도_번호가_1에서_3_밖이면_ArgumentOutOfRangeException을_던진다(int retryNumber)
    {
        // 준비: 재시도 정책을 만든다.
        PlayerDataLoadRetryPolicy policy = new PlayerDataLoadRetryPolicy();

        // 실행과 확인: 범위 밖 번호로 대기 시간을 물으면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => policy.GetDelayBeforeRetry(retryNumber));
    }

    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(3, false)]
    [TestCase(4, true)]
    public void 실패한_시도가_4번이면_마지막_실패다(int failedAttemptCount, bool expected)
    {
        // 준비: 재시도 정책을 만든다.
        PlayerDataLoadRetryPolicy policy = new PlayerDataLoadRetryPolicy();

        // 실행: 이만큼 실패했을 때 마지막 실패인지 묻는다.
        bool isFinal = policy.IsFinalFailure(failedAttemptCount);

        // 확인: 4번째 실패에서만 마지막 실패여야 한다.
        Assert.That(isFinal, Is.EqualTo(expected));
    }
}
