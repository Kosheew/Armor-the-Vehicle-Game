"""Contact sheet: blender --background --python contact.py -- OUT.png COLS CELL_W CELL_H a.png b.png ..."""
import sys
import bpy
import numpy as np

a = sys.argv[sys.argv.index('--') + 1:]
out, cols, cw, ch, files = a[0], int(a[1]), int(a[2]), int(a[3]), a[4:]
rows = (len(files) + cols - 1) // cols
sheet = np.zeros((rows * ch, cols * cw, 4), np.float32)
sheet[:] = (0.25, 0.27, 0.38, 1)
for i, f in enumerate(files):
    im = bpy.data.images.load(f)
    w, h = im.size
    k = min((cw - 8) / w, (ch - 8) / h)
    nw, nh = max(1, int(w * k)), max(1, int(h * k))
    im.scale(nw, nh)
    px = np.empty(nw * nh * 4, np.float32)
    im.pixels.foreach_get(px)
    px = px.reshape(nh, nw, 4)
    y, x = (rows - 1 - i // cols) * ch + (ch - nh) // 2, i % cols * cw + (cw - nw) // 2
    alpha = px[..., 3:]
    sheet[y:y + nh, x:x + nw, :3] = px[..., :3] * alpha + sheet[y:y + nh, x:x + nw, :3] * (1 - alpha)
res = bpy.data.images.new('s', cols * cw, rows * ch, alpha=True)
res.pixels.foreach_set(sheet.ravel())
res.filepath_raw, res.file_format = out, 'PNG'
res.save()
