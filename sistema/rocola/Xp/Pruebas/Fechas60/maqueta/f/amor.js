// DIA DEL AMOR (14 de febrero). La moneda: el corazon grande da un latido fuerte y sale un anillo de corazoncitos. Elegir: de atras de la portada sale una carta, se abre y vuelan corazones. Cambia la cancion: una rafaga de petalos cruza la pantalla y se mece todo lo que cuelga. La musica: los corazones de vidrio laten, cada uno con su parte del sonido, y el grande con el bajo.
{
// el latido: dos golpecitos (pum-pum) desde que empezo, u en segundos
const latido=u=>u<0?0:Math.exp(-Math.pow((u-.10)/.075,2))+.62*Math.exp(-Math.pow((u-.36)/.09,2));
// la rafaga que pasa al cambiar: de 0 a 1 en x
const rafaga=(D,x)=>{const u=D.hace('cambia')-.15-.7*x/D.W;return u<0||u>2.4?0:Math.exp(-u*1.7)*Math.min(1,u*6)};
// un corazoncito que se mece de lado a lado, sin ponerse nunca de canto
const cora=(D,u,x,y,o)=>D.sp('cor'+Math.round(2.5+2.49*Math.sin(u*2*D.PI)),x,y,o);
// el contorno de un corazon en 22 puntos parejos (a la misma distancia uno de otro), de -1 a 1
const CONT=(()=>{const f=t=>[Math.sin(t)**3,(13*Math.cos(t)-5*Math.cos(2*t)-2*Math.cos(3*t)-Math.cos(4*t)-1.5)/16],P=[],n=22,N=600;let s=[0],a=f(0);for(let i=1;i<=N;i++){const b=f(i/N*2*Math.PI);s.push(s[i-1]+Math.hypot(b[0]-a[0],b[1]-a[1]));a=b}for(let i=0,j=0;i<n;i++){const q=s[N]*i/n;while(s[j]<q)j++;P.push(f(j/N*2*Math.PI))}return P})();
const FILA=[['farola',64,182,{pared:1,luces:[[.19,.18,30,'255,196,130',.6,'vela'],[.81,.18,30,'255,196,130',.6,'vela']]}],['banca',188,82],['oso',300,116,{pared:1}],['topiario',436,156,{pared:1}],['chocolates',540,74],['buzon',716,156,{pared:1}],['copas',818,116,{pared:1}],['ramo',922,134,{pared:1}],['chocolates',1016,60,{voltea:true}],['banca',1106,82,{voltea:true}],['farola',1218,182,{pared:1,voltea:true,luces:[[.19,.18,30,'255,196,130',.6,'vela'],[.81,.18,30,'255,196,130',.6,'vela']]}]];
DECO.fecha('amor',{pie:11,nombre:'Día del Amor',dias:'14 de febrero',aurora:['255,64,104','255,140,176','196,30,84','255,206,214'],
 dice:{moneda:'El corazón grande da un latido fuerte y sale un anillo de corazones',elige:'De atrás de la portada sale una carta, se abre y vuelan corazones',cambia:'Una ráfaga de pétalos cruza la pantalla',musica:'Los corazones de vidrio laten con la música',viste:'Una enredadera de rosas crece por las orillas de las barras, los botones y las portadas'},
 viste:{arriba:{img:'rosacap',alto:36,sube:.66,en:{get barra(){return DECO.modo==='extendido'?1:.68},buscar:.68,panel:.60,lista:.9,boton:.56,tarjeta:.56,pastilla:.40,marco:.80,casilla:.43,cubo:1.35,letras:.46}},abajo:{img:'rosabajo',alto:34,sube:.12,en:{buscar:.5,letras:.40,boton:.44,lista:.75,panel:.46,cubo:1.2}},esquina:{img:'esquina',tam:96,ax:.36,ay:.38,cuales:[0],en:{lista:.95,panel:.80}}},
 gorro:{img:'gorro',alto:1.05,dy:.50},onda:['#ff4a78','#ffd3de'],cabeza:{img:'cor0',alto:26,dy:0,luz:'255,110,150'},
 alVestir(D,t,a,b,w,h){if(t==='barra')DECO.F.amor.cabeza.alto=25*(1+.38*D.golpe);if(t==='cubo')D.sp('esquina',a-3,b-3,{h:88*(.86+.14*D.sv(D.qui)),ax:.46,ay:.44,al:D.sv(D.qui)})},
 arriba(D){const A={amp:2.4+10*rafaga(D,640),n:14},w=D.W/2+26,e=D.modo==='atraccion'?1:.86,um=D.hace('moneda');for(const k of [0,1])D.ondea('rama',k?D.W-w:0,-52,w,{...A,fase:k*2,voltea:!!k});
  const el=D.hace('elige'),sube=D.modo==='atraccion'&&D.portada&&el<3.6?D.sv(el/.35)*(1-D.sv((el-3.1)/.5)):0;const c=(n,x,y,l,h,i,late)=>{if(sube&&Math.abs(x-D.portada[0])<150)y-=74*sube;const b=late?(D.suena?.20*D.b[i]:.05*latido(D.mod(D.t+i*.11,1.35))):0,o=um<3?.25*D.ola(um-.25,Math.abs(x-640)/700,1.2,.15):0;D.cuelga(n,x,y,l,{h:h*e*(1+b+o),hilo:'#e8b19a',fase:x*.013,amp:.05+.45*rafaga(D,x)})};
  c('sobrecito',116,104,30,62,0);c('vidriorosa',214,92,46,74,1,1);c('vidriorojo',338,104,34,72,2,1);c('vidriorosa',466,94,50,70,3,1);c('vidriorojo',812,94,54,72,4,1);c('vidriorosa',940,104,32,72,5,1);c('vidriorojo',1064,92,48,74,6,1);c('sobrecito',1166,104,28,62,0);
  // el corazon grande: late en su lugar, colgado del centro
  const g=(.022+.04*Math.exp(-um))*Math.sin(D.t*1.25)+.012*D.viento*D.racha(640),la=um<2?latido(um-.12):0,s=1+.055*(D.suena?1.6*D.golpe:latido(D.mod(D.t,1.35)))+.24*la,H=172*e,L=e<1?66:84,X=D.W/2-Math.sin(g)*L,Y=-6+L*Math.cos(g),al=1-D.lis*0;
  D.luz(X,Y+4,(64+64*la)*e,'255,50,90',.36+.5*la);D.sp('corazon',X,Y,{h:H*s,ay:.52,giro:g*1.4,al});
  // la moneda: del corazon grande brota otro dibujado con corazoncitos de perla; late con el (pum-pum) y se va volando hacia los lados, por la guirnalda
  if(um<3){const n=22,R=130*e*(.35+.65*D.sv((um-.12)/.42))*(1+.10*latido(um-.80)+.07*latido(um-1.45)),cy=(e<1?84:104);for(let i=0;i<n;i++){const v=um-.12-.012*Math.abs(i-n/2);if(v<0)continue;const va=D.sv((um-1.75-.02*(i%5))/1.15),x=X+R*CONT[i][0]*(1+2.5*va),y=cy-R*CONT[i][1]*(1-.45*va)-26*va,al=D.lim(v*7)*(1-D.sv((va-.55)/.45));if(al<.03)continue;D.luz(x,y,(24+10*latido(um-.80))*e,'255,120,160',.55*al);D.sp('corb',x,y,{h:(i%2?25:31)*e*(1+.22*latido(um-.80)),al,giro:.16*Math.sin(um*5+i*2),crudo:1})}}},
 vuela(D){D.cae({s:['petalo'],cuadros:6,n:15,tam:[15,30],vel:30,gira:.35,mece:34,sem:3});if(D.modo!=='normal')for(let i=0;i<2;i++){const H=D.y0-190,v=D.mod(D.t*(11+3*i)+(i?.62:.30)*H,H),k=v/H,h=(i?84:72)*(1-.25*k)*Math.max(.85,D.e),x=(i?D.W-30:30)+7*Math.sin(D.t*.45+i*2.3),y=D.y0-90-v;D.sp('globocor',x,y,{h,al:D.lim(k*9)*D.lim((1-k)*12),giro:.07*Math.sin(D.t*.7+i)})}D.chispas({n:4,c:['255,170,190','255,226,210'],r:15});
  // la rafaga: petalos que cruzan de lado a lado dando vueltas
  const u=D.hace('cambia');if(u<3.4&&D.modo!=='normal')for(let i=0;i<46;i++){const q=D.az(i*1.9+D.veces('cambia')*13),v=u-.9*D.az(i*4.3);if(v<0||v>2.4)continue;const k=v/2.4,x=-60+(D.W+160)*(k*(.75+.5*q)),y=D.mez(70,D.y0-60,D.az(i*7.7))+70*Math.sin(k*5+i)*(.4+q)+40*k,al=D.lim(k*7)*D.lim((1-k)*4)*Math.max(.0,D.z(x,Math.min(y,D.y0-36),50));if(al>.03)D.vuelta('petalo',6,v*(1.1+q)+q,x,y,{h:22+26*D.az(i*2.7),al,giro:v*2.4*(q-.4)+i})}},
 abajo(D){const P=D.portada,u=D.hace('elige'),at=D.modo==='atraccion';
  // la carta que sale de atras de la portada
  if(u<3.5&&(P||!at)){const ex=D.modo==='extendido',L=P&&!ex?P[2]:200,X=ex?196:P?P[0]:640,Y=ex?D.y0:P?P[1]-L/2:700,H=Math.max(74,L*.32),sale=u<.4?D.sv(u/.4)*(1+.22*Math.sin(D.PI*u/.4)):u>2.9?1-D.sv((u-2.9)/.5):1,k=u<.42?0:u<.56?1:u<2.75?2:u<2.85?1:0,y=Y+H*.62-H*(ex?2.55:1.0)*sale;
   const ch=!at,m=ch?.62:1;for(let i=0;i<24;i++){const v=u-(D.modo==='normal'?.05:.56)-.05*i;if(v<0||v>2.5)continue;const q=D.az(i*3.3+D.veces('elige')*5),w=D.az(i*5.7),kk=v/2.5,la=(i%2?1:-1)*(.25+.75*q),x=X+la*(ch?170:L<360?240:430)*(1-Math.exp(-v*1.9))+10*Math.sin(v*4+i),yy=y-H*.2-(ch?110:78)*(.45+.75*w)*Math.sin(Math.min(1.9,v*2.6))+(ch?46:96)*v*v*.8,al=D.lim(v*7)*D.lim((1-kk)*2.6)*(ch?1:Math.max(.0,D.z(x,yy,40)));if(al>.03)cora(D,v*(.4+.3*q)+q,x,yy,{h:(26+24*D.az(i*2.1))*(ch?.72:1)*(.6+.4*D.lim(v*3)),al,giro:.3*Math.sin(v*3+i),crudo:1})}
   if(D.modo!=='normal'){D.luz(X,y,H*.72,'255,150,170',.5*Math.sin(D.PI*D.lim(u/3.2)));D.sp('sobre'+k,X,y,{h:H,giro:.05*Math.sin(u*7)*Math.exp(-u*1.4)})}}
  // el globo amarrado a la mano del osito
  if(D.modo!=='normal'){const h=156*D.e,g=.07*Math.sin(D.t*.9)+.05*D.viento*D.racha(330)+.35*rafaga(D,330);D.sp('globocor',352,D.y0-24*D.e,{h,ay:.985,giro:g})}
  // en la pared, por atras de los titulos: con la moneda late sobre la barra una hilera de corazones, de Creditos hacia el otro lado; al cambiar la cancion la rafaga de petalos corre por ahi
  if(D.modo==='normal'){const m=D.hace('moneda'),uc=D.hace('cambia');if(m<4.2)for(let i=0;i<12;i++){const x=1222-105*i,v=m-.09*i;if(v<0||v>2.9)continue;const s=D.sv(v/.22)*(1-D.sv((v-2.3)/.6)),la=latido(v-.10)+.8*latido(v-1.35);D.luz(x,D.y0-26,(23+17*la)*s,'255,60,100',.7*s);cora(D,.5+.10*Math.sin(v*4+i),x,D.y0-22-5*la,{h:(30+13*la)*s,crudo:1})}
   if(uc<3.2)for(let i=0;i<20;i++){const q=D.az(i*1.9+D.veces('cambia')*13),v=uc-.9*D.az(i*4.3);if(v<0||v>2.2)continue;const k=v/2.2,x=-40+(D.W+120)*k*(.78+.45*q),y=D.y0-14-52*D.az(i*7.7)-16*Math.sin(k*9+i)*q;D.vuelta('petalo',6,v*(1.1+q)+q,x,y,{h:24+16*D.az(i*2.7),al:D.lim(k*8)*D.lim((1-k)*5),giro:v*2.4*(q-.4)+i})}}
  D.fila(D.modo==='extendido'?FILA.filter((v,i)=>i!==8):FILA);D.suelo('petalos',{n:2,alto:.62,baja:8});
  // las burbujas de las copas suben con los agudos
  if(D.modo!=='normal'){const h=116*D.e;for(let i=0;i<7;i++){const v=D.mod(D.t*(.35+.1*(i%3))+i*.37,1);D.luz(818+(i%2?1:-1)*20*D.e+6*Math.sin(v*6+i),D.y0-h*.86-v*44*D.e,3.4*(1-v*.5),'255,214,220',Math.sin(D.PI*v)*(.35+.6*(D.suena?D.b[6]:.4)))}}
  // los cisnes: en la atraccion nadan en el agua del piso y sus cuellos hacen un corazon; al echar la moneda se juntan
  const s=D.modo==='extendido'?[622,D.y0-5,64]:at?[624+14*Math.sin(D.t*.21),D.y0+66,92]:null;if(s){const ju=D.lim(1-D.hace('moneda')/4),d=s[2]*(.475+(at?.07*(1-ju)*(.5+.5*Math.sin(D.t*.4)):0));for(const k of [-1,1]){const x=s[0]+k*d,y=s[1]+(at?1.6*Math.sin(D.t*1.1+k):0);if(at){D.luz(x,y-1,s[2]*.62,'190,205,255',.22,3.2);D.luz(s[0]+k*(d+16),y+7,s[2]*.8,'190,205,255',.12,2.4);D.espejo('cisne',x,y-3,s[2],{voltea:k>0})}D.sp('cisne',x,y,{h:s[2],ay:1,voltea:k>0})}}},
 // en la pared: un candado de corazon cuelga de la esquina del disco elegido y se mece al mover
 elegido(D,a,b,m){const k=Math.max(0,1-m/1.4);D.sp('dije',a+20,b-2,{h:62*(1+.10*D.golpe),ay:.05,giro:.10*Math.sin(D.t*1.6)+.55*k*Math.sin(m*10)})}
});
}
// con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
{const f=DECO.F.amor,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.60*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
