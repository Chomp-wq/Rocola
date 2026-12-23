#!/usr/bin/env python3
# EL APARATO FINGIDO DE LAS PRUEBAS DE LAS TECLAS (4-12-2026, encargo T de sistema-49). Esta maquina no tiene /dev/uinput: rocola-xp, con
# ROCOLA_TECLAS=1 y ROCOLA_TECLAS_FALSAS=CARPETA, lee los aparatos de esa carpeta (Plataforma/TeclasAparato.cs) y este programa los maneja:
#   evdev.py CARPETA GUION
# CARPETA: se crean en ella event0 (un FIFO) y event1, con su eventN.nombre y eventN.id, y el FIFO «kmsg» (renglones del nucleo).
# GUION: un archivo con un renglon por accion, «SEGUNDOS ACCION ARGUMENTOS» (SEGUNDOS desde que arranco este programa, en orden):
#   down C [N]      aprieta la tecla de Linux C en el aparato N (0 por omision): actualiza el estado que contesta EVIOCGKEY y manda valor 1
#   up C [N]        la suelta (estado y valor 0)
#   tap C MS [N]    down, MS milisegundos y up (la hora de cada evento es la de verdad: el pulso mide MS)
#   hold C MS [N]   down, y el nucleo repite (valor 2) a los 250 ms y cada 33 ms hasta los MS, y up
#   rep C [N]       un solo evento de valor 2 (la repeticion del nucleo) con su SYN_REPORT, sin tocar el estado (la 55, SP: la prueba del monedero los pone a mano)
#   pegadas C V MS [N]  V pulsaciones de C (de 5 ms cada una) que el nucleo vio cada MS milisegundos y que se leen todas juntas: la pantalla atrasada (23-12-2026)
#   latido C MS [N] solo el latido (valor 2 cada 33 ms durante MS), sin tocar el estado
#   perdido C [N]   la tecla se suelta en el nucleo (el estado) pero el evento de soltar NO se manda: un soltar perdido
#   drop [N]        manda SYN_DROPPED y, hasta el SYN_REPORT, lo que se le diga con «dentro»
#   dentro C [N]    (despues de drop) un apretar de C que se pierde: solo el estado cambia (y un evento que la rocola debe tirar)
#   fin [N]         el SYN_REPORT que cierra el SYN_DROPPED
#   estado C... [N] pone las teclas que el nucleo cree apretadas (sin eventos); vacio = ninguna  (un -N final elige el aparato: «@N»)
#   sinestado [N]   EVIOCGKEY falla; consestado [N] vuelve a contestar
#   quita [N]       el aparato se desconecta (evento 0xFFFF)
#   kmsg TEXTO      un renglon del nucleo (formato de /dev/kmsg) con ese mensaje
# Los argumentos opcionales de aparato van como «@N» al final (down 46 @1).
import os, struct, sys, time, errno

carpeta, guion = sys.argv[1], sys.argv[2]
os.makedirs(carpeta, exist_ok=True)
aparatos = {}   # N -> (fd, teclas abajo)
EV_SYN, EV_KEY, SYN_REPORT, SYN_DROPPED = 0, 1, 0, 3

def ruta(n): return os.path.join(carpeta, 'event%d' % n)

def prepara():
    for n, nombre, ident in ((0, 'Placa de botones de prueba', '3 0x1a86 0xe026 0x0110'), (1, 'Teclado de prueba', '3 0x046d 0xc31c 0x0110')):
        r = ruta(n)
        if not os.path.exists(r): os.mkfifo(r)
        open(r + '.nombre', 'w').write(nombre + '\n')
        open(r + '.id', 'w').write(ident + '\n')
        open(r + '.estado', 'w').write('')
        for x in ('.sinestado', '.norep'):
            try: os.unlink(r + x)
            except FileNotFoundError: pass
        aparatos[n] = [None, set()]
    if os.environ.get('EVDEV_SOLO_SW'):   # (la 55, MEMORIA4) un aparato que solo tiene EV_SW (una toma de audio): la rocola no debe leerlo
        r = ruta(2)
        if not os.path.exists(r): os.mkfifo(r)
        open(r + '.nombre', 'w').write('Toma de audio de prueba\n')
        open(r + '.id', 'w').write('0 0x0000 0x0000 0x0000\n')
        open(r + '.soloswitch', 'w').write('')
    k = os.path.join(carpeta, 'kmsg')
    if not os.path.exists(k): os.mkfifo(k)

def fd_de(n):
    a = aparatos[n]
    while a[0] is None:
        try: a[0] = os.open(ruta(n), os.O_WRONLY | os.O_NONBLOCK)
        except OSError as e:
            if e.errno in (errno.ENXIO, errno.ENOENT): time.sleep(0.05); continue
            raise
    return a[0]

hora = None   # (pegadas) la hora del nucleo (us) que lleva el evento, en vez de la de ahora
def manda(n, tipo, codigo, valor):
    t = time.monotonic_ns() // 1000 if hora is None else hora
    dato = struct.pack('<qqHHi', t // 1000000, t % 1000000, tipo, codigo, valor)
    fd = fd_de(n)
    for _ in range(200):
        try: os.write(fd, dato); return
        except OSError as e:
            if e.errno in (errno.EPIPE, errno.EAGAIN): time.sleep(0.02); continue   # (sin lector un momento: el aparato volvio a abrirse)
            raise

def escribe_estado(n):
    open(ruta(n) + '.estado', 'w').write(' '.join(str(c) for c in sorted(aparatos[n][1])))

def tecla(n, c, valor):
    # (la 55, SP) el nucleo de verdad cambia el estado de la tecla y encola el evento en un mismo paso. Aqui son dos escrituras: al APRETAR, primero el estado y
    # despues el evento (el estado nunca va por detras del evento); al SOLTAR, primero el evento y despues el estado (el estado «suelta» nunca se ve sin
    # el evento ya en la cola). Con la maquina cargada, este programa puede quedarse dormido entre las dos y enganar a la conciliacion
    a = aparatos[n][1]
    if valor == 1: a.add(c); escribe_estado(n)
    manda(n, EV_KEY, c, valor); manda(n, EV_SYN, SYN_REPORT, 0)
    if valor == 0: a.discard(c); escribe_estado(n)

def esperar_hasta(t0, s):
    d = t0 + s - time.monotonic()
    if d > 0: time.sleep(d)

def aparato_de(args):
    for x in args:
        if x.startswith('@'): return int(x[1:]), [y for y in args if y != x]
    return 0, args

prepara()
acciones = []
for l in open(guion):
    l = l.strip()
    if not l or l.startswith('#'): continue
    p = l.split(None, 2)
    acciones.append((float(p[0]), p[1], p[2].split() if len(p) > 2 else [], p[2] if len(p) > 2 else ''))
t0 = time.monotonic()
for s, acc, args, crudo in acciones:
    esperar_hasta(t0, s)
    if acc == 'kmsg':
        fd = os.open(os.path.join(carpeta, 'kmsg'), os.O_RDWR | os.O_NONBLOCK)
        us = int((time.monotonic() - t0) * 1e6)
        os.write(fd, ('6,%d,%d,-;%s\n SUBSYSTEM=usb\n' % (int(us / 1000), us, crudo)).encode()); os.close(fd)
        continue
    n, a = aparato_de(args)
    if acc == 'down': tecla(n, int(a[0]), 1)
    elif acc == 'up': tecla(n, int(a[0]), 0)
    elif acc == 'tap':
        tecla(n, int(a[0]), 1); time.sleep(int(a[1]) / 1000.0); tecla(n, int(a[0]), 0)
    elif acc == 'hold':
        c, ms = int(a[0]), int(a[1]); ini = time.monotonic()
        tecla(n, c, 1)
        while (time.monotonic() - ini) * 1000 < ms:
            time.sleep(0.033)
            if (time.monotonic() - ini) * 1000 >= 250 and (time.monotonic() - ini) * 1000 < ms:
                manda(n, EV_KEY, c, 2); manda(n, EV_SYN, SYN_REPORT, 0)
        tecla(n, c, 0)
    elif acc == 'pegadas':
        c, v, ms = int(a[0]), int(a[1]), int(a[2])
        base = time.monotonic_ns() // 1000 - v * ms * 1000
        for i in range(v):
            hora = base + i * ms * 1000; tecla(n, c, 1); hora += 5000; tecla(n, c, 0)
        hora = None
    elif acc == 'rep': manda(n, EV_KEY, int(a[0]), 2); manda(n, EV_SYN, SYN_REPORT, 0)
    elif acc == 'latido':
        c, ms = int(a[0]), int(a[1]); ini = time.monotonic()
        while (time.monotonic() - ini) * 1000 < ms:
            manda(n, EV_KEY, c, 2); manda(n, EV_SYN, SYN_REPORT, 0); time.sleep(0.033)
    elif acc == 'perdido':
        aparatos[n][1].discard(int(a[0])); escribe_estado(n)
    elif acc == 'drop': manda(n, EV_SYN, SYN_DROPPED, 0)
    elif acc == 'dentro':
        c = int(a[0]); aparatos[n][1].add(c); escribe_estado(n); manda(n, EV_KEY, c, 1)
    elif acc == 'fin': manda(n, EV_SYN, SYN_REPORT, 0)
    elif acc == 'estado':
        aparatos[n][1] = set(int(x) for x in a); escribe_estado(n)
    elif acc == 'sinestado': open(ruta(n) + '.sinestado', 'w').write('')
    elif acc == 'consestado':
        try: os.unlink(ruta(n) + '.sinestado')
        except FileNotFoundError: pass
    elif acc == 'quita':
        manda(n, 0xFFFF, 0, 0); aparatos[n][0] = None; aparatos[n][1] = set(); escribe_estado(n)
    else: print('accion desconocida:', acc, file=sys.stderr)
