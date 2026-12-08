---
name: tdd-auto-loop
description: 이슈 하나(또는 2-5 같은 범위)를 사람에게 묻지 않고 끝까지 진행한다. 시나리오 → Red → Green → 화면 연결 → Play 확인 → 완료 조건 검증 → Refactor → 커밋을 단계마다 서브에이전트로 따로 돌리고, 화면 연결과 Play 확인도 Unity CLI로 직접 한다. 모호하거나 기준을 못 넘으면 STOP하고 issue-{N}.md에 이유를 남긴다. "/tdd-auto-loop 2", "이슈 2~5 자동으로 돌려 줘"처럼 쓴다.
argument-hint: "[기능] <이슈 번호 | 시작-끝>"
---

# TDD 자동 루프 (tdd-auto-loop)

이슈 1을 만든 순서(시나리오 → Red → Green → 화면 연결 → Play 확인 → 완료 조건 검증 → Refactor → 커밋)를 사람에게 묻지 않고 끝까지 진행한다. 화면 연결과 Play 확인도 Unity CLI로 루프가 직접 한다. 사람은 루프가 끝난 뒤 결과만 본다.

이 세션(오케스트레이터)은 단계를 나눠 맡기고, 결과 JSON을 검사하고, 진행 줄을 쓰고, STOP과 결과를 문서에 적고, 커밋만 한다.

## 입력

- **인자:** `$ARGUMENTS`
  - `2`: 이슈 2 하나를 돌린다.
  - `2-5`: 이슈 2, 3, 4, 5를 차례로 돌린다. 한 이슈가 STOP이면 거기서 멈추고 뒤 이슈는 돌리지 않는다.
  - `attendance 2`처럼 기능 이름이 오면 그 기능을 쓴다. 번호만 오면 `Docs/features/*/issues.md` 가운데 그 이슈가 있는 기능을 쓴다. 여럿이면 STOP(모호함)이다.
  - 인자가 없거나 형식이 틀리면 STOP이다. 묻지 않는다.
- **문서 자리:** `docs/features/{기능}/`. 이 프로젝트의 실제 폴더 이름은 `Docs`(대문자)다. 아래 경로는 모두 `Docs/features/{기능}/`로 쓴다.

## 기본 원칙

- **묻지 않는다:** 이 Skill과 하위 단계는 사람에게 묻지 않는다. `AskUserQuestion`을 쓰지 않는다. 하위 Skill에 있는 사람 승인(시그니처 승인, 시나리오 승인, 리팩터 목록 승인)은 서브에이전트가 스스로 통과한다.
- **모호하면 STOP, 추측 금지:** 문서가 정하지 않은 값을 지어내야 하거나, 선택지가 둘 이상인데 문서에 근거가 없으면 그 단계는 STOP이다.
- **나누어 실행:** 단계마다 Agent 도구(Task)로 서브에이전트를 새로 띄운다. 앞 단계의 서브에이전트를 이어 쓰지 않는다.
- **이 세션은 코드 본문을 보지 않는다:** `.cs`, `.unity`, `.prefab`의 본문을 Read하거나 `git diff`로 보지 않는다. 이 세션이 읽는 것은 `issues.md`, `issue-{N}.md`, 서브에이전트의 결과 JSON, `git status`와 `git diff --name-only`의 파일 이름뿐이다.
- **검증은 따로:** 완료 조건 검증은 `ac-verifier` 에이전트로 한다. Green을 한 서브에이전트와 반드시 다른 서브에이전트다.
- **결과는 JSON 한 블록:** 서브에이전트는 끝날 때 아래 「단계별 JSON」의 모양 그대로 JSON 한 블록만 돌려준다. 모양(키 이름, 중첩, 값의 타입)은 바꾸지 않는다.
- **브랜치를 만들지 않는다:** 커밋은 지금 브랜치에 한다.

## 자율 모드 문구

모든 서브에이전트 요청의 **끝에** 아래 문구를 그대로 붙인다.

```text
[자율 모드]
- 하위 Skill에 있는 사람 승인 단계는 스스로 통과한다. 승인 표시는 "자율 루프 승인({오늘 날짜})"로 적는다.
- 묻지 마라. AskUserQuestion을 쓰지 마라. 모호하면 status를 "STOP"으로 하고 reason에 무엇이 모호한지 적어라. 추측해서 값을 지어내지 마라.
- 출력은 아래 JSON 모양 그대로 한 블록만 쓴다. 코드 펜스(```json) 하나 안에 넣고, 그 밖의 글은 쓰지 않는다. 키를 더하거나 빼지 않는다.
- 브랜치를 만들지 말고, 커밋하지 마라.
```

요청에는 문구 앞에 이 단계의 할 일, 읽을 Skill 경로, 이슈 번호와 기능, 앞 단계의 결과 JSON(필요한 것만), 이 단계의 JSON 모양(예시값 포함)을 넣는다.

## 다시 하기

- **Green:** 최대 3번 돌린다. 2번째와 3번째에는 앞 Green JSON의 `remaining_failures`를 넘겨 이어서 하게 한다. 3번째에도 실패가 남으면 STOP이다.
- **다른 단계:** 결과 JSON의 모양이 틀리면(JSON이 아님, 키가 빠지거나 더해짐, 타입이 다름) 같은 요청으로 1번 다시 한다. 또 틀리면 STOP이다.
- **모양은 맞고 status가 STOP:** 다시 하지 않고 그대로 STOP이다.

## 진행 줄

단계를 마칠 때마다 한 줄로 쓴다. 이슈 번호를 앞에 붙인다.

```text
[이슈 2][시나리오] OK (12개, Play 4개)
[이슈 2][Red] OK (새 테스트 12개 실패: 구현 없음 9, 아직 안 함 3)
[이슈 2][Green] OK (2번째에 통과)
[이슈 2][화면 연결] OK (칸 7개)
[이슈 2][Play 확인] STOP(조건 3: Console 오류 1개)
```

건너뛴 단계는 `[이슈 3][Red] SKIP (EditMode 완료 조건 없음)`처럼 쓴다.

## 0단계. 사전 점검 (이 세션이 직접)

하나라도 맞지 않으면 그 이슈는 STOP이다(0단계 STOP은 `issue-{N}.md`가 없으면 만들지 않고 보고에만 적는다).

1. **이슈와 완료 조건:** `Docs/features/{기능}/issues.md`에 「이슈 {N}.」 절이 있고, 그 안에 「완료 조건」이 있다.
2. **깨끗한 작업 트리:** `git status --porcelain`의 결과가 비어 있다(스테이징된 변경, 바뀐 파일, 추적하지 않는 파일이 모두 없다). 범위(`2-5`)를 돌릴 때 두 번째 이슈부터는 앞 이슈의 커밋 뒤라서 비어 있어야 한다.
3. **Unity Editor:** `unity status --project-path "$PWD"`에 이 프로젝트가 `ready`로 나온다. `unity pipeline editors`에서 `serverReachable`이 `true`다.
4. **Play 모드 아님:** `unity command script eval --code 'return UnityEngine.Application.isPlaying;' --result-only`가 `false`다.

이어서 `issues.md`의 그 이슈에서 「EditMode 테스트」 완료 조건이 "없음"인지 본다. 없으면 이 이슈는 Red와 Green을 건너뛴다(`editmode_conditions = 0`).

```text
[이슈 2][사전 점검] OK
```

## 1단계. 시나리오

- **할 일:** `.claude/skills/test-scenarios/SKILL.md`를 읽고 이슈 {N}에 대해 끝까지 한다(시그니처 → 시나리오 → 「Play로 확인」 옮기기). 두 승인은 자율 모드로 통과한다.
- **이미 동작 표시:** 이미 있는 코드만으로 통과할 것이 분명한 시나리오(앞 이슈에서 구현된 동작을 다시 확인하는 것)는 줄 끝에 ` (이미 동작)`을 붙인다. 예: `- [ ] [경계] \`Attendance.CheckIn\` — ... 그대로다 (이미 동작)`. Red가 이 표시를 기준으로 처음부터 통과해도 되는지 판단한다.
- **Play 조건 번호:** `issue-{N}.md` 3절 「Play로 확인」의 항목에 위에서부터 1, 2, 3… 번호를 붙여 `- [ ] **3-1. 받을 칸이 있을 때 열기**`처럼 적는다. 캡처 파일 이름에 쓴다.
- **STOP 조건:**
  - EditMode 완료 조건이 있는데 시나리오가 5개보다 적다.
  - EditMode 완료 조건 가운데 시나리오와 짝이 없는 것이 있다(2.x 대조 표).
  - 시그니처가 PRD ADR과 어긋나는데 문서에 근거가 없다.
  - Out of Scope에 있는 기능이 시그니처나 시나리오에 들어가야 한다.

```json
{
  "stage": "scenarios",
  "issue": 2,
  "status": "OK",
  "reason": null,
  "doc": "Docs/features/attendance/issue-2.md",
  "editmode_conditions": 3,
  "scenario_count": 12,
  "by_kind": { "normal": 4, "boundary": 5, "exception": 3 },
  "already_working": ["`Attendance.HasClaimable` — `1/1`이면 `false`다"],
  "unmatched_conditions": [],
  "play_checks": [
    { "id": "2-1", "title": "팝업 위 수령 버튼 누름" }
  ],
  "signature_changed_files": ["Assets/01_Script/Ingame/Click/Clicker.cs"]
}
```

## 2단계. Red

EditMode 완료 조건이 없으면 건너뛴다(`SKIP`).

- **할 일:** `.claude/skills/tdd-red/SKILL.md`를 읽고 이슈 {N}에 대해 한다. 단, 실패 이유는 아래처럼 나눠 세고, `tdd-red`의 "모두 `NotImplementedException`이어야 한다"는 이 분류로 바꿔 읽는다.
  - **구현이 없어서(`not_implemented`):** 실패 메시지나 스택에 `NotImplementedException`이 있다.
  - **있는 코드가 아직 그 일을 하지 않아서(`not_doing_yet`):** 이미 구현된 멤버를 부르고, 그 멤버가 예외 없이 끝났는데 단언이 기대값과 달라 실패했다. 예: 상한이 없는 `CheckIn`이 `7/3`을 `8/3`으로 만들어 `Is.EqualTo(7)`이 실패했다.
  - **그 밖(`other`):** 컴파일 오류, 테스트 준비 코드(준비 단계, 도우미)에서 난 예외, 기대 예외가 아닌 다른 예외, 잘못 쓴 Assert(시나리오와 다른 값, 언제나 참이거나 거짓인 단언).
- **처음부터 통과하는 테스트:** 시나리오에 ` (이미 동작)`이 붙은 것만 허락한다.
- **STOP 조건:**
  - `other`가 1개 이상이다.
  - 표시하지 않은 테스트가 처음부터 통과한다.
  - 표시한 테스트가 실패한다(이미 동작한다는 판단이 틀렸다).
  - 기존 테스트가 하나라도 실패한다.
  - 시그니처에 없는 멤버가 필요하다.

```json
{
  "stage": "red",
  "issue": 2,
  "status": "OK",
  "reason": null,
  "new_tests": 12,
  "failures": { "not_implemented": 9, "not_doing_yet": 2, "other": 0 },
  "other_details": [],
  "passing_from_start": ["AttendanceTests.HasClaimable_1_1이면_false다"],
  "passing_unmarked": [],
  "marked_but_failing": [],
  "existing_tests": { "total": 64, "passed": 64 },
  "lint": "OK",
  "compile_errors": 0,
  "files": [
    "Assets/01_Script/Tests/Editor/Attendance/AttendanceTests.cs",
    "Assets/01_Script/Outgame/Attendance/4.Domain/Attendance.cs"
  ]
}
```

## 3단계. Green

EditMode 완료 조건이 없으면 건너뛴다(`SKIP`). 최대 3번 돌린다.

- **할 일:** `.claude/skills/tdd-green/SKILL.md`를 읽고 이슈 {N}에 대해 한다. 「Play로 확인」은 만들지 않는다. 2·3번째에는 앞 결과의 `remaining_failures`를 넘긴다.
- **이 세션이 확인할 것:** 결과를 받은 뒤 `git status --porcelain -- Assets/01_Script/Tests`로 테스트 파일이 이번 Green에서 바뀌지 않았는지 본다(Red가 만든 파일 그대로인지 `git diff --name-only`로만 본다. 본문은 보지 않는다).
- **STOP 조건:**
  - 3번 돌려도 이번 이슈의 실패 테스트가 남는다.
  - 테스트를 고쳐야 통과한다(서브에이전트가 `needs_test_change`를 채웠거나, 테스트 파일이 바뀌었다).
  - 전에 통과하던 테스트가 깨진 채 끝났다.
  - 시그니처에 없는 공개 멤버가 필요하다.

```json
{
  "stage": "green",
  "issue": 2,
  "status": "OK",
  "reason": null,
  "attempt": 1,
  "failed_before": 11,
  "failed_after": 0,
  "remaining_failures": [],
  "checked_scenarios": 12,
  "changed_files": ["Assets/01_Script/Outgame/Attendance/4.Domain/Attendance.cs"],
  "needs_test_change": [],
  "all_tests": { "total": 76, "passed": 76 },
  "lint": "OK",
  "compile_errors": 0
}
```

## 4단계. 화면 연결

- **할 일:** Green(또는 이번 이슈)이 만든 코드를 씬과 프리팹에 잇는다. `issue-{N}.md`의 「만드는 것」, 「씬 연결」, 1.2절의 Inspector 칸(`[SerializeField]`), PRD ADR의 연결 방식을 근거로 한다.
  - **붙일 컴포넌트:** 스크립트가 붙어야 할 GameObject에 `unity command component add`로 붙인다.
  - **Inspector 칸:** 비어 있는 칸을 모두 채운다. 오브젝트 참조, 배열, 숫자, enum을 포함한다.
  - **버튼 이벤트:** 코드가 `onClick.AddListener`로 직접 거는 버튼은 버튼 참조 칸만 채운다. Inspector의 `OnClick` 목록으로 이어야 하는 것은 `unity command component set_field`로 `m_OnClick.m_PersistentCalls.m_Calls` 배열을 채운다.
  - **데이터 에셋:** 이슈가 `Assets/07_Data`의 에셋을 만들라고 하면 `unity command asset create`로 만들고 값을 채운다.
- **쓰는 명령:**
  - **칸 채우기:** `unity command component set_field --target <참조> [--component <타입>] --field <경로> --value <JSON>`
    - **씬 오브젝트:** 계층 경로(`/--- Manager ---/AttendanceManager`)와 `--component`로 가리킨다.
    - **프리팹 안의 컴포넌트:** 루트는 `--target <프리팹 경로> --component <타입>`, 자식은 `component get_fields`가 돌려주는 `globalId`(`GlobalObjectId_V1-…`)로 가리킨다.
    - **배열:** `<이름>.Array.size`로 크기를 정하고 `<이름>.Array.data[i]`로 하나씩 넣는다.
  - **씬 저장:** `unity command scene save`
  - **프리팹 저장:** `unity command prefab save_contents --prefab <경로>`. 이 명령은 자식 이름 바꾸기와 켜고 끄기만 받는다. 칸 값을 넣지는 못하므로, 칸은 위의 `set_field`로 넣은 뒤 저장 확인에 쓴다. `set_field`나 `component add`가 프리팹 안에서 듣지 않으면 `unity command script eval`로 `PrefabUtility.LoadPrefabContents` → `SerializedObject`로 값 넣기 → `PrefabUtility.SaveAsPrefabAsset` → `UnloadPrefabContents`를 하고, 결과 JSON의 `method`를 `"eval"`로 적는다.
  - **다시 읽기:** 채운 칸마다 `unity command component get_fields --target … --field … --detail value --result-only`로 다시 읽어 `null`이나 빈 배열이 아닌지 본다.
- **Git Bash 주의:** `/`로 시작하는 계층 경로를 넘길 때는 `MSYS_NO_PATHCONV=1`을 앞에 붙이고, `-`로 시작하는 값은 `--target=<값>`처럼 `=`로 붙인다.
- **하지 않는 것:** 프리팹과 씬의 구조(GameObject 만들기, 지우기, 옮기기, 이름 바꾸기)를 이슈가 시키지 않으면 바꾸지 않는다. 바꿔야 연결할 수 있으면 STOP이다. `Assets/04_Animation`은 건드리지 않는다. UI를 코드로 만들지 않는다.
- **STOP 조건:**
  - 다시 읽은 칸이 하나라도 비어 있다.
  - 어디에 무엇을 붙일지 문서에 근거가 없다(예: 같은 이름의 오브젝트가 여럿이고 어느 것인지 정해져 있지 않다).
  - 프리팹이나 씬의 구조를 바꿔야 한다.
  - 저장 뒤 `unity command console status`에 오류가 있다.

```json
{
  "stage": "wiring",
  "issue": 2,
  "status": "OK",
  "reason": null,
  "objects": [
    {
      "target": "Assets/02_Prefab/UI/HUD.prefab:AttendanceButton",
      "component": "UI_AttendanceButton",
      "added": true,
      "fields": [ { "field": "_button", "value": "AttendanceButton (Button)" } ],
      "method": "cli"
    }
  ],
  "assets_created": [],
  "saved": { "scenes": ["Assets/00_Scene/GameScene.unity"], "prefabs": ["Assets/02_Prefab/UI/HUD.prefab"] },
  "empty_fields": [],
  "console_errors": 0
}
```

## 5단계. Play 확인

- **할 일:** `issue-{N}.md` 3절 「Play로 확인」의 조건마다 볼 순서를 정하고 차례로 본다. 조건마다 Given을 만들고, When을 하고, Then을 읽어 비교한다.
- **Given 만들기(Play 전):**
  - 날짜나 저장값이 필요한 조건은 기기 시계를 바꾸지 않는다. Play를 켜기 전에 `unity command script eval`로 `PlayerPrefs`를 바꿔 둔다. 키 이름은 그 기능의 저장소 코드(예: `PlayerPrefsAttendanceRepository`)에서 읽는다. 예: 판정일을 어제로 적어 두면 진입 때 새 날이 된다.
  - **시험 계정:** 조건마다 새 계정이 필요하면 `autoloop-{N}-{조건 번호}-{yyyyMMddHHmmss}@test.local`처럼 겹치지 않는 이메일을 쓴다. 비밀번호는 `PasswordSpecification`을 읽고 규칙에 맞게 정한다. 쓴 이메일은 결과 JSON에 남긴다.
- **Play 켜기:** `unity command editor.playmode start`. 빌드 0번인 LoginScene에서 시작한다.
- **로그인:** `script eval`로 `new LogInOrRegisterUseCase().Execute(email, password)`를 부르고 성공을 확인한 뒤 `UnityEngine.SceneManagement.SceneManager.LoadScene("GameScene")`을 부른다. 다음 단계로 가기 전에 `script eval`을 되풀이해 활성 씬이 GameScene이고 필요한 매니저의 `Instance`가 있는지 확인한다. 고정 시간 sleep에 기대지 않는다.
- **When(누르기):** 버튼은 `script eval`로 그 `Button`을 찾아 `onClick.Invoke()`를 부른다. 버튼이 `interactable`이 아니면 누르지 않고 그 사실을 결과로 적는다.
- **Then(읽기):** 화면의 글(`TextMeshProUGUI.text`), 켜짐 상태(`activeInHierarchy`, `Canvas.enabled`), 값(`CurrencyManager.Instance.Get(...)`, 매니저의 `Get()`)을 `script eval`로 읽어 조건의 Then과 비교한다.
- **Console:** 조건을 시작할 때 `unity command console get --tail 1`로 커서를 받고, 끝날 때 `unity command console get --level warn --since <커서>`로 그 사이의 오류와 경고를 읽는다.
- **캡처:** 조건마다 `unity command capture game_view --output-path Docs/features/{기능}/play/issue-{N}-{조건 번호}.png --width 540 --height 1200`으로 남긴다. 폴더가 없으면 만든다.
- **Play 끄기:** 모든 조건을 본 뒤(또는 STOP으로 끝날 때도) `unity command editor.playmode stop`으로 끈다. Play 중에 씬과 프리팹을 저장하지 않는다.
- **같은 날 다시 진입 같은 조건:** Play를 끄고 다시 켜서 본다. 저장값은 Play 사이에 남는다.
- **STOP 조건:**
  - 어느 조건에서든 Console에 오류(Error, Exception)가 하나라도 있다.
  - 기대한 값이 나오지 않는다(Then과 다르다).
  - Given을 만들 방법이 문서와 코드로 정해지지 않는다(모호함).
  - Play가 켜지지 않거나 GameScene에 들어가지 못한다.

```json
{
  "stage": "play",
  "issue": 2,
  "status": "OK",
  "reason": null,
  "test_accounts": ["autoloop-2-1-20261208153000@test.local"],
  "checks": [
    {
      "id": "2-1",
      "title": "팝업 위 수령 버튼 누름",
      "given": "새 계정, 1일차 받을 칸",
      "action": "ClaimButton.onClick.Invoke()",
      "expected": "골드 +100, 카피바라 대미지 없음",
      "observed": "골드 0→100, Capybara 맞은 횟수 0",
      "result": "PASS",
      "console": { "errors": 0, "warnings": 0, "messages": [] },
      "capture": "Docs/features/attendance/play/issue-2-1.png"
    }
  ],
  "playmode_stopped": true
}
```

## 6단계. 완료 조건 검증

- **할 일:** `ac-verifier` 에이전트(subagent_type `ac-verifier`)를 띄운다. 요청에 기능과 이슈 번호, Red·Green·화면 연결·Play 확인의 결과 JSON을 넣는다. Play 확인에서 PASS한 조건은 "사람 대신 루프가 Play로 확인함"으로 알려 준다.
- **결과 모양:** `ac-verifier`의 기본 출력은 글이다. 이 루프에서는 자율 모드 문구와 아래 JSON 모양을 붙여 JSON으로 받는다.
- **STOP 조건:**
  - EditMode 완료 조건 가운데 ⚠️ 또는 ❌가 하나라도 있다.
  - 「Play로 확인」 조건 가운데 코드가 준비되지 않았거나 Play 확인이 FAIL인 것이 있다.
  - `ac-verifier`를 쓸 수 없다(에이전트 목록에 없다). Green을 한 서브에이전트로 대신하지 않는다.

```json
{
  "stage": "verify",
  "issue": 2,
  "status": "OK",
  "reason": null,
  "editmode": { "ok": 3, "partial": 0, "missing": 0 },
  "play": { "ready": 4, "not_ready": 0 },
  "items": [
    { "condition": "UI 위 누름 무시", "kind": "play", "verdict": "OK", "evidence": "Clicker.cs:42, Play 2-1 PASS" }
  ],
  "suggested_scenarios": [],
  "notes": []
}
```

`verdict`는 `"OK"`, `"PARTIAL"`, `"MISSING"` 셋 가운데 하나다.

## 7단계. Refactor

- **할 일:** `.claude/skills/tdd-refactor/SKILL.md`를 읽고 이슈 {N}에 대해 한다. 고칠 목록 승인은 자율 모드로 통과하되, 위험도 "낮음"만 고치고 "중간"은 `skipped`에 적는다. 매니저나 UI를 고쳤으면 `needs_play_recheck`에 적는다.
- **Play 재확인:** `needs_play_recheck`가 비어 있지 않으면 이 세션이 5단계를 한 번 더 돌린다(새 서브에이전트). 그 결과가 STOP이면 리팩터를 되돌리라고 새 서브에이전트에 맡기고, 이 이슈는 STOP이다.
- **STOP 조건:**
  - 리팩터 뒤 테스트가 깨진 채 끝났다(되돌리기도 실패했다).
  - 테스트 파일, 씬, 프리팹, 에셋이 바뀌었다(`git status`로 이 세션이 확인한다).

```json
{
  "stage": "refactor",
  "issue": 2,
  "status": "OK",
  "reason": null,
  "found": 4,
  "applied": ["SaveAndNotify()로 저장 후 알림 중복 정리"],
  "skipped": [],
  "reverted": [],
  "needs_play_recheck": ["Assets/01_Script/Outgame/Attendance/3.Manager/AttendanceManager.cs"],
  "changed_files": ["Assets/01_Script/Outgame/Attendance/3.Manager/AttendanceManager.cs"],
  "all_tests": { "total": 76, "passed": 76 },
  "lint": "OK",
  "compile_errors": 0
}
```

## 8단계. 커밋 (이 세션이 직접)

1. **결과 기록:** 커밋하기 전에 `issue-{N}.md` 끝에 「자율 루프 결과」 절을 적는다(아래 「끝날 때」 형식).
2. **파일 고르기:** `git status --porcelain --untracked-files=all`에서 이번 이슈의 파일만 고른다.
   - 각 단계 JSON의 `files`, `changed_files`, `saved`, `assets_created`, Play 캡처(`Docs/features/{기능}/play/issue-{N}-*.png`)
   - `Docs/features/{기능}/issue-{N}.md`, 그리고 시나리오 단계가 고친 `issues.md`·`prd.md`
   - 위 파일의 `.meta`와, 새로 생긴 폴더의 `.meta`
   - **넣지 않는 것:** 씬을 저장할 때 바뀌는 글꼴 에셋 `Assets/06_Font/LilitaOne SDF.asset`, `Assets/06_Font/ONE-Mobile-POP SDF.asset`. 그 밖에 어느 단계 JSON에도 없는 파일
3. **커밋:** 고른 파일만 `git add -- <파일들>` 한 뒤 `git commit -- <파일들>`로 커밋한다. 메시지는 `feat: {기능 한국어 이름} 이슈 {N} {이슈 제목}` 꼴이다(예: `feat: 출석 이슈 2 팝업 누름이 카피바라에 닿지 않게 하기`). 본문에 단계별 결과를 한 줄씩 적는다.
4. **남은 변경:** 커밋 뒤 `git status --porcelain`에 글꼴 에셋 말고 다른 파일이 남으면 보고에 적는다. 다음 이슈의 0단계가 깨끗한 트리를 요구하므로, 글꼴 에셋만 남았으면 `git restore -- "Assets/06_Font/LilitaOne SDF.asset" "Assets/06_Font/ONE-Mobile-POP SDF.asset"`로 되돌린다. 다른 파일이 남았으면 STOP이다.

```text
[이슈 2][커밋] OK (a1b2c3d, 파일 14개)
```

## STOP

STOP이면 그 이슈를 거기서 끝낸다. 사람에게 묻지 않는다.

1. **Play 끄기:** Play 모드가 켜져 있으면 `unity command editor.playmode stop`으로 끈다.
2. **기록:** `Docs/features/{기능}/issue-{N}.md` 끝에 「자율 루프 STOP」 절을 더한다(이미 있으면 그 아래에 새 항목을 더한다). 파일이 없으면 이 절만 든 파일을 만든다.

   ```markdown
   ## 자율 루프 STOP

   - **일시:** 2026-12-08 15:42
   - **단계:** Green (3번째)
   - **이유:** `AttendanceTests.판정일이_2026_12_07인_7_7에서_...`가 3번 고쳐도 실패한다. 기대 `1/0`, 실제 `8/7`
   - **마지막 결과 JSON:** (그 단계의 JSON 한 블록)
   - **남은 변경:** 커밋하지 않았다. `git status`에 파일 9개
   ```

3. **커밋하지 않는다:** STOP한 이슈의 변경은 커밋하지 않고 작업 트리에 남긴다. 사람이 보고 정한다.
4. **범위:** `2-5`를 돌리던 중이면 뒤 이슈는 돌리지 않는다.

## 끝날 때

이슈마다 `issue-{N}.md` 끝의 「자율 루프 결과」 절(STOP이면 「자율 루프 STOP」 절 위)과 최종 보고에 아래를 남긴다.

```markdown
## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 12개(정상 4, 경계 5, 예외 3), Play 4개 |
| Red | OK | 새 12개 실패(구현 없음 9, 아직 안 함 3) |
| Green | OK | 2번째에 통과, 76/76 |
| 화면 연결 | OK | 칸 7개, 씬 1·프리팹 1 저장 |
| Play 확인 | OK | 4개 PASS |
| 완료 조건 검증 | OK | EditMode 3/3, Play 4/4 |
| Refactor | OK | 2개 고침, Play 재확인 PASS |
| 커밋 | OK | a1b2c3d |

### Play 확인에서 본 것

| 조건 | 결과 | 본 것 | 캡처 |
| --- | --- | --- | --- |
| 2-1 팝업 위 수령 버튼 누름 | PASS | 골드 0→100, 카피바라 맞은 횟수 0, Console 오류 0 | `Docs/features/attendance/play/issue-2-1.png` |
```

- 커밋 해시는 커밋 뒤에야 알 수 있으므로, 문서의 표에는 "커밋 | OK | (이 커밋)"으로 적고 최종 보고에만 해시를 적는다.
- 최종 보고의 첫 줄은 `이슈 2-5: 2 OK, 3 OK, 4 STOP(Green 3번 실패), 5 안 돌림`처럼 이슈별 결과를 한 줄로 적는다.
- 쓴 시험 계정, 남은 변경, 사람이 봐야 할 것(Refactor `skipped`, verify `notes`, STOP 이유)을 이어서 적는다.
