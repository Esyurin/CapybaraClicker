# 진행 데이터 로드 실패 처리 설계 개요

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드). 개요 문서라 구현 단계와 검증 시나리오는 각 VS 문서에 둔다.
- **근거 문서:** `Docs/Tasks/PlayerDataLoadRetryTasks.md`, `Docs/Specs/PlayerDataLoadRetrySpec.md`, `Docs/ADR/PlayerDataLoadRetry/001-RetryFlowInUseCase.md`, `Docs/ADR/PlayerDataLoadRetry/002-GetTimeoutAndLogControl.md`
- **승인:** 2026-12-16

## VS 문서 목록

| VS | 문서 | 상태 |
| --- | --- | --- |
| VS-001 로그인부터 데이터 로드까지 로그인 화면을 막고 "불러오는 중"을 보인다 | [PlayerDataLoadRetryDesign_VS001.md](PlayerDataLoadRetryDesign_VS001.md) | 구현됨 (`3aae925`) |
| VS-002 데이터 로드가 실패하면 1·2·4초 간격으로 3번 다시 시도하고 횟수를 보인다 | [PlayerDataLoadRetryDesign_VS002.md](PlayerDataLoadRetryDesign_VS002.md) | 구현됨 |
| VS-003 재시도까지 모두 실패하면 재시작 팝업을 띄우고 LoginScene을 다시 연다 | [PlayerDataLoadRetryDesign_VS003.md](PlayerDataLoadRetryDesign_VS003.md) | 구현됨 |
| VS-004 서버가 답하지 않으면 5초 뒤 실패로 보고, Console에 경고 3번·오류 1번만 남긴다 | [PlayerDataLoadRetryDesign_VS004.md](PlayerDataLoadRetryDesign_VS004.md) | 작성됨 |

## 1. 기능 개요

로그인에 성공하면 GameScene을 열기 전에 서버에서 진행 데이터(재화, 업그레이드)를 받는다. 이 기능은 세 가지를 더한다.

- 그 과정 동안 로그인 화면의 조작을 막는다.
- 로드가 실패하면 1·2·4초 간격으로 3번 다시 시도한다.
- 끝내 실패하면 재시작 팝업으로 LoginScene을 다시 연다.

데이터를 받지 못한 채로는 GameScene에 들어가지 않는다. 빈 데이터로 시작하면 서버의 진행 데이터를 덮어쓰기 때문이다.

## 2. 기존 코드 분석 (2026-12-16 기준, 커밋 `23cc63c`)

- **`UI_Login`(`Assets/01_Script/UI/Login/UI_Login.cs`):** 로그인 화면이다.
  - 로그인 버튼을 누르면 가입·로그인 유스케이스(`LogInOrRegisterUseCase`)를 기다린다.
  - 성공하면 진행 데이터를 한 번 불러오고(`PlayerDataManager.LoadAsync`), 성공하면 GameScene을 비동기로 연다.
  - 처리 중에는 `_isLoading` 플래그와 로그인 버튼의 interactable만으로 막는다. 입력 칸과 ModeLink는 계속 눌린다.
- **`UI_Login.prefab`(`Assets/02_Prefab/UI/UI_Login.prefab`):**
  - 루트 `UI_Login`이 Canvas다. 자식은 Background → Header → LoginPanel → LoadingPanel(처음엔 꺼짐) 순서다.
  - LoginPanel에는 레이아웃 그룹이 붙어 있다. 자식은 MessageText, EmailInput, PasswordInput, ConfirmGroup(꺼짐), Spacer, LoginButton, ModeLink다.
  - LoginScene은 이 프리팹의 인스턴스를 쓴다.
- **`PlayerDataManager`:** 씬을 넘어 사는 싱글톤이다. `LoadAsync`는 다 읽은 뒤에만 저장소를 바꾸고, 실패하면 이전 저장소를 남긴다.
- **`ServerPlayerDataRepository.LoadAsync`:**
  - 2xx가 아니면 `InvalidOperationException`을 던진다.
  - JSON을 읽지 못하면 `JsonException`이 그대로 나간다. `UI_Login`은 이것을 잡지 않는다.
- **`ServerApi.GetAsync`:** 대기 시간 제한이 없고, 실패하면 늘 `Debug.LogError`를 남긴다.
- **`SingletonBehaviour<T>`:** 이미 인스턴스가 있으면 새로 생긴 오브젝트를 지운다. LoginScene을 다시 열어도 매니저가 중복되지 않는다.
- **`AccountManager.SignOut`:** 들고 있던 이메일을 비운다.

## 3. 목표 구조 (ADR-001, ADR-002)

아래는 VS-004까지 끝났을 때의 구조다. 각 선언은 그것을 처음 만드는 VS 문서에서 정의한다.

```mermaid
classDiagram
    class UI_Login {
        로그인 화면 잠금·처리 중 표시 (VS-001)
        재시도 횟수 표시 (VS-002)
        재시작 팝업 (VS-003)
    }
    class LoadPlayerDataUseCase {
        재시도 반복·로그 수준 (VS-002, VS-004)
    }
    class PlayerDataLoadRetryPolicy {
        최대 3번, 1·2·4초 (VS-002)
    }
    class PlayerDataManager {
        한 번 불러오기 (기존)
    }
    class ServerPlayerDataRepository {
        실패를 한 모양으로 (VS-002)
        5초 제한·로그 끔으로 요청 (VS-004)
    }
    class ServerApi {
        GetAsync 선택 인자 (VS-004)
    }
    UI_Login --> LoadPlayerDataUseCase
    LoadPlayerDataUseCase --> PlayerDataLoadRetryPolicy
    LoadPlayerDataUseCase --> PlayerDataManager
    PlayerDataManager --> ServerPlayerDataRepository
    ServerPlayerDataRepository --> ServerApi
```

**상태 소유권**

- **로그인 화면의 잠금, 처리 중 표시, 팝업:** `UI_Login`
- **재시도 횟수와 대기:** 한 번의 실행 동안 `LoadPlayerDataUseCase`가 지역 상태로 갖는다. 숫자 규칙은 `PlayerDataLoadRetryPolicy`가 정한다.
- **진행 데이터:** `PlayerDataManager`가 들고 있는 저장소. 성공했을 때만 바뀐다.
- **로그인 상태:** `AccountManager`
