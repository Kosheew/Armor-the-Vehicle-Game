// T-101 redesign of every screen, rebuilt inside the old frame (same node id and place).
// run in Figma: sh Docs/Art/figma/build_v6.sh   |   preview: node Docs/Art/figma/preview.js <outDir>
// Frame 1179x2556; the game only ever widens it (CanvasScaler Expand), so content is a centred 1179 column.
// Safe area: everything but backgrounds stays in y 177..2454 (preview.js --check).
const SCREENS={};
const PV=typeof PREVIEW!=='undefined';
if(!PV&&page.name!=='Screens')throw new Error('open the Screens page first');

H.chest=H.chestRed=H.chestA; // one chest, design A

function group(p,name,x,y,w,h){const g=figma.createFrame();g.name=name;g.resize(w,h);g.fills=[];g.clipsContent=false;return add(p,g,x,y);}
function backdrop(f,W,dim=0){img(f,'road',0,0,W,2556,'FILL').name='background road';if(dim)rect(f,0,0,W,2556,solid('#05060f',dim)).name='dim';}
function chip(p,x,y,w,h,label,kind='red',size=44){const k=KIND[kind],g=group(p,'tag '+label,x,y,w,h);
  oct(g,0,0,w,h,h*.28,grad(k[0],k[1]),k[2],5);text(g,label,0,(h-size*1.36)/2,w,size,{outline:k[3]});return g;}
// ribbon() from lib.js with a colour per game mode
function header(p,y,label,kind='orange',w=900,size=100){const k=KIND[kind],x=(1179-w)/2,h=180,g=group(p,'header '+label,x,y,w,h);
  const path=(dy,fill,s)=>{const v=figma.createVector();v.vectorPaths=[{windingRule:'NONZERO',data:`M 70 0 L ${w-70} 0 L ${w} ${h/2} L ${w-70} ${h} L 70 ${h} L 0 ${h/2} Z`}];v.fills=[fill];v.strokes=s?[solid(s)]:[];v.strokeWeight=7;v.strokeAlign='INSIDE';add(g,v,0,dy);return v;};
  path(14,solid(k[2])).effects=[drop()];path(0,grad(k[0],k[1]),k[2]);hazard(g,74,22,52,h-44);hazard(g,w-126,22,52,h-44);
  const t=text(g,label,0,0,10,size,{outline:k[3],sw:9});t.textAutoResize='WIDTH_AND_HEIGHT';while(t.width>w-310)t.fontSize-=4;t.x=(w-t.width)/2;t.y=(h-t.height)/2;return g;}
function wallet(p,x,y,v,plus){const g=group(p,'wallet',x,y,plus?420:350,130);
  plate(g,50,14,plus?340:300,102,{c:28,top:'#4a4b6a',bot:'#242b45'});text(g,v,130,28,plus?170:200,58);img(g,'coin',0,0,132);
  if(plus)btn(g,298,20,86,74,'+','green',{size:60});return g;}
// card with a colour: steel plate, or a KIND one
function card(p,x,y,w,h,kind){const k=kind&&KIND[kind];plate(p,x,y,w,h,k?{c:34,top:k[0],bot:k[1],edge:k[2]}:{c:34});}

// ---------- main menu ----------
SCREENS.main_menu_v2=(f,c,W)=>{
  f.insertChild(0,c); backdrop(f,W); f.appendChild(c);
  img(c,'logo',239,190,700);
  img(c,'pedestal',115,1185,950,482);
  img(c,'car',189,725,800);
  const rail=(x,y,icon,label,kind,mark)=>{const g=group(f,'button '+label,x,y,196,240);card(g,0,0,196,186,kind);img(g,icon,18,13,160);
    plate(g,0,170,196,68,{c:18,top:'#2c3654',bot:'#171d32'});text(g,label,0,175,196,44);if(mark)badge(g,142,-22,mark,76);};
  [['noAds','NO ADS','orange'],['chestRed','OFFER','purple'],['tasks','TASKS','steel','1']].forEach(([i,l,k,m],n)=>rail(30,372+n*290,i,l,k,m));
  [['calendar','DAILY','orange','!'],['wheel','SPIN','purple'],['crown','PASS','steel']].forEach(([i,l,k,m],n)=>rail(W-226,372+n*290,i,l,k,m));
  wallet(f,36,184,'1 250',true);
  const s=group(f,'button settings',W-172,184,132,140);card(s,0,0,132,132,'steel');img(s,'gear',20,20,92);

  const w=group(c,'win chest',180,1570,820,170);card(w,0,0,820,170);img(w,'chest',-20,-40,230);
  text(w,'WIN CHEST',230,14,560,58,{align:'LEFT'});bar(w,230,94,550,56,3/5,'gold','3 / 5');
  const b=btn(c,115,1864,950,236,'LEVEL 12','orange',{size:132});hazard(b,70,38,52,160);hazard(b,828,38,52,160);
  chip(c,330,1764,520,92,'HARD · x2 COINS','red',46);
  nav(f,W,2);
};
function nav(f,W,sel){const g=group(f,'nav bar',0,2146,W,410);
  rect(g,0,44,W,366,grad('#3a4266','#1a2038'));hazard(g,0,44,W,22);const x0=(W-1179)/2;
  [['cart','SHOP'],['car','GARAGE'],['home','HOME'],['map','ROAD'],['trophy','RANKS']].forEach(([ic,l],i)=>{const x=x0+i*235.8+14,s=i===sel;
    const t=group(g,'tab '+l,x,0,208,300);if(s)card(t,0,0,208,300,'orange');
    img(t,ic,s?10:25,s?8:66,s?190:160);text(t,l,-10,s?212:226,230,s?52:44);});}

// ---------- shop ----------
SCREENS.shop_screen=(f,c,W)=>{
  backdrop(f,W,.7); f.appendChild(c);
  topBar(f,W);
  header(c,338,'SHOP','gold',760,110);
  const s=group(c,'starter pack',40,544,1099,504);card(s,0,0,1099,504,'purple');
  text(s,'STARTER PACK',40,26,620,70,{align:'LEFT'});chip(s,610,30,450,78,'ENDS IN 47:59:12','red',44);
  well(s,32,130,500,190);img(s,'coins_large',34,100,250);text(s,'6 000',270,180,260,84,{color:'#fcdf3f'});
  well(s,556,130,512,190);img(s,'chestA',590,105,230);text(s,'x2',830,175,200,100,{color:'#fcdf3f'});
  btn(s,180,340,740,140,'$2.99','green',{size:90});
  const pack=(y,h,art,sz,amount,price,kind,tag)=>{const g=group(c,'coins '+amount,40,y,1099,h);card(g,0,0,1099,h,kind);
    well(g,28,24,290,h-48);img(g,art,173-sz/2,h/2-sz/2,sz);
    text(g,amount,330,h/2-(tag?30:66),390,96,{color:'#ffffff'});if(tag)chip(g,362,h/2-98,326,70,tag,'red',40);
    btn(g,740,(h-166)/2,324,150,price,'green',{size:66});};
  pack(1070,230,'coins',220,'1 200','$0.99');
  pack(1322,256,'coins_medium',270,'8 000','$4.99','teal','POPULAR');
  pack(1600,290,'coins_large',320,'18 000','$9.99','gold','BEST VALUE');
  const row=(y,icon,title,sub,label,kind,o)=>{const g=group(c,'row '+title,40,y,1099,210);card(g,0,0,1099,210);
    img(g,icon,52,14,180);text(g,title,270,30,450,70,{align:'LEFT'});text(g,sub,270,122,450,40,{align:'LEFT',color:'#c9c4d8'});
    btn(g,740,24,324,150,label,kind,o);};
  row(1922,'noAds','NO ADS','No banners or pop-ups','$4.99','green',{size:66});
  row(2156,'coins','FREE 100','5 of 5 left today','WATCH','teal',{size:52,icon:'playAd'});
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

// ---------- garage ----------
function topBar(f,W,plus){wallet(f,36,184,'1 250',plus);closeX(f,W-176,184,136);}
SCREENS.garage=(f,c,W)=>{
  backdrop(f,W,.4); f.appendChild(c); topBar(f,W);
  header(c,338,'GARAGE','orange',760,108);
  img(c,'pedestal',209,800,760,386); img(c,'car',249,450,680);
  btn(c,844,980,295,150,'LOADOUT','steel',{size:50});
  [['turret','Turret Damage','LV 4','x1.6 » x1.75',.2,'97'],['bolt','Fire Rate','LV 3','0.42s » 0.39s',.15,'115'],['shield','Armor','LV 20','x4.0',1],['coins','Coin Bonus','LV 16','x2.6 » x2.7',.8,'1 416',true]].forEach(([ic,n,lv,v,ratio,cost,poor],i)=>{
    const g=group(c,'upgrade '+n,40,1192+i*250,1099,232);card(g,0,0,1099,232);well(g,24,22,188,188,30);img(g,ic,38,42,160);
    text(g,n,240,20,500,58,{align:'LEFT'});text(g,lv,240,98,160,44,{align:'LEFT',color:'#fcdf3f'});text(g,v,385,96,355,48,{align:'LEFT',color:'#7cff4a'});
    bar(g,240,176,480,40,ratio,ratio===1?'green':'orange');
    if(!cost)btn(g,750,44,320,144,'MAX','gold',{size:64});
    else{const b=btn(g,750,44,320,144,cost,poor?'disabled':'green',{size:60,icon:'coin'});if(poor)b.findOne(n=>n.type==='TEXT').fills=[solid('#ff5a68')];}});
  btn(c,139,2212,900,200,'LEVEL 12','orange',{size:100});
};

// ---------- win ----------
SCREENS.win=(f,c,W)=>{
  backdrop(f,W,.55); f.appendChild(c); img(c,'rays',-61,160,1300);
  text(c,'LEVEL 12',0,165,1179,120);
  header(c,330,'YOU WIN!','orange',960,128);
  chip(c,390,540,400,88,'HARD · x2','red',50);
  img(c,'coins_large',249,620,680,566);
  const g=group(c,'reward',190,1220,799,330);card(g,0,0,799,330);img(g,'coin',60,30,170);
  text(g,'+450',250,20,500,160,{align:'LEFT',color:'#7cff4a'});text(g,'BOSS BONUS +150',0,230,799,58,{color:'#fcdf3f'});
  btn(c,129,1630,920,280,'CLAIM X2','teal',{icon:'playAd',size:120});
  btn(c,264,1975,650,190,'LEVEL 13','orange',{size:92});
  btn(c,404,2260,370,150,'HOME','steel',{size:58});
};

// ---------- battle HUD ----------
const SLOTS=[['rapid_fire','x2'],['pierce',''],[null],[null]];
function hud(f,c,W){
  img(f,'gameplay_clean',0,0,W,2556,'FILL').name='gameplay shot'; f.appendChild(c);
  const p=group(f,'pause button',40,190,160,170);card(p,0,0,160,160,'steel');rect(p,46,40,26,80,solid('#ffffff'),9);rect(p,90,40,26,80,solid('#ffffff'),9);
  const t=group(c,'timer',414,188,351,240);card(t,0,0,351,240);text(t,'TIME',0,14,351,46,{color:'#fcdf3f'});text(t,'22',0,66,351,130);
  wallet(f,W-374,200,'1 250');
  bar(group(c,'safe zone bar',100,460,979,96),0,0,979,96,.42,'gold','SAFE ZONE 42%');
}
function perks(c){const g=group(c,'perk row',70,1980,1039,200);SLOTS.forEach(([id,st],i)=>{const x=i*214;
  if(!id){const e=oct(g,x,0,196,196,44,solid('#10142a',.35),'#8e97b8',5);e.opacity=.45;e.name='empty perk slot';return;}
  card(g,x,0,196,196,'steel');img(g,'perk_'+id,x+18,16,160);if(st)text(g,st,x+90,132,120,52);});}
function armor(c,v,max,kind){const g=group(c,'armor bar',60,2204,1059,240);card(g,0,0,1059,240);
  img(g,'perk_armor_plating',30,18,110);text(g,'ARMOR',160,34,340,60,{align:'LEFT'});text(g,v+' / '+max,560,34,468,60,{align:'RIGHT'});bar(g,34,134,991,78,v/max,kind);}
SCREENS.hud=(f,c,W)=>{hud(f,c,W);perks(c);armor(c,96,150,'green');};
SCREENS.hud_perk_gates=(f,c,W)=>{
  hud(f,c,W);
  [['frost','Frost','-12%','ZOMBIE SPEED',60,'#0a7fd0'],['multishot','Multishot','+1','BULLET',619,'#7a2fe0']].forEach(([id,n,v,u,x,col_])=>{const g=group(c,'gate '+id,x,620,500,830);
    for(const px of [0,470]){oct(g,px,30,30,800,12,grad('#c9d6f0','#515b80'),'#141728',5);circle(g,px-9,0,48,grad('#fcdf3f','#fcc00b'));}
    const p=rect(g,30,80,440,680,solid(col_,.86),30);p.name='gate panel';p.strokes=[solid('#ffffff')];p.strokeWeight=8;
    img(g,'perk_'+id,110,110,280);text(g,n,30,400,440,70);text(g,v,30,490,440,150,{color:'#fcdf3f',sw:12});text(g,u,30,660,440,54);});
  const w=group(c,'pick window',90,1490,999,150);card(w,0,0,999,150);text(w,'Shoot a gate to take its perk',0,10,999,50);bar(w,120,92,759,36,.6,'gold');
  btn(c,289,1700,600,180,'REROLL','teal',{icon:'playAd',size:80});
  perks(c);armor(c,96,150,'green');};

// ---------- season pass ----------
SCREENS.season_pass_screen=(f,c,W)=>{
  backdrop(f,W,.7); f.appendChild(c); topBar(f,W,true);
  header(c,338,'SEASON PASS','purple',900,100);
  const t=group(c,'tier progress',40,542,1099,200);card(t,0,0,1099,200,'purple');img(t,'crown',30,20,160);
  text(t,'TIER 8',220,14,420,76,{align:'LEFT'});text(t,'18 DAYS LEFT',610,28,450,48,{align:'RIGHT',color:'#fcdf3f'});bar(t,220,120,840,58,.7,'gold','70 / 100');
  chip(c,60,766,440,90,'FREE','teal',56);chip(c,679,766,440,90,'PREMIUM','gold',56);
  rect(c,581,878,16,1110,solid('#d4a328'),8).name='tier line';
  const cell=(g,x,kind,art,v,state)=>{card(g,x,0,440,212,kind);img(g,art,x+24,18,176);if(v)text(g,v,x+200,58,220,72);
    if(state==='done')img(g,'check',x+356,-10,96);if(state==='lock')img(g,'lock',x+370,-8,78);
    if(state==='claim')btn(g,x+196,110,226,78,'CLAIM','orange',{size:46});};
  [[6,'coins','100','done'],[7,'coins','100','done'],[8,'coins','100','claim'],[9,'coins','100','lock'],[10,'chestA','x1','lock']].forEach(([n,a,v,st],i)=>{
    const g=group(c,'tier '+n,0,878+i*224,1179,220);
    if(st==='claim'){cell(g,60,'teal',a,'',st);text(g,v,260,20,220,72);}else cell(g,60,'teal',a,v,st);
    cell(g,679,'purple','coins_medium','200','lock');
    oct(g,539,56,100,100,30,st==='lock'?grad('#8a94b8','#515b80'):grad('#ffe34a','#f2a900'),'#ffffff',5);text(g,n,539,72,100,48);});
  text(c,'PREMIUM: CHESTS AT TIERS 15 & 30',0,2015,1179,48,{color:'#fcdf3f'});
  btn(c,89,2150,1000,250,'UNLOCK PREMIUM  $5.99','green',{size:76});
};

// ---------- daily tasks ----------
SCREENS.daily_tasks_popup=(f,c,W)=>{
  backdrop(f,W,.66); f.appendChild(c); panel(c,40,420,1099,2020);
  header(c,344,'DAILY TASKS','orange',920,100); closeX(c,1003,184,136);
  chip(c,340,558,500,84,'RESET IN 08:12','steel',46);
  [['skull','Smash 100 zombies','100 / 100',1,'40'],['target','Win 3 levels','2 / 3',2/3,'50'],['wrench','Buy 2 upgrades','0 / 2',0,'50']].forEach(([ic,n,v,ratio,coin],i)=>{
    const g=group(c,'task '+(i+1),120,664+i*370,939,340);card(g,0,0,939,340);img(g,ic,24,24,170);
    text(g,n,220,30,700,62,{align:'LEFT'});bar(g,220,130,690,66,ratio,'gold',v);
    img(g,'coin',220,224,100);text(g,coin,336,238,130,66,{align:'LEFT'});text(g,'+15 pass pts',430,246,250,40,{align:'LEFT',color:'#c9c4d8'});
    if(ratio===1)btn(g,690,218,225,100,'CLAIM','green',{size:58});});
  const b=group(c,'all done bonus',120,1782,939,330);card(b,0,0,939,330,'purple');img(b,'gift',30,45,240);
  text(b,'ALL 3 DONE',300,40,600,70,{align:'LEFT'});img(b,'coin',300,140,90);text(b,'+40',405,148,300,70,{align:'LEFT',color:'#fcdf3f'});
  bar(b,300,246,600,56,1/3,'gold','1 / 3');
  text(c,'New tasks every day',40,2190,1099,46,{color:'#c9c4d8'});
};

// ---------- road ----------
SCREENS.road_map_screen=(f,c,W)=>{
  backdrop(f,W,.25); f.appendChild(c); topBar(f,W,true);
  header(c,338,'RUSTY JUNKYARD','orange',1060,86);
  bar(c,200,542,780,74,.1,'gold','AREA 2 · 1 / 10');
  const pts=Array.from({length:10},(_,i)=>[i%2?400:780,2000-i*142]);
  for(let i=0;i<pts.length-1;i++)for(const k of [.3,.43,.57,.7]){const [a,b]=[pts[i],pts[i+1]];circle(c,a[0]+(b[0]-a[0])*k-15,a[1]+(b[1]-a[1])*k-15,30,solid('#fcdf3f',i<1?1:.55)).name='path dot';}
  pts.forEach(([x,y],i)=>{const n=11+i,now=n===12,done=n<12,boss=n===15||n===20,d=now?210:boss?190:150;
    const g=group(c,'level '+n,x-d/2,y-d/2,d,d);card(g,0,0,d,d,now?'gold':done?'orange':boss?'red':'steel');text(g,n,0,d/2-d*.3,d,d*.42);
    if(done)for(let s=0;s<3;s++)img(g,'star',d/2-105+s*70,-60,70);
    if(!done&&!now&&!boss)img(g,'lock',d-55,d-55,64);
    if(boss){chip(g,d/2-95,d-30,190,70,'BOSS','red',44);img(g,'chestA',x>590?d+20:-220,-10,200);}});
  img(c,'car',20,1690,330);
  btn(c,139,2190,900,230,'LEVEL 12','orange',{size:116});
};

// ---------- ranks ----------
SCREENS.leaderboard_screen=(f,c,W)=>{
  backdrop(f,W,.7); f.appendChild(c); topBar(f,W,true);
  header(c,338,'GOLD LEAGUE','orange',900,100);
  img(c,'rays',139,380,900).opacity=.5;
  img(c,'podium',59,788,1060,554);
  [['avatar2','Roxy','352',130,638],['avatar1','Diesel','390',459,534],['avatar3','Mad Mike','318',788,688]].forEach(([a,n,pts,x,y])=>{const g=group(c,'winner '+n,x,y,260,360);
    img(g,a,40,0,180,206);text(g,n,-30,206,320,56);text(g,pts,-30,276,320,50,{color:'#fcdf3f'});});
  [[4,'avatar4','Rusty','287'],[5,'avatar1','Tank','251'],[6,'avatar2','You','220'],[7,'avatar3','Vulture','196'],[8,'avatar4','Nitro','154']].forEach(([n,a,name,pts],i)=>{
    const g=group(c,'row '+name,40,1366+i*142,1099,130);card(g,0,0,1099,130,name==='You'?'orange':null);
    text(g,n,20,27,110,60);img(g,a,140,5,110,120);text(g,name,280,23,500,64,{align:'LEFT'});text(g,pts+' pts',720,27,340,60,{align:'RIGHT',color:name==='You'?'#ffffff':'#fcdf3f'});});
  const goal=group(c,'next league goal',90,2086,999,110);card(goal,0,0,999,110,'purple');text(goal,'180 pts to PLATINUM · +450',0,20,909,50);img(goal,'coin',880,6,100);
  btn(c,229,2220,720,164,'PLAY','orange',{size:96});
  text(c,'You race against computer drivers',0,2404,1179,40,{color:'#c9c4d8'});
};

// ---------- lucky wheel ----------
SCREENS.lucky_wheel_screen=(f,c,W)=>{
  backdrop(f,W,.55); f.appendChild(c); topBar(f,W);
  header(c,338,'LUCKY SPIN','orange',900,104);
  text(c,'Free spin every 12 hours',0,544,1179,52);
  img(c,'rays',-61,490,1300).opacity=.6;
  const g=group(c,'wheel',49,630,1081,1150);img(g,'wheelDisc',0,60,1081);
  const cx=540,cy=600;
  ['150','100','chest','300','chest','75','1000','chest'].forEach((v,i)=>{const a=(i*45+22.5-90)*Math.PI/180,big=v==='1000'||v==='chest';
    const x=cx+Math.cos(a)*330,y=cy+Math.sin(a)*330;
    if(v==='chest')img(g,'chestA',x-100,y-95,200);
    else{img(g,'coins',x-(big?85:65),y-(big?105:80),big?170:130);text(g,v,x-150,y+(big?22:14),300,big?86:62,big?{color:'#fcdf3f'}:{});}});
  img(g,'wheelPointer',460,0,160,217);img(g,'star',450,510,180);
  btn(c,139,1800,900,250,'SPIN FREE','orange',{size:120});
  btn(c,229,2120,720,180,'SPIN AGAIN','teal',{icon:'playAd',size:74});
  text(c,'3 left today · next free spin in 08:12:40',0,2360,1179,44,{color:'#c9c4d8'});
};

// ---------- offers ----------
SCREENS.starter_offer_popup=(f,c,W)=>{
  backdrop(f,W,.7); f.appendChild(c); panel(c,54,430,1072,1940);
  header(c,350,'STARTER PACK','purple',960,100); closeX(c,1003,184,136);
  chip(c,320,560,540,90,'ENDS IN 47:59:12','red',50);
  img(c,'rays',-31,510,1240).opacity=.7;
  img(c,'car',290,660,600);img(c,'coins_large',110,990,480,400);img(c,'chestA',640,1020,400,385);
  const tile=(x,art,v)=>{const g=group(c,'reward '+v,x,1450,460,280);card(g,0,0,460,280,'purple');img(g,art,20,60,170);text(g,v,180,v.length>3?70:40,270,v.length>3?80:100,{color:'#fcdf3f'});text(g,art==='coins'?'coins':'chests',180,180,270,52);};
  tile(110,'coins','6 000');tile(609,'chestA','x2');
  btn(c,139,1820,900,250,'$2.99','green',{size:140});
  text(c,'One time offer',54,2130,1072,52,{color:'#c9c4d8'});
};
SCREENS.no_ads_popup=(f,c,W)=>{
  backdrop(f,W,.7); f.appendChild(c); panel(c,54,430,1072,1940);
  header(c,350,'REMOVE ADS','orange',920,104); closeX(c,1003,184,136);
  img(c,'rays',139,490,900).opacity=.6;img(c,'noAds',334,600,510,560);
  [['noAds','No pop-up ads'],['noBanner','No banner ads'],['playAd','Reward videos stay optional']].forEach(([ic,s_],i)=>{
    const g=group(c,'benefit '+(i+1),130,1240+i*180,919,160);card(g,0,0,919,160);img(g,ic,30,20,120);text(g,s_,180,44,720,52,{align:'LEFT'});});
  btn(c,139,1840,900,250,'$4.99','green',{size:140});
  text(c,'Restore purchases',54,2180,1072,56,{color:'#c9c4d8'});
};

// ---------- pause and settings ----------
function switches(c,y,states){[['sound','Sound'],['music','Music'],['vibrate','Vibration']].forEach(([ic,n],i)=>{
  const g=group(c,'row '+n,120,y+i*235,939,210);card(g,0,0,939,210);img(g,ic,32,30,150);text(g,n,220,60,450,68,{align:'LEFT'});toggle(g,686,52,states[i]);});}
SCREENS.pause=(f,c,W)=>{
  backdrop(f,W,.66); f.appendChild(c); panel(c,54,390,1072,2060);
  header(c,310,'PAUSED','orange',900,112);
  switches(c,590,[true,false,true]);
  btn(c,129,1620,920,300,'CONTINUE','orange',{size:128});
  btn(c,289,2030,600,170,'QUIT TO MENU','red',{size:60});
  text(c,'Version 1.0.0',54,2270,1072,40,{color:'#c9c4d8'});
};
SCREENS.settings=(f,c,W)=>{
  backdrop(f,W,.66); f.appendChild(c); panel(c,54,690,1072,1420);
  header(c,610,'SETTINGS','orange',900,112); closeX(c,1003,444,136);
  switches(c,890,[true,true,true]);
  btn(c,214,1670,750,190,'PRIVACY POLICY','steel',{size:64});
  text(c,'Version 1.0.0',54,1930,1072,40,{color:'#c9c4d8'});
};

// ---------- build ----------
const made=[];
for(const [i,name] of (PV?[PREVIEW.name]:Object.keys(SCREENS)).entries()){
  const W=PV?PREVIEW.W:1179;
  let f=page.children.find(n=>n.name===name||n.name==='v5 / '+name);const old=!!f;
  const stale=old?[...f.children]:[];
  if(!old){f=figma.createFrame();f.name=name;page.appendChild(f);f.x=col(i);f.y=NEW_Y+3000;}
  f.resize(W,2556);f.fills=[solid('#161a2c')];f.clipsContent=true;
  const c=group(f,'content',(W-1179)/2,0,1179,2556);
  SCREENS[name](f,c,W);
  stale.forEach(n=>n.remove()); // only after the new one drew: a failure keeps the old screen
  made.push(name+(old?' (in place)':' (new frame)'));
}
return made;
