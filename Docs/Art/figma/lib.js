// Shared "Night Ruins" drawing helpers for the Screens page (T-089). Prepended to every build script.
const page = figma.currentPage;
await figma.loadFontAsync({family:'Nunito',style:'Black'});
const H = {road:'64cdeedfa348765e1ee1032a293a6140171db711',coin:'351abf4b549314490ed03a549663ee532170161b',wrench:'76b30951af0f656fdfb23bc9f99bbbcc9e4b773f',logo:'9b9778fdaf41065cee0c2e5b9915db1bfdc79456',car:'e3454633f118bd0ede1905a73ec39557d2d250a4',noAds:'d9d3568490821def7c611b5d4d30616e85d59e45',chestRed:'df31999da623062cee8e95bc3e6b599680024a54',chestGold:'05828a3cf7f74b5245b804c24b5bf7afb36916e8',chestBlue:'fbe8d122cb3e01c9bbdf98eec032d34e3b290883',chestPink:'fb72ba135428b1f77d85b8be4b21f5573f663b8d',chestOpen:'7e2a5c3739e3a3f26a4a3edf6966f4501976f662',coins:'17a1a8bd9a672efa5b11ab7177c6a244ea972fd5',rays:'aaa3c129bf8a23bb76e130b1f2e40ab8c38d8430',rocket:'4c7a1f9206965ad1288d1193de95f7f0c8e180eb',bolt:'5351153a0d83149ee98534d435ff15505bc417f0',shield:'a205ca4e61a5ba26873102102fc339e8ffa7b5f3',star:'5feb5073ccd7013fce03b2070dbe0dc09ee921f3',skull:'0348bab769383909a324166ad49dde04bc625227',lock:'d767de49cc8488fabd9981ba2b72364ef63e8a74',check:'771507671b15f75a1f5d0dc4ff7a2ea1c793f6fe',playAd:'81f8f8715d98f4acde3e1561aa86ca2999ab203f',target:'63421c4c04ba9a38dc7271e0c0583600cb965793',zombie:'fd33a49703b8444243f665cf1c352f1b510cadbc',pedestal:'c11b45d910adad130c6b7650a1e0a55e1c8c492c',gift:'63443a413366dea3f31603f2a0669d8e36ea90e9',trophy:'2cfabed66eefc8d1e7b3a3826ef5fa0ee93dc61c',map:'241b68065d2db6061998e92087f1da73f5bf21be'};
const rgb=h=>({r:parseInt(h.slice(1,3),16)/255,g:parseInt(h.slice(3,5),16)/255,b:parseInt(h.slice(5,7),16)/255});
const solid=(h,o=1)=>({type:'SOLID',color:rgb(h),opacity:o});
const grad=(a,b)=>({type:'GRADIENT_LINEAR',gradientTransform:[[0,1,0],[-1,0,1]],gradientStops:[{position:0,color:{...rgb(a),a:1}},{position:1,color:{...rgb(b),a:1}}]});
const drop=(y=8,r=18,o=.4,c='#000000')=>({type:'DROP_SHADOW',offset:{x:0,y},radius:r,spread:0,color:{...rgb(c),a:o},visible:true,blendMode:'NORMAL'});
function add(p,n,x,y){p.appendChild(n);n.x=x;n.y=y;return n;}
// chamfered octagon
function oct(p,x,y,w,h,c,fill,stroke,sw=6,name='shape'){const v=figma.createVector();v.name=name;
  v.vectorPaths=[{windingRule:'NONZERO',data:`M ${c} 0 L ${w-c} 0 L ${w} ${c} L ${w} ${h-c} L ${w-c} ${h} L ${c} ${h} L 0 ${h-c} L 0 ${c} Z`}];
  v.fills=fill?[fill]:[];v.strokes=stroke?[solid(stroke)]:[];v.strokeWeight=sw;v.strokeAlign='INSIDE';return add(p,v,x,y);}
function rect(p,x,y,w,h,fill,r=0){const n=figma.createRectangle();n.resize(w,h);n.fills=[fill];n.cornerRadius=r;return add(p,n,x,y);}
function circle(p,x,y,d,fill){const n=figma.createEllipse();n.resize(d,d);n.fills=[fill];return add(p,n,x,y);}
function img(p,key,x,y,w,h=w,fit='FIT'){const n=figma.createRectangle();n.name='art '+key;n.resize(w,h);n.fills=[{type:'IMAGE',scaleMode:fit,imageHash:H[key]||key}];return add(p,n,x,y);}
function text(p,s,x,y,w,size,o={}){const t=figma.createText();t.fontName={family:'Nunito',style:'Black'};t.fontSize=size;t.characters=String(s);
  t.fills=[solid(o.color||'#ffffff')];t.textAlignHorizontal=o.align||'CENTER';t.textAlignVertical='CENTER';
  if(o.outline!==null){t.strokes=[solid(o.outline||'#0b0e1c')];t.strokeWeight=o.sw??Math.max(3,Math.round(size/12));t.strokeAlign='OUTSIDE';t.effects=[drop(Math.max(3,Math.round(size/12)),0,1,o.outline||'#0b0e1c')];}
  const h=Math.ceil(size*1.36*String(s).split('\n').length);t.resize(w,h);return add(p,t,x,y);}
function rivet(p,cx,cy,d=22){circle(p,cx-d/2,cy-d/2+3,d,solid('#141728'));circle(p,cx-d/2,cy-d/2,d,grad('#f4f8ff','#8c98b8'));}
function hazard(p,x,y,w,h=24){const f=figma.createFrame();f.name='hazard';f.resize(w,h);f.fills=[grad('#ffd93a','#f2a900')];f.clipsContent=true;add(p,f,x,y);
  for(let i=-h;i<w;i+=36){const v=figma.createVector();v.vectorPaths=[{windingRule:'NONZERO',data:`M ${h} 0 L ${h+18} 0 L 18 ${h} L 0 ${h} Z`}];v.fills=[solid('#241e26')];v.strokes=[];add(f,v,i,0);}return f;}
// big popup steel panel (same build as the v2 popups)
function panel(p,x,y,w,h,o={}){oct(p,x,y+14,w,h,60,solid('#171c2e')).effects=[drop()];oct(p,x,y,w,h,60,grad('#8e9cbc','#465273'),'#171c2e');
  oct(p,x+9,y+9,w-18,h-18,54,null,'#ffffff',3).opacity=.35;oct(p,x+52,y+52,w-104,h-104,40,grad('#2c3654','#171d32'),'#111526',7);
  for(const cy of [y+110,y+h/2,y+h-110]){rivet(p,x+28,cy);rivet(p,x+w-28,cy);} if(o.hazard!==false)hazard(p,x+126,y+h-82,w-252);}
// flat steel plate for cards, rows and HUD plaques
function plate(p,x,y,w,h,o={}){const c=o.c??24;oct(p,x,y+8,w,h,c,solid('#141728')).effects=[drop(6,14,.35)];
  oct(p,x,y,w,h,c,grad(o.top||'#5a6488',o.bot||'#303854'),o.edge||'#141728',5);oct(p,x+7,y+7,w-14,h-14,c-4,null,'#ffffff',3).opacity=.22;}
function well(p,x,y,w,h,c=18){oct(p,x,y,w,h,c,grad('#1c2240','#141a32'),'#0b0e1c',5);}
const KIND={orange:['#ffb43a','#f26a0a','#9a3a00','#6e2600'],teal:['#3fe0d0','#0e9fb0','#087889','#05535f'],green:['#7cff4a','#22b314','#127a0a','#0e6a12'],red:['#ff5a68','#d10111','#8a0010','#6a000c'],steel:['#8a94b8','#515b80','#262b44','#1c2240'],disabled:['#5a6180','#3a405c','#262b44','#262b44'],gold:['#ffe34a','#f2a900','#8a5a10','#6b3d00'],purple:['#b06cff','#7430d8','#3f178a','#2c0f66']};
function btn(p,x,y,w,h,label,kind='orange',o={}){const k=KIND[kind];const c=Math.min(34,h*.22);const g=figma.createFrame();g.name='button '+label;g.resize(w,h+16);g.fills=[];g.clipsContent=false;add(p,g,x,y);
  const dy=o.pressed?10:0;
  oct(g,0,16,w,h,c,solid(k[2])).effects=[drop(o.pressed?3:8,o.pressed?6:18)];oct(g,0,dy,w,h,c,grad(k[0],k[1]),k[2],6);
  oct(g,9,dy+9,w-18,h-18,c-6,null,'#ffffff',3).opacity=kind==='disabled'?.15:.55;rect(g,c+6,dy+15,w-2*c-12,h*.16,solid('#ffffff',kind==='disabled'?.06:.22),8);
  if(w>=420&&kind!=='disabled'){rivet(g,30,dy+h/2,18);rivet(g,w-30,dy+h/2,18);}
  const size=o.size||Math.round(h*.44);const col=kind==='disabled'?'#b9c0d8':(o.color||'#ffffff');
  let ic=o.icon?size*1.15:0, t=text(g,label,0,0,10,size,{color:col,outline:k[3],sw:7});
  t.textAutoResize='WIDTH_AND_HEIGHT';const total=t.width+(ic?ic+18:0);let tx=(w-total)/2;
  if(ic){img(g,o.icon,tx,dy+(h-ic)/2,ic);tx+=ic+18;}t.x=tx;t.y=dy+(h-t.height)/2-2;return g;}
function bar(p,x,y,w,h,ratio,kind='gold',label){oct(p,x,y,w,h,h*.3,solid('#0b0e1c'),kind==='gold'?'#d4a328':'#8e97b8',4);
  const k=KIND[kind];if(ratio>0)oct(p,x+7,y+7,Math.max(h,(w-14)*ratio),h-14,h*.2,grad(k[0],k[1]));
  if(label)text(p,label,x,y+h/2-h*.45,w,Math.round(h*.6),{sw:4});}
function badge(p,x,y,s='!',d=68){oct(p,x,y,d,d,d*.3,grad('#ff5a68','#d10111'),'#ffffff',5);text(p,s,x,y+d*.02,d,d*.6,{outline:'#6a000c',sw:3});}
function closeX(p,x=1000,y=150,d=130){oct(p,x,y+9,d,d,d*.29,solid('#8a0010')).effects=[drop()];oct(p,x,y,d,d,d*.29,grad('#ff5a68','#d10111'),'#8a0010',6);
  for(const a of [45,-45]){const r=rect(p,0,0,d*.52,d*.13,solid('#ffffff'),6);const rad=a*Math.PI/180,cx=x+d/2,cy=y+d/2,hw=r.width/2,hh=r.height/2;
    r.relativeTransform=[[Math.cos(rad),Math.sin(rad),cx-hw*Math.cos(rad)-hh*Math.sin(rad)],[-Math.sin(rad),Math.cos(rad),cy+hw*Math.sin(rad)-hh*Math.cos(rad)]];}}
function ribbon(p,y,label,w=880,size=88){const x=(1179-w)/2;const h=170;const path=(dy,f,s)=>{const v=figma.createVector();v.vectorPaths=[{windingRule:'NONZERO',data:`M 70 0 L ${w-70} 0 L ${w} ${h/2} L ${w-70} ${h} L 70 ${h} L 0 ${h/2} Z`}];v.fills=[f];v.strokes=s?[solid(s)]:[];v.strokeWeight=6;v.strokeAlign='INSIDE';add(p,v,x,y+dy);return v;};
  path(14,solid('#9a3a00')).effects=[drop()];path(0,grad('#ffb43a','#f26a0a'),'#9a3a00');hazard(p,x+74,y+22,56,h-44);hazard(p,x+w-130,y+22,56,h-44);
  text(p,label,x+130,y+h/2-size*.7,w-260,size,{outline:'#6e2600',sw:8});}
function coins(p,x,y,v){plate(p,x+50,y+16,270,98,{c:26,top:'#4a4b6a',bot:'#242b45'});text(p,v,x+120,y+32,190,54);img(p,'coin',x,y,130);}
function toggle(p,x,y,on){oct(p,x,y,220,104,30,on?grad('#7cff4a','#22b314'):grad('#3a405c','#262b44'),on?'#127a0a':'#0b0e1c',6);
  text(p,on?'ON':'OFF',on?x+10:x+100,y+25,110,40,{outline:on?'#0e6a12':'#0b0e1c'});oct(p,on?x+122:x+10,y+10,88,84,26,grad('#ffffff','#c9d0e8'),'#8e97b8',4);}
function bg(f,dim=0){img(f,'road',0,0,1179,2556,'FILL').name='background road';if(dim)rect(f,0,0,1179,2556,solid('#05060f',dim)).name='dim';}
function frame(name,x,y){for(const n of page.children)if(n.name===name)n.remove();const f=figma.createFrame();f.name=name;f.resize(1179,2556);f.fills=[solid('#161a2c')];f.clipsContent=true;page.appendChild(f);f.x=x;f.y=y;return f;}
const NEW_Y=8720, col=i=>-1300+1299*i;
