// SANTA CRUZ (3 de mayo), el dia de los albaniles: la obra de fiesta. La moneda: suben los cohetes de vara y truenan en flor. Elegir: florecen la cruz y la orilla de la portada. Cambia la cancion: una ola acomoda la hilada de ladrillos, la garrucha sube su cubeta y la revolvedora da vueltas. La musica: cada foco de obra es una parte de la cancion.
{const VA=(q,d,n)=>{let u=q;return u>=0&&u<d?n*2*Math.PI*(u/=d,u*u*(3-2*u)):0},pop=(u,d=.55)=>{if(u<=0)return 0;u/=d;return u>=1?1:1+2.4*(u-1)**3+1.4*(u-1)**2};
// la ola que levanta ladrillos: x de 0 a 1, u segundos desde que empezo; devuelve cuanto va brincando (0 a 1)
const brinco=(u,k)=>{const v=(u-.15-k*1.5)/.5;return v>0&&v<1?Math.sin(Math.PI*v):0};
DECO.fecha('santa_cruz',{get pie(){return DECO.D.modo==='atraccion'?27:15},nombre:'Santa Cruz',dias:'3 de mayo',aurora:['234,40,140','255,200,60','40,166,240','255,132,44'],
 dice:{moneda:'Suben los cohetes de vara y truenan en forma de flor',elige:'Florecen la cruz y toda la orilla de la portada',cambia:'Una ola acomoda la hilada de ladrillos, la garrucha sube la cubeta y da vueltas la revolvedora; en la pared caen ladrillos y se apilan',musica:'Cada foco de la obra prende con una parte de la canción',viste:'Hilada de tabique con mezcla fresca, flecos de papel crepé y ramos en las esquinas'},
 viste:{arriba:{img:'hilada',alto:29,get sube(){return DECO.D.modo==='buscador'?.34:.55},en:{get barra(){return DECO.D.modo==='buscador'?.72:.90},buscar:.54,panel:.52,lista:.80,boton:.58,tarjeta:.48,pastilla:.42,marco:.72,casilla:.44,cubo:.92,letras:.50}},abajo:{img:'crepe',alto:44,sube:.05,en:{buscar:.44,letras:.38,boton:.40,lista:.56,panel:.46,cubo:.74}},esquina:{img:'esquina',tam:62,ax:.253,ay:.253,cuales:[0,1],en:{lista:1,panel:.80,buscar:.66,tarjeta:.50,letras:.54,cubo:1.1}}},
 alVestir(D,t,a,b,w,h){const um=D.hace('moneda'),uc=D.hace('cambia'),A=t==='barra'?0:a,W=t==='barra'?D.W:w,H={barra:23,buscar:13,panel:13,lista:20,letras:13,cubo:23}[t];
  // al cambiar la cancion los ladrillos brincan y se vuelven a acomodar, con su polvito
  if(H&&uc<2.3&&!(t==='cubo'&&D.qui<.5)){const q0=t==='barra'&&D.modo!=='extendido',n=Math.max(6,Math.round(W/(H*2.55))),q=W/n;for(let i=0;i<n;i++){const k=(i+.5)/n,j=brinco(uc,k),x=A+(i+.5)*q;if(j>.01)D.sp('ladrillo',x,q0?b+H*.18:b-H*.12-j*H*(t==='letras'?.7:1.5),{h:H*1.05,giro:(i%2?1:-1)*(q0?.16:.5)*j});const v=uc-.65-k*1.5;if(v>0&&v<.45&&i%2&&!q0)D.sp('polvo'+(i>>1)%2,x,b-H*.3-8*v,{h:H*(.9+2.4*v),al:.75*(1-v/.45)})}}
  // con la moneda truena una florecita en cada punta
  if(t==='barra'&&D.modo==='normal'&&um<1.8){const v=um-.05,u=v/1.2;if(u>0&&u<1)D.sp('florluz',1196,b+28,{h:150*(1-(1-u)**3),al:(1-u)**.8,suma:1,crudo:1,giro:u*.6});D.estalla(['pe0','pe1','pe2'],1196,b+26,um,{n:26,v:300,g:430,abre:176,dur:1.5,tam:[12,20],cuadros:4})}
  if(um<1.5&&{buscar:1,lista:1,panel:1,boton:1,cubo:1,barra:1}[t])for(const s of [0,1]){const v=um-.55-s*.15,u=v/.9;if(u>0&&u<1)D.sp('florluz',A+(s?W-8:8),b+2,{h:(t==='cubo'?130:t==='boton'?48:66)*(1-(1-u)**3),al:(1-u)**.8,suma:1,crudo:1,giro:s+u*.5})}},
 gorro:{img:'casco',alto:.80,dy:.52,giro:.10},onda:['#f02a8c','#ffd03a','#2ea8ee'],cabeza:{img:'carretilla',alto:37,dy:-10,luz:'255,214,130'},
 arriba(D){const at=D.modo==='atraccion',e=at?1:.84,W=D.W,w=666,um=D.hace('moneda'),uc=D.hace('cambia'),y0=at?17:13,A={amp:2.2+5*(uc<6?Math.exp(-uc*1.3):0),n:14},tr=um>.7&&um<4?.22*Math.exp(-(um-.7)*1.3):0;
  // los focos de obra: ocho, uno por cada parte de la cancion, colgados del andamio
  [[92,66],[208,88],[432,88],[548,62]].forEach(([X,l],i)=>{for(const s of [0,1]){const j=s?7-i:i,b=D.suena?D.b[j]:.30+.25*Math.sin(D.t*1.3-j*.8)**2,x=s?W-X:X,r=D.cuelga('foco',x,at?22:16,at?l:l*2.1,{h:74*e,ay:.17,hilo:'#454b5c',gr:2.2,fase:j*1.3,amp:.05+.05*b+tr,gira:1.1}),k=x>290&&x<990?1-D.lis:1;D.luz(r[0]-Math.sin(r[2])*30*e,r[1]+38*e,(15+23*b)*e,'255,206,120',(.30+.95*b)*k)}});
  // la plomada y la cuchara
  D.cuelga('plomada',at?320:374,20,at?100:200,{h:72*e,ay:.09,hilo:'#f4f4f0',gr:1.4,amp:.035+tr,gira:1});D.cuelga('cuchara',at?W-320:W-374,20,at?82:176,{h:96*e,ay:.03,hilo:'#d9b77a',gr:1.8,amp:.045+tr,gira:1});
  // las guirnaldas de papel crepe
  for(const k of [0,1])D.ondea('guia',k?W-w+13:-13,y0+2,w,{...A,fase:k*2,voltea:!!k});
  for(const k of [0,1])D.sp('andamio',k?W-W/4:W/4,-9,{w:W/2+4,ay:0,sy:at?.88:.76,voltea:!!k});
  for(const k of [0,1])D.cuelga(k?'cascoam':'cascoaz',k?W-44:44,16,at?8:6,{h:80*e,ay:.09,hilo:0,amp:.06+tr,fase:k*2,gira:1.2});
  // la garrucha: la soga corre, la rueda gira y la cubeta de flores sube y baja
  const r=25*e,cx=W/2-r,cy=48*e,sube=uc<3.4?Math.sin(Math.PI*D.sv(uc/3.4)):0,dl=58*sube*e+2.5*D.golpe,L=at?66:58*e;D.sp('roldana',cx,cy,{h:60*e,giro:dl/r});
  D.cuelga('flor1',cx-r,cy,(at?1:2)*(30*e+dl*.9),{h:26*e,ay:.5,hilo:'#e6c484',gr:2.6,amp:.05,fase:1});D.sp('garrucha',cx,2,{h:80*e,ay:.10});
  D.cuelga('cubeta',W/2,cy,(at?1:2)*Math.max(4,L-dl),{h:114*e,ay:.02,hilo:'#e6c484',gr:3,amp:.035+tr+.05*sube,gira:1.3})},
 // el cohete de vara: sube con su cola de chispas y truena en flor
 cohete(D,x0,x,y,tam,u,sube=.72,h=96){if(u<0||u>2.9)return;const b=D.y0-60*D.e;if(u<sube){const k=1-(1-u/sube)**1.8,X=D.mez(x0,x,k),Y=D.mez(b,y,k),g=Math.atan2(x-x0,b-y);for(let j=0;j<6;j++)D.luz(X-Math.sin(g)*(j*12+h*.1)+3*Math.sin(j*2.3+u*31),Y+j*13+h*.10,19-j*2.2,"255,206,120",1-.13*j);D.sp('cohete',X,Y,{h,ay:.12,giro:g});return}
  const v=u-sube,k=1-Math.exp(-v*4.4),al=D.lim((2.1-v)/1.2)**1.2;if(v<.25)D.luz(x,y,tam*.5,'255,240,220',.85*(1-v/.25));D.sp('florluz',x,y+10*v*v,{h:tam*(.16+.86*k),al,suma:1,crudo:1,giro:x*.01+.25*v});
  if(v>.15)for(let i=0;i<10;i++){const q=D.az(i+x),g=i*.628+x,R=tam*.42*(.6+.5*q)*(1-Math.exp(-v*3)),X=x+R*Math.cos(g)+14*Math.sin(v*3+i),Y=y+R*Math.sin(g)*.8+46*v*v+22*v;D.vuelta('pe'+(i%3),4,v*(1.1+q)+q,X,Y,{h:12+7*q,al:al*D.z(X,Y,30),giro:v*3*(q-.5)+i})}},
 vuela(D){const u=D.hace('moneda'),C=DECO.F.santa_cruz.cohete;D.cae({s:['pe0','pe1','pe2'],cuadros:4,n:12,tam:[11,19],vel:24,gira:.3,plano:.4,sem:9});D.chispas({n:3,c:['255,214,120','255,190,220'],r:20});
  if(u<4.5)if(D.modo==='atraccion'){C(D,1224,1196,262,182,u);C(D,610,606,268,150,u-.35,.8);C(D,50,46,300,170,u-.75)}else if(D.modo==='extendido'){C(D,1206,1232,606,150,u,.5,52);C(D,60,104,380,190,u-.3,.7,58);C(D,80,300,612,130,u-.8,.6,52)}},
 // las flores que brotan por la orilla: (a,b,w,h) la portada; n flores de tamano tam
 florece(D,a,b,w,h,n,tam,u,dur=4.6){if(u<0||u>dur)return;const P=2*(w+h);for(let i=0;i<n;i++){const k=(i+.5)/n;let s,X,Y;/* empieza abajo en medio y sube por los dos lados */s=(k*P+w/2+h+w/2)%P;if(s<w){X=a+s;Y=b}else if(s<w+h){X=a+w;Y=b+s-w}else if(s<2*w+h){X=a+w-(s-w-h);Y=b+h}else{X=a;Y=b+h-(s-2*w-h)}
   const v=u-Math.min(k,1-k)*1.7,q=pop(v,.6)*D.lim((dur-u-.25*D.az(i))/.45),z=D.az(i*3.3);if(q<=.01)continue;D.sp('flor'+(i*2%5),X+(z-.5)*8,Y+(D.az(i+7)-.5)*8,{h:tam*(.78+.44*z)*q*(1+.06*D.golpe),giro:(1-q)*2.2+z*6+.06*Math.sin(D.t*1.2+i)})}},
 delante(D){const u=D.hace('elige'),F=DECO.F.santa_cruz.florece;if(u<4.7)if(D.modo==='atraccion'&&D.cu)F(D,D.cu[0],D.cu[1],D.cu[2],D.cu[3],22,60,u);else if(D.modo==='extendido')F(D,40,781,218,218,14,40,u)},
 abajo(D){const at=D.modo==='atraccion',W=D.W,e=D.e,y0=D.y0,uc=D.hace('cambia'),ue=D.hace('elige'),um=D.hace('moneda'),p=y0+2-D.pie*e;
  if(D.modo==='normal'){const q=uc<4.2?D.lim(uc*4)*D.lim((4.2-uc)/.6):0;D.fila(['cruz','tabiques','revol0','cohetes','carretilla','radio','monton'].map(n=>[n,0,1,{pared:1,al:1-q}]));
   // con la cancion nueva caen ladrillos por los pasillos de la pared y se apilan sobre la barra
   if(q>0)[14,222,430,638,846,1054,1266].forEach((x,i)=>{for(let j=0;j<5;j++){const v=uc-.12-i*.09-j*.24,z=D.az(i*7+j);if(v<=0)continue;const F=y0-1-j*11.4,Y=F-760*Math.max(0,1-(v/.62)**2),c=v>.62?4*Math.sin(Math.min(1,(v-.62)/.16)*Math.PI):0;D.sp('ladrillo',x+(z-.5)*3,Y-c,{h:14,ay:1,al:D.lim((4.2-uc)/.6),giro:v<.62?(z-.5)*5*(1-v/.62):(z-.5)*.08});const w=v-.6;if(w>0&&w<.4)D.sp('polvo'+j%2,x,F-3,{h:14+34*w,al:.8*(1-w/.4)})}});return}
  D.fila([['obra',322,142,{lejos:1,sombra:0}],['monton',58,104,{sombra:0}],['mesa',1078,78,{sombra:.9}]]);
  for(const q of DECO.puntos('obra')||[]){const h=142*e,w=h*5.7/3;D.luz(322+(q[0]-.5)*w,p-7*e-(1-q[1])*h,36*e,'255,190,96',.55*D.late('vela',q[0]*9))}
  D.sp('tabiques',182,p+2,{h:60*e,ay:1});
  // la revolvedora: siempre da vueltas despacito; con la cancion nueva agarra vuelo
  const gi=D.t*.55+(D.suena?.10*D.golpe:0)+VA(uc,3.2,3.2)/1.05,te=uc<3.2?.9*Math.sin(D.t*41)*Math.sin(Math.PI*uc/3.2):0;D.sombra(808,p,96*e,.6);D.vuelta('revol',6,gi,808,p+3+te,{h:112*e,ay:1});
  // los costales y la grabadora, que brinca con el bajo
  D.sombra(938,p,100*e,.6);D.sp('costales',938,p+2,{h:60*e,ay:1});const g=D.golpe;D.sp('radio',934,p-(50+3.2*g)*e,{h:54*e*(1+.03*g),ay:1,giro:.03*Math.sin(D.t*7)*g});
  D.sombra(1206,p,60*e,.6);D.sp('cohetes',1206,p+3,{h:138*e,ay:1,giro:um<.6?.02*Math.sin(D.t*50):0});
  // la cruz florida: sus flores respiran con el bajo; al pedir una cancion se cierran y vuelven a brotar una por una
  const H=(at?170:178)*e,w=H*2.5/3.3,X=620;D.sombra(X,p,84*e,.6);D.sp('cruz',X,p+3,{h:H,ay:1});if(ue<4)D.luz(X,p-H*.62,H*.62,'255,214,170',.5*Math.sin(Math.PI*D.lim(ue/3.6)));
  (DECO.puntos('cruz')||[]).forEach((q,i)=>{const v=ue<9?Math.max(0,1-ue*7)+pop(ue-.18-i*.14,.6):1;if(v>.02)D.sp('flor'+[4,1,2,3,1,4,0,2][i%8],X+(q[0]-.5)*w,p+3-(1-q[1])*H,{h:[34,34,40,24,32,32,46,36][i%8]*e*v*(1+.07*g*(i%2?1:.4)),giro:i*1.3+(1-Math.min(1,v))*2+.05*Math.sin(D.t*.9+i)})});
  D.sombra(500,p,96*e,.6);D.sp('carretilla',500,p+3,{h:62*e,ay:1});
  D.suelo('tierra',{n:2,sobra:4,alto:.78});
  // la hilada de ladrillos de adelante, que se acomoda en ola
  if(at){const n=17,q=W/n;for(let i=0;i<n;i++){const k=(i+.5)/n,j=brinco(uc,k),z=D.az(i*5.1);D.sp('ladrillo',(i+.5)*q,y0-10-j*(46+16*z),{h:q*.94/.81*41.7/76,sy:.88,giro:(z-.5)*.05+(i%2?1:-1)*1.0*j,al:1});const v=uc-.65-k*1.5;if(v>0&&v<.6)D.sp('polvo'+(i%2),(i+.5)*q,y0-14-14*v,{h:34+70*v,al:.8*(1-v/.6)})}}},
 // la plomada que cuelga del marco: se mece al mover, y el marco florece al pedir
 elegido(D,a,b,m){const u=D.hace('elige'),k=Math.max(0,1-m/2.2);DECO.F.santa_cruz.florece(D,a+3,b+3,220,204,16,36,u,3.6);D.sp('plomada',a+12,b+6,{h:74,ay:.0,giro:.04*Math.sin(D.t*1.6)+.75*k*k*Math.sin(m*6.5)});D.sp('flor0',a+12,b+6,{h:36,giro:.5+6.283*(m<.8?D.sv(m/.8):0)})}
})}
// con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
{const f=DECO.F.santa_cruz,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.68*q);D.pie=p*(1+.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
