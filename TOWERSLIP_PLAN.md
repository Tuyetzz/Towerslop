# Towerslop: game plan

A simple, original 3D tower defense game for Android, made for one player to waste time on. No ads, no accounts, no wait timers.

Code structure and how things work: see [ARCHITECTURE.md](ARCHITECTURE.md).

**Current focus:** make the battle fun. Everything else waits.

## 1. Locked decisions

Changing these later means redoing work.

| Decision | Choice |
|---|---|
| Engine | Unity 6.7 LTS, Universal 3D template |
| Platform | Android, installed directly on the phone |
| Orientation | Landscape |
| Look | Low-poly cartoon 3D, flat colours, no shadows |
| Camera | Fixed tilted angle. Drag and zoom only, no rotation |
| Grid | Square grid, 14 x 8 on map 1 |
| Tower size | One tower fills one square |
| Enemy movement | Up, down, left, right. No diagonals |
| Paths | Support more than one height level, for bridges |
| Art | Own designs or free licensed packs |

3D is confirmed — the milestone 1 phone test passed. Sticking with 3D.

## 2. How a battle works

1. The player starts with money and 20 lives.
2. The player places turrets on free squares.
3. A wave starts. Enemies walk from the entrance to the exit.
4. Turrets aim and shoot automatically.
5. Each kill pays money. Each enemy that escapes costs lives.
6. The player spends money on more turrets or upgrades.
7. Losing all lives ends the run. Surviving wave 30 wins the map and unlocks endless mode.

**The main choice each wave:** build more, upgrade, or reshape the maze.

### Player actions

| Action | Rule |
|---|---|
| Build | Any time, including during a wave |
| Upgrade | Two upgrades per turret, so three levels |
| Sell | Returns 70% of all money spent on that turret |
| Start wave early | Gives a small money bonus |
| Speed | 1x, 2x, pause |

Building while paused is allowed.

## 3. Maps

| | Map 1: open field | Map 2: crossroads |
|---|---|---|
| Build on | Any free square | Any free square except road |
| Enemy path | Shortest route around the turrets | Fixed road |
| Main skill | Building a maze | Choosing the best spots |
| Special feature | None | Road crosses over itself on a bridge |

### Placement rules

- The entrance and exit can never be built on.
- A turret cannot be placed on a square an enemy is in or entering.
- A turret cannot close the last route to the exit.
- A turret cannot trap an enemy that is already on the map.
- A refused placement costs nothing and shows a short reason.

### Bridge rules

- The bridge top and the road below are separate places that share one grid position.
- They connect only through the ramps.
- Turrets can shoot enemies on both levels.
- Splash damage only affects the level it lands on.
- Nothing can be built on or under the bridge.

## 4. Turrets

All numbers are starting guesses for testing.

| Turret | Job | Cost | Damage | Seconds per shot | Range (squares) |
|---|---|---|---|---|---|
| Machine gun | Cheap, good all round | 50 | 5 | 0.25 | 2.5 |
| Freezer | Slows by 40% for 1.5 s | 70 | 2 | 0.8 | 2 |
| Missile | Hits groups, 1 square splash | 120 | 30 | 1.5 | 3 |
| Railgun | Slow, kills big targets | 200 | 120 | 2.5 | 5 |

### Upgrades

| Level | Extra cost | Damage compared with level 1 |
|---|---|---|
| 2 | 80% of base cost | 1.6x |
| 3 | 120% of base cost | 2.6x |

New turrets give slightly more damage per coin. Upgrades save space and keep the maze intact.

### Targeting

- Default target: the enemy closest to the exit.
- Slow effects do not stack. A new hit restarts the timer.

## 5. Enemies

| Enemy | Health | Speed (squares/s) | Money | Lives lost | Purpose |
|---|---|---|---|---|---|
| Walker | 60 | 1.3 | 5 | 1 | Basic |
| Runner | 35 | 2.3 | 5 | 1 | Punishes short mazes |
| Tank | 250 | 0.8 | 15 | 1 | Punishes weak damage |
| Boss | 1500 | 0.6 | 100 | 5 | Every 10th wave |

Enemies do not attack turrets in version 1.

### Waves

| Waves | What appears |
|---|---|
| 1 to 3 | Walkers only |
| 4 to 6 | Runners join |
| 7 to 9 | Tanks join |
| 10, 20, 30 | Boss with escorts |
| Others | Mixed groups |
| 31 and above | Endless, harder every wave |

- Starting money: 200.
- Enemy health rises about 10% per wave.
- The boss health above is the base value before that increase, so check wave 10 early when balancing.

## 6. Screen layout

- **Top left:** lives, money, wave number.
- **Top right:** pause and speed.
- **Bottom:** four turret buttons with prices.
- **Bottom right:** start next wave.
- **Tap a turret:** shows range, upgrade and sell.

**Placing a turret:** pick a turret, tap a square to see its range, tap again to confirm. This prevents mistakes on a small screen.

## 7. Keeping it light on the phone

| Item | Target |
|---|---|
| Frame rate | Steady 30 fps minimum, 60 if easy |
| Busy scene | 100 enemies and 30 turrets |
| Shadows | None. A dark circle under each unit |
| Materials | One shared colour texture where possible |
| Effects | Small hit puff, small death pop |
| Enemies and bullets | Reused, not created and destroyed each time |
| Routes | Recalculated only when a turret is built or sold |

## 8. How the parts are split

| Part | Responsible for |
|---|---|
| Map | Squares, roads, levels, entrance, exit |
| Pathfinding | The route from every square to the exit |
| Building | Placement rules, selling, upgrading |
| Turrets | Finding targets and shooting |
| Enemies | Moving, health, slow effects |
| Waves | What appears and when |
| Economy | Money and lives |
| Screen | Shows information and sends player actions |
| Save | Best wave per map, settings, version number |

Design rules:

- Turret, enemy and wave numbers live in data, separate from behaviour.
- Share behaviour through small components. Avoid a deep family tree of turret types.
- Combat does not know about the screen.
- A battle receives a list of allowed turrets and returns a result. The future town connects there.

## 9. Milestones

Do not start the next one until the current one passes.

| # | Build | Done when |
|---|---|---|
| 1 | ~~Empty 3D project, then a throwaway stress test with cubes~~ | ✅ Done — 30 fps verified on phone |
| 2 | ~~Grid, camera, tap to place~~ | ✅ Done — placing feels accurate with a finger |
| 3 | ~~Pathfinding and one enemy~~ | ✅ Done — enemy reroutes and can never be trapped |
| 4 | Machine gun, health, money, lives, 10 waves | **It is fun with cubes only** |
| 5 | Other turrets, enemies, upgrades, selling | Every turret has a reason to be used |
| 6 | 30 waves, endless, saving | A full run works from start to finish |
| 7 | Map 2 with roads and bridge | Enemies cross above and below correctly |
| 8 | Models, sound, effects | It looks finished and still holds 30 fps |

Milestone 4 is the big decision point. If it is not fun with **gameplay prototype cubes** (not the Milestone 1 stress test), fix the rules before making art.

## 10. Biggest risks

| Risk | How to avoid it |
|---|---|
| Too many features | Follow the "not now" list |
| Bridge breaks pathfinding | Support levels from milestone 3, even though the bridge comes later |
| Art takes forever | Use cubes first, then free model packs |
| One maze always wins | Runners, tanks and bosses each test a different weakness |
| Slow on the phone | Test on the real phone at every milestone |

## 11. Not now

Good ideas, saved for later:

- Plant turrets and other special turrets
- Robot that blocks and fights enemies
- Enemies that attack turrets
- Flying enemies
- More maps
- Town building

### Future town idea

| Building | Produces |
|---|---|
| Factory | Machine guns and other turrets |
| Garden | Plant turrets |
| Barracks | Dragons and other fighters |

The loop: the town makes units, units go to battle, battle earns parts, parts grow the town. Production could be measured in waves survived instead of real hours, so there is no waiting.

## 12. Still to decide

None of these block milestone 3.

1. Can turrets be built during a wave? Current plan: yes.
2. Does map 2 need to be unlocked? Current plan: no, both are open.
3. Final turret and enemy designs. Decide at milestone 8.