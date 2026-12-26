"""The painted look of the chest and the icons (T-090, T-092), shared by render_chest.py and render_art.py:
flat toon tones with contact shadows from Blender, then part lines, gloss strokes and one navy outline in numpy.
Images are float RGBA arrays with row 0 at the bottom, like camera coordinates.
"""
import colorsys
import json
import os

import bpy
import numpy as np
from mathutils import Vector

NAVY = np.array((19, 22, 51), np.float32) / 255
# name: [canvas w, canvas h, content x0, y0, x1, y1] (y from the bottom); the game and Figma rely on these sizes
with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'art_v5_boxes.json')) as _f:
    BOXES = json.load(_f)

# deep, shadow, base, light (Docs/Art/ART-STYLE.md, the car's colours)
TONES = {
    'red': ('6E0C24', 'BE0A0E', 'EC1C14', 'FF6A4C'),
    'blue': ('132C78', '0560C0', '0A88E8', '3CC6FF'),
    'cap': ('17388C', '0A70CE', '16A2F6', '74DCFF'),
    'pink': ('5E0A44', 'B41082', 'EC2E9E', 'FF82D0'),
    'plum': ('22084E', '4A149A', '7A2AD8', 'B46CFF'),
    'royal': ('0E1458', '1E2E96', '2E4BD0', '6E8CFF'),
    'yellow': ('8A4A08', 'E08C00', 'FFC30A', 'FFEE5A'),
    'gold': ('7A3C08', 'D07400', 'F8AC00', 'FFD838'),
    'orange': ('7A2408', 'D44E00', 'FF8210', 'FFB840'),
    'dark': ('06061A', '101230', '1C1E44', '2E3264'),
    'glow': ('8A4A08', 'C87400', 'F2A50A', 'FFD23A'),
}


def linear(h):
    def f(v):
        v = int(v, 16) / 255
        return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    return (f(h[0:2]), f(h[2:4]), f(h[4:6]), 1.0)


def tones_of(color):
    """Four tones for any base colour: warm shadows lean to red, cool ones to indigo, greys turn blue."""
    h, s, v = colorsys.rgb_to_hsv(*(int(color[i:i + 2], 16) / 255 for i in (0, 2, 4)))

    def hexa(hue, sat, val):
        return ''.join(f'{round(c * 255):02X}' for c in colorsys.hsv_to_rgb(hue % 1, min(sat, 1), min(val, 1)))

    if v < 0.36:
        return (hexa(h, s, v * 0.45), hexa(h, s, v * 0.7), color, hexa(h, s * 0.8, v * 1.6))
    if s < 0.25:
        return (hexa(0.65, 0.6, v * 0.42), hexa(0.63, s + 0.22, v * 0.74), color, hexa(h, s * 0.4, v * 1.1))
    lean = -0.03 if 0.02 < h < 0.17 else 0.025 if 0.45 < h < 0.75 else 0.0
    return (hexa(h + 2 * lean, s * 1.15 + 0.2, v * 0.42), hexa(h + lean, s * 1.1 + 0.08, v * 0.76), color,
            hexa(h - lean, s * 0.6, v * 1.1 + 0.1))


def shader(name, tones, top_edge, side_edge, glow=False):
    """Flat-painted shader: tone from a fixed light and the height on the part, AO in the joints, edge glints
    where the normal looks along `top_edge` / `side_edge`."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree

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

    if not glow:
        ao = node('ShaderNodeAmbientOcclusion', samples=8)
        ao.inputs['Distance'].default_value = 0.24
        color = mix(math_('POWER', ao.outputs['AO'], 1.5), linear(tones[0]), color)

        def step(value, lo, hi, k):
            return math_('MULTIPLY', math_('DIVIDE', math_('SUBTRACT', value, lo), hi - lo, True), k)

        color = mix(step(dot(top_edge), 0.972, 0.999, 0.42), color, linear('FFF4E0'))
        color = mix(step(dot(side_edge), 0.965, 0.998, 0.45), color, linear(tones[3]))

    em = node('ShaderNodeEmission')
    nt.links.new(color, em.inputs['Color'])
    nt.links.new(em.outputs[0], nt.nodes['Material Output'].inputs['Surface'])
    return m


# ------------------------------------------------------------------ render
def cycles(scene):
    scene.render.engine = 'CYCLES'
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


def pixels(path):
    im = bpy.data.images.load(path)
    w, h = im.size
    px = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(px)
    bpy.data.images.remove(im)
    return px.reshape(h, w, 4)


def passes(scene, objs, samples=12, denoise=False, group=lambda o: o):
    """Colour and part-id images of what is set to render; `objs` get ids, one per `group` key."""
    tmp = os.path.join(bpy.app.tempdir, 'pass.png')
    scene.render.filepath = tmp
    scene.cycles.samples, scene.cycles.filter_width = samples, 1.2
    scene.cycles.use_denoising = denoise
    scene.render.dither_intensity = 1.0
    bpy.ops.render.render(write_still=True)
    color = pixels(tmp)

    saved = [(o, list(o.data.materials)) for o in objs]
    numbers, ids, mats = {}, {}, {}
    for o in objs:
        i = ids[o] = numbers.setdefault(group(o), len(numbers) + 1)
        if i not in mats:
            m = mats[i] = bpy.data.materials.new('id')
            m.use_nodes = True
            em = m.node_tree.nodes.new('ShaderNodeEmission')
            em.inputs['Color'].default_value = linear(''.join(f'{v:02X}' for v in _code(i)))
            m.node_tree.links.new(em.outputs[0], m.node_tree.nodes['Material Output'].inputs['Surface'])
        for slot in range(len(o.data.materials)):
            o.data.materials[slot] = mats[i]
    scene.cycles.samples, scene.cycles.filter_width = 1, 0.01
    scene.cycles.use_denoising = False
    scene.render.dither_intensity = 0.0
    bpy.ops.render.render(write_still=True)
    raw = np.round(pixels(tmp) * 255).astype(np.int32)
    idmap = np.zeros(raw.shape[:2], np.int32)
    for i in mats:
        idmap[(np.abs(raw[..., :3] - np.array(_code(i))).max(-1) <= 2) & (raw[..., 3] > 127)] = i
    for o, materials in saved:
        for slot, m in enumerate(materials):
            o.data.materials[slot] = m
    return color, idmap, ids


def _code(i):
    return i * 37 % 256, i * 91 % 256, i // 8 % 256 * 16 % 256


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


def gloss(color, idmap, parts, alpha=0.75):
    """A soft crescent along the upper left inside every part: the strokes the car has on its panels."""
    tint = np.array((1.0, 0.97, 0.92), np.float32)
    for i in parts:
        ys, xs = np.nonzero(idmap == i)
        if not len(ys):
            continue
        pad = 40
        y0, y1 = max(ys.min() - pad, 0), min(ys.max() + pad, idmap.shape[0])
        x0, x1 = max(xs.min() - pad, 0), min(xs.max() + pad, idmap.shape[1])
        mask = (idmap[y0:y1, x0:x1] == i).astype(np.float32)
        border = mask * (1 - np.minimum(np.roll(mask, 1, 0), np.roll(mask, 1, 1)))
        thick = 2 * mask.sum() / max(border.sum(), 1)  # a disc's radius, a strip's width
        if thick < 18:
            continue
        width = int(np.clip(thick * 0.15, 5, 20))
        core = 1 - grow(1 - mask, int(width * 0.7) + 4)
        crescent = core * (1 - np.roll(core, (-width, width), (0, 1)))
        for _ in range(3):
            crescent = (crescent * 2 + np.roll(crescent, 1, 0) + np.roll(crescent, -1, 0)
                        + np.roll(crescent, 1, 1) + np.roll(crescent, -1, 1)) / 6
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
        w, h = xs.max() - xs.min(), ys.max() - ys.min()
        fade = np.clip(1.6 - np.hypot(xx - xs.min(), yy - ys.max()) / max(np.hypot(w, h) * 0.45, 1), 0, 1)
        cover = (crescent * fade * mask * alpha)[..., None]
        region = color[y0:y1, x0:x1, :3]
        region += (tint - region) * cover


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


def outline(layer, width=15, keep_out=None):
    """The thin navy line around a layer; `keep_out` drops it where it would double over another layer."""
    ring = grow(layer[..., 3], width)
    if keep_out is not None:
        ring = ring * (1 - keep_out)
    return over(layer, flat(ring, NAVY))


def bbox(*images, margin=10):
    mask = np.zeros(images[0].shape[:2], bool)
    for im in images:
        mask |= im[..., 3] > 0.02
    ys, xs = np.nonzero(mask)
    return (max(ys.min() - margin, 0), min(ys.max() + margin, mask.shape[0]),
            max(xs.min() - margin, 0), min(xs.max() + margin, mask.shape[1]))


# ------------------------------------------------------------------ saving
def resize(img, w, h):
    """Area-ish downscale with premultiplied alpha: halve while twice too big, then bilinear."""
    pre = np.concatenate([img[..., :3] * img[..., 3:], img[..., 3:]], -1)
    while pre.shape[0] >= h * 2 and pre.shape[1] >= w * 2:
        a, b = pre.shape[0] // 2 * 2, pre.shape[1] // 2 * 2
        pre = pre[:a, :b].reshape(a // 2, 2, b // 2, 2, 4).mean((1, 3))
    for axis, size in ((0, h), (1, w)):
        n = pre.shape[axis]
        at = np.clip((np.arange(size) + 0.5) * n / size - 0.5, 0, n - 1)
        lo = np.floor(at).astype(int)
        hi = np.minimum(lo + 1, n - 1)
        f = (at - lo).reshape((-1, 1, 1) if axis == 0 else (1, -1, 1))
        pre = np.take(pre, lo, axis) * (1 - f) + np.take(pre, hi, axis) * f
    return np.concatenate([pre[..., :3] / np.maximum(pre[..., 3:], 1e-4), pre[..., 3:]], -1).astype(np.float32)


def write(path, img):
    h, w = img.shape[:2]
    res = bpy.data.images.new('out', w, h, alpha=True)
    res.pixels.foreach_set(np.ascontiguousarray(img, np.float32).ravel())
    res.filepath_raw, res.file_format = path, 'PNG'
    res.save()
    print('saved', path, w, h, flush=True)


def save_like(path, img, name, source=None):
    """Puts `source` (y0, y1, x0, x1; the painted content by default) of `img` into the content box of the old
    `name`.png, on a canvas of the old size, so nothing moves on the screens."""
    w, h, bx0, by0, bx1, by1 = BOXES[name]
    y0, y1, x0, x1 = source or bbox(img, margin=0)
    k = min((bx1 - bx0) / (x1 - x0), (by1 - by0) / (y1 - y0))
    nw, nh = max(1, round((x1 - x0) * k)), max(1, round((y1 - y0) * k))
    left, low = round((bx0 + bx1 - nw) / 2), round((by0 + by1 - nh) / 2)
    canvas = np.zeros((h, w, 4), np.float32)
    canvas[low:low + nh, left:left + nw] = resize(img[y0:y1, x0:x1], nw, nh)
    write(path, canvas)
