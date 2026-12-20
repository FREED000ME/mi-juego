#!/bin/bash
# uso: fotos.sh numero_de_compilacion
cd /home/claude/prev; rm -rf cap h*.png; mkdir cap; cd cap; R=repos/FREED000ME/mi-juego
gh api $R/releases/tags/apk-$1 -q '.assets[]|"\(.id) \(.name) \(.size)"' > lista; grep apk lista
grep -vE 'apk|lista' lista | while read i n s; do gh api $R/releases/assets/$i -H 'Accept: application/octet-stream' > "$n"; done
cat prueba.txt | cut -c1-400 | head -80
python3 - <<'P'
from PIL import Image;import glob
f=sorted(glob.glob('*.jpg'));print(len(f))
for k in range(0,len(f),8):
    o=Image.new('RGB',(1600,1440))
    for i,n in enumerate(f[k:k+8]): o.paste(Image.open(n).resize((800,360)),(i%2*800,i//2*360))
    o.save(f'../h{k//8}.png')
P
