using UnityEngine;
using UnityEngine.Rendering;
using Towerslop.Core;
using Towerslop.Enemies;
using Towerslop.Map;
using Towerslop.Pathfinding;
using Towerslop.Turrets;
using Towerslop.UI;
using Towerslop.Visuals;

namespace Towerslop.Building
{
    /// <summary>
    /// Placement rules and player actions: build, select, delete.
    /// Tap a turret button, tap a square to preview, tap again to build.
    /// Tap a placed turret to select it and show its Delete button.
    /// </summary>
    public sealed class BuildController : MonoBehaviour
    {
        const string IdleHint = "Pick a turret below. Tap a tower to select it.";
        const string BuildHint = "Tap a square to preview, tap again to build.";

        MapGrid _grid;
        GridView _view;
        GameHud _hud;
        Camera _cam;
        Pathfinder _pathfinder;
        EnemySpawner _spawner;
        Economy _economy;
        Transform _towerRoot;

        RangeRing _pendingRing;
        RangeRing _selectedRing;
        GameObject _ghost;
        Material _ghostMaterial;

        TurretInfo _buildType;
        Vector2Int? _pending;
        PlacedTurret _selected;

        public void Init(MapGrid grid, GridView view, GameHud hud, Camera cam, Pathfinder pathfinder, EnemySpawner spawner, Economy economy)
        {
            _grid = grid;
            _view = view;
            _hud = hud;
            _cam = cam;
            _pathfinder = pathfinder;
            _spawner = spawner;
            _economy = economy;

            _towerRoot = new GameObject("Towers").transform;

            _pendingRing = RangeRing.Create(transform, "PendingRange");
            _selectedRing = RangeRing.Create(transform, "SelectedRange");

            _ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ghost.name = "Ghost";
            Destroy(_ghost.GetComponent<Collider>());
            _ghost.transform.SetParent(transform, false);
            _ghost.transform.localScale = new Vector3(0.86f, 0.1f, 0.86f);
            _ghostMaterial = MatFactory.NewOpaque(Color.white);
            var renderer = _ghost.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _ghostMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _ghost.SetActive(false);

            _hud.SetHint(IdleHint);
        }

        // --- Input ---------------------------------------------------------

        public void OnTap(Vector2 screenPosition, bool overUi)
        {
            if (overUi) return;
            if (!TryGetCell(screenPosition, out var cell)) return;

            var tower = _grid.GetTower(cell);

            if (_buildType != null)
            {
                if (tower != null)
                {
                    // Tapping a built tower while placing switches to selecting it.
                    CancelBuild();
                    Select(tower);
                    return;
                }

                if (!CanPlace(cell, out var reason))
                {
                    _hud.ShowMessage(reason);
                    if (_pending == cell) ClearPending();
                    return;
                }

                if (_pending == cell) Place(cell);
                else SetPending(cell);
            }
            else
            {
                if (tower != null) Select(tower);
                else Deselect();
            }
        }

        public void OnHover(Vector2 screenPosition, bool overUi)
        {
            if (_buildType == null || !_pending.HasValue || overUi) return;
            if (!TryGetCell(screenPosition, out var cell)) return;
            if (cell == _pending.Value) return;
            if (!CanPlace(cell, out _)) return;
            SetPending(cell);
        }

        // --- Build mode ----------------------------------------------------

        public void ToggleBuildType(TurretInfo info)
        {
            if (_buildType == info)
            {
                CancelBuild();
                return;
            }

            Deselect();
            ClearPending();
            _buildType = info;
            SetGhostColor(info.Color);
            _hud.SetBuildMode(info);
            _hud.SetHint(BuildHint);
        }

        public void CancelBuild()
        {
            if (_buildType == null) return;
            ClearPending();
            _buildType = null;
            _hud.SetBuildMode(null);
            _hud.SetHint(IdleHint);
        }

        void SetPending(Vector2Int cell)
        {
            _pending = cell;
            _pendingRing.Show(cell, _buildType.Range, _buildType.Color);
            _view.ShowPending(cell);
            _ghost.transform.position = MapGrid.CellToWorld(cell, 0.09f);
            _ghost.SetActive(true);
        }

        void ClearPending()
        {
            _pending = null;
            _pendingRing.Hide();
            _view.HidePending();
            if (_ghost != null) _ghost.SetActive(false);
        }

        void Place(Vector2Int cell)
        {
            var info = _buildType;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Turret " + info.Name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_towerRoot, false);
            go.transform.localScale = new Vector3(0.72f, 0.8f, 0.72f);
            go.transform.position = MapGrid.CellToWorld(cell, 0.44f);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MatFactory.Opaque(info.Color);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            const int level = 0;
            var turret = go.AddComponent<PlacedTurret>();
            turret.Init(info, cell, level);
            _grid.SetTower(cell, turret, level);

            go.AddComponent<TurretBehaviour>().Init(info, _spawner);
            _economy.TrySpend(info.Cost);

            _pathfinder.Recompute();

            ClearPending();
            _hud.ShowMessage(info.Name + " built");
        }

        // --- Selection -----------------------------------------------------

        void Select(PlacedTurret turret)
        {
            _selected = turret;
            _selectedRing.Show(turret.Cell, turret.Info.Range, new Color(1f, 0.88f, 0.25f));
            _view.ShowSelected(turret.Cell);
            _hud.ShowSelection(turret.Info);
            _hud.SetHint("Tap Delete to remove this tower.");
        }

        void Deselect()
        {
            _selected = null;
            _selectedRing.Hide();
            _view.HideSelected();
            _hud.HideSelection();
            _hud.SetHint(IdleHint);
        }

        public void DeleteSelected()
        {
            if (_selected == null) return;

            var removed = _selected;
            _grid.SetTower(removed.Cell, null, removed.Level);
            Destroy(removed.gameObject);
            _pathfinder.Recompute();
            Deselect();
            _hud.ShowMessage(removed.Info.Name + " removed");
        }

        /// <summary>Admin tool: remove every built turret and recompute routes.</summary>
        public void DeleteAllTurrets()
        {
            Deselect();

            var towers = new System.Collections.Generic.List<PlacedTurret>(_grid.AllTowers());
            foreach (var tower in towers)
            {
                _grid.SetTower(tower.Cell, null, tower.Level);
                Destroy(tower.gameObject);
            }

            _pathfinder.Recompute();
            _hud.ShowMessage(towers.Count + " turrets removed");
        }

        // --- Placement rules ------------------------------------------------

        /// <summary>
        /// The rules from the plan: no entrance/exit, one tower per square,
        /// no square an enemy is in or entering, the route must stay open,
        /// and no enemy on the map may be trapped.
        /// </summary>
        bool CanPlace(Vector2Int cell, out string reason)
        {
            reason = null;

            if (MapGrid.IsEntranceOrExit(cell))
            {
                reason = "Entrance and exit cannot be built on";
                return false;
            }

            if (_grid.GetTower(cell) != null)
            {
                reason = "Square is occupied";
                return false;
            }

            for (int i = 0; i < _spawner.Alive.Count; i++)
            {
                var enemy = _spawner.Alive[i];
                if (enemy.Node.Cell == cell || enemy.NextNode?.Cell == cell)
                {
                    reason = "An enemy is in the way";
                    return false;
                }
            }

            if (!_economy.CanAfford(_buildType.Cost))
            {
                reason = "Not enough money";
                return false;
            }

            var trial = _pathfinder.TrialBlock(cell, 0);
            if (trial.DistanceAt(_grid.EntranceNode) == Pathfinder.Unreachable)
            {
                reason = "That would seal off the route to the exit";
                return false;
            }

            for (int i = 0; i < _spawner.Alive.Count; i++)
            {
                var enemy = _spawner.Alive[i];
                if (trial.DistanceAt(enemy.Node) == Pathfinder.Unreachable)
                {
                    reason = "That would trap an enemy";
                    return false;
                }
            }

            return true;
        }

        // --- Helpers -------------------------------------------------------

        void SetGhostColor(Color color)
        {
            if (_ghostMaterial.HasProperty("_BaseColor")) _ghostMaterial.SetColor("_BaseColor", color);
            if (_ghostMaterial.HasProperty("_Color")) _ghostMaterial.SetColor("_Color", color);
        }

        bool TryGetCell(Vector2 screenPosition, out Vector2Int cell)
        {
            cell = default;
            var ray = _cam.ScreenPointToRay(screenPosition);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (!ground.Raycast(ray, out float enter)) return false;
            cell = MapGrid.WorldToCell(ray.GetPoint(enter));
            return MapGrid.InBounds(cell);
        }
    }
}
