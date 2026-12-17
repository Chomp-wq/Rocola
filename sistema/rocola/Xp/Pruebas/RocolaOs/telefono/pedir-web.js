// (la 55, encargo TF) LA PAGINA DE PEDIR EN UN NAVEGADOR DE VERDAD, con el tamano de un celular (390x844, con toque) y con raton. La lanza pedir.sh (escena «web») contra la rocola que esta
// corriendo; TEL es la direccion del telefono (http://127.0.0.1:PUERTO/t/LLAVE) y CAPS la carpeta de las capturas.
//   node pedir-web.js        imprime «BIEN ...» o «MAL ...» y al final «TODO BIEN» o «HAY MAL»
const { chromium } = require('playwright');
const TEL = process.env.TEL, CAPS = process.env.CAPS || '.';
let bien = 0, mal = 0;
const si = (c, t) => { console.log((c ? 'BIEN  ' : 'MAL   ') + t); c ? bien++ : mal++; };
const dormir = ms => new Promise(r => setTimeout(r, ms));
const estado = async () => (await (await fetch(TEL + '/api/estado')).json());

(async () => {
  const navegador = await chromium.launch({ executablePath: '/usr/bin/google-chrome', args: ['--no-sandbox'] });
  const errores = [];
  const ctx = await navegador.newContext({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true, colorScheme: 'dark' });
  const p = await ctx.newPage();
  p.on('pageerror', e => errores.push('pageerror ' + e.message));
  p.on('console', m => { if (m.type() === 'error' && !/favicon/.test(m.location().url||'')) errores.push('console ' + m.text() + ' ' + (m.location().url||'')); });
  await p.goto(TEL + '/', { waitUntil: 'networkidle' });
  if (process.env.SOLO_APAGADA) { await dormir(1500); await p.screenshot({ path: CAPS + '/00-inicio-sin-pedir-apagada.png' }); await navegador.close(); process.exit(0); }
  await p.waitForSelector('#pdBarra:not(.oculto)', { timeout: 15000 });
  si(await p.isVisible('#pdBarra'), 'la tarjeta «PEDIR MUSICA» sale en el Inicio');
  await p.screenshot({ path: CAPS + '/01-inicio-vacio.png' });

  // ---- buscar y poner
  await p.click('#pdPon');
  si(await p.isVisible('#vPoner'), 'tocar «Poner una» abre la vista de buscar');
  await p.fill('#pdQ', 'tema');
  await p.waitForSelector('#pdRes button[data-pid]', { timeout: 15000 });
  const n = await p.locator('#pdRes button[data-pid]').count();
  si(n >= 3, 'buscar «tema» da ' + n + ' canciones de la rocola');
  await p.screenshot({ path: CAPS + '/02-buscar.png' });
  const t1 = await p.locator('#pdRes .pdi b').nth(0).textContent();   // (la 57) la fila de resultado es .pdi, con portada y el nombre completo
  await p.locator('#pdRes button[data-pid]').nth(0).click();
  await p.waitForFunction(() => document.querySelector('#pdRes button[data-pid]') && /Puesta/.test(document.querySelector('#pdRes button[data-pid]').textContent), null, { timeout: 8000 });
  si(true, 'poner la primera: el boton dice «Puesta ✓»');
  await dormir(500);
  let e = await estado();
  si(e.pedir.suena && e.pedir.suena.de === 'telefono' && e.pedir.creditos === 0, 'en la rocola suena ya, es «de telefono» y los creditos siguen en 0 (' + (e.pedir.suena && e.pedir.suena.t) + ')');
  await p.screenshot({ path: CAPS + '/03-puesta.png' });
  await dormir(700);
  await p.locator('#pdRes button[data-pid]').nth(1).click(); await dormir(450);
  await p.locator('#pdRes button[data-pid]').nth(2).click(); await dormir(600);
  e = await estado();
  si(e.pedir.cola.length === 2, 'la fila de la rocola tiene las otras dos');

  // ---- la fila
  await p.click('#vPoner [data-atras]');
  si(await p.isVisible('#pdBarra'), 'Volver regresa al Inicio');
  await p.click('#pdCol');
  await p.waitForSelector('#pdLista .pdr[data-k]', { timeout: 8000 });
  si(await p.locator('#pdLista .pdr[data-k]').count() === 2, 'la vista «La fila» lista las dos que siguen y la que suena');
  await p.screenshot({ path: CAPS + '/04-fila.png' });
  const k0 = await p.locator('#pdLista .pdr[data-k]').nth(0).getAttribute('data-k');
  const t0 = (await p.locator('#pdLista .pdr[data-k] b').nth(0).textContent()).replace(/^\d+\.\s*/, '');
  // mover la segunda hacia arriba: con el dedo (la 57) se arrastra «≡» (los ▲ ▼ quedan para el raton)
  const cdp = await ctx.newCDPSession(p);
  const asa = await p.locator('#pdLista .pdr[data-k]').nth(1).locator('.pdasa').boundingBox();
  const arriba = await p.locator('#pdLista .pdr[data-k]').nth(0).boundingBox();
  const ax = asa.x + asa.width / 2, ay = asa.y + asa.height / 2;
  const arrastra = async (tipo, yy) => cdp.send('Input.dispatchTouchEvent', { type: tipo, touchPoints: tipo === 'touchEnd' ? [] : [{ x: ax, y: yy }] });
  await arrastra('touchStart', ay);
  for (let i = 1; i <= 10; i++) { await arrastra('touchMove', ay + (arriba.y + 6 - ay) * i / 10); await dormir(30); }
  await arrastra('touchEnd', 0);
  await dormir(1000);
  e = await estado();
  si(e.pedir.cola[0].t.replace(/^\d+\s*/, '') !== t0.replace(/^\d+\s*/, ''), 'arrastrar «≡» de la segunda hasta arriba la pone primera (reordenar)');

  // ---- deslizar para quitar (toque real con CDP)
  const fila = p.locator('#pdLista .pdr[data-k]').nth(0);
  const caja = await fila.boundingBox();
  const y = caja.y + caja.height / 2, x0 = caja.x + caja.width - 40;
  const toque = async (tipo, x) => cdp.send('Input.dispatchTouchEvent', { type: tipo, touchPoints: tipo === 'touchEnd' ? [] : [{ x, y }] });
  await toque('touchStart', x0);
  for (let i = 1; i <= 8; i++) { await toque('touchMove', x0 - i * 20); await dormir(20); }
  await p.screenshot({ path: CAPS + '/05-deslizando.png' });
  await toque('touchEnd', 0);
  await p.waitForSelector('#pdUndo:not(.oculto)', { timeout: 8000 });
  e = await estado();
  si(e.pedir.cola.length === 1 && e.pedir.deshacer.hay, 'deslizar a la izquierda quita la cancion y sale «Quitada · Deshacer»');
  si((await p.textContent('#pdUndoT')).indexOf('Quitada') === 0, 'el aviso dice «Quitada · ...»');
  await p.screenshot({ path: CAPS + '/06-quitada-deshacer.png' });
  await p.click('#pdUndoB');
  await dormir(900);
  e = await estado();
  si(e.pedir.cola.length === 2 && !e.pedir.deshacer.hay, 'Deshacer la devuelve a la fila');
  // un deslizamiento corto no quita
  const f2 = p.locator('#pdLista .pdr[data-k]').nth(0), c2 = await f2.boundingBox(); const y2 = c2.y + c2.height / 2, xa = c2.x + c2.width - 40;
  const toque2 = async (tipo, x) => cdp.send('Input.dispatchTouchEvent', { type: tipo, touchPoints: tipo === 'touchEnd' ? [] : [{ x, y: y2 }] });
  await toque2('touchStart', xa); for (let i = 1; i <= 3; i++) { await toque2('touchMove', xa - i * 10); await dormir(20); } await toque2('touchEnd', 0);
  await dormir(700); e = await estado();
  si(e.pedir.cola.length === 2, 'un deslizamiento corto (30 px) no quita nada');

  // ---- transporte
  await p.click('#vCola .atras'); await dormir(300);
  await p.click('#pdSal'); await dormir(900);
  e = await estado();
  si(e.pedir.regresa === true, 'despues de saltar «Regresar» queda disponible');
  await p.screenshot({ path: CAPS + '/07-inicio-con-fila.png' });
  await p.click('#pdReg');
  for (let i = 0; i < 20; i++) { await dormir(300); e = await estado(); if (e.pedir.regresa === false) break; }
  si(e.pedir.regresa === false, 'Regresar vuelve a la anterior y ya no hay otra anterior');

  // ---- con raton: boton «Quitar» (puntero fino)
  const c2x = await browserContextRaton(navegador);
  si(c2x.quitar === true, 'con raton (puntero fino) la fila trae el boton «Quitar»');
  si(c2x.sinErrores, 'la pagina con raton no dio errores');

  si(errores.length === 0, 'sin errores de JS ni de consola en el recorrido' + (errores.length ? ': ' + errores.slice(0, 3).join(' | ') : ''));
  const ancho = await p.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1);
  si(ancho, 'ninguna vista se sale por el lado (sin desplazamiento horizontal)');
  await navegador.close();
  console.log(bien + ' bien y ' + mal + ' mal');
  console.log(mal === 0 ? 'TODO BIEN' : 'HAY MAL');
  process.exit(mal === 0 ? 0 : 1);
})().catch(e => { console.log('MAL   se cayo el recorrido: ' + e.message); console.log('HAY MAL'); process.exit(2); });

async function browserContextRaton(navegador) {
  const ctx = await navegador.newContext({ viewport: { width: 900, height: 800 }, colorScheme: 'light' });
  const p = await ctx.newPage(); const errs = [];
  p.on('pageerror', e => errs.push(e.message));
  await p.goto(TEL + '/', { waitUntil: 'networkidle' });
  await p.waitForSelector('#pdBarra:not(.oculto)', { timeout: 15000 });
  await p.click('#pdCol'); await p.waitForSelector('#pdLista .pdr[data-k]', { timeout: 8000 });
  const quitar = await p.locator('#pdLista .pdq').first().isVisible();
  await p.screenshot({ path: CAPS + '/08-raton-quitar.png' });
  await ctx.close();
  return { quitar, sinErrores: errs.length === 0 };
}
