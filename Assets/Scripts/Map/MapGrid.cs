using UnityEngine;
using Towerslop.Turrets;

namespace Towerslop.Map
{
    /// <summary>
    /// The board's data: 14 x 8 square grid, who occupies which square,
    /// and where the entrance and exit are. No visuals here.
    /// </summary>
    public sealed class MapGrid
    {
        public const int Width = 14;
        public const int Height = 8;

        public static readonly Vector2Int Entrance = new Vector2Int(0, 3);
        public static readonly Vector2Int Exit = new Vector2Int(Width - 1, 4);

        readonly PlacedTurret[,] _towers = new PlacedTurret[Width, Height];

        public static bool InBounds(Vector2Int cell)
            => cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height;

        public static bool IsEntranceOrExit(Vector2Int cell)
            => cell == Entrance || cell == Exit;

        /// <summary>Centre of a cell in world space. One cell is one unit.</summary>
        public static Vector3 CellToWorld(Vector2Int cell, float y = 0f)
            => new Vector3(cell.x - (Width - 1) * 0.5f, y, cell.y - (Height - 1) * 0.5f);

        public static Vector2Int WorldToCell(Vector3 world)
            => new Vector2Int(
                Mathf.RoundToInt(world.x + (Width - 1) * 0.5f),
                Mathf.RoundToInt(world.z + (Height - 1) * 0.5f));

        public PlacedTurret GetTower(Vector2Int cell)
            => InBounds(cell) ? _towers[cell.x, cell.y] : null;

        public void SetTower(Vector2Int cell, PlacedTurret turret)
        {
            if (InBounds(cell)) _towers[cell.x, cell.y] = turret;
        }
    }
}
