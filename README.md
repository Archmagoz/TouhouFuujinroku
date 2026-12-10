# Touhou Fuujinroku

A vertical bullet hell prototype built with Godot .NET and C#. I implemented one playable stage with six scripted enemy waves, a Cirno boss fight, and a separate scene for testing the boss encounter directly.

## Run locally

The project targets Godot 4.7.2 .NET and .NET 8 on desktop. Import `project.godot` in the Godot .NET editor, install the .NET 8 SDK if needed, and press **F5** to start from the main menu. To jump to the boss fight, open [DebugLevel.tscn](Levels/DebugLevel/DebugLevel.tscn) and press **F6**.

| Action | Input |
| --- | --- |
| Move | WASD or arrow keys |
| Shoot | Space or left mouse button |
| Focus | Hold Shift |
| Pause | Esc |
| Toggle fullscreen | F11 |

## Implementation

- **Wave scheduling.** `Level01WaveScript` defines spawn times, enemy types, counts, and formations. `WaveDirector` executes the schedule on physics ticks, resolves enemy IDs to `PackedScene` prefabs, and gives each enemy its own path follower. Paths use playfield-relative coordinates, so the same formation can be mirrored or mapped to a different playfield. The boss starts once the spawn schedule is exhausted and all wave enemies have been defeated or left the playfield. [Stage script](Levels/Level01/Level01WaveScript.cs) · [Wave director](Entities/Enemies/Spawning/WaveDirector.cs)
- **Projectile pooling.** Player, enemy, and boss weapons share a level-scoped pool through `IProjectilePool`. Each level scene declares which projectile scenes to prewarm and how many instances to create. The pool keeps a separate queue per prefab, and allocates on demand when a queue runs dry. It tracks checked-out projectiles to guard against duplicate returns and disables processing and collision on inactive instances. [Projectile pool](Entities/Projectiles/ProjectilePool.cs)
- **Player lifecycle.** `PlayableCharacter` handles movement, focus speed, buffered fire input, and respawn invulnerability. Reimu uses the focus state to tighten the weapon formation and reveal the hitbox. On death, `PlayfieldClearer` defers enemy and projectile cleanup until after the collision callback. It cancels active spawn groups and leaves future events on the stage schedule. [Player controller](Entities/PlayableCharacters/PlayableCharacter.cs) · [Playfield cleanup](Levels/Tools/PlayfieldClearer.cs)
- **Combat and stage wiring.** Godot collision layers filter hits, and `IDamageable` and `IScoreable` connect damage and scoring to the rest of the stage. Health, movement speed, and hit feedback are reusable components. The stage scene wires its player, HUD, pool, wave director, and boss through Inspector exports. The shared Level accepts any PlayableCharacter and supplies the pool before wave playback. The shared `Boss` class handles the encounter lifecycle, while Cirno supplies horizontal movement and alternates between two weapon patterns. [Stage scene](Levels/Level01/Level01.tscn) · [Level controller](Levels/Level.cs) · [Boss controller](Entities/Enemies/Bosses/Boss.cs)
- **Scene transitions.** The `SceneController` autoload starts threaded resource loading during fade-out, caches loaded scenes, and shares in-flight loads across requests. It swaps scenes on the main thread and uses the same transition flow for retries from the pause menu. Music and effects volume are saved to `user://settings.cfg`. [Scene controller](Global/Controllers/SceneController.cs) · [Audio settings](Global/Settings/Audio/AudioSettings.cs)

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for project organization, C# conventions, and Godot resource changes.

## License

[MIT](LICENSE)
