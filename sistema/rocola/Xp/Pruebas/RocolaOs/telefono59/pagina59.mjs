// LA PAGINA DEL TELEFONO CON UNA ROCOLA DE MENTIRA (la 59): la pagina de verdad (la escribe «rocola-xp --prueba-telefono-59 pagina FICHERO») en Chrome con el
// tamano de un celular; las respuestas de la rocola las pone este guion (sin red: page.route). Uso: node pagina59.mjs PAGINA.html [PW_DIR]
import fs from 'node:fs';
import { createRequire } from 'node:module';
const req = createRequire((process.argv[3] || process.env.PW_DIR || '/tmp/g1tel-pw') + '/x.js');
const { chromium } = req('playwright-core');
const HTML = fs.readFileSync(process.argv[2], 'utf8');
let bien = 0, mal = 0;
const si = (que, ok, mas) => { console.log((ok ? 'BIEN  ' : 'MAL   ') + que + (ok || !mas ? '' : '  (' + mas + ')')); ok ? bien++ : mal++; };
const dormir = ms => new Promise(r => setTimeout(r, ms));
const can = (t, a, x = {}) => Object.assign({ id: 'i' + t, t, a, d: 'Disco', pv: '' }, x);

const R = {          // lo que la rocola de mentira contesta
  estado: null, caida: {}, vez: 0, pedidas: [], sp: () => ({ estado: 'corta', aviso: '', lista: [] }), local: () => [], poner: () => ({ resultado: { ok: true, t: 'X' } }),
};
function estadoBase() {
  const s = { t: 'Cielito Lindo', a: 'Los Panchos', de: 'telefono', cv: '', pv: '' };
  return {
    nombre: 'Rocola', suena: { hay: true, titulo: 'Cielito Lindo', artista: 'Los Panchos', deLaCasa: false }, spotify: { encendida: false, disponible: false },
    volumen: { pct: 60, mudo: false }, noche: { on: false, textoDesde: '23:00', desde: 46, min: 50, max: 90, pct: 80, prueba: 0 },
    sistema: { resumen: 'al dia', texto: '', fraccion: -1, detalle: '' }, bitacora: { fase: '', texto: '' }, diagnostico: { fase: '', texto: '' }, reabrir: { posible: true, texto: '', motivo: '' }, version: '59',
    pedir: { on: true, creditos: 0, suena: s, cola: [{ k: 1, t: 'Uno', a: 'A', de: 'cliente', cv: '', pv: '' }, { k: 2, t: 'Dos', a: 'B', de: 'telefono', cv: '', pv: '' }], mas: 0, regresa: true, motivoRegresa: '', salta: true, motivoSalta: '',
      spotify: { ok: true, aviso: '' }, deshacer: { hay: false, t: '', seg: 0 }, tope: 6, inf: { on: false, animo: 0, aviso: '', sigue: '' } },
    ideas: { avisos: [], fila: { creditos: 0, suena: { t: s.t, a: s.a, de: s.de, cv: '', pos: -1, dur: -1 }, sigue: [], mas: 0 }, diario: { hoy: '21-12', noches: [] },
      pantalla: { libre: false, motivo: 'Solo se ve cuando la rocola está libre.' } },
  };
}
const nav = await chromium.launch({ executablePath: '/usr/bin/google-chrome', args: ['--no-sandbox'] });
async function abre(cambia) {
  R.estado = estadoBase(); R.caida = {}; R.pedidas = [];
  if (cambia) cambia(R.estado);
  const ctx = await nav.newContext({ viewport: { width: 390, height: 640 }, hasTouch: true, isMobile: true, serviceWorkers: 'block' });
  const p = await ctx.newPage(); p.errores = [];
  p.on('pageerror', e => p.errores.push(String(e)));
  await p.route('**/*', async rt => {
    const u = new URL(rt.request().url()), ruta = u.pathname.replace('/t/llave/', '');
    R.pedidas.push({ ruta, q: u.search, ms: Date.now(), m: rt.request().method() });
    if (ruta === '') return rt.fulfill({ contentType: 'text/html', body: HTML });
    if (R.caida[ruta]) return rt.abort('failed');
    const j = o => rt.fulfill({ contentType: 'application/json', body: JSON.stringify(o) });
    if (ruta === 'api/estado') return j(R.estado);
    if (ruta === 'api/pedir/buscar') {
      const q = u.searchParams.get('q'), n = ++R.vez;
      return j({ nombre: 'Rocola', busca: { q, local: R.local(n).map(x => Object.assign({}, x, { id: x.id + '-' + n })), spotify: (sp => Object.assign({}, sp, { lista: (sp.lista || []).map(x => Object.assign({}, x, { id: x.id + '-' + n })) }))(R.sp(n)) } });
    }
    if (ruta === 'api/pedir/poner') return j(R.poner(u));
    if (rt.request().method() === 'POST') return j(R.estado);
    if (ruta.startsWith('api/ajustes')) return j({ nombre: 'Rocola', aj: R.aj(ruta, u) });
    return rt.fulfill({ status: 404, body: '404' });
  });
  await p.goto('http://rocola.test/t/llave/');
  await p.waitForSelector('#app:not(.oculto)');
  return p;
}
const aviso = p => p.evaluate(() => { const a = document.getElementById('aviso'); const r = a.getBoundingClientRect(); return { ve: getComputedStyle(a).display !== 'none', tx: a.textContent, top: r.top, bot: r.bottom, alto: innerHeight }; });
const txt = (p, s) => p.evaluate(s => (document.querySelector(s) || {}).textContent || '', s);
async function busca(p, q) { await p.click('#pdPon'); await p.fill('#pdQ', q); }

// ---- b1: el aviso de error se ve aunque se haya bajado, y la lectura del estado no lo borra
{
  R.local = () => Array.from({ length: 14 }, (_, i) => can('Cancion ' + i, 'Artista'));
  R.sp = () => ({ estado: 'corta', aviso: '', lista: [] });
  R.poner = () => ({ error: 'Esa ya va seguida.' });
  const p = await abre(); await busca(p, 'can'); await p.waitForSelector('#pdRes button');
  await p.evaluate(() => window.scrollTo(0, 99999));
  await p.locator('#pdRes button[data-pid]').last().click(); await dormir(3200);   // (pasa una lectura del estado: cada 2,5 s)
  const a = await aviso(p);
  si('b1: «Esa ya va seguida» sigue a la vista 3 s despues y con la lista bajada', a.ve && a.tx === 'Esa ya va seguida.' && a.top >= 0 && a.bot <= a.alto, JSON.stringify(a));
  await dormir(2500); si('b1: a los 5 s se quita solo', !(await aviso(p)).ve);
  R.caida['api/estado'] = true; await dormir(5600);
  const c = await aviso(p); si('b1: sin rocola sigue saliendo «No encuentro la rocola»', c.ve && c.tx.startsWith('No encuentro'), c.tx);
  R.caida = {}; await dormir(3000); si('b1: y se quita cuando vuelve', !(await aviso(p)).ve);
  await p.context().close();
}
// ---- b2 y b3: sin WiFi no se dice que si se hizo, y saltar, quitar y el volumen avisan
{
  const p = await abre();
  R.caida['api/pedir/infinito'] = R.caida['api/pedir/saltar'] = R.caida['api/pedir/quitar'] = R.caida['api/volumen'] = true;
  await p.click('#pdInfB'); await dormir(600);
  const nota = await p.evaluate(() => document.getElementById('pdNota').className + '|' + document.getElementById('pdNotaT').textContent);
  let a = await aviso(p);
  si('b2: «Infinito» sin WiFi dice que no llego y no «encendido»', a.ve && a.tx.startsWith('No llegó') && !/oculto/.test(nota) === false, a.tx + ' / ' + nota);
  for (const [sel, que] of [['#pdSal', 'Saltar'], ['#vMas', 'Subir volumen']]) {
    await p.evaluate(() => { document.getElementById('aviso').style.display = 'none'; });
    await p.click(sel); await dormir(600); a = await aviso(p); si('b3: «' + que + '» sin WiFi avisa', a.ve && a.tx.startsWith('No llegó'), a.tx);
  }
  await p.click('#pdCol'); await p.waitForSelector('#vCola .pdr');
  await p.evaluate(() => { document.getElementById('aviso').style.display = 'none'; });
  await p.evaluate(() => { document.querySelector('#pdLista .pdacc .pdq').click(); });
  await dormir(700); a = await aviso(p);
  si('b3: «Quitar» sin WiFi avisa y el renglon vuelve', a.ve && a.tx.startsWith('No llegó') && await p.evaluate(() => document.querySelectorAll('#pdLista .pdr').length === 2 && !document.querySelector('#pdLista .pdr.va')), a.tx);
  si('b2 y b3: la orden no se repite sola', R.pedidas.filter(x => x.ruta === 'api/pedir/saltar').length === 1);
  await p.context().close();
}
// ---- uso-12 y b4: se vuelve a preguntar a los 0,3, 0,5 y 0,8 s; la lista no se vuelve a escribir y los numeros de los botones se renuevan
{
  R.local = () => [can('Local', 'A')];
  let desde = 0;
  R.sp = () => (Date.now() - desde < 2500 ? { estado: 'buscando', aviso: '', lista: [] } : { estado: 'ok', aviso: '', lista: [can('De Spotify', 'B')] });
  R.poner = () => ({ resultado: { ok: true, t: 'Local' } });
  const p = await abre(); await p.click('#pdPon'); await dormir(100);
  si('spotify-5: al abrir «Poner una» se pide la busqueda vacia (la rocola abre la conexion)', R.pedidas.some(x => x.ruta === 'api/pedir/buscar' && x.q === '?q='));
  R.pedidas.length = 0; desde = Date.now(); await p.fill('#pdQ', 'loc'); await p.waitForSelector('#pdRes button');
  await p.click('#pdRes button[data-pid]'); await dormir(100);
  await p.evaluate(() => { window.__b = document.querySelector('#pdRes button'); });
  await dormir(1700);
  const e = await p.evaluate(() => { const b = document.querySelector('#pdRes button'); return { t: b.textContent, mismo: b === window.__b, pid: b.getAttribute('data-pid') }; });
  si('b4: «Puesta ✓» se queda mientras se busca en Spotify (el mismo boton)', e.t === 'Puesta ✓' && e.mismo, JSON.stringify(e));
  si('b4: el numero del boton se renueva con cada respuesta', e.pid === 'iLocal-' + R.vez, e.pid + ' / ' + R.vez);
  await p.waitForSelector('#pdSp button[data-pid]', { timeout: 6000 }); const llego = Date.now() - desde;
  const t = R.pedidas.filter(x => x.ruta === 'api/pedir/buscar').map(x => x.ms), h = t.slice(1).map((v, i) => v - t[i]);
  const cerca = (v, w) => v >= w - 30 && v < w + 250;
  si('uso-12: preguntas separadas 0,3, 0,5, 0,8 y 1,5 s: ' + h.join(', ') + ' ms (lo de Spotify salio a ' + llego + ' ms de escribir)', cerca(h[0], 300) && cerca(h[1], 500) && cerca(h[2], 800) && (h.length < 4 || cerca(h[3], 1500)), h.join(','));
  si('b4: la marca ✓ sigue al final', await txt(p, '#pdRes button') === 'Puesta ✓');
  await p.context().close();
}
// ---- b8: Spotify no contesta nunca: aviso y «Buscar otra vez»
{
  R.local = () => []; R.sp = () => ({ estado: 'buscando', aviso: '', lista: [] });
  const p = await abre(); await busca(p, 'lento'); await dormir(13500);
  const t = await txt(p, '#pdSp'); const n = R.pedidas.filter(x => x.ruta === 'api/pedir/buscar' && x.q.includes('lento')).length;
  si('b8: a los 12 s deja de preguntar y lo dice (' + n + ' preguntas)', /Spotify no contesta ahora/.test(t) && /Buscar otra vez/.test(t) && !/Buscando/.test(t) && n === 11, t + ' ' + n);
  R.pedidas.length = 0; R.sp = () => ({ estado: 'ok', aviso: '', lista: [can('Ya', 'B')] });
  await p.click('#pdSp button[data-otra]'); await p.waitForSelector('#pdSp button[data-pid]');
  si('b8: «Buscar otra vez» pregunta de nuevo (con otra=1) y sale', R.pedidas.some(x => x.q.includes('otra=1')));
  await p.context().close();
}
// ---- b5 y b6: el encargado no ve lo que no puede usar y deslizar no deja la cancion corrida
{
  R.local = () => [can('Local', 'A')]; R.sp = () => ({ estado: 'corta', aviso: '', lista: [] });
  const desliza = p => p.evaluate(() => {
    const r = document.querySelector('#pdLista .pdr'), b = r.getBoundingClientRect(), y = b.top + 20;
    const t = x => new Touch({ identifier: 1, target: r, clientX: x, clientY: y });
    const ev = (tipo, x) => r.dispatchEvent(new TouchEvent(tipo, { bubbles: true, cancelable: true, touches: tipo === 'touchend' ? [] : [t(x)], changedTouches: [t(x)] }));
    ev('touchstart', 300); ev('touchmove', 250); ev('touchmove', 100); ev('touchend', 100); return r.style.transform;
  });
  for (const enc of [false, true]) {
    const p = await abre(e => { if (enc) { e.t55tel = { rol: 'encargado' }; delete e.ideas; delete e.pedir.inf; } e.pedir.deshacer = { hay: true, t: 'Algo', seg: 5 }; });
    await p.click('#pdCol'); await p.waitForSelector('#vCola .pdr');
    const ver = await p.evaluate(() => ({ undo: getComputedStyle(document.getElementById('pdUndo')).display !== 'none', ayuda: [...document.querySelectorAll('#vCola p')].filter(x => x.offsetParent).map(x => x.textContent).join('|') }));
    await desliza(p); await dormir(700);
    const tr = await p.evaluate(() => document.querySelector('#pdLista .pdr') ? document.querySelector('#pdLista .pdr').style.transform : '');
    const pidio = R.pedidas.some(x => x.ruta === 'api/pedir/quitar');
    if (enc) {
      si('b5: el encargado desliza y la cancion no se corre ni se pide quitar', (tr === '' || tr === 'none') && !pidio, tr + ' ' + pidio);
      si('b6: el encargado no ve «Deshacer» ni la ayuda de quitar deslizando', !ver.undo && !/Desliza/.test(ver.ayuda) && /dueño/.test(ver.ayuda), JSON.stringify(ver));
      await p.click('#vCola [data-atras]'); await busca(p, 'loc'); await p.waitForSelector('#pdRes button');
      await p.evaluate(() => { const b = document.createElement('button'); b.className = 'pdmas du-e'; b.id = 'px'; document.querySelector('#pdRes .pdi').appendChild(b); });
      si('b6: el encargado no ve el «⋯» de Esconder', await p.evaluate(() => getComputedStyle(document.getElementById('px')).display === 'none'));
    } else {
      si('b5: el dueno sigue quitando al deslizar, y ve «Deshacer» y su ayuda', pidio && ver.undo && /Desliza/.test(ver.ayuda) && !/teléfono del dueño/.test(ver.ayuda), JSON.stringify(ver) + pidio);
    }
    await p.context().close();
  }
}
// ---- (los puntos que siguen se agregan aqui abajo)
await nav.close();
console.log(bien + ' bien y ' + mal + ' mal');
process.exit(mal ? 1 : 0);
