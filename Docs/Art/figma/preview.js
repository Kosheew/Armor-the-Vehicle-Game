// Renders Figma build scripts to PNG without Figma (headless Chrome), so mockups and layers come from one source.
// usage (repo root): node Docs/Art/figma/preview.js <outDir> [screen ...] [--w 1179,1438,1917]
// Implements only the Plugin API subset that lib.js and v6_screens.js use.
const fs = require('fs'), path = require('path'), os = require('os'), { spawn } = require('child_process'), { pathToFileURL } = require('url');
const CHROME = process.env.CHROME || '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const DIR = 'Docs/Art/figma', ART = 'Tools/figma_ui/art_v5';
const url = p => pathToFileURL(path.resolve(p)).href;
const read = f => fs.readFileSync(path.join(DIR, f), 'utf8');

const args = process.argv.slice(2);
const wAt = args.indexOf('--w');
const widths = wAt < 0 ? [1179] : args.splice(wAt, 2)[1].split(',').map(Number);
const [outDir, ...only] = args;
if (!outDir) { console.error('usage: node Docs/Art/figma/preview.js <outDir> [screen ...] [--w 1179,1438]'); process.exit(1); }

// image name -> local file (Figma uses uploaded hashes with the same names)
const FILES = {};
for (const f of fs.readdirSync('Tools/figma_ui/art')) if (f.endsWith('.png')) FILES[f.slice(0, -4)] = url('Tools/figma_ui/art/' + f);
for (const f of fs.readdirSync(ART)) if (f.endsWith('.png')) FILES[f.slice(0, -4)] = url(path.join(ART, f));
Object.assign(FILES, {
  road: url('Assets/Game/Art/UI/Icons/road.png'), car: url('Assets/Game/Art/UI/Art/car.png'), logo: url('Assets/Game/Art/UI/Art/logo.png'),
  target: url('Tools/figma_ui/art/swords.png'),
});
// the clean battle shot lives only in the Figma file: locally, the HUD-free middle of the v5 HUD export stands in
// the HUD-free band of that export at 1:1, mirrored above and below to cover the rest
const CROPS = { gameplay_clean: { file: url('Docs/Screens/v5/hud.png'), band: [520, 2040] } };

// ---- runs inside the page ----
function shim() {
  const ctx = document.createElement('canvas').getContext('2d');
  const lines = t => String(t.characters).split('\n');
  class Node {
    constructor(type) { Object.assign(this, { type, name: type.toLowerCase(), x: 0, y: 0, width: 100, height: 100, fills: [], strokes: [], strokeWeight: 1, strokeAlign: 'INSIDE', effects: [], cornerRadius: 0, opacity: 1, clipsContent: false, children: [], parent: null }); }
    resize(w, h) { this.width = w; this.height = h; }
    appendChild(n) { n.remove(); n.parent = this; this.children.push(n); }
    insertChild(i, n) { n.remove(); n.parent = this; this.children.splice(i, 0, n); }
    remove() { if (this.parent) this.parent.children.splice(this.parent.children.indexOf(this), 1); this.parent = null; }
    findAll(f) { return this.children.flatMap(c => [...(f(c) ? [c] : []), ...c.findAll(f)]); }
    findOne(f) { return this.findAll(f)[0] || null; }
  }
  class Text extends Node {
    constructor() { super('TEXT'); this._size = 12; this._c = ''; this._auto = 'NONE'; this.textAlignHorizontal = 'LEFT'; this.textAlignVertical = 'TOP'; }
    get fontSize() { return this._size; } set fontSize(v) { this._size = v; this.fit(); }
    get characters() { return this._c; } set characters(v) { this._c = String(v); this.fit(); }
    get textAutoResize() { return this._auto; } set textAutoResize(v) { this._auto = v; this.fit(); }
    fit() {
      if (this._auto !== 'WIDTH_AND_HEIGHT') return;
      ctx.font = this.fontSize + 'px NB';
      this.width = Math.ceil(Math.max(...lines(this).map(l => ctx.measureText(l).width)));
      this.height = Math.ceil(this.fontSize * 1.364 * lines(this).length);
    }
  }
  const page = new Node('PAGE');
  window.figma = {
    currentPage: page, mixed: Symbol('mixed'), loadFontAsync: async () => {},
    createFrame: () => new Node('FRAME'), createRectangle: () => new Node('RECTANGLE'), createEllipse: () => new Node('ELLIPSE'),
    createVector: () => new Node('VECTOR'), createText: () => new Text(),
  };

  const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/"/g, '&quot;');
  const rgba = (c, a = 1) => `rgba(${Math.round(c.r * 255)},${Math.round(c.g * 255)},${Math.round(c.b * 255)},${(c.a ?? 1) * a})`;
  let uid = 0, defs = '';
  function paint(f) {
    if (f.type === 'SOLID') return rgba(f.color, f.opacity ?? 1);
    const id = 'g' + uid++, stops = f.gradientStops.map(s => `<stop offset="${s.position}" stop-color="${rgba(s.color)}"/>`).join('');
    defs += f.type === 'GRADIENT_RADIAL' ? `<radialGradient id="${id}">${stops}</radialGradient>` : `<linearGradient id="${id}" x1="0" y1="0" x2="0" y2="1">${stops}</linearGradient>`;
    return `url(#${id})`;
  }
  function shape(n, attrs) {
    if (n.type === 'ELLIPSE') return `<ellipse cx="${n.width / 2}" cy="${n.height / 2}" rx="${n.width / 2}" ry="${n.height / 2}" ${attrs}/>`;
    if (n.type === 'VECTOR') return n.vectorPaths.map(p => `<path d="${p.data}" ${attrs}/>`).join('');
    return `<rect width="${n.width}" height="${n.height}" rx="${Math.min(n.cornerRadius, n.height / 2)}" ${attrs}/>`;
  }
  function image(n, f) {
    const crop = window.CROPS[f.imageHash];
    if (crop) { const [a, b] = crop.band, part = (y, h, tf) => { const id = 'c' + uid++; defs += `<clipPath id="${id}"><rect y="${y}" width="1179" height="${h}"/></clipPath>`; return `<g clip-path="url(#${id})"><image href="${crop.file}" width="1179" height="2556" ${tf}/></g>`; };
      const flip = y => `transform="translate(0,${2 * y}) scale(1,-1)"`;
      return `<svg width="${n.width}" height="${n.height}" viewBox="0 0 1179 2556" preserveAspectRatio="xMidYMid slice">${part(0, a, flip(a))}${part(a, b - a, '')}${part(b, 2556 - b, `transform="translate(0,${b - 860})"`)}</svg>`; }
    if (!String(f.imageHash).startsWith('file:')) return shape(n, 'fill="#ff00ff"'); // missing art: make it loud
    return `<image href="${f.imageHash}" width="${n.width}" height="${n.height}" preserveAspectRatio="xMidYMid ${f.scaleMode === 'FILL' ? 'slice' : 'meet'}"/>`;
  }
  const shadow = n => n.effects.filter(e => e.type === 'DROP_SHADOW').map(e => `drop-shadow(${e.offset.x}px ${e.offset.y}px ${e.radius / 2}px ${rgba(e.color)})`).join(' ');
  function body(n) {
    if (n.type === 'TEXT') {
      const ls = lines(n), lh = n.fontSize * 1.364, a = n.textAlignHorizontal;
      const x = a === 'CENTER' ? n.width / 2 : a === 'RIGHT' ? n.width : 0, top = n.textAlignVertical === 'CENTER' ? (n.height - lh * ls.length) / 2 : 0;
      const stroke = n.strokes[0] ? `stroke="${paint(n.strokes[0])}" stroke-width="${n.strokeWeight * 2}" stroke-linejoin="round" paint-order="stroke"` : '';
      const fill = n.fills[0] ? paint(n.fills[0]) : 'none';
      return ls.map((l, i) => `<text x="${x}" y="${top + i * lh + n.fontSize * 1.011}" font-family="NB" font-size="${n.fontSize}" text-anchor="${a === 'CENTER' ? 'middle' : a === 'RIGHT' ? 'end' : 'start'}" fill="${fill}" ${stroke} xml:space="preserve">${esc(l)}</text>`).join('');
    }
    let s = n.fills.map(f => f.type === 'IMAGE' ? image(n, f) : shape(n, `fill="${paint(f)}"`)).join('');
    if (n.strokes[0] && n.type !== 'FRAME') {
      const col = paint(n.strokes[0]), inside = n.strokeAlign === 'INSIDE';
      if (inside) { const id = 'c' + uid++; defs += `<clipPath id="${id}">${shape(n, '')}</clipPath>`; s += shape(n, `fill="none" stroke="${col}" stroke-width="${n.strokeWeight * 2}" clip-path="url(#${id})"`); }
      else s += shape(n, `fill="none" stroke="${col}" stroke-width="${n.strokeWeight}"`);
    }
    return s;
  }
  function render(n) {
    let kids = n.children.map(render).join('');
    if (n.clipsContent) { const id = 'c' + uid++; defs += `<clipPath id="${id}">${shape(n, '')}</clipPath>`; kids = `<g clip-path="url(#${id})">${kids}</g>`; }
    const m = n.relativeTransform;
    const tf = m ? `matrix(${m[0][0]},${m[1][0]},${m[0][1]},${m[1][1]},${m[0][2]},${m[1][2]})` : `translate(${n.x},${n.y})`;
    const fx = shadow(n);
    const own = fx ? `<g style="filter:${fx}">${body(n)}</g>` : body(n);
    return `<g transform="${tf}" opacity="${n.opacity}">${own}${kids}</g>`;
  }
  window.draw = f => { f.x = 0; f.y = 0; const g = render(f); return `<svg xmlns="http://www.w3.org/2000/svg" width="${f.width}" height="${f.height}"><defs>${defs}</defs>${g}</svg>`; };
}

function html(name, W) {
  const code = [read('lib.js'), read('icons.js'), 'Object.assign(H, window.FILES); for (const k in window.CROPS) H[k] = k;', read('v6_screens.js')].join('\n');
  return `<!doctype html><meta charset="utf-8"><style>@font-face{font-family:NB;src:url("${url('Assets/Game/Art/UI/Fonts/Nunito-Black.ttf')}")}body{margin:0;overflow:hidden}svg{display:block}</style><body>
<script>window.FILES=${JSON.stringify(FILES)};window.CROPS=${JSON.stringify(CROPS)};window.PREVIEW=${JSON.stringify({ name, W })};(${shim})();</script>
<script>window.done=(async()=>{await document.fonts.load('100px NB');
await (async()=>{\n${code}\n})();
const f=figma.currentPage.children.find(c=>c.name===PREVIEW.name);if(!f)throw new Error('no screen '+PREVIEW.name);
document.body.innerHTML=draw(f);
await Promise.all([...document.querySelectorAll('image')].map(i=>i.decode().catch(()=>{throw new Error('image '+i.getAttribute('href'))})));
return true;})();</script>`;
}

const sleep = ms => new Promise(r => setTimeout(r, ms));
(async () => {
  const names = only.length ? only : [...read('v6_screens.js').matchAll(/^SCREENS\.(\w+)\s*=/gm)].map(m => m[1]);
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'preview-'));
  const chrome = spawn(CHROME, ['--headless=new', '--remote-debugging-port=0', '--user-data-dir=' + path.join(tmp, 'profile'), '--allow-file-access-from-files', '--hide-scrollbars', 'about:blank'], { stdio: 'ignore' });
  const timer = setTimeout(() => { console.error('timeout'); chrome.kill(); process.exit(1); }, 110000);
  let failed = 0;
  try {
    const portFile = path.join(tmp, 'profile', 'DevToolsActivePort');
    for (let i = 0; i < 100 && !fs.existsSync(portFile); i++) await sleep(100);
    await sleep(200);
    const port = fs.readFileSync(portFile, 'utf8').split('\n')[0];
    const target = (await (await fetch(`http://127.0.0.1:${port}/json/list`)).json()).find(t => t.type === 'page');
    const ws = new WebSocket(target.webSocketDebuggerUrl);
    await new Promise((ok, no) => { ws.onopen = ok; ws.onerror = no; });
    let seq = 0; const waiting = new Map(); let loaded = () => {};
    ws.onmessage = e => { const m = JSON.parse(e.data); if (m.id) { waiting.get(m.id)(m); waiting.delete(m.id); } else if (m.method === 'Page.loadEventFired') loaded(); };
    const cdp = (method, params = {}) => new Promise((ok, no) => { const id = ++seq; waiting.set(id, m => m.error ? no(new Error(m.error.message)) : ok(m.result)); ws.send(JSON.stringify({ id, method, params })); });
    await cdp('Page.enable');
    fs.mkdirSync(outDir, { recursive: true });
    for (const name of names) for (const W of widths) {
      const page = path.join(tmp, 'page.html');
      fs.writeFileSync(page, html(name, W));
      await cdp('Emulation.setDeviceMetricsOverride', { width: W, height: 2556, deviceScaleFactor: 1, mobile: false });
      const load = new Promise(r => loaded = r);
      await cdp('Page.navigate', { url: url(page) });
      await load;
      const res = await cdp('Runtime.evaluate', { expression: 'window.done', awaitPromise: true, returnByValue: true });
      if (res.exceptionDetails || res.result.value !== true) { failed++; console.error(name, res.exceptionDetails?.exception?.description || 'script did not run'); continue; }
      const shot = await cdp('Page.captureScreenshot', { format: 'png' });
      const file = path.join(outDir, name + (W === 1179 ? '' : '_' + W) + '.png');
      fs.writeFileSync(file, Buffer.from(shot.data, 'base64'));
      console.log(file);
    }
  } finally {
    clearTimeout(timer); chrome.kill();
    await sleep(300);
    fs.rmSync(tmp, { recursive: true, force: true, maxRetries: 3 });
  }
  process.exit(failed ? 1 : 0);
})();
