// UI kit of ARMOR RUSH. Every element is plain data, so the same screens are drawn
// by the HTML preview (render.js) and by the Figma plugin (figma_backend.js).
// Coordinates are px of the 1179x2556 design frame, x/y = top-left corner.
'use strict';

const fs = require('fs');
const path = require('path');

const W = 1179, H = 2556;

// The "Steel & Hazard" style of the game: cut corners, riveted armour plates, warning stripes.
// Palettes are [top, bottom, edge, text outline]; the keys name the role the colour had first.
const PAL = {
  green: ['#FFB43A', '#F26A0A', '#9A3A00', '#6E2600'], // main action: engine orange
  blue: ['#3FE0D0', '#0E9FB0', '#06606E', '#054650'], // reward video / info: teal
  yellow: ['#FFDC4A', '#EFA600', '#9C6500', '#6A3E00'],
  red: ['#FF6168', '#CF1B2B', '#7E0A18', '#5A0510'],
  purple: ['#A98BFF', '#6543D8', '#392288', '#241260'],
  orange: ['#E8793A', '#B84716', '#6E2506', '#4A1602'],
  indigo: ['#5C6A8E', '#38425F', '#1B2135', '#12162A'],
  navy: ['#46516F', '#29314C', '#141929', '#0E1120'],
  cream: ['#EEF2FA', '#C3CDE2', '#66749A', '#2A3350'],
  grey: ['#9AA2B6', '#6C748A', '#434A5E', '#2C3142'],
};

const INK = '#141728';
const NAVY_TEXT = '#1C2440';
const TEXT_OUTLINE = INK;

const poly = (x, y, w, h, pts, o = {}) => ({ t: 'poly', x, y, w, h, pts, ...o });
/** Corners cut at 45 degrees - the basic shape of the style. */
function cutPoints(w, h, c) {
  const k = Math.max(0, Math.min(c, w / 2, h / 2));
  return [[k, 0], [w - k, 0], [w, k], [w, h - k], [w - k, h], [k, h], [0, h - k], [0, k]]
    .filter((p, i, all) => { const q = all[(i + all.length - 1) % all.length]; return Math.abs(p[0] - q[0]) + Math.abs(p[1] - q[1]) > 0.01; });
}
const cut = (x, y, w, h, c, o = {}) => poly(x, y, w, h, cutPoints(w, h, c), o);

const box = (x, y, w, h, o = {}) => {
  if (o.ellipse || !o.r || o.r < 8) return { t: 'box', x, y, w, h, ...o };
  const { r, ...rest } = o;
  return cut(x, y, w, h, Math.min(r * 0.62, h * 0.34, w * 0.34), rest);
};
const oval = (x, y, w, h, o = {}) => ({ t: 'box', x, y, w, h, ellipse: true, ...o });
const img = (key, x, y, w, h, o = {}) => ({ t: 'img', key, x, y, w, h, ...o });
/** A picture from art/ when there is one, otherwise the vector icon from icons.js. */
const icon = (name, x, y, w, h = w, o = {}) => (fs.existsSync(path.join(__dirname, 'art', `${name}.png`))
  ? img(name, x, y, w, h, o) : { t: 'icon', name, x, y, w, h, ...o });
const group = (name, ...kids) => ({ t: 'group', name, kids: kids.flat(Infinity).filter(Boolean) });

/** Centred text by default: x/w describe the box the line is centred in. */
const text = (s, x, y, w, size, o = {}) => ({
  t: 'text', s: String(s), x, y, w, size,
  color: '#FFFFFF', outline: TEXT_OUTLINE, ow: Math.max(3, Math.round(size / 13)),
  drop: Math.max(2, Math.round(size / 11)), align: 'center', ...o,
});
const plain = (s, x, y, w, size, color, o = {}) => text(s, x, y, w, size, { color, ow: 0, drop: 0, ...o });

const rivet = (cx, cy, r = 10) => group('rivet',
  oval(cx - r, cy - r + 3, r * 2, r * 2, { fill: INK, a: 0.55 }),
  oval(cx - r, cy - r, r * 2, r * 2, { fill: ['#F4F8FF', '#8C98B8'] }),
);

/** Clips a polygon to the vertical band x0..x1. */
function clipX(pts, x0, x1) {
  const half = (list, inside, at) => list.flatMap((p, i) => {
    const q = list[(i + 1) % list.length];
    const cross = () => { const k = (at - p[0]) / (q[0] - p[0]); return [at, p[1] + (q[1] - p[1]) * k]; };
    if (inside(p)) return inside(q) ? [p] : [p, cross()];
    return inside(q) ? [cross()] : [];
  });
  return half(half(pts, (p) => p[0] >= x0, x0), (p) => p[0] <= x1, x1);
}

/** A warning band: yellow strip with slanted dark stripes. */
function hazard(x, y, w, h, o = {}) {
  const step = o.step ?? Math.max(34, h * 1.5);
  const stripes = [];
  for (let sx = -h; sx < w; sx += step) {
    const pts = clipX([[sx, h], [sx + h, 0], [sx + h + step / 2, 0], [sx + step / 2, h]], 0, w);
    if (pts.length > 2) stripes.push(poly(x, y, w, h, pts, { fill: '#241E26' }));
  }
  return group('hazard', poly(x, y, w, h, [[0, 0], [w, 0], [w, h], [0, h]], { fill: ['#FFD93A', '#F2A900'] }), stripes);
}

/** An armour plate: dark lip below, gradient face with cut corners, bevel line and a top glare. */
function vol(x, y, w, h, pal, o = {}) {
  const [top, bottom, edge] = typeof pal === 'string' ? PAL[pal] : pal;
  const c = o.cut ?? Math.min((o.r ?? 46) * 0.62, h * 0.3, w * 0.3);
  const lip = o.lip ?? 12, ew = o.edgeW ?? 6;
  return group(o.name || 'plate',
    cut(x, y + lip, w, h, c, { fill: edge, shadow: o.noShadow ? null : { dy: 8, blur: 18, a: 0.4 } }),
    cut(x, y, w, h, c, { fill: [top, bottom], stroke: { c: o.edge || edge, w: ew } }),
    cut(x + ew + 3, y + ew + 3, w - 2 * ew - 6, h - 2 * ew - 6, Math.max(0, c - ew), { stroke: { c: '#FFFFFF', w: 3 }, a: 0.28 }),
    o.gloss === false ? null : cut(x + ew + 10, y + ew + 9, w - 2 * ew - 20, Math.min(h * 0.24, 40),
      Math.max(0, Math.min(c - ew - 4, 18)), { fill: '#FFFFFF', a: o.glossA ?? 0.16 }),
  );
}

/** The reward video mark of the buttons: flat, so it stays crisp at any size. */
const playBadge = (x, y, s, ink) => group('play video',
  cut(x, y + s * 0.1 + 5, s, s * 0.8, s * 0.2, { fill: ink }),
  cut(x, y + s * 0.1, s, s * 0.8, s * 0.2, { fill: ['#FFFFFF', '#D9E2F4'], stroke: { c: ink, w: 4 } }),
  poly(x + s * 0.36, y + s * 0.28, s * 0.36, s * 0.44, [[0, 0], [s * 0.36, s * 0.22], [0, s * 0.44]], { fill: ink }),
);

function button(x, y, w, h, color, label, size, o = {}) {
  const pal = PAL[color];
  const iw = o.icon ? size * 1.15 : 0;
  const label2 = o.sub;
  const ty = y + (h - size * 1.25) / 2 - (label2 ? size * 0.3 : 0) - 2;
  // Approximate Nunito Black advance, enough to centre "icon + label" as one block.
  const tw = Math.min(w - 40 - iw, label.length * size * 0.62);
  const left = x + (w - (tw + iw + (o.icon ? 16 : 0))) / 2;
  const big = h >= 140 && w >= 540;
  return group(o.name || `button ${label}`,
    vol(x, y, w, h, color, { cut: o.cut ?? Math.min(34, h * 0.26), lip: o.lip ?? Math.min(16, h * 0.11) }),
    big ? [rivet(x + 36, y + h / 2, 9), rivet(x + w - 36, y + h / 2, 9)] : null,
    o.icon === 'playAd' ? playBadge(left, y + (h - iw) / 2 - 2, iw, pal[3])
      : o.icon ? icon(o.icon, left, y + (h - iw) / 2 - 2, iw) : null,
    o.icon
      ? text(label, left + iw + 16, ty, tw, size, { outline: pal[3] })
      : text(label, x, ty, w, size, { outline: pal[3] }),
    label2 ? text(label2, x, ty + size * 1.08, w, size * 0.5, { outline: pal[3] }) : null,
  );
}

function plate(x, y, value, kind = 'coin', o = {}) {
  const w = o.w ?? (o.plus ? 320 : 270);
  return group(`${kind} plate`,
    vol(x + 50, y + 18, w, 94, 'navy', { cut: 28, lip: 8 }),
    text(value, x + 128, y + 31, w - (o.plus ? 155 : 90), 50),
    kind === 'coin' ? img('coin', x, y, 130, 130) : icon(kind, x, y, 130),
    o.plus ? group('plus', vol(x + w - 25, y + 30, 68, 64, 'green', { cut: 17, lip: 6, gloss: false }),
      text('+', x + w - 25, y + 20, 68, 62, { outline: PAL.green[3] })) : null,
  );
}

/** The 12-corner cross of the close button, centred on cx, cy. */
function crossShape(cx, cy, r, t) {
  const base = [[-t, -r], [t, -r], [t, -t], [r, -t], [r, t], [t, t], [t, r], [-t, r], [-t, t], [-r, t], [-r, -t], [-t, -t]];
  const k = Math.SQRT1_2;
  const turned = base.map(([x, y]) => [(x - y) * k, (x + y) * k]);
  const min = Math.min(...turned.map((p) => p[0]));
  return poly(cx + min, cy + min, -2 * min, -2 * min, turned.map(([x, y]) => [x - min, y - min]),
    { fill: '#FFFFFF', stroke: { c: PAL.red[3], w: 5 } });
}

const closeButton = (x, y) => group('close',
  vol(x + 4, y + 6, 132, 128, 'red', { cut: 34, lip: 11 }),
  crossShape(x + 70, y + 70, 44, 13),
);

const roundButton = (x, y, ic, o = {}) => group(`round ${ic}`,
  vol(x, y, 160, 160, o.pal || 'indigo', { cut: 40, lip: 10 }),
  icon(ic, x + 28, y + 28, 104),
  o.dot ? redDot(x + 112, y - 18, o.dot) : null,
);

const redDot = (x, y, label = '!') => group('badge',
  cut(x, y, 70, 68, 22, { fill: ['#FF5A68', '#CF1B2B'], stroke: { c: '#FFFFFF', w: 5 }, shadow: { dy: 4, blur: 6, a: 0.4 } }),
  text(label, x, y + 9, 70, 40, { outline: PAL.red[3], ow: 3 }),
);

/** Entry point on a screen edge: a riveted tile with its name on a tag below. */
const sideCard = (x, y, ic, caption, pal, o = {}) => group(`entry ${caption}`,
  vol(x, y, 190, 180, pal, { cut: 40 }),
  icon(ic, x + 25, y + 16, 140),
  cut(x - 18, y + 164, 226, 54, 17, { fill: ['#2C3654', '#171D32'], stroke: { c: '#8794B8', w: 4 } }),
  text(caption, x - 30, y + 169, 250, 32),
  o.dot ? redDot(x + 140, y - 20, o.dot) : null,
);

/** Title plate: a pointed orange sign with warning stripes at both ends. */
function ribbon(title, y, o = {}) {
  const x = 150, w = 880, h = 178, tip = 58;
  const sign = (dx, dy, dw, dh, t, extra) => poly(x + dx, y + dy, dw, dh,
    [[t, 0], [dw - t, 0], [dw, dh / 2], [dw - t, dh], [t, dh], [0, dh / 2]], extra);
  const size = o.size || 86;
  return group('title plate',
    sign(0, 20, w, h, tip, { fill: INK, shadow: { dy: 10, blur: 20, a: 0.45 } }),
    sign(0, 4, w, h, tip, { fill: ['#E9EFFC', '#7C89AC'], stroke: { c: INK, w: 6 } }),
    sign(18, 18, w - 36, h - 28, tip - 8, { fill: PAL.green.slice(0, 2), stroke: { c: PAL.green[2], w: 5 } }),
    hazard(x + 76, y + 24, 46, h - 40, { step: 52 }),
    hazard(x + w - 122, y + 24, 46, h - 40, { step: 52 }),
    text(title, x + 120, y + 4 + (h - size * 1.25) / 2 - 2, w - 240, size, { outline: PAL.green[3], ow: 9 }),
  );
}

const dim = (a = 0.84) => box(0, 0, W, H, { fill: '#080A14', a, name: 'dim' });

/** Popup body: a riveted steel frame, a dark inner plate, the title sign and close button. */
const popup = (y, h, title, o = {}) => group(`popup ${title}`,
  vol(54, y, 1071, h, ['#8E9CBC', '#465273', '#171C2E'], { cut: 76, lip: 22, gloss: false }),
  cut(106, y + 134, 967, h - 186, 46, { fill: ['#2C3654', '#171D32'], stroke: { c: '#111526', w: 7 } }),
  hazard(180, y + h - 38, 819, 24),
  [[82, y + 150], [82, y + h / 2], [82, y + h - 96], [1097, y + 150], [1097, y + h / 2], [1097, y + h - 96]].map(([cx, cy]) => rivet(cx, cy, 12)),
  ribbon(title, y - 92, o),
  o.noClose ? null : closeButton(990, y - 62),
);

function progress(x, y, w, h, k, color = 'green', label) {
  const fill = { green: ['#FFC04A', '#F2690A'], yellow: ['#FFE14A', '#F2A200'], purple: ['#B79BFF', '#6543D8'], blue: ['#5CF0E0', '#0E9FB0'] }[color];
  const inner = h - 16, c = h * 0.3;
  return group('progress',
    cut(x, y, w, h, c, { fill: '#0F1322', stroke: { c: '#8794B8', w: 5 } }),
    k > 0 ? cut(x + 8, y + 8, Math.max(inner, (w - 16) * Math.min(1, k)), inner, c - 5, { fill }) : null,
    k > 0 ? box(x + 8 + c, y + 12, Math.max(0, (w - 16) * Math.min(1, k) - 2 * c), inner * 0.22, { fill: '#FFFFFF', a: 0.3 }) : null,
    label ? text(label, x, y + (h - h * 0.62 * 1.25) / 2 - 1, w, Math.round(h * 0.62)) : null,
  );
}

const pill = (x, y, w, h, color, label, size, o = {}) => group(`tag ${label}`,
  cut(x, y + 6, w, h, h * 0.34, { fill: PAL[color][2] }),
  cut(x, y, w, h, h * 0.34, { fill: [PAL[color][0], PAL[color][1]], stroke: { c: o.edge || '#E4EBFA', w: 4 } }),
  text(label, x, y + (h - size * 1.25) / 2 - 1, w, size, { outline: PAL[color][3] }),
);

/** Discount badge: a hexagon nut. */
function seal(x, y, s, label, color = 'red', rot = -12) {
  const hex = (k) => {
    const side = s * k;
    return poly(x + (s - side) / 2, y + (s - side) / 2, side, side,
      [[0.25, 0.04], [0.75, 0.04], [1, 0.5], [0.75, 0.96], [0.25, 0.96], [0, 0.5]].map(([a, b]) => [a * side, b * side]),
      k === 1 ? { fill: '#FFFFFF', stroke: { c: INK, w: 5 }, shadow: { dy: 8, blur: 12, a: 0.45 } } : { fill: [PAL[color][0], PAL[color][1]] });
  };
  return group(`badge ${label}`, hex(1), hex(0.84), text(label, x - 20, y + s / 2 - s * 0.17, s + 40, Math.round(s * 0.27), { outline: PAL[color][3], rot }));
}

/** Reward tile: icon with an amount under it. */
const reward = (x, y, s, ic, amount, o = {}) => group(`reward ${amount}`,
  cut(x, y, s, s, s * 0.17, { fill: o.fill || ['#EEF2FA', '#B9C4DC'], stroke: { c: o.edge || '#5C6990', w: 6 } }),
  ic === 'coins' ? img('coins', x + s * 0.04, y - s * 0.04, s * 0.92, s * 0.92)
    : icon(ic, x + s * 0.14, y + s * 0.07, s * 0.72),
  text(amount, x - 20, y + s * 0.68, s + 40, Math.round(s * 0.23)),
);

const serviceLayers = () => group('service (do not export)',
  box(0, 0, W, 118, { fill: '#FFFFFF', a: 0, name: 'SafeArea' }),
  box(0, 2380, W, 176, { fill: '#000000', a: 0.4, name: 'AdsBanner' }),
  plain('ADS BANNER', 0, 2440, W, 44, '#7C86A6'),
);

/** Dusk over asphalt: faint chevrons running up the screen. */
const flatBg = (top = '#333A5C', bottom = '#161A2C') => group('background',
  box(0, 0, W, H, { fill: [top, bottom] }),
  [420, 820, 1220, 1620, 2020, 2420].map((y) => poly(0, y - 250, W, 400,
    [[0, 250], [W / 2, 0], [W, 250], [W, 400], [W / 2, 150], [0, 400]], { fill: '#FFFFFF', a: 0.028 })),
);

const roadBg = (shade = 0.25) => group('background',
  img('road', 0, 0, W, H, { fit: 'cover' }),
  box(0, 0, W, H, { fill: '#171B30', a: shade }),
);

/** Header of a full screen: title, balances, close. */
const header = (title, o = {}) => group('header',
  box(0, 0, W, 396, { fill: ['#56628A', '#333D5E'] }),
  box(0, 384, W, 12, { fill: INK }),
  hazard(0, 396, W, 26),
  box(0, 422, W, 8, { fill: INK, a: 0.7 }),
  [60, W - 60].map((cx) => rivet(cx, 345, 13)),
  text(title, 0, 262, W, o.size || 82),
  plate(40, 130, o.coins || '1 250', 'coin', { plus: true }),
  o.gems === false ? null : plate(450, 130, o.gems || '35', 'gem', { plus: true, w: 250 }),
  closeButton(990, 122),
);

const NAV = [['cart', 'SHOP'], ['car', 'GARAGE'], ['swords', 'BATTLE'], ['map', 'ROAD'], ['trophy', 'RANKS']];
const navBar = (active) => group('nav bar',
  box(0, 2140, W, 240, { fill: ['#4A5577', '#232A44'] }),
  box(0, 2118, W, 6, { fill: INK }),
  hazard(0, 2124, W, 18),
  box(0, 2142, W, 6, { fill: INK }),
  NAV.map(([ic, label], i) => {
    const on = label === active, w = W / 5, x = i * w;
    const size = on ? 168 : 116;
    return group(`tab ${label}`,
      on ? vol(x + 6, 2088, w - 12, 278, 'green', { cut: 50, lip: 8 }) : null,
      i && !on && NAV[i - 1][1] !== active ? box(x - 3, 2180, 6, 170, { fill: INK, a: 0.45 }) : null,
      ic === 'car' ? img('car', x + (w - 150) / 2, 2160, 150, 150) : icon(ic, x + (w - size) / 2, on ? 2112 : 2174, size),
      text(label, x, 2290, w, on ? 42 : 34, { color: on ? '#FFFFFF' : '#B8C2DE', outline: on ? PAL.green[3] : INK }),
    );
  }),
);

module.exports = {
  W, H, PAL, INK, NAVY_TEXT, poly, cut, hazard, rivet, box, oval, img, icon, group, text, plain, vol, button, plate, closeButton,
  roundButton, redDot, sideCard, ribbon, dim, popup, progress, pill, seal, reward, serviceLayers, flatBg, roadBg, header, navBar,
};
