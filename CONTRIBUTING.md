# Contributing

## Project structure

- `Components/` contains reusable node behavior such as health, speed, and damage feedback. `Interfaces/` defines the damage, score, and projectile-pool contracts.
- `Entities/` groups playable characters, enemies, and projectile infrastructure. Give each regular enemy its own `[GlobalClass]` subclass of `GenericEnemy` and attach it to the root of its matching scene. Keep generic enemy weapons in `Entities/Enemies/Weapons/` and boss-specific weapons beside their bosses.
- `Levels/` connects the HUD, player, wave director, boss, and level-owned pool. Define spawn timelines in wave scripts and trajectories in path patterns. Assign the player, enemy scenes, ordered boss scenes, and projectile prewarm counts in each level scene. Enemy scene filenames without extensions must match the wave IDs. The level prepares one instance per scheduled spawn.
- `UI/` contains the HUD and menus. `Global/` holds application-wide navigation, menu audio, audio settings, and fullscreen input.

## C# conventions

Use English identifiers and documentation. Use PascalCase for types, methods, properties, constants, and enum values. Prefix interfaces with `I`, use camelCase for parameters and locals, and use `_camelCase` for private fields. Use PascalCase for private static readonly values that act as constants. Name Godot signal delegates with the `EventHandler` suffix, callbacks with an `On` prefix, and task-returning asynchronous methods with the `Async` suffix.

Match each source filename to its primary type and use a block-scoped namespace matching its directory under `NighthalkCoven.TouhouFuujinroku`. Group imports into System, external, project, and alias groups in that order, with alphabetical ordering within each group.

Use four spaces, Allman braces, UTF-8, LF endings, and a final newline. Use expression bodies for simple members. Document public contracts and protected hooks where initialization order, units, side effects, or signal timing matter.

Place `[Signal]` on the same line as its delegate declaration and `[Export]` on the same line as its field or property declaration. Place `[GlobalClass]` and `[ExportGroup]` on their own lines above the declaration.

## Member order

1. Signals and events
2. Constants
3. Static properties and fields
4. Exported properties and fields, grouped for the Inspector
5. Instance properties
6. Instance fields
7. Constructors
8. Godot lifecycle overrides
9. Public methods
10. Protected methods
11. Internal methods
12. Private methods
13. Private nested types

Within each category, use public, protected, internal, then private accessibility. Preserve Inspector group order and initializer dependencies. Keep related methods together within their accessibility group. Order Godot callbacks as `_EnterTree`, `_Ready`, `_Input`, `_ShortcutInput`, `_UnhandledKeyInput`, `_UnhandledInput`, `_GuiInput`, `_Process`, `_PhysicsProcess`, `_Draw`, and `_ExitTree`.

## Godot changes

Move script UID sidecars with their scripts. When changing resource paths or Inspector fields, update scene references, serialized values, node paths, and signal connections together. Run `dotnet build`, import with Godot .NET, and open the scenes affected by your change.

