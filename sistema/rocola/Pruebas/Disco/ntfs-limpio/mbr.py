#!/usr/bin/env python3
# mbr.py DISCO.img : tabla msdos con una particion NTFS (tipo 7) desde el sector 2048 hasta el final
import sys, struct, os
p = sys.argv[1]; n = os.path.getsize(p) // 512
b = bytearray(512)
start = 2048; cnt = n - start
b[446:462] = struct.pack('<B3sB3sII', 0x80, b'\xfe\xff\xff', 7, b'\xfe\xff\xff', start, cnt)
b[510:512] = b'\x55\xaa'
with open(p, 'r+b') as f: f.write(b)
