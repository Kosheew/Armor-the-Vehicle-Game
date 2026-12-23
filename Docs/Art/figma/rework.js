// One-off rework of the v2 frames (gems out, banner placeholder out, painted backdrops, bigger small text).
const at=id=>figma.getNodeByIdAsync(id);
const ids={shop:'19:2345',starter:'19:2619',noads:'19:2745',daily:'19:2858',tasks:'19:3033',wheel:'19:3205',road:'19:3472',board:'19:3652',pass:'19:3826',chest:'19:4066'};
const F={}; for(const k in ids)F[k]=await at(ids[k]);
const rel=(n,f)=>({x:n.absoluteBoundingBox.x-f.absoluteBoundingBox.x,y:n.absoluteBoundingBox.y-f.absoluteBoundingBox.y});
const rm=async (...a)=>{for(const i of a){const n=await at(i); if(n)n.remove();}};
const imgs=(root,hash)=>root.findAll(n=>'fills' in n&&n.fills!==figma.mixed&&n.fills.some(p=>p.type==='IMAGE'&&p.imageHash===hash));
const swap=(n,key)=>{n.fills=[{type:'IMAGE',scaleMode:'FIT',imageHash:H[key]}];n.name='art '+key;};
const say=async (node,s)=>{const t=node.type==='TEXT'?node:node.findOne(n=>n.type==='TEXT');const c=t.x+t.width/2;t.textAutoResize='WIDTH_AND_HEIGHT';t.characters=s;t.x=c-t.width/2;return t;};
const sayId=async (id,s)=>say(await at(id),s);
const GEMS=['2fe5939db9a793151fc865ab4deb50824413b6b9','1f91f8dfad2348775ed5fbc9dc114cd5bf20ac80','b5e14f3d65ce6873b12d1fbfeef64494faf09d75','7a2062933fd141af6df643890087219e2a384f24'];
for(const k in F){const f=F[k]; f.findAll(n=>n.name.startsWith('service')||n.name==='gem plate').forEach(n=>n.remove());}
// painted backdrop on the flat screens
for(const [k,d] of [['shop',.7],['wheel',.55],['road',.25],['board',.7],['pass',.7],['chest',.55]]){const f=F[k];
  const a=img(f,'road',0,0,1179,2556,'FILL');a.name='backdrop';const b=rect(f,0,0,1179,2556,solid('#0d0f26',d));b.name='backdrop dim';f.insertChild(1,a);f.insertChild(2,b);}
// shop: no gem section, no items the game does not have, a locked SOON offer instead
{const f=F.shop; await rm('19:2568','19:2583','19:2598','19:2613');
 const b=await at('19:2475'); const tiles=b.findAll(n=>n.type==='GROUP'&&n.parent===b&&n.findOne(c=>c.name==='art gem'||c.name==='art rocket')); tiles.forEach(t=>t.remove());
 plate(f,60,2030,1059,300,{c:36});img(f,'chestPink',110,2060,240);text(f,'WEEKEND DEAL',390,2090,680,62);
 img(f,'lock',560,2185,90);text(f,'SOON',660,2192,240,60,{color:'#c9c4d8'});}
// starter pack
{const f=F.starter; await rm('19:2716','19:2724');
 for(const [id,x] of [['19:2712',330],['19:2720',650]]){const n=await at(id);n.x+=x-rel(n,f).x;}
 const tag=await at('19:2708');tag.y-=660;const car=await at('19:2699');car.rescale(.9);car.x+=31;car.y+=50;
 const old=await at('19:2725');old.fontSize=66;old.textAutoResize='WIDTH_AND_HEIGHT';old.x=old.x-old.width/2+89;}
// no ads
{const t=await at('19:2852');t.fontSize=46;t.textAutoResize='WIDTH_AND_HEIGHT';t.x=t.x-t.width/2+151;}
// daily gift
{await sayId('19:2975','125').catch(()=>{}); for(const [id,v] of [['19:2966','100'],['19:2993','300']]){const g=await at(id);const a=g.findOne(n=>n.name.startsWith('art '));swap(a,'coins');
   const nums=g.findAll(n=>n.type==='TEXT'&&!n.characters.startsWith('DAY'));if(nums[0])await say(nums[0],v);}
 const d4=(await at('19:2975')).findAll(n=>n.type==='TEXT');await say(d4[0],'DAY 4');
 text(F.daily,'Next gift in 08:12:40',0,2170,1179,44,{color:'#c9c4d8'});}
// daily tasks
{const g=await at('19:3164'); const a=imgs(g,GEMS[0])[0]; if(a){swap(a,'coins');const t=g.findAll(n=>n.type==='TEXT'&&n.characters==='5')[0];if(t)await say(t,'50');}}
// lucky wheel
{const f=F.wheel;
 for(const [id,key,v] of [['19:3235','coins','150'],['19:3241','chestBlue','x1'],['19:3250','coins','75'],['19:3256','chestRed','x1']]){const g=await at(id);swap(g.findOne(n=>n.name.startsWith('art ')),key);await say(g,v);}
 const sp=await at('19:3259');const c=rel(sp,f);sp.remove();img(f,'star',c.x+14,c.y-20,120);
 text(f,'Next free spin in 08:12:40',0,2300,1179,44,{color:'#c9c4d8'});}
// season pass: coins and chests only, one reward ready to claim
{const f=F.pass; const map={'30':'750','5':'150','x5':'x1'};
 for(const id of ['19:3964','19:3987','19:4010','19:4033','19:4056']){const g=await at(id);
  for(const [hash,key] of [[GEMS[0],'coins'],['4c7a1f9206965ad1288d1193de95f7f0c8e180eb','chestBlue'],['a205ca4e61a5ba26873102102fc339e8ffa7b5f3','chestRed']])
   for(const n of imgs(g,hash)){const p=n.parent;swap(n,key);const t=p.findOne(c=>c.type==='TEXT'&&map[c.characters]);if(t)await say(t,map[t.characters]);}}
 const t5=await at('19:3987');const chk=t5.findOne(n=>n.name.includes('check'));if(chk){const c=rel(chk,f);chk.remove();btn(f,95,c.y+120,300,88,'CLAIM','orange',{size:46});}}
// chest reward: coins only, a plain CLAIM as big as the video one
{const f=F.chest; await rm('19:4095','19:4096','19:4109','19:4113','19:4143'); const r=await at('19:4105');r.x+=455-rel(r,f).x;
 btn(f,264,2080,650,180,'CLAIM','orange',{size:72});}
// nothing a player must read below 36
let n=0; for(const k in F)for(const t of F[k].findAll(n=>n.type==='TEXT'&&n.fontSize!==figma.mixed&&n.fontSize<36)){const cx=t.x+t.width/2,cy=t.y+t.height/2,al=t.textAlignHorizontal;const x0=t.x;t.fontSize=36;t.textAutoResize='WIDTH_AND_HEIGHT';t.x=al==='LEFT'?x0:cx-t.width/2;t.y=cy-t.height/2;n++;}
return n;
