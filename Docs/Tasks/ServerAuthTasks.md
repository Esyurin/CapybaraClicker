# ServerAuth Tasks

## Status

Draft

## References

- Spec: `Docs/Specs/ServerAuthSpec.md` (Approved)
- ADR:
  - `Docs/ADR/ServerAuth/001-ExpectedStatusLogging.md` (Accepted)
  - `Docs/ADR/ServerAuth/002-ServerAuthFailReasons.md` (Accepted)
- Design: 없음

## Slice Overview

슬라이스는 두 가지 기준으로 나눴다. 하나는 "서버로 인증 흐름이 끝까지 돈다"(핵심 동작)이고, 다른 하나는 "정상 흐름에서 Console이 깨끗하다"(품질)다. 기능이 작아서 두 개로 충분하다.

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 서버 계정으로 가입·로그인해 GameScene에 들어가고, 실패 이유를 안내한다 | ADR-002 | Pending |
| VS-002 | 예상된 인증 실패(400·401)에서 Console 오류를 남기지 않는다 | VS-001, ADR-001 | Pending |

## Enabler Tasks

없음. 서버 요청(`ServerApi.PostAsync`)과 요청 본문(`AccountRequest`)은 37장에서 이미 만들어 두었다.

## Vertical Slices

### VS-001. 서버 계정으로 가입·로그인해 GameScene에 들어가고, 실패 이유를 안내한다

**Goal**
- 로그인 버튼의 가입·로그인을 게임 서버가 판정하게 하고, 모든 서버 응답을 Spec의 결과와 안내 글로 바꾼다.

**Outcome**
- 서버를 켠 상태에서 새 이메일로 로그인하면 GameScene이 열린다.
- 같은 계정으로 다시 로그인해도 GameScene이 열린다.
- 비밀번호가 틀리거나 서버가 꺼져 있으면 각각 맞는 안내가 나온다.
- 이 슬라이스까지 끝난 상태에서는 400·401 때 Console에 빨간 오류가 남는다. VS-002에서 없앤다.

**Requirements**
- FR-001, FR-002, FR-003, FR-004, FR-005, FR-006, FR-007, FR-009
- AC-001, AC-003(안내 글 부분), AC-004, AC-005, AC-006

**Dependencies**
- ADR-002

**Scope**
- 포함: 새 실패 이유, 서버 인증 서비스, 서비스 교체, 안내 글, 응답 해석 테스트
- 제외: Console 오류 로그 정리(VS-002), 응답 대기 시간 제한(Pending Decisions)

**Implementation Tasks**
- [ ] T-001. `Outgame/Auth/4.Domain/AuthFailReason.cs`에 실패 이유 두 개를 추가한다.
  - `InvalidCredentials`: 이메일 또는 비밀번호가 맞지 않음
  - `ServerUnreachable`: 서버에 닿지 못했거나 예상하지 못한 응답
  - 기존 세 값은 지우지 않는다(`LocalAuthService`가 쓴다).
- [ ] T-002. `Outgame/Auth/5.Repository/ServerAuthService.cs`를 만든다.
  - `IAuthService`를 구현하는 일반 클래스이고, 서버 요청은 `ServerApi.PostAsync`로만 보낸다.
  - `SignUp`: `Account`로 `AccountRequest`를 만들어 `JsonUtility`로 JSON을 만들고 `/auth/register`에 보낸다. 응답 상태 코드를 가입 결과로 바꿔 돌려준다.
  - `SignIn`: 같은 방식으로 `/auth/login`에 보내고, 상태 코드를 로그인 결과로 바꿔 돌려준다.
  - `SignOut`: 서버와 연동하지 않는다(Spec Out of Scope). 할 일이 없다는 주석만 둔다.
  - `account`가 null이면 `LocalAuthService`처럼 `ArgumentNullException`을 던진다.
  - 상태 코드를 결과로 바꾸는 부분은 public static 메서드 두 개(가입용, 로그인용)로 따로 둔다. 서버 없이 테스트하기 위해서다.

    | 메서드 | 2xx | 400 | 401 | 그 밖(0 포함) |
    | --- | --- | --- | --- | --- |
    | 가입 결과 | Success | EmailAlreadyExists | ServerUnreachable | ServerUnreachable |
    | 로그인 결과 | Success | ServerUnreachable | InvalidCredentials | ServerUnreachable |

  - 응답 본문은 읽지 않는다. 로그인 이메일은 지금처럼 `AccountManager`가 보낸 계정의 이메일을 쓴다.
  - 요청 본문은 기존 `Network/AccountRequest`를 그대로 쓴다. 서버 JSON 키(`email`, `password`)와 맞추려고 public 소문자 필드로 되어 있다.
- [ ] T-003. `Outgame/Account/3.Manager/AccountManager.cs`의 `OnAwake`에서 만드는 서비스를 `LocalAuthService`에서 `ServerAuthService`로 바꾼다. `LocalAuthService.cs`는 지우지 않는다.
- [ ] T-004. `UI/Login/UI_Login.cs`의 `GetFailMessage`에 case 두 개를 추가한다.
  - `InvalidCredentials` → "이메일 또는 비밀번호가 맞지 않습니다."
  - `ServerUnreachable` → "서버에 연결할 수 없습니다."
- [ ] T-005. `Tests/Editor/Auth/ServerAuthServiceTests.cs`에 EditMode 테스트를 만든다.
  - 가입 결과: 200 → 성공, 400 → `EmailAlreadyExists`, 0·401·422·500 → `ServerUnreachable`
  - 로그인 결과: 200 → 성공, 401 → `InvalidCredentials`, 0·400·422·500 → `ServerUnreachable`
- [ ] T-006. 컴파일과 린트를 확인한다.
  - Console에 컴파일 오류가 없는지 본다.
  - `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`이 통과해야 한다.
  - `4.Domain`을 바꿨으므로 EditMode 테스트 전체가 통과해야 한다.
- [ ] T-007. 서버(`capybara-server`)를 켜고 `LoginScene`을 Play로 확인한다.
  - 새 이메일로 로그인하면 GameScene이 열린다.
  - 같은 계정으로 다시 로그인하면 GameScene이 열린다.
  - 틀린 비밀번호를 넣으면 합친 안내가 나오고 버튼이 다시 켜진다.
  - 서버를 끄고 로그인하면 연결 안내가 나오고 버튼이 다시 켜진다.

**Acceptance Criteria**
- AC-001: 서버를 켜고 새 이메일로 로그인하면 GameScene이 열리고, 서버에 그 계정이 생긴다.
- AC-003(안내 글 부분): 가입한 이메일에 틀린 비밀번호를 넣으면 "이메일 또는 비밀번호가 맞지 않습니다."가 나오고 버튼이 다시 켜진다.
- AC-004: 서버를 끄고 로그인하면 "서버에 연결할 수 없습니다."가 나오고 버튼이 다시 켜진다.
- AC-005: 기기에만 저장되어 있고 서버에는 없는 이메일이면 서버에 새로 가입된다.
- AC-006: `LocalAuthService.cs`가 남아 있고 컴파일 오류가 없다.
- 같은 계정으로 다시 로그인하면 GameScene이 열린다(AC-002의 동작 부분. Console 조건은 VS-002에서 확인).

**Verification**
- EditMode 테스트: T-005와 기존 테스트 전체
- 실제 플레이: T-007

**Definition of Done**
- T-001~T-007 완료
- 위 완료 조건 충족
- 기존 로그인 화면 동작(형식 검사, 중복 클릭 방지, 로딩 화면)이 그대로 동작한다.
- 남은 임시 동작은 400·401 때의 Console 오류 하나이고, VS-002에서 없앤다.

### VS-002. 예상된 인증 실패(400·401)에서 Console 오류를 남기지 않는다

**Goal**
- 정상적인 로그인 흐름과 틀린 비밀번호에서 Console에 빨간 오류가 남지 않게 하고, 다른 서버 요청의 실패 알림은 그대로 둔다.

**Outcome**
- 기존 계정 로그인과 틀린 비밀번호에서 Console이 깨끗하다.
- 서버가 꺼져 있으면 인증과 계산 요청 모두 지금처럼 오류가 남는다.

**Requirements**
- FR-008, NFR-002
- AC-002, AC-003(Console 부분), AC-007

**Dependencies**
- VS-001
- ADR-001

**Scope**
- 포함: `PostAsync`의 정상 결과 코드 선택 인자, 인증 서비스에서 그 인자 쓰기, 회귀 확인
- 제외: `GetAsync` 변경(ADR-001)

**Implementation Tasks**
- [ ] T-008. `Core/Server/ServerApi.cs`의 `PostAsync`에 정상 결과로 볼 상태 코드를 받는 선택 인자를 추가한다.
  - 응답 코드가 그 안에 있으면 오류 로그를 남기지 않는다.
  - 서버에 닿지 못한 경우(0)와 지정하지 않은 코드는 지금처럼 `Debug.LogError`를 남긴다.
  - 인자를 넘기지 않으면 지금과 똑같이 동작한다. `AccountRequestTest`는 고치지 않아도 컴파일된다.
- [ ] T-009. `ServerAuthService`가 가입 요청에는 400을, 로그인 요청에는 401을 정상 결과 코드로 넘긴다.
- [ ] T-010. 컴파일, 린트, EditMode 테스트를 확인한다(T-006과 같은 기준).
- [ ] T-011. 회귀를 Play로 확인한다.
  - Console을 비운 뒤 기존 계정으로 로그인한다. 빨간 오류가 없어야 한다.
  - 틀린 비밀번호를 넣는다. 빨간 오류가 없어야 한다.
  - 서버를 끄고 로그인한다. 연결 실패 오류가 남아야 한다.
  - 서버를 끈 상태에서 계산이나 출석 보상표 요청(`Practice` 스크립트)을 돌린다. 지금처럼 오류가 남아야 한다.

**Acceptance Criteria**
- AC-002: 같은 이메일과 비밀번호로 다시 로그인하면 GameScene이 열리고 Console에 빨간 오류가 없다.
- AC-003(Console 부분): 틀린 비밀번호에서 Console에 빨간 오류가 없다.
- AC-007: 서버가 꺼진 상태에서 계산이나 출석 요청을 하면 지금처럼 Console에 오류가 남는다.

**Verification**
- EditMode 테스트: 기존 테스트 전체(VS-001 테스트 포함)
- 실제 플레이: T-011

**Definition of Done**
- T-008~T-011 완료
- 위 완료 조건 충족
- VS-001의 완료 조건이 계속 충족된다.
- 임시 동작이 남아 있지 않다.

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-001, AC-005 |
| FR-002 | VS-001 | AC-001 |
| FR-003 | VS-001 | AC-002 |
| FR-004 | VS-001 | AC-002 |
| FR-005 | VS-001 | AC-003 |
| FR-006 | VS-001 | AC-004 |
| FR-007 | VS-001 | AC-003, AC-004 |
| FR-008 | VS-002 | AC-002, AC-003 |
| FR-009 | VS-001 | AC-006 |
| NFR-001 | VS-001 | 기존 비동기 흐름(`42f1821`)으로 충족. T-007에서 요청 중 화면이 멈추지 않는지 함께 본다 |
| NFR-002 | VS-002 | AC-007 |

## Pending Decisions

- **응답 대기 시간 제한**(Spec Open Question, 차단 요소 아님): 정하지 않았으므로 기본값(제한 없음)을 따른다. 정해지면 VS-001의 연결 실패 처리(FR-006, EC-001)에 영향이 간다. 막히는 슬라이스는 없다.

## Final Verification

- Spec의 Must 요구사항 FR-001~FR-009가 모두 충족된다.
- 새 이메일, 기존 계정, 틀린 비밀번호, 서버 꺼짐을 차례로 Play로 확인한다.
- Console에 정상 흐름의 오류가 없고, 실제 장애는 오류로 남는다(NFR-002).
- EditMode 테스트 전체가 통과하고, 린트가 통과한다.
- 남은 임시 구현이 없다.
