using Towerslop.Map;

namespace Towerslop.Pathfinding
{
    /// <summary>
    /// Distance-to-exit result for a hypothetical placement. Used only to
    /// answer "would this block the route or trap an enemy?" without
    /// touching the live routes.
    /// </summary>
    public sealed class DistanceField
    {
        readonly int[] _distances;
        readonly int _width, _height;

        public DistanceField(int[] distances, int width, int height)
        {
            _distances = distances;
            _width = width;
            _height = height;
        }

        public int DistanceAt(PathNode node)
        {
            if (!MapGrid.InBounds(node.Cell) || !MapGrid.InLevel(node.Level)) return Pathfinder.Unreachable;
            return _distances[node.Level * _width * _height + node.Cell.y * _width + node.Cell.x];
        }
    }
}
