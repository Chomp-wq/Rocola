#!/usr/bin/env python3
# sucio.py IMG [solo-mft] : pone sucio en $Volume del MFT y tambien del MFTMirr
import sys,struct
f=open(sys.argv[1],'r+b');b=f.read(512);bps=struct.unpack_from('<H',b,11)[0];spc=b[13];cl=bps*spc
m=struct.unpack_from('<q',b,0x30)[0];mm=struct.unpack_from('<q',b,0x38)[0];c=struct.unpack_from('<b',b,0x40)[0];rec=c*cl if c>0 else 1<<-c
offs=[m*cl+3*rec]+([] if len(sys.argv)>2 else [mm*cl+3*rec])
for off in offs:
    f.seek(off);r=bytearray(f.read(rec));a=struct.unpack_from('<H',r,0x14)[0]
    while True:
        t,l=struct.unpack_from('<II',r,a)
        if t==0x70:
            vo=struct.unpack_from('<H',r,a+0x14)[0];p=a+vo+10;struct.pack_into('<H',r,p,struct.unpack_from('<H',r,p)[0]|1);break
        a+=l
    f.seek(off);f.write(r)
