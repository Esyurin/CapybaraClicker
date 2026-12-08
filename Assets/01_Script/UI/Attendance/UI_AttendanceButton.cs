using UnityEngine;
using UnityEngine.UI;

// HUD의 출석 버튼. 누르면 받을 칸이 있든 없든 출석 팝업을 연다
public class UI_AttendanceButton : MonoBehaviour
{
    [SerializeField] private Button _button;

    private void Start()
    {
        // 버튼 칸이 비었으면 오류를 남기고 연결하지 않는다
        if (_button == null)
        {
            Debug.LogError($"{name}: Button 칸을 채워야 합니다.");
            return;
        }

        // 누르면 OnButtonClicked가 불리게 한다
        _button.onClick.AddListener(OnButtonClicked);
    }

    private void OnButtonClicked()
    {
        // 매니저에 팝업을 요청한다. 팝업은 OnPopupRequested를 받아 연다
        AttendanceManager.Instance.RequestPopup();
    }
}
