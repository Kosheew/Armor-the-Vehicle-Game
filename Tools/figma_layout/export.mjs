#!/usr/bin/env node
// Copies a Figma frame into the project one to one: every text with its style, every drawn shape as a sprite, every
// "art <name>" picture by its name. The Unity side is Assets/Game/Scripts/Editor/FigmaScreen.cs. Only reads the Figma file.
//   node Tools/figma_layout/export.mjs <layout name> <frame id> [only: comma separated top level names]
import { spawnSync } from "node:child_process";
import { createHash } from "node:crypto";
import { existsSync, mkdirSync, readFileSync, readdirSync, writeFileSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { tmpdir } from "node:os";

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), "../..");
const FIGMA = process.env.FIGMA_TOOL || "/Users/macbook/Documents/Racoons-Games-AI/tools/figma.mjs";
const FILE = process.env.FIGMA_FILE || "https://www.figma.com/design/hQyYYpibeteMZupj24EZd5?node-id=2-50";
const SKINS = join(ROOT, "Assets/Game/Art/UI/Meta");
const ICONS = join(ROOT, "Assets/Game/Art/UI/Icons");
const [name, frame, only = ""] = process.argv.slice(2);
if (!frame) { console.error("usage: export.mjs <layout name> <frame id> [only]"); process.exit(1); }

// Figma names a picture by the sha1 of its file, so a layout finds its icon by what is in it: two frames may call it differently.
const icons = {};
for (const f of existsSync(ICONS) ? readdirSync(ICONS).filter(f => f.endsWith(".png")) : [])
  (icons[createHash("sha1").update(readFileSync(join(ICONS, f))).digest("hex")] ??= []).push(f.slice(0, -4));
const code = `
const only=${JSON.stringify(only ? only.split(",") : [])}, icons=new Set(${JSON.stringify(Object.keys(icons))});
const root=await figma.getNodeByIdAsync(${JSON.stringify(frame)}), o=root.absoluteBoundingBox, out=[], images={};
const hex=c=>[c.r,c.g,c.b].map(v=>Math.round(v*255).toString(16).padStart(2,"0")).join("");
const art=n=>n.name.startsWith("art ")&&Array.isArray(n.fills)&&n.fills.some(f=>f.type==="IMAGE");
const live=n=>n.type==="TEXT"||art(n)||("children" in n&&n.children.some(live));
const r2=v=>Math.round(v*100)/100;
const rec=(n,parent,kind,b,extra)=>{out.push(Object.assign({id:n.id,name:n.name,parent,kind,x:r2(b.x-o.x),y:r2(b.y-o.y),w:r2(b.width),h:r2(b.height),alpha:r2(n.opacity===undefined?1:n.opacity)},extra));return out.length-1;};
async function walk(n,parent){
 if(!n.visible)return;
 const b=n.absoluteBoundingBox;
 if(n.type==="TEXT"){
  if(!n.characters.trim())return;
  const f=n.fills[0],s=n.strokes[0],e=n.effects.find(q=>q.type==="DROP_SHADOW");
  const c={x:b.x+b.width/2-n.width/2,y:b.y+b.height/2-n.height/2,width:n.width,height:n.height};
  rec(n,parent,"text",c,{text:n.characters,size:n.fontSize,color:hex(f.color),align:n.textAlignHorizontal,stroke:s?n.strokeWeight:0,strokeColor:s?hex(s.color):"000000",shadow:e?e.offset.y:0,shadowColor:e?hex(e.color):"000000",angle:r2(n.rotation)});
  return;}
 if(art(n)){
  const key=n.name.slice(4),f=n.fills.find(q=>q.type==="IMAGE");
  const c={x:b.x+b.width/2-n.width/2,y:b.y+b.height/2-n.height/2,width:n.width,height:n.height};
  rec(n,parent,"art",c,{sprite:key,hash:f.imageHash,angle:r2(n.rotation)});
  if(!icons.has(f.imageHash)&&!images["art:"+f.imageHash])images["art:"+f.imageHash]=figma.base64Encode(await figma.getImageByHash(f.imageHash).getBytesAsync());
  return;}
 if(live(n)){const at=rec(n,parent,"node",b,{});for(const c of n.children)await walk(c,at);return;}
 const flat=n.type==="RECTANGLE"&&n.fills.length===1&&n.fills[0].type==="SOLID"&&!n.strokes.length&&!n.effects.length&&!n.cornerRadius;
 if(flat){const f=n.fills[0];rec(n,parent,"color",b,{color:hex(f.color),alpha:r2(n.opacity*(f.opacity===undefined?1:f.opacity))});return;}
 const rb=n.absoluteRenderBounds;if(!rb)return;
 const big=rb.width>1100&&rb.height>1000||rb.width>1400;
 const bytes=await n.exportAsync({format:"PNG",constraint:{type:"SCALE",value:big?0.5:1}});
 images[n.id]=figma.base64Encode(bytes);
 // the exported picture already has the opacity of the node in it
 rec(n,parent,"image",rb,{sprite:n.id,alpha:1});
}
for(const c of root.children)if(!only.length||only.includes(c.name))await walk(c,-1);
return JSON.stringify({out,images});`;
const tmp = join(tmpdir(), `figma-layout-${process.pid}.js`);
writeFileSync(tmp, code);
const run = spawnSync("node", [FIGMA, "run", tmp, "--file", FILE], { encoding: "utf8", maxBuffer: 1 << 29 });
writeFileSync(tmp, "");
if (run.status !== 0) { console.error(run.stderr || run.stdout); process.exit(1); }
const { out, images } = JSON.parse(JSON.parse(run.stdout));

mkdirSync(SKINS, { recursive: true });
const index = join(ROOT, "Tools/figma_layout/skins.json");
const skins = existsSync(index) ? JSON.parse(readFileSync(index, "utf8")) : {};
const files = {};
let added = 0;
for (const [key, base64] of Object.entries(images)) {
  const bytes = Buffer.from(base64, "base64");
  if (key.startsWith("art:")) {
    const hash = key.slice(4), base = out.find(n => n.hash === hash).sprite;
    let file = base, i = 2;
    while (existsSync(join(ICONS, file + ".png"))) file = `${base}_${i++}`;
    writeFileSync(join(ICONS, file + ".png"), bytes);
    icons[hash] = [file];
    console.log("new art", file, bytes.length);
    continue;
  }
  // the same picture in two frames is one file
  const hash = createHash("sha1").update(bytes).digest("hex").slice(0, 12);
  if (!skins[hash]) {
    const node = out.find(n => n.sprite === key);
    const base = `${name}_${node.name.toLowerCase().replace(/[^a-z0-9]+/g, "_").replace(/^_|_$/g, "")}`;
    let file = base, i = 2;
    while (Object.values(skins).includes(file)) file = `${base}_${i++}`;
    skins[hash] = file; added++;
  }
  writeFileSync(join(SKINS, skins[hash] + ".png"), bytes);
  files[key] = skins[hash];
}
for (const n of out) {
  if (n.kind === "image") n.sprite = files[n.sprite];
  if (n.kind === "art" && !icons[n.hash].includes(n.sprite)) n.sprite = icons[n.hash][0];
  delete n.hash;
}
writeFileSync(index, JSON.stringify(skins, null, 1) + "\n");
writeFileSync(join(ROOT, `Tools/figma_layout/${name}.json`), '{"nodes":[\n' + out.map(n => JSON.stringify(n)).join(",\n") + "\n]}\n");
console.log(`${name}: ${out.length} nodes, ${Object.keys(files).length} shapes, ${added} new sprites`);
