# ADR-003. 피버 시간은 게임 시간(`Time.deltaTime`)으로 잰다

## Status

Accepted (2026-12-09)

## References

- Spec: `Docs/Specs/FeverSystemSpec.md` 5.5절
- 요구사항: FR-004, FR-006, EC-008, AC-004, AC-006
- 관련 ADR: [ADR-002](002-FeverDomainAndManager.md)

## Context

피버 지속 시간과 게이지 감소는 시간에 따라 진행된다. Spec 5.5절은 앱이 포커스를 잃거나 백그라운드에 있어 게임이 멈춘 동안에는 둘 다 흐르지 않는다고 정했다.

확인한 사실은 다음과 같다.

- 프로젝트의 `runInBackground`는 꺼져 있다. 앱이 멈추면 `Update`가 불리지 않는다.
- `AutoClicker`는 `Time.deltaTime`으로 공격 간격을 잰다.
- 현재 time scale을 바꾸는 코드는 없다.

## Alternatives

| 대안 | 장점 | 단점 |
| --- | --- | --- |
| A. 매니저 `Update`에서 `Time.deltaTime`만큼 진행 | 앱이 멈추면 함께 멈춘다. 자동 공격과 같은 기준이다. | time scale을 바꾸는 기능이 생기면 피버도 그에 따라 빨라지거나 멈춘다. |
| B. `Time.unscaledDeltaTime`으로 진행 | time scale의 영향을 받지 않는다. | 지금은 A와 차이가 없고, 자동 공격과 기준이 어긋난다. |
| C. 피버 시작 시각을 기록하고 실제 시계와 비교 | 앱이 멈춰도 정확한 실제 시간을 쓴다. | 멈춘 동안에도 시간이 흘러 Spec 5.5절과 반대다. |

## Decision

A를 택한다. `FeverManager`가 매 프레임 `Time.deltaTime`을 `Fever`에 경과 시간으로 넘긴다.

## Rationale

- 앱이 멈추면 `Update`도 멈추므로, EC-008이 별도 포커스 처리 없이 지켜진다.
- 오리 자동 공격과 같은 시간 기준이라 두 시스템이 같은 순간에 함께 멈추고 함께 진행된다.

## Consequences

- **기대 효과:** 포커스와 일시정지를 따로 처리하지 않아도 된다.
- **감수할 점:** 한 프레임이 길면(예: 복귀 직후) 그만큼 한 번에 진행된다. 진행 규칙은 경과 시간이 클 때도 상태가 맞게 계산되어야 한다(예: 남은 시간보다 큰 경과 시간이면 피버 종료).
- **기존 시스템 영향:** 없다.
- **향후 고려:** 일시정지 기능을 만든다면 time scale을 써야 피버도 함께 멈춘다.
