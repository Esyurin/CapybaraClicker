using UnityEngine;
using UnityEngine.UI;

// 출석 보상을 받지 못했을 때 HUD 출석 버튼을 누르면 뜨는 안내 창
public class UI_AttendanceNotice : MonoBehaviour
{
    [SerializeField] private Canvas _canvas;
    [SerializeField] private Button _closeButton;

    private void Awake()
    {
        // 닫힌 상태로 시작한다. 루트는 켜 둔 채 Canvas만 꺼서 구독을 유지한다
        _canvas.enabled = false;

        // 닫기 버튼에 닫기 처리를 건다
        _closeButton.onClick.AddListener(OnCloseButtonClicked);

        // 매니저의 실패 안내 요청을 구독한다. 매니저는 실행 순서 -100이라 이미 있다
        AttendanceManager.Instance.OnUnavailableNoticeRequested += Open;
    }

    private void OnDestroy()
    {
        // 매니저가 먼저 사라졌으면 넘어간다
        if (AttendanceManager.Instance == null)
            return;

        // 알림 구독을 끊는다
        AttendanceManager.Instance.OnUnavailableNoticeRequested -= Open;
    }

    private void Open()
    {
        // 안내 창을 보이게 한다. 이미 열려 있으면 그대로다
        _canvas.enabled = true;
    }

    private void OnCloseButtonClicked()
    {
        // 안내 창을 닫는다
        _canvas.enabled = false;
    }
}
