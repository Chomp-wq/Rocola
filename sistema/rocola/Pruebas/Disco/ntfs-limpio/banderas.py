#!/usr/bin/env python3
# banderas.py DISCO.img : lee (sin escribir) la bandera de sucio de $Volume de la particion NTFS (desde el sector 2048), aplicando el arreglo de secuencia
import sys, struct
f = open(sys.argv[1], 'rb'); base = 2048 * 512
f.seek(base); b = f.read(512)
bps = struct.unpack_from('<H', b, 11)[0]; spc = b[13]; clus = bps * spc
mft_lcn = struct.unpack_from('<q', b, 0x30)[0]
c = struct.unpack_from('<b', b, 0x40)[0]; rec = c * clus if c > 0 else 1 << -c
def lee(n):
    f.seek(base + mft_lcn * clus + n * rec); r = bytearray(f.read(rec))
    if r[:4] != b'FILE': return None, 'sin FILE'
    uo, un = struct.unpack_from('<HH', r, 4); usn = r[uo:uo+2]; ok = True
    for i in range(1, un):
        e = i * 512 - 2
        if r[e:e+2] != usn: ok = False
        r[e:e+2] = r[uo + 2*i: uo + 2*i + 2]
    return r, 'arreglo de secuencia ' + ('bien' if ok else 'ROTO (registro a medias)')
r, est = lee(3)
a = struct.unpack_from('<H', r, 0x14)[0]
while True:
    t, l = struct.unpack_from('<II', r, a)
    if t == 0x70:
        vo = struct.unpack_from('<H', r, a + 0x14)[0]; fl = struct.unpack_from('<H', r, a + vo + 10)[0]
        print('$Volume flags=%#06x %s; %s' % (fl, 'SUCIO (Windows XP lo revisaria)' if fl & 1 else 'limpio', est)); break
    if t == 0xFFFFFFFF: print('sin VOLUME_INFORMATION'); break
    a += l
# los registros del MFT (0 a 255): ¿alguno quedo a medias (arreglo de secuencia roto)?
rotos = []
for n in range(256):
    r, est = lee(n)
    if r is not None and 'ROTO' in est: rotos.append(n)
print('registros del MFT 0-255 a medias:', rotos if rotos else 'ninguno')
