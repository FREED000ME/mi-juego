#!/bin/bash
# uso: hoja.sh salida.png modelo[:angulo] ...   (varios modelos en una hoja; a+b los junta)
V=/home/claude/chatarra-celeste/herramientas/ver_modelo.py; S=$1; shift; T=$(mktemp -d); i=0
for m in "$@"; do a=${m#*:}; [ "$a" = "$m" ] && a=35; ( timeout 100 python3 $V "${m%%:*}" $T/$(printf %02d $i).png auto $a >/dev/null 2>$T/err$i || { echo fallo $m; tail -2 $T/err$i; } ) & i=$((i+1)); [ $((i%2)) = 0 ] && wait; done; wait
python3 - $T $S <<'P'
import sys,glob
from PIL import Image
f=sorted(glob.glob(sys.argv[1]+'/*.png'));o=Image.new('RGB',(1400,250*((len(f)+3)//4)))
for k,n in enumerate(f): o.paste(Image.open(n).resize((350,250)),(k%4*350,k//4*250))
o.save(sys.argv[2])
P
