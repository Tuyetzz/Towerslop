using System;
using UnityEngine;

namespace Towerslop.Map
{
    /// <summary>
    /// A square together with the level it is on. Pathfinding, enemies and
    /// placement rules all work with these, so the map-2 bridge can join the
    /// path later without changing the routing code.
    /// </summary>
    public struct PathNode : IEquatable<PathNode>
    {
        public readonly Vector2Int Cell;
        public readonly int Level;

        public PathNode(Vector2Int cell, int level)
        {
            Cell = cell;
            Level = level;
        }

        public bool Equals(PathNode other) => Cell == other.Cell && Level == other.Level;
        public override bool Equals(object obj) => obj is PathNode other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Cell, Level);
        public static bool operator ==(PathNode left, PathNode right) => left.Equals(right);
        public static bool operator !=(PathNode left, PathNode right) => !left.Equals(right);
        public override string ToString() => "(" + Cell.x + "," + Cell.y + ") L" + Level;
    }
}
