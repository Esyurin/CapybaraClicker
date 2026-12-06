// 업그레이드 종류별 레벨을 읽고 쓰는 저장소의 약속
public interface IUpgradeRepository
{
    int LoadLevel(UpgradeType type);

    void SaveLevel(UpgradeType type, int level);
}
