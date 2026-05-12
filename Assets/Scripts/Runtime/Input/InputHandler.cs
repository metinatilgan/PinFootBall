using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PinFootball.Input
{
    public class InputHandler : MonoBehaviour
    {
        [SerializeField] private Camera gameCamera;

        public event Action<Vector2> OnDragStart;
        public event Action<Vector2> OnDragUpdate;
        public event Action<Vector2> OnDragRelease;

        private bool _pressing;

        private void Awake()
        {
            if (gameCamera == null)
                gameCamera = Camera.main;
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            HandleInputSystem();
#elif UNITY_EDITOR || UNITY_STANDALONE
            HandleMouse();
#else
            HandleTouch();
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private void HandleInputSystem()
        {
            if (Mouse.current != null)
            {
                Vector2 mousePosition = Mouse.current.position.ReadValue();
                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    _pressing = true;
                    OnDragStart?.Invoke(ScreenToWorld(mousePosition));
                }
                else if (Mouse.current.leftButton.isPressed && _pressing)
                {
                    OnDragUpdate?.Invoke(ScreenToWorld(mousePosition));
                }
                else if (Mouse.current.leftButton.wasReleasedThisFrame && _pressing)
                {
                    _pressing = false;
                    OnDragRelease?.Invoke(ScreenToWorld(mousePosition));
                }
            }

            if (Touchscreen.current == null) return;
            var touch = Touchscreen.current.primaryTouch;
            Vector2 touchPosition = touch.position.ReadValue();

            if (touch.press.wasPressedThisFrame)
            {
                _pressing = true;
                OnDragStart?.Invoke(ScreenToWorld(touchPosition));
            }
            else if (touch.press.isPressed && _pressing)
            {
                OnDragUpdate?.Invoke(ScreenToWorld(touchPosition));
            }
            else if (touch.press.wasReleasedThisFrame && _pressing)
            {
                _pressing = false;
                OnDragRelease?.Invoke(ScreenToWorld(touchPosition));
            }
        }
#endif

        private void HandleMouse()
        {
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                _pressing = true;
                OnDragStart?.Invoke(ScreenToWorld(UnityEngine.Input.mousePosition));
            }
            else if (UnityEngine.Input.GetMouseButton(0) && _pressing)
            {
                OnDragUpdate?.Invoke(ScreenToWorld(UnityEngine.Input.mousePosition));
            }
            else if (UnityEngine.Input.GetMouseButtonUp(0) && _pressing)
            {
                _pressing = false;
                OnDragRelease?.Invoke(ScreenToWorld(UnityEngine.Input.mousePosition));
            }
        }

        private void HandleTouch()
        {
            if (UnityEngine.Input.touchCount == 0) return;

            UnityEngine.Touch t = UnityEngine.Input.GetTouch(0);
            Vector2 world = ScreenToWorld(t.position);

            switch (t.phase)
            {
                case UnityEngine.TouchPhase.Began:
                    _pressing = true;
                    OnDragStart?.Invoke(world);
                    break;
                case UnityEngine.TouchPhase.Moved:
                case UnityEngine.TouchPhase.Stationary:
                    if (_pressing) OnDragUpdate?.Invoke(world);
                    break;
                case UnityEngine.TouchPhase.Ended:
                case UnityEngine.TouchPhase.Canceled:
                    if (_pressing)
                    {
                        _pressing = false;
                        OnDragRelease?.Invoke(world);
                    }
                    break;
            }
        }

        private Vector2 ScreenToWorld(Vector3 screenPos)
        {
            return gameCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -gameCamera.transform.position.z));
        }
    }
}
