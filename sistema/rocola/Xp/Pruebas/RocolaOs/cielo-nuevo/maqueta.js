// node maqueta.js CARPETA_DE_LA_MAQUETA > maqueta.json : los numeros que la maqueta (cielo.src.js) le da a la tarjeta, para las 8 horas de la maqueta
// por sus 6 climas (24-12-2026, Guadalajara, paso fijo de 0,1 s). La tarjeta se imita: solo se apuntan los uniformes.
const fs=require('fs'),vm=require('vm'),path=require('path');
let src=fs.readFileSync(path.join(process.argv[2],'cielo.src.js'),'utf8');
src=src.replace("@@ESTRELLAS@@","").replace('return{arranca,cuadro,','return{prep(){listo=true;NN=0;NW=640;NHh=480;cv={width:1280,height:1024};calidad=1;const U={},u=n=>new Proxy({},{get:(_,k)=>n+"."+String(k)});gl=new Proxy({},{get:(_,k)=>k.startsWith("uniform")?(l,a,b)=>{if(l===undefined)return;GOT[l]=Array.from(k==="uniformMatrix3fv"?b:(typeof a==="number"?[a]:a))}:(typeof k==="string"&&k===k.toUpperCase()?1:()=>({}))});for(const n of["N","G","C","E","R"])P[n]={p:n,u:u(n)}},astros2:astros,arranca,cuadro,');
const GOT={};const ctx={window:{},GOT,Float32Array,Uint16Array,Uint8Array,Math,Date,Proxy,Array,Object,String,Number,Promise,console};
const horas=[7.2,9.5,13,17.33,18.13,18.75,23,15],climas=['despejado','nubes','nublado','lluvia','tormenta','neblina'],out=[];
for(const h of horas)for(const c of climas){
  const sb={...ctx};vm.createContext(sb);vm.runInContext(src,sb);const C=sb.window.CIELO;C.prep();C.clima(c,true);
  for(const k in GOT)delete GOT[k];
  const l=C.cuadro(h,20,.1,{ho:915/1024-.012,oscuro:.1,ritmo:0,agua:false,ya:1});
  const a=C.astros2(h),u={};for(const k in GOT)if(!/\.u(A|B|C|E|N|Gr|M|VL|Lu|Lr|F|D)$/.test(k))u[k]=GOT[k].map(v=>+v.toPrecision(7));
  out.push({hora:h,clima:c,C:{...C.CLIMAS[c]},astros:{alSol:a.sol[0],azSol:a.sol[1],alLuna:a.luna[0],azLuna:a.luna[1],fase:a.fase,crece:a.crece},u,
    luz:{x:l.x,y:l.y,c:l.c,k:l.k,amb:l.amb,dia:l.dia,noche:l.noche,ta:l.ta,sol:l.sol}});
}
process.stdout.write(JSON.stringify(out));
