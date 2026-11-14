"""
People: one chibi body built from rounded shapes, dressed per look, and posed through a four-frame
walk in each of the four facings. Sheets are 4 frames across by 4 facings down (Down, Up, Left,
Right), 32x48 texels a frame at scale 1, feet 4 texels above the bottom.
"""
import math

from . import stage as s

FRAME_W, FRAME_H, FOOT = 32, 48, 4
ELEVATION = math.radians(22)  # characters are seen more from the front than the ground is

# skin, hair, shirt, pants, shoes; then optional extras.
LOOKS = {
    "lead": dict(skin="#e8b88a", hair="#6b3e1f", shirt="#3f6fb5", pants="#5a4632", shoes="#3a2616",
                 hat=("brim", "#b88a4a"), scarf="#c8483a"),
    "elder": dict(skin="#d9a77a", hair="#e8e8e8", shirt="#5f8a4a", pants="#4a4a5a", shoes="#2a2a2a",
                  beard="#e8e8e8", build=(1.0, 0.94), bald=True),
    "farmer": dict(skin="#c98b5a", hair="#3a2414", shirt="#c94a3a", pants="#4a6aa0", shoes="#3a2616",
                   hat=("straw", "#e0c070"), overalls="#4a6aa0"),
    "lumberjack": dict(skin="#e0a878", hair="#4a2a14", shirt="#b83a2a", pants="#3a4a6a", shoes="#2a1a0e",
                       hat=("toque", "#2a3a5a"), beard="#5a3418", plaid="#5a1a14", build=(1.12, 1.0)),
    "paul": dict(skin="#e0a070", hair="#1e1410", shirt="#c83232", pants="#34508c", shoes="#2a1a0e",
                 hat=("toque", "#c83232"), beard="#1e1410", plaid="#2a1010", build=(1.18, 1.0)),
    "storekeeper": dict(skin="#f0c49a", hair="#8a4a2a", shirt="#7a4a9a", pants="#4a3a5a", shoes="#2a1a10",
                        long_hair=True, apron="#eee6d4", skirt=True),
    "cook": dict(skin="#e8b88a", hair="#5a3a1a", shirt="#eeeae0", pants="#6a5a4a", shoes="#2a1a10",
                 hat=("chef", "#f6f4ee"), beard="#5a3a1a", apron="#f6f4ee", build=(1.14, 1.0)),
    "john_henry": dict(skin="#5a3824", hair="#1a1410", shirt="#ece8dc", pants="#34508c", shoes="#2a1a10",
                       eye_whites=True, build=(1.16, 1.04), sleeves="short"),
    "polly_ann": dict(skin="#6b4428", hair="#1a1410", shirt="#b8405a", pants="#4a2a3a", shoes="#2a1a10",
                      long_hair=True, eye_whites=True, skirt=True, headscarf="#e8c050"),
    "kid": dict(skin="#f0c49a", hair="#d8a040", shirt="#e0a030", pants="#6a4a8a", shoes="#3a2616",
                long_hair=True, build=(0.9, 0.84)),
}

FACINGS = [0.0, math.pi, -math.pi / 2, math.pi / 2]  # Down, Up, Left, Right


def sheet(name, scale=1.0):
    look = LOOKS[name]
    s.clear_subject()
    rig = build(look)
    return walk_sheet(rig, scale)


def walk_sheet(rig, scale, frame_w=FRAME_W, frame_h=FRAME_H, foot=FOOT, pose=None):
    import numpy as np
    pose = pose or walk_pose
    w, h = int(frame_w * scale), int(frame_h * scale)
    out = np.zeros((h * 4, w * 4, 4), dtype=np.uint8)
    for row, turn in enumerate(FACINGS):
        rig["root"].rotation_euler = (0, 0, turn)
        for frame in range(4):
            pose(rig, frame)
            img = s.render(w, h, (w / 2, h - foot * scale), scale, elevation=ELEVATION)
            out[row * h:(row + 1) * h, frame * w:(frame + 1) * w] = s.outline(img)
    return out


def walk_pose(rig, frame):
    step = {0: 0, 1: 1, 2: 0, 3: -1}[frame]
    swing = 0.5 * step
    rig["hip_l"].rotation_euler = (-swing, 0, 0)
    rig["hip_r"].rotation_euler = (swing, 0, 0)
    rig["arm_l"].rotation_euler = (swing * 0.9, 0, 0)
    rig["arm_r"].rotation_euler = (-swing * 0.9, 0, 0)
    rig["body"].location = (0, 0, -0.025 if step else 0.0)


def build(look):
    width, height = look.get("build", (1.0, 1.0))
    skin = s.material(look["skin"])
    hair = s.material(look["hair"])
    shirt_pattern = ("plaid", look["plaid"]) if "plaid" in look else None
    shirt = s.material(look["shirt"], pattern=shirt_pattern)
    pants = s.material(look["pants"])
    shoes = s.material(look["shoes"])
    dark = s.material("#1a1210")

    root = s.pivot("root", (0, 0, 0))
    body = s.pivot("body", (0, 0, 0), root)

    # Legs, from the hips; each swings about its hip.
    hip_z = 0.40
    legs = {}
    for side, x in (("l", -0.1), ("r", 0.1)):
        hip = s.pivot(f"hip_{side}", (x, 0, hip_z), body)
        if look.get("skirt"):
            s.limb((x, 0, hip_z - 0.12), (x, 0, 0.1), 0.07, pants, hip)
        else:
            s.limb((x, 0, hip_z), (x, 0, 0.1), 0.085, pants, hip)
        s.ball((x, -0.035, 0.065), (0.09, 0.13, 0.07), shoes, hip)
        legs[side] = hip

    # Hips and body.
    if look.get("skirt"):
        s.cylinder((0, 0, 0.36), 0.25, 0.28, pants, body, radius_top=0.17)
    else:
        s.ball((0, 0, 0.43), (0.21, 0.15, 0.11), pants, body)
    s.ball((0, 0, 0.64), (0.215, 0.155, 0.23), shirt, body)
    s.cylinder((0, 0, 0.44), 0.205, 0.05, s.material("#2a1c14"), body)  # belt
    if "overalls" in look:
        s.ball((0, -0.012, 0.58), (0.2, 0.15, 0.17), s.material(look["overalls"]), body)
    if "apron" in look:
        s.ball((0, -0.03, 0.5), (0.19, 0.13, 0.25), s.material(look["apron"]), body)
    if "suspenders" in look:
        band = s.material(look["suspenders"])
        for x in (-0.09, 0.09):
            s.box((x, -0.148, 0.66), (0.03, 0.02, 0.36), band, body)
            s.box((x, 0.148, 0.66), (0.03, 0.02, 0.36), band, body)
    if "scarf" in look:
        s.cylinder((0, 0, 0.84), 0.15, 0.07, s.material(look["scarf"]), body)

    # Arms, from the shoulders.
    arms = {}
    sleeve = shirt if look.get("sleeves") != "short" else skin
    for side, x in (("l", -0.25), ("r", 0.25)):
        shoulder = s.pivot(f"arm_{side}", (x, 0, 0.8), body)
        if look.get("sleeves") == "short":
            s.ball((x, 0, 0.77), 0.08, shirt, shoulder)
        s.limb((x, 0, 0.8), (x * 1.08, 0, 0.5), 0.065, sleeve, shoulder, end_radius=0.06)
        s.ball((x * 1.08, 0, 0.47), 0.07, skin, shoulder)
        arms[side] = shoulder

    # Head.
    head_z = 1.12
    s.ball((0, 0, head_z), (0.3, 0.28, 0.28), skin, body, segments=24)
    for x in (-0.3, 0.3):
        s.ball((x, 0.0, head_z - 0.01), (0.05, 0.04, 0.07), skin, body)  # ears
    eye_mat = dark
    for x in (-0.105, 0.105):
        if look.get("eye_whites"):
            s.ball((x, -0.255, head_z - 0.02), (0.06, 0.03, 0.07), s.material("#f4f0e6", glow=True), body)
            s.ball((x, -0.278, head_z - 0.025), (0.035, 0.02, 0.05), eye_mat, body)
        else:
            s.ball((x, -0.262, head_z - 0.02), (0.042, 0.03, 0.062), eye_mat, body)

    if not look.get("bald"):
        s.ball((0, 0.045, head_z + 0.06), (0.315, 0.29, 0.27), hair, body, segments=24)
        s.ball((0, -0.17, head_z + 0.17), (0.25, 0.1, 0.09), hair, body)  # fringe
    else:
        s.ball((0, 0.09, head_z - 0.02), (0.29, 0.22, 0.2), hair, body)  # hair around the back
    if look.get("long_hair"):
        s.ball((0, 0.12, head_z - 0.18), (0.3, 0.17, 0.3), hair, body)
    if "beard" in look:
        beard = s.material(look["beard"])
        s.ball((0, -0.17, head_z - 0.15), (0.24, 0.14, 0.15), beard, body)
        s.ball((0, -0.24, head_z - 0.08), (0.11, 0.04, 0.03), beard, body)  # moustache
    if "headscarf" in look:
        s.ball((0, 0.1, head_z + 0.13), (0.3, 0.26, 0.2), s.material(look["headscarf"]), body, segments=24)
        s.ball((0, 0.27, head_z + 0.02), (0.08, 0.06, 0.08), s.material(look["headscarf"]), body)  # knot

    hat = look.get("hat")
    if hat:
        style, colour = hat
        mat = s.material(colour, pattern=("stripes", "#a8823a", 30) if style == "straw" else None)
        top = head_z + 0.2
        if style in ("brim", "straw"):
            wide = 0.4 if style == "straw" else 0.34
            s.cylinder((0, 0, top), wide, 0.035, mat, body, segments=24)
            s.cylinder((0, 0, top + 0.09), 0.21, 0.18, mat, body, radius_top=0.18, segments=20)
            s.cylinder((0, 0, top + 0.035), 0.225, 0.04, s.material("#4a2e18"), body, segments=20)  # band
        elif style == "toque":
            s.ball((0, 0.02, top - 0.02), (0.3, 0.29, 0.2), mat, body, segments=20)
            s.cylinder((0, 0.02, top - 0.07), 0.3, 0.07, s.material("#e8e4dc") if colour != "#2a3a5a" else s.material("#4a5a7a"), body)
            s.ball((0, 0.02, top + 0.2), 0.07, s.material("#e8e4dc"), body)
        elif style == "chef":
            s.cylinder((0, 0, top + 0.08), 0.24, 0.24, mat, body, radius_top=0.27)
            s.ball((0, 0, top + 0.22), (0.3, 0.3, 0.13), mat, body)

    root.scale = (width, width, height)
    return dict(root=root, body=body, hip_l=legs["l"], hip_r=legs["r"], arm_l=arms["l"], arm_r=arms["r"])
