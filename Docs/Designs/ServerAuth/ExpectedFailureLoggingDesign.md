# 예상된 인증 실패에서 Console 오류를 남기지 않는다 설계 (VS-002)

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드)
- **근거 문서:** `Docs/Tasks/ServerAuthTasks.md` VS-002(T-008~T-011), `Docs/Specs/ServerAuthSpec.md`, `Docs/ADR/ServerAuth/001-ExpectedStatusLogging.md`
- **승인:** 2026-12-15
- **선행 설계:** [VS-001 서버 계정으로 가입·로그인](ServerSignInDesign.md). 이 문서는 VS-001에서 만든 `ServerAuthService`(커밋 `a4c2aac`)를 기준으로 한다.

## 1. 기능 개요 및 요구사항

로그인 버튼은 먼저 가입을 요청하고, 이미 가입된 이메일이면 로그인을 요청한다. 그래서 기존 사용자는 로그인할 때마다 가입 400을 받고, 비밀번호가 틀리면 로그인 401도 받는다. 둘 다 정상 흐름이지만, 지금은 공용 POST 요청이 이것을 Console 오류로 남긴다. 이 슬라이스에서는 이 두 응답의 오류 로그를 없애고, 다른 실패 알림은 그대로 둔다.

- **정상 동작:**
  - 기존 계정 로그인과 틀린 비밀번호에서 Console에 빨간 오류가 남지 않는다(FR-008, AC-002, AC-003).
  - 화면 안내와 결과는 VS-001과 같다.
- **유지할 동작 (NFR-002, AC-007):**
  - 서버에 닿지 못한 요청은 인증이든 계산·보상표 요청이든 지금처럼 오류를 남긴다.
  - 정상 결과 코드를 넘기지 않은 요청은 4xx·5xx를 받으면 지금처럼 오류를 남긴다.
- **제약:**
  - 공용 GET 요청(`GetAsync`)은 바꾸지 않는다(ADR-001).
  - 인자를 넘기지 않는 기존 호출은 고치지 않고 그대로 컴파일되어야 한다.
- **제외 범위:**
  - 응답 대기 시간 제한(Spec Open Question)
  - 로그 문구 변경
  - GET 요청의 정상 결과 코드

## 2. 기존 코드 분석 및 변경 범위

**확인한 사실**

- **`ServerApi.PostAsync(string path, string json)`:**
  1. 주소에 JSON POST 요청을 보내고 답을 기다린다.
  2. 2xx가 아니거나 서버에 닿지 못하면 `UnityWebRequestException`이 나고, 이를 잡아 `Debug.LogError($"서버 요청에 실패했습니다: {path}, {exception.Error}")`를 남긴다.
  3. 그 뒤 `ServerResponse(request.responseCode, request.downloadHandler.text)`를 돌려준다. 서버에 닿지 못하면 상태 코드가 0이다.
- **`PostAsync`를 부르는 곳:** `ServerAuthService.SignUp`·`SignIn`과 37장 연습용 `Network/AccountRequestTest` 하나다. GameAtlas의 `PostAsync`는 다른 클래스(`IgdbClient`)라서 관계없다.
- **GET 요청:** 계산과 출석 보상표 요청(`Practice/CalcRequestPractice`, `Practice/ServerApiPractice`)은 모두 `GetAsync`를 쓴다.
- **`ServerAuthService`(VS-001):**
  - 두 해석 메서드가 switch로 200번대를 성공으로 본다. 가입은 `400`, 로그인은 `401`을 숫자 그대로 실패 이유로 바꾼다.
  - `SignUp`·`SignIn`은 공용 POST 요청을 경로와 JSON 두 인자로만 부른다.

**생성·수정 파일**

| 파일 | 변경 |
| --- | --- |
| [`Assets/01_Script/Core/Server/ServerApi.cs`](../../../Assets/01_Script/Core/Server/ServerApi.cs) | `PostAsync`에 정상 결과 코드 선택 인자 추가, 오류 로그 조건 변경 |
| [`Assets/01_Script/Outgame/Auth/5.Repository/ServerAuthService.cs`](../../../Assets/01_Script/Outgame/Auth/5.Repository/ServerAuthService.cs) | 상태 코드 상수 2개 추가, 요청에 정상 결과 코드 넘기기, 해석 switch를 상수로 바꾸기 |

**고치지 않는 것:** `ServerApi.GetAsync`, `ServerResponse`, `AccountRequestTest`, `UI_Login`, UseCase, `AccountManager`, 테스트 파일, 씬

**영향:** `PostAsync`의 시그니처가 늘어난다. 선택 인자(`params`)라서 기존 호출은 그대로 컴파일된다. `ServerAuthService`의 해석 결과는 바뀌지 않는다. 숫자를 같은 값의 상수로 바꿀 뿐이다. 그래서 VS-001의 EditMode 테스트가 그대로 통과해야 한다.

## 3. 전체 실행 흐름 및 설계 구조

흐름은 VS-001과 같고, 요청 구간에 "정상 결과 코드"가 하나 더 실려 간다.

1. **요청:** 서버 인증 서비스가 가입 요청을 보낼 때 "이미 가입된 이메일" 코드를, 로그인 요청을 보낼 때 "이메일 또는 비밀번호 불일치" 코드를 정상 결과 코드로 함께 넘긴다.
2. **오류 판정:** 공용 POST 요청은 답을 기다린 뒤 요청이 실패했을 때만 판정한다. 응답 코드가 넘겨받은 정상 결과 코드 안에 있으면 로그를 남기지 않는다. 없으면 지금처럼 오류를 남긴다. 어느 경우든 상태 코드와 본문을 돌려준다.
3. **해석:** 서버 인증 서비스가 상태 코드를 결과로 바꾼다. 요청 때 넘긴 것과 **같은 상수**로 판정한다.

상태 코드 상수는 `ServerAuthService`가 가진다. 같은 숫자가 두 가지 역할을 하기 때문이다.

- "이 코드는 오류가 아니다"(요청에 넘기는 값)
- "이 코드는 이 실패 이유다"(해석 기준)

한쪽만 바꾸면 해석은 실패 이유를 내는데 로그는 오류로 남는 식으로 어긋난다. 상수 하나를 두 곳에서 같이 쓰면 이 어긋남이 생기지 않는다.

`ServerApi`는 어떤 코드가 정상인지 알지 못한다. 넘겨받은 목록만 본다. 무엇이 "예상된 결과"인지는 API를 쓰는 쪽만 알 수 있기 때문이다(ADR-001).

```mermaid
sequenceDiagram
    participant SA as ServerAuthService
    participant API as ServerApi.PostAsync
    SA->>API: 가입 경로, JSON, 정상 결과 코드 400
    API->>API: 보내고 기다림
    alt 요청 실패, 응답 코드가 정상 결과 코드 안에 있음
        API->>API: 로그 생략
    else 요청 실패, 그 밖(0 포함)
        API->>API: Debug.LogError
    end
    API-->>SA: ServerResponse
    SA->>SA: ToSignUpResult (같은 상수로 판정)
```

## 4. 단계별 구현 가이드

**선행 준비:** 4.1에서 요청에 정상 결과 코드를 넘기려면, 공용 POST 요청이 그 인자를 받아야 컴파일된다. 그래서 4.2의 `PostAsync` 시그니처 변경(선언 한 줄)을 먼저 해 둔다. Tasks의 작업 순서(T-008 → T-009)와도 같다. 본문은 3장의 흐름 순서(요청 → 오류 판정 → 해석)를 따른다.

### 4.1 요청 구간: 서버 인증 서비스가 정상 결과 코드 넘기기 (T-009)

`ServerAuthService`에 상태 코드 상수 두 개를 추가한다. 기존 경로 상수 아래에 둔다.

```csharp
// ServerAuthService.cs (기존 클래스에 추가)
private const long EmailAlreadyExistsStatusCode = 400;
private const long InvalidCredentialsStatusCode = 401;
```

`SignUp`과 `SignIn`의 선언은 바뀌지 않는다. 바뀌는 것은 요청 단계에서 넘기는 인자다.

```csharp
public async UniTask<AuthResult> SignUp(Account account); // 기존
```

1. 계정을 JSON 본문으로 바꾼다. (기존)
2. 가입 주소에 본문을 보내되, **"이미 가입된 이메일" 상태 코드를 정상 결과 코드로 함께 넘기고** 답을 기다린다(`ServerApi.PostAsync`). (변경)
3. 답의 상태 코드를 가입 결과로 바꿔 돌려준다(`ToSignUpResult`). (기존)

```csharp
public async UniTask<AuthResult> SignIn(Account account); // 기존
```

1. 계정을 JSON 본문으로 바꾼다. (기존)
2. 로그인 주소에 본문을 보내되, **"이메일 또는 비밀번호 불일치" 상태 코드를 정상 결과 코드로 함께 넘기고** 답을 기다린다(`ServerApi.PostAsync`). (변경)
3. 답의 상태 코드를 로그인 결과로 바꿔 돌려준다(`ToSignInResult`). (기존)

### 4.2 오류 판정 구간: 공용 POST 요청에 정상 결과 코드 받기 (T-008)

`ServerApi.PostAsync`의 선언에 인자 하나를 더한다. 이름과 반환형은 그대로다.

```csharp
// ServerApi.cs (기존 메서드 수정)
public static async UniTask<ServerResponse> PostAsync(string path, string json, params long[] expectedStatusCodes);
```

`params`로 받기 때문에 인자를 넘기지 않으면 빈 배열이 된다. 그러면 오류 판정이 지금과 똑같다. 처리 순서는 다음과 같다.

1. 기본 주소에 경로를 붙여 요청 주소를 만든다. (기존)
2. 요청 주소로 JSON POST 요청을 만든다. 요청은 메서드가 끝나면 해제된다. (기존)
3. 요청을 보내고 답을 기다린다. (기존)
4. 요청이 실패해 예외가 나면, 응답 상태 코드가 정상 결과 코드 안에 있는지 확인한다.
   - **있으면** 로그를 남기지 않는다.
   - **없으면** 지금과 같은 문구로 오류 로그를 남긴다. 서버에 닿지 못한 경우(상태 코드 0)는 부르는 쪽이 0을 넘기지 않으므로 항상 여기로 온다.
5. 상태 코드와 본문을 담은 응답을 돌려준다. (기존)

정상 결과 코드에 null이 들어오는 경우는 따로 처리하지 않는다. `params`로 부르면 빈 배열이 보장되고, 지금 부르는 곳 중 null을 직접 넘기는 곳이 없다. 배열에 값이 있는지 확인하는 방법은 구현할 때 고른다. 기본 배열 검색 기능(`Array.IndexOf`)은 이미 있는 `using System;`으로 쓸 수 있고, LINQ를 쓰면 `using System.Linq;`가 필요하다.

### 4.3 해석 구간: 같은 상수로 판정하기 (T-009)

```csharp
public static AuthResult ToSignUpResult(long statusCode);  // 기존
public static AuthResult ToSignInResult(long statusCode);  // 기존
```

두 해석 메서드의 판정 순서는 VS-001과 같다. 가입 결과는 아래 순서로 판정한다.

1. 200번대면 성공
2. "이미 가입된 이메일" 상태 코드면 그 실패
3. 그 밖이면 서버 연결 실패

로그인 결과는 같은 순서에서 2번만 "이메일 또는 비밀번호 불일치" 상태 코드로 바뀐다.

바뀌는 것은 2번 판정에 쓰는 값이다. 숫자 대신 4.1에서 만든 상수를 쓴다. 상수는 const라서 switch의 상수 패턴에 그대로 쓸 수 있다. 결과는 바뀌지 않으므로 VS-001의 테스트(`ServerAuthServiceTests`)는 고치지 않는다.

### 4.4 마무리 (T-010)

- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`이 통과해야 한다.
- Console에 컴파일 오류가 없어야 한다.
- EditMode 테스트 전체가 통과해야 한다. 이 슬라이스는 `4.Domain`을 바꾸지 않지만, 해석 메서드의 판정 값이 상수로 바뀌므로 VS-001 테스트로 결과가 같은지 확인한다.
- 한국어 주석은 프로젝트 규칙(`CLAUDE.md`)에 있지만, 사용자 지시(2026-12-15)에 따라 이번 구현에서는 작성하지 않는다.

## 5. 검증 기준 및 테스트 시나리오

`ServerApi`는 실제 네트워크 요청이라서 새 EditMode 테스트를 만들지 않는다. 정상 결과 코드에 따른 로그 여부는 Play와 에디터에서 직접 확인한다.

### EditMode 테스트

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| E-1 | 구현 후 | Test Runner의 EditMode 테스트 전체를 돌린다(GameAtlas 포함) | 모두 통과. 특히 `ServerAuthServiceTests` 12개가 그대로 통과해 해석 결과가 바뀌지 않았음을 확인 |

### Play 모드 확인 (`LoginScene`에서 시작, 세로 화면)

각 시나리오 전에 Console을 비운다.

| ID | 실행 조건 | 수행 행동 | 예상 결과 |
| --- | --- | --- | --- |
| P-1 (AC-002) | 서버 켬, 서버에 가입된 계정 | 같은 이메일과 비밀번호로 로그인 | "로그인 성공!"이 나오고, Console에 `/auth/register` 400 오류가 **없다**. GameScene 전환은 빌드 프로필 문제(GameAtlas 프로필이 활성화됨)와 별개이므로 이 시나리오의 판정에 넣지 않는다. 빌드 프로필을 고친 뒤에는 AC-002 전체(Console에 빨간 오류가 하나도 없음)를 다시 확인한다 |
| P-2 (AC-003) | 서버 켬, 서버에 가입된 계정 | 틀린 비밀번호로 로그인 | "이메일 또는 비밀번호가 맞지 않습니다."가 나오고 버튼이 다시 켜지며, Console에 400·401 오류가 **없다** |
| P-3 (FR-006 회귀) | 서버 끔 | 로그인 | "서버에 연결할 수 없습니다."가 나오고, Console에 `/auth/register` 연결 실패 오류가 **남는다** |
| P-4 (AC-007) | 서버 끔 | `Assets/00_Scene/WebRequestScene`을 Play한다. 시작하자마자 `/add`와 출석 보상표를 GET으로 요청한다 | 두 요청 모두 연결 실패 오류가 Console에 **남는다** |
| P-5 (NFR-002, POST) | 서버 켬, 서버에 가입된 이메일이 있다 | `Assets/00_Scene/NetworkScene`에서 `AccountRequestTest`의 경로를 기본값(`/auth/register`)으로 두고, 이메일을 가입된 것으로 바꿔 Play한다. 이 스크립트는 정상 결과 코드 없이 POST한다 | `/auth/register` 400 오류가 Console에 **남는다**. 정상 결과 코드는 넘긴 요청에만 적용되고, 인자 없이 부르면 동작이 그대로라는 확인 |
| P-6 (NFR-002, GET) | 서버 켬 | `WebRequestScene`의 계산기에서 서버에 없는 경로로 GET 요청을 보낸다(예: 계산 요청의 경로를 없는 연산으로) | 4xx 오류가 Console에 **남는다**. 공용 GET 요청은 바뀌지 않았다는 확인 |
| P-7 | 구현 후 | 프로젝트를 확인 | `AccountRequestTest`를 고치지 않았는데도 컴파일 오류가 없다 |
