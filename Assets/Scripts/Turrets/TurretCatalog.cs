using UnityEngine;

namespace Towerslop.Turrets
{
    /// <summary>Static data for one turret type. Numbers live here, behaviour elsewhere.</summary>
    public sealed class TurretInfo
    {
        public readonly string Name;
        public readonly Color Color;
        public readonly int Cost;
        public readonly float Damage;
        public readonly float SecondsPerShot;
        public readonly float Range;

        public TurretInfo(string name, Color color, int cost, float damage, float secondsPerShot, float range)
        {
            Name = name;
            Color = color;
            Cost = cost;
            Damage = damage;
            SecondsPerShot = secondsPerShot;
            Range = range;
        }
    }

    /// <summary>The four turrets from the plan. Starting guesses, not final balance.</summary>
    public static class TurretCatalog
    {
        public static readonly TurretInfo MachineGun = new TurretInfo(
            "Machine gun", new Color(0.45f, 0.56f, 0.78f), 50, 5f, 0.25f, 2.5f);
        public static readonly TurretInfo Freezer = new TurretInfo(
            "Freezer", new Color(0.36f, 0.79f, 0.95f), 70, 2f, 0.8f, 2f);
        public static readonly TurretInfo Missile = new TurretInfo(
            "Missile", new Color(0.95f, 0.56f, 0.22f), 120, 30f, 1.5f, 3f);
        public static readonly TurretInfo Railgun = new TurretInfo(
            "Railgun", new Color(0.70f, 0.44f, 0.92f), 200, 120f, 2.5f, 5f);

        public static readonly TurretInfo[] All = { MachineGun, Freezer, Missile, Railgun };

        /// <summary>
        /// What the player may build right now. Milestone 4 tests the machine
        /// gun only; milestone 5 opens the rest once they have behaviour.
        /// </summary>
        public static readonly TurretInfo[] Buildable = { MachineGun };
    }

    /// <summary>A turret built on the map. One fills one square.</summary>
    public sealed class PlacedTurret : MonoBehaviour
    {
        public TurretInfo Info { get; private set; }
        public Vector2Int Cell { get; private set; }
        public int Level { get; private set; }

        public void Init(TurretInfo info, Vector2Int cell, int level = 0)
        {
            Info = info;
            Cell = cell;
            Level = level;
        }
    }
}
