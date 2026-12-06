// 재화 종류별 잔액을 읽고 쓰는 저장소의 약속
public interface ICurrencyRepository
{
    Currency Load(CurrencyType type);

    void Save(Currency currency);
}
