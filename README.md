# Touhou Fuujinroku

A vertical bullet hell fan prototype built with Godot .NET and C#. Play as Reimu through scripted fairy formations, then face Cirno in a boss encounter with two alternating attack patterns. A separate debug scene starts at the boss fight so I can tune the encounter without replaying the stage.

## Run locally

Open [project.godot](project.godot) in **Godot 4.7.2 .NET** with the **.NET 8 SDK** installed. Press **F5** to start from the main menu. To run the boss encounter by itself, open [DebugLevel.tscn](Levels/DebugLevel/DebugLevel.tscn) and press **F6**.

| Action | Input |
| --- | --- |
| Move | WASD or arrow keys |
| Shoot | Space or left mouse button |
| Focus | Hold Shift |
| Pause | Esc |
| Toggle fullscreen | F11 |

## Architecture

### Stage composition and wave design

I use the level scene as the composition root. Inspector exports connect the player, HUD, wave director, projectile pool, and optional boss. The shared `Level` accepts a `PlayableCharacter` and supplies the pool before starting the wave script. I can tune spawn times, enemy counts, and formations in the stage script while `WaveDirector` handles spawning on physics ticks. Paths use playfield-relative coordinates, so I can mirror a formation or reuse it in a different playfield. Cirno enters once the schedule is exhausted and the last wave enemy leaves the scene tree. [Level setup](Levels/Level.cs) · [Stage timeline](Levels/Level01/Level01WaveScript.cs) · [Wave director](Entities/Enemies/Spawning/WaveDirector.cs)

### Projectile ownership and combat

Each level owns a projectile pool shared by player, enemy, and boss weapons through `IProjectilePool`. This ties projectile cleanup to the level’s lifetime and lets me tune how many instances of each projectile scene to create up front. Returned projectiles stop processing and colliding. If a queue runs dry, the pool creates another instance. Collision layers filter hits, damage goes through `IDamageable`, and defeat signals carry points to the level for the HUD. [Projectile pool](Entities/Projectiles/ProjectilePool.cs) · [Projectile behavior](Entities/Projectiles/Projectile.cs)

### Player lifecycle and scene transitions

`PlayableCharacter` owns movement, buffered shooting input, focus speed, and respawn protection. Reimu supplies the weapon formation, animations, and visible focus hitbox. On death, `PlayfieldClearer` defers cleanup until after the collision callback. It clears active enemies and projectiles, cancels groups already spawning, and keeps later events on the timeline. [Player controller](Entities/PlayableCharacters/PlayableCharacter.cs) · [Playfield cleanup](Levels/Tools/PlayfieldClearer.cs)

I keep `SceneController` as an autoload so navigation and retry can run across scene changes. It overlaps threaded loading with the fade-out, shares pending loads, and switches scenes on the main thread. Retry uses the same transition flow from the paused tree. Music and effects volume use separate audio buses and persist in `user://settings.cfg`. [Scene transitions](Global/Controllers/SceneController.cs) · [Audio settings](Global/Settings/Audio/AudioSettings.cs)

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for project organization, C# conventions, and Godot resource changes.

## License

[MIT](LICENSE)
