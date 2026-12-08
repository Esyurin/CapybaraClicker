using System;

// UTC 시각을 KST 날짜로 바꾸는 정적 함수
public static class KstDate
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(9);

    public static DateTime FromUtc(DateTime utc)
    {
        // 기기 현지 시각은 받지 않는다(Unspecified는 UTC로 본다)
        if (utc.Kind == DateTimeKind.Local)
            throw new ArgumentException("UTC 시각이어야 합니다. 기기 현지 시각(DateTimeKind.Local)은 받지 않습니다.", nameof(utc));

        // UTC에 9시간을 더하고 날짜만 남긴다
        return (utc + Offset).Date;
    }
}
