# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Tall Tales is an action RPG on a mythical North American map, built with Godot 4.7 **.NET** (C#,
net8.0) on Windows. The README covers controls, content formats and tools in depth;
`docs/plan.md` holds the design, the phase roadmap, a **decisions log** and a **progress log**;
`docs/playtest.md` holds play-test notes as numbered entries (`PT-21`); `docs/story.md` and
`docs/legend-tales.md` are the story outline and the legends' regions.

## Commands

Run from the repository root (PowerShell). Always launch Godot through `tales.cmd`, never winget's
`godot` alias: Godot .NET started through the alias fails with ".NET: Assemblies not found".

```powershell
dotnet build game/TallTales.csproj                     # game + Core
dotnet test src/TallTales.Core.Tests                   # all Core tests
dotnet test src/TallTales.Core.Tests --filter "FullyQualifiedName~WorldTests"   # one class
dotnet test src/TallTales.Core.Tests --filter "FullyQualifiedName~Shipped_game_data_is_consistent"  # one test
.\play                     # build, import art, run with the real saves (anything after goes to the game)
.\play quill               # start at a checkpoint (game/data/checkpoints.json); .\play list
.\tales                    # open the editor; .\tales -- runs the game; .\tales --headless --import
.\storyboard               # builds builds\storyboard.html: every quest, conversation, flag (Python 3)
dotnet run --project tools/Voice -- make    # voice new/changed lines with Kokoro (familiar's Docker: tts); then import
dotnet run --project tools/Voice -- check   # Whisper (familiar's stt) lists clips that didn't come out as written
.\export                   # Windows export into builds\windows
.\installer 0.3.0          # export + Inno Setup installer into builds\
```

Both projects build with **0 warnings**; keep it that way.

**After rendering art** (`tools/BlenderArt/render.cmd`), run `.\tales --headless --import` and
rebuild before launching, or the game window comes up black. `play.cmd` does both.

**Voices:** `game/data/voices.json` casts every speaker (the data check fails if one speaks with no
voice). Clips are `game/assets/voice/<VoiceCast.ClipId>.ogg`, keyed by speaker + text, so editing a
line silences it until `tools/Voice -- make` runs again (it needs familiar's `tts` container up:
`docker compose --profile speech up -d tts stt` in `..\familiar`). After making clips, import.

**Releases:** pushing a `v*` tag runs `.github/workflows/release.yml` (tests, Godot download,
export, installer and zip, GitHub release). The version reaches the game through the `GameVersion`
MSBuild property (`installer.cmd` sets it); unstamped builds are 0.0.0 and skip the update check.

## Scripted runs (checking a change in the running game)

`DevTools` (autoload) runs comma-separated steps given as `--steps=...` after `--`: input actions
(`move_right:0.8`, `interact`), `wait:s`, `shot:path.png`, `read`, `quit`, and dev commands
handled in `GameRoot` (`goto:map/spawn`, `place:x/y`, `flag:name`, `join:id`, `spawnnear:kind/dx/dy`,
`battle:...`, `give:item`, `where`...). The full list is in the README and `DevTools.cs`. Use
`tools\play-steps.ps1 -Steps "..." [-SaveDir dir] [-Intro] [-Extra args]`: it writes a temporary
`game\override.cfg` so the window is small and **never takes keyboard focus**, keeps test saves
apart, and plays silently. `DevTools.Log` prints only during scripted runs (flags set are logged
as `[dev] flag ...`). When stopping a game process, stop it by PID (ones whose command line has
`--steps=`); never kill every Godot process, since the user may be playing or editing.

## Architecture

**Core vs game.** `src/TallTales.Core` is plain C# with no Godot references and is unit tested
(`TallTales.Core.Tests`, xUnit, `InternalsVisibleTo`). If something can be decided without a frame,
a node or a physics body, it goes in Core with a test; `game/scripts` reads input, moves bodies,
animates and asks Core what happens. UI is mostly built in code (`Ui.Label`, `Ui.Window`), not
scenes.

**Data-driven content.** Nearly all content is JSON (with comments and trailing commas) in
`game/data`: maps (tile-symbol rows plus spawns, entities, exits, enemies), dialogue, characters,
enemies, techs, items, shops, quests, legends, acts, set pieces, tellings, the world map, the
notebook, checkpoints. Each kind has a `*Book` in Core that parses it. The `GameData` autoload loads
everything at startup; `GameContent` is the same set loaded for checking.

**WorldCheck.** `WorldCheck.Problems(GameContent)` cross-checks all data: exits lead to real
spawns, dialogue and flags referenced exist, every deed can be told, and more.
`WorldTests.Shipped_game_data_is_consistent` loads the real `game/data` and asserts no problems,
so **any data edit should be followed by `dotnet test`**. Add a WorldCheck rule when adding a new
kind of reference.

**Story runs on flags.** World state is a set of string flags (`GameData.Flags`; `GameRoot.SetFlag`
is the one place they're set, and setting one can open an act card or start a set piece).
Conventions: `talked:map/id` (first talk with an entity), `opened:map/id` (chests), `joined:<character>`, `seen:...`
(map scenes), `defeated:...` (enemies with an explicit `"flag"`), `told:<deed>/plain|tall|taller`
(the Telling). A quest starts on its `start` flag and each stage is done on its `done` flag. Entities pick their dialogue from `when` branches
(first matching flag wins), else first-talk dialogue, then `repeat`; a choice's `sets` fires only
on first talk. `{lead}` is the only dialogue placeholder (the renamable lead, Wren, they/them).

**Set pieces** (`setpieces.json`) are scripted sequences of kinds `show` (say, walk, face, act,
set, wait, shake, sound...), `steel`, `all`, `flashback`, `race`, `flight`, `travel`, `griddle`,
each started by a flag and played by `GameRoot`.

**GameRoot** (`game/scripts/GameRoot.cs`) is the main scene: party, camera, UI layers, map loading
and travel, interactions, flags, quests, XP, saves, checkpoints and the dev-step commands.
Autoloads: `Controls` (input map and input locks), `GameData`, `DevTools`, `Sound`, `Settings`
(`user://settings.cfg`).

**Battles.** Fights default to turn-based battles on the map (`Settings.Fights`): `BattleDirector`
(game) drives `BattleClock` gauges and turns from Core's `Combat`; the Hidebehind's lurker maps
force real-time fights. `EnemyBrain` (Core) is the real-time enemy AI.

**Display.** 640×360 base, integer scaling, nearest filtering; 16-unit tiles in logic, art at 32
texels a tile behind a 2× camera. All art is generated by `tools/BlenderArt` (Blender, headless)
and `tools/Audio` (Python); don't hand-edit generated assets.

## Working conventions

- Commit finished pieces straight to `main`; **push only when asked**.
- Record notable choices in `docs/plan.md`'s decisions log, and add a `PT-n` entry to
  `docs/playtest.md` for player-visible changes (what was built, how it was checked, what to try).
- Docs, comments and in-game text use plain, conversational prose; keep that voice.
- Quest log order follows `quests.json` order, so don't reorder that file for story order (the
  storyboard works out story order itself).
