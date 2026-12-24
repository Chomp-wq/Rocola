// ANIO NUEVO (31 de diciembre y 1 de enero). La moneda: truena el corcho de la sidra. Elegir: una uva brinca de la copa y cae en el brindis (son doce). Cambia la cancion: dan las doce, cohetes y serpentinas. La musica: la esfera de espejos da vueltas y avienta sus luces con los graves.
{
const FO=['foil0','foil1'],RX=880,HX=1214,CX=486,BX=628;
// una serpentina que se desenrolla desde arriba y se va
const sale=(D,u,X,Y,i,L)=>{const k=D.sv(u/.7),f=D.lim((3.6-u)/.8);if(u<0||f<=0)return;D.sp('serpentina'+i%3,X+5*Math.sin(D.t*1.6+i),Y+Math.max(0,u-2.4)**2*90,{h:L,ay:0,sy:k,al:f,giro:.07*Math.sin(D.t*1.3+i*2)})};
DECO.fecha('anio_nuevo',{pie:10,nombre:'Año Nuevo',dias:'31 de diciembre y 1 de enero',aurora:['255,202,92','70,120,255','250,240,214','150,110,255'],
 dice:{moneda:'Truena el corcho de la sidra',elige:'Una uva brinca de la copa y cae en el brindis: son doce',cambia:'El reloj da las doce, con cohetes y serpentinas',musica:'La esfera de espejos da vueltas y avienta sus luces con los graves',viste:'Diamantina de oro encima de las barras, los botones y las portadas, cortinilla brillante abajo y burbujas que suben dentro de la barra'},
 // LO QUE YA EXISTE: diamantina que se junta encima de las barras y portadas, cortinilla de tiras metalicas abajo, abanicos de oro en las esquinas y burbujas de sidra que suben por dentro de los vidrios; por la barra de la cancion avanza una copa
 viste:{arriba:{img:'brillacap',alto:34,sube:.70,en:{buscar:.64,panel:.54,lista:.74,cubo:1.12}},abajo:{img:'flecometal',alto:44,sube:.08,en:{buscar:.44,letras:.40,lista:.58,panel:.40,cubo:.92}},esquina:{img:'esquina',tam:92,al:.72,en:{lista:.62,panel:.50,buscar:.50}}},
 alVestir(D,t,a,b,w,h,r){const ex=D.modo==='extendido';
  if(t==='barra'){D.tira('brillacap',a,b-(ex?20:6),w,ex?31:20);
   // las burbujas suben por el vidrio de la barra
   const n=ex?13:9,H=ex?300:92,Y1=b+H+6;for(let i=0;i<n;i++){const s=i*3.7+1,v=(ex?34:15)*(.6+.8*D.az(s))*(1+(D.suena?.9*D.b[i%8]:0)*.3),u=D.mod(D.az(s+2)+D.t*v/H,1),X=(ex?[392,652,430,600,540,470,660,384,575,505,628,410,560]:[402,470,548,610,690,752,820,876,440])[i]+5*Math.sin(D.t*1.4+s);D.sp('burbuja',X,Y1-u*(H-12),{h:(ex?11:9)+7*D.az(s+4),al:.55*D.lim(u*6)*D.lim((1-u)*4)})}
   if(!ex){const u=D.hace('moneda'),v=D.hace('elige');
    if(u<1.5){D.sp('espuma',1195,b+17,{h:42*D.sv(u/.22)*(1-.25*D.sv(u/1.5)),ay:1,al:D.lim((1.5-u)/.6)});D.estalla(['foil00','foil14','foil01','estrellita'],1195,b+6,u,{n:10,v:290,g:620,tam:[11,17],dur:1.3,abre:110,sem:D.veces('moneda')*5});D.sp('corcho',1195-70*u,b-8-330*u+420*u*u,{h:24,giro:u*9,al:D.lim((1.4-u)/.3)})}
    if(v<1.3)D.estalla(['uva','burbuja','uva','foil00'],1013,b+16,v,{n:12,v:285,g:640,tam:[15,22],dur:1.3,abre:110,sem:D.veces('elige')*7})}return}
  const k={boton:16,letras:14,tarjeta:15,pastilla:11,marco:20,casilla:13}[t];if(!k)return;const m=t==='casilla'?0:Math.min(r,h/2)*.55;D.tira('brillachica',a+m,b-k*.62,w-2*m,k)},
 gorro:{img:'gorro',alto:1.02,dy:.60,giro:.16,dx:.06},onda:['#ffd36a','#fff6dc','#7fa6ff'],cabeza:{img:'copita',alto:37,dy:-5,luz:'255,196,80'},
 arriba(D){const at=D.modo==='atraccion',W=D.W,w=W/2+5,[fw,fh]=D.mide('cortina'),h=w*fh/fw,uc=D.hace('cambia'),ag=uc<3?Math.exp(-uc*1.2):0,Y0=at?-13:-24,ver=1-D.lis,m=D.golpe;
  // la esfera cuelga de en medio; gira despacio y mas con la musica
  const by=at?132:98,R=(at?132:104),sw=.02*Math.sin(D.t*.8),bx=640+(by+50)*sw;
  for(const k of [0,1]){const a=k?W-w:0,o={amp:2+7*ag,n:16,fase:k*2,voltea:!!k};D.ondea('cortina',a,Y0,w,o);
   (DECO.puntos('cortina')||[]).forEach((p,i)=>{const u=k?1-p[0]:p[0],b=D.b[(i*3+k)%8],q=D.suena?.95*b*b:.6*Math.max(0,Math.sin(D.t*1.1+i*2.3+k))**8;if(q>.22)D.luz(a+u*w,Y0+p[1]*h+D.olaY(u,o),8+8*q,'255,238,190',q)})}
  if(ver<=0)D.sp('mono',640,Y0+(at?38:34),{h:at?84:72,ay:.36,giro:.03*Math.sin(D.t*.9)});if(ver>0){D.sp('cadena',bx-(by-20)*sw,20,{h:by-R*.42-16,ay:0,al:ver,giro:-sw});D.sp('mono',640,Y0+(at?38:34),{h:at?84:72,ay:.36,giro:.03*Math.sin(D.t*.9)});D.luz(bx,by,R*(.62+.20*m),'190,214,255',(.24+.34*m)*ver);D.vuelta('bola',8,D.t*.42,bx,by,{funde:1,h:R*1.05,al:ver,giro:-sw});
   for(let i=0;i<3;i++){const g=D.t*1.7+i*2.1,q=.35+.65*Math.max(0,Math.sin(g))**3;D.luz(bx+R*.30*Math.cos(i*2.2+.6),by+R*.26*Math.sin(i*2.6-.8),R*.16*q+5,'255,255,255',.9*q*ver)}}},
 vuela(D){const at=D.modo==='atraccion',by=at?132:98,m=D.golpe;
  // las luces de la esfera caminan por el cielo, como en el salon
  const n=at?14:D.modo==='extendido'?12:6,ue=D.hace('elige'),uz=Math.min(ue-.7,D.hace('cambia')-1),fl=uz>0&&uz<2.4?Math.sin(D.PI*uz/2.4):0,G=D.t*(.16+(D.suena?.10:0))+(uz>0?1.1*D.sv(uz/2.4):0);for(let i=0;i<n;i++){const a=i*2.399+G*(i%2?1:.8),f=.34+.66*((i*.618)%1),X=640+Math.cos(a)*760*f,Y=by+20+(.5+.5*Math.sin(a))*620*f,k=D.z(X,Y)*(D.suena?.28+.80*D.b[i%8]:.40)*(.7+.6*m)*(1+1.6*fl);if(k>.07)D.luz(X,Y,13+8*f,['255,236,186','176,204,255','255,214,130'][i%3],1.05*k,(13+8*f)*.62)}
  D.cae({s:FO,cuadros:5,n:16,tam:[9,15],vel:40,gira:.9,sem:4,posa:4});
  // las doce: cohetes en el cielo libre y serpentinas
  const u=D.hace('cambia');if(u<6&&D.modo!=='normal'){const P=at?[[1118,262,150,0],[770,256,112,1],[956,244,150,0],[1206,430,118,1]]:[[232,390,140,0],[1130,300,132,1],[660,420,130,0],[1180,440,110,1]];P.forEach((p,i)=>{const v=u-1.1-i*.85;if(v<-.45||v>1.5)return;if(v<0){const k=1+v/.45;D.luz(p[0]+(1-k)*22,D.mez(D.y0-60,p[1],k*(2-k)),5,'255,226,160',.9,13);return}const k=1-Math.exp(-v*4.2),al=D.lim((1.5-v)/.9);D.luz(p[0],p[1],p[2]*(.34+.36*k),p[3]?'120,160,255':'255,206,110',.55*al*Math.exp(-v*1.4));D.sp('fuego'+p[3],p[0],p[1]+16*v*v,{h:p[2]*1.32*(.18+.82*k),suma:1,crudo:1,al:al*(.88+.12*Math.sin(D.t*31+i))})});
   for(let i=0;i<5;i++){const X=at?[36,1246,1160,104,1204][i]:[36,1246,212,1090,330][i];sale(D,u-1.0-i*.13,X,-20,i,(at?[236,250,196,186,206]:[200,216,170,176,150])[i])}}},
 abajo(D){const at=D.modo==='atraccion',n=D.modo==='normal',e=D.e,uc=D.hace('cambia'),um=D.hace('moneda'),ue=D.hace('elige'),gy=D.y0+2-D.pie*e,ch=ue>.62&&ue<1.9?Math.sin((ue-.62)*13)*.10*(1-(ue-.62)/1.28):0;
  const RH=182,rx=n?0:RX;
  D.fila([['ciudad',340,82,{lejos:1,sombra:0}],['ciudad',1010,76,{lejos:1,sombra:0,voltea:true}],
   ['gorro',0,0,{pared:1}],['gorros',62,100,{pared:1}],['torre',222,146,{pared:1}],['espantas',360,50,{sombra:.8}],['compotera',CX,96],['brindis',BX,124,{pared:1,giro:ch}],['gorro',752,84],['reloj',RX,RH,{pared:1}],['maletas',1050,116,{pared:1}],['hielera',HX,152,{pared:1}]].filter(q=>n||q[2]));
  if(n&&uc<4)for(let i=0;i<12;i++){const v=uc-.15-i*.17,X=60+i*106;if(v<0||v>1.4)continue;if(v<.8)D.luz(X,D.y0-4,42*(1-.35*v),'255,214,110',(1-v/.8)*Math.exp(-v*1.6));D.estalla(['foil00','estrellita','foil13','foil02'],X,D.y0-3,v,{n:9,v:235,g:560,tam:[13,20],dur:1.3,abre:70,sem:i*9+D.veces('cambia')})}
  if(!n){// la cara del reloj alumbra; las manecillas marcan las once cincuenta y cinco y dan las doce cuando cambia la cancion
   const P=DECO.puntos('reloj')||[[.5,.37]],rh=RH*e,X=RX,Y=gy-(1-P[0][1])*rh,dan=uc<8?D.sv(uc/1.05)*(1-D.sv((uc-5.6)/1.9)):0,to=uc>1.05&&uc<5.4?Math.max(0,Math.sin((uc-1.05)*D.PI*2/.72))**3:0,mh=rh/4.35*1.6;
   D.luz(X,Y,rh*(.34+.16*to),'255,222,150',.42+.10*D.golpe+.48*to);D.sp('horas',X,Y,{h:mh*1.15,giro:-.065*(1-dan),crudo:1});D.sp('minutos',X,Y,{h:mh*1.10,giro:-.5236*(1-dan),crudo:1});
   // las doce uvas: se van acabando
   const U=DECO.puntos('compotera')||[],[cw,cht]=D.mide('compotera'),k=96*e/cht,dada=D.veces('elige'),quedan=12-D.mod(dada,12),uh=23*e,GX=i=>CX+(U[i][0]-.5)*cw*k,GY=i=>gy-(1-U[i][1])*96*e;
   if(U.length>=12){for(let i=0;i<quedan;i++){const nu=dada>0&&quedan===12?D.lim((ue-1.4-i*.06)*4):1;D.sp('uva',GX(i),GY(i)-(1-D.sv(nu))*30*e,{h:uh,al:nu,giro:(D.az(i)-.5)*.8})}
    if(ue<1&&dada>0){const i=quedan%12,x0=GX(i),y0=GY(i),x1=BX-12*e,y1=gy-104*e,L=q=>[D.mez(x0,x1,q),D.mez(y0,y1,q)-4*118*e*q*(1-q)],q=ue/.78;for(let j=5;j>0;j--){const z=q-j*.055;if(z>0&&z<1){const v=L(z);D.sp('estrellita',v[0],v[1],{h:(17-2.2*j)*e+2,al:.9-.13*j,giro:j+ue*5})}}if(q<1){const v=L(q);D.luz(v[0],v[1],30*e,'220,255,140',.5);D.sp('uva',v[0],v[1],{h:uh*(1+.5*Math.sin(D.PI*q)),giro:q*7})}}
    if(ue>.72&&ue<3.8&&dada>0){const v=ue-.72,f=Math.exp(-v*2.6);D.luz(BX,gy-112*e,104*e,'255,214,120',.95*f);D.luz(BX,gy-112*e,150*e*(1-.5*f),'255,240,200',.8*f,3);D.luz(BX,gy-112*e,3,'255,240,200',.8*f,96*e*(1-.5*f));D.sp('espuma',BX-20*e,gy-98*e,{h:52*e*D.sv(v/.2)*(1-.8*D.sv(v/1.6)),ay:1,giro:.12,al:D.lim((1.6-v)/.7)});for(let j=0;j<11;j++){const w=v-j*.13,T=2.0;if(w<0||w>T)continue;const k=w/T;D.sp('burbuja',BX+(D.az(j+dada)-.5)*64*e+9*Math.sin(w*4+j),gy-116*e-(at?330:250)*k*(.55+.45*D.az(j*3+1)),{h:(9+9*D.az(j+4))*(at?1:.85),al:Math.min(1,k*8)*(1-k)**.7})}}
    if(ue>.70&&ue<2)D.estalla(['burbuja','foil01','burbuja','estrellita'],BX-18*e,gy-106*e,ue-.70,{n:16,v:330*e,g:520*e,tam:[9*e+2,17*e+2],dur:1.2,abre:120,sem:dada*3})}
   // el corcho y la espuma
   const B=(DECO.puntos('hielera')||[[.7,.12]])[0],[hw,hh]=D.mide('hielera'),hk=152*e/hh,bx=HX+(B[0]-.5)*hw*hk,by=gy-(1-B[1])*152*e,ca=.2,H1=31*e;
   if(um<4){const v=um,vx=-62*e,vy=-690*e,g=820*e,piso=D.y0-7*e,T=(-vy+Math.sqrt(vy*vy+2*g*(piso-by)))/g;let cx,cy,gi;if(v<T){cx=bx+vx*v;cy=by-10*e+vy*v+.5*g*v*v;gi=v*11}else{const q=Math.min(v-T,.5);cx=bx+vx*T-60*e*q;cy=piso-Math.abs(Math.sin(q*D.PI*2))*22*e*(1-q*2);gi=T*11+q*4}D.sp('corcho',cx,cy,{h:H1,giro:gi,al:D.lim((4-v)/.6)});
    if(v<2.1){const f=D.sv(v/.16)*(1-.45*D.sv((v-.4)/1.7));D.sp('espuma',bx+9*e*f,by+3*e,{h:140*e*f,crudo:1,ay:1,giro:ca+.05*Math.sin(D.t*16),al:D.lim((2.1-v)/.8)});D.luz(bx,by-20*e,80*e*Math.exp(-v*2.2),'255,226,150',.8*Math.exp(-v*1.8));D.estalla(['foil00','burbuja','foil02','estrellita','foil11'],bx,by-8*e,v,{n:24,v:560*e,g:620*e,tam:[9*e+2,16*e+2],dur:2,abre:58,sem:D.veces('moneda')*5})}}
   const nu=um<4?D.sv((um-3.4)/.6):1;if(nu>0)D.sp('corcho',bx,by-7*e,{h:H1,giro:ca,al:nu});
   // brillitos en las copas
   for(let i=0;i<4;i++){const q=Math.max(0,Math.sin(D.t*.9+i*1.7))**10;if(q>.05){const X1=[222,200,BX+8,1200][i],Y1=gy-[142,72,112,60][i]*e;D.luz(X1,Y1,13*q*e+2,'255,255,240',q,1.6);D.luz(X1,Y1,1.6,'255,255,240',q,13*q*e+2)}}}
  if(at)D.suelo('confetis',{n:2,sobra:20,alto:.72})},
 delante(D){if(D.modo!=='normal'||!D.portada)return;const q=D.portada,u=D.hace('elige');if(u<1.6)D.estalla(['foil00','foil10','estrellita','foil04','foil14'],q[0],q[1]-96,u,{n:22,v:330,g:360,tam:[11,18],dur:1.6,abre:150,sem:D.veces('elige')*7})},
 // en la esquina del disco elegido cuelga una esfera chiquita: da vueltas rapido cuando se mueve la eleccion
 elegido(D,a,b,m){const k=Math.exp(-Math.min(m,9)*1.6),g=.10*Math.sin(D.t*1.9)+.30*k*Math.sin(m*9),L=22;x_(D,a+14,b-2,L,g,k)}
});
function x_(D,a,b,L,g,k){const X=a+Math.sin(-g)*L,Y=b+Math.cos(g)*L;D.sp('cadena',a,b-6,{h:L*.8,ay:0,giro:g});D.luz(X,Y,30+18*k,'200,220,255',.35+.4*k);D.vuelta('bola',8,D.t*.5+3.2*(1-k),X,Y,{h:46,giro:g})}
}
// con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
{const f=DECO.F.anio_nuevo,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.56*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
