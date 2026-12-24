// Points every "art <key>" picture on the v2 and v5 frames at the current icon set. Safe to run again.
const ALIAS={zombie:'skull',target:'turret',rocket:'bolt',wrench:'gear',swords:'turret',bigWheel:'wheelDisc',chestPink:'chestBlue',chestPurple:'chestGold'};
let n=0;const missed={};
for(const f of page.children.filter(c=>c.type==='FRAME'&&/^v[257] \//.test(c.name)))
  for(const node of f.findAll(x=>x.name.startsWith('art '))){
    let k=node.name.slice(4);
    if(k==='pointer'&&f.name.includes('wheel'))k='wheelPointer';
    else k=ALIAS[k]||k;
    if(!ICONS[k]){missed[k]=1;continue;}
    node.fills=[{type:'IMAGE',scaleMode:'FIT',imageHash:ICONS[k]}];n++;}
return {swapped:n,kept:Object.keys(missed)};
