// DIA DE REYES (6 de enero). La moneda: la estrella guia avienta su rayo a la portada. Elegir: se abre el cofre con luz de oro y saltan monedas y piedras. Cambia la cancion: la caravana aprieta el paso y avanza un tramo. La musica: las piedras del manto brillan cada una con su banda.
{
const EX=1050,EY=206,CX=318,CARR=510,TES=['moneda','gema0','moneda','gema1','moneda','gema2','moneda','gema3'];
// monedas (que giran en 3D) y piedras que saltan
const tesoro=(D,a,b,u,n,v,g,tam,dur,abre,sem,piso)=>{if(u<0||u>=dur)return;for(let i=0;i<n;i++){const q=sem+i*4.13,an=(-90+(D.az(q)-.5)*abre)*D.PI/180,w=v*(.4+.6*D.az(q+1)),t=u-i*.018;if(t<0)continue;let X=a+Math.cos(an)*w*t,Y=b+Math.sin(an)*w*t+.5*g*t*t;if(piso){const S=Math.sin(an)*w,P=piso-3-9*D.az(q+6),tp=(-S+Math.sqrt(S*S+2*g*Math.max(1,P-b)))/g;if(t>tp){const f=t-tp,v1=(S+g*tp)*.42,T=2*v1/g;Y=f<T?P-v1*f+.5*g*f*f:P;X=a+Math.cos(an)*w*(tp+(1-Math.exp(-f*2.2))*.30)}}const al=D.lim((dur-u)/(dur*.35)),h=D.mez(tam[0],tam[1],D.az(q+2)),c=TES[i%8];if(c==='moneda')D.vuelta('moneda',5,t*(1.4+D.az(q+3))+D.az(q),X,Y,{h,al,giro:t*3*(D.az(q+4)-.5)});else D.sp(c,X,Y,{h,al,giro:t*6*(D.az(q+4)-.5)})}};
// lo que lleva caminado la caravana, en puntos: sola va despacio y cada cancion nueva le da un tramo
const camino=D=>{const n=D.veces('cambia'),u=D.hace('cambia');return D.t*22+(n?CARR/3*2*(n-1)+CARR/3*2*D.sv(u/4.6):0)};
// los tres Reyes: el cuerpo es una imagen y cada pata son dos (muslo y cana) que giran, asi el paso es continuo. l: su alto en unidades, c: lo que hay al centro, L: muslo y cana, z: la cadera, P: [x de la cadera, su tiempo, del lado de alla]
const BES={elefante:{l:4.45,c:[.30,2.18],z:1.22,L:[.60,.56],A:.26,R:[.22,.22],P:[[.68,.5,1],[-.56,.75,1],[.62,0,0],[-.62,.25,0]]},camello:{l:4.15,c:[.12,2.02],z:1.36,L:[.68,.70],A:.40,R:[.30,.42],P:[[.52,.5,1],[-.56,.75,1],[.46,0,0],[-.62,.25,0]]},caballo:{l:3.80,c:[.10,1.86],z:1.28,L:[.62,.66],A:.42,R:[.55,.55],P:[[.64,.5,1],[-.64,0,1],[.60,0,0],[-.70,.5,0]]}};
const bestia=(D,n,X,piso,h,fase,al=1)=>{const q=BES[n],U=h/q.l,w=q.P.map(p=>{const v=(fase+p[1])*D.PI*2,a=q.A*Math.sin(v);return [a,a-q.R[p[0]>0?0:1]*Math.max(0,Math.cos(v))]}),alto=Math.max(...w.map(v=>q.L[0]*Math.cos(v[0])+q.L[1]*Math.cos(v[1])))+.02,Y=piso-alto*U;
 // Y: la altura de la cadera; el cuerpo sube y baja solo con el paso
 const pata=i=>{const p=q.P[i],[a,k]=w[i],f=p[2]?'f':'',x=X+(p[0]-q.c[0])*U,m=q.L[0]+.6,c=q.L[1]+.6;D.sp(n+'cana'+f,x+Math.sin(a)*q.L[0]*U,Y+Math.cos(a)*q.L[0]*U,{h:c*U,ay:.3/c,giro:-k,al});D.sp(n+'muslo'+f,x,Y,{h:m*U,ay:.3/m,giro:-a,al})};
 pata(0);pata(1);if(n==='elefante'){pata(2);pata(3)}D.sp(n,X,Y-(q.c[1]-q.z)*U,{h,al});if(n!=='elefante'){pata(2);pata(3)}};
const guia=(D,X,Y,R,g,f=1)=>{const m=D.golpe,p=.5+.5*Math.sin(D.t*1.3);D.luz(X,Y,R*(.92+.10*p+.25*m),'255,214,130',(.42+.12*p+.30*m)*f);D.luz(X,Y,R*(1.35+.3*m),'255,236,190',.50*f,R*.045);D.luz(X,Y,R*.045,'255,236,190',.50*f,R*(1.5+.3*m));D.sp('guia',X,Y,{h:R*1.18,giro:g,crudo:1,al:f})};
DECO.fecha('reyes',{pie:12,nombre:'Día de Reyes',dias:'6 de enero',aurora:['168,96,255','255,200,96','236,84,132','96,150,255'],
 dice:{moneda:'La estrella guía avienta su rayo de luz a la portada',elige:'Se abre el cofre y saltan monedas y piedras',cambia:'La caravana de los tres Reyes avanza otro tramo',musica:'Las piedras del manto brillan, cada una con su parte de la música',viste:'Orillas de corona con piedras y perlas en las barras, los botones y las portadas; un camello camina por la canción'},
 // LO QUE YA EXISTE: las barras, botones y portadas se vuelven coronas: arriba una cresteria de oro con piedras, perlas y terciopelo; abajo cuelga filigrana de oro con gotas de piedra; roleos con su rubi en las esquinas; por la barra de la cancion camina un camello
 viste:{arriba:{img:'coronacap',alto:38,sube:.80,en:{buscar:.51,panel:.37,lista:.64,cubo:1.0}},abajo:{img:'filigrana',alto:52,sube:.06,en:{buscar:.28,letras:.34,lista:.40,panel:.26,cubo:.70}},esquina:{img:'esquina',tam:92,al:.86,en:{lista:.60,panel:.48,buscar:.50}}},
 alVestir(D,t,a,b,w,h,r){const ex=D.modo==='extendido';
  if(t==='barra'){D.tira('coronacap',a,b-(ex?27:15),w,ex?36:23);
   // polvo de oro dentro del vidrio
   const S=ex?[[640,745,3],[452,872,6],[520,930,2],[590,880,5],[418,948,1],[560,975,4],[640,940,7],[330,905,0]]:[[420,936,1],[486,966,4],[560,940,6],[640,972,2],[712,942,5],[790,964,0],[868,938,3]];S.forEach((q,i)=>D.sp('estrellita',q[0],q[1],{h:14+5*(i%3),al:.28+.28*Math.sin(D.t*1.2+i*1.9)+.5*(D.suena?D.b[q[2]]:0),giro:.3*Math.sin(D.t*.5+i)}));
   if(!ex){const u=D.hace('moneda'),v=D.hace('elige');if(v<1.2)tesoro(D,1013,b+16,v,12,290,640,[14,20],1.2,105,D.veces('elige')*7);
    if(u<2){const f=D.sv(u/.3)*D.sv((2-u)/.5),Y=b+26-18*D.sv(u/.5);D.luz(1195,Y,58*f,'255,214,130',.7*f);D.sp('guia',1195,Y,{h:50*f,giro:u*1.1,crudo:1,al:f});for(let i=0;i<8;i++){const q=D.lim((u-.25)/1.1),g=i*D.PI/4+.4,k=q>0&&q<1?(1-q):0;if(k>0)D.sp('estrellita',1195+Math.cos(g)*74*q,b-6-10*D.az(i)*q,{h:13*k+3,al:k,giro:q*3})}}}return}
  const k={boton:20,letras:16,tarjeta:18,pastilla:14,marco:22,casilla:14}[t];if(!k)return;const m=t==='casilla'?0:Math.min(r,h/2)*.55;D.tira('coronachica',a+m,b-k*.74,w-2*m,k)},
 gorro:{img:'gorro',alto:.66,dy:.56,giro:.05},onda:['#ffd36a','#caa2ff','#ff9db6'],cabeza:{get img(){return 'camellito'+Math.floor(DECO.D.t*2.6)%6},alto:44,dy:-6,luz:'255,206,120'},
 arriba(D){const at=D.modo==='atraccion',e=at?1:.84,W=D.W,w=W/2+26,[fw,fh]=D.mide('manto'),h=w*fh/fw,uc=D.hace('cambia'),ag=uc<3?Math.exp(-uc*1.3):0,Y0=at?-24:-40;
  // la estrella guia va en el lugar de la cuarta corona
  const X=at?EX:1146,Y=at?EY:168,um=D.hace('moneda'),gi=.06*Math.sin(D.t*.6)+(um<1.4?D.sv(um/1.4)*D.PI/2:0);
  D.sp('cola',X,Y,{w:(at?225:190)*(1+.10*D.golpe),ax:1,giro:-.42,voltea:true,crudo:1,suma:1,al:.80+.12*Math.sin(D.t*1.7)});guia(D,X,Y,(at?84:64)*(1+(um<1.2?.30*Math.sin(D.PI*um/1.2):0)+(uc<2.6?.34*Math.sin(D.PI*uc/2.6):0)),gi+(uc<2.6?D.sv(uc/2.6)*D.PI/2:0));
  [[230,26,0,86],[435,40,1,80],[845,30,2,84]].forEach(c=>{const oz=D.ola(uc-.25,c[0]/W,.62,.13);if(oz>.05&&(D.lis<1||c[0]<290))D.luz(c[0],Y0+128+c[1]*(at?1:.5)+c[3]*e*.4,c[3]*e*.95,'255,214,120',.75*oz);const p=D.cuelga('corona'+c[2],c[0],Y0+118,c[1],{h:c[3]*e,hilo:0,amp:.05,gira:1.2,ay:-.02});
   // las dos cadenitas que la cargan
   if(D.lis<1||c[0]<290){D.sp('cadenas',c[0],Y0+100,{h:(c[1]*(at?1:.5)+18+20*e),ay:0,giro:p[2],al:(c[0]>290&&c[0]<990?1-D.lis:1)})}});
  for(const k of [0,1]){const a=k?W-w:0,o={amp:1.4+5*ag,n:22,fase:k*2,voltea:!!k};D.ondea('manto',a,Y0,w,o);
   (DECO.puntos('manto')||[]).forEach((p,i)=>{const u=k?1-p[0]:p[0],b=D.b[(i*3+k)%8],q=D.suena?.10+1.0*b*b:.5*Math.max(0,Math.sin(D.t*1.1+i*1.7+k))**6;const z=Math.max(q,1.25*D.ola(uc,(a+u*w)/W,.62,.10));if(z>.18)D.luz(a+u*w,Y0+p[1]*h+D.olaY(u,o),12+20*z,'255,232,190',.85*Math.min(1,z))})}
  // el rayo de la moneda: de la estrella a la esquina de la portada (en «ahora suena», por la orilla derecha hasta el tablero, para no cruzar la letra)
  if(um<1.7&&D.portada){const x1=at?590:1266,y1=at?262:D.y0-4,d=Math.hypot(x1-X,y1-Y),g=Math.atan2(y1-Y,x1-X),k=D.sv(um/.38),al=D.lim((1.7-um)/.8)*(at?1:.75);D.sp('rayo',X,Y,{w:d*k+20,ax:.02,giro:g,suma:1,crudo:1,al});if(um>.3){const q=(um-.3)/1.4;D.luz(x1,y1,(at?86:62)*(1.2-q),'255,222,150',.9*(1-q));for(let i=0;i<12;i++){const f=i/12,t=um-.3-f*.55;if(t<0||t>.7)continue;const s=Math.sin(D.PI*t/.7);at?D.sp('estrellita',x1-f*520,y1-6-26*t,{h:20*s+2,al:s,giro:t*4+i}):D.sp('estrellita',x1-f*1230,y1-10-18*t,{h:18*s+2,al:s,giro:t*4+i})}}}},
 vuela(D){D.chispas({n:9,c:['255,220,130','255,244,214','220,180,255'],r:26});D.cae({s:['estrellita'],n:9,tam:[8,14],vel:17,mece:14,posa:3,sem:12,plano:.15})},
 abajo(D){const at=D.modo==='atraccion',n=D.modo==='normal',e=D.e,gy=D.y0+2-D.pie*e,ue=D.hace('elige'),uc=D.hace('cambia');
  const ab=ue<3.6?Math.min(3,Math.round(3*D.sv(ue/.42)*D.sv((3.6-ue)/.5))):0;
  // en la pared, al cambiar de cancion la caravana entera cruza por encima de la barra, detras de los titulos
  if(n&&uc<6.4)['elefante','camello','caballo'].forEach((q,i)=>{const X=-60+uc*225-i*66;if(X>-40&&X<1320){D.luz(X-22,D.y0-8,16,'240,204,150',.5);bestia(D,q,X,D.y0-7,[46,43,40][i],uc*225/[23,21,22][i]*.5+i*.3,D.lim((6.4-uc)/.4))}});
  // en la pared: al caer la moneda, la estrella guia sale de Creditos y cruza por encima de la barra hasta la portada que suena, regando estrellitas
  {const u=D.hace('moneda');if(n&&u<3.2){const X=1190-660*Math.min(u,2.6)*(.7+.3*u),Y=x=>D.y0-26-5*Math.sin(x*.012);if(X>-60){D.sp('cola',X+4,Y(X),{w:210,ax:1,voltea:true,crudo:1,suma:1,al:.9*D.lim(u*4),giro:-.04});guia(D,X,Y(X),30,-u*2.2,D.lim(u*6))}
   for(let i=0;i<18;i++){const x=1170-66*i,d=x-X;if(d<14)continue;const v=d/760,al=D.lim((1-v/1.35)*1.8);if(al>.03)D.sp('estrellita',x+6*Math.sin(i*4),Y(x)+(D.az(i*2.7)-.5)*26+16*v,{h:(15+7*D.az(i))*(1+.4*Math.exp(-v*5)),al:al*(.65+.35*Math.sin(D.t*9+i*2)),giro:v*3+i})}}}
  if(!n){const [dw,dh]=D.mide('dunas'),H1=60*e;for(const k of [0,1])D.sp('dunas',k?965:315,gy-1,{h:H1,ay:1,sx:672/(dw*H1/dh),voltea:!!k,al:.92});
   // la caravana, por su camino libre entre la rosca y las palmeras: van repartidos, asi siempre estan los tres
   const d=camino(D),e1=e*(at?1:1.12);[['elefante',0,138,70],['camello',1,130,63],['caballo',2,121,66]].forEach(q=>{const v=D.mod(d+(2-q[1])*CARR/3+118,CARR),X=790+v*.965,al=D.sv(v/40)*D.sv((CARR-v)/44),pz=gy-19*e,h=q[2]*e1;D.sombra(X,pz,h*.68,.8*al);bestia(D,q[0],X,pz,h,d/(q[3]*e1)+q[1]*.31,al);
    if(uc<4.8){const f=Math.sin(D.PI*uc/4.8)*al;for(let j=0;j<5;j++){const t=D.mod(D.t*1.5+j*.2+q[1]*.1,1);D.luz(X-(20+44*t)*e,pz-(3+20*t)*e,(8+16*t)*e,'240,204,150',.42*f*(1-t))}for(let j=0;j<4;j++){const t=D.mod(D.t*.7+j*.25+q[1]*.13,1);D.sp('estrellita',X+(D.az(j+q[1]*5)-.6)*80*e,pz-(20+110*t)*e,{h:16*Math.sin(D.PI*t)*e+2,al:f*Math.sin(D.PI*t),giro:t*5+j})}}})}
  D.fila(n?[['mirra',0,0,{pared:1}],['corona0',0,0,{pared:1}],['cofre0',0,0,{pared:1}],['zapatos',0,0,{pared:1}],['rosca',0,0,{pared:1}],['corona1',0,0,{pared:1}],['incienso',0,0,{pared:1}]]:
   [['palmeras',58,168,{lejos:1}],['palmeras',1222,182,{lejos:1,voltea:true}],['incienso',196,124,{luces:[[.5,.62,34,'255,140,60',.5,'vela']]}],['cofre'+ab,CX,128],['mirra',432,120],['zapatos',540,80,{sombra:.85}],['rosca',676,102,{sombra:.8}]]);
  if(!n){// el humo del incienso
   const I=(DECO.puntos('incienso')||[[.5,.2]])[0],iy=gy-(1-I[1])*124*e;for(let i=0;i<3;i++){const t=D.mod(D.t*.16+i/3,1);D.sp('humo',196+10*Math.sin(D.t*.7+i*2)*t,iy-4*e-34*t*e,{h:(46+54*t)*e*(1+.25*D.golpe),ay:1,al:.62*Math.sin(D.PI*t),voltea:i%2===1})}
   if(ue<3.6){const f=D.sv(ue/.4)*D.sv((3.6-ue)/.6),Y=gy-72*e;D.luz(CX,Y,120*e*f,'255,206,96',.75*f*(.9+.1*Math.sin(D.t*9)));D.luz(CX,Y-30*e,40*e*f,'255,240,190',.6*f,96*e*f);tesoro(D,CX,Y,ue-.18,30,560*e,760*e,[16*e+3,25*e+3],3.2,96,D.veces('elige')*7,gy+2)}}
  if(at)D.suelo('arena',{n:2,sobra:20,alto:.68})},
 delante(D){if(D.modo!=='normal'||!D.portada)return;const q=D.portada,u=D.hace('elige');tesoro(D,q[0],q[1]-92,u,16,300,420,[15,22],1.5,140,D.veces('elige')*7)},
 // la estrella guia chiquita en la esquina del disco elegido: da un giro y destella cuando se mueve la eleccion
 elegido(D,a,b,m){const k=D.lim(m*9)*Math.exp(-Math.min(m,9)*1.7);guia(D,a+8,b+2,44+16*k,D.sv(m/.9)*D.PI/2+.10*Math.sin(D.t*.9),1)}
})}
// con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
{const f=DECO.F.reyes,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.56*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
