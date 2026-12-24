// DIA DE LA BANDERA (24 de febrero). Gala en la plaza: rasos tricolores en su galeria de oro. La moneda: redobla el tambor y levantan el vuelo las palomas. Elegir: baja la escarapela y condecora la portada. Cambia la cancion: dos palomas cruzan con un liston tricolor y las banderas saludan. La musica: cada banda ondea su bandera.
{const PAL=[0,1,2,3,4,5],redoble=u=>u<0||u>2.1?0:(1-u/2.1)**.5;
DECO.fecha('bandera',{get pie(){return DECO.D.modo==='atraccion'?28:6},nombre:'Día de la Bandera',dias:'24 de febrero',aurora:['20,160,84','250,246,236','222,36,58','255,206,112'],
 dice:{moneda:'Redobla el tambor y las palomas de la plaza levantan el vuelo',elige:'Baja una escarapela dando vueltas y condecora la portada',cambia:'Dos palomas cruzan con un listón tricolor y las banderas saludan a su paso',musica:'Cada bandera ondea con una parte de la canción',viste:'Barandal de oro con listón tricolor, flecos de oro y laurel en las esquinas'},
 viste:{arriba:{img:'liston',alto:25,get sube(){return DECO.D.modo==='buscador'?.34:.56},en:{barra:.84,buscar:.56,panel:.54,lista:.80,boton:.56,tarjeta:.46,pastilla:.42,marco:.72,casilla:.44,cubo:.92,letras:.50}},abajo:{img:'canelon',alto:42,sube:.05,en:{buscar:.44,letras:.56,boton:.42,lista:.60,panel:.46,cubo:.78}},esquina:{img:'ramita',tam:50,ax:.07,ay:.07,en:{lista:1,panel:.84,buscar:.60,tarjeta:.48,letras:.48}}},
 // el brillo del oro pulido recorre cada barandal con la moneda
 alVestir(D,t,a,b,w,h){const u=D.hace('moneda');
  // en la pared las palomas salen de la pastilla de los creditos y cruzan el hueco de la barra
  if(t==='barra'&&D.modo==='normal'&&u<2.6)for(let i=0;i<6;i++){const v=u-.13*i;if(v<=0)continue;const X=1000-(250+60*D.az(i+3))*v,Y=b+52-16*D.az(i)+10*Math.sin(v*4+i*2)-10*(i%3),al=D.lim(v*6)*D.lim((X-470)/90);if(al>.02)DECO.F.bandera.paloma(D,X,Y,30+10*D.az(i+7),i*.29,true,.06,al)}
  if(u<1.5&&w>90&&t!=='casilla'&&t!=='lente'){const p=D.sv(u/1.3),W=t==='barra'?D.W:w,A=t==='barra'?0:a;D.luz(A+W*p,b,Math.min(100,W*.2),'255,226,150',.95*Math.sin(Math.PI*D.lim(u/1.5)),13)}},
 gorro:{img:'chaco',alto:1.30,dy:.52,giro:.06},onda:['#17a85a','#fbf6ea','#ee2f4a'],cabeza:{img:'escarapela',alto:32,dy:-1,rueda:1,luz:'255,226,150'},
 // una bandera en su asta: (x,b) el pie, H el alto del asta, h el de la tela; cada quien ondea a su paso y saluda (se inclina) cuando le toca
 band(D,x,b,H,h,i,o={}){const um=D.hace('moneda'),uc=D.hace('cambia'),v=o.voltea,k=D.suena?D.b[i%8]:.25,g=(o.saluda||0)*(v?-1:1),n=D.t*(.85+.5*D.viento+.10*(i%3))+(this.fa||0)+i*.37+1.8*(D.veces("moneda")-Math.exp(-um*1.1))+.10*k*Math.sin(D.t*2.2+i),dx=(v?-1:1);
  D.sp(o.asta||'astita',x,b,{h:H,ay:1,giro:g});const p=o.asta?.115:.075,X=x+Math.sin(g)*H*(1-p)+dx*.8,Y=b-Math.cos(g)*H*(1-p);D.vuelta('bandera',8,n,X,Y,{funde:1,h:h*(1+.07*k),ax:.038,ay:.10,voltea:!!v,giro:g+(v?-1:1)*(.02*D.racha(x)-.05*k)})},
 paloma(D,x,y,h,f,voltea,giro=0,al=1){D.sp('paloma'+PAL[Math.floor(D.mod(D.t*2.6+f,1)*6)],x,y,{h,voltea,giro,al,crudo:1})},
 arriba(D){const at=D.modo==='atraccion',e=at?1:.84,W=D.W,um=D.hace('moneda'),uc=D.hace('cambia'),ue=D.hace('elige'),y0=at?14:12,J=[8,324,640,956,1272];
  const pasa=x=>{const d=uc*560-x-60;return uc<4&&d>0&&d<620?Math.exp(-d/190)*Math.sin(d*.035):0},vib=um<2.2?Math.exp(-um*1.6)*Math.sin(D.t*34):0;
  // estandartes detras de los rasos
  for(const k of [0,1])for(const [q,l,h] of [[0,at?56:104,168],[1,at?48:92,150]]){const X=[166,482][q],i=k?7-q*2:q*2,b=D.suena?D.b[i]:.2;D.cuelga('banderola',k?W-X:X,2,l,{h:h*e,hilo:0,ay:.03,fase:X*.02+k*2,amp:.022+.05*b,gira:1.1,giro:.10*pasa(k?W-X:X)})}
  // los rasos: cada uno respira solo y la ola del cambio los infla al pasar
  for(let i=0;i<4;i++){const c=(J[i]+J[i+1])/2,w=J[i+1]-J[i]+10,p=pasa(c);D.sp('swag',c,y0-2,{w,ay:.055,sx:1-.012*Math.sin(D.t*.7+i),sy:(at?.80:.70)*(1+.035*Math.sin(D.t*.9+i*1.9)*(1+D.viento)+.03*D.golpe+.16*p)+.006*vib})}
  for(const k of [0,1])D.sp('cornisa',k?W-W/4-1:W/4+1,-3,{w:W/2+4,ay:0,sy:at?.80:.72,voltea:!!k});
  // borlas y escarapelas en cada amarre
  for(let i=0;i<5;i++)if(i!==2)for(const s of i===0?[1]:i===4?[-1]:[-1,1])D.cuelga('borla',J[i]+s*(i%4?30:20),y0+4,at?14:10,{h:(i%4?86:104)*e,ay:.04,hilo:'#e0a63a',gr:3,fase:i+s*.7,amp:.05+(D.suena?.10*D.b[i+2]:0)+.2*Math.abs(pasa(J[i])),gira:1.2});
  for(const i of [1,3])D.sp('escarapela',J[i],y0+13*e,{h:78*e,giro:.10*Math.sin(D.t*.7+i)+(i===1?1:-1)*(uc<2.4?6.283*D.sv(uc/2.4):0)});
  // la grande del centro, con sus colas
  D.sp('colas',W/2,y0+24*e,{h:128*e,ay:0,giro:.035*Math.sin(D.t*.9)+.02*D.racha(W/2)+.10*pasa(W/2),sx:1+.03*Math.sin(D.t*1.3)});const g=ue<1.1?0:1;D.sp('escarapela',W/2,y0+22*e,{h:(124+5*D.golpe)*e*(ue<1.8?.35+.65*D.sv((ue-.7)/1.1):1),giro:.06*Math.sin(D.t*.6)});D.luz(W/2,y0+22*e,22*e,'255,226,150',.35+.4*D.golpe)},
 // la escarapela que condecora: sale del centro de arriba, viene dando vueltas y se prende en la esquina de la portada
 condecora(D,x0,y0,x,y,h,u,dur=5){if(u<0||u>dur)return;const k=D.sv(u/.95),X=D.mez(x0,x,k),Y=D.mez(y0,y,k)-70*Math.sin(Math.PI*k),v=u-.95,pr=v>0?1+.28*Math.exp(-v*6)*Math.cos(v*22):1.25-.25*k,al=D.lim((dur-u)/.5),c=Math.cos(k*Math.PI*4);if(v>0){D.sp('colas',X,Y+h*.10,{h:h*1.12,ay:0,giro:.05*Math.sin(D.t*1.4)+.5*Math.exp(-v*3)*Math.sin(v*9),al});if(v<.9)D.sp('aro',X,Y,{h:h*(1+1.25*v),al:.9*(1-v/.9),suma:1,crudo:1})}D.sp('escarapela',X,Y,{h:h*pr,sx:v>0?1:Math.max(.12,Math.abs(c)),al});if(v>0&&v<1.2)D.luz(X,Y,h*.8,'255,236,180',.8*(1-v/1.2))},
 delante(D){const u=D.hace('elige'),C=DECO.F.bandera.condecora;if(u<5)if(D.modo==='atraccion'&&D.cu)C(D,640,40,D.cu[0]+D.cu[2]-20,D.cu[1]+36,88,u);else if(D.modo==='extendido')C(D,640,36,60,812,78,u)},
 // el liston que llevan dos palomas
 lleva(D,uc,y,L,h,al=1){const p=uc/4.2;if(p<0||p>1)return;const X=D.mez(-60,D.W+L+120,p),Y=y+10*Math.sin(uc*2.6);D.ondea('cinta',X-L-h*.6,Y-L*.58/6.2/2-h*.02,L,{amp:h*.13,n:16,al});const F=DECO.F.bandera;F.paloma(D,X+h*.20,Y-h*.34,h,0,0,-.05,al);F.paloma(D,X-L*.52,Y-h*.52+h*.13*Math.sin(D.t*1.15+3.5),h*.92,.4,0,-.05,al)},
 vuela(D){const F=DECO.F.bandera,uc=D.hace('cambia'),um=D.hace('moneda');D.chispas({n:3,c:['255,220,130','255,248,230'],r:22});
  if(uc<4.3)if(D.modo==='atraccion')F.lleva(D,uc,292,430,64);else if(D.modo==='extendido')F.lleva(D,uc,572,380,58);else F.lleva(D,uc,D.y0-22,250,44,1.8);},
 abajo(D){const at=D.modo==='atraccion',W=D.W,e=D.e,y0=D.y0,um=D.hace('moneda'),uc=D.hace('cambia'),F=DECO.F.bandera,re=redoble(um),pie=y0+2-D.pie*e;
  if(D.modo==='normal'){D.fila(['laurelito','tambor','','farola','','tambor','laurelito'].map(n=>[n||'farola',0,1,{pared:1,al:n?1:0}]));for(const [x,i] of [[417,1],[833,4]])F.band(D,x,y0+1,42,17,i,{saluda:uc<3?.3*Math.sin(uc*4)*Math.exp(-uc):0});return}
  D.fila([['palacio',640,106,{lejos:1,sombra:0}],['farola',430,156,{sombra:0}],['farola',850,156,{sombra:0,voltea:1}]]);
  for(const [x,h] of [[372,92],[908,92],[36,118],[1244,118]])D.sp('laurelito',x,pie,{h:h*e,ay:1});
  for(const [x,v] of [[430,0],[850,1]])for(const p of DECO.puntos('farola')||[]){const h=156*e,w=h*1.9/3.9;D.luz(x+(p[0]-.5)*w,pie-(1-p[1])*h,(21+5*D.golpe)*e,'255,214,140',.66)}
  // las banderas: tres de cada lado y la grande en medio de la plaza
  const sal=x=>{const d=uc*(W+490)/4.2-60-x;return uc<4.3?.34*Math.exp(-(((d-60)/120)**2)):0};
  [[88,124,0],[262,124,2],[944,124,3],[1116,124,5]].forEach(([x,H,i])=>F.band(D,x,pie+1,H*e,64*e,i,{saluda:sal(x)}));
  D.sp('pedestal',640,pie+2,{h:40*e,ay:1});F.band(D,640,pie-35*e,(at?133:152)*e,(at?76:82)*e,6,{asta:'asta',saluda:0});
  for(const [x,v] of [[526,0],[754,1]])D.sp('valla',x,pie+3,{h:38*e,ay:1,voltea:!!v});
  D.suelo('grada',{n:2,sobra:4,alto:.80});
  // las palomas del piso: picotean y se van con el redoble; luego regresan
  for(let i=0;i<5;i++){const x=[548,580,700,736,470][i],v=um<900?D.lim((um-4.5-i*.25)*1.6):1,pk=Math.max(0,Math.sin(D.t*.9+i*2.1)-.72)*3.2;if(um<.12+.05*i||v>0)D.sp('palomaq',x,(at?y0-21*e:y0-2)+(i%2)*4*e,{h:27*e,ay:1,voltea:i%2==0,giro:(i%2==0?-1:1)*.55*pk,al:um<.2?1:v})}
  // las palomas de la plaza levantan el vuelo con el redoble y se van a los dos lados, por delante de todo
  if(um<3.4)for(let i=0;i<14;i++){const s=i%2?1:-1,v=um-.10-.07*i*(.6+.5*D.az(i*3.3));if(v<0)continue;const X=640+s*(30+90*D.az(i))+s*(120+230*D.az(i+4))*v*(.7+.75*v),Y=D.y0-26*e-(118*D.az(i+9)+44)*e*(1-Math.exp(-v*2.4))+9*Math.sin(v*5+i)*e,al=D.lim(v*7)*D.lim((3.3-um)/.5)*D.z(X,Y-10,14);if(al>.02&&X>-60&&X<W+60)F.paloma(D,X,Y,(58+30*D.az(i+2))*e*(.80+.10*v),i*.31,s<0,-s*.16*Math.exp(-v*1.2),al)}
  // al frente, sobre la grada: el tambor con sus baquetas y la corneta
  const y=at?y0-19*e:y0-4,k=e*(at?1:1.05),ta=[186,y],bo=re>0?1.6*Math.abs(Math.sin(um*38))*re:1.6*D.golpe;D.sombra(ta[0],y-2,104*k,.7);D.sp('tambor',ta[0],y+3-bo,{h:84*k,ay:1,sy:1+.03*bo/1.6});
  for(const s of [-1,1]){const g=re>0?.55*re*Math.abs(Math.sin(um*19+(s>0?1.57:0))):.30*D.golpe*(s>0?1:.4)+.05*Math.sin(D.t*1.1+s);D.sp('baqueta',ta[0]+s*46*k,y-(98+bo)*k,{h:70*k,ay:.12,giro:s*(1.02+g)})}
  if(re>0)D.luz(ta[0],y-66*k,(34+30*re)*k,'255,232,170',.55*re);
  D.sombra(1064,y-2,120*k,.7);D.sp('corneta',1064,y+4-.8*D.golpe,{h:80*k,ay:1});if(uc<1.6){const l=Math.sin(Math.PI*uc/1.6);D.luz(1064+60*k,y-58*k,(30+34*l)*k,'255,226,150',.9*l)}},
 // la escarapela prendida en la esquina del marco: da su vuelta al mover y otra mas grande al pedir
 elegido(D,a,b,m){const u=D.hace('elige'),k=m<1?6.283*D.sv(m):0,r=u<1.3?1+.8*Math.sin(Math.PI*u/1.3):1;D.sp('colas',a+14,b+12,{h:62,ay:0,giro:.10+.05*Math.sin(D.t*1.5)+.35*Math.max(0,1-m/1.4)*Math.sin(m*11)});if(u<1.2)D.sp('aro',a+14,b+12,{h:50+190*u,al:.9*(1-u/1.2),suma:1,crudo:1});D.sp('escarapela',a+14,b+12,{h:50*r,giro:k+(u<1.3?6.283*D.sv(u/1.3):0)})}
})}
// con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
{const f=DECO.F.bandera,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.60*q);D.pie=p*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
