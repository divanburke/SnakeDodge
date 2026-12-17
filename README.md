# Venom Run

A small grid-based 2D Unity game where the player navigates around moving snakes.

## Project structure

- `Assets/Scripts/` contains gameplay and scene-flow code.
- `Assets/Prefabs/` contains reusable gameplay objects.
- `Assets/Scenes/Levels/` contains playable levels.
- `Assets/Scenes/UI/` contains the intro, menu, and overlay screens.

## Running the project

Open the project with the Unity version recorded in `ProjectSettings/ProjectVersion.txt`, then load `Assets/Scenes/UI/IntroScreen.unity` or use the configured build profile. All gameplay and UI scenes are included in `ProjectSettings/EditorBuildSettings.asset`.

## Controls

Use the arrow keys to move one grid tile at a time. The project uses Unity's Input System, so bindings can be edited in `Assets/Input/DefultInput.inputactions`.

## Engineering notes

- Movement is grid-aligned and uses fixed-step physics updates.
- Runtime references that are required for gameplay are serialized and validated before use.
- Snake movement reuses position buffers and its delay instruction to avoid per-step garbage allocations.
- Scene transitions reset time scale and keep the game state consistent between levels and overlays.
