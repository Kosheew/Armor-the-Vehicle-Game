// Patches to reworked screens: no gems, no old safe/zombie art, wheel prizes centred on their sectors.
const get=id=>figma.getNodeByIdAsync(id);
const hash=name=>ICONS[name];
const paint=(n,h)=>{n.fills=n.fills.map(p=>p.type==='IMAGE'?{...p,imageHash:h,scaleMode:'FIT'}:p);};
for(const f of figma.currentPage.children){
  if(!/^v7 \/ main_menu/.test(f.name))continue;
  for(const n of f.findAll(n=>n.name==='gem plate'||n.name==='art gem'))n.visible=false;
  for(const n of f.findAll(n=>n.name==='plus'||n.name==='35')){const x=n.absoluteBoundingBox.x-f.absoluteBoundingBox.x;if(n.name==='35'||x>600)n.visible=false;}
  for(const n of f.findAll(n=>n.name==='art safe'))paint(n,hash('coins'));}
for(const n of (await get('19:2745')).findAll(n=>n.name==='art noBanner'))paint(n,hash('noAds'));
(await get('19:3568')).visible=false;
const d=await get('19:3232');
if(!d.getPluginData('turned')){const s=d.width/2,cx=d.x+s,cy=d.y+s,a=22.5*Math.PI/180,c=Math.cos(a),q=Math.sin(a);
  d.relativeTransform=[[c,q,cx-s*c-s*q],[-q,c,cy+s*q-s*c]];d.setPluginData('turned','1');}
const out=[];
for(const id of ['19:2475','19:2491']){const f=await get(id);for(const n of f.findAll(()=>true))out.push([n.id,n.parent.id===id?'':'>',n.name.slice(0,30),Math.round(n.x),Math.round(n.y),Math.round(n.width),Math.round(n.height),n.visible?'':'hidden'].join(' '));}
return out;
