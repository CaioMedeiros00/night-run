# NIGHT//RUN

A one-button 2D runner set in a neon night city. You run automatically and tap to jump while a police drone chases you. Stumble too often and it catches you.

Made in **Unity 6** (Universal 2D, new Input System) as a games design project at Dorset College Dublin, from the first design (Figma layouts and Piskel pixel art) to a playable prototype.

> Screenshot or GIF coming soon.

## How to play

- **One button:** tap or press Space to jump.
- Clear the gaps and obstacles to keep running.
- Each stumble lets the drone get closer.

## Run it

1. Open the folder in **Unity Hub** with Unity 6.
2. Open `Assets/Scenes/NightRun`.
3. Press **Play**.

Full setup steps are in [SETUP GUIDE.md](SETUP%20GUIDE.md).

## Code

The game code is in `Assets/Scripts/NightRun/`:

| Script | What it does |
|---|---|
| `NightRunGame.cs` | Starts the game and ties the systems together |
| `RunnerController.cs`, `JumpPhysics.cs` | Player movement and jumping |
| `OneButton.cs` | The single input used for the whole game |
| `DroneChaser.cs` | The police drone that chases the player |
| `LevelGenerator.cs`, `LevelSettings.cs` | Builds the level as you run |
| `ParallaxBackground.cs` | Layered city background |
| `UIFactory.cs`, `Sfx.cs`, `Art.cs` | Menus, sound and sprites |
