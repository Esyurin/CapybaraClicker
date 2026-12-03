using System;
using System.Globalization;

// 큰 숫자를 1.50K, 2.30M처럼 단위를 붙여 줄여 적는 확장 메서드 모음
public static class NumberExtension
{
    private const double UnitSize = 1000;

    private static readonly string[] Suffixes =
    {
        "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc"
    };

    public static string ToFormattedString(this double value)
    {
        // 1,000 미만은 소수 없이 그대로 적는다
        if (value < UnitSize)
            return Math.Floor(value).ToString("0", CultureInfo.InvariantCulture);

        // 1,000으로 나눠 가며 붙일 단위를 정한다
        int tier = 0;
        double scaled = value;
        while (scaled >= UnitSize && tier < Suffixes.Length - 1)
        {
            scaled /= UnitSize;
            tier++;
        }

        // 크기에 맞는 소수 자리로 반올림한다
        int decimals = GetDecimals(scaled);
        double rounded = Math.Round(scaled, decimals, MidpointRounding.AwayFromZero);

        // 반올림으로 자릿수가 늘었으면(9.996 → 10.00) 소수 자리를 다시 맞춘다
        int roundedDecimals = GetDecimals(rounded);
        if (roundedDecimals != decimals)
        {
            decimals = roundedDecimals;
            rounded = Math.Round(rounded, decimals, MidpointRounding.AwayFromZero);
        }

        // 반올림해서 1000이 되면 다음 단위로 올린다
        if (rounded >= UnitSize && tier < Suffixes.Length - 1)
        {
            rounded /= UnitSize;
            tier++;
            decimals = GetDecimals(rounded);
        }

        // 기기 언어와 관계없이 마침표로 적고 단위를 붙인다
        return rounded.ToString("F" + decimals, CultureInfo.InvariantCulture) + Suffixes[tier];
    }

    private static int GetDecimals(double scaled)
    {
        // 100 이상은 0자리, 10 이상은 1자리, 그 아래는 2자리
        if (scaled >= 100)
            return 0;

        if (scaled >= 10)
            return 1;

        return 2;
    }
}
