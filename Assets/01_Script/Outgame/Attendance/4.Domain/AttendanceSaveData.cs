using System;

// 저장소에서 읽은 출석 값을 검사 없이 그대로 담는 묶음
public readonly struct AttendanceSaveData
{
    public int UnlockedCount { get; }
    public int ClaimedCount { get; }
    public DateTime? LastCheckedDate { get; }

    public AttendanceSaveData(int unlockedCount, int claimedCount, DateTime? lastCheckedDate)
    {
        // 읽은 값을 검사 없이 그대로 담는다
        UnlockedCount = unlockedCount;
        ClaimedCount = claimedCount;
        LastCheckedDate = lastCheckedDate;
    }
}
