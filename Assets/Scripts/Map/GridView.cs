using UnityEngine;
using UnityEngine.Rendering;
using Towerslop.Visuals;

namespace Towerslop.Map
{
    /// <summary>Builds and owns the board visuals: ground, tiles, cell highlights.</summary>
    public sealed class GridView : MonoBehaviour
    {
        LineOutline _pendingHighlight;
        LineOutline _selectedHighlight;

        public void Build(MapGrid grid)
        {
            var root = new GameObject("Board").transform;
            root.SetParent(transform, false);

            CreateBox(root, "Ground",
                new Vector3(MapGrid.Width + 4f, 0.3f, MapGrid.Height + 4f),
                new Vector3(0f, -0.16f, 0f),
                new Color(0.30f, 0.47f, 0.26f));

            var tilesRoot = new GameObject("Tiles").transform;
            tilesRoot.SetParent(root, false);

            var lightTile = new Color(0.66f, 0.80f, 0.52f);
            var darkTile = new Color(0.60f, 0.75f, 0.47f);
            var entranceTile = new Color(0.30f, 0.78f, 0.36f);
            var exitTile = new Color(0.85f, 0.29f, 0.26f);

            for (int x = 0; x < MapGrid.Width; x++)
            {
                for (int y = 0; y < MapGrid.Height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    var color = ((x + y) & 1) == 0 ? lightTile : darkTile;
                    if (cell == MapGrid.Entrance) color = entranceTile;
                    if (cell == MapGrid.Exit) color = exitTile;

                    CreateBox(tilesRoot, "Tile " + x + "," + y,
                        new Vector3(0.96f, 0.08f, 0.96f),
                        MapGrid.CellToWorld(cell),
                        color);
                }
            }

            _pendingHighlight = LineOutline.CreateSquare(transform, "PendingHighlight");
            _selectedHighlight = LineOutline.CreateSquare(transform, "SelectedHighlight");
        }

        public void ShowPending(Vector2Int cell) => _pendingHighlight.ShowAt(cell, new Color(0.30f, 1f, 0.45f));
        public void HidePending() => _pendingHighlight.Hide();

        public void ShowSelected(Vector2Int cell) => _selectedHighlight.ShowAt(cell, new Color(1f, 0.88f, 0.25f));
        public void HideSelected() => _selectedHighlight.Hide();

        static GameObject CreateBox(Transform parent, string name, Vector3 scale, Vector3 position, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            go.transform.position = position;

            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = MatFactory.Opaque(color);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }
    }
}
