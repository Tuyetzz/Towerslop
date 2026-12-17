using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Towerslop.Input
{
    /// <summary>
    /// Touch/mouse gestures from the new Input System: tap, drag, pinch, wheel.
    /// Knows nothing about the game; raises plain events.
    /// </summary>
    public sealed class TouchInput : MonoBehaviour
    {
        /// <summary>Set by the bootstrap so taps on the HUD never reach the map.</summary>
        public Func<Vector2, bool> IsOverUi = _ => false;

        public event Action<Vector2, bool> Tap;              // screenPos, overUi
        public event Action<Vector2, bool> Hover;            // screenPos, overUi (mouse only)
        public event Action<Vector2, Vector2> Drag;          // previous screenPos, current screenPos
        public event Action<float> Pinch;                    // zoom factor this frame (>1 zooms in)
        public event Action<float> Scroll;                   // wheel notches, positive zooms in

        bool _pressed, _dragged, _pinched, _pressOverUi;
        Vector2 _pressPos, _lastPos;
        float _dragThreshold;
        bool _pinchActive;
        float _lastPinchDistance;
        Vector2 _lastMousePos;
        bool _hasMousePos;

        void Awake()
        {
            _dragThreshold = Mathf.Max(28f, Screen.height * 0.035f);
        }

        void Update()
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                HandleTouches(touchscreen);
                return;
            }

            var mouse = Mouse.current;
            if (mouse != null) HandleMouse(mouse);
        }

        void HandleMouse(Mouse mouse)
        {
            var pos = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame)
            {
                _pressed = true;
                _pressPos = pos;
                _lastPos = pos;
                _dragged = false;
                _pinched = false;
                _pressOverUi = IsOverUi(pos);
            }
            else if (_pressed && mouse.leftButton.isPressed)
            {
                if (!_dragged && (pos - _pressPos).sqrMagnitude > _dragThreshold * _dragThreshold)
                {
                    _dragged = true;
                }

                if (_dragged && !_pressOverUi)
                {
                    Drag?.Invoke(_lastPos, pos);
                    _lastPos = pos;
                }
            }
            else if (_pressed && mouse.leftButton.wasReleasedThisFrame)
            {
                if (!_dragged && !_pressOverUi) Tap?.Invoke(pos, false);
                _pressed = false;
            }

            if (!_hasMousePos || pos != _lastMousePos)
            {
                _hasMousePos = true;
                _lastMousePos = pos;
                Hover?.Invoke(pos, IsOverUi(pos));
            }

            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) Scroll?.Invoke(wheel);
        }

        void HandleTouches(Touchscreen touchscreen)
        {
            var touches = touchscreen.touches;
            int pressedCount = 0;
            Vector2 first = default, second = default;
            for (int i = 0; i < touches.Count; i++)
            {
                if (!touches[i].press.isPressed) continue;
                if (pressedCount == 0) first = touches[i].position.ReadValue();
                else if (pressedCount == 1) second = touches[i].position.ReadValue();
                pressedCount++;
            }

            if (pressedCount >= 2)
            {
                // Pinch takes over; it cancels any tap or drag in progress.
                float distance = (first - second).magnitude;
                if (!_pinchActive)
                {
                    _pinchActive = true;
                    _pinched = true;
                    _dragged = false;
                    _lastPinchDistance = Mathf.Max(distance, 0.01f);
                }
                else if (Mathf.Abs(distance - _lastPinchDistance) > 0.5f)
                {
                    float factor = distance / Mathf.Max(_lastPinchDistance, 0.01f);
                    if (Mathf.Abs(factor - 1f) > 0.002f) Pinch?.Invoke(factor);
                    _lastPinchDistance = distance;
                }
                return;
            }

            _pinchActive = false;

            var touch = touchscreen.primaryTouch;
            if (touch.press.wasPressedThisFrame)
            {
                var pos = touch.position.ReadValue();
                _pressed = true;
                _pressPos = pos;
                _lastPos = pos;
                _dragged = false;
                _pinched = false;
                _pressOverUi = IsOverUi(pos);
            }
            else if (_pressed && touch.press.isPressed)
            {
                var pos = touch.position.ReadValue();
                if (!_dragged && (pos - _pressPos).sqrMagnitude > _dragThreshold * _dragThreshold)
                {
                    _dragged = true;
                }

                if (_dragged && !_pressOverUi) Drag?.Invoke(_lastPos, pos);
                _lastPos = pos;
            }
            else if (_pressed && !touch.press.isPressed)
            {
                if (!_dragged && !_pinched && !_pressOverUi) Tap?.Invoke(_lastPos, false);
                _pressed = false;
            }
        }
    }
}
