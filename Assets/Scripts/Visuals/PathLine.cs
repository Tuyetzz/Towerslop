using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Towerslop.Map;
using Towerslop.Pathfinding;

namespace Towerslop.Visuals
{
    /// <summary>
    /// Debug view of the current enemy route: a dotted line with arrowheads
    /// from the entrance to the exit, rebuilt whenever the routes change.
    /// The whole line is a single mesh, so it costs one draw call.
    /// </summary>
    public sealed class PathLine : MonoBehaviour
    {
        static readonly Color LineColor = new Color(1f, 0.93f, 0.55f); // soft yellow
        const float Height = 0.055f;
        const float DotHalfSize = 0.055f;
        const float ArrowLength = 0.3f;
        const float ArrowBack = 0.18f;
        const float ArrowHalfWidth = 0.14f;
        const int DotsPerCell = 2; // dots between two cell centres

        MapGrid _grid;
        Pathfinder _pathfinder;
        Mesh _mesh;
        readonly List<Vector3> _vertices = new List<Vector3>();
        readonly List<int> _triangles = new List<int>();

        public void Init(MapGrid grid, Pathfinder pathfinder)
        {
            _grid = grid;
            _pathfinder = pathfinder;

            _mesh = new Mesh { name = "PathLine" };
            _mesh.MarkDynamic();

            var go = new GameObject("PathLine");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MatFactory.UnlitFlat(LineColor, doubleSided: true);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            _pathfinder.RoutesChanged += Rebuild;
            Rebuild();
        }

        void OnDestroy()
        {
            if (_pathfinder != null) _pathfinder.RoutesChanged -= Rebuild;
        }

        void Rebuild()
        {
            _vertices.Clear();
            _triangles.Clear();

            var route = _pathfinder.RouteToExit(_grid.EntranceNode);
            for (int i = 0; i < route.Count; i++)
            {
                var current = WorldOf(route[i]);

                if (i < route.Count - 1)
                {
                    var next = WorldOf(route[i + 1]);
                    var direction = new Vector2(next.x - current.x, next.z - current.z);
                    if (direction.sqrMagnitude > 0.0001f)
                    {
                        AddArrow(current, direction.normalized);
                    }

                    for (int d = 1; d <= DotsPerCell; d++)
                    {
                        AddDot(Vector3.Lerp(current, next, d / (DotsPerCell + 1f)));
                    }
                }
                else
                {
                    AddDot(current); // the exit end
                }
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetTriangles(_triangles, 0);
        }

        static Vector3 WorldOf(PathNode node)
            => MapGrid.CellToWorld(node.Cell, MapGrid.LevelY(node.Level) + Height);

        void AddDot(Vector3 centre)
        {
            int start = _vertices.Count;
            _vertices.Add(centre + new Vector3(-DotHalfSize, 0f, -DotHalfSize));
            _vertices.Add(centre + new Vector3(DotHalfSize, 0f, -DotHalfSize));
            _vertices.Add(centre + new Vector3(DotHalfSize, 0f, DotHalfSize));
            _vertices.Add(centre + new Vector3(-DotHalfSize, 0f, DotHalfSize));
            _triangles.Add(start);
            _triangles.Add(start + 1);
            _triangles.Add(start + 2);
            _triangles.Add(start);
            _triangles.Add(start + 2);
            _triangles.Add(start + 3);
        }

        void AddArrow(Vector3 centre, Vector2 direction)
        {
            var side = new Vector2(-direction.y, direction.x);

            var tip = centre + new Vector3(direction.x * ArrowLength, 0f, direction.y * ArrowLength);
            var left = centre + new Vector3(
                -direction.x * ArrowBack + side.x * ArrowHalfWidth, 0f,
                -direction.y * ArrowBack + side.y * ArrowHalfWidth);
            var right = centre + new Vector3(
                -direction.x * ArrowBack - side.x * ArrowHalfWidth, 0f,
                -direction.y * ArrowBack - side.y * ArrowHalfWidth);

            int start = _vertices.Count;
            _vertices.Add(tip);
            _vertices.Add(left);
            _vertices.Add(right);
            _triangles.Add(start);
            _triangles.Add(start + 1);
            _triangles.Add(start + 2);
        }
    }
}
