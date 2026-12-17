using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

// 진행 데이터를 메모리에 담아 두고 재화와 업그레이드 저장소 역할을 함께 하며, 바뀌면 모아 두었다가(젬 변경은 바로) 정해진 시점에 서버에 통째로 저장하는 저장소
public class ServerPlayerDataRepository : ICurrencyRepository, IUpgradeRepository
{
    // 진행 데이터 로드 한 번이 응답을 기다리는 최대 시간(초)
    private const int LoadTimeoutSeconds = 5;

    private readonly PlayerDataSaveScheduler _saveScheduler = new PlayerDataSaveScheduler();

    private PlayerData _data = new PlayerData();

    // 로그인할 때 서버가 발급한 토큰. 진행 데이터를 읽고 쓸 때마다 함께 보낸다
    private readonly string _accessToken;

    public ServerPlayerDataRepository(string accessToken)
    {
        // 토큰을 들고 있는다
        _accessToken = accessToken;
    }

    public async UniTask LoadAsync()
    {
        // 서버에 저장한 진행 데이터를 읽는다. 응답은 5초까지만 기다리고, 실패 로그는 로드 유스케이스가 남기므로 공용 GET은 오류를 남기지 않는다
        ServerResponse response =
            await ServerApi.GetAsync("/player", timeoutSeconds: LoadTimeoutSeconds, logError: false, _accessToken);

        // 불러오기에 실패하면 게임을 시작하지 않는다. 빈 데이터로 시작하면 서버의 진행 데이터를 덮어쓴다. 시간 초과면 상태 코드가 0이다
        if (!response.IsSuccess)
            throw new InvalidOperationException($"진행 데이터를 불러오지 못했습니다. ({response.StatusCode})");

        // 받은 JSON을 진행 데이터로 바꾼다. 깨진 JSON이면 다른 실패와 같은 예외로 알린다
        PlayerData data;
        try
        {
            data = JsonConvert.DeserializeObject<PlayerData>(response.Body);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"진행 데이터를 읽지 못했습니다. ({exception.Message})", exception);
        }

        // 본문이 "null"이거나 비어 있으면 빈 데이터로 시작하지 않는다
        if (data == null)
            throw new InvalidOperationException("진행 데이터가 비어 있습니다.");

        // 제대로 읽은 진행 데이터만 담는다
        _data = data;
    }

    public void TrySaveIfDue(double now)
    {
        // 지금 저장을 시작할 때가 아니면 끝낸다
        if (!_saveScheduler.ShouldStartSave(now))
            return;

        // 응답을 기다리지 않고 저장을 보낸다
        SendAsync().Forget();
    }

    public void SaveNowIfDirty()
    {
        // 아직 서버에 보내지 않은 변경이 없으면 끝낸다
        if (!_saveScheduler.HasPendingChanges)
            return;

        // 저장 중이어도 기다리지 않고 바로 저장을 보낸다. 응답은 기다리지 않는다
        SendAsync().Forget();
    }

    private async UniTask SendAsync()
    {
        // 저장 시작을 알린다. 이 뒤에 생긴 변경은 다음 저장에 들어간다
        _saveScheduler.OnSaveStarted();

        // 지금의 진행 데이터 전체를 JSON으로 고정한다. 이 글자가 이번 저장의 스냅샷이다
        string json = JsonConvert.SerializeObject(_data);

        // 스냅샷을 서버에 보내고 응답을 기다린다
        ServerResponse response = await ServerApi.PostAsync("/player", json, logError: false, _accessToken);

        // 저장에 실패하면 경고만 남기고 게임은 계속한다
        if (!response.IsSuccess)
            Debug.LogWarning($"진행 데이터를 저장하지 못했습니다. 다음 주기에 다시 저장합니다. ({response.StatusCode})");

        // 저장 결과와 지금 시각을 알린다. 실패면 다음 주기에 다시 저장한다
        _saveScheduler.OnSaveCompleted(response.IsSuccess, Time.realtimeSinceStartupAsDouble);
    }

    public Currency Load(CurrencyType type)
    {
        // 저장한 적이 없는 재화는 0부터 시작한다
        return new Currency(type, _data.currencies.GetValueOrDefault(type));
    }

    public void Save(Currency currency)
    {
        // 종류를 키로 잔액을 덮어쓴다
        _data.currencies[currency.Type] = currency.Amount;

        // 미저장 변경으로 기록한다. 젬이면 바로, 아니면 정해진 시점에 저장한다
        _saveScheduler.MarkCurrencyChanged(currency.Type, Time.realtimeSinceStartupAsDouble);
    }

    public int LoadLevel(UpgradeType type)
    {
        // 처음 구매하는 종류는 0레벨부터 시작한다
        return _data.upgrades.GetValueOrDefault(type);
    }

    public void SaveLevel(UpgradeType type, int level)
    {
        // 종류를 키로 레벨을 덮어쓴다
        _data.upgrades[type] = level;

        // 미저장 변경으로 기록한다. 서버에는 정해진 시점에 저장한다
        _saveScheduler.MarkChanged(Time.realtimeSinceStartupAsDouble);
    }
}
