#!/usr/bin/env python3
"""hojas.py ADORNOS [CLAVE ...]   (python con PIL y numpy)
Arma la hoja de cada fecha para la rocola. ADORNOS es la carpeta de la maqueta: pag/a/CLAVE.json (rectangulos y puntos de luz) y sal/CLAVE/*.png (las
imagenes originales, sin perdida). De ahi sale:
  RocolaOs/Recursos/fechas/CLAVE.webp   las mismas imagenes mas el brillo redondo, la sombra de contacto y dos puntos blancos (para hilos y rayitas)
  RocolaOs/Recursos/fechas/fechas.txt   los datos de las 22: rectangulos, tamanos completos, mallas recortadas, puntos de luz
  RocolaOs/RocolaOs.F6Hojas.cs          el numero de cada imagen (F6Fecha_CLAVE.I.nombre), para no buscar nombres en cada cuadro
Con claves solo rehace esas y deja los datos de las demas. «--mide» solo compara la calidad con la de la maqueta. """
import sys,os,re,json,io
import numpy as np
from PIL import Image
AQUI=os.path.dirname(os.path.abspath(__file__)); XP=os.path.dirname(os.path.dirname(AQUI)); REC=f'{XP}/RocolaOs/Recursos/fechas'
CLAVES='amor anio_nuevo bandera candelaria carnaval cumple guadalupana halloween independencia madres maestro muertos mujer navidad nino padre posadas primavera revolucion reyes santa_cecilia santa_cruz'.split()
PALABRAS=set('abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while I'.split())
CALIDADES=[int(v) for v in os.environ.get('CALIDADES','88,90,92,94,96').split(',')]
COSTO=48        # lo que cuesta cada columna de mas de la malla, en puntos pintados (dos vertices y dos triangulos)
# LA TINTA DE LA HORA en la maqueta tine la hoja en un lienzo aparte, y eso ademas aclara un poco lo que es medio transparente (los pelitos de una rama, el humo, la
# escarcha): el color queda 1 - alfa * (1 - color). Asi lo vio y lo aprobo el dueno. No depende de la hora: se hace una sola vez, al abrir la hoja (Aclara, en
# RocolaOs.F6Hoja.cs). Lo que se pinta «crudo» (sin tinta) se queda con su color de siempre, y lo que se pinta de las dos maneras va dos veces en la hoja. Estas
# listas las dice volcador.js al acabar («#crudas»).
CRUDAS={'amor':'corb cor1 cor2 cor3 cor4 cor5','anio_nuevo':'fuego0 fuego1 minutos horas','bandera':'aro paloma0 paloma1 paloma2 paloma3 paloma4 paloma5','candelaria':'globo flama1 flama2 flama3 flama4','cumple':'flama','guadalupana':'haz flama',
 'independencia':'fuegob fuegov fuegor aro','maestro':'son','muertos':'flama','posadas':'chispa0 chispa1 chispa2','reyes':'guia cola rayo','santa_cecilia':'vinil etiqueta penta teclab','santa_cruz':'florluz'}
DOBLES={'amor':'cor0','anio_nuevo':'espuma','candelaria':'flama0','guadalupana':'estrella','mujer':'blanca mimo flor0 flor1 flor2 flor3 flor4 flor5','revolucion':'humo0 humo1','santa_cecilia':'clave doble corchea negra'}
def orden(n):   # las vueltas (copo0, copo1 ... copo11) quedan seguidas y en su orden
    m=re.match(r'^(.*?)(\d*)$',n); return (m[1],int(m[2]) if m[2] else -1)

# ---- lo que no viene de la maqueta: todo blanco, el dibujo va en la transparencia (el color lo pone cada vertice)
def perfil(px,py,rx,ry,pasos):   # el degradado redondo de un lienzo: de punto a punto en linea recta, medido en el centro de cada punto
    y,x=np.mgrid[0:py,0:px]; r=np.hypot((x+.5-px/2)/rx,(y+.5-py/2)/ry)
    return np.interp(r,[p[0] for p in pasos],[p[1] for p in pasos])
BR=(128,128); SO=(128,32)
def especiales():
    a=np.zeros((1+128+1+4+1+32+1,130)); br=perfil(128,128,64,64,[(0,1),(.12,.72),(.3,.32),(.55,.10),(.8,.02),(1,0)]); so=perfil(128,32,64,16,[(0,.62),(.45,.42),(.75,.14),(1,0)])
    a[1:129,1:129]=br; a[130:134,50:54]=1; a[130:134,64]=1; a[135:167,1:129]=so
    o=np.full(a.shape+(4,),255,np.uint8); o[...,3]=np.round(a*255); return Image.fromarray(o,'RGBA')
PARTES={'_brillo':(1,1,128,128),'_blanco':(50,130,4,4),'_raya':(64,130,1,4),'_sombra':(1,135,128,32)}

# ---- acomodo: cada pieza en el hueco mas bajo del perfil (skyline); se prueban varios anchos y ordenes y se queda la hoja mas chica
def acomoda(P,W):
    cielo=[(0,0,W)]; pos=[]; alto=0
    for w,h in P:
        mejor=None
        for i in range(len(cielo)):
            x=cielo[i][0]
            if x+w>W: break
            y=0; j=i; falta=w
            while falta>0: y=max(y,cielo[j][1]); falta-=cielo[j][2]; j+=1
            if mejor is None or (y+h,y,x)<mejor[0]: mejor=((y+h,y,x),x,y)
        if mejor is None: return None
        _,x,y=mejor; pos.append((x,y)); alto=max(alto,y+h); n=[]
        for a,b,c in cielo:
            if a+c<=x or a>=x+w: n.append((a,b,c)); continue
            if a<x: n.append((a,b,x-a))
            if a+c>x+w: n.append((x+w,b,a+c-x-w))
        n.append((x,y+h,w)); n.sort(); cielo=[]
        for s in n:
            if cielo and cielo[-1][1]==s[1]: cielo[-1]=(cielo[-1][0],s[1],cielo[-1][2]+s[2])
            else: cielo.append(s)
    return alto,pos

# ---- la malla recortada: columnas compartidas; por arriba y por abajo una linea quebrada que nunca corta la imagen, con el menor area
_mem={}; _MEM=os.environ.get('MALLAS')   # MALLAS=archivo: guarda las mallas ya hechas (tardan) para no repetirlas
def malla(al):
    if not _MEM: return malla0(al)
    import hashlib; c=hashlib.sha1(np.uint8(al).tobytes()+repr((al.shape,COSTO)).encode()).hexdigest()
    if not _mem and os.path.exists(_MEM): _mem.update(json.load(open(_MEM)))
    if c not in _mem: _mem[c]=malla0(al); json.dump(_mem,open(_MEM,'w'))
    return _mem[c]
def malla0(al):
    h,w=al.shape; hay=al>2; con=hay.any(0)
    top=np.where(con,hay.argmax(0),h).astype(float); bot=np.where(con,h-hay[::-1].argmax(0),0).astype(float)
    # un punto de margen (la tarjeta mezcla cada punto con su vecino)
    t2=np.minimum(np.minimum(np.r_[top[1:],h],np.r_[h,top[:-1]]),top)-1; b2=np.maximum(np.maximum(np.r_[bot[1:],0],np.r_[0,bot[:-1]]),bot)+1
    t2=np.clip(t2,0,h); b2=np.clip(b2,0,h)
    U=np.minimum(np.r_[t2[0],t2],np.r_[t2,t2[-1]]); V=np.maximum(np.r_[b2[0],b2],np.r_[b2,b2[-1]])   # el tope en cada orilla de columna (0..w)
    K=max(1,min(26,w//6)); xs=sorted({round(i*w/K) for i in range(K+1)}); L=max(2,min(22,h//2+1)); lv=np.linspace(0,h,L); INF=1e12
    def pasa(i,j,arriba):   # que pares de alturas dejan toda la imagen adentro
        x=np.arange(xs[i],xs[j]+1); f=(x-xs[i])/(xs[j]-xs[i]); l=lv[:,None,None]*(1-f)+lv[None,:,None]*f
        return (l<=U[x]+1e-9).all(2) if arriba else (l>=V[x]-1e-9).all(2)
    vale=lv[:,None]<=lv[None,:]; n=len(xs); F=[np.where(vale,0.,INF)]+[None]*(n-1); de=[None]*n
    for j in range(1,n):
        mj=np.full((L,L),INF); dj=np.zeros((L,L,3),int)
        for i in range(j):
            d=xs[j]-xs[i]; ct=np.where(pasa(i,j,True),-(lv[:,None]+lv[None,:])/2*d,INF); cb=np.where(pasa(i,j,False),(lv[:,None]+lv[None,:])/2*d,INF)
            a=F[i][:,None,:]+ct[:,:,None]; ia=a.argmin(0); A=a.min(0)            # A[t',b]
            c=A[:,:,None]+cb[None,:,:]; ic=c.argmin(1); C=c.min(1)+COSTO         # C[t',b']
            m=(C<mj)&vale; mj=np.where(m,C,mj)
            if m.any():
                tt,bb=np.nonzero(m); b0=ic[tt,bb]; dj[tt,bb]=np.stack([np.full(len(tt),i),ia[tt,b0],b0],1)
        F[j]=mj; de[j]=dj
    t,b=np.unravel_index(F[-1].argmin(),(L,L)); j=n-1; R=[]
    while True:
        R.append([xs[j],lv[t],lv[b]])
        if j==0: break
        j,t,b=de[j][t,b]
    R.reverse()
    # con las columnas ya escogidas, cada altura se aprieta todo lo que se puede
    for _ in range(6):
        for k in range(len(R)):
            for q,lim,sg in ((1,U,1),(2,V,-1)):
                m=sg*lim[R[k][0]]
                for o in (k-1,k+1):
                    if 0<=o<len(R):
                        x=np.arange(min(R[k][0],R[o][0]),max(R[k][0],R[o][0])+1); f=np.abs(x-R[o][0])/abs(R[k][0]-R[o][0]); s=f>0
                        m=min(m,((sg*lim[x][s]-sg*R[o][q]*(1-f[s]))/f[s]).min())
                R[k][q]=sg*m
            if R[k][1]>R[k][2]: R[k][1]=R[k][2]=(R[k][1]+R[k][2])/2 if not con[max(0,R[k][0]-1):R[k][0]+1].any() else R[k][1]
    R=[[x,int(np.floor(np.clip(t,0,h)*4+1e-6))/4,int(np.ceil(np.clip(b,0,h)*4-1e-6))/4] for x,t,b in R]
    for (x0,t0,b0),(x1,t1,b1) in zip(R,R[1:]):   # comprobacion: ningun punto de la imagen queda fuera
        x=np.arange(x0,x1+1); f=(x-x0)/(x1-x0); assert (t0+(t1-t0)*f<=U[x]+1e-6).all() and (b0+(b1-b0)*f>=V[x]-1e-6).all(),'malla corta'
    return R,sum((q[0]-p[0])*(p[2]-p[1]+q[2]-q[1])/2 for p,q in zip(R,R[1:]))/(w*h)
def bandas(al):     # para el reflejo en el piso: de donde a donde hay imagen en cada una de las cuatro rebanadas de abajo (18 % del alto cada una)
    h,w=al.shape; r=[]
    for i in range(4):
        y0,y1=h*(1-(i+1)*.18),h*(1-i*.18); c=np.nonzero((al[max(0,int(y0)-1):min(h,int(np.ceil(y1))+1)]>2).any(0))[0]
        r+=[max(0,int(c[0])-1),min(w,int(c[-1])+2)] if len(c) else [0,0]
    return r
def prem(im): a=np.asarray(im.convert('RGBA')).astype(float); return np.dstack([a[...,:3]*a[...,3:]/255,a[...,3]])
def psnr(a,b): e=((a-b)**2).mean(); return 99. if e==0 else 10*np.log10(255**2/e)
def num(v): return f'{v:.4f}'.rstrip('0').rstrip('.') if isinstance(v,float) else str(v)

def arma(todas,im,esp,par):     # la hoja mas chica en que cabe todo; par: las que tienen que empezar en punto par (0) o non (1)
    T={n:(im[n].width+2+(n in par),im[n].height+2+(n in par)) for n in todas}; T['_']=(esp.width,esp.height); mejor=None
    for W in range(640,1025,32):
        for cl in (lambda n:(-T[n][1],-T[n][0]),lambda n:(-T[n][0],-T[n][1]),lambda n:-T[n][0]*T[n][1],lambda n:-max(T[n])):
            o=sorted(T,key=cl)
            if max(t[0] for t in T.values())>W: continue
            r=acomoda([T[n] for n in o],W); H=(r[0]+3)//4*4
            if H<=1024 and (mejor is None or W*H<mejor[0]): mejor=(W*H,W,H,dict(zip(o,r[1])))
    if mejor is None: raise SystemExit('no cabe en 1024x1024')
    pos=mejor[3]
    for n,(a,b) in par.items(): x,y=pos[n]; pos[n]=(x+((x+1)%2!=a),y+((y+1)%2!=b))
    return mejor[1],mejor[2],pos
def paridad(o):
    def prueba(a,b):
        c=Image.new('RGBA',((o.width+8)//2*2,(o.height+8)//2*2),(0,0,0,0)); c.paste(o,(2+a,2+b)); f=io.BytesIO(); c.save(f,'WEBP',quality=96,alpha_quality=100,method=6); return psnr(prem(o),prem(Image.open(f).convert('RGBA').crop((2+a,2+b,2+a+o.width,2+b+o.height))))
    return max(((prueba(a,b),(a,b)) for a in (0,1) for b in (0,1)))[1]
def haz(k,AD,mide):
    j=json.load(open(f'{AD}/pag/a/{k}.json')); maq=Image.open(f'{AD}/pag/a/{k}.webp').convert('RGBA'); assert j['_r']==1
    noms=sorted((n for n in j if n[0]!='_'),key=orden); im={}; cru=set(CRUDAS.get(k,'').split()); dob=set(DOBLES.get(k,'').split()); assert cru|dob<=set(noms)
    for n in noms:
        x,y,w,h,ox,oy,W,H=j[n]; o=Image.open(f'{AD}/sal/{k}/{n}.png').convert('RGBA'); assert o.size==(W,H),n; o=o.crop((ox,oy,ox+w,oy+h)); im[n]=o
        if n in dob: im[n+'*']=o
    todas=list(im); esp=especiales(); sal=f'{REC}/{k}.webp'
    def suya(n): x,y,w,h=j[n.rstrip('*')][:4]; return maq.crop((x,y,x+w,y+h))   # la misma imagen en la hoja de la maqueta
    # la calidad: la mas baja (el archivo mas chico) con la que ninguna imagen queda peor que en la hoja de la maqueta (a menos de medio decibel, o ya en 40)
    meta={n:min(40,psnr(prem(im[n]),prem(suya(n)))-.5) for n in todas}; W,H,pos=arma(todas,im,esp,{}); par={}
    for vuelta in range(2):
        hoja=Image.new('RGBA',(W,H),(0,0,0,0)); hoja.paste(esp,pos['_'])
        for n in todas: hoja.paste(im[n],(pos[n][0]+1,pos[n][1]+1))
        for Q in (CALIDADES if not mide else (0,)):
            if not mide: hoja.save(sal,quality=Q,alpha_quality=100,method=6)
            d=Image.open(sal).convert('RGBA'); q={n:psnr(prem(im[n]),prem(d.crop((pos[n][0]+1,pos[n][1]+1,pos[n][0]+1+im[n].width,pos[n][1]+1+im[n].height)))) for n in todas}; mal=[n for n in todas if q[n]<meta[n]]
            if not mal: break
        if mide or not mal or vuelta: break
        # WebP guarda el color de dos en dos puntos: en una raya delgada importa si cae en par o en non. Las que no llegan se ponen donde mejor quedan
        for n in todas:
            if q[n]<40: par[n]=paridad(im[n])
        W,H,pos=arma(todas,im,esp,par)
    if not mide and mal: print(f'  {k}: no llegan ni asi: '+', '.join(f'{n} {q[n]:.1f} (maqueta {meta[n]+.5:.1f})' for n in mal))
    # cada imagen contra su original, en la hoja nueva y en la de la maqueta
    peor=(99,'',0); sa=sn=0; L=[f'F {k} {W} {H}']; tot=mal=mt=nc=0
    for n in noms:
        x,y,w,h,ox,oy,W0,H0=j[n]; X,Y=pos[n][0]+1,pos[n][1]+1; o=prem(im[n]); c=d.crop((X,Y,X+w,Y+h)); a,b=psnr(o,prem(suya(n))),psnr(o,prem(c)); sa+=a; sn+=b; peor=min(peor,(b-a,n,b))
        if mide: continue
        R,f=malla(np.asarray(c)[...,3].astype(int)); tot+=w*h; mal+=w*h*f; mt+=w*h*j['_t'][n]; nc+=len(R)
        L.append(f'I {n} {X} {Y} {w} {h} {ox} {oy} {W0} {H0} {" ".join(map(str,bandas(np.asarray(c)[...,3].astype(int))))} '+' '.join(f'{x0} {num(t)} {num(b)}' for x0,t,b in R))
        if n in cru: L.append(f'C {X} {Y} 0')
        if n in dob: L.append(f"C {pos[n+'*'][0]+1} {pos[n+'*'][1]+1} 1")
        if n in j['_p']: L.append('P '+' '.join(num(float(v)) for p in j['_p'][n] for v in p))
    e0=np.asarray(esp).astype(int); ex,ey=pos['_']; e1=np.asarray(d.crop((ex,ey,ex+esp.width,ey+esp.height))).astype(int); da=abs(e0[...,3]-e1[...,3]).max(); dc=(abs(e1[...,:3]-255).max(2)*e0[...,3]/255).max()
    for q,(x,y,w,h) in PARTES.items(): L.insert(1,f'E {q[1:]} {ex+x} {ey+y} {w} {h}')
    print(f'{k:14s} {len(noms):3d} imagenes  hoja {W}x{H} = {W*H*4/1048576:.2f} MB en la tarjeta (maqueta {maq.width*maq.height*4/1048576:.2f})  {os.path.getsize(sal)/1024:.0f} KB (calidad {Q})  parecido al original {sn/len(noms):.2f} dB (maqueta {sa/len(noms):.2f}; la que mas pierde {peor[1]} {peor[0]:+.2f}, queda en {peor[2]:.1f})  brillo: alfa {da}, color {dc}'+(f'  malla {mal/tot*100:.0f} % de los rectangulos, {nc/len(noms):.1f} columnas (las 12 tiras de la maqueta {mt/tot*100:.0f} %)' if tot else ''),flush=True)
    return L
def constantes(todo):
    o=['// HECHO POR Pruebas/Fechas60/hojas.py: NO SE EDITA A MANO. El numero de cada imagen en la hoja de su fecha (RocolaOs/Recursos/fechas/fechas.txt): en la maqueta',"// 'copo'+i es aqui I.copo0+i (las vueltas van seguidas).",'namespace Rocola','{']
    for k in CLAVES:
        l=[r.split()[1] for r in todo.get(k,[]) if r[0]=='I']; o+=[f'    internal sealed partial class F6Fecha_{k}','    {','        internal static class I','        {']
        for i in range(0,len(l),8): o.append('            internal const int '+', '.join(f'{n+"_" if n in PALABRAS else n} = {i+q}' for q,n in enumerate(l[i:i+8]))+';')
        o+=['        }','    }']
    return '\n'.join(o+['}',''])
if __name__=='__main__':
    a=[v for v in sys.argv[1:] if v!='--mide']; mide='--mide' in sys.argv; AD=a[0]; cl=a[1:] or CLAVES; dat=f'{REC}/fechas.txt'; os.makedirs(REC,exist_ok=True); todo={}
    if os.path.exists(dat):
        for r in open(dat,encoding='utf-8').read().split('\n'):
            if r[:2]=='F ': c=r.split()[1]; todo[c]=[]
            if r and r[0] in 'FEICP': todo[c].append(r)
    for k in cl: todo[k]=haz(k,AD,mide) if not mide else (haz(k,AD,mide),todo[k])[1]
    if mide: sys.exit()
    open(dat,'w',encoding='utf-8',newline='\n').write('# Hecho por Pruebas/Fechas60/hojas.py. F clave ancho alto | E parte x y w h | I nombre x y w h ox oy W H (8 numeros: el reflejo) malla: x arriba abajo... | C donde esta la copia que se pinta cruda, sin aclarar ni tinta (1: otra copia; 0: es la misma, solo se pinta cruda) | P puntos de luz de la imagen de arriba\n'+''.join(r+'\n' for k in CLAVES if k in todo for r in todo[k]))
    open(f'{XP}/RocolaOs/RocolaOs.F6Hojas.cs','w',encoding='utf-8',newline='\n').write(constantes(todo))
    print(f'{sum(os.path.getsize(f"{REC}/{k}.webp") for k in CLAVES if os.path.exists(f"{REC}/{k}.webp"))/1024:.0f} KB las hojas, {os.path.getsize(dat)/1024:.0f} KB los datos')
