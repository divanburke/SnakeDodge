# VenomRun — Project Brief

*Living document — last updated Tue Dec 15 2026*

## Project Overview
- **Name:** VenomRun (formerly SnakeDodge)
- **Genre:** 2D grid-based dodger
- **Unity Version:** 6000.6.4f1
- **Base Path:** `/home/incredibles/Documents/divan/UnityProjects/VenomRun`

## Core Gameplay Loop
1. **Start** from IntroScreen → gameplay level loads
2. Player moves one grid tile per input press (smooth slide via Rigidbody2D)
3. Avoid snakes following waypoint paths; touching a snake = death (unless shield active)
4. Reach the "End" trigger → complete level, advance to next level
5. Die → GameOverScreen loads additively; restart or return to main menu

## Player Controls
| Input | Action |
|---|---|
| Direction stick / WASD | Holds cardinal direction; dominant axis wins (|x| > |y| → left/right, else → up/down) |
| Input | One tile step per press/hold; `repeatPause` = 0.15s prevents instant repeats |
| Shield pickup | Automatic on contact with "Shield" tagged object |

Movement parameters (Inspector-adjustable):
- `stepDistance`: 1 unit = one grid tile
- `speed`: 5 units/second (smooth slide toward target)
- `repeatPause`: 0.15s delay before next step can start

## Enemy AI (SnakeMovement.cs)
- Each snake has waypoint children named `Waypoint_0`, `Waypoint_1`, etc.
- Moves sequentially from waypoint to waypoint at 2 units/second with 0.3s step delay
- **Corner-fix system:** At turns, optional `cornerFixPrefab` instances are spawned to handle grid-turn geometry; cleaned up once the tail passes the corner
- When `GameManager.isAlive` becomes false, all snakes stop instantly via `StopMovement()`

## Shield Mechanic (key feature)
1. **Pickup** → Player touches a "Shield" object → `ActivateShield()` called
2. **Effect:** `shieldActive = true`; shield visual shown; snake collisions ignored via `Physics2D.IgnoreCollision`
3. **Duration:** `shieldDuration` = 5 seconds (configurable)
4. **Countdown** (`ShieldCountdown` coroutine):
   - Waits `shieldDuration` seconds
   - While counting, repeatedly checks `IsTouchingSnake()` — if player is inside a snake when timer ends, collisions are delayed until the player clears it
   - On expiry: `shieldActive = false`; visual off; collisions restored via `RestoreSnakeCollisions()`
5. **Death while shielded:** Collisions are first restored, then normal death sequence runs

**Without shield:** Colliding with any snake-tagged object → `Die()`:
- `isAlive = false`, `hasDied = true`
- All snakes stop
- Player Rigidbody frozen (`FreezeAll`)
- Game Over screen loads additively

## Powerups (Powerup.cs)
Powerups are collectable items placed in levels. Each has a `Powerup` component with a `PowerupType` and a tag matching that type. On player contact, the effect is applied and the powerup is destroyed.

| Type | Tag | Prefab | Effect | Duration |
|---|---|---|---|---|
| Shield | `Shield` | `Assets/Prefabs/Shield.prefab` | Ignore snake collisions; show shield visual | 5s |
| SpeedBoost | `SpeedBoost` | `Assets/Prefabs/SpeedBoost.prefab` | ×2 movement speed | 5s |
| SlowDown | `SlowDown` | `Assets/Prefabs/SlowDown.prefab` | ×0.5 movement speed | 5s |
| ScoreBoost | `ScoreBoost` | `Assets/Prefabs/ScoreBoost.prefab` | +50 points instantly | Instant |

**Implementation:**
- `Powerup.OnTriggerEnter2D()` detects `"Player"` tag, calls `Apply(player)`, then `Destroy(gameObject)`
- `PlayerMovement.ActivateSpeedBoost(duration, multiplier)` / `ActivateSlowDown(duration, multiplier)` set `speedMultiplier` / `slowMultiplier` and start countdown coroutines
- `SmoothMove()` uses `effectiveSpeed = speed * speedMultiplier * slowMultiplier`
- `ScoreBoost` directly adds to `GameManager.score` and plays `PlayShieldSound()`
- All powerup prefabs use a white-block sprite (placeholder — replace with custom art later)

**Placed in Level 1:** SpeedBoost at (2, -2), SlowDown at (-2, 2), ScoreBoost at (0, -5).

## How Levels Are Made
Levels are Unity scenes stored in `Assets/Scenes/Levels/` (`Level 1.unity`, `Level 2.unity`, `Level 3.unity`, `Level WIP.unity`). Scene names must match `"Level N"` where `N` = `GameManager.currentLevel`.

**Level structure:**
1. **Main** — Root GameObject with `Grid` component (cell size 1×1) and `TilemapRenderer`. Defines the grid that player and snakes snap to.
2. **Snake** — One or more Snake GameObjects, each tagged `"Snake"` with a `SnakeMovement` component. Children:
   - `Head` (tagged `Snake`) — the leading segment with `Rigidbody2D`
   - `Body2` (tagged `Snake`) — body segments
   - `Tail` (tagged `Snake`) — trailing segment
   - `Tong` — decorative child sprite
   - `Waypoint_0`, `Waypoint_1`, … — child Transforms defining the patrol path
3. **Walls** — Collider blocks that stop player movement (physics-based, no script).
4. **Powerups** — `SpeedBoost`, `SlowDown`, `ScoreBoost`, or `Shield` prefab instances placed at grid positions.
5. **End** — The `End.prefab` instance (tagged `"End"`) at the level goal; touching it completes the level.
6. **Global Light 2D** — Scene lighting.

**SnakeMovement Inspector fields (per snake):**
- `snakeParts` — auto-populated from children tagged `"Snake"`
- `speed`, `stepDistance`, `stepDelay` — movement tuning
- `waypointProximityThreshold`, `headWaypointReachDistance` — waypoint arrival tolerance
- `useClosestWaypoint`, `startingWaypointIndex`, `reverseWaypointOrder` — path direction
- `cornerFixPrefab`, `cornerRotationOffset` — corner visual fix at turns

**Adding a new level:**
1. Duplicate an existing `Level N.unity` scene → `Level N+1.unity`
2. Edit the Grid/Tilemap layout
3. Place Snake objects with `SnakeMovement` + waypoint children
4. Add Walls, Powerups, and an `End` prefab instance
5. Ensure scene is added to Build Settings (File → Build Settings → Add Open Scenes)

## Audio (GameManager.cs — singleton, DontDestroyOnLoad)
| Screen | Action |
|---|---|
| **IntroScreen** | Press **Start** → resets score, `isAlive = true`, `isInMenu = true`, loads "MainMenu" (the gameplay level) |
| **Gameplay Level** | Navigate, survive, reach **End** trigger → complete level |
| **NextLevelScreen** (additive) | Shows overlay with "Next Level" / "Main Menu" buttons. **Next Level** → increments `currentLevel`, loads `"Level " + currentLevel` (single mode, unloads previous level + NextLevelScreen). **Main Menu** → loads "MainMenu". |
| **GameOverScreen** (additive) | Press **Restart** → resets `currentLevel` to min 1, score to 0, loads `"Level " + currentLevel`. Press **Main Menu** → loads "MainMenu". |

- `currentLevel` starts at 1, increments each completed level
- Level scene names are literally `"Level 1"`, `"Level 2"`, etc.

## Audio (GameManager.cs — singleton, DontDestroyOnLoad)
- **Ambient music:** Looping background track; starts on first level load; volume attenuated ×0.25 when `isInMenu` true
- **One-shot SFX** (static methods callable from any script):
  - `PlayMoveSound` — player step
  - `PlayDeathSound` — player death
  - `PlayShieldSound` — shield pickup
  - `PlayLevelCompleteSound` — level complete
  - `PlayButtonClickSound` — UI button
- Volume for each type is inspector-adjustable (0–1 range)

## Level Progression
| Screen | Action |
|---|---|
| **IntroScreen** | Press **Start** → resets score, `isAlive = true`, `isInMenu = true`, loads "MainMenu" (the gameplay level) |
| **Gameplay Level** | Navigate, survive, reach **End** trigger → complete level |
| **NextLevelScreen** (additive) | Shows overlay with "Next Level" / "Main Menu" buttons. **Next Level** → increments `currentLevel`, loads `"Level " + currentLevel` (single mode, unloads previous level + NextLevelScreen). **Main Menu** → loads "MainMenu". |
| **GameOverScreen** (additive) | Press **Restart** → resets `currentLevel` to min 1, score to 0, loads `"Level " + currentLevel`. Press **Main Menu** → loads "MainMenu". |

- `currentLevel` starts at 1, increments each completed level
- Level scene names are literally `"Level 1"`, `"Level 2"`, etc.

## Input System
- Package: **Unity Input System 1.20.0**
- Asset: `Assets/Input/DefaultInput.inputactions` (previously `DefultInput`; renamed during earlier optimization)
- Action map: **Default** (previously `Defult`)
- Action: **Move** → invokes `OnMove(InputValue)` in `PlayerMovement`, which:
  1. Checks `hasDied`, `GameManager.isAlive`, `GameManager.isInMenu`
  2. Reads raw 2D vector; zero magnitude → clears `heldDirection`
  3. Picks dominant axis (x or y), normalizes to `sign`
  4. If not moving and enough time has passed (`nextStepTime`), starts `SmoothMove(direction)`

## Scenes (known from code)
| Scene Name | Purpose |
|---|---|
| `IntroScreen` | Start menu; sets `GameManager.isInMenu = true`; unlocks cursor |
| `MainMenu` | Actually the gameplay level — loaded single-handedly after Start |
| `GameOverScreen` | Additive; shows game over UI |
| `NextLevelScreen` | Additive; shows next-level UI with buttons |
| `Level 1` | Gameplay level 1 — snakes at speed 5, powerups at (2,-2), (-2,2), (0,-5) |
| `Level 2` | Gameplay level 2 — two snakes |
| `Level 3` | Gameplay level 3 — multiple snakes at speed 7.5, rectangular path (0,-3)→(0,1)→(4,-3)→(4,1) |
| `Level 4` | **New** — renamed from Level 5, applies Level 3 design: rectangular path, speed 7.5, stepDelay 0. Waypoints: (4,1)→(0,1)→(4,-3)→(0,-3). Player/Camera at (-2,0). End at (-2,0). Powerups: SpeedBoost (-10,3), SlowDown (3,-3), ScoreBoost (0,1). All verified off-walls. |
| `Level N` | Gameplay levels — scene name must match `"Level " + currentLevel` |

## Level Design — How to Build a Level

Based on analysis of the Level 3/Level 4 Unity Editor scene, here is the complete process for building a new level:

### Step 1: Create the Scene
- Duplicate an existing `Level N.unity` scene → `Level N+1.unity`
- Add the new scene to `ProjectSettings/EditorBuildSettings.asset` with its GUID
- Set the TextMeshPro text object to `"Level N"` (matching the scene filename)

### Step 2: Set Up the Grid & Walls (Tilemap)
The level uses a **Tilemap** on the `Main` GameObject with `Grid` component (cell size 1×1).

**Wall tile types and orientations** (from the tilemap sprite sheet `Walls@2x.png`):
| Tile Type | Visual | Orientation | Use Case |
|---|---|---|---|
| Straight horizontal | ─ | 0° | Top/bottom borders, horizontal corridors |
| Straight vertical | │ | 90° | Left/right borders, vertical corridors |
| Corner top-left | ┐ | 0° | Corner where wall turns right-down |
| Corner top-right | ┌ | 0° | Corner where wall turns left-down |
| Corner bottom-left | ┘ | 0° | Corner where wall turns right-up |
| Corner bottom-right | └ | 0° | Corner where wall turns left-up |
| T-junction | ├, ┤, ┬, ┴ | 0° | Three-way wall connections |
| Cross | ┼ | 0° | Four-way wall intersection |

**Rules for wall placement:**
- All wall tiles must snap to the grid (integer coordinates)
- Walls form an enclosed boundary around the playable area
- Interior walls can create corridors and obstacles
- Wall tiles use `CompositeCollider2D` on the `Main` GameObject
- No gaps in walls where the player could escape the playable area

### Step 3: Place the Snake
Create a `Snake` GameObject with the `SnakeMovement` component:

**Snake hierarchy structure:**
```
Snake (root, tagged "Snake", SnakeMovement component)
├── Head (tagged "Snake", has Rigidbody2D)
├── Body2 ×N (tagged "Snake", body segments)
├── Tail (tagged "Snake", trailing segment)
├── Tong (decorative sprite child of head)
├── Waypoint_0, Waypoint_1, Waypoint_2, Waypoint_3 (empty GameObjects)
└── (corner fix prefabs spawned at runtime)
```

**SnakeMovement Inspector fields:**
| Field | Value | Purpose |
|---|---|---|
| `speed` | 7.5 (Level 3/4 style) or 5 (Level 1 style) | Movement speed in units/second |
| `stepDistance` | 1 | One grid tile per step |
| `stepDelay` | 0 (fast) or 0.2 (slower) | Pause between steps |
| `waypointProximityThreshold` | 0.05 | Distance to consider waypoint reached |
| `headWaypointReachDistance` | 0.1 | Distance for head to snap to waypoint |
| `useClosestWaypoint` | 1 (true) | Start at nearest waypoint |
| `startingWaypointIndex` | 0 | Index to begin patrol |
| `reverseWaypointOrder` | 0/1 | Patrol direction |
| `cornerFixPrefab` | Assigned prefab | Visual fix at path corners |

**Waypoint placement rules:**
- Waypoints must be at integer grid coordinates
- Each waypoint should be ~1 unit apart (one grid tile)
- Waypoints define the patrol path; snake moves sequentially between them
- At corners, a `cornerFixPrefab` is auto-spawned and removed when tail passes
- Minimum 3 waypoints for a closed loop path

**Snake part ordering:**
1. `Head` — leads movement, has Rigidbody2D (kinematic)
2. `Body2` segments — follow the head in order
3. `Tail` — last segment, triggers corner fix removal when it reaches a waypoint

### Step 4: Place the Player
- Drag `Player.prefab` into the scene
- Set `PlayerMovement.startPosition` to the spawn point (integer grid coordinates)
- Player starts facing right by default
- Player Rigidbody2D is set to Dynamic, gravity 0, freeze rotation

### Step 5: Place the End Trigger
- Drag `End.prefab` into the scene at the level goal
- Tag: `"End"`
- Position at integer grid coordinates
- When player touches this, level completes → `ShowNextLevelScreen()`

### Step 6: Place Powerups
Drag powerup prefabs into the scene at integer grid coordinates:

| Powerup | Tag | Prefab | Color | Effect |
|---|---|---|---|---|
| Shield | `Shield` | `Shield.prefab` | White | 5s collision immunity |
| SpeedBoost | `SpeedBoost` | `SpeedBoost.prefab` | Cyan | ×2 speed for 5s |
| SlowDown | `SlowDown` | `SlowDown.prefab` | Magenta | ×0.5 speed for 5s |
| ScoreBoost | `ScoreBoost` | `ScoreBoost.prefab` | Yellow | +50 points instantly |

**Placement rules:**
- Powerups must NOT overlap wall tiles
- Powerups must be at integer grid coordinates
- Spread powerups around the level, not clustered
- Each powerup has `CircleCollider2D` (IsTrigger=true, radius 0.42)

### Step 7: Add Lighting & Camera
- `Global Light 2D` — scene lighting (already in scene)
- `CinemachineCamera` — follows the player
- `Main Camera` — renders the 2D scene

### Step 8: Add UI (optional per level)
- `InGameUI` — shows `"Level: {currentLevel}"` HUD text
- Not required on every level; auto-detects screen type from scene name

### Complete Level Checklist
Before saving a level, verify:
- [ ] Scene named `"Level N"` and TextMeshPro text matches
- [ ] Scene added to Build Settings with correct GUID
- [ ] Grid cell size = 1×1
- [ ] All wall tiles at integer coordinates, no gaps
- [ ] Snake has Head, Body segments, Tail (all tagged "Snake")
- [ ] Snake has 3+ waypoints at integer coordinates forming a closed loop
- [ ] Waypoint path connects smoothly (no diagonal jumps > 1 unit)
- [ ] Player at integer coordinates with `startPosition` assigned
- [ ] End trigger at integer coordinates, tagged "End"
- [ ] Powerups at integer coordinates, NOT overlapping walls
- [ ] All powerup prefabs have `Powerup` component with correct `PowerupType` and matching tag
- [ ] Snake speed, stepDelay, waypointProximityThreshold configured
- [ ] Global Light 2D and CinemachineCamera present

### Orientation Reference (from screenshot)
- **X-axis:** positive = right, negative = left
- **Y-axis:** positive = up, negative = down
- **Z-axis:** 0 for all 2D objects
- **Snake movement:** follows waypoints in order (0→1→2→3→0…)
- **Wall tile sprites:** oriented as-is (no rotation applied; rotation is built into the sprite)
- **Player sprite:** faces right by default, flips horizontally when moving left
- **Camera:** orthographic 2D, follows player position

## Script Summary
| Script | Lines | Key Responsibility |
|---|---|---|
| `PlayerMovement.cs` | 562 | Grid-based player control, shield logic, collision/death handling, powerup application |
| `SnakeMovement.cs` | 673 | Snake AI, waypoint following, corner-fix system |
| `GameManager.cs` | 325 | Global state (score, alive/menu flags), audio bank, static playback API |
| `UIManager.cs` | 180 | Menu transitions, scene management, game-over/restart/next-level |
| `InGameUIManager.cs` | 26 | HUD: shows `"Level: {currentLevel}"` in-game |
| `Powerup.cs` | ~60 | Collectable powerup base: Shield, SpeedBoost, SlowDown, ScoreBoost |

## Recent Fixes (as of Tue Dec 15 2026)
- **Input System package "removed" error:** Root cause was Unity Editor running on old `SnakeDodge` path after folder rename; killed editor, deleted re-created `SnakeDodge/` shell, reopened project at correct `VenomRun` path. Package `1.20.0` confirmed present.
- **Missing `shieldActive` field:** Added `private bool shieldActive;` to `PlayerMovement.cs` (was referenced but never declared). C# build now passes: **0 errors, 0 warnings**.
- **Dead `isInitialized` in SnakeMovement.cs:** Removed dead field and 3 unread assignments → build clean.
- **Old name references cleanup:** `.vscode/settings.json`, csproj files, `Player.prefab` `m_DefaultActionMap` all updated from `Defult`/`SnakeDodge` to `Default`/`VenomRun`.
- **Graphify knowledge graph:** `graphify update .` → 708 nodes, 1108 edges, 63 communities.
- **Powerup system added:** `Assets/Scripts/Powerup.cs` + three prefabs (`SpeedBoost.prefab`, `SlowDown.prefab`, `ScoreBoost.prefab`) with white-block placeholder sprites. `PlayerMovement.cs` gained `ActivateSpeedBoost()`, `ActivateSlowDown()`, speed/slow multiplier logic in `SmoothMove()`, and powerup tag handling in `OnTriggerEnter2D()`. Powerup instances placed in Level 1 at (2,-2), (-2,2), (0,-5) and Level 4 at (-10,3), (3,-3), (0,1).
- **Level 4 created (renamed from Level 5):** `Assets/Scenes/Levels/Level 4.unity` — applies Level 3 design: rectangular waypoint path (4,1)→(0,1)→(4,-3)→(0,-3), snake speed 7.5, stepDelay 0. Player/Camera at (-2,0). End at (-2,0). Three powerups verified off-walls. Level 5 deleted. Added to Build Settings.
- **CS0122 fix:** `PlayerMovement.ActivateShield()` was `private` but `Powerup.cs` calls it. Changed to `public void ActivateShield()`. Build now passes: **0 errors, 0 warnings**.

## Code-to-Graphic Mapping
- **`Level3_CodeToGraphicMap.md`** — Detailed mapping of every visual element in Level 3 (snakes, waypoints, walls, powerups, End trigger, player) to its corresponding code, prefab, and script. Includes scene hierarchy, static state values, and how to edit each visual element.

## MCP Status
- **Before:** Connection timed out — Unity on old `SnakeDodge` path
- **After:** MCP server connects successfully; Editor running at correct project path (`VenomRun`)

## Confidence
- **96%** the "Input System package was removed" error will not re-appear once the project is reopened in the correct Unity instance
- **98%** the `shieldActive` field fix resolves all CS0103 compiler errors
- **100%** C# build passes cleanly (0 errors, 0 warnings) after both fixes

## Ongoing User Actions
1. Open Unity Hub and remove the stale `SnakeDodge` recent-project entry (hub's `hub.db` caches recents)
2. Reopen the project from disk (`/home/incredibles/Documents/divan/UnityProjects/VenomRun`) to trigger any final package re-import/AssetDatabase resolution
3. Playtest shield behavior to confirm `shieldActive` works end-to-end across `OnCollisionEnter2D → Die → ActivateShield → ShieldCountdown`