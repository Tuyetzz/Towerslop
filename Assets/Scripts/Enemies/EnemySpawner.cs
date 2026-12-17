using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Towerslop.Map;
using Towerslop.Pathfinding;
using Towerslop.Visuals;

namespace Towerslop.Enemies
{
    /// <summary>
    /// Spawns and tracks enemies and answers "who is on the map?" for the
    /// placement rules. Kill and escape events carry the enemy so the
    /// economy can pay out or take lives.
    /// </summary>
    public sealed class EnemySpawner : MonoBehaviour
    {
        public event Action<EnemyWalker> EnemyEscaped;
        public event Action<EnemyWalker> EnemyKilled;

        readonly List<EnemyWalker> _alive = new List<EnemyWalker>();
        Pathfinder _pathfinder;
        MapGrid _grid;

        public IReadOnlyList<EnemyWalker> Alive => _alive;

        public void Init(Pathfinder pathfinder, MapGrid grid)
        {
            _pathfinder = pathfinder;
            _grid = grid;
        }

        public void SpawnWalker(float maxHealth, int reward, int livesCost)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Walker";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MatFactory.Opaque(new Color(0.88f, 0.36f, 0.28f));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var walker = go.AddComponent<EnemyWalker>();
            walker.Escaped += HandleEscaped;
            walker.Died += HandleDied;
            _alive.Add(walker);
            walker.Init(_pathfinder, _grid.EntranceNode, maxHealth, reward, livesCost);
        }

        /// <summary>Admin tool: kill every enemy currently on the map.</summary>
        public void KillAll()
        {
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                _alive[i].TakeDamage(float.MaxValue);
            }
        }

        void HandleEscaped(EnemyWalker walker)
        {
            Remove(walker);
            EnemyEscaped?.Invoke(walker);
        }

        void HandleDied(EnemyWalker walker)
        {
            Remove(walker);
            EnemyKilled?.Invoke(walker);
        }

        void Remove(EnemyWalker walker)
        {
            walker.Escaped -= HandleEscaped;
            walker.Died -= HandleDied;
            _alive.Remove(walker);
            Destroy(walker.gameObject);
        }
    }
}
