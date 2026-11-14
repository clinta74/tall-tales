"""
Act V: Steel Valley, the New England coast and the Hall. Critters (teakettlers, snallygasters,
type men, glawackuses, squonks), the bosses (the Press, the Hidebehind), and props for the mills,
the flying canoe, the Courser and the Hall of Authentic Americana.
"""
import math

import numpy as np

from . import stage as s
from .people import joint, rot, shift
from . import critters


# ---- Critters ---------------------------------------------------------------------------------

def teakettler():
    """A teakettler: a round, scruffy little critter with a spout for a nose, whistling steam out of it."""
    fur = s.material("#8a5a3a", pattern=("clumps", "#6a4028", 7.0, 0.55))
    copper = s.material("#c87a40")
    steam = s.material("#f0f0f4")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.02, 0.24), (0.2, 0.22, 0.19), fur, body)
    s.ball((0, -0.06, 0.2), (0.14, 0.12, 0.12), s.material("#c8a080"), body)  # belly
    head = joint("head", (0, -0.16, 0.32), body)
    s.ball((0, -0.16, 0.36), (0.13, 0.12, 0.12), fur, head)
    # The spout, up and out, and the lid on top.
    s.limb((0, -0.26, 0.34), (0, -0.4, 0.44), 0.035, copper, head, end_radius=0.022)
    s.cylinder((0, -0.14, 0.49), 0.07, 0.03, copper, head)
    s.ball((0, -0.14, 0.52), 0.025, s.material("#2a2020"), head)
    for x in (-0.06, 0.06):
        s.ball((x, -0.26, 0.4), 0.022, s.material("#ffe070", glow=True), head)
    puffs = [s.ball((0.02 * i, -0.44 - 0.06 * i, 0.48 + 0.07 * i), 0.04 + 0.02 * i, steam, head) for i in range(3)]
    tail = joint("tail", (0, 0.2, 0.26), body)
    s.ball((0, 0.24, 0.3), (0.04, 0.06, 0.08), fur, tail)
    legs = critters._legs(body, {"fl": (-0.1, -0.08, 0.12), "fr": (0.1, -0.08, 0.12),
                                 "bl": (-0.1, 0.1, 0.12), "br": (0.1, 0.1, 0.12)}, 0.1, 0.035, fur, hoof=s.material("#2a1a10"))
    root.scale = (1.35, 1.35, 1.35)

    def whistle(rig, anim, frame, frames):
        critters.beast(rig, anim, frame, frames)
        for i, p in enumerate(rig["puffs"]):
            p.hide_render = not (anim in ("attack", "cast") or (anim == "idle" and (frame + i) % 4 == 0))

    return dict(root=root, body=body, head=head, tail=tail, legs=legs, puffs=puffs, lie=0.1), whistle


def snallygaster():
    """A snallygaster: half bird, half dragon, one eye in the middle of its head, and a steel beak."""
    hide = s.material("#4a6a5a", pattern=("clumps", "#3a5448", 8.0, 0.55))
    wing = s.material("#6a8a7a", pattern=("stripes", "#4a6a5a", 10, 0.6))
    steel = s.material("#c8ccd4")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0.12), root)
    s.ball((0, 0.04, 0.34), (0.15, 0.24, 0.15), hide, body)
    s.ball((0, -0.02, 0.28), (0.1, 0.16, 0.08), s.material("#c8d0a8"), body)
    head = joint("head", (0, -0.22, 0.46), body)
    s.limb((0, -0.14, 0.4), (0, -0.24, 0.52), 0.06, hide, head)
    s.ball((0, -0.28, 0.56), (0.09, 0.1, 0.08), hide, head)
    s.limb((0, -0.36, 0.55), (0, -0.52, 0.5), 0.035, steel, head, end_radius=0.006)  # the beak
    s.ball((0, -0.35, 0.6), 0.035, s.material("#ff5040", glow=True), head)  # the one eye
    wings = []
    for x in (-1, 1):
        w = joint(f"wing{x}", (0.12 * x, 0.02, 0.42), body)
        s.box((0.3 * x, 0.06, 0.48), (0.42, 0.18, 0.015), wing, w, rotation=(0, -0.3 * x, 0))
        for k in range(3):
            s.limb((0.12 * x, 0.02, 0.44), ((0.2 + 0.14 * k) * x, 0.1 + 0.03 * k, 0.56 - 0.05 * k), 0.012, hide, w)
        wings.append((w, x))
    tail = joint("tail", (0, 0.24, 0.32), body)
    s.limb((0, 0.24, 0.32), (0, 0.5, 0.26), 0.04, hide, tail, end_radius=0.01)
    # Tentacles trailing underneath instead of legs.
    tentacles = []
    for i, x in enumerate((-0.08, 0.0, 0.08)):
        t = joint(f"tent{i}", (x, 0.02, 0.22), body)
        s.limb((x, 0.02, 0.22), (x * 1.4, 0.06, 0.04), 0.02, hide, t, end_radius=0.008)
        tentacles.append(t)
    root.scale = (1.3, 1.3, 1.3)

    def flap(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        beat = math.sin(p * (2 if anim == "walk" else 1))
        for w, x in rig["wings"]:
            rot(w, y=x * (0.6 * beat))
        for i, t in enumerate(rig["tentacles"]):
            rot(t, x=0.3 * math.sin(p + i))
        shift(rig["body"], dz=0.04 * beat)
        if anim == "attack":
            shift(rig["body"], dy=[0.08, -0.16, -0.26, -0.1][frame], dz=-0.04 * frame)
            rot(rig["head"], x=[-0.2, 0.3, 0.5, 0.1][frame])
        elif anim == "cast":
            for w, x in rig["wings"]:
                rot(w, y=x * 0.9)
        elif anim == "hurt":
            rot(rig["body"], x=-0.3)
        elif anim == "down":
            rig["root"].rotation_euler = (0, 0, math.pi / 2)
            rot(rig["body"], y=math.pi / 2 * 0.9)
            shift(rig["body"], dz=-0.12)

    return dict(root=root, body=body, head=head, wings=wings, tentacles=tentacles), flap


def type_man():
    """A type man: an iron automaton from the Marvel Works, a block of type for a head, a composing stick for an arm."""
    iron = s.material("#4a4e58")
    dark = s.material("#2a2c34")
    brass = s.material("#c8a040")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.box((0, 0, 0.42), (0.3, 0.2, 0.3), iron, body, bevel=0.02)
    s.box((0, -0.105, 0.44), (0.16, 0.01, 0.12), brass, body)  # a nameplate
    s.box((0, 0, 0.26), (0.2, 0.14, 0.08), dark, body)
    head = joint("head", (0, 0, 0.62), body)
    # The head is a sort of type: a block with a raised letter on its face.
    s.box((0, 0, 0.7), (0.2, 0.18, 0.18), s.material("#5a5e6a"), head, bevel=0.01)
    s.box((0, -0.1, 0.72), (0.1, 0.02, 0.1), s.material("#1a1a20"), head)
    for x in (-0.05, 0.05):
        s.ball((x, -0.1, 0.76), 0.018, s.material("#ffb040", glow=True), head)
    arms = []
    for x in (-1, 1):
        a = joint(f"arm{x}", (0.18 * x, 0, 0.52), body)
        s.limb((0.18 * x, 0, 0.52), (0.22 * x, -0.04, 0.32), 0.035, dark, a)
        s.box((0.22 * x, -0.1, 0.3), (0.06, 0.18, 0.05), iron if x < 0 else brass, a)  # the composing stick
        arms.append((a, x))
    legs = []
    for x in (-1, 1):
        l = joint(f"leg{x}", (0.08 * x, 0, 0.24), body)
        s.limb((0.08 * x, 0, 0.24), (0.08 * x, 0, 0.04), 0.045, dark, l)
        s.box((0.08 * x, -0.03, 0.03), (0.08, 0.13, 0.05), iron, l)
        legs.append((l, x))
    root.scale = (1.45, 1.45, 1.45)

    def clank(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        if anim == "walk":
            for l, x in rig["legs"]:
                rot(l, x=0.5 * math.sin(p) * x)
            for a, x in rig["arms"]:
                rot(a, x=-0.4 * math.sin(p) * x)
            shift(rig["body"], dz=0.015 * abs(math.cos(p)))
        elif anim == "idle":
            rot(rig["head"], z=0.15 * math.sin(p))
        elif anim == "attack":
            for a, x in rig["arms"]:
                rot(a, x=[-1.2, -2.2, 0.6, 0.2][frame])
            shift(rig["body"], dy=[0.04, -0.06, -0.12, -0.04][frame])
        elif anim == "cast":
            for a, x in rig["arms"]:
                rot(a, x=-2.6)
        elif anim == "hurt":
            rot(rig["body"], x=-0.2)
            rot(rig["head"], z=0.4)
        elif anim == "down":
            rig["root"].rotation_euler = (0, 0, math.pi / 2)
            rot(rig["body"], y=math.pi / 2 * 0.92)
            shift(rig["body"], dz=-0.12)

    return dict(root=root, body=body, head=head, arms=arms, legs=legs), clank


def glawackus():
    """A glawackus: a New England critter like a bear crossed with a panther, and a great deal of mane."""
    fur = s.material("#5a4a5a", pattern=("clumps", "#3e3240", 7.0, 0.55))
    mane = s.material("#2a222c", pattern=("clumps", "#1a141c", 9.0, 0.55))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.06, 0.32), (0.2, 0.34, 0.18), fur, body)
    head = joint("head", (0, -0.3, 0.4), body)
    s.blob((0, -0.3, 0.44), 0.19, mane, head, seed=71, lumps=0.4)
    s.ball((0, -0.42, 0.42), (0.12, 0.11, 0.1), fur, head)
    s.ball((0, -0.52, 0.38), (0.06, 0.05, 0.05), s.material("#2a1a1a"), head)
    for x in (-0.06, 0.06):
        s.ball((x, -0.5, 0.47), 0.022, s.material("#a0ff60", glow=True), head)
        s.limb((x, -0.52, 0.34), (x, -0.55, 0.28), 0.012, s.material("#f0e8d8"), head, end_radius=0.003)  # fangs
    tail = joint("tail", (0, 0.36, 0.38), body)
    s.limb((0, 0.36, 0.38), (0, 0.6, 0.5), 0.035, fur, tail, end_radius=0.05)
    s.blob((0, 0.62, 0.52), 0.07, mane, tail, seed=72)
    legs = critters._legs(body, {"fl": (-0.12, -0.18, 0.22), "fr": (0.12, -0.18, 0.22),
                                 "bl": (-0.12, 0.26, 0.22), "br": (0.12, 0.26, 0.22)}, 0.2, 0.055, fur,
                          hoof=s.material("#1a141c"), foot_scale=(0.07, 0.09, 0.04))
    root.scale = (1.15, 1.15, 1.15)
    return dict(root=root, body=body, head=head, tail=tail, legs=legs, lie=0.16), critters.beast


def squonk():
    """A squonk: so ill-favoured, all warts and loose skin, that it weeps all the time, and can weep itself away."""
    skin = s.material("#9a8a6a", pattern=("clumps", "#7a6a4e", 10.0, 0.55))
    wart = s.material("#6a5a40")
    tear = s.material("#a0d0ff", glow=True)
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.24), (0.2, 0.26, 0.18), skin, body)
    rng = np.random.default_rng(73)
    for _ in range(12):
        a, z = rng.uniform(0, math.pi * 2), rng.uniform(0.18, 0.38)
        s.ball((0.19 * math.cos(a), 0.04 + 0.24 * math.sin(a), z), rng.uniform(0.02, 0.04), wart, body)
    head = joint("head", (0, -0.2, 0.3), body)
    s.ball((0, -0.24, 0.32), (0.13, 0.12, 0.13), skin, head)
    s.ball((0, -0.24, 0.2), (0.11, 0.08, 0.06), skin, head)  # jowls
    tears = []
    for x in (-0.06, 0.06):
        s.ball((x, -0.34, 0.37), 0.025, s.material("#2a2020"), head)
        tears.append(s.ball((x * 1.2, -0.35, 0.3), (0.018, 0.018, 0.03), tear, head))
        tears.append(s.ball((x * 1.4, -0.34, 0.2), (0.016, 0.016, 0.026), tear, head))
    puddle = s.cylinder((0, -0.2, 0.005), 0.2, 0.01, s.material("#7ab0e0"), body)
    legs = critters._legs(body, {"fl": (-0.1, -0.1, 0.1), "fr": (0.1, -0.1, 0.1),
                                 "bl": (-0.1, 0.16, 0.1), "br": (0.1, 0.16, 0.1)}, 0.08, 0.04, skin)
    root.scale = (1.3, 1.3, 1.3)

    def weep(rig, anim, frame, frames):
        critters.beast(rig, anim, frame, frames)
        for i, t in enumerate(rig["tears"]):
            t.hide_render = (frame + i) % 2 == 0
        rig["puddle"].hide_render = anim not in ("attack", "cast", "down")
        if anim == "attack":
            rig["puddle"].scale = (1 + 0.4 * frame, 1 + 0.4 * frame, 1)
        else:
            rig["puddle"].scale = (1, 1, 1)

    return dict(root=root, body=body, head=head, legs=legs, tears=tears, puddle=puddle, lie=0.1), weep


def the_press():
    """The Press: the Marvel Works' great iron press, stamping the Definitive Edition, walking on its own feet."""
    iron = s.material("#3e424c")
    dark = s.material("#24262c")
    brass = s.material("#c8a040")
    paper = s.material("#ece4d0", pattern=("stripes", "#c8c0aa", 30, 0.7))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    # The frame: two great pillars and a crown, the bed between them.
    for x in (-1, 1):
        s.box((0.32 * x, 0, 0.6), (0.1, 0.24, 0.9), iron, body, bevel=0.02)
    s.box((0, 0, 1.08), (0.82, 0.3, 0.14), iron, body, bevel=0.02)
    s.box((0, -0.16, 1.1), (0.4, 0.01, 0.08), brass, body)  # QUILL MARVEL WORKS
    s.box((0, 0, 0.22), (0.6, 0.3, 0.1), dark, body)  # the bed
    s.box((0, -0.02, 0.28), (0.48, 0.24, 0.02), paper, body)
    platen = joint("platen", (0, 0, 0.62), body)
    s.box((0, 0, 0.62), (0.56, 0.28, 0.12), dark, platen)
    s.box((0, -0.15, 0.62), (0.4, 0.01, 0.06), s.material("#1a1a1e"), platen)
    s.cylinder((0, 0, 0.86), 0.05, 0.4, iron, platen)  # the screw
    head = joint("head", (0, 0, 1.08), body)
    for x in (-0.18, 0.18):
        s.ball((x, -0.16, 1.05), 0.04, s.material("#ff8030", glow=True), head)
    # A flywheel on one side.
    wheel = joint("wheel", (0.48, 0, 0.8), body)
    s.cylinder((0.48, 0, 0.8), 0.3, 0.04, iron, wheel, rotation=(0, math.pi / 2, 0), segments=20)
    s.cylinder((0.48, 0, 0.8), 0.24, 0.05, dark, wheel, rotation=(0, math.pi / 2, 0), segments=20)
    for a in range(4):
        s.box((0.5, 0, 0.8), (0.03, 0.5, 0.04), iron, wheel, rotation=(a * math.pi / 4, 0, 0))
    # Iron feet it stamps about on.
    feet = []
    for x in (-1, 1):
        f = joint(f"foot{x}", (0.32 * x, 0, 0.15), body)
        s.box((0.32 * x, -0.04, 0.06), (0.18, 0.32, 0.12), dark, f, bevel=0.02)
        feet.append((f, x))
    root.scale = (0.85, 0.85, 0.85)

    def stamp(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        rot(rig["wheel"], x=frame * 0.7)
        shift(rig["platen"], dz=0.0)
        if anim == "idle":
            shift(rig["platen"], dz=0.08 * math.cos(p))
        elif anim == "walk":
            for f, x in rig["feet"]:
                shift(f, dy=0.08 * math.sin(p) * x, dz=0.05 * max(0, math.sin(p) * x))
            rot(rig["body"], y=0.04 * math.sin(p))
        elif anim == "attack":
            shift(rig["platen"], dz=[0.16, 0.2, -0.3, -0.3][frame])
            shift(rig["body"], dz=[0.04, 0.08, -0.02, 0][frame])
        elif anim == "cast":
            shift(rig["platen"], dz=0.2)
        elif anim == "hurt":
            rot(rig["body"], y=0.12)
        elif anim == "down":
            rot(rig["body"], y=0.5)
            shift(rig["body"], dz=-0.2)

    return dict(root=root, body=body, head=head, platen=platen, wheel=wheel, feet=feet), stamp


def hidebehind():
    """The Hidebehind: tall and thin as a shadow, hunched, long-armed, with eyes like two coals. Made of every story nobody tells."""
    shade = s.material("#2a2632", pattern=("stripes", "#1e1a26", 18, 0.5))
    tatter = s.material("#3a3446", pattern=("clumps", "#2a2434", 8.0, 0.5))
    page = s.material("#d8d0bc")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.cylinder((0, 0.02, 0.42), 0.12, 0.6, shade, body, radius_top=0.07, segments=12)
    s.blob((0, 0.04, 0.12), 0.18, tatter, body, seed=81, lumps=0.45)
    # Scraps of forgotten pages caught in it.
    for i, (x, z) in enumerate(((-0.1, 0.3), (0.09, 0.48), (-0.04, 0.6), (0.11, 0.2))):
        s.box((x, -0.11, z), (0.07, 0.005, 0.05), page, body, rotation=(0, 0.3 * (i - 1.5), 0))
    head = joint("head", (0, -0.04, 0.8), body)
    s.ball((0, -0.06, 0.84), (0.11, 0.12, 0.15), shade, head)
    for x in (-0.045, 0.045):
        s.ball((x, -0.17, 0.87), 0.026, s.material("#ff7020", glow=True), head)
    arms = []
    for x in (-1, 1):
        a = joint(f"arm{x}", (0.1 * x, 0, 0.7), body)
        s.limb((0.1 * x, 0, 0.7), (0.26 * x, -0.06, 0.4), 0.03, shade, a)
        s.limb((0.26 * x, -0.06, 0.4), (0.3 * x, -0.14, 0.14), 0.025, shade, a, end_radius=0.015)
        for k in (-1, 0, 1):
            s.limb((0.3 * x, -0.14, 0.14), (0.3 * x + 0.03 * k, -0.2, 0.06), 0.008, shade, a, end_radius=0.003)
        arms.append((a, x))
    root.scale = (0.95, 0.95, 0.95)

    def lurk(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        rot(rig["body"], x=0.12)  # always hunched forward
        if anim == "idle":
            shift(rig["body"], dx=0.02 * math.sin(p))
            rot(rig["head"], z=0.3 * math.sin(p / 2))
        elif anim == "walk":
            shift(rig["body"], dx=0.04 * math.sin(p), dz=0.02 * abs(math.sin(p)))
            for a, x in rig["arms"]:
                rot(a, x=0.3 * math.sin(p) * x)
        elif anim == "attack":
            for a, x in rig["arms"]:
                rot(a, x=[-0.8, -1.6, 0.5, 0.2][frame])
            shift(rig["body"], dy=[0.06, -0.06, -0.16, -0.06][frame])
        elif anim == "cast":
            for a, x in rig["arms"]:
                rot(a, y=0.8 * x)
        elif anim == "hurt":
            rot(rig["body"], x=-0.25)
        elif anim == "down":
            rig["body"].scale = (1.4, 1.4, 0.25)
            shift(rig["body"], dz=-0.05)

    return dict(root=root, body=body, head=head, arms=arms), lurk


BUILDERS = {
    "teakettler": teakettler,
    "snallygaster": snallygaster,
    "type_man": type_man,
    "glawackus": glawackus,
    "squonk": squonk,
    "the_press": the_press,
    "hidebehind": hidebehind,
}


# ---- Props -------------------------------------------------------------------------------------

def _finish(img, anchor, shadow=None):
    img = s.outline(img)
    if shadow:
        img = s.ground_shadow(img, (anchor[0] + 2, anchor[1] + 1), shadow)
    return img


IRON = "#4a4e58"
DARK = "#2a2c34"


def _wood(colour="#8a6440", grain="#6a4a2c", bands=22):
    return s.material(colour, pattern=("stripes", grain, bands, 0.6))


def furnace(seed=300):
    """Joe's furnace: a squat brick stack with an iron door and a glow round its edges. 48x72 on (24, 64)."""
    s.clear_subject()
    brick = s.material("#8a3a2a", pattern=("stripes", "#6a2a1e", 24, 0.7))
    s.box((0, 0, 0.45), (0.9, 0.7, 0.9), brick, bevel=0.03)
    s.cylinder((0, 0.05, 1.3), 0.25, 0.9, brick, radius_top=0.2)
    s.box((0, -0.36, 0.38), (0.36, 0.02, 0.36), s.material(DARK))
    s.box((0, -0.37, 0.38), (0.3, 0.02, 0.04), s.material("#ff9030", glow=True))
    s.box((0.08, -0.38, 0.38), (0.08, 0.01, 0.06), s.material("#5a5e68"))  # the handprint
    anchor = (24, 64)
    return _finish(s.render(48, 72, anchor), anchor, shadow=(18, 5)), anchor


def crucible(seed=301):
    """A great steel ladle on a stand, for pouring. 48x48 on (24, 40)."""
    s.clear_subject()
    iron = s.material(IRON)
    s.cylinder((0, 0, 0.45), 0.42, 0.5, iron, radius_top=0.48, segments=20)
    s.cylinder((0, 0, 0.71), 0.43, 0.02, s.material("#1a1a1e"), segments=20)
    for x in (-1, 1):
        s.limb((0.5 * x, 0, 0.0), (0.5 * x, 0, 0.6), 0.04, s.material(DARK))
    s.limb((0, 0.48, 0.55), (0, 0.9, 0.4), 0.04, iron)
    s.box((0, -0.47, 0.68), (0.14, 0.12, 0.04), iron)  # the lip
    anchor = (24, 40)
    return _finish(s.render(48, 48, anchor), anchor, shadow=(16, 4)), anchor


def steel_bars(seed=302):
    """A stack of steel bars, one of them tied in a knot. 48x32 on (24, 26)."""
    s.clear_subject()
    steel = s.material("#9aa2ae")
    for i, (y, z) in enumerate(((-0.1, 0.05), (0.1, 0.05), (0.0, 0.14), (-0.1, 0.23), (0.1, 0.23))):
        s.cylinder((0, y, z), 0.05, 1.0, steel, rotation=(0, math.pi / 2, 0), segments=8)
    for a in np.linspace(0, 2 * math.pi, 9)[:-1]:
        s.ball((0.25 + 0.1 * math.cos(a), -0.25, 0.32 + 0.1 * math.sin(a)), 0.04, steel)
    anchor = (24, 26)
    return _finish(s.render(48, 32, anchor), anchor, shadow=(18, 3)), anchor


def smokestack(seed=303):
    """A mill smokestack, brick, tall as a pine, with an iron band or two and no smoke. 32x128 on (16, 120)."""
    s.clear_subject()
    brick = s.material("#9a4a34", pattern=("stripes", "#7a3424", 40, 0.7))
    s.cylinder((0, 0, 1.6), 0.26, 3.2, brick, radius_top=0.18, segments=16)
    for z in (1.0, 2.2, 3.1):
        s.cylinder((0, 0, z), 0.27 - z * 0.025, 0.06, s.material(DARK), segments=16)
    s.blob((0.05, 0, 3.26), 0.09, s.material("#8a6a40", pattern=("clumps", "#5a4428", 9.0, 0.5)), seed=5)  # the nest
    anchor = (16, 120)
    return _finish(s.render(32, 128, anchor), anchor, shadow=(9, 3)), anchor


def flying_canoe(seed=304):
    """La chasse-galerie: a long birchbark canoe with its paddles tied in red ribbon and frost along the hull. 96x48 on (48, 36)."""
    s.clear_subject()
    bark = s.material("#e8e0cc", pattern=("stripes", "#3a3028", 34, 0.82))
    gunwale = s.material("#7a4e2a")
    # One long hull, its ends curling up high the way birchbark canoes do.
    s.ball((0, 0, 0.13), (1.0, 0.24, 0.12), bark)
    s.ball((0, 0, 0.19), (0.92, 0.2, 0.05), s.material("#5a3a22"))  # the inside, in shadow
    for x in (-1, 1):
        s.limb((0.85 * x, 0, 0.12), (1.02 * x, 0, 0.36), 0.07, bark, end_radius=0.03)
    s.box((0, 0, 0.2), (1.9, 0.02, 0.03), gunwale)
    for x in (-0.6, -0.2, 0.2, 0.6):
        s.limb((x, -0.18, 0.16), (x + 0.15, -0.34, 0.5), 0.02, gunwale, end_radius=0.02)
        s.box((x + 0.15, -0.34, 0.52), (0.05, 0.02, 0.12), gunwale)
        s.ball((x + 0.06, -0.24, 0.3), 0.025, s.material("#c83232"))
    s.box((0, -0.18, 0.12), (1.6, 0.01, 0.02), s.material("#e0f0ff", glow=True))  # frost
    anchor = (48, 36)
    return _finish(s.render(96, 48, anchor), anchor), anchor


def steeple(seed=305):
    """A white church steeple, with a cross on the top, seen from above as you fly over it. 64x104 on (32, 96)."""
    s.clear_subject()
    white = s.material("#eeeae0")
    roof = s.material("#5a6a7a")
    s.box((0, 0, 0.5), (0.5, 0.5, 1.0), white)
    s.box((0, -0.26, 0.6), (0.14, 0.01, 0.3), s.material("#3a3a4a"))
    s.box((0, 0, 1.25), (0.36, 0.36, 0.5), white)
    s.cylinder((0, 0, 2.0), 0.28, 1.0, roof, radius_top=0.0, segments=4, rotation=(0, 0, math.pi / 4))
    s.box((0, 0, 2.62), (0.03, 0.03, 0.28), s.material("#c8a040"))
    s.box((0, 0, 2.66), (0.16, 0.03, 0.03), s.material("#c8a040"))
    anchor = (32, 96)
    return _finish(s.render(64, 104, anchor), anchor, shadow=(18, 5)), anchor


def type_rack(seed=306):
    """A rack of iron type, every letter as big as a brick, set in a forme. 48x56 on (24, 48)."""
    s.clear_subject()
    wood = _wood()
    s.box((0, 0, 0.55), (1.0, 0.3, 1.1), wood, bevel=0.02)
    rng = np.random.default_rng(seed)
    for row in range(4):
        for col in range(6):
            z = 0.2 + row * 0.25
            x = -0.4 + col * 0.16
            s.box((x, -0.16, z), (0.12, 0.04, 0.18), s.material("#3a3c44"))
            if rng.random() < 0.7:
                s.box((x, -0.185, z), (0.06, 0.01, 0.1), s.material("#9aa0aa"))
    anchor = (24, 48)
    return _finish(s.render(48, 56, anchor), anchor, shadow=(16, 4)), anchor


def iron_plates(seed=307):
    """Iron printing plates stacked high, every one stamped AUTHENTIC. 40x48 on (20, 40)."""
    s.clear_subject()
    for i in range(7):
        s.box((0.02 * (i % 2), 0, 0.05 + i * 0.1), (0.7, 0.5, 0.08), s.material(IRON if i % 2 else "#5a5e68"), bevel=0.01)
        s.box((0, -0.255, 0.05 + i * 0.1), (0.3, 0.01, 0.03), s.material("#a82a2a"))
    anchor = (20, 40)
    return _finish(s.render(40, 48, anchor), anchor, shadow=(14, 3)), anchor


def quills_desk(seed=308):
    """A big desk, black lacquer and brass, with a ledger open on it and a steel pen. 48x40 on (24, 32)."""
    s.clear_subject()
    lacquer = s.material("#1e1a22")
    brass = s.material("#c8a040")
    s.box((0, 0, 0.4), (1.1, 0.5, 0.06), lacquer, bevel=0.01)
    for x in (-0.45, 0.45):
        s.box((x, 0, 0.19), (0.18, 0.44, 0.38), lacquer)
        s.box((x, -0.225, 0.25), (0.06, 0.01, 0.02), brass)
    s.box((0.05, 0, 0.45), (0.5, 0.34, 0.03), s.material("#ece4d0", pattern=("stripes", "#c8c0aa", 30, 0.7)))
    s.box((0.05, 0, 0.47), (0.01, 0.34, 0.02), s.material("#8a7a5a"))
    s.limb((-0.3, -0.1, 0.46), (-0.15, 0.05, 0.47), 0.012, s.material("#c8ccd4"))
    anchor = (24, 32)
    return _finish(s.render(48, 40, anchor), anchor, shadow=(18, 4)), anchor


def courser(seed=309):
    """The Courser's bow, out over the end of the pier: a hull like a cliff, the bowsprit, a hinged mast going up and up. 96x192 on (48, 184)."""
    s.clear_subject()
    hull = s.material("#2a2e3a", pattern=("stripes", "#1e2230", 30, 0.6))
    trim = s.material("#c8a040")
    for i in range(6):
        y = 0.4 * i
        w = 0.4 + 0.4 * min(1.0, i / 3)
        s.box((0, y, 0.6), (w * 2, 0.42, 1.2), hull)
    s.box((0, 0.8, 1.24), (1.5, 2.4, 0.06), _wood("#b4844e", "#96683c"))
    s.box((0, -0.06, 1.0), (0.8, 0.02, 0.06), trim)
    s.limb((0, -0.1, 1.1), (0, -0.9, 1.5), 0.05, _wood())  # the bowsprit
    mast = _wood("#9a6a44", "#7a4e30")
    s.cylinder((0, 1.2, 2.6), 0.1, 2.6, mast, segments=12)
    s.cylinder((0, 1.2, 3.9), 0.14, 0.12, s.material(IRON), rotation=(0, math.pi / 2, 0), segments=14)  # the hinge
    s.cylinder((0, 1.2, 4.6), 0.08, 1.4, mast, segments=12)
    s.box((0, 1.15, 3.2), (1.6, 0.02, 0.9), s.material("#e8e0cc"))
    anchor = (48, 184)
    return _finish(s.render(96, 192, anchor), anchor), anchor


def figurehead(seed=310):
    """The Courser's figurehead at the bow: a woman with a lantern held out ahead into the fog. 32x56 on (16, 48)."""
    s.clear_subject()
    gilt = s.material("#d8b050")
    s.box((0, 0.1, 0.3), (0.5, 0.3, 0.6), s.material("#2a2e3a"))
    s.ball((0, -0.12, 0.62), (0.13, 0.12, 0.2), gilt)
    s.ball((0, -0.16, 0.86), 0.09, gilt)
    s.limb((0.08, -0.16, 0.74), (0.12, -0.42, 0.86), 0.03, gilt)
    s.box((0.12, -0.46, 0.84), (0.07, 0.07, 0.1), s.material("#ffd060", glow=True))
    anchor = (16, 48)
    return _finish(s.render(32, 56, anchor), anchor), anchor


def mast(seed=311):
    """One of the Courser's masts, as thick as a lighthouse, with its hinge, and rigging. 48x144 on (24, 136)."""
    s.clear_subject()
    wood = _wood("#9a6a44", "#7a4e30")
    s.cylinder((0, 0, 1.2), 0.22, 2.4, wood, segments=14)
    s.cylinder((0, 0, 2.5), 0.3, 0.3, s.material(IRON), rotation=(0, math.pi / 2, 0), segments=16)
    s.cylinder((0, 0, 3.4), 0.18, 1.6, wood, segments=14)
    for x in (-1, 1):
        s.limb((0, 0, 3.6), (0.7 * x, 0.1, 0.05), 0.012, s.material("#3a3028"))
    s.box((0, 0, 0.08), (0.8, 0.8, 0.16), s.material("#5a3a20"))
    anchor = (24, 136)
    return _finish(s.render(48, 144, anchor), anchor, shadow=(14, 4)), anchor


def lobster_pots(seed=312):
    """Lobster pots, stacked, slatted, with a buoy. 40x40 on (20, 32)."""
    s.clear_subject()
    slat = _wood("#a0805a", "#7a5c3c", 14)
    for x, y, z in ((-0.2, 0, 0.12), (0.2, 0.04, 0.12), (0.0, 0.02, 0.36)):
        s.box((x, y, z), (0.36, 0.28, 0.22), slat)
    s.ball((0.38, -0.2, 0.12), (0.08, 0.08, 0.12), s.material("#e04030"))
    anchor = (20, 32)
    return _finish(s.render(40, 40, anchor), anchor, shadow=(15, 3)), anchor


def anchor(seed=313):
    """A spare anchor off the Courser, the size of a cottage, lying on the beach. 64x48 on (32, 40)."""
    s.clear_subject()
    iron = s.material("#3a3c44")
    s.limb((-0.9, 0, 0.1), (0.7, 0, 0.12), 0.09, iron)
    s.limb((0.7, 0, 0.12), (0.95, -0.3, 0.1), 0.07, iron, end_radius=0.02)
    s.limb((0.7, 0, 0.12), (0.95, 0.3, 0.1), 0.07, iron, end_radius=0.02)
    s.cylinder((-1.0, 0, 0.14), 0.16, 0.05, iron, rotation=(math.pi / 2, 0, 0), segments=14)
    s.limb((-0.75, -0.4, 0.08), (-0.75, 0.4, 0.08), 0.05, iron)
    anchor_at = (32, 40)
    return _finish(s.render(64, 48, anchor_at), anchor_at, shadow=(26, 4)), anchor_at


def exhibit_case(seed=314):
    """A glass exhibit case on a mahogany plinth, a story pinned inside it on red velvet. 32x56 on (16, 48)."""
    s.clear_subject()
    wood = _wood("#5a2a1e", "#4a2018")
    s.box((0, 0, 0.25), (0.7, 0.5, 0.5), wood, bevel=0.02)
    s.box((0, 0, 0.53), (0.6, 0.4, 0.04), s.material("#8a1a24"))
    # The story, pinned: a page in iron type with pins through it.
    s.box((0, 0.02, 0.62), (0.4, 0.02, 0.18), s.material("#ece4d0"))
    for x in (-0.15, 0.15):
        s.ball((x, -0.01, 0.7), 0.02, s.material("#c8ccd4"))
    glass = s.material("#c8e0f0")
    for x in (-1, 1):
        s.box((0.3 * x, 0, 0.75), (0.015, 0.4, 0.42), glass)
    s.box((0, -0.2, 0.75), (0.6, 0.012, 0.42), s.material("#d8ecf8"))
    s.box((0, 0, 0.97), (0.62, 0.42, 0.02), glass)
    s.box((0, -0.255, 0.38), (0.24, 0.01, 0.08), s.material("#c8a040"))  # the label
    anchor = (16, 48)
    return _finish(s.render(32, 56, anchor), anchor, shadow=(12, 3)), anchor


def tall_case(seed=315):
    """A tall glass case, big enough for a person, on a plinth, wired shut. 32x80 on (16, 72)."""
    s.clear_subject()
    wood = _wood("#5a2a1e", "#4a2018")
    s.box((0, 0, 0.1), (0.8, 0.6, 0.2), wood, bevel=0.02)
    s.box((0, 0, 1.92), (0.8, 0.6, 0.12), wood, bevel=0.02)
    glass = s.material("#c8e0f0")
    for x in (-1, 1):
        s.box((0.38 * x, -0.28, 1.0), (0.03, 0.03, 1.7), wood)
    s.box((0, -0.29, 1.0), (0.72, 0.008, 1.66), s.material("#d8ecf8"))
    for z in (0.5, 1.0, 1.5):
        s.box((0, -0.3, z), (0.74, 0.006, 0.012), s.material("#8a8c94"))  # the wires
    s.box((0, -0.31, 0.12), (0.3, 0.01, 0.07), s.material("#c8a040"))
    anchor = (16, 72)
    img = s.render(32, 80, anchor)
    # The glass is see-through: whoever's inside shows through it.
    img[..., 3] = np.where(img[..., 3] > 0, np.minimum(img[..., 3], 140), 0).astype(img.dtype)
    return _finish(img, anchor), anchor


def plaque(seed=316):
    """A brass plaque on a little stand. 24x32 on (12, 26)."""
    s.clear_subject()
    s.limb((0, 0, 0), (0, 0, 0.4), 0.025, s.material("#2a2420"))
    s.box((0, -0.02, 0.48), (0.4, 0.04, 0.22), s.material("#c8a040"), rotation=(-0.4, 0, 0))
    s.box((0, -0.05, 0.48), (0.28, 0.01, 0.03), s.material("#5a4420"), rotation=(-0.4, 0, 0))
    anchor = (12, 26)
    return _finish(s.render(24, 32, anchor), anchor, shadow=(5, 2)), anchor


def bonfire(seed=317):
    """The biggest campfire on the continent: a stack of logs and flames as tall as a person. 64x72 on (32, 60)."""
    s.clear_subject()
    log = _wood("#6a4428", "#4a2e1a")
    for a in np.linspace(0, math.pi, 6):
        s.limb((0.6 * math.cos(a), 0.4 * math.sin(a) - 0.2, 0.05), (-0.3 * math.cos(a), -0.2 * math.sin(a), 0.6), 0.07, log)
    flame = s.material("#ff8a20", glow=True)
    core = s.material("#ffe070", glow=True)
    rng = np.random.default_rng(seed)
    for i in range(7):
        x, y = rng.uniform(-0.3, 0.3), rng.uniform(-0.2, 0.1)
        h = rng.uniform(0.5, 1.0)
        s.cylinder((x, y, 0.3 + h / 2), 0.14, h, flame, radius_top=0.0, segments=8)
    s.cylinder((0, -0.05, 0.6), 0.16, 0.7, core, radius_top=0.0, segments=8)
    for a in np.linspace(0, 2 * math.pi, 11)[:-1]:
        s.ball((0.8 * math.cos(a), 0.55 * math.sin(a), 0.04), (0.1, 0.08, 0.06), s.material("#6a6460"))
    anchor = (32, 60)
    return _finish(s.render(64, 72, anchor), anchor), anchor


def story_stack(seed=318):
    """Boxes of pinned stories nobody tells any more, dusty, tied with string. 40x48 on (20, 40)."""
    s.clear_subject()
    card = s.material("#8a7a60", pattern=("stripes", "#74664e", 16, 0.7))
    for x, y, z in ((-0.18, 0.0, 0.14), (0.18, 0.05, 0.14), (0.0, 0.02, 0.42), (0.05, 0.0, 0.7)):
        s.box((x, y, z), (0.34, 0.28, 0.26), card, bevel=0.01)
        s.box((x, y - 0.145, z), (0.14, 0.01, 0.08), s.material("#e8e0cc"))
    s.box((0.05, 0, 0.84), (0.34, 0.28, 0.02), s.material("#b8b0a0"))  # dust
    anchor = (20, 40)
    return _finish(s.render(40, 48, anchor), anchor, shadow=(14, 3)), anchor


PROPS = ["furnace", "crucible", "steel_bars", "smokestack", "flying_canoe", "steeple", "type_rack", "iron_plates",
         "quills_desk", "courser", "figurehead", "mast", "lobster_pots", "anchor", "exhibit_case", "tall_case",
         "plaque", "bonfire", "story_stack"]


def objects():
    """No new object tiles in Act V."""
    return {}
