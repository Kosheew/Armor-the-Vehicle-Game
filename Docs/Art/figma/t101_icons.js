// Puts the reworked icons on the same nodes of the Screens page (T-101). From the repo root, bridge plugin on:
//   python3 -I Docs/Art/figma/upload.py Tools/figma_ui/art_v5/{coins_medium,coins_large,chestPink,wrench,perk_rapid_fire}.png
//   sh Docs/Art/figma/build.sh t101_icons.js && sh Docs/Art/figma/export_all.sh
const OLD = {
  coins: 'f6cf895b7083c1aa8b386bb3d8407dc62b1b4e9b', chestBlue: '94b9aaf131763cb69611d27332150ab9426ba72e',
  gear: 'deff2f8b346df8c7152ccfe83dc57832ef9598c6', wrench: '942edc2e1211de28c414409277023a7f04cfb9ae',
  rapid: '9f07116c157bbf7c394855d9f7b610645be06add',
};
const uses = (n, hash) => Array.isArray(n.fills) && n.fills.some(p => p.type === 'IMAGE' && p.imageHash === hash);
function put(n, hash, next) { n.fills = n.fills.map(p => p.type === 'IMAGE' && p.imageHash === hash ? Object.assign({}, p, { imageHash: next }) : p); }
const centre = n => { const b = n.absoluteBoundingBox; return [b.x + b.width / 2, b.y + b.height / 2]; };
const done = {};

// same art everywhere
for (const [name, from, to] of [['wrench', OLD.wrench, ICONS.wrench], ['rapid', OLD.rapid, ICONS.perk_rapid_fire]]) {
  const nodes = page.findAll(x => uses(x, from));
  nodes.forEach(n => put(n, from, to));
  done[name] = nodes.length;
}

// one picture next to one label: [label, old art, new art]
for (const [label, from, to] of [['12 000', OLD.coins, ICONS.coins_medium], ['30 000', OLD.coins, ICONS.coins_large],
  ['WEEKEND DEAL', OLD.chestBlue, ICONS.chestPink], ['MEGA CHEST', OLD.chestBlue, ICONS.chestPink],
  ['Upgrade your car', OLD.gear, ICONS.wrench]]) {
  done[label] = 0;
  for (const frame of page.children.filter(c => c.findOne)) {
    const text = frame.findOne(t => t.type === 'TEXT' && t.characters.replace(/\s+/g, ' ') === label);
    if (!text) continue;
    const [tx, ty] = centre(text);
    const far = n => { const [x, y] = centre(n); return Math.hypot(x - tx, y - ty); };
    const nearest = frame.findAll(n => uses(n, from)).sort((a, b) => far(a) - far(b))[0];
    if (nearest) { put(nearest, from, to); done[label]++; }
  }
}
return done; // every label should report at least 1
