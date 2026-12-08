# 이슈 1. 첫 출석: 1일차 받기: 시그니처와 테스트 시나리오

- **근거 문서:** `Docs/features/attendance/issues.md` 이슈 1, `Docs/features/attendance/prd.md` ADR-01~07, ADR-10, ADR-12
- **상태:** 시그니처 승인(2026-12-08), 시나리오 승인(2026-12-08)

## 1. 시그니처

> 승인됨(2026-12-08). 구현 코드가 아니라 선언만 적는다.

### 1.1 파일 자리

경로는 `Assets/01_Script/` 기준이다. 데이터 에셋만 `Assets/07_Data/`에 둔다.

| 파일 | 계층 | 새로 만듦 / 멤버 더함 |
| --- | --- | --- |
| `Outgame/Attendance/4.Domain/Attendance.cs` | 4.Domain | 새로 만듦 |
| `Outgame/Attendance/4.Domain/IReadOnlyAttendance.cs` | 4.Domain | 새로 만듦 |
| `Outgame/Attendance/4.Domain/AttendanceSlotState.cs` | 4.Domain | 새로 만듦 |
| `Outgame/Attendance/4.Domain/AttendanceSaveData.cs` | 4.Domain | 새로 만듦 |
| `Outgame/Attendance/4.Domain/IAttendanceRepository.cs` | 4.Domain | 새로 만듦 |
| `Outgame/Attendance/4.Domain/IDateProvider.cs` | 4.Domain | 새로 만듦 |
| `Outgame/Attendance/4.Domain/KstDate.cs` | 4.Domain | 새로 만듦 |
| `Outgame/Attendance/4.Domain/AttendanceReward.cs` | 4.Domain | 새로 만듦 |
| `Outgame/Attendance/4.Domain/AttendanceRewardTableSO.cs` | 4.Domain | 새로 만듦 |
| `Outgame/Attendance/5.Repository/PlayerPrefsAttendanceRepository.cs` | 5.Repository | 새로 만듦 |
| `Outgame/Attendance/5.Repository/DeviceDateProvider.cs` | 5.Repository | 새로 만듦 |
| `Outgame/Attendance/3.Manager/AttendanceManager.cs` | 3.Manager | 새로 만듦 |
| `Outgame/Attendance/2.UseCase/ClaimAttendanceUseCase.cs` | 2.UseCase | 새로 만듦 |
| `UI/Attendance/UI_AttendancePopup.cs` | UI | 새로 만듦 |
| `UI/Attendance/UI_AttendanceSlot.cs` | UI | 새로 만듦 |
| `Tests/Editor/Attendance/AttendanceTests.cs` | Tests | 다음 단계에서 만듦 |
| `Tests/Editor/Attendance/KstDateTests.cs` | Tests | 다음 단계에서 만듦 |
| `Tests/Editor/Attendance/AttendanceRewardTests.cs` | Tests | 다음 단계에서 만듦 |
| `Assets/07_Data/AttendanceRewardTable.asset` | 데이터 | 새로 만듦 |

### 1.2 선언

```csharp
// 출석 슬롯 하나의 상태(받음, 받을 칸, 아직)
public enum AttendanceSlotState { Locked, Claimable, Claimed }

// 출석 보상 한 줄의 기획 값. Inspector에서 넣고 코드에서는 읽기만 한다
[Serializable]
public class AttendanceReward
{
    [SerializeField] private CurrencyType _type;
    [SerializeField] private double _amount;
    public Currency Reward { get; }                       // new Currency(_type, _amount)
}

// 출석 보상 7줄을 담는 테이블 에셋
[CreateAssetMenu(fileName = "AttendanceRewardTable", menuName = "CapybaraClicker/Attendance Reward Table")]
public class AttendanceRewardTableSO : ScriptableObject
{
    [SerializeField] private List<AttendanceReward> _rewards;
    public IReadOnlyList<AttendanceReward> Rewards { get; }
}

// 출석 상태를 읽기만 하는 약속. 상태는 AttendanceManager로만 바꾼다
public interface IReadOnlyAttendance
{
    int UnlockedCount { get; }
    int ClaimedCount { get; }
    DateTime? LastCheckedDate { get; }
    bool HasClaimable { get; }
    IReadOnlyList<AttendanceReward> Rewards { get; }
    AttendanceSlotState GetSlotState(int day);
}

// 출석 상태(열린 칸 수, 받은 칸 수, 마지막 판정일)를 들고 판정과 수령 규칙을 맡는 엔티티
public class Attendance : IReadOnlyAttendance
{
    public const int DayCount = 7;
    public int UnlockedCount { get; private set; }
    public int ClaimedCount { get; private set; }
    public DateTime? LastCheckedDate { get; private set; }
    public bool HasClaimable { get; }
    public IReadOnlyList<AttendanceReward> Rewards { get; }
    public Attendance(IReadOnlyList<AttendanceReward> rewards, int unlockedCount, int claimedCount, DateTime? lastCheckedDate);
    public static Attendance Restore(IReadOnlyList<AttendanceReward> rewards, AttendanceSaveData saveData);
    public bool CheckIn(DateTime today);
    public bool TryClaim(out IReadOnlyList<Currency> rewards);
    public AttendanceSlotState GetSlotState(int day);
}

// 저장소에서 읽은 출석 값을 검사 없이 그대로 담는 묶음
public readonly struct AttendanceSaveData
{
    public int UnlockedCount { get; }
    public int ClaimedCount { get; }
    public DateTime? LastCheckedDate { get; }
    public AttendanceSaveData(int unlockedCount, int claimedCount, DateTime? lastCheckedDate);
}

// 출석 상태를 읽고 쓰는 저장소의 약속
public interface IAttendanceRepository
{
    AttendanceSaveData Load();
    void Save(IReadOnlyAttendance attendance);
}

// 판정에 쓸 KST 기준 오늘 날짜를 주는 약속
public interface IDateProvider
{
    DateTime Today { get; }
}

// UTC 시각을 KST 날짜로 바꾸는 정적 함수
public static class KstDate
{
    public static readonly TimeSpan Offset;               // +9시간
    public static DateTime FromUtc(DateTime utc);
}

// 출석 상태를 계정마다 다른 키로 PlayerPrefs에 저장하는 저장소. 예: {이메일}_Attendance_ClaimedCount
public class PlayerPrefsAttendanceRepository : IAttendanceRepository
{
    public PlayerPrefsAttendanceRepository(string email);
    public AttendanceSaveData Load();
    public void Save(IReadOnlyAttendance attendance);
}

// 기기 UTC 시각으로 KST 오늘 날짜를 주는 날짜 공급자
public class DeviceDateProvider : IDateProvider
{
    public DateTime Today { get; }
}

// 출석 상태를 들고 판정 시점을 관리하며, 바뀌면 저장한 뒤 알리는 싱글톤
[DefaultExecutionOrder(-100)]
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    [SerializeField] private AttendanceRewardTableSO _rewardTable;
    public event Action<IReadOnlyAttendance> OnAttendanceChanged;
    public event Action OnPopupRequested;
    public IReadOnlyAttendance Get();
    public bool TryClaim(out IReadOnlyList<Currency> rewards);
    protected override void OnAwake();                    // 이메일 확인, 저장소·날짜 공급자 생성, 테이블 확인, Restore
    private void Start();                                 // 진입 판정. 받을 칸이 있으면 OnPopupRequested
}

// 받을 칸을 모두 받는 일(상태 저장 → 보상 지급)을 맡는 유스케이스
public class ClaimAttendanceUseCase
{
    public bool CanExecute();
    public bool Execute();
}

// 출석 팝업. 상태가 바뀌면 다시 그리고, 팝업 요청을 받으면 열며, 수령과 닫기 버튼을 맡는다
public class UI_AttendancePopup : MonoBehaviour
{
    private const string ClaimableMessage = "오늘 출석 보상을 받으세요.";
    private const string NoClaimableMessage = "내일 다시 출석해 주세요.";
    [SerializeField] private Canvas _canvas;
    [SerializeField] private UI_AttendanceSlot[] _slots;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private Button _claimButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private GameObject _confetti;
    [SerializeField] private float _confettiDuration = 1f;
    private void Awake();                                 // 매니저 이벤트 구독, _canvas를 꺼서 숨김
    private void OnDestroy();                             // 구독 해제
}

// 출석 슬롯 하나. 맡은 일차의 상태에 따라 오브젝트를 켜고 끄고, 보상 금액을 적는다
public class UI_AttendanceSlot : MonoBehaviour
{
    [SerializeField] private int _day;
    [SerializeField] private TextMeshProUGUI _amountText;
    [SerializeField] private GameObject[] _claimedObjects;    // Check, CheckIcon, DoneCover
    [SerializeField] private GameObject[] _claimableObjects;  // Highlight, ReadyBg(Slot7은 ReadyGlow), Sparkle
    public void Draw(IReadOnlyAttendance attendance);
}
```

### 1.3 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `Attendance` 생성자 | `rewards`가 `null` | `ArgumentNullException` |
| `Attendance` 생성자 | 보상이 7줄이 아니거나, 비어 있는 줄이 있음 | `ArgumentException` |
| `Attendance` 생성자 | 금액이 음수·NaN·무한대이거나 재화 종류가 잘못됨 | `Currency`가 던지는 `ArgumentOutOfRangeException`이 그대로 나감 |
| `Attendance` 생성자 | `0 ≤ claimed ≤ unlocked ≤ 7`을 어김 | `ArgumentOutOfRangeException` |
| `Attendance` 생성자 | 판정일에 시각이 섞여 있음 | 예외 없이 날짜만 남김 |
| `Attendance.Restore` | 카운터가 범위 밖이거나 `claimed > unlocked`이거나 판정일이 `null` | 예외 없이 스펙 3.3대로 맞춤. 보상 검사는 생성자와 같음 |
| `Attendance.CheckIn` | 새 날이 아님(오늘 ≤ 판정일) | `false`, 상태 그대로 |
| `Attendance.CheckIn` | `today`에 시각이 섞여 있음 | `today.Date`로 판정 |
| `Attendance.TryClaim` | 받을 칸이 없음 | `false`, `rewards`는 빈 목록, 상태 그대로 |
| `Attendance.GetSlotState` | `day`가 1~7 밖 | `ArgumentOutOfRangeException` |
| `AttendanceReward.Reward` | 금액이 음수·NaN·무한대이거나 재화 종류가 잘못됨 | `Currency`가 던지는 `ArgumentOutOfRangeException` |
| `KstDate.FromUtc` | `utc.Kind`가 `Local` | `ArgumentException`(`Unspecified`는 UTC로 봄) |
| `PlayerPrefsAttendanceRepository` 생성자 | 이메일이 비어 있음 | `ArgumentException` |
| `PlayerPrefsAttendanceRepository.Load` | 키가 없음 / 날짜를 읽을 수 없음 | `0/0`과 `null` / 날짜만 `null` |
| `AttendanceManager.OnAwake` | 로그인 이메일이 없음 | 경고를 남기고 LoginScene으로 이동 |
| `AttendanceManager.OnAwake` | 테이블이 비었거나 7줄이 아님 | 테이블 이름을 담은 `InvalidOperationException` |
| `AttendanceManager.TryClaim` | 받을 칸이 없음 | `false`, 저장과 이벤트 없음 |
| `ClaimAttendanceUseCase.Execute` | `CanExecute()`가 `false` | `false`, 아무것도 바꾸지 않음 |
| `UI_AttendancePopup` / `UI_AttendanceSlot` | 필수 칸이 비었거나, 슬롯이 7개가 아니거나, `_day`가 1~7 밖 | `Awake`에서 `Debug.LogError` |

### 1.4 정한 ADR TODO

- **ADR-07 진입 팝업 구독 시점과 자리:**
  - **실행 순서:** `AttendanceManager`에 `[DefaultExecutionOrder(-100)]`을 붙여 다른 스크립트보다 `Awake`와 `Start`가 먼저 돈다.
  - **팝업 쪽:** `UI_AttendancePopup`은 켜진 채로 시작하는 프리팹 루트에 붙인다. `Awake`에서 매니저 이벤트를 구독하고, 루트의 `_canvas`를 꺼서 숨긴다. 열기와 닫기는 `_canvas.enabled`로 한다.
  - **매니저 쪽:** 진입 판정은 `Start`에서 하고, 받을 칸이 있으면 `OnPopupRequested`를 낸다. 모든 `Awake`가 끝난 뒤라서 팝업이 이미 구독하고 있다.
  - **PRD:** ADR-07의 TODO를 이 내용으로 채워야 한다.

### 1.5 시그니처를 정하며 함께 정한 것

- **`Confetti` 재생:** 프리팹의 `Confetti`는 `Image` 한 장이다. 평소에는 꺼 두고, 수령하면 켰다가 `_confettiDuration`(기본 1초) 뒤에 끈다. 애니메이션 에셋은 만들지 않는다.
- **슬롯 오브젝트:** 상태별 배열 두 개(`_claimedObjects`, `_claimableObjects`)로 받는다. Slot7은 `_claimableObjects`에 `ReadyBg` 대신 `ReadyGlow`를 넣는다. 이슈 4의 "7일차 슬롯 `ReadyBg` 문제"는 이 방식으로 프리팹을 고치지 않고 해결될 수 있다.

## 2. 테스트 시나리오

> 승인됨(2026-12-08).

> 다음 단계에서 `Assets/01_Script/Tests/Editor/Attendance/{대상}Tests.cs`의 실패하는 테스트로 바꾼다. 테스트 메서드 이름은 기존 테스트처럼 한국어로 짓는다(예: `레벨이_0이면_비용은_기본_비용이다`).

- **보상 준비:** `AttendanceReward`는 Inspector용 private 필드만 있으므로, `UpgradeTests.CreateSpec`처럼 `JsonUtility.FromJson`으로 만든다. 기본 보상 7줄은 스펙 2.1 표(골드 100, 골드 100, 젬 5, 골드 100, 골드 100, 젬 5, 젬 5)를 쓴다.
- **날짜:** 오늘은 2026-12-08로 둔다.
- **이 이슈의 범위:** 이슈 1의 동작(첫 판정, 같은 날 다시 판정, 새 날에 한 칸 열기, 수령, 슬롯 상태, 깨진 저장값)만 뽑았다. 건너뛴 날의 누적, 상한, `7/7` 리셋, 시계 되돌림은 이슈 4에서 뽑는다.

### 2.1 Attendance

#### 정상

- [x] [정상] `Attendance.CheckIn` — 판정일이 없는 `0/0`에서 2026-12-08로 부르면 `true`를 돌려주고 `1/0`, 판정일은 2026-12-08이 된다
- [x] [정상] `Attendance.TryClaim` — `1/0`에서 부르면 `true`를 돌려주고 `1/1`이 되며, `rewards`는 골드 100 하나다
- [x] [정상] `Attendance.GetSlotState` — `3/1`이면 1일차는 `Claimed`, 2·3일차는 `Claimable`, 4~7일차는 `Locked`이다
- [x] [정상] `Attendance.HasClaimable` — `1/0`이면 `true`다
- [x] [정상] `Attendance` 생성자 — 보상 7줄, `0/0`, 판정일 `null`이면 만들어지고 `Rewards`는 넘긴 7줄 그대로다
- [x] [정상] `Attendance.Restore` — 저장값이 `3/1`, 판정일 2026-12-08이면 그대로 `3/1`, 판정일 2026-12-08로 만든다

#### 경계

- [x] [경계] `Attendance.CheckIn` — 2026-12-08에 판정한 `1/0`에서 같은 날로 다시 부르면 `false`를 돌려주고 `1/0`, 판정일 2026-12-08 그대로다
- [x] [경계] `Attendance.CheckIn` — 판정일이 2026-12-07인 `1/1`에서 2026-12-08로 부르면 `true`를 돌려주고 `2/1`이 된다
- [x] [경계] `Attendance.CheckIn` — `0/0`에서 2026-12-08 23:59:59로 부르면 판정일은 시각이 없는 2026-12-08이 된다
- [x] [경계] `Attendance.HasClaimable` — `1/1`이면 `false`다
- [x] [경계] `Attendance` 생성자 — 판정일로 2026-12-08 13:30을 넘기면 `LastCheckedDate`는 시각이 없는 2026-12-08이다
- [x] [경계] `Attendance` 생성자 — `7/7`이면 만들어진다
- [x] [경계] `Attendance.GetSlotState` — `7/7`이면 1~7일차가 모두 `Claimed`다
- [x] [경계] `Attendance.Restore` — 저장값이 `UnlockedCount = 9`, `ClaimedCount = -2`이면 `7/0`으로 만든다
- [x] [경계] `Attendance.Restore` — 저장값이 `UnlockedCount = 2`, `ClaimedCount = 5`이면 `5/5`로 만든다
- [x] [경계] `Attendance.Restore` — 저장값이 `3/1`, 판정일 `null`이면 `3/1`로 만들고, 이어서 2026-12-08로 `CheckIn`하면 `true`를 돌려주고 `4/1`이 된다

#### 예외

- [x] [예외] `Attendance` 생성자 — `rewards`가 `null`이면 `ArgumentNullException`을 던진다
- [x] [예외] `Attendance` 생성자 — 보상이 6줄이면 `ArgumentException`을 던진다
- [x] [예외] `Attendance` 생성자 — 보상이 8줄이면 `ArgumentException`을 던진다
- [x] [예외] `Attendance` 생성자 — 7줄 중 한 줄이 `null`이면 `ArgumentException`을 던진다
- [x] [예외] `Attendance` 생성자 — 한 줄의 금액이 -1이면 `ArgumentOutOfRangeException`을 던진다
- [x] [예외] `Attendance` 생성자 — `1/2`(받은 칸 수가 열린 칸 수보다 큼)이면 `ArgumentOutOfRangeException`을 던진다
- [x] [예외] `Attendance` 생성자 — `8/0`이면 `ArgumentOutOfRangeException`을 던진다
- [x] [예외] `Attendance` 생성자 — `0/-1`이면 `ArgumentOutOfRangeException`을 던진다
- [x] [예외] `Attendance.Restore` — `rewards`가 `null`이면 `ArgumentNullException`을 던진다
- [x] [예외] `Attendance.TryClaim` — `1/1`에서 부르면 `false`를 돌려주고, `rewards`는 빈 목록이며, 상태는 `1/1` 그대로다
- [x] [예외] `Attendance.GetSlotState` — `day`가 0이면 `ArgumentOutOfRangeException`을 던진다
- [x] [예외] `Attendance.GetSlotState` — `day`가 8이면 `ArgumentOutOfRangeException`을 던진다

### 2.2 KstDate

#### 정상

- [x] [정상] `KstDate.FromUtc` — UTC 2026-12-08 03:00이면 KST 2026-12-08을 돌려준다

#### 경계

- [x] [경계] `KstDate.FromUtc` — UTC 2026-12-08 14:59이면 KST 2026-12-08을 돌려준다
- [x] [경계] `KstDate.FromUtc` — UTC 2026-12-08 15:00이면 KST 2026-12-09를 돌려준다
- [x] [경계] `KstDate.FromUtc` — UTC 2026-12-31 15:00이면 KST 2027-01-01을 돌려준다
- [x] [경계] `KstDate.FromUtc` — 돌려준 값의 시각 부분(`TimeOfDay`)은 0이다
- [x] [경계] `KstDate.FromUtc` — `Kind`가 `Unspecified`인 2026-12-08 15:00이면 UTC로 보고 KST 2026-12-09를 돌려준다

#### 예외

- [x] [예외] `KstDate.FromUtc` — `Kind`가 `Local`인 값이면 `ArgumentException`을 던진다

### 2.3 AttendanceReward

#### 정상

- [x] [정상] `AttendanceReward.Reward` — 젬 5로 채운 줄이면 `new Currency(CurrencyType.Gem, 5)`와 같은 값을 돌려준다

#### 예외

- [x] [예외] `AttendanceReward.Reward` — 금액이 -1인 줄이면 `ArgumentOutOfRangeException`을 던진다

### 2.4 완료 조건 대조

| 완료 조건(EditMode) | 시나리오 |
| --- | --- |
| 첫 판정 | 2.1 정상 1번째 |
| 같은 날 다시 판정 | 2.1 경계 1번째 |
| 1일차 수령 | 2.1 정상 2번째 |
| 받을 칸이 없을 때 수령 | 2.1 예외 10번째 |
| 슬롯 상태 | 2.1 정상 3번째 |
| 보상 줄 수 검사 | 2.1 예외 2·3번째 |
| KST 자정 경계 | 2.2 경계 1·2번째 |
| 범위 밖 카운터 | 2.1 경계 8번째 |
| 받은 칸 수가 열린 칸 수보다 큼 | 2.1 경계 9번째 |
| 깨진 판정일 | 2.1 경계 10번째 |

대조 때 더한 시나리오는 없다. 모든 EditMode 완료 조건에 시나리오가 있다. 확정 스펙 8절 가운데 이슈 1이 맡는 항목(첫 판정, 같은 날 다시 판정, KST 자정 경계, 새 날일 때만 `true`를 돌려주는지, 깨진 저장값 세 가지)도 위 시나리오에 들어 있다.

**완료 조건에 없지만 더한 시나리오:**

- **1.3 「실패하는 경우」의 줄마다 하나 이상:** 생성자의 `null`, 빈 줄, 금액, 불변식 위반, `Restore`의 `null`, `GetSlotState`의 범위 밖, `KstDate`의 `Local`, `AttendanceReward`의 잘못된 금액이 여기에 해당한다. Skill 규칙에 따라 더했다.
- **시각이 섞인 날짜(`CheckIn`, 생성자):** `DateOnly`가 없어 `DateTime`의 날짜 부분만 쓰기로 한 ADR-01의 약속을 지키는지 확인한다.
- **판정일이 어제인 `1/1`에서 새 날 판정:** `Restore` 시나리오(`3/1` → `4/1`)가 기대는 "새 날에 한 칸 연다"를 따로 떼어 확인한다.
- **`HasClaimable`, `7/7` 슬롯 상태, 정상 생성과 `Restore`, 연말 경계, `Unspecified`:** 시그니처의 멤버마다 정상과 경계를 하나 이상 두려고 더했다.

**시나리오로 만들지 않은 타입:**

- **`AttendanceSaveData`:** 검사 없이 값만 담는다. 따로 확인할 동작이 없고, `Restore` 시나리오가 함께 덮는다.
- **`AttendanceRewardTableSO`:** Inspector 데이터를 내보내기만 한다.
- **`PlayerPrefsAttendanceRepository`, `DeviceDateProvider`:** PlayerPrefs와 기기 시각에 묶여 있다(ADR-03, ADR-02).
- **`AttendanceManager`, `ClaimAttendanceUseCase`, `UI_AttendancePopup`, `UI_AttendanceSlot`:** 싱글톤, 씬, 화면에 묶여 있다. 아래 「Play로 확인」에서 확인한다(ADR-12).

## 3. Play로 확인

> `issues.md` 이슈 1에서 옮겼다. EditMode 테스트로 확인할 수 없어 시나리오로 만들지 않았다.

- [ ] **새 계정 진입**
  - **Given** 새로 가입한 계정으로
  - **When** GameScene에 들어오면
  - **Then** 팝업이 자동으로 뜨고, 1일차 슬롯만 받을 칸(`Highlight`, `ReadyBg`, `Sparkle`)으로 보이며, 메시지는 "오늘 출석 보상을 받으세요."이고, 수령 버튼이 켜져 있다.
- [ ] **슬롯 보상 글자**
  - **Given** 팝업이 열린 상태에서
  - **When** 슬롯을 보면
  - **Then** 7칸의 보상 글자가 테이블 값과 같고 `ToFormattedString()` 형식이다.
- [ ] **수령**
  - **Given** 1일차가 받을 칸인 팝업에서
  - **When** 수령 버튼을 누르면
  - **Then** 1일차 슬롯이 받음(`Check`, `CheckIcon`, `DoneCover`)으로 바뀌고, `Confetti`가 한 번 재생되며, 골드가 100 늘어난다. 팝업은 열린 채로, 메시지는 "내일 다시 출석해 주세요."로 바뀌고 수령 버튼이 꺼진다.
- [ ] **X로 닫기**
  - **Given** 팝업이 열린 상태에서
  - **When** X 버튼을 누르면
  - **Then** 팝업이 닫히고 보상은 지급되지 않는다.
- [ ] **받지 않고 다시 진입**
  - **Given** 1일차를 받지 않고 X로 닫은 계정으로
  - **When** 같은 날 Play를 다시 시작해 GameScene에 들어오면
  - **Then** 팝업이 다시 뜨고, 1일차가 여전히 받을 칸이다(스펙 4.1).
- [ ] **받은 뒤 다시 진입**
  - **Given** 1일차를 받은 계정으로
  - **When** 같은 날 Play를 다시 시작해 GameScene에 들어오면
  - **Then** 팝업이 뜨지 않고, 골드는 받은 값 그대로다.
- [ ] **저장 → 지급 순서**
  - **Given** `ClaimAttendanceUseCase.Execute`에서
  - **When** 수령하면
  - **Then** 매니저가 상태를 저장한 뒤에 `CurrencyManager.Add`가 불린다. 중단점이나 코드 검수로 확인한다(ADR-05).
- [ ] **계정 분리**
  - **Given** 계정 A로 1일차를 받은 뒤 Play를 끝내고
  - **When** Play를 다시 시작해 LoginScene에서 새 계정 B로 가입하고 GameScene에 들어오면
  - **Then** B는 1일차가 받을 칸인 새 상태다. 다시 A로 로그인해 들어가면 A의 1일차는 받음 그대로다.
- [ ] **로그인 없이 진입**
  - **Given** 로그인하지 않은 상태로
  - **When** GameScene을 바로 Play하면
  - **Then** 경고를 남기고 LoginScene으로 돌아간다.
