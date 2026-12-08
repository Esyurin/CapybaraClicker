# 이슈 2. 팝업 누름이 카피바라에 닿지 않게 하기: 시그니처와 테스트 시나리오

- **근거 문서:** `Docs/features/attendance/issues.md` 이슈 2, `Docs/features/attendance/prd.md` ADR-11, `Docs/features/attendance/spec-fixed.md` 4.2, 6절
- **상태:** 시그니처 자율 루프 승인(2026-12-08), 시나리오 자율 루프 승인(2026-12-08)

## 1. 시그니처

> 자율 루프 승인(2026-12-08). 구현 코드가 아니라 선언만 적는다.

### 1.1 파일 자리

경로는 `Assets/01_Script/` 기준이다.

| 파일 | 계층 | 새로 만듦 / 멤버 더함 |
| --- | --- | --- |
| `Ingame/Click/Clicker.cs` | Ingame | 멤버 더함(private만) |

- **새 파일:** 없다. 테스트 파일도 만들지 않는다(EditMode 완료 조건 없음).
- **씬·프리팹:** 고치지 않는다. GameScene과 LoginScene의 `EventSystem`에는 이미 `InputSystemUIInputModule`이 붙어 있다.

### 1.2 선언

공개 선언 변화 없음. `Clicker`의 공개 멤버, Inspector 칸, 클래스 이름은 그대로이고, 아래 private 멤버와 `using`만 더한다.

```csharp
// 더하는 using
using System.Collections.Generic;   // List<RaycastResult>
using UnityEngine.EventSystems;     // EventSystem, PointerEventData, RaycastResult

// 누름 위치에 UI가 없을 때만 카피바라를 찾아 ClickInfo를 만들어 Hit에 넘기는 입력 클래스
public class Clicker : MonoBehaviour
{
    private Camera _mainCamera;                                                  // 기존
    private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>(); // 더함. UI 레이캐스트 결과를 담아 다시 쓰는 목록

    private void Awake();                                                        // 기존
    private void Update();                                                       // 바뀜. 누름 위치를 읽은 뒤, Physics2D 검사 전에 IsPointerOverUi로 UI 위 누름이면 돌아간다
    private bool IsPointerOverUi(Vector2 screenPosition);                        // 더함. EventSystem.current.RaycastAll로 이번 프레임의 누름 위치에 UI가 있는지 본다
}
```

- **`Update`의 순서:** 누름 확인 → 화면 좌표 읽기 → `IsPointerOverUi(screenPosition)`이 `true`면 돌아감 → (기존) 월드 좌표, `Physics2D.OverlapPoint`, `Capybara` 확인, `ClickInfo`를 만들어 `Hit`.
- **`IsPointerOverUi`:** `new PointerEventData(EventSystem.current) { position = screenPosition }`로 `EventSystem.current.RaycastAll(eventData, _uiRaycastResults)`를 부르고, 결과가 하나라도 있으면 `true`다.
- **바꾸지 않는 것:** `ClickInfo`, `Capybara.Hit`, `AutoClicker`. `Clicker`는 여전히 `ClickInfo`를 만들어 `Hit`에 넘기기만 한다.

### 1.3 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `Clicker.Update` | `Pointer.current`가 `null`이거나 이번 프레임에 누르지 않음 | 기존과 같이 아무것도 하지 않음 |
| `Clicker.Update` | 누름 위치에 `raycastTarget`이 켜진 UI 그래픽이 있음(팝업 버튼, 팝업 판넬, HUD, 업그레이드 버튼) | `Physics2D` 검사 없이 돌아감. `Hit`을 부르지 않음 |
| `Clicker.Update` | 누름 위치의 UI 그래픽이 `raycastTarget`을 끔 | UI로 보지 않고 기존처럼 카피바라 검사 |
| `Clicker.Update` | 팝업이 `_canvas.enabled = false`로 숨겨짐 | 숨은 캔버스의 그래픽은 `depth == -1`이라 레이캐스트에서 빠짐. UI로 보지 않음 |
| `Clicker.IsPointerOverUi` | `EventSystem.current`가 `null` | 예외 없이 `false`. UI가 없으므로 기존처럼 카피바라 검사 |
| `Clicker.IsPointerOverUi` | 씬에 `GraphicRaycaster`가 없음 | 결과가 비어 `false` |

### 1.4 정한 ADR TODO

- **ADR-11 UI 위 누름 판정 방법:** 잠정안 `EventSystem.current.IsPointerOverGameObject(pointerId)` 대신, 누른 화면 좌표로 `EventSystem.current.RaycastAll`을 직접 불러 결과가 있으면 무시한다.
  - **근거 1, 잠정안은 지난 프레임 상태를 읽을 수 있음:** `com.unity.inputsystem`(1.20.0)의 `InputSystemUIInputModule.IsPointerOverGameObject(int)`는 `m_PointerStates[...].eventData.pointerEnter != null`만 본다. `pointerEnter`는 `Process()`(= `EventSystem.Update`) 안의 `ProcessPointerMovement`에서만 바뀐다. 이 메서드의 주석도 "`EventSystem.Update`보다 먼저 부르면 지난 프레임 상태를 읽는다"고 적는다.
  - **근거 2, 실행 순서가 정해지지 않음:** `com.unity.ugui`(2.0.0)의 `EventSystem`에도 `Clicker`에도 `DefaultExecutionOrder`가 없다. `Clicker.Update`가 `EventSystem.Update`보다 먼저 돌 수 있다. 마우스는 누르기 전 프레임의 호버 상태로 대개 맞지만, 터치는 누른 프레임에 그 터치의 `pointerEnter`가 아직 없어서 `false`가 나오고 카피바라가 맞는다. 세로 화면 모바일 게임이라 터치가 주 입력이다.
  - **근거 3, 포인터 ID 문제가 사라짐:** `Pointer.current`는 마우스면 장치 ID, 터치면 `Touchscreen` 장치 ID를 주고, 모듈은 `GetPointerStateIndexFor`의 대체 검색으로 이를 맞춘다. `RaycastAll`은 좌표만 쓰므로 이 대응에 기대지 않는다.
  - **근거 4, 결과가 UI만 담음:** GameScene과 LoginScene에는 `Physics2DRaycaster`·`PhysicsRaycaster`가 없다(씬 파일에 해당 스크립트 GUID가 없음). 그래서 `RaycastAll`의 결과는 `GraphicRaycaster`의 UI 결과뿐이고, 결과가 있으면 곧 UI 위 누름이다. `GraphicRaycaster`는 `raycastTarget`이 꺼졌거나 `depth == -1`(캔버스가 꺼짐)인 그래픽을 빼므로, 숨긴 팝업은 누름을 막지 않는다.
  - **고르지 않은 안:** `IsPointerOverGameObject`를 쓰고 `Clicker`에 `[DefaultExecutionOrder]`를 붙여 `EventSystem` 뒤에 돌리기. 실행 순서라는 숨은 약속이 하나 더 생기고, 같은 결과를 `RaycastAll`이 순서 없이 낸다.
  - **최종 확인:** Play 단계에서 3절 2-1~2-5로 확인한다. 마우스(에디터)와 터치(Device Simulator 또는 기기)에서 모두 본다. Play에서 어긋나면 이 결정을 다시 연다.
  - **PRD:** ADR-11의 Decision, Alternatives, Consequences를 이 내용으로 채워야 한다(공통 완료 조건). 이 문서는 PRD를 고치지 않는다.

## 2. 테스트 시나리오

> 자율 루프 승인(2026-12-08).

없음(EditMode 완료 조건 없음, 입력과 EventSystem에 묶임).

- **이유:** `issues.md` 이슈 2의 「EditMode 테스트」 완료 조건이 "없음"이다. 바뀌는 코드는 `Pointer.current`, `EventSystem.current`, `Physics2D`에 묶인 MonoBehaviour 하나뿐이고, 순수 C# 타입이 없다.
- **완료 조건 대조:** 대조할 EditMode 완료 조건이 없다. 시나리오로 덮지 못한 조건도 없다.
- **시나리오로 만들지 않은 타입:** `Clicker`. 입력과 EventSystem에 묶여 있어 아래 「Play로 확인」에서 확인한다.

## 3. Play로 확인

> `issues.md` 이슈 2에서 옮겼다. EditMode 테스트로 확인할 수 없어 시나리오로 만들지 않았다.

- [x] **2-1. 팝업 버튼 누름** (해당 없음: 지금 배치에서 버튼이 카피바라와 겹치지 않음, 사람 결정 2026-12-08)
  - **Given** 팝업의 수령 버튼이나 X 버튼이 카피바라 위에 겹쳐 있을 때
  - **When** 그 버튼을 누르면
  - **Then** 버튼만 동작하고, 카피바라는 맞지 않는다(대미지 숫자, 타격 이펙트, 골드 증가가 없다).
- [x] **2-2. 팝업 빈 곳 누름** (사람이 Game View에서 확인 2026-12-08)
  - **Given** 팝업 판넬이 카피바라를 덮고 있을 때
  - **When** 판넬의 빈 곳을 누르면
  - **Then** 카피바라는 맞지 않는다.
- [x] **2-3. HUD·업그레이드 버튼 누름** (해당 없음: 지금 배치에서 버튼이 카피바라와 겹치지 않음, 사람 결정 2026-12-08)
  - **Given** 팝업이 닫혀 있고 HUD나 업그레이드 버튼이 카피바라와 겹쳐 있을 때
  - **When** 그 버튼을 누르면
  - **Then** 카피바라는 맞지 않는다.
- [x] **2-4. 카피바라 직접 누름** (사람이 Game View에서 확인 2026-12-08)
  - **Given** 팝업이 닫혀 있을 때
  - **When** UI가 없는 곳의 카피바라를 누르면
  - **Then** 이전처럼 맞고 골드가 는다.
- [x] **2-5. 자동 공격 유지**
  - **Given** 팝업이 열려 있을 때
  - **When** 몇 초 기다리면
  - **Then** 오리의 자동 공격(`AutoClicker`)은 계속 카피바라를 때린다.

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | EditMode 완료 조건 없음 |
| 시나리오 | OK | EditMode 0개, Play 5개. ADR-11은 `EventSystem.RaycastAll`로 정함 |
| Red | SKIP | EditMode 완료 조건 없음 |
| Green | SKIP | EditMode 완료 조건 없음 |
| 구현 | OK | `Clicker.cs`에 UI 위 누름 무시 추가. lint OK, EditMode 64/64 |
| 화면 연결 | OK | 연결할 칸 없음. Clicker, InputSystemUIInputModule, GraphicRaycaster, raycastTarget 9곳 확인, 저장 없음 |
| Play 확인 | OK (사람 확인) | 루프: 2-5 PASS, 2-1~2-4 판단 불가로 STOP. 사람: 2-2·2-4 PASS, 2-1·2-3 해당 없음 |
| 완료 조건 검증 | OK | Play 5/5. 공통 조건 PRD ADR-11 갱신은 PARTIAL(PRD는 아직 TODO) |
| Refactor | OK | 2개 고침(쓰지 않는 using 지움, 단계 주석 추가), 64/64. 동작 변화 없어 Play 재확인 생략 |
| 커밋 | OK | (이 커밋) |

### Play 확인에서 본 것

| 조건 | 결과 | 본 것 | 캡처 |
| --- | --- | --- | --- |
| 2-1 팝업 버튼 누름 | 해당 없음 | 수령 버튼 (303,451)-(776,616)과 X 버튼 (468,190)-(619,337)이 카피바라 (227,1285)-(916,1777)와 겹치지 않아 Given이 성립하지 않음. 참고로 X 버튼 누름으로 팝업은 닫혔고 골드와 대미지 플로터는 그대로였음 | `Docs/features/attendance/play/issue-2-1.png` |
| 2-2 팝업 빈 곳 누름 | PASS(사람) | (571,1531)은 팝업 배경 위이면서 카피바라 위. 누른 뒤 골드 114→114, 플로터 0. 하지만 시뮬레이션 누름이 `Clicker.Update`에 닿지 않아(2-4) 원인을 가릴 수 없음 | `Docs/features/attendance/play/issue-2-2.png` |
| 2-3 HUD·업그레이드 버튼 누름 | 해당 없음 | 팝업 밖의 raycastTarget 그래픽 가운데 카피바라와 겹치는 것이 없음(8px 격자) | `Docs/features/attendance/play/issue-2-3.png` |
| 2-4 카피바라 직접 누름 | PASS(사람) | `runtime simulate_pointer`와 `InputSystem.QueueStateEvent` 모두 PlayerLoop Update 단계의 `Pointer.current`에 누름이 보이지 않음. 골드 127→127 | `Docs/features/attendance/play/issue-2-4.png` |
| 2-5 자동 공격 유지 | PASS | 팝업이 열린 채 약 4.4초 동안 골드 115→120(약 1초에 +1), Console 오류 0 | `Docs/features/attendance/play/issue-2-5.png` |

## 자율 루프 STOP

- **일시:** 2026-12-08 16:05
- **단계:** Play 확인
- **이유:** 판단 불가(FAIL 아님).
  - **Given 불성립(2-1, 2-3):** GameScene 배치에서 팝업 버튼, HUD 버튼, 업그레이드 버튼이 카피바라 콜라이더와 겹치지 않는다. 카피바라 위의 UI는 팝업 전체 화면 배경 하나뿐이다.
  - **누름을 만들 수 없음(2-2, 2-4):** `runtime simulate_pointer`의 누름은 UI 모듈에는 닿지만(X 버튼으로 팝업이 실제로 닫힘), `Clicker.Update`가 도는 PlayerLoop Update 단계의 `Pointer.current`에는 보이지 않는다. `script eval`의 `InputSystem.QueueStateEvent`도 같았다. 그래서 카피바라를 직접 눌러도 맞지 않아, "UI 위 누름 무시"를 가릴 수 없다.
  - **참고:** Play를 GameScene이 열린 채 시작하면, 로그인 전에 매니저 3개가 "로그인한 이메일이 없어 LoginScene을 엽니다" 경고를 낸다(조건 확인 전, 조건 커서 밖).
- **사람이 정할 것:**
  - 2-1~2-4를 사람이 Game View에서 직접 눌러 확인할지, 루프가 쓸 수 있는 입력 주입 방법(예: Input System 테스트용 `InputTestFixture`를 쓰는 PlayMode 테스트)을 정할지
  - 2-1과 2-3의 Given(버튼이 카피바라와 겹침)이 지금 배치에서 성립하지 않는데, 조건을 그대로 둘지
- **마지막 결과 JSON:** Play 확인 서브에이전트의 JSON. `status` STOP, `checks` 5개(2-5만 PASS), `test_accounts` `autoloop-2-1-20261208155354@test.local`, `playmode_stopped` true
- **남은 변경:** 커밋하지 않았다. `git status`에 `Clicker.cs`, `issue-2.md`, 캡처 5개

### STOP 뒤 사람 확인 (2026-12-08)

- **2-2, 2-4:** 사람이 Game View에서 직접 눌러 확인했다. 팝업 빈 곳을 누르면 카피바라가 맞지 않고, 팝업을 닫고 카피바라를 직접 누르면 맞고 골드가 는다. PASS
- **2-1, 2-3:** 해당 없음으로 닫는다. 지금 배치에서는 버튼이 카피바라와 겹치지 않는다.
- 루프는 완료 조건 검증부터 이어서 한다.
