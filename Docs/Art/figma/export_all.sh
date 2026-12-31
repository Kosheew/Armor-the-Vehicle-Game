#!/bin/sh
# usage (repo root): sh Docs/Art/figma/export_all.sh [name-regex]  -> $OUT (default Docs/Screens/v5)/<frame>.png at 1x
F=https://www.figma.com/design/hQyYYpibeteMZupj24EZd5
OUT=${OUT:-Docs/Screens/v5}; mkdir -p "$OUT"
t=$(mktemp -t figls).js
echo 'return figma.currentPage.children.filter(c=>c.type==="FRAME"&&!/war_chest|skill_choice/.test(c.name)).map(f=>f.id+" "+f.name.replace(/^v(\d) \/ /,(m,v)=>v==="7"?"v7_":"").replace(/\W+/g,"_")).join("|")' > "$t"
node /Users/macbook/Documents/Unity-Game-Ai/tools/figma.mjs run "$t" --file $F | tr -d '"\n' | tr '|' '\n' | grep -E "${1:-.}" | while read id name; do
  node /Users/macbook/Documents/Unity-Game-Ai/tools/figma.mjs export "$id" --out "$OUT/$name.png" --scale 1 --file $F </dev/null >/dev/null || echo "FAIL $name"
done; rm -f "$t"
