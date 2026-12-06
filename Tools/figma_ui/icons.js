// Vector icons in the glossy casual style: thick dark outline, two-stop gradients, a white glint.
// Each icon is a 100x100 SVG body; gradients are declared per icon so Figma can import it alone.
'use strict';

const O = '#2A1458'; // outline
const G = {
  gold: ['#FFE96A', '#F59A00'], red: ['#FF7A6A', '#D8101E'], blue: ['#6AD8FF', '#1B6AE8'],
  green: ['#A4F45A', '#26A82A'], purple: ['#D89BFF', '#7A1AD8'], wood: ['#C8803A', '#7A3E14'],
  steel: ['#E8ECFF', '#8890C0'], pink: ['#FFB0D8', '#E8488A'], orange: ['#FFC25A', '#EE5A0A'],
  white: ['#FFFFFF', '#D8DCF8'], dark: ['#5A52A0', '#2E2870'],
};

const s = (fill, extra = '') => `fill="url(#${fill})" stroke="${O}" stroke-width="5" stroke-linejoin="round" stroke-linecap="round" ${extra}`;
const f = (color, extra = '') => `fill="${color}" ${extra}`;
const glint = (d, w = 5) => `<path d="${d}" fill="none" stroke="#FFFFFF" stroke-opacity="0.75" stroke-width="${w}" stroke-linecap="round"/>`;
const rect = (x, y, w, h, r, g, e) => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" ${s(g, e)}/>`;
const circle = (cx, cy, r, g, e) => `<circle cx="${cx}" cy="${cy}" r="${r}" ${s(g, e)}/>`;
const path = (d, g, e) => `<path d="${d}" ${s(g, e)}/>`;

function star(cx, cy, R, r, n) {
  let d = '';
  for (let i = 0; i < n * 2; i++) {
    const a = -Math.PI / 2 + (i * Math.PI) / n, k = i % 2 ? r : R;
    d += `${i ? 'L' : 'M'}${(cx + Math.cos(a) * k).toFixed(1)} ${(cy + Math.sin(a) * k).toFixed(1)}`;
  }
  return d + 'Z';
}

function gear(cx, cy, R, r, n) {
  let d = '';
  for (let i = 0; i < n; i++) {
    const p = (a, k) => `${(cx + Math.cos(a) * k).toFixed(1)} ${(cy + Math.sin(a) * k).toFixed(1)}`;
    const step = (2 * Math.PI) / n, a = i * step;
    d += `${i ? 'L' : 'M'}${p(a, R)}L${p(a + step * 0.35, R)}L${p(a + step * 0.5, r)}L${p(a + step * 0.85, r)}`;
  }
  return d + 'Z';
}

const chestBody = (g, band) => rect(10, 46, 80, 44, 8, g) + path('M10 48 V36 Q12 12 50 12 Q88 12 90 36 V48 Z', g)
  + rect(21, 54, 9, 36, 2, band) + rect(70, 54, 9, 36, 2, band) + rect(10, 43, 80, 11, 3, band) + rect(41, 40, 18, 25, 5, band) + `<circle cx="50" cy="52" r="4" ${f(O)}/>`
  + glint('M20 30 Q28 20 44 19');

const giftBody = (g, band) => rect(16, 46, 68, 44, 6, g) + rect(10, 32, 80, 18, 5, g)
  + rect(43, 32, 14, 58, 0, band) + path('M50 32 C30 32 20 22 26 14 C34 4 48 18 50 32 C52 18 66 4 74 14 C80 22 70 32 50 32 Z', band)
  + glint('M17 40 H34');

const ICONS = {
  cross: () => `<path d="M22 22 L78 78 M78 22 L22 78" fill="none" stroke="#FFFFFF" stroke-width="20" stroke-linecap="round"/>`,
  check: () => circle(50, 50, 42, 'green') + `<path d="M28 52 L44 68 L74 34" fill="none" stroke="#FFFFFF" stroke-width="13" stroke-linecap="round" stroke-linejoin="round"/>`,
  lock: () => `<path d="M32 48 V34 Q32 14 50 14 Q68 14 68 34 V48" fill="none" stroke="${O}" stroke-width="17"/><path d="M32 48 V34 Q32 14 50 14 Q68 14 68 34 V48" fill="none" stroke="#D8DCF8" stroke-width="8"/>`
    + rect(20, 44, 60, 46, 12, 'gold') + `<circle cx="50" cy="63" r="7" ${f(O)}/><rect x="46" y="64" width="8" height="15" rx="3" ${f(O)}/>`,
  chest: () => chestBody('wood', 'gold'),
  chestBlue: () => chestBody('blue', 'steel'),
  chestGold: () => chestBody('gold', 'red'),
  chestPurple: () => chestBody('purple', 'gold'),
  gift: () => giftBody('red', 'gold'),
  giftBlue: () => giftBody('blue', 'gold'),
  gem: () => path('M26 18 H74 L92 42 L50 90 L8 42 Z', 'pink') + `<path d="M8 42 H92 M26 18 L36 42 L50 90 L64 42 L74 18 M36 42 L50 18 L64 42" fill="none" stroke="#FFFFFF" stroke-opacity="0.6" stroke-width="3"/>`,
  crown: () => path('M12 76 L8 28 L30 48 L50 14 L70 48 L92 28 L88 76 Z', 'gold') + rect(12, 72, 76, 15, 5, 'gold')
    + circle(8, 26, 7, 'red') + circle(50, 13, 8, 'blue') + circle(92, 26, 7, 'red') + glint('M20 62 L19 50'),
  trophy: () => `<path d="M22 24 H10 Q8 50 34 54 M78 24 H90 Q92 50 66 54" fill="none" stroke="${O}" stroke-width="13" stroke-linecap="round"/><path d="M22 24 H10 Q8 50 34 54 M78 24 H90 Q92 50 66 54" fill="none" stroke="#FFC21A" stroke-width="5" stroke-linecap="round"/>`
    + rect(42, 56, 16, 22, 3, 'gold') + rect(26, 74, 48, 18, 5, 'wood') + path('M20 12 H80 Q80 62 50 62 Q20 62 20 12 Z', 'gold')
    + `<path d="${star(50, 33, 14, 6, 5)}" ${f('#FFFFFF')}/>` + glint('M28 22 Q29 40 38 49'),
  noAds: () => rect(14, 26, 72, 52, 12, 'gold') + `<path d="M34 12 L50 26 L68 10" fill="none" stroke="${O}" stroke-width="6" stroke-linecap="round"/>`
    + `<path d="M28 66 L37 40 L46 66 M31 58 H43" fill="none" stroke="${O}" stroke-width="6" stroke-linecap="round"/><path d="M55 40 V66 H61 Q74 66 74 53 Q74 40 61 40 Z" fill="none" stroke="${O}" stroke-width="6" stroke-linejoin="round"/>`
    + `<circle cx="50" cy="52" r="43" fill="none" stroke="#E8101E" stroke-width="9"/><path d="M20 22 L80 82" stroke="#E8101E" stroke-width="9"/>`,
  playAd: () => rect(8, 18, 84, 64, 16, 'white') + path('M40 34 L70 50 L40 66 Z', 'blue'),
  calendar: () => rect(10, 20, 80, 70, 12, 'white') + path('M10 44 V32 Q10 20 22 20 H78 Q90 20 90 32 V44 Z', 'red')
    + rect(27, 10, 10, 22, 5, 'steel') + rect(63, 10, 10, 22, 5, 'steel') + `<path d="M32 66 L45 77 L68 55" fill="none" stroke="#26A82A" stroke-width="11" stroke-linecap="round" stroke-linejoin="round"/>`,
  tasks: () => rect(18, 16, 64, 76, 10, 'wood') + rect(26, 26, 48, 58, 4, 'white') + rect(36, 8, 28, 18, 6, 'steel')
    + `<path d="M33 44 L39 50 L49 39 M33 66 L39 72 L49 61" fill="none" stroke="#26A82A" stroke-width="6" stroke-linecap="round" stroke-linejoin="round"/><path d="M56 47 H68 M56 69 H68" stroke="${O}" stroke-width="5" stroke-linecap="round"/>`,
  wheel: () => circle(50, 54, 42, 'gold')
    + ['red', 'blue', 'green', 'purple', 'orange', 'pink'].map((g, i) => {
      const p = (k) => { const a = (k / 6) * 2 * Math.PI; return `${(50 + 33 * Math.cos(a)).toFixed(1)} ${(54 + 33 * Math.sin(a)).toFixed(1)}`; };
      return `<path d="M50 54 L${p(i)} A33 33 0 0 1 ${p(i + 1)} Z" fill="url(#${g})"/>`;
    }).join('') + circle(50, 54, 10, 'white') + path('M50 30 L38 6 H62 Z', 'red'),
  cart: () => `<path d="M8 18 H22 L34 66 H78" fill="none" stroke="${O}" stroke-width="10" stroke-linecap="round" stroke-linejoin="round"/>`
    + path('M26 30 H92 L82 60 H34 Z', 'gold') + circle(40, 80, 9, 'steel') + circle(74, 80, 9, 'steel') + glint('M34 38 H78'),
  garage: () => path('M8 40 L50 10 L92 40 V90 H8 Z', 'red') + rect(24, 48, 52, 42, 4, 'steel')
    + `<path d="M26 60 H74 M26 72 H74" stroke="${O}" stroke-width="4"/>`,
  swords: () => ['', 'transform="translate(100 0) scale(-1 1)"'].map((t) => `<g ${t}>`
    + path('M12 10 H30 L72 62 L62 72 L12 28 Z', 'steel') + path('M52 80 L80 52 L88 60 L76 70 L90 84 L84 90 L70 76 L60 88 Z', 'gold') + '</g>').join(''),
  map: () => path('M8 22 L36 12 L64 24 L92 14 V78 L64 88 L36 76 L8 86 Z', 'cream') + `<path d="M22 66 Q34 44 50 52 Q62 58 70 40" fill="none" stroke="#2A6AE8" stroke-width="6" stroke-dasharray="8 8" stroke-linecap="round"/>`
    + path('M72 12 Q86 12 86 26 Q86 36 72 52 Q58 36 58 26 Q58 12 72 12 Z', 'red') + `<circle cx="72" cy="26" r="6" ${f('#FFFFFF')}/>`,
  gearIcon: () => path(gear(50, 50, 42, 31, 8), 'white') + circle(50, 50, 13, 'dark'),
  gearBg: () => `<path d="${gear(50, 50, 48, 36, 9)}" ${f('#8F7BFF')}/><circle cx="50" cy="50" r="15" ${f('#3A3287')}/>`,
  clock: () => circle(50, 52, 40, 'white') + `<path d="M50 28 V52 L68 62" fill="none" stroke="${O}" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"/>`,
  star: () => path(star(50, 53, 45, 22, 5), 'gold') + glint('M38 40 L46 28'),
  skull: () => path('M14 46 Q14 10 50 10 Q86 10 86 46 Q86 62 72 68 V86 H28 V68 Q14 62 14 46 Z', 'white')
    + `<circle cx="34" cy="46" r="11" ${f(O)}/><circle cx="66" cy="46" r="11" ${f(O)}/><path d="M50 56 L44 68 H56 Z" ${f(O)}/><path d="M40 78 V86 M50 78 V86 M60 78 V86" stroke="${O}" stroke-width="5"/>`,
  shield: () => path('M50 8 L88 22 Q88 70 50 92 Q12 70 12 22 Z', 'blue') + path('M42 28 H58 V42 H72 V58 H58 V72 H42 V58 H28 V42 H42 Z', 'white'),
  bullets: () => [14, 40, 66].map((x, i) => rect(x, 46 - (i === 1 ? 14 : 0), 20, 42, 4, 'gold')
    + path(`M${x} ${46 - (i === 1 ? 14 : 0)} Q${x} ${20 - (i === 1 ? 14 : 0)} ${x + 10} ${14 - (i === 1 ? 10 : 0)} Q${x + 20} ${20 - (i === 1 ? 14 : 0)} ${x + 20} ${46 - (i === 1 ? 14 : 0)} Z`, 'orange')).join(''),
  rocket: () => `<g transform="rotate(40 50 50)">` + path('M38 74 L50 98 L62 74 Z', 'orange') + path('M34 52 L18 78 L36 72 Z', 'red')
    + path('M66 52 L82 78 L64 72 Z', 'red') + path('M50 4 Q72 22 66 74 H34 Q28 22 50 4 Z', 'white') + circle(50, 36, 10, 'blue') + '</g>',
  flame: () => path('M52 6 Q58 28 74 40 Q90 58 78 78 Q68 94 48 92 Q22 90 18 66 Q16 48 32 34 Q32 48 42 50 Q34 28 52 6 Z', 'orange')
    + path('M50 50 Q66 62 62 76 Q58 86 48 86 Q34 84 36 70 Q38 60 50 50 Z', 'gold'),
  bolt: () => path('M58 6 L18 54 H44 L36 94 L84 40 H56 Z', 'gold') + glint('M52 18 L30 46'),
  wrench: () => path('M62 10 Q86 6 92 28 L76 28 L70 40 L80 52 Q66 58 56 50 L28 88 Q16 96 8 86 Q2 76 14 68 L44 44 Q38 20 62 10 Z', 'steel'),
  medal: () => path('M28 6 H46 L54 40 L38 46 Z', 'blue') + path('M72 6 H54 L46 40 L62 46 Z', 'red') + circle(50, 64, 28, 'gold')
    + `<path d="${star(50, 65, 17, 8, 5)}" ${f('#FFFFFF')}/>`,
  avatar: () => rect(6, 6, 88, 88, 20, 'blue') + circle(50, 40, 18, 'white') + path('M20 88 Q22 60 50 60 Q78 60 80 88 Z', 'white'),
  safe: () => rect(14, 82, 16, 14, 3, 'dark') + rect(70, 82, 16, 14, 3, 'dark') + rect(8, 10, 84, 76, 14, 'blue')
    + rect(18, 20, 64, 56, 8, 'steel') + circle(54, 48, 18, 'gold') + `<path d="M54 34 V62 M40 48 H68" stroke="${O}" stroke-width="5" stroke-linecap="round"/><circle cx="54" cy="48" r="6" ${f(O)}/>`
    + rect(24, 34, 7, 28, 3, 'gold') + rect(36, 4, 28, 9, 3, 'gold') + glint('M22 28 H44', 4),
  sealRed: () => path(star(50, 50, 48, 39, 12), 'red'),
  sealPurple: () => path(star(50, 50, 48, 39, 12), 'purple'),
  rays: () => Array.from({ length: 14 }, (_, i) => {
    const p = (a) => `${(50 + 50 * Math.cos(a)).toFixed(1)} ${(50 + 50 * Math.sin(a)).toFixed(1)}`;
    const a = (i / 14) * 2 * Math.PI;
    return `<path d="M50 50 L${p(a)} L${p(a + 0.2)} Z" fill="#FFE96A"/>`;
  }).join(''),
  pointer: () => path('M12 10 Q50 -6 88 10 L50 94 Z', 'red') + circle(50, 28, 12, 'gold'),
  arrowDown: () => path('M36 10 H64 V48 H86 L50 90 L14 48 H36 Z', 'green'),
};

G.cream = ['#FFF6DC', '#EFC98A'];

/** Big prize wheel: 8 segments, the first one centred at 12 o'clock. */
const wheelColors = ['red', 'blue', 'gold', 'green', 'purple', 'blue', 'orange', 'green'];
ICONS.bigWheel = () => {
  const p = (k, r) => { const a = ((k - 0.5) / 8) * 2 * Math.PI - Math.PI / 2; return `${(50 + r * Math.cos(a)).toFixed(2)} ${(50 + r * Math.sin(a)).toFixed(2)}`; };
  return `<circle cx="50" cy="50" r="49.5" fill="url(#gold)" stroke="${O}" stroke-width="1"/>`
    + wheelColors.map((g, i) => `<path d="M50 50 L${p(i, 44)} A44 44 0 0 1 ${p(i + 1, 44)} Z" fill="url(#${g})" stroke="#FFFFFF" stroke-width="0.6"/>`).join('')
    + Array.from({ length: 16 }, (_, i) => { const a = (i / 16) * 2 * Math.PI; return `<circle cx="${(50 + 46.7 * Math.cos(a)).toFixed(2)}" cy="${(50 + 46.7 * Math.sin(a)).toFixed(2)}" r="1.5" fill="#FFFFFF" stroke="${O}" stroke-width="0.3"/>`; }).join('');
};

let counter = 0;

/** Standalone SVG markup of an icon, with gradient ids unique in the whole document. */
function iconSvg(name, w, h) {
  if (!ICONS[name]) throw new Error(`Unknown icon ${name}`);
  const body = ICONS[name]();
  const prefix = `i${counter++}_`;
  const used = [...new Set([...body.matchAll(/url\(#(\w+)\)/g)].map((m) => m[1]))];
  const defs = used.map((g) => `<linearGradient id="${prefix}${g}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${G[g][0]}"/><stop offset="1" stop-color="${G[g][1]}"/></linearGradient>`).join('');
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 100 100" overflow="visible"><defs>${defs}</defs>${body.replace(/url\(#(\w+)\)/g, `url(#${prefix}$1)`)}</svg>`;
}

module.exports = { iconSvg, ICONS };
