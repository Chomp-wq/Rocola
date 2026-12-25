// LOS DEDOS EN EL REPRODUCTOR GRANDE Y EN LA FILA (25-12-2026): dobles toques, regresar a media accion, arrastrar mientras la fila cambia, otro dedo,
// los avisos, la letra, el segundo, un telefono atorado o con la hora corregida. Contra la rocola de mentira (falso.mjs). Cada caso con su propia rocola y su puerto, cuatro a la vez (~40 s).
//   NODE_PATH=$(npm root -g) node dedos.mjs [PUERTO=19600] [solo los casos que digan esto]
import { createRequire } from 'module';
import fs from 'fs';
import { servidor, nuevaRocola } from './falso.mjs';
const { chromium } = createRequire(import.meta.url)('playwright');
const P0 = +process.argv[2] || 19600, SOLO = process.argv[3] || '';
const espera = ms => new Promise(r => setTimeout(r, ms));
const nav = await chromium.launch({ executablePath: process.env.CHROME || (fs.existsSync('/usr/bin/google-chrome') ? '/usr/bin/google-chrome' : undefined), args: ['--no-sandbox'] });
let bien = 0, mal = 0;
const ok = (c, t, x) => { if (c) bien++; else { mal++; console.log('MAL  ' + t, x === undefined ? '' : JSON.stringify(x)); } };
const L = [['Persiana americana', 'Soda Stereo'], ['Matador', 'Los Fabulosos Cadillacs'], ['La célula que explota', 'Caifanes'], ['Afuera', 'Caifanes'], ['Rayando el sol', 'Maná'], ['Mi primer millón', 'Bacilos'], ['Oye mi amor', 'Maná'], ['Florecita rockera', 'Aterciopelados'], ['Trátame suavemente', 'Soda Stereo'], ['Eres', 'Café Tacvba'], ['No voy en tren', 'Charly García']];
const casos = [];
const caso = (n, o, f) => { if (n.includes(SOLO)) casos.push([n, o, f]); };
async function corre([n, o, f], puerto) {
  const R = nuevaRocola(); R.cola = L.map(([t, a], i) => ({ k: 300 + i, t, a, de: 'telefono', pv: 'p' + (3 + i * 7), cv: '', por: 'celular' })); R.c59.fiesta.on = o.fiesta ?? 1; R.c59.inf.on = 0; R.c59.avisos = []; R.c59.nuevo = 0; R.rojos = []; if (o.R) o.R(R);
  const srv = servidor(R); await new Promise(r => srv.listen(puerto, '127.0.0.1', r));
  const ctx = await nav.newContext({ viewport: { width: o.w || 390, height: o.h || 844 }, hasTouch: true, isMobile: true }), p = await ctx.newPage(), errores = [];
  p.on('pageerror', e => errores.push(e.message));
  if (o.html) await p.route(/\/t\/LLAVE\/$/, async r => { const x = await r.fetch(); await r.fulfill({ response: x, body: o.html(await x.text()) }); });
  try {
    await p.goto(`http://127.0.0.1:${puerto}/t/LLAVE/`); await p.waitForFunction(() => !/Conectando/.test(document.querySelector('#v').textContent)); await espera(300);
    const cdp = await ctx.newCDPSession(p);
    const T = (type, ...q) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: q.map(([x, y, id]) => ({ x, y, id: id || 0 })) });
    const h = {
      R, p, T, espera,
      lado: (s, i = 0) => p.evaluate(([s, i]) => { const e = document.querySelectorAll(s)[i]; if (!e) return null; const b = e.getBoundingClientRect(); return { x: b.x, y: b.y, w: b.width, h: b.height, cx: b.x + b.width / 2, cy: b.y + b.height / 2 }; }, [s, i]),
      en: async (x, y) => { await T('touchStart', [x, y]); await espera(30); await T('touchEnd'); },
      toca: async (s, i = 0) => { const b = await h.lado(s, i); if (!b) throw new Error('no esta ' + s); await h.en(b.cx, b.cy); return b; },
      vista: () => p.evaluate(() => { const t = document.querySelector('#tel'); return document.querySelector('#v').dataset.v.split('|')[0] + (document.querySelector('.rh') ? '/' + (document.querySelector('.r3 .s')?.dataset.v || 'tapa') : '') + (t.classList.contains('hj') ? '+' + document.querySelector('#hoja').dataset.h.split('|')[0] : ''); }),
      queHay: (x, y) => p.evaluate(([x, y]) => { const e = document.elementFromPoint(x, y), c = e && e.closest('[data-a]'); return c ? c.dataset.a : e && (e.id || e.className || e.tagName); }, [x, y]),
      atras: () => p.evaluate(() => history.back()),
      rep: async () => { await h.toca('#nav [data-v="fila"]'); await espera(450); await h.toca('#mini [data-a=rep]'); await espera(700); R.ordenes.length = 0; },
      jala: async (dy, pasos = 7, x = 150) => { const b = await h.lado('.rh'); await T('touchStart', [x, b.cy]); for (let i = 1; i <= pasos; i++) { await T('touchMove', [x, b.cy + dy * i / pasos]); await espera(10); } return b; },
      agarra: async (de, lug) => { const a = await h.lado('#lista .asa', de), dy = lug * 67; await T('touchStart', [a.cx, a.cy]); for (let i = 1; i <= 8; i++) { await T('touchMove', [a.cx, a.cy + dy * i / 8]); await espera(12); } return a; },
      corrido: () => p.evaluate(() => document.querySelector('#v').style.transform),
      nombres: () => R.cola.map(q => q.t.slice(0, 10)).join(' | ') };
    await f(h);
  } catch (e) { errores.push('caso: ' + e.message.split('\n')[0]); }
  ok(!errores.length, n + ': sin errores', errores);
  await ctx.close(); srv.close(); srv.closeAllConnections && srv.closeAllConnections();
}

// ---- dobles toques: el segundo no hace nada
for (const ms of [150, 250, 450]) for (const [w, h] of [[390, 844], [360, 640]]) {
  const d = `${ms} ms ${w}x${h}`, doble = async (c, s, i) => { c.R.ordenes.length = 0; const b = await c.toca(s, i); await espera(ms - 30); await c.en(b.cx, b.cy); await espera(650); };
  caso('doble toque en la barra ' + d, { w, h }, async c => { await c.toca('#nav [data-v="fila"]'); await espera(450); await doble(c, '#mini [data-a=rep]'); ok(await c.vista() == 'rep/fila' && !c.R.ordenes.length, 'la barra ' + d, [await c.vista(), c.R.ordenes]); });
  {
    caso('doble toque en la portada de Inicio ' + d, { w, h, fiesta: 0 }, async c => { await doble(c, '.tapa'); ok(await c.vista() == 'rep/fila' && !c.R.ordenes.length, 'la portada ' + d, [await c.vista(), c.R.ordenes]); });
    caso('doble toque en la flecha ' + d, { w, h }, async c => { await c.toca('.tapa'); await espera(700); await doble(c, '[data-a="rep-baja"]'); ok(await c.vista() == 'inicio', 'la flecha ' + d, await c.vista()); });
    caso('doble toque en Poner ' + d, { w, h }, async c => { await c.rep(); await doble(c, '.r3 [data-v=poner]'); ok(await c.vista() == 'buscar', 'Poner ' + d, await c.vista()); });
    caso('doble toque en Letra ' + d, { w, h }, async c => { await c.rep(); await doble(c, '.r3 [data-v=letra]'); ok(await c.vista() == 'rep/letra', 'Letra ' + d, await c.vista()); });
  }
}
// el telefono se atora justo despues del primer toque: el segundo se atiende tarde, pero cayo pronto
const atora = (c, ms) => c.p.evaluate(ms => { addEventListener('click', () => { if (window.__ya) return; window.__ya = 1; const t = performance.now(); while (performance.now() - t < ms); }); }, ms);
for (const at of [300, 750]) {
  const doble = async (c, s) => { c.R.ordenes.length = 0; const b = await c.lado(s); await atora(c, at); c.en(b.cx, b.cy); await espera(250); await c.en(b.cx, b.cy); await espera(1600); };
  caso('atorado, doble toque en Poner ' + at, {}, async c => { await c.rep(); await doble(c, '.r3 [data-v=poner]'); ok(await c.vista() == 'buscar', 'Poner, atorado ' + at, await c.vista()); });
  caso('atorado, doble toque en la barra ' + at, {}, async c => { await c.toca('#nav [data-v="fila"]'); await espera(800); await doble(c, '#mini [data-a=rep]'); ok(await c.vista() == 'rep/fila' && !c.R.ordenes.length, 'la barra, atorado ' + at, [await c.vista(), c.R.ordenes]); });
}
// y los toques de verdad si pasan
for (const ms of [380, 500]) caso('abrir y tocar una cancion a los ' + ms, {}, async c => { await c.toca('#nav [data-v="fila"]'); await espera(450); await c.toca('#mini [data-a=rep]'); await espera(ms - 40); const b = await c.lado('#lista .ca [data-a=opc-fila]', 1); await c.en(b.cx, b.cy); await espera(500); ok(/\+opc-fila/.test(await c.vista()), 'la abre', await c.vista()); });
caso('volver de Poner y pausar a los 650', {}, async c => { await c.rep(); await c.toca('.r3 [data-v=poner]'); await espera(700); c.R.ordenes.length = 0; await c.atras(); await espera(650); await c.toca('.rc [data-a=pausa]'); await espera(400); ok(c.R.ordenes.filter(o => /pausa/.test(o)).length == 1, 'pausa', c.R.ordenes); });
caso('saltar dos veces a proposito', {}, async c => { await c.rep(); await c.toca('.rc [data-a=saltar]'); await espera(1600); await c.toca('.rc [data-a=saltar]'); await espera(400); ok(c.R.ordenes.filter(o => /saltar/.test(o)).length == 2, 'dos saltos', c.R.ordenes); });
// la hora del telefono se corrige hacia atras: ni se queda sorda ni brinca el segundo
caso('la hora del telefono baja una hora', { html: t => t.replace('<script>', '<script>{const D0=Date.now.bind(Date);window.__salto=0;Date.now=()=>D0()+window.__salto}</script><script>'), R: R => { R.pos = 60; } }, async c => {
  const t0 = Date.now(), tm = setInterval(() => { c.R.pos = 60 + (Date.now() - t0) / 1000; }, 50); await c.rep(); await c.atras(); await espera(700); await c.p.evaluate(() => { window.__salto = -3600e3; });
  await c.toca('#nav [data-v="mas"]'); await espera(400); ok(await c.vista() == 'mas', 'hace caso', await c.vista()); await c.toca('#nav [data-v="fila"]'); await espera(500); await c.toca('#mini [data-a=rep]'); const v = [];
  for (let i = 0; i < 30; i++) { await espera(120); v.push(await c.p.evaluate(() => { const e = document.querySelector('.rb [data-tp]'); if (!e) return null; const [m, s] = e.textContent.split(':'); return m * 60 + +s; })); }
  clearInterval(tm); const q = v.filter(x => x != null); ok(q.length > 9 && q.every(x => x > 58 && x < 75), 'el segundo no brinca', v); });
// al seguir una de Spotify que tarda en volver («espera»): el segundo y la letra no caminan
caso('Spotify tarda en volver', { R: R => { R.pos = 60; R.oye = 58; R.c59.espera = 1; } }, async c => { await c.rep(); await c.toca('.r3 [data-v=letra]'); const v = []; for (let i = 0; i < 24; i++) { await espera(120); v.push(await c.p.evaluate(() => document.querySelector('.rb [data-tp]').textContent + '|' + (document.querySelector('#letra .ver.s') || {}).textContent)); } ok(new Set(v.filter(x => !/undefined/.test(x))).size == 1, 'quietos', v); });
// ---- las barras de los ajustes
const barra = async (c, s, de, a) => { await c.p.evaluate(s => document.querySelector(s).scrollIntoView({ block: 'center' }), s); await espera(100); const b = await c.lado(s); await c.T('touchStart', [b.x + b.w * de, b.cy]); for (let i = 1; i <= 8; i++) { await c.T('touchMove', [b.x + b.w * (de + (a - de) * i / 8), b.cy]); await espera(12); } };
const sonido = async c => { await c.toca('#nav [data-v="ajustes"]'); await espera(600); await c.p.evaluate(() => document.querySelector('[data-v=sonido]').click()); await espera(700); c.R.ordenes.length = 0; await barra(c, '[data-bar=aj]', .2, .8); };
caso('una barra de Ajustes a medias y regresar', {}, async c => { await sonido(c); await c.atras(); await espera(300); await c.T('touchEnd'); await espera(600); ok(!c.R.ordenes.some(o => /ajustes\/pon/.test(o)), 'no manda nada', c.R.ordenes); });
caso('una barra de Ajustes que cancela el telefono', {}, async c => { await sonido(c); await c.T('touchCancel'); await espera(600); ok(!c.R.ordenes.some(o => /ajustes\/pon/.test(o)), 'no manda nada', c.R.ordenes); });
caso('una barra de Ajustes soltada', {}, async c => { await sonido(c); await c.T('touchEnd'); await espera(600); ok(c.R.ordenes.filter(o => /ajustes\/pon/.test(o)).length == 1, 'manda una', c.R.ordenes); });
// ---- la letra sola (el encargado, y con la clave apagada) y el aviso debajo de la franja roja
const enVista = c => c.p.evaluate(() => { const l = (document.querySelector('#rl') || document.querySelector('#v')).getBoundingClientRect(), s = document.querySelector('#letra .ver.s'); if (!s) return 'ninguno'; const b = s.getBoundingClientRect(); return b.top >= l.top - 1 && b.bottom <= l.bottom + 1 ? 'si' : [s.textContent, b.top, l.bottom]; });
caso('el encargado abre la letra', { R: R => { R.rol = 'encargado'; R.pos = 121.2; } }, async c => { await c.toca('[data-a=ve][data-v=letra]'); await espera(1300); ok(await enVista(c) == 'si', 'su renglon a la vista', await enVista(c)); });
caso('la letra con la clave apagada', { R: R => { R.pos = 121.2; }, html: t => t.replace('esc:1,rep:1', 'esc:1,rep:0') }, async c => { await c.toca('[data-v=letra]'); await espera(1300); ok(await enVista(c) == 'si', 'su renglon a la vista', await enVista(c)); });
for (const [n, va, bt] of [['Inicio', async () => {}, '.con [data-a=saltar]'], ['una hoja', async c => { await c.p.evaluate(() => document.querySelector('#v [data-a=hoja][data-v=noche]').scrollIntoView({ block: 'center' })); await c.toca('#v [data-a=hoja][data-v=noche]'); await espera(500); }, '#hoja [data-a=noche]']]) caso('sin red, el aviso en ' + n, { fiesta: 0 }, async c => { await va(c); c.R.caida = true; await c.toca(bt); await espera(3600);
  const t = await c.p.evaluate(() => { const q = document.querySelector('#sin').getBoundingClientRect(), t = document.createRange(); t.selectNodeContents(document.querySelector('#av .e')); return [q.height, Array.from(t.getClientRects()).filter(l => l.top < q.bottom - 2 && l.bottom > q.top).length]; }); ok(t[0] > 9 && !t[1], 'se lee entero', t); });
// la hoja que sale sola justo mientras baja el reproductor
caso('una hoja sale sola mientras baja', { html: t => t.replace('setInterval(latido,500)', 'window.__lat=[];setInterval(()=>{window.__lat.push(Date.now());latido()},500)') }, async c => {
  await c.rep(); await espera(300); await c.p.evaluate(() => { const f = window.fetch; window.__pet = 0; window.fetch = async (...a) => { const r = await f(...a); if (/api\/estado/.test(a[0])) window.__pet = Date.now(); return r; }; });
  await c.p.waitForFunction(() => window.__pet, null, { polling: 5 }); c.R.mon = { on: true, seg: 15, titulo: '¿Se ve bien?', texto: 'x' }; const p0 = await c.p.evaluate(() => window.__pet); await c.p.waitForFunction(x => window.__pet != x, p0, { polling: 5 });
  await c.p.evaluate(() => new Promise(r => { const u = window.__lat[window.__lat.length - 1]; setTimeout(() => { document.querySelector('[data-a="rep-baja"]').click(); r(); }, Math.max(0, u + 410 - Date.now())); }));
  await espera(1200); c.R.mon = { on: false }; if (/\+mon/.test(await c.vista())) await c.toca('#hoja [data-a=mon]'); await espera(3500); ok(await c.p.evaluate(() => document.querySelector('#v').getBoundingClientRect().top < innerHeight - 5), 'la pagina se ve al contestarla', await c.corrido()); });
// ---- regresar del telefono a media accion
caso('regresar mientras baja con la flecha', {}, async c => { await c.rep(); await c.toca('[data-a="rep-baja"]'); await espera(60); await c.atras(); await espera(700); ok(await c.vista() == 'fila', 'queda en La fila', await c.vista()); ok(await c.corrido() == '', 'nada corrido'); });
caso('regresar mientras baja jalado', {}, async c => { await c.rep(); await c.jala(175); await c.T('touchEnd'); await espera(60); await c.atras(); await espera(700); ok(await c.vista() == 'fila', 'queda en La fila', await c.vista()); });
caso('Poner mientras baja', {}, async c => { await c.rep(); await c.toca('[data-a="rep-baja"]'); await espera(20); await c.p.evaluate(() => document.querySelector('.r3 [data-v=poner]').click()); await espera(800); ok(await c.vista() == 'fila', 'queda en La fila', await c.vista()); });
caso('regresar con el dedo jalando', {}, async c => { await c.rep(); const b = await c.jala(175); await c.atras(); await espera(250); await c.T('touchMove', [150, b.cy + 200]); await espera(60); await c.T('touchEnd'); await espera(600); ok(await c.vista() == 'fila' && await c.corrido() == '', 'La fila derecha', [await c.vista(), await c.corrido()]); });
caso('una hoja sale sola mientras se jala', {}, async c => { await c.rep(); const b = await c.jala(175); c.R.mon = { on: true, seg: 15, titulo: '¿Se ve bien?', texto: 'x' }; await espera(3400); await c.T('touchMove', [150, b.cy + 190]); await c.T('touchEnd'); await espera(400); ok(await c.corrido() == '', 'el reproductor derecho', [await c.vista(), await c.corrido()]); });
caso('abrir y cerrar rapido', {}, async c => { await c.toca('#nav [data-v="fila"]'); await espera(450); for (let i = 0; i < 8; i++) { await c.toca('#mini [data-a=rep]'); await espera(400); await c.toca('[data-a="rep-baja"]'); await espera(620); } ok(await c.vista() == 'fila' && !c.R.ordenes.length, 'queda en La fila', [await c.vista(), c.R.ordenes]); });
caso('jalon corto y rapido', {}, async c => { await c.rep(); await c.jala(70, 4); await c.T('touchEnd'); await espera(700); ok(await c.vista() == 'fila', 'cierra', await c.vista()); });
caso('jalon corto y lento', {}, async c => { await c.rep(); const b = await c.lado('.rh'); await c.T('touchStart', [150, b.cy]); for (let i = 1; i <= 8; i++) { await c.T('touchMove', [150, b.cy + i * 8]); await espera(50); } await c.T('touchEnd'); await espera(600); ok(await c.vista() == 'rep/fila' && await c.corrido() == '', 'se queda', await c.vista()); });
caso('jalar desde la portada grande', {}, async c => { await c.rep(); await c.toca('.r3 [data-v=fila]'); await espera(600); ok(await c.vista() == 'rep/tapa', 'la portada', await c.vista()); const b = await c.lado('.rg'); await c.T('touchStart', [b.cx, b.cy]); for (let i = 1; i <= 8; i++) { await c.T('touchMove', [b.cx, b.cy + i * 25]); await espera(12); } await c.T('touchEnd'); await espera(700); ok(await c.vista() == 'fila', 'cierra', await c.vista()); });
// ---- otro dedo
const otro = tipo => `(()=>{document.dispatchEvent(new PointerEvent('${tipo}',{pointerId:77,bubbles:true}))})()`;
caso('otro dedo se levanta mientras se jala', {}, async c => { await c.rep(); await c.jala(126); await c.p.evaluate(otro('pointerup')); await espera(400); ok(await c.vista() == 'rep/fila' && await c.corrido() != '', 'sigue jalado', [await c.vista(), await c.corrido()]); await c.T('touchEnd'); await espera(700); ok(await c.vista() == 'fila', 'y al soltar cierra', await c.vista()); });
caso('otro dedo se levanta mientras se arrastra', {}, async c => { await c.rep(); await c.agarra(3, -2); await c.p.evaluate(otro('pointerup')); await espera(200); ok(!c.R.ordenes.length, 'no la suelta', c.R.ordenes); await c.T('touchEnd'); await espera(500); ok(/^Persiana.*\| Afuera \|/.test(c.nombres()), 'cae donde se dejo', c.nombres()); });
// ---- arrastrar mientras la fila cambia (en el reproductor y en la pestana La fila)
for (const [nom, abre] of [['reproductor', c => c.rep()], ['La fila', async c => { await c.toca('#nav [data-v="fila"]'); await espera(500); c.R.ordenes.length = 0; }]]) {
  const va = (t, de, lug, cambia, quiero, R) => caso(`${nom}: ${t}`, { R }, async c => { await abre(c); const a = await c.agarra(de, lug); await espera(120); cambia(c.R); await espera(3000); await c.T('touchMove', [a.cx, a.cy + lug * 67 + 1]); await espera(80); await c.T('touchEnd'); await espera(700); await quiero(c); });
  const orden = re => async c => ok(re.test(c.nombres()), 'el orden', c.nombres());
  va('la 4a al 2o y empieza la primera', 3, -2, R => { R.suena = R.cola.shift(); }, orden(/^Afuera \| Matador/));
  va('la 1a al 3o y quitan la 3a', 0, 2, R => { R.cola.splice(2, 1); }, orden(/^Matador \| Persiana a \| Afuera/));
  va('la 1a al 2o y quitan la 2a', 0, 1, R => { R.cola.splice(1, 1); }, orden(/^Persiana a \| La célula/));
  va('entra una hasta arriba', 3, -2, R => { R.cola.unshift({ k: 777, t: 'NUEVA', a: 'x', de: 'cliente', pv: '', cv: '', por: 'moneda' }); }, orden(/^NUEVA \| Persiana a \| Afuera \| Matador/));
  va('la que se lleva empieza a sonar', 0, 2, R => { R.suena = R.cola.shift(); }, async c => { ok(!c.R.ordenes.length, 'sin orden', c.R.ordenes); ok(/ya empezó a sonar/.test(await c.p.textContent('#av')), 'lo dice', await c.p.textContent('#av')); });
  va('quitan la que se lleva', 1, 2, R => { R.cola.splice(1, 1); }, async c => ok(/ya no está en la fila/.test(await c.p.textContent('#av')) && !c.R.ordenes.length, 'lo dice', await c.p.textContent('#av')));
  va('se acaban las demas', 1, 1, R => { R.cola = [R.cola[1]]; }, async c => ok(c.R.cola.length == 1 && !c.R.ordenes.length, 'nada', c.R.ordenes), R => { R.cola.length = 3; });
}
// ---- los avisos no tapan la flecha ni los botones
for (const [w, h] of [[390, 844], [360, 640], [320, 568], [780, 360], [568, 320]]) caso(`el aviso ${w}x${h}`, { w, h, fiesta: 0 }, async c => {
  await c.toca('.tapa'); await espera(700); await c.toca('.rc [data-a=pausa]'); await espera(450);
  const a = await c.lado('#av'); ok(a && a.h > 20 && a.x >= 0 && a.x + a.w <= w + .5 && a.y >= 0 && a.y + a.h <= h, 'el aviso cabe', a);
  for (const s of ['[data-a="rep-baja"]', '.rc [data-a=pausa]', '.r3 [data-v=letra]', '.r3 [data-v=poner]']) { const b = await c.lado(s), q = await c.queHay(b.cx, b.cy); ok(q == (/rep-baja/.test(s) ? 'rep-baja' : /pausa/.test(s) ? 'pausa' : /letra/.test(s) ? 'rep-ve' : 'poner-ir'), 'libre ' + s, q); }
  await c.toca('[data-a="rep-baja"]'); await espera(700); ok(await c.vista() == 'inicio', 'la flecha cierra con el aviso puesto', await c.vista()); });
// ---- la letra
const conLetra = o => Object.assign({ R: R => { R.pos = 122; } }, o);   // (la letra de falso.mjs: un renglon cada 8 s)
const seVe = c => c.p.evaluate(() => { const l = document.querySelector('#rl').getBoundingClientRect(), s = document.querySelector('#letra .ver.s'); if (!s) return 'ninguno'; const b = s.getBoundingClientRect(); return b.top >= l.top - 1 && b.bottom <= l.bottom + 1 ? 'si' : [s.textContent, b.top, l.top, l.bottom]; });
caso('la letra al volver de Poner', conLetra(), async c => { await c.rep(); await c.toca('.r3 [data-v=letra]'); await espera(900); ok(await seVe(c) == 'si', 'se ve', await seVe(c)); await c.toca('.r3 [data-v=poner]'); await espera(500); await c.atras(); await espera(500); ok(await seVe(c) == 'si', 'y al volver tambien', await seVe(c)); });
caso('la letra al girar', conLetra(), async c => { await c.rep(); await c.toca('.r3 [data-v=letra]'); await espera(900); await c.p.setViewportSize({ width: 844, height: 390 }); await espera(500); ok(await seVe(c) == 'si', 'acostado', await seVe(c)); await c.p.setViewportSize({ width: 390, height: 844 }); await espera(500); ok(await seVe(c) == 'si', 'parado', await seVe(c)); });
caso('la letra va con lo que se oye', { R: R => { R.pos = 122; R.oye = 113; } }, async c => { await c.rep(); await c.toca('.r3 [data-v=letra]'); await espera(800); const t = await c.p.textContent('#letra .ver.s'); ok(/número 14 /.test(t), 'el renglon del 113, no el del 122', t); });
// ---- la fila se queda donde estaba; la clave apagada; muchos artistas; el segundo
caso('la fila al volver de Poner', {}, async c => { await c.rep(); await c.p.evaluate(() => { document.querySelector('#rl').scrollTop = 200; }); await c.toca('.r3 [data-v=poner]'); await espera(500); await c.atras(); await espera(500); const y = () => c.p.evaluate(() => Math.round(document.querySelector('#rl').scrollTop)); ok(Math.abs(await y() - 200) < 3, 'de Poner', await y()); await c.toca('.r3 [data-v=letra]'); await espera(600); await c.toca('.r3 [data-v=fila]'); await espera(300); ok(Math.abs(await y() - 200) < 3, 'de la letra', await y()); });
caso('con la clave apagada', { html: t => t.replace('esc:1,rep:1', 'esc:1,rep:0') }, async c => { await c.toca('#nav [data-v="fila"]'); await espera(450); ok(await c.p.getAttribute('#mini [data-a=rep]', 'aria-label') == 'Ver lo que suena', 'lo que dice la barra'); await c.toca('#mini [data-a=rep]'); await espera(500); ok(await c.vista() == 'inicio', 'va a Inicio', await c.vista()); });
for (const [w, h, min] of [[320, 568, 130], [568, 320, 130], [360, 640, 190], [780, 360, 170]]) caso(`muchos artistas ${w}x${h}`, { w, h, R: R => { R.suena = Object.assign({}, R.suena, { t: 'Una canción con un nombre larguísimo que no se acaba nunca (Remasterizada en vivo desde el estadio)', a: 'Artista Uno, Artista Dos, Artista Tres, Artista Cuatro, Artista Cinco, Artista Seis, Artista Siete, Artista Ocho, Artista Nueve' }); } }, async c => { await c.toca('.tapa'); await espera(700); await c.toca('.r3 [data-v=fila]'); await espera(600); const b = await c.lado('.rg .po'); ok(b.w >= min, 'la portada no se encoge', b.w); });
caso('el segundo no brinca ni se regresa', { R: R => { R.pos = 60; } }, async c => {
  await c.rep(); let t0 = Date.now(); const viejo = []; const tm = setInterval(() => { c.R.pos = 60.4 + (Date.now() - t0) / 1000 + (Math.floor((Date.now() - t0) / 2500) % 2 ? .8 : -.5); }, 50);
  let an = null; for (let i = 0; i < 90; i++) { const s = await c.p.evaluate(() => { const [m, s] = document.querySelector('.rb [data-tp]').textContent.split(':'); return m * 60 + +s; }); if (an != null && (s < an || s > an + 1)) viejo.push([an, s]); an = s; await espera(100); }
  clearInterval(tm); ok(!viejo.length, 'camina de uno en uno', viejo); });
caso('al acabar la cancion el nombre nuevo sale pronto', { R: R => { R.pos = 215; R.dur = 221; } }, async c => { await c.rep(); await espera(4300); c.R.suena = c.R.cola.shift(); c.R.pos = 0; const t = Date.now(); let v = -1; while (Date.now() - t < 4000) { if (/Persiana/.test(await c.p.textContent('.rh'))) { v = Date.now() - t; break; } await espera(40); } ok(v >= 0 && v < 1700, 'antes de 1,7 s', v); });

const t0 = Date.now(); let sig = 0;
await Promise.all([0, 1, 2, 3, 4].map(async k => { while (sig < casos.length) { const i = sig++; await corre(casos[i], P0 + i); } }));
await nav.close();
console.log(`${bien} bien, ${mal} mal (${casos.length} casos, ${Math.round((Date.now() - t0) / 1000)} s)`);
process.exit(mal ? 1 : 0);
