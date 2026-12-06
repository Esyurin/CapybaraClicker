using System;
using TMPro;
using UnityEngine;

public class UI_Currency : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _goldText;

    private void Start()
    {
        CurrencyManager.Instance.OnCurrencyChanged += Refresh;
        Refresh(CurrencyType.Gold);
    }

    private void OnDestroy()
    {
        if (CurrencyManager.Instance == null)
            return;

        CurrencyManager.Instance.OnCurrencyChanged -= Refresh;
    }

    private void Refresh(CurrencyType type)
    {
        // 골드가 아니면 다시 그리지 않는다
        if (type != CurrencyType.Gold)
            return;

        // 골드 잔액을 다시 적는다
        _goldText.text = CurrencyManager.Instance.Get(CurrencyType.Gold).ToFormattedString();
    }
}
