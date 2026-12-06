using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

// 정해 둔 재화 종류의 잔액을 글자로 보여 주고, 그 종류가 바뀔 때만 다시 그리는 UI
public class UI_Currency : MonoBehaviour
{
    [SerializeField] private CurrencyType _currencyType = CurrencyType.Gold;
    [FormerlySerializedAs("_goldText")]
    [SerializeField] private TextMeshProUGUI _valueText;

    private void Start()
    {
        // 재화가 바뀌면 알림을 받고, 처음 잔액을 한 번 그린다
        CurrencyManager.Instance.OnCurrencyChanged += Refresh;
        Refresh(CurrencyManager.Instance.Get(_currencyType));
    }

    private void OnDestroy()
    {
        // 매니저가 먼저 사라졌으면 넘어간다
        if (CurrencyManager.Instance == null)
            return;

        // 알림 구독을 끊는다
        CurrencyManager.Instance.OnCurrencyChanged -= Refresh;
    }

    private void Refresh(Currency balance)
    {
        // 맡은 종류가 아니면 다시 그리지 않는다
        if (balance.Type != _currencyType)
            return;

        // 맡은 종류의 잔액을 다시 적는다
        _valueText.text = balance.ToFormattedString();
    }
}
