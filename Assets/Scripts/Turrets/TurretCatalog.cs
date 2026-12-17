using UnityEngine;

namespace Towerslop.Turrets
{
    /// <summary>Static data for one turret type. Numbers live here, behaviour elsewhere.</summary>
    public sealed class TurretInfo
    {
        public readonly string Name;
        public readonly Color Color;
        public readonly int Cost;
        public readonly float Range;

        public TurretInfo(string name, Color color, int cost, float range)
        {
            Name = name;
            Color = color;
            Cost = cost;
            Range = range;
        }
    }

    /// <summary>The four turrets from the plan. Starting guesses, not final balance.</summary>
    public static class TurretCatalog
    {
        public static readonly TurretInfo MachineGun = new TurretInfo(
            "Machine gun", new Color(0.45f, 0.56f, 0.78f), 50, 2.5f);
        public static readonly TurretInfo Freezer = new TurretInfo(
            "Freezer", new Color(0.36f, 0.79f, 0.95f), 70, 2f);
        public static readonly TurretInfo Missile = new TurretInfo(
            "Missile", new Color(0.95f, 0.56f, 0.22f), 120, 3f);
        public static readonly TurretInfo Railgun = new TurretInfo(
            "Railgun", new Color(0.70f, 0.44f, 0.92f), 200, 5f);

        public static readonly TurretInfo[] All = { MachineGun, Freezer, Missile, Railgun };
    }

    /// <summary>A turret built on the map. One fills one square.</summary>
    public sealed class PlacedTurret : MonoBehaviour
    {
        public TurretInfo Info { get; private set; }
        public Vector2Int Cell { get; private set; }

        public void Init(TurretInfo info, Vector2Int cell)
        {
            Info = info;
            Cell = cell;
        }
    }
}
