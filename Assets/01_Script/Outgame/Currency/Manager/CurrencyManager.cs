using System;

// 재화 종류별 잔액을 들고, 바뀔 때마다 OnCurrencyChanged로 바뀐 종류를 알리는 싱글톤
public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    private readonly double[] _balances = new double[(int)CurrencyType.Count];

    public event Action<CurrencyType> OnCurrencyChanged;

    public double Get(CurrencyType type)
    {
        // 해당 종류의 잔액을 돌려준다
        return _balances[(int)type];
    }

    public void Add(CurrencyType type, double amount)
    {
        // 0 이하는 무시한다
        if (amount <= 0)
            return;

        // 잔액을 더하고 알린다
        _balances[(int)type] += amount;
        OnCurrencyChanged?.Invoke(type);
    }

    public bool TrySpend(CurrencyType type, double amount)
    {
        // 0 이하이거나 잔액이 모자라면 빼지 않는다
        if (amount <= 0 || _balances[(int)type] < amount)
            return false;

        // 잔액을 빼고 알린다
        _balances[(int)type] -= amount;
        OnCurrencyChanged?.Invoke(type);
        return true;
    }
}
