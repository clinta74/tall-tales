"""
The world map: North America drawn as an engraved map from about 1800, on folded, foxed
parchment. Coasts are inked with water-lining (ripples drawn parallel to the shore), mountains are
rows of little hills, rivers are fine lines, and the old names are lettered on (Quivira,
New Albion, Louisiana). A curved graticule, a cartouche and a compass rose finish it off.

The shapes are hand-entered and loose on purpose: old maps got things a little wrong. The game
puts its region markers on top by longitude and latitude, using the projection written to
``worldmap.json`` beside the picture.
"""
import math
import os

import numpy as np

from . import stage as s

W, H = 1200, 720
CENTRAL_MERIDIAN, STANDARD_PARALLEL = -100.0, 45.0

PAPER = np.array([232, 216, 176], np.float32)
INK = np.array([52, 38, 26], np.float32)

# ---- Shapes (longitude, latitude) ------------------------------------------------------------

MAINLAND = [
    (-163.5, 54.8), (-158, 57.5), (-157, 58.7), (-162, 59.9), (-165, 60.5), (-165, 62.5), (-164, 64.5), (-161, 64.5),
    (-166, 65.5), (-168, 65.6), (-163, 67), (-164, 68.5), (-166, 68.9), (-160, 70.5), (-156.5, 71.3), (-150, 70.4),
    (-141, 69.6), (-135, 69), (-128, 70), (-120, 69), (-113, 68), (-108, 68), (-98, 68), (-95, 71), (-94, 69.5),
    (-90, 69), (-85, 69.5), (-82, 68), (-86, 66.5), (-88, 64), (-93, 61), (-94.5, 59), (-93, 58.7), (-92, 57),
    (-88, 56), (-85, 55.2), (-82, 52.5), (-80, 51.3), (-79, 52), (-79, 54.5), (-77, 56), (-76.5, 58), (-78, 60),
    (-77.5, 62.3), (-73, 62), (-70, 61), (-69, 59), (-65, 60.3), (-64, 58), (-62, 56), (-60, 55), (-57, 53),
    (-55.7, 52), (-57, 51.4), (-60, 50.2), (-64, 50.2), (-66.5, 50), (-69, 48.5), (-70.5, 47.2), (-68, 48.8),
    (-65, 49.2), (-64.2, 48.5), (-65, 47.8), (-64.7, 46.5), (-63, 45.7), (-61, 45.6), (-60, 45.9), (-61.5, 45),
    (-64, 44.2), (-65.8, 43.6), (-66, 44.5), (-64.5, 45.3), (-67, 45), (-68.5, 44.2), (-70, 43.7), (-70.6, 42.6),
    (-70, 41.8), (-70, 41.6), (-71.5, 41.4), (-73.8, 40.6), (-74, 40), (-74.9, 38.9), (-75.5, 38.5), (-76, 37),
    (-75.6, 35.2), (-76.5, 34.7), (-77.9, 33.9), (-79, 33.2), (-80, 32.6), (-81.2, 31.5), (-81.5, 30.3), (-80.6, 28.4),
    (-80, 26.7), (-80.4, 25.2), (-81.2, 25.2), (-81.8, 26.3), (-82.6, 27.8), (-82.8, 29), (-84, 30), (-85.4, 29.7),
    (-86.5, 30.4), (-88, 30.4), (-89.5, 30.2), (-89.2, 29.1), (-90.5, 29.1), (-92, 29.6), (-94, 29.6), (-95, 29.2),
    (-97, 27.8), (-97.4, 26), (-97.6, 24), (-97.8, 22.2), (-97.2, 20.6), (-96, 19.2), (-94.5, 18.2), (-92, 18.6),
    (-90.7, 19.3), (-90.4, 21), (-88, 21.5), (-86.8, 21.3), (-87.5, 19.5), (-88.2, 18), (-88.3, 16), (-87.5, 15.8),
    (-84, 15.9), (-83.2, 15), (-83.5, 12.5), (-83.7, 11), (-82, 9.2), (-79.5, 9.5), (-77.4, 8.6), (-78.3, 8),
    (-80.5, 7.4), (-82, 8.2), (-83.6, 8.5), (-85.8, 10.5), (-87.5, 13.2), (-89.5, 13.5), (-91.5, 14), (-93, 15.5),
    (-94.8, 16.2), (-96.5, 15.7), (-98.5, 16.3), (-100, 17), (-101.5, 17.8), (-104.3, 19.1), (-105.5, 20.5),
    (-105.3, 22.5), (-106.4, 23.2), (-108, 25.2), (-109.4, 26.2), (-111, 27.9), (-112.5, 29.8), (-114.7, 31.7),
    (-114.4, 30), (-113, 28.6), (-112, 27), (-110.5, 24.2), (-109.5, 23.2), (-110.3, 23.4), (-111.8, 24.5),
    (-112.2, 25.9), (-114, 27.5), (-115, 28.3), (-114.6, 29.8), (-116.6, 31.6), (-117.2, 32.7), (-118.4, 33.8),
    (-120.6, 34.6), (-121.9, 36.5), (-122.5, 37.8), (-123.8, 39.6), (-124.4, 40.4), (-124.2, 42), (-124.1, 44),
    (-124, 46.2), (-124.7, 48.4), (-123, 48.2), (-122.5, 47.5), (-122.8, 49), (-124.5, 50), (-127.5, 51),
    (-128, 52.5), (-130.5, 54.5), (-132, 56.5), (-135.3, 58.2), (-137.5, 58.6), (-140, 59.8), (-144, 60),
    (-146.5, 60.6), (-148, 60), (-150, 59.5), (-151.8, 59.2), (-154, 58), (-156.5, 56.8), (-159, 55.6),
]

ISLANDS = [
    [(-128.3, 50.8), (-125, 50.3), (-123.3, 48.3), (-124.7, 48.6), (-127, 49.8)],  # Vancouver
    [(-59.3, 47.6), (-56, 49.5), (-55.5, 51.6), (-53.6, 49.3), (-52.7, 47.5), (-53.5, 46.6), (-55.8, 47.1), (-58.5, 47.6)],
    [(-62, 66.5), (-66, 62), (-71, 62.5), (-75, 64.5), (-78, 64.5), (-74, 67), (-80, 70), (-78, 72.5), (-72, 71), (-67, 69)],
    [(-55, 64), (-50, 61), (-44, 59.8), (-42, 61), (-40, 65), (-33, 68), (-25, 71), (-22, 76), (-40, 80), (-60, 78),
     (-68, 77), (-58, 75), (-55, 70)],  # Greenland
    [(-84.9, 21.9), (-82, 23.1), (-80, 23.1), (-77, 21.8), (-74.2, 20.2), (-77.6, 19.9), (-80, 21.6), (-82.5, 22)],
    [(-74.4, 18.5), (-72.8, 19.9), (-70, 19.7), (-68.4, 18.6), (-70, 18.2), (-71.5, 17.6)],
    [(-78.3, 18.4), (-76.3, 18.2), (-76.6, 17.9), (-78.2, 18.2)],
    [(-67.2, 18.5), (-65.6, 18.4), (-65.7, 18), (-67.2, 18)],
    [(-78, 26.8), (-77, 26.6), (-77.2, 25.8), (-77.9, 26.1)], [(-78.2, 25), (-77.6, 24.2), (-78, 23.9)],
    [(-63.8, 46.6), (-62, 46.4), (-62.6, 46.1)],  # Prince Edward
    [(-155.9, 20.2), (-155, 19.5), (-155.8, 19)],
    [(-133, 54), (-131.5, 53.2), (-132.5, 52.2), (-133, 53)],  # Queen Charlotte
    [(-153.5, 58), (-152.3, 57.7), (-153.2, 57), (-154.5, 57.3)],  # Kodiak
]

LAKES = [
    [(-92.1, 46.7), (-90, 46.6), (-87.5, 46.5), (-84.6, 46.5), (-84.8, 47.9), (-86.5, 48.7), (-88.5, 48.4), (-90, 47.9)],
    [(-87.8, 41.7), (-86.7, 41.8), (-86.2, 43.5), (-86.4, 45), (-85, 45.9), (-86.8, 45.9), (-87.6, 44.6), (-87.9, 43)],
    [(-84.5, 45.9), (-83.5, 45.3), (-83.3, 44), (-82.5, 43), (-81.7, 43.4), (-81.7, 45), (-80.5, 45.5), (-81.8, 46.1)],
    [(-83.5, 41.7), (-81.6, 41.5), (-79.8, 42.2), (-78.9, 42.9), (-80.5, 42.6), (-82.5, 42)],
    [(-79.8, 43.3), (-76.3, 43.5), (-76.4, 44.2), (-77.5, 44), (-79.4, 43.7)],
    [(-97.2, 50.4), (-96.4, 51.5), (-97.5, 53.6), (-98.5, 53.4), (-97.7, 51.5)],
    [(-117, 61.2), (-111, 61.6), (-112, 62.5), (-117, 61.8)],
    [(-125, 65), (-118, 65.6), (-120, 67), (-124, 66.5)],
    [(-111.6, 58.8), (-108, 59.2), (-108.5, 59.6), (-111.5, 59.3)],  # Athabasca
]

RIVERS = [
    [(-95.2, 47.2), (-94, 46), (-93.2, 45), (-91.5, 43.5), (-91, 41.5), (-91.4, 39.5), (-90.2, 38.6), (-89.2, 37),
     (-90, 35), (-91, 33.5), (-91.3, 32), (-91.5, 31), (-90.2, 30), (-89.4, 29.2)],
    [(-111.3, 45.9), (-109, 47.8), (-104, 48), (-101, 47.3), (-100.4, 44.4), (-98, 42.8), (-96.4, 42.5), (-95.8, 40),
     (-94.6, 39.1), (-92, 38.6), (-90.2, 38.8)],
    [(-80, 40.4), (-81, 39.3), (-82.6, 38.6), (-84.5, 39.1), (-85.8, 38.3), (-87.8, 37.8), (-89.1, 37)],
    [(-106, 39), (-102, 38), (-99, 38), (-97.5, 37), (-95, 35.5), (-93, 34.8), (-91.2, 33.9)],
    [(-101, 34.7), (-97, 33.8), (-94, 33.5), (-93.5, 32), (-91.8, 31)],
    [(-106.6, 37.8), (-106.7, 35), (-107, 32.3), (-106.4, 31.7), (-104.4, 29.6), (-103, 29), (-101.4, 29.8),
     (-99.5, 27.6), (-97.2, 25.9)],
    [(-106, 40), (-109.5, 38.5), (-111.5, 36.9), (-113.8, 36.1), (-114.6, 34), (-114.7, 32.7), (-114.7, 31.8)],
    [(-117.5, 49), (-118.2, 46), (-121, 45.6), (-124, 46.2)],
    [(-76.4, 44.2), (-75, 45), (-73.5, 45.5), (-71.2, 46.8), (-69, 48.4)],
    [(-73.9, 42.7), (-74, 40.7)],
    [(-135, 61), (-140, 64.5), (-145, 66.5), (-152, 65), (-160, 63), (-164.5, 62.6)],
    [(-117, 61.2), (-121, 62.5), (-124, 65), (-128, 67.5), (-134.5, 68.7)],
    [(-113, 53.5), (-106, 53), (-102, 53.8), (-98.5, 53.4)],
    [(-97.2, 50.4), (-97, 47), (-96.8, 46)],  # Red River of the North
]

RANGES = [
    [(-121, 59), (-117, 54), (-114, 50), (-111, 46), (-108, 42.5), (-106.5, 39), (-105.8, 35.5), (-105.5, 33)],
    [(-68.5, 46), (-72, 44), (-74.5, 42.3), (-77, 40.8), (-79.3, 38.6), (-81.8, 36.3), (-84, 34.8)],
    [(-108, 28), (-105.5, 25), (-103, 22), (-100, 19.5)],
    [(-121.5, 48.5), (-121.7, 45), (-121.5, 41.5), (-120, 38.5), (-118.5, 36)],
    [(-152, 62.5), (-148, 63), (-144, 62.4)],
    [(-133, 61), (-130, 64), (-128, 66)],
]

# (text, longitude, latitude, size, rotation degrees, italic, strength 0..1)
LABELS = [
    ("NORTH  PACIFIC  OCEAN", -136, 33, 26, -48, True, 0.85),
    ("ATLANTIC  OCEAN", -52, 36, 26, -82, True, 0.85),
    ("GULF of MEXICO", -90.5, 25.4, 15, 0, True, 0.75),
    ("HUDSONS  BAY", -86.5, 59.5, 14, 8, True, 0.75),
    ("CARIBBEAN  SEA", -76, 15, 13, 0, True, 0.7),
    ("BAFFINS BAY", -63, 70, 12, 20, True, 0.6),
    ("C A N A D A", -76, 48.8, 15, 14, False, 0.55),
    ("L A B R A D O R", -64, 54.5, 13, 30, False, 0.5),
    ("L O U I S I A N A", -96.5, 45, 16, -2, False, 0.4),
    ("Q U I V I R A", -110.5, 41, 14, 0, False, 0.45),
    ("NEW  ALBION", -117.5, 44.5, 12, -6, False, 0.5),
    ("NEW  MEXICO", -107.5, 34.5, 12, 0, False, 0.45),
    ("N E W   S P A I N", -101, 22.5, 14, -28, False, 0.5),
    ("CALIFORNIA", -112.7, 27.2, 9, -52, False, 0.5),
    ("RUSSIAN  AMERICA", -152, 64.5, 12, 18, False, 0.45),
    ("Terra  Incognita", -112, 66, 15, 0, True, 0.35),
    ("GREENLAND", -44, 66, 13, 50, False, 0.45),
    ("Florida", -82, 28.5, 10, -60, True, 0.5),
    ("Bermudas", -64.8, 32.3, 9, 0, True, 0.5),
]


# ---- Projection ------------------------------------------------------------------------------

def raw(lon, lat):
    phi0 = math.radians(STANDARD_PARALLEL)
    n = math.sin(phi0)
    g = math.cos(phi0) / n + phi0
    rho = g - math.radians(lat)
    rho0 = g - phi0
    theta = n * math.radians(lon - CENTRAL_MERIDIAN)
    return rho * math.sin(theta), rho0 - rho * math.cos(theta)


def _frame():
    """The rectangle (in projected units) the picture covers: the continent, with sea to spare."""
    pts = [raw(lon, lat) for lon, lat in MAINLAND] + [raw(-168, 72), raw(-52, 72), raw(-80, 6), raw(-120, 12)]
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    left, right, bottom, top = min(xs), max(xs), min(ys), max(ys)
    pad = 0.04 * (right - left)
    left, right, bottom, top = left - pad, right + pad * 2.2, bottom - pad, top + pad * 0.2
    # Grow the short side to the picture's shape.
    want = W / H
    if (right - left) / (top - bottom) < want:
        grow = (want * (top - bottom) - (right - left)) / 2
        left, right = left - grow, right + grow
    else:
        grow = ((right - left) / want - (top - bottom)) / 2
        top, bottom = top + grow, bottom - grow
    return left, top, right, bottom


LEFT, TOP, RIGHT, BOTTOM = _frame()


def px(lon, lat):
    x, y = raw(lon, lat)
    return (x - LEFT) / (RIGHT - LEFT) * W, (TOP - y) / (TOP - BOTTOM) * H


def projection():
    return dict(centralMeridian=CENTRAL_MERIDIAN, standardParallel=STANDARD_PARALLEL,
                left=LEFT, top=TOP, right=RIGHT, bottom=BOTTOM)


# ---- Painting helpers ------------------------------------------------------------------------

def _fill(poly):
    """A boolean mask of the pixels inside a polygon given in pixels (even-odd rule)."""
    pts = np.array(poly, np.float64)
    ys = np.arange(H) + 0.5
    xs = np.arange(W) + 0.5
    mask = np.zeros((H, W), bool)
    x0, y0 = pts[:, 0], pts[:, 1]
    x1, y1 = np.roll(x0, -1), np.roll(y0, -1)
    for ax, ay, bx, by in zip(x0, y0, x1, y1):
        if ay == by:
            continue
        lo, hi = min(ay, by), max(ay, by)
        rows = (ys >= lo) & (ys < hi)
        if not rows.any():
            continue
        r = np.nonzero(rows)[0]
        cross = ax + (ys[r] - ay) * (bx - ax) / (by - ay)
        mask[r] ^= xs[None, :] < cross[:, None]
    return mask


def _wobble(points, amount, seed):
    """Projects a lon/lat line to pixels, subdivides it and roughens it a touch, like a hand-cut plate."""
    rng = np.random.default_rng(seed)
    out = []
    pix = [px(*p) for p in points]
    for (ax, ay), (bx, by) in zip(pix, pix[1:] + pix[:1]):
        steps = max(1, int(math.hypot(bx - ax, by - ay) / 4))
        for k in range(steps):
            t = k / steps
            out.append((ax + (bx - ax) * t + rng.normal(0, amount), ay + (by - ay) * t + rng.normal(0, amount)))
    return out


def _noise(scale, seed):
    """Smooth value noise in 0..1 with features about ``scale`` pixels across."""
    rng = np.random.default_rng(seed)
    gh, gw = H // scale + 3, W // scale + 3
    grid = rng.random((gh, gw))
    yy = np.arange(H) / scale
    xx = np.arange(W) / scale
    y0, x0 = yy.astype(int), xx.astype(int)
    fy, fx = (yy - y0)[:, None], (xx - x0)[None, :]
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
    a = grid[y0][:, x0]
    b = grid[y0][:, x0 + 1]
    c = grid[y0 + 1][:, x0]
    d = grid[y0 + 1][:, x0 + 1]
    return a * (1 - fx) * (1 - fy) + b * fx * (1 - fy) + c * (1 - fx) * fy + d * fx * fy


class Plate:
    """The picture being engraved: paper colour, and ink laid on top with a strength per pixel."""

    def __init__(self):
        self.paper = np.tile(PAPER, (H, W, 1))
        self.ink = np.zeros((H, W), np.float32)

    def dot(self, x, y, strength):
        xi, yi = int(x), int(y)
        if 0 <= xi < W and 0 <= yi < H:
            self.ink[yi, xi] = max(self.ink[yi, xi], strength)

    def line(self, a, b, strength, width=1):
        (ax, ay), (bx, by) = a, b
        steps = max(1, int(math.hypot(bx - ax, by - ay) * 2))
        for k in range(steps + 1):
            t = k / steps
            x, y = ax + (bx - ax) * t, ay + (by - ay) * t
            self.dot(x, y, strength)
            if width > 1:
                self.dot(x + 0.7, y + 0.7, strength * 0.8)

    def path(self, points, strength, width=1, closed=False):
        pts = points + points[:1] if closed else points
        for a, b in zip(pts, pts[1:]):
            self.line(a, b, strength, width)

    def image(self):
        ink = self.ink[..., None]
        rgb = self.paper * (1 - ink) + INK * ink
        out = np.zeros((H, W, 4), np.uint8)
        out[..., :3] = np.clip(rgb + 0.5, 0, 255)
        out[..., 3] = 255
        return out


# ---- The map ---------------------------------------------------------------------------------

def paint():
    plate = Plate()
    rng = np.random.default_rng(1800)

    # Paper: mottled, darker toward the edges, with a few foxing spots and the fold creases.
    mottle = _noise(90, 1) * 0.6 + _noise(25, 2) * 0.3 + _noise(6, 3) * 0.1
    yy, xx = np.mgrid[0:H, 0:W]
    edge = np.minimum(np.minimum(xx, W - 1 - xx), np.minimum(yy, H - 1 - yy)) / 80.0
    vignette = np.clip(edge, 0, 1) ** 0.5
    shade = 0.84 + 0.14 * mottle + 0.06 * vignette
    plate.paper *= shade[..., None]
    plate.paper[..., 2] *= 0.96 + 0.04 * vignette  # yellower at the edges
    for _ in range(14):
        cx, cy, r = rng.uniform(0, W), rng.uniform(0, H), rng.uniform(4, 22)
        d = np.hypot(xx - cx, yy - cy) / r
        spot = np.clip(1 - d, 0, 1) ** 1.5 * rng.uniform(0.04, 0.12)
        plate.paper *= (1 - spot[..., None] * np.array([0.3, 0.5, 0.9]))
    for fold in (W // 2,):
        plate.paper[:, fold - 1] *= 0.9
        plate.paper[:, fold] *= 1.05
    for fold in (H // 2,):
        plate.paper[fold - 1, :] *= 0.9
        plate.paper[fold, :] *= 1.05

    # Land and water.
    land = _fill(_wobble(MAINLAND, 0.6, 10))
    for i, island in enumerate(ISLANDS):
        land |= _fill(_wobble(island, 0.4, 20 + i))
    for i, lake in enumerate(LAKES):
        land &= ~_fill(_wobble(lake, 0.3, 40 + i))
    water = ~land
    # Land a shade warmer than the sea.
    plate.paper[land] *= np.array([1.0, 0.985, 0.94])

    # Distance from the shore, out to sea, for water-lining; and in on land, for the coastal wash.
    def reach(start, limit):
        dist = np.full((H, W), 99, np.int32)
        frontier = start.copy()
        dist[frontier] = 0
        grown = frontier
        for d in range(1, limit + 1):
            grown = grown | np.roll(grown, 1, 0) | np.roll(grown, -1, 0) | np.roll(grown, 1, 1) | np.roll(grown, -1, 1)
            new = grown & (dist == 99)
            dist[new] = d
        return dist

    sea_dist = reach(land, 14)
    land_dist = reach(water, 6)
    for d, strength in ((2, 0.5), (4, 0.36), (7, 0.24), (11, 0.13)):
        ring = (sea_dist == d) & water
        plate.ink = np.where(ring, np.maximum(plate.ink, strength), plate.ink)
    wash = land & (land_dist <= 5)
    tint = np.clip(1 - (land_dist - 1) / 5, 0, 1)[..., None] * 0.22
    plate.paper = np.where(wash[..., None], plate.paper * (1 - tint) + np.array([168, 176, 118]) * tint, plate.paper)
    shore = land & (land_dist == 1)
    plate.ink = np.where(shore, np.maximum(plate.ink, 0.92), plate.ink)

    # Graticule: parallels every 10 degrees, meridians every 10, dotted.
    for lat in range(10, 81, 10):
        pts = [px(lon, lat) for lon in np.arange(-180, -20, 0.5)]
        for i, (x, y) in enumerate(pts):
            if i % 4 < 2:
                plate.dot(x, y, 0.3)
    for lon in range(-180, -19, 10):
        pts = [px(lon, lat) for lat in np.arange(0, 85, 0.25)]
        for i, (x, y) in enumerate(pts):
            if i % 4 < 2:
                plate.dot(x, y, 0.3)
    # The tropic, dashed longer.
    for i, lon in enumerate(np.arange(-180, -20, 0.5)):
        if i % 8 < 5:
            plate.dot(*px(lon, 23.44), 0.4)

    # Rivers.
    for i, river in enumerate(RIVERS):
        plate.path(_open(river, 60 + i), 0.75)

    # Mountains: little hills, lit from the left, hatched on the right.
    for i, ridge in enumerate(RANGES):
        for (x, y) in _spaced(_open(ridge, 80 + i), 9, rng):
            _hill(plate, x, y, rng.uniform(3.5, 5.5))

    # The frame: a double rule, with a scale of alternating bars between.
    for inset, strength in ((3, 0.95), (11, 0.85)):
        plate.path([(inset, inset), (W - 1 - inset, inset), (W - 1 - inset, H - 1 - inset), (inset, H - 1 - inset)],
                   strength, closed=True)
    for x in range(4, W - 4):
        if (x // 30) % 2 == 0:
            for y in list(range(4, 11)) + list(range(H - 11, H - 4)):
                plate.ink[y, x] = max(plate.ink[y, x], 0.55)
    for y in range(4, H - 4):
        if (y // 30) % 2 == 0:
            for x in list(range(4, 11)) + list(range(W - 11, W - 4)):
                plate.ink[y, x] = max(plate.ink[y, x], 0.55)

    # The cartouche, an engraved oval, and the compass rose.
    cx, cy = 190, H - 120
    _oval(plate, cx, cy, 150, 64)
    rose = px(-49, 25)
    _rose(plate, rose[0], rose[1], 48)

    img = plate.image()
    text = _letters(LABELS, cartouche=(cx, cy))
    return s.over(text, img)


def _open(points, seed):
    """A projected, roughened line that isn't closed back on itself."""
    rng = np.random.default_rng(seed)
    pix = [px(*p) for p in points]
    out = []
    for (ax, ay), (bx, by) in zip(pix, pix[1:]):
        steps = max(1, int(math.hypot(bx - ax, by - ay) / 3))
        for k in range(steps):
            t = k / steps
            out.append((ax + (bx - ax) * t + rng.normal(0, 0.3), ay + (by - ay) * t + rng.normal(0, 0.3)))
    out.append(pix[-1])
    return out


def _spaced(points, gap, rng):
    """Points along a line about ``gap`` pixels apart, jittered."""
    out, carried = [], 0.0
    for (ax, ay), (bx, by) in zip(points, points[1:]):
        seg = math.hypot(bx - ax, by - ay)
        while carried < seg:
            t = carried / seg
            out.append((ax + (bx - ax) * t + rng.normal(0, 1.5), ay + (by - ay) * t + rng.normal(0, 1.2)))
            carried += gap
        carried -= seg
    return out


def _hill(plate, x, y, size):
    top = (x, y - size)
    plate.line((x - size, y), top, 0.85)
    plate.line(top, (x + size, y), 0.85)
    for k in range(1, int(size)):
        t = k / size
        plate.line((x + size * t * 0.2, y - size * (1 - t) + 1), (x + size * t, y), 0.35)


def _oval(plate, cx, cy, rx, ry):
    yy, xx = np.mgrid[0:H, 0:W]
    d = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2
    inside = d < 1
    plate.ink[inside] = 0
    plate.paper[inside] = plate.paper[inside] * 0.3 + PAPER * 1.03 * 0.7
    for scale, strength in ((1.0, 0.95), (0.93, 0.6)):
        for k in range(720):
            a = k / 720 * math.tau
            plate.dot(cx + math.cos(a) * rx * scale, cy + math.sin(a) * ry * scale, strength)


def _rose(plate, cx, cy, r):
    for k in range(360):
        a = k / 360 * math.tau
        plate.dot(cx + math.cos(a) * r * 0.62, cy + math.sin(a) * r * 0.62, 0.7)
        plate.dot(cx + math.cos(a) * r * 0.56, cy + math.sin(a) * r * 0.56, 0.4)
    for i in range(16):
        a = i / 16 * math.tau - math.pi / 2
        length = r if i % 4 == 0 else r * 0.62 if i % 2 == 0 else r * 0.42
        tip = (cx + math.cos(a) * length, cy + math.sin(a) * length)
        for side in (-1, 1):
            b = a + side * (0.22 if i % 4 == 0 else 0.3)
            base = (cx + math.cos(b) * length * 0.18, cy + math.sin(b) * length * 0.18)
            plate.line(base, tip, 0.9)
            # Shade one half of each point.
            if side == 1:
                for t in np.linspace(0, 1, 12):
                    p = (base[0] + (cx - base[0]) * t, base[1] + (cy - base[1]) * t)
                    plate.line(p, tip, 0.55)
    # A fleur-de-lis stand-in: a small diamond at north.
    nx, ny = cx, cy - r - 6
    plate.path([(nx, ny - 5), (nx + 3, ny), (nx, ny + 3), (nx - 3, ny)], 0.9, closed=True)


# ---- Lettering -------------------------------------------------------------------------------

def _font(italic):
    folder = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "Fonts")
    for name in (("timesi.ttf", "georgiai.ttf") if italic else ("times.ttf", "georgia.ttf")):
        path = os.path.join(folder, name)
        if os.path.exists(path):
            return s.bpy.data.fonts.load(path, check_existing=True)
    return None  # Blender's own


def _letters(labels, cartouche):
    """Renders the lettering in Blender (anti-aliased, unlike the sprites) as an RGBA layer."""
    bpy = s.bpy
    s.clear_subject()
    for obj in list(bpy.data.objects):
        if obj.type == "FONT":
            bpy.data.objects.remove(obj, do_unlink=True)
    scene = bpy.context.scene
    old = (scene.render.filter_size, scene.eevee.taa_render_samples, scene.camera.rotation_euler.copy(),
           scene.camera.location.copy(), scene.camera.data.ortho_scale)
    scene.render.filter_size = 1.2
    scene.eevee.taa_render_samples = 16
    cam = scene.camera
    cam.rotation_euler = (0, 0, 0)
    cam.location = (W / 2, H / 2, 50)
    cam.data.ortho_scale = W
    cam.data.clip_end = 200
    scene.render.resolution_x, scene.render.resolution_y = W, H

    def write(text, x, y, size, angle, italic, strength):
        curve = bpy.data.curves.new("label", "FONT")
        curve.body = text
        font = _font(italic)
        if font is not None:
            curve.font = font
        curve.size = size
        curve.align_x = "CENTER"
        curve.align_y = "CENTER"
        obj = bpy.data.objects.new("label", curve)
        scene.collection.objects.link(obj)
        obj.location = (x, H - y, 0)
        obj.rotation_euler = (0, 0, math.radians(angle))
        tone = 1 - strength
        colour = tuple(int(c) for c in (INK * (1 - tone) + PAPER * tone))
        obj.data.materials.append(s.material("#%02x%02x%02x" % colour, glow=True))

    for text, lon, lat, size, angle, italic, strength in labels:
        x, y = px(lon, lat)
        write(text, x, y, size, angle, italic, strength)
    cx, cy = cartouche
    write("A MAP", cx, cy - 34, 13, 0, True, 0.9)
    write("of", cx, cy - 20, 11, 0, True, 0.9)
    write("THE TALL COUNTRY", cx, cy - 2, 21, 0, False, 1.0)
    write("from the latest Tellings", cx, cy + 20, 12, 0, True, 0.9)
    write("1800", cx, cy + 36, 11, 0, False, 0.8)

    path = os.path.join(s._tmp, "letters.png")
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(path, check_existing=False)
    pixels = np.empty(W * H * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    out = (pixels.reshape(H, W, 4)[::-1] * 255 + 0.5).astype(np.uint8)

    scene.render.filter_size, scene.eevee.taa_render_samples = old[0], old[1]
    cam.rotation_euler, cam.location, cam.data.ortho_scale = old[2], old[3], old[4]
    for obj in list(bpy.data.objects):
        if obj.type == "FONT":
            bpy.data.objects.remove(obj, do_unlink=True)
    return out
