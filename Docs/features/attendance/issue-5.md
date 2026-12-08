# 이슈 5. 앱 복귀 때 출석 판정: 시그니처와 테스트 시나리오

- **근거 문서:** `Docs/features/attendance/issues.md` 이슈 5, `Docs/features/attendance/prd.md` ADR-08(그리고 ADR-07, ADR-10, ADR-12, ADR-13), `Docs/features/attendance/issue-4.md` 1.2 「판정 시점과 팝업 규칙」, `Docs/features/attendance/spec-fixed.md` 4.1, 5절
- **상태:** 시그니처 자율 루프 승인(2026-12-08), 시나리오 자율 루프 승인(2026-12-08)

## 1. 시그니처

> 자율 루프 승인(2026-12-08). 구현 코드가 아니라 선언만 적는다.

### 1.1 파일 자리

경로는 `Assets/01_Script/` 기준이다.

| 파일 | 계층 | 새로 만듦 / 멤버 더함 |
| --- | --- | --- |
| `Outgame/Attendance/3.Manager/AttendanceManager.cs` | 3.Manager | 멤버 더함(`OnApplicationFocus`) |
| `Outgame/Attendance/4.Domain/Attendance.cs` | 4.Domain | 고치지 않음 |
| `Tests/Editor/Attendance/AttendanceTests.cs` | Tests | 고치지 않음. EditMode 완료 조건은 기존 테스트로 덮여 있다(2.2) |

- **이미 있는 시그니처:** `Attendance.CheckIn(DateTime today)`(ADR-10, 새 날이면 `true`), `AttendanceManager`의 `Start`, `GetToday`, `CheckInOnEnter`, `CheckInOnResume`, `SaveAndNotify`, `OnAttendanceChanged`, `OnPopupRequested`, `RequestPopup`은 이슈 1·3·4에서 정한 그대로 쓴다.
- **복귀 규칙:** 이슈 4에서 만든 private `CheckInOnResume()`이 이미 스펙 4.1의 복귀 규칙(판정하고, 새 날이 아니면 저장·알림·팝업 없이 끝냄, 새 날이면 저장·알림 뒤 받을 칸이 있을 때만 `OnPopupRequested`)을 갖고 있다. 이번 이슈는 이 메서드를 `OnApplicationFocus(true)`에 연결만 한다.

### 1.2 선언

```csharp
// 출석 매니저(이슈 1에서 만듦). 이번 이슈에서 더하는 멤버만 적는다
[DefaultExecutionOrder(-100)]
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    private void OnApplicationFocus(bool hasFocus);   // 멤버 더함: 복귀 감지(ADR-08)
    // 1. 포커스를 잃은 경우(hasFocus == false)면 아무것도 하지 않는다
    // 2. 출석 상태가 없으면(로그인 화면으로 돌아가는 중) 아무것도 하지 않는다
    // 3. CheckInOnResume()으로 복귀 규칙대로 판정한다(이슈 4에서 만든 메서드)
}
```

- **감지(ADR-08 Decision):** `OnApplicationFocus(true)` 하나만 받는다. `OnApplicationPause`는 더하지 않는다.
- **판정 날짜:** `CheckInOnResume()` 안에서 `GetToday()`를 쓰므로 에디터에서는 디버그 날짜 오프셋이 함께 더해진다(ADR-13). 기기와 플레이어 빌드에서는 `IDateProvider.Today` 그대로다.
- **팝업을 여는 길:** 계속 `OnPopupRequested` 하나다(ADR-07).

### 1.3 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `AttendanceManager.OnApplicationFocus` | `hasFocus == false`(포커스를 잃음) | 판정·저장·알림·팝업 없음 |
| `AttendanceManager.OnApplicationFocus` | 출석 상태가 없음(로그인 이메일이 없어 LoginScene으로 돌아가는 중) | 아무것도 하지 않음(예외 없음) |
| `AttendanceManager.OnApplicationFocus(true)` | 새 날이 아님(같은 날 복귀, 진입 판정이 이미 새 날을 소비함, 시계 되돌림) | `CheckIn`이 `false`, 저장·알림·팝업 없음(스펙 4.1, 5절) |
| `AttendanceManager.OnApplicationFocus(true)` | 새 날이지만 받을 칸이 없음(`CheckInOnResume`의 조건. 스펙 1.3 규칙으로는 새 날 판정 뒤 받을 칸이 늘 생기므로 실제로는 나오지 않는다) | 저장·알림만, 팝업 요청 없음 |
| `Attendance.CheckIn` | 새 날이 아님 | `false`, 상태와 판정일 그대로(이슈 1·4 동작) |

### 1.4 정한 ADR TODO

없음. 이슈 5가 기대는 ADR-08은 Decision이 정해져 있고, 그대로 따랐다.

### 1.5 시그니처를 정하며 함께 정한 것

- **중복 거르기 상태를 두지 않음:** ADR-08 Alternatives("둘 다 쓰고 중복을 거르기"를 고르지 않음)에 따라, 복귀가 두 번 불리는 경우를 거르는 필드를 더하지 않는다. 판정이 하루 한 번만 새 날을 내므로(스펙 1.3) 팝업 요청도 하루 한 번이다.
- **앱 시작 때 함께 불리는 `OnApplicationFocus(true)`:** ADR-08 Consequences대로 진입 판정(`Start`의 `CheckInOnEnter`)이 새 날을 이미 소비했다고 본다. 이 가정이 실제 실행 순서에서 지켜지는지는 EditMode로 볼 수 없어 3절 5-4에서 확인한다.

## 2. 테스트 시나리오

> 자율 루프 승인(2026-12-08).

> 다음 단계에서 `Assets/01_Script/Tests/Editor/Attendance/AttendanceTests.cs`의 실패하는 테스트로 바꾼다. 테스트 메서드 이름은 기존 테스트처럼 한국어로 짓는다(예: `레벨이_0이면_비용은_기본_비용이다`).

- **기존 테스트로 덮임:** 이번 이슈의 EditMode 완료 조건 「판정 결과」는 이슈 1·4의 테스트로 이미 덮여 있다. 완료 조건 문장이 "이슈 1·4의 테스트로 이미 덮여 있으면 새로 더하지 않는다"고 하므로 새 시나리오를 뽑지 않는다. 덮는 테스트는 아래 2.2 표에 적는다.
  - `판정일이_2026_12_07인_1_1에서_2026_12_08로_부르면_true를_돌려주고_2_1이_된다`(이슈 1): 판정일이 어제인 출석에 오늘로 `CheckIn` → `true`
  - `CheckIn_2026_12_08에_판정한_1_0에서_같은_날로_다시_부르면_false를_돌려주고_1_0_판정일_2026_12_08_그대로다`(이슈 1): 오늘 판정한 출석에 같은 날짜로 다시 `CheckIn` → `false`
  - `판정일이_2026_12_07인_7_7을_2026_12_08로_리셋해_1_0이_된_뒤_2026_12_08로_다시_부르면_false를_돌려주고_1_0_그대로다`(이슈 4): 판정일이 어제인 출석을 오늘로 판정한 뒤 같은 날짜로 다시 부르면 `false`(한 객체에서 이어 부르는 순서)
- **시나리오 수가 적은 이유:** 이번 이슈에서 더하는 멤버(`AttendanceManager.OnApplicationFocus`)는 싱글톤·씬·저장소·Unity 포커스 콜백에 묶여 EditMode 대상이 아니다(ADR-08 "확인 방법", ADR-12). 그래서 새 시나리오는 0개이고, 동작은 3절 「Play로 확인」에서 본다.

### 2.1 Attendance

새 시나리오 없음. 「판정 결과」는 위 기존 테스트로 덮인다.

### 2.2 완료 조건 대조

| 완료 조건(EditMode) | 시나리오 |
| --- | --- |
| 판정 결과 | 기존 테스트로 덮임: `판정일이_2026_12_07인_1_1에서_2026_12_08로_부르면_true를_돌려주고_2_1이_된다`(어제 → 오늘 `true`), `CheckIn_2026_12_08에_판정한_1_0에서_같은_날로_다시_부르면_false를_돌려주고_1_0_판정일_2026_12_08_그대로다`(같은 날 다시 `false`), `판정일이_2026_12_07인_7_7을_2026_12_08로_리셋해_1_0이_된_뒤_2026_12_08로_다시_부르면_false를_돌려주고_1_0_그대로다`(어제 → 오늘 판정 뒤 같은 날 다시 `false`) |

대조 때 더한 시나리오는 없다. 모든 EditMode 완료 조건에 짝이 있다.

**완료 조건에 없지만 더한 시나리오:** 없다.

**시나리오로 만들지 않은 타입:**

- **`AttendanceManager.OnApplicationFocus`:** Unity 포커스 콜백, 싱글톤, 저장소에 묶여 있다. 복귀 때 이벤트를 한 번만 내는지는 Play로 확인한다(ADR-08 Decision "확인 방법", ADR-12). 아래 5-1~5-5에서 확인한다.

## 3. Play로 확인

> `issues.md` 이슈 5에서 옮겼다. EditMode 테스트로 확인할 수 없어 시나리오로 만들지 않았다.

- [x] **5-1. 같은 날 잠깐 다녀오기**
  - **Given** 받을 칸이 있는 팝업을 X로 닫은 상태에서
  - **When** 에디터에서 다른 창으로 포커스를 옮겼다가 돌아오면
  - **Then** 팝업이 뜨지 않는다. HUD 버튼으로는 열 수 있다.
- [x] **5-2. 다음 날 복귀**
  - **Given** 오늘 판정을 마친 상태로 앱을 백그라운드에 두고 기기 날짜를 하루 넘긴 뒤
  - **When** 앱으로 돌아오면
  - **Then** 팝업이 뜨고, 새 칸이 받을 칸이다.
- [x] **5-3. 복귀 한 번에 판정 한 번**
  - **Given** 다음 날 복귀 상황에서
  - **When** 앱으로 돌아오면
  - **Then** 팝업 요청은 한 번만 나간다. 중단점으로 `OnApplicationFocus(true)` 한 번에 판정이 한 번인지 본다.
- [x] **5-4. 앱 시작 때 중복 팝업 없음**
  - **Given** 받을 칸이 있는 계정으로
  - **When** GameScene에 들어오면
  - **Then** 팝업은 한 번만 뜬다. 시작 때 `OnApplicationFocus(true)`가 함께 불려도 진입 판정이 새 날을 이미 소비했기 때문이다(ADR-08).
- [x] **5-5. 기기에서 확인** (이 이슈에서 뺌: 나중에 기기 확인 때 한다, 사람 결정 2026-12-08)
  - **Given** 모바일 기기 빌드에서
  - **When** 앱 전환으로 다녀오기와 다음 날 복귀를 해 보면
  - **Then** 위 세 항목이 에디터와 같게 동작한다.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | EditMode 완료 조건 1개 |
| 시나리오 | OK | EditMode 1개는 기존 테스트로 덮임, 새 시나리오 0, Play 5개 |
| Red | SKIP | 새 테스트 없음(기존 테스트로 덮임) |
| Green | SKIP | 새 테스트 없음 |
| 구현 | OK | `AttendanceManager.OnApplicationFocus` 복귀 판정. lint OK, 76/76 |
| 화면 연결 | SKIP | 새 컴포넌트·Inspector 칸 없음 |
| Play 확인 | OK (사람 결정) | 5-1~5-4 PASS. 5-5는 사람 결정으로 이 이슈에서 뺌(나중에 기기 확인) |
| 완료 조건 검증 | OK | EditMode 1/1(기존 테스트), Play 5/5, 공통 조건 OK |
| Refactor | OK | 고칠 곳 없음, 76/76 |
| 커밋 | OK | (이 커밋) |

### Play 확인에서 본 것

시험 계정: `autoloop-5-4-20261208175958@test.local`(5-4에서 만들어 5-1~5-3이 이어 씀). 포커스는 `SendMessage("OnApplicationFocus", false/true)`로, 다음 날은 기기 시계 대신 매니저의 에디터 전용 날짜 오프셋만 리플렉션으로 +1 해서 만들었다. 끝에 출석 초기화를 했다.

| 조건 | 결과 | 본 것 | 캡처 |
| --- | --- | --- | --- |
| 5-1 같은 날 잠깐 다녀오기 | PASS | 받을 칸 팝업을 X로 닫고 포커스를 다녀와도 팝업 요청 0번, 닫힌 채. HUD 버튼으로 열림 | `Docs/features/attendance/play/issue-5-1.png` |
| 5-2 다음 날 복귀 | PASS | 1/1에서 날짜만 +1 하고 복귀 → 팝업이 뜨고 2/1, 2일차 받을 칸 | `Docs/features/attendance/play/issue-5-2.png` |
| 5-3 복귀 한 번에 판정 한 번 | PASS | 복귀 한 번에 팝업 요청 1번, 상태 알림 1번, 2/2→3/2 한 칸만 | `Docs/features/attendance/play/issue-5-3.png` |
| 5-4 앱 시작 때 중복 팝업 없음 | PASS | 새 계정 진입 때 팝업 요청 1번. 진입 뒤 OnApplicationFocus(true)를 더 불러도 0번 | `Docs/features/attendance/play/issue-5-4.png` |
| 5-5 기기에서 확인 | 뺌(사람 결정) | 모바일 기기 빌드가 필요해 루프가 할 수 없음 | 없음 |

## 자율 루프 STOP

- **일시:** 2026-12-08 18:01
- **단계:** Play 확인
- **이유:** 5-5 「기기에서 확인」은 모바일 기기 빌드에서 앱 전환과 다음 날 복귀를 해 봐야 하므로 루프가 확인할 수 없다. 5-1~5-4는 모두 PASS이고 Console 오류는 0이다.
- **사람이 정할 것:** 기기에서 5-5를 확인하거나, 5-5를 이 이슈에서 뺄지(나중에 기기 확인 때 하기)
- **마지막 결과 JSON:** Play 확인 서브에이전트의 JSON. `status` STOP, `checks` 5개(5-1~5-4 PASS, 5-5 STOP), `playmode_stopped` true
- **남은 변경:** 커밋하지 않았다. `git status`에 `AttendanceManager.cs`, `issue-5.md`, 캡처 4개

### STOP 뒤 사람 결정 (2026-12-08)

- **5-5 기기에서 확인:** 이 이슈에서 뺀다. 나중에 기기로 몰아서 확인한다.
- 루프는 완료 조건 검증부터 이어서 한다.
