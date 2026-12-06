"""Art of the new screens: everything is made for this game.

    python Tools/figma_ui/art.py [name ...]    render with Blender, add the outline, draw the wheel

Needs Pillow and Blender (set BLENDER to its path if it lives elsewhere). Names limit the 3D renders.
"""
import math
import os
import subprocess
import sys
import tempfile

from PIL import Image, ImageChops, ImageDraw, ImageFilter

import gem_art

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, 'art')
ROOT = os.path.dirname(os.path.dirname(HERE))
BLENDER = os.environ.get('BLENDER', 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe')
INK = (22, 20, 40, 255)


def outline(im, width):
    """The sticker edge shared by every item."""
    pad = width * 2
    base = Image.new('RGBA', (im.width + pad * 2, im.height + pad * 2), (0, 0, 0, 0))
    base.paste(im, (pad, pad))
    alpha = base.getchannel('A')
    big = alpha.resize((base.width, base.height))
    grown = big.filter(ImageFilter.GaussianBlur(width * 0.62)).point(lambda v: 0 if v < 8 else min(255, (v - 8) * 14))
    edge = Image.new('RGBA', base.size, INK)
    edge.putalpha(ImageChops.lighter(grown, alpha))
    edge.alpha_composite(base)
    return edge.crop(edge.getchannel('A').getbbox())


def render(names):
    with tempfile.TemporaryDirectory() as tmp:
        subprocess.run([BLENDER, '--background', '--factory-startup', '--python', os.path.join(HERE, 'render_art.py'),
                        '--', tmp, *names], check=True, stdout=subprocess.DEVNULL)
        for file in sorted(os.listdir(tmp)):
            im = Image.open(os.path.join(tmp, file)).convert('RGBA')
            outline(im, max(2, round(max(im.size) / 90))).save(os.path.join(OUT, file), optimize=True)
            print('art', file)


# ------------------------------------------------------------------ flat effects
def vertical(w, h, top, bottom):
    col = Image.new('RGBA', (1, h))
    for y in range(h):
        k = y / max(1, h - 1)
        col.putpixel((0, y), tuple(int(a + (b - a) * k) for a, b in zip(top, bottom)))
    return col.resize((w, h))


def wheel():
    """Armoured prize wheel: steel rim with a hazard ring, eight sectors (the first at 12 o'clock)."""
    S = 2000
    c = S / 2
    img = Image.new('RGBA', (S, S), (0, 0, 0, 0))

    def disc(r, fill):
        m = Image.new('L', (S, S), 0)
        ImageDraw.Draw(m).ellipse((c - r, c - r, c + r, c + r), fill=255)
        face = fill if isinstance(fill, Image.Image) else Image.new('RGBA', (S, S), fill)
        img.paste(face, (0, 0), m)

    disc(998, INK)
    disc(978, vertical(S, S, (222, 232, 250, 255), (88, 100, 134, 255)))
    disc(912, (255, 200, 36, 255))
    d = ImageDraw.Draw(img)
    for i in range(36):
        d.pieslice((c - 912, c - 912, c + 912, c + 912), i * 10, i * 10 + 5, fill=(36, 30, 34, 255))
    disc(852, INK)
    colors = [((255, 150, 50), (222, 78, 4)), ((74, 92, 132), (40, 50, 82)), ((36, 214, 202), (6, 128, 142)),
              ((74, 92, 132), (40, 50, 82))] * 2
    r = 832
    for i, (light, dark) in enumerate(colors):
        a0 = -112.5 + i * 45
        m = Image.new('L', (S, S), 0)
        ImageDraw.Draw(m).pieslice((c - r, c - r, c + r, c + r), a0, a0 + 45, fill=255)
        radial = Image.radial_gradient('L').resize((S, S)).point(lambda v: min(255, int(v * 1.35)))
        face = Image.composite(Image.new('RGBA', (S, S), dark + (255,)), Image.new('RGBA', (S, S), light + (255,)), radial)
        img.paste(face, (0, 0), m)
    d = ImageDraw.Draw(img)
    for i in range(8):
        a = math.radians(-112.5 + i * 45)
        end = (c + r * math.cos(a), c + r * math.sin(a))
        d.line([(c, c), end], fill=INK, width=30)
        d.line([(c, c), end], fill=(214, 224, 246, 255), width=12)
    for i in range(16):
        a = math.radians(-90 + i * 22.5)
        x, y = c + 945 * math.cos(a), c + 945 * math.sin(a)
        d.ellipse((x - 34, y - 34, x + 34, y + 34), fill=(70, 80, 112, 255))
        d.ellipse((x - 28, y - 30, x + 24, y + 22), fill=(240, 246, 255, 255))
    gloss = Image.new('L', (S, S), 0)
    ImageDraw.Draw(gloss).ellipse((c - 690, c - 800, c + 690, c - 80), fill=44)
    shine = Image.new('RGBA', (S, S), (255, 255, 255, 0))
    shine.putalpha(gloss.filter(ImageFilter.GaussianBlur(36)))
    img.alpha_composite(shine)
    return img.resize((1000, 1000), Image.LANCZOS)


def pointer():
    W, H = 640, 760
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    outer = [(110, 20), (530, 20), (610, 130), (320, 750), (30, 130)]
    for k, fill in ((1.0, INK), (0.9, (222, 232, 250, 255)), (0.74, (255, 122, 20, 255))):
        cx, cy = 320, 270
        ImageDraw.Draw(img).polygon([(cx + (x - cx) * k, cy + (y - cy) * k) for x, y in outer], fill=fill)
    d = ImageDraw.Draw(img)
    d.ellipse((236, 140, 404, 308), fill=INK)
    d.ellipse((256, 156, 384, 284), fill=(255, 220, 70, 255))
    return img.resize((160, 190), Image.LANCZOS)


def rays():
    S = 800
    m = Image.new('L', (S * 2, S * 2), 0)
    d = ImageDraw.Draw(m)
    for i in range(18):
        d.pieslice((0, 0, S * 2, S * 2), i * 20, i * 20 + 9, fill=210)
    fade = Image.radial_gradient('L').resize((S * 2, S * 2)).point(lambda v: max(0, 255 - int(v * 1.42)))
    alpha = ImageChops.multiply(m, fade).resize((S, S), Image.LANCZOS).filter(ImageFilter.GaussianBlur(3))
    img = Image.new('RGBA', (S, S), (255, 206, 130, 0))
    img.putalpha(alpha)
    return img


def sparkle():
    S = 512
    img = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    pts = []
    for i in range(8):
        a = math.radians(i * 45 - 90)
        r = 250 if i % 2 == 0 else 46
        pts.append((256 + r * math.cos(a), 256 + r * math.sin(a)))
    ImageDraw.Draw(img).polygon(pts, fill=(255, 240, 180, 255))
    glow = img.filter(ImageFilter.GaussianBlur(26))
    glow.alpha_composite(img)
    return glow.resize((128, 128), Image.LANCZOS)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    names = sys.argv[1:]
    flat = [n for n in names if n.startswith('gem')]
    if not names or flat:
        gem_art.build(OUT, outline)
    if not names or len(flat) < len(names):
        render([n for n in names if n not in flat])
    if not names:
        big = wheel()
        big.save(f'{OUT}/bigWheel.png', optimize=True)
        outline(big.resize((256, 256), Image.LANCZOS), 3).save(f'{OUT}/wheel.png', optimize=True)
        pointer().save(f'{OUT}/pointer.png', optimize=True)
        rays().save(f'{OUT}/rays.png', optimize=True)
        sparkle().save(f'{OUT}/sparkle.png', optimize=True)
