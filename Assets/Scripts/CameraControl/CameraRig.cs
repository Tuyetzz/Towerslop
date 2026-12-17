using UnityEngine;
using Towerslop.Map;

namespace Towerslop.CameraControl
{
    /// <summary>
    /// Fixed tilted top-down camera. Drag pans, pinch (or mouse wheel) zooms.
    /// Never rotates. Frames the whole grid on start-up.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public const float Pitch = 58f;

        Camera _cam;
        Vector3 _pivot;
        float _distance, _fitDistance, _minDistance, _maxDistance;
        float _panHalfX, _panHalfZ;
        int _lastWidth, _lastHeight;

        public void Init(Camera cam)
        {
            _cam = cam;
            _cam.fieldOfView = 46f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.53f, 0.76f, 0.92f);

            _panHalfX = (MapGrid.Width - 1) * 0.5f;
            _panHalfZ = (MapGrid.Height - 1) * 0.5f;

            RecomputeFit();
            _distance = _fitDistance;

            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            Apply();
        }

        void Update()
        {
            if (Screen.width == _lastWidth && Screen.height == _lastHeight) return;
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            RecomputeFit();
            _distance = Mathf.Clamp(_distance, _minDistance, _maxDistance);
            Apply();
        }

        /// <summary>Drag so the ground under the finger stays under the finger.</summary>
        public void OnDrag(Vector2 previousScreen, Vector2 screen)
        {
            if (!TryGroundPoint(previousScreen, out var previous) ||
                !TryGroundPoint(screen, out var current)) return;

            var delta = previous - current;
            delta.y = 0f;
            _pivot += delta;
            _pivot.x = Mathf.Clamp(_pivot.x, -_panHalfX, _panHalfX);
            _pivot.z = Mathf.Clamp(_pivot.z, -_panHalfZ, _panHalfZ);
            Apply();
        }

        /// <summary>Factor above 1 zooms in, below 1 zooms out.</summary>
        public void OnPinch(float factor)
        {
            if (factor <= 0.01f) return;
            SetDistance(_distance / factor);
        }

        /// <summary>Mouse wheel: one notch is one unit, positive zooms in.</summary>
        public void OnScroll(float wheel)
        {
            float step = Mathf.Clamp(wheel, -3f, 3f);
            SetDistance(_distance * Mathf.Pow(0.9f, step));
        }

        void SetDistance(float distance)
        {
            _distance = Mathf.Clamp(distance, _minDistance, _maxDistance);
            Apply();
        }

        void RecomputeFit()
        {
            float low = 6f, high = 160f;
            for (int i = 0; i < 40; i++)
            {
                float mid = (low + high) * 0.5f;
                if (FitsFrom(mid)) high = mid;
                else low = mid;
            }

            _fitDistance = high;
            _minDistance = _fitDistance * 0.42f;
            _maxDistance = _fitDistance * 1.45f;
        }

        bool FitsFrom(float distance)
        {
            var rotation = Quaternion.Euler(Pitch, 0f, 0f);
            _cam.transform.SetPositionAndRotation(_pivot + rotation * (Vector3.back * distance), rotation);

            float halfX = (MapGrid.Width - 1) * 0.5f + 1f;
            float halfZ = (MapGrid.Height - 1) * 0.5f + 1f;

            Vector3[] corners =
            {
                new Vector3(-halfX, 0f, -halfZ),
                new Vector3(halfX, 0f, -halfZ),
                new Vector3(-halfX, 0f, halfZ),
                new Vector3(halfX, 0f, halfZ),
            };

            foreach (var corner in corners)
            {
                var viewport = _cam.WorldToViewportPoint(corner);
                if (viewport.z <= 0f) return false;
                if (viewport.x < 0.03f || viewport.x > 0.97f) return false;
                if (viewport.y < 0.18f || viewport.y > 0.94f) return false; // keep clear of the bottom bar
            }
            return true;
        }

        void Apply()
        {
            var rotation = Quaternion.Euler(Pitch, 0f, 0f);
            _cam.transform.SetPositionAndRotation(_pivot + rotation * (Vector3.back * _distance), rotation);
        }

        bool TryGroundPoint(Vector2 screenPosition, out Vector3 point)
        {
            var ray = _cam.ScreenPointToRay(screenPosition);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (ground.Raycast(ray, out float enter))
            {
                point = ray.GetPoint(enter);
                return true;
            }
            point = default;
            return false;
        }
    }
}
