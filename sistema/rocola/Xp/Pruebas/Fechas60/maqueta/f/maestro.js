// DIA DEL MAESTRO (15 de mayo). Moneda: suena la campana de la escuela. Elegir: se abre el libro y salen brincando las letras. Cambia la cancion: gira el globo terraqueo y en el pizarron se borra lo escrito y el gis escribe otra cosa. La musica: suben y bajan los lapices de colores y las cuentas del abaco, uno por banda, y el buho lleva el ritmo.
{
// letras que saltan, caen, rebotan en el escritorio y se quedan un momento
const saltan=(D,l,a,b,u,o)=>{if(u<0||u>o.dur)return;const g=720,f=o.piso;for(let i=0;i<o.n;i++){const q=(o.sem||0)+i*4.13,an=(-90+(D.az(q)-.5)*o.abre)*D.PI/180,v=o.v*(.45+.55*D.az(q+1)),h=o.tam[0]+(o.tam[1]-o.tam[0])*D.az(q+2),vy=-Math.sin(an)*v,vx=Math.cos(an)*v,F=f-h*.42,t0=.05*i,w0=u-t0;if(w0<0)continue;const t1=(vy+Math.sqrt(vy*vy+2*g*Math.max(1,F-b)))/g,w=g*t1-vy,T2=t1+.70*w/g;let X,Y,r=(D.az(q+3)-.5)*9;if(w0<t1){Y=b-vy*w0+.5*g*w0*w0;X=a+vx*w0;r*=1-w0/t1}else if(w0<T2){const d=w0-t1;Y=F-.35*w*d+.5*g*d*d;X=a+vx*(t1+.5*d);r=.3*Math.sin(d*12)}else{Y=F;X=a+vx*(t1+.5*(T2-t1));r=0}D.sp(l[i%l.length],X,Y,{h:h*D.lim(w0*6),al:D.lim((o.dur-u)*2.2)*(D.modo==='atraccion'&&X>604?D.lim((Y-h*.5-704)/12):1),giro:r})}};
const LETRAS=['letra0','letra1','letra2','letra3','letra4','letra5','letra6','letra7'];
// la campana con su badajo: a,b es de donde cuelga y H su alto; u: segundos desde que echaron la moneda
const campana=(D,a,b,H,u)=>{const k=u<4.5?Math.exp(-u*.55)*D.lim((4.5-u)*2):0,g=.50*k*Math.sin(u*8.2)+.025*Math.sin(D.t*1.2)+(D.suena?.02*D.golpe:0),gb=-.66*k*Math.sin(u*8.2-.7)+.02*Math.sin(D.t*1.2);
  for(const s of [-1,1])for(let i=0;i<5;i++){const v=u-.10-.38*i;if(v<=0||v>1.05)continue;const o={h:H*(.46+.72*v),voltea:s<0,al:.85*D.lim(v*8)*D.lim((1.05-v)*2),crudo:true};D.sp('son',a+s*H*(.44+.72*v),b+H*.60,o)}
  D.luz(a+H*.05,b+H*.6,H*.62*D.lim(u*8),'255,216,120',.7*D.lim((2-u)*.8));
  const py=H*.571;D.sp('badajo',a-Math.sin(g)*py,b+Math.cos(g)*py,{h:H*.464,ay:.077,giro:g+gb});D.sp('campana',a,b,{h:H,ay:0,giro:g})};
// el buho sabio: cuerpo y cabeza aparte, para que lleve el ritmo, voltee y parpadee
const buho=(D,a,b,h,al=1,q=0)=>{const x=D.t+q,p=D.mod(x,5.3)<.13||D.mod(x,8.1)<.13,um=D.hace('moneda'),sal=um<.9?Math.abs(Math.sin(um*7))*(1-um/.9)*.10*h:0,g=(D.suena?.10*Math.sin(x*3.1)*(.35+D.b[2]):.05*Math.sin(x*.9))+.10*D.racha(200),y=b-sal;
  D.sp('buho',a,y,{h,ay:.941,al,sy:1-.02*(D.suena?D.golpe:0)});D.sp(p?'buhocara1':'buhocara0',a,y-h*.41+(D.suena?h*.018*D.golpe:0),{h,ay:.531,giro:g,al})};
// el globo terraqueo: quieto con Mexico al frente; cuando algo pasa le dan vuelo y se va parando
const vueltaG=D=>{const c=D.hace('cambia'),m=D.hace('elige'),f=(u,d,n)=>u<d?n*(1-(1-u/d)**3):n;return f(c,4.4,3)+f(m,2.6,1)};
const globo=(D,a,b,h,al)=>{const s=h/3.5;D.sp('soporte',a,b,{h,ay:.974,al});const v=D.mod(vueltaG(D)+.0,1)*12,i=Math.floor(v),k=v-i,cy=b-h*(.974-.443);D.sp('mundo'+(i%12),a,cy,{h:2.16*s,al});if(k>.06)D.sp('mundo'+((i+1)%12),a,cy,{h:2.16*s,al:al*k})};
// lo del pizarron: se borra y se vuelve a escribir
const pizarron=(D,a,b,h,al)=>{D.sp('pizarron',a,b,{h,ay:.985,al});const n=D.veces('cambia'),u=D.hace('cambia'),s=h/3.66,W=192*s/48.6,H1=103*s/48.6,cx=a,cy=b-h*(.985-.385),X=k=>cx-W/2+W*k;
  const pon=(t,k,o)=>{if(o>.02)D.sp('gis'+t+k,X((k+.5)/6),cy,{h:H1,al:al*o})};
  if(u>=2.9||!n){for(let k=0;k<6;k++)pon(n%3,k,1);return}
  const e=D.lim(u/.95),w=D.lim((u-1.05)/1.6);for(let k=0;k<6;k++){pon((n+2)%3,k,D.lim((k+.6)/6*8-e*8+.6));pon(n%3,k,D.lim(w*6-k))}
  if(e<1){const x=X(e),y=cy+H1*.30*Math.sin(u*26);for(let i=0;i<7;i++){const v=u-.10*i;if(v>0)D.sp('polvo'+(i%2),X(D.lim(v/.95))+8*Math.sin(i*3),cy+H1*.30*Math.sin(v*26)+26*(u-v)*2,{h:34*h/178*(1+.4*i),al:.55*(1-i/7)*al})}D.sp('borrador',x,y,{h:22*h/178,giro:.25*Math.sin(u*26),al})}
  else if(w>0&&w<1){const x=X(w),y=cy+H1*.32*Math.sin(u*34);D.sp('polvo0',x,y+8,{h:22*h/178,al:.5*al});D.sp('tiza',x+6*h/178,y-7*h/178,{h:22*h/178,al,giro:.12*Math.sin(u*34)})}};
const PI2=Math.PI*2;
// el bote de lapices: cada uno sube con su banda; con la moneda brincan todos
const bote=(D,a,b,h,al)=>{const s=h/1.7,um=D.hace('moneda');D.sp('bote',a,b,{h,ay:.955,al});for(const i of [1,4,2,0,5,3]){const q=(i-2.5)/2.5,B=D.suena?D.b[i+1]:.30+.16*Math.sin(D.t*1.1+i*1.7),j=um<1.4?.35*Math.abs(Math.sin(um*9+i))*(1-um/1.4):0;D.sp('lapiz'+i,a+q*.34*s,b-(.62+.50*B+j-(i%2?.10:0))*s,{h:2.9*s,ay:.955,giro:q*.20,al})}D.sp('botefrente',a,b,{h,ay:.955,al})};
// el abaco: en cada alambre tres cuentas fijas y tres que corren con su banda
const abaco=(D,a,b,h,al)=>{const s=h/2.7;D.sp('abaco',a,b,{h,ay:.957,al});for(let i=0;i<5;i++){const y=b-(.957*2.7-(2.57-(2.02-.38*i)))*s,B=D.suena?D.b[i+1]:.5+.5*Math.sin(D.t*.7+i*1.3);D.sp('cuentas'+i,a-.67*s,y,{h:.42*s,al});D.sp('cuentas'+i,a+(.67-.62*D.lim(B))*s,y,{h:.42*s,al})}};
const libro=(D,a,b,h)=>{const u=D.hace('elige');D.sombra(a,b-2,h*1.12,.6);D.sp('abierto',a,b,{h,ay:.970});if(u<1.7){const f=u*7.5,k=Math.floor(f);if(k<12)D.sp('pagina'+(k%4),a,b,{h,ay:.970,al:u>1.5?(1.7-u)*5:1});D.luz(a,b-h*.42,h*.95*D.lim(u*5),'255,226,140',.75*D.lim(1.7-u))}else if(D.suena&&D.mod(D.t,9)<.54)D.sp('pagina'+Math.floor(D.mod(D.t,9)/.135),a,b,{h,ay:.970})};
const hora=D=>{if(D.hora!=null)return D.hora;const d=new Date();return d.getHours()+d.getMinutes()/60};
const taza=(D,a,b,h,al=1)=>{D.sp('taza',a,b,{h,ay:.95,al});for(let i=0;i<2;i++){const u=D.mod(D.t*.22+i*.5,1);D.sp('vapor',a-h*.12+5*Math.sin(D.t*.9+i*2),b-h*.80-h*.62*u,{h:h*(.75+.5*u),al:al*.75*Math.sin(D.PI*u),voltea:i>0,giro:.10*Math.sin(D.t*.7+i)})}};
// en la pared: la campanita cuelga de la regla junto a los creditos, y las letras brincan sobre la cola
const avisan=D=>{const u=D.hace('moneda'),v=D.hace('elige'),c=D.hace('cambia');if(u<2.8){const s=D.sv(D.lim(u/.25))*D.sv(D.lim((2.8-u)/.4));D.luz(1195,948,95,'255,206,110',.8*D.lim(u*8)*D.lim((1.7-u)*1.2),34);campana(D,806,921,8+62*s,Math.max(0,u-.15))}
  if(v<2.6)for(let i=0;i<5;i++){const w=v-.13*i;if(w<=0||w>1.9)continue;const k=w/1.9;D.sp(LETRAS[(i+D.veces('elige')*3)%8],930+168*i/4,921-Math.abs(Math.sin(k*D.PI*3))*(1-k)*22,{h:23*D.lim(w*6)*D.lim((1.9-w)*5),giro:.35*Math.sin(w*8+i)})}
  if(c<1.6){const k=D.sv(c/1.6),x=-40+k*(D.W+80);for(let i=0;i<6;i++)D.sp('polvo'+(i%2),x-26*i-10,918-6*i,{h:26+7*i,al:.5*(1-i/6)});D.sp('borrador',x,914+2*Math.sin(c*30),{h:26,giro:.05*Math.sin(c*30)})}};
DECO.fecha('maestro',{pie:14,nombre:'Día del Maestro',dias:'15 de mayo',aurora:['64,196,140','255,206,84','255,110,96','96,176,255'],
 dice:{moneda:'Suena la campana de la escuela',elige:'Se abre el libro y salen brincando las letras',cambia:'Gira el globo terráqueo y en el pizarrón se borra lo escrito y el gis escribe otra cosa',musica:'Los lápices de colores y las cuentas del ábaco suben y bajan con cada banda, y el búho lleva el ritmo',viste:'Reglas de madera con sus gises y su borrador encima de las barras, cordón dorado con borlas debajo, cantoneras de latón con su manzana; un lápiz va escribiendo la barra de la canción'},
 viste:{arriba:{img:'regla',alto:33,sube:.76,en:{barra:.78,buscar:.56,panel:.48,lista:.9,boton:.56,letras:.48,tarjeta:.52,pastilla:.40,marco:.66,casilla:.44,cubo:1.05}},abajo:{img:'cordon',alto:38,sube:.10,en:{buscar:.40,letras:.50,boton:.44,panel:.40,cubo:1}},esquina:{img:'cantonera',tam:62,ax:.12,ay:.12,en:{lista:1,panel:.8,buscar:.7},cuales:[0,1]}},
 gorro:{img:'birrete',alto:.92,dy:.50,giro:.07},onda:['#ffd24a','#ff6a5c','#57d39a','#7cc4ff'],cabeza:{img:'lapizcab',alto:62,dy:-3,luz:'255,232,160',giro:.02},
 alVestir(D,t,a,b,w,h){if(t==='lista'&&b+h<880)D.tira('cordon',a+10,b+h-3.0,w-20,30.4);const x=D.t;
  if(t==='boton'){if(a<600)D.sp('manzana',a+w-96,b+h-8,{h:38,ay:.93,giro:.10*Math.sin(x*1.7)+(D.suena?.06*D.golpe:0)});else buho(D,a+w-88,b+h-7,56,1,2)}
  else if(t==='lista'){buho(D,a+w-74,b-15,70,1,1);['letra0','letra1','letra2'].forEach((n,i)=>D.sp(n,a+74+31*i,b-28-(D.suena?7*D.b[i+1]:2*Math.sin(x*1.5+i)),{h:31,giro:.10*Math.sin(x*1.3+i)}))}
  else if(t==='buscar'){const k=.5-.5*Math.cos(x*.5);D.sp('lapizcab',a+w*.70+w*.2*k,b-12+3*Math.sin(x*9),{h:74})}
  else if(t==='panel'){D.sp('manzana',a+w-64,b-12,{h:34,ay:.93,giro:.08*Math.sin(x*1.4)});}
  else if(t==='barra'&&D.sinF)avisan(D);
  else if(t==='cubo'&&D.qui>.02){const k=D.lim(D.qui*1.4),y=1-D.sv(k);['letra0','letra1','letra2'].forEach((n,i)=>D.sp(n,a+w*(.07+.075*i),b-32-(60+20*i)*y-(D.suena?8*D.b[i+1]:3*Math.sin(x*1.5+i)),{h:38,al:k,giro:.08*Math.sin(x*1.2+i)}));D.sp('manzana',a+w*.88,b-14-80*y,{h:48,ay:.93,al:k,giro:.06*Math.sin(x*1.1)})}},
 arriba(D){const at=D.modo==='atraccion',e=at?1:.80,w=D.W/2+6,x=D.t,s=Math.exp(-D.hace('cambia')*1.4),um=Math.exp(-D.hace('moneda')*1.6),A={amp:2.4+9*s,n:14},yc=k=>-30+w*1.5/6.9*(.18+.613*(1-(2*k-1)**2));
  for(const k of [0,1])D.ondea('rama',k?D.W-w:0,-30,w,{...A,fase:k*2,voltea:!!k});
  // los dibujos de los ninos, prendidos con pinza: cada uno se mece con su banda
  [.395,.595,.795].forEach((k,i)=>{for(const j of [0,1]){const X=j?D.W-k*w:k*w,n=j?[1,5,2][i]:[4,0,3][i],B=D.suena?D.b[(i+j*4)%8]:0;D.cuelga('hoja'+n,X,yc(k)-7+D.olaY(k,{...A,fase:j*2}),0,{h:(at?118:100),ay:.03,hilo:0,amp:.07+.20*s+.10*um,gira:1.2,giro:(j?-1:1)*(.07-.10*i/2)+.06*(B-.4)*(i%2?1:-1)})}});
  // la campana de la escuela, en medio
  if(D.lis<1){const al=D.al;D.al=al*(1-D.lis);campana(D,D.W/2,-14,at?168:132,D.hace('moneda'));D.al=al}
  // las escuadras a la izquierda y el reloj del salon a la derecha, que da la hora de verdad
  D.cuelga('transportador',158*e,-14,0,{h:112*e,ay:.06,hilo:0,amp:.05,gira:1.3});D.cuelga('escuadra',88*e,-14,0,{h:186*e,ay:.05,hilo:0,amp:.045,gira:1.2,fase:2});
  const H=170*e,cx=D.W-74*e,cy=H*.573-6,u=H/3,hr=hora(D);D.sp('reloj',cx,cy,{h:H,ay:.573});D.sp('manecilla',cx,cy,{h:u*.68,ay:.88,sx:1.5,giro:PI2*D.mod(hr/12,1)});D.sp('manecilla',cx,cy,{h:u*.98,ay:.88,giro:PI2*D.mod(hr,1)});D.sp('manecilla',cx,cy,{h:u*.90,ay:.88,sx:.4,giro:PI2*D.mod(Math.floor(x)/60+.0,1)})},
 vuela(D){D.sube({s:['ga','gn','gb','ge','gm','gc','gp','gz'],n:12,tam:[26,48],vel:20,mece:24,sem:17,giro:.22,al:.95,fe:46})},
 abajo(D){const at=D.modo==='atraccion',no=D.modo==='normal',e=D.e;if(no){D.fila([['letra0',0,0,{pared:1}],['manzana',0,0,{pared:1}],['letra1',0,0,{pared:1}],['escuadra',0,0,{pared:1}],['taza',0,0,{pared:1}],['campana',0,0,{pared:1}],['letra2',0,0,{pared:1}]]);return}
  const y=D.y0-(at?19:9),vl=1-(at?D.lis:0);if(at)D.suelo('mesa',{n:2,baja:5,sobra:6,alto:.88});
  const pb=1122+(at?37*D.sv(D.lis):0);pizarron(D,pb,y-6*e,182*e,1);D.sombra(pb,y-6*e,130*e,.4);
  D.sombra(92,y,104*e,.6);globo(D,92,y,166*e,1);
  if(vl>.01){D.sombra(236,y,150*e,.6*vl);D.sp('libros',236,y+2,{h:78*e,ay:.985,al:vl});buho(D,232,y-64*e,136*e,vl);
   D.sombra(372,y,64*e,.6*vl);bote(D,372,y+2,80*e,vl);D.sombra(922,y,130*e,.6*vl);D.sp('libros',922,y+2,{h:66*e,ay:.985,al:vl,voltea:true});D.sp('manzana',930,y-54*e,{h:58*e,ay:.93,al:vl})}
  D.sombra(480,y,100*e,.6*vl);if(vl>.01)abaco(D,480,y+2,114*e,vl);libro(D,640,y+7*e,148*e);D.sombra(796,y,66*e,.6);taza(D,796,y+2,58*e)},
 delante(D){if(D.modo==='normal'){avisan(D);return}const u=D.hace('elige'),at=D.modo==='atraccion',e=D.e;if(u<3.2)saltan(D,LETRAS,640,D.y0-70*e,u-.12,{n:15,v:540*e+70,tam:[34,54],dur:3,sem:D.veces('elige')*9,abre:104,piso:D.y0-(at?14:8)})},
 // le ponen su estrella con 10 al disco elegido: baja el sello, la marca y se va
 elegido(D,a,b,m){const k=D.lim((m-.20)/.22),g=-.22+.05*Math.sin(D.t*1.6);if(k>0)D.sp('diez',a+4,b+4,{h:56*(k+.45*Math.sin(D.PI*k)),giro:g});if(m<.62){const p=m<.2?D.sv(m/.2):m<.3?1:1-D.sv((m-.3)/.32),y=-58*(1-p);D.sp('sello',a+4,b+14+y,{h:58,ay:.92,al:D.lim(m*12)*D.lim((.62-m)*7),giro:.10*(1-p)})}}
});
}
