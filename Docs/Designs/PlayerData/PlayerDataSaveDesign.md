# 진행 데이터 저장 전략 설계 개요

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드). 개요 문서라 구현 단계와 검증 시나리오는 각 VS 문서에 둔다.
- **근거 문서:** `Docs/Tasks/PlayerDataSaveTasks.md`, `Docs/Specs/PlayerDataSaveSpec.md`, `Docs/ADR/PlayerDataSave/001-SaveSchedulerInDomain.md`, `Docs/ADR/PlayerDataSave/002-SingleInFlightSave.md`
- **승인:** 2026-12-16

## VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 골드·업그레이드 변경을 모아 3초마다 한 번에 저장한다 | [PlayerDataSaveDesign_VS001.md](PlayerDataSaveDesign_VS001.md) | 구현됨 |
| VS-002 젬이 바뀌면 바로 저장한다 | [PlayerDataSaveDesign_VS002.md](PlayerDataSaveDesign_VS002.md) | 구현됨 |
| VS-003 저장이 실패하면 경고만 남기고 다음 주기에 다시 저장한다 | [PlayerDataSaveDesign_VS003.md](PlayerDataSaveDesign_VS003.md) | 구현됨 |
| VS-004 앱이 백그라운드로 가거나 꺼질 때 미저장 변경을 저장한다 | [PlayerDataSaveDesign_VS004.md](PlayerDataSaveDesign_VS004.md) | 구현됨 |

## 1. 기능 개요

진행 데이터(재화 잔액, 업그레이드 레벨)를 서버에 저장하는 시점을 바꾼다.

- 지금은 값이 바뀔 때마다 바로 저장한다.
- 바꾼 뒤에는 골드와 업그레이드 변경을 모아 두었다가 3초 안에 한 번에 저장한다.
- 젬 변경은 바로 저장한다.
- 실패한 저장은 다음 주기에 다시 보낸다.
- 앱이 백그라운드로 가거나 꺼질 때도 저장을 시도한다.
- 저장 요청은 한 번에 하나만 보내, 오래된 데이터가 최신 데이터를 덮어쓰지 않게 한다.

## 2. 기존 코드 분석 (2026-12-16 기준, 커밋 `83a38a2`)

- **`ServerPlayerDataRepository`(`Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs`)**
  - `ICurrencyRepository`와 `IUpgradeRepository`를 함께 구현하는 순수 C# 클래스다. 진행 데이터(`PlayerData`)를 메모리에 들고 있다.
  - `Save(Currency)`와 `SaveLevel(UpgradeType, int)`는 디버그 로그를 남긴다. 이어서 메모리 값을 덮어쓰고, 응답을 기다리지 않고(`SendAsync().Forget()`) 전체 JSON을 `POST /player`로 보낸다.
  - `SendAsync`는 실패하면 상태 코드를 담은 경고를 남긴다.
  - 요청이 동시에 여러 개 나갈 수 있다.
- **`PlayerDataManager`(`Assets/01_Script/Outgame/PlayerData/3.Manager/PlayerDataManager.cs`)**
  - `SingletonBehaviour<PlayerDataManager>`이고, `OnAwake`에서 `DontDestroyOnLoad`를 부른다. LoginScene에 있다.
  - `LoadAsync`가 성공해야만 새 저장소를 들고 있는다. 그 전에는 저장소가 null이다.
  - `Update`, `OnApplicationPause`, `OnApplicationQuit`이 없다.
- **`CurrencyManager`와 `UpgradeManager`:** GameScene의 `OnAwake`에서 `PlayerDataManager`의 저장소를 받는다. 값이 바뀌면 저장소의 `Save`나 `SaveLevel`을 부르고 이벤트를 발행한다. `CurrencyManager.Add`는 0을 무시한다. 출석 보상은 `CurrencyManager.Add`로 골드와 젬을 더한다.
- **`ServerApi.PostAsync(path, json, params long[] expectedStatusCodes)`**
  - `UnityWebRequestException`을 잡는다. 예상 상태 코드가 아니면 오류 로그를 남기고, 상태 코드와 본문을 `ServerResponse`로 돌려준다.
  - 서버에 닿지 못하면 상태 코드가 0이다.
- **`AutoClicker`:** 기본 1초 간격으로 공격한다. 그래서 골드가 1초마다 바뀐다.
- **테스트:** 별도 asmdef가 없다. `Assets/01_Script/Tests/Editor/PlayerData/`에 NUnit 테스트(`PlayerDataLoadRetryPolicyTests`)가 있다. 한국어 테스트 이름과 준비/실행/확인 주석을 쓴다.
- **서버(`capybara-server`):** `POST /player`는 받은 딕셔너리로 메모리 데이터를 통째로 바꾼다. 요청마다 uvicorn이 접근 로그를 찍는다.

## 3. 목표 구조와 상태 소유권

```mermaid
classDiagram
    class PlayerDataManager {
        -ServerPlayerDataRepository _repository
        -Update()
    }
    class ServerPlayerDataRepository {
        -PlayerData _data
        -PlayerDataSaveScheduler _saveScheduler
        +Save(Currency)
        +SaveLevel(UpgradeType, int)
        +TrySaveIfDue(double)
    }
    class PlayerDataSaveScheduler {
        +MarkChanged(double)
        +ShouldStartSave(double) bool
        +OnSaveStarted()
        +OnSaveCompleted()
    }
    class CurrencyManager
    class UpgradeManager
    PlayerDataManager --> ServerPlayerDataRepository : 매 프레임 저장 시점 확인
    ServerPlayerDataRepository --> PlayerDataSaveScheduler : 변경·저장 시작·완료 알림
    CurrencyManager --> ServerPlayerDataRepository : Save
    UpgradeManager --> ServerPlayerDataRepository : SaveLevel
    ServerPlayerDataRepository --> ServerApi : POST /player
```

| 상태 | 소유자 |
| --- | --- |
| 진행 데이터(재화 잔액, 업그레이드 레벨)의 메모리 사본 | `ServerPlayerDataRepository` |
| 미저장 변경이 처음 생긴 시각, 저장 중 여부 (VS-002에서 즉시 저장 요청 추가, VS-004에서 저장 중 여부를 요청 수로 바꿈) | `PlayerDataSaveScheduler` |
| 실제 시간을 재는 일(`Time.realtimeSinceStartupAsDouble`) | `PlayerDataManager`(주기 확인), `ServerPlayerDataRepository`(변경 시각) |

- 스케줄러는 Unity API를 쓰지 않는다. 시각은 늘 인자로 받는다(ADR-001).
- 저장소는 로드에 성공했을 때만 생기므로, 로드 전에는 저장 확인 자체가 일어나지 않는다(FR-009).
- 다이어그램의 멤버는 VS-001 기준이다. 이후 VS가 더하는 멤버는 각 VS 문서에 있다.
