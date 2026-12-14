#!/usr/bin/env python3
# senales.py CARPETA: las senales INVENTADAS de la prueba de la medida rapida (la 55, encargo MR; nada de musica de verdad), en WAV de 44,1 kHz (y
# una de 48 y otra de 22,05), para codificarlas en MP3 con LAME (prueba.sh). Lo que la banda del bar tiene y lo que mas cuesta medir bien:
#   tuba.wav       «banda»: tuba de 40 a 120 Hz (sus fundamentales, fuertes, con 3 armonicos), metales en acordes de 200 Hz a 3 kHz con ataques duros
#                  y una tarola; 150 s, a todo volumen (un master fuerte: casi en 0 dBFS)
#   metales.wav    solo metales muy fuertes (ataques de 5 ms, picos sueltos) sobre un colchon suave; 120 s
#   pico_final.wav una cancion SUAVE (-24 dBFS de media) con UN golpe enorme (casi 0 dBFS) a los 197 s de 200 (el pico real esta al final: la medida
#                  que solo mira tramos lo perderia)
#   pico_medio.wav lo mismo con el golpe a la mitad y otro a los 3 s
#   entre.wav      un seno de fs/4 con fase de 45 grados en rafagas (el pico real 3 dB sobre el de muestra) sobre musica suave; 90 s
#   recortada.wav  musica aplastada contra 0 dBFS (un master recortado); 120 s
#   intro.wav      30 s de intro bajita (-35 dBFS) y despues fuerte; 150 s
#   larga.wav      «musica» de 420 s (7 minutos: la mas larga de la prueba)
#   t48.wav        «banda» a 48 kHz, 100 s;  t22.wav  «banda» a 22,05 kHz, 100 s
#   continua.wav   40 s de metales con una continua en el izquierdo (-38 dBFS: pide el arreglo de XP de la continua)
import sys, wave
import numpy as np
out = sys.argv[1]

def guarda(nombre, y, fs):
    s = np.round(np.clip(y, -1, 32767 / 32768) * 32767).astype('<i2')
    with wave.open(out + "/" + nombre, "wb") as wf:
        wf.setnchannels(2); wf.setsampwidth(2); wf.setframerate(fs); wf.writeframes(s.tobytes())

def rosa(n, rng, fs, bajo=30.0):
    w = rng.standard_normal((n, 2)); f = np.fft.rfftfreq(n, 1 / fs); f[0] = 1
    for c in range(2):
        X = np.fft.rfft(w[:, c]); X /= np.sqrt(f); X[f < bajo] = 0; w[:, c] = np.fft.irfft(X, n)
    return w / np.max(np.abs(w))

def env_ataque(n, fs, inicios, dur, ataque=0.005, caida=0.25):
    e = np.zeros(n)
    for t0 in inicios:
        i0 = int(t0 * fs); i1 = min(n, i0 + int(dur * fs))
        if i0 >= n: continue
        t = np.arange(i1 - i0) / fs
        e[i0:i1] = np.maximum(e[i0:i1], np.minimum(1.0, t / ataque) * np.exp(-t / caida))
    return e

def banda(seg, fs, semilla, metales=1.0, tuba=1.0):
    rng = np.random.default_rng(semilla)
    n = int(fs * seg); t = np.arange(n) / fs
    x = np.zeros((n, 2))
    # tuba: una nota cada 0,5 s (40-120 Hz), con sus armonicos 2, 3 y 4
    notas = rng.choice([41.2, 46.2, 49.0, 55.0, 61.7, 65.4, 73.4, 82.4, 98.0, 110.0], size=int(seg / 0.5) + 2)
    fase = 0.0; tb = np.zeros(n)
    for k in range(len(notas)):
        i0 = int(k * 0.5 * fs); i1 = min(n, int((k + 1) * 0.5 * fs))
        if i0 >= n: break
        tt = np.arange(i1 - i0) / fs; f0 = notas[k]
        env = np.minimum(1.0, tt / 0.02) * np.exp(-tt / 0.6)
        tb[i0:i1] = env * (np.sin(2 * np.pi * f0 * tt) + 0.5 * np.sin(2 * np.pi * 2 * f0 * tt) + 0.3 * np.sin(2 * np.pi * 3 * f0 * tt) + 0.15 * np.sin(2 * np.pi * 4 * f0 * tt))
    x += tuba * 0.55 * tb[:, None]
    # metales: acordes con ataque duro cada 1 o 2 tiempos
    inicios = np.cumsum(rng.choice([0.5, 1.0], size=int(seg) + 2)); inicios = inicios[inicios < seg]
    e = env_ataque(n, fs, inicios, 0.9, 0.004, 0.35)
    acorde = sum(np.sin(2 * np.pi * fr * t + rng.uniform(0, 6.28)) * a for fr, a in ((233.1, 0.3), (293.7, 0.3), (349.2, 0.3), (466.2, 0.25), (698.5, 0.2), (932.3, 0.15), (1397, 0.1), (1865, 0.07), (2794, 0.05)))
    x += metales * 0.45 * (e * acorde)[:, None]
    # tarola
    golpes = np.arange(0.25, seg, 0.5)
    et = env_ataque(n, fs, golpes, 0.15, 0.001, 0.04)
    x += 0.3 * (et[:, None] * rosa(n, rng, fs, 150))
    # el colchon
    x += 0.08 * rosa(n, rng, fs)
    x[:, 1] = 0.9 * x[:, 1] + 0.1 * np.roll(x[:, 0], 37)
    return x / np.max(np.abs(x)) * 0.98

fs = 44100
guarda("tuba.wav", banda(150, fs, 1), fs)
guarda("metales.wav", banda(120, fs, 2, metales=2.5, tuba=0.3), fs)
guarda("t48.wav", banda(100, 48000, 3), 48000)
guarda("t22.wav", banda(100, 22050, 4), 22050)

def suave(seg, semilla, nivel=0.06):
    rng = np.random.default_rng(semilla)
    n = int(fs * seg); t = np.arange(n) / fs
    x = 0.7 * rosa(n, rng, fs) + (0.3 * np.sin(2 * np.pi * 110 * t) + 0.2 * np.sin(2 * np.pi * 440 * t))[:, None]
    return x / np.max(np.abs(x)) * nivel

def golpe(x, t0, alto=0.97):
    i0 = int(t0 * fs); n = int(0.03 * fs)
    tt = np.arange(n) / fs
    g = alto * np.exp(-tt / 0.008) * np.sin(2 * np.pi * 900 * tt + 0.7)
    x[i0:i0 + n] += g[:, None]
    return x

x = suave(200, 5); x = golpe(x, 197.0); guarda("pico_final.wav", x, fs)
x = suave(200, 6); x = golpe(x, 100.0); x = golpe(x, 3.0, 0.8); guarda("pico_medio.wav", x, fs)

x = suave(90, 7, 0.08); t = np.arange(len(x)) / fs
for k in range(10):
    i0 = int((5 + 8 * k) * fs); m = int(0.4 * fs)
    s = 0.6 * np.sin(2 * np.pi * (fs / 4) * np.arange(m) / fs + np.pi / 4)
    x[i0:i0 + m] += s[:, None]
guarda("entre.wav", x, fs)

x = banda(120, fs, 8) * 3.0; x = np.clip(x, -0.999, 0.999); guarda("recortada.wav", x, fs)
x = banda(150, fs, 9); x[: 30 * fs] *= 10 ** (-33 / 20); guarda("intro.wav", x, fs)
guarda("larga.wav", banda(420, fs, 10), fs)
x = banda(40, fs, 11, metales=2.0) * 0.9; x[:, 0] += 0.012; guarda("continua.wav", x, fs)
