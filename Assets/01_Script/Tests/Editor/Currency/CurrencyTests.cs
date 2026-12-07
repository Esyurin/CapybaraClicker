using System;
using NUnit.Framework;

// 재화 값 객체가 정해 둔 규칙대로 동작하는지 확인하는 테스트.
public class CurrencyTests
{
    [Test]
    public void 음수_금액이면_만들_수_없다()
    {
        // 준비: 음수 금액을 정한다.
        double amount = -1;

        // 실행과 확인: 음수 금액으로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Currency(CurrencyType.Gold, amount));
    }

    [Test]
    public void 같은_종류끼리_더하면_금액이_합쳐진다()
    {
        // 준비: 골드 두 개를 만든다.
        Currency left = new Currency(CurrencyType.Gold, 100);
        Currency right = new Currency(CurrencyType.Gold, 50);

        // 실행: 두 골드를 더한다.
        Currency result = left + right;

        // 확인: 금액이 합쳐진 골드여야 한다.
        Assert.That(result, Is.EqualTo(new Currency(CurrencyType.Gold, 150)));
    }

    [Test]
    public void 같은_종류끼리_빼면_금액이_줄어든다()
    {
        // 준비: 골드 두 개를 만든다.
        Currency left = new Currency(CurrencyType.Gold, 100);
        Currency right = new Currency(CurrencyType.Gold, 30);

        // 실행: 큰 골드에서 작은 골드를 뺀다.
        Currency result = left - right;

        // 확인: 뺀 만큼 줄어든 골드여야 한다.
        Assert.That(result, Is.EqualTo(new Currency(CurrencyType.Gold, 70)));
    }

    [Test]
    public void 빼서_0보다_작아지면_0에서_멈춘다()
    {
        // 준비: 작은 골드와 큰 골드를 만든다.
        Currency left = new Currency(CurrencyType.Gold, 30);
        Currency right = new Currency(CurrencyType.Gold, 100);

        // 실행: 작은 골드에서 큰 골드를 뺀다.
        Currency result = left - right;

        // 확인: 금액이 0인 골드여야 한다.
        Assert.That(result, Is.EqualTo(new Currency(CurrencyType.Gold, 0)));
    }

    [Test]
    public void 종류가_다르면_더할_수_없다()
    {
        // 준비: 골드와 젬을 만든다.
        Currency gold = new Currency(CurrencyType.Gold, 100);
        Currency gem = new Currency(CurrencyType.Gem, 100);

        // 실행과 확인: 골드와 젬을 더하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => { Currency result = gold + gem; });
    }

    [Test]
    public void 종류와_금액이_같으면_같은_값이다()
    {
        // 준비: 종류와 금액이 같은 골드 두 개를 따로 만든다.
        Currency left = new Currency(CurrencyType.Gold, 100);
        Currency right = new Currency(CurrencyType.Gold, 100);

        // 실행: 두 골드를 견준다.
        bool result = left == right;

        // 확인: 같은 값이어야 한다.
        Assert.That(result, Is.True);
    }
}
