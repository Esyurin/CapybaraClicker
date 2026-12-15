# ADR-002. 서버 인증의 새 실패 이유를 나타내는 방식

## Status

Accepted (2026-12-15)

## References

- Spec: `Docs/Specs/ServerAuthSpec.md`
- 요구사항: FR-005, FR-006, FR-007, FR-009, EC-001, EC-003, EC-004, AC-003, AC-004
- 관련 ADR: [ADR-001](001-ExpectedStatusLogging.md)

## Context

서버 인증으로 바꾸면 기존 `AuthFailReason`(`EmailAlreadyExists`, `AccountNotFound`, `WrongPassword`)으로 나타낼 수 없는 실패가 두 가지 생긴다.

- 로그인 401: 서버가 없는 이메일과 틀린 비밀번호를 가리지 않는다. Spec은 이것을 "이메일 또는 비밀번호가 맞지 않습니다." 하나로 안내하라고 정했다(FR-005, FR-007).
- 서버에 닿지 못했거나 예상하지 못한 응답: "서버에 연결할 수 없습니다."로 안내한다(FR-006, FR-007).

코드에서 확인한 사실은 다음과 같다.

- 인증 결과는 `AuthResult`(성공 여부와 `AuthFailReason?`)로 UseCase와 `UI_Login`까지 전달된다.
- 안내 글은 `UI_Login.GetFailMessage`가 실패 이유마다 고른다.
- `LocalAuthService`는 지우지 않고 남겨 두며(FR-009), 기존 이유를 계속 쓴다.

## Alternatives

### A. `AuthFailReason`에 `InvalidCredentials`, `ServerUnreachable`을 추가한다

- 장점: `AuthResult`, UseCase, 화면 흐름을 그대로 쓴다. 안내 글은 case 두 개만 더하면 된다.
- 단점: 기기 인증에서만 나오는 이유와 서버 인증에서만 나오는 이유가 한 enum에 섞인다.

### B. 연결 실패는 예외로 던진다

- 장점: 정상적인 인증 실패와 인프라 장애가 타입으로 갈린다.
- 단점: UseCase와 UI에 try/catch가 생긴다. Spec이 "실패 결과로 안내하고 버튼을 다시 켠다"고 정한 흐름과 맞지 않는다.

### C. 401을 기존 `WrongPassword`로 처리한다

- Spec FR-005, FR-007(합친 안내)과 충돌하므로 제외한다.

## Decision

A를 택한다. `AuthFailReason`에 다음 두 값을 추가한다.

- `InvalidCredentials`: 이메일 또는 비밀번호가 맞지 않음(로그인 401)
- `ServerUnreachable`: 서버에 닿지 못했거나 예상하지 못한 응답

기존 세 값은 `LocalAuthService`가 쓰므로 그대로 둔다.

## Rationale

- 이미 있는 결과 전달 경로를 그대로 쓰기 때문에 바뀌는 곳이 가장 적다.
- 모든 실패가 같은 방식(실패 결과 → 안내 글 → 버튼 다시 켬)으로 처리되어, Spec의 화면 동작과 바로 대응된다.

## Consequences

- 기대 효과: 서버 인증의 모든 결과를 기존 `AuthResult` 하나로 표현한다.
- 단점: 서버 인증 중에는 `AccountNotFound`와 `WrongPassword`가 나오지 않는다. enum만 보고는 어떤 서비스가 어떤 이유를 쓰는지 알 수 없다.
- 기존 시스템 영향: `4.Domain`이 바뀌므로 EditMode 테스트를 돌려야 한다. `AuthResult.Fail`은 정의된 값만 받으므로 새 값도 그대로 쓸 수 있다.
- 향후: `LocalAuthService`를 지우게 되면 `AccountNotFound`, `WrongPassword`를 정리할지 그때 검토한다.
