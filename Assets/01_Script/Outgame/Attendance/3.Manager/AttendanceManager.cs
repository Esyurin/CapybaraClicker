using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 출석 상태를 들고 판정 시점을 관리하며, 바뀌면 저장한 뒤 알리는 싱글톤
[DefaultExecutionOrder(-100)]
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    private const string LoginSceneName = "LoginScene";
    private const float PeriodicCheckIntervalSeconds = 30f;

    [SerializeField] private string _rewardTableUrl = "http://127.0.0.1:8000/tables/attendance_reward";

    private IAttendanceRepository _repository;
    private IDateProvider _dateProvider;
    private Attendance _attendance;
    private bool _hasFocus;

#if UNITY_EDITOR
    // 하루 넘기기로 늘리는 날짜 오프셋(일). 저장하지 않는다
    private int _debugDayOffset;
#endif

    public AttendanceAvailability Availability { get; private set; }

    public event Action<IReadOnlyAttendance> OnAttendanceChanged;
    public event Action OnPopupRequested;
    public event Action OnUnavailableNoticeRequested;

    protected override void OnAwake()
    {
        // 로그인한 이메일이 없으면 경고를 남기고 로그인 화면으로 돌아간다
        string email = AccountManager.Instance != null ? AccountManager.Instance.Email : null;
        if (AccountManager.Instance == null || !AccountManager.Instance.IsLoggedIn)
        {
            Debug.LogWarning($"{name}: 로그인한 이메일이 없어 {LoginSceneName}을 엽니다.");
            SceneManager.LoadScene(LoginSceneName);
            return;
        }

        // 로그인한 이메일로 계정 전용 저장소와, 기기 시각을 쓰는 날짜 공급자를 만든다
        _repository = new PlayerPrefsAttendanceRepository(email);
        _dateProvider = new DeviceDateProvider();

        // 출석 상태는 서버에서 보상을 받은 뒤에 만든다. 그때까지는 받는 중(Loading)이다
    }

    private void Start()
    {
        // 로그인 화면으로 돌아가는 중(저장소 없음)이면 받지 않는다
        if (_repository == null)
            return;

        // 받는 중으로 두고, 서버에서 보상표 JSON을 받는 코루틴을 시작한다
        Availability = AttendanceAvailability.Loading;
        ServerAttendanceRewardLoader loader = new ServerAttendanceRewardLoader(_rewardTableUrl);
        StartCoroutine(loader.Load(HandleRewardsLoaded, HandleRewardsLoadFailed));
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // 포커스 상태를 먼저 적는다. 주기 판정은 이 값이 참일 때만 한다
        _hasFocus = hasFocus;

        // 포커스를 잃은 경우면 아무것도 하지 않는다
        if (!hasFocus)
            return;

        // 출석 상태가 없으면(로그인 화면으로 돌아가는 중) 아무것도 하지 않는다
        if (_attendance == null)
            return;

        // 복귀 규칙대로 판정한다(ADR-08, 스펙 4.1)
        CheckInOnResume();
    }

    public IReadOnlyAttendance Get()
    {
        // 출석 상태를 읽기 전용으로 돌려준다
        return _attendance;
    }

    public bool TryClaim(out IReadOnlyList<Currency> rewards)
    {
        // 받을 칸이 없으면 저장하지도 알리지도 않는다
        if (!_attendance.TryClaim(out rewards))
            return false;

        // 받은 칸 수를 저장한 뒤 알린다
        SaveAndNotify();
        return true;
    }

    public void RequestPopup()
    {
        // 가용 상태에 따라 하나만 한다. 받는 중(Loading)이면 아무것도 하지 않는다(EC-016)
        switch (Availability)
        {
            case AttendanceAvailability.Ready:
                // 쓸 수 있으면 지금처럼 팝업 요청 이벤트를 낸다(스펙 4.2)
                OnPopupRequested?.Invoke();
                break;
            case AttendanceAvailability.Unavailable:
                // 쓸 수 없으면 실패 안내 요청 이벤트를 낸다(FR-007)
                OnUnavailableNoticeRequested?.Invoke();
                break;
        }
    }

#if UNITY_EDITOR
    public void DebugAdvanceDay()
    {
        // 출석 상태가 없으면(로그인 화면으로 돌아가는 중) 아무것도 하지 않는다
        if (_attendance == null)
            return;

        // 날짜 오프셋을 하루 늘리고, 복귀와 같은 규칙으로 판정한다(ADR-13)
        _debugDayOffset++;
        CheckInOnResume();
    }

    public void DebugReset()
    {
        // 출석 상태가 없으면(로그인 화면으로 돌아가는 중) 아무것도 하지 않는다
        if (_attendance == null)
            return;

        // 상태를 0/0, 판정일 없음으로 만들어 기존 Save로 저장한다(ADR-13)
        _attendance = new Attendance(_attendance.Rewards, 0, 0, null);
        _repository.Save(_attendance);

        // 날짜 오프셋을 되돌리고, 진입과 같은 규칙으로 판정한다
        _debugDayOffset = 0;
        CheckInOnEnter();
    }
#endif

    private DateTime GetToday()
    {
        // 날짜 공급자에서 오늘 날짜를 받는다
        DateTime today = _dateProvider.Today;

#if UNITY_EDITOR
        // 에디터에서는 하루 넘기기로 늘린 오프셋만큼 날짜를 더한다
        today = today.AddDays(_debugDayOffset);
#endif

        // 판정에 쓸 오늘 날짜를 돌려준다
        return today;
    }

    private void CheckInOnEnter()
    {
        // 판정을 하고, 새 날이었으면 저장한 뒤 알린다
        if (_attendance.CheckIn(GetToday()))
            SaveAndNotify();

        // 진입 때는 새 날 여부와 상관없이 받을 칸이 있으면 팝업을 요청한다(스펙 4.1)
        if (_attendance.HasClaimable)
            OnPopupRequested?.Invoke();
    }

    private void CheckInOnResume()
    {
        // 판정을 하고, 새 날이 아니면 저장·알림·팝업 없이 끝낸다
        if (!_attendance.CheckIn(GetToday()))
            return;

        // 새 날이었으므로 저장한 뒤 알린다(열린 팝업은 이 알림으로 다시 그려진다)
        SaveAndNotify();

        // 복귀 때는 새 날이면서 받을 칸이 있을 때만 팝업을 요청한다(스펙 4.1)
        if (_attendance.HasClaimable)
            OnPopupRequested?.Invoke();
    }

    private IEnumerator RunPeriodicCheck()
    {
        // 실제 시간으로 간격만큼 기다리는 대기 객체를 하나 만들어 계속 쓴다
        WaitForSecondsRealtime wait = new WaitForSecondsRealtime(PeriodicCheckIntervalSeconds);

        while (true)
        {
            // 간격만큼 기다린다
            yield return wait;

            // 포커스가 없으면 이번 차례를 건너뛴다. 그 사이 지난 자정은 복귀 판정이 맡는다
            if (!_hasFocus)
                continue;

            // 주기 규칙으로 판정한다
            CheckInPeriodically();
        }
    }

    private void CheckInPeriodically()
    {
        // 판정을 하고, 새 날이 아니면 아무것도 하지 않는다
        if (!_attendance.CheckIn(GetToday()))
            return;

        // 새 날이었으므로 저장한 뒤 알린다. 팝업은 요청하지 않는다(스펙 4.1)
        SaveAndNotify();
    }

    private void HandleRewardsLoaded(IReadOnlyList<AttendanceReward> rewards)
    {
        // 저장값을 불러와, 받은 보상 7줄로 깨진 값을 맞춘 출석 상태를 만든다
        _attendance = Attendance.Restore(rewards, _repository.Load());
        Availability = AttendanceAvailability.Ready;

        // 진입 규칙으로 판정한다
        CheckInOnEnter();

        // 이 매니저에는 처음 포커스 콜백이 오지 않을 수 있으므로 지금 포커스 값으로 채운다
        _hasFocus = Application.isFocused;

        // 진입 판정 뒤에 주기 확인을 시작한다(ADR-09)
        StartCoroutine(RunPeriodicCheck());
    }

    private void HandleRewardsLoadFailed(string reason)
    {
        // 이번 씬에서는 출석을 쓸 수 없게 한다. 저장소에는 아무것도 쓰지 않는다
        Availability = AttendanceAvailability.Unavailable;
        Debug.LogWarning($"{name}: 출석 보상을 받지 못해 이번 씬에서는 출석을 쓸 수 없습니다: {reason}");
    }

    private void SaveAndNotify()
    {
        // 바뀐 상태를 먼저 저장하고, 그다음 화면에 알린다
        _repository.Save(_attendance);
        OnAttendanceChanged?.Invoke(_attendance);
    }
}
