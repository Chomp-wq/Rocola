// barrido70.mjs: las fallas chicas del celular que se hallaron el 31-12-2026, cada una con su comprobacion (la rocola falsa de falso.mjs; ~15 s, 9 puertos seguidos).
//   NODE_PATH=$(npm root -g) [CHROME=...] [HTML=otra-pagina.html] node barrido70.mjs [PUERTO=19560]
import { createRequire } from 'module'; import { nuevaRocola, servidor } from './falso.mjs';
const { chromium } = createRequire(import.meta.url)('playwright'); let puerto = +process.argv[2] || 19560;
let bien = 0, mal = 0; const si = (q, v, d) => { v ? bien++ : mal++; console.log((v ? 'BIEN  ' : 'MAL   ') + q + (v || d === undefined ? '' : '   [' + JSON.stringify(d) + ']')); };
const nav = await chromium.launch({ executablePath: process.env.CHROME || undefined, args: ['--no-sandbox'] });
async function abre(rutas = {}) {
  const R = nuevaRocola(); Object.assign(R.c59, { nuevo: 0, avisos: [] }); R.rojos = []; const n = puerto++; servidor(R).listen(n, '127.0.0.1');
  const c = await nav.newContext({ viewport: { width: 390, height: 844 } }), p = await c.newPage(); p.setDefaultTimeout(4000); p.errs = []; p.on('pageerror', e => p.errs.push(e.message));
  for (const k in rutas) await p.route('**/' + k + '*', rutas[k]);
  await p.goto(`http://127.0.0.1:${n}/t/LLAVE/`); await p.waitForFunction(() => !/Conectando/.test(document.querySelector('#v').textContent)); await p.waitForTimeout(200); return [p, R];
}
const ve = async (p, v) => { await p.evaluate(v => { const b = document.createElement('button'); b.dataset.a = 've'; b.dataset.v = v; document.querySelector('#v').appendChild(b); b.click(); }, v); await p.waitForTimeout(450); };
const tx = p => p.evaluate(() => document.querySelector('#v').innerText), av = p => p.evaluate(() => document.querySelector('#av')?.textContent || '');
const hasta = async (f, ms = 5000) => { const h = Date.now() + ms; while (Date.now() < h) { if (await f()) return true; await new Promise(k => setTimeout(k, 60)); } return false; };
const cierra = async p => { si('... sin errores en la página', !p.errs.length, p.errs); await p.context().close(); };
const REV = (mas = {}) => ({ hay: true, cuando: '2026-12-31 01:00', discos: 3, canciones: 30, corriendo: false, nPar: 0, nRep: 0, nSin: 0, nDan: 0, par: [], rep: [], sin: [], dan: [], jun: [], pap: [], ...mas });

{ let m = 2; const [p] = await abre({ 'api/ajustes/papelera': r => r.fulfill({ json: { aj: { papelera: [], total: 0, dias: 30, musica: m } } }) });
  await ve(p, 'papelera'); let t = await tx(p); si('Papelera sin archivos pero con 2 canciones borradas: dice dónde están', /2 canciones que borraste están en «Revisar la música»/.test(t) && !/está vacía/.test(t), t.slice(0, 300));
  await p.click('#v [data-v="revisar"]', { timeout: 2000 }).catch(() => {}); await p.waitForTimeout(300); si('... y el botón lleva a ellas', /Revisar la música/.test(await tx(p)));
  await p.goBack(); m = 0; await ve(p, 'papelera'); si('sin nada: «está vacía»', await hasta(async () => /La papelera está vacía/.test(await tx(p))), (await tx(p)).slice(0, 200)); await cierra(p); }
{ let rev = REV({ hay: false, cuando: '' }); const [p] = await abre({ 'api/dueno/revision': r => r.fulfill({ json: { revision: rev } }), 'api/dueno/revisar': r => r.fulfill({ json: { resultado: 1 } }) });
  await ve(p, 'revisar'); let t = await tx(p); si('sin haberse revisado nunca no dice que todo está bien', /Aún no se ha revisado/.test(t) && !/Todos los discos tienen portada|No hay canciones repetidas/.test(t), t.slice(0, 300));
  await p.click('[data-a="rev-ya"]'); await hasta(async () => /Se revisa en cuanto/.test(await tx(p)));
  const x = e => ({ r: 'a' + e, d: 'Disco ' + e, s: 200, e: e, no: '' }); rev = REV({ nRep: 1, rep: [{ t: 'Uno', a: 'Alguien', c: [x(1), x(2)] }] });
  si('ya revisada, se quita «Se revisa en cuanto la rocola esté libre»', await hasta(async () => { const t = await tx(p); return /Revisada/.test(t) && !/Se revisa en cuanto/.test(t); }, 14000));
  t = await tx(p); si('la que suena dice «cuando acabe de sonar»; la otra «en un momento»', /a la papelera en un momento/.test(t) && /a la papelera cuando acabe de sonar/.test(t), t.slice(0, 500)); await cierra(p); }
{ const [p] = await abre(); await ve(p, 'mas'); await ve(p, 'escondidas'); await p.reload(); await p.waitForFunction(() => !/Conectando/.test(document.querySelector('#v').textContent)); await p.waitForTimeout(400);
  const n = await p.evaluate(() => history.state && history.state.n | 0); si('recargada con dos vistas abiertas: la cuenta del gesto de regresar queda en cero', n === 0, n);
  await ve(p, 'diario'); await p.goBack(); await p.waitForTimeout(400); si('... y regresar cierra lo abierto a la primera', !/Diario/.test((await tx(p)).slice(0, 40)), (await tx(p)).slice(0, 60)); await cierra(p); }
{ let corta = false; const [p] = await abre({ 'api/dueno/buscar': r => corta ? r.abort() : r.fulfill({ json: { halla: { lista: [{ id: 'h', disco: false, t: 'Hallada de ' + new URL(r.request().url()).searchParams.get('q'), a: 'A', d: 'D' }] } } }) });
  await ve(p, 'escondidas'); const q = '#v input'; await p.fill(q, 'luna'); si('Escondidas busca', await hasta(async () => /Hallada de luna/.test(await tx(p))));
  corta = true; await p.fill(q, 'amor'); si('sin WiFi no deja lo de «luna» debajo de «amor»', await hasta(async () => !/Hallada de luna/.test(await tx(p)), 9000)); await cierra(p); }
{ let n = 0; const lista = () => n ? [] : [{ id: 'h', disco: true, t: 'Disco tal', a: 'A', d: 'Disco tal' }]; const [p] = await abre({ 'api/dueno/buscar': r => r.fulfill({ json: { halla: { lista: lista() } } }), 'api/dueno/esconder': r => { n = 1; return r.fulfill({ json: { resultado: { t: 'd', r: 'x', n: 'Disco tal' } } }); } });
  await ve(p, 'escondidas'); await p.fill('#v input', 'tal'); await hasta(async () => /Disco tal/.test(await tx(p))); await p.click('#v .t [data-a^="esc"], #v [data-a="esconde"]').catch(() => {}); await p.click('[data-a="esc-si"]').catch(() => {});
  si('al esconder un disco se quita de lo hallado', await hasta(async () => n == 1 && !/Disco tal/.test(await tx(p)), 6000), [n, (await tx(p)).slice(0, 250)]); await cierra(p); }
{ const [p, R] = await abre(); R.anuncio = { ...R.anuncio, on: true, dias: 0 }; await p.waitForTimeout(3200); await ve(p, 'anuncios'); await p.click('[data-a="an-guarda"]'); await p.waitForTimeout(400);
  si('un anuncio encendido sin días no se guarda, y lo dice', /Elige al menos un día/.test(await av(p)) && !R.ordenes.some(x => x.startsWith('api/t55/anuncio')), [await av(p), R.ordenes]);
  const c = await p.$('#v textarea, #v input[type=text]'); await c.fill('Mi letrero nuevo'); await p.waitForTimeout(200); await p.goBack(); await p.waitForTimeout(300); await ve(p, 'anuncios');
  si('salir sin guardar no pierde el texto', await p.evaluate(() => (document.querySelector('#v textarea, #v input[type=text]') || {}).value) == 'Mi letrero nuevo'); await cierra(p); }
{ let ya = true, sirve = 1; const [p] = await abre({ 'api/t55/encargado': r => r.fulfill({ json: { qr: { n: 21, d: '0'.repeat(112), cifrado: false, num: 'x' + ya, seg: 600, nombre: 'Ana', ...(ya ? { ya: true } : {}) } } }),
    'api/estado': async r => { const x = await r.fetch(), j = await x.json(); j.t55tel.qr = sirve; await r.fulfill({ response: x, json: j }); } });
  await ve(p, 'encargados'); await p.fill('#t2Nom', 'Ana'); await p.click('[data-a="enc-pide"]'); await p.waitForTimeout(400); si('encargado con nombre repetido: avisa que el de antes deja de servir', /su teléfono de antes deja de servir/.test(await tx(p)) && !!await p.$('#t2Cv'));
  ya = false; await p.fill('#t2Nom', 'Beto'); await p.click('[data-a="enc-pide"]'); await p.waitForTimeout(400); si('con nombre nuevo, sin aviso', !/deja de servir/.test(await tx(p)));
  await p.waitForTimeout(3100); sirve = 0; si('el QR ya usado se quita de la pantalla y lo dice', await hasta(async () => !await p.$('#t2Cv') && /ya quedó enlazado/.test(await tx(p)), 6000), (await tx(p)).slice(0, 300)); await cierra(p); }
{ const [p] = await abre({ 'api/subir': () => {}, 'api/ideas/subir': () => {} }); await ve(p, 'subir'); const f = await p.$('input[type=file]');
  if (!f) si('hay dónde elegir archivos', false); else { await f.setInputFiles({ name: 'a.mp3', mimeType: 'audio/mpeg', buffer: Buffer.alloc(2000) }); await p.waitForTimeout(200); await p.fill('#idAr', 'Alguien'); await p.fill('#idDi', 'Un disco'); await p.click('[data-a="sube-va"]'); await p.waitForTimeout(400);
    const a = /Subiendo/.test(await tx(p)); await p.goBack(); await p.waitForTimeout(300); await ve(p, 'subir'); si('salir y volver mientras sube: sigue diciendo que sube', a && /Subiendo/.test(await tx(p)), [a, (await tx(p)).slice(0, 200)]); } await cierra(p); }
{ let t0 = 0, corta = false; const [p] = await abre({ 'api/**': r => corta ? r.abort() : r.fallback() }); corta = true; await ve(p, 'revisar'); await p.waitForTimeout(3000); corta = false; t0 = Date.now();
  si('«Revisar la música» se lee en cuanto vuelve el WiFi (antes, hasta 10 s)', await hasta(async () => /Revisada/.test(await tx(p)), 12000) && Date.now() - t0 < 5000, Date.now() - t0); await cierra(p); }
await nav.close(); console.log('barrido70: ' + bien + ' bien, ' + mal + ' mal'); process.exit(mal ? 1 : 0);
