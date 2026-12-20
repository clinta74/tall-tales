"""
Builds the storyboard: one HTML page (builds/storyboard.html) for reading and reviewing the whole
story as the game data has it. It covers the acts and quests in order, each stage with the
conversations and scenes that finish it; every map with who and what is on it and what they say;
the set pieces as screenplays; every conversation, with where it's used; and every story flag,
with what sets it and what waits on it.

    python tools/storyboard/build.py            (or storyboard.cmd from the repository root)

It only reads game/data, so it's never out of date: run it again after changing the story. Review
notes made on the page stay in the browser and can be copied out as Markdown.
"""
import base64
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / "game" / "data"
OUT = ROOT / "builds" / "storyboard.html"
PAGE = Path(__file__).with_name("page.html")


def strip_jsonc(text):
    """The data files are JSON with // comments and the odd trailing comma (as the game allows)."""
    out, i, n, in_str = [], 0, len(text), False
    while i < n:
        c = text[i]
        if in_str:
            out.append(c)
            if c == "\\":
                out.append(text[i + 1])
                i += 1
            elif c == '"':
                in_str = False
        elif c == '"':
            in_str = True
            out.append(c)
        elif c == "/" and text[i + 1:i + 2] == "/":
            while i < n and text[i] != "\n":
                i += 1
            continue
        elif c == "/" and text[i + 1:i + 2] == "*":
            i = text.index("*/", i) + 2
            continue
        else:
            out.append(c)
        i += 1
    return re.sub(r",(\s*[}\]])", r"\1", "".join(out))


def load(path):
    return json.loads(strip_jsonc(path.read_text(encoding="utf-8")))


def rel(path):
    return path.relative_to(ROOT).as_posix()


def line_of(text, needle):
    at = text.find(needle)
    return text.count("\n", 0, at) + 1 if at >= 0 else 1


# ---- Load ---------------------------------------------------------------------------------------

characters = load(DATA / "characters.json")
lead = characters.get("lead", {}).get("name", "Wren")
party_names = {c["name"] for c in characters.values() if isinstance(c, dict) and "name" in c}

conversations = {}
for path in sorted((DATA / "dialogue").glob("*.json")):
    text = path.read_text(encoding="utf-8")
    for cid, lines in load(path).items():
        out = []
        for line in lines:
            if isinstance(line, str):
                out.append({"t": line})
            else:
                entry = {"t": line["text"]}
                if line.get("speaker"):
                    entry["s"] = line["speaker"]
                if line.get("choices"):
                    entry["c"] = [{k: v for k, v in (("t", c["text"]), ("sets", c.get("sets")), ("then", c.get("then"))) if v}
                                  for c in line["choices"]]
                out.append(entry)
        conversations[cid] = {"file": rel(path), "line": line_of(text, f'"{cid}":'), "lines": out, "refs": []}

acts = load(DATA / "acts.json")
quests = load(DATA / "quests.json")
setpieces = load(DATA / "setpieces.json")
tellings = load(DATA / "tellings.json")
notebook = load(DATA / "notebook.json")
legends = load(DATA / "legends.json")
world = load(DATA / "world.json")
enemy_defs = load(DATA / "enemies.json")
items = load(DATA / "items.json")
maps = {p.stem: (load(p), p) for p in sorted((DATA / "maps").glob("*.json"))}

portrait_of = load(DATA / "portraits.json")
portraits = {}
for look in set(portrait_of.values()) | {"lead"}:
    png = ROOT / "game" / "assets" / "portraits" / f"{look}.png"
    if png.exists():
        portraits[look] = "data:image/png;base64," + base64.b64encode(png.read_bytes()).decode()

# ---- Cross-references ---------------------------------------------------------------------------

flags = {}   # flag -> {"set": [ref], "read": [ref]}
problems = []


def ref(view, anchor, label, conv=None, piece=None):
    r = {"view": view, "anchor": anchor, "label": label}
    if conv:
        r["conv"] = conv
    if piece:
        r["piece"] = piece
    return r


def flag_set(flag, r, implicit=False):
    if flag:
        f = flags.setdefault(flag, {"set": [], "read": [], "implicit": True})
        f["set"].append(r)
        f["implicit"] = f["implicit"] and implicit


def flag_read(flag, r):
    if flag:
        flags.setdefault(flag, {"set": [], "read": [], "implicit": False})["read"].append(r)
        flags[flag]["implicit"] = False


def uses(cid, r):
    if not cid:
        return
    if cid in conversations:
        conversations[cid]["refs"].append(r)
    else:
        problems.append(f"{r['label']} uses the conversation '{cid}', which doesn't exist.")


def entity_name(e):
    """What to call an entity: its first speaker who isn't the party, or its id."""
    for cid in [e.get("dialogue")] + [w.get("dialogue") for w in e.get("when", [])]:
        for line in conversations.get(cid, {}).get("lines", []):
            s = line.get("s")
            if s and s != "{lead}" and s not in party_names:
                return s
    return e["id"].replace("_", " ").capitalize()


# Conversations carry on into others, and their choices set flags.
for cid, c in conversations.items():
    for n, line in enumerate(c["lines"]):
        for ch in line.get("c", []):
            r = ref("talk", cid, f"a choice in “{cid}”", conv=cid)
            flag_set(ch.get("sets"), r)
            uses(ch.get("then"), r)

# Acts and quests
for act in acts:
    r = ref("story", f"act-{act['id']}", f"Act {act.get('number', '')} card: {act['title']}".replace("Act  ", ""))
    flag_read(act.get("start"), r)
    uses(act.get("dialogue"), r)
for qid, q in quests.items():
    flag_read(q.get("start"), ref("story", f"quest-{qid}", f"quest “{q['name']}” starts"))
    for st in q["stages"]:
        flag_read(st.get("done"), ref("story", f"stage-{qid}-{st['id']}", f"“{q['name']}”: {st['goal']}"))

# Maps
map_info = {}
for mid, (m, path) in maps.items():
    text = path.read_text(encoding="utf-8")
    rows = m.get("rows", [])
    info = {"id": mid, "name": m.get("name", mid), "file": rel(path), "rows": rows,
            "entities": [], "scenes": [], "enemies": [], "changes": [], "exits": [], "conditions": []}
    for s in m.get("scenes", []):
        r = ref("places", f"map-{mid}", f"{info['name']}: arrival scene", conv=s.get("dialogue"))
        flag_set(s.get("flag"), r)
        flag_read(s.get("after"), r)
        uses(s.get("dialogue"), r)
        info["scenes"].append(s)
    for e in m.get("entities", []):
        name = entity_name(e)
        anchor = f"ent-{mid}-{e['id']}"
        label = f"{info['name']}: {name}"
        kind = e.get("kind")
        auto = f"{'opened' if kind == 'chest' else 'talked'}:{mid}/{e['id']}"
        flag_set(auto, ref("places", anchor, f"{label} (first {'opened' if kind == 'chest' else 'used'})", conv=e.get("dialogue")), implicit=True)
        uses(e.get("dialogue"), ref("places", anchor, f"{label}, first time"))
        uses(e.get("repeat"), ref("places", anchor, f"{label}, after that"))
        uses(e.get("afterJoin"), ref("places", anchor, f"{label}, on joining"))
        flag_set(e.get("sets"), ref("places", anchor, f"{label}, first time", conv=e.get("dialogue")))
        for w in e.get("when", []):
            r = ref("places", anchor, f"{label}, once {w['flag']}", conv=w.get("dialogue"))
            flag_read(w["flag"], r)
            uses(w.get("dialogue"), r)
            flag_set(w.get("sets"), r)
        for key in ("hiddenIf", "showIf", "joinsAfter"):
            flag_read(e.get(key), ref("places", anchor, f"{label} ({key})"))
        if e.get("joins"):
            flag_set(f"joined:{e['joins']}", ref("places", anchor, f"{label} joins", conv=e.get("afterJoin") or e.get("dialogue")))
        if e.get("herd"):
            flag_set(e["herd"].get("sets"), ref("places", anchor, f"{label}, herded home"))
        info["entities"].append({
            "id": e["id"], "kind": kind, "name": name, "at": e.get("at"), "look": e.get("look"),
            **{k: e[k] for k in ("dialogue", "repeat", "afterJoin", "sets", "when", "hiddenIf", "showIf", "joins",
                                 "joinsAfter", "gives", "shop", "herd", "heals", "swingWith") if k in e},
            "line": line_of(text, f'"id": "{e["id"]}"'),
        })
    for en in m.get("enemies", []):
        if en.get("flag") or en.get("dialogue"):
            kind = en.get("kind") or "?"
            nm = enemy_defs.get(kind, {}).get("name", kind)
            r = ref("places", f"map-{mid}", f"{info['name']}: {nm} beaten", conv=en.get("dialogue"))
            flag_set(en.get("flag"), r)
            uses(en.get("dialogue"), r)
            info["enemies"].append({"kind": kind, "name": nm, "at": en.get("at"), "flag": en.get("flag"),
                                    "dialogue": en.get("dialogue"), "boss": enemy_defs.get(kind, {}).get("boss", False)})
    for ch in m.get("changes", []):
        flag_read(ch.get("flag"), ref("places", f"map-{mid}", f"{info['name']}: the land changes"))
        info["changes"].append({"flag": ch.get("flag"), "at": ch.get("at")})
    for key in ("weather", "lighting", "ambient", "scatter"):
        for cond in m.get(key, []) if isinstance(m.get(key), list) else []:
            for fk in ("flag", "until"):
                if isinstance(cond, dict) and cond.get(fk):
                    flag_read(cond[fk], ref("places", f"map-{mid}", f"{info['name']}: {key} ({fk})"))
                    info["conditions"].append({"what": key, "kind": fk, "flag": cond[fk], "detail": cond.get("kind") or cond.get("ambient") or ""})
    for ex in m.get("exits", []):
        info["exits"].append({"to": ex.get("to"), "at": ex.get("at"), "size": ex.get("size", [1, 1]), "needs": ex.get("flag")})
        flag_read(ex.get("flag"), ref("places", f"map-{mid}", f"{info['name']}: the way to {ex.get('to')}"))
    map_info[mid] = info

# Set pieces
for sid, p in setpieces.items():
    r = ref("pieces", f"piece-{sid}", f"set piece “{sid}” ({p.get('kind')})", piece=sid)
    flag_read(p.get("on"), r)
    for f in p.get("of", []):
        flag_read(f, r)
    for key in ("done", "ends", "won", "lost", "sets"):
        flag_set(p.get(key), r)
    for st in p.get("steps", []):
        uses(st.get("say"), r)
        flag_set(st.get("set"), r)

# The Telling, the notebook, the world's roads
for tid in tellings:
    uses(f"telling_{tid}", ref("extras", f"telling-{tid}", f"the Telling: {tellings[tid].get('name', tid)}"))
for entry in notebook:
    r = ref("extras", f"note-{entry['id']}", f"notebook: {entry.get('title', entry['id'])}")
    flag_read(entry.get("shows"), r)
    flag_read(entry.get("found"), r)
    for more in entry.get("more", []):
        flag_read(more.get("found"), r)
for rid, region in world.get("regions", {}).items():
    flag_read(region.get("opensWith"), ref("places", f"region-{rid}", f"the road to {region['name']}"))

# Conversations named in the game's code (act cards, the Telling...) aren't unused.
code = "\n".join(p.read_text(encoding="utf-8", errors="ignore")
                 for d in (ROOT / "game" / "scripts", ROOT / "src" / "TallTales.Core") for p in d.rglob("*.cs") if "obj" not in p.parts)
for cid, c in conversations.items():
    if not c["refs"] and f'"{cid}"' in code:
        c["refs"].append(ref("talk", cid, "named in the game's code"))
    if not c["refs"] and cid.startswith("telling_"):
        c["refs"].append(ref("extras", "tellings", "the Telling (by name)"))

for flag, f in flags.items():
    if f["read"] and not f["set"] and f'"{flag}"' not in code and not flag.startswith("told:"):
        problems.append(f"The flag '{flag}' is waited on but nothing in the data sets it.")
unused = sorted(cid for cid, c in conversations.items() if not c["refs"])

# ---- Story order: the act cards among the quests --------------------------------------------------

def maps_of(refs):
    """The maps a list of references are on."""
    out = set()
    for r in refs:
        for prefix in ("map-", "ent-"):
            if r["anchor"].startswith(prefix):
                rest = r["anchor"][len(prefix):]
                out |= {m for m in map_info if rest == m or rest.startswith(m + "-")}
    return out


# Quests in the order they come up: each straight after the quest one of whose stages starts it.
finisher = {st.get("done"): qid for qid, q in quests.items() for st in q["stages"]}
quest_order = []
for qid in quests:
    if qid in quest_order:
        continue
    parent = finisher.get(quests[qid].get("start"))
    if parent and parent != qid and parent in quest_order:
        quest_order.insert(quest_order.index(parent) + 1, qid)
    elif parent and parent != qid:
        quest_order.append(qid)          # its parent comes later in the file: placed when that is
    else:
        quest_order.append(qid)
# A second pass puts any quest listed before its parent right after it.
for qid in list(quest_order):
    parent = finisher.get(quests[qid].get("start"))
    if parent and parent != qid and quest_order.index(parent) > quest_order.index(qid):
        quest_order.remove(qid)
        quest_order.insert(quest_order.index(parent) + 1, qid)

quest_maps = {qid: maps_of([r for st in quests[qid]["stages"] for r in flags.get(st.get("done"), {}).get("set", [])])
              for qid in quests}
order = [{"type": "quest", "id": q} for q in quest_order]
for act in acts:
    start = act.get("start")
    at = None
    if start is None:
        at = 0
    else:
        for i, item in enumerate(order):
            if item["type"] == "quest":
                q = quests[item["id"]]
                if any(st.get("done") == start for st in q["stages"]):
                    at = i + 1
                    break
                if q.get("start") == start:
                    at = i
                    break
    if at is None:
        # Opened by something on a map: after the last quest with a stage done on that map.
        where = maps_of(flags.get(start, {}).get("set", []))
        at = len(order)
        for i, item in enumerate(order):
            if item["type"] == "quest" and quest_maps[item["id"]] & where:
                at = i + 1
    order.insert(at, {"type": "act", "id": act["id"]})

regions = [{"id": rid, "name": r["name"], "text": r.get("text", ""), "maps": [m for m in r.get("maps", []) if m in map_info],
            "opensWith": r.get("opensWith")} for rid, r in world.get("regions", {}).items()]
placed = {m for r in regions for m in r["maps"]}
loose = [m for m in map_info if m not in placed]
if loose:
    regions.append({"id": "elsewhere", "name": "Elsewhere", "text": "Maps no region lists (flashbacks, set-piece places).", "maps": loose})

data = {
    "lead": lead,
    "built": __import__("datetime").datetime.now().strftime("%Y-%m-%d %H:%M"),
    "conversations": conversations,
    "acts": {a["id"]: a for a in acts},
    "quests": quests,
    "order": order,
    "regions": regions,
    "maps": map_info,
    "setpieces": setpieces,
    "tellings": tellings,
    "notebook": notebook,
    "legends": {k: {f: v.get(f) for f in ("name", "feat", "featText", "quest")} for k, v in legends.items()},
    "items": {k: v.get("name", k) for k, v in items.items()} if isinstance(items, dict) else {},
    "flags": flags,
    "problems": problems,
    "unused": unused,
    "portraitOf": portrait_of,
    "portraits": portraits,
}

OUT.parent.mkdir(parents=True, exist_ok=True)
page = PAGE.read_text(encoding="utf-8")
blob = json.dumps(data, ensure_ascii=False, separators=(",", ":")).replace("</", "<\\/")
OUT.write_text(page.replace("/*DATA*/null", blob), encoding="utf-8")
print(f"Storyboard: {OUT} ({len(conversations)} conversations, {len(quests)} quests, {len(map_info)} maps, "
      f"{len(setpieces)} set pieces, {len(flags)} flags; {len(problems)} problems, {len(unused)} unused conversations)")
if "--quiet" not in sys.argv:
    for p in problems:
        print("  !", p)
