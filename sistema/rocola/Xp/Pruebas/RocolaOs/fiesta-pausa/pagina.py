#!/usr/bin/env python3
# Arranca la rocola entera (la de telefono59-nuevo/api.py) con musica y corre celular59/pausa.mjs, la pagina de verdad. Ver prueba.sh de fiesta-pausa: W, D0, PUERTO, RX; FOTOS=carpeta; MJS=reproductor.mjs prueba el reproductor grande
import os, signal, subprocess, sys, time
G = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(G, '..', 'telefono59-nuevo')); os.environ['ESCENAS'] = ''
import api as A
r = A.Rocola('pagina', ajustes='telefono_pedir=1\r\n')
if not r.arranca(): sys.exit(1)
for q in ('Ruido de Fondo', 'Lenta', 'Luna') + (('Tono de Cuarenta', 'Estrella') if os.environ.get('MJS') else ()): A.pon(q); time.sleep(.5)
A.espera(lambda: (A.c59().get('dur') or 0) > 0, 20)
os.environ['U_ENC'] = 'http://127.0.0.1:%d/t/%s' % (A.PUERTO, A.KE)
n = subprocess.run(['node', os.path.join(G, '..', 'celular59', os.environ.get('MJS', 'pausa.mjs')), 'http://127.0.0.1:%d/t/%s' % (A.PUERTO, A.KD)] + ([os.environ['FOTOS']] if os.environ.get('FOTOS') else []), timeout=110).returncode
r.cierra(signal.SIGKILL); sys.exit(n)
