#!/bin/sh
# One short Blender process per picture (long renders get killed by idle cleaners).
# No arguments: every chest and icon. Names: those icons only.
OUT=Tools/figma_ui/art_v5
B="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
run() { "$B" --background --factory-startup --python-exit-code 1 --python "Tools/figma_ui/$@" 2>&1 | grep -E "Error|Traceback|saved"; }
if [ $# -eq 0 ]; then
  run render_chest.py -- "$OUT" classic layers
  for look in classic puffy studio blue gold; do run render_chest.py -- "$OUT" "$look"; done
  set -- $(sed -n '/^ITEMS = /,/^)}/p' Tools/figma_ui/render_art.py | grep -oE "\('[A-Za-z][A-Za-z_0-9]+'," | tr -d "('," )
fi
for n in "$@"; do
  run render_art.py -- "$OUT" "$n" || echo "FAILED $n"
done
