// DIA DE LA VIRGEN DE GUADALUPE (12 de diciembre), con respeto y sin dibujarla. La moneda: se prende una veladora y su luz sube hecha estrella hasta el manto, donde se queda encendida. Elegir: se abre el ayate y caen las rosas. Cambia la cancion: crecen los rayos de oro y salen las palomas. La musica: las estrellas del manto titilan, cada una con su banda.
{
const RO=['rosa0','rosa1','rosa2'],ORD=[3,9,13,1,5,11,0,6,14,8,2,10,4,12,7],VC=['velroja','velclara','velverde'];
// rosas que caen de (a,b) al piso, dan un botecito, ruedan un poco y se quedan
const caen=(D,a,b,u,n,sem,piso,dur=4.4)=>{if(u<0||u>dur)return;for(let i=0;i<n;i++){const s=sem+i*2.71,t=u-i*.07;if(t<0)continue;const vx=(D.az(s)-.5)*520*D.e+10,vy=-(90+290*D.az(s+1))*D.e,g=760,h=(34+20*D.az(s+2))*(.35+.65*D.e),y1=piso-h*.34+10*D.az(s+5)*D.e,T1=(-vy+Math.sqrt(vy*vy+2*g*Math.max(1,y1-b)))/g,v2=(vy+g*T1)*.20,T2=2*v2/g;let X,Y;
  if(t<T1){X=a+vx*t;Y=b+vy*t+.5*g*t*t}else if(t<T1+T2){const q=t-T1;X=a+vx*(T1+.5*q);Y=y1-v2*q+.5*g*q*q}else{X=a+vx*(T1+.5*T2)+vx*.16*(1-Math.exp(-(t-T1-T2)*2.2));Y=y1}
  D.sp(RO[(i+(sem|0))%3],X,Y,{h,giro:(X-a)/(h*.6)+s,al:D.lim((dur-u)/.9)*D.lim(t*9)})}};
DECO.fecha('guadalupana',{pie:11,nombre:'Día de Guadalupe',dias:'12 de diciembre',aurora:['58,112,226','255,204,104','244,92,140','92,206,214'],
 dice:{moneda:'Se prende una veladora y su luz sube, hecha estrella, a encender otra en el manto',elige:'El ayate se abre y caen las rosas de Castilla',cambia:'Crecen los rayos de oro y vuelan las palomas',musica:'Las estrellas del manto titilan, cada una con su parte de la música',viste:'Moldura de oro con rosas encima, y abajo el manto azul de estrellas, en las barras, los botones y las portadas'},
 // LO QUE YA EXISTE: moldura de oro con rosas encima de las barras y portadas; abajo cuelga el manto con sus estrellas; una rosa con roleos de oro en las esquinas; estrellas en el vidrio; la barra de la cancion es de oro y azul y por ella avanza una rosa
 viste:{arriba:{img:'moldura',alto:31,sube:.72,en:{buscar:.58,panel:.50,lista:.80,cubo:1.08}},abajo:{img:'mantilla',alto:34,sube:.10,en:{buscar:.50,letras:.50,lista:.70,panel:.46,cubo:1.10}},esquina:{img:'esquina',tam:86,al:.78,en:{lista:.62,panel:.50,buscar:.56}}},
 alVestir(D,t,a,b,w,h,r){const ex=D.modo==='extendido';
  if(t==='barra'){D.tira('moldura',a,b-(ex?20:9),w,ex?32:23);const S=ex?[[640,725,15],[452,872,13],[520,930,18],[590,880,11],[418,948,10],[560,975,12],[640,940,14]]:[[420,936,11],[486,966,15],[560,940,12],[640,972,17],[712,942,11],[790,964,14],[868,938,12]];S.forEach((q,i)=>D.sp('estrellita',q[0],q[1],{h:q[2]*1.35,al:.30+.30*Math.sin(D.t*1.1+i*1.9)+.45*(D.suena?D.b[i]:0)}));
   if(!ex){/* con la moneda arden tres llamitas sobre los creditos; al elegir saltan rosas de atras de la cola */const v=D.hace('elige');if(v<1.1)D.estalla(['rosa0','petalo00','rosa1','petalo13','rosa2','petalo04'],1013,934,v,{n:14,v:270,g:600,tam:[15,24],dur:1.1,abre:125,sem:D.veces('elige')*5});const u=D.hace('moneda');if(u<2.4){const f=D.sv(u/.25)*D.sv((2.4-u)/.6),Y=b+17;D.luz(1195,Y-20,52*f,'255,190,90',.85*f*D.late('vela'));for(const k of [-1,0,1])D.sp('flama',1195+k*30,Y,{h:(k?27:38)*f*(1+.07*Math.sin(D.t*13+k*2)),ay:1,crudo:1,giro:.05*Math.sin(D.t*7+k)})}}return}
  const k={boton:19,letras:16,tarjeta:17,pastilla:13,marco:22,casilla:14}[t];if(!k)return;const m=t==='casilla'?0:Math.min(r,h/2)*.55;D.tira('molduchica',a+m,b-k*.66,w-2*m,k);},
 gorro:{img:'gorro',alto:.62,dy:.50,giro:.04},onda:['#ffd36a','#ffe9b0','#6fa4ff'],cabeza:{img:'rosa0',alto:31,dy:0,luz:'255,150,180',rueda:true},
 arriba(D){const um=D.hace('moneda'),nm=D.veces('moneda'),at=D.modo==='atraccion',e=at?1:.86,W=D.W,w=W/2+26,[fw,fh]=D.mide('manto'),h=w*fh/fw,uc=D.hace('cambia'),Y0=at?-27:-36,ag=uc<3?Math.exp(-uc*1.3):0;
  const F=[[107,30,56],[320,44,60],[486,24,54],[794,24,54],[960,52,54],[1173,26,58]];F.forEach((f,i)=>{const p=D.cuelga('estrella',f[0],Y0+84,f[1],{h:f[2]*e,hilo:'#e2bb62',amp:.05,gira:1.4});});
  for(const X of [213,1067]){const L=at?10:16,p=D.cuelga('lampara',X,Y0+101,L,{h:112*e,hilo:'#d9ac4c',amp:.032,gira:1});D.luz(p[0],p[1]+112*e*.37,(34+30*Math.max(0,1-Math.abs(D.hace('moneda')-.6)*1.4))*e,'255,96,60',.7*D.late('vela',X))}
  // la luz de la veladora sube por la orilla, hecha estrella con su estela, hasta el manto
  if(um>.35&&um<2.7){const L=q=>{const r=1-q,A=[250,D.y0-88*e],B=[at?-40:20,at?640:470],C=[at?66:96,at?52:40];return [r*r*A[0]+2*r*q*B[0]+q*q*C[0],r*r*A[1]+2*r*q*B[1]+q*q*C[1]]},v=D.sv((um-.35)/1.35),f=um<1.7?1:D.lim((2.7-um)/1),[X,Y]=L(v);for(let j=9;j>0;j--){const z=D.sv((um-.35-j*.07)/1.35);if(z>.01&&z<.99){const p=L(z);D.sp('estrellita',p[0]+4*Math.sin(j*2.4),p[1],{h:(20-1.7*j)*e+3,al:.95-.09*j,giro:um*3+j})}}
   D.luz(X,Y,(58+(um>1.7?50*(1-f):0))*e,'255,218,130',.95*f);D.sp('estrella',X,Y,{h:(at?56:46)*(um>1.7?f:1),giro:um*2.2,al:f,crudo:1})}
  for(const k of [0,1]){const a=k?W-w:0,o={amp:1.5+5*ag,n:22,fase:k*2,voltea:!!k};D.ondea('manto',a,Y0,w,o);
   (DECO.puntos('manto')||[]).forEach((p,i)=>{const u=k?1-p[0]:p[0],X=a+u*w,b=D.b[(i*3+k)%8],q=D.suena?.10+1.05*b*b:.16+.5*Math.max(0,Math.sin(D.t*1.3+i*2.1+k))**6;const fija=nm>0&&((i*5+k*3)%31)<Math.min(nm,20)?.62:0,z=Math.min(1,Math.max(q,fija,1.2*D.ola(um-1.75,X/W,.80,.11)));if(z>.2)D.luz(X,Y0+p[1]*h+D.olaY(u,o),5+9*z,'255,226,150',z)})}},
 vuela(D){D.cae({s:['petalo0','petalo1'],cuadros:6,n:15,tam:[13,21],vel:27,gira:.28,sem:6,posa:5});D.chispas({n:6,c:['255,220,130','255,244,214'],r:24});
  // las palomas: salen de atras de la portada y se van por arriba a la derecha; de vez en cuando pasa una sola
  const at=D.modo==='atraccion',u=D.hace('cambia'),va=(q,k,s)=>{if(q<0||q>1)return;const X=at?D.mez(420,1360,q):D.mez(-60,1350,q),Y=at?D.mez(276,214,D.sv(q*1.6))+13*k-26*Math.sin(q*5+k):D.y0-D.mez(60,120,q)-24*k-14*Math.sin(q*6+k);D.vuelta('vuela',6,D.t*(1.9+.3*k)+k*.37,X,Y,{h:s,giro:-.10+.10*Math.cos(q*5+k)})};
  if(D.modo!=='normal'){for(let k=0;k<3;k++)va((u-.25-k*.32)/3.4,k,(at?74:58)-k*8);const m=D.mod(D.t+9,34)/6;if(u>5&&m<1)va(m,.6,at?62:50)}},
 abajo(D){const at=D.modo==='atraccion',n=D.modo==='normal',e=D.e,uc=D.hace('cambia'),um=D.hace('moneda'),ue=D.hace('elige'),RX=770,base=D.y0-6*e;
  // los rayos nacen del horizonte, detras del templo; crecen cuando cambia la cancion
  if(!n){const g=uc<3.4?Math.sin(D.PI*D.lim(uc/3.4)**.62):0,p=.5+.5*Math.sin(D.t*.7);if(g>.02)D.sp('haz',RX,base,{h:(100+108*g)*e,ay:1,suma:1,crudo:1,al:.85*g});D.sp('rayos',RX,base,{h:135*e*(1+(at?.10:.24)*g+.008*D.golpe),ay:1,al:.92})}
  D.fila(n?[['cirio',0,0,{pared:1}],['florero',0,0,{pared:1}],['ayate',0,0,{pared:1}],['basilica',0,0,{pared:1}],['maguey',0,0,{pared:1}],['florero',0,0,{pared:1,voltea:true}],['cirio',0,0,{pared:1}]]:[['maguey',610,76,{lejos:1,sombra:.6}],['maguey',926,70,{lejos:1,sombra:.6,voltea:true}],['basilica',RX,136,{pared:1,sombra:.7,luces:[[.5,.88,26,'255,180,90',.5,'vela']]}],
   ['cirio',30,172,{pared:1}],['florero',98,128,{pared:1}],['gradas',250,92,{sombra:.8}],['ayate',452,172,{pared:1,sombra:.7,giro:ue<1.6?.045*Math.sin(ue*17)*(1-ue/1.6)**1.5:0}],
   ['cirio',990,150],['florero',1056,120,{pared:1,voltea:true}],['maguey',1156,100,{pared:1}],['cirio',1248,176,{pared:1}]]);
  if(n&&uc<4.6)for(let k=0;k<3;k++){const q=(uc-k*.42)/3.6;if(q>0&&q<1)D.vuelta('vuela',6,D.t*(1.9+.3*k)+k*.37,D.mez(-50,1330,q),D.y0-20-7*Math.sin(q*9+k),{h:50-5*k,giro:-.06*Math.cos(q*9+k)})}
  // en la pared: la luz de la veladora de Creditos va encendiendo, una tras otra, las estrellas del manto a lo largo de la barra, por atras de los titulos
  if(n&&um<4.4)for(let i=0;i<13;i++){const v=um-.35-.085*i;if(v<0||v>3)continue;const s=D.sv(v/.25)*(1+.45*Math.exp(-v*4)*(v>.1?1:0)),al=D.lim((3-v)/.7),t=.5+.5*Math.sin(D.t*5+i*1.9),X=1236-100*i,Y=D.y0-24-7*Math.sin(i*2.1);D.luz(X,Y,(19+6*t)*s,'255,214,120',(.45+.35*t)*al);D.sp('estrella',X,Y,{h:(33+7*(i%2))*s,giro:.10*Math.sin(D.t*1.4+i)+(1-D.sv(v/.5))*1.6,al,crudo:1})}
  if(!n){// las veladoras de las gradas y las llamas
   const llama=(X,Y,H1,i,f=1)=>{D.luz(X,Y-H1*.42,H1*.92*f,'255,178,84',.62*f*D.late('vela',i));D.sp('flama',X,Y,{h:H1*f*(1+.06*Math.sin(D.t*12+i*2)),ay:1,crudo:1,giro:.05*Math.sin(D.t*5.3+i*1.7)+.03*D.racha(X)})};
   const G=DECO.puntos('gradas')||[],gh=92*e,gw=gh*238/94,gy=D.y0+2-D.pie*e,pon=Math.min(15,6+D.veces('moneda')),vh=35*e;
   for(let i=G.length-1;i>=0;i--){const p=G[i],X=250+(p[0]-.5)*gw,Y=gy-(1-p[1])*gh+2*e,k=ORD.indexOf(i);D.sp(VC[i%3],X,Y,{h:vh,ay:.98});if(k<pon){const nu=k===pon-1&&um<9?D.sv((um-.1)/.5):1,fl=um<2.2&&(k===pon-1)?Math.max(0,1-Math.abs(um-.45)*1.5):0;if(nu>0)llama(X,Y-vh*.80,22*e*(1+.7*fl),i,nu);if(fl>0)D.luz(X,Y-vh,70*e*fl,'255,214,130',.85*fl)}}
   if(um<2.4&&um>.1){const i=ORD[pon-1],p=G[i]||[.5,.5],X=250+(p[0]-.5)*gw,Y=gy-(1-p[1])*gh-vh;for(let k=0;k<5;k++){const q=um-.2-k*.09;if(q>0&&q<1.5)D.sp('estrellita',X+(D.az(k)-.5)*70*e+10*Math.sin(q*4+k),Y-q*(58+30*D.az(k+3))*e,{h:(9+6*D.az(k+6)),al:D.lim(q*6)*(1-q/1.5),giro:q*2+k})}}
   [[30,172],[990,150],[1248,176]].forEach((c,i)=>{const q=(DECO.puntos('cirio')||[[.5,.14]])[0];llama(c[0],gy-(1-q[1])*c[1]*e+2*e,30*e,i*3)})}
  if(at)D.suelo('rosal',{n:2,sobra:20,alto:.51});
  // el ayate se abre: las rosas caen, botan y ruedan por el piso
  if(!n){const u=D.hace('elige'),sem=D.veces('elige')*13;if(u<4.8){if(u<1.5){const f=Math.sin(D.PI*u/1.5);D.luz(452,D.y0-100*e,108*e*f,'255,214,150',.8*f)}caen(D,452,D.y0-(at?128:112)*e,u,30,sem,D.y0-(at?16:4),4.8)}}},
 delante(D){if(D.modo!=='normal'||!D.portada)return;const q=D.portada,u=D.hace('elige');if(u<1.9)D.estalla(['rosa0','rosa1','rosa2'],q[0],q[1]-104,u,{n:18,v:330,g:560,tam:[22,36],dur:1.9,abre:140,sem:D.veces('elige')*7})},
 // una paloma posada en la esquina del disco elegido: aletea cuando se mueve la eleccion
 elegido(D,a,b,m){const u=Math.min(m,D.hace('elige'));if(u<1){const k=Math.sin(D.PI*u);D.vuelta('vuela',6,D.t*2.6,a+16,b-16-20*k,{h:74,giro:-.12*k})}else D.sp('paloma',a+18,b-1+.6*Math.sin(D.t*1.4),{h:33,ay:.97})}
})}
// con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
{const f=DECO.F.guadalupana,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.56*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
