// DIA DE MUERTOS. Moneda: una chispa sale de la portada y prende una veladora mas del altar. Elegir: brotan cempasuchiles alrededor de la portada. Cambia la cancion: el camino de petalos se ilumina de lado a lado. Musica: las calaveritas bailan y abren la quijada con el bajo.
{
const FL=['flor','flor2','flor'],AX=1016,AH=180;
// donde quedo cada veladora del altar (9) en la rocola
const velas=D=>{const h=AH*D.e,w=h*248/209,B=D.y0+2-D.pie*D.e;return (DECO.puntos('altar')||[]).map(p=>[AX+(p[0]-.5)*w,B-(1-p[1])*h])};
const prendidas=D=>Math.min(9,3+D.veces('moneda'));
const flama=(D,x,y,h,i,al)=>{const v=D.b[i%8]||0,k=(.78+.55*v)*(1+.10*Math.sin(D.t*9+i*2.3)+.06*Math.sin(D.t*15.7+i));D.sp('flama',x,y,{h:h*k,ay:.92,sx:1/Math.sqrt(k),giro:.10*Math.sin(D.t*3.1+i)+.10*D.viento,al:al==null?1:al,crudo:true});return k};
// una calaverita con su quijada suelta: brinca y la abre con el bajo
const cala=(D,v,x,y,h,o)=>{const g=D.golpe*(D.suena?1:.0)+(D.suena?.25*(D.b[2]||0):.10*Math.max(0,Math.sin(D.t*1.7+x))),q={h,...o};D.sp('quijada'+v,x,y+h*.085*g,q);D.sp('calavera'+v,x,y,q)};
// petalos que salen, caen al camino y ahi se quedan un momento
const llueven=(D,a,b,u,o)=>{if(u<0||u>o.dur)return;const g=430;for(let i=0;i<o.n;i++){const q=(o.sem||0)+i*4.13,an=(-90+(D.az(q)-.5)*o.abre)*D.PI/180,v=o.v*(.4+.6*D.az(q+1)),h=o.tam[0]+(o.tam[1]-o.tam[0])*D.az(q+2),vy=-Math.sin(an)*v,vx=Math.cos(an)*v,F=o.piso-7*D.az(q+3),t1=(vy+Math.sqrt(vy*vy+2*g*Math.max(1,F-b)))/g,c=Math.min(u,t1),X=a+vx*c+8*Math.sin(c*6+q),Y=b-vy*c+.5*g*c*c;D.vuelta('petalo',4,c*2.2+D.az(q+4),X,Y,{h:h*D.lim(u*8),al:D.lim((o.dur-u)*1.8),giro:q+c*2,sy:c<t1?1:.6})}};
// en la pared, con la moneda: junto a los creditos se van prendiendo veladoras, una tras otra
const prenden=(D,u)=>{if(u>3.9)return;D.luz(1195,948,95,'255,186,84',.8*D.lim(u*8)*D.lim((1.7-u)*1.2),34);for(let i=0;i<6;i++){const x=882-56*i,s=D.sv((u-.05*i)/.22)*D.sv((3.9-u-.05*i)/.35),p=D.sv((u-.30-.20*i)/.22),y=985;if(s<=0)continue;D.sp(i%2?'veladora2':'veladora',x,y,{h:46*s,ay:.96});if(p>0){const c=Math.max(0,1-(u-.3-.2*i)/.9),k=flama(D,x,y-37*s,(19+10*c)*p*s,i);D.luz(x,y-44*s,(24+26*c)*s,'255,180,80',(.60*k+.4*c)*p)}}};
DECO.fecha('muertos',{pie:8,nombre:'Día de Muertos',dias:'1 y 2 de noviembre',aurora:['255,142,20','156,62,226','246,44,152','255,208,92'],
 dice:{moneda:'Una chispa sale de la portada y prende otra veladora del altar',elige:'Brotan cempasúchiles alrededor de la portada',cambia:'El camino de pétalos se ilumina de lado a lado y el aire mueve el papel picado',musica:'Las calaveritas bailan y abren la quijada con el bajo; cada llama sigue la música',viste:'Betún de azúcar con gragea en las orillas, flecos de papel picado y una monarca posada'},
 viste:{arriba:{img:'betun',alto:29,sube:.56,en:{barra:.84,buscar:.66,panel:.57,lista:.9,boton:.68,tarjeta:.62,pastilla:.48,marco:.82,casilla:.54,cubo:1.15,letras:.52}},abajo:{img:'flecos',alto:27,sube:.04,en:{buscar:.54,letras:.52,boton:.54,panel:.56,cubo:1.1}}},
 gorro:{img:'gorro',alto:.98,dy:.60,dx:0,giro:.05},onda:['#ff8f1a','#f43a9a','#a44ae0'],cabeza:{img:'calaverita',alto:36,dy:-3,luz:'255,190,90'},
 arriba(D){const e=D.modo==='atraccion'?1:.88,w=D.W/2+26,uc=D.hace('cambia'),raf=Math.exp(-uc*1.1),A={amp:1.8+7*raf,n:12};
  // las hojas de papel picado, cada una con su vaiven y su dobles
  const P=['papela','papelb','papelc','papeld'];for(let i=0;i<10;i++){const x=i<5?56+121*i:D.W-56-121*(9-i),u=x<D.W/2?x/w:(D.W-x)/w,s=i*1.9,ai=.05+.05*D.viento+.22*raf,g=ai*(.7*Math.sin(D.t*1.35+s)+.8*D.racha(x)),y=10+20*Math.sin(D.PI*u)+D.olaY(u,{...A,fase:x<D.W/2?0:2});
   D.sp(P[(i*3)%4],x,y,{h:106*e,ay:0,giro:g,sy:1+(.03+.10*raf)*Math.sin(D.t*2.3+s)+.05*D.golpe*(i%2?1:-1)})}
  // lo que cuelga entre hoja y hoja
  const am={amp:.05+.16*raf},cu=(x,l,h,v)=>{const q=D.cuelga('quijada'+v,x,24,l,{h:h*e,hilo:'#ffe9c8',fase:x,...am,gira:1});if(D.lis>=1&&x>290&&x<990)return;const g=D.golpe*(D.suena?1:0);D.sp('calavera'+v,q[0]-Math.sin(q[2])*-h*.05*g,q[1]-h*.05*g*e,{h:h*e,ay:0,giro:q[2]})};
  cu(117,118,66,'a');cu(1163,118,66,'b');
  for(const [x,n,l] of [[238,2,112],[359,3,104],[921,3,104],[1042,2,112]])for(let k=0;k<n;k++)D.cuelga(FL[(k+n)%3],x,24,l+k*26*e/(D.modo==='extendido'?.5:1),{h:(30-4*k)*e,hilo:k==n-1?'#ffcf7a':0,fase:x,...am,ay:.5});
  D.ondea('guirnalda',0,-30,w,A);D.ondea('guirnalda',D.W-w,-30,w,{...A,fase:2,voltea:true});
  // la calavera grande de en medio, entre dos flores
  const b=.03*Math.sin(D.t*1.1)+.03*D.golpe*(Math.floor(D.t*1.5)%2?1:-1);for(const s of [-1,1])D.sp('flor',640+s*50*e,16*e,{h:62*e,giro:s*.4+b});cala(D,'a',640,60*e,124*e,{giro:b});for(const s of [-1,1])D.sp('flor2',640+s*30*e,8*e,{h:44*e,giro:-s*.5+b});D.sp('flor',640,2*e,{h:52*e,giro:b})},
 vuela(D){
  D.cae({s:['petalo'],cuadros:4,n:17,tam:[14,26],vel:30,gira:.5,mece:36,sem:3});
  // las monarcas que llegan estos dias
  if(D.modo!=='normal')for(let i=0;i<4;i++){const a=D.t*(.13+.03*i)+i*1.9,x=D.W*(.5+.50*Math.sin(a)),y=(D.modo==='atraccion'?[238,760,252,784][i]:[120,600,110,585][i])+26*Math.sin(a*3.1+i)+8*Math.sin(D.t*2.2+i),al=D.z(x,y,34);D.vuelta('monarca',6,D.t*(1.5+.3*i)+i*.3,x,y,{h:36+6*(i%3),al,giro:.35*Math.cos(a)*(i%2?1:-1)+.12*Math.sin(D.t*1.3+i)})}},
 // cuando sale «Lo mas pedido», la fila del piso se hace chica (como si se hiciera para atras) para no quedar bajo el quinto renglon
 abajo(D){const k=D.chica?1:1-.62*D.sv(D.lis||0),e=D.e,p=D.pie;D.e=e*k;D.pie=p/k;this.piso(D);D.e=e;D.pie=p},
 piso(D){let ip=0;const at=D.modo==='atraccion',W=D.W,uc=D.hace('cambia'),um=D.hace('moneda'),e=D.e,B=D.y0+2-D.pie*e,ba=D.suena?1:.35,vai=(f)=>.035*ba*Math.sin(D.t*2.6+f)+.03*D.golpe*(Math.floor(D.t*2)%2?1:-1),br=1+.035*D.golpe,S={sombra:0},nor=D.modo==='normal',salto=nor&&um<2.4?q=>-.55*Math.sin(D.PI*D.lim((um-q*.13)/.45)):()=>0;
  D.fila([['tumba',92,96,{lejos:1,...S}],['iglesia',226,156,{lejos:1,pared:1,...S,luces:[[.5,.80,26,'255,176,70',.5,'vela']]}],['tumba',402,86,{lejos:1,voltea:true,pared:1,...S}],['tumba',1218,96,{lejos:1,voltea:true,...S}],
   ['florero',326,84,{...S}],['florero',588,92,{pared:1,...S}],['altar',AX,AH,{sombra:0,pared:1}],['florero',1166,88,{voltea:true,...S}],
   ['charro',694,144,{...S,giro:vai(0),sy:br,pared:1}],['catrina',818,154,{...S,giro:vai(1.8),sy:br,pared:1}],['copal',500,64,{...S,pared:1}],['pan',446,32,S]].map(q=>{if(nor&&q[3].pared){q[3]={...q[3],baja:salto(ip++)}}return q}));
  if(D.modo!=='normal'){
   // el humo del copal sube y se deshace
   for(let i=0;i<5;i++){const u=D.mod(D.t*.20+i/5,1),x=500+(14*Math.sin(u*5+D.t*.5)*u+30*D.viento*u*u)*e,y=B-(54+104*u)*e;D.sp('humo',x,y,{h:(20+46*u)*e,al:.55*Math.sin(D.PI*Math.min(1,u*1.05+.02)),giro:i+u*1.5})}
   D.luz(500,B-50*e,18*e,'255,120,40',.5*D.late('vela',1));
   // calaveritas del piso: bailan
   [['a',156,70,0],['b',38,58,2],['b',902,56,1],['a',1246,66,3]].forEach(([v,x,h,f])=>{const y=B-(h*.48+(D.suena?9*Math.abs(Math.sin(D.t*3.1+f))*(.3+.7*D.golpe):0))*e;cala(D,v,x,y,h*e,{giro:.12*ba*Math.sin(D.t*3.1+f)})});
   // veladoras sueltas en el camino, siempre prendidas: cada una con su banda
   [[104,40],[272,36],[372,38],[548,36],[640,40],[756,36],[1196,38]].forEach(([x,h],i)=>{const o=D.ola(uc,x/W,.62,.10);D.sp(i%2?'veladora2':'veladora',x,B+1,{h:h*e,ay:.96});const y=B-h*.80*e,k=flama(D,x,y,(19+9*o)*e,i);D.luz(x,y-7*e,(17+12*o)*e,'255,176,74',.62*k)});
   // el altar: las veladoras que ya prendieron las monedas
   const V=velas(D),n=prendidas(D),O=[1,3,6,0,4,7,2,5,8],nueva=um<900&&D.veces('moneda')<=6?O[n-1]:-1,todas=D.veces('moneda')>6;V.forEach((p,i)=>{const j=O.indexOf(i);if(j>=n)return;const nu=i===nueva,q=nu?D.sv((um-.55)/.35):1;if(q<=0)return;const c=nu?Math.max(0,1-(um-.55)/1.6):todas?Math.max(0,1-um/1.8):0,ol=D.ola(uc,p[0]/W,.62,.10),k=flama(D,p[0],p[1],(15+15*c+7*ol)*e*q,i+3);D.luz(p[0],p[1]-6*e,(15+46*c+8*ol)*e,'255,180,80',(.55*k+.5*c)*q)});if(um>.5&&um<2.4)D.luz(AX,B-AH*.45*e,118*e,'255,170,70',.65*Math.sin(D.PI*D.sv((um-.5)/1.9)),88*e);
   // la chispa que sale de la portada y la prende
   if(um<3&&V.length){const p=V[nueva<0?1:nueva],P=D.portada,x0=P[0]+P[2]*.55,y0=D.modo==='extendido'?D.y0-6:P[1]+P[2]*.35,k=D.sv(um/.6);if(um<.75)for(let i=9;i>=0;i--){const q=Math.max(0,k-i*.032),x=D.mez(x0,p[0],q),y=D.mez(y0,p[1]-6*e,q)-150*e*Math.sin(D.PI*q),f=D.lim((.75-um)*7);D.luz(x,y,(i?24-1.8*i:38)*(.6+.4*e),i<3?'255,236,170':'255,170,60',(1-.09*i)*f);if(i%2)D.vuelta('petalo',4,um*3+i*.3,x+7*Math.sin(i*3+um*9),y+9*Math.cos(i*2+um*7)+3*i,{h:(17-i*.6)*(.5+.5*e),giro:i+um*5,al:f})}
    llueven(D,p[0],p[1]-8*e,um-.55,{n:18,v:250*e+40,tam:[13*(.5+.5*e),23*(.5+.5*e)],dur:2.4,abre:210,sem:D.veces('moneda')*7,piso:D.y0-(at?6:18)})}}
  D.suelo('suelo',{n:2,alto:.95});
  // el camino se ilumina de lado a lado
  if(uc<2.9){const p=uc*.62-.10,nm=D.modo==='normal',f2=D.lim((2.9-uc)*1.6);D.luz(p*W,B-2*e,(nm?70:118),'255,190,80',.95*f2,nm?20:44*e);for(let i=0;i<8;i++){const k=(i+.5)/8,q=p-k;if(q>-.02)D.luz(k*W,B+(nm?0:4*e),nm?70:92,'255,150,40',.75*f2*Math.min(1,(q+.02)*8)*Math.exp(-q*1.9),nm?9:19*e)}const NP=nm?34:58;for(let i=0;i<NP;i++){const k=(i+.5)/NP,u=(uc-(k+.10)/.62)/(1+.35*D.az(i*3.3+5));if(u>0&&u<1.1){const s=i*3.3,x=k*W+(D.az(s)-.4)*110*u,y=B-6*e-(170+170*D.az(s+1))*(nm?.22:e)*u*(1-u/1.12)*1.9;D.vuelta('petalo',4,u*2+D.az(s),x,y,{h:(nm?12:20)+(nm?6:11)*D.az(s+2),giro:u*4+s,al:D.lim((1.1-u)*3)})}}}},
 // cempasuchiles que brotan alrededor de la portada: salen, abren, se quedan y sueltan sus petalos
 delante(D){if(D.modo==='normal')prenden(D,D.hace('moneda'));const u=D.hace('elige');if(u>3.6||!D.portada)return;const P=D.portada,ex=D.modo==='extendido',nor=D.modo==='normal',hx=ex?131:nor?104:262,hy=ex?95:nor?100:212,t0=nor?28:ex?33:55,L=[];
  // ramos en las esquinas y flores salteadas en las orillas, unas grandes y otras chicas
  const pon=(x,y,k)=>L.push([P[0]+x*hx*(ex&&x>.4?.90:1),P[1]+y*hy*(ex&&x>.4&&y>0?.80:1),k]),sem=D.veces('elige')*7;for(const [sx,sy] of nor?[[-1,-1],[1,-1]]:[[-1,-1],[1,-1],[-1,1],[1,1]]){const m=ex&&sx>0?.55:1;[[0,0,1.30],[.17,-.03,.92],[-.02,.20,.96],[.30,.02,.66],[.01,.36,.62]].forEach(q=>pon(sx*(1-q[0]*(ex?1.1:1)),sy*(1-q[1]*(ex?1.1:1)),q[2]*m))}
  const F=ex?3:nor?2:4;for(let i=0;i<F;i++){const x=-.52+1.04*(i+.5+.5*(D.az(sem+i)-.5))/F;pon(x,-1+.03*D.az(sem+i+3),.55+.55*D.az(sem+i+5));if(!nor)pon(x+.12,1-.03*D.az(sem+i+4),.55+.5*D.az(sem+i+6))}for(let i=0;i<2;i++){const y=-.32+.62*i+.2*(D.az(sem+i+9)-.5);pon(-1,y,.75+.35*D.az(sem+i));pon(1,y+.1,(ex?.5:.8)+.2*D.az(sem+i+2))}
  // primero las ramitas, luego las flores
  L.forEach(([x,y],i)=>{if(i%3||ex&&x>P[0]+60)return;const k=D.sv((u-.05-.012*i)/.4)*D.lim((3.15-u)/.4);if(k>0)D.sp('ramita',x,y,{h:t0*1.05*k,ay:.72,giro:Math.atan2(x-P[0],-(y-P[1])*1.2)+.3*(D.az(i)-.5),al:Math.min(1,k*3)})});
  L.forEach(([x,y,k],i)=>{const s=i*2.7+D.veces('elige'),r=u-.06*((i*7)%L.length)*.55;if(r<=0)return;const q=r/.55,cr=q<1?1-Math.pow(1-q,3)*Math.cos(q*5):1,fin=D.lim((3.0+.02*i-u)/.5),h=t0*k*(.82+.4*D.az(s))*cr*(.25+.75*fin);if(fin<=0)return;D.sp(q<.45?'boton':FL[i%3],x+4*(D.az(s+1)-.5),y+4*(D.az(s+2)-.5),{h,giro:(D.az(s+3)-.5)*2+.5*(1-Math.min(1,q)),al:Math.min(1,r*8)*Math.min(1,fin*2)});
   if(u>2.5&&i%3<2)for(let j=0;j<1;j++){const v=u-2.55-.05*j,f=s+j*5.1;if(v>0)D.vuelta('petalo',4,v*1.6+D.az(f),x+(D.az(f+1)-.5)*70*v+10*Math.sin(v*5+f),y+20*v+120*v*v*(ex?.35:1),{h:(ex||nor?14:24),al:D.lim((3.55-u)*2)})}})},
 // lo muy propio: una monarca se posa en BUSCAR y otra donde se escribe; flores cosidas en las esquinas
 alVestir(D,t,a,b,w,h){if(t==='lista'&&b+h<880)D.tira('flecos',a+10,b+h-0.9,w-20,21.6);const mo=(x,y,s,f)=>D.sp('monarca'+[1,2,3,2,1,0][Math.floor(D.mod(D.t*(D.mod(D.t+f,7)<1.2?1.6:.42)+f,1)*6)%6],x,y,{h:s,giro:.25+.05*Math.sin(D.t+f)});
  if(t==='boton'){if(a<500)mo(a+w-16,b+1,32,0)}else if(t==='buscar'){D.sp('flor',a+w-8,b+4,{h:42,giro:.3});D.sp('flor2',a+w-34,b+1,{h:30,giro:1});mo(a+w-62,b-8,34,2)}
  else if(t==='lista'){D.sp('flor',a+w-4,b+2,{h:44,giro:.5});D.sp('flor2',a+w-32,b-4,{h:32});D.sp('flor',a+4,b+h-2,{h:40,giro:1});D.sp('flor2',a+30,b+h+4,{h:28})}else if(t==='panel'){D.sp('flor',a+w-2,b+2,{h:36,giro:.4});D.sp('flor2',a+2,b+h,{h:32,giro:.9})}
  else if(t==='barra'){const y=b-6;for(const s of [0,1]){const x=s?D.W:0,d=s?-1:1;D.sp('flor2',x+d*34,y+2,{h:34,giro:d*.8});D.sp('flor',x+d*6,y,{h:46,giro:d*.4})}}},
 // en la pared: una monarca posada en la esquina del disco elegido; si se mueve la eleccion, vuela y se vuelve a posar
 elegido(D,a,b,m){if(m<1.3){const k=m/1.3;D.vuelta('monarca',6,m*3.2,a+10+30*Math.sin(k*D.PI*2),b+4-34*Math.sin(D.PI*k),{h:52,giro:.5*Math.sin(k*8)})}else D.sp('monarca'+[2,3,3,2,1,1][Math.floor(D.mod(D.t*.38,1)*6)],a+12,b+6,{h:50,giro:-.35+.05*Math.sin(D.t*1.2)})}
});}
