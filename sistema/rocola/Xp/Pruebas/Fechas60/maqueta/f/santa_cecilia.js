// DIA DEL MUSICO, SANTA CECILIA. Todo es musica: el piso es un teclado de piano que toca solo, arriba hay un pentagrama de cuerdas doradas con sus notas. Moneda: las trompetas se levantan y tocan fanfarria. Elegir: el disco de vinilo sale de su portada, girando, y suelta sus notas. Cambia la cancion: una escala corre por todo el piano y el violin la acompaña. Musica: teclas, tubos del organo, acordeon y tarola.
{
const PZ=320/48,VIN=[466,122],NO=[['negra',126,-1],['corchea',188,-3],['doble',262,0],['negra',344,2],['corchea',410,0],['negra',478,-2],['doble',548,-1],['corchea',724,-2],['negra',796,0],['doble',862,-2],['negra',946,1],['corchea',1010,2],['negra',1082,0],['doble',1156,-1],['negra',1236,1]];
// que tan hundida va la tecla i de N: la musica escoge teclas por banda; al cambiar de cancion corre una escala
const hunde=(D,L)=>{const o=[];for(let j=0;j<8;j++){const v=D.suena?1.9:.62,q=D.t*v+j*.37,n=Math.floor(q),f=q-n,k=Math.floor((j+D.az(n*7.3+j*13.1))*L/8),a=D.suena?D.lim((D.b[j]||0)*1.7-.22):(j%3===n%3?.75:0);if(a>.05)o.push([k,a*Math.pow(1-f,.6)])}return o};
// el teclado de la orilla (a,b): b es la parte de abajo; h su alto; toca solo
// en las barras delgadas las teclas van mas anchas, para que se lean como piano y no como rayitas
const teclado=(D,a,b,w,h,top)=>{const n=Math.max(1,Math.round(w/(h*PZ*(h<27?1.5:1)))),c=w/n,s=c/(h*PZ),L=n*14,uc=D.hace('cambia');for(let i=0;i<n;i++)D.sp('octavas',a+(i+.5)*c,b,{h,ay:1,sx:s*1.002});
 const pon=(k,al)=>{if(al<.06)return;const x=a+(k+.5)*w/L;D.sp('teclab',x,b,{h,ay:1,sx:s,al:D.lim(al*1.15),crudo:true});if(h>32)D.luz(x,b-h*.45,h*.75,'255,176,64',al*.55)};hunde(D,L).forEach(q=>pon(q[0],q[1]));
 const um=D.hace('moneda');if(um<2.6&&(D.modo==='normal'||D.sinF)){const c=D.lim(um*5)*D.lim((2.6-um)*2);for(let j=0;j<10;j++){const q=um*4.5-j*.35;if(q>0&&Math.floor(q)%2===0)pon(Math.floor(L*(j+.5)/10),c*(1-(q%1)*.6))}}
 if(uc<2.4)for(let k=Math.max(0,Math.floor((uc*.62-.22)*L));k<Math.min(L,(uc*.62-.02)*L);k++)pon(k,D.ola(uc,k/L,.62,.045));
 if(top)for(const e of [0,1])D.sp('mejilla',a+e*w,b,{h:h*1.03,ay:1,voltea:!!e})};
// el disco entero (dos mitades) con su etiqueta dando vueltas
const disco=(D,x,y,R,g,al)=>{for(const m of [0,D.PI])D.sp('vinil',x,y,{w:R*2,ay:1/1.13,giro:m,al,crudo:true});D.sp('etiqueta',x,y,{h:R*.74,giro:g,al,crudo:true})};
const onda0=(D,k)=>-16.2*Math.cos(D.PI*2*k);
DECO.fecha('santa_cecilia',{pie:28,nombre:'Santa Cecilia, día del músico',dias:'22 de noviembre',aurora:['255,190,76','222,44,92','150,72,224','255,236,196'],
 dice:{moneda:'Las trompetas se levantan de su cojín y tocan una fanfarria',elige:'El disco de vinilo sale girando de su portada y suelta sus notas',cambia:'Una escala corre por todo el piano, tecla por tecla, y el violín la acompaña',musica:'El piano toca solo, los tubos del órgano se prenden por nota, el acordeón respira y la tarola marca el golpe',viste:'Teclados de piano en las barras, cenefas de terciopelo con flecos, y brazos de guitarra, con sus trastes y clavijas, en botones, tarjetas y portadas'},
 viste:{arriba:{img:'mastil',alto:30,sube:.60,en:{boton:.74,letras:.70,tarjeta:.64,pastilla:.50,marco:.84,casilla:.54,cubo:1}},abajo:{img:'cenefita',alto:47,sube:.10,en:{buscar:.36,letras:.42,boton:.40,panel:.33,cubo:.86}}},
 gorro:{img:'gorro',alto:1.12,dy:.60,dx:0,giro:.07},onda:['#ffc64a','#ee3458','#fff0cc'],cabeza:{img:'clave',alto:44,dy:-1,luz:'255,196,90'},
 arriba(D){const ex=D.modo==='extendido',e=ex?.84:1,w=D.W/2+26,uc=D.hace('cambia'),um=D.hace('moneda'),raf=Math.exp(-uc*1.0),A={amp:1.2+2.4*raf,n:16},li=1-D.lis,cy=(ex?116:138)-46*D.lis,G=D.golpe,sy=1+.14*Math.sin(D.t*.9)+.16*G+(uc<6?.55*raf*Math.sin(uc*8):0);
  D.ondea('cenefa',0,-14,w,A);D.ondea('cenefa',D.W-w,-14,w,{...A,fase:2,voltea:true});
  if(li>.02){const m=D.W/2,o={w:m+1,sy,al:li,crudo:true};D.sp('penta',m/2,cy,o);D.sp('penta',D.W-m/2,cy,{...o,voltea:true});
   // las notas van sentadas en las cuerdas y brincan cada una con su banda
   NO.forEach(([n,x,l],i)=>{const iz=x<640,k=(iz?x:D.W-x)/(D.W/2),y=cy+sy*(onda0(D,k)-l*5.1*(1-.16*Math.sin(2*D.PI*k)**2)),v=D.suena?D.lim((D.b[(i*3)%8]||0)*1.25-.18):.12*Math.max(0,Math.sin(D.t*1.1-i*.8)),o=Math.max(D.ola(uc,x/D.W,.62,.07),D.ola(um-.3,Math.abs(x-640)/640,.9,.10)),b=Math.max(v,o),pe=.15*sy*Math.sin(2*D.PI*k)*(iz?1:-1);
    if(b>.42)D.luz(x,y-12-24*b,24*e,'255,200,96',(b-.3)*.9*li);D.sp(n,x,y-24*b,{h:(n==='negra'?47:50)*e,ax:n==='doble'?.26:n==='negra'?.45:.36,ay:.80,giro:pe+.10*Math.sin(D.t*2.1+i)*(.3+b),al:li,crudo:true})});
   D.sp('clave',44,cy+sy*onda0(D,.07)+3,{crudo:true,h:104*e,giro:.03*Math.sin(D.t*1.2)+.05*G,al:li})}
  // el medallon: la lira de Santa Cecilia
  for(const s of [-1,1])D.cuelga('borla',640+s*72*e,20,ex?20:16,{h:52*e,hilo:'#e8b04a',fase:s,amp:.05+.12*raf,gr:2});
  D.sp('lira',640,ex?58:67,{h:(ex?112:134)*(1+.03*G),giro:.02*Math.sin(D.t*.9)})},
 vuela(D){const at=D.modo==='atraccion',nor=D.modo==='normal',ex=D.modo==='extendido',u=D.hace('elige');
  D.sube({s:['corchea','negra','doble'],n:6,tam:[20,34],vel:18,al:.8,sem:7});D.chispas({n:6,c:['255,206,110','255,240,210'],r:13});
  // el disco sale de su portada
  if(at&&u<4.6&&D.portada){const P=D.portada,R=200,q=u<1?1-Math.pow(1-u,3)*Math.cos(u*4.2):1-D.sv((u-3.5)/1.0),y=D.mez(P[1],258,q);
   D.sp('vinil',P[0],y,{w:R*2,ay:1/1.13,crudo:true});D.sp('etiqueta',P[0],y,{h:R*.725,giro:u*4.4,crudo:true})}},
 // cuando sale «Lo mas pedido», la fila del piso se hace chica (como si se hiciera para atras) para no quedar bajo el quinto renglon
 abajo(D){const k=D.chica?1:1-.68*D.sv(D.lis||0),e=D.e,p=D.pie;D.e=e*k;D.pie=k<1?(p+18*(1-k)*e)/(k*e):p;this.piso(D);D.e=e;D.pie=p},
 piso(D){const ue=D.hace('elige'),at=D.modo==='atraccion',nor=D.modo==='normal',e=D.e,B=D.y0+2-D.pie*e,G=D.golpe,b=D.b,um=D.hace('moneda'),uc=D.hace('cambia'),S={sombra:0},ba=D.suena?1:.3,t=D.t,va=(f,k)=>.03*ba*Math.sin(t*2.4+f)+.035*(b[k]||0)*Math.sin(t*5+f),br=k=>1+.03*G+.02*(b[k]||0);
  const fue=D.suena?t*2.4:t*1.0,ac='acordeon'+Math.min(3,Math.floor((.5+.5*Math.sin(fue))*4));
  // la fanfarria: tres toques
  const lev=um<2.7?D.sv(um/.28)*(1-D.sv((um-2.2)/.5)):0,toq=um<2.7?Math.max(0,Math.sin((um-.35)*7.4))*lev*(um>.35&&um<2.05?1:0):0,TR=[[574,1],[1032,-1]];
  let ip=0;const salto=nor&&um<2.4?q=>-.5*Math.sin(D.PI*D.lim((um-q*.12)/.45)):()=>0;
  D.fila([['gramofono',66,152,{...S,pared:1,giro:.012*Math.sin(t*3)*ba,sy:1+.03*G}],['atril',398,120,S],['arpa',302,158,{...S,pared:1,giro:va(1,5)*.5}],['organo',776,166,{...S,pared:1}],['tarola',936,86,{...S,pared:1,sy:1-.05*G}],['tololoche',1124,166,{...S,pared:1,giro:va(0,0),sy:br(0)}],['guitarra',1190,146,{...S,pared:1,giro:va(2,3),sy:br(2)}],['microfono',1250,134,S],['metronomo',650,62,S],['violin',VIN[0],VIN[1],{...S,pared:1,giro:va(3,6)}],[ac,186,88,S]].map(q=>[q[0],q[1],q[2],{...q[3],lejos:1,al:1.25,baja:7/q[2]+(nor&&q[3].pared?salto(ip++):0)}]));
  if(!nor){
   // organo: cada tubo con su nota
   const O=DECO.puntos('organo')||[],h=166*e,w=h*235/182;O.forEach((p,i)=>{const v=D.suena?D.lim((b[Math.abs(i-7)%8]||0)*1.3-.12):.30*Math.max(0,Math.sin(t*1.3-i*.55)),o=Math.max(v,D.ola(uc,(776+(p[0]-.5)*w)/D.W,.62,.08),.9*Math.min(1,lev)*(.6+.4*toq));if(o<.06)return;const x=776+(p[0]-.5)*w,y=B-(1-p[1])*h;D.luz(x,y-22*e*o,6*e,'255,214,130',o,34*e);D.luz(x,y,8*e,'255,150,50',o)});
   // varilla del metronomo
   D.sp('varilla',650,B-16*e,{h:44*e,ay:.86,giro:.46*Math.sin(t*D.PI*(D.suena?1.6:.9))});
   // arco del violin
   const vi=uc<2.6?1:0,am=(vi?30:D.suena?8+22*(b[5]||0):7)*e,ve=vi?9:D.suena?4.2:1.4;D.sp('arco',VIN[0]+6*e+am*Math.sin(t*ve),B-41*e-am*.10*Math.sin(t*ve),{h:10.5*e,giro:-.14+.04*Math.sin(t*ve*.5)});
   // baquetas: una y una
   const gl=D.suena?G:0;for(const s of [-1,1]){const k=D.suena?(Math.floor(t*4)%2===(s>0?1:0)?gl:.15*gl):0;D.sp('baqueta',936+s*31*e,B-(88+14*(1-k))*e,{h:6.4*e,ax:.0,ay:.5,voltea:s>0,giro:s*(-.42*(1-k)-.02)})}
   // trompetas en su cojin
   TR.forEach(([x,s],i)=>{D.sp('cojin',x,B+1,{h:35*e,ay:1});const y=B-(46+44*lev+5*toq)*e,g=s*(.46*lev+.05*toq);D.sp('trompeta',x,y,{h:45*e*(1+.05*toq),voltea:s<0,giro:g});
    if(lev>.05){const bx=x-s*58*e*Math.cos(g),by=y-58*e*Math.abs(Math.sin(g))-2*e;D.luz(bx,by,(16+22*toq)*e,'255,214,120',.55*lev+.4*toq);for(let j=0;j<8;j++){const z=j*3.7+i*11,v=um-.38-.21*j;if(v<0||v>1.25)continue;const an=(-90-s*(28+34*(D.az(z)-.5)))*D.PI/180,V=(190+90*D.az(z+1))*e,X=bx+Math.cos(an)*V*v*.9,Y=by+Math.sin(an)*V*v+.5*330*e*v*v;D.sp(['corchea','negra','doble'][j%3],X,Y,{h:(34+12*D.az(z+2))*e*Math.min(1,v*6),al:D.lim((1.25-v)*2.5),giro:.5*Math.sin(v*5+z)})}}});
  }
  // en «ahora suena» el disco sale por delante de los instrumentos, y al final se va, chiquito, al plato del gramofono, que lo toca
  if(D.modo==='extendido'&&ue<4.8&&D.portada){const q=ue<.9?1-Math.pow(1-ue/.9,3)*Math.cos(ue*4.6):1,f=D.sv((ue-2.6)/.9),gx=74,gy=B-52*e,R=D.mez(104,11,f),x=D.mez(D.portada[0],gx,f),y=D.mez(D.mez(830,640,q),gy,f)-70*Math.sin(D.PI*f);
   if(f<1){disco(D,x,y,R,ue*4.4,1)}else for(let i=0;i<4;i++){const v=ue-3.4-.22*i;if(v>0&&v<1.2){D.sp(['corchea','doble','negra','corchea'][i],50-34*v+16*Math.sin(v*4+i),B-(118+70*v)*e,{h:30*Math.min(1,v*5),al:D.lim((1.2-v)*2.5),giro:.3*Math.sin(v*5+i)})}}}
  if(at){for(let i=0;i<4;i++)D.espejo('octavas',160+320*i,D.y0+3,48);teclado(D,0,D.y0+4,D.W,48)}
  // de cada tecla de la escala brinca una nota
  const un=uc;if(un<3.4)for(let i=0;i<12;i++){const k=(i+.5)/12,u=un-(k+.10)/.62;if(u<=0||u>1.1)continue;const x=k*D.W+20*Math.sin(i*4+u*3),y=D.y0-(20+190*u*(1-.36*u))*(nor?.42:e);D.sp(['corchea','negra','doble'][i%3],x,y,{h:42*(nor?.62:e)*Math.min(1,u*6),al:D.lim((1.1-u)*2.6),giro:.3*Math.sin(u*6+i)})}},
 // las notas que suelta el disco: salen de su orilla y se van en fila por arriba de los titulos
 delante(D){const u=D.hace('elige'),um=D.hace('moneda'),nor=D.modo==='normal';
  // en la pared: una trompeta toca su fanfarria junto a los creditos, y la portada elegida se vuelve disco, da sus vueltas y se va a la fila
  if(nor&&um<3.2){D.luz(1195,948,95,'255,206,110',.75*D.lim(um*8)*D.lim((1.6-um)*1.2),34);const l=D.sv(um/.3)*(1-D.sv((um-2.5)/.6)),q=um>.3&&um<2.4?Math.max(0,Math.sin((um-.3)*7.4)):0;if(q>.05)D.luz(796,948,40*q+14,'255,214,120',.8*q);D.sp('trompeta',852-6*q,956-6*q,{h:44*(.5+.5*l),al:l,giro:.10+.10*q});
   for(let i=0;i<10;i++){const v=um-.42-.19*i;if(v<=0||v>1.7)continue;const k=v/1.7;D.sp(['corchea','negra','doble'][i%3],786-(250+120*D.az(i+5))*k,948-16*Math.sin(k*7+i*1.9),{h:(26+7*D.az(i))*Math.min(1,v*7),al:D.lim((1.7-v)*2.6),giro:.35*Math.sin(v*5+i)})}}
  if(nor&&u<3.4&&D.portada){const P=D.portada,c=D.sv(u/.35),f=D.sv((u-2.2)/.8),R=92*c*(1-.86*f),x=D.mez(P[0],1010,f),y=D.mez(P[1],946,f)-120*Math.sin(D.PI*f),al=1-D.sv((u-3.0)/.3);disco(D,x,y,Math.max(2,R),u*6,al)}
  if(u>4.8||!D.portada)return;const P=D.portada,ex=D.modo==='extendido';for(let i=0;i<(nor?5:9);i++){const v=u-.65-.24*i;if(v<=0||v>2.3)continue;const q=v/2.3,z=i*2.9;let x,y,h;if(nor){x=P[0]+(i-2)*(12+30*q)+7*Math.sin(v*4+i);y=P[1]+34-92*q;h=30}else if(ex){x=P[0]+70+940*q*q+30*q;y=620-26*Math.sin(q*9+i*.3)-34*q;h=30}else{x=P[0]+190+800*q*(.4+.6*q);y=236-14*Math.sin(q*10+i*.4);h=40}D.sp(['corchea','doble','negra'][i%3],x,y,{h:h*Math.min(1,v*4),al:D.lim(v*5)*D.lim((2.3-v)*2.2),giro:.22*Math.sin(v*4+z)})}},
 // lo muy propio: el teclado de piano corona cada barra, y suena con la musica o al moverse
 alVestir(D,t,a,b,w,h){if(t==='lista'&&b+h<880)D.tira('cenefita',a+10,b+h-2.6,w-20,26.3);
  if(t==='barra'){if(D.modo!=='atraccion')teclado(D,0,D.modo==='extendido'?b+5:b+13,D.W,D.modo==='extendido'?34:18)}
  else if(t==='buscar')teclado(D,a+26,b+6,w-52,20,1);else if(t==='panel')teclado(D,a+22,b+5,w-44,19,1);else if(t==='lista')teclado(D,a+24,b+3,w-48,26,1);
  else if(t==='boton'&&a>500)return},
 // en la pared: una corchea de oro parada en la esquina del disco elegido; brinca con el bajo y da una maroma al moverse
 elegido(D,a,b,m){const s=m<.9?m/.9:1,sal=m<.9?46*Math.sin(D.PI*s):10*D.golpe*(D.suena?1:0);D.luz(a+16,b-10-sal,24,'255,200,96',.35+.35*D.golpe);D.sp('corchea',a+14,b+6-sal,{h:56,ax:.36,ay:.86,giro:(m<.9?-D.PI*2*(1-D.sv(s)):0)+.10*Math.sin(D.t*2.3),sy:1-.08*D.golpe})}
});}
