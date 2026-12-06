using System;

// 업그레이드 기획 값 하나와 지금 레벨을 들고, 종류로 서로를 구별하는 엔티티
public class Upgrade : IReadOnlyUpgrade, IEquatable<Upgrade>
{
    public UpgradeSpec Spec { get; }
    public int Level { get; private set; }

    public UpgradeType Type => Spec.Type;
    public bool IsMaxLevel => Level >= Spec.MaxLevel;
    public double Effect => Spec.EffectPerLevel * Level;
    public Currency Cost => new Currency(Spec.CostCurrencyType, Spec.BaseCost * Math.Pow(Spec.CostGrowthRate, Level));

    public Upgrade(UpgradeSpec spec, int level)
    {
        // 기획 값이 없으면 만들 수 없다
        if (spec == null)
            throw new ArgumentNullException(nameof(spec));

        // 기본 비용은 0보다 큰 유한한 수여야 한다
        if (!(spec.BaseCost > 0) || double.IsInfinity(spec.BaseCost))
            throw new ArgumentException($"{spec.Type}: 기본 비용은 0보다 큰 유한한 수여야 합니다. (지금 값: {spec.BaseCost})", nameof(spec));

        // 비용 증가율은 1보다 큰 유한한 수여야 한다
        if (!(spec.CostGrowthRate > 1) || double.IsInfinity(spec.CostGrowthRate))
            throw new ArgumentException($"{spec.Type}: 비용 증가율은 1보다 큰 유한한 수여야 합니다. (지금 값: {spec.CostGrowthRate})", nameof(spec));

        // 레벨당 효과는 0보다 큰 유한한 수여야 한다
        if (!(spec.EffectPerLevel > 0) || double.IsInfinity(spec.EffectPerLevel))
            throw new ArgumentException($"{spec.Type}: 레벨당 효과는 0보다 큰 유한한 수여야 합니다. (지금 값: {spec.EffectPerLevel})", nameof(spec));

        // 최대 레벨은 0보다 커야 한다
        if (spec.MaxLevel <= 0)
            throw new ArgumentException($"{spec.Type}: 최대 레벨은 0보다 커야 합니다. (지금 값: {spec.MaxLevel})", nameof(spec));

        // 레벨은 0부터 최대 레벨까지다
        if (level < 0 || level > spec.MaxLevel)
            throw new ArgumentOutOfRangeException(nameof(level), level, $"{spec.Type}: 레벨은 0부터 {spec.MaxLevel}까지여야 합니다.");

        Spec = spec;
        Level = level;
    }

    public bool TryLevelUp()
    {
        // 최대 레벨이면 올리지 않는다
        if (IsMaxLevel)
            return false;

        // 레벨을 하나 올린다
        Level++;
        return true;
    }

    public bool Equals(Upgrade other)
    {
        // 종류가 같으면 같은 업그레이드다
        return other != null && Type == other.Type;
    }

    public override bool Equals(object obj)
    {
        // 업그레이드일 때만 종류를 견준다
        return obj is Upgrade other && Equals(other);
    }

    public override int GetHashCode()
    {
        // 종류로 해시를 만든다
        return Type.GetHashCode();
    }
}
