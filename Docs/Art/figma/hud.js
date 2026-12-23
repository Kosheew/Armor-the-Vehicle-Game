// HUD, perk gates, boss and first-run hint over a gameplay shot (the old HUD painted out of it).
const Y=11576, col=i=>-1300+1299*i; const out=[];
const PERKS={rapid_fire:'Rapid Fire',pierce:'Pierce',frost:'Frost'};
function shot(name,c){const f=frame(name,col(c),Y);img(f,'gameplay_clean',0,0,1179,2556,'FILL').name='gameplay shot';return f;}
function group(f,name){const g=figma.createFrame();g.name=name;g.resize(1179,2556);g.fills=[];g.clipsContent=false;add(f,g,0,0);return g;}
function pause(f){const g=group(f,'pause button');oct(g,40,158,150,150,44,solid('#141728'));oct(g,40,150,150,150,44,grad('#8a94b8','#515b80'),'#141728',6);rect(g,84,188,22,74,solid('#ffffff'),8);rect(g,124,188,22,74,solid('#ffffff'),8);}
function armor(f,v,max,kind){const g=group(f,'armor bar');plate(g,70,2250,1039,220,{c:36});img(g,'perk_armor_plating',96,2272,90);text(g,'ARMOR',200,2284,300,52,{align:'LEFT'});text(g,v+' / '+max,640,2284,440,52,{align:'RIGHT'});bar(g,100,2376,979,66,v/max,kind);}
function slots(f,list){const g=group(f,'perk row');list.forEach(([id,st],i)=>{const x=70+i*184,y=2050;oct(g,x,y+6,164,164,36,solid('#141728'));
  oct(g,x,y,164,164,36,grad('#3a4468','#242b45'),id?'#14adf9':'#8e97b8',6);if(id){img(g,'perk_'+id,x+17,y+14,130);if(st)text(g,st,x+80,y+108,100,42);}else g.children.at(-1).opacity=.5;});}
function top(f){pause(f);const t=group(f,'timer');plate(t,424,140,331,230,{c:44,top:'#4a4b6a',bot:'#242b45'});text(t,'TIME',424,156,331,42,{color:'#fcdf3f'});text(t,'22',424,210,331,116);
  coins(group(f,'coins'),784,170,'1 250');const s=group(f,'safe zone bar');bar(s,140,420,899,84,.42,'green','SAFE ZONE 42%');}
let f=shot('v5 / hud',0); top(f); slots(f,[['rapid_fire','x2'],['pierce',''],[null],[null]]); armor(f,96,150,'green'); out.push(f.id);
// perk gates: two world-space gates with what each one gives, the pick window and the reroll
f=shot('v5 / hud_perk_gates',1); top(f);
const toast=group(f,'toast');text(toast,'Rapid Fire x2',0,545,1179,76,{color:'#fcdf3f',sw:9});
[['frost','Frost','Zombies 12% slower',80,'#14adf9'],['multishot','Multishot','+1 bullet',619,'#9b4bff']].forEach(([id,n,d,x,c])=>{const g=group(f,'gate '+id);
  for(const px of [x,x+450]){oct(g,px,760,30,640,12,grad('#c9d6f0','#515b80'),'#141728',5);circle(g,px-5,730,40,grad('#fcdf3f','#fcc00b'));}
  const p=rect(g,x+30,800,420,520,solid(c,.45),24);p.strokes=[solid('#ffffff',.8)];p.strokeWeight=5;
  img(g,'perk_'+id,x+100,830,280);text(g,n,x+10,1120,460,62);text(g,d,x+10,1210,460,40);});
const w=group(f,'pick window');text(w,'Shoot a gate to take its perk',0,1450,1179,48);bar(w,290,1530,599,44,.6,'gold');
btn(group(f,'reroll button'),339,1620,500,150,'REROLL','teal',{icon:'playAd',size:62});
slots(f,[['rapid_fire','x2'],['pierce',''],[null],[null]]); armor(f,96,150,'green'); out.push(f.id);
// boss: no clock, a health bar with its ghost, the banner and a red vignette
f=shot('v5 / hud_boss',2);
const vg=rect(f,0,0,1179,2556,{type:'GRADIENT_RADIAL',gradientTransform:[[1,0,0],[0,1,0]],gradientStops:[{position:.55,color:{r:.9,g:.05,b:.05,a:0}},{position:1,color:{r:.9,g:.05,b:.05,a:.7}}]});vg.name='vignette';
pause(f);coins(group(f,'coins'),784,170,'1 250');
const hp=group(f,'boss health');bar(hp,170,400,939,100,.8,'gold');bar(hp,170,400,939,100,.62,'red');img(hp,'skull',50,366,170);text(hp,'BRUTE',170,330,939,56,{color:'#ff5a68'});
const bn=group(f,'boss banner');ribbon(bn,640,'BOSS!',760,120);
slots(f,[['rapid_fire','x2'],['pierce',''],['incendiary',''],[null]]); armor(f,41,150,'red'); out.push(f.id);
// first run: the finger
f=shot('v5 / hud_hint',3); top(f); rect(f,0,520,1179,1500,solid('#05060f',.35)).name='dim';
const h=group(f,'hint finger');const ring=(x,o)=>{const c=circle(h,x,1650,150,solid('#ffffff',o));c.strokes=[solid('#ffffff')];c.strokeWeight=6;};
ring(230,.1);ring(800,.3);rect(h,380,1716,420,18,solid('#ffffff',.6),9);img(h,'pointer',780,1690,260);
text(h,'Drag to aim the turret',0,1960,1179,60); slots(f,[[null],[null],[null],[null]]); armor(f,150,150,'green'); out.push(f.id);
return out;
