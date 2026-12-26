#!/bin/sh
# usage: sh Tools/figma_ui/contact.sh OUT.png COLS CELL_W CELL_H files...   (absolute paths not needed)
o="$(pwd)/$1"; c=$2; w=$3; h=$4; shift 4
"$HOME/Applications/Blender.app/Contents/MacOS/Blender" --background --factory-startup --python Tools/figma_ui/contact.py -- "$o" $c $w $h $(for f in "$@"; do echo "$(pwd)/$f"; done) >/dev/null
