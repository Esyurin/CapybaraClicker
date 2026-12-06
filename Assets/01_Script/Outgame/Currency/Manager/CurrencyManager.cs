using System;

// 골드와 젬 잔액을 들고, 바뀔 때마다 OnCurrencyChanged로 알리는 싱글톤
public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    private double _gold;
    private double _gem;

    public event Action OnCurrencyChanged;

    public double Gold => _gold;
    public double Gem => _gem;

    public void AddGold(double amount)
    {
        // 0 이하는 무시한다
        if (amount <= 0)
            return;

        // 잔액을 더하고 알린다
        _gold += amount;
        OnCurrencyChanged?.Invoke();
    }

    public void AddGem(double amount)
    {
        // 0 이하는 무시한다
        if (amount <= 0)
            return;

        // 잔액을 더하고 알린다
        _gem += amount;
        OnCurrencyChanged?.Invoke();
    }

    public bool TrySpendGold(double amount)
    {
        // 0 이하이거나 잔액이 모자라면 빼지 않는다
        if (amount <= 0 || _gold < amount)
            return false;

        // 잔액을 빼고 알린다
        _gold -= amount;
        OnCurrencyChanged?.Invoke();
        return true;
    }

    public bool TrySpendGem(double amount)
    {
        // 0 이하이거나 잔액이 모자라면 빼지 않는다
        if (amount <= 0 || _gem < amount)
            return false;

        // 잔액을 빼고 알린다
        _gem -= amount;
        OnCurrencyChanged?.Invoke();
        return true;
    }
}
