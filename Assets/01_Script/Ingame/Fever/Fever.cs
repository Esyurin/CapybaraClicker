using System;

// 수동 타격으로 게이지를 모으고 누르지 않으면 줄이며, 필요 클릭 수에 닿으면 피버를 시작하고 지속 시간이 지나면 끝내는 엔티티
public class Fever
{
    private readonly FeverSpec _spec;
    private float _remainingSeconds;
    private float _idleSeconds;

    public float Gauge { get; private set; }
    public bool IsActive { get; private set; }

    public float Multiplier => IsActive ? _spec.Multiplier : 1f;
    public float GaugeRatio => IsActive ? _remainingSeconds / _spec.DurationSeconds : Gauge / _spec.RequiredClickCount;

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

        // 마지막 타격 뒤 지난 시간을 처음부터 다시 잰다(EC-004)
        _idleSeconds = 0f;

        // 필요 클릭 수에 닿으면 피버를 시작하고, 남은 시간을 지속 시간으로 둔다
        if (Gauge >= _spec.RequiredClickCount)
        {
            IsActive = true;
            _remainingSeconds = _spec.DurationSeconds;
        }

        // 게이지가 바뀌었음을 알린다
        return true;
    }

    public bool Advance(float deltaSeconds)
    {
        // 피버가 아니면 모으는 중 감소 규칙으로 진행한다
        if (!IsActive)
            return AdvanceDecay(deltaSeconds);

        // 남은 시간에서 경과 시간을 뺀다
        _remainingSeconds -= deltaSeconds;

        // 남은 시간이 다 되면 피버를 끝내고 게이지를 0으로 되돌린다. 큰 경과 시간도 한 번에 끝난다(ADR-003)
        if (_remainingSeconds <= 0f)
        {
            IsActive = false;
            Gauge = 0f;
            _remainingSeconds = 0f;
        }

        // 피버 중에는 비율이 매 프레임 바뀌므로 바뀐 것으로 알린다
        return true;
    }

    private bool AdvanceDecay(float deltaSeconds)
    {
        // 감소 대기 시간을 넘긴 만큼만 이번에 줄일 시간으로 잡는다
        float decaySeconds = _idleSeconds + deltaSeconds - _spec.DecayDelaySeconds;

        // 마지막 타격 뒤 지난 시간을 늘리되 감소 대기 시간에서 멈춘다
        _idleSeconds = Math.Min(_idleSeconds + deltaSeconds, _spec.DecayDelaySeconds);

        // 아직 대기 중이면 줄이지 않는다
        if (decaySeconds <= 0f)
            return false;

        // 게이지가 이미 0이면 줄일 것이 없다
        if (Gauge <= 0f)
            return false;

        // 줄인 시간만큼 게이지를 줄이고 0 아래로 내려가지 않게 한다(EC-003)
        float gaugeBefore = Gauge;
        Gauge = Math.Max(Gauge - decaySeconds * _spec.DecayPerSecond, 0f);

        // 게이지가 실제로 바뀌었을 때만 바뀐 것으로 알린다
        return Gauge != gaugeBefore;
    }
}
