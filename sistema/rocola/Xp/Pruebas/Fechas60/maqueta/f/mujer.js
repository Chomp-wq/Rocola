// DIA DE LA MUJER (8 de marzo). La moneda: se abren flores por toda la guirnalda, de en medio hacia los lados. Elegir: de atras de la portada salen flores que dibujan en el cielo el simbolo de la mujer. Cambia la cancion: la jacaranda suelta sus flores. La musica: cada mata de lavanda se mece con su parte del sonido, de los graves a los agudos.
{
const FILA=[['arbol',94,182,{pared:1}],['macetav',262,72],['bici',394,128,{pared:1}],['jaula',604,156,{pared:1}],['regadera',728,112,{pared:1}],['libros',906,94],['macetav',1034,66,{voltea:true}],['arbol',1186,182,{pared:1,voltea:true}]];
// las matas de lavanda: [x, alto, imagen, banda]
const LA=[[194,88,0,0],[318,66,1,1],[508,92,1,2],[672,68,0,3],[812,94,0,4],[982,72,0,6],[1100,90,1,7]];
// el simbolo de la mujer en 34 puntos (aro, palo y travesano), con el aro de radio 1 y centro en 0,0
const VENUS=(()=>{const P=[];for(let i=0;i<20;i++)P.push([Math.sin(i/10*Math.PI),-Math.cos(i/10*Math.PI)]);for(let i=1;i<=8;i++)P.push([0,1+1.95*i/8]);for(const x of [-.78,-.52,-.26,.26,.52,.78])P.push([x,2.10]);return P})();
// las flores de la moneda: [x, orilla de abajo de la guirnalda] medidas en la imagen de la rama (0 a 1)
const OR=[[.045,.52],[.136,.73],[.227,.80],[.318,.76],[.409,.79],[.5,.91],[.591,.83],[.682,.75],[.773,.77],[.864,.74],[.955,.47]];
const FL=['blanca','violetaf','mimo'];
// las flores que se abren con la moneda; se quedan 12 s y se cierran. d: que tan lejos de en medio (0 a 1)
const abre=(D,d)=>{const u=D.hace('moneda')-.15-.9*d;if(u<0||u>13)return 0;if(u>12)return 1-D.sv(u-12);return u<.55?D.sv(u/.4>1?1:u/.4)*(1+.30*Math.sin(D.PI*Math.min(1,u/.55))):1};
const cae=(D,x)=>{const u=D.hace('cambia')-.10-.55*Math.abs(x/D.W-.5)*2;return u<0||u>3?0:Math.exp(-u*1.5)};
DECO.fecha('mujer',{pie:11,nombre:'Día de la Mujer',dias:'8 de marzo',aurora:['160,110,255','206,150,255','120,190,140','236,226,255'],
 dice:{moneda:'Las flores se abren en ola, de en medio hacia los lados',elige:'De atrás de la portada salen flores que dibujan en el cielo el símbolo de la mujer',cambia:'La jacaranda suelta sus flores',musica:'Cada mata de lavanda se mece con su parte de la música',viste:'Ramas de jacaranda con mimosa y flores blancas crecen por las orillas de las barras, los botones y las portadas'},
 viste:{arriba:{img:'jacacap',alto:37,sube:.68,en:{get barra(){return DECO.modo==='extendido'?1.08:.72},buscar:.62,panel:.56,lista:.76,boton:.60,tarjeta:.60,pastilla:.40,marco:.80,casilla:.47,cubo:1.22,letras:.48}},abajo:{img:'jacabajo',alto:34,sube:.10,en:{buscar:.5,letras:.40,boton:.46,lista:.62,panel:.48,cubo:1.05}},esquina:{img:'esquina',tam:98,ax:.36,ay:.38,cuales:[0],en:{lista:.95,panel:.80}}},
 gorro:{img:'gorro',alto:.62,dy:.42},onda:['#a878ff','#efe6ff'],cabeza:{img:'blanca',alto:30,dy:0,luz:'255,226,150'},
 alVestir(D,t,a,b,w,h){if(t==='barra')DECO.F.mujer.cabeza.alto=28*(1+.30*D.golpe);if(t==='cubo')D.sp('esquina',a-3,b-3,{h:96*(.86+.14*D.sv(D.qui)),ax:.36,ay:.37,al:D.sv(D.qui)});
  // al echar la moneda, las orillas tambien florecen
  if((t==='barra'||t==='letras'||t==='buscar')&&D.hace('moneda')<14){const n=Math.round(w/130);for(let i=0;i<n;i++){const u=(i+.5)/n,s=abre(D,Math.abs((a+w*u)/D.W-.5)*2);if(s>.02)D.sp(FL[i%3],a+w*u,b+(t==='barra'&&D.modo!=='extendido'?2:-3),{h:(t==='barra'?34:24)*s,giro:(1-s)*2+i})}}},
 arriba(D){const w=D.W/2+10,e=D.modo==='atraccion'?1:.86,uc=D.hace('cambia'),A={amp:2.4+9*cae(D,640),n:14};for(const k of [0,1])D.ondea('rama',k?D.W-w:0,-70,w,{...A,fase:k*2,voltea:!!k});
  const c=(n,x,y,l,h,lu)=>{const r=D.cuelga(n,x,y,l,{h:h*e,hilo:'#cdb6f2',fase:x*.013,amp:.05+.40*cae(D,x)});if(lu)D.luz(r[0]-Math.sin(r[2])*h*.62*e,r[1]+h*.68*e,26*e,'190,150,255',.42*D.late('vela',x))};
  c('frasco',108,88,40,78,1);c('colgajo',208,84,30,100);c('dijev',334,96,26,100);c('frasco',456,84,44,78,1);c('frasco',824,84,44,78,1);c('dijev',946,96,26,100);c('colgajo',1072,84,30,100);c('frasco',1172,88,40,78,1);
  // en medio, el simbolo de la mujer hecho de flores
  const g=.016*Math.sin(D.t*1.2)+.010*D.viento*D.racha(640)+.045*Math.exp(-uc*1.1)*Math.sin(uc*5),um=D.hace('moneda'),pu=um<2?1+.05*Math.exp(-um*2.4)*Math.sin(um*9):1;if(um<3)D.luz(640,78*e,120*e,'214,180,255',.6*Math.exp(-um*1.1)*D.lim(um*6));D.sp('corona',640,-7,{h:240*e*pu*(1-.40*D.sv(D.lis||0)),ay:0,giro:g});
  // las flores que se abren con la moneda, por la orilla de abajo de la guirnalda y otras mas arriba
  if(um<14)for(const k of [0,1])for(let i=0;i<19;i++){const ab=i<11,o=ab?OR[i]:[(OR[i-11][0]+OR[i-10][0])/2,(OR[i-11][1]+OR[i-10][1])/2-.24],u=o[0],x=k?D.W-w*u:w*u,s=abre(D,Math.abs(x/D.W-.5)*2);if(s<.02||Math.abs(x-640)<70*e)continue;const y=-70+o[1]*w*.297-(ab?16:0)+D.olaY(u,{...A,fase:k*2}),q=D.az(i*3.1+k*7);if(s>1.02)D.luz(x,y,28,'255,240,214',.9*(s-1)/.3);D.sp(FL[(i+k)%3],x,Math.max(12,y),{h:(ab?42+10*q:32+8*q)*s*e,giro:(1-Math.min(1,s))*2.4+.12*Math.sin(D.t*1.3+i)+q})}},
 vuela(D){D.cae({s:['flor'],cuadros:6,n:14,tam:[18,32],vel:30,gira:.45,mece:26,sem:3});D.chispas({n:4,c:['214,190,255','246,240,255'],r:14});
  // la jacaranda suelta sus flores
  const u=D.hace('cambia');if(u<4.4&&D.modo!=='normal')for(let i=0;i<52;i++){const q=D.az(i*1.9+D.veces('cambia')*13),x0=D.W*(i+D.az(i*3.7))/52,v=u-.55*Math.abs(x0/D.W-.5)*2-.9*D.az(i*4.3);if(v<0||v>3.2)continue;const fin=D.y0-8+18*q*(D.modo==='atraccion'?1:0),y0=60+70*D.az(i*2.3),y=Math.min(fin,y0+30*v+(D.modo==='extendido'?72:96)*v*v),x=x0+(26*Math.sin(v*2.4+i)+60*D.viento*v)*D.lim(v*2),al=D.lim(v*8)*D.lim((3.2-v)*1.6)*D.z(x,Math.min(y,D.y0-36),46);if(al>.03){const h=26+20*D.az(i*2.7);if(i%5===2)D.sp('mimo',x,y,{h:h*.95,al,giro:v*1.6*(q-.5)+i});else D.vuelta('flor',6,(y<fin?v*(1.0+.8*q):1)+q,x,y,{h,al,giro:v*1.2*(q-.5)})}}},
 abajo(D){const P=D.portada,u=D.hace('elige'),at=D.modo==='atraccion';
  // las flores que salen de atras de la portada: vuelan al cielo libre de la derecha, dibujan el simbolo de la mujer, brillan y caen
  if(at||D.modo==='extendido'){if(u<5.4&&(P||!at)){const L=P?P[2]:210,X=at?P[0]:210,T=at?P[1]-L*.40:D.y0-10,R0=at?82:62,cy=at?338:352;let cx=1112,q=1;for(const m of [[1112,1],[1148,.84],[1186,.64]]){cx=m[0];q=m[1];if(D.z(cx-R0*q-18,cy,26)>.9&&D.z(cx-R0*q-18,cy-R0*q,26)>.9)break}const R=R0*q;
    for(let i=0;i<VENUS.length;i++){const v=u-.10-.028*((i*7)%34),n=VENUS[i];if(v<0)continue;const k=D.sv(v/1.0),fx=u-3.5-.02*((i*5)%34),ca=Math.max(0,fx),x1=cx+n[0]*R,y1=cy+n[1]*R*.92+3*Math.sin(D.t*1.6+i),x=D.mez(X+(i%2?1:-1)*L*.22*D.az(i*3.3),x1,k)+(D.az(i*5.1)-.5)*150*Math.sin(D.PI*k)+ca*30*(D.az(i*2.9)-.5),y=D.mez(T,y1,k)-(at?150:120)*Math.sin(D.PI*k)*(.7+.6*D.az(i*7.7))+130*ca*ca,al=D.lim(v*6)*D.lim((1.5-ca)*1.6)*(k>.97&&!ca?1:Math.max(.0,D.z(x,Math.min(y,D.y0-40),20)));if(al<=.03)continue;const b=k>=1&&!ca?.5+.5*Math.sin(D.t*5-i*.55):0;D.luz(x,y,(24+10*b)*q,'206,160,255',.55*al*(.5+.5*k));const tipo=i<20?(i%5===0?'blanca':i%5===3?'mimo':0):i<28?(i%4===3?'mimo':0):(i%3===0?'blanca':0),h=((tipo==='blanca'?34:30)+5*b)*(.45+.55*D.lim(v*2))*Math.max(.72,q)*(at?1:.84);if(tipo)D.sp(tipo,x,y,{h,al,giro:v*.9+i,crudo:1});else D.vuelta('flor',6,k<1||ca?v*1.3+D.az(i):.34,x,y,{h,al,giro:(1-k)*3+i*.9,crudo:1})}}}
  else{if(P)D.estalla(['blanca','flor2','mimo'],P[0],P[1]-P[2]*.42,u,{n:16,v:250,g:430,tam:[24,36],dur:1.7,abre:170,sem:D.veces('elige')*5});
   // en la pared, al cambiar la cancion, las flores van cayendo sobre la barra por atras de los titulos
   const uc=D.hace('cambia');if(uc<4)for(let i=0;i<22;i++){const q=D.az(i*1.9+D.veces('cambia')*13),v=uc-1.1*D.az(i*4.3);if(v<0||v>2.6)continue;const fin=D.y0-10-10*q,y=Math.min(fin,D.y0-84+20*v+70*v*v),x=D.W*(i+D.az(i*3.7))/22+14*Math.sin(v*2.4+i)*(y<fin?1:.3),al=D.lim(v*7)*D.lim((2.6-v)*2);if(i%4===1)D.sp('mimo',x,y,{h:30,al,giro:q*3+(y<fin?v:0)});else D.vuelta('flor',6,(y<fin?v*(1.2+.8*q):0)+q,x,y,{h:28+12*q,al,giro:q*2})}}
  // las jacarandas van aparte (su reflejo se veia como una franja suelta); se sacuden al soltar sus flores
  const F=D.modo==='normal'?FILA:FILA.filter(o=>o[0]!=='arbol'),PI_=D.y0+2-D.pie*D.e;if(D.modo!=='normal')for(const o of FILA)if(o[0]==='arbol'){D.sombra(o[1],PI_-1,o[2]*.55*D.e,.7);D.sp('arbol',o[1],PI_,{h:o[2]*D.e,ay:1,voltea:o[3].voltea,giro:.030*cae(D,o[1])*Math.sin(D.hace('cambia')*16)+.006*Math.sin(D.t*.8+o[1])})}
  if(D.modo!=='normal')for(let i=0;i<LA.length;i++){const q=LA[i],b=D.suena?D.b[q[3]]:.25,h=q[1]*D.e*(1+.10*b),g=.05*Math.sin(D.t*1.1+i*1.3)+.03*D.viento*D.racha(q[0])+(D.suena?.17*b*Math.sin(D.t*2.6+i*1.1):0)+.20*cae(D,q[0])*Math.sin(D.hace('cambia')*7+i),y=PI_;D.sombra(q[0],y-1,h*.8,.6);D.sp('lavanda'+q[2],q[0],y,{h,ay:1,giro:g*.6,sx:1+.02*b});if(b>.45&&D.suena)D.luz(q[0]+g*h*.5,y-h*.72,24*D.e,'196,160,255',.55*(b-.35))}
  D.fila(F);D.suelo('piso',{n:2,alto:.49,sobra:6,baja:8});
 },
 // en la pared: el simbolo de oro con amatistas cuelga de la esquina del disco elegido; al mover se mece
 elegido(D,a,b,m){const k=Math.max(0,1-m/1.4),g=.09*Math.sin(D.t*1.6)+.5*k*Math.sin(m*9);D.luz(a+20-Math.sin(g)*20,b+20,26,'190,130,255',.35+.4*D.golpe);D.sp('dijev',a+20,b-6,{h:70,ay:.03,giro:g})}
});
}
// con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
{const f=DECO.F.mujer,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.56*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
