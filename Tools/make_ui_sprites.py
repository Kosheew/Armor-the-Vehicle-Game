"""Draws the UI sprites of the ARMOR RUSH screens at their design size (frame 1179x2556).
Run from the repository root: python Tools/make_ui_sprites.py"""
import math, os
from PIL import Image, ImageDraw, ImageFilter

OUT = 'Assets/Game/Art/UI/Sprites'
S = 2  # supersampling

def rgb(h, a=255):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)

def gradient(w, h, top, bottom):
    t, b = rgb(top), rgb(bottom)
    col = Image.new('RGBA', (1, h))
    for y in range(h):
        k = y / max(1, h - 1)
        col.putpixel((0, y), tuple(int(t[i] + (b[i] - t[i]) * k) for i in range(4)))
    return col.resize((w, h))

def mask(size, box, r, ellipse=False):
    m = Image.new('L', size, 0)
    d = ImageDraw.Draw(m)
    if ellipse: d.ellipse(box, fill=255)
    else: d.rounded_rectangle(box, r, fill=255)
    return m

def block(w, h, r, top, bottom, edge=None, edge_w=6, lip=0, lip_color=None, gloss=True, ellipse=False):
    """A volumetric element: lip below, gradient face, inner edge and a light line on top."""
    W, H, r, edge_w, lip = w * S, h * S, r * S, edge_w * S, lip * S
    img = Image.new('RGBA', (W, H + lip), (0, 0, 0, 0))
    if lip:
        img.paste(Image.new('RGBA', img.size, rgb(lip_color or edge)), (0, 0),
                  mask(img.size, (0, lip, W - 1, H + lip - 1), r, ellipse))
    face = gradient(W, H, top, bottom)
    if gloss:
        shine = Image.new('RGBA', (W, H), (255, 255, 255, 0))
        a = mask((W, H), (edge_w, edge_w, W - edge_w, H - edge_w), max(1, r - edge_w), ellipse)
        b = Image.new('L', (W, H), 0)
        b.paste(a, (0, 9 * S))
        from PIL import ImageChops
        shine.putalpha(ImageChops.subtract(a, b).point(lambda v: v * 100 // 255))
        face = Image.alpha_composite(face, shine)
    outer = mask((W, H), (0, 0, W - 1, H - 1), r, ellipse)
    if edge:
        framed = Image.new('RGBA', (W, H), rgb(edge))
        framed.paste(face, (0, 0), mask((W, H), (edge_w, edge_w, W - 1 - edge_w, H - 1 - edge_w), max(1, r - edge_w), ellipse))
        face = framed
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0))
    layer.paste(face, (0, 0), outer)
    img.alpha_composite(layer)
    return img

def save(img, name):
    img.resize((img.width // S, img.height // S), Image.LANCZOS).save(f'{OUT}/{name}.png')

def canvas(w, h):
    return Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0))

STYLES = {'green': ('#68E239', '#34C739', '#1E8A1E'), 'blue': ('#43C9FC', '#1BA2FC', '#0B6FD0'),
          'yellow': ('#FFE14A', '#F7B500', '#C47A00'), 'red': ('#FF5A68', '#D10111', '#8A0010'),
          'purple': ('#B35BFF', '#8A24E8', '#5A12A0'), 'orange': ('#FFB04A', '#E0621A', '#9A3A08')}

def button(name, style, w, h, r=46, lip=12):
    t, b, e = STYLES[style]
    save(block(w, h, min(r, h // 2), t, b, e, 6, lip, e), name)

os.makedirs(OUT, exist_ok=True)
button('btn_level', 'green', 667, 216, 60, 14)
button('btn_next', 'green', 650, 200)
button('btn_continue', 'green', 410, 180)
button('btn_home', 'blue', 410, 180)
button('btn_wide_blue', 'blue', 600, 180)
button('btn_wide_green', 'green', 600, 160)
button('btn_price', 'green', 306, 140, 40)
button('btn_card_blue', 'blue', 292, 100, 32, 8)
button('btn_card_yellow', 'yellow', 292, 100, 32, 8)
button('pill_hard', 'purple', 304, 84, 42, 6)
button('pill_super', 'red', 400, 84, 42, 6)
for key in ('red', 'yellow', 'green', 'purple'):
    button(f'tile_{key}', key, 176, 176, 42, 8)

save(block(1067, 1230, 90, '#4A46E6', '#3833D0', '#1A20C8', 26, 20, '#0A0A6A'), 'popup_settings')
save(block(1067, 1360, 90, '#4A46E6', '#3833D0', '#1A20C8', 26, 20, '#0A0A6A'), 'popup_wrecked')
save(block(927, 680, 60, '#4A4AF0', '#2525BB', '#2A24A8', 8, gloss=False), 'inner_settings')
save(block(927, 730, 60, '#4A4AF0', '#2525BB', '#2A24A8', 8, gloss=False), 'inner_wrecked')
save(block(808, 190, 60, '#FFE14A', '#FDC41C', '#E59A12', 8, 14, '#B86E08'), 'ribbon')
save(block(847, 160, 44, '#4FC0FF', '#2A86F0', '#1B62C8', 6, 8), 'row_setting')
save(block(1079, 260, 56, '#4E6CFF', '#2A3FE0', '#1A20A8', 8, 12), 'row_upgrade')
save(block(1179, 400, 4, '#4E6CFF', '#2A3FE0', '#1A20A8', 4), 'header')
save(block(286, 94, 47, '#4E6CFF', '#2A3FE0', '#1A20A8', 6, 6), 'coin_plate')
save(block(320, 260, 60, '#2E2A8C', '#1B1860', '#4A46E6', 10, 10, '#0A0A4A'), 'time_plaque')
save(block(1000, 200, 56, '#2E2A8C', '#1B1860', '#4A46E6', 10, 10, '#0A0A4A'), 'armor_panel')
save(block(340, 300, 56, '#57B8FF', '#2166D8', '#164A9E', 8, 12), 'card_garage')
save(block(340, 300, 56, '#FFB04A', '#E0621A', '#9A3A08', 8, 12), 'card_daily')
save(block(740, 236, 70, '#3C7BFF', '#2A3FE0', '#1A20A8', 8, 12), 'play_base')
save(block(234, 112, 56, '#7CF04A', '#2CB52C', '#1E8A1E', 6, gloss=False), 'toggle_on')
save(block(234, 112, 56, '#2A2AA0', '#1C1C7A', '#14145A', 6, gloss=False), 'toggle_off')
save(block(92, 92, 46, '#FFFFFF', '#D8DCF0', '#A8ACC8', 4, 4, ellipse=True), 'knob')

# progress bars: track and fill drawn at the size they are used
def bar(name, w, h, track=True, top='#17134A', bottom='#17134A', edge='#FFD43A'):
    save(block(w, h, h // 2, top, bottom, edge if track else None, 6, gloss=not track), name)
bar('bar_safe', 880, 76); bar('fill_safe', 860, 56, False, '#8CFF4A', '#34C739')
bar('bar_armor', 908, 62, True, edge='#4A46E6'); bar('fill_armor', 892, 46, False, '#8CFF4A', '#34C739')
bar('bar_wrecked', 707, 70); bar('fill_wrecked', 687, 50, False, '#FFE14A', '#F7B500')
bar('bar_row', 440, 52, True, edge='#1A20A8'); bar('fill_row', 428, 40, False, '#FFE14A', '#F7B500')
save(block(1014, 134, 67, '#0E1238', '#0E1238', '#FDB81C', 18, 8, '#9A5A08', gloss=False), 'bar_loading')
bar('fill_loading', 970, 90, False, '#8CFF2A', '#2FD000')

def gear(size, color, teeth=8):
    img = canvas(size, size); d = ImageDraw.Draw(img); c = size * S / 2
    pts = []
    for i in range(teeth * 4):
        a = i / (teeth * 4) * math.tau
        rr = c * (0.98 if i % 4 in (0, 1) else 0.74)
        pts.append((c + rr * math.cos(a), c + rr * math.sin(a)))
    d.polygon(pts, fill=color)
    d.ellipse((c * 0.68, c * 0.68, c * 1.32, c * 1.32), fill=(0, 0, 0, 0))
    return img

save(gear(300, (143, 123, 255, 45)), 'gear_bg')
save(gear(96, (255, 255, 255, 255)), 'icon_gear')

def coin(size):
    img = block(size, size, size // 2, '#FFE14A', '#F59A00', '#C47A00', 8, ellipse=True)
    g = gear(int(size * 0.55), (160, 90, 0, 255))
    img.alpha_composite(g, ((img.width - g.width) // 2, (img.height - g.height) // 2))
    return img
save(coin(130), 'coin')

pile = canvas(720, 620)
for x, y, s in [(40, 330, 230), (440, 330, 230), (140, 200, 250), (330, 210, 250), (240, 330, 270), (230, 60, 260)]:
    pile.alpha_composite(coin(s), (x * S, y * S))
save(pile, 'coins_pile')

def round_button(name, size, top, bottom, edge, stroke=8):
    return block(size, size, size // 2 if name == 'close' else 56, top, bottom, edge, stroke, 10, '#14145A')

img = round_button('round', 170, '#5B6BFF', '#3340D8', '#1A20A8'); save(img, 'btn_round')
img = round_button('close', 150, '#F03244', '#D10111', '#FFFFFF', 9)
d = ImageDraw.Draw(img); a, b = 48 * S, 102 * S
d.line((a, a, b, b), fill='white', width=22 * S); d.line((a, b, b, a), fill='white', width=22 * S)
save(img, 'btn_close')

img = canvas(96, 96); d = ImageDraw.Draw(img)
for x in (20, 56): d.rounded_rectangle((x * S, 12 * S, (x + 22) * S, 84 * S), 8 * S, fill='white')
save(img, 'icon_pause')

img = canvas(150, 150); d = ImageDraw.Draw(img)
def P(*v): return [i * S for i in v]
d.polygon(P(12, 68, 75, 14, 138, 68), fill='white')
d.rectangle(P(28, 66, 122, 138), fill='white')
d.rectangle(P(52, 90, 98, 138), fill=(33, 102, 216, 255))
for y in (100, 114, 128): d.line(P(52, y, 98, y), fill='white', width=5 * S)
save(img, 'icon_garage')

img = canvas(150, 150); d = ImageDraw.Draw(img)
d.rounded_rectangle(P(22, 66, 128, 138), 10 * S, fill='white')
d.rounded_rectangle(P(12, 44, 138, 72), 10 * S, fill='white')
d.rectangle(P(66, 44, 84, 138), fill=(224, 98, 26, 255))
d.ellipse(P(38, 12, 76, 46), outline='white', width=10 * S); d.ellipse(P(74, 12, 112, 46), outline='white', width=10 * S)
save(img, 'icon_gift')

def glow(name, w, h, color, alpha):
    img = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(img).ellipse((w * 0.15, h * 0.15, w * 0.85, h * 0.85), fill=rgb(color, alpha))
    img.filter(ImageFilter.GaussianBlur(min(w, h) * 0.1)).save(f'{OUT}/{name}.png')
glow('glow', 900, 640, '#6AA8FF', 110)
save(block(760, 200, 100, '#6A66F0', '#2A2698', '#8C88FF', 8, 18, '#161270', ellipse=True), 'pedestal')

def radial(name, inner, outer, w=295, h=639):
    i, o = rgb(inner), rgb(outer); img = Image.new('RGBA', (w, h))
    px = img.load()
    for y in range(h):
        for x in range(w):
            k = min(1, math.hypot((x - w / 2) / (w * 0.8), (y - h * 0.4) / (h * 0.6)))
            px[x, y] = tuple(int(i[c] + (o[c] - i[c]) * k) for c in range(4))
    img.save(f'{OUT}/{name}.png')
radial('bg_loading', '#4416E6', '#1E1188')
gradient(64, 640, '#3A3287', '#26235C').save(f'{OUT}/bg_screen.png')

vig = Image.new('RGBA', (295, 639), rgb('#26235C', 0)); px = vig.load()
for y in range(639):
    k = max(0, 1 - y / 220) * 0.8 + max(0, (y - 420) / 219) * 0.75
    for x in range(295): px[x, y] = (38, 35, 92, int(min(1, k) * 255))
vig.save(f'{OUT}/vignette.png')
Image.new('RGBA', (8, 8), (255, 255, 255, 255)).save(f'{OUT}/white.png')
# ---------------------------------------------------------------- glossy art
# The shapes above fix the sizes; wherever a painted source exists it replaces the flat drawing.
# Sources: Block Out's UI (Tools/ui_source) and the pictures of the design (Assets/Game/Art/UI/Art).
SRC = 'Tools/ui_source'
ART = 'Assets/Game/Art/UI/Art'

def source(name, path=SRC):
    """A painted element without its soft outer shadow."""
    im = Image.open(f'{path}/{name}.png').convert('RGBA')
    box = im.getchannel('A').point(lambda v: 255 if v > 190 else 0).getbbox()
    return im.crop(box)

def nine(im, w, h, left, bottom, right, top, k=None):
    """Nine-slice resize: corners keep their shape, scaled by k."""
    k = k or h / im.height
    left, right = [min(v, int(im.width * 0.49)) for v in (left, right)]
    top, bottom = [min(v, int(im.height * 0.49)) for v in (top, bottom)]
    xs, ys = [0, left, im.width - right, im.width], [0, top, im.height - bottom, im.height]
    dx = [0, round(left * k), w - round(right * k), w]
    dy = [0, round(top * k), h - round(bottom * k), h]
    out = Image.new('RGBA', (w, h))
    for i in range(3):
        for j in range(3):
            size = (dx[i + 1] - dx[i], dy[j + 1] - dy[j])
            if size[0] > 0 and size[1] > 0:
                out.paste(im.crop((xs[i], ys[j], xs[i + 1], ys[j + 1])).resize(size, Image.LANCZOS), (dx[i], dy[j]))
    return out

def size_of(name):
    return Image.open(f'{OUT}/{name}.png').size

def skin(target, name, borders=(0, 0, 0, 0), k=None):
    w, h = size_of(target)
    im = source(name)
    scale = k if k is None or k > 0 else None
    nine(im, w, h, *borders, k=scale).save(f'{OUT}/{target}.png')

def fit(im, w, h):
    im = im.copy()
    k = min(w / im.width, h / im.height)
    im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
    out = Image.new('RGBA', (w, h))
    out.alpha_composite(im, ((w - im.width) // 2, (h - im.height) // 2))
    return out

skin('btn_level', 'level_button', (90, 80, 90, 70))
for n in ('btn_next', 'btn_continue', 'btn_wide_green', 'btn_price'):
    skin(n, 'button_green', (95, 95, 95, 75))
for n in ('btn_home', 'btn_wide_blue', 'btn_card_blue'):
    skin(n, 'button_blue', (95, 85, 95, 75))
skin('btn_card_yellow', 'play_button_yellow', (60, 55, 60, 50))
skin('pill_hard', 'level_dificalty_purpure', (45, 0, 45, 0))
skin('pill_super', 'level_dificalty_red', (45, 0, 45, 0))
skin('play_base', 'level_button_base', (100, 90, 100, 80))
for n in ('popup_settings', 'popup_wrecked'):
    skin(n, 'panel', (140, 150, 140, 170), 0.95)
for n in ('inner_settings', 'inner_wrecked'):
    skin(n, 'inner_panel', (90, 90, 90, 90), 1.0)
skin('ribbon', 'ribbon', (150, 0, 150, 0))
skin('row_setting', 'row', (80, 0, 80, 0))
skin('header', 'panel', (140, 150, 140, 170), 0.6)
skin('row_upgrade', 'panel', (140, 150, 140, 170), 0.5)
skin('time_plaque', 'panel', (140, 150, 140, 170), 0.5)
skin('armor_panel', 'panel', (140, 150, 140, 170), 0.42)
for n in ('bar_safe', 'bar_armor', 'bar_wrecked', 'bar_row', 'bar_loading'):
    skin(n, 'bar_track', (72, 0, 72, 0))
for n in ('fill_safe', 'fill_armor', 'fill_loading'):
    skin(n, 'bar_fill', (46, 0, 46, 0))

def recolor(im, hue):
    h, s, v = im.convert('RGB').convert('HSV').split()
    out = Image.merge('HSV', (Image.new('L', im.size, hue), s, v)).convert('RGBA')
    out.putalpha(im.getchannel('A'))
    return out

for n in ('fill_wrecked', 'fill_row'):
    w, h = size_of(n)
    recolor(nine(source('bar_fill'), w, h, 46, 0, 46, 0), 31).save(f'{OUT}/{n}.png')

for target, name in (('btn_close', 'close_button'), ('btn_round', 'round_button'), ('coin_plate', 'coin_plate'),
                     ('toggle_on', 'toggle_on'), ('toggle_off', 'toggle_off')):
    w, h = size_of(target)
    source(name).resize((w, h), Image.LANCZOS).save(f'{OUT}/{target}.png')
# the painted toggles carry their own knob
Image.new('RGBA', (92, 92)).save(f'{OUT}/knob.png')
fit(source('icon_settings'), 96, 96).save(f'{OUT}/icon_gear.png')
for n in ('icon_sound', 'icon_music', 'icon_haptic'):
    fit(source(n), 96, 96).save(f'{OUT}/{n}.png')

gear_coin = source('gearcoin')
fit(gear_coin, 130, 130).save(f'{OUT}/coin.png')
fit(Image.open(f'{ART}/coins.png').convert('RGBA'), 720, 620).save(f'{OUT}/coins_pile.png')

def card(target, name, picture):
    """A menu card of Block Out with its picture painted over and ours on top."""
    im = Image.open(f'{SRC}/{name}.png').convert('RGBA')
    px = im.load()
    x0, x1 = 86, 431
    for y in range(68, 391):
        a, b = px[x0, y], px[x1, y]
        for x in range(x0 + 1, x1):
            k = (x - x0) / (x1 - x0)
            px[x, y] = tuple(round(a[c] + (b[c] - a[c]) * k) for c in range(4))
    patch = im.crop((x0, 68, x1, 391)).filter(ImageFilter.GaussianBlur(3))
    im.paste(patch, (x0, 68))
    box = im.getchannel('A').point(lambda v: 255 if v > 190 else 0).getbbox()
    im = im.crop(box)
    im = im.resize((340, round(im.height * 340 / im.width)), Image.LANCZOS)
    im.alpha_composite(fit(picture, 262, 240), (39, 34))
    im.save(f'{OUT}/{target}.png')

car = Image.open(f'{ART}/car.png').convert('RGBA')
card('card_garage', 'card_daily', car.crop(car.getbbox()))
coins = Image.open(f'{ART}/coins.png').convert('RGBA')
card('card_daily', 'card_travel', coins.crop(coins.getchannel('A').point(lambda v: 255 if v > 190 else 0).getbbox()))

source('background').convert('RGB').resize((295, 639), Image.LANCZOS).save(f'{OUT}/bg_screen.png')
for n in ('you_win', 'rays', 'confetti'):
    Image.open(f'{SRC}/{n}.png').save(f'{OUT}/{n}.png')
for n in ('icon_garage', 'icon_gift'):
    if os.path.exists(f'{OUT}/{n}.png'): os.remove(f'{OUT}/{n}.png')
print(len(os.listdir(OUT)), 'sprites')
