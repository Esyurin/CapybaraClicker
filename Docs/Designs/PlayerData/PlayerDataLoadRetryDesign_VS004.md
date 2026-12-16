# 서버가 답하지 않으면 5초 뒤 실패로 보고, Console에 경고 3번·오류 1번만 남긴다 설계 (VS-004)

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드)
- **근거 문서:** `Docs/Tasks/PlayerDataLoadRetryTasks.md` VS-004(T-018~T-023), `Docs/Specs/PlayerDataLoadRetrySpec.md`(FR-012, FR-013, NFR-004, EC-010, AC-012, AC-013, AC-014), `Docs/ADR/PlayerDataLoadRetry/002-GetTimeoutAndLogControl.md`, `Docs/ADR/PlayerDataLoadRetry/001-RetryFlowInUseCase.md`
- **승인:** 2026-12-16
- **개요 문서:** [진행 데이터 로드 실패 처리 설계 개요](PlayerDataLoadRetryDesign.md)
- **이전 설계:** [VS-003 재시작 팝업을 띄우고 LoginScene을 다시 연다](PlayerDataLoadRetryDesign_VS003.md). 이 문서는 VS-003 구현(커밋 `7d251e9`)의 실제 코드를 기준으로 한다.
- **다음 설계:** 없음 (이 기능의 마지막 VS)

## 1. 기능 개요 및 요구사항

서버가 연결은 받았지만 답하지 않아도 진행 데이터 로드가 멈춘 채 남지 않게, 한 번의 시도를 5초까지만 기다린다. 그리고 재시도는 예상된 일이므로, 중간 실패는 경고로만 남기고 마지막 실패만 오류로 남긴다. 다른 서버 요청은 지금처럼 동작해야 한다.

- **시작 조건:** 인증에 성공해 진행 데이터 로드가 시작된다(VS-002 흐름).
- **정상 동작:**
  - 진행 데이터 로드 한 번은 응답을 5초까지만 기다린다. 5초 안에 답이 없으면 그 시도를 실패로 보고 기존 재시도 흐름을 탄다(FR-012, EC-010).
  - 4번 모두 답이 없으면 약 27초 안에 재시작 팝업이 뜬다. 5초 × 4번 + 대기 1·2·4초 = 27초다(AC-012).
  - 1~3번째 실패는 Console에 경고로 남긴다. 4번째(마지막) 실패만 오류 1번으로 남긴다. 그 오류는 팝업이 뜰 때 남는다(FR-013, AC-013).
  - 첫 시도만 실패하고 다음 시도에서 성공하면 경고 1번만 남고 오류는 없다(AC-013).
- **종료 조건:** VS-002·VS-003과 같다. 성공하면 GameScene 로딩, 모두 실패하면 재시작 팝업이다.
- **제약:**
  - 진행 데이터 로드 말고 다른 서버 요청(계산, `/add`, 출석 보상표 GET, 인증 POST)의 대기 시간과 오류 로그는 바뀌지 않는다(NFR-004, AC-014).
  - 모든 서버 요청은 `ServerApi`를 거친다는 규칙을 지킨다(ADR-002).
- **제외 범위:** 인증(POST)의 대기 시간 제한(Spec Out of Scope).

## 2. 기존 코드 분석 및 변경 범위

기존 구조는 [개요 문서](PlayerDataLoadRetryDesign.md) 2장에 있다. 아래는 VS-003 구현 뒤의 코드에서 이 VS와 관련된 사실이다.

**확인한 사실**

- **`ServerApi.GetAsync(string path)`**
  - `UnityWebRequest.Get`으로 요청을 만들고, 요청의 대기 시간을 정하지 않는다. 기본값 0은 제한이 없다는 뜻이다.
  - 요청을 기다리다 `UnityWebRequestException`이 나면 상태 코드와 상관없이 `Debug.LogError`로 "서버 요청에 실패했습니다"를 남긴다.
  - 그다음 상태 코드와 본문으로 `ServerResponse`를 만들어 돌려준다. 서버에 닿지 못했으면 상태 코드가 0이다.
- **`ServerApi.GetAsync(string path, Dictionary<string, string> parameters)`:** 주소 뒤에 매개변수를 붙인 뒤 `GetAsync(path)`를 부른다. **`PostAsync`**는 예상된 상태 코드를 선택 인자로 받아 그 코드면 오류를 남기지 않는다(ServerAuth ADR-001).
- **`GetAsync` 호출처:**
  - `ServerPlayerDataRepository.LoadAsync`의 `GetAsync("/player")`
  - `Practice/CalcRequestPractice.cs`의 `GetAsync(path, parameters)`
  - `Practice/ServerApiPractice.cs`의 `GetAsync("/add", parameters)`, `GetAsync("/tables/attendance_reward")`
- **`ServerPlayerDataRepository.LoadAsync` (VS-002):** `/player`를 GET으로 받는다. 2xx가 아니면 상태 코드를 담은 `InvalidOperationException`을 던진다. 깨진 JSON과 빈 본문도 `InvalidOperationException`으로 바꾼다. 그래서 상태 코드 0(닿지 못함, 시간 초과)도 이미 같은 실패로 나간다.
- **`LoadPlayerDataUseCase.Execute` (VS-002):** `InvalidOperationException`을 잡으면 실패한 시도 수를 늘리고, 시도 번호와 이유를 `Debug.LogWarning`으로 남긴다. 그다음 마지막 실패면(`PlayerDataLoadRetryPolicy.IsFinalFailure`) 거짓을 돌려주고, 아니면 재시도를 알리고 기다린 뒤 다시 시도한다.
- **`UI_Login` (VS-003):** 유스케이스가 거짓을 돌려주면 바로 재시작 팝업을 켠다. 그래서 유스케이스가 거짓을 돌려주기 직전에 남긴 로그는 팝업이 뜨는 때와 같은 프레임이다.
- **VS-002·VS-003 검증의 관찰:** 계속 500이면 Console에 ServerApi 오류 4번과 경고 4번이 남았다. 이 VS에서 오류 0번 + 경고 3번 + 오류 1번으로 바뀌어야 한다.
- **확인하지 않은 사실 (T-021에서 확인):** `UnityWebRequest.timeout`을 넘기면 요청이 중단되고, UniTask의 기다림이 `UnityWebRequestException`을 던지며, 상태 코드는 0이 된다. Unity 문서로 알려진 동작이고 이 프로젝트에서는 아직 확인하지 않았다(ADR-002).

**변경 대상**

| 대상 | 종류 | 내용 |
| --- | --- | --- |
| [`Assets/01_Script/Core/Server/ServerApi.cs`](../../../Assets/01_Script/Core/Server/ServerApi.cs) | 수정 | `GetAsync(path)`에 대기 시간과 오류 로그 여부 선택 인자 추가 |
| [`Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs`](../../../Assets/01_Script/Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs) | 수정 | `/player` GET을 5초 제한·오류 로그 끔으로 부름 |
| [`Assets/01_Script/Outgame/PlayerData/2.UseCase/LoadPlayerDataUseCase.cs`](../../../Assets/01_Script/Outgame/PlayerData/2.UseCase/LoadPlayerDataUseCase.cs) | 수정 | 마지막 실패만 오류, 나머지는 경고. 취소된 로드의 실패는 남기지 않음 |

`UI_Login`, 프리팹, 씬, 재시도 정책, Practice 스크립트는 바꾸지 않는다. Unity Editor 작업은 없다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant UC as LoadPlayerDataUseCase
    participant R as ServerPlayerDataRepository
    participant API as ServerApi
    loop 최대 4번
        UC->>R: LoadAsync (PlayerDataManager 경유)
        R->>API: GetAsync("/player", 5초, 오류 로그 끔)
        API-->>R: 응답 또는 상태 코드 0 (닿지 못함·5초 초과), 오류 로그 없음
        R-->>UC: 성공 / InvalidOperationException
        alt 1~3번째 실패
            UC->>UC: 경고 1번, 재시도 대기
        else 4번째 실패
            UC->>UC: 오류 1번, false 반환 → UI_Login이 팝업
        end
    end
```

- **흐름 1 (공용 GET에 선택 인자):** 공용 GET 요청이 대기 시간(초)과 오류 로그 여부를 선택 인자로 받는다. 대기 시간이 0보다 크면 요청에 그 시간을 건다. 실패를 잡았을 때 오류 로그 여부가 거짓이면 오류를 남기지 않는다. 어느 경우든 상태 코드와 본문으로 응답을 돌려준다. 인자를 넘기지 않는 기존 호출은 기본값(제한 없음, 오류 남김)으로 지금과 같다. 매개변수 오버로드도 기본값으로 부르므로 그대로다.
- **흐름 2 (진행 데이터 로드의 호출):** 진행 데이터 저장소만 5초 제한·오류 로그 끔으로 부른다. 5초를 넘기면 상태 코드 0의 응답이 돌아오고, 저장소의 기존 "2xx가 아니면 실패" 처리가 그대로 실패 예외를 던진다. 시간 초과를 따로 처리하는 코드는 없다.
- **흐름 3 (로그 수준):** 유스케이스가 실패를 잡으면 먼저 로드가 취소되었는지 본다. 취소되었으면(로그인 화면이 사라졌거나 Play를 멈춤) 실패를 남기지 않고 취소로 빠져나간다. 아니면 실패 수를 센 뒤, 이번이 마지막 실패면 오류를, 아니면 경고를 남긴다. 그다음 처리(마지막이면 거짓 반환, 아니면 재시도 알림과 대기)는 그대로다. 공용 GET이 더 이상 오류를 남기지 않으므로, 진행 데이터 로드의 로그는 유스케이스의 경고·오류만 남는다.

ADR-002의 감수할 단점("오류 로그를 끈 호출은 호출 쪽이 직접 로그를 남겨야 한다")은 흐름 3의 유스케이스가 맡는다. 매 실패가 경고나 오류 중 하나로 반드시 남는다.

## 4. 단계별 구현 가이드

### 4.1 흐름 1: 공용 GET에 대기 시간과 오류 로그 여부를 더한다 (`ServerApi`)

**기존 선언 수정** (`ServerApi.cs`)

```csharp
// 기존: public static async UniTask<ServerResponse> GetAsync(string path)
public static async UniTask<ServerResponse> GetAsync(string path, int timeoutSeconds = 0, bool logError = true);
```

메서드 위 주석에 두 인자의 뜻을 한 줄씩 더한다. 대기 시간은 초 단위이고 0이면 제한이 없다. 오류 로그 여부가 거짓이면 실패를 오류로 남기지 않으며, 호출 쪽이 직접 남겨야 한다.

**처리 순서**

1. 주소로 GET 요청을 만든다. (기존)
2. **대기 시간이 0보다 크면 요청의 대기 시간으로 넣는다.** (추가)
3. 요청을 보내고 답을 기다린다. (기존)
4. 요청이 실패해 예외가 나면, **오류 로그 여부가 참일 때만** 실패를 오류로 남긴다. (수정)
5. 상태 코드와 본문으로 응답을 만들어 돌려준다. 닿지 못했거나 시간이 초과되면 상태 코드가 0이다. (기존)

`GetAsync(string path, Dictionary<string, string> parameters)` 오버로드는 고치지 않는다. 이 오버로드의 경로만 넘기는 호출은 새 선택 인자의 기본값으로 연결되어 동작이 그대로다. `PostAsync`도 고치지 않는다.

### 4.2 흐름 2: 진행 데이터 로드만 5초 제한·오류 로그 끔으로 부른다 (`ServerPlayerDataRepository`)

**새 선언** (`ServerPlayerDataRepository.cs`)

```csharp
// 진행 데이터 로드 한 번이 응답을 기다리는 최대 시간(초)
private const int LoadTimeoutSeconds = 5;
```

클래스 맨 위, 진행 데이터 필드 앞에 둔다.

**`LoadAsync` (기존, 1단계 수정)**

1. **서버에 저장한 진행 데이터를 읽는다. 응답은 5초까지만 기다리고, 실패해도 공용 GET이 오류를 남기지 않게 한다. 로그는 로드 유스케이스가 남긴다.** (수정, 주석도 이 뜻으로 바꾼다)
2. 성공 응답이 아니면 상태 코드를 담아 "진행 데이터를 불러오지 못했다"는 예외를 던진다. 시간 초과면 상태 코드가 0이다. (기존)
3. 이하 JSON 읽기와 빈 데이터 처리, 담기는 그대로다. (기존)

### 4.3 흐름 3: 마지막 실패만 오류로 남긴다 (`LoadPlayerDataUseCase`)

선언은 바뀌지 않는다. `Execute`의 실패 처리 단계만 바꾼다.

**`Execute` (기존, 2단계 수정)**

1. 아직 실패한 시도는 없다. (기존)
2. 반복:
   1. 진행 데이터를 한 번 불러온다. 성공하면 참을 돌려준다. (기존)
   2. 불러오기 실패 예외가 나면 **먼저 로드가 취소되었는지 보고, 취소되었으면 로그를 남기지 않고 취소 예외로 빠져나간다.** 아니면 실패한 시도 수를 하나 늘린다. **이번 실패가 마지막 실패면 몇 번째 시도가 왜 실패했는지 오류로 남기고, 아니면 같은 내용을 경고로 남긴다.** (수정)
   3. 마지막 실패면 거짓을 돌려준다. (기존)
   4. 몇 번째 재시도인지 알린다. (기존)
   5. 재시도 전 대기 시간만큼 실제 시간으로 기다린다. (기존)

마지막 실패인지는 정책에 묻는다. 2-2와 2-3이 같은 질문을 두 번 하게 되므로, 한 번 물어 지역 변수에 담아 두고 두 단계에서 쓴다. 이 지역 변수는 반복 안, 시도(try)보다 앞에서 선언한다. 실패 처리(catch) 안에서 선언하면 그 밖의 2-3에서 쓸 수 없어 컴파일 오류가 난다. 성공하면 바로 돌려주고 끝나므로, 2-3에 닿을 때는 늘 값이 들어 있다. 오류 문구에는 마지막 실패라는 것이 드러나게 한다(예: "진행 데이터 불러오기 4번째 시도 실패(마지막): …"). 유스케이스가 거짓을 돌려주면 로그인 화면이 같은 프레임에 팝업을 켜므로, 이 오류는 팝업이 뜰 때 남는다(AC-013).

2-2의 취소 확인은 구현 뒤 검증(T-10)에서 더했다. 에디터에서는 Play를 멈춰도 보낸 요청이 살아 있어서, 이번 VS의 5초 제한이 지나면 요청이 실패로 끝나고 실패 처리에 들어온다. 이때 취소를 보지 않으면 이미 사라진 화면의 로드인데도 "1번째 시도 실패" 경고가 남는다. 취소 여부는 유스케이스가 이미 받는 취소 토큰으로 보고, 빠져나갈 때는 재시도 대기가 취소될 때와 같은 취소 예외를 던진다. 로그인 화면은 이 예외를 이미 잡아 조용히 끝내므로(VS-002) 호출 쪽은 바꾸지 않는다.

### 4.4 마무리와 시간 초과 확인

- 바꾼 메서드 단계마다 한 줄씩 한국어 주석을 단다. 새 상수와 바뀐 인자에도 주석을 단다.
- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 통과시킨다.
- Console에 컴파일 오류가 없는지 본다.
- `4.Domain`은 바뀌지 않지만, 회귀 확인으로 EditMode 테스트를 모두 돌려 통과를 확인한다.
- 시간 초과의 실제 동작(T-021)은 5장 T-1과 T-1b로 먼저 확인한다. T-1은 진행 데이터 로드 전체 흐름에서, T-1b는 오류 로그를 켠 공용 GET으로 예외 경로를 탔는지까지 본다. 예상과 다르면(상태 코드가 0이 아니거나 예외가 나지 않음) 나머지 시나리오 전에 사용자에게 알린다.

## 5. 검증 기준 및 테스트 시나리오

이 VS는 `4.Domain`과 명세 코드를 바꾸지 않으므로 새 EditMode 테스트는 없다. 기존 EditMode 테스트가 모두 통과해야 한다(T-9).

### Play 모드 (1080×2400)

VS-002·VS-003 때 쓴 환경을 그대로 쓴다. 진짜 서버를 8001 포트에, 8000 포트의 로컬 프록시가 `/player` GET만 조작한다. `hang` 모드는 `/player` GET을 20초 붙잡아 둔다(연결은 받고 답하지 않는 상대). 서버 코드와 프록시 코드는 이 설계의 변경 대상이 아니다. Console의 로그 수는 Play 중 eval로 세고, 요청 시각은 프록시 로그로 본다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 관련 |
| --- | --- | --- | --- | --- |
| T-1 | 프록시 `hang`, 가입된 계정 | 로그인 | 첫 `/player` 요청이 약 5초 뒤 상태 코드 0으로 끝나 첫 실패 경고가 남는다. 경고의 이유에 상태 코드 0이 보인다. | T-021, FR-012, EC-010 |
| T-1b | 프록시 `hang`, Play 중 | eval로 공용 GET에 `/player`를 대기 시간 5초, 오류 로그는 기본값(켬)으로 부르고 결과를 기다린다 | 약 5초 뒤 "서버 요청에 실패했습니다: /player, Request timeout" 오류가 남고, 돌아온 응답의 상태 코드가 0이다. 시간 초과가 예외 경로로 와서 상태 코드 0의 응답이 된다는 것을 확인한다. | T-021, ADR-002 |
| T-2 | T-1에 이어서 | 끝까지 기다린다 | `/player` 요청이 약 0, 6, 13, 22초에 나가고(프록시 로그), 약 27초에 재시작 팝업이 뜬다. Console의 경고·오류 등급 로그는 경고 3번과 오류 1번만 있고, ServerApi 오류는 없다. 일반 로그("로그인 성공!" 등)는 셈에 넣지 않는다. | AC-012, AC-013 |
| T-3 | 프록시 `fail500` | 로그인하고 팝업까지 기다린다 | 약 7초에 팝업이 뜬다. Console의 경고·오류 등급 로그는 경고 3번과 오류 1번(마지막 실패, 팝업과 같은 때)만 있다. ServerApi의 "서버 요청에 실패했습니다" 오류는 없다. | AC-013, FR-013 |
| T-4 | 프록시 `fail-once` | 로그인 | GameScene이 열린다. 진행 데이터 로드 관련 경고·오류 등급 로그는 경고 1번뿐이고 오류는 없다. | AC-013 |
| T-5 | 프록시 `badjson` | 로그인하고 팝업까지 기다린다 | 팝업이 뜬다. Console의 경고·오류 등급 로그는 "읽지 못했다"는 이유의 경고 3번과 오류 1번만 있다. | AC-013, AC-015 |
| T-6 | 프록시 `pass` | 로그인 | 재시도 글 없이 GameScene이 열린다. 진행 데이터 로드 관련 경고·오류가 없다. | AC-003 회귀 |
| T-7 | 8000 포트에 아무것도 없음(서버 꺼짐), Play 중 | eval로 공용 GET을 기존 방식대로 부른다: 매개변수를 붙인 `/add` 요청과 출석 보상표(`/tables/attendance_reward`) 요청 | 두 요청 모두 지금처럼 "서버 요청에 실패했습니다" 오류가 남는다. 서버가 꺼져 있으면 연결이 바로 거부되므로 대기 시간 제한 여부는 여기서 관찰할 수 없다. 기존 호출에 대기 시간 제한이 걸리지 않는 것(기본값 0)은 코드로 확인한다. | AC-014, NFR-004 |
| T-8 | 서버·프록시 `pass` | `ServerAuthSpec` AC-001~AC-004를 다시 돈다: 새 이메일로 로그인, 같은 계정 재로그인, 틀린 비밀번호, 서버를 끄고 로그인 | 새 이메일과 재로그인은 GameScene이 열리고 빨간 오류가 없다. 틀린 비밀번호는 "이메일 또는 비밀번호가 맞지 않습니다."가 나오고 오류가 없다. 서버 꺼짐은 "서버에 연결할 수 없습니다."가 나온다. | AC-014 |
| T-9 | 구현 완료 | Lint, Console, EditMode 테스트 전체 | Lint 통과, 컴파일 오류 없음, 기존 EditMode 테스트 모두 통과 | AC-011, CLAUDE.md |
| T-10 | 프록시 `hang` | 로그인하고 첫 요청을 기다리는 중(5초 안)에 Play를 멈춘다. 멈춘 뒤 20초 넘게 기다린 다음 Console과 프록시 기록을 본다. | 기다리는 동안과 그 뒤에도 Console에 예외(`MissingReferenceException` 등)와 새 경고·오류가 없다. 프록시에 `/player` 요청이 더 오지 않는다. 이번 VS부터 요청에 5초 제한이 걸리므로, 멈춘 뒤 5초가 지나 요청이 끝나도 뒤 처리가 이어지지 않는지 본다. | EC-005 회귀 |
