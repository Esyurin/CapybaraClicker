using System.Collections.Generic;
using NUnit.Framework;

// 출석 보상 JSON 파서가 정해 둔 형식 규칙대로 읽고 거르는지 확인하는 테스트.
public class AttendanceRewardJsonParserTests
{
    // 지금 서버(GET /tables/attendance_reward)가 돌려주는 JSON
    private const string ServerJson = "{\"rewards\":["
        + "{\"day\":1,\"type\":\"Gold\",\"amount\":100},"
        + "{\"day\":2,\"type\":\"Gold\",\"amount\":100},"
        + "{\"day\":3,\"type\":\"Gem\",\"amount\":5},"
        + "{\"day\":4,\"type\":\"Gold\",\"amount\":100},"
        + "{\"day\":5,\"type\":\"Gold\",\"amount\":100},"
        + "{\"day\":6,\"type\":\"Gem\",\"amount\":5},"
        + "{\"day\":7,\"type\":\"Gem\",\"amount\":100}]}";

    [Test]
    public void 지금_서버_JSON이면_성공하고_1에서_7일차가_서버_값과_같다()
    {
        // 실행: 지금 서버 JSON을 읽는다.
        bool isParsed = AttendanceRewardJsonParser.TryParse(ServerJson, out IReadOnlyList<AttendanceReward> rewards, out string error);

        // 확인: 성공하고 7줄이 서버 값과 같아야 한다.
        Assert.That(isParsed, Is.True, error);
        Assert.That(ToCurrencies(rewards), Is.EqualTo(new[]
        {
            new Currency(CurrencyType.Gold, 100),
            new Currency(CurrencyType.Gold, 100),
            new Currency(CurrencyType.Gem, 5),
            new Currency(CurrencyType.Gold, 100),
            new Currency(CurrencyType.Gold, 100),
            new Currency(CurrencyType.Gem, 5),
            new Currency(CurrencyType.Gem, 100)
        }));
    }

    [Test]
    public void 일차_7_줄이_맨_앞이어도_day_값대로_자리가_정해진다()
    {
        // 준비: 7일차 줄을 맨 앞에 둔다.
        string json = "{\"rewards\":["
            + "{\"day\":7,\"type\":\"Gem\",\"amount\":150},"
            + "{\"day\":1,\"type\":\"Gold\",\"amount\":10},"
            + "{\"day\":2,\"type\":\"Gold\",\"amount\":20},"
            + "{\"day\":3,\"type\":\"Gem\",\"amount\":3},"
            + "{\"day\":4,\"type\":\"Gold\",\"amount\":40},"
            + "{\"day\":5,\"type\":\"Gold\",\"amount\":50},"
            + "{\"day\":6,\"type\":\"Gem\",\"amount\":6}]}";

        // 실행: 읽는다.
        bool isParsed = AttendanceRewardJsonParser.TryParse(json, out IReadOnlyList<AttendanceReward> rewards, out string error);

        // 확인: 1일차는 골드 10, 7일차는 젬 150이어야 한다.
        Assert.That(isParsed, Is.True, error);
        Assert.That(rewards[0].Reward, Is.EqualTo(new Currency(CurrencyType.Gold, 10)));
        Assert.That(rewards[6].Reward, Is.EqualTo(new Currency(CurrencyType.Gem, 150)));
    }

    [Test]
    public void 금액이_실수여도_성공한다()
    {
        // 준비: 1일차 금액을 실수로 쓴다.
        string json = BuildJson(1, "{\"day\":1,\"type\":\"Gold\",\"amount\":100.5}");

        // 실행: 읽는다.
        bool isParsed = AttendanceRewardJsonParser.TryParse(json, out IReadOnlyList<AttendanceReward> rewards, out string error);

        // 확인: 1일차가 골드 100.5여야 한다.
        Assert.That(isParsed, Is.True, error);
        Assert.That(rewards[0].Reward, Is.EqualTo(new Currency(CurrencyType.Gold, 100.5)));
    }

    [TestCase(6)]
    [TestCase(8)]
    public void 보상이_7줄이_아니면_실패하고_이유에_7줄이_있다(int rowCount)
    {
        // 준비: 줄 수만 다른 JSON을 만든다(8줄째는 day 1을 다시 쓴다).
        List<string> rows = new List<string>();
        for (int i = 1; i <= rowCount; i++)
            rows.Add($"{{\"day\":{(i - 1) % 7 + 1},\"type\":\"Gold\",\"amount\":100}}");

        string json = "{\"rewards\":[" + string.Join(",", rows) + "]}";

        // 실행과 확인: 실패하고 이유에 7줄이 있어야 한다.
        AssertFails(json, "7줄");
    }

    [TestCase("3", "day 3")]
    [TestCase("0", "day")]
    [TestCase("8", "day")]
    [TestCase("3.5", "day")]
    [TestCase("\"4\"", "day")]
    [TestCase("null", "day")]
    public void 일차가_겹치거나_1에서_7의_정수가_아니면_실패하고_이유에_day와_줄_번호가_있다(string fourthDay, string expected)
    {
        // 준비: 4번째 줄의 day만 바꾼다.
        string json = BuildJson(4, $"{{\"day\":{fourthDay},\"type\":\"Gold\",\"amount\":100}}");

        // 실행과 확인: 실패하고 이유에 day와 줄 번호가 있어야 한다.
        string error = AssertFails(json, expected);
        Assert.That(error, Does.Contain("4번째 보상"));
    }

    [TestCase("\"Diamond\"")]
    [TestCase("\"gold\"")]
    [TestCase("\"Count\"")]
    [TestCase("0")]
    [TestCase("null")]
    public void 종류가_Gold나_Gem이_아니면_실패하고_이유에_type이_있다(string type)
    {
        // 준비: 2번째 줄의 type만 바꾼다.
        string json = BuildJson(2, $"{{\"day\":2,\"type\":{type},\"amount\":100}}");

        // 실행과 확인: 실패하고 이유에 type이 있어야 한다.
        AssertFails(json, "type");
    }

    [TestCase("-1")]
    [TestCase("\"100\"")]
    [TestCase("null")]
    [TestCase("NaN")]
    [TestCase("Infinity")]
    public void 금액이_0_이상의_유한한_숫자가_아니면_실패하고_이유에_amount가_있다(string amount)
    {
        // 준비: 5번째 줄의 amount만 바꾼다.
        string json = BuildJson(5, $"{{\"day\":5,\"type\":\"Gold\",\"amount\":{amount}}}");

        // 실행과 확인: 실패하고 이유에 amount가 있어야 한다.
        AssertFails(json, "amount");
    }

    [Test]
    public void 금액_열이_없으면_실패하고_이유에_amount가_있다()
    {
        // 준비: 5번째 줄에서 amount를 뺀다.
        string json = BuildJson(5, "{\"day\":5,\"type\":\"Gold\"}");

        // 실행과 확인: 실패하고 이유에 amount가 있어야 한다.
        AssertFails(json, "amount");
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void 본문이_비어_있으면_실패한다(string json)
    {
        // 실행과 확인: 실패하고 이유에 비어 있다는 말이 있어야 한다.
        AssertFails(json, "비어");
    }

    [TestCase("{\"rewards\":[")]
    [TestCase("day,type,amount")]
    public void JSON이_깨졌으면_예외_없이_실패한다(string json)
    {
        // 실행과 확인: 예외 없이 실패해야 한다.
        AssertFails(json, "JSON 형식");
    }

    [TestCase("{}")]
    [TestCase("[]")]
    [TestCase("{\"rewards\":{}}")]
    public void rewards_배열이_없으면_실패하고_이유에_rewards가_있다(string json)
    {
        // 실행과 확인: 실패하고 이유에 rewards가 있어야 한다.
        AssertFails(json, "'rewards'");
    }

    [Test]
    public void 다른_키가_섞여_있어도_무시하고_성공한다()
    {
        // 준비: 최상위와 1일차 줄에 쓰지 않는 키를 넣는다.
        string json = ServerJson
            .Replace("{\"rewards\":", "{\"version\":2,\"rewards\":")
            .Replace("{\"day\":1,", "{\"note\":\"a\",\"day\":1,");

        // 실행과 확인: 지금 서버 JSON과 같은 값으로 성공해야 한다.
        AssertSameAsServer(json);
    }

    [Test]
    public void 키_순서가_달라도_이름으로_읽어_성공한다()
    {
        // 준비: 3일차 줄의 키를 amount, type, day 순서로 둔다.
        string json = ServerJson.Replace("{\"day\":3,\"type\":\"Gem\",\"amount\":5}", "{\"amount\":5,\"type\":\"Gem\",\"day\":3}");

        // 실행과 확인: 지금 서버 JSON과 같은 값으로 성공해야 한다.
        AssertSameAsServer(json);
    }

    private static string BuildJson(int replacedDay, string replacedRow)
    {
        // 1~7일차 골드 100 JSON에서 한 줄만 바꾼다
        List<string> rows = new List<string>();
        for (int day = 1; day <= 7; day++)
            rows.Add(day == replacedDay ? replacedRow : $"{{\"day\":{day},\"type\":\"Gold\",\"amount\":100}}");

        return "{\"rewards\":[" + string.Join(",", rows) + "]}";
    }

    private static void AssertSameAsServer(string json)
    {
        // 읽어서 성공하고, 값이 지금 서버 JSON을 읽은 값과 같은지 확인한다
        AttendanceRewardJsonParser.TryParse(ServerJson, out IReadOnlyList<AttendanceReward> expected, out _);
        bool isParsed = AttendanceRewardJsonParser.TryParse(json, out IReadOnlyList<AttendanceReward> rewards, out string error);
        Assert.That(isParsed, Is.True, error);
        Assert.That(ToCurrencies(rewards), Is.EqualTo(ToCurrencies(expected)));
    }

    private static string AssertFails(string json, string expectedInError)
    {
        // 읽어서 실패와 결과 없음, 이유 문구를 확인한다
        bool isParsed = AttendanceRewardJsonParser.TryParse(json, out IReadOnlyList<AttendanceReward> rewards, out string error);
        Assert.That(isParsed, Is.False);
        Assert.That(rewards, Is.Null);
        Assert.That(error, Does.Contain(expectedInError));
        return error;
    }

    private static List<Currency> ToCurrencies(IReadOnlyList<AttendanceReward> rewards)
    {
        // 보상 줄을 재화 목록으로 바꾼다
        List<Currency> currencies = new List<Currency>();
        foreach (AttendanceReward reward in rewards)
            currencies.Add(reward.Reward);

        return currencies;
    }
}
