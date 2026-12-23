const out=[];
// garage
let f=frame('v5 / garage',col(2),NEW_Y); bg(f,.35);
coins(f,40,140,'1 250'); closeX(f,1000,140); ribbon(f,320,'GARAGE',720);
img(f,'pedestal',174,800,830,358); img(f,'car',289,450,600);
[['target','Turret Damage','LV 4','x1.4 > x1.5','300','buy'],['bolt','Fire Rate','LV 3','0.42s > 0.39s','250','press'],['shield','Armor','LV 6','150 > 165','1 800','poor'],['coins','Coin Bonus','LV 10','x2.0','MAX','max']].forEach(([ic,n,lv,v,cost,st],i)=>{
  const y=1190+i*262;plate(f,40,y,1099,236,{c:34});well(f,66,y+28,180,180,30);img(f,ic,81,y+43,150);
  text(f,n,270,y+30,480,52,{align:'LEFT'});text(f,lv,270,y+102,120,40,{align:'LEFT',color:'#fcdf3f'});text(f,v,390,y+102,360,40,{align:'LEFT',color:'#7cff4a'});
  bar(f,270,y+168,460,40,i===3?1:[.4,.3,.6][i],i===3?'green':'orange');
  if(st==='max')btn(f,780,y+44,330,136,'MAX','gold',{size:58});
  else{const b=btn(f,780,y+44,330,136,cost,st==='poor'?'disabled':'green',{size:54,icon:'coin',pressed:st==='press'});if(st==='poor')b.findOne(n=>n.type==='TEXT').fills=[{type:'SOLID',color:{r:1,g:.35,b:.41}}];}});
btn(f,264,2250,650,190,'LEVEL 12','orange',{size:80}); out.push(f.id);
// win
f=frame('v5 / win',col(3),NEW_Y); bg(f,.55); img(f,'rays',-31,140,1240);
ribbon(f,330,'YOU WIN!',900,108);
oct(f,400,540,380,92,24,grad('#ff5a68','#d10111'),'#6a000c',5);text(f,'HARD  x2',400,554,380,48,{outline:'#6a000c'});
img(f,'coins',264,660,650);
plate(f,190,1330,799,300,{c:36,top:'#4a4b6a',bot:'#242b45'});
img(f,'coin',330,1360,130);text(f,'+450',470,1352,420,110,{color:'#7cff4a',align:'LEFT'});
text(f,'BOSS BONUS +150',190,1510,799,50,{color:'#fcdf3f'});
btn(f,214,1750,750,206,'CLAIM X2','teal',{icon:'playAd',size:84});
btn(f,264,2040,650,190,'LEVEL 13','orange',{size:80});
btn(f,40,2300,240,130,'HOME','steel',{size:46});
out.push(f.id);
// wrecked (normal + not enough coins)
[['wrecked',4,false],['wrecked_no_coins',5,true]].forEach(([name,c,poor])=>{
  const f=frame('v5 / '+name,col(c),NEW_Y); bg(f,.65); panel(f,54,420,1072,1980); ribbon(f,360,'WRECKED!',820,96); closeX(f,986,300);
  img(f,'skull',489,580,200);
  text(f,'You survived 22 / 30 s',100,810,979,58);bar(f,160,910,859,80,22/30,'green');text(f,'So close to the safe zone!',100,1015,979,44,{color:'#3fe0d0'});
  plate(f,300,1110,579,160,{c:30});img(f,'coin',370,1125,120);text(f,'+120',500,1142,340,80,{align:'LEFT'});
  if(poor){btn(f,214,1330,750,196,'REVIVE  300','disabled',{icon:'coin',size:70});text(f,'Not enough coins',100,1550,979,44,{color:'#ff5a68'});}
  else{btn(f,214,1330,750,196,'REVIVE  300','orange',{icon:'coin',size:70});text(f,'or',100,1550,979,44,{color:'#c9c4d8'});}
  btn(f,214,1630,750,196,'REVIVE FREE','teal',{icon:'playAd',size:70});
  btn(f,314,1900,550,160,'RETRY','green',{size:66}); btn(f,314,2090,550,140,'GARAGE','steel',{size:52});
  out.push(f.id);});
// pause and settings
[['pause',6,'PAUSED',true],['settings',7,'SETTINGS',false]].forEach(([name,c,title,paused])=>{
  const f=frame('v5 / '+name,col(c),NEW_Y); bg(f,.65); const h=paused?1400:1200; panel(f,54,600,1072,h); ribbon(f,540,title,820,96); if(!paused)closeX(f,986,480);
  [['Sound',true],['Music',!paused],['Vibration',true]].forEach(([n,on],i)=>{const y=790+i*200;plate(f,140,y,899,170,{c:30});text(f,n,190,y+48,500,56,{align:'LEFT'});toggle(f,780,y+33,on);});
  if(paused){btn(f,214,1450,750,200,'CONTINUE','orange',{size:84});btn(f,314,1680,550,150,'QUIT TO MENU','red',{size:52});}
  else btn(f,214,1420,750,170,'PRIVACY POLICY','steel',{size:52});
  text(f,'Version 1.0.0',0,paused?1865:1640,1179,36,{color:'#c9c4d8'});out.push(f.id);});
return out;
