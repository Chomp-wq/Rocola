#!/usr/bin/env python3
# pone la bandera VOLUME_IS_DIRTY (0x0001) en $Volume de una imagen NTFS
import sys, struct
f = open(sys.argv[1], 'r+b')
b = f.read(512)
bps = struct.unpack_from('<H', b, 11)[0]; spc = b[13]
mft_lcn = struct.unpack_from('<q', b, 0x30)[0]
c = struct.unpack_from('<b', b, 0x40)[0]
rec = (c if c > 0 else 1 << -c) if c > 0 else (1 << -c)
if c > 0: rec = c * bps * spc
off = mft_lcn * bps * spc + 3 * rec
f.seek(off); r = bytearray(f.read(rec))
assert r[:4] == b'FILE'
a = struct.unpack_from('<H', r, 0x14)[0]
while True:
    t, l = struct.unpack_from('<II', r, a)
    if t == 0x70:
        vo = struct.unpack_from('<H', r, a + 0x14)[0]
        p = a + vo + 10
        fl = struct.unpack_from('<H', r, p)[0]
        struct.pack_into('<H', r, p, fl | 1)
        print('flags', hex(fl), '->', hex(fl | 1))
        break
    if t == 0xFFFFFFFF: raise SystemExit('sin $VOLUME_INFORMATION')
    a += l
f.seek(off); f.write(r); f.close()
