// DIA DE LAS MADRES (10 de mayo). La moneda: el ramo de en medio, que esta en boton, se abre en flor. Elegir: de la portada sale una lluvia de petalos y rositas. Cambia la cancion: un liston de raso va cayendo en ondas por la orilla de la mesa y se amarra con monos. La musica: las perlas brillan en ola, de los graves a los agudos.
{
const FILA=[['jarron',64,164,{pared:1}],['taza',172,62],['regalo',262,104,{pared:1}],['tetera',376,92],['pastel',496,144,{pared:1}],['ramo0',640,180,{pared:1}],['marco',778,136,{pared:1}],['taza',876,58,{voltea:true}],['joyero',970,104,{pared:1}],['regalo',1090,96,{voltea:true}],['jarron',1216,164,{pared:1,voltea:true}]];
// el ramo: 0 en boton, 1 a medio abrir, 2 en flor; se queda abierto 14 s y se vuelve a cerrar despacio
const abierto=D=>{const u=D.hace('moneda');return u<.10?0:u<.95?2*D.sv((u-.10)/.85):u<14?2:u<17?2*(1-D.sv((u-14)/3)):0};
const vapor=(D,x,y,h,i,al)=>{for(let k=0;k<2;k++){const u=D.mod(D.t*.16+k*.5+i*.37,1);D.sp('vapor'+((i+k)%2),x+(6*Math.sin(D.t*.6+i+k*2)+22*D.racha(x)*u)*D.e,y-h*.42*u,{h:h*(.75+.5*u),ay:1,al:Math.sin(D.PI*u)*al,sx:1+.6*u,voltea:k==1})}};
// los petalos y rositas que salen de la portada al elegir: suben por atras de ella y caen por delante. cual: 0 los que van por atras, 1 los que ya caen
const lluvia=(D,cual)=>{const P=D.portada,u=D.hace('elige'),at=D.modo==='atraccion';if(u>4.6||!(P||!at))return;const ex=D.modo==='extendido',ch=!at&&!ex,L=P&&!ex?P[2]:210,X=ex?300:P?P[0]:640,T=ex?D.y0-20:P?P[1]-L/2:690,n=ex?40:ch?26:58;
 for(let i=0;i<n;i++){const v=u-.034*i;if(v<0||v>2.9)continue;const cae=at&&v>.55?1:0;if(cae!==cual)continue;const q=D.az(i*3.3+D.veces('elige')*5),w=D.az(i*5.7),kk=v/2.9,la=(i%2?1:-1)*(.06+.94*q),x=X+la*(ex?300:ch?170:330)*(1-Math.exp(-v*1.5))+18*Math.sin(v*2.6+i)*D.lim(v*2),y=T+10-(ex?330:ch?120:150)*(.5+.6*w)*(1-Math.exp(-v*3.4))+(ex?40+22*w:ch?34:84+56*w)*v*v,al=D.lim(v*8)*D.lim((1-kk)*3)*(ch||(cae&&x>X-L/2&&x<X+L/2+110)?1:Math.max(0,D.z(x,Math.min(y,D.y0-40),30)));if(al<=.03)continue;
  const h=(26+24*D.az(i*2.1))*(ch?.75:1);if(i%4===2)D.sp('rosita',x,y,{h:h*1.2,giro:v*1.6*(q-.5)+i,al});else D.vuelta('petalo',6,v*(.6+.7*q)+q,x,y,{h,al,giro:v*1.5*(q-.4)+i})}};
DECO.fecha('madres',{pie:11,nombre:'Día de las Madres',dias:'10 de mayo',aurora:['255,150,178','255,176,140','255,236,226','150,206,150'],
 dice:{moneda:'El ramo de en medio se abre en flor',elige:'De la portada sale una lluvia de pétalos y rositas',cambia:'Un listón de raso adorna la orilla de la mesa, onda por onda, y se amarra con moños',musica:'Las perlas brillan en ola, siguiendo la música',viste:'Encaje, hilos de perlas y rositas en las orillas de las barras, los botones y las portadas'},
 viste:{arriba:{img:'perlacap',alto:34,sube:.70,en:{get barra(){return DECO.modo==='extendido'?1.12:.70},buscar:.58,panel:.53,lista:.80,boton:.66,tarjeta:.62,pastilla:.38,marco:.80,casilla:.45,cubo:1.18,letras:.48}},abajo:{img:'encaje',alto:34,sube:.04,en:{buscar:.46,letras:.42,boton:.56,lista:.8,panel:.44,cubo:1.24}},esquina:{img:'esquina',tam:96,ax:.36,ay:.38,cuales:[0],en:{lista:.95,panel:.80}}},
 gorro:{img:'gorro',alto:.74,dy:.36},onda:['#ff8fb0','#fff0ea'],cabeza:{img:'rosita',alto:28,dy:0,luz:'255,170,190'},
 alVestir(D,t,a,b,w,h){if(t==='cubo')D.sp('esquina',a-3,b-3,{h:90*(.86+.14*D.sv(D.qui)),ax:.46,ay:.44,al:D.sv(D.qui)});
  // un brillo que corre por el hilo de perlas de las orillas
  if(t==='barra'||t==='letras'||t==='buscar'||t==='lista'||t==='cubo'){const n=w>900?3:w>400?2:1;for(let i=0;i<n;i++){const u=D.mod(D.t*.10+i/n+(t.length*.13),1);D.luz(a+w*(.03+.94*u),b+(t==='barra'?6:-3),13,'255,240,232',.85*Math.sin(D.PI*u)*(D.suena?.45+.75*D.b[Math.min(7,Math.floor(u*8))]:.7),7)}}},
 arriba(D){const A={amp:2.4,n:14},w=D.W/2+10,e=D.modo==='atraccion'?1:.86,[fw,fh]=D.mide('rama'),h=w*fh/fw,um=D.hace('moneda'),uc=D.hace('cambia');for(const k of [0,1]){const o={...A,fase:k*2,voltea:!!k},a=k?D.W-w:0;D.ondea('rama',a,-60,w,o);
   // las perlas brillan en ola: cada tramo de la pantalla es una banda; al echar la moneda, una ola grande
   (DECO.puntos('rama')||[]).forEach((p,i)=>{const u=k?1-p[0]:p[0],X=a+u*w,Y=-60+p[1]*h+D.olaY(u,o),q=X/D.W,ol=um<3?D.ola(um-.3,Math.abs(q-.5)*2,1.1,.16):0,v=D.suena?Math.pow(D.b[Math.min(7,Math.floor(q*8))],1.3)*(.55+.45*Math.sin(D.t*3-q*14+i)):.5*Math.pow(.5+.5*Math.sin(D.t*1.1-q*9+i*.7),4),z=Math.min(1,v+ol);if(z>.06)D.luz(X,Y,11+9*z,'255,232,224',.85*z)})}
  const c=(n,x,y,l,h,am=.05)=>D.cuelga(n,x,y,l,{h:h*e,hilo:'#f3c9b4',fase:x*.013,amp:am*(1+3*Math.exp(-Math.max(0,uc-.3-x/D.W)*1.6)*(uc>.3+x/D.W?1:0))});
  c('gota',112,100,34,66);c('ramito',206,92,34,92);c('tarjeton',336,98,34,76);c('gota',452,96,42,66);c('gota',828,96,42,66);c('tarjeton',944,98,34,76);c('ramito',1074,92,34,92);c('gota',1168,100,34,66);
  // el camafeo grande de en medio
  const g=.020*Math.sin(D.t*1.2)+.012*D.viento*D.racha(640)+.05*Math.exp(-uc*1.1)*Math.sin(uc*5),L=e<1?60:74,H=182*e,X=640-Math.sin(g)*L,Y=L*Math.cos(g)-4;D.luz(X,Y+58*e,52*e,'255,190,190',.20+.3*(D.suena?D.golpe:.3));D.sp('camafeo',X,Y,{h:H,ay:.46,giro:g*1.4});const u=D.mod(D.t*.22,1);if(u<.5)D.luz(X-46*e+184*e*u,Y-20*e+30*u,34*e,'255,250,244',.5*Math.sin(D.PI*u*2))},
 vuela(D){D.cae({s:['petalo'],cuadros:6,n:16,tam:[14,28],vel:28,gira:.32,mece:36,sem:3});D.chispas({n:4,c:['255,226,220','255,244,232'],r:15})},
 abajo(D){const at=D.modo==='atraccion',ab=abierto(D),um=D.hace('moneda'),ra=FILA[5];
  lluvia(D,0);
  // el ramo que se abre
  const k0=Math.floor(Math.min(1.999,ab)),f=ab-k0,F=FILA.slice();const pop=um<2.2?1+.12*Math.sin(D.PI*D.lim((um-.1)/.9))+.035*Math.exp(-um*2.2)*Math.sin(um*13):1;F[5]=[ab>=1.5?'ramo2':ab>=.5?'ramo1':'ramo0',ra[1],ra[2]*pop*(1+.03*ab),ra[3]];
  if(at||D.modo==='extendido'){if(um<5)D.luz(640,D.y0-122*D.e,96*D.e,'255,190,200',.7*Math.exp(-um*.9)*D.lim(um*5))}
  D.fila(F);
  if(um<2.8&&D.modo!=='normal')for(let i=0;i<30;i++){const v=um-.30-.018*i;if(v<0||v>2)continue;const q=D.az(i*2.9+D.veces('moneda')*3),an=(-90+(q-.5)*200)*D.PI/180,R=(100+120*D.az(i*4.1))*D.e*(1-Math.exp(-v*2.6)),x=640+Math.cos(an)*R*2.3,y=D.y0-122*D.e+Math.sin(an)*R*.62+44*v*v,al=D.lim((2-v)*1.6)*Math.max(0,D.z(x,y,14));if(al<.03)continue;if(i%3===0)D.sp('perla',x,y,{h:13+5*q,al});else D.vuelta('petalo',6,v+q,x,y,{h:22+14*q,al,giro:v*2+i})}
  // en la pared, por atras de los titulos: con la moneda florecen rosas grandes sobre la barra, una tras otra
  if(D.modo==='normal'&&um<4)for(let i=0;i<11;i++){const x=1222-116*i,v=um-.09*i;if(v<0||v>2.8)continue;const k=D.sv(v/.5)*(1-D.sv((v-2.2)/.6)),b=1+.18*Math.sin(D.PI*D.lim(v/.7));D.luz(x,D.y0-20,23*k,'255,170,190',.55*k);D.sp(i%3===1?'monito':'rosita',x,D.y0-(i%3===1?12:20),{h:(i%3===1?50:44)*k*b,giro:1.2*(1-k)*(i%2?1:-1)})}
  D.suelo('piso',{n:2,alto:.72,sobra:3,baja:14});
  if(D.modo!=='normal'){vapor(D,168,D.y0-(11+56)*D.e,54*D.e,1,.55);vapor(D,880,D.y0-(11+52)*D.e,50*D.e,2,.5);vapor(D,330,D.y0-(11+74)*D.e,40*D.e,4,.4)}
  // el liston que adorna la mesa: cae onda por onda de izquierda a derecha, cada onda se amarra con su mono; al final se suelta y se va igual. En «ahora suena» y en la pared no cabe la onda (ahi hay letras): van los monos, amarrados uno tras otro sobre la orilla de la barra
  const c=D.hace('cambia');if(c<5.4){const n=5,an=D.W/n,ti=i=>D.sv((c-.05-.24*i)/.42)*(1-D.sv((c-3.7-.16*i)/.5)),ca=c-.05;
   if(at)for(let i=0;i<n;i++){const k=ti(i);if(k<=.02)continue;const x=(i+.5)*an,y=D.y0+9,reb=1+.16*Math.exp(-(ca-.24*i-.40)*3)*Math.sin((ca-.24*i-.40)*11)*(ca-.24*i>.40?1:0);D.sp('feston',x,y,{h:an/258*78*1.02,sy:k*reb,ay:.10,sx:.35+.65*k})}
   const m=at?n+1:9;for(let i=0;i<m;i++){const v=ca-(at?.24*i-.02:.13*i),k=D.sv(v/.30)*(1-D.sv((c-(at?3.7:2.9)-(at?.16:.09)*i)/.45));if(k<=.02)continue;const x=at?i*an:D.W*(i+.5)/m,b=1+.25*Math.exp(-v*4)*Math.sin(v*14),h=(at?62:D.modo==='extendido'?50:44)*k*b;D.sp('monograndote',at?D.lim(x,34,D.W-34):x,at?D.y0+16:D.y0-(D.modo==='extendido'?16:14),{h,giro:.10*Math.sin(D.t*2+i)*Math.exp(-v*.8)+(1-k)*.8*(i%2?1:-1)})}}},
 // lo que cae por delante de la portada
 delante(D){if(D.modo==='atraccion')lluvia(D,1)},
 // en la pared: un monito con su perla cuelga de la esquina del disco elegido
 elegido(D,a,b,m){const k=Math.max(0,1-m/1.4),g=.09*Math.sin(D.t*1.5)+.5*k*Math.sin(m*9);D.sp('monito',a+16,b+2,{h:66,ay:.22,giro:g});D.luz(a+16-Math.sin(g)*36,b+36,12,'255,240,232',.4+.5*D.golpe)}
});
}
// con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
{const f=DECO.F.madres,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.56*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
