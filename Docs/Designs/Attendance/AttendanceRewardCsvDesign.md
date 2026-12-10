# 출석 보상 서버 CSV 설계

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드)
- **근거 문서:**
  - Spec: `Docs/Specs/AttendanceRewardCsvSpec.md` (Approved)
  - ADR: `Docs/ADR/AttendanceRewardCsv/001-CsvHelperForRewardCsv.md`, `002-RewardLoadingFlow.md` (Accepted)
  - Tasks: `Docs/Tasks/AttendanceRewardCsvTasks.md`
- **승인:** 설계 요약 2026-12-10

## 1. 기능 개요 및 요구사항

GameScene에 들어올 때마다 게임 서버(`GET /tables/attendance`)에서 출석 보상 CSV를 받아 보상 7줄을 만든다. 그 값으로 출석 판정·팝업·수령을 지금처럼 진행한다. 출석 보상 SO는 없앤다.

- **시작 조건:** GameScene의 출석 매니저가 시작될 때 한 번 받는다. 로그인한 이메일이 없어 LoginScene으로 돌아가는 중이면 받지 않는다.
- **정상 동작:**
  - 받는 동안(Loading)은 출석 판정과 팝업이 없다.
  - 받기와 파싱이 성공하면(Ready) 저장된 출석 값을 복원한다. 그다음 지금과 같은 진입 판정을 하고 주기 확인을 시작한다.
  - 이후 복귀·주기 판정과 수령은 지금 규칙 그대로다.
- **실패 동작 (Unavailable):**
  - 서버에 닿지 못함, 2xx가 아닌 상태 코드, 5초 초과, CSV 형식 오류 중 하나면 그 GameScene 동안 출석을 쓸 수 없다.
  - 판정·저장·자동 팝업·수령이 없다. Console에 실패 종류와 이유를 경고로 남긴다.
  - HUD 출석 버튼을 누르면 별도 안내 창에 「출석 정보를 불러오지 못했습니다.」를 보인다.
- **종료 조건:** GameScene을 떠나면 매니저와 함께 받기·판정이 모두 멈춘다. 같은 씬 안에서는 다시 받지 않는다.
- **CSV 형식:** Spec 5.2절을 따른다.
  - 머리글 `day`, `type`, `amount`는 대소문자까지 일치해야 한다. 열 순서는 상관없고, 다른 열은 무시한다.
  - 데이터 줄은 정확히 7줄이다. `day`는 1~7이 한 번씩 나온다.
  - `type`은 `Gold`, `Gem`만 받는다. `amount`는 유한한 0 이상의 수다.
  - BOM, CRLF·LF, 빈 줄, 앞뒤 공백은 허용한다.
- **제외 범위:**
  - 서버 코드 수정
  - 출석 상태의 서버 저장
  - 서버 시간 판정
  - 캐시나 기본 CSV로 대신하기
  - 같은 씬 안에서 다시 받기
  - 판정 규칙(`Attendance`)과 출석 팝업·슬롯 UI의 변경

## 2. 기존 코드 분석 및 변경 범위

### 2.1 확인한 사실

- **[`AttendanceManager`](../../../Assets/01_Script/Outgame/Attendance/3.Manager/AttendanceManager.cs)**
  - `SingletonBehaviour<AttendanceManager>`, `[DefaultExecutionOrder(-100)]`이다. GameScene의 `--- Manager ---` 아래에 있다.
  - `OnAwake`에서 하는 일:
    1. 이메일 확인. 없으면 경고를 남기고 LoginScene을 연 뒤 끝낸다.
    2. 저장소와 날짜 공급자 생성
    3. SO 검사(`ValidateRewardTable`)
    4. `Attendance.Restore`
  - `Start`는 출석 상태가 없으면 끝낸다. 있으면 진입 판정(`CheckInOnEnter`) → 포커스 값 채우기 → 주기 확인 코루틴(`RunPeriodicCheck`) 시작을 한다.
  - `OnApplicationFocus`는 포커스 값을 먼저 적고, 출석 상태가 null이면 판정만 생략한다.
  - `DebugAdvanceDay`, `DebugReset`은 출석 상태가 null이면 아무것도 하지 않는다. `DebugAdvanceDay`는 날짜 오프셋을 올린 직후 복귀 판정(`CheckInOnResume`)을 직접 부른다.
  - 주기 확인은 30초(실제 시간)마다 포커스가 있을 때만 판정한다. 새 날이면 저장하고 알리기만 하고, 팝업은 요청하지 않는다.
  - `TryClaim`과 `Get`에는 출석 상태 검사가 없다.
  - GameScene에서 `_rewardTable` 칸이 `Assets/07_Data/AttendanceRewardTable.asset`을 참조한다.
- **[`ClaimAttendanceUseCase`](../../../Assets/01_Script/Outgame/Attendance/2.UseCase/ClaimAttendanceUseCase.cs)**
  - `CanExecute`는 매니저의 출석 상태에서 받을 칸이 있는지 바로 읽는다(null 검사 없음).
  - `Execute`는 먼저 `CanExecute`를 거친 뒤 매니저의 `TryClaim`을 부른다.
  - `TryClaim`을 부르는 곳은 이 유스케이스뿐이다.
- **[`UI_AttendancePopup`](../../../Assets/01_Script/UI/Attendance/UI_AttendancePopup.cs)**
  - `Awake`에서 Canvas를 끄고, 매니저의 상태 변경·팝업 요청 이벤트를 구독한다. `OnDestroy`에서는 매니저가 남아 있을 때만 구독을 끊는다.
  - `Open`은 출석 상태가 null이면 열지 않는다.
  - 수령 버튼을 켤지는 유스케이스의 `CanExecute`로 정한다.
  - 프리팹은 `Assets/02_Prefab/UI/UI_AttendancePopup.prefab`이고, GameScene `--- UI ---` 아래에 인스턴스가 있다.
  - 프리팹 루트에는 Canvas가 있고 Canvas Scaler는 없다. 프리팹의 Canvas 값은 World Space, Sorting Order 0이다.
  - GameScene 인스턴스는 Canvas를 다음 값으로 덮어쓴다: Render Mode Screen Space - Camera, Render Camera `Main Camera`, Sorting Layer `UI`, Order in Layer 1.
- **[`UI_AttendanceButton`](../../../Assets/01_Script/UI/Attendance/UI_AttendanceButton.cs):** `HUD.prefab` 안에 있다. 누르면 매니저의 `RequestPopup`만 부른다.
- **[`UI_AttendanceSlot`](../../../Assets/01_Script/UI/Attendance/UI_AttendanceSlot.cs):** 출석 상태의 보상 목록에서 자기 일차의 보상을 읽어 그린다.
- **[`AttendanceReward`](../../../Assets/01_Script/Outgame/Attendance/4.Domain/AttendanceReward.cs)**
  - `[Serializable]` 클래스다. 직렬화 필드 두 개(종류, 금액)가 있고 생성자는 없다.
  - 테스트는 `JsonUtility.FromJson`으로 값을 채운다.
- **[`Attendance`](../../../Assets/01_Script/Outgame/Attendance/4.Domain/Attendance.cs)**
  - 생성자에서 보상이 7줄인지, 비어 있는 줄이 없는지, 줄마다 재화로 만들 수 있는지 검사한다.
  - 재화 검사는 정의된 종류인지, 유한한지, 0 이상인지를 `Currency`가 맡는다.
- **프로젝트:**
  - asmdef가 없다. 게임 코드는 `Assembly-CSharp`, 테스트는 `Assembly-CSharp-Editor`에 들어간다.
  - Api Compatibility는 .NET Standard 2.1이다. 「Allow downloads over HTTP」는 Not Allowed다.
- **CsvHelper 34.1.0:** 2026-12-10 임시 콘솔 프로그램(.NET 10)에서 확인한 내용이다.
  - 예전 API(`CsvConfiguration`, `GetField`)는 없다.
  - 읽기: `CsvReader.FromText(string, CsvReaderOptions)`로 연다. 머리글은 `Headers`, 줄은 `Read`·`RowNumber`, 값은 `GetString(int)`로 읽는다.
  - 같은 실행에서 확인한 동작:
    - 맨 앞 BOM을 저절로 뗀다.
    - `SkipEmptyLines`, `TrimWhitespace`가 동작한다.
    - 칸이 모자란 줄은 `MissingField = ReturnEmpty`로 빈 문자열이 된다.
    - 따옴표가 깨진 줄은 `MalformedData = Throw`로 `CsvFormatException`이 난다.
    - 빈 문자열은 머리글이 빈 목록이다.
    - `TryGetFieldIndex`는 머리글 대소문자를 구분하지 않는다. 그래서 이 설계는 머리글을 직접 찾는다.
  - `netstandard2.1` 빌드는 `System.Runtime.CompilerServices.Unsafe` 6.1.2에 의존한다. Unity에서 되는지는 아직 확인하지 않았다(4.1절).

### 2.2 생성·수정·삭제 파일

| 구분 | 파일 | 내용 |
| --- | --- | --- |
| 새로 만듦 | `Assets/Plugins/CsvHelper/CsvHelper.dll`, `LICENSE.txt` | CsvHelper 34.1.0 `lib/netstandard2.1` |
| 새로 만듦 | [`4.Domain/AttendanceAvailability.cs`](../../../Assets/01_Script/Outgame/Attendance/4.Domain/AttendanceAvailability.cs) | 가용 상태 세 값 |
| 새로 만듦 | [`5.Repository/AttendanceRewardCsvParser.cs`](../../../Assets/01_Script/Outgame/Attendance/5.Repository/AttendanceRewardCsvParser.cs) | CSV 문자열 → 보상 7줄 |
| 새로 만듦 | [`5.Repository/ServerAttendanceRewardLoader.cs`](../../../Assets/01_Script/Outgame/Attendance/5.Repository/ServerAttendanceRewardLoader.cs) | 서버에서 받아 파서에 넘김 |
| 새로 만듦 | [`UI/Attendance/UI_AttendanceNotice.cs`](../../../Assets/01_Script/UI/Attendance/UI_AttendanceNotice.cs) | 실패 안내 창 |
| 새로 만듦 | `Assets/02_Prefab/UI/UI_AttendanceNotice.prefab` | 안내 창 프리팹 |
| 새로 만듦 | [`Tests/Editor/Attendance/AttendanceRewardCsvParserTests.cs`](../../../Assets/01_Script/Tests/Editor/Attendance/AttendanceRewardCsvParserTests.cs) | 파서 EditMode 테스트 |
| 고침 | [`4.Domain/AttendanceReward.cs`](../../../Assets/01_Script/Outgame/Attendance/4.Domain/AttendanceReward.cs) | 생성자 두 개 |
| 고침 | [`3.Manager/AttendanceManager.cs`](../../../Assets/01_Script/Outgame/Attendance/3.Manager/AttendanceManager.cs) | 받기 흐름, 가용 상태, 안내 요청 |
| 고침 | [`2.UseCase/ClaimAttendanceUseCase.cs`](../../../Assets/01_Script/Outgame/Attendance/2.UseCase/ClaimAttendanceUseCase.cs) | 출석 상태 없음 → 받을 수 없음 |
| 고침 | [`Tests/Editor/Attendance/AttendanceRewardTests.cs`](../../../Assets/01_Script/Tests/Editor/Attendance/AttendanceRewardTests.cs) | 값을 받는 생성자 테스트 하나 추가 |
| 고침 | `Assets/00_Scene/GameScene.unity` | 매니저 주소 칸, 안내 창 인스턴스 |
| 삭제 | [`4.Domain/AttendanceRewardTableSO.cs`](../../../Assets/01_Script/Outgame/Attendance/4.Domain/AttendanceRewardTableSO.cs), `Assets/07_Data/AttendanceRewardTable.asset` | FR-009 |

바꾸지 않는 것: `Attendance`, `PlayerPrefsAttendanceRepository`, `DeviceDateProvider`, `UI_AttendanceButton`, `UI_AttendancePopup`, `UI_AttendanceSlot`, `AttendanceDebugMenu`, `HUD.prefab`.

### 2.3 Tasks 문서와 다른 점 (설계 승인 때 결정)

- **수령 막기:** T-005는 매니저의 수령 처리에도 "출석 상태가 없으면 막는" 검사를 더하라고 했다. 이 설계에서는 그 검사를 유스케이스의 받을 수 있는지 확인(`ClaimAttendanceUseCase.CanExecute`)에만 둔다. 수령 처리를 부르는 곳은 이 유스케이스뿐이고, 반드시 확인을 먼저 거치기 때문이다.
- **실패 결과의 형태:** T-004는 실패 종류를 나눠 넘기라고 했다. 이 설계에서는 종류를 앞에 붙인 문자열 하나로 넘긴다. 매니저가 종류로 분기하지 않고 로그만 남기기 때문이다.
- **CsvHelper 의존 DLL:** T-001은 다른 DLL이 필요하면 멈추고 보고하라고 했다. 이 설계에서는 다음 순서로 한다(4.1절).
  1. 참조 오류가 나면 `System.Runtime.CompilerServices.Unsafe` 6.1.2 하나는 더해 본다.
  2. 그래도 안 되면 멈추고 보고한다.

  34.1.0의 `netstandard2.1` 빌드가 선언한 의존성이 이것 하나뿐이기 때문이다.
- **요청 시작 예외:** 로더는 요청을 만들고 보내는 순간 나는 예외만 잡아 실패로 넘긴다(4.4절). 예외가 그대로 나가면 실패 처리가 불리지 않아 받는 중에 머물기 때문이다. T-004에는 이 경로가 없다.

## 3. 전체 실행 흐름 및 설계 구조

```mermaid
sequenceDiagram
    participant M as AttendanceManager
    participant L as ServerAttendanceRewardLoader
    participant P as AttendanceRewardCsvParser
    participant A as Attendance
    participant B as UI_AttendanceButton
    participant N as UI_AttendanceNotice
    M->>M: OnAwake (이메일·저장소·날짜 공급자, 가용 상태 Loading)
    M->>L: Start에서 Load 코루틴 시작
    L->>L: GET (제한 시간 5초)
    alt 받기 성공
        L->>P: TryParse
        alt 형식 맞음
            L-->>M: HandleRewardsLoaded(보상 7줄)
            M->>A: Restore → Ready → 진입 판정 → 주기 확인 시작
        else 형식 오류
            L-->>M: HandleRewardsLoadFailed("형식 오류: …")
        end
    else 받기 실패
        L-->>M: HandleRewardsLoadFailed("서버에 닿지 못함 / 상태 코드 …")
    end
    B->>M: RequestPopup
    alt Ready
        M-->>M: OnPopupRequested (지금과 같음)
    else Unavailable
        M-->>N: OnUnavailableNoticeRequested → 안내 창 열기
    else Loading
        M-->>M: 아무것도 하지 않음
    end
```

**데이터와 상태 소유권**
- **보상 7줄:** 파서가 만들고 로더가 매니저에 넘긴다. 매니저는 출석 상태를 만들 때 넘기기만 하고 따로 들고 있지 않다. 그 뒤로는 출석 상태가 보상 목록을 가진다(지금과 같음).
- **가용 상태:** 매니저만 바꾼다.
- **출석 상태:** Ready가 되는 순간에만 생긴다. 출석 상태가 있는지가 판정·수령의 기존 검사 기준이므로, Loading과 Unavailable에서 판정·저장이 일어나지 않는 것이 구조로 보장된다(ADR-002).

**책임의 경계**
- 외부 데이터(CSV) 검사는 파서 한 곳에서 한다. 파서는 예외를 밖으로 던지지 않고 성공 여부와 이유를 돌려준다.
- 네트워크 실패와 형식 실패를 실패 하나로 합치는 것은 로더가 맡는다.
- 매니저는 결과에 따라 상태를 바꾸기만 한다.
- `Attendance` 생성자의 보상 검사는 그대로 둔다. 파서를 통과한 보상은 항상 통과한다.

## 4. 단계별 구현 가이드

### 4.1 CsvHelper 들여오기 (선행 준비)

에디터 밖에서 할 일이다.

1. nuget.org에서 `CsvHelper` 34.1.0 `.nupkg`를 받는다. 이 PC의 NuGet 캐시(`%USERPROFILE%\.nuget\packages\csvhelper\34.1.0`)에 이미 있다.
2. `lib/netstandard2.1/CsvHelper.dll`만 `Assets/Plugins/CsvHelper/`에 복사한다. `analyzers` 폴더는 넣지 않는다.
3. 같은 폴더에 `LICENSE.txt`를 만들어 다음을 적는다.
   - 패키지 이름과 버전
   - 라이선스 식 `MS-PL OR Apache-2.0`
   - 라이선스 주소 `https://licenses.nuget.org/MS-PL%20OR%20Apache-2.0`
   - 프로젝트 주소 `https://joshclose.github.io/CsvHelper/`

에디터에서 할 일:

1. 에디터로 돌아가 가져오기를 기다린다.
2. DLL의 Import Settings는 기본값(Any Platform, Auto Reference 켬)을 그대로 쓴다.
3. Console에 컴파일 오류나 「Unable to resolve reference 'System.Runtime.CompilerServices.Unsafe'」 같은 참조 오류가 없는지 본다.
   - 실제 실행 확인은 4.3절 파서 테스트가 통과하는지로 한다.
   - 참조 오류가 나면 같은 방식으로 `System.Runtime.CompilerServices.Unsafe` 6.1.2의 `lib/netstandard2.0` DLL을 같은 폴더에 더한다(2.3절).
   - 그래도 안 되면 작업을 멈추고 보고한다. 33.1.0으로 내리면 파서의 읽기 API가 달라지므로 4.3절을 다시 협의해야 한다.
4. 설치한 버전을 Tasks 문서의 「설치 기록」에 적는다.

### 4.2 보상 한 줄을 코드로 만들 수 있게 하기

파서가 보상 줄을 만들려면 생성자가 필요하다. 지금은 직렬화 필드만 있다.

```csharp
// AttendanceReward.cs (수정)
[Serializable]
public class AttendanceReward
{
    [SerializeField] private CurrencyType _type;   // 기존
    [SerializeField] private double _amount;       // 기존

    public AttendanceReward();                                  // 새: 빈 생성자를 명시해 직렬화와 기존 테스트의 JsonUtility 채우기를 유지한다
    public AttendanceReward(CurrencyType type, double amount);  // 새

    public Currency Reward => new Currency(_type, _amount);     // 기존
}
```

값을 받는 생성자는 받은 종류와 금액을 두 필드에 그대로 담는다. 검사는 하지 않는다. 검사는 지금처럼 보상을 재화로 바꾸는 순간 `Currency`가 맡는다. 클래스 주석은 "출석 보상 한 줄의 기획 값. 서버 CSV에서 만들고 코드에서는 읽기만 한다"로 바꾼다. 빈 생성자는 아무것도 하지 않는다.

### 4.3 CSV 문자열을 보상 7줄로 바꾸기

순수 C# 정적 클래스다. Unity API를 쓰지 않는다. CsvHelper는 이 클래스에서만 쓴다(ADR-001).

```csharp
// AttendanceRewardCsvParser.cs (새)
using System;
using System.Collections.Generic;
using System.Globalization;
using CsvHelper;

// 출석 보상 CSV 문자열을 읽어 1~7일차 보상 7줄로 바꾸는 파서
public static class AttendanceRewardCsvParser
{
    private const string DayHeader = "day";
    private const string TypeHeader = "type";
    private const string AmountHeader = "amount";
    private const string GoldName = "Gold";
    private const string GemName = "Gem";

    private static readonly CsvReaderOptions ReaderOptions = new CsvReaderOptions
    {
        HasHeader = true,
        SkipEmptyLines = true,
        TrimWhitespace = true,
        FormatProvider = CultureInfo.InvariantCulture,
        MissingField = CsvMissingFieldHandling.ReturnEmpty,
        MalformedData = CsvMalformedDataHandling.Throw,
        FieldCountMismatch = CsvFieldCountHandling.Allow
    };

    public static bool TryParse(string csv, out IReadOnlyList<AttendanceReward> rewards, out string error);

    private static bool TryFindHeader(IReadOnlyList<string> headers, string name, out int index);
    private static bool TryReadRow(CsvReader reader, int dayIndex, int typeIndex, int amountIndex, out int day, out AttendanceReward reward, out string error);
    private static bool TryParseType(string value, out CurrencyType type);
}
```

읽기 설정의 뜻:
- 첫 줄은 머리글이다.
- 빈 줄은 건너뛰고, 값과 머리글의 앞뒤 공백은 뗀다.
- 숫자는 소수점이 `.`인 문화권으로 읽는다.
- 칸이 모자란 줄은 빈 값으로 읽어 우리 검사에서 걸리게 한다.
- 따옴표가 깨진 줄은 예외로 알린다.
- 칸 수가 머리글과 달라도 읽는다(다른 열 허용).

**`TryParse`**: 호출하는 쪽은 성공 여부만 보고, 실패면 이유 문자열을 그대로 쓴다. 이유는 플레이어에게 보이지 않고 Console 경고에만 쓴다.

1. 받은 문자열과 읽기 설정으로 CSV 읽기 객체를 연다. 다 쓰면 정리한다.
2. 머리글 목록에서 일차, 종류, 금액 열의 위치를 찾는다(`TryFindHeader`). 하나라도 없으면 "머리글에 'amount' 열이 없습니다"처럼 빠진 열 이름을 담은 이유로 실패한다. 머리글이 아예 없는 빈 문자열도 여기서 실패한다.
3. 일차별 보상을 담을 7칸 배열과 읽은 줄 수를 준비한다.
4. 데이터 줄을 하나씩 읽는 동안 다음을 반복한다.
   1. 읽은 줄 수를 하나 늘린다. 7을 넘으면 더 읽지 않고 "데이터 줄은 7줄이어야 합니다 (8줄 이상)"로 실패한다.
   2. 이 줄의 일차·종류·금액을 읽고 검사한다(`TryReadRow`). 실패하면 그 이유 앞에 "n번째 데이터 줄: "을 붙여 실패한다. n은 읽기 객체가 알려 주는 데이터 줄 번호다.
   3. 그 일차 칸이 이미 채워져 있으면 "n번째 데이터 줄: day 3이 두 번 나옵니다"로 실패한다.
   4. 그 일차 칸에 보상을 넣는다.
5. 읽은 줄 수가 7이 아니면 "데이터 줄은 7줄이어야 합니다 (지금 n줄)"로 실패한다. 7줄이고 일차가 1~7에서 겹치지 않으므로, 이 지점을 지나면 일곱 칸이 모두 찼다.
6. 7칸 배열을 결과 보상으로 내보내고, 이유는 비운 채 성공한다.
7. 1~5 중 CSV 읽기 객체가 형식 예외(따옴표가 깨짐 등)를 던지면 잡아서 "CSV 형식이 깨졌습니다: (예외 메시지)"로 실패한다. 다른 예외는 잡지 않는다. 프로그래밍 오류는 드러나야 하기 때문이다.

실패할 때는 결과 보상을 null로 둔다.

**`TryFindHeader`**: 머리글 목록에서 찾는 이름과 대소문자까지 똑같은 첫 항목의 위치를 돌려준다. 없으면 실패한다. 머리글 앞뒤 공백은 읽기 설정이 이미 뗐다. 라이브러리의 열 찾기는 대소문자를 구분하지 않으므로 쓰지 않는다(ADR-001).

**`TryReadRow`**:
1. 일차 칸의 글자를 정수로 읽는다(문화권 무관). 정수가 아니거나 1~7 밖이면 "day 값 'x'는 1~7의 정수여야 합니다"로 실패한다.
2. 종류 칸의 글자를 재화 종류로 바꾼다(`TryParseType`). 실패하면 "type 값 'x'는 Gold 또는 Gem이어야 합니다"로 실패한다.
3. 금액 칸의 글자를 소수점 `.`인 실수로 읽는다. 다음 중 하나면 "amount 값 'x'는 0 이상의 숫자여야 합니다"로 실패한다.
   - 숫자가 아니다.
   - 숫자가 아닌 값(NaN)이나 무한대다. 실수 읽기는 `NaN`·`Infinity`라는 글자도 받아들이므로 따로 확인한다.
   - 0보다 작다.
4. 일차, 그리고 종류와 금액으로 만든 보상 한 줄(`AttendanceReward` 생성자)을 내보내며 성공한다.

**`TryParseType`**: 글자가 정확히 `Gold`면 골드, 정확히 `Gem`이면 젬으로 성공한다. 그 밖에는 모두 실패한다. 대소문자가 다르거나, `Count`이거나, 숫자 글자인 경우도 실패다. 열거형 이름 변환을 쓰지 않는 것은 `Count`와 숫자 문자열이 통과하지 않게 하려는 것이다(ADR-001).

**테스트:** 같은 단계에서 [`AttendanceRewardCsvParserTests`](../../../Assets/01_Script/Tests/Editor/Attendance/AttendanceRewardCsvParserTests.cs)를 만든다. 경우는 5.1절과 같다. 테스트를 돌려 CsvHelper가 에디터에서 실제로 동작하는지도 함께 확인한다(4.1절).

### 4.4 서버에서 받아 파서에 넘기기

```csharp
// ServerAttendanceRewardLoader.cs (새)
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;

// 서버에서 출석 보상 CSV를 받아 파서에 넘기고, 결과를 성공 또는 실패로 알리는 로더
public class ServerAttendanceRewardLoader
{
    private const int TimeoutSeconds = 5;

    private readonly string _url;

    public ServerAttendanceRewardLoader(string url);

    public IEnumerator Load(Action<IReadOnlyList<AttendanceReward>> onLoaded, Action<string> onFailed);
}
```

생성자는 받은 주소를 들고 있는다.

**`Load`**: 결과 콜백은 둘 중 하나만, 한 번만 부른다.

1. 주소가 비어 있으면 "주소가 비어 있습니다"로 실패를 알리고 끝낸다. 주소는 Inspector에서 바꿀 수 있는 값이라(FR-010) 비워 둘 수 있다. 빈 주소로 요청을 만들 때 Unity가 어떻게 동작하는지에 기대지 않는다. 그 과정에서 예외가 나면 코루틴이 끝나 출석이 받는 중에 머물기 때문이다.
2. 주소로 GET 요청을 만들고 제한 시간을 5초로 둔다. 요청은 `using`으로 묶어, 정상적으로 끝나면 이 메서드를 빠져나갈 때 정리되게 한다.
3. 요청을 보낸다. 요청을 만들거나 보내는 순간 예외가 나면 그 예외만 잡아 "요청을 시작하지 못함: (예외 메시지)"로 실패를 알리고 끝낸다.
   - 이런 예외로는 HTTP 차단 설정(「Allow downloads over HTTP」)이나 주소 형식 오류를 예상한다. 실제로 예외로 나는지는 구현 때 확인한다(5.2절).
   - 잡는 범위는 요청을 만들고 보내는 부분뿐이다. 기다리기·파싱·콜백은 감싸지 않는다.
   - C# 코루틴은 `yield return`을 `try … catch` 안에 둘 수 없다. 그래서 보내기까지만 감싸고, 기다리는 `yield`는 그 밖에서 한다.
4. 응답이나 시간 초과까지 기다린다. 기다리는 동안 게임은 계속 돈다(NFR-001).
5. 서버가 실패 상태 코드로 답했으면 "상태 코드 404"처럼 코드 값을 담아 실패를 알리고 끝낸다.
   - Unity의 기본 동작대로 리디렉션(3xx)은 따라간다. 최종 응답이 2xx면 성공으로 본다.
   - 우리 서버는 리디렉션을 쓰지 않으므로 따로 막지 않는다(설계 리뷰에서 결정).
6. 그 밖의 이유로 성공하지 못했으면 "서버에 닿지 못함: (요청의 오류 글)"로 실패를 알리고 끝낸다. 서버 꺼짐, 주소 없음, 5초 초과가 여기에 든다.
7. 응답 본문을 글자로 읽어 보상 7줄로 바꾼다(`AttendanceRewardCsvParser.TryParse`). 실패하면 "형식 오류: (파서의 이유)"로 실패를 알리고 끝낸다.
8. 보상 7줄로 성공을 알린다.

씬을 떠나 매니저가 사라지면 코루틴이 기다리던 자리에서 멈추고, 콜백은 불리지 않는다. 그래서 늦게 온 응답으로 판정·저장·팝업이 일어나지 않는다(EC-009).

다만 멈춘 코루틴에서 `using`의 정리가 실행되는지는 확인하지 않았다. 5.2절 시나리오에서 실제 씬 이동으로 다음을 확인한다.
- Console에 오류나 요청 정리 경고가 없다.
- 응답 예정 시각이 지나도 판정·저장·팝업이 없다.

정리 경고가 나면 구현을 멈추고 보고한다. 별도 정리가 필요하면 매니저의 파괴 처리에 더해야 하는데, 이때 싱글톤의 파괴 처리(인스턴스 비우기)를 유지해야 하므로 다시 협의한다.

### 4.5 매니저: 받기를 시작하고 결과에 따라 출석을 시작하거나 막기

```csharp
// AttendanceManager.cs (수정)
// 삭제: [SerializeField] private AttendanceRewardTableSO _rewardTable;
// 삭제: private void ValidateRewardTable();

[SerializeField] private string _rewardTableUrl = "http://127.0.0.1:8000/tables/attendance";   // 새

public AttendanceAvailability Availability { get; private set; }   // 새. 기본값 Loading

public event Action OnUnavailableNoticeRequested;                   // 새

protected override void OnAwake();                                  // 수정
private void Start();                                               // 수정
public void RequestPopup();                                         // 수정
private void HandleRewardsLoaded(IReadOnlyList<AttendanceReward> rewards);   // 새
private void HandleRewardsLoadFailed(string reason);                // 새

// 바꾸지 않고 부르기만 하는 기존 멤버
private void CheckInOnEnter();
private IEnumerator RunPeriodicCheck();
```

```csharp
// AttendanceAvailability.cs (새)
// 출석을 쓸 수 있는지(받는 중, 쓸 수 있음, 쓸 수 없음)
public enum AttendanceAvailability
{
    Loading,
    Ready,
    Unavailable
}
```

**`OnAwake`**: 지금 순서에서 마지막 두 단계(보상 테이블 검사, 저장값으로 출석 상태 복원)를 지운다. 남는 처리는 다음과 같다.
1. 로그인한 이메일이 없으면 경고를 남기고 LoginScene을 연 뒤 끝낸다(지금과 같음).
2. 이메일로 계정 전용 저장소와, 기기 시각을 쓰는 날짜 공급자를 만든다(지금과 같음).

출석 상태는 아직 없고, 가용 상태는 기본값인 받는 중이다.

**`Start`**:
1. 저장소가 없으면(LoginScene으로 돌아가는 중) 받지 않고 끝낸다(EC-013). 지금은 출석 상태가 없는지로 판단하는데, 이제 출석 상태는 받기 전까지 늘 없으므로 기준을 저장소로 바꾼다.
2. 가용 상태를 받는 중으로 둔다.
3. Inspector의 주소로 로더를 만든다(`ServerAttendanceRewardLoader` 생성자).
4. 받기 코루틴을 이 매니저에서 시작한다(`ServerAttendanceRewardLoader.Load`). 성공하면 받은 보상 처리(`HandleRewardsLoaded`)를, 실패하면 실패 처리(`HandleRewardsLoadFailed`)를 부르게 넘긴다.

지금 `Start`에 있던 나머지 처리(진입 판정, 포커스 값 채우기, 주기 확인 시작)는 받은 보상 처리로 옮긴다.

**`HandleRewardsLoaded`**:
1. 저장소에서 저장값을 읽어, 받은 보상 7줄과 함께 출석 상태를 복원한다. 지금 `OnAwake`의 복원 한 줄에서 보상 출처만 SO에서 받은 보상으로 바꾼 것이다. 깨진 저장값을 맞추는 일은 지금처럼 복원이 맡는다.
2. 가용 상태를 쓸 수 있음으로 바꾼다.
3. 진입 판정을 한 번 맡긴다(`CheckInOnEnter`). 새 날이면 저장하고 알리는 일, 그리고 같은 날이어도 받을 칸이 있으면 팝업을 요청하는 일은 그 메서드 안에서 지금처럼 일어난다(FR-004).
4. 이 매니저에는 처음 포커스 콜백이 오지 않을 수 있으므로, 지금 앱의 포커스 값으로 포커스 상태를 채운다.
5. 주기 확인 코루틴을 시작한다(`RunPeriodicCheck`).

받는 동안 앱 포커스 콜백이 와도 포커스 상태만 적고 판정은 하지 않는다(기존 검사, EC-010). 4단계에서 포커스 상태를 지금 값으로 다시 채우므로 그 사이의 값과 어긋나지 않는다.

**`HandleRewardsLoadFailed`**:
1. 가용 상태를 쓸 수 없음으로 바꾼다.
2. 매니저 이름과 받은 이유를 담아 "출석 보상을 받지 못해 이번 씬에서는 출석을 쓸 수 없습니다: (이유)"를 경고 로그로 남긴다(NFR-004).

저장소에는 아무것도 쓰지 않는다(FR-008). 출석 상태가 없으므로 이후 동작은 다음처럼 막힌다.
- 앱 복귀 판정과 디버그 메뉴: 기존의 출석 상태 검사로 막힌다.
- 수령: 고친 수령 확인으로 막힌다(4.6절).
- 주기 확인: 시작되지 않는다.

**`RequestPopup`**: HUD 버튼이 부른다. 가용 상태에 따라 하나만 한다.
- 쓸 수 있음: 지금처럼 팝업 요청 이벤트를 낸다.
- 쓸 수 없음: 실패 안내 요청 이벤트를 낸다(FR-007).
- 받는 중: 아무것도 하지 않는다(EC-016).

**에디터 작업**
1. GameScene을 연다.
2. `--- Manager ---/AttendanceManager`의 Inspector에서 Reward Table Url 칸에 기본 주소가 들어 있는지 본다. 스크립트 컴파일 뒤 지워진 SO 칸은 사라진다.
3. 씬을 저장한다. 씬 파일에서 `_rewardTable` 줄이 없어진다.

### 4.6 수령 유스케이스가 받기 전 상태를 견디기

```csharp
// ClaimAttendanceUseCase.cs (수정)
public bool CanExecute();   // 수정
public bool Execute();      // 바꾸지 않음
```

**`CanExecute`**:
1. 매니저에서 출석 상태를 읽는다.
2. 출석 상태가 없으면(받는 중·쓸 수 없음) 받을 수 없다고 답한다.
3. 있으면 받을 칸이 있는지로 답한다(지금과 같음).

수령은 항상 이 확인을 거친다. 그래서 매니저의 수령 처리는 바꾸지 않는다(2.3절). 출석 팝업은 출석 상태가 없으면 열리지 않으므로 받기 전에는 수령 버튼을 누를 수 없다. 이 확인은 팝업이 수령 버튼을 켤지 정할 때도 같은 기준으로 쓰인다.

### 4.7 실패 안내 창

```csharp
// UI_AttendanceNotice.cs (새)
using UnityEngine;
using UnityEngine.UI;

// 출석 보상을 받지 못했을 때 HUD 출석 버튼을 누르면 뜨는 안내 창
public class UI_AttendanceNotice : MonoBehaviour
{
    [SerializeField] private Canvas _canvas;
    [SerializeField] private Button _closeButton;

    private void Awake();
    private void OnDestroy();
    private void Open();
    private void OnCloseButtonClicked();
}
```

안내 글은 프리팹의 TextMeshPro에 고정으로 적는다. 바뀌는 글이 아니므로 스크립트 칸을 두지 않는다.

**`Awake`**:
1. Canvas를 꺼서 닫힌 상태로 시작한다. 루트는 켜 둔 채 Canvas만 꺼서 구독을 유지하는 출석 팝업 방식을 따른다.
2. 닫기 버튼에 닫기 처리(`OnCloseButtonClicked`)를 건다.
3. 매니저의 실패 안내 요청 이벤트에 열기(`Open`)를 구독한다.

매니저는 실행 순서가 -100이고 같은 씬에 있으므로 이 시점에 이미 있다. 그래서 씬 구성을 믿고 매니저가 없는 경우를 검사하지 않는다. 매니저의 안내 요청은 받기 결과가 온 뒤 버튼을 눌러야 생기므로, 구독보다 먼저 오지 않는다.

**`OnDestroy`**: 씬을 떠날 때 매니저가 먼저 사라졌을 수 있다. 매니저가 남아 있을 때만 구독을 끊는다. 출석 팝업과 같은 처리다.

**`Open`**: Canvas를 켠다. 이미 열려 있으면 그대로다.

**`OnCloseButtonClicked`**: Canvas를 끈다.

**에디터 작업**
1. `Assets/02_Prefab/UI/UI_AttendanceNotice.prefab`을 새로 만든다. 루트 이름은 `UI_AttendanceNotice`다. 루트 구성은 다음과 같다.
   - Canvas와 Graphic Raycaster를 둔다. 출석 팝업 프리팹 루트와 같다.
   - Canvas Scaler를 새로 더한다(출석 팝업 프리팹에는 없다). Scale With Screen Size, Reference Resolution 1080 × 2400이다.
   - Canvas 값은 프리팹 값이 아니라 GameScene의 출석 팝업 인스턴스 값(2.1절)을 기준으로 한다. 씬에 둔 인스턴스에서 Render Mode Screen Space - Camera, Render Camera `Main Camera`, Sorting Layer `UI`로 맞춘다.
   - Order in Layer는 2로 한다. 출석 팝업(1)보다 위라 두 창이 겹쳐도 안내 창이 앞에 온다. Main Camera는 씬 오브젝트라 프리팹에 넣을 수 없으므로, 카메라 연결은 인스턴스에서 한다.
2. 루트 아래에 다음을 만든다. 모양은 출석 팝업의 창과 맞춘다.
   - 화면 전체를 덮어 뒤쪽 누름을 막는 반투명 배경(Image, Raycast Target 켬)
   - 가운데 창
   - 안내 글(TextMeshPro, 「출석 정보를 불러오지 못했습니다.」)
   - 닫기 버튼
3. 루트에 `UI_AttendanceNotice`를 붙이고 Canvas 칸에 루트 Canvas, Close Button 칸에 닫기 버튼을 넣는다.
4. GameScene의 `--- UI ---` 아래, `UI_AttendancePopup` 옆에 인스턴스를 둔다. 1단계의 Canvas 값(렌더 모드, 카메라, 정렬 레이어·순서)을 인스턴스에 맞추고 씬을 저장한다.
5. Game 창을 세로 1080 × 2400으로 두고, Canvas를 잠깐 켜서 글과 버튼이 잘리지 않는지 본다. 확인 뒤 Canvas는 프리팹 기본값(켬)으로 둔다. 시작 때 끄는 일은 스크립트가 한다.

### 4.8 SO 삭제와 마무리

1. Project 창에서 `Assets/07_Data/AttendanceRewardTable.asset`과 [`AttendanceRewardTableSO.cs`](../../../Assets/01_Script/Outgame/Attendance/4.Domain/AttendanceRewardTableSO.cs)를 지운다. `.meta`도 함께 지워졌는지 본다.
2. Console에 컴파일 오류가 없는지 본다. `AttendanceManager`가 SO를 참조하지 않으므로 오류가 없어야 한다.
3. GameScene을 열어 Missing Script나 Missing 참조가 없는지 본다.
4. `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 돌린다.
5. EditMode 테스트를 모두 돌린다. 대상은 `AttendanceTests`, `AttendanceRewardTests`, 새 파서 테스트, 그 밖의 기존 테스트다.

## 5. 검증 기준 및 테스트 시나리오

### 5.1 파서 EditMode 테스트 (`AttendanceRewardCsvParserTests`)

입력은 테스트 안의 문자열이다. "지금 CSV"는 서버 파일과 같다: BOM + `day,type,amount` + 7줄, CRLF, 끝 줄바꿈 없음.

| 실행 조건 (입력) | 예상 결과 | 관련 |
| --- | --- | --- |
| 지금 CSV | 성공. 1~7일차가 골드 100·골드 100·젬 5·골드 100·골드 100·젬 5·젬 100 | AC-001 |
| 7일차 줄을 맨 앞에 둠 | 성공. 7일차 자리에 그 줄의 값 | EC-007 |
| BOM 없음, LF, 끝 줄바꿈 있음 | 성공, 값 같음 | EC-008 |
| 데이터 사이와 끝에 빈 줄 | 성공, 값 같음 | EC-014 |
| `day,note,type,amount` 네 열 | 성공, 값 같음 | EC-014 |
| `amount,type,day` 순서 | 성공, 값 같음 | Spec 5.2절 |
| ` Gem `, ` 5 `, 머리글 ` type ` | 성공, 값 같음 | EC-014 |
| 6줄 / 8줄 | 실패. 이유에 "7줄" | EC-003 |
| `day` 중복 (3이 두 번) / `day` 0, 8, `a` | 실패. 이유에 줄 번호와 day | EC-004 |
| `type`이 `Diamond`, `gold`, `Count`, `0` | 실패. 이유에 type | EC-005 |
| `amount`가 `-1`, `abc`, 빈칸, `NaN`, `Infinity` | 실패. 이유에 amount | EC-006 |
| 머리글에 `amount` 없음 / `day` 없음 | 실패. 이유에 빠진 열 이름 | EC-015 |
| 머리글이 `Day,type,amount` | 실패. 이유에 `day` (대소문자 구분) | ADR-001 |
| 빈 문자열 / 머리글만 | 실패 | Spec 5.2절 |
| 따옴표가 깨진 줄 (`1,"Go"ld,5`) | 실패. 예외가 밖으로 나오지 않음 | 4.3절 |

기존 `AttendanceRewardTests`에 값을 받는 생성자로 만든 줄이 같은 재화를 돌려주는지 확인하는 테스트를 하나 더한다(4.2절).

### 5.2 Play 확인

**공통 실행 조건**
- `capybara-server`를 켠다(`uv run main.py`, 127.0.0.1:8000). 서버 콘솔에 요청 기록이 찍히므로 GET 횟수는 그 기록으로 센다.
- 로그인한 계정으로 LoginScene에서 GameScene에 들어온다.
- 첫 시험 전에, 에디터에서 HTTP 요청이 「Allow downloads over HTTP: Not Allowed」에 막히는지 본다(Tasks PD-02).
  - 막히면 그때 어떻게 나타나는지(요청 시작 예외인지, 요청 결과의 실패인지)를 기록한다. 기록 결과 어느 쪽이든 Unavailable이 되어야 한다(4.4절 3·6단계).
  - 그다음 설정을 Development Only로 바꾸고 다시 시험한다.
- 출석 상태 확인 방법:
  - 가용 상태: eval로 매니저의 가용 상태 프로퍼티를 읽는다.
  - 출석 세 값: eval로 PlayerPrefs의 `{이메일}_Attendance_UnlockedCount`, `ClaimedCount`, `LastCheckedDate`를 읽는다.
  - 재화: eval로 `CurrencyManager`에서 읽는다.
- **임시 느린 서버:** 받은 지 N초 뒤에 정상 CSV를 답하는 작은 로컬 스크립트(포트 8002)다. 게임 저장소와 `capybara-server`에는 넣지 않는다. 시험마다 지연을 2초(5초 안에 성공) 또는 8초(시간 초과)로 둔다.

**Unavailable 공통 기대값 (U)**
- 가용 상태가 Unavailable이다.
- 출석 팝업이 자동으로 열리지 않는다.
- 출석 세 값이 진입 전과 같다.
- 카피바라 클릭으로 골드가 오른다.
- HUD 출석 버튼을 누르면 안내 창이 열리고, 닫기로 닫힌다. 출석 팝업과 수령 버튼은 나오지 않는다.
- 안내 창이 열린 동안 배경 뒤의 HUD 버튼과 카피바라는 눌리지 않는다.

| 실행 조건 | 수행 행동 | 예상 결과 | 관련 |
| --- | --- | --- | --- |
| 서버 켜짐, 디버그 「출석 초기화」 상태 | GameScene 진입 | 응답 뒤 Ready. 1일차가 받을 칸인 팝업이 열림. 일곱 슬롯이 「+100 골드, +100 골드, +5 젬, +100 골드, +100 골드, +5 젬, +100 젬」 | AC-001, AC-003 |
| 디버그 「하루 넘기기」를 두 번 눌러 3일차까지 열림 | 수령 | 골드 +200, 젬 +5. 팝업은 열린 채 1~3일차가 받음 표시 | AC-002 |
| Ready, 받을 칸 없음 | 디버그 「하루 넘기기」 | 복귀 판정이 일어나 한 칸 열림, 저장, 팝업 열림. 디버그 메뉴는 복귀 판정을 직접 부르므로 이것이 복귀 경로 확인이다 | AC-009 (복귀) |
| Ready, 받을 칸 없음, 팝업 닫힘, 에디터가 포커스를 가진 상태 | eval로 매니저의 디버그 날짜 오프셋만 1 올린다(판정은 부르지 않음). 30초 넘게 기다린다 | 주기 판정으로 한 칸 열림, 저장. 팝업은 자동으로 열리지 않음 | AC-009 (주기) |
| 느린 서버(2초) | 진입 직후 1초 안에 다른 창으로 포커스를 옮겼다가 돌아온다. 응답 뒤까지 기다린다 | 응답 전에는 판정·저장·팝업이 없다. 응답 뒤 진입 판정이 한 번만 일어나 출석 값이 하루치만 바뀐다. 진입 판정 메서드에 중단점을 걸면 한 번 걸린다 | AC-003, EC-010 |
| 서버 꺼짐 | GameScene 진입 | 기대값 U. Console 경고 「서버에 닿지 못함」 | AC-004, AC-005, EC-001 |
| 위 상태 그대로, 같은 씬에서 서버를 켠다 | 30초 넘게 플레이한 뒤 LoginScene으로 갔다가 다시 GameScene 진입 | 같은 씬에 있는 동안 서버 요청 기록에 GET이 없다. 다시 들어오면 GET이 한 번 일어나고 Ready가 되며, 저장값 기준으로 진입 판정이 일어난다 | EC-011, FR-001 |
| Inspector 주소를 `/tables/attendance2`로 바꿈 (씬 저장 안 함) | 진입 | 기대값 U. 경고 「상태 코드 404」 | AC-006, EC-002 |
| 서버 CSV를 6줄로 바꿈 | 진입 | 기대값 U. 경고 「형식 오류: … 7줄 …」. 확인 뒤 CSV를 되돌림 | AC-006, EC-003 |
| 주소를 `http://127.0.0.1:8001/tables/attendance`로, 다시 기본값으로 | 각각 진입 | 앞은 Unavailable, 뒤는 Ready | AC-011 |
| 느린 서버(8초)로 주소 변경 | 진입, 처음 5초 안에 HUD 버튼, 카피바라 클릭 | 버튼은 아무 일 없음. 클릭은 됨. 약 5초 뒤 기대값 U와 경고 「서버에 닿지 못함」(시간 초과) | AC-012, EC-016, NFR-001, NFR-002 |
| 느린 서버(8초) | 진입 2초 뒤 에디터 eval로 LoginScene을 불러 이동한다. 응답 예정 시각(진입 후 8초)이 지날 때까지 기다린다 | Console에 오류나 요청 정리 경고가 없다. 출석 세 값이 그대로다. LoginScene에서 팝업이나 안내 창이 생기지 않는다 | EC-009 (4.4절) |
| 로그인하지 않은 채 에디터에서 GameScene을 바로 Play | Play | LoginScene으로 돌아감(지금과 같음). 서버 요청 기록에 GET이 없다 | EC-013 |
| 1~6일차를 받은 계정(받을 칸 없음), 서버 CSV 7일차를 `Gem,50`으로 바꿈 | 다시 진입 → 디버그 「하루 넘기기」 → 수령 | 7일차 슬롯 「+50 젬」. 수령으로 젬이 정확히 50 늘고 골드는 그대로. 확인 뒤 CSV 되돌림 | AC-010, EC-012 |
| SO 삭제 뒤 | 에디터에서 GameScene을 열고 Play | 컴파일 오류·Missing 참조 없음 | AC-008 |

시험이 끝나면 다음을 되돌린다.
- 서버 CSV
- Inspector 주소(씬에 저장하지 않았는지)
- 임시 느린 서버(끈다)
- 디버그 날짜 오프셋(Play 중지로 사라짐)
