using System;
using TMPro;
using UnityEngine;

public class UI_Currency : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _goldText;

    private void Start()
    {
        CurrencyManager.Instance.OnCurrencyChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (CurrencyManager.Instance == null)
            return;

        CurrencyManager.Instance.OnCurrencyChanged -= Refresh;
    }

    private void Refresh()
    {
        _goldText.text = CurrencyManager.Instance.Gold.ToFormattedString();
    }
}
