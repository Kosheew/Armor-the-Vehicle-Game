// T-101 redesign of every screen, rebuilt inside the old frame (same node id and place).
// run in Figma: sh Docs/Art/figma/build_v6.sh   |   preview: node Docs/Art/figma/preview.js <outDir>
// Frame 1179x2556; the game only ever widens it (CanvasScaler Expand), so content is a centred 1179 column.
const SCREENS={};
const PV=typeof PREVIEW!=='undefined';
if(!PV&&page.name!=='Screens')throw new Error('open the Screens page first');

function group(p,name,x,y,w,h){const g=figma.createFrame();g.name=name;g.resize(w,h);g.fills=[];g.clipsContent=false;return add(p,g,x,y);}
function backdrop(f,W,dim=0){img(f,'road',0,0,W,2556,'FILL').name='background road';if(dim)rect(f,0,0,W,2556,solid('#05060f',dim)).name='dim';}
function chip(p,x,y,w,h,label,kind='red',size=44){const k=KIND[kind],g=group(p,'tag '+label,x,y,w,h);
  oct(g,0,0,w,h,h*.28,grad(k[0],k[1]),k[2],5);text(g,label,0,(h-size*1.36)/2,w,size,{outline:k[3]});return g;}
// ribbon() from lib.js with a colour per game mode
function header(p,y,label,kind='orange',w=900,size=100){const k=KIND[kind],x=(1179-w)/2,h=180,g=group(p,'header '+label,x,y,w,h);
  const path=(dy,fill,s)=>{const v=figma.createVector();v.vectorPaths=[{windingRule:'NONZERO',data:`M 70 0 L ${w-70} 0 L ${w} ${h/2} L ${w-70} ${h} L 70 ${h} L 0 ${h/2} Z`}];v.fills=[fill];v.strokes=s?[solid(s)]:[];v.strokeWeight=7;v.strokeAlign='INSIDE';add(g,v,0,dy);return v;};
  path(14,solid(k[2])).effects=[drop()];path(0,grad(k[0],k[1]),k[2]);hazard(g,74,22,52,h-44);hazard(g,w-126,22,52,h-44);
  text(g,label,130,h/2-size*.69,w-260,size,{outline:k[3],sw:9});return g;}
function wallet(p,x,y,v,plus){const g=group(p,'wallet',x,y,420,130);
  plate(g,50,14,340,102,{c:28,top:'#4a4b6a',bot:'#242b45'});text(g,v,130,28,plus?170:240,58);img(g,'coin',0,0,132);
  if(plus)btn(g,298,20,86,74,'+','green',{size:60});return g;}
// card with a colour: steel plate, or a KIND one
function card(p,x,y,w,h,kind){const k=kind&&KIND[kind];plate(p,x,y,w,h,k?{c:34,top:k[0],bot:k[1],edge:k[2]}:{c:34});}

// ---------- main menu ----------
SCREENS.main_menu_v2=(f,c,W)=>{
  f.insertChild(0,c); backdrop(f,W); f.appendChild(c);
  img(c,'logo',239,190,700);
  img(c,'pedestal',115,1210,950,482);
  img(c,'car',169,690,840);
  const rail=(x,y,icon,label,kind,mark)=>{const g=group(f,'button '+label,x,y,196,240);card(g,0,0,196,186,kind);img(g,icon,18,13,160);
    plate(g,0,170,196,68,{c:18,top:'#2c3654',bot:'#171d32'});text(g,label,0,175,196,44);if(mark)badge(g,142,-22,mark,76);};
  [['noAds','NO ADS','orange'],['chestRed','OFFER','purple'],['tasks','TASKS','steel','1']].forEach(([i,l,k,m],n)=>rail(30,340+n*290,i,l,k,m));
  [['calendar','DAILY','orange','!'],['wheel','SPIN','purple'],['crown','PASS','steel']].forEach(([i,l,k,m],n)=>rail(W-226,340+n*290,i,l,k,m));
  wallet(f,36,150,'1 250',true);
  const s=group(f,'button settings',W-172,142,132,140);card(s,0,0,132,132,'steel');img(s,'gear',20,20,92);

  const w=group(c,'win chest',180,1665,820,170);card(w,0,0,820,170);img(w,'chest',-20,-40,230);
  text(w,'WIN CHEST',230,14,560,58,{align:'LEFT'});bar(w,230,94,550,56,3/5,'gold','3 / 5');
  const b=btn(c,115,1925,950,250,'LEVEL 12','orange',{size:132});hazard(b,70,40,52,170);hazard(b,828,40,52,170);
  chip(c,330,1870,520,92,'HARD · x2 COINS','red',46);
  nav(f,W,2);
};
function nav(f,W,sel){const g=group(f,'nav bar',0,2196,W,360);
  rect(g,0,44,W,316,grad('#3a4266','#1a2038'));hazard(g,0,44,W,22);const x0=(W-1179)/2;
  [['cart','SHOP'],['car','GARAGE'],['home','HOME'],['map','ROAD'],['trophy','RANKS']].forEach(([ic,l],i)=>{const x=x0+i*235.8,s=i===sel;
    const t=group(g,'tab '+l,x,0,236,300);if(s)card(t,8,0,220,310,'orange');
    img(t,ic,s?23:38,s?8:76,s?190:160);text(t,l,0,s?214:232,236,s?52:44);});}

// ---------- shop ----------
SCREENS.shop_screen=(f,c,W)=>{
  backdrop(f,W,.7); f.appendChild(c);
  wallet(f,36,150,'1 250'); closeX(f,W-176,142,136);
  header(c,305,'SHOP','gold',760,110);
  const s=group(c,'starter pack',40,515,1099,510);card(s,0,0,1099,510,'purple');
  text(s,'STARTER PACK',40,26,620,70,{align:'LEFT'});chip(s,610,30,450,78,'ENDS IN 47:59:12','red',44);
  well(s,32,130,500,190);img(s,'coins_large',34,100,250);text(s,'6 000',270,180,260,84,{color:'#fcdf3f'});
  well(s,556,130,512,190);img(s,'chestA',590,105,230);text(s,'x2',830,175,200,100,{color:'#fcdf3f'});
  btn(s,180,340,740,140,'$2.99','green',{size:90});
  const pack=(y,h,art,sz,amount,price,kind,tag)=>{const g=group(c,'coins '+amount,40,y,1099,h);card(g,0,0,1099,h,kind);
    well(g,28,24,290,h-48);img(g,art,173-sz/2,h/2-sz/2,sz);
    text(g,amount,330,h/2-(tag?30:66),390,96,{color:'#ffffff'});if(tag)chip(g,362,h/2-98,326,70,tag,'red',40);
    btn(g,740,(h-166)/2,324,150,price,'green',{size:66});};
  pack(1050,230,'coins',220,'1 200','$0.99');
  pack(1310,260,'coins_medium',270,'8 000','$4.99','teal','POPULAR');
  pack(1600,290,'coins_large',320,'18 000','$9.99','gold','BEST VALUE');
  const row=(y,icon,title,sub,label,kind,o)=>{const g=group(c,'row '+title,40,y,1099,210);card(g,0,0,1099,210);
    img(g,icon,52,14,180);text(g,title,270,30,450,70,{align:'LEFT'});text(g,sub,270,122,450,40,{align:'LEFT',color:'#c9c4d8'});
    btn(g,740,24,324,150,label,kind,o);};
  row(1925,'noAds','NO ADS','No banners or pop-ups','$4.99','green',{size:66});
  row(2160,'coins','FREE 100','5 of 5 left today','WATCH','teal',{size:52,icon:'playAd'});
};

// ---------- wrecked ----------
function wrecked(f,c,W,poor){
  backdrop(f,W,.66); f.appendChild(c);
  panel(c,54,390,1072,2040);
  header(c,310,'WRECKED!','red',900,112);
  img(c,'skull',480,515,220);
  text(c,'SO CLOSE!',90,745,999,128,{color:'#fcdf3f'});
  text(c,'Only 8 s to the safe zone',90,915,999,56);
  bar(c,150,1010,879,96,22/30,'gold','22 / 30 s');
  const e=group(c,'earned',340,1150,500,150);card(e,0,0,500,150);img(e,'coin',52,10,130);text(e,'+120',190,16,290,88,{color:'#7cff4a'});
  btn(c,129,1360,920,280,'REVIVE FREE','teal',{icon:'playAd',size:104});
  btn(c,229,1720,720,190,'REVIVE  100',poor?'disabled':'green',{icon:'coin',size:76});
  if(poor)text(c,'Not enough coins',90,1940,999,46,{color:'#ff5a68'});
  btn(c,134,2085,440,170,'RETRY','steel',{size:64});btn(c,605,2085,440,170,'GARAGE','steel',{size:64});
}
SCREENS.wrecked=(f,c,W)=>wrecked(f,c,W,false);
SCREENS.wrecked_no_coins=(f,c,W)=>wrecked(f,c,W,true);

// ---------- build ----------
const made=[];
for(const [i,name] of (PV?[PREVIEW.name]:Object.keys(SCREENS)).entries()){
  const W=PV?PREVIEW.W:1179;
  let f=page.children.find(n=>n.name===name||n.name==='v5 / '+name);const old=!!f;
  if(old)for(const n of [...f.children])n.remove();
  else{f=figma.createFrame();f.name=name;page.appendChild(f);f.x=col(i);f.y=NEW_Y+3000;}
  f.resize(W,2556);f.fills=[solid('#161a2c')];f.clipsContent=true;
  const c=group(f,'content',(W-1179)/2,0,1179,2556);
  SCREENS[name](f,c,W);
  made.push(name+(old?' (in place)':' (new frame)'));
}
return made;
