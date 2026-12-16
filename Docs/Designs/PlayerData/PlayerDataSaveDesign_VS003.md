# 저장이 실패하면 경고만 남기고 다음 주기에 다시 저장한다 설계 (VS-003)

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드)
- **근거 문서:** `Docs/Tasks/PlayerDataSaveTasks.md` VS-003(T-010~T-014), `Docs/Specs/PlayerDataSaveSpec.md`(FR-007, NFR-001, EC-005, EC-006, AC-005, AC-009, AC-010), `Docs/ADR/PlayerDataSave/002-SingleInFlightSave.md`
- **승인:** 2026-12-16 (사용자가 VS-004까지 자동 진행을 지시)
- **개요 문서:** [진행 데이터 저장 전략 설계 개요](PlayerDataSaveDesign.md)
- **이전 설계:** [VS-002 젬이 바뀌면 바로 저장한다](PlayerDataSaveDesign_VS002.md). 이 문서는 VS-002 구현의 실제 코드를 기준으로 한다.
- **다음 설계:** VS-004 (VS-003 구현 뒤 작성)

## 1. 기능 개요 및 요구사항

저장 요청이 실패하면 다음 두 가지를 한다.

- Console에 경고를 1번만 남긴다. 공용 서버 요청의 오류 로그는 남기지 않는다.
- 그 저장에 담겼던 변경을 미저장 상태로 되돌려, 실패를 받은 때부터 3초 뒤에 다시 보낸다.

사용자에게 팝업이나 안내는 보이지 않고 게임은 그대로 이어진다.

- **실패로 보는 경우:** 공용 POST가 돌려준 응답이 2xx가 아닌 모든 경우다. 서버에 닿지 못한 경우(상태 코드 0)도 포함한다.
- **정상 동작:**
  - 실패를 받으면 미저장 기록이 다시 생긴다. 대기 시작점은 실패를 받은 시각이다. 다만 저장 중에 이미 새 미저장 변경이 기록됐다면, 그 더 이른 시각을 그대로 쓴다.
  - 실패한 저장이 젬 즉시 저장이었어도 다시 시도는 3초 규칙을 따른다(EC-006). 저장 중에 새로 들어온 젬 변경이 있으면 그 즉시 저장 요청은 그대로 살아 있다.
  - 서버가 계속 꺼져 있으면 약 3초마다 시도와 경고가 되풀이된다(EC-005). 서버가 살아나면 다음 주기에 그때의 최신 데이터가 저장된다.
- **제약:**
  - 다른 서버 요청(인증 POST, GET)의 로그 동작은 바꾸지 않는다.
  - 저장 때문에 게임이 멈추지 않는다(NFR-001).
- **제외 범위:**
  - 실패 팝업과 사용자 안내(Spec 범위 밖)
  - 응답이 오지 않는 서버를 위한 POST 대기 시간 제한(Spec에 없음)
  - 백그라운드·종료 저장(VS-004)

## 2. 기존 코드 분석 및 변경 범위

**확인한 사실 (VS-002 구현 뒤)**

- `PlayerDataSaveScheduler`
  - 필드: `_firstChangedAt`(double?), `_isSaving`, `_isImmediateSaveRequested`
  - 메서드: `MarkChanged`, `MarkCurrencyChanged`, `ShouldStartSave`, `OnSaveStarted`, `OnSaveCompleted()`
  - `OnSaveCompleted()`는 저장 중만 푼다.
- `ServerPlayerDataRepository.SendAsync()`는 다음 순서로 진행한다.
  - 시작을 알리고 스냅샷 JSON을 만든다.
  - `ServerApi.PostAsync("/player", json)`을 기다린다.
  - 실패하면 상태 코드를 담은 경고를 남기고, 완료를 알린다.
- `ServerApi.PostAsync(string path, string json, params long[] expectedStatusCodes)`
  - `UnityWebRequestException`을 잡는다.
  - 상태 코드가 예상 목록에 없으면 `Debug.LogError`를 남긴다.
  - 상태 코드와 본문을 담은 `ServerResponse`를 돌려준다.
  - 서버가 꺼져 있으면 상태 코드 0이 되어 오류가 남는다. 그 위에 저장소의 경고까지 남는다.
- `PostAsync`를 부르는 곳:
  - `ServerAuthService`: 인증 두 곳. 예상 상태 코드는 `long` 상수 400, 401이다.
  - `AccountRequestTest`(`Network`): 인자 2개
  - `ServerPlayerDataRepository`: 인자 2개
- `ServerApi.GetAsync(path, timeoutSeconds, logError)`에는 이미 `logError` 인자가 있다(PlayerDataLoadRetry ADR-002). 같은 이름과 의미를 POST에도 쓴다.
- 스케줄러 테스트 5곳이 `OnSaveCompleted()`를 인자 없이 부른다.

**생성·수정 파일**

| 파일 | 구분 | 내용 |
| --- | --- | --- |
| [`Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataSaveScheduler.cs`](../../../Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataSaveScheduler.cs) | 수정 | 완료 알림에 결과와 시각을 받고 실패를 처리 |
| [`Assets/01_Script/Core/Server/ServerApi.cs`](../../../Assets/01_Script/Core/Server/ServerApi.cs) | 수정 | 오류 로그를 끄는 POST 오버로드 |
| [`Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs`](../../../Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs) | 수정 | 새 오버로드 사용, 결과를 스케줄러에 알림 |
| [`Assets/01_Script/Tests/Editor/PlayerData/PlayerDataSaveSchedulerTests.cs`](../../../Assets/01_Script/Tests/Editor/PlayerData/PlayerDataSaveSchedulerTests.cs) | 수정 | 기존 호출을 새 선언에 맞추고 실패 테스트 추가 |

인증, 출석, 씬, 프리팹은 바꾸지 않는다.

**기존 테스트 수정에 대해:** 저장 완료 알림의 선언이 바뀌어 기존 테스트가 컴파일되지 않는다. 그래서 기존 테스트의 호출을 "성공, 해당 시각"으로 바꾼다. 테스트의 의도와 기대값은 바꾸지 않는다. 이것은 실패한 테스트를 고치는 것이 아니라 VS-001 설계에서 미리 밝힌 선언 확장이다.

## 3. 전체 실행 흐름 및 설계 구조

흐름은 VS-001의 "저장 실행과 완료" 구간만 바뀐다.

1. **요청 보내기:** 저장소가 저장 시작을 알리고 스냅샷을 만든다. 이어서 오류 로그를 끈 공용 POST로 보낸다. 공용 POST는 실패해도 오류를 남기지 않고, 상태 코드를 담은 응답만 돌려준다.
2. **결과 처리:** 응답이 성공이 아니면 저장소가 경고를 1번 남긴다. 그다음 성공 여부와 지금 실제 시각을 스케줄러에 알린다.
3. **실패 복원:** 스케줄러는 저장 중을 풀고, 실패라면 미저장 기록을 되돌린다. 저장 중에 기록된 미저장이 이미 있으면 그대로 두고, 없으면 받은 시각을 대기 시작점으로 둔다. 즉시 저장 요청은 다시 켜지 않는다.
4. **다음 주기:** 매 프레임의 저장 확인(VS-001)이 3초 뒤에 다시 저장을 시작한다. 저장 중에 젬이 바뀌었다면 바로 시작한다.

```mermaid
stateDiagram-v2
    [*] --> Clean
    Clean --> Pending: 변경
    Pending --> Saving: 3초 경과 또는 젬 즉시 요청
    Saving --> Clean: 성공, 저장 중 변경 없음
    Saving --> Pending: 성공, 저장 중 변경 있음
    Saving --> Pending: 실패 (경고, 대기 시작점 = 실패 시각 또는 저장 중 첫 변경 시각)
```

## 4. 단계별 구현 가이드

### 단계 1. 요청 보내기 — 오류 로그를 끄는 POST 오버로드

`ServerApi`에 오버로드를 더한다. 두 공개 메서드가 같은 본문을 쓰도록 private 핵심 메서드로 묶는다.

```csharp
// 기존 공개 메서드(선언 유지, 본문은 핵심 메서드에 맡김)
public static UniTask<ServerResponse> PostAsync(string path, string json, params long[] expectedStatusCodes);

// 신규 공개 메서드: logError가 false면 실패해도 오류를 남기지 않는다. 이때는 부르는 쪽이 직접 로그를 남긴다
public static UniTask<ServerResponse> PostAsync(string path, string json, bool logError);

// 신규 private 핵심 메서드
private static async UniTask<ServerResponse> SendPostAsync(string path, string json, bool logError, long[] expectedStatusCodes);
```

기존 메서드는 지금 `async`다. 바뀐 뒤에는 핵심 메서드의 결과를 그대로 돌려주므로 `async`를 뗀다. 호출하는 쪽에서 보는 선언(반환형과 매개변수)은 같다.

**`PostAsync(string path, string json, params long[] expectedStatusCodes)`**

1. 오류 로그를 켜고, 받은 예상 상태 코드 목록을 넘겨 POST를 보낸다(`SendPostAsync`).

**`PostAsync(string path, string json, bool logError)`**

1. 받은 로그 여부와 빈 예상 상태 코드 목록을 넘겨 POST를 보낸다(`SendPostAsync`).

**`SendPostAsync(string path, string json, bool logError, long[] expectedStatusCodes)`**

1. 기본 주소에 경로를 붙여 JSON 본문 POST 요청을 만든다. 요청이 끝나면 메모리를 돌려주도록 감싼다.
2. 요청을 보내고 답을 기다린다.
3. 요청이 실패해 예외가 나면 잡는다. 오류 로그를 켰고 상태 코드가 예상 목록에 없을 때만 오류를 남긴다.
4. 상태 코드와 본문을 담은 응답을 돌려준다.

이것은 지금 메서드 본문에 로그 조건 하나만 더한 것이다.
- 오버로드 선택: 인자가 둘인 호출은 `bool` 매개변수가 필수인 새 오버로드에 맞지 않으므로 지금처럼 기존 메서드로 간다. 인증의 `long` 상수 호출도 `bool`로 바뀌지 않으므로 그대로다.
- 새 메서드에도 클래스의 다른 메서드처럼 한국어 주석을 단다.

### 단계 2. 결과 처리 — 저장소가 새 오버로드를 쓰고 결과를 알리기

`ServerPlayerDataRepository.SendAsync()`의 처리 순서를 바꾼다. 선언은 그대로다.

1. 저장 시작을 알린다(`PlayerDataSaveScheduler.OnSaveStarted`). (그대로)
2. 지금의 진행 데이터 전체를 JSON 스냅샷으로 만든다. (그대로)
3. 스냅샷을 오류 로그를 끈 채로 진행 데이터 저장 주소에 보내고 응답을 기다린다(`ServerApi.PostAsync`, 로그 여부를 받는 오버로드). 로드의 GET과 모양을 맞추려고 인자에 이름을 붙여 로그를 끈다고 적는다(`logError: false`).
4. 응답이 성공이 아니면 상태 코드를 담은 경고를 남긴다. 문구는 "진행 데이터를 저장하지 못했습니다. 다음 주기에 다시 저장합니다. (상태 코드)"로 바꾼다.
5. 성공 여부와 지금 실제 시각(`Time.realtimeSinceStartupAsDouble`)을 넘겨 저장 완료를 알린다(`PlayerDataSaveScheduler.OnSaveCompleted`).

### 단계 3. 실패 복원 — 스케줄러의 완료 처리

`PlayerDataSaveScheduler`의 완료 알림 선언을 바꾼다.

```csharp
// 기존: public void OnSaveCompleted();
// 변경: 저장 결과와 결과를 받은 시각(초)을 받는다
public void OnSaveCompleted(bool isSuccess, double now);
```

**`OnSaveCompleted(bool isSuccess, double now)`**

1. 저장 중을 푼다.
2. 성공이면 끝낸다. 저장 중에 기록된 미저장 변경은 그대로 남는다.
3. 실패한 저장에 담겼던 변경을 미저장으로 되돌린다(`MarkChanged`). 이미 미저장 기록이 있으면 더 이른 그 시각이 유지되고, 없으면 받은 시각이 대기 시작점이 된다.

즉시 저장 요청은 건드리지 않는다. 실패한 저장의 즉시 요청은 시작할 때 이미 꺼졌으므로 3초 규칙으로 내려간다. 저장 중에 켜진 요청은 그대로 살아 있다. 클래스 위 주석에 "실패하면 다시 기다렸다 저장"을 덧붙인다.

### 단계 4. 테스트 수정과 추가

`PlayerDataSaveSchedulerTests`를 고친다.
- 기존 테스트의 완료 알림 호출을 "성공"과 아래 시각을 넘기도록 바꾼다. 성공일 때는 시각을 쓰지 않으므로 결과는 같다. 각 테스트 흐름에서 완료가 일어나는 시각을 넣어 읽기 쉽게 한다.

| 기존 테스트 | 넣을 시각 |
| --- | --- |
| 저장_중에_생긴_변경은_완료_뒤_그_변경부터_3초에_저장한다 | 5 |
| 저장_완료_뒤_변경이_없으면_저장하지_않는다 | 4 |
| 젬_즉시_저장은_진행_중이던_3초_대기를_없앤다 | 1 |
| 저장_중에_젬이_바뀌면_완료_직후_바로_저장한다 | 3.6 |
| 저장을_시작하면_즉시_저장_요청이_남지_않는다 | 0 |

- 5장의 E-13~E-17을 더한다.

### 단계 5. 구현 후 확인

- 바꾼 메서드의 단계마다 한국어 주석을 단다.
- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 통과시킨다.
- Console에 컴파일 오류가 없는지 확인한다.
- EditMode 테스트를 모두 통과시킨다.

## 5. 검증 기준 및 테스트 시나리오

### EditMode 테스트 (`PlayerDataSaveSchedulerTests`에 추가)

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| E-13 | 0초 골드 변경, 3초 저장 시작, 4초 실패 | 4초, 6.9초, 7초에 묻는다 | 4초와 6.9초 거짓, 7초 참 |
| E-14 | 0초 젬 변경, 저장 시작, 1초 실패 | 1초, 3.9초, 4초에 묻는다 | 1초와 3.9초 거짓, 4초 참(EC-006) |
| E-15 | 0초 골드 변경, 3초 저장 시작, 3.5초 젬 변경, 4초 실패 | 4초에 묻는다 | 참(저장 중에 들어온 즉시 요청은 살아 있음) |
| E-16 | 0초 골드 변경, 3초 저장 시작, 3.5초 골드 변경, 4초 실패 | 6.4초, 6.5초에 묻는다 | 6.4초 거짓, 6.5초 참(더 이른 3.5초가 대기 시작점) |
| E-17 | 0초 골드 변경, 3초 저장 시작, 4초 성공 | 100초에 묻는다 | 거짓(성공은 미저장으로 되돌리지 않음) |

VS-001·VS-002 테스트를 포함해 모두 통과해야 완료다.

### Play 모드 확인

준비:
- `capybara-server`를 켜고 로그인해 GameScene으로 들어간다.
- 서버는 메모리에만 저장하므로, 서버를 다시 켜면 계정과 진행 데이터가 비어 있다. 같은 이메일로 다시 로그인하면 가입으로 처리된다. 진행 데이터는 계정과 상관없이 서버에 하나만 있으므로 확인에 문제가 없다.

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| P-1 | GameScene, 자동 공격이 돎 | 서버를 끄고 30초 지켜본다 | 약 3초마다 "진행 데이터를 저장하지 못했습니다. 다음 주기에 다시 저장합니다. (0)" 경고만 남고, `서버 요청에 실패했습니다: /player` 오류는 없다. 골드는 계속 오르고 프레임이 멈추지 않는다(AC-009, NFR-001, EC-005) |
| P-2 | P-1 뒤 | 서버를 켜고 4초 넘게 기다린 뒤 `GET /player`를 본다 | 서버의 골드가 그 시점의 최신 값(화면 값과 3초 이내 차이)이다(AC-005) |
| P-3 | P-2 뒤 | Play를 멈췄다 다시 Play해 같은 이메일로 로그인한다 | P-2에서 저장된 골드부터 이어진다(AC-005) |
| P-4 | 젬 10개 이상, 자동 공격을 끔, 서버를 끔 | 황금 카피바라를 산다(서버 없이 젬이 바뀌는 실제 동작) | 즉시 시도가 실패해 경고 1번. 그 뒤 약 3초마다 다시 시도한다(EC-006) |
| P-5 | 서버를 끈 채 LoginScene | 로그인 버튼을 누른다 | 인증 POST의 오류 로그와 "서버에 연결할 수 없습니다." 안내가 지금처럼 나온다(기존 POST 로그 회귀) |

- Console에 컴파일 오류가 없다(AC-010).
