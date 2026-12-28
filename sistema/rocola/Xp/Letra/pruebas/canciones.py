#!/usr/bin/env python3
"""Las canciones de JamendoLyrics por el protocolo, con la letra buena, temblada, corrida y de otra cancion.
uso (en ROCOLA_JAM la carpeta de datos; ROCOLA_LETRA un ejecutable compilado con --features pruebas):
  python3 -I canciones.py lp CARPETA PARTE DE   las redes una vez por cancion (guarda las probabilidades en CARPETA)
  python3 -I canciones.py casos CARPETA         alinea cada caso con ellas y saca la tabla
  python3 -I canciones.py raras CARPETA N       N letras buenas maltratadas al azar: que ninguna salida sea de las que LetraIa.cs tira. BIEN o MAL
  python3 -I canciones.py enteras PARTE DE      sin guardar nada: el programa completo, como lo usa la rocola (sirve el normal)
Los umbrales se escogieron con la mitad «de ajuste» (canciones pares de cada idioma); la tabla dice las dos mitades."""
import os, pickle, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun import *

CASOS = {'bien': (0, 0), 'temblada': (0, .4), '+1': (1, .2), '-1': (-1, .2), '+2': (2, .2), '-2': (-2, .2), '+3': (3, .2), '-3': (-3, .2), 'otra': (0, 0), 'otra_tiembla': (0, .4)}


def lista():
    """las de espanol e ingles (las demas el programa las rechaza por idioma); mitad: 0 de ajuste, 1 de medir"""
    C = [c for c in canciones() if c[1] in ('es', 'en')]
    n = {}
    R = []
    for c in C:
        k = n.get(c[1], 0)
        n[c[1]] = k + 1
        R.append((*c[:3], k % 2))
    return R


def del_caso(C, j, caso):
    b, idi, LL, _ = C[j]
    corre, tiembla = CASOS[caso]
    if caso.startswith('otra'):   # la letra de la siguiente del mismo idioma, con los tiempos de esta
        L = [c for c in C if c[1] == idi]
        o = L[([c[0] for c in L].index(b) + 1) % len(L)][2]
        V = versos(LL, 0, tiembla)
        return [(a, z, ' '.join(o[i % len(o)][0])) for i, (a, z, _) in enumerate(V)]
    return versos(LL, corre, tiembla)


def maltrata(r, V):
    """corre, encoge, repite, voltea, junta o revuelve pedazos de la letra (o le mete renglones que no son)"""
    for _ in range(r.choice([1, 1, 2, 3, 5])):
        i = r.randrange(len(V))
        j = min(len(V), i + r.randint(1, 12))
        d, e = r.uniform(-9, 9), r.uniform(.9, 1.1)
        o = r.randrange(11)
        if o == 0: V = [(a + d, z + d, t) for a, z, t in V]
        elif o == 1: V = V[:i] + [(a + 2 * d, z + 2 * d, t) for a, z, t in V[i:]]
        elif o == 2: V = [(a * e, z * e, t) for a, z, t in V]
        elif o == 3 and j - i < len(V): V = V[:i] + V[j:]
        elif o == 4: V = V[:j] + V[i:]
        elif o == 5: V = V[:i] + [(V[i][0] - .01, V[i][0], '')] + V[i:]
        elif o == 6: V = V[:i] + [(a, z, V[-1 - k][2]) for k, (a, z, _) in enumerate(V[i:j])] + V[j:]
        elif o == 7: V = V[:i] + [(V[i][0], V[j - 1][1], ' '.join(v[2] for v in V[i:j]))] + V[j:]
        elif o == 8: V = V[:i] + [(V[i][0], V[i][0], t) for _, _, t in V[i:j]] + V[j:]
        elif o == 9: V = V[:i] + [(V[i][0], V[i][1], r.choice(['♪', '¿? ... x2', '(Coro) la 1999', '你好 مرحبا', 'a' * 300]))] + V[i:]
        elif o == 10: V = V + [(V[-1][1] + k * abs(d) / 3, V[-1][1] + k * abs(d) / 3 + 2, V[k % len(V)][2]) for k in range(12)]
    return V


def no_cuadra(cab, R, V, dura):
    """lo que LetraIa.cs (Lee) no acepta: tira la cancion entera. None: todo bien"""
    antes = usados = 0
    for i, (u, _, t, fin) in enumerate(R):
        if len(t) != len(V[i][2].split()) or fin < 0 or any(b <= a for a, b in zip(t, t[1:] + [fin])) or (t and t[0] < 0):
            return 'horas que no crecen en %d' % i
        if not u:
            continue
        if fin > dura + .1: return 'acaba fuera de la cancion %d' % i
        if abs(t[0] - max(0, V[i][0])) > abs(float(cab['desfase'])) + 5: return 'movio de mas %d' % i
        if t[0] < antes: return 'empieza antes que el de antes %d' % i
        antes, usados = t[0], usados + 1
    return 'usa=1 sin renglones' if cab['usa'] == '1' and not usados else None


def datos(err):
    D = {}
    for l in err.splitlines():
        if l.startswith('DATO '):
            p = l.split()
            D[int(p[1])] = (float(p[2]), float(p[3]), int(p[4]), np.array([float(x) for x in p[5].split(',')]))
    return D


def estim(cab, R):
    return [np.array(r[2]) for r in R]


def mide(C, T, filtro):
    """T: {(j, caso): (cab, R, D)}; devuelve %a 0,3 s de lo que sale, % de renglones tocados, canciones peores que a ojo"""
    bien = a_ojo = total = toc = renglones = peores = 0
    for (j, caso), (cab, R, ojo) in T.items():
        if not filtro(j, caso):
            continue
        ref = np.concatenate([a for _, a, _ in C[j][2]])
        sale = np.concatenate([np.array(r[2]) for r in R])
        if caso.startswith('otra'):     # otra letra: solo cuenta cuanto se toca
            sale = ojo = ref + 9
        else:                           # lo que no se toca se queda como hoy
            sale = np.where(np.concatenate([[r[0]] * len(r[2]) for r in R]).astype(bool), sale, ojo)
        a = int((np.abs(sale - ref) <= .3).sum())
        o = int((np.abs(ojo - ref) <= .3).sum())
        bien += a
        a_ojo += o
        total += len(ref)
        toc += sum(r[0] for r in R)
        renglones += len(R)
        peores += a < o
    return 100 * bien / total, 100 * a_ojo / total, 100 * toc / renglones, peores


def a_ojo_de(C, j, caso):
    """el reparto por silabas dentro del renglon que llego (lo que se ve hoy)"""
    from comun import versos as _
    V = del_caso(C, j, caso)
    r = []
    for (ini, fin, t) in V:
        w = t.split()
        pe = [max(1, sum(1 for k, c in enumerate(x.lower()) if c in 'aeiouáéíóúü' and (k == 0 or x.lower()[k - 1] not in 'aeiouáéíóúü'))) + .25 for x in w]
        dur = max(.3, min(fin - ini, .8 * sum(pe) + 4))
        t0 = ini
        for q in pe:
            r.append(t0)
            t0 += dur * q / sum(pe)
    return np.array(r)


def tabla(C, T, titulo):
    print('\n== ' + titulo)
    print('%-13s %-7s %-6s %6s %6s %8s %6s' % ('caso', 'mitad', 'idioma', 'a ojo', 'ahora', 'tocados', 'peores'))
    for caso in CASOS:
        for mitad, idi in ((0, None), (1, None), (None, 'es'), (None, 'en')):
            f = lambda j, c: c == caso and (mitad is None or C[j][3] == mitad) and (idi is None or C[j][1] == idi)
            if not any(f(*k) for k in T):
                continue
            a, o, t, p = mide(C, T, f)
            nombre = {0: 'ajuste', 1: 'medir', None: 'todas'}[mitad]
            if caso.startswith('otra'):
                n = sum(1 for k, v in T.items() if f(*k) and v[0]['usa'] == '1')
                print('%-13s %-7s %-6s %6s %6s %7.1f%%   canciones tocadas %d' % (caso, nombre, idi or '-', '', '', t, n))
            else:
                print('%-13s %-7s %-6s %6.1f %6.1f %7.1f%% %6d' % (caso, nombre, idi or '-', o, a, t, p))


if __name__ == '__main__':
    modo = sys.argv[1]
    C = lista()
    if modo == 'lp':
        carpeta, parte, de = sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
        for j, (b, idi, LL, _) in enumerate(C):
            if j % de != parte or os.path.exists(os.path.join(carpeta, b + '.f32')):
                continue
            rc, cab, R, err = protocolo(audio(b), versos(LL), env={'ROCOLA_LETRA_TODO': '1', 'ROCOLA_LETRA_LP_GUARDA': os.path.join(carpeta, b + '.f32')})
            print(j, b[:40], rc, cab, flush=True)
    elif modo == 'casos':
        carpeta = sys.argv[2]
        T, D = {}, {}
        for j, (b, idi, LL, _) in enumerate(C):
            x = np.zeros(2 * 44100, '<f4') + .01
            x[::2] = -.01     # el programa no corre las redes: solo mira que haya sonido
            for caso in CASOS:
                rc, cab, R, err = protocolo(x, del_caso(C, j, caso), env={'ROCOLA_LETRA_LP_LEE': os.path.join(carpeta, b + '.f32'), 'ROCOLA_LETRA_DATOS': '1'})
                assert rc == 0, err
                T[j, caso] = (cab, R, a_ojo_de(C, j, caso))
                D[j, caso] = datos(err)
        pickle.dump((T, D), open(os.path.join(carpeta, 'casos.pkl'), 'wb'))
        tabla(C, T, 'con las probabilidades guardadas')
        for caso in CASOS:
            v = [float(T[k][0]['desfase']) for k in T if k[1] == caso]
            print('desfase hallado', caso, 'mediana %.2f, a 0,5 s o menos de lo puesto %d de %d' % (np.median(v), sum(abs(x + CASOS[caso][0]) <= .5 for x in v), len(v)))
    elif modo == 'raras':
        carpeta, mal, usa = sys.argv[2], 0, 0
        x = np.zeros(2 * 44100, '<f4') + .01
        x[::2] = -.01
        for s in range(int(sys.argv[3])):
            r = random.Random(s)
            b, idi, LL, _ = C[r.randrange(len(C))]
            f = os.path.join(carpeta, b + '.f32')
            V = [v for v in maltrata(r, versos(LL)) if len(v[2]) < 3000]
            rc, cab, R, err = protocolo(x, V, env={'ROCOLA_LETRA_LP_LEE': f})
            que = 'salio con %d: %s' % (rc, err[:200]) if rc or len(R) != len(V) else no_cuadra(cab, R, V, os.path.getsize(f) / 288 * 256 / 22050 * 3)
            usa += rc == 0 and cab['usa'] == '1'
            if que:
                mal += 1
                print('MAL  semilla', s, b[:30], que, flush=True)
        print('MAL: %d' % mal if mal else 'BIEN', '(letras que toca: %d de %s)' % (usa, sys.argv[3]))
        sys.exit(1 if mal else 0)
    elif modo == 'tabla':
        T = {}
        for f in sys.argv[2:]:
            x = pickle.load(open(f, 'rb'))
            T.update(x[0] if isinstance(x, tuple) else x)
        tabla(C, T, 'lo guardado')
        for caso in CASOS:
            v = [float(T[k][0]['desfase']) for k in T if k[1] == caso]
            if v:
                print('desfase', caso, 'mediana %.2f, a 0,5 s o menos de lo puesto %d de %d' % (np.median(v), sum(abs(x + CASOS[caso][0]) <= .5 for x in v), len(v)))
    elif modo == 'enteras':
        parte, de = int(sys.argv[2]), int(sys.argv[3])
        T = {}
        for j, (b, idi, LL, _) in enumerate(C):
            if j % de != parte:
                continue
            x = audio(b)
            rc, cab, R, err = protocolo(x, versos(LL))
            assert rc == 0, err
            T[j, 'bien'] = (cab, R, a_ojo_de(C, j, 'bien'))
            ref = np.concatenate([a for _, a, _ in LL])
            fin = [abs(r[3] - LL[i][2]) for i, r in enumerate(R) if r[0]]
            print('%2d %-40s %s a %.1f usa=%s %s/%s cpu=%s mem=%s fin_med=%.2f dur=%.0f' % (j, b[:40], idi, 100 * np.mean(np.abs(np.concatenate([r[2] for r in R]) - ref) <= .3), cab['usa'], cab['renglones'], cab['porque'], cab['cpu'], cab['memoria'], np.median(fin) if fin else -1, len(x) / 44100), flush=True)
        pickle.dump(T, open(os.path.join(os.environ.get('ROCOLA_SALIDA', '.'), 'enteras%d.pkl' % parte), 'wb'))
