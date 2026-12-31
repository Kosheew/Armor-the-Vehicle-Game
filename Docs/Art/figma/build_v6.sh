#!/bin/sh
# T-101 in Figma, from the repo root, bridge plugin on. Run twice:
#   1st run: saves the current frames to Docs/Screens/before-v6 and stops, so hand edits made in Figma can be compared with Docs/Screens/v5
#   2nd run: uploads the new icons, rebuilds the screens inside their old frames, exports Docs/Screens/v6
F=https://www.figma.com/design/hQyYYpibeteMZupj24EZd5
D=Docs/Art/figma
if [ ! -d Docs/Screens/before-v6 ]; then
  tmp=Docs/Screens/before-v6.tmp; rm -rf "$tmp"; mkdir -p "$tmp"
  log=$(OUT=$tmp sh $D/export_all.sh)
  if echo "$log" | grep -q FAIL || [ ! -s "$tmp/shop_screen.png" ]; then echo "before-v6 export failed: $log"; exit 1; fi
  mv "$tmp" Docs/Screens/before-v6
  echo "Saved Docs/Screens/before-v6. Compare it with Docs/Screens/v5, then run again."; exit 0
fi
# chestPink: t101_icons.js needs it on the reward frames
python3 -I $D/upload.py Docs/Art/Generated/icons/*.png Tools/figma_ui/art_v5/chestPink.png || exit 1
sh $D/build.sh v6_screens.js || exit 1
sh $D/build.sh t101_icons.js || exit 1
names=$(sed -n 's/^SCREENS\.\([a-z0-9_]*\)=.*/\1/p' $D/v6_screens.js | paste -sd'|' -)
OUT=Docs/Screens/v6 sh $D/export_all.sh " ($names)\$"
