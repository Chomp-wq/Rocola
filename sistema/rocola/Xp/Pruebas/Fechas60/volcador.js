// node volcador.js CLAVE : corre LA MAQUETA DE VERDAD (maqueta/deco.js y maqueta/f/CLAVE.js, sin cambiarles nada) con un lienzo de mentira que, en vez de pintar,
// apunta cada dibujo. Los momentos salen de momentos.js. Escribe en la salida un chorro de numeros (float64) que lee «Fechas60 compara CLAVE»:
//   [codigo, cuantos, ...]  1 escena · 2 cuadro (el estado) · 3 suceso · 4 pinta algo · 5 un dibujo · 6 fin de lo pintado · 9 fin de todo (los nombres van a la salida de errores)
const fs=require('fs'),path=require('path'),vm=require('vm'),{escenas,onda}=require('./momentos.js');
const k=process.argv[2],A=__dirname+'/maqueta',motor=k.startsWith('todo'),kh=motor?'navidad':k,J=JSON.parse(fs.readFileSync(`${A}/a/${kh}.json`)),IDX={};
{let en=false,i=0;for(const r of fs.readFileSync(__dirname+'/../../RocolaOs/Recursos/fechas/fechas.txt','utf8').split('\n')){if(r[0]==='F')en=r.split(' ')[1]===kh;else if(en&&r[0]==='I')IDX[r.split(' ')[1]]=i++}}
const USO={};   // de cada imagen, si se pinta con la tinta de la hora (1), cruda (2) o de las dos maneras (3)
const NOMS=Object.keys(J).filter(n=>n[0]!=='_');for(const n of NOMS)if(!(n in IDX))throw Error('fechas.txt no tiene '+n);
// ---- la salida
let B=Buffer.alloc(1<<20),nb=0;const saca=()=>{let i=0;while(i<nb){try{i+=fs.writeSync(1,B,i,nb-i)}catch(e){if(e.code==='EPIPE')process.exit(0);if(e.code!=='EAGAIN')throw e}}nb=0};
const di=(c,...a)=>{if(nb+8*(a.length+2)>B.length)saca();B.writeDoubleLE(c,nb);B.writeDoubleLE(a.length,nb+8);nb+=16;for(const v of a){B.writeDoubleLE(+v,nb);nb+=8}};
// ---- el lienzo de mentira
const color=s=>{s=String(s);if(s[0]==='#'){const h=s.slice(1);return [h.length===3?parseInt([...h].map(c=>c+c).join(''),16):parseInt(h,16),1]}const m=s.match(/[\d.]+/g).map(Number);return [(m[0]<<16|m[1]<<8|m[2])>>>0,m.length>3?m[3]:1]};
class Ctx{constructor(c){this.canvas=c;this.m=[1,0,0,1,0,0];this.ga=1;this.op='source-over';this.fillStyle='#000';this.strokeStyle='#000';this.lineWidth=1;this.pila=[]}
 get globalAlpha(){return this.ga}set globalAlpha(v){v=+v;if(v>=0&&v<=1)this.ga=v}            // como el de verdad: lo que no vale se ignora
 get globalCompositeOperation(){return this.op}set globalCompositeOperation(v){this.op=v}
 save(){this.pila.push([this.m.slice(),this.ga,this.op,this.fillStyle,this.strokeStyle,this.lineWidth])}restore(){const p=this.pila.pop();if(p)[this.m,this.ga,this.op,this.fillStyle,this.strokeStyle,this.lineWidth]=p}
 por(a,b,c,d,e,f){const m=this.m;this.m=[m[0]*a+m[2]*b,m[1]*a+m[3]*b,m[0]*c+m[2]*d,m[1]*c+m[3]*d,m[0]*e+m[2]*f+m[4],m[1]*e+m[3]*f+m[5]]}
 setTransform(a,b,c,d,e,f){this.m=[a,b,c,d,e,f]}translate(x,y){this.por(1,0,0,1,x,y)}scale(x,y){this.por(x,0,0,y,0,0)}rotate(g){const c=Math.cos(g),s=Math.sin(g);this.por(c,s,-s,c,0,0)}
 p(x,y){const m=this.m;return [m[0]*x+m[2]*y+m[4],m[1]*x+m[3]*y+m[5]]}
 createRadialGradient(){return {pasos:[],addColorStop(k,c){this.pasos.push([k,c])}}}clearRect(){}beginPath(){this.r=[]}moveTo(x,y){this.r=[this.p(x,y)]}lineTo(x,y){this.r.push(this.p(x,y))}
 fillRect(x,y,w,h){if(this!==PANT){if(this.fillStyle.pasos)this.canvas.pasos=this.fillStyle.pasos;else if(this.op==='multiply')this.canvas.tinta=this.fillStyle;return}const [c,a]=color(this.fillStyle),p=this.p(x,y);di(5,4,...p,w,h,c,this.ga*a)}
 stroke(){const [c,a]=color(this.strokeStyle);di(5,3,...this.r[0],...this.r[1],this.lineWidth,c,this.ga*a)}
 drawImage(i,...a){if(this!==PANT){if(i===HOJA)this.canvas.hoja=true;return}if(!a.every(Number.isFinite))return;
  if(a.length===4){const [x,y,w,h]=a,q=i.pasos;if(!q)throw Error('que es esto que pinta');if(i.height===32)di(5,2,...this.p(x,y),w,h,this.ga);else di(5,1,...this.p(x+w/2,y+h/2),w/2,h/2,color(q[0][1])[0],this.ga);return}
  const [sx,sy,sw,sh,x,y,w,h]=a;if(i!==HOJA&&!i.hoja)throw Error('imagen que no es la hoja');let n=null;for(const j of NOMS){const r=J[j];if(sx>=r[0]-.01&&sy>=r[1]-.01&&sx+sw<=r[0]+r[2]+.01&&sy+sh<=r[1]+r[3]+.01){n=j;break}}if(!n)throw Error('no se de que imagen es '+a);
  const p=this.p(x,y),q=this.p(x+w,y),r=this.p(x,y+h),ar=Math.abs((q[0]-p[0])*(r[1]-p[1])-(q[1]-p[1])*(r[0]-p[0]));if(!(ar>1e-6))return;USO[n]|=i===HOJA?2:1;di(5,0,IDX[n],sx-J[n][0],sy-J[n][1],sw,sh,...p,...q,...r,this.ga,this.op==='lighter'?1:0,i===HOJA?1:0)}}
class Lienzo{constructor(){this.width=300;this.height=150}getContext(){return this.c||(this.c=new Ctx(this))}}
let HOJA=null;const PANT=new Ctx({width:1280,height:1024});
const DICHO={},W={};W.window=W;Object.assign(W,{Math,Object,Array,Number,String,Promise,Error,JSON,Date,Map,Set,parseFloat,parseInt,isNaN,isFinite,console:{log:m=>{if(!DICHO[m])process.stderr.write('  la maqueta dice: '+m+'\n');DICHO[m]=1}},
 document:{createElement:()=>new Lienzo()},Image:class{constructor(){this.width=1024;this.height=1024;HOJA=this}set src(v){setImmediate(()=>this.onload())}},fetch:async()=>({json:async()=>J})});
vm.createContext(W);for(const f of [A+'/deco.js',motor?`${__dirname}/motor/${k}.js`:`${A}/f/${k}.js`])vm.runInContext(fs.readFileSync(f,'utf8'),W,{filename:f});
const {DECO}=W,MODOS=['atraccion','extendido','normal','disco','buscador','ayuda'],SUC=['moneda','elige','cambia','mueve'],TIPOS=['barra','letras','boton','buscar','panel','lista','tarjeta','pastilla','lente','marco','cubo','casilla'],QUE=['tras','arriba','delante','viste','cubo','gorro','avance'],ON=onda();
(async()=>{let ne=0;for(const e of escenas(process.env.ROCOLA_SUAVE==='1')){await DECO.pon(k);process.stderr.write(`#${ne} ${e.nombre}\n`);di(1,ne++);DECO.olvida();
  for(const c of e.l){const o=c.o,z=o.lz,el=o.elegida||[0,0,0];for(const q of c.pasa){DECO.pasa(q);di(3,SUC.indexOf(q))}
   DECO.cuadro(PANT,c.t,o);const D=DECO.D,T=D.tinte||[1,1,1];
   di(2,c.t,MODOS.indexOf(o.modo),o.hora,o.y0,o.ca,o.viento,o.golpe,o.suena,o.quieta,o.lista,o.elegida?1:0,...el,...z.amb,z.noche,z.ta,z.ll,...o.b,D.al,D.lis,D.qui,...T.map(v=>Math.round(v*255)),z.dia);
   for(const p of c.pinta){const q=p[0];di(4,QUE.indexOf(q),...p.slice(1).map(v=>typeof v==='string'?(TIPOS.includes(v)?TIPOS.indexOf(v):color('rgb('+v+')')[0]):v));
    if(q==='viste'){PANT.globalAlpha=p[7]==null?1:p[7];DECO.viste(...p.slice(1,7));PANT.globalAlpha=1}else if(q==='avance'){if(!DECO.avance(...p.slice(1),ON))di(5,9)}else DECO[q](...p.slice(1));
    if(PANT.pila.length||PANT.ga!==1&&q!=='gorro')throw Error('el lienzo no quedo como estaba en '+q);PANT.ga=1;di(6)}}}
 di(9);saca();const u=v=>NOMS.filter(n=>(USO[n]||0)===v).join(' ');process.stderr.write(`#crudas: ${u(2)} | de las dos: ${u(3)} | nunca: ${u(0)}\n`)})().catch(e=>{process.stderr.write('FALLA '+e.stack+'\n');process.exit(1)});
