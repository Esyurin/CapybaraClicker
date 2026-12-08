using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 출석 상태를 들고 판정 시점을 관리하며, 바뀌면 저장한 뒤 알리는 싱글톤
[DefaultExecutionOrder(-100)]
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    private const string LoginSceneName = "LoginScene";

    [SerializeField] private AttendanceRewardTableSO _rewardTable;

    private IAttendanceRepository _repository;
    private IDateProvider _dateProvider;
    private Attendance _attendance;

    public event Action<IReadOnlyAttendance> OnAttendanceChanged;
    public event Action OnPopupRequested;

    protected override void OnAwake()
    {
        // 로그인한 이메일이 없으면 경고를 남기고 로그인 화면으로 돌아간다
        string email = AccountManager.Instance != null ? AccountManager.Instance.Email : null;
        if (string.IsNullOrEmpty(email))
        {
            Debug.LogWarning($"{name}: 로그인한 이메일이 없어 {LoginSceneName}을 엽니다.");
            SceneManager.LoadScene(LoginSceneName);
            return;
        }

        // 로그인한 이메일로 계정 전용 저장소와, 기기 시각을 쓰는 날짜 공급자를 만든다
        _repository = new PlayerPrefsAttendanceRepository(email);
        _dateProvider = new DeviceDateProvider();

        // 테이블이 비었거나 7줄이 아니면 시작할 수 없다
        ValidateRewardTable();

        // 저장값을 불러와 깨진 값을 맞춘 출석 상태를 만든다
        _attendance = Attendance.Restore(_rewardTable.Rewards, _repository.Load());
    }

    private void Start()
    {
        // 로그인 화면으로 돌아가는 중이면 판정하지 않는다
        if (_attendance == null)
            return;

        // 진입 판정을 하고, 새 날이었으면 저장한 뒤 알린다
        if (_attendance.CheckIn(_dateProvider.Today))
            SaveAndNotify();

        // 진입 때는 새 날 여부와 상관없이 받을 칸이 있으면 팝업을 요청한다(스펙 4.1)
        if (_attendance.HasClaimable)
            OnPopupRequested?.Invoke();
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
        // HUD 버튼처럼 언제든 팝업을 열고 싶을 때 같은 팝업 요청 이벤트를 낸다(스펙 4.2)
        OnPopupRequested?.Invoke();
    }

    private void ValidateRewardTable()
    {
        // 테이블 칸이 비어 있으면 만들 수 없다
        if (_rewardTable == null)
            throw new InvalidOperationException($"{name}: AttendanceRewardTable이 비어 있습니다.");

        // 보상은 하루에 한 줄씩 7줄이어야 한다
        if (_rewardTable.Rewards == null || _rewardTable.Rewards.Count != Attendance.DayCount)
            throw new InvalidOperationException($"{_rewardTable.name}: 출석 보상은 {Attendance.DayCount}줄이어야 합니다. (지금 줄 수: {_rewardTable.Rewards?.Count ?? 0})");
    }

    private void SaveAndNotify()
    {
        // 바뀐 상태를 먼저 저장하고, 그다음 화면에 알린다
        _repository.Save(_attendance);
        OnAttendanceChanged?.Invoke(_attendance);
    }
}
