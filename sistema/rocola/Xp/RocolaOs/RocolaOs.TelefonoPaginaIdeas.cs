// ROCOLA OS (la 55, encargo TB): LO QUE LA PAGINA DEL TELEFONO PONE PARA LAS SIETE IDEAS NUEVAS. Es un archivo APARTE de la pagina (RocolaOs.TelefonoPagina.cs es de TA): el contrato
// (/root/rocola-trabajo/v55/CONTRATO-TELEFONO.md) dice que TA deja cuatro sitios y pega estas cuatro constantes tal cual:
//   Css          dentro del <style>                       (/*IDEAS-CSS*/)
//   HtmlInicio   arriba del Inicio                        (<!--IDEAS-INICIO-->): los avisos en rojo, la fila con portada y los perfiles de la noche
//   HtmlMas      la pestana «Y mas»                       (<!--IDEAS-MAS-->): el diario, subir canciones, ver la pantalla y el recorrido de bocinas
//   Js           dentro del <script> de la pagina         (/*IDEAS-JS*/); TA llama a window.ideasPinta(E) tras pintar cada estado (api/estado) y le pasa el estado entero (E.ideas)
// El JS usa lo de la pagina de TA (api(ruta, metodo, q) y $) si existe, y si no sus propias funciones; todo lo que escribe en la pagina lo escapa (esc) y no usa nada fuera de la propia
// rocola (la politica de contenido de la pagina deja solo 'self'). Las fotos de la pantalla y las portadas son JPEG que sirve la rocola (img-src 'self').
namespace Rocola
{
    internal static class RocolaOsTelefonoPaginaIdeas
    {
        internal const string Css = """
.avr{background:var(--rof);color:var(--ro);border:1px solid #7a2a2a;border-radius:12px;padding:10px 12px;margin:10px 0}.avr b{display:block;font-size:16px}.avr div{font-size:14px;margin-top:3px}.avr .q{font-size:13px;opacity:.9}
.idp{width:44px;height:44px;border-radius:8px;flex:none;object-fit:cover;background:radial-gradient(circle,var(--am) 0 22%,#15131f 23% 100%);border:1px solid var(--bd)}.idp.g{width:56px;height:56px;border-radius:10px}
.idr{display:flex;gap:10px;align-items:center;padding:7px 0;border-top:1px solid var(--bd)}.idr:first-of-type{border-top:0}.idr .tx{min-width:0;flex:1}.idr b,.idr .pq{display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.idc{font-size:11px;font-weight:700;border-radius:99px;padding:1px 8px;border:1px solid var(--bd);background:var(--t2);color:var(--mu);white-space:nowrap}.idc.s{background:var(--vef);color:var(--ve);border-color:#1f7a4a}.idc.c{background:#3a2a07;color:var(--am);border-color:#7a5a1a}
details.idd{background:var(--t1);border:1px solid var(--bd);border-radius:14px;padding:12px 14px;margin:10px 0}details.idd>summary{cursor:pointer;font-weight:700;font-size:16px;list-style:none;display:flex;justify-content:space-between;align-items:center;gap:8px}details.idd>summary::-webkit-details-marker{display:none}details.idd>summary:after{content:"›";color:var(--mu);font-size:20px}details.idd[open]>summary:after{content:"⌄"}
.idt{width:100%;border-collapse:collapse;font-size:15px}.idt td{padding:4px 0;border-top:1px solid var(--bd)}.idt td:last-child{text-align:right}.idt tr:first-child td{border-top:0}
.idbars{display:flex;align-items:flex-end;gap:3px;height:70px;margin:6px 0 2px}.idbars i{flex:1;background:var(--am);border-radius:3px 3px 0 0;min-height:2px}.idbars i.v{background:var(--sw)}.idh{display:flex;justify-content:space-between;font-size:11px;color:var(--mu)}
.idseg{display:flex;gap:4px;margin:6px 0;flex-wrap:wrap}.idseg button{flex:1;min-width:64px;border:1px solid var(--bd);border-radius:9px;padding:8px 2px;font-size:13px;background:var(--t2);color:var(--mu)}.idseg button.s{background:var(--am);color:var(--amt);font-weight:700;border-color:var(--am)}
.idf{width:100%;border-radius:10px;border:1px solid var(--bd);background:#000;display:block;min-height:60px}.idrow{display:flex;gap:8px;align-items:center;justify-content:space-between;margin:6px 0}.idrow label{font-size:14px}
.idn{font-size:10px;font-weight:800;border-radius:99px;padding:1px 7px;background:rgba(184,106,0,.18);color:var(--am);margin-left:6px;vertical-align:middle;letter-spacing:.03em;white-space:nowrap}.idl{color:var(--am);font-weight:700;text-decoration:none}.lista .li>div{min-width:0}
.idseg button{white-space:normal;line-height:1.15}.idseg.pf button{min-width:0}.idbar{margin:10px 0 2px}.idsg{margin-top:8px}.idsg a{color:var(--am);font-weight:700;text-decoration:none}
.idpf{border:1px solid var(--bd);border-radius:11px;padding:8px 10px;margin:8px 0}.idpf.a{border-color:var(--ve);background:var(--vef)}.idpf .ed{display:none;margin-top:6px}.idpf.ab .ed{display:block}
""";

        internal const string HtmlInicio = """
<div id="idAvisos"></div>
""";

        // los perfiles compactos y la fila de «Ver la pantalla» (debajo del modo noche)
        internal const string HtmlPerfiles = """
<div class="t oculto" id="idPerfiles"><div class="pq"><span class="pto am"></span>PERFILES DE LA NOCHE <span id="idPerAct"></span><span class="idn">IDEA NUEVA</span></div><div class="idseg pf" id="idPerBot"></div><div class="pq">Cambia varios ajustes de un toque. <a href="#" id="idPerVer" class="idl">Ver qué mueve ›</a></div></div>
<div class="t lista" id="idPantFila"><div class="li" data-ir="Pant"><div><b>Ver la pantalla de la rocola</b><span class="idn">IDEA NUEVA</span><div class="pq">Lo que ven los clientes, en tu teléfono. Solo mirar.</div></div>›</div></div>
""";

        // lo que se suma a «Más funciones»
        internal const string HtmlMasFun = """
 <div class="li" data-ir="Sub"><div><b>Subir canciones</b><span class="idn">IDEA NUEVA</span><div class="pq">Del teléfono a la música de la rocola</div></div>›</div>
 <div class="li" data-ir="Diario"><div><b>El diario de la noche</b><span class="idn">IDEA NUEVA</span><div class="pq">Cómo te fue hoy: sin cortes, cuántas, horas pico</div></div>›</div>
 <div class="li" data-ir="Rec"><div><b>Recorrido de bocinas</b><span class="idn">IDEA NUEVA</span><div class="pq">Camina el local y marca cómo suena cada zona</div></div>›</div>
""";

        // las vistas (cada una con su ‹ para volver; las abre el Inicio y «Y más»)
        internal const string HtmlVistas = """
<div class="t oculto" id="vFila"><button class="atras" data-atras="1" type="button">‹ Volver</button><h2>La fila</h2><div class="pq">Lo que suena y lo que sigue</div><div id="idLista"></div><div class="pq" id="idCred" style="margin-top:6px"></div><p class="pq">Solo se ve. Saltar, quitar o poner créditos se hace en la rocola.</p></div>
<div class="t oculto" id="vPer"><button class="atras" data-atras="1" type="button">‹ Volver</button><h2>Perfiles de la noche</h2><div class="pq">Qué mueve cada uno</div><table class="idt" id="idPerTabla"></table>
 <div id="idPerLista"></div>
 <p class="pq">Solo mueve cosas que se ven con el oído: volumen, silencio, modo noche y modo billar. No toca la pantalla, el sistema ni nada que pueda dejar la rocola sin imagen. «Limpieza» deja la rocola en silencio: al apretar otro perfil vuelve. No hace sonar nada sin créditos.</p></div>
<div class="t oculto" id="vPant"><button class="atras" data-atras="1" type="button">‹ Volver</button><h2>La pantalla de la rocola</h2><div class="pq">Lo que ven los clientes</div>
 <img class="idf" id="idImg" alt="La pantalla de la rocola" style="display:none;margin-top:8px"><div class="pq" id="idPantEst" style="margin-top:6px">Se pide una foto chica cada 3 segundos mientras tengas esta vista abierta.</div>
 <p class="pq">Es una foto: no se puede tocar ni mandar nada.</p></div>
<div class="t oculto" id="vSub"><button class="atras" data-atras="1" type="button">‹ Volver</button><h2>Subir canciones</h2><div class="pq">Del teléfono a la música de la rocola</div><div style="margin-top:8px">
<input type="file" id="idFl" multiple accept=".mp3,.wav,.lrc,.jpg,.jpeg,.png,.bmp,audio/mpeg,audio/wav,image/*" style="width:100%;font-size:15px">
<div class="idrow"><span class="pq">Artista</span></div><input type="text" id="idAr" maxlength="80" placeholder="Los Cuervos del Sur" autocomplete="off">
<div class="idrow"><span class="pq">Disco</span></div><input type="text" id="idDi" maxlength="80" placeholder="Corridos de ayer" autocomplete="off">
<div id="idSuLs" class="pq"></div><button class="btn" id="idSu" type="button" disabled>Subir a la música de la rocola</button><div id="idSuEst" class="pq"></div>
<div class="pq">Entra en «Música de la rocola › Artista › Disco». Solo .mp3, .wav, carátulas y letras (.lrc). Hasta 200 MB por subida. <b>Nunca se borra ni se pisa nada</b>: si ya está, se salta. La música nueva sale en la pared cuando la rocola esté libre.</div></div></div>
<div class="t oculto" id="vDiario"><button class="atras" data-atras="1" type="button">‹ Volver</button><h2>El diario de la noche</h2><div class="pq">Cómo te fue hoy</div><div id="idDiarioC" class="pq" style="margin-top:8px">Aún no hay nada apuntado.</div></div>
<div class="t oculto" id="vRec"><button class="atras" data-atras="1" type="button">‹ Volver</button><h2>Recorrido de bocinas</h2><div class="pq">Camina el local y marca cómo suena cada zona</div><div style="margin-top:8px">
<div class="pq">Toca un ruido suave por una bocina a la vez y, parado en cada lugar, marca cómo se oye. Lo que marques queda apuntado con la fecha. Solo con la rocola callada; el ruido se corta solo a los 30 segundos.</div>
<div class="idseg"><button type="button" id="idRi">Ruido por la izquierda</button><button type="button" id="idRd">Ruido por la derecha</button><button type="button" id="idRp">Parar</button></div>
<div class="pq" id="idRecEst"></div><div id="idZonas"></div>
<div class="idrow"><input type="text" id="idZn" maxlength="30" placeholder="Otro lugar (ej. La barra)" style="flex:1;min-width:0"><button class="btn s g" id="idZa" type="button">Agregar</button></div>
<button class="btn" id="idRg" type="button">Guardar el recorrido</button><div id="idRecUlt" class="pq"></div></div></div>
""";

        // la pestaña «Y más»: la lista de las ideas nuevas (cada una abre la misma vista del Inicio)
        internal const string HtmlMas = """
<div class="t lista" id="idMasLista">
 <div class="li" data-ir="Fila"><div><b>Lo que suena y la fila</b><span class="idn">IDEA NUEVA</span><div class="pq">Con portada: ves quién va a sonar y qué se pidió, desde la barra.</div></div>›</div>
 <div class="li" data-ir="Pant"><div><b>Ver la pantalla de la rocola</b><span class="idn">IDEA NUEVA</span><div class="pq">Una foto pequeña de lo que ven los clientes, para revisar un ajuste sin caminar.</div></div>›</div>
 <div class="li" data-ir="Per"><div><b>Perfiles de la noche</b><span class="idn">IDEA NUEVA</span><div class="pq">Entre semana, viernes y sábado, evento, limpieza: varios ajustes de un toque.</div></div>›</div>
 <div class="li" data-ir="Sub"><div><b>Subir canciones</b><span class="idn">IDEA NUEVA</span><div class="pq">Mandas música nueva por WiFi, sin sacar la USB.</div></div>›</div>
 <div class="li" data-ir="Diario"><div><b>El diario de la noche</b><span class="idn">IDEA NUEVA</span><div class="pq">Cuántas sonaron, monedas, cortes y horas pico, sin abrir la bitácora.</div></div>›</div>
 <div class="li" data-ir="Rec"><div><b>Recorrido de bocinas</b><span class="idn">IDEA NUEVA</span><div class="pq">Caminas el local y marcas cómo se oye cada zona; queda apuntado.</div></div>›</div>
</div>
""";

        internal const string Js = """
(function(){
var IB=location.pathname.slice(-1)=='/'?location.pathname:location.pathname+'/';
var G=function(i){return document.getElementById(i)},prev={},I=null,pantTim=null,zonas=null,notas={},abiertoPerf=null,subLocal=false;
function esc(s){return String(s==null?'':s).replace(/[&<>"']/g,function(c){return {'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]})}
function cambio(k,v){var j=JSON.stringify(v);if(prev[k]===j)return false;prev[k]=j;return true}
function mmss(s){if(s<0)return '';var m=Math.floor(s/60),x=s%60;return m+':'+(x<10?'0':'')+x}
function mando(ruta,q){if(typeof api=='function')return api(ruta,'POST',q);return fetch(IB+ruta+(q?'?'+q:''),{method:'POST',cache:'no-store'}).then(function(r){return r.json()}).catch(function(){})}
function dice(m){if(window.avisa)window.avisa(m);else alert(m)}
function ideasMando(ruta,q){return mando(ruta,q).then(function(j){if(j&&j.error)dice(j.error);return j})}
var DE={cliente:'pedida por un cliente',telefono:'desde un teléfono',spotify:'de Spotify',casa:'puesta por la casa',infinito:'∞ del infinito'};
function chip(de){return '<span class="idc'+(de=='casa'||de=='infinito'?' c':de=='spotify'?' s':'')+'">'+esc(DE[de]||DE.cliente)+'</span>'}
function port(cv,g){if(!cv)return '<div class="idp'+(g?' g':'')+'"></div>';var u=IB+'api/portada?id='+encodeURIComponent(cv);return '<img class="idp'+(g?' g':'')+'" alt="" data-s="'+u+'" src="'+u+'" onerror="ideasRe(this)">'}
window.ideasRe=function(im){var n=+im.getAttribute('data-n')||0;im.removeAttribute('src');if(n>=3)return;im.setAttribute('data-n',n+1);setTimeout(function(){im.src=im.getAttribute('data-s')+'&r='+(n+1)},4000)};
/* ---- 1. los avisos en rojo ---- */
function avisos(){var A=I.avisos||[];if(!cambio('av',A))return;var h='';for(var i=0;i<A.length;i++)h+='<div class="avr"><b>'+esc(A[i].t)+'</b><div>'+esc(A[i].d)+'</div><div class="q">'+esc(A[i].q)+'</div></div>';G('idAvisos').innerHTML=h}
/* ---- 2. la fila: la tarjeta «ahora suena» del Inicio (portada, de quien, barra y «Sigue») y la vista «La fila» ---- */
function fila(){var F=I.fila;if(!F)return;var base={s:F.suena?[F.suena.t,F.suena.a,F.suena.de,F.suena.cv]:null,q:F.sigue,m:F.mas,c:F.creditos};
 if(cambio('fila',base)){var s=F.suena,h='',n=F.sigue.length;
  G('idCov').innerHTML=s?port(s.cv,1):'<div class="disco"></div>';
  var sg='';if(n){sg='Sigue: '+esc('«'+F.sigue[0].t+'»')+(n>1?' · '+esc('«'+F.sigue[1].t+'»'):'');var rest=Math.max(0,n-2)+(F.mas||0);if(rest>0)sg+=' · +'+rest}else if(s)sg='No hay nada más en la fila.';
  G('idSigue').innerHTML=(sg?sg+' · ':'')+'<a href="#" class="idl" data-ir="Fila">Ver la fila ›</a>';
  G('idLista').innerHTML=(s?'<div class="idr"><div>'+port(s.cv,1)+'</div><div class="tx"><b>'+esc(s.t)+'</b><span class="pq">'+esc(s.a)+' · suena ahora</span>'+chip(s.de)+'</div></div>':'<div class="pq">No suena nada.</div>')
   +F.sigue.map(function(x,i){return '<div class="idr"><div>'+port(x.cv,1)+'</div><div class="tx"><b>'+(i+1)+'. '+esc(x.t)+'</b><span class="pq">'+esc(x.a)+'</span>'+chip(x.de)+'</div></div>'}).join('')
   +(F.mas>0?'<div class="pq">y '+F.mas+' más…</div>':'')+(s&&!n?'<div class="pq" style="margin-top:6px">No hay nada en la fila.</div>':'');
  G('idCred').textContent='Créditos en la rocola: '+F.creditos}
 var s2=F.suena,ok=s2&&s2.dur>0&&s2.pos>=0;G('idBarra').className='barrita'+(ok?'':' oculto');G('idTiempos').className='fila pq'+(ok?'':' oculto');
 if(ok){G('idBarra').firstChild.style.width=Math.min(100,Math.round(s2.pos*100/s2.dur))+'%';G('idPos').textContent=mmss(s2.pos);G('idDur').textContent=mmss(s2.dur)}}
/* ---- 3. el diario ---- */
function diario(){var D=I.diario;if(!D||!cambio('dia',D))return;var N=D.noches||[];if(!N.length){G('idDiarioC').textContent='Aún no hay nada apuntado.';return}
 var n=N[0],mx=1,h='',orden=[];for(var i=0;i<24;i++){orden.push((8+i)%24);if(n.horas[i]>mx)mx=n.horas[i]}
 /* (la 59) la noche del diario va de las 8 a las 7: la grafica empieza a las 20 h como siempre, o antes si sono algo antes (antes eso no salia) */
 var i0=12;for(var k0=0;k0<12;k0++)if(n.horas[orden[k0]]){i0=k0;break}orden=orden.slice(i0);
 var barras='',et='';for(var j=0;j<orden.length;j++){var v=n.horas[orden[j]];barras+='<i'+(v?'':' class="v"')+' style="height:'+Math.max(3,Math.round(v*100/mx))+'%" title="'+orden[j]+' h: '+v+'"></i>'}
 et='<div class="idh"><span>20 h</span><span>0 h</span><span>4 h</span><span>8 h</span></div>';
 if(i0<12){et='';for(var q=0;q<orden.length;q+=4)et+='<span style="flex:'+Math.min(4,orden.length-q)+'">'+orden[q]+' h</span>';et='<div class="idh">'+et+'<span>8 h</span></div>'}
 h='<div class="pq">'+esc(n.dia==D.hoy?'Esta noche (empezó el '+n.dia+')':'La noche del '+n.dia)+'</div><table class="idt"><tr><td>Canciones que sonaron</td><td><b>'+n.sonaron+'</b></td></tr><tr><td>Monedas puestas</td><td><b>'+n.monedas+'</b></td></tr><tr><td>Créditos devueltos</td><td>'+n.devueltas+'</td></tr><tr><td>Hora con más gente</td><td><b>'+(n.pico>=0?n.pico+':00 a '+((n.pico+1)%24)+':00':'—')+'</b></td></tr><tr><td>Cortes del sonido</td><td>'+(n.cortes?'<b class="mal">'+n.cortes+'</b>':'0')+'</td></tr>'+(n.spotify?'<tr><td>Spotify: pedidas / enteras / devueltas</td><td>'+n.spotify.pedidas+' / '+n.spotify.enteras+' / '+n.spotify.devueltas+'</td></tr>':'')+'</table>'
  +'<div class="pq" style="margin-top:8px">Canciones por hora</div><div class="idbars">'+barras+'</div>'+et;
 if(N.length>1){h+='<div class="pq" style="margin-top:10px">NOCHES ANTERIORES</div><table class="idt">';for(var k=1;k<N.length;k++)h+='<tr><td>'+esc(N[k].dia)+'</td><td>'+N[k].sonaron+' canc. · '+N[k].monedas+' mon.'+(N[k].cortes?' · <span class="mal">'+N[k].cortes+' cortes</span>':'')+'</td></tr>';h+='</table>'}
 h+='<div class="pq" style="margin-top:8px">Son los números que la rocola ya apunta. No dice qué canciones fueron las más pedidas.</div>';G('idDiarioC').innerHTML=h}
/* ---- 4. los perfiles ---- */
function resumenPerfil(p){return (p.mudo?'en silencio':'volumen '+p.vol+' %')+' · noche '+(p.noche?p.npct+' %':'no')+' · billar '+(p.billar?'sí':'no')}
function perfiles(){var P=I.perfiles;if(!P)return;if(abiertoPerf&&G('idPerLista').querySelector('.ab'))return;if(!cambio('per',P))return;
 var h='';for(var i=0;i<P.lista.length;i++){var p=P.lista[i];h+='<div class="idpf'+(P.activo==p.k?' a':'')+'" data-k="'+esc(p.k)+'"><div class="idrow"><div><b>'+esc(p.n)+'</b><div class="pq">'+esc(resumenPerfil(p))+'</div></div><span><button class="btn g" data-p="poner" type="button">'+(P.activo==p.k?'Puesto':'Poner')+'</button></span></div>'
  +'<div class="pq"><a href="#" data-p="edita" style="color:var(--am)">Cambiar lo que mueve ›</a></div><div class="ed">'
  +'<div class="idrow"><label>Volumen <b data-v="vol">'+p.vol+'</b> %</label></div><input type="range" data-c="vol" min="0" max="100" step="1" value="'+p.vol+'">'
  +'<div class="idrow"><label>En silencio</label><button class="int chico'+(p.mudo?' on':'')+'" data-c="mudo" type="button"></button></div>'
  +'<div class="idrow"><label>Modo noche</label><button class="int chico'+(p.noche?' on':'')+'" data-c="noche" type="button"></button></div>'
  +'<div class="idrow"><label>Cuánto se oye de noche <b data-v="npct">'+p.npct+'</b> %</label></div><input type="range" data-c="npct" min="'+P.min+'" max="'+P.max+'" step="5" value="'+p.npct+'">'
  +'<div class="idrow"><label>Modo billar</label><button class="int chico'+(p.billar?' on':'')+'" data-c="billar" type="button"></button></div>'
  +'<div class="idseg"><button type="button" data-p="ahora">Usar lo de ahora</button><button type="button" data-p="guarda" class="s">Guardar</button></div></div></div>'}
 G('idPerLista').innerHTML=h;G('idPerfiles').className='t';var a=null;for(var j=0;j<P.lista.length;j++)if(P.lista[j].k==P.activo)a=P.lista[j];G('idPerAct').textContent=a?'· puesto: '+a.n:'';var bt='',tb='<tr><td class="pq">Perfil</td><td class="pq">Volumen</td><td class="pq">Noche</td><td class="pq">Billar</td></tr>';for(var m=0;m<P.lista.length;m++){var q=P.lista[m];bt+='<button type="button" data-k="'+esc(q.k)+'" class="'+(P.activo==q.k?'s':'')+'">'+esc(q.n)+'</button>';tb+='<tr><td><b>'+esc(q.n)+'</b></td><td>'+(q.mudo?'silencio':q.vol+' %')+'</td><td>'+(q.noche?q.npct+' %':'no')+'</td><td>'+(q.billar?'sí':'no')+'</td></tr>'}G('idPerBot').innerHTML=bt;G('idPerTabla').innerHTML=tb}
function ponPerfil(k){if(k=='limpieza'&&!confirm('«Limpieza» deja la rocola en silencio. ¿Ponerlo?'))return;ideasMando('api/perfil/poner','k='+encodeURIComponent(k))}
var hayPedir=false;
function irVista(v){if(v=='Fila'&&hayPedir)v='Cola';   /* (la 59) la vista vieja era de solo mirar y mandaba a un sitio que ya no existe */
 if(typeof window.irTab=='function')window.irTab('inicio');if(typeof window.ve=='function')window.ve(v)}
function ligaPerfiles(){
 G('idPerBot').addEventListener('click',function(ev){var k=ev.target.getAttribute('data-k');if(k)ponPerfil(k)});
 G('idPerVer').addEventListener('click',function(ev){ev.preventDefault();irVista('Per')});
 document.addEventListener('click',function(ev){var t=ev.target.closest?ev.target.closest('[data-ir]'):null;if(!t)return;ev.preventDefault();irVista(t.getAttribute('data-ir'))});
G('idPerLista').addEventListener('click',function(ev){var t=ev.target,box=t.closest('.idpf');if(!box)return;var k=box.getAttribute('data-k'),p=t.getAttribute('data-p'),c=t.getAttribute('data-c');
  if(p=='edita'){ev.preventDefault();box.classList.toggle('ab');abiertoPerf=G('idPerLista').querySelector('.ab')?k:null;return}
  if(p=='poner'){ponPerfil(k);return}
  if(p=='ahora'){ideasMando('api/perfil/guarda','k='+encodeURIComponent(k)+'&ahora=1').then(function(){abiertoPerf=null;prev.per=null;box.classList.remove('ab')});return}
  if(p=='guarda'){var q='k='+encodeURIComponent(k);var g=function(n){return box.querySelector('[data-c='+n+']')};
   q+='&vol='+g('vol').value+'&npct='+g('npct').value+'&mudo='+(g('mudo').classList.contains('on')?1:0)+'&noche='+(g('noche').classList.contains('on')?1:0)+'&billar='+(g('billar').classList.contains('on')?1:0);
   ideasMando('api/perfil/guarda',q).then(function(){abiertoPerf=null;prev.per=null;box.classList.remove('ab')});return}
  if(c&&t.classList.contains('int')){t.classList.toggle('on')}});
 G('idPerLista').addEventListener('input',function(ev){var t=ev.target,c=t.getAttribute('data-c');if(c=='vol'||c=='npct'){var b=t.closest('.idpf').querySelector('[data-v='+c+']');if(b)b.textContent=t.value}})}
/* ---- 5. subir canciones ---- */
function subir(){var S=I.subida;if(!S)return;var b=G('idSu');if(!b.getAttribute('data-ok')){b.setAttribute('data-ok','1');
 var ls=function(){var f=G('idFl').files,h='',t=0;for(var i=0;i<f.length;i++){t+=f[i].size;h+=esc(f[i].name)+' ('+Math.round(f[i].size/1024)+' KB)<br>'}G('idSuLs').innerHTML=h;b.disabled=!f.length||!(I.subida&&I.subida.puede)};
 G('idFl').onchange=ls;try{G('idAr').value=localStorage.getItem('idAr')||'';G('idDi').value=localStorage.getItem('idDi')||''}catch(e){}
 b.onclick=function(){var f=G('idFl').files,ar=G('idAr').value.trim(),di=G('idDi').value.trim(),tot=0;if(!f.length)return;if(!ar||!di){G('idSuEst').textContent='Escribe el artista y el disco.';return}
  for(var i=0;i<f.length;i++)tot+=f[i].size;if(tot>I.subida.tope){G('idSuEst').textContent='Pasa del tope de '+Math.round(I.subida.tope/1048576)+' MB por subida: sube menos archivos.';return}
  try{localStorage.setItem('idAr',ar);localStorage.setItem('idDi',di)}catch(e){}
  var lote=Date.now().toString(36)+Math.random().toString(36).slice(2,8),i0=0,ok=0,ya=0,mal=0,msgs=[];b.disabled=true;subLocal=true;
  function fin(){subLocal=false;b.disabled=true;G('idFl').value='';G('idSuLs').innerHTML='';G('idSuEst').innerHTML='Listo: '+ok+(ok==1?' subida':' subidas')+(ya?', '+ya+' ya estaba (se saltó)':'')+(mal?', '+mal+' sin subir':'')+'.'+(msgs.length?'<br>'+msgs.map(esc).join('<br>'):'')}
  function sig(){if(i0>=f.length){fin();return}var a=f[i0++],x=new XMLHttpRequest();
   x.open('POST',IB+'api/subir?nombre='+encodeURIComponent(a.name)+'&artista='+encodeURIComponent(ar)+'&disco='+encodeURIComponent(di)+'&lote='+lote);
   x.upload.onprogress=function(e){if(e.lengthComputable)G('idSuEst').textContent='Subiendo '+i0+' de '+f.length+' · '+a.name+' · '+Math.round(e.loaded*100/e.total)+' %'};
   x.onload=function(){var j={};try{j=JSON.parse(x.responseText)}catch(e){}if(x.status==200&&j.estado=='ok')ok++;else if(x.status==200&&j.estado=='ya')ya++;else{mal++;msgs.push(a.name+': '+(j.error||'no se pudo'));if(x.status==413||x.status==507||x.status==409){fin();return}}sig()};
   x.onerror=function(){mal++;msgs.push(a.name+': se cortó la conexión');fin()};x.send(a)}
  G('idSuEst').textContent='Subiendo…';sig()}}
 if(cambio('sub',[S.puede,S.motivo,S.subiendo,S.ultimo])){var e=G('idSuEst');if(!S.puede)e.textContent=S.motivo;else if(!/^(Subiendo|Listo)/.test(e.textContent))e.textContent=S.ultimo||''}
 if(!subLocal)b.disabled=!G('idFl').files.length||!S.puede}
/* ---- 6. ver la pantalla: la foto solo se pide con la vista «Pantalla» abierta, el Inicio a la vista y la pagina visible ---- */
var vistaAct='';
function pantallaMira(){return vistaAct=='Pant'&&!document.hidden&&(!G('pInicio')||G('pInicio').style.display!='none')}
function pantallaFoto(){if(!pantallaMira())return;var im=G('idImg');im.onload=function(){im.style.display='block';G('idPantEst').textContent='Foto de la rocola (se renueva cada 3 s).'};
 im.onerror=function(){im.style.display='none';var P=I&&I.pantalla;G('idPantEst').textContent=P&&!P.libre?P.motivo:'Esperando la foto… (la rocola la hace cuando está libre)'};im.src=IB+'api/pantalla.jpg?t='+Date.now()}
window.ideasVista=function(x){vistaAct=x||'';clearInterval(pantTim);pantTim=null;if(vistaAct=='Pant'){pantallaFoto();pantTim=setInterval(pantallaFoto,3000)}else{var im=G('idImg');if(im)im.removeAttribute('src')}};
function pantalla(){if(!G('idPant')&&!G('vPant'))return;if(!ligadoPant){ligadoPant=true;document.addEventListener('visibilitychange',function(){if(pantallaMira())pantallaFoto()})}
 var P=I.pantalla;if(P&&vistaAct=='Pant'&&!P.libre){G('idImg').style.display='none';G('idPantEst').textContent=P.motivo}}
var ligadoPant=false;
/* ---- 7. el recorrido ---- */
var NOTAS=[['no_se_oye','No se oye'],['bajo','Bajo'],['bien','Bien'],['fuerte','Fuerte']];
function zonasLista(){if(zonas)return zonas;try{zonas=JSON.parse(localStorage.getItem('idZonas')||'null')}catch(e){zonas=null}var Z0=[];for(var k=1;k<=12;k++)Z0.push('Mesa de billar '+k);Z0.push('La barra','La entrada','Baño de hombres','Baño de mujeres');var V0=['Mesa de billar 1','Mesa de billar 2','La barra','La entrada','El baño'];if(zonas&&zonas.length&&zonas.indexOf('El baño')>=0&&zonas.indexOf('Mesa de billar 3')<0){var x=Z0.slice();for(var k=0;k<zonas.length;k++)if(V0.indexOf(zonas[k])<0&&x.indexOf(zonas[k])<0&&x.length<20)x.push(zonas[k]);zonas=x;try{localStorage.setItem('idZonas',JSON.stringify(zonas))}catch(e){}}if(!zonas||!zonas.length)zonas=Z0;return zonas}
function zonasPinta(){var Z=zonasLista(),h='';for(var i=0;i<Z.length;i++){h+='<div class="idrow"><b>'+esc(Z[i])+'</b></div><div class="idseg" data-z="'+i+'">';for(var j=0;j<NOTAS.length;j++)h+='<button type="button" data-n="'+NOTAS[j][0]+'" class="'+(notas[Z[i]]==NOTAS[j][0]?'s':'')+'">'+NOTAS[j][1]+'</button>';h+='</div>'}G('idZonas').innerHTML=h}
function recorrido(){var R=I.recorrido;if(!R)return;if(!G('idRi').getAttribute('data-ok')){G('idRi').setAttribute('data-ok','1');zonasPinta();
  G('idRi').onclick=function(){ideasMando('api/recorrido/suena','lado=izq')};G('idRd').onclick=function(){ideasMando('api/recorrido/suena','lado=der')};G('idRp').onclick=function(){ideasMando('api/recorrido/para')};
  G('idZonas').addEventListener('click',function(ev){var t=ev.target,n=t.getAttribute('data-n'),seg=t.closest('[data-z]');if(!n||!seg)return;var z=zonasLista()[+seg.getAttribute('data-z')];notas[z]=n;var bs=seg.querySelectorAll('button');for(var i=0;i<bs.length;i++)bs[i].className=bs[i]==t?'s':''});
  G('idZa').onclick=function(){var v=G('idZn').value.trim().replace(/[|~]/g,' ');if(!v)return;var Z=zonasLista();if(Z.indexOf(v)<0&&Z.length<20)Z.push(v);try{localStorage.setItem('idZonas',JSON.stringify(Z))}catch(e){}G('idZn').value='';zonasPinta()};
  G('idRg').onclick=function(){var Z=zonasLista(),q=[];for(var i=0;i<Z.length;i++)if(notas[Z[i]])q.push(Z[i].replace(/[|~]/g,' ')+'~'+notas[Z[i]]);if(!q.length){dice('Marca cómo se oye al menos un lugar.');return}
   ideasMando('api/recorrido/guarda','z='+encodeURIComponent(q.join('|'))).then(function(j){if(j&&!j.error){notas={};zonasPinta();dice('Recorrido guardado.')}})}}
 if(cambio('rec',R)){G('idRecEst').textContent=R.suena?'Suena el ruido por la '+(R.lado=='der'?'derecha':'izquierda')+' ('+R.restan+' s).':(R.puede?'':R.motivo);G('idRi').disabled=G('idRd').disabled=!R.puede;
  var h='';for(var i=0;i<R.ultimos.length;i++){var u=R.ultimos[i];h+='<div style="margin-top:6px"><b>'+esc(u.cuando)+'</b>: '+u.zonas.map(function(z){var nn=NOTAS.filter(function(x){return x[0]==z.n})[0];return esc(z.z)+' → '+esc(nn?nn[1]:z.n)}).join(' · ')+'</div>'}
  G('idRecUlt').innerHTML=R.ultimos.length?'<div style="margin-top:8px">ÚLTIMOS RECORRIDOS</div>'+h:''}}
var ligado=false;
window.ideasPinta=function(E){if(E)hayPedir=!!E.pedir;if(!E||!E.ideas||!G('idAvisos'))return;I=E.ideas;if(!ligado){ligado=true;ligaPerfiles()}
 try{avisos();fila();diario();perfiles();subir();pantalla();recorrido()}catch(e){if(window.console)console.log(e)}};
})();
""";
    }
}
