using System;

// 재화 종류와 금액을 한 값으로 묶은, 만든 뒤 바뀌지 않는 값 객체
public readonly struct Currency : IEquatable<Currency>, IComparable<Currency>
{
    public CurrencyType Type { get; }
    public double Amount { get; }

    public bool IsZero => Amount == 0;

    public Currency(CurrencyType type, double amount)
    {
        // Count와 정의되지 않은 종류는 막는다
        if (type == CurrencyType.Count || !Enum.IsDefined(typeof(CurrencyType), type))
            throw new ArgumentOutOfRangeException(nameof(type), type, "정의된 재화 종류가 아닙니다.");

        // NaN과 무한대는 막는다
        if (double.IsNaN(amount) || double.IsInfinity(amount))
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "금액은 유한한 수여야 합니다.");

        // 음수는 막는다
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "금액은 0 이상이어야 합니다.");

        Type = type;
        Amount = amount;
    }

    public static Currency operator +(Currency left, Currency right)
    {
        // 같은 종류끼리만 더한다
        EnsureSameType(left, right);
        return new Currency(left.Type, left.Amount + right.Amount);
    }

    public static Currency operator -(Currency left, Currency right)
    {
        // 같은 종류끼리만 빼고, 음수가 되면 0에서 멈춘다
        EnsureSameType(left, right);
        return new Currency(left.Type, Math.Max(0, left.Amount - right.Amount));
    }

    public static Currency operator *(Currency currency, double multiplier)
    {
        // 금액에 배율을 곱한다
        return new Currency(currency.Type, currency.Amount * multiplier);
    }

    public static bool operator ==(Currency left, Currency right)
    {
        // 종류와 금액이 모두 같으면 같다
        return left.Equals(right);
    }

    public static bool operator !=(Currency left, Currency right)
    {
        // 종류나 금액 중 하나라도 다르면 다르다
        return !left.Equals(right);
    }

    public static bool operator <(Currency left, Currency right)
    {
        // 같은 종류끼리만 크기를 비교한다
        return left.CompareTo(right) < 0;
    }

    public static bool operator >(Currency left, Currency right)
    {
        // 같은 종류끼리만 크기를 비교한다
        return left.CompareTo(right) > 0;
    }

    public static bool operator <=(Currency left, Currency right)
    {
        // 같은 종류끼리만 크기를 비교한다
        return left.CompareTo(right) <= 0;
    }

    public static bool operator >=(Currency left, Currency right)
    {
        // 같은 종류끼리만 크기를 비교한다
        return left.CompareTo(right) >= 0;
    }

    public int CompareTo(Currency other)
    {
        // 종류가 다르면 비교하지 않고, 같으면 금액으로 비교한다
        EnsureSameType(this, other);
        return Amount.CompareTo(other.Amount);
    }

    public bool Equals(Currency other)
    {
        // 종류와 금액이 모두 같은지 본다
        return Type == other.Type && Amount.Equals(other.Amount);
    }

    public override bool Equals(object obj)
    {
        // 재화일 때만 종류와 금액을 견준다
        return obj is Currency other && Equals(other);
    }

    public override int GetHashCode()
    {
        // 종류와 금액으로 해시를 만든다
        return HashCode.Combine(Type, Amount);
    }

    public string ToFormattedString()
    {
        // 화면에 적는 글자는 큰 숫자 줄임 형식 하나로 정한다
        return Amount.ToFormattedString();
    }

    public override string ToString()
    {
        // 다른 형식이 생기지 않도록 ToFormattedString과 같게 적는다
        return ToFormattedString();
    }

    private static void EnsureSameType(Currency left, Currency right)
    {
        // 종류가 다르면 계산할 수 없다
        if (left.Type != right.Type)
            throw new InvalidOperationException($"서로 다른 재화끼리는 계산할 수 없습니다: {left.Type}, {right.Type}");
    }
}
