using UnityEngine;
using UnityEngine.Rendering;
using Towerslop.Enemies;
using Towerslop.Visuals;

namespace Towerslop.Turrets
{
    /// <summary>
    /// Turret combat. Default target: the enemy closest to the exit that is
    /// inside range. Fires at the type's rate and shows a short tracer line.
    /// Milestone 4 only needs the machine gun; other types reuse this once
    /// milestone 5 adds their extras (slow, splash, ...).
    /// </summary>
    public sealed class TurretBehaviour : MonoBehaviour
    {
        const float TracerSeconds = 0.06f;

        TurretInfo _info;
        EnemySpawner _spawner;
        LineRenderer _tracer;
        float _cooldown;
        float _tracerHideAt = -1f;

        public void Init(TurretInfo info, EnemySpawner spawner)
        {
            _info = info;
            _spawner = spawner;

            var tracerGo = new GameObject("Tracer");
            tracerGo.transform.SetParent(transform, false);
            _tracer = tracerGo.AddComponent<LineRenderer>();
            _tracer.useWorldSpace = true;
            _tracer.positionCount = 2;
            _tracer.widthMultiplier = 0.045f;
            _tracer.sharedMaterial = MatFactory.Line(Color.white);
            _tracer.shadowCastingMode = ShadowCastingMode.Off;
            _tracer.receiveShadows = false;
            _tracer.enabled = false;
        }

        void Update()
        {
            if (_tracerHideAt >= 0f && Time.time >= _tracerHideAt)
            {
                _tracer.enabled = false;
                _tracerHideAt = -1f;
            }

            _cooldown -= Time.deltaTime;
            if (_cooldown > 0f) return;

            var target = FindTarget();
            if (target == null) return; // keep the cooldown at zero, ready for the next enemy

            Fire(target);
            _cooldown = _info.SecondsPerShot;
        }

        EnemyWalker FindTarget()
        {
            EnemyWalker best = null;
            int bestSteps = int.MaxValue;

            var origin = transform.position;
            float rangeSquared = _info.Range * _info.Range;
            var alive = _spawner.Alive;

            for (int i = 0; i < alive.Count; i++)
            {
                var enemy = alive[i];
                if (!enemy.IsAlive) continue;

                var position = enemy.transform.position;
                float dx = position.x - origin.x;
                float dz = position.z - origin.z;
                if (dx * dx + dz * dz > rangeSquared) continue;

                int steps = enemy.StepsToExit;
                if (steps < bestSteps)
                {
                    bestSteps = steps;
                    best = enemy;
                }
            }

            return best;
        }

        void Fire(EnemyWalker target)
        {
            target.TakeDamage(_info.Damage);

            var from = transform.position + Vector3.up * 0.45f;
            var to = target.transform.position + Vector3.up * 0.15f;
            _tracer.SetPosition(0, from);
            _tracer.SetPosition(1, to);
            _tracer.startColor = new Color(1f, 0.95f, 0.6f, 1f);
            _tracer.endColor = new Color(1f, 0.9f, 0.5f, 0.35f);
            _tracer.enabled = true;
            _tracerHideAt = Time.time + TracerSeconds;
        }
    }
}
