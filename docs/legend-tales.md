# Legend tales: show the legend, don't tell it

**Status:** all eight are built (PT-13 to PT-15 in `docs/playtest.md`). Paul's and John Henry's
are as planned below; for the other six, see "As built" at the end: each got its own small map and
two deeds, a little less than planned.

## The problem

Every legend is met the same way: a long conversation at their camp explains who they are and
what's wrong. Then you go through a dungeon, fight one of Quill's machines, and they bless you. The
tale that made them a legend is mostly *said*: Paul's size, Babe, the race against the steam drill,
Johnny's kindness to animals. Even John Henry's race, the best of them, is played out in dialogue
lines.

## The idea

Each legend gets **their own ground**: one small new map (a screen or two) between the road and
their camp. On it, the party does **two or three short deeds** that come straight from the
legend's folklore. Some deeds they do *with* the legend, and some the legend does *in front of
them* on the map. By the time the existing quest starts, the player already knows who this is,
because they've seen it.

- The intro conversation shrinks to a few lines. The deeds carry the tale.
- Each deed is short (one to three minutes), and none of them is a fight, or not mainly one. The
  fights stay in the dungeon.
- The tale is told in order, so the deeds add up to the legend's whole story by the time the quest
  ends.
- Each deed gets a campfire telling entry (plain / tall / taller), so the party's own Tall Tale
  remembers it.

## Deed kinds (build once, reuse everywhere)

Seven kinds cover all eight legends:

| Kind | What the player does | Built from |
|---|---|---|
| **Timing** | Press on the beat (a ring closes on a mark), with a meter that fills or falls back | new, small UI |
| **Carry** | Pick up, carry, set down against a clock; heavy loads slow you | new: a carried prop on the leader |
| **Herd** | Walk behind animals to steer them to a pen or gate | enemy wander/flee AI with "flee from party" |
| **Ride** | Steer something fast down a course | the keelboat race (new rider look and course) |
| **Grow / build** | Something you place changes the ground: seeds become trees, fog laid becomes road, rails become a bridge | map tiles switched by flags (as rockfalls and the creek crossing already do) |
| **Kindness** | A critter that isn't fought: approach slowly, put away weapons, give it something | a "calm" encounter instead of a battle |
| **Watch** | The legend does the big thing on the map, scripted: moves, swings, effects, a line or two | cutscene steps on map actors |

## Legend by legend

Beats come from the folklore. The new map name is a working title.

### Paul Bunyan: **The Blue Snow** (Northwoods), built
The tale: a giant logger; Babe the Blue Ox, found as a calf in the Winter of the Blue Snow; a
griddle so big the cooks skated on it with bacon strapped to their feet; footprints that became
lakes.
1. **Babe's gone astray** (Herd): Paul's gone up into the blue snow after Babe, his footprints
   frozen into ponds all the way up the hill. She bolts from him (too big to sneak up on anyone),
   so you get round behind her and drive her down to him.
2. **Grease the griddle** (a skating game): breakfast for the whole camp. Skate across the giant
   griddle with bacon on your boots, greasing it before the batter lands. Then Paul eats, and tells
   you about the hodag.
3. **Paul's first swing** (Watch), after the axe comes back: he walks out to the pines and clears a
   forty in one sweep on the map, then tells you about Ada (her initials are already in the pine).
Hands into: the hodag's den (unchanged).

### John Henry: **The Cut** (Appalachian Rail), built
The tale: a steel-driving man on the railroad; a shaker holds the steel while he swings; he raced
the company's steam drill through the mountain and won. (In the song he dies with his hammer in his
hand; see "Questions" below. The game doesn't show it yet.)
1. **Shake for John Henry** (Timing): you follow his hammer to the cut, west of the rail camp. His
   shaker, Little Bill, has hurt his hand, so you hold and turn the steel while John swings. Miss
   the beat and the steel binds, and he waits while you set it right.
2. **Hold the timbers** (Watch): the night before the race, the company's drill breaks loose and
   tears into the tunnel. John runs in and holds the roof up while the crew get out. (Watched; the
   party doesn't do the carrying.)
3. **The race** (Timing), after the tunnel: played, not narrated. You hold the steel; John's depth
   against the drill's, the beat quickening. Then he tells you about Ada holding his lantern.
Hands into: Big Bend Tunnel (unchanged).

### Johnny Appleseed: **Seed Road** (Ohio Valley)
The tale: barefoot, with a tin pot for a hat; he planted ahead of the settlers and gave the
saplings away. He was kind to every creature: he freed a trapped wolf, shared a hollow log with a
bear and her cubs, and put out his fire so the moths wouldn't burn.
1. **Plant as you walk** (Grow): a bare road. Drop seeds where Johnny shows you, and they come up as
   shade trees that make the path across.
2. **The trapped wolf** (Kindness): a wolf in a trap that snarls if you come at it. Go slow, put
   away your weapons and open the trap. It follows you through the region afterwards.
3. **Rain and the hollow log** (Kindness/Watch): a downpour; Johnny shares the log with a bear
   family, and the party has to stay calm beside them.
Hands into: the orchard and the grafting house (unchanged; the flashback stays).

### Annie Christmas: **The Levee** (Mississippi)
The tale: a keelboat woman out of New Orleans, taller and stronger than any man on the river. She
wore a pearl necklace with a pearl for every man she bested, and she towed boats through storms.
1. **Load the boats** (Carry): a loading race on the levee. You carry one cotton bale; Annie
   carries three.
2. **The crevasse** (Carry, against a clock): a storm breaks the levee. Sandbag the gap beside Annie
   before the water reaches the shacks.
3. **The race with Mike Fink** (existing): when she wins, Annie adds a pearl to the necklace on
   screen.
Hands into: the Marvelous (unchanged).

### Febold Feboldson: **Two-Summers Farm** (Great Plains)
The tale: the pioneer who took on the plains weather. In the popcorn blizzard the heat popped the
corn, and the cattle took it for snow and froze. He cut the fog into strips and laid it on the
roads to keep the dust down.
1. **Popcorn blizzard** (Herd): it's popping white over the fields, and the cattle are shivering.
   Herd them into the barn before they freeze.
2. **Lay the fog** (Carry/Build): Febold saws a fog bank into strips. Carry them out and lay them on
   the dusty road, and the road settles into a way across the Dust Bowl.
Hands into: the Almanac Press (unchanged). The fog road replaces part of the Dust Bowl crossing.

### Pecos Bill: **Coyote Draw** (Southwest)
The tale: raised by coyotes; broke the horse Widow-Maker that nobody else could ride; roped a
cyclone. Sluefoot Sue rode a catfish down the Rio Grande.
1. **Bill's family** (Kindness): with Bill along, the coyotes in the draw don't fight. Howl back at
   them to cross their ground.
2. **Break Widow-Maker** (Timing): a bronco ride; lean with each buck to stay on.
3. **Sue's catfish** (Ride): down the Rio Grande on a giant catfish, round the rocks.
Hands into: the Mesas and the Cyclone Corral (unchanged; the flashback stays).

### Joe Magarac: **Mill Town Fair** (Steel Valley)
The tale: a steelworker made of steel. He won the strength contest for Mary Mestrovich's hand,
then said he'd rather work. He stirred molten steel with his bare hands and squeezed rails out
between his fingers. (In the tale he ends by melting himself down into the steel for a new mill;
see "Questions" below.)
1. **The strength contest** (Timing/Watch): lift the bar at the fair. Then Joe lifts the bar, the
   weights and the other contestants together.
2. **Rails by hand** (Carry/Build): at the furnace, Joe squeezes rails out of the pour. Catch them
   and lay them across the gap into the Marvel Works.
Hands into: the Marvel Works (unchanged).

### Old Stormalong: **The Narrows** (New England Coast)
The tale: a giant sailor whose ship, the Courser, was so big it had to be soaped to squeeze through
the Strait of Dover (the cliffs have been white ever since). He wrestled a kraken for his anchor.
1. **Soap the hull** (Carry/Timing): the Courser is stuck in the narrows. Lather her sides from
   bow to stern, and she slides through.
2. **The kraken's anchor** (Timing): a tug-of-war on the anchor chain beside Stormalong.
Hands into: the Fogbanks (unchanged).

## Building it

1. **The deed kinds, then Paul as the model** (done): Herd (`"herd"` on an NPC), the griddle (a
   set piece of its own), Watch (`"kind": "show"` set pieces: walk, face, act, say, set, wait, shake,
   sound, sweep, look), snow and ice tiles and snow weather, the Blue Snow map, and the trimmed
   intro. Playtest it, and adjust the pattern before going further.
2. **One legend at a time after that**, in play order: John Henry, Johnny, Annie, Febold, Pecos
   Bill, Joe, Stormalong. Each one is a new map, its deeds, a trimmed intro, telling entries and a
   playtest note, committed on its own.
3. Each new map follows the existing rules: art-tool tiles, region map entries, battles where there
   are enemies, and a scripted run to check it end to end.

## Questions

- **Sad endings.** John Henry dies with his hammer in his hand, and Joe Magarac melts himself into
  the steel. They're the heart of both tales. They could be shown (gently, as a telling at the
  fire, after the legend has helped), told as "some say..." legends while the game's version lives
  on, or left out.
- **Which legend first?** Paul is the first one players meet, so he sets the pattern. John Henry
  already has the most to build on.

## As built: the other six

Each has a small map of its own on the road just before their home (between the region's road and
the place they used to be met), where you see what they do before anyone tells you who they are:
they're "the barefoot stranger", "the tall woman" and so on until you reach their home, where their
intro now opens by remembering you.

| Legend | Their ground | Deeds | Left out (for now) |
|---|---|---|---|
| Johnny Appleseed | The Seed Road | Plant three seeds where he's scratched the ground (each comes up an apple tree); free a trapped wolf without fighting it (a choice) | The bear in the hollow log |
| Annie Christmas | The Levee | The levee breaks in a storm: pass sandbags on the beat against the rising river; then she hauls a swamped keelboat in and adds a pearl to her necklace | Loading the bales |
| Febold Feboldson | Two-Summers Farm | The popcorn blizzard: herd three shivering buffalo into the barnyard; then he takes one summer back | Laying the fog |
| Pecos Bill | Coyote Draw | Three coyotes (Bill's kin) block the trail: howl back; then race Sue down the Rio Grande on catfish, to her camp | Breaking Widow-Maker |
| Joe Magarac | The Mill Town Fair | The strength contest: lift the bar on the beat; then he lifts it with the contestants still hanging on, and turns down the dance | Rails by hand (Joe already bends a bar over the molten steel in the Works) |
| Old Stormalong | The Narrows | The Courser's wedged in the channel: soap her hull (three buckets), and she slides through, leaving the cliffs white; then haul the anchor against the kraken | |

New tools for these: the timing game comes in skins (sandbags, the strength contest, the kraken
tug-of-war, as well as John Henry's steel); a set piece of kind `"all"` sets a flag once several
others are all set (three seeds, three buckets, three buffalo); a race can be ridden on a catfish.

