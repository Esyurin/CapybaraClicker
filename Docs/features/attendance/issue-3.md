# 이슈 3. HUD 버튼으로 팝업 열기: 시그니처와 테스트 시나리오

- **근거 문서:** `Docs/features/attendance/issues.md` 이슈 3, `Docs/features/attendance/prd.md` ADR-07, `Docs/features/attendance/spec-fixed.md` 4.2
- **상태:** 시그니처 자율 루프 승인(2026-12-08), 시나리오 자율 루프 승인(2026-12-08)

## 1. 시그니처

> 자율 루프 승인(2026-12-08). 구현 코드가 아니라 선언만 적는다.

### 1.1 파일 자리

경로는 `Assets/01_Script/` 기준이다. 프리팹만 `Assets/02_Prefab/`에 있다.

| 파일 | 계층 | 새로 만듦 / 멤버 더함 |
| --- | --- | --- |
| `UI/Attendance/UI_AttendanceButton.cs` | UI | 이슈 1에서 이미 만듦(커밋 91cbf06) |
| `Outgame/Attendance/3.Manager/AttendanceManager.cs`의 `RequestPopup()` | 3.Manager | 이슈 1에서 이미 만듦(커밋 91cbf06) |
| `Assets/02_Prefab/UI/HUD.prefab`의 `AttendanceButton` | 프리팹 | 이슈 1에서 이미 연결함(커밋 91cbf06). `UI_AttendanceButton`이 붙어 있고 `_button` 칸이 채워져 있다 |

- **더할 것:** 더할 것 없음. 이번 이슈에서 새로 만들거나 고칠 파일이 없다.
- **테스트 파일:** 만들지 않는다(EditMode 완료 조건 없음).
- **참고:** `issue-1.md` 1.1 표에는 `UI_AttendanceButton.cs`가 적혀 있지 않지만, 커밋 91cbf06에서 함께 만들었다. `issue-1.md`는 고치지 않는다.

### 1.2 선언

지금 코드의 선언 그대로다. 바꾸는 것은 없다.

```csharp
// HUD의 출석 버튼. 누르면 받을 칸이 있든 없든 출석 팝업을 연다
public class UI_AttendanceButton : MonoBehaviour
{
    [SerializeField] private Button _button;      // Inspector 칸. HUD.prefab에서 AttendanceButton의 Button이 채워져 있다

    private void Start();                          // _button.onClick에 OnButtonClicked를 단다
    private void OnButtonClicked();                // AttendanceManager.Instance.RequestPopup()을 부른다
}

// 출석 매니저(이슈 1에서 만듦). 이번 이슈가 쓰는 멤버만 적는다
[DefaultExecutionOrder(-100)]
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    public event Action<IReadOnlyAttendance> OnAttendanceChanged;
    public event Action OnPopupRequested;

    public IReadOnlyAttendance Get();
    public void RequestPopup();                    // HUD 버튼처럼 언제든 팝업을 열 때 OnPopupRequested를 낸다(스펙 4.2)
}
```

- **흐름:** HUD `AttendanceButton` 누름 → `UI_AttendanceButton.OnButtonClicked` → `AttendanceManager.RequestPopup()` → `OnPopupRequested` → `UI_AttendancePopup.Open`이 `Get()`으로 지금 상태를 그린 뒤 `Canvas`를 켠다.
- **ADR-07과 맞음:** 팝업을 여는 길이 `OnPopupRequested` 하나다. UI 버튼은 매니저에 요청만 하고 팝업을 직접 켜지 않는다. 받을 칸 여부와 상관없이 연다(스펙 4.2 "언제든").

### 1.3 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `UI_AttendanceButton.Start` | `_button` 칸이 비어 있음 | `Debug.LogError`를 남기고 연결하지 않음. 눌러도 팝업이 열리지 않음 |
| `AttendanceManager.RequestPopup` | 받을 칸이 없음 | 그래도 `OnPopupRequested`를 낸다. 팝업은 열리고 받은 칸·메시지·꺼진 수령 버튼으로 그려진다 |
| `UI_AttendancePopup.Open` | `AttendanceManager.Get()`이 `null`(로그인 화면으로 돌아가는 중) | 열지 않는다(이슈 1 동작) |
| `AttendanceManager.RequestPopup` | 팝업이 이미 열려 있음 | 다시 그리고 열린 채로 둔다 |

### 1.4 정한 ADR TODO

없음.

## 2. 테스트 시나리오

> 자율 루프 승인(2026-12-08).

없음(EditMode 완료 조건 없음, 화면 연결만).

- **이유:** `issues.md` 이슈 3의 「EditMode 테스트」 완료 조건이 "없음"이다. 관련 코드는 `UI_AttendanceButton`(MonoBehaviour)과 싱글톤 `AttendanceManager`의 `RequestPopup`뿐이고, 순수 C# 타입이 없다.
- **완료 조건 대조:** 대조할 EditMode 완료 조건이 없다. 시나리오로 덮지 못한 조건도 없다.
- **시나리오로 만들지 않은 타입:** `UI_AttendanceButton`, `AttendanceManager`. 화면과 싱글톤에 묶여 있어 아래 「Play로 확인」에서 확인한다.

## 3. Play로 확인

> `issues.md` 이슈 3에서 옮겼다. EditMode 테스트로 확인할 수 없어 시나리오로 만들지 않았다.

- [x] **3-1. 받을 칸이 있을 때 열기**
  - **Given** 1일차를 받지 않고 X로 닫은 상태에서
  - **When** HUD의 `AttendanceButton`을 누르면
  - **Then** 팝업이 열리고, 1일차가 받을 칸이며, 수령 버튼이 켜져 있다. 수령하면 이슈 1과 같이 받는다.
- [x] **3-2. 받을 칸이 없을 때 열기**
  - **Given** 오늘 칸을 이미 받은 상태에서
  - **When** HUD의 `AttendanceButton`을 누르면
  - **Then** 팝업이 열리고, 받은 칸이 체크로 보이며, 메시지는 "내일 다시 출석해 주세요."이고, 수령 버튼이 꺼져 있다.
- [x] **3-3. 여러 번 열고 닫기**
  - **Given** 팝업을 HUD 버튼으로 열고 X로 닫기를 여러 번 반복한 뒤
  - **When** 다시 HUD 버튼으로 열면
  - **Then** 지금 상태가 그대로 그려진다.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | EditMode 완료 조건 없음 |
| 시나리오 | OK | EditMode 0개, Play 3개. 코드는 이슈 1(91cbf06)에서 이미 만듦 |
| Red | SKIP | EditMode 완료 조건 없음 |
| Green | SKIP | EditMode 완료 조건 없음 |
| 구현 | SKIP | 새로 바꿀 파일 없음 |
| 화면 연결 | OK | 연결할 칸 없음. HUD 프리팹과 GameScene의 `UI_AttendanceButton._button`, AttendanceManager, 팝업 칸 확인, 저장 없음 |
| Play 확인 | OK | 3개 PASS |
| 완료 조건 검증 | OK | Play 3/3, 공통 조건 OK |
| Refactor | SKIP | 이번 이슈에서 바뀐 코드 파일 없음 |
| 커밋 | OK | (이 커밋) |

### Play 확인에서 본 것

시험 계정: `autoloop-3-1-20261208162532@test.local`(3-1~3-3이 이어 씀). 버튼은 `onClick.Invoke()`로 눌렀다.

| 조건 | 결과 | 본 것 | 캡처 |
| --- | --- | --- | --- |
| 3-1 받을 칸이 있을 때 열기 | PASS | X로 닫은 뒤 HUD 버튼 → 팝업 열림, 1일차 받을 칸, 수령 버튼 켜짐. 수령하면 골드 34→134, 받은 칸 0→1. Console 오류 0 | `Docs/features/attendance/play/issue-3-1.png` |
| 3-2 받을 칸이 없을 때 열기 | PASS | 1일차 체크, 메시지 "내일 다시 출석해 주세요.", 수령 버튼 꺼짐. Console 오류 0 | `Docs/features/attendance/play/issue-3-2.png` |
| 3-3 여러 번 열고 닫기 | PASS | 5번 열고 닫은 뒤 다시 열어도 1/1 상태 그대로. Console 오류 0 | `Docs/features/attendance/play/issue-3-3.png` |
