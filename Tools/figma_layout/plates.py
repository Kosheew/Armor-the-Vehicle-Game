#!/usr/bin/env python3
"""Exports the game screens of the Figma file as layouts for Assets/Game/Scripts/Editor/FigmaScreen.cs.

Shapes that lie on each other (lip, face, line, gloss, rivets) become one sprite, and a
sprite whose middle columns are equal is cut to its ends (the Unity side slices it). Only reads the Figma file.
  python3 Tools/figma_layout/plates.py [screen...]      needs pillow and numpy
"""
import base64, io, json, os, subprocess, sys, tempfile
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../..'))
FIGMA = os.environ.get('FIGMA_TOOL', '/Users/macbook/Documents/Racoons-Games-AI/tools/figma.mjs')
FILE = 'https://www.figma.com/design/hQyYYpibeteMZupj24EZd5?node-id=2-50'
SKINS = os.path.join(ROOT, 'Assets/Game/Art/UI/Meta')


def ids(*parts):
    out = set()
    for p in parts:
        if isinstance(p, tuple): out.update(range(p[0], p[1] + 1))
        else: out.add(p)
    return out


# cuts: the first shape of a sprite -> its name; extra: sprites the game swaps in; groups: flat neighbours that move together;
# names: how the builder calls a part; skip: samples, backgrounds and the parts of other screens.
SPEC = {
    'loading': dict(frame='106:2569', skip=ids(2570, 2571), cuts={2574: 'track_90', 2575: 'fill_yellow_72'},
                    names={2576: 'percent', 2577: 'title', 2578: 'tip'}),
    'garage': dict(frame='106:3975', skip=ids(3976, 3977, (4022, 4072)),
                   cuts={3978: 'coin_plate', 3983: 'close', 3987: 'ribbon', 4006: 'card_236', 4009: 'well', 4014: 'track_40',
                         4015: 'fill_orange_26', 4017: 'btn_green_136', 4074: 'btn_orange_190'},
                   groups={4006: ('card', 4021)}, names={3981: 'coins', 4003: 'title', 4011: 'name', 4012: 'level', 4013: 'value',
                                                           4016: 'buy', 4021: 'price', 4073: 'play', 4082: 'play text'},
                   extra={'btn_off_136': ids((4051, 4054)), 'btn_yellow_136': ids((4068, 4071)), 'fill_green_26': ids(4066)}),
    'win': dict(frame='106:4083', skip=ids(4084, 4085),
                cuts={4087: 'ribbon', 4104: 'pill_hard', 4107: 'panel_300', 4114: 'btn_teal_206', 4125: 'btn_orange_190',
                      4135: 'btn_steel_130'},
                groups={4104: ('hard', 4105)},
                names={4103: 'title', 4105: 'hard text', 4111: 'reward', 4112: 'bonus', 4113: 'claim', 4124: 'next', 4133: 'next text',
                       4134: 'home'}),
    'wrecked': dict(frame='106:4140', skip=ids(4141, 4142),
                    cuts={4143: 'popup_1980', 4159: 'hazard', 4184: 'ribbon', 4201: 'close', 4207: 'track_80', 4208: 'fill_green_66',
                          4210: 'panel_160', 4216: 'btn_orange_196', 4228: 'btn_teal_196', 4239: 'btn_green_160',
                          4249: 'btn_steel_140'},
                    names={4200: 'title', 4206: 'survived', 4209: 'cheer', 4214: 'reward', 4215: 'coin revive', 4224: 'coin revive text',
                           4226: 'or', 4227: 'free revive', 4238: 'retry', 4248: 'garage'}),
    'wrecked_no_coins': dict(frame='106:4258', only_extra=True, extra={'btn_off_196': ids((4334, 4337))}),
    'pause': dict(frame='106:4372', skip=ids(4373, 4374, (4440, 4453)),
                  cuts={4375: 'popup_1400', 4391: 'hazard', 4416: 'ribbon', 4433: 'row_170', 4437: 'toggle_on', 4439: 'knob',
                        4455: 'btn_orange_200', 4465: 'btn_red_150'},
                  groups={4433: ('row', 4439)}, names={4432: 'title', 4436: 'label', 4438: 'state', 4454: 'continue', 4464: 'quit',
                                                       4474: 'version'},
                  extra={'toggle_off': ids(4444)}),
    'settings': dict(frame='106:4475', skip=ids(4476, 4477, (4540, 4560)),
                     cuts={4478: 'popup_1200', 4494: 'hazard', 4519: 'ribbon', 4536: 'close', 4562: 'btn_steel_170'},
                     names={4535: 'title', 4561: 'privacy', 4571: 'version'}),
    'hud': dict(frame='117:6280', skip=ids(6281, (6308, 6314)),
                cuts={6283: 'btn_pause', 6288: 'timer_230', 6294: 'coin_plate', 6300: 'track_84', 6301: 'fill_green_70',
                      6304: 'slot_on', 6316: 'armor_220', 6322: 'track_66', 6323: 'fill_green_52'},
                groups={6304: ('slot', 6307)}, names={6291: 'time title', 6292: 'time', 6297: 'coins', 6302: 'safe zone', 6307: 'stacks',
                                                       6320: 'armor title', 6321: 'armor'},
                extra={'slot_off': ids(6311, 6312)}),
    'gates': dict(frame='117:6324', skip=ids((6325, 6346), 6354, 6363, (6383, 6403)),
                  cuts={6350: 'post', 6351: 'knob_gold', 6352: 'post', 6353: 'knob_gold', 6359: 'post', 6360: 'knob_gold', 6361: 'post',
                        6362: 'knob_gold', 6369: 'track_44', 6370: 'fill_yellow_30', 6373: 'btn_teal_150'},
                  names={6348: 'toast text', 6356: 'gate name', 6357: 'gate text', 6365: 'gate name', 6366: 'gate text',
                         6368: 'pick text', 6372: 'reroll'}),
    'boss': dict(frame='117:6404', skip=ids((6405, 6417), 6419, 6420, (6443, 6464)),
                 cuts={6421: 'track_100', 6422: 'fill_red_86', 6426: 'ribbon'}, names={6424: 'boss name', 6442: 'boss title'},
                 extra={'fill_yellow_86': ids(6420), 'fill_red_52': ids(6464)}),
    'hint': dict(frame='117:6465', skip=ids((6466, 6488), 6492, (6495, 6512)), cuts={6490: 'ring', 6491: 'ring_on'},
                 names={6494: 'hint text'}),
    'menu_play': dict(frame='19:2129', skip=ids(2130, 2131, (2170, 2199), 2212, 2213, 2214, 2215, (2216, 2247), 2248,
                                                (2276, 2320), (2324, 2339)),
                      cuts={2133: 'coin_plate_menu', 2140: 'btn_plus', 2161: 'btn_settings', 2200: 'tile_brown', 2206: 'label_dark',
                            2208: 'badge', 2249: 'btn_play', 2271: 'tag_hard'},
                      names={2146: 'coin plate', 2138: 'coins', 2145: 'plus', 2167: 'settings', 2211: 'daily', 2207: 'daily text',
                             2210: 'badge', 2209: 'badge text', 2275: 'play', 2270: 'play text', 2274: 'tag', 2273: 'tag text',
                             2323: 'garage', 2322: 'garage text'}),
    'daily': dict(frame='19:2858', skip=ids(2859, 2860, 2862, (2948, 2993)),
                  cuts={2863: 'popup_1700', 2893: 'hazard_daily', 2912: 'title_daily', 2929: 'close_daily', 2938: 'tile_grey', 2994: 'tile_purple',
                        3004: 'btn_orange_160', 3017: 'btn_teal_130', 3022: 'icon_video'},
                  move={2863: ids((2894, 2911))},
                  names={2927: 'title', 2935: 'close', 2937: 'subtitle', 2947: 'day', 2943: 'day title', 2945: 'day value', 3003: 'day 7',
                         3001: 'day title 7', 3002: 'day value 7', 3016: 'claim', 3015: 'claim text', 3027: 'claim x2',
                         4591: 'next gift'},
                  extra={'tile_yellow': ids((2958, 2961)), 'tile_teal': ids((2967, 2970))}),
}

DUMP = '''
const want=new Set(%s), all=%s, root=await figma.getNodeByIdAsync(%s), o=root.absoluteBoundingBox, rows=[], images={};
const hex=c=>[c.r,c.g,c.b].map(v=>Math.round(v*255).toString(16).padStart(2,"0")).join("");
const box=b=>b?[b.x-o.x,b.y-o.y,b.width,b.height]:null;
const whole=n=>n.name.startsWith("hazard")||n.type==="BOOLEAN_OPERATION";
const num=n=>+n.id.split(":")[1];
async function walk(n,d){
 if(n.visible===false)return;
 const e={d,id:num(n),type:n.type,name:n.name,b:box(n.absoluteBoundingBox),r:box(n.absoluteRenderBounds),o:n.opacity===undefined?1:n.opacity,rot:n.rotation||0};
 const kids="children" in n&&!whole(n);
 e.kids=kids;
 if(n.type==="TEXT"){const f=n.fills[0],s=n.strokes[0],q=n.effects.find(x=>x.type==="DROP_SHADOW");
  Object.assign(e,{text:n.characters,size:n.fontSize,color:hex(f.color),align:n.textAlignHorizontal,stroke:s?n.strokeWeight:0,strokeColor:s?hex(s.color):"000000",shadow:q?q.offset.y:0,shadowColor:q?hex(q.color):"000000"});}
 else if(n.name.startsWith("art ")){e.art=n.name.slice(4);}
 else if(!kids&&(all||want.has(e.id)))images[e.id]=figma.base64Encode(await n.exportAsync({format:"PNG"}));
 rows.push(e);
 if(kids)for(const c of n.children)await walk(c,d+1);
}
for(const c of root.children)await walk(c,1);
return JSON.stringify({rows,images});'''


def fetch(frame, want, everything):
    with tempfile.NamedTemporaryFile('w', suffix='.js', delete=False) as f:
        f.write(DUMP % (json.dumps(sorted(want)), json.dumps(everything), json.dumps(frame)))
    try:
        run = subprocess.run(['node', FIGMA, 'run', f.name, '--file', FILE], capture_output=True, text=True)
    finally:
        os.unlink(f.name)
    if run.returncode: sys.exit(run.stderr or run.stdout)
    data = json.loads(json.loads(run.stdout))
    return data['rows'], {int(k): Image.open(io.BytesIO(base64.b64decode(v))).convert('RGBA') for k, v in data['images'].items()}


def place(row, image):
    """The pixel where a picture starts: exports round the render box outwards."""
    x, y, w, h = row['r']
    return round(x + w / 2 - image.width / 2 + 0.01), round(y + h / 2 - image.height / 2 + 0.01)


def flatten(rows, images):
    spots = [(place(r, images[r['id']]), images[r['id']]) for r in rows if r['r']]
    x0, y0 = min(p[0] for p, _ in spots), min(p[1] for p, _ in spots)
    x1, y1 = max(p[0] + m.width for p, m in spots), max(p[1] + m.height for p, m in spots)
    out = Image.new('RGBA', (x1 - x0, y1 - y0))
    for (x, y), m in spots: out.alpha_composite(m, (x - x0, y - y0))
    return out, [x0, y0, x1 - x0, y1 - y0]


def squeeze(image):
    """Keeps the two ends when the columns between them are the same."""
    a = np.asarray(image).astype(int)
    w, mid = image.width, image.width // 2
    a[..., :3] = a[..., :3] * a[..., 3:] // 255
    same = np.abs(a - a[:, mid:mid + 1]).max(axis=(0, 2)) <= 4
    half = 0
    while mid - half - 1 >= 0 and mid + half + 1 < w and same[mid - half - 1] and same[mid + half + 1]: half += 1
    # A few equal columns stay in the ends, so stretching the middle never blends in what stands beside it.
    border = max(mid - max(half - 4, 0), 2)
    if w - (2 * border + 2) < 40: return image
    out = Image.new('RGBA', (2 * border + 2, image.height))
    out.paste(image.crop((0, 0, border, image.height)), (0, 0))
    out.paste(image.crop((mid, 0, mid + 1, image.height)).resize((2, image.height)), (border, 0))
    out.paste(image.crop((w - border, 0, w, image.height)), (border + 2, 0))
    return out


def linear(image, ground=0.24):
    """White glass over the dimmed road: Figma mixes in gamma, the game in linear space, where the same alpha looks lighter."""
    light = lambda v: ((v + 0.055) / 1.055) ** 2.4
    out = image.copy()
    out.putalpha(image.getchannel('A').point([round(255 * (light(ground + (1 - ground) * a / 255) - light(ground)) / (1 - light(ground))) for a in range(256)]))
    return out


SAVED = {}


def save(name, image):
    if name in SAVED:
        a, b = np.asarray(SAVED[name]).astype(int), np.asarray(image).astype(int)
        if a.shape != b.shape or np.abs(a[..., :] * a[..., 3:] - b * b[..., 3:]).max() > 24 * 255: print('  differs from an earlier', name, a.shape, b.shape)
        return
    SAVED[name] = image
    image.save(os.path.join(SKINS, f'ui_{name}.png'), optimize=True)


def export(screen):
    spec = SPEC[screen]
    skip, cuts, names, groups = spec.get('skip', set()), spec.get('cuts', {}), spec.get('names', {}), spec.get('groups', {})
    extra, move = spec.get('extra', {}), spec.get('move', {})
    rows, images = fetch(spec['frame'], set().union(*extra.values()) if extra else set(), not spec.get('only_extra'))
    by = {r['id']: r for r in rows}
    for name, wanted in extra.items(): save(name, squeeze(flatten([by[i] for i in sorted(wanted) if i in by], images)[0]))
    if spec.get('only_extra'): return print(screen, 'sprites only')

    moved = set().union(*move.values()) if move else set()
    out, plate, start = [], [], None

    def emit(row, kind, parent, box, **more):
        out.append(dict(name=names.get(row['id'], row['name']) if row else more.pop('name'), parent=parent, kind=kind, x=box[0], y=box[1],
                        w=box[2], h=box[3], alpha=1, **more))
        return len(out) - 1

    def flush(parent):
        nonlocal plate, start
        if plate:
            if start is None: sys.exit(f'{screen}: no name for the plate at {plate[0]["id"]} {plate[0]["name"]}')
            image, box = flatten(plate + [by[i] for i in sorted(move.get(start, ())) if i in images], images)
            save(cuts[start], squeeze(linear(image) if cuts[start].startswith('ring') else image))
            emit(None, 'image', parent, box, name=cuts[start], sprite='ui_' + cuts[start])
        plate, start = [], None

    def live(i):
        d = rows[i]['d']
        for r in rows[i + 1:]:
            if r['d'] <= d: return False
            if r['id'] not in skip and ('text' in r or 'art' in r): return True
        return False

    def union(boxes):
        x0, y0 = min(b[0] for b in boxes), min(b[1] for b in boxes)
        return [x0, y0, max(b[0] + b[2] for b in boxes) - x0, max(b[1] + b[3] for b in boxes) - y0]

    def inside(i):
        end = i + 1
        while end < len(rows) and rows[end]['d'] > rows[i]['d']: end += 1
        return end

    def walk(i, end, parent):
        while i < end:
            r = rows[i]
            stop = inside(i)
            if r['id'] in groups and rows[i] is not None:
                name, last = groups[r['id']]
                stop = inside(next(k for k in range(i, end) if rows[k]['id'] == last))
                flush(parent)
                del groups[r['id']]
                box = union([q['b'] for q in rows[i:stop] if not q['kids'] and 'text' not in q])
                walk(i, stop, emit(None, 'node', parent, box, name=name))
            elif r['id'] in skip and not r['kids'] or r['id'] in moved: pass
            elif 'text' in r:
                flush(parent)
                # The game font has no ellipsis glyph.
                r['text'] = r['text'].replace('\u2026', '...')
                emit(r, 'text', parent, r['b'], **{k: r[k] for k in ('text', 'size', 'color', 'align', 'stroke', 'strokeColor', 'shadow', 'shadowColor')})
            elif 'art' in r:
                flush(parent)
                emit(r, 'art', parent, r['b'], sprite=r['art'])
                out[-1]['alpha'] = r['o']
            elif r['kids'] and live(i):
                flush(parent)
                at = emit(r, 'node', parent, union([q['b'] for q in rows[i + 1:stop] if not q['kids'] and q['id'] not in skip and 'text' not in q] or [r['b']]))
                walk(i + 1, stop, at)
                flush(at)
            elif r['kids']: walk(i + 1, stop, parent); i = stop; continue
            else:
                if r['id'] in cuts:
                    flush(parent)
                    start = r['id']
                    walk.start(start)
                plate.append(r)
            i = stop
        if parent >= 0 and rows[end - 1]['d'] and out[parent]['name'] in [g for g in ('card', 'row', 'slot', 'hard')]: flush(parent)

    def set_start(value):
        nonlocal start
        start = value
    walk.start = set_start
    groups = dict(groups)
    walk(0, len(rows), -1)
    flush(-1)
    for n in out: n.update({k: round(n[k], 2) for k in 'xywh'})
    with open(os.path.join(ROOT, f'Tools/figma_layout/{screen}.json'), 'w') as f:
        f.write('{"nodes":[\n' + ',\n'.join(json.dumps(n, ensure_ascii=False) for n in out) + '\n]}\n')
    print(screen, len(out), 'nodes')


def violet(name):
    # Figma draws only the red HARD plate; SUPER HARD is the same plate in violet.
    plate = Image.open(os.path.join(SKINS, name + '.png')).convert('RGBA')
    h, s, v = plate.convert('RGB').convert('HSV').split()
    turned = Image.merge('HSV', (h.point(lambda x: (x + 200) % 256), s, v)).convert('RGB')
    turned.putalpha(plate.getchannel('A'))
    turned.save(os.path.join(SKINS, name.replace('hard', 'super') + '.png'))


if __name__ == '__main__':
    os.makedirs(SKINS, exist_ok=True)
    for key in sys.argv[1:] or SPEC: export(key)
    for name in ('ui_tag_hard', 'ui_pill_hard'): violet(name)
