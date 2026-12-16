using Cysharp.Threading.Tasks;

// 로그인할 때 서버에서 받은 진행 데이터 저장소를 씬이 바뀌어도 들고 있다가 재화·업그레이드 매니저에 넘기는 싱글톤
public class PlayerDataManager : SingletonBehaviour<PlayerDataManager>
{
    private ServerPlayerDataRepository _repository;

    // 두 프로퍼티는 타입만 다르고 같은 저장소를 돌려준다
    public ICurrencyRepository CurrencyRepository => _repository;
    public IUpgradeRepository UpgradeRepository => _repository;

    protected override void OnAwake()
    {
        // 씬이 바뀌어도 저장소를 들고 있도록 파괴되지 않게 한다
        DontDestroyOnLoad(gameObject);
    }

    public async UniTask LoadAsync()
    {
        // 데이터를 모두 읽은 뒤에야 저장소를 바꾼다. 실패하면 예외가 나가고 이전 저장소가 남는다
        ServerPlayerDataRepository repository = new ServerPlayerDataRepository();
        await repository.LoadAsync();
        _repository = repository;
    }
}
