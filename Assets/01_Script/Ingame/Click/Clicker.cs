using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Clicker : MonoBehaviour
{
    private Camera _mainCamera;

    private void Awake()
    {
        _mainCamera = Camera.main;
    }

    private void Update()
    {
        Pointer pointer = Pointer.current;

        if (pointer == null || !pointer.press.wasPressedThisFrame)
            return;

        Vector2 screenPosition = pointer.position.ReadValue();
        Vector2 worldPosition = _mainCamera.ScreenToWorldPoint(screenPosition);
        Collider2D hitCollider = Physics2D.OverlapPoint(worldPosition);

        if (hitCollider == null)
            return;

        if (!hitCollider.TryGetComponent(out Capybara capybara))
            return;

        // 클릭 파워, 누른 월드 좌표, 수동 클릭으로 ClickInfo를 만든다
        ClickInfo clickInfo = new ClickInfo(UpgradeManager.Instance.ClickPower, worldPosition, ClickType.Manual);
        capybara.Hit(clickInfo);
    }
}
