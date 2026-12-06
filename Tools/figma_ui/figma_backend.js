// Draws SCREENS as editable Figma layers. build.js prepends W, H, SCREENS and IMAGES.
// Running it again replaces only the frames this plugin made earlier.

const MARK = 'v2 / ';
const FONT = { family: 'Nunito', style: 'Black' };
const hashes = {};

const rgb = (hex) => ({ r: parseInt(hex.slice(1, 3), 16) / 255, g: parseInt(hex.slice(3, 5), 16) / 255, b: parseInt(hex.slice(5, 7), 16) / 255 });
const rgba = (hex, a) => Object.assign(rgb(hex), { a });
const solid = (hex) => ({ type: 'SOLID', color: rgb(hex) });

function paint(fill) {
  if (typeof fill === 'string') return solid(fill);
  const radial = !Array.isArray(fill);
  const stops = radial ? fill.radial : fill;
  return {
    type: radial ? 'GRADIENT_RADIAL' : 'GRADIENT_LINEAR',
    gradientTransform: radial ? [[0.72, 0, 0.14], [0, 0.72, 0.21]] : [[0, 1, 0], [-1, 0, 1]],
    gradientStops: [{ position: 0, color: rgba(stops[0], 1) }, { position: 1, color: rgba(stops[1], 1) }],
  };
}

const dropShadow = (hex, dy, blur, a) => ({ type: 'DROP_SHADOW', color: rgba(hex, a), offset: { x: 0, y: dy }, radius: blur, visible: true, blendMode: 'NORMAL' });

function place(node, x, y, rot) {
  if (!rot) { node.x = x; node.y = y; return; }
  // Design rotation is clockwise around the centre.
  const a = (rot * Math.PI) / 180, cos = Math.cos(a), sin = Math.sin(a);
  const hw = node.width / 2, hh = node.height / 2;
  node.relativeTransform = [[cos, -sin, x + hw - cos * hw + sin * hh], [sin, cos, y + hh - sin * hw - cos * hh]];
}

function draw(n, parent) {
  if (n.t === 'group') {
    if (!n.kids.length) return null;
    const children = n.kids.map((c) => draw(c, parent)).filter(Boolean);
    if (!children.length) return null;
    const g = figma.group(children, parent);
    g.name = n.name;
    return g;
  }

  let node;
  if (n.t === 'box') {
    node = n.ellipse ? figma.createEllipse() : figma.createRectangle();
    parent.appendChild(node);
    node.resize(Math.max(0.01, n.w), Math.max(0.01, n.h));
    if (!n.ellipse) node.cornerRadius = Math.min(n.r || 0, n.w / 2, n.h / 2);
    node.fills = [paint(n.fill)];
    if (n.stroke) { node.strokes = [solid(n.stroke.c)]; node.strokeWeight = n.stroke.w; node.strokeAlign = 'INSIDE'; }
    if (n.shadow) node.effects = [dropShadow('#000000', n.shadow.dy, n.shadow.blur, n.shadow.a)];
    node.name = n.name || (n.ellipse ? 'ellipse' : 'shape');
    place(node, n.x, n.y, n.rot);
  } else if (n.t === 'poly') {
    const minX = Math.min(...n.pts.map((p) => p[0])), minY = Math.min(...n.pts.map((p) => p[1]));
    const f = (v) => Math.round(v * 100) / 100;
    node = figma.createVector();
    parent.appendChild(node);
    node.vectorPaths = [{ windingRule: 'NONZERO', data: `M ${n.pts.map(([px, py]) => `${f(px - minX)} ${f(py - minY)}`).join(' L ')} Z` }];
    node.fills = n.fill ? [paint(n.fill)] : [];
    if (n.stroke) { node.strokes = [solid(n.stroke.c)]; node.strokeWeight = n.stroke.w; node.strokeAlign = 'INSIDE'; }
    else node.strokes = [];
    if (n.shadow) node.effects = [dropShadow('#000000', n.shadow.dy, n.shadow.blur, n.shadow.a)];
    node.name = n.name || 'plate shape';
    place(node, n.x + minX, n.y + minY, n.rot);
  } else if (n.t === 'img') {
    node = figma.createRectangle();
    parent.appendChild(node);
    node.resize(n.w, n.h);
    node.fills = [{ type: 'IMAGE', imageHash: hashes[n.key], scaleMode: n.fit === 'cover' ? 'FILL' : 'FIT' }];
    node.name = `art ${n.key}`;
    place(node, n.x, n.y, n.rot);
  } else if (n.t === 'icon') {
    node = figma.createNodeFromSvg(n.svg);
    parent.appendChild(node);
    node.name = `icon ${n.name}`;
    node.clipsContent = false;
    place(node, n.x, n.y, n.rot);
  } else {
    node = figma.createText();
    parent.appendChild(node);
    node.fontName = FONT;
    node.fontSize = n.size;
    node.lineHeight = { unit: 'PIXELS', value: n.size * 1.25 };
    node.textAlignHorizontal = n.align.toUpperCase();
    node.characters = n.s;
    node.textAutoResize = 'WIDTH_AND_HEIGHT';
    node.fills = [solid(n.color)];
    if (n.ow) { node.strokes = [solid(n.outline)]; node.strokeWeight = n.ow; node.strokeAlign = 'OUTSIDE'; node.strokeJoin = 'ROUND'; }
    if (n.drop) node.effects = [dropShadow(n.outline, n.drop, 0, 1)];
    const x = n.align === 'left' ? n.x : n.align === 'right' ? n.x + n.w - node.width : n.x + (n.w - node.width) / 2;
    place(node, x, n.y, n.rot);
  }

  if (n.a !== undefined) node.opacity = n.a;
  return node;
}

async function main() {
  await figma.loadFontAsync(FONT);
  for (const key of Object.keys(IMAGES)) hashes[key] = figma.createImage(figma.base64Decode(IMAGES[key])).hash;

  // The new frames go next to the existing screens, on the page that holds them.
  // Older versions of the file keep copies of those screens too, so the "Screens" page wins.
  let page = figma.currentPage;
  const pages = [...figma.root.children].sort((a, b) => (b.name === 'Screens') - (a.name === 'Screens'));
  for (const candidate of pages) {
    await candidate.loadAsync();
    if (candidate.children.some((c) => c.name === 'main_menu_screen')) { page = candidate; break; }
  }
  await figma.setCurrentPageAsync(page);

  for (const old of page.children.filter((c) => c.name.startsWith(MARK))) old.remove();
  const others = page.children;
  const left = others.length ? Math.min(...others.map((c) => c.x)) : 0;
  const top = others.length ? Math.max(...others.map((c) => c.y + c.height)) + 400 : 0;

  const frames = [];
  for (let i = 0; i < SCREENS.length; i++) {
    const s = SCREENS[i];
    const col = i % 7, line = Math.floor(i / 7);
    const x = left + col * (W + 120), y = top + line * (H + 300);

    const frame = figma.createFrame();
    page.appendChild(frame);
    frame.name = MARK + s.name;
    frame.resize(W, H);
    frame.x = x; frame.y = y;
    frame.fills = [solid('#161A2C')];
    frame.clipsContent = true;
    for (const n of s.kids) draw(n, frame);

    const note = figma.createText();
    page.appendChild(note);
    note.name = `${MARK}note ${s.name}`;
    note.fontName = FONT;
    note.fontSize = 44;
    note.characters = `${s.name}\nref: ${s.ref}`;
    note.fills = [solid('#7C88AC')];
    note.x = x; note.y = y - 280; // clear of the frame label Figma draws above the frame
    note.textAutoResize = 'HEIGHT';
    note.resize(W, note.height);
    frames.push(frame);
  }

  figma.viewport.scrollAndZoomIntoView(frames);
  figma.closePlugin(`Armor Rush: ${frames.length} screens added to "${page.name}"`);
}

main().catch((e) => figma.closePlugin(`Armor Rush failed: ${e.message}`));
