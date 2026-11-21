"""
Ground tiles, painted with numpy rather than rendered: they must tile seamlessly, which is easier
to guarantee by hand. Every tile is 32x32. Some kinds come in random variants; others are drawn
for each of the 16 ways their neighbours can differ from them (the "mask": bit 1 north, 2 east,
4 south, 8 west), so paths get grassy verges, water gets banks and roofs get ridges and eaves.
"""
import numpy as np

N, E, S, W = 1, 2, 4, 8
SIZE = 32


def hexes(*colours):
    return [np.array([int(c.lstrip("#")[i:i + 2], 16) for i in (0, 2, 4)], np.float32) for c in colours]


GRASS = hexes("#3d7a2c", "#4c8e36", "#5ca23f", "#78b84e")
DIRT = hexes("#9a7444", "#b48a54", "#c8a066", "#dcb87c")
WATER = hexes("#24548c", "#2e68a6", "#3c7cba", "#8cc0e4")
STONE = hexes("#4a4640", "#5e5a52", "#726c62", "#8a8478")
WOOD = hexes("#5a3a20", "#7a5030", "#96683c", "#b4844e")
ROOF = hexes("#5a2a22", "#7e3a2c", "#9a4a34", "#b8644a")
INK = hexes("#1e1612")[0]


class Tile:
    def __init__(self, base, seed):
        self.px = np.tile(base, (SIZE, SIZE, 1)).astype(np.float32)
        self.rng = np.random.default_rng(seed)

    def put(self, x, y, colour):
        self.px[y % SIZE, x % SIZE] = colour

    def rect(self, x, y, w, h, colour):
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                self.put(xx, yy, colour)

    def speckle(self, palette, amount, sizes=(1, 2)):
        """Sprinkles small dabs of the palette's colours, wrapping round the edges."""
        for _ in range(amount):
            x, y = self.rng.integers(0, SIZE, 2)
            c = palette[self.rng.integers(0, len(palette))]
            size = self.rng.choice(sizes)
            self.rect(int(x), int(y), int(size), 1, c)

    def image(self):
        out = np.zeros((SIZE, SIZE, 4), np.uint8)
        out[..., :3] = np.clip(self.px + 0.5, 0, 255)
        out[..., 3] = 255
        return out


# ---- Plain ground --------------------------------------------------------------------------

def _tufts(t, palette, count):
    """Little clumps of grass blades: a lit tip over a darker base."""
    dark, mid, light, high = palette
    for _ in range(count):
        x, y = (int(v) for v in t.rng.integers(0, SIZE, 2))
        for dx, h in ((0, 3), (1, 2), (-1, 2)):
            if t.rng.random() < 0.8:
                t.put(x + dx, y, dark)
                for k in range(1, h):
                    t.put(x + dx, y - k, light if k == h - 1 else mid)
                if h == 3 and t.rng.random() < 0.5:
                    t.put(x + dx, y - h, high)


def _patch(t, colour, count, radius, margin):
    """Soft-edged blobs of a colour, kept off the tile's edges so neighbours still line up."""
    for _ in range(count):
        cx, cy = (float(v) for v in t.rng.uniform(margin, SIZE - margin, 2))
        rx, ry = radius * t.rng.uniform(0.7, 1.3), radius * t.rng.uniform(0.5, 0.9)
        for y in range(SIZE):
            for x in range(SIZE):
                d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
                if d < 1 and t.rng.random() < 1.15 - d:
                    t.px[y, x] = colour


def grass(seed):
    t = Tile(GRASS[1], seed)
    # Darker clumps and sunlit patches break up the field; tufts and speckle on top.
    if seed % 4 != 3:
        _patch(t, GRASS[0] * 0.55 + GRASS[1] * 0.45, 1, 7, 9)
    _patch(t, GRASS[2] * 0.6 + GRASS[1] * 0.4, 1, 6, 8)
    t.speckle([GRASS[0], GRASS[2]], 80)
    _tufts(t, GRASS, 12)
    return t


def flowers(seed):
    t = grass(seed)
    colours = hexes("#f4f0e0", "#f0d050", "#e888b0", "#b8a0f0")
    for _ in range(7):
        x, y = (int(v) for v in t.rng.integers(0, SIZE, 2))
        c = colours[t.rng.integers(0, len(colours))]
        t.put(x, y + 1, GRASS[0])
        t.put(x, y, c)
        t.put(x + 1, y, c * 0.8)
        t.put(x, y - 1, c * 0.9 + 25)
    return t


def dirt(seed):
    t = Tile(DIRT[1], seed)
    t.speckle([DIRT[0], DIRT[2]], 90)
    for _ in range(5):  # pebbles
        x, y = (int(v) for v in t.rng.integers(0, SIZE, 2))
        t.rect(x, y, 2, 1, DIRT[3])
        t.rect(x, y + 1, 2, 1, DIRT[0])
    return t


def _cells(rng, count, stretch=(1.0, 1.0)):
    """A wrapping Voronoi field: for each pixel, the nearest point and the distance to the edge."""
    pts = rng.random((count, 2)) * SIZE
    yy, xx = np.mgrid[0:SIZE, 0:SIZE] + 0.5
    best = np.full((SIZE, SIZE), 1e9)
    second = np.full((SIZE, SIZE), 1e9)
    owner = np.zeros((SIZE, SIZE), int)
    for i, (px, py) in enumerate(pts):
        for ox in (-SIZE, 0, SIZE):
            for oy in (-SIZE, 0, SIZE):
                d = np.hypot((xx - px - ox) * stretch[0], (yy - py - oy) * stretch[1])
                closer = d < best
                second = np.where(closer, best, np.minimum(second, d))
                owner = np.where(closer, i, owner)
                best = np.where(closer, d, best)
    return owner, second - best


def stone(seed):
    """Cobbled stone floor: rounded stones with lit tops and dark gaps."""
    t = Tile(STONE[1], seed)
    owner, edge = _cells(t.rng, 9)
    shades = t.rng.integers(1, 3, 9)
    for y in range(SIZE):
        for x in range(SIZE):
            c = STONE[shades[owner[y, x]]]
            if edge[y, x] < 1.2:
                c = STONE[0]
            elif edge[y, x] < 2.4 and edge[(y + 1) % SIZE, x] < edge[y, x]:
                c = STONE[3] if shades[owner[y, x]] == 2 else STONE[2]
            t.px[y, x] = c
    t.speckle([STONE[0]], 12, sizes=(1,))
    return t


def bridge(mask, seed):
    """
    A plank bridge: boards laid across the way it runs, with a rail along each side over water.
    It runs east-west when the water is to its north or south.
    """
    east_west = bool(mask & (N | S))
    t = planks(seed, across=not east_west)
    for side in (N, E, S, W):
        if mask & side:
            for x, y, k in _side_cells(side, np.full(SIZE, 4)):
                t.px[y, x] = WOOD[3] if k == 1 else WOOD[1] if k < 3 else WOOD[0]
            for a in range(0, SIZE, 16):  # posts
                for x, y, k in _side_cells(side, np.full(SIZE, 5)):
                    if (x if side in (N, S) else y) in range(a, a + 3):
                        t.px[y, x] = WOOD[0]
    return t


def planks(seed, palette=WOOD, across=False, rails=False):
    """Boards: running down the tile, or across it."""
    t = Tile(palette[2], seed)
    board = 8
    for i in range(SIZE // board):
        shade = palette[2] if i % 2 == 0 else palette[1] * 0.5 + palette[2] * 0.5
        for a in range(SIZE):
            for b in range(i * board, (i + 1) * board):
                x, y = (a, b) if across else (b, a)
                t.px[y, x] = shade
        for a in range(SIZE):
            x, y = (a, i * board) if across else (i * board, a)
            t.px[y, x] = palette[0]
            x, y = (a, i * board + 1) if across else (i * board + 1, a)
            t.px[y, x] = palette[3]
        # A knot and a couple of nail heads.
        k = int(t.rng.integers(2, SIZE - 2))
        x, y = (k, i * board + 4) if across else (i * board + 4, k)
        t.put(x, y, palette[0])
        t.put(x + 1, y, palette[1])
    t.speckle([palette[1]], 25, sizes=(2, 3))
    if rails:
        for x0 in (0, SIZE - 4):
            t.rect(x0, 0, 4, SIZE, WOOD[1])
            t.rect(x0 + 1, 0, 2, SIZE, WOOD[3])
            for y in range(0, SIZE, 16):
                t.rect(x0, y, 4, 3, WOOD[0])
    return t


def rail(seed, across=False):
    """Steel rails on wooden ties, bedded in gravel."""
    gravel = hexes("#6e665c", "#857c70", "#9a9084", "#b0a698")
    t = Tile(gravel[1], seed)
    t.speckle(gravel, 220)
    tie = hexes("#4a3222", "#6a4a30")
    steel = hexes("#3a3c44", "#8a8e98", "#d0d4dc")

    def at(a, b, colour):  # a along the track, b across it
        t.put(*((a, b) if across else (b, a)), colour)

    for start in (2, 18):
        for a in range(start, start + 7):
            for b in range(3, 29):
                at(a, b, tie[1] if a < start + 6 else tie[0])
        for b in range(3, 29):
            at(start, b, tie[1] * 1.2)
    for b0 in (8, 22):
        for a in range(SIZE):
            at(a, b0 - 1, steel[0])
            at(a, b0, steel[1])
            at(a, b0 + 1, steel[2])
            at(a, b0 + 2, steel[0])
    return t


# ---- Masked kinds --------------------------------------------------------------------------

def _wobble(rng, base, spread, n=SIZE):
    """A wavy edge depth along a side; it starts and ends at ``base`` so neighbours line up."""
    d = np.full(n, float(base))
    for _ in range(3):
        c, w, a = rng.integers(4, n - 4), rng.integers(3, 8), rng.integers(-spread, spread + 1)
        d += a * np.exp(-((np.arange(n) - c) / w) ** 2)
    return np.clip(np.round(d), 1, None).astype(int)


def _side_cells(side, depth):
    """Yields (x, y, inset) for the cells within a wavy band along one side."""
    for a in range(SIZE):
        for k in range(depth[a]):
            if side == N:
                yield a, k, k
            elif side == S:
                yield a, SIZE - 1 - k, k
            elif side == W:
                yield k, a, k
            else:
                yield SIZE - 1 - k, a, k


def path(mask, seed):
    """Dirt, with grass creeping in over each side that borders grass."""
    t = dirt(seed)
    blades = grass(seed + 100)
    for side in (N, E, S, W):
        if not mask & side:
            continue
        depth = _wobble(t.rng, 4, 2)
        for x, y, k in _side_cells(side, depth):
            t.px[y, x] = blades.px[y, x]
        # The grass's edge: a lit rim, and its shadow on the dirt below it.
        for a in range(SIZE):
            d = depth[a]
            if side == N:
                t.put(a, d, DIRT[0]); t.put(a, d - 1, GRASS[2])
            elif side == S:
                t.put(a, SIZE - 1 - d, DIRT[0] * 0.5 + DIRT[1] * 0.5); t.put(a, SIZE - d, GRASS[3])
            elif side == W:
                t.put(d, a, DIRT[0]); t.put(d - 1, a, GRASS[2])
            else:
                t.put(SIZE - 1 - d, a, DIRT[0]); t.put(SIZE - d, a, GRASS[2])
    return t


def water(mask, seed, frame):
    """Rippling water, with an earth bank and a line of foam wherever it meets land."""
    t = Tile(WATER[1], seed)
    rng = np.random.default_rng(seed)
    for _ in range(7):  # ripples drift a little each frame, wrapping round
        x, y = (int(v) for v in rng.integers(0, SIZE, 2))
        x += frame * 2
        t.rect(x, y, 4, 1, WATER[2])
        t.rect(x + 1, y - 1, 2, 1, WATER[3] * 0.5 + WATER[2] * 0.5)
        t.rect(x + 4, y + 1, 2, 1, WATER[0])
    for _ in range(3):
        x, y = (int(v) for v in rng.integers(0, SIZE, 2))
        if (frame + x) % 4 < 2:
            t.put(x, y, WATER[3])
    bank = hexes("#5a4430", "#7a5c3c")
    foam = WATER[3]
    for side in (N, E, S, W):
        if not mask & side:
            continue
        depth = _wobble(rng, 5 if side == N else 3, 1)
        for x, y, k in _side_cells(side, depth):
            if side == N:
                t.px[y, x] = bank[1] if k < depth[x] - 2 else bank[0]
            else:
                t.px[y, x] = bank[0] if k < depth[x if side == S else y] - 1 else WATER[0]
        for a in range(SIZE):
            d = depth[a]
            lap = (a + frame * 3) % 9 < 6
            if side == N and lap:
                t.put(a, d, foam)
            elif side == S and lap:
                t.put(a, SIZE - 1 - d, foam)
            elif side == W and lap:
                t.put(d, a, foam)
            elif side == E and lap:
                t.put(SIZE - 1 - d, a, foam)
    return t


MESA = hexes("#7a3624", "#984630", "#b45a3a", "#d07a50")
MESA_TOP = hexes("#8a4430", "#9c5238", "#ae6242", "#cc8458")
DESERT_EDGE = hexes("#b88a58", "#cca06a", "#dcb47c")


def cliff(mask, seed, rock=None, moss=None):
    """A rock face of tall blocks; a mossy ledge on top, shadow and rubble at its foot."""
    rock = rock or hexes("#4e4840", "#625a50", "#776e62", "#958a7a")
    t = Tile(rock[1], seed)
    owner, edge = _cells(t.rng, 7, stretch=(1.0, 0.45))
    shades = t.rng.integers(1, 3, 7)
    for y in range(SIZE):
        for x in range(SIZE):
            c = rock[shades[owner[y, x]]]
            if edge[y, x] < 1.0:
                c = rock[0] * 0.8
            elif edge[y, x] < 2.0 and edge[y, (x + 1) % SIZE] < edge[y, x]:
                c = rock[3]
            t.px[y, x] = c
    # Ledges across the face, lit on top and shadowed beneath.
    for ledge in (10, 23):
        start, length = int(t.rng.integers(0, SIZE)), int(t.rng.integers(10, 22))
        for i in range(length):
            x = (start + i) % SIZE
            t.put(x, ledge, rock[3])
            t.put(x, ledge + 1, rock[0] * 0.75)
    moss = moss or hexes("#4a6a3a", "#5e8046", "#789a54")
    if mask & N:
        depth = _wobble(t.rng, 6, 2)
        for x, y, k in _side_cells(N, depth):
            t.px[y, x] = moss[1] if k < depth[x] - 2 else (moss[0] if k == depth[x] - 1 else moss[2])
        t.speckle([moss[2]], 0)
    if mask & S:
        # Darker toward the foot, then the shadow line where it meets the ground.
        for y in range(SIZE - 10, SIZE):
            t.px[y] *= 1 - 0.035 * (y - (SIZE - 10))
        depth = _wobble(t.rng, 3, 1)
        for x, y, k in _side_cells(S, depth):
            t.px[y, x] = rock[0] * 0.6
    for side, shade in ((W, 1.15), (E, 0.75)):
        if mask & side:
            for x, y, k in _side_cells(side, np.full(SIZE, 2)):
                t.px[y, x] = t.px[y, x] * shade
    return t


def roof(mask, seed):
    """
    Rows of overlapping wooden shakes, each row lit along its lower lip and shadowed under the
    row above; a ridge cap along the top, a deep eave along the bottom.
    """
    t = Tile(ROOF[2], seed)
    row = 8
    for r in range(0, SIZE, row):
        offset = 0 if (r // row) % 2 == 0 else 5
        widths = [int(w) for w in t.rng.integers(5, 9, 8)]
        edges, x = set(), -offset
        for w in widths:
            x += w
            edges.add(x % SIZE)
        for y in range(r, r + row):
            k = y - r
            for x in range(SIZE):
                shade = ROOF[1] if k < 2 else ROOF[2] if k < 6 else ROOF[3]
                if k == 7:
                    shade = ROOF[0] * 0.8
                if x in edges and k < 7:
                    shade = ROOF[0]
                t.put(x, y, shade)
    t.speckle([ROOF[1]], 14, sizes=(1, 2))
    if mask & N:
        t.rect(0, 0, SIZE, 4, ROOF[1])
        t.rect(0, 0, SIZE, 1, ROOF[3])
        t.rect(0, 3, SIZE, 1, ROOF[0])
    if mask & S:
        t.rect(0, SIZE - 5, SIZE, 3, ROOF[1])
        t.rect(0, SIZE - 5, SIZE, 1, ROOF[3])
        t.rect(0, SIZE - 2, SIZE, 2, INK * 0.5 + ROOF[0] * 0.5)
    if mask & W:
        t.rect(0, 0, 3, SIZE, WOOD[2])
        t.rect(0, 0, 1, SIZE, WOOD[3])
    if mask & E:
        t.rect(SIZE - 3, 0, 3, SIZE, WOOD[1])
        t.rect(SIZE - 1, 0, 1, SIZE, WOOD[0])
    return t


def logs(mask, seed, door=False):
    """A log-cabin wall: stacked, rounded logs, with their cut ends showing at the corners."""
    t = Tile(WOOD[1], seed)
    log = 8
    for r in range(0, SIZE, log):
        for y in range(r, r + log):
            k = y - r
            shade = WOOD[3] if k == 1 else WOOD[2] if k < 4 else WOOD[1] if k < 7 else WOOD[0] * 0.7
            t.rect(0, y, SIZE, 1, shade)
        t.speckle([WOOD[1]], 10, sizes=(2, 3))
    for side in (W, E):
        if mask & side:
            x0 = 0 if side == W else SIZE - 7
            for r in range(0, SIZE, log):
                for y in range(r, r + log - 1):
                    for x in range(x0, x0 + 7):
                        dx, dy = x - (x0 + 3), y - (r + 3)
                        if dx * dx + dy * dy <= 10:
                            ring = (dx * dx + dy * dy) in (4, 5)
                            t.put(x, y, WOOD[1] if ring else hexes("#d0a868")[0])
                        elif dx * dx + dy * dy <= 13:
                            t.put(x, y, WOOD[0])
    if mask & N:
        t.rect(0, 0, SIZE, 3, INK * 0.6 + WOOD[0] * 0.4)  # the shadow under the eave
    if door:
        frame, panel = WOOD[0], hexes("#8a5a32")[0]
        t.rect(6, 4, 20, 28, frame)
        t.rect(8, 6, 16, 26, panel)
        for x in (12, 18):
            t.rect(x, 6, 1, 26, WOOD[0])
        t.rect(9, 6, 14, 1, WOOD[3])
        t.rect(20, 19, 2, 2, hexes("#e0c050")[0])
    if mask & S:
        t.rect(0, SIZE - 1, SIZE, 1, INK)
    return t


def cliff_top(mask, seed, lip, top=None, moss=None):
    """
    The top of a rock mass, seen from above: dark, rough rock with a lit rim where it drops away.
    With ``lip``, the cliff face starts just below, so the bottom edge gets the rim too.
    """
    top = top or hexes("#2c2924", "#36322c", "#423d35", "#5a5448")
    t = Tile(top[1], seed)
    t.speckle([top[0], top[2]], 160, sizes=(1, 2, 3))
    moss = hexes("#3a4a30")[0] if moss is None else moss
    t.speckle([moss], 25, sizes=(1, 2))
    rims = mask | (S if lip else 0)
    for side in (N, E, S, W):
        if rims & side:
            for x, y, k in _side_cells(side, np.full(SIZE, 2)):
                t.px[y, x] = top[3] if k == 0 else top[2]
    return t


def mouth(mask, seed):
    """
    The dark mouth of a tunnel: black inside, timber posts on the sides and a beam across the top
    where it meets rock, and the floor fading out of the dark at its open end.
    """
    dark = hexes("#0c0a10")[0]
    t = Tile(dark, seed)
    floor = STONE[1]
    if mask & S:
        for y in range(SIZE - 14, SIZE):
            k = (y - (SIZE - 14)) / 14
            t.px[y] = dark * (1 - k) + floor * k
        t.speckle([dark * 0.5 + floor * 0.5], 10, sizes=(1,))
    for side in (W, E):
        if mask & side:
            for x, y, k in _side_cells(side, np.full(SIZE, 6)):
                t.px[y, x] = WOOD[3] if k == 4 else WOOD[2] if k > 1 else WOOD[0]
    if mask & N:
        for x, y, k in _side_cells(N, np.full(SIZE, 7)):
            t.px[y, x] = WOOD[3] if k == 1 else WOOD[0] if k in (0, 6) else WOOD[2]
        for x in (6, 25):  # pegs
            t.rect(x, 3, 2, 2, WOOD[0])
    return t


# ---- The atlas -----------------------------------------------------------------------------

# How each kind is drawn: masked kinds take the mask of neighbours that are *different* (in the
# sense given), random kinds take a seed.
SHALLOWS = hexes("#2e6a9a", "#3a80b0", "#5a9ac4", "#c8e4f4")
CURRENTS = ["CurrentNorth", "CurrentEast", "CurrentSouth", "CurrentWest"]
WET = ["Water", "Bridge"] + CURRENTS
BLIGHT = hexes("#5a6050", "#6a7060", "#7a8070", "#949a86")
PAINT = hexes("#8a8478", "#c8c0b0", "#e0d8c8", "#f4f0e6")


def current(direction, mask, seed, frame):
    """
    Fast, shallow water you can wade: pale ripples with streaks of foam that run the way the
    current pushes, a little further each frame, and a stony bed showing through.
    """
    t = Tile(SHALLOWS[1], seed)
    rng = np.random.default_rng(seed)
    for _ in range(9):  # the bed
        x, y = (int(v) for v in rng.integers(0, SIZE, 2))
        t.rect(x, y, 3, 2, SHALLOWS[0])
    dx, dy = {"N": (0, -1), "E": (1, 0), "S": (0, 1), "W": (-1, 0)}[direction]
    for i in range(6):  # streaks, carried along with the frame
        a, b = (int(v) for v in rng.integers(0, SIZE, 2))
        step = frame * 8
        for k in range(5):
            x = (a + dx * (step + k)) % SIZE
            y = (b + dy * (step + k)) % SIZE
            t.put(x, y, SHALLOWS[3] if k < 2 else SHALLOWS[2])
    bank = hexes("#5a4430", "#7a5c3c")
    for side in (N, E, S, W):
        if not mask & side:
            continue
        depth = _wobble(rng, 4 if side == N else 3, 1)
        for x, y, k in _side_cells(side, depth):
            t.px[y, x] = bank[1] if k < depth[x if side in (N, S) else y] - 2 else bank[0]
    return t


def deck(seed):
    """A showboat's deck: white-painted boards running across, worn back to wood in places."""
    t = planks(seed, palette=PAINT, across=True)
    rng = np.random.default_rng(seed)
    for _ in range(3):
        x, y = (int(v) for v in rng.integers(0, SIZE - 6, 2))
        t.rect(x, y, 6, 2, WOOD[2])
    return t


def blight(seed):
    """Grass gone grey and brittle where the grafting spread."""
    t = Tile(BLIGHT[1], seed)
    _patch(t, BLIGHT[0] * 0.6 + BLIGHT[1] * 0.4, 1, 7, 9)
    t.speckle([BLIGHT[0], BLIGHT[2]], 70)
    _tufts(t, BLIGHT, 8)
    return t


DUST = hexes("#8a6e4c", "#a08058", "#b49468", "#c8aa7c")
SAND = hexes("#c09a62", "#d2ae74", "#e0c088", "#ecd4a4")
WHEAT = hexes("#9a7a3a", "#b8963e", "#d4b050", "#ecd078")


def dust(seed):
    """Dry plains earth blown bare: pale, cracked in plates, with ripples where the wind's laid dust down."""
    t = Tile(DUST[1], seed)
    owner, edge = _cells(t.rng, 6)
    for y in range(SIZE):
        for x in range(SIZE):
            if edge[y, x] < 0.8:
                t.px[y, x] = DUST[0] * 0.85
    t.speckle([DUST[0], DUST[2]], 60)
    for _ in range(3):  # wind ripples
        y, x0 = (int(v) for v in t.rng.integers(0, SIZE, 2))
        for i in range(int(t.rng.integers(6, 12))):
            t.put(x0 + i, y, DUST[3])
            t.put(x0 + i, y + 1, DUST[2])
    return t


HILL = hexes("#5a4a30", "#6e5a3a", "#84704a", "#9a8458")
HILL_TOP = hexes("#3d7a2c", "#4c8e36", "#5ca23f", "#78b84e")
CHALK = hexes("#b8b4a8", "#d0ccc0", "#e4e0d6", "#f6f4ee")
SNOW = hexes("#7e96c8", "#9cb2de", "#b8cbee", "#e2ecfc")
ICE = hexes("#5e86b8", "#86acd6", "#a8c8e8", "#e6f2fc")


def snow(seed):
    """Snow with a blue cast (the winter of the blue snow): soft drifts, sparkle, the odd shadowed hollow."""
    t = Tile(SNOW[1], seed)
    _patch(t, SNOW[2], 2, 7, 8)
    if seed % 3 == 0:
        _patch(t, SNOW[0] * 0.4 + SNOW[1] * 0.6, 1, 6, 9)
    t.speckle([SNOW[0] * 0.3 + SNOW[1] * 0.7, SNOW[2]], 50)
    for _ in range(6):  # sparkle
        x, y = (int(v) for v in t.rng.integers(0, SIZE, 2))
        t.put(x, y, SNOW[3])
    for _ in range(2):  # a drift's lit crest
        y, x0 = (int(v) for v in t.rng.integers(2, SIZE - 2, 2))
        for i in range(int(t.rng.integers(5, 10))):
            t.put(x0 + i, y, SNOW[3])
            t.put(x0 + i, y + 1, SNOW[0] * 0.5 + SNOW[1] * 0.5)
    return t


def ice(mask, seed):
    """A frozen pond: glassy blue with a white sheen and cracks, and a banked rim of snow where it meets the ground."""
    t = Tile(ICE[1], seed)
    _patch(t, ICE[2], 2, 8, 6)
    for _ in range(3):  # sheen streaks, down to the right
        x0, y0 = (int(v) for v in t.rng.integers(0, SIZE, 2))
        for i in range(int(t.rng.integers(4, 9))):
            t.put(x0 + i, y0 + i // 2, ICE[3])
    for _ in range(2):  # cracks
        x, y = (int(v) for v in t.rng.integers(0, SIZE, 2))
        for _ in range(int(t.rng.integers(5, 10))):
            t.put(x, y, ICE[0])
            x += int(t.rng.integers(-1, 2))
            y += 1
    # The rim: snow banked up on each side that isn't ice.
    for side, (dx, dy) in ((N, (0, -1)), (E, (1, 0)), (S, (0, 1)), (W, (-1, 0))):
        if not mask & side:
            continue
        for a in range(SIZE):
            depth = 3 + int(1.5 * np.sin(a * 0.7 + seed))
            for d in range(depth):
                x, y = {N: (a, d), S: (a, SIZE - 1 - d), W: (d, a), E: (SIZE - 1 - d, a)}[side]
                t.put(x, y, SNOW[3] if d == depth - 1 else SNOW[2] if d > 0 else SNOW[1])
    return t


def sand(seed):
    """Desert sand, with scattered pebbles and the odd dry tuft."""
    t = Tile(SAND[1], seed)
    _patch(t, SAND[2], 1, 7, 9)
    t.speckle([SAND[0], SAND[2], SAND[3]], 90)
    for _ in range(4):
        x, y = (int(v) for v in t.rng.integers(0, SIZE, 2))
        t.rect(x, y, 2, 1, hexes("#9a7a58")[0])
    if seed % 3 == 0:
        _tufts(t, hexes("#6a6a3a", "#8a8a48", "#a8a458", "#c0bc70"), 3)
    return t


def wheat(seed):
    """Standing wheat, close-planted: rows of stalks with their heads lit gold."""
    t = Tile(WHEAT[0], seed)
    for x in range(0, SIZE, 2):
        sway = int(t.rng.integers(-1, 2))
        for y in range(SIZE):
            t.put(x, y, WHEAT[1] if (y + x) % 7 else WHEAT[0])
        for k in range(0, SIZE, int(t.rng.integers(5, 8))):
            y = (k + int(t.rng.integers(0, 4))) % SIZE
            t.put(x + sway, y, WHEAT[3])
            t.put(x + sway, y + 1, WHEAT[2])
            t.put(x + 1 + sway, y + 1, WHEAT[2])
    return t


def chasm(mask, seed):
    """
    A drop between the mesas: deep shadow, the far wall's red rock glimpsed going down, and a lit
    lip of rock wherever it meets the ground.
    """
    t = Tile(hexes("#1a0e0c")[0], seed)
    for y in range(SIZE):
        t.px[y] = t.px[y] * 0.6 + hexes("#3a1a14")[0] * 0.4 * (1 - y / SIZE)
    t.speckle(hexes("#2a1410", "#3a1c16"), 50)
    for side in (N, E, S, W):
        if not mask & side:
            continue
        depth = _wobble(t.rng, 7 if side == N else 3, 2)
        for x, y, k in _side_cells(side, depth):
            d = depth[x if side in (N, S) else y]
            if side == N:
                # The far wall, falling away below the lip.
                t.px[y, x] = MESA[2] if k < 2 else (MESA[1] if k < d - 2 else MESA[0] * 0.7)
            else:
                t.px[y, x] = MESA[3] if k == 0 else MESA[2]
    return t


MOLTEN = hexes("#c83a10", "#f0701c", "#ffb030", "#fff0a0")
SLAG = hexes("#2a2426", "#3a3436", "#4e484a")
IRON = hexes("#3e434c", "#4e545e", "#626a76", "#828c98")
COBBLE = hexes("#5a5048", "#706458", "#867868", "#a49480")
MARBLE = hexes("#b8b4b8", "#d4d0d2", "#e6e2e2", "#f6f4f2")


def molten(mask, seed, frame):
    """Molten steel running in a channel: bright and churning, crusted dark at the edges where it cools."""
    t = Tile(MOLTEN[1], seed)
    rng = np.random.default_rng(seed)
    for _ in range(9):  # swirls drift along with the flow each frame
        x, y = (int(v) for v in rng.integers(0, SIZE, 2))
        x += frame * 3
        t.rect(x, y, 5, 1, MOLTEN[2])
        t.rect(x + 1, y - 1, 3, 1, MOLTEN[3])
        t.rect(x + 5, y + 1, 3, 1, MOLTEN[0])
    for _ in range(4):
        x, y = (int(v) for v in rng.integers(0, SIZE, 2))
        if (frame + x + y) % 4 < 2:
            t.put(x, y, MOLTEN[3])
    # A crust of slag along any side that meets the floor.
    for side in (N, E, S, W):
        if not mask & side:
            continue
        depth = _wobble(rng, 4 if side == N else 3, 1)
        for x, y, k in _side_cells(side, depth):
            d = depth[x if side in (N, S) else y]
            t.px[y, x] = SLAG[1] if k < d - 1 else MOLTEN[0] * 0.7 + SLAG[0] * 0.3
    return t


def iron(seed):
    """Riveted iron plate: four plates to a tile, worn bright along the seams, a rivet at each corner."""
    t = Tile(IRON[1], seed)
    for py in (0, 16):
        for px in (0, 16):
            shade = IRON[1] if (px + py + seed) % 32 else IRON[1] * 0.6 + IRON[2] * 0.4
            t.rect(px + 1, py + 1, 14, 14, shade)
            t.rect(px, py, 16, 1, IRON[0])
            t.rect(px, py, 1, 16, IRON[0])
            t.rect(px + 1, py + 1, 14, 1, IRON[2])
            for rx, ry in ((2, 2), (13, 2), (2, 13), (13, 13)):
                t.put(px + rx, py + ry, IRON[3])
                t.put(px + rx + 1, py + ry + 1, IRON[0])
    t.speckle([IRON[0], IRON[2]], 30, sizes=(1,))
    return t


def cobble(seed):
    """A cobbled street: rounded setts, lit on top, with dark gaps between."""
    t = Tile(COBBLE[1], seed)
    owner, edge = _cells(t.rng, 10)
    shades = t.rng.integers(1, 3, 10)
    for y in range(SIZE):
        for x in range(SIZE):
            c = COBBLE[shades[owner[y, x]]]
            if edge[y, x] < 1.2:
                c = COBBLE[0] * 0.8
            elif edge[y, x] < 2.4 and edge[(y + 1) % SIZE, x] < edge[y, x]:
                c = COBBLE[3]
            t.px[y, x] = c
    t.speckle([COBBLE[0]], 14, sizes=(1,))
    return t


def marble(seed):
    """A polished marble floor: big squares with a fine grey vein through them, and a shine."""
    t = Tile(MARBLE[2], seed)
    rng = np.random.default_rng(seed)
    for _ in range(2):  # veins wander across
        x, y = (int(v) for v in rng.integers(0, SIZE, 2))
        for i in range(SIZE):
            x += int(rng.integers(-1, 2))
            t.put(x, y + i // 2, MARBLE[0])
    t.speckle([MARBLE[1]], 24, sizes=(1, 2))
    t.rect(0, 0, SIZE, 1, MARBLE[0] * 0.9)
    t.rect(0, 0, 1, SIZE, MARBLE[0] * 0.9)
    t.rect(1, 1, SIZE - 1, 1, MARBLE[3])
    t.rect(4, 4, 3, 1, MARBLE[3])
    return t


PLASTER = hexes("#c8bca8", "#ddd2be", "#ece4d4")
PANEL = hexes("#3a2018", "#4e2c20", "#6a3e2c")
BRICK = hexes("#4a2a22", "#6a3a2c", "#7e4a36", "#94604a")


def plaster(mask, seed):
    """
    A grand wall: cream plaster above dark wood panelling. Where the wall's top shows (nothing above
    it is wall), a moulding runs along it; the panelling shows at its foot (nothing below is wall).
    """
    t = Tile(PLASTER[1], seed)
    t.speckle([PLASTER[0], PLASTER[2]], 30, sizes=(1,))
    if mask & N:
        t.rect(0, 0, SIZE, 3, PANEL[1])
        t.rect(0, 3, SIZE, 1, PLASTER[2])
    if mask & S:
        t.rect(0, 14, SIZE, SIZE - 14, PANEL[1])
        t.rect(0, 14, SIZE, 2, PANEL[2])
        for x in range(0, SIZE, 8):
            t.rect(x, 17, 1, SIZE - 17, PANEL[0])
        t.rect(0, SIZE - 1, SIZE, 1, PANEL[0])
    return t


def brick(mask, seed):
    """Sooty brick in running bond, darker at the foot where the wall meets the floor."""
    t = Tile(BRICK[1], seed)
    rng = np.random.default_rng(seed)
    for row in range(SIZE // 4):
        y = row * 4
        offset = 0 if row % 2 == 0 else 4
        for x0 in range(-8 + offset, SIZE, 8):
            shade = BRICK[int(rng.integers(1, 4))]
            t.rect(x0 + 1, y + 1, 7, 3, shade)
        t.rect(0, y, SIZE, 1, BRICK[0])
        for x0 in range(-8 + offset, SIZE, 8):
            t.rect(x0, y, 1, 4, BRICK[0])
    t.speckle([BRICK[0]], 30, sizes=(1, 2))
    if mask & S:
        t.rect(0, SIZE - 3, SIZE, 3, BRICK[0])
    return t


RUG = hexes("#5a1e1a", "#8a2e24", "#b8483a", "#e0b860")


def rug(mask, seed):
    """A woven rug: a red field with a diamond pattern, and a gold border wherever it ends."""
    t = Tile(RUG[1], seed)
    for y in range(SIZE):
        for x in range(SIZE):
            d = abs((x % 16) - 8) + abs((y % 16) - 8)
            if d in (6, 7):
                t.px[y, x] = RUG[2]
            elif d < 2:
                t.px[y, x] = RUG[3]
    t.speckle([RUG[0]], 40, sizes=(1,))
    for side in (N, E, S, W):
        if not mask & side:
            continue
        for x, y, k in _side_cells(side, np.full(SIZE, 4)):
            t.px[y, x] = RUG[3] if k in (1, 2) else RUG[0]
    return t


KINDS = {
    "Grass": dict(variants=4, make=lambda v, m, f: grass(10 + v)),
    "Path": dict(variants=2, mask="edgeWhen", kinds=["Grass", "Flowers"], make=lambda v, m, f: path(m, 20 + v)),
    "Flowers": dict(variants=4, make=lambda v, m, f: flowers(30 + v)),
    "Water": dict(variants=1, frames=4, mask="edgeWhenNot", kinds=WET,
                  make=lambda v, m, f: water(m, 40 + v, f)),
    "Bridge": dict(variants=1, mask="edgeWhen", kinds=["Water"] + CURRENTS, make=lambda v, m, f: bridge(m, 50 + v)),
    "CurrentNorth": dict(variants=1, frames=4, mask="edgeWhenNot", kinds=WET, make=lambda v, m, f: current("N", m, 160, f)),
    "CurrentEast": dict(variants=1, frames=4, mask="edgeWhenNot", kinds=WET, make=lambda v, m, f: current("E", m, 161, f)),
    "CurrentSouth": dict(variants=1, frames=4, mask="edgeWhenNot", kinds=WET, make=lambda v, m, f: current("S", m, 162, f)),
    "CurrentWest": dict(variants=1, frames=4, mask="edgeWhenNot", kinds=WET, make=lambda v, m, f: current("W", m, 163, f)),
    "Deck": dict(variants=2, make=lambda v, m, f: deck(170 + v)),
    "Blight": dict(variants=4, make=lambda v, m, f: blight(180 + v)),
    "Floor": dict(variants=2, make=lambda v, m, f: planks(60 + v)),
    "Wall": dict(variants=1, mask="edgeWhenNot", kinds=["Wall", "Door"], make=lambda v, m, f: logs(m, 70 + v)),
    "Roof": dict(variants=1, mask="edgeWhenNot", kinds=["Roof"], make=lambda v, m, f: roof(m, 80 + v)),
    "Door": dict(variants=1, mask="edgeWhenNot", kinds=["Wall", "Door"], make=lambda v, m, f: logs(m & (N | S), 90, door=True)),
    "Rail": dict(variants=2, make=lambda v, m, f: rail(100 + v)),
    "RailSide": dict(variants=2, make=lambda v, m, f: rail(110 + v, across=True)),
    "Stone": dict(variants=4, make=lambda v, m, f: stone(120 + v)),
    # Cliffs: variant 0 is the face (the bottom two rows of a rock mass), 1 the rock's top seen
    # from above, 2 the top just above the face, with a rim along that edge.
    "Void": dict(variants=1, make=lambda v, m, f: Tile(hexes("#0c0a0e")[0], 150)),
    "Mouth": dict(variants=1, mask="edgeWhenNot", kinds=["Mouth"], make=lambda v, m, f: mouth(m, 140)),
    "Cliff": dict(variants=3, tops=True, mask="edgeWhenNot", kinds=["Cliff"],
                  make=lambda v, m, f: cliff(m, 130) if v == 0 else cliff_top(m, 131, lip=v == 2)),
    "Dust": dict(variants=4, make=lambda v, m, f: dust(190 + v)),
    "Wheat": dict(variants=2, make=lambda v, m, f: wheat(200 + v)),
    "Sand": dict(variants=4, make=lambda v, m, f: sand(210 + v)),
    "Chasm": dict(variants=1, mask="edgeWhenNot", kinds=["Chasm"], make=lambda v, m, f: chasm(m, 220)),
    "Molten": dict(variants=1, frames=4, mask="edgeWhenNot", kinds=["Molten"], make=lambda v, m, f: molten(m, 240, f)),
    "Iron": dict(variants=2, make=lambda v, m, f: iron(250 + v)),
    "Cobble": dict(variants=4, make=lambda v, m, f: cobble(260 + v)),
    "Marble": dict(variants=2, make=lambda v, m, f: marble(270 + v)),
    "Plaster": dict(variants=1, mask="edgeWhenNot", kinds=["Plaster"], make=lambda v, m, f: plaster(m, 280)),
    "Brick": dict(variants=1, mask="edgeWhenNot", kinds=["Brick"], make=lambda v, m, f: brick(m, 290)),
    "Rug": dict(variants=1, mask="edgeWhenNot", kinds=["Rug"], make=lambda v, m, f: rug(m, 300)),
    "Snow": dict(variants=4, make=lambda v, m, f: snow(310 + v)),
    # A grassy hill: an earth bank with grass along its lip, and grass all over its top.
    "Hill": dict(variants=3, tops=True, mask="edgeWhenNot", kinds=["Hill"],
                 make=lambda v, m, f: cliff(m, 330, rock=HILL, moss=HILL_TOP[1:]) if v == 0
                 else cliff_top(m, 331, lip=v == 2, top=HILL_TOP, moss=HILL_TOP[0])),
    # White chalk cliffs, grass on top.
    "Chalk": dict(variants=3, tops=True, mask="edgeWhenNot", kinds=["Chalk"],
                  make=lambda v, m, f: cliff(m, 340, rock=CHALK) if v == 0
                  else cliff_top(m, 341, lip=v == 2, top=HILL_TOP, moss=HILL_TOP[0])),
    "Ice": dict(variants=1, mask="edgeWhenNot", kinds=["Ice"], make=lambda v, m, f: ice(m, 320)),
    "Mesa": dict(variants=3, tops=True, mask="edgeWhenNot", kinds=["Mesa"],
                 make=lambda v, m, f: cliff(m, 230, rock=MESA, moss=DESERT_EDGE) if v == 0
                 else cliff_top(m, 231, lip=v == 2, top=MESA_TOP, moss=MESA[0])),
}


def atlas(order):
    """
    Draws every kind into one atlas, a row per kind in ``order``. A row holds, for each animation
    frame, each variant's tiles (16 of them for a masked kind). Returns the image and the manifest
    the game reads to find tiles.
    """
    rows, manifest = [], {}
    for row, name in enumerate(order):
        spec = KINDS[name]
        masks = 16 if "mask" in spec else 1
        variants, frames = spec["variants"], spec.get("frames", 1)
        tiles = [spec["make"](v, m, f).image()
                 for f in range(frames) for v in range(variants) for m in range(masks)]
        rows.append(tiles)
        entry = dict(row=row, variants=variants, frames=frames, masked=masks == 16, tops=spec.get("tops", False))
        if "mask" in spec:
            entry[spec["mask"]] = spec["kinds"]
        manifest[name] = entry
    width = max(len(r) for r in rows)
    img = np.zeros((len(rows) * SIZE, width * SIZE, 4), np.uint8)
    for r, tiles in enumerate(rows):
        for c, tile in enumerate(tiles):
            img[r * SIZE:(r + 1) * SIZE, c * SIZE:(c + 1) * SIZE] = tile
    return img, manifest
