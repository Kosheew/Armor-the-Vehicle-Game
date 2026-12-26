#!/bin/sh
# usage (repo root): sh Docs/Art/figma/build.sh screen.js  -> runs lib.js + icons.js + screen.js in Figma
t=$(mktemp -t figbuild).js
cat Docs/Art/figma/lib.js Docs/Art/figma/icons.js "Docs/Art/figma/$1" > "$t"
node /Users/macbook/Documents/Racoons-Games-AI/tools/figma.mjs run "$t" --file https://www.figma.com/design/hQyYYpibeteMZupj24EZd5
r=$?; rm -f "$t"; exit $r
