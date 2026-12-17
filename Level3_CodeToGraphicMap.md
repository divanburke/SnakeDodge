# Level 3 — Code-to-Graphic Mapping

*Auto-generated from scene file analysis + Unity Editor screenshot*
*Level 3: 2 snakes, fast speed (7.5), complex waypoint paths*

---

## Visual Elements Seen in Screenshot

| Visual Element | Screen Position | Code Source | Prefab / Script |
|---|---|---|---|
| **Green L-shaped path** (tilemap, center) | Center of Scene view | `Assets/Scenes/Levels/Level 3.unity` → `Main` GameObject | Grid + TilemapRenderer + CompositeCollider2D |
| **Snake body** (green segments following path) | On the tilemap path | `SnakeMovement.cs` → `snakeParts[]` | `Snake` prefab (Head, Body2, Tail, Tong children) |
| **Small dots** (waypoint markers) | Along snake path | `Waypoint_0`, `Waypoint_1`, `Waypoint_2`, `Waypoint_3` | Empty GameObjects with Transform only |
| **Star icon** (End trigger) | Right side of path | `End.prefab` instance (tagged "End") | `End.prefab` → SpriteRenderer + Collider2D |
| **Player** | Not visible in current frame | `Player.prefab` instance | `PlayerMovement.cs` |
| **Dark background grid** | Entire Scene view | Unity Scene grid (2D mode) | Editor gizmos |

---

## Level 3 Scene Data (from Level 3.unity)

### Snakes (3 instances)

| Snake Root | Tag | Speed | Step Delay | Reverse | Waypoints |
|---|---|---|---|---|---|
| `Snake` | Snake | 7.5 | 0s | No | (0,-3) → (0,1) → (4,-3) → (4,1) |
| `Snake (1)` | Snake | 7.5 | 0s | Yes | (0,-3) → (0,1) → (4,-3) → (4,1) |
| `Snake (2)` | Snake | 7.5 | 0s | No | (4,1) → (4,-3) → (0,-3) → (0,1) |

### Waypoints (Snake Patrol Nodes)

| Waypoint | Position | Used By |
|---|---|---|
| `Waypoint_0` | (4, 1) | Snake (1), Snake (2) |
| `Waypoint_1` | (0, 1) | Snake, Snake (1), Snake (2) |
| `Waypoint_2` | (0, -3) | Snake, Snake (1) |
| `Waypoint_3` | (4, -3) | Snake, Snake (1), Snake (2) |

**Path pattern:** All snakes patrol a rectangular loop: (0,-3) → (0,1) → (4,-3) → (4,1) → back to start

### Walls

- **Total wall tiles:** 390
- **Layer:** Tilemap on `Main` GameObject
- **Component:** CompositeCollider2D + TilemapRenderer
- **Visual:** Dark tiles forming the level boundary and obstacles

### GameManager (Persistent Singleton)

| Static State | Value | Controls |
|---|---|---|
| `score` | 0 | Points collected |
| `isAlive` | true | Player alive flag |
| `isInMenu` | false | Menu overlay state |
| `currentLevel` | 3 | Current level index |

### Audio (GameManager)

| Sound | Trigger | Volume |
|---|---|---|
| `moveSound` | Player step | 1.0 |
| `deathSound` | Player death | 1.0 |
| `shieldSound` | Shield pickup / powerup | 1.0 |
| `levelCompleteSound` | Reach End | 1.0 |
| `buttonClickSound` | UI button | 1.0 |
| `ambientMusic` | Looping background | 0.5 |

---

## Code-to-Graphic Component Mapping

### PlayerMovement.cs → Player Visuals

| Code Element | Graphic Element | Location |
|---|---|---|
| `shieldPrefab` | Shield visual object | Player child, toggled on/off |
| `shieldPickupPrefab` | Shield pickup prefab reference | Inspector-assigned |
| `shieldActive` (bool) | Shield visual on/off state | `SetShieldVisual(active)` |
| `playerColliders` | Player's Collider2D components | Cached in `Awake()` |
| `rb` (Rigidbody2D) | Player physics body | `GetComponent<Rigidbody2D>()` |
| `isMoving` | Movement animation state | `SmoothMove()` coroutine |
| `hasDied` | Death state (frozen) | `Die()` freezes Rigidbody |

**Methods called from Powerup.cs (now public):**
- `ActivateShield()` → Shows shield visual, ignores snake collisions
- `ActivateSpeedBoost(duration, multiplier)` → ×2 movement speed
- `ActivateSlowDown(duration, multiplier)` → ×0.5 movement speed

### SnakeMovement.cs → Snake Visuals

| Code Element | Graphic Element | Location |
|---|---|---|
| `snakeParts[]` | Head, Body2, Tail segments | Children of Snake root, tagged "Snake" |
| `head_rb` | Snake head Rigidbody2D | Head part's Rigidbody2D |
| `waypoints` array | Waypoint_0..3 GameObjects | Children of Snake root |
| `currentWaypointIndex` | Current patrol target | Changes each loop iteration |
| `cornerFixPrefab` | Corner visual fix | Instantiated at waypoint turns |
| `activeCornerFixes` dict | Active corner fix GameObjects | Created/destroyed as tail passes |
| `speed: 7.5` | Movement speed (fast) | Inspector field |
| `stepDelay: 0` | No pause between steps | Continuous movement |

**Visual behavior in screenshot:**
- Green snake body follows the tilemap path
- At each waypoint, snake turns corner
- Corner fix prefab spawns at turns, disappears when tail passes

### Powerup.cs → Powerup Visuals

| Code Element | Graphic Element | Prefab | Color |
|---|---|---|---|
| `PowerupType.Shield` | Shield object | `Shield.prefab` | White block (placeholder) |
| `PowerupType.SpeedBoost` | Speed boost object | `SpeedBoost.prefab` | Cyan (`0, 1, 1`) |
| `PowerupType.SlowDown` | Slow down object | `SlowDown.prefab` | Magenta (`1, 0, 1`) |
| `PowerupType.ScoreBoost` | Score boost object | `ScoreBoost.prefab` | Yellow (`1, 1, 0`) |

**All powerups use:**
- `CircleCollider2D` (IsTrigger = true, radius 0.42)
- `SpriteRenderer` with white-block sprite (`Things@2x_5`)
- `Powerup` MonoBehaviour component

---

## UI-to-Code Mapping

| UI Screen | Code Controller | Key Methods |
|---|---|---|
| **IntroScreen** | `UIManager.cs` | `OnStartGamePressed()` → loads "MainMenu" |
| **MainMenu** (actually gameplay level) | `UIManager.cs` | `Awake()` sets `isInMenu = false`, `isAlive = true` |
| **GameOverScreen** | `UIManager.cs` | `OnRestartPressed()`, `OnMainMenuPressed()` |
| **NextLevelScreen** | `UIManager.cs` | `OnNextLevelPressed()` → increments `currentLevel` |
| **HUD (Level text)** | `InGameUIManager.cs` | `UpdateLevelText()` → `"Level: {currentLevel}"` |

---

## Input-to-Code Mapping

| Input | Code Method | Result |
|---|---|---|
| Direction stick / WASD | `OnMove(InputValue)` | Picks dominant axis, starts `SmoothMove()` |
| Shield pickup contact | `OnTriggerEnter2D("Shield")` | `ActivateShield()` |
| SpeedBoost contact | `OnTriggerEnter2D("SpeedBoost")` | `ActivateSpeedBoost(5f, 2f)` |
| SlowDown contact | `OnTriggerEnter2D("SlowDown")` | `ActivateSlowDown(5f, 0.5f)` |
| ScoreBoost contact | `OnTriggerEnter2D("ScoreBoost")` | `GameManager.score += 50` |
| End trigger contact | `OnTriggerEnter2D("End")` | `TryFinishLevel()` |

---

## Error Fix Log

| Error | File | Line | Fix |
|---|---|---|---|
| `CS0122: 'PlayerMovement.ActivateShield()' is inaccessible due to its protection level` | `Assets/Scripts/Powerup.cs` | 51, 24 | Changed `private void ActivateShield()` → `public void ActivateShield()` in `PlayerMovement.cs` |

**Root cause:** `Powerup.cs` calls `player.ActivateShield()` but the method was `private` in `PlayerMovement.cs`. Other powerup methods (`ActivateSpeedBoost`, `ActivateSlowDown`) were already `public`.

---

## Scene Hierarchy (Level 3)

```
Level 3 (Scene)
├── Main (Grid + TilemapRenderer + CompositeCollider2D)
│   └── Tilemap (390 wall tiles)
├── Snake (SnakeMovement, speed=7.5)
│   ├── Head (Rigidbody2D, tagged Snake)
│   ├── Body2 ×N (tagged Snake)
│   ├── Tail (tagged Snake)
│   ├── Tong (decorative sprite)
│   ├── Waypoint_0 (4, 1)
│   ├── Waypoint_1 (0, 1)
│   ├── Waypoint_2 (0, -3)
│   └── Waypoint_3 (4, -3)
├── Snake (1) (SnakeMovement, speed=7.5, reverse=Yes)
│   └── ... (same structure)
├── Snake (2) (SnakeMovement, speed=7.5)
│   └── ... (same structure)
├── Walls (wall tilemap)
├── End (prefab instance, tagged "End")
├── Global Light 2D
├── Player (prefab instance, PlayerMovement)
└── GameManager (prefab instance, singleton)
```

---

## How to Edit Level 3 Graphics

| Want to change | Edit this |
|---|---|
| Snake speed | `SnakeMovement` component → `speed` field (currently 7.5) |
| Snake path | Move `Waypoint_N` child GameObjects |
| Wall layout | Edit Tilemap on `Main` GameObject |
| Powerup positions | Drag `SpeedBoost`/`SlowDown`/`ScoreBoost` prefab instances |
| End position | Drag `End` prefab instance |
| Player start | `PlayerMovement` → `startPosition` field |
| Corner fix visual | `SnakeMovement` → `cornerFixPrefab` field |
| Shield visual | `PlayerMovement` → `shieldPrefab` field |
| Audio clips | `GameManager` → Inspector sound slots |
