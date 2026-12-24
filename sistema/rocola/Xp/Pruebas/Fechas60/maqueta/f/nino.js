// DIA DEL NINO (30 de abril). Moneda: silba el tren y echa humo de algodon. Elegir: de la caja sorpresa brinca el resorte con su estrella. Cambia la cancion: el tren da la vuelta completa. La musica: rebota la pelota, gira el trompo, se mecen el caballito y los globos, y brincan los cubos con letras, uno por banda.
{
const L=1840,Vt=26;// lo que recorre el tren en una vuelta (la pantalla y su propio largo) y a que paso va
const pasoTren=D=>{const u=D.hace('cambia');return D.t*Vt+(u<3.6?L*D.sv(u/3.6):0)};
// en el escaparate la locomotora va y viene sin tapar al robot; al cambiar de cancion da la vuelta completa
const dondeTren=D=>{const u=D.mod(D.t/46,1),k=u<.5?D.sv(u*2):D.sv(2-u*2),b=470+650*k,c=D.hace('cambia');if(c>=3.6)return [b,b];const p=b+L*D.sv(c/3.6);return [D.mod(p,L),p]};
const humo=(D,a,b,t,k,n,h,al=1)=>{for(let i=0;i<n;i++){const u=D.mod(t*k+i/n,1),s=i*3.1+Math.floor(t*k+i/n)*1.7;D.sp('humo'+(i%2),a-26*u*u*(1+D.viento)+9*Math.sin(u*5+s),b-h*1.9*u,{h:h*(.35+.95*u),al:al*D.lim(u*7)*(1-u)**.8,giro:s+u})}};
// juguetes que saltan, caen, rebotan en el piso y se quedan quietos antes de irse
const saltan=(D,l,a,b,u,o)=>{if(u<0||u>o.dur)return;const g=720,f=o.piso;for(let i=0;i<o.n;i++){const q=(o.sem||0)+i*4.13,an=(-90+(D.az(q)-.5)*o.abre)*D.PI/180,v=o.v*(.45+.55*D.az(q+1)),h=o.tam[0]+(o.tam[1]-o.tam[0])*D.az(q+2),vy=-Math.sin(an)*v,vx=Math.cos(an)*v,F=f-h*.45,t1=(vy+Math.sqrt(vy*vy+2*g*Math.max(1,F-b)))/g,w=g*t1-vy,T2=t1+.76*w/g;let Y,X;if(u<t1){Y=b-vy*u+.5*g*u*u;X=a+vx*u}else if(u<T2){const d=u-t1;Y=F-.38*w*d+.5*g*d*d;X=a+vx*(t1+.6*d)}else{Y=F;X=a+vx*(t1+.6*(T2-t1))+vx*.25*(1-Math.exp(-2*(u-T2)))}D.sp(l[i%l.length],X,Y,{h,al:D.lim((o.dur-u)*2.2)*(D.modo==='atraccion'&&X>604?D.lim((Y-h*.5-704)/12):1),giro:(X-a)/(h*.6)+q})}};
const gorra=D=>{const F=DECO.F.nino.gorro;F.img='gorra'+Math.floor(D.mod(D.t*(D.suena?7+5*D.b[6]:3),1)*4)};
// brincan pelotitas y bloques en la orilla de una pastilla de la barra
const brincan=(D,a,b,w,u)=>{if(u>2.6)return;for(let i=0;i<5;i++){const v=u-.12*i;if(v<=0||v>1.9)continue;const k=v/1.9,y=Math.abs(Math.sin(k*Math.PI*3))*(1-k)*24;D.sp(i%2?'monito':'pelota',a+14+(w-28)*i/4,b-8-y,{h:(i%2?11:15)*D.lim(v*6)*D.lim((1.9-v)*5),giro:v*6+i})}};
// en la pared, con la moneda: el tren de madera pasa por la barra de la rocola, frena junto a los creditos y silba
const pasaTren=(D,u)=>{if(u>4.4)return;D.luz(1195,948,95,'255,226,150',.8*D.lim(u*8)*D.lim((1.7-u)*1.2),34);const k=D.lim(u/1.9),v=1-(1-k)**2.2,a=470+396*v,y=985,al=X=>D.lim((X-392)/40)*D.lim((4.4-u)*2.2),pr=396*v;
  for(let j=0;j<40;j++){const t0=j<28?1.9*(1-(1-j/28)**(1/2.2)):1.9+.09*(j-28),w=u-t0;if(w<=0||w>1.5)continue;const t=w/1.5,a0=470+396*(1-(1-D.lim(t0/1.9))**2.2)+19,X=a0-26*t,Y=y-48-6*t**.6+3*Math.sin(j*2.3);D.sp('humo'+(j%2),X,Y,{h:13+17*t,al:.95*D.lim(w*9)*D.lim((1-t)*1.6)*al(X),giro:j+t})}
  for(const [n,d,h] of [['vagonc',127,38],['vagonb',88,38],['vagona',49,38],['loco',0,46]]){const X=a-d,A=al(X);if(A<=0)continue;const [fw,fh]=D.mide(n),w=h*fw/fh,P=DECO.puntos(n)||[],Y=y-Math.abs(Math.sin(pr*.12+d))*1.1;D.sp(n,X,Y,{h,ay:.935,al:A});for(const q of P.slice(0,n==='loco'?3:2))D.sp('rueda',X+(q[0]-.5)*w,y-6,{h:h*.30,giro:pr/6.5,al:A})}};
// un papalote con su cola de monitos y su hilo hasta (c,d)
const papalote=(D,n,a,b,h,c,d,i)=>{const x=D.t,X=a+16*Math.sin(x*.5+i)+22*D.viento*D.racha(a),Y=b+10*Math.sin(x*.77+i*2),g=.16*Math.sin(x*.62+i)+.12*(i?1:-1),al=D.z(X,Y,30);if(al<.02)return;
  const px=X-Math.sin(g)*-h*.10,py=Y+h*.08,dx=c-px,dy=d-py,l=Math.hypot(dx,dy);D.sp('hilo',px,py,{h:l,ay:0,sx:1.4/(l*.06),giro:-Math.atan2(dx,dy),al:.38*al});
  let qx=X-Math.sin(g)*h*.45,qy=Y+Math.cos(g)*h*.45;for(let k=0;k<6;k++){const w=.55*Math.sin(x*2.6-k*.75+i)*(.4+k*.12)+.25*(i?-1:1);qx+=Math.sin(w)*h*.135;qy+=Math.cos(w)*h*.135;D.sp('monito',qx,qy,{h:h*.125,giro:-w,al})}
  D.sp(n,X,Y,{h,giro:g,al})};
const LET=['D','I2','A','','D','E','L','','N','I','N2','O'];
const juguetes=(D,ch)=>{const at=D.modo==='atraccion',no=D.modo==='normal',e=D.e,x=D.t;if(!no)D.pie=(at?34:20)/ch;
  if(at)D.suelo('tapete',{n:2,baja:6,sobra:4});const y=D.y0+2-D.pie*(no?.3:e),b=i=>D.suena?D.b[i]:.25+.12*Math.sin(x*1.3+i);
  D.fila([['castillo',1052+(at?40*D.sv(D.lis):0),at?160:172,{lejos:1,al:1.25}],['oso',84,150,{pared:1,luces:0,giro:.03*Math.sin(x*1.4)+(D.suena?.05*(b(1)-.4):0)}],['cubosabc',196,82,{pared:1}],['robot',1206,152,{pared:1,giro:.035*Math.sin(x*2.1)*(D.suena?1+b(3):.6),luces:[[.5,.07,20,'255,90,70',.8*(.5+b(5)),'foco']]}],['balero',466,104,{pared:1,giro:.05*Math.sin(x*1.1)}],['caja',604,102,{pared:1}],['trompo'+Math.floor(D.mod(x*(5+8*b(4)),1)*4),712,70,{pared:1,giro:.12*Math.sin(x*3.1)*(1.3-b(4))}],['canicas',918,28,{}]].filter(q=>no?q[0]!=='castillo':q[0]!=='caja').concat(no?[['pelota',900,60,{pared:1}]]:[]).map(q=>{if(at)q[3]={al:1.25,...q[3],lejos:1};return q}));
  if(no)return;
  // el caballito se mece sobre su balancin
  const g=.10*Math.sin(x*2.2)*(D.suena?.6+1.1*b(2):.7);D.sombra(330,y,130*e,.5);D.sp('caballito',330+g*40*e,y+2,{h:140*e,ay:1,giro:g});
  // la pelota rebota con el bajo y se aplasta al caer
  const p=D.suena?D.lim(1-D.golpe)**.5:Math.abs(Math.sin(x*2.6)),al=Math.sin(D.PI*D.lim(D.suena?p*.92:.5))*0+p,H1=al*46*e,X=820+20*Math.sin(x*.6);D.sombra(X,y,58*e*(1-.3*al),.7*(1-.5*al));D.sp('pelota',X,y-29*e*(.86+.14*al)-H1,{h:58*e,giro:x*.9,sy:.84+.16*D.lim(al*4)});
  // el tren: locomotora y tres vagones; las ruedas giran lo que avanza
  const [a,pr]=dondeTren(D),yt=D.y0-(at?9:14),um=D.hace('moneda'),brinca=i=>Math.abs(Math.sin(pr*.09+i*1.3))*1.2+(um<1.6?3*Math.abs(Math.sin(um*14+i))*(1-um/1.6):0);
  [['loco',0,96],['vagona',122,84],['vagonb',228,84],['vagonc',334,84]].forEach(([n,d,h],i)=>{const c=D.mod(a-d*e*.98,L),X=c>L-120?c-L:c;if(X<-110||X>D.W+110)return;const hh=h*.98*e,[fw,fh]=D.mide(n),w=hh*fw/fh,Y=yt-brinca(i),P=DECO.puntos(n)||[];D.sombra(X,yt+1,w*.95,.6);
   D.sp(n,X,Y,{h:hh,ay:.935});for(const q of P.slice(0,n==='loco'?3:2))D.sp('rueda',X+(q[0]-.5)*w,yt-13.5*e,{h:29*e,giro:pr/(14*e)});
   if(n==='loco'){const cx=X+(P[3][0]-.5)*w,cy=Y-(.935-P[3][1])*hh;const cr=D.hace('cambia')<3.6?1:0;humo(D,cx,cy,x,cr?.9:.42,cr?7:3,(cr?40:24)*e,cr?.95:.8);D.luz(X+(P[4][0]-.5)*w,Y-(.935-P[4][1])*hh,30*e,'255,232,170',.7+.3*D.golpe);
    if(um<3.7){// silba: chorro de humo de algodon por la chimenea y dos vaporcitos a los lados
     for(let j=0;j<18;j++){const v=um-.085*j;if(v<=0||v>2.1)continue;const t=v/2.1,z=D.az(j+D.veces('moneda')*5);D.sp('humo'+(j%2),cx-(20*t+250*t**1.5)*e+(z-.5)*30*t,cy-(16+(58+26*z)*(1-(1-t)**2.2))*e,{h:(24+50*t)*e*(.8+.4*z),al:D.lim(v*9)*D.lim((2.1-v)*1.3)*.95,giro:z*6+t})}
     for(const s of [-1,1])for(let j=0;j<4;j++){const v=um-.12*j;if(v<=0||v>1)continue;D.sp('humo'+(j%2),X+w*.30+s*(24+90*v)*e,yt-10*e-16*v,{h:(14+24*v)*e,al:(1-v)*.9})}
     D.luz(cx,cy-20,70*e*D.lim(um*6),'255,226,150',.6*D.lim(1.4-um))}}});
  // la caja sorpresa, delante de la via
  if(D.hace('elige')>=3||!at){D.sombra(572,D.y0+1,84*e,.7);D.sp('caja',572,D.y0+3-(at?0:18),{h:112*e,ay:1})}};
DECO.fecha('nino',{pie:15,nombre:'Día del Niño',dias:'30 de abril',aurora:['255,84,84','255,206,60','74,160,255','96,214,110'],
 dice:{moneda:'Silba el tren de madera y echa humo de algodón',elige:'Brinca el resorte de la caja sorpresa con su estrella',cambia:'El tren da la vuelta completa por toda la rocola',musica:'Rebota la pelota, gira el trompo, se mece el caballito y brincan los cubos con letras',viste:'Bloques de construcción encima de las barras, collares de cuentas debajo, crayones en las esquinas; la barra de la canción es la vía del tren'},
 viste:{arriba:{img:'bloques',alto:31,sube:.70,en:{barra:.82,buscar:.62,panel:.58,lista:.95,boton:.62,letras:.50,tarjeta:.56,pastilla:.46,marco:.78,casilla:.50,cubo:1.1}},abajo:{img:'cuentas',alto:32,sube:.06,en:{buscar:.50,letras:.48,boton:.44,panel:.46,cubo:1.05}},esquina:{img:'crayones',tam:66,ax:.17,ay:.17,en:{lista:1,panel:.8,buscar:.7},cuales:[0,1]}},
 gorro:{img:'gorra0',alto:.84,dy:.56,giro:.08},onda:['#ff5148','#ffd02e','#42a5ff','#54cf66'],cabeza:{img:'locomini',alto:30,dy:-9,luz:'255,220,150'},
 alVestir(D,t,a,b,w,h){if(t==='lista'&&b+h<880)D.tira('cuentas',a+10,b+h-1.5,w-20,25.6);const x=D.t;gorra(D);
  if(t==='boton'){if(a<600){// una pelota que rebota en BUSCAR
    const f=D.suena?1-D.golpe*.8:.5+.5*Math.sin(x*2.4),y=Math.abs(Math.sin(x*3.1));D.sp('pelota',a+w-96,b+h-21-15*y*(D.suena?f:1),{h:27,giro:x*1.6,sy:1-.18*(1-y)})}
   else D.sp('trompo'+Math.floor(D.mod(x*9,1)*4),a+w-88,b+h-8,{h:38,ay:1,giro:.13*Math.sin(x*3.3)})}
  else if(t==='lista'){// un trenecito corre por encima de la lista
    const k=D.mod(x*.05,1),A=D.sv(D.lim(k*9))*D.sv(D.lim((1-k)*9));[['loco',0,34],['vagonb',-44,26],['vagona',-84,26]].forEach(([n,d,q])=>{const X=a+40+k*(w-80)+d;if(X>a+16){const [fw,fh]=D.mide(n),P=DECO.puntos(n)||[];D.sp(n,X,b-19,{h:q,ay:.935,al:A});for(const z of P.slice(0,n==='loco'?3:2))D.sp('rueda',X+(z[0]-.5)*q*fw/fh,b-23,{h:q*.32,giro:k*(w-80)/5,al:A})}})}
  else if(t==='buscar')D.sp('trompo'+Math.floor(D.mod(x*9,1)*4),a+w-90,b-9,{h:34,ay:1,giro:.13*Math.sin(x*3.3)});
  else if(t==='panel')D.sp('pelota',a+w-70,b-20-13*Math.abs(Math.sin(x*3)),{h:26,giro:x*1.6});
  else if(t==='barra'&&D.sinF){pasaTren(D,D.hace('moneda'));brincan(D,916,931,197,D.hace('elige'))}
  else if(t==='cubo'&&D.qui>.02){const k=D.lim(D.qui*1.4);D.sp('trompo'+Math.floor(D.mod(x*9,1)*4),a+w*.84,b-15-60*(1-D.sv(k)),{h:58,ay:1,giro:.12*Math.sin(x*3.3),al:k});D.sp('cubosabc',a+w*.13,b-14-70*(1-D.sv(k)),{h:54,ay:1,al:k})}},
 arriba(D){const e=D.modo==='atraccion'?1:.80,w=D.W/2+6,s=Math.exp(-D.hace('cambia')*1.4),A={amp:2.6+11*s,n:14},x=D.t;
  const alza=X=>{const u=Math.abs(X-D.W/2)/(D.W/2),k=(u*D.W/2)/w;return -30+184*(.052+.515*(1-(2*k-1)**2))};
  for(const k of [0,1])D.ondea('rama',k?D.W-w:0,-30,w,{...A,fase:k*2,voltea:!!k});
  // rehiletes que giran con el aire y mas rapido con la musica
  for(const [X,h,q] of [[D.W/2,88,0],[206,72,1],[D.W-206,72,2]]){const Y=X===D.W/2?18:alza(X)+4;D.sp('rehilete',X,Y,{h:h*e,giro:x*(1.1+.3*q)*(q===1?-1:1)+(D.suena?.5*Math.sin(x*.8+q):0)+8*(1-Math.exp(-Math.min(9,D.hace('cambia'))*.9))})}
  // cubos de madera con letras que dicen DIA DEL NINO: cada uno brinca con su banda
  LET.forEach((l,i)=>{if(!l||D.lis>=1)return;const X=D.W/2+(i-5.5)*(e===1?66:58),q=X<D.W/2?1-(D.W/2-X)/w:0,Y=alza(X)+(i===5||i===6?10:0);D.cuelga('cubo'+l,X,Y,8+(e===1?30:18)*(i%2)+(D.suena?16*D.b[i%8]*e:3*Math.sin(x*1.2+i)),{h:82*e,al:1-(D.lis||0),hilo:'#f0dcb0',gr:2,gira:1.2,amp:.06+.22*s})});
  // los globos que se fueron al techo: rebotan contra el con el bajo
  for(const i of [0,1])D.sp('globos',i?D.W+6:-6,-16+(D.suena?-7*D.b[i]:3*Math.sin(x*.9+i)),{h:236*e,ax:.0,ay:.02,voltea:!!i,giro:.022*D.racha(i?1200:60)+.015*Math.sin(x*.8+i)})},
 vuela(D){gorra(D);const at=D.modo==='atraccion',y0=D.y0,x=D.t;
  D.sube({s:['burbuja'],n:13,tam:[18,46],vel:26,mece:26,sem:41,giro:.3,al:.95,fe:40});
  if(D.modo==='normal')return;
  if(at){const k=1-.5*D.sv(D.lis||0);papalote(D,'papalote1',1196,286,108,1168,y0-20-66*k,1);papalote(D,'papalote2',42,330,80,104,y0-20-100*k,0)}else{papalote(D,'papalote2',92,330,86,98,y0-78,0)}
  // un avioncito de papel que cruza planeando
  const k=D.mod(x/11,1),X=-60+k*(D.W+120),Y=(at?232:250)+34*Math.sin(k*9)-26*k;D.sp('avion',X,Y,{h:30,giro:.30*Math.cos(k*9)-.12,al:D.lis>.5?0:Math.max(at?.0:.0,D.z(X,Y,26))})},
 // en la lista «Lo mas pedido» toda la jugueteria se hace chica para no estorbar el quinto renglon
 abajo(D){const k=D.modo==='atraccion'&&!D.chica?1-.5*D.sv(D.lis||0):1,e=D.e,p=D.pie;D.e=e*k;juguetes(D,k);D.e=e;D.pie=p},
 // el resorte brinca por delante de la portada con su estrella, avienta juguetes y se vuelve a guardar. En la pared sale por la pastilla de la cola
 delante(D){const u=D.hace('elige'),no=D.modo==='normal';if(no){pasaTren(D,D.hace('moneda'));brincan(D,916,931,197,u)}if(u>=3||!D.portada)return;const e=D.e,at=D.modo==='atraccion';
  if(no){const sy=u<.1?.1:u<2.2?1+.4*Math.exp(-u*2.2)*Math.cos(u*13):Math.max(.05,1-(u-2.2)/.4);if(u<2.6)D.sp('resorte',1055,936,{h:60,ay:1,sy,giro:.2*Math.sin(u*7)*Math.exp(-u)});return}
  const X=572,y=D.y0+3-(at?0:18),sy=u<.12?.12:u<2.45?1+.42*Math.exp(-(u-.12)*2.1)*Math.cos((u-.12)*13):Math.max(.12,1-(u-2.45)/.32),ab=u>.06&&u<2.8,g=.16*Math.sin(u*7)*Math.exp(-u*.9);
  D.sombra(X,D.y0+1,84*e,.7);D.sp(ab?'cajaabierta':'caja',X,y,{h:112*e,ay:1});if(!ab)return;const h=(at?205:150)*e;D.sp('resorte',X,y-42*e,{h,ay:.985,sy,giro:g});D.sp('cajafrente',X,y,{h:112*e,ay:1});
  const Y=y-42*e-h*.74*Math.min(1.2,sy);D.luz(X+g*h*.7,Y,96*e*D.lim(u*5),'255,224,120',.7*D.lim(1.5-u));saltan(D,['pelota','cubosabc','yoyo','monito','pelota','canicas'],X,Y+20*e,u-.12,{n:17,v:430*e+50,tam:[17,30],dur:2.8,sem:D.veces('elige')*9,abre:150,piso:D.y0-(at?3:20)})},
 // el yoyo que cuelga de la esquina del disco elegido: sube y baja; al mover la eleccion se suelta hasta abajo y regresa
 elegido(D,a,b,m){const k=m<1.6?Math.abs(Math.sin(m*3.93))*(m<.8?1:.5):.10+.08*Math.sin(D.t*1.7),l=10+74*k;D.sp('hilo',a+8,b+2,{h:l,ay:0,sx:1.6/(l*.06),al:.9});D.sp('yoyo',a+8,b+2+l+14,{h:36,giro:l*.13});D.sp('monito',a+9,b+4,{h:19,giro:-.2})}
});
}
