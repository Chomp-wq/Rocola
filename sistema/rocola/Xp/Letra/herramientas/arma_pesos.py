#!/usr/bin/env python3
"""Arma pesos/voz.p8, pesos/letra.p8 y pesos/dic.bin desde los archivos originales (solo numpy).
uso: python3 -I arma_pesos.py VOCALS.pth CHECKPOINT_Baseline cmudict.dict SALIDA
De donde sale cada archivo: LICENCIAS.txt.

Los .pth/.checkpoint de PyTorch son un zip con un pickle: se leen aqui sin PyTorch y sin dejar que el pickle llame a nada mas.
Las matrices van en 8 bits, una escala por fila de la primera dimension; los vectores y el banco mel, en 32."""
import collections, io, pickle, struct, sys, zipfile
import numpy as np

TIPOS = {'FloatStorage': np.float32, 'LongStorage': np.int64, 'DoubleStorage': np.float64}


def lee_torch(ruta):
    """El formato de PyTorch de ahora (un zip) o el viejo (varios pickles seguidos y luego los almacenes), que es el de umxhq."""
    def arma(almacen, despl, forma, pasos, *_):
        n = int(np.prod(forma)) if forma else 1
        paso = 1
        for d, s in zip(reversed(forma), reversed(pasos)):
            assert d == 1 or s == paso, 'tensor no seguido'
            paso *= d
        return Tensor(almacen, despl, n, forma)

    class Tensor:
        def __init__(self, *a):
            self.a = a

        def vale(self):
            almacen, despl, n, forma = self.a
            return almacen.d[despl:despl + n].reshape(forma).copy()

    class Almacen:
        d = None

    almacenes = {}

    class U(pickle.Unpickler):
        def find_class(self, m, n):
            if m == 'collections' and n == 'OrderedDict':
                return collections.OrderedDict
            if m == 'torch._utils' and n == '_rebuild_tensor_v2':
                return arma
            if m == 'torch' and n in TIPOS:
                return TIPOS[n]
            raise pickle.UnpicklingError(f'no se permite {m}.{n}')

        def persistent_load(self, pid):
            _, tipo, clave = pid[:3]
            if clave not in almacenes:
                al = almacenes[clave] = Almacen()
                al.tipo = tipo
                if z:
                    al.d = np.frombuffer(z.read(raiz + 'data/' + clave), tipo)
            return almacenes[clave]

    def resuelve(o):
        if isinstance(o, Tensor):
            return o.vale()
        if isinstance(o, dict):
            return {k: resuelve(v) for k, v in o.items()}
        return o

    if zipfile.is_zipfile(ruta):
        z = zipfile.ZipFile(ruta)
        pkl = next(n for n in z.namelist() if n.endswith('/data.pkl'))
        raiz = pkl[:-len('data.pkl')]
        return resuelve(U(io.BytesIO(z.read(pkl))).load())
    z = None
    f = open(ruta, 'rb')
    U(f).load(), U(f).load(), U(f).load()     # numero magico, version del formato, datos de la maquina
    o = U(f).load()
    for clave in U(f).load():                 # los almacenes, en este orden: 8 bytes con la cuenta y los datos
        al = almacenes[clave]
        n = struct.unpack('<q', f.read(8))[0]
        al.d = np.frombuffer(f.read(n * np.dtype(al.tipo).itemsize), al.tipo)
    return resuelve(o)


def voz(ruta):   # Open-Unmix (voz): lotes normalizados fundidos y solo las casillas que se usan
    c = lee_torch(ruta)
    T = {}

    def bn(k):
        e = c[k + '.weight'] / np.sqrt(c[k + '.running_var'] + 1e-5)
        return e, c[k + '.bias'] - c[k + '.running_mean'] * e
    e, b = bn('bn1')
    W = c['fc1.weight'] * np.tile(c['input_scale'], 2)[None]
    b0 = c['fc1.weight'] @ np.tile(c['input_mean'] * c['input_scale'], 2)
    T['ent.w'] = W * e[:, None]
    T['ent.b'] = b0 * e + b
    for l in range(3):
        for d, s in (('ida', ''), ('vuelta', '_reverse')):
            T[f'r{l}.{d}.wx'] = c[f'lstm.weight_ih_l{l}{s}']
            T[f'r{l}.{d}.wh'] = c[f'lstm.weight_hh_l{l}{s}']
            T[f'r{l}.{d}.b'] = c[f'lstm.bias_ih_l{l}{s}'] + c[f'lstm.bias_hh_l{l}{s}']
    e, b = bn('bn2')
    T['med.w'] = c['fc2.weight'] * e[:, None]
    T['med.b'] = b
    e, b = bn('bn3')
    q = np.r_[0:744, 2049:2049 + 744]
    os_ = np.tile(c['output_scale'], 2)[q]
    T['sal.w'] = c['fc3.weight'][q] * (e[q] * os_)[:, None]
    T['sal.b'] = b[q] * os_ + np.tile(c['output_mean'], 2)[q]
    return T


def banco_mel():   # 128 x 257, 22 050 Hz, ventana de 512
    f = np.linspace(0, 22050 // 2, 257)
    m = lambda h: 2595 * np.log10(1 + h / 700)
    p = np.linspace(m(0), m(22050 / 2), 130)
    h = 700 * (10 ** (p / 2595) - 1)
    d = np.diff(h)
    s = h[None] - f[:, None]
    return np.maximum(0, np.minimum(-s[:, :-2] / d[:-1], s[:, 2:] / d[1:])).astype(np.float32).T


def letra(ruta):   # la red de los sonidos (LyricsAlignment-Multilingual, «Baseline»)
    c = lee_torch(ruta)['model_state_dict']
    NOM = {'cnn_layers.0': 'c0', 'rescnn_layers.0.cnn1': 'c1', 'rescnn_layers.0.cnn2': 'c2', 'rescnn_layers.0.layer_norm1.layer_norm': 'n1',
           'rescnn_layers.0.layer_norm2.layer_norm': 'n2', 'fully_connected': 'fc', 'bilstm.0.BiLSTM': 'l1', 'bilstm.1.BiLSTM': 'l2',
           'bilstm.2.BiLSTM': 'l3', 'classifier.0': 'out'}
    m = {}
    for k, v in c.items():
        a, z = k.rsplit('.', 1)
        m[NOM[a] + '.' + z] = v
    T = {}
    for a in ('c0', 'c1', 'c2', 'n1', 'n2', 'fc', 'out'):
        T[a + '.w'] = m[a + '.weight']
        T[a + '.b'] = m[a + '.bias']
    for d, s in (('ida', ''), ('vuelta', '_reverse')):
        T[f'l1.{d}.wx'] = m['l1.weight_ih_l0' + s]
        T[f'l1.{d}.wh'] = m['l1.weight_hh_l0' + s]
        T[f'l1.{d}.b'] = m['l1.bias_ih_l0' + s] + m['l1.bias_hh_l0' + s]
    g = np.r_[0:256, 512:768, 768:1024]   # solo entrada, candidata y salida: el olvido no se usa
    for l in ('l2', 'l3'):
        for d, s in (('ida', ''), ('vuelta', '_reverse')):
            T[f'{l}.{d}.wx'] = m[l + '.weight_ih_l0' + s][g]
            T[f'{l}.{d}.b'] = (m[l + '.bias_ih_l0' + s] + m[l + '.bias_hh_l0' + s])[g]
    T['mel'] = banco_mel()
    return T


def guarda(ruta, T):
    """'ROCP8' n; por cada una: largo nombre, nombre, ndim, forma, tipo (0: f32; 1: escalas f32 por fila + int8), datos."""
    with open(ruta, 'wb') as o:
        o.write(b'ROCP8\0\0\0' + struct.pack('<I', len(T)))
        for n, a in T.items():
            a = np.ascontiguousarray(a, np.float32)
            o.write(struct.pack('<I', len(n)) + n.encode() + struct.pack('<I%dI' % a.ndim, a.ndim, *a.shape))
            if a.ndim >= 2 and n != 'mel':
                f = a.reshape(a.shape[0], -1)
                m = np.abs(f).max(1)
                q = f / np.where(m > 0, m, 1)[:, None] * np.float32(127)
                q = (np.sign(q) * np.floor(np.abs(q) + np.float32(.5))).astype(np.int8)
                o.write(b'\1' + m.astype('<f4').tobytes() + q.tobytes())
            else:
                o.write(b'\0' + a.astype('<f4').tobytes())


FONOS = 'AA AE AH AO AW AY B CH D DH EH ER EY F G HH IH IY JH K L M N NG OW OY P R S SH T TH UH UW V W Y Z ZH'.split()


def dicc(entra, sale):
    """Un renglon por palabra, en orden de bytes (para busqueda binaria): palabra, espacio y un byte por sonido
    (128 + 3 x sonido + tono; tono 0, 1 o 2; sin variantes ni comentarios)."""
    D = {}
    for l in open(entra, 'rb').read().split(b'\n'):
        if l[:1] in (b';', b'#'):
            continue
        p = l.split(b'#')[0].split()
        if len(p) < 2 or p[0].endswith(b')'):
            continue
        v = []
        for x in p[1:]:
            s = x.decode()
            t = int(s[-1]) if s[-1] in '012' else 0
            v.append(128 + 3 * FONOS.index(s.rstrip('012')) + t)
        D[p[0].lower()] = bytes(v)
    with open(sale, 'wb') as o:
        for k in sorted(D):
            o.write(k + b' ' + D[k] + b'\n')
    return len(D)


if __name__ == '__main__':
    if len(sys.argv) != 5:
        raise SystemExit(__doc__)
    v, l, d, s = sys.argv[1:]
    guarda(s + '/voz.p8', voz(v))
    guarda(s + '/letra.p8', letra(l))
    print(dicc(d, s + '/dic.bin'), 'palabras en el diccionario')
