using System;

// 수동 타격으로 게이지를 모으고, 필요 클릭 수에 닿으면 피버를 시작하는 엔티티
public class Fever
{
    private readonly FeverSpec _spec;

    public float Gauge { get; private set; }
    public bool IsActive { get; private set; }

    public float Multiplier => IsActive ? _spec.Multiplier : 1f;
    public float GaugeRatio => IsActive ? 1f : Gauge / _spec.RequiredClickCount;

    public Fever(FeverSpec spec)
    {
        // 기획 값이 없으면 만들 수 없다
        if (spec == null)
            throw new ArgumentNullException(nameof(spec));

        // 필요 클릭 수는 1 이상이어야 한다
        if (spec.RequiredClickCount < 1)
            throw new ArgumentException($"필요 클릭 수는 1 이상이어야 합니다. (지금 값: {spec.RequiredClickCount})", nameof(spec));

        // 피버 배수는 1 이상의 유한한 수여야 한다
        if (!(spec.Multiplier >= 1f) || float.IsInfinity(spec.Multiplier))
            throw new ArgumentException($"피버 배수는 1 이상의 유한한 수여야 합니다. (지금 값: {spec.Multiplier})", nameof(spec));

        // 지속 시간은 0보다 큰 유한한 수여야 한다
        if (!(spec.DurationSeconds > 0f) || float.IsInfinity(spec.DurationSeconds))
            throw new ArgumentException($"지속 시간은 0보다 큰 유한한 수여야 합니다. (지금 값: {spec.DurationSeconds})", nameof(spec));

        // 감소 대기 시간은 0 이상의 유한한 수여야 한다
        if (!(spec.DecayDelaySeconds >= 0f) || float.IsInfinity(spec.DecayDelaySeconds))
            throw new ArgumentException($"감소 대기 시간은 0 이상의 유한한 수여야 합니다. (지금 값: {spec.DecayDelaySeconds})", nameof(spec));

        // 초당 감소량은 0 이상의 유한한 수여야 한다
        if (!(spec.DecayPerSecond >= 0f) || float.IsInfinity(spec.DecayPerSecond))
            throw new ArgumentException($"초당 감소량은 0 이상의 유한한 수여야 합니다. (지금 값: {spec.DecayPerSecond})", nameof(spec));

        // 기획 값을 보관한다. 게이지 0, 피버 아님으로 시작한다
        _spec = spec;
    }

    public bool RegisterManualHit()
    {
        // 피버 중이면 게이지를 바꾸지 않는다
        if (IsActive)
            return false;

        // 게이지를 1 올린다
        Gauge++;

        // 필요 클릭 수에 닿으면 피버를 시작한다
        if (Gauge >= _spec.RequiredClickCount)
            IsActive = true;

        // 게이지가 바뀌었음을 알린다
        return true;
    }
}
