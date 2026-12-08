using System;
using UnityEngine;

// 출석 보상 한 줄의 기획 값. Inspector에서 넣고 코드에서는 읽기만 한다
[Serializable]
public class AttendanceReward
{
    [SerializeField] private CurrencyType _type;
    [SerializeField] private double _amount;

    public Currency Reward => new Currency(_type, _amount);
}
