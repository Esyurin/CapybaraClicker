using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 업그레이드 패널의 한 줄. 고른 업그레이드를 그리고 구매 버튼으로 산다. 그 레벨이나 비용 재화가 바뀌면 다시 그린다
public class UI_UpgradeItem : MonoBehaviour
{
    private const string MaxCostText = "MAX";

    [SerializeField] private UpgradeType _type;

    [Header("글자")]
    [SerializeField] private TextMeshProUGUI _levelText;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private TextMeshProUGUI _costText;

    [Header("버튼")]
    [SerializeField] private Button _buyButton;

    private PurchaseUpgradeUseCase _purchaseUseCase;

    private void Start()
    {
        // 구매를 맡을 유스케이스를 만든다
        _purchaseUseCase = new PurchaseUpgradeUseCase();

        // 업그레이드나 재화가 바뀌면 알림을 받는다
        UpgradeManager.Instance.OnUpgradeChanged += Refresh;
        CurrencyManager.Instance.OnCurrencyChanged += RefreshByCurrency;

        // 구매 버튼을 누르면 OnBuyButtonClicked가 불리게 한다
        _buyButton.onClick.AddListener(OnBuyButtonClicked);

        // 처음 모습을 한 번 그린다
        Draw(UpgradeManager.Instance.Get(_type));
    }

    private void Refresh(IReadOnlyUpgrade upgrade)
    {
        // 맡은 업그레이드가 아니면 다시 그리지 않는다
        if (upgrade.Type != _type)
            return;

        // 바뀐 업그레이드를 다시 그린다
        Draw(upgrade);
    }

    private void RefreshByCurrency(Currency balance)
    {
        // 비용으로 쓰는 재화가 아니면 다시 그리지 않는다
        IReadOnlyUpgrade upgrade = UpgradeManager.Instance.Get(_type);
        if (balance.Type != upgrade.Spec.CostCurrencyType)
            return;

        // 살 수 있는지가 바뀌었을 수 있으므로 다시 그린다
        Draw(upgrade);
    }

    private void Draw(IReadOnlyUpgrade upgrade)
    {
        // 레벨과 이름을 적는다
        _levelText.text = "Lv." + upgrade.Level;
        _nameText.text = upgrade.Spec.Name;

        // 설명 형식의 {0}에 지금 효과를 넣는다
        _descriptionText.text = string.Format(upgrade.Spec.DescriptionFormat, upgrade.Effect.ToFormattedString());

        // 최대 레벨이면 MAX를, 아니면 지금 비용을 적는다
        _costText.text = upgrade.IsMaxLevel ? MaxCostText : upgrade.Cost.ToFormattedString();

        // 살 수 있을 때만 구매 버튼을 켠다
        _buyButton.interactable = _purchaseUseCase.CanExecute(_type);
    }

    private void OnBuyButtonClicked()
    {
        // 유스케이스로 산다 (바뀐 모습은 레벨·재화 알림을 받아 다시 그린다)
        _purchaseUseCase.Execute(_type);
    }
}
