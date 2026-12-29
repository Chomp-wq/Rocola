# Una imagen NTFS de mentira, lo justo para RocolaOsMft: la ficha 0 con su $DATA (16 KB de 160) y, con «lista», la lista de atributos que manda a la ficha 1,
# donde estan los otros 144 KB.  mft.py SALIDA [lista]
import struct, sys
CL, RS = 4096, 1024
def pares(tiras):   # [(racimos, racimo)] -> pares de NTFS (desde cero)
    r, antes = b'', 0
    for n, l in tiras:
        d = l - antes; antes = l
        r += bytes([0x41]) + bytes([n]) + struct.pack('<i', d)
    return r + b'\0'
def atributo(tipo, vcn, mide, tiras):
    p = pares(tiras); largo = (0x40 + len(p) + 7) & ~7
    a = bytearray(largo)
    struct.pack_into('<II', a, 0, tipo, largo); a[8] = 1
    struct.pack_into('<Q', a, 0x10, vcn); struct.pack_into('<H', a, 0x20, 0x40); struct.pack_into('<QQQ', a, 0x28, mide, mide, mide)
    a[0x40:0x40 + len(p)] = p
    return bytes(a)
def lista(entradas):   # [(tipo, vcn, ficha)] -> atributo 0x20 residente
    d = b''.join(struct.pack('<IHBBQQH6x', t, 0x20, 0, 0x1a, v, f, 0) for t, v, f in entradas)
    largo = (0x18 + len(d) + 7) & ~7
    a = bytearray(largo)
    struct.pack_into('<II', a, 0, 0x20, largo); struct.pack_into('<IH', a, 0x10, len(d), 0x18); a[0x18:0x18 + len(d)] = d
    return bytes(a)
def ficha(atributos):
    r = bytearray(RS); r[0:4] = b'FILE'
    struct.pack_into('<HH', r, 4, 0x30, 3); struct.pack_into('<H', r, 20, 0x38)
    o = 0x38
    for a in atributos: r[o:o + len(a)] = a; o += len(a)
    struct.pack_into('<I', r, o, 0xffffffff)
    usa = b'\x07\x00'; r[0x30:0x32] = usa
    for i in (1, 2): r[0x30 + 2 * i:0x32 + 2 * i] = r[i * 512 - 2:i * 512]; r[i * 512 - 2:i * 512] = usa
    return bytes(r)
img = bytearray(64 * CL)
img[3:11] = b'NTFS    '; struct.pack_into('<HB', img, 11, 512, 8); struct.pack_into('<Q', img, 0x30, 4); img[0x40] = 256 - 10
con = len(sys.argv) > 2
primero = [atributo(0x80, 0, 160 * 1024, [(4, 4)])]
if con: primero = [lista([(0x10, 0, 0), (0x80, 0, 0), (0x80, 4, 1)])] + primero
img[4 * CL:4 * CL + RS] = ficha(primero)
img[4 * CL + RS:4 * CL + 2 * RS] = ficha([atributo(0x80, 4, 0, [(20, 10), (16, 40)])])
open(sys.argv[1], 'wb').write(img)
