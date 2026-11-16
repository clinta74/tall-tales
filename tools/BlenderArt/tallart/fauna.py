"""
Animals: the ordinary, dangerous creatures of the country, which most fights are with (wolves,
coyotes, bobcats, boars, snakes, spiders, bears), and the rarer Act I folklore critters seen
among them (the splinter cat, the whirling whimpus, the hugag).
"""
import math

import numpy as np

from . import stage as s
from .people import joint, rot, shift
from . import critters


# ---- The ordinary animals --------------------------------------------------------------------

def _canine(fur_colour, dark, belly_colour, size, ear=0.07, snout=0.12, bushy=0.05, seed=0):
    """A wolf or a coyote: long legs, a long snout, ears up, a bushy tail held low."""
    fur = s.material(fur_colour, pattern=("clumps", dark, 8.0, 0.55))
    belly = s.material(belly_colour)
    nose = s.material("#1a1414")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.32), (0.12, 0.3, 0.12), fur, body)
    s.ball((0, -0.2, 0.34), (0.12, 0.12, 0.13), fur, body)  # the ruff
    s.ball((0, -0.06, 0.26), (0.09, 0.18, 0.06), belly, body)
    head = joint("head", (0, -0.28, 0.42), body)
    s.ball((0, -0.32, 0.45), (0.1, 0.1, 0.09), fur, head)
    s.ball((0, -0.32 - snout, 0.42), (0.05, snout * 0.7, 0.045), fur, head)
    s.ball((0, -0.36 - snout * 1.6, 0.43), 0.022, nose, head)
    for x in (-1, 1):
        s.cylinder((0.055 * x, -0.3, 0.55), ear, 0.12, fur, head, radius_top=0.0, segments=8)
        s.ball((0.045 * x, -0.4, 0.48), 0.018, s.material("#e8c040", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.07, -0.18, 0.27), "fr": (0.07, -0.18, 0.27),
                                 "bl": (-0.07, 0.22, 0.27), "br": (0.07, 0.22, 0.27)}, 0.25, 0.03, fur, hoof=nose)
    tail = joint("tail", (0, 0.32, 0.34), body)
    for i in range(5):
        t = i / 4
        s.ball((0, 0.34 + 0.12 * t, 0.32 - 0.1 * t), bushy + 0.02 * math.sin(t * math.pi), fur, tail)
    root.scale = (size, size, size)
    return dict(root=root, body=body, head=head, legs=legs, tail=tail, lie=0.15), critters.beast


def wolf():
    """A timber wolf: grey and heavy-shouldered, eyes like lamps."""
    return _canine("#7a7a80", "#4a4a52", "#c8c4bc", 1.3, ear=0.06, snout=0.13, bushy=0.06)


def coyote():
    """A coyote: smaller and rangier than a wolf, sandy, all ears."""
    return _canine("#b08a5a", "#7a5a38", "#e8d8b8", 1.1, ear=0.075, snout=0.12, bushy=0.05)


def bobcat(fur_colour="#a87a4a", spots="#5a3a22", pale_colour="#e8d8b8", size=1.2, tufts=0.06):
    """A bobcat: tawny and spotted, tufted ears, a stub of a tail. (A lynx is greyer, with longer tufts.)"""
    fur = s.material(fur_colour, pattern=("clumps", spots, 12.0, 0.6))
    pale = s.material(pale_colour)
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.02, 0.27), (0.12, 0.24, 0.11), fur, body)
    s.ball((0, -0.17, 0.26), (0.08, 0.06, 0.08), pale, body)
    head = joint("head", (0, -0.22, 0.35), body)
    s.ball((0, -0.27, 0.38), (0.12, 0.1, 0.1), fur, head)
    s.ball((0, -0.36, 0.35), (0.06, 0.04, 0.04), pale, head)
    for x in (-1, 1):
        s.cylinder((0.07 * x, -0.25, 0.49), 0.04, 0.1, fur, head, radius_top=0.0, segments=8)
        s.limb((0.07 * x, -0.25, 0.54), (0.075 * x, -0.25, 0.54 + tufts), 0.008, s.material("#1a1414"), head)  # ear tufts
        s.ball((0.13 * x, -0.27, 0.33), (0.03, 0.04, 0.05), pale, head)  # cheek ruffs
        s.ball((0.045 * x, -0.36, 0.41), 0.016, s.material("#d8e040", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.07, -0.15, 0.22), "fr": (0.07, -0.15, 0.22),
                                 "bl": (-0.07, 0.17, 0.22), "br": (0.07, 0.17, 0.22)}, 0.2, 0.035, fur, hoof=fur)
    tail = joint("tail", (0, 0.24, 0.33), body)
    s.ball((0, 0.27, 0.35), (0.035, 0.05, 0.035), fur, tail)
    root.scale = (size, size, size)
    return dict(root=root, body=body, head=head, legs=legs, tail=tail, lie=0.12), critters.beast


def wild_boar(hide_colour="#4a3a30", dark="#2e241e", size=1.25, collar=None):
    """A wild boar: a barrel of bristles on short legs, a ridge down the back, two tusks. (A javelina is greyer and smaller, with a pale collar.)"""
    hide = s.material(hide_colour, pattern=("clumps", dark, 10.0, 0.6))
    bristle = s.material("#2a201a")
    tusk = s.material("#f0e8d8")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.27), (0.17, 0.3, 0.17), hide, body)
    for i in range(6):
        s.ball((0, -0.12 + 0.08 * i, 0.43 - 0.02 * i), (0.03, 0.05, 0.05), bristle, body)
    head = joint("head", (0, -0.27, 0.27), body)
    s.ball((0, -0.32, 0.27), (0.12, 0.14, 0.12), hide, head)
    s.cylinder((0, -0.47, 0.24), 0.06, 0.06, s.material("#8a6a5a"), head, rotation=(math.pi / 2, 0, 0), segments=12)
    for x in (-1, 1):
        s.limb((0.05 * x, -0.42, 0.21), (0.08 * x, -0.48, 0.3), 0.012, tusk, head, end_radius=0.003)
        s.cylinder((0.07 * x, -0.26, 0.38), 0.035, 0.07, hide, head, radius_top=0.0, segments=8)
        s.ball((0.06 * x, -0.42, 0.32), 0.015, s.material("#e85030", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.09, -0.16, 0.17), "fr": (0.09, -0.16, 0.17),
                                 "bl": (-0.09, 0.2, 0.17), "br": (0.09, 0.2, 0.17)}, 0.15, 0.04, hide, hoof=bristle)
    if collar:
        s.cylinder((0, -0.2, 0.3), 0.16, 0.05, s.material(collar), body, rotation=(math.pi / 2, 0, 0), segments=14)
    tail = joint("tail", (0, 0.33, 0.33), body)
    s.limb((0, 0.33, 0.33), (0, 0.38, 0.22), 0.012, hide, tail)
    root.scale = (size, size, size)
    return dict(root=root, body=body, head=head, legs=legs, tail=tail, lie=0.16), critters.beast


def rattlesnake(colour="#8a7a4a", bands="#3a2e1e", rattle_on=True, mouth=None):
    """A timber rattlesnake: banded, coiled, head up and the rattle shaking. Other snakes by colour: a
    copperhead, a cottonmouth (mouth open, white inside), a diamondback."""
    scales = s.material(colour, pattern=("stripes", bands, 18, 0.55))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    segments = []
    for i in range(10):
        seg = joint(f"seg{i}", (0, 0.04 * i, 0.04), body)
        a = i * 0.9
        s.ball((0.08 * math.sin(a), 0.06 + 0.035 * i, 0.04), (0.045, 0.05, 0.035), scales, seg)
        segments.append(seg)
    head = joint("head", (0, -0.08, 0.14), body)
    s.limb((0, 0.02, 0.05), (0, -0.07, 0.15), 0.035, scales, head)
    s.ball((0, -0.12, 0.16), (0.045, 0.06, 0.03), scales, head)
    s.limb((0, -0.17, 0.16), (0, -0.22, 0.15), 0.004, s.material("#c83a3a"), head)  # the tongue
    for x in (-0.025, 0.025):
        s.ball((x, -0.15, 0.18), 0.01, s.material("#e8c040", glow=True), head)
    if mouth:
        s.ball((0, -0.15, 0.15), (0.03, 0.03, 0.015), s.material(mouth), head)
    rattle = joint("rattle", (0, 0.42, 0.08), body)
    for i in range(3 if rattle_on else 1):
        s.ball((0, 0.42 + 0.025 * i, 0.08 + 0.03 * i), 0.018 if rattle_on else 0.012, s.material("#c8b088" if rattle_on else colour), rattle)
    root.scale = (2.1, 2.1, 2.1)

    def slither(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        for i, seg in enumerate(rig["segments"]):
            shift(seg, dx=0.025 * math.sin(p * (2 if anim == "walk" else 1) - i * 0.8))
        rot(rig["rattle"], y=0.4 * math.sin(p * 4))
        if anim == "attack":
            shift(rig["head"], dy=[0.02, -0.12, -0.2, -0.06][frame], dz=[0.02, -0.04, -0.06, 0][frame])
        elif anim == "cast":
            shift(rig["head"], dz=0.04)
        elif anim == "hurt":
            rot(rig["body"], z=0.3)
        elif anim == "down":
            rot(rig["body"], y=math.pi * 0.9)
            shift(rig["body"], dz=0.06)

    return dict(root=root, body=body, head=head, segments=segments, rattle=rattle), slither


def wolf_spider(colour="#5a4a3a", stripes="#2e241c", size=1.4):
    """A wolf spider, big as a dinner plate: hairy, striped, eight legs and a cluster of eyes. (A tarantula is bigger and hairier.)"""
    hair = s.material(colour, pattern=("stripes", stripes, 10, 0.6))
    dark = s.material("#2a201a")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0.08), root)
    s.ball((0, 0.12, 0.14), (0.13, 0.16, 0.11), hair, body)   # abdomen
    s.ball((0, -0.06, 0.12), (0.1, 0.1, 0.07), hair, body)    # head and thorax
    for x, y in ((-0.03, -0.15), (0.03, -0.15), (-0.06, -0.13), (0.06, -0.13)):
        s.ball((x, y, 0.15), 0.014, s.material("#c8d8e8", glow=True), body)
    legs = []
    for i, (x, y) in enumerate(((1, -0.12), (1, -0.05), (1, 0.02), (1, 0.08), (-1, -0.12), (-1, -0.05), (-1, 0.02), (-1, 0.08))):
        leg = joint(f"leg{i}", (0.06 * x, y, 0.12), body)
        knee = (0.2 * x, y * 1.6, 0.2)
        s.limb((0.06 * x, y, 0.12), knee, 0.016, hair, leg)
        s.limb(knee, (0.3 * x, y * 2.2, 0.0), 0.012, dark, leg)
        legs.append((leg, x, i))
    root.scale = (size, size, size)

    def scuttle(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        for leg, x, i in rig["legs"]:
            phase = p * (2 if anim == "walk" else 1) + (i % 2) * math.pi
            rot(leg, z=0.25 * math.sin(phase) * (1 if anim in ("walk", "idle") else 0.3), y=0.12 * x * max(0, math.sin(phase)))
        if anim == "attack":
            shift(rig["body"], dy=[0.04, -0.1, -0.16, -0.04][frame], dz=[0.02, 0.06, 0.0, 0.0][frame])
        elif anim == "cast":
            rot(rig["body"], x=-0.3)
        elif anim == "hurt":
            shift(rig["body"], dz=0.04)
        elif anim == "down":
            rot(rig["body"], y=math.pi)
            shift(rig["body"], dz=0.1)

    return dict(root=root, body=body, legs=legs), scuttle


def black_bear(fur_colour="#2a2420", dark="#1a1612", muzzle_colour="#8a6a4a", size=1.55, hump=0.12):
    """A black bear: big, round-backed, brown-muzzled, slow until it isn't. (A grizzly is brown, bigger, with a shoulder hump.)"""
    fur = s.material(fur_colour, pattern=("clumps", dark, 7.0, 0.55))
    muzzle = s.material(muzzle_colour)
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.32), (0.2, 0.32, 0.2), fur, body)
    s.ball((0, -0.06, 0.4 + hump * 0.4), (0.17, 0.16, hump), fur, body)  # the hump
    head = joint("head", (0, -0.28, 0.36), body)
    s.ball((0, -0.32, 0.38), (0.13, 0.12, 0.12), fur, head)
    s.ball((0, -0.43, 0.35), (0.07, 0.07, 0.06), muzzle, head)
    s.ball((0, -0.5, 0.37), 0.025, s.material("#1a1414"), head)
    for x in (-1, 1):
        s.ball((0.09 * x, -0.28, 0.49), 0.04, fur, head)
        s.ball((0.05 * x, -0.42, 0.44), 0.016, s.material("#e8b040", glow=True), head)
    legs = critters._legs(body, {"fl": (-0.11, -0.18, 0.24), "fr": (0.11, -0.18, 0.24),
                                 "bl": (-0.11, 0.22, 0.24), "br": (0.11, 0.22, 0.24)}, 0.22, 0.06, fur,
                          hoof=fur, foot_scale=(0.07, 0.09, 0.04))
    root.scale = (size, size, size)
    return dict(root=root, body=body, head=head, legs=legs, lie=0.2), critters.beast


# ---- Folklore, now and then -------------------------------------------------------------------

def splinter_cat():
    """A splinter cat: a lean red cat with a head like a mallet, for smashing trees to splinters."""
    fur = s.material("#9a4a2a", pattern=("stripes", "#5a2a18", 14, 0.55))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.3), (0.12, 0.3, 0.12), fur, body)
    head = joint("head", (0, -0.28, 0.36), body)
    # The head: a hard, flat battering ram of a skull.
    s.box((0, -0.36, 0.38), (0.22, 0.16, 0.18), s.material("#7a3a20"), head, bevel=0.03)
    s.box((0, -0.45, 0.38), (0.24, 0.02, 0.2), s.material("#d8c8a8"), head)
    for x in (-0.06, 0.06):
        s.ball((x, -0.46, 0.44), 0.018, s.material("#f0e040", glow=True), head)
        s.cylinder((x * 1.6, -0.34, 0.5), 0.04, 0.09, fur, head, radius_top=0.0, segments=8)
    for i in range(3):
        s.box((0.1 - 0.1 * i, -0.47, 0.3 + 0.04 * i), (0.04, 0.01, 0.015), s.material("#c8a878"), head)  # splinters stuck in it
    legs = critters._legs(body, {"fl": (-0.07, -0.18, 0.27), "fr": (0.07, -0.18, 0.27),
                                 "bl": (-0.07, 0.22, 0.27), "br": (0.07, 0.22, 0.27)}, 0.25, 0.035, fur, hoof=fur)
    tail = joint("tail", (0, 0.32, 0.34), body)
    for i in range(6):
        t = i / 5
        s.ball((0, 0.33 + 0.1 * t, 0.36 + 0.12 * t), 0.03, fur, tail)
    root.scale = (1.25, 1.25, 1.25)
    return dict(root=root, body=body, head=head, legs=legs, tail=tail, lie=0.15), critters.beast


def whirling_whimpus():
    """A whirling whimpus: a squat, long-armed thing that spins on the trail till it's a blur."""
    fur = s.material("#5a6a4a", pattern=("clumps", "#3a4a2e", 8.0, 0.55))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    spin = joint("spin", (0, 0, 0), body)
    s.ball((0, 0, 0.32), (0.18, 0.16, 0.24), fur, spin)
    s.ball((0, -0.06, 0.52), (0.12, 0.1, 0.1), fur, spin)
    for x in (-0.05, 0.05):
        s.ball((x, -0.15, 0.55), 0.02, s.material("#f06030", glow=True), spin)
    arms = []
    for x in (-1, 1):
        a = joint(f"arm{x}", (0.16 * x, 0, 0.4), spin)
        s.limb((0.16 * x, 0, 0.4), (0.42 * x, -0.04, 0.24), 0.045, fur, a, end_radius=0.06)
        arms.append(a)
    s.ball((0, 0, 0.06), (0.12, 0.12, 0.06), fur, spin)
    # Spinning, its arms trail as a faint ring of blur.
    blur = []
    for i in range(10):
        a = i / 10 * math.tau
        blur.append(s.ball((0.4 * math.cos(a), 0.4 * math.sin(a), 0.3), (0.05, 0.05, 0.03), s.material("#7a8a6a"), body))
    root.scale = (1.3, 1.3, 1.3)

    def whirl(rig, anim, frame, frames):
        p = 2 * math.pi * frame / max(1, frames)
        rot(rig["spin"], z=frame * (1.4 if anim in ("attack", "walk") else 0.3))
        for b in rig["blur"]:
            b.hide_render = anim not in ("attack", "walk")
        if anim == "idle":
            shift(rig["body"], dz=0.02 * math.sin(p))
        elif anim == "attack":
            shift(rig["body"], dz=0.03 * frame)
        elif anim == "cast":
            for a in rig["arms"]:
                rot(a, y=0.6)
        elif anim == "hurt":
            rot(rig["body"], x=-0.3)
        elif anim == "down":
            rig["body"].scale = (1.3, 1.3, 0.4)

    return dict(root=root, body=body, spin=spin, arms=arms, blur=blur), whirl


def hugag():
    """A hugag: as big as a moose, no joints in its legs so it can't lie down, a long floppy upper lip."""
    hide = s.material("#6a5a48", pattern=("clumps", "#4a3e30", 6.0, 0.55))
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.05, 0.62), (0.2, 0.42, 0.22), hide, body)
    head = joint("head", (0, -0.4, 0.72), body)
    s.limb((0, -0.32, 0.72), (0, -0.5, 0.78), 0.1, hide, head)
    s.ball((0, -0.56, 0.76), (0.1, 0.14, 0.1), hide, head)
    s.ball((0, -0.68, 0.68), (0.07, 0.07, 0.1), s.material("#8a7060"), head)  # the lip
    for x in (-1, 1):
        s.ball((0.06 * x, -0.6, 0.83), 0.02, s.material("#e8c040", glow=True), head)
        s.cylinder((0.09 * x, -0.5, 0.9), 0.05, 0.1, hide, head, radius_top=0.0, segments=8)
    # Stiff, straight legs: no knees.
    legs = critters._legs(body, {"fl": (-0.11, -0.25, 0.5), "fr": (0.11, -0.25, 0.5),
                                 "bl": (-0.11, 0.3, 0.5), "br": (0.11, 0.3, 0.5)}, 0.5, 0.05, hide,
                          hoof=s.material("#2a201a"))
    root.scale = (0.85, 0.85, 0.85)
    return dict(root=root, body=body, head=head, legs=legs, lie=0.4), critters.beast


BUILDERS = {
    "wolf": wolf,
    "coyote": coyote,
    "bobcat": bobcat,
    "wild_boar": wild_boar,
    "rattlesnake": rattlesnake,
    "wolf_spider": wolf_spider,
    "black_bear": black_bear,
    "splinter_cat": splinter_cat,
    "whirling_whimpus": whirling_whimpus,
    "hugag": hugag,
}
