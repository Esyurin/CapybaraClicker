using System;
using UnityEngine;

// 업그레이드 한 줄의 기획 값. Inspector에서 넣고 코드에서는 읽기만 한다
[Serializable]
public class UpgradeSpec
{
    [SerializeField] private UpgradeType _type;
    [SerializeField] private string _name;
    [SerializeField] private string _descriptionFormat;
    [SerializeField] private CurrencyType _costCurrencyType = CurrencyType.Gold;
    [SerializeField] private double _baseCost;
    [SerializeField] private double _costGrowthRate;
    [SerializeField] private double _effectPerLevel;
    [SerializeField] private int _maxLevel;

    public UpgradeType Type => _type;
    public string Name => _name;
    public string DescriptionFormat => _descriptionFormat;
    public CurrencyType CostCurrencyType => _costCurrencyType;
    public double BaseCost => _baseCost;
    public double CostGrowthRate => _costGrowthRate;
    public double EffectPerLevel => _effectPerLevel;
    public int MaxLevel => _maxLevel;
}
