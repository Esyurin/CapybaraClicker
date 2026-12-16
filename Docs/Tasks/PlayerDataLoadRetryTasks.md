# PlayerDataLoadRetry Tasks

## Status

Done

## References

- Spec: `Docs/Specs/PlayerDataLoadRetrySpec.md` (Approved)
- ADR:
  - `Docs/ADR/PlayerDataLoadRetry/001-RetryFlowInUseCase.md` (Accepted)
  - `Docs/ADR/PlayerDataLoadRetry/002-GetTimeoutAndLogControl.md` (Accepted)
  - `Docs/ADR/ServerAuth/001-ExpectedStatusLogging.md` (Accepted, 참고)
- Design: 없음

## Slice Overview

슬라이스는 사용자가 겪는 흐름의 순서로 나눴다.

1. 처리 중에는 아무것도 못 누른다.
2. 실패하면 스스로 다시 시도한다.
3. 끝내 실패하면 재시작으로 빠져나간다.
4. 서버가 답하지 않는 경우와 Console 로그를 다듬는다.

각 슬라이스가 끝날 때마다 로그인 흐름 전체가 동작하는 상태로 남는다.

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 로그인부터 데이터 로드까지 로그인 화면을 막고 "불러오는 중"을 보인다 | - | Done |
| VS-002 | 데이터 로드가 실패하면 1·2·4초 간격으로 3번 다시 시도하고 횟수를 보인다 | VS-001, ADR-001 | Done |
| VS-003 | 재시도까지 모두 실패하면 재시작 팝업을 띄우고 LoginScene을 다시 연다 | VS-002 | Done |
| VS-004 | 서버가 답하지 않으면 5초 뒤 실패로 보고, Console에 경고 3번·오류 1번만 남긴다 | VS-002, ADR-002 | Done |

- ADR-001·ADR-002는 2026-12-16에 승인되었다. 막힌 슬라이스는 없다.
- VS-003과 VS-004는 서로 의존하지 않는다. VS-002 뒤에 어느 쪽을 먼저 해도 된다.

## Enabler Tasks

없음. 서버 요청(`ServerApi`), 단일 로드(`PlayerDataManager.LoadAsync`), 로그아웃(`AccountManager.SignOut`), 싱글톤 중복 제거(`SingletonBehaviour`)는 이미 있다. 새 공용 기반이 필요하지 않다.

## Vertical Slices

### VS-001. 로그인부터 데이터 로드까지 로그인 화면을 막고 "불러오는 중"을 보인다

**Goal**
- 로그인 버튼을 누른 순간부터 데이터 로드가 끝날 때까지 로그인 화면의 모든 조작을 막고, 처리 중임을 보인다.

**Outcome**
- 로그인을 누르면 로그인 패널이 반투명 덮개로 덮이고 "불러오는 중"의 점이 0.5초마다 바뀐다. 그동안 입력 칸, 로그인 버튼, ModeLink가 반응하지 않는다.
- 인증이 실패하면 덮개가 사라지고 지금처럼 안내 글과 버튼이 돌아온다.
- 데이터 로드가 한 번 실패하면 지금처럼 로그인 화면으로 돌아온다(재시도는 VS-002). 덮개는 사라진다.

**Requirements**
- FR-001, FR-002, FR-003, FR-011(덮개 부분)
- AC-001, AC-002, AC-008(덮개 부분), AC-010(덮개 부분)

**Dependencies**
- 없음

**Scope**
- 포함: 덮개 오브젝트, 로그인 패널 잠금, 점 애니메이션, 인증 실패와 단일 로드 실패 때 잠금 해제
- 제외: 재시도(VS-002), 팝업(VS-003), 대기 시간·로그(VS-004)

**Implementation Tasks**
- [x] T-001. `Assets/02_Prefab/UI/UI_Login.prefab`에 덮개를 Editor로 만든다(코드로 만들지 않는다).
  - `UI_Login` 아래, `LoginPanel` 바로 뒤 형제로 `BusyOverlay`를 둔다. 처음에는 꺼 둔다.
  - `BusyOverlay`: 화면 전체로 늘린 반투명 검정 `Image`다. Raycast Target을 켜서 아래 클릭을 막는다.
  - 자식 `BusyText`(TextMeshProUGUI): 화면 가운데에 둔다. 폰트는 기존 안내 글과 같게 한다.
  - `LoginPanel`에 `CanvasGroup`을 붙인다. 덮개는 클릭만 막으므로, 키보드 입력과 포커스는 `CanvasGroup.interactable`로 막는다.
  - 1080×2400 Game 뷰에서 덮개가 화면을 다 덮고 글이 잘리지 않는지 본다.
- [x] T-002. `UI/Login/UI_Login.cs`에 잠금과 처리 중 표시를 넣는다.
  - `[SerializeField] private`로 `_busyOverlay`(GameObject), `_busyText`(TextMeshProUGUI), `_loginPanelGroup`(CanvasGroup)을 받는다. 프리팹에서 연결한다.
  - `SetBusy(bool isBusy)`: 덮개를 켜고 끄고, `_loginPanelGroup.interactable`을 반대로 둔다. 켤 때 점 애니메이션을 시작하고, 끌 때 멈춘다.
  - 점 애니메이션: 코루틴으로 "불러오는 중" 뒤의 점을 0~3개로 0.5초마다 바꾼다. `WaitForSecondsRealtime`을 쓴다. 기준 글(점 앞부분)은 필드로 두어 VS-002가 바꿀 수 있게 한다.
  - `OnLoginButtonClicked`: `_isLoading = true` 직후 `SetBusy(true)`를 부른다. 인증 실패와 로드 실패 분기에서 `SetBusy(false)`를 부른 뒤 지금처럼 안내 글과 버튼을 되돌린다.
  - 로드가 성공하면 덮개는 끄지 않고 `LoadGameSceneRoutine`으로 넘어간다. 거기서 `_loginPanel`이 꺼지고 `_loadingPanel`이 켜질 때 덮개도 끈다.
- [x] T-003. Play 모드에서 확인한다.
  - 서버를 켜고 로그인하면 덮개와 점이 보이고 GameScene으로 넘어간다(AC-001).
  - 인증 중에 입력 칸·ModeLink를 누르거나 키를 쳐도 바뀌지 않는다(EC-004).
  - 틀린 비밀번호면 덮개가 사라지고 안내 글이 나오며 다시 입력할 수 있다(AC-002).
  - 1080×2400으로 캡처한다(AC-010 덮개 부분).
- [x] T-004. 린트와 컴파일을 확인한다.
  - `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`
  - Console에 컴파일 오류가 없다.

**Acceptance Criteria**
- AC-001, AC-002를 만족한다.
- 덮개가 프리팹 오브젝트로 있고 코드로 UI를 만들지 않는다.
- 로드 실패(한 번) 때 지금 동작("진행 데이터를 불러오지 못했습니다.", 버튼 다시 켜짐)이 유지되고 덮개는 꺼진다.

**Verification**
- Play 모드 실제 플레이, Game 뷰 캡처

**Definition of Done**
- T-001~T-004 완료
- 기존 로그인 성공·실패 흐름이 그대로 동작한다.
- 덮개가 켜진 채 남는 경로가 없다.

**결과 (2026-12-16)**
- 설계: `Docs/Designs/PlayerData/PlayerDataLoadRetryDesign_VS001.md`
- 설계 문서의 검증 시나리오 1~11을 모두 Play 모드에서 통과했다. Lint 통과, 컴파일 오류 없음, 기존 EditMode 테스트 모두 통과.
- 시나리오 7·8은 서버 코드를 고치지 않고 로컬 프록시로 재현했다. 진짜 서버를 8001 포트에 띄우고, 8000 포트의 프록시가 `/player`만 500을 돌려주거나 20초 붙잡아 두었다.
- 시나리오 8(로드 대기 중 Play 중지)에서는 로드 실패 분기에 들어오지 않았고, 예외와 로그도 남지 않았다. 그래서 그 분기에 넣은 "화면이 사라졌는지 확인"은 이 경로에서 실행되지 않았다. 성공 분기와 같은 방어로 남겨 두었다.
- 아직 남은 문제: 깨진 JSON이면 덮개가 켜진 채 남는다. VS-002(T-007)에서 처리한다.

---

### VS-002. 데이터 로드가 실패하면 1·2·4초 간격으로 3번 다시 시도하고 횟수를 보인다

**Goal**
- 데이터 로드의 모든 실패를 재시도하고, 몇 번째 재시도인지 보이며, 데이터를 받지 못하면 GameScene을 열지 않는다.

**Outcome**
- 인증 뒤 `GET /player`가 계속 실패하면 "다시 시도하는 중 (1/3)", "(2/3)", "(3/3)"이 1·2·4초 간격으로 나온다. 요청은 4번 나간다.
- 중간에 성공하면 바로 GameScene으로 간다.
- 서버가 깨진 JSON을 돌려줘도 같은 경로로 재시도한다.
- 마지막 실패 뒤에는 임시로 지금처럼 로그인 화면으로 돌아온다(팝업은 VS-003).

**Requirements**
- FR-004, FR-005, FR-006, FR-010
- EC-002, EC-003, EC-005, EC-009, EC-011
- AC-003, AC-004, AC-005, AC-009(일부), AC-015, NFR-002

**Dependencies**
- VS-001
- ADR-001

**Scope**
- 포함: 재시도 정책과 테스트, 로드 유스케이스, 실패 모양 통일, 재시도 횟수 표시, 취소 처리
- 제외: 팝업(VS-003), 5초 제한과 로그 수준(VS-004). 이 슬라이스까지는 실패마다 `ServerApi`가 오류를 남긴다.

**Implementation Tasks**
- [x] T-005. `Outgame/PlayerData/4.Domain/PlayerDataLoadRetryPolicy.cs`를 만든다(ADR-001).
  - 순수 C# 클래스이고 Unity API를 쓰지 않는다.
  - `MaxRetryCount` = 3 (const)
  - `GetDelayBeforeRetry(int retryNumber)`: 1 → 1초, 2 → 2초, 3 → 4초를 `TimeSpan`으로 돌려준다. 1~3 밖이면 `ArgumentOutOfRangeException`을 던진다.
  - `IsFinalFailure(int failedAttemptCount)`: 실패한 시도 수가 `MaxRetryCount + 1`(4) 이상이면 true다. VS-004의 로그 수준에도 쓴다.
- [x] T-006. `Tests/Editor/PlayerData/PlayerDataLoadRetryPolicyTests.cs`에 EditMode 테스트를 만든다.
  - 재시도 1·2·3의 대기가 1·2·4초다.
  - 0, 4, -1은 예외를 던진다.
  - `IsFinalFailure`: 1·2·3은 false, 4는 true다.
- [x] T-007. `Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs`의 `LoadAsync`에서 실패 모양을 통일한다.
  - `JsonConvert.DeserializeObject`가 `JsonException`을 던지면 `InvalidOperationException`으로 바꿔 던진다(원래 예외는 내부 예외로 넘긴다).
  - 결과가 null이면(본문 "null"이나 빈 글) `InvalidOperationException`을 던진다.
  - 성공해서 빈 진행 데이터(`{}`)를 받은 것은 실패가 아니다(EC-009). 지금 동작을 유지한다.
- [x] T-008. `Outgame/PlayerData/2.UseCase/LoadPlayerDataUseCase.cs`를 만든다(ADR-001).
  - 일반 클래스. `PlayerDataLoadRetryPolicy`를 필드로 갖는다.
  - `UniTask<bool> Execute(Action<int> onRetry, CancellationToken cancellationToken)`
    - 반복: `PlayerDataManager.Instance.LoadAsync()`를 기다리고, 성공하면 true를 돌려준다.
    - `InvalidOperationException`을 잡으면 실패 수를 센다. `IsFinalFailure`면 false를 돌려준다.
    - 아니면 다음 재시도 번호로 `onRetry(n)`을 먼저 부르고, `UniTask.Delay(GetDelayBeforeRetry(n), cancellationToken: ...)`로 기다린 뒤 다시 시도한다.
    - 취소되면 `OperationCanceledException`이 그대로 나간다. 호출 쪽이 처리한다.
  - 이 슬라이스에서는 실패 로그를 `Debug.LogWarning` 한 줄(시도 번호와 메시지)로 둔다. 수준 구분은 VS-004에서 한다.
- [x] T-009. `UI/Login/UI_Login.cs`의 로드 부분을 유스케이스로 바꾼다.
  - `PlayerDataManager.Instance.LoadAsync()` 직접 호출과 그 `try/catch`를 지우고, `LoadPlayerDataUseCase.Execute`를 부른다.
  - `onRetry`: `BusyText`의 기준 글을 "다시 시도하는 중 (n/3)"으로 바꾼다. 점 애니메이션은 멈추지 않고 이 글 뒤에도 그대로 붙는다(예: "다시 시도하는 중 (1/3)..."). PD-001 결정(2026-12-16)이다.
  - 취소 토큰은 `this.GetCancellationTokenOnDestroy()`를 쓴다. `OperationCanceledException`을 잡으면 아무것도 하지 않고 끝낸다(EC-005). 기다린 뒤의 `this == null` 확인은 그대로 둔다.
  - false면(이 슬라이스의 임시 동작) `SetBusy(false)` 후 지금처럼 "진행 데이터를 불러오지 못했습니다."를 보이고 버튼을 되돌린다. VS-003에서 팝업으로 바꾼다.
  - true일 때만 `LoadGameSceneRoutine`을 시작한다(FR-010).
- [x] T-010. EditMode 테스트를 돌려 모두 통과시킨다(`4.Domain`이 바뀌었으므로 필수). 실패하면 테스트를 고치지 않고 원인을 보고한다.
- [x] T-011. Play 모드에서 확인한다.
  - 정상 서버: 재시도 글 없이 GameScene이 열리고 저장해 둔 재화·업그레이드가 보인다(AC-003).
  - 서버에서 `/player`가 500을 돌려주게 하거나, 인증 직후 서버를 끈다: (1/3)→(2/3)→(3/3) 순서와 1·2·4초 간격, 요청 4번(서버 로그)을 확인한다(AC-004, NFR-002).
  - 첫 요청만 실패하게 한다(예: 실패 직후 서버를 다시 켠다): GameScene이 열린다(AC-005).
  - 깨진 JSON을 돌려주게 한다: 같은 경로로 재시도한다(AC-015).
  - 재시도 대기 중에 Play를 멈춘다: Console에 예외가 없다(EC-005).
  - 서버 응답을 바꾸는 방법은 서버 코드를 고치지 않고 정한다(Spec Out of Scope). 예: 서버를 끄고 켜기, 로컬 프록시. 방법이 없으면 사용자와 정한다.
- [x] T-012. 린트와 컴파일을 확인한다.

**Acceptance Criteria**
- AC-003, AC-004, AC-005, AC-015를 만족한다.
- 실패하는 어떤 경로에서도 GameScene이 열리지 않는다(AC-009 일부).
- 재시도 정책 EditMode 테스트가 모두 통과한다.

**Verification**
- EditMode 테스트(재시도 정책)
- Play 모드 실제 플레이(반복, 간격, 취소)

**Definition of Done**
- T-005~T-012 완료
- VS-001의 잠금·덮개 동작이 그대로다.
- 임시 동작(마지막 실패 뒤 로그인 화면 복귀)이 VS-003의 할 일로 남아 있음을 확인한다.

**결과 (2026-12-16)**
- 설계: `Docs/Designs/PlayerData/PlayerDataLoadRetryDesign_VS002.md`
- Lint 통과, 컴파일 오류 없음, EditMode 테스트 모두 통과(새 재시도 정책 테스트 10건 포함).
- 설계 문서의 Play 모드 시나리오 P-1~P-7(P-1b, P-5b 포함)을 모두 통과했다. VS-001처럼 진짜 서버를 8001 포트에, 로컬 프록시를 8000 포트에 띄워 재현했다. 프록시 모드는 `pass`, `fail500`, `fail-once`, `badjson`, `fail-then-hang`이다.
  - 계속 500: 요청 4번이 0, +1, +2, +4초 간격으로 나가고, 글이 (1/3)→(2/3)→(3/3)으로 바뀌는 동안 점이 계속 움직인다. 로그인 화면으로 돌아오고 오류 4건·경고 4건이 남는다.
  - 첫 요청만 실패: 약 1초 뒤 GameScene이 열린다. 깨진 JSON: 같은 경로로 재시도하고 오류 0건·"읽지 못했다" 경고 4건이 남는다.
  - 재시도 대기 중 Play 중지(P-5)와 응답을 기다리는 중 Play 중지(P-5b): 예외가 없고 요청이 더 나가지 않는다. P-5는 도구 응답이 느려 계획한 두 번째 대기가 아니라 세 번째(4초) 대기 중에 멈췄다.
- T-008과 다른 점: 재시도 대기는 시간 배율을 무시하는 실제 시간으로 기다린다(설계 문서에 기록).
- 아직 남은 임시 동작: 마지막 실패 뒤 로그인 화면으로 돌아온다. VS-003(T-014)에서 팝업으로 바꾼다.

---

### VS-003. 재시도까지 모두 실패하면 재시작 팝업을 띄우고 LoginScene을 다시 연다

**Goal**
- 회복할 수 없는 실패에서 사용자가 재시작으로만 빠져나가게 한다.

**Outcome**
- 4번 모두 실패하면 "진행 데이터를 불러오지 못했습니다. 잠시 후 게임을 다시 시작해 주세요." 팝업과 "다시 시작" 버튼이 뜬다.
- 팝업 밖은 반응하지 않는다.
- 다시 시작을 누르면 로그아웃되고 LoginScene이 처음 상태로 열린다. 서버를 살린 뒤 다시 로그인하면 들어갈 수 있다.

**Requirements**
- FR-007, FR-008, FR-009, FR-011(팝업 부분)
- EC-006, EC-007, EC-008
- AC-006, AC-007, AC-008(팝업 부분), AC-009, AC-010(팝업 부분)

**Dependencies**
- VS-002 (ADR-001을 통해)

**Scope**
- 포함: 팝업 오브젝트, 팝업 표시, 다시 시작(로그아웃 + 씬 다시 열기), 중복 누름 방지
- 제외: 앱 종료(Spec Out of Scope)

**Implementation Tasks**
- [x] T-013. `UI_Login.prefab`에 팝업을 Editor로 만든다.
  - `UI_Login`의 마지막 자식으로 `RestartPopup`을 두고 꺼 둔다. 덮개보다 위에 그려진다.
  - `RestartPopup`: 화면 전체 반투명 배경 `Image`(Raycast Target 켬)로 팝업 밖 클릭을 막는다(EC-006).
  - 가운데 창: 본문 TextMeshProUGUI(FR-007 문구), `RestartButton`(Button, 글 "다시 시작").
  - 1080×2400에서 문구가 잘리지 않게 줄바꿈과 크기를 맞춘다.
- [x] T-014. `UI_Login.cs`에 팝업과 다시 시작을 넣는다.
  - `[SerializeField] private`로 `_restartPopup`(GameObject), `_restartButton`(Button)을 받는다.
  - 로드 결과가 false면 VS-002의 임시 동작을 지우고 `ShowRestartPopup()`을 부른다. 덮개와 패널 잠금은 그대로 두어 팝업 버튼만 눌리게 한다(FR-008).
  - `OnRestartButtonClicked`: 먼저 `_restartButton.interactable = false`로 중복 누름을 막는다(EC-007). 그다음 `AccountManager.Instance.SignOut()`을 부르고 `SceneManager.LoadScene("LoginScene")`을 부른다. 씬 이름은 const로 둔다.
  - `Start`에서 버튼 구독, `OnDestroy`에서 구독 해제(기존 패턴과 같게, null 확인 포함).
- [x] T-015. 다시 연 LoginScene의 상태를 확인한다(EC-008).
  - `AccountManager`와 `PlayerDataManager`는 `SingletonBehaviour`가 새로 생긴 쪽을 지우므로 하나씩만 남는다. 코드 수정 없이 확인만 한다.
  - `AccountManager.Instance.IsSignedIn`이 false다(eval로 읽는다).
  - 입력 칸이 비어 있고, 안내 글이 없고, 로그인 버튼이 꺼져 있다.
- [x] T-016. Play 모드에서 확인한다.
  - AC-004 시나리오 끝에 팝업이 뜨고, 팝업 밖과 로그인 화면이 반응하지 않으며, GameScene이 열리지 않는다(AC-006).
  - 다시 시작을 여러 번 빠르게 눌러도 씬이 한 번만 열린다(EC-007).
  - 다시 시작 뒤 Hierarchy의 DontDestroyOnLoad에 매니저가 하나씩이다. 서버를 살리고 다시 로그인하면 GameScene이 열린다(AC-007).
  - 1080×2400으로 캡처한다(AC-010 팝업 부분).
- [x] T-017. 린트와 컴파일을 확인한다.

**Acceptance Criteria**
- AC-006, AC-007, AC-009를 만족한다.
- 팝업이 프리팹 오브젝트로 있고 코드로 UI를 만들지 않는다(AC-008).

**Verification**
- Play 모드 실제 플레이, eval로 로그인 상태 확인, Game 뷰 캡처

**Definition of Done**
- T-013~T-017 완료
- VS-002의 임시 동작이 남아 있지 않다.
- 정상 로그인과 인증 실패 흐름이 그대로다.

**결과 (2026-12-16)**
- 설계: `Docs/Designs/PlayerData/PlayerDataLoadRetryDesign_VS003.md`
- Lint 통과, 컴파일 오류 없음, EditMode 테스트 161개 모두 통과.
- 설계 문서의 Play 모드 시나리오 R-1~R-13을 모두 통과했다. 진짜 서버를 8001 포트에, 로컬 프록시를 8000 포트에 띄워 재현했다.
  - 계속 500이거나 깨진 JSON이면 재시도 3번 뒤 팝업이 뜨고, 덮개·패널 잠금이 유지되며 GameScene은 열리지 않는다.
  - 팝업 밖 누름, 방향키·Enter, 이메일 칸을 강제로 선택한 뒤의 글자·Enter 입력이 모두 막힌다. 로그인 요청도 더 나가지 않는다.
  - 같은 프레임에 다시 시작을 3번 눌러도 LoginScene은 1번만 열린다. 다시 연 뒤 매니저는 각각 1개(DontDestroyOnLoad)이고, 로그아웃 상태이며, 화면은 처음 상태다. 그 뒤 정상 서버로 다시 로그인하면 GameScene이 열린다.
  - 첫 요청만 실패, 틀린 비밀번호, 서버 꺼짐에서는 팝업이 뜨지 않는다. 재시도 대기 중 Play를 멈추면 예외도 추가 요청도 없다.
  - 1080×2400 캡처에서 창·본문 두 줄·버튼이 잘리지 않는다.
- 창은 `Attend_PopupFrame`에 9-slice 테두리(L45/B235/R45/T160)를 넣어 Sliced로 썼다. 출석 프리팹 두 곳은 Simple 방식이라 영향이 없다. 다시 가져올 때 Unity가 `.meta`에 WebGL 기본 설정 항목(덮어쓰기 꺼짐)을 자동으로 더했다.
- R-3의 연속 프레임 포인터 클릭은 도구 응답이 느려 씬이 바뀐 뒤에 들어갔다. 중복 누름 방지는 같은 프레임 3번 누름으로 확인했다.
- VS-002의 임시 동작(마지막 실패 뒤 로그인 화면 복귀)은 지웠다.

---

### VS-004. 서버가 답하지 않으면 5초 뒤 실패로 보고, Console에 경고 3번·오류 1번만 남긴다

**Goal**
- 응답이 없는 서버에서도 재시도와 팝업에 이르게 하고, 예상된 재시도를 오류로 남기지 않는다. 다른 서버 요청은 그대로 둔다.

**Outcome**
- 서버가 연결만 받고 답하지 않아도 각 시도가 약 5초 뒤 실패로 처리된다. 약 27초 안에 끝까지 간다.
- 4번 모두 실패하면 Console에 경고 3번과 오류 1번만 남는다.
- 계산·출석 보상표 요청과 인증은 지금처럼 동작한다.

**Requirements**
- FR-012, FR-013, NFR-004
- EC-010
- AC-012, AC-013, AC-014

**Dependencies**
- VS-002
- ADR-002

**Scope**
- 포함: `GetAsync`의 선택 인자 두 개, 진행 데이터 로드의 호출 변경, 유스케이스의 로그 수준
- 제외: 인증(POST)의 대기 시간(Spec Out of Scope)

**Implementation Tasks**
- [x] T-018. `Core/Server/ServerApi.cs`의 `GetAsync(string path)`에 선택 인자를 더한다(ADR-002).
  - `int timeoutSeconds = 0`: 0보다 크면 `request.timeout`에 넣는다.
  - `bool logError = true`: false면 `catch`에서 `Debug.LogError`를 남기지 않는다.
  - 시간 초과도 지금처럼 `ServerResponse`(상태 코드 0)로 돌려준다.
  - `GetAsync(path, parameters)` 오버로드는 기본값으로 부르므로 동작이 그대로다.
- [x] T-019. `ServerPlayerDataRepository.LoadAsync`가 `GetAsync("/player", timeoutSeconds: 5, logError: false)`로 부르게 한다. 5는 const로 둔다.
- [x] T-020. `LoadPlayerDataUseCase`의 실패 로그를 나눈다(FR-013).
  - `IsFinalFailure`가 false인 실패: `Debug.LogWarning`
  - 마지막 실패: `Debug.LogError` 1번
- [x] T-021. 시간 초과 동작을 확인한다(ADR-002에서 확인하지 않은 사실).
  - 연결은 받고 답하지 않는 상대(예: 응답을 늦게 주는 로컬 테스트 서버나 프록시)에 대해 약 5초 뒤 상태 코드 0으로 돌아오는지 본다.
  - 방법이 마땅치 않으면 서버 코드를 고치지 않는 범위에서 사용자와 정한다.
- [x] T-022. Play 모드에서 확인한다.
  - 응답 없는 서버: 각 시도가 약 5초, 약 27초 안에 팝업이 뜬다(AC-012).
  - AC-004 시나리오: Console에 경고 3번, 오류 1번(팝업이 뜰 때)만 있다. AC-005 시나리오: 오류가 없다(AC-013).
  - 서버를 끄고 계산(`CalcRequestPractice`)이나 출석 보상표 요청을 한다: 지금처럼 오류가 남는다. `ServerAuthSpec` AC-001~AC-004를 다시 돈다(AC-014).
- [x] T-023. EditMode 테스트를 모두 돌려 회귀가 없는지 본다. 린트와 컴파일을 확인한다.

**Acceptance Criteria**
- AC-012, AC-013, AC-014를 만족한다.

**Verification**
- Play 모드 실제 플레이와 Console 로그 확인, EditMode 테스트 회귀

**Definition of Done**
- T-018~T-023 완료
- `GetAsync`의 기존 호출이 하나도 바뀌지 않았다.

**결과 (2026-12-16)**
- 설계: `Docs/Designs/PlayerData/PlayerDataLoadRetryDesign_VS004.md`
- Lint 통과, 컴파일 오류 없음, EditMode 테스트 161개 모두 통과.
- 설계 문서의 시나리오 T-1~T-10과 T-1b를 모두 통과했다. 진짜 서버를 8001 포트에, 로컬 프록시를 8000 포트에 띄워 재현했다.
  - 응답 없음(`hang`): 각 시도가 5.0초 뒤 상태 코드 0으로 실패했다. 요청은 0·6.0·13.0·22.0초에 나갔고, 27.1초에 팝업이 떴다(AC-012). `ServerApi.GetAsync("/player", 5)`를 직접 부르면 5.01초 뒤 상태 코드 0과 "Request timeout" 오류가 남는다(T-021, ADR-002에서 확인하지 않았던 사실을 확인).
  - 계속 500·깨진 JSON·응답 없음: 경고 3번과 오류 1번만 남고, `ServerApi`의 오류는 없다. 첫 요청만 실패: 경고 1번 뒤 GameScene. 정상: 로드 관련 경고·오류 없음(AC-013).
  - 서버를 끄고 `/add`와 `/tables/attendance_reward`를 부르면 지금처럼 오류가 남는다. `ServerAuthSpec` AC-001~AC-004(새 계정, 같은 계정, 틀린 비밀번호, 서버 꺼짐)가 그대로다(AC-014).
- 첫 검증에서 T-10이 기대와 달랐다. Play를 멈춘 뒤에도 에디터에서 요청이 계속 살아 있다가 5초 뒤 시간 초과로 끝나, 유스케이스가 "1번째 시도 실패" 경고를 1번 남겼다. 실패를 잡은 곳에서 먼저 취소 여부를 보고, 취소되었으면 로그 없이 취소 예외로 빠져나가게 고쳤다(`LoadPlayerDataUseCase`, 1줄). 다시 돌려 경고·예외·추가 요청이 없음을 확인했고, T-3·T-4로 회귀가 없음을 확인했다. 이 단계는 설계 문서 3장 흐름 3과 4.3절에 반영했다.
- 이번 VS와 관계없는 기존 문제: `AttendanceManager`가 `/tables/attendance`를 부르는데 서버 경로는 `/tables/attendance_reward`라서 GameScene을 열 때마다 404 경고가 남는다. 손대지 않았다.

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-001 |
| FR-002 | VS-001, VS-002(재시도 글) | AC-001 |
| FR-003 | VS-001 | AC-002 |
| FR-004 | VS-002 | AC-004, AC-005, AC-015 |
| FR-005 | VS-002 | AC-004 |
| FR-006 | VS-002 | AC-004 |
| FR-007 | VS-003 | AC-006 |
| FR-008 | VS-003 | AC-006 |
| FR-009 | VS-003 | AC-007 |
| FR-010 | VS-002, VS-003 | AC-003, AC-009 |
| FR-011 | VS-001(덮개), VS-003(팝업) | AC-008 |
| FR-012 | VS-004 | AC-012 |
| FR-013 | VS-002(정책), VS-004(로그 수준) | AC-013 |
| NFR-001 | VS-001, VS-002 | AC-010 |
| NFR-002 | VS-002 | AC-004 |
| NFR-003 | VS-001(덮개), VS-003(팝업) | AC-010 |
| NFR-004 | VS-004 | AC-014 |
| 전체 | 모든 슬라이스 | AC-011 |

빠진 Must 요구사항은 없다.

## Pending Decisions

해결된 결정:

- **PD-001. 재시도 중 점 애니메이션** → 해결(2026-12-16, 대안 A). 재시도 글 뒤에도 점을 붙인다("다시 시도하는 중 (1/3)..."). Spec FR-002, FR-006, NFR-001 문구를 이에 맞게 고쳤다. 영향: VS-002 T-009, AC-010.
- **ADR-001, ADR-002** → 2026-12-16 승인(Accepted).
- **응답 실패를 재현하는 방법** → 해결(2026-12-16). 서버 코드를 고치지 않고, 진짜 서버를 8001 포트에 두고 그 앞 8000 포트에 로컬 프록시(프로젝트 밖)를 띄워 500·깨진 JSON·무응답·첫 요청만 실패를 만들었다. 영향: VS-002 T-011, VS-004 T-021·T-022.

남은 결정: 없음.

## Final Verification

- Spec의 Must 요구사항 FR-001~FR-013, NFR-001~NFR-004를 AC-001~AC-015로 다시 확인한다.
- 처음부터 끝까지 이어서 돈다.
  - 정상 로그인 → GameScene
  - 인증 실패 → 다시 입력
  - 로드 실패 → 재시도 3번 → 팝업 → 다시 시작 → 서버 살림 → 로그인 → GameScene
- 회귀:
  - `ServerAuthSpec` AC-001~AC-007
  - GameScene의 재화·업그레이드 저장(`POST /player`)
  - 계산·출석 보상표 요청의 오류 로그
- EditMode 테스트를 모두 통과한다. Console에 컴파일 오류가 없다. 린트를 통과한다.
- VS-002의 임시 동작(로그인 화면 복귀)이 남지 않았는지, 디버그용 로그나 임시 코드가 없는지 확인한다.
