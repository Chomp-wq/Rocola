"""Lo comun a las pruebas: correr el programa por su protocolo y leer las canciones de JamendoLyrics (no estan en el repositorio:
su carpeta se dice en ROCOLA_JAM; hacen falta numpy y ffmpeg)."""
import csv, glob, os, random, subprocess
import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
PROG = os.environ.get('ROCOLA_LETRA', os.path.join(AQUI, '..', 'target', 'release', 'rocola-letra'))
JAM = os.environ.get('ROCOLA_JAM', '')
IDIOMA = {'Spanish': 'es', 'English': 'en', 'French': 'fr', 'German': 'de'}


def protocolo(audio, versos, tasa=44100, uso=100, muestras=None, env=None, prog=None):
    """versos: [(ini, fin, texto)]; audio: float32 mono. Devuelve (codigo, cabecera dict, [(u, seg, tiempos, fin)], error)."""
    e = ('LETRA1 %d %d %d %d\n' % (tasa, len(audio) if muestras is None else muestras, len(versos), uso)).encode()
    e += ''.join('%.3f %.3f\t%s\n' % v for v in versos).encode() + np.asarray(audio, '<f4').tobytes()
    r = subprocess.run([prog or PROG, '--mide'], input=e, capture_output=True, env={**os.environ, **(env or {})}, timeout=900)
    return (r.returncode, *lee(r.stdout.decode()), r.stderr.decode())


def lee(salida):
    L = salida.splitlines()
    if not L:
        return None, []
    assert L[0].startswith('OK '), L[0]
    cab = dict(x.split('=', 1) for x in L[0].split()[1:])
    R = []
    for i, l in enumerate(L[1:]):
        c = l.split()
        assert int(c[0]) == i
        R.append((int(c[1]), float(c[2]), [float(x) for x in c[3:-1]], float(c[-1])))
    return cab, R


def canciones():
    if not JAM:
        raise SystemExit('pon en ROCOLA_JAM la carpeta de JamendoLyrics')
    S = []
    for r in csv.DictReader(open(os.path.join(JAM, 'JamendoLyrics.csv'))):
        b = r['Filepath'][:-4]
        W = list(csv.DictReader(open(os.path.join(JAM, 'annotations/words', b + '.csv'))))
        L = [l.split() for l in open(os.path.join(JAM, 'lyrics', b + '.txt')).read().splitlines() if l.strip()]
        i, LL = 0, []
        for l in L:
            w = W[i:i + len(l)]
            i += len(l)
            LL.append((l, [float(q['word_start']) for q in w], float(w[-1]['word_end'])))
        assert i == len(W), b
        S.append((b, IDIOMA[r['Language']], LL, r))
    return S


def audio(b, tasa=44100):
    m = glob.glob(os.path.join(JAM, 'subsets/*/mp3', glob.escape(b) + '.mp3'))[0]
    r = subprocess.run(['ffmpeg', '-v', 'error', '-i', m, '-ac', '2', '-ar', str(tasa), '-f', 'f32le', '-'], capture_output=True, check=True)
    x = np.frombuffer(r.stdout, '<f4').reshape(-1, 2)
    return (x[:, 0] + x[:, 1]) * np.float32(.5)


def versos(LL, corre=0.0, tiembla=0.0, semilla=5):
    """Los renglones como los daria un LRC: empiezan con su primera palabra (con temblor al azar) y acaban donde empieza el que sigue."""
    rng = random.Random(semilla)
    T = [max(0, a[0] + rng.uniform(-tiembla, tiembla)) for _, a, _ in LL]
    F = [T[i + 1] if i + 1 < len(LL) else LL[i][2] + 0.5 for i in range(len(LL))]
    return [(max(0, T[i] + corre), max(0, F[i] + corre), ' '.join(LL[i][0])) for i in range(len(LL))]
