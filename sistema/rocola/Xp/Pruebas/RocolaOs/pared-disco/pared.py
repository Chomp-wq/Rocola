#!/usr/bin/env python3
# Ayudante de prueba.sh.  datos W | api PUERTO CODIGO | juzga W NOMBRE ESTADO CAPTURA [...]
import colorsys, gzip, hashlib, json, os, re, sys, uuid
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

N = 300   # mas que las 180 casillas de pared_paginas=10: con 100 entran discos en medio

def nombre(k): return "A%04d Artista" % ((k * 7919) % 9973), "Disco %d" % k   # orden alfabetico distinto del de fama
# el color va por el LUGAR en la pared (orden alfabetico): dos casillas vecinas nunca se parecen
LUGAR = {k: i for i, k in enumerate(sorted(range(N), key=lambda k: nombre(k)[0]))}
def tono(k): return (LUGAR[k] * 0.3819660113) % 1.0

def datos(w):
    from PIL import Image
    cat = os.path.join(w, "catalogo"); os.makedirs(os.path.join(cat, "portadas"))
    r = ["#rocola-catalogo\t1\t2026-01-01\t%d\t%d" % (N, N), "L\tA\t%d\t%d" % (N, N)]
    for k in range(N):
        art, dis = nombre(k)
        mbid = str(uuid.UUID(bytes=hashlib.md5(b"m%d" % k).digest()))
        r.append("A\t%s\tRock\t%d\t%022d\tMX\tw" % (art, 100000 - k, k))
        r.append("D\t%s\t2000\t%022d\t%s\t1" % (dis, k, mbid))
        c = tuple(int(x * 255) for x in colorsys.hsv_to_rgb(tono(k), .9, .95))
        Image.new("RGB", (250, 250), c).save(os.path.join(cat, "portadas", mbid + ".jpg"), quality=95)
    b = gzip.compress(("\n".join(r) + "\n").encode())
    open(os.path.join(cat, "rocola_catalogo.tsv.gz"), "wb").write(b)
    open(os.path.join(cat, "rocola_catalogo.txt"), "w").write("sha256=%s\nbytes=%d\n" % (hashlib.sha256(b).hexdigest(), len(b)))

class Api(BaseHTTPRequestHandler):
    codigo = 404
    def responde(s, c, b):
        s.send_response(c); s.send_header("Content-Type", "application/json"); s.send_header("Content-Length", str(len(b))); s.end_headers(); s.wfile.write(b)
    def do_POST(s):
        s.rfile.read(int(s.headers.get("Content-Length", 0)))
        s.responde(200, b'{"access_token":"x","token_type":"Bearer","expires_in":3600}')
    def do_GET(s): s.responde(s.codigo, json.dumps({"error": {"status": s.codigo, "message": "prueba"}}).encode())
    def log_message(s, *a): pass

def juzga(w, nom, estado, captura):
    from PIL import Image
    try:
        e = dict(l.split("=", 1) for l in open(estado, encoding="utf-8-sig").read().splitlines() if "=" in l)
        casilla = int(e["disco"]) - 18 * int(e["pagina"])
        im = Image.open(captura).convert("RGB")
    except Exception as x:
        print("MAL   %s: la rocola no llego a escribir el estado o la foto (%s); probar con BASE=10" % (nom, x)); return 1
    abiertos = []
    for raiz, _, archivos in os.walk(os.path.join(w, nom)):
        for a in archivos:
            p = os.path.join(raiz, a)
            if os.path.isfile(p) and os.path.getsize(p) < 2000000:   # (en run/ hay tuberias: abrirlas se queda esperando)
                abiertos += [l for l in open(p, encoding="utf-8", errors="ignore") if "se abre un disco del catalogo" in l]
    abiertos = sorted(set(abiertos))   # empiezan por la fecha y la hora
    if len(abiertos) < 2: print("MAL   %s: se esperaban dos aperturas y hubo %d" % (nom, len(abiertos))); return 1
    m = re.search(r"- Disco (\d+)»", abiertos[-1])
    k = int(m.group(1))
    x, y = 116 + 208 * (casilla % 6), 250 + 260 * (casilla // 6)
    px = sorted(colorsys.rgb_to_hsv(*[c / 255 for c in im.getpixel((x + i, y + j))])[0] for i in range(-6, 7, 3) for j in range(-6, 7, 3))
    d = abs(px[len(px) // 2] - tono(k)); d = min(d, 1 - d)
    bien = d < 0.025
    print("%s  %s: VERDE abrio «Disco %d»; en la casilla resaltada (%d) %s (tono %.3f, el suyo %.3f)"
          % ("BIEN" if bien else "MAL ", nom, k, casilla, "se ve ese disco" if bien else "se ve OTRO", px[len(px) // 2], tono(k)))
    return 0 if bien else 1

if __name__ == "__main__":
    q = sys.argv[1]
    if q == "datos": datos(sys.argv[2])
    elif q == "api": Api.codigo = int(sys.argv[3]); ThreadingHTTPServer(("127.0.0.1", int(sys.argv[2])), Api).serve_forever()
    else: sys.exit(juzga(*sys.argv[2:6]))
