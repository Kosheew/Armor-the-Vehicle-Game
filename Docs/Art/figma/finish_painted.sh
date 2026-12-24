#!/bin/sh
# Puts the painted set on every Figma frame and re-exports them. Run from the repo root with the bridge plugin on.
set -e
python3 -I Docs/Art/figma/upload.py Tools/figma_ui/art_v5/*.png
python3 -I Docs/Art/figma/swap_painted.py
sh Docs/Art/figma/build.sh swap_icons.js
sh Docs/Art/figma/build.sh iconset.js
sh Docs/Art/figma/export_all.sh
