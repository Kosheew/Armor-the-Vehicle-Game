// The whole icon set on one frame.
const f=frame('v5 / icon_set',-1300+1299*4,11576); rect(f,0,0,1179,2556,grad('#3f4a72','#161a2c'));
text(f,'ICON SET · glossy toy',0,40,1179,70);
const GROUPS=[['Currency and rewards',['coin','coins','chestRed','chestBlue','chestGold','chestOpen','gift','giftBlue','star']],
 ['Navigation',['home','cart','map','trophy','crown','wheel','calendar','tasks']],
 ['Upgrades',['turret','bolt','shield','wrench']],
 ['Perks',['perk_armor_plating','perk_crit','perk_explosive_rounds','perk_frost','perk_heavy_rounds','perk_incendiary','perk_multishot','perk_pierce','perk_rapid_fire','perk_repair']],
 ['Settings and states',['gear','sound','music','vibrate','lock','check','noAds','playAd','skull','pointer','medal1','medal2','medal3']],
 ['Drivers',['avatar1','avatar2','avatar3','avatar4']]];
let y=150;
for(const [title,list] of GROUPS){text(f,title,40,y,900,44,{align:'LEFT',color:'#fcdf3f'});y+=66;
  list.forEach((k,i)=>{const x=40+(i%7)*157,cy=y+Math.floor(i/7)*196;well(f,x,cy,146,146,28);img(f,k,x+11,cy+11,124);text(f,k.replace('perk_','').replace('explosive_rounds','explosive').replace(/_/g,' '),x-10,cy+150,166,22,{sw:3});});
  y+=Math.ceil(list.length/7)*196+12;}
text(f,'At 72 px on a phone',40,y,900,44,{align:'LEFT',color:'#fcdf3f'});
['coin','chestRed','cart','trophy','wheel','calendar','turret','bolt','shield','gear','lock','perk_frost','perk_pierce'].forEach((k,i)=>img(f,k,44+i*85,y+76,72));
return f.id;
