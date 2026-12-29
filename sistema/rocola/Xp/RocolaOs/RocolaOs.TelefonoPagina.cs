// ROCOLA OS (sistema-49, encargo TE, 4-12-2026): LA PAGINA DEL TELEFONO, su manifiesto y su icono. Todo va EMBEBIDO en el programa (nada se baja de internet ni hay archivos
// aparte), en espanol, ligero (una sola pagina de HTML con su estilo y su codigo; sin bibliotecas), en claro y en oscuro (sigue al telefono). La parece a las pantallas de
// la maqueta OBRA_49/maquetas/telefono/index.html: «Ahora suena», «Musica desde la app de Spotify», «Volumen», «Modo noche» y «Mas funciones» (sacar la bitacora, sacar el
// diagnostico, reabrir la rocola y el sistema nuevo). Tambien la pagina de enlazar (la del QR) y la ayuda para ponerla como icono en la pantalla de inicio.
// El icono se pinta una vez con SkiaSharp (una pastilla ambar con un disco); el manifiesto lo lleva con display=standalone y start_url «./» (la direccion con la llave).
// Sin service worker ni HTTPS: con http:// el icono es un ATAJO (en Android quiza se abra con la barra de Chrome; la maqueta lo explica).
// (la 55, 16-12-2026, decision del dueno: «ya no es necesario») el interruptor «Musica desde la app de Spotify» ya no sale en la pagina: su tarjeta (id tSp) se queda escondida
// para no romper el codigo de la pagina; la rocola sigue empezando con la musica de la casa apagada y Ctrl+F3 -> Telefono la sigue pudiendo apagar.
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
                            using (SKShader degradado = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(lado, lado), new[] { new SKColor(255, 196, 107), new SKColor(224, 86, 43) }, null, SKShaderTileMode.Clamp)) p.Shader = degradado;   // (la 67) sujeto hasta que el pincel lo toma: RocolaOs.DiscoDoradoCubierta.cs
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
.pq{font-size:13px;color:var(--mu)}.pq.ay{margin-top:3px;font-size:12px;opacity:.85}.mu{color:var(--mu)}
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
.aviso.flota{position:fixed;left:12px;right:12px;bottom:calc(134px + env(safe-area-inset-bottom));max-width:496px;margin:0 auto;z-index:55;box-shadow:0 6px 22px rgba(0,0,0,.45)}
body{padding-bottom:max(92px,calc(76px + env(safe-area-inset-bottom)))}
.nav{position:fixed;left:0;right:0;bottom:0;display:flex;background:var(--t1);border-top:1px solid var(--bd);padding:6px 0 max(6px,env(safe-area-inset-bottom));z-index:20}
.nav button{flex:1;background:none;border:0;color:var(--mu);font:12px/1.2 inherit;padding:6px 0;cursor:pointer}.nav button b{display:block;font-size:20px;line-height:1.1;font-weight:400}.nav button.s{color:var(--am);font-weight:700}
.pto{display:inline-block;width:10px;height:10px;border-radius:50%;margin-right:8px;vertical-align:middle;background:var(--mu)}.pto.bien{background:var(--ve)}.pto.mal{background:var(--ro)}.pto.am{background:var(--am)}
.tt{font-size:12px;letter-spacing:.06em;font-weight:700;color:var(--mu);margin-bottom:4px}
.fr{padding:10px 0;border-top:1px solid var(--bd)}.tt+.fr{border-top:0}.fr.g{opacity:.55}.fr.tx{white-space:pre-line;font-size:14px;color:var(--mu)}.fr.tx.lg{font-size:17px;font-weight:700;color:var(--tx)}
.mot{color:var(--am);font-size:13px;margin-top:3px}
.atras{background:none;border:0;color:var(--am);font-weight:700;font-size:16px;padding:6px 0;cursor:pointer}
.sol{flex-wrap:wrap}.sol button{min-width:64px}.bots{display:flex;flex-wrap:wrap}
.lista .li.sel{font-weight:700;color:var(--am)}
.modal{position:fixed;left:0;right:0;top:0;bottom:0;background:rgba(0,0,0,.65);display:none;align-items:center;justify-content:center;z-index:60;padding:20px}.modal .t{max-width:420px;width:100%}
input[type=range][disabled]{opacity:.5}
/*IDEAS-CSS*/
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
            if (RocolaOsC59.Activa) { string nueva = RocolaOsC59Pagina.Enlaza(JsString(provisional)); if (nueva != null) return RocolaOsTelefono.ProvisionalReemplaza ? nueva.Replace("<label style=\"display:block;", "<label style=\"display:none;") : nueva; }   // (la 59) la del celular nuevo (la 65: el que se vuelve a enlazar no dice su nombre)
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
            return (Cabeza + """
<div class="barra"><span id="quien">Rocola</span><span id="con">Conectando…</span></div>
<div class="aviso" id="aviso"></div>
<div id="ayudaNueva" class="oculto">
""" + AyudaIcono + """
</div>
<div id="app" class="oculto"><div id="pInicio">
<!--IDEAS-INICIO-->
<div class="t" id="tAhora"><div class="pq">AHORA SUENA EN LA ROCOLA</div>
 <div class="ah" style="margin-top:8px"><div id="idCov"><div class="disco"></div></div><div style="min-width:0"><b id="tit">—</b><div class="pq" id="art"></div><span class="chip" id="de"></span></div></div>
 <div class="barrita oculto" id="idBarra"><i style="width:0"></i></div><div class="fila pq oculto" id="idTiempos"><span id="idPos"></span><span id="idDur"></span></div>
 <div class="pq" id="idSigue" style="margin-top:8px"></div></div>
<!--T55-TRAS-AHORA--><div class="t" id="tSp" hidden style="display:none"><div class="sw"><b>Música desde la app de Spotify</b><button class="int" id="sp" type="button" aria-label="Música desde la app de Spotify"></button></div>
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
<!--IDEAS-PERFILES-->
<div class="t lista" id="mas"><div class="pq" style="margin-bottom:2px">MÁS FUNCIONES</div>
 <div class="li" id="gBit"><div><b>Sacar la bitácora</b><div class="pq">Para mandársela a quien te ayude</div></div>›</div>
 <div class="li" id="gDia"><div><b>Sacar el diagnóstico</b><div class="pq">Tarda unos minutos</div></div>›</div>
 <div class="li" id="gReab"><div><b>Reabrir la rocola</b><div class="pq">Conserva créditos y fila</div></div>›</div>
 <div class="li" id="gSis"><div><b>Actualizar el sistema</b><div class="pq" id="sisRes">…</div></div>›</div>
<!--IDEAS-MASFUN-->
 </div>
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
 <p class="pq">La rocola calla unos segundos y vuelve. Esta página vuelve a funcionar sola en cuanto la rocola esté de vuelta.</p></div>
<div class="t oculto" id="vSis"><h2>Actualizar el sistema</h2>
 <p id="sisTx"></p><p class="pq" id="sisProg"></p><div class="barrita oculto" id="sisBar"><i style="width:0"></i></div><div class="pq" id="sisDet"></div>
 <button class="btn" id="sisMirar" type="button">Buscar ahora</button><button class="btn oculto" id="sisBajar" type="button">Descargar</button><button class="btn s oculto" id="sisDetener" type="button">Detener</button>
 <div id="sisLista" class="oculto"><p class="pq" id="sisReTx"></p><button class="btn r" id="sisReinicia" type="button">Reiniciar ahora e instalar</button></div>
 <p class="pq" id="sisMotivo"></p>
 <p class="pq">Lo mismo que Ctrl+F3 → Actualizar en la rocola. Reiniciar conserva créditos, fila y lo que suena; esta página vuelve a funcionar sola cuando la rocola esté de vuelta.</p>
 <button class="btn s" data-atras="1" type="button">Volver</button></div>
<!--IDEAS-VISTAS-->
</div>
<div id="pAj" style="display:none"><div id="ajc"><p class="pq">Cargando…</p></div></div>
<div id="pMas" style="display:none"><h2>Y más</h2><p class="pq">Lo nuevo del teléfono. Nada de esto pone créditos, salta ni pausa canciones, apaga la pantalla ni quita teléfonos.</p>
<!--IDEAS-MAS-->
<div class="t"><div class="tt">LO QUE NO VA EN EL TELÉFONO</div><p class="pq">Dejar todo como de fábrica, enlazar o quitar teléfonos, el gestor de archivos entero y poner un crédito, saltar o pausar: se hacen en la rocola.</p></div></div>
<p class="pq" style="text-align:center;margin-top:18px" id="pie"></p>
</div>
<nav class="nav oculto" id="nav"><button type="button" class="s" data-t="inicio"><b>⌂</b>Inicio</button><button type="button" data-t="aj"><b>☰</b>Ajustes</button><button type="button" data-t="mas"><b>★</b>Y más</button></nav>
<div class="modal" id="mon"><div class="t"><h2 id="monTi">¿Se ve bien?</h2><p id="monTx"></p><button class="btn" id="monSi" type="button">Sí, confirmar</button><button class="btn s" id="monNo" type="button">No</button></div></div>
<script>
(function(){
var B=location.pathname.slice(-1)=='/'?location.pathname:location.pathname+'/';
var E=null,caidos=0,tim=null,vista='',$=function(i){return document.getElementById(i)};
if(/[?&]nuevo=1/.test(location.search)){$('ayudaNueva').className='';try{history.replaceState(null,'',B)}catch(e){}}
/* (la 59) los avisos pasajeros salen flotando abajo (se ven aunque se haya bajado) y los quita su propio reloj, no la lectura del estado */
var AVT=0,NOLLEGO='No llegó a la rocola. Revisa el WiFi.';
function avisa(m,ms){var a=$('aviso');a.className='aviso flota';a.removeAttribute('data-c');a.style.display='block';a.textContent=m;clearTimeout(AVT);AVT=setTimeout(function(){a.style.display='none'},ms||5000)}
window.avisa=avisa;
function api(ruta,metodo,q){return fetch(B+ruta+(q?'?'+q:''),{method:metodo||'POST',cache:'no-store'}).then(function(r){
 if(r.status==401){quitado();return null}
 return r.json().then(function(j){if(j&&j.nombre!==undefined){E=j;pinta()}else if(j&&j.error)avisa(j.error);return j})},function(){avisa(NOLLEGO)}).catch(function(){})}
function quitado(){clearInterval(tim);clearTimeout(AVT);document.removeEventListener('visibilitychange',lee);$('app').className='oculto';$('con').textContent='Sin enlace';var a=$('aviso');a.className='aviso';a.style.display='block';a.textContent='Este teléfono ya no está enlazado con la rocola. Para enlazarlo otra vez, en la rocola toca Ctrl+F3 → Teléfono → «Enlazar otro teléfono» y escanea el QR.'}
function lee(){if(document.hidden)return;fetch(B+'api/estado',{cache:'no-store'}).then(function(r){if(r.status==401){quitado();return null}return r.json()}).then(function(j){if(!j)return;caidos=0;E=j;var v=$('aviso');if(v.getAttribute('data-c')){v.style.display='none';v.removeAttribute('data-c')}pinta()}).catch(function(){caidos++;if(caidos>=2){$('con').textContent='Sin conexión';$('con').className='mal';var a=$('aviso');clearTimeout(AVT);a.className='aviso';a.setAttribute('data-c','1');a.style.display='block';a.textContent='No encuentro la rocola. ¿Estás en el WiFi del bar?'}})}
function sw(b,on){b.className=b.className.replace(/ on/g,'')+(on?' on':'')}
var tocando=false;
function pinta(){
 if(!E)return;$('app').className='';$('nav').className='nav';$('con').textContent='Rocola · conectada';$('con').className='bien';$('quien').textContent=E.nombre||'Rocola';
 var s=E.suena;$('tit').textContent=s.hay?s.titulo:'No suena nada';$('art').textContent=s.hay?s.artista:'';
 /* (la 59) quien la puso, de «pedir» o de la fila de las ideas: desde un telefono, el infinito, Spotify o la casa (antes: «pedida por un cliente» en cada lectura) */
 var o=(E.pedir&&E.pedir.suena||E.ideas&&E.ideas.fila&&E.ideas.fila.suena||{}).de,DE0={cliente:'pedida por un cliente',telefono:'desde un teléfono',spotify:'de Spotify',casa:'puesta por la casa',infinito:'∞ del infinito'};
 $('de').textContent=s.hay?(s.deLaCasa?'puesta por ti desde Spotify':DE0[o]||DE0.cliente):'';$('de').className='chip'+(s.hay&&(s.deLaCasa||o=='casa'||o=='infinito')?' c':'');$('de').style.display=s.hay?'':'none';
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
 var S=E.sistema;$('sisProg').textContent=((S.programa||'')+' '+(S.progAviso||'')).trim();$('sisMirar').className='btn'+(S.trabaja||S.lista||S.progLista?' oculto':'');$('sisMirar').disabled=!S.puedeMirar;
 $('sisBajar').className='btn'+(S.puedeBajar?'':' oculto');$('sisDetener').className='btn s'+(S.trabaja?'':' oculto');
 $('sisLista').className=S.lista||S.progLista?'':'oculto';$('sisReTx').textContent=S.progLista?(S.noReabre||S.reabreTexto):(S.noReinicia||S.reiniciaTexto);$('sisReinicia').disabled=!!(S.progLista?S.noReabre:S.noReinicia);$('sisReinicia').textContent=S.progLista?'Reabrir ahora y entrar':'Reiniciar ahora e instalar';$('sisMotivo').textContent=S.motivo||'';
}
var puedeCompartir=false;
function ve(x){vista=x;var ids=['vBit','vDia','vReab','vSis','vFila','vPer','vPant','vSub','vDiario','vRec'];for(var i=0;i<ids.length;i++)$(ids[i]).className='t'+(ids[i]=='v'+x?'':' oculto');
 var d=x?'none':'';var l=document.querySelectorAll('#pInicio>.t:not([id^=v]),#pInicio>#idAvisos');for(var j=0;j<l.length;j++)l[j].style.display=d;window.scrollTo(0,0);if(window.ideasVista){try{ideasVista(x)}catch(e){}}}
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
$('reabSi').onclick=function(){var b=this;b.disabled=true;api('api/reabrir','POST','confirmo=1').then(function(j){if(j)$('con').textContent='Reabriendo…';else b.disabled=false})};
$('sisMirar').onclick=function(){this.disabled=true;api('api/sistema/mirar','POST')};$('sisBajar').onclick=function(){this.disabled=true;api('api/sistema/bajar','POST')};
$('sisDetener').onclick=function(){api('api/sistema/detener','POST')};
$('sisReinicia').onclick=function(){if(!E||!confirm(E.sistema.progLista?'¿Reabrir ahora para entrar el programa nuevo?\n\n'+E.sistema.reabreTexto:'¿Reiniciar ahora para instalar el sistema nuevo?\n\n'+E.sistema.reiniciaTexto))return;this.disabled=true;var bt=this;api('api/sistema/reiniciar','POST','confirmo=1').then(function(j){if(j)$('con').textContent=E.sistema.progLista?'Reabriendo…':'Reiniciando…';else bt.disabled=false})};
$('diaPide').onclick=function(){api('api/diagnostico/pedir','POST')};$('diaCancela').onclick=function(){api('api/diagnostico/cancelar','POST')};
$('bitPrep').onclick=function(){api('api/bitacora/preparar','POST')};
$('bitComp').onclick=function(){fetch(B+'descarga/bitacora.zip',{cache:'no-store'}).then(function(r){return r.blob()}).then(function(bl){
 var f=new File([bl],(E&&E.bitacora.nombre)||'rocola-bitacora.zip',{type:'application/zip'});
 if(navigator.share)return navigator.share({files:[f],title:'Bitácora de la rocola'})}).catch(function(){})};
try{puedeCompartir=!!(navigator.canShare&&navigator.canShare({files:[new File([new Blob([''])],'a.zip',{type:'application/zip'})]}))}catch(e){puedeCompartir=false}
lee();tim=setInterval(lee,2500);document.addEventListener('visibilitychange',lee);

// ===================================================================== (la 55) las pestanas de abajo y los AJUSTES (lo mismo que Ctrl+F3, dibujado de lo que da api/ajustes)
var tab='inicio',A={idx:null,v:null,padre:null,d:null,tocando:false,html:'',ocup:false,tx:{},tim:null,pap:null};
var enc=encodeURIComponent;
function esc(s){return String(s==null?'':s).replace(/[&<>"]/g,function(c){return {'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]})}
function aj(ruta,metodo,q){return fetch(B+'api/ajustes'+ruta+(q?'?'+q:''),{method:metodo||'GET',cache:'no-store'}).then(function(r){
 if(r.status==401){quitado();return null}
 return r.json().catch(function(){return {}}).then(function(j){return {st:r.status,j:j}})}).catch(function(){return null})}
function avisoAj(m){avisa(m)}
function vq(){var v=A.v;return 's='+enc(v.s)+'&p='+(v.p||0)+'&h='+enc(v.h||'')}
function irTab(t){
 if(t!='aj'&&tab=='aj')ajSale();
 tab=t;if(window.ideasVista)try{ideasVista(t=='inicio'?vista:'')}catch(e){}$('pInicio').style.display=t=='inicio'?'':'none';$('pAj').style.display=t=='aj'?'':'none';$('pMas').style.display=t=='mas'?'':'none';
 var b=document.querySelectorAll('#nav button');for(var i=0;i<b.length;i++)b[i].className=b[i].getAttribute('data-t')==t?'s':'';
 if(t=='aj'){A.v=null;A.d=null;A.html='';$('ajc').innerHTML='<p class="pq">Cargando…</p>';ajCarga(true)}
 window.scrollTo(0,0)}
function ajSale(){aj('/cierra','POST');A.v=null;A.d=null;A.idx=null;A.html=''}
function ajCarga(fresco){
 if(A.ocup&&!fresco)return;var v=A.v;
 if(!v){A.ocup=true;aj('').then(function(r){A.ocup=false;if(r&&r.st==200&&r.j.aj&&r.j.aj.secciones){A.idx=r.j.aj.secciones;ajRinde()}});return}
 if(v.papelera){A.ocup=true;aj('/papelera').then(function(r){A.ocup=false;if(r&&r.st==200){A.pap=r.j.aj;ajRinde()}});return}
 A.ocup=true;aj('/ver','GET',vq()+(fresco?'&fresco=1':'')).then(function(r){A.ocup=false;if(!r)return;
  if(r.st!=200){avisoAj((r.j&&r.j.error)||'No se pudo.');if(r.st==404||r.st==409){A.v=A.padre&&v.h?A.padre:null;A.d=null;ajCarga(true)}return}
  if(A.v!==v)return;A.d=r.j.aj;ajRinde()})}
function ajSec(s,p,h){
 if(h){A.padre={s:A.v.s,p:A.v.p||0,h:''}}else A.padre=null;
 A.v={s:s,p:p||0,h:h||''};A.d=null;A.html='';$('ajc').innerHTML='<p class="pq">Cargando…</p>';window.scrollTo(0,0);ajCarga(true)}
function ajAtras(){
 var v=A.v;if(!v)return;
 if(v.papelera){A.v={s:'archivos',p:0,h:''};A.d=null;A.html='';ajCarga(true);return}
 if(v.h){aj('/sal','POST','s='+enc(v.s)+'&h='+enc(v.h));var pd=A.padre||{s:v.s,p:0,h:''};A.v={s:pd.s,p:pd.p,h:''}}
 else A.v=null;
 A.d=null;A.html='';window.scrollTo(0,0);ajCarga(true)}
function luzC(n){return n==1?' bien':n==3?' mal':n==2?' am':''}
function hFila(t,f,x){
 var id=t+'-'+f,k=x.k;
 if(k=='x')return '';
 if(k=='i')return '<div class="fr'+(x.g?' g':'')+'"><div class="sw"><div><b>'+esc(x.n)+(x.nuevo?' <span class="chip c">NUEVO</span>':'')+'</b>'+(x.d?'<div class="pq">'+esc(x.d)+'</div>':'')+(x.a?'<div class="pq ay">'+esc(x.a)+'</div>':'')+(x.av?'<div class="mot">'+esc(x.av)+'</div>':'')+'</div><button class="int'+(x.v?' on':'')+'" type="button" data-a="int" data-t="'+t+'" data-f="'+f+'" data-n="'+esc(x.n)+'" aria-label="'+esc(x.n)+'"'+(x.g?' disabled':'')+'></button></div>'+(x.g?'<div class="mot">'+esc(x.g)+'</div>':'')+'</div>';
 if(k=='d'){A.tx[id]={tx:x.tx,min:x.min,paso:x.paso};
  return '<div class="fr'+(x.g?' g':'')+'"><div class="fila"><span><b>'+esc(x.n)+'</b></span><span class="mu" id="v'+id+'">'+esc(x.tv)+'</span></div>'+
  '<input type="range" min="'+x.min+'" max="'+x.max+'" step="'+x.paso+'" value="'+x.v+'" data-a="des" data-t="'+t+'" data-f="'+f+'" data-n="'+esc(x.n)+'"'+(x.g?' disabled':'')+'>'+(x.d?'<div class="pq">'+esc(x.d)+'</div>':'')+(x.g?'<div class="mot">'+esc(x.g)+'</div>':'')+'</div>'}
 if(k=='e'){var h='<div class="fr'+(x.g?' g':'')+'"><b>'+esc(x.n)+'</b>'+(x.d?'<div class="pq">'+esc(x.d)+'</div>':'')+'<div class="sol">';
  for(var i=0;i<x.o.length;i++)h+='<button type="button" class="'+(i==x.v?'s':'')+'" data-a="opc" data-t="'+t+'" data-f="'+f+'" data-n="'+esc(x.n)+'" data-v="'+i+'"'+(x.g?' disabled':'')+'>'+esc(x.o[i])+'</button>';
  return h+'</div>'+(x.g?'<div class="mot">'+esc(x.g)+'</div>':'')+'</div>'}
 if(k=='b'){var h='<div class="fr"><div class="bots">',fuera=false;
  for(var i=0;i<x.b.length;i++){var b=x.b[i];if(b.fuera)fuera=true;h+='<button type="button" class="btn s g" data-a="bot" data-t="'+t+'" data-f="'+f+'" data-b="'+i+'" data-l="'+esc(b.t)+'"'+(b.g?' disabled':'')+'>'+esc(b.t)+'</button>'}
  return h+'</div>'+(fuera?'<div class="pq">Esto solo se hace en la rocola.</div>':'')+'</div>'}
 if(k=='t'){if(!x.t)return '';return '<div class="fr tx'+(x.grande?' lg':'')+'">'+(x.luz?'<span class="pto'+luzC(x.luz)+'"></span>':'')+esc(x.t)+'</div>'}
 if(k=='l'){var h='<div class="fr lista">';for(var i=0;i<x.i.length;i++)h+='<div class="li'+(i==x.sel?' sel':'')+'"'+(x.el?' data-a="lis" data-t="'+t+'" data-f="'+f+'" data-i="'+i+'"':' style="cursor:default"')+'><span>'+esc(x.i[i][0])+'</span><span class="mu">'+esc(x.i[i][1])+'</span></div>';
  if(!x.i.length)h+='<div class="pq">Nada por ahora.</div>';return h+'</div>'}
 if(k=='barra'){if(x.f<0)return '';return '<div class="fr"><div class="barrita"><i style="width:'+Math.round(x.f*100)+'%"></i></div></div>'}
 if(k=='curva')return '<div class="fr">'+curva(x)+'</div>';
 return ''}
function curva(c){
 var W=320,H=120,hz=c.hz||[];if(!hz.length)return '';
 function X(h){return 6+(Math.log(h)-Math.log(20))/(Math.log(20000)-Math.log(20))*(W-12)}
 function Y(d){d=Math.max(-14,Math.min(14,d));return H/2-d/14*(H/2-6)}
 function pl(a,col,w){if(!a)return '';var p='';for(var i=0;i<hz.length;i++)p+=X(hz[i]).toFixed(1)+','+Y(a[i]).toFixed(1)+' ';return '<polyline fill="none" stroke="'+col+'" stroke-width="'+w+'" points="'+p+'"/>'}
 var g='<line x1="0" x2="'+W+'" y1="'+Y(0)+'" y2="'+Y(0)+'" stroke="currentColor" opacity=".3"/>';
 var fs=[100,1000,10000],tx=['100','1k','10k'];for(var i=0;i<fs.length;i++)g+='<line x1="'+X(fs[i])+'" x2="'+X(fs[i])+'" y1="0" y2="'+H+'" stroke="currentColor" opacity=".12"/><text x="'+(X(fs[i])+2)+'" y="'+(H-3)+'" font-size="9" fill="currentColor" opacity=".6">'+tx[i]+' Hz</text>';
 return '<svg viewBox="0 0 '+W+' '+H+'" width="100%" style="display:block" role="img" aria-label="La curva">'+g+pl(c.fijo,'#9ba6c4',1.5)+pl(c.tuya,'#ffc46b',1.5)+pl(c.suma,'#3ddc84',2.2)+'</svg><div class="pq">Gris: lo que ya hace la rocola · ámbar: la tuya · verde: la suma.</div>'}
function hArch(){
 return '<button class="atras" type="button" data-a="atras">‹ Ajustes</button><h2>Archivos</h2><p class="pq">Solo lo de la rocola: sus datos, las memorias USB y la papelera.</p>'+
 '<div class="t"><div class="tt"><span class="pto" style="background:#ffc478"></span>EL GESTOR DE ARCHIVOS</div>'+
 '<p>En la rocola es un gestor completo: copia, renombra, borra y edita. En el teléfono NO va: con el dedo es muy fácil borrar algo sin querer.</p>'+
 '<div class="aviso" style="display:block;color:var(--am);background:var(--amt);border-color:var(--am)">En su lugar, el teléfono tiene tres cosas pequeñas y seguras:</div>'+
 '<button class="btn s" type="button" data-a="arch-sub">Subir canciones</button><button class="btn s" type="button" data-a="arch-bit">Sacar la bitácora</button><button class="btn s" type="button" data-a="arch-pap">Ver o vaciar la papelera</button></div>'}
function hPap(){
 var p=A.pap;if(!p)return '<button class="atras" type="button" data-a="atras">‹ Archivos</button><p class="pq">Cargando…</p>';
 var h='<button class="atras" type="button" data-a="atras">‹ Archivos</button><h2>La papelera</h2><p class="pq">Aquí se puede vaciar; devolver algo se hace en la rocola. Lo que cae aquí se borra solo a los '+p.dias+' días.</p><div class="t lista">';
 for(var i=0;i<p.papelera.length;i++){var x=p.papelera[i];h+='<div class="li" style="cursor:default"><span>'+(x.carpeta?'📁 ':'')+esc(x.n)+'</span><span class="mu">'+(x.mb<1?'< 1':Math.round(x.mb))+' MB</span></div>'}
 if(!p.papelera.length)h+='<div class="pq">La papelera está vacía.</div>';
 return h+'</div>'+(p.total>p.papelera.length?'<p class="pq">Hay '+p.total+': se ven '+p.papelera.length+'.</p>':'')+(p.papelera.length?'<div class="bots"><button class="btn s" type="button" data-a="pap-vacia">Vaciar la papelera</button></div>':'')}
function hSec(d){
 if(d.nativo=='archivos')return hArch();
 var h='<button class="atras" type="button" data-a="atras">‹ '+(d.h?esc(d.nombre):'Ajustes')+'</button><h2>'+esc(d.titulo)+'</h2>'+(d.sub?'<p class="pq">'+esc(d.sub)+'</p>':'');
 if(d.pestanas){h+='<div class="sol">';for(var i=0;i<d.pestanas.length;i++)h+='<button type="button" class="'+(i==d.p?'s':'')+'" data-a="pest" data-p="'+i+'">'+esc(d.pestanas[i])+'</button>';h+='</div>'}
 if(d.h=='bocinas')h+='<div class="t"><b>Subir las grabaciones desde este celular</b><p class="pq">Elige las grabaciones del barrido (hasta 8). Luego toca «Leer del celular».</p><input type="file" id="grabFl" accept="audio/*,.wav,.m4a,.mp3,.ogg,.flac,.3gp,.amr,.aac" multiple'+(A.grabando?' disabled':'')+'><p class="pq" id="grabEst">'+esc(A.grab||'')+'</p></div>';   // (la 57) subir las grabaciones del barrido
 for(var t=0;t<d.t.length;t++){var tj=d.t[t],f='';for(var j=0;j<tj.f.length;j++)f+=hFila(t,j,tj.f[j]);
  if(!f)continue;h+='<div class="t">'+(tj.titulo?'<div class="tt"><span class="pto" style="background:'+esc(tj.c)+'"></span>'+esc(tj.titulo)+'</div>':'')+f+'</div>'}
 return h}
function ajRinde(){
 if(tab!='aj'||A.tocando)return;var h;
 if(!A.v){if(!A.idx)return;h='<h2>Ajustes</h2><p class="pq">Lo mismo que Ctrl+F3 en la rocola, con el mismo nombre y orden.</p><div class="t lista">';
  for(var i=0;i<A.idx.length;i++){var s=A.idx[i];h+='<div class="li" data-a="sec" data-s="'+esc(s.id)+'"><div><span class="pto" style="background:'+esc(s.luz)+'"></span><b>'+esc(s.nombre)+'</b><div class="pq">'+esc(s.sub)+'</div></div>›</div>'}
  h+='</div><p class="pq">Las luces son las de la columna de Ctrl+F3. Lo que pide escribir, elegir un archivo o abrir una pregunta en la pantalla de la rocola se hace allá.</p>'}
 else if(A.v.papelera)h=hPap();
 else{if(!A.d)return;h=hSec(A.d)}
 if(h===A.html)return;A.html=h;$('ajc').innerHTML=h}
function ajResp(r,rep){
 if(!r){avisa(NOLLEGO);A.html='';ajRinde();return}
 if(r.st!=200){avisoAj((r.j&&r.j.error)||'No se pudo.');ajCarga(true);return}
 var a=r.j.aj||{};
 if(a.pregunta){var pq=a.pregunta;if(pq.campo){var tx=prompt((pq.err?pq.err+'\n\n':'')+pq.t+'\n\n'+pq.x,pq.ini||'');if(tx!==null)rep(pq.n,tx.trim());return}if(confirm(pq.t+'\n\n'+pq.x))rep();return}
 if(a.abre){ajSec(A.v.s,A.v.p,a.abre);return}
 if(a.vuelve){ajAtras();return}
 if(a.t){A.d=a;A.html='';ajRinde()}
 if(a.hecho)avisa('Hecho.',3000);
 lee()}
function ajPon(t,f,n,v){aj('/pon','POST',vq()+'&t='+t+'&f='+f+'&n='+enc(n)+'&v='+v).then(function(r){ajResp(r)})}
function ajBot(t,f,b,l,ok,xs){var q='';for(var i=0;xs&&i<xs.length;i++)q+='&x'+i+'='+enc(xs[i]);aj('/boton','POST',vq()+'&t='+t+'&f='+f+'&b='+b+'&l='+enc(l)+(ok?'&confirmo=1':'')+q).then(function(r){ajResp(r,function(n,tx){if(n===undefined){ajBot(t,f,b,l,true,xs)}else{var ys=(xs||[]).slice(0,n);ys.push(tx);ajBot(t,f,b,l,false,ys)}})})}
function ajLis(t,f,i){aj('/lista','POST',vq()+'&t='+t+'&f='+f+'&i='+i).then(function(r){ajResp(r)})}
var ac=$('ajc');
ac.addEventListener('click',function(e){
 var el=e.target.closest?e.target.closest('[data-a]'):null;if(!el||el.disabled)return;var a=el.getAttribute('data-a');
 function g(k){return el.getAttribute('data-'+k)}
 if(a=='sec')ajSec(g('s'),0,'');
 else if(a=='atras')ajAtras();
 else if(a=='pest'){A.v.p=+g('p');A.d=null;A.html='';ajCarga(true)}
 else if(a=='int')ajPon(g('t'),g('f'),g('n'),el.className.indexOf(' on')>=0?0:1);
 else if(a=='opc')ajPon(g('t'),g('f'),g('n'),g('v'));
 else if(a=='bot')ajBot(g('t'),g('f'),g('b'),g('l'),false);
 else if(a=='lis')ajLis(g('t'),g('f'),g('i'));
 else if(a=='arch-sub'){irTab('inicio');ve('Sub')}
 else if(a=='arch-bit'){irTab('inicio');ve('Bit')}
 else if(a=='arch-pap'){A.v={s:'archivos',p:0,h:'',papelera:1};A.pap=null;A.html='';ajRinde();ajCarga(true)}
 else if(a=='pap-vacia')papVacia(false)});
function papVacia(ok){aj('/papelera/vacia','POST',ok?'confirmo=1':'').then(function(r){if(!r){avisa(NOLLEGO);return}if(r.st!=200){avisoAj((r.j&&r.j.error)||'No se pudo.');return}var a=r.j.aj||{};
 if(a.pregunta){if(confirm(a.pregunta.t+'\n\n'+a.pregunta.x))papVacia(true);return}
 if(a.vaciando){avisa('Vaciando la papelera…',1500);setTimeout(function(){A.pap=null;A.html='';ajRinde();ajCarga(true)},1500)}})}
ac.addEventListener('change',function(e){if(e.target.id=='grabFl')grabSube(e.target.files)});
function grabSube(f){if(!f||!f.length||A.grabando)return;var i0=0,ok=0,msgs=[],GT=209715200;A.grabando=true;/* (la 59) GT: el tope de una grabacion (200 MB, el de la rocola): la que pasa ni se sube */
 function pon(t){A.grab=t;var e=$('grabEst');if(e)e.textContent=t}
 function fin(){A.grabando=false;pon((ok?'Subí '+ok+(ok==1?' grabación.':' grabaciones.'):'No subí ninguna.')+(msgs.length?' '+msgs.join(' '):''));A.html='';ajCarga(true)}
 function sig(){if(i0>=f.length){fin();return}var a=f[i0++],x=new XMLHttpRequest();
  if(a.size>GT){msgs.push(a.name+': pesa demasiado (el tope es de '+Math.round(GT/1048576)+' MB).');sig();return}
  x.open('POST',B+'api/bocinas/grabacion?nombre='+encodeURIComponent(a.name));
  x.upload.onprogress=function(e){if(e.lengthComputable)pon('Subiendo '+i0+' de '+f.length+' · '+a.name+' · '+Math.round(e.loaded*100/e.total)+' %')};
  x.onload=function(){var j={};try{j=JSON.parse(x.responseText)}catch(e){}if(x.status==200&&j.estado=='ok')ok++;else{msgs.push(a.name+': '+(j.error||'no se pudo')+'.');if(x.status==409||x.status==507){fin();return}}sig()};
  x.onerror=function(){msgs.push(a.name+': se cortó la conexión.');fin()};x.send(a)}
 pon('Subiendo…');sig()}
ac.addEventListener('input',function(e){var el=e.target;if(el.type!='range')return;A.tocando=true;
 var k=el.getAttribute('data-t')+'-'+el.getAttribute('data-f'),x=A.tx[k],lb=$('v'+k),v=+el.value;
 if(lb)lb.textContent=(x&&x.tx&&x.tx[Math.round((v-x.min)/x.paso)]!==undefined)?x.tx[Math.round((v-x.min)/x.paso)]:v});
ac.addEventListener('change',function(e){var el=e.target;if(el.type!='range')return;A.tocando=false;ajPon(el.getAttribute('data-t'),el.getAttribute('data-f'),el.getAttribute('data-n'),el.value)});
var nb=document.querySelectorAll('#nav button');for(var q2=0;q2<nb.length;q2++)nb[q2].onclick=function(){irTab(this.getAttribute('data-t'))};
setInterval(function(){if(tab=='aj'&&!document.hidden&&!A.tocando&&!document.querySelector('#ajc input:active'))ajCarga(false)},2500);
// la prueba del monitor («¿Se ve bien?») se contesta donde estes
var monFin=0;
function monPinta(){var m=E&&E.mon;if(!m||!m.on){$('mon').style.display='none';monFin=0;return}
 if(!monFin)monFin=Date.now()+m.seg*1000;$('monTx').textContent=m.texto;$('monTi').textContent=m.titulo||'¿Se ve bien?';$('mon').style.display='flex';monTic()}
function monTic(){if(!monFin)return;var s=Math.max(0,Math.ceil((monFin-Date.now())/1000));$('monNo').textContent='No (vuelve en '+s+' s)'}
setInterval(monTic,500);
$('monSi').onclick=function(){aj('/monitor','POST','acc=si').then(function(){monFin=0;$('mon').style.display='none';lee()})};
$('monNo').onclick=function(){aj('/monitor','POST','acc=no').then(function(){monFin=0;$('mon').style.display='none';lee()})};
var pintaViejo=pinta;pinta=function(){pintaViejo();monPinta();if(window.ideasPinta){try{ideasPinta(E)}catch(e){}}};
window.ve=ve;window.api=api;window.irTab=irTab;

/*IDEAS-JS*/
})();
</script></main></body></html>
""").Replace("/*IDEAS-CSS*/", RocolaOsTelefonoPaginaIdeas.Css + RocolaOsTelefonoPedirPagina.Css + RocolaOsTelefono55Pagina.Css + RocolaOsDuenoPagina.Css + RocolaOsTelefono58Estilo.Css).Replace("<!--IDEAS-INICIO-->", RocolaOsTelefono55Pagina.HtmlInicio + RocolaOsTelefonoPaginaIdeas.HtmlInicio + RocolaOsTelefonoPedirPagina.HtmlInicio)
                .Replace("<!--IDEAS-PERFILES-->", RocolaOsTelefonoPaginaIdeas.HtmlPerfiles).Replace("<!--IDEAS-MASFUN-->", RocolaOsTelefonoPaginaIdeas.HtmlMasFun).Replace("<!--IDEAS-VISTAS-->", RocolaOsTelefonoPaginaIdeas.HtmlVistas + RocolaOsTelefonoPedirPagina.HtmlVistas + RocolaOsDuenoPagina.HtmlVistas).Replace("<!--T55-TRAS-AHORA-->", RocolaOsTelefono55Pagina.HtmlTrasAhora).Replace("<!--IDEAS-MAS-->", RocolaOsTelefono55Pagina.HtmlMas + RocolaOsTelefonoPaginaIdeas.HtmlMas + RocolaOsDuenoPagina.HtmlMas).Replace("/*IDEAS-JS*/", RocolaOsTelefonoPaginaIdeas.Js + RocolaOsTelefonoPedirPagina.Js + RocolaOsTelefono55Pagina.Js + RocolaOsDuenoPagina.Js + RocolaOsTelefono58Estilo.Js);
        }
    }
}
