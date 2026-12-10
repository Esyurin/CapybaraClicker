# ADR-002. 보상 받기는 저장소 계층의 로더가, 출석 시작 시점과 가용 상태는 AttendanceManager가 맡는다

## Status

Accepted (2026-12-10)

## References

- Spec: `Docs/Specs/AttendanceRewardCsvSpec.md` 5.1절, 7절
- 요구사항: FR-001, FR-003, FR-004, FR-006, FR-007, FR-008, FR-010, NFR-001, NFR-002, NFR-004, EC-009, EC-010, EC-013, EC-016
- 관련 ADR: [ADR-001](001-CsvHelperForRewardCsv.md)
- 관련 설계: `Docs/Designs/Attendance/MidnightCheckDesign.md`

## Context

지금 출석은 `AttendanceManager.OnAwake`에서 SO의 보상 7줄로 `Attendance`를 곧바로 만든다. 그다음 `Start`에서 진입 판정을 하고 주기 확인을 시작한다. 이제 보상은 네트워크로 받으므로, 보상이 준비될 때까지 출석을 시작할 수 없다.

확인한 사실:

- `Attendance`는 보상 7줄 없이는 만들 수 없다(생성자에서 검사).
- `AttendanceManager`의 복귀 판정(`OnApplicationFocus`)과 디버그 메뉴는 이미 "`_attendance`가 null이면 아무것도 하지 않는다"로 막혀 있다.
- 주기 확인 코루틴은 `Start`에서 진입 판정 뒤에 시작한다.
- `UI_AttendancePopup.Open`은 `Get()`이 null이면 열지 않는다.
- 저장소는 `5.Repository`(`PlayerPrefsAttendanceRepository`, `DeviceDateProvider`)에 있고, 매니저가 `OnAwake`에서 직접 만든다.
- 기존 비동기 처리는 코루틴(`StartCoroutine`)을 쓴다.
- 매니저는 GameScene에 있고 `DontDestroyOnLoad`를 쓰지 않는다. 씬을 떠나면 함께 사라진다.

## Alternatives

| 대안 | 장점 | 단점 | 기존 시스템 영향 |
| --- | --- | --- | --- |
| A. 매니저가 가용 상태(Loading/Ready/Unavailable)를 들고, 로더 코루틴을 돌려 받은 뒤 `Attendance`를 만든다. 받기는 `5.Repository`의 로더, CSV 해석은 별도 파서가 맡는다 | `_attendance`가 null인 동안 기존 가드가 그대로 판정을 막는다(FR-003, EC-010). 파서를 네트워크 없이 테스트할 수 있다(NFR-003). 기존 계층 구조와 같다. | 매니저에 상태와 흐름이 조금 늘어난다. | `AttendanceManager` 수정, 새 파일 2개 |
| B. LoginScene에서 미리 받아 `AccountManager`처럼 `DontDestroyOnLoad` 객체에 들고 있는다 | GameScene 진입 때 기다림이 없다. | Spec 결정(GameScene 진입 때마다 받기)과 다르다. | 새 전역 객체 |
| C. `Attendance`가 보상 없이 만들어지고 나중에 보상을 넣게 바꾼다 | 매니저 흐름 변화가 작다. | 도메인 불변식(보상 7줄 필수)이 깨진다. 기존 테스트를 바꿔야 한다. | `Attendance`와 테스트 수정 |
| D. 코루틴 대신 `Awaitable`/`async`를 쓴다 | 흐름이 위에서 아래로 읽힌다. | 기존 코드와 방식이 달라진다. 씬을 떠날 때 취소 처리가 따로 필요하다. | A와 같음 |

## Decision

A를 택한다.

- **`AttendanceRewardCsvParser` (순수 C#, `5.Repository`):** CSV 문자열을 받아 보상 7줄 또는 실패 이유를 돌려준다. 예외를 밖으로 던지지 않고 결과로 알린다. CsvHelper는 여기서만 쓴다(ADR-001).
- **`ServerAttendanceRewardLoader` (`5.Repository`):** 주소와 제한 시간(5초)으로 GET 요청을 보내는 코루틴을 제공한다. 끝나면 성공(보상 7줄) 또는 실패(종류와 이유)를 콜백으로 넘긴다. 요청 객체는 끝나면 정리한다.
- **`AttendanceManager`:**
  - Inspector 칸으로 서버 주소를 받는다(FR-010). 기본값은 `http://127.0.0.1:8000/tables/attendance`다.
  - SO 칸을 없앤다(FR-009).
  - `OnAwake`: 이메일 확인과 저장소·날짜 공급자 생성은 지금처럼 한다. `Attendance`는 만들지 않는다. 이메일이 없으면 지금처럼 LoginScene으로 돌아가고 받기를 시작하지 않는다(EC-013).
  - `Start`: 가용 상태를 Loading으로 두고 로더 코루틴을 시작한다.
  - 성공: 저장값으로 `Attendance.Restore`를 하고 Ready로 바꾼다. 그다음 지금의 진입 판정과 주기 확인 시작을 그대로 한다(FR-004).
  - 실패: Unavailable로 바꾸고 실패 종류와 이유를 Console에 경고로 남긴다(NFR-004). 저장소에는 쓰지 않는다(FR-008).
  - `RequestPopup`: Ready면 지금처럼 팝업 요청, Unavailable이면 실패 안내 요청 이벤트, Loading이면 아무것도 하지 않는다(FR-007, EC-016).
- 씬을 떠나면 매니저와 함께 코루틴이 멈추므로, 늦게 온 응답으로 판정하는 일이 없다(EC-009).

## Rationale

- `_attendance`가 null인 동안 판정을 막는 기존 가드를 그대로 쓰므로, Loading과 Unavailable에서 판정·저장이 일어나지 않는 것이 구조로 보장된다.
- 파서를 받기와 나누면 Spec 5.2절 규칙을 EditMode 테스트로 확인할 수 있다.
- 받기를 `5.Repository`에 두는 것은 "바깥 세계(PlayerPrefs, 기기 시계)와의 연결은 저장소 계층"이라는 기존 구조와 같다.
- 코루틴은 매니저 수명과 함께 끝나므로 취소 코드가 필요 없다.

## Consequences

- **기대 효과:** 도메인(`Attendance`)과 판정 규칙을 바꾸지 않는다. 기존 `AttendanceTests`는 그대로 통과해야 한다.
- **감수할 점:**
  - GameScene에 들어와 응답이 올 때까지 출석 팝업이 늦게 뜬다.
  - `Get()`이 Loading·Unavailable 동안 null을 돌려준다. 이것을 읽는 쪽(팝업, 수령 유스케이스, 디버그 메뉴)이 null을 견뎌야 한다.
- **기존 시스템 영향:**
  - `AttendanceManager`를 고친다.
  - `AttendanceRewardTableSO`와 에셋을 지운다.
  - `AttendanceReward`에 코드로 값을 넣는 생성자를 더한다.
  - GameScene의 매니저 Inspector에서 SO 칸이 사라지고 주소 칸이 생긴다.
- **향후 고려:** 다른 기획 값을 서버로 옮기게 되면 그때 로더를 일반화할지 정한다. 지금은 출석 전용으로 둔다.
