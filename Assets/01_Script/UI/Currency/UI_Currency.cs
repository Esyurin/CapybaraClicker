using System;
using TMPro;
using UnityEngine;

public class UI_Currency : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _goldText;

    private void Start()
    {
        GameManager.Instance.OnGoldChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance == null)
            return;

        GameManager.Instance.OnGoldChanged -= Refresh;
    }

    private void Refresh()
    {
        _goldText.text = GameManager.Instance.Gold.ToFormattedString();
    }
}
