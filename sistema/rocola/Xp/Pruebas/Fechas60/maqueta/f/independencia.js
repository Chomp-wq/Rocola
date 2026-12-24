// INDEPENDENCIA (13 al 16 de septiembre). La plaza de Dolores en noche de fiesta. La moneda: repica la campana. Elegir: sube un cohete y truena tricolor detras de la portada. Cambia la cancion: giran los rehiletes y cae papel. La musica: los focos del kiosco son sus barras.
{const VA=(q,d,n)=>{let u=q();return u<d?n*2*Math.PI*(u/=d,u*u*(3-2*u)):0};
DECO.fecha('independencia',{pie:9,nombre:'Independencia',dias:'13 al 16 de septiembre',aurora:['24,170,90','248,242,228','228,40,58','255,206,110'],
 dice:{moneda:'Repica la campana de Dolores y su sonido recorre toda la rocola',elige:'Suben tres cohetes y truenan uno verde, uno blanco y uno rojo',cambia:'Giran todos los rehiletes y cae papel de tres colores; en la pared brotan entre los discos',musica:'Los focos del kiosco suben y bajan con la canción',viste:'Trenza de listón y papel picado en todas las orillas'},
 viste:{arriba:{img:'trenza',alto:27,get sube(){return DECO.D.modo==='buscador'?.34:.60},en:{barra:.86,buscar:.50,panel:.48,lista:.80,boton:.56,tarjeta:.48,pastilla:.42,marco:.70,casilla:.44,cubo:.88,letras:.48}},abajo:{img:'flecos',alto:42,sube:.06,en:{buscar:.42,letras:.54,boton:.40,lista:.60,panel:.42,cubo:.68}}},
 alVestir(D,t,a,b,w,h){const g=.10*Math.sin(D.t*.7+a)+VA(()=>D.hace('cambia'),2.6,2),T={lista:46,panel:34,buscar:38,barra:D.modo==='buscador'?0:50,cubo:54}[t];
  if(T){const q=t==='barra'?[0,D.W]:[a+3,a+w-3];for(const X of q)D.sp('roseton',X,b+(t==='barra'?4:1),{h:T,giro:X>a+w/2?-g:g,al:t==='cubo'?D.qui:1})}
  // en la pared el sonido sale tambien de la pastilla de los creditos
  if(t==='barra'&&D.modo==='normal')D.estalla(['co0','co1','co2'],1196,b+26,D.hace('moneda'),{n:22,v:300,g:430,abre:176,dur:1.4,tam:[10,18],cuadros:4,sem:D.veces('moneda')*5});
  // el sonido de la campana corre por las orillas
  const u=D.hace('moneda');if(u<1.7&&w>90&&t!=='casilla'&&t!=='lente'){const p=D.sv(u/1.6),W=t==='barra'?D.W:w,A=t==='barra'?0:a;for(const s of [-1,1])D.luz(A+W*(.5+s*.5*p),b,Math.min(D.modo==='normal'?62:90,W*.22),'255,216,130',.95*Math.sin(Math.PI*D.lim(u/1.7)),13)}},
 gorro:{img:'sombrero',alto:1.12,dy:.38,giro:.10},onda:['#1fb562','#fbf6ea','#f0364a'],cabeza:{img:'rehilete',alto:32,dy:-1,rueda:1,luz:'255,226,150'},
 arriba(D){const at=D.modo==='atraccion',e=at?1:.86,W=D.W,w=W/2+26,um=D.hace('moneda'),uc=D.hace('cambia'),y0=-14,A={amp:2.2+7*Math.exp(-uc*1.5)*(uc<9?1:0),n:14},K=w/6.9,gira=VA(()=>uc,2.6,3);
  const cy=x=>{const k=x<W/2?x/w:(x-(W-w))/w,s=k*6.9-3.45;return y0+(.43-(.34-.60*(1-(s/3.45)**2)))*K*(at?1:.92)+D.olaY(x<W/2?k:1-k,{...A,fase:x<W/2?0:2})};
  // lo que cuelga por detras del papel
  const c=(n,x,y,l,h,o)=>D.cuelga(n,x,y,l,{h:h*e,hilo:'#d9b45c',...o});
  for(const s of [0,1]){const X=x=>s?W-x:x,la=(l,m)=>at?l:2*m;c('nido',X(161),-6,la(130,122),76);const r=D.cuelga('nido',X(at?333:408),-6,la(152,142),{h:1,al:.01,hilo:'#d9b45c'});if(!(D.lis>=1))D.sp('roseton',r[0],r[1]+(at?34:27),{h:at?76:64,giro:(s?-1:1)*(gira+.25*Math.sin(D.t*.6+s)+.12*D.golpe),al:1-D.lis})}
  // el papel picado: cada hoja se mueve sola; la campana las sacude en ola, del centro a las orillas
  for(let i=0;i<12;i++){const x=i<6?118+i*86:W-118-(11-i)*86,d=Math.abs(x-W/2)/W*2,v=um-d*.75,vc=uc-(1-d)*.3,sa=(v>0&&v<4?Math.exp(-v*1.5)*Math.sin(v*13):0)+(vc>0&&vc<4?Math.exp(-vc*1.3)*Math.sin(vc*10):0),r=D.racha(x),b=D.suena?D.b[i%8]:.2;
   D.sp('pic'+[0,1,2,3,4,5,5,4,3,2,1,0][i],x,cy(x),{h:97*e,ay:.05,giro:.030*r+.14*sa+.035*b*Math.sin(D.t*3+i),sx:1-.10*Math.abs(Math.sin(D.t*.9+i*1.7))-.12*Math.abs(sa)})}
  for(const k of [0,1]){const a=k?W-w:0;D.ondea('cuerda',a,y0,w,{...A,fase:k*2,voltea:!!k});(DECO.puntos('cuerda')||[]).forEach((p,i)=>{const X=a+(k?1-p[0]:p[0])*w,Y=y0+p[1]*w*98/690+D.olaY(p[0],{...A,fase:k*2});D.luz(X,Y,11+12*D.ola(um,Math.abs(X-W/2)/W*2,1.3,.14),'255,206,120',.62*D.late('foco',i+k*20)+.9*D.ola(um,Math.abs(X-W/2)/W*2,1.3,.14))})}
  // los faroles de las esquinas, en su mensula
  for(const k of [0,1]){const X=k?W+1:-1;D.sp('mensula',X,24,{w:86,ax:0,ay:.184,voltea:!!k});const q=D.cuelga('farol',k?W-57:57,27,1,{h:128*e,ay:.037,hilo:0,fase:k*2,amp:.05,gira:1.2});const Y=27+66*e,al=D.late('vela',k*3);D.luz(k?W-57:57,Y,38*e,'255,180,84',.85*al)}
  // la campana: se mece desde su eje; el badajo pega en cada vuelta
  D.sp('herraje',W/2,2,{h:66*e,ay:.40});const g=.018*Math.sin(D.t*1.2)+(um<4.6?.58*Math.exp(-um*.95)*Math.sin(um*6.4):0);
  for(let i=0;i<4;i++){const v=um-.24-i*.49;if(v>0&&v<.95)D.sp('aro',W/2,110*e,{h:(86+180*v)*e,al:.80*(1-v/.95)**1.5*Math.exp(-i*.45),suma:1,crudo:1})}
  D.sp('campana',W/2,27*e,{h:166*e,ay:.137,giro:g});if(um<3)D.luz(W/2+g*150,120*e,70*e,'255,214,130',.5*Math.exp(-um*1.2));
  // el papel que suelta la guirnalda al cambiar la cancion
  if(uc<3)for(let i=0;i<48;i++){const q=D.az(i+D.veces('cambia')*9),v=uc-.35*D.az(i*7.7);if(v<=0)continue;const X=D.az(i*3.1+D.veces('cambia'))*W+22*Math.sin(v*3+i),Y=70+v*(120+170*q);D.vuelta('co'+(i%3),4,v*(1.2+q)+q,X,Y,{h:20+15*q,al:D.lim((3-uc)/.8)*D.z(X,Y),giro:v*3*(q-.5)+i})}},
 // el cohete: sale del horizonte, pasa por detras de la portada y truena arriba
 cohete(D,n,x,y,tam,u,sube=.62){if(u<0||u>2.6)return;const b=D.y0-10;if(u<sube){const k=1-(1-u/sube)**2,Y=D.mez(b,y,k);for(let j=0;j<7;j++)if(Y+j*13<D.y0-12)D.luz(x+3*Math.sin(j*2.1+u*30),Y+j*13,13-j*1.3,'255,214,140',.95-.12*j);return}
  const v=u-sube,k=1-Math.exp(-v*4.2),al=D.lim((1.8-v)/1.1)**1.3;if(v<.28)D.luz(x,y,tam*.62,'255,246,220',.9*(1-v/.28));D.sp(n,x,y+14*v*v,{h:tam*(.22+.80*k),al,suma:1,crudo:1,giro:x*.01});if(v>.4)for(let i=0;i<9;i++){const g=i*.698+x,r=tam*.5*(.55+.4*D.az(i+x)),p=D.az(Math.floor(D.t*14)+i*3+x);D.luz(x+r*Math.cos(g),y+r*Math.sin(g)+26*v*v,9*p+2,({fuegov:'120,255,160',fuegob:'255,250,235',fuegor:'255,110,110'})[n],al*p)}},
 vuela(D){D.cae({s:['co0','co1','co2'],cuadros:4,n:18,tam:[12,21],vel:30,gira:.35,plano:.4,sem:3});D.chispas({n:3,c:['255,214,110','255,240,200'],r:24});
  const u=D.hace('elige'),C=this.cohete||DECO.F.independencia.cohete;if(u<4)if(D.modo==='atraccion'){C(D,'fuegov',470,214,214,u);C(D,'fuegob',790,246,176,u-.40);C(D,'fuegor',1092,250,186,u-.80)}else if(D.modo==='extendido'){C(D,'fuegov',110,350,190,u);C(D,'fuegob',470,598,140,u-.40);C(D,'fuegor',846,602,150,u-.80)}
  // en la pared: brotan rehiletes entre los discos y cae papel por los pasillos
  const c=D.hace('cambia');if(c<3.2&&D.modo==='normal')[14,222,430,638,846,1054,1266].forEach((X,i)=>{const t=c-.08*i,k=t<=0?0:t<2.3?1-Math.exp(-t*5)*Math.cos(t*9):1-D.sv((t-2.3)/.4);if(k>.03)D.sp('rehilete',X,D.y0-16,{h:46*k,giro:(i%2?-1:1)*14*(1-Math.exp(-t*1.1)),al:1.8});for(let j=0;j<4;j++){const q=D.az(i*4.1+j+D.veces('cambia')),v=c-.9*q;if(v>0)D.vuelta('co'+((i+j)%3),4,v*(1.4+q)+q,X+5*Math.sin(v*4+j),70+v*(300+110*q),{h:15,al:1.8*D.sv((3.2-c)/.5),giro:v*3*(q-.5)+j})}})},
 abajo(D){const at=D.modo==='atraccion',W=D.W,e=D.e,y0=D.y0,uc=D.hace('cambia'),um=D.hace('moneda'),R=(n,x,h,o)=>[n,x,h,o];
  D.fila([['parroquia',356,146,{lejos:1,pared:1,sombra:0,luces:[[.5,.70,22,'255,190,90',.5,'vela']]}],['castillo',64,182,{pared:1,sombra:0}],
   ['puesto',592,132,{pared:1,sombra:0,luces:[[.5,.55,40,'255,186,90',.55,'vela']]}],['kiosco',902,174,{pared:1,sombra:0,luces:[[.5,.52,46,'255,190,96',.62,'vela']]}],...(D.modo==='normal'?[['nopal',0,1,{pared:1}],['sombrero',0,1,{pared:1}],['maguey',0,1,{pared:1}]]:[])]);
  if(!e||D.modo==='normal')return;
  for(const [n,x,h,v] of [['nopal',474,66,0],['nopal',262,82,0],['maguey',146,64,0],['maguey',704,54,1],['maguey',806,46,0],['nopal',1034,72,1],['maguey',1212,86,1]])D.sp(n,x,y0-7*e,{h:h*e,ay:1,voltea:!!v});
  // los rehiletes en su palo: giran con el aire, dan el brinco con el bajo y se sueltan al cambiar la cancion
  [[212,96,0],[234,70,1],[756,92,2],[778,66,3],[1148,84,4]].forEach(([x,h,i])=>{const H=h*e,b=y0+2-D.pie*e;D.sp('palo',x,b,{h:H,ay:1});D.sp('rehilete',x,b-H*.97,{h:(52+8*(i%2?0:1))*e,giro:(i%2?-1:1)*(D.t*(.9+.7*D.viento)+.35*D.golpe+VA(()=>uc-i*.12<0?99:uc-i*.12,2.8,3))})});
  // las ruedas del castillo
  [[1.14,.86],[2.28,.64]].forEach(([z,d],i)=>{const cx=64,Y=y0+2-D.pie*e-(z+.07)/3.7*182*e,r=d*182/3.7*e,vv=(i%2?-1:1)*(D.t*.7+VA(()=>uc,3,4)+VA(()=>um-.2*i<0?99:um-.2*i,2.2,3));D.sp('girandula',cx,Y,{h:r*1.20,giro:vv});
   const c2=Math.max(um<2.6?Math.sin(Math.PI*D.lim((um-.2*i)/2.3)):0,D.suena?D.b[i*3]*.7-.15:0);if(c2>.06)for(let k=0;k<6;k++){const g=vv+k*1.047;D.luz(cx+r*.55*Math.cos(g),Y+r*.55*Math.sin(g),(5+10*c2)*e,['120,255,160','255,244,220','255,120,110'][k%3],c2)}});
  // los focos del kiosco: cada tramo es una banda de la cancion
  const kh=174*e,kw=kh*3.55/3.75,P=DECO.puntos('kiosco')||[];P.forEach((p,i)=>{const b=D.suena?D.b[Math.floor(i/P.length*8)]:.35+.35*Math.sin(D.t*1.8-i*.5)**2;D.luz(902+(p[0]-.5)*kw,y0+2-D.pie*e-(1-p[1])*kh,(6+7*b)*e,'255,208,120',.30+.85*b+D.ola(um,.70))});
  D.suelo('banqueta',{n:2,sobra:6,alto:.78});
  // lo que esta puesto encima de la cantera
  if(at){for(const [n,x,h,v] of [['sandias',430,40,0],['sombrero',1002,48,0],['jarrito',668,32,0],['jarrito',310,30,1]]){D.sombra(x,y0-19*e,h*1.4*e,.6);D.sp(n,x,y0-(n==='sombrero'?12:16)*e,{h:h*e,ay:1,voltea:!!v})}}},
 // la campanita que cuelga del marco: repica al mover la eleccion
 elegido(D,a,b,m){const k=Math.max(0,1-m/1.5),u=D.hace('elige');if(u<1.9)[['fuegov',62,64],['fuegob',116,96],['fuegor',170,62]].forEach((q,i)=>{const v=u-.16*i;if(v>0&&v<1.5)D.sp(q[0],a+q[1],b+q[2],{h:26+74*(1-Math.exp(-v*4)),al:(1-v/1.5)*.95,suma:1,crudo:1})});
  // la campanita del marco tambien repica con la moneda, con sus anillos de sonido
  const um=D.hace('moneda');for(let i=0;i<3;i++){const v=um-.10-i*.42;if(v>0&&v<.8)D.sp('aro',a+16,b+26,{h:40+46*v,al:.9*(1-v/.8)**1.3,suma:1,crudo:1})}
  D.sp('campana',a+16,b-6,{h:58,ay:.137,giro:.05*Math.sin(D.t*1.6)+.55*k*Math.sin(m*13)+(um<3?.62*Math.exp(-um*1.1)*Math.sin(um*11):0)})}
})}
// con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
{const f=DECO.F.independencia,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.57*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
