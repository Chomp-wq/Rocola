// CANDELARIA (2 de febrero). La moneda: baja una chispa del farol y prende una vela mas del candelabro (hasta las cinco; luego se apagan con su humito y vuelve a empezar). Elegir: sube un globo de cantoya de atras de la portada. Cambia la cancion: pasa el aire, las llamas se acuestan una tras otra y se vuelven a parar. La musica: la altura de cada llama es una banda del sonido.
{
// las ocho velas del ecualizador, de graves a agudos, y el candelabro: [imagen, x, alto, opciones]
const VE=[['cirioalto',158,136,{band:0,pared:1}],['ciriorojo',208,92,{band:1}],['palmatoria',446,116,{band:2,pared:1}],['ciriomiel',812,80,{band:3,pared:1}],['cirioalto',874,126,{band:4,voltea:true}],['ciriorojo',1086,82,{band:5}],['ciriorojo',1120,58,{band:6,voltea:true}],['ciriorojo',1158,112,{band:7,pared:1}]];
const CA=['candelabro',632,184,{pared:1}];
const FILA=[['capilla',520,112,{lejos:1,luces:[[.5,.80,24,'255,150,60',.35,'vela']]}],['alcatraces',60,146,{pared:1}],...VE.slice(0,2),['canasta',300,110],['jarrito',386,66],VE[2],CA,['plato',736,60],VE[3],...VE.slice(4,6),['tamalera',1010,122,{pared:1}],['jarrito2',930,66],VE[6],VE[7],['alcatraces',1224,146,{voltea:true}]];
// el aire que pasa al cambiar la cancion: cuanto se acuesta una llama en x (0 parada, 1 acostada); despues rebota poquito
const aire=(D,x)=>{const u=D.hace('cambia')-.10-.75*x/D.W;if(u<0||u>2.6)return 0;return u<.22?D.sv(u/.22):Math.exp(-(u-.22)*2.4)*Math.cos((u-.22)*7.5)};
// una llama en (x,y) de alto h; i la hace distinta. Siempre de pie sobre su pabilo, con su brillo
function llama(D,x,y,h,i,al=1,br=1){const a=aire(D,x),t=D.t,q=Math.floor(t*9+i*3.7)%8,k=q>4?8-q:q,g=1.12*a+.05*Math.sin(t*2.1+i*2)+.07*D.viento*(1+D.racha(x)),s=(1+.22*Math.abs(a)+.55*Math.exp(-Math.pow((D.hace('cambia')-1.5-.75*x/D.W)/.4,2)))*(1+.05*Math.sin(t*7.3+i*5));
 if(br)D.luz(x+h*.3*Math.sin(g),y-h*.45,h*.51*br,'255,168,70',.62*al*(.85+.15*Math.sin(t*9+i*3)));D.sp('flama'+k,x,y+h*.05,{h:h*s,ay:1,giro:g,al,crudo:1})}
// donde quedo cada cosa de la fila (la misma cuenta que hace el motor): x, piso, alto
function sitio(D,o){let [n,x,h0,p={}]=o;const [fw,fh]=D.mide(n);if(!fw)return null;if(D.modo==='normal'){if(!p.pared)return null;const q=FILA.filter(v=>(v[3]||{}).pared),i=q.indexOf(o);if(i<0||i>6)return null;x=[14,222,430,638,846,1054,1266][q.length===7?i:Math.round(i*6/(q.length-1))];h0=0}const h=h0?h0*D.e:Math.min(40,27*fh/fw);return [x,D.y0+2-((p.lejos?7:0)+D.pie)*(h0?D.e:.3),h,h*fw/fh,p.voltea]}
const pab=(D,o,k)=>{const s=sitio(D,o),p=(DECO.puntos(o[0])||[])[k];return s&&p?[s[0]+((s[4]?1-p[0]:p[0])-.5)*s[3],s[1]-(1-p[1])*s[2]]:null};
const vapor=(D,x,y,h,i,al)=>{for(let k=0;k<(D.e<1?1:2);k++){const u=D.mod(D.t*.16+k*.5+i*.37,1),a=Math.sin(D.PI*u)*al;D.sp('vapor'+((i+k)%2),x+(6*Math.sin(D.t*.6+i+k*2)+22*D.racha(x)*u)*D.e,y-h*.42*u,{h:h*(.75+.5*u),ay:1,al:a,sx:1+.6*u,voltea:k==1})}};
DECO.fecha('candelaria',{pie:11,nombre:'Día de la Candelaria',dias:'2 de febrero',aurora:['255,150,58','222,58,52','255,206,128','255,240,214'],
 dice:{moneda:'Baja una chispa del farol y se prende una vela más del candelabro',elige:'Sale volando un globo de cantoya de atrás de la portada',cambia:'Pasa el aire: las llamas se acuestan una tras otra y se vuelven a parar',musica:'La altura de cada llama sigue la música, de los graves a los agudos',viste:'Cera derretida que escurre de las barras, los botones y las portadas, con velitas prendidas'},
 viste:{arriba:{img:'ceracap',alto:52,sube:.75,en:{buscar:.45,panel:.45,lista:.66,cubo:1.12}},abajo:{img:'ceragotas',alto:30,sube:.12,en:{buscar:.48,letras:.40,boton:.5,lista:.66,panel:.50,cubo:1.15}},esquina:{img:'esquina',tam:92,ax:.16,ay:.16,en:{lista:.9,panel:.8,buscar:.72},cuales:[0]}},
 gorro:{img:'gorro',alto:1.3,dy:.45},onda:['#ffb13d','#fff0cc'],cabeza:{img:'flama0',alto:34,dy:-8,luz:'255,170,70'},
 // velitas prendidas sobre lo que ya existe: en las esquinas libres de los paneles
 alVestir(D,t,a,b,w,h,r){if(t==='barra'){const ex=D.modo==='extendido',H=ex?47:26;D.tira('ceracap',a,b-H*.75+(ex?2:4),w,H);return}
  const k={boton:17,letras:18,tarjeta:24,pastilla:19,marco:32,casilla:22}[t];if(k){const m=t==='casilla'?0:Math.min(r,h/2)*.55;D.tira('cerachica',a+m,b-k*.785,w-2*m,k);return}
  const V={lista:[[-34,22]],panel:[[-30,18]],buscar:[[-40,16]]}[t];if(!V)return;for(let i=0;i<V.length;i++){const x=a+w+V[i][0],H=V[i][1],y=b+3;D.sp('velita',x,y,{h:H,ay:1});llama(D,x,y-H*.86,H*1.05,i+w)}},
 arriba(D){const A={amp:2.2,n:14},w=D.W/2+26,e=D.modo==='atraccion'?1:.86,um=D.hace('moneda');for(const k of [0,1])D.ondea('rama',k?D.W-w:0,-72,w,{...A,fase:k*2,voltea:!!k});
  const el=D.hace('elige'),sb=D.modo==='atraccion'&&D.portada&&el<4?D.sv(el/.35)*(1-D.sv((el-3.3)/.6)):0;const c=(n,x,y,l,h,i)=>{if(sb&&Math.abs(x-D.portada[0])<240)y-=66*sb;const o={h:h*e,hilo:'#d9b45c',fase:x*.013,amp:.05+.42*Math.abs(aire(D,x))},p=D.cuelga(n,x,y,l,o);if(D.lis<1||x<290||x>990)D.luz(p[0],p[1]+h*e*.55,h*e*.37,n==='vasorojo'?'255,96,50':'255,176,80',(.52+.2*D.b[i%8]+(um<3?.8*D.ola(Math.max(0,um-.5),Math.abs(x-640)/700,1.1,.18):0))*D.late('vela',i)*(x>290&&x<990?1-D.lis:1))};
  c('vasoambar',214,92,44,66,0);c('vasorojo',338,108,34,62,1);c('vasoambar',462,92,58,64,2);c('vasorojo',818,92,60,64,3);c('vasoambar',942,108,32,62,4);c('vasorojo',1066,92,46,66,5);
  D.cuelga('mazorcas',56,-14,6,{h:152*e,hilo:0,amp:.035,fase:0});D.cuelga('mazorcas',D.W-56,-14,6,{h:152*e,hilo:0,amp:.035,fase:1.6,voltea:true});
  // el farol del centro: se mece y al caer la moneda da un golpe de luz
  const g=Math.max(0,1-um/1.2),q=D.cuelga('farol',D.W/2,-28,24,{h:170*e,hilo:0,amp:.03+.10*g,fase:.4});D.F=[q[0],q[1]+170*e*.62];D.luz(D.F[0],D.F[1],(46+84*g)*e,'255,170,70',(.45+.5*g)*D.late('vela',9)*(1-D.lis*.6))},
 vuela(D){if(D.modo!=='normal')for(let i=0;i<4;i++){const de=i%2,H=D.y0-150,v=D.mod(D.t*(9+2*i)+[.10,.62,.66,.20][i]*H,H),k=v/H,h=[58,50,42,54][i]*(1-.35*k),x=(de?D.W-30:30)+9*Math.sin(D.t*.45+i*2.3),y=D.y0-40-v,al=D.lim(k*9)*D.lim((1-k)*15);D.luz(x,y+h*.22,h*.60,'255,140,56',.62*al);D.sp('globo',x,y,{h,al,giro:.05*Math.sin(D.t*.6+i),crudo:1})}D.chispas({n:4,c:['255,196,100','255,232,180'],r:15})},
 abajo(D){const u=D.hace('elige');
  // los globos de cantoya que suben de atras de la portada
  if(u<5){const P=D.portada,n=D.veces('elige'),L=P?P[2]:200,G=[[0,0,1,10],[.22,-.34,.70,-150],[.40,.36,.74,190],[.75,.16,.54,320],[.95,-.16,.50,-70]];for(let i=0;i<5;i++){const q=G[i],v=u-q[0],du=3.9;if(v<0||v>du)continue;const k=v/du,H0=P?Math.max(64,L*.33):90,h=H0*q[2]*(1-.45*k),x=(P?P[0]:640)+q[1]*L+q[3]*(L<300?.32:1)*k*k+18*Math.sin(v*1.7+i*2+n),y=D.mez(P?P[1]-L*.5+h*.30:700,-50,k*(1.25-.25*k)),al=D.lim(v*5)*D.lim((1-k)*3);D.luz(x,y+h*.24,h*.62,'255,140,56',.72*al);D.sp('globo',x,y,{h,al,giro:.09*Math.sin(v*2.1+i),crudo:1})}}
  // lo que se lleva el aire: petalos blancos, hojitas de maiz y chispas de las velas
  const uc=D.hace('cambia');if(uc<2.6)for(let i=0;i<(D.modo==='normal'?7:22);i++){const q=D.az(i+D.veces('cambia')*7),v=uc-.75*D.az(i*2.3)-.05;if(v<0||v>1.9)continue;const k=v/1.9,x=D.W*(D.az(i*5.1)*.75-.05)+ (430+260*q)*D.sv(k*.9+.05)*1.3,y=D.y0-(22+92*D.az(i*3.7))*D.e-52*D.e*Math.sin(D.PI*k)*q+30*Math.sin(v*4+i)*D.e*.5,al=D.lim(1.8*Math.sin(D.PI*Math.min(1,k*1.02)))*D.z(x,Math.min(y,D.y0-34));if(i%3===2)D.luz(x,y,7*(1-k)+2,'255,190,90',al);else D.sp(i%3?'hojita':'petalo',x,y,{h:(i%3===1?19:20)*Math.max(.6,D.e),al,giro:v*5*(q-.3)+i})}
  // en la pared: al caer la moneda y al cambiar la cancion se levanta sobre la barra una hilera de llamas, por atras de los titulos; la moneda las prende del centro a las orillas y el aire las acuesta una tras otra
  if(D.modo==='normal'){const m=D.hace('moneda');for(let i=0;i<11;i++){const x=118+104*i,a=m<4?D.ola(Math.max(0,m-.10),Math.abs(x-640)/700,.9,.34):0,b=uc<3.4?D.sv(uc/.3)*(1-D.sv((uc-2.3)/.9)):0,f=Math.max(a,b);if(f>.03){D.luz(x,D.y0-20,20*f,'255,160,60',.7*f);llama(D,x,D.y0+2,52*f,i*2.3,Math.min(1,f*1.6),0)}}}
  D.fila(FILA);if(D.modo!=='normal'){const v=(n,i,al,h,j=0)=>{const p=pab(D,FILA.find(o=>o[0]===n),j);if(p)vapor(D,p[0],p[1]+6*D.e,h*D.e,i,al)};v('tamalera',0,.62,82);v('tamalera',3,.5,66,1);v('jarrito',1,.55,56);v('jarrito2',2,.55,56);v('plato',5,.4,42)}
  if(D.modo==='atraccion')D.suelo('semillas',{n:2,alto:.45,baja:8});
  // las ocho velas: cada llama es una banda
  const um=D.hace('moneda'),esc=D.modo==='normal'?.30:D.e;VE.forEach((o,i)=>{const b=D.suena?D.b[o[3].band]:.30+.16*Math.sin(D.t*.8+i*1.3),ol=um<4?D.ola(Math.max(0,um-.75),Math.abs(o[1]-CA[1])/700+.05,1.3,.16):0,n=o[0]==='ciriomiel'?3:1;for(let j=0;j<n;j++){const p=pab(D,o,j);if(p)llama(D,p[0],p[1],(n>1?27:36)*esc*(.80+1.05*b+1.1*ol),i*3+j,1,n>1?(j===1?1.35:0):1)}});
  // el candelabro: una vela mas por cada moneda
  const nm=D.veces('moneda'),ya=nm?(nm-1)%4+2:1;for(let j=0;j<5;j++){const p=pab(D,CA,[4,2,3,0,1][j]);if(!p)continue;const nueva=nm>0&&j===ya-1&&um<30,pr=j<ya?(nueva?D.sv((um-.62)/.35):1):0;
   if(ya===2&&nm>1&&j>1&&um<2.6&&D.modo!=='normal')D.sp('vapor0',p[0],p[1]-14*D.e*um,{h:40*D.e*(1+um*.4),ay:1,al:.6*Math.max(0,1-um/2.6)});
   if(pr>.02){const sal=nueva?1+1.1*Math.exp(-(um-.62)*2.2)*(um>.62?1:0):1,b=D.suena?D.golpe:.35;llama(D,p[0],p[1],32*esc*sal*pr*(.95+.35*b),40+j,1,1.15);if(nueva&&um>.6&&um<2.4)D.luz(p[0],p[1]-14*esc,112*esc*Math.sin(D.PI*D.lim((um-.6)/1.8)),'255,190,96',.8)}
   // la chispa que baja del farol hasta el pabilo
   if(nueva&&um<.66){const F=D.modo==='normal'?[p[0]-120,p[1]-150]:[D.W/2,120*D.e+20],k=um/.62;for(let q=0;q<7;q++){const kk=Math.max(0,k-q*.045),x=D.mez(F[0],p[0],D.sv(kk))+34*esc*Math.sin(kk*D.PI*2),y=D.mez(F[1],p[1]-6,kk*kk*.7+kk*.3);D.luz(x,y,(q?14:26)*(1-q*.09)*(D.modo==='normal'?.5:1),q?'255,170,70':'255,236,190',.95-q*.12)}}}},
 // las velitas paradas en la portada del escaparate mientras esta quieta
 delante(D){if(D.modo!=='atraccion'||D.qui<.02||!D.cu)return;const [a,b,w]=D.cu,al=D.sv(D.qui);[[.035,34],[.955,30]].forEach((v,i)=>{const x=a+w*v[0],H=v[1];D.sp('velita',x,b+2,{h:H,ay:1,al});llama(D,x,b+2-H*.86,H*1.2*al,60+i,al,.8)})},
 // en la pared: la palmatoria parada en la esquina del disco elegido; al mover la eleccion la llama se queda atras
 elegido(D,a,b,m){const k=Math.max(0,1-m/1.1),g=.75*k*Math.sin(m*9+1.2);D.sp('palmatoria',a+30,b+15,{h:58,ay:1});const t=D.t,p=(DECO.puntos('palmatoria')||[[.45,.2]])[0],x=a+30+(p[0]-.5)*49,y=b+15-(1-p[1])*58;D.luz(x,y-9,30,'255,170,70',.6);D.sp('flama'+(Math.floor(t*9)%5),x,y+2,{h:27*(1-.25*k),ay:1,giro:g+.05*Math.sin(t*2),crudo:1})}
});
}
// con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
{const f=DECO.F.candelaria,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.56*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
