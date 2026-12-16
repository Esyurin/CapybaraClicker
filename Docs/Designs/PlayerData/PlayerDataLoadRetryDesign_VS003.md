# 재시도까지 모두 실패하면 재시작 팝업을 띄우고 LoginScene을 다시 연다 설계 (VS-003)

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드)
- **근거 문서:** `Docs/Tasks/PlayerDataLoadRetryTasks.md` VS-003(T-013~T-017), `Docs/Specs/PlayerDataLoadRetrySpec.md`(FR-007, FR-008, FR-009, FR-010, FR-011, EC-006, EC-007, EC-008, AC-006, AC-007, AC-008, AC-009, AC-010, NFR-003), `Docs/ADR/PlayerDataLoadRetry/001-RetryFlowInUseCase.md`
- **승인:** 2026-12-16
- **개요 문서:** [진행 데이터 로드 실패 처리 설계 개요](PlayerDataLoadRetryDesign.md)
- **이전 설계:** [VS-002 1·2·4초 간격으로 3번 다시 시도하고 횟수를 보인다](PlayerDataLoadRetryDesign_VS002.md). 이 문서는 VS-002 구현(커밋 `29c7de5`)의 실제 코드를 기준으로 한다.
- **다음 설계:** [VS-004 서버가 답하지 않으면 5초 뒤 실패로 보고, 경고 3번·오류 1번만 남긴다](PlayerDataLoadRetryDesign_VS004.md)

## 1. 기능 개요 및 요구사항

진행 데이터 로드가 재시도까지 모두 실패하면, 로그인 화면으로 돌아오는 대신 재시작 안내 팝업을 띄운다. 사용자는 팝업의 "다시 시작" 버튼으로만 빠져나갈 수 있고, 누르면 로그아웃한 뒤 LoginScene을 처음부터 다시 연다.

- **시작 조건:** 로그인 화면의 로드 유스케이스가 "모두 실패"를 돌려준다(첫 시도 + 재시도 3번 실패).
- **정상 동작:**
  - 팝업이 뜬다. 본문은 "진행 데이터를 불러오지 못했습니다. 잠시 후 게임을 다시 시작해 주세요.", 버튼은 "다시 시작" 하나다(FR-007).
  - 팝업이 떠 있는 동안에는 팝업의 다시 시작 버튼만 누를 수 있다. 팝업 밖을 눌러도 아무 일도 없고 팝업은 그대로다(FR-008, EC-006).
  - 다시 시작을 누르면 그 버튼이 바로 꺼지고, 로그아웃한 뒤 LoginScene이 다시 열린다(FR-009). 빠르게 여러 번 눌러도 씬은 한 번만 열린다(EC-007).
  - 다시 연 LoginScene은 처음 켰을 때와 같다. 입력 칸이 비어 있고, 안내 글이 없고, 로그인 버튼이 꺼져 있다. 씬이 바뀌어도 남는 매니저(계정, 진행 데이터)는 하나씩이고, 로그인 상태가 비어 있다(EC-008, AC-007).
- **종료 조건:** LoginScene이 다시 열린다.
- **제약:**
  - 진행 데이터를 받지 못한 채 GameScene을 열지 않는다(FR-010, AC-009).
  - 팝업은 코드로 만들지 않고 `UI_Login` 프리팹에 Editor로 만든다(FR-011, AC-008).
  - 1080×2400에서 팝업이 잘리지 않고 읽힌다(NFR-003, AC-010 팝업 부분).
- **제외 범위:**
  - 앱 종료(Spec Out of Scope)
  - 응답 대기 시간 5초 제한과 로그 수준 구분(VS-004). 이 VS까지는 실패할 때마다 공용 서버 요청이 Console 오류를 남기고, 유스케이스도 경고를 남긴다.

## 2. 기존 코드 분석 및 변경 범위

기존 구조는 [개요 문서](PlayerDataLoadRetryDesign.md) 2장에 있다. 아래는 VS-002 구현 뒤의 코드와 에셋에서 이 VS와 관련된 사실이다.

**확인한 사실**

- **`UI_Login.OnLoginButtonClicked`의 로드 결과 처리 (VS-002)**
  - 로드 유스케이스를 기다린 뒤, 취소되면 조용히 끝내고, 화면이 사라졌으면 끝낸다.
  - 결과가 거짓이면 임시 동작을 한다. 처리 중을 풀고(`SetBusy(false)`), 불러오는 중 표시를 거짓으로 되돌리고, 로그인 버튼을 켜고, "진행 데이터를 불러오지 못했습니다."를 보인다. 이 VS에서 지울 부분이다.
  - 결과가 참이면 씬 로딩 코루틴을 시작한다.
- **`UI_Login`의 잠금 상태:** 처리 중이면 덮개(`BusyOverlay`, 전체 화면 Image, Raycast Target 켬)가 켜지고, 로그인 패널의 `CanvasGroup.interactable`이 거짓이 된다. 불러오는 중 표시(`_isLoading`)가 참이면 로그인 버튼 누름과 입력 확인이 무시된다. 점 애니메이션 코루틴은 덮개가 켜져 있는 동안 계속 돈다.
- **`UI_Login.Start`:** 안내 글을 비우고, 로그인 패널만 켜고 로딩 패널을 끄고, 버튼과 입력 칸을 구독하고, 입력 확인으로 로그인 버튼을 맞춘다. 빈 입력이면 로그인 버튼이 꺼진다. **`OnDestroy`**는 null 확인 뒤 구독을 끊는다. 덮개처럼 프리팹에서 꺼 둔 오브젝트는 `Start`에서 따로 끄지 않는다.
- **`AccountManager.SignOut()`:** 인증 서비스의 로그아웃(`ServerAuthService.SignOut`, 지금은 비어 있음)을 부르고 이메일을 비운다. `IsSignedIn`은 이메일이 null이 아니면 참이다.
- **`SingletonBehaviour<T>.Awake`:** 이미 인스턴스가 있으면 새로 생긴 쪽의 게임 오브젝트를 지운다. `AccountManager`와 `PlayerDataManager`는 `OnAwake`에서 `DontDestroyOnLoad`를 부른다.
- **LoginScene 루트:** `Main Camera`, `--- Manager ---`, `--- UI ---`(아래에 `UI_Login`, `EventSystem`), `AccountManager`, `PlayerDataManager`. 두 매니저는 루트에 있다. LoginScene은 빌드 0번이다.
- **`UI_Login` 프리팹:**
  - 루트가 Canvas이고 Canvas Scaler 기준 해상도는 1080×2400, Match 0.5다.
  - 자식 순서: `Background`, `Header`, `LoginPanel`(CanvasGroup), `BusyOverlay`(꺼짐, 검정 α0.5, 아래에 `BusyText`), `LoadingPanel`(꺼짐).
  - 글꼴은 `ONE-Mobile-POP SDF`이다. 로그인 버튼은 `Login_Button_Yellow`(834×186) 스프라이트, 버튼 글은 흰색 75다.
- **`Attend_PopupFrame` 스프라이트 (`Assets/03_Sprite/UI/Attendance/Attend_PopupFrame.png`)**
  - 1007×1658. 위 주황 띠 약 155px, 아래 주황 띠 약 230px, 가운데 베이지, 모서리가 둥글다.
  - 지금 9-slice 테두리가 없다(`spriteBorder` 모두 0).
  - `UI_AttendancePopup.prefab`과 `UI_AttendanceNotice.prefab`이 Simple 방식(`m_Type: 0`)으로 쓴다. Simple 방식은 테두리 값을 쓰지 않으므로, 테두리를 넣어도 두 프리팹의 모양은 바뀌지 않는다.

**변경 대상**

| 대상 | 종류 | 내용 |
| --- | --- | --- |
| [`Assets/01_Script/UI/Login/UI_Login.cs`](../../../Assets/01_Script/UI/Login/UI_Login.cs) | 수정 | 재시작 팝업 필드·표시·다시 시작 추가, VS-002 임시 동작 제거 |
| `Assets/02_Prefab/UI/UI_Login.prefab` | 수정 (Editor) | `RestartPopup` 오브젝트 추가, 필드 연결 |
| `Assets/03_Sprite/UI/Attendance/Attend_PopupFrame.png` | 임포트 설정 (Editor) | 9-slice 테두리 값만 넣음 |

`AccountManager`, `PlayerDataManager`, `SingletonBehaviour`, 로드 유스케이스, LoginScene은 바꾸지 않는다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant UI as UI_Login
    participant UC as LoadPlayerDataUseCase
    participant AM as AccountManager
    participant SM as SceneManager
    UI->>UC: Execute (VS-002)
    UC-->>UI: false (4번 모두 실패)
    UI->>UI: ShowRestartPopup (덮개·잠금은 그대로)
    Note over UI: 사용자가 다시 시작을 누름
    UI->>UI: OnRestartButtonClicked (버튼 끔)
    UI->>AM: SignOut
    UI->>SM: LoadScene(LoginScene)
    Note over SM: 새 UI_Login.Start, 중복 매니저는 스스로 지워짐
```

- **흐름 1 (준비):** 로그인 화면이 시작할 때 다시 시작 버튼을 구독하고, 사라질 때 끊는다. 팝업은 프리팹에서 꺼 둔 상태로 시작한다.
- **흐름 2 (팝업 표시):** 로드 유스케이스가 거짓을 돌려주면 재시작 팝업을 켠다. 덮개, 로그인 패널 잠금, 불러오는 중 표시는 그대로 둔다. 팝업은 `UI_Login`의 마지막 자식이라 덮개 위에 그려지고, 팝업의 전체 화면 배경이 팝업 밖의 누름을 받아 막는다. 키보드 쪽은 두 겹으로 막힌다. 로그인 버튼을 누를 때 그 버튼이 꺼지면서 선택이 풀려, 팝업이 뜰 때는 선택된 UI가 없다. 그래서 방향키와 Enter가 갈 곳이 없다. 무엇이 선택되더라도 로그인 패널은 `CanvasGroup`으로 잠겨 있어 입력 칸·버튼·링크가 키보드 입력을 받지 않는다. 그래서 누를 수 있는 것은 팝업의 다시 시작 버튼뿐이다(FR-008).
  - 덮개의 점 애니메이션은 팝업 뒤에서 계속 돈다. 처리 중 글은 화면 가운데에 있어 팝업 창에 가려지므로, 코드를 늘려 따로 멈추지 않는다.
- **흐름 3 (다시 시작):** 다시 시작 버튼을 누르면, 먼저 그 버튼을 꺼서 다음 누름이 오지 않게 한다(EC-007). 그다음 로그아웃하고 LoginScene을 다시 연다.
- **흐름 4 (다시 연 LoginScene):** 새 씬의 `UI_Login`은 프리팹의 새 인스턴스라 팝업과 덮개가 꺼져 있고, 처리 중 상태도 처음 값이다. `Start`가 안내 글을 비우고 로그인 버튼을 끈다. 새 씬의 두 매니저는 `Awake`에서 기존 인스턴스를 보고 스스로 지워지므로, 매니저는 하나씩만 남는다. 로그인 상태는 흐름 3에서 비웠다(EC-008). 이 흐름은 코드를 더하지 않고 확인만 한다.

상태 소유권은 바뀌지 않는다. 로그인 상태는 `AccountManager`가, 팝업 표시 여부는 `UI_Login`(팝업 오브젝트의 활성 상태)이 갖는다.

## 4. 단계별 구현 가이드

### 4.1 선행 준비: 창 스프라이트에 9-slice 테두리를 넣는다 (Editor)

`Assets/03_Sprite/UI/Attendance/Attend_PopupFrame.png`를 선택하고 Sprite Editor를 연다. 테두리를 **L 45, B 235, R 45, T 160** 정도로 넣는다. 위·아래 주황 띠와 둥근 모서리(반지름 약 40px)가 테두리 안에 들어가고, 가운데 베이지만 늘어나게 하는 값이다. Sprite Editor에서 네 모서리의 곡선이 테두리 선 안쪽에 들어가는지 확인하고, 벗어나면 값을 조금 키운다. Apply로 저장한다. Simple 방식으로 쓰는 출석 팝업 두 곳은 바뀌지 않는다. 바뀌는 파일은 이 스프라이트의 `.meta`뿐이다.

### 4.2 흐름 1~2: 팝업 오브젝트를 만든다 (Editor, `UI_Login.prefab`)

`UI_Login.prefab`을 Prefab Mode로 열고, 루트 `UI_Login` 아래 **마지막 자식**으로 다음을 만든다. 마지막 자식이어야 덮개와 로딩 패널보다 위에 그려진다.

- **`RestartPopup`** (꺼 둔다)
  - RectTransform을 부모 전체로 늘린다(Stretch, 여백 0).
  - `Image`: 스프라이트 없음, 검정 α 0.5 정도, **Raycast Target 켬**. 팝업 밖의 누름을 받아 막는다(EC-006).
  - **`Window`**
    - `Image`: `Attend_PopupFrame`, Image Type **Sliced**, Raycast Target 켬.
    - 가운데 정렬, 약 900×900.
    - **`MessageText`** (TextMeshProUGUI)
      - 글꼴 `ONE-Mobile-POP SDF`, 진한 갈색(로딩 글과 같은 RGB 0.243, 0.204, 0.149 정도), 가운데 정렬, 크기 50 안팎.
      - 베이지 영역(위 띠 아래, 아래 띠 위)에 맞춘다. 약 780×450.
      - 글은 FR-007 문구를 쓰되, 두 문장 사이의 공백 자리에서 줄을 바꾼다: "진행 데이터를 불러오지 못했습니다." / "잠시 후 게임을 다시 시작해 주세요." 화면에 보이는 줄만 바뀌고 문구는 같다.
      - Raycast Target 끔.
    - **`RestartButton`** (Button)
      - `Image`: `Login_Button_Yellow`, 약 600×134(원본 비율 유지), 아래 주황 띠 안의 가운데.
      - 자식 `Text`(TextMeshProUGUI): "다시 시작", 흰색, 글꼴 `ONE-Mobile-POP SDF`, 크기 60 안팎, 가운데 정렬, Raycast Target 끔.
      - Button의 Interactable은 켜 둔다(기본값).

`RestartPopup`도 덮개처럼 프리팹에서 꺼 둔 상태로 시작하므로, `Start`에서 따로 끄지 않는다.

1080×2400 Game 뷰에서 글이 잘리거나 넘치지 않는지 본다. 프리팹을 저장한 뒤, LoginScene의 `UI_Login` 인스턴스에 이 오브젝트들에 대한 오버라이드가 없는지 확인한다.

### 4.3 흐름 1: 필드를 더하고 버튼을 구독한다 (`UI_Login`)

4.3에서 `Start`에 넣는 구독은 4.5에서 선언하는 다시 시작 처리 메서드를 가리킨다. 4.3~4.5의 코드 변경을 한 번에 끝낸 뒤 Editor로 돌아가 컴파일한다. 필드 연결은 새 필드 선언까지만 저장해 컴파일한 뒤 해도 되고, 4.5까지 끝낸 뒤 해도 된다.

**새 선언** (`UI_Login.cs`)

```csharp
// 다시 시작을 누르면 다시 열 씬 이름.
private const string LoginSceneName = "LoginScene";

[Header("재시작 팝업")]
[SerializeField] private GameObject _restartPopup;
[SerializeField] private Button _restartButton;
```

상수는 기존 `GameSceneName` 바로 아래에 둔다. 필드 묶음은 기존 `[Header("처리 중")]` 묶음 뒤에 둔다. 프리팹으로 돌아가 `_restartPopup`에 `RestartPopup`을, `_restartButton`에 `RestartButton`을 연결한다.

**`Start` (기존, 단계 추가):** 로그인 버튼을 구독하는 단계 바로 뒤에, 다시 시작 버튼을 누르면 다시 시작 처리(`OnRestartButtonClicked`)가 불리게 하는 단계를 하나 더한다. 나머지 단계와 순서는 그대로다.

**`OnDestroy` (기존, 단계 추가):** 로그인 버튼 구독을 끊는 단계 바로 뒤에, 다시 시작 버튼이 아직 있으면 그 구독을 끊는 단계를 더한다. 기존 단계처럼 버튼이 먼저 사라졌으면 넘어간다.

### 4.4 흐름 2: 모두 실패하면 팝업을 띄운다 (`UI_Login`)

```csharp
private void ShowRestartPopup();
```

1. 재시작 팝업을 켠다.

덮개, 로그인 패널 잠금, 불러오는 중 표시는 건드리지 않는다. 이 셋이 그대로여야 팝업 밖과 로그인 화면이 반응하지 않는다.

**`OnLoginButtonClicked` (기존, 로드 결과 처리 수정):** 로드 유스케이스를 기다리고, 취소를 처리하고, 화면이 사라졌는지 확인하는 단계는 그대로다. 그 뒤의 "결과가 거짓이면" 분기만 바꾼다.

- **지울 것:** 처리 중 풀기, 불러오는 중 표시 되돌리기, 로그인 버튼 켜기, "진행 데이터를 불러오지 못했습니다." 안내(VS-002 임시 동작).
- **새 분기:** 모든 시도가 실패했으면 재시작 팝업을 띄우고(`ShowRestartPopup`) 끝낸다. 분기 위 주석도 이 뜻으로 바꾼다.

결과가 참이면 지금처럼 씬 로딩 코루틴을 시작한다. 거짓인 분기에서는 씬 로딩으로 가지 않으므로 FR-010이 지켜진다.

### 4.5 흐름 3: 다시 시작을 누르면 로그아웃하고 LoginScene을 다시 연다 (`UI_Login`)

```csharp
private void OnRestartButtonClicked();
```

1. 다시 시작 버튼을 꺼서, 씬이 바뀌기 전에 다시 눌리지 않게 한다(EC-007).
2. 계정 매니저에 로그아웃을 맡긴다.
3. LoginScene을 다시 연다(동기 씬 로드).

씬 로드는 다음 프레임에 일어난다. 그 사이의 누름은 1단계에서 꺼진 버튼이 받지 않는다. 이 메서드에서는 화면이 사라졌는지 확인하지 않는다. 버튼 이벤트는 화면이 살아 있을 때만 오기 때문이다.

### 4.6 흐름 4: 다시 연 LoginScene은 확인만 한다

코드를 더하지 않는다. 5장의 R-4에서 매니저가 하나씩인지, 로그인 상태가 비었는지, 화면이 처음 상태인지 확인한다.

### 4.7 마무리

- 바꾼 메서드와 새 메서드에 단계마다 한 줄씩 한국어 주석을 단다. 새 상수와 필드 묶음 위에도 한 줄 주석을 단다.
- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 통과시킨다.
- Console에 컴파일 오류가 없는지 본다.
- `4.Domain`은 바뀌지 않지만, 회귀 확인으로 EditMode 테스트를 모두 돌려 통과를 확인한다.

## 5. 검증 기준 및 테스트 시나리오

이 VS는 `4.Domain`과 명세 코드를 바꾸지 않으므로 새 EditMode 테스트는 없다. 기존 EditMode 테스트가 모두 통과해야 한다(R-11).

### Play 모드 (1080×2400)

`/player` 실패는 VS-002 때 쓴 로컬 프록시로 만든다. 진짜 서버를 8001 포트에, 8000 포트의 프록시가 `/player`만 조작한다(`pass`, `fail500`, `fail-once`, `badjson`, `fail-then-hang`). 서버 코드와 프록시 코드는 이 설계의 변경 대상이 아니다. 화면 상태(팝업 활성, 버튼 상태, 로그인 상태, 매니저 수)는 Play 중 eval로 읽는다.

| # | 실행 조건 | 수행 행동 | 예상 결과 | 관련 |
| --- | --- | --- | --- | --- |
| R-1 | 프록시 `fail500`, 가입된 계정 | 로그인 | (1/3)→(2/3)→(3/3) 뒤 약 7초에 재시작 팝업이 뜬다. 본문은 FR-007 문구, 버튼은 "다시 시작" 하나다. 덮개는 켜져 있고 GameScene은 열리지 않는다. | AC-006, AC-009 |
| R-2 | R-1의 팝업이 뜬 상태 | ① 포인터 시뮬레이션으로 팝업 밖(화면 위쪽)과 로그인 버튼이 있던 자리를 누른다. ② 키보드로 방향키·Enter를 누른다. ③ eval로 이메일 입력 칸을 강제로 선택한 뒤(EventSystem의 선택 지정) 글자 키와 Enter를 누른다. | 아무 일도 없다. 팝업이 그대로 있고, 로그인 요청이 나가지 않으며(프록시 로그), 입력 칸 글자가 바뀌지 않는다. ②에서는 선택된 UI가 없음을, ③에서는 로그인 패널 잠금으로 막힘을 확인한다. | AC-006, EC-006, FR-008 |
| R-3 | R-1의 팝업이 뜬 상태, 씬이 열린 횟수를 세는 eval 구독 | 다시 시작을 여러 번 누른다. 같은 프레임 반복은 eval 한 번 안에서 버튼의 실제 클릭 처리(EventSystem의 포인터 클릭 이벤트 전달)를 여러 번 부른다. 연속 프레임 반복은 포인터 시뮬레이션으로 버튼 자리를 연달아 누른다. 클릭 이벤트 목록을 직접 부르는 방법은 버튼의 켜짐 확인을 건너뛰므로 쓰지 않는다. | LoginScene이 한 번만 다시 열린다. | EC-007 |
| R-4 | R-3 뒤 한 프레임 이상 지남 | 모든 씬에서 두 매니저 오브젝트를 찾아 개수를 세고(비활성 포함), 로그인 상태와 화면을 eval로 읽는다 | 모든 씬을 통틀어 `AccountManager`와 `PlayerDataManager`가 하나씩이고, 그 하나는 DontDestroyOnLoad 씬에 있다. 로그인 상태가 거짓이다. 입력 칸이 비어 있고, 안내 글이 없고, 로그인 버튼이 꺼져 있고, 팝업과 덮개가 꺼져 있다. | AC-007, EC-008 |
| R-5 | R-4 직후, 프록시를 `pass`로 바꿈 | 다시 로그인 | 재시도 글 없이 GameScene이 열린다. | AC-007 |
| R-6 | 프록시 `badjson` | 로그인 | R-1처럼 재시도 3번 뒤 팝업이 뜨고, 흐름이 중간에 멈추지 않는다. | AC-015 |
| R-7 | 프록시 `fail-once` | 로그인 | 약 1초 뒤 GameScene이 열린다. 팝업은 뜨지 않는다. | AC-005 |
| R-8 | 프록시 `pass`, 틀린 비밀번호 | 로그인 | 지금처럼 덮개가 풀리고 이유가 안내 글에 나온다. 팝업은 뜨지 않는다. | 기존 인증 실패 흐름 |
| R-9 | 8000 포트에 아무것도 없음(서버 꺼짐) | 로그인 | "서버에 연결할 수 없습니다."로 끝난다. 재시도 글과 팝업은 없다. | EC-001 |
| R-10 | 프록시 `fail500` | 로그인하고 재시도 대기 중에 Play를 멈춘다 | Console에 예외가 없고 팝업 처리도 일어나지 않는다. 프록시에 요청이 더 오지 않는다. | EC-005 |
| R-11 | 구현 완료 | Lint, Console, EditMode 테스트 전체 | Lint 통과, 컴파일 오류 없음, 기존 EditMode 테스트 모두 통과 | AC-011, CLAUDE.md |
| R-12 | R-1의 팝업이 뜬 상태 | Game 뷰를 1080×2400으로 캡처한다 | 팝업 창, 본문 두 줄, 다시 시작 버튼이 잘리지 않고 읽힌다. 창이 뒤의 처리 중 글을 가린다. | AC-010, NFR-003 |
| R-13 | 프리팹과 코드 | `UI_Login.prefab`에 `RestartPopup`이 있고, 코드에서 UI를 만들지 않는지 본다 | 팝업이 Editor로 만든 오브젝트로 있고, 코드는 켜고 끄기만 한다. | AC-008 |
