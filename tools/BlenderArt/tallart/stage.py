"""
The stage everything is rendered on: an orthographic camera looking down at the party's usual
three-quarter angle, a sun from the upper left, toon-shaded materials, and the post-processing
that turns a render into pixel art (block-mode downsampling, hard alpha, a dark outline).

Units: one Blender unit is one map tile, which is 32 texels across at scale 1.
"""
import math
import os
import struct
import tempfile
import zlib

import bpy
import numpy as np
from mathutils import Vector

TEXELS_PER_TILE = 32
SUPERSAMPLE = 4
ELEVATION = math.radians(38)  # camera angle above the horizon

_materials = {}
_tmp = tempfile.mkdtemp(prefix="tallart_")


# ---- Colours ---------------------------------------------------------------------------------

def srgb(hex_colour):
    h = hex_colour.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def linear(hex_colour):
    def one(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return tuple(one(c) for c in srgb(hex_colour)) + (1.0,)


# ---- Scene -----------------------------------------------------------------------------------

def reset():
    """A clean scene with the camera, sun and render settings, and nothing else."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _materials.clear()
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.film_transparent = True
    scene.render.filter_size = 0.0
    scene.eevee.taa_render_samples = 1
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.resolution_percentage = 100

    world = bpy.data.worlds.new("World")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.2, 0.2, 0.24, 1)
    scene.world = world

    sun_data = bpy.data.lights.new("Sun", "SUN")
    sun_data.energy = 3.2
    sun_data.use_shadow = False
    sun = bpy.data.objects.new("Sun", sun_data)
    scene.collection.objects.link(sun)
    # Light from the upper left and a little in front of the subject.
    sun.rotation_euler = Vector((0.55, 0.7, -1.1)).to_track_quat("-Z", "Y").to_euler()

    cam_data = bpy.data.cameras.new("Camera")
    cam_data.type = "ORTHO"
    cam_data.sensor_fit = "HORIZONTAL"
    cam = bpy.data.objects.new("Camera", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.rotation_euler = (math.pi / 2 - ELEVATION, 0, 0)
    return scene


def clear_subject():
    """Removes every mesh and empty, keeping the camera, sun and materials."""
    for obj in list(bpy.data.objects):
        if obj.type in {"MESH", "EMPTY", "CURVE"}:
            bpy.data.objects.remove(obj, do_unlink=True)
    for mesh in list(bpy.data.meshes):
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)


# ---- Materials -------------------------------------------------------------------------------

# Shading bands, as multipliers on the base colour: shadow (cool), mid, lit, highlight (warm).
BANDS = [
    (0.00, (0.42, 0.40, 0.58)),
    (0.30, (0.70, 0.68, 0.80)),
    (0.62, (1.00, 0.98, 0.96)),
    (1.05, (1.18, 1.14, 1.04)),
]


def material(colour, pattern=None, bands=BANDS, glow=False):
    """
    A toon material: lit by the sun in a few hard bands. ``pattern`` optionally mixes in a second
    colour: ("plaid", colour2), ("clumps", colour2, scale) or ("stripes", colour2, scale).
    """
    key = (colour, pattern, tuple(bands), glow)
    if key in _materials:
        return _materials[key]
    m = bpy.data.materials.new(f"m{len(_materials)}")
    m.use_nodes = True
    nt = m.node_tree
    n = nt.nodes
    n.clear()
    out = n.new("ShaderNodeOutputMaterial")
    emit = n.new("ShaderNodeEmission")
    nt.links.new(emit.outputs[0], out.inputs["Surface"])

    base = n.new("ShaderNodeRGB")
    base.outputs[0].default_value = linear(colour)
    base_out = base.outputs[0]
    if pattern is not None:
        base_out = _pattern(nt, base_out, pattern)

    if glow:
        nt.links.new(base_out, emit.inputs["Color"])
        emit.inputs["Strength"].default_value = 1.0
        _materials[key] = m
        return m

    diffuse = n.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs["Color"].default_value = (1, 1, 1, 1)
    to_rgb = n.new("ShaderNodeShaderToRGB")
    nt.links.new(diffuse.outputs[0], to_rgb.inputs[0])
    bw = n.new("ShaderNodeRGBToBW")
    nt.links.new(to_rgb.outputs["Color"], bw.inputs[0])
    ramp = n.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    elements = ramp.color_ramp.elements
    while len(elements) < len(bands):
        elements.new(0.5)
    for element, (position, tint) in zip(elements, bands):
        element.position = min(position, 1.0)
        element.color = tint + (1,)
    # Positions above 1 can't go in a ramp; scale the light down instead.
    scale = n.new("ShaderNodeMath")
    scale.operation = "MULTIPLY"
    scale.inputs[1].default_value = 1 / 1.1
    nt.links.new(bw.outputs[0], scale.inputs[0])
    nt.links.new(scale.outputs[0], ramp.inputs["Fac"])

    mix = n.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1.0
    nt.links.new(base_out, mix.inputs[6])
    nt.links.new(ramp.outputs["Color"], mix.inputs[7])
    nt.links.new(mix.outputs[2], emit.inputs["Color"])
    _materials[key] = m
    return m


def _pattern(nt, base_out, pattern):
    n = nt.nodes
    kind, second = pattern[0], pattern[1]
    other = n.new("ShaderNodeRGB")
    other.outputs[0].default_value = linear(second)
    coords = n.new("ShaderNodeTexCoord")
    mix = n.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    nt.links.new(base_out, mix.inputs[6])
    nt.links.new(other.outputs[0], mix.inputs[7])
    if kind == "plaid":
        # Bands across and down, darker where they cross.
        sep = n.new("ShaderNodeSeparateXYZ")
        nt.links.new(coords.outputs["Object"], sep.inputs[0])
        total = None
        for axis in ("X", "Z"):
            wave = n.new("ShaderNodeMath")
            wave.operation = "SINE"
            mul = n.new("ShaderNodeMath")
            mul.operation = "MULTIPLY"
            mul.inputs[1].default_value = 15.0
            nt.links.new(sep.outputs[axis], mul.inputs[0])
            nt.links.new(mul.outputs[0], wave.inputs[0])
            step = n.new("ShaderNodeMath")
            step.operation = "GREATER_THAN"
            step.inputs[1].default_value = 0.35
            nt.links.new(wave.outputs[0], step.inputs[0])
            if total is None:
                total = step
            else:
                add = n.new("ShaderNodeMath")
                add.operation = "ADD"
                nt.links.new(total.outputs[0], add.inputs[0])
                nt.links.new(step.outputs[0], add.inputs[1])
                total = add
        half = n.new("ShaderNodeMath")
        half.operation = "MULTIPLY"
        half.inputs[1].default_value = 0.5
        nt.links.new(total.outputs[0], half.inputs[0])
        nt.links.new(half.outputs[0], mix.inputs["Factor"])
    else:
        scale = pattern[2] if len(pattern) > 2 else 4.0
        if kind in ("stripes", "rows", "rows_y"):
            tex = n.new("ShaderNodeTexWave")
            tex.inputs["Scale"].default_value = scale
            tex.inputs["Distortion"].default_value = 1.5 if kind == "stripes" else 0.0
            if kind != "stripes":
                tex.wave_profile = "SAW"
                tex.bands_direction = "Z" if kind == "rows" else "Y"
        else:
            tex = n.new("ShaderNodeTexNoise")
            tex.inputs["Scale"].default_value = scale
            tex.inputs["Detail"].default_value = 1.0
        nt.links.new(coords.outputs["Object"], tex.inputs["Vector"])
        step = n.new("ShaderNodeMath")
        step.operation = "GREATER_THAN"
        step.inputs[1].default_value = pattern[3] if len(pattern) > 3 else 0.55
        nt.links.new(tex.outputs["Fac"], step.inputs[0])
        nt.links.new(step.outputs[0], mix.inputs["Factor"])
    return mix.outputs[2]


# ---- Shapes ----------------------------------------------------------------------------------

def _finish(obj, mat, parent, smooth):
    obj.data.materials.append(mat)
    if smooth:
        for poly in obj.data.polygons:
            poly.use_smooth = True
    if parent is not None:
        obj.parent = parent
        obj.matrix_parent_inverse = parent.matrix_world.inverted()
    return obj


def _link(obj):
    bpy.context.scene.collection.objects.link(obj)
    return obj


def ball(loc, scale, mat, parent=None, segments=18, rotation=(0, 0, 0), smooth=True):
    import bmesh
    mesh = bpy.data.meshes.new("ball")
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segments, v_segments=max(6, segments // 2), radius=1.0)
    bm.to_mesh(mesh)
    bm.free()
    obj = _link(bpy.data.objects.new("ball", mesh))
    obj.location = loc
    obj.scale = scale if isinstance(scale, (tuple, list)) else (scale,) * 3
    obj.rotation_euler = rotation
    bpy.context.view_layer.update()
    return _finish(obj, mat, parent, smooth)


def blob(loc, radius, mat, parent=None, lumps=0.25, seed=0, scale=(1, 1, 1), smooth=True, subdivisions=3):
    """A lumpy icosphere, for foliage and rocks."""
    import bmesh
    mesh = bpy.data.meshes.new("blob")
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdivisions, radius=1.0)
    rng = np.random.default_rng(seed)
    bumps = rng.normal(size=(8, 3))
    bumps /= np.linalg.norm(bumps, axis=1, keepdims=True)
    for v in bm.verts:
        p = np.array(v.co)
        push = sum(max(0.0, float(np.dot(p, b))) ** 6 for b in bumps)
        v.co = v.co * (1.0 + lumps * (push - 0.4))
    bm.to_mesh(mesh)
    bm.free()
    obj = _link(bpy.data.objects.new("blob", mesh))
    obj.location = loc
    obj.scale = tuple(radius * s for s in scale)
    bpy.context.view_layer.update()
    return _finish(obj, mat, parent, smooth)


def cylinder(loc, radius, depth, mat, parent=None, rotation=(0, 0, 0), segments=16, radius_top=None, smooth=True):
    import bmesh
    mesh = bpy.data.meshes.new("cyl")
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=segments, radius1=radius,
                          radius2=radius if radius_top is None else radius_top, depth=depth)
    bm.to_mesh(mesh)
    bm.free()
    obj = _link(bpy.data.objects.new("cyl", mesh))
    obj.location = loc
    obj.rotation_euler = rotation
    bpy.context.view_layer.update()
    obj = _finish(obj, mat, parent, smooth=False)
    if smooth:
        # Smooth the sides but keep the caps flat.
        for poly in obj.data.polygons:
            poly.use_smooth = abs(poly.normal.z) < 0.9
    return obj


def box(loc, size, mat, parent=None, rotation=(0, 0, 0), bevel=0.0):
    import bmesh
    mesh = bpy.data.meshes.new("box")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]
        v.co.y *= size[1]
        v.co.z *= size[2]
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect="EDGES")
    bm.to_mesh(mesh)
    bm.free()
    obj = _link(bpy.data.objects.new("box", mesh))
    obj.location = loc
    obj.rotation_euler = rotation
    bpy.context.view_layer.update()
    return _finish(obj, mat, parent, smooth=False)


def limb(a, b, radius, mat, parent=None, end_radius=None):
    """A tapered, rounded limb from point a to point b."""
    a, b = Vector(a), Vector(b)
    axis = b - a
    length = axis.length
    rot = axis.to_track_quat("Z", "Y").to_euler()
    mid = (a + b) / 2
    obj = cylinder(tuple(mid), radius, length, mat, parent, rotation=tuple(rot),
                   radius_top=end_radius if end_radius is not None else radius, segments=12)
    ball(tuple(a), radius, mat, parent, segments=12)
    ball(tuple(b), end_radius if end_radius is not None else radius, mat, parent, segments=12)
    return obj


def pivot(name, loc, parent=None):
    empty = _link(bpy.data.objects.new(name, None))
    empty.location = loc
    if parent is not None:
        empty.parent = parent
        empty.matrix_parent_inverse = parent.matrix_world.inverted()
    bpy.context.view_layer.update()
    return empty


# ---- Rendering -------------------------------------------------------------------------------

def render(width, height, anchor, scale=1.0, elevation=ELEVATION):
    """
    Renders the scene into a ``height`` x ``width`` RGBA pixel-art image (uint8, rows top-down).
    ``anchor`` is the (x, y) texel, from the top left, where the world origin lands. ``scale``
    draws everything bigger, for sprites shown at a larger size in game.
    """
    scene = bpy.context.scene
    cam = scene.camera
    ppu = TEXELS_PER_TILE * scale
    cam.data.ortho_scale = width / ppu
    scene.render.resolution_x = width * SUPERSAMPLE
    scene.render.resolution_y = height * SUPERSAMPLE

    cam.rotation_euler = (math.pi / 2 - elevation, 0, 0)
    forward = Vector((0, math.cos(elevation), -math.sin(elevation)))
    up = Vector((0, math.sin(elevation), math.cos(elevation)))
    right = Vector((1, 0, 0))
    ax, ay = anchor
    # Put the camera's centre where the origin must sit relative to the image centre.
    target = up * ((ay - height / 2) / ppu) - right * ((ax - width / 2) / ppu)
    cam.location = target - forward * 30
    cam.data.clip_end = 100

    path = os.path.join(_tmp, "frame.png")
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(path, check_existing=False)
    w, h = image.size
    pixels = np.empty(w * h * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    big = (pixels.reshape(h, w, 4)[::-1] * 255 + 0.5).astype(np.uint8)
    return downsample(big, SUPERSAMPLE)


def downsample(big, factor):
    """Each output texel takes the most common colour in its block, if the block is mostly covered."""
    h, w = big.shape[0] // factor, big.shape[1] // factor
    blocks = big.reshape(h, factor, w, factor, 4).transpose(0, 2, 1, 3, 4).reshape(h, w, factor * factor, 4)
    alpha = blocks[..., 3] >= 128
    coverage = alpha.sum(axis=2)
    out = np.zeros((h, w, 4), dtype=np.uint8)
    keys = (blocks[..., 0].astype(np.int64) << 16) | (blocks[..., 1].astype(np.int64) << 8) | blocks[..., 2]
    for y in range(h):
        for x in range(w):
            if coverage[y, x] * 2 < factor * factor:
                continue
            values = keys[y, x][alpha[y, x]]
            uniq, counts = np.unique(values, return_counts=True)
            k = int(uniq[np.argmax(counts)])
            out[y, x] = ((k >> 16) & 255, (k >> 8) & 255, k & 255, 255)
    return out


def outline(img, darkness=0.32, ink=(26, 16, 24)):
    """A one-texel outline around everything opaque, tinted by the colour it borders."""
    out = img.copy()
    opaque = img[..., 3] > 0
    h, w = opaque.shape
    for y in range(h):
        for x in range(w):
            if opaque[y, x]:
                continue
            darkest = None
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and opaque[ny, nx]:
                    c = img[ny, nx, :3].astype(np.float32)
                    if darkest is None or c.sum() < darkest.sum():
                        darkest = c
            if darkest is not None:
                c = darkest * darkness * 0.6 + np.array(ink, np.float32) * 0.4
                out[y, x] = (*np.clip(c, 0, 255).astype(np.uint8), 255)
    return out


def ground_shadow(img, centre, radius, alpha=0.32, colour=(20, 18, 34)):
    """Puts a soft ellipse of shadow on the ground under what's already drawn."""
    h, w = img.shape[:2]
    cx, cy = centre
    rx, ry = radius
    yy, xx = np.mgrid[0:h, 0:w]
    d = ((xx + 0.5 - cx) / rx) ** 2 + ((yy + 0.5 - cy) / ry) ** 2
    shade = np.where(d < 1.0, alpha, 0.0)
    shade = np.where(d < 0.55, alpha * 1.25, shade)
    under = np.zeros_like(img)
    under[..., :3] = colour
    under[..., 3] = (shade * 255).astype(np.uint8)
    return over(img, under)


def over(top, bottom):
    """Alpha-composites ``top`` over ``bottom`` (both uint8 RGBA)."""
    ta = top[..., 3:4].astype(np.float32) / 255
    ba = bottom[..., 3:4].astype(np.float32) / 255
    a = ta + ba * (1 - ta)
    rgb = (top[..., :3] * ta + bottom[..., :3] * ba * (1 - ta)) / np.maximum(a, 1e-6)
    out = np.concatenate([rgb, a * 255], axis=-1)
    return np.clip(out + 0.5, 0, 255).astype(np.uint8)


# ---- Files -----------------------------------------------------------------------------------

def save_png(img, path):
    """Writes an RGBA uint8 image (rows top-down) as a PNG."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    h, w = img.shape[:2]
    raw = b"".join(b"\x00" + img[y].tobytes() for y in range(h))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)
    print(f"{path} ({w}x{h})")


def contact(images, scale=3, background="#5c9e3f", gap=6):
    """Lays images side by side, blown up, on a plain background: for looking at renders."""
    bg = np.array([int(c * 255) for c in srgb(background)] + [255], np.uint8)
    big = [np.repeat(np.repeat(i, scale, 0), scale, 1) for i in images]
    h = max(b.shape[0] for b in big) + gap * 2
    w = sum(b.shape[1] for b in big) + gap * (len(big) + 1)
    sheet = np.tile(bg, (h, w, 1))
    x = gap
    for b in big:
        region = sheet[gap:gap + b.shape[0], x:x + b.shape[1]]
        sheet[gap:gap + b.shape[0], x:x + b.shape[1]] = over(b, region)
        x += b.shape[1] + gap
    return sheet
