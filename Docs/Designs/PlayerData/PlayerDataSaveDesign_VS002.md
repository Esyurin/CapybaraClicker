# 젬이 바뀌면 바로 저장한다 설계 (VS-002)

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드)
- **근거 문서:** `Docs/Tasks/PlayerDataSaveTasks.md` VS-002(T-006~T-009), `Docs/Specs/PlayerDataSaveSpec.md`(FR-005, FR-008, EC-002, EC-003, EC-004, AC-004, AC-007, AC-010), `Docs/ADR/PlayerDataSave/001-SaveSchedulerInDomain.md`, `Docs/ADR/PlayerDataSave/002-SingleInFlightSave.md`
- **승인:** 2026-12-16 (사용자가 VS-004까지 자동 진행을 지시)
- **개요 문서:** [진행 데이터 저장 전략 설계 개요](PlayerDataSaveDesign.md)
- **이전 설계:** [VS-001 골드·업그레이드 변경을 모아 3초마다 한 번에 저장한다](PlayerDataSaveDesign_VS001.md). 이 문서는 VS-001 구현의 실제 코드를 기준으로 한다.
- **다음 설계:** VS-003, VS-004 (VS-002 구현 뒤 작성)

## 1. 기능 개요 및 요구사항

젬 잔액이 바뀌면 3초를 기다리지 않고 진행 데이터 전체를 저장한다. 그 저장에는 그때까지의 다른 미저장 변경(골드, 업그레이드)도 들어가고, 진행 중이던 3초 대기는 없어진다.

- **시작 조건:** 저장소가 생긴 뒤 젬 잔액이 바뀐다. 얻을 때와 쓸 때 모두 해당한다.
- **정상 동작:**
  - 저장 중이 아니면 다음 프레임의 저장 확인에서 바로 저장한다.
  - 저장 중이면 앞선 응답이 오자마자 저장한다(ADR-002).
  - 젬이 짧은 간격으로 여러 번 바뀌면 저장이 순서대로 나가고, 서버에는 마지막 값이 남는다(EC-004, FR-008). 같은 프레임에 생긴 젬 변경과 한 저장이 진행 중일 때 생긴 젬 변경은 다음 저장 한 번에 모인다.
  - 젬으로 사는 업그레이드(황금 카피바라)를 사면 젬이 줄므로 즉시 저장한다. 젬 감소와 레벨 상승이 같은 호출 안에서 끝나므로 둘이 같은 저장에 들어간다.
- **즉시 저장 대상이 아닌 것:** 골드 변경과 골드로 사는 업그레이드(EC-002)는 VS-001의 3초 규칙 그대로다.
- **제외 범위:**
  - 즉시 저장이 실패했을 때의 처리(VS-003)
  - 백그라운드·종료 저장(VS-004)

## 2. 기존 코드 분석 및 변경 범위

**확인한 사실 (VS-001 구현 뒤)**

- `PlayerDataSaveScheduler`(4.Domain)의 현재 멤버:
  - `public const double SaveIntervalSeconds = 3`
  - `private double? _firstChangedAt`, `private bool _isSaving`
  - `MarkChanged(double)`, `ShouldStartSave(double)`, `OnSaveStarted()`, `OnSaveCompleted()`
- `ShouldStartSave`는 다음 순서로 판단한다: 저장 중 → 거짓, 미저장 없음 → 거짓, 3초 경과 여부.
- `OnSaveStarted`는 미저장 기록을 지우고 저장 중으로 둔다.
- `ServerPlayerDataRepository.Save(Currency)`는 잔액을 덮어쓴 뒤 지금 실제 시각으로 `MarkChanged`를 부른다. `SaveLevel`도 같은 방식이다.
- 저장은 `PlayerDataManager.Update` → `TrySaveIfDue` → `SendAsync` 경로 하나로만 시작한다.
- 젬은 출석 보상에서 `CurrencyManager.Add`로 얻는다. 쓰는 곳은 업그레이드 구매다. `Assets/07_Data/UpgradeSpecTable.asset`의 황금 카피바라(AllPercent)가 젬 10개로 시작한다. 구매는 `PurchaseUpgradeUseCase.Execute` → `CurrencyManager.TrySpend` → 저장소 `Save` → `UpgradeManager.TryLevelUp` → 저장소 `SaveLevel` 순서로 한 호출 안에서 끝난다.
- **확인한 제약:** 출석 보상표 요청(`/tables/attendance`)이 지금 서버에서 404를 받는다. 서버에는 `/tables/attendance_reward`만 있다. 이번 작업 전부터 있던 문제이고 범위 밖이다. 그래서 Play 검증에서는 출석 보상 대신 젬을 직접 더한다.

**생성·수정 파일**

| 파일 | 구분 | 내용 |
| --- | --- | --- |
| [`Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataSaveScheduler.cs`](../../../Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataSaveScheduler.cs) | 수정 | 젬 판단과 즉시 저장 요청 |
| [`Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs`](../../../Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs) | 수정 | 재화 변경 때 종류를 넘김 |
| [`Assets/01_Script/Tests/Editor/PlayerData/PlayerDataSaveSchedulerTests.cs`](../../../Assets/01_Script/Tests/Editor/PlayerData/PlayerDataSaveSchedulerTests.cs) | 수정 | 테스트 추가 |

`PlayerDataManager`, `CurrencyManager`, 씬, 프리팹은 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

흐름은 두 구간이다.

1. **변경 기록:** 재화 매니저가 저장소에 잔액을 넘기면, 저장소는 재화 종류와 지금 시각을 스케줄러에 알린다. 스케줄러는 VS-001처럼 미저장 변경을 기록한다. 종류가 젬이면 즉시 저장 요청도 켠다.
2. **저장 시점 확인과 실행:** 매 프레임의 저장 확인은 VS-001 경로 그대로다. 스케줄러의 판단에 "저장 중이 아니고 즉시 저장 요청이 켜져 있으면 시간과 상관없이 참"이 더해진다. 저장을 시작하면 즉시 저장 요청도 함께 꺼진다. 저장 중에 젬이 바뀌면 요청이 켜진 채 남고, 응답이 와서 저장 중이 풀리는 다음 프레임에 바로 다음 저장이 나간다.

즉시 저장도 매니저의 `Update`가 시작하므로, 젬이 바뀐 뒤 실제 요청까지는 최대 한 프레임이 걸린다. 저장을 시작하는 길을 하나로 유지하려고, 저장소의 재화 저장에서 바로 보내지 않고 이렇게 한다. 한 번에 하나만 보내기(ADR-002)와 스냅샷 처리를 다시 구현하지 않아도 된다.

## 4. 단계별 구현 가이드

### 단계 1. 변경 기록 — 스케줄러에 젬 판단 더하기

`PlayerDataSaveScheduler`에 필드와 메서드를 더한다.

```csharp
// 신규 필드: 시간과 상관없이 바로 저장해야 하는 변경(젬)이 있는지
private bool _isImmediateSaveRequested;

// 신규 메서드
public void MarkCurrencyChanged(CurrencyType type, double now);
```

**`MarkCurrencyChanged(CurrencyType type, double now)`**

1. 받은 시각으로 미저장 변경을 기록한다(`MarkChanged`).
2. 바뀐 재화가 젬이면 즉시 저장 요청을 켠다.

젬만 즉시 저장한다는 규칙이 이 메서드 안에만 있게 한다. 클래스 위 주석에 "젬 변경은 바로 저장"을 덧붙인다.

### 단계 2. 변경 기록 — 저장소가 재화 종류를 넘기게 하기

`ServerPlayerDataRepository.Save(Currency currency)`의 두 번째 단계를 바꾼다.

1. 재화 종류를 키로 잔액을 덮어쓴다. (그대로)
2. 바뀐 재화의 종류와 지금 실제 시각(`Time.realtimeSinceStartupAsDouble`)으로 재화 변경을 알린다(`PlayerDataSaveScheduler.MarkCurrencyChanged`).

`SaveLevel`은 VS-001 그대로 `MarkChanged`를 쓴다. 두 번째 단계의 주석을 "미저장 변경으로 기록한다. 젬이면 바로, 아니면 정해진 시점에 저장한다"로 고친다. 클래스 위 주석에도 "젬 변경은 바로"를 덧붙인다.

### 단계 3. 저장 시점 확인과 실행 — 판단과 시작 처리 바꾸기

`ShouldStartSave(double now)`를 아래 순서로 바꾼다. 3번이 새로 들어간다.

1. 저장 중이면 거짓을 돌려준다.
2. 미저장 변경이 없으면 거짓을 돌려준다.
3. 즉시 저장 요청이 켜져 있으면 참을 돌려준다.
4. 미저장 변경이 처음 생긴 때부터 저장 대기 시간 이상 지났으면 참, 아니면 거짓을 돌려준다.

즉시 저장 요청이 켜져 있으면 미저장 변경도 반드시 있다. 둘은 `MarkCurrencyChanged`에서 함께 켜지고 `OnSaveStarted`에서 함께 꺼지기 때문이다. 그래서 2번과 3번의 순서는 결과에 영향이 없다.

`OnSaveStarted()`를 바꾼다.

1. 미저장 변경 기록을 지운다. (그대로)
2. 즉시 저장 요청을 끈다. 이번 저장에 젬 변경이 담기기 때문이다.
3. 저장 중으로 둔다. (그대로)

`OnSaveCompleted()`는 바꾸지 않는다. 저장 중에 켜진 즉시 저장 요청은 그대로 남는다. 저장 중이 풀리면 다음 확인에서 바로 참이 된다.

### 단계 4. 테스트 추가

`PlayerDataSaveSchedulerTests`에 5장의 E-7~E-12를 더한다. 형식은 VS-001 테스트와 같다.

### 단계 5. 구현 후 확인

- 바꾼 메서드의 단계마다 한국어 주석을 단다.
- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 통과시킨다.
- Console에 컴파일 오류가 없는지 확인한다.
- EditMode 테스트를 모두 통과시킨다.

## 5. 검증 기준 및 테스트 시나리오

### EditMode 테스트 (`PlayerDataSaveSchedulerTests`에 추가)

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| E-7 | 새 스케줄러 | 0초에 젬 변경 뒤 0초에 묻는다 | 참 |
| E-8 | 0초 골드 변경, 1초 젬 변경 | 1초에 묻고, 저장 시작과 완료 뒤 100초에 묻는다 | 1초에 참, 완료 뒤 거짓(3초 대기가 취소되고 미저장 기록이 지워짐) |
| E-9 | 0초 골드 변경 | 0초, 2.9초에 묻는다 | 둘 다 거짓(골드는 즉시 대상이 아님) |
| E-10 | 0초 골드 변경, 3초 저장 시작, 3.5초 젬 변경 | 3.6초에 묻고, 저장 완료 뒤 3.7초에 묻는다 | 3.6초 거짓(저장 중), 3.7초 참 |
| E-11 | 0초 젬 변경, 저장 시작, 저장 완료, 10초 골드 변경 | 10초, 12.9초, 13초에 묻는다 | 10초와 12.9초는 거짓, 13초는 참(저장 시작 때 즉시 요청이 꺼져 골드 변경이 즉시 저장으로 바뀌지 않음) |
| E-12 | 0초 젬 변경, 0초 골드 변경(같은 순간) | 0초에 묻는다 | 참 |

VS-001 테스트를 포함해 모두 통과해야 완료다.

### Play 모드 확인

준비:
- `capybara-server`를 켜고 요청 로그를 본다.
- 로그인해 GameScene으로 들어간다.
- 저장 타이밍을 분명히 보려고 Play 중에 `AutoClicker` 컴포넌트를 끈다. 씬은 저장하지 않는다.
- 출석 보상표가 404라 출석 보상을 받을 수 없다(2장). 젬을 더하는 디버그 메뉴도 없다. 그래서 프로젝트를 바꾸지 않고 Unity MCP의 C# 실행(`script_eval`)으로 재화 매니저에 젬을 더하거나 업그레이드 구매 유스케이스를 부른다. 재화 매니저와 저장소를 거치는 경로는 실제 게임과 같다.

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| P-1 | 저장이 끝나고 변경 없음 | 골드를 더하고 1초 뒤 젬을 더한다 | 젬을 더한 직후(0.5초 안) `POST /player` 1번. 골드를 더한 지 3초 시점에 추가 요청이 없다. `GET /player`에 그 젬과 골드가 함께 있다(AC-004, EC-003, FR-005의 대기 취소) |
| P-2 | 변경 없음 | (a) 같은 프레임에 젬을 두 번 더한다. (b) 젬을 더하고 첫 `POST /player`가 로그에 찍힌 뒤 바로 다시 더한다 | (a) `POST /player` 1번이고 두 변경이 모두 담긴다. (b) `POST /player`가 2번 순서대로 나간다. 두 경우 모두 1초 뒤 서버의 젬이 화면 값과 같다(AC-007, EC-004). 로컬 서버는 응답이 빨라 저장 중 젬 변경 경로를 Play에서 일부러 만들기 어렵다. 그 경로는 E-10이 검증한다. |
| P-3 | 자동 공격을 끈 상태, 골드 충분 | 골드로 사는 업그레이드를 하나 산다 | 바로 요청이 나가지 않고 약 3초 뒤 1번 저장된다(EC-002) |
| P-4 | 자동 공격을 끈 상태, 젬 10개 이상 | 황금 카피바라를 산다 | 바로 `POST /player` 1번. 서버에 줄어든 젬과 오른 레벨이 함께 있다(FR-005의 쓰기) |

- Console에 컴파일 오류가 없다(AC-010).
