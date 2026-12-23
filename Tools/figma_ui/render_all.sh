#!/bin/sh
# One short Blender process per icon (long renders get killed by idle cleaners). Skips existing files.
OUT=Tools/figma_ui/art_v5
B="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
NAMES=${@:-$(sed -n '/^ITEMS = /,/^)}/p' Tools/figma_ui/render_art.py | grep -oE "\('[A-Za-z_0-9]+'," | tr -d "('," )}
for n in $NAMES; do
  [ -f "$OUT/$n.png" ] && continue
  "$B" --background --factory-startup --python Tools/figma_ui/render_art.py -- "$OUT" "$n" 2>&1 | grep -E "Error|rendered"
  [ -f "$OUT/$n.png" ] || echo "MISSING $n"
done
