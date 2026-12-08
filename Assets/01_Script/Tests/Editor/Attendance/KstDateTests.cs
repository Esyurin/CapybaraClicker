using System;
using NUnit.Framework;

// KST 날짜 변환이 정해 둔 규칙대로 동작하는지 확인하는 테스트.
public class KstDateTests
{
    [Test]
    public void UTC_2026_12_08_03_00이면_KST_2026_12_08을_돌려준다()
    {
        // 준비: UTC 2026-12-08 03:00을 만든다.
        DateTime utc = new DateTime(2026, 12, 8, 3, 0, 0, DateTimeKind.Utc);

        // 실행: KST 날짜로 바꾼다.
        DateTime kst = KstDate.FromUtc(utc);

        // 확인: KST 2026-12-08이어야 한다.
        Assert.That(kst, Is.EqualTo(new DateTime(2026, 12, 8)));
    }

    [Test]
    public void UTC_2026_12_08_14_59이면_KST_2026_12_08을_돌려준다()
    {
        // 준비: KST 자정 1분 전인 UTC 2026-12-08 14:59를 만든다.
        DateTime utc = new DateTime(2026, 12, 8, 14, 59, 0, DateTimeKind.Utc);

        // 실행: KST 날짜로 바꾼다.
        DateTime kst = KstDate.FromUtc(utc);

        // 확인: 아직 KST 2026-12-08이어야 한다.
        Assert.That(kst, Is.EqualTo(new DateTime(2026, 12, 8)));
    }

    [Test]
    public void UTC_2026_12_08_15_00이면_KST_2026_12_09를_돌려준다()
    {
        // 준비: KST 자정인 UTC 2026-12-08 15:00을 만든다.
        DateTime utc = new DateTime(2026, 12, 8, 15, 0, 0, DateTimeKind.Utc);

        // 실행: KST 날짜로 바꾼다.
        DateTime kst = KstDate.FromUtc(utc);

        // 확인: KST 2026-12-09여야 한다.
        Assert.That(kst, Is.EqualTo(new DateTime(2026, 12, 9)));
    }

    [Test]
    public void UTC_2026_12_31_15_00이면_KST_2027_01_01을_돌려준다()
    {
        // 준비: 해가 바뀌는 KST 자정인 UTC 2026-12-31 15:00을 만든다.
        DateTime utc = new DateTime(2026, 12, 31, 15, 0, 0, DateTimeKind.Utc);

        // 실행: KST 날짜로 바꾼다.
        DateTime kst = KstDate.FromUtc(utc);

        // 확인: KST 2027-01-01이어야 한다.
        Assert.That(kst, Is.EqualTo(new DateTime(2027, 1, 1)));
    }

    [Test]
    public void 돌려준_값의_시각_부분_TimeOfDay_은_0이다()
    {
        // 준비: 분과 초가 섞인 UTC 시각을 만든다.
        DateTime utc = new DateTime(2026, 12, 8, 15, 42, 17, DateTimeKind.Utc);

        // 실행: KST 날짜로 바꾼다.
        DateTime kst = KstDate.FromUtc(utc);

        // 확인: 시각 부분이 없어야 한다.
        Assert.That(kst.TimeOfDay, Is.EqualTo(TimeSpan.Zero));
    }

    [Test]
    public void Kind가_Unspecified인_2026_12_08_15_00이면_UTC로_보고_KST_2026_12_09를_돌려준다()
    {
        // 준비: Kind가 Unspecified인 2026-12-08 15:00을 만든다.
        DateTime unspecified = new DateTime(2026, 12, 8, 15, 0, 0, DateTimeKind.Unspecified);

        // 실행: KST 날짜로 바꾼다.
        DateTime kst = KstDate.FromUtc(unspecified);

        // 확인: UTC로 보고 KST 2026-12-09여야 한다.
        Assert.That(kst, Is.EqualTo(new DateTime(2026, 12, 9)));
    }

    [Test]
    public void Kind가_Local인_값이면_ArgumentException을_던진다()
    {
        // 준비: Kind가 Local인 시각을 만든다.
        DateTime local = new DateTime(2026, 12, 8, 15, 0, 0, DateTimeKind.Local);

        // 실행과 확인: 기기 현지 시각을 넘기면 예외가 나야 한다.
        Assert.Throws<ArgumentException>(() => KstDate.FromUtc(local));
    }
}
