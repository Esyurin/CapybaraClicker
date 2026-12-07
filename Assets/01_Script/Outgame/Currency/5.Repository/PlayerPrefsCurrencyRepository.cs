using System;
using System.Globalization;
using UnityEngine;

// 재화 잔액을 계정과 종류마다 다른 키로 PlayerPrefs에 문자열로 저장하는 저장소
public class PlayerPrefsCurrencyRepository : ICurrencyRepository
{
    private const string KeyPrefix = "Currency_";

    private readonly string _email;

    public PlayerPrefsCurrencyRepository(string email)
    {
        // 이메일이 없으면 계정마다 키를 나눌 수 없다
        if (string.IsNullOrEmpty(email))
            throw new ArgumentException("저장 키에 붙일 이메일이 비어 있습니다.", nameof(email));

        // 모든 키 앞에 붙일 이메일을 들고 있는다
        _email = email;
    }

    public Currency Load(CurrencyType type)
    {
        // 저장된 문자열을 읽는다
        string saved = PlayerPrefs.GetString(GetKey(type), string.Empty);

        // 숫자로 읽히지 않으면 그 종류의 0을 돌려준다
        if (!double.TryParse(saved, NumberStyles.Float, CultureInfo.InvariantCulture, out double amount))
            return new Currency(type, 0);

        // 음수·NaN·무한대처럼 재화로 만들 수 없는 값이면 그 종류의 0을 돌려준다
        try
        {
            return new Currency(type, amount);
        }
        catch (ArgumentOutOfRangeException)
        {
            return new Currency(type, 0);
        }
    }

    public void Save(Currency currency)
    {
        // 금액을 손실 없이 문자열로 바꿔 저장한다
        PlayerPrefs.SetString(GetKey(currency.Type), currency.Amount.ToString("R", CultureInfo.InvariantCulture));

        // 디스크에 바로 기록한다
        PlayerPrefs.Save();
    }

    private string GetKey(CurrencyType type)
    {
        // 이메일을 앞에 붙여 계정과 재화 종류마다 다른 키를 만든다. 예: {이메일}_Currency_Gold
        return $"{_email}_{KeyPrefix}{type}";
    }
}
