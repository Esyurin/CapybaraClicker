using UnityEditor;

// 출석 디버그 메뉴. Play 중 GameScene에서 하루 넘기기와 출석 초기화를 부른다(에디터 전용)
public static class AttendanceDebugMenu
{
    private const string AdvanceDayMenuPath = "CapybaraClicker/Attendance/하루 넘기기";
    private const string ResetMenuPath = "CapybaraClicker/Attendance/출석 초기화";

    [MenuItem(AdvanceDayMenuPath)]
    private static void AdvanceDay()
    {
        // 매니저에 하루 넘기기를 맡긴다
        AttendanceManager.Instance.DebugAdvanceDay();
    }

    [MenuItem(AdvanceDayMenuPath, true)]
    private static bool ValidateAdvanceDay()
    {
        // Play 중 GameScene에 매니저가 있을 때만 켠다
        return CanUse();
    }

    [MenuItem(ResetMenuPath)]
    private static void ResetAttendance()
    {
        // 매니저에 출석 초기화를 맡긴다
        AttendanceManager.Instance.DebugReset();
    }

    [MenuItem(ResetMenuPath, true)]
    private static bool ValidateResetAttendance()
    {
        // Play 중 GameScene에 매니저가 있을 때만 켠다
        return CanUse();
    }

    private static bool CanUse()
    {
        // Play 중이고 매니저가 있을 때만 쓸 수 있다
        return EditorApplication.isPlaying && AttendanceManager.Instance != null;
    }
}
