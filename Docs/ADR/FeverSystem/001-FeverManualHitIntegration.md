# ADR-001. 수동 타격 경로에 피버를 연결하는 위치

## Status

Accepted (2026-12-09)

## References

- Spec: `Docs/Specs/FeverSystemSpec.md`
- 요구사항: FR-001, FR-003, FR-007, EC-001, EC-002, EC-005, AC-003, AC-008, AC-012, AC-013
- 관련 ADR: [ADR-002](002-FeverDomainAndManager.md)
- 프로젝트 규칙: `CLAUDE.md` 「인게임 구조」

## Context

피버는 두 가지를 수동 타격 경로에 끼워 넣어야 한다.

- 피버 중 수동 타격 대미지에 피버 배수를 곱한다(FR-003).
- 카피바라에 닿은 수동 타격마다 게이지를 1 올린다(FR-001).

이때 지켜야 할 조건이 있다.

- 게이지를 가득 채운 타격은 일반 대미지이고, 배수는 다음 타격부터 붙는다(EC-005).
- UI 위 누름과 카피바라 밖 누름은 게이지를 올리지 않는다(EC-001, EC-002).
- 자동 공격은 게이지도 배수도 받지 않는다(FR-007).

코드에서 확인한 사실은 다음과 같다.

- `Clicker`는 UI 레이캐스트로 UI 위 누름을 거르고, 카피바라 콜라이더를 확인한 뒤 `UpgradeManager.ClickPower`로 `ClickInfo(Manual)`를 만들어 `Capybara.Hit`에 넘긴다.
- `AutoClicker`는 별도 경로로 `ClickInfo(Auto)`를 만든다.
- `Capybara.Hit`는 모든 대미지가 들어가는 한 곳이며, 골드 추가와 연출 재생만 한다.
- `CLAUDE.md`는 입력 클래스가 `ClickInfo`를 만들어 `Hit`에 넘기기만 하고, 연출은 `IFeedback` 구현을 더해 추가한다고 정한다.

## Alternatives

| 대안 | 장점 | 단점 | 기존 시스템 영향 |
| --- | --- | --- | --- |
| A. `Clicker`에서 처리: `ClickInfo`를 만들 때 배수를 곱하고, `Hit` 뒤에 피버에 수동 타격을 알린다 | 배수를 먼저 읽고 알림을 나중에 하므로 EC-005가 호출 순서로 지켜진다. UI·카피바라 밖 누름은 이미 걸러진다. 자동 공격 경로를 건드리지 않는다. | `Clicker`가 피버 매니저를 알게 된다. | `Clicker.cs` 한 곳 수정 |
| B. `Capybara.Hit`에서 처리: `Manual`일 때 배수를 곱하고 피버에 알린다 | 대미지 진입점 한 곳에 모인다. | 모든 대미지가 지나는 `Hit`에 클릭 종류별 게임 규칙 분기가 생긴다. 이미 만들어진 `ClickInfo`의 대미지를 `Hit` 안에서 바꾸게 된다. | `Capybara.cs` 수정 |
| C. 피버용 `IFeedback` 컴포넌트로 게이지를 센다 | `Capybara`를 고치지 않는다. | 연출용 확장 지점을 게임 규칙에 쓴다. 배수 적용은 여전히 다른 곳이 맡아야 해서 책임이 둘로 나뉜다. | 카피바라 프리팹에 컴포넌트 추가 |

## Decision

A를 택한다. 수동 타격이 확정된 뒤 `Clicker`는 다음 순서로 처리한다.

1. 최종 클릭 파워에 피버 매니저의 현재 배수를 곱해 `ClickInfo`를 만든다.
2. `Capybara.Hit`에 넘긴다.
3. 피버 매니저에 수동 타격 1회를 알린다.

`Capybara`, `AutoClicker`, `FeedbackContainer`, `IFeedback`은 고치지 않는다.

## Rationale

- EC-005 경계 규칙이 별도 분기 없이 "배수 읽기 → 타격 → 알림" 순서만으로 지켜진다.
- `Clicker`는 이미 대미지 값을 읽어 `ClickInfo`를 만드는 곳이므로, 배수 적용은 "ClickInfo를 만든다"는 기존 책임 안에 있다.
- 게이지를 올리는 조건(카피바라에 닿은 수동 타격)과 `Clicker`의 필터가 정확히 같다.
- 자동 공격과 대미지 진입점을 그대로 두어 영향 범위가 가장 작다.

## Consequences

- **기대 효과:** 골드와 대미지 숫자가 같은 `ClickInfo.Damage`를 쓰므로 NFR-001이 그대로 지켜진다.
- **감수할 점:** `Clicker`가 `UpgradeManager`에 더해 피버 매니저에도 의존한다.
- **기존 시스템 영향:** `Clicker.cs`만 바뀐다. 피버 매니저가 씬에 없으면 수동 클릭이 동작하지 않으므로 GameScene 구성에 피버 매니저가 필수가 된다.
- **향후 고려:** 수동 타격을 만드는 입력 경로가 더 생기면 같은 순서를 그 경로에도 넣어야 한다. 그때 경로가 여럿이면 연결 위치를 다시 검토한다.
