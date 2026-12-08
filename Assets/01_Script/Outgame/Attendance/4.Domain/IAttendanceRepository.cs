// 출석 상태를 읽고 쓰는 저장소의 약속
public interface IAttendanceRepository
{
    AttendanceSaveData Load();

    void Save(IReadOnlyAttendance attendance);
}
