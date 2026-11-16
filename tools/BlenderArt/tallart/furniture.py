"""
Furniture for interiors, as object tiles: a table, a shop counter (it fills its tile edge to edge,
so a row of them makes one long counter), barrels, and a stone fireplace. With the bed, shelves,
stove and chairs in things.py, rooms are put together from these pieces.
"""
import math

from . import stage as s


def _finish(img, anchor, shadow=None):
    img = s.outline(img)
    if shadow:
        img = s.ground_shadow(img, (anchor[0] + 2, anchor[1] + 1), shadow)
    return img


def _wood(colour="#8a6440", grain="#6a4a2c"):
    return s.material(colour, pattern=("stripes", grain, 22, 0.6))


def table(seed=400, jug=True):
    """A plank table with a jug or a candle on it. 32x48 on (16, 40)."""
    s.clear_subject()
    wood = _wood()
    s.box((0, 0, 0.42), (0.86, 0.6, 0.06), wood)
    for x in (-0.36, 0.36):
        for y in (-0.24, 0.24):
            s.box((x, y, 0.2), (0.06, 0.06, 0.4), _wood("#6a4a2c", "#4a3420"))
    if jug:
        s.cylinder((0.15, 0.05, 0.53), 0.07, 0.16, s.material("#c8b8a0"), radius_top=0.05, segments=12)
        s.box((0.24, 0.05, 0.55), (0.03, 0.02, 0.07), s.material("#c8b8a0"))
    else:
        s.cylinder((-0.1, 0.0, 0.5), 0.04, 0.1, s.material("#f0ead8"), segments=10)
        s.ball((-0.1, 0.0, 0.58), 0.025, s.material("#ffd060", glow=True))
    s.box((-0.2, -0.05, 0.46), (0.22, 0.16, 0.02), s.material("#e8e0cc"))  # a cloth or a paper
    anchor = (16, 40)
    return _finish(s.render(32, 48, anchor), anchor, shadow=(13, 4)), anchor


def counter(seed=401):
    """A length of shop counter, edge to edge so a row of them joins up. 32x48 on (16, 40)."""
    s.clear_subject()
    s.box((0, 0, 0.27), (1.0, 0.5, 0.54), _wood("#7a5232", "#5a3a22"))
    s.box((0, -0.255, 0.27), (1.0, 0.01, 0.4), _wood("#6a4428", "#4a2e1a"))  # front panelling
    s.box((0, 0, 0.56), (1.0, 0.58, 0.05), _wood("#9a6a40", "#7a5030"))       # the top
    anchor = (16, 40)
    return _finish(s.render(32, 48, anchor), anchor), anchor


def counter_goods(seed=402):
    """Counter with a set of scales and a jar of candy on it. 32x48 on (16, 40)."""
    img_anchor = None
    s.clear_subject()
    s.box((0, 0, 0.27), (1.0, 0.5, 0.54), _wood("#7a5232", "#5a3a22"))
    s.box((0, -0.255, 0.27), (1.0, 0.01, 0.4), _wood("#6a4428", "#4a2e1a"))
    s.box((0, 0, 0.56), (1.0, 0.58, 0.05), _wood("#9a6a40", "#7a5030"))
    brass = s.material("#c8a040")
    s.cylinder((-0.2, 0.05, 0.62), 0.03, 0.12, brass)
    s.box((-0.2, 0.05, 0.69), (0.36, 0.03, 0.02), brass)
    for x in (-0.36, -0.04):
        s.cylinder((x, 0.05, 0.64), 0.07, 0.02, brass, segments=12)
    s.cylinder((0.24, 0.05, 0.66), 0.08, 0.16, s.material("#c8e0f0"), segments=12)
    for i, colour in enumerate(("#e04a4a", "#f0d050", "#60b060")):
        s.ball((0.22 + 0.03 * i, 0.05, 0.63 + 0.03 * (i % 2)), 0.03, s.material(colour))
    anchor = (16, 40)
    return _finish(s.render(32, 48, anchor), anchor), anchor


def barrel(seed=403, apples=False):
    """A stave barrel, lid on or full of apples. 32x40 on (16, 34)."""
    s.clear_subject()
    s.cylinder((0, 0, 0.28), 0.27, 0.56, _wood("#8a5a32", "#5e3a1e"), radius_top=0.25, segments=16)
    for z in (0.1, 0.46):
        s.cylinder((0, 0, z), 0.285, 0.04, s.material("#3a3a42"), segments=16)
    if apples:
        for i in range(7):
            a = i / 7 * math.tau
            s.ball((0.13 * math.cos(a), 0.13 * math.sin(a), 0.58), 0.07, s.material("#d83a2a" if i % 3 else "#e0c040"))
    else:
        s.cylinder((0, 0, 0.565), 0.24, 0.02, _wood("#9a6a40", "#7a5030"), segments=16)
    anchor = (16, 34)
    return _finish(s.render(32, 40, anchor), anchor, shadow=(9, 3)), anchor


def fireplace(seed=404):
    """A stone fireplace against the back wall, a fire going, a mantel with a clock. 32x64 on (16, 56)."""
    s.clear_subject()
    stone = s.material("#8a8478", pattern=("clumps", "#6a665c", 9.0, 0.55))
    s.box((0, 0.1, 0.7), (1.0, 0.4, 1.4), stone)
    s.box((0, -0.11, 0.32), (0.56, 0.02, 0.48), s.material("#1a1210"))
    s.ball((0, -0.12, 0.2), (0.16, 0.04, 0.12), s.material("#ff8a30", glow=True))
    s.ball((0, -0.13, 0.16), (0.1, 0.03, 0.06), s.material("#ffe070", glow=True))
    s.box((0, -0.12, 0.66), (1.08, 0.2, 0.06), _wood("#6a4428", "#4a2e1a"))  # mantel
    s.box((0.25, -0.1, 0.78), (0.14, 0.08, 0.18), _wood("#5a3a22", "#3a2414"))
    s.ball((0.25, -0.15, 0.8), (0.04, 0.01, 0.04), s.material("#f0ead8"))
    anchor = (16, 56)
    return _finish(s.render(32, 64, anchor), anchor), anchor


def store_shelf(seed=407):
    """Store shelving against the back wall: jars, tins, sacks and a bolt of cloth. 32x64 on (16, 56)."""
    import numpy as np
    s.clear_subject()
    wood = _wood("#7a5232", "#5a3a22")
    s.box((0, 0.1, 0.75), (1.0, 0.36, 1.5), wood)
    rng = np.random.default_rng(seed)
    for z in (0.35, 0.75, 1.15):
        s.box((0, -0.07, z - 0.05), (0.96, 0.04, 0.03), _wood("#9a6a40", "#7a5030"))
        x = -0.38
        while x < 0.4:
            kind = rng.integers(0, 4)
            if kind == 0:  # a jar
                s.cylinder((x, -0.02, z + 0.07), 0.07, 0.16, s.material("#c8e0f0"), segments=10)
                s.cylinder((x, -0.02, z + 0.06), 0.055, 0.1, s.material(["#d84a3a", "#e0b040", "#6aa04a"][rng.integers(0, 3)]), segments=10)
            elif kind == 1:  # tins
                s.cylinder((x, -0.02, z + 0.06), 0.06, 0.12, s.material(["#c84a3a", "#4a6aa8", "#d8c040"][rng.integers(0, 3)]), segments=10)
            elif kind == 2:  # a sack
                s.ball((x, -0.02, z + 0.08), (0.09, 0.08, 0.1), s.material("#c8b088"))
            else:  # a bolt of cloth
                s.cylinder((x, -0.02, z + 0.07), 0.07, 0.18, s.material(["#a83a5a", "#3a6a8a", "#e8e0c8"][rng.integers(0, 3)]), rotation=(0, math.pi / 2, 0), segments=10)
            x += 0.2
    anchor = (16, 56)
    return _finish(s.render(32, 64, anchor), anchor), anchor


def objects():
    """Object tiles for the objects atlas."""
    return {
        "Table": dict(variants=[table(400, jug=True), table(405, jug=False)]),
        "Counter": dict(variants=[counter(), counter_goods()]),
        "Barrel": dict(variants=[barrel(403), barrel(406, apples=True)]),
        "Fireplace": dict(variants=[fireplace()]),
        "StoreShelf": dict(variants=[store_shelf(407), store_shelf(408)]),
    }
