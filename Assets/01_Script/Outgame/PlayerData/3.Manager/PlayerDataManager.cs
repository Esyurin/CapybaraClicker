using Cysharp.Threading.Tasks;
using UnityEngine;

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

    private void Update()
    {
        // 아직 진행 데이터를 받지 못해 저장소가 없으면 저장하지 않는다
        if (_repository == null)
            return;

        // 지금 실제 시각을 넘겨 저장할 때인지 확인하게 한다
        _repository.TrySaveIfDue(Time.realtimeSinceStartupAsDouble);
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        // 정지가 풀리는 알림이면 저장하지 않는다
        if (!pauseStatus)
            return;

        // 아직 진행 데이터를 받지 못해 저장소가 없으면 저장하지 않는다
        if (_repository == null)
            return;

        // 백그라운드로 가기 전에 미저장 변경을 바로 보낸다
        _repository.SaveNowIfDirty();
    }

    private void OnApplicationQuit()
    {
        // 아직 진행 데이터를 받지 못해 저장소가 없으면 저장하지 않는다
        if (_repository == null)
            return;

        // 꺼지기 전에 미저장 변경을 바로 보낸다
        _repository.SaveNowIfDirty();
    }

    public async UniTask LoadAsync()
    {
        // 로그인한 계정의 토큰으로 저장소를 만든다. 데이터를 모두 읽은 뒤에야 저장소를 바꾼다
        string token = AccountManager.Instance.AccessToken;
        var repository = new ServerPlayerDataRepository(token);
        await repository.LoadAsync();
        _repository = repository;
    }
}
