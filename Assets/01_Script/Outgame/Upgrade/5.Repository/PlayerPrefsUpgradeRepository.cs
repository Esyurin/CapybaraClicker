using System;
using UnityEngine;

// 업그레이드 레벨을 계정과 종류마다 다른 키로 PlayerPrefs에 정수로 저장하는 저장소
public class PlayerPrefsUpgradeRepository : IUpgradeRepository
{
    private const string KeyPrefix = "Upgrade_";

    private readonly string _email;

    public PlayerPrefsUpgradeRepository(string email)
    {
        // 이메일이 없으면 계정마다 키를 나눌 수 없다
        if (string.IsNullOrEmpty(email))
            throw new ArgumentException("저장 키에 붙일 이메일이 비어 있습니다.", nameof(email));

        // 모든 키 앞에 붙일 이메일을 들고 있는다
        _email = email;
    }

    public int LoadLevel(UpgradeType type)
    {
        // 저장된 레벨을 읽고, 없으면 0을 돌려준다
        int level = PlayerPrefs.GetInt(GetKey(type), 0);

        // 음수는 레벨이 될 수 없으므로 0을 돌려준다
        if (level < 0)
            return 0;

        return level;
    }

    public void SaveLevel(UpgradeType type, int level)
    {
        // 레벨을 저장한다
        PlayerPrefs.SetInt(GetKey(type), level);

        // 디스크에 바로 기록한다
        PlayerPrefs.Save();
    }

    private string GetKey(UpgradeType type)
    {
        // 이메일을 앞에 붙여 계정과 업그레이드 종류마다 다른 키를 만든다. 예: {이메일}_Upgrade_ClickFlat
        return $"{_email}_{KeyPrefix}{type}";
    }
}
