#!/usr/bin/env python3
# etiqueta.py ARCHIVO.mp3 [...]: les pone a MP3 de prueba una etiqueta ID3v2.3 nueva (la que tengan se quita) con TIT2, TPE1, TALB, TRCK y una letra
# INVENTADA en USLT (UTF-16 con BOM, como la escriben los programas de etiquetas), tomando el titulo, el artista y el disco de las carpetas y del
# nombre («.../ARTISTA/Disco N/0T Cancion T.mp3»): solo para las pruebas (la rocola lee la letra de la USLT cuando LRCLIB no la tiene).
import struct, sys, os
LETRA = "Cuando suena la musica\nlas luces empiezan a bailar\nsobre la raya del horizonte\ny nadie quiere regresar\nOtra vez la misma cancion\nque se canta sin pensar\nlas luces siguen su camino\ny el cielo no deja de brillar"


def marco(i, d):
    return i.encode() + struct.pack(">I", len(d)) + b"\0\0" + d


def texto(s):
    return b"\x01\xff\xfe" + s.encode("utf-16-le") + b"\0\0"


for p in sys.argv[1:]:
    b = open(p, "rb").read()
    if b[:3] == b"ID3":
        n = ((b[6] & 0x7f) << 21) | ((b[7] & 0x7f) << 14) | ((b[8] & 0x7f) << 7) | (b[9] & 0x7f)
        b = b[10 + n:]
    d = os.path.dirname(p)
    disco = os.path.basename(d)
    art = os.path.basename(os.path.dirname(d))
    pista = os.path.basename(p)[1]
    fr = marco("TIT2", texto("Cancion %s de %s" % (pista, art))) + marco("TPE1", texto(art)) + marco("TALB", texto(disco)) + marco("TRCK", texto(pista))
    fr += marco("USLT", b"\x01spa\xff\xfe\0\0\xff\xfe" + LETRA.encode("utf-16-le"))
    n = len(fr)
    cab = b"ID3\x03\x00\x00" + bytes([(n >> 21) & 0x7f, (n >> 14) & 0x7f, (n >> 7) & 0x7f, n & 0x7f])
    open(p, "wb").write(cab + fr + b)
