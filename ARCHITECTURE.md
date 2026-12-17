# Towerslop — Architecture & Code Notes

Living notes on how the code works today. Kept up to date as milestones land.
Game rules and balance live in [TOWERSLIP_PLAN.md](TOWERSLIP_PLAN.md); this file is about the code.

**Status:** milestones 1–3 ✅ done → 4 (machine gun, health, money, lives, 10 waves) under test — the "is it fun with cubes only?" decision point.

## 1. How the game starts

There are **no prefabs and no scene wiring**. The scene (`Assets/Scenes/SampleScene.unity`) only has a Main Camera, a Directional Light and a Global Volume. Everything else is created from code:

- `GameRoot.Install()` runs before the first scene loads and subscribes to `SceneManager.sceneLoaded`.
- Every scene load (including Restart) creates a `GameRoot` if none exists, and `Awake()` builds in order: lighting → economy → grid data → board visuals → camera rig → HUD → pathfinder → debug path line → enemy spawner → wave manager → input → build controller → event wiring.

Because of the `sceneLoaded` hook, the game-over **Restart** button just reloads the scene and the whole game rebuilds cleanly.

## 2. Script map

| Folder | File | Responsibility |
|---|---|---|
| `Scripts/Core` | `GameRoot.cs` | Bootstraps, wires everything, time controls (pause/2x), restart |
| | `Economy.cs` | Money and lives with a `Changed` event |
| `Scripts/Map` | `MapGrid.cs` | 14×8 grid data, towers per level, entrance/exit, cell↔world conversion |
| | `PathNode.cs` | Square + level address used by everything path-related |
| | `LevelLink.cs` | Bridge/ramp link between two levels (unused on map 1, ready for map 2) |
| | `GridView.cs` | Board visuals: ground, tiles, entrance/exit colouring, highlight outlines |
| `Scripts/Pathfinding` | `Pathfinder.cs` | Distance field from the exit; next-step lookup; route for the debug line |
| | `DistanceField.cs` | Result of a hypothetical placement (validation only) |
| `Scripts/Enemies` | `EnemyWalker.cs` | One enemy: walks the route, reroutes at every cell; health and damage |
| | `EnemySpawner.cs` | Spawns enemies, tracks the living list, raises killed/escaped events |
| `Scripts/Waves` | `WaveManager.cs` | How many walkers per wave, health scaling, early-start bonus, wave events |
| `Scripts/Building` | `BuildController.cs` | Placement rules, money charged on build, build/select/delete flow |
| `Scripts/Turrets` | `TurretCatalog.cs` | Turret type data (cost/damage/rate/range); `Buildable` gates what M4 can use |
| | `TurretBehaviour.cs` | Target selection (closest to exit in range), shooting, tracer line |
| `Scripts/CameraControl` | `CameraRig.cs` | Fixed 58° camera, drag pan, pinch/wheel zoom |
| `Scripts/Input` | `TouchInput.cs` | Tap / drag / pinch / wheel from the new Input System |
| `Scripts/UI` | `GameHud.cs` | Runtime-built uGUI: stats, pause/speed, turret buttons, selection, start wave, admin modal, game over |
| `Scripts/Visuals` | `MatFactory.cs` | Shared flat-colour materials |
| | `LineOutline.cs` | Square cell outlines + range rings (LineRenderer) |
| | `PathLine.cs` | Debug dotted route line with arrows (single mesh) |

## 3. The board model

- `MapGrid` holds the data only. **One cell = one world unit**, grid centred on the origin. `CellToWorld` / `WorldToCell` convert.
- Entrance is `(0,3)` — drawn green. Exit is `(13,4)` — drawn red. Neither can be built on.
- Towers are stored **per level**: `PlacedTurret[level, x, y]`. `LevelCount = 1` today; map 2 will set the bridge level (level 1) and populate `Links` (ramps) between levels.
- `PathNode` (cell + level) is the universal address. `PlacedTurret` and `EnemyWalker` both carry one.
- `MapGrid.LevelY(level)` gives a level's height (level 0 = ground; level 1 = bridge deck later).

## 4. Pathfinding — BFS distance field

**Is it Dijkstra?** Effectively yes, in its simplest form: **breadth-first search**. Every orthogonal step costs exactly 1, so BFS from the exit yields true shortest distances. Dijkstra with a priority queue is only needed once moves have different costs (e.g. weighted terrain). If that day comes, `Pathfinder` is the single place to change.

How it works:

1. On startup, and again **only when a turret is built or sold**, do a BFS from the **exit** over all walkable `(cell, level)` nodes. Result: `_distances[i]` = steps to the exit, or `Unreachable`.
2. Enemies walk *downhill*: at every cell arrival they ask `Next(node)` for the lowest-distance neighbour. All enemies therefore share the same route and reroute instantly when the field changes.
3. `TrialBlock(cell, level)` computes a throwaway field *as if* one more cell were blocked. Placement validation uses it to answer "would this block the route?" without touching the live field.
4. `RouteToExit(entranceNode)` walks the field end-to-end for the debug line.
5. `RoutesChanged` event fires after every recompute; `PathLine` listens and redraws.

Multi-level readiness (the plan's "bridge breaks pathfinding" risk): BFS is level-aware from day one. Neighbours include `MapGrid.Links` portal pairs, so map 2 only needs to register its ramps — no routing rewrite.

## 5. Placement rules (the heart of the game)

`BuildController.CanPlace(cell)` runs, in order, and reports the first refusal:

| # | Rule | Message |
|---|---|---|
| 1 | Not the entrance/exit | "Entrance and exit cannot be built on" |
| 2 | Cell is free | "Square is occupied" |
| 3 | No enemy is **in or entering** the cell (`Node` or `NextNode`) | "An enemy is in the way" |
| 4 | Enough money for the selected turret | "Not enough money" |
| 5 | Trial BFS: entrance still reaches the exit | "That would seal off the route to the exit" |
| 6 | Trial BFS: every living enemy still reaches the exit | "That would trap an enemy" |

Rules run on **both taps** (preview and confirm), so an enemy that walked into the way between taps still can't slip through. Building is allowed during a wave (per plan). The turret's cost is deducted when it is placed; deleting refunds nothing yet (selling comes in milestone 5).

## 6. Interaction flow

- **Build:** tap a turret button → tap a square (green outline + range ring + ghost plate) → tap the same square again to place. Stay in build mode to place more; **Cancel** (or tapping the same turret button) exits. Unaffordable turret buttons render dimmed.
- **Select / delete:** with no build type chosen, tap a built tower → yellow outline + range ring + panel with **Delete**.
- **Hover** (mouse, editor only): with a preview active, moving the mouse moves the preview to valid squares.
- Tapping an existing tower while in build mode switches to selecting it.
- **Start wave** starts the next wave any time. Starting while a battle is still running pays an early-start bonus (+$10), per the plan.

## 7. Combat (milestone 4)

- `TurretBehaviour` on each built turret: ticks a cooldown; when ready, picks the **enemy closest to the exit** whose horizontal distance is inside range; deals `Damage` instantly and flashes a short **tracer line** (0.06 s) to the enemy.
- Turret numbers come from `TurretCatalog` (planned values): machine gun 5 damage / 0.25 s / range 2.5. Only the machine gun is `Buildable` in milestone 4; milestone 5 unlocks the rest once they have behaviour (slow, splash, etc.).
- `EnemyWalker` carries `Health/MaxHealth`; `TakeDamage` shrinks the cube as it gets hurt so damage is visible with cubes only. `Died` and `Escaped` events clean up through `EnemySpawner`, which pays `Reward` money on kill and takes `LivesCost` on escape.

## 8. Waves (milestone 4)

- `WaveManager` (component on the game root): walkers only for now. Wave `n` spawns `8 + 2·(n-1)` walkers, one every 0.8 s (scaled time, so pause stops spawning).
- Walker health: `60 × (1 + 0.1·(n-1))` — the plan's +10 % per wave, so wave 10 uses 114 HP walkers.
- Kill pays $5; an escape costs 1 life. Start with 200 money and 20 lives (plan values).
- Wave 10 clear shows "You survived wave 10!" as the milestone feedback; the full 30-wave/endless structure is milestone 6. Bad tuning is expected — this is the fun-test build.

## 9. Economy & game over

- `Economy` (plain C#) owns money/lives and raises `Changed`; the HUD refreshes stats and turret-button affordability from that event.
- Lives reaching 0 stops wave spawning, shows the **Game over** overlay ("Reached wave N") with a **Restart** button → scene reload rebuilds everything. (`GameRoot` listens to `sceneLoaded`, not a one-shot runtime-init callback, precisely so this works.)

## 10. Time controls

- Top-right buttons: **Pause/Resume** (`Time.timeScale = 0`) and **1x/2x**. Input and building keep working while paused (plan rule).
- Firing uses scaled time, so pausing freezes enemies, waves and shooting; toasts use unscaled time.

## 11. Admin / test tools

The **Admin** button (top right, next to Pause/1x) opens a test modal that changes the live run. It blocks map input while open.

| Section | Actions |
|---|---|
| Enemies | Spawn 1 / 5 / 20 immediately at the current wave's health; **Kill all** |
| Wave | **Finish wave** (spawn the rest of this wave at once); **Next wave = 5 / 10** (Start Wave then begins at that number) |
| Turrets | **Delete all** (removes every tower, recomputes routes, no refund) |
| Money | +$100 / +$500 |
| Lives | Set to 1 / 5 / 20 / 0 (0 ends the run immediately — quickest game-over test) |

Typical losing test: **Lives = 1** → **Delete all** → Start wave → let one walker escape → game over → Restart.

Wire-up: `GameHud` raises `Admin*` events; `GameRoot` forwards them to `WaveManager.Debug*()`, `EnemySpawner.KillAll()`, `BuildController.DeleteAllTurrets()` and `Economy`.

## 12. Enemies on the route

- `EnemyWalker` (the Walker): 1.3 squares/s, orthogonal moves only, red cube.
- Movement is cell→cell interpolation; at each arrival it re-chooses its next cell from the distance field, which is where rerouting happens.
- Reaching the exit despawns it and takes a life. `EnemySpawner.Alive` is the source of truth placement rules check.

## 13. Camera

- Fixed 58° tilt, yaw 0, never rotates.
- Drag pans "ground-follow" style (the point under your finger stays under it), clamped to the grid.
- Pinch (touch) or wheel (editor) zooms, clamped between 0.42× and 1.45× of the fit distance.
- The camera auto-fits the whole grid (plus HUD margin at the bottom) on start and on aspect change.

## 14. Input & UI

- Project uses the **new Input System only** (`activeInputHandler: 1`). `TouchInput` reads `Mouse`/`Touchscreen` directly.
- Tap vs drag: movement over ~3.5 % of screen height becomes a drag; a clean press+release is a tap. Pinch cancels taps.
- Taps that **start over UI** are ignored — every HUD panel registers its rect with `GameHud.IsScreenPointOverUi` (bottom bar, selection panel, start wave, pause/speed, game-over overlay).
- HUD is built at runtime (uGUI, 1920×1080 reference, Screen Space Overlay), legacy `Text` with the builtin font, no external UI assets.

## 15. Visuals & performance decisions

- Everything is Unity primitives with flat colours, **no shadows** (directional light shadows off, flat ambient).
- `MatFactory` shares one opaque material per colour; line materials are cheap instances; enemies share one material.
- Range rings, cell outlines: `LineRenderer` loops with vertex colours. Debug route: **one custom mesh**, rebuilt only on route changes.
- Routes recompute only on build/sell — never per frame.
- Not done yet (milestone 5/6): object pooling for enemies/tracers, pooling for toasts/rings.

## 16. How to run / test

**Editor:** open `Assets/Scenes/SampleScene`, press Play. Mouse click = tap, wheel = zoom, drag = pan.

**Phone:** Build And Run. Pinch = zoom, one-finger drag = pan, tap-tap = place.

Milestone 4 fun-test checklist:

1. Yellow dotted route runs entrance → exit with arrows; a wall bends it.
2. Machine gun button costs $50; money drops by 50; unaffordable buttons dim.
3. Start wave → walkers stream out every 0.8 s, turrets fire tracers and kill them; kills pay $5.
4. Walkers shrink as they take damage; dead ones vanish.
5. Start wave early while enemies are alive → +$10 toast.
6. Let a walker reach the exit → lives drop by 1 ("An enemy escaped").
7. Pause freezes everything but still lets you build; Resume/2x work.
8. Reach wave 10 → "You survived wave 10!".
9. Lose all 20 lives → Game over overlay → Restart rebuilds the run.
10. Admin button → modal opens over the board; **Lives = 1**, **Delete all**, **Spawn 20** → the losing path is reachable in seconds; **Kill all** and **+$500** also work.

## 17. What comes next (milestone 5)

- Open the other three turrets (freezer slow, missile splash, railgun burst), add runners/tanks/boss, upgrades (two per turret), selling for 70 %.
- Hooks in place: `TurretBehaviour` per-type behaviour, `TurretCatalog` numbers, `EnemyWalker` speed/health fields, wave composition in `WaveManager`.

Later: 30 waves/endless/save (6), map 2 with bridge levels (7), art/audio/polish (8).
