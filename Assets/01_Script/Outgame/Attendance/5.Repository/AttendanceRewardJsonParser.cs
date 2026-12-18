using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// 출석 보상 API의 JSON({"rewards": [{"day", "type", "amount"}, ...]})을 읽어 1~7일차 보상 7줄로 바꾸는 파서
public static class AttendanceRewardJsonParser
{
    private const string RewardsKey = "rewards";
    private const string DayKey = "day";
    private const string TypeKey = "type";
    private const string AmountKey = "amount";
    private const string GoldName = "Gold";
    private const string GemName = "Gem";

    public static bool TryParse(string json, out IReadOnlyList<AttendanceReward> rewards, out string error)
    {
        rewards = null;

        // 본문이 비어 있으면 실패한다
        if (string.IsNullOrWhiteSpace(json))
        {
            error = "본문이 비어 있습니다.";
            return false;
        }

        // 받은 문자열을 JSON으로 연다. 깨졌으면 실패한다
        JToken root;
        try
        {
            root = JToken.Parse(json);
        }
        catch (JsonException exception)
        {
            error = $"JSON 형식이 깨졌습니다: {exception.Message}";
            return false;
        }

        // 최상위 객체에서 rewards 배열을 찾는다. 없으면 실패한다
        if (!(root is JObject rootObject) || !(rootObject[RewardsKey] is JArray rows))
        {
            error = $"'{RewardsKey}' 배열이 없습니다.";
            return false;
        }

        // 보상은 정확히 7줄이어야 한다
        if (rows.Count != Attendance.DayCount)
        {
            error = $"보상은 {Attendance.DayCount}줄이어야 합니다. (지금 {rows.Count}줄)";
            return false;
        }

        // 일차별 보상을 담을 7칸을 준비한다
        AttendanceReward[] slots = new AttendanceReward[Attendance.DayCount];

        for (int i = 0; i < rows.Count; i++)
        {
            // 이 줄의 일차·종류·금액을 읽고 검사한다
            int rowNumber = i + 1;
            if (!TryReadRow(rows[i], out int day, out AttendanceReward reward, out string rowError))
            {
                error = $"{rowNumber}번째 보상: {rowError}";
                return false;
            }

            // 같은 일차가 두 번 나오면 실패한다
            if (slots[day - 1] != null)
            {
                error = $"{rowNumber}번째 보상: day {day}이 두 번 나옵니다.";
                return false;
            }

            // 일차 자리에 보상을 넣는다
            slots[day - 1] = reward;
        }

        // 7칸을 결과로 내보낸다(7줄이고 일차가 겹치지 않으므로 7칸이 모두 찬다)
        rewards = slots;
        error = null;
        return true;
    }

    private static bool TryReadRow(JToken row, out int day, out AttendanceReward reward, out string error)
    {
        day = 0;
        reward = null;

        // 보상 한 줄은 객체여야 한다
        if (!(row is JObject rowObject))
        {
            error = "보상은 객체여야 합니다.";
            return false;
        }

        // 일차는 1~7의 정수여야 한다(문자열이나 실수는 받지 않는다)
        JToken dayToken = rowObject[DayKey];
        if (!(dayToken is JValue dayValue) || !(dayValue.Value is long dayNumber) || dayNumber < 1 || dayNumber > Attendance.DayCount)
        {
            error = $"day 값 '{dayToken}'는 1~{Attendance.DayCount}의 정수여야 합니다.";
            return false;
        }

        day = (int)dayNumber;

        // 종류는 Gold 또는 Gem 문자열이어야 한다
        JToken typeToken = rowObject[TypeKey];
        string typeText = typeToken != null && typeToken.Type == JTokenType.String ? (string)typeToken : null;
        if (!TryParseType(typeText, out CurrencyType type))
        {
            error = $"type 값 '{typeToken}'는 {GoldName} 또는 {GemName}이어야 합니다.";
            return false;
        }

        // 금액은 유한한 0 이상의 숫자여야 한다(문자열 숫자, NaN, Infinity는 받지 않는다)
        JToken amountToken = rowObject[AmountKey];
        if (amountToken == null || (amountToken.Type != JTokenType.Integer && amountToken.Type != JTokenType.Float))
        {
            error = $"amount 값 '{amountToken}'는 0 이상의 숫자여야 합니다.";
            return false;
        }

        double amount = (double)amountToken;
        if (double.IsNaN(amount) || double.IsInfinity(amount) || amount < 0)
        {
            error = $"amount 값 '{amountToken}'는 0 이상의 숫자여야 합니다.";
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
