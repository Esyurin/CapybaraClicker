// 재화 종류별 잔액을 읽고 쓰는 저장소의 약속
public interface ICurrencyRepository
{
    double Load(CurrencyType type);

    void Save(CurrencyType type, double amount);
}
