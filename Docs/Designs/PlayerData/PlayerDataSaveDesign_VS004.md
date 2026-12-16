# 앱이 백그라운드로 가거나 꺼질 때 미저장 변경을 저장한다 설계 (VS-004)

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드)
- **근거 문서:** `Docs/Tasks/PlayerDataSaveTasks.md` VS-004(T-015~T-018), `Docs/Specs/PlayerDataSaveSpec.md`(FR-006, EC-007, EC-009, AC-006, AC-010), `Docs/ADR/PlayerDataSave/002-SingleInFlightSave.md`
- **승인:** 2026-12-16 (사용자가 VS-004까지 자동 진행을 지시)
- **개요 문서:** [진행 데이터 저장 전략 설계 개요](PlayerDataSaveDesign.md)
- **이전 설계:** [VS-003 저장이 실패하면 경고만 남기고 다음 주기에 다시 저장한다](PlayerDataSaveDesign_VS003.md). 이 문서는 VS-003 구현의 실제 코드를 기준으로 한다.
- **다음 설계:** 없음 (마지막 VS)

## 1. 기능 개요 및 요구사항

앱이 백그라운드로 가거나 꺼질 때 미저장 변경이 있으면, 3초를 기다리지 않고 그 자리에서 저장 요청을 보낸다. 응답은 기다리지 않고, 응답이 오는지도 보장하지 않는다(FR-006).

- **시작 조건:** 저장소가 생긴 뒤(로드 성공 뒤) 다음 중 하나가 일어난다.
  - 앱이 일시 정지된다(백그라운드 전환).
  - 앱이 종료된다(Editor에서는 Play 중지).
- **정상 동작:**
  - 미저장 변경이 없으면 아무것도 보내지 않는다.
  - 있으면 저장 중이어도 기다리지 않고 바로 보낸다(ADR-002). 이때만 요청이 두 개 겹칠 수 있다.
  - 응답을 기다리는 요청이 하나라도 있으면 평소의 저장 확인은 새 요청을 시작하지 않는다. 겹친 요청이 생겨도, 앱이 돌아온 뒤 평소 주기가 그 위에 요청을 더 얹지 않게 하기 위해서다. 요청이 1개를 넘을 수 있는 건 백그라운드 전환·종료 때뿐이다.
  - 겹친 요청 중 오래된 요청이 늦게 도착해 새 값을 덮어쓸 수 있다. ADR-002가 감수한 단점이다.
  - 보낸 저장이 실패하면 VS-003대로 미저장으로 돌아간다. 앱이 돌아오면 다음 주기에 다시 저장된다.
- **종료 조건:** 요청을 보낸 뒤 바로 끝난다. Play 중지나 앱 종료로 요청이 끊겨도 오류 로그 없이 끝난다(EC-009). 끊긴 요청은 VS-003의 저장 실패 경고 1건으로 끝날 수 있고, 이 경고는 허용한다.
- **제외 범위:**
  - 응답이 올 때까지 종료를 늦추기
  - 포커스를 잃을 때(`OnApplicationFocus`)의 저장. Spec은 백그라운드 전환과 종료만 요구한다.

## 2. 기존 코드 분석 및 변경 범위

**확인한 사실 (VS-003 구현 뒤)**

- `PlayerDataSaveScheduler`
  - 필드: `_firstChangedAt`(double?), `_isSaving`(bool), `_isImmediateSaveRequested`(bool)
  - 메서드: `MarkChanged`, `MarkCurrencyChanged`, `ShouldStartSave`, `OnSaveStarted`, `OnSaveCompleted(bool isSuccess, double now)`
  - `OnSaveStarted`는 저장 중을 참으로 둔다. `OnSaveCompleted`는 거짓으로 둔다.
  - 그래서 요청이 두 개 겹치면 먼저 끝난 응답이 저장 중을 풀어 버린다. 그 순간 다른 요청이 아직 진행 중이어도 평소 확인이 새 요청을 시작할 수 있다.
- `ServerPlayerDataRepository`
  - `TrySaveIfDue(double now)`: 저장할 때일 때만 `SendAsync().Forget()`을 부른다.
  - `SendAsync()`: 다음 순서로 진행한다.
    - 시작을 알리고 스냅샷을 만든다.
    - 오류 로그를 끈 POST를 보내고, 실패하면 경고를 남긴다.
    - 결과와 시각을 알린다.
- `PlayerDataManager`: `OnAwake`, `Update`(저장소가 없으면 끝, 있으면 `TrySaveIfDue`), `LoadAsync`가 있다. `OnApplicationPause`와 `OnApplicationQuit`은 없다. `DontDestroyOnLoad` 싱글톤이라 GameScene에서도 살아 있다.
- `ServerApi.PostAsync(path, json, logError: false)`는 요청이 끊기거나 실패해도 `UnityWebRequestException`을 잡아 응답으로 돌려준다. 오류 로그는 남기지 않는다.

**생성·수정 파일**

| 파일 | 구분 | 내용 |
| --- | --- | --- |
| [`Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataSaveScheduler.cs`](../../../Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataSaveScheduler.cs) | 수정 | 미저장 여부 프로퍼티, 저장 중을 요청 수로 셈 |
| [`Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs`](../../../Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs) | 수정 | 미저장이 있으면 바로 저장 |
| [`Assets/01_Script/Outgame/PlayerData/3.Manager/PlayerDataManager.cs`](../../../Assets/01_Script/Outgame/PlayerData/3.Manager/PlayerDataManager.cs) | 수정 | 백그라운드 전환·종료 때 저장 |
| [`Assets/01_Script/Tests/Editor/PlayerData/PlayerDataSaveSchedulerTests.cs`](../../../Assets/01_Script/Tests/Editor/PlayerData/PlayerDataSaveSchedulerTests.cs) | 수정 | 테스트 추가 |

씬, 프리팹, `ServerApi`는 바꾸지 않는다.

**Tasks와 다른 점:** T-015는 미저장 여부 프로퍼티만 더한다고 적었다. 이 설계는 저장 중 표시를 참/거짓에서 진행 중인 요청 수로 바꾸는 일도 함께 한다. 위 사실에 적은 겹침 문제를 막아, ADR-002의 "한 번에 하나만" 원칙이 종료 때의 예외 뒤에도 깨지지 않게 하기 위해서다. 바깥에서 보는 동작(저장 중에는 새 저장을 시작하지 않음)은 같다.

## 3. 전체 실행 흐름 및 설계 구조

흐름은 세 구간이다.

1. **Unity 생명주기 알림:** 앱이 일시 정지되거나 종료되면 Unity가 `PlayerDataManager`에 알린다. 매니저는 저장소가 있을 때만 바로 저장을 맡긴다. 정지가 풀릴 때(재개)는 아무것도 하지 않는다.
2. **바로 저장:** 저장소는 스케줄러에 미저장 변경이 있는지 묻는다. 없으면 끝내고, 있으면 저장 중인지와 상관없이 평소와 같은 저장 보내기를 시작한다. 시작 알림, 스냅샷, 오류 로그를 끈 POST, 결과 알림 순서가 VS-003과 같다. 응답은 기다리지 않는다.
3. **겹친 요청의 정리:** 스케줄러는 진행 중인 요청 수를 센다. 시작할 때 하나 늘리고 끝날 때 하나 줄인다. 하나라도 남아 있으면 평소의 저장 확인은 거짓이다. 그래서 바로 저장 때문에 두 요청이 겹쳐도, 둘 다 끝나기 전에는 새 요청이 나가지 않는다.

```mermaid
sequenceDiagram
    participant U as Unity
    participant PDM as PlayerDataManager
    participant Repo as ServerPlayerDataRepository
    participant Sch as PlayerDataSaveScheduler
    U->>PDM: OnApplicationPause(true) / OnApplicationQuit
    PDM->>Repo: SaveNowIfDirty
    Repo->>Sch: HasPendingChanges
    alt 미저장 있음
        Repo->>Sch: OnSaveStarted (요청 수 +1)
        Repo-->>Repo: 스냅샷 POST (응답을 기다리지 않음)
        Note over Repo,Sch: 응답이 오면 OnSaveCompleted (요청 수 -1)
    end
```

## 4. 단계별 구현 가이드

### 단계 1. Unity 생명주기 알림 — 매니저에 일시 정지·종료 처리 더하기

`PlayerDataManager`에 Unity 생명주기 메서드 두 개를 더한다.

```csharp
// 신규 메서드
private void OnApplicationPause(bool pauseStatus);
private void OnApplicationQuit();
```

**`OnApplicationPause(bool pauseStatus)`**

1. 정지가 풀리는 알림이면 끝낸다.
2. 아직 진행 데이터를 받지 못해 저장소가 없으면 끝낸다.
3. 미저장 변경이 있으면 바로 저장하도록 저장소에 맡긴다(`ServerPlayerDataRepository.SaveNowIfDirty`).

**`OnApplicationQuit()`**

1. 아직 진행 데이터를 받지 못해 저장소가 없으면 끝낸다.
2. 미저장 변경이 있으면 바로 저장하도록 저장소에 맡긴다(`ServerPlayerDataRepository.SaveNowIfDirty`).

`OnApplicationPause`는 모바일에서 홈으로 나갈 때 불린다. Editor에서 언제 불리는지는 5장 Play 확인으로 확인하고, Editor에서 재현되지 않으면 그 사실을 기록한다.

### 단계 2. 바로 저장 — 저장소의 메서드

`ServerPlayerDataRepository`에 메서드를 더한다.

```csharp
// 신규 메서드
public void SaveNowIfDirty();
```

**`SaveNowIfDirty()`**

1. 미저장 변경이 없으면 끝낸다(`PlayerDataSaveScheduler.HasPendingChanges`).
2. 저장 중인지와 상관없이 저장을 보낸다. 응답은 기다리지 않는다(`SendAsync`).

평소 확인(`TrySaveIfDue`)과 달리 스케줄러의 시작 판단을 거치지 않는다. 그래서 3초 규칙과 저장 중 여부를 무시하고 보낸다. 저장 보내기 안의 시작 알림, 스냅샷, 결과 알림은 그대로 쓴다.

### 단계 3. 바로 저장과 겹친 요청의 정리 — 스케줄러 바꾸기

`PlayerDataSaveScheduler`에 프로퍼티를 더하고, 저장 중 필드를 요청 수로 바꾼다.

```csharp
// 신규 프로퍼티: 아직 서버에 보내지 않은 변경이 있는지
public bool HasPendingChanges => _firstChangedAt.HasValue;

// 기존: private bool _isSaving;
// 변경: 보내고 응답을 기다리는 저장 요청 수. 백그라운드 전환·종료 때만 1을 넘을 수 있다
private int _savingCount;
```

**`ShouldStartSave(double now)`** — 첫 단계만 바뀐다.

1. 응답을 기다리는 요청이 하나라도 있으면(요청 수가 0보다 크면) 거짓을 돌려준다.
2. 이후는 VS-003 그대로다. 미저장 없음이면 거짓, 즉시 요청이면 참, 그 밖에는 3초 경과 여부를 돌려준다.

**`OnSaveStarted()`** — 마지막 단계만 바뀐다.

1. 미저장 기록을 지운다. (그대로)
2. 즉시 저장 요청을 끈다. (그대로)
3. 응답을 기다리는 요청 수를 하나 늘린다.

**`OnSaveCompleted(bool isSuccess, double now)`** — 첫 단계만 바뀐다.

1. 응답을 기다리는 요청 수를 하나 줄인다.
2. 이후는 VS-003 그대로다. 성공이면 끝내고, 실패면 미저장으로 되돌린다.

요청 수는 시작 알림과 완료 알림이 늘 짝을 이룬다는 저장 보내기의 순서로 보장된다. 시작 뒤 완료가 반드시 불리기 때문이다. 그래서 음수 검사는 두지 않는다. 요청이 끝나지 않고 멈추면 요청 수가 0으로 돌아오지 않아 주기 저장이 멈춘다. 참/거짓일 때도 같던 알려진 한계이며 이번 범위에서 다루지 않는다. 클래스 위 주석에 "앱이 꺼질 때는 저장 중이어도 바로 보낼 수 있다"를 덧붙인다.

### 단계 4. 테스트 추가

`PlayerDataSaveSchedulerTests`에 5장의 E-18~E-21을 더한다. 기존 테스트는 바꾸지 않는다.

### 단계 5. 구현 후 확인

- 바꾼 메서드의 단계마다 한국어 주석을 단다.
- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 통과시킨다.
- Console에 컴파일 오류가 없는지 확인한다.
- EditMode 테스트를 모두 통과시킨다.

## 5. 검증 기준 및 테스트 시나리오

### EditMode 테스트 (`PlayerDataSaveSchedulerTests`에 추가)

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| E-18 | 새 스케줄러 | 미저장 여부를 본다 | 거짓 |
| E-19 | 0초 골드 변경 | 미저장 여부를 보고, 저장 시작 뒤 다시 본다 | 변경 뒤 참, 시작 뒤 거짓 |
| E-20 | 0초 변경, 저장 시작(요청 1), 0.5초 변경, 바로 저장 시작(요청 2), 1초에 첫 요청 성공, 2초 변경 | 10초에 묻는다 | 거짓(요청 2가 아직 진행 중). 참/거짓이던 이전 구현이면 참이 나온다 |
| E-21 | E-20에 이어 11초에 두 번째 요청 성공 | 11초에 묻는다 | 참(2초 변경 기준 3초 경과) |

기존 테스트를 포함해 모두 통과해야 완료다.

### Play 모드 확인

준비:
- `capybara-server`를 켜고 요청 로그를 본다.
- 로그인해 GameScene으로 들어간다.
- 자동 공격은 끄는 조건이 없다. Play 중 Hierarchy에서 `AutoClicker` 컴포넌트를 끈다. 씬은 저장하지 않는다.

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| P-1 | 저장이 끝나 미저장 없음 | 골드를 더하고 1초 안에 Play를 멈춘다 | Play를 멈추는 순간 서버 로그에 `POST /player` 1번(AC-006, EC-007). 응답은 보장하지 않는다 |
| P-2 | 저장이 끝나 미저장 없음 | 바로 Play를 멈춘다 | `POST /player`가 나가지 않는다(변경 없음) |
| P-3 | P-1과 P-2 | Play를 멈추고 몇 초 기다린 뒤 Console을 본다 | 오류(Error/Exception)가 0건이다. 끊긴 요청의 저장 실패 경고는 허용한다(EC-009, T-017) |
| P-3b | 서버를 끈 상태 | 골드를 더하고 바로 Play를 멈춘 뒤 몇 초 기다려 Console을 본다 | 오류가 0건이다. 저장 실패 경고는 허용한다 |
| P-4 | Run In Background 꺼짐(프로젝트 설정값), 골드를 더한 직후 | ① Game 뷰에서 포커스를 뺀다(T-018 방식) ② 안 되면 Editor의 Pause 버튼을 누른다 | 일시 정지 알림이 오면 `POST /player`가 나간다. 둘 다 알림이 오지 않으면 그 사실을 기록하고 종료 경로(P-1)만 확인한다 |
| P-5 | P-1 뒤 | 다시 Play해 로그인한다 | 로컬 서버에서는 멈추기 직전의 골드부터 이어지는 것을 기대한다. 다르면 기록한다(응답은 보장하지 않음) |

- Console에 컴파일 오류가 없다(AC-010).
