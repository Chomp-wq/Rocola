#!/usr/bin/env python3
# continuidad.py SONADO.RAW HZ1 HZ2: lo que sono la tarjeta con reloj (S32_LE, estereo, 44,1 kHz) no tiene huecos (silencio exacto de 2 ms o mas) dentro de lo que
# suena, y su primer tramo es HZ1 y el ultimo HZ2 (por FFT; la medida de frecuencias.py con una transicion dentro baja unos Hz). Sale con 0 si todo bien.
# (5-12-2026, encargo AR: copiar musica y reescanear la biblioteca con algo sonando no debe cortar el sonido.)
import sys
import numpy as np

d = np.fromfile(sys.argv[1], dtype='<i4').reshape(-1, 2).astype(np.float64) / 2 ** 31
hz1, hz2 = float(sys.argv[2]), float(sys.argv[3])
sr = 44100
m = np.abs(d).max(axis=1)
sil = m < 1e-5
idx = np.where(~sil)[0]
if len(idx) == 0:
    print("no sono nada"); sys.exit(1)
a, b = int(idx[0]), int(idx[-1])
huecos = 0
i = a
while i < b:
    if sil[i]:
        j = i
        while j < b and sil[j]:
            j += 1
        if (j - i) / sr >= 0.002:
            huecos += 1
        i = j
    else:
        i += 1


def tono(t0, t1):
    s = d[int(t0 * sr):int(t1 * sr), 0]
    s = s * np.hanning(len(s))
    f = np.abs(np.fft.rfft(s, 1 << 20))
    return f.argmax() * sr / (1 << 20)


t1 = tono(a / sr + 2, a / sr + 13)
t2 = tono(b / sr - 11, b / sr - 1)
print("suena de %.2f a %.2f s; huecos de 2 ms o mas: %d; primer tramo %.1f Hz, ultimo %.1f Hz" % (a / sr, b / sr, huecos, t1, t2))
sys.exit(0 if huecos == 0 and abs(t1 - hz1) < 3 and abs(t2 - hz2) < 3 else 1)
