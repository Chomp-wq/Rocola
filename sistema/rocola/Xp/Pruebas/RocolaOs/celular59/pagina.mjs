// La pagina del celular en un Chrome de verdad, con dedos, contra la rocola de mentira (falso.mjs).
//   node pagina.mjs [PUERTO] [CARPETA_DE_FOTOS]   (PW_DIR: carpeta con playwright-core; CHROME: el navegador)
import { createRequire } from 'node:module';
import fs from 'node:fs';
import { servidor, nuevaRocola, MALO, LARGO } from './falso.mjs';
const require = createRequire((process.env.PW_DIR || '/tmp/g1tel-pw') + '/x.js');
const { chromium } = require('playwright-core');
const PUERTO = +process.argv[2] || 19470, FOTOS = process.argv[3] || '';
if (FOTOS) fs.mkdirSync(FOTOS, { recursive: true });
let bien = 0, mal = 0;
const ok = (c, t) => { if (c) bien++; else { mal++; console.log('MAL  ' + t); } };
const espera = ms => new Promise(r => setTimeout(r, ms));

let R = nuevaRocola();
let srv = servidor(R);
await new Promise(r => srv.listen(PUERTO, '127.0.0.1', r));
const nav = await chromium.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome', args: ['--no-sandbox'] });
const URL_ = `http://127.0.0.1:${PUERTO}/t/LLAVE/`;

async function abre(ancho, alto, cambia) {
  // la misma rocola de mentira, puesta como nueva
  const n = nuevaRocola(); if (cambia) cambia(n); for (const k of Object.keys(R)) delete R[k]; Object.assign(R, n);
  const ctx = await nav.newContext({ viewport: { width: ancho, height: alto }, hasTouch: true, isMobile: true, deviceScaleFactor: 1 });
  const p = await ctx.newPage();
  p.errores = [];
  p.on('pageerror', e => p.errores.push(e.message + ' @ ' + String(e.stack).split('\n').slice(1, 3).join(' ')));
  p.on('console', m => { if (m.type() == 'error' && !/Failed to load resource/.test(m.text())) p.errores.push(m.text()); });
  await p.goto(URL_);
  await p.waitForSelector('#v .tit, #v h1', { timeout: 20000 });
  await p.waitForFunction(() => !/Conectando/.test(document.querySelector('#v').textContent), null, { timeout: 20000 });
  p.cdp = await ctx.newCDPSession(p);
  return p;
}
const cierra = async p => { ok(!p.errores.length, 'errores en la pagina: ' + p.errores.slice(0, 3).join(' | ')); ok(!(await p.evaluate(() => window.__mal)), 'un nombre con comillas o < > se metio como codigo'); await p.context().close(); };
const toca = async (p, sel) => { await p.locator(sel).first().click({ timeout: 6000 }); await espera(120); };
const vistaDe = p => p.evaluate(() => document.querySelector('#v').dataset.v.split('|')[0]);
const hojaDe = p => p.evaluate(() => document.querySelector('#tel').classList.contains('hj') ? document.querySelector('#hoja').dataset.h.split('|')[0] : '');
const atras = async p => { await p.evaluate(() => history.back()); await espera(500); };
async function mandado(p, re, que) { for (let i = 0; i < 40; i++) { if (R.ordenes.some(o => re.test(o))) { bien++; return true; } await espera(100); } mal++; console.log('MAL  ' + que + ': no llego ' + re + '; llego: ' + R.ordenes.slice(-4).join(' , ')); return false; }
const nada = () => { R.ordenes.length = 0; };

// nada se sale, todo lo que se toca mide 44 y ninguna letra baja de 13
async function revisa(p, nombre) {
  const r = await p.evaluate(() => {
    const W = innerWidth, mal = [];
    const v = document.querySelector('#v');
    if (v.scrollWidth > v.clientWidth + 1) mal.push('se sale a lo ancho (' + v.scrollWidth + '>' + v.clientWidth + ')');
    const visible = e => { const s = getComputedStyle(e); if (s.visibility == 'hidden' || s.display == 'none') return false; return e.getClientRects().length > 0; };
    const hoja = document.querySelector('#tel').classList.contains('hj');
    const raices = hoja ? ['#hoja'] : ['#v', '#mini', '#nav'];
    for (const sel of raices) {
      const raiz = document.querySelector(sel); if (!visible(raiz)) continue;
      raiz.querySelectorAll('button,a,input,[data-bar]').forEach(e => {
        if (!visible(e) || e.type == 'file') return;
        const b = e.getBoundingClientRect(); if (!b.width) return;
        // un campo dentro de su etiqueta: se toca la etiqueta entera
        const c = e.tagName == 'INPUT' && e.closest('label') ? e.closest('label').getBoundingClientRect() : b;
        if (c.width < 43.5 || c.height < 43.5) mal.push('chico: ' + (e.getAttribute('aria-label') || e.textContent.trim().slice(0, 25) || e.outerHTML.slice(0, 60)) + ' ' + Math.round(c.width) + 'x' + Math.round(c.height));
        if (!e.closest('.pils') && !e.closest('.ca') && (b.right > W + 1 || b.left < -1)) mal.push('fuera: ' + e.textContent.trim().slice(0, 30) + ' ' + Math.round(b.left) + '..' + Math.round(b.right) + ' de ' + W + ' ' + e.outerHTML.slice(0, 80));
      });
      const it = document.createTreeWalker(raiz, NodeFilter.SHOW_TEXT); let n;
      while ((n = it.nextNode())) { const e = n.parentElement; if (!n.nodeValue.trim() || !visible(e) || e.closest('svg')) continue; const f = parseFloat(getComputedStyle(e).fontSize); if (f < 12.9) { mal.push('letra ' + f + ': ' + n.nodeValue.trim().slice(0, 30)); break; } }
    }
    return [...new Set(mal)];
  });
  ok(!r.length, `${nombre} (${p.viewportSize().width}x${p.viewportSize().height}): ${r.slice(0, 5).join(' ; ')}`);
  if (FOTOS && p.viewportSize().width == 390) { await espera(450); await p.screenshot({ path: `${FOTOS}/${nombre}.png` }); }
}
const punto = (x, y) => [{ x: Math.round(x), y: Math.round(y) }];
async function desliza(p, x0, y0, x1, y1, pasos = 12) {
  await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: punto(x0, y0) });
  for (let i = 1; i <= pasos; i++) { await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: punto(x0 + (x1 - x0) * i / pasos, y0 + (y1 - y0) * i / pasos) }); await espera(16); }
  await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  await espera(300);
}
const caja = (p, sel, n = 0) => p.locator(sel).nth(n).boundingBox();

// PARTE=vistas,rep,botones,resto (una o varias; sin ella, todo): para correrlas a la vez en puertos distintos
const va = x => !process.env.PARTE || process.env.PARTE.split(',').includes(x);
if (va('vistas')) {
// ---------------------------------------------------------------- todas las vistas, en los tres tamanos
for (const [w, h] of [[390, 844], [360, 640], [844, 390]]) {
  const p = await abre(w, h);
  await revisa(p, 'inicio');
  await p.evaluate(() => document.querySelector('#v').scrollTop = 9999); await revisa(p, 'inicio-abajo'); await p.evaluate(() => document.querySelector('#v').scrollTop = 0);
  await toca(p, '[aria-label="Letra"]'); await p.waitForSelector('#letra .ver.s', { timeout: 6000 }).catch(() => {}); ok(await p.locator('#letra .ver.s').count() == 1, 'letra: una linea encendida'); await revisa(p, 'letra'); await atras(p); ok(await vistaDe(p) == 'inicio', 'regresar de la letra');
  for (const [v, n] of [['fila', 'la-fila'], ['ajustes', 'ajustes'], ['mas', 'mas']]) { await toca(p, `#nav [data-v="${v}"]`); await revisa(p, n); await p.evaluate(() => document.querySelector('#v').scrollTop = 9999); await revisa(p, n + '-abajo'); }
  await toca(p, '#nav [data-v="inicio"]'); await espera(200); ok(await vistaDe(p) == 'inicio', 'volver a Inicio por la pestana');
  await toca(p, '#v .con [data-a="poner-ir"]'); await revisa(p, 'buscar-vacio'); await p.fill('#q', 'soda'); await p.waitForSelector('#v [data-k="rl0"]'); await revisa(p, 'buscar');
  await toca(p, '[data-a="tipo"][data-v="discos"]'); await p.waitForSelector('[data-a="disco"]'); await toca(p, '[data-a="disco"]'); await p.waitForSelector('[data-a="pon-disco"]'); await revisa(p, 'disco'); await atras(p); ok(await vistaDe(p) == 'buscar', 'regresar del disco al buscador');
  await toca(p, '[data-a="tipo"][data-v="artistas"]'); await toca(p, '[data-a="artista"]'); await p.waitForSelector('[data-k="m"]'); await revisa(p, 'artista'); await atras(p);
  await toca(p, '[data-a="tipo"][data-v="todo"]'); await toca(p, '[data-k="rl0"] [data-a="pt"]'); ok(await hojaDe(p) == 'pt', 'hoja de una cancion'); await revisa(p, 'hoja-cancion'); await atras(p); ok(await hojaDe(p) == '' && await vistaDe(p) == 'buscar', 'regresar cierra la hoja');
  await atras(p); ok(await vistaDe(p) == 'inicio', 'regresar del buscador');
  await toca(p, '#nav [data-v="ajustes"]');
  for (const s of ['sonido', 'billar', 'cielo', 'bocinas', 'archivos']) {
    await toca(p, `[data-a="sec"][data-v="${s}"]`); await p.waitForSelector('#v h1'); await revisa(p, 'ajustes-' + s); await p.evaluate(() => document.querySelector('#v').scrollTop = 9999); await revisa(p, 'ajustes-' + s + '-abajo'); await atras(p); ok(await vistaDe(p) == 'ajustes', 'regresar de ' + s);
  }
  await toca(p, '#nav [data-v="mas"]');
  for (const v of ['diario', 'semana', 'subir', 'revisar', 'escondidas', 'papelera', 'anuncios', 'pantalla', 'pasa', 'cambios', 'actualizar', 'reabrir', 'bitacora', 'diagnostico', 'recorrido', 'perfiles', 'encargados']) {
    await toca(p, `#v [data-v="${v}"]`); await espera(350); ok(await vistaDe(p) == v, 'no abre ' + v); await revisa(p, v); await p.evaluate(() => document.querySelector('#v').scrollTop = 9999); await revisa(p, v + '-abajo');
    await atras(p); ok(await vistaDe(p) == 'mas', 'regresar de ' + v);
  }
  await toca(p, '#nav [data-v="inicio"]'); await espera(200);
  for (const [sel, h_] of [['[data-a="hoja"][data-v="noche"]', 'noche'], ['[data-a="hoja"][data-v="fiesta"]', 'fiesta'], ['[data-a="hoja"][data-v="estano"]', 'estano']]) { await toca(p, sel); ok(await hojaDe(p) == h_, 'abre la hoja ' + h_); await espera(300); await revisa(p, 'hoja-' + h_); await atras(p); ok(await hojaDe(p) == '' && await vistaDe(p) == 'inicio', 'regresar cierra ' + h_); }
  await toca(p, '#nav [data-v="fila"]'); await toca(p, '[data-a="hoja"][data-v="empieza"]'); await revisa(p, 'hoja-empieza'); await atras(p);
  await toca(p, '[data-a="opc-fila"][data-i="1"]'); await revisa(p, 'hoja-fila'); await atras(p);
  await toca(p, '#nav [data-v="mas"]'); await toca(p, '[data-v="apagar"]'); await espera(300); await revisa(p, 'hoja-apagar'); await atras(p);
  await toca(p, '[data-a="ve"][data-v="pasa"]'); await toca(p, '[data-a="revisa"]'); await p.waitForSelector('[data-a="revisa-boton"]'); await revisa(p, 'hoja-revisa'); await atras(p); await toca(p, '[data-a="hoja"][data-v="algo"]'); await revisa(p, 'hoja-algo'); await atras(p);
  await cierra(p);
}

}
if (va('rep')) {
// ---------------------------------------------------------------- el reproductor grande (25-12-2026): se abre con la barra de abajo o la portada; letra, fila y poner
const pie = v => `#v .r3 [data-v="${v}"]`, tapaRep = p => p.evaluate(() => document.querySelector('.rh') ? [...document.querySelectorAll('.r3 .s')].map(e => e.dataset.v).join() || 'tapa' : 'cerrado');
for (const [w, h] of [[390, 844], [360, 640], [320, 568], [844, 390], [568, 320]]) {
  const p = await abre(w, h, R => { R.c59.fiesta.on = 1; });
  await toca(p, '#v .tapa'); await espera(400); ok(await vistaDe(p) == 'rep' && await tapaRep(p) == 'fila', 'tocar la portada abre el reproductor en la fila'); ok(!(await p.locator('#nav').isVisible()) && !(await p.locator('#mini').isVisible()), 'el reproductor ocupa toda la pantalla');
  const cabe = async n => { const r = await p.evaluate(() => { const v = document.querySelector('#v'), l = [...v.children].map(e => { const b = e.getBoundingClientRect(); return [e.className, b.left, b.top, b.right, b.bottom] }), m = []; const H = innerHeight;
      l.forEach((a, i) => { if (a[4] > H + 1 || a[2] < -1) m.push('se sale: ' + a); l.slice(i + 1).forEach(b => { if (a[1] < b[3] - 1 && b[1] < a[3] - 1 && a[2] < b[4] - 1 && b[2] < a[4] - 1) m.push('se encima: ' + a + ' con ' + b); }); });
      const rl = document.querySelector('#rl'); if (rl && rl.clientHeight < 100) m.push('la lista mide ' + rl.clientHeight); if (v.scrollHeight > v.clientHeight + 1) m.push('la pagina se desplaza'); return m; }); ok(!r.length, `reproductor ${n} (${w}x${h}): ` + r.slice(0, 3).join(' ; ')); };
  await revisa(p, 'rep-fila'); await cabe('fila');
  await toca(p, pie('letra')); await p.waitForSelector('#rl .ver.s', { timeout: 6000 }).catch(() => {}); await espera(900); ok(await tapaRep(p) == 'letra', 'la letra');
  ok(await p.evaluate(() => { const s = document.querySelector('#rl .ver.s'), l = document.querySelector('#rl'); if (!s) return false; const a = s.getBoundingClientRect(), b = l.getBoundingClientRect(); return a.top >= b.top - 2 && a.top < b.bottom - 20; }), `la linea que va se ve sin esperar (${w}x${h})`); await revisa(p, 'rep-letra'); await cabe('letra');
  await toca(p, pie('letra')); await espera(300); ok(await tapaRep(p) == 'tapa' && await p.locator('#v [data-bar="vol"]').count() == 1, 'tocar otra vez la letra ensena la portada grande y el volumen'); await revisa(p, 'rep-tapa'); await cabe('tapa');
  await toca(p, pie('fila')); ok(await tapaRep(p) == 'fila', 'y de ahi a la fila');
  nada(); await toca(p, '#v [data-a="pausa"]'); await mandado(p, /c59\/pausa\?on=1/, 'en la fiesta, el del centro pausa'); await espera(250); ok(/En pausa/.test(await p.locator('.rh').textContent()) && await p.locator('[aria-label="Seguir"]').count() == 1, 'y dice que esta en pausa'); await revisa(p, 'rep-pausa'); await cabe('en pausa');
  await espera(700); await toca(p, '#v [data-a="pausa"]'); await mandado(p, /c59\/pausa\?on=0/, 'otro toque: sigue');
  await toca(p, pie('poner')); ok(await vistaDe(p) == 'buscar', 'el de la derecha es para poner mas'); await atras(p); ok(await vistaDe(p) == 'rep' && await tapaRep(p) == 'fila', 'regresar del buscador vuelve al reproductor');
  await toca(p, '[data-a="opc-fila"][data-i="1"]'); ok(await hojaDe(p) == 'opc-fila', 'las opciones de una cancion'); await atras(p); ok(await vistaDe(p) == 'rep', 'cerrar la hoja no cierra el reproductor'); await espera(400);
  await toca(p, '[data-a="rep-baja"]'); await espera(600); ok(await vistaDe(p) == 'inicio' && await p.evaluate(() => !document.querySelector('#v').style.transform), 'la flecha lo cierra');
  await cierra(p);
}
{
  const p = await abre(390, 844, R => { for (let i = 0; i < 14; i++) R.cola.push({ k: 200 + i, t: 'Cancion ' + i, a: 'Grupo', de: 'telefono', pv: '', cv: '', por: 'celular' }); });
  // la barra de abajo, desde otra pestana; y el regresar del telefono
  await toca(p, '#nav [data-v="fila"]'); await toca(p, '#mini [data-a="rep"]'); await espera(400); ok(await tapaRep(p) == 'fila', 'la barra de abajo lo abre'); await atras(p); ok(await vistaDe(p) == 'fila', 'el regresar del telefono lo cierra y deja donde estaba');
  await toca(p, '#nav [data-v="inicio"]'); await toca(p, '#v [data-k="avb"]'); await espera(400); ok(await tapaRep(p) == 'fila', 'la barra de avance de Inicio tambien'); await atras(p);
  await toca(p, '#v [aria-label="Letra"]'); await espera(400); ok(await tapaRep(p) == 'letra', 'el boton de letra de Inicio lo abre en la letra');
  // del buscador, la barra regresa al mismo reproductor (no encima otro)
  await toca(p, pie('poner')); await espera(400); await p.locator('#mini [data-a="rep"]').click(); await espera(500); ok(await tapaRep(p) == 'fila', 'del buscador, la barra regresa al reproductor'); await atras(p); ok(await vistaDe(p) == 'inicio', 'y de ahi un solo regresar llega a Inicio');
  await toca(p, '#v .tapa'); await espera(400);
  // jalar hacia abajo: poco no lo cierra, mucho si
  { const b = await caja(p, '.rh'); await desliza(p, b.x + 150, b.y + 20, b.x + 150, b.y + 70); await espera(300); ok(await vistaDe(p) == 'rep' && await p.evaluate(() => !document.querySelector('#v').style.transform), 'jalarlo poquito no lo cierra');
    await desliza(p, b.x + 150, b.y + 20, b.x + 150, b.y + 260); await espera(700); ok(await vistaDe(p) == 'inicio', 'jalarlo hacia abajo lo cierra'); await toca(p, '#v .tapa'); await espera(400); }
  const t = () => p.locator('#lista .n2').allTextContents(), rl = () => p.evaluate(() => document.querySelector('#rl').scrollTop);
  // arrastrar: las demas se hacen a un lado y cae donde se ve (los renglones no miden todos lo mismo)
  for (const [de, a_] of [[3, 1], [1, 5], [5, 0]]) {
    await espera(400); const an = await t(), a = await caja(p, '#lista .asa', de), b = await caja(p, '#lista .asa', a_), k = R.cola[de].k; nada();
    await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: punto(a.x + 22, a.y + 22) });
    for (let i = 1; i <= 10; i++) { await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: punto(a.x + 22, a.y + 22 + (b.y - a.y) * i / 10) }); await espera(16); }
    await espera(250); const ve = await p.evaluate(() => [...document.querySelectorAll('#lista .ca')].map(e => [e.getBoundingClientRect().top, e.querySelector('.n2').textContent]).sort((x, y) => x[0] - y[0]).map(x => x[1]));
    if (FOTOS && de == 1) await p.screenshot({ path: FOTOS + '/rep-arrastra.png' });
    await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] }); await mandado(p, new RegExp('pedir/mover\\?k=' + k + '&a=' + a_ + '(&|$)'), `arrastrar de ${de} a ${a_}`);
    const q = an.slice(); q.splice(a_, 0, q.splice(de, 1)[0]); ok(ve.join('|') == q.join('|'), 'mientras se arrastra se ve donde va a caer: ' + ve.slice(0, 6)); ok((await t()).join('|') == q.join('|'), 'y ahi cae');
    ok(await p.evaluate(() => ![...document.querySelectorAll('#lista .ca')].some(e => e.style.transform)), 'nada queda corrido'); }
  // el dedo quieto en la orilla: la fila sigue rodando y la primera llega hasta abajo
  { await p.evaluate(() => { document.querySelector('#rl').scrollTop = 0; }); await espera(300); const a = await caja(p, '#lista .asa', 0), b = await caja(p, '#rl'), k = R.cola[0].k, n = R.cola.length; nada();
    await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: punto(a.x + 22, a.y + 22) }); for (let i = 1; i <= 8; i++) { await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: punto(a.x + 22, a.y + 22 + (b.y + b.height - 6 - a.y - 22) * i / 8) }); await espera(16); }
    await espera(2600); const y = await rl(); await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] }); ok(y > 300, 'con el dedo quieto en la orilla la fila rueda: ' + y); await mandado(p, new RegExp('pedir/mover\\?k=' + k + '&a=' + (n - 1) + '(&|$)'), 'y la primera llega al ultimo lugar'); }
  // deslizar para quitar y deshacer, dentro del reproductor
  { await espera(500); await p.evaluate(() => { document.querySelector('#rl').scrollTop = 0; }); await espera(200); const n = await p.locator('#lista .ca').count(), a = await caja(p, '#lista .ca', 1); nada(); await desliza(p, 270, a.y + 33, 60, a.y + 38); await mandado(p, /pedir\/quitar\?k=/, 'deslizar para quitar, en el reproductor'); await toca(p, '#av button'); await mandado(p, /pedir\/deshacer/, 'deshacer'); await espera(300); ok(await p.locator('#lista .ca').count() == n, 'vuelve'); }
  // sin fiesta, Pausar esta apagado y dice por que; con ella, manda la pausa
  nada(); await p.locator('#v [data-a="pausa"]').click({ force: true }); await espera(200); ok(!R.ordenes.length && /solo se puede en el modo fiesta/.test(await p.locator('#av').textContent()), 'sin fiesta, Pausar dice por que');
  await toca(p, '#av button'); ok(await hojaDe(p) == 'fiesta', 'y lleva al modo fiesta'); await atras(p); await espera(400);
  // nada suena y la fila vacia
  R.suena = null; R.cola = []; R.c59.inf.on = 0; await espera(3000); ok(/No suena nada/.test(await p.locator('.rh').textContent()) && /La fila está vacía/.test(await p.locator('#rl').textContent()), 'sin musica: lo dice'); await revisa(p, 'rep-vacio');
  await cierra(p);
}
// el encargado no lo tiene
{ const p = await abre(390, 844, R => { R.rol = 'encargado'; }); ok(await p.locator('[data-a="rep"]').count() == 0, 'el encargado no tiene el reproductor'); await cierra(p); }

}
if (va('botones')) {
// ---------------------------------------------------------------- cada boton manda lo suyo
{
  const p = await abre(390, 844);
  /* la pagina no hace caso de los toques 350 ms despues de cerrar una hoja: se espera antes del siguiente */
  const boton = async (sel, re, que) => { nada(); await toca(p, sel); await mandado(p, re, que || sel); await espera(450); };
  await boton('.con [data-a="saltar"]', /^api\/pedir\/saltar/);
  nada(); await p.locator('.con [data-a="regresar"]').click({ force: true }); await espera(150); ok(!R.ordenes.length && /No hay canción anterior/.test(await p.locator('#av').textContent()), 'regresar apagado: dice por que y no manda');
  await boton('[data-a="aleatorio"]', /aleatorio\?on=1/); ok(await p.locator('[data-a="aleatorio"].s').count() == 1, 'aleatorio queda encendido');
  await boton('[data-a="repetir"]', /repetir\?modo=1/); await boton('[data-a="repetir"]', /repetir\?modo=0/); /* con pagadas esperando no se ofrece repetir una sola */
  await boton('[data-a="infinito"]', /infinito\?on=0/); await boton('[data-a="infinito"]', /infinito\?on=1/);
  await boton('[data-a="animo"][data-v="2"]', /infinito\?animo=2/);
  await boton('[data-a="vol"][data-v="5"]', /volumen\?pct=75/); await boton('[data-a="vol"][data-v="-5"]', /volumen\?pct=70/);
  { const b = await caja(p, '[data-bar="vol"]'); nada(); await desliza(p, b.x + b.width * .2, b.y + 22, b.x + b.width * .9, b.y + 22); await mandado(p, /volumen\?pct=90/, 'arrastrar la barra de volumen'); ok(R.ordenes.filter(o => /volumen/.test(o)).length <= 3, 'la barra no inunda de ordenes: ' + R.ordenes.length); }
  // toques seguidos en el volumen con la respuesta lenta: ninguno se pierde
  { const v0 = R.vol.pct; R.lento = 450; nada(); for (let i = 0; i < 6; i++) { await p.locator('[data-a="vol"][data-v="-5"]').first().click(); await espera(330); } await espera(2500); R.lento = 0; ok(R.vol.pct == v0 - 30, 'seis toques de -5 desde ' + v0 + ': ' + R.vol.pct); R.vol.pct = v0; await espera(2800); }
  await boton('[data-a="mas-asi"]', /inf\/mas-asi\?cual=/);
  await toca(p, '[data-a="hoja"][data-v="estano"]'); await boton('[data-a="esta-no"][data-v="hoy"]', /esta-no\?que=hoy/);
  await boton('[data-a="enterado"]', /enterado\?id=d1/); ok(await p.locator('[data-k="ad1"]').count() == 0, 'el aviso se va');
  await toca(p, '[data-a="nuevo"]'); await boton('[data-a="visto"]', /c59\/visto/);
  await boton('[data-k="noche"] [data-a="noche"]', /noche\?on=0/); await boton('[data-k="noche"] [data-a="mudo"]', /mudo\?on=1/);
  ok(await p.locator('[data-k="sil"]').count() == 1, 'con silencio sale el aviso'); await boton('[data-a="quita-silencio"]', /mudo\?on=0/);
  await toca(p, '[data-a="hoja"][data-v="noche"]'); await boton('[data-a="n-desde"][data-v="1"]', /noche\?desde=47/); await boton('[data-a="n-pct"][data-v="-1"]', /noche\?pct=75/); await boton('[data-a="n-probar"]', /noche\/probar/); await atras(p);
  await toca(p, '[data-a="hoja"][data-v="fiesta"]'); await toca(p, '[data-a="libre"]'); await boton('[data-a="fiesta"]', /fiesta\?on=1&libre=1/);
  await p.waitForSelector('[data-k="fie"]'); await revisa(p, 'inicio-fiesta');
  // la fila
  await toca(p, '#nav [data-v="fila"]');
  await boton('#mini [data-a="saltar"]', /pedir\/saltar/);
  await boton('[data-a="otras"]', /inf\/otras/); await boton('[data-a="sube"]', /inf\/sube\?id=i1/); await boton('[data-a="inf-quita"]', /inf\/quita\?id=i1/);
  await toca(p, '[data-a="hoja"][data-v="empieza"]'); await boton('[data-a="empieza"][data-v="cumbia"]', /inf\/empieza\?ambiente=cumbia/);
  // arrastrar para mover: el tercero sube al primer lugar, y no se repinta mientras
  {
    const t = () => p.locator('#lista .n2').allTextContents();
    await p.evaluate(() => document.querySelector('#v').scrollTop = 0); await espera(200);
    const antes = await t(); const a = await caja(p, '#lista .asa', 2), b = await caja(p, '#lista .asa', 0); const s0 = await p.evaluate(() => document.querySelector('#v').scrollTop);
    nada(); await desliza(p, a.x + 22, a.y + 22, b.x + 22, b.y + 18); await mandado(p, /pedir\/mover\?k=103&a=0/, 'arrastrar para mover');
    const d = await t(); ok(d[0] == antes[2] && d[1] == antes[0], 'queda en su lugar nuevo: ' + d.slice(0, 3));
    ok(Math.abs(await p.evaluate(() => document.querySelector('#v').scrollTop) - s0) < 100, 'arrastrar el asa no desplaza la pagina');
  }
  // un dedo que sube y baja sobre la lista desplaza y no quita nada
  { const a = await caja(p, '#lista .ca', 3); nada(); await desliza(p, 150, a.y + 30, 150, a.y - 250); ok(!R.ordenes.length, 'desplazar no manda nada: ' + R.ordenes); ok(await p.evaluate(() => document.querySelector('#v').scrollTop) > 100, 'la lista se desplaza con el dedo'); await p.evaluate(() => document.querySelector('#v').scrollTop = 0); await espera(300); }
  // deslizar para quitar, y deshacer
  {
    const n = await p.locator('#lista .ca').count(); const a = await caja(p, '#lista .ca', 1); nada();
    await desliza(p, 270, a.y + 33, 60, a.y + 38); await mandado(p, /pedir\/quitar\?k=/, 'deslizar para quitar'); ok(await p.locator('#lista .ca').count() == n - 1, 'se va de la lista');
    await boton('#av button', /pedir\/deshacer/, 'deshacer'); await espera(200); ok(await p.locator('#lista .ca').count() == n, 'vuelve con Deshacer');
    nada(); const c = await caja(p, '#lista .ca', 1); await desliza(p, 270, c.y + 33, 220, c.y + 33); ok(!R.ordenes.length, 'un deslizon corto no quita');
  }
  // doble toque: una sola orden (saltar, el + de una cancion, poner el disco)
  { await espera(1600); const b = await caja(p, '#mini [data-a="saltar"], #v .con [data-a="saltar"]'); nada(); for (let i = 0; i < 2; i++) { await desliza(p, b.x + b.width / 2, b.y + b.height / 2, b.x + b.width / 2, b.y + b.height / 2, 1); } await espera(400); ok(R.ordenes.filter(o => /pedir\/saltar/.test(o)).length == 1, 'doble toque en Saltar salta una: ' + R.ordenes); await espera(1600); }
  // la fila cambia con el dedo puesto (el encargado sube otra al principio): se quita y se mueve LA QUE SE TOCO, no la que quedo en ese lugar
  for (const [que, asa] of [['quitar', false], ['mover', true]]) {
    const a = await caja(p, asa ? '#lista .asa' : '#lista .ca', 1), tocada = +(await p.locator('#lista .ca').nth(1).getAttribute('data-k')).slice(1); nada();
    const x0 = asa ? a.x + 22 : 270, y0 = a.y + (asa ? 22 : 33), x1 = asa ? x0 : 60, y1 = asa ? y0 + 90 : y0 + 4;
    await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: punto(x0, y0) });
    for (let i = 1; i <= 6; i++) { await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: punto(x0 + (x1 - x0) * i / 6, y0 + (y1 - y0) * i / 6) }); await espera(16); }
    R.cola.unshift({ k: 990 + (asa ? 1 : 0), t: 'La que subio el encargado', a: 'x', de: 'telefono', pv: '', cv: '', por: 'encargado' }); await espera(6000);
    await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] }); await espera(300);
    await mandado(p, new RegExp('pedir/' + que + '\\?k=' + tocada + '(&|$)'), 'la fila cambio con el dedo puesto: ' + que + ' la tocada (' + tocada + ')');
    R.cola = R.cola.filter(q => q.k < 990); await espera(3000);
  }
  await toca(p, '[data-a="opc-fila"][data-i="2"]'); await boton('[data-a="f-sig"]', /c59\/siguiente\?id=/); ok(await hojaDe(p) == '', 'la hoja se cierra');
  await toca(p, '[data-a="opc-fila"][data-i="2"]'); await boton('[data-a="f-mueve"][data-v="1"]', /pedir\/mover\?k=\d+&a=3/);
  await toca(p, '[data-a="opc-fila"][data-i="2"]'); await boton('[data-a="f-quita"]', /pedir\/quitar/);
  // buscar
  await toca(p, '#v [data-a="poner-ir"]'); await p.fill('#q', 'soda'); await p.waitForSelector('[data-k="rl0"]');
  await boton('[data-k="rl0"] [data-a="poner"]', /pedir\/poner\?id=l0/); await p.waitForSelector('#av.s button'); ok(/Va en el lugar/.test(await p.locator('#av').textContent()), 'dice en que lugar va');
  await boton('#av button', /c59\/siguiente\?id=\d+/, 'que sea la siguiente');
  ok(await p.locator('[data-k="rl3"] [data-a="poner"]').isDisabled(), 'una apagada no se puede poner');
  await toca(p, '[data-k="rl2"] [data-a="pt"]'); await boton('[data-a="pt-sig"]', /pedir\/poner\?id=l2/);
  await toca(p, '[data-k="rl2"] [data-a="pt"]'); await toca(p, '[data-a="pt-esconde"]'); await boton('[data-a="esc-si"]', /dueno\/esconder\?id=l2/);
  await toca(p, '[data-k="rl0"] [data-a="pt"]'); await toca(p, '[data-a="pt-disco"]'); await p.waitForSelector('[data-a="pon-disco"]');
  await boton('[data-a="pon-disco"][data-v="1"]', /pon-disco\?clave=d1&revuelto=1/); await boton('#av button', /quita-varias\?ids=1%2C2%2C3/, 'deshacer el disco');
  await atras(p); ok(await vistaDe(p) == 'buscar', 'del disco vuelve al buscador');
  await p.fill('#q', 'muchas'); await p.waitForSelector('[data-a="ver-tuyas"]'); await toca(p, '[data-a="tipo"][data-v="musica"]'); await p.waitForSelector('[data-k="rl199"]', { state: 'attached' });
  { const t0 = Date.now(); await p.evaluate(async () => { const v = document.querySelector('#v'); for (let i = 0; i < 40; i++) { v.scrollTop += 300; await new Promise(r => requestAnimationFrame(r)); } }); ok(Date.now() - t0 < 8000, '200 resultados se desplazan: ' + (Date.now() - t0) + ' ms'); }
  await p.fill('#q', 'nada'); await espera(900); ok(/No encontré nada/.test(await p.locator('#v').textContent()), 'sin resultados lo dice');
  await toca(p, '[data-a="borra"]'); ok(await p.locator('[data-k="rec"] button').count() > 0, 'quedan las busquedas recientes');
  // que le pasa
  await toca(p, '#nav [data-v="inicio"]'); await toca(p, '[data-a="ve"][data-v="pasa"]'); await toca(p, '[data-a="revisa"][data-v="nosuena"]'); await boton('[data-a="revisa-boton"]', /c59\/pitido/); await atras(p);
  await toca(p, '[data-a="hoja"][data-v="algo"]'); await boton('[data-a="algo"][data-v="moneda"]', /algo-paso\?que=moneda/); await p.waitForSelector('text=10:15'); await atras(p);
  // «Sono mal» sin grabacion: tras las 20 vueltas lo dice (antes, el renglon salia vacio)
  await toca(p, '[data-a="hoja"][data-v="algo"]'); await toca(p, '[data-a="algo"][data-v="sono_mal"]'); await p.waitForSelector('text=Preparando la grabación…'); ok(await p.waitForSelector('text=Quedó apuntado, pero sin grabación.', { timeout: 30000 }).then(() => true, () => false), '«Sonó mal» sin grabacion lo dice'); await atras(p);
  // ajustes: cada tipo de fila
  await toca(p, '#nav [data-v="ajustes"]');
  await p.fill('#ajq', 'vecinos'); await espera(150); ok(await p.locator('[data-a="sec"]').count() == 1, 'buscar «vecinos» deja Sonido'); await p.fill('#ajq', '');
  await toca(p, '[data-a="sec"][data-v="sonido"]'); await p.waitForSelector('[data-a="aj-int"]');
  await boton('[data-a="aj-int"]', /ajustes\/pon\?s=sonido&p=0&h=&t=0&f=0&n=Modo%20noche&v=0/);
  await boton('[data-a="aj-paso"][data-v="1"]', /ajustes\/pon.*f=1.*v=85/);
  { const b = await caja(p, '[data-bar="aj"]'); nada(); await desliza(p, b.x + b.width * .5, b.y + 22, b.x + 2, b.y + 22); await mandado(p, /ajustes\/pon.*f=1.*v=40/, 'arrastrar un deslizador'); }
  { await espera(500); nada(); for (let i = 0; i < 3; i++) { await p.locator('[data-a="aj-paso"][data-v="1"]').first().click(); await espera(80); } await espera(900); const o = R.ordenes.filter(x => /ajustes\/pon/.test(x)); ok(o.length == 1 && /f=1.*v=(55|95)\b/.test(o[0]), 'tres pasos seguidos: una sola orden con el final: ' + o); }
  await boton('[data-a="aj-opc"][data-v="2"]', /ajustes\/pon.*f=2.*v=2/);
  await boton('[data-a="aj-bot"][data-l="Probar el pitido"]', /ajustes\/boton\?.*l=Probar/); await p.waitForSelector('[data-a="confirma-si"]'); await boton('[data-a="confirma-si"]', /boton\?.*confirmo=1/);
  await boton('[data-a="aj-lis"][data-i="1"]', /ajustes\/lista\?.*i=1/);
  await toca(p, '[data-a="aj-bot"][data-l="Abrir más"]'); await espera(300); ok(/Más de sonido/.test(await p.locator('#v h1').textContent()), 'abre la hoja de dentro');
  nada(); await atras(p); await mandado(p, /ajustes\/sal\?s=sonido&h=mas/, 'al salir de la de dentro'); await p.waitForSelector('[data-a="aj-int"]');
  nada(); await atras(p); await toca(p, '#nav [data-v="inicio"]'); await mandado(p, /ajustes\/cierra/, 'al salir de Ajustes');
  await toca(p, '#nav [data-v="ajustes"]'); await toca(p, '[data-a="sec"][data-v="billar"]'); await boton('[data-a="ab"][data-v="antes"]', /c59\/ab\?lado=antes/); await boton('[data-a="ab-queda"]', /ab-queda\?lado=antes/); await atras(p);
  await toca(p, '[data-a="sec"][data-v="cielo"]'); await toca(p, '[data-a="pest"][data-v="2"]'); await espera(200); ok(await p.locator('[data-a="pest"][data-v="2"].s').count() == 1, 'pestanas de una seccion'); await atras(p);
  // Mas
  await toca(p, '#nav [data-v="mas"]');
  const enVista = async (v, sel, re, que) => { await toca(p, `#v [data-v="${v}"]`); await p.waitForSelector(sel); await boton(sel, re, que || sel); };
  await enVista('cambios', '[data-a="cambio"]', /c59\/cambio\?id=c1/); await atras(p);
  await enVista('actualizar', '[data-a="sis"][data-v="mirar"]', /sistema\/mirar/); await atras(p);
  await enVista('reabrir', '[data-a="reabre"]', /api\/reabrir\?confirmo=1/); await atras(p);
  await enVista('bitacora', '[data-a="bit-prepara"]', /bitacora\/preparar/); await p.waitForSelector('a[href$="bitacora.zip"]'); await atras(p);
  await enVista('diagnostico', '[data-a="dia-pide"]', /diagnostico\/pedir/); await boton('[data-a="dia-cancela"]', /diagnostico\/cancelar/); await atras(p);
  await toca(p, '#v [data-v="anuncios"]'); await toca(p, '[data-a="an-on"]'); await p.fill('#anTx', 'Hoy 2x1'); await toca(p, '[data-a="an-dia"][data-v="5"]'); await toca(p, '[data-a="an-hora"][data-k2="desde"][data-v="30"]');
  await boton('[data-a="an-guarda"]', /t55\/anuncio\?on=1&texto=Hoy%202x1&dias=63&desde=1110&hasta=1260/); await atras(p);
  await toca(p, '#v [data-v="perfiles"]'); await boton('[data-a="perf-pon"][data-v="finde"]', /perfil\/poner\?k=finde/); await toca(p, '[data-a="perf-pon"][data-v="limpieza"]'); ok(await hojaDe(p) == 'confirma', 'Limpieza pregunta'); await boton('[data-a="confirma-si"]', /poner\?k=limpieza/);
  await toca(p, '[data-a="perf-abre"][data-v="semana"]'); await toca(p, '[data-a="perf-paso"][data-c="vol"][data-v="5"]'); await boton('[data-a="perf-guarda"]', /perfil\/guarda\?k=semana&vol=75/); await atras(p);
  await enVista('recorrido', '[data-a="rec-suena"][data-v="izq"]', /recorrido\/suena\?lado=izq/); await boton('[data-a="rec-para"]', /recorrido\/para/); await toca(p, '[data-a="nota"][data-i="0"][data-v="bien"]'); await boton('[data-a="rec-guarda"]', /recorrido\/guarda\?z=Mesa%20de%20billar%201~bien/); await atras(p);
  await toca(p, '#v [data-v="encargados"]'); await p.fill('#t2Nom', 'Ana'); await boton('[data-a="enc-pide"]', /t55\/encargado\?nombre=Ana/); await p.waitForSelector('#t2Cv'); await revisa(p, 'encargado-qr'); await atras(p);
  await toca(p, '#v [data-v="subir"]'); await p.setInputFiles('#idFl', { name: 'una.mp3', mimeType: 'audio/mpeg', buffer: Buffer.alloc(3000) }); await p.fill('#idAr', 'Yo'); await p.fill('#idDi', 'Mío'); await boton('[data-a="sube-va"]', /api\/subir\?nombre=una\.mp3&artista=Yo&disco=M%C3%ADo&lote=/); await atras(p);
  await toca(p, '#v [data-v="revisar"]'); await p.waitForSelector('[data-a="rev-ya"]');
  await boton('[data-a="rev-ya"]', /dueno\/revisar/); await boton('[data-a="rev-art"][data-v="juntar"]', /dueno\/juntar\?k=p1/); await boton('#av button', /dueno\/separar\?k=p1/, 'deshacer juntar');
  await toca(p, '[data-a="rev-borra"]'); await boton('[data-a="confirma-si"]', /dueno\/borrar\?r=r1/); await boton('#av button', /dueno\/deshacer\?t=tk/, 'deshacer borrar');
  await boton('[data-a="rev-devuelve"]', /devolver-papelera\?p=pp/); await atras(p);
  await toca(p, '#v [data-v="escondidas"]'); await p.fill('#escQ', 'hallada'); await p.waitForSelector('[data-a="esc-pregunta"]'); await toca(p, '[data-a="esc-pregunta"]'); await boton('[data-a="esc-si"]', /dueno\/esconder\?id=h1/); await boton('[data-a="esc-devuelve"]', /dueno\/devolver\?t=c&r=e1/); await atras(p);
  await toca(p, '#v [data-v="papelera"]'); await toca(p, '[data-a="pap-vacia"]'); await boton('[data-a="confirma-si"]', /papelera\/vacia\?confirmo=1/); await atras(p);
  await toca(p, '[data-v="apagar"]'); await boton('[data-a="reiniciar"]', /c59\/reiniciar/); await toca(p, '[data-v="apagar"]'); await boton('[data-a="apagar"]', /c59\/apagar$/);
  // el monitor pregunta en cualquier parte
  R.mon = { on: true, titulo: '¿Se ve bien?', texto: 'Si no contestas, vuelve.', seg: 15 }; await p.waitForSelector('[data-a="mon"]', { timeout: 6000 }); await revisa(p, 'hoja-monitor'); R.mon = { on: false }; await boton('[data-a="mon"][data-v="si"]', /monitor\?acc=si/);
  await cierra(p);
}

}
if (va('resto')) {
// ---------------------------------------------------------------- regresar entre pestanas
{
  const p = await abre(390, 844);
  await toca(p, '#nav [data-v="fila"]'); await toca(p, '#nav [data-v="ajustes"]'); await toca(p, '[data-a="sec"][data-v="sonido"]'); await toca(p, '#nav [data-v="mas"]'); await espera(300);
  ok(await vistaDe(p) == 'mas', 'cambia de pestana desde dentro'); await atras(p); ok(await vistaDe(p) == 'inicio', 'regresar tras cambiar de pestana lleva a Inicio: ' + await vistaDe(p)); ok(p.url().startsWith(URL_), 'no sale de la pagina');
  await toca(p, '#nav [data-v="mas"]'); await toca(p, '#v [data-v="diario"]'); await toca(p, '#nav [data-v="inicio"]'); await espera(300); ok(await vistaDe(p) == 'inicio' && await p.evaluate(() => history.state.n) == 0, 'Inicio deja el historial en cero');
  await cierra(p);
}

// ---------------------------------------------------------------- cambia el estado a media accion
{
  const p = await abre(390, 844);
  await toca(p, '#nav [data-v="fila"]'); const a = await caja(p, '#lista .asa', 2);
  await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: punto(a.x + 22, a.y + 22) });
  await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: punto(a.x + 22, a.y - 20) });
  const antes = await p.locator('#lista .n2').allTextContents(); R.cola.shift(); await espera(3200);
  ok((await p.locator('#lista .n2').allTextContents()).join() == antes.join(), 'no se repinta la fila mientras se arrastra');
  await p.cdp.send('Input.dispatchTouchEvent', { type: 'touchCancel', touchPoints: [] }); await espera(3000);
  ok((await p.locator('#lista .ca').count()) == antes.length - 1, 'al soltar se pone al dia');
  // una hoja abierta de una cancion que ya no esta
  await toca(p, '[data-a="opc-fila"][data-i="4"]'); R.cola.splice(0, 3); await espera(3200); ok(/ya cambió/.test(await p.locator('#hoja').textContent()), 'la hoja avisa si ya cambio'); await atras(p);
  // no parpadea: los nodos siguen siendo los mismos entre dos estados
  await toca(p, '#nav [data-v="inicio"]'); await espera(300);
  await p.evaluate(() => { window.__n = [document.querySelector('.gra'), document.querySelector('.gra img'), document.querySelector('.con'), document.querySelector('[data-av]')]; });
  R.pos += 5; await espera(3000);
  ok(await p.evaluate(() => [document.querySelector('.gra'), document.querySelector('.gra img'), document.querySelector('.con'), document.querySelector('[data-av]')].every((x, i) => x === window.__n[i])), 'un estado nuevo no rehace la portada ni los botones');
  R.caida = true; const x0 = await p.locator('[data-tp]').textContent(); await espera(2100); ok(await p.locator('[data-tp]').textContent() != x0, 'la barra avanza sola'); R.caida = false; p.errores = p.errores.filter(e => !/ERR_/.test(e));
  // respuesta al momento, y si la rocola dice que no, se corrige
  const q = R.c59; const v = q.aleatorio; await toca(p, '[data-a="aleatorio"]'); ok(await p.locator('[data-a="aleatorio"].s').count() == 1, 'lo tocado se pinta al momento');
  await cierra(p);
}

// ---------------------------------------------------------------- sin WiFi
{
  const p = await abre(390, 844);
  R.caida = true; nada(); await toca(p, '.con [data-a="saltar"]'); await p.waitForSelector('#tel.sinred', { timeout: 20000 }); ok(/La rocola no contestó/.test(await p.locator('#av').textContent()), 'un toque sin WiFi se avisa sin asegurar que no entro');
  ok(/Sin conexión con la rocola/.test(await p.locator('#sin').textContent()) && await p.locator('#sin').isVisible(), 'la franja'); await revisa(p, 'sin-conexion');
  R.caida = false; await p.waitForFunction(() => !document.querySelector('#tel').classList.contains('sinred'), null, { timeout: 12000 }); ok(true, 'se recupera solo');
  // la pagina escondida casi no pregunta
  await p.evaluate(() => { Object.defineProperty(document, 'hidden', { get: () => true, configurable: true }); }); await espera(500); const n = R.peticiones; await espera(6000); ok(R.peticiones - n <= 1, 'escondida no pregunta: ' + (R.peticiones - n));
  p.errores = p.errores.filter(e => !/ERR_|Failed/.test(e));
  R.quitado = true; await p.evaluate(() => { Object.defineProperty(document, 'hidden', { get: () => false, configurable: true }); }); await p.waitForSelector('text=ya no está enlazado', { timeout: 8000 }); await revisa(p, 'quitado');
  await cierra(p);
}

// ---------------------------------------------------------------- 80 en la fila
{
  const p = await abre(390, 844, r => { for (let i = 0; i < 74; i++) r.cola.push({ k: 500 + i, t: 'Canción ' + i, a: 'Alguien', de: 'cliente', pv: 'q' + i, cv: '', por: 'moneda' }); });
  await toca(p, '#nav [data-v="fila"]'); ok(/80 canciones/.test(await p.locator('#v').textContent()), 'dice 80 canciones'); ok(/y 56 más/.test(await p.locator('#v').textContent()), 'y 56 mas');
  const t = await p.evaluate(async () => { const v = document.querySelector('#v'); const d = []; let a = performance.now(); for (let i = 0; i < 40; i++) { v.scrollTop += 120; await new Promise(r => requestAnimationFrame(r)); const b = performance.now(); d.push(b - a); a = b; } d.sort((x, y) => x - y); return d[20]; });
  console.log('   80 en la fila: cuadro mediano ' + t.toFixed(1) + ' ms (' + (await p.evaluate(() => document.querySelectorAll('*').length)) + ' nodos)');
  await revisa(p, 'fila-80');
  await cierra(p);
}

// ---------------------------------------------------------------- el encargado
for (const [w, h] of [[390, 844], [360, 640], [844, 390]]) {
  const p = await abre(w, h, r => { r.rol = 'encargado'; });
  ok(await vistaDe(p) == 'encargado', 'su pagina');
  ok(!(await p.locator('#nav').isVisible()) && !(await p.locator('#mini').isVisible()), 'sin pestanas ni barra');
  const t = await p.locator('#v').textContent(); ok(!/Volumen|Modo noche|Ajustes|Infinito|crédito|Aleatorio/.test(t), 'sin rastro de lo que no puede: ' + t.slice(0, 200));
  await revisa(p, 'encargado');
  if (await p.locator('#v [data-v="letra"]').count()) { await toca(p, '#v [data-v="letra"]'); await p.waitForSelector('#letra .ver.s', { timeout: 6000 }).catch(() => {}); ok(await p.locator('#letra .ver.s').count() == 1, 'encargado: la letra sigue la cancion'); await atras(p); }
  else ok(false, 'encargado: sin boton de letra');
  await p.evaluate(() => document.querySelector('#v').scrollTop = 9999); await revisa(p, 'encargado-abajo'); await p.evaluate(() => document.querySelector('#v').scrollTop = 0);
  if (w == 390) {
    const boton = async (sel, re) => { nada(); await toca(p, sel); await mandado(p, re, 'encargado ' + sel); };
    await boton('[data-a="saltar"]', /pedir\/saltar/);
    await toca(p, '[data-a="opc-fila"][data-i="2"]'); ok(!(await p.locator('[data-a="f-quita"]').count()), 'no puede quitar'); await boton('[data-a="f-sig"]', /c59\/siguiente/);
    { const a = await caja(p, '#lista .ca', 1); nada(); await desliza(p, 270, a.y + 33, 40, a.y + 36); ok(!R.ordenes.length, 'deslizar no quita: ' + R.ordenes); }
    { const a = await caja(p, '#lista .asa', 2), b = await caja(p, '#lista .asa', 0); nada(); await desliza(p, a.x + 22, a.y + 22, b.x + 22, b.y + 18); await mandado(p, /pedir\/mover\?k=\d+&a=0/, 'el encargado arrastra'); }
    await toca(p, '[data-a="poner-ir"]'); await p.fill('#q', 'soda'); await p.waitForSelector('[data-k="rl0"]'); await revisa(p, 'encargado-buscar'); await boton('[data-k="rl0"] [data-a="poner"]', /pedir\/poner/);
    await toca(p, '[data-k="rl0"] [data-a="pt"]'); ok(!(await p.locator('[data-a="pt-esconde"]').count()), 'no puede esconder'); await atras(p); await atras(p); ok(await vistaDe(p) == 'encargado', 'regresa a su pagina');
    await toca(p, '[data-a="hoja"][data-v="algo"]'); await boton('[data-a="algo"][data-v="trabo"]', /algo-paso\?que=trabo/); await atras(p);
  }
  ok(!R.ordenes.some(o => o.startsWith('403')), 'no pidio nada prohibido: ' + R.ordenes.filter(o => o.startsWith('403')));
  await cierra(p);
}
// ---------------------------------------------------------------- lo que sale pocas veces
{
  const p = await abre(390, 844, r => { r.sistema = Object.assign(r.sistema, { puedeBajar: true, lista: true }); r.c59.avisos.push({ id: 'x1', tono: 'mal', texto: 'La memoria está fallando', mas: 'Apunta la hora.' }); });   // (la rocola ya mete los de antes en c59.avisos)
  nada(); await p.goto(URL_ + '?nuevo=1'); await p.waitForSelector('#ayuda'); ok(!p.url().includes('nuevo'), 'quita ?nuevo=1'); await toca(p, '[data-a="ayuda-so"][data-v="1"]'); ok(/Safari/.test(await p.locator('#ayuda').textContent()), 'ayuda de iPhone'); await revisa(p, 'ayuda'); ok(/La memoria está fallando/.test(await p.locator('#v').textContent()), 'aviso en rojo arriba del Inicio'); await toca(p, '[data-a="ayuda-no"]'); ok(!(await p.locator('#ayuda').count()), 'cierra la ayuda');
  await toca(p, '#nav [data-v="mas"]'); ok(/Hay una nueva/.test(await p.locator('#v').textContent()), 'avisa de la version nueva');
  await toca(p, '#v [data-v="actualizar"]'); nada(); await toca(p, '[data-a="sis"][data-v="bajar"]'); await mandado(p, /sistema\/bajar/, 'descargar');
  nada(); await toca(p, '[data-a="sis-reinicia"]'); await toca(p, '[data-a="confirma-si"]'); await mandado(p, /sistema\/reiniciar\?confirmo=1/, 'reiniciar e instalar'); await atras(p);
  await toca(p, '#v [data-v="revisar"]'); await p.waitForSelector('[data-a="rev-art"]'); nada(); await toca(p, '[data-a="rev-art"][data-v="distintos"]'); await mandado(p, /dueno\/distintos\?k=p1/, 'son distintos'); nada(); await toca(p, '[data-a="rev-art"][data-v="separar"]'); await mandado(p, /dueno\/separar\?k=j1/, 'separar'); await atras(p);
  await toca(p, '#v [data-v="pantalla"]'); await p.waitForSelector('#pimg', { state: 'visible', timeout: 6000 }).then(() => ok(true, ''), () => ok(false, 'no se ve la foto de la pantalla')); await atras(p);
  await toca(p, '#nav [data-v="ajustes"]'); await toca(p, '[data-a="sec"][data-v="bocinas"]'); await toca(p, '[data-a="aj-bot"][data-l="Abrir más"]'); await espera(300);
  await cierra(p);
}
{
  const p = await abre(390, 844);
  // la hoja de bocinas de Ajustes recibe las grabaciones
  await toca(p, '#nav [data-v="ajustes"]');
  await p.route('**/api/ajustes/ver?*', async r => { const j = await (await r.fetch()).json(); j.aj.h = 'bocinas'; r.fulfill({ json: j }); });
  await toca(p, '[data-a="sec"][data-v="bocinas"]'); await p.waitForSelector('#grabFl'); nada(); await p.setInputFiles('#grabFl', { name: 'barrido 1.wav', mimeType: 'audio/wav', buffer: Buffer.alloc(5000) }); await mandado(p, /bocinas\/grabacion\?nombre=barrido%201\.wav/, 'subir una grabacion'); await revisa(p, 'ajustes-bocinas-subir');
  await cierra(p);
}
{
  // la red se cae al abrir una vista: al volver se pide sola, sin decir «No has movido nada»
  const p = await abre(360, 800);
  await toca(p, '#nav [data-v="mas"]');
  let corta = true;
  await p.route('**/api/**', r => corta ? r.abort() : r.continue());
  await toca(p, '[data-a="ve"][data-v="cambios"]'); await espera(600);
  ok(!/No has movido nada/.test(await p.textContent('#v')), 'sin red, «Lo que moviste» no dice que esta vacio');
  corta = false;
  await p.waitForFunction(() => !/Cargando/.test(document.querySelector('#v').textContent), null, { timeout: 9000 }).then(() => ok(true, ''), () => ok(false, 'al volver la red se quedo en «Cargando»'));
  await cierra(p);
}
await nav.close(); srv.close(); srv.closeAllConnections();
}
console.log(`pagina: ${bien} bien, ${mal} mal`);
process.exit(mal ? 1 : 0);
