"""
Critters and machines, rigged and rendered to the same sheet layout as people (every animation in
``people.ANIMS``, four facings each). Each is modelled at the size it should fill in a scale-1
frame; bosses and giants are drawn bigger in game, so their sheets are rendered at that scale to
keep one texel per screen pixel.

Four-legged critters share one set of poses (``beast``): a trot, breathing with a look about and a
swish of the tail, a crouch-and-lunge bite, rearing up, a flinch, and lying on their side.
"""
import math

from . import stage as s
from . import people
from .people import joint, rot, shift

ELEVATION = people.ELEVATION


def sheet(name, scale=1.0):
    s.clear_subject()
    rig, pose = BUILDERS[name]()
    # Wider frames than people: long bodies side-on, and lunges, need the room.
    return people.anim_sheet(rig, scale, pose, frame_w=48)


def _legs(body, spots, length, radius, mat, hoof=None, foot_scale=None):
    """Four legs hanging from the body at ``spots`` (x, y, hip height); returns their joints."""
    joints = {}
    for name, (x, y, z) in spots.items():
        hip = joint(f"leg_{name}", (x, y, z), body)
        s.limb((x, y, z), (x, y, z - length), radius, mat, hip, end_radius=radius * 0.8)
        if hoof is not None:
            s.ball((x, y - 0.01, z - length), foot_scale or (radius * 1.1, radius * 1.3, radius * 0.7), hoof, hip)
        joints[name] = hip
    return joints


def beast(rig, anim, frame, frames):
    """Poses a four-legged critter. Leg rotation about x: positive swings the foot back."""
    legs, head, tail, body = rig["legs"], rig.get("head"), rig.get("tail"), rig["body"]
    hop = rig.get("hop", False)

    def legs_swing(front, back):
        for name, leg in legs.items():
            rot(leg, x=front if name[0] == "f" else back)

    if anim == "idle":
        p = 2 * math.pi * frame / frames
        shift(body, dz=0.008 * math.sin(p))
        if head:
            rot(head, x=0.07 * math.sin(p), z=0.18 * math.sin(p / 2 + 0.5))
        if tail:
            rot(tail, z=0.35 * math.sin(p))
    elif anim == "walk":
        t = 2 * math.pi * frame / frames
        if hop:
            # Gather, spring, fly, land.
            arc = max(0.0, math.sin(t))
            shift(body, dz=0.13 * arc)
            rot(body, x=-0.25 * math.cos(t) * arc)
            legs_swing(-0.5 * arc, 0.7 * math.sin(t))
        else:
            swing = 0.5 * math.sin(t)
            for name, leg in legs.items():
                rot(leg, x=swing if name in ("fl", "br") else -swing)
            shift(body, dz=0.015 * math.cos(2 * t))
        if head:
            rot(head, x=0.06 * math.cos(2 * t))
        if tail:
            rot(tail, z=0.3 * math.sin(t))
    elif anim == "attack":
        # Crouch, lunge, bite, back off.
        dy, dz, pitch, front, head_x = [(0.06, -0.03, 0.12, 0.3, -0.15), (-0.14, 0.03, -0.05, -0.6, 0.25),
                                        (-0.18, 0.0, 0.1, -0.4, 0.45), (-0.06, 0.0, 0.03, -0.1, 0.1)][frame]
        shift(body, dy=dy, dz=dz)
        rot(body, x=pitch)
        legs_swing(front, -front * 0.6)
        if head:
            rot(head, x=head_x)
        if tail:
            rot(tail, x=-0.4 if frame == 0 else 0.2)
    elif anim == "cast":
        # Rearing up.
        shift(body, dz=0.04 + 0.03 * frame)
        rot(body, x=-0.25 - 0.1 * frame)
        legs_swing(-0.6, 0.2)
        if head:
            rot(head, x=-0.2)
    elif anim == "hurt":
        shift(body, dy=0.08, dz=0.02)
        rot(body, x=-0.18)
        legs_swing(-0.3, 0.4)
        if head:
            rot(head, x=-0.35, z=0.2)
        if tail:
            rot(tail, x=-0.5)
    elif anim == "down":
        rig["root"].rotation_euler = (0, 0, math.pi / 2)  # lying side-on to the camera
        rot(body, y=math.pi / 2 * 0.92)
        shift(body, dz=-rig.get("lie", 0.15))
        legs_swing(-0.3, 0.3)
        if head:
            rot(head, x=0.2)


def jackalope():
    fur = s.material("#a07850")
    cream = s.material("#e8d8b8")
    dark = s.material("#1a1210")
    antler = s.material("#d8c8a0")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.2), (0.17, 0.22, 0.16), fur, body)
    s.ball((0, -0.06, 0.16), (0.12, 0.14, 0.1), cream, body)  # belly
    head = joint("head", (0, -0.14, 0.28), body)
    s.ball((0, -0.17, 0.33), (0.12, 0.12, 0.11), fur, head)
    s.ball((0, -0.27, 0.31), (0.05, 0.04, 0.04), cream, head)  # muzzle
    s.ball((0, -0.3, 0.33), 0.022, s.material("#d87888"), head)  # nose
    for x in (-0.07, 0.07):
        s.ball((x, -0.26, 0.36), (0.025, 0.02, 0.03), dark, head)
        s.ball((x, -0.12, 0.5), (0.035, 0.028, 0.13), fur, head, rotation=(-0.35, x * 2, 0))
        # Antlers: a beam up and out, and a tine.
        s.limb((x * 0.8, -0.16, 0.42), (x * 2.2, -0.12, 0.64), 0.024, antler, head)
        s.limb((x * 1.6, -0.14, 0.54), (x * 1.0, -0.2, 0.7), 0.02, antler, head)
    tail = joint("tail", (0, 0.22, 0.24), body)
    s.ball((0, 0.25, 0.26), 0.06, s.material("#f4efe6"), tail)
    legs = {}
    for name, (x, y) in {"bl": (-0.11, 0.08), "br": (0.11, 0.08)}.items():
        hip = joint(f"leg_{name}", (x, y, 0.12), body)
        s.ball((x, y - 0.06, 0.04), (0.05, 0.12, 0.04), fur, hip)
        legs[name] = hip
    for name, (x, y) in {"fl": (-0.07, -0.12), "fr": (0.07, -0.12)}.items():
        hip = joint(f"leg_{name}", (x, y, 0.15), body)
        s.limb((x, y, 0.15), (x, y - 0.02, 0.03), 0.025, fur, hip)
        legs[name] = hip
    root.scale = (1.35, 1.35, 1.35)
    return dict(root=root, body=body, head=head, tail=tail, legs=legs, hop=True, lie=0.08), beast


def wampus_cat():
    fur = s.material("#3c3550", bands=[(0.0, (0.55, 0.5, 0.75)), (0.3, (0.85, 0.8, 1.0)), (0.62, (1.25, 1.2, 1.35)), (1.05, (1.7, 1.6, 1.7))])
    eye = s.material("#f0d040", glow=True)
    pale = s.material("#8a7ea0")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.02, 0.3), (0.14, 0.3, 0.13), fur, body)
    s.ball((0, -0.22, 0.3), (0.09, 0.07, 0.1), pale, body)  # chest
    head = joint("head", (0, -0.24, 0.38), body)
    s.ball((0, -0.3, 0.43), (0.15, 0.13, 0.13), fur, head)
    s.ball((0, -0.41, 0.39), (0.07, 0.05, 0.05), pale, head)  # muzzle
    s.ball((0, -0.46, 0.41), 0.018, s.material("#d87890"), head)  # nose
    for x in (-0.08, 0.08):
        s.cylinder((x * 1.35, -0.29, 0.56), 0.055, 0.13, fur, head, radius_top=0.0, segments=8)
        s.ball((x * 0.75, -0.41, 0.46), (0.04, 0.025, 0.032), eye, head)
    legs = _legs(body, {"fl": (-0.08, -0.18, 0.28), "fr": (0.08, -0.18, 0.28),
                        "bl": (-0.08, 0.2, 0.28), "br": (0.08, 0.2, 0.28)}, 0.26, 0.04, fur, hoof=fur)
    tail = joint("tail", (0, 0.3, 0.34), body)
    for i in range(6):
        t = i / 5
        s.ball((0, 0.3 + 0.1 * t, 0.32 - 0.12 * t + 0.08 * t * t), 0.035, fur, tail)
    root.scale = (1.25, 1.25, 1.25)
    return dict(root=root, body=body, head=head, legs=legs, tail=tail, lie=0.16), beast


def babe():
    hide = s.material("#4a78c8")
    pale = s.material("#d8d4ec")
    horn = s.material("#efe6c8")
    hoof = s.material("#2a2230")
    dark = s.material("#14101a")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.04, 0.4), (0.26, 0.38, 0.22), hide, body)
    s.ball((0, -0.22, 0.46), (0.24, 0.16, 0.22), hide, body)  # shoulders
    head = joint("head", (0, -0.3, 0.5), body)
    s.ball((0, -0.42, 0.5), (0.15, 0.15, 0.14), hide, head)
    s.ball((0, -0.54, 0.44), (0.12, 0.08, 0.08), pale, head)  # muzzle
    for x in (-0.05, 0.05):
        s.ball((x, -0.61, 0.45), (0.018, 0.012, 0.014), dark, head)
        s.ball((x * 1.7, -0.53, 0.56), (0.026, 0.02, 0.03), dark, head)
    for x in (-1, 1):
        s.limb((0.1 * x, -0.42, 0.6), (0.3 * x, -0.42, 0.66), 0.035, horn, head, end_radius=0.02)
        s.limb((0.3 * x, -0.42, 0.66), (0.34 * x, -0.47, 0.78), 0.02, horn, head, end_radius=0.008)
        s.ball((0.16 * x, -0.38, 0.55), (0.06, 0.03, 0.035), hide, head)  # ears
    legs = _legs(body, {"fl": (-0.14, -0.22, 0.32), "fr": (0.14, -0.22, 0.32),
                        "bl": (-0.14, 0.26, 0.32), "br": (0.14, 0.26, 0.32)}, 0.29, 0.065, hide, hoof=hoof)
    tail = joint("tail", (0, 0.4, 0.5), body)
    s.limb((0, 0.4, 0.5), (0, 0.46, 0.26), 0.02, hide, tail)
    s.ball((0, 0.46, 0.22), (0.035, 0.035, 0.06), hoof, tail)
    return dict(root=root, body=body, head=head, legs=legs, tail=tail, lie=0.2), beast


def hodag():
    hide = s.material("#3e5a2c", pattern=("clumps", "#30481f", 7.0, 0.55))
    belly = s.material("#a8a070")
    bone = s.material("#efe6c8")
    eye = s.material("#ff5030", glow=True)
    mouth = s.material("#3a0e10")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.ball((0, 0.06, 0.32), (0.25, 0.38, 0.2), hide, body)
    s.ball((0, 0.0, 0.24), (0.19, 0.3, 0.12), belly, body)
    head = joint("head", (0, -0.24, 0.38), body)
    s.ball((0, -0.36, 0.4), (0.2, 0.18, 0.15), hide, head)
    s.ball((0, -0.46, 0.33), (0.17, 0.12, 0.06), mouth, head)  # the grin
    for i in range(7):
        x = -0.13 + i * 0.0433
        s.cylinder((x, -0.53, 0.35), 0.016, 0.05, bone, head, radius_top=0.0, rotation=(math.pi, 0, 0), segments=6)
    for x in (-0.09, 0.09):
        s.ball((x, -0.49, 0.45), (0.035, 0.025, 0.028), eye, head)
        s.limb((x, -0.32, 0.53), (x * 2.6, -0.36, 0.72), 0.035, bone, head, end_radius=0.006)  # horns
    # A ridge of spikes down the back.
    for i in range(7):
        y = -0.22 + i * 0.1
        z = 0.5 - 0.012 * i * i
        s.cylinder((0, y, z + 0.06), 0.04, 0.14, bone, body, radius_top=0.0, segments=6)
    legs = _legs(body, {"fl": (-0.2, -0.2, 0.24), "fr": (0.2, -0.2, 0.24),
                        "bl": (-0.2, 0.26, 0.24), "br": (0.2, 0.26, 0.24)}, 0.2, 0.07, hide, hoof=bone,
                 foot_scale=(0.08, 0.1, 0.04))
    tail = joint("tail", (0, 0.42, 0.3), body)
    s.limb((0, 0.42, 0.3), (0, 0.62, 0.18), 0.08, hide, tail, end_radius=0.04)
    s.cylinder((0, 0.68, 0.18), 0.04, 0.14, bone, tail, rotation=(-1.4, 0, 0), radius_top=0.0, segments=6)
    return dict(root=root, body=body, head=head, legs=legs, tail=tail, lie=0.12), beast


def steam_drill():
    iron = s.material("#4a4a56")
    brass = s.material("#c8a040")
    red = s.material("#a83a2a")
    steel = s.material("#9aa0aa", pattern=("stripes", "#5a6070", 12, 0.5))
    glow = s.material("#ff8030", glow=True)
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    s.cylinder((0, 0.05, 0.36), 0.2, 0.62, iron, body, rotation=(math.pi / 2, 0, 0), segments=18)
    for y in (-0.18, 0.05, 0.28):
        s.cylinder((0, y, 0.36), 0.21, 0.04, brass, body, rotation=(math.pi / 2, 0, 0), segments=18)
    s.box((0, 0.4, 0.36), (0.36, 0.2, 0.36), iron, body, bevel=0.02)  # firebox
    s.box((0, 0.5, 0.3), (0.16, 0.02, 0.1), glow, body)
    s.cylinder((0, -0.1, 0.68), 0.06, 0.3, iron, body, radius_top=0.08)  # stack
    s.cylinder((0, -0.1, 0.84), 0.09, 0.04, brass, body)
    drill = joint("drill", (0, -0.3, 0.36), body)
    s.cylinder((0, -0.44, 0.36), 0.15, 0.3, steel, drill, rotation=(math.pi / 2, 0, 0), radius_top=0.0, segments=10)
    wheels = []
    for i, x in enumerate((-0.22, 0.22)):
        for j, y in enumerate((-0.14, 0.3)):
            w = joint(f"wheel{i}{j}", (x, y, 0.13), body)
            s.cylinder((x, y, 0.13), 0.13, 0.06, red, w, rotation=(0, math.pi / 2, 0), segments=14)
            s.box((x * 1.05, y, 0.13), (0.02, 0.24, 0.035), brass, w)
            wheels.append(w)
    puffs = [s.ball((0, -0.1, 0.95), 0.07, s.material("#e8e8ee"), body),
             s.ball((0.04, -0.06, 1.05), 0.09, s.material("#d8d8e0"), body),
             s.ball((-0.05, -0.12, 1.12), 0.1, s.material("#c8c8d2"), body)]

    def machine(rig, anim, frame, frames):
        for i, p in enumerate(rig["puffs"]):
            p.hide_render = (frame + i) % 2 == 1
        spin = frame * math.pi / 4
        if anim == "walk":
            for w in rig["wheels"]:
                rot(w, x=-spin)
            rot(rig["drill"], y=spin * 0.8)
            shift(rig["body"], dz=0.012 * (frame % 2))
        elif anim == "idle":
            rot(rig["drill"], y=spin * 0.5)
            shift(rig["body"], dz=0.008 * (frame % 2), dx=0.006 * ((frame + 1) % 2))
        elif anim == "attack":
            # Rock back, then charge with the drill whirring.
            dy = [0.07, -0.12, -0.18, -0.05][frame]
            shift(rig["body"], dy=dy, dz=0.02 if frame == 0 else 0)
            rot(rig["body"], x=-0.12 if frame == 0 else 0.05)
            rot(rig["drill"], y=spin * 2)
            for w in rig["wheels"]:
                rot(w, x=-spin * 2)
            for p in rig["puffs"]:
                p.hide_render = False
        elif anim == "cast":
            shift(rig["body"], dz=0.02 * frame)
            for p in rig["puffs"]:
                p.hide_render = False
        elif anim == "hurt":
            rot(rig["body"], y=0.18, x=-0.1)
            shift(rig["body"], dy=0.06, dz=0.03)
        elif anim == "down":
            rig["root"].rotation_euler = (0, 0, math.pi / 2)
            rot(rig["body"], y=math.pi / 2 * 0.85)
            shift(rig["body"], dz=-0.08)
            for p in rig["puffs"]:
                p.hide_render = False

    return dict(root=root, body=body, wheels=wheels, drill=drill, puffs=puffs), machine


def critter_wagon():
    """Boss Grady's Critter Wagon: a cage on wheels from the Marvel Works, with Grady at the reins."""
    wood = s.material("#7a5030", pattern=("stripes", "#5a3820", 18, 0.6))
    iron = s.material("#4a4a56")
    red = s.material("#8a2a22")
    brass = s.material("#c8a040")
    dark = s.material("#1a1418")
    canvas = s.material("#d8ccb0")
    root = joint("root", (0, 0, 0))
    body = joint("body", (0, 0, 0), root)
    # The bed of the wagon and the cage on it.
    s.box((0, 0.08, 0.3), (0.62, 0.86, 0.12), wood, body, bevel=0.015)
    s.box((0, 0.14, 0.58), (0.56, 0.6, 0.44), dark, body)
    for x in (-0.28, -0.14, 0.0, 0.14, 0.28):
        s.box((x, -0.16, 0.58), (0.03, 0.03, 0.46), iron, body)
        s.box((x, 0.44, 0.58), (0.03, 0.03, 0.46), iron, body)
    for y in (-0.16, 0.0, 0.14, 0.28, 0.44):
        s.box((-0.29, y, 0.58), (0.03, 0.03, 0.46), iron, body)
        s.box((0.29, y, 0.58), (0.03, 0.03, 0.46), iron, body)
    s.box((0, 0.14, 0.82), (0.64, 0.66, 0.05), iron, body)
    s.box((0, 0.14, 0.86), (0.4, 0.5, 0.04), red, body)  # a painted sign board on top
    for x in (-0.12, 0.0, 0.12):
        s.box((x, 0.14, 0.885), (0.06, 0.4, 0.01), brass, body)
    # Something with antlers inside, glaring out.
    s.ball((0.05, 0.1, 0.48), (0.12, 0.15, 0.11), s.material("#a07850"), body)
    s.limb((0.08, 0.0, 0.58), (0.16, 0.0, 0.72), 0.018, s.material("#d8c8a0"), body)
    # A coil of net hanging off the side.
    s.ball((0.33, 0.2, 0.42), (0.06, 0.16, 0.12), canvas, body)
    # The driver's bench and Grady on it.
    s.box((0, -0.28, 0.42), (0.5, 0.16, 0.06), wood, body)
    wheels = []
    for i, x in enumerate((-0.34, 0.34)):
        for j, y in enumerate((-0.18, 0.36)):
            w = joint(f"wheel{i}{j}", (x, y, 0.17), body)
            s.cylinder((x, y, 0.17), 0.17, 0.05, wood, w, rotation=(0, math.pi / 2, 0), segments=16)
            s.cylinder((x * 1.03, y, 0.17), 0.04, 0.06, iron, w, rotation=(0, math.pi / 2, 0), segments=8)
            for a in (0, math.pi / 3, 2 * math.pi / 3):
                s.box((x * 1.02, y, 0.17), (0.02, 0.3 * abs(math.cos(a)) + 0.02, 0.3 * abs(math.sin(a)) + 0.02), iron, w)
            wheels.append(w)
    grady = people.build(people.LOOKS["grady"])
    for part in grady["extras"]["weapon"]:
        part.hide_render = False
    driver = grady["root"]
    driver.parent = body
    driver.location = (0, -0.3, 0.2)
    driver.scale = tuple(v * 0.82 for v in driver.scale)
    driver["rest"] = list(driver.location)

    def rolling(rig, anim, frame, frames):
        g = rig["grady"]
        people.sit(g, seat=0.28)
        spin = frame * math.pi / 4
        if anim == "walk":
            for w in rig["wheels"]:
                rot(w, x=-spin)
            shift(rig["body"], dz=0.012 * (frame % 2))
            rot(g["arm_r"], x=-0.9 - 0.2 * math.sin(spin))
        elif anim == "idle":
            rot(g["neck"], z=0.25 * math.sin(2 * math.pi * frame / frames))
        elif anim == "attack":
            # Grady winds up and slings a net; the wagon lurches after it.
            arm = [-2.6, -1.2, -0.5, -0.9][frame]
            rot(g["arm_r"], x=arm)
            rot(g["waist"], z=[0.5, -0.4, -0.6, -0.2][frame])
            shift(rig["body"], dy=[0.06, -0.1, -0.16, -0.05][frame])
            for w in rig["wheels"]:
                rot(w, x=-spin * 2)
        elif anim == "cast":
            rot(g["arm_l"], x=-2.2)
            rot(g["arm_r"], x=-2.2)
        elif anim == "hurt":
            rot(rig["body"], y=0.15, x=-0.08)
            rot(g["waist"], x=-0.4)
            rot(g["arm_l"], x=-1.0, y=0.8)
        elif anim == "down":
            rig["root"].rotation_euler = (0, 0, math.pi / 2)
            rot(rig["body"], y=math.pi / 2 * 0.85)
            shift(rig["body"], dz=-0.1)

    # Grady's club stays in hand; the light from his (unused) casting pose stays hidden.
    return dict(root=root, body=body, wheels=wheels, grady=grady, extras={"spark": grady["extras"]["spark"]}), rolling


BUILDERS = {
    "jackalope": jackalope,
    "wampus_cat": wampus_cat,
    "babe": babe,
    "hodag": hodag,
    "steam_drill": steam_drill,
    "critter_wagon": critter_wagon,
}

# Act III critters live in their own module.
from . import act3  # noqa: E402
BUILDERS.update(act3.BUILDERS)
from . import act4  # noqa: E402
BUILDERS.update(act4.BUILDERS)
from . import act5  # noqa: E402
BUILDERS.update(act5.BUILDERS)
from . import fauna  # noqa: E402
BUILDERS.update(fauna.BUILDERS)
from . import fauna2  # noqa: E402
BUILDERS.update(fauna2.BUILDERS)
