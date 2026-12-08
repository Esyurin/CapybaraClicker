using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

    private ClaimAttendanceUseCase _claimUseCase;
    private Coroutine _confettiRoutine;

    private void Awake()
    {
        // 필수 칸이 비었으면 오류를 남기고 아무것도 하지 않는다
        if (!HasRequiredFields())
            return;

        // 닫힌 상태로 시작한다. 루트는 켜 둔 채 Canvas만 꺼서 구독을 유지한다
        _canvas.enabled = false;
        _confetti.SetActive(false);

        // 수령을 맡을 유스케이스를 만들고 버튼을 연결한다
        _claimUseCase = new ClaimAttendanceUseCase();
        _claimButton.onClick.AddListener(OnClaimButtonClicked);
        _closeButton.onClick.AddListener(OnCloseButtonClicked);

        // 매니저가 없으면 구독할 수 없다(실행 순서 -100이라 보통은 이미 있다)
        if (AttendanceManager.Instance == null)
        {
            Debug.LogError($"{name}: AttendanceManager가 없어 출석 팝업을 쓸 수 없습니다.");
            return;
        }

        // 상태 변경과 팝업 요청을 구독한다. 진입 판정(매니저 Start)보다 먼저 구독해야 첫 요청을 받는다
        AttendanceManager.Instance.OnAttendanceChanged += Draw;
        AttendanceManager.Instance.OnPopupRequested += Open;
    }

    private void OnDestroy()
    {
        // 매니저가 먼저 사라졌으면 넘어간다
        if (AttendanceManager.Instance == null)
            return;

        // 알림 구독을 끊는다
        AttendanceManager.Instance.OnAttendanceChanged -= Draw;
        AttendanceManager.Instance.OnPopupRequested -= Open;
    }

    private void Open()
    {
        // 출석 상태가 없으면(로그인 화면으로 돌아가는 중) 열지 않는다
        IReadOnlyAttendance attendance = AttendanceManager.Instance.Get();
        if (attendance == null)
            return;

        // 지금 상태를 그린 뒤 보이게 한다
        Draw(attendance);
        _canvas.enabled = true;
    }

    private void Draw(IReadOnlyAttendance attendance)
    {
        // 슬롯 7칸을 다시 그린다
        foreach (UI_AttendanceSlot slot in _slots)
            slot.Draw(attendance);

        // 받을 칸이 있는지에 따라 메시지를 바꾼다(스펙 4.4)
        _messageText.text = attendance.HasClaimable ? ClaimableMessage : NoClaimableMessage;

        // 받을 수 있을 때만 수령 버튼을 켠다
        _claimButton.interactable = _claimUseCase.CanExecute();
    }

    private void OnClaimButtonClicked()
    {
        // 유스케이스로 받는다. 바뀐 모습은 OnAttendanceChanged를 받아 다시 그린다
        if (!_claimUseCase.Execute())
            return;

        // 받았으면 Confetti를 한 번 재생한다. 팝업은 열어 둔다(스펙 4.2)
        if (_confettiRoutine != null)
            StopCoroutine(_confettiRoutine);

        _confettiRoutine = StartCoroutine(PlayConfetti());
    }

    private void OnCloseButtonClicked()
    {
        // 보상을 주지 않고 닫는다
        _canvas.enabled = false;
    }

    private IEnumerator PlayConfetti()
    {
        // Confetti를 켰다가 정한 시간 뒤에 끈다
        _confetti.SetActive(true);
        yield return new WaitForSeconds(_confettiDuration);
        _confetti.SetActive(false);
        _confettiRoutine = null;
    }

    private bool HasRequiredFields()
    {
        // 필수 칸이 모두 채워졌는지 본다
        bool isValid = true;
        if (_canvas == null || _messageText == null || _claimButton == null || _closeButton == null || _confetti == null)
        {
            Debug.LogError($"{name}: Canvas, MessageText, ClaimButton, CloseButton, Confetti 칸을 모두 채워야 합니다.");
            isValid = false;
        }

        // 슬롯은 비어 있지 않은 7칸이어야 한다
        if (_slots == null || _slots.Length != Attendance.DayCount || Array.IndexOf(_slots, null) >= 0)
        {
            Debug.LogError($"{name}: Slots에는 Slot1~Slot{Attendance.DayCount}의 UI_AttendanceSlot {Attendance.DayCount}개를 채워야 합니다.");
            isValid = false;
        }

        return isValid;
    }
}
