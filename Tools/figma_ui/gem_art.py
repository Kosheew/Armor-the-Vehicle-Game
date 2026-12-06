"""The gem currency: a hand-drawn faceted jewel and its shop packs (flat art gives crisper facets than a render)."""
from PIL import Image, ImageChops, ImageDraw, ImageFilter

INK = (22, 20, 40, 255)
SS = 2  # supersampling over the 1000 px design grid


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def facet(img, pts, top, bottom):
    """A polygon filled with its own vertical gradient."""
    pts = [(x * SS, y * SS) for x, y in pts]
    y0, y1 = int(min(p[1] for p in pts)), int(max(p[1] for p in pts)) + 1
    col = Image.new('RGBA', (1, y1 - y0))
    a, b = rgb(top), rgb(bottom)
    for y in range(y1 - y0):
        k = y / max(1, y1 - y0 - 1)
        col.putpixel((0, y), tuple(int(p + (q - p) * k) for p, q in zip(a, b)) + (255,))
    face = Image.new('RGBA', img.size, (0, 0, 0, 0))
    face.paste(col.resize((img.width, y1 - y0)), (0, y0))
    mask = Image.new('L', img.size, 0)
    ImageDraw.Draw(mask).polygon(pts, fill=255)
    img.paste(face, (0, 0), mask)


def star(img, cx, cy, r):
    layer = Image.new('RGBA', img.size, (255, 255, 255, 0))
    d = ImageDraw.Draw(layer)
    pts = [(0, -r), (r * 0.18, -r * 0.18), (r, 0), (r * 0.18, r * 0.18), (0, r), (-r * 0.18, r * 0.18), (-r, 0), (-r * 0.18, -r * 0.18)]
    d.polygon([((cx + x) * SS, (cy + y) * SS) for x, y in pts], fill=(255, 255, 255, 255))
    glow = layer.filter(ImageFilter.GaussianBlur(r * 0.22 * SS))
    img.alpha_composite(glow)
    img.alpha_composite(layer)


def jewel(sparkle=True):
    """A brilliant seen from the front, 1000 x 940 design units."""
    img = Image.new('RGBA', (1000 * SS, 940 * SS), (0, 0, 0, 0))
    A, B, C, D, E = (262, 50), (738, 50), (962, 338), (500, 900), (38, 338)
    J, K, M = (300, 365), (700, 365), (500, 365)
    T1, T2, T3, T4 = (342, 115), (658, 115), (628, 290), (372, 290)
    # crown: bevels around the table
    facet(img, [A, B, T2, T1], 'FFE4FF', 'F3B4FF')
    facet(img, [A, T1, T4, J, E], 'EE9CFF', 'C357F7')
    facet(img, [B, C, K, T3, T2], 'C766FA', '9430DC')
    facet(img, [T4, T3, K, J], 'B146F0', '9A33E2')
    facet(img, [T1, T2, T3, T4], 'F7C2FF', 'C54CF6')
    # pavilion: four facets meeting at the tip, light from the upper left
    facet(img, [E, J, D], '9E36E6', '6C1DB8')
    facet(img, [J, M, D], 'F08CFF', 'A93BEB')
    facet(img, [M, K, D], 'B94BF4', '7A22C6')
    facet(img, [K, C, D], '7421C4', '4E1192')
    d = ImageDraw.Draw(img)

    def line(pts, color, width):
        d.line([(x * SS, y * SS) for x, y in pts], fill=color, width=width * SS, joint='curve')

    seam = (255, 214, 255, 255)
    for pts in ([A, T1, T2, B], [T1, T4, T3, T2], [T4, J], [T3, K], [J, D], [M, D], [K, D]):
        line(pts, seam, 7)
    line([E, J, K, C], (255, 236, 255, 255), 15)
    line([E, A, B], (255, 240, 255, 255), 12)
    # gloss streaks across the table and the left flank
    shine = Image.new('RGBA', img.size, (255, 255, 255, 0))
    ds = ImageDraw.Draw(shine)
    for pts, a in (([(392, 128), (468, 128), (418, 276), (392, 276)], 190), ([(492, 128), (522, 128), (472, 276), (442, 276)], 120),
                   ([(120, 350), (190, 285), (262, 372), (420, 720)], 80)):
        ds.polygon([(x * SS, y * SS) for x, y in pts], fill=(255, 255, 255, a))
    img.alpha_composite(shine)
    if sparkle:
        star(img, 252, 190, 118)
        star(img, 742, 470, 58)
    return img.resize((1000, 940), Image.LANCZOS)


def heap(outline, gems, size, front=None):
    """gems: (centre x, centre y, width, tilt) from back to front, each with its own sticker edge."""
    canvas = Image.new('RGBA', size, (0, 0, 0, 0))
    big, small = jewel(True), jewel(False)
    for i, (x, y, w, tilt) in enumerate(gems):
        im = (big if i == len(gems) - 1 else small).resize((w, round(w * 0.94)), Image.LANCZOS)
        im = outline(im.rotate(tilt, Image.BICUBIC, expand=True), max(5, w // 38))
        canvas.alpha_composite(im, (x - im.width // 2, y - im.height // 2))
    if front:
        front(canvas)
    return canvas.crop(canvas.getchannel('A').getbbox())


def tray(canvas):
    """The armoured strongbox the biggest pack is heaped in."""
    d = ImageDraw.Draw(canvas)

    def plate(x0, y0, x1, y1, c, top, bottom):
        pts = [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]
        d.polygon(pts, fill=INK)
        k = 12
        inner = [(x0 + c + 5, y0 + k), (x1 - c - 5, y0 + k), (x1 - k, y0 + c + 5), (x1 - k, y1 - c - 5),
                 (x1 - c - 5, y1 - k), (x0 + c + 5, y1 - k), (x0 + k, y1 - c - 5), (x0 + k, y0 + c + 5)]
        mask = Image.new('L', canvas.size, 0)
        ImageDraw.Draw(mask).polygon(inner, fill=255)
        grad = Image.new('RGBA', (1, canvas.height))
        for y in range(canvas.height):
            t = min(1, max(0, (y - y0) / (y1 - y0)))
            grad.putpixel((0, y), tuple(int(p + (q - p) * t) for p, q in zip(rgb(top), rgb(bottom))) + (255,))
        canvas.paste(grad.resize(canvas.size), (0, 0), mask)

    plate(150, 640, 1050, 930, 62, 'FFA63A', 'D85408')
    plate(122, 612, 1078, 700, 30, 'FFE470', 'EFA600')
    for x0 in (190, 920):
        plate(x0, 612, x0 + 90, 938, 24, 'FFE470', 'D98E00')
    plate(520, 690, 680, 850, 46, 'E9EFFC', '7C89AC')
    d.polygon([(600, 722), (646, 770), (600, 822), (554, 770)], fill=(176, 66, 240, 255), outline=INK, width=8)
    for x, y in ((235, 655), (235, 890), (965, 655), (965, 890), (370, 800), (830, 800)):
        d.ellipse((x - 19, y - 19, x + 19, y + 19), fill=INK)
        d.ellipse((x - 14, y - 15, x + 12, y + 11), fill=(246, 249, 255, 255))


def build(out, outline):
    single = outline(jewel().resize((330, 310), Image.LANCZOS), 5)
    single.save(f'{out}/gem.png', optimize=True)
    packs = {
        'gems1': ([(330, 360, 390, 22), (870, 360, 390, -22), (600, 430, 540, 0)], None),
        'gems2': ([(600, 270, 400, 4), (300, 400, 370, 24), (905, 400, 370, -24), (420, 610, 380, 8),
                   (800, 620, 360, -12), (600, 530, 480, 0)], None),
        'gems3': ([(600, 250, 340, -3), (385, 370, 340, 18), (820, 370, 340, -20), (250, 545, 330, 28), (950, 545, 330, -28),
                   (420, 590, 370, 7), (785, 590, 370, -8), (600, 495, 460, 0)], tray),
    }
    for name, (gems, front) in packs.items():
        im = heap(outline, gems, (1200, 1000), front)
        im.thumbnail((420, 420), Image.LANCZOS)
        im.save(f'{out}/{name}.png', optimize=True)
        print('art', name)
