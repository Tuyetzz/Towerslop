using System;
using UnityEngine;
using Towerslop.Map;
using Towerslop.Pathfinding;

namespace Towerslop.Enemies
{
    /// <summary>
    /// The Walker: 1.3 squares per second, orthogonal moves only.
    /// Follows the distance field downhill toward the exit and re-chooses
    /// its next square every time it reaches one, so it reroutes when the
    /// player builds. Milestone 4 gives it health so turrets can kill it.
    /// </summary>
    public sealed class EnemyWalker : MonoBehaviour
    {
        public const float Speed = 1.3f; // squares per second
        static readonly Vector3 BaseScale = new Vector3(0.55f, 0.5f, 0.55f);

        /// <summary>The square the enemy stands on (or has just left).</summary>
        public PathNode Node { get; private set; }

        /// <summary>The square being entered right now, if any. Placement rules use this.</summary>
        public PathNode? NextNode { get; private set; }

        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public int Reward { get; private set; }    // money paid on kill
        public int LivesCost { get; private set; } // lives lost on escape
        public bool IsAlive => Health > 0f;
        public int StepsToExit => _pathfinder.DistanceAt(Node);

        public event Action<EnemyWalker> Escaped;
        public event Action<EnemyWalker> Died;

        Pathfinder _pathfinder;
        Vector3 _fromPosition, _toPosition;
        float _progress;

        public void Init(Pathfinder pathfinder, PathNode start, float maxHealth, int reward, int livesCost)
        {
            _pathfinder = pathfinder;
            Node = start;
            NextNode = null;
            MaxHealth = Mathf.Max(1f, maxHealth);
            Health = MaxHealth;
            Reward = reward;
            LivesCost = livesCost;
            transform.position = PositionOf(start);
            transform.localScale = BaseScale;
            ChooseNext();
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive) return;

            Health -= amount;
            if (Health <= 0f)
            {
                Health = 0f;
                Died?.Invoke(this);
                return;
            }

            // shrink as it gets hurt, so damage is visible with cubes only
            transform.localScale = BaseScale * Mathf.Lerp(0.65f, 1f, Health / MaxHealth);
        }

        void Update()
        {
            if (!NextNode.HasValue) return;

            _progress += Speed * Time.deltaTime;
            if (_progress >= 1f)
            {
                transform.position = _toPosition;
                Node = NextNode.Value;
                NextNode = null;
                ChooseNext();
                return;
            }

            transform.position = Vector3.Lerp(_fromPosition, _toPosition, _progress);
        }

        void ChooseNext()
        {
            var next = _pathfinder.Next(Node);
            if (next.HasValue)
            {
                NextNode = next;
                _fromPosition = PositionOf(Node);
                _toPosition = PositionOf(next.Value);
                _progress = 0f;
                return;
            }

            // No lower-distance square: either standing on the exit (escaped)
            // or unreachable, which the placement rules make impossible.
            if (_pathfinder.DistanceAt(Node) == 0) Escaped?.Invoke(this);
        }

        static Vector3 PositionOf(PathNode node)
            => MapGrid.CellToWorld(node.Cell, MapGrid.LevelY(node.Level) + 0.29f);
    }
}
