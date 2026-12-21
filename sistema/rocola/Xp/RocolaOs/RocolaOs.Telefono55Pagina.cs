// ROCOLA OS (la 55, encargo de claude/55-telefono): LO QUE LA PAGINA DEL TELEFONO PONE PARA F35, B29, T1 y T2. Lo pega RocolaOsTelefonoPagina.Principal() en los mismos
// sitios que las ideas de TB y lo de TF (/*IDEAS-CSS*/, <!--IDEAS-INICIO-->, <!--IDEAS-VISTAS-->, <!--IDEAS-MAS-->, /*IDEAS-JS*/), y cada pieza SOLO con su clave encendida:
// con las cuatro apagadas todas dan texto vacio y la pagina sale IGUAL BYTE A BYTE que la de antes (la prueba --prueba-telefono55 lo compara).
// El JS es ES5 como el de las demas piezas, escapa lo que escribe (textContent) y no usa nada fuera de la propia rocola (la politica de contenido deja solo 'self').
using System.Text;

namespace Rocola
{
    internal static class RocolaOsTelefono55Pagina
    {
        private static bool F35 { get { return RocolaOsAnuncioBar.Activa; } }
        private static bool B29 { get { return RocolaOsAlgoPaso.Activa; } }

        private static bool T12 { get { return RocolaOsTelSeguro.PaginaLoUsa; } }

        internal static string Css { get { return Junta(F35 ? cssF35 : null, B29 ? cssB29 : null, T12 ? cssT12 : null); } }
        // (T1) el aviso suave de arriba (va antes de lo de TB y TF en <!--IDEAS-INICIO-->)
        internal static string HtmlInicio { get { return Junta(T12 ? inicioT12 : null); } }
        internal static string HtmlMas { get { return Junta(T12 ? masT12 : null, F35 ? masF35 : null); } }
        // (B29) lo que va justo debajo de «Ahora suena» (la marca <!--T55-TRAS-AHORA--> de la pagina; vacia con todo apagado)
        internal static string HtmlTrasAhora { get { return Junta(B29 ? ahoraB29 : null); } }
        internal static string Js { get { return Junta(F35 ? jsF35 : null, B29 ? jsB29 : null, T12 ? jsT12 : null); } }

        private static string Junta(params string[] l)
        {
            StringBuilder b = null;
            foreach (string s in l) if (s != null) (b ?? (b = new StringBuilder())).Append(s);
            return b == null ? "" : b.ToString();
        }

        // ================================================================= F35: los anuncios del bar (en «Y mas»)
        private const string cssF35 = """
.anCap{display:flex;align-items:center;justify-content:center;gap:8px;border:2px solid #e9c46a;border-radius:99px;background:#0e101e;color:#faf6ec;font-weight:800;font-size:17px;padding:10px 16px;margin:10px 0 4px;overflow:hidden;white-space:nowrap;text-overflow:ellipsis}
.anCap i{font-style:normal;color:#e9c46a}.anCap span{overflow:hidden;text-overflow:ellipsis}.anCta{font-size:12px;color:var(--mu);text-align:right;margin-top:4px}.anCta.mal{color:var(--ro)}
.anDias{display:grid;grid-template-columns:repeat(7,1fr);gap:6px;margin:8px 0}.anDias button{border:1px solid var(--bd);border-radius:9px;background:var(--t2);color:var(--mu);font-weight:700;font-size:15px;padding:10px 0}
.anDias button.s{background:var(--am);color:var(--amt);border-color:var(--am)}.anHora{display:flex;justify-content:space-between;align-items:center;margin:8px 0}.anHora b{display:inline-block;min-width:60px;text-align:center;font-size:18px}
.anHora .btn{width:auto;margin:0;padding:6px 14px}.anTit{font-size:12px;font-weight:800;letter-spacing:.06em;color:var(--mu)}.anAtras{background:none;border:0;color:var(--am);font-weight:700;font-size:16px;padding:4px 0;cursor:pointer}
""";
        private const string masF35 = """
<div class="t lista" id="anFilaT"><div class="li" id="anFila"><div><b>Anuncios del bar</b><span class="idn">IDEA NUEVA</span><div class="pq">Un aviso tuyo en la pantalla de la rocola: «2×1 en cervezas hasta las 9».</div></div>›</div></div>
<div id="anVista" class="oculto"><button class="anAtras" id="anAtras" type="button">‹ Y más</button><h2>Anuncios del bar</h2>
 <p class="pq">Un aviso tuyo que sale en la pantalla de la rocola, entre los demás avisos y cuando suena música. Nunca sale mientras alguien está eligiendo.</p>
 <div class="t"><div class="sw"><div><b>Anuncio</b><div class="pq" id="anEst"></div></div><button class="int" id="anOn" type="button" aria-label="Anuncio encendido"></button></div></div>
 <div class="t"><div class="anTit">TEXTO</div><input type="text" id="anTx" maxlength="120" placeholder="2x1 en cervezas hasta las 9" autocomplete="off" style="margin-top:8px"><div class="anCta" id="anCta"></div>
  <div class="anCap"><i>♪</i><span id="anPrev"></span></div><div class="pq">Así se ve en la rocola.</div></div>
 <div class="t"><div class="anTit">DÍAS</div><div class="anDias" id="anDias"></div>
  <div class="anHora"><span>Desde las</span><span><button class="btn s" id="anDm" type="button">−</button><b id="anD"></b><button class="btn s" id="anDp" type="button">+</button></span></div>
  <div class="anHora"><span>Hasta las</span><span><button class="btn s" id="anHm" type="button">−</button><b id="anH"></b><button class="btn s" id="anHp" type="button">+</button></span></div>
  <div class="pq" id="anRes"></div></div>
 <button class="btn" id="anGuarda" type="button">Guardar</button><div class="pq" id="anOk"></div>
 <p class="pq">Solo texto: sin fotos ni datos de nadie.</p></div>
""";
        private const string jsF35 = """
/* ---- F35: los anuncios del bar ---- */
var AN={v:null,sucio:false,dl:['L','M','X','J','V','S','D'],dn:['lunes','martes','miércoles','jueves','viernes','sábado','domingo']};
function anLetras(s){var n=0;for(var i=0;i<s.length;i++){var c=s.charCodeAt(i);if(c>=0xDC00&&c<=0xDFFF)continue;if((c>=0x300&&c<=0x36F)||c==0x200D||(c>=0xFE00&&c<=0xFE0F))continue;n++}return n}
function anCorta(s,max){var n=0,o='';for(var i=0;i<s.length;i++){var c=s.charCodeAt(i);var cuenta=!((c>=0xDC00&&c<=0xDFFF)||(c>=0x300&&c<=0x36F)||c==0x200D||(c>=0xFE00&&c<=0xFE0F));if(cuenta){if(n>=max)break;n++}o+=s.charAt(i)}return o}
function anLimpia(s){return String(s||'').replace(/[\u0000-\u001f\u007f-\u009f\u200b-\u200f\u2028-\u202e\u2060-\u206f\ufeff]/g,' ').replace(/\s+/g,' ').replace(/^ /,'')}
function anHora(m){var h=Math.floor(m/60),x=m%60;return (h<10?'0':'')+h+':'+(x<10?'0':'')+x}
function anResumen(v){var l=[],i;for(i=0;i<7;i++)if(v.dias&(1<<i))l.push(AN.dn[i]);var d=l.length==7?'todos los días':!l.length?'ningún día':v.dias==31?'de lunes a viernes':l.length==1?l[0]:l.slice(0,-1).join(', ')+' y '+l[l.length-1];
 d=d.charAt(0).toUpperCase()+d.slice(1);return d+(v.desde==v.hasta?', todo el día.':', de '+anHora(v.desde)+' a '+anHora(v.hasta)+'.')}
function anPintaForm(){var v=AN.v;if(!v)return;sw($('anOn'),v.on);$('anTx').value!==v.texto&&document.activeElement!==$('anTx')&&($('anTx').value=v.texto);
 var t=anLimpia($('anTx').value).replace(/ $/,''),n=anLetras(t);$('anCta').textContent=n+' de '+AN.max+' letras';$('anCta').className='anCta'+(n>AN.max?' mal':'');$('anPrev').textContent=t||'Tu anuncio';
 var h='';for(var i=0;i<7;i++)h+='<button type="button" data-d="'+i+'"'+(v.dias&(1<<i)?' class="s"':'')+'>'+AN.dl[i]+'</button>';$('anDias').innerHTML=h;
 $('anD').textContent=anHora(v.desde);$('anH').textContent=anHora(v.hasta);$('anRes').textContent=anResumen(v);anPintaEstTx()}
/* (ARR55, E2) debajo de «Anuncio» dice lo que muestra el interruptor: si se movio y no se ha guardado, «… · sin guardar» (antes decia lo guardado) */
function anPintaEstTx(){var A=E&&E.anuncio,v=AN.v;if(!A)return;
 $('anEst').textContent=AN.sucio&&v&&v.on!=A.on?(v.on?'Encendido':'Apagado')+' · sin guardar':A.on?(A.sale?'Encendido · sale ahora':'Encendido · '+anResumen(A).replace(/\.$/,'').toLowerCase()):'Apagado'}
function anPintaEst(){var A=E&&E.anuncio;if(!A)return;AN.max=A.max;if(!AN.sucio||!AN.v){AN.v={on:A.on,texto:A.texto,dias:A.dias,desde:A.desde,hasta:A.hasta};anPintaForm()}
 anPintaEstTx()}
function anAbre(){var l=$('pMas').children;for(var i=0;i<l.length;i++)if(l[i].id!='anVista')l[i].setAttribute('data-an',l[i].style.display||'-'),l[i].style.display='none';$('anVista').className='';AN.sucio=false;AN.v=null;anPintaEst();window.scrollTo(0,0)}
function anCierra(){var l=$('pMas').children;for(var i=0;i<l.length;i++){var d=l[i].getAttribute('data-an');if(d!==null){l[i].style.display=d=='-'?'':d;l[i].removeAttribute('data-an')}}$('anVista').className='oculto';AN.sucio=false}
function anCambia(f){if(!AN.v)return;f(AN.v);AN.sucio=true;$('anOk').textContent='';anPintaForm()}
$('anFila').onclick=anAbre;$('anAtras').onclick=anCierra;
$('anOn').onclick=function(){anCambia(function(v){v.on=!v.on})};
$('anTx').oninput=function(){var t=anLimpia(this.value);if(anLetras(t)>AN.max){t=anCorta(t,AN.max);this.value=t}anCambia(function(v){v.texto=t.replace(/ $/,'')})};
$('anDias').onclick=function(e){var d=e.target.getAttribute('data-d');if(d===null)return;anCambia(function(v){v.dias^=(1<<+d)})};
function anPaso(k,p){anCambia(function(v){v[k]=(v[k]+p+1440)%1440})}
$('anDm').onclick=function(){anPaso('desde',-30)};$('anDp').onclick=function(){anPaso('desde',30)};$('anHm').onclick=function(){anPaso('hasta',-30)};$('anHp').onclick=function(){anPaso('hasta',30)};
$('anGuarda').onclick=function(){var v=AN.v;if(!v)return;var b=this;b.disabled=true;
 api('api/t55/anuncio','POST','on='+(v.on?1:0)+'&texto='+encodeURIComponent(v.texto)+'&dias='+v.dias+'&desde='+v.desde+'&hasta='+v.hasta).then(function(j){b.disabled=false;
  if(j&&j.nombre!==undefined){AN.sucio=false;AN.v=null;anPintaEst();$('anOk').textContent='Guardado. '+(E.anuncio.sale?'Ya sale en la rocola.':'Sale en su horario.')}})};
var anIrTab=irTab;irTab=function(t){if(t!='mas')anCierra();anIrTab(t)};window.irTab=irTab;
var anPintaViejo=pinta;pinta=function(){anPintaViejo();anPintaEst()};
""";

        // ================================================================= B29: «Algo pasó» (debajo de «Ahora suena»; maquetas-55/b29-*.png)
        private const string cssB29 = """
.apBoton{display:flex;justify-content:space-between;align-items:center;width:100%;border:1px solid #8a6a2c;border-radius:14px;background:var(--t1);color:var(--am);padding:16px;margin:0 0 12px;cursor:pointer;font:inherit}
.apBoton b{font-size:20px}.apBoton span{color:var(--mu);font-size:14px;font-weight:700}.apVelo{position:fixed;left:0;right:0;top:0;bottom:0;background:rgba(0,0,0,.6);z-index:70;display:flex;align-items:flex-end;justify-content:center}.apVelo.oculto{display:none}
.apHoja{width:100%;max-width:520px;background:var(--t1);border-radius:20px 20px 0 0;border-top:1px solid var(--bd);padding:10px 16px calc(16px + env(safe-area-inset-bottom))}.apAsa{width:44px;height:5px;border-radius:3px;background:var(--bd);margin:0 auto 14px}
.apHoja h3{margin:0 0 4px;font-size:21px}.apOp{display:flex;align-items:center;gap:14px;width:100%;border:1px solid var(--bd);border-radius:12px;background:var(--t2);color:inherit;font:inherit;font-size:19px;font-weight:700;padding:18px 18px;margin:10px 0 0;text-align:left;cursor:pointer}
.apCancela{display:block;width:100%;background:none;border:0;color:var(--am);font:inherit;font-weight:700;font-size:17px;padding:14px 0 4px;cursor:pointer}.apOk{text-align:center}.apOk i{display:inline-flex;width:60px;height:60px;border-radius:50%;border:2px solid #3ccf7e;color:#3ccf7e;font-style:normal;font-size:28px;align-items:center;justify-content:center;margin:6px 0 8px}
.apOk b{display:block;font-size:21px;margin-bottom:6px}.apOk .btn{margin-top:14px}
""";
        private const string ahoraB29 = """
<button class="apBoton" id="apBoton" type="button"><b>⚑ Algo pasó</b><span>Lo apunto para revisarlo</span></button>
<div class="apVelo oculto" id="apVelo"><div class="apHoja" id="apHoja"><div class="apAsa"></div><div id="apElige"><h3>¿Qué pasó?</h3><div class="pq">Elige una; queda apuntado con la hora.</div>
 <button class="apOp" type="button" data-q="moneda">🪙 Se tragó una moneda</button><button class="apOp" type="button" data-q="trabo">⏳ Se trabó</button>
 <button class="apOp" type="button" data-q="sono_mal">🔊 Sonó mal</button><button class="apOp" type="button" data-q="otra">💬 Otra cosa</button>
 <button class="apCancela" id="apCancela" type="button">Cancelar</button></div>
 <div class="apOk oculto" id="apOk"><i>✓</i><b>Apuntado</b><div class="pq" id="apOkTx"></div><button class="btn" id="apListo" type="button">Listo</button></div></div></div>
""";
        private const string jsB29 = """
(function(){var v=$('apVelo');if(!v)return;
function cierra(){v.className='apVelo oculto'}
function abre(){$('apElige').className='';$('apOk').className='apOk oculto';v.className='apVelo'}
$('apBoton').onclick=abre;$('apCancela').onclick=cierra;$('apListo').onclick=cierra;v.onclick=function(e){if(e.target===v)cierra()};
var ops=v.querySelectorAll('.apOp');for(var i=0;i<ops.length;i++)ops[i].onclick=function(){var q=this.getAttribute('data-q');var bs=v.querySelectorAll('.apOp');for(var k=0;k<bs.length;k++)bs[k].disabled=true;
 api('api/t55/algo-paso','POST','que='+encodeURIComponent(q)).then(function(j){for(var k=0;k<bs.length;k++)bs[k].disabled=false;if(!j||!j.apuntado)return;
  $('apOkTx').textContent='Guardado a las '+j.apuntado+' con lo que pasó en esos minutos. Sale en la bitácora que sacas con el teléfono o la USB.';$('apElige').className='oculto';$('apOk').className='apOk'},function(){for(var k=0;k<bs.length;k++)bs[k].disabled=false})}})();
""";

        // ================================================================= T1 y T2: el aviso de «vuelve a enlazar», el telefono de encargado y «Agregar telefono de encargado»
        // (la pagina es la MISMA para todos: lo de cada telefono llega en su estado, "t55tel"; la rocola comprueba cada orden, esto solo esconde)
        private const string cssT12 = """
.t1Aviso{border:1px solid #8a6a2c;border-radius:14px;background:rgba(233,196,106,.10);color:var(--am);padding:12px 14px;margin:0 0 12px;font-size:15px}.t1Aviso b{display:block;font-size:17px;margin-bottom:4px}
.barra .t2chip{margin-left:8px;margin-right:auto;border:1px solid #8a6a2c;border-radius:99px;color:var(--am);font-size:12px;font-weight:800;padding:2px 8px}
body.t2e .pdq,body.t2e .pdfondo,body.t2e #tSp,body.t2e #pInicio>.t:not([id]),body.t2e #idPerfiles,body.t2e #idPantFila,body.t2e #mas,body.t2e #nav,body.t2e #pAj,body.t2e #pMas,body.t2e #anVista,body.t2e .pdmas,body.t2e #pdUndo{display:none!important}
.t2gris #t2Nom,.t2gris #t2Pide{opacity:.45}.t2gris #t2No{color:var(--mu)}
#t2Cv{display:block;margin:12px auto 6px;background:#fff;border-radius:8px;width:232px;height:232px;image-rendering:pixelated}#t2Qr .pq{text-align:center}
""";
        private const string inicioT12 = """
<div class="t1Aviso oculto" id="t1Aviso"><b>Vuelve a enlazar este teléfono</b>para que su llave ya no viaje por el WiFi (Ctrl+F3 → Teléfono).<div class="pq">Se enlaza de nuevo con el mismo nombre; no pierdes nada.</div></div>
""";
        private const string masT12 = """
<div class="t oculto" id="t2Card"><div class="pq">TELÉFONOS DE ENCARGADO</div><p class="pq">Pone canciones y mueve la fila; no ve el volumen, el modo noche, los ajustes ni «Y más». Se quita solo desde la rocola (Ctrl+F3 → Teléfono).</p>
 <input id="t2Nom" maxlength="24" placeholder="Su nombre (ej. Celular de Ana)" autocomplete="off" style="width:100%;box-sizing:border-box;font:inherit;font-size:17px;padding:12px;border-radius:10px;border:1px solid var(--bd);background:var(--t2);color:inherit">
 <button class="btn" id="t2Pide" type="button" style="margin-top:10px">Agregar teléfono de encargado</button><div class="pq oculto" id="t2No">Primero vuelve a enlazar este teléfono (Ctrl+F3 → Teléfono); después ya puedes agregar encargados desde aquí.</div><div class="pq" id="t2Mal"></div>
 <div class="oculto" id="t2Qr"><canvas id="t2Cv" width="232" height="232"></canvas><div class="pq" id="t2Tx"></div></div></div>
""";
        private const string jsT12 = """
/* ---- T1 y T2: el tipo de este telefono, el aviso y el QR del encargado ---- */
var T2={tim:0,hasta:0};
function t2Aplica(){var t=E&&E.t55tel,enc=!!(t&&t.rol=='encargado');document.body.classList.toggle('t2e',enc);
 var c=$('t2chip');if(enc&&!c){c=document.createElement('span');c.id='t2chip';c.className='t2chip';c.textContent='Encargado';var q=$('quien');q.parentNode.insertBefore(c,q.nextSibling)}if(c)c.style.display=enc?'':'none';
 $('t1Aviso').className='t1Aviso'+(t&&t.avisoEnlazar?'':' oculto');
 /* (ARR55, E3) con la llave segura encendida, un telefono enlazado a la forma vieja no puede agregar (la rocola le contesta 409): la tarjeta lo dice antes, en gris */
 var no=!!(t&&t.agrega&&t.agregaSeguro===false);$('t2Card').className='t'+(t&&t.agrega?'':' oculto')+(no?' t2gris':'');$('t2No').className='pq'+(no?'':' oculto');
 if(no!=!!T2.gris){T2.gris=no;$('t2Nom').disabled=no;$('t2Pide').disabled=no}}
function t2Bits(q){var h=q.d,b=[],i;for(i=0;i<h.length;i+=2)b.push(parseInt(h.substr(i,2),16));
 if(q.cifrado){if(!window.T55H)return null;for(i=0;i*32<b.length;i++){var f=T55hmac(T55H,T55bytes('qr\n'+q.num+'\n'+i));for(var j=0;j<32&&i*32+j<b.length;j++)b[i*32+j]^=f[j]}}return b}
function t2Dibuja(q){var b=t2Bits(q),cv=$('t2Cv'),x=cv.getContext('2d'),n=q.n,m=n+8,p=cv.width/m;x.fillStyle='#fff';x.fillRect(0,0,cv.width,cv.height);if(!b)return;x.fillStyle='#000';
 for(var y=0,k=0;y<n;y++)for(var z=0;z<n;z++,k++)if(b[k>>3]&(0x80>>(k&7)))x.fillRect(Math.floor((z+4)*p),Math.floor((y+4)*p),Math.ceil(p),Math.ceil(p))}
function t2Cuenta(){var r=Math.max(0,Math.round((T2.hasta-Date.now())/1000));if(r<=0){clearInterval(T2.tim);$('t2Qr').className='oculto';$('t2Tx').textContent='';$('t2Mal').textContent='El QR caducó. Pide otro si hace falta.';return}
 $('t2Tx').textContent='Que «'+T2.nom+'» lo escanee con la cámara de su teléfono. Sirve una vez y caduca en '+Math.floor(r/60)+':'+(r%60<10?'0':'')+(r%60)+'.'}
$('t2Pide').onclick=function(){if(T2.gris)return;var b=this,n=$('t2Nom').value.replace(/^\s+|\s+$/g,'');$('t2Mal').textContent='';if(!n){$('t2Mal').textContent='Escribe el nombre del encargado.';return}b.disabled=true;
 api('api/t55/encargado','POST','nombre='+encodeURIComponent(n)).then(function(j){b.disabled=false;if(!j||!j.qr){if(j&&j.error)$('t2Mal').textContent=j.error;return}
  T2.nom=j.qr.nombre;T2.hasta=Date.now()+j.qr.seg*1000;t2Dibuja(j.qr);$('t2Qr').className='';clearInterval(T2.tim);T2.tim=setInterval(t2Cuenta,1000);t2Cuenta()})};
var t2PintaViejo=pinta;pinta=function(){t2PintaViejo();t2Aplica()};
""";
    }
}
