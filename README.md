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
| `tools/` | Content tooling (placeholder art generator) |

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

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | WASD / arrow keys | Left stick / d-pad |
| Talk, read, open, advance text | E / Enter / Space | A |
| Switch character (previous / next) | Q / R (Tab also goes to next) | LB / RB |
| Pause | Esc | Start |

Attack (J), tech (K) and dodge (L/Shift) are bound already but do nothing until later phases.

## Content

- **Maps:** `game/data/maps/*.json`. Each row is a string of tile symbols (listed in
  `src/TallTales.Core/Maps/TileLegend.cs`), plus spawn points, entities and exits.
- **Dialogue:** `game/data/dialogue/*.json`, conversation id → lines.
- **Characters:** `game/data/characters.json`, playable characters (name, sprite, HP, energy).
  A map NPC with `"joins": "<character id>"` joins the party after you talk to them.
- Broken references (an exit to a missing map, an unknown conversation or character) are reported at launch
  and fail the `Shipped_game_data_is_consistent` test.

## Tools

Redraw the placeholder art (tileset, character sheets, props):

```bash
dotnet run --project tools/PlaceholderArt -- game/assets
```

Drive the game with scripted input and take screenshots. Steps are `action:seconds` (hold),
`action` (tap), `wait:seconds`, `shot:path.png`, `join:character`, `goto:map/spawn`,
`place:x/y` (put the party on a tile) and `quit`:

```bash
.\tales -- --steps=wait:1,move_right:1,interact,wait:1,shot:C:/temp/shot.png,quit
```
