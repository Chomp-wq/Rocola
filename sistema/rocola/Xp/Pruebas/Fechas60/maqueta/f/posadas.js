// POSADAS. La moneda: el palo le pega a la piñata grande, se mece y suelta dulces. Elegir: la piñata se rompe, los dulces ruedan por el piso y baja otra. Cambia la cancion: los faroles se apagan y prenden en cadena. Los agudos: chispean las luces de bengala.
{
const DU=['dulce0','cacahuate','dulce1','mandarina','dulce2','cacahuate','dulce3'];
// dulces que salen de (a,b), rebotan en el piso, ruedan y se quedan un rato
const ruedan=(D,a,b,u,n,sem,piso,fuerza=1,dur=4.2)=>{if(u<0||u>dur)return;n=Math.round(n*Math.min(1,D.cuota+.25));for(let i=0;i<n;i++){const s=sem+i*3.31,vx=(D.az(s)-.5)*430*fuerza,vy=-(60+330*D.az(s+1))*fuerza,g=980,h=16+15*D.az(s+2),y1=piso-h*.38+9*D.az(s+5);
  // el tiempo en que toca el piso, y dos rebotes
  const T1=(-vy+Math.sqrt(vy*vy+2*g*(y1-b)))/g,v2=(vy+g*T1)*.34,T2=2*v2/g,v3=v2*.36,T3=2*v3/g;let X,Y,w=(vx>0?1:-1)*(3+4*D.az(s+3));
  if(u<T1){X=a+vx*u;Y=b+vy*u+.5*g*u*u}else if(u<T1+T2){const q=u-T1;X=a+vx*T1+vx*.62*q;Y=y1-v2*q+.5*g*q*q}else if(u<T1+T2+T3){const q=u-T1-T2;X=a+vx*(T1+.62*T2)+vx*.45*q;Y=y1-v3*q+.5*g*q*q}else{const q=1-Math.exp(-(u-T1-T2-T3)*1.7);X=a+vx*(T1+.62*T2+.45*T3)+vx*.24*q;Y=y1}
  const an=(X-a)/(h*.5);D.sp(DU[(i+(sem|0))%7],X,Y,{h,giro:an+(u<T1?w*u*.4:w*T1*.4),al:D.lim((dur-u)/.8)})}};
// cad: cuanto esta prendido lo que esta en x (0 a 1); des: el destello cuando se prende
const T0=x=>.30+x/1280*1.75,cad=(D,x)=>{const u=D.hace('cambia');return u>5?1:u<.18?1-u/.18:D.sv((u-T0(x))/.16)},des=(D,x)=>{const u=D.hace('cambia')-T0(x);return u<0||u>1.1?0:Math.min(1,u*9)*Math.exp(-u*3.2)};
DECO.fecha('posadas',{pie:10,nombre:'Posadas',dias:'16 al 23 de diciembre',aurora:['240,34,126','255,170,40','18,181,189','122,47,192'],
 dice:{moneda:'Le pegan a la piñata: se mece y suelta dulces',elige:'La piñata se rompe, los dulces ruedan por el piso y baja otra',cambia:'Se apaga la calle y se prende en cadena: focos, faroles, velas y ventanas',musica:'Las luces de bengala chispean con los agudos',viste:'Fleco de papel de china, como el de las piñatas, en las orillas de las barras, los botones y las portadas; una piñatita rueda por la canción'},
 // LO QUE YA EXISTE: un brazo de piñata encima de cada barra y portada, flecos de papel de china abajo, papel picado en las esquinas del vidrio; la barra de la cancion es de colores de china y por ella rueda una piñata; la estrella lleva gorro tejido
 viste:{arriba:{img:'flecocap',alto:25,sube:.62,en:{buscar:.70,panel:.60,lista:.72,cubo:1.16}},abajo:{img:'flecos',alto:30,sube:.06,en:{buscar:.50,letras:.56,boton:.46,lista:.6,panel:.44,cubo:.95}},esquina:{img:'esquina',tam:84,al:.42,en:{barra:.9,lista:.8,panel:.50,buscar:.50}}},
 gorro:{img:'gorro',alto:.86,dy:.52,giro:.06},onda:['#ff4a9a','#ffd23a','#2ad0d6','#b06cf0'],cabeza:{img:'pinatarueda',alto:31,dy:-1,luz:'255,214,120',rueda:true},
 // lo angosto lleva la misma orilla de tiras mas anchas, para que se distingan los colores
 alVestir(D,t,a,b,w,h,r){if(t==='barra'){const e=D.modo==='extendido';D.tira('flecocap',a,b-(e?17:3),w,e?27:19);/* de atras de las pastillas de creditos y de la cola saltan dulces */const u=D.hace('moneda');if(!e&&u<1)D.estalla(DU,1195,934,u,{n:9,v:255,g:640,tam:[15,22],dur:1,abre:110,sem:D.veces('moneda')*5});const v=D.hace('elige');if(!e&&v<1.1)D.estalla(DU,1013,934,v,{n:13,v:275,g:640,tam:[15,22],dur:1.1,abre:120,sem:D.veces('elige')*5+2});return}const k={boton:17,letras:14,tarjeta:14,pastilla:12,marco:19,casilla:12}[t];if(!k)return;const m=t==='casilla'?0:Math.min(r,h/2)*.55;D.tira('flecochico',a+m,b-k*.66,w-2*m,k);},
 // la piñata grande: donde cuelga y como se mueve. Devuelve su angulo
 arriba(D){const at=D.modo==='atraccion',e=at?1:.86,W=D.W,w=W/2+26,um=D.hace('moneda'),ue=D.hace('elige'),uc=D.hace('cambia'),A={amp:2.6,n:12},YP=at?-37:-44,[fw,fh]=D.mide('picado'),h=w*fh/fw;
  for(const k of [0,1]){const a=k?W-w:0,o={...A,fase:k*2,voltea:!!k};D.ondea('picado',a,YP,w,o);
   (DECO.puntos('picado')||[]).forEach((p,i)=>{const u=k?1-p[0]:p[0],X=a+u*w;const q=cad(D,X),z=des(D,X),Y=YP+p[1]*h+D.olaY(u,o);D.luz(X,Y,11+26*z,'255,206,120',q*.66*D.late('foco',i+k*9)+z)})}
  // los faroles: se apagan de golpe y se prenden en cadena
  const F=[['farolambar',268,66,50],['farolturq',391,82,54],['farolrosa',514,92,38],['farolmorado',766,92,38],['farolambar',889,82,30],['farolrosa',1012,66,62]],C={farolambar:'255,150,50',farolturq:'60,220,220',farolrosa:'255,80,140',farolmorado:'170,100,255'};
  F.forEach((f,i)=>{const on=cad(D,f[1]),fl=des(D,f[1]),H1=100*e,o={h:H1,hilo:'#caa56a',amp:.055+.14*fl};
   const p=D.cuelga(f[0]+'0',f[1],f[2],f[3],{...o,al:on>=.99?0:1}),q=D.cuelga(f[0]+'1',f[1],f[2],f[3],{...o,al:on}),y=p[1]+H1*.50,hi=D.lis&&f[1]>290&&f[1]<990?1-D.lis:1;D.luz(p[0]-H1*.5*Math.sin(p[2]*1.5),y,(22+52*fl)*e,C[f[0]],hi*on*(.44*D.late('vela',i*1.3)+.10*D.b[2+i%4]+.5*fl))});
  // las piñatas: la de la derecha es la que recibe
  const S=(at?192:168),X0=1138,Y0=-6,L=at?16:12,golpea=um<3?Math.exp(-um*1.15)*Math.sin(um*6.4)*.55:0;
  D.cuelga('pinata2',132,-6,L,{h:S*.90,hilo:'#caa56a',amp:.05,gira:1.15,fase:2});
  const rota=ue<7;let al=1,baja=0,g=0;
  if(rota){if(ue<.22)g=.18*Math.sin(ue*60)*ue/.22;else if(ue<1.9)al=0;else{const q=D.lim((ue-1.9)/1.3);baja=-(1-(1+Math.exp(-q*5)*-Math.cos(q*9)))*0;const c=1-Math.exp(-q*5.5)*Math.cos(q*10);baja=-(S+60)*(1-c)}}
  if(al)D.cuelga('pinata',X0,Y0+baja,L,{h:S,hilo:'#caa56a',amp:.045,gira:1,fase:.6,giro:golpea+g});
  // el palo entra por la derecha, pega y se va
  const pega=(u,dir)=>{if(u<-.05||u>.75)return;const k=u<.16?D.sv(u/.16):1-D.sv((u-.22)/.45),an=D.mez(-1.05,.10,k),px=W+40-22*k,py=Y0+L+S*.80;if(k>0)D.sp('palo',px,py,{w:200*e,ax:.96,ay:.5,giro:-an*-1,al:D.lim(k*4)})};
  pega(um);pega(ue);
  if(um<.42&&um>.12)D.luz(X0-8,Y0+L+S*.76,64*(1-Math.abs(um-.2)*3),'255,226,150',.8*(1-(um-.12)/.3));
  ruedan(D,X0-6,Y0+L+S*.62,um-.15,9,D.veces('moneda')*17,D.y0+2,.75,3.2);
  // rota: vuelan los picos y los tiestos, llueven los dulces
  const ur=ue-.2;if(ur>=0&&ur<4.4){const cy=Y0+L+S*.56;if(ur<.5)D.luz(X0,cy,150*Math.sin(D.PI*Math.min(1,ur/.5+.12)),'255,226,150',.8*(1-ur/.5));
   for(let i=0;i<7;i++){const an=D.PI/2+(i+.5)*2*D.PI/7,v=210+80*D.az(i),x1=X0+Math.cos(an)*(S*.26+v*ur*(1-.16*ur)),y1=cy-Math.sin(an)*(S*.26+v*ur*.5)+430*ur*ur;if(ur<1.5)D.sp('pico'+i%3,x1,y1,{h:S*.34,giro:-an-D.PI/2+ur*(i%2?3:-3.4),al:D.lim((1.5-ur)/.35)*D.z(x1,y1)})}
   for(let i=0;i<6;i++){const v=(D.az(i+40)-.5)*420,x1=X0+v*ur,y1=cy-120*D.az(i+9)*ur*2+560*ur*ur;if(ur<1.3)D.sp('tiesto',x1,y1,{h:18+12*D.az(i),giro:ur*7*(D.az(i+3)-.5)+i,al:D.lim((1.3-ur)/.3)})}
   ruedan(D,X0,cy,ur,30,D.veces('elige')*31,D.y0+3,1.15,4.4)}},
 vuela(D){const u=D.hace('cambia');D.cae({s:['papelito0','papelito1','papelito2'],cuadros:5,n:16,tam:[11,19],vel:26,gira:.35,plano:.10,sem:4,posa:5});D.chispas({n:5,c:['255,214,110','255,150,200'],r:22})},
 abajo(D){const at=D.modo==='atraccion',W=D.W,n=D.modo==='normal';
  const uc=D.hace('cambia'),L=(x,l)=>{const q=cad(D,x),z=des(D,x);return l.map(v=>[v[0],v[1],v[2]*(1+1.5*z),v[3],v[4]*q+1.0*z,v[5]])};
  D.fila([['pueblo',690,76,{lejos:1,sombra:0}],
   ['farolvara',30,164,{pared:1,luces:L(30,[[.5,.21,27,'255,180,90',.8,'vela']])}],['nopal',110,114,{pared:1}],['canasta',208,90,{baja:-.04}],['velitas',292,84,{baja:-.12,luces:L(292,[[.24,.43,15,'255,170,80',.7,'vela'],[.51,.24,17,'255,170,80',.8,'vela'],[.77,.50,15,'255,170,80',.7,'vela']])}],
   ['olla',392,126,{pared:1,luces:L(392,[[.5,.86,25,'255,96,30',.6,'vela']])}],['jarrito',474,50,{baja:-.30}],
   ['bengalas',596,96,{pared:1}],['peregrinos',724,132,{luces:L(724,[[.77,.30,30,'255,180,90',.65,'vela']])}],['farolvara',846,172,{pared:1,luces:L(846,[[.5,.21,27,'255,180,90',.8,'vela']])}],
   ['posada',1010,178,{pared:1,luces:L(1010,[[.39,.82,34,'255,170,70',.5,'vela'],[.69,.66,26,'255,170,70',.45,'vela']])}],['jarrito',1138,48,{baja:-.25}],['nopal',1234,118,{pared:1,voltea:true}]]);
  // en la pared: farolitos que se prenden en cadena por encima de la barra, detras de los titulos
  if(n&&uc<5.4)['farolrosa','farolambar','farolturq','farolmorado','farolambar','farolrosa','farolturq','farolambar','farolmorado','farolrosa'].forEach((f,i)=>{const X=64+i*128,q=cad(D,X),z=des(D,X),al=D.lim((5.4-uc)/.8)*D.lim(uc/.2);D.sp(f+(q>.5?1:0),X+3*Math.sin(D.t*1.6+i),D.y0-47,{h:46,ay:0,al,giro:.07*Math.sin(D.t*1.9+i)+.4*z*Math.sin(uc*17)});if(q>0)D.luz(X,D.y0-26,(26+34*z),'255,190,110',al*(.45*q+z))});
  // en la pared: al caer la moneda se asoma una pinata atras de Creditos, le pegan y sus dulces brincan por toda la barra, por atras de los titulos
  {const u=D.hace('moneda');if(n&&u<4.4){const s=D.sv(u/.3)*D.sv((2.6-u)/.5),g=u>.45?.55*Math.exp(-(u-.45)*1.5)*Math.sin((u-.45)*10):0;if(s>.02)D.sp('pinata',1034,D.y0-62,{h:66*s,ay:.02,giro:g});
   if(u>.45)for(let i=0;i<20;i++){const v=u-.5-.045*i,q=D.az(i*3.3+D.veces('moneda')),du=1.5+.9*q;if(v<0||v>du)continue;const dir=i%3===2?1:-1,X=1040+dir*(30+(dir>0?150:430)*(.35+.65*q))*v/1.1,b=Math.abs(Math.sin(v*(5.2+q*1.6)))*Math.exp(-v*.9);D.sp(DU[i%DU.length],X,D.y0-12-46*b,{h:21+5*q,giro:dir*v*5+i,al:D.lim(v*9)*D.lim((du-v)*3)})}}}
  if(at)D.suelo('musgo',{n:2,sobra:20,alto:.48});
  // el vapor del ponche y las luces de bengala
  if(!n){const e=D.e;[[392,126,60,.15],[474,62,30,.0]].forEach((v,i)=>{for(let k=0;k<2;k++){const u=D.mod(D.t*.22+k*.5+v[3],1);D.sp('vapor',v[0]+5*Math.sin(D.t*.8+i+k*3),D.y0-(9+v[1]*.93)*e-u*34*e,{h:v[2]*e*(.7+.6*u),ay:1,al:.85*Math.sin(D.PI*u),sx:k?-1:1})}})}
  const P=DECO.puntos('bengalas')||[],bh=(n?0:96)*D.e;if(bh){const ag=D.suena?.45*(D.b[5]+D.b[6]+D.b[7])/1.6:.45,f=Math.floor(D.t*14);P.forEach((p,i)=>{const X=596+(p[0]-.5)*bh*82/111,Y=D.y0+2-10*D.e-(1-p[1])*bh,r=(28+38*ag*(.7+.5*D.az(f+i*7)))*D.e*1.15;D.sp('chispa'+(f+i)%3,X,Y,{h:r*1.9*(1+.5*des(D,596)),suma:1,crudo:1,giro:D.az(f*1.3+i)*6.28,al:.95*Math.max(.12,cad(D,596))});D.luz(X,Y,r*.62,'255,200,110',.5+.3*ag);
   for(let k=0;k<4;k++){const s=i*9+k*2.3,u=D.mod(D.t*1.5+D.az(s),1),v=Math.floor(D.t*1.5+D.az(s)),a=(D.az(s+v)-.5)*70*D.e*(.6+ag);D.luz(X+a*u,Y-(20*D.az(s+v+1)-46*u)*u*D.e,2.6,'255,220,150',.95*(1-u))}})}},
 // en la pared: la piñatita del disco elegido suelta dulces al pedir y se mece al mover
 delante(D){if(D.modo!=='normal'||!D.portada)return;const u=D.hace('elige'),q=D.portada;if(u<1.7)D.estalla(DU,q[0]-96,q[1]-84,u-.08,{n:15,v:300,g:620,tam:[15,25],dur:1.5,abre:210,sem:D.veces('elige')*7})},
 elegido(D,a,b,m){const k=Math.max(0,1-m/1.6),u=D.hace('elige'),r=u<1.8?Math.max(0,1-u/1.8):0;D.sp('pinatita',a+10,b-8,{h:64,ay:.02,giro:-.06+.05*Math.sin(D.t*1.5)+.42*k*k*Math.sin(m*9)+.5*r*r*Math.sin(u*13)})}
})}
// con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
{const f=DECO.F.posadas,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.56*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
