using UnityEngine;

// 업그레이드 레벨을 종류마다 다른 키로 PlayerPrefs에 정수로 저장하는 저장소
public class PlayerPrefsUpgradeRepository : IUpgradeRepository
{
    private const string KeyPrefix = "Upgrade_";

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

    private static string GetKey(UpgradeType type)
    {
        // 업그레이드 종류마다 다른 키를 만든다
        return KeyPrefix + type;
    }
}
