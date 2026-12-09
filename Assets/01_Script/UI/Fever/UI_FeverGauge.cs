using UnityEngine;
using UnityEngine.UI;

// 피버 게이지 바와 피버 중 표시를 그리고, 피버 상태가 바뀔 때만 다시 그리는 UI
public class UI_FeverGauge : MonoBehaviour
{
    [SerializeField] private Image _fillImage;
    [SerializeField] private GameObject _feverIndicator;

    private void Start()
    {
        // 피버 상태가 바뀌면 알림을 받고, 처음 상태를 한 번 그린다
        FeverManager.Instance.OnFeverChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        // 매니저가 먼저 사라졌으면 넘어간다
        if (FeverManager.Instance == null)
            return;

        // 알림 구독을 끊는다
        FeverManager.Instance.OnFeverChanged -= Refresh;
    }

    private void Refresh()
    {
        // 게이지 비율만큼 바를 채운다
        _fillImage.fillAmount = FeverManager.Instance.GaugeRatio;

        // 피버 중일 때만 피버 표시를 켠다
        _feverIndicator.SetActive(FeverManager.Instance.IsFeverActive);
    }
}
