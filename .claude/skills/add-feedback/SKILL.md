---
name: add-feedback
description: 카피바라 타격 때 재생되는 새 피드백 컴포넌트(IFeedback 구현)를 Assets/01_Script/Ingame/Feedback에 추가한다. "피드백 추가", "타격 시 화면 흔들기", "대미지 숫자 띄우기"처럼 클릭·자동 공격에 반응하는 연출을 새로 만들 때 쓴다.
---

# 새 피드백 추가

카피바라가 맞을 때 재생되는 연출을 `IFeedback`을 구현한 컴포넌트 하나로 추가한다.

## 먼저 읽을 것

- `CLAUDE.md`: 범위, 코드 규칙, 한국어 주석 규칙
- `Assets/01_Script/Ingame/Feedback/IFeedback.cs`: `PlayFeedback`의 현재 시그니처
- `Assets/01_Script/Ingame/Feedback/FeedbackContainer.cs`: 피드백을 찾고 부르는 방식
- 같은 폴더의 기존 피드백(`FlashFeedback`, `ScaleFeedback`, `SoundFeedback`): DOTween 사용법, 필드 배치, 주석 형식

## 작업 순서

1. **확인**: `PlayFeedback`의 매개변수(지금은 `ClickInfo`)로 무엇을 받을 수 있는지 확인한다. 새 연출에 필요한 참조(SpriteRenderer, Camera, 프리팹 등)와 조절값(세기, 시간 등)을 정리한다.
2. **멈출 지점**: `Capybara`, `FeedbackContainer`, `IFeedback`, `GameManager`, 기존 피드백 중 하나라도 바꿔야 연출이 된다면 **파일을 만들기 전에 멈추고** 무엇을 왜 바꿔야 하는지 사용자에게 알린다. 승인 없이 고치지 않는다.
3. **파일 생성**: `Assets/01_Script/Ingame/Feedback/<이름>Feedback.cs` 하나만 만든다. 클래스 이름은 파일 이름과 같게 하고 `MonoBehaviour, IFeedback`을 상속한다. `.meta`는 Unity가 만들게 둔다.
4. **검사**
   - 서식: 프로젝트 루트에서 실행한다. 종료 코드 0이면 통과다.
     ```
     dotnet format whitespace --folder --verify-no-changes --include Assets/01_Script/Ingame/Feedback/<이름>Feedback.cs
     ```
     실패하면 `--verify-no-changes`를 빼고 다시 돌려 고친 뒤 재검사한다.
   - 컴파일: `unity pipeline editors`로 이 프로젝트의 Editor가 `serverReachable`인지 본다. 연결돼 있으면 다시 컴파일(`mcp__unity-editor-mcp__script_recompile` 또는 `unity recompile`)하고 Console 상태(`console_status`/`console_get`의 `groundTruth.consoleErrors`, `compilationFailed`)를 확인한다. 이전 세션의 오래된 로그가 섞여 있을 수 있으니 groundTruth 값으로 판단한다.
   - 연결이 없으면 컴파일하지 않고 "컴파일 미확인"으로 보고한다.

## 구현 규칙

- `PlayFeedback`은 연출만 한다. 골드나 게임 데이터를 바꾸지 않는다.
- 다른 피드백, `Capybara`, `GameManager`를 참조하지 않는다.
- 조절값은 기본값을 둔 `[SerializeField] private` 필드로 두고, `[Header]`로 무엇을 조절하는지 적는다.
- 고정된 참조(`GetComponent`, `Camera.main` 등)는 `Awake`에서 한 번 찾아 필드에 둔다. `PlayFeedback` 안에서 매번 찾지 않는다.
- 같은 대상의 Tween을 다시 시작할 때는 `DOKill()`로 이전 Tween을 끊고, `Awake`에서 저장해 둔 기준값(원래 위치·크기·색)으로 되돌린 뒤 시작한다. 연타해도 값이 누적되어 어긋나지 않아야 한다.
- 필수 Inspector 칸이 비어 있으면 조용히 건너뛰지 않는다. `Awake`에서 `Debug.LogError($"{name}: <칸 이름>이 비어 있습니다.", this)`처럼 알리고, 같은 오브젝트에 있어야 하는 컴포넌트는 `[RequireComponent]`로 강제한다.
- 씬과 프리팹은 건드리지 않는다. 붙이는 일은 사용자에게 안내만 한다.
- CLAUDE.md 코드 규칙을 지킨다: `_camelCase` 필드, Unity 메서드에 `private`, 새 줄 중괄호, 공백 4칸, 클래스 위 한 줄 한국어 주석과 메서드 안 단계별 한국어 주석.
- 쓰지 않는 `using`은 남기지 않는다.

## 보고할 것

- 새로 만든 파일 경로와, 기존 파일을 바꿨는지 여부(바꾸지 않았어야 정상)
- 서식 검사 결과, 컴파일과 Console 확인 여부와 결과(또는 "컴파일 미확인"과 그 이유)
- 사용자가 Editor에서 할 일
  - 붙일 오브젝트: `FeedbackContainer`가 `GetComponentsInChildren<IFeedback>()`으로 찾으므로 `FeedbackContainer`가 있는 카피바라 오브젝트나 그 자식
  - 연결할 Inspector 칸과 넣을 값
  - Play에서 클릭·자동 공격 때 보일 동작
