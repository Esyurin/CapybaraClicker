// 업그레이드 하나를 사는 일(비용 빼기 + 레벨 올리기)을 맡는 유스케이스 클래스.
public class PurchaseUpgradeUseCase
{
    public bool CanExecute(UpgradeType type)
    {
        // 최대 레벨이면 살 수 없다.
        IReadOnlyUpgrade upgrade = UpgradeManager.Instance.Get(type);
        if (upgrade.IsMaxLevel)
        {
            return false;
        }

        // 비용 재화의 잔액이 비용 이상일 때만 살 수 있다.
        Currency cost = upgrade.Cost;
        return CurrencyManager.Instance.Get(cost.Type) >= cost;
    }

    public bool Execute(UpgradeType type)
    {
        // 살 수 없으면 아무것도 바꾸지 않고 끝낸다.
        if (!CanExecute(type))
        {
            return false;
        }

        // 레벨이 오르기 전의 비용을 구해 잔액에서 뺀다.
        Currency cost = UpgradeManager.Instance.Get(type).Cost;
        if (!CurrencyManager.Instance.TrySpend(cost))
        {
            return false;
        }

        // 비용을 냈으니 레벨을 하나 올린다.
        return UpgradeManager.Instance.TryLevelUp(type);
    }
}
