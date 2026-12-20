# Contributing

## Project structure

- `Components/` contains reusable node behavior such as health, speed, and damage feedback. `Interfaces/` defines the damage, score, and projectile-pool contracts.
- `Entities/` groups playable characters, enemies, and projectile infrastructure. Create regular enemies as inherited scenes of `Entities/Enemies/GenericEnemies/GenericEnemy.tscn`. Assign sprite frames with a non-looping `death` animation and customize the hitbox, stats, and score. For armed enemies, add a weapon scene, assign it to the root weapon field, and select the projectile on the weapon instance. Keep generic enemy weapons in `Entities/Enemies/Weapons/` and boss-specific weapons beside their bosses.
- `Levels/` connects the HUD, player, wave director, boss, and level-owned pool. Define spawn timelines in wave scripts and trajectories in path patterns. Assign the player, enemy scenes, ordered boss scenes, and projectile prewarm counts in each level scene. Enemy scene filenames without extensions must match the wave IDs. The level prepares one instance per scheduled spawn.
- `UI/` contains the HUD and menus. `Global/` holds application-wide navigation, menu audio, audio settings, and fullscreen input.

## C# conventions

Use English identifiers and documentation. Use PascalCase for types, methods, properties, constants, and enum values. Prefix interfaces with `I`, use camelCase for parameters and locals, and use `_camelCase` for private fields. Use PascalCase for private static readonly values that act as constants. Name Godot signal delegates with the `EventHandler` suffix, callbacks with an `On` prefix, and task-returning asynchronous methods with the `Async` suffix.

Match each source filename to its primary type and use a block-scoped namespace matching its directory under `NighthalkCoven.TouhouFuujinroku`. Group imports into System, external, project, and alias groups in that order, with alphabetical ordering within each group.

Use four spaces, Allman braces, UTF-8, LF endings, and a final newline. Use expression bodies for simple members. Document public contracts and protected hooks where initialization order, units, side effects, or signal timing matter.

Place `[Signal]` on the same line as its delegate declaration and `[Export]` on the same line as its field or property declaration. Place `[GlobalClass]` and `[ExportGroup]` on their own lines above the declaration.

## Local variables

Use explicit types for local declarations, loop variables and inline `out` arguments. Use `var` only when a type has no source name, such as an anonymous type. Keep the original inferred type when converting existing code. The same static type has the same runtime cost either way. This project favors seeing the type at the declaration, especially for Godot API calls and numeric calculations.

Use target-typed `new()` when it avoids repeating a long type. The three `csharp_style_var_*` rules in `.editorconfig` express this preference for explicit types.

## Member order and navigation

Use one flat [C# region](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/preprocessor-directives/preprocessor-if#defining-regions) per populated section in the order below. Skip regions when a type has only one section. Indent directives at member level and leave one blank line inside each boundary. Use the exact names below without decorative separators.

1. `Fields` includes fields and properties. Start with exports in Inspector order, then constants, then all remaining fields and properties. Within constants and again within remaining members, order by public, protected, internal, then private. Keep static members with their visibility group. Preserve initializer dependencies.
2. `Signals and Events` includes signal delegates and C# events.
3. `Constructors`
4. `Godot` contains engine callbacks in lifecycle order (`_EnterTree`, `_Ready`, `_Input`, `_ShortcutInput`, `_UnhandledKeyInput`, `_UnhandledInput`, `_GuiInput`, `_Process`, `_PhysicsProcess`, `_Draw`, `_ExitTree`).
5. `Public Methods`
6. `Protected Methods`
7. `Internal Methods`
8. `Private Methods`
9. `Nested Types`

Keep related methods together within each section. Place signal handlers with methods of the same visibility. Keep attributes and documentation attached to their declaration. Explain constraints, timing, units and side effects. Remove comments that only repeat a name or a configurable default.

```csharp
#region Public Methods

public void ResetScore() => Score = 0;

#endregion
```

## Godot changes

Move script UID sidecars with their scripts. When changing resource paths or Inspector fields, update scene references, serialized values, node paths, and signal connections together. Run `dotnet build`, import with Godot .NET, and open the scenes affected by your change.

