using System.Collections.Generic;
using NUnit.Framework;

// 출석 보상 CSV 파서가 정해 둔 형식 규칙대로 읽고 거르는지 확인하는 테스트.
public class AttendanceRewardCsvParserTests
{
    // 지금 서버 파일과 같은 CSV(BOM, CRLF, 끝 줄바꿈 없음)
    private const string ServerCsv = "﻿day,type,amount\r\n1,Gold,100\r\n2,Gold,100\r\n3,Gem,5\r\n4,Gold,100\r\n5,Gold,100\r\n6,Gem,5\r\n7,Gem,100";

    [Test]
    public void 지금_서버_CSV면_성공하고_1에서_7일차가_서버_값과_같다()
    {
        // 실행: 지금 서버 CSV를 읽는다.
        bool isParsed = AttendanceRewardCsvParser.TryParse(ServerCsv, out IReadOnlyList<AttendanceReward> rewards, out string error);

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
        string csv = "day,type,amount\r\n7,Gem,100\r\n1,Gold,10\r\n2,Gold,20\r\n3,Gem,3\r\n4,Gold,40\r\n5,Gold,50\r\n6,Gem,6";

        // 실행: 읽는다.
        bool isParsed = AttendanceRewardCsvParser.TryParse(csv, out IReadOnlyList<AttendanceReward> rewards, out string error);

        // 확인: 1일차는 골드 10, 7일차는 젬 100이어야 한다.
        Assert.That(isParsed, Is.True, error);
        Assert.That(rewards[0].Reward, Is.EqualTo(new Currency(CurrencyType.Gold, 10)));
        Assert.That(rewards[6].Reward, Is.EqualTo(new Currency(CurrencyType.Gem, 100)));
    }

    [TestCase(6)]
    [TestCase(8)]
    public void 데이터_줄이_7줄이_아니면_실패하고_이유에_7줄이_있다(int rowCount)
    {
        // 준비: 줄 수만 다른 CSV를 만든다(8줄째는 day 1을 다시 쓴다).
        string csv = "day,type,amount";
        for (int i = 1; i <= rowCount; i++)
            csv += $"\r\n{(i - 1) % 7 + 1},Gold,100";

        // 실행과 확인: 실패하고 이유에 7줄이 있어야 한다.
        AssertFails(csv, "7줄");
    }

    [TestCase("3", "day 3")]
    [TestCase("0", "day")]
    [TestCase("8", "day")]
    [TestCase("a", "day")]
    public void 일차가_겹치거나_1에서_7_밖이면_실패하고_이유에_day와_줄_번호가_있다(string fourthDay, string expected)
    {
        // 준비: 4번째 줄의 day만 바꾼다.
        string csv = BuildCsv(4, fourthDay + ",Gold,100");

        // 실행과 확인: 실패하고 이유에 day와 줄 번호가 있어야 한다.
        string error = AssertFails(csv, expected);
        Assert.That(error, Does.Contain("4번째 데이터 줄"));
    }

    [TestCase("Diamond")]
    [TestCase("gold")]
    [TestCase("Count")]
    [TestCase("0")]
    public void 종류가_Gold나_Gem이_아니면_실패하고_이유에_type이_있다(string type)
    {
        // 준비: 2번째 줄의 type만 바꾼다.
        string csv = BuildCsv(2, $"2,{type},100");

        // 실행과 확인: 실패하고 이유에 type이 있어야 한다.
        AssertFails(csv, "type");
    }

    [TestCase("-1")]
    [TestCase("abc")]
    [TestCase("")]
    [TestCase("NaN")]
    [TestCase("Infinity")]
    public void 금액이_0_이상의_유한한_수가_아니면_실패하고_이유에_amount가_있다(string amount)
    {
        // 준비: 5번째 줄의 amount만 바꾼다.
        string csv = BuildCsv(5, $"5,Gold,{amount}");

        // 실행과 확인: 실패하고 이유에 amount가 있어야 한다.
        AssertFails(csv, "amount");
    }

    [TestCase("")]
    [TestCase("day,type,amount")]
    public void 빈_문자열이나_머리글만_있으면_실패한다(string csv)
    {
        // 실행과 확인: 실패해야 한다.
        AssertFails(csv, string.Empty);
    }

    [Test]
    public void 따옴표가_깨진_줄이_있으면_예외_없이_실패한다()
    {
        // 준비: 1번째 줄의 type을 따옴표가 깨진 값으로 바꾼다.
        string csv = BuildCsv(1, "1,\"Go\"ld,100");

        // 실행과 확인: 예외 없이 실패해야 한다.
        AssertFails(csv, "CSV 형식");
    }

    [Test]
    public void BOM이_없고_LF에_끝_줄바꿈이_있어도_성공하고_값이_같다()
    {
        // 준비: BOM을 빼고 줄바꿈을 LF로 바꾼 뒤 끝에 줄바꿈을 하나 더 둔다.
        string csv = ServerCsv.TrimStart('\uFEFF').Replace("\r\n", "\n") + "\n";

        // 실행과 확인: 지금 서버 CSV와 같은 값으로 성공해야 한다.
        AssertSameAsServer(csv);
    }

    [Test]
    public void 데이터_사이와_끝에_빈_줄이_있어도_성공하고_값이_같다()
    {
        // 준비: 3일차 줄 앞과 마지막 줄 뒤에 빈 줄을 넣는다.
        string csv = ServerCsv.Replace("\r\n3,", "\r\n\r\n3,") + "\r\n\r\n";

        // 실행과 확인: 지금 서버 CSV와 같은 값으로 성공해야 한다.
        AssertSameAsServer(csv);
    }

    [Test]
    public void 다른_열이_섞여_있어도_무시하고_성공한다()
    {
        // 준비: day와 type 사이에 note 열을 넣는다.
        string csv = "day,note,type,amount\r\n1,a,Gold,100\r\n2,b,Gold,100\r\n3,c,Gem,5\r\n4,d,Gold,100\r\n5,e,Gold,100\r\n6,f,Gem,5\r\n7,g,Gem,100";

        // 실행과 확인: 지금 서버 CSV와 같은 값으로 성공해야 한다.
        AssertSameAsServer(csv);
    }

    [Test]
    public void 열_순서가_달라도_머리글_이름으로_읽어_성공한다()
    {
        // 준비: 열을 amount,type,day 순서로 둔다.
        string csv = "amount,type,day\r\n100,Gold,1\r\n100,Gold,2\r\n5,Gem,3\r\n100,Gold,4\r\n100,Gold,5\r\n5,Gem,6\r\n100,Gem,7";

        // 실행과 확인: 지금 서버 CSV와 같은 값으로 성공해야 한다.
        AssertSameAsServer(csv);
    }

    [Test]
    public void 값과_머리글의_앞뒤_공백은_지우고_읽는다()
    {
        // 준비: 머리글 type과 3일차 값 앞뒤에 공백을 넣는다.
        string csv = ServerCsv.Replace("day,type,amount", "day, type ,amount").Replace("3,Gem,5", " 3 , Gem , 5 ");

        // 실행과 확인: 지금 서버 CSV와 같은 값으로 성공해야 한다.
        AssertSameAsServer(csv);
    }

    [TestCase("day,type", "amount")]
    [TestCase("type,amount", "day")]
    public void 필수_열이_없으면_실패하고_이유에_빠진_열_이름이_있다(string header, string missing)
    {
        // 준비: 빠진 열 없이 남은 열만으로 7줄을 만든다.
        string csv = header;
        for (int day = 1; day <= 7; day++)
            csv += "\r\n" + (missing == "amount" ? $"{day},Gold" : "Gold,100");

        // 실행과 확인: 실패하고 이유에 빠진 열 이름이 있어야 한다.
        AssertFails(csv, $"'{missing}'");
    }

    [Test]
    public void 머리글은_대소문자를_구분한다()
    {
        // 준비: 머리글 day를 Day로 쓴다.
        string csv = ServerCsv.Replace("day,type,amount", "Day,type,amount");

        // 실행과 확인: 실패하고 이유에 day가 있어야 한다.
        AssertFails(csv, "'day'");
    }

    private static string BuildCsv(int replacedDay, string replacedRow)
    {
        // 1~7일차 골드 100 CSV에서 한 줄만 바꾼다
        string csv = "day,type,amount";
        for (int day = 1; day <= 7; day++)
            csv += "\r\n" + (day == replacedDay ? replacedRow : $"{day},Gold,100");

        return csv;
    }

    private static void AssertSameAsServer(string csv)
    {
        // 읽어서 성공하고, 값이 지금 서버 CSV를 읽은 값과 같은지 확인한다
        AttendanceRewardCsvParser.TryParse(ServerCsv, out IReadOnlyList<AttendanceReward> expected, out _);
        bool isParsed = AttendanceRewardCsvParser.TryParse(csv, out IReadOnlyList<AttendanceReward> rewards, out string error);
        Assert.That(isParsed, Is.True, error);
        Assert.That(ToCurrencies(rewards), Is.EqualTo(ToCurrencies(expected)));
    }

    private static string AssertFails(string csv, string expectedInError)
    {
        // 읽어서 실패와 결과 없음, 이유 문구를 확인한다
        bool isParsed = AttendanceRewardCsvParser.TryParse(csv, out IReadOnlyList<AttendanceReward> rewards, out string error);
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
