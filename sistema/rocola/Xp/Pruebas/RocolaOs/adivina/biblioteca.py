# biblioteca inventada para probar «no me acuerdo»: carpetas con los nombres de la tabla de prueba, discos y canciones inventados
import os, shutil, sys, glob, random
tsv, base, dst = sys.argv[1:4]
shutil.rmtree(dst, ignore_errors=True)
os.makedirs(dst+'/musica')
shutil.copy(base+'/rocola_teclas.txt', dst)
tono = sorted(glob.glob(base+'/musica/*/*.mp3'))[0]
tapas = sorted(glob.glob(base+'/musica/*/cover.jpg'))
titulos = ["Camino al Río", "La Última Vuelta", "Luces del Puerto", "Carta sin Sello", "Madrugada Azul"]
nombres = [l.split('\t')[0] for l in open(tsv, encoding='utf-8') if l.strip() and not l.startswith('#')][:180]   # (los primeros: la tabla trae mas de mil)
for i, n in enumerate(nombres):
    d = dst+'/musica/%s - Disco Inventado' % n.replace('/', ' ')
    os.makedirs(d)
    for k in range(2):
        shutil.copy(tono, '%s/%02d %s.mp3' % (d, k+1, titulos[(i+k) % 5]))
    if i % 3 != 2 and tapas: shutil.copy(tapas[i % len(tapas)], d+'/cover.jpg')
print(len(nombres))
