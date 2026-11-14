"""
Portraits for the dialogue box: each speaker's head and shoulders, close up, turned a little
towards the right (where the text is), on a warm vignette. Drawn from the same rigs as their
field sprites, so they match.
"""
import math

import bpy
import numpy as np

from . import stage as s
from . import people

SIZE = 48
ZOOM = 1.85         # texels per tile, as a multiple of the field's
TURN = 0.3          # radians round towards the camera's right


def portrait(name):
    s.clear_subject()
    rig = people.build(people.LOOKS[name])
    people.reset(rig)
    rig["root"].rotation_euler = (0, 0, TURN)
    people.pose(rig, "idle", 0, 4)
    bpy.context.view_layer.update()
    # Centre on the head: a little above the neck joint, projected the way the camera sees it.
    head = rig["neck"].matrix_world.translation.copy()
    head.z += 0.16 * rig["root"].scale[2]
    e = people.ELEVATION
    up = head.y * math.sin(e) + head.z * math.cos(e)
    ppu = s.TEXELS_PER_TILE * ZOOM
    anchor = (SIZE / 2 - head.x * ppu, SIZE * 0.56 + up * ppu)
    img = s.outline(s.render(SIZE, SIZE, anchor, ZOOM, elevation=e))
    return _backdrop(img)


def _backdrop(img):
    """Lays the portrait over a soft lamplit circle, so it reads against the dialogue window."""
    h, w = img.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.sqrt((xx - w / 2 + 0.5) ** 2 + (yy - h * 0.42) ** 2) / (w * 0.62)
    glow = np.clip(1 - d, 0, 1) ** 1.4
    back = np.zeros((h, w, 4), np.float32)
    back[..., 0] = 40 + 120 * glow
    back[..., 1] = 34 + 90 * glow
    back[..., 2] = 52 + 50 * glow
    back[..., 3] = 255
    a = img[..., 3:4].astype(np.float32) / 255
    out = back.copy()
    out[..., :3] = img[..., :3] * a + back[..., :3] * (1 - a)
    return out.astype(np.uint8)
