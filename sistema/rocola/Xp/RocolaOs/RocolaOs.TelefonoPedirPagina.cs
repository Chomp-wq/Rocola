// ROCOLA OS (la 55, encargo TF): LO QUE LA PAGINA DEL TELEFONO PONE PARA PEDIR LA MUSICA (F12). Lo arma RocolaOsTelefonoPagina.Principal() en los mismos cuatro sitios de las ideas de TB
// (/*IDEAS-CSS*/, <!--IDEAS-INICIO-->, <!--IDEAS-VISTAS-->, /*IDEAS-JS*/), pero SOLO con la clave telefono_pedir=1: apagada, las cuatro propiedades dan texto vacio y la pagina sale igual que antes.
//   Inicio:  una tarjeta «PEDIR MUSICA» con Regresar, Saltar, Poner una cancion y La fila.
//   Vistas:  «Poner una cancion» (el buscador de la rocola y, si hay, Spotify: «Poner» crea un credito y lo gasta al instante) y «La fila» (subir, bajar, deslizar a la izquierda para quitar;
//            con raton, un boton «Quitar»; la que suena no se quita) y el aviso «Quitada · Deshacer» de 5 s.
// El JS es ES5 como el de las demas piezas, escapa todo lo que escribe y no usa nada fuera de la propia rocola (la politica de contenido deja solo 'self').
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
.pdr{display:flex;gap:10px;align-items:center;padding:8px 0;border-top:1px solid var(--bd);position:relative;background:var(--t1);touch-action:pan-y;transition:transform .18s ease,opacity .18s ease}.pdr:first-child{border-top:0}
.pdr .tx{min-width:0;flex:1}.pdr b,.pdr .pq{display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.pdr.suena{border-left:3px solid var(--am);padding-left:8px}.pdr.va{opacity:0;transform:translateX(-110%)}
.pdacc{display:flex;gap:6px;align-items:center;flex:none}.pdacc button{background:var(--t2);color:var(--tx);border:1px solid var(--bd);border-radius:9px;min-width:38px;height:38px;font-size:16px;padding:0 8px;cursor:pointer}
.pdacc .pdq{display:none;color:var(--ro);border-color:#7a2a2a;font-size:13px}@media (pointer:fine){.pdacc .pdq{display:inline-block}}
.pdcont{position:relative;overflow:hidden}.pdcont .pdr{z-index:1}.pdacc button[disabled]{opacity:.35}
.pdfondo{position:absolute;left:0;right:0;top:0;bottom:0;background:var(--rof);color:var(--ro);display:flex;align-items:center;justify-content:flex-end;padding-right:16px;font-weight:700;z-index:0}
.pdsnack{position:fixed;left:12px;right:12px;bottom:calc(74px + env(safe-area-inset-bottom));max-width:496px;margin:0 auto;background:#10151f;color:#eef1fa;border:1px solid var(--bd);border-radius:12px;padding:10px 12px;display:flex;justify-content:space-between;align-items:center;gap:10px;z-index:40;box-shadow:0 6px 22px rgba(0,0,0,.45)}.pdsnack b{white-space:nowrap;overflow:hidden;text-overflow:ellipsis;display:block}.pdsnack button{background:none;border:0;color:var(--am);font-weight:800;font-size:15px;padding:6px 4px;cursor:pointer;flex:none}
.pdsnack.oculto{display:none}.pdsnack.ok{border-color:#1f7a4a;background:var(--vef);color:var(--ve);justify-content:center}.pdsnack.ok b{text-align:center}
.pdbusca .idr button{flex:none}.pdcred{font-size:13px;color:var(--mu);margin:6px 0}
""";

        private const string htmlInicio = """
<div class="t oculto" id="pdBarra"><div class="pq"><span class="pto am"></span>PEDIR MÚSICA <span class="idn">IDEA NUEVA</span></div>
 <div class="pdbots"><button class="btn s" id="pdReg" type="button"><b>⏮</b>Regresar</button><button class="btn s" id="pdSal" type="button"><b>⏭</b>Saltar</button><button class="btn" id="pdPon" type="button"><b>＋</b>Poner una</button><button class="btn s" id="pdCol" type="button"><b>☰</b>La fila</button></div>
 <div class="pq" id="pdEst" style="margin-top:8px"></div></div>
""";

        private const string htmlVistas = """
<div class="t oculto pdbusca" id="vPoner"><button class="atras" data-atras="1" type="button">‹ Volver</button><h2>Poner una canción</h2><div class="pdcred" id="pdCred"></div>
 <input type="text" id="pdQ" maxlength="80" placeholder="Canción o artista" autocomplete="off" autocapitalize="off" spellcheck="false">
 <div id="pdAv" class="pq" style="margin-top:8px"></div><div id="pdRes"></div><div id="pdSp"></div>
 <p class="pq">«Poner» despierta la rocola, crea UN crédito y lo gasta al instante en esa canción (no cuenta como moneda). Si no puede sonar, ese crédito se quita: nada queda regalado.</p></div>
<div class="t oculto" id="vCola"><button class="atras" data-atras="1" type="button">‹ Volver</button><h2>La fila</h2><div class="pq" id="pdAyuda"></div><div class="pdwrap" id="pdLista" style="margin-top:6px"></div>
 <p class="pq">Desliza una canción hacia la izquierda para quitarla (con ratón, el botón «Quitar»). La que suena no se quita: se salta. Una de un cliente que se quita vuelve a la rocola como crédito.</p></div>
<div class="pdsnack oculto" id="pdUndo"><b id="pdUndoT"></b><button id="pdUndoB" type="button">Deshacer</button></div>
<div class="pdsnack ok oculto" id="pdNota"><b id="pdNotaT"></b></div>
""";

        private const string js = """
/* ---- TF (F12): pedir la musica desde el telefono ---- */
var PD={tim:null,ult:null,n:0,tocando:false,firma:'',mover:{}};
function pdEsc(s){return String(s==null?'':s).replace(/[&<>"']/g,function(c){return {'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]})}
function pdNota(m){var n=$('pdNota');$('pdNotaT').textContent=m;n.className='pdsnack ok';clearTimeout(PD.nt);PD.nt=setTimeout(function(){n.className='pdsnack ok oculto'},3500)}
function pdDice(m){var a=$('aviso');if(!a)return;a.style.display='block';a.textContent=m;clearTimeout(PD.dt);PD.dt=setTimeout(function(){a.style.display='none'},5000)}
function pdMando(ruta,q){return fetch(B+'api/pedir/'+ruta+(q?'?'+q:''),{method:'POST',cache:'no-store'}).then(function(r){if(r.status==401){quitado();return null}
 return r.json().catch(function(){return {}}).then(function(j){j._st=r.status;if(j&&j.nombre!==undefined){E=j;pinta()}return j})}).catch(function(){return null})}
function pdCv(cv){return cv?'<img class="idp" alt="" src="'+B+'api/portada?id='+encodeURIComponent(cv)+'">':'<div class="idp"></div>'}
var PDDE={cliente:'de un cliente',telefono:'desde un teléfono',spotify:'de Spotify',casa:'puesta por la casa'};
function pdChip(de){return '<span class="idc'+(de=='casa'?' c':de=='spotify'?' s':'')+'">'+pdEsc(PDDE[de]||PDDE.cliente)+'</span>'}
function pdBusca(){var q=$('pdQ').value.trim();PD.ult=q;PD.n=0;clearTimeout(PD.tim);
 if(q.length<2){$('pdRes').innerHTML='';$('pdSp').innerHTML='';$('pdAv').textContent=q.length?'Escribe al menos dos letras.':'';return}
 PD.tim=setTimeout(function(){pdPide(q)},400)}
function pdPide(q){if(q!=PD.ult)return;fetch(B+'api/pedir/buscar?q='+encodeURIComponent(q),{cache:'no-store'}).then(function(r){if(r.status==401){quitado();return null}return r.json().catch(function(){return {}})}).then(function(j){
 if(!j||q!=PD.ult)return;if(j.error){$('pdAv').textContent=j.error;return}var b=j.busca;if(!b)return;
 var h='',i;for(i=0;i<b.local.length;i++){var x=b.local[i];h+='<div class="idr"><div class="tx"><b>'+pdEsc(x.t)+'</b><span class="pq">'+pdEsc(x.a)+(x.d?' · '+pdEsc(x.d):'')+'</span></div><button class="btn g" data-pid="'+pdEsc(x.id)+'" type="button">Poner</button></div>'}
 $('pdRes').innerHTML=h||'<div class="pq" style="margin:8px 0">'+(b.q.length>=2?'Nada en la música de la rocola con eso.':'')+'</div>';
 var sp=b.spotify,hs='';
 if(sp.estado=='ok'){hs='<div class="pq" style="margin-top:10px">EN SPOTIFY</div>';for(i=0;i<sp.lista.length;i++){var y=sp.lista[i];hs+='<div class="idr"><div class="tx"><b>'+pdEsc(y.t)+'</b><span class="pq">'+pdEsc(y.a)+(y.d?' · '+pdEsc(y.d):'')+'</span><span class="idc s">Spotify</span></div><button class="btn g" data-pid="'+pdEsc(y.id)+'" type="button">Poner</button></div>'}
  if(!sp.lista.length)hs='<div class="pq" style="margin-top:10px">Spotify no tiene canciones con eso.</div>'}
 else if(sp.estado=='buscando'){hs='<div class="pq" style="margin-top:10px">Buscando en Spotify…</div>';if(PD.n++<8)PD.tim=setTimeout(function(){pdPide(q)},1500)}
 else if(sp.estado=='no'&&sp.aviso)hs='<div class="pq" style="margin-top:10px">'+pdEsc(sp.aviso)+'</div>';
 $('pdSp').innerHTML=hs;$('pdAv').textContent=''})}
function pdPoner(btn){var id=btn.getAttribute('data-pid');btn.disabled=true;var t0=btn.textContent;btn.textContent='…';
 pdMando('poner','id='+encodeURIComponent(id)).then(function(j){
  if(j&&j.resultado&&j.resultado.ok){btn.textContent='Puesta ✓';pdNota('Puesta: «'+j.resultado.t+'»')}
  else{btn.disabled=false;btn.textContent=t0;pdDice((j&&j.error)||'No se pudo poner.')}})}
function pdPintaBarra(){var P=E&&E.pedir;if(!P){$('pdBarra').className='t oculto';return}
 $('pdBarra').className='t';
 var r=$('pdReg'),s=$('pdSal');r.className='btn s'+(P.regresa?'':' off');s.className='btn s'+(P.salta?'':' off');
 $('pdEst').textContent='Créditos en la rocola: '+P.creditos+'. Lo que pongas desde aquí no cuenta como moneda.';
 var cr=$('pdCred');if(cr)cr.textContent='Créditos en la rocola: '+P.creditos+' · hasta '+P.tope+' canciones por minuto';
 var u=$('pdUndo');if(P.deshacer.hay){u.className='pdsnack';$('pdUndoT').textContent='Quitada · '+P.deshacer.t;$('pdUndoB').textContent='Deshacer ('+P.deshacer.seg+')'}else u.className='pdsnack oculto';
 if(vista=='Cola')pdPintaCola()}
function pdPintaCola(){var P=E&&E.pedir;if(!P||PD.tocando)return;
 var f=JSON.stringify([P.suena,P.cola,P.mas]);if(f===PD.firma)return;PD.firma=f;
 var h='',i,s=P.suena;
 h+=s?'<div class="pdr suena"><div>'+pdCv(s.cv)+'</div><div class="tx"><b>'+pdEsc(s.t)+'</b><span class="pq">'+pdEsc(s.a)+' · suena ahora</span>'+pdChip(s.de)+'</div></div>':'<div class="pq" style="margin:6px 0">No suena nada.</div>';
 for(i=0;i<P.cola.length;i++){var x=P.cola[i];
  h+='<div class="pdcont" data-k="'+x.k+'"><div class="pdfondo">Quitar</div><div class="pdr" data-k="'+x.k+'"><div>'+pdCv(x.cv)+'</div><div class="tx"><b>'+(i+1)+'. '+pdEsc(x.t)+'</b><span class="pq">'+pdEsc(x.a)+'</span>'+pdChip(x.de)+'</div>'
   +'<div class="pdacc"><button type="button" data-a="sube" aria-label="Subir"'+(i==0?' disabled':'')+'>▲</button><button type="button" data-a="baja" aria-label="Bajar"'+(i==P.cola.length-1?' disabled':'')+'>▼</button><button type="button" class="pdq" data-a="quita">Quitar</button></div></div></div>'}
 if(P.mas>0)h+='<div class="pq">y '+P.mas+' más…</div>';
 if(!P.cola.length&&s)h+='<div class="pq" style="margin:6px 0">No hay nada más en la fila.</div>';
 $('pdLista').innerHTML=h;$('pdAyuda').textContent=P.cola.length?'Toca ▲ ▼ para cambiar el orden.':''}
function pdIdx(k){var P=E&&E.pedir;if(!P)return -1;for(var i=0;i<P.cola.length;i++)if(P.cola[i].k==k)return i;return -1}
function pdQuita(k,fila){if(document.body.classList.contains('t2e'))return;if(fila)fila.className+=' va';pdMando('quitar','k='+k).then(function(j){PD.firma='';if(j&&j.error)pdDice(j.error);pdPintaCola()})}
function pdLiga(){
 $('pdPon').onclick=function(){ve('Poner');setTimeout(function(){$('pdQ').focus()},60)};
 $('pdCol').onclick=function(){PD.firma='';ve('Cola');pdPintaCola()};
 $('pdSal').onclick=function(){var P=E&&E.pedir;if(P&&!P.salta){pdDice(P.motivoSalta);return}pdMando('saltar').then(function(j){if(j&&j.error)pdDice(j.error)})};
 $('pdReg').onclick=function(){var P=E&&E.pedir;if(P&&!P.regresa){pdDice(P.motivoRegresa);return}pdMando('regresar').then(function(j){if(j&&j.error)pdDice(j.error)})};
 $('pdUndoB').onclick=function(){pdMando('deshacer').then(function(j){if(j&&j.error)pdDice(j.error)})};
 $('pdQ').addEventListener('input',pdBusca);
 $('pdRes').addEventListener('click',function(e){var b=e.target.closest?e.target.closest('[data-pid]'):null;if(b&&!b.disabled)pdPoner(b)});
 $('pdSp').addEventListener('click',function(e){var b=e.target.closest?e.target.closest('[data-pid]'):null;if(b&&!b.disabled)pdPoner(b)});
 var L=$('pdLista');
 L.addEventListener('click',function(e){var b=e.target.closest?e.target.closest('[data-a]'):null;if(!b||b.disabled)return;var c=b.closest('.pdr'),k=c.getAttribute('data-k'),i=pdIdx(k),a=b.getAttribute('data-a');
  if(a=='quita')pdQuita(k,c);else if(a=='sube'&&i>0)pdMando('mover','k='+k+'&a='+(i-1)).then(function(j){PD.firma='';if(j&&j.error)pdDice(j.error);pdPintaCola()});
  else if(a=='baja')pdMando('mover','k='+k+'&a='+(i+1)).then(function(j){PD.firma='';if(j&&j.error)pdDice(j.error);pdPintaCola()})});
 // deslizar a la izquierda = quitar (como en una app de musica); solo en las de la fila, no la que suena
 var g=null;
 L.addEventListener('touchstart',function(e){var r=e.target.closest?e.target.closest('.pdr[data-k]'):null;if(!r||e.touches.length!=1){g=null;return}g={r:r,x:e.touches[0].clientX,y:e.touches[0].clientY,dx:0,h:false}},{passive:true});
 L.addEventListener('touchmove',function(e){if(!g)return;var dx=e.touches[0].clientX-g.x,dy=e.touches[0].clientY-g.y;
  if(!g.h){if(Math.abs(dy)>14&&Math.abs(dy)>Math.abs(dx)){g=null;return}if(Math.abs(dx)>10&&Math.abs(dx)>Math.abs(dy)){g.h=true;PD.tocando=true}}
  if(g.h){g.dx=Math.min(0,dx);g.r.style.transition='none';g.r.style.transform='translateX('+g.dx+'px)'}},{passive:true});
 function fin(){if(!g)return;var r=g.r,ok=g.h&&g.dx<-Math.max(90,r.offsetWidth*.33);r.style.transition='';
  if(ok){PD.tocando=false;pdQuita(r.getAttribute('data-k'),r)}else{r.style.transform='';setTimeout(function(){PD.tocando=false;PD.firma='';pdPintaCola()},200)}g=null}
 L.addEventListener('touchend',fin);L.addEventListener('touchcancel',function(){if(g){g.r.style.transition='';g.r.style.transform='';g=null}PD.tocando=false})}
pdLiga();
var veOrig=ve;ve=function(x){veOrig(x);var l=['vPoner','vCola'];for(var i=0;i<l.length;i++)$(l[i]).className='t'+(l[i]=='v'+x?'':' oculto')+(l[i]=='vPoner'?' pdbusca':'');if(x=='Cola'){PD.firma='';if(E)pdPintaCola()}};
window.ve=ve;
function pdDiario(){var D=E&&E.ideas&&E.ideas.diario,n=D&&D.noches&&D.noches[0],t=document.querySelector('#idDiarioC table.idt');
 if(!n||!n.desdeTelefono||!t||t.querySelector('.pdtel'))return;var tr=t.rows;for(var i=0;i<tr.length;i++)if(tr[i].cells[0].textContent.indexOf('Monedas puestas')==0){var r=t.insertRow(i+1);r.className='pdtel';r.insertCell(0).textContent='Puestas desde el teléfono (sin moneda)';var c=r.insertCell(1);c.innerHTML='<b>'+(+n.desdeTelefono)+'</b>';return}}
var pintaPd=pinta;pinta=function(){pintaPd();pdPintaBarra();pdDiario();
 var P=E&&E.pedir;if(P){var f=document.querySelector('#vFila>p.pq');if(f)f.textContent='Aquí solo se ve. Para mover, quitar o saltar usa «Pedir música», arriba en el Inicio.';
  var ps=document.querySelectorAll('#pMas p.pq');for(var i=0;i<ps.length;i++){var t=ps[i].textContent;
   if(t.indexOf('Nada de esto pone créditos')==0)ps[i].textContent='Lo nuevo del teléfono. Nada de esto apaga la pantalla ni quita teléfonos. Poner, mover, saltar y quitar canciones está en «Pedir música», en el Inicio.';
   else if(t.indexOf('Dejar todo como de fábrica')==0)ps[i].textContent='Dejar todo como de fábrica, enlazar o quitar teléfonos, el gestor de archivos entero y pausar se hacen en la rocola.'}}};
""";
    }
}
