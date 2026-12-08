using System;

// 판정에 쓸 KST 기준 오늘 날짜를 주는 약속
public interface IDateProvider
{
    DateTime Today { get; }
}
