using DG.Tweening;
using UnityEngine;

// 손으로 누를 때 메인 카메라를 짧게 흔드는 피드백
public class CameraShakeFeedback : MonoBehaviour, IFeedback
{
    [Header("화면 흔들기 (DOShakePosition)")]
    [SerializeField] private float _shakeDuration = 0.15f;
    [SerializeField] private float _shakeStrength = 0.12f;

    private Transform _cameraTransform;
    private Vector3 _originalPosition;

    private void Awake()
    {
        // 메인 카메라를 한 번 찾아 둔다
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError($"{name}: MainCamera 태그가 붙은 카메라가 없습니다.", this);
            return;
        }

        // 흔들기 전 기준 위치를 저장한다
        _cameraTransform = mainCamera.transform;
        _originalPosition = _cameraTransform.localPosition;
    }

    public void PlayFeedback(ClickInfo clickInfo)
    {
        // 손으로 누른 클릭에만 흔든다
        if (clickInfo.ClickType != ClickType.Manual)
            return;

        // 카메라가 없으면 Awake에서 이미 알렸으므로 넘어간다
        if (_cameraTransform == null)
            return;

        // 이전 흔들기를 끊고 기준 위치에서 다시 시작한다
        _cameraTransform.DOKill();
        _cameraTransform.localPosition = _originalPosition;

        // 2D 화면이므로 z축은 흔들지 않는다
        Vector3 strength = new Vector3(_shakeStrength, _shakeStrength, 0f);
        _cameraTransform.DOShakePosition(_shakeDuration, strength);
    }
}
