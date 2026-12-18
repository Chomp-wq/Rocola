// (la 58, telefono58) node capturas.mjs URL_DUENO CARPETA [dark|light] [solo]  -> fotos de cada apartado del telefono (Chromium 390x844 con toque). PW_DIR como en telefono-fila.
const PW = process.env.PW_DIR || '/home/claude/pwc';
const chromium = (await import(PW + '/node_modules/@sparticuz/chromium/build/index.js')).default;
const { chromium: pw } = await import(PW + '/node_modules/playwright-core/index.mjs');
const [TD, OUT, ESQ = 'dark', SOLO = ''] = process.argv.slice(2);
const fs = await import('fs'); fs.mkdirSync(OUT, { recursive: true });
const dormir = ms => new Promise(r => setTimeout(r, ms));
const b = await pw.launch({ executablePath: await chromium.executablePath(), args: chromium.args, headless: true });
const ctx = await b.newContext({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true, colorScheme: ESQ, locale: 'es-MX' });
const p = await ctx.newPage();
const errores = [];
p.on('pageerror', e => errores.push('pageerror ' + e.message));
p.on('console', m => { if (m.type() === 'error' && !/portada/.test(m.text() + (m.location().url || ''))) errores.push('console ' + m.text()); });
const quiero = n => !SOLO || SOLO.split(',').some(s => n.startsWith(s));
const foto = async (n, full = false) => { if (!quiero(n)) return; await dormir(900); await p.screenshot({ path: `${OUT}/${n}.png`, fullPage: full }); console.log('foto', n); };
await p.goto(TD + '/', { waitUntil: 'networkidle' });
await p.waitForSelector('#nav:not(.oculto)', { timeout: 20000 });
// unas canciones en la fila para que algo suene
const est = await p.evaluate(async () => (await (await fetch(location.pathname.replace(/\/?$/, '/') + 'api/estado', { cache: 'no-store' })).json()).pedir);
if (!est.suena && est.cola.length < 3) {
  await p.evaluate(() => ve('Poner')); await dormir(400);
  await p.locator('#pdQ').pressSequentially('noche', { delay: 30 });
  await p.waitForSelector('#pdRes button[data-pid]', { timeout: 15000 }); await dormir(600);
  for (let i = 0; i < 5; i++) { await p.locator('#pdRes button[data-pid]').nth(i).click(); await dormir(700); }
  await p.evaluate(() => ve(''));
}
await dormir(4000);
await p.evaluate(() => window.scrollTo(0, 0));
await foto('01-inicio', false);
await p.evaluate(() => window.scrollTo(0, 700)); await foto('01b-inicio-abajo'); await p.evaluate(() => window.scrollTo(0, 1400)); await foto('01c-inicio-mas-abajo'); await p.evaluate(() => window.scrollTo(0, 0));
const vistas = ['Poner', 'Cola', 'Bit', 'Dia', 'Reab', 'Sis', 'Fila', 'Per', 'Pant', 'Sub', 'Diario', 'Rec', 'DuSemana', 'DuRevisa', 'DuEsc'];
let n = 2;
for (const v of vistas) {
  const nom = String(n++).padStart(2, '0') + '-inicio-' + v;
  if (!quiero(nom)) continue;
  if (v.startsWith('Du')) { await p.evaluate(() => { ve(''); irTab('mas'); window.scrollTo(0, 0); }); await dormir(400); const sel = '[data-du="' + v.slice(2) + '"]'; if (!(await p.$(sel))) { console.log('no hay', sel); continue; } await p.click(sel); } else await p.evaluate(x => { irTab('inicio'); ve(x); window.scrollTo(0, 0); }, v);
  if (v === 'Poner') { await p.locator('#pdQ').fill(''); await p.locator('#pdQ').pressSequentially('amor', { delay: 30 }); await dormir(1500); }
  if (v === 'Cola') console.log('cola', await p.evaluate(() => [matchMedia('(pointer:fine)').matches, document.querySelectorAll('#pdLista .pdcont').length, document.querySelector('#pdLista .pdacc') ? getComputedStyle(document.querySelector('#pdLista .pdacc')).display : 'x']));
  await foto(nom);
}
await p.evaluate(() => { ve(''); irTab('aj'); });
await p.waitForSelector('#ajc [data-a="sec"]', { timeout: 20000 });
await foto('20-ajustes');
const secs = await p.$$eval('#ajc [data-a="sec"]', l => l.map(x => x.getAttribute('data-s')));
let k = 21;
for (const s of secs) {
  const nom = k++ + '-ajustes-' + s.replace(/[^a-z0-9]/gi, '');
  if (!quiero(nom)) continue;
  await p.evaluate(() => irTab('aj'));
  await p.waitForSelector('#ajc [data-a="sec"]', { timeout: 20000 });
  await p.click(`#ajc [data-a="sec"][data-s="${s}"]`);
  await dormir(1500);
  await foto(nom);
}
await p.evaluate(() => { irTab('mas'); window.scrollTo(0, 0); });
await foto('40-ymas');
await p.evaluate(() => window.scrollTo(0, 700)); await foto('41-ymas-abajo');
if (await p.$('#anFila')) { await p.evaluate(() => window.scrollTo(0, 0)); await p.click('#anFila'); await foto('42-ymas-anuncios'); }
await p.evaluate(() => { irTab('inicio'); ve(''); window.scrollTo(0, 0); }); if (await p.$('#apBoton')) { await p.click('#apBoton'); await foto('43-algo-paso'); }
console.log('secciones', secs.join(' '));
console.log('errores', errores.length, errores.slice(0, 5).join(' | '));
await b.close();
