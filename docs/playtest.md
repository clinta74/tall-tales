# Tall Tales — Playtest Notes

Notes from playing the game, and what's become of each. Add a session for each playthrough;
give each note an ID so the plan and commits can point at it (`PT-3`).

**Status key:** `open` not started · `partly` some of it is in already · `planned` given a phase
in [`plan.md`](plan.md) · `done` (say which commit) · `won't` (say why)

---

## Session 1: Act I (2026-11-15)

| ID | Note | Status |
|---|---|---|
| PT-1 | Act I is a little short: there should be longer journeys and travel with other mobs | open |
| PT-2 | The pond in town should be shaped more like a boot print | open |
| PT-3 | Houses need more diversity, inside and out; build them from sections that can be assembled | partly |
| PT-4 | Movement should be 8-directional or 360°, which may mean revamping the character models | partly |
| PT-5 | Mouse support: click to move and attack, mouse wheel to pick a tech, right click to use it, and an on-screen timer while techs cool down | open |
| PT-6 | You can't tell which buildings you can go into; maybe show an open door ajar on the ones that are | open |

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

### PT-2: The pond should look like a boot print

**What's there now.** Tess says Paul Bunyan stepped there, and the notebook says "sort of" shaped
like a foot, but on the map (`tutorial_town.json`, rows 18–23) it's a rectangle of water with a
flower border.

**Ideas.** Redraw it as a sole and heel with a toe end and the line of boot nails along one edge
(rocks or reeds), big enough that it reads from the screen. The water tile's banks already follow
whatever shape the water is.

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
