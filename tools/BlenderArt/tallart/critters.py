"""
Critters and machines, rendered to the same sheet layout as people (4 frames by 4 facings). Each
is modelled at the size it should fill in a scale-1 frame; bosses and giants are drawn bigger in
game, so their sheets are rendered at that scale to keep one texel per screen pixel.
"""
import math

from . import stage as s
from . import people

ELEVATION = people.ELEVATION


def sheet(name, scale=1.0):
    s.clear_subject()
    rig, pose = BUILDERS[name]()
    return people.walk_sheet(rig, scale, pose=pose)


def _legs(body, spots, length, radius, mat, hoof=None, foot_scale=None):
    """Four legs hanging from the body at ``spots`` (x, y, hip height); returns their pivots."""
    pivots = {}
    for name, (x, y, z) in spots.items():
        hip = s.pivot(f"leg_{name}", (x, y, z), body)
        s.limb((x, y, z), (x, y, z - length), radius, mat, hip, end_radius=radius * 0.8)
        if hoof is not None:
            s.ball((x, y - 0.01, z - length), foot_scale or (radius * 1.1, radius * 1.3, radius * 0.7), hoof, hip)
        pivots[name] = hip
    return pivots


def _trot(rig, frame):
    """Diagonal pairs of legs swing together."""
    step = {0: 0, 1: 1, 2: 0, 3: -1}[frame]
    swing = 0.45 * step
    for name, leg in rig["legs"].items():
        sign = 1 if name in ("fl", "br") else -1
        leg.rotation_euler = (swing * sign, 0, 0)
    rig["body"].location = (0, 0, 0.015 if step else 0.0)
    if "tail" in rig:
        rig["tail"].rotation_euler = (0, 0.25 * step, 0)


def jackalope():
    fur = s.material("#a07850")
    big = 1.35
    cream = s.material("#e8d8b8")
    dark = s.material("#1a1210")
    antler = s.material("#d8c8a0")
    root = s.pivot("root", (0, 0, 0))
    body = s.pivot("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.2), (0.17, 0.22, 0.16), fur, body)
    s.ball((0, -0.06, 0.16), (0.12, 0.14, 0.1), cream, body)  # belly
    s.ball((0, -0.17, 0.33), (0.12, 0.12, 0.11), fur, body)  # head
    s.ball((0, -0.27, 0.31), (0.05, 0.04, 0.04), cream, body)  # muzzle
    s.ball((0, -0.3, 0.33), 0.022, s.material("#d87888"), body)  # nose
    for x in (-0.07, 0.07):
        s.ball((x, -0.26, 0.36), (0.025, 0.02, 0.03), dark, body)
        ear = s.ball((x, -0.12, 0.5), (0.035, 0.028, 0.13), fur, body, rotation=(-0.35, x * 2, 0))
        # Antlers: a beam up and out, and a tine.
        s.limb((x * 0.8, -0.16, 0.42), (x * 2.2, -0.12, 0.64), 0.024, antler, body)
        s.limb((x * 1.6, -0.14, 0.54), (x * 1.0, -0.2, 0.7), 0.02, antler, body)
    s.ball((0, 0.25, 0.26), 0.06, s.material("#f4efe6"), body)  # tail
    legs = {}
    for name, (x, y) in {"bl": (-0.11, 0.08), "br": (0.11, 0.08)}.items():
        hip = s.pivot(f"leg_{name}", (x, y, 0.12), body)
        s.ball((x, y - 0.06, 0.04), (0.05, 0.12, 0.04), fur, hip)
        legs[name] = hip
    for name, (x, y) in {"fl": (-0.07, -0.12), "fr": (0.07, -0.12)}.items():
        hip = s.pivot(f"leg_{name}", (x, y, 0.15), body)
        s.limb((x, y, 0.15), (x, y - 0.02, 0.03), 0.025, fur, hip)
        legs[name] = hip

    def hop(rig, frame):
        rig["body"].location = (0, 0, [0.0, 0.07, 0.11, 0.04][frame])
        stretch = [0.0, 0.5, 0.2, -0.3][frame]
        for name, leg in rig["legs"].items():
            leg.rotation_euler = (stretch if name[0] == "b" else -stretch * 0.6, 0, 0)

    root.scale = (big, big, big)
    return dict(root=root, body=body, legs=legs), hop


def wampus_cat():
    fur = s.material("#3c3550", bands=[(0.0, (0.55, 0.5, 0.75)), (0.3, (0.85, 0.8, 1.0)), (0.62, (1.25, 1.2, 1.35)), (1.05, (1.7, 1.6, 1.7))])
    eye = s.material("#f0d040", glow=True)
    root = s.pivot("root", (0, 0, 0))
    body = s.pivot("body", (0, 0, 0), root)
    s.ball((0, 0.02, 0.3), (0.14, 0.3, 0.13), fur, body)
    pale = s.material("#8a7ea0")
    s.ball((0, -0.3, 0.43), (0.15, 0.13, 0.13), fur, body)  # head
    s.ball((0, -0.41, 0.39), (0.07, 0.05, 0.05), pale, body)  # muzzle
    s.ball((0, -0.22, 0.3), (0.09, 0.07, 0.1), pale, body)  # chest
    s.ball((0, -0.46, 0.41), 0.018, s.material("#d87890"), body)  # nose
    for x in (-0.08, 0.08):
        s.cylinder((x * 1.35, -0.29, 0.56), 0.055, 0.13, fur, body, radius_top=0.0, segments=8)
        s.ball((x * 0.75, -0.41, 0.46), (0.04, 0.025, 0.032), eye, body)
    legs = _legs(body, {"fl": (-0.08, -0.18, 0.28), "fr": (0.08, -0.18, 0.28),
                        "bl": (-0.08, 0.2, 0.28), "br": (0.08, 0.2, 0.28)}, 0.26, 0.04, fur, hoof=fur)
    tail = s.pivot("tail", (0, 0.3, 0.34), body)
    for i in range(6):
        t = i / 5
        s.ball((0, 0.3 + 0.1 * t, 0.32 - 0.12 * t + 0.08 * t * t), 0.035, fur, tail)
    root.scale = (1.25, 1.25, 1.25)
    return dict(root=root, body=body, legs=legs, tail=tail), _trot


def babe():
    hide = s.material("#4a78c8")
    pale = s.material("#d8d4ec")
    horn = s.material("#efe6c8")
    hoof = s.material("#2a2230")
    dark = s.material("#14101a")
    root = s.pivot("root", (0, 0, 0))
    body = s.pivot("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.4), (0.26, 0.38, 0.22), hide, body)
    s.ball((0, -0.22, 0.46), (0.24, 0.16, 0.22), hide, body)  # shoulders
    s.ball((0, -0.42, 0.5), (0.15, 0.15, 0.14), hide, body)  # head
    s.ball((0, -0.54, 0.44), (0.12, 0.08, 0.08), pale, body)  # muzzle
    for x in (-0.05, 0.05):
        s.ball((x, -0.61, 0.45), (0.018, 0.012, 0.014), dark, body)
        s.ball((x * 1.7, -0.53, 0.56), (0.026, 0.02, 0.03), dark, body)
    for x in (-1, 1):
        s.limb((0.1 * x, -0.42, 0.6), (0.3 * x, -0.42, 0.66), 0.035, horn, body, end_radius=0.02)
        s.limb((0.3 * x, -0.42, 0.66), (0.34 * x, -0.47, 0.78), 0.02, horn, body, end_radius=0.008)
        s.ball((0.16 * x, -0.38, 0.55), (0.06, 0.03, 0.035), hide, body)  # ears
    legs = _legs(body, {"fl": (-0.14, -0.22, 0.32), "fr": (0.14, -0.22, 0.32),
                        "bl": (-0.14, 0.26, 0.32), "br": (0.14, 0.26, 0.32)}, 0.29, 0.065, hide, hoof=hoof)
    tail = s.pivot("tail", (0, 0.4, 0.5), body)
    s.limb((0, 0.4, 0.5), (0, 0.46, 0.26), 0.02, hide, tail)
    s.ball((0, 0.46, 0.22), (0.035, 0.035, 0.06), hoof, tail)
    return dict(root=root, body=body, legs=legs, tail=tail), _trot


def hodag():
    hide = s.material("#3e5a2c", pattern=("clumps", "#30481f", 7.0, 0.55))
    belly = s.material("#a8a070")
    bone = s.material("#efe6c8")
    eye = s.material("#ff5030", glow=True)
    mouth = s.material("#3a0e10")
    root = s.pivot("root", (0, 0, 0))
    body = s.pivot("body", (0, 0, 0), root)
    s.ball((0, 0.06, 0.32), (0.25, 0.38, 0.2), hide, body)
    s.ball((0, 0.0, 0.24), (0.19, 0.3, 0.12), belly, body)
    s.ball((0, -0.36, 0.4), (0.2, 0.18, 0.15), hide, body)  # head
    s.ball((0, -0.46, 0.33), (0.17, 0.12, 0.06), mouth, body)  # the grin
    for i in range(7):
        x = -0.13 + i * 0.0433
        s.cylinder((x, -0.53, 0.35), 0.016, 0.05, bone, body, radius_top=0.0, rotation=(math.pi, 0, 0), segments=6)
    for x in (-0.09, 0.09):
        s.ball((x, -0.49, 0.45), (0.035, 0.025, 0.028), eye, body)
        s.limb((x, -0.32, 0.53), (x * 2.6, -0.36, 0.72), 0.035, bone, body, end_radius=0.006)  # horns
    # A ridge of spikes down the back and tail.
    for i in range(7):
        y = -0.22 + i * 0.1
        z = 0.5 - 0.012 * i * i
        s.cylinder((0, y, z + 0.06), 0.04, 0.14, bone, body, radius_top=0.0, segments=6)
    legs = _legs(body, {"fl": (-0.2, -0.2, 0.24), "fr": (0.2, -0.2, 0.24),
                        "bl": (-0.2, 0.26, 0.24), "br": (0.2, 0.26, 0.24)}, 0.2, 0.07, hide, hoof=bone,
                 foot_scale=(0.08, 0.1, 0.04))
    tail = s.pivot("tail", (0, 0.42, 0.3), body)
    s.limb((0, 0.42, 0.3), (0, 0.62, 0.18), 0.08, hide, tail, end_radius=0.04)
    s.cylinder((0, 0.68, 0.18), 0.04, 0.14, bone, tail, rotation=(-1.4, 0, 0), radius_top=0.0, segments=6)
    return dict(root=root, body=body, legs=legs, tail=tail), _trot


def steam_drill():
    iron = s.material("#4a4a56")
    brass = s.material("#c8a040")
    red = s.material("#a83a2a")
    steel = s.material("#9aa0aa", pattern=("stripes", "#5a6070", 12, 0.5))
    glow = s.material("#ff8030", glow=True)
    root = s.pivot("root", (0, 0, 0))
    body = s.pivot("body", (0, 0, 0), root)
    s.cylinder((0, 0.05, 0.36), 0.2, 0.62, iron, body, rotation=(math.pi / 2, 0, 0), segments=18)
    for y in (-0.18, 0.05, 0.28):
        s.cylinder((0, y, 0.36), 0.21, 0.04, brass, body, rotation=(math.pi / 2, 0, 0), segments=18)
    s.box((0, 0.4, 0.36), (0.36, 0.2, 0.36), iron, body, bevel=0.02)  # firebox
    s.box((0, 0.5, 0.3), (0.16, 0.02, 0.1), glow, body)
    s.cylinder((0, -0.1, 0.68), 0.06, 0.3, iron, body, radius_top=0.08)  # stack
    s.cylinder((0, -0.1, 0.84), 0.09, 0.04, brass, body)
    drill = s.pivot("drill", (0, -0.3, 0.36), body)
    s.cylinder((0, -0.44, 0.36), 0.15, 0.3, steel, drill, rotation=(math.pi / 2, 0, 0), radius_top=0.0, segments=10)
    wheels = []
    for x in (-0.22, 0.22):
        for y in (-0.14, 0.3):
            w = s.pivot("wheel", (x, y, 0.13), body)
            s.cylinder((x, y, 0.13), 0.13, 0.06, red, w, rotation=(0, math.pi / 2, 0), segments=14)
            s.box((x * 1.05, y, 0.13), (0.02, 0.24, 0.035), brass, w)
            wheels.append(w)
    puffs = [s.ball((0, -0.1, 0.95), 0.07, s.material("#e8e8ee"), body),
             s.ball((0.04, -0.06, 1.05), 0.09, s.material("#d8d8e0"), body)]

    def rumble(rig, frame):
        for w in rig["wheels"]:
            w.rotation_euler = (frame * math.pi / 4, 0, 0)
        rig["drill"].rotation_euler = (0, frame * math.pi / 5, 0)
        rig["body"].location = (0, 0, 0.012 * (frame % 2))
        for i, p in enumerate(rig["puffs"]):
            p.hide_render = (frame + i) % 2 == 1

    return dict(root=root, body=body, wheels=wheels, drill=drill, puffs=puffs), rumble


BUILDERS = {
    "jackalope": jackalope,
    "wampus_cat": wampus_cat,
    "babe": babe,
    "hodag": hodag,
    "steam_drill": steam_drill,
}
