// LA PAUSA DEL MODO FIESTA EN LA PAGINA DE VERDAD, contra la rocola entera (la arranca fiesta-pausa/pagina.py): el boton sale solo en la fiesta, pausa, sigue,
// un doble toque no pausa y sigue, el segundo no camina, la portada y la tira dicen «En pausa» y «¿Que le pasa?» ofrece seguir. No es un telefono.
import { createRequire } from 'module'; const { chromium } = createRequire(import.meta.url)('playwright');
const [U, FOTOS] = process.argv.slice(2); let bien = 0, mal = 0;
const si = (n, ok, d) => { ok ? bien++ : mal++; console.log((ok ? 'BIEN  ' : 'MAL   ') + n + (ok ? '' : ' ' + JSON.stringify(d))) };
const b = await chromium.launch(), c = await b.newContext({ viewport: { width: 360, height: 780 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true }), p = await c.newPage();
const errores = []; p.on('pageerror', e => errores.push(e.message));
const srv = async () => (await (await fetch(U + '/api/estado')).json()).c59, pide = (r) => fetch(U + '/' + r, { method: 'POST' });
const hasta = async (f, ms = 6000) => { const t = Date.now(); for (;;) { if (await f()) return true; if (Date.now() - t > ms) return false; await p.waitForTimeout(120) } };
const B = '#v [data-a="pausa"]', hay = async () => await p.locator(B).count() > 0, foto = async n => { if (FOTOS) await p.screenshot({ path: FOTOS + '/' + n + '.png' }) };
const txt = async q => (await p.locator(q).count()) ? await p.locator(q).first().innerText() : '';
await p.goto(U); await p.waitForSelector('.con');
si('sin fiesta no hay boton de pausa', !(await hay()));
await p.evaluate(() => { const o = new MutationObserver(() => { const e = document.querySelector('#v [data-a="pausa"]'); if (e) { o.disconnect(); window.__toco = 1; e.click() } }); o.observe(document.querySelector('#v'), { childList: true, subtree: true }) });
await pide('api/c59/fiesta?on=1&libre=1');
si('con la fiesta sale «Pausar»', await hasta(async () => await hay() && /Pausar/.test(await txt(B)), 9000), await txt('.con'));
await p.waitForTimeout(1500);
si('el toque que iba a «Poner» justo cuando el centro cambia no pausa', await p.evaluate(() => window.__toco) == 1 && +(await srv()).fiesta.pausa.on == 0);
await p.evaluate(() => { const e = document.querySelector('[data-k=nuevo]'); if (e) e.remove() });
const cajas = await p.evaluate(() => [...document.querySelectorAll('.con button, [data-k=ponb]')].map(x => { const r = x.getBoundingClientRect(); return [x.dataset.a, r.left, r.right, r.width, r.height, r.top, r.bottom] }));
si('Regresar, Pausar en el centro y Saltar; «Poner una canción» abajo a lo ancho; nada encimado y de 44 o mas', cajas.map(x => x[0]).join() == 'regresar,pausa,saltar,poner-ir' && Math.abs((cajas[1][1] + cajas[1][2]) / 2 - 180) < 6
  && cajas[0][2] <= cajas[1][1] && cajas[1][2] <= cajas[2][1] && cajas[3][5] >= cajas[1][6] && cajas[3][3] > 300 && cajas.every(x => x[3] >= 44 && x[4] >= 44 && x[1] >= 8 && x[2] <= 352), cajas);
await foto('sonando'); await p.waitForTimeout(1800);
const aSeg = t => { const x = t.split(':'); return +x[0] * 60 + +x[1] };
await p.evaluate(() => { const l = () => (document.querySelector('[data-tp]') || {}).textContent || ''; document.addEventListener('click', () => { if (window.__vio) return; window.__vio = [l()]; setInterval(() => { const t = l(); if (t != __vio[__vio.length - 1]) __vio.push(t) }, 50) }, true) });
await p.locator(B).tap();
si('un toque: la rocola queda en pausa', await hasta(async () => +(await srv()).fiesta.pausa.on == 1));
si('... la portada dice «En pausa» y el boton «Seguir»', await hasta(async () => /En pausa/.test(await txt('.enp')) && /Seguir/.test(await txt(B))), [await txt('.enp'), await txt(B)]);
await p.waitForTimeout(3000); await foto('en-pausa'); await p.waitForTimeout(3000); const visto = await p.evaluate(() => __vio.slice());
si('el segundo no camina en pausa ni se regresa al tocar (a lo mas, el que iba a cambiar)', visto.length <= 2 && visto[1] !== '' && (visto.length < 2 || aSeg(visto[1]) - aSeg(visto[0]) == 1), visto);
await p.locator('[data-a="tab"][data-v="fila"]').first().tap();
si('la tira de abajo, en otra vista, dice «En pausa»', await hasta(async () => /En pausa/.test(await txt('#mini'))), await txt('#mini')); await foto('en-pausa-fila');
await p.locator('#nav [data-v="inicio"]').tap(); await p.waitForSelector(B);
await p.locator(B).tap();
si('otro toque: sigue', await hasta(async () => +(await srv()).fiesta.pausa.on == 0) && await hasta(async () => /Pausar/.test(await txt(B)) && !(await p.locator('.enp').count())));
await p.waitForTimeout(1500);
const q = await p.locator(B).boundingBox(); await p.touchscreen.tap(q.x + q.width / 2, q.y + 25); await p.waitForTimeout(160); await p.touchscreen.tap(q.x + q.width / 2, q.y + 25); await p.waitForTimeout(2500);
si('un doble toque se queda en pausa (no pausa y sigue)', +(await srv()).fiesta.pausa.on == 1, (await srv()).fiesta);
await p.locator('[data-a="ve"][data-v="pasa"]').first().tap(); await p.locator('[data-a="revisa"][data-v="nosuena"]').tap();
const seg = p.locator('#hoja button', { hasText: 'Seguir' }), hubo = await hasta(async () => await seg.count() > 0, 15000);
si('«¿Que le pasa?» → «No suena» dice que esta en pausa y ofrece seguir', hubo, (await txt('#hoja')).slice(0, 300)); await foto('que-le-pasa');
if (hubo) { await seg.first().tap(); si('... y ese boton la pone a seguir', await hasta(async () => +(await srv()).fiesta.pausa.on == 0)) }
await p.goto(U); await p.waitForSelector(B); await p.locator(B).tap(); await hasta(async () => +(await srv()).fiesta.pausa.on == 1);
// EL ENCARGADO (no ve la fiesta): su reloj quieto, dice «En pausa» y la letra va al renglon aunque se abra ya en pausa
if (process.env.U_ENC) {
  const e = await (await b.newContext({ viewport: { width: 360, height: 780 }, isMobile: true, hasTouch: true })).newPage();
  e.on('pageerror', x => errores.push(x.message));
  await e.goto(process.env.U_ENC); await e.waitForSelector('[data-k=now]');
  const tarjeta = async () => e.locator('[data-k=now]').innerText();
  si('el encargado: su tarjeta dice «En pausa»', await hasta(async () => /En pausa/.test(await tarjeta())), await tarjeta());
  const r = []; for (let i = 0; i < 6; i++) { r.push(await e.locator('[data-k=now] [data-tp]').first().innerText().catch(() => '')); await e.waitForTimeout(1000) }
  si('... y su reloj no camina', r[0] != '' && r.every(x => x == r[0]), r);
  await e.locator('[data-a="ve"][data-v="letra"]').tap(); await e.waitForTimeout(6000);
  const l = await e.evaluate(() => { const x = document.querySelector('#letra .ver.s'); return { hay: document.querySelectorAll('#letra .ver').length, y: x ? Math.round(x.getBoundingClientRect().top) : null, t: document.querySelector('#v').innerText.slice(0, 120) } });
  si('... la letra dice «En pausa»' + (l.y == null ? ' (esta cancion no trae renglon marcado)' : ' y el renglon de ahora se ve'), /En pausa/.test(l.t) && (l.y == null || (l.y > 0 && l.y < 700)), l);
  if (FOTOS) await e.screenshot({ path: FOTOS + '/encargado-letra.png' });
}
await pide('api/c59/fiesta?on=0');
si('al acabar la fiesta se quita la pausa, el boton se va y «Poner» vuelve al centro', await hasta(async () => !(await hay()) && !(await p.locator('.enp').count()) && await p.locator('.con [data-a="poner-ir"]').count() == 1 && !(await p.locator('[data-k=ponb]').count()), 9000));
await pide('api/c59/fiesta?on=1&libre=1');
await p.route('**/api/estado*', async r => { const x = await r.fetch(), j = await x.json(); if (j.c59 && j.c59.fiesta) { j.c59.fiesta.puede = 0 } await r.fulfill({ response: x, json: j }) });
si('en la fiesta, entre canciones, «Pausar» se queda en su lugar apagado', await hasta(async () => await p.locator(B + '.off').count() == 1 && await p.locator('[data-k=ponb]').count() == 1, 9000)); await p.waitForTimeout(1000);
await p.locator(B).tap({ force: true }); await p.waitForTimeout(700); si('... y tocarlo solo avisa', /nada sonando/.test(await txt('#av')) && +(await srv()).fiesta.pausa.on == 0, await txt('#av')); await foto('entre-canciones');
si('sin errores en la pagina', !errores.length, errores);
await b.close(); console.log(bien + ' bien, ' + mal + ' mal'); process.exit(mal ? 1 : 0);
