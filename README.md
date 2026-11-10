# Tall Tales

A real-time action RPG set in a mythical United States, where the party does quests for folk legends
like Paul Bunyan and John Henry and can then summon them for great feats.

The plan, feature list and progress are kept in [docs/plan.md](docs/plan.md).

## Layout

| Path | What's there |
|---|---|
| `game/` | Godot 4.7 (.NET) project: scenes, scripts, data, assets |
| `src/TallTales.Core/` | Game rules in plain C# with no Godot references |
| `src/TallTales.Core.Tests/` | xUnit tests for Core |
| `docs/` | Plan and design notes |
| `tools/` | Build and content tooling (empty for now) |

## Requirements

- Godot 4.7 **.NET** build (`winget install GodotEngine.GodotEngine.Mono`)
- .NET 8 SDK

## Common commands

Start Godot through `tales.cmd`, not winget's `godot` alias. Godot .NET looks for its
`GodotSharp` folder next to the executable it was launched as, so launching it through the alias
fails with **".NET: Assemblies not found"**. `tales.cmd` resolves the alias to the real executable
(or uses `GODOT` if set).

```bash
.\tales
```

```bash
.\tales --
```

```bash
dotnet build game/TallTales.sln
```

```bash
dotnet test src/TallTales.Core.Tests
```

The first command opens the editor, and `.\tales --` runs the game.
