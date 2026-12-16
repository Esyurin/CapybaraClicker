# ADR-001. 진행 데이터 로드의 재시도 흐름을 유스케이스와 도메인 정책으로 나누기

## Status

Accepted (2026-12-16)

## References

- Spec: `Docs/Specs/PlayerDataLoadRetrySpec.md`
- 요구사항: FR-004, FR-005, FR-006, FR-010, FR-013, EC-003, EC-005, EC-011, AC-004, AC-005, AC-015
- 관련 ADR: [ADR-002](002-GetTimeoutAndLogControl.md)

## Context

Spec은 진행 데이터 로드를 최대 4번(첫 시도 + 재시도 3번) 하고, 재시도 전에 1초·2초·4초를 기다리고, 몇 번째 재시도인지 화면에 보이라고 한다. 어떤 실패든(닿지 못함, 2xx 아님, 읽을 수 없는 데이터, 5초 초과) 모두 재시도한다.

코드에서 확인한 사실은 다음과 같다.

- 지금 로드는 `UI_Login.OnLoginButtonClicked`가 `PlayerDataManager.LoadAsync`를 한 번 부르고, `InvalidOperationException`만 잡는다.
- `ServerPlayerDataRepository.LoadAsync`는 2xx가 아니면 `InvalidOperationException`을 던진다. 하지만 JSON을 읽지 못하면 `JsonException`이 그대로 나가서 `UI_Login`이 잡지 못하고, 로그인 화면이 막힌 채로 남는다(EC-011).
- `PlayerDataManager.LoadAsync`는 다 읽은 뒤에만 저장소를 바꾼다. 실패하면 이전 저장소가 남는다. 이 성질은 재시도해도 안전하다는 근거가 된다.
- Account와 Upgrade 기능에는 `2.UseCase`(흐름)와 `4.Domain`(규칙) 폴더가 있다. PlayerData 기능에는 `3.Manager`와 `5.Repository`뿐이다.
- `CLAUDE.md`는 `4.Domain`을 고치면 EditMode 테스트를 통과시키라고 한다.

## Alternatives

### A. `UI_Login` 안에서 반복한다

- 장점: 새 파일이 없다. 화면 글자를 바로 바꿀 수 있다.
- 단점: 로그인 화면이 인증, 재시도 횟수와 간격, 로그 수준, 씬 로딩을 모두 맡아 비대해진다. 재시도 규칙(간격표, 최대 횟수)을 서버 없이 테스트할 수 없다.
- 비용: 가장 낮다.

### B. `PlayerDataManager.LoadAsync`가 재시도까지 한다

- 장점: 호출하는 쪽은 그대로 한 번만 부르면 된다.
- 단점: 씬을 넘어 살아 있는 매니저가 "지금 몇 번째 재시도인지 화면에 알리기"라는 로그인 화면용 관심사를 갖게 된다. 매니저는 "저장소를 들고 넘겨준다"는 지금 책임에서 벗어난다.
- 비용: 낮다.

### C. 유스케이스가 흐름을 돌리고, 도메인 정책이 숫자 규칙을 갖는다 (권장)

- `Outgame/PlayerData/4.Domain`에 재시도 정책을 둔다. 최대 재시도 횟수(3), n번째 재시도 전 대기 시간(1·2·4초), 실패가 마지막인지 판단을 갖는 순수 C# 클래스다.
- `Outgame/PlayerData/2.UseCase`에 로드 유스케이스를 둔다. 정책에 따라 `PlayerDataManager.LoadAsync`를 반복한다. 재시도를 시작할 때 "n번째 재시도"를 콜백으로 알리고, 실패를 경고·오류로 로그하고, 성공 여부를 돌려준다.
- 장점: 기존 Account·Upgrade 구조와 같다. 숫자 규칙은 EditMode에서 서버 없이 테스트할 수 있다. 로그인 화면은 결과와 재시도 알림만 받는다.
- 단점: 파일이 두 개 는다.
- 비용: 중간.

## Decision

C를 택한다.

- 재시도 정책(4.Domain): 최대 재시도 3, 대기 1·2·4초. 범위 밖 번호를 받으면 예외를 던진다.
- 로드 유스케이스(2.UseCase):
  - 매 시도마다 `PlayerDataManager.LoadAsync`를 부르고, 실패는 `InvalidOperationException` 하나로 받는다.
  - 재시도 전에 대기하고, 대기 시작 시점에 몇 번째 재시도인지(1~3) 콜백으로 알린다.
  - 성공하면 즉시 true, 재시도까지 다 실패하면 false를 돌려준다.
  - 취소 토큰을 받아 대기와 반복을 멈출 수 있다. 취소는 실패가 아니며 호출 쪽이 조용히 끝낸다(EC-005).
  - 로그 수준(FR-013)도 여기서 정한다. 중간 실패는 경고, 마지막 실패는 오류 1번이다.
- 진행 데이터 저장소는 JSON을 읽지 못하거나 결과가 null이면 2xx가 아닐 때와 같은 `InvalidOperationException`으로 바꿔 던진다. 그래서 모든 실패가 한 가지 모양이 된다.
- `PlayerDataManager.LoadAsync`의 "한 번 시도, 실패하면 이전 저장소 유지"는 그대로 둔다.

## Rationale

- 프로젝트의 기존 계층(UseCase·Domain·Manager·Repository)을 그대로 따른다. 새 구조를 만들지 않는다.
- 간격표와 최대 횟수처럼 틀리기 쉬운 숫자를 테스트로 고정할 수 있다(NFR-002 일부).
- 실패의 모양을 하나로 모으면 EC-011(깨진 JSON에서 흐름이 멈춤)이 저절로 해결된다.
- 매니저와 화면의 책임이 늘지 않는다.

## Consequences

- 기대 효과: 재시도 규칙이 한 곳에 모인다. 로그인 화면은 "결과를 보고 다음 화면을 고른다"만 한다.
- 감수할 단점: 비동기 반복 자체(실제 대기, 콜백 순서)는 EditMode 단위 테스트가 아니라 Play 모드에서 확인한다. 반복을 테스트하려고 대기·로드를 주입하는 추상화는 만들지 않는다.
- 기존 시스템 영향: `ServerPlayerDataRepository.LoadAsync`가 JSON 오류도 `InvalidOperationException`으로 던지게 바뀐다. 이 메서드를 부르는 곳은 `PlayerDataManager` 하나다.
- 향후: 다른 로드(출석 보상표 등)에 재시도가 필요해지면, 그때 정책을 공용으로 옮길지 정한다. 지금은 옮기지 않는다.
