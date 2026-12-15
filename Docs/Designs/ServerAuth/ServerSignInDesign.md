# 서버 계정으로 가입·로그인하고 실패 이유를 안내한다 설계 (VS-001)

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드)
- **근거 문서:** `Docs/Tasks/ServerAuthTasks.md` VS-001(T-001~T-007), `Docs/Specs/ServerAuthSpec.md`, `Docs/ADR/ServerAuth/002-ServerAuthFailReasons.md`, `Docs/ADR/ServerAuth/001-ExpectedStatusLogging.md`(제외 범위 근거)
- **승인:** 2026-12-15
- **다음 설계:** VS-002 (예상된 인증 실패의 Console 오류 없애기). VS-001 구현이 끝난 뒤 실제 코드를 기준으로 작성한다.

## 1. 기능 개요 및 요구사항

로그인 버튼의 가입·로그인을 기기 저장(`LocalAuthService`)이 아니라 게임 서버(`capybara-server`)가 판정하게 바꾼다. 버튼 한 번으로 처음 쓰는 이메일은 가입하고, 이미 가입한 이메일은 로그인하는 흐름은 그대로다.

- **시작 조건:** 로그인 화면에서 형식이 맞는 이메일과 비밀번호를 넣고 로그인 버튼을 누른다.
- **정상 동작:**
  - 서버가 가입 요청에 2xx로 답하면 가입과 로그인이 함께 끝나고 GameScene으로 간다(FR-002).
  - 가입 요청에 400이 오면 이미 가입된 이메일로 보고 로그인을 요청한다(FR-003).
  - 로그인 요청에 2xx가 오면 GameScene으로 간다(FR-004).
- **실패 안내:**
  - 로그인 401이면 "이메일 또는 비밀번호가 맞지 않습니다."(FR-005, FR-007)
  - 서버에 닿지 못했거나(상태 코드 0) 그 밖의 코드면 "서버에 연결할 수 없습니다."(FR-006, FR-007)
  - 실패하면 로그인 버튼이 다시 켜진다. 이것은 기존 `UI_Login`의 동작이다.
- **종료 조건:** GameScene 로딩이 시작되거나, 안내 글이 나오고 버튼이 다시 켜진다.
- **제약:**
  - 서버 요청은 `ServerApi`로만 보낸다.
  - `LocalAuthService.cs`는 지우지 않는다(FR-009).
- **제외 범위:**
  - 400·401 때 생기는 Console 오류 로그 정리(VS-002, ADR-001)
  - 응답 대기 시간 제한(Spec Open Question)
  - 로그아웃의 서버 연동, 로그인 상태 유지

## 2. 기존 코드 분석 및 변경 범위

**확인한 사실**

- **비동기 경로:** `UI_Login.OnLoginButtonClicked` → `LogInOrRegisterUseCase.Execute` → `AccountManager.SignUp`·`SignIn` → `IAuthService.SignUp`·`SignIn`이 모두 `UniTask<AuthResult>`를 기다리는 형태다(커밋 `42f1821`).
  - 이 경로에서 이미 되는 것: UseCase는 `EmailAlreadyExists`이면 로그인으로 넘어간다. `AccountManager`는 성공하면 계정의 이메일을 들고 있는다.
  - `UI_Login`이 하는 일: 기다리는 동안 버튼을 잠그고, 실패하면 버튼을 다시 켜고 `GetFailMessage`로 안내 글을 고른다.
- **`AccountManager.OnAwake`:** 인증 서비스를 `new LocalAuthService()`로 직접 만든다. 씬이나 Inspector로 연결하지 않는다.
- **`ServerApi.PostAsync(string path, string json)`:** JSON을 POST로 보내고 `ServerResponse`(상태 코드, 본문)를 돌려준다.
  - 2xx가 아니면 `UnityWebRequestException`을 잡아 `Debug.LogError`를 남기고, 그래도 응답은 돌려준다.
  - 서버에 닿지 못하면 상태 코드가 0이다.
- **`Network/AccountRequest`:** `[Serializable]`이고 public 필드 `email`, `password`와 생성자 `AccountRequest(string email, string password)`가 있다. `JsonUtility`는 필드 이름을 그대로 JSON 키로 쓰기 때문에 서버 키에 맞춰 이렇게 되어 있다.
- **`Account`:** 생성자가 빈 값, 이메일 형식 위반, 비밀번호 규칙 위반에 예외를 던진다. 그래서 만들어진 계정은 언제나 이메일과 비밀번호가 유효하다.
- **`AuthResult`:** `Success()`와 `Fail(AuthFailReason)`로만 만든다. `Fail`은 enum에 정의된 값만 받는다.
- **서버 API:**
  - `POST /auth/register`: 성공 200, 이미 있는 이메일 400
  - `POST /auth/login`: 성공 200, 없는 이메일과 틀린 비밀번호 모두 401
  - 요청 본문은 `{"email", "password"}`다.
- **테스트:** `Assets/01_Script/Tests` 아래에 asmdef가 없다. 그래서 테스트는 `Assembly-CSharp-Editor`에서 돌고, 게임 코드의 public 멤버를 바로 부를 수 있다.

**생성·수정 파일**

| 파일 | 변경 |
| --- | --- |
| [`Assets/01_Script/Outgame/Auth/4.Domain/AuthFailReason.cs`](../../../Assets/01_Script/Outgame/Auth/4.Domain/AuthFailReason.cs) | 값 2개 추가 |
| [`Assets/01_Script/Outgame/Auth/5.Repository/ServerAuthService.cs`](../../../Assets/01_Script/Outgame/Auth/5.Repository/ServerAuthService.cs) | 새로 만듦 |
| [`Assets/01_Script/Outgame/Account/3.Manager/AccountManager.cs`](../../../Assets/01_Script/Outgame/Account/3.Manager/AccountManager.cs) | 만드는 서비스 교체 |
| [`Assets/01_Script/UI/Login/UI_Login.cs`](../../../Assets/01_Script/UI/Login/UI_Login.cs) | 안내 글 case 2개 추가 |
| [`Assets/01_Script/Tests/Editor/Auth/ServerAuthServiceTests.cs`](../../../Assets/01_Script/Tests/Editor/Auth/ServerAuthServiceTests.cs) | 새로 만듦 |

**고치지 않는 것:** `IAuthService`, `LocalAuthService`, `LogInOrRegisterUseCase`, `ServerApi`, `AccountRequest`, 씬과 프리팹

**영향:** 게임의 인증이 서버에 의존하게 된다. 그래서 Play로 확인하려면 서버를 켜야 한다. 이 슬라이스까지 끝난 상태에서는 기존 계정으로 로그인할 때(가입 400)와 비밀번호가 틀릴 때(로그인 401) `ServerApi`가 Console에 오류를 남긴다. VS-002에서 없앤다.

## 3. 전체 실행 흐름 및 설계 구조

흐름은 네 구간이다.

1. **준비:** `LoginScene`이 시작되면 `AccountManager`가 초기화되면서 서버 인증 서비스를 만든다.
2. **요청:** 로그인 버튼을 누르면 UseCase가 계정을 만들어 가입을 요청한다. 서버 인증 서비스는 계정을 JSON 본문으로 바꿔 가입 주소로 POST하고 답을 기다린다.
3. **해석:** 서버 인증 서비스가 답의 상태 코드를 인증 결과로 바꾼다.
   - "이미 가입된 이메일"이면 UseCase가 같은 계정으로 로그인을 요청하고, 2~3구간이 로그인 주소로 한 번 더 돈다.
4. **표시:** `UI_Login`이 결과를 받는다. 성공하면 GameScene을 불러오고, 실패하면 실패 이유에 맞는 안내 글을 보여 준다.

상태 소유권은 기존과 같다. 로그인한 이메일은 `AccountManager`가, 버튼 잠금과 안내 글은 `UI_Login`이 가진다. 서버 인증 서비스는 상태를 갖지 않는다. 요청을 보내고 상태 코드를 해석하는 일만 한다.

상태 코드 해석은 정적 메서드로 따로 둔다. 서버 없이 EditMode 테스트로 확인하기 위해서다.

```mermaid
sequenceDiagram
    participant UI as UI_Login
    participant UC as LogInOrRegisterUseCase
    participant AM as AccountManager
    participant SA as ServerAuthService
    participant API as ServerApi
    UI->>UC: Execute
    UC->>AM: SignUp
    AM->>SA: SignUp
    SA->>API: PostAsync(/auth/register)
    API-->>SA: ServerResponse
    SA-->>AM: ToSignUpResult 결과
    AM-->>UC: AuthResult
    alt EmailAlreadyExists
        UC->>AM: SignIn
        AM->>SA: SignIn
        SA->>API: PostAsync(/auth/login)
        API-->>SA: ServerResponse
        SA-->>AM: ToSignInResult 결과
        AM-->>UC: AuthResult
    end
    UC-->>UI: AuthResult
    UI->>UI: 성공 → GameScene / 실패 → GetFailMessage
```

## 4. 단계별 구현 가이드

### 4.1 선행 준비: 실패 이유 두 개 추가 (T-001)

서비스와 안내 글이 새 실패 이유를 쓰므로 가장 먼저 추가한다. 기존 세 값은 `LocalAuthService`가 쓰므로 그대로 두고, 뒤에 이어 붙인다.

```csharp
// AuthFailReason.cs (기존 enum에 추가)
public enum AuthFailReason
{
    EmailAlreadyExists,  // 기존
    AccountNotFound,     // 기존
    WrongPassword,       // 기존

    // 이메일 또는 비밀번호가 맞지 않는다. 서버는 둘을 가리지 않는다.
    InvalidCredentials,

    // 서버에 닿지 못했거나 예상하지 못한 답을 받았다.
    ServerUnreachable,
}
```

### 4.2 준비 구간: 서버 인증 서비스 만들고 매니저에 끼우기 (T-002 일부, T-003)

`ServerAuthService`는 `IAuthService`를 구현하는 일반 클래스다. 아래 선언 전체를 이 단계에서 만들고, 각 메서드의 처리는 4.3과 4.4에서 흐름 순서대로 채운다. 이 단계에서는 본문을 비워 둔 상태로 시작하므로, 4.4까지 마치기 전에는 컴파일되지 않는다.

```csharp
// ServerAuthService.cs (새 파일, Outgame/Auth/5.Repository)
using Cysharp.Threading.Tasks;
using UnityEngine;

// 게임 서버의 가입·로그인 API로 계정을 확인하는 인증 서비스.
public class ServerAuthService : IAuthService
{
    private const string RegisterPath = "/auth/register";
    private const string LoginPath = "/auth/login";

    public async UniTask<AuthResult> SignUp(Account account);
    public async UniTask<AuthResult> SignIn(Account account);
    public void SignOut();

    public static AuthResult ToSignUpResult(long statusCode);
    public static AuthResult ToSignInResult(long statusCode);

    private static string ToRequestJson(Account account);
}
```

```csharp
public void SignOut();
```

1. 아무것도 하지 않는다. 로그아웃은 서버와 연동하지 않고(Spec Out of Scope), 로그인 상태를 서버나 기기에 따로 두지 않으므로 지울 것이 없다는 주석 한 줄만 둔다.

**계정 null 검사는 하지 않는다.** Tasks T-002에는 null이면 `ArgumentNullException`을 던지라고 적혀 있지만, 사용자 승인(2026-12-15)으로 빼기로 했다. 이유는 다음과 같다.

- 이 서비스에 계정을 넘기는 곳은 UseCase 하나다.
- UseCase는 항상 생성자로 계정을 만들어 넘기고, 생성자는 잘못된 값에 이미 예외를 던진다.
- 그래서 null이 들어올 경로가 없다.

`AccountManager.OnAwake`에서 인증 서비스를 만드는 줄만 바꾼다. 처리 순서는 이렇게 된다.

1. 씬이 바뀌어도 파괴되지 않게 한다. (기존)
2. 인증 서비스로 **서버 인증 서비스**를 만든다. (변경. 기기 저장 서비스를 만들던 자리)

필드 선언(`private IAuthService _authService;`)은 그대로다. 씬과 Inspector 작업은 없다.

### 4.3 요청 구간: 계정을 JSON으로 보내고 답 기다리기 (T-002)

```csharp
private static string ToRequestJson(Account account);
```

1. 계정의 이메일과 비밀번호를 담은 서버 요청 본문 객체를 만든다.
2. 본문을 Unity 기본 JSON 변환기로 JSON 글자로 바꿔 돌려준다.

```csharp
public async UniTask<AuthResult> SignUp(Account account);
```

1. 계정을 JSON 본문으로 바꾼다(`ToRequestJson`).
2. 기존 공용 POST 요청으로 가입 주소에 본문을 보내고 서버의 답을 기다린다.
3. 답의 상태 코드를 가입 결과로 바꿔 돌려준다(`ToSignUpResult`).

```csharp
public async UniTask<AuthResult> SignIn(Account account);
```

1. 계정을 JSON 본문으로 바꾼다(`ToRequestJson`).
2. 기존 공용 POST 요청으로 로그인 주소에 본문을 보내고 서버의 답을 기다린다.
3. 답의 상태 코드를 로그인 결과로 바꿔 돌려준다(`ToSignInResult`).

응답 본문은 읽지 않는다. 로그인한 이메일은 지금처럼 `AccountManager`가 넘긴 계정에서 가져온다. 서버에 닿지 못한 경우에도 공용 POST 요청은 예외를 밖으로 던지지 않고 상태 코드 0을 돌려준다. 그래서 이 단계에는 따로 예외 처리를 두지 않는다.

### 4.4 해석 구간: 상태 코드를 인증 결과로 바꾸기 (T-002)

```csharp
public static AuthResult ToSignUpResult(long statusCode);
```

1. 상태 코드가 200번대면 성공 결과를 돌려준다.
2. 400이면 "이미 가입된 이메일" 실패를 돌려준다.
3. 그 밖의 코드(서버에 닿지 못한 0 포함)면 "서버 연결 실패"를 돌려준다.

```csharp
public static AuthResult ToSignInResult(long statusCode);
```

1. 상태 코드가 200번대면 성공 결과를 돌려준다.
2. 401이면 "이메일 또는 비밀번호 불일치" 실패를 돌려준다.
3. 그 밖의 코드(서버에 닿지 못한 0 포함)면 "서버 연결 실패"를 돌려준다.

400과 401 같은 상태 코드 숫자는 각 메서드 안에서만 쓰인다. 그래서 의미가 드러나는 이름의 private const로 둘지는 구현할 때 정해도 된다. 2xx 판정 기준은 `ServerResponse.IsSuccess`와 같은 범위(200 이상 300 미만)로 맞춘다.

이 구간이 끝나면 UseCase와 `AccountManager`가 기존 방식대로 결과를 이어 받는다. "이미 가입된 이메일"이면 로그인으로 넘어가고, 성공하면 이메일을 들고 있는다. 이 부분은 바꿀 것이 없다.

### 4.5 표시 구간: 새 실패 이유의 안내 글 (T-004)

```csharp
private static string GetFailMessage(AuthFailReason? reason); // 기존 메서드, case 추가
```

실패 이유마다 안내 글을 고르는 기존 분기에 두 경우를 더한다.

- 이메일 또는 비밀번호 불일치 → "이메일 또는 비밀번호가 맞지 않습니다."
- 서버 연결 실패 → "서버에 연결할 수 없습니다."

나머지 분기와 기본 문구("로그인에 실패했습니다.")는 그대로 둔다. 버튼을 다시 켜고 안내 글을 넣는 흐름은 기존 로그인 버튼 처리 메서드가 이미 하고 있다. 안내 글을 보여 주는 `_messageText`는 이미 씬에 연결되어 있다. 문구가 길어져도 한 줄 또는 두 줄 안에 들어오는지 세로 화면(1080×2400)에서 Play로 확인한다.

### 4.6 테스트와 마무리 (T-005, T-006)

`Assets/01_Script/Tests/Editor/Auth/ServerAuthServiceTests.cs`를 만든다. 서버를 부르지 않고 두 정적 해석 메서드만 확인한다. 시나리오는 5장의 E-1, E-2다. 메서드 이름은 기존 테스트(`EmailSpecificationTests`)처럼 한국어 문장형으로 쓰고, 같은 결과를 내는 상태 코드 여러 개는 `TestCase`로 묶는다.

```csharp
using NUnit.Framework;

// 서버 인증 서비스가 상태 코드를 가입·로그인 결과로 바꾸는 규칙을 확인하는 테스트.
public class ServerAuthServiceTests
{
    [Test]
    public void 가입에_200이_오면_성공이다();

    [Test]
    public void 가입에_400이_오면_이미_가입된_이메일이다();

    [TestCase(0), TestCase(401), TestCase(422), TestCase(500)]
    public void 가입에_그_밖의_코드가_오면_서버_연결_실패다(long statusCode);

    [Test]
    public void 로그인에_200이_오면_성공이다();

    [Test]
    public void 로그인에_401이_오면_이메일_또는_비밀번호_불일치다();

    [TestCase(0), TestCase(400), TestCase(422), TestCase(500)]
    public void 로그인에_그_밖의_코드가_오면_서버_연결_실패다(long statusCode);
}
```

각 테스트는 같은 순서로 진행한다.

1. 정해진 상태 코드로 가입 결과 해석(`ServerAuthService.ToSignUpResult`)이나 로그인 결과 해석(`ServerAuthService.ToSignInResult`)을 부른다.
2. 성공을 기대하면 결과가 성공인지 확인한다. 실패를 기대하면 결과가 실패이고 실패 이유가 기대한 값인지 확인한다.

구현 후 다음을 지킨다.

- 새 클래스 위에 한 줄, 메서드 안 단계마다 한 줄씩 한국어 주석을 단다.
- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`이 통과해야 한다.
- Console에 컴파일 오류가 없어야 한다.
- `4.Domain`(`AuthFailReason`)을 바꿨으므로 EditMode 테스트 전체가 통과해야 완료다. 실패하면 테스트를 고치지 말고 어떤 테스트가 왜 실패했는지 알린다.

## 5. 검증 기준 및 테스트 시나리오

### EditMode 테스트 (`Assets/01_Script/Tests/Editor/Auth`)

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| E-1 | 없음 | 가입 결과 해석에 200, 400, 0, 401, 422, 500을 넣는다 | 200 → 성공, 400 → `EmailAlreadyExists`, 나머지 → `ServerUnreachable` |
| E-2 | 없음 | 로그인 결과 해석에 200, 401, 0, 400, 422, 500을 넣는다 | 200 → 성공, 401 → `InvalidCredentials`, 나머지 → `ServerUnreachable` |
| E-3 | 없음 | Test Runner의 EditMode 테스트 전체를 돌린다(GameAtlas 테스트 포함) | 모두 통과 |

### Play 모드 확인 (`LoginScene`에서 시작, 세로 화면)

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| P-1 (AC-001) | 서버 켬, 서버에 없는 이메일 | 형식이 맞는 이메일과 비밀번호로 로그인한다. 다시 Play해서 같은 이메일에 **다른 비밀번호**로 로그인한다 | 첫 시도: "로그인 성공!" 뒤 GameScene이 열린다. 두 번째 시도: "이메일 또는 비밀번호가 맞지 않습니다."가 나오고, Console에 `/auth/register` 400 오류가 남는다(서버에 계정이 생겼다는 증거) |
| P-2 | P-1 뒤, 같은 계정 | 같은 이메일과 비밀번호로 다시 로그인 | GameScene이 열린다. 가입 400 오류 로그는 이 단계에서 정상이다 |
| P-3 (AC-003 안내 부분) | 서버 켬, 가입한 이메일 | 틀린 비밀번호로 로그인 | "이메일 또는 비밀번호가 맞지 않습니다."가 세로 화면에서 잘리지 않고 보이며, 버튼이 다시 눌리고, 씬은 바뀌지 않는다. Console의 가입 400과 로그인 401 오류는 이 단계에서 정상이다(VS-002에서 없앰) |
| P-4 (AC-004) | 서버 끔 | 로그인 | "서버에 연결할 수 없습니다."가 세로 화면에서 잘리지 않고 보이며, 버튼이 다시 눌리고, 씬은 바뀌지 않는다. Console의 연결 실패 오류는 정상이다(이 오류는 VS-002 뒤에도 남는다) |
| P-5 (AC-005) | 서비스를 바꾸기(4.2) **전에** 기기 저장으로 가입해 둔 이메일이 있다(PlayerPrefs에 `Auth_<이메일>` 키가 있음). 서버는 재시작해서 계정이 비어 있다 | 그 이메일에 기기에 저장한 것과 **다른 비밀번호**로 로그인 | GameScene이 열린다. 기기 저장을 썼다면 "비밀번호가 맞지 않습니다."가 나왔을 것이므로, 서버 경로로 새로 가입됐다는 증거가 된다 |
| P-6 (AC-006) | 구현 후 | 프로젝트를 확인 | `LocalAuthService.cs`가 남아 있고 Console에 컴파일 오류가 없다 |
| P-7 (NFR-001, EC-005) | 서버 켬 | 로그인 버튼을 누른 직후 화면을 보고, 버튼을 다시 눌러 본다 | 답을 기다리는 동안에도 화면이 멈추지 않는다. 버튼이 꺼져 있어 다시 눌리지 않고, 서버 터미널(uvicorn 로그)에 요청이 버튼 한 번만큼만 찍힌다 |
