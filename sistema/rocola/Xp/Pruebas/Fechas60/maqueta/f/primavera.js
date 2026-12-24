// PRIMAVERA (21 de marzo). Moneda: brota y se abre un girasol que se queda en el jardin. Elegir: de atras de la portada sale una parvada de monarcas. Cambia la cancion: una ola de viento acuesta el pasto y se lleva los petalos. La musica: los girasoles cabecean, cada uno con su banda.
{
const ping=(u,n)=>{const v=((u%1)+1)%1*2*(n-1);return Math.round(v>n-1?2*(n-1)-v:v)};
// una mariposa: q 'monarca' (5 cuadros) o 'azulita' (3); al: que tan rapido aletea (0 = posada, abre y cierra despacio)
const mari=(D,q,a,b,h,f,o={})=>{const n=q==='monarca'?5:3;D.sp(q+ping(f,n),a,b,{h,...o})};
// la rafaga de cuando cambia la cancion: va de izquierda a derecha; devuelve cuanto se acuesta lo que esta en a
const soplo=(D,a)=>{const u=D.hace('cambia');if(u>3.4)return 0;const d=u-.15-a/D.W*1.15;return d<0?0:Math.exp(-d*1.9)*Math.sin(Math.min(1,d*5)*1.57)*(1+.35*Math.sin(d*9))};
// cuanto se ve algo que vuela por delante: solo se apaga sobre los textos (la portada si se puede cruzar)
const libre=(D,a,b)=>{const at=D.modo==='atraccion',Q=D.lis>.5?[[60,120,1000,880]]:at?[[616,326,1262,722]]:[[205,90,1275,540],[20,702,240,732],[292,740,640,876],[655,700,1262,1024],[284,980,420,1020]];let v=1;for(const q of Q)v*=D.sv(Math.hypot(Math.max(q[0]-a,0,a-q[2]),Math.max(q[1]-b,0,b-q[3]))/34);return v};
// petalos y florecitas que brincan, caen al pasto, rebotan tantito y ahi se quedan un momento
const sueltan=(D,l,a,b,u,o)=>{if(u<0||u>o.dur)return;const g=620,F0=o.piso;for(let i=0;i<o.n;i++){const q=(o.sem||0)+i*4.13,an=(-90+(D.az(q)-.5)*o.abre)*D.PI/180,v=o.v*(.45+.55*D.az(q+1)),h=o.tam[0]+(o.tam[1]-o.tam[0])*D.az(q+2),vy=-Math.sin(an)*v,vx=Math.cos(an)*v,F=F0-6*D.az(q+3),t1=(vy+Math.sqrt(vy*vy+2*g*Math.max(1,F-b)))/g,c=Math.min(u,t1),d=Math.max(0,u-t1),X=a+vx*(c+.10*(1-Math.exp(-4*d))),Y=d?F-10*Math.abs(Math.sin(d*7))*Math.exp(-4*d):b-vy*c+.5*g*c*c;D.sp(l[i%l.length],X,Y,{h:h*D.lim(u*7),al:D.lim((o.dur-u)*1.8),giro:q+c*5*(D.az(q+4)-.5),sy:d?.6:1})}};
const mece=(D,a,i,k=1)=>.030*D.racha(a)*(.5+.5*D.ca)+.018*Math.sin(D.t*1.3+i*1.9)*D.ca+(D.suena?.055*(D.b[i%8]-.35)*(i%2?1:-1):0)*k+.42*soplo(D,a)*k;
// un girasol parado: tallo y cabeza aparte, para que cabecee con su banda. ab: 0 a 4 (que tan abierto)
const girasol=(D,a,by,h,i,o={})=>{const g=(o.g||0)+mece(D,a,i,.55),ab=o.ab==null?4:o.ab,sy=o.sy==null?1:o.sy;D.sp('tallo',a,by,{h:h*sy,ay:.985,giro:g*.6,voltea:i%2==1,al:o.al});const L=h*sy*.93,X=a+Math.sin(g*.6)*L,Y=by-Math.cos(g*.6)*L,no=D.suena?D.b[i%8]:.3,T=h*(o.t||.60)*(ab===4?1:.86);D.sp('girasol'+ab,X+(o.mira||0)*4,Y+3*no,{h:T*(1+.05*no),giro:g*1.3+.10*Math.sin(D.t*1.1+i)+(D.suena?.16*(no-.4)*(i%2?1:-1):0)+(o.mira||0)*.22,sy:1-.13*no,al:o.al})};
// se abren florecitas alrededor de una pastilla de la barra (la de los creditos con la moneda, la de la cola al elegir)
const brotan=(D,a,b,w,h,u)=>{if(u>3.2)return;const c=['floramarilla','florrosa','florblanca','florfucsia'];for(let i=0;i<9;i++){const k=i/8,v=u-.09*i,s=D.lim(v/.35)*D.lim((3.2-u)/.6);D.sp(c[i%4],a+6+(w-12)*k,b+(i%2?h+1:-1),{h:19*s*(1+.25*Math.sin(D.PI*D.lim(v/.5))),giro:(1-s)*2+i})}};
// en la pared, con la moneda: junto a los creditos se van abriendo girasoles, uno tras otro, y sueltan petalos
const abren=(D,u)=>{if(u>3.4)return;for(let i=0;i<14;i++){const q=i*3.7,d=u-.5-.09*i;if(d<=0||d>1.9)continue;D.vuelta('petalo',6,d*1.3+D.az(q),868-60*(i%5)-(60+110*D.az(q+1))*d,950+22*Math.sin(d*2.4+q),{h:15+9*D.az(q+2),giro:d*2+q,al:D.lim(d*5)*D.lim((1.9-d)*2)})}
 for(let i=0;i<5;i++){const v=u-.16*i,f=D.lim((3.4-u-.08*(4-i))/.45),s=D.lim(v/.3)*f;if(v<=0||s<=0)continue;D.sp('girasol'+Math.floor(D.lim((v-.1)/.6)*4.01),872-62*i,955,{h:(58-4*i)*s*(1+.12*Math.sin(D.PI*D.lim((v-.5)/.4))),giro:(1-D.lim(v/.8))*-1.6+.12*Math.sin(D.t*2+i)})}};
DECO.fecha('primavera',{pie:7,nombre:'Primavera',dias:'21 de marzo',aurora:['255,122,120','120,222,110','255,214,84','120,190,255'],
 dice:{moneda:'Brota un girasol, se abre, suelta flores y se queda en el jardín',elige:'De atrás de la portada sale una parvada de mariposas monarca',cambia:'Una ola de viento acuesta el pasto y se lleva los pétalos',musica:'Los girasoles y los tulipanes cabecean, cada uno con su parte de la música',viste:'Enredaderas con flores crecen en las barras, los botones y las portadas; una mariposa se posa en BUSCAR y una catarina camina por la canción'},
 viste:{arriba:{img:'hiedra',alto:31,sube:.62,en:{barra:.77,buscar:.66,panel:.62,lista:.88,boton:.68,letras:.48,tarjeta:.60,pastilla:.50,marco:.80,casilla:.53,cubo:1}},abajo:{img:'guias',alto:36,sube:.06,en:{buscar:.46,letras:.46,boton:.44,panel:.46,cubo:.86}},esquina:{img:'rincon',tam:74,ax:.22,ay:.24,en:{lista:.95,panel:.7,buscar:.6},cuales:[0,1]}},
 gorro:{img:'corona',alto:.62,dy:.50,giro:.06},onda:['#8fe35c','#58c048','#ffa9c8'],cabeza:{img:'catarina0',alto:25,dy:-7,luz:'255,190,150'},
 alVestir(D,t,a,b,w,h){if(t==='lista'&&b+h<880)D.tira('guias',a+10,b+h-1.6,w-20,27.0);const x=D.t;
  if(t==='boton'&&a<600){const f=D.hace('elige')<1.2||D.hace('mueve')<.5?x*2.6:.12+.10*Math.sin(x*1.5)+(Math.sin(x*.7)>.8?x*1.2%1*.4:0);mari(D,'monarca',a+w-94,b+h*.50,40,f,{giro:.16})}
  else if(t==='boton'){const v=(x*.045)%1,k=v<.5?v*2:2-v*2;D.sp('catarina'+(Math.floor(x*5)%2),a+w-104+34*k,b+h-14,{h:23,voltea:v>=.5})}
  else if(t==='buscar')mari(D,'monarca',a+w-70,b-2,46,.13+.11*Math.sin(x*1.4),{giro:.14});
  else if(t==='lista'){const v=(x*.02)%1,k=v<.5?v*2:2-v*2;D.sp('catarina'+(Math.floor(x*5)%2),a+w*(.15+.7*k),b-12,{h:22,voltea:v>=.5});mari(D,'azulita',a+w-96,b-8,34,.2+.18*Math.sin(x*1.2),{giro:-.1})}
  else if(t==='panel')mari(D,'azulita',a+w-70,b-6,34,.2+.18*Math.sin(x*1.2),{giro:-.1});
  else if(t==='barra'&&D.sinF){brotan(D,1124,931,142,34,D.hace('moneda'));brotan(D,916,931,197,34,D.hace('elige'))}
  else if(t==='cubo'&&D.qui>.02){const k=D.sv(D.qui*1.1),X=a+w*.80;mari(D,'monarca',X+(1-k)*90,b-8-(1-k)*70,62,k<.98?x*3:.12+.11*Math.sin(x*1.6),{giro:.10+(1-k)*.4,al:D.lim(D.qui*3)})}},
 arriba(D){const e=D.modo==='atraccion'?1:.82,w=D.W/2-46,s=Math.exp(-D.hace('cambia')*1.3),A={amp:2.6+13*s,n:14};
  const c=(n,X,y,l,h,o)=>D.cuelga(n,X,y,l,{h:h*e,hilo:0,gira:1.15,amp:.055+.30*s,...o}),m=i=>1+(D.suena?.045*D.b[i]:0);
  c('glicina',262,58,4,150*m(1));c('glicinablanca',352,78,4,122*m(3));c('glicina',446,74,4,134*m(5),{voltea:true});
  c('glicina',838,74,4,134*m(4),{voltea:true});c('glicinablanca',934,78,4,122*m(2));c('glicina',1022,58,4,150*m(6));
  for(const k of [0,1])D.ondea('rama',k?D.W-w-58:58,-24,w,{...A,fase:k*2,voltea:!!k});
  const g=i=>.022*D.racha(i?1200:60)+.02*Math.sin(D.t*.9+i*2)+.07*s*(i?1:-1);
  for(const i of [0,1])D.sp('cascada',i?D.W+4:-4,-14,{h:200*e,ax:.02,ay:.02,voltea:!!i,giro:g(i)});
  D.sp('ramillete',D.W/2,-12,{h:134*e,ay:.12,giro:.016*Math.sin(D.t*1.1)+.05*s})},
 vuela(D){const x=D.t,at=D.modo==='atraccion',y0=D.y0,so=D.hace('cambia');
  D.cae({s:['petalo'],cuadros:6,n:15,tam:[13,27],vel:27,gira:.22,mece:34,sem:5});
  // las semillas de diente de leon, que se las lleva el aire
  for(let i=0;i<Math.round(6*D.cuota);i++){const q=i*7.7,v=9+7*D.az(q),X=D.mod(D.az(q+1)*D.W+x*v*(1+D.viento*.4)+260*(so<3?1-Math.exp(-so*1.4):1),D.W+80)-40,Y=y0-90-D.az(q+2)*(y0-300)+26*Math.sin(x*.4+q);D.sp('vilano',X,Y,{h:26+14*D.az(q+3),giro:.35+.25*Math.sin(x*.7+q),al:.9*D.z(X,Y)})}
  // la rafaga: petalos que cruzan con el viento
  if(so<2.6)for(let i=0;i<Math.round(60*D.cuota);i++){const q=i*3.3+D.veces('cambia')*17,d=so-.5*D.az(q),X=-60+d*(620+420*D.az(q+1)),Y=y0-24-D.az(q+2)**1.3*(at?330:230)-40*Math.sin(d*3+q),o={h:20+20*D.az(q+3),giro:d*3+q,al:D.z(X,Y,30)*D.lim((2.6-so)*2)};if(d>0){if(i%4)D.vuelta('petalo',6,d*1.6+D.az(q),X,Y,o);else D.sp(['florrosa','floramarilla','florblanca'][(i>>2)%3],X,Y,o)}}
  if(D.modo==='normal'){for(let i=0;i<2;i++){const X=D.mod(x*(16+7*i)+i*600,D.W+120)-60,Y=560+150*Math.sin(x*.21+i*3)+30*Math.sin(x*1.3+i);mari(D,'monarca',X,Y,44,x*1.7+i*.4,{giro:.3})}return}
  // las mariposas van de flor en flor: descansan y vuelan a la siguiente
  const P=at?[[66,730],[300,840],[598,762],[760,820],[1000,790],[1216,742],[1250,300],[1120,196],[30,300],[210,214]]:[[66,560],[250,622],[470,640],[760,630],[1010,606],[1216,560],[1262,330],[1140,150],[30,330],[150,170]];
  [['monarca',46,0],['azulita',30,3],['monarca',40,5],['azulita',28,7]].forEach(([q,h,i])=>{const T=7.2+i*.45,n=Math.floor(x/T+i*.31),u=(x/T+i*.31)%1,A=P[(n*3+i)%P.length],B=P[(n*3+3+i)%P.length],k=D.sv(D.lim((u-.42)/.58)),vu=u>.42,ar=Math.sin(D.PI*k),X=D.mez(A[0],B[0],k)+22*ar*Math.sin(x*2.3+i),Y=D.mez(A[1],B[1],k)-70*ar+13*ar*Math.sin(x*4.1+i*2);mari(D,q,X,Y,h*D.mez(1,D.e<1?.86:1,1),vu?x*3.1+i*.3:.12+.11*Math.sin(x*1.4+i),{giro:vu?.45*Math.sign(B[0]-A[0])*ar+.1:.10*Math.sin(i),al:D.z(X,Y,40)})});
  // el colibri prueba las glicinas
  const C=at?[[330,196,0],[812,196,0],[1096,178,1],[190,176,0]]:[[322,162,0],[812,162,0],[1090,158,1],[190,158,0]],T=6.5,n=Math.floor(x/T),u=(x/T)%1,A=C[n%4],B=C[(n+1)%4],k=D.sv(D.lim((u-.72)/.28)),X=D.mez(A[0],B[0],k)+3*Math.sin(x*2.1),Y=D.mez(A[1],B[1],k)+4*Math.sin(x*1.7)+34*Math.sin(D.PI*k),iz=k>0&&k<1?B[0]<A[0]:A[2];
  D.sp('colibri'+[0,1,2,1][Math.floor(x*22)%4],X,Y,{h:at?78:62,voltea:!!iz,giro:(iz?1:-1)*(.10-.35*Math.sin(D.PI*k)),al:D.lis>.5?0:D.z(X,Y,26)})},
 // cuando sale «Lo mas pedido» todo el jardin se achica, para no estorbar el quinto renglon
 abajo(D){const k=D.chica?1:1-.52*D.sv(D.lis||0),e=D.e,p=D.pie;D.e=e*k;D.pie=p/k;this.jardin(D);D.e=e;D.pie=p},
 jardin(D){const at=D.modo==='atraccion',no=D.modo==='normal',e=D.e,y=D.y0+2-D.pie*(no?.3:e),r=(a,i,k)=>({giro:mece(D,a,i,k)});
  D.fila([['arbolamarillo',222,172,{lejos:1,al:1.2,...r(222,1,.22)}],['cerca',420,104,{lejos:1,al:1.25}],['arbolrosa',1078,143,{lejos:1,al:1.2,...r(1078,2,.22)}],
   ['tulipanrosa',300,100,{pared:1,...r(300,3)}],['mata',164,72,r(164,6,.7)],['tulipanamarillo',356,84,{...r(356,2)}],['hongos',476,96,{pared:1,baja:-.10}],
   ['tulipancoral',668,98,{pared:1,...r(668,5)}],['caracol',770,80,{baja:-.20}],['regadera',888,112,{pared:1,baja:-.12}],['tulipanamarillo',978,94,{pared:1,voltea:true,...r(978,0)}]].concat(no?[['tallo',62,150,{pared:1}],['tallo',1218,150,{pared:1}]]:[]).sort((a,b)=>no?a[1]-b[1]:0).map(q=>{q[3]={sombra:0,...q[3]};return q}));
  if(no){const u=D.hace('moneda'),v=u<3?u:9,ab=v>1?4:Math.floor(D.lim((v-.1)/.6)*4.01),cr=1+.55*Math.sin(D.PI*D.lim(v/2.8));for(const [X,i] of [[14,0],[1266,5]])D.sp('girasol'+ab,X,y-34-2*D.b[i],{h:27*cr,giro:.25*(D.b[i]-.4)+.3*soplo(D,X)+(v<1?(1-v)*2:0)})}
  else{// los girasoles del jardin miran al que acaba de brotar
   const u=D.hace('moneda'),n=D.veces('moneda'),S=[[604,138],[1018,138],[546,128],[722,134]],nu=n?S[(n-1)%4][0]:0,mi=a=>u<3.4?Math.sign(nu-a)*Math.sin(D.PI*D.lim(u/3.4)):0;
   girasol(D,56,y,166*e,0,{mira:mi(56)});girasol(D,110,y,122*e,3,{mira:mi(110)});girasol(D,1230,y,160*e,5,{mira:mi(1230)});girasol(D,1174,y,124*e,2,{mira:mi(1174)});
   for(let j=Math.max(1,n-4);j<=n;j++){const [X,h0]=S[(j-1)%4],v=j===n?u:9,ult=j===n-4?1-D.lim(u/.6):1;if(j===n-4&&u>.6)continue;const cr=v<3?D.lim(v/.85):1,sy=(1-(1-cr)**3)*(1+.10*Math.sin(D.PI*D.lim((v-.55)/.7)))*ult,ab=v>=3?4:Math.floor(D.lim((v-.55)/.75)*4.01);
    if(v<3.2){D.luz(X,y-h0*e*sy*.93,130*e*Math.sin(D.PI*D.lim((v-.3)/1.9)),'255,214,90',.8)}
    girasol(D,X,y,h0*e,j+1,{sy:Math.max(.05,sy),ab,t:.66});if(v<3.2)sueltan(D,['petalo0','floramarilla','petalo2','florblanca','florfucsia'],X,y-h0*e*.80,v-.55,{n:22,v:320*e+40,tam:[19,30],dur:2.6,abre:220,sem:j*7,piso:D.y0-(at?16:26)})}
   // la abeja ronda a los girasoles
   const q=D.t*.5,m=Math.floor(q/7)%2,ax=(m?1200:84)+58*Math.sin(q*2.1),ay=y-(196+24*Math.sin(q*3.7))*e;D.sp('abeja',ax+2*Math.sin(D.t*31),ay+1.6*Math.sin(D.t*37),{h:24*Math.max(.8,e),voltea:Math.cos(q*2.1)<0,giro:.12*Math.sin(q*4),al:.35+.65*D.lim(Math.abs(((q/7)%1)-.5)<.47?1:0)})}
  // las matitas de pasto alto: son las que se acuestan con el viento
  if(!no)for(let i=0;i<10;i++){const a=(i+.5)*D.W/10+34*Math.sin(i*2.7),h=(40+14*D.az(i))*(at?1:.74);D.sp('brizna',a,D.y0-4,{h,ay:.96,voltea:i%3==1,giro:Math.min(.82,mece(D,a,i,1.2)*1.3+.35*soplo(D,a))})}
  if(at)D.suelo('pasto',{n:2,baja:4,sobra:14,alto:.80});
  // la catarina que cruza el prado
  if(at){const v=(D.t*.012)%1;D.sp('catarina'+(Math.floor(D.t*5)%2),-30+v*1340,D.y0-15+3*Math.sin(v*40),{h:20})}},
 // la parvada: sale de atras de la portada, por sus cuatro orillas, y se va por los huecos que dejan los textos
 delante(D){const u=D.hace('elige'),no=D.modo==='normal';if(no){const v=D.hace('moneda');brotan(D,1124,931,142,34,v);brotan(D,916,931,197,34,u);abren(D,v)}if(u>3.2||!D.portada)return;const at=D.modo==='atraccion',[cx,cy,s]=D.portada,N=no?9:22,m=s/2;
  for(let i=0;i<N;i++){const q=i*5.3+D.veces('elige')*13,d=u-.045*i;if(d<=0)continue;const z=n=>D.az(q+n),l=i%4,A=l===0?[cx-m+s*z(1),cy-m]:l===1?[cx+m,cy-m*.6+s*.5*z(1)]:l===2?[cx-m+s*z(1),cy+m]:[cx-m,cy-m*.5+s*.6*z(1)];
   const B=no?[cx+(z(2)-.5)*330,cy-150-90*z(3)]:at?(i%3===0?[660+600*z(2),205+100*z(3)]:i%3===1?[640+600*z(2),745+90*z(3)]:[-60+520*z(2),60+190*z(3)]):(i%3===0?[-40+230*z(2),200+260*z(3)]:i%3===1?[500+760*z(2),575+70*z(3)]:[30+400*z(2),560+90*z(3)]);
   const k=D.sv(D.lim(d/2.3)),e=(1-k)*(1-k),f=2*k*(1-k),C=[A[0]+(l===1?90:l===3?-90:0)*(no?.5:1),A[1]+(l===2?80:-120)*(no?.5:1)],X=e*A[0]+f*C[0]+k*k*B[0]+15*Math.sin(d*5+q)*k,Y=e*A[1]+f*C[1]+k*k*B[1]+15*Math.sin(d*7+q)*k;
   mari(D,i%4===3?'azulita':'monarca',X,Y,(no?44:62)*(.75+.5*z(4))*D.lim(.25+d*1.6),d*(3.1+z(5))+i*.2,{giro:Math.max(-.7,Math.min(.7,(B[0]-A[0])*.0016)),al:D.lim(d*6)*D.lim((3.1-u)*1.6)*(no?1:libre(D,X,Y))})}},
 // la mariposa que se posa en la esquina del disco elegido: cuando se mueve la eleccion llega volando
 elegido(D,a,b,m){const k=D.sv(D.lim(m/.75)),X=a+20-(1-k)*86,Y=b+3-(1-k)*54+(1-k)*k*60;D.sp('florfucsia',a+7,b+9,{h:27*D.mez(.6,1,D.lim(m/.4)),giro:.4});D.sp('florrosa',a+2,b+30,{h:18*D.mez(.6,1,D.lim((m-.1)/.4))});mari(D,'monarca',X+12,Y-4,50,k<1?D.t*3.4:.12+.12*Math.sin(D.t*1.6),{giro:-.22+(1-k)*.7})}
});
}
