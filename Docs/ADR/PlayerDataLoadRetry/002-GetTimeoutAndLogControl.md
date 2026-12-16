# ADR-002. GET 요청에 응답 대기 시간과 오류 로그 끄기를 선택 인자로 더하기

## Status

Accepted (2026-12-16)

## References

- Spec: `Docs/Specs/PlayerDataLoadRetrySpec.md`
- 요구사항: FR-012, FR-013, NFR-004, EC-010, AC-012, AC-013, AC-014
- 관련 ADR:
  - `Docs/ADR/ServerAuth/001-ExpectedStatusLogging.md` (Accepted): `PostAsync`에 선택 인자로 예상된 상태 코드를 받게 했고, "GET에도 같은 필요가 생기면 같은 방식으로 `GetAsync`에 추가한다"고 적었다.
  - [ADR-001](001-RetryFlowInUseCase.md)

## Context

Spec은 진행 데이터 로드 한 번을 5초까지만 기다리고(FR-012), 중간 실패는 경고, 마지막 실패만 오류 1번으로 남기라고 한다(FR-013). 다른 서버 요청은 지금처럼 동작해야 한다(NFR-004).

코드에서 확인한 사실은 다음과 같다.

- `ServerApi.GetAsync(path)`는 `UnityWebRequest`의 대기 시간을 정하지 않는다. 기본값 0은 제한이 없다는 뜻이다.
- `GetAsync`는 실패하면 상태 코드를 가리지 않고 `Debug.LogError`를 남긴다. 그래서 4번 모두 실패하면 오류가 4번 남고, 유스케이스의 경고·오류와 겹친다.
- `GetAsync`를 부르는 곳은 진행 데이터 로드, 계산 연습(`CalcRequestPractice`), `ServerApiPractice`(`/add`, 출석 보상표)다.
- `CLAUDE.md`와 `ServerApi` 주석은 "서버를 부르는 코드는 모두 `ServerApi`를 거친다"고 한다.
- `UnityWebRequest.timeout`(초 단위 정수)을 넘기면 요청이 중단된다. 이때 상태 코드는 0이 되고 `UnityWebRequestException`이 난다. 이 동작은 Unity 문서로 알려진 것이고, 이 프로젝트에서 직접 확인하지는 않았다. VS-004에서 확인한다.

## Alternatives

### A. `GetAsync`에 대기 시간(초)과 오류 로그 여부를 선택 인자로 더한다 (권장)

- 장점: 인자를 넘기지 않는 기존 호출은 동작이 그대로다(NFR-004). ServerAuth ADR-001과 같은 방식이다. `UnityWebRequest`의 기본 기능만 쓴다.
- 단점: 공용 API에 인자가 두 개 는다.
- 비용: `GetAsync` 한 곳만 바뀐다.

### B. `PostAsync`처럼 "예상된 상태 코드"를 받는다

- 단점: 이 기능에서 끄고 싶은 실패는 0(닿지 못함, 시간 초과)을 포함한 모든 실패다. 코드 목록으로는 표현이 어색하다. 0을 예상 코드로 넘기는 것은 뜻이 맞지 않는다. 대기 시간 문제도 풀지 못한다.

### C. 대기 시간을 UniTask 취소(`CancelAfter`)로 건다

- 장점: `ServerApi`의 대기 시간 기능을 건드리지 않는다.
- 단점: 시간 초과가 실패 응답이 아니라 `OperationCanceledException`으로 나온다. 그래서 Play 중지로 인한 취소(EC-005)와 구분하는 처리가 따로 필요하다. 로그 문제는 여전히 남는다.

### D. 진행 데이터 저장소가 `UnityWebRequest`를 직접 쓴다

- 단점: "모든 서버 요청은 `ServerApi`를 거친다"는 규칙이 깨지고 요청 코드가 중복된다.

## Decision

A를 택한다.

- `ServerApi.GetAsync(path)`에 선택 인자 두 개를 더한다.
  - 대기 시간(초): 기본값 0이면 지금처럼 제한이 없다.
  - 오류 로그 여부: 기본값 true면 지금처럼 실패를 오류로 남긴다.
- 시간 초과는 지금의 "서버에 닿지 못함"과 같은 모양(상태 코드 0의 실패 응답)으로 돌려준다.
- 진행 데이터 로드만 대기 시간 5초, 오류 로그 끔으로 부른다. 로그는 ADR-001의 유스케이스가 남긴다.
- `GetAsync(path, parameters)` 오버로드와 `PostAsync`는 바꾸지 않는다.

## Rationale

- 기존 호출을 바꾸지 않아 NFR-004를 가장 확실히 지킨다.
- 시간 초과가 기존 실패 모양과 같아서, 진행 데이터 저장소와 유스케이스는 시간 초과를 따로 처리하지 않아도 된다. EC-010이 FR-004의 경로를 그대로 탄다.
- 이미 승인된 ServerAuth ADR-001이 예고한 방식과 같다.

## Consequences

- 기대 효과: 서버가 답하지 않아도 각 시도가 약 5초 안에 끝나 재시도와 팝업이 나온다. Console에는 경고 3번과 오류 1번만 남는다.
- 감수할 단점: 오류 로그를 끈 호출은 호출 쪽이 직접 로그를 남겨야 한다. 빠뜨리면 실패가 Console에 안 보인다.
- 기존 시스템 영향: `GetAsync(path)`의 시그니처가 늘어난다. 선택 인자이므로 기존 호출은 그대로 컴파일된다.
- 향후: POST에도 대기 시간이 필요하면(예: 인증) 같은 방식으로 더한다. 지금은 Spec 범위 밖이므로 만들지 않는다.
