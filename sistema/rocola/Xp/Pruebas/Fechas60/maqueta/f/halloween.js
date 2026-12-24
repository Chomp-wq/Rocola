// NOCHE DE BRUJAS. Moneda: las calabazas se rien en ola y avientan dulces. Elegir: un fantasma sale de atras de la portada. Cambia la cancion: los murcielagos de la rama se sueltan y cruzan. El bajo: late la luz de las calabazas y hierve el caldero.
{
const CAL=[['calabaza',40,84],['calabazalta',372,82],['calabaza',738,96],['calabazalta',1006,88],['calabaza',1238,92]],N6=6;
// cuanto se rie la calabaza que esta en x (0 = seria)
const risa=(D,x)=>{const u=D.hace('moneda')-x/D.W*.75;return u<0||u>2.1?0:Math.min(1,u*8)*Math.min(1,(2.1-u)*3)};
const bate=(D,s,f)=>'murci'+Math.floor(D.mod(D.t*(1.6+.5*D.az(s))+(f||0)+D.az(s+1),1)*N6)%N6;
// dulces que salen volando, caen al piso, rebotan y ahi se quedan un momento (nunca se van al agua)
const avientan=(D,a,b,u,o)=>{if(u<0||u>o.dur)return;const g=640;for(let i=0;i<o.n;i++){const q=(o.sem||0)+i*4.13,an=(-90+(D.az(q)-.5)*o.abre+(o.lado||0))*D.PI/180,v=o.v*(.50+.50*D.az(q+1)),h=o.tam[0]+(o.tam[1]-o.tam[0])*D.az(q+2),vy=-Math.sin(an)*v,vx=Math.cos(an)*v,F=o.piso-h*.40-5*D.az(q+3),t1=(vy+Math.sqrt(vy*vy+2*g*Math.max(1,F-b)))/g,w=g*t1-vy,T2=t1+.72*w/g;let X,Y,r;if(u<t1){Y=b-vy*u+.5*g*u*u;X=a+vx*u;r=q+u*7*(D.az(q+4)-.5)}else{const d=Math.min(u,T2)-t1;Y=F-.36*w*d+.5*g*d*d;X=a+vx*(t1+.5*d);r=q+t1*7*(D.az(q+4)-.5)*(1-d/(T2-t1))}D.sp(i%2?'dulce1':'dulce2',X,Y,{h:h*D.lim(u*8),al:D.lim((o.dur-u)*2),giro:r})}};
DECO.fecha('halloween',{pie:9,nombre:'Noche de Brujas',dias:'31 de octubre',aurora:['255,122,24','158,74,246','112,226,48','255,178,64'],
 dice:{moneda:'Las calabazas se ríen en ola y avientan dulces',elige:'Sale un fantasma de atrás de la portada y se va volando',cambia:'Los murciélagos de la rama se sueltan y cruzan la pantalla',musica:'La luz de las calabazas late con el bajo y el caldero hierve',viste:'Baba verde que escurre de las barras, telarañas en las esquinas y arañas que bajan'},
 viste:{arriba:{img:'baba',alto:32,sube:.42,en:{barra:.80,buscar:.80,panel:.68,lista:.88,boton:.62,tarjeta:.56,pastilla:.44,marco:.78,casilla:.50,cubo:1.15,letras:.46}},abajo:{img:'chorros',alto:34,sube:.10,en:{buscar:.62,letras:.50,boton:.48,panel:.55,cubo:1.05}}},
 gorro:{img:'gorro',alto:1.08,dy:.56,dx:0,giro:.06},onda:['#ff8a1c','#a35bff','#7be83a'],cabeza:{img:'calabaza',alto:30,dy:-3,rueda:true,luz:'255,150,40'},
 arriba(D){const w=D.W/2+26,um=D.hace('moneda'),uc=D.hace('cambia'),sac=Math.exp(-uc*1.8),A={amp:1.6+9*sac,n:12},e=D.modo==='atraccion'?1:.86;
  D.sp('telarana',0,0,{h:148*e,ax:0,ay:0,al:.9});D.sp('telarana',D.W,0,{h:148*e,ax:0,ay:0,al:.9,voltea:true});
  // lo que cuelga va detras de la rama: sale de ella
  const Y=x=>{const u=x<D.W/2?x/w:(D.W-x)/w;return D.olaY(u,{...A,fase:x<D.W/2?0:2})};
  const br=.5+.5*Math.sin(D.t*.7),far=(x,l,f)=>{const q=D.cuelga('farol',x,46+Y(x),l,{h:92*e,hilo:'#6d6482',gr:1.8,fase:f,amp:.05+.12*sac});if(!q[2]&&D.lis>=1)return;const X=q[0]-Math.sin(q[2]*1.5)*48*e,Z=q[1]+Math.cos(q[2])*50*e;D.luz(X,Z,30*e,'255,176,74',.72*D.late('vela',x))};
  far(196,44,.3);far(1086,44,2.1);
  D.cuelga('arana',322,44+Y(322),58+26*Math.sin(D.t*.5)+30*D.golpe*.4,{h:54*e,hilo:'#dfe6fb',gr:1.1,ay:.08});D.cuelga('arana',958,44+Y(958),66+30*Math.sin(D.t*.43+2),{h:46*e,hilo:'#dfe6fb',gr:1.1,ay:.08});D.cuelga('arana',1212,30,96+34*Math.sin(D.t*.37+4),{h:38*e,hilo:'#dfe6fb',gr:1,ay:.08});
  for(const k of [0,1]){const a=k?D.W-w:0,o={...A,fase:k*2,voltea:!!k};D.ondea('rama',a,-30,w,o);const [fw,fh]=D.mide('rama'),h=w*fh/fw;
   (DECO.puntos('rama')||[]).forEach((p,i)=>{const cal=i%3===1,u=k?1-p[0]:p[0],X=a+u*w,yy=-30+p[1]*h+D.olaY(u,o),ol=D.ola(um,X/D.W);D.luz(X,yy,(cal?15:8)+13*ol,cal?'255,142,34':i%3===0?'150,70,255':'110,232,40',cal?.42+.5*D.golpe+.8*ol:.75*D.late('foco',i+k*20)+.8*ol)})}
  // la familia de murcielagos que duerme colgada en medio: se suelta con el cambio de cancion y regresa
  const f=uc<6.2?D.sv((uc-5.2)/1):1;[[-46,0,72,.4],[6,8,92,1.7],[58,-2,64,3]].forEach((q,i)=>{const x=D.W/2+q[0],g=.05*Math.sin(D.t*1.3+q[3])+.10*D.racha(x)*.4;if(f>0)D.sp('murcicuelga',x,-6+q[1]-(1-f)*60,{h:q[2]*e,ay:.03,giro:g,al:f,voltea:i===1})})},
 vuela(D){
  D.cae({s:['hoja'],cuadros:6,n:15,tam:[18,34],vel:34,gira:.35,mece:44,sem:4});D.chispas({n:4,c:['255,150,50','150,240,70','190,110,255'],r:20});
  // un fantasmita que ronda entre las lapidas, al fondo
  if(D.modo!=='normal'){const a=D.t*.16,x=D.W*(.55+.27*Math.sin(a)),y=D.y0-(112+16*Math.sin(D.t*.8))*D.e,ap=D.hace('elige')<4?0:1;D.sp('fantasma',x,y,{h:74*D.e,al:.55*ap*D.z(x,y-20),voltea:Math.cos(a)>0,giro:.06*Math.sin(D.t*1.1)})}
  // tres murcielagos lejos, dando vueltas
  for(let i=0;i<3;i++){const a=D.t*(.20+.05*i)+i*2.1,x=D.W*(.5+.52*Math.sin(a)),y=(D.modo==='atraccion'?250:150)+60*Math.sin(a*1.9+i)+i*22,h=26+7*i;D.sp(bate(D,i*3.7),x,y,{h,al:.9*D.z(x,y),giro:.14*Math.cos(a)})}
  // el fantasma que sale de atras de la portada
  const u=D.hace('elige');if(u<3.6&&D.modo!=='normal'){const ex=D.modo==='extendido',P=D.portada,x0=ex?P[0]+20:P[0]+70,y0=ex?D.y0+66:300,y1=ex?D.y0-66:196,s=D.sv(u/.75),v=D.sv((u-1.35)/2.1),x=x0+(ex?1010:800)*v*v*(1-.0)+22*Math.sin(u*3.2)*(1-v),y=y0+(y1-y0)*s+(ex?-18:42)*Math.sin(D.PI*v)-(ex?20:26)*v+7*Math.sin(u*4.2),h=(ex?112:150)*(.7+.3*s),al=D.lim((3.6-u)/.8);
   D.luz(x,y,h*.55,'150,214,255',.34*al*s);for(let i=0;i<2;i++)D.sp('niebla',x0+(i?70:-60)+(i?26:-30)*u,(ex?D.y0-10:262)-16*u,{h:44+18*u,al:.8*D.sv(u/.5)*D.lim((2.4-u)/1.2),voltea:!!i,sx:.8});D.sp('fantasma',x,y,{h,al:.96*al,voltea:v<=.02,giro:.10*Math.sin(u*3)+.20*Math.sin(D.PI*v)})}},
 // cuando sale «Lo mas pedido», la fila del piso se hace chica (como si se hiciera para atras) para no quedar bajo el quinto renglon
 abajo(D){const k=D.chica?1:1-.50*D.sv(D.lis||0),e=D.e,p=D.pie;D.e=e*k;D.pie=p/k;this.piso(D);D.e=e;D.pie=p},
 piso(D){const W=D.W,at=D.modo==='atraccion',um=D.hace('moneda'),L=[];
  // las calabazas (serias o muertas de risa)
  const cal=CAL.map(([n,x,h],i)=>{const r=risa(D,x),u=um-x/W*.75;return [n==='calabaza'&&r>.25?'calabazarie':n,x,h,{pared:1,voltea:i%2===1,giro:r*.085*Math.sin(u*34+i),sy:1+r*.07*Math.abs(Math.sin(u*17+i))}]});
  L.push(['cerca',290,58,{lejos:1}],['cerca',926,56,{lejos:1}],['lapidacuervo',300,98,{lejos:1,pared:1}],['casa',1118,178,{pared:1,sombra:.6}],['arbol',116,180,{sombra:.5}]);
  L.push(['lapida',222,82,{}],['lapidacuervo',904,104,{voltea:true}],['lapida',838,64,{lejos:1,giro:.05}],['escoba',560,104,{giro:-.17}],['caldero',490,112],['gato',656,96],['velas',430,52],['velas',958,50,{voltea:true}],['calabazita',784,36],['calabazita',86,34,{voltea:true}],['calabazita',1196,38],...cal);
  if(!at&&D.modo==='extendido')L.splice(7,0);
  for(const q of L){q[3]=q[3]||{};if(q[3].sombra==null)q[3].sombra=0}
  D.fila(L);
  if(D.modo!=='normal'){const e=D.e,B=D.y0+2-D.pie*e;
   // el buho en la lapida: parpadea y voltea con la musica
   D.sp(D.mod(D.t,4.7)<.16||D.mod(D.t+1.9,7.3)<.14?'buhocierra':'buho',222,B-70*e,{h:58*e,ay:.98,giro:.07*Math.sin(D.t*.9)*(D.suena?1.6:1)});
   // la luz de cada calabaza sigue el bajo
   cal.forEach(([n,x,h,o],i)=>{const r=risa(D,x);D.luz(x,B-h*e*.36,h*e*(.38+.16*r),'255,142,30',.30+.62*D.golpe+.5*r+.05*Math.sin(D.t*7+i*2))});
   // ventanas de la casa: cada una con su banda
   (DECO.puntos('casa')||[]).forEach((p,i)=>{const h=178*e,w=h*199/212,X=1118+(p[0]-.5)*w,Y=B-(1-p[1])*h,k=D.b[i%8]||0,ti=Math.sin(D.t*13+i*5)*Math.sin(D.t*2.3+i*3)>.82?.35:1;D.luz(X,Y,17*e,'255,170,60',(.40+.62*k)*ti)});
   // el gato: ojos que brillan
   const [gw,gh]=[96*e,96*e];if(D.mod(D.t,5.3)>.18)for(const p of DECO.puntos('gato')||[])D.luz(656+(p[0]-.5)*gw,B-(1-p[1])*gh,8*e,'190,255,60',.75);
   for(const [x,h] of [[430,52],[958,50]])(DECO.puntos('velas')||[]).forEach((p,i)=>{const w=h*e*82/84,q=x===958?1-p[0]:p[0];D.luz(x+(q-.5)*w,B-(1-p[1])*h*e,10*e,'255,180,80',.6*D.late('vela',i+x))});
   // el caldero hierve: mas burbujas con mas musica
   const cx=490,cy=B-90*e;D.luz(cx,cy,42*e,'110,240,50',.28+.34*D.golpe,30*e);D.luz(cx,B-8*e,40*e,'255,130,40',.4*D.late('vela',3),15*e);
   for(let i=0;i<7;i++){const s=i*4.7,P=1.5+1.1*D.az(s),n=Math.floor(D.t/P+D.az(s+1)),u=D.mod(D.t/P+D.az(s+1),1),k=.35+.65*(D.b[i]||0),x=cx+(D.az(s+n)-.5)*74*e+5*Math.sin(u*9+s),y=cy-u*(26+54*k)*e,r=(7+12*k)*e*(u>.92?1+(u-.92)*7:1);D.sp('burbuja',x,y,{h:r,al:u>.92?(1-u)/.08:Math.min(1,u*8)})}
   // dulces que avientan al reirse
   if(um<4)cal.forEach(([n,x,h],i)=>{const u=um-x/W*.75-.12;if(u>0)avientan(D,x,B-h*e*.6,u,{n:6,v:(390+40*(i%2))*(.45+.55*e),tam:[20*(.5+.5*e),29*(.5+.5*e)],dur:2.3,abre:96,sem:i*17+D.veces('moneda')*5,piso:D.y0-(at?4:18)})})}
  D.suelo('suelo',{n:2,alto:.8});},
 // la nube de murcielagos: sale de la rama, pasa por delante de la portada y se va por arriba de los titulos
 delante(D){const u=D.hace('cambia'),um=D.hace('moneda');
  // en la pared: junto a los creditos se asoman tres calabazas, se rien y avientan sus dulces
  if(D.modo==='normal'&&um<3.3){D.luz(1195,948,95,'255,150,40',.8*D.lim(um*8)*D.lim((1.7-um)*1.2),34);['calabaza','calabazalta','calabaza'].forEach((n,i)=>{const v=um-.14*i,s=D.sv(v/.25)*D.sv((3.3-um-.06*i)/.3),x=868-66*i,h=[60,56,50][i],ri=v>.3&&v<2.3?1:0,b=984;if(v<=0||s<=0)return;const sal=v<.5?22*Math.sin(D.PI*v/.5):0;D.luz(x,b-h*.42-sal,h*.7*s,'255,142,30',.5+.3*ri);D.sp(n==='calabaza'&&ri?'calabazarie':n,x,b-sal,{h:h*s,ay:.94,giro:ri*.09*Math.sin(v*30+i),sy:1+ri*.07*Math.abs(Math.sin(v*15+i))});avientan(D,x,b-h*.6,v-.35,{n:4,v:235,tam:[20,25],dur:2.3,abre:80,lado:-52,sem:i*13+D.veces('moneda')*5,piso:986})})}
 if(u<3){const nor=D.modo==='normal',ex=D.modo==='extendido',n=nor?8:17,W=D.W;for(let i=0;i<n;i++){const s=i*5.3+D.veces('cambia')*3,k=(u-.45*D.az(s))/(1.7+.7*D.az(s+1));if(k<=0||k>=1)continue;const x=-90+(W+180)*Math.pow(k,1.12),d=(D.az(s+2)-.5),q=D.sv((x-330)/250);let y=ex?D.y0-70-70*D.az(s+2)+26*Math.sin(k*7+s):nor?D.mez(860,150,k)+d*260:D.mez(470+d*300,262+d*70,q);y+=14*Math.sin(u*9+s);const h=(nor?34:ex?38:50)+(nor?16:ex?24:44)*D.az(s+3);D.sp(bate(D,s,u*2.2),x,y,{h,al:Math.min(1,k*9,(1-k)*9),giro:-.22*Math.cos(k*5+s)})}}
  // en la pared el fantasma sale del disco elegido
  const v=D.hace('elige');if(v<2.2&&D.modo==='normal'&&D.portada){const [a,b]=D.portada,k=D.sv(v/2.2);D.sp('fantasma',a+20*Math.sin(v*4),b-40-150*k,{h:96,al:.9*Math.min(1,v*4,(2.2-v)*2),giro:.12*Math.sin(v*4)})}},
 // lo muy propio: aranas que bajan de la barra de letras por entre los discos, y de donde se escribe
 alVestir(D,t,a,b,w,h){if(t==='lista'&&b+h<880)D.tira('chorros',a+10,b+h-2.5,w-20,25.2);const baja=(x,y,l,s,f)=>D.cuelga('arana',x,y,l*(.55+.45*Math.sin(D.t*.45+f)),{h:s,hilo:'#e4eafc',gr:1.1,ay:.08,amp:.10,fase:f});
  if(t==='letras'){baja(222,b+h,74,30,0);baja(846,b+h,120,34,2.4)}else if(t==='buscar')baja(a+w-70,b+h,86,40,1);else if(t==='lista'&&w>300)baja(a+14,b+h,30,34,3);
  // telaranas en los rincones donde no hay letras; detras de un numero, apenas se notan
  const te=(X,Y,s,v,ab,al)=>D.sp('telita',X,Y,{h:s,ax:0,ay:0,voltea:v,sy:ab?-1:1,al:al==null?.85:al});
  if(t==='barra'){if(D.modo!=='extendido')te(0,b,62)}else if(t==='buscar'){te(a+w,b,46,true);te(a+w,b+h,46,true,1)}else if(t==='lista'){te(a,b,72,false,0,.34);te(a+w,b,72,true,0,.34)}else if(t==='panel'){te(a+w,b+h,40,true,1);te(a,b+h,40,false,1)}},
 // en la pared: un murcielago dormido cuelga de la esquina del disco elegido; al mover la eleccion se despierta, aletea y se vuelve a colgar
 elegido(D,a,b,m){if(m<1.15){const k=m/1.15;D.sp(bate(D,1,m*4),a+22+20*Math.sin(k*6),b+6-26*Math.sin(D.PI*k),{h:50,giro:.2*Math.sin(k*9)})}else D.sp('murcicuelga',a+20,b+1,{h:58,ay:.03,giro:.06*Math.sin(D.t*1.4)})}
});}
