const at=id=>figma.getNodeByIdAsync(id);
const m=await at('19:2129');
const move=(n,dx,dy)=>{n.x+=dx;n.y+=dy;};
for(const id of ['19:2160','19:2199','19:2343']){const n=await at(id); if(n)n.remove();}
const tasks=await at('19:2235'), noads=await at('19:2178'); if(tasks&&tasks.absoluteBoundingBox.x-m.x>500){tasks.x=noads.x-1;}
const navbg=await at('19:2276'); navbg.resize(1179,2556-(navbg.absoluteBoundingBox.y-m.y));
const bt=(await at('19:2331')).findOne(n=>n.type==='TEXT'&&n.characters==='BATTLE'); if(bt){const c=bt.x+bt.width/2;bt.textAutoResize='WIDTH_AND_HEIGHT';bt.characters='HOME';bt.x=c-bt.width/2;}
const f=frame('v5 / loading',col(1),NEW_Y); bg(f,.25);
img(f,'logo',139,300,900); img(f,'car',214,1150,750);
oct(f,140,2080,899,90,26,solid('#0b0e1c'),'#d4a328',5);oct(f,149,2089,620,72,20,grad('#ffe34a','#f2a900'));text(f,'70%',140,2096,899,46);
text(f,'Loading…',0,2200,1179,54);text(f,'Tip: shoot a gate to take its perk',60,2300,1059,40,{color:'#c9c4d8'});
return [m.id,f.id];
