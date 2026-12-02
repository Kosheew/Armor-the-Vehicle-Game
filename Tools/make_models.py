"""Builds the low-poly car kit and the road tiles.

Run from the repository root:
    blender --background --factory-startup --python Tools/make_models.py

Everything is authored in Unity coordinates (x right, y up, z forward, metres). All meshes share one
palette texture: a face gets its colour by pointing every UV at one swatch.
"""

import math
import os
import random
import struct
import zlib

import bmesh
import bpy
from mathutils import Matrix, Vector

MODELS = os.path.abspath("Assets/Game/Art/Models/Kit")
TEXTURE = os.path.abspath("Assets/Game/Art/Textures/palette.png")

COLORS = [
    ("paint", "E8352F"), ("paint_dark", "2275E8"), ("rubber", "1D1D26"), ("metal_dark", "4A4F5E"),
    ("metal", "8A93A6"), ("metal_light", "C9D1DE"), ("glass", "5AC8F5"), ("lamp", "FFF2A6"),
    ("red", "E0353F"), ("orange", "FF8A24"), ("gold", "FFC82E"), ("wood", "A8693A"),
    ("wood_dark", "6E4226"), ("armor", "5F6E7C"), ("armor_dark", "3C4754"), ("white", "F2F2EA"),
    ("asphalt", "4A44A4"), ("asphalt_dark", "403A94"), ("line", "EAE6FF"), ("line_yellow", "FFC22E"),
    ("sand", "6B52C2"), ("sand_dark", "5A43AE"), ("sand_light", "7C63D0"), ("rock", "8C6ADC"),
    ("rock_dark", "6249B2"), ("cactus", "4B72E0"), ("dead_wood", "3F2F7A"), ("concrete", "A99CEA"),
    ("rust", "9C4A2A"), ("blue", "2F7BE0"), ("blood", "7C2230"), ("black", "101014"),
]
COLUMNS = 8
INDEX = {name: i for i, (name, _) in enumerate(COLORS)}


def write_palette():
    cell = 8
    rows = (len(COLORS) + COLUMNS - 1) // COLUMNS
    width, height = COLUMNS * cell, rows * cell
    raw = bytearray()
    for y in range(height):
        raw.append(0)
        for x in range(width):
            i = (y // cell) * COLUMNS + x // cell
            raw.extend(bytes.fromhex(COLORS[i][1] if i < len(COLORS) else "000000"))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    os.makedirs(os.path.dirname(TEXTURE), exist_ok=True)
    with open(TEXTURE, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(bytes(raw), 9)) + chunk(b"IEND", b""))


def uv_of(color):
    rows = (len(COLORS) + COLUMNS - 1) // COLUMNS
    i = INDEX[color]
    return ((i % COLUMNS + 0.5) / COLUMNS, 1.0 - (i // COLUMNS + 0.5) / rows)


def to_blender(p):
    return Vector((-p[0], -p[2], p[1]))


class Part:
    """One exported object, assembled from solid primitives."""

    def __init__(self, name):
        self.name = name
        self.mesh = bmesh.new()
        self.uv = self.mesh.loops.layers.uv.new("UVMap")

    def solid(self, points, faces, color, bevel=0.0):
        piece = bmesh.new()
        verts = [piece.verts.new(to_blender(p)) for p in points]
        for face in faces:
            piece.faces.new([verts[i] for i in face])
        bmesh.ops.recalc_face_normals(piece, faces=piece.faces[:])
        if bevel > 0:
            bmesh.ops.bevel(piece, geom=piece.edges[:], offset=bevel, segments=1, affect="EDGES",
                            clamp_overlap=True)
        layer = piece.loops.layers.uv.new("UVMap")
        for face in piece.faces:
            for loop in face.loops:
                loop[layer].uv = uv_of(color)
        data = bpy.data.meshes.new("piece")
        piece.to_mesh(data)
        piece.free()
        self.mesh.from_mesh(data)
        bpy.data.meshes.remove(data)

    def prism(self, profile, x0, x1, color, bevel=0.0):
        """Extrudes a polygon given as (z, y) pairs along x."""
        n = len(profile)
        points = [(x, y, z) for x in (x0, x1) for z, y in profile]
        faces = [list(range(n)), list(range(n, 2 * n))]
        faces += [[i, (i + 1) % n, (i + 1) % n + n, i + n] for i in range(n)]
        self.solid(points, faces, color, bevel)

    def box(self, center, size, color, bevel=0.0, rotate=(0, 0, 0), taper=1.0):
        cx, cy, cz = center
        hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
        m = (Matrix.Rotation(math.radians(rotate[1]), 3, "Y") @ Matrix.Rotation(math.radians(rotate[0]), 3, "X")
             @ Matrix.Rotation(math.radians(rotate[2]), 3, "Z"))
        points = []
        for dy in (-1, 1):
            k = taper if dy > 0 else 1.0
            for dx, dz in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                v = m @ Vector((dx * hx * k, dy * hy, dz * hz * k))
                points.append((cx + v.x, cy + v.y, cz + v.z))
        faces = [[0, 1, 2, 3], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]]
        self.solid(points, faces, color, bevel)

    def tube(self, start, end, r0, color, r1=None, sides=10, bevel=0.0):
        """A cylinder, cone (r1=0) or frustum between two points."""
        r1 = r0 if r1 is None else r1
        a, b = Vector(start), Vector(end)
        axis = (b - a).normalized()
        side = axis.orthogonal().normalized()
        up = axis.cross(side)
        points = []
        for center, r in ((a, r0), (b, max(r1, 0.001))):
            for i in range(sides):
                t = 2 * math.pi * i / sides
                points.append(tuple(center + (side * math.cos(t) + up * math.sin(t)) * r))
        faces = [list(range(sides)), list(range(sides, 2 * sides))]
        faces += [[i, (i + 1) % sides, (i + 1) % sides + sides, i + sides] for i in range(sides)]
        self.solid(points, faces, color, bevel)

    def build(self):
        data = bpy.data.meshes.new(self.name)
        self.mesh.to_mesh(data)
        self.mesh.free()
        obj = bpy.data.objects.new(self.name, data)
        bpy.context.collection.objects.link(obj)
        return obj


def export(filename, parts):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    objects = [build() for build in parts]
    objects = [p.build() for p in objects]
    for o in objects:
        o.select_set(True)
    os.makedirs(MODELS, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, filename), use_selection=True,
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                             bake_anim=False)
    print("exported", filename, [(o.name, len(o.data.polygons)) for o in objects])


# ---------------------------------------------------------------- car (car space: root of the Car object)

def wheel(p, x, z, r=0.62):
    s = 1 if x > 0 else -1
    p.tube((x - s * 0.26, r, z), (x + s * 0.22, r, z), r, "rubber", sides=14, bevel=0.07)
    p.tube((x + s * 0.2, r, z), (x + s * 0.27, r, z), r * 0.56, "metal_light", sides=10)
    p.tube((x + s * 0.26, r, z), (x + s * 0.33, r, z), r * 0.2, "metal_dark", sides=8)
    for i in range(7):
        a = 2 * math.pi * i / 7
        p.box((x - s * 0.02, r + math.sin(a) * r * 0.98, z + math.cos(a) * r * 0.98), (0.4, 0.07, 0.2),
              "rubber", rotate=(math.degrees(a) + 90, 0, 0))


def body():
    p = Part("Body")
    # chassis and floor
    p.box((0, 0.72, -0.05), (1.9, 0.42, 5.5), "metal_dark", 0.08)
    for x in (-1.2, 1.2):
        for z in (-1.9, 1.85):
            wheel(p, x, z)
            # fender arches
            p.prism([(z - 0.86, 0.98), (z - 0.52, 1.37), (z + 0.52, 1.37), (z + 0.86, 0.98), (z + 0.7, 0.98),
                     (z + 0.44, 1.24), (z - 0.44, 1.24), (z - 0.7, 0.98)], x - 0.27, x + 0.27, "paint_dark", 0.03)
    # hood
    p.prism([(1.3, 0.9), (2.82, 0.9), (2.82, 1.34), (2.55, 1.5), (1.3, 1.62)], -1.05, 1.05, "paint", 0.07)
    p.box((0, 1.6, 2.0), (0.7, 0.08, 0.9), "paint_dark", 0.03, rotate=(5, 0, 0))
    # cab with sloped windshield
    p.prism([(-0.25, 0.9), (1.38, 0.9), (1.38, 1.55), (1.22, 1.6), (0.82, 2.14), (-0.1, 2.16), (-0.25, 2.0)],
            -1.1, 1.1, "paint", 0.08)
    p.prism([(1.255, 1.62), (1.335, 1.65), (0.945, 2.09), (0.865, 2.07)], -0.95, 0.95, "glass")
    for x in (-1.115, 1.115):
        p.prism([(-0.08, 1.6), (0.46, 1.6), (0.46, 2.02), (-0.08, 2.02)], x - 0.012, x + 0.012, "glass")
        p.prism([(0.56, 1.6), (1.14, 1.6), (0.82, 2.02), (0.56, 2.02)], x - 0.012, x + 0.012, "glass")
        p.box((x, 1.42, 0.12), (0.05, 0.06, 0.26), "metal_light")
        p.box((x, 1.25, 0.55), (0.04, 0.6, 0.04), "paint_dark")
    p.box((0, 1.82, -0.265), (1.6, 0.34, 0.03), "glass")
    # mirrors
    for x in (-1.32, 1.32):
        p.box((x, 1.66, 1.15), (0.2, 0.3, 0.14), "paint_dark", 0.04)
        p.box((x * 0.9, 1.58, 1.18), (0.22, 0.05, 0.05), "metal_dark")
    # bed
    for x in (-1.04, 1.04):
        p.box((x, 1.18, -1.58), (0.18, 0.56, 2.62), "paint", 0.05)
        p.box((x, 1.49, -1.58), (0.24, 0.08, 2.68), "paint_dark", 0.03)
    p.box((0, 1.18, -2.82), (2.26, 0.56, 0.16), "paint", 0.05)
    p.box((0, 0.97, -1.55), (1.95, 0.1, 2.5), "metal_dark")
    for i in range(6):
        p.box((-0.75 + i * 0.3, 1.025, -1.55), (0.05, 0.03, 2.4), "metal")
    # grille and lamps
    p.box((0, 1.13, 2.85), (1.15, 0.34, 0.08), "metal_dark", 0.02)
    for i in range(4):
        p.box((0, 1.02 + i * 0.075, 2.9), (1.0, 0.028, 0.03), "metal_light")
    for x in (-0.8, 0.8):
        p.box((x, 1.18, 2.85), (0.32, 0.24, 0.1), "lamp", 0.05)
        p.box((x * 1.12, 1.18, -2.92), (0.24, 0.22, 0.06), "red", 0.03)
    # bumpers, steps, exhausts
    p.box((0, 0.74, 2.9), (2.3, 0.3, 0.22), "metal", 0.07)
    p.box((0, 0.74, -2.94), (2.3, 0.28, 0.2), "metal", 0.07)
    for x in (-1.2, 1.2):
        p.box((x, 0.62, 0.0), (0.34, 0.1, 1.9), "metal", 0.03)
    p.tube((-0.7, 0.62, -2.7), (-0.7, 0.62, -3.08), 0.12, "metal_light", sides=8)
    p.tube((-0.7, 0.62, -3.085), (-0.7, 0.62, -3.09), 0.08, "black", sides=8)
    # roof light bar
    p.box((0, 2.2, 0.62), (1.5, 0.07, 0.12), "metal_dark")
    for i in range(4):
        p.tube((-0.54 + i * 0.36, 2.28, 0.6), (-0.54 + i * 0.36, 2.28, 0.72), 0.1, "metal_light", sides=8)
        p.tube((-0.54 + i * 0.36, 2.28, 0.72), (-0.54 + i * 0.36, 2.28, 0.74), 0.08, "lamp", sides=8)
    return p


def armor1():
    p = Part("Armor1")
    for s in (-1, 1):
        x = s * 1.18
        p.box((x, 1.2, 0.56), (0.09, 0.62, 1.45), "armor", 0.03)
        p.box((x, 1.18, -1.58), (0.09, 0.5, 1.5), "armor", 0.03)
        for z in (-0.06, 0.56, 1.18, -2.22, -1.58, -0.94):
            for y in (1.0, 1.36):
                p.tube((x, y, z), (x + s * 0.09, y, z), 0.045, "metal_light", sides=6)
    p.box((0, 1.66, 2.15), (1.5, 0.07, 0.7), "armor", 0.02, rotate=(5, 0, 0))
    return p


def armor2():
    p = Part("Armor2")
    # a V shaped plough in front of the bumper
    for s in (-1, 1):
        p.box((s * 0.62, 0.72, 3.07), (1.34, 0.66, 0.13), "armor", 0.03, rotate=(-12, s * 11, 0))
        p.box((s * 0.62, 1.07, 3.02), (1.34, 0.08, 0.16), "line_yellow", 0.02, rotate=(0, s * 11, 0))
        p.box((s * 1.0, 0.75, 2.83), (0.14, 0.16, 0.42), "armor_dark")
        for i in range(3):
            p.box((s * (0.24 + i * 0.4), 0.72, 3.16 - i * 0.075), (0.12, 0.62, 0.05), "armor_dark",
                  rotate=(-12, s * 11, s * 25))
    p.box((0, 0.72, 3.2), (0.14, 0.72, 0.16), "armor_dark", 0.04, rotate=(-12, 0, 0))
    return p


def armor3():
    p = Part("Armor3")
    for s in (-1, 1):
        for i in range(4):
            x = s * (0.2 + i * 0.33)
            z = 3.17 - abs(x) * 0.2
            p.tube((x, 0.62, z), (x + s * 0.05, 0.62, z + 0.36), 0.085, "metal_light", r1=0, sides=6)
        for z in (-1.9, 1.85):
            p.tube((s * 1.5, 0.62, z), (s * 1.86, 0.62, z), 0.12, "metal_light", r1=0, sides=6)
        # window bars and roof edge
        for i in range(4):
            p.box((s * 1.16, 1.82, -0.02 + i * 0.3), (0.05, 0.5, 0.055), "armor_dark")
        for z in (0.0, 0.35):
            p.tube((s * 0.9, 2.15, z), (s * 1.2, 2.34, z), 0.07, "metal_light", r1=0, sides=6)
    for i in range(5):
        p.box((-0.72 + i * 0.36, 1.86, 1.15), (0.05, 0.62, 0.05), "armor_dark", rotate=(-37, 0, 0))
    return p


def crates(p, x, z, size, y=1.06):
    p.box((x, y + size / 2, z), (size, size, size), "wood", 0.025)
    for dy in (0.04, size - 0.04):
        p.box((x, y + dy, z), (size + 0.04, 0.07, size + 0.04), "wood_dark")


def loot1():
    p = Part("Loot1")
    crates(p, -0.62, -2.42, 0.46)
    p.tube((0.62, 1.06, -2.46), (0.62, 1.66, -2.46), 0.24, "red", sides=10, bevel=0.03)
    for y in (1.2, 1.5):
        p.tube((0.62, y, -2.46), (0.62, y + 0.05, -2.46), 0.255, "metal_dark", sides=10)
    return p


def loot2():
    p = Part("Loot2")
    # open chest of coins between the crate and the barrel
    p.box((0, 1.22, -2.48), (0.66, 0.32, 0.44), "wood", 0.03)
    for x in (-0.24, 0.24):
        p.box((x, 1.22, -2.48), (0.08, 0.35, 0.47), "gold")
    p.box((0, 1.54, -2.72), (0.68, 0.34, 0.1), "wood_dark", 0.03, rotate=(-15, 0, 0))
    rng = random.Random(7)
    for _ in range(16):
        x, z = rng.uniform(-0.25, 0.25), rng.uniform(-2.62, -2.36)
        y = 1.4 + rng.uniform(0, 0.08) - abs(x) * 0.15
        p.tube((x, y, z), (x + rng.uniform(-0.03, 0.03), y + 0.05, z), 0.09, "gold", sides=8)
    return p


def loot3():
    p = Part("Loot3")
    p.tube((1.0, 1.45, -2.7), (1.0, 3.35, -2.7), 0.035, "metal_light", sides=6)
    p.tube((1.0, 3.35, -2.7), (1.0, 3.43, -2.7), 0.07, "gold", sides=8)
    p.prism([(-2.7, 3.3), (-3.45, 3.14), (-3.2, 3.0), (-3.45, 2.84), (-2.7, 2.74)], 0.985, 1.015, "red")
    for x in (0.975, 1.025):
        p.tube((x - 0.006, 3.03, -2.98), (x + 0.006, 3.03, -2.98), 0.13, "gold", sides=10)
    return p


# ---------------------------------------------------------------- turret (turret space: its pivot, aiming +z)

BARREL_Y = 1.25


def turret_base():
    p = Part("TurretBase")
    p.tube((0, -0.04, 0), (0, 0.18, 0), 0.72, "metal_dark", sides=14, bevel=0.04)
    p.tube((0, 0.18, 0), (0, 0.3, 0), 0.55, "metal", sides=14)
    p.tube((0, 0.28, 0), (0, 1.0, 0), 0.2, "metal_dark", r1=0.16, sides=10)
    p.box((0, BARREL_Y, 0.02), (0.74, 0.6, 0.86), "gold", 0.1)
    p.box((0, BARREL_Y + 0.33, -0.08), (0.46, 0.1, 0.5), "line_yellow", 0.04)
    # gun shield with a slot for the barrel
    for s in (-1, 1):
        p.box((s * 0.52, BARREL_Y + 0.02, 0.42), (0.44, 0.82, 0.1), "paint_dark", 0.04, rotate=(0, s * 18, 0))
    p.box((0, BARREL_Y + 0.38, 0.45), (0.62, 0.14, 0.1), "armor", 0.03)
    p.box((0, BARREL_Y - 0.36, 0.45), (0.62, 0.14, 0.1), "armor", 0.03)
    p.box((0, BARREL_Y, -0.52), (0.5, 0.4, 0.26), "metal_dark", 0.06)
    for x in (-0.2, 0.2):
        p.tube((x, BARREL_Y - 0.05, -0.62), (x, BARREL_Y - 0.12, -0.9), 0.045, "rubber", sides=6)
    return p


def barrel1():
    p = Part("Barrel1")
    p.tube((0, BARREL_Y, 0.4), (0, BARREL_Y, 0.9), 0.17, "metal", sides=10, bevel=0.02)
    p.tube((0, BARREL_Y, 0.9), (0, BARREL_Y, 1.85), 0.1, "metal_dark", sides=10)
    p.tube((0, BARREL_Y, 1.82), (0, BARREL_Y, 2.05), 0.14, "orange", sides=10, bevel=0.02)
    return p


def barrel2():
    p = Part("Barrel2")
    p.tube((0, BARREL_Y, 0.4), (0, BARREL_Y, 1.05), 0.24, "metal", sides=12, bevel=0.03)
    p.tube((0, BARREL_Y, 1.05), (0, BARREL_Y, 1.9), 0.15, "metal_dark", sides=12)
    for z in (1.2, 1.38, 1.56):
        p.tube((0, BARREL_Y, z), (0, BARREL_Y, z + 0.07), 0.2, "metal_light", sides=12)
    p.box((0, BARREL_Y, 1.98), (0.48, 0.3, 0.26), "orange", 0.05)
    for x in (-0.25, 0.25):
        p.box((x, BARREL_Y, 1.98), (0.02, 0.18, 0.1), "black")
    return p


def barrel3():
    p = Part("Barrel3")
    p.box((0, BARREL_Y, 0.66), (0.74, 0.42, 0.56), "metal", 0.07)
    for x in (-0.21, 0.21):
        p.tube((x, BARREL_Y, 0.9), (x, BARREL_Y, 1.98), 0.13, "metal_dark", sides=12)
        for z in (1.1, 1.3):
            p.tube((x, BARREL_Y, z), (x, BARREL_Y, z + 0.09), 0.17, "red", sides=12)
        p.tube((x, BARREL_Y, 1.9), (x, BARREL_Y, 2.12), 0.18, "gold", sides=12, bevel=0.025)
        p.tube((x, BARREL_Y, 2.121), (x, BARREL_Y, 2.125), 0.09, "black", sides=10)
    return p


def ammo1():
    p = Part("Ammo1")
    p.box((0.6, BARREL_Y - 0.12, -0.12), (0.4, 0.42, 0.54), "paint", 0.05)
    p.box((0.6, BARREL_Y + 0.1, -0.12), (0.44, 0.07, 0.58), "paint_dark", 0.02)
    p.box((0.81, BARREL_Y - 0.1, -0.12), (0.02, 0.14, 0.3), "line_yellow")
    return p


def ammo2():
    p = Part("Ammo2")
    p.tube((-0.4, BARREL_Y - 0.16, -0.06), (-0.78, BARREL_Y - 0.16, -0.06), 0.36, "metal_dark", sides=14, bevel=0.04)
    p.tube((-0.78, BARREL_Y - 0.16, -0.06), (-0.83, BARREL_Y - 0.16, -0.06), 0.14, "orange", sides=10)
    # belt of rounds going up into the receiver
    for i in range(7):
        t = i / 6
        p.box((-0.58 + t * 0.22, BARREL_Y + 0.2 + math.sin(t * math.pi) * 0.14, -0.1 + t * 0.34), (0.16, 0.06, 0.07),
              "gold", rotate=(0, 0, -30 + 60 * t))
    return p


def ammo3():
    p = Part("Ammo3")
    for s in (-1, 1):
        cx = s * 0.9
        p.box((s * 0.7, BARREL_Y + 0.36, 0.1), (0.5, 0.09, 0.14), "metal_dark")
        p.box((cx, BARREL_Y + 0.4, 0.08), (0.3, 0.3, 0.42), "armor", 0.05)
        for i in range(4):
            a = math.pi / 2 * i + math.pi / 4
            x, y = cx + math.cos(a) * 0.08, BARREL_Y + 0.4 + math.sin(a) * 0.08
            p.tube((x, y, 0.28), (x, y, 1.02), 0.04, "metal_light", sides=6)
        p.tube((cx, BARREL_Y + 0.4, 0.9), (cx, BARREL_Y + 0.4, 0.97), 0.15, "metal_dark", sides=10)
    return p


# ---------------------------------------------------------------- road (one tile: 76 x 52.5, surface at y = 0)

LENGTH = 52.5
HALF = LENGTH / 2
ROAD = 11.0


def plate(p, corners, y, color, thickness=0.05):
    """A thin closed solid: a lone face has no inside, so its normal could point down."""
    n = len(corners)
    points = [(x, y - thickness, z) for x, z in corners] + [(x, y, z) for x, z in corners]
    faces = [list(range(n)), list(range(n, 2 * n))]
    faces += [[i, (i + 1) % n, (i + 1) % n + n, i + n] for i in range(n)]
    p.solid(points, faces, color)


def flat(p, x0, x1, z0, z1, y, color):
    plate(p, [(x0, z0), (x1, z0), (x1, z1), (x0, z1)], y, color)


def slab(p, x0, x1, z0, z1, y, color, depth=0.4, bevel=0.0):
    p.box(((x0 + x1) / 2, y - depth / 2, (z0 + z1) / 2), (x1 - x0, depth, z1 - z0), color, bevel)


def rock(p, rng, x, z, r, color):
    n = 7
    ring = [(x + math.cos(2 * math.pi * i / n) * r * rng.uniform(0.7, 1.2), -0.1,
             z + math.sin(2 * math.pi * i / n) * r * rng.uniform(0.7, 1.2)) for i in range(n)]
    top = [(x + (a - x) * 0.55 + rng.uniform(-0.2, 0.2) * r, r * rng.uniform(0.55, 1.0), z + (c - z) * 0.55)
           for a, _, c in ring]
    faces = [list(range(n)), list(range(n, 2 * n))]
    faces += [[i, (i + 1) % n, (i + 1) % n + n, i + n] for i in range(n)]
    p.solid(ring + top, faces, color)


def cactus(p, rng, x, z):
    h = rng.uniform(2.2, 3.6)
    p.tube((x, 0, z), (x, h, z), 0.36, "cactus", sides=7, bevel=0.1)
    for s in (-1, 1):
        if rng.random() < 0.75:
            y = h * rng.uniform(0.35, 0.65)
            p.tube((x, y, z), (x + s * 0.95, y, z), 0.22, "cactus", sides=6)
            p.tube((x + s * 0.95, y - 0.2, z), (x + s * 0.95, y + rng.uniform(0.7, 1.2), z), 0.23, "cactus",
                   sides=6, bevel=0.07)


def dead_tree(p, rng, x, z):
    p.tube((x, 0, z), (x + 0.2, 2.6, z), 0.28, "dead_wood", r1=0.14, sides=6)
    for _ in range(3):
        y = rng.uniform(1.2, 2.4)
        end = (x + rng.uniform(-1.3, 1.3), y + rng.uniform(0.5, 1.2), z + rng.uniform(-0.8, 0.8))
        p.tube((x + 0.1, y, z), end, 0.11, "dead_wood", r1=0.03, sides=5)


def wreck(p, rng, x, z):
    yaw = rng.uniform(-50, 50)
    color = rng.choice(["rust", "blue", "red", "concrete"])
    p.box((x, 0.65, z), (2.1, 0.75, 4.2), color, 0.15, rotate=(0, yaw, rng.uniform(-6, 6)))
    p.box((x, 1.28, z - 0.2), (1.95, 0.62, 2.0), color, 0.12, rotate=(0, yaw, rng.uniform(-6, 6)), taper=0.8)
    p.box((x, 1.3, z - 0.2), (1.99, 0.34, 1.6), "black", rotate=(0, yaw, 0))
    m = Matrix.Rotation(math.radians(yaw), 3, "Y")
    for dx, dz in ((-1.05, -1.4), (1.05, 1.4), (-1.05, 1.4)):
        o = m @ Vector((dx, 0, dz))
        a = m @ Vector((0.22 if dx > 0 else -0.22, 0, 0))
        p.tube((x + o.x - a.x, 0.45, z + o.z - a.z), (x + o.x + a.x, 0.45, z + o.z + a.z), 0.48, "rubber", sides=10)


def barrels(p, rng, x, z):
    for i in range(rng.randint(2, 4)):
        bx, bz = x + rng.uniform(-1, 1), z + i * 0.85 - 1
        color = rng.choice(["red", "rust", "orange"])
        p.tube((bx, 0, bz), (bx, 1.15, bz), 0.42, color, sides=9, bevel=0.05)
        for y in (0.3, 0.8):
            p.tube((bx, y, bz), (bx, y + 0.09, bz), 0.45, "metal_dark", sides=9)


def sign(p, rng, x, z):
    p.tube((x, 0, z), (x, 2.4, z), 0.12, "metal_dark", sides=6)
    p.box((x, 2.9, z), (1.7, 1.7, 0.14), "black", rotate=(0, 0, 45))
    p.box((x, 2.9, z - 0.09), (1.5, 1.5, 0.06), "line_yellow", rotate=(0, 0, 45))
    p.box((x, 3.12, z - 0.14), (0.24, 0.72, 0.05), "black")
    p.box((x, 2.52, z - 0.14), (0.24, 0.22, 0.05), "black")


def road(name, seed):
    p = Part(name)
    rng = random.Random(seed)
    # ground layers; each strip spans the whole length, so tiles meet without a seam
    flat(p, -ROAD, ROAD, -HALF, HALF, 0.0, "asphalt")
    for s in (-1, 1):
        edges = [ROAD, ROAD + 2.6, ROAD + 9, 38]
        for color, a, b, y in (("sand_dark", edges[0], edges[1], -0.01), ("sand", edges[1], edges[2], -0.02),
                               ("sand_light", edges[2], edges[3], -0.03)):
            flat(p, min(s * a, s * b), max(s * a, s * b), -HALF, HALF, y, color)
        # edge line, curb blocks
        flat(p, min(s * 10.0, s * 10.35), max(s * 10.0, s * 10.35), -HALF, HALF, 0.012, "line")
        step = LENGTH / 21
        for i in range(21):
            z = -HALF + i * step
            slab(p, min(s * ROAD, s * (ROAD + 0.55)), max(s * ROAD, s * (ROAD + 0.55)), z, z + step, 0.16,
                 "concrete" if i % 2 == 0 else "white", depth=0.2)
        # guard rail with gaps
        for i in range(10):
            z = -HALF + (i + 0.5) * LENGTH / 10
            if (i + seed) % 5 in (3, 4):
                continue
            p.box((s * 13.0, 0.45, z - 2.2), (0.18, 0.9, 0.18), "metal_dark")
            p.box((s * 13.0, 0.45, z + 2.2), (0.18, 0.9, 0.18), "metal_dark")
            p.box((s * 12.88, 0.72, z), (0.12, 0.32, LENGTH / 10 - 0.15), "metal_light", 0.03)
    # centre double line and dashed lanes, period = tile / 7
    for x in (-0.28, 0.28):
        flat(p, x - 0.11, x + 0.11, -HALF, HALF, 0.014, "line")
    for i in range(7):
        z = -HALF + i * LENGTH / 7 + 1.2
        for x in (-5.2, 5.2):
            flat(p, x - 0.15, x + 0.15, z, z + 3.6, 0.013, "line")
    # patches, cracks, stains, skid marks
    for _ in range(9):
        x, z = rng.uniform(-9, 9), rng.uniform(-HALF + 3, HALF - 3)
        w, l = rng.uniform(0.8, 2.6), rng.uniform(0.8, 3.0)
        flat(p, x - w / 2, x + w / 2, z - l / 2, z + l / 2, 0.004 + rng.uniform(0, 0.003), "asphalt_dark")
    for _ in range(7):
        x, z = rng.uniform(-9, 9), rng.uniform(-HALF + 4, HALF - 4)
        for _ in range(6):
            nx, nz = x + rng.uniform(-0.8, 0.8), z + rng.uniform(0.2, 0.9)
            nz = min(nz, HALF - 0.2)
            d = Vector((nx - x, 0, nz - z))
            if d.length > 0.05:
                side = Vector((d.z, 0, -d.x)).normalized() * 0.045
                y = 0.009
                plate(p, [(x - side.x, z - side.z), (nx - side.x, nz - side.z), (nx + side.x, nz + side.z),
                          (x + side.x, z + side.z)], y, "black")
            x, z = nx, nz
    for _ in range(3):
        x, z = rng.uniform(-8, 8), rng.uniform(-HALF + 8, HALF - 8)
        for dx in (-0.9, 0.9):
            p.box((x + dx, -0.016, z), (0.28, 0.05, rng.uniform(5, 9)), "asphalt_dark", rotate=(0, rng.uniform(-3, 3), 0))
    # drifts of sand on the asphalt edge
    for _ in range(8):
        s = rng.choice((-1, 1))
        z = rng.uniform(-HALF + 3, HALF - 3)
        plate(p, [(s * 11, z - 2.4), (s * rng.uniform(8.6, 9.8), z), (s * 11, z + 2.4)], 0.02, "sand_dark")
    # scenery, kept clear of the tile ends
    slots = [-21, -13, -5, 3, 11, 19]
    for s in (-1, 1):
        rng.shuffle(slots)
        sign(p, rng, s * 14.8, slots[0] + 1.5) if s > 0 else wreck(p, rng, s * 15.6, slots[0])
        barrels(p, rng, s * 14.6, slots[1])
        cactus(p, rng, s * rng.uniform(15, 20), slots[2])
        dead_tree(p, rng, s * rng.uniform(15.5, 21), slots[3])
        cactus(p, rng, s * rng.uniform(21, 28), slots[4])
        for z in slots:
            rock(p, rng, s * rng.uniform(20, 31), z + rng.uniform(-2, 2), rng.uniform(1.0, 2.6),
                 rng.choice(["rock", "rock_dark"]))
            rock(p, rng, s * rng.uniform(13.8, 18), z + rng.uniform(-3, 3), rng.uniform(0.25, 0.6), "rock")
            # the canyon wall
            rock(p, rng, s * rng.uniform(33.5, 36), z + rng.uniform(-1.5, 1.5), rng.uniform(3.4, 4.8), "rock_dark")
            rock(p, rng, s * rng.uniform(34, 38), z + 4, rng.uniform(4.5, 6.5), "rock")
        for _ in range(22):
            x, z = s * rng.uniform(11.8, 30), rng.uniform(-HALF + 1, HALF - 1)
            r = rng.uniform(0.08, 0.22)
            p.box((x, r * 0.4, z), (r * 2, r, r * 1.6), "rock_dark", rotate=(0, rng.uniform(0, 90), 0))
    return p


def main():
    write_palette()
    export("car_kit.fbx", [body, armor1, armor2, armor3, loot1, loot2, loot3, turret_base, barrel1, barrel2, barrel3,
                           ammo1, ammo2, ammo3])
    export("road_kit.fbx", [lambda: road("RoadA", 11), lambda: road("RoadB", 24)])


main()
