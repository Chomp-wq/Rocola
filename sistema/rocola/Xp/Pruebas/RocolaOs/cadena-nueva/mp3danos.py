#!/usr/bin/env python3
# mp3danos.py WAV CARPETA: los MP3 INVENTADOS de la prueba de «El MP3 al maximo» (mp3.sh; CADENA_NUEVA_A.md). Con LAME por ctypes (libmp3lame:
# el CRC de cada cuadro, el enfasis, el modo de estereo y la etiqueta LAME con su ReplayGain, como exp/util.py de la investigacion) y ffmpeg
# (shine, MPEG-2 y 2.5). Desde el WAV de la «musica» media de senales.py (30 s). Nada de musica de verdad.
#   limpio.mp3 limpio_crc.mp3                 LAME 128 (joint), sin y con CRC
#   danado_{lateral,ganancia,cuadro,datos}    el limpio con tres cuadros rotos (a 5, 10 y 15 s) como exp/e1: la informacion lateral revuelta, la
#                                             ganancia global al tope, el cuadro entero basura y 24 bytes de datos revueltos
#   crc_lateral.mp3                           el de CRC con la lateral revuelta (el CRC lo dice)
#   cortada.mp3                               el limpio cortado a media cuadro a los 20 s (una descarga a medias)
#   enfasis.mp3                               LAME 192 con la bandera de enfasis 50/15 us (la musica preenfatizada: los agudos subidos como un disco de los 80)
#   mono.mp3                                  mono «de verdad» pasado a estereo (exp/e3b: el mismo centro y un soplido distinto a -60 dB), LAME 128 estereo simple
#   sub.mp3                                   la musica con un retumbe de 8 Hz (un vinilo con el plato descentrado)
#   rg2.mp3                                   el limpio con un TXXX REPLAYGAIN_TRACK_GAIN/PEAK en una ID3v2.3 (con la sonoridad de verdad del MP3)
#   etiquetas.mp3                             el limpio con OTRA etiqueta ID3v2 (titulo y una «portada» de 40 KB) y una ID3v1: el mismo contenido
#   l320.mp3 falso320.mp3                     LAME 320 de la musica; LAME 320 del limpio decodificado (un 128 inflado)
#   shine128.mp3 falso320s.mp3                shine 128; LAME 320 del shine decodificado
#   vbr.mp3 lavf.mp3 mpeg2.mp3 mpeg25.mp3     sanos: LAME V2; ffmpeg; MPEG-2 22 kHz 64 kbps; MPEG-2.5 11 kHz 32 kbps
#   mpeg2_danado.mp3                          el de MPEG-2 con la lateral de tres cuadros revuelta
#   palmadas.mp3                              palmadas sueltas sobre casi silencio (exp/e1c: lo peor para un detector de estallidos)
#   corto_*.mp3                               de 14 s para la escena: limpio, danado (ganancia), mono, el mismo limpio con otras etiquetas
import sys, os, ctypes, struct, subprocess, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))   # (filtro.py: mp3.sh la corre con «python3 -I», sin esta carpeta)

wav, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
FS = 44100


def lee_wav(p):
    with wave.open(p, 'rb') as w:
        n, ch, fs = w.getnframes(), w.getnchannels(), w.getframerate()
        d = w.readframes(n)
    return np.frombuffer(d, dtype=np.int16).astype(np.float32).reshape(-1, ch) / 32768.0, fs


def escribe_wav(p, x, fs=FS):
    y = np.clip(np.round(x * 32767), -32768, 32767).astype('<i2')
    with wave.open(p, 'wb') as w:
        w.setnchannels(y.shape[1]); w.setsampwidth(2); w.setframerate(fs); w.writeframes(y.tobytes())


_lame = ctypes.CDLL('libmp3lame.so.0')
_lame.lame_init.restype = ctypes.c_void_p
for f in ['lame_set_in_samplerate', 'lame_set_num_channels', 'lame_set_brate', 'lame_set_mode', 'lame_set_quality', 'lame_set_error_protection',
          'lame_set_VBR', 'lame_set_bWriteVbrTag', 'lame_init_params', 'lame_close', 'lame_set_findReplayGain', 'lame_set_emphasis']:
    getattr(_lame, f).argtypes = [ctypes.c_void_p] + ([ctypes.c_int] if f not in ('lame_init_params', 'lame_close') else [])
_lame.lame_set_VBR_quality.argtypes = [ctypes.c_void_p, ctypes.c_float]
_lame.lame_encode_buffer_interleaved_ieee_float.argtypes = [ctypes.c_void_p, ctypes.POINTER(ctypes.c_float), ctypes.c_int, ctypes.c_char_p, ctypes.c_int]
_lame.lame_encode_flush.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_int]
_lame.lame_get_lametag_frame.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_size_t]
_lame.lame_get_lametag_frame.restype = ctypes.c_size_t


def lame(x, kbps=128, modo='joint', crc=False, vbr=None, enfasis=0):
    g = _lame.lame_init()
    _lame.lame_set_in_samplerate(g, FS); _lame.lame_set_num_channels(g, 2)
    _lame.lame_set_mode(g, {'stereo': 0, 'joint': 1}[modo]); _lame.lame_set_quality(g, 2)
    _lame.lame_set_error_protection(g, 1 if crc else 0); _lame.lame_set_bWriteVbrTag(g, 1); _lame.lame_set_findReplayGain(g, 1)
    _lame.lame_set_emphasis(g, enfasis)
    if vbr is None: _lame.lame_set_VBR(g, 0); _lame.lame_set_brate(g, kbps)
    else: _lame.lame_set_VBR(g, 4); _lame.lame_set_VBR_quality(g, float(vbr))
    assert _lame.lame_init_params(g) == 0
    o = bytearray(); buf = ctypes.create_string_buffer(1 << 20)
    xx = np.ascontiguousarray(x, dtype=np.float32)
    for i in range(0, len(xx), 9216):
        seg = np.ascontiguousarray(xx[i:i + 9216])
        r = _lame.lame_encode_buffer_interleaved_ieee_float(g, seg.ctypes.data_as(ctypes.POINTER(ctypes.c_float)), len(seg), buf, len(buf))
        assert r >= 0; o += buf.raw[:r]
    r = _lame.lame_encode_flush(g, buf, len(buf)); o += buf.raw[:r]
    tag = ctypes.create_string_buffer(8192); k = _lame.lame_get_lametag_frame(g, tag, len(tag))
    if k > 0: o[0:k] = tag.raw[:k]
    _lame.lame_close(g)
    return bytes(o)


def ff(args):
    subprocess.run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y'] + args, check=True)


def ffdec(p):
    r = subprocess.run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-i', p, '-f', 'f32le', '-ac', '2', '-'], stdout=subprocess.PIPE, check=True)
    return np.frombuffer(r.stdout, dtype=np.float32).reshape(-1, 2).copy()


BR1 = [0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320]
BR2 = [0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160]
SR = {3: [44100, 48000, 32000], 2: [22050, 24000, 16000], 0: [11025, 12000, 8000]}


def cuadros(b):
    i = 0
    if b[:3] == b'ID3':
        i = 10 + ((b[6] & 0x7F) << 21 | (b[7] & 0x7F) << 14 | (b[8] & 0x7F) << 7 | (b[9] & 0x7F))
    res = []
    while i + 4 <= len(b):
        if b[i] == 0xFF and (b[i + 1] & 0xE0) == 0xE0:
            ver = (b[i + 1] >> 3) & 3; capa = (b[i + 1] >> 1) & 3; crc = (b[i + 1] & 1) == 0
            bri = b[i + 2] >> 4; sri = (b[i + 2] >> 2) & 3; pad = (b[i + 2] >> 1) & 1; modo = b[i + 3] >> 6
            if ver != 1 and capa == 1 and 0 < bri < 15 and sri < 3:
                fs = SR[ver][sri]; kb = (BR1 if ver == 3 else BR2)[bri]
                L = (144000 * kb // fs + pad) if ver == 3 else (72000 * kb // fs + pad)
                res.append((i, L, dict(ver=ver, crc=crc, modo=modo, fs=fs)))
                i += L; continue
        i += 1
    return res


def side_len(h): return (32 if h['modo'] != 3 else 17) if h['ver'] == 3 else (17 if h['modo'] != 3 else 9)


def dana(b, tipo, semilla=7, donde=(5.0, 10.0, 15.0)):
    rng = np.random.default_rng(semilla)
    b = bytearray(b); cs = cuadros(bytes(b))
    spf = 1152 if cs[1][2]['ver'] == 3 else 576; fs = cs[1][2]['fs']
    for t in donde:
        k = int(t * fs / spf) + 1
        i, L, h = cs[k]
        s = side_len(h); ini = i + 4 + (2 if h['crc'] else 0)
        if tipo == 'datos':
            p = ini + s + 30; b[p:p + 24] = rng.integers(0, 256, 24, dtype=np.uint8).tobytes()
        elif tipo == 'lateral':
            for q in rng.choice(np.arange(2, s), 3, replace=False): b[ini + q] ^= int(rng.integers(1, 256))
        elif tipo == 'ganancia':
            bit = 41 if h['ver'] == 3 else 8 + 2 + 21   # (MPEG-1: tras main_data_begin 9, privados 3, scfsi 8, part2_3 12, big_values 9)
            for j in range(8):
                pos = ini * 8 + bit + j; b[pos >> 3] |= (0x80 >> (pos & 7))
        elif tipo == 'cuadro':
            b[i + 4:i + L] = rng.integers(0, 256, L - 4, dtype=np.uint8).tobytes()
    return bytes(b)


def id3v23(marcos):
    cuerpo = b''.join(marcos)
    n = len(cuerpo)
    return b'ID3\x03\x00\x00' + bytes([(n >> 21) & 0x7f, (n >> 14) & 0x7f, (n >> 7) & 0x7f, n & 0x7f]) + cuerpo


def marco(id_, datos): return id_.encode() + struct.pack('>I', len(datos)) + b'\x00\x00' + datos


def txxx(desc, val): return marco('TXXX', b'\x00' + desc.encode('latin-1') + b'\x00' + val.encode('latin-1'))


def kfiltro(fs):
    f0 = 1681.974450955533; G = 3.999843853973347; Q = 0.7071752369554196
    K = np.tan(np.pi * f0 / fs); Vh = 10 ** (G / 20); Vb = Vh ** 0.4996667741545416; a0 = 1 + K / Q + K * K
    b1 = [(Vh + Vb * K / Q + K * K) / a0, 2 * (K * K - Vh) / a0, (Vh - Vb * K / Q + K * K) / a0]; a1 = [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
    f0 = 38.13547087602444; Q = 0.5003270373238773; K = np.tan(np.pi * f0 / fs)
    return b1, a1, [1, -2, 1], [1, 2 * (K * K - 1) / (1 + K / Q + K * K), (1 - K / Q + K * K) / (1 + K / Q + K * K)]


def lufs(x, fs=FS):
    import filtro as signal
    b1, a1, b2, a2 = kfiltro(fs)
    y = signal.lfilter(b2, a2, signal.lfilter(b1, a1, x, axis=0), axis=0)
    e = (y ** 2).sum(axis=1); h = fs // 10; nb = len(e) // h
    sub = e[:nb * h].reshape(nb, h).mean(axis=1)
    bl = np.array([sub[k - 3:k + 1].mean() for k in range(3, nb)])
    L = lambda p: -0.691 + 10 * np.log10(p)
    g = bl[L(np.maximum(bl, 1e-30)) > -70]; rel = L(g.mean()) - 10
    return L(g[L(g) > rel].mean())


x, fs = lee_wav(wav)
assert fs == FS and x.shape[1] == 2
x = x * 0.8
open(out + '/limpio.mp3', 'wb').write(limpio := lame(x, 128))
open(out + '/limpio_crc.mp3', 'wb').write(limpio_crc := lame(x, 128, crc=True))
for t in ('lateral', 'ganancia', 'cuadro', 'datos'):
    open(out + '/danado_%s.mp3' % t, 'wb').write(dana(limpio, t))
open(out + '/crc_lateral.mp3', 'wb').write(dana(limpio_crc, 'lateral'))
cs = cuadros(limpio); k = int(20.0 * FS / 1152) + 1
open(out + '/cortada.mp3', 'wb').write(limpio[:cs[k][0] + cs[k][1] // 2])
# el enfasis: la musica PREENFATIZADA (los agudos subidos con el filtro inverso de 50/15 us, como en el disco) y la bandera puesta
import filtro as signal
t1, t2 = 50e-6, 15e-6
bz, az = signal.bilinear([t1, 1], [t2, 1], FS)
pre = signal.lfilter(bz, az, x, axis=0); pre = pre / np.max(np.abs(pre)) * 0.8
escribe_wav(out + '/enfasis_fuente.wav', x)
open(out + '/enfasis.mp3', 'wb').write(lame(pre, 192, enfasis=1))
open(out + '/sin_enfasis.mp3', 'wb').write(lame(pre, 192, enfasis=0))
rng = np.random.default_rng(3)
m = x.mean(axis=1)
h = rng.standard_normal((len(m), 2)) * np.sqrt(np.mean(m ** 2)) * 10 ** (-60 / 20)
mono = np.stack([m, m], axis=1) + h
open(out + '/mono.mp3', 'wb').write(lame(mono, 128, modo='stereo'))
tt = np.arange(len(x)) / FS
sub = x * 0.6 + (0.25 * np.sin(2 * np.pi * 8 * tt))[:, None]
open(out + '/sub.mp3', 'wb').write(lame(sub, 192))
# el ReplayGain 2 de verdad del limpio (su sonoridad decodificada) en un TXXX
dec = ffdec(out + '/limpio.mp3')
L = lufs(dec); pk = float(np.max(np.abs(dec)))
open(out + '/rg2.mp3', 'wb').write(id3v23([txxx('REPLAYGAIN_TRACK_GAIN', '%+.2f dB' % (-18.0 - L)), txxx('REPLAYGAIN_TRACK_PEAK', '%.6f' % pk)]) + limpio)
portada = marco('APIC', b'\x00image/jpeg\x00\x03\x00' + bytes(rng.integers(0, 256, 40000, dtype=np.uint8)))
v1 = b'TAG' + b'Otro titulo'.ljust(30, b'\x00') + b'Otro'.ljust(30, b'\x00') + b''.ljust(30, b'\x00') + b'1999' + b''.ljust(30, b'\x00') + b'\x0c'
open(out + '/etiquetas.mp3', 'wb').write(id3v23([marco('TIT2', b'\x00Otro titulo'), portada]) + limpio + v1)
open(out + '/l320.mp3', 'wb').write(lame(x, 320))
open(out + '/falso320.mp3', 'wb').write(lame(dec, 320))
escribe_wav(out + '/_x.wav', x)
ff(['-i', out + '/_x.wav', '-c:a', 'libshine', '-b:a', '128k', out + '/shine128.mp3'])
open(out + '/falso320s.mp3', 'wb').write(lame(ffdec(out + '/shine128.mp3'), 320))
open(out + '/vbr.mp3', 'wb').write(lame(x, vbr=2))
ff(['-i', out + '/_x.wav', '-c:a', 'libmp3lame', '-b:a', '160k', out + '/lavf.mp3'])
ff(['-i', out + '/_x.wav', '-ar', '22050', '-c:a', 'libmp3lame', '-b:a', '64k', out + '/mpeg2.mp3'])
ff(['-i', out + '/_x.wav', '-ar', '11025', '-c:a', 'libmp3lame', '-b:a', '32k', out + '/mpeg25.mp3'])
open(out + '/mpeg2_danado.mp3', 'wb').write(dana(open(out + '/mpeg2.mp3', 'rb').read(), 'lateral'))
# palmadas sobre casi silencio (exp/e1c)
n = FS * 10; z = np.zeros((n, 2)); r2 = np.random.default_rng(5)
for k0 in range(FS // 2, n, FS):
    z[k0:k0 + 2000] += (r2.standard_normal((2000, 2)) * np.exp(-np.arange(2000) / 300)[:, None]) * 0.5
z += r2.standard_normal(z.shape) * 0.002
open(out + '/palmadas.mp3', 'wb').write(lame(z.astype(np.float32), 128))
# los de la escena (14 s)
c = x[:14 * FS]
open(out + '/corto_limpio.mp3', 'wb').write(cl := lame(c, 128))
open(out + '/corto_danado.mp3', 'wb').write(dana(cl, 'ganancia', donde=(4.0, 7.0, 10.0)))
open(out + '/corto_mono.mp3', 'wb').write(lame(mono[:14 * FS], 128, modo='stereo'))
open(out + '/corto_etiquetas.mp3', 'wb').write(id3v23([marco('TIT2', b'\x00Otra'), portada]) + cl + v1)
# (fase 2 del borrado de la cadena vieja) el mapa de silencios: 3 s mudos, 10 s de musica, 7 s mudos, 10 s y 4 s mudos (34 s)
zs = lambda s_: np.zeros((int(s_ * FS), 2))
sil = np.concatenate([zs(3), x[:10 * FS], zs(7), x[10 * FS:20 * FS], zs(4)])
open(out + '/silencios.mp3', 'wb').write(lame(sil.astype(np.float32), 128))
# el zumbido de 60 Hz (y su 2.o armonico) en toda la cancion, que se oye en las partes calladas: 5 s fuertes y 5 s a -46 dB, cuatro veces
env = np.repeat(np.tile([1.0, 0.005], 4), 5 * FS)[:len(x)]
n2 = min(len(env), len(x)); tz = np.arange(n2) / FS
zum = x[:n2] * env[:n2, None] * 0.9 + (0.004 * np.sin(2 * np.pi * 60 * tz) + 0.002 * np.sin(2 * np.pi * 120 * tz))[:, None]
open(out + '/zumbido.mp3', 'wb').write(lame(zum.astype(np.float32), 192))
os.remove(out + '/_x.wav')
print('MP3DANOS listos en', out, 'limpio_lufs=%.2f' % L)
