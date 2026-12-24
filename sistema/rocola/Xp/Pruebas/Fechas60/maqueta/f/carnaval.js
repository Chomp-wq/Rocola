// CARNAVAL. La moneda: el antifaz grande guina y los lanzaconfeti truenan. Elegir: un abanico de plumas se abre detras de la portada. Cambia la cancion: serpentinas desde las esquinas. La musica: tocan la tambora y las maracas.
{
const CF=['cf','ct','ca','cm'],PL=['plumaf','plumaa','plumat'];
// el tocado de comparsa que se levanta detras de una portada: (a,b) es la mitad de su orilla de arriba, w su ancho, h lo que asoma. Los del centro salen primero
const tocado=(D,a,b,w,h,u,n=5)=>{const c=(n-1)/2;for(const j of [...Array(n).keys()].sort((p,q)=>Math.abs(q-c)-Math.abs(p-c))){const d=(j-c)/c,t=u-.10*Math.abs(j-c),k=t<=0?0:t<2.7?1-Math.exp(-t*6)*Math.cos(t*9):1-D.sv((t-2.7)/.45);if(k<=.02)continue;const H=h*(1.12-.14*d*d),g=.52*d*Math.min(1.1,k)+.025*Math.sin(D.t*2.4+j*1.3);D.sp(j%2?'ramo1':'ramo0',a+d*w*.44,b+4+H*(1-k),{h:H,ay:1,giro:g,voltea:j>c})}};
// lo que brinca: sale de (a,b), cae, bota en el piso F y se queda un momento. tam es el lado (cada cosa guarda su forma); z(X,Y) lo apaga al llegar a un texto
const bota=(D,s,a,b,F,u,o)=>{const d=o.dur;if(u<0||u>=d)return;const n=Math.round(o.n*Math.min(1,D.cuota+.2)),k=o.k||1,g=o.g*k,z=o.z||((X,Y)=>D.z(X,Y,14));for(let i=0;i<n;i++){const q=(o.sem||0)+i*4.13,c=s[i%s.length],[fw,fh]=D.mide(o.cuadros?c+0:c),an=(-90+(D.az(q)-.5)*o.abre)*D.PI/180,v=o.v*k*(.45+.55*D.az(q+1)),h=(o.tam[0]+(o.tam[1]-o.tam[0])*D.az(q+2))*k*Math.sqrt(fh/fw),f=F-h*.35-(i%4)*2*k;let vy=Math.sin(an)*v,t=u,Y0=b,X=a+Math.cos(an)*v*Math.min(u,1.5)*(1-.16*Math.min(u,1.5)),Y=f,en=1;for(let r=0;r<3;r++){const w=Math.sqrt(Math.max(0,vy*vy+2*g*(f-Y0))),t1=(w-vy)/g;if(t<t1){Y=Y0+vy*t+.5*g*t*t;en=0;break}t-=t1;vy=-w*.42;Y0=f}const op={h,al:D.lim((d-u)/(d*.25))*D.lim(u*14)*z(X,Y),giro:(en&&o.plano?0:Math.min(u,1.3)*7*(D.az(q+4)-.5)+q)};if(o.cuadros)D.vuelta(c,o.cuadros,(en?0:u*(1+D.az(q+3)))+D.az(q),X,Y,op);else D.sp(c,X,Y,op)}};
const vaiven=(D,q,d)=>{const u=D.hace(q);return u>=d?0:D.sv(u/.45)*D.sv((d-u)/.5)};
DECO.fecha('carnaval',{pie:9,nombre:'Carnaval',dias:'Martes de carnaval',aurora:['255,40,150','20,200,215','255,200,40','140,60,235'],
 dice:{moneda:'El antifaz grande guiña y truenan los lanzaconfeti',elige:'Un tocado de plumas se levanta detrás de la portada',cambia:'Vuelan serpentinas desde las esquinas; en la pared bajan entre los discos',musica:'La tambora y las maracas tocan con la canción',viste:'Boa de plumas y collares en las barras, plumas en los botones, penacho en la estrella'},
 // LO QUE YA EXISTE: una boa de plumas con su collar se acuesta sobre las barras y las portadas; abajo cuelgan collares con piedras; volutas de oro en las esquinas; una pluma en cada boton; la cancion avanza con un antifaz
 viste:{arriba:{img:'boacap',alto:28,sube:.66,en:{barra:1.02,buscar:.49,panel:.44,lista:.9,boton:.58,tarjeta:.58,pastilla:.40,marco:.72,casilla:.46,cubo:1,letras:.52}},abajo:{img:'colgantes',alto:34,sube:.10,en:{buscar:.44,letras:.50,lista:.72,panel:.44,cubo:.8}},esquina:{img:'voluta',tam:62,al:.95,en:{get barra(){return DECO.D.modo==='extendido'?0:1},lista:.85,panel:.60,buscar:.54}}},
 gorro:{img:'penacho',alto:1.42,dy:.50},onda:['#ff3fa0','#ffd034','#25d3e0','#a066ff'],cabeza:{img:'mascarita',alto:25,dy:-1,luz:'255,120,200'},
 arriba(D){const at=D.modo==='atraccion',e=at?1:.86,w=D.W/2+26,sac=Math.exp(-D.hace('cambia')*1.8),A={amp:2.6+12*sac,n:14},um=D.hace('moneda');
  // plumas que salen de las dos esquinas, detras de la boa
  for(const k of [0,1])for(let i=0;i<2;i++){const g=[2.10,2.72][i],gi=(k?-1:1)*(g+.05*D.racha(k*1200+i*60)+.03*Math.sin(D.t*1.3+i));D.sp(PL[i*2],k?D.W+10:-10,-14+6*i,{h:[182,168][i]*e,ay:1,giro:gi,voltea:!!k})}
  for(const k of [0,1]){const a=k?D.W-w:0,o={...A,fase:k*2,voltea:!!k};D.ondea('boa',a,-32,w,o);const [fw,fh]=D.mide('boa'),h=w*fh/fw;
   (DECO.puntos('boa')||[]).forEach((p,i)=>{const u=k?1-p[0]:p[0],X=a+u*w,Y=-32+p[1]*h+D.olaY(u,o),ol=D.ola(um-.25,X/D.W);D.luz(X,Y,9+15*ol,i%3==1?'255,235,190':'255,170,220',.20+.9*ol+.35*D.golpe*D.az(i+k*20))})}
  const c=(n,x,y,l,h,o)=>D.cuelga(n,x,y,l,{h:h*e,ay:.56,hilo:'#e6c05a',gira:1.2,...o});
  for(const [n,x,l] of [['mascturq',135,96],['mascrombo',410,88],['mascfuc',870,88],['mascturq',1145,96]])c(n,x,48+(x>400&&x<900?20:0)+D.olaY(x<640?x/w:1-(x-640)/w,A),at?l:l*1.7,72);
  // el antifaz grande: cuelga del centro y guina cuando cae la moneda
  const g=um<2.4?.10*Math.sin(um*9)*Math.exp(-um*1.6):0,H1=206*e,W1=H1*4.4/3.5,cx=D.W/2,Y0=-26*e;D.sp('granmascara',cx,Y0,{h:H1,ay:0,giro:g+.012*Math.sin(D.t*.9)});
  const p=DECO.puntos('granmascara')||[];if(p.length&&um<1.5){const q=p[1],X=cx+(q[0]-.5)*W1,Y=Y0+q[1]*H1,k=Math.sin(D.PI*Math.min(1,um/.75))**2;D.luz(X,Y,64*k,'255,245,215',k);D.luz(X,Y,96*k,'255,250,230',k,2.4);D.luz(X,Y,2.4,'255,250,230',k,70*k);const r=D.sv(um/1.2);D.luz(cx+(r-.5)*W1*.9,Y0+H1*(.72-.10*r),30,'255,255,255',.55*Math.sin(D.PI*r))}
  D.luz(cx,Y0+(p[2]?p[2][1]:.6)*H1,16,'140,245,255',.35+.6*D.golpe);
  // al guinar, su penacho sacude papelitos que llueven a los dos lados (se apagan antes de los textos)
  if(um<3.2)for(let i=0,n=at?36:30;i<n;i++){const q=i*4.13+D.veces('moneda')*11,t=um-.10-.35*D.az(q);if(t<0)continue;const v=(i%2?1:-1)*(90+430*D.az(q+1)),X=cx+(v>0?70:-70)*e+v*t*(1-.13*t),Y=(60+70*D.az(q+5))*e-(60+150*D.az(q+2))*t+(at?270:90)*t*t,al=D.sv((3.2-um)/.7)*(at?D.z(X,Y,46):D.sv((230-Y)/60));D.vuelta(CF[i%4],6,t*(.9+D.az(q+3))+D.az(q),X,Y,{h:17+16*D.az(q+4),al,giro:t*3*(D.az(q+6)-.5)+q})}
  // serpentinas que lanzan desde las esquinas cuando cambia la cancion
  const u=D.hace('cambia');if(u<2.8)for(let i=0;i<9;i++){const n=D.veces('cambia')*5,z=D.az(i*2.7+n),de=i%2,t=u-.42*D.az(i*1.9+n);if(t<=0)continue;const vx=(de?-1:1)*(210+400*z),vy=40+150*D.az(i+4+n)-90*z,X=(de?D.W+10:-10)+vx*t*(1-.12*t),Y=(24+46*D.az(i+8)+vy*t+62*t*t)*(at?1:.62),an=Math.atan2(vy+124*t,vx*(1-.24*t)),l=Math.min(1,.10+t*1.25),al=D.sv((2.8-u)/.8)*(at?Math.min(D.z(X,Y),D.z(X-(de?-110:110),Y+10)):D.sv((176-Y)/44));D.sp(['serpf','serpt','serpa'][i%3],X,Y,{w:(190+90*z)*e,ax:1,sx:l,giro:an+.16*Math.sin(t*5+i),al})}},
 vuela(D){const P=D.portada,ue=D.hace('elige');D.cae({s:CF,cuadros:6,n:30,tam:[9,17],vel:44,gira:.55,mece:20,sem:3});D.cae({s:PL,n:5,tam:[44,72],vel:17,mece:62,gira:0,sem:40});D.chispas({n:3,c:['255,120,200','120,240,250','255,225,120'],r:24});
  if(ue<3.6&&P&&D.modo==='atraccion')tocado(D,P[0],P[1]-P[2]/2,D.cu?D.cu[2]:P[2],100,ue);
  // en la pared las serpentinas bajan por los pasillos que dejan los discos
  const uc=D.hace('cambia');if(uc<3.2&&D.modo==='normal')[14,222,430,638,846,1054,1266].forEach((X,i)=>{const t=uc-.5*D.az(i*2.3+D.veces('cambia'));if(t<=0)return;const Y=60+(330+90*D.az(i+5))*t;D.sp(['serpf','serpt','serpa'][i%3],X+3*Math.sin(t*6+i),Y,{w:210,giro:D.PI/2,sy:.52+.10*Math.sin(t*7+i),al:1.8*D.lim((D.y0+60-Y)/90)*D.sv((3.2-uc)/.5)})})},
 abajo(D){const um=D.hace('moneda'),b=D.b,g=D.golpe,ma=(i,s)=>.20*s+.24*(D.suena?1:.25)*Math.min(1,b[i])*Math.sin(D.t*19+i),re=um<.5?Math.sin(D.PI*um/.5):0,v=i=>.022*Math.sin(D.t*1.1+i)+.03*(D.suena?b[i]:0)*Math.sin(D.t*3+i);
  D.fila([['carro',1010,165,{lejos:1,luces:0}],
   ['jarron',58,166,{pared:1,giro:v(0),voltea:true}],['maraca',138,86,{giro:ma(6,-1)}],['maracb',150,92,{giro:ma(5,1),pared:1}],['tambora',262,134,{pared:1,sy:1-.035*g}],['trompeta',380,142,{pared:1,giro:.012*Math.sin(D.t*2)}],['bufon',480,74],
   ['canon',592,92,{pared:1,sy:1-.16*re}],['mascpie',690,150,{pared:1}],['joyas',762,42],['maraca',838,88,{giro:ma(5,-1)}],['maracb',850,82,{giro:ma(6,1)}],
   ['bufon',1132,66],['canon',1168,84,{sy:1-.16*re,voltea:true}],['jarron',1226,166,{pared:1,giro:v(2)}]].map(v=>[v[0],v[1],v[2],{sombra:D.modo==='normal'?0:.5,...v[3]}]));
  // la tambora: el mazo se apoya a un lado y le pega con el bajo
  if(D.modo!=='normal'){const h=78*D.e,X=262+62*D.e,Y=D.y0-2;D.sp('mazo',X,Y,{h,ay:.96,giro:.34-.62*(D.suena?D.sv(g*1.3):.0)});if(g>.2)D.luz(262-8*D.e,Y-52*D.e,46*D.e,'255,200,150',.35*g);
   const w=168*4.3/3.3*D.e;(DECO.puntos('carro')||[]).forEach((p,i)=>D.luz(1010+(p[0]-.5)*w,D.y0+2-14*D.e-(1-p[1])*168*D.e,(i>14?16:9)*D.e+6*D.ola(um,.79),['255,220,150','255,150,210','150,240,250'][i%3],.55*D.late('foco',i*1.4)))}
  D.suelo('monton',{n:2,alto:.66});
  // los lanzaconfeti
  if(um<2.4&&D.modo!=='normal'){for(const [x,s,v] of [[592,1,720],[1168,-1,640]]){const X=x+s*22*D.e,Y=D.y0-80*D.e;D.luz(X,Y,110*(1-um/2.4),'255,235,190',um<.35?.9*(1-um/.35):0);bota(D,CF,X,Y,D.y0-4*D.e,um,{n:s>0?26:20,cuadros:6,v:v*.80,k:D.e,tam:[16,30],dur:2.8,abre:150,g:980,plano:1,sem:x+D.veces('moneda')*7})}}},
 // de cerca: una pluma en cada boton (se mece y se eriza al mover); en «ahora suena» el abanico se abre detras de la portada chica; con la moneda corre un brillo por los collares
 alVestir(D,t,a,b,w,h){if(t==='boton'){const de=a>600,s=de?1:-1,g=s*(1.02+.10*D.racha(a)+.05*Math.sin(D.t*1.7+a)+.12*Math.exp(-D.hace('mueve')*3)*Math.sin(D.t*18));D.sp(de?'plumat':'plumaf',de?a+w-9:a+9,b+h*.62,{h:de?52:62,ay:1,giro:g,voltea:!de})}
  const um=D.hace('moneda');if(um<1.6&&(t==='barra'||t==='letras'||t==='buscar'))for(let i=0;i<14;i++){const X=a+w*(i+.5)/14,o=D.ola(um,D.lim(X/D.W),.95,.09);if(o>.05)D.luz(X,b,26,['255,170,220','160,240,250','255,230,150'][i%3],.8*o)}
  // en la pared, con la moneda, unos papelitos saltan de atras de la pastilla de los creditos
  if(t==='barra'&&D.modo==='normal'&&um<1.5)D.estalla(CF,1196,b+26,um,{n:34,cuadros:6,v:300,g:430,tam:[11,18],abre:176,dur:1.4,sem:D.veces('moneda')*7});
  if(t==='barra'&&D.modo==='extendido'&&D.hace('elige')<3.6){const P=D.portada;tocado(D,P[0]-6,P[1]-P[2]/2+2,P[2]*.84,54,D.hace('elige'),5)}},
 // en la esquina del disco elegido: un abanico chico que se cierra al mover y se vuelve a abrir, con su antifaz
 elegido(D,a,b,m){const k=D.sv(m/.55),e=vaiven(D,'elige',2),sp=64+40*e;for(let i=0;i<5;i++){const j=[0,4,1,3,2][i],g=(192+(j-2)*sp/4*k+2*Math.sin(D.t*2+j)+10*Math.exp(-m*2)*Math.sin(m*14))*D.PI/180;D.sp(PL[j%3],a+15,b+20,{h:52+8*e,ay:1,giro:g})}D.sp('mascarita',a+20,b+16,{h:26,giro:-.30+.22*Math.exp(-m*3)*Math.sin(m*20)});
  // al pedirla, un antifaz con su tocado de plumas se le planta enfrente al disco y suelta papel
  const u=D.hace('elige');if(u<2.5){const X=a+113,Y=b+122,q=k=>{const t=u-k;return t<=0?0:u<2.1?1-Math.exp(-t*6)*Math.cos(t*9):1-D.sv((u-2.1)/.35)},r=q(0),p=q(.12);D.estalla(CF,X,Y-20,u-.25,{n:20,cuadros:6,v:270,g:380,abre:320,dur:1.6,tam:[9,15],sem:D.veces('elige')*3});for(const j of [-1,1,0])if(p>.03)D.sp(j?'ramo1':'ramo0',X+j*32,Y-6+Math.abs(j)*10,{h:74*p,ay:1,giro:j*.72*p,voltea:j>0});if(r>.03)D.sp('mascfuc',X,Y,{h:72*r,giro:.05*Math.sin(u*9)})}}
})}
// con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
{const f=DECO.F.carnaval,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.62*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
