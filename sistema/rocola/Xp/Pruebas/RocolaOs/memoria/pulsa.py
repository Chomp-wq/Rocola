#!/usr/bin/env python3
# LAS TECLAS DEL CLIENTE QUE EXIGE MUCHO (el medidor de la memoria de la 53, prueba.sh): ROCOLA_PULSA para MINUTOS minutos, en vueltas de
# VUELTA_S segundos (150), siempre las mismas (azar con semilla fija). Las busquedas salen de los nombres de la biblioteca (MUSICA: sus carpetas
# «Artista - Disco») y de palabras sueltas, con alguna falta; sin la letra C (su tecla, la 67, es la moneda) ni nada fuera de A-Z, 0-9 y espacio.
#   pulsa.py MUSICA MINUTOS            -> «S:VK,S:VK,...» en la salida
# Cada vuelta (desde el segundo 40):
#   +0     dos monedas
#   +2     ROJO+ARRIBA: el buscador
#   +3     SEIS busquedas: cada una tecleada (0,22 s por letra), 1,6 s mirando, y borrada con REGRESAR (0,15 s por letra)
#   ...    una septima (el principio del nombre de un artista): DERECHA hasta las tarjetas, ABAJO dos veces y PONER (un artista abre su pared
#          del buscador, un disco se abre, una cancion se pide); ABAJO, PONER (en una pared: el disco; en un disco: pide); REGRESAR dos veces,
#          REGRESAR hasta borrar todo y ROJO+ARRIBA, que cierra el buscador
#   ...    LA PARED: ROJO+DERECHA 20 veces cada 0,15 s (pasar deprisa de letra), ABAJO 15 veces y ARRIBA 10 (paginas), ROJO+IZQUIERDA 8 veces,
#          PONER (abre el disco elegido), ABAJO 3, PONER (pide una cancion) y REGRESAR
#   resto  nada: el reposo con musica (la cola se va llenando con lo pedido)
import os, random, sys

musica, minutos = sys.argv[1], float(sys.argv[2])
VUELTA = float(os.environ.get("VUELTA_S", "150"))
r = random.Random(53)
artistas = sorted({d.split(" - ")[0] for d in os.listdir(musica) if " - " in d})
PAL = "amor noche luna vida sol mar fuego alma tiempo flor rosa lluvia viento adios regreso verdad mentira dolor olvido guitarra fiesta baile ritmo pueblo tierra puerto estrella siempre nunca jamas sola te quiero volver llorar bailar soñar vivir esperar perder ganar mirar pensar sentir buscar llegar negro blanco rojo azul verde dorado loco triste feliz bonita hermosa linda querida mia tuya nueva vieja grande primer ultimo dos tres mil diez bolero vals son norteña ranchera balada rock love night baby heart dance fire dream girl world time way home road soul rain sky blue gold king queen angel diablo santa maria jose juan pedro".split()

def limpia(s):
    s = s.lower().replace("ñ", "n")
    return "".join(ch for ch in s if ("a" <= ch <= "z" and ch != "c") or ch == " " or "0" <= ch <= "9").strip()
def falta(s):   # una letra cambiada o quitada (que el motor la corrija)
    if len(s) < 5: return s
    i = r.randrange(1, len(s) - 1)
    if s[i] == " ": return s
    return s[:i] + s[i + 1:] if r.random() < 0.5 else s[:i] + r.choice("aeiourstn") + s[i + 1:]
def consulta():
    k = r.random()
    if k < 0.45: q = limpia(r.choice(artistas))
    elif k < 0.75: q = " ".join(limpia(r.choice(PAL)) for _ in range(r.randrange(1, 4)))
    else: q = limpia(r.choice(artistas)) + " " + limpia(r.choice(PAL))
    q = " ".join(q.split())[:16].strip()
    if r.random() < 0.35: q = falta(q)
    return q if len(q) >= 2 else "amor"

ev = []
def pon(t, vk): ev.append((t, vk))
def escribe(t, q):
    for i, ch in enumerate(q): pon(t + i * 0.22, ord(ch.upper()) if ch != " " else 32)
    return t + len(q) * 0.22
def veces(t, n, vk, paso):
    for i in range(n): pon(t + i * paso, vk)
    return t + n * paso

t0 = 40.0
fin = minutos * 60 - 20
while t0 + VUELTA <= fin + VUELTA * 0.5 and t0 < fin:
    t = t0
    pon(t, "67"); pon(t + 0.5, "67")
    pon(t + 2, "27+38"); t += 3
    for _ in range(6):
        q = consulta()
        t = escribe(t, q) + 1.6
        t = veces(t, len(q), "27", 0.15) + 0.6
    q = limpia(r.choice(artistas)).split(" ")[0][:7] or "los"
    t = escribe(t, q) + 1.5
    t = veces(t, 12, "39", 0.15) + 0.5
    t = veces(t, 2, "40", 0.3) + 0.3
    pon(t, "13"); t += 2.5
    pon(t, "40"); t += 0.6
    pon(t, "13"); t += 2.5
    t = veces(t, 2, "27", 1.0) + 0.5
    t = veces(t, len(q) + 3, "27", 0.2) + 0.5
    pon(t, "27+38"); t += 1.5   # (REGRESAR con nada escrito no lo cierra: ROJO+ARRIBA lo cierra)
    # la pared
    t = veces(t, 20, "27+39", 0.15) + 1.0
    t = veces(t, 15, "40", 0.15) + 0.5
    t = veces(t, 10, "38", 0.15) + 0.5
    t = veces(t, 8, "27+37", 0.15) + 1.0
    pon(t, "13"); t += 1.5
    t = veces(t, 3, "40", 0.4) + 0.3
    pon(t, "13"); t += 1.5
    pon(t, "27")
    t0 += VUELTA
print(",".join("%.2f:%s" % (t, vk) for t, vk in sorted(ev, key=lambda e: e[0])))
