"""Replaces every old icon image on the page with the new upload of the same name. Run from the repo root."""
import json, re, subprocess, tempfile

load = lambda p: json.loads(re.search(r'\{.*\}', open(p).read(), re.S).group())
new = load('Docs/Art/figma/icons.js')
before = json.load(open('Docs/Art/figma/icons_before_paint.json'))
pairs = {h[:10]: new[k] for src in before for k, h in src.items() if new.get(k) not in (None, h)}
pairs.update({k: new[v] for k, v in (('be4bf58bfe', 'chestOpen'), ('3c3e0b884d', 'safe'), ('2fe5939db9', 'gem')) if v in new})
code = '''const M=%s;let n=0;const by={};
for(const node of page.findAll(x=>Array.isArray(x.fills)&&x.fills.some(p=>p.type==='IMAGE'))){
  let hit=false;
  const fills=node.fills.map(p=>{const h=p.type==='IMAGE'&&p.imageHash&&M[p.imageHash.slice(0,10)];
    if(!h)return p;hit=true;return Object.assign({},p,{imageHash:h});});
  if(hit){node.fills=fills;n++;let f=node;while(f.parent&&f.parent!==page)f=f.parent;by[f.name]=(by[f.name]||0)+1;}}
const left=page.findAll(x=>Array.isArray(x.fills)&&x.fills.some(p=>p.type==='IMAGE'&&p.imageHash&&M[p.imageHash.slice(0,10)])).length;
return {swapped:n,left,frames:by};''' % json.dumps(pairs)
code = 'const page=figma.currentPage;\n' + code
with tempfile.NamedTemporaryFile('w', suffix='.js', delete=False) as t:
    t.write(code)
r = subprocess.run(['node', '/Users/macbook/Documents/Racoons-Games-AI/tools/figma.mjs', 'run', t.name, '--file',
                    'https://www.figma.com/design/hQyYYpibeteMZupj24EZd5'], capture_output=True, text=True)
print(len(pairs), 'pairs', r.stdout or r.stderr)
