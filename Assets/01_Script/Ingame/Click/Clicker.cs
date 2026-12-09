using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 누름 위치에 UI가 없을 때만 카피바라를 찾아, 피버 배수를 반영한 ClickInfo를 Hit에 넘기고 피버에 타격을 등록하는 입력 클래스
public class Clicker : MonoBehaviour
{
    private Camera _mainCamera;
    private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>();

    private void Awake()
    {
        _mainCamera = Camera.main;
    }

    private void Update()
    {
        Pointer pointer = Pointer.current;

        // 포인터가 없거나 이번 프레임에 누르지 않았으면 돌아간다
        if (pointer == null || !pointer.press.wasPressedThisFrame)
            return;

        // 누른 화면 좌표를 읽는다
        Vector2 screenPosition = pointer.position.ReadValue();

        // 누른 위치에 UI가 있으면 카피바라를 검사하지 않고 돌아간다
        if (IsPointerOverUi(screenPosition))
            return;

        // 월드 좌표로 바꿔 그 위치의 콜라이더를 찾는다
        Vector2 worldPosition = _mainCamera.ScreenToWorldPoint(screenPosition);
        Collider2D hitCollider = Physics2D.OverlapPoint(worldPosition);

        // 콜라이더가 없거나 카피바라가 아니면 돌아간다
        if (hitCollider == null)
            return;

        if (!hitCollider.TryGetComponent(out Capybara capybara))
            return;

        // 타격 전에 피버 배수를 읽어 대미지를 구한다. 게이지를 채운 타격은 아직 1배다(ADR-001)
        double damage = UpgradeManager.Instance.ClickPower * FeverManager.Instance.Multiplier;

        // 대미지, 누른 월드 좌표, 수동 클릭으로 ClickInfo를 만들어 카피바라를 때린다
        ClickInfo clickInfo = new ClickInfo(damage, worldPosition, ClickType.Manual);
        capybara.Hit(clickInfo);

        // 타격 뒤에 피버에 수동 타격 1회를 등록한다
        FeverManager.Instance.RegisterManualHit();
    }

    private bool IsPointerOverUi(Vector2 screenPosition)
    {
        EventSystem eventSystem = EventSystem.current;

        // EventSystem이 없으면 UI가 없는 것으로 본다
        if (eventSystem == null)
            return false;

        // 누른 화면 좌표로 이번 프레임의 UI 레이캐스트를 직접 돌린다
        PointerEventData eventData = new PointerEventData(eventSystem) { position = screenPosition };
        _uiRaycastResults.Clear();
        eventSystem.RaycastAll(eventData, _uiRaycastResults);

        // 결과가 하나라도 있으면 UI 위 누름이다
        return _uiRaycastResults.Count > 0;
    }
}
