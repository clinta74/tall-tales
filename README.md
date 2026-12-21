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

To play-test, run `.\play` from the repository root. It builds the game, imports any newly
rendered art, and then starts the game with your own saves. Anything after `play` goes to the game,
for example `.\play --skip-intro`. The build and import take a few seconds even when nothing has
changed. They keep the game from starting on old code, or going black over art that was rendered
but not imported.

```bash
.\play
```

To try a part of the story without playing up to it, start at a checkpoint:

```bash
.\play quill
```

A checkpoint starts with the story done up to that point. The party is at the level and in the
gear they'd have by then, with a pack of supplies. There's one at each act's start and one at
each boss, up to Quill, the Hidebehind and the ending. `.\play list` lists them. Add
`--level=25` to try one at another level, or `--party=gran,sue` to choose who's on the field with
Wren. Games started this way save to their own folder (`user://checkpoint-saves`), apart from
your own saves.

The checkpoints are in `game/data/checkpoints.json`. Each one names the quest stage it's up to,
who's joined, where it starts and which region's kit it uses. Each kit's level is roughly what
clearing every map once would earn by the end of that region. Its gear is the best in that
region's shops and chests, or earlier ones. `python tools/checkpoint_kits.py` works the kits out
again after enemies, maps or shops change; the kits can also be edited by hand.

To read and review the story, run `.\storyboard` (Python 3). It builds
`builds\storyboard.html` from the game data and opens it. The page holds:

- the playthrough: act cards, then each quest's stages, each with the scene or conversation that
  finishes it
- every map by region, with a mini-map and who's there, what they say the first time and after,
  and what they say once the story has moved on
- the set pieces, written as screenplays
- every conversation, with where it's used
- the story flags, with what sets each one and what waits on it
- loose ends: unused conversations, and flags nothing sets

You can write notes on any line and tick conversations off as reviewed. These stay in your browser,
and "My notes" copies them out as Markdown. Run it again after changing the story; your notes stay.

```bash
.\storyboard
```

To build the Windows release into `builds\windows\TallTales.exe` (it needs Godot .NET's export
templates, from the editor's Editor > Manage Export Templates):

```bash
.\export
```

To build the Windows installer (`builds\TallTales-<version>-setup.exe`) from that export, with Inno
Setup 6 installed (`winget install JRSoftware.InnoSetup`). The version comes from the latest git tag
unless you give one:

```bash
.\installer 0.1.0
```

It installs for the current user (no admin prompt) with a Start menu shortcut and an uninstaller;
saves stay in AppData when it's uninstalled.

**Update check.** A release build knows its version (stamped in by the installer and the release
workflow) and shows it in the title's corner. At launch it asks GitHub once, in the background, for
the latest release; if a newer one is out, the title says so and offers *Get version x.y.z*, which
opens its release page. It gives up quietly when offline, and **Options → Updates: Off** stops it.
Development builds (`play`, `tales`) read as 0.0.0 and never check; nor do scripted runs, checkpoints
or `--no-update-check`. To see the notice in a development build, add `--fake-update=0.2.0`.

**Releases.** Pushing a version tag runs `.github/workflows/release.yml` on GitHub: it runs the tests,
downloads Godot .NET and its Windows export templates (cached after the first run), exports the
game, and publishes a GitHub release with the installer and a portable zip. A tag with a suffix
(`v0.2.0-beta.1`) makes a pre-release. Running the workflow by hand from the Actions tab builds the
same files as a downloadable artifact, without a release.

```bash
git tag v0.1.0
git push origin v0.1.0
```

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | WASD / arrow keys | Left stick / d-pad |
| Talk, read, open, advance text; help a fallen ally up | E / Enter / Space | A |
| Attack (press again during a swing for a combo) | J | X |
| Dodge | L / Shift | B |
| Tech menu (↑ ↓ to pick, tech again to use): techs, then items, then legends | K | Y |
| Switch character (previous / next) | Q / R (Tab also goes to next) | LB / RB |
| Pack: items, legends, party, tactics, quests, notebook | I | Back / Select |
| Gran's notebook | N | Right stick (press) |
| Tactics screen (how the others fight) | T | (in the pack) |
| Pause: Resume, Load, Options, Quit | Esc | Start |

With the mouse, by default (Options → Mouse sets each button): **left click** walks there (round
anything in the way; hold it to keep walking at the pointer), or goes and attacks an enemy, or walks
up to someone or something and talks to it; it also reads dialogue on. **Right click** attacks, the
**mouse wheel** picks a tech and **middle click** uses it, aimed at the pointer. Characters face and
swing eight ways.

### Battles

With **Options → Fights: Turns** (the default), every fight is a battle on the map: an enemy
spotting you, or you going at one, starts it where you stand. Enemies close by join in, the
party fans out facing them, and everyone's time gauge fills (bottom left). When one of the party's
fills, their commands come up (bottom right): **Attack**, **Techs**, **Items**, **Legends** (once
the legend gauge is full), **Guard** (half damage until their next turn) and **Run**. Up/down or the
mouse picks; then left/right (or a click) picks the target. A combo sends the pair to either side of
the target, so it's caught in the line between them. **Options → Battle time**: *Wait* stops the
battle while a command is picked; *Active* doesn't. Every blow is rolled (hit, miss or dodge) and the
animation shows the result. Bosses sweep all round and can't be run from. With *Fights: Action*,
and in the Hidebehind's stacks (its trick needs it), fights are real-time.

An enemy that spots you comes at you first; the battle starts once it's close (or as soon as you go
at one), and only the enemies close by join in. Attack is one swing: a turn is one action. How a
battle opens sets the gauges: two sides that saw each other coming start even; something that comes
at your back, or that lies in wait by nature (snakes, gators, big cats, rustlers...), ambushes you
(your gauges start empty); and creeping up on one from behind (enemies see only half as far behind
them) and going at it gets you the first strike. Hits wear down an enemy's poise (the amber bar under it, with its
health and its turn gauge); break it before its next turn and it loses that turn and takes extra
damage until it comes round again.

## Content

- **Maps:** `game/data/maps/*.json`. Each row is a string of tile symbols (listed in
  `src/TallTales.Core/Maps/TileLegend.cs`), plus spawn points, entities and exits. A building is
  written as roof rows over wall rows with doors in the bottom row (`RRRR`, `WWWW`, `WDWW`); the art
  tool renders a whole cabin for each such shape it finds, so re-run it after adding a new one
  (until then it's drawn from roof and wall tiles). `%` is the dark mouth of a tunnel. Landforms
  pile up like cliffs and nobody walks over them: `^` rock, `M` mesa, `H` a grassy hill, `J` white
  chalk; `N` is snow and `I` ice.
- **Decorations:** small pictures laid anywhere on a map, never in anyone's way
  (`tools/BlenderArt/tallart/decor.py`; `render.cmd only=decor`, then `tales --headless --import`).
  Every map is sprinkled by ground type from `game/data/decor.json` (tufts and flowers on grass,
  reeds by water, ferns under trees, cracks on dust, ripples on sand...). A map can add its own
  `"scatter"` rules (`{"on": ["Wheat"], "density": 0.3, "looks": ["popcorn"], "until": "herd_in"}`),
  put `"decor"` by hand (`{"look": "log", "at": [6.5, 11.6]}`, in tiles, anywhere), or say
  `"plain": true` to skip the defaults. "fern_2" is the second variant of a fern.
- **Dialogue:** `game/data/dialogue/*.json`, conversation id → lines.
- **Characters:** `game/data/characters.json`, playable characters (name, sprite, HP, energy).
  A map NPC with `"joins": "<character id>"` joins the party after you talk to them, then says
  its `"afterJoin"` conversation if it has one; with `"joinsAfter": "<flag>"` they only join once
  that flag is set. Whoever joins comes in at the party's highest level.
- **Enemies:** `game/data/enemies.json` (stats, speeds, sight, attack timings). Maps place them
  under `"enemies"`; they come back each time the party enters the map. A spot can be a `"pool"`
  instead of one `"kind"`, kinds by weight (`{"wolf": 5, "splinter_cat": 1}`), rolled on each
  arrival, and any spot can have a `"chance"` (0 to 1) of anything being there at all. A
  `"heavy"` enemy (a bear) hardly budges when hit and can't be lassoed. One with `"lurks": true`
  (the Hidebehind) stalks whoever you're steering from behind, where nothing can hit it; turn to
  face it and it slips behind you again, but switch who you steer and it's caught in the open for
  a moment.
- **Techs:** `game/data/techs.json` (cost, cooldown, area, effect, timings). Characters list the
  techs they know under `"techs"` in `characters.json`; a tech with two `"users"` is a combo.
  `"breaks"` (seconds) cracks the armour of whatever it hits: its defense counts half until it mends.
  `"pulls": true` hauls what it hits in to the user (Sue's lasso; bosses are too big), `"stuns"`
  (seconds) holds it still longer than a hit usually does, and `"blinds"` (seconds) leaves it
  unable to see the party, so it loses track of them and wanders off. A tech with `"versions"` (a
  list of other techs) goes off as one of them each time, never the same one twice running (Gran's
  tales); its own numbers are what a companion goes by in deciding when to use it.
- **Quests:** `game/data/quests.json`. A quest starts on a flag and each stage is done by a flag;
  rewards can teach techs. Flags come from talking (`talked:map/id`), opening (`opened:map/id`),
  joining (`joined:id`), beating one-off enemies, and `"sets"` on conversations.
- **Legends:** `game/data/legends.json`. A legend can be called once its quest is done and the
  legend gauge is full.
- **Map entities** can also have `"when"` (conversations that take over once a flag is set),
  `"hiddenIf"` (gone once a flag is set), `"showIf"` (only there once a flag is set) and `"scale"` (giants); `"obstacle"` is a kind for things
  in the way. Enemies on a map can have a `"flag"` (beaten for good) and a `"dialogue"` said after.
- **Things:** a map entity of kind `"thing"` is a prop to look at (a poster, a cage, Gran's notebook),
  drawn from the props sheet by its `"look"`, and can stand anywhere (a keelboat moored on the
  river). Any entity can `"sets"` a flag after its first conversation. A thing with `"heals"` gives
  that much HP a second to party members standing close (an apple tree grown from a seed).
- **Planting:** a seed plot is a thing that's `"hiddenIf"` its grown flag, with a `"when"` on
  `has_seeds` that sets it; what grows is a thing `"showIf"` that flag, or a map change.
- **Map changes:** a map's `"changes"` (`{"flag", "at", "rows"}`) lay a patch of tiles over it once a
  flag is set, written like the map's rows with spaces left alone: a root bridge across a creek,
  blight lifting off a field.
- **Currents:** the tiles `A` `>` `v` `<` are shallow water you can wade, flowing north, east,
  south and west; anyone standing in them, party or enemy, is carried along.
- **Weather:** a map's `"weather"` is a list of `{"kind", "flag", "until", "wind"}`, the first that
  holds winning (no `"flag"` means from the start). `"dust"` (enemies see less, and the screen goes
  brown), `"fog"` (enemies hardly see at all), `"rain"` (everyone moves slower) and `"wind"`; a
  `"wind"` of `[x, y]` pixels a second speeds up or holds back anyone walking with or against it.
- **Swinging:** a thing with `"swing": [x, y]` and `"swingWith": "<character>"` is a post: with
  that character in the party (Sue, even in reserve) using it swings everyone across to that cell;
  without them it just says its dialogue.
- **Plains and desert tiles:** `u` dust, `w` wheat, `n` sand, `V` a drop (blocks; swing across it),
  `M` mesa rock, `k` a saguaro on sand, `q` a rock on sand, `f` a fence on dust, `g` a fence on sand.
- **Mill and coast tiles:** `m` molten steel (blocks; a map change can lay `i` over it for a bridge),
  `i` iron plate, `z` cobbles, `l` a fence on cobbles, `r` a rock on cobbles, `j` marble, and two walls
  for indoors: `P` plaster over panelling (grand rooms) and `K` brick (mills).
- **Set pieces:** `game/data/setpieces.json`. A `"flashback"` puts the party away and plays the
  story as other characters (the first needs `"standIn": true` in `characters.json` to lead) until
  its `"ends"` flag is set; a `"race"` runs the keelboat race (interact to pole, left and right to
  change lanes) and sets a won or lost flag; a `"flight"` is the flying canoe (paddle, steer round
  the steeples, and land before `"dawn"` seconds are up), won or lost the same way; and `"travel"`
  just carries the party to `"to"` once its flag is set.
- **The Telling:** `game/data/tellings.json` lists the deeds the party tells at campfires, each told
  plainly, tall or taller (the flag `told:<deed>/plain`, `/tall`, `/taller`, set by the choices in its
  `"telling_<deed>"` conversation). The lead's Tall Tale (feat style `"tale"`) is made of the four
  told tallest, one blow each, harder the taller it was told.
- **Scenes:** a map's `"scenes"` play once on arrival (`{"dialogue", "flag", "after"}`).
- **Choices:** a dialogue line can end in `"choices"`: `{"text", "sets", "then"}` each.
- **Story:** `game/data/acts.json` (act cards: Tess's narration, opened by a flag) and
  `game/data/notebook.json` (Gran's tales, and what Wren finds out, each shown by a flag; `"more"`
  adds further pieces of the truth, each with its own `"found"` flag).
- **Campfires:** a map entity of kind `"camp"`; resting there restores the party and offers to save.
- **Items:** `game/data/items.json` (consumables and gear); **shops:** `game/data/shops.json`. A chest
  with `"gives"` holds an item (an NPC with one hands it over the first time you talk); an NPC with
  `"shop"` opens that shop after speaking. Characters have
  `"growth"` per level and `"starts"` gear; enemies have `"xp"`, `"money"` and a `"drop"`.
- **Legends:** a feat's `"style"` is `"timber"`, `"quake"`, `"orchard"`, `"flood"`, `"weather"`
  (lightning twice, then fog), `"cyclone"` (a twister ridden across the field), `"pour"` (molten steel,
  then a wall of bars), `"wave"` (a tidal wave off the sea) or `"tale"` (see the Telling); a legend's
  name can be `"{lead}"`; `"heal"` and
  `"shield"` (seconds) look after the party as well as, or instead of, hitting the enemies, and
  `"blind"` (seconds) leaves every enemy it hit unable to see the party.
- **Light:** a map can have an `"ambient"` colour (`"#3e3c58"` for a tunnel), and `"lighting"`
  changes it while a story flag holds (`{"flag", "until", "ambient"}`: night over the Crossroads); campfires glow, and on a
  dark map the party carries a lantern.
- **World map:** `game/data/world.json` (regions, where they sit, how they open, roads). A map exit
  with `"to": "world"` opens it.
- **Saves** go in `user://saves/slot1.json` to `slot3.json` (on Windows,
  `%APPDATA%\Godot\app_userdata\Tall Tales\saves`); the options (volumes, text speed, display,
  rebound keys) go in `user://settings.cfg`.
- **Portraits:** `game/data/portraits.json` says whose portrait shows beside a speaker's lines
  (speaker name to a look; a party member is found by name first). The pictures are
  `game/assets/portraits/<look>.png`, rendered by the art tool.
- **Music:** `game/data/music.json` says which track plays on which map (`"maps"`, `"default"`,
  `"after"` a flag), on the title (`"title"`, also the act cards) and while a boss is after the party
  (`"boss"`).
- **Buildings:** a map's `"buildings"` says how its houses are built: `"cabin"` (the default),
  `"sod"`, `"brick"` or `"clapboard"`. A door with an exit on it, or on its doorstep, leads inside and is
  drawn standing ajar; every other door is drawn shut, and trying one says so (`"door_shut"` in
  `tutorial.json`, one line picked at random). Each house is one of four variants (porch, dormers, flower boxes,
  paint), picked from its map and place so neighbours differ. An exit with `"sign": "shop"` hangs a
  shop sign (a money bag) by the door it goes in at.
- **Indoor tiles:** `t` a table, `C` a length of counter (a row joins up), `G` store shelves, `e` a
  barrel, `F` a fireplace (all on floor), `U` a rug, with `h` bookshelves, `S` a stove, `B` a bed and
  `c` a chair as before.
- Broken references (an exit to a missing map, an unknown conversation or character) are reported at launch
  and fail the `Shipped_game_data_is_consistent` test.

## Tools

**Font.** The pixel font is drawn by hand in `tools/BlenderArt/font.py` (glyphs as rows of `#`) and
written as a BMFont into `game/assets/fonts`; the theme there makes it the default, drawn at whole
multiples only (size 9 at 1x, 18 or more at 2x). Run it with any Python that has numpy:

```bash
python tools/BlenderArt/font.py
```

**Music and sound.** `tools/Audio/synth.py` synthesises every sound effect (chip-style square,
triangle and noise voices) and holds every tune, written out note by note with its instruments and
feel; `tools/Audio/music.py` plays the tunes at 44.1 kHz stereo on fiddle, whistle, banjo, guitar,
upright bass and music box, with swing, a room reverb and every tune levelled the same, into
`game/assets/audio`. Add `only=trail,hit` to redo some:

```bash
python tools/Audio/synth.py
```

**Voices.** Every line of dialogue is spoken, except the lead's own: Tess reads the narration and the
act cards (it's her story), and everyone else speaks their own lines. `game/data/voices.json` casts
them: each speaker gets a Kokoro voice (or a blend of two) and a speed, a legend in disguise keeps
their own voice, and `"say"` respells words the voices get wrong. `tools/Voice` makes the clips with
Kokoro (text to speech) and checks them with Whisper (speech to text), both run in Familiar's
Docker setup. It writes one small Ogg file per line into `game/assets/voice`, named by the speaker
and the words, so an edited line is simply silent until it's voiced again; it only voices new and
changed lines and removes clips nothing says any more. The data check fails if anyone who speaks
has no voice. **Options → Voices** turns them off. Lines that name the lead are only spoken while
the lead keeps their own name.

```powershell
cd ..\familiar; docker compose --profile speech up -d tts stt; cd ..\tall-tales
dotnet run --project tools/Voice -- make
dotnet run --project tools/Voice -- check
.\tales --headless --import
```

`make --only=Paul*` voices one cast member (or conversations matching), `--force` voices everything
again, and `check` writes `builds\voice-check.txt`: the lines Whisper didn't hear as written, and the
words it most often heard wrong (candidates for `"say"`).

All the art is made by `tools/BlenderArt`, which runs in Blender (4.2 or later) without opening a
window. Characters, critters, trees, rocks and props are modelled from simple shapes in code, toon-shaded
and rendered at the game's camera angle. People and critters are rigged (hips, waist, neck,
shoulders, elbows, knees; heads, legs and tails) and posed through a breathing idle, an 8-frame walk,
an attack, a cast, a flinch and lying down, in all four facings. Every render is turned into pixel art (each texel takes the commonest
colour in its block, with a dark outline). Ground tiles are painted with numpy so they tile seamlessly.
It writes the character sheets, `tilesets/ground.png` and `objects.png` with JSON manifests the game
reads, `sprites/props/props.png`, a house for every building shape in the maps in that map's style
(`sprites/buildings`), and a dialogue portrait for every person (`portraits`):

```bash
tools/BlenderArt/render.cmd
```

It also paints the world map (`worldmap/worldmap.png`), an engraved map of North America from about
1800, and writes the projection it used (`worldmap.json`); regions in `world.json` are placed by
longitude and latitude through it.

Add `only=lead,ground` to redo just some sheets or atlases (`ground`, `objects`, `props`, `buildings`,
`worldmap`, `portraits`, or a look's name). Set `BLENDER` if Blender isn't in the usual place. To try changes without touching the game, render
loose images and a blown-up contact sheet into a folder:

```bash
blender -b --factory-startup -P tools/BlenderArt/render.py -- some/folder preview only=lead,oak
```

Drive the game with scripted input and take screenshots. Steps are `action:seconds` (hold),
`action` (tap), `wait:seconds`, `shot:path.png`, `join:character`, `goto:map/spawn`, `say:conversation`,
`place:x/y` (put the party on a tile), `hurt:character/amount`, `ko:character`, `wipe`,
`flag:name`, `unflag:name`, `gauge:amount`, `smite:power` (hit every enemy), `give:item`, `money:amount`, `xp:amount`,
`where` (print the leader's position), `name:Name` (rename the lead), `read` (read whatever's being
said through to the end, taking the first answer to any choice) and `quit`. Add `--save-dir=path` to keep test
saves out of the real save folder, and `--skip-intro` to skip the opening card and naming.
`tools\play-steps.ps1 -Steps "..."` (with `-Intro` to keep the title, and `-Extra` for more game
arguments, such as `--fake-update=0.2.0`) does all that and runs the game in the background (a small
window that never takes the keyboard focus), so you can keep working while it plays:

```bash
.\tales -- --steps=wait:1,move_right:1,interact,wait:1,shot:C:/temp/shot.png,quit
```
