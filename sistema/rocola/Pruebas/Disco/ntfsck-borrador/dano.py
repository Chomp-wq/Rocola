#!/usr/bin/env python3
# dano.py IMG CASO [args]: daña una imagen NTFS (particion) a proposito
import sys,struct,subprocess,re
img=sys.argv[1];caso=sys.argv[2]
f=open(img,'r+b');b=f.read(512);bps=struct.unpack_from('<H',b,11)[0];spc=b[13];cl=bps*spc
mft=struct.unpack_from('<q',b,0x30)[0];c=struct.unpack_from('<b',b,0x40)[0];rec=c*cl if c>0 else 1<<-c
def lee(n):
    f.seek(mft*cl+n*rec);r=bytearray(f.read(rec));uo,un=struct.unpack_from('<HH',r,4)
    for i in range(1,un): r[i*512-2:i*512]=r[uo+2*i:uo+2*i+2]
    return r
def escribe(n,r):
    uo,un=struct.unpack_from('<HH',r,4);usn=r[uo:uo+2];r=bytearray(r)
    for i in range(1,un):
        r[uo+2*i:uo+2*i+2]=r[i*512-2:i*512];r[i*512-2:i*512]=usn
    f.seek(mft*cl+n*rec);f.write(r)
def attrs(r):
    a=struct.unpack_from('<H',r,0x14)[0]
    while True:
        t,l=struct.unpack_from('<II',r,a)
        if t==0xFFFFFFFF:return
        yield a,t,l
        a+=l
def runs(r,a):
    ro=struct.unpack_from('<H',r,a+0x20)[0];p=a+ro;lcn=0;out=[]
    while r[p]:
        h=r[p];ln=h&15;of=h>>4;p+=1
        n=int.from_bytes(r[p:p+ln],'little');p+=ln
        if of==0: out.append((None,n))
        else:
            d=int.from_bytes(r[p:p+of],'little',signed=True);p+=of;lcn+=d;out.append((lcn,n))
    return out
def dataruns(n):
    r=lee(n)
    for a,t,l in attrs(r):
        if t==0x80 and r[a+8]==1 and r[a+9]==0: return runs(r,a)
def inodo(ruta):
    out=subprocess.run(['ntfsinfo','-F',ruta,img],capture_output=True,text=True).stdout
    return int(re.search(r'Dumping Inode (\d+)',out).group(1))
if caso=='bitmap':      # los clusteres de un archivo quedan "libres" en $Bitmap
    n=inodo(sys.argv[3]);rs=dataruns(n);print('inodo',n,'runs',rs)
    bm=dataruns(6);bmoff=bm[0][0]*cl
    for lcn,ln in rs:
        for k in range(lcn,lcn+ln):
            f.seek(bmoff+k//8);v=f.read(1)[0];f.seek(bmoff+k//8);f.write(bytes([v&~(1<<(k%8))]))
elif caso=='fuga':      # clusteres libres marcados como usados
    bm=dataruns(6);bmoff=bm[0][0]*cl;tot=struct.unpack_from('<q',b,0x28)[0]//spc
    f.seek(bmoff+(tot-1000)//8);f.write(b'\xff'*40);print('marcados 320 clusteres libres como usados')
elif caso=='usa':       # arreglo de secuencia roto en el registro de un archivo
    n=inodo(sys.argv[3]);f.seek(mft*cl+n*rec+510);f.write(b'\x55\xaa');print('inodo',n,'USA roto')
elif caso=='libre':     # registro del archivo marcado como no usado, pero la carpeta lo sigue nombrando
    n=inodo(sys.argv[3]);f.seek(mft*cl+n*rec+0x16);v=struct.unpack('<H',f.read(2))[0];f.seek(mft*cl+n*rec+0x16);f.write(struct.pack('<H',v&~1));print('inodo',n,'flags',v,'->',v&~1)
elif caso=='libre-bm': # igual pero ademas $MFT bitmap lo marca libre
    n=inodo(sys.argv[3]);f.seek(mft*cl+n*rec+0x16);v=struct.unpack('<H',f.read(2))[0];f.seek(mft*cl+n*rec+0x16);f.write(struct.pack('<H',v&~1))
    r=lee(0)
    for a,t,l in attrs(r):
        if t==0xB0:
            rr=runs(r,a);f.seek(rr[0][0]*cl+n//8);x=f.read(1)[0];f.seek(rr[0][0]*cl+n//8);f.write(bytes([x&~(1<<(n%8))]));print('inodo',n,'libre en MFT bitmap')
elif caso=='dir':       # destruye la firma INDX del bloque de indice de una carpeta grande
    n=inodo(sys.argv[3]);r=lee(n)
    for a,t,l in attrs(r):
        if t==0xA0:
            rr=runs(r,a);print('INDX en lcn',rr[0]);f.seek(rr[0][0]*cl);print(f.read(4));f.seek(rr[0][0]*cl);f.write(b'XXXX')
elif caso=='mftmirr':
    pass
f.close()
