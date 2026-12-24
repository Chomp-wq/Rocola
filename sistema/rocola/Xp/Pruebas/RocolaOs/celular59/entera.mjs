// entera.sh: Chromium a 390x844 con toque contra la rocola de prueba. FASE: principal | enlazar URL_E SEGURA | spotify.
import { createRequire } from 'node:module';
import readline from 'node:readline';
const [, , FASE, U, UE, FOTOS, PW, ...MAS] = process.argv;
const { chromium } = createRequire(PW + '/x.js')('playwright-core');
const si = (t, c, d = '') => console.log((c ? 'BIEN  ' : 'MAL   ') + t + (!c && d !== '' ? '   [' + String(typeof d == 'string' ? d : JSON.stringify(d)).slice(0, 300) + ']' : ''));
const espera = ms => new Promise(r => setTimeout(r, ms));
const rl = readline.createInterface({ input: process.stdin }); const cola = [];
rl.on('line', l => cola.shift()?.(l));
const pide = q => new Promise(r => { cola.push(r); console.log('PIDE ' + q); });
const n = await chromium.launch({ executablePath: '/usr/bin/google-chrome', args: ['--no-sandbox'] });
async function telefono() {
  const c = await n.newContext({ viewport: { width: 390, height: 844 }, hasTouch: true, isMobile: true }); const p = await c.newPage();
  p.err = []; p.pet = []; p.on('pageerror', e => p.err.push(e.message)); p.on('console', m => { if (m.type() == 'error' && !/Failed to load resource/.test(m.text())) p.err.push(m.text()); });
  p.on('response', r => { const x = r.url().split('/api/')[1]; if (x && !/portada|^estado|^num/.test(x)) p.pet.push(r.request().method() + ' ' + r.status() + ' api/' + x.slice(0, 80)); });
  return p;
}
const lista = p => p.waitForFunction(() => { const v = document.querySelector('#v'); return v && v.textContent && !/Conectando/.test(v.textContent); }, null, { timeout: 60000 });
async function abre(u) { const p = await telefono(); await p.goto(u + '/'); await lista(p); await espera(1200); return p; }
const toca = async (p, s) => { try { await p.locator(s).first().click({ timeout: 6000 }); await espera(450); return true; } catch { si('se puede tocar ' + s, false, (await p.locator('#v').innerText().catch(() => '')).replace(/\s+/g, ' ')); return false; } };
const hay = async (p, s) => await p.locator(s).count() > 0;
const atras = async p => { await p.evaluate(() => history.back()); await espera(500); };
const foto = async (p, x) => { await espera(350); await p.screenshot({ path: `${FOTOS}/${x}.png` }); };
const est = p => p.evaluate(async () => (await (await fetch('api/estado', { cache: 'no-store' })).json()));
const hasta = async (f, ms = 8000) => { const fin = Date.now() + ms; while (Date.now() < fin) { try { if (await f()) return true; } catch { } await espera(300); } return false; };
const txt = async (p, s = '#v') => (await p.locator(s).innerText().catch(() => '')).replace(/\s+/g, ' ');
const ancho = p => p.evaluate(() => { const v = document.querySelector('#v'); return v.scrollWidth - v.clientWidth; });
const c59 = async p => (await est(p)).c59 || {};
const nFila = async p => (await c59(p)).fila.length;
const titulos = async p => (await est(p)).pedir.cola.map(x => x.t);
const nav = (p, v) => toca(p, `#nav [data-v="${v}"]`);

async function principal() {
  const p = await abre(U);
  let E = await est(p); const cr = E.creditos;
  si('la pagina nueva, con 4 pestanas y el estado con «c59»', await p.locator('#nav button').count() == 4 && !!E.c59);
  si('inicio: lo que suena y los creditos de la rocola', (await txt(p)).includes(E.suena.titulo) && (await txt(p)).includes(cr + ' crédito'), [cr, E.suena.titulo, (await txt(p)).slice(0, 150)]);
  await foto(p, 'inicio');
  const n0 = await nFila(p);

  // ---- buscar y poner
  await toca(p, '#v [data-a="poner-ir"]'); await p.fill('#q', 'noche'); await espera(2500); await foto(p, 'buscar');
  si('buscar canciones: resultados de verdad', await p.locator('#v [data-a="poner"]').count() >= 3, await txt(p));
  for (const i of [0, 1, 2]) { await p.locator('#v [data-a="poner"]').nth(i).click(); await espera(900); }
  si('poner 3: tres mas en la fila y los mismos creditos', await hasta(async () => await nFila(p) == n0 + 3) && (await est(p)).creditos == cr, [n0, await nFila(p), cr, (await est(p)).creditos]);
  si('aviso al poner: dice el lugar', /Va en el lugar \d+/.test(await txt(p, '#av')), await txt(p, '#av'));
  const t1 = await titulos(p);
  if (await hay(p, '#av button')) { await p.locator('#av button').first().click(); await espera(1500); si('«Que sea la siguiente» del aviso: la ultima pasa al principio', (await titulos(p))[0] == t1.at(-1), [t1, await titulos(p)]); }
  else si('el aviso ofrece que sea la siguiente', false, await txt(p, '#av'));
  si('... sin tocar creditos ni el tamano de la fila', (await est(p)).creditos == cr && await nFila(p) == n0 + 3);

  // ---- discos y artistas
  await toca(p, '[data-a="tipo"][data-v="discos"]'); await espera(1800); await foto(p, 'buscar-discos');
  if (await hay(p, '#v [data-a="disco"]')) {
    await toca(p, '#v [data-a="disco"]'); await espera(1800); await foto(p, 'disco');
    si('disco: caratula, «Poner las N» y «Revuelto»', await p.locator('#v [data-a="pon-disco"]').count() == 2 && await ancho(p) <= 1, await txt(p));
    const n1 = await nFila(p);
    await toca(p, '#v [data-a="pon-disco"]'); await espera(1800);
    const n2 = await nFila(p);
    si('disco entero: entran canciones y los creditos no se mueven', n2 > n1 && (await est(p)).creditos == cr, [n1, n2, await txt(p, '#av')]);
    if (await hay(p, '#av button')) { await p.locator('#av button').first().click(); si('«Deshacer» del disco: la fila queda como estaba', await hasta(async () => await nFila(p) == n1) && (await est(p)).creditos == cr, [n1, await nFila(p)]); }
    else si('el aviso del disco ofrece deshacer', false, await txt(p, '#av'));
    await atras(p); si('regresar del disco vuelve a la busqueda', await hay(p, '#q'));
  } else si('discos de verdad en la busqueda', false, await txt(p));
  await toca(p, '[data-a="tipo"][data-v="artistas"]'); await p.fill('#q', 'banda'); await espera(2500);
  if (await hay(p, '#v [data-a="artista"]')) { await toca(p, '#v [data-a="artista"]'); await espera(1800); await foto(p, 'artista'); si('artista: lo suyo (canciones o discos)', await p.locator('#v [data-k="m"], #v [data-k="d"]').count() > 0, await txt(p)); await atras(p); }
  else si('artistas de verdad en la busqueda', false, await txt(p));
  await atras(p); si('regresar de Buscar vuelve al Inicio', await hasta(async () => await hay(p, '#v [data-a="saltar"]'), 3000));

  // ---- la fila: siguiente, mover, quitar
  await nav(p, 'fila'); await espera(1200); await foto(p, 'fila');
  const f0 = await titulos(p);
  si('la fila: las mismas y en el mismo orden que la rocola', (await p.locator('#lista .ca .n2').allTextContents()).join('|') == f0.join('|'), [f0, await p.locator('#lista .ca .n2').allTextContents()]);
  const abreOp = i => toca(p, `#lista [data-a="opc-fila"] >> nth=${i}`);
  await abreOp(f0.length - 1); await foto(p, 'hoja-fila'); await toca(p, '#hoja [data-a="f-sig"]');
  si('que sea la siguiente', await hasta(async () => (await titulos(p))[0] == f0.at(-1)), [f0, await titulos(p)]);
  const f1 = await titulos(p); await abreOp(0); await toca(p, '#hoja [data-a="f-mueve"][data-v="1"]');
  si('mover un lugar', await hasta(async () => (await titulos(p))[1] == f1[0]), [f1, await titulos(p)]);
  si('mover no toca creditos ni el tamano', (await est(p)).creditos == cr && await nFila(p) == f1.length);
  const f2 = await titulos(p); const tel = (await c59(p)).fila.findIndex(x => x.por == 'celular');
  await abreOp(tel); await toca(p, '#hoja [data-a="f-quita"]');
  si('quitar una puesta desde el telefono: una menos, sin devolver credito', await hasta(async () => await nFila(p) == f2.length - 1) && (await est(p)).creditos == cr, [f2.length, await nFila(p), (await est(p)).creditos]);

  // ---- aleatorio, repetir, volumen, silencio, saltar y regresar, letra
  await nav(p, 'inicio'); await espera(600);
  const antes = await titulos(p); const por = (await c59(p)).fila.map(x => x.por);
  await toca(p, '#v [data-a="aleatorio"]');
  si('aleatorio encendido; las pagadas no cambian de lugar', await hasta(async () => (await c59(p)).aleatorio == 1) && (await titulos(p)).every((t, i) => por[i] != 'moneda' || t == antes[i]), [antes, await titulos(p)]);
  await toca(p, '#v [data-a="aleatorio"]');
  si('aleatorio apagado: regresa el orden', await hasta(async () => (await c59(p)).aleatorio == 0 && (await titulos(p)).join() == antes.join()), [antes, await titulos(p)]);
  await toca(p, '#v [data-a="repetir"]'); si('repetir 1: la lista', await hasta(async () => (await c59(p)).repetir == 1));
  await toca(p, '#v [data-a="repetir"]'); await espera(1500);
  si('otro toque con pagadas esperando: se apaga (no se atora en «repetir»)', await hasta(async () => (await c59(p)).repetir == 0), [(await c59(p)).repetir, await txt(p, '#av')]);
  si('repetir apagado', await hasta(async () => (await c59(p)).repetir == 0));
  const inf = async () => { const E = await est(p); return +((E.c59.inf || E.pedir.inf || {}).on || 0); };
  const i0 = await inf(); await toca(p, '#v [data-a="infinito"]'); si('infinito: se enciende o apaga desde el Inicio', await hasta(async () => await inf() != i0), [i0, await inf(), await txt(p, '#av')]);
  await toca(p, '#v [data-a="infinito"]'); si('... y regresa', await hasta(async () => await inf() == i0));
  const v0 = (await est(p)).volumen.pct;
  await toca(p, '#v .vol [data-a="vol"][data-v="-5"]'); si('volumen -5', await hasta(async () => (await est(p)).volumen.pct == v0 - 5), [v0, (await est(p)).volumen]);
  await toca(p, '#v .vol [data-a="vol"][data-v="5"]'); si('volumen +5', await hasta(async () => (await est(p)).volumen.pct == v0));
  await toca(p, '#v [data-k="noche"] [data-a="mudo"]'); si('silencio', await hasta(async () => (await est(p)).volumen.mudo === true) && await hasta(async () => await hay(p, '#v [data-a="quita-silencio"]')));
  await foto(p, 'silencio');
  await toca(p, '#v [data-a="quita-silencio"]'); si('quitar el silencio', await hasta(async () => (await est(p)).volumen.mudo === false));
  if (await hay(p, '#v [aria-label="Letra"]')) { await toca(p, '#v [aria-label="Letra"]'); si('letra: los renglones de la rocola', await hasta(async () => await p.locator('#letra .ver').count() >= 3, 12000), await txt(p)); await foto(p, 'letra'); await atras(p); }
  else si('hay boton de Letra', false);
  const s0 = (await est(p)).suena.titulo, q0 = await nFila(p);
  await toca(p, '#v [data-a="saltar"]');
  si('saltar: suena la siguiente y la fila baja en una', await hasta(async () => (await est(p)).suena.titulo != s0 && await nFila(p) == q0 - 1), [s0, (await est(p)).suena.titulo, q0, await nFila(p), await txt(p, '#av')]);
  await espera(2500);
  const crs = (await est(p)).creditos;
  si('saltar: los creditos quedan, o vuelve 1 si era de un cliente y no llevaba la mitad', crs == cr || crs == cr + 1, [cr, crs]);
  if ((await est(p)).pedir.regresa) { const s1 = (await est(p)).suena.titulo; await toca(p, '#v [data-a="regresar"]'); si('regresar: vuelve la anterior', await hasta(async () => (await est(p)).suena.titulo != s1), [s1, await txt(p, '#av')]); }
  else console.log('regresar: la rocola dice que no se puede (' + (await est(p)).pedir.motivoRegresa + ')');
  si('regresar no cobra ni devuelve', (await est(p)).creditos == crs, [(await est(p)).creditos, crs]);

  // ---- noche de hoy
  const nn = (await est(p)).noche;
  await toca(p, '#v [data-k="noche"] [data-a="hoja"][data-v="noche"]'); await foto(p, 'hoja-noche');
  await toca(p, '#hoja [data-a="n-pct"][data-v="-1"]'); si('modo noche: cuanto', await hasta(async () => (await est(p)).noche.pct == Math.max(nn.min, nn.pct - 5)), [nn, (await est(p)).noche]);
  await toca(p, '#hoja [data-a="n-pct"][data-v="1"]'); await atras(p);
  si('regresar cierra la hoja', !await p.locator('#hoja [data-a="n-pct"]').isVisible().catch(() => false));

  // ---- ajustes, «lo que moviste» y regresar
  await nav(p, 'ajustes'); await espera(1500); await foto(p, 'ajustes');
  const ids = await p.locator('#v [data-a="sec"]').evaluateAll(l => [...new Set(l.map(e => e.dataset.v))]);
  si('ajustes: las secciones de la rocola', ids.length >= 8, ids);
  let cambiado = null;
  for (const s of ids) {
    await toca(p, `#v [data-a="sec"][data-v="${s}"]`); await espera(1300);
    const nfr = await p.locator('#v .fr').count();
    si(`ajustes «${s}»: con filas y sin desbordar`, (nfr > 0 || s == 'archivos') && await ancho(p) <= 1, [nfr, await ancho(p)]); await foto(p, 'aj-' + s);
    if (!cambiado && s == 'cielo' && await hay(p, '#v [data-a="aj-int"]')) {
      const b = p.locator('#v [data-a="aj-int"]').first(); const on = await b.evaluate(e => e.classList.contains('s'));
      await b.click(); await espera(2000); cambiado = { s, on }; si('un interruptor cambia', await hasta(async () => await b.evaluate(e => e.classList.contains('s')) != on));   // (hasta 8 s: con la maquina cargada la respuesta tardaba mas de 2)
    }
    await atras(p);
  }
  await nav(p, 'mas'); await espera(600); await foto(p, 'mas');
  const vs = await p.locator('#v [data-a="ve"]').evaluateAll(l => l.map(e => e.dataset.v));
  si('en «Mas» esta cada cosa del inventario', ['diario', 'semana', 'subir', 'revisar', 'escondidas', 'papelera', 'anuncios', 'pantalla', 'pasa', 'cambios', 'actualizar', 'perfiles', 'encargados'].every(v => vs.includes(v)), vs);
  for (const v of vs) {
    await toca(p, `#v [data-v="${v}"]`); await espera(1800); const t = await txt(p);
    si(`mas «${v}»: abre, sin desbordar ni «undefined»`, t.length > 8 && !/Cargando|undefined|NaN|\[object/.test(t) && await ancho(p) <= 1, t.slice(0, 200)); await foto(p, 'mas-' + v);
    if (v == 'cambios' && cambiado) {
      si('«Lo que moviste» trae el interruptor', await p.locator('#v [data-a="cambio"]').count() >= 1, t);
      if (await hay(p, '#v [data-a="cambio"]')) { await toca(p, '#v [data-a="cambio"]'); await espera(1500); si('regresarlo: la lista queda vacia', /No has movido nada/.test(await txt(p)), await txt(p)); }
    }
    await atras(p);
  }

  // ---- revisa
  await toca(p, '#v [data-a="ve"][data-v="pasa"]');
  for (const q of ['nosuena', 'spotify', 'semal', 'lenta']) {
    await toca(p, `#v [data-a="revisa"][data-v="${q}"]`); await espera(1500);
    const t = await txt(p, '#hoja'); si(`revisa «${q}»: pasos de verdad`, !/está revisando/.test(t) && t.length > 40 && !/undefined/.test(t), t); if (q == 'nosuena') await foto(p, 'hoja-revisa'); await atras(p);
  }
  await atras(p);

  // ---- reabrir a media sesion (avisos, fila y creditos siguen)
  await nav(p, 'inicio'); const a0 = { cr: (await est(p)).creditos, f: await titulos(p) };
  si('antes de reabrir: hay fila', a0.f.length >= 1, a0);
  si('la rocola se reabre', await pide('reabre') == 'ok');
  si('... la pagina sigue sola, con los mismos creditos y fila', await hasta(async () => { const E = await est(p); return E.creditos == a0.cr && E.pedir.cola.length >= a0.f.length - 1 && await hay(p, '#v [data-a="saltar"]'); }, 30000), [a0, await titulos(p)]);
  await espera(4000); await foto(p, 'reabierta');

  // ---- encargado
  const e = await abre(UE);
  si('encargado: su pagina sola, sin pestanas', await hay(e, '#v [data-a="poner-ir"]') && !await e.locator('#nav').isVisible(), await txt(e));
  si('... sin ajustes, volumen, noche, infinito ni mas', await e.locator('#v .vol, #v [data-a="infinito"], #v [data-a="noche"], #v [data-a="apagar"], #v [data-a="quita-silencio"]').count() == 0);
  const ee = await est(e); si('... y su estado no trae lo del dueno', !ee.c59 || ['volumen', 'silencio', 'avisos', 'respaldo', 'cambios', 'nuevo'].every(k => !(k in ee.c59)), Object.keys(ee.c59 || {}));
  await foto(e, 'encargado');
  const ne = await nFila(e), ce = ee.creditos;
  await toca(e, '#v [data-a="poner-ir"]'); await e.fill('#q', 'luna'); await espera(2500); await foto(e, 'encargado-buscar');
  await toca(e, '#v [data-a="poner"]'); si('encargado pone una: una mas en la fila, mismos creditos', await hasta(async () => await nFila(e) == ne + 1) && (await est(e)).creditos == ce, [ne, await nFila(e), await txt(e, '#av')]);
  await atras(e); await espera(1500); await foto(e, 'encargado-fila');
  await toca(e, '#v [data-a="hoja"][data-v="algo"]'); await toca(e, '#hoja [data-a="algo"] >> nth=0');
  si('encargado: «Algo paso» queda apuntado', await hasta(async () => /Apuntado/.test(await txt(e, '#hoja'))), await txt(e, '#hoja')); await atras(e);
  const cod = await e.evaluate(async () => { const r = {}; for (const [m, u] of [['GET', 'api/ajustes'], ['POST', 'api/volumen?pct=10'], ['POST', 'api/noche?on=0'], ['POST', 'api/pedir/infinito?on=1'], ['POST', 'api/pedir/quitar?k=1'], ['POST', 'api/c59/apagar'], ['POST', 'api/c59/reiniciar'], ['POST', 'api/c59/aleatorio?on=1'], ['POST', 'api/c59/pon-disco?clave=x'], ['GET', 'api/c59/cambios'], ['GET', 'api/c59/noche-hoy'], ['POST', 'api/mudo?on=1']]) { r[u] = (await fetch(u, { method: m })).status; await new Promise(x => setTimeout(x, 250)); } return r; });
  si('lo demas le contesta 403 en el servidor', Object.values(cod).every(c => c == 403), cod);

  // ---- telefono quitado
  si('sin errores de JavaScript (dueno y encargado)', !p.err.length && !e.err.length, [...p.err, ...e.err]);
  console.log('respuestas que no fueron 200: ' + [...p.pet].filter(x => !/ 200 /.test(x)).join(' ; '));
  const a1 = { cr: (await est(e)).creditos, n: await nFila(e) };
  si('quitar el telefono del dueno (rocola reabierta)', await pide('quita') == 'ok');
  si('... la pagina del dueno dice que ya no esta enlazado', await hasta(async () => /ya no está enlazado/.test(await txt(p)), 30000), await txt(p));
  await foto(p, 'quitado');
  si('... y el encargado sigue igual, con fila y creditos', await hasta(async () => (await est(e)).creditos == a1.cr && await nFila(e) >= a1.n - 1, 20000), [a1, await nFila(e)]);
}

// reiniciar y apagar, desde la hoja que pregunta (ejecutores falsos)
async function apaga() {
  const p = await abre(U);
  for (const q of ['Amanecer', 'luna']) await p.evaluate(async q => { const j = await (await fetch('api/c59/buscar?q=' + q + '&tipo=musica')).json(); if (j.local[0]) await fetch('api/pedir/poner?id=' + encodeURIComponent(j.local[0].ref), { method: 'POST' }); await new Promise(x => setTimeout(x, 600)); }, q);
  await espera(2500);
  const a = { n: await nFila(p), cr: (await est(p)).creditos };
  await nav(p, 'mas'); await toca(p, '#v [data-v="apagar"]'); await espera(1500); await foto(p, 'hoja-apagar');
  si('apagar pregunta, con lo que se perderia', /crédito/.test(await txt(p, '#hoja')) && /fila/.test(await txt(p, '#hoja')), await txt(p, '#hoja'));
  await atras(p); si('regresar no apaga nada', await pide('vivo') == 'si' && await nFila(p) == a.n);
  await toca(p, '#v [data-v="apagar"]'); await toca(p, '#hoja [data-a="reiniciar"]');
  si('reiniciar: corre el ejecutor falso', await pide('reiniciado') == 'si', await txt(p, '#av'));
  si('... y al volver (reapertura) sigue todo', await pide('reabre') == 'ok' && await hasta(async () => (await est(p)).creditos == a.cr && await nFila(p) >= a.n - 1, 20000), [a, await nFila(p), (await est(p)).creditos]);
  await espera(3000); await nav(p, 'mas'); await toca(p, '#v [data-v="apagar"]'); await espera(800); await toca(p, '#hoja [data-a="apagar"]');
  si('apagar: corre el guion del boton (falso)', await pide('apagado') == 'si', await txt(p, '#av'));
  si('... y como lo apagaria el boton: sin fila ni creditos', await pide('apagon') == 'ok' && await hasta(async () => (await est(p)).creditos == 0 && await nFila(p) == 0, 20000), [(await est(p)).creditos, await nFila(p)]);
  si('sin errores de JavaScript', !p.err.length, p.err);
}

async function enlazar(url, segura) {
  const p = await telefono(); const resp = await p.goto(url); try { await p.waitForSelector('#guarda', { timeout: 40000 }); } catch (e) { console.log('pagina de enlazar: ' + resp?.status() + ' ' + (await p.content()).replace(/\s+/g, ' ').slice(-400) + ' errores ' + p.err.join(';')); await foto(p, 'enlazar-mal' + segura); throw e; }
  await espera(500); await foto(p, 'enlazar' + segura);
  await p.fill('#nombre', 'Celular de prueba'); await p.click('#guarda');
  const bien = await hasta(async () => /\/(t\/[\w-]{43}|s)\//.test(p.url()), 20000);
  si('enlaza y abre la pagina ' + (segura == '1' ? '/s/' : '/t/'), bien && p.url().includes(segura == '1' ? '/s/' : '/t/'), [await p.locator('#mal').innerText().catch(() => ''), p.pet]);
  if (!bien) return;
  await lista(p); await espera(2000);
  si('... la pagina nueva funciona con esa llave', await hay(p, '#nav button') && await hay(p, '#v [data-a="poner-ir"]'), await txt(p));
  si('... y ofrece ponerla como aplicacion', await hay(p, '#ayuda'));
  await foto(p, 'enlazado' + segura);
  await toca(p, '#v [data-a="poner-ir"]'); await p.fill('#q', 'noche'); await espera(2500);
  await toca(p, '#v [data-a="poner"]'); si('... poner una con esa llave', await hasta(async () => /Va en el lugar|Puesta|Suena ya/.test(await txt(p, '#av'))), [await txt(p, '#av'), p.pet]);
  const tapas = await p.evaluate(() => [...document.images].filter(i => /portada/.test(i.src)).map(i => i.complete && i.naturalWidth > 0));
  console.log('portadas en pantalla: ' + tapas.length + ', cargadas ' + tapas.filter(Boolean).length);
  si('sin errores de JavaScript', !p.err.length, p.err);
}

async function spotify() {
  const p = await abre(U); const cr = (await est(p)).creditos;
  await toca(p, '#v [data-a="poner-ir"]'); await p.fill('#q', 'inventad');
  si('canciones de Spotify en la pagina', await hasta(async () => await p.locator('#v [data-k="sp"] [data-a="poner"]').count() > 0, 15000), await txt(p)); await foto(p, 'spotify');
  const n0 = await nFila(p);
  await toca(p, '#v [data-k="sp"] [data-a="poner"]');
  si('poner una de Spotify: entra, mismos creditos', await hasta(async () => await nFila(p) == n0 + 1 || (await est(p)).suena.hay, 15000) && (await est(p)).creditos == cr, await txt(p, '#av'));
  await toca(p, '[data-a="tipo"][data-v="discos"]'); await hasta(async () => await hay(p, '#v [data-a="disco"]'), 30000);
  if (await hay(p, '#v [data-a="disco"]')) {
    await toca(p, '#v [data-a="disco"]'); si('disco de Spotify: llegan sus canciones', await hasta(async () => await p.locator('#v [data-k="l"] [data-a="poner"]').count() > 0, 30000), await txt(p)); await foto(p, 'spotify-disco');
    const n1 = await nFila(p); await toca(p, '#v [data-a="pon-disco"]'); si('... entero: entran, mismos creditos', await hasta(async () => await nFila(p) > n1, 15000) && (await est(p)).creditos == cr, await txt(p, '#av'));
    await atras(p);
  } else si('discos de Spotify', false, await txt(p));
  await toca(p, '[data-a="tipo"][data-v="artistas"]'); await espera(2000);
  if (await hay(p, '#v [data-a="artista"]')) { await toca(p, '#v [data-a="artista"]'); si('artista de Spotify', await hasta(async () => await p.locator('#v [data-k="m"], #v [data-k="d"]').count() > 0, 30000), await txt(p)); await atras(p); }
  else si('artistas de Spotify', false, await txt(p));
  si('Spotify frenado (429)', await pide('frena') == 'ok');
  await toca(p, '[data-a="tipo"][data-v="todo"]'); await p.fill('#q', 'tonos');
  si('... la pagina lo dice y lo de la rocola sigue saliendo', await hasta(async () => /Spotify no disponible/.test(await txt(p)) && await p.locator('#v [data-k="loc"] [data-a="poner"]').count() > 0, 20000), await txt(p));
  await foto(p, 'spotify-frenado');
  si('sin errores de JavaScript', !p.err.length, p.err);
}

try {
  if (FASE == 'principal') await principal();
  else if (FASE == 'apaga') await apaga();
  else if (FASE == 'enlazar') await enlazar(MAS[0], MAS[1]);
  else if (FASE == 'spotify') await spotify();
} catch (e) { si('la fase ' + FASE + ' no se cae', false, e.message); }
await n.close(); rl.close();
console.log('FIN');
