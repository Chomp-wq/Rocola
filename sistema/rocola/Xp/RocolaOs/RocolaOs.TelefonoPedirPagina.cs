// ROCOLA OS (la 55, encargo TF): LO QUE LA PAGINA DEL TELEFONO PONE PARA PEDIR LA MUSICA (F12). Lo arma RocolaOsTelefonoPagina.Principal() en los mismos cuatro sitios de las ideas de TB
// (/*IDEAS-CSS*/, <!--IDEAS-INICIO-->, <!--IDEAS-VISTAS-->, /*IDEAS-JS*/), pero SOLO con la clave telefono_pedir=1: apagada, las cuatro propiedades dan texto vacio y la pagina sale igual que antes.
//   Inicio:  una tarjeta «PEDIR MUSICA» con Regresar, Saltar, Poner una cancion y La fila.
//   Vistas:  «Poner una cancion» (el buscador de la rocola y, si hay, Spotify: «Poner» crea un credito y lo gasta al instante) y «La fila» (subir, bajar, deslizar a la izquierda para quitar;
//            con raton, un boton «Quitar»; la que suena no se quita) y el aviso «Quitada · Deshacer» de 5 s.
// El JS es ES5 como el de las demas piezas, escapa todo lo que escribe y no usa nada fuera de la propia rocola (la politica de contenido deja solo 'self').
// (la 57, 16-12-2026, el dueno con dos capturas de una app de musica: «la cola debe verse asi, con un estilo mas moderno, y al buscar canciones debe verse la imagen de su portada y
// poder leer el nombre completo!»; escogio «Solo el telefono») LA FILA Y EL BUSCADOR CON PORTADAS: arriba de «La fila», lo que suena con su portada grande (y de fondo, borrosa) y
// Regresar, Saltar y Poner en botones redondos; abajo «A continuacion», cada una con su portada, el nombre COMPLETO (sin cortar) y el artista, y para moverla se arrastra de «≡»
// (con raton, ▲ ▼ y «Quitar» como antes). Deslizar a la izquierda sigue quitando. «Poner una cancion»: una caja de buscar redonda, las busquedas recientes de ESTE telefono (con
// Borrar) y cada resultado con su portada y su nombre completo. Las portadas las sirve la rocola de fondo (RocolaOs.TelefonoTapas.cs).
namespace Rocola
{
    internal static class RocolaOsTelefonoPedirPagina
    {
        internal static string Css { get { return RocolaOsTelefonoPedir.Activa ? css : ""; } }
        internal static string HtmlInicio { get { return RocolaOsTelefonoPedir.Activa ? htmlInicio : ""; } }
        internal static string HtmlVistas { get { return RocolaOsTelefonoPedir.Activa ? htmlVistas : ""; } }
        internal static string Js { get { return RocolaOsTelefonoPedir.Activa ? js : ""; } }

        private const string css = """
.pdbots{display:grid;grid-template-columns:repeat(4,1fr);gap:8px;margin-top:8px}.pdbots button{margin:0;padding:10px 2px;font-size:13px;line-height:1.15;display:flex;flex-direction:column;align-items:center;gap:2px;width:auto}.pdbots button b{font-size:20px;font-weight:400}
.pdbots button.off{opacity:.45}
.pdcv{width:56px;height:56px;border-radius:7px;flex:none;display:block;object-fit:cover;background:radial-gradient(circle,var(--am) 0 18%,#15131f 19% 100%);box-shadow:0 1px 3px rgba(0,0,0,.25)}.pdcv.g{width:76px;height:76px;border-radius:10px;box-shadow:0 8px 22px rgba(0,0,0,.45)}
.pdr,.pdi{display:flex;gap:12px;align-items:center;padding:8px 0;position:relative}.pdi{gap:10px}.t.pdbusca{padding-left:10px;padding-right:10px}
.pdr{background:var(--t1);touch-action:pan-y;transition:transform .18s ease,opacity .18s ease;z-index:1}
.pdr .tx,.pdi .tx{min-width:0;flex:1}.pdr b,.pdi b{display:block;font-size:16px;font-weight:600;line-height:1.25;overflow-wrap:anywhere}
.pdr .pa,.pdi .pa{display:block;font-size:14px;color:var(--mu);line-height:1.3;margin-top:2px;overflow-wrap:anywhere}.pdr .idc{display:inline-block;margin-top:4px}
.pdcont{position:relative;overflow:hidden}.pdcont+.pdcont:before,.pdi+.pdi:before{content:"";position:absolute;left:68px;right:0;top:0;border-top:1px solid var(--bd);z-index:2}
.pdr.va{opacity:0;transform:translateX(-110%)}
.pdcont.arr{z-index:5;overflow:visible}.pdcont.arr .pdr{background:var(--t2);border-radius:10px;box-shadow:0 10px 28px rgba(0,0,0,.45);transform:scale(1.02)}.pdcont.arr:before{display:none}
.pdasa{flex:none;width:44px;height:48px;margin-right:-8px;display:flex;align-items:center;justify-content:center;color:var(--mu);touch-action:none;cursor:grab;-webkit-user-select:none;user-select:none}
.pdacc{display:none;gap:6px;align-items:center;flex:none}.pdacc button{background:var(--t2);color:var(--tx);border:1px solid var(--bd);border-radius:9px;min-width:38px;height:38px;font-size:16px;padding:0 8px;cursor:pointer}
.pdacc .pdq{color:var(--ro);border-color:#7a2a2a;font-size:13px}.pdacc button[disabled]{opacity:.35}
@media (pointer:fine){.pdacc{display:flex}.pdasa{display:none}}
.pdfondo{position:absolute;left:0;right:0;top:0;bottom:0;background:var(--rof);color:var(--ro);display:flex;align-items:center;justify-content:flex-end;padding-right:16px;font-weight:700;z-index:0}
.pdahora{position:relative;overflow:hidden;border-radius:16px;margin:6px 0 16px;padding:16px;color:#fff;background:linear-gradient(160deg,#2a2346,#121019)}
.pdahora .pdbg{position:absolute;left:-40px;top:-40px;width:calc(100% + 80px);height:calc(100% + 80px);object-fit:cover;filter:blur(30px) saturate(1.5) brightness(.8);z-index:0}
.pdahora:after{content:"";position:absolute;left:0;right:0;top:0;bottom:0;background:linear-gradient(180deg,rgba(0,0,0,.18),rgba(0,0,0,.58));z-index:0}
.pdah,.pdpills{position:relative;z-index:1}.pdah{display:flex;gap:14px;align-items:center}.pdah .tx{min-width:0;flex:1}
.pdah b{display:block;font-size:19px;line-height:1.25;overflow-wrap:anywhere}.pdah .pa{display:block;color:rgba(255,255,255,.78);font-size:15px;overflow-wrap:anywhere}.pdah .idc{display:inline-block;margin-top:5px}
.pdya{display:block;font-size:11px;font-weight:800;letter-spacing:.08em;color:rgba(255,255,255,.7);margin-bottom:2px}
.pdpills{display:flex;gap:8px;margin-top:14px}.pdpills button{flex:1;border:0;border-radius:99px;padding:10px 4px;background:rgba(255,255,255,.17);color:#fff;font-size:14px;font-weight:700;cursor:pointer;white-space:nowrap}.pdpills button.off{opacity:.45}
.pdsec{display:flex;justify-content:space-between;align-items:baseline;gap:8px;margin:2px 0}.pdsec h2{font-size:21px;margin:0}
.pdvacia{color:var(--mu);font-size:14px;padding:14px 0;text-align:center}
.pdcaja{display:flex;align-items:center;gap:8px;background:var(--t2);border:1px solid var(--bd);border-radius:99px;padding:0 6px 0 14px;margin:4px 0 6px}.pdcaja svg{flex:none;color:var(--mu)}
.pdcaja input[type=text]{flex:1;min-width:0;border:0;background:none;padding:11px 0;font-size:17px;border-radius:0;outline:none;color:var(--tx)}
.pdcaja button{flex:none;border:0;background:var(--sw);color:var(--t1);width:24px;height:24px;border-radius:50%;font-size:13px;line-height:24px;padding:0;cursor:pointer}
.pdtit{display:flex;justify-content:space-between;align-items:center;font-size:13px;font-weight:800;letter-spacing:.06em;color:var(--mu);margin:14px 0 2px;text-transform:uppercase}.pdtit button{background:none;border:0;color:var(--am);font-weight:700;font-size:15px;cursor:pointer;padding:6px 0;text-transform:none;letter-spacing:0}
.pdrec{display:flex;align-items:center;gap:12px;width:100%;background:none;border:0;border-top:1px solid var(--bd);color:var(--tx);font-size:17px;padding:11px 2px;text-align:left;cursor:pointer}.pdrec:first-of-type{border-top:0}.pdrec svg{flex:none;color:var(--mu)}.pdrec span{overflow-wrap:anywhere}
.pdpon{flex:none;border-radius:99px;border:1px solid var(--am);background:none;color:var(--am);font-weight:700;font-size:14px;padding:6px 11px;cursor:pointer}.pdpon.ok{border-color:var(--ve);color:var(--ve)}.pdpon[disabled]{opacity:.8}
.pdmas{flex:none;width:28px;height:34px;margin:0 -6px 0 -6px;border-radius:99px;border:0;background:none;color:var(--mu);font-size:22px;line-height:1;padding:0 0 6px;cursor:pointer}.pdmas[disabled]{opacity:.4}
.pdsp{display:inline-block;font-size:11px;font-weight:800;border-radius:99px;padding:0 7px;margin-right:4px;background:var(--vef);color:var(--ve);border:1px solid #1f7a4a;vertical-align:1px}
.pdsnack{position:fixed;left:12px;right:12px;bottom:calc(74px + env(safe-area-inset-bottom));max-width:496px;margin:0 auto;background:#10151f;color:#eef1fa;border:1px solid var(--bd);border-radius:12px;padding:10px 12px;display:flex;justify-content:space-between;align-items:center;gap:10px;z-index:40;box-shadow:0 6px 22px rgba(0,0,0,.45)}.pdsnack b{white-space:nowrap;overflow:hidden;text-overflow:ellipsis;display:block}.pdsnack button{background:none;border:0;color:var(--am);font-weight:800;font-size:15px;padding:6px 4px;cursor:pointer;flex:none}
.pdsnack.oculto{display:none}.pdsnack.ok{border-color:#1f7a4a;background:var(--vef);color:var(--ve);justify-content:center}.pdsnack.ok b{text-align:center}
.pdcred{font-size:13px;color:var(--mu);margin:4px 2px}
.pdenc{display:none}body.t2e .pdenc{display:block}body.t2e .pddesl{display:none}
.pdinf{display:flex;flex-wrap:wrap;align-items:center;gap:8px 10px;margin-top:10px}.pdinf.oculto,body.t2e .pdinf{display:none}
.pdinf #pdAniB{display:none;font-weight:600;font-size:14px}.pdinf.on #pdAniB{display:inline-block;background:transparent;border:1px solid var(--ln,rgba(255,255,255,.2));color:inherit}.pdinf span{flex:1 1 100%}
.pdinf button{flex:none;min-height:44px;min-width:44px;border-radius:99px;border:1px solid var(--ln,rgba(255,255,255,.2));background:transparent;color:inherit;font-size:15px;font-weight:700;padding:8px 16px;cursor:pointer}
.pdinf.on button{background:var(--r8b,#5b4bff);border-color:transparent;color:#fff}.pdinf span{font-size:13px;color:var(--mu);line-height:1.3;min-width:0;overflow-wrap:anywhere}
""";

        private const string htmlInicio = """
<div class="t oculto" id="pdBarra"><div class="pq"><span class="pto am"></span>PEDIR MÚSICA <span class="idn">IDEA NUEVA</span></div>
 <div class="pdbots"><button class="btn s" id="pdReg" type="button"><b>⏮</b>Regresar</button><button class="btn s" id="pdSal" type="button"><b>⏭</b>Saltar</button><button class="btn" id="pdPon" type="button"><b>＋</b>Poner una</button><button class="btn s" id="pdCol" type="button"><b>☰</b>La fila</button></div>
 <div class="pdinf oculto" id="pdInf"><button type="button" id="pdInfB" aria-pressed="false">∞ Infinito</button><button type="button" id="pdAniB">Ánimo: Auto</button><span id="pdInfS"></span></div>
 <div class="pq" id="pdEst" style="margin-top:8px"></div></div>
""";

        private const string htmlVistas = """
<div class="t oculto pdbusca" id="vPoner"><button class="atras" data-atras="1" type="button">‹ Volver</button><h2>Poner una canción</h2>
 <div class="pdcaja"><svg width="18" height="18" viewBox="0 0 20 20" aria-hidden="true"><circle cx="8.5" cy="8.5" r="6" fill="none" stroke="currentColor" stroke-width="2.2"/><path d="M13 13l5 5" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"/></svg>
  <input type="text" id="pdQ" maxlength="80" placeholder="Canciones, artistas y discos" autocomplete="off" autocapitalize="off" spellcheck="false" enterkeyhint="search"><button type="button" id="pdBorra" class="oculto" aria-label="Borrar lo escrito">✕</button></div>
 <div class="pdcred" id="pdCred"></div>
 <div id="pdAv" class="pq" style="margin-top:6px"></div><div id="pdRec"></div><div id="pdRes"></div><div id="pdSp"></div>
 <p class="pq" style="margin-top:14px">«Poner» despierta la rocola, crea UN crédito y lo gasta al instante en esa canción (no cuenta como moneda). Si no puede sonar, ese crédito se quita: nada queda regalado.</p></div>
<div class="t oculto" id="vCola"><button class="atras" data-atras="1" type="button">‹ Volver</button>
 <div class="pdahora" id="pdAhora"></div>
 <div class="pdsec"><h2>A continuación</h2><span class="pq" id="pdCuenta"></span></div><div class="pq" id="pdAyuda"></div>
 <div class="pdwrap" id="pdLista" style="margin-top:4px"></div>
 <p class="pq pddesl" style="margin-top:12px">Desliza una canción hacia la izquierda para quitarla (con ratón, el botón «Quitar»). La que suena no se quita: se salta. Una de un cliente que se quita vuelve a la rocola como crédito.</p>
 <p class="pq pdenc" style="margin-top:12px">Quitar canciones lo hace el teléfono del dueño. La que suena no se quita: se salta.</p></div>
<div class="pdsnack oculto" id="pdUndo"><b id="pdUndoT"></b><button id="pdUndoB" type="button">Deshacer</button></div>
<div class="pdsnack ok oculto" id="pdNota"><b id="pdNotaT"></b></div>
""";

        private const string js = """
/* ---- TF (F12) y la 57: pedir la musica desde el telefono, con portadas ---- */
var PD={tim:null,ult:null,n:0,tocando:false,firma:''};
var PDASA='<svg width="20" height="14" viewBox="0 0 20 14" aria-hidden="true"><path d="M2 2h16M2 7h16M2 12h16" stroke="currentColor" stroke-width="2" stroke-linecap="round"/></svg>';
var PDLUPA='<svg width="18" height="18" viewBox="0 0 20 20" aria-hidden="true"><circle cx="8.5" cy="8.5" r="6" fill="none" stroke="currentColor" stroke-width="2"/><path d="M13 13l5 5" stroke="currentColor" stroke-width="2" stroke-linecap="round"/></svg>';
function pdEsc(s){return String(s==null?'':s).replace(/[&<>"']/g,function(c){return {'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]})}
function pdNota(m){var n=$('pdNota');$('pdNotaT').textContent=m;n.className='pdsnack ok';clearTimeout(PD.nt);PD.nt=setTimeout(function(){n.className='pdsnack ok oculto'},3500)}
function pdDice(m){avisa(m)}
function pdMando(ruta,q){return fetch(B+'api/pedir/'+ruta+(q?'?'+q:''),{method:'POST',cache:'no-store'}).then(function(r){if(r.status==401){quitado();return null}
 return r.json().catch(function(){return {}}).then(function(j){j._st=r.status;if(j&&j.nombre!==undefined){E=j;pinta()}return j})},function(){avisa(NOLLEGO);return null}).catch(function(){return null})}
// la portada: la rocola la lee de fondo; si aun no esta («aun no»), se vuelve a pedir un poco despues (las de Spotify se bajan primero)
function pdUrl(pv,g){return B+'api/pedir/portada?id='+encodeURIComponent(pv)+(g?'&g=1':'')}
function pdCv(pv,g,cv){var c='pdcv'+(g?' g':'');if(!pv)return cv?'<img class="'+c+'" alt="" decoding="async" src="'+pdUrlCv(cv)+'" onerror="pdNada(this)">':'<div class="'+c+'"></div>';var u=pdUrl(pv,g);return '<img class="'+c+'" alt="" decoding="async" data-s="'+u+'" src="'+u+'" onerror="pdRe(this)">'}
/* sin archivo de portada (pv vacio) pero en la memoria de la pantalla (cv: la portada que la rocola pinto, p. ej. la de «sin portada»): la de siempre, api/portada */
function pdUrlCv(cv){return B+'api/portada?id='+encodeURIComponent(cv)}
window.pdNada=function(im){var d=document.createElement('div');d.className=im.className;if(im.parentNode)im.parentNode.replaceChild(d,im)};
var PDRE=[500,800,1200,1800,2600,3600,5000,7000];
window.pdRe=function(im){var n=+im.getAttribute('data-n')||0;im.removeAttribute('src');if(n>=PDRE.length)return;im.setAttribute('data-n',n+1);setTimeout(function(){if(im.isConnected!==false)im.src=im.getAttribute('data-s')+'&r='+(n+1)},PDRE[n])};
window.pdSinFondo=function(im){var n=+im.getAttribute('data-n')||0;if(n>=PDRE.length){im.style.display='none';return}im.setAttribute('data-n',n+1);setTimeout(function(){if(im.isConnected!==false)im.src=im.getAttribute('data-s')+'&r='+(n+1)},PDRE[n])};
var PDDE={cliente:'de un cliente',telefono:'desde un teléfono',spotify:'de Spotify',casa:'puesta por la casa',infinito:'∞ del infinito'};
function pdChip(de){return '<span class="idc'+(de=='casa'||de=='infinito'?' c':de=='spotify'?' s':'')+'">'+pdEsc(PDDE[de]||PDDE.cliente)+'</span>'}
// ---- las busquedas recientes (solo en ESTE telefono)
function pdRecLee(){try{var r=JSON.parse(localStorage.getItem('pdRecientes')||'[]');return r instanceof Array?r.slice(0,8):[]}catch(e){return []}}
function pdRecGuarda(q){q=String(q||'').trim();if(q.length<2)return;var r=pdRecLee(),i;for(i=r.length-1;i>=0;i--)if(String(r[i]).toLowerCase()==q.toLowerCase())r.splice(i,1);r.unshift(q);try{localStorage.setItem('pdRecientes',JSON.stringify(r.slice(0,8)))}catch(e){}}
function pdRecPinta(){var r=pdRecLee(),h='',i,c=$('pdRec');if(!c)return;if(!r.length||$('pdQ').value.trim()){c.innerHTML='';return}
 h='<div class="pdtit"><span>Búsquedas recientes</span><button type="button" data-rb="1">Borrar</button></div>';
 for(i=0;i<r.length;i++)h+='<button type="button" class="pdrec" data-q="'+pdEsc(r[i])+'">'+PDLUPA+'<span>'+pdEsc(r[i])+'</span></button>';
 c.innerHTML=h}
function pdBusca(){var q=$('pdQ').value.trim();PD.ult=q;PD.n=0;PD.puestas={};clearTimeout(PD.tim);$('pdBorra').className=$('pdQ').value?'':'oculto';pdRecPinta();
 if(q.length<2){$('pdRes').innerHTML='';$('pdSp').innerHTML='';PD.hl=PD.hs=null;$('pdAv').textContent=q.length?'Escribe al menos dos letras.':'';return}
 PD.tim=setTimeout(function(){pdPide(q)},400)}
/* (la 59) la que ya se puso en esta busqueda se queda con su ✓ */
function pdClave(x,sp){return (sp?'s':'l')+'|'+x.t+'|'+x.a+'|'+(x.d||'')}
function pdFila(x,sp){var k=pdClave(x,sp),ya=PD.puestas&&PD.puestas[k];return '<div class="pdi">'+pdCv(x.pv)+'<div class="tx"><b>'+pdEsc(x.t)+'</b><span class="pa">'+(sp?'<span class="pdsp">Spotify</span>':'')+pdEsc(x.a)+(x.d?' · '+pdEsc(x.d):'')+'</span></div><button class="pdpon'+(ya?' ok':'')+'" data-pid="'+pdEsc(x.id)+'" data-k="'+pdEsc(k)+'"'+(ya?' disabled':'')+' type="button">'+(ya?'Puesta ✓':'Poner')+'</button></div>'}
/* (la 59) las listas solo se escriben otra vez si cambiaron: si es la misma, solo se renuevan los numeros de cada renglon (la rocola olvida los viejos) y los botones se quedan como estan */
function pdLista(caja,firma,h,campo,lista){var c=$(caja);if(PD[campo]!==firma){PD[campo]=firma;c.innerHTML=h;return}
 var bs=c.querySelectorAll('button[data-pid]');for(var i=0;i<bs.length&&i<lista.length;i++){bs[i].setAttribute('data-pid',lista[i].id);var m=bs[i].nextSibling;if(m&&m.getAttribute&&m.getAttribute('data-eid'))m.setAttribute('data-eid',lista[i].id)}}
function pdFirma(l){var r=[],i;for(i=0;i<l.length;i++)r.push([l[i].t,l[i].a,l[i].d||'',l[i].pv||'']);return JSON.stringify(r)}
var PDSP=[300,500,800],PDVECES=10;   /* a los 0,3, 0,5 y 0,8 s, y despues cada 1,5 s (unos 12 s en total) */
function pdOtra(q){PD.tim=setTimeout(function(){pdPide(q)},PD.n<PDSP.length?PDSP[PD.n]:1500);PD.n++}
function pdSinSp(){return '<div class="pdvacia">Spotify no contesta ahora.<br><button type="button" class="pdpon" data-otra="1">Buscar otra vez</button></div>'}
function pdPide(q,otra){if(q!=PD.ult)return;fetch(B+'api/pedir/buscar?q='+encodeURIComponent(q)+(otra?'&otra=1':''),{cache:'no-store'}).then(function(r){if(r.status==401){quitado();return null}return r.json().catch(function(){return {}})}).then(function(j){
 if(!j||q!=PD.ult)return;if(j.error){$('pdAv').textContent=j.error;return}var b=j.busca;if(!b)return;
 var h='',i;for(i=0;i<b.local.length;i++)h+=pdFila(b.local[i],false);
 pdLista('pdRes',pdFirma(b.local)+b.q,h?'<div class="pdtit"><span>En la rocola</span></div>'+h:'<div class="pdvacia">'+(b.q.length>=2?'Nada en la música de la rocola con eso.':'')+'</div>','hl',b.local);
 var sp=b.spotify,hs='',l=[];
 if(sp.estado=='ok'){l=sp.lista;for(i=0;i<l.length;i++)hs+=pdFila(l[i],true);hs=hs?'<div class="pdtit"><span>En Spotify</span></div>'+hs:'<div class="pdvacia">Spotify no tiene canciones con eso.</div>'}
 else if(sp.estado=='buscando'){if(PD.n<PDVECES){hs='<div class="pdvacia">Buscando en Spotify…</div>';pdOtra(q)}else hs=pdSinSp()}
 else if(sp.estado=='no'&&sp.aviso)hs=sp.aviso=='Spotify no contesta ahora.'?pdSinSp():'<div class="pdvacia">'+pdEsc(sp.aviso)+'</div>';
 pdLista('pdSp',sp.estado+'|'+(l.length?pdFirma(l):hs),hs,'hs',l);$('pdAv').textContent=''},
 function(){if(q!=PD.ult)return;var bus=$('pdSp').textContent.indexOf('Buscando')>=0;if(bus&&PD.n<PDVECES){pdOtra(q);return}if(bus){PD.hs=null;$('pdSp').innerHTML=pdSinSp()}avisa(NOLLEGO)})}
function pdPoner(btn){var id=btn.getAttribute('data-pid');btn.disabled=true;var t0=btn.textContent;btn.textContent='…';
 pdMando('poner','id='+encodeURIComponent(id)).then(function(j){
  if(j&&j.resultado&&j.resultado.ok){if(PD.puestas)PD.puestas[btn.getAttribute('data-k')]=1;btn.textContent='Puesta ✓';btn.className='pdpon ok';pdNota('Puesta: «'+j.resultado.t+'»');pdRecGuarda(PD.ult)}
  else{btn.disabled=false;btn.textContent=t0;if(j)pdDice(j.error||'No se pudo poner.')}})}
function pdPintaBarra(){var P=E&&E.pedir;if(!P){$('pdBarra').className='t oculto';return}
 $('pdBarra').className='t';
 var r=$('pdReg'),s=$('pdSal');r.className='btn s'+(P.regresa?'':' off');s.className='btn s'+(P.salta?'':' off');
 $('pdEst').textContent='Créditos en la rocola: '+P.creditos+'. Lo que pongas desde aquí no cuenta como moneda.';
 var cr=$('pdCred');if(cr)cr.textContent='Créditos en la rocola: '+P.creditos+(P.tope?' · hasta '+P.tope+' canciones por minuto':'');
 var u=$('pdUndo');if(P.deshacer.hay){u.className='pdsnack';$('pdUndoT').textContent='Quitada · '+P.deshacer.t;$('pdUndoB').textContent='Deshacer ('+P.deshacer.seg+')'}else u.className='pdsnack oculto';
 pdPintaInf(P);
 if(vista=='Cola')pdPintaCola()}
function pdPintaInf(P){var I=P.inf,d=$('pdInf');if(!d)return;if(!I){d.className='pdinf oculto';return}
 d.className='pdinf'+(I.on?' on':'');var b=$('pdInfB');b.textContent=I.on?'∞ Infinito encendido':'∞ Infinito';b.setAttribute('aria-pressed',I.on?'true':'false');
 $('pdAniB').textContent='Ánimo: '+(I.animo==1?'Tranquilo':I.animo==2?'Movido':'Auto');
 $('pdInfS').textContent=I.on?(I.aviso?I.aviso:I.sigue?'Sigue: '+I.sigue:'Eligiendo la siguiente…'):'Pon tus canciones en la fila y toca ∞: sigue sola con música parecida.'}
function pdInfToca(){var I=E&&E.pedir&&E.pedir.inf;if(!I)return;var b=$('pdInfB');b.disabled=true;
 pdMando('infinito','on='+(I.on?0:1)).then(function(j){b.disabled=false;if(!j)return;if(j.error)pdDice(j.error);else pdNota(I.on?'Infinito apagado':'Infinito encendido')})}
function pdAniToca(){var I=E&&E.pedir&&E.pedir.inf;if(!I)return;var s=I.animo==0?2:I.animo==2?1:0,b=$('pdAniB');b.disabled=true;
 pdMando('infinito','animo='+s).then(function(j){b.disabled=false;if(!j)return;if(j.error)pdDice(j.error);else pdNota(s==2?'Ánimo: más movido':s==1?'Ánimo: más tranquilo':'Ánimo: sigue lo que suena')})}
function pdFino(){return !!(window.matchMedia&&window.matchMedia('(pointer:fine)').matches)}
function pdPintaCola(){var P=E&&E.pedir;if(!P||PD.tocando)return;
 var f=JSON.stringify([P.suena,P.cola,P.mas,P.regresa,P.salta]);if(f===PD.firma)return;PD.firma=f;
 var s=P.suena,a='',h='',i,n=P.cola.length+(P.mas||0);
 a=(s&&s.pv?'<img class="pdbg" alt="" data-s="'+pdUrl(s.pv,1)+'" src="'+pdUrl(s.pv,1)+'" onerror="pdSinFondo(this)">':s&&s.cv?'<img class="pdbg" alt="" src="'+pdUrlCv(s.cv)+'" onerror="this.style.display=\'none\'">':'')
  +'<div class="pdah">'+(s?pdCv(s.pv,1,s.cv):'<div class="pdcv g"></div>')+'<div class="tx"><span class="pdya">'+(s?'SUENA AHORA':'NO SUENA NADA')+'</span>'
  +(s?'<b>'+pdEsc(s.t)+'</b><span class="pa">'+pdEsc(s.a)+'</span>'+pdChip(s.de):'')+'</div></div>'
  +'<div class="pdpills"><button type="button" data-p="reg"'+(P.regresa?'':' class="off"')+'>⏮ Regresar</button><button type="button" data-p="sal"'+(P.salta?'':' class="off"')+'>⏭ Saltar</button><button type="button" data-p="pon">＋ Poner</button></div>';
 $('pdAhora').innerHTML=a;
 for(i=0;i<P.cola.length;i++){var x=P.cola[i];
  h+='<div class="pdcont" data-k="'+x.k+'"><div class="pdfondo">Quitar</div><div class="pdr" data-k="'+x.k+'">'+pdCv(x.pv,0,x.cv)+'<div class="tx"><b>'+pdEsc(x.t)+'</b><span class="pa">'+pdEsc(x.a)+'</span>'+pdChip(x.de)+'</div>'
   +'<div class="pdacc"><button type="button" data-a="sube" aria-label="Subir"'+(i==0?' disabled':'')+'>▲</button><button type="button" data-a="baja" aria-label="Bajar"'+(i==P.cola.length-1?' disabled':'')+'>▼</button><button type="button" class="pdq" data-a="quita">Quitar</button></div>'
   +'<div class="pdasa" role="button" aria-label="Arrastra para cambiar el orden">'+PDASA+'</div></div></div>'}
 if(P.mas>0)h+='<div class="pdvacia">y '+P.mas+' más…</div>';
 if(!P.cola.length)h+='<div class="pdvacia">'+(s?'No hay nada más en la fila.':'La fila está vacía.')+'</div>';
 $('pdLista').innerHTML=h;$('pdCuenta').textContent=n?n+(n==1?' canción':' canciones'):'';
 $('pdAyuda').textContent=P.cola.length>1?(pdFino()?'Toca ▲ ▼ para cambiar el orden.':'Arrastra ≡ para cambiar el orden.'):''}
function pdIdx(k){var P=E&&E.pedir;if(!P)return -1;for(var i=0;i<P.cola.length;i++)if(P.cola[i].k==k)return i;return -1}
function pdQuita(k,fila){if(document.body.classList.contains('t2e'))return;if(fila)fila.className+=' va';pdMando('quitar','k='+k).then(function(j){PD.firma='';if(j&&j.error)pdDice(j.error);pdPintaCola()})}
function pdMueve(k,a){return pdMando('mover','k='+k+'&a='+a).then(function(j){PD.firma='';if(j&&j.error)pdDice(j.error);pdPintaCola()})}
function pdSalta(){var P=E&&E.pedir;if(P&&!P.salta){pdDice(P.motivoSalta);return}pdMando('saltar').then(function(j){if(j&&j.error)pdDice(j.error)})}
function pdRegresa(){var P=E&&E.pedir;if(P&&!P.regresa){pdDice(P.motivoRegresa);return}pdMando('regresar').then(function(j){if(j&&j.error)pdDice(j.error)})}
function pdAbrePoner(){ve('Poner');fetch(B+'api/pedir/buscar?q=',{cache:'no-store'}).catch(function(){});   /* (la 59) la rocola va abriendo la conexion con Spotify */
 setTimeout(function(){$('pdQ').focus()},60)}
// arrastrar de «≡» para cambiar el orden (toque o raton: Pointer Events); cerca de la orilla de arriba o de abajo la pagina se recorre sola
function pdArrastre(L){var d=null;
 function mueve(){var dy=d.y-d.y0+(window.pageYOffset-d.sc),k,j=0,c=d.ys[d.i]+d.h/2+dy;d.c.style.transform='translateY('+dy+'px)';
  for(k=0;k<d.cs.length;k++)if(k!=d.i&&d.ys[k]+d.hs[k]/2<c)j++;
  d.j=j;for(k=0;k<d.cs.length;k++){if(k==d.i)continue;var t=(d.i<j&&k>d.i&&k<=j)?-d.h:(d.i>j&&k>=j&&k<d.i)?d.h:0;d.cs[k].style.transform=t?'translateY('+t+'px)':''}}
 function orilla(){if(!d)return;var m=70,ab=window.innerHeight-m-70,v=0;if(d.y<m)v=-Math.ceil((m-d.y)/5);else if(d.y>ab)v=Math.ceil((d.y-ab)/5);if(v){window.scrollBy(0,v);mueve()}}
 L.addEventListener('pointerdown',function(e){var h=e.target.closest?e.target.closest('.pdasa'):null;if(!h||d||(e.button!==undefined&&e.button>0))return;var c=h.closest('.pdcont');if(!c)return;
  var cs=[].slice.call(L.querySelectorAll('.pdcont[data-k]')),i=cs.indexOf(c),k;if(i<0)return;e.preventDefault();
  d={c:c,cs:cs,i:i,j:i,y0:e.clientY,y:e.clientY,sc:window.pageYOffset,h:c.offsetHeight,ys:[],hs:[],id:e.pointerId};
  for(k=0;k<cs.length;k++){d.ys.push(cs[k].offsetTop);d.hs.push(cs[k].offsetHeight);cs[k].style.transition=k==i?'none':'transform .15s ease'}
  try{h.setPointerCapture(e.pointerId)}catch(x){}
  PD.tocando=true;c.className+=' arr';d.t=setInterval(orilla,40)});
 L.addEventListener('pointermove',function(e){if(!d||e.pointerId!=d.id)return;e.preventDefault();d.y=e.clientY;mueve()});
 function suelta(e,ok){if(!d||(e&&e.pointerId!=d.id))return;clearInterval(d.t);var x=d,k=x.c.getAttribute('data-k'),n;d=null;
  if(ok&&x.j!=x.i){var fin=x.j>x.i?x.ys[x.j]+x.hs[x.j]-x.h-x.ys[x.i]:x.ys[x.j]-x.ys[x.i];x.c.style.transition='transform .12s ease';x.c.style.transform='translateY('+fin+'px)';
   pdMando('mover','k='+k+'&a='+x.j).then(function(j){PD.tocando=false;PD.firma='';if(j&&j.error)pdDice(j.error);pdPintaCola()})}
  else{for(n=0;n<x.cs.length;n++){x.cs[n].style.transform='';x.cs[n].style.transition=''}x.c.className=x.c.className.replace(' arr','');setTimeout(function(){PD.tocando=false;PD.firma='';pdPintaCola()},180)}}
 L.addEventListener('pointerup',function(e){suelta(e,true)});L.addEventListener('pointercancel',function(e){suelta(e,false)})}
function pdLiga(){
 $('pdPon').onclick=pdAbrePoner;
 $('pdCol').onclick=function(){PD.firma='';ve('Cola');pdPintaCola()};
 $('pdSal').onclick=pdSalta;$('pdReg').onclick=pdRegresa;$('pdInfB').onclick=pdInfToca;$('pdAniB').onclick=pdAniToca;
 $('pdAhora').addEventListener('click',function(e){var b=e.target.closest?e.target.closest('[data-p]'):null;if(!b)return;var p=b.getAttribute('data-p');if(p=='reg')pdRegresa();else if(p=='sal')pdSalta();else if(p=='pon')pdAbrePoner()});
 $('pdUndoB').onclick=function(){pdMando('deshacer').then(function(j){if(j&&j.error)pdDice(j.error)})};
 $('pdQ').addEventListener('input',pdBusca);
 $('pdQ').addEventListener('keydown',function(e){if(e.key=='Enter'){var q=$('pdQ').value.trim();if(q.length>=2){clearTimeout(PD.tim);PD.ult=q;PD.n=0;pdPide(q)}$('pdQ').blur()}});
 $('pdBorra').onclick=function(){$('pdQ').value='';pdBusca();$('pdQ').focus()};
 $('pdRec').addEventListener('click',function(e){var b=e.target.closest?e.target.closest('[data-q],[data-rb]'):null;if(!b)return;
  if(b.getAttribute('data-rb')){try{localStorage.removeItem('pdRecientes')}catch(x){}pdRecPinta();return}
  $('pdQ').value=b.getAttribute('data-q');pdBusca()});
 $('pdRes').addEventListener('click',function(e){var b=e.target.closest?e.target.closest('[data-pid]'):null;if(b&&!b.disabled)pdPoner(b)});
 $('pdSp').addEventListener('click',function(e){var o=e.target.closest?e.target.closest('[data-otra]'):null;if(o){var q=$('pdQ').value.trim();PD.ult=q;PD.n=0;PD.hs=null;clearTimeout(PD.tim);$('pdSp').innerHTML='<div class="pdvacia">Buscando en Spotify…</div>';pdPide(q,true);return}
  var b=e.target.closest?e.target.closest('[data-pid]'):null;if(b&&!b.disabled)pdPoner(b)});
 var L=$('pdLista');
 L.addEventListener('click',function(e){var b=e.target.closest?e.target.closest('[data-a]'):null;if(!b||b.disabled)return;var c=b.closest('.pdr'),k=c.getAttribute('data-k'),i=pdIdx(k),a=b.getAttribute('data-a');
  if(a=='quita')pdQuita(k,c);else if(a=='sube'&&i>0)pdMueve(k,i-1);else if(a=='baja')pdMueve(k,i+1)});
 pdArrastre(L);
 // deslizar a la izquierda = quitar (como en una app de musica); solo en las de la fila, no la que suena, y no desde «≡»
 var g=null;
 L.addEventListener('touchstart',function(e){var r=e.target.closest?e.target.closest('.pdr[data-k]'):null;if(!r||e.touches.length!=1||e.target.closest('.pdasa')||document.body.classList.contains('t2e')){g=null;return}g={r:r,x:e.touches[0].clientX,y:e.touches[0].clientY,dx:0,h:false}},{passive:true});
 L.addEventListener('touchmove',function(e){if(!g)return;var dx=e.touches[0].clientX-g.x,dy=e.touches[0].clientY-g.y;
  if(!g.h){if(Math.abs(dy)>14&&Math.abs(dy)>Math.abs(dx)){g=null;return}if(Math.abs(dx)>10&&Math.abs(dx)>Math.abs(dy)){g.h=true;PD.tocando=true}}
  if(g.h){g.dx=Math.min(0,dx);g.r.style.transition='none';g.r.style.transform='translateX('+g.dx+'px)'}},{passive:true});
 function fin(){if(!g)return;var r=g.r,ok=g.h&&g.dx<-Math.max(90,r.offsetWidth*.33);r.style.transition='';
  if(ok){PD.tocando=false;pdQuita(r.getAttribute('data-k'),r)}else{r.style.transform='';if(g.h)setTimeout(function(){PD.tocando=false;PD.firma='';pdPintaCola()},200)}g=null}
 L.addEventListener('touchend',fin);L.addEventListener('touchcancel',function(){if(g){g.r.style.transition='';g.r.style.transform='';if(g.h)PD.tocando=false;g=null}})}
pdLiga();
var veOrig=ve;ve=function(x){veOrig(x);var l=['vPoner','vCola'];for(var i=0;i<l.length;i++)$(l[i]).className='t'+(l[i]=='v'+x?'':' oculto')+(l[i]=='vPoner'?' pdbusca':'');if(x=='Cola'){PD.firma='';if(E)pdPintaCola()}if(x=='Poner')pdRecPinta()};
window.ve=ve;
function pdDiario(){var D=E&&E.ideas&&E.ideas.diario,n=D&&D.noches&&D.noches[0],t=document.querySelector('#idDiarioC table.idt');
 if(!n||!n.desdeTelefono||!t||t.querySelector('.pdtel'))return;var tr=t.rows;for(var i=0;i<tr.length;i++)if(tr[i].cells[0].textContent.indexOf('Monedas puestas')==0){var r=t.insertRow(i+1);r.className='pdtel';r.insertCell(0).textContent='Puestas desde el teléfono (sin moneda)';var c=r.insertCell(1);c.innerHTML='<b>'+(+n.desdeTelefono)+'</b>';return}}
var pintaPd=pinta;pinta=function(){pintaPd();pdPintaBarra();pdDiario();
 var P=E&&E.pedir;if(P){var f=document.querySelector('#vFila>p.pq');if(f)f.textContent='Aquí solo se ve. Para mover, quitar o saltar usa «La fila», en el Inicio.';
  var ps=document.querySelectorAll('#pMas p.pq');for(var i=0;i<ps.length;i++){var t=ps[i].textContent;
   if(t.indexOf('Lo nuevo del teléfono.')==0)ps[i].textContent='Lo nuevo del teléfono. Nada de esto apaga la pantalla ni quita teléfonos. Poner, mover, saltar y quitar canciones está en el Inicio («Poner una» y «La fila»).';
   else if(t.indexOf('Dejar todo como de fábrica')==0)ps[i].textContent='Dejar todo como de fábrica, enlazar o quitar teléfonos, el gestor de archivos entero y pausar se hacen en la rocola.'}}};
""";
    }
}
