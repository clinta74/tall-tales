"""
People: one chibi body, rigged at the hips, waist, neck, shoulders, elbows and knees, dressed per
look and posed through every animation in each of the eight facings.

Sheet layout (shared with critters, and read by the game's CharacterSprite): 8 frame columns;
rows go animation by animation, eight facings each (Down, Up, Left, Right, DownLeft, DownRight,
UpLeft, UpRight), in the order of
``ANIMS``. Frames are 32x64 texels at scale 1 (critters 48x64), feet 4 texels above the bottom; the top is headroom for hats and swings.
"""
import math

import numpy as np

from . import stage as s

FRAME_W, FRAME_H, FOOT = 32, 64, 4  # tall enough for hats, with room to swing
COLUMNS = 8
ELEVATION = math.radians(22)  # characters are seen more from the front than the ground is

# (name, frames). Keep in step with CharacterSprite.Animations in the game.
ANIMS = [("idle", 4), ("walk", 8), ("attack", 4), ("cast", 2), ("hurt", 1), ("down", 1)]

# skin, hair, shirt, pants, shoes; then optional extras.
LOOKS = {
    "lead": dict(skin="#e8b88a", hair="#6b3e1f", shirt="#3f6fb5", pants="#5a4632", shoes="#3a2616",
                 hat=("brim", "#b88a4a"), scarf="#c8483a", weapon="knife"),
    "elder": dict(skin="#d9a77a", hair="#e8e8e8", shirt="#5f8a4a", pants="#4a4a5a", shoes="#2a2a2a",
                  beard="#e8e8e8", build=(1.0, 0.94), bald=True, stoop=0.14),
    "farmer": dict(skin="#c98b5a", hair="#3a2414", shirt="#c94a3a", pants="#4a6aa0", shoes="#3a2616",
                   hat=("straw", "#e0c070"), overalls="#4a6aa0"),
    "lumberjack": dict(skin="#e0a878", hair="#4a2a14", shirt="#b83a2a", pants="#3a4a6a", shoes="#2a1a0e",
                       hat=("toque", "#2a3a5a"), beard="#5a3418", plaid="#5a1a14", build=(1.12, 1.0), weapon="axe"),
    "paul": dict(skin="#e0a070", hair="#1e1410", shirt="#c83232", pants="#34508c", shoes="#2a1a0e",
                 hat=("toque", "#c83232"), beard="#1e1410", plaid="#2a1010", build=(1.18, 1.0), weapon="axe"),
    "storekeeper": dict(skin="#f0c49a", hair="#8a4a2a", shirt="#7a4a9a", pants="#4a3a5a", shoes="#2a1a10",
                        long_hair=True, apron="#eee6d4", skirt=True),
    "cook": dict(skin="#e8b88a", hair="#5a3a1a", shirt="#eeeae0", pants="#6a5a4a", shoes="#2a1a10",
                 hat=("chef", "#f6f4ee"), beard="#5a3a1a", apron="#f6f4ee", build=(1.14, 1.0)),
    "john_henry": dict(skin="#5a3824", hair="#1a1410", shirt="#ece8dc", pants="#34508c", shoes="#2a1a10",
                       eye_whites=True, build=(1.16, 1.04), sleeves="short", weapon="hammer"),
    "polly_ann": dict(skin="#6b4428", hair="#1a1410", shirt="#b8405a", pants="#4a2a3a", shoes="#2a1a10",
                      long_hair=True, eye_whites=True, skirt=True, headscarf="#e8c050", weapon="hammer"),
    "clerk": dict(skin="#c98b5a", hair="#2a1a10", shirt="#e8e0c8", pants="#3a3a4a", shoes="#2a1a10",
                  hat=("derby", "#3a3a40"), moustache="#2a1a10", apron="#8a7a5a", build=(1.08, 0.96)),
    "kid": dict(skin="#f0c49a", hair="#d8a040", shirt="#e0a030", pants="#6a4a8a", shoes="#3a2616",
                long_hair=True, build=(0.9, 0.84), bouncy=True),
    # Quill's wranglers: dusters, wide hats, bandanas up over their faces.
    "wrangler": dict(skin="#d8a070", hair="#3a2414", shirt="#8a7a5a", pants="#4a3a2a", shoes="#2a1a10",
                     hat=("brim", "#3a3028"), coat="#6a5038", mask="#9a2a2a", weapon="club"),
    "grady": dict(skin="#e0a878", hair="#5a3a1a", shirt="#7a2a2a", pants="#3a3a4a", shoes="#2a1a10",
                  hat=("derby", "#2a2420"), moustache="#5a3a1a", build=(1.22, 1.0), weapon="club"),
    # Act III.
    "johnny": dict(skin="#e0a878", hair="#6a4a2a", shirt="#a8885a", pants="#7a6a4a", shoes="#c8905a",
                   hat=("pot", "#9aa0a8"), beard="#6a4a2a", satchel="#7a5a3a", build=(0.94, 1.04)),
    "annie": dict(skin="#4a2e1c", hair="#1a1410", shirt="#e8e0d0", pants="#2a3a6a", shoes="#2a1a10",
                  skirt=True, eye_whites=True, headscarf="#c83a3a", necklace="#f4f0e8", build=(1.18, 1.22), weapon="pole"),
    "mike_fink": dict(skin="#e0a070", hair="#8a3a1a", shirt="#c83a2a", pants="#3a3a2a", shoes="#2a1a10",
                      hat=("brim", "#4a3a2a"), moustache="#8a3a1a", build=(1.12, 1.02), sleeves="short", weapon="pole"),
    "young_ada": dict(skin="#e8b88a", hair="#6b3e1f", shirt="#7a9ad0", pants="#5a6aa0", shoes="#3a2616",
                      long_hair=True, skirt=True, build=(0.88, 0.82), bouncy=True, weapon="lantern"),
    "young_silas": dict(skin="#f0c49a", hair="#2a2a2a", shirt="#e8e4dc", pants="#3a3a4a", shoes="#2a1a10",
                        waistcoat="#6a3a5a", build=(0.88, 0.86), weapon="book"),
    "quill": dict(skin="#e8c0a0", hair="#d8d4cc", shirt="#c83a3a", pants="#f0ece0", shoes="#2a1a10",
                  coat="#f4f0e6", hat=("top", "#f4f0e6"), moustache="#d8d4cc", build=(1.0, 1.06), weapon="cane"),
    # Act IV.
    "febold": dict(skin="#f0c8a0", hair="#e8d08a", shirt="#5a7ab0", pants="#3a4a6a", shoes="#2a1a10",
                   hat=("brim", "#6a6050"), beard="#e8d08a", plaid="#3a4a7a", overalls="#4a5a3a", build=(1.06, 1.14),
                   weapon="umbrella"),
    "pecos_bill": dict(skin="#e0a070", hair="#8a5a2a", shirt="#c8a060", pants="#5a3a24", shoes="#4a2a14",
                       hat=("ten", "#ece4d0"), scarf="#c83a2a", moustache="#8a5a2a", vest="#5a3a2a", build=(1.1, 1.08),
                       weapon="lasso"),
    "sue": dict(skin="#f0c49a", hair="#c8602a", shirt="#e8d4a8", pants="#7a4a8a", shoes="#4a2a14",
                long_hair=True, skirt=True, hat=("ten", "#a86a3a"), scarf="#3a8a8a", vest="#8a5a3a", weapon="lasso"),
    "cowhand": dict(skin="#c98b5a", hair="#3a2414", shirt="#8a9ac0", pants="#4a3a2a", shoes="#3a2010",
                    hat=("ten", "#8a6a4a"), scarf="#d8a040", moustache="#3a2414", vest="#3a3a3a"),
    "ada_west": dict(skin="#e8b88a", hair="#6b3e1f", shirt="#7a9ad0", pants="#5a5a7a", shoes="#3a2616",
                     long_hair=True, skirt=True, hat=("brim", "#8a6a4a"), scarf="#c8483a", build=(0.96, 0.96), weapon="lantern"),
    "silas_west": dict(skin="#f0c49a", hair="#2a2a2a", shirt="#e8e4dc", pants="#3a3a4a", shoes="#2a1a10",
                       waistcoat="#6a3a5a", hat=("top", "#3a3a42"), build=(0.98, 1.02), weapon="book"),
    # Act V.
    "gran": dict(skin="#f0c49a", hair="#f0eee8", shirt="#7a9ad0", pants="#5a5a7a", shoes="#3a2616",
                 skirt=True, bun=True, hat=("brim", "#8a6a4a"), scarf="#c8483a", coat="#8a6a9a",
                 build=(0.94, 0.9), stoop=0.08, weapon="lantern"),
    "joe_magarac": dict(skin="#a8b0bc", hair="#5a606a", shirt="#7a828e", pants="#3a4250", shoes="#2a2c34",
                        bald=True, moustache="#5a606a", eye_whites=True, sleeves="short", build=(1.28, 1.16)),
    "stormalong": dict(skin="#e0a878", hair="#9a9a9a", shirt="#e8e4dc", pants="#2a3a5a", shoes="#2a1a10",
                       hat=("toque", "#2a3a5a"), beard="#9a9a9a", coat="#24304a", build=(1.18, 1.08)),
    "millhand": dict(skin="#c98b5a", hair="#3a2414", shirt="#6a7a8a", pants="#3a4a5a", shoes="#2a1a10",
                     hat=("cap", "#4a4a4a"), overalls="#3a4a5a", moustache="#3a2414"),
    "sailor": dict(skin="#e0a878", hair="#5a3a1a", shirt="#e8e8f0", pants="#2a3a5a", shoes="#2a1a10",
                   hat=("toque", "#2a3a5a"), beard="#5a3a1a", coat="#2a3a5a"),
    "voyageur": dict(skin="#e0a070", hair="#2a1a10", shirt="#c83232", pants="#4a3a2a", shoes="#5a3a1a",
                     hat=("toque", "#c83232"), plaid="#5a1a14", scarf="#3a6aa0", beard="#2a1a10", weapon="pole"),
    "usher": dict(skin="#e8c0a0", hair="#3a2a20", shirt="#e8e4dc", pants="#2a2a3a", shoes="#1a1a20",
                  hat=("cap", "#7a1a2a"), coat="#7a1a2a", build=(1.04, 1.04), weapon="cane"),
    "foreman": dict(skin="#d8a070", hair="#4a3020", shirt="#c8c0b0", pants="#3a3a3a", shoes="#2a1a10",
                    hat=("derby", "#2a2a2a"), waistcoat="#4a4a52", moustache="#4a3020", build=(1.12, 1.0), weapon="club"),
    # Tess, grown old, telling the story.
    "old_tess": dict(skin="#f0c49a", hair="#d8d4cc", shirt="#5a6a8a", pants="#4a3a5a", shoes="#2a1a10",
                     skirt=True, bun=True, scarf="#8a4a6a", build=(0.96, 0.92), stoop=0.1),
}

# Quill, drawn big for his last stand in the Hall.
LOOKS["quill_boss"] = LOOKS["quill"]

# Down, Up, Left, Right, then DownLeft, DownRight, UpLeft, UpRight (the order of Facing in the game).
FACINGS = [0.0, math.pi, -math.pi / 2, math.pi / 2, -math.pi / 4, math.pi / 4, -3 * math.pi / 4, 3 * math.pi / 4]


def sheet(name, scale=1.0):
    s.clear_subject()
    rig = build(LOOKS[name])
    return anim_sheet(rig, scale, pose)


def anim_sheet(rig, scale, pose_fn, frame_w=FRAME_W, frame_h=FRAME_H, foot=FOOT):
    """Renders every animation in every facing into one sheet (see the module notes for layout)."""
    w, h = int(frame_w * scale), int(frame_h * scale)
    rows = len(FACINGS) * len(ANIMS)
    out = np.zeros((h * rows, w * COLUMNS, 4), dtype=np.uint8)
    row = 0
    for anim, frames in ANIMS:
        for turn in FACINGS:
            for frame in range(frames):
                reset(rig)
                rig["root"].rotation_euler = (0, 0, turn)
                pose_fn(rig, anim, frame, frames)
                img = s.render(w, h, (w / 2, h - foot * scale), scale, elevation=ELEVATION)
                out[row * h:(row + 1) * h, frame * w:(frame + 1) * w] = s.outline(img)
            row += 1
    return out


def reset(rig):
    """Every joint back to rest, extras hidden."""
    for obj in s.bpy.data.objects:
        if obj.type == "EMPTY" and "rest" in obj:
            obj.location = tuple(obj["rest"])
            obj.rotation_euler = (0, 0, 0)
    for parts in rig.get("extras", {}).values():
        for part in parts:
            part.hide_render = True


def joint(name, loc, parent=None):
    j = s.pivot(name, loc, parent)
    j["rest"] = list(loc)
    return j


def rot(j, x=0.0, y=0.0, z=0.0):
    j.rotation_euler = (x, y, z)


def shift(j, dz=0.0, dy=0.0, dx=0.0):
    rest = j["rest"]
    j.location = (rest[0] + dx, rest[1] + dy, rest[2] + dz)


def show(rig, extra):
    for part in rig.get("extras", {}).get(extra, []):
        part.hide_render = False


def extra(parent, make):
    """Builds something hidden by default under ``parent``; returns every object it made."""
    before = set(s.bpy.data.objects)
    make()
    return [o for o in s.bpy.data.objects if o not in before and o.type == "MESH"]


def pose(rig, anim, frame, frames):
    """Puts a person into one frame of an animation."""
    look = rig["look"]
    stoop = look.get("stoop", 0.0)
    rot(rig["waist"], x=stoop)
    rot(rig["neck"], x=-stoop * 0.6)
    if anim == "idle":
        # Breathing: the chest rises and settles, the head nods and tips, the arms sway a little.
        p = 2 * math.pi * frame / frames
        b = math.sin(p)
        shift(rig["body"], dz=0.01 * b + (0.035 * max(0.0, b) if look.get("bouncy") else 0))
        rot(rig["waist"], x=stoop - 0.04 * b, z=0.04 * math.cos(p))
        rot(rig["neck"], x=-stoop * 0.6 + 0.06 * b, y=0.08 * math.cos(p))
        for side, sign in (("l", 1), ("r", -1)):
            rot(rig[f"arm_{side}"], x=0.07 * b, y=sign * (0.07 + 0.04 * b))
            rot(rig[f"elbow_{side}"], x=-0.2)
    elif anim == "walk":
        t = 2 * math.pi * frame / frames
        swing = math.sin(t)
        bounce = 0.035 * abs(math.cos(t)) if look.get("bouncy") else 0
        shift(rig["body"], dz=0.025 * math.cos(2 * t) + bounce)
        rot(rig["hip_l"], x=-0.6 * swing)
        rot(rig["hip_r"], x=0.6 * swing)
        # The knee bends as the leg swings through, and a little as it pushes off.
        rot(rig["knee_l"], x=0.15 + 0.9 * max(0.0, math.cos(t)) ** 2)
        rot(rig["knee_r"], x=0.15 + 0.9 * max(0.0, -math.cos(t)) ** 2)
        rot(rig["arm_l"], x=0.8 * swing, y=0.08)
        rot(rig["arm_r"], x=-0.8 * swing, y=-0.08)
        rot(rig["elbow_l"], x=-0.3 - 0.35 * max(0.0, -swing))
        rot(rig["elbow_r"], x=-0.3 - 0.35 * max(0.0, swing))
        rot(rig["waist"], x=stoop + 0.07, z=0.16 * swing)
        rot(rig["neck"], x=-stoop * 0.6 - 0.04 + 0.04 * math.cos(2 * t), z=-0.12 * swing)
    elif anim == "attack":
        show(rig, "weapon")
        # Wind up, strike, follow through, settle: the right arm swings across the body.
        keys = [
            dict(waist=(0.0, 0.55), arm_r=(-2.6, 0, -0.2), elbow_r=-0.7, arm_l=(-0.5, 0.3, 0), legs=(-0.35, 0.3), dz=-0.01, neck=(0, 0, -0.3)),
            dict(waist=(0.3, -0.45), arm_r=(-1.3, 0, 0.3), elbow_r=-0.1, arm_l=(0.5, 0.2, 0), legs=(-0.5, 0.4), dz=-0.04, neck=(-0.1, 0, 0.25)),
            dict(waist=(0.35, -0.7), arm_r=(-0.4, 0, 0.5), elbow_r=-0.15, arm_l=(0.6, 0.3, 0), legs=(-0.5, 0.4), dz=-0.05, neck=(-0.1, 0, 0.3)),
            dict(waist=(0.12, -0.2), arm_r=(-0.2, 0, 0.1), elbow_r=-0.3, arm_l=(0.2, 0.1, 0), legs=(-0.2, 0.15), dz=-0.02, neck=(0, 0, 0.1)),
        ]
        k = keys[frame]
        rot(rig["waist"], x=stoop + k["waist"][0], z=k["waist"][1])
        rot(rig["arm_r"], *k["arm_r"])
        rot(rig["elbow_r"], x=k["elbow_r"])
        rot(rig["arm_l"], *k["arm_l"])
        rot(rig["elbow_l"], x=-0.5)
        rot(rig["hip_l"], x=k["legs"][0])
        rot(rig["hip_r"], x=k["legs"][1])
        rot(rig["knee_r"], x=0.4)
        rot(rig["neck"], *k["neck"])
        shift(rig["body"], dz=k["dz"])
    elif anim == "cast":
        # Arms raised to call something up; a light gathers above the hands on the second frame.
        up = 2.0 + 0.5 * frame
        rot(rig["arm_l"], x=-up, y=0.35 + 0.25 * frame)
        rot(rig["arm_r"], x=-up, y=-0.35 - 0.25 * frame)
        rot(rig["elbow_l"], x=-0.4)
        rot(rig["elbow_r"], x=-0.4)
        rot(rig["waist"], x=stoop - 0.12 - 0.06 * frame)
        rot(rig["neck"], x=-0.25)
        shift(rig["body"], dz=0.02 * frame)
        rot(rig["hip_l"], x=-0.15)
        rot(rig["hip_r"], x=0.15)
        if frame == 1:
            show(rig, "spark")
    elif anim == "hurt":
        # Knocked back: leaning away, arms flung out, head thrown back.
        rot(rig["waist"], x=-0.22, z=0.12)
        rot(rig["neck"], x=-0.3)
        rot(rig["arm_l"], x=-0.9, y=0.9)
        rot(rig["arm_r"], x=-0.7, y=-1.0)
        rot(rig["elbow_l"], x=-0.6)
        rot(rig["elbow_r"], x=-0.6)
        rot(rig["hip_l"], x=-0.45)
        rot(rig["hip_r"], x=0.2)
        rot(rig["knee_r"], x=0.5)
        shift(rig["body"], dz=-0.03)
    elif anim == "down":
        # Flat on their back, head away from the camera, whichever way they faced.
        rig["root"].rotation_euler = (0, 0, 0)
        rot(rig["body"], x=-math.pi / 2)
        shift(rig["body"], dz=-0.3, dy=-0.2)
        rot(rig["arm_l"], y=0.7)
        rot(rig["arm_r"], x=-0.3, y=-0.5)
        rot(rig["hip_l"], y=-0.12)
        rot(rig["hip_r"], y=0.1)
        rot(rig["knee_l"], x=0.5)
        rot(rig["neck"], z=0.4)


def sit(rig, seat=0.24):
    """Sits a person down: thighs forward, shins down, hips dropped onto a seat ``seat`` high."""
    rot(rig["hip_l"], x=-math.pi / 2 * 0.95)
    rot(rig["hip_r"], x=-math.pi / 2 * 0.95)
    rot(rig["knee_l"], x=math.pi / 2 * 0.95)
    rot(rig["knee_r"], x=math.pi / 2 * 0.95)
    shift(rig["body"], dz=seat - 0.4, dy=0.05)
    rot(rig["arm_l"], x=-0.55, y=0.1)
    rot(rig["arm_r"], x=-0.55, y=-0.1)
    rot(rig["elbow_l"], x=-0.5)
    rot(rig["elbow_r"], x=-0.5)


def build(look):
    width, height = look.get("build", (1.0, 1.0))
    skin = s.material(look["skin"])
    hair = s.material(look["hair"])
    shirt = s.material(look["shirt"], pattern=("plaid", look["plaid"]) if "plaid" in look else None)
    pants = s.material(look["pants"])
    shoes = s.material(look["shoes"])
    dark = s.material("#1a1210")

    root = joint("root", (0, 0, 0))
    hip_z = 0.40
    body = joint("body", (0, 0, hip_z), root)  # the hips: legs hang from here, the waist sits on it

    # Legs: thigh from the hip, shin from the knee.
    knee_z = 0.24
    legs = {}
    skirt = look.get("skirt")
    for side, x in (("l", -0.1), ("r", 0.1)):
        hip = joint(f"hip_{side}", (x, 0, hip_z), body)
        knee = joint(f"knee_{side}", (x, 0, knee_z), hip)
        r = 0.07 if skirt else 0.085
        if not skirt:
            s.limb((x, 0, hip_z), (x, 0, knee_z), r, pants, hip)
        s.limb((x, 0, knee_z), (x, 0, 0.1), r * 0.92, pants, knee)
        s.ball((x, -0.035, 0.065), (0.09, 0.13, 0.07), shoes, knee)
        legs[side] = (hip, knee)

    if skirt:
        s.cylinder((0, 0, 0.33), 0.25, 0.3, pants, body, radius_top=0.17)
    else:
        s.ball((0, 0, 0.43), (0.21, 0.15, 0.11), pants, body)
    s.cylinder((0, 0, 0.44), 0.205, 0.05, s.material("#2a1c14"), body)  # belt

    waist = joint("waist", (0, 0, 0.45), body)
    s.ball((0, 0, 0.64), (0.215, 0.155, 0.23), shirt, waist)
    if "overalls" in look:
        s.ball((0, -0.012, 0.58), (0.2, 0.15, 0.17), s.material(look["overalls"]), waist)
    if "apron" in look:
        s.ball((0, -0.03, 0.52), (0.19, 0.13, 0.25), s.material(look["apron"]), waist)
    if "waistcoat" in look:
        s.ball((0, -0.012, 0.66), (0.205, 0.15, 0.2), s.material(look["waistcoat"]), waist)
        s.box((0, -0.15, 0.78), (0.1, 0.03, 0.05), s.material("#1a1210"), waist)  # a bow tie
    if "necklace" in look:
        for i, a in enumerate(np.linspace(-1.1, 1.1, 9)):
            s.ball((0.13 * math.sin(a), -0.13 * math.cos(a), 0.83 - 0.05 * math.cos(a)), 0.025, s.material(look["necklace"]), waist)
    if "vest" in look:
        # An open vest: two panels down the front and the back.
        vest = s.material(look["vest"])
        s.ball((0, 0.02, 0.66), (0.22, 0.16, 0.21), vest, waist)
        s.box((0, -0.15, 0.66), (0.08, 0.04, 0.3), shirt, waist)
    if "satchel" in look:
        bag = s.material(look["satchel"])
        s.limb((-0.17, -0.1, 0.82), (0.2, -0.12, 0.5), 0.02, bag, waist)
        s.ball((0.22, -0.05, 0.47), (0.08, 0.1, 0.1), bag, waist)
    if "scarf" in look:
        s.cylinder((0, 0, 0.84), 0.15, 0.07, s.material(look["scarf"]), waist)
    if "coat" in look:
        # A long duster, open at the front, hanging from the waist to the knees.
        coat = s.material(look["coat"])
        s.ball((0, 0.01, 0.64), (0.225, 0.165, 0.235), coat, waist)
        s.cylinder((0, 0.03, 0.3), 0.27, 0.36, coat, body, radius_top=0.22)
        s.box((0, -0.16, 0.6), (0.12, 0.04, 0.4), shirt, waist)  # the shirt showing between the lapels

    # Arms: upper arm from the shoulder, forearm and hand from the elbow.
    arms = {}
    short = look.get("sleeves") == "short"
    sleeve = skin if short else shirt
    for side, x in (("l", -0.25), ("r", 0.25)):
        shoulder = joint(f"arm_{side}", (x, 0, 0.8), waist)
        elbow_at = (x * 1.04, 0, 0.64)
        elbow = joint(f"elbow_{side}", elbow_at, shoulder)
        if short:
            s.ball((x, 0, 0.77), 0.08, shirt, shoulder)
        s.limb((x, 0, 0.8), elbow_at, 0.065, sleeve, shoulder, end_radius=0.062)
        s.limb(elbow_at, (x * 1.08, 0, 0.5), 0.062, sleeve, elbow, end_radius=0.058)
        s.ball((x * 1.08, 0, 0.47), 0.07, skin, elbow)
        arms[side] = (shoulder, elbow)

    extras = {
        "weapon": extra(arms["r"][1], lambda: _weapon(look.get("weapon"), arms["r"][1])),
        "spark": extra(waist, lambda: (s.ball((0, -0.3, 1.3), 0.08, s.material("#fff4c0", glow=True), waist),
                                       s.ball((0, -0.28, 1.3), 0.14, s.material("#f8c040", glow=True), waist))),
    }

    # Head, on the neck.
    neck = joint("neck", (0, 0, 0.88), waist)
    head_z = 1.12
    s.ball((0, 0, head_z), (0.3, 0.28, 0.28), skin, neck, segments=24)
    for x in (-0.3, 0.3):
        s.ball((x, 0.0, head_z - 0.01), (0.05, 0.04, 0.07), skin, neck)  # ears
    for x in (-0.105, 0.105):
        if look.get("eye_whites"):
            s.ball((x, -0.255, head_z - 0.02), (0.06, 0.03, 0.07), s.material("#f4f0e6", glow=True), neck)
            s.ball((x, -0.278, head_z - 0.025), (0.035, 0.02, 0.05), dark, neck)
        else:
            s.ball((x, -0.262, head_z - 0.02), (0.042, 0.03, 0.062), dark, neck)

    if not look.get("bald"):
        s.ball((0, 0.045, head_z + 0.06), (0.315, 0.29, 0.27), hair, neck, segments=24)
        s.ball((0, -0.17, head_z + 0.17), (0.25, 0.1, 0.09), hair, neck)  # fringe
    else:
        s.ball((0, 0.09, head_z - 0.02), (0.29, 0.22, 0.2), hair, neck)
    if look.get("long_hair"):
        s.ball((0, 0.12, head_z - 0.18), (0.3, 0.17, 0.3), hair, neck)
    if "mask" in look:
        s.ball((0, -0.17, head_z - 0.12), (0.26, 0.15, 0.13), s.material(look["mask"]), neck)
    if "moustache" in look:
        s.ball((0, -0.25, head_z - 0.09), (0.15, 0.05, 0.04), s.material(look["moustache"]), neck)
    if look.get("bun"):
        s.ball((0, 0.12, head_z + 0.24), 0.12, hair, neck)
    if "beard" in look:
        beard = s.material(look["beard"])
        s.ball((0, -0.17, head_z - 0.15), (0.24, 0.14, 0.15), beard, neck)
        s.ball((0, -0.24, head_z - 0.08), (0.11, 0.04, 0.03), beard, neck)
    if "headscarf" in look:
        scarf = s.material(look["headscarf"])
        s.ball((0, 0.1, head_z + 0.13), (0.3, 0.26, 0.2), scarf, neck, segments=24)
        s.ball((0, 0.27, head_z + 0.02), (0.08, 0.06, 0.08), scarf, neck)

    hat = look.get("hat")
    if hat:
        style, colour = hat
        mat = s.material(colour, pattern=("stripes", "#a8823a", 30) if style == "straw" else None)
        top = head_z + 0.2
        if style in ("brim", "straw"):
            wide = 0.4 if style == "straw" else 0.34
            s.cylinder((0, 0, top), wide, 0.035, mat, neck, segments=24)
            s.cylinder((0, 0, top + 0.09), 0.21, 0.18, mat, neck, radius_top=0.18, segments=20)
            s.cylinder((0, 0, top + 0.035), 0.225, 0.04, s.material("#4a2e18"), neck, segments=20)
        elif style == "toque":
            s.ball((0, 0.02, top - 0.02), (0.3, 0.29, 0.2), mat, neck, segments=20)
            band = s.material("#4a5a7a") if colour == "#2a3a5a" else s.material("#e8e4dc")
            s.cylinder((0, 0.02, top - 0.07), 0.3, 0.07, band, neck)
            s.ball((0, 0.02, top + 0.2), 0.07, s.material("#e8e4dc"), neck)
        elif style == "cap":
            # A flat cap, peaked at the front.
            s.ball((0, 0.02, top - 0.04), (0.27, 0.28, 0.1), mat, neck, segments=20)
            s.ball((0, -0.22, top - 0.08), (0.16, 0.1, 0.025), mat, neck)
        elif style == "derby":
            s.cylinder((0, 0, top), 0.3, 0.03, mat, neck, segments=24)
            s.ball((0, 0, top + 0.06), (0.21, 0.21, 0.17), mat, neck, segments=20)
        elif style == "ten":
            # A cowboy hat: a wide brim turned up at the sides, a tall creased crown.
            s.cylinder((0, 0, top), 0.42, 0.03, mat, neck, segments=24)
            for x in (-1, 1):
                s.ball((0.36 * x, 0, top + 0.05), (0.07, 0.3, 0.05), mat, neck)
            s.cylinder((0, 0, top + 0.12), 0.21, 0.24, mat, neck, radius_top=0.17, segments=20)
            s.ball((0, 0, top + 0.25), (0.15, 0.17, 0.05), s.material("#2a1c14"), neck)  # the crease
            s.cylinder((0, 0, top + 0.04), 0.22, 0.04, s.material("#3a2618"), neck, segments=20)
        elif style == "pot":
            # Johnny's cooking pot, worn for a hat, handle out the back.
            s.cylinder((0, 0, top + 0.05), 0.25, 0.2, mat, neck, segments=18)
            s.cylinder((0, 0, top + 0.16), 0.27, 0.025, mat, neck, segments=18)
            s.limb((0, 0.25, top + 0.12), (0, 0.48, top + 0.14), 0.025, s.material("#4a4a52"), neck)
        elif style == "top":
            s.cylinder((0, 0, top), 0.32, 0.03, mat, neck, segments=24)
            s.cylinder((0, 0, top + 0.17), 0.2, 0.32, mat, neck, radius_top=0.21, segments=20)
            s.cylinder((0, 0, top + 0.06), 0.205, 0.05, s.material("#c83a3a"), neck, segments=20)
        elif style == "chef":
            s.cylinder((0, 0, top + 0.08), 0.24, 0.24, mat, neck, radius_top=0.27)
            s.ball((0, 0, top + 0.22), (0.3, 0.3, 0.13), mat, neck)

    root.scale = (width, width, height)
    return dict(root=root, body=body, waist=waist, neck=neck, look=look, extras=extras,
                hip_l=legs["l"][0], knee_l=legs["l"][1], hip_r=legs["r"][0], knee_r=legs["r"][1],
                arm_l=arms["l"][0], elbow_l=arms["l"][1], arm_r=arms["r"][0], elbow_r=arms["r"][1])


def _weapon(kind, hand):
    """What a fighter holds in their right fist, pointing forward from it."""
    x, z = 0.27, 0.47
    wood = s.material("#7a4e2a")
    steel = s.material("#c8ccd4")
    if kind == "knife":
        s.box((x, -0.06, z), (0.04, 0.08, 0.05), wood, hand)
        s.box((x, -0.2, z), (0.025, 0.22, 0.06), steel, hand)
    elif kind == "axe":
        s.limb((x, 0.05, z), (x, -0.45, z), 0.025, wood, hand)
        s.box((x, -0.42, z + 0.08), (0.04, 0.12, 0.2), steel, hand)
    elif kind == "club":
        s.limb((x, 0.03, z), (x, -0.4, z), 0.035, wood, hand, end_radius=0.05)
    elif kind == "pole":
        # A keelboat pole, held upright and a bit forward.
        s.limb((x, 0.0, z - 0.45), (x, -0.08, z + 0.75), 0.022, wood, hand)
    elif kind == "lantern":
        s.limb((x, -0.02, z), (x, -0.02, z - 0.1), 0.01, s.material("#2a2a30"), hand)
        s.cylinder((x, -0.02, z - 0.17), 0.06, 0.12, s.material("#ffd870", glow=True), hand, segments=10)
        s.cylinder((x, -0.02, z - 0.1), 0.065, 0.02, s.material("#2a2a30"), hand, segments=10)
        s.cylinder((x, -0.02, z - 0.24), 0.065, 0.02, s.material("#2a2a30"), hand, segments=10)
    elif kind == "book":
        s.box((x, -0.06, z), (0.05, 0.12, 0.15), s.material("#6a2a2a"), hand)
        s.box((x - 0.01, -0.06, z), (0.04, 0.11, 0.14), s.material("#f0e8d4"), hand)
    elif kind == "cane":
        s.limb((x, -0.02, z), (x, -0.06, z - 0.45), 0.018, s.material("#1a1210"), hand)
        s.ball((x, -0.02, z + 0.02), 0.035, s.material("#e0b848"), hand)
    elif kind == "lasso":
        # A coiled rope in the fist, a loop of it trailing.
        rope = s.material("#d0b480")
        s.cylinder((x, -0.08, z), 0.13, 0.04, rope, hand, rotation=(math.pi / 2, 0, 0), segments=16)
        s.cylinder((x, -0.08, z), 0.085, 0.045, s.material("#7a5a3a"), hand, rotation=(math.pi / 2, 0, 0), segments=16)
        s.limb((x, -0.1, z - 0.12), (x + 0.02, -0.14, z - 0.32), 0.015, rope, hand)
    elif kind == "umbrella":
        # Febold's umbrella, furled: he likes to be ready for anything.
        s.limb((x, -0.02, z + 0.05), (x, -0.06, z - 0.5), 0.015, s.material("#2a2a30"), hand)
        s.cylinder((x, -0.05, z - 0.22), 0.06, 0.4, s.material("#2a3a5a"), hand, radius_top=0.02, segments=10)
        s.ball((x, -0.02, z + 0.06), 0.03, s.material("#c8a040"), hand)
    elif kind == "hammer":
        s.limb((x, 0.05, z), (x, -0.5, z), 0.025, wood, hand)
        s.box((x, -0.5, z), (0.12, 0.12, 0.26), s.material("#4a4a52"), hand)
