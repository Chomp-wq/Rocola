// EL SEGUNDO Y LA LETRA DEL CELULAR CONTRA LA ROCOLA (25-12-2026), con la rocola entera: la letra va con lo que se OYE («oye»), el segundo ni brinca ni se
// regresa (sonando, al pausar, al seguir), y al acabar sola la cancion el nombre nuevo sale pronto. Lo corre fiesta-pausa/pagina.py con MJS=tiempo.mjs
//   (canciones cortas para el cambio solo: CORTAS=1 si las de los datos duran menos de 40 s)
import { createRequire } from 'module'; const { chromium } = createRequire(import.meta.url)('playwright'); const U = process.argv[2];
let bien = 0, mal = 0; const ok = (c, t, x) => { if (c) bien++; else mal++; console.log((c ? 'BIEN ' : 'MAL  ') + t, x === undefined ? '' : JSON.stringify(x)); };
const b = await chromium.launch(), c = await b.newContext({ viewport: { width: 360, height: 780 }, isMobile: true, hasTouch: true }), p = await c.newPage(); p.on('pageerror', e => ok(false, 'error en la pagina', e.message));
const espera = ms => p.waitForTimeout(ms), est = async () => { const a = Date.now(), r = await (await fetch(U + '/api/estado')).json(); r._t = (a + Date.now()) / 2 - (r.hace || 0); return r };
await p.route('**/api/c59/letra*', r => r.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ ref: 'x', titulo: 'x', sincronizada: 1, estado: 'si', renglones: Array.from({ length: 900 }, (_, i) => [i, 's' + i]) }) }));
await fetch(U + '/api/c59/fiesta?on=1&libre=1', { method: 'POST' });
await p.goto(U); await p.waitForSelector('.con'); await p.locator('.tapa').tap(); await p.waitForSelector('.r3'); await espera(700); await p.locator('.r3 [data-v=letra]').tap();   // (justo al abrirse, el reproductor no hace caso: los dobles toques)
 await p.waitForSelector('#letra .ver.s', { timeout: 9000 }); await espera(2500);
// cada cambio del renglon y del segundo, con su hora
await p.evaluate(() => { window.S = { l: [], s: [], n: [] }; let a = -9, z = '', n = ''; setInterval(() => { const l = document.querySelector('#letra .ver.s'), t = document.querySelector('.rb [data-tp]')?.textContent || '', q = document.querySelector('.rh .n2')?.textContent || ''; if (l && +l.dataset.i != a) { a = +l.dataset.i; S.l.push([Date.now(), a]) } if (t != z) { z = t; if (t) { const [m, s] = t.split(':'); S.s.push([Date.now(), m * 60 + +s]) } } if (q != n) { n = q; S.n.push([Date.now(), q]) } }, 10) });
const saca = () => p.evaluate(() => { const x = S; const y = JSON.parse(JSON.stringify(x)); x.l.length = x.s.length = x.n.length = 0; return y });
const media = v => v.reduce((a, x) => a + x, 0) / (v.length || 1), r2 = x => Math.round(x * 100) / 100;
{ await saca(); const v = []; for (let k = 0; k < 24; k++) { const e = await est(); v.push([e._t, e.c59.oye, e.c59.pos]); await espera(330) }
  const s = await saca(), en = (t, i) => { const x = v.reduce((m, y) => Math.abs(y[0] - t) < Math.abs(m[0] - t) ? y : m); return x[i] + (t - x[0]) / 1000 };
  ok(v.every(x => x[1] >= 0 && x[2] - x[1] > -.3 && x[2] - x[1] < 4), 'la rocola dice lo que se oye', v.slice(0, 2));
  const d = s.l.slice(1).map(x => x[1] - en(x[0], 1)), q = s.s.slice(1).map(x => x[1] - en(x[0], 2));
  ok(d.length > 4 && Math.abs(media(d)) < .3 && d.every(x => Math.abs(x) < .7), 'cada renglon se enciende cuando se oye (s antes)', [r2(media(d)), r2(Math.min(...d)), r2(Math.max(...d))]);
  ok(q.length > 4 && q.every(x => x < .35 && x > -1), 'el segundo es el de la rocola', [r2(Math.min(...q)), r2(Math.max(...q))]); }
const saltos = s => { const m = []; for (let i = 1; i < s.length; i++) { const d = s[i][1] - s[i - 1][1]; if (d < 0 || d > 1 + Math.max(0, Math.round((s[i][0] - s[i - 1][0]) / 1000 - 1))) m.push([s[i - 1][1], s[i][1], s[i][0] - s[i - 1][0]]) } return m };
for (let k = 0; k < 2; k++) {
  await saca(); await espera(1200); await p.locator('.rc [data-a=pausa]').tap(); await espera(3200); const e = await est(), dice = await p.evaluate(() => { const [m, s] = document.querySelector('.rb [data-tp]').textContent.split(':'); return m * 60 + +s });
  await p.locator('.rc [data-a=pausa]').tap(); await espera(6500); const s = await saca(); ok(e.c59.quieta == 1 && Math.abs(dice - e.c59.pos) < 1.6, 'en pausa dice el de la rocola', [dice, e.c59.pos]);
  ok(!saltos(s.s).length, 'al pausar y seguir el segundo no brinca ni se regresa', saltos(s.s)); ok(!saltos(s.l).length, 'ni la letra', saltos(s.l)); }
if (process.env.CORTAS) for (let k = 0; k < 2; k++) {   // la rocola cambia sola: cuanto tarda el nombre
  const de = async () => { const e = await est(); return e.pedir?.suena?.t }; const v0 = await de(), lim = Date.now() + 40000; let v = v0; await saca(); while (v == v0 && Date.now() < lim) { await espera(120); v = await de() } const t = Date.now(); await espera(2600); const s = (await saca()).n.filter(x => x[1] && x[1] != v0)[0];
  ok(v != v0 && s && s[0] - t < 1500, 'el nombre de la que sigue sale pronto (ms)', s ? s[0] - t : null); }
else { await saca(); const t = Date.now(); await p.locator('.rc [data-a=saltar]').tap(); let hay = 0; for (let k = 0; k < 40 && !hay; k++) { await espera(100); const x = await p.evaluate(() => [!!document.querySelector('.rb .av'), document.querySelector('.rb .tr').offsetHeight, document.querySelector('.rb [data-tp]').textContent]); if (!x[0] || x[1] < 18) { ok(false, 'la barra se queda en su lugar', x); break } if (Date.now() - t > 500 && x[2]) hay = Date.now() - t } ok(hay && hay < 3600, 'tras saltar, el segundo vuelve (ms)', hay); }
console.log(`${bien} bien, ${mal} mal`); await b.close(); process.exit(mal ? 1 : 0);
