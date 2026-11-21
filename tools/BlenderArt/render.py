"""
Renders the game's art in Blender and writes it into game/assets.

    blender -b --factory-startup -P tools/BlenderArt/render.py -- <assets dir> [only=a,b] [preview]

or just run tools/BlenderArt/render.cmd. ``only`` limits it to some subjects (by sheet or tile
name); ``preview`` writes every subject as a loose PNG into the given folder instead.
"""
import json
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from tallart import stage, people, critters, things, ground, buildings, worldmap, cards, portraits  # noqa: E402

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
out_dir = argv[0] if argv else os.path.join("game", "assets")
only = next((a[5:].split(",") for a in argv if a.startswith("only=")), None)
preview = "preview" in argv


def wanted(name):
    return only is None or name in only


started = time.time()
stage.reset()
shown = []

# Sheets for things drawn bigger in game are rendered bigger, so they stay one texel per pixel.
SCALES = {"paul": 2, "babe": 2, "hodag": 2, "steam_drill": 2, "critter_wagon": 2, "grafted_tree": 2, "calliope_engine": 2,
          "printed_storm": 2, "corralled_cyclone": 2, "the_press": 2, "hidebehind": 2, "quill_boss": 2,
          "stormalong": 2, "hugag": 2}
for name in list(people.LOOKS) + list(critters.BUILDERS):
    if wanted(name):
        make = people.sheet if name in people.LOOKS else critters.sheet
        img = make(name, SCALES.get(name, 1))
        shown.append(img)
        stage.save_png(img, os.path.join(out_dir, "sprites", "characters", f"{name}.png"))

# The order of the ground rows doesn't matter to the game (the manifest says where each kind is).
GROUND = ["Grass", "Path", "Flowers", "Water", "Bridge", "Floor", "Wall", "Roof", "Door", "Rail", "RailSide",
          "Stone", "Cliff", "Mouth", "Void", "CurrentNorth", "CurrentEast", "CurrentSouth", "CurrentWest", "Deck", "Blight",
          "Dust", "Wheat", "Sand", "Chasm", "Mesa", "Molten", "Iron", "Cobble", "Marble", "Plaster", "Brick", "Rug", "Snow", "Ice", "Hill", "Chalk"]


def write_json(data, path):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=1)
        f.write("\n")


if not preview and wanted("ground"):
    img, manifest = ground.atlas(GROUND)
    stage.save_png(img, os.path.join(out_dir, "tilesets", "ground.png"))
    write_json(manifest, os.path.join(out_dir, "tilesets", "ground.json"))
if not preview and wanted("objects"):
    img, manifest = things.objects_atlas()
    stage.save_png(img, os.path.join(out_dir, "tilesets", "objects.png"))
    write_json(manifest, os.path.join(out_dir, "tilesets", "objects.json"))
if not preview and wanted("decor"):
    from tallart import decor
    img, manifest = decor.sheet()
    stage.save_png(img, os.path.join(out_dir, "sprites", "decor", "decor.png"))
    write_json(manifest, os.path.join(out_dir, "sprites", "decor", "decor.json"))
if not preview and wanted("props"):
    img, manifest = things.props_sheet()
    stage.save_png(img, os.path.join(out_dir, "sprites", "props", "props.png"))
    write_json(manifest, os.path.join(out_dir, "sprites", "props", "props.json"))

if wanted("buildings"):
    maps_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "game", "data", "maps")
    anchors = {}
    for name, (w, h, roof, doors, style, opens, variant, sign) in buildings.all_shapes(maps_dir).items():
        img, anchor = buildings.cabin(w, h, roof, doors, style, opens, variant, sign)
        anchors[name] = dict(anchor=list(anchor))
        shown.append(img)
        stage.save_png(img, os.path.join(out_dir, "sprites", "buildings", f"{name}.png"))
    if not preview:
        write_json(anchors, os.path.join(out_dir, "sprites", "buildings", "buildings.json"))

# Dialogue portraits: one for every person there's a look for.
if wanted("portraits"):
    for name in people.LOOKS:
        img = portraits.portrait(name)
        shown.append(img)
        stage.save_png(img, os.path.join(out_dir, "portraits", f"{name}.png"))

if wanted("cards"):
    img = cards.campfire()
    shown.append(img)
    stage.save_png(img, os.path.join(out_dir, "sprites", "cards", "campfire.png"))

if wanted("worldmap"):
    img = worldmap.paint()
    stage.save_png(img, os.path.join(out_dir, "worldmap", "worldmap.png"))
    write_json(worldmap.projection(), os.path.join(out_dir, "worldmap", "worldmap.json"))

if preview:
    for name, make in [("oak", things.oak), ("pine", things.pine), ("bush", things.bush), ("stump", things.stump),
                       ("rock", things.rock), ("fence", lambda: things.fence(10)), ("boulders", things.boulders),
                       ("sign", things.sign), ("chest", lambda: things.chest(False)),
                       ("chest_open", lambda: things.chest(True)), ("campfire", things.campfire)]:
        if wanted(name):
            img, _ = make()
            shown.append(img)
            stage.save_png(img, os.path.join(out_dir, f"{name}.png"))
    stage.save_png(stage.contact(shown), os.path.join(out_dir, "contact.png"))

print(f"done in {time.time() - started:.0f}s")
