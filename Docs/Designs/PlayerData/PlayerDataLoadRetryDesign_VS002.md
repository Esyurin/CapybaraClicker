# 데이터 로드가 실패하면 1·2·4초 간격으로 3번 다시 시도하고 횟수를 보인다 설계 (VS-002)

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드)
- **근거 문서:** `Docs/Tasks/PlayerDataLoadRetryTasks.md` VS-002(T-005~T-012), `Docs/Specs/PlayerDataLoadRetrySpec.md`(FR-002, FR-004, FR-005, FR-006, FR-010, EC-002, EC-003, EC-005, EC-009, EC-011, AC-003, AC-004, AC-005, AC-009, AC-015, NFR-001, NFR-002), `Docs/ADR/PlayerDataLoadRetry/001-RetryFlowInUseCase.md`
- **승인:** 2026-12-16
- **개요 문서:** [진행 데이터 로드 실패 처리 설계 개요](PlayerDataLoadRetryDesign.md)
- **이전 설계:** [VS-001 로그인 화면을 막고 "불러오는 중"을 보인다](PlayerDataLoadRetryDesign_VS001.md). 이 문서는 VS-001 구현(커밋 `3aae925`)의 실제 코드를 기준으로 한다.
- **다음 설계:** [VS-003 재시작 팝업을 띄우고 LoginScene을 다시 연다](PlayerDataLoadRetryDesign_VS003.md), VS-004 (VS-003 구현 뒤 작성)

## 1. 기능 개요 및 요구사항

로그인에 성공한 뒤 진행 데이터 로드가 실패하면, 사용자가 다시 누르지 않아도 최대 3번 다시 시도한다. 재시도 사이에는 1초, 2초, 4초를 기다리고, 기다리는 동안 몇 번째 재시도인지 보인다.

- **시작 조건:** 인증에 성공해 진행 데이터 로드가 시작된다.
- **정상 동작:**
  - 첫 시도가 성공하면 지금처럼 GameScene 로딩으로 넘어간다(AC-003).
  - 첫 시도가 실패하면 1초를 기다린 뒤 다시 시도한다. 그래도 실패하면 2초, 그다음 4초를 기다린다. 요청은 첫 시도를 포함해 최대 4번 나간다(FR-004, FR-005).
  - 어느 시도든 성공하면 남은 재시도를 하지 않고 GameScene 로딩으로 넘어간다(EC-003, AC-005).
  - 재시도를 기다리기 시작하는 순간 처리 중 글이 "다시 시도하는 중 (1/3)", "(2/3)", "(3/3)"으로 바뀐다. 뒤의 점은 끊기지 않고 0.5초마다 계속 바뀐다(FR-002, FR-006).
- **실패로 보는 경우 (모두 재시도한다):**
  - 서버에 닿지 못함
  - 2xx가 아닌 응답
  - 응답을 진행 데이터로 읽을 수 없음(깨진 JSON, 본문이 null이거나 비어 있음)(EC-011)
  - 빈 진행 데이터(`{}`)는 실패가 아니다(EC-009).
- **종료 조건:**
  - 성공: GameScene 로딩이 시작된다.
  - 4번 모두 실패: 이 VS에서는 임시로 지금처럼 로그인 화면으로 돌아온다(덮개가 꺼지고, "진행 데이터를 불러오지 못했습니다.", 버튼이 다시 켜짐). VS-003에서 재시작 팝업으로 바꾼다.
  - 기다리는 중에 화면이 사라짐(Play 중지 등): 남은 재시도를 하지 않고 오류 없이 끝난다(EC-005).
- **제약:**
  - 진행 데이터를 받지 못하면 GameScene을 열지 않는다(FR-010).
  - 재시도 규칙(최대 횟수, 대기 시간)은 `4.Domain`의 정책 클래스가 갖고, 반복은 `2.UseCase`의 유스케이스가 돌린다(ADR-001).
- **제외 범위:**
  - 재시작 팝업(VS-003)
  - 응답 대기 시간 5초 제한과 로그 수준 구분(VS-004). 이 VS까지는 실패할 때마다 공용 서버 요청이 Console 오류를 남기고, 유스케이스도 경고를 남긴다.

## 2. 기존 코드 분석 및 변경 범위

기존 구조는 [개요 문서](PlayerDataLoadRetryDesign.md) 2장에 있다. 아래는 VS-001 구현 뒤의 코드에서 이 VS와 관련된 사실이다.

**확인한 사실**

- **`UI_Login`의 처리 중 표시 (VS-001)**
  - 상수 `BusyBaseText = "불러오는 중"`, `BusyDotInterval = 0.5f`, `MaxBusyDots = 3`이 있다. 돌고 있는 점 애니메이션은 `_busyDotsRoutine` 필드에 기록한다.
  - `SetBusy(bool)`은 덮개와 로그인 패널 잠금을 켜거나 끈다. 켤 때는 점 코루틴을 시작하고, 끌 때는 멈춘다.
  - `BusyDotsRoutine()`은 점 개수를 지역 변수로 세고, 상수 기준 글 뒤에 점을 붙여 0.5초마다 다시 그린다.
- **`UI_Login.OnLoginButtonClicked`의 로드 부분**
  - 성공 글을 남긴 뒤 `PlayerDataManager.Instance.LoadAsync()`를 try로 기다린다.
  - `InvalidOperationException`을 잡으면 경고를 남기고, 화면이 사라졌는지 확인하고, 잠금을 풀고, "진행 데이터를 불러오지 못했습니다."를 보인다.
  - 성공하면 화면이 사라졌는지 확인하고 씬 로딩 코루틴을 시작한다.
- **`ServerPlayerDataRepository.LoadAsync`**
  - 서버에 `/player`를 GET으로 요청하고, 2xx가 아니면 상태 코드를 담은 `InvalidOperationException`을 던진다.
  - 그다음 `JsonConvert.DeserializeObject<PlayerData>`로 본문을 읽어 데이터에 넣는다.
  - 깨진 JSON이면 `JsonException` 계열 예외가 그대로 나간다. 본문이 "null"이거나 비어 있으면 null이 그대로 데이터가 된다.
- **`PlayerDataManager.LoadAsync`:** 새 저장소를 만들어 다 읽은 뒤에만 들고 있는 저장소를 바꾼다. 실패하면 예외가 그대로 나가고 이전 저장소가 남는다. 그래서 여러 번 불러도 안전하다.
- **기존 유스케이스(`PurchaseUpgradeUseCase` 등):** 일반 클래스이고, 매니저의 `Instance`를 직접 부른다. `UI_Login`은 유스케이스를 readonly 필드로 만들어 둔다.
- **UniTask**
  - `UniTask.Delay(TimeSpan, bool ignoreTimeScale, PlayerLoopTiming, CancellationToken, bool)`가 있다. 취소되면 `OperationCanceledException`을 던진다.
  - `GetCancellationTokenOnDestroy()`는 `Cysharp.Threading.Tasks` 네임스페이스의 MonoBehaviour 확장이다. 오브젝트가 사라지면 취소되는 토큰을 준다.
- **VS-001 시나리오 8의 관찰:** 로드 요청을 기다리는 중에 Play를 멈추자, 요청 뒤의 처리가 이어지지 않았다. 예외도 로그도 없었다.
- **테스트:** `Assets/01_Script/Tests/Editor/<기능>/` 아래에 NUnit으로 만든다. 클래스 위에 한 줄 주석을 달고, 테스트 이름은 한국어 문장이며, 준비/실행/확인 주석을 단다.

**변경 대상**

| 대상 | 종류 | 내용 |
| --- | --- | --- |
| [`Assets/01_Script/UI/Login/UI_Login.cs`](../../../Assets/01_Script/UI/Login/UI_Login.cs) | 수정 | 처리 중 글을 필드 두 개로 그리도록 바꿈. 재시도 알림 추가. 로드를 유스케이스로 바꿈 |
| [`Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs`](../../../Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs) | 수정 | 읽기 실패를 `InvalidOperationException` 하나로 통일 |
| [`Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataLoadRetryPolicy.cs`](../../../Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataLoadRetryPolicy.cs) | 새 파일 | 최대 재시도 횟수, 대기 시간, 마지막 실패 판단 |
| [`Assets/01_Script/Outgame/PlayerData/2.UseCase/LoadPlayerDataUseCase.cs`](../../../Assets/01_Script/Outgame/PlayerData/2.UseCase/LoadPlayerDataUseCase.cs) | 새 파일 | 정책대로 로드를 반복 |
| [`Assets/01_Script/Tests/Editor/PlayerData/PlayerDataLoadRetryPolicyTests.cs`](../../../Assets/01_Script/Tests/Editor/PlayerData/PlayerDataLoadRetryPolicyTests.cs) | 새 파일 | 정책 EditMode 테스트 |

`PlayerDataManager`, 프리팹, 씬은 바꾸지 않는다. `PlayerData/2.UseCase`, `PlayerData/4.Domain`, `Tests/Editor/PlayerData` 폴더는 새로 생긴다. Unity가 `.meta`를 만든다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant UI as UI_Login
    participant UC as LoadPlayerDataUseCase
    participant P as PlayerDataLoadRetryPolicy
    participant M as PlayerDataManager
    participant R as ServerPlayerDataRepository
    UI->>UI: SetBusy(true) — 기준 글 "불러오는 중"
    Note over UI: 인증 (기존)
    UI->>UC: Execute(재시도 알림, 화면 소멸 토큰)
    loop 최대 4번
        UC->>M: LoadAsync
        M->>R: LoadAsync
        R-->>M: 성공 / InvalidOperationException
        M-->>UC: 성공 / 예외 전달
        alt 성공
            UC-->>UI: true
        else 실패
            UC->>P: IsFinalFailure(실패 횟수)
            alt 마지막 실패
                UC-->>UI: false
            else 재시도 남음
                UC->>UI: onRetry(재시도 번호) — UI는 ShowRetry를 넘김
                UC->>P: GetDelayBeforeRetry(재시도 번호)
                UC->>UC: 실제 시간으로 대기 (취소 가능)
            end
        end
    end
    UI->>UI: true → 씬 로딩 / false → 로그인 화면 복귀 (임시) / 취소 → 끝
```

흐름은 다섯 구간이다.

- **흐름 1 (처리 중 표시 시작):** 로그인 버튼을 누르면 VS-001처럼 잠금을 켠다. 이때 기준 글을 "불러오는 중"으로 되돌린다. 실패한 뒤 다시 로그인할 때 이전 재시도 글이 남지 않게 하기 위해서다. 인증 부분은 바뀌지 않는다.
- **흐름 2 (한 번의 시도):** 유스케이스가 진행 데이터 매니저에 한 번 불러오기를 맡긴다. 저장소는 어떤 이유로 실패하든 `InvalidOperationException` 하나로 알린다. 그래서 유스케이스는 실패 종류를 가리지 않는다.
- **흐름 3 (재시도 판단과 대기):** 실패하면 실패 횟수를 세고 경고를 남긴다. 정책에 마지막 실패인지 묻고, 마지막이면 실패를 돌려준다. 아니면 화면에 재시도 번호를 먼저 알리고, 정책이 정한 시간만큼 실제 시간으로 기다린 뒤 흐름 2로 돌아간다.
- **흐름 4 (재시도 글 표시):** 화면은 알림을 받는 즉시 기준 글을 "다시 시도하는 중 (n/3)"으로 바꾸고 다시 그린다. 점 개수는 필드에 있으므로 끊기지 않고 이어진다.
- **흐름 5 (결과 처리):** 로그인 화면은 결과를 받는다.
  - 성공이면 씬 로딩을 시작한다.
  - 실패면 임시로 로그인 화면으로 돌아온다(VS-003에서 팝업으로 바뀜).
  - 기다리는 중에 화면이 사라져 취소되면 아무것도 하지 않고 끝낸다.

**상태 소유권**

- **재시도 횟수:** 유스케이스의 한 번의 실행 안에서만 지역 상태로 있다. 다시 로그인하면 0부터 시작한다.
- **숫자 규칙:** 정책이 갖는다.
- **처리 중 글(기준 글, 점 개수):** 로그인 화면이 갖는다. 유스케이스는 화면을 모르고 "n번째 재시도를 시작한다"는 알림만 콜백으로 보낸다. 그래서 유스케이스가 UI에 의존하지 않는다(ADR-001).

**취소 경계**

- 유스케이스에 넘기는 토큰은 로그인 화면이 사라질 때 취소된다. 재시도 대기는 이 토큰으로 바로 끝난다.
- 요청 자체(공용 서버 요청)는 토큰을 받지 않는다. 요청 중에 Play를 멈추는 경우는 따로 다루지 않는다.
  - 근거: VS-001 시나리오 8에서, 첫 요청을 기다리는 중에 Play를 멈추자 요청 뒤의 처리가 이어지지 않았다.
  - 이 VS는 재시도 요청(두 번째 이후)을 기다리는 중에 멈춰도 같다고 본다. 이 가정은 아직 관찰하지 않았고, 5장 P-5b에서 확인한다.
  - 가정이 틀리면 재시도 요청이 실패로 돌아온 뒤 화면에 재시도를 알리면서 사라진 글에 접근해 예외가 날 수 있다. 그때만 알림 바로 앞에 취소 여부를 확인하는 단계를 넣는다. 지금은 넣지 않는다.
- 취소 예외는 실패가 아니다. 유스케이스는 이 예외를 잡지 않고 그대로 넘기고, 로그인 화면이 잡아 조용히 끝낸다.

## 4. 단계별 구현 가이드

### 4.1 흐름 1: 처리 중 글을 필드 두 개로 그리게 바꾼다 (`UI_Login`)

VS-001의 점 코루틴은 점 개수를 지역 변수로 세고 상수 기준 글을 썼다. 흐름 4에서 기준 글을 바꾸고 바로 다시 그리려면 두 값이 필드여야 한다. [`UI_Login.cs`](../../../Assets/01_Script/UI/Login/UI_Login.cs)에 다음을 추가한다(새 선언).

```csharp
// 지금 처리 중 글의 앞부분. 「불러오는 중」이나 「다시 시도하는 중 (1/3)」이다.
private string _busyBaseText;

// 지금 붙어 있는 점의 개수(0~3).
private int _busyDotCount;

private void RefreshBusyText();
```

필드는 기존 `_busyDotsRoutine` 뒤에 둔다. 기존 상수 `BusyBaseText`는 그대로 두고 "처음 기준 글"로 쓴다. 상수 주석도 "처리 중으로 바뀔 때 처음 보이는 글의 앞부분. 뒤에 점이 0~3개 붙는다."처럼 새 역할에 맞게 고친다. `RefreshBusyText`는 `BusyDotsRoutine` 앞에 둔다.

**`RefreshBusyText` 처리 순서**

1. 처리 중 글을 지금 기준 글 뒤에 지금 개수만큼 점을 붙인 글로 바꾼다.

**`SetBusy` 수정 (기존 메서드).** 처리 중으로 바꾸는 갈래에서, 점 애니메이션을 시작하기 바로 앞에 한 단계를 넣는다.

1. 처리 중이면 덮개를 켜고, 아니면 끈다. (기존)
2. 로그인 패널의 조작 가능 여부를 처리 중 여부의 반대로 둔다. (기존)
3. 처리 중으로 바꾸는 경우:
   1. **기준 글을 처음 기준 글("불러오는 중")로 되돌린다.** (추가)
   2. 점 애니메이션을 시작하고(`BusyDotsRoutine`), 돌고 있는 애니메이션으로 기록한다. (기존)
4. 처리 중을 푸는 경우에는 돌고 있는 점 애니메이션을 멈추고, 돌지 않는 상태로 기록한다. (기존)

**`BusyDotsRoutine` 수정 (기존 코루틴).** 지역 변수 대신 점 개수 필드를 쓰고, 글을 직접 만들지 않고 다시 그리기에 맡긴다.

1. 점 개수를 0으로 시작한다. (지역 변수 → 필드)
2. 끝없이 반복한다.
   1. 처리 중 글을 다시 그린다(`RefreshBusyText`). (직접 만들기 → 위임)
   2. 점 간격만큼 실제 시간으로 기다린다. (기존)
   3. 점 개수를 하나 늘리고, 최대 개수를 넘으면 0으로 돌린다. (지역 변수 → 필드)

이 단계까지 끝나면 VS-001과 동작이 똑같아야 한다. 흐름 4의 재시도 알림만 이 필드를 하나 더 건드린다.

### 4.2 흐름 2: 한 번의 시도에서 실패를 한 모양으로 알린다 (`ServerPlayerDataRepository`)

[`ServerPlayerDataRepository.cs`](../../../Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs)의 `LoadAsync`를 고친다(기존 메서드, 선언은 그대로).

```csharp
public async UniTask LoadAsync();
```

**`LoadAsync` 처리 순서**

1. 서버에 저장한 진행 데이터를 요청하고 응답을 기다린다. (기존)
2. 성공 응답이 아니면 상태 코드를 담아 "진행 데이터를 불러오지 못했다"는 `InvalidOperationException`을 던진다. (기존)
3. **받은 본문을 진행 데이터로 읽는다. 읽다가 JSON 예외가 나면, 원래 예외를 내부 예외로 담아 "진행 데이터를 읽지 못했다"는 `InvalidOperationException`으로 바꿔 던진다.** (수정)
4. **읽은 결과가 없으면(본문이 "null"이거나 비어 있음) "진행 데이터가 비어 있다"는 `InvalidOperationException`을 던진다.** (추가)
5. 읽은 진행 데이터를 들고 있는 데이터로 삼는다. (기존)

3~4단계 덕분에 들고 있는 데이터는 읽기에 성공했을 때만 바뀐다. 다만 이 저장소는 `PlayerDataManager`가 시도마다 새로 만들고, 실패한 저장소는 버린다. 그래서 바꾸는 진짜 이유는 데이터 보호가 아니라 실패를 한 모양으로 모으는 것이다(ADR-001). `{}`는 빈 진행 데이터로 읽히고 null이 아니므로 성공이다(EC-009). JSON 예외의 바탕 타입(`JsonException`)을 잡으면, 문법 오류와 타입 불일치가 모두 잡힌다. 그 밖의 예외는 바꾸지 않는다.

### 4.3 흐름 2~3: 정책대로 로드를 반복한다 (정책 → 테스트 → 유스케이스)

유스케이스가 쓸 정책 클래스를 먼저 만든다(선행 준비). [`PlayerDataLoadRetryPolicy.cs`](../../../Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataLoadRetryPolicy.cs)를 새로 만든다. Unity API를 쓰지 않는 순수 C# 클래스다. `TimeSpan`과 `ArgumentOutOfRangeException` 때문에 `using System;`이 필요하다.

```csharp
// 진행 데이터 로드의 재시도 규칙(최대 횟수, 재시도 전 대기 시간, 마지막 실패 판단)을 정하는 클래스.
public class PlayerDataLoadRetryPolicy
{
    // 첫 시도 뒤에 다시 시도하는 최대 횟수.
    public const int MaxRetryCount = 3;

    public TimeSpan GetDelayBeforeRetry(int retryNumber);
    public bool IsFinalFailure(int failedAttemptCount);
}
```

**`GetDelayBeforeRetry` 처리 순서**

1. 재시도 번호가 1보다 작거나 최대 재시도 횟수보다 크면 `ArgumentOutOfRangeException`을 던진다.
2. 1번째는 1초, 2번째는 2초, 3번째는 4초를 돌려준다. 번호가 하나 늘 때마다 두 배가 된다.

1단계는 정책 자신의 불변 조건이다. 호출하는 쪽에서 같은 검사를 하지 않는다.

**`IsFinalFailure` 처리 순서**

1. 실패한 시도 수가 최대 재시도 횟수보다 크면(첫 시도 + 재시도 3번이 모두 실패한 4 이상) 참, 아니면 거짓을 돌려준다.

이 판단은 VS-004에서 로그 수준을 나눌 때도 그대로 쓴다. 그래서 유스케이스 안에 비교식을 직접 쓰지 않고 정책에 둔다.

이어서 [`PlayerDataLoadRetryPolicyTests.cs`](../../../Assets/01_Script/Tests/Editor/PlayerData/PlayerDataLoadRetryPolicyTests.cs)를 만든다. `using System;`과 `using NUnit.Framework;`를 쓰고, 기존 테스트처럼 준비/실행/확인 주석을 단다. 시나리오는 5장의 E-1~E-3이다.

```csharp
// 진행 데이터 로드 재시도 정책이 정해 둔 횟수와 대기 시간대로 동작하는지 확인하는 테스트.
public class PlayerDataLoadRetryPolicyTests
{
    [TestCase(1, 1), TestCase(2, 2), TestCase(3, 4)]
    public void 재시도_번호마다_대기_시간이_1초_2초_4초다(int retryNumber, int expectedSeconds);

    [TestCase(0), TestCase(4), TestCase(-1)]
    public void 재시도_번호가_1에서_3_밖이면_ArgumentOutOfRangeException을_던진다(int retryNumber);

    [TestCase(1, false), TestCase(2, false), TestCase(3, false), TestCase(4, true)]
    public void 실패한_시도가_4번이면_마지막_실패다(int failedAttemptCount, bool expected);
}
``` `4.Domain`을 새로 만들었으므로, 이 테스트와 기존 EditMode 테스트가 모두 통과해야 이 단계가 끝난다.

그다음 [`LoadPlayerDataUseCase.cs`](../../../Assets/01_Script/Outgame/PlayerData/2.UseCase/LoadPlayerDataUseCase.cs)를 새로 만든다. 기존 유스케이스처럼 일반 클래스다.

```csharp
// 진행 데이터 로드가 실패하면 재시도 정책대로 기다렸다가 다시 불러오는 유스케이스 클래스.
public class LoadPlayerDataUseCase
{
    // 최대 재시도 횟수와 대기 시간을 정하는 정책.
    private readonly PlayerDataLoadRetryPolicy _retryPolicy = new PlayerDataLoadRetryPolicy();

    public UniTask<bool> Execute(Action<int> onRetry, CancellationToken cancellationToken);
}
```

구현은 `async`로 작성한다. 쓰는 네임스페이스는 `System`, `System.Threading`, `Cysharp.Threading.Tasks`, `UnityEngine`(경고 로그용)이다.

**`Execute` 처리 순서**

1. 실패한 시도 수를 0으로 시작한다.
2. 끝없이 반복한다.
   1. 진행 데이터 매니저에 한 번 불러오기를 맡기고 기다린다. 성공하면 참을 돌려주고 끝낸다.
   2. `InvalidOperationException`이 나면 실패한 시도 수를 하나 늘린다. 몇 번째 시도가 왜 실패했는지 경고로 남긴다.
   3. 마지막 실패면(`PlayerDataLoadRetryPolicy.IsFinalFailure`) 거짓을 돌려주고 끝낸다.
   4. 이번 재시도 번호(지금까지 실패한 시도 수와 같다)를 화면에 알린다. 이것이 재시도 알림 콜백이다.
   5. 그 번호에 맞는 대기 시간(`PlayerDataLoadRetryPolicy.GetDelayBeforeRetry`)만큼, 시간 배율과 상관없이 실제 시간으로 기다린다. 받은 취소 토큰으로 기다림을 끊을 수 있게 한다. 끊기면 취소 예외가 그대로 나간다.
   6. 다시 반복의 처음으로 돌아간다.

5단계는 시간 배율을 무시하는 실제 시간 대기다. Tasks T-008의 예시는 기본 대기(시간 배율을 따름)였다. 하지만 Spec이 대기를 초 단위로 정했고 VS-001의 점 애니메이션도 실제 시간을 쓰므로, 여기에 맞췄다(Tasks와 다른 점).

2단계에서는 `InvalidOperationException`만 잡는다. 4.2에서 모든 읽기 실패를 이 타입으로 모았으므로, 다른 예외는 예상하지 못한 결함이다. 숨기지 않고 그대로 나가게 둔다. 4단계에서 알림을 대기보다 먼저 하는 것은 "재시도 글은 기다리기 시작할 때 바뀐다"는 Spec 규칙 때문이다. 대기 후 다시 시도하기 전에는 취소를 따로 확인하지 않는다. 대기가 취소되면 이미 예외로 빠져나가기 때문이다.

### 4.4 흐름 4: 재시도 알림을 받으면 글을 바로 바꾼다 (`UI_Login`)

로그인 화면에 재시도 알림을 받을 메서드와 글 형식 상수를 추가한다(새 선언).

```csharp
// 재시도 중 글의 앞부분. {0}은 재시도 번호, {1}은 최대 재시도 횟수다.
private const string RetryBaseTextFormat = "다시 시도하는 중 ({0}/{1})";

private void ShowRetry(int retryNumber);
```

상수는 기존 `MaxBusyDots` 뒤에, 메서드는 `RefreshBusyText` 앞에 둔다.

**`ShowRetry` 처리 순서**

1. 기준 글을 재시도 글 형식에 이번 재시도 번호와 최대 재시도 횟수(정책의 상수)를 넣은 글로 바꾼다.
2. 처리 중 글을 바로 다시 그린다(`RefreshBusyText`).

점 개수는 건드리지 않으므로, 돌던 점이 이어진다. 점 코루틴은 다음 틱부터 바뀐 기준 글로 그린다.

### 4.5 흐름 5: 로그인 화면이 유스케이스를 부르고 결과를 처리한다 (`UI_Login`)

로그인 화면에 유스케이스 필드를 추가하고(새 선언), 파일 위에 `using Cysharp.Threading.Tasks;`를 더한다. 화면이 사라질 때 취소되는 토큰을 얻는 확장 메서드가 이 네임스페이스에 있다. `using System;`은 취소 예외 때문에 계속 쓴다.

```csharp
// 진행 데이터 로드를 정책대로 다시 시도하는 유스케이스.
private readonly LoadPlayerDataUseCase _loadPlayerDataUseCase = new LoadPlayerDataUseCase();
```

기존 `_logInOrRegisterUseCase` 바로 뒤에 둔다.

**`OnLoginButtonClicked`의 로드 부분 (기존 try/catch를 바꿈)**

인증 성공 글을 남기는 단계까지는 그대로다. 그 뒤를 다음 순서로 바꾼다.

1. 진행 데이터를 재시도 정책대로 불러오고 결과를 기다린다(`LoadPlayerDataUseCase.Execute`). 재시도 알림으로는 재시도 글을 바로 바꾸는 메서드(`ShowRetry`)를 넘긴다. 취소 토큰으로는 이 화면이 사라질 때 취소되는 토큰을 넘긴다.
2. 기다리다 취소 예외가 나면(재시도 대기 중에 화면이 사라짐) 아무것도 하지 않고 끝낸다.
3. 기다린 사이 Play를 멈추거나 화면이 사라졌으면 끝낸다. (기존 성공 분기의 확인을 이 위치로 옮김)
4. 불러오지 못했으면 다음을 하고 끝낸다. (기존 catch의 처리를 그대로 옮김. VS-003에서 팝업으로 바꿈)
   1. 로그인 화면 잠금과 처리 중 표시를 끈다(`SetBusy`).
   2. 처리 중 플래그를 내리고, 로그인 버튼을 다시 켜고, "진행 데이터를 불러오지 못했습니다."를 보인다.
5. 로그인 화면을 로딩 화면으로 바꾸고 GameScene을 불러온다. (기존)

**지우는 것**

- 기존 catch 안의 경고 로그: 유스케이스가 시도마다 남기므로 지운다.
- 기존 catch 안의 "화면이 사라졌으면 끝낸다": 3단계 하나로 합친다.

이 덕분에 성공과 실패 모두 같은 화면 확인을 한 번만 거친다.

2단계의 취소는 재시도 대기 중에 화면이 사라졌을 때만 일어난다. 이 메서드는 async void이므로, 잡지 않으면 Unity Console에 예외가 남는다. 그래서 잡는 것이 필요하다(EC-005).

### 4.6 마무리

- 새 클래스 위에 한 줄, 메서드 안에는 단계마다 한 줄의 한국어 주석을 단다. 바꾼 기존 메서드의 단계 주석도 새 동작에 맞게 고친다.
- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 통과시킨다.
- Unity Console에 컴파일 오류가 없는지 확인한다.
- EditMode 테스트를 모두 돌린다. 새 정책 테스트를 포함해 전부 통과해야 끝난다. 실패하면 테스트를 고치지 말고, 어떤 테스트가 왜 실패했는지 보고한다.

## 5. 검증 기준 및 테스트 시나리오

### EditMode 테스트 (`Assets/01_Script/Tests/Editor/PlayerData/PlayerDataLoadRetryPolicyTests.cs`)

| # | 실행 조건 | 수행 행동 | 예상 결과 | 관련 |
| --- | --- | --- | --- | --- |
| E-1 | 정책 하나 | 재시도 1, 2, 3의 대기 시간을 묻는다 | 각각 1초, 2초, 4초 | FR-005 |
| E-2 | 정책 하나 | 재시도 0, 4, -1의 대기 시간을 묻는다 | 모두 `ArgumentOutOfRangeException` | 정책 불변 조건 |
| E-3 | 정책 하나 | 실패한 시도 수 1, 2, 3, 4로 마지막 실패인지 묻는다 | 1·2·3은 거짓, 4는 참 | FR-004 |
| E-4 | 구현 완료 | EditMode 테스트 전체 실행 | E-1~E-3을 포함해 모두 통과 | CLAUDE.md |

### Play 모드 (1080×2400)

`/player` 실패는 VS-001 때 쓴 로컬 프록시로 만든다. 진짜 서버를 8001 포트에 띄우고, 8000 포트의 프록시가 `/player`만 조작한다. 서버 코드는 고치지 않는다. 이 VS를 시험하려면 프록시에 모드 두 개를 더해야 한다.

- `fail-once`: 첫 요청만 500을 돌려주고, 그 뒤로는 그대로 넘긴다.
- `badjson`: 깨진 JSON을 200으로 돌려준다.
- `fail-then-hang`: 첫 요청은 500을 돌려주고, 두 번째 요청은 20초 붙잡아 둔다(P-5b용).

프록시는 프로젝트 밖의 시험 도구라 이 설계의 변경 대상이 아니다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 관련 |
| --- | --- | --- | --- | --- |
| P-1 | 프록시 그대로 넘김, 가입된 계정 | 로그인 | 재시도 글 없이 GameScene이 열린다. 서버의 재화·업그레이드가 그대로 보인다. | AC-003 |
| P-1b | 진짜 서버를 새로 켠 직후(`/player`가 `{}`), 프록시 그대로 넘김 | 로그인 | 재시도 글 없이 GameScene이 열리고 재화가 0이다. Console에 재시도 경고가 없다. | EC-009 |
| P-2 | 프록시 `fail500`(계속 실패) | 로그인하고 처리 중 글과 프록시 요청 기록을 지켜본다 | "다시 시도하는 중 (1/3)" → "(2/3)" → "(3/3)"이 차례로 나온다. `/player` 요청은 4번이고, 요청 사이 간격은 약 1·2·4초다. 점은 계속 0.5초마다 바뀐다. 4번째 실패 뒤 덮개가 꺼지고 "진행 데이터를 불러오지 못했습니다."가 나오며, GameScene은 열리지 않는다. | AC-004, NFR-001, NFR-002, FR-010(AC-009 일부) |
| P-3 | 프록시 `fail-once` | 로그인 | "다시 시도하는 중 (1/3)"이 나온 뒤 약 1초 후 두 번째 시도가 성공해 GameScene이 열린다. `/player` 요청은 2번이다. Console은 공용 서버 요청의 오류 1건과 재시도 경고 1건이다. | AC-005, EC-003 |
| P-4 | 프록시 `badjson` | 로그인 | P-2와 같은 순서로 재시도하고, 같은 결과로 끝난다. 흐름이 중간에 멈추지 않는다. 깨진 JSON은 200 응답이라 공용 서버 요청은 오류를 남기지 않는다. 그래서 Console은 오류 0건, "읽지 못했다"는 이유가 담긴 경고 4건이다. | AC-015, EC-011 |
| P-5 | P-2 진행 중 "(1/3)" 또는 "(2/3)"이 보이고 재시도를 기다리는 동안 | Play 중지 | `OperationCanceledException`이나 `MissingReferenceException`이 Console에 없다. 중지한 뒤 프록시 기록에 `/player` 요청이 더 오지 않는다(남은 재시도가 나가지 않음). 그 시점까지 남은 서버 요청 오류와 재시도 경고는 허용한다. | EC-005 |
| P-5b | 프록시 `fail-then-hang`. "(1/3)"이 나오고 약 1초 뒤 두 번째 요청이 붙잡혀 있는 동안 | Play 중지하고 20초 넘게 기다린다 | P-5와 같다. 예외가 없고, 그 뒤로 `/player` 요청이 더 오지 않는다. 예외가 나오면 3장 「취소 경계」의 가정이 틀린 것이다. 그때 알림 직전 취소 확인을 넣을지 다시 정한다. | EC-005, 3장 취소 경계 |
| P-6 | P-2가 끝난 직후(로그인 화면으로 돌아옴) | 프록시를 그대로 넘김으로 바꾸고 다시 로그인한다 | 처리 중 글이 "(3/3)"이 아니라 "불러오는 중"부터 시작한다. 재시도 없이 GameScene이 열린다. | FR-002, 4.1의 기준 글 초기화 |
| P-7 | 서버(8001)를 끄고 프록시만 켬. 또는 서버와 프록시를 모두 끔 | 로그인 | 인증 단계에서 "서버에 연결할 수 없습니다."로 끝난다. 재시도 글은 나오지 않는다. | EC-001 회귀 |
| P-8 | 구현 완료 | Lint 실행, Console 확인 | Lint 통과, 컴파일 오류 없음 | AC-011 |

**P-2의 Console에 대해 (500 응답):** 이 VS에서는 실패할 때마다 공용 서버 요청의 오류 1건과 유스케이스의 경고 1건이 남는다. 4번 실패하면 오류 4건과 경고 4건이다. 경고 3건과 오류 1건으로 줄이는 것은 VS-004의 일이므로, 여기서는 결함으로 보지 않는다.
