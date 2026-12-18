// ROCOLA OS (la 58, 17-12-2026, el dueno: «Hacer mejoras esteticas en todos los apartados de la app del telefono, un diseno mas moderno y como de usar como una app de musica,
// me gusta un diseno como el de apple music pero al mismo tiempo no tan simple, con elementos esteticos tambien del programa de la rocola»). EL TELEFONO CON CARA DE APP DE MUSICA:
// el fondo es el cielo de noche de la rocola (estrellas y la aurora morada y azul), los titulos grandes de cada pestana (con la luna en el Inicio), «Ahora suena» con la
// portada grande y de fondo borrosa, la barra de avance con los colores de la aurora, el volumen y la noche en barras gordas, cada renglon con su icono de color y la barra de
// abajo con iconos dibujados. Lo pega RocolaOsTelefonoPagina.Principal() AL FINAL de /*IDEAS-CSS*/ y /*IDEAS-JS*/, despues de todas las demas piezas, asi que sus reglas ganan.
// Solo cambia como se VE: ningun boton hace otra cosa, ninguna ruta nueva (el telefono del encargado recibe lo mismo que antes) y los iconos son SVG dentro de la pagina (la
// politica de contenido no deja imagenes data:). Lo de «Pedir musica» y lo de «Algo paso» solo sale cuando esas piezas estan encendidas, como ellas.
// Despues de ver el Inicio (17-12-2026, 11:22 PM): «Me gusta como va, solo usa colores que vayan mas con los que usa la rocola, como morados, azules, negros, etc... Y asegurate
// que sea muy comodo de usar, que reaccione a los gestos de navegacion del celular, si me regreso que no me saque del navegador y asi.» Por eso todo es morado, azul y negro (el ambar
// solo queda en «Algo paso» y en la muestra del anuncio, como en la rocola) y el gesto de regresar (R8H, history.pushState solo al tocar) cierra la hoja, la seccion o la vista
// abierta y vuelve al Inicio con su lugar; solo en el Inicio sin nada abierto deja salir, como cualquier app.
namespace Rocola
{
    internal static class RocolaOsTelefono58Estilo
    {
        internal static string Css { get { return css + (RocolaOsTelefonoPedir.Activa ? cssPedir : "") + (RocolaOsAlgoPaso.Activa ? cssAlgo : "") + (RocolaOsAnuncioBar.Activa ? cssAnuncio : "") + (RocolaOsTelSeguro.PaginaLoUsa ? cssEncargado : "") + (RocolaOsDueno.Semana || RocolaOsDueno.RevisaTel || RocolaOsDueno.EsconderTel ? cssDueno : ""); } }
        internal static string Js { get { return js + (RocolaOsTelefonoPedir.Activa ? jsPedir : "") + (RocolaOsAlgoPaso.Activa ? jsAlgo : ""); } }

        private const string css = """
:root{--fo:#04050d;--t1:#0e1129;--t2:#191d40;--bd:#242a56;--tx:#eef0ff;--mu:#9aa2cf;--am:#a08fff;--amt:#fff;--ve:#3ee0a1;--vef:#0c2a29;--ro:#ff6b81;--rof:#3b1429;--sw:#2a3066;
 --r8a:linear-gradient(90deg,#7c5cff,#5b7cff 55%,#4fb0ff);--r8b:linear-gradient(135deg,#7c5cff,#4f74ff);--r8l:#a9b6ff;--r8v:rgba(160,175,255,.14);--r8h:rgba(255,255,255,.07);
 --r8tr:#1f2452;--r8hv:rgba(6,8,24,.4);--r8sh:inset 0 1px 0 rgba(255,255,255,.05);--r8lu:#ffe7a8;--r8nav:rgba(7,9,24,.97);--r8nb:rgba(8,10,28,.8);color-scheme:dark}
@media (prefers-color-scheme:light){:root{--fo:#f2f3fb;--t1:#fff;--t2:#eceefa;--bd:#e1e3f3;--tx:#12142c;--mu:#5d6184;--am:#5a45e0;--amt:#fff;--ve:#139a63;--vef:#e2f6ee;--ro:#c8243f;--rof:#fde8ee;--sw:#cfd2e8;
 --r8a:linear-gradient(90deg,#6a4cf0,#4466ee 55%,#2f8fe8);--r8b:linear-gradient(135deg,#6a4cf0,#3f63e8);--r8l:#5a4fd0;--r8v:rgba(60,70,170,.12);--r8h:rgba(30,40,100,.06);
 --r8tr:#e4e7f6;--r8hv:rgba(255,255,255,.5);--r8sh:0 6px 20px rgba(50,60,150,.07);--r8lu:#f0b23e;--r8nav:rgba(255,255,255,.97);--r8nb:rgba(255,255,255,.8);color-scheme:light}}
html{background:var(--fo)}
body{background:transparent;font-family:-apple-system,BlinkMacSystemFont,"SF Pro Text","Segoe UI",Roboto,system-ui,sans-serif}
body:before{content:"";position:fixed;left:0;top:0;right:0;bottom:0;z-index:-1;pointer-events:none;background:
 radial-gradient(1.6px 1.6px at 9% 5%,#fff 55%,transparent 75%),radial-gradient(1.2px 1.2px at 24% 13%,#d6dcff 55%,transparent 75%),radial-gradient(1.8px 1.8px at 41% 3%,#fff 55%,transparent 75%),
 radial-gradient(1.2px 1.2px at 58% 10%,#fff 55%,transparent 75%),radial-gradient(1.6px 1.6px at 79% 6%,#ece4ff 55%,transparent 75%),radial-gradient(1.2px 1.2px at 93% 16%,#fff 55%,transparent 75%),
 radial-gradient(1.2px 1.2px at 13% 30%,#fff 55%,transparent 75%),radial-gradient(1.4px 1.4px at 87% 36%,#fff 55%,transparent 75%),radial-gradient(1.2px 1.2px at 47% 25%,#d6dcff 55%,transparent 75%),
 radial-gradient(1.2px 1.2px at 70% 54%,#fff 55%,transparent 75%),radial-gradient(1.2px 1.2px at 5% 64%,#fff 55%,transparent 75%),radial-gradient(1.4px 1.4px at 34% 79%,#fff 55%,transparent 75%),
 radial-gradient(1.2px 1.2px at 95% 74%,#fff 55%,transparent 75%),radial-gradient(1.2px 1.2px at 60% 90%,#ece4ff 55%,transparent 75%),
 radial-gradient(90% 42% at 0% 0%,rgba(124,92,255,.34),transparent 72%),radial-gradient(75% 38% at 100% 3%,rgba(79,124,255,.24),transparent 72%),
 radial-gradient(120% 38% at 50% 106%,rgba(70,110,255,.12),transparent 72%),linear-gradient(180deg,#0a0d2a,#05060f 55%,#030409)}
@media (prefers-color-scheme:light){body:before{background:radial-gradient(90% 42% at 0% 0%,rgba(124,92,255,.18),transparent 72%),radial-gradient(75% 38% at 100% 3%,rgba(79,124,255,.15),transparent 72%),
 radial-gradient(120% 38% at 50% 106%,rgba(70,110,255,.1),transparent 72%),linear-gradient(180deg,#f5f5ff,#f2f3fb 55%)}}
h2{font-size:24px;line-height:1.15;font-weight:800;letter-spacing:-.02em;margin:4px 0 10px}
.barra{align-items:center;font-size:13px;margin:0 2px 6px}#quien{font-weight:600;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}#con{white-space:nowrap;flex:none}
#con{display:inline-flex;align-items:center;gap:6px;padding:3px 10px 3px 9px;border-radius:99px;background:var(--r8h);font-weight:600}
#con.bien:before{content:"";width:7px;height:7px;border-radius:50%;background:var(--ve);box-shadow:0 0 7px var(--ve)}
.r8cab{display:flex;align-items:center;justify-content:space-between;background:none!important;border:0!important;box-shadow:none!important;padding:0!important;margin:2px 2px 12px!important}
.r8cab h1,#ajc>h2:first-child,#pMas>h2:first-child{font-size:34px;line-height:1.1;font-weight:800;letter-spacing:-.03em;margin:2px 2px 8px}.r8cab h1{margin:0}
.r8luna{display:block;width:30px;height:30px;border-radius:50%;box-shadow:inset -8px 3px 0 0 var(--r8lu);transform:rotate(-18deg);margin-right:4px}
#pInicio>.t[id^=v]>h2,#ajc>.atras+h2{font-size:28px;letter-spacing:-.025em;margin:2px 0 8px}
.t{background:var(--t1);border:1px solid var(--r8v);border-radius:22px;padding:16px;box-shadow:var(--r8sh)}
.pq{color:var(--mu)}
.tt,#tAhora>.pq:first-child,#mas>.pq:first-child,#pMas>.t>.pq:first-child,#idPerfiles>.pq:first-child{font-size:11.5px;font-weight:800;letter-spacing:.14em;text-transform:uppercase;color:var(--r8l)}
.atras{display:inline-flex;align-items:center;color:var(--am);font-size:17px;font-weight:600;padding:2px 0 8px}
.btn{border-radius:14px;background:var(--r8b);color:#fff;font-weight:700}
.btn.s{background:var(--r8h);border:1px solid var(--r8v);color:var(--tx)}.btn.r{background:var(--rof);color:var(--ro);border:1px solid rgba(255,107,129,.35)}
.btn.g{border-radius:99px;padding:8px 16px}
.chip{background:var(--r8h);border-color:var(--r8v);color:var(--mu);padding:2px 10px}.chip.c,.idc.c{background:rgba(124,110,255,.16);color:var(--am);border-color:rgba(124,110,255,.38)}
.idn{background:rgba(124,140,255,.18);color:var(--r8l);letter-spacing:.06em}
.int{width:52px;height:32px;background:var(--sw)}.int:after{top:2px;left:2px;width:28px;height:28px;background:#fff;box-shadow:0 2px 5px rgba(0,0,0,.3)}
.int.on{background:var(--ve)}.int.on:after{left:22px}.int.chico{width:46px;height:28px}.int.chico:after{width:24px;height:24px;top:2px;left:2px}.int.chico.on:after{left:20px}
.sol,.idseg{background:var(--r8h);border-radius:13px;padding:3px;gap:3px}.sol button,.idseg button{border:0;border-radius:10px;background:transparent;color:var(--mu);font-weight:600}
.sol button.s,.idseg button.s{background:var(--r8b);color:#fff;border-color:transparent}
.barrita{background:var(--r8h)}.barrita i{background:var(--r8a);border-radius:9px}
.lista .li{padding:12px 0;border-top:1px solid var(--bd);color:var(--mu)}.lista .li b{color:var(--tx)}
.li.r8ico{justify-content:flex-start;gap:12px;border-top:0;position:relative}.li.r8ico>div{flex:1}.li.r8ico .pto{width:8px;height:8px;margin-right:6px}
.li.r8ico:after{content:"";position:absolute;left:44px;right:0;top:0;border-top:1px solid var(--bd)}.lista>.li.r8ico:first-child:after,.lista>.pq+.li.r8ico:after{display:none}
.r8ic{flex:none;display:inline-flex;align-items:center;justify-content:center;width:32px;height:32px;border-radius:9px;box-shadow:inset 0 1px 0 rgba(255,255,255,.25)}
.r8ic svg{width:19px;height:19px;fill:none;stroke:#fff;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}
html{-webkit-tap-highlight-color:transparent}button,.btn,.li,.atras,[data-ir],[data-du]{touch-action:manipulation}
.nav,.nav button,.btn,.atras,.lista .li{-webkit-user-select:none;user-select:none;-webkit-touch-callout:none}
.btn,.atras,.nav button,.sol button,.idseg button{transition:transform .12s ease,opacity .12s ease}.lista .li{transition:opacity .12s ease}
.btn:active,.atras:active,.sol button:active,.idseg button:active{transform:scale(.97);opacity:.85}.nav button:active{transform:scale(.92)}.lista .li:active{opacity:.55}
.t.lista>.li:only-child{padding:4px 0}
#ajc .aviso[style*="--amt"]{background:var(--r8v)!important;color:var(--r8l)!important;border-color:transparent!important;border-radius:14px}
input[type=file]{color:var(--mu);font-size:14px;max-width:100%}input[type=file]::file-selector-button{font:inherit;font-weight:700;border:0;border-radius:99px;padding:9px 16px;margin-right:10px;background:var(--r8v);color:var(--r8l);cursor:pointer}
.nav{background:var(--r8nav);border-top:1px solid var(--r8v);padding:4px 0 max(8px,env(safe-area-inset-bottom))}
@supports ((-webkit-backdrop-filter:blur(1px)) or (backdrop-filter:blur(1px))){.nav{background:var(--r8nb);-webkit-backdrop-filter:blur(22px) saturate(1.6);backdrop-filter:blur(22px) saturate(1.6)}}
.nav button{font-size:11px;font-weight:600;padding:6px 0 2px}.nav button b{display:flex;align-items:center;justify-content:center;height:30px}.nav button.s{color:var(--am)}
.nav svg{width:26px;height:26px;fill:none;stroke:currentColor;stroke-width:1.9;stroke-linecap:round;stroke-linejoin:round}.nav svg.r8f{fill:currentColor;stroke:none}
input.r8gordo{-webkit-appearance:none;appearance:none;display:block;width:100%;height:38px;margin:12px 0;padding:0;border-radius:13px;background:var(--r8a);overflow:hidden;cursor:pointer}
input.r8gordo::-webkit-slider-runnable-track{height:38px;background:transparent;border:0}
input.r8gordo::-webkit-slider-thumb{-webkit-appearance:none;appearance:none;width:5px;height:38px;border:0;border-radius:0;background:#fff;box-shadow:900px 0 0 900px var(--r8tr)}
input.r8gordo::-moz-range-track{height:38px;background:var(--r8tr);border:0}input.r8gordo::-moz-range-progress{height:38px;background:var(--r8a)}
input.r8gordo::-moz-range-thumb{width:5px;height:38px;border:0;border-radius:0;background:#fff}input.r8gordo[disabled]{opacity:.5}
.r8vol>.fila:first-child b,.r8noche .sw b{font-size:19px;letter-spacing:-.01em}#volN{font-variant-numeric:tabular-nums;font-weight:700;color:var(--tx)}
.r8vol>.fila:nth-child(3){display:grid;grid-template-columns:repeat(3,1fr);gap:8px}.r8vol>.fila:nth-child(3) .btn{margin:0;width:100%;padding:10px 4px}
#hMenos,#hMas{width:44px;height:44px;padding:0;border-radius:50%;margin:0 4px;font-size:20px;line-height:1}#hVal{font-size:20px;font-variant-numeric:tabular-nums}
#tAhora{position:relative;overflow:hidden;text-align:center;padding:16px 16px 14px;background:radial-gradient(120% 75% at 50% 0%,rgba(124,92,255,.28),transparent 70%),var(--t1)}
#tAhora>:not(.r8fondo){position:relative;z-index:1}
.r8fondo{position:absolute;left:0;top:0;right:0;bottom:0;z-index:0;overflow:hidden;pointer-events:none}
.r8fondo img{position:absolute;left:-40px;top:-40px;width:calc(100% + 80px);height:calc(100% + 80px);object-fit:cover;filter:blur(34px) saturate(1.5);opacity:.85}
.r8fondo:after{content:"";position:absolute;left:0;top:0;right:0;bottom:0;background:linear-gradient(180deg,var(--r8hv),var(--r8hv) 40%,var(--t1))}
#tAhora .ah{flex-direction:column;gap:14px;margin-top:14px!important}#tAhora .ah>div:last-child{width:100%}
#idCov .idp,.r8cv{display:block;width:172px;height:172px;border-radius:16px;object-fit:cover;border:0;box-shadow:0 16px 36px rgba(0,0,0,.45)}
.r8cv{display:none}#tAhora.r8hd .r8cv{display:block}#tAhora.r8hd #idCov{display:none}
#idCov .disco{width:172px;height:172px;border:0;background:radial-gradient(circle,var(--am) 0 15%,#0b0a12 16% 18%,transparent 19%),repeating-radial-gradient(circle,#13111c 0 2px,#1f1c2e 2.5px 4px);box-shadow:0 16px 36px rgba(0,0,0,.45)}
#tit{display:block;font-size:22px;line-height:1.2;letter-spacing:-.015em;overflow-wrap:anywhere}#art{font-size:16px;margin-top:2px}#de{margin-top:8px}
#idBarra{height:5px;margin:16px 2px 6px}#idTiempos{margin:0 2px;font-size:12px;font-variant-numeric:tabular-nums}
#idSigue{text-align:left;margin-top:12px!important;padding:10px 12px;border-radius:14px;background:var(--r8h);font-size:13px}#idSigue:empty{display:none}
.atras{min-height:44px;padding:0 16px 0 12px;margin:0 0 10px;border-radius:22px;background:var(--r8h);border:1px solid var(--r8v);font-size:16px}
.btn.s{min-height:44px}.sol button,.idseg button{min-height:42px}
.int:before{content:"";position:absolute;left:-10px;right:-10px;top:-8px;bottom:-8px}.idl,.idpf [data-p=edita]{position:relative}.idl:before,.idpf [data-p=edita]:before{content:"";position:absolute;left:-6px;right:-6px;top:-12px;bottom:-12px}.idpf .btn,#idFl{min-height:44px}
""";

        private const string cssPedir = """
.pdi .pa{display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden}
#tAhora.r8junta{border-radius:22px 22px 0 0;margin-bottom:0;border-bottom:0}
#tAhora.r8junta+#pdBarra{border-radius:0 0 22px 22px;margin-top:0;border-top:0;padding-top:4px}#tAhora.r8junta+#pdBarra>.pq:first-child{display:none}
#pdBarra>.pq:first-child{font-size:11.5px;font-weight:800;letter-spacing:.14em;color:var(--r8l)}
#pdBarra .pdbots{gap:8px;margin-top:6px}
#pdBarra .pdbots button{border:0;border-radius:16px;background:var(--r8h);color:var(--tx);padding:10px 2px 8px;font-size:12px;font-weight:600;gap:3px}
#pdBarra .pdbots button b{display:flex;align-items:center;justify-content:center;height:28px}
#pdBarra .pdbots svg{width:26px;height:26px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}#pdBarra .pdbots svg .r8l{fill:currentColor;stroke:none}
#pdBarra .pdbots button{transition:transform .12s ease}#pdBarra .pdbots button:active{transform:scale(.94)}#pdBarra #pdPon{background:var(--r8b);color:#fff}#pdBarra .pdbots button.off{opacity:.4}.pdpills button{min-height:44px}#pdEst{font-size:12px;text-align:center;margin-top:10px!important}
""";

        // «Algo pasó» (el dueno, 18-12-2026: «Cambia lo de algo paso a una esquina con un icono de bandera, que no moleste»): el mismo boton #apBoton, solo una bandera redonda
        // en la esquina de arriba del Inicio, junto al titulo y la luna; ya no sale en cada vista. Abre la misma hoja de siempre. Sin el titulo del Inicio queda como renglon.
        private const string cssAlgo = """
.apBoton{border:1px solid var(--r8v);border-radius:18px;background:var(--t1);color:var(--tx);padding:12px 14px;gap:12px;box-shadow:var(--r8sh)}
.apBoton b{flex:1;display:flex;align-items:center;gap:12px;text-align:left;font-size:17px}.apBoton span{font-size:13px;font-weight:600}
.r8cab.r8conflag .r8luna{margin:0 auto 0 12px}
.r8cab .apBoton.r8flag{flex:none;width:44px;height:44px;margin:0;padding:0;border:1px solid var(--r8v);border-radius:50%;background:var(--r8h);color:var(--r8l);box-shadow:none;display:flex;align-items:center;justify-content:center}
.r8flag svg{width:20px;height:20px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}
""";

        // Anuncios del bar: las horas en un renglón (− 18:00 +) como el modo noche. La muestra «Así se ve en la rocola» se queda con el color de la rocola.
        private const string cssAnuncio = """
.anHora>span:last-child{display:flex;align-items:center;gap:6px}.anHora .btn{display:inline-flex;align-items:center;justify-content:center;width:44px;height:44px;padding:0;border-radius:50%;font-size:20px;line-height:1}
.anHora b{font-size:22px;font-weight:800;letter-spacing:-.01em;min-width:72px}.anAtras{display:inline-flex;align-items:center;min-height:44px;padding:0 16px 0 12px;margin:0 0 10px;border-radius:22px;background:var(--r8h);border:1px solid var(--r8v);color:var(--r8l)}
""";

        // Teléfono de encargado: el aviso de «vuelve a enlazar» y la etiqueta, en los colores nuevos
        private const string cssEncargado = """
.t1Aviso{border:1px solid var(--r8v);background:var(--r8v);color:var(--tx);border-radius:18px}.t1Aviso b{color:var(--r8l)}
.barra .t2chip{border:0;background:var(--r8v);color:var(--r8l);flex:none;white-space:nowrap}
""";

        // Y más (La semana, Revisar la biblioteca): contadores y barras en morado y azul
        private const string cssDueno = """
.duk{background:var(--r8v);color:var(--r8l);border:0;padding:2px 9px}
.duhrs i{background:rgba(124,120,255,.42)}.duhrs i.p{background:var(--r8b)}
""";

        private const string js = """
/* ---- (la 58) la cara de app de musica: solo dibujo, ningun boton cambia lo que hace ---- */
var R8={u:'',b:'',n:0};
function r8S(p,f){return '<svg viewBox="0 0 24 24" aria-hidden="true"'+(f?' class="r8f"':'')+'>'+p+'</svg>'}
var R8I={gBit:['#3d7bf0','<path d="M7 3h7l5 5v13H7z"/><path d="M14 3v5h5M10 13h6M10 17h6"/>'],gDia:['#26a9c9','<path d="M3 12h4l2.5-6 5 12 2.5-6h4"/>'],
 gReab:['#7c5cff','<path d="M20 12a8 8 0 1 1-2.4-5.7"/><path d="M20 4v5h-5"/>'],gSis:['#2f9be0','<path d="M12 3v12M7 10l5 5 5-5M5 20h14"/>'],
 Pant:['#9b5cf0','<rect x="3" y="5" width="18" height="12" rx="2"/><path d="M9 21h6M12 17v4"/>'],Sub:['#3550c8','<path d="M12 16V4M7 9l5-5 5 5M5 20h14"/>'],
 Diario:['#5865f2','<path d="M5 20v-8M10 20V5M15 20v-6M20 20V9"/>'],Rec:['#7c5cff','<path d="M4 9h4l5-4v14l-5-4H4z"/><path d="M17 9a4 4 0 0 1 0 6M19.5 6.5a8 8 0 0 1 0 11"/>'],
 Fila:['#3d7bf0','<path d="M9 6h11M9 12h11M9 18h7M4.5 6h.01M4.5 12h.01M4.5 18h.01"/>'],Per:['#5865f2','<path d="M4 7h9M17 7h3M4 17h3M11 17h9"/><circle cx="15" cy="7" r="2"/><circle cx="9" cy="17" r="2"/>'],
 anFila:['#9b5cf0','<path d="M4 10v4h3l8 4V6l-8 4z"/><path d="M18.5 9.5a3.5 3.5 0 0 1 0 5"/>'],Semana:['#2f9be0','<rect x="4" y="5" width="16" height="15" rx="2"/><path d="M4 10h16M9 3v4M15 3v4"/>'],
 Revisa:['#26a9c9','<circle cx="11" cy="11" r="6"/><path d="M20 20l-4.5-4.5"/>'],Esc:['#6f78a8','<path d="M3 3l18 18"/><path d="M10.6 6.1A9 9 0 0 1 12 6c5 0 9 6 9 6a15 15 0 0 1-2.6 3.2M6.5 7.5C4.4 9 3 12 3 12s4 6 9 6a8 8 0 0 0 3.4-.8"/>'],
 sonido:['#7c5cff','<path d="M9 18V6l10-2v12"/><circle cx="6.5" cy="18" r="2.5"/><circle cx="16.5" cy="16" r="2.5"/>'],bocinas:['#5865f2','<rect x="6" y="3" width="12" height="18" rx="2"/><circle cx="12" cy="14" r="3"/><path d="M12 7.5h.01"/>'],
 billar:['#26a9c9','<circle cx="12" cy="12" r="8.5"/><circle cx="12" cy="10.5" r="3.2"/>'],spotify:['#1db954','<circle cx="12" cy="12" r="9"/><path d="M7.5 9.5c3-1 6.5-.7 9 .8M8 13c2.4-.7 5-.5 7 .7M8.5 16c1.8-.4 3.6-.3 5.2.5"/>'],
 cielo:['#3550c8','<path d="M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5z"/>'],pantalla:['#9b5cf0','<rect x="3" y="5" width="18" height="12" rx="2"/><path d="M9 21h6M12 17v4"/>'],
 equipo:['#2f9be0','<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M10 3v4M14 3v4M10 17v4M14 17v4M3 10h4M3 14h4M17 10h4M17 14h4"/>'],
 telefono:['#3d7bf0','<rect x="7" y="2.5" width="10" height="19" rx="2.5"/><path d="M11 18h2"/>'],actualizaciones:['#2f9be0','<path d="M4 12a8 8 0 0 1 14-5.3M20 12a8 8 0 0 1-14 5.3"/><path d="M18 3v4h-4M6 21v-4h4"/>'],
 archivos:['#6f78a8','<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>']};
function r8Iconos(raiz){var l=(raiz||document).querySelectorAll('.lista .li');for(var i=0;i<l.length;i++){var r=l[i];if(r.className.indexOf('r8ico')>=0)continue;
 var k=r.id||r.getAttribute('data-ir')||r.getAttribute('data-du')||r.getAttribute('data-s'),x=k&&R8I.hasOwnProperty(k)?R8I[k]:null;if(!x)continue;
 r.insertAdjacentHTML('afterbegin','<i class="r8ic" style="background:'+x[0]+'">'+r8S(x[1])+'</i>');r.className+=' r8ico'}}
var R8N={inicio:'<path d="M3.5 10.5 12 3.8l8.5 6.7V19.5a1.5 1.5 0 0 1-1.5 1.5H15v-6.5H9V21H5a1.5 1.5 0 0 1-1.5-1.5z"/>',aj:'<path d="M4 7h9M17.5 7H20M4 17h2.5M11 17h9"/><circle cx="15.2" cy="7" r="2.3"/><circle cx="8.8" cy="17" r="2.3"/>',
 mas:'<path d="M12 2.2c.7 5 2.8 7.4 7.8 8.3-5 .9-7.1 3.3-7.8 8.3-.7-5-2.8-7.4-7.8-8.3 5-.9 7.1-3.3 7.8-8.3z"/><path d="M19 15.5c.3 1.9 1.1 2.7 3 3-1.9.3-2.7 1.1-3 3-.3-1.9-1.1-2.7-3-3 1.9-.3 2.7-1.1 3-3z"/>'};
(function(){var nb=document.querySelectorAll('#nav button');for(var i=0;i<nb.length;i++){var t=nb[i].getAttribute('data-t'),b=nb[i].querySelector('b');if(b&&R8N[t])b.innerHTML=r8S(R8N[t],t=='mas')}
 var pi=$('pInicio');if(pi)pi.insertAdjacentHTML('afterbegin','<div class="t r8cab" id="r8Cab"><h1>Inicio</h1><i class="r8luna" aria-hidden="true"></i></div>');
 var v=$('vol');if(v){v.className='r8gordo';v.parentNode.className+=' r8vol'}var np=$('nPct');if(np)np.className='r8gordo';
 var no=$('nOn'),c=no&&no.closest?no.closest('.t'):null;if(c)c.className+=' r8noche';
 var m=document.querySelector('meta[name=theme-color]');if(m)m.setAttribute('content',window.matchMedia&&matchMedia('(prefers-color-scheme:light)').matches?'#f2f3fb':'#080a1f');
 r8Iconos(document)})();
var r8T=$('tAhora'),r8C=null,r8Fo=null;
if(r8T){r8T.insertAdjacentHTML('beforeend','<div class="r8fondo" aria-hidden="true"></div>');r8Fo=r8T.querySelector('.r8fondo');
 var r8ah=r8T.querySelector('.ah');if(r8ah)r8ah.insertAdjacentHTML('afterbegin','<img class="r8cv" id="r8Cv" alt="" decoding="async">');r8C=$('r8Cv')}
if(r8C){r8C.onload=function(){r8T.classList.add('r8hd')};r8C.onerror=function(){r8T.classList.remove('r8hd');var n=R8.n++,u=R8.u;if(n<3&&u)setTimeout(function(){if(R8.u==u)r8C.src=u+'&r='+(n+1)},4000)}}
var r8Alta=function(){return ''},r8Junta=function(){};
function r8Hero(){if(!r8T||!r8C)return;var u=r8Alta();
 if(u!==R8.u){R8.u=u;R8.n=0;if(u)r8C.src=u;else{r8C.removeAttribute('src');r8T.classList.remove('r8hd')}}
 var cv=$('idCov'),im=cv&&cv.querySelector('img'),b=u||(im&&im.getAttribute('src'))||'';
 if(b!==R8.b){R8.b=b;r8Fo.innerHTML='';if(b){var i=document.createElement('img');i.alt='';i.onerror=function(){this.style.display='none'};i.src=b;r8Fo.appendChild(i)}}
 r8Junta()}
var r8Pinta=pinta;pinta=function(){r8Pinta();try{r8Hero()}catch(e){}};
var r8Aj=ajRinde;ajRinde=function(){r8Aj();try{r8Iconos($('ajc'))}catch(e){}if(R8H.ap&&!A.v){R8H.ap=0;window.scrollTo(0,R8H.ya)}};
/* (la 58) EL GESTO DE REGRESAR DEL CELULAR: cada vez que entras a algo (una vista del Inicio, otra pestana, una seccion de Ajustes, lo de Y mas, una hoja de abajo)
   queda un paso en el historial del navegador; el gesto o el boton de regresar deshace un paso dentro de la pagina (igual que su «‹ Volver») en vez de salir.
   Los pasos solo se agregan al tocar algo (el navegador ignora los que se agregan solos). Recuerda tambien hasta donde bajaste en el Inicio y en Ajustes. */
var R8H={pop:0,ign:0,va:0,y:0,ya:0,ap:0};
function r8Vis(e){return !!(e&&e.offsetParent!==null)}
function r8Boton(){var p=tab=='aj'?$('ajc'):tab=='mas'?$('pMas'):$('pInicio');if(!p)return null;var l=p.querySelectorAll('.atras,.anAtras');for(var i=0;i<l.length;i++)if(r8Vis(l[i]))return l[i];return null}
function r8D(){var d=0;if(document.querySelector('.apVelo:not(.oculto)'))d++;if(document.querySelector('.duhoja:not(.oculto)'))d++;
 if(tab=='inicio')return d+(vista?1:0);d++;
 if(tab=='aj')return d+(A.v?(A.v.papelera||A.v.h?2:1):0);
 var b=r8Boton();if(!b)return d;var v=b.getAttribute('data-duvuelve');return d+(v&&v!='mas'?2:1)}
function r8Atras(){var o=document.querySelector('.apVelo:not(.oculto)');if(o){o.className='apVelo oculto';return true}
 o=document.querySelector('.duhoja:not(.oculto)');if(o){var bs=o.querySelectorAll('button');if(bs.length){bs[bs.length-1].click();return true}}
 if(tab=='inicio'){if(vista){ve('');return true}return false}
 if(tab=='aj'&&A.v){ajAtras();return true}
 if(tab=='mas'){var b=r8Boton();if(b){b.click();return true}}
 irTab('inicio');if(vista)ve('');return true}
function r8Cur(){var s=history.state;return s&&typeof s.r8=='number'?s.r8:0}
function r8Ajusta(){if(R8H.pop||R8H.va)return;var d=r8D(),c=r8Cur();
 if(d>c){for(var i=c+1;i<=d;i++)try{history.pushState({r8:i},'')}catch(e){}}
 else if(d<c){R8H.va=1;R8H.ign=1;try{history.go(d-c)}catch(e){R8H.va=0;R8H.ign=0;return}
  setTimeout(function(){if(R8H.va){R8H.va=0;R8H.ign=0;r8Ajusta()}},1500)}}
try{history.scrollRestoration='manual';history.replaceState({r8:0},'')}catch(e){}
window.addEventListener('popstate',function(){if(R8H.ign){R8H.ign=0;R8H.va=0;try{r8Ajusta()}catch(x){}return}
 var nd=r8Cur(),g=0;R8H.va=0;R8H.pop=1;
 try{while(r8D()>nd&&g++<5){if(!r8Atras())break}}catch(x){}R8H.pop=0;try{r8Ajusta()}catch(x){}});
document.addEventListener('click',function(){setTimeout(function(){try{r8Ajusta()}catch(e){}},0)});
var r8VeO=ve;ve=function(x){var de=vista;if(!de&&x&&tab=='inicio')R8H.y=window.pageYOffset;r8VeO(x);if(de&&!x&&tab=='inicio')window.scrollTo(0,R8H.y);try{r8Ajusta()}catch(e){}};window.ve=ve;
var r8IrO=irTab;irTab=function(t){var de=tab;if(de=='inicio'&&!vista&&t!='inicio')R8H.y=window.pageYOffset;r8IrO(t);if(t=='inicio'&&de!='inicio'&&!vista)window.scrollTo(0,R8H.y);try{r8Ajusta()}catch(e){}};window.irTab=irTab;
var r8SecO=ajSec;ajSec=function(s,p,h){if(!A.v)R8H.ya=window.pageYOffset;r8SecO(s,p,h);try{r8Ajusta()}catch(e){}};
var r8AtO=ajAtras;ajAtras=function(){var v=A.v;if(v&&!v.h&&!v.papelera)R8H.ap=1;r8AtO();try{r8Ajusta()}catch(e){}};
(function(){var nv=$('nav');if(nv)nv.addEventListener('click',function(e){var b=e.target.closest?e.target.closest('button'):null;if(b&&b.getAttribute('data-t')=='inicio'&&tab=='inicio'&&vista)ve('')},true)})();
""";

        private const string jsPedir = """
r8Alta=function(){var s=E&&E.pedir&&E.pedir.suena;return s&&s.pv?B+'api/pedir/portada?id='+encodeURIComponent(s.pv)+'&g=1':''};
r8Junta=function(){var p=$('pdBarra');if(p)r8T.classList.toggle('r8junta',p.className.indexOf('oculto')<0&&r8T.nextElementSibling===p)};
(function(){var p=$('pdBarra');if(p&&r8T&&r8T.parentNode)r8T.parentNode.insertBefore(p,r8T.nextSibling);
 var I={pdReg:'<path d="M6 5v14"/><path class="r8l" d="M19 5.5v13L9 12z"/>',pdSal:'<path d="M18 5v14"/><path class="r8l" d="M5 5.5v13L15 12z"/>',pdPon:'<path d="M12 5v14M5 12h14"/>',pdCol:'<path d="M4 6h16M4 12h16M4 18h10"/>'};
 for(var k in I){var b=$(k)&&$(k).querySelector('b');if(b)b.innerHTML=r8S(I[k])}})();
""";

        private const string jsAlgo = """
(function(){var b=$('apBoton'),c=$('r8Cab'),f='<path d="M5 21V4M5 4h11l-2 4 2 4H5"/>';if(!b)return;
 if(!c){var t=b.querySelector('b');if(t)t.innerHTML='<i class="r8ic" style="background:#d98b2b">'+r8S(f)+'</i>Algo pasó';return}
 b.innerHTML=r8S(f);b.className='apBoton r8flag';b.setAttribute('aria-label','Algo pasó');b.title='Algo pasó';c.className+=' r8conflag';c.appendChild(b)})();
""";
    }
}
