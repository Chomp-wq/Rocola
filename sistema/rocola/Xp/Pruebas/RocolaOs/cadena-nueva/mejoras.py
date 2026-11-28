#!/usr/bin/env python3
# mejoras.py CARPETA: las senales INVENTADAS de las mejoras del 28-11-2026 de la cadena nueva (P3, P6, P9; nada de musica de verdad), en WAV:
#   t22.wav       a 22 050 Hz: un tono de 1 kHz a -6 dBFS y uno de 9 kHz a -12 (P6: lo que el convertidor deja del de 9 kHz y si da imagenes)
#   t48.wav       a 48 000 Hz: 1 kHz a -6 y 23 kHz a -12 (P6: lo de arriba de 22,05 kHz se tiene que ir sin doblarse a 21,1 kHz)
#   cielito.wav   24 s de «musica» con frases que suben y bajan (la forma del volumen dice algo), a 44,1 kHz, agudos hasta 20 kHz (P3)
#   remaster.wav  la misma con otro tono (+5 dB de graves bajo 150 Hz y +4 de agudos sobre 5 kHz): un remasterizado (P3: otro tono)
#   otra.wav      la misma «cancion» tocada otra vez (otras frases): otra grabacion (P3: otra forma)
#   larga.wav     cielito con 1,5 s mas de musica (P3: dura distinto)
import sys, wave
import numpy as np
out = sys.argv[1]

def guarda(nombre, y, fs):
    s = np.round(np.clip(y, -1, 32767 / 32768) * 32767).astype('<i2')
    with wave.open(out + "/" + nombre, "wb") as wf:
        wf.setnchannels(2); wf.setsampwidth(2); wf.setframerate(fs); wf.writeframes(s.tobytes())

def tonos(fs, seg, a, b):
    t = np.arange(int(fs * seg)) / fs
    x = 0.5 * np.sin(2 * np.pi * a * t) + 0.25 * np.sin(2 * np.pi * b * t)
    return np.stack([x, x], axis=1)

guarda("t22.wav", tonos(22050, 6, 1000, 9000), 22050)
guarda("t48.wav", tonos(48000, 6, 1000, 23000), 48000)

fs = 44100
def cancion(seg, semilla):
    rng = np.random.default_rng(semilla)
    n = int(fs * seg); t = np.arange(n) / fs
    w = rng.standard_normal((n, 2)); f = np.fft.rfftfreq(n, 1 / fs); f[0] = 1
    for c in range(2):
        X = np.fft.rfft(w[:, c]); X /= np.sqrt(f); X[f < 30] = 0; w[:, c] = np.fft.irfft(X, n)
    w /= np.max(np.abs(w))
    bass = 0.5 * np.sin(2 * np.pi * 55 * t); chord = sum(0.12 * np.sin(2 * np.pi * fr * t) for fr in (220, 277.2, 329.6, 440, 880, 1760, 3520))
    x = 0.6 * w + (bass + chord)[:, None]
    # las frases: cada 1,5 s otro nivel (de -10 a 0 dB), con rampas de 0,2 s
    lv = 10 ** (rng.uniform(-10, 0, size=int(seg / 1.5) + 2) / 20)
    env = np.interp(t, np.arange(len(lv)) * 1.5, lv)
    x = x * env[:, None]
    return x / np.max(np.abs(x)) * 0.9

def estante(x, f0, db, alto):
    A = 10 ** (db / 40); w0 = 2 * np.pi * f0 / fs; al = np.sin(w0) / (2 * 0.7071); c = np.cos(w0); k = 2 * np.sqrt(A) * al
    if not alto:
        b = [A * ((A + 1) - (A - 1) * c + k), 2 * A * ((A - 1) - (A + 1) * c), A * ((A + 1) - (A - 1) * c - k)]; a = [(A + 1) + (A - 1) * c + k, -2 * ((A - 1) + (A + 1) * c), (A + 1) + (A - 1) * c - k]
    else:
        b = [A * ((A + 1) + (A - 1) * c + k), -2 * A * ((A - 1) + (A + 1) * c), A * ((A + 1) + (A - 1) * c - k)]; a = [(A + 1) - (A - 1) * c + k, 2 * ((A - 1) - (A + 1) * c), (A + 1) - (A - 1) * c - k]
    from scipy.signal import lfilter
    return lfilter(np.array(b) / a[0], np.array(a) / a[0], x, axis=0)

c = cancion(24, 11)
guarda("cielito.wav", c, fs)
r = estante(estante(c, 150, 5, False), 5000, 4, True)
guarda("remaster.wav", r / np.max(np.abs(r)) * 0.9, fs)
guarda("otra.wav", cancion(24, 12), fs)
guarda("larga.wav", np.concatenate([c, cancion(1.5, 13) * 0.5]), fs)
print("MEJORAS listas en", out)
