using System;

// 기기 UTC 시각으로 KST 오늘 날짜를 주는 날짜 공급자
public class DeviceDateProvider : IDateProvider
{
    public DateTime Today => KstDate.FromUtc(DateTime.UtcNow);
}
