// Reward screens as layered state frames (idle > tension > burst > reward > claim), ready to animate.
const STATES=['1_idle','2_tension','3_burst','4_reward','5_claim'];
let seed=7; const rnd=()=>(seed=(seed*16807)%2147483647)/2147483647;
function rot(n,deg){const a=deg*Math.PI/180,c=Math.cos(a),s=Math.sin(a),hw=n.width/2,hh=n.height/2,cx=n.x+hw,cy=n.y+hh;
  n.relativeTransform=[[c,s,cx-hw*c-hh*s],[-s,c,cy+hw*s-hh*c]];return n;}
function named(n,name){n.name=name;return n;}
function group(f,name){const g=figma.createFrame();g.name=name;g.resize(1179,2556);g.fills=[];g.clipsContent=false;add(f,g,0,0);return g;}
function glow(f,cx,cy,d,o,color='#fff2a0'){const c=circle(f,cx-d/2,cy-d/2,d,{type:'GRADIENT_RADIAL',gradientTransform:[[1,0,0],[0,1,0]],gradientStops:[{position:0,color:{...rgb(color),a:o}},{position:1,color:{...rgb(color),a:0}}]});return named(c,'glow');}
function rays(f,cx,cy,d,o){const r=named(img(f,'rays',cx-d/2,cy-d/2,d),'rays');r.opacity=o;return r;}
// one text layer per letter so the title can drop in letter by letter
function title(f,s,y,size){const g=group(f,'title');const ts=[...s].map((ch,i)=>{const t=text(g,ch===' '?'.':ch,0,y,10,size,{color:'#fcdf3f',outline:'#6e2600',sw:10});t.textAutoResize='WIDTH_AND_HEIGHT';t.name='letter_'+String(i+1).padStart(2,'0')+'_'+ch;if(ch===' ')t.opacity=0;return t;});
  let x=(1179-ts.reduce((a,t)=>a+t.width,0))/2;for(const t of ts){t.x=x;x+=t.width;}return g;}
function confetti(f,n,y0,y1){const g=group(f,'confetti');const C=['#e2130f','#0883e0','#fcdf3f','#3cc22b','#9b4bff','#ffffff'];
  for(let i=0;i<n;i++){const r=rect(g,40+rnd()*1080,y0+rnd()*(y1-y0),18+rnd()*14,34+rnd()*20,solid(C[i%6]),6);r.name='confetti_'+String(i+1).padStart(2,'0');rot(r,rnd()*180);}return g;}
function coinBurst(f,cx,cy,n,rad){const g=group(f,'coins');for(let i=0;i<n;i++){const a=Math.PI*(.05+.9*i/(n-1)),r=rad*(.65+.35*rnd()),d=90+rnd()*70;
  const c=named(img(g,'coin',cx-Math.cos(a)*r-d/2,cy-Math.sin(a)*r-d/2,d),'coin_'+String(i+1).padStart(2,'0'));rot(c,rnd()*60-30);}return g;}
function sparks(f,cx,cy,rad){const g=group(f,'sparkles');for(let i=0;i<10;i++){const a=rnd()*6.28,d=30+rnd()*40,r=rad*(.6+.5*rnd());const s=figma.createStar();s.pointCount=4;s.innerRadius=.28;s.resize(d,d);s.fills=[solid('#fff8c0')];add(g,s,cx+Math.cos(a)*r,cy+Math.sin(a)*r*.7);s.name='spark_'+(i+1);}return g;}
function card(f,y,icon,amount,label){const g=group(f,'reward card');oct(g,249,y+14,681,640,56,solid('#141728')).effects=[drop(16,40,.5)];oct(g,249,y,681,640,56,grad('#5a7ad0','#2c3670'),'#fcdf3f',10);
  glow(g,589,y+260,600,.55);named(img(g,icon,329,y+40,520,420),'reward icon');text(g,amount,249,y+450,681,120,{color:'#7cff4a'}).name='amount';text(g,label,249,y+580,681,40);return g;}
function buttons(f,x2){btn(named(group(f,'button_claim_x2'),'button_claim_x2'),214,2020,750,190,x2,'teal',{icon:'playAd',size:76});btn(group(f,'button_claim'),264,2250,650,170,'CLAIM','orange',{size:76});}
// hero layers ----------------------------------------------------------------
function chestHero(f,state,cx,cy,s){const g=group(f,'chest');const x=cx-s/2,y=cy-s/2;named(img(g,'pedestal',cx-s*.6,cy+s*.22,s*1.2,s*.5),'pedestal');
  const L=k=>named(img(g,k,x,y,s),k);
  if(state<2){const parts=[L('chestBody')];if(state===1){named(glow(g,cx,cy+s*.02,s*.9,.55),'seam light');}parts.push(L('chestLid'));if(state===1){parts.forEach(n=>rot(n,-5));parts[1].y-=26;}}
  else{L('chestLidOpen');L('chestBody');L('chestCoins');}}
function giftHero(f,state,cx,cy,s){const g=group(f,'gift box');const x=cx-s/2,y=cy-s/2;named(img(g,'pedestal',cx-s*.6,cy+s*.25,s*1.2,s*.5),'pedestal');
  const body=named(img(g,'giftBody',x,y,s),'box body');if(state===1)glow(g,cx,cy-s*.05,s,.55).name='seam light';const lid=named(img(g,'giftLid',x,y,s),'box lid');
  if(state===1){rot(body,4);rot(lid,6);lid.y-=30;}if(state>=2){lid.y-=s*.55;lid.x+=s*.22;rot(lid,-28);}}
// same prize order as the wheel screen, clockwise from the top
const PRIZES=[['coins','150'],['coins','100'],['chestBlue','x1'],['coins','300'],['chestGold','x1'],['coins','75'],['coins','1000'],['chestRed','x1']];
function wheelHero(f,state,cx,cy,s){const g=group(f,'wheel');const R=[0,38,135,135,135][state];const disc=named(img(g,'wheelDisc',cx-s/2,cy-s/2,s),'wheel disc');rot(disc,R+22.5);
  const ring=group(g,'wheel prizes (move with disc)');
  PRIZES.forEach(([icon,v],i)=>{const a=(90-45*i+R)*Math.PI/180,px=cx+Math.cos(a)*s*.31,py=cy-Math.sin(a)*s*.31,d=s*.15;const p=group(ring,'prize_'+(i+1));img(p,icon,px-d/2,py-d*.7,d);text(p,v,px-90,py+d*.22,180,Math.round(s*.046),{sw:5});});
  named(img(g,'wheelPointer',cx-70,cy-s/2-50,140),'pointer');}
function winHero(f,state,cx,cy,s){const g=group(f,'hero');named(img(g,'pedestal',cx-s*.6,cy+s*.1,s*1.2,s*.5),'pedestal');named(img(g,'car',cx-s*.45,cy-s*.4,s*.9,s*.8),'car');
  if(state>=1){[-1,0,1].forEach((i,n)=>{const d=i?170:220;named(img(g,'star',cx+i*230-d/2,cy-s*.62-(i?0:50),d),'star_'+(n+1)).opacity=state===1&&n===2?.3:1;});}}
// sequences ------------------------------------------------------------------
const SEQ=[
 ['daily',14432,'DAILY GIFT',giftHero,'TAP TO OPEN',['coins','+125','DAY 4 reward'],'CLAIM X2'],
 ['chest',17288,'BOSS CHEST',chestHero,'OPEN',['coins','+250','Coins'],'CLAIM X2'],
 ['wheel',20144,'LUCKY SPIN',wheelHero,'SPIN',['coins','+300','Lucky Spin prize'],'SPIN AGAIN'],
 ['win',23000,'YOU WIN!',winHero,null,['coins','+450','HARD x2 and boss bonus'],'CLAIM X2']];
const out=[];
for(const [key,Y,head,hero,tap,prize,x2] of SEQ){seed=7+Y;
  STATES.forEach((st,s)=>{const f=frame('v5 / reward_'+key+'_'+st,col(s),Y);
    named(img(f,'road',0,0,1179,2556,'FILL'),'background');named(rect(f,0,0,1179,2556,solid('#0d0f26',[.6,.72,.6,.75,.75][s])),'dim');
    const cy=key==='wheel'?1180:1250, size=key==='wheel'?940:720;
    if(s>0)rays(f,589,s>=3?800:cy,1700,[0,.25,.9,.6,.6][s]);
    glow(f,589,cy,[500,900,1500,900,900][s],[.25,.6,.9,.35,.35][s]).name='back glow';
    title(f,head,key==='win'?330:300,key==='win'?170:128);
    if(s<3){hero(f,s,589,cy,size);if(s===1)sparks(f,589,cy,480);
      if(s===2){named(glow(f,589,cy-80,900,1,'#ffffff'),'flash');coinBurst(f,589,cy,16,560);confetti(f,44,480,1800);}
      if(s===0&&tap)btn(group(f,'button_open'),264,2150,650,190,tap,'orange',{size:76});}
    else{confetti(f,18,460,1300);card(f,620,prize[0],prize[1],prize[2]);hero(f,2,589,key==='wheel'?1750:1680,key==='wheel'?520:460);
      if(s===4)buttons(f,x2);}
    out.push(f.id);});}
const NOTES={
 daily:'DAILY GIFT — motion\n1 idle: box bobs 8 px, 1.6 s loop; title letters drop in, 0.05 s step\n2 tension 0.6 s: box shakes ±5°, faster; lid lifts 30 px; seam light grows\n3 burst 0.35 s: lid flies up and right (-28°), flash 0.12 s, coins fountain, confetti\n4 reward 0.45 s: card scales 0.3 > 1.08 > 1, amount counts up 0.6 s\n5 claim: buttons slide up 0.25 s; CLAIM X2 pulses 1.0 > 1.05, 1 s loop',
 chest:'BOSS CHEST — motion (after package reward-chest)\n1 idle: chest breathes 1.00 > 1.03, 1.4 s loop\n2 tension 0.8 s: trembling ±5°, rising pitch; light leaks from the seam\n3 burst 0.4 s: swap chestLid > chestLidOpen with squash 0.85 > 1.15 > 1; flash, ring, coins, confetti\n4 reward 0.45 s: card flies out of the chest at 1.1x; rays turn 20°/s\n5 claim: count up, coins fly to the HUD 0.7 s; Tap to continue',
 wheel:'LUCKY SPIN — motion\n1 idle: disc turns 6°/s, pointer still\n2 spin 3.5 s: ease-out cubic, 5 full turns; pointer flicks on every sector\n3 stop 0.4 s: overshoot 6° and back; winning sector flashes; confetti\n4 reward 0.45 s: card pops from the pointer\n5 claim: buttons slide up; SPIN AGAIN pulses (rewarded ad)',
 win:'LEVEL WIN — motion\n1 idle 0.5 s: car drives in from below; letters drop one by one, 0.05 s step\n2 tension 0.9 s: stars slam in one by one (0.3 s each), screen shake 6 px\n3 burst 0.4 s: flash, coin fountain, confetti from both sides\n4 reward: card pops, coins count up 0.8 s\n5 claim: CLAIM X2 pulses; CLAIM appears 1 s later'};
for(const [key,Y] of SEQ){const nm='v5 / note reward_'+key;for(const n of page.children)if(n.name===nm)n.remove();
  await figma.loadFontAsync({family:'Nunito',style:'Black'});const t=figma.createText();t.name=nm;t.fontName={family:'Nunito',style:'Black'};t.fontSize=40;t.characters=NOTES[key]+'\nLayers: background, dim, rays, back glow, title/letter_NN, hero parts, coins/coin_NN, confetti/confetti_NN, reward card, button_*.';t.fills=[solid('#c9c4d8')];t.resize(1100,800);t.textAutoResize='HEIGHT';page.appendChild(t);t.x=col(0)-1200;t.y=Y;}
return out;
