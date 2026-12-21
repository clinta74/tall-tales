# Tall Tales — Plan & Progress

Working title. A real-time action RPG set in a mythical United States, where the legends of
American folklore are real people living along the roads, rails and rivers. The player leads a
small party through quests for those legends; each legend whose quest is finished can be summoned
for a **Great Feat** and teaches the party new **Legend Techs**.

Built with Godot 4.7 (.NET) and C#. Rules live in `src/TallTales.Core` (plain C#, unit tested);
Godot nodes in `game/` turn those rules into something you can see and play.

Playtest notes, and what's become of each, are in [`playtest.md`](playtest.md).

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
  Maps/                    map file format, tile rules, entity interactions, cross-map checks
  Dialogue/                conversation book
  Movement/                facing rules
game/                      Godot project (TallTales.csproj references Core)
  scripts/GameRoot.cs      main scene: party, camera, map loading and travel, interactions
  scripts/Autoload/        Controls (input + locks), GameData (maps, dialogue, flags), DevTools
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
default), nearest-neighbour filtering, pixel snapping. Top-down 2D with 16×16-unit tiles, seen
through a 2× camera, with art drawn at 32 texels a tile (so one texel is one pixel).

---

## Roadmap

### Phase 0: Scaffold
- [x] Folder structure (`game/`, `src/`, `docs/`, `tools/`)
- [x] Godot 4.7 .NET project, 640×360 pixel-art display settings
- [x] `TallTales.Core` library + xUnit test project, all in one solution
- [x] Plan file (this document)
- [x] Git repo on `main` + first commit
- [x] Builds cleanly, imports and runs headless in Godot
- [x] `tales.cmd` launcher (works around ".NET: Assemblies not found" from winget's symlink)

### Phase 1: Tutorial map & character control ✅
Goal: walk one character around a small hand-built map with proper collision and camera.
- [x] Input actions with keyboard and gamepad defaults: move, interact, attack, tech, dodge, switch next/prev, menu (`Controls` autoload)
- [x] Placeholder art drawn by `tools/PlaceholderArt`: 14-tile field tileset, 5 character sheets (4 facings × 4 walk frames), props
- [x] `PartyMember` (CharacterBody2D): 8-way movement, accel/decel, 4-way facing that holds steady on diagonals, walk/idle animation
- [x] Maps are JSON files of tile symbols (`game/data/maps`) built into a ground TileMapLayer and a y-sorted object layer at load time; characters walk behind tree canopies
- [x] Camera follows the steered character, clamped to the map and centred on small maps, with physics interpolation for smooth motion
- [x] Interactables: NPCs (turn to face you), signs, chests (open once, remembered); different text the first time vs. after
- [x] Dialogue box: text types out, interact finishes the line then advances, speaker name, blinking ▼ when a line is done
- [x] Map exits with fades and spawn points: Crossroads ↔ Whisperpine Woods; area name shown on arrival
- [x] Pause menu shell (resume / quit)
- [x] Load-time checks: every map, exit, spawn, conversation and NPC look is checked on startup and in a unit test
- [x] `DevTools`: scripted input and screenshots (`tales -- --steps=…`) for checking changes without playing by hand
- [-] Dialogue portrait slot: moved to Phase 14 (Presentation); there are no portraits to show yet

### Phase 2: Party & leader switching ✅
Goal: a companion joins and walks with you, and you can take control of either of you at any time.
- [x] Party model in Core: roster, active 3 plus reserve, leader index, switching that skips anyone knocked out, swapping reserve members in (lead always stays on the field) + tests
- [x] Characters as data (`game/data/characters.json`: name, look, HP, energy), checked on load
- [x] Followers trail the leader along a breadcrumb path (`Trail` in Core), measured along the path so they go round corners; they close up when the leader stops, and one stuck on a corner is put back on the trail
- [x] Switch control live (next/prev); the camera glides to the new leader, an arrow flashes over them, and the trail is relaid through where everyone stands so nobody crosses the party
- [x] A companion joins in the tutorial: talk to Cordwood Pete in Whisperpine Woods and he joins on the spot (`"joins"` on a map NPC); he's gone from the map once he's in the party
- [x] Party HUD: face, name, HP and energy bars per member; the one you're steering is framed in gold
- [x] DevTools steps `join:`, `goto:` and `place:` for testing party scenes without walking there
- [-] The character you leave goes to the AI: for now the AI just follows. Combat AI arrives with Phase 4
- [-] Swapping reserve members in: the rule is in Core; the menu for it comes with the pause menu screens

### Phase 3: Real-time combat core ✅
Goal: fight jackalopes in the woods: hit, get hit, dodge, fall, get back up, lose and try again.
- [x] Stats (attack, defense) on characters and enemies; damage formula in Core (`Damage`) + tests
- [x] Hitbox/hurtbox components; a 3-swing combo (two quick cuts and a heavy knockback finisher), chained by pressing during a swing, each swing aimable with the stick (`AttackCombo` in Core)
- [x] Dodge: a short dash with invulnerability, usable out of a swing's recovery
- [x] Invulnerability (flicker) after a hit, knockback, a short stun, hit-stop when hits land
- [x] Damage numbers, white hit flash, swing arc
- [x] Enemies as data (`game/data/enemies.json`); `EnemyBrain` in Core: idle/wander near home → notice ("!") → chase → wind up (shudder) → lunge → recover, stunned by hits, gives up a chase too far from home, stops a lunge that connects; first critter: the jackalope
- [x] KO: a member at 0 HP lies down; if it was the leader, control passes to the next member standing. Walk up to a fallen ally and press interact to help them up (25% HP)
- [x] Party wipe → "The party has fallen" → Try again from where the party last arrived, at full health
- [x] Campfires: interact to rest (full HP and energy, everyone back up). One at the woods entrance
- [x] Tutorial fight: four jackalopes in Whisperpine Woods (two past the bridge, two in Pete's clearing), plus a sign explaining attack, combo, dodge and helping up
- [x] DevTools steps `ko:` and `wipe` for testing
- [-] Attack animation frames: swings showed an arc over the standing sprite until the art pass added attack frames
- [-] Companions fighting back: they follow (and can be hit) until companion AI in Phase 4

### Phase 4: Companion AI & tactics screen ✅
Goal: companions fight for themselves the way you tell them to, and you can hop between them.
- [x] Tactics model in Core (`TacticsSettings`): aggression (Reckless / Aggressive / Balanced / Defensive / Passive), target (nearest, weakest, strongest, your target, your attacker), help fallen allies up, fall back at 25% / 50% HP / never; each member has their own, the lead included
- [x] `CompanionBrain` in Core + tests: dodge a wind-up aimed at them (more often the more defensive), fall back behind the leader when hurt (not when Reckless), help a fallen ally up when no enemy is on top of them, otherwise fight within a range of the leader set by aggression (and a little further for anything coming after them or the leader), sticking with one target; then follow
- [x] Companions carry out the brain's orders on the field: walk up beside the enemy, face it and swing as many times as their aggression says, dodge sideways, fall back, help up. Whoever you switch away from (Wren included) fights the same way
- [x] Tactics screen: one member at a time (Q / R to change who), ← / → to change a setting, with a line explaining each value. Opens with T (Back on a gamepad) anywhere, mid-fight included, or from the pause menu; the game waits while it's open
- [x] Tutorial: after joining, Pete explains switching and the tactics screen (`"afterJoin"` on a joining NPC)
- [x] Heal and save-energy support rules: added in Phase 5 with techs

### Phase 5: Techs & energy ✅
Goal: each character has special moves that cost energy, and two characters can team up on one.
- [x] Techs as data (`game/data/techs.json`): cost, cooldown, effect (damage or heal), area (around the user, in front, or between two combo partners), power, knockback, reach, width, timings, lunge; `TechBook` in Core checks their shape, and `WorldCheck` that every tech a character knows exists and is theirs
- [x] Energy: refills 1 per second and 2 for each plain swing that lands; techs spend it; cooldowns per tech; resting clears them
- [x] Tech slots: each character's known techs listed in `characters.json`; the quick tech menu (K / Y) pauses, lists their techs and combos with costs and why any can't be used yet, and opens on the last one used (so repeating a tech is two presses). A tech picked while the character is busy goes off as soon as they're free
- [x] First techs: Wren has Whirlwind (hits all round) and Rally (heals everyone nearby); Pete has Timber! (slow, heavy chop) and Log Roll (charging hit)
- [x] Combo tech: Crosscut Saw (Wren + Pete) hits everything along the line between them. Both have to be standing within 96 px with the energy to spare; both pay, and both are tied up for it
- [x] Companions use techs: attack techs as their aggression allows (Reckless/Aggressive whenever ready, Balanced from half energy, Defensive only at full, Passive never), healing techs on anyone below their heal line, and can keep a reserve for combo techs. Two new rows on the tactics screen: Healing and Energy
- [x] Techs break off if the user is hit (the energy is lost)
- [-] Companions starting combo techs themselves: only the player starts combos for now

### Phase 6: First legend (vertical slice): Paul Bunyan ✅
Goal: one legend's whole loop, from meeting them to calling them into a fight.
- [x] Quest system in Core (`QuestBook`, `QuestLog`) + tests: quests in `game/data/quests.json` start on a flag and move through stages as flags are set, in order; progress is worked out from world flags (nothing extra to save); the log reports each start, step and finish once
- [x] Quest notices across the top of the screen, and a Quests page in the pause menu
- [x] Map entities that change with flags: `"when"` conversations (first matching flag wins, can `"sets"` another flag), `"hiddenIf"` to take one off the map, `"obstacle"` kind (the rockfall), `"scale"` for giants; one-off enemies with a `"flag"` set when beaten and a `"dialogue"` said after
- [x] Quest line "The Quiet Camp": Pete clears the rockfall on the north road out of Crossroads → the Northwoods Edge (Paul's camp, Babe, a campfire, jackalopes) → Paul's axe was taken by the hodag → beat the hodag in its den → bring the axe back
- [x] Boss: the hodag (twice size, 260 HP, a lunge from range and a sweep all round up close), with a health bar along the bottom of the screen; once beaten it stays beaten
- [x] Legend gauge (Core `LegendGauge`): fills 3 per hit the party lands and 2 per hit taken; shown under the party once a legend can be called
- [x] Summon from the tech menu once the gauge is full: Paul Bunyan's *Timber!* Great Feat (Paul strides in, a row of pines comes down across the screen, Babe stampedes through; two blows against every enemy on screen). Legends in `game/data/legends.json`
- [x] Legend Tech grant: quest rewards teach techs (`"rewards": {"techs": ...}`); Wren learns Axe Sweep from Paul. Finishing the quest also fills the gauge so the feat can be tried at once
- [x] Pete's "Timber!" tech renamed Overhand Chop, so it doesn't clash with Paul's feat
- [x] `{lead}` in dialogue and tech text is replaced with the lead's name, so renaming Wren is still one line
- [x] DevTools steps `flag:`, `gauge:` and `smite:`
- [-] Babe's Blue Ox charge as a second legend tech: later, with more legend techs

### Phase 7: Progression ✅
Goal: the party grows stronger, gears up, shops, and can save and come back.
- [x] XP and levels in Core (`PartyMemberState`, `Leveling`): XP to next level 20, 28, 36...; per-level growth for each character in `characters.json`; a level-up brings its extra HP and energy straight away. Everyone standing gets an enemy's full XP
- [x] Equipment: weapon, armor and charm slots; gear adds attack, defense, max HP and max energy; some gear is for one character only; characters join wearing their `"starts"` gear
- [x] Items as data (`game/data/items.json`): Snake Oil Tonic, Doc's Elixir, Camp Coffee, Smelling Salts, Bunyan Flapjack; Pocketknife, Bowie Knife, Hatchet, Double-Bit Axe; Flannel Shirt, Buckskin Jacket; Whetstone, Lucky Rabbit's Foot. Items aren't wasted on someone they wouldn't help
- [x] Inventory and money; enemies give XP and money and sometimes drop an item; chests give what they hold (the cabin's tonic, the clearing's whetstone)
- [x] Party screen (pause menu → Party): level, XP, stats, money; change gear with ← →; use items on whoever is shown
- [x] Items in the tech menu mid-fight: healing on yourself, smelling salts on whoever is down
- [x] Shops (`game/data/shops.json`): Mabel's General Store in Crossroads, Sourdough Sam's Cookhouse at Paul's camp; buy one at a time
- [x] Save/load: three slots (`user://saves`), saved at campfires after resting, loaded from the pause menu; the save holds the map and spot, flags, the party (levels, gear, techs learned, tactics), pack, money and legend gauge (`SaveGame` in Core + tests)
- [x] HUD shows each member's level
- [x] DevTools steps `give:`, `money:`, `xp:`, and `--save-dir=` to keep test saves out of the real save folder
- [-] Selling to shops: later
- [-] Title screen with Continue: Phase 14 (Presentation)

### Phase 8: World ✅
Goal: the wider country, one region and legend at a time. The rest of the regions moved into the
act-by-act phases below, which follow the story outline ([`docs/story.md`](story.md)).
- [x] World map (`game/data/world.json`, `WorldAtlas` in Core + tests): ten regions placed on a rough map of the country, roads between them, each opened by a flag (or marked as not built yet). Walking onto a road marked `"to": "world"` opens it; arrows hop between regions, interact travels to an open one, Esc steps back off the road
- [x] Crossroads gets a road south to the world map; the Northwoods opens once the rockfall is cleared, the Appalachian Rail once Paul's axe is back
- [x] New tiles: north–south and east–west railroad track (`+`, `-`), stone floor (`:`), cliff (`^`), and rock on stone (`O`)
- [x] Second legend: John Henry (Appalachian Rail). Big Bend Rail Camp (John Henry, Polly Ann's Commissary, a campfire, wampus cats) and Big Bend Tunnel (a winding tunnel of track and stone). Quest "The Steel-Driving Man": the company's steam drill ran wild in the tunnel; stop it, then John Henry wins his race and teaches Pete Hammer Drive
- [x] Boss: the Runaway Steam Drill (420 HP, a charge from range and a steam sweep up close)
- [x] Great Feat *Steel-Drivin'*: a new "quake" style: two hammer blows crack the ground across the screen and throw up rocks
- [x] New gear at the commissary: Spike Knife (Wren), Spike Maul (Pete), Steel-Toed Boots
- [x] DevTools step `where` (prints the leader's map, position and whether controls are locked)
- [-] The other six regions: moved into Phases 10 to 13, in story order

### Art pass ✅
Done between the two halves of Phase 8, before building more regions.
- [x] `tools/BlenderArt` replaces the placeholder drawings: Blender, run headless, models every character, critter, tree, rock and prop in code, toon-shades it in three bands with cool shadows, renders it at the camera's angle and reduces it to outlined pixel art. One command (`render.cmd`) rebuilds all of it in under half a minute
- [x] People get a chibi body with a real four-frame walk in all four facings; looks add hats (brim, straw, toque, chef's), beards, long hair, plaid, aprons, skirts and a headscarf. Critters walk, hop or trot on their own rigs; the steam drill's wheels turn and it puffs steam
- [x] Bosses and giants (Paul, Babe, the hodag, the steam drill) are rendered at double size so they stay one texel per pixel
- [x] Camera zoomed in 2×; art is 32 texels a tile, so twice the detail, while maps, physics and tuning are unchanged
- [x] Ground tiles in numpy, with variants and edges from neighbours: grass with clumps and tufts, paths with grass verges, water with banks and animated foam, bridges with rails over the water, log walls with cut ends, shake roofs with ridge and eave, track, cobbles, and cliffs that show a face at the bottom of a rock mass and dark rock tops above it
- [x] Trees are two tiles wide and three tall (oaks and pines), so forests overlap into canopy; fences join up in any direction
- [x] Buildings drawn whole: the art tool finds each roof-over-wall shape in the maps (`Buildings` in Core + tests) and renders a log cabin to fill it, with a shake roof, stone footing, chimney, door and step, and shuttered windows; the game stands it on grass as one y-sorted sprite with a solid footprint
- [x] Tunnel mouths (`%`): dark inside, framed in timber where they meet rock, the floor fading out of the dark; Big Bend Rail Camp uses one
- [x] The wampus cat made readable: bigger, a pale muzzle and chest, bigger glowing eyes
- [x] The world map is an engraved map of all of North America from about 1800, painted by the art tool: parchment with foxing and folds, water-lined coasts, rivers, hill-sign mountains, a curved graticule, old names (Quivira, New Albion, Louisiana, New Spain), a cartouche and a compass rose. It scrolls to the picked region; regions sit by longitude and latitude (`MapProjection` in Core + tests), and names steer clear of each other
- [x] Animation: people are rigged at the hips, waist, neck, shoulders, elbows and knees; critters get heads, legs and tails. Sheets hold a breathing idle (NPCs no longer stand frozen), an 8-frame walk with knee bend, arm swing, waist twist and head bob, a 4-frame attack with the fighter's weapon showing (Wren's knife, Pete's and Paul's axes, John Henry's hammer), a cast with a light gathering overhead, a flinch, and lying down, in all four facings. Four-legged critters trot (the jackalope hops), look about, crouch and lunge, rear up, and lie on their side; the steam drill's wheels and bit spin
- [x] `CharacterSprite` plays them: idle and walk loop, `Perform` runs an attack, cast or flinch once, `Hold` freezes a wind-up; party swings, techs, enemy wind-ups and lunges, hits and knockouts all use them
- [x] Soft shadows under everyone's feet; objects have baked ground shadows
- [x] Light: maps can set an ambient colour, campfires glow and flicker, and the party carries a lantern on dark maps (Big Bend Tunnel, the hodag's den)

### Phase 9: Act I, Gran's Trail (discovery, no legends) ✅
Goal: the opening act as the outline has it. Wren arrives, Gran is gone, and the evidence piles up
until Wren can't explain it away. Pete joins.
- [x] Naming: the player can rename Wren at the start (default "Wren"); Wren is they/them
- [x] Act cards: Tess narrating over a campfire between acts, starting with the opening
- [x] Gran's house: the first interior map, with the notebook and its torn-out pages
- [x] Gran's notebook screen: Gran's tale and Wren's truth for each region, filled in from flags
- [x] Crossroads and Whisperpine rewritten as discovery: Hollis and the townsfolk worried about Gran, Pete's claim Wren doubts, Quill's posters, the blue hair, the flat-cut clearing, the hidebehind just behind you
- [x] The Wranglers' Camp (dungeon) with Q.A.A. cages and Gran's torn pages
- [x] Boss: Boss Grady and the Critter Wagon (throws nets); freeing the critters
- [x] The Telling: the plain / tall / taller choice at the campfire, stored as flags, with townsfolk repeating your version
- [x] The act's end: the north road cleared, and a giant's shape on the horizon
- [x] Core: dialogue choices (`"choices"` with `"sets"` and `"then"`), arrival scenes on maps, a `"thing"` entity kind for props, `"sets"` on an entity's first conversation, furniture tiles (bed, shelf, stove, chair) and the void around rooms, `Notebook` and `ActBook`, and the lead's name in saves (+ tests)
- [x] Art: wranglers, Boss Grady on his Critter Wagon, old Tess, furniture, nine new props with a manifest (`props.json`), and the campfire picture for act cards
- [x] DevTools: `--skip-intro`, and a `name:` step

### Phase 10: Act II, The Woods and the Rails ✅
Goal: the first legends (built) woven into the story.
- [x] Paul's camp: Gran's initials in a pine; Paul's and Babe's lines about her; a Q.A.A. cage in the hodag's den
- [x] Big Bend: the Marvel Works nameplate on the steam drill; John Henry remembers "a girl with a lantern"
- [x] Polly Ann joins after the race (character, techs, gear): her hammer cracks armour
- [x] Crossroads at night: the show has come and gone, Tess has left with it, the rest of Gran's letter
- [x] Gran's tales and truths for both regions in the notebook

### Phase 11: Act III, Down the River ✅
- [x] Ohio Valley: Johnny Appleseed (*Orchard Bloom*): Orchard, Blight Rows, Grafting House; planting (healing trees, root bridges); boss the Grafted Tree
- [x] Flashback 1: young Ada and Silas by the fire (a temporary party swap)
- [x] The Mississippi: Annie Christmas (*River Rush*): the Landing, the River Run (the race), *The Marvelous* on three decks; river currents; boss the calliope engine
- [x] Mike Fink: the keelboat race, then he joins
- [x] Tess rescued
- [ ] Still to do: planting cover (a hedge to hide behind); a second look at race difficulty once someone plays it by hand

### Phase 12: Act IV, Out West ✅
- [x] Great Plains: Febold Feboldson (*Weather-Maker*): Sod House Station, the Dust Bowl, the Almanac Press; weather on the field (dust, fog, rain, wind); boss the Printed Storm
- [x] Pecos Country: Pecos Bill (*Rides the Cyclone*): Rio Grande camp, the Mesas, the Cyclone Corral; boss the Corralled Cyclone
- [x] Sluefoot Sue joins (lasso: pulls, hogties, swings over gaps)
- [x] Flashback 2: Ada and Silas part over the printing press
- [ ] Still to do: sod-house art for the plains buildings (they're drawn as log cabins); a look at the bosses' difficulty once someone fights them by hand

### Phase 13: Act V, The Authentic Account ✅
- [x] Steel Valley: Joe Magarac (*Molten Pour*): Mill Town, the Marvel Works (Joe bends bars into bridges over the molten steel); boss the Press
- [x] The Flying Canoe (*La Chasse-galerie*): the flight east over Canada, on the bargain (no steeples, down by dawn)
- [x] New England Coast: Old Stormalong (*Tidal Wave*): the Harbour, the Fogbanks (the Courser's deck, with the hinged mast), the Hall of Authentic Americana with a wing per legend
- [x] Gran freed and joins (techs that change shape each use)
- [x] Bosses: Quill, then the Hidebehind (hidden at the back of whoever you steer; switching catches it out)
- [x] The Great Telling: Wren's Tall Tale feat built from the Telling, the gathering at the Crossroads, and Tess's epilogue
- [ ] Still to do: the Tellings for Acts II to V happen all at once at the Great Telling; they could each come at a campfire after the deed, as the wagon's does. Mill Town and the Harbour's houses are log cabins, like the plains'. The Courser's deck uses the showboat's white boards. A look at the last bosses' difficulty once someone fights them by hand.

### Phase 14: Presentation ✅
- [x] Final art direction: houses built to suit their country (sod on the plains, brick in Mill Town, clapboard on the coast), the Courser's deck in plain boards; character portraits beside speakers in the dialogue box
- [x] Pixel font for UI text: drawn by hand, a BMFont shown at whole multiples only
- [x] Music and SFX: seven original looping tunes and twenty effects, synthesised; music by map, the title, act cards and bosses
- [x] Title screen (Continue, New Game, Load, Options, Quit), options (music and sound volume, text speed, fullscreen, key rebinding), from the title or the pause menu
- [x] Export pipeline (Windows build): `export.cmd`, checked by running the exported game
- [ ] Still to do: listening to the music and effects (they were made by ear-less synthesis and checked only for errors); portraits for the HUD faces; pad buttons can't be rebound yet (only keys)

---

## Decisions log
| Date | Decision | Why |
|---|---|---|
| 2026-11-10 | Godot 4.7 .NET, net8.0, Core library + tests split | Same setup as tube-runner; rules testable without the engine |
| 2026-11-10 | Real-time combat on the map, no battle transition | Core pillar from the brief |
| 2026-11-10 | Active party of 3, switchable leader | One lead and two companions on screen; switching is a core pillar |
| 2026-11-10 | 640×360 base, integer scaling, 16×16 tiles | Pixel-art look that scales cleanly to 1080p/1440p/4K |
| 2026-11-13 | Art is rendered from 3D in Blender (headless), then reduced to pixel art; ground is painted in numpy | Characters and things get real volume, shading and a walk cycle from one model each; one script rebuilds everything |
| 2026-11-13 | Camera zoomed 2× with art at 32 texels a tile; game logic stays in 16-unit tiles | Closer framing like the 16-bit games the brief points to, twice the detail, and no change to maps, physics or tuning |
| 2026-11-13 | Tiles pick variants from their neighbours (paths get verges, water banks, cliffs faces and tops) | Maps stay plain text grids; the art works out its own edges |
| 2026-11-13 | Sheets are 8 columns, a row per animation and facing; frames are sized by height (24 world units) | One layout for people and critters; wider critter frames fit long bodies and lunges |
| 2026-11-13 | The country is all of North America, drawn as an 1800 engraved map; regions are placed by longitude and latitude | Old shapes and names suit tall tales, and Canada and New Spain are open to the story; the projection lives with the picture so markers always line up |
| 2026-11-13 | Five acts, Act I without legends, one new playable character per act (see `docs/story.md`) | Discovery first, so meeting the legends lands; a steady party build-up ending with Gran |
| 2026-11-13 | The Telling is a dialogue choice that sets a flag; townsfolk branch on it with `"when"` | No new system: the choice and its echoes are all data |
| 2026-11-13 | A new game opens on Tess's act card and naming, and arrives by the south road | The frame and the personal touch come first; `--skip-intro` keeps scripted runs quick |
| 2026-11-13 | Story choices settled: Gran missing and playable in Act V; Quill as the villain; Wren renamable, they/them; eight legends plus the Flying Canoe as travel; the Telling kept | The recommendations in `docs/story.md`; the act phases (9 to 13) follow them |
| 2026-11-13 | Buildings stay roof/wall tiles in the map text, and the art tool renders a whole building for each shape it finds | Maps stay easy to write; buildings get real depth; a new shape falls back to tiles until the art is re-rendered |
| 2026-11-10 | Maps are text grids in JSON, built into TileMapLayers at runtime | Readable and diffable, checked in Core tests; tile collision comes from one table (`TileKinds.Blocker`). Can switch to painting in the editor later if maps outgrow it |
| 2026-11-10 | Default input bindings defined in code (`Controls`) | Hand-writing InputEvent objects in `project.godot` is error-prone; any action set in the editor's Input Map wins |
| 2026-11-10 | Tall things collide only across their base | Characters can walk up behind trees and be hidden by the canopy, the usual top-down depth trick |
| 2026-11-10 | Interactions flag `talked:`/`opened:` + map/id | The first building block for quests and saves |
| 2026-11-10 | "Leader" means whoever the player is steering; "lead" means the protagonist | Any active member can lead; the lead character can't leave the field |
| 2026-11-10 | Followers walk to a spot a set distance back along the leader's breadcrumb trail | Path distance rather than straight-line distance keeps them out of walls on corners; the gap shrinks when the leader stops |
| 2026-11-10 | Party members don't collide with each other | A switch or a doubling back never jams the party in a corridor |
| 2026-11-10 | NPCs join through a `"joins"` field on the map entity | One line of data per recruit until the quest system (Phase 6) can drive joins |
| 2026-11-10 | Damage = power × 2·atk/(atk+def) × 0.9–1.1, at least 1 | Even stats deal the move's power; stats scale it smoothly without ever zeroing it |
| 2026-11-10 | Dodge is a short dash with invulnerability, not a guard | Fits fast real-time fights and the stick-aimed combo; a guard can come later as a tech |
| 2026-11-10 | Party and enemies pass through each other; a lunge stops when it connects | No getting pinned in corridors; knockback separates fighters instead |
| 2026-11-10 | Enemies come back whenever the party re-enters a map | Simple, and leaves room for grinding; story fights can use flags later |
| 2026-11-10 | KO'd members are helped up by walking over and pressing interact; campfires heal fully | Revival works before items exist (Phase 7); campfires become save points then |
| 2026-11-10 | Companions decide in Core from a snapshot (`Situation`) and the game carries out the order | The tactics rules are tested without Godot; the game side only walks, faces and presses buttons |
| 2026-11-10 | Aggression sets how far from the leader a companion fights, how many swings it throws and how often it dodges | One setting the player can read at a glance changes behaviour in ways you can see |
| 2026-11-10 | The tactics screen pauses the game and opens straight from the field | Changing plans mid-fight is part of the design; no need to dig through the pause menu |
| 2026-11-10 | Tech menu pauses the game (a quick list rather than a ring) | Readable at 640×360 and works the same on keyboard and pad; techs stay deliberate choices |
| 2026-11-10 | Energy refills slowly over time and faster from landing plain hits | Rewards fighting in close; techs are a payoff, not the default attack |
| 2026-11-10 | Combo techs are started by the player; both partners pay and are committed | Keeps combos a deliberate team move; the AI can save energy so the partner is ready |
| 2026-11-11 | Quest progress is derived from world flags, not stored | One source of truth; saves only need the flags; data files stay declarative |
| 2026-11-11 | Legends are called from the tech menu, not a separate button | One menu for everything special; the gauge decides when it's available |
| 2026-11-11 | Finishing a legend's quest fills the gauge | The player gets to see the Great Feat straight away |
| 2026-11-11 | Bosses and giants are the same scenes drawn and sized up (`"scale"`) | Placeholder art stays 16×24; real big sprites can replace them later |
| 2026-11-11 | Beaten bosses stay beaten (a `"flag"` on the spawn); ordinary enemies come back | Story fights are one-offs; fields stay lively |
| 2026-11-12 | Everyone standing gets each enemy's full XP (not split) | Companions keep pace with the lead; knocked-out members miss out, which matters |
| 2026-11-12 | Stats = base + growth × (level − 1) + gear, worked out on the fly | Nothing derived is stored, so saves only hold level, XP and what's equipped |
| 2026-11-12 | Campfires are the save points | They already rest the party; one place to stop and write things down |
| 2026-11-12 | Saves are JSON with enum values stored by name and a version number | Readable, diffable, and survive reordering; a version bump can migrate old saves |
| 2026-11-13 | The world map is a screen, not a walkable map | Travel between regions is a choice, not a trek; regions stay self-contained |
| 2026-11-13 | Regions open one after another by story flags; unbuilt ones show on the map | The player sees the whole country from the start and what's still ahead |
| 2026-11-13 | Great Feats come in styles ("timber", "quake") picked in data | Each legend's feat can look like them without new code for every one |
| 2026-11-13 | John Henry wins his race and lives | The tall tale's heroism without its ending; keeps the tone of the rest |
| 2026-11-14 | Polly Ann's role is armour-breaking: her hits crack defense to half for a few seconds | A party role, not just more damage: everyone hits a cracked enemy harder |
| 2026-11-14 | Late joiners come in at the party's highest level | Nobody joins in Act II at level 1 |
| 2026-11-14 | Character frames are 64 texels tall (critters 48x64), still 2 texels a world unit | Hats and heads were clipped at 48; the top of a frame is headroom |
| 2026-11-14 | Story changes to a map (night, things that appear) are data: `"lighting"`, `"showIf"` | The Crossroads stays one map through the whole game instead of copies per act |
| 2026-11-14 | Map tiles can change with flags (`"changes"`), and the map repaints when they do | Grown bridges and lifted blight without a second copy of the map |
| 2026-11-14 | Planting is data: plots, things that show once grown, and map changes | No new entity kind; the same pieces build any "do this and the world changes" moment |
| 2026-11-14 | A flashback swaps the whole party (stand-in lead, own pack) and swaps it back | Young Ada and Silas play like a real party; nothing of Wren's party leaks in or out |
| 2026-11-14 | The keelboat race is its own screen, with the race logic in Core | It can be tested without the engine, and tuned by numbers |
| 2026-11-14 | Things (props) may stand on any tile | Boats on the river, things on a wall |
| 2026-11-14 | Weather is map data that changes with flags, like light; its effects (sight, speed, wind) are in Core | One storm can turn to fog then rain as the story moves, and the rules can be tested without the engine |
| 2026-11-14 | Wind only pushes people who are moving; currents push everyone | A party standing still in a gale was blown out of the map; walking with or against it still feels like wind |
| 2026-11-14 | Nothing pushes while the controls are held (talking, cut scenes) | Nobody drifts off mid-conversation |
| 2026-11-14 | Swinging is a thing on the map with a landing and who has to be along | Any gap can get a rope without new code; Sue in reserve still counts |
| 2026-11-14 | The Hidebehind hides at the back of whoever you steer and is only caught in the open for a moment after you switch | "Seen only by those facing away" made literal would leave nobody able to hit it; this puts switching at the centre of the fight, as the story wants |
| 2026-11-14 | Gran's techs are ordinary techs with "versions", any but the last told | The tales are data like any other tech, and her companion AI uses them without knowing |
| 2026-11-14 | The deeds to tell are data (tellings.json), and the tale is the four told tallest | The Great Telling and the feat read the same flags the first campfire set |
| 2026-11-14 | The flying canoe is its own set piece, built like the keelboat race | Same shape (lanes, paddling, a fail state), different rule: a bargain and a dawn instead of a rival |
| 2026-11-14 | NPCs can hand over an item the first time you talk to them | Joe's thimble is a gift, not a chest |
| 2026-11-14 | The font is our own, drawn by hand as a BMFont, shown at whole multiples only | Nothing downloaded or licensed; crisp at 640×360, and every character the text uses is in it |
| 2026-11-14 | Music and effects are synthesised by a script, tunes written in it note by note | No outside assets; easy to change a note and rebuild, like the art |
| 2026-11-14 | Portraits are rendered from the same rigs as the sprites, chosen by speaker name | They match the field sprites, and flashbacks show Ada and Silas young or grown as the party is |
| 2026-11-14 | Options live in their own file, apart from saves; test runs keep theirs beside the test saves | Scripted runs don't change the player's settings |
| 2026-12-20 | Spoken dialogue by Kokoro (local text to speech), cast in voices.json; Tess reads the narration; the lead is silent | The game is Tess telling a story to children, and its players are 7 to 14; the lead's name and voice are the player's own |
| 2026-12-20 | A voice clip is named by a hash of its speaker and words, and stored as low-quality Ogg Vorbis | An edited line can never play its old recording, and no index has to be kept in step; about 33 MB for every line |

## Open questions
- Final game name?
- Who is the lead character, and who are the first companions? (Original characters, or
  legends' kin, e.g. Slue-Foot Sue?) The lead is called **Wren** for now, as a placeholder; it's
  one line in `game/data/characters.json`. Cordwood Pete is the first companion.
- Art: draw our own pixel art, or start with a CC0 placeholder pack?
- Gamepad first or keyboard first for the default control layout?

## Progress log
- **2026-11-10**: Project scaffolded: folder tree, Godot .NET project, Core + tests, this plan.
  Legend roster widened from the Wikipedia US folklore page.
- **2026-11-10**: Phase 1 done. Crossroads (Old Hollis, Amos, Tess, two signs, a chest) and
  Whisperpine Woods (Cordwood Pete, a sign, a chest) are walkable and connected. Checked in the
  running game with scripted input: movement and collision, talking, first-time vs. repeat
  dialogue, chest opening, pause, map exit, and walking behind trees. 46 Core tests.
- **2026-11-10**: Phase 2 done. Cordwood Pete joins after you talk to him in the woods and follows
  you along your trail; Q/R (or LB/RB) switch who you're steering, with the camera gliding over.
  Party HUD in the top-left corner. Checked in the running game: joining, the join line, following
  round corners, closing up on stopping, switching both ways with three members, travelling
  between maps with the party, and Pete gone from the woods after joining. 63 Core tests.
- **2026-11-10**: Phase 3 done. Real-time combat: a 3-swing combo, dodge, hits with knockback,
  flash, damage numbers and hit-stop; jackalopes that notice, chase, wind up and lunge. KO with
  control passing on, helping a fallen ally up, campfire rest, and game over with try again.
  Four jackalopes in Whisperpine Woods. Checked in the running game: noticing, being hit, the
  combo landing 9/9/15, dodging a charge, KO and help-up, resting, wipe and retry. 82 Core tests.
- **2026-11-10**: Phase 4 done. Companions fight on their own by their tactics; the tactics screen
  (T, or the pause menu) sets aggression, target, helping up and falling back per member. Pete
  explains switching and tactics after he joins. Checked in the running game: Pete fighting
  jackalopes while Wren stands idle, Wren fighting while you steer Pete, Passive Pete staying
  out of a fight, the screen's controls, and opening it from the field and the pause menu.
  106 Core tests.
- **2026-11-10**: Phase 5 done. Techs and energy: Whirlwind and Rally for Wren, Timber! and Log
  Roll for Pete, and the Crosscut Saw combo between them, from a quick tech menu. Companions spend
  energy on techs by their tactics and heal whoever drops below their line. Checked in the running
  game: the menu, the combo hitting two jackalopes, Whirlwind, AI Wren healing a hurt Pete with
  Rally, and Pete using Timber! and Log Roll on his own. 119 Core tests.
- **2026-11-11**: Phase 6 done. The first legend, end to end: Pete clears the north road, Paul
  Bunyan is moping in the Northwoods because the hodag stole his axe, the hodag is beaten in its
  den, and returning the axe teaches Wren Axe Sweep and lets the party call Paul's *Timber!*
  Great Feat from the tech menu. Quests, quest notices and log, the legend gauge, a boss with a
  health bar. Fixed a hit-stop bug that could leave the game stuck in slow motion. Checked in the
  running game from the rockfall to the feat. 135 Core tests.
- **2026-11-12**: Phase 7 done. XP and levels with per-character growth, three gear slots, an item
  pack with money, enemy drops and chest contents, Mabel's store and Sourdough Sam's cookhouse,
  a Party screen, items in the tech menu, and save/load in three slots at campfires. Checked in
  the running game: buying, equipping (ATK 14 → 17), spoils and level-ups, a tonic and smelling
  salts mid-fight, saving at a campfire and loading back. 145 Core tests.
- **2026-11-13**: Phase 8, first half. The world map (ten regions, three open), the south road out
  of Crossroads, and the Appalachian Rail: Big Bend Rail Camp and Tunnel, wampus cats, the Runaway
  Steam Drill boss, John Henry's quest, Hammer Drive for Pete, and the *Steel-Drivin'* quake feat.
  Checked in the running game: world map travel, meeting John Henry, the tunnel and boss, the race
  and rewards, and the feat. 155 Core tests. The other six regions are still to build.
- **2026-11-13**: Art pass. All art now comes from `tools/BlenderArt`: characters, critters, trees and
  props modelled and rendered in Blender, ground painted in numpy, at twice the detail with the camera
  zoomed in 2×. Edge-aware tiles (verges, banks, cliff faces and tops), soft shadows, map lighting,
  campfire glow and a lantern in the tunnel. `tools/PlaceholderArt` is gone. Checked in the running
  game on every map: walking, fighting, Paul and Babe, the hodag, the tech menu and Paul's feat.
  157 Core tests.
- **2026-11-13**: Art polish. Whole 3D log cabins rendered for every building shape in the maps, a
  timber-framed tunnel mouth at the rail camp, and a readable wampus cat. Checked in the running
  game: the town, rail camp and Northwoods cabins, the tunnel mouth, the cat, and John Henry's
  *Steel-Drivin'* feat. 160 Core tests.
- **2026-11-13**: Animation pass. Rigged people and critters, with idle, walk, attack, cast, hurt and
  down animations rendered for every look, played by the game for swings, techs, enemy wind-ups and
  lunges, hits and knockouts. Checked in the running game: walking, Wren's and Pete's swings, Pete
  knocked out, and the hodag's lunge. 160 Core tests.
- **2026-11-13**: The engraved world map of North America, regions by longitude and latitude, and
  story outline draft 2 (five acts, Act I as discovery, one playable character per act, candidates
  from Canada and New Spain). Checked the map in the running game. 163 Core tests.
- **2026-11-13**: Story choices settled (see `docs/story.md`). The plan now runs act by act:
  Phases 9 to 13 are Acts I to V, and Presentation moves to Phase 14.
- **2026-11-13**: Phase 9 done: Act I, Gran's Trail. A new game opens on Tess's campfire card and
  asks Wren's name, then the stage drops Wren at the Crossroads. Gran's cabin and her notebook (a
  new screen of her tales and what Wren finds out), the Crossroads and Whisperpine rewritten as
  discovery, the Wranglers' Camp with Boss Grady's Critter Wagon, freeing the caged critters, the
  Telling at the wranglers' fire (plain, tall or taller, retold by Hollis and Tess), and the North
  Road ending into the Act II card. Checked in the running game from the card to the Act II card.
  171 Core tests.
- **2026-11-14**: Phase 10 done: Act II, The Woods and the Rails. Paul tells how Ada fell off Babe
  and the pine with her initials; Babe knows her hand; a burst Q.A.A. cage in the hodag's den. The
  drill's QUILL MARVEL WORKS plate and sawn governor; John Henry remembers the girl with the lantern,
  and Wren holds it this time. Polly Ann joins after the race (Spike Drive, Track Shaker, Lay the Line
  with Wren; hammers and an apron), and her hits crack armour. Back home it's night: the medicine show
  has been and gone, Tess has run off with it, Hollis hands over the rest of Gran's letter, and the
  Act III card follows. Notebook pages can now gather more truth as it's found (Babe's page has two
  pieces); new pages for the hodag, the lantern and the wampus cats. Character sheets re-rendered at
  64-texel frames so hats and heads aren't clipped. Checked in the running game. 177 Core tests.
- **2026-11-14**: Phase 11 done: Act III, Down the River. The Ohio Valley: Johnny Appleseed in the
  orchard where Gran was born, seed plots that grow healing apple trees and root bridges, the grey
  Blight Rows, the Grafting House and the Grafted Tree, and the blight lifting once it's beaten.
  The first flashback: eat an apple off Gran's tree and play young Ada and young Silas, friends
  telling stories by the fire. The Mississippi: the Landing with shallows whose currents push
  everyone about, Annie Christmas (it was a mule), Mike Fink and the keelboat race (its own screen),
  and the Marvelous on three decks: the hold's cages, the salon, the calliope engine, and Tess
  rescued with news of Quill's cyclone. Mike joins; Johnny's Orchard Bloom heals and shields,
  Annie's River Rush floods the field; Tess is home at the Crossroads; the Act IV card. New
  characters, critters, props and tiles from the art tool. Checked in the running game. 188 Core tests.
- **2026-11-14**: Phase 12 done: Act IV, Out West. The Great Plains: Sod House Station in a dust
  storm Quill's Almanac printed a year ahead, Febold Feboldson, and Gran's fog, found folded in the
  notebook's back cover and shaken out over the Dust Bowl; the weather changes the field (dust cuts
  how far enemies see and the wind leans on you, fog all but blinds them, rain slows everyone), and
  it follows the story from dust to fog to rain to clear. The Almanac Press, raining indoors, and the
  Printed Storm. Pecos country: the Rio Grande camp, Sluefoot Sue joining with her lasso (pull,
  hogtie, and posts to swing the party over the drops between the Mesas), the Cyclone Corral, and
  the Corralled Cyclone set free while Pecos Bill holds the rope. The second flashback: Bill tells
  how Ada and Silas parted over his printing press ("a story you can't own isn't lost, Silas. It's
  loose"), finishing the line torn out of Gran's notebook. Febold's Weather-Maker and Bill's Rides the
  Cyclone feats; Fog Bank for Wren, Rattler Whip for Sue, a Sue and Polly combo; the Act V card. New
  people, critters, props and tiles from the art tool. Checked in the running game. 198 Core tests.
- **2026-11-14**: Phase 13 done: Act V, The Authentic Account. Steel Valley: Mill Town gone quiet,
  Joe Magarac and the thimble in the notebook's spine, and the Marvel Works, where Joe bends bars
  into bridges over the molten steel and the Press casts the Definitive Edition. The flying canoe
  carries the party east over Canada on the bargain: steer round the steeples and land before dawn.
  The New England coast: Old Stormalong, the Courser through the Fogbanks (the mast folds down to let
  the moon by), and the Hall of Authentic Americana, a wing at a time, the pinned stories told loose
  until Gran's case opens and she joins, her techs a different tale every time. Quill in his office,
  then the Hidebehind in the Stacks, hidden at the back of whoever you steer until switching
  catches it out. Quill tells a story badly and laughs; everyone comes to the Crossroads for the
  Great Telling, Wren's Tall Tale is made from the deeds told tallest, and Tess tells the epilogue.
  Joe's Molten Pour and Stormalong's Tidal Wave feats; Drop Forge for Pete, Hinged Mast for Mike, and
  Two Tellers for Wren and Gran. New people, critters, props, tiles and walls from the art tool, a
  dev step that reads conversations through, and quest notices kept on screen. Checked in the
  running game. 220 Core tests.
- **2026-11-14**: Phase 14 done: Presentation. A hand-drawn pixel font (a BMFont, crisp at 640×360)
  as the default for all text; dialogue portraits rendered from each person's rig, shown beside
  their lines; seven original looping tunes (a campfire waltz for the title and act cards, a
  hoedown for towns, the trail, the deep woods, a boss showdown, a music box for flashbacks, and the
  Great Telling) and twenty sound effects, all synthesised by a script, with music by map and for
  bosses; a title screen with Continue; options for volume, text speed, fullscreen and keys; houses
  built to suit their country; and a Windows export (`export.cmd`), checked by running the exported
  game. 222 Core tests.
