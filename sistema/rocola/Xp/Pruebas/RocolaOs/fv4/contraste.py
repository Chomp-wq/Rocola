# contraste.py IMG x0 y0 x1 y1 [nombre]: fondo = el color mas comun de la caja; letra = el pixel de mas contraste con el
import sys
from PIL import Image
from collections import Counter
def lum(c):
    def f(v):
        v/=255; return v/12.92 if v<=0.03928 else ((v+0.055)/1.055)**2.4
    r,g,b=c[:3]; return 0.2126*f(r)+0.7152*f(g)+0.0722*f(b)
def ratio(a,b):
    la,lb=lum(a),lum(b); hi,lo=max(la,lb),min(la,lb); return (hi+0.05)/(lo+0.05)
im=Image.open(sys.argv[1]).convert('RGB'); x0,y0,x1,y1=map(int,sys.argv[2:6])
px=list(im.crop((x0,y0,x1,y1)).getdata())
fondo=Counter(px).most_common(1)[0][0]
letra=max(px,key=lambda p: ratio(p,fondo))
print("%-34s fondo=%s letra=%s contraste=%.2f:1" % (sys.argv[6] if len(sys.argv)>6 else sys.argv[1].split('/')[-1], fondo, letra, ratio(letra,fondo)))
