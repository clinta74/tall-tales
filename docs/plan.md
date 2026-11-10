# Tall Tales — Plan & Progress

Working title. A real-time action RPG set in a mythical United States, where the legends of
American folklore are real people living along the roads, rails and rivers. The player leads a
small party through quests for those legends; each legend whose quest is finished can be summoned
for a **Great Feat** and teaches the party new **Legend Techs**.

Built with Godot 4.7 (.NET) and C#. Rules live in `src/TallTales.Core` (plain C#, unit tested);
Godot nodes in `game/` turn those rules into something you can see and play.

**Status key:** `[ ]` not started · `[~]` in progress · `[x]` done · `[-]` dropped (say why)

---

## Pillars

1. **Fights happen on the map.** No battle screen and no transition. Enemies are on the field,
   and the party fights where it stands, in real time.
2. **One hand on the party.** The player steers one character, and the others fight beside them
   on their own. The player can swap which character they steer at any moment, mid-fight included.
3. **Companions you can direct.** A tactics screen sets how each companion behaves: how
   aggressive they are, who they go after, when they heal, when they back off.
4. **Legends are the reward.** Quests for folk heroes are the spine of the game. Finishing one
   unlocks a summon and new techs, so every legend changes how you fight.

## Core loop

Explore a region → meet its legend → do their quest (fights, errands, a set-piece) → earn the
legend's favour → summon them in battle, learn their techs → the next region opens.

---

## Systems design (first pass, to be revised as it's built)

### Party
- One **lead** (the protagonist, always in the party) plus **companions** who join through the story.
- **Active party of 3** on the field; the rest wait in reserve and can be swapped in outside combat.
- The other two follow the one you're steering along a breadcrumb trail, the way a top-down party
  walks single file through towns and dungeons.
- **Switch control** with one button (next/previous), live in combat. The character you leave is
  handed to the AI on their current tactics, and the camera moves to the new one.

### Real-time combat
- Every character has a basic attack combo, a dodge/guard, and assigned techs.
- Hitboxes and hurtboxes on attacks; brief invulnerability after a hit; knockback.
- **Energy** (a resource for techs) refills over time and from landing hits. Techs also have cooldowns.
- A character at 0 HP is knocked out, not dead; they can be revived with items or techs. The game is
  over when the whole active party is down.
- **Combo techs:** two or three party members standing near each other, with the right techs
  learned, can trigger a joint attack that costs both of them.

### Companion AI & tactics screen
- **Aggression** per companion, one of five settings:
  - *Reckless*: always closing, spends energy freely, ignores its own HP
  - *Aggressive*: closes to melee, uses techs whenever they are ready
  - *Balanced* (default)
  - *Defensive*: stays near the leader, attacks what comes close, guards more
  - *Passive*: follows only, never starts a fight (for sneaking or saving energy)
- **Target priority:** nearest · weakest · strongest · whatever the leader is hitting · whatever is attacking the leader
- **Support rules:** heal anyone under N% HP · revive when someone is down · save energy for combos
- **Retreat threshold:** back off and guard when below N% HP
- These rules live in Core as plain data plus a decision function, so they can be unit tested
  without Godot.

### Legends (summons & techs)
- Each legend has: a home region, a quest line, a **Great Feat** summon, and 1–3 **Legend Techs**
  they teach to particular party members.
- **Legend gauge:** fills from fighting. A full gauge spends on one Great Feat, a short cinematic
  attack across the whole screen. One gauge serves every legend, so you choose which to call.
- Legend Techs go into a character's tech slots like any other tech, and some open new combo techs.

### Legend roster (draft)
| Legend | Region | Great Feat (summon) | Legend Techs (ideas) |
|---|---|---|---|
| **Paul Bunyan** & Babe the Blue Ox | Northwoods (MN/WI) | *Timber!*: fells a forest across the field; Babe stampedes through | Axe sweep (wide cleave), Blue Ox charge |
| **John Henry** | Appalachian Rail (WV) | *Steel-Drivin'*: hammers a tunnel through the earth, quaking every enemy | Hammer drive (armor break), Steam-beater (rapid strikes) |
| **Pecos Bill** | Southwest plains (TX) | *Rides the Cyclone*: lassos a tornado and drags it across the field | Lasso pull, Rattlesnake whip |
| **Johnny Appleseed** | Ohio Valley | *Orchard Bloom*: an orchard grows up and heals and protects the party | Seed scatter (regen field), Apple toss |
| **Old Stormalong** | New England coast | *Tidal Wave*: his clipper sails in on a flood | Anchor throw, Squall |
| **Joe Magarac** | Steel Valley (PA) | *Molten Pour*: a river of steel | Bent-bar guard, Rail forge |
| **Annie Christmas** | Mississippi Delta | *River Rush*: her keelboat floods the field | Pole vault strike, Tow line |
| **Febold Feboldson** | Great Plains (NE) | *Weather-Maker*: fog, drought or rain, as the fight needs | Fog bank (blind), Dust devil |
**More legend candidates** (source:
[Folklore of the United States § Tall tales](https://en.wikipedia.org/wiki/Folklore_of_the_United_States#Tall_tales)):
| Figure | Region | Hook | Use |
|---|---|---|---|
| **Johnny Kaw** | Kansas | Mythical settler whose deeds shaped the Kansas landscape and planted its wheat and sunflowers | Legend for the plains (pair with or swap for Febold) |
| **High John the Conqueror** | The South (African-American folklore) | Trickster hero who always slips free and outwits his captors | Legend; trickster techs (evade, misdirect). Handle with care and respect |
| **Mike Fink** | Ohio / Mississippi rivers | "King of the keelboaters," a river brawler | Rival who turns ally on the river (with Annie Christmas) |
| **Cordwood Pete** | Northwoods | Paul Bunyan's younger brother | Companion candidate or side quest in the Northwoods |
| **Jigger Johnson** | Northern New England | Logger who caught bobcats alive with his bare hands | Minor NPC / side quest (real person) |
| **Casey Jones** | Illinois Central line, Mississippi | Engineer who stayed on his train to save his passengers | Rail-region legend or summon cameo (real person) |
| **Molly Pitcher** | Monmouth (NJ) | Carried water to soldiers, then took a place at the cannon | Support legend: healing, artillery (probably a composite figure) |
| **Rip Van Winkle**, **Headless Horseman** | Catskills / Hudson Valley | Washington Irving's stories | Hudson Valley NPC / boss (literary, public domain) |
| Davy Crockett, Daniel Boone, Calamity Jane, Annie Oakley | Frontier | Real frontier figures who became legends | Cameos at most (see note below) |

- **Real people:** prefer legendary and fictional figures for summons. Use historical people only
  as their legend versions, in cameos, and leave out the darker real-life details.
- **Enemies:** the **Fearsome Critters** of logging-camp folklore: hodag (northern WI), hidebehind,
  squonk, snallygaster, splintercat, agropelter, axehandle hound, sidehill gouger, hoop snake,
  joint snake, wampus cat, cactus cat, teakettler, gumberoo, hugag, goofus bird, jackalope.
- **Regional bosses / cryptids:** Jersey Devil (Pine Barrens), Mothman (Point Pleasant, WV), Champ
  (Lake Champlain), Chessie (Chesapeake Bay), Nain Rouge (Detroit), Old Black Eyes (the spectral
  hound of the Black Mountains, NC, banished by pinning its picture to a tree and shooting it, a
  ready-made puzzle boss), Bigfoot (Pacific Northwest).
- **Sensitivity:** keep to tall-tale and settler folklore. Don't use sacred Indigenous figures
  (e.g. Wendigo, Thunderbird) as enemies or summons without real consultation.

### World
- A mythical US where every region is drawn bigger than life: the woods, the rails, the river,
  the plains, the coast.
- **Tutorial region:** a frontier crossroads town and the woods beside it, the starting point
  before the Northwoods.

---

## Architecture

```
src/TallTales.Core         plain C#, no Godot references; unit tested
  Stats/                   HP, energy, attributes, levels, damage formulas
  Combat/                  attacks, hit resolution, status effects, KO/revive
  Party/                   roster, active party, leader switching rules
  Tactics/                 aggression and rule settings, AI decision function
  Legends/                 legend definitions, favour, summon gauge, tech grants
  Quests/                  quest state machines, objectives, flags
  Save/                    save data model and serialization
game/                      Godot project (TallTales.csproj references Core)
  scripts/Autoload/        singletons: game state, scene router, input mode
  scripts/Actors/          character body, movement, animation driver
  scripts/Party/           follow trail, leader switching, party controller
  scripts/Combat/          hitbox/hurtbox nodes, damage numbers, enemy brains
  scripts/Maps/            map loader, transitions, spawn points, camera bounds
  scripts/Interaction/     interactables, NPC talk, signs, chests
  scripts/UI/              HUD, dialogue box, menus, tactics screen
  scenes/                  .tscn files mirroring the script folders
  data/                    JSON content: characters, enemies, techs, legends, quests, dialogue
  assets/                  sprites, tilesets, portraits, audio, fonts
```

**Rule of thumb:** if it can be decided without a frame, a node or a physics body, it belongs in
Core and gets a test. Godot code reads input, moves bodies, plays animations and asks Core what
happens.

**Display:** 640×360 base resolution, scaled up by whole numbers to the window (1920×1080 by
default), nearest-neighbour filtering, pixel snapping. Top-down 2D with 16×16 tiles.

---

## Roadmap

### Phase 0: Scaffold
- [x] Folder structure (`game/`, `src/`, `docs/`, `tools/`)
- [x] Godot 4.7 .NET project, 640×360 pixel-art display settings
- [x] `TallTales.Core` library + xUnit test project, all in one solution
- [x] Plan file (this document)
- [~] Git repo (initialised on `main`) + first commit
- [x] Builds cleanly, imports and runs headless in Godot
- [x] `tales.cmd` launcher (works around ".NET: Assemblies not found" from winget's symlink)

### Phase 1: Tutorial map & character control ← **current**
Goal: walk one character around a small hand-built map with proper collision and camera.
- [ ] Input map: move (WASD / arrows / left stick), attack, tech, dodge, interact, switch next/prev, menu
- [ ] Placeholder art: 16×16 tileset (grass, path, trees, water, fence, building) and a 4-direction character sheet
- [ ] `PlayerCharacter` (CharacterBody2D): 8-way movement, accel/decel, facing, walk/idle animation
- [ ] Tutorial map scene: TileMapLayers (ground, decor, collision), y-sorting so characters pass behind trees
- [ ] Camera2D following the steered character, clamped to map bounds, smoothed
- [ ] Interactables: sign, NPC with a short dialogue, chest
- [ ] Dialogue box (text that types out, advance/skip, speaker name, portrait slot)
- [ ] Map exits/transitions (tutorial town ↔ woods) with spawn points
- [ ] Pause menu shell (resume / quit)

### Phase 2: Party & leader switching
- [ ] Party model in Core (roster, active 3, leader index) + tests
- [ ] Followers trail the leader along a breadcrumb path and bunch up when the leader stops
- [ ] Switch control live (next/prev); camera hand-off; the character you left goes to the AI
- [ ] A companion joins in the tutorial (scripted join event)
- [ ] Party HUD: portraits, HP/energy bars, which character you're steering

### Phase 3: Real-time combat core
- [ ] Stats & damage formulas in Core + tests
- [ ] Hitbox/hurtbox components; basic 3-hit attack combo per character
- [ ] Dodge/guard, invulnerability after a hit, knockback, hit-stop
- [ ] Damage numbers and hit flash
- [ ] Enemy base: wander → notice → chase → attack → recover; first critter (jackalope)
- [ ] KO, revive, party wipe → game over / retry
- [ ] Tutorial fight: jackalopes in the woods

### Phase 4: Companion AI & tactics screen
- [ ] Tactics model in Core (aggression, target priority, support rules, retreat) + tests
- [ ] AI brain that runs a companion from those settings
- [ ] Tactics screen UI (per companion, editable in the pause menu and during fights)
- [ ] Tutorial step that teaches switching and tactics

### Phase 5: Techs & energy
- [ ] Tech definitions as data (cost, cooldown, range, area, effect)
- [ ] Energy resource, tech slots per character, tech input (quick-select)
- [ ] First single techs for the lead and the first companion
- [ ] Combo techs (2-person) with the proximity + readiness check

### Phase 6: First legend (vertical slice): Paul Bunyan
- [ ] Quest system in Core: objectives, flags, state machine + tests
- [ ] Paul Bunyan NPC + quest line in the Northwoods edge
- [ ] Legend gauge + summon input + *Timber!* Great Feat cinematic
- [ ] Legend Tech grant (Axe sweep) on quest completion
- [ ] Boss: a hodag

### Phase 7: Progression
- [ ] XP & levels, stat growth
- [ ] Equipment (weapon, armor, charm) and inventory
- [ ] Items (heal, revive, energy), shop NPC
- [ ] Save/load (slots, save points)

### Phase 8: World
- [ ] World map / region travel
- [ ] Second legend: John Henry (Appalachian Rail)
- [ ] Remaining regions and legends from the roster

### Phase 9: Presentation
- [ ] Final art direction, character portraits
- [ ] Music and SFX
- [ ] Title screen, options (rebinding, volume, display)
- [ ] Export pipeline (Windows build)

---

## Decisions log
| Date | Decision | Why |
|---|---|---|
| 2026-11-10 | Godot 4.7 .NET, net8.0, Core library + tests split | Same setup as tube-runner; rules testable without the engine |
| 2026-11-10 | Real-time combat on the map, no battle transition | Core pillar from the brief |
| 2026-11-10 | Active party of 3, switchable leader | One lead and two companions on screen; switching is a core pillar |
| 2026-11-10 | 640×360 base, integer scaling, 16×16 tiles | Pixel-art look that scales cleanly to 1080p/1440p/4K |

## Open questions
- Final game name?
- Who is the lead character, and who are the first companions? (Original characters, or
  legends' kin, e.g. Slue-Foot Sue?)
- Should the dodge be a dash, a roll, or a guard button?
- Art: draw our own pixel art, or start with a CC0 placeholder pack?
- Gamepad first or keyboard first for the default control layout?

## Progress log
- **2026-11-10**: Project scaffolded: folder tree, Godot .NET project, Core + tests, this plan.
  Legend roster widened from the Wikipedia US folklore page.
