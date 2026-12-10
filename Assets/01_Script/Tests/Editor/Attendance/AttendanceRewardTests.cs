using System;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

// 출석 보상 한 줄이 정해 둔 규칙대로 동작하는지 확인하는 테스트.
public class AttendanceRewardTests
{
    [Test]
    public void 젬_5로_채운_줄이면_new_Currency_CurrencyType_Gem_5_와_같은_값을_돌려준다()
    {
        // 준비: 젬 5로 채운 보상 한 줄을 만든다.
        AttendanceReward reward = CreateReward(CurrencyType.Gem, 5);

        // 실행: 보상 재화를 읽는다.
        Currency currency = reward.Reward;

        // 확인: 젬 5와 같아야 한다.
        Assert.That(currency, Is.EqualTo(new Currency(CurrencyType.Gem, 5)));
    }

    [Test]
    public void 생성자로_젬_5를_넣으면_new_Currency_CurrencyType_Gem_5_와_같은_값을_돌려준다()
    {
        // 준비: 생성자로 젬 5 보상 한 줄을 만든다.
        AttendanceReward reward = new AttendanceReward(CurrencyType.Gem, 5);

        // 실행: 보상 재화를 읽는다.
        Currency currency = reward.Reward;

        // 확인: 젬 5와 같아야 한다.
        Assert.That(currency, Is.EqualTo(new Currency(CurrencyType.Gem, 5)));
    }

    [Test]
    public void 금액이_마이너스_1인_줄이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 금액이 -1인 보상 한 줄을 만든다.
        AttendanceReward reward = CreateReward(CurrencyType.Gold, -1);

        // 실행과 확인: 보상 재화를 읽으면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = reward.Reward);
    }

    private static AttendanceReward CreateReward(CurrencyType type, double amount)
    {
        // AttendanceReward는 Inspector용 private 필드만 있으므로 JSON으로 값을 채운다
        string json = string.Format(CultureInfo.InvariantCulture, "{{\"_type\":{0},\"_amount\":{1}}}", (int)type, amount);

        // JSON에서 보상 한 줄을 만든다
        return JsonUtility.FromJson<AttendanceReward>(json);
    }
}
