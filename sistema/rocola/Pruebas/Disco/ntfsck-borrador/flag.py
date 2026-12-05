#!/usr/bin/env python3
# flag.py IMG(particion): bandera de sucio de $Volume (MFT y MFTMirr)
import sys,struct
f=open(sys.argv[1],'rb');b=f.read(512);bps=struct.unpack_from('<H',b,11)[0];spc=b[13];cl=bps*spc
m=struct.unpack_from('<q',b,0x30)[0];mm=struct.unpack_from('<q',b,0x38)[0];c=struct.unpack_from('<b',b,0x40)[0];rec=c*cl if c>0 else 1<<-c
def fl(off):
    f.seek(off);r=f.read(rec);a=struct.unpack_from('<H',r,0x14)[0]
    while True:
        t,l=struct.unpack_from('<II',r,a)
        if t==0x70:
            vo=struct.unpack_from('<H',r,a+0x14)[0];return struct.unpack_from('<H',r,a+vo+10)[0]
        if t==0xFFFFFFFF: return None
        a+=l
print('flags MFT=%s MFTMirr=%s'%(hex(fl(m*cl+3*rec)),hex(fl(mm*cl+3*rec))))
