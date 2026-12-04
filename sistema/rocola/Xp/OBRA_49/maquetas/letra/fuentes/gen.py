#!/usr/bin/env python3
# Arma index.html a partir de plantilla.html + animacion.js + las medidas de medidas.json y recorta las imagenes de las capturas.
# Uso (desde esta carpeta): python3 gen.py CARPETA_DE_CAPTURAS      (los png de la rocola: ver LEEME.md)
import json, os, sys
from PIL import Image

AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.dirname(AQUI)
cap = sys.argv[1]
M = json.load(open(os.path.join(AQUI, "medidas.json")))
W = 1024

def recorta(src, dst, x0, y0, x1, y1):
    Image.open(os.path.join(cap, src)).convert("RGB").crop((x0, y0, x1, y1)).save(os.path.join(RAIZ, dst), quality=85, optimize=True)

# --- las tres capturas de la seccion 1: mismo recorte
sy0, sy1 = M["est_y0"], M["est_y1"]
recorta(M["hoy"], "hoy-estrella.jpg", 0, sy0, W, sy1)
recorta(M["base"], "base-estrella.jpg", 0, sy0, W, sy1)
# --- el fondo de la animacion
ax0, ay0, ax1, ay1 = M["anim_box"]
recorta(M["fondo"], "fondo-anim.jpg", ax0, ay0, ax1, ay1)
# --- el reposo con una fiesta (para el rotulo)
ry0, ry1 = M["rot_y0"], M["rot_y1"]
recorta(M["fiesta"], "fiesta-rotulo.jpg", 0, ry0, W, ry1)

def cq(v, ancho): return "%.3f" % (v / ancho * 100)

gL, gR, gTop = M["gL"], M["gR"], M["gTop"]
FS = 40.0   # px a 1024 de ancho (0,052 del alto)

# --- la columna fija de la seccion 1 (versos inventados; el actual es el segundo)
col_top_est = gTop - sy0
def mkcol(dy):
    return "left:%scqw;top:%scqw;width:%scqw;height:%scqw;font-size:%scqw;overflow:hidden;-webkit-mask-image:linear-gradient(to bottom,transparent 0,#000 12%%,#000 85%%,transparent 100%%);mask-image:linear-gradient(to bottom,transparent 0,#000 12%%,#000 85%%,transparent 100%%)" % (
        cq(gL, W), cq(col_top_est + dy, W), cq(gR - gL, W), cq(M["gBot"] - gTop, W), cq(FS, W))
colstyle = mkcol(0)
DY = M["star_y"] - 48 - 144   # la estrella justo detras del verso que se canta (2 renglones)
colstyle2 = mkcol(DY)
fijos = [("penultimo renglon de la cancion de prueba", .3), ("un renglon mas que entra por abajo", 1), ("otro renglon para llenar la columna entera", .38), ("ya casi acaba esta cancion inventada", .3)]
# (el verso que se canta cae a 0,27 de la columna: el anterior arriba, a medio verso de el)
html_f = '<div style="position:absolute;left:0;right:0;top:%.3fcqw">' % (-(M["gAnt"] - gTop) / W * 100 * 0 + 0)
html_f = ""
for i, (t, a) in enumerate(fijos):
    html_f += '<div class="v" style="opacity:%s;%s">%s</div>' % (a, "" if i != 1 else "", " ".join('<span class="w">%s</span>' % w for w in t.split()))
html_f = '<div style="position:absolute;left:0;right:0;top:%scqw">%s</div>' % (cq(M["gAnt"] - gTop, W), html_f)

def velo(cx, cy, r):
    return "left:%scqw;top:%scqw;width:%scqw;height:%scqw" % (cq(cx - r, W), cq(cy - sy0 - r, W), cq(2 * r, W), cq(2 * r, W))
velo1 = velo(M["star_x"], M["star_y"], M["star_r"] * 1.5)
velo3 = velo(M["star_x"], M["star_y"], M["star_r"] * 1.2)

# --- la animacion: tres marcos
aw = ax1 - ax0
formas = [
 ("A", "Cada palabra se enciende de golpe", "Cada palabra pasa de apagada a blanca entera con un fundido muy corto cuando le toca.", "La más simple y la más limpia a la vista. Se nota «a saltos» si la estimación se adelanta o se atrasa.", False),
 ("B", "Cada palabra se llena de izquierda a derecha", "Mientras se dice, la palabra se va llenando de blanco de izquierda a derecha, como en Apple Music.", "Es la que más se parece a Apple Music y suaviza los errores de la estimación: si se atrasa un poco, solo se nota que el llenado va un poco corto. No mueve nada de lugar.", True),
 ("C", "Como B, y la palabra que se dice sube y brilla", "Igual que B, y además la palabra que se está diciendo sube un poquito y brilla un instante.", "Se nota más el compás, pero es más movimiento. Mientras alguien elige canciones no se ve (la letra solo sale en el reposo), así que sirve para fiestas.", False)]
bloques = ""
for f, tit, que, nota, rec in formas:
    bloques += ('<div class="forma"><h3><span class="etq%s">%s%s</span> %s</h3><p>%s</p>'
                '<div class="marco anim f%s" id="anim%s"><span class="pie-etq">%s</span><img class="fondo" src="fondo-anim.jpg" alt="El reposo de la rocola de noche, sin letra"><div class="col"></div></div>'
                '<p class="cap">%s%s</p></div>\n') % (" rec" if rec else "", f, " · recomendada" if rec else "", tit, que, f, f, f,
                                                       '<span class="rec-linea">Recomendada: </span>' if rec else "", nota)

# columna de la animacion
colx = cq(gL - ax0, aw); colw = cq(gR - gL, aw); coltop = cq(gTop - ay0, aw); colh = cq(M["gBot"] - gTop, aw); fs_a = cq(FS, aw)

# --- el rotulo: tres sitios sobre el reposo con fiesta
rfs = cq(13.4, W)
cr_w, cr_h = 92, 16     # lo que mide «Letra: LRCLIB» a 13 px (aprox.)
rx1 = W * 0.986; ry1 = M["gSt"] - 768 * 0.004
sitios = [
 ("1 · Donde está hoy", "Abajo a la derecha, pegado al panel del reposo. En fechas con adornos en el horizonte comparte la línea con ellos.", rx1 - cr_w, ry1 - cr_h),
 ("2 · Debajo de la columna, con la letra", "Alineado a la izquierda con la letra, justo debajo del último verso. Va con lo que dice y lejos de los adornos.", gL, M["gBot"] + 6),
 ("3 · En el panel, junto a «Ahora suena»", "En la fila de «AHORA SUENA», a su derecha. Queda lejos de los adornos del horizonte y de la letra, y ya se lee como dato de la canción.", 215, 536)]
rot = ""
for n, (tit, nota, x, y) in enumerate(sitios):
    yy = y - ry0
    rot += ('<div><div class="marco"><span class="pie-etq">Sitio %s</span><img class="fondo" src="fiesta-rotulo.jpg" alt="El reposo con adornos de fiesta en el horizonte">'
            '<span class="rotulo-demo" style="left:%scqw;top:%scqw;color:#dde4ff">Letra: LRCLIB</span>'
            '<span class="marca" style="left:%scqw;top:%scqw;width:%scqw;height:%scqw"></span></div><p class="cap"><b>%s.</b> %s</p></div>\n') % (
        tit.split(" ·")[0], cq(x, W), cq(yy, W), cq(x - 9, W), cq(yy - 6, W), cq(cr_w + 18, W), cq(cr_h + 12, W), tit, nota)

t = open(os.path.join(AQUI, "plantilla.html")).read()
t = (t.replace("@COLX@", colx).replace("@COLW@", colw).replace("@COLTOP@", coltop).replace("@COLH@", colh).replace("@FS@", fs_a)
      .replace("@RFS@", rfs).replace("@HOY@", "hoy-estrella.jpg").replace("@BASE@", "base-estrella.jpg").replace("@COLSTYLE2@", colstyle2).replace("@COLSTYLE@", colstyle)
      .replace("@VERSOS_FIJOS@", html_f).replace("@VELOSTYLE@", velo1).replace("@VELOSTYLE3@", velo3).replace("@FORMAS@", bloques)
      .replace("@ROTULOS@", rot).replace("@SCRIPT@", open(os.path.join(AQUI, "animacion.js")).read()))
open(os.path.join(RAIZ, "index.html"), "w").write(t)
print("index.html listo")
