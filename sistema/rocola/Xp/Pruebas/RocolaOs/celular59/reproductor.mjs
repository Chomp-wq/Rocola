// EL REPRODUCTOR GRANDE DEL CELULAR CONTRA LA ROCOLA ENTERA (la arranca fiesta-pausa/pagina.py con MJS=reproductor.mjs): lo que se mueve, se quita, se pausa y se salta desde ahi
// llega de verdad a la fila de la rocola, y la letra y los botones de abajo abren lo suyo. No es un telefono.
import { createRequire } from 'module'; const { chromium } = createRequire(import.meta.url)('playwright');
const [U, FOTOS] = process.argv.slice(2); let bien = 0, mal = 0;
const si = (n, ok, d) => { ok ? bien++ : mal++; console.log((ok ? 'BIEN  ' : 'MAL   ') + n + (ok ? '' : ' ' + JSON.stringify(d))) };
const b = await chromium.launch(), c = await b.newContext({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true }), p = await c.newPage(), cdp = await c.newCDPSession(p);
const errores = []; p.on('pageerror', e => errores.push(e.message));
const est = async () => (await fetch(U + '/api/estado')).json(), fila = async () => (await est()).pedir.cola.map(q => q.t), pide = r => fetch(U + '/' + r, { method: 'POST' });
const hasta = async (f, ms = 8000) => { const t = Date.now(); for (;;) { if (await f()) return true; if (Date.now() - t > ms) return false; await p.waitForTimeout(120) } };
const foto = async n => { if (FOTOS) await p.screenshot({ path: FOTOS + '/' + n + '.png' }) }, txt = async q => (await p.locator(q).count()) ? await p.locator(q).first().innerText() : '';
const dedo = async (x0, y0, x1, y1) => { const pt = (x, y) => [{ x: Math.round(x), y: Math.round(y) }]; await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: pt(x0, y0) }); for (let i = 1; i <= 10; i++) { await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: pt(x0 + (x1 - x0) * i / 10, y0 + (y1 - y0) * i / 10) }); await p.waitForTimeout(16) } await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] }) };
const ve = () => p.locator('#lista .n2').allInnerTexts();
await p.goto(U); await p.waitForSelector('.con'); await pide('api/c59/fiesta?on=1&libre=1'); await p.waitForSelector('#v [data-a="pausa"]');
await p.locator('#nav [data-v="fila"]').tap(); await p.locator('#mini [data-a="rep"]').tap(); await p.waitForSelector('.r3'); await p.waitForTimeout(500);
const f0 = await fila(); si('la barra de abajo abre el reproductor con la fila de verdad', f0.length >= 3 && (await ve()).join() == f0.join(), [f0, await ve()]); await foto('rep-fila');
{ const a = await p.locator('#lista .asa').nth(2).boundingBox(), z = await p.locator('#lista .asa').nth(0).boundingBox(); await dedo(a.x + 22, a.y + 22, z.x + 22, z.y + 14);
  const q = f0.slice(); q.unshift(q.splice(2, 1)[0]); si('arrastrar la tercera al primer lugar: la rocola la mueve', await hasta(async () => (await fila()).join() == q.join()), [q, await fila()]); await p.waitForTimeout(3000); si('... y en la pantalla queda igual', (await ve()).join() == q.join(), await ve()); }
{ const f = await fila(), a = await p.locator('#lista .ca').nth(1).boundingBox(); await dedo(280, a.y + 33, 60, a.y + 36); si('deslizar la segunda: la rocola la quita', await hasta(async () => (await fila()).join() == f.filter((x, i) => i != 1).join()), [f, await fila()]);
  await p.locator('#av button').tap(); si('Deshacer la regresa a su lugar', await hasta(async () => (await fila()).join() == f.join()), [f, await fila()]); await p.waitForTimeout(800); }
await p.locator('#v [data-a="pausa"]').tap(); si('Pausar desde ahi: la rocola queda en pausa y lo dice', await hasta(async () => +(await est()).c59.fiesta.pausa.on == 1 && /En pausa/.test(await txt('.rh'))), await txt('.rh')); await foto('rep-pausa');
await p.waitForTimeout(1200); await p.locator('#v [data-a="pausa"]').tap(); si('... y sigue', await hasta(async () => +(await est()).c59.fiesta.pausa.on == 0 && !/En pausa/.test(await txt('.rh'))), await txt('.rh'));
await p.locator('.r3 [data-v="letra"]').tap(); si('la letra (estas canciones no traen)', await hasta(async () => /no tiene letra/.test(await txt('#rl')), 25000), await txt('#rl')); await foto('rep-letra');
{ const s = (await est()).pedir.suena.t, sig = (await fila())[0]; await p.waitForTimeout(400); await p.locator('#v [data-a="saltar"]').tap(); si('Saltar desde ahi: suena la que seguia y arriba cambia el nombre', await hasta(async () => (await est()).pedir.suena?.t == sig && (await txt('.rh')).startsWith(sig), 12000), [s, sig, await txt('.rh')]); }
await p.locator('.r3 [data-v="poner"]').tap(); await p.fill('#q', 'Marisol'); await p.waitForSelector('#v [data-a="poner"]'); si('«Poner» abre el buscador', true);
{ const n = (await fila()).length; await p.locator('#v [data-a="poner"]').first().tap(); si('... y lo que se pone entra a la fila', await hasta(async () => (await fila()).length == n + 1), [n, await fila(), await txt('#av')]); }
await p.evaluate(() => history.back()); await p.waitForTimeout(700); si('regresar vuelve al reproductor', await p.locator('.r3').count() == 1);
await p.locator('.r3 [data-v="fila"]').tap(); await p.waitForTimeout(3000); si('con la fila al dia', (await ve()).join() == (await fila()).join(), [await ve(), await fila()]);
await p.locator('[data-a="rep-baja"]').tap(); await p.waitForTimeout(700); si('la flecha lo cierra', await p.locator('.r3').count() == 0);
si('sin errores en la pagina', !errores.length, errores); await b.close(); console.log(bien + ' bien, ' + mal + ' mal'); process.exit(mal ? 1 : 0);
