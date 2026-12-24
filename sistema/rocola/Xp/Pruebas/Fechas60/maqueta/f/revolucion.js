// REVOLUCION (20 de noviembre). La estacion del tren en 1910. La moneda: silba la locomotora y echa vapor. Elegir: vuelan los sombreros y caen. Cambia la cancion: el tren sale, cruza la pantalla y vuelve a parar en la estacion. La musica: la chimenea resopla con el bajo.
{const ea=(u,a,b)=>{u=(u-a)/(b-a);u=u<0?0:u>1?1:u;return u*u*(3-2*u)};
// cuanto se ha corrido el tren: arranca hacia la derecha, sale, entra por la izquierda y frena donde estaba
const corre=(u,L)=>u<0||u>4.3?0:u<1.5?L*(u/1.5)**2.2:-L*(1-(u-1.5)/2.8)**2.4;
const EJES=[['loco',0,4.5,2.95,.3844,.9407],['tender',-2.75,1.9,1.9,.5,.9105],['vagon',-5.5,3.5,2.1,.5,.9524],['plataforma',-8.63,2.75,1.75,.5,.957]];
const RU=[[-.72,.42],[.14,.42],[1.24,.23],[2.0,.23],[-3.41,.23],[-2.99,.23],[-2.51,.23],[-2.09,.23],[-6.68,.23],[-6.16,.23],[-4.84,.23],[-4.32,.23],[-9.59,.23],[-9.11,.23],[-8.15,.23],[-7.67,.23]];
DECO.fecha('revolucion',{pie:17,nombre:'Revolución',dias:'20 de noviembre',aurora:['214,60,44','244,214,150','58,158,104','240,170,70'],
 dice:{moneda:'Silba la locomotora y echa una nube de vapor que corre por el andén; las barras también sueltan la suya',elige:'Vuelan los sombreros de palma y vuelven a caer',cambia:'El tren arranca, cruza la pantalla y regresa a la estación',musica:'La chimenea resopla con el bajo y las ruedas llevan el compás',viste:'Las barras son la vía del tren con sus topes, flecos de rebozo y esquinas de fierro'},
 viste:{arriba:{img:'via',alto:27,get sube(){return DECO.D.modo==='buscador'?.30:.52},en:{barra:.92,buscar:.47,panel:.43,lista:.80,boton:.58,tarjeta:.48,pastilla:.42,marco:.74,casilla:.46,cubo:.96,letras:.52}},abajo:{img:'fleco',alto:44,sube:.05,en:{buscar:.44,letras:.54,boton:.42,lista:.58,panel:.50,cubo:.76}},esquina:{img:'escuadra',tam:44,ax:.045,ay:.045,al:.95,en:{lista:.95,panel:.80,buscar:.62,tarjeta:.50,boton:.52,letras:.46}}},
 gorro:{img:'sombrero',alto:1.02,dy:.44,giro:.08},onda:['#d8453a','#f4e2b6','#c98a34'],cabeza:{img:'mini',alto:38,dy:-8,luz:'255,206,120'},
 alVestir(D,t,a,b,w,h){const um=D.hace('moneda'),uc=D.hace('cambia');
  if(um<1.9&&{buscar:1,lista:1,panel:1,boton:1,barra:1,cubo:1}[t]){const A=t==='barra'?0:a,W=t==='barra'?D.W:w;for(let i=0;i<4;i++){const v=um-.16*(i>>1)-.1,u=v/1.4;if(u<=0||u>=1)continue;const s=i%2;D.sp('humo'+s,A+(s?W-10:10)+(s?1:-1)*(-6+26*u)*(t==='barra'?-1:1),b-8-34*u-6*(i>>1),{h:(30+58*u)*(t==='cubo'?1.5:1),al:.95*(1-u)*(t==='cubo'?D.qui:1),giro:u*(s?1:-1)})}}
  // en la pared silba tambien la pastilla de los creditos
  if(t==='barra'&&D.modo==='normal'&&um<1.9)for(let i=0;i<9;i++){const u=(um-.09*i)/1.05;if(u>0&&u<1)D.sp('humo'+i%2,1196+(i-4)*17+(i-4)*16*u,b+22-34*u,{h:20+38*u,al:1.0*(1-u)**1.1,crudo:1,giro:u+i})}
  // un trencito cruza por encima de la barra al cambiar la cancion (donde no se ve el grande)
  const T=w>600&&{lista:34,panel:22}[t];if(T&&uc<3.4){const p=uc/3.2,X=a+w*p,S=T/2.95;if(p<1)for(const [n,o,fw,fh,ax,ay] of [['mini',0,4.5,2.95,.3844,.9407],...EJES.slice(1)]){const x=X+o*S;if(x>a+S&&x<a+w-S)D.sp(n,x,b-T*.30,{h:fh*S,ax,ay,al:Math.min(1,(x-a)/60,(a+w-x)/60)})}if(p>.02&&p<.98)for(let i=0;i<3;i++){const q=D.mod(D.t*1.4+i/3,1);D.sp('humo'+(i%2),X+1.7*S-46*q,b-T*1.15-14*q,{h:8+18*q,al:.7*(1-q)})}}},
 arriba(D){const at=D.modo==='atraccion',e=at?1:.86,W=D.W,w=W/2+26,um=D.hace('moneda'),uc=D.hace('cambia'),y0=at?14:8,K=w/6.9,A={amp:1.8+5*(uc<6?Math.exp(-uc*1.2):0),n:12},pita=um<5?Math.exp(-um*.9):0;
  const kx=x=>x<W/2?x/w:1-(x-(W-w))/w,cy=x=>{const k=kx(x),s=k*6.9-3.45;return y0+(.44-(.36-.50*(1-(s/3.45)**2)))*K+D.olaY(k,{...A,fase:x<W/2?0:2})};
  // ristras y mazorcas, colgadas del alero por detras del papel
  const c=(n,x,y,l,h,o)=>D.cuelga(n,x,y,l,{h:h*e,hilo:'#c79a5b',gr:1.6,...o});
  for(const s of [0,1]){const X=x=>s?W-x:x,b=i=>D.suena?D.b[s?7-i:i]*.10:0,la=(l,m)=>at?l:2*m;c('ristra',X(161),20,la(96,84),104,{amp:.05+b(0)+.25*pita,ay:.02});c('mazorcas',X(at?333:376),20,la(134,112),72,{amp:.05+b(2)+.2*pita,ay:.03});c('ristra',X(505),20,la(90,78),92,{amp:.05+b(3)+.25*pita,ay:.02})}
  // la soga con papel picado y paliacates: cada quien se mueve por su cuenta
  const Q=['pic1','pal0','pic0','pal1','pic2','pal0'];for(let i=0;i<12;i++){const j=i<6?i:11-i,n=Q[j],x=i<6?118+i*86:W-118-(11-i)*86,p=n[2]==='c',r=D.racha(x),d=Math.max(0,1-Math.abs(uc*620-x-120)/260)*(uc<3?1:0),g=.032*r+.16*d*Math.sin(D.t*11+i)+.03*pita*Math.sin(D.t*9+i);
   D.sp(n,x,cy(x)-1,{h:(p?96:88)*e,ay:p?.05:.06,giro:g,sx:1-.09*Math.abs(Math.sin(D.t*.8+i*1.7))-.15*d})}
  for(const k of [0,1])D.ondea('soga',k?W-w:0,y0,w,{...A,fase:k*2,voltea:!!k});
  for(const k of [0,1]){const h=w*.58/6.9*(at?1:.86);D.sp('alero',k?W-w:0,-6,{w,ax:0,ay:0,sy:at?.76:.70})}
  // los faroles de la via: rojo y verde
  for(const k of [0,1]){const X=k?W-46:46,b=D.suena?D.b[k?5:1]:.3;D.cuelga(k?'farolverde':'farolrojo',X,24*e,2,{h:118*e,ay:.02,hilo:0,fase:k*1.6,amp:.05+.30*pita,vel:1.3+3*(pita>.05?1:0),gira:1.2});D.luz(X,(24+61)*e,(30+12*b)*e,k?'80,255,150':'255,90,60',.50+.45*b+.4*pita)}
  // el reloj de la estacion da la hora de verdad; las manecillas dan dos vueltas al cambiar la cancion
  const re=164*e,s=re/3.0,Y=-10+1.74*s,hr=D.hora==null?10.2:D.hora,m=hr%1+2*ea(uc,0,2.6);D.sp('reloj',W/2,-10,{h:re,ay:0});D.sp('hora',W/2,Y,{h:.86*s,ay:.767,giro:2*Math.PI*(hr+12*ea(uc,0,2.6))/12});D.sp('minuto',W/2,Y,{h:1.1*s,ay:.818,giro:2*Math.PI*m})},
 // el tren: x es donde queda el eje de la locomotora, y la corona del riel, S puntos por unidad
 tren(D,x,y,S,dx,vel,al=1){const um=D.hace('moneda'),g=D.golpe,mo=Math.abs(vel)>4,oy=mo?.8*Math.sin(D.t*31):-.9*g,o0=x+dx+(mo?0:2*g);
  for(const [n,o,fw,fh,ax,ay] of EJES){const X=o0+o*S;if(X<-2.4*S||X>D.W+2.6*S)continue;D.sp(n,X,y+oy*(o?.6:1),{h:fh*S,ax,ay,al})}
  for(const [o,r] of RU){const X=o0+o*S;if(X<-20||X>D.W+20)continue;D.sp(r>.3?'rueda':'ruedita',X,y-r*S,{h:(r>.3?1:.52)*(r/(r>.3?.47:.235))*S,giro:(dx+(mo?0:2*g))/(r*S),al})}
  const th=(dx+(mo?0:2*g))/(.42*S)+.6,bx=o0-.29*S+.20*S*Math.cos(th),by=y-.42*S+.20*S*Math.sin(th);D.sp('biela',bx,by,{h:.24*S,al});
  // faro, vapor y humo
  const F=[o0+2.24*S,y-1.79*S],pi=um<2.4?1:0;D.luz(F[0],F[1],(15+4*g)*S/47+(pi?26*Math.exp(-um*1.6):0),'255,232,170',.9);
  const cx=o0+1.72*S,cy=y-2.52*S,n=mo?9:6;for(let i=0;i<n;i++){const u=D.mod(D.t*(mo?1.1:.55)+i/n,1),dr=Math.max(-420,Math.min(420,vel*u*.9)),Y=cy-u*62*S/47-8*Math.sin(u*3);D.sp('humo'+(i%2),cx-dr-u*(12+30*D.viento)-6*Math.sin(u*5+i),Y,{h:(13+36*u)*S/47,al:al*(1-u)**1.2*Math.min(1,u*7)*(mo?.95:.82+.30*g),giro:u*1.4+i})}
  // la moneda: el silbato arriba y, abajo, los cilindros echan una nube que corre por el anden
  if(pi){for(let i=0;i<8;i++){const u=um-i*.13;if(u<=0||u>=1)continue;const X=o0+.32*S+10*Math.sin(i*2+u*4),Y=y-2.15*S-(80*u+26*Math.sqrt(u))*S/47;D.sp('humo'+(i%2),X,Y,{h:(18+70*u)*S/47,al:(1-u)**1.1*D.z(X,Y-20*u,24),crudo:1,giro:u+i})}
   if(um<2.6)for(let i=0;i<13;i++){const u=(um-.06-.07*i)/1.5;if(u<=0||u>=1)continue;const k=D.az(i*3.1),s=i%4===3?1:-1,X=o0+(1.5-.5*k)*S+s*(s>0?70:120+420*k)*Math.sqrt(u)*S/47,Y=y-(.22+.70*k*u)*S-16*u;D.sp('humo'+((i+1)%2),X,Y,{h:(36+(74+44*k)*Math.sqrt(u))*S/47,al:Math.min(1,u*9)*(1-u)**.9,crudo:1,giro:u*s-i})}}},
 // un sombrero que vuela dando vueltas: sale de y0, sube H y cae otra vez ahi
 vuelo(D,x,x2,y,H,u,h,T=1.5){if(u<0||u>T)return;const p=u/T;D.sp('volado'+Math.floor(D.mod(p*8*1.5+.5,8))%8,D.mez(x,x2,p),y-4*H*p*(1-p),{h,giro:.5*Math.sin(p*6)})},
 vuela(D){const F=DECO.F.revolucion,u=D.hace('elige');if(u<3)if(D.modo==='atraccion'){F.vuelo(D,250,150,330,190,u,92);F.vuelo(D,330,356,330,226,u-.22,104,1.6);F.vuelo(D,410,540,330,186,u-.44,92)}else if(D.modo==='extendido'){F.vuelo(D,60,120,D.y0+10,300,u,76,1.8);F.vuelo(D,130,60,D.y0+10,220,u-.35,64,1.6)}
  D.chispas({n:4,c:['255,206,120','255,240,210'],r:22})},
 abajo(D){const at=D.modo==='atraccion',W=D.W,e=D.e,y0=D.y0,uc=D.hace('cambia'),ue=D.hace('elige'),F=DECO.F.revolucion;
  if(D.modo==='normal'){D.fila(['organo','guitarra','estacion','huacal','tinaco','maguey','lechera'].map(n=>[n,0,1,{pared:1}]));if(uc<4){const S=15;F.tren(D,D.mez(-40,W+190,uc/3.8),y0,S,0,360)}return}
  D.fila([['molino',618,148,{lejos:1,sombra:0,al:1-(D.lis||0)}],['tinaco',958,172,{lejos:1,sombra:0,al:1-(D.lis||0)}],['organo',66,112,{sombra:0}],['estacion',392,152,{sombra:0}]]);
  for(const [n,x,h,v] of [['maguey',160,70,0],['organo',1224,84,1],['maguey',640,48,1]])D.sp(n,x,y0-(D.pie-2)*e,{h:h*e,ay:1,voltea:!!v});
  const mo=[618,y0+2-(D.pie+7)*e-(3.24+.05)/3.5*148*e];D.sp('aspas',mo[0],mo[1],{h:62*e,giro:D.t*(.8+1.4*D.viento)+6.283*ea(uc,0,2.4),al:.85*(1-(D.lis||0))});
  for(const p of DECO.puntos('estacion')||[]){const h=152*e,w=h*4.7/2.85;D.luz(392+(p[0]-.5)*w,y0-(D.pie+1)*e-(1-p[1])*h,34*e,'255,184,86',.42*D.late('vela',p[0]*9))}
  // lo que espera en el anden
  for(const [n,x,h,g] of [['lechera',246,42,0],['guitarra',578,92,.16],['huacal',540,46,0]])D.sp(n,x,y0-(D.pie-3)*e,{h:h*e,ay:1,giro:g});
  F.vuelo(D,541,541,y0-(D.pie+39)*e,120*e,ue-.15,64*e);if(ue<.15||ue>1.65)D.sp('sombrero',541,y0-(D.pie+33)*e,{h:36*e,ay:1,giro:ue<2.4?.10*Math.exp(-(ue-1.65)*3)*Math.sin((ue-1.65)*16):0});
  D.suelo('balasto',{n:2,sobra:6,alto:.86});
  const S=47*e,x=1262-2.66*S,dx=corre(uc,1420),v=(corre(uc+.02,1420)-corre(Math.max(0,uc-.02),1420))/.04;F.tren(D,x,at?y0-27:y0-13,S,dx,uc>4.3||Math.abs(v)>5000?0:v)},
 // el sombrero colgado en la esquina del marco: se mece al mover y brinca al pedir la cancion
 elegido(D,a,b,m){const k=Math.max(0,1-m/1.3),u=D.hace('elige');if(u<1.3){DECO.F.revolucion.vuelo(D,a+18,a+18,b+6,74,u,62,1.3);return}D.sp('sombrero',a+18,b+14,{h:40,ay:.86,giro:-.30+.04*Math.sin(D.t*1.5)+.42*k*Math.sin(m*12)})}
})}
// con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
{const f=DECO.F.revolucion,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.64*q);D.pie=p*(1+.6*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
