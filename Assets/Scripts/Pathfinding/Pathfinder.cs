using System;
using System.Collections.Generic;
using Towerslop.Map;
using UnityEngine;

namespace Towerslop.Pathfinding
{
    /// <summary>
    /// The route from every square to the exit, recalculated only when a
    /// turret is built or sold (per the performance plan). Works on
    /// (cell, level) nodes plus level links, so the map-2 bridge slots in
    /// without changing this code.
    /// </summary>
    public sealed class Pathfinder
    {
        public const int Unreachable = int.MaxValue;

        /// <summary>Raised after the routes have been recalculated.</summary>
        public event Action RoutesChanged;

        static readonly Vector2Int[] Directions =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1),
        };

        readonly MapGrid _grid;
        readonly int _width, _height;
        readonly int[] _distances;

        public Pathfinder(MapGrid grid)
        {
            _grid = grid;
            _width = MapGrid.Width;
            _height = MapGrid.Height;
            _distances = new int[_width * _height * MapGrid.LevelCount];
            Recompute();
        }

        /// <summary>Rebuild the live routes. Call after a turret is built or sold.</summary>
        public void Recompute()
        {
            ComputeInto(_distances, null);
            RoutesChanged?.Invoke();
        }

        /// <summary>
        /// The squares an enemy starting here walks, in order, ending at the
        /// exit. Used for the debug route line.
        /// </summary>
        public List<PathNode> RouteToExit(PathNode start)
        {
            var route = new List<PathNode> { start };
            var node = start;
            for (int guard = 0; guard < 256; guard++)
            {
                var next = Next(node);
                if (!next.HasValue) break;
                route.Add(next.Value);
                node = next.Value;
                if (DistanceAt(node) == 0) break;
            }
            return route;
        }

        /// <summary>
        /// Distance field as if one more cell were blocked, for placement
        /// checks. Does not touch the live routes.
        /// </summary>
        public DistanceField TrialBlock(Vector2Int cell, int level)
        {
            var buffer = new int[_distances.Length];
            ComputeInto(buffer, new PathNode(cell, level));
            return new DistanceField(buffer, _width, _height);
        }

        public int DistanceAt(PathNode node)
        {
            if (!IsValid(node)) return Unreachable;
            return _distances[Index(node)];
        }

        /// <summary>Next node to walk to, or null at the exit / when unreachable.</summary>
        public PathNode? Next(PathNode from)
        {
            int current = DistanceAt(from);
            if (current <= 0 || current == Unreachable) return null;

            PathNode? best = null;
            int bestDistance = current;

            for (int i = 0; i < Directions.Length; i++)
            {
                var neighbor = new PathNode(from.Cell + Directions[i], from.Level);
                int distance = DistanceAt(neighbor);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = neighbor;
                }
            }

            var links = _grid.Links;
            for (int i = 0; i < links.Count; i++)
            {
                PathNode linked;
                if (links[i].A == from) linked = links[i].B;
                else if (links[i].B == from) linked = links[i].A;
                else continue;

                int distance = DistanceAt(linked);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = linked;
                }
            }

            return best;
        }

        void ComputeInto(int[] buffer, PathNode? extraBlock)
        {
            for (int i = 0; i < buffer.Length; i++) buffer[i] = Unreachable;

            var start = _grid.ExitNode;
            if (IsBlocked(start, extraBlock)) return;

            var queue = new Queue<PathNode>();
            buffer[Index(start)] = 0;
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                int distance = buffer[Index(node)] + 1;

                for (int i = 0; i < Directions.Length; i++)
                {
                    var neighbor = new PathNode(node.Cell + Directions[i], node.Level);
                    Visit(neighbor, extraBlock, distance, buffer, queue);
                }

                var links = _grid.Links;
                for (int i = 0; i < links.Count; i++)
                {
                    PathNode linked;
                    if (links[i].A == node) linked = links[i].B;
                    else if (links[i].B == node) linked = links[i].A;
                    else continue;

                    Visit(linked, extraBlock, distance, buffer, queue);
                }
            }
        }

        void Visit(PathNode node, PathNode? extraBlock, int distance, int[] buffer, Queue<PathNode> queue)
        {
            if (IsBlocked(node, extraBlock)) return;
            int index = Index(node);
            if (buffer[index] != Unreachable) return;
            buffer[index] = distance;
            queue.Enqueue(node);
        }

        bool IsBlocked(PathNode node, PathNode? extraBlock)
        {
            if (!IsValid(node)) return true;
            if (extraBlock.HasValue && extraBlock.Value == node) return true;
            return _grid.GetTower(node.Cell, node.Level) != null;
        }

        static bool IsValid(PathNode node)
            => MapGrid.InBounds(node.Cell) && MapGrid.InLevel(node.Level);

        static int Index(PathNode node)
            => node.Level * MapGrid.Width * MapGrid.Height + node.Cell.y * MapGrid.Width + node.Cell.x;
    }
}
