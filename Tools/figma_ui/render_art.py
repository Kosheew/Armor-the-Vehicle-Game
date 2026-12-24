"""Renders the ARMOR RUSH icons and crates as 3D models.

    blender --background --factory-startup --python Tools/figma_ui/render_art.py -- OUT_DIR [name ...]

Style (T-089): glossy toy plastic in the hero car's colours (Docs/Art/ART-STYLE.md), one camera and one
light for every item, a navy sticker outline added here (OUTLINE env: navy | none | white).
"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

args = sys.argv[sys.argv.index('--') + 1:]
OUT, ONLY = args[0], args[1:]


def linear(h):
    def f(v):
        v = int(v, 16) / 255
        return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    return (f(h[0:2]), f(h[2:4]), f(h[4:6]), 1.0)


MATS = {}


def mat(color, rough=0.34, metal=0.0, emit=0.0):
    key = (color, rough, metal, emit)
    if key not in MATS:
        m = bpy.data.materials.new(f'{color}_{len(MATS)}')
        m.use_nodes = True
        b = m.node_tree.nodes['Principled BSDF']
        b.inputs['Base Color'].default_value = linear(color)
        b.inputs['Roughness'].default_value = rough * 0.8
        b.inputs['Metallic'].default_value = metal * 0.6
        b.inputs['Coat Weight'].default_value = 0.6
        b.inputs['Coat Roughness'].default_value = 0.05
        b.inputs['Emission Color'].default_value = linear(color)
        b.inputs['Emission Strength'].default_value = emit
        MATS[key] = m
    return MATS[key]


STEEL, DARK, GOLD, WHITE = 'C9D6F0', '2E2C4A', 'FCC00B', 'FCF8E9'
RED, ORANGE, YELLOW, TEAL, BLUE, PURPLE, GREEN, PINK, OLIVE, BROWN, INK = \
    'E2130F', 'FF7A14', 'FCDF3F', '16C8C0', '0883E0', '9B4BFF', '3CC22B', 'F0489A', '7E9440', '9A5A2C', '131633'


def link(obj, material, bevel=0.0, smooth=False, segments=3):
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat(material) if isinstance(material, str) else material)
    if bevel:
        m = obj.modifiers.new('bevel', 'BEVEL')
        m.width, m.segments, m.limit_method = bevel, segments, 'ANGLE'
    if smooth or bevel:
        for p in obj.data.polygons:
            p.use_smooth = True
        if bevel:
            obj.modifiers.new('weighted', 'WEIGHTED_NORMAL')
    return obj


def mesh(name, verts, faces, material, **kw):
    data = bpy.data.meshes.new(name)
    data.from_pydata(verts, [], faces)
    data.update()
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(data)
    bm.free()
    return link(bpy.data.objects.new(name, data), material, **kw)


def place(obj, loc=(0, 0, 0), rot=(0, 0, 0)):
    obj.location = loc
    obj.rotation_euler = [math.radians(v) for v in rot]
    return obj


# x right, z up, -y towards the viewer.
def box(size, material, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.08):
    x, y, z = (v / 2 for v in size)
    verts = [(i * x, j * y, k * z) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]
    faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    return place(mesh('box', verts, faces, material, bevel=min(bevel, min(size) * 0.45)), loc, rot)


def prism(points, depth, material, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.05):
    """A flat outline in the XZ plane given depth along Y."""
    n = len(points)
    verts = [(x, -depth / 2, z) for x, z in points] + [(x, depth / 2, z) for x, z in points]
    faces = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    faces += [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
    return place(mesh('prism', verts, faces, material, bevel=bevel, segments=2), loc, rot)


def lathe(profile, material, steps=40, loc=(0, 0, 0), rot=(0, 0, 0), flat=False, bevel=0.0):
    """profile: (radius, z) pairs from bottom to top, spun around Z."""
    verts, faces = [], []
    for r, z in profile:
        verts += [(r * math.cos(2 * math.pi * i / steps), r * math.sin(2 * math.pi * i / steps), z) for i in range(steps)]
    for j in range(len(profile) - 1):
        a, b = j * steps, (j + 1) * steps
        faces += [(a + i, a + (i + 1) % steps, b + (i + 1) % steps, b + i) for i in range(steps)]
    faces.append(tuple(range(steps - 1, -1, -1)))
    faces.append(tuple(range((len(profile) - 1) * steps, len(profile) * steps)))
    return place(mesh('lathe', verts, faces, material, smooth=not flat, bevel=bevel), loc, rot)


def cyl(r, h, material, loc=(0, 0, 0), rot=(0, 0, 0), steps=40, bevel=0.05):
    return lathe([(r, -h / 2), (r, h / 2)], material, steps, loc, rot, flat=True, bevel=min(bevel, h * 0.4))


def ball(r, material, loc=(0, 0, 0), scale=(1, 1, 1)):
    profile = [(max(0.001, r * math.sin(math.pi * i / 16)), -r * math.cos(math.pi * i / 16)) for i in range(17)]
    o = lathe(profile, material, 32, loc)
    o.scale = scale
    return o


def torus(R, r, material, loc=(0, 0, 0), rot=(0, 0, 0), arc=1.0):
    n, k = 48, 14
    count = n if arc == 1.0 else int(n * arc) + 1
    verts, faces = [], []
    for i in range(count):
        a = 2 * math.pi * i / n
        for j in range(k):
            b = 2 * math.pi * j / k
            verts.append(((R + r * math.cos(b)) * math.cos(a), r * math.sin(b), (R + r * math.cos(b)) * math.sin(a)))
    for i in range(count if arc == 1.0 else count - 1):
        for j in range(k):
            a, b = i * k, ((i + 1) % count) * k
            faces.append((a + j, b + j, b + (j + 1) % k, a + (j + 1) % k))
    return place(mesh('torus', verts, faces, material, smooth=True), loc, rot)


def gear_points(R, r, teeth):
    pts = []
    for i in range(teeth):
        step = 2 * math.pi / teeth
        for off, k in ((0.0, R), (0.36, R), (0.52, r), (0.84, r)):
            a = i * step + off * step
            pts.append((k * math.cos(a), k * math.sin(a)))
    return pts


def star_points(R, r, n=5):
    return [((R if i % 2 == 0 else r) * math.cos(math.pi / 2 + i * math.pi / n),
             (R if i % 2 == 0 else r) * math.sin(math.pi / 2 + i * math.pi / n)) for i in range(n * 2)]


def text(body, size, material, loc, depth=0.08):
    curve = bpy.data.curves.new('t', 'FONT')
    curve.body, curve.size, curve.extrude, curve.align_x, curve.align_y = body, size, depth, 'CENTER', 'CENTER'
    curve.offset = size * 0.025
    obj = bpy.data.objects.new('t', curve)
    bpy.context.collection.objects.link(obj)
    curve.materials.append(mat(material))
    return place(obj, loc, (90, 0, 0))


def rivet(x, y, z, r=0.07, material=None):
    return ball(r, material or mat(WHITE, 0.25, 0.4), (x, y, z))


def shade(color, k):
    """Mixes a hex colour towards white (k > 0) or black (k < 0)."""
    target = 255 if k > 0 else 0
    return ''.join(f'{round(int(color[i:i + 2], 16) + (target - int(color[i:i + 2], 16)) * abs(k)):02X}' for i in (0, 2, 4))


def gem_shape(color, loc=(0, 0, 0), s=1.0, rot=(0, 0, 0)):
    """A brilliant cut: every facet gets its own tone, so the stone reads even at icon size."""
    sides = 8
    tones = [mat(shade(color, k), 0.07, 0.2, 0.16) for k in (0.0, 0.42, -0.32, 0.18, -0.14)]
    o = lathe([(0.01, -0.82), (0.74, 0.0), (0.74, 0.12), (0.46, 0.47), (0.01, 0.48)], tones[0], sides, loc, rot, flat=True)
    for m in tones[1:]:
        o.data.materials.append(m)
    for i, p in enumerate(o.data.polygons):
        row, col = divmod(i, sides)
        p.material_index = (2, 4, 0, 2, 3, 1, 4, 0)[(col + row * 3) % 8] if row < 3 else 1
    o.scale = (s, s, s)
    return o


# ------------------------------------------------------------------ crates
def crate(paint, trim, core, opened=False):
    """An armoured supply crate: painted body, ribbed lid, riveted corners, gear lock with a crystal."""
    body = mat(paint, 0.3)
    frame = mat(trim, 0.28, 0.35)
    box((2.5, 1.7, 1.15), body, (0, 0, 0.58), bevel=0.12)
    for x in (-0.62, 0.62):
        box((0.12, 1.76, 0.95), mat(paint, 0.55), (x, 0, 0.58), bevel=0.04)
    box((2.62, 1.82, 0.2), frame, (0, 0, 0.1), bevel=0.07)
    box((2.62, 1.82, 0.18), frame, (0, 0, 1.14), bevel=0.07)
    for x in (-1.21, 1.21):
        for y in (-0.81, 0.81):
            box((0.3, 0.28, 1.2), frame, (x, y, 0.6), bevel=0.07)
            for z in (0.12, 0.62, 1.12):
                rivet(x, y - 0.15 if y < 0 else y + 0.15, z)

    lid = [(-1.28, 0.0), (1.28, 0.0), (1.28, 0.34), (0.98, 0.68), (-0.98, 0.68), (-1.28, 0.34)]
    side = [(-0.9, 0.0), (0.9, 0.0), (0.9, 0.34), (0.6, 0.66), (-0.6, 0.66), (-0.9, 0.34)]

    def lid_part():
        parts = [prism(lid, 1.72, body, bevel=0.09)]
        for x in (-1.14, 0.0, 1.14):
            w = 0.34 if x else 0.2
            p = prism([(a, b * 1.06) for a, b in side], w, frame, (x * 0.99, 0, -0.005), (0, 0, 90), bevel=0.04)
            parts.append(p)
        parts.append(box((2.64, 1.86, 0.14), frame, (0, 0, 0.05), bevel=0.05))
        for x in (-1.14, 1.14):
            parts.append(rivet(x, -0.97, 0.2))
        return parts

    if opened:
        hinge = bpy.data.objects.new('hinge', None)
        bpy.context.collection.objects.link(hinge)
        for p in lid_part():
            p.parent = hinge
            p.location = Vector(p.location) + Vector((0, -0.86, 0))
        under = [box((2.34, 1.56, 0.08), mat(INK, 0.7), (0, 0, -0.04), bevel=0.03),
                 box((2.1, 1.32, 0.08), body, (0, 0, -0.07), bevel=0.04)]
        for x in (-0.62, 0.62):
            under.append(box((0.14, 1.32, 0.08), frame, (x, 0, -0.1), bevel=0.02))
        for x in (-0.9, 0.9):
            for y in (-0.5, 0.5):
                under.append(rivet(x, y, -0.12, 0.08))
        for p in under:
            p.parent = hinge
            p.location = Vector(p.location) + Vector((0, -0.86, 0))
        place(hinge, (0, 0.86, 1.24), (-112, 0, 0))
        box((2.2, 1.4, 0.1), mat(INK, 0.9), (0, 0, 1.2), bevel=0.02)
        coin = mat(GOLD, 0.22, 0.55)
        spots = [(-0.8, -0.3, 1.32), (-0.35, 0.1, 1.46), (0.15, -0.35, 1.42), (0.6, 0.05, 1.48), (0.85, -0.4, 1.3),
                 (-0.6, 0.35, 1.35), (0.2, 0.3, 1.55), (-0.05, -0.05, 1.62), (0.75, 0.42, 1.34), (-0.9, 0.05, 1.28)]
        for i, p in enumerate(spots):
            cyl(0.32, 0.1, coin, p, (18 * ((i % 3) - 1), 14 * ((i % 4) - 1.5), 0), 28, 0.03)
        lock_z = 0.8
    else:
        for p in lid_part():
            p.location = Vector(p.location) + Vector((0, 0, 1.23))
        lock_z = 1.12

    prism(gear_points(0.5, 0.39, 10), 0.18, mat(trim, 0.22, 0.5), (0, -0.95, lock_z), bevel=0.03)
    cyl(0.3, 0.1, mat(INK, 0.4), (0, -1.05, lock_z), (90, 0, 0))
    gem_shape(core, (0, -1.13, lock_z), 0.34, (90, 0, 0))


def pedestal():
    cyl(2.3, 0.28, mat(DARK, 0.4, 0.3), (0, 0, 0.14), steps=48, bevel=0.07)
    cyl(2.05, 0.34, mat(STEEL, 0.3, 0.45), (0, 0, 0.45), steps=48, bevel=0.08)
    for i in range(36):
        a = 2 * math.pi * i / 36
        box((0.19, 0.08, 0.3), mat(YELLOW if i % 2 else INK, 0.4),
            (2.06 * math.cos(a), 2.06 * math.sin(a), 0.45), (0, 0, math.degrees(a) + 90), bevel=0.02)
    cyl(1.82, 0.1, mat('56617F', 0.35, 0.3), (0, 0, 0.66), steps=48, bevel=0.03)
    torus(1.5, 0.045, mat(ORANGE, 0.3, 0.0, 1.2), (0, 0, 0.72), (90, 0, 0))
    for i in range(12):
        a = 2 * math.pi * i / 12
        rivet(1.7 * math.cos(a), 1.7 * math.sin(a), 0.72, 0.08)


def podium():
    for x, h, paint, number in ((-1.72, 1.15, '9FB2DA', '2'), (0, 1.75, GOLD, '1'), (1.72, 0.9, 'E8843C', '3')):
        box((1.64, 1.3, h), mat(paint, 0.3, 0.25), (x, 0, h / 2), bevel=0.12)
        box((1.74, 1.4, 0.12), mat('8795BC', 0.35, 0.35), (x, 0, h + 0.02), bevel=0.05)
        box((1.2, 0.09, h - 0.34), mat(shade(paint, -0.22), 0.4, 0.2), (x, -0.66, h / 2 + 0.03), bevel=0.04)
        for dx in (-0.68, 0.68):
            rivet(x + dx, -0.66, h - 0.18)
            rivet(x + dx, -0.66, 0.26)
        text(number, 0.86 if number == '1' else 0.62, WHITE, (x, -0.74, h * 0.5 + 0.03))
    box((5.3, 1.52, 0.24), mat(DARK, 0.4, 0.3), (0, 0, -0.1), bevel=0.06)
    for i in range(21):
        box((0.13, 0.05, 0.17), mat(YELLOW, 0.4), (-2.5 + i * 0.25, -0.77, -0.1), (0, 30, 0), bevel=0.015)


# ------------------------------------------------------------------ currencies and rewards
def gift(paint, band):
    """A supply parcel with a strap and a bow."""
    box((1.9, 1.5, 1.25), mat(paint, 0.3), (0, 0, 0.62), bevel=0.14)
    box((2.12, 1.7, 0.4), mat(paint, 0.24), (0, 0, 1.4), bevel=0.12)
    box((0.4, 1.74, 1.66), mat(band, 0.28, 0.2), (0, 0, 0.8), bevel=0.04)
    box((2.16, 0.4, 0.44), mat(band, 0.28, 0.2), (0, 0, 1.4), bevel=0.04)
    for s in (-1, 1):
        o = torus(0.34, 0.15, mat(band, 0.28, 0.2), (0.36 * s, -0.15, 1.9), (0, 32 * s, 0))
        o.scale = (1.15, 1.2, 0.8)
    ball(0.22, mat(band, 0.28, 0.2), (0, -0.2, 1.74))


def safe():
    paint = mat('3C86E8', 0.3, 0.25)
    for x in (-1.0, 1.0):
        for y in (-0.55, 0.55):
            cyl(0.24, 0.3, mat(DARK, 0.4, 0.4), (x, y, 0.12))
    box((2.8, 1.8, 2.5), paint, (0, 0, 1.5), bevel=0.3)
    box((2.2, 0.16, 1.9), mat(STEEL, 0.28, 0.55), (0, -0.92, 1.5), bevel=0.12)
    for x in (-0.9, 0.9):
        for z in (0.75, 2.25):
            rivet(x, -1.02, z, 0.1, mat(DARK, 0.3, 0.5))
    torus(0.52, 0.11, mat(GOLD, 0.22, 0.6), (0.12, -1.14, 1.5))
    for a in (0, 60, 120):
        box((1.04, 0.1, 0.12), mat(GOLD, 0.22, 0.6), (0.12, -1.12, 1.5), (0, a, 0), bevel=0.04)
    ball(0.2, mat(RED, 0.25), (0.12, -1.18, 1.5))
    box((0.16, 0.2, 0.8), mat(GOLD, 0.22, 0.6), (-0.75, -1.07, 1.5), bevel=0.07)
    box((1.3, 0.62, 0.14), mat(DARK, 0.4, 0.4), (0.34, 0, 2.78), bevel=0.05)
    coin = mat(GOLD, 0.22, 0.55)
    for i, (dx, dz) in enumerate(((0.0, 0.0), (0.06, 0.15), (-0.03, 0.3), (0.03, 0.45))):
        cyl(0.42, 0.13, coin, (-0.82 + dx, -0.1, 2.83 + dz), bevel=0.04)
    cyl(0.52, 0.15, coin, (0.34, 0, 3.12), (90, 0, 0), bevel=0.05)
    torus(0.39, 0.045, mat('FFE27A', 0.2, 0.5), (0.34, -0.1, 3.12))
    for o in gear_emblem(0.3, -0.12):
        o.location.x += 0.34
        o.location.z += 3.12


def bomb():
    ball(1.0, mat('3A3F6E', 0.18, 0.35), (0, 0, 1.0))
    cyl(0.34, 0.34, mat(STEEL, 0.3, 0.6), (0.45, -0.1, 1.92), (0, 28, 0))
    torus(0.34, 0.07, mat(BROWN, 0.6), (0.9, -0.1, 2.12), (0, 0, 0), 0.4)
    prism(star_points(0.34, 0.13, 7), 0.1, mat(YELLOW, 0.4, 0.0, 2.4), (0.62, -0.15, 2.55), bevel=0.02)
    torus(1.0, 0.075, mat(ORANGE, 0.3), (0, 0, 1.0), (90, 0, 0))
    for a in (-52, -18, 18, 52):
        rivet(math.sin(math.radians(a)), -math.cos(math.radians(a)), 1.0, 0.085)


def bolt():
    pts = [(0.28, 1.35), (-0.78, -0.12), (-0.12, -0.12), (-0.42, -1.38), (0.8, 0.28), (0.12, 0.28), (0.62, 1.35)]
    prism(pts, 0.5, mat(YELLOW, 0.2, 0.2, 0.15), bevel=0.11)


def bullets():
    for x, z, tilt in ((-0.72, 0.0, -9), (0.0, 0.22, 0), (0.72, 0.0, 9)):
        r = math.radians(tilt)
        for profile, m in (([(0.3, -0.95), (0.3, 0.3)], mat(GOLD, 0.24, 0.6)),
                           ([(0.28, 0.3), (0.27, 0.55), (0.19, 0.84), (0.07, 1.04), (0.01, 1.08)], mat(RED, 0.22, 0.2))):
            lathe(profile, m, 32, (x, 0, z), (0, tilt, 0))
        cyl(0.34, 0.14, mat(DARK, 0.3, 0.5), (x - 0.9 * math.sin(r), 0, z - 0.9 * math.cos(r)), (0, tilt, 0))


def crosshair():
    torus(0.95, 0.19, mat(RED, 0.25), (0, 0, 0))
    torus(0.42, 0.11, mat(WHITE, 0.3), (0, -0.04, 0))
    for a in (0, 90, 180, 270):
        r = math.radians(a)
        box((0.2, 0.3, 0.72), mat(STEEL, 0.3, 0.5), (1.12 * math.sin(r), -0.12, 1.12 * math.cos(r)), (0, a, 0), bevel=0.08)
    ball(0.17, mat(YELLOW, 0.25, 0.2, 0.3), (0, -0.18, 0))


def medkit():
    box((2.3, 1.0, 1.7), mat(RED, 0.28), (0, 0, 0.85), bevel=0.28)
    torus(0.45, 0.12, mat(STEEL, 0.3, 0.5), (0, 0, 1.76), (0, 0, 0), 0.5)
    box((0.34, 0.14, 1.0), mat(WHITE, 0.3), (0, -0.54, 0.85), bevel=0.05)
    box((1.0, 0.14, 0.34), mat(WHITE, 0.3), (0, -0.541, 0.85), bevel=0.05)


def wrench():
    m = mat(STEEL, 0.22, 0.65)
    prism(gear_points(1.05, 0.8, 9), 0.42, m, (0, 0, 0), bevel=0.08)
    cyl(0.4, 0.5, mat(ORANGE, 0.3), (0, 0, 0), (90, 0, 0))
    cyl(0.16, 0.56, mat(INK, 0.4), (0, 0, 0), (90, 0, 0))


def star():
    prism(star_points(1.2, 0.58), 0.46, mat(YELLOW, 0.2, 0.25, 0.1), bevel=0.14)


def zombie_skull():
    m = mat('A6E070', 0.4)
    ball(1.0, m, (0, 0, 1.15), (1.05, 0.9, 0.98))
    box((1.05, 0.8, 0.62), m, (0, -0.12, 0.34), bevel=0.22)
    for x in (-0.4, 0.4):
        ball(0.31, mat(INK, 0.5), (x, -0.76, 1.13), (1, 0.6, 1.05))
        ball(0.11, mat(YELLOW, 0.3, 0.0, 2.0), (x, -0.97, 1.13))
    prism([(-0.13, 0.0), (0.13, 0.0), (0.0, 0.2)], 0.2, mat(INK, 0.5), (0, -0.84, 0.66), bevel=0.02)
    for x in (-0.3, -0.1, 0.1, 0.3):
        box((0.15, 0.12, 0.22), mat(WHITE, 0.4), (x, -0.52, 0.27), bevel=0.04)
    stitch = mat('3F6B2A', 0.6)
    box((0.07, 0.12, 0.5), stitch, (0.36, -0.75, 1.72), (-34, 32, 0), bevel=0.02)
    for dz, dx in ((-0.13, -0.08), (0.03, 0.02), (0.19, 0.12)):
        box((0.24, 0.1, 0.055), stitch, (0.36 + dx, -0.75 + dz * 0.45, 1.72 + dz), (-34, 32, 0), bevel=0.015)


def lock():
    torus(0.52, 0.16, mat(STEEL, 0.22, 0.65), (0, 0, 1.45), (0, 0, 0), 0.5)
    for x in (-0.52, 0.52):
        cyl(0.16, 0.6, mat(STEEL, 0.22, 0.65), (x, 0, 1.2))
    box((1.7, 0.75, 1.25), mat(GOLD, 0.25, 0.45), (0, 0, 0.52), bevel=0.24)
    cyl(0.18, 0.12, mat(INK, 0.5), (0, -0.4, 0.64), (90, 0, 0))
    box((0.15, 0.12, 0.42), mat(INK, 0.5), (0, -0.4, 0.4), bevel=0.04)


def check():
    pts = [(-1.15, 0.12), (-0.68, 0.58), (-0.3, 0.2), (0.8, 1.28), (1.28, 0.8), (-0.3, -0.76)]
    prism(pts, 0.45, mat(GREEN, 0.24), bevel=0.12)


def calendar():
    box((2.3, 0.45, 2.1), mat(WHITE, 0.4), (0, 0, 1.05), bevel=0.2)
    box((2.38, 0.56, 0.62), mat(ORANGE, 0.3), (0, 0, 1.9), bevel=0.16)
    for x in (-0.62, 0.62):
        torus(0.24, 0.085, mat(STEEL, 0.25, 0.6), (x, -0.22, 2.24), (0, 0, 90))
    for i, x in enumerate((-0.68, 0.0, 0.68)):
        for j, z in enumerate((1.15, 0.52)):
            box((0.46, 0.12, 0.42), mat(RED if (i, j) == (2, 0) else 'AEBBD6', 0.4), (x, -0.25, z), bevel=0.08)


def tasks():
    box((2.1, 0.3, 2.6), mat(OLIVE, 0.4), (0, 0, 1.3), bevel=0.16)
    box((1.72, 0.12, 2.16), mat(WHITE, 0.5), (0, -0.19, 1.2), bevel=0.04)
    box((0.95, 0.3, 0.42), mat(STEEL, 0.25, 0.6), (0, -0.18, 2.5), bevel=0.12)
    for z in (1.85, 1.2, 0.55):
        prism([(-0.2, 0.02), (-0.1, 0.12), (-0.02, 0.04), (0.18, 0.24), (0.28, 0.14), (-0.02, -0.16)], 0.1,
              mat(GREEN, 0.3), (-0.5, -0.29, z - 0.03), bevel=0.02)
        box((0.7, 0.08, 0.17), mat('7C87A8', 0.4), (0.3, -0.28, z), bevel=0.04)


def shop():
    box((2.4, 1.1, 1.45), mat(STEEL, 0.35, 0.3), (0, 0, 0.72), bevel=0.1)
    box((0.62, 0.14, 0.95), mat(INK, 0.4), (-0.6, -0.55, 0.5), bevel=0.05)
    box((0.95, 0.14, 0.6), mat(TEAL, 0.15, 0.2, 0.2), (0.52, -0.55, 0.72), bevel=0.05)
    for i in range(6):
        x = -1.2 + i * 0.48
        m = mat(ORANGE if i % 2 == 0 else WHITE, 0.35)
        box((0.48, 0.95, 0.16), m, (x, -0.45, 1.78), (24, 0, 0), bevel=0.04)
        cyl(0.24, 0.13, m, (x, -0.9, 1.56), (90, 0, 0))
    box((2.62, 1.0, 0.3), mat(DARK, 0.4, 0.3), (0, 0.12, 2.06), bevel=0.09)


def road_map():
    for i, x in enumerate((-0.82, 0.0, 0.82)):
        box((0.84, 0.16, 2.1), mat('F4DFA8' if i % 2 == 0 else 'DDC07E', 0.6), (x, 0, 1.05), (0, 0, 16 if i % 2 == 0 else -16), bevel=0.05)
    for x, z in ((-0.9, 0.5), (-0.55, 0.75), (-0.2, 0.7), (0.12, 0.9), (0.3, 1.2)):
        ball(0.09, mat(DARK, 0.5), (x, -0.26, z))
    lathe([(0.01, -0.62), (0.33, 0.0), (0.42, 0.22), (0.3, 0.48), (0.01, 0.58)], mat(RED, 0.25), 32, (0.6, -0.5, 1.9))
    ball(0.15, mat(WHITE, 0.3), (0.6, -0.9, 2.12))


def trophy():
    g = mat(GOLD, 0.2, 0.65)
    box((1.5, 1.0, 0.42), mat(DARK, 0.35, 0.35), (0, 0, 0.2), bevel=0.1)
    lathe([(0.5, 0.4), (0.2, 0.62), (0.17, 1.0), (0.36, 1.12), (0.72, 1.4), (0.92, 1.9), (0.98, 2.45), (0.86, 2.47)], g, 40)
    torus(1.0, 0.09, g, (0, 0, 2.45), (90, 0, 0))
    for s in (-1, 1):
        torus(0.42, 0.11, g, (0.98 * s, 0, 1.95))
    prism(star_points(0.34, 0.16), 0.14, mat(WHITE, 0.3), (0, -0.93, 1.86), bevel=0.03)


def crown():
    g = mat(GOLD, 0.2, 0.65)
    pts = [(-1.25, 0.0), (1.25, 0.0), (1.42, 1.35), (0.66, 0.74), (0.0, 1.65), (-0.66, 0.74), (-1.42, 1.35)]
    prism(pts, 0.55, g, bevel=0.1)
    box((2.65, 0.72, 0.4), g, (0, 0, 0.1), bevel=0.12)
    for x, z, c in ((-1.42, 1.42, RED), (0, 1.74, TEAL), (1.42, 1.42, RED)):
        ball(0.2, mat(c, 0.15, 0.2, 0.2), (x, 0, z))
    gem_shape(PURPLE, (0, -0.42, 0.52), 0.3, (90, 0, 0))


def medal(number, paint):
    for s, c in ((-1, RED), (1, BLUE)):
        box((0.46, 0.16, 1.2), mat(c, 0.35), (0.38 * s, 0.1, 1.75), (0, -26 * s, 0), bevel=0.05)
    prism(gear_points(1.0, 0.88, 14), 0.32, mat(paint, 0.22, 0.6), (0, 0, 0.75), bevel=0.05)
    cyl(0.72, 0.14, mat(paint, 0.32, 0.35), (0, -0.2, 0.75), (90, 0, 0))
    text(number, 1.05, WHITE, (0, -0.3, 0.75))


def tv(blocked):
    box((2.4, 1.0, 1.8), mat(ORANGE if blocked else TEAL, 0.28), (0, 0, 0.95), bevel=0.3)
    box((1.8, 0.12, 1.28), mat(INK, 0.2, 0.3), (0, -0.52, 0.98), bevel=0.14)
    for s in (-1, 1):
        cyl(0.05, 0.8, mat(STEEL, 0.3, 0.6), (0.3 * s, 0, 2.15), (0, 38 * s, 0))
        ball(0.12, mat(RED, 0.3), (0.55 * s, 0, 2.47))
        box((0.34, 0.5, 0.2), mat(DARK, 0.4, 0.3), (0.8 * s, 0, 0.02), bevel=0.07)
    if blocked:
        text('AD', 0.85, WHITE, (0, -0.6, 0.98))
        torus(1.18, 0.15, mat(RED, 0.25), (0, -0.86, 0.98))
        box((2.36, 0.2, 0.28), mat(RED, 0.25), (0, -0.86, 0.98), (0, 42, 0), bevel=0.07)
    else:
        prism([(-0.32, 0.42), (0.5, 0.0), (-0.32, -0.42)], 0.16, mat(WHITE, 0.25, 0.0, 0.3), (0, -0.62, 0.98), bevel=0.05)


def banner_off():
    """A banner strip crossed out."""
    box((2.5, 0.4, 1.25), mat(STEEL, 0.3, 0.35), (0, 0, 0), bevel=0.2)
    box((2.1, 0.12, 0.88), mat(TEAL, 0.25, 0.0, 0.15), (0, -0.22, 0), bevel=0.1)
    text('AD', 0.72, WHITE, (0, -0.32, 0))
    torus(0.46, 0.11, mat(RED, 0.25), (0.98, -0.55, -0.5))
    box((0.9, 0.18, 0.18), mat(RED, 0.25), (0.98, -0.55, -0.5), (0, 42, 0), bevel=0.06)


def avatar(paint, goggles, gear='helmet', skin='FFC9A0', mood='smile'):
    """A driver: head and shoulders, with headgear and a mood of their own."""
    face = mat(skin, 0.55)
    box((1.55, 0.9, 0.62), mat(shade(paint, -0.3), 0.4), (0, 0.12, -0.12), bevel=0.28)
    box((0.62, 0.2, 0.3), mat(STEEL, 0.3, 0.5), (0, -0.32, 0.02), bevel=0.08)
    ball(0.85, face, (0, 0, 0.85))
    for x in (-0.82, 0.82):
        ball(0.17, face, (x, 0, 0.72))
    if gear == 'helmet':
        helmet = ball(0.98, mat(paint, 0.22), (0, 0.08, 1.24))
        helmet.scale = (1, 1, 0.8)
        torus(0.9, 0.1, mat(DARK, 0.35, 0.3), (0, 0.02, 1.16), (90, 0, 0))
        prism(star_points(0.21, 0.095), 0.1, mat(WHITE, 0.3), (0, -0.8, 1.7), (-26, 0, 0), bevel=0.02)
    elif gear == 'cap':
        top = ball(0.9, mat(paint, 0.5), (0, 0.06, 1.28))
        top.scale = (1, 1, 0.66)
        box((1.3, 0.75, 0.15), mat(shade(paint, -0.2), 0.5), (0, -0.72, 1.32), (-8, 0, 0), bevel=0.07)
        ball(0.13, mat(paint, 0.5), (0, 0.06, 1.9))
    elif gear == 'hawk':
        scalp = ball(0.88, mat('4A3550', 0.65), (0, 0.12, 1.2))
        scalp.scale = (1, 1, 0.7)
        for i, (y, z, h) in enumerate(((-0.45, 1.68, 0.5), (-0.12, 1.84, 0.66), (0.24, 1.82, 0.6), (0.56, 1.64, 0.46))):
            box((0.36, 0.4, h), mat(paint, 0.4), (0, y, z + 0.04), (14 - i * 14, 0, 0), bevel=0.13)
    else:  # hood
        hood = ball(1.02, mat(paint, 0.6), (0, 0.24, 1.0))
        hood.scale = (1, 0.92, 1)
        torus(0.8, 0.14, mat(shade(paint, 0.22), 0.5), (0, -0.52, 0.92))
    for x in (-0.31, 0.31):
        torus(0.23, 0.07, mat(DARK, 0.3, 0.4), (x, -0.93, 0.9))
        ball(0.2, mat(goggles, 0.1, 0.1, 0.3), (x, -0.83, 0.9), (1, 0.45, 1))
        ball(0.085, mat(INK, 0.2), (x * 0.9, -0.93, 0.88), (1, 0.5, 1))
        ball(0.035, mat(WHITE, 0.3, 0.0, 1.5), (x * 0.9 + 0.05, -0.98, 0.93))
    box((0.2, 0.1, 0.08), mat(DARK, 0.3, 0.4), (0, -0.94, 0.92), bevel=0.02)
    if mood == 'smile':
        torus(0.24, 0.052, mat('7A2A2A', 0.5), (0, -0.8, 0.52), (0, 180, 0), 0.5)
    elif mood == 'grin':
        box((0.46, 0.14, 0.21), mat('7A2A2A', 0.5), (0, -0.76, 0.36), bevel=0.09)
        box((0.38, 0.1, 0.08), mat(WHITE, 0.4), (0, -0.82, 0.42), bevel=0.02)
    elif mood == 'smirk':
        box((0.42, 0.12, 0.09), mat('7A2A2A', 0.5), (0.05, -0.79, 0.4), (0, -16, 0), bevel=0.04)
    else:  # beard
        beard = ball(0.55, mat('6B4028', 0.7), (0, -0.38, 0.28))
        beard.scale = (1.15, 0.85, 0.75)
        box((0.5, 0.14, 0.13), mat('6B4028', 0.7), (0, -0.85, 0.55), bevel=0.06)


# ------------------------------------------------------------------ v5 toy set
def gear_emblem(r, y, body=YELLOW, hole='D4A328'):
    """The game's mark, facing the viewer: the same raised gear on coins and on the chest lock."""
    return [prism(gear_points(r, r * 0.74, 8), r * 0.3, mat(body, 0.2, 0.4), (0, y, 0), bevel=r * 0.09),
            torus(r * 0.33, r * 0.09, mat(body, 0.2, 0.4), (0, y - r * 0.17, 0)),
            cyl(r * 0.28, r * 0.1, mat(hole, 0.25, 0.4), (0, y - r * 0.12, 0), (90, 0, 0), 32, r * 0.02)]


def coin_disc(loc, r=1.0, rot=(0, 0, 0)):
    """A thick gold coin facing the viewer with a raised rim and a gear."""
    e = bpy.data.objects.new('coin', None)
    bpy.context.collection.objects.link(e)
    parts = [cyl(r, r * 0.34, mat('F2A900', 0.25, 0.5), (0, 0, 0), (90, 0, 0), 48, r * 0.09),
             torus(r * 0.84, r * 0.12, mat(YELLOW, 0.22, 0.5), (0, -r * 0.17, 0)),
             cyl(r * 0.72, r * 0.1, mat(GOLD, 0.25, 0.4), (0, -r * 0.16, 0), (90, 0, 0), 48, r * 0.03),
             *gear_emblem(r * 0.54, -r * 0.23)]
    for p in parts:
        p.parent = e
    e.location, e.rotation_euler = loc, [math.radians(v) for v in rot]
    return e


def coins():
    for x, z, n in ((-1.15, 0, 3), (1.15, 0, 2)):
        for i in range(n):
            cyl(0.75, 0.24, mat(GOLD, 0.25, 0.5), (x, 0.1, 0.12 + i * 0.27), steps=40, bevel=0.08)
            torus(0.58, 0.05, mat(YELLOW, 0.2, 0.5), (x, 0.1, 0.25 + i * 0.27), (90, 0, 0))
    coin_disc((0, -0.45, 1.0), 1.0, (-6, 0, 0))
    coin_disc((0.95, -0.95, 0.4), 0.5, (-10, 14, 0))
    coin_disc((-0.45, 0.35, 1.75), 0.7, (0, -18, 0))


# Reward chest after the approved first sample (Tools/figma_ui/art_flux): squat box, fat frame with heavy corner
# caps, wide arcs at both ends of the lid, inset panels, hasp lock, a few big bolts, a hazard strip. Glossy toy
# plastic in the car's colours, gear on the lock. Variants differ only in colour and roundness.
# panels, frame, corner caps, lock, bevel
CHESTS = {
    'A': (RED, BLUE, BLUE, YELLOW, 0.09),
    'B': (ORANGE, BLUE, BLUE, YELLOW, 0.11),
    'C': (RED, BLUE, YELLOW, YELLOW, 0.14),
    'blue': ('14ADF9', '2552C8', '2552C8', YELLOW, 0.11),
    'gold': ('FCC00B', 'D8261C', 'D8261C', BLUE, 0.11),
}
CHESTS['red'] = CHESTS['A']
HX, HY, H, R = 1.25, 0.95, 1.18, 0.98  # half width, half depth, seam height, lid radius


def bolt_head(x, y, z, colour):
    return ball(0.095, mat(colour, 0.16, 0.2), (x, y, z), (1, 1, 1))


def chest_body(look):
    panel, frame_c, cap_c, lock_c, bv = CHESTS[look]
    paint, metal, cap = mat(panel, 0.2), mat(frame_c, 0.18, 0.1), mat(cap_c, 0.18, 0.1)
    bolt_c = YELLOW if cap_c != YELLOW else WHITE
    box((2 * HX - 0.2, 2 * HY - 0.2, H - 0.1), paint, (0, 0, H / 2), bevel=bv)
    for z, h in ((0.17, 0.26), (H - 0.13, 0.26)):
        for y in (-HY + 0.09, HY - 0.09):
            box((2 * HX - 0.2, 0.2, h), metal, (0, y, z), bevel=bv * 0.7)
        for x in (-HX + 0.09, HX - 0.09):
            box((0.2, 2 * HY - 0.2, h), metal, (x, 0, z), bevel=bv * 0.7)
    for x in (-HX + 0.19, HX - 0.19):
        for y in (-HY + 0.19, HY - 0.19):
            sx, sy = (1 if x > 0 else -1), (1 if y > 0 else -1)
            box((0.38, 0.38, H - 0.02), metal, (x, y, H / 2), bevel=bv)
            box((0.52, 0.52, 0.42), cap, (x + 0.03 * sx, y + 0.03 * sy, 0.2), bevel=bv * 1.2)
            for bx, by, z in ((x, y + 0.29 * sy, 0.21), (x + 0.29 * sx, y, 0.21), (x, y + 0.19 * sy, H - 0.14)):
                bolt_head(bx, by, z, bolt_c)
    for x in (-0.6, 0.6):
        bolt_head(x, -HY - 0.01, 0.19, bolt_c)
    # hazard strip low on both side panels
    for side in (-1, 1):
        x = side * (HX - 0.085)
        box((0.03, 1.1, 0.28), mat(YELLOW, 0.3), (x, 0, 0.45), bevel=0.01)
        for i in range(4):
            u = -0.52 + i * 0.28
            prism([(u, -0.14), (u + 0.13, -0.14), (u + 0.27, 0.14), (u + 0.14, 0.14)], 0.02, mat(INK, 0.4),
                  (x + side * 0.02, 0, 0.45), (0, 0, 90), bevel=0.0)
    # hasp plate hanging from the seam, with the coin's gear
    pts = [(-0.42, 0.34), (0.42, 0.34), (0.42, -0.26), (0.0, -0.56), (-0.42, -0.26)]
    prism(pts, 0.2, mat(lock_c, 0.16, 0.2), (0, -HY - 0.08, H - 0.3), bevel=0.07)
    for o in gear_emblem(0.46, -HY - 0.23, WHITE if lock_c != YELLOW else 'E98A00', INK):
        o.location.z += H - 0.34


def arc_points(r, inner=0.0, n=32):
    """Half disc (or half ring) in (depth, height), standing on the seam."""
    outer = [(r, 0.0)] + [(r * math.cos(math.pi * i / n), 0.1 + (r - 0.1) * math.sin(math.pi * i / n)) for i in range(n + 1)] + [(-r, 0.0)]
    if not inner:
        return outer
    return outer + [(-x, z) for x, z in arc_points(inner, 0.0, n)]


def chest_lid(look):
    """Lid parts with the hinge (back edge of the seam) at the origin of the returned empty."""
    panel, frame_c, cap_c, lock_c, bv = CHESTS[look]
    metal = mat(frame_c, 0.18, 0.1)
    bolt_c = YELLOW if cap_c != YELLOW else WHITE
    e = bpy.data.objects.new('lid', None)
    bpy.context.collection.objects.link(e)
    parts = [prism(arc_points(R - 0.1), 2 * HX - 0.16, mat(panel, 0.2), (0, -HY, 0), (0, 0, 90), bevel=bv)]
    for x in (-HX + 0.24, HX - 0.24):
        parts.append(prism(arc_points(R + 0.01, 0.66), 0.48, metal, (x, -HY, 0), (0, 0, 90), bevel=bv * 0.8))
    for y in (-2 * HY + 0.09, -0.09):
        parts.append(box((2 * HX - 0.3, 0.2, 0.22), metal, (0, y, 0.12), bevel=bv * 0.7))
    for x in (-0.6, 0.6):
        for a in (32, 58, 90):
            r = math.radians(a)
            parts.append(bolt_head(x, -HY - (R - 0.1) * math.cos(r), 0.1 + (R - 0.2) * math.sin(r), bolt_c))
    for x in (-HX + 0.24, HX - 0.24):
        parts.append(bolt_head(x, -2 * HY - 0.03, 0.14, bolt_c))
        parts.append(bolt_head(x, -HY, R + 0.01, bolt_c))
    parts.append(box((0.62, 0.2, 0.36), mat(lock_c, 0.16, 0.2), (0, -2 * HY - 0.08, 0.2), bevel=0.08))
    parts.append(box((0.4, 0.1, 0.1), mat(shade(lock_c, -0.3), 0.2, 0.3), (0, -2 * HY - 0.18, 0.22), bevel=0.04))
    parts.append(box((2 * HX - 0.5, 2 * HY - 0.4, 0.08), mat(shade(panel, -0.35), 0.4), (0, -HY, -0.01), bevel=0.03))
    for p in parts:
        p.parent = e
    return e


def chest(look='red', opened=False, part=None):
    seam = H + 0.02
    if part in (None, 'body'):
        chest_body(look)
    if opened and part in (None, 'coins'):
        box((2 * HX - 0.5, 2 * HY - 0.5, 0.1), mat('FFF2A0', 0.5, 0, 2.5), (0, 0, seam - 0.03), bevel=0.04)
        for i, (x, y, z) in enumerate(((-0.66, -0.3, 0.2), (-0.18, 0.12, 0.48), (0.32, -0.28, 0.34), (0.74, 0.08, 0.24), (0.05, 0.36, 0.62))):
            coin_disc((x, y, seam + z), 0.44, (-25, -30 + i * 17, 0))
    if part in (None, 'lid'):
        lid = chest_lid(look)
        lid.location = (0, HY, seam)
        if opened:
            lid.rotation_euler = (math.radians(-105), 0, 0)


def wheel_disc():
    """The spinning part only: front view, so it rotates in 2D."""
    colours = (RED, YELLOW, BLUE, 'C9D6F0', PURPLE, GREEN, ORANGE, TEAL)
    for i, c in enumerate(colours):
        a, b = math.radians(i * 45), math.radians((i + 1) * 45)
        pts = [(0, 0)] + [(1.25 * math.cos(a + (b - a) * k / 8), 1.25 * math.sin(a + (b - a) * k / 8)) for k in range(9)]
        prism(pts, 0.3, mat(c, 0.35), bevel=0.03)
    torus(1.3, 0.12, mat(GOLD, 0.2, 0.6), (0, -0.05, 0))
    for i in range(16):
        a = math.radians(i * 22.5)
        rivet(1.3 * math.cos(a), -0.18, 1.3 * math.sin(a), 0.055)
    ball(0.24, mat(GOLD, 0.2, 0.6), (0, -0.2, 0))


def wheel_pointer():
    prism([(-0.4, 0.55), (0.4, 0.55), (0, -0.55)], 0.35, mat(RED, 0.2), bevel=0.12)
    ball(0.17, mat(YELLOW, 0.2, 0.4), (0, -0.22, 0.25))


def gift_part(part):
    gift(RED, YELLOW)
    for o in list(bpy.context.scene.collection.all_objects):
        lid = o.type == 'MESH' and (o.location.z >= 1.3)
        if lid != (part == 'lid'):
            bpy.data.objects.remove(o)


def shield(plus=False):
    pts = [(-1.1, 0.85), (-0.55, 1.05), (0, 1.3), (0.55, 1.05), (1.1, 0.85), (1.0, -0.25), (0.6, -0.9), (0, -1.3), (-0.6, -0.9), (-1.0, -0.25)]
    prism(pts, 0.42, mat(BLUE, 0.22), bevel=0.16)
    prism([(x * 0.68, z * 0.68) for x, z in pts], 0.2, mat('14ADF9', 0.2), (0, -0.26, 0), bevel=0.08)
    if plus:
        for s in ((0.3, 0.2, 0.92), (0.92, 0.2, 0.3)):
            box(s, mat(WHITE, 0.25), (0, -0.4, 0.02), bevel=0.08)
    else:
        prism(star_points(0.52, 0.24), 0.16, mat(YELLOW, 0.2, 0.4), (0, -0.4, 0.02), bevel=0.05)


def bullet(loc, tilt=0, s=1.0, tip=RED):
    r = math.radians(tilt)
    x, y, z = loc
    for profile, m in (([(0.34 * s, -0.95 * s), (0.34 * s, 0.3 * s)], mat(GOLD, 0.22, 0.6)),
                       ([(0.33 * s, 0.3 * s), (0.31 * s, 0.6 * s), (0.22 * s, 0.9 * s), (0.08 * s, 1.1 * s), (0.01, 1.14 * s)], mat(tip, 0.2, 0.2))):
        lathe(profile, m, 32, loc, (0, tilt, 0))
    cyl(0.4 * s, 0.18 * s, mat('D4A328', 0.3, 0.5), (x - 0.92 * s * math.sin(r), y, z - 0.92 * s * math.cos(r)), (0, tilt, 0))


def streak(x, z, w):
    box((w, 0.18, 0.2), mat('14ADF9', 0.3, 0, 0.4), (x, 0, z), bevel=0.09)


def rapid_fire():
    for z, x in ((0.75, 0.25), (-0.05, 0.6), (-0.85, 0.15)):
        bullet((x, 0, z), 90, 0.55, BLUE)
        streak(x - 1.45, z, 0.8)


def heavy_rounds():
    bullet((0, 0, 0), 24, 1.35, DARK)
    torus(0.47, 0.09, mat(RED, 0.25), (-0.02, 0, -0.04), (90, 24, 0))


def multishot():
    for a in (-34, 0, 34):
        r = math.radians(a)
        bullet((1.15 * math.sin(r), 0, 1.15 * math.cos(r)), a, 0.72)


def pierce():
    torus(0.8, 0.22, mat(BLUE, 0.22), (0, 0, 0))
    box((2.5, 0.28, 0.26), mat(YELLOW, 0.2, 0.3), (-0.1, -0.35, -0.1), (0, -35, 0), bevel=0.1)
    prism([(-0.5, 0.52), (0.62, 0), (-0.5, -0.52), (-0.24, 0)], 0.36, mat(RED, 0.2), (1.02, -0.35, 0.69), (0, -35, 0), bevel=0.09)
    for d in (0.0, 0.34):
        for up in (-1, 1):
            box((0.62, 0.16, 0.18), mat(RED, 0.25), (-1.18 + d, -0.35, -0.86 + d * 0.7 + up * 0.2), (0, -35 - up * 42, 0), bevel=0.06)


def crit():
    prism(star_points(1.45, 0.85, 10), 0.3, mat(RED, 0.22), (0, 0.15, 0), bevel=0.08)
    torus(0.72, 0.15, mat(WHITE, 0.25), (0, -0.2, 0))
    for a in (0, 90, 180, 270):
        r = math.radians(a)
        box((0.2, 0.24, 0.62), mat(WHITE, 0.25), (0.8 * math.sin(r), -0.22, 0.8 * math.cos(r)), (0, a, 0), bevel=0.08)
    ball(0.26, mat(YELLOW, 0.2, 0.2, 0.4), (0, -0.3, 0))


def frost():
    m = mat('BFF0FF', 0.15, 0.1, 0.12)
    for a in (0, 60, 120):
        box((0.3, 0.3, 2.75), m, (0, 0, 0), (0, a, 0), bevel=0.14)
    for k in range(6):
        a = math.radians(k * 60)
        for side in (-1, 1):
            d = math.radians(k * 60 + side * 45)
            cx, cz = 0.85 * math.sin(a) + 0.25 * math.sin(d), 0.85 * math.cos(a) + 0.25 * math.cos(d)
            box((0.2, 0.24, 0.62), m, (cx, 0, cz), (0, k * 60 + side * 45, 0), bevel=0.09)
    cyl(0.48, 0.42, mat('14ADF9', 0.15), (0, 0, 0), (90, 0, 0), 6, 0.1)


def flame_points(s, dz=0):
    pts = [(0, -1.2), (0.62, -1.02), (0.95, -0.45), (0.86, 0.15), (0.55, 0.62), (0.56, 0.18), (0.3, 0.1), (0.38, 0.75), (0.02, 1.45),
           (-0.18, 0.85), (-0.55, 0.45), (-0.62, 0.8), (-0.92, 0.15), (-0.95, -0.45), (-0.62, -1.02)]
    return [(x * s, z * s + dz) for x, z in pts]


def incendiary():
    prism(flame_points(1.15), 0.42, mat(RED, 0.25, 0, 0.15), bevel=0.14)
    prism(flame_points(0.78, -0.34), 0.3, mat(ORANGE, 0.25, 0, 0.25), (0, -0.24, 0), bevel=0.1)
    prism(flame_points(0.45, -0.68), 0.24, mat(YELLOW, 0.25, 0, 0.45), (0, -0.44, 0), bevel=0.08)


def gear():
    prism(gear_points(1.25, 0.95, 8), 0.5, mat(STEEL, 0.22, 0.6), bevel=0.12)
    torus(0.45, 0.15, mat(BLUE, 0.22), (0, -0.28, 0))
    cyl(0.32, 0.56, mat(INK, 0.4), (0, 0, 0), (90, 0, 0))


def speaker():
    prism([(-1.1, 0.42), (-0.55, 0.42), (0.25, 1.1), (0.25, -1.1), (-0.55, -0.42), (-1.1, -0.42)], 0.6, mat(BLUE, 0.22), bevel=0.16)
    for r in (0.62, 1.05):
        o = torus(r, 0.13, mat(YELLOW, 0.2, 0.3), (0.3, 0, 0), arc=0.28)
        o.rotation_euler = (0, math.radians(50), 0)


def music():
    m = mat(PURPLE, 0.2)
    for x, z in ((-0.7, -0.85), (0.75, -0.6)):
        ball(0.46, m, (x, 0, z), (1.15, 0.8, 0.85))
        box((0.2, 0.3, 1.7), m, (x + 0.38, 0, z + 0.85), bevel=0.08)
    prism([(-0.42, 0.62), (1.23, 0.92), (1.23, 1.38), (-0.42, 1.08)], 0.36, m, bevel=0.12)


def vibrate():
    box((1.15, 0.4, 2.2), mat(BLUE, 0.22), (0, 0, 0), bevel=0.24)
    box((0.86, 0.1, 1.6), mat('BFF0FF', 0.15, 0, 0.2), (0, -0.23, 0.08), bevel=0.06)
    cyl(0.11, 0.08, mat(WHITE, 0.3), (0, -0.23, -0.9), (90, 0, 0))
    for s in (-1, 1):
        for x, h in ((0.95, 1.1), (1.3, 0.62)):
            box((0.17, 0.25, h), mat(YELLOW, 0.2, 0.3), (x * s, 0, 0), bevel=0.08)


def home():
    """Garage: the home tab."""
    box((2.4, 1.3, 1.5), mat(WHITE, 0.35), (0, 0, 0.75), bevel=0.14)
    prism([(-1.55, 0), (1.55, 0), (0, 1.15)], 1.6, mat(RED, 0.25), (0, 0, 1.45), bevel=0.14)
    box((1.55, 0.12, 1.05), mat(BLUE, 0.3), (0, -0.66, 0.55), bevel=0.05)
    for z in (0.3, 0.6, 0.9):
        box((1.36, 0.1, 0.11), mat('14ADF9', 0.3), (0, -0.73, z), bevel=0.04)


def wheel():
    colours = (RED, YELLOW, BLUE, WHITE, PURPLE, GREEN, ORANGE, TEAL)
    for i, c in enumerate(colours):
        a, b = math.radians(i * 45), math.radians((i + 1) * 45)
        pts = [(0, 0)] + [(1.25 * math.cos(a + (b - a) * k / 6), 1.25 * math.sin(a + (b - a) * k / 6)) for k in range(7)]
        prism(pts, 0.3, mat(c, 0.25), bevel=0.03)
    torus(1.3, 0.17, mat(GOLD, 0.2, 0.6), (0, -0.05, 0))
    for i in range(8):
        a = math.radians(i * 45)
        rivet(1.3 * math.cos(a), -0.22, 1.3 * math.sin(a), 0.09)
    ball(0.32, mat(GOLD, 0.2, 0.6), (0, -0.2, 0))
    prism([(-0.3, 0.45), (0.3, 0.45), (0, -0.22)], 0.3, mat(RED, 0.2), (0, -0.35, 1.36), bevel=0.09)


def pointer():
    """A toy glove with the index finger up, for tutorial hints."""
    m = mat(WHITE, 0.3)
    box((0.5, 0.55, 1.5), m, (-0.3, 0, 1.0), bevel=0.24)
    box((1.45, 0.7, 1.05), m, (0.1, 0, -0.1), bevel=0.32)
    for x in (0.2, 0.62):
        box((0.42, 0.62, 0.55), m, (x, -0.02, 0.42), bevel=0.2)
    box((0.48, 0.55, 0.95), m, (-0.72, -0.05, -0.05), (0, -35, 0), bevel=0.22)
    box((1.2, 0.8, 0.5), mat(RED, 0.25), (0.1, 0, -0.82), bevel=0.14)


def zombie():
    zombie_skull()


# name: (builder, turn around Z, camera pitch, size in px)
T, P = -16, 14
HERO = 'red'  # the reward chest on the screens
CV = (28, 23)  # chest camera: turn, pitch

ITEMS = {name: (fn, turn, pitch, px) for name, fn, turn, pitch, px in (
    ('coin', lambda: coin_disc((0, 0, 0)), -22, 8, 384), ('coins', coins, T, 18, 640),
    ('chest', lambda: chest(HERO), *CV, 640), ('chestA', lambda: chest('A'), *CV, 640),
    ('chestB', lambda: chest('B'), *CV, 640), ('chestC', lambda: chest('C'), *CV, 640),
    ('chestRed', lambda: chest('red'), *CV, 640), ('chestBlue', lambda: chest('blue'), *CV, 640),
    ('chestGold', lambda: chest('gold'), *CV, 640), ('chestOpen', lambda: chest(HERO, opened=True), *CV, 1024),
    ('chestBody', lambda: chest(HERO, part='body'), *CV, 900), ('chestLid', lambda: chest(HERO, part='lid'), *CV, 900),
    ('chestLidOpen', lambda: chest(HERO, opened=True, part='lid'), *CV, 900),
    ('chestCoins', lambda: chest(HERO, opened=True, part='coins'), *CV, 900),
    ('giftBody', lambda: gift_part('body'), -26, 22, 700), ('giftLid', lambda: gift_part('lid'), -26, 22, 700),
    ('wheelDisc', wheel_disc, 0, 0, 900), ('wheelPointer', wheel_pointer, 0, 0, 256),
    ('gift', lambda: gift(RED, YELLOW), -26, 22, 512), ('giftBlue', lambda: gift(BLUE, YELLOW), -26, 22, 512),
    ('home', home, T, P, 384), ('cart', shop, -22, 16, 384), ('map', road_map, T, P, 384), ('trophy', trophy, T, 12, 384),
    ('crown', crown, T, P, 384), ('wheel', wheel, T, 8, 512), ('calendar', calendar, T, 12, 384), ('tasks', tasks, T, P, 384),
    ('turret', crosshair, T, 10, 384), ('bolt', bolt, T, 8, 384), ('shield', shield, T, 10, 384),
    ('gear', gear, T, P, 384), ('sound', speaker, T, P, 384), ('music', music, T, P, 384), ('vibrate', vibrate, T, P, 384),
    ('wrench', wrench, T, 10, 384), ('star', star, T, 8, 384), ('lock', lock, T, 10, 384), ('check', check, T, 8, 384),
    ('noAds', lambda: tv(True), T, 10, 512), ('playAd', lambda: tv(False), T, 10, 384), ('skull', zombie_skull, T, 8, 384),
    ('pointer', pointer, -14, 10, 384), ('noBanner', banner_off, T, 10, 512),
    ('perk_armor_plating', lambda: shield(True), T, 10, 384), ('perk_crit', crit, T, 8, 384),
    ('perk_explosive_rounds', bomb, -8, 10, 384), ('perk_frost', frost, T, 8, 384),
    ('perk_heavy_rounds', heavy_rounds, T, 10, 384), ('perk_incendiary', incendiary, T, 8, 384),
    ('perk_multishot', multishot, T, 10, 384), ('perk_pierce', pierce, T, 8, 384),
    ('perk_rapid_fire', rapid_fire, T, 10, 384), ('perk_repair', medkit, -22, 18, 384),
    ('pedestal', pedestal, 0, 17, 900), ('podium', podium, 0, 14, 1100),
    ('medal1', lambda: medal('1', GOLD), -10, 6, 256), ('medal2', lambda: medal('2', 'C9D6F0'), -10, 6, 256),
    ('medal3', lambda: medal('3', 'E0854A'), -10, 6, 256),
    ('avatar1', lambda: avatar(BLUE, YELLOW, 'helmet', 'FFC9A0', 'smile'), -12, 6, 256),
    ('avatar2', lambda: avatar(OLIVE, ORANGE, 'cap', 'C98A62', 'beard'), 12, 6, 256),
    ('avatar3', lambda: avatar(RED, TEAL, 'hawk', 'FFD3AE', 'grin'), -8, 6, 256),
    ('avatar4', lambda: avatar(PURPLE, GREEN, 'hood', 'E7AC80', 'smirk'), 10, 6, 256),
)}
OUTLINE = os.environ.get('OUTLINE', 'navy')


def sticker(path):
    """Adds the outline around the alpha, plus a soft hard shadow below it."""
    if OUTLINE == 'none':
        return
    im = bpy.data.images.load(path)
    w, h = im.size
    px = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)
    width = max(3, round(max(w, h) * 0.028))
    pad = width * 3
    base = np.zeros((h + 2 * pad, w + 2 * pad, 4), np.float32)
    base[pad:pad + h, pad:pad + w] = px

    def grow(a, r):
        out = a.copy()
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                d = math.hypot(dx, dy)
                if d <= r + 0.5:
                    out = np.maximum(out, np.roll(a, (dy, dx), (0, 1)) * min(1.0, r + 0.5 - d))
        return out

    def under(top, color, alpha):
        ta = top[..., 3:]
        a = ta + alpha[..., None] * (1 - ta)
        rgb = (top[..., :3] * ta + np.array(color, np.float32) * alpha[..., None] * (1 - ta)) / np.maximum(a, 1e-4)
        return np.concatenate([rgb, a], -1).astype(np.float32)

    navy = (19 / 255, 22 / 255, 51 / 255)
    edge = grow(base[..., 3], width)
    out = under(base, (1, 1, 1) if OUTLINE == 'white' else navy, edge)
    if OUTLINE == 'white':
        edge = grow(edge, max(2, width // 2))
        out = under(out, navy, edge)
    out = under(out, navy, np.roll(edge, -width, 0) * 0.55)
    res = bpy.data.images.new('o', out.shape[1], out.shape[0], alpha=True)
    res.pixels.foreach_set(out.ravel())
    res.filepath_raw, res.file_format = path, 'PNG'
    res.save()


def render(name):
    build, turn, pitch, px = ITEMS[name]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear()
    scene = bpy.context.scene
    build()

    root = bpy.data.objects.new('root', None)
    scene.collection.objects.link(root)
    for o in list(scene.collection.all_objects):
        if o is not root and o.parent is None:
            o.parent = root
    root.rotation_euler = (0, 0, math.radians(turn))

    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = 'ORTHO'
    p = math.radians(pitch)
    cam.rotation_euler = (math.radians(90) - p, 0, 0)
    cam.location = (0, -30 * math.cos(p), 30 * math.sin(p))
    # The chest layers share the frame of the whole closed chest, so they stack 1:1 in Figma.
    extra = []
    whole = lambda: chest(HERO, opened=True) if name.startswith('chest') else gift(RED, YELLOW)
    if name in ('chestBody', 'chestLid', 'chestLidOpen', 'chestCoins', 'giftBody', 'giftLid'):
        before = set(scene.collection.all_objects)
        whole()
        extra = [o for o in scene.collection.all_objects if o not in before]
        for o in extra:
            if o.parent is None:
                o.parent = root
    bpy.context.view_layer.update()

    # Frame exactly what was built.
    view = cam.matrix_world.inverted()
    depsgraph = bpy.context.evaluated_depsgraph_get()
    points = []
    for o in (extra or scene.collection.all_objects):
        if o.type in ('MESH', 'FONT'):
            e = o.evaluated_get(depsgraph)
            points += [view @ (e.matrix_world @ Vector(c)) for c in e.bound_box]
    for o in extra:
        bpy.data.objects.remove(o)
    xs, ys = [v.x for v in points], [v.y for v in points]
    w, h = max(xs) - min(xs), max(ys) - min(ys)
    cam.location += cam.matrix_world.to_3x3() @ Vector(((max(xs) + min(xs)) / 2, (max(ys) + min(ys)) / 2, 0))
    cam.data.ortho_scale = max(w, h) * 1.04
    scene.render.resolution_x = max(64, round(px * w / max(w, h)))
    scene.render.resolution_y = max(64, round(px * h / max(w, h)))

    def sun(energy, color, rot):
        light = bpy.data.lights.new('sun', 'SUN')
        light.energy, light.color, light.angle = energy, color, math.radians(20)
        o = bpy.data.objects.new('sun', light)
        scene.collection.objects.link(o)
        o.rotation_euler = [math.radians(v) for v in rot]

    sun(3.0, (1.0, 0.96, 0.9), (42, -36, 0))
    sun(0.9, (0.6, 0.75, 1.0), (70, 55, 0))
    sun(2.6, (0.55, 0.75, 1.0), (-52, 28, 0))

    world = bpy.data.worlds.new('w')
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes['Background']
    bg.inputs['Color'].default_value = (0.6, 0.62, 0.75, 1)
    bg.inputs['Strength'].default_value = 0.65

    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 40
    scene.cycles.use_denoising = True
    scene.render.film_transparent = True
    scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.filepath = os.path.join(OUT, f'{name}.png')
    bpy.ops.render.render(write_still=True)
    sticker(scene.render.filepath)
    print('rendered', name)


if __name__ == '__main__':  # render_chest.py imports the mesh helpers
    os.makedirs(OUT, exist_ok=True)
    for item in (ONLY or ITEMS):
        render(item)
