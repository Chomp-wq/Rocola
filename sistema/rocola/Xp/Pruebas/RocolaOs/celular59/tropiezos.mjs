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
console.log(`${bien} bien, ${mal} mal`);
await nav.close(); srv.close(); process.exit(mal ? 1 : 0);
