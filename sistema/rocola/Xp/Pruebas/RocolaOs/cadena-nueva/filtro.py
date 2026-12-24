# lfilter y bilinear de scipy.signal para las pruebas del sonido; si la maquina no tiene scipy, lo mismo en Python (24-12-2026: sin el, «mejoras» y «mp3» no corrian)
import numpy as np
try:
    from scipy.signal import lfilter, bilinear
except ImportError:
    def lfilter(b, a, x, axis=0):   # forma directa II transpuesta, a lo largo del primer eje
        b = [float(v) / float(a[0]) for v in b]; a = [float(v) / float(a[0]) for v in a]
        n = max(len(a), len(b)); b += [0.0] * (n - len(b)); a += [0.0] * (n - len(a))
        x = np.asarray(x, dtype=np.float64); assert axis == 0
        if x.ndim > 1:
            return np.stack([lfilter(b, a, x[:, k]) for k in range(x.shape[1])], axis=1)
        sal = [0.0] * len(x); z = [0.0] * n   # (el ultimo de z siempre es 0)
        for i, v in enumerate(x.tolist()):
            y = b[0] * v + z[0]
            for k in range(1, n):
                z[k - 1] = b[k] * v + z[k] - a[k] * y
            sal[i] = y
        return np.array(sal)

    def bilinear(b, a, fs):   # solo de primer orden: s = 2 fs (z - 1) / (z + 1)
        assert len(b) == 2 and len(a) == 2
        k = 2.0 * fs; d = a[0] * k + a[1]
        return np.array([(b[0] * k + b[1]) / d, (b[1] - b[0] * k) / d]), np.array([1.0, (a[1] - a[0] * k) / d])
