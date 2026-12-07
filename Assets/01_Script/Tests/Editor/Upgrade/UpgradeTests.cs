using System;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

// 업그레이드 엔티티가 정해 둔 규칙대로 동작하는지 확인하는 테스트.
public class UpgradeTests
{
    private const double BaseCost = 100;
    private const double CostGrowthRate = 1.5;
    private const double EffectPerLevel = 2;
    private const int MaxLevel = 10;

    [Test]
    public void 레벨이_0이면_비용은_기본_비용이다()
    {
        // 준비: 레벨 0인 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), 0);

        // 실행: 비용을 읽는다.
        Currency cost = upgrade.Cost;

        // 확인: 기본 비용과 같아야 한다.
        Assert.That(cost, Is.EqualTo(new Currency(CurrencyType.Gold, BaseCost)));
    }

    [Test]
    public void 레벨이_하나_오르면_비용에_비용_증가율이_곱해진다()
    {
        // 준비: 레벨 1인 업그레이드를 만들고 지금 비용을 적어 둔다.
        Upgrade upgrade = new Upgrade(CreateSpec(), 1);
        double costBefore = upgrade.Cost.Amount;

        // 실행: 레벨을 하나 올린다.
        upgrade.TryLevelUp();

        // 확인: 비용이 올리기 전 비용 × 비용 증가율이어야 한다.
        Assert.That(upgrade.Cost.Amount, Is.EqualTo(costBefore * CostGrowthRate));
    }

    [Test]
    public void 효과는_레벨당_효과에_레벨을_곱한_값이다()
    {
        // 준비: 레벨 3인 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), 3);

        // 실행: 효과를 읽는다.
        double effect = upgrade.Effect;

        // 확인: 레벨당 효과 × 레벨이어야 한다.
        Assert.That(effect, Is.EqualTo(EffectPerLevel * 3));
    }

    [Test]
    public void 최대_레벨이면_레벨이_오르지_않는다()
    {
        // 준비: 최대 레벨인 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), MaxLevel);

        // 실행: 레벨을 올리려 한다.
        upgrade.TryLevelUp();

        // 확인: 레벨이 최대 레벨 그대로여야 한다.
        Assert.That(upgrade.Level, Is.EqualTo(MaxLevel));
    }

    [Test]
    public void 레벨이_0보다_작으면_만들_수_없다()
    {
        // 준비: 기획 값을 만든다.
        UpgradeSpec spec = CreateSpec();

        // 실행과 확인: 레벨 -1로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Upgrade(spec, -1));
    }

    [Test]
    public void 레벨이_최대_레벨보다_크면_만들_수_없다()
    {
        // 준비: 기획 값을 만든다.
        UpgradeSpec spec = CreateSpec();

        // 실행과 확인: 최대 레벨 + 1로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Upgrade(spec, MaxLevel + 1));
    }

    private static UpgradeSpec CreateSpec()
    {
        // UpgradeSpec은 Inspector용 private 필드만 있으므로 JSON으로 값을 채운다
        string json = string.Format(
            CultureInfo.InvariantCulture,
            "{{\"_type\":{0},\"_costCurrencyType\":{1},\"_baseCost\":{2},\"_costGrowthRate\":{3},\"_effectPerLevel\":{4},\"_maxLevel\":{5}}}",
            (int)UpgradeType.ClickFlat,
            (int)CurrencyType.Gold,
            BaseCost,
            CostGrowthRate,
            EffectPerLevel,
            MaxLevel);

        // JSON에서 기획 값을 만든다
        return JsonUtility.FromJson<UpgradeSpec>(json);
    }
}
