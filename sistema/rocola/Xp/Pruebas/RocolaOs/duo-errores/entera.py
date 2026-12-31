# LOS ARREGLOS DE LA RAMA DUO CON LA ROCOLA ENTERA (usa la rocola y el «telefono» de telefono59-nuevo/api.py). Con la 68 estas fallan: esa es la prueba.
#   lo llama prueba.sh; suelto:  RX=... W=... D0=... PUERTO=... python3 entera.py
import os, signal, subprocess, sys, time
G = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(G, '..', 'telefono59-nuevo'))
os.environ['ESCENAS'] = ''
import api as A
bien = [0, 0]
def si(que, v, d=None):
    bien[0 if v else 1] += 1; print(('BIEN  ' if v else 'MAL   ') + que + ('' if v or d is None else '   [%s]' % str(d)[:300]), flush=True)

r = A.Rocola('duo')
# 45 discos de 45 artistas que se llaman como sus canciones: llenan solos los 40 primeros lugares del buscador
t = os.path.join(A.W, 'tono.mp3'); subprocess.run(['ffmpeg', '-y', '-v', 'error', '-f', 'lavfi', '-i', 'sine=frequency=500:duration=8', '-map_metadata', '-1', '-id3v2_version', '0', t], check=True)
for i in range(45):
    c = os.path.join(r.d, 'musica', 'Farolito %s - Farolito %s' % (chr(65 + i // 26) + chr(65 + i % 26), chr(75 + i // 26) + chr(65 + i % 26))); os.makedirs(c); os.link(t, c + '/01 Farolito encendido.mp3')
if not r.arranca(): sys.exit(1)
A.espera(lambda: len(A.locales('noche')) > 0, 60)
nombres = lambda q, t='todo': [x['titulo'] for x in A.get('api/c59/buscar', q=q, tipo=t).get('local', [])]
print('== lo escrito todo junto')
for junto, sep in (('tonoslargos', 'tonos largos'), ('ruidodefondo', 'ruido de fondo'), ('mirandolaluna', 'mirando la luna'), ('nochedetormenta', 'noche de tormenta')):
    a, b = nombres(junto), nombres(sep); si('«%s» encuentra lo mismo que «%s»' % (junto, sep), len(b) > 0 and a == b, (a[:3], b[:3]))
a = [x['artista'] for x in A.get('api/c59/buscar', q='tonoslargos').get('artistas', [])]; si('... y su artista', 'Tonos Largos' in a, a)
si('una palabra que no existe sigue sin nada', nombres('zzqxw') == [])
print('== una palabra comun')
j = A.get('api/c59/buscar', q='farolito'); si('«farolito» en «Todo»: también salen canciones, no solo discos y artistas', j.get('localTotal', 0) >= 45 and len(j['local']) == 20 and all('Farolito' in x['titulo'] for x in j['local']), (j.get('localTotal'), len(j.get('discos', [])), len(j.get('artistas', []))))
si('... las mismas que en «Canciones», y siguen sus discos y artistas', j['local'] and [x['titulo'] for x in j['local']] == nombres('farolito', 'musica') and len(j['discos']) > 0 and len(j['artistas']) > 0)
a, b = nombres('noche'), nombres('noche', 'musica'); si('las búsquedas que ya traían canciones no cambian de principio', a and b[:len(a)] == a, (a, b))
print('== el aviso de silencio')
av = lambda: [x['id'] for x in A.c59().get('avisos', [])]
A.pide('POST', 'api/mudo?on=1'); si('en silencio: sale el aviso', A.espera(lambda: 'silencio' in av(), 6), av())
A.pide('POST', 'api/c59/enterado?id=silencio'); si('«Enterado»: se quita', A.espera(lambda: 'silencio' not in av(), 4), av())
time.sleep(2.5); si('... y no vuelve mientras dura ese silencio', 'silencio' not in av(), av())
A.pide('POST', 'api/mudo?on=0'); time.sleep(2.5); si('sin silencio, sin aviso', 'silencio' not in av(), av())
A.pide('POST', 'api/mudo?on=1'); si('otro silencio la misma noche: vuelve a avisar', A.espera(lambda: 'silencio' in av(), 6), av())
A.pide('POST', 'api/mudo?on=0'); time.sleep(1)
r.cierra()
print('duo, entera: %d bien, %d mal' % tuple(bien)); sys.exit(1 if bien[1] else 0)
