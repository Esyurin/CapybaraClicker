# PlayerDataSave Tasks

## Status

Draft

## References

- Spec: `Docs/Specs/PlayerDataSaveSpec.md` (Approved)
- ADR:
  - `Docs/ADR/PlayerDataSave/001-SaveSchedulerInDomain.md` (Accepted)
  - `Docs/ADR/PlayerDataSave/002-SingleInFlightSave.md` (Accepted)
  - `Docs/ADR/ServerAuth/001-ExpectedStatusLogging.md` (Accepted, 참고)
- Design: 없음

## Slice Overview

슬라이스는 저장이 일어나는 경우별로 나눴다.

1. 평소에는 모아 두었다가 3초마다 저장한다.
2. 젬은 바로 저장한다.
3. 실패하면 다시 저장한다.
4. 앱이 꺼질 때 저장한다.

VS-001이 끝나면 저장 요청이 3초 주기로 바뀐 채 게임이 정상 동작한다. 그 뒤 슬라이스는 경우를 하나씩 더한다.

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 골드·업그레이드 변경을 모아 3초마다 한 번에 저장한다 | ADR-001, ADR-002 | Done |
| VS-002 | 젬이 바뀌면 바로 저장한다 | VS-001 | Done |
| VS-003 | 저장이 실패하면 경고만 남기고 다음 주기에 다시 저장한다 | VS-001 | Done |
| VS-004 | 앱이 백그라운드로 가거나 꺼질 때 미저장 변경을 저장한다 | VS-001 | Done |

- ADR-001과 ADR-002는 2026-12-16에 승인되었다. 막힌 슬라이스는 없다.
- VS-002, VS-003, VS-004는 서로 의존하지 않는다. VS-001 뒤에 어느 것을 먼저 해도 된다.

## Enabler Tasks

없음. 저장 스케줄러는 처음 쓰는 VS-001 안에서 만든다. 서버 요청(`ServerApi`)과 진행 데이터 저장소(`ServerPlayerDataRepository`)는 이미 있다.

## Vertical Slices

### VS-001. 골드·업그레이드 변경을 모아 3초마다 한 번에 저장한다

**Goal**
- 재화나 업그레이드 레벨이 바뀌면 바로 보내지 않고 모아 둔다. 미저장 변경이 처음 생긴 때부터 3초 뒤에 진행 데이터 전체를 한 번 저장한다.
- 저장 요청은 한 번에 하나만 보낸다.

**Outcome**
- 자동 공격만 도는 상태에서 저장 요청이 약 3초 간격으로 나간다. 변경이 없으면 요청이 나가지 않는다.
- 다시 로그인하면 마지막으로 저장된 값이 보인다.
- 이 슬라이스에서는 젬도 3초 규칙을 따른다(즉시 저장은 VS-002). 실패하면 경고만 남고 다시 보내지 않는다(재저장은 VS-003).

**Requirements**
- FR-001, FR-002, FR-003, FR-004, FR-008(저장 중 생긴 변경), FR-009, NFR-002
- AC-001, AC-002, AC-003, AC-007(골드 부분), AC-008, AC-010

**Dependencies**
- ADR-001, ADR-002

**Scope**
- 포함: 저장 스케줄러(변경 기록, 3초 판단, 저장 중 상태), 저장소의 지연 저장, 매니저의 `Update`, 저장 시작 시 스냅샷
- 제외: 젬 즉시 저장(VS-002), 실패 재저장과 로그 정리(VS-003), 백그라운드·종료 저장(VS-004)

**Implementation Tasks**
- [x] T-001. `Assets/01_Script/Outgame/PlayerData/4.Domain/PlayerDataSaveScheduler.cs`를 만든다. 순수 C# 클래스이고 Unity API를 쓰지 않는다.
  - 상수: 저장 간격 3초(`SaveIntervalSeconds`).
  - 상태: 미저장 변경이 처음 생긴 시각(`double?`), 저장 중 여부.
  - `MarkChanged(double now)`: 미저장 변경이 없으면 처음 생긴 시각을 `now`로 둔다. 이미 있으면 그대로 둔다. 대기를 늘리지 않는다.
  - `ShouldStartSave(double now)`: 저장 중이면 false. 미저장 변경이 없으면 false. 처음 생긴 시각부터 3초 이상 지났으면 true.
  - `OnSaveStarted()`: 미저장 표시를 지우고 저장 중으로 둔다.
  - `OnSaveCompleted(bool success, double now)`: 저장 중을 푼다. 이 슬라이스에서는 결과와 상관없이 같게 처리한다(실패 처리는 VS-003). 저장 중에 `MarkChanged`로 생긴 미저장 변경은 그대로 남는다.
- [x] T-002. `Assets/01_Script/Tests/Editor/PlayerData/PlayerDataSaveSchedulerTests.cs`에 EditMode 테스트를 쓴다.
  - 변경이 없으면 `ShouldStartSave`가 false다.
  - 변경 후 2.9초에는 false, 3.0초에는 true다.
  - 0초, 1초, 2초에 변경해도 3초에 true다(대기를 늘리지 않음).
  - 저장을 시작한 뒤에는 3초가 지나도 false다(저장 중).
  - 저장 중에 변경이 생기면, 완료 뒤 그 변경 시각부터 3초에 true다.
  - 저장 완료 뒤 변경이 없으면 false다.
- [x] T-003. `Outgame/PlayerData/5.Repository/ServerPlayerDataRepository.cs`를 고친다.
  - 저장 스케줄러를 필드로 갖는다.
  - `Save(Currency)`와 `SaveLevel`: 메모리의 진행 데이터만 바꾸고 `MarkChanged(Time.realtimeSinceStartupAsDouble)`를 부른다. `SendAsync().Forget()`과 `Debug.Log("재화 저장")`, `Debug.Log("레벨 저장")`을 지운다.
  - `TrySaveIfDue(double now)`(public): `ShouldStartSave(now)`가 true면 `OnSaveStarted()`를 부르고 저장을 보낸다.
  - 저장 보내기(`SendAsync`): 시작할 때 진행 데이터를 JSON으로 만든다(스냅샷). POST가 끝나면 `OnSaveCompleted(success, 현재 시각)`을 부른다. 실패하면 지금처럼 경고를 남긴다.
- [x] T-004. `Outgame/PlayerData/3.Manager/PlayerDataManager.cs`에 `private void Update()`를 더한다.
  - `_repository`가 null이면 바로 끝낸다(로드 전, FR-009).
  - `_repository.TrySaveIfDue(Time.realtimeSinceStartupAsDouble)`를 부른다.
- [x] T-005. 검증한다.
  - `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 통과한다.
  - Console에 컴파일 오류가 없다. EditMode 테스트를 모두 통과한다.
  - Play 모드에서 서버 요청 로그로 확인한다.
    - 자동 공격만 도는 상태로 30초 동안 `POST /player`가 약 3초 간격, 11번 이하로 나간다(AC-001).
    - 골드를 한 번 바꾸면 3초(±0.5초) 뒤에 1번 나간다(AC-003).
    - 변경이 없는 10초 동안 0번이다(AC-002).
    - 로그인 뒤 로드가 끝나기 전에 0번이다(AC-008).
  - Play를 멈췄다가 다시 로그인하면 마지막으로 저장된 골드와 업그레이드가 보인다.

**Acceptance Criteria**
- Spec AC-001, AC-002, AC-003, AC-008을 만족한다.
- 저장 요청이 나간 직후 골드가 더 바뀌면, 다음 주기 저장 뒤 서버 값이 최신 값과 같다(AC-007의 골드 부분).
- AC-010: Console에 컴파일 오류가 없다.

**Verification**
- EditMode: `PlayerDataSaveSchedulerTests`
- Play 모드: 서버 요청 로그로 요청 수와 간격을 세고, 다시 로그인해서 값을 확인한다.

**검증 결과 (2026-12-16)**
- EditMode 테스트 전체 통과(새 테스트 6개 포함). 린트 통과. Console 컴파일 오류 없음.
- 자동 공격만 도는 30초 동안 `POST /player` 10번, 간격 약 3초(AC-001). 변경 없는 13초 동안 0번(AC-002).
- 골드 변경 약 3초 뒤 1번 저장, 저장 직후 다시 바꾼 값도 다음 주기에 저장되어 서버 값과 화면 값이 같음(AC-003, AC-007 골드 부분).
- 로그인 뒤 `GET /player` 전에 `POST /player` 없음(AC-008). 업그레이드 구매는 즉시 저장되지 않고 다음 주기 저장에 레벨과 골드가 함께 들어감(EC-002).
- 다시 로그인하면 저장된 골드와 업그레이드 레벨이 이어짐.
- 설계상 변경: 저장 완료 알림은 이 VS에서 매개변수 없이 선언했다(`OnSaveCompleted()`). 성공 여부와 시각은 VS-003에서 더한다. 저장 시작 알림은 `SendAsync` 첫 단계에 둔다.

**Definition of Done**
- T-001~T-005 완료
- 업그레이드 구매, 클릭, 자동 공격, 출석 보상이 지금처럼 동작한다.
- 변경마다 찍히던 디버그 로그가 남지 않는다.

### VS-002. 젬이 바뀌면 바로 저장한다

**Goal**
- 젬 잔액이 바뀌면 3초를 기다리지 않고 진행 데이터 전체를 저장한다. 이때 진행 중이던 3초 대기는 취소된다.

**Outcome**
- 출석 보상으로 젬을 받는 순간 저장 요청이 나가고, 그 요청에 그때까지의 골드도 들어 있다.

**Requirements**
- FR-005, FR-008(저장 중 젬 변경)
- AC-004, AC-007, AC-010

**Dependencies**
- VS-001, ADR-001, ADR-002

**Scope**
- 포함: 젬 판단, 즉시 저장 요청, 저장 중 젬 변경 처리
- 제외: 즉시 저장의 실패 처리(VS-003)

**Implementation Tasks**
- [x] T-006. `PlayerDataSaveScheduler`에 즉시 저장을 더한다.
  - `MarkCurrencyChanged(CurrencyType type, double now)`: `MarkChanged(now)`를 부르고, `type`이 `CurrencyType.Gem`이면 즉시 저장 요청을 켠다.
  - `ShouldStartSave(now)`: 저장 중이 아니고 즉시 저장 요청이 켜져 있으면 3초와 상관없이 true다.
  - `OnSaveStarted()`: 즉시 저장 요청도 끈다. 3초 대기도 함께 없어진다.
  - 저장 중에 젬이 바뀌면 요청이 켜진 채 남는다. 앞선 저장이 끝나면 바로 true가 된다.
- [x] T-007. `PlayerDataSaveSchedulerTests`에 테스트를 더한다.
  - 젬 변경 직후(0초) true다.
  - 골드 변경 1초 뒤 젬이 바뀌면 바로 true이고, 저장 시작 뒤 미저장 변경이 없다(3초 대기 취소).
  - 골드 변경은 즉시 true가 아니다.
  - 저장 중 젬 변경 → 완료 직후 true다.
- [x] T-008. `ServerPlayerDataRepository.Save(Currency)`가 `MarkCurrencyChanged(currency.Type, now)`를 부르게 바꾼다. `SaveLevel`은 `MarkChanged`를 그대로 쓴다.
- [x] T-009. 검증한다.
  - 린트, EditMode 테스트, Console을 확인한다.
  - Play 모드에서 출석 보상을 받으면(필요하면 `AttendanceDebugMenu`로 칸을 연다) 그 순간 `POST /player`가 나간다. 본문에 젬과 그때의 골드가 함께 들어 있다(AC-004).
  - 젬을 짧은 간격으로 두 번 바꾸면 요청이 순서대로 나가고, 서버에 마지막 값이 남는다(AC-007, EC-004).

**Acceptance Criteria**
- Spec AC-004, AC-007을 만족한다.
- 업그레이드 구매는 즉시 저장되지 않는다(EC-002).
- AC-010: Console에 컴파일 오류가 없다.

**Verification**
- EditMode: `PlayerDataSaveSchedulerTests`
- Play 모드: 출석 보상과 서버 요청 로그

**검증 결과 (2026-12-16)**
- EditMode 테스트 173개 모두 통과(즉시 저장 테스트 6개 추가). 린트 통과. Console 컴파일 오류 없음.
- 젬을 더하면 15~19ms 뒤 `POST /player`가 나가고 그때의 골드도 함께 저장됨. 골드를 더한 지 3초 시점에 추가 요청 없음(AC-004).
- 같은 프레임에 젬을 두 번 더하면 저장 1번, 0.2초 간격이면 2번이 순서대로 나가고 서버에 마지막 값이 남음(AC-007, EC-004).
- 젬으로 사는 업그레이드(황금 카피바라) 구매는 즉시 저장되고, 골드로 사는 업그레이드는 3초 규칙을 따름(EC-002).
- 출석 보상표 요청이 404라(`/tables/attendance`, 서버에는 `/tables/attendance_reward`만 있음, 이번 작업 전부터 있던 문제) 출석 보상 대신 `script_eval`로 젬을 더해 확인했다.

**Definition of Done**
- T-006~T-009 완료
- VS-001의 3초 주기 저장이 그대로 동작한다.

### VS-003. 저장이 실패하면 경고만 남기고 다음 주기에 다시 저장한다

**Goal**
- 저장이 실패하면 Console에 경고 1번만 남기고, 실패한 변경을 다음 3초 주기에 다시 보낸다.

**Outcome**
- 서버를 끈 채로 플레이하면 3초마다 경고만 남고 게임은 끊기지 않는다. 서버를 켜면 다음 주기에 최신 데이터가 저장된다.

**Requirements**
- FR-007, NFR-001
- AC-005, AC-009, AC-010, EC-005, EC-006

**Dependencies**
- VS-001, ADR-002

**Scope**
- 포함: 실패 시 미저장 복원, 실패 로그 수준, POST 오류 로그 끄기 오버로드
- 제외: 실패 팝업이나 사용자 안내(Spec 범위 밖)

**Implementation Tasks**
- [x] T-010. `PlayerDataSaveScheduler.OnSaveCompleted(false, now)`에 실패 처리를 더한다.
  - 미저장 변경을 되돌린다. 처음 생긴 시각은 `now`로 둔다. 저장 중에 생긴 미저장 변경이 있으면 더 이른 시각을 그대로 쓴다.
  - 실패한 저장이 즉시 저장이었어도 다시 켜지 않는다(EC-006). 저장 중에 새로 켜진 즉시 저장 요청은 그대로 둔다.
- [x] T-011. `PlayerDataSaveSchedulerTests`에 테스트를 더한다.
  - 실패 직후에는 false, 실패 시각부터 3초에 true다.
  - 젬 즉시 저장이 실패하면 바로 true가 아니라 3초 뒤 true다.
  - 저장 중에 젬이 바뀐 뒤 앞선 저장이 실패하면 바로 true다.
  - 성공하면 미저장으로 되돌리지 않는다.
- [x] T-012. `Assets/01_Script/Core/Server/ServerApi.cs`에 오류 로그를 끄고 POST하는 오버로드를 더한다.
  - 예: `PostAsync(string path, string json, bool logError)`. 실패해도 `logError`가 false면 오류를 남기지 않는다. 상태 코드와 본문은 지금처럼 돌려준다.
  - 기존 `PostAsync(path, json, params long[] expectedStatusCodes)`는 바꾸지 않는다. 다른 호출부에서 어느 오버로드가 골라지는지 컴파일로 확인한다.
- [x] T-013. `ServerPlayerDataRepository`의 저장 보내기가 새 오버로드를 `logError: false`로 쓰게 한다. 실패하면 상태 코드를 담은 경고를 1번만 남긴다.
- [x] T-014. 검증한다.
  - 린트, EditMode 테스트, Console을 확인한다.
  - Play 모드에서 서버를 끈 채로 골드를 바꾼다. 3초마다 경고만 남고 오류는 남지 않는다. 30초 동안 클릭과 자동 공격이 끊기지 않는다(AC-009).
  - 서버를 켜면 다음 주기에 최신 데이터가 저장되고, 다시 로그인하면 그 값이 보인다(AC-005).
  - 회귀: 인증 POST의 실패 로그가 `ServerAuthSpec`대로 남는다.

**Acceptance Criteria**
- Spec AC-005, AC-009를 만족한다.
- 젬 즉시 저장이 실패하면 3초 뒤 다시 저장된다(EC-006).
- AC-010: Console에 컴파일 오류가 없다.

**Verification**
- EditMode: `PlayerDataSaveSchedulerTests`
- Play 모드: 서버를 끄고 켜며 Console 로그와 다시 로그인한 뒤의 값을 확인한다.

**검증 결과 (2026-12-16)**
- 스케줄러 EditMode 테스트 17개 통과(실패 테스트 5개 추가, 기존 테스트는 완료 알림 선언 확장에 맞춰 호출만 바꿈). 린트 통과. Console 컴파일 오류 없음.
- 서버를 끈 30초 동안 경고 "진행 데이터를 저장하지 못했습니다. 다음 주기에 다시 저장합니다. (0)"만 약 3초마다 11번 남고 오류는 0개. 골드는 계속 오르고 프레임도 멈추지 않음(AC-009, NFR-001, EC-005).
- 서버를 켜자 다음 주기에 최신 값이 저장되고, 다시 로그인하면 그 값부터 이어짐(AC-005).
- 서버를 끈 채 젬으로 업그레이드를 사면 즉시 시도 뒤 실패하고, 그 뒤로는 3초 규칙으로 다시 시도함(EC-006).
- 참고: Windows에서는 꺼진 localhost 포트로 연결할 때 실패까지 약 2초가 걸린다. 그래서 변경이 없을 때의 재시도 간격은 약 5초(3초 대기 + 2초 실패)다.
- 서버를 끈 채 로그인하면 인증 POST의 오류 로그와 "서버에 연결할 수 없습니다."가 예전처럼 나옴(기존 POST 로그 회귀 없음).

**Definition of Done**
- T-010~T-014 완료
- 다른 서버 요청(인증, 계산, 출석 보상표)의 로그가 바뀌지 않는다.

### VS-004. 앱이 백그라운드로 가거나 꺼질 때 미저장 변경을 저장한다

**Goal**
- 앱이 백그라운드로 가거나 꺼질 때 미저장 변경이 있으면 3초를 기다리지 않고 바로 저장을 보낸다.

**Outcome**
- 골드를 바꾸고 3초가 지나기 전에 Play를 멈추거나 앱이 포커스를 잃으면, 그때 저장 요청이 나간다.

**Requirements**
- FR-006
- AC-006, AC-010, EC-007, EC-009

**Dependencies**
- VS-001, ADR-002

**Scope**
- 포함: 백그라운드 전환과 종료 때 저장, 저장 중이어도 보내기
- 제외: 응답 보장, 종료 지연

**Implementation Tasks**
- [x] T-015. `ServerPlayerDataRepository`에 `SaveNowIfDirty()`(public)를 더한다.
  - 미저장 변경이 없으면 아무것도 하지 않는다.
  - 있으면 저장 중이어도 `OnSaveStarted()`를 부르고 바로 보낸다. 응답은 기다리지 않는다.
  - 스케줄러에 미저장 변경이 있는지 알려 주는 읽기 프로퍼티(예: `HasPendingChanges`)를 더한다. 필요하면 `PlayerDataSaveSchedulerTests`에 테스트를 더한다.
- [x] T-016. `PlayerDataManager`에 `private void OnApplicationPause(bool pauseStatus)`와 `private void OnApplicationQuit()`을 더한다.
  - `_repository`가 null이면 아무것도 하지 않는다.
  - pause가 true일 때와 종료할 때 `_repository.SaveNowIfDirty()`를 부른다.
- [x] T-017. 응답이 늦게 오거나 Play가 멈춘 뒤에 와도 오류 없이 끝나게 한다(EC-009).
  - 저장 완료를 처리할 때 예외가 나가지 않는지 확인한다. VS-003의 로그 오버로드로 중단된 요청이 오류를 남기지 않는지 확인한다.
- [x] T-018. 검증한다.
  - 린트, EditMode 테스트, Console을 확인한다.
  - Play 모드에서 골드를 바꾸고 1~2초 안에 Play를 멈추면 서버 요청 로그에 `POST /player`가 남는다(AC-006, EC-007).
  - Run In Background를 끈 상태에서 Game 뷰가 포커스를 잃게 해 pause를 확인한다. Editor에서 재현되지 않으면 그 사실을 기록하고 종료 경로만 확인한다.
  - Play를 멈출 때 Console에 오류가 없다(EC-009).

**Acceptance Criteria**
- Spec AC-006을 만족한다.
- 저장 요청 중에 Play를 멈춰도 오류가 남지 않는다(EC-009).
- AC-010: Console에 컴파일 오류가 없다.

**Verification**
- Play 모드: Play 중지와 포커스 잃음에서 서버 요청 로그와 Console을 확인한다.

**검증 결과 (2026-12-16)**
- 설계상 변경: 스케줄러의 저장 중 표시를 참/거짓에서 응답을 기다리는 요청 수로 바꿨다. 바로 저장으로 요청이 겹친 뒤 하나만 끝나도 평소 주기가 새 요청을 얹지 않게 하려는 것이다(설계 문서 2장).
- 전체 EditMode 테스트 182개 통과(스케줄러 테스트 4개 추가). 린트 통과. Console 컴파일 오류 없음.
- 골드를 더하고 같은 프레임에 Play를 멈추면 `POST /player` 1번이 나가고, 서버 골드가 멈추기 직전 값(1006)과 같음(AC-006, EC-007). 다시 로그인하면 그 값부터 이어짐.
- 변경이 없을 때 Play를 멈추면 `POST /player`가 나가지 않음.
- Play를 멈춘 뒤 몇 초 기다려도 Console 오류·경고 0개(EC-009). 서버를 끈 채 골드를 바꾸고 멈춰도 오류·경고 0개.
- 일시 정지: Editor의 Pause(`EditorApplication.isPaused`)로는 `OnApplicationPause`가 불리지 않아 POST가 나가지 않았다. Game 뷰 포커스 잃기는 MCP로 사용자 화면의 창 포커스를 옮겨야 해서 하지 않았다. 대신 같은 메서드를 리플렉션으로 직접 불러 확인했다. false로 부르면 보내지 않고, true로 부르면 즉시 `POST /player` 1번이 나가 서버 값이 최신(1512)이 됨. 실제 모바일 백그라운드 전환은 기기에서 확인해야 한다.

**Definition of Done**
- T-015~T-018 완료
- VS-001의 주기 저장과 저장 중 하나만 보내기가 평소에는 그대로 동작한다.

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-002 |
| FR-002 | VS-001 | AC-001, AC-003 |
| FR-003 | VS-001 | AC-002 |
| FR-004 | VS-001 | AC-001 |
| FR-005 | VS-002 | AC-004 |
| FR-006 | VS-004 | AC-006 |
| FR-007 | VS-003 | AC-005 |
| FR-008 | VS-001(저장 중 변경), VS-002(저장 중 젬 변경) | AC-007 |
| FR-009 | VS-001 | AC-008 |
| NFR-001 | VS-003 | AC-009 |
| NFR-002 | VS-001 | AC-001 |
| 전체 | 모든 슬라이스 | AC-010 |

빠진 Must 요구사항은 없다.

## Pending Decisions

해결된 결정:

- **ADR-001, ADR-002** → 2026-12-16 승인(Accepted).

남은 결정: 없음.

참고:

- **요청 수 확인 방법:** 서버 코드는 고치지 않는다. `capybara-server`의 요청 로그로 센다. 로그로 부족하면 `PlayerDataLoadRetry` 때처럼 프로젝트 밖 로컬 프록시(8000 → 8001)를 쓴다. 영향: VS-001 T-005, VS-002 T-009, VS-004 T-018.
- **저장 중 젬 변경:** Spec FR-005의 "바로 저장"을 ADR-002에 따라 "앞선 응답 직후 저장"으로 구현한다. Spec은 고치지 않는다.

## Final Verification

- Spec의 Must 요구사항 FR-001~FR-009, NFR-001~NFR-002를 AC-001~AC-010으로 다시 확인한다.
- 처음부터 끝까지 이어서 돈다.
  - 로그인 → 자동 공격 30초 → 업그레이드 구매 → 출석 보상(젬) → 서버 끔 → 30초 플레이 → 서버 켬 → Play 중지 → 다시 로그인해 값 확인
- 회귀:
  - `PlayerDataLoadRetrySpec` AC-003(정상 로그인과 데이터 표시)
  - `ServerAuthSpec`의 인증 실패 로그
  - 계산·출석 보상표 요청의 오류 로그
- EditMode 테스트를 모두 통과한다. Console에 컴파일 오류가 없다. 린트를 통과한다.
- 변경마다 찍히던 디버그 로그, 임시 코드, 테스트용 프록시 설정이 프로젝트에 남지 않았는지 확인한다.
