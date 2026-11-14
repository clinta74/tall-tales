"""
Act IV: the Great Plains and Pecos country. Critters (hoop snakes, dust devils, sidehill gougers,
the Printed Storm, the Corralled Cyclone), props (a windmill, almanac posts, the Almanac Press's
machines, lasso posts, a chuckwagon, Sue's catfish, the press wagon from the flashback) and the
saguaro object tile.
"""
import math

import numpy as np

from . import stage as s
from .people import joint, rot, shift
from . import critters


# ---- Critters ---------------------------------------------------------------------------------

def hoop_snake():
    """A hoop snake: it takes its tail in its mouth and rolls at you, stinger first."""
    scales = s.material("#a8783a", pattern=("stripes", "#6a4a24", 26, 0.55))
    belly = s.material("#e0c890")
    dark = s.material("#1a1210")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    r = 0.27
    hoop = joint("hoop", (0, 0, r + 0.03), body)
    n = 22
    for i in range(n):
        a = 2 * math.pi * i / n
        # A gap at the top where the head bites down on the tail.
        if i in (0, 1):
            continue
        y, z = r * math.sin(a), r + 0.03 + r * math.cos(a)
        thick = 0.085 if 3 < i < n - 3 else 0.07
        # Fat across, so it still reads as a snake rolling straight at you.
        s.ball((0, y, z), (thick * 1.5, thick, thick), scales if i % 2 else belly, hoop)
    # The head, mouth round the tail, and the stinger sticking out the back.
    s.ball((0, 0.05, 2 * r + 0.06), (0.085, 0.11, 0.075), scales, hoop)
    for x in (-0.045, 0.045):
        s.ball((x, -0.01, 2 * r + 0.11), 0.022, s.material("#f0e040", glow=True), hoop)
    s.limb((0, -0.05, 2 * r + 0.02), (0, -0.2, 2 * r + 0.06), 0.03, s.material("#e8dcc0"), hoop, end_radius=0.004)
    root.scale = (1.5, 1.5, 1.5)

    def roll(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        if anim == "idle":
            rot(rig["hoop"], x=0.12 * math.sin(p))
            shift(rig["body"], dz=0.01 * abs(math.sin(p)))
        elif anim == "walk":
            rot(rig["hoop"], x=-p)
        elif anim == "attack":
            rot(rig["hoop"], x=-[0.4, 1.4, 2.6, 3.4][frame])
            shift(rig["body"], dy=[0.06, -0.14, -0.24, -0.1][frame])
        elif anim == "cast":
            shift(rig["body"], dz=0.05 * frame)
        elif anim == "hurt":
            rot(rig["body"], z=0.35)
        elif anim == "down":
            rot(rig["body"], y=math.pi / 2)
            shift(rig["body"], dz=0.04)

    return dict(root=root, body=body, hoop=hoop), roll


def dust_devil():
    """A dust devil: a spinning funnel of dust with a tumbleweed caught in it and two hot eyes."""
    dust = s.material("#b8946a", pattern=("stripes", "#8a6a48", 14, 0.5))
    pale = s.material("#d4b48a", pattern=("stripes", "#b8946a", 14, 0.5))
    weed = s.material("#8a6a3a", pattern=("clumps", "#6a5028", 9.0, 0.55))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    swirl = joint("swirl", (0, 0, 0), body)
    for i in range(6):
        z = 0.06 + i * 0.1
        rad = 0.05 + i * 0.045
        s.cylinder((0.02 * math.sin(i), 0, z + 0.05), rad, 0.1, dust if i % 2 else pale, swirl, radius_top=rad + 0.04, segments=14)
    s.blob((0.18, -0.06, 0.42), 0.1, weed, swirl, seed=4, lumps=0.4)
    s.box((-0.2, -0.05, 0.55), (0.12, 0.01, 0.09), s.material("#f0ead8"), swirl)  # a page caught in it
    head = joint("head", (0, 0, 0.55), body)
    for x in (-0.07, 0.07):
        s.ball((x, -0.27, 0.55), 0.035, s.material("#ff8030", glow=True), head)
    root.scale = (1.25, 1.25, 1.25)

    def spin(rig, anim, frame, frames):
        rig["body"].scale = (1, 1, 1)
        rot(rig["swirl"], z=frame * 0.8)
        p = 2 * math.pi * frame / max(1, frames)
        if anim == "idle":
            shift(rig["body"], dx=0.02 * math.sin(p))
        elif anim == "walk":
            rot(rig["body"], x=-0.18)
            shift(rig["body"], dx=0.03 * math.sin(p))
        elif anim == "attack":
            rig["body"].scale = (1 + 0.12 * frame, 1 + 0.12 * frame, 1)
        elif anim == "cast":
            shift(rig["body"], dz=0.04 * frame)
        elif anim == "hurt":
            rot(rig["body"], y=0.3)
        elif anim == "down":
            rig["body"].scale = (1.5, 1.5, 0.25)

    return dict(root=root, body=body, swirl=swirl, head=head), spin


def sidehill_gouger():
    """A sidehill gouger: a shaggy, horned hill critter with the legs on one side shorter than the other."""
    fur = s.material("#7a5a3a", pattern=("clumps", "#5a4028", 7.0, 0.55))
    horn = s.material("#e0d4b0")
    hoof = s.material("#2a1e16")
    root = joint("root", (0, 0, 0))
    # Leaning over on its short side; a plain pivot, so posing doesn't straighten it up.
    tilt = s.pivot("tilt", (0, 0, 0.04), root)
    body = joint("body", (0, 0, 0), tilt)
    s.ball((0, 0.02, 0.3), (0.2, 0.3, 0.17), fur, body)
    head = joint("head", (0, -0.28, 0.36), body)
    s.ball((0, -0.36, 0.38), (0.12, 0.13, 0.11), fur, head)
    s.ball((0, -0.47, 0.33), (0.06, 0.05, 0.05), s.material("#3a2a20"), head)
    for x in (-1, 1):
        s.limb((0.07 * x, -0.33, 0.47), (0.17 * x, -0.28, 0.6), 0.03, horn, head, end_radius=0.01)
        s.ball((0.055 * x, -0.45, 0.42), 0.022, s.material("#ffd040", glow=True), head)
    tail = joint("tail", (0, 0.3, 0.34), body)
    s.limb((0, 0.3, 0.34), (0, 0.4, 0.28), 0.03, fur, tail)
    # Short legs on the left, long on the right: made for walking round a hill one way only.
    legs = critters._legs(body, {"fl": (-0.12, -0.15, 0.2), "bl": (-0.12, 0.17, 0.2)}, 0.12, 0.04, fur, hoof)
    legs.update(critters._legs(body, {"fr": (0.12, -0.15, 0.2), "br": (0.12, 0.17, 0.2)}, 0.2, 0.04, fur, hoof))
    tilt.rotation_euler = (0, -0.18, 0)  # after building, so the parts take it on
    root.scale = (1.35, 1.35, 1.35)
    return dict(root=root, body=body, head=head, tail=tail, legs=legs, lie=0.12), critters.beast


def printed_storm():
    """The Printed Storm: a thunderhead stuck full of almanac pages, raining ink and throwing lightning."""
    cloud = s.material("#5a5868", pattern=("clumps", "#3e3c4c", 5.0, 0.55))
    light = s.material("#8a8898", pattern=("clumps", "#6a687a", 5.0, 0.55))
    page = s.material("#f0ead8")
    ink = s.material("#1a1620")
    bolt = s.material("#fff4a0", glow=True)
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0.0), root)
    for i, (x, y, z, r) in enumerate(((0, 0, 0.62, 0.3), (-0.26, 0.04, 0.56, 0.22), (0.27, 0.02, 0.55, 0.22),
                                      (-0.12, 0.08, 0.8, 0.22), (0.14, 0.06, 0.82, 0.2))):
        s.blob((x, y, z), r, light if i % 2 else cloud, body, seed=31 + i, lumps=0.3)
    head = joint("head", (0, 0, 0.6), body)
    for x in (-0.1, 0.1):
        s.ball((x, -0.27, 0.62), (0.05, 0.02, 0.03), s.material("#fff0a0", glow=True), head)
    pages = []
    for i, a in enumerate(np.linspace(0, 2 * math.pi, 7)[:-1]):
        p = joint(f"page{i}", (0.42 * math.cos(a), 0.3 * math.sin(a), 0.5 + 0.1 * math.sin(3 * a)), body)
        s.box((0.42 * math.cos(a), 0.3 * math.sin(a), 0.5 + 0.1 * math.sin(3 * a)), (0.1, 0.01, 0.13), page, p)
        s.box((0.42 * math.cos(a), 0.3 * math.sin(a) - 0.006, 0.52 + 0.1 * math.sin(3 * a)), (0.07, 0.005, 0.015), ink, p)
        pages.append(p)
    bolts = []
    for x in (-0.15, 0.12):
        b = joint(f"bolt{x}", (x, -0.05, 0.4), body)
        s.limb((x, -0.05, 0.4), (x + 0.08, -0.06, 0.24), 0.02, bolt, b)
        s.limb((x + 0.08, -0.06, 0.24), (x - 0.02, -0.07, 0.1), 0.02, bolt, b)
        s.limb((x - 0.02, -0.07, 0.1), (x + 0.04, -0.08, 0.0), 0.018, bolt, b)
        bolts.append(b)
    drops = [s.ball((x, y, 0.2), (0.012, 0.012, 0.04), ink, body) for x, y in ((-0.3, 0), (-0.05, 0.05), (0.2, -0.02), (0.32, 0.06))]

    def storm(rig, anim, frame, frames):
        rig["body"].scale = (1, 1, 1)
        p = 2 * math.pi * frame / max(1, frames)
        for i, pg in enumerate(rig["pages"]):
            rot(pg, z=0.3 * math.sin(p + i), x=0.4 * math.cos(p + i))
        for b in rig["bolts"]:
            b.hide_render = True
        for i, d in enumerate(rig["drops"]):
            d.hide_render = (frame + i) % 2 == 0
        shift(rig["body"], dz=0.1 + 0.02 * math.sin(p))
        if anim == "attack":
            for b in rig["bolts"]:
                b.hide_render = frame not in (1, 2)
            shift(rig["body"], dy=[0.04, -0.08, -0.12, -0.04][frame])
        elif anim == "cast":
            for b in rig["bolts"]:
                b.hide_render = False
        elif anim == "walk":
            rot(rig["body"], x=-0.1)
        elif anim == "hurt":
            rot(rig["body"], y=0.2)
        elif anim == "down":
            rig["body"].scale = (1.3, 1.3, 0.35)
            shift(rig["body"], dz=-0.15)

    return dict(root=root, body=body, head=head, pages=pages, bolts=bolts, drops=drops), storm


def corralled_cyclone():
    """The Corralled Cyclone: a twister bound in Quill's steel bands, with chains hanging off it."""
    wind = s.material("#8a8478", pattern=("stripes", "#625c54", 12, 0.5))
    pale = s.material("#aaa498", pattern=("stripes", "#86806e", 12, 0.5))
    steel = s.material("#4a4c58")
    rivet = s.material("#c8ccd4")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    funnel = joint("funnel", (0, 0, 0), body)
    for i in range(9):
        z = 0.05 + i * 0.12
        rad = 0.05 + (i / 8) ** 1.4 * 0.42
        s.cylinder((0.03 * math.sin(i * 0.9), 0, z + 0.06), rad, 0.12, wind if i % 2 else pale, funnel,
                   radius_top=rad + 0.04, segments=16)
    for z, rad in ((0.42, 0.18), (0.78, 0.33)):
        s.cylinder((0, 0, z), rad + 0.03, 0.05, steel, body, segments=16)
        for a in np.linspace(0, math.pi, 5):
            s.ball(((rad + 0.03) * math.cos(a), -(rad + 0.03) * math.sin(a), z), 0.015, rivet, body)
    for x in (-1, 1):
        # Broken chains, flung out sideways by the wind.
        s.limb((0.21 * x, 0, 0.42), (0.42 * x, -0.04, 0.5), 0.02, steel, body)
        s.limb((0.36 * x, 0, 0.78), (0.6 * x, -0.04, 0.9), 0.02, steel, body)
    # Storm cloud boiling off the top of the funnel.
    for i, (x, y, z, r) in enumerate(((0, 0.02, 1.16, 0.34), (-0.3, 0.05, 1.12, 0.22), (0.3, 0.04, 1.13, 0.22))):
        s.blob((x, y, z), r, s.material("#6a6670", pattern=("clumps", "#4e4a56", 5.0, 0.55)), funnel, seed=61 + i, lumps=0.3)
    head = joint("head", (0, 0, 0.9), body)
    for x in (-0.12, 0.12):
        s.ball((x, -0.36, 0.92), (0.05, 0.02, 0.035), s.material("#a0e0ff", glow=True), head)
    debris = [s.box((0.5 * math.cos(a), 0.4 * math.sin(a), 0.3 + 0.6 * (a / 6.3)), (0.06, 0.06, 0.02), s.material("#7a5a3a"), funnel)
              for a in (0.4, 2.1, 3.7, 5.2)]

    def twist(rig, anim, frame, frames):
        rig["body"].scale = rig["funnel"].scale = (1, 1, 1)
        rot(rig["funnel"], z=frame * 0.7)
        p = 2 * math.pi * frame / max(1, frames)
        if anim == "idle":
            rot(rig["body"], y=0.05 * math.sin(p))
        elif anim == "walk":
            rot(rig["body"], x=-0.12, y=0.06 * math.sin(p))
        elif anim == "attack":
            rig["funnel"].scale = (1 + 0.1 * frame, 1 + 0.1 * frame, 1)
            rot(rig["body"], x=-0.1 * frame)
        elif anim == "cast":
            rig["funnel"].scale = (1.2, 1.2, 1)
        elif anim == "hurt":
            rot(rig["body"], y=0.25)
        elif anim == "down":
            rig["body"].scale = (1.4, 1.4, 0.3)

    return dict(root=root, body=body, funnel=funnel, head=head, debris=debris), twist


BUILDERS = {
    "hoop_snake": hoop_snake,
    "dust_devil": dust_devil,
    "sidehill_gouger": sidehill_gouger,
    "printed_storm": printed_storm,
    "corralled_cyclone": corralled_cyclone,
}


# ---- Objects and props -----------------------------------------------------------------------

def _finish(img, anchor, shadow=None):
    img = s.outline(img)
    if shadow:
        img = s.ground_shadow(img, (anchor[0] + 2, anchor[1] + 1), shadow)
    return img


WOOD = ("#8a6440", "#6a4a2c")
CEDAR = ("#9a6a44", "#7a4e30")


def _wood(pair=WOOD, bands=22):
    return s.material(pair[0], pattern=("stripes", pair[1], bands, 0.6))


def windmill(seed=80):
    """A plains windmill: a lattice tower, a wheel of slats, and a tail vane. 64x112 on (32, 104)."""
    s.clear_subject()
    wood = _wood()
    steel = s.material("#9aa0a8")
    for x in (-0.3, 0.3):
        for y in (-0.2, 0.2):
            s.limb((x, y, 0.0), (x * 0.25, y * 0.25, 2.1), 0.03, wood)
    for z in (0.5, 1.1, 1.6):
        k = 1 - z / 2.1 * 0.75
        s.box((0, -0.2 * k, z), (0.62 * k, 0.03, 0.03), wood)
        s.box((0, 0.2 * k, z), (0.62 * k, 0.03, 0.03), wood)
    s.box((0, 0, 2.15), (0.16, 0.3, 0.12), steel)
    for a in np.linspace(0, 2 * math.pi, 13)[:-1]:
        s.box((0.45 * math.cos(a), -0.2, 2.2 + 0.45 * math.sin(a)), (0.08, 0.02, 0.38), s.material("#d8d4c8"),
              rotation=(0, -a + math.pi / 2, 0))
    s.cylinder((0, -0.22, 2.2), 0.08, 0.05, steel, rotation=(math.pi / 2, 0, 0))
    s.box((0, 0.45, 2.2), (0.02, 0.4, 0.26), s.material("#c83a2a"))  # tail vane
    s.box((0.3, -0.1, 0.12), (0.2, 0.2, 0.24), s.material("#7a7a80"))  # the pump
    anchor = (32, 104)
    return _finish(s.render(64, 112, anchor), anchor, shadow=(22, 6)), anchor


def weathervane(seed=81):
    """A weathervane on a post: a rooster and an arrow over N, S, E and W. 32x56 on (16, 48)."""
    s.clear_subject()
    iron = s.material("#3a3a42")
    s.limb((0, 0, 0), (0, 0, 1.1), 0.03, _wood())
    s.box((0, 0, 1.12), (0.5, 0.03, 0.03), iron)
    s.box((0, 0, 1.12), (0.03, 0.5, 0.03), iron)
    s.box((0.24, -0.02, 1.25), (0.3, 0.02, 0.03), iron)
    s.box((0.4, -0.02, 1.25), (0.06, 0.02, 0.1), iron)
    s.ball((0, -0.02, 1.32), (0.08, 0.02, 0.07), iron)
    s.ball((0.06, -0.02, 1.4), 0.04, s.material("#c83a2a"))
    anchor = (16, 48)
    return _finish(s.render(32, 56, anchor), anchor, shadow=(6, 2)), anchor


def almanac_post(seed=82):
    """A fence post with a page of Quill's Almanac nailed to it, so the weather can read it. 32x48 on (16, 40)."""
    s.clear_subject()
    s.box((0, 0, 0.4), (0.12, 0.12, 0.8), _wood(CEDAR))
    s.box((0, -0.07, 0.55), (0.3, 0.01, 0.38), s.material("#f0ead8"))
    for z in (0.66, 0.58, 0.5, 0.44):
        s.box((0, -0.08, z), (0.22 if z > 0.6 else 0.18, 0.005, 0.025), s.material("#2a2420"))
    s.box((0, -0.08, 0.7), (0.24, 0.006, 0.04), s.material("#a82a2a"))
    anchor = (16, 40)
    return _finish(s.render(32, 48, anchor), anchor, shadow=(7, 2)), anchor


def paper_stack(seed=83):
    """Stacks of almanacs, every one the same, tied with string. 40x40 on (20, 32)."""
    s.clear_subject()
    paper = s.material("#ece4d0", pattern=("stripes", "#c8c0aa", 40, 0.7))
    for x, y, h in ((-0.18, 0.0, 0.5), (0.18, 0.05, 0.36), (0.0, -0.12, 0.24)):
        s.box((x, y, h / 2), (0.3, 0.24, h), paper)
        s.box((x, y - 0.121, h * 0.6), (0.18, 0.005, 0.05), s.material("#a82a2a"))
        s.box((x, y, h + 0.005), (0.02, 0.24, 0.01), s.material("#8a7a5a"))
    anchor = (20, 32)
    return _finish(s.render(40, 40, anchor), anchor, shadow=(16, 4)), anchor


def printing_press(seed=84, wagon=False):
    """An iron printing press: frame, platen, a great flywheel, a sheet coming off. 64x64 on (32, 56)."""
    s.clear_subject()
    iron = s.material("#3a3a46")
    brass = s.material("#c8a040")
    s.box((0, 0, 0.12), (0.9, 0.5, 0.24), iron, bevel=0.02)
    for x in (-0.35, 0.35):
        s.box((x, 0, 0.55), (0.08, 0.3, 0.7), iron)
    s.box((0, 0, 0.92), (0.82, 0.3, 0.08), iron)
    s.box((0, 0, 0.6), (0.55, 0.26, 0.08), s.material("#5a5a68"))  # the platen
    s.cylinder((0.5, 0.05, 0.58), 0.3, 0.05, iron, rotation=(0, math.pi / 2, 0), segments=18)
    for a in np.linspace(0, math.pi, 4)[:-1]:
        s.box((0.53, 0.05, 0.58), (0.02, 0.56, 0.03), brass, rotation=(a, 0, 0))
    s.box((-0.1, -0.3, 0.3), (0.4, 0.2, 0.01), s.material("#f0ead8"), rotation=(0.4, 0, 0))
    s.box((0, -0.26, 0.92), (0.4, 0.01, 0.06), brass)
    anchor = (32, 56)
    return _finish(s.render(64, 64, anchor), anchor, shadow=(26, 5)), anchor


def lasso_post(seed=85):
    """A cedar post on the edge of a drop, rubbed smooth by ropes, a coil hung on it. 32x40 on (16, 34)."""
    s.clear_subject()
    s.cylinder((0, 0, 0.35), 0.08, 0.7, _wood(CEDAR, 16), radius_top=0.07, segments=10)
    rope = s.material("#d0b480")
    for z in (0.5, 0.58):
        s.cylinder((0, 0, z), 0.095, 0.035, rope, segments=12)
    s.cylinder((0.0, -0.1, 0.4), 0.11, 0.03, rope, rotation=(math.pi / 2, 0, 0), segments=14)
    s.cylinder((0.0, -0.1, 0.4), 0.07, 0.032, s.material("#7a5a3a"), rotation=(math.pi / 2, 0, 0), segments=14)
    anchor = (16, 34)
    return _finish(s.render(32, 40, anchor), anchor, shadow=(8, 2)), anchor


def _wheel(x, y, z, r, mat, spokes):
    s.cylinder((x, y, z), r, 0.05, mat, rotation=(0, math.pi / 2, 0), segments=18)
    for a in np.linspace(0, math.pi, 4)[:-1]:
        s.box((x * 1.03, y, z), (0.02, r * 1.9, 0.03), spokes, rotation=(a, 0, 0))


def _wagon(load):
    wood = _wood()
    dark = s.material("#4a3020")
    s.box((0, 0, 0.42), (0.7, 1.3, 0.3), wood, bevel=0.01)
    s.box((0, 0, 0.28), (0.74, 1.34, 0.04), dark)
    for x in (-0.38, 0.38):
        for y in (-0.42, 0.42):
            _wheel(x, y, 0.24, 0.24 if y < 0 else 0.28, s.material("#b8743a"), dark)
    s.limb((0, -0.65, 0.3), (0, -1.05, 0.18), 0.025, dark)  # the tongue
    load()


def chuckwagon(seed=86):
    """The chuckwagon: a canvas-topped wagon with the chuck box let down at the back. 80x72 on (40, 60)."""
    s.clear_subject()

    def load():
        canvas = s.material("#ece4cc", pattern=("stripes", "#d0c8b0", 20, 0.6))
        for y in np.linspace(-0.45, 0.35, 5):
            s.cylinder((0, y, 0.6), 0.36, 0.06, s.material("#8a6440"), rotation=(math.pi / 2, 0, 0), segments=16)
        s.ball((0, -0.05, 0.62), (0.37, 0.62, 0.38), canvas)
        s.box((0, 0.68, 0.42), (0.6, 0.06, 0.4), _wood(CEDAR))  # chuck box
        s.box((0, 0.82, 0.3), (0.6, 0.3, 0.03), _wood(CEDAR))
        s.cylinder((0.18, 0.8, 0.36), 0.06, 0.1, s.material("#2a2a30"), segments=10)  # the coffee pot
    _wagon(load)
    anchor = (40, 60)
    return _finish(s.render(80, 72, anchor), anchor, shadow=(34, 6)), anchor


def press_wagon(seed=87):
    """Silas's wagon, long ago, with his first printing press roped down in the back. 80x72 on (40, 60)."""
    s.clear_subject()
    iron = s.material("#3a3a46")
    rope = s.material("#d0b480")

    def load():
        s.box((0, 0.1, 0.7), (0.5, 0.5, 0.26), iron, bevel=0.02)
        for x in (-0.2, 0.2):
            s.box((x, 0.1, 0.95), (0.06, 0.2, 0.3), iron)
        s.box((0, 0.1, 1.1), (0.46, 0.2, 0.05), iron)
        s.cylinder((0.3, 0.12, 0.85), 0.18, 0.04, iron, rotation=(0, math.pi / 2, 0), segments=14)
        for y in (-0.08, 0.28):
            s.box((0, y, 0.84), (0.72, 0.02, 0.02), rope)
        s.box((-0.2, -0.45, 0.6), (0.24, 0.3, 0.12), s.material("#6a4a2a"))  # a trunk
    _wagon(load)
    anchor = (40, 60)
    return _finish(s.render(80, 72, anchor), anchor, shadow=(34, 6)), anchor


def catfish(seed=88):
    """Whiskers, Sue's catfish: as big as a rowboat, lazing in the shallows. 80x48 on (40, 36)."""
    s.clear_subject()
    hide = s.material("#4a5a52", pattern=("clumps", "#3a4a42", 6.0, 0.55))
    belly = s.material("#c8c0a0")
    s.ball((0, 0, 0.12), (0.5, 0.26, 0.16), hide)
    s.ball((0, -0.04, 0.06), (0.44, 0.2, 0.08), belly)
    s.ball((-0.48, 0, 0.13), (0.18, 0.22, 0.13), hide)
    s.ball((-0.62, -0.06, 0.1), (0.06, 0.12, 0.03), s.material("#1a1414"))
    for y in (-0.12, 0.12):
        s.ball((-0.5, y, 0.22), 0.03, s.material("#e8d048", glow=True))
        s.limb((-0.6, y * 0.6, 0.11), (-0.85, y * 2.4, 0.06), 0.012, hide, end_radius=0.004)
    s.box((0.6, 0, 0.14), (0.18, 0.04, 0.28), hide, rotation=(0, 0, 0))  # tail fin
    s.box((0.05, 0, 0.3), (0.2, 0.02, 0.12), hide)  # back fin
    anchor = (40, 36)
    return _finish(s.render(80, 48, anchor), anchor), anchor


def longhorn(seed=89):
    """A longhorn steer, chewing, with horns wider than a door. 72x56 on (36, 48)."""
    s.clear_subject()
    hide = s.material("#b8743a", pattern=("clumps", "#f0e4d0", 3.5, 0.45))
    horn = s.material("#e8dcc0")
    s.ball((0, 0.05, 0.42), (0.24, 0.4, 0.22), hide)
    for x in (-0.14, 0.14):
        for y in (-0.22, 0.3):
            s.limb((x, y, 0.32), (x, y, 0.0), 0.05, hide)
            s.ball((x, y - 0.01, 0.02), (0.05, 0.06, 0.03), s.material("#2a1e16"))
    s.ball((0, -0.42, 0.48), (0.13, 0.17, 0.13), hide)
    s.ball((0, -0.56, 0.42), (0.08, 0.06, 0.06), s.material("#d8a888"))
    for x in (-1, 1):
        s.limb((0.08 * x, -0.42, 0.58), (0.45 * x, -0.4, 0.62), 0.035, horn, end_radius=0.025)
        s.limb((0.45 * x, -0.4, 0.62), (0.62 * x, -0.42, 0.76), 0.025, horn, end_radius=0.006)
    s.limb((0, 0.44, 0.5), (0, 0.5, 0.25), 0.02, hide)
    anchor = (36, 48)
    return _finish(s.render(72, 56, anchor), anchor, shadow=(22, 5)), anchor


def cow_skull(seed=90):
    """A bleached cow's skull with its horns. 32x24 on (16, 18)."""
    s.clear_subject()
    bone = s.material("#ece4d0")
    s.ball((0, 0, 0.08), (0.12, 0.18, 0.08), bone)
    for y in (-0.06, 0.04):
        s.ball((0, y - 0.1, 0.1), (0.03, 0.03, 0.02), s.material("#2a2420"))
    for x in (-1, 1):
        s.limb((0.08 * x, 0.06, 0.1), (0.28 * x, 0.04, 0.16), 0.025, bone, end_radius=0.008)
    anchor = (16, 18)
    return _finish(s.render(32, 24, anchor), anchor), anchor


def chain_anchor(seed=91):
    """A Marvel Works anchor: a concrete block, a steel ring, a chain running up into the storm. 32x56 on (16, 48)."""
    s.clear_subject()
    s.box((0, 0, 0.12), (0.38, 0.38, 0.24), s.material("#9a968a"), bevel=0.02)
    steel = s.material("#4a4c58")
    s.cylinder((0, 0, 0.3), 0.09, 0.03, steel, rotation=(math.pi / 2, 0, 0), segments=12)
    for i in range(6):
        z = 0.36 + i * 0.14
        link = s.cylinder((0.02 * i, 0.03 * i, z), 0.05, 0.025, steel, rotation=(math.pi / 2, 0, (i % 2) * math.pi / 2), segments=10)
    s.box((0, -0.195, 0.14), (0.24, 0.005, 0.05), s.material("#c83a2a"))
    anchor = (16, 48)
    return _finish(s.render(32, 56, anchor), anchor, shadow=(10, 3)), anchor


PROPS = ["windmill", "weathervane", "almanac_post", "paper_stack", "printing_press", "lasso_post", "chuckwagon",
         "press_wagon", "catfish", "longhorn", "cow_skull", "chain_anchor"]


def saguaro(seed=92):
    """A saguaro cactus, arms up. 32x64 on (16, 54)."""
    s.clear_subject()
    rng = np.random.default_rng(seed)
    green = s.material("#4a7a3a", pattern=("stripes", "#3a6a2a", 26, 0.55))
    s.cylinder((0, 0, 0.55), 0.11, 1.1, green, segments=12)
    s.ball((0, 0, 1.1), 0.11, green)
    for x in (-1, 1):
        h = rng.uniform(0.4, 0.6)
        top = h + rng.uniform(0.25, 0.4)
        s.limb((0, 0, h), (0.24 * x, 0, h), 0.07, green)
        s.limb((0.24 * x, 0, h), (0.24 * x, 0, top), 0.07, green)
        s.ball((0.24 * x, 0, top), 0.07, green)
    s.ball((0, -0.02, 1.2), 0.04, s.material("#f0d050"))  # a flower on top
    anchor = (16, 54)
    return _finish(s.render(32, 64, anchor), anchor, shadow=(8, 3)), anchor


def objects():
    """Object tiles for the objects atlas."""
    return {"Cactus": dict(variants=[saguaro(92), saguaro(93)])}
