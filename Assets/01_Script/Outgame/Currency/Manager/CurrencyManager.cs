using System;

// 재화 종류별 잔액을 들고 저장소에 저장·불러오며, 바뀔 때마다 OnCurrencyChanged로 바뀐 종류를 알리는 싱글톤
public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    private readonly double[] _balances = new double[(int)CurrencyType.Count];

    private ICurrencyRepository _repository;

    public event Action<CurrencyType> OnCurrencyChanged;

    protected override void OnAwake()
    {
        // 저장소를 만든다
        _repository = new PlayerPrefsCurrencyRepository();

        // 저장된 잔액을 불러온다
        LoadBalances();
    }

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

        // 잔액을 더하고 저장한 뒤 알린다
        _balances[(int)type] += amount;
        _repository.Save(type, _balances[(int)type]);
        OnCurrencyChanged?.Invoke(type);
    }

    public bool TrySpend(CurrencyType type, double amount)
    {
        // 0 이하이거나 잔액이 모자라면 빼지 않는다
        if (amount <= 0 || _balances[(int)type] < amount)
            return false;

        // 잔액을 빼고 저장한 뒤 알린다
        _balances[(int)type] -= amount;
        _repository.Save(type, _balances[(int)type]);
        OnCurrencyChanged?.Invoke(type);
        return true;
    }

    private void LoadBalances()
    {
        // 재화 종류마다 저장소에서 잔액을 불러와 채운다
        for (int i = 0; i < (int)CurrencyType.Count; i++)
            _balances[i] = _repository.Load((CurrencyType)i);
    }
}
