"""
Things that stand on the map: trees, bushes, stumps, rocks and fences for the tile layer, and the
props (signs, chests, the campfire, the rockfall) the entity scenes use. Each comes back as an
RGBA image with its ground point (the middle of the tile it stands on) at a known texel.
"""
import numpy as np

from . import stage as s

T = s.TEXELS_PER_TILE


def _finish(img, anchor, shadow=None):
    img = s.outline(img)
    if shadow:
        (rx, ry), (dx, dy) = shadow, (2, 1)
        img = s.ground_shadow(img, (anchor[0] + dx, anchor[1] + dy), (rx, ry))
    return img


def oak(seed=1):
    """A broad leafy tree: a trunk and a heap of rounded clumps. 64x96, standing on (32, 84)."""
    s.clear_subject()
    rng = np.random.default_rng(seed)
    bark = s.material("#6a4428", pattern=("stripes", "#4e301c", 18, 0.6))
    leaf = s.material("#4f8a34", pattern=("clumps", "#3c7028", 4.0, 0.55))
    leaf_lit = s.material("#5f9c3a", pattern=("clumps", "#4a8030", 4.0, 0.6))
    s.cylinder((0, 0, 0.45), 0.13, 0.9, bark, radius_top=0.1)
    for a in (0.3, 2.4, 4.4):
        s.limb((0, 0, 0.12), (0.22 * np.cos(a), 0.22 * np.sin(a), 0.0), 0.05, bark, end_radius=0.03)  # roots
    clumps = [((0, 0, 1.45), 0.62), ((-0.42, 0.05, 1.18), 0.42), ((0.44, 0.0, 1.2), 0.44),
              ((0.0, -0.32, 1.08), 0.38), ((-0.18, 0.1, 1.85), 0.42), ((0.25, 0.12, 1.8), 0.4)]
    for i, (loc, r) in enumerate(clumps):
        jitter = rng.normal(scale=0.04, size=3)
        s.blob(tuple(np.array(loc) + jitter), r, leaf if i % 2 else leaf_lit, seed=seed * 10 + i, lumps=0.35)
    anchor = (32, 84)
    return _finish(s.render(64, 96, anchor), anchor, shadow=(22, 7)), anchor


def pine(seed=2):
    """A tall pine: stacked, ragged cones. 64x96, standing on (32, 84)."""
    s.clear_subject()
    bark = s.material("#5a3a22")
    needles = s.material("#2f6a3e", pattern=("clumps", "#24563a", 5.0, 0.55))
    s.cylinder((0, 0, 0.3), 0.1, 0.6, bark)
    tiers = [(0.45, 0.62, 0.7), (0.95, 0.5, 0.62), (1.4, 0.38, 0.56), (1.8, 0.24, 0.5)]
    for i, (z, r, h) in enumerate(tiers):
        cone = s.cylinder((0, 0, z + h / 2), r, h, needles, radius_top=0.02, segments=10)
        cone.rotation_euler = (0, 0, i * 0.4)
    anchor = (32, 84)
    return _finish(s.render(64, 96, anchor), anchor, shadow=(18, 6)), anchor


def bush(seed=3):
    """A round shrub with a few berries. 32x32, standing on (16, 26)."""
    s.clear_subject()
    leaf = s.material("#4c8a36", pattern=("clumps", "#3a7028", 8.0, 0.55))
    s.blob((0, 0, 0.26), 0.36, leaf, seed=seed, lumps=0.4, scale=(1.1, 0.9, 0.8))
    s.blob((-0.2, -0.1, 0.18), 0.22, leaf, seed=seed + 1, lumps=0.3)
    for (x, z) in ((0.12, 0.34), (-0.16, 0.24), (0.22, 0.18)):
        s.ball((x, -0.3, z), 0.045, s.material("#c83a3a"))
    anchor = (16, 26)
    return _finish(s.render(32, 32, anchor), anchor, shadow=(13, 4)), anchor


def stump(seed=4):
    """A sawn-off stump showing its rings. 32x32, standing on (16, 26)."""
    s.clear_subject()
    bark = s.material("#6a4428", pattern=("stripes", "#4e301c", 22, 0.6))
    s.cylinder((0, 0, 0.16), 0.26, 0.32, bark, radius_top=0.23, segments=14)
    s.cylinder((0, 0, 0.325), 0.21, 0.01, s.material("#d0a868", pattern=("stripes", "#a87e48", 40, 0.7)), segments=18)
    for a in (0.6, 2.2, 3.9, 5.2):
        s.limb((0.18 * np.cos(a), 0.18 * np.sin(a), 0.08), (0.34 * np.cos(a), 0.34 * np.sin(a), 0.0), 0.06, bark, end_radius=0.03)
    anchor = (16, 26)
    return _finish(s.render(32, 32, anchor), anchor, shadow=(13, 4)), anchor


def rock(seed=5):
    """A mossy grey boulder. 32x32, standing on (16, 26)."""
    s.clear_subject()
    stone = s.material("#8a8478", pattern=("clumps", "#6e6a62", 6.0, 0.6))
    s.blob((0, 0, 0.18), 0.33, stone, seed=seed, lumps=0.3, scale=(1.1, 0.95, 0.75), smooth=False, subdivisions=2)
    s.blob((0.05, -0.02, 0.35), 0.18, s.material("#5f8a3a"), seed=seed + 2, lumps=0.2, scale=(1.2, 1.0, 0.4))
    anchor = (16, 26)
    return _finish(s.render(32, 32, anchor), anchor, shadow=(14, 4)), anchor


def fence(mask, seed=6):
    """
    A split-rail fence post with rails running to each neighbouring fence (``mask``: 1 north,
    2 east, 4 south, 8 west), so runs join up in any direction. 32x48 on (16, 38).
    """
    s.clear_subject()
    wood = s.material("#9a6a3a", pattern=("stripes", "#7a5028", 20, 0.6))
    s.box((0, 0, 0.3), (0.1, 0.1, 0.6), wood, bevel=0.015)
    s.box((0, 0, 0.61), (0.12, 0.12, 0.03), s.material("#7a5028"))
    for bit, (dx, dy) in ((1, (0, 1)), (2, (1, 0)), (4, (0, -1)), (8, (-1, 0))):
        if mask & bit:
            for z in (0.24, 0.48):
                size = (0.52, 0.06, 0.07) if dx else (0.06, 0.52, 0.07)
                s.box((dx * 0.25, dy * 0.25, z), size, wood, bevel=0.012)
    anchor = (16, 38)
    return _finish(s.render(32, 48, anchor), anchor), anchor


def boulders(seed=7):
    """The rockfall blocking a road: a pile of boulders two tiles wide. 64x40 standing on (24, 34)."""
    s.clear_subject()
    stone = s.material("#8a8478", pattern=("clumps", "#6e6a62", 6.0, 0.6))
    dark = s.material("#6e6860", pattern=("clumps", "#5a564e", 6.0, 0.6))
    for i, (x, y, z, r) in enumerate([(0.0, 0.05, 0.3, 0.42), (0.85, 0.0, 0.3, 0.45), (0.45, -0.15, 0.55, 0.35),
                                      (-0.25, -0.25, 0.15, 0.22), (1.2, -0.25, 0.14, 0.2), (0.45, -0.35, 0.12, 0.2)]):
        s.blob((x, y, z), r, stone if i % 2 == 0 else dark, seed=seed + i, lumps=0.3, smooth=False, subdivisions=2)
    anchor = (20, 34)
    return _finish(s.render(64, 40, anchor), anchor, shadow=(30, 5)), anchor


def sign(seed=8):
    """A wooden signpost. 32x32 on (16, 26)."""
    s.clear_subject()
    wood = s.material("#9a6a3a", pattern=("stripes", "#7a5028", 20, 0.6))
    s.box((0, 0, 0.25), (0.08, 0.08, 0.5), wood)
    s.box((0, -0.05, 0.52), (0.62, 0.06, 0.32), s.material("#b88a52", pattern=("stripes", "#9a6e3c", 26, 0.6)), bevel=0.02)
    for z in (0.58, 0.5, 0.44):
        s.box((0, -0.085, z), (0.38 if z != 0.44 else 0.24, 0.01, 0.025), s.material("#4a3020"))
    anchor = (16, 26)
    return _finish(s.render(32, 32, anchor), anchor, shadow=(9, 3)), anchor


def chest(opened, seed=9):
    """A banded wooden chest, shut or open. 32x32 on (16, 26)."""
    s.clear_subject()
    wood = s.material("#a06a34", pattern=("stripes", "#7e4e24", 24, 0.6))
    iron = s.material("#5a5660")
    gold = s.material("#e8c050")
    s.box((0, 0, 0.17), (0.6, 0.4, 0.34), wood, bevel=0.02)
    for x in (-0.22, 0.22):
        s.box((x, 0, 0.17), (0.06, 0.42, 0.36), iron)
    if opened:
        lid = s.box((0, 0.2, 0.52), (0.6, 0.08, 0.38), wood, bevel=0.02)
        lid.rotation_euler = (0.25, 0, 0)
        s.box((0, 0, 0.34), (0.54, 0.34, 0.01), s.material("#2a1a10"))
    else:
        s.cylinder((0, 0, 0.34), 0.2, 0.6, wood, rotation=(0, 1.5708, 0), segments=12)
        s.box((0, -0.205, 0.3), (0.08, 0.02, 0.1), gold)
    anchor = (16, 26)
    return _finish(s.render(32, 32, anchor), anchor, shadow=(12, 4)), anchor


def campfire(seed=10):
    """Logs in a ring of stones, burning. 32x32 on (16, 26)."""
    s.clear_subject()
    bark = s.material("#6a4428")
    stone = s.material("#8a8478")
    for i in range(8):
        a = i / 8 * 6.283
        s.blob((0.3 * np.cos(a), 0.3 * np.sin(a), 0.05), 0.08, stone, seed=i, lumps=0.2, smooth=False, subdivisions=1)
    for a in (0.3, 1.9, 3.5):
        s.limb((0.24 * np.cos(a), 0.24 * np.sin(a), 0.04), (-0.05 * np.cos(a), -0.05 * np.sin(a), 0.22), 0.05, bark)
    s.ball((0, 0, 0.2), (0.17, 0.17, 0.26), s.material("#e8701e", glow=True))
    s.ball((0, -0.03, 0.22), (0.11, 0.11, 0.2), s.material("#f8c040", glow=True))
    s.ball((0, -0.05, 0.2), (0.05, 0.05, 0.1), s.material("#fff0b0", glow=True))
    anchor = (16, 26)
    return _finish(s.render(32, 32, anchor), anchor, shadow=(12, 4)), anchor


# ---- Atlases -------------------------------------------------------------------------------

CELL = 32


def objects_atlas():
    """
    Every object tile, packed into a grid of 32-texel cells. The manifest gives, per kind, its
    variants' cell rectangles and the texel (within the rectangle) that sits on the middle of the
    map cell; a masked kind has one variant per neighbour mask.
    """
    kinds = {
        "Tree": dict(variants=[oak(1), oak(2), pine(3), oak(4), pine(5)]),
        "Bush": dict(variants=[bush(3), bush(13)]),
        "Stump": dict(variants=[stump(4)]),
        "Rock": dict(variants=[rock(5), rock(15)]),
        "Fence": dict(variants=[fence(m) for m in range(16)], masked=True, connectsTo=["Fence"]),
    }
    columns = 16
    placed, manifest = [], {}
    x = y = shelf = 0
    for name, spec in kinds.items():
        entries = []
        for img, (ax, ay) in spec["variants"]:
            w, h = -(-img.shape[1] // CELL), -(-img.shape[0] // CELL)
            if x + w > columns:
                x, y, shelf = 0, y + shelf, 0
            placed.append((img, x, y))
            # Anchor relative to the cell the tile is drawn on: tiles are drawn from the cell's middle.
            entries.append(dict(x=x, y=y, w=w, h=h, anchor=[ax, ay]))
            x += w
            shelf = max(shelf, h)
        manifest[name] = dict(variants=entries, masked=spec.get("masked", False))
        if "connectsTo" in spec:
            manifest[name]["connectsTo"] = spec["connectsTo"]
    rows = y + shelf
    atlas = np.zeros((rows * CELL, columns * CELL, 4), np.uint8)
    for img, cx, cy in placed:
        atlas[cy * CELL:cy * CELL + img.shape[0], cx * CELL:cx * CELL + img.shape[1]] = img
    return atlas, manifest


def props_sheet():
    """
    The entity props, side by side: sign, chest, open chest, campfire (32x32 each, standing on
    (16, 26)), then the rockfall (64x40, standing on (20, 34)).
    """
    parts = [sign()[0], chest(False)[0], chest(True)[0], campfire()[0], boulders()[0]]
    sheet = np.zeros((40, 4 * 32 + 64, 4), np.uint8)
    x = 0
    for img in parts:
        sheet[:img.shape[0], x:x + img.shape[1]] = img
        x += img.shape[1]
    return sheet
