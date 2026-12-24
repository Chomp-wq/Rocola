// momentos.js: LOS MOMENTOS que se comparan, iguales para todas las fechas. Cada escena empieza poniendo la fecha y corre cuadro por cuadro (1/15 s), para que
// lo que se guarda entre cuadros (lo suave, el vaiven, la lista que entra, la portada que se queda quieta) tambien se compare.
// Un cuadro es {t, o: el estado, pasa: [sucesos], pinta: [[que, ...]]}. Las medidas de lo que se viste son las que usa la maqueta (rocola.js), apuntadas de ella.
const frac=v=>v-Math.floor(v),DT=1/15;
// la luz del cielo a varias horas y con varios climas: [hora, amb, noche, ta (nublado), ll (lluvia), viento, dia]
const LUCES=[[21,[.1,.15,.33],1,0,0,.4,0],[0,[.08,.1,.24],1,0,0,-.6,0],[3.5,[.1,.13,.3],1,0,.8,1.4,0],[6.4,[.52,.4,.5],.35,.9,0,0,.42],[7.6,[.62,.55,.6],0,.45,0,.4,.8],[13,[.62,.72,.9],0,0,0,.4,1],[16,[.5,.55,.6],0,0,.6,1.1,1],[18.6,[.7,.42,.36],.1,1,0,.7,.55],[19.4,[.3,.24,.42],.7,.5,.2,.2,.1]];
const banda=(i,t)=>Math.abs(Math.sin(t*(1.7+i*.63)+i*1.1))**1.5,golpe=t=>Math.exp(-frac(t*1.9)*4.2);
const celda=i=>[118+208*(i%6),239+259*(i/6|0)];   // el centro de cada disco de la pared, ya con los 11 puntos que sube el marco
const Y0={atraccion:912,extendido:697,normal:915,disco:915,buscador:915,ayuda:915},CA={atraccion:1,extendido:1,normal:.45,disco:.4,buscador:.4,ayuda:.45};
const barraAbajo=(p,k)=>p.push(['viste','barra',-20,916,1320,140,0],['avance',112,1002,1000,k,'241,132,97',0],['viste','pastilla',916,931,197,34,17],['viste','pastilla',1124,931,142,34,17]);
function pinta(m,t,x){const p=[],k=frac(t/38);
 if(m==='atraccion'||m==='extendido'||m==='normal')p.push(['tras']);if(m==='atraccion'||m==='extendido')p.push(['arriba']);
 if(m==='atraccion'){p.push(['gorro',560+330*Math.sin(t*.16),150+24*Math.sin(t*.5),44,t*1.8,0]);
  if(!x.lista){p.push(['viste','pastilla',638,521,80.94,34,17],['viste','pastilla',732.94,521,150,34,17]);const g=Math.abs(.28*Math.sin(t*.7)),q=424*(Math.cos(g)+Math.sin(g));p.push(['cubo',332-q/2,258,q,424])}}
 else if(m==='extendido')p.push(['gorro',1000+20*Math.sin(t*.3),240+9*Math.cos(t),80*(1+.09*golpe(t)),t*1.85,.12*Math.sin(t*.6)],['viste','barra',-20,697,1320,360,0],['viste','pastilla',302,840,116.3,31,15.5],['viste','tarjeta',666,742,590,77,14],['viste','tarjeta',666,827,590,77,14],['viste','tarjeta',666,912,590,77,14],['avance',446,1004,810,k,'246,169,144',1]);
 else if(m==='normal'||m==='ayuda'){p.push(['gorro',1100+60*Math.sin(t*.2),300+20*Math.sin(t*.5),46,t*1.8,.1],['viste','boton',360,10,282,56,15],['viste','boton',652,10,271,56,15],['viste','letras',35,71,1211,51,14],['viste','lente',708,74,66,33,11]);const s=x.sel||0,ap=x.aparece==null?1:x.aparece;
  for(let i=0;i<18;i++)if(i!==s)p.push(['viste','casilla',22+208*(i%6),154+259*(i/6|0),192,192,0,ap]);const [a,b]=celda(s);p.push(['viste','marco',a-112.5,b-112.5+0,225,225,13]);barraAbajo(p,k);if(m==='ayuda')p.push(['gorro',308,423.6,132,.1*Math.sin(t*.9),.03*golpe(t)])}
 else if(m==='disco'){p.push(['viste','lista',546,234,706,x.suena?673:560,28],['viste','lente',554,311+71*(Math.floor(t)%8),690,71,18]);barraAbajo(p,k)}
 else if(m==='buscador')p.push(['gorro',1060+20*Math.sin(t*.3),320,40,t*1.7,0],...(x.suena?[['viste','panel',12,174,622,660,26],['viste','panel',645,174,622,660,26]]:[['viste','panel',12,174,622,320,26]]),['viste','buscar',30,26,1221,71,22],['viste','pastilla',30,120,154,34,17],['viste','pastilla',193,120,154,34,17],['viste','pastilla',356,120,154,34,17],['viste','barra',-20,916,1320,140,0],['viste','pastilla',916,931,197,34,17],['viste','pastilla',1124,931,142,34,17]);
 if(m!=='disco'&&m!=='buscador')p.push(['delante']);return p}
// suave (ROCOLA_SUAVE=1): para comparar el motor como corre en la rocola, con relojes que se van sumando: la calma en 1 y un solo viento, y sin cambiar de pantalla ni entrar
// la lista (la maqueta lo hace de tajo y la rocola no: eso lo mira «fechas60 brinca»)
function* escenas(suave){
 let cual=0;const cuadro=(m,t,x)=>{const L=LUCES[x.luz||0],s=x.sel||0;if(suave)x.ca=1;return {t,pasa:x.pasa||[],o:{hora:L[0],y0:Y0[m],ca:x.ca==null?CA[m]:x.ca,lz:{amb:L[1],noche:L[2],ta:L[3],ll:L[4],dia:L[6]},viento:suave?.4:L[5],golpe:x.suena?golpe(t):0,b:[0,1,2,3,4,5,6,7].map(i=>x.suena?banda(i,t):0),suena:!!x.suena,quieta:!!x.quieta,lista:m==='atraccion'&&!!x.lista,modo:m,elegida:m==='normal'?[...celda(s),200]:null},pinta:pinta(m,t,x)}};
 const quieta=t=>{const q=frac(t/6)*6;return q>1.1&&q<5.7};
 for(const m of ['atraccion','extendido','normal','disco','buscador','ayuda']){
  // 1. entra, y pasan todas las horas y climas, con musica y sin ella
  {const nombre=m+': entra; todas las horas y climas',l=[];let t=20+cual;for(let i=0;i<24;i++,t+=DT)l.push(cuadro(m,t,{suena:true,quieta:quieta(t)}));for(let h=0;h<LUCES.length;h++)for(const s of [true,false])for(let i=0;i<5;i++,t+=DT)l.push(cuadro(m,t,{luz:h,suena:s,quieta:quieta(t),ca:i===4?.35:null,aparece:i/4}));yield {nombre,l}}
  // 2. cada suceso, 8 segundos; con musica y de noche unos, sin musica y de dia otros
  for(const [q,s,luz] of [['moneda',1,0],['elige',1,5],['cambia',0,7],['mueve',1,1],['moneda',0,5],['elige',0,2],['cambia',1,4]]){const nombre=`${m}: ${q} ${s?'con':'sin'} musica, a las ${LUCES[luz][0]}`,l=[];let t=37.3+cual*61.7;cual++;for(let i=0;i<18;i++,t+=DT)l.push(cuadro(m,t,{suena:s,luz,quieta:true,sel:3}));for(let i=0;i<120;i++,t+=DT)l.push(cuadro(m,t,{suena:s,luz,quieta:quieta(t),sel:q==='mueve'?(4+(i/15|0))%18:3,pasa:i===0||q==='mueve'&&i%15===0?[q]:[]}));yield {nombre,l}}
  // 3. dos seguidos: el mismo otra vez antes de acabar, y uno encima de otro
  {const nombre=m+': sucesos encimados',l=[];let t=4000.25+cual*7;const P={18:['moneda'],27:['moneda'],50:['elige'],57:['cambia'],66:['elige','mueve'],75:['moneda','cambia'],76:['moneda']};for(let i=0;i<150;i++,t+=DT)l.push(cuadro(m,t,{suena:i%60<40,luz:3,quieta:quieta(t),sel:i<66?7:8,pasa:P[i]||[]}));yield {nombre,l}}
  // 4. la rocola lleva dias prendida, y un tropiezo de mas de medio segundo
  {const nombre=m+': dias prendida, con tropiezos',l=[];let t=3*86400+.37;for(let i=0;i<40;i++,t+=i%13===12?.8:i%7===3?DT*3:DT)l.push(cuadro(m,t,{suena:true,quieta:true,sel:11,pasa:i===15?['moneda']:i===20?['cambia']:i===28?['elige']:[]}));yield {nombre,l}}}
 if(suave)return;
 // 5. la lista «Lo mas pedido» entra y sale, con sucesos a media lista
 {const nombre='atraccion: la lista entra y sale',l=[];let t=600;const P={20:['moneda'],35:['elige'],40:['elige'],70:['cambia'],75:['moneda'],108:['elige'],125:['elige']};   // con la lista a mas de la mitad, pedir una cancion no cuenta
  for(let i=0;i<170;i++,t+=DT){const li=i>30&&i<105;l.push(cuadro('atraccion',t,{suena:i>60,luz:i>85?5:0,quieta:!li&&quieta(t),lista:li,pasa:P[i]||[]}))}yield {nombre,l}}
 // 6. la portada se queda quieta y gira, varias veces
 {const nombre='atraccion: la portada quieta y girando',l=[];let t=900.1;for(let i=0;i<200;i++,t+=DT)l.push(cuadro('atraccion',t,{suena:i>100,quieta:quieta(t),pasa:i===60?['elige']:[]}));yield {nombre,l}}
 // 7. de una pantalla a otra sin quitar la fecha
 {const nombre='de pantalla en pantalla',l=[];let t=1300;const M=['atraccion','normal','disco','normal','buscador','normal','ayuda','extendido','atraccion'];for(let i=0;i<270;i++,t+=DT)l.push(cuadro(M[i/30|0],t,{suena:i>120,luz:i>150?4:0,quieta:quieta(t),sel:i/15|0,pasa:i%30===3?['mueve']:i===100?['elige']:i===185?['moneda']:i===228?['cambia']:[]}));yield {nombre,l}}
}
function onda(){const az=n=>{const s=Math.sin(n*127.1+311.7)*43758.5453;return s-Math.floor(s)},lim=(v,a,b)=>v<a?a:v>b?b:v,n=136,o=[];for(let i=0;i<n;i++){const u=i/n,sec=u<.06?.22:u<.28?.5:u<.42?.88:u<.6?.55:u<.76?.95:u<.84?.4:u<.95?1:.25;o.push(lim(sec*(.62+.38*Math.abs(Math.sin(i*1.7)*Math.cos(i*.61)))+.1*az(i+400),.1,1))}return o}
module.exports={escenas,onda};
