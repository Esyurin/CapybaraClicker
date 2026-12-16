# 골드·업그레이드 변경을 모아 3초마다 한 번에 저장한다 설계 (VS-001)

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드)
- **근거 문서:** `Docs/Tasks/PlayerDataSaveTasks.md` VS-001(T-001~T-005), `Docs/Specs/PlayerDataSaveSpec.md`(FR-001, FR-002, FR-003, FR-004, FR-008, FR-009, NFR-002, EC-001, EC-002, EC-008, AC-001, AC-002, AC-003, AC-007, AC-008, AC-010), `Docs/ADR/PlayerDataSave/001-SaveSchedulerInDomain.md`, `Docs/ADR/PlayerDataSave/002-SingleInFlightSave.md`
- **승인:** 2026-12-16
- **개요 문서:** [진행 데이터 저장 전략 설계 개요](PlayerDataSaveDesign.md)
- **이전 설계:** 없음
- **다음 설계:** VS-002, VS-003, VS-004 (VS-001 구현 뒤 작성)

## 1. 기능 개요 및 요구사항

재화나 업그레이드 레벨이 바뀌어도 바로 서버에 보내지 않고, 미저장 변경으로 기록한다. 미저장 변경이 처음 생긴 때부터 3초가 지나면 그 순간의 진행 데이터 전체를 한 번 저장한다.

- **시작 조건:** 로그인 때 진행 데이터 로드가 성공해 저장소가 생긴 뒤, 재화나 업그레이드 레벨이 바뀐다.
- **정상 동작:**
  - 첫 변경 뒤 3초 동안 생긴 변경은 대기 시간을 늘리지 않고 같은 저장에 함께 들어간다(FR-002).
  - 변경이 계속 이어져도 3초마다 저장한다(FR-004, EC-001).
  - 변경이 없으면 요청을 보내지 않는다(FR-003, EC-008).
  - 저장 요청은 한 번에 하나만 나간다. 요청이 나간 뒤 생긴 변경은 다음 주기에 저장된다(FR-008).
  - 업그레이드 구매도 3초 규칙을 따른다(EC-002).
- **종료 조건:** 저장 응답이 오면 저장 중 상태가 풀린다. 그사이 생긴 변경이 있으면 다음 주기를 기다린다.
- **제약:**
  - 3초는 실제 경과 시간이다. 타임스케일이나 피버의 영향을 받지 않는다.
  - 로드 전에는 저장하지 않는다(FR-009).
  - 시간 규칙은 `4.Domain`의 스케줄러가 갖는다(ADR-001).
- **제외 범위:**
  - 젬 즉시 저장(VS-002). 이 VS에서는 젬도 3초 규칙을 따른다.
  - 실패한 저장을 다시 보내기(VS-003). 이 VS에서는 실패하면 지금처럼 경고만 남고, 그 변경은 다음 변경이 생길 때 함께 저장된다.
  - 백그라운드·종료 저장(VS-004)

## 2. 기존 코드 분석 및 변경 범위

기존 구조는 [개요 문서](PlayerDataSaveDesign.md) 2장에 있다. 이 VS와 직접 관련된 사실은 다음과 같다.

**확인한 사실**

- `ServerPlayerDataRepository`의 현재 멤버:
  - `private const int LoadTimeoutSeconds`
  - `private PlayerData _data`
  - `public async UniTask LoadAsync()`
  - `private async UniTask SendAsync()`
  - `public Currency Load(CurrencyType)`, `public void Save(Currency)`
  - `public int LoadLevel(UpgradeType)`, `public void SaveLevel(UpgradeType, int)`
- `SendAsync`는 JSON을 만든 뒤 `ServerApi.PostAsync("/player", json)`을 기다리고, 실패하면 경고를 남긴다. `PostAsync`는 요청 실패를 예외로 내보내지 않고 응답으로 돌려준다.
- `PlayerDataManager`는 `_repository` 필드와 두 프로퍼티(`CurrencyRepository`, `UpgradeRepository`), `OnAwake`, `LoadAsync`만 갖는다.
- `SingletonBehaviour<T>`는 `Awake`와 `OnDestroy`를 private으로 쓴다. 파생 클래스가 `Update`를 따로 선언해도 충돌하지 않는다.

**생성·수정 파일**

| 파일 | 구분 | 내용 |
| --- | --- | --- |
| [`Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataSaveScheduler.cs`](../../../Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataSaveScheduler.cs) | 신규 | 저장 시점 규칙 |
| [`Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs`](../../../Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs) | 수정 | 지연 저장, 저장 시점 확인 |
| [`Assets/01_Script/Outgame/PlayerData/3.Manager/PlayerDataManager.cs`](../../../Assets/01_Script/Outgame/PlayerData/3.Manager/PlayerDataManager.cs) | 수정 | 매 프레임 저장 시점 확인 |
| [`Assets/01_Script/Tests/Editor/PlayerData/PlayerDataSaveSchedulerTests.cs`](../../../Assets/01_Script/Tests/Editor/PlayerData/PlayerDataSaveSchedulerTests.cs) | 신규 | EditMode 테스트 |

`CurrencyManager`, `UpgradeManager`, `ServerApi`, 씬, 프리팹은 바꾸지 않는다.

**기존 기능에 미치는 영향**
- 재화와 업그레이드 화면은 매니저 이벤트로 그리므로 바뀌지 않는다.
- 서버 반영만 최대 3초 늦어진다.

**Tasks와 다른 점:** T-001은 저장 완료 알림을 성공 여부와 시각을 받는 형태로 적었다. 이 VS에서는 결과를 구분하지 않으므로 매개변수 없이 선언한다. 성공 여부와 시각은 실패 처리를 더하는 VS-003에서 추가한다. 또 T-003은 저장 확인 메서드가 저장 시작을 알린 뒤 보낸다고 적었지만, 이 설계는 저장 시작 알림을 저장 보내기(`SendAsync`)의 첫 단계에 둔다. 스냅샷을 만드는 곳과 같은 곳에 두기 위해서다. 저장 확인 메서드는 시작 알림을 직접 부르지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant CM as CurrencyManager / UpgradeManager
    participant Repo as ServerPlayerDataRepository
    participant Sch as PlayerDataSaveScheduler
    participant PDM as PlayerDataManager
    participant API as ServerApi
    CM->>Repo: Save / SaveLevel
    Repo->>Sch: MarkChanged(지금)
    loop 매 프레임
        PDM->>Repo: TrySaveIfDue(지금)
        Repo->>Sch: ShouldStartSave(지금)
    end
    Note over Repo,Sch: 3초가 지났고 저장 중이 아니면
    Note over Repo: SendAsync 시작
    Repo->>Sch: OnSaveStarted
    Repo->>API: PostAsync(스냅샷 JSON)
    CM->>Repo: (저장 중 변경) Save
    Repo->>Sch: MarkChanged(지금)
    API-->>Repo: 응답
    Repo->>Sch: OnSaveCompleted
```

흐름은 세 구간이다.

1. **변경 기록:** 매니저가 저장소에 값을 넘긴다. 저장소는 메모리 사본을 바꾸고, 스케줄러에 지금 시각으로 변경을 알린다. 미저장 변경이 없을 때만 그 시각이 대기 시작점이 된다.
2. **저장 시점 확인:** 저장소가 생긴 뒤 `PlayerDataManager.Update`가 매 프레임 실제 시간을 넘겨 저장소에 확인을 맡긴다. 저장소는 스케줄러에게 지금 시작해도 되는지 묻는다.
3. **저장 실행과 완료:** 시작해도 되면 다음을 차례로 한다.
   - 스케줄러에 시작을 알린다. 미저장 표시가 지워지고 저장 중이 된다.
   - 그 순간의 데이터를 JSON으로 고정해 POST한다.
   - 응답을 받으면 결과를 확인하고, 스케줄러에 완료를 알린다.
   - 요청 중에 생긴 변경은 1구간에서 새 미저장으로 기록되어 다음 주기에 저장된다.

스케줄러의 상태는 둘이다. 미저장 변경이 처음 생긴 시각(없으면 null)과 저장 중 여부다. 시작할 때 미저장 표시를 지우므로, 요청 중에 생긴 변경과 이미 보낸 변경이 섞이지 않는다. 이것이 FR-008(저장 중 생긴 변경을 잃지 않음)의 근거다.

## 4. 단계별 구현 가이드

### 단계 1. 변경 기록 — 저장 스케줄러 만들기

[`PlayerDataSaveScheduler.cs`](../../../Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataSaveScheduler.cs)를 새로 만든다. MonoBehaviour가 아닌 일반 클래스이고, `UnityEngine`을 쓰지 않는다.

```csharp
// 진행 데이터의 미저장 변경을 기록하고, 정해 둔 시간 규칙에 따라 지금 서버 저장을 시작해야 하는지 판단하는 클래스
public class PlayerDataSaveScheduler
{
    // 미저장 변경이 처음 생긴 때부터 저장까지 기다리는 시간(초)
    public const double SaveIntervalSeconds = 3;

    // 미저장 변경이 처음 생긴 시각(초). 미저장 변경이 없으면 null이다
    private double? _firstChangedAt;

    // 저장 요청을 보내고 응답을 기다리는 중인지
    private bool _isSaving;

    public void MarkChanged(double now);
    public bool ShouldStartSave(double now);
    public void OnSaveStarted();
    public void OnSaveCompleted();
}
```

단계별로 컴파일을 확인하려면 나머지 메서드는 빈 본문(판단 메서드는 거짓 반환)으로 두고 단계 3과 5에서 채운다. 시각은 호출하는 쪽이 넘기는 초 단위 실수다. 이 클래스는 시각이 늘 앞으로만 간다고 전제한다.

**`MarkChanged(double now)`:** 재화나 레벨이 바뀔 때 불린다.

1. 이미 미저장 변경이 있으면 아무것도 하지 않고 끝낸다. 대기 시작점을 늦추지 않기 위해서다.
2. 받은 시각을 미저장 변경이 처음 생긴 시각으로 기록한다.

저장 중이어도 똑같이 기록한다. 그래서 요청 중에 생긴 변경이 다음 주기의 대기 시작점이 된다.

### 단계 2. 변경 기록 — 저장소가 바로 보내지 않고 기록만 하게 바꾸기

[`ServerPlayerDataRepository.cs`](../../../Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs)에 스케줄러 필드를 더한다. 클래스 위 주석도 "바뀌면 모아 두었다가 정해진 시점에 서버에 통째로 저장하는 저장소"로 고친다.

```csharp
// 신규 필드
private readonly PlayerDataSaveScheduler _saveScheduler = new PlayerDataSaveScheduler();

// 기존 메서드(처리 변경)
public void Save(Currency currency);
public void SaveLevel(UpgradeType type, int level);
```

저장소는 `PlayerDataManager.LoadAsync`가 로드 때마다 새로 만들므로, 스케줄러도 로드마다 새 상태로 시작한다.

**`Save(Currency currency)`**

1. 재화 종류를 키로 잔액을 덮어쓴다.
2. 지금 실제 시각(`Time.realtimeSinceStartupAsDouble`)으로 변경을 알린다(`PlayerDataSaveScheduler.MarkChanged`).

**`SaveLevel(UpgradeType type, int level)`**

1. 업그레이드 종류를 키로 레벨을 덮어쓴다.
2. 지금 실제 시각으로 변경을 알린다(`PlayerDataSaveScheduler.MarkChanged`).

두 메서드에서 지울 것:
- 디버그 로그("재화 저장", "레벨 저장")
- 바로 보내던 호출

`using UnityEngine`은 시각과 경고 로그에 그대로 쓴다.

### 단계 3. 저장 시점 확인 — 스케줄러의 판단

**`ShouldStartSave(double now)`** (`PlayerDataSaveScheduler`)

1. 저장 중이면 거짓을 돌려준다. 요청은 한 번에 하나만 보낸다.
2. 미저장 변경이 없으면 거짓을 돌려준다.
3. 미저장 변경이 처음 생긴 때부터 받은 시각까지 저장 대기 시간 이상 지났으면 참, 아니면 거짓을 돌려준다. 경계(정확히 3초)는 참이다.

### 단계 4. 저장 시점 확인 — 저장소의 확인 메서드와 매니저의 Update

저장소에 확인 메서드를 더한다.

```csharp
// ServerPlayerDataRepository 신규 메서드
public void TrySaveIfDue(double now);
```

**`TrySaveIfDue(double now)`**

1. 받은 시각으로 지금 저장을 시작할 때가 아니면 끝낸다(`PlayerDataSaveScheduler.ShouldStartSave`).
2. 저장을 보낸다. 응답은 기다리지 않는다(`SendAsync`, 단계 5).

[`PlayerDataManager.cs`](../../../Assets/01_Script/Outgame/PlayerData/3.Manager/PlayerDataManager.cs)에 Unity 생명주기 메서드를 더한다.

```csharp
// PlayerDataManager 신규 메서드
private void Update();
```

**`Update()`**

1. 아직 진행 데이터를 받지 못해 저장소가 없으면 끝낸다. 로드 전에는 저장하지 않는다(FR-009).
2. 지금 실제 시각(`Time.realtimeSinceStartupAsDouble`)을 넘겨 저장소에 저장 시점 확인을 맡긴다(`ServerPlayerDataRepository.TrySaveIfDue`).

`using UnityEngine`이 필요하다. `PlayerDataManager`는 `DontDestroyOnLoad`라 GameScene에서도 `Update`가 돈다. Unity 에디터 작업은 없다.

### 단계 5. 저장 실행과 완료 — 시작 알림, 스냅샷, 완료 알림

**`OnSaveStarted()`** (`PlayerDataSaveScheduler`)

1. 미저장 변경 기록을 지운다.
2. 저장 중으로 둔다.

**`OnSaveCompleted()`** (`PlayerDataSaveScheduler`)

1. 저장 중을 푼다. 요청 중에 기록된 미저장 변경은 건드리지 않는다.

저장소의 기존 `SendAsync`를 고친다. 선언은 그대로다.

```csharp
// ServerPlayerDataRepository 기존 메서드(처리 변경)
private async UniTask SendAsync();
```

**`SendAsync()`**

1. 저장 시작을 알린다(`PlayerDataSaveScheduler.OnSaveStarted`).
2. 지금의 진행 데이터 전체를 JSON 글자로 바꾼다. 이 글자가 이번 저장의 스냅샷이다. 이 뒤에 바뀐 값은 이번 요청에 들어가지 않는다.
3. 스냅샷을 서버의 진행 데이터 저장 주소로 보내고 응답을 기다린다.
4. 응답이 성공이 아니면 상태 코드를 담은 경고를 남긴다. 지금 문구("진행 데이터를 저장하지 못했습니다.")를 유지한다.
5. 저장 완료를 알린다(`PlayerDataSaveScheduler.OnSaveCompleted`).

1과 2는 같은 프레임에서 이어서 실행된다. 그래서 시작 알림과 스냅샷 사이에 변경이 끼어들지 않는다. 공용 POST는 요청 실패를 예외가 아닌 응답으로 돌려주므로, 5는 성공과 실패 모두에서 실행된다. 별도의 예외 처리는 두지 않는다.

### 단계 6. 테스트 작성

[`PlayerDataSaveSchedulerTests.cs`](../../../Assets/01_Script/Tests/Editor/PlayerData/PlayerDataSaveSchedulerTests.cs)를 새로 만든다. 형식은 기존 `PlayerDataLoadRetryPolicyTests`를 따른다.
- 클래스 위 한 줄 주석
- 한국어 테스트 이름
- 준비/실행/확인 주석

테스트 목록은 5장의 EditMode 시나리오(E-1~E-6)와 같다.

### 단계 7. 구현 후 확인

- 새 클래스 위에 한 줄, 메서드 안 단계마다 한 줄의 한국어 주석을 단다.
- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 통과시킨다.
- Unity Console에 컴파일 오류가 없는지 확인한다.
- EditMode 테스트를 모두 돌려 기존 테스트와 새 테스트가 모두 통과하는지 확인한다.

## 5. 검증 기준 및 테스트 시나리오

### EditMode 테스트 (`PlayerDataSaveSchedulerTests`)

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| E-1 | 새 스케줄러 | 0초, 10초에 저장할 때인지 묻는다 | 둘 다 거짓 |
| E-2 | 0초에 변경 | 2.9초, 3.0초에 묻는다 | 2.9초는 거짓, 3.0초는 참 |
| E-3 | 0초, 1초, 2초에 변경 | 3.0초에 묻는다 | 참(대기 시간이 늘지 않음) |
| E-4 | 0초에 변경, 3초에 저장 시작 | 10초에 묻는다 | 거짓(저장 중) |
| E-5 | 0초에 변경, 3초에 저장 시작, 4초에 변경, 5초에 저장 완료 | 6.9초, 7.0초에 묻는다 | 6.9초는 거짓, 7.0초는 참 |
| E-6 | 0초에 변경, 3초에 저장 시작, 4초에 저장 완료 | 100초에 묻는다 | 거짓(미저장 변경 없음) |

기존 EditMode 테스트를 포함해 모두 통과해야 완료다.

### Play 모드 확인

준비:
- `capybara-server`를 켜고(`uv run main.py`) 요청 로그를 본다. 서버는 데이터를 메모리에만 저장하므로 검증하는 동안 끄지 않는다.
- LoginScene에서 로그인해 GameScene으로 들어간다. 세로 1080×2400 Game 뷰에서 확인한다.
- 자동 공격은 끄는 조건이 없다. "변경 없는 상태"가 필요한 시나리오에서는 Play 중에 Hierarchy에서 `AutoClicker` 컴포넌트를 끈다. 씬은 저장하지 않는다.

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| P-1 | GameScene, 자동 공격만 돎 | 30초 지켜본다 | `POST /player`가 3~4초 간격, 11번 이하(AC-001, NFR-002). 간격이 흔들리는 이유: 저장을 시작하면 다음 대기가 그 뒤 첫 변경부터 시작하고, 자동 공격 간격도 프레임에 따라 밀린다. |
| P-2 | `AutoClicker`를 끔 | 마지막 저장 뒤 10초 지켜본다 | `POST /player` 0번(AC-002) |
| P-3 | `AutoClicker`를 끄고 저장이 끝난 상태 | 카피바라를 한 번 누른다 | 약 3초(±0.5초) 뒤 `POST /player` 1번, `GET /player`의 골드가 화면 값과 같다(AC-003) |
| P-4 | 로그인 직후. 별도로, 서버를 끈 채 로그인해 재시작 팝업이 뜰 때까지 | 로드가 끝나기 전까지(정상), 팝업이 뜰 때까지(실패) 요청 로그를 본다 | 두 경우 모두 `POST /player` 0번(AC-008). 실패 경우는 인증 단계에서 끝나므로, 인증 뒤 로드 실패를 재현하기 어렵다면 정상 경우와 저장소가 생기지 않는 코드 구조로 확인한다. |
| P-5 | 자동 공격이 도는 상태 | 업그레이드를 하나 산다 | 바로 요청이 나가지 않는다. 다음 주기 저장에 레벨과 줄어든 골드가 함께 들어간다(EC-002) |
| P-6 | `AutoClicker`를 끔 | 카피바라를 눌러 저장 요청이 찍힌 직후 다시 한 번 누르고, 3초 넘게 기다린 뒤 `GET /player`를 본다 | 저장이 한 번 더 일어나고, 서버의 골드가 화면 값과 같다(AC-007 골드 부분) |
| P-7 | 마지막 변경 뒤 3초 넘게 기다림(종료 저장은 VS-004라 이 VS에서는 마지막 3초 안의 변경이 저장되지 않음) | Play를 멈추고 다시 Play해 같은 계정으로 로그인한다 | 멈추기 전의 골드와 업그레이드 레벨이 그대로 보인다 |

- Console에 컴파일 오류가 없다(AC-010).
- 변경마다 찍히던 "재화 저장"·"레벨 저장" 로그가 없다.
