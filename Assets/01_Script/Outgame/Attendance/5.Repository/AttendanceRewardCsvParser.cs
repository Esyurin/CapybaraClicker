using System;
using System.Collections.Generic;
using System.Globalization;
using CsvHelper;

// 출석 보상 CSV 문자열을 읽어 1~7일차 보상 7줄로 바꾸는 파서
public static class AttendanceRewardCsvParser
{
    private const string DayHeader = "day";
    private const string TypeHeader = "type";
    private const string AmountHeader = "amount";
    private const string GoldName = "Gold";
    private const string GemName = "Gem";

    private static readonly CsvReaderOptions ReaderOptions = new CsvReaderOptions
    {
        HasHeader = true,
        SkipEmptyLines = true,
        TrimWhitespace = true,
        FormatProvider = CultureInfo.InvariantCulture,
        MissingField = CsvMissingFieldHandling.ReturnEmpty,
        MalformedData = CsvMalformedDataHandling.Throw,
        FieldCountMismatch = CsvFieldCountHandling.Allow
    };

    public static bool TryParse(string csv, out IReadOnlyList<AttendanceReward> rewards, out string error)
    {
        rewards = null;

        try
        {
            // 받은 문자열을 읽기 설정으로 연다
            using CsvReader reader = CsvReader.FromText(csv, ReaderOptions);

            // 머리글에서 세 열의 위치를 찾는다. 하나라도 없으면 실패한다
            IReadOnlyList<string> headers = reader.Headers;
            if (!TryFindHeader(headers, DayHeader, out int dayIndex)
                || !TryFindHeader(headers, TypeHeader, out int typeIndex)
                || !TryFindHeader(headers, AmountHeader, out int amountIndex))
            {
                error = $"머리글에 '{GetMissingHeader(headers)}' 열이 없습니다.";
                return false;
            }

            // 일차별 보상을 담을 7칸과 읽은 줄 수를 준비한다
            AttendanceReward[] slots = new AttendanceReward[Attendance.DayCount];
            int rowCount = 0;

            while (reader.Read())
            {
                // 7줄을 넘으면 더 읽지 않는다
                rowCount++;
                if (rowCount > Attendance.DayCount)
                {
                    error = $"데이터 줄은 {Attendance.DayCount}줄이어야 합니다. ({Attendance.DayCount + 1}줄 이상)";
                    return false;
                }

                // 이 줄의 일차·종류·금액을 읽고 검사한다
                long rowNumber = reader.RowNumber;
                if (!TryReadRow(reader, dayIndex, typeIndex, amountIndex, out int day, out AttendanceReward reward, out string rowError))
                {
                    error = $"{rowNumber}번째 데이터 줄: {rowError}";
                    return false;
                }

                // 같은 일차가 두 번 나오면 실패한다
                if (slots[day - 1] != null)
                {
                    error = $"{rowNumber}번째 데이터 줄: day {day}이 두 번 나옵니다.";
                    return false;
                }

                // 일차 자리에 보상을 넣는다
                slots[day - 1] = reward;
            }

            // 데이터 줄은 정확히 7줄이어야 한다(일차가 겹치지 않으므로 이때 7칸이 모두 찬다)
            if (rowCount != Attendance.DayCount)
            {
                error = $"데이터 줄은 {Attendance.DayCount}줄이어야 합니다. (지금 {rowCount}줄)";
                return false;
            }

            // 7칸을 결과로 내보낸다
            rewards = slots;
            error = null;
            return true;
        }
        catch (CsvFormatException exception)
        {
            // 따옴표가 깨진 줄처럼 CSV 자체가 깨졌으면 실패로 알린다
            error = $"CSV 형식이 깨졌습니다: {exception.Message}";
            return false;
        }
    }

    private static bool TryFindHeader(IReadOnlyList<string> headers, string name, out int index)
    {
        // 대소문자까지 같은 첫 머리글의 위치를 찾는다
        for (int i = 0; i < headers.Count; i++)
        {
            if (string.Equals(headers[i], name, StringComparison.Ordinal))
            {
                index = i;
                return true;
            }
        }

        index = -1;
        return false;
    }

    private static string GetMissingHeader(IReadOnlyList<string> headers)
    {
        // 빠진 첫 머리글 이름을 돌려준다
        if (!TryFindHeader(headers, DayHeader, out _))
            return DayHeader;

        if (!TryFindHeader(headers, TypeHeader, out _))
            return TypeHeader;

        return AmountHeader;
    }

    private static bool TryReadRow(CsvReader reader, int dayIndex, int typeIndex, int amountIndex, out int day, out AttendanceReward reward, out string error)
    {
        reward = null;

        // 일차는 1~7의 정수여야 한다
        string dayText = reader.GetString(dayIndex);
        if (!int.TryParse(dayText, NumberStyles.Integer, CultureInfo.InvariantCulture, out day) || day < 1 || day > Attendance.DayCount)
        {
            error = $"day 값 '{dayText}'는 1~{Attendance.DayCount}의 정수여야 합니다.";
            return false;
        }

        // 종류는 Gold 또는 Gem이어야 한다
        string typeText = reader.GetString(typeIndex);
        if (!TryParseType(typeText, out CurrencyType type))
        {
            error = $"type 값 '{typeText}'는 {GoldName} 또는 {GemName}이어야 합니다.";
            return false;
        }

        // 금액은 유한한 0 이상의 숫자여야 한다(NaN·Infinity 글자도 실수로 읽히므로 따로 막는다)
        string amountText = reader.GetString(amountIndex);
        if (!double.TryParse(amountText, NumberStyles.Float, CultureInfo.InvariantCulture, out double amount)
            || double.IsNaN(amount) || double.IsInfinity(amount) || amount < 0)
        {
            error = $"amount 값 '{amountText}'는 0 이상의 숫자여야 합니다.";
            return false;
        }

        // 읽은 값으로 보상 한 줄을 만든다
        reward = new AttendanceReward(type, amount);
        error = null;
        return true;
    }

    private static bool TryParseType(string value, out CurrencyType type)
    {
        // 정확히 Gold 또는 Gem일 때만 받는다. Count나 숫자 글자는 받지 않는다
        switch (value)
        {
            case GoldName:
                type = CurrencyType.Gold;
                return true;
            case GemName:
                type = CurrencyType.Gem;
                return true;
            default:
                type = default;
                return false;
        }
    }
}
