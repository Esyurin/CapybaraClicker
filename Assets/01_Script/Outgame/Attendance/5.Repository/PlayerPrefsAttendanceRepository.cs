using System;
using System.Globalization;
using UnityEngine;

// 출석 상태를 계정마다 다른 키로 PlayerPrefs에 저장하는 저장소. 예: {이메일}_Attendance_ClaimedCount
public class PlayerPrefsAttendanceRepository : IAttendanceRepository
{
    private const string KeyPrefix = "Attendance_";
    private const string UnlockedCountKey = "UnlockedCount";
    private const string ClaimedCountKey = "ClaimedCount";
    private const string LastCheckedDateKey = "LastCheckedDate";
    private const string DateFormat = "yyyy-MM-dd";

    private readonly string _email;

    public PlayerPrefsAttendanceRepository(string email)
    {
        // 이메일이 없으면 계정마다 키를 나눌 수 없다
        if (string.IsNullOrEmpty(email))
            throw new ArgumentException("저장 키에 붙일 이메일이 비어 있습니다.", nameof(email));

        // 모든 키 앞에 붙일 이메일을 들고 있는다
        _email = email;
    }

    public AttendanceSaveData Load()
    {
        // 두 카운터를 읽고, 없으면 0으로 둔다(범위 검사는 Attendance.Restore가 맡는다)
        int unlockedCount = PlayerPrefs.GetInt(GetKey(UnlockedCountKey), 0);
        int claimedCount = PlayerPrefs.GetInt(GetKey(ClaimedCountKey), 0);

        // 판정일을 읽고, 없거나 날짜로 읽히지 않으면 null로 둔다
        string saved = PlayerPrefs.GetString(GetKey(LastCheckedDateKey), string.Empty);
        DateTime? lastCheckedDate = null;
        if (DateTime.TryParseExact(saved, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
            lastCheckedDate = parsed;

        // 읽은 값을 그대로 묶어 돌려준다
        return new AttendanceSaveData(unlockedCount, claimedCount, lastCheckedDate);
    }

    public void Save(IReadOnlyAttendance attendance)
    {
        // 두 카운터를 저장한다
        PlayerPrefs.SetInt(GetKey(UnlockedCountKey), attendance.UnlockedCount);
        PlayerPrefs.SetInt(GetKey(ClaimedCountKey), attendance.ClaimedCount);

        // 판정일은 yyyy-MM-dd로 적고, 없으면 키를 지운다
        if (attendance.LastCheckedDate.HasValue)
            PlayerPrefs.SetString(GetKey(LastCheckedDateKey), attendance.LastCheckedDate.Value.ToString(DateFormat, CultureInfo.InvariantCulture));
        else
            PlayerPrefs.DeleteKey(GetKey(LastCheckedDateKey));

        // 세 값을 쓴 뒤 디스크에 한 번 기록한다
        PlayerPrefs.Save();
    }

    private string GetKey(string item)
    {
        // 이메일을 앞에 붙여 계정과 항목마다 다른 키를 만든다. 예: {이메일}_Attendance_ClaimedCount
        return $"{_email}_{KeyPrefix}{item}";
    }
}
