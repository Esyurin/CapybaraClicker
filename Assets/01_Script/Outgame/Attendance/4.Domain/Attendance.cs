using System;
using System.Collections.Generic;

// 출석 상태(열린 칸 수, 받은 칸 수, 마지막 판정일)를 들고 판정과 수령 규칙을 맡는 엔티티
public class Attendance : IReadOnlyAttendance
{
    public const int DayCount = 7;

    public int UnlockedCount { get; private set; }
    public int ClaimedCount { get; private set; }
    public DateTime? LastCheckedDate { get; private set; }
    public bool HasClaimable => ClaimedCount < UnlockedCount;
    public IReadOnlyList<AttendanceReward> Rewards { get; }

    public Attendance(IReadOnlyList<AttendanceReward> rewards, int unlockedCount, int claimedCount, DateTime? lastCheckedDate)
    {
        // 보상 7줄이 올바른지 본다
        ValidateRewards(rewards);

        // 받은 칸 수는 0 이상이어야 한다
        if (claimedCount < 0)
            throw new ArgumentOutOfRangeException(nameof(claimedCount), claimedCount, "받은 칸 수는 0 이상이어야 합니다.");

        // 열린 칸 수는 7을 넘을 수 없다
        if (unlockedCount > DayCount)
            throw new ArgumentOutOfRangeException(nameof(unlockedCount), unlockedCount, $"열린 칸 수는 {DayCount}을 넘을 수 없습니다.");

        // 받은 칸 수는 열린 칸 수를 넘을 수 없다
        if (claimedCount > unlockedCount)
            throw new ArgumentOutOfRangeException(nameof(claimedCount), claimedCount, $"받은 칸 수는 열린 칸 수({unlockedCount})를 넘을 수 없습니다.");

        // 보상과 상태를 담는다
        Rewards = rewards;
        UnlockedCount = unlockedCount;
        ClaimedCount = claimedCount;
        LastCheckedDate = lastCheckedDate?.Date;
    }

    public static Attendance Restore(IReadOnlyList<AttendanceReward> rewards, AttendanceSaveData saveData)
    {
        // 카운터는 0~7로 잘라 쓴다
        int unlockedCount = Math.Clamp(saveData.UnlockedCount, 0, DayCount);
        int claimedCount = Math.Clamp(saveData.ClaimedCount, 0, DayCount);

        // 받은 칸 수가 더 크면 열린 칸 수를 올려 맞춘다(내리면 중복 지급이 된다)
        unlockedCount = Math.Max(unlockedCount, claimedCount);

        // 맞춘 값으로 출석을 만든다
        return new Attendance(rewards, unlockedCount, claimedCount, saveData.LastCheckedDate);
    }

    public bool CheckIn(DateTime today)
    {
        // 시각은 버리고 날짜만 쓴다
        DateTime todayDate = today.Date;

        // 새 날(판정일이 없거나 오늘 > 판정일)이 아니면 아무것도 하지 않는다
        if (LastCheckedDate.HasValue && todayDate <= LastCheckedDate.Value)
            return false;

        // 새 날이면 판정일은 항상 오늘로 바꾼다
        LastCheckedDate = todayDate;

        // 한 바퀴를 다 받았으면(받은 칸 7) 두 카운터를 0으로 돌려 새 바퀴를 시작한다
        if (ClaimedCount == DayCount)
        {
            UnlockedCount = 0;
            ClaimedCount = 0;
        }

        // 상한(7칸)이 아닐 때만 칸을 하나 연다
        if (UnlockedCount < DayCount)
            UnlockedCount++;

        // 새 날이었음을 알린다
        return true;
    }

    public bool TryClaim(out IReadOnlyList<Currency> rewards)
    {
        // 받을 칸이 없으면 빈 목록과 함께 상태를 그대로 둔다
        if (!HasClaimable)
        {
            rewards = Array.Empty<Currency>();
            return false;
        }

        // 받을 칸(ClaimedCount + 1 ~ UnlockedCount)의 보상을 모은다
        List<Currency> claimed = new List<Currency>();
        for (int day = ClaimedCount + 1; day <= UnlockedCount; day++)
            claimed.Add(Rewards[day - 1].Reward);

        // 받은 칸 수를 열린 칸 수까지 따라잡게 한다
        ClaimedCount = UnlockedCount;
        rewards = claimed;
        return true;
    }

    public AttendanceSlotState GetSlotState(int day)
    {
        // 일차는 1부터 7까지다
        if (day < 1 || day > DayCount)
            throw new ArgumentOutOfRangeException(nameof(day), day, $"일차는 1부터 {DayCount}까지여야 합니다.");

        // 받은 칸(1 ~ ClaimedCount)이면 받음이다
        if (day <= ClaimedCount)
            return AttendanceSlotState.Claimed;

        // 받을 칸(ClaimedCount + 1 ~ UnlockedCount)이면 받을 칸이다
        if (day <= UnlockedCount)
            return AttendanceSlotState.Claimable;

        // 나머지는 아직 열리지 않았다
        return AttendanceSlotState.Locked;
    }

    private static void ValidateRewards(IReadOnlyList<AttendanceReward> rewards)
    {
        // 보상이 없으면 만들 수 없다
        if (rewards == null)
            throw new ArgumentNullException(nameof(rewards));

        // 보상은 하루에 한 줄씩 7줄이어야 한다
        if (rewards.Count != DayCount)
            throw new ArgumentException($"출석 보상은 {DayCount}줄이어야 합니다. (지금 줄 수: {rewards.Count})", nameof(rewards));

        // 줄마다 비어 있지 않고, 재화로 만들 수 있어야 한다
        for (int i = 0; i < rewards.Count; i++)
        {
            // 비어 있는 줄은 막는다
            if (rewards[i] == null)
                throw new ArgumentException($"출석 보상 {i + 1}일차 줄이 비어 있습니다.", nameof(rewards));

            // 잘못된 금액이나 종류면 Currency가 ArgumentOutOfRangeException을 던진다
            _ = rewards[i].Reward;
        }
    }
}
