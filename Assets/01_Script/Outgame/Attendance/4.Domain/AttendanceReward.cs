using System;
using UnityEngine;

// 출석 보상 한 줄의 기획 값. 서버 CSV에서 만들고 코드에서는 읽기만 한다
[Serializable]
public class AttendanceReward
{
    [SerializeField] private CurrencyType _type;
    [SerializeField] private double _amount;

    public AttendanceReward()
    {
        // 직렬화와 JsonUtility로 값을 채울 때 쓰는 빈 생성자다
    }

    public AttendanceReward(CurrencyType type, double amount)
    {
        // 받은 종류와 금액을 그대로 담는다. 검사는 재화로 바꿀 때 Currency가 맡는다
        _type = type;
        _amount = amount;
    }

    public Currency Reward => new Currency(_type, _amount);
}
