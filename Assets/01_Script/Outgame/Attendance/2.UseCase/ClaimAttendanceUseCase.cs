using System.Collections.Generic;

// 받을 칸을 모두 받는 일(상태 저장 → 보상 지급)을 맡는 유스케이스
public class ClaimAttendanceUseCase
{
    public bool CanExecute()
    {
        // 출석 상태가 없으면(받는 중·쓸 수 없음) 받을 수 없다
        IReadOnlyAttendance attendance = AttendanceManager.Instance.Get();
        if (attendance == null)
            return false;

        // 받을 칸이 있을 때만 받을 수 있다
        return attendance.HasClaimable;
    }

    public bool Execute()
    {
        // 받을 수 없으면 아무것도 바꾸지 않고 끝낸다
        if (!CanExecute())
            return false;

        // 매니저가 받은 칸 수를 먼저 저장한다(중복 지급을 막으려고 지급보다 앞선다)
        if (!AttendanceManager.Instance.TryClaim(out IReadOnlyList<Currency> rewards))
            return false;

        // 저장한 뒤에 받은 보상을 하나씩 지급한다
        foreach (Currency reward in rewards)
            CurrencyManager.Instance.Add(reward);

        return true;
    }
}
