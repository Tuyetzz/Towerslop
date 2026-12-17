using UnityEngine;
using UnityEngine.Rendering;
using Towerslop.Map;

namespace Towerslop.Visuals
{
    /// <summary>Square outline drawn around one grid cell.</summary>
    public sealed class LineOutline : MonoBehaviour
    {
        LineRenderer _lr;
        const float Half = 0.52f;

        public static LineOutline CreateSquare(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var o = go.AddComponent<LineOutline>();
            o._lr = go.AddComponent<LineRenderer>();
            o._lr.useWorldSpace = false;
            o._lr.loop = true;
            o._lr.positionCount = 4;
            o._lr.widthMultiplier = 0.06f;
            o._lr.sharedMaterial = MatFactory.Line(Color.white);
            o._lr.shadowCastingMode = ShadowCastingMode.Off;
            o._lr.receiveShadows = false;
            o._lr.SetPosition(0, new Vector3(-Half, 0f, -Half));
            o._lr.SetPosition(1, new Vector3(Half, 0f, -Half));
            o._lr.SetPosition(2, new Vector3(Half, 0f, Half));
            o._lr.SetPosition(3, new Vector3(-Half, 0f, Half));
            o.Hide();
            return o;
        }

        public void ShowAt(Vector2Int cell, Color color)
        {
            transform.position = MapGrid.CellToWorld(cell, 0.07f);
            _lr.startColor = color;
            _lr.endColor = color;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }

    /// <summary>Circle showing a turret's range, in grid squares.</summary>
    public sealed class RangeRing : MonoBehaviour
    {
        const int Segments = 72;
        LineRenderer _lr;

        public static RangeRing Create(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var r = go.AddComponent<RangeRing>();
            r._lr = go.AddComponent<LineRenderer>();
            r._lr.useWorldSpace = false;
            r._lr.loop = true;
            r._lr.positionCount = Segments;
            r._lr.widthMultiplier = 0.06f;
            r._lr.sharedMaterial = MatFactory.Line(Color.white);
            r._lr.shadowCastingMode = ShadowCastingMode.Off;
            r._lr.receiveShadows = false;
            r.Hide();
            return r;
        }

        public void Show(Vector2Int cell, float radius, Color color)
        {
            transform.position = MapGrid.CellToWorld(cell, 0.08f);
            _lr.startColor = color;
            _lr.endColor = color;
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * Mathf.PI * 2f / Segments;
                _lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
