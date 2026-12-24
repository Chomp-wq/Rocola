// CUMPLEANOS Y FECHAS PROPIAS. La moneda: alguien sopla, se apagan las velas del pastel, se prenden otra vez una por una y truena el confeti. Elegir: se inflan globos en la orilla de la portada, truenan y sueltan caramelos. Cambia la cancion: se sueltan los globos y se inflan otros. La musica: cada globo y cada letra rebota con su banda.
{
const GL=['globor','globoa','globoc','globom','globoo'],PA=['LF','LE','LL','LI','LC','LI','LD','LA','LD','LE','LS'];
// cuanto arde la vela i si hace u segundos que cayo la moneda: soplan, se apagan de izquierda a derecha y se prenden de nuevo
const arde=(D,u,i)=>{if(u>4)return 1;const a=.16+i*.07,p=1.25+i*.17;if(u<a)return 1;if(u<a+.18)return 1-(u-a)/.18;if(u<p)return 0;const q=(u-p)/.5;return q<1?1.45*D.sv(q/.5)-.45*D.sv((q-.5)/.5):1};
// un globo que se infla: 0 a 1 con un rebote al final
const infla=(D,t)=>t<=0?0:t>1.3?1:1-Math.exp(-t*4.2)*Math.cos(t*8.5);
// lo que brinca: sale de (a,b), cae, bota en el piso F y se queda un momento. tam es el lado (cada cosa guarda su forma); z(X,Y) lo apaga al llegar a un texto
const bota=(D,s,a,b,F,u,o)=>{const d=o.dur;if(u<0||u>=d)return;const n=Math.round(o.n*Math.min(1,D.cuota+.2)),k=o.k||1,g=o.g*k,z=o.z||((X,Y)=>D.z(X,Y,14));for(let i=0;i<n;i++){const q=(o.sem||0)+i*4.13,c=s[i%s.length],[fw,fh]=D.mide(o.cuadros?c+0:c),an=(-90+(D.az(q)-.5)*o.abre)*D.PI/180,v=o.v*k*(.45+.55*D.az(q+1)),h=(o.tam[0]+(o.tam[1]-o.tam[0])*D.az(q+2))*k*Math.sqrt(fh/fw),f=F-h*.35-(i%4)*2*k;let vy=Math.sin(an)*v,t=u,Y0=b,X=a+Math.cos(an)*v*Math.min(u,1.5)*(1-.16*Math.min(u,1.5)),Y=f,en=1;for(let r=0;r<3;r++){const w=Math.sqrt(Math.max(0,vy*vy+2*g*(f-Y0))),t1=(w-vy)/g;if(t<t1){Y=Y0+vy*t+.5*g*t*t;en=0;break}t-=t1;vy=-w*.42;Y0=f}const op={h,al:D.lim((d-u)/(d*.25))*D.lim(u*14)*z(X,Y),giro:(en&&o.plano?0:Math.min(u,1.3)*7*(D.az(q+4)-.5)+q)};if(o.cuadros)D.vuelta(c,o.cuadros,(en?0:u*(1+D.az(q+3)))+D.az(q),X,Y,op);else D.sp(c,X,Y,op)}};
// el soplido: 0 a 1 mientras alguien sopla las velas
const soplo=(D,u)=>u<1.1?Math.sin(D.PI*Math.min(1,u/1.1)):0;
DECO.fecha('cumple',{pie:16,nombre:'Cumpleaños y fechas propias',dias:'Los días que el dueño escoja',aurora:['255,84,128','255,200,70','70,190,255','150,100,255'],
 dice:{moneda:'Alguien sopla: se mecen las letras y los globos, se apagan las velas, se prenden una por una y truena el confeti',elige:'Se inflan globos en la orilla de la portada, truenan y sueltan caramelos',cambia:'Se sueltan los globos y suben al cielo; se inflan otros en su lugar',musica:'Cada globo y cada letra rebota con la música',viste:'Betún de fresa con chispitas que escurre de las orillas, flores de crema en las esquinas, velitas en los botones y gorro de cono en la estrella'},
 // LO QUE YA EXISTE: betun que se junta encima y escurre de barras, botones y portadas; flores de crema con cereza en las esquinas; la cancion la avanza un pastelito con su velita
 viste:{arriba:{img:'glaseado',alto:40,sube:.52,en:{get barra(){return DECO.D.modo==='extendido'?.56:.86},buscar:.51,panel:.47,lista:.75,boton:.50,tarjeta:.46,pastilla:.34,marco:.60,casilla:.31,cubo:1.0,letras:.38}},abajo:{img:'goteo',alto:30,sube:.12,en:{buscar:.46,letras:.46,lista:.75,panel:.52,cubo:1.05,boton:.36}},esquina:{img:'roseta',tam:40,al:1,ax:.30,ay:.42,en:{lista:.80,panel:.66,buscar:.60}}},
 gorro:{img:'gorro',alto:1.15,dy:.60,giro:.12},onda:['#ff5a8c','#ffc93c','#46bdff'],cabeza:{img:'pastelito',alto:38,dy:-6,luz:'255,206,120'},
 arriba(D){const at=D.modo==='atraccion',e=at?1:.84,w=D.W/2+.5,uc=D.hace('cambia'),so=soplo(D,D.hace('moneda')),sac=Math.exp(-uc*1.7)+.9*so,A={amp:2+8*sac,n:14},Y0=at?-20:-34;
  // las letras de globo: cuelgan de su hilo y cada una rebota con su banda
  const L=PA.map(n=>D.mide(n)[0]/D.mide(n)[1]*90*e+1),T=L.reduce((a,b)=>a+b,0);let X=D.W/2-T/2;PA.forEach((n,i)=>{const s=D.suena?1:0,b=D.b[i%8]||0,xx=X+L[i]/2,ol=D.ola(D.hace('moneda')-1.5,i/10,.8,.12);X+=L[i];D.cuelga(n,xx,40*e,at?(78+14*Math.sin(D.PI*i/10)):(118+20*Math.sin(D.PI*i/10)),{h:(90+8*s*b+12*ol)*e,hilo:'#fff0d8',gr:1.1,ay:.02,amp:.05+.10*sac,gira:1.1,vel:1.4,fase:i*.35,giro:-.30*so*Math.sin(D.hace('moneda')*9-i*.5)});if(ol>.05)D.luz(xx,(at?168:176)*(at?1:.92),56*e*ol,'255,236,180',.75*ol)})
  for(const k of [0,1])D.ondea('arco',k?D.W-w:0,Y0,w,{...A,fase:k*2,voltea:!!k});},
 vuela(D){const n=D.modo==='atraccion'?4:D.modo==='extendido'?3:2;// globos sueltos que suben con su hilo por las orillas
  for(let i=0;i<n;i++){const v=20*(.8+.5*D.az(i+3)),H1=D.y0+190,q=D.mod(D.az(i*3.1+1)*H1+D.t*v,H1),b=D.y0+110-q,lado=[.965,.03,.90,.60][i],a=lado*D.W+16*Math.sin(D.t*.6+i*2)+30*D.viento*D.racha(i*200),al=D.z(a,b,80);if(al<.02)continue;const g=.10*Math.sin(D.t*.8+i);D.sp('hilo',a-g*30,b+30,{h:62,ay:0,al:al*.8,giro:g*1.4});D.sp(GL[(i*2+1)%4],a,b,{h:74,al,giro:g})}
  const uc=D.hace('cambia');D.cae({s:['dr','da','dc'],cuadros:6,n:12,tam:[8,13],vel:34,gira:.5,sem:5,plano:1});
  // al cambiar la cancion se sueltan muchos globos y suben hasta perderse (detras de los textos casi no se ven)
  if(uc<4.6){const N=D.modo==='atraccion'?13:D.modo==='extendido'?11:10,t9=D.modo==='normal';for(let i=0;i<N;i++){const s=i*3.7+D.veces('cambia')*17,t=uc-.9*D.az(s);if(t<0)continue;const X=t9?[14,222,430,638,846,1054,1266][(i*3+D.veces('cambia'))%7]+4*Math.sin(t*2.2+i*2):(i+.5+.5*(D.az(s+1)-.5))/N*D.W+16*Math.sin(t*2.2+i*2),Y=D.y0+30-(t9?170:250)*t-(t9?60:70)*t*t,al=(t9?1.8:Math.max(D.z(X,Y,40),.22))*D.lim((D.y0-Y)/20+.2)*D.lim((4.6-uc)/.6),H1=t9?46:60+22*D.az(s+2),g=.12*Math.sin(t*2.6+i);if(Y<-60)continue;D.sp('hilo',X-g*24,Y+H1*.44,{h:H1*.8,ay:0,al:al*.8*D.lim((D.y0-6-Y-H1*1.24)/20),giro:g*1.4});D.sp(GL[i%5],X,Y,{h:H1,al,giro:g})}}},
 abajo(D){const at=D.modo==='atraccion',e=D.e,y0=D.y0,um=D.hace('moneda'),uc=D.hace('cambia'),b=D.b,s=D.suena?1:0,yb=y0+2-D.pie*e;
  if(D.modo!=='normal'){// dos racimos de globos amarrados a un regalo: rebotan con sus bandas
   const R=[[58,[[-28,-116,68,0],[30,-122,70,2],[-40,-72,60,3],[38,-76,60,1],[0,-90,78,4]]],[1214,[[28,-116,70,1],[-30,-122,68,0],[40,-74,60,2],[-38,-78,60,4],[0,-90,78,3]]]];
   R.forEach((r,k)=>r[1].forEach((q,i)=>{const j=(i+k*3)%8,bo=s*b[j]*12+3*Math.sin(D.t*1.5+i*1.7+k),v9=uc-.9-i*.16-k*.1,f=v9>0?infla(D,v9):0,sw=14*(.5*D.racha(r[0])+.5*Math.sin(D.t*.9+i))*(.5+.5*D.ca)+24*soplo(D,um-.15*k),X=r[0]+(q[0]+sw)*e,Y=yb+(q[1]-bo-14)*e,H0=q[2]*e,H1=H0*f,x1=r[0],y1=yb-44*e,x0=X,y9=Y+H1*.46,L=Math.hypot(x1-x0,y1-y9);if(uc<3){const t=Math.max(0,uc-i*.07-k*.05),Yo=Y-150*t-190*t*t,Xo=X+9*Math.sin(t*2.4+i),al=D.lim((3-uc)*2);if(Yo>-90){D.sp('hilo',Xo,Yo+H0*.44,{h:H0*.9,ay:0,al:al*.8,giro:.1*Math.sin(t*3+i)});D.sp(GL[q[3]],Xo,Yo,{h:H0,al,giro:.02*sw+.06*(q[0]/30)})}}if(f>.02){D.sp('hilo',x0,y9,{h:L,ay:0,sx:.6*70/Math.max(L,20),giro:Math.atan2(x0-x1,y1-y9),al:.8});D.sp(GL[q[3]],X,Y,{h:H1,giro:.02*sw+.06*(q[0]/30),sx:1+.05*s*b[j],sy:1-.04*s*b[j]})}}))}
  const sal=i=>1+.05*s*b[i]*Math.sin(D.t*9+i);
  D.fila([['regalob',58,76],['chicles',146,146,{pared:1}],['regaloa',216,74],['regaloc',268,56,{pared:1}],['nieves',376,176,{pared:1}],['palomitas',486,92,{pared:1,sy:sal(2)}],['pastel',640,198,{pared:1}],['copa',776,100,{pared:1}],['regalob',854,96],['regaloa',914,66],['algodon',1010,152,{pared:1,giro:.012*Math.sin(D.t*1.3)}],['regaloc',1106,62],['regaloa',1214,74]]);
  D.suelo('crema',{n:3,sobra:2,baja:4});
  // las velas del pastel
  if(D.modo!=='normal'){const p=DECO.puntos('pastel'),h=198*e,w=h*2.95/4.15,by=y0+2-D.pie*e,so=um<.7?Math.sin(D.PI*um/.7):0;(p||[]).forEach((q,i)=>{const X=640+(q[0]-.5)*w,Y=by-(1-q[1])*h,k=arde(D,um,i),te=.9+.12*Math.sin(D.t*9+i*3)+.10*s*b[i+1];if(k>.02){D.luz(X,Y-9*e,26*e*Math.min(1.3,k),'255,190,90',.62*Math.min(1,k)*te);D.sp('flama',X,Y+1,{h:27*e*k*te,ay:.94,crudo:1,giro:.10*Math.sin(D.t*3+i)+.9*so+.10*D.racha(X)})}
    // el humito al apagarse
    const t=um-.30-i*.07;if(t>0&&t<1.5)for(let j=0;j<3;j++){const v=t-j*.16;if(v>0&&v<1.1)D.sp('humo',X+(14*v+5*Math.sin(v*7+i))*e,Y-46*v*e,{h:(9+24*v)*e,al:.55*(1-v/1.1)})}
    // la chispa al prender
    const c=um-1.25-i*.17;if(c>0&&c<.45)D.luz(X,Y-9*e,36*e*Math.sin(D.PI*c/.45),'255,232,170',.75)});
   // el soplido: rayas de aire que cruzan de izquierda a derecha sobre el pastel
   if(um<1.1)for(let j=0;j<7;j++){const q=(um-j*.05)/.75;if(q<=0||q>=1)continue;const k=Math.sin(D.PI*q);D.luz(640+(-330+660*q)*e+30*j-90,by-(150-22*j)*e+8*Math.sin(q*9+j),120*e*k,'226,240,255',.55*k,3.2*e)}
   // y al prenderse otra vez truena el confeti
   bota(D,['dr','da','dc'],640,by-h*.80,by+8*e,um-1.45,{cuadros:6,n:66,v:520,k:e,tam:[13,23],dur:2.9,abre:178,g:1050,plano:1,sem:D.veces('moneda')*7})}},
 // de cerca: una flor de crema con su velita al lado de cada boton; las velitas se apagan y se prenden con la moneda, y se agachan cuando se mueve la eleccion
 alVestir(D,t,a,b,w,h){const um=D.hace('moneda'),m=D.hace('mueve');if(t==='boton'){const de=a>600,X=de?a+w+12:a-13,i=de?4:0,k=arde(D,um,i),Y=b+h-10;D.sp('velita',X,Y,{h:46,ay:.95});const p=(DECO.puntos('velita')||[[.5,.1]])[0],y=Y-46*(.95-p[1]);if(k>.02){D.luz(X,y-7,20*k,'255,190,90',.6*Math.min(1,k));D.sp('flama',X,y+1,{h:19*k*(.92+.10*Math.sin(D.t*9+i)),ay:.94,crudo:1,giro:.08*Math.sin(D.t*3+i)+.7*Math.exp(-m*3.5)*Math.sin(m*14)+(um<.5?.8*Math.sin(D.PI*um/.5):0)})}D.sp('roseta',X,Y+1,{h:23})}
  if(t==='barra'&&D.modo==='normal'&&um<1.6)D.estalla(['dr','da','dc'],1196,b+26,um,{cuadros:6,n:34,v:300,g:430,tam:[8,14],abre:176,dur:1.4,sem:D.veces('moneda')*7})},
 // al pedir una cancion: un globo se infla en la orilla de la portada, truena y suelta estrellas
 delante(D){const u=D.hace('elige'),P=D.portada;if(u>3.2||!P)return;const n=D.modo!=='atraccion',ex=D.modo==='extendido',S=P[2],v=D.veces('elige'),B=n?[[0,0,(ex?.74:.62)*S,.72]]:[[-.42,.0,1,.72],[-.19,.16,.82,1.06]],hb=126;
  B.forEach((q,j)=>{const t0=u-q[1],X=P[0]+q[0]*S,Y=n?P[1]+S*.40:P[1]-S/2-4,H1=n?q[2]:hb*q[2],tr=q[3]-q[1],cy=Y-H1*.56,c=v+1+j*2;if(t0<=0)return;if(t0<tr){const k=D.sv(t0/.5)*(1+.05*Math.sin(t0*26))+(t0>.5?.10*(t0-.5)/.22:0);D.sp(GL[c%4],X,Y,{h:H1*Math.max(.05,k),ay:.985,giro:.05*Math.sin(t0*18+j)});return}
   const t=t0-tr;if(t<.28){const k=t/.28;D.luz(X,cy,H1*(.5+.5*k),'255,240,200',1-k)}
   if(t<.55)for(let i=0;i<7;i++){const an=D.PI*2*i/7+v+j,r=H1*(.25+1.5*t);D.sp('trozo',X+Math.cos(an)*r,cy+Math.sin(an)*r+300*t*t,{h:20,giro:an+t*9,al:1-t/.55})}
   bota(D,['dulcer','dulcec','dulcea'],X,cy,n?P[1]+S/2+6:D.y0-10,t,{n:j?9:13,v:n?250:330,tam:n?[16,24]:[28,42],dur:n?1.6:2.6,abre:ex?60:130,g:n?520:980,plano:1,sem:v*13+j*77,z:n?()=>1:(X,Y)=>D.sv((Math.hypot(Math.max(0,606-X),Math.max(0,300-Y,Y-734))-(X>606&&Y>300&&Y<734?0:0))/40+(X<606||Y<300||Y>734?.35:0))})})},
 // en la esquina del disco elegido: el mono dorado con sus rizos, el disco es un regalo
 elegido(D,a,b,m){D.sp('monoesq',a+14,b+8,{h:92,ay:.30,giro:-.10+.03*Math.sin(D.t*1.7)+.40*Math.exp(-m*2.2)*Math.sin(m*11)})}
})}
// con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
{const f=DECO.F.cumple,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.66*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
