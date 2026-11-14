"""
Act III: the Ohio Valley and the Mississippi. Critters and machines (blightlings, the Grafted
Tree, the snoligoster, the calliope engine), props (seed plots, apple trees, Gran's tree, the
showboat's stage and calliope, keelboats for the race) and the apple-tree object tiles.
"""
import math

import numpy as np

from . import stage as s
from . import people
from .people import joint, rot, shift
from . import critters


# ---- Critters ---------------------------------------------------------------------------------

def _apple_crown(parent, at, radius, leaf, apple, seed, apples=6, spread=1.0):
    """A round crown of leaves with apples hung on its surface."""
    rng = np.random.default_rng(seed)
    x0, y0, z0 = at
    s.blob(at, radius, leaf, parent=parent, seed=seed, lumps=0.35)
    for i in range(apples):
        a = rng.uniform(0, 2 * math.pi)
        h = rng.uniform(-0.5, 0.6)
        r = radius * 0.95 * math.sqrt(1 - h * h)
        s.ball((x0 + r * math.cos(a) * spread, y0 - abs(r * math.sin(a)) - 0.02, z0 + radius * h), radius * 0.16, apple, parent)


def blightling():
    """A grafted sapling that got up and walked: grey bark, root legs, one perfect red apple for a face."""
    bark = s.material("#7a7470", pattern=("stripes", "#5a5450", 20, 0.6))
    leaf = s.material("#8a9a6a", pattern=("clumps", "#6a7a50", 6.0, 0.55))
    apple = s.material("#d83a2a")
    tape = s.material("#d8cfa8")
    eye = s.material("#ffe070", glow=True)
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.cylinder((0, 0, 0.28), 0.09, 0.32, bark, body, radius_top=0.07)
    s.cylinder((0, 0, 0.3), 0.1, 0.05, tape, body)  # the graft, bound up
    head = joint("head", (0, 0, 0.5), body)
    _apple_crown(head, (0, 0.02, 0.56), 0.2, leaf, apple, seed=3, apples=3)
    s.ball((0, -0.2, 0.52), 0.08, apple, head)  # the face: one perfect apple
    for x in (-0.03, 0.03):
        s.ball((x, -0.27, 0.54), 0.014, eye, head)
    legs = critters._legs(body, {"fl": (-0.08, -0.06, 0.16), "fr": (0.08, -0.06, 0.16),
                                 "bl": (-0.08, 0.07, 0.16), "br": (0.08, 0.07, 0.16)}, 0.15, 0.03, bark)
    root.scale = (1.55, 1.55, 1.55)
    return dict(root=root, body=body, head=head, legs=legs, lie=0.1), critters.beast


def grafted_tree():
    """Quill's Grafted Tree: an old apple tree grafted over and over, walking on its roots."""
    bark = s.material("#6a6460", pattern=("stripes", "#4a4440", 16, 0.6))
    leaf = s.material("#7a8a5a", pattern=("clumps", "#5a6a40", 4.5, 0.55))
    apple = s.material("#d83a2a")
    tape = s.material("#d8cfa8")
    eye = s.material("#ffe070", glow=True)
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.cylinder((0, 0, 0.42), 0.2, 0.62, bark, body, radius_top=0.15, segments=14)
    for z in (0.32, 0.55):
        s.cylinder((0, 0, z), 0.215 - z * 0.08, 0.05, tape, body)
    # A face in the bark.
    s.ball((0, -0.17, 0.55), (0.07, 0.03, 0.05), s.material("#2a2018"), body)
    for x in (-0.07, 0.07):
        s.ball((x, -0.19, 0.64), 0.03, eye, body)
    head = joint("head", (0, 0, 0.75), body)
    for i, (dx, dz, r) in enumerate(((0, 0.95, 0.42), (-0.32, 0.82, 0.3), (0.33, 0.84, 0.3))):
        s.limb((0, 0, 0.7), (dx * 0.8, 0, dz - 0.1), 0.06, bark, head, end_radius=0.04)
        s.cylinder((dx * 0.5, 0, 0.78), 0.065, 0.04, tape, head)
        _apple_crown(head, (dx, 0.02, dz), r, leaf, apple, seed=11 + i, apples=7)
    # Arms of branch for the sweep.
    for x in (-0.2, 0.2):
        s.limb((x, 0, 0.6), (x * 2.4, -0.1, 0.42), 0.045, bark, body, end_radius=0.02)
    legs = critters._legs(body, {"fl": (-0.14, -0.1, 0.16), "fr": (0.14, -0.1, 0.16),
                                 "bl": (-0.14, 0.1, 0.16), "br": (0.14, 0.1, 0.16)}, 0.16, 0.05, bark)
    return dict(root=root, body=body, head=head, legs=legs, lie=0.2), critters.beast


def snoligoster():
    """The snoligoster of the southern swamps: a long scaly body, no legs, a spike on its back, and a propeller for a tail."""
    hide = s.material("#4a6a3a", pattern=("clumps", "#3a5a2a", 8.0, 0.55))
    belly = s.material("#b8b088")
    dark = s.material("#1a1210")
    bone = s.material("#e8dcc0")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.02, 0.13), (0.15, 0.36, 0.11), hide, body)
    s.ball((0, 0.0, 0.08), (0.12, 0.3, 0.06), belly, body)
    s.limb((0, 0.0, 0.22), (0, 0.0, 0.42), 0.04, bone, body, end_radius=0.005)  # the spike
    head = joint("head", (0, -0.32, 0.14), body)
    s.ball((0, -0.42, 0.13), (0.1, 0.16, 0.07), hide, head)
    for x in (-0.05, 0.05):
        s.ball((x, -0.36, 0.2), 0.03, s.material("#e8d040", glow=True), head)
        s.ball((x * 1.4, -0.54, 0.1), (0.012, 0.03, 0.01), bone, head)  # teeth
    s.ball((0, -0.56, 0.12), (0.05, 0.03, 0.03), dark, head)
    tail = joint("tail", (0, 0.36, 0.13), body)
    s.limb((0, 0.36, 0.13), (0, 0.6, 0.12), 0.06, hide, tail, end_radius=0.025)
    prop = joint("prop", (0, 0.62, 0.12), tail)
    for a in (0, 2.1, 4.2):
        blade = s.box((0, 0.62, 0.12), (0.03, 0.02, 0.18), s.material("#a8a090"), prop)
        blade.rotation_euler = (0, a, 0)
    root.scale = (1.45, 1.45, 1.45)

    def slither(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        rot(rig["prop"], y=frame * 1.1)
        if anim == "idle":
            rot(rig["tail"], z=0.2 * math.sin(p))
            rot(rig["head"], z=0.12 * math.sin(p / 2))
        elif anim == "walk":
            rot(rig["body"], z=0.12 * math.sin(p))
            rot(rig["tail"], z=-0.4 * math.sin(p))
            rot(rig["head"], z=-0.15 * math.sin(p))
        elif anim == "attack":
            dy = [0.08, -0.16, -0.22, -0.06][frame]
            shift(rig["body"], dy=dy)
            rot(rig["head"], x=[0.2, -0.35, 0.25, 0.0][frame])
        elif anim == "cast":
            shift(rig["body"], dz=0.04 * frame)
            rot(rig["body"], x=-0.3)
        elif anim == "hurt":
            rot(rig["body"], z=0.3)
            rot(rig["head"], x=-0.3)
        elif anim == "down":
            rig["root"].rotation_euler = (0, 0, math.pi / 2)
            rot(rig["body"], y=math.pi * 0.92)
            shift(rig["body"], dz=0.12)

    return dict(root=root, body=body, head=head, tail=tail, prop=prop), slither


def calliope_engine():
    """The Marvelous's steam calliope, cut loose: a boiler and a rank of brass whistles on wheels."""
    iron = s.material("#3a3a46")
    brass = s.material("#d8b040")
    red = s.material("#b83a3a")
    gold = s.material("#f0d060")
    glow = s.material("#ff9040", glow=True)
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.box((0, 0.05, 0.3), (0.62, 0.5, 0.3), red, body, bevel=0.02)  # the wagon
    s.box((0, 0.05, 0.46), (0.66, 0.54, 0.03), gold, body)
    s.cylinder((0, 0.2, 0.62), 0.16, 0.36, iron, body, segments=14)  # boiler
    s.box((0, 0.36, 0.42), (0.14, 0.02, 0.08), glow, body)
    pipes = []
    for i, x in enumerate(np.linspace(-0.26, 0.26, 7)):
        h = 0.26 + 0.12 * (1 - abs(x) / 0.26)
        p = s.cylinder((x, -0.1, 0.48 + h / 2), 0.035, h, brass, body, segments=10)
        s.cylinder((x, -0.1, 0.48 + h), 0.045, 0.03, gold, body, segments=10)
        pipes.append((x, h))
    s.box((0, -0.24, 0.38), (0.5, 0.04, 0.1), s.material("#f4f0e6"), body)  # the keyboard
    wheels = []
    for i, x in enumerate((-0.3, 0.3)):
        for j, y in enumerate((-0.12, 0.24)):
            w = joint(f"wheel{i}{j}", (x, y, 0.13), body)
            s.cylinder((x, y, 0.13), 0.13, 0.05, gold, w, rotation=(0, math.pi / 2, 0), segments=14)
            s.box((x * 1.04, y, 0.13), (0.02, 0.22, 0.03), red, w)
            wheels.append(w)
    puffs = [s.ball((x, -0.1, 0.48 + h + 0.12), 0.07, s.material("#eeeef4"), body) for x, h in pipes[::2]]

    def machine(rig, anim, frame, frames):
        for i, p in enumerate(rig["puffs"]):
            p.hide_render = (frame + i) % 2 == 1
        spin = frame * math.pi / 4
        if anim == "walk":
            for w in rig["wheels"]:
                rot(w, x=-spin)
            shift(rig["body"], dz=0.012 * (frame % 2))
        elif anim == "idle":
            shift(rig["body"], dz=0.01 * (frame % 2))
        elif anim == "attack":
            shift(rig["body"], dy=[0.06, -0.1, -0.16, -0.05][frame], dz=0.03 if frame == 1 else 0)
            for p in rig["puffs"]:
                p.hide_render = False
        elif anim == "cast":
            shift(rig["body"], dz=0.03 * frame)
            for p in rig["puffs"]:
                p.hide_render = False
        elif anim == "hurt":
            rot(rig["body"], y=0.15, x=-0.08)
        elif anim == "down":
            rig["root"].rotation_euler = (0, 0, math.pi / 2)
            rot(rig["body"], y=math.pi / 2 * 0.85)
            shift(rig["body"], dz=-0.1)
            for p in rig["puffs"]:
                p.hide_render = False

    return dict(root=root, body=body, wheels=wheels, puffs=puffs), machine


BUILDERS = {
    "blightling": blightling,
    "grafted_tree": grafted_tree,
    "snoligoster": snoligoster,
    "calliope_engine": calliope_engine,
}


# ---- Objects and props -----------------------------------------------------------------------

def _finish(img, anchor, shadow=None):
    img = s.outline(img)
    if shadow:
        img = s.ground_shadow(img, (anchor[0] + 2, anchor[1] + 1), shadow)
    return img


def apple_tree(seed=1, blighted=False, scale=1.0):
    """An apple tree: a short, crooked trunk under a round crown hung with apples. 64x96 on (32, 84)."""
    s.clear_subject()
    rng = np.random.default_rng(seed)
    bark = s.material("#7a7470" if blighted else "#6a4428", pattern=("stripes", "#5a5450" if blighted else "#4e301c", 18, 0.6))
    leaf = s.material("#8a9a6a" if blighted else "#4f8a34", pattern=("clumps", "#6a7a50" if blighted else "#3c7028", 4.5, 0.55))
    leaf2 = s.material("#7a8a60" if blighted else "#5f9c3a", pattern=("clumps", "#5a6a48" if blighted else "#4a8030", 4.5, 0.6))
    apple = s.material("#d83a2a")
    apples = [s.material(c) for c in ("#d83a2a", "#e8c040", "#9ac040", "#c8502a")]
    k = scale
    trunk = s.cylinder((0, 0, 0.35 * k), 0.12 * k, 0.7 * k, bark, radius_top=0.09 * k)
    trunk.rotation_euler = (0, 0.08, 0)
    for a in (0.6, 2.6):
        s.limb((0, 0, 0.6 * k), (0.4 * k * math.cos(a), 0.1 * k * math.sin(a), 0.95 * k), 0.05 * k, bark, end_radius=0.03 * k)
    if blighted:
        s.cylinder((0, 0, 0.5 * k), 0.125 * k, 0.06 * k, s.material("#d8cfa8"))  # graft tape
    for i, (loc, r) in enumerate((((0, 0, 1.2), 0.55), ((-0.38, 0.05, 1.0), 0.38), ((0.4, 0.0, 1.02), 0.38), ((0, 0.1, 1.5), 0.4))):
        x, y, z = loc
        s.blob((x * k, y * k, z * k), r * k, leaf if i % 2 else leaf2, seed=seed * 10 + i, lumps=0.35)
    for i in range(10):
        a = rng.uniform(0.3, math.pi - 0.3)
        z = rng.uniform(0.95, 1.55)
        x = rng.uniform(-0.55, 0.55)
        mat = apple if blighted else apples[int(rng.integers(0, len(apples)))]
        s.ball((x * k, -0.48 * k * math.sin(a) - 0.05, z * k), 0.06 * k, mat)
    anchor = (32, 84)
    return _finish(s.render(64, 96, anchor), anchor, shadow=(20, 7)), anchor


def plot(seed=50):
    """A seed plot: a mound of turned earth with a stick to mark it. 32x32 on (16, 24)."""
    s.clear_subject()
    soil = s.material("#6a4a30", pattern=("clumps", "#5a3c26", 10.0, 0.5))
    s.blob((0, 0, 0.04), 0.3, soil, seed=seed, lumps=0.3, scale=(1.1, 0.9, 0.3))
    s.limb((0.12, -0.05, 0.0), (0.14, -0.06, 0.4), 0.02, s.material("#9a7a4a"))
    s.box((0.14, -0.08, 0.36), (0.12, 0.01, 0.07), s.material("#e8dcb8"))  # a label
    anchor = (16, 24)
    return _finish(s.render(32, 32, anchor), anchor, shadow=(10, 3)), anchor


def young_apple(seed=51):
    """An apple tree grown in a breath from one of Johnny's seeds, heavy with fruit (a smaller apple tree)."""
    img, anchor = apple_tree(seed, scale=0.82)
    return img, anchor


def grans_tree(seed=53):
    """The old apple tree in the yard where Ada was born: huge, crooked, a rope swing on one bough. 96x112 on (48, 100)."""
    s.clear_subject()
    rng = np.random.default_rng(seed)
    bark = s.material("#5a3a22", pattern=("stripes", "#3e2614", 14, 0.6))
    leaf = s.material("#4f8a34", pattern=("clumps", "#3c7028", 4.0, 0.55))
    leaf2 = s.material("#5f9c3a", pattern=("clumps", "#4a8030", 4.0, 0.6))
    s.cylinder((0, 0, 0.45), 0.22, 0.9, bark, radius_top=0.16, segments=14)
    s.limb((0, 0, 0.8), (0.8, -0.05, 1.05), 0.08, bark, end_radius=0.05)
    s.limb((0, 0, 0.8), (-0.7, 0.05, 1.15), 0.08, bark, end_radius=0.05)
    for a in (0.4, 2.2, 4.0, 5.4):
        s.limb((0, 0, 0.15), (0.35 * math.cos(a), 0.35 * math.sin(a), 0.0), 0.07, bark, end_radius=0.03)
    for i, (loc, r) in enumerate((((0, 0, 1.55), 0.7), ((-0.7, 0.05, 1.3), 0.5), ((0.75, 0.0, 1.3), 0.5),
                                  ((-0.2, 0.12, 2.0), 0.5), ((0.3, 0.1, 1.95), 0.48))):
        s.blob(loc, r, leaf if i % 2 else leaf2, seed=seed * 10 + i, lumps=0.35)
    for i in range(14):
        x, z = rng.uniform(-1.0, 1.0), rng.uniform(1.1, 2.1)
        s.ball((x, -0.55 - 0.1 * rng.random(), z), 0.065, s.material(["#d83a2a", "#e8c040", "#9ac040"][i % 3]))
    rope = s.material("#c8b088")
    for x in (0.52, 0.72):
        s.limb((x, -0.02, 0.98), (x, -0.05, 0.38), 0.012, rope)
    s.box((0.62, -0.05, 0.36), (0.3, 0.1, 0.03), s.material("#8a6a40"))  # the swing seat
    anchor = (48, 100)
    return _finish(s.render(96, 112, anchor), anchor, shadow=(32, 9)), anchor


def graft_bench(seed=54):
    """Quill's grafting bench: twigs bound in tape, a knife, a stack of printed labels. 48x40 on (24, 32)."""
    s.clear_subject()
    wood = s.material("#8a6a44", pattern=("stripes", "#6a4e30", 20, 0.6))
    s.box((0, 0, 0.36), (0.9, 0.42, 0.05), wood)
    for x in (-0.38, 0.38):
        for y in (-0.15, 0.15):
            s.box((x, y, 0.17), (0.05, 0.05, 0.34), wood)
    for i, x in enumerate((-0.3, -0.18, -0.06)):
        s.limb((x, -0.05, 0.4), (x + 0.04, 0.12, 0.42), 0.015, s.material("#6a5040"))
        s.cylinder((x + 0.02, 0.03, 0.41), 0.022, 0.03, s.material("#d8cfa8"), rotation=(math.pi / 2, 0, 0))
    s.box((0.2, 0.0, 0.42), (0.22, 0.16, 0.06), s.material("#f0e8d4"))  # labels
    s.box((0.2, -0.02, 0.455), (0.14, 0.01, 0.02), s.material("#a82a2a"))
    s.box((0.0, 0.1, 0.395), (0.18, 0.02, 0.01), s.material("#c8ccd4"))  # knife
    anchor = (24, 32)
    return _finish(s.render(48, 40, anchor), anchor, shadow=(20, 4)), anchor


def apple_crates(seed=55):
    """Crates of apples, every one the same red, stencilled ONE TRUE APPLE. 48x40 on (24, 32)."""
    s.clear_subject()
    wood = s.material("#b88a52", pattern=("stripes", "#9a6e3c", 26, 0.6))
    red = s.material("#d83a2a")
    for (x, y, z) in ((-0.22, 0, 0.15), (0.22, 0, 0.15), (0.0, 0.05, 0.45)):
        s.box((x, y, z), (0.42, 0.36, 0.3), wood, bevel=0.01)
        for dx in (-0.1, 0.0, 0.1):
            for dy in (-0.06, 0.06):
                s.ball((x + dx, y + dy, z + 0.16), 0.05, red)
        s.box((x, y - 0.185, z), (0.3, 0.01, 0.06), s.material("#a82a2a"))
    anchor = (24, 32)
    return _finish(s.render(48, 40, anchor), anchor, shadow=(20, 4)), anchor


def stage(seed=56):
    """The showboat's little stage: red curtains, footlights, a painted backdrop of a pine forest. 96x80 on (48, 70)."""
    s.clear_subject()
    boards = s.material("#9a6a3a", pattern=("stripes", "#7a5028", 22, 0.6))
    red = s.material("#a82a3a", pattern=("stripes", "#8a1a2a", 18, 0.6))
    gold = s.material("#e0b848")
    s.box((0, 0, 0.12), (1.9, 0.9, 0.24), boards)
    s.box((0, 0.42, 0.9), (1.9, 0.04, 1.3), s.material("#4a7a5a", pattern=("clumps", "#3a6a4a", 3.0, 0.5)))  # backdrop
    for x in (-0.85, 0.85):
        s.box((x, 0.2, 0.9), (0.25, 0.06, 1.4), red)
    s.box((0, 0.2, 1.62), (1.9, 0.06, 0.2), red)
    s.box((0, -0.45, 0.25), (1.9, 0.03, 0.04), gold)
    for x in np.linspace(-0.75, 0.75, 6):
        s.ball((x, -0.46, 0.28), 0.04, s.material("#fff0b0", glow=True))
    anchor = (48, 70)
    return _finish(s.render(96, 80, anchor), anchor, shadow=(44, 6)), anchor


def piano(seed=57):
    """An upright piano, a little the worse for river damp. 48x48 on (24, 40)."""
    s.clear_subject()
    wood = s.material("#4a2a1a", pattern=("stripes", "#3a1e12", 20, 0.6))
    s.box((0, 0, 0.45), (0.8, 0.32, 0.9), wood, bevel=0.02)
    s.box((0, -0.2, 0.5), (0.72, 0.14, 0.05), s.material("#f4f0e6"))
    for x in np.linspace(-0.3, 0.3, 9):
        s.box((x, -0.25, 0.53), (0.03, 0.06, 0.02), s.material("#1a1210"))
    s.box((0, -0.17, 0.75), (0.5, 0.01, 0.2), s.material("#e8dcb8"))  # music
    anchor = (24, 40)
    return _finish(s.render(48, 48, anchor), anchor, shadow=(20, 4)), anchor


def keelboat(seed=58, flag="#3f6fb5", heading=0.0, crew="#3f6fb5"):
    """A keelboat, long and narrow, a cabin amidships and a pole over the side. 64x64 on (32, 40)."""
    s.clear_subject()
    hull = s.material("#8a5a32", pattern=("stripes", "#6a4224", 24, 0.6))
    deck = s.material("#b88a52", pattern=("stripes", "#9a6e3c", 28, 0.6))
    group = s.pivot("boat", (0, 0, 0))
    s.ball((0, 0, 0.08), (0.28, 0.85, 0.12), hull, group)
    s.box((0, 0, 0.17), (0.42, 1.2, 0.04), deck, group)
    s.box((0, 0.1, 0.3), (0.34, 0.5, 0.24), s.material("#c8b080"), group)  # cabin
    s.box((0, 0.1, 0.43), (0.38, 0.54, 0.03), s.material("#7a5028"), group)
    s.limb((0, -0.35, 0.18), (0, -0.35, 0.9), 0.02, s.material("#6a4428"), group)  # mast
    s.box((0.09, -0.35, 0.82), (0.18, 0.01, 0.12), s.material(flag), group)
    s.limb((0.24, 0.45, 0.22), (0.5, 0.75, -0.1), 0.02, s.material("#9a7a4a"), group)  # the pole, in the water
    s.ball((0.18, 0.4, 0.3), (0.07, 0.07, 0.12), s.material(crew), group)  # a poler, bent to it
    s.ball((0.18, 0.37, 0.43), 0.06, s.material("#e0a878"), group)
    group.rotation_euler = (0, 0, heading)
    anchor = (32, 40)
    return _finish(s.render(64, 64, anchor), anchor), anchor


def keelboat_blue(seed=59):
    return keelboat(seed, flag="#3f6fb5", crew="#3f6fb5")


def keelboat_red(seed=60):
    return keelboat(seed, flag="#c83a2a", crew="#c83a2a")


def snag(seed=61):
    """A sunk log with its roots up, sticking out of the river. 32x32 on (16, 24)."""
    s.clear_subject()
    bark = s.material("#5a4030", pattern=("stripes", "#3e2a1e", 16, 0.6))
    log = s.cylinder((0, 0, 0.05), 0.1, 0.7, bark, rotation=(0, math.pi / 2, 0.4))
    for a in (0.3, 1.4, 2.6):
        s.limb((0.3, -0.1, 0.05), (0.3 + 0.2 * math.cos(a), -0.1, 0.05 + 0.25 * math.sin(a)), 0.025, bark)
    anchor = (16, 24)
    return _finish(s.render(32, 32, anchor), anchor), anchor


def showboat(seed=62):
    """The Marvelous, moored: a white two-deck showboat with a red paddlewheel and gilt lettering. 160x112 on (80, 96)."""
    s.clear_subject()
    white = s.material("#f0ece0")
    trim = s.material("#c83a3a")
    gold = s.material("#e0b848")
    dark = s.material("#2a2430")
    s.box((0, 0, 0.12), (4.0, 1.6, 0.24), s.material("#3a2a22"))  # hull
    s.box((0, 0, 0.5), (3.8, 1.5, 0.52), white)  # main deck cabin
    s.box((0, -0.76, 0.28), (3.9, 0.04, 0.06), trim)
    for x in np.linspace(-1.6, 1.6, 9):
        s.box((x, -0.76, 0.52), (0.14, 0.02, 0.26), dark)  # windows
    s.box((0, 0.1, 0.95), (3.2, 1.2, 0.38), white)  # upper deck
    s.box((0, -0.51, 1.05), (2.4, 0.02, 0.14), gold)  # name board
    s.box((0, -0.53, 1.05), (2.0, 0.01, 0.06), trim)
    s.box((0, 0.1, 1.17), (3.3, 1.3, 0.04), trim)
    for x in (-0.5, 0.5):
        s.cylinder((x, 0.3, 1.6), 0.09, 0.9, dark, segments=12)  # stacks
        s.cylinder((x, 0.3, 2.06), 0.13, 0.06, gold, segments=12)
    wheel = s.cylinder((2.05, 0.1, 0.5), 0.5, 0.5, trim, rotation=(0, math.pi / 2, 0), segments=18)
    for a in np.linspace(0, math.pi, 7)[:-1]:
        b = s.box((2.05, 0.1, 0.5), (0.52, 0.04, 1.0), s.material("#8a2a2a"))
        b.rotation_euler = (a, 0, 0)
    anchor = (80, 96)
    return _finish(s.render(160, 112, anchor), anchor), anchor


PROPS = ["plot", "young_apple", "grans_tree", "graft_bench", "apple_crates", "stage", "piano",
         "keelboat_blue", "keelboat_red", "snag", "showboat"]


def objects():
    """Object tiles for the objects atlas."""
    return {
        "AppleTree": dict(variants=[apple_tree(71), apple_tree(72)]),
        "BlightTree": dict(variants=[apple_tree(73, blighted=True), apple_tree(74, blighted=True)]),
    }
