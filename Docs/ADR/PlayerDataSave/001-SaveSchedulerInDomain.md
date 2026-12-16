# ADR-001. 저장 시점 판단을 도메인 스케줄러로 두고, PlayerDataManager의 Update가 실제 시간으로 돌린다

## Status

Accepted (2026-12-16)

## References

- Spec: `Docs/Specs/PlayerDataSaveSpec.md`
- 요구사항: FR-001, FR-002, FR-003, FR-004, FR-005, FR-009, NFR-002, AC-001, AC-002, AC-003, AC-004, AC-008
- 관련 ADR: [ADR-002](002-SingleInFlightSave.md), `Docs/ADR/PlayerDataLoadRetry/001-RetryFlowInUseCase.md` (도메인 정책을 따로 두는 방식)

## Context

Spec은 골드와 업그레이드 변경을 모아 두었다가, 미저장 변경이 처음 생긴 때부터 3초 뒤에 한 번에 저장하라고 한다. 젬 변경은 바로 저장한다. 3초는 실제 경과 시간으로 재고, 피버나 타임스케일의 영향을 받지 않는다.

코드에서 확인한 사실은 다음과 같다.

- `ServerPlayerDataRepository`가 `ICurrencyRepository`와 `IUpgradeRepository`를 함께 구현한다. `Save`와 `SaveLevel`이 불릴 때마다 진행 데이터 전체를 `POST /player`로 보낸다.
- 저장소는 순수 C# 클래스이고 `Update`가 없다.
- `PlayerDataManager`는 `DontDestroyOnLoad` 싱글톤 MonoBehaviour다. 저장소를 들고 있고, 저장소는 `LoadAsync`가 성공했을 때만 만들어진다.
- `CurrencyManager`와 `UpgradeManager`는 바뀐 값을 저장소에 넘기기만 한다.
- PlayerData 기능에는 이미 `4.Domain/PlayerDataLoadRetryPolicy`와 그 EditMode 테스트가 있다.

## Alternatives

### A. 저장소 안에서 `UniTask.Delay`로 타이머를 돈다

- 장점: 새 파일이 없다. 매니저를 고치지 않는다.
- 단점: 대기를 취소하고 다시 거는 비동기 흐름이 생긴다. 젬 즉시 저장, 저장 중 상태와 얽히면 복잡해진다. 3초 경계를 실제로 기다려야만 확인할 수 있다.
- 비용: 낮다. 대신 버그가 생기기 쉽다.

### B. 재화 매니저와 업그레이드 매니저가 저장 시점을 정한다

- 장점: 변경이 일어나는 곳에서 바로 판단한다.
- 단점: 두 매니저가 같은 3초 규칙과 저장 중 상태를 따로 가지게 된다. 진행 데이터는 한 번에 통째로 저장하므로 시점도 한 곳에서 정해야 한다.
- 비용: 중간. 중복이 생긴다.

### C. 순수 C# 스케줄러가 규칙을 갖고, 매니저가 시간을 넣어 준다 (권장)

- `Outgame/PlayerData/4.Domain`에 저장 스케줄러를 둔다. 시각을 인자로 받아 "지금 저장을 시작해야 하는가"를 판단한다.
- 저장소는 변경을 메모리에 반영하고 스케줄러에 알린다.
- `PlayerDataManager.Update`가 실제 시간으로 저장소에 저장 시점을 확인하게 한다.
- 장점: 3초 경계, 대기 유지, 젬 즉시 저장 같은 규칙을 EditMode에서 서버와 실제 대기 없이 테스트할 수 있다. 기존 로드 재시도 정책과 같은 구조다.
- 단점: 파일이 하나(테스트 포함 둘) 늘고, 매니저에 `Update`가 생긴다.
- 비용: 중간.

## Decision

C를 택한다.

- 저장 스케줄러(4.Domain, 순수 C#)가 갖는 것:
  - 미저장 변경이 처음 생긴 시각(없으면 비어 있음)
  - 저장 중인지 여부
  - 즉시 저장 요청 여부
  - "젬 변경이면 즉시 저장"이라는 판단
  - 3초 상수
- 스케줄러의 시각은 `double` 초로 받는다. Unity API를 부르지 않는다.
- 저장소는 `Save`, `SaveLevel`에서 메모리의 진행 데이터를 바꾸고 스케줄러에 변경을 알린다. 재화 변경에는 재화 종류를 함께 넘긴다. 서버에는 바로 보내지 않는다.
- `PlayerDataManager.Update`는 저장소가 있을 때만 `Time.realtimeSinceStartupAsDouble`을 넘겨 저장 시점을 확인하게 한다. 저장소가 없으면(로드 전) 아무것도 하지 않는다. 이것으로 FR-009를 지킨다.
- `CurrencyManager`와 `UpgradeManager`는 고치지 않는다.

## Rationale

- 저장 시점 규칙이 한 곳에 모이고, 진행 데이터를 통째로 저장하는 지금 방식과 맞는다.
- 틀리기 쉬운 시간 규칙을 테스트로 고정할 수 있다.
- `realtimeSinceStartupAsDouble`은 타임스케일과 상관없이 흐른다(Spec 5장 「수치」).
- 저장소가 로드 성공 뒤에만 생긴다는 지금 성질을 그대로 써서, 로드 전 저장을 막는 별도 장치가 필요 없다.

## Consequences

- 기대 효과: 저장 요청이 변경 횟수가 아니라 3초 주기에 맞춰 나간다(NFR-002). 매니저 두 개는 바뀌지 않는다.
- 감수할 단점: 실제 요청 흐름(Update에서 저장 시작, 응답 처리)은 EditMode가 아니라 Play 모드에서 확인한다. 테스트를 위해 저장소나 서버 요청을 주입하는 추상화는 만들지 않는다.
- 기존 시스템 영향:
  - `ServerPlayerDataRepository.Save`와 `SaveLevel`이 더는 바로 서버에 보내지 않는다.
  - 변경마다 찍히던 `Debug.Log`를 지운다.
  - `PlayerDataManager`에 `Update`가 생긴다.
- 향후: 저장 대상이 늘어도(출석 등을 서버로 옮길 때) 같은 스케줄러에 변경을 알리면 된다. 지금은 옮기지 않는다.
