# VenomRun — Level Design Ideas (Current Game Elements Only)

*10 level concepts built exclusively on existing scripts, prefabs, and mechanics*

---

## Legend (Existing Elements Only)

| Symbol | Element | Source |
|---|---|---|
| `P` | Player start | `Player.prefab`, `PlayerMovement.startPosition` |
| `E` | End trigger | `End.prefab`, tagged `"End"` |
| `S` | Snake | `Snake.prefab` instance, `SnakeMovement` component |
| `W` | Waypoint | Child GameObject named `Waypoint_0`, `Waypoint_1`, etc. |
| `#` | Wall | Tilemap on `Main` GameObject, `CompositeCollider2D` |
| `🛡️` | Shield powerup | `Shield.prefab`, tagged `"Shield"` → `ActivateShield()` (5s) |
| `⚡` | SpeedBoost | `SpeedBoost.prefab`, tagged `"SpeedBoost"` → ×2 speed (5s) |
| `🐌` | SlowDown | `SlowDown.prefab`, tagged `"SlowDown"` → ×0.5 speed (5s) |
| `🪙` | ScoreBoost | `ScoreBoost.prefab`, tagged `"ScoreBoost"` → +50 points |
| `□` | Corner fix | `cornerFixPrefab` on `SnakeMovement` (auto-spawned at turns) |
| `·` | Empty floor | No tile |
| `→ ← ↑ ↓` | Direction | Player facing / snake patrol direction |
| `||` | Corridor | 1-tile-wide wall-bounded path |

**SnakeMovement Inspector fields (tunable per level):**
- `speed`: 2.5 (slow) / 5.0 (normal) / 7.5 (fast)
- `stepDelay`: 0 (continuous) / 0.2 / 0.3 / 0.5 (paused between steps)
- `stepDistance`: 1 (one grid tile)
- `reverseWaypointOrder`: 0 / 1 (patrol direction)

**GameManager state:** `score`, `isAlive`, `isInMenu`, `currentLevel`

---

## Level Ideas

### 1. "The Arena" — Level 1 (Tutorial)
**Speed:** Slow (2.5) | **Snakes:** 1 | **Step delay:** 0.3

```
# # # # # # # # # #
# P . . . . . . . #
# . . . . . . . . #
# . . S . . . . . #
# . . W . . . . . #
# . . . . . . . . #
# . . . . . . E . #
# # # # # # # # # #
```

**Layout:** Wide-open rectangle. Snake patrols a simple 4-corner path around the edges. Player starts top-left, End bottom-right.

**Teaches:** Basic grid movement, snake avoidance, End trigger.

**Powerups:** None (keep it simple for first level).

**Snake waypoints:** (1,1) → (8,1) → (8,6) → (1,6) → back to start

---

### 2. "Power-Up Rush" — Level 2
**Speed:** Slow (2.5) | **Snakes:** 1 | **Step delay:** 0.4

```
# # # # # # # # # #
# P 🛡️ . . . . . . #
# # # # . # # # # #
# . . . . . . . . #
# . . . # # . . . #
# . . . # . . . . #
# . . 🪙 . . . E . #
# # # # # # # # # #
```

**Layout:** Player starts next to a Shield. Two wall sections create a narrow corridor to the End. ScoreBoost sits near the Exit as a risk/reward — grab it or go straight to safety.

**Teaches:** Shield activation, powerup collection, risk vs reward.

**Powerups:** Shield (start), ScoreBoost (near End)

**Snake waypoints:** Patrols the outer ring, avoiding the inner corridor

---

### 3. "Double Trouble" — Level 3
**Speed:** Normal (5.0) | **Snakes:** 2 | **Step delay:** 0.2

```
# # # # # # # # # #
# P . . . . . . . #
# . W . . # . . W #
# . . . . # . . . #
# . . # # # # . . #
# . . . . . . . . #
# . . # # # # . . #
# . . . . # . . . #
# . W . . # . . W #
# . . . . . . E . #
# # # # # # # # # #
```

**Layout:** Two snakes patrol mirrored paths on left and right sides. Center column is briefly safe when both snakes are at the outer walls. Player must thread through the middle.

**Teaches:** Timing crossings, reading two snake patterns simultaneously.

**Snake paths:** Left rectangle (1,2→1,7→4,7→4,2) and Right rectangle (7,2→7,7→4,7→4,2), moving in sync

**Powerups:** SpeedBoost (center, for quick escapes)

---

### 4. "The Spiral" — Level 4
**Speed:** Normal (5.0) | **Snakes:** 1 | **Step delay:** 0.2

```
# # # # # # # # # #
# P # # # # # # # #
# . # . . . . . . #
# . # . # # # # . #
# . # . # . . # . #
# . # . # . P . # #
# . # . # . . . # #
# . # # # # # # . #
# . . . . . . . . #
# # # # # # # # # #
          E
```

**Layout:** Snake patrols a square spiral inward from the outside. Player starts top-left and must reach center Exit. As the snake spirals inward, the safe zone shrinks — the player must time their move between the snake's passes.

**Teaches:** Shrinking safe zone, timing between snake passes.

**Snake waypoints:** Outer ring → next inner ring → center

**Powerups:** Shield (center, near End)

---

### 5. "The Bottleneck" — Level 5
**Speed:** Fast (7.5) | **Snakes:** 1 | **Step delay:** 0.1

```
# # # # # # # # # #
# P . . . . . . . #
# . # # # # # # # #
# . # . . . . # . #
# . # . # # # # # #
# . # . . . . # . #
# . # # # # # # # #
# . . . . . . . . #
# . W . . . . . W #
# . . . . . . E . #
# # # # # # # # # #
```

**Layout:** Snake patrols a U-shaped path through narrow corridors. Player must squeeze through 1-tile-wide gaps while the snake blocks the way. Zero margin for error — touching the snake = death unless shielded.

**Teaches:** Precision movement, corridor navigation, commitment (no backing out).

**Powerups:** Shield (near start, required)

**Snake waypoints:** U-shape through center corridors

---

### 6. "Slow-Motion Chaos" — Level 6
**Speed:** Very Fast (10.0) | **Snakes:** 2 | **Step delay:** 0.5

```
# # # # # # # # # #
# P . . . . . . . #
# . W . . . . . W #
# . . . . . . . . #
# . . # # # # . . #
# . . # . . # . . #
# . . # # # # . . #
# . . . . . . . . #
# . W . . . . . W #
# . . . . . . E . #
# # # # # # # # # #
```

**Layout:** Snakes move at blistering speed (10.0) but pause 0.5s between steps — they teleport-fast but telegraph their moves. A SlowDown powerup in the center makes them even slower, creating safe windows to cross.

**Teaches:** Reading telegraphed moves, using SlowDown strategically.

**Powerups:** SlowDown (center), SpeedBoost (near player for escapes)

**Snake paths:** Two mirrored rectangles, moving in sync

---

### 7. "Mirror Match" — Level 7
**Speed:** Normal (5.0) | **Snakes:** 2 | **Step delay:** 0.2

```
# # # # # # # # # #
# P . . . . . . . #
# . W . . # . . W #
# . . . . # . . . #
# . . # # # # . . #
# . . . . . . . . #
# . . # # # # . . #
# . . . . # . . . #
# . W . . # . . W #
# . . . . . . E . #
# # # # # # # # # #
```

**Layout:** Two snakes patrol identical paths mirrored across center. They move in sync, creating a "wall of snakes" effect. The center column is safe only when both snakes are at the outer walls — a brief window to dash through.

**Teaches:** Reading synchronized patterns, finding safe windows.

**Snake paths:** Mirror rectangles, identical timing

**Powerups:** SpeedBoost (center column)

---

### 8. "The Labyrinth" — Level 8
**Speed:** Normal (5.0) | **Snakes:** 2 | **Step delay:** 0.3

```
# # # # # # # # # #
# P . . . # . . . #
# # # . # . # # . #
# . . . . . . . . #
# . # # # # # . # #
# . . . . . . . . #
# # # # . # # # # #
# . . . . . . . . #
# . # # # # # . # #
# . . . . E . . . #
# # # # # # # # # #
```

**Layout:** Maze of corridors with walls creating bottlenecks. Two snakes patrol the outer perimeter. Dead ends force commitment — once you enter a corridor, you must see it through. Player navigates inner maze to reach End.

**Teaches:** Pathfinding under pressure, dead-end awareness.

**Snake paths:** Outer perimeter loop

**Powerups:** Shield (center, for corridor emergencies)

---

### 9. "The Gauntlet" — Level 9
**Speed:** Fast (7.5) | **Snakes:** 3 | **Step delay:** 0.1

```
# # # # # # # # # #
# P . . . . . . . #
# # # W # # # W # # #
# . . . . . . . . #
# # # # # # # # # #
# . . . . . . E . #
# # # # # # # # # #
# . . . . . . . . #
# # # W # # # W # # #
# . . . . . . . . #
# # # # # # # # # #
```

**Layout:** Three horizontal lanes separated by walls. Snakes patrol top and bottom lanes back-and-forth. Middle lane contains Player and Exit, but crossing between safe zones requires dashing through snake territory.

**Teaches:** High-speed dodging, lane management, shield timing.

**Powerups:** Shield (middle lane, required for crossings)

**Snake paths:** Three lanes, top and bottom active

---

### 10. "The Gauntlet II" — Level 10 (Finale)
**Speed:** Very Fast (10.0) | **Snakes:** 4 | **Step delay:** 0.1

```
# # # # # # # # # #
# P 🛡️ . . . . 🛡️ . #
# # # W # # # W # # #
# . . . . . . . . . #
# # # # # # # # # #
# . . . . . . E . . #
# # # # # # # # # #
# . . . . . . . . . #
# # # W # # # W # # #
# . 🛡️ . . . . 🛡️ . #
# # # # # # # # # #
```

**Layout:** Four snakes at maximum speed patrol four separate rectangular paths. Center area is tiny. Players must chain Shield pickups (two on each side) and use SpeedBoost to weave through. Nearly impossible without perfect timing and shield management.

**Teaches:** Expert-level timing, shield chaining, speed management under pressure.

**Powerups:** Shield ×4 (two per side, alternating), SpeedBoost (center)

**Snake paths:** Four corner rectangles

---

## Recommended Level Progression

| Level | Scene | Concept | New Mechanic Introduced |
|---|-------|---------|------------------------|
| 1 | `Level 1` | The Arena | Basic movement, snake avoidance |
| 2 | `Level 2` | Power-Up Rush | Shield powerup, risk/reward |
| 3 | `Level 3` | Double Trouble | Two snakes, timing crossings |
| 4 | `Level 4` | The Spiral | Shrinking safe zone |
| 5 | `Level 5` | The Bottleneck | Precision corridor movement |
| 6 | `Level 6` | Slow-Motion Chaos | Fast snakes + SlowDown powerup |
| 7 | `Level 7` | Mirror Match | Synchronized patterns |
| 8 | `Level 8` | The Labyrinth | Maze navigation, dead ends |
| 9 | `Level 9` | The Gauntlet | High-speed lane crossing |
| 10 | `Level 10` | The Gauntlet II | Shield chaining, expert finale |

---

## Design Rules (Using Only Existing Elements)

1. **Waypoint spacing:** Keep waypoints ~1 unit apart on the grid. Larger gaps cause jerky snake motion.

2. **Wall corridors:** Make corridors at least 1 tile wide — the player is 1 tile and cannot pass through narrower gaps.

3. **Powerup placement:** Never place powerups inside wall tiles or directly on snake waypoints. Place them in "risk vs reward" spots.

4. **Snake count:** Start with 1 snake. Add more as difficulty increases. 4 snakes is the practical maximum for readability.

5. **Speed vs stepDelay:**
   - High speed + low delay = relentless, hard to predict
   - High speed + high delay = telegraphs moves (fairer, player can react)
   - Low speed + low delay = constant pressure, easier to dodge individually

6. **Shield dependency:** If a level has tight corridors or fast snakes, place a Shield nearby so players aren't forced into impossible dodges.

7. **Scene naming:** Scene files must be named exactly `"Level N"` to match `GameManager.currentLevel` (e.g., `"Level 1"`, `"Level 2"`).

8. **Adding a level:** Duplicate an existing `Level N.unity`, rename to `Level N+1.unity`, add to `ProjectSettings/EditorBuildSettings.asset`, set the TextMeshPro text to `"Level N+1"`.

9. **No new scripts or prefabs:** All ideas above use only existing scripts (`PlayerMovement`, `SnakeMovement`, `GameManager`, `UIManager`, `Powerup`, `InGameUIManager`) and existing prefabs (`Player`, `Shield`, `SpeedBoost`, `SlowDown`, `ScoreBoost`, `End`, `FixGreen`, `GameManager`).
