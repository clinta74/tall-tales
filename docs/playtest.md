# Tall Tales — Playtest Notes

Notes from playing the game, and what's become of each. Add a session for each playthrough;
give each note an ID so the plan and commits can point at it (`PT-3`).

**Status key:** `open` not started · `partly` some of it is in already · `planned` given a phase
in [`plan.md`](plan.md) · `done` (say which commit) · `won't` (say why)

---

## Session 1: Act I (2026-11-15)

| ID | Note | Status |
|---|---|---|
| PT-1 | Act I is a little short: there should be longer journeys and travel with other mobs | done |
| PT-2 | The pond in town should be shaped more like a boot print | done |
| PT-3 | Houses need more diversity, inside and out; build them from sections that can be assembled | done |
| PT-4 | Movement should be 8-directional or 360°, which may mean revamping the character models | done |
| PT-5 | Mouse support: click to move and attack, mouse wheel to pick a tech, right click to use it, and an on-screen timer while techs cool down | done |
| PT-6 | You can't tell which buildings you can go into; maybe show an open door ajar on the ones that are | done |
| PT-7 | Music is too loud by default; it could also be higher fidelity, keeping the feel but losing the cheap low-end-synth sound | done |
| PT-8 | Mouse buttons should be settable in the options: left click to move, right click to attack, middle click for the tech, the wheel to pick one | done |
| PT-9 | Fighting is too easy and levels come too fast: a fight is running up and clicking quickly | done |
| PT-10 | Fights are still won by clicking quickly, and combo techs need room the party never has: try turn-based battles on the map | done: every map |
| PT-11 | Items and legends should be usable in fights and while walking about; the pause menu shouldn't hold the game's own screens | done |
| PT-12 | The notebook is hard to read, and should have its own key | done |

### PT-1: Act I is short

**What's there now.** Act I is three places: the Crossroads (no enemies), Whisperpine Woods
(48×30, four jackalopes) and the Wranglers' Camp (36×24, six wranglers and Boss Grady). The North
Road is only the rockfall at the top of town. Gran's house is one room. Nothing later lengthens it.

**Ideas.**
- Make the road from the Crossroads to the Woods a map of its own (farmland and a creek), and the
  North Road a real climb with the giant's shape at the top, so the act has some travelling in it.
- More kinds of critter early on: wampus cats and hodags appear in Act II, so Act I could use a
  couple of small ones of its own (a hugag, a splinter cat) and mixed groups.
- A side errand or two in town (Amos's fence, Mabel's delivery) that sends the party out and back.

**Mob review (2026-11-15).** Act I has two kinds of ordinary enemy, about nine fights in all:
jackalopes (four in the Woods, two at the camp) and wranglers (three at the camp), then Boss
Grady's Critter Wagon. Every act after brings two to four new kinds:

| Act | Ordinary enemies | Bosses |
|---|---|---|
| I | jackalope, wrangler | Critter Wagon |
| II | wampus cat (and jackalopes again) | hodag, Runaway Steam Drill |
| III | blightling, snoligoster, wrangler | Grafted Tree, Calliope Engine |
| IV | hoop snake, dust devil, sidehill gouger, rustler | Printed Storm, Corralled Cyclone |
| V | foreman, teakettler, snallygaster, type man, glawackus, squonk, usher | the Press, Quill, the Hidebehind |

What enemies can do today: wander, notice, chase, wind up, then lunge or sweep all round; some
roll or charge from range (the hoop snake's long lunge). Nothing throws anything, and nothing
behaves differently from that pattern except the Hidebehind.

Candidates for Act I, all lumberjack and backwoods "fearsome critters", the same stock as the
rest:
- **Splinter cat:** smashes trees head first. A charger: a long, fast lunge across the clearing
  that it can't turn out of, so you sidestep it. Works with what's there now.
- **Whirling whimpus:** spins on a woodland path till it's a blur. A sweeper, the first one you
  meet, teaching you to back off from a spin. Works with what's there now.
- **Hugag:** huge and slow, leans on trees to sleep, can't lie down. A big, tough, slow mob that
  shrugs off knockback. Needs knockback resistance for an ordinary enemy (only bosses have it).
- **Agropelter:** drops branches on travellers from up a tree. Ranged, throwing from cover.
  Needs projectiles (a new system).
- **Tote-road shagamaw:** walks on bear's front feet and moose's hind feet. Wanders in odd zigzags,
  so it's hard to get the jump on. Needs a different way of wandering (small).
- **Wrangler net-thrower:** one of Grady's men with a net. Catches you and holds you still
  briefly. Needs projectiles, and the party being held (enemies can already stun them by hitting).
- Also: a pack of jackalopes on the new roads (more of them at once rather than new kinds), and
  wampus cats deeper in the Woods at night as a harder, optional fight.

**Direction (2026-11-15): folklore critters rare, real animals common.** Most fights should be
with ordinary animals of the place (snakes, spiders, scorpions and the like), so that a jackalope
or a splinter cat is a sighting, not a chore. That goes for every act, not only Act I:

| Region (land) | Common animals, by the climate | Big and dangerous, less often | Folklore, now and then |
|---|---|---|---|
| Crossroads, Whisperpine (I): Midwest farmland and pine woods | timber wolf, coyote, bobcat, wild boar, timber rattlesnake, wolf spider, crows | black bear | jackalope, splinter cat, whirling whimpus, hugag |
| Northwoods (II): cold northern forest and lakes | grey wolf, bobcat, lynx, badger | black bear, moose | hodag, agropelter |
| Appalachia (II): wooded mountains and hollows | bobcat, copperhead, timber rattlesnake, cave bats | black bear, eastern panther (the East's mountain lion) | wampus cat |
| Ohio Valley (III): orchards and river bottoms | coyote, bobcat, cottonmouth, raccoons, crows | black bear, eastern panther | snoligoster |
| Mississippi (III): river and bayou | cottonmouth, snapping turtle, river rats | alligator | snoligoster |
| Great Plains (IV): grass and dust | coyote, plains wolf, prairie rattlesnake, badger, buzzards | grizzly, bison bull | hoop snake, dust devil |
| Pecos country (IV): desert and mesas | coyote, scorpion, tarantula, diamondback rattlesnake, javelina | mountain lion | hoop snake, sidehill gouger |
| Steel Valley (V): Allegheny hills and mill town | bobcat, timber rattlesnake, mill rats, crows | black bear | teakettler, snallygaster |
| New England coast (V): rocky shore and fog | coyote, crabs, gulls | black bear | glawackus, squonk |

Quill's men (wranglers, rustlers, foremen, ushers) stay as they are: they're the story's.

**Making rare things rare.** Enemies are placed by hand on each map today, so the same critters
are always in the same places. A map could instead give a spot a weighted pool, such as
`{"pool": {"wolf": 6, "rattlesnake": 3, "splinter_cat": 1}}`, rolled each time you arrive. Then a
folklore critter turns up now and then, and a road you walk twice isn't the same walk.

**Done for Act I (2026-11-15).**
- **Two new roads.** The **Creek Road** now lies between the Crossroads and Whisperpine: the Pruitt
  farm (fields, a barn, the chicken run, fence posts a splinter cat's been through), Miller's Creek
  with its bridge, and the woods thickening toward Whisperpine. The **North Road** is now a
  switchback climb between bands of cliff, with a trapper, a lookout over the town and the boot
  pond, and the rockfall moved to the gap at the top of the ridge, so Act I includes the climb and
  ends up there with the giant on the skyline.
- **Animals.** Timber wolf, coyote, bobcat, wild boar (charges), timber rattlesnake (strikes fast),
  wolf spider, and the black bear (heavy, swipes all round, less often).
- **Folklore, now and then.** The splinter cat (a long charge it can't turn out of), the whirling
  whimpus (spins), and the hugag (huge and heavy, rare, up on the ridge). Jackalopes stay common in
  Whisperpine.
- **Spawn pools.** A map's enemy can be a `"pool"` of kinds by weight, with a `"chance"` of anything
  at all, rolled each time you arrive; the Creek Road, the North Road and Whisperpine use them.
  "Heavy" enemies hardly budge when hit and can't be lassoed.

**Done for Acts II to V (2026-11-15).** 22 more animals drawn (lynx, badger, moose, cave bat,
eastern panther, copperhead, cottonmouth, raccoon, snapping turtle, river rat, alligator, buzzard,
grizzly, bison, bark scorpion, tarantula, diamondback, javelina, mountain lion, crow, shore crab,
herring gull), and 39 animal enemies made from them and the Act I ones, each as tough as its act
(the same bobcat is stronger in Act III than in Act I). On the open maps of every act, the spots
where a folklore critter always stood are now pools of that region's animals with the critter
still among them, rarer: 42 spots across 13 maps. Quill's men, the bosses and the inside of his
works and Hall are as they were; the blightlings stay common in the Blight Rows, since the blight's
the story there.

Still to do: the critters that throw things (the agropelter, Grady's net-throwers), which need
thrown attacks; and new roads like Act I's in the later regions, if they want them.

### PT-2: The pond should look like a boot print

**What's there now.** Tess says Paul Bunyan stepped there, and the notebook says "sort of" shaped
like a foot, but on the map (`tutorial_town.json`, rows 18–23) it's a rectangle of water with a
flower border.

**Ideas.** Redraw it as a sole and heel with a toe end and the line of boot nails along one edge
(rocks or reeds), big enough that it reads from the screen. The water tile's banks already follow
whatever shape the water is.

**Done (2026-11-15).** The pond is now Paul's boot print: a rounded toe up by the road, the
wide sole, a narrow waist at the arch and the heel, with stones round the rim for the boot nails.

### PT-3: Houses need more diversity, inside and out

**What's there now.**
- Outside: since Phase 14 each map has a building style (`"buildings"`: log cabin, sod, brick or
  clapboard), and the roof colour varies, but within a town every house is the same kind, and the
  art tool draws one house per footprint shape (`tools/BlenderArt/tallart/buildings.py`).
- Inside: only Gran's house has an interior. The showboat's decks, the Almanac Press and the Hall
  are indoors, but they're dungeons rather than homes.

**Ideas.**
- Build each house from sections the art tool assembles: wall bays (plain, window, door), roof
  pieces, porches, lean-tos, chimneys, upper storeys, signs. A map could pick sections per house,
  or let the tool vary them by a seed, so no two houses on a street match.
- Interiors for the houses you'd expect to go into (Hollis's, Mabel's store, the Rail Camp
  commissary), assembled the same way from floor, wall and furniture pieces.

**Done (2026-11-15).**
- Outside, every house is assembled from sections by its **variant** (one of four, from its map and
  place, so neighbours differ): its paint and roofing within the town's style, a front porch,
  dormers in a deep enough roof, flower boxes under the windows, a woodpile and barrels, and
  which end the chimney's at. Core and the art tool work the variant out the same way.
- A shop hangs a **sign with a money bag** by its door: an exit that goes in with `"sign": "shop"`.
- Inside, new furniture tiles (table, counter, store shelves, barrels, fireplace, rug) and a shop
  room assembled from them in a few arrangements. Mabel's store at the Crossroads, the Station
  Store, the Company Store and the Harbour Chandlery are now buildings you go into, with the
  shopkeeper behind the counter.
- Still to do: homes to go into (Hollis's and others), and shops in other towns (the Rail Camp
  commissary, the Landing).

### PT-4: 8-directional or 360° movement

**What's there now.** Walking already reads the stick or keys as a free 2D direction, so the party
can walk diagonally at any angle. But sprites have only four facings (down, up, left, right), and
attacks, techs and "facing" (what you're talking to, the lasso, the Hidebehind's "behind you") all
go one of those four ways.

**Ideas.**
- Render eight facings (the art tool turns the rig, so adding the diagonals is mostly more rows on
  each sheet: 8 rows per animation instead of 4) and let `Facing` have eight values.
- Aim attacks and techs along the true direction of movement (or the mouse, see PT-5) rather than
  snapping to four.
- Core rules that use facing (`FacingRules`, `Lurker.IsBehind`, swing posts) would need updating
  and retesting.

**Done (2026-11-15).** Eight facings: every character and critter sheet is rendered in eight
directions (the four there were, then the diagonals), and `Facing` has eight values. Characters
turn to the nearest of the eight as they walk (holding a facing until the way they're going is
well past the line between two, so they don't flicker), and swings, techs, the lasso, talking and
the Hidebehind's "behind you" all go along the true diagonal. A sheet drawn before this still
works, showing a diagonal side-on. Movement itself was already any angle.

### PT-5: Mouse support and tech timers

**What's there now.** No mouse input at all. Techs are picked from the tech menu (K), which pauses
the fight; a tech cooling down only shows "ready in Ns" inside that menu.

**Ideas.**
- Left click: walk to that spot (pathing round obstacles), or attack an enemy clicked on.
- Mouse wheel: cycle through the leader's techs without opening the menu; right click: use the
  chosen one, aimed at the cursor.
- A tech bar on the HUD showing the chosen tech and each tech's cooldown as a sweep or countdown,
  so you can see them come back.
- Aiming at the cursor ties in with PT-4: with mouse aim, attacks need more than four directions.

### PT-6: Telling locked buildings from open ones

**What's there now.** Every house has a door drawn on it, but only a few go anywhere: Gran's house
at the Crossroads, the Grafting House, the Almanac Press and the Marvel Works. The rest are just
pictures. A door you can use is a map exit on the door tile, and nothing about the house's art
says which kind it is.

**Ideas.**
- The art tool draws a door ajar (swung half open, dark inside, a little lamplight) on buildings
  whose door is an exit, and a shut door on the rest. The game knows which: a building with an
  exit on one of its door cells. The building's art name would carry it (`cabin_8x4_r2_d3o`), so
  the tool renders both kinds.
- Optionally, a shut door says so when you walk up to it ("Locked." or something from the
  townsfolk: "Mabel's not open till the stage comes in"), so trying it isn't a dead end.
- Ties in with PT-3: more houses with interiors means more open doors.

**Done (2026-11-15).** Left click walks there, round obstacles (a grid pathfinder in Core,
`PathFinder`); holding it keeps walking at the pointer. Clicking an enemy walks up and keeps
attacking it until it's down; clicking someone or something walks up and talks to it or uses it. A
ring on the ground shows each click. The mouse wheel picks one of the leader's techs and right
click uses it, aimed at the pointer. The **tech bar** in the bottom right shows the leader's techs,
the one picked, each one's energy cost, and while it cools down a bar filling back up and the
seconds left. Clicks also read dialogue and act cards on. Keys and stick still work as before and
always override a click.

**Done (2026-11-15).** A door that leads inside (an exit on it or on its doorstep: Gran's house,
the Grafting House, the Almanac Press) is drawn standing ajar, dark inside with lamplight on the
floor; every other door is drawn shut. The building's art name marks the open ones
(`cabin_6x4_r2_d2o`), so the art tool renders both. Trying a shut door gets a knock and one of a
few answers ("Locked. Somebody inside is snoring.") instead of nothing.

### PT-7: Music too loud, and too lo-fi

**What's there now.** Music and sound effects both start at 80% (`Settings`), so the music sits
as loud as the effects. The tunes are synthesised by `tools/Audio/synth.py` as 22 kHz mono 16-bit
WAVs: hard-edged square-wave leads (which alias, so they buzz), a triangle bass, a noise drum kit,
one simple echo, and every note at the same strength on the beat.

**Ideas.**
- Start music lower than the effects (around 50%), or mix the tracks quieter to begin with.
- Higher fidelity without losing the chiptune-ish folk feel:
  - 44.1 kHz and stereo, with the voices panned a little apart.
  - Band-limited oscillators (PolyBLEP) so the squares stop buzzing, and a gentle low-pass on them.
  - Warmer voices for the folk instruments: a plucked string (Karplus-Strong) for banjo and guitar,
    a bowed-sounding lead with vibrato and a soft attack for the fiddle, a breathy whistle.
  - Some life in the playing: notes a little louder or softer, a touch of swing, slides into notes.
  - A small room reverb in place of the single echo, and a limiter on the master so it's even.
- Keep the files small: Godot can compress imported WAVs (QOA), which suits longer 44.1 kHz stereo
  tracks.

**Done (2026-11-15).** Music now starts at 50% (effects stay at 80%). The tunes are re-rendered by
a new engine (`tools/Audio/music.py`) at 44.1 kHz stereo: the same melodies, played on a bowed
fiddle (a smoothed saw with a slide into each note and late vibrato), a breathy whistle, a softened
chip lead for the trail, a music box for the flashbacks, and plucked banjo, guitar and upright bass,
with brushes on the hoedown. The playing has swing, softer and louder notes and a little looseness;
the instruments are panned apart, with a small room reverb. The boom is gone: the share of each
tune below 150 Hz went from about 75–80% to 2–26%, with more presence where the lead sits. Every
tune is levelled to the same loudness and loops without a seam. Godot compresses them on import
(QOA), so the bigger files don't swell the build.

### PT-8: Mouse buttons in the options

**Done.** Options has a Mouse page beside Controls with four uses: Walk / talk, Attack, Use tech
and Pick tech. Each can go on the left, right or middle button, the wheel, the back or forward
side button, or off. Left and right step through them, or interact and then click the button you
want. Giving a button to one use swaps it with whatever had it, so no button ever does two things.
The defaults are left to walk (or go and talk to, or attack, what you click on), right to attack
(go after the enemy under the pointer, or swing towards it; caught in a net, it struggles),
middle to use the picked tech at the pointer, and the wheel to pick a tech. The tech bar's hint
follows whatever's set, and the choice is kept with the other options.

### PT-9: A harder fight

**Done.** A hit used to stun an enemy for longer than the gap between swings, so mashing kept
anything (bosses too) from ever fighting back. Now:

- **Poise.** Every hit wears down an enemy's poise (by its power, half as much again for a heavy
  blow like a combo's last swing) and only a broken poise staggers it, with STAGGER and a thud. Until
  then it carries on, wind-ups included. After a stagger it can't be staggered again for 2.2
  seconds (4 for a boss), so it always gets its turn. Poise comes back after 2 seconds without being
  hit. Lassos, nets and the like still hold it whatever its poise.
- **Harder hits.** On Normal, enemies hit 40% harder than their stats.
- **Difficulty.** A new first row in Options: Story (hits as the stats say, half the poise), Normal,
  and Hard (80% harder hits, 40% more poise).
- **Slower levels.** Each level needs 15 + 10 x level + level squared XP (26, 39, 54, 71...), and
  an enemy more than two levels below you is worth a fifth less for each level past that, down to a
  tenth. An enemy's level comes from its attack unless set. A boss is worth about one level.
- **Smarter enemies.** Wranglers, rustlers, the Works foremen, the Hall ushers, the Type Man and
  snapping turtles guard from in front (GUARD; a quarter of the damage and poise): get round them
  or catch them after they swing. Wolves, coyotes and javelinas circle before they go in, so a pack
  comes from all sides. The cats, badgers, bears, the glawackus, the hodag and Quill hit straight back
  with a quick wind-up when they get their feet again after a stagger, with a "!" as the only warning.

### PT-10: Battles on the map

**Prototype.** Options has **Fights: Turns / Action** (Turns by default) and **Battle time: Wait /
Active**. With Turns, a fight on Creek Road becomes a battle where you stand. An enemy that spots
the party comes at it first (you can still get away), and the battle starts once it's within 56 px
with nothing in between, or as soon as the party hits one. Nothing lands a blow outside a battle on
these maps. Only enemies within 72 px of the one that started it join; the rest hold still. The party
lines up across the way to the enemies, 36 px apart, turned round until there's clear ground (never
on an exit or the map's edge). Everyone has a time gauge (2.5 s for the party; enemies 2.6 to 5.5 s,
quicker for fast ones). One turn plays out at a time (the gauges keep filling meanwhile); Wait stops the battle only while a command is picked.
How it opens decides the gauges (see "Openings" below).

- **Party turn:** Attack (walk up, one swing, walk back), Techs (a heal goes from the middle of the
  party; a combo sends the pair either side of the target so it's in the line between them, and
  takes the partner's turn too), Items (pick who), Legends, Guard (half damage until their next
  turn) and Run (the enemies lose track of you for 3 s). Cooldowns don't apply in a battle; energy
  does.
- **Enemy turn:** walks up, winds up (the shudder, with a beat to see it), strikes, walks back.
  Throwers throw from where they stand. A pack goes for the same one. A stagger knocks half a gauge
  off; a counter-hitter gets a turn straight away once it's back on its feet. Guards still block
  hits from in front.
- **Playtest 2:** no hits before a battle starts (they hold back and walk in); only close enemies
  join; a battle Attack is one swing (power 16), not the combo.
- **Real-time fights (Fights: Action and every other map):** an enemy that has struck or been struck
  stays in the fight however far it is from home, and only gives up if the party gets two and a half
  times further off than it would usually let them go, or it's blinded. It still dodges about.
- **Blows are rolled, not found by touching** (`BattleOdds`). Every blow in a battle is decided
  first: 5% of swings and lunges simply miss (techs never do), then the one on the receiving end
  may dodge. The party dodges 8% of the time, 2% more for each level above the enemy (3% to 30%).
  An enemy dodges more the quicker it is and the higher its level than the party's (0 to 25%).
  Techs are half as easy to dodge, and anything reeling or caught in a net can't dodge. The swing,
  lunge or throw then only shows the result: a hit lands its damage as the swing or lunge arrives;
  a dodge is a sidestep or a hop back with DODGE; a miss is MISS (a missed throw lands wide). A
  tech catches the enemy it was aimed at and any other inside its area, each rolled on its own.
  Nothing in a battle is hurt by touching a hitbox.
- **Playtest 3:** on a battle map nobody fights outside a battle. Attack, a right click on an
  enemy, or a damaging tech near one (within about 90 px, nothing in between) starts the battle with
  the party's head start instead; the followers just follow (no chasing enemies) until a battle
  starts. Everyone walks to their battle places, and up to their targets, round trees and fences by
  the map's path-finding (anyone held up for over half a second counts as there). A combo's pair
  stand either side of the target across the party's line if there's clear ground, or turned round
  the target until there is.
- **Combos and legends, checked in battles** (scripted runs; `battle:combo/<tech>` and
  `battle:legend/<id>` dev steps): all five combos (Crosscut Saw, Log Jam, Rope and Hammer, Two
  Tellers, Lay the Line) send the pair 52 to 68 px apart either side of the target and land on it
  (Lay the Line caught two). All nine legends play and clear the battle; a feat in a battle hits only
  the enemies in it. Annie's, Stormalong's and Joe's feats used to freeze the game (in real-time fights
  too): they waited for a wave that had already finished coming in. Fixed. Scripted test runs are
  silent.
- **Rolled out to every map** (Fights: Turns), except the Hidebehind's stacks: a lurker on the map
  keeps fights there real-time, since its trick (hiding at your back until you switch who you steer)
  needs it. Bosses and big critters with a sweep use it in battles when it would catch two or more of
  the party (and now and then anyway): they walk in among them, wind up, and everyone in reach is
  rolled for. There's no running from a boss. The boss bar and boss music now show in a battle too.
  Checked with scripted auto-battles (`battle:auto/on`, `spawnnear:enemy/dx/dy`) on a road in every
  region and against the hodag and the critter wagon: every battle ran to the end and was won (8 to
  50 s; the hodag 31 s, the wagon 50 s), the boss bar showing throughout.
- **Guarding is rolled too:** in a battle, a guarding enemy blocks 40% of swings (20% of techs) that
  it doesn't dodge, whichever way it faces, and never while reeling: a block lets a quarter through
  and shows GUARD. (Facing used to decide it, and since enemies face the party in a battle, a
  snapping turtle shrugged off nearly everything.)
- **Back to their places:** after each turn, anyone knocked back, sidestepped, hopped or lunged off
  their place walks back to it, so the lines keep their shape. A place is wherever each one really
  stood once the opening walk-in was done (a big body that can't quite fit its planned spot no
  longer stops the same few pixels short every time).
- **Openings** (the enemy used to go first nearly every time: it saw the party from further off
  than the party could challenge it, and whoever started the battle got a big head start):
  - *Even* (the usual): both sides saw each other coming. Gauges start a quarter to a half full
    (the enemies' a touch more), so who goes first is down to speed and luck. Shows BATTLE!
  - *Ambush*: an enemy comes at the party's back, or it's the kind that lies in wait (`"ambush":
    true` in `enemies.json`: snakes, gators, snapping turtles, panthers and mountain lions, the
    wampus cat, splinter cat, agropelters, whirling whimpus, snallygaster, wolf spider, scorpion,
    hoop snake, rustlers). The party's gauges start empty; the enemies' most of the way. Shows
    AMBUSH!
  - *First strike*: the party challenges something that hadn't noticed them, or that they reached
    from behind. The other way round. Shows FIRST STRIKE!
  - Enemies now see only half as far behind them as in front (everywhere, real-time fights too), so
    creeping up from behind is how you catch one unawares.
  - Checked with scripted runs: a wolf seen coming opened Even; a rattlesnake opened Ambush (both
    enemies went before Wren); a wolf from behind opened Ambush; creeping up behind a wolf to
    64 px (it didn't notice) and challenging it opened First strike; challenging one face to face
    opened Even.
  - **Playtest 4:** running up to an enemy still opened as an ambush (any snake or big cat that
    reached you counted, whichever way you were going), and a first strike never turned up (most
    enemies notice you before you can challenge them). Now judged from the leader: going at it
    (attacking it in reach, or running at it) is always a first strike; it coming at the leader's
    back is an ambush, and so is an ambusher coming at them from anywhere they weren't looking
    (more than about 60 degrees off); anything else is even. Checked: ran at a wolf, first strike;
    walked away from one, ambushed from behind; a rattlesnake from the side, ambushed; stood facing
    a wolf, even.
- **Stagger, reworked for turns** (playtest 4: it never seemed to happen). Poise came back after
  2 s without a hit, and turns come about 2.5 s apart, so single swings never broke it; and a break
  only knocked back a turn gauge nobody could see. Now, in a battle, an enemy's poise only comes
  back when it takes its turn, so two or three blows between its turns break it. Broken, it loses
  its turn (its gauge empties), can't dodge or guard, and takes half as much again from every hit
  until its next turn; it can't break again till then. A break shows BROKEN! (it used to say
  STAGGER, which real-time fights still do). Cats and bears still hit straight back when they get
  their feet, which ends their break. Checked in auto battles: the hodag broke five times in one
  fight; wolves, coyotes and rattlers broke too; a black bear didn't (heavy, lots of poise).
- **Each enemy's own status in a battle**, under its feet: health (red), its turn gauge (blue,
  bright when its turn's due) and its poise (amber, emptying as it's hit; flashing red while it's
  broken), with BROKEN or BLIND written under them.
- **The boss bar goes to the top of the screen in a battle** (it was hidden behind the party's
  status and commands along the bottom).
- **Boss battles are fought in the middle of the map**, or as near it as there's room (the
  boss's spot needs open ground all round it, and somewhere the boss can walk to; it moves at most
  14 tiles from where the boss was). Checked: the hodag's den and the wranglers' camp both put the
  boss in the middle.
- **Enemies outside a battle hold still** for as long as it lasts. The ones there when it began
  always did (0 px moved, measured); anything that turned up after it began didn't, and wandered.
  Now nothing outside a battle moves while one's on.
- **Still to look at:** enemies walk straight at their target and can be held up by fences; bosses
  and set pieces haven't been tried; the numbers (gauge times, enemy damage with no dodging) are a
  first guess.

### PT-11: Items and legends; the pause menu

**Done.** A **pack** on its own key (I, or Back on a pad): Items (use any consumable on anyone in
the party, on the field or not), Legends (call one once the gauge is full), Party, Tactics, Quests
and Notebook. In a battle, items and legends are in each member's commands; in real-time fights the
quick tech menu (K) still has them. The **pause menu** (Esc) is now just Resume, Load, Options and
Quit.

### PT-12: The notebook

**Done.** Its own key (N, or the right stick on a pad), as well as in the pack. Titles stay in
Gran's hand, but the tales and what Wren found out are now in the game's print at twice the size,
and both the list and the page scroll (left/right or the wheel to read on).

### PT-13: Paul's tale, shown rather than told

**Built** (the model for the other legends; see `docs/legend-tales.md`). Paul isn't at camp when
you get there: Sam says he's gone up the trail north after Babe.

- **The Blue Snow** (new map, north of camp, up a signed trail): blue snow falling, and Paul's
  footprints frozen into ponds all the way up the hill. Paul tells you in a few lines that Babe ran
  off since the hodag took his axe, to where he found her as a calf.
- **Herding Babe:** she shies from whoever comes close (within 4 tiles), faster the closer they
  are, and slides along trees rather than sticking. Get round behind her and drive her down the
  hill to Paul. Then the two of them go home to camp.
- **The griddle:** back at camp, Sam's griddle is so big you skate on it with bacon on your boots.
  A screen of its own: the move keys push, you slide, and every cell you pass is greased. After
  5 s the batter comes down from the far end a row at a time; a greased cell makes a flapjack, an
  ungreased one sticks. More than 16 stuck (of 112) and you scrape it off and go again.
- **Breakfast:** Paul eats a stack as tall as a pine, then tells you about the hodag and his axe
  (the old intro, now after you've seen who he is).
- **His first swing:** bring the axe home and Paul walks out to the pines, swings once, and a whole
  forty comes down: the trees east of camp become a clearing of stumps (a plate of flapjacks in the
  middle), then he teaches the sweep and tells you about Ada.
- **The Great Telling** has Babe in it now, after the hodag.
- A save from past Paul's axe gets Babe home, breakfast and the forty done on load, so its quest
  log doesn't reopen.
- Checked with scripted runs (`herd:on`, `griddle:on`): Babe driven down in about 8 s along the
  map's path, the griddle saved, breakfast, the swing and the clearing all played in order.
- **To try in play:** whether herding Babe is fun or fiddly by hand; whether the griddle is too easy
  or too hard by hand (the autopilot gets 100%, a person won't); the swing is quick (the trees just
  go, under a sweep ring and a shake).

### PT-14: John Henry's tale, shown rather than told

**Built** (the second legend; see `docs/legend-tales.md`).

- **Arriving at Big Bend:** nobody's working the tunnel, but a hammer rings somewhere west. A sign
  points to the cut.
- **The Cut** (new map, west of the rail camp): rails running into a notch in the mountain and
  stopping at the rock. John Henry explains steel-driving in a few lines: his shaker, Little Bill,
  has hurt his hand, and the company's racing him against a steam drill at dawn.
- **Shaking steel** (a screen of its own): a ring closes on the steel's head as each blow comes;
  press interact (or attack) as it lands. Within 0.1 s is good (half a foot), within 0.2 s fair (a
  quarter); anything else binds the steel, and John waits a beat. Practice ends at 4 feet.
- **The night before the race:** rest at the camp fire, and after midnight the parked drill breaks
  loose and tears into the tunnel. You watch John run in and hold the roof up while the night crew
  walk out past him. That used to be a line in his intro. The rail camp stays night until the drill's
  stopped.
- **The race:** after the tunnel, John races the drill and you hold the steel: 30 blows, the beat
  quickening from 1 s to 0.62 s, the drill boring 0.4 ft a second beside you. Good turns all the way
  win about 15 feet to 10; fair turns alone lose. Lose and John says go again. Then he tells you
  about Ada holding his lantern and teaches Pete.
- **The Great Telling** has the race in it now, after the drill.
- A save that had already met John at the rail camp skips the cut and the night on load.
- Checked with scripted runs (`steel:on`): practice, John going to camp, the night scene, the race
  won 15 feet to 10, and his story after, all in order.
- **To try in play:** whether the timing feels right by hand (the windows, the quickening); whether
  the night scene reads in the dark; whether John's ending should go further (see the plan's
  questions).

### PT-15: The other six legends' grounds

**Built** (see "As built" in `docs/legend-tales.md`). Each legend now has a small map on the road
just before their home, where you do something from their tale with them before you learn who
they are:

- **The Seed Road** (between Zane's Trace and the orchard): plant three seeds for a barefoot
  stranger with a pot on his head, each one an apple tree on the spot; free a trapped wolf by
  choosing to go slow. Then he goes on up to the orchard, and turns out to be Johnny Appleseed.
- **The Levee** (between the bluff road and the landing): a storm, and the levee's breaking right
  across the road. Pass sandbags on the beat (the timing game) against the rising river; lose and
  you go again. Then the tall woman hauls a swamped keelboat in and threads a pearl. That's Annie.
- **Two-Summers Farm** (between the cattle trail and the station): so hot the corn's popping, and
  the buffalo think the popcorn's snow. Herd all three into the barnyard (like Babe). Then the tall
  Swede takes one of the summers back: Febold.
- **Coyote Draw** (between the Pecos trail and the Rio Grande camp): three coyotes, Bill's family,
  sit in the trail waiting for him. Howl back and they let you by. Then race the woman on the
  catfish down the river (the keelboat race, on catfish) to her camp: Sue.
- **The Mill Town Fair** (between the Mon road and Mill Town): try the strength contest's bar (the
  timing game, lifting on the beat); then the man made of steel lifts it, contestants and all, and
  turns down a dance with Mary Mestrovich because he'd rather work: Joe.
- **The Narrows** (between the shore road and the harbour): a ship wedged in a channel. Soap her
  hull, three buckets, and she slides through leaving the cliffs white; then haul the anchor on the
  beat against the kraken. The giant sailor's Stormalong.
- Each legend's quest now starts on their ground, and their intro at home opens remembering you.
  A save that had already met them at home skips their ground's deeds on load.
- Checked with scripted runs (`herd:on`, `steel:on`, `race:on`): every ground's deeds and scenes
  played in order, the levee and the kraken won 15 to 10, the catfish race won and landed at
  Sue's camp.
- **To try in play:** whether each ground's too short or too plain (they're simpler maps than
  Paul's and John's); the sandbag, contest and kraken pictures are simpler than John Henry's;
  herding three buffalo might be tedious. Not added to the Great Telling yet (Paul's and John's
  are).

### PT-16: Decorations, and the lie of the land

**Built.** Maps looked like test levels (one ground everywhere, square edges, nothing between the
trees). Rather than paint every map, the tile grid stays (collision, path-finding, battles and the
story's map changes all use it) and gets two things on top:

- **A decoration layer**: tufts, flowers, pebbles, leaves, puddles, mud, wagon ruts, cracks, sand
  ripples, bones, snow drifts, popcorn, shells, ash, sawdust, moss (flat, under everyone) and ferns,
  reeds, cattails, tall grass, mushrooms, tumbleweeds, logs, saplings, sunflowers, driftwood and
  dead bushes (standing, sorted with the characters, so you walk behind them). None of them blocks
  anyone. Every map is sprinkled by ground type; maps can add their own or place them by hand.
- **Landforms by region**: new grassy hills and white chalk cliffs, as well as rock cliffs and
  mesas, stamped over open ground and trees to suit each region: mountains (with the odd cave
  mouth) in Appalachia, up the North Road and round the hodag's den; mesas in the Southwest; hills
  and ponds in the Northwoods and Ohio; rolling hills on the plains; bluffs along the Mon and the
  Mississippi; chalk on the coast. Never on roads, water or buildings, never near people, spawns,
  exits or enemies, and a landform is undone if anything that could be walked to before can't be
  afterwards. 22 maps changed; Harbour and Mill Town had no room.
- **The six legends' grounds shaped by hand**: the Seed Road in a valley between hills with a
  creek under the road; shacks behind the levee; Two-Summers Farm's windmill, hills and popcorn
  drifts (gone once the buffalo are in); Coyote Draw a real canyon; the fair a cobbled square
  between brick mills above a river bluff; the Narrows' brown cliffs turning white once the Courser
  scrapes through.
- **To look at in play:** whether the decorations are too many or too few, and whether any
  stamped hill or mountain sits somewhere odd (they're placed by a script, checked for reachability,
  not by eye). Cave mouths are only alcoves: none leads anywhere yet.

### PT-17: John Henry's tale out of order; techs in battles

**Playtest 5: "I beat the engine but there's no John."** The tunnel was open from the start and the
drill was always in it, so you could go straight in and beat it before ever finding John at the
cut, and John only comes to camp after the practice there. The way west to the cut was a one-tile
gap at the camp's edge, easy to miss. Fixed:

- **The tunnel is barricaded** ("TUNNEL CLOSED. THE RACE IS AT DAWN", and you hear his hammer to the
  west) until the night the drill breaks loose and smashes through it.
- **The way to the cut** is a path two tiles wide off the camp's west edge, with the sign beside it.
- **Paul's had the same hole:** the hodag's den was open before Babe and breakfast. A rockslide
  now blocks the den trail until Paul's eaten (he rolls it away).
- **Old saves only:** saves now have a version (2), and only saves made before the legends' deeds
  get the deeds they're past marked done on load. Before, a new player who'd walked past a deed
  (or beaten the drill early, as here) could have it quietly marked done on reload. **A save that
  already beat the drill without John** is from before, so on loading it John's at the camp,
  ready to race.

**Techs in battles.** Many techs were weighed for real-time fights against a combo of quick swings,
and in a battle (where Attack is one swing of power 16, for nothing) several were worse than
Attack while costing energy, and some of what they did meant nothing: lunges and knockback when
nobody moves, a lasso's pull, blindness (it only stopped enemies seeing you), and "around" techs
reached only a step or two, so they rarely caught more than one enemy. Heals never grew, though
everyone's HP does. Now, in battles only (real-time fights are as they were, except heals):

- Damaging techs hit 1.6 times their power (and so wear poise down faster too).
- "Around" techs reach the whole group round their user.
- Lunging techs (Log Roll, Pole Vault) bowl on into the enemy beside their target.
- A lasso or line yanks: the enemy loses a third of its turn.
- Blinded enemies miss 45% of the time, and the blindness wears off as the battle goes on.
- Heals grow an eighth for every level past the first, everywhere.
- The battle menu says what each tech does in a battle, under its usual description.
- Checked in scripted battles: Whirlwind and Log Roll each hit both wolves of a pair.

| Tech | Who | Cost | Before (battle) | Now (battle) |
|---|---|---|---|---|
| Whirlwind | lead | 8 | power 9, round you, reach 26 (often one enemy) | power 14, every enemy round you |
| Rally | lead | 10 | Heals 30 at every level | Heals 30 at level 1, 64 at 10, 101 at 20 |
| Overhand Chop | pete | 8 | power 18, one enemy | power 29, one enemy, heavy on poise |
| Log Roll | pete | 6 | power 9, one enemy (the lunge did nothing) (weaker than Attack) | power 14, bowls on into the one beside it |
| Axe Sweep | lead | 9 | power 14, one enemy (weaker than Attack) | power 22, one enemy, heavy on poise |
| Hammer Drive | pete | 10 | power 24, one enemy | power 38, one enemy, heavy on poise |
| Spike Drive | polly | 8 | power 15, one enemy, cracks armour | power 24, one enemy, cracks armour |
| Track Shaker | polly | 12 | power 10, round you, reach 32 (often one enemy), cracks armour | power 16, every enemy round you, cracks armour, heavy on poise |
| Pole Vault | mike | 7 | power 12, one enemy (the lunge did nothing) (weaker than Attack) | power 19, bowls on into the one beside it, heavy on poise |
| Haymaker | mike | 10 | power 22, one enemy | power 35, one enemy, heavy on poise |
| Lasso | sue | 6 | power 8, one enemy, pull did nothing (weaker than Attack) | power 13, one enemy, yanks: it loses a third of its turn |
| Hogtie | sue | 9 | power 12, one enemy, ties it up (broken) | power 19, one enemy, ties it up: loses its turn |
| The Bear That Ate the Stove | gran | 10 | power 34, one enemy, cracks armour | power 54, one enemy, cracks armour, heavy on poise |
| The Twister That Went Home | gran | 10 | power 22, round you, reach 62 (often one enemy) | power 35, every enemy round you, heavy on poise |
| The Blue Snow Winter | gran | 10 | power 14, round you, reach 70 (often one enemy), ties it up (broken) | power 22, every enemy round you, ties it up: loses its turn |
| The One That Didn't Get Away | gran | 10 | power 18, one enemy, pull did nothing | power 29, one enemy, yanks: it loses a third of its turn |
| Chicken Soup | gran | 12 | Heals 45 at every level | Heals 45 at level 1, 96 at 10, 152 at 20 |
| Grandpa's Tonic | gran | 12 | Heals 30 at every level | Heals 30 at level 1, 64 at 10, 101 at 20 |
| "You're Not Hurt" | gran | 12 | Heals 70 at every level | Heals 70 at level 1, 149 at 10, 236 at 20 |
| Crosscut Saw | lead + pete | 10 | power 22, the line between the pair | power 35, the line between the pair |
| Orchard Rally | lead | 14 | Heals 45 at every level | Heals 45 at level 1, 96 at 10, 152 at 20 |
| Annie's Heave | polly | 11 | power 22, one enemy, cracks armour | power 35, one enemy, cracks armour, heavy on poise |
| Log Jam | pete + mike | 12 | power 24, the line between the pair | power 38, the line between the pair |
| Fog Bank | lead | 12 | power 5, round you, reach 72 (often one enemy), blind did nothing | power 8, every enemy round you, blinded enemies miss 45% of the time |
| Rattler Whip | sue | 11 | power 22, one enemy | power 35, one enemy, heavy on poise |
| Rope and Hammer | sue + polly | 12 | power 26, the line between the pair, ties it up (broken), cracks armour | power 42, the line between the pair, ties it up: loses its turn, cracks armour |
| Drop Forge | pete | 12 | power 34, one enemy, cracks armour | power 54, one enemy, cracks armour, heavy on poise |
| Hinged Mast | mike | 12 | power 28, one enemy | power 45, one enemy, heavy on poise |
| Two Tellers | lead + gran | 14 | power 34, the line between the pair, ties it up (broken) | power 54, the line between the pair, ties it up: loses its turn, heavy on poise |
| Lay the Line | lead + polly | 12 | power 20, the line between the pair, cracks armour | power 32, the line between the pair, cracks armour |

Damage already grows with level through attack against defense (both sides' stats grow), so a
tech keeps its worth against Attack as you level; it was the heals that didn't.


### PT-18: Combos take both turns; no energy back in a battle

**Built.** From play past John Henry (the games look good):

- **A combo waits for both gauges.** Picking a combo used to take the picker's turn and empty the
  partner's gauge however full it was. Now it waits (the picker's gauge held full, both turn bars
  orange in the status panel, "WAITING ON PETE" if the partner's isn't full) until the partner's
  gauge fills too, then goes and empties both. The partner isn't offered a turn of their own while
  it waits. If either of the pair goes down first it's called off and the picker chooses again; if
  it can't go (not enough energy by then) the partner keeps their turn.
- **No energy trickles back in a battle** (it still does walking about between fights). A plain
  Attack that lands still gives 2 energy, and coffee and the like in the pack restore it, so techs
  have to be planned for: what you walk in with is most of what you get.
- **Also fixed:** the barricades at the rail camp's tunnel asked for a picture that doesn't exist
  ("boulders"); they're drawn as the usual rockfall now.
- **To look at in play:** whether battles now run dry too soon (the party's max energy is 20 to 30
  and most techs cost 8 to 14, so two or three techs a fight before Attack or the pack), and
  whether 2 energy for a landed Attack is enough of a way back.

### PT-19: The six legends' grounds in the Great Telling

**Built.** The Great Telling now has a deed from each of the six newer legends' grounds, each just
before that legend's boss, so it runs in the order things happened:

- Johnny asks for **the Seed Road** (the seeds and the wolf in the trap), before the grafted tree.
- Annie asks for **the levee** (the sandbags and the keelboat), before the Marvelous.
- Febold asks for **the popcorn blizzard** (the three buffalo), before the printed storm.
- Sue asks for **the catfish race** (and howling with Bill's coyotes), before the cyclone.
- Mary Mestrovich asks for **the strength contest** at the fair, before the Press.
- Stormalong asks for **the Narrows** (the soap and the kraken), before the Hidebehind.

Each is told plain, tall or taller like the rest, and can be one of the four deeds in Wren's Tall
Tale (drawn as the wolf, Annie, a bison, Sue, Joe and Stormalong). There are 17 deeds to tell now, up
from 11. The data check now fails if any deed's telling can't be reached: at a campfire, or along
the Great Telling.

- Checked with a scripted run: all seventeen tellings played in order through to
  `great_telling_done`; with the catfish race, the contest and the Narrows told taller and the
  buffalo tall, Wren's Tall Tale told those four, each with its own caption and picture.
- **To try in play:** whether seventeen tellings in a row is too long a sit at the fire (each is
  two lines and a choice). If it is, the Acts II to V tellings could move to campfires after each
  deed, as the wagon's does (the plan's still-to-do).

### PT-20: Checkpoints, to try any part of the story straight away

**Built.** `.\play <checkpoint>` starts a game partway through the story: `.\play list` shows
them, `--level=<n>` tries one at another level, `--party=<who>,<who>` picks who's on the field,
and anything played from one saves to its own folder.

- **Where:** each act's start, each boss (the wagon, the hodag, the drill, the grafted tree, the
  calliope, the Printed Storm, the cyclone, the Press), Quill, the Hidebehind, and the ending
  (Quill's story, then home to the Great Telling).
- **The party:** everyone who's joined by then, at the level for the region (about what clearing
  each map once earns: 6 for the wagon, 9 for the drill, 13 for the calliope, 18 for the cyclone,
  19 for the Press, 22 for Quill), in the best gear on sale there or earlier, knowing the techs
  finished quests teach, with five of the best heal and energy items, three smelling salts and
  four tonics.
- **The story:** every quest before it done, and what that implies (whoever's been talked to,
  set pieces played, arrival scenes passed where the party has already been). A map further back
  can still be a little off (a scene in an earlier part of the same region may play again).
- Checked by starting every one: all fifteen load at the right place with the right party and no
  errors; Quill's goes straight into his battle.
- **To try in play:** whether the levels feel right for each boss. They're a starting guess from
  the enemies' experience; `--level` moves them, and the kits in `game/data/checkpoints.json` can
  be edited.

### PT-21: The update check

**Built.** Like tube-runner's: a release build shows its version in the title's bottom-right corner
and asks GitHub, once at launch and in the background, for the latest release. If a newer one is
out, "Version x.y.z is out" shows over the title menu, with **Get version x.y.z** before Quit, which
opens that release's page in the browser (only a page of this repository's releases is ever
opened). **Options → Updates** turns it off. Development builds, scripted runs and checkpoints never
check, and nothing is said when the check fails.

- Checked: the release logic's tests (29, ported from tube-runner); a development run with
  `--fake-update=0.2.0` showed the notice and menu entry, and the Updates row in the options; an
  export stamped 0.0.1 showed "v0.0.1" in the corner, asked GitHub, got a 404 and carried on.
- Once the repository was made public, the 0.0.1 build's real check found v0.1.0 ("Update check:
  0.1.0 is out.").
- **To try:** v0.1.0 was released before this, so it has no update check. A player on a release
  from now on will be told about the one after it.

### PT-22: Voices

**Built.** Every line of dialogue is spoken, except the lead's own. Tess reads the narration and her
act cards, Gran sounds old (slower, lower, with a shake), Paul is deep and slow, and every legend
keeps their own voice in disguise. Townsfolk share a handful of voices by age. The text types along
with the voice, a little ahead of it, and the blips are left for lines with no recording. Advancing
or closing the box stops the voice. **Options → Voices** turns them off, and **Voice volume** sets
their level. Lines that name the lead are only spoken while the lead is still called Wren.

- Made with Kokoro (local text to speech, in Familiar's Docker setup) by `tools/Voice`: 1,028
  clips, 28 MB of Ogg Vorbis. Paul's and Gran's voices were picked by ear from samples.
- Checked: Whisper heard every clip back (`tools/Voice -- check`). Most of the 83 it flagged
  were only spelling (numbers as digits, "hide behind"), but Kokoro said Silas as "seal-us", the
  hodag as "hot egg" and Pecos as "Peek-os", read signs' "MI." as letters and a leading "..." as
  "dot dot dot". Those are respelled in voices.json's `say` (or dropped) and their 81 clips
  remade. A scripted run with the new
  `say:conversation` step played the opening act card, Gran joining (her voice and the narration
  in turn), and the Great Telling's arrival, where Tess's "{lead}! You're back!" was silent with
  the lead renamed Robin and spoken once named Wren again.
- **To try:** listen through a stretch with voices on: does the typing keep pace, does anyone
  sound wrong for who they are, and are names said right? A voice is changed in
  `game/data/voices.json` and only that character's lines are made again.
