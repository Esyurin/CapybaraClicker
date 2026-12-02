using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ingame.Click
{
    public class Clicker : MonoBehaviour
    {
        [SerializeField] private double _damage = 1;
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

            if (hitCollider.TryGetComponent(out Capybara.Capybara capybara))
                capybara.Hit(_damage);
        }
    }
}
