using System.Collections.Generic;
using UnityEngine;
using Towerslop.Turrets;

namespace Towerslop.Map
{
    /// <summary>
    /// The board's data: 14 x 8 square grid, who occupies which square,
    /// and where the entrance and exit are. Squares exist on levels so the
    /// map-2 bridge can share one grid position across two heights.
    /// No visuals here.
    /// </summary>
    public sealed class MapGrid
    {
        public const int Width = 14;
        public const int Height = 8;
        public const int LevelCount = 1; // map 2 adds the bridge level

        public static readonly Vector2Int Entrance = new Vector2Int(0, 3);
        public static readonly Vector2Int Exit = new Vector2Int(Width - 1, 4);

        /// <summary>Ramps between levels. Empty on map 1; filled in by map 2.</summary>
        public readonly List<LevelLink> Links = new List<LevelLink>();

        readonly PlacedTurret[,,] _towers = new PlacedTurret[LevelCount, Width, Height];

        public PathNode EntranceNode => new PathNode(Entrance, 0);
        public PathNode ExitNode => new PathNode(Exit, 0);

        public static bool InBounds(Vector2Int cell)
            => cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height;

        public static bool InLevel(int level)
            => level >= 0 && level < LevelCount;

        public static bool IsEntranceOrExit(Vector2Int cell)
            => cell == Entrance || cell == Exit;

        /// <summary>Height of a walkable level. Level 0 is the ground.</summary>
        public static float LevelY(int level) => level * 2f; // bridge deck height, used from map 2 on

        /// <summary>Centre of a cell in world space. One cell is one unit.</summary>
        public static Vector3 CellToWorld(Vector2Int cell, float y = 0f)
            => new Vector3(cell.x - (Width - 1) * 0.5f, y, cell.y - (Height - 1) * 0.5f);

        public static Vector2Int WorldToCell(Vector3 world)
            => new Vector2Int(
                Mathf.RoundToInt(world.x + (Width - 1) * 0.5f),
                Mathf.RoundToInt(world.z + (Height - 1) * 0.5f));

        public PlacedTurret GetTower(Vector2Int cell, int level = 0)
            => InBounds(cell) && InLevel(level) ? _towers[level, cell.x, cell.y] : null;

        public void SetTower(Vector2Int cell, PlacedTurret turret, int level = 0)
        {
            if (InBounds(cell) && InLevel(level)) _towers[level, cell.x, cell.y] = turret;
        }

        /// <summary>Every tower currently on the board. Used by admin tools.</summary>
        public IEnumerable<PlacedTurret> AllTowers()
        {
            for (int level = 0; level < LevelCount; level++)
            {
                for (int x = 0; x < Width; x++)
                {
                    for (int y = 0; y < Height; y++)
                    {
                        var tower = _towers[level, x, y];
                        if (tower != null) yield return tower;
                    }
                }
            }
        }
    }
}
