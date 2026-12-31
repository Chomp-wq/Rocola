// letra-ajuste.mjs: los dos botones para mover la letra desde el celular del dueno (maqueta A). Contra la rocola falsa de falso.mjs; seis paginas, ~15 s.
//   NODE_PATH=$(npm root -g) [CHROME=...] node letra-ajuste.mjs [PUERTO=19480]     (usa 8 puertos seguidos)
import { createRequire } from 'module'; import fs from 'fs'; import { nuevaRocola, servidor } from './falso.mjs';
const { chromium } = createRequire(import.meta.url)('playwright'); let puerto = +process.argv[2] || 19480;
let bien = 0, mal = 0; const si = (q, v, d) => { v ? bien++ : mal++; console.log((v ? 'BIEN  ' : 'MAL   ') + q + (v || d === undefined ? '' : '   [' + JSON.stringify(d) + ']')); };
const nav = await chromium.launch({ executablePath: process.env.CHROME || undefined, args: ['--no-sandbox'] });
async function abre(f, o = {}) {
  const R = nuevaRocola(); Object.assign(R.c59, { nuevo: 0, avisos: [], lv: 3 }); R.c59.fiesta.on = 0; R.rojos = []; R.pos = R.oye = 33; if (f) f(R);
  const n = puerto++; servidor(R).listen(n, '127.0.0.1'); const p = await nav.newPage({ viewport: { width: o.w || 390, height: o.h || 844 } }); p.errs = []; p.on('pageerror', e => p.errs.push(e.message));
  if (o.rep0) await p.route(/\/t\/LLAVE\/$/, async r => { const x = await r.fetch(); await r.fulfill({ response: x, body: (await x.text()).replace('esc:1,rep:1}', 'esc:1,rep:0}') }); });
  await p.goto(`http://127.0.0.1:${n}/t/LLAVE/`); await p.waitForFunction(() => !/Conectando/.test(document.querySelector('#v').textContent)); await p.waitForTimeout(300);
  if (o.rep0) await p.click('[data-a="ve"][data-v="letra"]'); else if (R.rol != 'encargado') { await p.click('[data-a="rep"]'); await p.waitForSelector('.r3'); await p.waitForTimeout(550); await p.click('.r3 [data-v="letra"]'); }
  await p.waitForSelector(R.rol == 'encargado' ? '#v' : '#letra .ver'); await p.waitForTimeout(250); return [p, R];
}
const canta = p => p.evaluate(() => [...document.querySelectorAll('#letra .ver')].findIndex(e => e.classList.contains('s')));
const dice = p => p.evaluate(() => document.querySelector('.laj [role=status]')?.textContent || '');
const hay = (p, s) => p.evaluate(s => !!document.querySelector(s), s);
const tarde = '[data-a="la-mueve"][data-v="500"]', antes = '[data-a="la-mueve"][data-v="-500"]';
const solo = p => p.route('**/api/estado*', r => r.abort());   // (que nada mas que la respuesta del toque mueva la pagina)

{ const [p, R] = await abre(R => { R.pos = R.oye = 28.5; });
  si('en la letra sale «¿La letra no va a tiempo?» y nada mas', await hay(p, '[data-a="la-abre"]') && !await hay(p, tarde));
  await p.click('[data-a="la-abre"]'); si('al abrirlo: los dos botones, «Como llegó de internet» y normal apagado', await hay(p, tarde) && await hay(p, antes) && await dice(p) == 'Como llegó de internet' && await p.evaluate(() => document.querySelector('[data-a="la-normal"]').disabled));
  const c = await p.evaluate(() => [...document.querySelectorAll('.laj button')].map(e => { const r = e.getBoundingClientRect(); return [Math.round(r.width), Math.round(r.height), Math.round(r.right)]; })); si('todo mide 44 o más y cabe', c.every(x => x[0] >= 44 && x[1] >= 44 && x[2] <= 390), c);
  si('se canta el renglón 3 (30 s, uno cada 8)', await canta(p) == 3, await canta(p));
  R.lento = 1500; const t0 = Date.now(); await p.evaluate(() => { document.querySelector('#letra .ver').dataset.sigue = 'si'; });
  for (let i = 0; i < 5; i++) await p.click(tarde);
  si('«va tarde» 5 veces: se ve al momento, sin esperar a la rocola (ya el renglón 4)', await canta(p) == 4 && await dice(p) == 'La adelantaste 2.5 segundos' && Date.now() - t0 < 1500, [await canta(p), await dice(p)]);
  await p.waitForTimeout(3200); R.lento = 0;
  si('... llegaron las cinco órdenes y así se queda', R.letraAj == 2500 && await dice(p) == 'La adelantaste 2.5 segundos' && await canta(p) == 4, [R.letraAj, await dice(p)]);
  si('... sin volver a dibujar la letra (no parpadea)', await p.evaluate(() => document.querySelector('#letra .ver').dataset.sigue == 'si'));
  si('la orden lleva la canción', R.ordenes.filter(x => x.startsWith('api/c59/letra-ajuste')).every(x => /ref=x/.test(x) && /d=500/.test(x)), R.ordenes);
  for (let i = 0; i < 7; i++) { await p.click(antes); await p.waitForTimeout(220); } await p.waitForTimeout(400); si('«va adelantada» 7 veces: para el otro lado', R.letraAj == -1000 && await dice(p) == 'La atrasaste 1 segundo', await dice(p));
  await p.click('[data-a="la-normal"]'); await p.waitForTimeout(400); si('«Regresar a normal»', R.letraAj == 0 && await dice(p) == 'Como llegó de internet', await dice(p));
  await p.click(tarde); await p.waitForTimeout(400); si('medio segundo se dice «medio segundo»', await dice(p) == 'La adelantaste medio segundo', await dice(p));
  R.letraFalla = 1; await p.click(tarde); await p.waitForTimeout(700); si('si la rocola dice que no, regresa a lo que hay', await dice(p) == 'La adelantaste medio segundo', await dice(p)); R.letraFalla = 0;
  R.suena = { t: 'Otra que empieza', a: 'Alguien', de: 'cliente', pv: '', cv: '' }; await p.waitForFunction(() => /Otra que empieza/.test(document.querySelector('.rh').textContent), null, { timeout: 8000 }); await p.waitForSelector('[data-a="la-abre"]', { timeout: 6000 }).catch(() => {});
  si('en otra canción empieza cerrado', await hay(p, '[data-a="la-abre"]') && !await hay(p, tarde)); si('sin errores', !p.errs.length, p.errs); await p.close(); }
{ const [p, R] = await abre(R => { R.letraAj = 9500; }); await p.click('[data-a="la-abre"]'); await p.click(tarde); await p.waitForTimeout(400); const n = R.ordenes.length; await p.click(tarde); await p.waitForTimeout(400);
  si('a los 10 segundos ya no se mueve más, y lo dice', R.letraAj == 10000 && R.ordenes.length == n && await p.evaluate(() => /no se puede mover más/.test(document.querySelector('#av').textContent)), [R.letraAj, R.ordenes.length - n]); await p.close(); }
{ const [p] = await abre(R => { R.letraPlana = 1; }); si('una letra sin tiempos: sin botón', !await hay(p, '.laj')); await p.close(); }
{ const [p] = await abre(R => { R.sinAjuste = 1; }); si('con letra_ajuste=0: sin botón', !await hay(p, '.laj')); await p.close(); }
{ const [p] = await abre(R => { R.rol = 'encargado'; }); await p.click('[data-a="ve"][data-v="letra"], [data-a="rep"][data-v="letra"]').catch(() => {}); await p.waitForTimeout(700); si('el encargado: sin botón', !await hay(p, '.laj') && await hay(p, '#letra')); await p.close(); }
{ const [p] = await abre(null, { rep0: 1 }); await p.click('[data-a="la-abre"]'); await p.waitForTimeout(300);
  const r = await p.evaluate(() => { const b = document.querySelector('[data-a="la-normal"]').getBoundingClientRect(), n = document.querySelector('#nav').getBoundingClientRect(); return [b.bottom, n.top || innerHeight, n.height]; });
  si('sin el reproductor grande: también, y no lo tapa la barra de abajo', r[0] <= (r[2] ? r[1] : 844) && r[1] - r[0] < 45, r); if (process.env.FOTO) await p.screenshot({ path: process.env.FOTO }); si('sin errores ahí', !p.errs.length, p.errs); await p.close(); }
{ const [p] = await abre(null, { w: 320, h: 568 }); await p.click('[data-a="la-abre"]'); await p.waitForTimeout(300);
  const r = await p.evaluate(() => ({ an: document.documentElement.scrollWidth, letra: document.querySelector('#rl').clientHeight, corta: [...document.querySelectorAll('.laj button')].some(e => e.scrollWidth > e.clientWidth + 1 || e.scrollHeight > e.clientHeight + 2) }));
  si('en un celular chico (320 x 568) cabe todo y aún se ve la letra', r.an <= 320 && !r.corta && r.letra >= 60, r); await p.close(); }
for (const h of [560, 640]) { const [p, R] = await abre(R => { R.pos = R.oye = 90; }, { w: 360, h }); await solo(p);
  const sale = () => p.evaluate(() => { const a = document.querySelector('#letra .ver.s'), c = document.querySelector('#rl').getBoundingClientRect(); if (!a) return 'ninguno'; const r = a.getBoundingClientRect(); return r.top >= c.top - 1 && r.top + 24 <= c.bottom ? '' : [r.top, r.bottom, c.top, c.bottom].map(Math.round).join(' '); });
  await p.click('[data-a="la-abre"]'); await p.waitForTimeout(250); const a = await sale(); for (let i = 0; i < 20; i++) await p.click(tarde); await p.waitForTimeout(250); const b = await sale();
  si('360 x ' + h + ': al abrir y tras 20 toques, el renglón que se canta está a la vista', a === '' && b === '', [a, b]); await p.close(); }
// (barrido 70) sin WiFi un momento: el toque no llego; al volver la red dice lo que hay en la rocola
{ const [p, R] = await abre(); await p.click('[data-a="la-abre"]'); await p.route('**/api/**', r => r.abort()); await p.click(tarde); await p.waitForTimeout(1500);
  await p.unroute('**/api/**'); await p.waitForFunction(() => /Como llegó de internet/.test(document.querySelector('.laj [role=status]')?.textContent || ''), null, { timeout: 12000 }).catch(() => {});
  si('sin WiFi, el toque que no llegó no se queda como hecho', !R.letraAj && await dice(p) == 'Como llegó de internet', [R.letraAj, await dice(p)]); await p.close(); }
await nav.close(); console.log('letra-ajuste: ' + bien + ' bien, ' + mal + ' mal'); process.exit(mal ? 1 : 0);
