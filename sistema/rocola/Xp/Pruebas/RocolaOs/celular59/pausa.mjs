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
await pide('api/c59/fiesta?on=1&libre=1');
si('con la fiesta sale «Pausar»', await hasta(async () => await hay() && /Pausar/.test(await txt(B)), 9000), await txt('.con'));
await p.evaluate(() => { const e = document.querySelector('[data-k=nuevo]'); if (e) e.remove() });
const cajas = await p.evaluate(() => [...document.querySelectorAll('.con button')].map(x => { const r = x.getBoundingClientRect(); return [r.left, r.right, r.width, r.height] }));
si('los cuatro botones caben a 360 puntos, sin encimarse y de 44 o mas', cajas.length == 4 && cajas[0][0] >= 8 && cajas[3][1] <= 352 && cajas.every((x, i) => x[2] >= 44 && x[3] >= 44 && (!i || x[0] >= cajas[i - 1][1])), cajas);
await foto('sonando');
await p.locator(B).tap();
si('un toque: la rocola queda en pausa', await hasta(async () => +(await srv()).fiesta.pausa.on == 1));
si('... la portada dice «En pausa» y el boton «Seguir»', await hasta(async () => /En pausa/.test(await txt('.enp')) && /Seguir/.test(await txt(B))), [await txt('.enp'), await txt(B)]);
await p.waitForTimeout(3000); const t1 = await txt('[data-tp]'); await foto('en-pausa'); await p.waitForTimeout(3000); const t2 = await txt('[data-tp]');
si('el segundo no camina en pausa', t1 == t2 && t1 != '', [t1, t2]);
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
si('al acabar la fiesta se quita la pausa y el boton se va', await hasta(async () => !(await hay()) && !(await p.locator('.enp').count()), 9000));
si('sin errores en la pagina', !errores.length, errores);
await b.close(); console.log(bien + ' bien, ' + mal + ' mal'); process.exit(mal ? 1 : 0);
