#!/usr/bin/env python3
# LOS TRAMOS DEL BANCO (la 55, encargo B): el guion SIEMPRE IGUAL de lo que hace «el cliente que exige mucho» en cada tramo y la lista de tramos que
# lee la medida (ROCOLA_MIDE_TRAMOS). REUSA las piezas de ../memoria/pulsa.py (el cliente de la 53: las busquedas, tecleadas y borradas, sacadas de los
# nombres de la biblioteca, con su semilla fija), sin copiarlas: se importa su modulo (su salida de prueba se tira) y se llama a sus funciones.
#   tramos.py MUSICA ESCENARIO [ARR_S] [TRAMO_S]  -> tres lineas: ROCOLA_PULSA, ROCOLA_MIDE_TRAMOS y el segundo en que acaba todo
#     MUSICA      la carpeta de la biblioteca (para los nombres de las busquedas)
#     ESCENARIO   «noche» (todos los tramos), «dia», «navidad» o «lluvia» (arranque, la pared hojeada y el reposo con musica: lo que el cielo cambia)
#     ARR_S       el segundo en que se da por acabado el arranque y empieza el primer tramo (170; con la biblioteca del bar y 2 nucleos la biblioteca
#                 esta lista en 60-120 s: la medida apunta «lista» y la tabla avisa si el arranque se paso de ARR_S)
#     TRAMO_S     lo que dura cada tramo (75)
# LOS TRAMOS (noche, en este orden; el reposo, al final, porque lo de antes pone la musica):
#   arranque       del proceso hasta ARR_S (la rocola abre la biblioteca de 118 000 canciones, el catalogo y sus portadas; vista atraccion)
#   atraccion      sin musica, sin tocar nada (el escaparate)
#   pared_quieta   sin musica: la pared con una pulsacion que no cambia nada cada 5 s (que no pase a la atraccion)
#   pared_hojeada  sin musica: la pared hojeada deprisa de letra y de pagina, como pulsa.py (20 letras cada 0,15 s, 15 paginas, 10 atras, 8 letras atras)
#   disco_abierto  cuatro monedas, un disco abierto, ABAJO y ARRIBA cada 4 s (lo cierra a los 30 s si no se toca); al acabar, tres canciones pedidas
#   buscador       el buscador tecleando y borrando (seis busquedas de pulsa.py, 0,22 s por letra, 0,15 s por letra al borrar), con musica
#   spotify        el buscador con «otra» (el artista de la API falsa: Spotify con la API falsa y el Soloist falso), su pared unida con el disco dorado
#                  «Lo mejor de ARTISTA», el disco dorado abierto y recorrido
#   ctrl_f3        Ctrl+F3 abierto, una pulsacion de Tab cada 3 s, con musica
#   reposo_musica  con musica y sin tocar nada: el cielo entero (aurora, nebulosas, luna) con la letra, a la fecha fija de ESCENARIO
import importlib.util, io, os, random, sys, contextlib

musica, esc = sys.argv[1], sys.argv[2]
ARR = float(sys.argv[3]) if len(sys.argv) > 3 else 170.0
L = float(sys.argv[4]) if len(sys.argv) > 4 else 75.0
aqui = os.path.dirname(os.path.abspath(__file__))
# (pulsa.py trae sus piezas a nivel de modulo y arma su guion al importarlo: se importa con argumentos de mentira y su salida se tira)
sys.argv = ["pulsa.py", musica, "1"]
spec = importlib.util.spec_from_file_location("pulsa", os.path.join(aqui, "..", "memoria", "pulsa.py"))
P = importlib.util.module_from_spec(spec)
with contextlib.redirect_stdout(io.StringIO()):
    spec.loader.exec_module(P)
P.ev.clear(); P.r = random.Random(55)
ev = P.ev
def pon(t, vk): ev.append((t, vk))
def veces(t, n, vk, paso):
    for i in range(n): pon(t + i * paso, vk)
    return t + n * paso
def escribe(t, q): return P.escribe(t, q)

tramos = []
def tramo(t, nombre): tramos.append((t, nombre))

def monedas(t, n):
    for i in range(n): pon(t + i * 0.6, "67")
    return t + n * 0.6
def hojea(t, hasta):   # la pared hojeada deprisa (la vuelta de pulsa.py), una y otra vez hasta «hasta»
    while t + 14 < hasta:
        t = veces(t, 20, "27+39", 0.15) + 1.0
        t = veces(t, 15, "40", 0.15) + 0.5
        t = veces(t, 10, "38", 0.15) + 0.5
        t = veces(t, 8, "27+37", 0.15) + 1.0
    return t
def pide_cancion(t):   # PONER (abre el disco elegido), ABAJO, PONER (pide), REGRESAR: como lo que pulsa la 53
    pon(t, "13"); pon(t + 2.5, "40"); pon(t + 3.2, "13"); pon(t + 5.5, "27")
    return t + 7.5

t = ARR
if esc == "noche":
    tramo(0, "arranque")
    tramo(t, "atraccion"); t += L
    pon(t, "40"); pon(t + 0.8, "38"); t += 2
    tramo(t, "pared_quieta")
    for i in range(int(L / 5)): pon(t + 5 * i, "40" if i % 2 == 0 else "38")
    t += L
    tramo(t, "pared_hojeada"); hojea(t, t + L); t += L
    tramo(t, "disco_abierto")
    t = monedas(t, 5); pon(t, "13"); t += 2
    for i in range(int((L - 8) / 4)): pon(t + 4 * i, "40" if i % 2 == 0 else "38")
    t += 4 * int((L - 8) / 4)
    # (el disco sigue abierto: PONER pide la que esta elegida, ABAJO y PONER otra, y otra; REGRESAR sale a la pared)
    pon(t, "13"); pon(t + 1.5, "40"); pon(t + 2.2, "13"); pon(t + 3.7, "40"); pon(t + 4.4, "13"); pon(t + 6.0, "27"); t += 8.0
    tramo(t, "buscador")
    pon(t, "27+38"); t += 1.5
    fin = t + L - 2
    while t + 4 < fin:
        q = P.consulta(); t = escribe(t, q) + 1.6
        t = veces(t, len(q), "27", 0.15) + 0.6
    pon(t, "27+38"); t = max(t + 1.5, fin)   # (REGRESAR con nada escrito no lo cierra: ROJO+ARRIBA lo cierra)
    tramo(t, "spotify")
    pon(t, "27+38"); t += 1.5
    t = escribe(t, "otra") + 3.5           # el artista de la API falsa (Spotify contesta 1,2 s despues de la ultima letra)
    t = veces(t, 12, "39", 0.15) + 0.6     # DERECHA hasta las tarjetas (como pulsa.py): la 1.a es el ARTISTA
    pon(t, "13"); t += 4.0                 # su pared unida: la 1.a casilla es el disco dorado
    pon(t, "13"); t += 3.0                 # el disco dorado abierto
    fin = t + L - 12
    i = 0
    while t < fin:
        pon(t, "40" if i % 2 == 0 else "38"); t += 3.0; i += 1
    pon(t, "27"); pon(t + 1.2, "27"); t += 2.4
    pon(t, "27+38"); t += 1.5
    tramo(t, "ctrl_f3")
    pon(t, "17+114"); t += 2.5
    fin = t + L - 5
    while t < fin: pon(t, "9"); t += 3.0
    pon(t, "27"); t += 1.5
    tramo(t, "reposo_musica"); t += L
else:
    tramo(0, "arranque")
    t = monedas(t, 3); t = pide_cancion(t + 0.5)
    tramo(t + 12, "reposo_musica"); t += 12 + L
    tramo(t, "pared_hojeada"); hojea(t, t + L); t += L
tramo(t, "fin")
print(",".join("%.2f:%s" % (x, vk) for x, vk in sorted(ev, key=lambda e: e[0])))
print(",".join("%.1f:%s" % (x, n) for x, n in tramos))
print("%.0f" % t)
