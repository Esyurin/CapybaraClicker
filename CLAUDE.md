# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 게임

세로 화면(1080×2400) 2D 클리커다. 카피바라를 눌러 골드를 벌고, 골드로 업그레이드를 산다.

- 에디터: Unity 6000.3.22f1 (`ProjectSettings/ProjectVersion.txt`)
- 렌더링: URP 2D Renderer (`Assets/Settings/UniversalRP.asset`, `Assets/Settings/Renderer2D.asset`)
- 씬: 씬은 Assets/00_Scene의 LoginScene(빌드 0번)과 GameScene(빌드 1번) 둘이다. 게임은 LoginScene에서 시작한다.
- 에디터 연결: `Packages/manifest.json`에 `com.unity.pipeline`이 있다.

## 범위

- 만드는 것: 카피바라 클릭, 오리 자동 공격, 골드와 젬, 손맛 연출과 대미지 플로터(대미지 숫자·타격 이펙트는 오브젝트 풀링), 업그레이드 5종, 이메일 로그인과 회원가입, 출석체크 7칸, 피버(수동 클릭 게이지와 클릭 대미지 배수), 게임 서버 저장
- 만들지 않는 것: 동료 3종과 동료 탭, 상점·결제·광고, 룰렛·퀘스트, 랭킹·공지·펀챗, 소셜 로그인, 보너스 카피바라, 통계 화면
- 요청에 없는 기능은 추가하지 않는다.

## 용어

| 기획의 말 | 코드 이름 |
| --- | --- |
| 카피바라 | Capybara |
| 오리의 자동 공격 | AutoClicker |
| 골드·젬 | CurrencyType.Gold, CurrencyType.Gem |
| 재화 | Currency |
| 클릭 파워·자동 파워 | ClickPower, AutoPower |
| 업그레이드 | UpgradeType, UpgradeSpec |
| 계정 | Account, PlayerId |
| 출석 | AttendanceManager |

## 파일 자리

- 새 에셋은 `Assets` 아래의 기존 번호 폴더(`00_Scene`~`07_Data`)에 둔다. 스크립트는 `Assets/01_Script`, 기획 값은 `Assets/07_Data`에 둔다.
- `Assets/04_Animation`의 클립과 Animator Controller는 요청 없이 고치지 않는다.
- GameScene의 루트에는 Main Camera와 Global Light 2D가 있다.
- 새 오브젝트는 맞는 묶음 아래에 둔다. 단, 씬이 바뀌어도 남는 `AccountManager`는 `DontDestroyOnLoad`를 쓰므로 `LoginScene`의 루트에 둔다.
- Unity가 생성한 파일과 폴더(`*.csproj`, `*.sln`, `Library`, `Temp`, `Logs`, `UserSettings`)는 손으로 고치지 않는다.
- 씬·프리팹 수정과 에셋 이동은 Unity Editor에서 하고, `.meta` 파일은 에셋과 함께 관리한다.

## UI

- 코드로 UI를 새로 만들지 않는다.
- uGUI와 TextMeshPro를 사용하고, 세로 화면에서 배치를 확인한다.

## 입력

- 신형 Input System만 쓴다 (Player Settings의 Active Input Handling도 Input System 전용). 누름은 `Pointer.current`로 받고 `Input.GetMouseButtonDown`은 쓰지 않는다.
- 액션 파일은 `Assets/Settings/InputSystem_Actions.inputactions`다.
- uGUI의 EventSystem에는 `InputSystemUIInputModule`을 쓴다.

## 코드 규칙

Microsoft .NET 코딩 컨벤션을 따른다.

| 대상 | 규칙 | 예 |
| --- | --- | --- |
| 클래스·메서드·프로퍼티·이벤트 | PascalCase | Capybara, Hit, ClickPower |
| private 필드 | _camelCase | _clickPower |
| 매개변수·지역 변수 | camelCase | damage |
| const·static readonly | PascalCase | MaxLevel |
| 인터페이스 | I + PascalCase | IFeedback |
| 들여쓰기 | 공백 4칸 | |
| 중괄호 | 새 줄에서 연다 | |

Unity에서 더 지키는 것:

- 인스펙터로 내보낼 필드는 `[SerializeField] private _camelCase`로 쓴다. public 필드를 쓰지 않는다.
- `Awake`, `Update` 같은 Unity 메서드에도 `private`을 적는다.
- 코드에 한국어 주석을 단다. 클래스 위에 무엇을 하는 클래스인지 한 줄, 메서드 안에는 단계마다 한 줄을 적는다.
- 매니저 싱글톤은 `SingletonBehaviour<T>`를 상속한다. 초기화는 `Awake` 대신 `OnAwake`를 재정의해 넣는다.

## 인게임 구조

- 대미지는 모두 `Capybara.Hit(ClickInfo)` 한 곳으로 들어간다. 입력을 받는 클래스는 `ClickInfo`를 만들어 `Hit`에 넘기기만 하고, 골드를 직접 바꾸거나 연출을 직접 부르지 않는다.
- 재화는 `CurrencyManager`로만 바꾼다. 화면은 `CurrencyManager`의 이벤트를 구독해 바뀔 때만 다시 그리고, `Update`에서 값을 읽지 않는다.
- 새 연출을 추가할 때는 `IFeedback` 구현 컴포넌트를 더하고 `Capybara`, `FeedbackContainer`, `IFeedback`을 고치지 않는다. 순서는 `add-feedback` Skill을 따른다.
- 화면에 보이는 큰 숫자는 `ToFormattedString()`으로 적는다.
- C# 파일을 만들거나 고친 뒤에는 `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 돌려 통과시킨다.

## 작업 방식

- 요청받은 범위 밖의 파일을 고치지 않는다.
- 코드를 고친 뒤에는 Console에 컴파일 오류가 없는지 확인한다.
- `4.Domain`이나 명세 코드를 고친 뒤에는 EditMode 테스트를 돌려 모두 통과해야 끝난 것이다. 테스트가 실패하면 테스트를 고치지 말고 어떤 테스트가 왜 실패했는지 알린다.
- 테스트는 `Assets/01_Script/Tests/Editor`에 둔다.
