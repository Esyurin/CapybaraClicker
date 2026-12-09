using System;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

// 피버 엔티티가 정해 둔 규칙대로 게이지를 모으고 줄이며, 피버를 시작하고 끝내는지 확인하는 테스트.
public class FeverTests
{
    private const int RequiredClickCount = 50;
    private const float Multiplier = 3f;
    private const float DurationSeconds = 10f;
    private const float DecayDelaySeconds = 1f;
    private const float DecayPerSecond = 10f;

    [Test]
    public void 처음_상태는_게이지_0_피버_아님_배수_1이다()
    {
        // 준비와 실행: 기본 기획 값으로 피버를 만든다.
        Fever fever = new Fever(CreateSpec());

        // 확인: 게이지 0, 피버 아님, 배수 1, 비율 0이어야 한다.
        Assert.That(fever.Gauge, Is.EqualTo(0f));
        Assert.That(fever.IsActive, Is.False);
        Assert.That(fever.Multiplier, Is.EqualTo(1f));
        Assert.That(fever.GaugeRatio, Is.EqualTo(0f));
    }

    [Test]
    public void 한_번_등록하면_게이지가_1이고_비율은_1_나누기_필요_클릭_수다()
    {
        // 준비: 처음 상태의 피버를 만든다.
        Fever fever = new Fever(CreateSpec());

        // 실행: 수동 타격을 한 번 등록한다.
        bool changed = fever.RegisterManualHit();

        // 확인: 바뀌었다고 알리고, 게이지 1, 비율 1/필요 클릭 수여야 한다.
        Assert.That(changed, Is.True);
        Assert.That(fever.Gauge, Is.EqualTo(1f));
        Assert.That(fever.GaugeRatio, Is.EqualTo(1f / RequiredClickCount).Within(1e-6f));
    }

    [Test]
    public void 필요_클릭_수보다_하나_적게_등록하면_아직_피버가_아니다()
    {
        // 준비와 실행: 필요 클릭 수 -1번 등록한다.
        Fever fever = CreateFeverWithGauge(RequiredClickCount - 1);

        // 확인: 피버가 아니고 배수는 1이어야 한다.
        Assert.That(fever.IsActive, Is.False);
        Assert.That(fever.Multiplier, Is.EqualTo(1f));
    }

    [Test]
    public void 필요_클릭_수번째_등록으로_피버가_시작된다()
    {
        // 준비: 필요 클릭 수 -1번 등록한다.
        Fever fever = CreateFeverWithGauge(RequiredClickCount - 1);

        // 실행: 마지막 한 번을 등록한다.
        bool changed = fever.RegisterManualHit();

        // 확인: 바뀌었다고 알리고, 피버 중, 배수 3, 비율 1이어야 한다.
        Assert.That(changed, Is.True);
        Assert.That(fever.IsActive, Is.True);
        Assert.That(fever.Multiplier, Is.EqualTo(Multiplier));
        Assert.That(fever.GaugeRatio, Is.EqualTo(1f));
    }

    [Test]
    public void 피버_중_등록은_상태를_바꾸지_않는다()
    {
        // 준비: 피버를 시작하고 지금 게이지를 적어 둔다.
        Fever fever = CreateFeverWithGauge(RequiredClickCount);
        float gaugeBefore = fever.Gauge;

        // 실행: 한 번 더 등록한다.
        bool changed = fever.RegisterManualHit();

        // 확인: 바뀌지 않았다고 알리고, 게이지와 피버 여부가 그대로여야 한다.
        Assert.That(changed, Is.False);
        Assert.That(fever.Gauge, Is.EqualTo(gaugeBefore));
        Assert.That(fever.IsActive, Is.True);
    }

    [Test]
    public void 필요_클릭_수를_5로_바꾸면_다섯_번째_등록으로_피버가_시작된다()
    {
        // 준비: 필요 클릭 수 5인 피버에 네 번 등록한다.
        Fever fever = new Fever(CreateSpec(requiredClickCount: 5));
        for (int i = 0; i < 4; i++)
            fever.RegisterManualHit();
        Assert.That(fever.IsActive, Is.False);

        // 실행: 다섯 번째를 등록한다.
        fever.RegisterManualHit();

        // 확인: 피버가 시작되어야 한다.
        Assert.That(fever.IsActive, Is.True);
    }

    [Test]
    public void 기획_값이_없으면_예외가_난다()
    {
        // 실행과 확인: null로 만들면 ArgumentNullException이 나야 한다.
        Assert.Throws<ArgumentNullException>(() => new Fever(null));
    }

    [TestCase(0, Multiplier, DurationSeconds, DecayDelaySeconds, DecayPerSecond)]
    [TestCase(RequiredClickCount, 0.5f, DurationSeconds, DecayDelaySeconds, DecayPerSecond)]
    [TestCase(RequiredClickCount, Multiplier, 0f, DecayDelaySeconds, DecayPerSecond)]
    [TestCase(RequiredClickCount, Multiplier, DurationSeconds, -1f, DecayPerSecond)]
    [TestCase(RequiredClickCount, Multiplier, DurationSeconds, DecayDelaySeconds, -1f)]
    public void 범위를_벗어난_기획_값이면_예외가_난다(int requiredClickCount, float multiplier, float durationSeconds, float decayDelaySeconds, float decayPerSecond)
    {
        // 준비: 한 값만 범위를 벗어난 기획 값을 만든다.
        FeverSpec spec = CreateSpec(requiredClickCount, multiplier, durationSeconds, decayDelaySeconds, decayPerSecond);

        // 실행과 확인: 그 값으로 만들면 ArgumentException이 나야 한다.
        Assert.Throws<ArgumentException>(() => new Fever(spec));
    }

    [Test]
    public void 피버_시작_직후_비율은_1이다()
    {
        // 준비와 실행: 필요 클릭 수만큼 등록해 피버를 시작한다.
        Fever fever = CreateFeverWithGauge(RequiredClickCount);

        // 확인: 남은 시간이 지속 시간 그대로라 비율이 1이어야 한다.
        Assert.That(fever.GaugeRatio, Is.EqualTo(1f));
    }

    [Test]
    public void 지속_시간_절반만큼_진행하면_비율은_0_5이고_아직_피버_중이다()
    {
        // 준비: 피버를 시작한다.
        Fever fever = CreateFeverWithGauge(RequiredClickCount);

        // 실행: 지속 시간의 절반만큼 진행한다.
        bool changed = fever.Advance(DurationSeconds / 2f);

        // 확인: 바뀌었다고 알리고, 비율 0.5, 피버 중, 배수 3이어야 한다.
        Assert.That(changed, Is.True);
        Assert.That(fever.GaugeRatio, Is.EqualTo(0.5f).Within(1e-6f));
        Assert.That(fever.IsActive, Is.True);
        Assert.That(fever.Multiplier, Is.EqualTo(Multiplier));
    }

    [Test]
    public void 지속_시간만큼_진행하면_피버가_끝나고_게이지는_0이다()
    {
        // 준비: 피버를 시작한다.
        Fever fever = CreateFeverWithGauge(RequiredClickCount);

        // 실행: 지속 시간만큼 진행한다.
        bool changed = fever.Advance(DurationSeconds);

        // 확인: 바뀌었다고 알리고, 피버 아님, 게이지 0, 배수 1, 비율 0이어야 한다.
        Assert.That(changed, Is.True);
        Assert.That(fever.IsActive, Is.False);
        Assert.That(fever.Gauge, Is.EqualTo(0f));
        Assert.That(fever.Multiplier, Is.EqualTo(1f));
        Assert.That(fever.GaugeRatio, Is.EqualTo(0f));
    }

    [Test]
    public void 남은_시간보다_큰_경과_시간을_한_번에_넘겨도_피버가_끝난다()
    {
        // 준비: 피버를 시작한다.
        Fever fever = CreateFeverWithGauge(RequiredClickCount);

        // 실행: 지속 시간의 세 배를 한 번에 넘긴다.
        fever.Advance(DurationSeconds * 3f);

        // 확인: 피버가 끝나고 게이지는 0이어야 한다.
        Assert.That(fever.IsActive, Is.False);
        Assert.That(fever.Gauge, Is.EqualTo(0f));
        Assert.That(fever.GaugeRatio, Is.EqualTo(0f));
    }

    [Test]
    public void 피버가_끝난_뒤_한_번_등록하면_게이지는_1이다()
    {
        // 준비: 피버를 시작했다가 지속 시간만큼 진행해 끝낸다.
        Fever fever = CreateFeverWithGauge(RequiredClickCount);
        fever.Advance(DurationSeconds);

        // 실행: 수동 타격을 한 번 등록한다.
        fever.RegisterManualHit();

        // 확인: 게이지 1, 배수 1이어야 한다.
        Assert.That(fever.Gauge, Is.EqualTo(1f));
        Assert.That(fever.Multiplier, Is.EqualTo(1f));
    }

    [Test]
    public void 게이지_0인_모으는_중에_진행하면_상태가_바뀌지_않는다()
    {
        // 준비: 처음 상태의 피버를 만든다.
        Fever fever = new Fever(CreateSpec());

        // 실행: 1초 진행한다.
        bool changed = fever.Advance(1f);

        // 확인: 바뀌지 않았다고 알리고, 게이지 0, 피버 아님이어야 한다.
        Assert.That(changed, Is.False);
        Assert.That(fever.Gauge, Is.EqualTo(0f));
        Assert.That(fever.IsActive, Is.False);
    }

    [Test]
    public void 감소_대기_시간_직전까지는_게이지가_줄지_않는다()
    {
        // 준비: 게이지 20을 만든다.
        Fever fever = CreateFeverWithGauge(20);

        // 실행: 감소 대기 시간 직전까지 진행한다.
        bool changed = fever.Advance(DecayDelaySeconds - 0.01f);

        // 확인: 바뀌지 않았다고 알리고, 게이지는 20 그대로여야 한다.
        Assert.That(changed, Is.False);
        Assert.That(fever.Gauge, Is.EqualTo(20f));
    }

    [Test]
    public void 감소_대기_뒤_1초가_지나면_초당_감소량만큼_줄어든다()
    {
        // 준비: 게이지 20을 만들고 감소 대기 시간만큼 진행한다.
        Fever fever = CreateFeverWithGauge(20);
        fever.Advance(DecayDelaySeconds);
        Assert.That(fever.Gauge, Is.EqualTo(20f));

        // 실행: 1초 더 진행한다.
        bool changed = fever.Advance(1f);

        // 확인: 바뀌었다고 알리고, 게이지는 20 - 10 = 10이어야 한다.
        Assert.That(changed, Is.True);
        Assert.That(fever.Gauge, Is.EqualTo(20f - DecayPerSecond).Within(1e-4f));
    }

    [Test]
    public void 감소하다_0에_닿으면_0에서_멈춘다()
    {
        // 준비: 게이지 5를 만든다.
        Fever fever = CreateFeverWithGauge(5);

        // 실행: 3초 진행한다.
        fever.Advance(3f);

        // 확인: 게이지는 0이고 음수가 아니어야 한다.
        Assert.That(fever.Gauge, Is.EqualTo(0f));
    }

    [Test]
    public void 게이지가_0이_된_뒤에_더_진행하면_바뀌지_않았다고_알린다()
    {
        // 준비: 게이지 5를 만들고 3초 진행해 0으로 만든다.
        Fever fever = CreateFeverWithGauge(5);
        fever.Advance(3f);

        // 실행: 1초 더 진행한다.
        bool changed = fever.Advance(1f);

        // 확인: 바뀌지 않았다고 알리고, 게이지는 0 그대로여야 한다.
        Assert.That(changed, Is.False);
        Assert.That(fever.Gauge, Is.EqualTo(0f));
    }

    [Test]
    public void 감소_대기_시간_안에_다시_등록하면_대기를_처음부터_다시_잰다()
    {
        // 준비: 게이지 20을 만들고 대기 시간 안(0.9초)만큼 진행한다.
        Fever fever = CreateFeverWithGauge(20);
        fever.Advance(0.9f);

        // 실행: 다시 등록하고 0.9초 더 진행한다.
        fever.RegisterManualHit();
        fever.Advance(0.9f);

        // 확인: 대기가 처음부터 다시 시작되어 게이지는 21 그대로여야 한다.
        Assert.That(fever.Gauge, Is.EqualTo(21f));
    }

    [Test]
    public void 큰_경과_시간을_한_번에_넘기면_대기_시간을_뺀_만큼만_줄어든다()
    {
        // 준비: 게이지 20을 만든다.
        Fever fever = CreateFeverWithGauge(20);

        // 실행: 2초를 한 번에 넘긴다.
        fever.Advance(2f);

        // 확인: 대기 1초를 뺀 1초분만 줄어 10이어야 한다.
        Assert.That(fever.Gauge, Is.EqualTo(20f - DecayPerSecond).Within(1e-4f));
    }

    [Test]
    public void 피버_중에는_감소_규칙이_적용되지_않는다()
    {
        // 준비: 피버를 시작한다.
        Fever fever = CreateFeverWithGauge(RequiredClickCount);

        // 실행: 지속 시간의 절반(5초)만큼 진행한다.
        fever.Advance(DurationSeconds / 2f);

        // 확인: 비율 0.5, 피버 중이고, 게이지는 피버 시작 때의 50 그대로여야 한다.
        Assert.That(fever.GaugeRatio, Is.EqualTo(0.5f).Within(1e-6f));
        Assert.That(fever.IsActive, Is.True);
        Assert.That(fever.Gauge, Is.EqualTo((float)RequiredClickCount));
    }

    [Test]
    public void 피버가_끝난_뒤_다시_모으면_감소_규칙이_적용된다()
    {
        // 준비: 피버를 시작했다가 끝내고, 세 번 등록해 게이지 3을 만든다.
        Fever fever = CreateFeverWithGauge(RequiredClickCount);
        fever.Advance(DurationSeconds);
        for (int i = 0; i < 3; i++)
            fever.RegisterManualHit();
        Assert.That(fever.Gauge, Is.EqualTo(3f));

        // 실행: 2초 진행한다.
        fever.Advance(2f);

        // 확인: 대기 1초 뒤 1초분이 줄어 0이어야 한다.
        Assert.That(fever.Gauge, Is.EqualTo(0f));
    }

    private static FeverSpec CreateSpec(int requiredClickCount = RequiredClickCount, float multiplier = Multiplier,
        float durationSeconds = DurationSeconds, float decayDelaySeconds = DecayDelaySeconds, float decayPerSecond = DecayPerSecond)
    {
        // FeverSpec은 Inspector용 private 필드만 있으므로 JSON으로 값을 채운다
        string json = string.Format(
            CultureInfo.InvariantCulture,
            "{{\"_requiredClickCount\":{0},\"_multiplier\":{1},\"_durationSeconds\":{2},\"_decayDelaySeconds\":{3},\"_decayPerSecond\":{4}}}",
            requiredClickCount,
            multiplier,
            durationSeconds,
            decayDelaySeconds,
            decayPerSecond);

        // JSON에서 기획 값을 만든다
        return JsonUtility.FromJson<FeverSpec>(json);
    }

    private static Fever CreateFeverWithGauge(int gauge)
    {
        // 기본 기획 값으로 피버를 만들고, 원하는 횟수만큼 수동 타격을 등록한다
        Fever fever = new Fever(CreateSpec());
        for (int i = 0; i < gauge; i++)
            fever.RegisterManualHit();

        // 게이지를 채운 피버를 돌려준다
        return fever;
    }
}
