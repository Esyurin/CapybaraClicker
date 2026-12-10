# AttendanceRewardCsv Tasks

## Status

Draft

## References

- Spec: `Docs/Specs/AttendanceRewardCsvSpec.md` (Approved)
- ADR:
  - `Docs/ADR/AttendanceRewardCsv/001-CsvHelperForRewardCsv.md` (Accepted)
  - `Docs/ADR/AttendanceRewardCsv/002-RewardLoadingFlow.md` (Accepted)
- Design: `Docs/Designs/Attendance/MidnightCheckDesign.md` (진입·복귀·주기 판정 흐름. 이번에 바꾸지 않는다)
- 서버: `C:\Users\tmdgn\PycharmProjects\capybara-server` `GET /tables/attendance`

## Slice Overview

슬라이스는 Spec 5.1절의 상태 전이를 기준으로 나눴다.

- **VS-001:** Loading → Ready가 핵심 흐름이다. 서버의 지금 CSV로 출석 전체가 동작하게 만든다.
- **VS-002:** Loading → Unavailable일 때 플레이어가 보는 결과(안내)를 만든다.
- **VS-003:** CSV 표기 차이를 받아들이는 규칙을 더한다.

| ID | Slice | Dependencies | Status |
| --- | --- | --- | --- |
| VS-001 | 서버 CSV 보상으로 출석이 동작한다 | - | Done |
| VS-002 | 보상을 못 받으면 출석 버튼이 안내를 보여 준다 | VS-001 | Pending |
| VS-003 | 표기가 조금 달라도 CSV를 읽는다 | VS-001 | Pending |

VS-002와 VS-003은 서로 의존하지 않는다. 구현 순서는 VS-001 → VS-002 → VS-003으로 한다. 플레이어에게 보이는 실패 처리가 표기 허용보다 위험이 크기 때문이다.

## Enabler Tasks

없음. CsvHelper 설치는 VS-001이 처음 쓰므로 VS-001 안에 둔다.

## Vertical Slices

### VS-001. 서버 CSV 보상으로 출석이 동작한다

**Goal**
- GameScene에 들어오면 서버에서 출석 보상 CSV를 받아, 그 값으로 출석 판정·팝업·수령이 지금처럼 동작한다.
- 출석 보상 SO는 없어진다.

**Outcome**
- 서버를 켜고 Play하면, 응답이 온 뒤 출석 팝업이 열리고 슬롯이 CSV 값으로 보인다. 7일차는 젬 100이다.
- 수령하면 CSV 값대로 지급된다.
- 서버를 끄고 Play하면 출석이 시작되지 않고 팝업도 뜨지 않는다. Console에 경고가 남고, 저장값은 그대로다. 플레이어용 안내는 VS-002에서 만든다.

**Requirements**
- FR-001, FR-002 (지금 서버 형식과 엄격한 검사), FR-003, FR-004, FR-005, FR-006 (판정·저장 막기), FR-008, FR-009, FR-010, NFR-001, NFR-002, NFR-003
- EC-001~EC-007, EC-009, EC-010, EC-012, EC-013
- AC-001, AC-002, AC-003, AC-004 (자동 팝업 없음과 저장값 유지), AC-006 (안내 제외), AC-007 (EC-003~007), AC-008, AC-009, AC-010

**Dependencies**
- 선행 없음
- ADR-001, ADR-002

**Scope**
- **포함:**
  - CsvHelper 설치
  - 파서와 엄격한 검사 (지금 서버 형식: BOM, CRLF, 머리글 `day,type,amount`)
  - 로더 (제한 시간 5초)
  - 매니저 흐름 변경과 주소 Inspector 칸
  - SO 삭제
  - 실패하면 출석을 시작하지 않기
- **제외:**
  - 실패 안내 UI와 Loading 중 버튼 처리 (VS-002)
  - 빈 줄, 다른 열, 열 순서, 공백, BOM 없음, LF 허용 (VS-003)

**Implementation Tasks**
- [x] T-001. CsvHelper 설치 (ADR-001)
  - nuget.org에서 CsvHelper 최신 안정판 `.nupkg`를 받아 `lib/netstandard2.1/CsvHelper.dll`과 라이선스 파일을 `Assets/Plugins/CsvHelper/`에 넣는다. 설치한 버전을 이 문서 Pending Decisions 아래 「설치 기록」에 적는다.
  - DLL Import Settings는 기본값(Any Platform, Auto Reference)을 쓴다.
  - 확인할 것:
    - 컴파일 오류가 없다.
    - 다른 DLL이 더 필요하지 않다. 필요하면 멈추고 보고한다.
    - `dotnet format` 검사가 통과한다.
- [x] T-002. `AttendanceReward`에 코드용 생성자 추가
  - 수정 파일 `Assets/01_Script/Outgame/Attendance/4.Domain/AttendanceReward.cs`
  - 종류와 금액을 받는 생성자를 더한다. 기존 직렬화 필드는 남긴다. 기존 테스트가 `JsonUtility`로 값을 채우므로, 매개변수 없는 생성자도 남긴다.
  - 클래스 주석의 "Inspector에서 넣고"를 실제 출처(서버 CSV)에 맞게 고친다.
- [x] T-003. `AttendanceRewardCsvParser`: 지금 형식 읽기와 엄격한 검사
  - 새 파일 `Assets/01_Script/Outgame/Attendance/5.Repository/AttendanceRewardCsvParser.cs` (순수 C#, Unity API 없음)
  - 입력: CSV 문자열
  - 출력: 성공이면 1~7일차 순서의 보상 7줄, 실패면 어긴 규칙을 담은 이유 문자열. 결과 묶음 형태(반환값과 `out`, 또는 작은 결과 타입)는 구현 때 정한다. 예외를 밖으로 던지지 않는다.
  - CsvHelper 설정은 ADR-001을 따른다. 문화권 `InvariantCulture`, 자동 매핑은 쓰지 않는다.
  - 검사 (Spec 5.2절):
    - 머리글에 `day`, `type`, `amount`가 있다.
    - 데이터 줄은 정확히 7줄이다.
    - `day`는 정수 1~7이고, 중복과 빠짐이 없다. 줄 순서가 아니라 `day` 값으로 자리를 정한다(EC-007).
    - `type`은 `Gold` 또는 `Gem`만 받는다(대소문자 구분).
    - `amount`는 숫자이고, 유한하며 0 이상이다.
  - 문자열 맨 앞 BOM(`\uFEFF`)이 있어도 머리글이 맞게 읽힌다.
  - EditMode 테스트 `Assets/01_Script/Tests/Editor/Attendance/AttendanceRewardCsvParserTests.cs`
    - 지금 서버 CSV 그대로(BOM, CRLF, 끝 줄바꿈 없음) → 성공. 7줄 값이 골드 100·골드 100·젬 5·골드 100·골드 100·젬 5·젬 100이다.
    - 7일차 줄이 맨 앞 → 성공, 7일차 자리에 그 값(EC-007)
    - 6줄, 8줄 → 실패(EC-003)
    - `day` 중복, 빠짐, `0`, `8`, `a` → 실패(EC-004)
    - `type`이 `Diamond`, `gold`, `Count`, `0` → 실패(EC-005)
    - `amount`가 `-1`, `abc`, 빈칸, `NaN`, `Infinity` → 실패(EC-006)
    - 빈 문자열, 머리글만 → 실패
    - 실패 이유 문자열에 어긴 규칙과 줄 번호가 들어 있다(NFR-004)
- [x] T-004. `ServerAttendanceRewardLoader`: 받기
  - 새 파일 `Assets/01_Script/Outgame/Attendance/5.Repository/ServerAttendanceRewardLoader.cs`
  - 주소를 받아 `UnityWebRequest.Get`을 보내는 코루틴을 제공한다.
    - 제한 시간은 5초(`const`)다(NFR-002).
    - 요청 객체는 `using`으로 정리한다.
  - 결과를 콜백으로 한 번 넘긴다.
    - `ConnectionError`(제한 시간 초과 포함) → 실패, 종류 「서버에 닿지 못함」과 오류 글
    - `ProtocolError` → 실패, 종류 「상태 코드」와 코드 값
    - 성공 → 본문을 T-003 파서에 넘긴다. 파서가 실패하면 종류 「형식 오류」와 이유
    - 파서가 성공하면 보상 7줄을 넘긴다.
  - 주소가 비어 있으면 요청을 보내지 않고 실패로 넘긴다.
- [x] T-005. `AttendanceManager`: Loading → Ready/Unavailable 흐름 (ADR-002)
  - 수정 파일 `Assets/01_Script/Outgame/Attendance/3.Manager/AttendanceManager.cs`
  - 필드:
    - `_rewardTable`(SO)과 `ValidateRewardTable`을 지운다.
    - `[SerializeField] private string _rewardTableUrl`을 더한다. 기본값은 `http://127.0.0.1:8000/tables/attendance`다(FR-010).
  - 가용 상태: 세 값(Loading, Ready, Unavailable)을 가진 열거형을 만들고 읽기 전용 프로퍼티로 내보낸다. 새 파일 `4.Domain/AttendanceAvailability.cs`.
  - `OnAwake`:
    - 이메일 확인, 저장소와 날짜 공급자 생성은 그대로 둔다.
    - `Attendance.Restore`는 여기서 하지 않는다.
  - `Start`:
    - 이메일이 없어 돌아가는 중이면(저장소가 null) 아무것도 하지 않는다(EC-013).
    - 그렇지 않으면 Loading으로 두고 로더 코루틴을 시작한다.
  - 성공 콜백:
    1. `Attendance.Restore(보상, 저장값)`
    2. Ready
    3. 지금 `Start`에 있던 처리를 그대로 옮긴다: 진입 판정 → 포커스 값 채우기 → 주기 확인 시작
  - 실패 콜백:
    - Unavailable로 바꾸고, 실패 종류와 이유를 `Debug.LogWarning`으로 남긴다(NFR-004).
    - 저장소에 쓰지 않는다(FR-008).
  - 복귀 판정, 디버그 메뉴, `TryClaim`은 `_attendance`가 null이면 아무것도 하지 않는 기존 가드를 쓴다.
    - `TryClaim`에는 가드가 없으므로 더한다. null이면 빈 목록과 `false`를 돌려준다.
- [x] T-006. `Get()`이 null일 때 견디기
  - 수정 파일 `Assets/01_Script/Outgame/Attendance/2.UseCase/ClaimAttendanceUseCase.cs`: `CanExecute`는 `Get()`이 null이면 `false`다.
  - `UI_AttendancePopup.Open`은 이미 null을 견딘다. 확인만 한다.
- [x] T-007. SO 삭제와 씬 정리 (FR-009)
  - 에디터에서 `Assets/07_Data/AttendanceRewardTable.asset`을 지운다.
  - `Assets/01_Script/Outgame/Attendance/4.Domain/AttendanceRewardTableSO.cs`를 지운다.
  - GameScene의 `AttendanceManager` Inspector에서 Missing 참조가 없고, 주소 칸에 기본값이 들어 있는지 본다. 씬을 저장한다.
  - `.meta`도 함께 지워졌는지 본다.
- [x] T-008. VS-001 Play 확인
  - 확인 전에 할 것:
    - `capybara-server`를 켠다(`uv run main.py`, 127.0.0.1:8000).
    - 에디터에서 `http://127.0.0.1:8000/tables/attendance`로 요청을 보내, 「Allow downloads over HTTP: Not Allowed」에 막히는지 본다(PD-02).
    - 막히면 Player Settings의 이 값을 「Development Only」로 바꾸고 같은 요청을 다시 시험한다. 막히지 않으면 설정을 바꾸지 않는다.
  - AC-001: 슬롯이 CSV 값으로 보인다(7일차 젬 100).
  - AC-002: 3일차까지 열린 상태에서 수령하면 골드 +200, 젬 +5. 상태는 디버그 메뉴 「출석 초기화」와 「하루 넘기기」로 만든다.
  - AC-003: 응답 뒤에 진입 판정이 한 번 일어나고 팝업이 열린다.
  - AC-004, AC-006(안내 제외):
    - 서버를 끄고 들어오거나, 서버 CSV를 6줄로 바꾸고 들어온다.
    - 자동 팝업이 없고, Console에 경고가 남는다.
    - PlayerPrefs의 출석 세 값이 들어오기 전과 같다. eval로 읽는다.
  - AC-009: Ready 뒤 디버그 「하루 넘기기」와 앱 전환이 지금처럼 판정된다.
  - AC-010: 서버 CSV 7일차를 젬 50으로 바꾸고 다시 들어오면 7일차가 젬 50이다. 확인 뒤 서버 파일을 원래대로 되돌린다.
  - NFR-001: 받는 동안 카피바라 클릭이 된다.
  - 기존 기능 회귀: 피버, 자동 공격, 업그레이드, 기존 `AttendanceTests`

**Acceptance Criteria**
- 서버가 켜져 있으면 응답 뒤 출석 팝업이 열리고, 슬롯이 골드 100·골드 100·젬 5·골드 100·골드 100·젬 5·젬 100이다 (AC-001, AC-003).
- 1~3일차 수령으로 골드 +200, 젬 +5 (AC-002).
- 서버가 꺼져 있거나 CSV가 EC-003~006 중 하나면, 판정·저장·자동 팝업이 없고 저장값이 그대로다. 클릭으로 골드는 오른다 (AC-004, AC-006).
- 파서 테스트가 EC-003~007 기대대로 성공·실패한다 (AC-007 일부).
- SO 클래스와 에셋이 없고, 컴파일 오류와 Missing 참조가 없다 (AC-008).
- Ready 뒤 복귀·주기 판정이 지금과 같다 (AC-009).
- 서버 CSV만 바꿔도 다음 진입에 반영된다 (AC-010).

**Verification**
- EditMode: `AttendanceRewardCsvParserTests` (T-003), 기존 `AttendanceTests`, `AttendanceRewardTests`
- Play 확인 (T-008)
- 컴파일 오류 없음, `dotnet format` 검사 통과

**Definition of Done**
- 모든 구현 작업 완료
- 위 완료 조건 충족
- EditMode 테스트 전부 통과
- 피버·자동 공격·업그레이드가 그대로 동작함을 확인
- 서버 CSV를 원래 값으로 되돌렸음

### VS-002. 보상을 못 받으면 출석 버튼이 안내를 보여 준다

**Goal**
- Unavailable이면 HUD 출석 버튼이 「출석 정보를 불러오지 못했습니다」 안내를 보여 주고, Loading 중에는 아무 일도 하지 않는다.

**Outcome**
- 서버를 끄고 Play한 뒤 HUD 출석 버튼을 누르면 안내 창이 뜨고, 닫기로 닫힌다. 수령할 방법이 없다.
- 응답이 오기 전에 버튼을 누르면 아무 일도 없다.
- 제한 시간 5초가 지나면 Unavailable이 된다.

**Requirements**
- FR-007, NFR-002 (Play 확인), NFR-004 (Play 확인)
- EC-001, EC-002, EC-016
- AC-004, AC-005, AC-006, AC-011, AC-012

**Dependencies**
- VS-001
- ADR-002

**Scope**
- **포함:** 매니저의 버튼 요청 분기, 실패 안내 UI, 제한 시간과 주소 변경 확인
- **제외:** 다시 받기 (Spec에서 제외)

**Implementation Tasks**
- [ ] T-009. 매니저의 팝업 요청 분기
  - 수정 파일 `AttendanceManager.cs`의 `RequestPopup`:
    - Ready → 지금처럼 `OnPopupRequested`
    - Unavailable → 새 이벤트 `OnUnavailableNoticeRequested`
    - Loading → 아무것도 하지 않는다(EC-016).
  - `UI_AttendanceButton`은 고치지 않는다. 지금처럼 `RequestPopup`만 부른다.
- [ ] T-010. 실패 안내 UI
  - 새 파일 `Assets/01_Script/UI/Attendance/UI_AttendanceNotice.cs`
    - Inspector 칸: Canvas, 닫기 버튼
    - `Awake`에서 Canvas를 끄고 `OnUnavailableNoticeRequested`를 구독한다. `OnDestroy`에서 끊는다.
    - 요청을 받으면 Canvas를 켜고, 닫기를 누르면 끈다. 구조는 `UI_AttendancePopup`의 열기·닫기 방식을 따른다.
  - 에디터 작업:
    - GameScene의 출석 UI 묶음 아래에 안내 창을 만든다. 구성은 배경, 안내 글(TextMeshPro, 「출석 정보를 불러오지 못했습니다.」), 닫기 버튼이다.
    - 세로 화면에서 배치를 확인한다. 코드로 UI를 만들지 않는다.
  - 출석 팝업과 따로 둔 작은 창이다. Unavailable에서 HUD 버튼을 눌렀을 때만 뜬다(PD-01).
- [ ] T-011. VS-002 Play 확인
  - AC-004, AC-005: 서버를 끄고 들어와 버튼을 누르면 안내가 뜨고, 출석 팝업과 수령 버튼은 뜨지 않는다.
  - AC-006: 서버를 켜고 경로를 바꿔(예: `/tables/attendance2`) 404를 만든다. 또는 CSV를 6줄로 바꾼다. 결과는 AC-004·AC-005와 같다. 확인 뒤 원래대로 되돌린다.
  - AC-011:
    - Inspector에서 주소를 `http://127.0.0.1:8001/tables/attendance`로 바꾸면 Unavailable이다.
    - 되돌리면 Ready다. 씬에 저장하지 않는다.
  - AC-012 (PD-03):
    - 시험용 느린 서버를 따로 띄운다. 연결을 받은 뒤 8초가 지나서 정상 CSV를 응답하는 작은 로컬 스크립트다. 임시 파일로 두고 게임 저장소와 `capybara-server`에는 넣지 않는다. 포트는 8000과 겹치지 않게 한다(예: 8002).
    - Inspector 주소를 시험 서버로 바꾸고 Play한다. 씬에는 저장하지 않는다.
    - 기다리는 동안 카피바라 클릭이 되고, 약 5초 뒤 Unavailable이 되며 Console에 시간 초과 경고가 남는다.
  - EC-016: 같은 느린 서버로 Loading을 만든 상태(처음 5초 안)에서 HUD 버튼을 누르면 아무 일도 없다.
  - 확인 뒤 시험 서버를 끄고 Inspector 주소를 기본값으로 되돌린다.
  - NFR-004: 각 실패의 Console 경고에 종류(서버에 닿지 못함, 상태 코드, 형식 오류)가 구분되어 보인다.

**Acceptance Criteria**
- Unavailable에서 HUD 출석 버튼을 누르면 안내가 보이고, 수령할 수 없다 (AC-005).
- 서버 꺼짐, 404, 잘못된 CSV 모두 같은 결과다 (AC-004, AC-006).
- 코드 수정 없이 주소를 바꿔 Unavailable과 Ready를 오갈 수 있다 (AC-011).
- 5초 안에 답하지 않으면 약 5초 뒤 Unavailable이 되고 게임은 멈추지 않는다 (AC-012).
- Loading 중 버튼은 아무 일도 하지 않는다 (EC-016).

**Verification**
- Play 확인 (T-011)
- 기존 EditMode 테스트 전부 통과, 컴파일 오류 없음, `dotnet format` 통과

**Definition of Done**
- 모든 구현 작업 완료
- 위 완료 조건 충족
- Ready 상태에서 HUD 버튼이 지금처럼 출석 팝업을 연다
- 바꾼 서버 경로·CSV·Inspector 주소를 원래대로 되돌렸음

### VS-003. 표기가 조금 달라도 CSV를 읽는다

**Goal**
- Spec 5.2절의 허용 규칙을 받아들인다. 대상은 BOM 없음, LF, 마지막 줄바꿈, 빈 줄, 다른 열, 열 순서, 앞뒤 공백이다. 필수 열이 없으면 실패한다.

**Outcome**
- 서버 CSV에 빈 줄·`note` 열·공백을 넣거나 열 순서를 바꿔도 출석이 Ready가 된다.
- `amount` 열을 빼면 Unavailable이 된다.

**Requirements**
- FR-002 (허용 규칙)
- EC-008, EC-014, EC-015
- AC-007 (EC-008, EC-014, EC-015)

**Dependencies**
- VS-001
- ADR-001

**Scope**
- **포함:** 파서 설정과 검사 보완, 테스트
- **제외:** 매니저와 UI 변경

**Implementation Tasks**
- [ ] T-012. 파서 허용 규칙
  - 수정 파일 `AttendanceRewardCsvParser.cs`
  - CsvHelper 설정으로 빈 줄 무시, 머리글과 값의 앞뒤 공백 제거를 켠다.
  - 머리글은 이름으로 찾는다. 열 순서는 상관없고, 다른 열은 무시한다.
  - 필수 열(`day`, `type`, `amount`) 중 하나라도 없으면 실패한다. 이유에 빠진 열 이름을 적는다.
  - 이미 VS-001에서 된 항목(BOM, CRLF)은 테스트로만 확인한다.
- [ ] T-013. 파서 테스트 추가
  - `AttendanceRewardCsvParserTests.cs`에 더한다.
    - BOM 없음 + LF + 마지막 줄바꿈 있음 → 성공(EC-008)
    - 데이터 사이와 끝에 빈 줄 → 성공(EC-014)
    - `day,note,type,amount` 네 열 → 성공(EC-014)
    - `amount,type,day` 순서 → 성공
    - ` Gem `, ` 5 `, 머리글 ` type ` → 성공(EC-014)
    - `amount` 열 없음, `day` 열 없음 → 실패(EC-015)
- [ ] T-014. VS-003 Play 확인
  - 서버 CSV에 빈 줄·`note` 열·공백을 넣고 들어오면 Ready이고 슬롯 값이 같다.
  - `amount` 열을 빼면 Unavailable이다.
  - 확인 뒤 서버 CSV를 원래대로 되돌린다.

**Acceptance Criteria**
- EC-008, EC-014 입력은 성공하고 값이 원래 CSV와 같다.
- EC-015 입력은 실패하고 이유에 빠진 열 이름이 있다 (AC-007).

**Verification**
- EditMode: `AttendanceRewardCsvParserTests` 전부 통과 (VS-001 테스트 포함)
- Play 확인 (T-014)

**Definition of Done**
- 모든 구현 작업 완료
- 위 완료 조건 충족
- VS-001 파서 테스트가 계속 통과한다
- 서버 CSV를 원래대로 되돌렸음

## Requirements Traceability

| Requirement ID | Slice ID | Acceptance Criteria ID |
| --- | --- | --- |
| FR-001 | VS-001 | AC-001 |
| FR-002 | VS-001, VS-003 | AC-001, AC-007 |
| FR-003 | VS-001 | AC-003 |
| FR-004 | VS-001 | AC-003, AC-009 |
| FR-005 | VS-001 | AC-001, AC-002 |
| FR-006 | VS-001, VS-002 | AC-004, AC-006 |
| FR-007 | VS-002 | AC-005 |
| FR-008 | VS-001 | AC-004 |
| FR-009 | VS-001 | AC-008 |
| FR-010 | VS-001, VS-002 | AC-011 |
| NFR-001 | VS-001, VS-002 | AC-012 |
| NFR-002 | VS-001, VS-002 | AC-012 |
| NFR-003 | VS-001, VS-003 | AC-007 |
| NFR-004 | VS-001, VS-002 | (Play 확인 T-008, T-011) |
| EC-012 | VS-001 | AC-010 |

보류한 요구사항은 없다.

## Pending Decisions

| ID | 내용 | 영향 슬라이스 | 보류 사유 |
| --- | --- | --- | --- |
| ADR-001 | (승인됨 2026-12-10) CsvHelper DLL 직접 설치, 머리글 이름으로 꺼내기 | VS-001, VS-003 | - |
| ADR-002 | (승인됨 2026-12-10) 로더·파서·매니저 가용 상태 흐름 | VS-001, VS-002 | - |
| PD-01 | (결정됨) 실패 안내는 출석 팝업과 따로 둔 작은 창에 「출석 정보를 불러오지 못했습니다.」와 닫기 버튼으로 보인다. Unavailable에서 HUD 버튼을 눌렀을 때만 뜬다. | VS-002 | - |
| PD-02 | (결정됨) 에디터에서 로컬 HTTP 요청이 실제로 막힐 때만 「Allow downloads over HTTP」를 「Development Only」로 바꾸고 다시 시험한다. 앞서 본 「Connection Lost」 모달로는 차단 여부를 판단할 수 없다. | VS-001 | - |
| PD-03 | (결정됨) 5초 제한은 연결을 받은 뒤 8초가 지나 정상 CSV를 응답하는 임시 로컬 시험 서버로 확인한다. 기존 서버 코드는 고치지 않고 Inspector 주소만 시험 중에 바꾼다. 응답하지 않는 IP는 환경에 따라 즉시 연결 오류가 나 재현이 어렵다. | VS-002 | - |

### 설치 기록

- CsvHelper 버전: 34.1.0 (`lib/netstandard2.1`, MS-PL OR Apache-2.0)
- System.Runtime.CompilerServices.Unsafe: 6.0.0 (`lib/netstandard2.0`, 어셈블리 버전 6.0.0.0, MIT). CsvHelper가 머리글을 읽을 때 이 어셈블리를 찾는데 Unity에는 없어서 함께 넣었다.
- PD-02 확인 결과: 에디터에서 `http://127.0.0.1:8000` 요청이 막히지 않아 「Allow downloads over HTTP」는 바꾸지 않았다.

## Final Verification

- Spec의 Must 요구사항 FR-001~FR-010을 모두 충족한다.
- 서버 켜짐 → 출석 팝업과 수령이 CSV 값으로 동작한다. 서버 꺼짐 → HUD 버튼에 안내가 뜬다. 두 흐름을 한 번씩 처음부터 끝까지 확인한다.
- 켜 둔 채 자정 넘기기(주기 판정)와 앱 복귀 판정이 Ready 뒤에 지금처럼 동작한다.
- 기존 시스템 회귀가 없다: 피버, 자동 공격, 업그레이드, 로그인. EditMode 테스트 전부 통과.
- NFR-001~004를 확인한다.
- 임시 코드, 디버그 로그, 바꾼 서버 파일·주소가 남아 있지 않다.
