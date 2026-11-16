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


# ---- Indoors ------------------------------------------------------------------------------

WOOD = "#9a6a3a"


def _wood():
    return s.material(WOOD, pattern=("stripes", "#7a5028", 20, 0.6))


def bed(seed=20):
    """A bed against the back wall, under a patchwork quilt. 32x64 on (16, 56): it reaches up a cell."""
    s.clear_subject()
    wood = _wood()
    s.box((0, 0.55, 0.16), (0.8, 1.4, 0.18), wood, bevel=0.02)
    s.box((0, 1.22, 0.42), (0.82, 0.08, 0.6), wood, bevel=0.02)  # headboard
    s.box((0, -0.12, 0.28), (0.82, 0.06, 0.3), wood, bevel=0.02)  # footboard
    s.box((0, 0.55, 0.3), (0.74, 1.3, 0.12), s.material("#eee6d4"), bevel=0.03)
    s.box((0, 0.42, 0.37), (0.76, 1.0, 0.06), s.material("#b84a3a", pattern=("plaid", "#3a5a8a")), bevel=0.03)
    s.ball((0, 1.05, 0.4), (0.26, 0.1, 0.07), s.material("#f4f0e6"))
    anchor = (16, 56)
    return _finish(s.render(32, 64, anchor), anchor), anchor


def bookshelf(seed=21):
    """A bookshelf against the wall, stuffed with books. 32x48 on (16, 40)."""
    s.clear_subject()
    wood = _wood()
    s.box((0, 0.1, 0.55), (0.86, 0.3, 1.1), wood, bevel=0.015)
    s.box((0, -0.02, 0.55), (0.76, 0.06, 1.0), s.material("#3a2414"))
    rng = np.random.default_rng(seed)
    colours = ["#8a2a2a", "#2a4a7a", "#3a6a3a", "#c8a040", "#6a3a6a", "#a86a3a"]
    for z in (0.18, 0.5, 0.82):
        s.box((0, -0.05, z - 0.13), (0.78, 0.2, 0.03), wood)
        x = -0.34
        while x < 0.3:
            w = rng.uniform(0.04, 0.09)
            h = rng.uniform(0.16, 0.24)
            s.box((x + w / 2, -0.08, z - 0.11 + h / 2), (w * 0.9, 0.14, h), s.material(colours[int(rng.integers(0, len(colours)))]))
            x += w
    anchor = (16, 40)
    return _finish(s.render(32, 48, anchor), anchor), anchor


def stove(seed=22):
    """A pot-bellied iron stove with its pipe going up. 32x64 on (16, 56)."""
    s.clear_subject()
    iron = s.material("#3a3a42")
    s.cylinder((0, 0, 0.32), 0.26, 0.5, iron, radius_top=0.2, segments=16)
    s.cylinder((0, 0, 0.6), 0.22, 0.08, iron, segments=16)
    s.cylinder((0, 0.05, 1.2), 0.07, 1.2, iron)
    s.box((0, -0.22, 0.28), (0.18, 0.04, 0.12), s.material("#ff8a30", glow=True))
    s.box((0, -0.2, 0.08), (0.5, 0.4, 0.06), s.material("#6a6260"))
    s.ball((0.1, 0.0, 0.7), (0.12, 0.12, 0.08), s.material("#4a3a30"))  # a kettle
    anchor = (16, 56)
    return _finish(s.render(32, 64, anchor), anchor, shadow=(11, 4)), anchor


def chair(seed=23):
    """A ladder-back chair. 32x40 on (16, 34)."""
    s.clear_subject()
    wood = _wood()
    s.box((0, 0, 0.3), (0.4, 0.4, 0.05), wood)
    for x in (-0.17, 0.17):
        for y in (-0.17, 0.17):
            s.box((x, y, 0.15), (0.04, 0.04, 0.3), wood)
        s.box((x, 0.17, 0.55), (0.04, 0.04, 0.5), wood)
    for z in (0.5, 0.65, 0.78):
        s.box((0, 0.17, z), (0.38, 0.03, 0.05), wood)
    anchor = (16, 34)
    return _finish(s.render(32, 40, anchor), anchor, shadow=(10, 3)), anchor


# ---- Things (props the party can look at) -----------------------------------------------------

def notebook_table(seed=30):
    """Gran's table: a cloth, a cup, a candle, and her notebook lying open. 48x40 on (24, 32)."""
    s.clear_subject()
    wood = _wood()
    s.box((0, 0, 0.42), (1.0, 0.6, 0.06), wood, bevel=0.015)
    for x in (-0.44, 0.44):
        for y in (-0.24, 0.24):
            s.box((x, y, 0.2), (0.06, 0.06, 0.4), wood)
    s.box((0, 0, 0.455), (0.7, 0.62, 0.01), s.material("#c8483a", pattern=("plaid", "#eee6d4")))
    s.box((-0.08, -0.02, 0.47), (0.36, 0.26, 0.02), s.material("#6a3a2a"))  # the cover
    s.box((-0.17, -0.02, 0.485), (0.16, 0.24, 0.01), s.material("#f0e8d4"))
    s.box((0.01, -0.02, 0.485), (0.16, 0.24, 0.01), s.material("#f0e8d4"))
    s.cylinder((0.33, 0.1, 0.5), 0.05, 0.08, s.material("#e8e4dc"))  # cup
    s.cylinder((-0.36, 0.12, 0.53), 0.025, 0.14, s.material("#f4efe6"))  # candle
    s.ball((-0.36, 0.12, 0.62), (0.02, 0.02, 0.04), s.material("#ffd060", glow=True))
    anchor = (24, 32)
    return _finish(s.render(48, 40, anchor), anchor, shadow=(18, 4)), anchor


def poster(seed=31):
    """A handbill pasted on a post: QUILL'S AUTHENTIC AMERICANA. 32x48 on (16, 40)."""
    s.clear_subject()
    wood = _wood()
    s.box((0, 0, 0.5), (0.1, 0.1, 1.0), wood)
    s.box((0, -0.07, 0.7), (0.5, 0.02, 0.58), s.material("#ece0c0"))
    s.box((0, -0.085, 0.92), (0.44, 0.01, 0.1), s.material("#a82a2a"))
    for z in (0.78, 0.7, 0.62, 0.52):
        s.box((0, -0.085, z), (0.36 if z != 0.52 else 0.2, 0.01, 0.035), s.material("#2a2018"))
    s.box((0.1, -0.085, 0.45), (0.1, 0.01, 0.06), s.material("#c8a040"))
    anchor = (16, 40)
    return _finish(s.render(32, 48, anchor), anchor, shadow=(7, 3)), anchor


def cage(seed=32):
    """A wrangler's cage with a cross jackalope inside. 32x40 on (16, 32)."""
    s.clear_subject()
    wood = _wood()
    iron = s.material("#4a4a56")
    s.box((0, 0, 0.05), (0.7, 0.55, 0.1), wood)
    s.box((0, 0, 0.62), (0.72, 0.57, 0.06), wood)
    s.ball((0, 0.05, 0.22), (0.12, 0.15, 0.11), s.material("#a07850"))
    s.ball((0, -0.08, 0.3), (0.08, 0.08, 0.07), s.material("#a07850"))
    for x in (-0.05, 0.05):
        s.limb((x, -0.1, 0.36), (x * 3, -0.08, 0.5), 0.015, s.material("#d8c8a0"))
    for x in (-0.32, -0.16, 0.0, 0.16, 0.32):
        s.box((x, -0.26, 0.34), (0.025, 0.025, 0.52), iron)
    for y in (-0.1, 0.1):
        s.box((-0.34, y, 0.34), (0.025, 0.025, 0.52), iron)
        s.box((0.34, y, 0.34), (0.025, 0.025, 0.52), iron)
    s.box((0.12, -0.28, 0.3), (0.06, 0.02, 0.08), s.material("#c8a040"))  # padlock
    anchor = (16, 32)
    return _finish(s.render(32, 40, anchor), anchor, shadow=(13, 4)), anchor


def crate(seed=33):
    """A crate stencilled Q.A.A. 32x32 on (16, 26)."""
    s.clear_subject()
    wood = s.material("#b88a52", pattern=("stripes", "#9a6e3c", 26, 0.6))
    s.box((0, 0, 0.25), (0.6, 0.55, 0.5), wood, bevel=0.015)
    for z in (0.05, 0.45):
        s.box((0, -0.28, z), (0.62, 0.02, 0.06), s.material("#7a5028"))
    for x in (-0.13, 0.0, 0.13):
        s.box((x, -0.285, 0.26), (0.09, 0.01, 0.12), s.material("#2a2018"))
    anchor = (16, 26)
    return _finish(s.render(32, 32, anchor), anchor, shadow=(12, 4)), anchor


def pages_board(seed=34):
    """A plank board on two posts with Gran's notebook pages nailed to it. 48x48 on (24, 40)."""
    s.clear_subject()
    wood = _wood()
    for x in (-0.4, 0.4):
        s.box((x, 0, 0.45), (0.08, 0.08, 0.9), wood)
    s.box((0, -0.03, 0.62), (0.96, 0.04, 0.5), wood)
    rng = np.random.default_rng(seed)
    for i, x in enumerate((-0.3, -0.1, 0.12, 0.32)):
        z = 0.64 + rng.uniform(-0.08, 0.08)
        page = s.box((x, -0.06, z), (0.16, 0.01, 0.22), s.material("#f0e8d4"))
        page.rotation_euler = (0, rng.uniform(-0.2, 0.2), 0)
        s.box((x, -0.07, z + 0.02), (0.1, 0.005, 0.02), s.material("#a82a2a"))  # red ink
    anchor = (24, 40)
    return _finish(s.render(48, 48, anchor), anchor, shadow=(18, 4)), anchor


def blue_hair(seed=35):
    """A tall dead branch with a tuft of coarse blue hair snagged far too high up. 32x64 on (16, 56)."""
    s.clear_subject()
    bark = s.material("#6a5a4a")
    s.limb((0, 0, 0), (0.05, 0.02, 1.4), 0.07, bark, end_radius=0.03)
    s.limb((0.03, 0.01, 1.0), (0.3, 0.0, 1.3), 0.03, bark, end_radius=0.015)
    s.blob((0.24, -0.04, 1.22), 0.12, s.material("#4a78c8"), seed=seed, lumps=0.6, scale=(1.2, 0.6, 0.8))
    anchor = (16, 56)
    return _finish(s.render(32, 64, anchor), anchor, shadow=(7, 3)), anchor


def bent_post(seed=36):
    """A hitching post bent nearly flat, as if something enormous leaned on it. 48x32 on (24, 26)."""
    s.clear_subject()
    wood = _wood()
    s.box((-0.45, 0, 0.12), (0.1, 0.1, 0.24), wood)
    s.box((0.45, 0, 0.12), (0.1, 0.1, 0.24), wood)
    rail = s.box((0, 0, 0.12), (0.9, 0.08, 0.08), wood)
    rail.rotation_euler = (0, 0.12, 0)
    s.box((-0.1, -0.05, 0.05), (0.3, 0.12, 0.03), s.material("#6a5a4a"))  # splinters
    anchor = (24, 26)
    return _finish(s.render(48, 32, anchor), anchor, shadow=(20, 4)), anchor


def giant_stump(seed=37):
    """A stump as wide as a wagon, cut flat in one stroke. 64x48 on (32, 38)."""
    s.clear_subject()
    bark = s.material("#6a4428", pattern=("stripes", "#4e301c", 14, 0.6))
    s.cylinder((0, 0, 0.2), 0.85, 0.4, bark, radius_top=0.8, segments=24)
    s.cylinder((0, 0, 0.405), 0.76, 0.01, s.material("#d0a868", pattern=("stripes", "#a87e48", 16, 0.7)), segments=28)
    for a in np.linspace(0, 6.28, 7)[:-1]:
        s.limb((0.75 * np.cos(a), 0.75 * np.sin(a), 0.12), (1.0 * np.cos(a), 1.0 * np.sin(a), 0.0), 0.1, bark, end_radius=0.04)
    anchor = (32, 38)
    return _finish(s.render(64, 48, anchor), anchor, shadow=(30, 6)), anchor


def _prism(points, depth, y, mat):
    """A solid from a front outline (x, z pairs) pushed back ``depth`` from ``y``."""
    import bmesh
    mesh = s.bpy.data.meshes.new("prism")
    bm = bmesh.new()
    front = [bm.verts.new((x, y, z)) for x, z in points]
    back = [bm.verts.new((x, y + depth, z)) for x, z in points]
    bm.faces.new(front[::-1])
    bm.faces.new(back)
    n = len(points)
    for i in range(n):
        bm.faces.new((front[i], front[(i + 1) % n], back[(i + 1) % n], back[i]))
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    obj = s.bpy.data.objects.new("prism", mesh)
    s.bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def tent(seed=38):
    """A canvas wall tent stencilled Q.A.A., door flap open. 64x64 on (32, 54)."""
    s.clear_subject()
    canvas = s.material("#d8ccb0", pattern=("stripes", "#c0b498", 10, 0.7))
    w, h, wall, d = 1.2, 1.0, 0.35, 1.1
    _prism([(-w / 2, 0), (w / 2, 0), (w / 2, wall), (0, h), (-w / 2, wall)], d, -0.45, canvas)
    _prism([(-0.16, 0), (0.16, 0), (0.16, 0.5), (0, 0.62), (-0.16, 0.5)], 0.02, -0.47, s.material("#2a2018"))
    s.box((0, -0.475, 0.75), (0.3, 0.01, 0.07), s.material("#a82a2a"))
    s.box((0, 0.1, h + 0.04), (0.05, d + 0.1, 0.05), s.material("#7a5028"))
    for x in (-w / 2 - 0.15, w / 2 + 0.15):
        s.box((x, -0.4, 0.06), (0.04, 0.04, 0.14), s.material("#7a5028"))  # pegs
    anchor = (32, 54)
    return _finish(s.render(64, 64, anchor), anchor, shadow=(28, 6)), anchor


def initials_pine(seed=39):
    """A big old pine with a pale blaze cut in its trunk and letters carved in it. 64x112 on (32, 100)."""
    s.clear_subject()
    bark = s.material("#5a3a22", pattern=("stripes", "#4a2e1a", 30, 0.6))
    needles = s.material("#2f6a3e", pattern=("clumps", "#24563a", 5.0, 0.55))
    s.cylinder((0, 0, 0.5), 0.16, 1.0, bark, radius_top=0.12, segments=12)
    tiers = [(0.95, 0.7, 0.7), (1.45, 0.56, 0.62), (1.9, 0.42, 0.56), (2.3, 0.26, 0.5)]
    for i, (z, r, h) in enumerate(tiers):
        cone = s.cylinder((0, 0, z + h / 2), r, h, needles, radius_top=0.02, segments=10)
        cone.rotation_euler = (0, 0, i * 0.4 + seed)
    # The blaze: bark peeled back to pale wood, and the letters cut dark into it.
    s.box((0, -0.14, 0.5), (0.26, 0.06, 0.5), s.material("#f0dcb0"))
    ink = s.material("#2a1a0e")
    # "A" over "M", cut deep.
    for x, z, w, h in ((-0.05, 0.62, 0.04, 0.16), (0.05, 0.62, 0.04, 0.16), (0, 0.7, 0.12, 0.035), (0, 0.63, 0.1, 0.03),
                       (-0.07, 0.38, 0.035, 0.16), (0.07, 0.38, 0.035, 0.16), (-0.025, 0.42, 0.03, 0.09), (0.025, 0.42, 0.03, 0.09)):
        s.box((x, -0.18, z), (w, 0.01, h), ink)
    anchor = (32, 100)
    return _finish(s.render(64, 112, anchor), anchor, shadow=(22, 7)), anchor


def qaa_cage(seed=40):
    """A hodag-sized wranglers' cage, empty, its front bars wrenched apart from inside. 64x64 on (32, 50)."""
    s.clear_subject()
    wood = _wood()
    iron = s.material("#4a4a56")
    s.box((0, 0, 0.05), (1.3, 0.8, 0.1), wood)
    # The lid's gone; only the top rails are left, one knocked loose.
    s.box((0, 0.38, 0.88), (1.3, 0.06, 0.06), wood)
    for x in (-0.63, 0.63):
        s.box((x, 0, 0.88), (0.06, 0.8, 0.06), wood)
    rail = s.box((0.1, -0.5, 0.06), (1.2, 0.06, 0.06), wood)
    rail.rotation_euler = (0, 0, 0.15)
    xs = np.linspace(-0.6, 0.6, 9)
    for x in xs:
        if abs(x) < 0.2:
            continue
        s.box((x, -0.38, 0.48), (0.035, 0.035, 0.78), iron)
    for x in (-0.15, 0.15):
        # The two middle bars, bent out like a pair of parentheses.
        out = 0.24 * np.sign(x)
        s.limb((x, -0.38, 0.1), (x + out, -0.5, 0.48), 0.022, iron)
        s.limb((x + out, -0.5, 0.48), (x, -0.38, 0.86), 0.022, iron)
    for y in (-0.15, 0.15):
        for x in (-0.63, 0.63):
            s.box((x, y, 0.48), (0.035, 0.035, 0.78), iron)
    s.box((0.35, -0.42, 0.2), (0.3, 0.02, 0.1), s.material("#c8a040"))  # Q.A.A. plate
    for x in (0.26, 0.35, 0.44):
        s.box((x, -0.435, 0.2), (0.05, 0.005, 0.06), s.material("#2a2018"))
    for x in (-0.3, -0.25, -0.2):
        s.box((x, 0.0, 0.105), (0.03, 0.4, 0.005), s.material("#2a2018"))  # claw marks in the floor
    for x, y in ((-0.2, 0.2), (0.25, 0.1), (0.0, -0.1)):
        s.ball((x, y, 0.12), 0.04, s.material("#3a3a40"))  # bristles
    anchor = (32, 50)
    return _finish(s.render(64, 64, anchor), anchor, shadow=(28, 6)), anchor


def show_leavings(seed=41):
    """What a medicine show leaves behind: a broken wagon wheel, an empty bottle crate, handbills. 64x40 on (32, 30)."""
    s.clear_subject()
    wood = _wood()
    paint = s.material("#c83a3a")
    gold = s.material("#d8b040")
    # The wheel stands leaning on the crate, three spokes and a piece of rim gone.
    cx, cz, r = -0.3, 0.36, 0.34
    def at(a, rr):
        return (cx + rr * np.cos(a), 0.05 + 0.25 * (rr * np.sin(a) + r) / (2 * r), cz + rr * np.sin(a))
    steps = np.linspace(0, 2 * np.pi, 15)
    for i in range(14):
        if i in (9, 10):
            continue
        s.limb(at(steps[i], r), at(steps[i + 1], r), 0.035, paint)
    for i, a in enumerate(np.linspace(0, 2 * np.pi, 9)[:-1]):
        if i not in (5,):
            s.limb(at(a, 0.05), at(a, r), 0.018, wood)
    s.ball(at(0, 0), 0.06, gold)
    s.box((0.35, 0.05, 0.15), (0.4, 0.3, 0.3), wood, bevel=0.01)
    for x in (0.25, 0.35, 0.45):
        s.cylinder((x, 0.0, 0.34), 0.035, 0.12, s.material("#5a3a1a"), segments=8)
    rng = np.random.default_rng(seed)
    for i in range(6):
        bill = s.box((rng.uniform(-0.8, 0.8), rng.uniform(-0.45, 0.35), 0.012), (0.16, 0.12, 0.01),
                     s.material(["#f0e0b0", "#e8c070", "#f0d0c0"][i % 3]))
        bill.rotation_euler = (0, 0, rng.uniform(-1, 1))
    anchor = (32, 30)
    return _finish(s.render(64, 40, anchor), anchor, shadow=(28, 5)), anchor


PROPS = ["notebook_table", "poster", "cage", "crate", "pages_board", "blue_hair", "bent_post", "giant_stump", "tent",
         "initials_pine", "qaa_cage", "show_leavings"]
PROP_MAKERS = {}  # props drawn by other modules (act3), by name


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
        "Bed": dict(variants=[bed()]),
        "Shelf": dict(variants=[bookshelf()]),
        "Stove": dict(variants=[stove()]),
        "Chair": dict(variants=[chair()]),
    }
    from . import act3, act4, act5, furniture
    kinds.update(act3.objects())
    kinds.update(act4.objects())
    kinds.update(act5.objects())
    kinds.update(furniture.objects())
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
    The entity props. The first row keeps its fixed layout for the scenes that point straight at
    it: sign, chest, open chest, campfire (32x32 each, standing on (16, 26)), then the rockfall
    (64x40, standing on (20, 34)). Every other prop is packed in below; the manifest gives each
    one's rectangle and anchor by name.
    """
    fixed = [("sign", sign()), ("chest", chest(False)), ("chest_open", chest(True)), ("campfire", campfire()),
             ("boulders", boulders())]
    from . import act3, act4, act5
    extra = ([(name, globals()[name]()) for name in PROPS] + [(name, getattr(act3, name)()) for name in act3.PROPS]
             + [(name, getattr(act4, name)()) for name in act4.PROPS] + [(name, getattr(act5, name)()) for name in act5.PROPS])
    width = 256
    placed, manifest = [], {}
    x = 0
    for name, (img, anchor) in fixed:
        placed.append((img, x, 0))
        manifest[name] = dict(rect=[x, 0, img.shape[1], img.shape[0]], anchor=list(anchor))
        x += img.shape[1]
    x, y, shelf_h = 0, 40, 0
    for name, (img, anchor) in extra:
        if x + img.shape[1] > width:
            x, y, shelf_h = 0, y + shelf_h, 0
        placed.append((img, x, y))
        manifest[name] = dict(rect=[x, y, img.shape[1], img.shape[0]], anchor=list(anchor))
        x += img.shape[1]
        shelf_h = max(shelf_h, img.shape[0])
    sheet = np.zeros((y + shelf_h, width, 4), np.uint8)
    for img, px_, py_ in placed:
        sheet[py_:py_ + img.shape[0], px_:px_ + img.shape[1]] = img
    return sheet, manifest
