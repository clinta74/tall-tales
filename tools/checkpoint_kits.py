"""
Works out each region's checkpoint kit (the level, gear and supplies a party would have by the end
of it) and writes them into game/data/checkpoints.json, leaving the rest of that file alone.

    python tools/checkpoint_kits.py

The level is about what clearing each map in the regions so far once would earn (enemies come back
each visit, so a player who wanders will be higher); the gear is the best for each character in
the shops and chests of those regions; the supplies are the best heal and energy items on sale.
Run it again after changing enemies, maps, shops or items, or edit the kits by hand.
"""
import json
import re
from pathlib import Path

ROOT = str(Path(__file__).resolve().parents[1]).replace("\\", "/") + "/"


def load(p):
    s = open(ROOT + p, encoding="utf-8").read()
    s = re.sub(r"^\s*//.*$", "", s, flags=re.M)
    return json.loads(re.sub(r",(\s*[}\]])", r"\1", s))


en = load("game/data/enemies.json")
world = load("game/data/world.json")["regions"]
items = load("game/data/items.json")
shops = load("game/data/shops.json")
chars = load("game/data/characters.json")
order = ["crossroads", "northwoods", "appalachia", "ohio", "river", "plains", "southwest", "steel", "coast"]
names = {r: world[r]["name"] for r in order}
cast = ["lead", "pete", "polly", "mike", "sue", "gran"]
unique = {"thimble": "lead"}   # given once (Joe's thimble): only one of the party wears it


def xp_map(mid):
    d = load(f"game/data/maps/{mid}.json")
    tot = 0
    for e in d.get("enemies", []):
        if "kind" in e:
            x = en[e["kind"]].get("xp", 0)
        else:
            pool = e["pool"]
            x = sum(en[k].get("xp", 0) * v for k, v in pool.items()) / sum(pool.values())
        tot += x if e.get("flag") else x * e.get("chance", 1)
    return tot


def level(xp):
    lv = 1
    while xp >= 15 + 10 * lv + lv * lv:
        xp -= 15 + 10 * lv + lv * lv
        lv += 1
    return lv


def score(v):
    return v.get("attack", 0) * 1.2 + v.get("defense", 0) + v.get("hp", 0) / 5 + v.get("maxEnergy", 0) / 3


avail = set()
for c in cast:
    avail |= set(chars[c].get("starts", []))
cum = 0
kits = {}
for n, r in enumerate(order):
    for mid in world[r]["maps"]:
        cum += xp_map(mid)
        for e in load(f"game/data/maps/{mid}.json")["entities"]:
            if e.get("shop"):
                avail |= set(shops[e["shop"]]["items"])
            if e.get("gives"):
                avail.add(e["gives"])
    gear = {}
    for c in cast:
        best = {}
        for k in avail:
            v = items[k]
            kind = v.get("kind")
            if kind == "consumable" or (v.get("users") and c not in v["users"]) or unique.get(k, c) != c:
                continue
            if kind not in best or score(v) > score(items[best[kind]]):
                best[kind] = k
        gear[c] = [best[s] for s in ("weapon", "armor", "charm") if s in best]
    cons = [k for k in avail if items[k].get("kind") == "consumable"]
    heal = max((k for k in cons if items[k].get("heal") and not items[k].get("energy")), key=lambda k: items[k]["heal"])
    energy = max((k for k in cons if items[k].get("energy")), key=lambda k: (items[k]["energy"], items[k].get("heal", 0)))
    supplies = {heal: 5, energy: 5, "salts": 3}
    if heal != "tonic":
        supplies["tonic"] = 4
    kits[r] = {"level": level(cum), "gear": gear, "items": supplies, "money": 100 + 150 * n}


# Only the "kits" block is rewritten: the checkpoints and comments around it are kept.
lines = []
for i, r in enumerate(order):
    k = kits[r]
    gear = ",\n".join(f'        "{c}": {json.dumps(g)}' for c, g in k["gear"].items())
    lines.append(f'    "{r}": {{\n      // {names[r]}\n      "level": {k["level"]}, "money": {k["money"]}, "items": {json.dumps(k["items"])},\n'
                 f'      "gear": {{\n{gear}\n      }}\n    }}{"," if i < len(order) - 1 else ""}')
path = ROOT + "game/data/checkpoints.json"
text = open(path, encoding="utf-8").read()
start = text.index('  "kits": {\n') + len('  "kits": {\n')
end = text.index('\n  },\n  "checkpoints"')
open(path, "w", encoding="utf-8", newline="\n").write(text[:start] + "\n".join(lines) + text[end:])
for r in order:
    print(f"{r:12} level {kits[r]['level']:2}  {kits[r]['gear']['lead']}")
