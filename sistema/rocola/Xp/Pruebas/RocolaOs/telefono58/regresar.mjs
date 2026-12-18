// (la 58, telefono58) node regresar.mjs URL_DUENO -> el gesto de regresar del celular (history): cada apartado abierto deja un paso, regresar lo cierra sin salir de la pagina; en el Inicio regresar sale como siempre. Imprime BIEN/MAL y «== N bien, M mal».
const PW = process.env.PW_DIR || '/home/claude/pwc';
const chromium = (await import(PW + '/node_modules/@sparticuz/chromium/build/index.js')).default;
const { chromium: pw } = await import(PW + '/node_modules/playwright-core/index.mjs');
const TD = process.argv[2];
const b = await pw.launch({ executablePath: await chromium.executablePath(), args: chromium.args, headless: true });
const ctx = await b.newContext({ viewport: { width: 390, height: 844 }, hasTouch: true, isMobile: true, colorScheme: 'dark' });
const p = await ctx.newPage();
const err = []; p.on('pageerror', e => err.push(e.message));
const z = ms => new Promise(r => setTimeout(r, ms));
let bien = 0, mal = 0; const si = (c, t) => { if (c) bien++; else mal++; console.log((c ? 'BIEN ' : 'MAL  ') + t); };
await p.goto('about:blank'); await p.goto(TD + '/', { waitUntil: 'networkidle' });
await p.waitForSelector('#nav:not(.oculto)'); await z(1500);
const st = () => p.evaluate(() => { const vis = e => e && e.offsetParent !== null;
  const nb = document.querySelector('#nav button.s'); const v = [...document.querySelectorAll('#pInicio>.t[id^=v]')].find(vis);
  const h2 = document.querySelector('#ajc>h2'); const aj = (nb && nb.getAttribute('data-t') == 'aj' && h2 && document.querySelector('#ajc>.atras')) ? h2.textContent.toLowerCase() : '';
  return { tab: nb ? nb.getAttribute('data-t') : '?', vista: v ? v.id.slice(1) : '', aj, url: location.href, n: history.state && history.state.r8, y: window.pageYOffset,
  du: [...document.querySelectorAll('#pMas>.t[id^=vDu]:not(.oculto)')].map(x => x.id).join(','), an: (document.getElementById('anVista') || {}).className } });
const atras = async () => { await p.goBack({ waitUntil: 'commit' }).catch(() => {}); await z(700); };
// 1. vista del Inicio desde la lista, y el scroll vuelve
await p.evaluate(() => window.scrollTo(0, 1500)); await z(300);
const y0 = (await st()).y;
await p.click('[data-ir="gBit"], #gBit'); await z(500);
let s = await st(); si(s.vista == 'Bit' && s.n == 1, 'tocar «Sacar la bitácora» abre su vista y deja un paso (' + s.vista + ',' + s.n + ')');
await atras(); s = await st();
si(s.vista == '' && s.url.startsWith(TD) && Math.abs(s.y - y0) < 5, 'regresar vuelve al Inicio sin salir de la página y donde estabas (y=' + s.y + ' antes ' + y0 + ')');
// 2. Ajustes > Sonido > atrás > atrás
await p.click('#nav button[data-t="aj"]'); await p.waitForSelector('#ajc [data-a="sec"]'); await z(300);
s = await st(); si(s.tab == 'aj' && s.n == 1, 'pestaña Ajustes deja un paso');
await p.click('#ajc [data-a="sec"][data-s="sonido"]'); await z(1200);
s = await st(); si(s.aj.indexOf('sonido')>=0 && s.n == 2, 'sección Sonido deja otro paso (' + s.aj + ',' + s.n + ')');
await atras(); await z(800); s = await st(); si(s.tab == 'aj' && s.aj == '' && s.n == 1, 'regresar vuelve al índice de Ajustes');
await atras(); s = await st(); si(s.tab == 'inicio' && s.vista == '' && s.n == 0 && s.url.startsWith(TD), 'regresar otra vez vuelve al Inicio');
// 3. Ajustes > Archivos > papelera
await p.click('#nav button[data-t="aj"]'); await p.waitForSelector('#ajc [data-a="sec"]'); await z(300);
await p.click('#ajc [data-a="sec"][data-s="archivos"]'); await z(1200);
const pap = await p.$('#ajc [data-a="papelera"], #ajc [data-a="pap"]');
if (pap) { await pap.click(); await z(1200); s = await st(); si(s.n == 3, 'la papelera deja un tercer paso (' + s.aj + ',' + s.n + ')'); await atras(); await z(800); s = await st(); si(s.aj.indexOf('archivos')>=0 && s.n == 2, 'regresar de la papelera vuelve a Archivos (' + s.aj + ')'); }
else console.log('(sin botón de papelera)');
// cambiar de pestaña estando adentro quita los pasos de sobra
await p.click('#nav button[data-t="mas"]'); await z(900); s = await st(); si(s.tab == 'mas' && s.n == 1, 'ir a Y más desde una sección deja un solo paso (' + s.n + ')');
// 4. Y más > La semana > atrás
const sem = await p.$('#pMas [data-du="Semana"]');
if (sem) { await sem.click(); await z(800); s = await st(); si(s.du.indexOf('Semana') > 0 && s.n == 2, 'La semana deja otro paso (' + s.du + ',' + s.n + ')'); await atras(); s = await st(); si(s.tab == 'mas' && s.du == '' && s.n == 1, 'regresar vuelve a Y más'); }
const rev = await p.$('#pMas [data-du="Revisa"]');
if (rev) { await rev.click(); await z(1500); const sub = await p.$('#pMas [data-du^="Rev"]:not([data-du="Revisa"])');
  if (sub && await sub.isVisible()) { await sub.click(); await z(800); s = await st(); si(s.n == 3, 'un apartado de Revisar deja un tercer paso (' + s.du + ')'); await atras(); s = await st(); si(s.du.indexOf('Revisa') > 0 && s.n == 2, 'regresar vuelve a Revisar la biblioteca (' + s.du + ')'); }
  await atras(); s = await st(); si(s.du == '' && s.n == 1, 'regresar vuelve a Y más'); }
const an = await p.$('#anFila');
if (an && await an.isVisible()) { await an.click(); await z(600); s = await st(); si(s.an == '' && s.n == 2, 'Anuncios deja otro paso'); await atras(); s = await st(); si(s.an == 'oculto' && s.tab == 'mas', 'regresar cierra Anuncios'); }
await atras(); s = await st(); si(s.tab == 'inicio' && s.n == 0, 'regresar desde Y más vuelve al Inicio');
// 5. Poner una canción y la fila (si está «Pedir música»)
const pon = await p.$('#pdPon');
if (pon && await pon.isVisible()) { await pon.click(); await z(600); s = await st(); si(s.vista == 'Poner' && s.n == 1, 'Poner una canción deja un paso');
  await atras(); s = await st(); si(s.vista == '' && s.n == 0, 'regresar cierra Poner una canción'); }
// 6. Algo pasó
const ap = await p.$('#apBoton');
if (ap && await ap.isVisible()) { await ap.click(); await z(400); s = await st(); si(s.n == 1, 'la hoja de «Algo pasó» deja un paso');
  await atras(); const c = await p.evaluate(() => document.getElementById('apVelo').className); si(/oculto/.test(c) && (await st()).url.startsWith(TD), 'regresar cierra la hoja de «Algo pasó»'); }
// 7. tocar Inicio estando en una vista regresa al principio; el botón Volver quita el paso
await p.click('[data-ir="gDia"], #gDia'); await z(400); await p.click('#nav button[data-t="inicio"]'); await z(500); s = await st(); si(s.vista == '' && s.n == 0, 'tocar Inicio estando en una vista vuelve al Inicio y quita el paso (' + s.n + ')');
await p.click('[data-ir="gDia"], #gDia'); await z(400); await p.click('#vDia [data-atras]'); await z(700); s = await st(); si(s.vista == '' && s.n == 0, '«Volver» también quita el paso (' + s.n + ')');
// 7b. salir de una vista y cambiar de pestaña en el mismo instante (ve('') e irTab() juntos) no deja el historial chueco
await p.click('[data-ir="gBit"], #gBit'); await z(400);
await p.evaluate(() => { ve(''); irTab('aj'); }); await z(1500);
s = await st(); si(s.tab == 'aj' && s.n == 1, 'salir de una vista y abrir Ajustes al mismo tiempo deja un solo paso (' + s.n + ')');
await atras(); s = await st(); si(s.tab == 'inicio' && s.n == 0 && s.url.startsWith(TD), 'y regresar vuelve al Inicio sin salir de la página (' + s.n + ')');
// 8. en el Inicio, regresar sí sale de la página
await atras(); await z(500); si(p.url() == 'about:blank', 'en el Inicio, regresar sale de la página como siempre (' + p.url() + ')');
console.log('errores', err.length, err.slice(0, 3).join(' | '));
console.log(`== ${bien} bien, ${mal} mal`);
await b.close();
