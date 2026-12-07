#!/usr/bin/env python3
# LA BIBLIOTECA GRANDE DEL MEDIDOR DE LA MEMORIA (la 53, encargo M, PLAN_53_MEMORIA.md A1): una biblioteca INVENTADA del tamano de la del bar
# (117 934 canciones en 8 432 discos, como dijo su bitacora del 5-12-2026), que ocupa poco disco: unas pocas canciones MAESTRAS (MP3 de ffmpeg de
# 3 minutos, cada una con su genero en el ID3 y SIN titulo ni artista, asi cada archivo se llama como su nombre) y unas pocas PORTADAS (folder.jpg de
# varias medidas, de 500 a 3 000 px, como las de verdad) repetidas con ENLACES DUROS: 118 000 nombres de canciones y 8 432 carpetas; y repartidas
# entre ellas MEMORIA_UNICAS (400) canciones distintas de verdad, para que la medida de fondo trabaje como en el bar (unos 600 MB en total).
# Lo mismo cada vez (sin azar: un generador con semilla fija).
#   biblioteca.py MAESTRAS DESTINO [DISCOS] [CANCIONES]
#     MAESTRAS: carpeta donde se hacen (una vez) las canciones y portadas maestras; DESTINO/musica: la biblioteca (se rehace)
#   El limite de ext4 son 65 000 enlaces por archivo: con 12 maestras van unos 10 000 cada una.
import os, random, shutil, subprocess, sys

maestras, destino = sys.argv[1], sys.argv[2]
ndiscos = int(sys.argv[3]) if len(sys.argv) > 3 else 8432
ncanc = int(sys.argv[4]) if len(sys.argv) > 4 else 117934
os.makedirs(maestras, exist_ok=True)
GEN = ["Regional Mexicano", "Cumbia", "Bolero", "Rock", "Pop", "Salsa", "Banda", "Norteño", "Balada", "Ranchera", "Reggaeton", "Rock en Español"]
SEG = int(os.environ.get("MEMORIA_SEG_CANCION", "180"))

# LAS CANCIONES MAESTRAS: ruido rosa y tonos que cambian (que la medida de fondo tenga algo que medir), 128 kbps, 44,1 kHz, estereo
mp3s = []
for i, g in enumerate(GEN):
    f = os.path.join(maestras, "m%02d.mp3" % i)
    if not os.path.exists(f):
        fuente = ("anoisesrc=color=pink:amplitude=%.2f:seed=%d:duration=%d" % (0.15 + 0.05 * (i % 6), 7 + i, SEG))
        tono = "sine=frequency=%d:duration=%d" % (110 * (1 + i % 5), SEG)
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "lavfi", "-i", fuente, "-f", "lavfi", "-i", tono,
                        "-filter_complex", "[0][1]amix=inputs=2:weights=1 0.4,volume=%.2f,aformat=channel_layouts=stereo" % (0.6 + 0.08 * (i % 5)),
                        "-ar", "44100", "-b:a", "128k", "-id3v2_version", "3", "-metadata", "genre=" + g, f + ".t.mp3"], check=True)
        os.rename(f + ".t.mp3", f)
    mp3s.append(f)

# (las UNICAS) MEMORIA_UNICAS canciones distintas de verdad (400 de fabrica: 64 kbps, ~1,4 MB cada una, ~560 MB): las demas son copias de
# las maestras y la medida de fondo las pasa sin medir («el mismo contenido»); estas si las mide, como mide el bar todo el dia (374 por hora
# en el A4 el 5-12-2026), con su libmpg123 y su trabajo de fondo de verdad
NUNICAS = int(os.environ.get("MEMORIA_UNICAS", "400"))
unicas = []
pend = []
for i in range(NUNICAS):
    f = os.path.join(maestras, "u%03d.mp3" % i)
    unicas.append(f)
    if os.path.exists(f): continue
    fuente = "anoisesrc=color=%s:amplitude=%.2f:seed=%d:duration=%d" % (["pink", "white", "brown"][i % 3], 0.08 + 0.02 * (i % 9), 1000 + i, SEG)
    tono = "sine=frequency=%d:duration=%d" % (80 + 17 * (i % 53), SEG)
    pend.append(["ffmpeg", "-v", "error", "-y", "-f", "lavfi", "-i", fuente, "-f", "lavfi", "-i", tono,
                 "-filter_complex", "[0][1]amix=inputs=2:weights=1 %.2f,volume=%.2f,aformat=channel_layouts=stereo" % (0.2 + 0.1 * (i % 7), 0.5 + 0.05 * (i % 9)),
                 "-ar", "44100", "-b:a", "64k", "-id3v2_version", "3", "-metadata", "genre=" + GEN[i % len(GEN)], f + ".t.mp3"])
corriendo = []
while pend or corriendo:
    while pend and len(corriendo) < 3:
        c = pend.pop(0); corriendo.append((subprocess.Popen(c), c[-1]))
    pr, sal = corriendo.pop(0); pr.wait()
    if pr.returncode != 0: sys.exit("ffmpeg fallo en " + sal)
    os.rename(sal, sal[:-6])

# LAS PORTADAS MAESTRAS: degradados con ruido (que el JPEG pese como una foto), de varias medidas
jpgs = []
try:
    from PIL import Image, ImageFilter
    medidas = [500, 600, 700, 800, 1000, 1200, 1400, 1600, 2000, 3000]
    for i in range(20):
        f = os.path.join(maestras, "p%02d.jpg" % i)
        if not os.path.exists(f):
            m = medidas[i % len(medidas)]
            r = random.Random(1000 + i)
            chico = Image.frombytes("RGB", (24, 24), bytes(r.randrange(256) for _ in range(24 * 24 * 3)))
            im = chico.resize((m, m), Image.BICUBIC)
            ruido = Image.effect_noise((m, m), 24).convert("RGB")
            im = Image.blend(im, ruido, 0.18).filter(ImageFilter.SMOOTH)
            im.save(f + ".t.jpg", "JPEG", quality=88)
            os.rename(f + ".t.jpg", f)
        jpgs.append(f)
except ImportError:
    print("(sin PIL: discos sin portada)")

r = random.Random(53)
SIL = ["ra", "mo", "li", "ta", "ve", "su", "no", "ca", "pe", "di", "lu", "ro", "sa", "mi", "te", "ga", "bel", "dor", "man", "quin", "jo", "fer", "zan", "cri"]
PAL = ("amor corazon noche luna vida sol mar cielo fuego alma tiempo camino flor rosa lluvia viento sueño beso adios regreso verdad mentira "
       "dolor olvido recuerdo cancion guitarra fiesta baile ritmo corrido historia caballo pueblo ciudad tierra puerto montaña rio estrella "
       "mañana tarde siempre nunca jamas solo sola contigo sin ti para mi te quiero quiero volver llorar cantar bailar soñar vivir morir "
       "esperar decir saber tener perder ganar dejar mirar pensar sentir buscar encontrar llegar salir pasar dar hablar amar extrañar "
       "negro blanco rojo azul verde dorado loco triste feliz bonita hermosa linda querida mia tuya nuestro nueva vieja grande pequeña "
       "primer ultimo dos tres mil cien diez cumbia bolero vals son danzon norteña ranchera balada rock love night baby heart dance fire "
       "dream girl world time way home road soul rain sky blue gold king queen angel diablo santa maria jose juan pedro rosita lupita").split()
def artista():
    n = r.randrange(2, 4)
    nom = "".join(r.choice(SIL) for _ in range(n)).capitalize()
    k = r.random()
    if k < 0.3: return "Los " + nom + "s"
    if k < 0.45: return "La " + nom + " " + r.choice(["Banda", "Sonora", "Orquesta", "Rondalla"])
    if k < 0.75: return nom + " " + "".join(r.choice(SIL) for _ in range(r.randrange(2, 4))).capitalize()
    return nom
def titulo():
    return " ".join(r.choice(PAL) for _ in range(r.randrange(1, 5))).capitalize()
def limpio(s):
    return "".join(c for c in s if c not in '/\\:*?"<>|').strip().rstrip(".")

base = os.path.join(destino, "musica")
shutil.rmtree(base, ignore_errors=True); os.makedirs(base)
# los artistas: de 1 a 8 discos (unos pocos con muchos), hasta llegar a los discos; las canciones repartidas de 6 a 22 por disco
artistas = []
quedan = ndiscos
while quedan > 0:
    k = min(quedan, 1 + int(r.paretovariate(1.6)) % 9)
    artistas.append((artista(), k)); quedan -= k
media = ncanc / float(ndiscos)
cada = max(1, ncanc // max(1, len(unicas)))   # (una unica cada tantas, repartidas por toda la biblioteca)
puestas = 0; d = 0
for a, k in artistas:
    for j in range(k):
        d += 1
        falta_d = ndiscos - d + 1; falta_c = ncanc - puestas
        n = falta_c if falta_d == 1 else max(1, min(falta_c - (falta_d - 1), int(round(media + r.uniform(-7, 7)))))
        disco = limpio(a) + " - " + limpio(titulo() + (" Vol. %d" % (j + 1) if r.random() < 0.2 else ""))
        c = os.path.join(base, disco)
        while os.path.exists(c): c += " II"
        os.makedirs(c)
        for t in range(n):
            k = puestas + t
            src = unicas[k // cada] if unicas and k % cada == 0 and k // cada < len(unicas) else mp3s[(d * 7 + t) % len(mp3s)]
            os.link(src, os.path.join(c, "%02d %s.mp3" % (t + 1, limpio(titulo())[:100])))
        puestas += n
        if jpgs: os.link(jpgs[d % len(jpgs)], os.path.join(c, "folder.jpg"))
print("%d canciones en %d discos de %d artistas en %s (%d distintas de verdad)" % (puestas, d, len(artistas), base, len(unicas)))
