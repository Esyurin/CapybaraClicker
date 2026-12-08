using System;
using System.Collections.Generic;

// 출석 상태를 읽기만 하는 약속. 상태는 AttendanceManager로만 바꾼다
public interface IReadOnlyAttendance
{
    int UnlockedCount { get; }
    int ClaimedCount { get; }
    DateTime? LastCheckedDate { get; }
    bool HasClaimable { get; }
    IReadOnlyList<AttendanceReward> Rewards { get; }

    AttendanceSlotState GetSlotState(int day);
}
