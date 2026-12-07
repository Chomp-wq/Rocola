// ROCOLA OS (sistema-49, encargo TE, 4-12-2026): LA PAGINA DEL TELEFONO, su manifiesto y su icono. Todo va EMBEBIDO en el programa (nada se baja de internet ni hay archivos
// aparte), en espanol, ligero (una sola pagina de HTML con su estilo y su codigo; sin bibliotecas), en claro y en oscuro (sigue al telefono). La parece a las pantallas de
// la maqueta OBRA_49/maquetas/telefono/index.html: «Ahora suena», «Musica desde la app de Spotify», «Volumen», «Modo noche» y «Mas funciones» (sacar la bitacora, sacar el
// diagnostico, reabrir la rocola y el sistema nuevo). Tambien la pagina de enlazar (la del QR) y la ayuda para ponerla como icono en la pantalla de inicio.
// El icono se pinta una vez con SkiaSharp (una pastilla ambar con un disco); el manifiesto lo lleva con display=standalone y start_url «./» (la direccion con la llave).
// Sin service worker ni HTTPS: con http:// el icono es un ATAJO (en Android quiza se abra con la barra de Chrome; la maqueta lo explica).
using System;
using System.Collections.Generic;
using System.Text;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsTelefonoPagina
    {
        // ---------------------------------------------------------------- el manifiesto y el icono
        internal const string Manifiesto = """
{"name":"Rocola","short_name":"Rocola","start_url":"./","scope":"./","display":"standalone","orientation":"portrait","background_color":"#0f1626","theme_color":"#0f1626","lang":"es",
"icons":[{"src":"icono-192.png","sizes":"192x192","type":"image/png","purpose":"any"},{"src":"icono-512.png","sizes":"512x512","type":"image/png","purpose":"any"}]}
""";
        private static readonly Dictionary<int, byte[]> iconos = new Dictionary<int, byte[]>();
        internal static byte[] Icono(int lado)
        {
            lock (iconos)
            {
                byte[] r;
                if (iconos.TryGetValue(lado, out r)) return r;
                try
                {
                    using (SKBitmap bm = new SKBitmap(lado, lado))
                    using (SKCanvas c = new SKCanvas(bm))
                    {
                        float u = lado / 100f;
                        c.Clear(new SKColor(15, 22, 38));
                        using (SKPaint p = new SKPaint { IsAntialias = true })
                        {
                            // la pastilla ambar de fondo, un disco negro con surcos y su etiqueta
                            p.Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(lado, lado), new[] { new SKColor(255, 196, 107), new SKColor(224, 86, 43) }, null, SKShaderTileMode.Clamp);
                            c.DrawRoundRect(new SKRoundRect(new SKRect(6 * u, 6 * u, 94 * u, 94 * u), 22 * u), p);
                            p.Shader = null;
                            p.Color = new SKColor(24, 22, 36); c.DrawCircle(50 * u, 50 * u, 33 * u, p);
                            p.Style = SKPaintStyle.Stroke; p.StrokeWidth = 1.2f * u; p.Color = new SKColor(70, 66, 90);
                            c.DrawCircle(50 * u, 50 * u, 28 * u, p); c.DrawCircle(50 * u, 50 * u, 23 * u, p); c.DrawCircle(50 * u, 50 * u, 18 * u, p);
                            p.Style = SKPaintStyle.Fill; p.Color = new SKColor(255, 196, 107); c.DrawCircle(50 * u, 50 * u, 11 * u, p);
                            p.Color = new SKColor(24, 22, 36); c.DrawCircle(50 * u, 50 * u, 2.6f * u, p);
                        }
                        using (SKImage im = SKImage.FromBitmap(bm))
                        using (SKData d = im.Encode(SKEncodedImageFormat.Png, 100)) r = d.ToArray();
                    }
                }
                catch { r = new byte[0]; }
                iconos[lado] = r;
                return r;
            }
        }

        private const string Cabeza = """
<!doctype html>
<html lang="es"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">
<meta name="apple-mobile-web-app-capable" content="yes"><meta name="mobile-web-app-capable" content="yes">
<meta name="apple-mobile-web-app-status-bar-style" content="black-translucent"><meta name="apple-mobile-web-app-title" content="Rocola">
<meta name="theme-color" content="#0f1626"><meta name="referrer" content="no-referrer"><meta name="robots" content="noindex">
<title>Rocola</title>
<style>
:root{--fo:#0f1626;--t1:#18213a;--t2:#232f50;--bd:#2c3a63;--tx:#eef1fa;--mu:#9ba6c4;--am:#ffc46b;--amt:#1d1400;--ve:#3ddc84;--vef:#0f2a21;--ro:#ff7a7a;--rof:#3a1717;--sw:#39466b}
@media (prefers-color-scheme:light){:root{--fo:#f3f1ec;--t1:#fff;--t2:#e8e4da;--bd:#d6cfbf;--tx:#1d2230;--mu:#5a6275;--am:#b86a00;--amt:#fff;--ve:#1f8a52;--vef:#e3f3ea;--ro:#b3261e;--rof:#fbe9e7;--sw:#b9b3a3}}
*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}html{-webkit-text-size-adjust:100%}
body{margin:0;background:var(--fo);color:var(--tx);font:16px/1.4 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif;padding:max(12px,env(safe-area-inset-top)) 14px max(24px,env(safe-area-inset-bottom))}
main{max-width:520px;margin:0 auto}
h1{font-size:20px;margin:6px 0 2px}h2{font-size:18px;margin:4px 0 8px}
.barra{display:flex;justify-content:space-between;gap:8px;font-size:12px;color:var(--mu);margin:2px 2px 8px}
.t{background:var(--t1);border:1px solid var(--bd);border-radius:14px;padding:12px 14px;margin:10px 0}
.pq{font-size:13px;color:var(--mu)}.mu{color:var(--mu)}
.ah{display:flex;gap:12px;align-items:center}.disco{width:52px;height:52px;border-radius:50%;flex:none;background:radial-gradient(circle,var(--am) 0 22%,#15131f 23% 100%);border:2px solid var(--bd)}
.chip{display:inline-block;font-size:11px;font-weight:700;border-radius:99px;padding:1px 9px;background:var(--t2);color:var(--mu);border:1px solid var(--bd)}
.chip.c{background:#3a2a07;color:var(--am);border-color:#7a5a1a}
.sw{display:flex;align-items:center;justify-content:space-between;gap:12px}.sw b{font-size:17px}
.int{width:64px;height:36px;border-radius:99px;background:var(--sw);position:relative;flex:none;border:0;padding:0;cursor:pointer}
.int:after{content:"";position:absolute;top:4px;left:4px;width:28px;height:28px;border-radius:50%;background:#cfd6ea;transition:left .15s}
.int.on{background:var(--ve)}.int.on:after{left:32px;background:#fff}.int.chico{width:46px;height:26px}.int.chico:after{width:20px;height:20px;top:3px;left:3px}.int.chico.on:after{left:23px}
.btn{display:block;width:100%;text-align:center;border-radius:12px;padding:12px;font-size:16px;font-weight:700;background:var(--am);color:var(--amt);margin:8px 0;border:0;cursor:pointer;text-decoration:none}
.btn.s{background:var(--t2);color:var(--tx);border:1px solid var(--bd)}.btn.r{background:var(--rof);color:var(--ro);border:1px solid #7a2a2a}.btn[disabled]{opacity:.45}
.btn.g{display:inline-block;width:auto;padding:7px 14px;font-size:14px;margin:6px 6px 0 0}
input[type=range]{width:100%;margin:10px 0 4px;accent-color:var(--am);height:30px}
input[type=text]{width:100%;font-size:17px;padding:11px;border-radius:10px;border:1px solid var(--bd);background:var(--fo);color:var(--tx)}
.fila{display:flex;align-items:center;justify-content:space-between;gap:8px}.fila .btn{width:auto;flex:none;padding:8px 16px;margin:0}
.ve{border-color:#1f7a4a;background:var(--vef)}.mal{color:var(--ro)}.bien{color:var(--ve)}
.lista .li{display:flex;justify-content:space-between;align-items:center;gap:8px;padding:11px 0;border-top:1px solid var(--bd);cursor:pointer}.lista .li:first-child{border-top:0}
.barrita{height:8px;border-radius:9px;background:var(--sw);overflow:hidden;margin:8px 0}.barrita i{display:block;height:100%;background:var(--am)}
.paso{display:flex;gap:10px;align-items:flex-start;margin:9px 0;font-size:14px}.paso .n{flex:none;width:24px;height:24px;border-radius:50%;background:var(--am);color:var(--amt);font-weight:800;text-align:center;line-height:24px;font-size:13px}
.sol{display:flex;gap:6px;margin:6px 0}.sol button{flex:1;border:0;border-radius:9px;padding:8px 2px;font-size:13px;background:var(--t2);color:var(--mu)}.sol button.s{background:var(--am);color:var(--amt);font-weight:700}
.aviso{background:var(--rof);color:var(--ro);border:1px solid #7a2a2a;border-radius:12px;padding:10px 12px;margin:10px 0;display:none}
.oculto{display:none}
</style></head><body><main>
""";

        // ---------------------------------------------------------------- la ayuda de «ponla como una app» (en la pagina de enlazar y, la primera vez, en la principal)
        private const string AyudaIcono = """
<div class="t" id="ayuda"><h2>Ponla como una app</h2>
<div class="sol"><button id="ba" class="s" type="button">Android</button><button id="bi" type="button">iPhone</button></div>
<div id="pa"><div class="paso"><div class="n">1</div><div>Toca los tres puntos de Chrome, arriba a la derecha.</div></div>
<div class="paso"><div class="n">2</div><div>Elige «Añadir a pantalla de inicio» (en tu Xiaomi puede decir «Agregar a la pantalla principal»).</div></div>
<div class="paso"><div class="n">3</div><div>Toca «Añadir». Si el teléfono pregunta por permiso para atajos, di que sí.</div></div></div>
<div id="pi" class="oculto"><div class="paso"><div class="n">1</div><div>En Safari, toca el botón de compartir (el cuadrito con la flecha hacia arriba).</div></div>
<div class="paso"><div class="n">2</div><div>Baja y elige «Añadir a pantalla de inicio».</div></div>
<div class="paso"><div class="n">3</div><div>Toca «Añadir», arriba a la derecha. Hazlo desde Safari (no desde otro navegador).</div></div></div>
<p class="pq">Listo: ya tienes el icono «Rocola» junto a tus apps. Se abre sin escribir nada.</p></div>
<script>(function(){var a=document.getElementById('ba'),i=document.getElementById('bi'),pa=document.getElementById('pa'),pi=document.getElementById('pi');
function m(x){pa.className=x?'':'oculto';pi.className=x?'oculto':'';a.className=x?'s':'';i.className=x?'':'s'}
a.onclick=function(){m(true)};i.onclick=function(){m(false)};if(/iPhone|iPad|iPod/.test(navigator.userAgent))m(false)})();</script>
""";

        // ---------------------------------------------------------------- la pagina de ENLAZAR (la del QR)
        internal static string PaginaEnlaza(string provisional)
        {
            return Cabeza + """
<h1>Enlazar este teléfono con la rocola</h1>
<div class="t" id="paso1"><div class="pq">¿Cómo le ponemos a este teléfono?</div>
<input type="text" id="nombre" maxlength="24" placeholder="Mi teléfono" autocomplete="off">
<button class="btn" id="guarda" type="button">Guardar</button>
<p class="pq">Queda enlazado para siempre. Solo tú puedes quitarlo, desde la rocola (Ctrl+F3 → Teléfono).</p></div>
<div class="aviso" id="mal"></div>
<script>
var P=
""" + JsString(provisional) + """
;
document.getElementById('guarda').onclick=function(){
 var b=this;b.disabled=true;var n=document.getElementById('nombre').value.trim();
 fetch('enlaza?nombre='+encodeURIComponent(n),{method:'POST',cache:'no-store'}).then(function(r){return r.json().catch(function(){return {}}).then(function(j){return [r.status,j]})}).then(function(x){
  if(x[0]==200&&x[1].llave){location.replace('/t/'+x[1].llave+'/?nuevo=1');return}
  var m=document.getElementById('mal');m.style.display='block';b.disabled=false;
  m.textContent=x[0]==409?(x[1].mensaje||'Ya hay cinco teléfonos enlazados.'):x[0]==429?'Demasiados intentos. Espera un minuto.':'Este código ya no sirve (dura 10 minutos y se usa una sola vez). En la rocola, toca «Enlazar otro teléfono» y escanea el nuevo.';
 }).catch(function(){var m=document.getElementById('mal');m.style.display='block';m.textContent='No encuentro la rocola. ¿Estás en el WiFi del bar?';b.disabled=false})
};
</script></main></body></html>
""";
        }
        private static string JsString(string s)
        {
            StringBuilder b = new StringBuilder("\"");
            foreach (char c in s ?? "") if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '-' || c == '_') b.Append(c);
            return b.Append('"').ToString();
        }

        // ---------------------------------------------------------------- la pagina PRINCIPAL
        internal static string Principal()
        {
            return Cabeza + """
<div class="barra"><span id="quien">Rocola</span><span id="con">Conectando…</span></div>
<div class="aviso" id="aviso"></div>
<div id="ayudaNueva" class="oculto">
""" + AyudaIcono + """
</div>
<div id="app" class="oculto">
<div class="t"><div class="pq">AHORA SUENA EN LA ROCOLA</div>
 <div class="ah" style="margin-top:8px"><div class="disco"></div><div style="min-width:0"><b id="tit">—</b><div class="pq" id="art"></div><span class="chip" id="de"></span></div></div></div>
<div class="t" id="tSp"><div class="sw"><b>Música desde la app de Spotify</b><button class="int" id="sp" type="button" aria-label="Música desde la app de Spotify"></button></div>
 <div class="pq" id="spTx" style="margin-top:6px"></div></div>
<div class="t"><div class="fila"><b>Volumen</b><span id="volN" class="mu">—</span></div>
 <input type="range" id="vol" min="0" max="100" step="1">
 <div class="fila"><button class="btn s g" id="vMenos" type="button">− Bajar</button><button class="btn s g" id="vMas" type="button">Subir +</button><button class="btn s g" id="vMudo" type="button">Silencio</button></div>
 <div class="pq" style="margin-top:6px">El mismo volumen que mueven los botones de la rocola.</div></div>
<div class="t"><div class="sw"><div><b>Modo noche</b><div class="pq" id="nTx"></div></div><button class="int chico" id="nOn" type="button" aria-label="Modo noche"></button></div>
 <div id="nMas">
 <div class="fila" style="margin-top:10px"><span>Empieza a las</span><span><button class="btn s g" id="hMenos" type="button">−</button><b id="hVal" style="display:inline-block;min-width:54px;text-align:center">22:30</b><button class="btn s g" id="hMas" type="button" style="margin-right:0">+</button></span></div>
 <div class="pq">Baja el volumen poco a poco durante una hora. A las 7 vuelve a subir.</div>
 <div class="fila" style="margin-top:10px"><span>Cuánto se oye de noche</span><span id="pVal" class="mu">80 %</span></div>
 <input type="range" id="nPct" min="50" max="90" step="5">
 <button class="btn s" id="nProbar" type="button">Probar ahora</button>
 <div class="pq">Mientras se prueba, se oye como sonará de noche. Se queda hasta que la quites (o a los 30 minutos).</div></div></div>
<div class="t lista" id="mas"><div class="pq" style="margin-bottom:2px">MÁS FUNCIONES</div>
 <div class="li" id="gBit"><div><b>Sacar la bitácora</b><div class="pq">Para mandársela a quien te ayude</div></div>›</div>
 <div class="li" id="gDia"><div><b>Sacar el diagnóstico</b><div class="pq">Tarda unos minutos</div></div>›</div>
 <div class="li" id="gReab"><div><b>Reabrir la rocola</b><div class="pq">Conserva créditos y fila</div></div>›</div>
 <div class="li" id="gSis"><div><b>Actualizar el sistema</b><div class="pq" id="sisRes">…</div></div>›</div></div>
<div class="t oculto" id="vBit"><h2>Sacar la bitácora</h2>
 <p class="pq">Se prepara un archivo con lo que hizo la rocola hoy y los últimos días. No lleva tus claves ni tu cuenta de Spotify.</p>
 <button class="btn" id="bitPrep" type="button">Preparar el archivo</button><div id="bitEst" class="pq"></div>
 <button class="btn s oculto" id="bitComp" type="button">Compartir…</button><a class="btn s oculto" id="bitDesc" href="#">Descargar</a>
 <button class="btn s" data-atras="1" type="button">Volver</button></div>
<div class="t oculto" id="vDia"><h2>Sacar el diagnóstico</h2>
 <p class="pq">Pide a la rocola el diagnóstico completo (mide la imagen y el sonido; tarda unos minutos). Empieza cuando la rocola esté libre: sin música, sin cola, sin créditos y sin que nadie toque los botones. Mientras corre, la pantalla de la rocola se ocupa.</p>
 <button class="btn" id="diaPide" type="button">Pedir el diagnóstico</button><button class="btn s oculto" id="diaCancela" type="button">Cancelar el pedido</button><div id="diaEst" class="pq"></div>
 <a class="btn s oculto" id="diaDesc" href="#">Descargar el informe</a>
 <button class="btn s" data-atras="1" type="button">Volver</button></div>
<div class="t oculto" id="vReab"><h2>Reabrir la rocola</h2>
 <p class="pq" id="reabTx"></p>
 <button class="btn r" id="reabSi" type="button">Reabrir ahora</button><button class="btn s" data-atras="1" type="button">Cancelar</button>
 <p class="pq">La rocola calla unos segundos y vuelve. El modo «Música desde la app de Spotify» queda apagado. Esta página vuelve a funcionar sola en cuanto la rocola esté de vuelta.</p></div>
<div class="t oculto" id="vSis"><h2>Actualizar el sistema</h2>
 <p id="sisTx"></p><div class="barrita oculto" id="sisBar"><i style="width:0"></i></div><div class="pq" id="sisDet"></div>
 <button class="btn" id="sisMirar" type="button">Buscar ahora</button><button class="btn oculto" id="sisBajar" type="button">Descargar</button><button class="btn s oculto" id="sisDetener" type="button">Detener</button>
 <div id="sisLista" class="oculto"><p class="pq" id="sisReTx"></p><button class="btn r" id="sisReinicia" type="button">Reiniciar ahora e instalar</button></div>
 <p class="pq" id="sisMotivo"></p>
 <p class="pq">Lo mismo que Ctrl+F3 → Actualizar en la rocola. Reiniciar conserva créditos, fila y lo que suena; esta página vuelve a funcionar sola cuando la rocola esté de vuelta.</p>
 <button class="btn s" data-atras="1" type="button">Volver</button></div>
<p class="pq" style="text-align:center;margin-top:18px" id="pie"></p>
</div>
<script>
(function(){
var B=location.pathname.slice(-1)=='/'?location.pathname:location.pathname+'/';
var E=null,caidos=0,tim=null,vista='',$=function(i){return document.getElementById(i)};
if(/[?&]nuevo=1/.test(location.search)){$('ayudaNueva').className='';try{history.replaceState(null,'',B)}catch(e){}}
function api(ruta,metodo,q){return fetch(B+ruta+(q?'?'+q:''),{method:metodo||'POST',cache:'no-store'}).then(function(r){
 if(r.status==401){quitado();return null}
 return r.json().then(function(j){if(j&&j.nombre!==undefined){E=j;pinta()}else if(j&&j.error){var a=$('aviso');a.style.display='block';a.textContent=j.error;setTimeout(function(){a.style.display='none'},5000)}return j})}).catch(function(){})}
function quitado(){clearInterval(tim);document.removeEventListener('visibilitychange',lee);$('app').className='oculto';$('con').textContent='Sin enlace';var a=$('aviso');a.style.display='block';a.textContent='Este teléfono ya no está enlazado con la rocola. Para enlazarlo otra vez, en la rocola toca Ctrl+F3 → Teléfono → «Enlazar otro teléfono» y escanea el QR.'}
function lee(){if(document.hidden)return;fetch(B+'api/estado',{cache:'no-store'}).then(function(r){if(r.status==401){quitado();return null}return r.json()}).then(function(j){if(!j)return;caidos=0;E=j;$('aviso').style.display='none';pinta()}).catch(function(){caidos++;if(caidos>=2){$('con').textContent='Sin conexión';$('con').className='mal';var a=$('aviso');a.style.display='block';a.textContent='No encuentro la rocola. ¿Estás en el WiFi del bar?'}})}
function sw(b,on){b.className=b.className.replace(/ on/g,'')+(on?' on':'')}
var tocando=false;
function pinta(){
 if(!E)return;$('app').className='';$('con').textContent='Rocola · conectada';$('con').className='bien';$('quien').textContent=E.nombre||'Rocola';
 var s=E.suena;$('tit').textContent=s.hay?s.titulo:'No suena nada';$('art').textContent=s.hay?s.artista:'';
 $('de').textContent=s.hay?(s.deLaCasa?'puesta por ti desde Spotify':'pedida por un cliente'):'';$('de').className='chip'+(s.hay&&s.deLaCasa?' c':'');$('de').style.display=s.hay?'':'none';
 var sp=E.spotify;sw($('sp'),sp.encendida);$('tSp').className='t'+(sp.encendida?' ve':'');
 $('spTx').textContent=!sp.disponible?'Spotify no está activo en esta rocola.':sp.encendida?'Encendida. Abre la app de Spotify, elige el aparato «Rocola» y pon lo que quieras: suena sin créditos. Se apaga sola si la rocola se reinicia.':'Apagada. Enciéndela para poner música desde la app de Spotify sin créditos.';
 $('sp').disabled=!sp.disponible&&!sp.encendida;
 var v=E.volumen;if(!tocando)$('vol').value=v.pct;$('volN').textContent=v.mudo?'en silencio':v.pct+' %';$('vMudo').textContent=v.mudo?'Quitar silencio':'Silencio';
 var n=E.noche;sw($('nOn'),n.on);$('nTx').textContent=n.on?'Encendido · empieza a las '+n.textoDesde:'Apagado';$('hVal').textContent=n.textoDesde;
 if(!tocando){$('nPct').min=n.min;$('nPct').max=n.max;$('nPct').value=n.pct}$('pVal').textContent=n.pct+' %';
 $('nProbar').textContent=n.prueba>0?'Quitar la prueba':'Probar ahora';
 $('nMas').style.display=n.on?'':'none';
 $('sisRes').textContent=E.sistema.resumen;$('pie').textContent='Rocola · sistema '+(E.version||'');
 var b=E.bitacora;$('bitEst').textContent=b.texto;$('bitPrep').disabled=b.fase=='preparando';
 var lista=b.fase=='lista';$('bitComp').className='btn s'+(lista&&puedeCompartir?'':' oculto');$('bitDesc').className='btn s'+(lista?'':' oculto');if(lista)$('bitDesc').href=B+'descarga/bitacora.zip';
 var d=E.diagnostico;$('diaEst').textContent=d.texto;var corre=d.fase=='esperando'||d.fase=='corriendo';$('diaPide').disabled=corre;$('diaCancela').className='btn s'+(d.fase=='esperando'?'':' oculto');
 $('diaDesc').className='btn s'+(d.fase=='listo'?'':' oculto');if(d.fase=='listo')$('diaDesc').href=B+'descarga/diagnostico.txt';
 var r=E.reabrir;$('reabTx').textContent=r.posible?r.texto:r.motivo;$('reabSi').disabled=!r.posible;
 $('sisTx').textContent=E.sistema.texto;var sb=$('sisBar');if(E.sistema.fraccion>=0){sb.className='barrita';sb.firstChild.style.width=Math.round(E.sistema.fraccion*100)+'%'}else sb.className='barrita oculto';$('sisDet').textContent=E.sistema.detalle;
 var S=E.sistema;$('sisMirar').className='btn'+(S.trabaja||S.lista?' oculto':'');$('sisMirar').disabled=!S.puedeMirar;
 $('sisBajar').className='btn'+(S.puedeBajar?'':' oculto');$('sisDetener').className='btn s'+(S.trabaja?'':' oculto');
 $('sisLista').className=S.lista?'':'oculto';$('sisReTx').textContent=S.noReinicia||S.reiniciaTexto;$('sisReinicia').disabled=!!S.noReinicia;$('sisMotivo').textContent=S.motivo||'';
}
var puedeCompartir=false;
function ve(x){vista=x;var ids=['vBit','vDia','vReab','vSis'];for(var i=0;i<ids.length;i++)$(ids[i]).className='t'+(ids[i]=='v'+x?'':' oculto');
 var d=x?'none':'';var l=document.querySelectorAll('#app>.t:not([id^=v])');for(var j=0;j<l.length;j++)l[j].style.display=d;window.scrollTo(0,0)}
var o={gBit:'Bit',gDia:'Dia',gReab:'Reab',gSis:'Sis'};for(var k in o)(function(k){$(k).onclick=function(){ve(o[k])}})(k);
var at=document.querySelectorAll('[data-atras]');for(var q=0;q<at.length;q++)at[q].onclick=function(){ve('')};
$('sp').onclick=function(){if(!E)return;api('api/spotify','POST','on='+(E.spotify.encendida?0:1))};
var tv=null;function pon(id,q,ruta){clearTimeout(tv);tv=setTimeout(function(){tocando=false;api(ruta,'POST',q)},250)}
$('vol').oninput=function(){tocando=true;$('volN').textContent=this.value+' %'};$('vol').onchange=function(){tocando=false;api('api/volumen','POST','pct='+this.value)};
$('vMenos').onclick=function(){api('api/volumen','POST','paso=-5')};$('vMas').onclick=function(){api('api/volumen','POST','paso=5')};
$('vMudo').onclick=function(){if(E)api('api/mudo','POST','on='+(E.volumen.mudo?0:1))};
$('nOn').onclick=function(){if(E)api('api/noche','POST','on='+(E.noche.on?0:1))};
$('hMenos').onclick=function(){if(E)api('api/noche','POST','desde='+Math.max(40,E.noche.desde-1))};$('hMas').onclick=function(){if(E)api('api/noche','POST','desde='+Math.min(50,E.noche.desde+1))};
$('nPct').oninput=function(){tocando=true;$('pVal').textContent=this.value+' %'};$('nPct').onchange=function(){tocando=false;api('api/noche','POST','pct='+this.value)};
$('nProbar').onclick=function(){api('api/noche/probar','POST')};
$('reabSi').onclick=function(){this.disabled=true;api('api/reabrir','POST','confirmo=1').then(function(){$('con').textContent='Reabriendo…'})};
$('sisMirar').onclick=function(){this.disabled=true;api('api/sistema/mirar','POST')};$('sisBajar').onclick=function(){this.disabled=true;api('api/sistema/bajar','POST')};
$('sisDetener').onclick=function(){api('api/sistema/detener','POST')};
$('sisReinicia').onclick=function(){if(!E||!confirm('¿Reiniciar ahora para instalar el sistema nuevo?\n\n'+E.sistema.reiniciaTexto))return;this.disabled=true;api('api/sistema/reiniciar','POST','confirmo=1').then(function(){$('con').textContent='Reiniciando…'})};
$('diaPide').onclick=function(){api('api/diagnostico/pedir','POST')};$('diaCancela').onclick=function(){api('api/diagnostico/cancelar','POST')};
$('bitPrep').onclick=function(){api('api/bitacora/preparar','POST')};
$('bitComp').onclick=function(){fetch(B+'descarga/bitacora.zip',{cache:'no-store'}).then(function(r){return r.blob()}).then(function(bl){
 var f=new File([bl],(E&&E.bitacora.nombre)||'rocola-bitacora.zip',{type:'application/zip'});
 if(navigator.share)return navigator.share({files:[f],title:'Bitácora de la rocola'})}).catch(function(){})};
try{puedeCompartir=!!(navigator.canShare&&navigator.canShare({files:[new File([new Blob([''])],'a.zip',{type:'application/zip'})]}))}catch(e){puedeCompartir=false}
lee();tim=setInterval(lee,2500);document.addEventListener('visibilitychange',lee);
})();
</script></main></body></html>
""";
        }
    }
}
