# 이슈 4. 디버그 메뉴로 한 바퀴 돌기: 시그니처와 테스트 시나리오

- **근거 문서:** `Docs/features/attendance/issues.md` 이슈 4, `Docs/features/attendance/prd.md` ADR-01, ADR-07, ADR-13, `Docs/features/attendance/spec-fixed.md` 1.1, 1.3, 1.4, 4.1~4.3, 5절, 7절, 8절
- **상태:** 시그니처 자율 루프 승인(2026-12-08), 시나리오 자율 루프 승인(2026-12-08)

## 1. 시그니처

> 자율 루프 승인(2026-12-08). 구현 코드가 아니라 선언만 적는다.

### 1.1 파일 자리

경로는 `Assets/01_Script/` 기준이다. 프리팹만 `Assets/02_Prefab/`에 있다.

| 파일 | 계층 | 새로 만듦 / 멤버 더함 |
| --- | --- | --- |
| `Outgame/Attendance/4.Domain/Attendance.cs` | 4.Domain | 멤버 그대로. `CheckIn`의 동작만 고침(상한, `7/7` 리셋) |
| `Outgame/Attendance/3.Manager/AttendanceManager.cs` | 3.Manager | 멤버 더함(`#if UNITY_EDITOR`의 `DebugAdvanceDay`, `DebugReset`, 날짜 오프셋 / private 판정 시점 메서드) |
| `Outgame/Attendance/Editor/AttendanceDebugMenu.cs` | Editor | 새로 만듦 |
| `Tests/Editor/Attendance/AttendanceTests.cs` | Tests | 다음 단계에서 테스트 메서드를 더함 |
| `Assets/02_Prefab/UI/UI_AttendancePopup.prefab`의 `Slot7` | 프리팹 | 고치지 않음. `_claimableObjects`에 이미 3개(`Highlight`, `ReadyGlow`, `Sparkle`)가 채워져 있다. Play 4-5에서 다르게 보이면 그때 고친다 |

- **`Editor` 폴더:** `Outgame/Attendance/Editor`는 Unity 특수 폴더라서 플레이어 빌드에 들어가지 않는다(ADR-06 파일 목록, ADR-13).
- **이미 있는 시그니처:** `Attendance`, `IReadOnlyAttendance`, `AttendanceManager`의 기존 멤버(`Get`, `TryClaim`, `RequestPopup`, `OnAttendanceChanged`, `OnPopupRequested`)는 이슈 1·3에서 정한 그대로 쓴다.

### 1.2 선언

```csharp
// 출석 엔티티(이슈 1에서 만듦). 멤버는 그대로이고 CheckIn의 동작만 스펙 1.3대로 채운다
public class Attendance : IReadOnlyAttendance
{
    public const int DayCount = 7;
    public bool CheckIn(DateTime today);
    // 1. 새 날이 아니면(오늘 ≤ 판정일) false, 상태 그대로
    // 2. 새 날이면 항상 LastCheckedDate = today.Date
    // 3. ClaimedCount == 7이면 두 카운터를 0으로 돌린 뒤 칸을 연다(1/0)
    // 4. 그 밖에는 UnlockedCount < 7일 때만 칸을 연다(상한이면 판정만)
    // 5. true를 돌려준다
}

// 출석 매니저(이슈 1에서 만듦). 이번 이슈에서 더하는 멤버만 적는다
[DefaultExecutionOrder(-100)]
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
#if UNITY_EDITOR
    private int _debugDayOffset;                  // 하루 넘기기로 늘리는 날짜 오프셋(일). 저장하지 않는다
#endif

    private void Start();                         // 고침: CheckInOnEnter()를 부른다
    private DateTime GetToday();                  // 멤버 더함: _dateProvider.Today에 에디터에서는 _debugDayOffset일을 더한 날짜
    private void CheckInOnEnter();                // 멤버 더함: 진입 규칙. 판정하고 새 날이면 저장·알림, 받을 칸이 있으면 OnPopupRequested(스펙 4.1)
    private void CheckInOnResume();               // 멤버 더함: 복귀 규칙. 판정하고 새 날이면 저장·알림, 새 날이면서 받을 칸이 있을 때만 OnPopupRequested(스펙 4.1)

#if UNITY_EDITOR
    public void DebugAdvanceDay();                // 멤버 더함: _debugDayOffset을 1 늘리고 CheckInOnResume()
    public void DebugReset();                     // 멤버 더함: 상태를 0/0, 판정일 없음으로 만들어 저장하고 _debugDayOffset = 0, 그 뒤 CheckInOnEnter()
#endif
}

// 출석 디버그 메뉴. Play 중 GameScene에서 하루 넘기기와 출석 초기화를 부른다(에디터 전용)
public static class AttendanceDebugMenu
{
    private const string AdvanceDayMenuPath = "CapybaraClicker/Attendance/하루 넘기기";
    private const string ResetMenuPath = "CapybaraClicker/Attendance/출석 초기화";

    [MenuItem(AdvanceDayMenuPath)]
    private static void AdvanceDay();             // AttendanceManager.Instance.DebugAdvanceDay()

    [MenuItem(AdvanceDayMenuPath, true)]
    private static bool ValidateAdvanceDay();     // CanUse()

    [MenuItem(ResetMenuPath)]
    private static void ResetAttendance();        // AttendanceManager.Instance.DebugReset()

    [MenuItem(ResetMenuPath, true)]
    private static bool ValidateResetAttendance(); // CanUse()

    private static bool CanUse();                 // EditorApplication.isPlaying && AttendanceManager.Instance != null
}
```

- **판정 시점과 팝업 규칙(스펙 4.1, ADR-07):** 팝업을 여는 주체는 계속 매니저 하나이고, 시점별 조건은 매니저의 private 메서드 두 개로 나눈다.

  | 시점 | 부르는 곳 | 메서드 | 팝업 조건 |
  | --- | --- | --- | --- |
  | GameScene 진입 | `Start` | `CheckInOnEnter` | 새 날 여부와 상관없이 받을 칸이 있으면 |
  | 출석 초기화 | `DebugReset` | `CheckInOnEnter` | 진입과 같음(ADR-13) |
  | 하루 넘기기 | `DebugAdvanceDay` | `CheckInOnResume` | 이번 판정이 새 날이고 받을 칸이 있을 때만(ADR-13) |
  | 앱 복귀 | 이슈 5에서 연결 | `CheckInOnResume` | 위와 같음 |

- **실제 판정 경로(ADR-13):** 두 디버그 진입점 모두 `Attendance.CheckIn(GetToday())` → `_repository.Save` → `OnAttendanceChanged` 순서를 그대로 지난다. 팝업이 열려 있으면 `OnAttendanceChanged`로 다시 그려지고, `OnPopupRequested`가 와도 열린 채로 다시 그린다(이슈 3 동작).
- **저장소 계약:** `IAttendanceRepository`는 바꾸지 않는다. 초기화는 기존 `Save`로 빈 상태를 저장한다(ADR-13).

### 1.3 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `Attendance.CheckIn` | 새 날이 아님(오늘 ≤ 판정일, 시계 되돌림 포함) | `false`, 상태와 판정일 그대로(이슈 1 동작, 스펙 5절) |
| `Attendance.CheckIn` | 새 날이고 상한(`UnlockedCount == 7`)이며 `ClaimedCount < 7` | `true`, 카운터 그대로, 판정일만 오늘(스펙 1.4) |
| `Attendance.CheckIn` | 새 날이고 `ClaimedCount == 7` | `true`, `1/0`으로 리셋, 판정일 오늘(스펙 1.3의 3단계) |
| `AttendanceManager.DebugAdvanceDay` / `DebugReset` | 출석 상태가 없음(로그인 화면으로 돌아가는 중) | 아무것도 하지 않음 |
| `AttendanceManager.DebugAdvanceDay` | 하루 넘겼지만 새 날이 아님(판정일이 이미 그 날 이후) | 저장·알림·팝업 없음 |
| `AttendanceManager.DebugAdvanceDay` | 새 날이지만 받을 칸이 없음 | 저장·알림만, 팝업 요청 없음 |
| `AttendanceDebugMenu` 두 메뉴 | Play 중이 아니거나 `AttendanceManager.Instance`가 없음(LoginScene 등) | 메뉴가 꺼진다(Validate가 `false`) |
| 플레이어 빌드 | 디버그 메뉴와 매니저 디버그 진입점 | 포함되지 않음(`Editor` 폴더, `#if UNITY_EDITOR`) |

### 1.4 정한 ADR TODO

없음. ADR-13의 Decision(메뉴 두 개, 켜지는 조건, 매니저 진입점, 오프셋, 저장소 계약 유지)을 그대로 따랐다.

### 1.5 시그니처를 정하며 함께 정한 것

- **메뉴 경로:** ADR-13에 경로가 없어 `CapybaraClicker/Attendance/하루 넘기기`, `CapybaraClicker/Attendance/출석 초기화`로 정했다. 기존 `AttendanceRewardTableSO`의 `CapybaraClicker/...` 메뉴 이름과 맞췄다.
- **판정 시점 메서드:** 이슈 설명의 "팝업 여는 규칙을 판정 시점별로 나눈다"를 private `CheckInOnEnter`, `CheckInOnResume`으로 정했다. 바깥에 내보내는 멤버가 아니라서 ADR-07의 "팝업을 여는 길은 `OnPopupRequested` 하나"는 그대로다.
- **오프셋을 더하는 자리:** `IDateProvider`를 갈아 끼우지 않고(ADR-13 Alternatives) 매니저의 `GetToday()` 한 곳에서 더한다.

## 2. 테스트 시나리오

> 자율 루프 승인(2026-12-08).

> 다음 단계에서 `Assets/01_Script/Tests/Editor/Attendance/AttendanceTests.cs`의 실패하는 테스트로 바꾼다. 테스트 메서드 이름은 기존 테스트처럼 한국어로 짓는다(예: `레벨이_0이면_비용은_기본_비용이다`).

- **보상과 날짜:** 이슈 1과 같다. 기본 보상 7줄(골드 100, 골드 100, 젬 5, 골드 100, 골드 100, 젬 5, 젬 5), 오늘은 2026-12-08(화요일)로 둔다. 2026-12-07은 월요일, 2026-12-09는 수요일이다.
- **`(이미 동작)`:** 지금 `Attendance` 코드만으로 통과할 줄이다. 상한과 리셋이 없는 지금의 `CheckIn`은 새 날이면 항상 `UnlockedCount++`이므로, 상한·리셋 줄(표시 없음)은 Red에서 실패해야 한다.
- **이슈 1 테스트로 덮임:** 같은 시나리오가 이슈 1 테스트에 이미 있으면 새 테스트를 만들지 않는다.

### 2.1 Attendance

#### 정상

- [x] [정상] `Attendance.CheckIn` — 판정일이 2026-12-07인 `1/1`에서 2026-12-08로 부르면 `true`를 돌려주고 `2/1`, 판정일은 2026-12-08이 된다. 이슈 1 테스트로 덮임(`판정일이_2026_12_07인_1_1에서_2026_12_08로_부르면_true를_돌려주고_2_1이_된다`) (이미 동작)
- [x] [정상] `Attendance.CheckIn` — 2026-12-07(월)에 판정한 `1/0`에서 2026-12-09(수)로 부르면 `true`를 돌려주고 `2/0`, 판정일은 2026-12-09가 되며, 1·2일차는 `Claimable`, 3~7일차는 `Locked`이다 (이미 동작)
- [x] [정상] `Attendance.TryClaim` — `3/0`에서 부르면 `true`를 돌려주고 `3/3`이 되며, `rewards`는 차례대로 골드 100, 골드 100, 젬 5다 (이미 동작)
- [x] [정상] `Attendance.CheckIn` — 판정일이 2026-12-07인 `7/7`에서 2026-12-08로 부르면 `true`를 돌려주고 `1/0`, 판정일은 2026-12-08이 되며, 1일차는 `Claimable`, 2~7일차는 `Locked`이다

#### 경계

- [x] [경계] `Attendance.CheckIn` — 판정일이 2026-12-07인 `6/2`에서 2026-12-08로 부르면 `true`를 돌려주고 `7/2`가 된다(7칸째까지는 연다) (이미 동작)
- [x] [경계] `Attendance.CheckIn` — 판정일이 2026-12-07인 `7/3`에서 2026-12-08로 부르면 `true`를 돌려주고 `7/3` 그대로이며, 판정일은 2026-12-08로 바뀐다
- [x] [경계] `Attendance.CheckIn` — 판정일이 2026-12-07인 `7/6`(7일차만 받을 칸)에서 2026-12-08로 부르면 `true`를 돌려주고 `7/6` 그대로이며(리셋하지 않음), 판정일은 2026-12-08로 바뀐다
- [x] [경계] `Attendance.CheckIn` — 판정일이 2026-12-08인 `7/3`을 `TryClaim`해 `7/7`이 된 뒤 2026-12-08로 다시 부르면 `false`를 돌려주고 `7/7`, 판정일 2026-12-08 그대로다 (이미 동작)
- [x] [경계] `Attendance.CheckIn` — 판정일이 2026-12-01인 `7/7`에서 날을 건너뛰고 2026-12-08로 부르면 `true`를 돌려주고 `1/0`(건너뛴 날만큼 더 열지 않음), 판정일은 2026-12-08이 된다
- [x] [경계] `Attendance.CheckIn` — 판정일이 2026-12-07인 `7/7`을 2026-12-08로 리셋해 `1/0`이 된 뒤 2026-12-08로 다시 부르면 `false`를 돌려주고 `1/0` 그대로다

#### 예외

- [x] [예외] `Attendance.CheckIn` — 판정일이 2026-12-08인 `3/1`에서 2026-12-07로 부르면 `false`를 돌려주고 `3/1`, 판정일 2026-12-08 그대로다 (이미 동작)
- [x] [예외] `Attendance.CheckIn` — 판정일이 2026-12-08인 `7/7`에서 2026-12-07로 부르면 `false`를 돌려주고 `7/7`(리셋하지 않음), 판정일 2026-12-08 그대로다 (이미 동작)
- [x] [예외] `Attendance.TryClaim` — `7/7`에서 부르면 `false`를 돌려주고, `rewards`는 빈 목록이며, 상태는 `7/7` 그대로다 (이미 동작)

### 2.2 완료 조건 대조

| 완료 조건(EditMode) | 시나리오 |
| --- | --- |
| 다음 날 판정 | 2.1 정상 1번째(이슈 1 테스트로 덮임) |
| 건너뛴 날의 누적 | 2.1 정상 2번째 |
| 여러 칸 한 번에 수령 | 2.1 정상 3번째 |
| 상한 | 2.1 경계 2번째 |
| 상한에서 수령한 날 | 2.1 경계 4번째 |
| `7/7` 다음 날 리셋 | 2.1 정상 4번째 |
| 시계 되돌림 | 2.1 예외 1번째 |

대조 때 더한 시나리오는 없다. 모든 EditMode 완료 조건에 시나리오가 있다. 확정 스펙 8절 가운데 이슈 4가 맡는 항목(다음 날 판정, 건너뛴 날의 누적, 여러 칸 한 번에 수령, 상한과 상한에서의 판정일 갱신, 상한에서 수령해 `7/7`이 된 날, `7/7` 유지와 다음 새 날의 리셋, 시계 되돌림)도 위 시나리오에 들어 있다.

**완료 조건에 없지만 더한 시나리오:**

- **`6/2` → `7/2`(경계 1번째):** 상한 직전에는 칸이 열리는지 본다. 상한 검사가 `UnlockedCount < 7`이 아니라 한 칸 일찍 막는 실수를 잡는다.
- **`7/6`에서 새 날(경계 3번째):** 리셋 조건이 `UnlockedCount == 7`이 아니라 `ClaimedCount == 7`인지(스펙 1.3의 3단계) 본다. 7일차를 받지 않은 바퀴가 리셋되면 7일차 보상이 사라진다.
- **여러 날 건너뛴 `7/7`(경계 5번째):** 리셋 뒤에는 건너뛴 날과 상관없이 `1/0`인지 본다(스펙 1.3 "칸도 하루에 최대 한 개").
- **리셋한 날 다시 판정(경계 6번째):** 리셋이 하루 한 번만 일어나는지 본다.
- **`7/7`에서 시계 되돌림(예외 2번째), `7/7`에서 수령(예외 3번째):** 1.3 「실패하는 경우」의 `false` 경우를 상한 상태에서도 확인한다(스펙 1.4 "`7/7` 유지").

**시나리오로 만들지 않은 타입:**

- **`AttendanceManager`의 디버그 진입점과 판정 시점 메서드:** 싱글톤, 씬, 저장소에 묶여 있다(ADR-12). 아래 「Play로 확인」 4-2~4-8에서 확인한다.
- **`AttendanceDebugMenu`:** 에디터 메뉴라서 자동 테스트가 없다(ADR-13 Consequences). 4-1, 4-9에서 확인한다.
- **`UI_AttendanceSlot` Slot7:** 프리팹 연결이라 4-5에서 확인한다.

## 3. Play로 확인

> `issues.md` 이슈 4에서 옮겼다. EditMode 테스트로 확인할 수 없어 시나리오로 만들지 않았다.

- [x] **4-1. 메뉴가 켜지는 조건**
  - **Given** 에디터가 Play 중이 아닐 때
  - **When** 메뉴를 열면
  - **Then** "하루 넘기기"와 "출석 초기화"가 꺼져 있다. Play 중에 GameScene에 있으면 켜진다.
- [x] **4-2. 하루 넘기기와 팝업**
  - **Given** 1일차를 받은 `1/1` 상태에서
  - **When** "하루 넘기기"를 누르면
  - **Then** 팝업이 자동으로 뜨고, 2일차가 받을 칸이다.
- [x] **4-3. 누적 후 한 번에 수령**
  - **Given** 받지 않고 "하루 넘기기"를 두 번 더 눌러 `3/1`이 된 상태에서
  - **When** 수령 버튼을 누르면
  - **Then** 2·3일차가 함께 체크로 바뀌고, `Confetti`가 한 번 재생되며, 골드 100과 젬 5가 는다.
- [x] **4-4. 열린 팝업 다시 그리기**
  - **Given** 팝업이 열려 있을 때
  - **When** "하루 넘기기"를 누르면
  - **Then** 팝업이 닫히지 않고 새 칸이 받을 칸으로 다시 그려진다(스펙 4.2).
- [x] **4-5. 7일차 슬롯** (7일차는 빨강·분홍 받을 칸을 전용 디자인으로 허용, 사람 결정 2026-12-08)
  - **Given** 7일차가 받을 칸인 상태에서
  - **When** 팝업을 보면
  - **Then** 7일차 슬롯도 다른 칸과 같은 받을 칸 모습이다.
- [x] **4-6. 상한**
  - **Given** 받지 않고 `7/k`가 된 상태에서
  - **When** "하루 넘기기"를 누르면
  - **Then** 칸은 더 열리지 않는다.
- [x] **4-7. 바퀴 완료와 리셋**
  - **Given** 7일차까지 받아 `7/7`이 된 상태에서
  - **When** 팝업을 보면
  - **Then** 7칸 모두 체크로 보인다. 이어서 "하루 넘기기"를 누르면 1일차만 받을 칸인 새 바퀴가 된다.
- [x] **4-8. 출석 초기화**
  - **Given** 아무 상태에서
  - **When** "출석 초기화"를 누르면
  - **Then** 새 계정의 첫 진입처럼 `1/0`이 되고 팝업이 뜬다.
- [x] **4-9. 빌드에서 빠짐**
  - **Given** 디버그 메뉴 코드와 매니저 디버그 진입점이
  - **When** 플레이어 빌드를 만들면
  - **Then** 포함되지 않는다(`Editor` 폴더와 `#if UNITY_EDITOR`). 빌드 성공과 코드 검수로 확인한다.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | EditMode 완료 조건 7개 |
| 시나리오 | OK | 13개(정상 4, 경계 6, 예외 3), 이미 동작 8개, Play 9개 |
| Red | OK | 새 테스트 12개: 아직 안 함 5개 실패, 이미 동작 7개 통과, 그 밖 0. 기존 64/64 |
| Green | OK | 1번째에 통과(실패 5→0), 76/76, 테스트 파일 그대로 |
| 구현 | OK | `AttendanceManager` 디버그 진입점, `AttendanceDebugMenu`. 76/76 |
| 화면 연결 | OK | 처음엔 연결할 칸 없음. 사람 결정 뒤 Slot7/Highlight를 Panel 바로 뒤로 옮기고, 슬롯 Day 글의 Linked overflow를 끊음(프리팹 1개) |
| Play 확인 | OK (사람 결정) | 루프: 8개 PASS, 4-5 FAIL로 STOP 2번. 사람: 4-5 7일차 전용 디자인으로 허용. 보상 글 표시 수정 뒤 7칸 모두 보임 |
| 완료 조건 검증 | OK | EditMode 7/7, Play 9/9, 공통 조건 OK |
| Refactor | OK | 고칠 곳 없음, 76/76 |
| 커밋 | OK | (이 커밋) |

### Play 확인에서 본 것

시험 계정: `autoloop-4-1-20261208163834@test.local`(4-1~4-8이 이어 씀). 메뉴는 `EditorApplication.ExecuteMenuItem`, 버튼은 `onClick.Invoke()`로 눌렀다. 끝에 출석 초기화를 했다.

| 조건 | 결과 | 본 것 | 캡처 |
| --- | --- | --- | --- |
| 4-1 메뉴가 켜지는 조건 | PASS | Play 전 두 메뉴 꺼짐, Play 중 GameScene에서 켜짐 | `Docs/features/attendance/play/issue-4-1.png` |
| 4-2 하루 넘기기와 팝업 | PASS | 1/1에서 하루 넘기기 → 팝업이 뜨고 2/1, 2일차 받을 칸 | `Docs/features/attendance/play/issue-4-2.png` |
| 4-3 누적 후 한 번에 수령 | PASS | 3/1에서 수령 → 3/3, 2·3일차 체크, Confetti 약 1초 한 번, 골드 +100, 젬 +5 | `Docs/features/attendance/play/issue-4-3.png` |
| 4-4 열린 팝업 다시 그리기 | PASS | 팝업이 열린 채 3/3→4/3, 4일차 받을 칸으로 다시 그려짐 | `Docs/features/attendance/play/issue-4-4.png` |
| 4-5 7일차 슬롯 | PASS(사람 결정) | 값은 맞음(Slot7 Highlight·ReadyGlow·Sparkle 켜짐). 화면에서는 4~6일차가 노란 받을 칸으로 바뀌는데 7일차는 보라 패널 그대로이고 얇은 주황 테두리만 생김. Slot7의 `Highlight`(형제 순서 0)가 `Panel`(형제 순서 1) 뒤에 그려져 `ReadyGlow`가 가려짐 | `Docs/features/attendance/play/issue-4-5.png` |
| 4-6 상한 | PASS | 7/3에서 하루 넘기기 두 번 → 7/3 그대로 | `Docs/features/attendance/play/issue-4-6.png` |
| 4-7 바퀴 완료와 리셋 | PASS | 7/7에서 7칸 모두 체크, 하루 넘기기 → 1/0, 1일차만 받을 칸 | `Docs/features/attendance/play/issue-4-7.png` |
| 4-8 출석 초기화 | PASS | 2/1에서 출석 초기화 → 1/0, 팝업이 뜸 | `Docs/features/attendance/play/issue-4-8.png` |
| 4-9 빌드에서 빠짐 | PASS | `CompilePlayerScripts`(StandaloneWindows64) 성공, 결과 어셈블리에 `AttendanceDebugMenu`·`DebugAdvanceDay`·`DebugReset` 없음. 전체 빌드는 하지 않음 | 없음 |

## 자율 루프 STOP

- **일시:** 2026-12-08 16:42
- **단계:** Play 확인
- **이유:** 4-5 「7일차 슬롯」 FAIL. 7일차가 받을 칸일 때 값(상태 오브젝트 켜짐)은 맞지만, 화면에서는 다른 받을 칸과 같은 모습이 아니다. `UI_AttendancePopup.prefab`의 `Slot7/Highlight`(그 안에 `ReadyGlow`, `Sparkle`)가 형제 순서상 `Panel` 앞(0번)에 있어 패널 뒤에 그려진다.
- **사람이 정할 것:** `issues.md` 이슈 4는 "다르게 보이면 그때 프리팹을 고친다"고 한다. 고칠 방법(예: Slot7의 `Highlight`를 `Panel` 뒤로 옮기기, 또는 지금 모습을 7일차 전용 디자인으로 인정하기)을 정해야 한다. 루프는 구조(형제 순서) 변경을 스스로 하지 않는다.
- **마지막 결과 JSON:** Play 확인 서브에이전트의 JSON. `status` STOP, `checks` 9개(4-5만 FAIL), `test_accounts` `autoloop-4-1-20261208163834@test.local`, `playmode_stopped` true
- **남은 변경:** 커밋하지 않았다. `git status`에 14줄(코드 3, 새 Editor 폴더 `.meta`와 메뉴 스크립트·`.meta` 3, `issue-4.md`, 캡처 8)

- **일시:** 2026-12-08 16:48
- **단계:** Play 확인(4-5 다시 보기, 사람 결정으로 Slot7/Highlight를 Panel 바로 뒤로 옮긴 뒤)
- **이유:** 4-5 다시 FAIL. 이제 `ReadyGlow`가 Panel 위에 그려지고 값도 맞다. 하지만 `ReadyGlow`는 노란 받을 칸 그림(`Attend_DayCell_Ready`)이 아니라 `Attend_Day7Panel`에 노란 색조 (1,0.86,0.3)를 곱한 것이라 7일차 칸이 빨강·분홍으로 보인다. 잠긴 보라 패널과는 구별되고 반짝임도 보이지만, 1~6일차 같은 노란 받을 칸 모습은 아니다.
- **사람이 정할 것:** 지금 빨강 강조를 7일차 전용 받을 칸 디자인으로 인정할지, `ReadyGlow`의 스프라이트나 색을 바꿀지
- **마지막 결과 JSON:** Play 확인(4-5) `status` STOP, `result` FAIL, `test_accounts` `autoloop-4-5-20261208164601@test.local`, `playmode_stopped` true
- **남은 변경:** 커밋하지 않았다. 앞 항목의 파일에 `Assets/02_Prefab/UI/UI_AttendancePopup.prefab`(Slot7 자식 순서)이 더해졌다.

### STOP 뒤 사람 결정과 수정 (2026-12-08)

- **4-5 7일차 슬롯:** `Slot7/Highlight`를 `Panel` 바로 뒤로 옮긴 지금 순서를 유지하고, 7일차가 받을 칸일 때 빨강·분홍으로 바뀌는 모습을 7일차 전용 받을 칸 디자인으로 허용한다. PASS
- **보상 글이 안 보이던 문제(사람 요청):** 슬롯마다 `Day` 글(`"N일차\n+100 골드"`)이 넘침 모드 `Linked`로 `Amount`에 이어져 있어, 코드가 `Amount`에 적는 글이 보이지 않았다.
  - **프리팹:** Slot1~7 `Day`의 연결을 끊고(`Overflow`) 글을 `N일차`로 바꿨다.
  - **코드:** `UI_AttendanceSlot.Draw`가 `Amount`에 `+100 골드`, `+5 젬`처럼 금액과 재화 이름을 적는다.
  - **Play 확인:** 1/0과 7/1에서 7칸 모두 보상 글이 보인다. Console 오류 0. 캡처 `Docs/features/attendance/play/issue-4-text-1.png`, `issue-4-text-2.png`. 시험 계정 `autoloop-4-text-20261208175145@test.local`
- 루프는 완료 조건 검증부터 이어서 한다.
