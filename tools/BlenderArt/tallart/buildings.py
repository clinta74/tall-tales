"""
Buildings. Maps write a building as roof rows over wall rows (``RRRR / WWWW / WDWW``); this finds
every such shape in the maps (the same way ``TallTales.Core.Maps.Buildings`` does) and renders a
log cabin to fill it, named the way the game looks it up.

A picture is the footprint plus a margin: 16 texels either side, 32 above (for the chimney) and 8
below. Its anchor, the middle of the front wall's foot, is recorded in ``buildings.json``.
"""
import json
import math
import os
import re

import numpy as np

from . import stage as s

ROOF_COLOURS = [("#8e3e2e", "#6e2e22"), ("#6a5040", "#4e3a2e"), ("#4e5e58", "#3a4844")]


# ---- Finding them --------------------------------------------------------------------------

def _map(path):
    text = open(path, encoding="utf-8").read()
    text = re.sub(r"^\s*//.*$", "", text, flags=re.M)
    return json.loads(text)


def find(rows):
    """Tidy buildings in a map's rows: (left, top, width, height, roof_rows, doors)."""
    h, w = len(rows), len(rows[0])
    seen = [[False] * w for _ in range(h)]
    found = []
    for y in range(h):
        for x in range(w):
            if seen[y][x] or rows[y][x] not in "RWD":
                continue
            cells, queue = [], [(x, y)]
            seen[y][x] = True
            while queue:
                cx, cy = queue.pop()
                cells.append((cx, cy))
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and rows[ny][nx] in "RWD":
                        seen[ny][nx] = True
                        queue.append((nx, ny))
            left, top = min(c[0] for c in cells), min(c[1] for c in cells)
            bw, bh = max(c[0] for c in cells) - left + 1, max(c[1] for c in cells) - top + 1
            if len(cells) != bw * bh:
                continue
            roof = 0
            while roof < bh and rows[top + roof][left] == "R":
                roof += 1
            if roof in (0, bh):
                continue
            ok, doors = True, []
            for r in range(bh):
                for c in range(bw):
                    k = rows[top + r][left + c]
                    want = "R" if r < roof else ("WD" if r == bh - 1 else "W")
                    ok &= k in want
                    if k == "D":
                        doors.append(c)
            if ok:
                found.append((left, top, bw, bh, roof, doors))
    return found


VARIANTS = 4


def variant_for(map_id, left, top):
    """Which way of building a house to use, from its map and place (as Buildings.VariantFor in the game)."""
    m = 0xFFFFFFFF
    h = (sum(ord(c) for c in map_id) * 2654435761 + left * 40503 + top * 9973) & m
    h ^= h >> 13
    h = (h * 2246822519) & m
    h ^= h >> 16
    return h % VARIANTS


def art_name(width, height, roof, doors, style="cabin", open_doors=(), variant=0, sign=None):
    marks = [f"{d}o" if d in open_doors else str(d) for d in doors]
    name = f"{style}_{width}x{height}_r{roof}_d{'-'.join(marks)}_v{variant}"
    return name + (f"_{sign}" if sign else "")


def _way_in(exits, x, y):
    """The exit a door leads in through (on it, or on the doorstep below), as the game decides; or None."""
    for e in exits:
        ex, ey = e["at"]
        w, h = e.get("size", [1, 1])
        for cy in (y, y + 1):
            if ex <= x < ex + w and ey <= cy < ey + h:
                return e
    return None


def all_shapes(maps_dir):
    """Every building picture the maps need: name -> (width, height, roof rows, doors, style, open doors, variant, sign)."""
    shapes = {}
    for name in sorted(os.listdir(maps_dir)):
        if name.endswith(".json"):
            data = _map(os.path.join(maps_dir, name))
            style = data.get("buildings", "cabin")
            exits = data.get("exits", [])
            for (left, top, w, h, roof, doors) in find(data["rows"]):
                ways = {d: _way_in(exits, left + d, top + h - 1) for d in doors}
                opens = tuple(d for d in doors if ways[d] is not None)
                sign = next((ways[d].get("sign") for d in doors if ways[d] and ways[d].get("sign")), None)
                variant = variant_for(data["id"], left, top)
                shapes[art_name(w, h, roof, doors, style, opens, variant, sign)] = (w, h, roof, doors, style, opens, variant, sign)
    return shapes


# How each style is built: walls, roof, chimney, and what goes round the doors and windows.
# Per variant, a wall colour and grain and a roof colour pair, for each style (cabins' roofs vary on their own).
PAINT = {
    "cabin": [("#8a5a32", "#5e3a1e"), ("#9a6a3c", "#6a4426"), ("#7a6a5a", "#56483c"), ("#7e4e2a", "#54321a")],
    "sod": [("#7a6040", "#5a4428"), ("#6e5a40", "#4e4028"), ("#80684a", "#5e4a30"), ("#74583a", "#523e26")],
    "brick": [("#9a4a34", "#6a3022"), ("#8a5a40", "#5e3c2a"), ("#7a3a2e", "#52241c"), ("#a05a3a", "#6e3a24")],
    "clapboard": [("#d8dce0", "#a8b0b8"), ("#e8d898", "#b8a868"), ("#a8c0d8", "#7890a8"), ("#b84a3a", "#883426")],
}
ROOFS = {
    "sod": [("#6a8a3a", "#4e6a2a"), ("#5e7e34", "#445e24"), ("#788a40", "#5a6a2c"), ("#6a8a3a", "#4e6a2a")],
    "brick": [("#4a4e58", "#363a44"), ("#5a4a44", "#3e322e"), ("#3e4450", "#2c303a"), ("#4a4e58", "#363a44")],
    "clapboard": [("#5a5a62", "#44444c"), ("#4a3a34", "#342824"), ("#3a4a5a", "#2a3644"), ("#5a5a62", "#44444c")],
}
SHUTTERS = ["#2a4a3a", "#5a2a24", "#2a3a5a", "#3a3a3a"]

STYLES = {
    "cabin": dict(),
    # A plains sod house: walls of cut turf stacked like bricks, a roof with grass growing on it, a stovepipe.
    "sod": dict(walls=("#7a6040", "rows", "#5a4428", 3.2), roof=("#6a8a3a", "#4e6a2a"), chimney="pipe",
                footing="#6a5a44", trim="#8a7a5a", shutters="#5a4a34", logs=False),
    # A mill-town row house: red brick, slate roof, a brick stack.
    "brick": dict(walls=("#9a4a34", "rows", "#6a3022", 5.0), roof=("#4a4e58", "#363a44"), chimney="brick",
                  footing="#5a5a5e", trim="#e8e0d0", shutters="#2a3a4a", logs=False),
    # A New England house: painted clapboards, grey shingles, white trim, dark green shutters.
    "clapboard": dict(walls=("#d8dce0", "rows", "#a8b0b8", 3.0), roof=("#5a5a62", "#44444c"), chimney="brick",
                      footing="#7e786c", trim="#f4f4f0", shutters="#2a4a3a", logs=False),
}


# ---- Drawing them --------------------------------------------------------------------------

def cabin(width, height, roof_rows, doors, style="cabin", open_doors=(), variant=0, sign=None):
    """
    A house filling a footprint ``width`` cells across and ``height`` deep on screen, built in
    ``style`` (see STYLES) and assembled from sections by ``variant``: its paint and roofing, a
    front porch (1 and 3), dormers in a deep enough roof (2 and 3), flower boxes under the windows
    (1 and 2), a woodpile or barrels by the wall (0), which end the chimney's at. A shop (``sign``
    "shop") hangs a sign with a money bag on it by its door.
    """
    s.clear_subject()
    look = STYLES[style]
    seed = width * 31 + height * 7 + sum(doors)
    roof_colour, roof_dark = (ROOFS[style][variant] if style in ROOFS
                              else ROOF_COLOURS[(seed + variant) % len(ROOF_COLOURS)])
    elevation = s.ELEVATION
    cos_e, sin_e = math.cos(elevation), math.sin(elevation)

    # Size the house so its front wall and roof fill their rows on screen.
    wall_rows = height - roof_rows
    wall_h = wall_rows / cos_e * 0.86
    pitch = math.radians(38)
    half_depth = (height - wall_h * cos_e) / (sin_e + math.tan(pitch) * cos_e)
    ridge = half_depth * math.tan(pitch)
    depth = half_depth * 2
    w = width - 0.1

    # Blender's wave bands come about 1.6 to the unit per unit of scale.
    paint, grain = PAINT[style][variant]
    if "walls" in look:
        _, kind, _, bands = look["walls"]
        logs = s.material(paint, pattern=(kind, grain, bands, 0.8))
    else:
        logs = s.material(paint, pattern=("rows", grain, 2.4, 0.8))
    log_end = s.material("#c8a068", pattern=("clumps", "#a07e4a", 30.0, 0.6))
    wood = s.material("#6a4428")
    stone = s.material(look.get("footing", "#7e786c"), pattern=("clumps", "#5e5a52", 9.0, 0.55))
    shakes = s.material(roof_colour, pattern=("rows_y", roof_dark, 1.3, 0.7))
    glass = s.material("#2a3a4e")
    trim = s.material(look.get("trim", "#c8a868"))

    # Stone footing, then the log walls.
    s.box((0, depth / 2, 0.08), (w + 0.06, depth + 0.06, 0.16), stone)
    s.box((0, depth / 2, 0.16 + wall_h / 2), (w, depth, wall_h), logs)
    # Log ends sticking out at the front corners.
    log_step = wall_h / (wall_rows * 4)
    for x in ((-w / 2, w / 2) if look.get("logs", True) else ()):
        z = 0.16 + log_step / 2
        while z < 0.16 + wall_h:
            s.cylinder((x, -0.02, z), log_step * 0.48, 0.14, log_end, rotation=(math.pi / 2, 0, 0), segments=10)
            z += log_step

    # The roof: two sloping planes meeting at the ridge, overhanging the walls.
    slope = math.hypot(half_depth + 0.25, ridge + 0.25 * math.tan(pitch))
    eave_z = 0.16 + wall_h
    for side in (-1, 1):
        plane = s.box((0, depth / 2 + side * (half_depth + 0.25) / 2 * 1.0 - side * 0.0,
                       eave_z + ridge / 2 - 0.1), (w + 0.5, slope, 0.09), shakes)
        plane.location = (0, depth / 2 - side * (half_depth - 0.25) / 2 - side * 0.25, eave_z + ridge / 2 - 0.12)
        plane.rotation_euler = (side * pitch, 0, 0)
    s.box((0, depth / 2, eave_z + ridge - 0.02), (w + 0.52, 0.16, 0.1), s.material(roof_dark))  # ridge cap
    # The fascia board along the front eave, showing the roof's thickness.
    s.box((0, -0.27, eave_z - 0.2), (w + 0.52, 0.06, 0.14), s.material("#5a3a22"))

    # A stone chimney through the roof at one end (which end depends on the variant).
    cx = (w / 2 - 0.6) * (1 if (seed + variant) % 2 else -1)
    if look.get("chimney") == "pipe":
        s.cylinder((cx, depth / 2 + 0.3, eave_z + ridge * 0.9), 0.08, ridge * 1.4, s.material("#3a3a40"), segments=10)
        s.cylinder((cx, depth / 2 + 0.3, eave_z + ridge * 1.62), 0.12, 0.06, s.material("#3a3a40"), segments=10)
    else:
        stack = s.material("#8a3a2a", pattern=("rows", "#5a2418", 6.0, 0.8)) if look.get("chimney") == "brick" else stone
        s.box((cx, depth / 2 + 0.3, eave_z + ridge * 0.6), (0.42, 0.42, ridge * 1.6), stack)
        s.box((cx, depth / 2 + 0.3, eave_z + ridge * 1.4 + 0.04), (0.5, 0.5, 0.08), s.material("#5e5a52"))

    # Doors in their columns; windows in the other columns where they fit.
    def column_x(c):
        return -w / 2 + (c + 0.5) * (w / width)

    door_h = min(wall_h * 0.78, 1.25)
    planks = s.material("#8a5a32", pattern=("stripes", "#6a4428", 22, 0.6))
    for c in doors:
        x = column_x(c)
        s.box((x, -0.03, 0.16 + door_h / 2), (0.62, 0.06, door_h), wood)
        if c in open_doors:
            # Standing ajar: dark inside, a little lamplight on the floor, the door swung out on
            # its hinge so you can see it's the way in.
            s.box((x, -0.068, 0.16 + (door_h - 0.1) / 2), (0.5, 0.01, door_h - 0.1), s.material("#120c0a"))
            s.box((x + 0.06, -0.075, 0.21), (0.32, 0.01, 0.07), s.material("#ffb050", glow=True))
            swing = 1.1
            hinge = x - 0.25
            s.box((hinge + 0.25 * math.cos(swing), -0.06 - 0.25 * math.sin(swing), 0.16 + door_h / 2 - 0.05),
                  (0.5, 0.05, door_h - 0.1), planks, rotation=(0, 0, -swing))
        else:
            s.box((x, -0.06, 0.16 + door_h / 2), (0.5, 0.04, door_h - 0.1), planks)
            s.box((x + 0.15, -0.09, 0.16 + door_h * 0.48), (0.06, 0.03, 0.06), s.material("#e0c050"))
        s.box((x, -0.06, 0.16 + door_h + 0.04), (0.74, 0.08, 0.08), trim)  # lintel
        s.box((x, -0.3, 0.06), (0.7, 0.4, 0.12), stone)  # step
    taken = set(doors) | {d + 1 for d in doors} | {d - 1 for d in doors}
    windows = [c for c in range(width) if c not in taken and 0 < c < width - 1]
    windows = windows[::2] if len(windows) > 2 else windows
    for c in windows:
        x = column_x(c)
        z = 0.16 + wall_h * 0.55
        s.box((x, -0.03, z), (0.62, 0.06, 0.52), trim)
        s.box((x, -0.06, z), (0.5, 0.04, 0.4), glass)
        s.box((x, -0.08, z), (0.04, 0.03, 0.4), trim)
        s.box((x, -0.08, z), (0.5, 0.03, 0.04), trim)
        s.box((x, -0.12, z - 0.3), (0.66, 0.12, 0.06), wood)  # sill
        for dx in (-0.42, 0.42):  # shutters
            s.box((x + dx, -0.05, z), (0.2, 0.04, 0.52), s.material(SHUTTERS[variant] if style != "sod" else look.get("shutters", roof_dark)))
        if variant in (1, 2):
            # A flower box under the window.
            s.box((x, -0.13, z - 0.36), (0.56, 0.14, 0.1), s.material("#6a4428"))
            for i, colour in enumerate(("#d84a4a", "#f0d050", "#e870a0", "#d84a4a", "#f0d050")):
                s.ball((x - 0.22 + i * 0.11, -0.16, z - 0.28), 0.045, s.material(colour))

    # Dormers: little gabled windows standing out of a deep enough front roof.
    if variant in (2, 3) and ridge > 0.9:
        y_mid = (-0.25 + depth / 2) / 2
        z_mid = eave_z + ridge / 2
        for x in ([0.0] if width < 7 else [-w / 4, w / 4]):
            s.box((x, y_mid - 0.05, z_mid + 0.05), (0.6, 0.5, 0.5), logs)
            s.box((x, y_mid - 0.31, z_mid + 0.05), (0.36, 0.03, 0.28), glass)
            s.box((x, y_mid - 0.32, z_mid + 0.05), (0.42, 0.02, 0.34), trim)
            s.box((x, y_mid - 0.33, z_mid + 0.05), (0.36, 0.02, 0.28), glass)
            for side in (-1, 1):
                s.box((x + side * 0.17, y_mid - 0.05, z_mid + 0.36), (0.42, 0.62, 0.06), shakes, rotation=(0, side * 0.7, 0))

    # A front porch: boards, posts and a lean roof across the front.
    if variant in (1, 3):
        porch_w = w * 0.94
        s.box((0, -0.42, 0.12), (porch_w, 0.66, 0.06), s.material("#9a6a40", pattern=("stripes", "#7a5030", 24, 0.6)))
        posts = [-porch_w / 2 + 0.06, porch_w / 2 - 0.06] + ([0.0] if width >= 8 else [])
        for x in posts:
            s.limb((x, -0.72, 0.12), (x, -0.72, eave_z - 0.28), 0.035, wood)
        lean = s.box((0, -0.45, eave_z - 0.22), (porch_w + 0.1, 0.8, 0.06), shakes)
        lean.rotation_euler = (0.32, 0, 0)

    # By the wall: a woodpile at one end, a couple of barrels at the other.
    if variant == 0:
        end = w / 2 - 0.35
        for i in range(3):
            s.cylinder((-end, -0.2, 0.1 + i * 0.12), 0.06, 0.5, s.material("#8a6240"), rotation=(0, math.pi / 2, 0.4 * i), segments=8)
        for dx in (0, 0.22):
            s.cylinder((end - dx, -0.22, 0.18), 0.1, 0.32, s.material("#7a5232", pattern=("stripes", "#5a3a22", 14, 0.6)), segments=12)

    # A shop's sign: a board hung off an iron bracket by the door, with a money bag painted on it.
    if sign == "shop" and doors:
        x = column_x(doors[0]) + 0.75
        z = 0.16 + door_h + 0.1
        iron = s.material("#2a2a30")
        s.limb((x - 0.38, -0.05, z + 0.12), (x + 0.12, -0.05, z + 0.12), 0.022, iron)
        for dx in (-0.2, 0.06):
            s.limb((x + dx, -0.06, z + 0.12), (x + dx, -0.06, z + 0.04), 0.01, iron)
        s.box((x - 0.07, -0.08, z - 0.2), (0.56, 0.05, 0.48), s.material("#4a2e1a"))
        s.box((x - 0.07, -0.11, z - 0.2), (0.48, 0.01, 0.4), s.material("#efe0b8"))
        # The bag: a fat sack with its neck tied, a coin beside it.
        s.ball((x - 0.1, -0.13, z - 0.26), (0.15, 0.02, 0.13), s.material("#9a6a2e"))
        s.ball((x - 0.1, -0.13, z - 0.1), (0.07, 0.02, 0.04), s.material("#6a4420"))
        s.ball((x - 0.1, -0.135, z - 0.06), (0.09, 0.015, 0.025), s.material("#9a6a2e"))
        s.ball((x + 0.1, -0.135, z - 0.3), (0.06, 0.012, 0.06), s.material("#f0c840"))

    image_w, image_h = width * 32 + 32, height * 32 + 56
    anchor = (image_w // 2, height * 32 + 32)
    img = s.render(image_w, image_h, anchor)
    img = s.outline(img)
    img = s.ground_shadow(img, (anchor[0] + 6, anchor[1] - 2), (width * 16 + 6, 7), alpha=0.28)
    return img, anchor
