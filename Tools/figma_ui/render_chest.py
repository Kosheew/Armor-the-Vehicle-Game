"""The reward chest, painted to match the hero car (T-090).

    blender --background --factory-startup --python Tools/figma_ui/render_chest.py -- OUT_DIR LOOK [layers]

LOOK: classic | puffy | studio. Without `layers` it writes OUT_DIR/chest_<look>.png (closed). With `layers` it writes
chestRed, chestOpen (cropped composites) and chestBody, chestLid, chestLidOpen, chestCoins (one shared canvas:
body under lid is the closed chest, lidOpen under body under coins is the open one).

Blender gives flat tones, contact shadows and a part-ID pass; lines, gloss strokes and the single outline are
painted on top in numpy.
"""
import math
import os
import sys

import bpy
import numpy as np
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
args = sys.argv[sys.argv.index('--') + 1:]
OUT, LOOK, LAYERS = args[0], args[1], 'layers' in args
from render_art import gear_points, linear, link, mesh, place, prism  # noqa: E402

TURN, PITCH = 34, 25
SIZE = 2048  # render size; saved at half
NAVY = np.array((19, 22, 51), np.float32) / 255

# deep, shadow, base, light (Docs/Art/ART-STYLE.md, the car's colours)
TONES = {
    'red': ('6E0C24', 'BE0A0E', 'EC1C14', 'FF6A4C'),
    'blue': ('132C78', '0560C0', '0A88E8', '3CC6FF'),
    'cap': ('17388C', '0A70CE', '16A2F6', '74DCFF'),
    'yellow': ('8A4A08', 'E08C00', 'FFC30A', 'FFEE5A'),
    'orange': ('7A2408', 'D44E00', 'FF8210', 'FFB840'),
    'dark': ('06061A', '101230', '1C1E44', '2E3264'),
    'glow': ('8A4A08', 'C87400', 'F2A50A', 'FFD23A'),
}

# hx, hy: half size; h: seam height; lid: dome height; taper: bottom / top width; bevel: roundness factor
LOOKS = {
    'classic': dict(hx=1.16, hy=0.96, h=1.22, lid=0.92, taper=1.0, bevel=1.0, lock=1.0),
    'puffy': dict(hx=1.18, hy=0.98, h=1.06, lid=1.08, taper=0.9, bevel=1.45, lock=1.16),
    'studio': dict(hx=1.16, hy=0.96, h=1.22, lid=0.92, taper=1.0, bevel=1.0, lock=1.0),
}
L = LOOKS[LOOK]
HX, HY, H, LH, BV = L['hx'], L['hy'], L['h'], L['lid'], L['bevel']
STUDIO = LOOK == 'studio'
MATS = {}


def material(name):
    """Flat-painted shader: tone from a fixed light and the height on the part, AO in the joints, edge glints."""
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    tones = TONES[name]

    def node(kind, **props):
        n = nt.nodes.new(kind)
        for k, v in props.items():
            setattr(n, k, v)
        return n

    def math_(op, a, b=None, clamp=False):
        n = node('ShaderNodeMath', operation=op, use_clamp=clamp)
        for i, v in enumerate((a, b)):
            if v is None:
                continue
            if isinstance(v, (int, float)):
                n.inputs[i].default_value = v
            else:
                nt.links.new(v, n.inputs[i])
        return n.outputs[0]

    def mix(fac, a, b):
        n = node('ShaderNodeMix', data_type='RGBA')
        for socket, v in ((n.inputs[0], fac), (n.inputs[6], a), (n.inputs[7], b)):
            if isinstance(v, (int, float, tuple)):
                socket.default_value = v
            else:
                nt.links.new(v, socket)
        return n.outputs[2]

    out = nt.nodes['Material Output']
    if STUDIO:  # physical gloss, lit by real lamps
        b = nt.nodes['Principled BSDF']
        b.inputs['Base Color'].default_value = linear(tones[2])
        b.inputs['Roughness'].default_value = 0.22
        b.inputs['Coat Weight'].default_value = 0.5
        b.inputs['Emission Color'].default_value = linear(tones[1])
        b.inputs['Emission Strength'].default_value = 1.2 if name == 'glow' else 0.12
        MATS[name] = m
        return m

    geo = node('ShaderNodeNewGeometry')

    def dot(v):
        n = node('ShaderNodeVectorMath', operation='DOT_PRODUCT')
        nt.links.new(geo.outputs['Normal'], n.inputs[0])
        n.inputs[1].default_value = Vector(v).normalized()
        return n.outputs['Value']

    gen = node('ShaderNodeSeparateXYZ')
    nt.links.new(node('ShaderNodeTexCoord').outputs['Generated'], gen.inputs[0])
    tone = math_('ADD', dot((0.05, -0.55, 0.83)), math_('MULTIPLY', math_('SUBTRACT', gen.outputs['Z'], 0.55), 0.52))
    tone = math_('ADD', tone, math_('MULTIPLY', math_('SUBTRACT', 0.5, gen.outputs['X']), 0.14))
    ramp = node('ShaderNodeValToRGB')
    stops = ramp.color_ramp.elements
    stops[0].position, stops[0].color = 0.08, linear(tones[0])
    stops[1].position, stops[1].color = 0.34, linear(tones[1])
    for pos, c in ((0.62, tones[2]), (0.94, tones[3])):
        stops.new(pos).color = linear(c)
    nt.links.new(math_('DIVIDE', math_('ADD', tone, 0.45), 1.5, True), ramp.inputs[0])
    color = ramp.outputs['Color']

    if name != 'glow':
        ao = node('ShaderNodeAmbientOcclusion', samples=8)
        ao.inputs['Distance'].default_value = 0.24
        color = mix(math_('POWER', ao.outputs['AO'], 1.5), linear(tones[0]), color)

        def step(value, lo, hi, k):
            return math_('MULTIPLY', math_('DIVIDE', math_('SUBTRACT', value, lo), hi - lo, True), k)

        front = (math.sin(math.radians(TURN)), -math.cos(math.radians(TURN)), 0)
        top_edge = (front[0], front[1], 1.0)
        left = (-math.cos(math.radians(TURN)), -math.sin(math.radians(TURN)), 0)
        side_edge = (front[0] + left[0], front[1] + left[1], 0.15)
        white = linear('FFF4E0')
        color = mix(step(dot(top_edge), 0.972, 0.999, 0.42), color, white)
        color = mix(step(dot(side_edge), 0.965, 0.998, 0.45), color, linear(tones[3]))

    em = node('ShaderNodeEmission')
    nt.links.new(color, em.inputs['Color'])
    nt.links.new(em.outputs[0], out.inputs['Surface'])
    MATS[name] = m
    return m


# ------------------------------------------------------------------ geometry
def box(size, mat, loc, bevel=0.08, name='box', rot=(0, 0, 0), taper=False):
    x, y, z = (v / 2 for v in size)
    verts = [Vector((i * x, j * y, k * z)) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]
    faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    if taper:  # narrow towards the floor: shift by the world height of each vertex
        for v in verts:
            k = L['taper'] + (1 - L['taper']) * max(0.0, min(1.0, (loc[2] + v.z) / H))
            v.x = (v.x + loc[0]) * k - loc[0]
            v.y = (v.y + loc[1]) * k - loc[1]
    o = mesh(name, verts, faces, material(mat), bevel=min(bevel * BV, min(size) * 0.46), segments=6)
    return place(o, loc, rot)


def lathe(profile, mat, loc, rot=(0, 0, 0), steps=48, name='lathe'):
    """profile: (radius, z) from bottom to top."""
    verts, faces = [], []
    for r, z in profile:
        verts += [(r * math.cos(2 * math.pi * i / steps), r * math.sin(2 * math.pi * i / steps), z) for i in range(steps)]
    for j in range(len(profile) - 1):
        a, b = j * steps, (j + 1) * steps
        faces += [(a + i, a + (i + 1) % steps, b + (i + 1) % steps, b + i) for i in range(steps)]
    faces.append(tuple(range(steps - 1, -1, -1)))
    faces.append(tuple(range((len(profile) - 1) * steps, len(profile) * steps)))
    return place(mesh(name, verts, faces, material(mat), smooth=True), loc, rot)


def bolt_head(mat, loc, facing, r=0.11):
    """A domed bolt with a flange, pointing along `facing` ('-y', '-x', '+x', '+z')."""
    profile = [(r * 1.08, 0.0), (r * 1.08, r * 0.2), (r * 0.9, r * 0.45)]
    profile += [(r * 0.9 * math.cos(a), r * 0.45 + r * 0.55 * math.sin(a)) for a in (0.35, 0.7, 1.05, 1.35, 1.5)]
    rot = {'-y': (90, 0, 0), '-x': (0, -90, 0), '+x': (0, 90, 0), '+z': (0, 0, 0)}[facing]
    return lathe(profile, mat, loc, rot, 32, 'bolt')


def superellipse(a, ry, height):
    """A chunky arch: depth, height at angle a (0 back edge, pi front edge)."""
    c, s = math.cos(a), math.sin(a)
    return (ry * math.copysign(abs(c) ** 0.8, c), height * abs(s) ** 0.8)


def arch(ry, height, inner=0.0, n=48):
    """Half arch in (depth, height) standing on the seam; with `inner` a band of that thickness."""
    pts = [(ry, 0.0)] + [(x, 0.09 + z) for x, z in (superellipse(math.pi * i / n, ry, height - 0.09) for i in range(n + 1))]
    pts.append((-ry, 0.0))
    if inner:
        pts += list(reversed(arch(ry - inner, height - inner, 0.0, n)))
    return pts


def extrude_x(points, x0, x1, mat, bevel=0.08, name='arch', band=False):
    """(depth, height) outline extruded along X; depth is measured from the chest's middle."""
    if band:  # caps built as quads: a concave n-gon cap tessellates across the arch
        half = len(points) // 2
        pts = points[:half] + points[half:][::-1]  # outer, then inner in the same direction
        w, n = (x1 - x0) / 2, len(pts)
        verts = [(p, -w, q) for p, q in pts] + [(p, w, q) for p, q in pts]
        faces = []
        for i in range(half - 1):
            o, q = i, half + i
            for d in (0, n):
                faces.append((o + d, o + 1 + d, q + 1 + d, q + d))
            for k in (o, q):
                faces.append((k, k + 1, k + 1 + n, k + n))
        for o in (0, half - 1):  # the two feet on the seam
            faces.append((o, o + half, o + half + n, o + n))
        o = mesh(name, verts, faces, material(mat), bevel=bevel, segments=6)
    else:
        o = prism(points, x1 - x0, material(mat), bevel=bevel)
        o.modifiers['bevel'].segments = 6
        o.name = name
    return place(o, ((x0 + x1) / 2, 0, 0), (0, 0, 90))


def badge(points, depth, mat, loc, rot=(0, 0, 0), bevel=0.05, name='badge'):
    o = prism(points, depth, material(mat), bevel=bevel)
    o.modifiers['bevel'].segments = 5
    o.name = name
    return place(o, loc, rot)


def body():
    before = set(bpy.context.scene.collection.all_objects)
    inset = 0.14
    box((2 * HX - inset * 2, 2 * HY - inset * 2, H - 0.16), 'red', (0, 0, H / 2), 0.1, 'panel', taper=True)
    # embossed inner plates, like the car's tailgate
    k = (1 + L['taper']) / 2
    box((2 * HX - 1.05, 0.1, H - 0.66), 'red', (0, -(HY - inset) * k, H / 2), 0.07, 'emboss')
    box((0.1, 2 * HY - 1.0, H - 0.66), 'red', (-(HX - inset) * k, 0, H / 2), 0.07, 'emboss')
    for z, t, name in ((0.17, 0.26, 'rim_low'), (H - 0.11, 0.2, 'rim_top')):
        for y in (-HY + 0.13, HY - 0.13):
            box((2 * HX - 0.34, 0.2, t), 'blue', (0, y, z), 0.08, name, taper=True)
        for x in (-HX + 0.13, HX - 0.13):
            box((0.2, 2 * HY - 0.34, t), 'blue', (x, 0, z), 0.08, name, taper=True)
    for x in (-HX + 0.18, HX - 0.18):
        for y in (-HY + 0.18, HY - 0.18):
            sx, sy = math.copysign(1, x), math.copysign(1, y)
            box((0.34, 0.34, H - 0.06), 'blue', (x, y, H / 2 - 0.01), 0.11, 'post', taper=True)
            box((0.52, 0.52, 0.42), 'cap', (x + 0.02 * sx, y + 0.02 * sy, 0.2), 0.13, 'foot', taper=True)
            box((0.45, 0.45, 0.27), 'cap', (x + 0.0 * sx, y + 0.0 * sy, H - 0.135), 0.09, 'corner', taper=True)
    low = L['taper'] + (1 - L['taper']) * 0.18
    for x in (-HX + 0.2, HX - 0.2):
        bolt_head('yellow', (x * low, -(HY + 0.09) * low, 0.21), '-y')
    for y in (-HY + 0.2, HY - 0.2):
        bolt_head('yellow', (-(HX + 0.09) * low, y * low, 0.21), '-x')
    # round medallion on the side panel
    x = -(HX - inset) * k - 0.08
    lathe([(0.26, 0.0), (0.26, 0.06), (0.21, 0.1)], 'yellow', (x, 0, H / 2), (0, -90, 0), name='medallion')
    lathe([(0.15, 0.0), (0.15, 0.03), (0.12, 0.05)], 'orange', (x - 0.09, 0, H / 2), (0, -90, 0), name='medal_well')
    bolt_head('yellow', (x - 0.12, 0, H / 2), '-x', 0.08)
    # dark mouth of the box, seen when the lid is off
    box((2 * HX - 0.5, 2 * HY - 0.5, 0.06), 'dark', (0, 0, H - 0.07), 0.02, 'mouth')
    return [o for o in bpy.context.scene.collection.all_objects if o not in before]


def lock_shape(s):
    return [(x * s, z * s) for x, z in ((-0.27, 0.44), (0.27, 0.44), (0.45, 0.27), (0.45, -0.2), (0.22, -0.42),
                                        (0.0, -0.52), (-0.22, -0.42), (-0.45, -0.2), (-0.45, 0.27))]


def lid():
    """Lid parts standing on z = 0 (the seam), centred on the chest."""
    before = set(bpy.context.scene.collection.all_objects)
    extrude_x(arch(HY - 0.08, LH - 0.06), -HX + 0.14, HX - 0.14, 'red', 0.1, 'lid_panel')
    for x0, x1 in ((-HX - 0.02, -HX + 0.4), (HX - 0.4, HX + 0.02)):
        extrude_x(arch(HY + 0.03, LH + 0.05, 0.27), x0, x1, 'blue', 0.09, 'lid_band', band=True)
    for y in (-HY + 0.11, HY - 0.11):
        box((2 * HX - 0.66, 0.22, 0.23), 'blue', (0, y, 0.115), 0.08, 'lid_rim')
    for x in (-HX + 0.19, HX - 0.19):
        # bolts sit on the band's middle line: one low in front, one near the crown
        for a in (math.radians(154), math.radians(114)):
            d, z = superellipse(a, HY + 0.03, LH - 0.04)
            normal = Vector((0, d / (HY * HY), z / (LH * LH))).normalized()
            o = bolt_head('yellow', (x, d + normal.y * 0.005, 0.09 + z + normal.z * 0.005), '+z')
            o.rotation_euler = Vector((0, 0, 1)).rotation_difference(normal).to_euler()
        box((0.5, 0.14, 0.25), 'cap', (x, -HY - 0.02, 0.125), 0.07, 'lid_corner')
    # shield on the lid's end, inside the arc
    shield = [(-0.22, 0.2), (0.22, 0.2), (0.22, -0.04), (0.0, -0.23), (-0.22, -0.04)]
    badge(shield, 0.1, 'orange', (-HX + 0.13, 0, LH * 0.44), (0, 0, -90), 0.04, 'shield')
    badge([(x * 0.55, z * 0.55) for x, z in shield], 0.06, 'yellow', (-HX + 0.07, 0, LH * 0.44), (0, 0, -90), 0.02, 'shield_in')
    # the lock: one big plate hanging over the seam, the gear set inside it
    s, y, z = L['lock'], -HY - 0.02, 0.1
    badge(lock_shape(s), 0.3, 'yellow', (0, y, z), bevel=0.085, name='lock')
    badge([(a, b - 0.005 * s) for a, b in lock_shape(0.76 * s)], 0.1, 'orange', (0, y - 0.14, z), bevel=0.035, name='lock_well')
    gz = z - 0.02 * s
    badge(gear_points(0.27 * s, 0.205 * s, 8), 0.09, 'yellow', (0, y - 0.21, gz), bevel=0.022, name='lock_gear')
    lathe([(0.12 * s, 0.0), (0.11 * s, 0.025), (0.1 * s, 0.03)], 'orange', (0, y - 0.255, gz), (90, 0, 0), name='lock_hub')
    keyhole = [(0.047 * math.cos(a) * s, (0.032 + 0.047 * math.sin(a)) * s) for a in (math.radians(v) for v in range(-60, 241, 20))]
    keyhole += [(-0.038 * s, -0.082 * s), (0.038 * s, -0.082 * s)]
    badge(keyhole, 0.012, 'dark', (0, y - 0.29, gz), bevel=0.003, name='keyhole')
    # underside, seen when open
    box((2 * HX - 0.45, 2 * HY - 0.4, 0.07), 'blue', (0, 0, 0.0), 0.03, 'under_rim')
    box((2 * HX - 0.75, 2 * HY - 0.68, 0.07), 'red', (0, 0, -0.03), 0.03, 'under_panel')
    lathe([(0.42, 0.0), (0.42, 0.04), (0.38, 0.06)], 'yellow', (0, 0, -0.06), (180, 0, 0), name='under_ring')
    lathe([(0.3, 0.0), (0.3, 0.02), (0.27, 0.03)], 'orange', (0, 0, -0.115), (180, 0, 0), name='under_well')
    badge(gear_points(0.23, 0.17, 8), 0.04, 'yellow', (0, 0, -0.155), (90, 0, 0), 0.012, 'under_gear')
    return [o for o in bpy.context.scene.collection.all_objects if o not in before]


def coins():
    before = set(bpy.context.scene.collection.all_objects)
    box((2 * HX - 0.62, 2 * HY - 0.62, 0.04), 'glow', (0, 0, H - 0.05), 0.015, 'gold_floor')  # below the rim
    spots = ((-0.55, 0.3, 0.22, -20, -25), (0.12, 0.4, 0.34, -30, 6), (0.66, 0.26, 0.2, -18, 28),
             (-0.68, -0.18, 0.08, -38, -12), (-0.2, 0.02, 0.26, -30, -4), (0.36, -0.08, 0.18, -40, 16),
             (-0.1, -0.38, 0.07, -55, -18), (-0.46, -0.44, 0.02, -62, 8), (0.28, -0.46, 0.03, -60, -8),
             (-0.72, 0.42, 0.1, -25, -30), (0.76, 0.12, 0.14, -35, 34), (-0.28, 0.5, 0.3, -20, 14), (0.55, -0.52, -0.02, -68, 18))
    for i, (x, y, z, tilt, roll) in enumerate(spots):
        root = bpy.data.objects.new('coin_root', None)
        bpy.context.collection.objects.link(root)
        parts = [lathe([(0.31, -0.06), (0.33, -0.03), (0.33, 0.04), (0.3, 0.07)], 'yellow', (0, 0, 0), name='coin'),
                 lathe([(0.23, 0.0), (0.22, 0.02)], 'orange', (0, 0, 0.065), name='coin_face'),
                 badge(gear_points(0.14, 0.105, 8), 0.03, 'yellow', (0, 0, 0.09), (-90, 0, 0), 0.008, 'coin_gear')]
        for p in parts:
            p.parent = root
        root.location, root.rotation_euler = (x, y, H + z), (math.radians(tilt + 90), math.radians(roll), 0)
    return [o for o in bpy.context.scene.collection.all_objects if o not in before and o.type == 'MESH']


# ------------------------------------------------------------------ scene
def setup():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    turn = bpy.data.objects.new('turn', None)
    scene.collection.objects.link(turn)
    turn.rotation_euler = (0, 0, math.radians(TURN))

    groups = {'body': body(), 'coins': coins()}
    for name, seam in (('lid', (0, 0, H)), ('lidOpen', (0, HY, H))):
        parts = lid()
        hinge = bpy.data.objects.new(name, None)
        scene.collection.objects.link(hinge)
        for o in parts:
            o.parent = hinge
            if name == 'lidOpen':
                o.location = Vector(o.location) + Vector((0, -HY, 0))
        hinge.location = seam
        if name == 'lidOpen':
            hinge.rotation_euler = (math.radians(-100), 0, 0)
        hinge.parent = turn
        groups[name] = parts
    for o in list(scene.collection.all_objects):
        if o is not turn and o.parent is None:
            o.parent = turn

    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = 'ORTHO'
    p = math.radians(PITCH)
    cam.rotation_euler = (math.radians(90) - p, 0, 0)
    cam.location = (0, -30 * math.cos(p), 30 * math.sin(p))
    bpy.context.view_layer.update()
    view = cam.matrix_world.inverted()
    deps = bpy.context.evaluated_depsgraph_get()
    used = groups['body'] + groups['lid'] + (groups['lidOpen'] + groups['coins'] if LAYERS else [])
    pts = [view @ (e.matrix_world @ Vector(c)) for e in (o.evaluated_get(deps) for o in used) for c in e.bound_box]
    xs, ys = [v.x for v in pts], [v.y for v in pts]
    cam.location += cam.matrix_world.to_3x3() @ Vector(((max(xs) + min(xs)) / 2, (max(ys) + min(ys)) / 2, 0))
    cam.data.ortho_scale = max(max(xs) - min(xs), max(ys) - min(ys)) * 1.1
    bpy.context.view_layer.update()

    scene.render.engine = 'CYCLES'
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.render.film_transparent = True
    scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    try:
        prefs = bpy.context.preferences.addons['cycles'].preferences
        prefs.compute_device_type = 'METAL'
        prefs.get_devices()
        for d in prefs.devices:
            d.use = d.type != 'CPU'
        scene.cycles.device = 'GPU'
    except (TypeError, KeyError):
        pass  # no Metal: CPU is only slower
    world = bpy.data.worlds.new('w')
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes['Background']
    bg.inputs['Color'].default_value = (0.55, 0.62, 0.9, 1)
    bg.inputs['Strength'].default_value = 0.55 if STUDIO else 0.0
    if STUDIO:
        for energy, color, rot in ((2.6, (1.0, 0.95, 0.88), (44, -22, 0)), (0.5, (0.7, 0.8, 1.0), (70, 60, 0)),
                                   (3.0, (0.5, 0.72, 1.0), (-55, 30, 0))):
            light = bpy.data.lights.new('sun', 'SUN')
            light.energy, light.color, light.angle = energy, color, math.radians(14)
            o = bpy.data.objects.new('sun', light)
            scene.collection.objects.link(o)
            o.rotation_euler = [math.radians(v) for v in rot]
    return scene, cam, groups


def pixels(path):
    im = bpy.data.images.load(path)
    w, h = im.size
    px = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(px)
    bpy.data.images.remove(im)
    return px.reshape(h, w, 4)  # row 0 is the bottom, like camera coordinates


def render_pass(scene, groups, visible, holdout=()):
    """Colour and part-id images of the `visible` groups; `holdout` groups only hide what is behind them."""
    for name, objs in groups.items():
        for o in objs:
            o.hide_render = name not in visible and name not in holdout
            o.is_holdout = name in holdout
    objs = [o for name in visible for o in groups[name]]
    tmp = os.path.join(bpy.app.tempdir, 'pass.png')
    scene.render.filepath = tmp
    scene.cycles.samples, scene.cycles.filter_width = (64 if STUDIO else 12), 1.2
    scene.cycles.use_denoising = STUDIO
    scene.render.dither_intensity = 1.0
    bpy.ops.render.render(write_still=True)
    color = pixels(tmp)

    saved = [(o, o.data.materials[0]) for o in objs]
    ids = {}
    for i, o in enumerate(objs):
        m = bpy.data.materials.new('id')
        m.use_nodes = True
        em = m.node_tree.nodes.new('ShaderNodeEmission')
        code = f'{(i + 1) * 37 % 256:02X}{(i + 1) * 91 % 256:02X}{(i + 1) // 8 % 256 * 16 % 256:02X}'
        em.inputs['Color'].default_value = linear(code)
        m.node_tree.links.new(em.outputs[0], m.node_tree.nodes['Material Output'].inputs['Surface'])
        o.data.materials[0] = m
        ids[o] = i + 1
    scene.cycles.samples, scene.cycles.filter_width = 1, 0.01
    scene.cycles.use_denoising = False
    scene.render.dither_intensity = 0.0
    bpy.ops.render.render(write_still=True)
    raw = np.round(pixels(tmp) * 255).astype(np.int32)
    idmap = np.zeros(raw.shape[:2], np.int32)
    for o, i in ids.items():
        want = np.array((int((i) * 37 % 256), int(i * 91 % 256), i // 8 % 256 * 16 % 256))
        idmap[(np.abs(raw[..., :3] - want).max(-1) <= 2) & (raw[..., 3] > 127)] = i
    for o, m in saved:
        o.data.materials[0] = m
    return color, idmap, ids


# ------------------------------------------------------------------ paint over
def grow(a, r):
    """Dilation by about r pixels (octagon)."""
    out = a.copy()
    for i in range(r):
        steps = ((1, 0), (-1, 0), (0, 1), (0, -1)) if i % 2 == 0 else ((1, 1), (-1, -1), (1, -1), (-1, 1))
        src = out.copy()
        for s in steps:
            out = np.maximum(out, np.roll(src, s, (0, 1)))
    return out


def inner_lines(color, idmap):
    """A thin darker line wherever two parts meet, in the colour of the part, as on the car."""
    edge = np.zeros(idmap.shape, np.float32)
    for shift in ((0, 1), (1, 0)):
        other = np.roll(idmap, shift, (0, 1))
        edge[(idmap != other) & (idmap > 0) & (other > 0)] = 1.0
    edge = grow(edge, 2) * (idmap > 0)
    edge = (edge + np.roll(edge, 1, 0) + np.roll(edge, -1, 0) + np.roll(edge, 1, 1) + np.roll(edge, -1, 1)) / 5
    a = (edge * 0.82)[..., None]
    color[..., :3] = color[..., :3] * (1 - a) + (color[..., :3] * 0.3 + NAVY * 0.3) * a


class Painter:
    """Soft gloss strokes drawn at 3D points of one part, clipped to that part."""

    def __init__(self, scene, cam, color, idmap, ids):
        self.scene, self.cam, self.color, self.idmap, self.ids = scene, cam, color, idmap, ids

    def at(self, o, p):
        v = world_to_camera_view(self.scene, self.cam, o.matrix_world @ Vector(p))
        return np.array((v.x * SIZE, v.y * SIZE), np.float32)

    def stroke(self, o, points, width, alpha, tint=(1.0, 0.97, 0.92), soft=0.35):
        """points are local to the part; width in pixels, thinner at both ends."""
        pts = [self.at(o, p) for p in points]
        lo = np.maximum(np.min(pts, 0) - width * 2, 0).astype(int)
        hi = np.minimum(np.max(pts, 0) + width * 2 + 1, SIZE).astype(int)
        yy, xx = np.mgrid[lo[1]:hi[1], lo[0]:hi[0]].astype(np.float32)
        cover = np.zeros(xx.shape, np.float32)
        lengths = [np.linalg.norm(b - a) for a, b in zip(pts, pts[1:])] or [0]
        total, done = sum(lengths) or 1, 0.0
        for (a, b), length in zip(zip(pts, pts[1:] or pts), lengths):
            d = b - a
            t = np.clip(((xx - a[0]) * d[0] + (yy - a[1]) * d[1]) / max(float(d @ d), 1e-6), 0, 1)
            dist = np.hypot(xx - a[0] - t * d[0], yy - a[1] - t * d[1])
            u = (done + t * length) / total
            w = width / 2 * (0.3 + 0.7 * np.sin(np.pi * np.clip(u * 0.86 + 0.07, 0, 1)))
            cover = np.maximum(cover, np.clip((w - dist) / max(width * soft / 2, 1.0), 0, 1))
            done += length
        cover *= (self.idmap[lo[1]:hi[1], lo[0]:hi[0]] == self.ids.get(o, -1)) * alpha
        region = self.color[lo[1]:hi[1], lo[0]:hi[0], :3]
        region += (np.array(tint, np.float32) - region) * cover[..., None]


def paint_body(painter, objs):
    by = {}
    for o in objs:
        by.setdefault(o.name.split('.')[0], []).append(o)
    front_emboss = by['emboss'][0]
    hw = (2 * HX - 1.05) / 2
    hh = (H - 0.66) / 2
    for x0, w, a in ((-hw * 0.72, 60, 0.2), (-hw * 0.46, 24, 0.2)):  # glass sheen on the front plate
        painter.stroke(front_emboss, [(x0 - 0.02, -0.05, -hh * 0.8), (x0 + 0.24, -0.05, hh * 0.8)], w, a, soft=0.1)
    for o in by['post']:
        painter.stroke(o, [(-0.07, -0.17, H * 0.22), (-0.07, -0.17, -H * 0.12)], 20, 0.75)
    for o in by['foot'] + by['corner']:
        z = 0.12 if o.name.startswith('foot') else 0.07
        painter.stroke(o, [(-0.15, -0.26 if z > 0.1 else -0.225, z), (0.04, -0.26 if z > 0.1 else -0.225, z)], 17, 0.85)
    for o in by['bolt']:
        painter.stroke(o, [(-0.035, 0.035, 0.11), (-0.02, 0.045, 0.11)], 21, 0.95)


def paint_lid(painter, objs):
    by = {}
    for o in objs:
        by.setdefault(o.name.split('.')[0], []).append(o)

    def on_arch(o, x, ry, height, degrees):
        """Local prism coords (depth = -local x after the 90 degree turn, up = local z)."""
        pts = []
        for d in degrees:
            depth, z = superellipse(math.radians(d), ry, height - 0.09)
            pts.append((depth, -x, z + 0.09))
        return pts

    panel = by['lid_panel'][0]
    centre = (-HX + 0.14 + HX - 0.14) / 2
    w = HX - 0.42 - centre
    painter.stroke(panel, [on_arch(panel, x, HY - 0.08, LH - 0.06, (128,))[0] for x in (-w * 0.95, -w * 0.3, w * 0.3)], 44, 0.32, soft=0.95)
    painter.stroke(panel, [on_arch(panel, x, HY - 0.08, LH - 0.06, (126,))[0] for x in (-w * 0.9, -w * 0.45, -w * 0.05)], 22, 0.9)
    painter.stroke(panel, [on_arch(panel, x, HY - 0.08, LH - 0.06, (126,))[0] for x in (w * 0.16, w * 0.24)], 22, 0.9)
    for o in by['lid_band']:
        painter.stroke(o, on_arch(o, -0.13, HY + 0.02, LH + 0.04, (148, 136, 124, 112, 100)), 22, 0.8)
    for o in by['lock']:
        s = L['lock']
        painter.stroke(o, [(-0.39 * s, -0.16, -0.13 * s), (-0.39 * s, -0.16, 0.22 * s), (-0.24 * s, -0.16, 0.37 * s)], 25, 0.9)
    for o in by['bolt']:
        painter.stroke(o, [(-0.035, 0.035, 0.11), (-0.02, 0.045, 0.11)], 21, 0.95)
    inside = by['under_panel'][0]  # sheen across the open lid
    hw, hd = (2 * HX - 0.75) / 2, (2 * HY - 0.68) / 2
    for x0, w, a in ((-hw * 0.78, 64, 0.2), (-hw * 0.5, 26, 0.2)):
        painter.stroke(inside, [(x0, -hd * 0.82, -0.04), (x0 + 0.3, hd * 0.82, -0.04)], w, a, soft=0.1)


def over(top, bottom):
    ta, ba = top[..., 3:], bottom[..., 3:]
    a = ta + ba * (1 - ta)
    rgb = (top[..., :3] * ta + bottom[..., :3] * ba * (1 - ta)) / np.maximum(a, 1e-4)
    return np.concatenate([rgb, a], -1).astype(np.float32)


def flat(alpha, rgb):
    out = np.zeros(alpha.shape + (4,), np.float32)
    out[..., :3] = rgb
    out[..., 3] = alpha
    return out


def outline(layer, keep_out=None):
    """The thin navy line around a layer; `keep_out` drops it where it would double over another layer."""
    ring = grow(layer[..., 3], 15)
    if keep_out is not None:
        ring = ring * (1 - keep_out)
    return over(layer, flat(ring, NAVY))


def save(path, img, crop=None):
    if crop:
        y0, y1, x0, x1 = crop
        img = img[y0:y1, x0:x1]
    h, w = img.shape[0] // 2 * 2, img.shape[1] // 2 * 2
    img = img[:h, :w]
    pre = img[..., :3] * img[..., 3:]
    blocks = lambda a: a.reshape(h // 2, 2, w // 2, 2, -1).mean((1, 3))
    a = blocks(img[..., 3:])
    small = np.concatenate([blocks(pre) / np.maximum(a, 1e-4), a], -1).astype(np.float32)
    res = bpy.data.images.new('out', w // 2, h // 2, alpha=True)
    res.pixels.foreach_set(small.ravel())
    res.filepath_raw, res.file_format = path, 'PNG'
    res.save()
    print('saved', path, w // 2, h // 2, flush=True)


def bbox(*images, margin=10):
    mask = np.zeros(images[0].shape[:2], bool)
    for im in images:
        mask |= im[..., 3] > 0.02
    ys, xs = np.nonzero(mask)
    return (max(ys.min() - margin, 0), min(ys.max() + margin, mask.shape[0]),
            max(xs.min() - margin, 0), min(xs.max() + margin, mask.shape[1]))


def square_canvas(closed, layers):
    """One square for all layers: the closed chest is centred, 68% wide, 5% above the bottom, so that
    Figma (image in a square box) and the pedestal under it keep their places."""
    y0, _, x0, x1 = bbox(closed, margin=0)
    side = round((x1 - x0) / 0.68 / 2) * 2
    left, low = (x0 + x1) // 2 - side // 2 + side, y0 - round(0.05 * side) + side
    out = {}
    for name, img in layers.items():
        out[name] = np.pad(img, ((side, side), (side, side), (0, 0)))[low:low + side, left:left + side]
        assert (out[name][..., 3] > 0.02).sum() == (img[..., 3] > 0.02).sum(), f'{name} is cut by the canvas'
    return out


def main():
    scene, cam, groups = setup()

    def painted(name, paint, holdout=()):
        color, idmap, ids = render_pass(scene, groups, (name,), holdout)
        inner_lines(color, idmap)
        if paint:
            paint(Painter(scene, cam, color, idmap, ids), groups[name])
        return color

    body_img = painted('body', paint_body)
    lid_img = painted('lid', paint_lid)
    body_a, lid_a = body_img[..., 3], lid_img[..., 3]

    # the lid's own lower edge, so the seam stays drawn when the lid lifts
    rim = np.clip(lid_a - (1 - grow(1 - lid_a, 5)), 0, 1) * body_a
    lid_img[..., :3] += (NAVY - lid_img[..., :3]) * (rim * 0.85)[..., None]
    # contact shadow below the seam, carried by the lid layer
    cast = np.roll(lid_a, -30, 0)
    for _ in range(14):
        cast = (cast + np.roll(cast, 2, 0) + np.roll(cast, -2, 0) + np.roll(cast, 2, 1) + np.roll(cast, -2, 1)) / 5
    shade = flat(np.clip(cast, 0, 1) * body_a * (1 - lid_a) * 0.45, NAVY * 0.8)

    body_layer = outline(body_img)
    lid_layer = over(outline(lid_img, keep_out=body_a), shade)
    closed = over(lid_layer, body_layer)
    os.makedirs(OUT, exist_ok=True)
    if not LAYERS:
        save(os.path.join(OUT, f'chest_{LOOK}.png'), closed, bbox(closed))
        return

    open_layer = outline(painted('lidOpen', paint_lid))
    coin_img = painted('coins', None, holdout=('body',))
    coin_layer = outline(coin_img, keep_out=body_a)
    opened = over(coin_layer, over(body_layer, open_layer))
    layers = {'chestBody': body_layer, 'chestLid': lid_layer, 'chestLidOpen': open_layer, 'chestCoins': coin_layer}
    for name, img in square_canvas(closed, layers).items():
        save(os.path.join(OUT, f'{name}.png'), img)
    save(os.path.join(OUT, 'chestRed.png'), closed, bbox(closed))
    save(os.path.join(OUT, 'chestOpen.png'), opened, bbox(opened))


main()
