// NAVIDAD. La moneda: una ola de luz recorre los focos y las campanas repican. Elegir: se abre un regalo. Cambia la cancion: la guirnalda se sacude y suelta nieve. El bajo: los focos laten.
DECO.fecha('navidad',{pie:9,nombre:'Navidad',dias:'Diciembre',aurora:['226,52,82','52,214,120','240,196,96','222,226,255'],
 dice:{moneda:'Una ola de luz recorre los focos y repican las campanas',elige:'Se abre un regalo y salen estrellas doradas',cambia:'La guirnalda se sacude y suelta nieve',musica:'Los focos laten con el bajo',viste:'Nieve sobre las barras, los botones y las portadas, carámbanos abajo y escarcha en el vidrio. La canción es un bastón de dulce con un trineo, y la estrella trae gorro'},
 // LO QUE YA EXISTE: nieve encima de las barras, los botones y las portadas; carambanos abajo; escarcha en las esquinas del vidrio; la barra de la cancion es un baston de dulce y la avanza un trineo; la estrella lleva su gorro
 viste:{arriba:{img:'nievecap',alto:27,sube:.72,en:{barra:1.15,buscar:.95,panel:.8,lista:1,boton:.62,tarjeta:.6,pastilla:.42,marco:.75,casilla:.5,cubo:1.25,letras:.5}},abajo:{img:'carambanos',alto:30,sube:.10,en:{buscar:.75,letras:.55,boton:.5,lista:.8,panel:.7,cubo:1.1}},esquina:{img:'escarcha',tam:84,al:.62,en:{barra:1,lista:.8,panel:.62,buscar:.7}}},
 gorro:{img:'gorro',alto:1.0,dy:.62,giro:.10},onda:['#ff4a55','#fff4ee'],cabeza:{img:'trineo',alto:30,dy:-6,luz:'255,220,150'},
 arriba(D){const e=D.modo==='atraccion'?1:.86,w=D.W/2+26,sac=Math.exp(-D.hace('cambia')*1.6),A={amp:2.4+16*sac,n:14},um=D.hace('moneda');
  for(const k of [0,1]){const a=k?D.W-w+0:0,o={...A,fase:k*2,voltea:!!k};D.ondea('rama',a,-30,w,o);const [fw,fh]=D.mide('rama'),h=w*fh/fw;
   (DECO.puntos('rama')||[]).forEach((p,i)=>{const u=k?1-p[0]:p[0],X=a+u*w,Y=-30+p[1]*h+D.olaY(u,o),ol=D.ola(um,X/D.W);D.luz(X,Y,13+16*ol,'255,206,120',.62*D.late('foco',i+k*20)+.9*ol)})}
  const c=(n,x,y,l,h,o)=>D.cuelga(n,x,y,l,{h:h*e,hilo:'#d9b45c',...o});
  c('estrella',210,96,52,74);c('esferaroja',330,122,26,70);c('copogrande',455,96,64,76,{gira:3});c('esferaoro',832,100,58,70);c('estrella',948,122,24,66);c('esferablanca',1072,92,56,66);
  const r=Math.max(0,1-um/2.6),re={amp:.05+.42*r,vel:r>0?7:1.2};D.cuelga('campanas',64,-6,20,{h:150*e,hilo:0,fase:0,...re});D.cuelga('campanas',D.W-64,-6,20,{h:150*e,hilo:0,fase:1.4,voltea:true,...re});
  D.sp('mono',D.W/2,-14,{h:150*e,ay:.10,giro:.02*Math.sin(D.t*1.1)});
  // la nieve que suelta la guirnalda
  const u=D.hace('cambia');if(u<2.6)for(let i=0;i<26;i++){const q=D.az(i+D.veces('cambia')*9),X=D.az(i*3.1)*D.W,Y=80+u*(120+190*q);D.sp('copo'+(i%8),X+14*Math.sin(u*3+i),Y,{h:12+16*q,al:(1-u/2.6)*D.z(X,Y),giro:u*2+i})}},
 vuela(D){D.cae({s:['copo'],cuadros:8,n:24,tam:[13,36],vel:30,gira:.12,sem:3});D.chispas({n:7,c:['255,214,110','255,240,200'],r:23})},
 abajo(D){const a=D.modo==='atraccion',W=D.W;
  D.fila([['arbolnevado',150,104,{lejos:1}],['arbolnevado',640,96,{lejos:1}],['arbolnevado',1016,100,{lejos:1,voltea:true}],
   ['arbol',62,176,{pared:1,luces:[[.5,.06,34,'255,206,90',.6,'fijo']]}],['regaloverde',118,54],['regalorojo',146,44],['reno',262,128,{luces:[[.93,.36,18,'255,70,50',.7,'fijo'],[.45,.5,54,'255,200,110',.26,'fijo']]}],
   ['cascanueces',402,116,{pared:1}],['baston',446,64],['regalooro',560,58],['regalorojo',602,66,{pared:1}],['regaloverde',716,72,{pared:1}],['baston',806,64,{voltea:true}],['cascanueces',850,116],
   ['muneco',944,126,{pared:1}],['casa',1092,146,{pared:1,luces:[[.31,.55,34,'255,186,80',.55,'vela'],[.69,.55,34,'255,186,80',.55,'vela']]}],['regalooro',1168,46],['arbol',1224,180,{pared:1,voltea:true,luces:[[.5,.06,34,'255,206,90',.6,'fijo']]}]]);
  D.suelo('nieve',{n:2});
  (DECO.puntos('arbol')||[]).forEach((p,i)=>{for(const k of [0,1]){const h=(k?180:176)*D.e,w=h*158/215,X=(k?1224:62)+((k?1-p[0]:p[0])-.5)*w;if(i<18&&D.modo!=='normal')D.luz(X,D.y0+2-9*D.e-(1-p[1])*h,9+8*D.ola(D.hace('moneda'),X/W),['255,206,120','255,110,80','255,206,120','110,200,255'][i%4],.5*D.late('foco',i*1.3+k*9))}});
  // un regalo que se abre al pedir una cancion
  const u=D.hace('elige'),R=[[602,66],[716,72],[560,58]][D.veces('elige')%3];if(u<2.2){const y=D.y0-R[1]*D.e;D.luz(R[0],y,120*Math.sin(D.PI*Math.min(1,u/1.4)),'255,222,130',.8*(1-u/2.2));D.estalla(['estrella','copo1','estrella','esferaroja'],R[0],y,u,{n:20,v:430*D.e+120,tam:[12,26],dur:2.1,sem:D.veces('elige')*11})}},
 // la nieve que se junta arriba de la portada: crece mientras esta quieta y se cae cuando gira
 delante(D){if(D.modo==='atraccion'&&D.portada[3]){}},
 // en la pared: el mono con su cascabel en la esquina del disco elegido; repica cuando se mueve la eleccion
 elegido(D,a,b,m){const k=Math.max(0,1-m/1.3);D.sp('mono',a+20,b+2,{h:62,ay:.16,giro:-.22+.35*k*Math.sin(m*16)})}
});
{const f=DECO.F.navidad,ab=f.abajo;f.abajo=D=>{const e=D.e,p=D.pie,q=D.sv(D.lis||0);if(q>0){D.e=e*(1-.5*q);D.pie=p*(1+1.1*q)*e/D.e}ab.call(f,D);D.e=e;D.pie=p}}
