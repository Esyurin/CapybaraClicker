using System;
using TMPro;
using UnityEngine;

// 출석 슬롯 하나. 맡은 일차의 상태에 따라 오브젝트를 켜고 끄고, 보상 금액을 적는다
public class UI_AttendanceSlot : MonoBehaviour
{
    private const string GoldName = "골드";
    private const string GemName = "젬";

    [SerializeField] private int _day;
    [SerializeField] private TextMeshProUGUI _amountText;
    [SerializeField] private GameObject[] _claimedObjects;
    [SerializeField] private GameObject[] _claimableObjects;

    private void Awake()
    {
        // 일차는 1부터 7까지여야 한다
        if (_day < 1 || _day > Attendance.DayCount)
            Debug.LogError($"{name}: Day는 1부터 {Attendance.DayCount}까지여야 합니다. (지금 값: {_day})");

        // 금액 글자 칸이 비었으면 알린다
        if (_amountText == null)
            Debug.LogError($"{name}: Amount Text 칸을 채워야 합니다.");

        // 상태 오브젝트 배열에 빈 칸이 있으면 알린다
        if (HasEmpty(_claimedObjects))
            Debug.LogError($"{name}: Claimed Objects에 Check, CheckIcon, DoneCover를 채워야 합니다.");

        if (HasEmpty(_claimableObjects))
            Debug.LogError($"{name}: Claimable Objects에 Highlight, ReadyBg(Slot7은 ReadyGlow), Sparkle을 채워야 합니다.");
    }

    public void Draw(IReadOnlyAttendance attendance)
    {
        // 맡은 일차의 상태를 읽는다
        AttendanceSlotState state = attendance.GetSlotState(_day);

        // 받음이면 받음 오브젝트만, 받을 칸이면 받을 칸 오브젝트만 켠다. 아직이면 모두 끈다(스펙 4.3)
        SetAllActive(_claimedObjects, state == AttendanceSlotState.Claimed);
        SetAllActive(_claimableObjects, state == AttendanceSlotState.Claimable);

        // 보상 금액과 재화 이름을 테이블 값으로 적는다(예: +100 골드)
        Currency reward = attendance.Rewards[_day - 1].Reward;
        _amountText.text = $"+{reward.ToFormattedString()} {GetCurrencyName(reward.Type)}";
    }

    private static string GetCurrencyName(CurrencyType type)
    {
        // 화면에 보일 재화 이름을 돌려준다
        switch (type)
        {
            case CurrencyType.Gold:
                return GoldName;
            case CurrencyType.Gem:
                return GemName;
            default:
                return type.ToString();
        }
    }

    private static bool HasEmpty(GameObject[] objects)
    {
        // 배열이 없거나, 비었거나, 빈 칸이 하나라도 있으면 참이다
        return objects == null || objects.Length == 0 || Array.IndexOf(objects, null) >= 0;
    }

    private static void SetAllActive(GameObject[] objects, bool isActive)
    {
        // 배열의 오브젝트를 모두 켜거나 끈다
        foreach (GameObject target in objects)
            target.SetActive(isActive);
    }
}
