"""
Decorations: small pictures laid over a map anywhere, not on the tile grid, and never in anyone's
way. Painted with numpy like the ground tiles. A "flat" one lies on the ground under everyone (a
tuft, a puddle, wagon ruts); a standing one is sorted with the characters by its foot (a fern,
reeds, a fallen log), so you can walk behind it. Each comes with its anchor: the texel that sits on
the spot it's placed at (its middle for a flat one, its foot for a standing one).
"""
import numpy as np

from .ground import hexes, GRASS, DIRT, STONE, WOOD, WATER

OUTLINE = hexes("#20160e")[0]


class Sprite:
    def __init__(self, w, h, seed):
        self.px = np.zeros((h, w, 4), np.float32)
        self.w, self.h = w, h
        self.rng = np.random.default_rng(seed)

    def put(self, x, y, colour, alpha=255):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y, x, :3] = colour
            self.px[y, x, 3] = alpha

    def blob(self, cx, cy, rx, ry, colour, alpha=255, rough=0.15):
        for y in range(self.h):
            for x in range(self.w):
                d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
                if d < 1 - rough * self.rng.random():
                    self.put(x, y, colour, alpha)

    def line(self, x0, y0, x1, y1, colour, alpha=255):
        n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
        for i in range(n):
            t = i / max(1, n - 1)
            self.put(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, colour, alpha)

    def image(self):
        return np.clip(self.px + 0.5, 0, 255).astype(np.uint8)


def _blades(s, x, base, colours, n=5, height=(5, 9), spread=3):
    for _ in range(n):
        h = int(s.rng.integers(*height))
        lean = s.rng.uniform(-0.4, 0.4)
        bx = x + s.rng.uniform(-spread, spread)
        c = colours[int(s.rng.integers(len(colours)))]
        for k in range(h):
            s.put(bx + lean * k, base - k, c)


# ---- Flat ----------------------------------------------------------------------------------------

def tuft(seed):
    s = Sprite(16, 12, seed)
    _blades(s, 8, 10, [GRASS[0], GRASS[2], GRASS[3]], n=7, height=(3, 7))
    return s, (8, 9)


def dry_tuft(seed):
    s = Sprite(16, 12, seed)
    _blades(s, 8, 10, hexes("#9a8048", "#c4a45a", "#e0c478"), n=7, height=(3, 7))
    return s, (8, 9)


def flowers(colour):
    def make(seed):
        s = Sprite(20, 14, seed)
        _blades(s, 10, 12, [GRASS[0], GRASS[1]], n=5, height=(2, 5), spread=6)
        c = hexes(colour)[0]
        for _ in range(5):
            x, y = s.rng.uniform(3, 17), s.rng.uniform(3, 9)
            s.put(x, y, c)
            s.put(x + 1, y, c * 0.85)
            s.put(x, y - 1, np.minimum(c * 1.15, 255))
            s.put(x, y + 1, hexes("#d8b030")[0] if colour != "#f0d050" else hexes("#a07020")[0])
        return s, (10, 9)
    return make


def pebbles(seed):
    s = Sprite(18, 12, seed)
    for _ in range(5):
        x, y = s.rng.uniform(3, 15), s.rng.uniform(3, 9)
        s.blob(x, y, 1.6, 1.1, STONE[2], rough=0)
        s.put(x - 0.5, y - 0.6, STONE[3])
        s.put(x + 0.6, y + 0.8, STONE[0])
    return s, (9, 6)


def leaves(seed):
    s = Sprite(20, 14, seed)
    for _ in range(9):
        x, y = s.rng.uniform(2, 18), s.rng.uniform(2, 12)
        c = hexes("#b85a28", "#d48a30", "#9a3a1e", "#c8a040")[int(s.rng.integers(4))]
        s.put(x, y, c)
        s.put(x + 1, y, c * 0.8)
    return s, (10, 7)


def puddle(seed):
    s = Sprite(24, 12, seed)
    s.blob(12, 6, 10, 4.5, WATER[1], 220, rough=0.1)
    s.blob(10, 5, 5, 2, WATER[3], 160, rough=0.3)
    return s, (12, 6)


def mud(seed):
    s = Sprite(24, 14, seed)
    s.blob(12, 7, 10, 5, hexes("#5a4028")[0], 230, rough=0.2)
    s.blob(13, 7, 6, 3, hexes("#6e5034")[0], 230, rough=0.3)
    return s, (12, 7)


def ruts(seed):
    s = Sprite(32, 16, seed)
    for row in (4, 11):
        for x in range(32):
            if s.rng.random() < 0.9:
                s.put(x, row + (1 if (x // 7) % 2 else 0), DIRT[0] * 0.8, 200)
    return s, (16, 8)


def crack(seed):
    s = Sprite(24, 16, seed)
    x, y = 3.0, 8.0
    dark = hexes("#7a6448")[0]
    while x < 21:
        nx, ny = x + s.rng.uniform(1.5, 3), y + s.rng.uniform(-2, 2)
        s.line(x, y, nx, np.clip(ny, 2, 13), dark, 220)
        if s.rng.random() < 0.3:
            s.line(nx, ny, nx + s.rng.uniform(-2, 2), ny + s.rng.uniform(-4, 4), dark, 180)
        x, y = nx, np.clip(ny, 2, 13)
    return s, (12, 8)


def ripples(seed):
    s = Sprite(24, 14, seed)
    light, dark = hexes("#ecd8a8", "#c8a870")
    for row in (3, 7, 11):
        off = s.rng.uniform(0, 3)
        for x in range(2, 22):
            y = row + 1.2 * np.sin((x + off) * 0.6)
            s.put(x, y, light, 200)
            s.put(x, y + 1, dark, 160)
    return s, (12, 7)


def bones(seed):
    s = Sprite(20, 12, seed)
    bone = hexes("#e8e0cc")[0]
    s.line(4, 7, 15, 5, bone)
    s.blob(4, 7, 1.6, 1.6, bone, rough=0)
    s.blob(15, 5, 1.6, 1.6, bone, rough=0)
    s.line(8, 9, 12, 10, bone)
    return s, (10, 7)


def drift(seed):
    s = Sprite(28, 14, seed)
    s.blob(14, 9, 12, 4.5, hexes("#c8d8f4")[0], rough=0.1)
    s.blob(12, 8, 8, 2.5, hexes("#eef4fe")[0], rough=0.2)
    return s, (14, 9)


def popcorn(seed):
    s = Sprite(22, 14, seed)
    for _ in range(14):
        x, y = s.rng.uniform(2, 20), s.rng.uniform(3, 12)
        s.blob(x, y, 1.4, 1.2, hexes("#fff8e4")[0], rough=0)
        s.put(x + 0.6, y + 0.6, hexes("#e8c880")[0])
    return s, (11, 8)


def shells(seed):
    s = Sprite(20, 12, seed)
    for _ in range(4):
        x, y = s.rng.uniform(3, 17), s.rng.uniform(3, 9)
        c = hexes("#f4e8dc", "#e8c8b8", "#f8f4ec")[int(s.rng.integers(3))]
        s.blob(x, y, 1.8, 1.3, c, rough=0)
        s.put(x, y + 1, c * 0.75)
    return s, (10, 6)


def ash(seed):
    s = Sprite(22, 14, seed)
    s.blob(11, 7, 9, 4.5, hexes("#3a3634")[0], 170, rough=0.3)
    for _ in range(5):
        s.put(s.rng.uniform(4, 18), s.rng.uniform(3, 11), hexes("#1e1c1a")[0])
    return s, (11, 7)


def sawdust(seed):
    s = Sprite(22, 14, seed)
    for _ in range(26):
        s.put(s.rng.uniform(2, 20), s.rng.uniform(3, 12), hexes("#d8b878", "#c09858", "#e8cc90")[int(s.rng.integers(3))])
    return s, (11, 8)


def moss(seed):
    s = Sprite(22, 14, seed)
    s.blob(11, 7, 9, 4.5, hexes("#4a6a2e")[0], 200, rough=0.35)
    s.blob(10, 6, 5, 2.5, hexes("#6a8a3a")[0], 200, rough=0.35)
    return s, (11, 7)


# ---- Standing ------------------------------------------------------------------------------------

def fern(seed):
    s = Sprite(24, 20, seed)
    dark, mid, light = hexes("#2e5a22", "#3e7a2c", "#5e9a3e")
    for angle in np.linspace(-2.6, -0.5, 6):
        for k in range(10):
            x = 12 + np.cos(angle) * k
            y = 18 + np.sin(angle) * k * 1.1 + (k * k) * 0.06
            s.put(x, y, mid if k < 7 else light)
            if k % 2 == 0:
                s.put(x + np.sin(angle), y - np.cos(angle), dark)
    return s, (12, 18)


def reeds(seed):
    s = Sprite(16, 24, seed)
    _blades(s, 8, 22, hexes("#5a7a34", "#7a9a44", "#a0b058"), n=9, height=(10, 20), spread=4)
    return s, (8, 22)


def cattails(seed):
    s = Sprite(16, 26, seed)
    _blades(s, 8, 24, hexes("#5a7a34", "#7a9a44"), n=6, height=(9, 15), spread=4)
    for x in (5, 9, 12):
        top = 24 - int(s.rng.integers(16, 22))
        s.line(x, 24, x, top + 4, hexes("#6a8a3c")[0])
        s.blob(x, top + 2, 1.1, 2.6, hexes("#6a3e22")[0], rough=0)
    return s, (8, 24)


def tall_grass(seed):
    s = Sprite(20, 18, seed)
    _blades(s, 10, 16, [GRASS[1], GRASS[2], GRASS[3]], n=12, height=(6, 13), spread=6)
    return s, (10, 16)


def mushrooms(seed):
    s = Sprite(16, 12, seed)
    for x, h in ((5, 4), (10, 6), (12, 3)):
        s.line(x, 10, x, 10 - h, hexes("#e8dcc8")[0])
        s.blob(x, 10 - h, 2.6, 1.6, hexes("#b83a2a")[0], rough=0)
        s.put(x - 1, 10 - h, hexes("#f4f0e4")[0])
    return s, (8, 10)


def tumbleweed(seed):
    s = Sprite(20, 18, seed)
    for _ in range(40):
        a, r = s.rng.uniform(0, 6.28), s.rng.uniform(2, 7.5)
        x, y = 10 + np.cos(a) * r, 10 + np.sin(a) * r * 0.9
        s.line(x, y, x + s.rng.uniform(-3, 3), y + s.rng.uniform(-3, 3), hexes("#a08050", "#c4a068", "#806038")[int(s.rng.integers(3))])
    return s, (10, 16)


def log(seed):
    s = Sprite(36, 16, seed)
    for y in range(5, 13):
        for x in range(4, 32):
            c = WOOD[1] if (y + x // 5) % 3 else WOOD[0]
            s.put(x, y, c)
    for y in range(5, 13):
        s.put(4, y, WOOD[3])
        s.put(31, y, WOOD[3])
    s.blob(31, 9, 2.6, 3.6, hexes("#c89a60")[0], rough=0)
    s.put(31, 9, WOOD[0])
    for x in range(4, 32):
        s.put(x, 5, WOOD[2])
        s.put(x, 13, OUTLINE, 160)
    return s, (18, 12)


def sapling(seed):
    s = Sprite(16, 22, seed)
    s.line(8, 20, 8, 9, WOOD[1])
    s.blob(8, 8, 5, 4.5, GRASS[2], rough=0.25)
    s.blob(7, 7, 3, 2.5, GRASS[3], rough=0.3)
    return s, (8, 20)


def sunflower(seed):
    s = Sprite(14, 26, seed)
    s.line(7, 24, 7, 8, hexes("#4a7a2a")[0])
    s.blob(4, 15, 2.5, 1.2, hexes("#4a7a2a")[0], rough=0)
    s.blob(10, 18, 2.5, 1.2, hexes("#4a7a2a")[0], rough=0)
    s.blob(7, 6, 4.5, 4.5, hexes("#f0c030")[0], rough=0.1)
    s.blob(7, 6, 2, 2, hexes("#5a3a1a")[0], rough=0)
    return s, (7, 24)


def driftwood(seed):
    s = Sprite(32, 12, seed)
    grey = hexes("#b4aca0", "#8e867a", "#d4ccc0")
    s.line(3, 8, 28, 5, grey[0])
    s.line(3, 9, 28, 6, grey[1])
    s.line(10, 7, 16, 2, grey[0])
    s.line(5, 7, 26, 4, grey[2])
    return s, (16, 8)


def dead_bush(seed):
    s = Sprite(20, 16, seed)
    brown = hexes("#7a5a3a", "#5a4028")
    for _ in range(7):
        a = s.rng.uniform(-2.8, -0.4)
        L = s.rng.uniform(4, 8)
        s.line(10, 14, 10 + np.cos(a) * L, 14 + np.sin(a) * L, brown[int(s.rng.integers(2))])
    return s, (10, 14)


FLAT = {
    "tuft": tuft, "dry_tuft": dry_tuft, "flowers_white": flowers("#f4f0e0"), "flowers_yellow": flowers("#f0d050"),
    "flowers_blue": flowers("#8aa0f0"), "flowers_pink": flowers("#e888b0"), "pebbles": pebbles, "leaves": leaves,
    "puddle": puddle, "mud": mud, "ruts": ruts, "crack": crack, "ripples": ripples, "bones": bones, "drift": drift,
    "popcorn": popcorn, "shells": shells, "ash": ash, "sawdust": sawdust, "moss": moss,
}
STANDING = {
    "fern": fern, "reeds": reeds, "cattails": cattails, "tall_grass": tall_grass, "mushrooms": mushrooms,
    "tumbleweed": tumbleweed, "log": log, "sapling": sapling, "sunflower": sunflower, "driftwood": driftwood,
    "dead_bush": dead_bush,
}


def sheet():
    """Every decoration, a few variants each (name, name_2, ...), packed into one sheet with a manifest."""
    entries = []
    for group, flat in ((FLAT, True), (STANDING, False)):
        for name, make in group.items():
            for v in range(3):
                s, anchor = make(1000 + sum(map(ord, name)) * 7 % 1000 + v * 17)
                entries.append((name if v == 0 else f"{name}_{v + 1}", s.image(), anchor, flat))
    width = 256
    x = y = shelf = 0
    placed, manifest = [], {}
    for name, img, anchor, flat in entries:
        h, w = img.shape[:2]
        if x + w > width:
            x, y, shelf = 0, y + shelf, 0
        placed.append((img, x, y))
        manifest[name] = dict(rect=[x, y, w, h], anchor=list(anchor), flat=flat)
        x += w
        shelf = max(shelf, h)
    out = np.zeros((y + shelf, width, 4), np.uint8)
    for img, px_, py_ in placed:
        out[py_:py_ + img.shape[0], px_:px_ + img.shape[1]] = img
    return out, manifest
