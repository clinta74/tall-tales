"""
The animals of the later regions, matched to the land: the northern forest (lynx, badger, moose),
the Appalachian hills (copperheads, cave bats, the eastern panther), the river country
(cottonmouths, raccoons, snapping turtles, rats, alligators), the plains and desert (grizzlies,
bison, buzzards, scorpions, tarantulas, diamondbacks, javelinas, mountain lions), and the mill
towns and coast (rats, crows, crabs, gulls). Several are the Act I builders in other colours.
"""
import math

from . import stage as s
from .people import joint, rot, shift
from . import critters
from . import fauna


# ---- Variants of the Act I animals -------------------------------------------------------------

def lynx():
    return fauna.bobcat("#8a8478", "#4a4640", "#e0dcd0", size=1.3, tufts=0.12)


def copperhead():
    return fauna.rattlesnake("#b0703a", "#6a3a1e", rattle_on=False)


def cottonmouth():
    return fauna.rattlesnake("#3a3a30", "#1e1e18", rattle_on=False, mouth="#f4f0e8")


def diamondback():
    return fauna.rattlesnake("#a89870", "#5a4a30")


def grizzly():
    return fauna.black_bear("#6a4a2e", "#4a3220", "#a88a6a", size=1.75, hump=0.2)


def javelina():
    return fauna.wild_boar("#5a5a52", "#3a3a34", size=1.05, collar="#c8c4b8")


def tarantula():
    return fauna.wolf_spider("#4a3024", "#c86a2a", size=1.6)


# ---- New animals -------------------------------------------------------------------------------

def _big_cat(fur_colour, dark, pale_colour, size):
    """A panther or a mountain lion: long and low, a small head, a long heavy tail."""
    fur = s.material(fur_colour, pattern=("clumps", dark, 6.0, 0.4))
    pale = s.material(pale_colour)
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.3), (0.12, 0.34, 0.12), fur, body)
    s.ball((0, -0.1, 0.25), (0.08, 0.18, 0.06), pale, body)
    head = joint("head", (0, -0.32, 0.38), body)
    s.ball((0, -0.36, 0.4), (0.1, 0.1, 0.09), fur, head)
    s.ball((0, -0.45, 0.37), (0.055, 0.04, 0.04), pale, head)
    for x in (-1, 1):
        s.ball((0.07 * x, -0.33, 0.49), (0.03, 0.02, 0.035), fur, head)
        s.ball((0.04 * x, -0.45, 0.42), 0.015, s.material("#e0d040", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.07, -0.2, 0.27), "fr": (0.07, -0.2, 0.27),
                                 "bl": (-0.07, 0.24, 0.27), "br": (0.07, 0.24, 0.27)}, 0.25, 0.04, fur, hoof=fur)
    tail = joint("tail", (0, 0.36, 0.33), body)
    for i in range(8):
        t = i / 7
        s.ball((0, 0.38 + 0.2 * t, 0.3 - 0.18 * t + 0.14 * t * t), 0.03, s.material(dark) if i == 7 else fur, tail)
    root.scale = (size, size, size)
    return dict(root=root, body=body, head=head, legs=legs, tail=tail, lie=0.15), critters.beast


def panther():
    """The eastern panther: the East's mountain lion, dark tawny, at home in wooded hills."""
    return _big_cat("#8a6a48", "#3a2a1e", "#d8c8b0", 1.35)


def mountain_lion():
    """A mountain lion of the mesas: pale tan, long-tailed, quiet."""
    return _big_cat("#c09a6a", "#4a3422", "#ece0c8", 1.35)


def badger():
    """A badger: flat and wide and furious, a white stripe down its face, big digging claws."""
    fur = s.material("#7a7468", pattern=("clumps", "#4a4640", 9.0, 0.55))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.16), (0.17, 0.24, 0.1), fur, body)
    head = joint("head", (0, -0.22, 0.18), body)
    s.ball((0, -0.26, 0.18), (0.1, 0.1, 0.07), s.material("#1e1c1a"), head)
    s.ball((0, -0.27, 0.22), (0.03, 0.12, 0.03), s.material("#f0ece4"), head)
    s.ball((0, -0.36, 0.17), 0.02, s.material("#1a1414"), head)
    for x in (-0.04, 0.04):
        s.ball((x, -0.33, 0.21), 0.012, s.material("#e8c040", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.1, -0.12, 0.1), "fr": (0.1, -0.12, 0.1),
                                 "bl": (-0.1, 0.16, 0.1), "br": (0.1, 0.16, 0.1)}, 0.09, 0.035, fur, hoof=s.material("#e8e0d0"))
    root.scale = (1.4, 1.4, 1.4)
    return dict(root=root, body=body, head=head, legs=legs, lie=0.08), critters.beast


def moose():
    """A bull moose: tall as a doorway at the shoulder, a dewlap, and antlers like shovels."""
    hide = s.material("#4a3828", pattern=("clumps", "#2e2218", 6.0, 0.55))
    antler = s.material("#d8c8a0")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.05, 0.58), (0.18, 0.38, 0.2), hide, body)
    s.ball((0, -0.18, 0.7), (0.16, 0.14, 0.14), hide, body)
    head = joint("head", (0, -0.38, 0.72), body)
    s.ball((0, -0.46, 0.7), (0.08, 0.16, 0.08), hide, head)
    s.ball((0, -0.42, 0.6), (0.03, 0.04, 0.07), hide, head)  # the dewlap
    for x in (-1, 1):
        s.box((0.2 * x, -0.4, 0.86), (0.26, 0.12, 0.03), antler, head, rotation=(0, -0.3 * x, 0))
        s.limb((0.06 * x, -0.4, 0.78), (0.12 * x, -0.4, 0.84), 0.02, antler, head)
        s.ball((0.05 * x, -0.54, 0.74), 0.016, s.material("#e8b040", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.1, -0.22, 0.46), "fr": (0.1, -0.22, 0.46),
                                 "bl": (-0.1, 0.3, 0.46), "br": (0.1, 0.3, 0.46)}, 0.44, 0.04, hide, hoof=s.material("#1e1612"))
    root.scale = (1.0, 1.0, 1.0)
    return dict(root=root, body=body, head=head, legs=legs, lie=0.35), critters.beast


def bison():
    """A bison bull: a great dark hump of a front end, a beard, short hooked horns."""
    hide = s.material("#4a3220", pattern=("clumps", "#2e1e12", 6.0, 0.55))
    shag = s.material("#6a4a2e", pattern=("clumps", "#4a3220", 10.0, 0.55))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.12, 0.36), (0.17, 0.3, 0.17), hide, body)
    s.ball((0, -0.12, 0.44), (0.21, 0.22, 0.26), shag, body)  # the hump and mane
    head = joint("head", (0, -0.32, 0.36), body)
    s.ball((0, -0.38, 0.32), (0.12, 0.12, 0.13), shag, head)
    s.ball((0, -0.4, 0.2), (0.06, 0.05, 0.07), shag, head)  # the beard
    for x in (-1, 1):
        s.limb((0.1 * x, -0.36, 0.42), (0.16 * x, -0.38, 0.48), 0.025, s.material("#2a2420"), head, end_radius=0.008)
        s.ball((0.07 * x, -0.47, 0.36), 0.016, s.material("#e8a040", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.1, -0.16, 0.24), "fr": (0.1, -0.16, 0.24),
                                 "bl": (-0.1, 0.28, 0.24), "br": (0.1, 0.28, 0.24)}, 0.22, 0.05, hide, hoof=s.material("#1a1410"))
    root.scale = (1.5, 1.5, 1.5)
    return dict(root=root, body=body, head=head, legs=legs, lie=0.2), critters.beast


def cave_bat():
    """A cave bat as big as a crow: leather wings, ears, teeth."""
    hide = s.material("#3a2e2a")
    wing = s.material("#5a4440")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0.35), root)
    s.ball((0, 0, 0.4), (0.07, 0.07, 0.09), hide, body)
    head = joint("head", (0, -0.04, 0.5), body)
    s.ball((0, -0.04, 0.5), 0.055, hide, head)
    for x in (-1, 1):
        s.cylinder((0.04 * x, -0.04, 0.57), 0.025, 0.06, hide, head, radius_top=0.0, segments=6)
        s.ball((0.02 * x, -0.09, 0.51), 0.01, s.material("#ff4030", glow=True), head)
    wings = []
    for x in (-1, 1):
        w = joint(f"wing{x}", (0.06 * x, 0, 0.42), body)
        s.box((0.2 * x, 0.02, 0.42), (0.3, 0.12, 0.012), wing, w)
        s.limb((0.06 * x, 0, 0.44), (0.34 * x, 0.0, 0.48), 0.008, hide, w)
        wings.append((w, x))
    root.scale = (1.3, 1.3, 1.3)

    def flap(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        beat = math.sin(p * 2)
        for w, x in rig["wings"]:
            rot(w, y=x * 0.8 * beat)
        shift(rig["body"], dz=0.04 * beat)
        if anim == "attack":
            shift(rig["body"], dy=[0.04, -0.12, -0.18, -0.04][frame], dz=-0.05 * frame)
        elif anim == "hurt":
            rot(rig["body"], x=-0.4)
        elif anim == "down":
            shift(rig["body"], dz=-0.36)
            rot(rig["body"], y=math.pi / 2)

    return dict(root=root, body=body, head=head, wings=wings), flap


def raccoon():
    """A raccoon: grey and ringtailed, a bandit's mask, quick little hands."""
    fur = s.material("#7a766e", pattern=("clumps", "#4e4a44", 9.0, 0.5))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.2), (0.12, 0.18, 0.12), fur, body)
    head = joint("head", (0, -0.16, 0.26), body)
    s.ball((0, -0.2, 0.28), (0.09, 0.08, 0.08), s.material("#c8c4bc"), head)
    s.box((0, -0.27, 0.3), (0.16, 0.02, 0.04), s.material("#1e1c1a"), head)  # the mask
    for x in (-1, 1):
        s.cylinder((0.06 * x, -0.18, 0.36), 0.03, 0.06, fur, head, radius_top=0.0, segments=8)
        s.ball((0.035 * x, -0.28, 0.31), 0.012, s.material("#f0e060", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.06, -0.1, 0.13), "fr": (0.06, -0.1, 0.13),
                                 "bl": (-0.06, 0.12, 0.13), "br": (0.06, 0.12, 0.13)}, 0.12, 0.025, fur, hoof=s.material("#2a2420"))
    tail = joint("tail", (0, 0.2, 0.22), body)
    for i in range(5):
        s.ball((0, 0.22 + 0.06 * i, 0.22 + 0.02 * i), 0.04, s.material("#1e1c1a" if i % 2 else "#a8a49c"), tail)
    root.scale = (1.3, 1.3, 1.3)
    return dict(root=root, body=body, head=head, legs=legs, tail=tail, lie=0.1), critters.beast


def snapping_turtle():
    """A snapping turtle: a mossy shell like a rock, a hooked beak, a temper."""
    shell = s.material("#4a4a32", pattern=("clumps", "#2e3020", 6.0, 0.55))
    skin = s.material("#6a6a48")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.12), (0.22, 0.26, 0.1), shell, body)
    for i in range(3):
        s.ball((0, -0.08 + 0.12 * i, 0.21), (0.04, 0.05, 0.03), shell, body)
    head = joint("head", (0, -0.24, 0.1), body)
    s.limb((0, -0.2, 0.1), (0, -0.32, 0.12), 0.05, skin, head)
    s.ball((0, -0.36, 0.13), (0.06, 0.07, 0.05), skin, head)
    s.limb((0, -0.42, 0.13), (0, -0.44, 0.09), 0.015, s.material("#2a2a20"), head)  # the beak
    for x in (-0.03, 0.03):
        s.ball((x, -0.39, 0.16), 0.01, s.material("#e8c040", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.16, -0.12, 0.08), "fr": (0.16, -0.12, 0.08),
                                 "bl": (-0.16, 0.18, 0.08), "br": (0.16, 0.18, 0.08)}, 0.06, 0.04, skin)
    root.scale = (1.4, 1.4, 1.4)
    return dict(root=root, body=body, head=head, legs=legs, lie=0.05), critters.beast


def river_rat():
    """A rat, as big as a cat and twice as bold: river docks, ships' holds, mill cellars."""
    fur = s.material("#5a5048", pattern=("clumps", "#3a342e", 10.0, 0.5))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.12), (0.08, 0.15, 0.08), fur, body)
    head = joint("head", (0, -0.12, 0.14), body)
    s.ball((0, -0.17, 0.13), (0.05, 0.08, 0.05), fur, head)
    s.ball((0, -0.25, 0.12), 0.015, s.material("#d88a8a"), head)
    for x in (-1, 1):
        s.ball((0.04 * x, -0.12, 0.19), (0.03, 0.01, 0.03), s.material("#c88a8a"), head)
        s.ball((0.025 * x, -0.21, 0.15), 0.01, s.material("#ff4030", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.04, -0.08, 0.06), "fr": (0.04, -0.08, 0.06),
                                 "bl": (-0.04, 0.1, 0.06), "br": (0.04, 0.1, 0.06)}, 0.05, 0.018, fur)
    tail = joint("tail", (0, 0.17, 0.1), body)
    s.limb((0, 0.17, 0.1), (0.05, 0.4, 0.03), 0.012, s.material("#c88a8a"), tail, end_radius=0.004)
    root.scale = (1.5, 1.5, 1.5)
    return dict(root=root, body=body, head=head, legs=legs, tail=tail, lie=0.05), critters.beast


def alligator():
    """An alligator: long, low, armoured, a smile full of teeth."""
    hide = s.material("#3a4a2a", pattern=("clumps", "#24301a", 9.0, 0.6))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.05, 0.1), (0.15, 0.32, 0.08), hide, body)
    for i in range(6):
        s.ball((0, -0.15 + 0.08 * i, 0.17), (0.05, 0.03, 0.025), hide, body)
    head = joint("head", (0, -0.3, 0.1), body)
    s.ball((0, -0.42, 0.1), (0.08, 0.18, 0.05), hide, head)
    for i in range(4):
        s.ball((0.06 * (1 if i % 2 else -1), -0.4 - 0.05 * i, 0.07), (0.008, 0.008, 0.016), s.material("#f0ece0"), head)
    for x in (-0.05, 0.05):
        s.ball((x, -0.36, 0.15), 0.018, s.material("#e8d040", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.14, -0.15, 0.08), "fr": (0.14, -0.15, 0.08),
                                 "bl": (-0.14, 0.2, 0.08), "br": (0.14, 0.2, 0.08)}, 0.07, 0.035, hide)
    tail = joint("tail", (0, 0.35, 0.09), body)
    for i in range(6):
        s.ball((0, 0.4 + 0.08 * i, 0.08), 0.07 - 0.009 * i, hide, tail)
    root.scale = (1.35, 1.35, 1.35)
    return dict(root=root, body=body, head=head, legs=legs, tail=tail, lie=0.05), critters.beast


def _bird(feather, wing_colour, beak_colour, size, neck=False):
    """A big bird on the wing: a buzzard, a crow, a gull."""
    plume = s.material(feather)
    wing = s.material(wing_colour)
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0.32), root)
    s.ball((0, 0.02, 0.38), (0.07, 0.14, 0.07), plume, body)
    s.box((0, 0.17, 0.38), (0.1, 0.1, 0.015), wing, body)  # the tail
    head = joint("head", (0, -0.12, 0.44), body)
    s.ball((0, -0.14, 0.45), 0.05 if not neck else 0.04, s.material("#c84a3a") if neck else plume, head)
    s.limb((0, -0.18, 0.45), (0, -0.25, 0.43), 0.015, s.material(beak_colour), head, end_radius=0.004)
    for x in (-0.025, 0.025):
        s.ball((x, -0.17, 0.47), 0.008, s.material("#f0e040", glow=True), head)
    wings = []
    for x in (-1, 1):
        w = joint(f"wing{x}", (0.05 * x, 0, 0.4), body)
        s.box((0.24 * x, 0.02, 0.4), (0.4, 0.13, 0.015), wing, w)
        wings.append((w, x))
    root.scale = (size, size, size)

    def soar(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        beat = math.sin(p * (2 if anim in ("walk", "attack") else 1))
        for w, x in rig["wings"]:
            rot(w, y=x * 0.5 * beat)
        shift(rig["body"], dz=0.03 * beat)
        if anim == "attack":
            shift(rig["body"], dy=[0.04, -0.14, -0.22, -0.06][frame], dz=-0.06 * frame)
        elif anim == "hurt":
            rot(rig["body"], x=-0.4)
        elif anim == "down":
            shift(rig["body"], dz=-0.32)
            rot(rig["body"], y=math.pi / 2)

    return dict(root=root, body=body, head=head, wings=wings), soar


def buzzard():
    return _bird("#2e2622", "#3a302a", "#e8e0d0", 1.4, neck=True)


def crow():
    return _bird("#1a1a20", "#24242c", "#2a2a30", 1.1)


def gull():
    return _bird("#f0f0ec", "#a8b0b8", "#e8b040", 1.2)


def scorpion():
    """A scorpion as long as your forearm: pincers out, the stinger curled over its back."""
    shell = s.material("#a87a3a", pattern=("stripes", "#6a4a20", 14, 0.5))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0.04), root)
    s.ball((0, 0.02, 0.08), (0.08, 0.14, 0.04), shell, body)
    claws = []
    for x in (-1, 1):
        c = joint(f"claw{x}", (0.06 * x, -0.12, 0.08), body)
        s.limb((0.06 * x, -0.12, 0.08), (0.12 * x, -0.22, 0.09), 0.018, shell, c)
        s.ball((0.13 * x, -0.27, 0.09), (0.04, 0.05, 0.025), shell, c)
        claws.append((c, x))
        for k in range(3):
            s.limb((0.06 * x, -0.04 + 0.06 * k, 0.06), (0.16 * x, -0.04 + 0.08 * k, 0.0), 0.008, shell, body)
    tail = joint("tail", (0, 0.14, 0.08), body)
    pts = [(0, 0.14, 0.08), (0, 0.24, 0.14), (0, 0.27, 0.26), (0, 0.22, 0.36), (0, 0.12, 0.38)]
    for a, b in zip(pts, pts[1:]):
        s.limb(a, b, 0.022, shell, tail)
    s.limb((0, 0.12, 0.38), (0, 0.06, 0.32), 0.012, s.material("#3a2010"), tail, end_radius=0.002)
    root.scale = (1.6, 1.6, 1.6)

    def sting(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        for c, x in rig["claws"]:
            rot(c, z=0.2 * x * math.sin(p))
        shift(rig["body"], dx=0.01 * math.sin(p * 2) if anim == "walk" else 0)
        if anim == "attack":
            rot(rig["tail"], x=[0.2, -0.6, -1.1, -0.3][frame])
            shift(rig["body"], dy=[0.02, -0.06, -0.08, -0.02][frame])
        elif anim == "hurt":
            rot(rig["body"], z=0.3)
        elif anim == "down":
            rot(rig["body"], y=math.pi)
            shift(rig["body"], dz=0.08)

    return dict(root=root, body=body, claws=claws, tail=tail), sting


def crab():
    """A shore crab, sideways and cross, one claw bigger than the other."""
    shell = s.material("#c8583a", pattern=("clumps", "#8a3a24", 8.0, 0.5))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0.04), root)
    s.ball((0, 0, 0.1), (0.15, 0.1, 0.06), shell, body)
    for x in (-0.04, 0.04):
        s.limb((x, -0.06, 0.13), (x, -0.08, 0.19), 0.008, shell, body)
        s.ball((x, -0.08, 0.2), 0.015, s.material("#1a1414"), body)
    claws = []
    for x, big in ((-1, 0.07), (1, 0.05)):
        c = joint(f"claw{x}", (0.12 * x, -0.06, 0.1), body)
        s.limb((0.12 * x, -0.06, 0.1), (0.18 * x, -0.14, 0.14), 0.02, shell, c)
        s.ball((0.2 * x, -0.18, 0.15), (big, big * 0.8, big * 0.6), shell, c)
        claws.append((c, x))
        for k in range(3):
            s.limb((0.1 * x, 0.0 + 0.04 * k, 0.08), (0.22 * x, 0.02 + 0.05 * k, 0.0), 0.01, shell, body)
    root.scale = (1.5, 1.5, 1.5)

    def scuttle(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        shift(rig["body"], dx=0.03 * math.sin(p * 2) if anim == "walk" else 0)
        for c, x in rig["claws"]:
            rot(c, x=0.3 * math.sin(p + x))
        if anim == "attack":
            for c, x in rig["claws"]:
                rot(c, x=[-0.3, -0.9, 0.4, 0.0][frame])
        elif anim == "hurt":
            rot(rig["body"], z=0.3)
        elif anim == "down":
            rot(rig["body"], y=math.pi)
            shift(rig["body"], dz=0.08)

    return dict(root=root, body=body, claws=claws), scuttle


# ---- Folklore ----------------------------------------------------------------------------------

def agropelter():
    """
    The agropelter: an ape-ish thing of the northern woods that lives in hollow trees and hurls
    dead branches at woodsmen. Wiry and hunched, all bristles, with a long sour face and arms
    like whips that hang to the ground.
    """
    fur = s.material("#4a4038", pattern=("clumps", "#2a241e", 11.0, 0.55))
    face = s.material("#a8a090")
    dark = s.material("#1e1a16")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    # A lean chest leaning forward over short bowed legs.
    s.ball((0, 0.02, 0.42), (0.13, 0.11, 0.2), fur, body, rotation=(0.35, 0, 0))
    s.ball((0, 0.05, 0.28), (0.1, 0.09, 0.09), fur, body)
    for x in (-1, 1):
        s.ball((0.07 * x, -0.04, 0.58), (0.05, 0.04, 0.03), s.material("#5e5246"), body)  # bristling shoulders
    head = joint("head", (0, -0.08, 0.62), body)
    s.ball((0, -0.1, 0.66), (0.075, 0.07, 0.085), fur, head)
    s.ball((0, -0.16, 0.62), (0.05, 0.045, 0.075), face, head)  # the long sour face
    s.box((0, -0.2, 0.6), (0.05, 0.01, 0.006), dark, head)       # a scowl
    for x in (-1, 1):
        s.ball((0.028 * x, -0.2, 0.675), 0.018, s.material("#ff5020", glow=True), head)
        s.box((0.026 * x, -0.2, 0.69), (0.03, 0.01, 0.008), dark, head, rotation=(0, 0.35 * x, 0))  # a frown
        s.cylinder((0.06 * x, -0.08, 0.73), 0.022, 0.05, fur, head, radius_top=0.0, segments=6)    # tufted ears
    for k in range(5):
        s.cylinder((-0.04 + 0.02 * k, -0.04, 0.74), 0.01, 0.06, fur, head, radius_top=0.0, segments=5,
                   rotation=(-0.4, 0.3 * (k - 2), 0))  # a crest of bristles
    arms = {}
    for x, name in ((-1, "left"), (1, "right")):
        # Arms like whips: long, thin, knotted at the elbow, hanging to the ground.
        sh = joint(f"arm_{name}", (0.13 * x, -0.04, 0.55), body)
        s.limb((0.13 * x, -0.04, 0.55), (0.17 * x, -0.07, 0.3), 0.025, fur, sh, end_radius=0.02)
        s.ball((0.17 * x, -0.07, 0.3), 0.024, fur, sh)
        s.limb((0.17 * x, -0.07, 0.3), (0.18 * x, -0.1, 0.06), 0.018, fur, sh, end_radius=0.014)
        s.ball((0.18 * x, -0.11, 0.05), (0.035, 0.04, 0.022), face, sh)  # big knuckly hands
        arms[name] = sh
    legs = {}
    for x, name in ((-1, "left"), (1, "right")):
        hip = joint(f"leg_{name}", (0.06 * x, 0.06, 0.26), body)
        s.limb((0.06 * x, 0.06, 0.26), (0.09 * x, 0.02, 0.13), 0.03, fur, hip, end_radius=0.025)
        s.limb((0.09 * x, 0.02, 0.13), (0.07 * x, 0.06, 0.02), 0.025, fur, hip, end_radius=0.02)
        s.ball((0.07 * x, 0.02, 0.015), (0.03, 0.055, 0.018), face, hip)
        legs[name] = hip
    root.scale = (1.4, 1.4, 1.4)

    def pelt(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        a, l, body, head = rig["arms"], rig["legs"], rig["body"], rig["head"]
        if anim == "idle":
            shift(body, dz=0.01 * math.sin(p))
            rot(a["left"], x=0.1 * math.sin(p), y=-0.1)
            rot(a["right"], x=-0.1 * math.sin(p), y=0.1)
            rot(head, z=0.25 * math.sin(p / 2))
        elif anim == "walk":
            # A bow-legged, knuckling lope.
            sw = 0.55 * math.sin(p)
            rot(l["left"], x=sw)
            rot(l["right"], x=-sw)
            rot(a["left"], x=-sw * 0.8)
            rot(a["right"], x=sw * 0.8)
            shift(body, dz=0.02 * abs(math.cos(p)))
            rot(body, z=0.08 * math.sin(p))
        elif anim == "attack":
            # Reach back over the shoulder, then whip the arm over and let fly.
            arm, lean = [(2.3, 0.12), (3.0, 0.2), (-1.3, -0.25), (-0.6, -0.1)][frame]
            rot(a["right"], x=arm)
            rot(a["left"], x=-0.4 * (1 if frame >= 2 else -1))
            rot(body, x=-lean)
            shift(body, dy=-0.04 if frame >= 2 else 0.03)
        elif anim == "cast":
            # Arms up, hooting at you.
            rot(a["left"], x=-2.6, y=-0.3)
            rot(a["right"], x=-2.6, y=0.3)
            rot(head, x=-0.3)
            shift(body, dz=0.02 * frame)
        elif anim == "hurt":
            rot(body, x=0.3)
            shift(body, dy=0.06)
            rot(a["left"], x=-1.0)
            rot(a["right"], x=-1.0)
            rot(head, x=-0.4)
        elif anim == "down":
            rig["root"].rotation_euler = (0, 0, math.pi / 2)
            rot(body, y=math.pi / 2 * 0.92)
            shift(body, dz=-0.1)
            rot(a["left"], x=-1.4)
            rot(a["right"], x=0.6)

    return dict(root=root, body=body, head=head, arms=arms, legs=legs), pelt


BUILDERS = {
    "agropelter": agropelter,
    "lynx": lynx, "copperhead": copperhead, "cottonmouth": cottonmouth, "diamondback": diamondback,
    "grizzly": grizzly, "javelina": javelina, "tarantula": tarantula,
    "panther": panther, "mountain_lion": mountain_lion, "badger": badger, "moose": moose, "bison": bison,
    "cave_bat": cave_bat, "raccoon": raccoon, "snapping_turtle": snapping_turtle, "river_rat": river_rat,
    "alligator": alligator, "buzzard": buzzard, "crow": crow, "gull": gull, "scorpion": scorpion, "crab": crab,
}
