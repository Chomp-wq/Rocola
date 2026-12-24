// La pagina del celular (celular59.html) cuando algo falla, contra la rocola de mentira (falso.mjs): «Sonó mal» sin grabacion, con una lectura fallida y sin ninguna
// lectura; y «Buscando en Spotify…» cambiando de pestana. No es la rocola ni un telefono.  PW_DIR=/tmp/g1tel-pw node tropiezos.mjs [PUERTO]
import { createRequire } from 'node:module';
import { servidor, nuevaRocola } from './falso.mjs';
const { chromium } = createRequire((process.env.PW_DIR || '/tmp/g1tel-pw') + '/x.js')('playwright-core');
const PUERTO = +process.argv[2] || 19470, espera = ms => new Promise(r => setTimeout(r, ms));
const srv = servidor(nuevaRocola()); await new Promise(r => srv.listen(PUERTO, '127.0.0.1', r));
const nav = await chromium.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome', args: ['--no-sandbox'] });
let bien = 0, mal = 0;
const ok = (c, t) => { if (c) bien++; else mal++; console.log((c ? 'bien ' : 'MAL  ') + t); };
async function pagina() {
  const c = await nav.newContext({ viewport: { width: 390, height: 844 }, hasTouch: true, isMobile: true });
  const p = await c.newPage(); await p.goto('http://127.0.0.1:' + PUERTO + '/t/LLAVE/'); await espera(1500); return p;
}
const toca = async (p, sel) => { await p.locator(sel).first().click({ timeout: 6000 }); await espera(300); };
// lectura(k): que pasa con la lectura numero k de api/sonomal (la 1 y la 2 son las de antes de apuntar)
async function sonoMal(nombre, lectura, quiero) {
  const p = await pagina(); let k = 0;
  await p.route('**/api/sonomal*', r => lectura(r, ++k));
  await toca(p, '#nav [data-v="inicio"]'); await toca(p, '[data-a="ve"][data-v="pasa"]'); await toca(p, '[data-a="hoja"][data-v="algo"]'); await toca(p, '[data-a="algo"][data-v="sono_mal"]');
  const hoja = () => p.locator('#hoja').textContent();
  let t = ''; for (let i = 0; i < 150; i++) { t = await hoja(); if (quiero.test(t)) break; await espera(200); }
  ok(quiero.test(t), nombre + ': ' + t.replace(/\s+/g, ' ').slice(0, 110));
  await p.context().close();
}
const g = { f: '2026-12-22-2210.wav', cuando: 'hoy 22:10', texto: 'Sonaba: prueba' };
const lista = (r, l) => r.fulfill({ json: { lista: l } });
await sonoMal('sin grabacion', r => lista(r, []), /Quedó apuntado, pero sin grabación\./);
await sonoMal('con grabacion', (r, k) => lista(r, k > 4 ? [g] : []), /Sonaba: prueba/);
await sonoMal('falla una lectura y la grabacion igual sale', (r, k) => k == 3 ? r.abort() : lista(r, k > 5 ? [g] : []), /Sonaba: prueba/);
await sonoMal('ninguna lectura contesta', (r, k) => k > 2 ? r.abort() : lista(r, []), /No se pudo leer la grabación\./);
{ const p = await pagina(); let n = 0;
  await p.route('**/api/c59/buscar*', r => r.fulfill({ json: { local: [], spotify: [], discos: [], artistas: [], buscando: ++n < 3 ? 1 : 0 } }));
  await toca(p, '#v [data-a="poner-ir"]'); await p.fill('#q', 'lenta'); await p.waitForSelector('[data-k="bus"]');
  await toca(p, '#nav [data-v="inicio"]'); await espera(4500); await toca(p, '#v [data-a="poner-ir"]');
  ok(await p.locator('[data-k="bus"]').count() == 0, '«Buscando en Spotify…» no se queda al volver (' + n + ' preguntas)');
  await p.context().close(); }
for (const [cual, dato, quiero] of [['buscando y luego 404', k => k < 3 ? { status: 200, json: { disco: 'Uno', artista: 'Otro', canciones: [], buscando: 1 } } : { status: 404, json: { mal: 'Spotify no disponible' } }, /No encontré ese disco/],
  ['completo, abierto otra vez y luego 404', k => k < 2 ? { status: 200, json: { disco: 'Uno', artista: 'Otro', canciones: [{ ref: 't0', titulo: 'La primera', artista: 'Otro', seg: 200 }] } } : { status: 404, json: { mal: 'no' } }, /La primera/]]) {
  const p = await pagina(); let n = 0;
  await p.route('**/api/c59/disco*', r => r.fulfill(dato(++n)));
  await toca(p, '#v [data-a="poner-ir"]'); await p.fill('#q', 'lenta'); await p.waitForSelector('[data-a="tipo"][data-v="discos"]'); await toca(p, '[data-a="tipo"][data-v="discos"]');
  await p.waitForSelector('[data-a="disco"]'); await toca(p, '[data-a="disco"]'); await espera(5500);
  if (/completo/.test(cual)) { await p.goBack(); await espera(500); await toca(p, '[data-a="disco"]'); await espera(1500); }
  const t = (await p.locator('#v').textContent()).replace(/\s+/g, ' ');
  ok(quiero.test(t) && !/Cargando/.test(t), 'un disco ' + cual + ' (' + n + ' preguntas): ' + t.slice(0, 90));
  await p.context().close(); }
// ---- (cel-1, cel-2, cel-3 y cel-6) la rocola va lenta, se reabre a media orden, u olvido las canciones del disco que esta abierto
let est; { const p = await pagina(); est = await (await p.waitForResponse(/api\/estado/)).json(); await p.context().close(); }
const con = x => ({ json: Object.assign({ ok: 1 }, x, est) }), no = (st, error, mas) => ({ status: st, json: Object.assign({ error }, mas) });
const aviso = p => p.locator('#av').textContent().then(t => t.replace(/\s+/g, ' '));
async function hasta(p, re, seg = 12) { let t = ''; for (let i = 0; i < seg * 5; i++) { t = await aviso(p); if (re.test(t)) return t; await espera(200); } return t; }
const abreDisco = async p => { await toca(p, '#v [data-a="poner-ir"]'); await p.fill('#q', 'algo'); await p.waitForSelector('[data-a="tipo"][data-v="discos"]'); await toca(p, '[data-a="tipo"][data-v="discos"]'); await p.waitForSelector('[data-a="disco"]'); await toca(p, '[data-a="disco"]'); await p.waitForSelector('#v [data-a="poner"]'); };
const pistas = (pre, n = 6, de = 0) => ({ disco: 'Uno', artista: 'Otro', canciones: Array.from({ length: n }, (_, i) => ({ ref: pre + (i + de), titulo: 'Pista ' + (i + de), artista: 'Otro', seg: 200 })) });
for (const [nombre, fin, quiero] of [['acaba bien', con({ id: 7, lugar: 3, min: 5 }), /Va en el lugar 3/], ['se reabre a la mitad', no(409, 'La rocola se reabrió mientras lo hacía. Mira si ya quedó antes de repetir.'), /se reabrió mientras lo hacía/],
  ['se reabre antes de hacerla y lo guardado lo dice', no(409, 'La rocola se reabrió antes de hacerlo y no quedó. Puedes repetirlo.'), /no quedó. Puedes repetirlo/]]) {
  const p = await pagina(); let manda = 0, sabe = 0; const tqs = new Set();
  await p.route('**/api/c59/disco*', r => r.fulfill({ json: pistas('v') }));
  await p.route('**/api/pedir/poner*', r => { const q = new URL(r.request().url()).searchParams; tqs.add(q.get('tq'));
    if (!q.get('sabe')) { manda++; return r.fulfill(no(503, 'La rocola va lenta, pero ya lo está haciendo. Espera un momento antes de repetir.', { sigue: 1 })); }
    return r.fulfill(++sabe < 3 ? no(503, 'va lenta', { sigue: 1 }) : fin); });
  await abreDisco(p); await toca(p, '#v [data-a="poner"][data-ref="v1"]');
  const a = await hasta(p, /ya lo está haciendo/, 3), b = await hasta(p, quiero, 8);
  ok(/ya lo está haciendo/.test(a) && quiero.test(b) && manda == 1 && sabe == 3 && tqs.size == 1, `orden lenta que ${nombre}: se manda ${manda} vez, se pregunta ${sabe} veces por el mismo toque y dice «${b.slice(0, 80)}»`);
  await p.context().close(); }
{ const p = await pagina();
  await p.route('**/api/c59/pon-disco*', r => r.fulfill(con({ yahecha: 1 })));
  await abreDisco(p); await toca(p, '#v [data-a="pon-disco"]'); const t = await hasta(p, /disco|Entraron/, 4);
  ok(/El disco ya quedó en la fila/.test(t), 'el disco que ya habia quedado al reabrirse la rocola: ' + t); await p.context().close(); }
for (const [nombre, otra, quiero, ped, marca] of [['se vuelve a pedir solo y la cancion entra', pistas('n'), /Va en el lugar 4/, 'v0,v2,n2', 2], ['ya no trae esa cancion', pistas('n', 3, 20), /Esa canción ya no está en el disco/, 'v0,v2', 1]]) {
  const p = await pagina(); let olvido = false; const ids = [];
  await p.route('**/api/c59/disco*', r => r.fulfill({ json: olvido ? otra : pistas('v') }));
  await p.route('**/api/pedir/poner*', r => { const id = new URL(r.request().url()).searchParams.get('id'); ids.push(id); return r.fulfill(olvido && id[0] == 'v' ? no(404, 'Esa búsqueda ya caducó. Busca otra vez.') : con({ id: 9, lugar: 4, min: 5 })); });
  await abreDisco(p); await toca(p, '#v [data-a="poner"][data-ref="v0"]'); await espera(700); olvido = true;
  await p.evaluate(() => { document.querySelector('#av').textContent = ''; window.__av = []; new MutationObserver(() => window.__av.push(document.querySelector('#av').textContent)).observe(document.querySelector('#av'), { childList: true, subtree: true, characterData: true }); });
  await toca(p, '#v [data-a="poner"][data-ref="v2"]'); const t = await hasta(p, quiero, 5);
  const cad = (await p.evaluate(() => window.__av)).some(x => /caduc/.test(x)), marcas = await p.locator('#v .ma.ok').count();
  ok(quiero.test(t) && !cad && ids.join() == ped && marcas == marca, `la rocola olvido el disco abierto: ${nombre} (${ids.join()}; ${marcas} palomitas; ${cad ? 'dijo' : 'no dijo'} «caducó»): ${t.slice(0, 70)}`);
  await p.context().close(); }
{ const p = await pagina(); let olvido = false;   // (revision) recien reabierta, la rocola aun lee la musica: no es que la cancion ya no este
  await p.route('**/api/c59/disco*', r => r.fulfill(olvido ? no(404, 'La rocola está leyendo la música. Prueba en un momento.') : { json: pistas('v') }));
  await p.route('**/api/pedir/poner*', r => { olvido = true; return r.fulfill(no(404, 'Esa búsqueda ya caducó. Busca otra vez.')); });
  await abreDisco(p); await toca(p, '#v [data-a="poner"][data-ref="v2"]'); const t = await hasta(p, /leyendo|ya no está/, 5);
  ok(/leyendo la música/.test(t) && await p.locator('#v .ma.ok').count() == 0, 'el disco abierto y la rocola recien reabierta: ' + t.slice(0, 70)); await p.context().close(); }
{ const p = await pagina(); await p.route('**/api/pedir/poner*', r => r.fulfill(no(404, 'Esa búsqueda ya caducó. Busca otra vez.')));
  await toca(p, '#v [data-a="poner-ir"]'); await p.fill('#q', 'algo'); await p.waitForSelector('#v [data-a="poner"]'); await toca(p, '#v [data-a="poner"]'); const t = await hasta(p, /caducó/, 4);
  ok(/Esa búsqueda ya caducó/.test(t), 'en la busqueda, lo de siempre: ' + t.slice(0, 60)); await p.context().close(); }
/* (24-12-2026) un artista abierto y la rocola reabierta: la pagina manda su nombre (n) y con el la rocola lo vuelve a buscar */
{ const p = await pagina(); let olvido = false; const ns = [], ids = [];
  await p.route('**/api/c59/artista*', r => { const q = new URL(r.request().url()).searchParams; ns.push(q.get('n') || ''); return olvido && !q.get('n') ? r.fulfill(no(404, 'Ese artista ya no está. Busca otra vez.')) : r.fulfill(con({ artista: q.get('n'), mejores: pistas(olvido ? 'n' : 'v').canciones, discos: [], buscando: 0 })); });
  await p.route('**/api/pedir/poner*', r => { const id = new URL(r.request().url()).searchParams.get('id'); ids.push(id); return r.fulfill(olvido && id[0] == 'v' ? no(404, 'Esa búsqueda ya caducó. Busca otra vez.') : con({ id: 9, lugar: 4, min: 5 })); });
  await toca(p, '#v [data-a="poner-ir"]'); await p.fill('#q', 'algo'); await p.waitForSelector('[data-a="tipo"][data-v="artistas"]'); await toca(p, '[data-a="tipo"][data-v="artistas"]'); await p.waitForSelector('#v [data-a="artista"]');
  const nombre = await p.locator('#v [data-a="artista"] b').first().textContent(); await toca(p, '#v [data-a="artista"]'); await p.waitForSelector('#v [data-a="poner"]'); olvido = true;
  await toca(p, '#v [data-a="poner"][data-ref="v2"]'); const t = await hasta(p, /Va en el lugar 4|ya no está/, 6);
  ok(/Va en el lugar 4/.test(t) && ns.length >= 2 && ns.every(x => x == nombre) && ids.join() == 'v2,n2', `un artista abierto y la rocola reabierta: se vuelve a pedir por su nombre («${ns.join('», «')}») y la cancion entra (${ids}): ${t.slice(0, 50)}`); await p.context().close(); }
{ const p = await pagina(); let listo = 0; await p.route('**/api/dueno/listo*', r => { listo++; return r.fulfill(con({})); });
  const va = async v => { await toca(p, '#nav [data-v="mas"]'); await toca(p, `#v [data-a="ve"][data-v="${v}"]`); await espera(700); };
  await va('revisar'); await toca(p, '#nav [data-v="inicio"]'); await espera(500); const sin = listo;
  await va('revisar'); if (!await p.locator('#v [data-v="juntar"]:visible').count()) await p.locator('#v').getByText('Artistas que se parecen').first().click({ timeout: 4000 }).catch(() => {});
  await espera(400); await toca(p, '#v [data-v="juntar"]'); await espera(700);
  const dentro = listo; await toca(p, '#nav [data-v="inicio"]'); await espera(700);
  ok(sin == 0 && dentro == 0 && listo == 1, `«Revisar la música»: al salir se avisa a la rocola solo si se cambio algo (${sin}, ${dentro}, ${listo})`); await p.context().close(); }
/* (cel-5) la letra grande del telefono es una pantalla mas angosta: 390 al 150 % mide 260 */
for (const w of [390, 360, 300, 260, 240, 195]) {
  const c = await nav.newContext({ viewport: { width: w, height: 700 }, hasTouch: true, isMobile: true }), p = await c.newPage(); await p.goto('http://127.0.0.1:' + PUERTO + '/t/LLAVE/'); await p.waitForSelector('#v .luna', { state: 'attached' }); await espera(700);
  const m = await p.evaluate(() => { const caja = e => { const r = document.createRange(); r.selectNodeContents(e); const a = r.getBoundingClientRect(), b = e.getBoundingClientRect(); return { l: Math.min(a.left || b.left, b.left), r: Math.max(a.right, b.right), t: b.top, b: b.bottom, w: b.width }; };
    const l = [...document.querySelector('#v .cab').children].map(caja).filter(x => x.w > 0); let pisa = 0; l.forEach((a, i) => l.slice(i + 1).forEach(b => { if (a.l < b.r - 1 && b.l < a.r - 1 && a.t < b.b - 1 && b.t < a.b - 1) pisa++; }));
    return { pisa, luna: document.querySelector('.luna').getBoundingClientRect().width > 0, inicio: Math.round(l[0].r) }; });
  ok(m.pisa == 0 && m.luna == (w > 330), `Inicio a ${w} de ancho: nada se encima (${m.pisa}), «Inicio» acaba en ${m.inicio} y la luna ${m.luna ? 'sale' : 'no sale'}`); await c.close(); }
console.log(`${bien} bien, ${mal} mal`);
await nav.close(); srv.close(); process.exit(mal ? 1 : 0);
