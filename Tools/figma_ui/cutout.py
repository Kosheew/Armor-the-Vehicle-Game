"""White background -> transparent, cropped square. Runs in Blender's Python (it ships numpy).

    blender --background --factory-startup --python Tools/figma_ui/cutout.py -- RAW_DIR OUT_DIR name ...
"""
import os, sys
import bpy
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
src, out, names = args[0], args[1], args[2:]


def flood(mask):
    reach = np.zeros_like(mask)
    reach[0], reach[-1], reach[:, 0], reach[:, -1] = mask[0], mask[-1], mask[:, 0], mask[:, -1]
    while True:
        grown = reach.copy()
        for step in (1, 3, 9):
            prev = grown.copy()
            grown[1:] |= prev[:-1]
            grown[:-1] |= prev[1:]
            grown[:, 1:] |= prev[:, :-1]
            grown[:, :-1] |= prev[:, 1:]
            grown &= mask
        if np.array_equal(grown, reach):
            return reach
        reach = grown


def shrink(a):
    b = a.copy()
    b[1:] = np.minimum(b[1:], a[:-1]); b[:-1] = np.minimum(b[:-1], a[1:])
    b[:, 1:] = np.minimum(b[:, 1:], a[:, :-1]); b[:, :-1] = np.minimum(b[:, :-1], a[:, 1:])
    return b


for name in names:
    im = bpy.data.images.load(os.path.abspath(os.path.join(src, name + '.png')))
    w, h = im.size
    px = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(px)
    px = px.reshape(h, w, 4).copy()
    lo, hi = px[..., :3].min(-1), px[..., :3].max(-1)
    bg = flood((lo > 0.72) & (hi - lo < 0.09))
    a = shrink(shrink(np.where(bg, 0.0, 1.0).astype(np.float32)))
    a = (a + np.roll(a, 1, 0) + np.roll(a, -1, 0) + np.roll(a, 1, 1) + np.roll(a, -1, 1)) / 5
    px[..., 3] = a
    ys, xs = np.nonzero(a > 0.5)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    side = int(max(y1 - y0, x1 - x0) * 1.04)
    sq = np.zeros((side, side, 4), np.float32)
    oy, ox = (side - (y1 - y0)) // 2, (side - (x1 - x0)) // 2
    sq[oy:oy + y1 - y0, ox:ox + x1 - x0] = px[y0:y1, x0:x1]
    res = bpy.data.images.new(name, side, side, alpha=True)
    res.pixels.foreach_set(sq.ravel())
    res.scale(min(side, 512), min(side, 512))
    res.filepath_raw, res.file_format = os.path.abspath(os.path.join(out, name + '.png')), 'PNG'
    res.save()
    print('cut', name, side, f'bg {bg.mean():.2f}', flush=True)
