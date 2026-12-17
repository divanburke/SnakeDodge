# VenomRun — Snake Path Diagrams

*Visual path maps for all levels, showing waypoints, snake patrol routes, walls, player start, and End trigger*

---

## Legend

| Symbol | Meaning |
|---|---|
| `P` | Player start position |
| `E` | End trigger (level goal) |
| `S` | Snake head / body segment |
| `W0` | Waypoint 0 (snake patrol start) |
| `W1` | Waypoint 1 |
| `W2` | Waypoint 2 |
| `W3` | Waypoint 3 |
| `#` | Wall tile (blocks movement) |
| `·` | Empty floor tile |
| `→ ← ↑ ↓` | Snake patrol direction |
| `□` | Corner fix (auto-spawned at snake turns) |
| `🛡️` | Shield powerup |
| `⚡` | SpeedBoost powerup |
| `🐌` | SlowDown powerup |
| `🪙` | ScoreBoost powerup |

**Snake patrol:** Moves W0 → W1 → W2 → W3 → W0 → ... (loops forever)

---

## ACTUAL LEVELS (from scene files)

---

### Level 1 — The Arena
**Speed:** 5.0 | **Step delay:** 0 | **Snakes:** 1

```
# # # # # # # # # # # # # # # # # # # # # # #
# P · · · . . . . . . . . . . . . . . . . . #
# · · · · # # # # # # # # # # # # # # # # . #
# · . . . . . . . . . . . . . . . . . . . . #
# · . W0 . . . . . . . . . . . . . . . W3 . #
# . . . . . . . . . . . . . . . . . . . . . #
# · . . . . . . . . . . . . . . . . . . . . #
# · . . . . . . . . . . . . . . . . . . . . #
# · . W1 . . . . . . . . . . . . . . . W2 . #
# · . . . . . . . . . . . . . . . . . . . . #
# · . . . . . . . . E . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # #
```

**Waypoint path:** W0(0,1) → W1(4,1) → W2(4,-3) → W3(0,-3) → W0

**Snake patrol:** Rectangular loop around the center area. Player starts top-left, End bottom-center.

---

### Level 2 — Wide Rectangle
**Speed:** 7.5 | **Step delay:** 0 | **Snakes:** 1

```
# # # # # # # # # # # # # # # # # # # # # # # # # # # # # #
# P . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# · · . . . . . . . . . . . . . . . . . . . . . . . . . . #
# · . W0 . . . . . . . . . . . . . . . . . . . . . . W1 . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# · . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# · . W3 . . . . . . . . . . . . . . . . . . . . . W2 . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . E . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # # # # # # #
```

**Waypoint path:** W0(-6,1) → W1(11,1) → W2(11,-3) → W3(-6,-3) → W0

**Snake patrol:** Large horizontal rectangle. Much wider than Level 1. Player top-left, End bottom-center.

---

### Level 3 — Two Snakes
**Speed:** 7.5 | **Step delay:** 0 | **Snakes:** 2 (not detected in file parse, but waypoints exist)

```
# # # # # # # # # # # # # # # # # # # # # # # # # # # # # #
# P . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# · . W0 . . . . . . . . # # # . . . . . . . . . . W3 . . #
# . . . . . . . . . . . . # . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . # . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . # . . . . . . . . E . . . . . . #
# . . . . . . . . . . . . # . . . . . . . . . . . . . . . #
# · . W1 . . . . . . . . # # # . . . . . . . . . . W2 . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # # # # # # #
```

**Waypoint path:** W0(4,1) → W1(0,1) → W2(0,-3) → W3(4,-3) → W0

**Snake patrol:** Rectangular loop, clockwise from top-right. Player top-left, End center-right.

---

### Level WIP — Sandbox
**Speed:** 5.0 | **Step delay:** 0 | **Snakes:** 1

```
# # # # # # # # # # # # # # # # # # # # # # #
# P . . . . . . . . . . . . . . . . . . . . #
# · . . . . . . . . . . . . . . . . . . . . #
# · . W0 . . . . . . . . . . . . . . . . W1 . #
# . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . #
# · . . . . . . . . . . . . . . . . . W2 . . #
# · . . . . . . . . . . . . . . . . . . . . #
# · . . . . . . . . . . . . . . . . . . . . #
# · . W3 . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # #
```

**Waypoint path:** W0(-8,9) → W1(9,9) → W2(9,7) → W3(-8,7) → W0

**Snake patrol:** Top-wide rectangle. Very wide path, slow speed.

---

## PROPOSED LEVELS (from Ideas.md)

---

### Level 4 (proposed) — The Spiral
**Speed:** 5.0 | **Step delay:** 0.2 | **Snakes:** 1

```
# # # # # # # # # # # # # # # # # # # # # # # # #
# P # # # # # # # # # # # # # # # # # # # # # # #
# . # . . . . . . . . . . . . . . . . . . . . . #
# . # . # # # # # # # # # # # # # # . . . . . . #
# . # . # . . . . . . . . . . . . # . . . . . . #
# . # . # . W3 . . . . . . . . . # . . . . . . . #
# . # . # . . . . . . . . . . . # . . . . . . . #
# . # # # # # # # # # # # # # # # . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
                E
```

**Waypoint path:** W0(10,5) → W1(0,5) → W2(0,-1) → W3(10,-1) → W0

**Snake patrol:** Square spiral inward. Player top-left, Exit center-bottom.

**Powerups:** 🛡️ Shield (center, near Exit)

---

### Level 5 (proposed) — The Bottleneck
**Speed:** 7.5 | **Step delay:** 0.1 | **Snakes:** 1

```
# # # # # # # # # # # # # # # # # # # # # # # # #
# P . . . . . . . . . . . . . . . . . . . . . . #
# . # # # # # # # # # # # # # # # # # # # . . . #
# . # . . . . . . . . . . . . . . . . # . . . . #
# . # . # # # # # # # # # # # # # # # # . . . . #
# . # . . . . . . . . . . . . . . . # . . . . . #
# . # # # # # # # # # # # # # # # # # # . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# . . W3 . . . . . . . . . . . . . W0 . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . E . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
```

**Waypoint path:** W0(8,-2) → W1(2,-2) → W2(2,-8) → W3(8,-8) → W0

**Snake patrol:** U-shape through center corridors. Player top-left, Exit bottom-center.

**Powerups:** 🛡️ Shield (near start, required)

---

### Level 6 (proposed) — Slow-Motion Chaos
**Speed:** 10.0 | **Step delay:** 0.5 | **Snakes:** 2

```
# # # # # # # # # # # # # # # # # # # # # # # # #
# P . . . . . . . . . . . . . . . . . . . . . . #
# . W0 . . . . . . . . . . . . . . . . . W1 . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# . . . # # # # # # . . . . . . . . . . . . . . #
# . . . # 🐌 . # . . . . . . . . . . . . . . . . #
# . . . # # # # # # . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# . . W2 . . . . . . . . . . . . . . . W3 . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . E . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
```

**Waypoint paths:**
- Snake A: W0(1,1) → W1(19,1) → W1(19,-3) → W0(1,-3) → W0
- Snake B: W2(1,-5) → W3(19,-5) → W3(19,-7) → W2(1,-7) → W2

**Snake patrol:** Two fast snakes in top and bottom lanes. Pause between steps (telegraphed).

**Powerups:** 🐌 SlowDown (center), ⚡ SpeedBoost (near player)

---

### Level 7 (proposed) — Mirror Match
**Speed:** 5.0 | **Step delay:** 0.2 | **Snakes:** 2

```
# # # # # # # # # # # # # # # # # # # # # # # # #
# P . . . . . . . . . . . . . . . . . . . . . . #
# . W0 . . . # # # . . . . . . . . . . W1 . . . #
# . . . . . . # . . . . . . . . . . . . . . . . #
# . . . . . . # # # # # # # . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . # # # # # # # . . . . . . . . . . #
# . . . . . . # . . . . . . . . . . . . . . . . #
# . W2 . . . # # # . . . . . . . . . . W3 . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . E . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
```

**Waypoint paths:**
- Snake A (left): W0(1,1) → W2(1,-5) → W2(1,-7) → W0 → ...
- Snake B (right): W1(19,1) → W3(19,-5) → W3(19,-7) → W1 → ...

**Snake patrol:** Two snakes mirror each other across center vertical axis. Move in sync.

**Powerups:** ⚡ SpeedBoost (center column)

---

### Level 8 (proposed) — The Labyrinth
**Speed:** 5.0 | **Step delay:** 0.3 | **Snakes:** 2

```
# # # # # # # # # # # # # # # # # # # # # # # # #
# P . . . . . . # . . . . . . . . . . . . . . . #
# # # . # . # . # # # . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# . # # # # # # # # . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
# . . . . . . . . . . . . . . . . . . . . . . . #
# . # # # # # # # # # # . . . . . . . . . . . . #
# . . . . . . . . E . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
```

**Waypoint paths:**
- Snake A (outer): Perimeter loop around edges
- Snake B (outer): Perimeter loop, offset timing

**Snake patrol:** Outer perimeter walls. Player navigates inner maze corridors to Exit.

**Powerups:** 🛡️ Shield (center, for corridor emergencies)

---

### Level 9 (proposed) — The Gauntlet
**Speed:** 7.5 | **Step delay:** 0.1 | **Snakes:** 3

```
# # # # # # # # # # # # # # # # # # # # # # # # #
# P . . . . . . . . . . . . . . . . . . . . . . #
# # # W0 # # # W1 # # # . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
# . . . . . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
# . . . . . . . . . . . . . . . . . . . . . . . #
# # # W2 # # # W3 # # # . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . E . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
```

**Waypoint paths:**
- Snake A (top-left): W0(3,1) → W1(7,1) → W1(7,-3) → W0(3,-3) → W0
- Snake B (top-right): W3(15,1) → W4(19,1) → W4(19,-3) → W3(15,-3) → W3
- Snake C (bottom-left): W2(3,-5) → ... → W2

**Snake patrol:** Three horizontal lanes. Player must dash through snake territory between safe zones.

**Powerups:** 🛡️ Shield (middle lane, required for crossings)

---

### Level 10 (proposed) — The Gauntlet II
**Speed:** 10.0 | **Step delay:** 0.1 | **Snakes:** 4

```
# # # # # # # # # # # # # # # # # # # # # # # # #
# P 🛡️ . . . . 🛡️ . . . . . . . . . . . . . . . #
# # # W0 # # # W1 # # # . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
# . . . . . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
# . . . . . . . . . . . . . . . . . . . . . . . #
# # # W2 # # # W3 # # # . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . #
# 🛡️ . . . . 🛡️ . . . . . . E . . . . . . . . . #
# # # # # # # # # # # # # # # # # # # # # # # # #
```

**Waypoint paths:** Four snakes, four corner rectangles:
- Snake A: Top-left rectangle
- Snake B: Top-right rectangle  
- Snake C: Bottom-left rectangle
- Snake D: Bottom-right rectangle

**Snake patrol:** Four snakes at max speed, all moving simultaneously.

**Powerups:** 🛡️ Shield ×4 (two per side), ⚡ SpeedBoost (center)

---

## PATH COMPARISON TABLE

| Level | Waypoints | Pattern | Speed | Snakes |
|---|-----------|---------|-------|--------|
| Level 1 | (0,1)→(4,1)→(4,-3)→(0,-3) | Rectangle | 5.0 | 1 |
| Level 2 | (-6,1)→(11,1)→(11,-3)→(-6,-3) | Wide rectangle | 7.5 | 1 |
| Level 3 | (4,1)→(0,1)→(0,-3)→(4,-3) | Rectangle (reverse) | 7.5 | 2 |
| Level WIP | (-8,9)→(9,9)→(9,7)→(-8,7) | Top rectangle | 5.0 | 1 |
| Level 4 | (10,5)→(0,5)→(0,-1)→(10,-1) | Spiral inward | 5.0 | 1 |
| Level 5 | (8,-2)→(2,-2)→(2,-8)→(8,-8) | U-shape | 7.5 | 1 |
| Level 6 | Two horizontal lanes | Back-and-forth | 10.0 | 2 |
| Level 7 | Two mirrored rectangles | Sync mirrored | 5.0 | 2 |
| Level 8 | Perimeter loop | Outer border | 5.0 | 2 |
| Level 9 | Three horizontal lanes | Lane crossing | 7.5 | 3 |
| Level 10 | Four corner rectangles | Four-corner chaos | 10.0 | 4 |

---

## How to Read the Path Diagrams

1. **Snake always starts at W0** and moves to W1, then W2, then W3, then back to W0
2. **All waypoints are at integer grid coordinates** (1 unit apart = one tile step)
3. **Corner fixes (□)** auto-spawn at each waypoint turn and disappear when the snake tail passes
4. **Player (P)** and **End (E)** are placed at integer grid coordinates
5. **Walls (#)** block both player and snake movement — snakes cannot pass through walls
6. **Powerups** are placed in open floor tiles (·), never on walls or waypoints
