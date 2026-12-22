// (la 57, telefono-fila) LA FILA Y EL BUSCADOR DEL TELEFONO CON PORTADAS en un Chromium de verdad a 390x844 con toque (y con raton a 900x800). La lanza prueba.sh.
//   node fila.mjs URL_DUENO URL_ENCARGADO CARPETA [antes]   (antes: solo las fotos de buscar y de la fila, para el programa de antes de la 57)
//       PW_DIR: la carpeta con node_modules/playwright-core y node_modules/@sparticuz/chromium (de fabrica /home/claude/pwc)
// Imprime «BIEN ...» o «MAL ...» y al final «N bien y M mal».
const PW = process.env.PW_DIR || '/home/claude/pwc';
const chromium = (await import(PW + '/node_modules/@sparticuz/chromium/build/index.js')).default;
const { chromium: pw } = await import(PW + '/node_modules/playwright-core/index.mjs');
const [TD, TE, OUT, FASE] = process.argv.slice(2);
let bien = 0, mal = 0;
const si = (c, t) => { console.log((c ? 'BIEN  ' : 'MAL   ') + t); c ? bien++ : mal++; };
const dormir = ms => new Promise(r => setTimeout(r, ms));
const estado = async (u = TD) => (await (await fetch(u + '/api/estado')).json());
// la rocola toma el nombre del archivo («01 Titulo.mp3») para la biblioteca y la etiqueta para lo que suena: se comparan sin el numero de pista
const sn = t => String(t || '').replace(/^\d+\s+/, '');
const LARGA = 'La canción que nunca termina de sonar en la madrugada (versión en vivo desde el Auditorio)';
const b = await pw.launch({ executablePath: await chromium.executablePath(), args: chromium.args, headless: true });
const errores = [];
const nuevo = async (op) => {
  const ctx = await b.newContext(Object.assign({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true, colorScheme: 'dark', locale: 'es-MX' }, op || {}));
  const p = await ctx.newPage();
  p.on('pageerror', e => errores.push('pageerror ' + e.message));
  p.on('console', m => { if (m.type() === 'error' && !/api\/(pedir\/)?portada|\/favicon\.ico/.test(m.text() + (m.location().url || ''))) errores.push('console ' + m.text() + ' ' + (m.location().url || '').replace(/\/t\/[^\/]+/, '')); });
  return { ctx, p };
};
const foto = async (p, n) => { await dormir(700); await p.screenshot({ path: `${OUT}/${n}.png` }); console.log('foto', n); };
// todas las portadas (img) de un lugar ya cargadas, o el tiempo se acaba
const portadas = async (p, sel, ms = 12000) => {
  const hasta = Date.now() + ms; let r;
  while (true) {
    r = await p.$$eval(sel, l => { const im = l.filter(x => x.tagName === 'IMG'); return { img: im.length, listas: im.filter(x => x.complete && x.naturalWidth > 0).length, ancho: im.map(x => x.naturalWidth), vacias: l.length - im.length }; });
    if (r.img > 0 && r.listas === r.img) return r;
    if (Date.now() > hasta) return r;
    await dormir(250);
  }
};

const { ctx, p } = await nuevo();
await p.goto(TD + '/', { waitUntil: 'networkidle' });
await p.evaluate(() => { try { localStorage.removeItem('pdRecientes'); } catch (e) { } });
await p.waitForSelector('#pdBarra:not(.oculto)', { timeout: 15000 });

// ---- buscar
await p.click('#pdPon');
await p.locator('#pdQ').pressSequentially('noche', { delay: 60 });
await p.waitForSelector('#pdRes button[data-pid]', { timeout: 15000 });
await dormir(500);
const nres = await p.locator('#pdRes button[data-pid]').count();
if (FASE === 'antes') {
  await dormir(1500); await foto(p, 'antes-1-buscar');
  for (let i = 0; i < 4; i++) { await p.locator('#pdRes button[data-pid]').nth(i).click(); await dormir(900); }
  await p.click('#vPoner [data-atras]'); await dormir(400); await p.click('#pdCol'); await dormir(2500); await foto(p, 'antes-2-fila');
  await b.close(); console.log(bien + ' bien y ' + mal + ' mal'); process.exit(0);
}
si(nres >= 5, 'buscar «noche» da ' + nres + ' canciones de la rocola');
const pr = await portadas(p, '#pdRes .pdcv');
si(pr.img >= nres - 1 && pr.listas === pr.img, 'cada resultado trae su portada (' + pr.listas + ' de ' + pr.img + ' cargadas; ' + pr.vacias + ' sin portada: el disco de siempre)');
si(pr.ancho.every(w => w === 128), 'las portadas de la lista son de 128 px (' + [...new Set(pr.ancho)].join(',') + ')');
const nombres = await p.$$eval('#pdRes .pdi b', l => l.map(x => { const c = getComputedStyle(x); return { t: x.textContent, corta: c.textOverflow === 'ellipsis' || c.whiteSpace === 'nowrap' || x.scrollWidth > x.clientWidth + 1, alto: x.getBoundingClientRect().height }; }));
si(nombres.length === nres && nombres.every(x => !x.corta), 'ningun nombre se corta (sin «…», se parte en renglones)');
const larga = nombres.find(x => sn(x.t) === LARGA);
si(!!larga && larga.alto > 30, 'el nombre largo sale COMPLETO en ' + (larga ? Math.round(larga.alto / 20) : 0) + ' renglones');
await foto(p, '1-buscar');
const t1 = await p.locator('#pdRes .pdi b').nth(0).textContent();
for (let i = 0; i < 4; i++) {
  await p.locator('#pdRes button[data-pid]').nth(i).click();
  await p.waitForFunction(i => /Puesta/.test(document.querySelectorAll('#pdRes button[data-pid]')[i].textContent), i, { timeout: 8000 });
  await dormir(700);
}
let e = await estado();
si(e.pedir.suena && sn(e.pedir.suena.t) === sn(t1) && e.pedir.cola.length === 3, 'puse 4: suena la primera y 3 en la fila (' + e.pedir.cola.length + ')');
si(!!e.pedir.suena.pv && e.pedir.cola.every(x => !!x.pv), 'el estado trae el id de la portada de lo que suena y de la fila');
// las recientes
await p.click('#pdBorra'); await dormir(400);
const rec = await p.$$eval('#pdRec .pdrec', l => l.map(x => x.textContent));
si(rec.length === 1 && rec[0] === 'noche', 'con la caja vacia salen las busquedas recientes de este telefono (' + rec.join(', ') + ')');
await foto(p, '2-recientes');
await p.click('#pdRec .pdrec'); await p.waitForSelector('#pdRes button[data-pid]', { timeout: 8000 });
si((await p.inputValue('#pdQ')) === 'noche', 'tocar una reciente la vuelve a buscar');
await p.click('#pdBorra'); await p.click('#pdRec [data-rb]'); await dormir(300);
si((await p.locator('#pdRec .pdrec').count()) === 0, '«Borrar» quita las recientes');
// Spotify apagado en esta rocola: lo dice
await p.fill('#pdQ', 'cartas'); await p.waitForSelector('#pdRes button[data-pid]', { timeout: 8000 }); await dormir(800);
const pr2 = await portadas(p, '#pdRes .pdcv');
si(pr2.listas === pr2.img && pr2.img >= 1, 'la portada de 1400 px tambien sale (la rocola la lee reducida)');
await foto(p, '3-buscar-otra');

// ---- la fila
await p.click('#vPoner [data-atras]'); await dormir(300);
await p.click('#pdCol');
await p.waitForSelector('#pdLista .pdr[data-k]', { timeout: 8000 });
si((await p.locator('#pdLista .pdr[data-k]').count()) === 3, '«La fila» lista las 3 que siguen; la que suena va arriba');
const cab = await portadas(p, '#pdAhora .pdcv');
si(cab.listas === 1 && cab.ancho[0] === 256, 'arriba, lo que suena con su portada grande (' + cab.ancho.join(',') + ' px)');
si(await p.locator('#pdAhora .pdbg').count() === 1, 'y de fondo la misma portada, borrosa');
si(sn(await p.textContent('#pdAhora b')) === sn(t1), 'arriba dice lo que suena: «' + t1 + '»');
const fr = await portadas(p, '#pdLista .pdcv');
si(fr.listas === fr.img && fr.img >= 2, 'cada una de la fila con su portada (' + fr.listas + ' de ' + (fr.img + fr.vacias) + ')');
const fn = await p.$$eval('#pdLista .pdr b', l => l.every(x => { const c = getComputedStyle(x); return c.textOverflow !== 'ellipsis' && c.whiteSpace !== 'nowrap' && x.scrollWidth <= x.clientWidth + 1; }));
si(fn, 'en la fila tampoco se corta ningun nombre');
si(await p.locator('#pdLista .pdasa').first().isVisible(), 'con el dedo, cada una trae «≡» para arrastrarla');
si(!(await p.locator('#pdLista [data-a=sube]').first().isVisible()), 'con el dedo no salen ▲ ▼ (con raton si)');
si((await p.textContent('#pdCuenta')) === '3 canciones', 'dice cuantas siguen: «' + (await p.textContent('#pdCuenta')) + '»');
await p.evaluate(() => window.scrollTo(0, 0)); await foto(p, '4-fila');

// arrastrar la ULTIMA hasta arriba (toque de verdad con CDP)
const cdp = await ctx.newCDPSession(p);
const antes = (await estado()).pedir.cola.map(x => x.t);
const asa = await p.locator('#pdLista .pdasa').nth(2).boundingBox();
const primera = await p.locator('#pdLista .pdr[data-k]').nth(0).boundingBox();
const x = asa.x + asa.width / 2; let y = asa.y + asa.height / 2;
const toque = async (tipo, yy) => cdp.send('Input.dispatchTouchEvent', { type: tipo, touchPoints: tipo === 'touchEnd' ? [] : [{ x, y: yy }] });
await toque('touchStart', y);
const meta = primera.y + 6; const pasos = 12;
for (let i = 1; i <= pasos; i++) { await toque('touchMove', y + (meta - y) * i / pasos); await dormir(30); }
await foto(p, '5-arrastrando');
await toque('touchEnd', 0);
await dormir(1200);
e = await estado();
si(e.pedir.cola[0].t === antes[2] && e.pedir.cola[1].t === antes[0] && e.pedir.cola[2].t === antes[1], 'arrastrar «≡» de la tercera hasta arriba la pone primera (' + e.pedir.cola.map(x => x.t.slice(0, 18)).join(' | ') + ')');
const pintada = await p.$$eval('#pdLista .pdr[data-k] b', l => l.map(x => x.textContent));
si(pintada[0] === antes[2], 'y la pagina la pinta primera');

// deslizar a la izquierda para quitar y Deshacer (como antes)
const fila = await p.locator('#pdLista .pdr[data-k]').nth(1).boundingBox();
const y2 = fila.y + fila.height / 2, x0 = fila.x + fila.width - 120;
const toque2 = async (tipo, xx) => cdp.send('Input.dispatchTouchEvent', { type: tipo, touchPoints: tipo === 'touchEnd' ? [] : [{ x: xx, y: y2 }] });
await toque2('touchStart', x0); for (let i = 1; i <= 8; i++) { await toque2('touchMove', x0 - i * 22); await dormir(20); } await toque2('touchEnd', 0);
await p.waitForSelector('#pdUndo:not(.oculto)', { timeout: 8000 });
e = await estado();
si(e.pedir.cola.length === 2 && e.pedir.deshacer.hay, 'deslizar a la izquierda sigue quitando (y sale «Quitada · Deshacer»)');
await foto(p, '6-quitada-deshacer');
await p.click('#pdUndoB'); await dormir(1000);
e = await estado();
si(e.pedir.cola.length === 3, 'Deshacer la devuelve');
// un arrastre que no llega a otra fila no mueve nada
const asa2 = await p.locator('#pdLista .pdasa').nth(0).boundingBox(); const antes2 = (await estado()).pedir.cola.map(x => x.t);
y = asa2.y + asa2.height / 2;
await toque('touchStart', y); await toque('touchMove', y + 8); await dormir(30); await toque('touchMove', y + 14); await toque('touchEnd', 0); await dormir(900);
si(JSON.stringify((await estado()).pedir.cola.map(x => x.t)) === JSON.stringify(antes2), 'un arrastre corto (14 px) no mueve nada');
// Saltar desde los botones redondos de arriba
await p.click('#pdAhora [data-p=sal]'); await dormir(1200);
e = await estado();
si(e.pedir.suena && sn(e.pedir.suena.t) === sn(antes2[0]) && e.pedir.cola.length === 2, '«Saltar» de arriba salta a la siguiente');
await p.waitForFunction(t => document.querySelector('#pdAhora b') && document.querySelector('#pdAhora b').textContent.replace(/^\d+\s+/, '') === t, sn(antes2[0]), { timeout: 5000 }).catch(() => { });
si(sn(await p.textContent('#pdAhora b')) === sn(antes2[0]), 'y arriba cambia a la nueva');
await p.evaluate(() => window.scrollTo(0, 0)); await foto(p, '7-fila-despues-de-saltar');

// ---- el encargado (T2): ve la fila con portadas; no quita
const T2 = await nuevo();
await T2.p.goto(TE + '/', { waitUntil: 'networkidle' }); await T2.p.waitForSelector('#pdBarra:not(.oculto)', { timeout: 15000 });
await T2.p.click('#pdCol'); await T2.p.waitForSelector('#pdLista .pdr[data-k]', { timeout: 8000 });
const tr = await portadas(T2.p, '#pdLista .pdcv, #pdAhora .pdcv');
si(tr.listas === tr.img && tr.img >= 2, 'el telefono del encargado tambien ve las portadas');
await T2.ctx.close();

// ---- con raton y en claro: ▲ ▼ y «Quitar» como antes; sin «≡»
const R = await nuevo({ viewport: { width: 900, height: 800 }, deviceScaleFactor: 1, hasTouch: false, isMobile: false, colorScheme: 'light' });
await R.p.goto(TD + '/', { waitUntil: 'networkidle' }); await R.p.waitForSelector('#pdBarra:not(.oculto)', { timeout: 15000 });
await R.p.click('#pdCol'); await R.p.waitForSelector('#pdLista .pdr[data-k]', { timeout: 8000 });
si(await R.p.locator('#pdLista .pdq').first().isVisible() && !(await R.p.locator('#pdLista .pdasa').first().isVisible()), 'con raton: ▲ ▼ y «Quitar»; sin «≡»');
const c0 = (await estado()).pedir.cola.map(x => x.t);
await R.p.locator('#pdLista .pdr[data-k]').nth(1).locator('[data-a=sube]').click(); await dormir(900);
si((await estado()).pedir.cola[0].t === c0[1], '▲ en la segunda la pone primera');
await portadas(R.p, '#pdLista .pdcv'); await foto(R.p, '8-raton-claro');
await R.ctx.close();

// ---- la rocola: solo sirve lo apuntado
const raro = await fetch(TD + '/api/pedir/portada?id=000000000000'); const corto = await fetch(TD + '/api/pedir/portada?id=..%2F..%2Fetc');
si(raro.status === 404 && corto.status === 404, 'una portada que la rocola no apunto da 404 (nada de rutas que mande el telefono)');
const sin = await fetch(TD.replace(/\/t\/[^/]+$/, '/t/xxxxxxxx') + '/api/pedir/portada?id=' + e.pedir.suena.pv);
si(sin.status === 401, 'sin llave: 401');
const ok = await fetch(TD + '/api/pedir/portada?id=' + e.pedir.suena.pv);
si(ok.status === 200 && ok.headers.get('content-type') === 'image/jpeg', 'con llave: el JPEG (' + ok.status + ')');

si(errores.length === 0, 'sin errores de JS ni de consola' + (errores.length ? ': ' + errores.slice(0, 3).join(' | ') : ''));
const ancho = await p.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1);
si(ancho, 'ninguna vista se sale por el lado');
await b.close();
console.log(bien + ' bien y ' + mal + ' mal');
process.exit(mal === 0 ? 0 : 1);
