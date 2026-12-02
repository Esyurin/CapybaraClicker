using System;
using Unity.VisualScripting;
using UnityEngine;

public class GameManager : SingletonBehaviour<GameManager>
{
    [SerializeField] private double _clickPower = 1;
    [SerializeField] private double _autoPower = 1;

    private double _gold;

    public event Action OnGoldChanged;

    public double Gold => _gold;
    public double ClickPower => _clickPower;
    public double AutoPower => _autoPower;

    public void AddGold(double amount)
    {
        if (amount <= 0)
            return;

        _gold += amount;

        Debug.Log($"골드: {amount}");
        OnGoldChanged?.Invoke();
    }
}
