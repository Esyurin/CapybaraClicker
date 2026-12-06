using System;

// 재화 종류별 잔액을 들고 저장소에 저장·불러오며, 바뀔 때마다 OnCurrencyChanged로 바뀐 뒤의 잔액을 알리는 싱글톤
public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    private readonly Currency[] _balances = new Currency[(int)CurrencyType.Count];

    private ICurrencyRepository _repository;

    public event Action<Currency> OnCurrencyChanged;

    protected override void OnAwake()
    {
        // 저장소를 만든다
        _repository = new PlayerPrefsCurrencyRepository();

        // 저장된 잔액을 불러온다
        LoadBalances();
    }

    public Currency Get(CurrencyType type)
    {
        // 해당 종류의 잔액을 돌려준다
        return _balances[(int)type];
    }

    public void Add(Currency amount)
    {
        // 0은 무시한다
        if (amount.IsZero)
            return;

        // 잔액을 더하고 저장한 뒤 알린다
        int index = (int)amount.Type;
        _balances[index] += amount;
        _repository.Save(_balances[index]);
        OnCurrencyChanged?.Invoke(_balances[index]);
    }

    public bool TrySpend(Currency cost)
    {
        // 0이거나 잔액이 모자라면 빼지 않는다
        int index = (int)cost.Type;
        if (cost.IsZero || _balances[index] < cost)
            return false;

        // 잔액을 빼고 저장한 뒤 알린다
        _balances[index] -= cost;
        _repository.Save(_balances[index]);
        OnCurrencyChanged?.Invoke(_balances[index]);
        return true;
    }

    private void LoadBalances()
    {
        // 재화 종류마다 저장소에서 잔액을 불러와 채운다
        for (int i = 0; i < (int)CurrencyType.Count; i++)
            _balances[i] = _repository.Load((CurrencyType)i);
    }
}
