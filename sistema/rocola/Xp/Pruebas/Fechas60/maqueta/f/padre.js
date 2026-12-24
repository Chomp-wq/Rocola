// DIA DEL PADRE. La moneda: el trofeo brilla y suelta estrellas. Elegir: se abre el regalo de la corbata. Cambia la cancion: el coche clasico arranca, da la vuelta y se estaciona. La musica: vibran las cuerdas de la guitarra y se mece la herramienta.
{
const CO=['corbazul','corbvino','corboro','corbrombo','corbpetroleo'];
// lo que brinca en la mesa: sale de (a,b), cae, bota dos veces en el piso F y se queda un momento. tam es el lado (cada cosa guarda su forma); se apaga si llega a un texto
const bota=(D,s,a,b,F,u,o)=>{const d=o.dur;if(u<0||u>=d)return;const n=Math.round(o.n*Math.min(1,D.cuota+.2)),k=o.k||1,g=o.g*k;for(let i=0;i<n;i++){const q=(o.sem||0)+i*4.13,c=s[i%s.length],[fw,fh]=D.mide(c),an=(-90+(D.az(q)-.5)*o.abre)*D.PI/180,v=o.v*k*(.45+.55*D.az(q+1)),L=(o.tam[0]+(o.tam[1]-o.tam[0])*D.az(q+2))*k,h=L*Math.sqrt(fh/fw),f=F-h*.35-(i%4)*2*k;let vy=Math.sin(an)*v,t=u,Y0=b,X=a+Math.cos(an)*v*Math.min(u,1.5)*(1-.16*Math.min(u,1.5)),Y=f;for(let r=0;r<3;r++){const w=Math.sqrt(Math.max(0,vy*vy+2*g*(f-Y0))),t1=(w-vy)/g;if(t<t1){Y=Y0+vy*t+.5*g*t*t;break}t-=t1;vy=-w*.42;Y0=f}D.sp(c,X,Y,{h,al:D.lim((d-u)/(d*.25))*D.lim(u*14)*D.z(X,Y,14),giro:Math.min(u,1.3)*7*(D.az(q+4)-.5)+q})}};
// el coche da la vuelta a la manzana. Devuelve [x, corriendo de 0 a 1, 1 si va de regreso por la calle de atras]: se va por la derecha, pasa al fondo hacia la izquierda, y entra otra vez a estacionarse
const FIN=5.6,ruta=(D,x0)=>{const u=D.hace('cambia'),S=D.W+160-x0;if(u>FIN)return [x0,0,0];if(u<1.4){const q=u/1.4;return [x0+S*q*q*q,q,0]}if(u<1.55)return [-400,0,0];if(u<3.35){const q=(u-1.55)/1.8;return [D.W+90-(D.W+180)*q,1,1]}const q=(u-3.35)/(FIN-3.35),e=1-(1-q)**2.6;return [-170+(x0+170)*e,1-q,0]};
DECO.fecha('padre',{pie:15,nombre:'Día del Padre',dias:'Tercer domingo de junio',aurora:['40,96,235','240,184,76','110,170,255','196,120,60'],
 dice:{moneda:'El trofeo de papá brilla y suelta estrellas',elige:'La portada se pone corbata y se abre el regalo de papá',cambia:'El coche clásico arranca, le da la vuelta a la manzana y se estaciona',musica:'Vibran las cuerdas de la guitarra, se mece la herramienta y el reloj de bolsillo lleva el compás',viste:'Las orillas son un cinturón de cuero con su hebilla y su costura, cadena de reloj, esquineros de latón y sombrero en la estrella'},
 // LO QUE YA EXISTE: un cinturon de cuero encima de las barras, con hebilla, costura y tachuelas; cadena de reloj con dijes abajo; esquineros de laton como de baul; corbatin y llave en los botones; la cancion es una carretera y la avanza el coche
 viste:{arriba:{img:'cuerocap',alto:27,sube:.60,en:{barra:1.10,buscar:.76,panel:.68,lista:.95,boton:.62,tarjeta:.60,pastilla:.44,marco:.78,casilla:.50,cubo:1.02,letras:.56}},abajo:{img:'leontina',alto:30,sube:.10,en:{buscar:.56,letras:.52,lista:.85,panel:.50,cubo:.95}},esquina:{img:'esquinero',tam:52,al:1,en:{barra:1,lista:.86,panel:.70,buscar:.62}}},
 gorro:{img:'sombrero',alto:.92,dy:.56,giro:-.10},onda:['#ffc65a','#ffe9bd','#5e9bff'],cabeza:{img:'cochecito',alto:27,dy:-7,luz:'255,214,140'},
 arriba(D){const at=D.modo==='atraccion',e=at?1:.84,w=D.W/2+14,sac=Math.exp(-D.hace('cambia')*1.8),A={amp:2+7*sac,n:14},um=D.hace('moneda'),Y0=-20;
  // las corbatas cuelgan de la correa; van detras de ella
  const L=[[70,0],[146,1],[284,3],[360,2],[500,4],[780,1],[920,0],[996,2],[1134,4],[1210,3]];
  L.forEach((q,i)=>{const k=q[0]<640?0:1,u=k?(D.W-q[0])/w:q[0]/w,t=((u*6.9)%2.3)/2.3*2-1,Y=Y0+(.455-(.18-.44*(1-t*t)))*w/6.9+D.olaY(u,{...A,fase:k*2});D.cuelga(CO[q[1]],q[0],Y-4,at?4:8,{h:[136,126,132,122,126,126,122,132,126,136][i]*e,hilo:0,ay:.05,amp:.075+.05*sac,vel:1.5+.2*D.az(i),gira:1.7,sx:.88+.12*Math.cos(D.t*.7+i*1.9)})});
  for(const k of [0,1]){const a=k?D.W-w:0,o={...A,fase:k*2,voltea:!!k};D.ondea('correa',a,Y0,w,o);const [fw,fh]=D.mide('correa'),h=w*fh/fw;(DECO.puntos('correa')||[]).forEach((p,i)=>{const u=k?1-p[0]:p[0],X=a+u*w,Y=Y0+p[1]*h+D.olaY(u,o),ol=D.ola(um,X/D.W),q=D.suena?.55+.45*D.b[i%8]:.62+.10*Math.sin(D.t*1.3+i);D.luz(X,Y,22+13*ol,'255,176,84',.66*q+.8*ol)})}
  // el corbatin grande y, colgado de el, el reloj de bolsillo que lleva el compas
  const g=.018*Math.sin(D.t*1.0)+.10*sac*Math.sin(D.t*8);D.sp('relojon',D.W/2,80*e,{h:152*e,ay:.02,al:1-(D.lis||0),giro:(D.suena?.20:.09)*(.4+.6*D.ca)*Math.sin(D.t*D.PI)+.12*sac*Math.sin(D.t*9)});D.sp('corbatin',D.W/2,52*e,{h:138*e,giro:g})},
 vuela(D){// avioncitos de papel que planean de lado a lado
  for(let i=0;i<3;i++){const P=[26,33,29][i],q=D.mod(D.t/P+[.10,.52,.80][i],1),de=i===1?-1:1,X=D.W/2+de*(q-.5)*(D.W+260),f=a=>[262,292,590][i]*(D.y0/912)+46*Math.sin(a*8.5+i*2)+16*Math.sin(a*21+i),Y=f(q),an=Math.atan2((f(q+.004)-f(q-.004)),.008*(D.W+260))*1.1;D.sp('avion',X,Y,{h:[46,38,42][i],giro:de*an,voltea:de<0,al:D.z(X,Y,90)})}
  D.chispas({n:3,c:['255,214,120','150,190,255'],r:24})},
 abajo(D){const at=D.modo==='atraccion',e=D.e,y0=D.y0,um=D.hace('moneda'),ue=D.hace('elige'),b=D.b,g=D.golpe,s=D.suena?1:0;
  if(D.modo!=='normal'){// el coche va por la calle de atras: el piso le tapa el filo de las llantas
   const [cx,co,re]=ruta(D,868),h=92*e,w=h*2.45,by=y0-D.pie*e-(at?11*e:1),giro=cx/(17*e);
   if(re){const H=54*e,W1=H*2.45,Y=by-13*e;D.sombra(cx,Y,W1*.9,.4);D.sp('cochecito',cx,Y,{h:H,ay:.94,voltea:1,al:.9});D.luz(cx-W1*.46,Y-H*.42,60*e,'255,226,160',.5,18*e)}
   else if(cx>-300){D.sombra(cx,by,w*.9,.5);const bo=.8*Math.sin(D.t*(co>0?30:3))*(co>0?1:.3*s);D.sp('coche',cx,by+bo,{h,ay:.94,giro:-.02*co});for(const p of DECO.puntos('coche').slice(0,2))D.sp('rueda',cx+(p[0]-.5)*w,by-(.94-p[1])*h,{h:39*e,giro});
    const f=DECO.puntos('coche')[2];D.luz(cx+(f[0]-.5)*w,by-(.94-f[1])*h,26*e,'255,230,170',.45+.4*co);if(co>0)D.luz(cx+(f[0]-.5)*w+70*e,by-(.94-f[1])*h+6,100*e,'255,226,160',.40*Math.min(1,co*3),26*e)}
   // humito del escape
   const uc=D.hace('cambia');if(uc<6.4)for(let i=0;i<9;i++){const t0=i<4?i*.16:3.6+(i-4)*.26,t=uc-t0;if(t<0||t>1.5)continue;const x0=ruta({W:D.W,hace:()=>t0},868)[0]-w*.5;D.sp('humo',x0-16*t,by-14*e-30*t,{h:(16+34*t)*e,al:.62*(1-t/1.5),giro:t+i})}}
  D.suelo('tarima',{n:2,sobra:0,baja:3});
  const v=k=>(.05*Math.sin(D.t*1.4+k*1.9)+.17*s*Math.min(1,b[k])*Math.sin(D.t*6.2+k*2.1));
  const T=250,TH=150;
  if(D.modo!=='normal')D.sp('taller',T,y0+2-D.pie*e,{h:TH*e,ay:1});
  D.fila([['guitarra',64,186,{pared:1,giro:.004*s*g*Math.sin(D.t*60)}],['barril',146,112,{pared:1}],['balon',388,42,{pared:1,giro:.5*Math.sin(D.t*.5),ay:1}],
   ['caja',446,54],['triangulo',722,68,{pared:0}],['trofeo',632,172,{pared:1,sy:um<.6?1+.05*Math.sin(um*16)*(1-um/.6):1}],['asador',1034,140,{pared:1,sombra:.6,luces:[[.44,.52,40,'255,96,30',.55,'vela']]}],['sillon',1142,138,{sombra:.8}],['lampara',1232,190,{pared:1,luces:[[.5,.24,60,'255,186,100',.60,'fijo']]}]]);
  if(D.modo!=='normal'){// la herramienta cuelga de sus ganchos y se mece con la cancion
   const h=TH*e,w=h*3.6/2.75,yb=y0+2-D.pie*e;[['martillo',-1.10,66],['llave',-.55,64],['serrucho',0,72],['desarmador',.55,60],['llave',1.10,56]].forEach((q,i)=>D.sp(q[0],T+q[1]/3.6*w,yb-h*(1-.262),{h:q[2]*e,ay:.03,giro:v(i)}));
   // las cuerdas que vibran
   const p=DECO.puntos('guitarra'),gh=186*e,gw=gh*1.85/4.05;if(s&&p)for(let i=0;i<3;i++){const X=64+(p[0][0]-.5)*gw+(i-1)*3*e+1.2*Math.sin(D.t*70+i*2)*b[2+i],Y=yb-(1-p[2][1])*gh;D.luz(X+gw*.06,Y,3.2*e,'255,236,180',.75*Math.min(1,b[2+i]),58*e)}
   // el humo del asador
   for(let i=0;i<4;i++){const q=D.mod(D.t*.16+i/4,1);D.sp('humo',1024+22*q*Math.sin(q*5+i)+30*D.viento*q,yb-78*e-96*e*q,{h:(18+36*q)*e,al:.34*Math.sin(D.PI*q)*(D.lz&&D.lz.dia>.5?.8:1),giro:q*2+i})}
  }else{// en la pared el coche cruza por encima de la barra, detras de los nombres
   const u=D.hace('cambia');if(u<2.8){const X=-60+(D.W+120)*u/2.8,H=46;D.sp('cochecito',X,D.y0-1+.7*Math.sin(D.t*30),{h:H,ay:.94});D.luz(X+H*1.1,D.y0-H*.42,70,'255,226,160',.6,22);for(let i=1;i<5;i++)D.sp('humo',X-H*1.2-i*20,D.y0-8-i*3,{h:10+i*4,al:.5-.1*i,giro:i+D.t})}}
  if(D.modo!=='normal'){const yb=y0+2-D.pie*e;// el trofeo brilla
   const tp=DECO.puntos('trofeo');if(um<2.6&&tp){const th=172*e,tw=th*2.7/4,X=632,Y=yb-(1-tp[0][1])*th,k=Math.sin(D.PI*Math.min(1,um/1.6));D.luz(X,Y,88*e*k,'255,220,130',.8*k);D.luz(X,Y,150*e*k,'255,244,210',.8*k,3);D.luz(X,Y,3,'255,244,210',.8*k,110*e*k);bota(D,['estre'],X,yb-th*.80,yb+4*e,um,{n:30,v:470,k:e,tam:[18,38],dur:2.7,abre:172,g:1150,sem:D.veces('moneda')*9})}
   // el regalo de la corbata: la tapa salta, salen estrellas, corbatines y bigotes, y se vuelve a cerrar
   const X=538,rh=64*e,rw=rh*1.9/1.72,th=rw*1.05/1.9,yT=yb-rh*.86;D.sombra(X,yb-1,rw*.95,.5);const k=ue<3?(ue<.5?D.sv(ue/.35):ue<2.4?1:1-D.sv((ue-2.4)/.45)):0;if(k>0)D.luz(X,yT,70*e*k,'255,214,130',.8*k);
   if(ue<2.6)bota(D,['corbatin','corbvino','corbatin','corboro','corbatin','corbrombo'],X,yT,yb+4*e,ue-.12,{n:13,v:520,k:e,tam:[34,48],dur:2.5,abre:160,g:1150,sem:D.veces('elige')*13});D.sp('regalo',X,yb,{h:rh,ay:1});D.sp('tapa',X+26*e*k,yT-(46*k+10*Math.sin(D.PI*k)+3*k*Math.sin(D.t*5))*e,{h:th,ay:.70,giro:.42*k})}},
 // de cerca: el corbatin prendido del boton BUSCAR y la llave que cuelga de AYUDA; un destello corre por las tachuelas con la moneda
 alVestir(D,t,a,b,w,h){const um=D.hace('moneda'),m=D.hace('mueve');if(t==='boton'){if(a>600)D.sp('llave',a+w+13,b+7,{h:50,ay:.03,giro:.10*D.racha(a)+.05*Math.sin(D.t*2.1)+.5*Math.exp(-m*2.2)*Math.sin(m*9)});else D.sp('corbatin',a-3,b+16,{h:30,giro:-.32+.05*Math.sin(D.t*1.6)+.25*Math.exp(-m*3)*Math.sin(m*16)})}
  if(um<1.6&&(t==='barra'||t==='letras'||t==='buscar'))for(let i=0;i<16;i++){const X=a+w*(i+.5)/16,o=D.ola(um,D.lim(X/D.W),.95,.08);if(o>.05)D.luz(X,b-2,22,'255,226,150',.95*o)}
  if(t==='barra'&&D.modo==='normal'&&um<1.6){const k=Math.sin(D.PI*Math.min(1,um/1.2));D.luz(1196,b+32,120*k,'255,214,130',.7*k,40);D.estalla(['estre'],1196,b+26,um,{n:22,v:300,g:430,tam:[12,22],abre:176,dur:1.3,sem:D.veces('moneda')*7})}},
 // al pedir una cancion la portada se pone corbata: cae desde su orilla de arriba, rebota, se mece y se vuelve a subir
 delante(D){const u=D.hace('elige'),P=D.portada;if(u>3||!P)return;const S=P[2],ex=D.modo==='extendido',top=P[1]-S/2+(ex?0:D.modo==='normal'?12:2),k=u<2.45?1-Math.exp(-u*5)*Math.cos(u*9):1-D.sv((u-2.45)/.5),h=S*(D.modo==="normal"?.68:.64);D.sp('corbatota',P[0],top,{h,ay:.10,sy:Math.max(.02,k),giro:.10*Math.sin(u*4.2)*Math.exp(-u*.9),al:Math.min(1,u*9)*D.sv((3-u)/.18)})},
 // en la esquina del disco elegido: el reloj de bolsillo, que oscila cuando se mueve la eleccion
 elegido(D,a,b,m){D.sp('reloj',a+15,b-3,{h:80,ay:.02,giro:.06*Math.sin(D.t*1.9)+.55*Math.exp(-m*1.5)*Math.sin(m*6.5)})}
})}
// con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
{const f=DECO.F.padre,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.66*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
