"""
Act cards: the picture behind Tess's narration between acts. Old Tess sits on a log by a campfire
at night, telling the story to two children, under the pines.
"""
import math

import numpy as np

from . import stage as s
from . import people

W, H = 320, 120


def campfire():
    s.clear_subject()
    bark = s.material("#5a3a22")
    # Ground, pines behind, and the fire.
    s.cylinder((0, 0.6, -0.02), 3.6, 0.04, s.material("#2e3a24"), segments=40)
    for x, y, h in ((-2.8, 2.6, 2.4), (-1.6, 3.1, 2.8), (0.2, 3.3, 3.0), (1.8, 2.9, 2.6), (3.0, 2.4, 2.2), (-3.6, 1.6, 2.0)):
        s.cylinder((x, y, h / 2), 0.7, h, s.material("#24402e", pattern=("clumps", "#1c3424", 5.0, 0.55)), radius_top=0.0, segments=10)
        s.cylinder((x, y, 0.15), 0.1, 0.3, bark)
    stone = s.material("#7a746a")
    for i in range(9):
        a = i / 9 * math.tau
        s.blob((0.34 * math.cos(a), 0.34 * math.sin(a), 0.05), 0.08, stone, seed=i, lumps=0.2, smooth=False, subdivisions=1)
    for a in (0.3, 1.9, 3.5):
        s.limb((0.26 * math.cos(a), 0.26 * math.sin(a), 0.04), (-0.05 * math.cos(a), -0.05 * math.sin(a), 0.24), 0.05, bark)
    s.ball((0, 0, 0.24), (0.18, 0.18, 0.3), s.material("#e8701e", glow=True))
    s.ball((0, -0.03, 0.28), (0.12, 0.12, 0.24), s.material("#f8c040", glow=True))
    s.ball((0, -0.05, 0.26), (0.06, 0.06, 0.13), s.material("#fff0b0", glow=True))

    # Tess on a log to the left, telling it with one hand up.
    s.cylinder((-1.15, 0.0, 0.12), 0.13, 0.9, bark, rotation=(math.pi / 2, 0, 0))
    tess = people.build(people.LOOKS["old_tess"])
    rigs = [tess]
    tess["root"].location = (-1.2, 0.0, 0.0)
    tess["root"].rotation_euler = (0, 0, math.pi / 2)
    people.sit(tess, seat=0.25)
    people.rot(tess["arm_r"], x=-1.5, y=-0.3)
    people.rot(tess["elbow_r"], x=-0.6)
    people.rot(tess["neck"], x=-0.1, z=-0.2)

    # Two children on the ground across the fire, listening.
    for (x, y, lean) in ((0.95, -0.55, 0.1), (1.35, 0.45, -0.08)):
        kid = people.build(people.LOOKS["kid"])
        rigs.append(kid)
        kid["root"].location = (x, y, 0.0)
        kid["root"].rotation_euler = (0, 0, -math.pi / 2)
        people.sit(kid, seat=0.08)
        people.rot(kid["waist"], x=0.15 + lean)
        people.rot(kid["arm_l"], x=-1.0)
        people.rot(kid["arm_r"], x=-1.0)

    # Nobody on the card is casting or fighting.
    for rig in rigs:
        for parts in rig["extras"].values():
            for part in parts:
                part.hide_render = True
    anchor = (W / 2, H - 22)
    img = s.render(W, H, anchor, scale=1.25, elevation=people.ELEVATION)
    img = s.outline(img)
    return _night(img, (anchor[0], anchor[1] - 10))


def _night(img, fire):
    """Darkens everything but what the fire reaches, cool in the shadows and warm in the light."""
    yy, xx = np.mgrid[0:H, 0:W]
    d = np.hypot(xx - fire[0], (yy - fire[1]) * 1.4)
    light = np.clip(1 - d / 150, 0, 1) ** 1.3
    rgb = img[..., :3].astype(np.float32)
    cool = np.array([0.42, 0.46, 0.75])
    warm = np.array([1.15, 0.98, 0.78])
    lit = rgb * (cool + (warm - cool) * light[..., None]) * (0.45 + 0.75 * light[..., None])
    sky = np.zeros_like(rgb)
    t = (yy / H)[..., None]
    sky[:] = np.array([10, 9, 24]) * (1 - t) + np.array([28, 24, 40]) * t
    rng = np.random.default_rng(7)
    for _ in range(60):
        x, y = int(rng.integers(0, W)), int(rng.integers(0, H // 2))
        sky[y, x] = (200, 200, 220) if rng.random() < 0.7 else (150, 150, 180)
    a = img[..., 3:4].astype(np.float32) / 255
    out = np.zeros((H, W, 4), np.uint8)
    out[..., :3] = np.clip(lit * a + sky * (1 - a), 0, 255).astype(np.uint8)
    out[..., 3] = 255
    return out
