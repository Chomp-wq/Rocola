// (la 58, telefono58) node dedos.mjs URL_DUENO [40] -> lista lo que se toca y mide menos de 40 px (botones, campos) en cada apartado; los interruptores y enlaces con area invisible (:before) salen igual. Al final «TOTAL n».
const PW = process.env.PW_DIR || '/home/claude/pwc';
const chromium = (await import(PW + '/node_modules/@sparticuz/chromium/build/index.js')).default;
const { chromium: pw } = await import(PW + '/node_modules/playwright-core/index.mjs');
const [TD, MIN = '40'] = process.argv.slice(2);
const dormir = ms => new Promise(r => setTimeout(r, ms));
const b = await pw.launch({ executablePath: await chromium.executablePath(), args: chromium.args, headless: true });
const ctx = await b.newContext({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true, colorScheme: 'dark', locale: 'es-MX' });
const p = await ctx.newPage();
await p.goto(TD + '/', { waitUntil: 'networkidle' });
await p.waitForSelector('#nav:not(.oculto)', { timeout: 20000 });
await dormir(2500);
const total = {};
const mide = async (vista) => {
  await dormir(1200);
  const l = await p.evaluate((min) => {
    const r = [];
    for (const e of document.querySelectorAll('button,a[href],input,select,textarea,summary,[role=button],label.sw,[data-a]')) {
      const s = getComputedStyle(e); if (s.visibility === 'hidden' || s.display === 'none') continue;
      const q = e.getBoundingClientRect(); if (q.width === 0 || q.height === 0) continue;
      if (e.type === 'hidden') continue;
      let x = e; let vis = true; while (x) { if (getComputedStyle(x).display === 'none') { vis = false; break; } x = x.parentElement; } if (!vis) continue;
      if (e.type === 'range') { if (q.height < 28) r.push(['range', Math.round(q.width) + 'x' + Math.round(q.height)]); continue; }
      const t = (e.innerText || e.value || e.getAttribute('aria-label') || e.title || e.id || e.className || e.tagName).replace(/\s+/g, ' ').trim().slice(0, 40);
      if (q.height < min || (q.width < min && e.tagName !== 'INPUT')) r.push([t, Math.round(q.width) + 'x' + Math.round(q.height)]);
    }
    return r;
  }, +MIN);
  const u = {}; for (const [t, d] of l) { const k = t + ' ' + d; u[k] = (u[k] || 0) + 1; }
  const ks = Object.keys(u); total[vista] = ks.length;
  if (ks.length) console.log('== ' + vista + ': ' + ks.map(k => k + (u[k] > 1 ? ' (x' + u[k] + ')' : '')).join(' | '));
};
await p.evaluate(() => { ve(''); window.scrollTo(0, 0); }); await mide('inicio');
for (const v of ['Poner', 'Cola', 'Bit', 'Dia', 'Reab', 'Sis', 'Fila', 'Per', 'Pant', 'Sub', 'Diario', 'Rec']) {
  const ok = await p.evaluate((v) => { try { ve(''); ve(v); return true } catch (e) { return false } }, v);
  if (ok) await mide('inicio-' + v);
}
await p.evaluate(() => { ve(''); irTab('aj'); });
await p.waitForSelector('#ajc [data-a="sec"]', { timeout: 20000 });
await mide('ajustes');
const secs = await p.$$eval('#ajc [data-a="sec"]', l => l.map(x => x.getAttribute('data-s')));
for (const s of secs) {
  await p.evaluate(() => irTab('aj')); await p.waitForSelector('#ajc [data-a="sec"]', { timeout: 20000 });
  await p.click(`#ajc [data-a="sec"][data-s="${s}"]`); await mide('ajustes-' + s);
}
await p.evaluate(() => { irTab('mas'); window.scrollTo(0, 0); }); await mide('ymas');
console.log('TOTAL', Object.values(total).reduce((a, b) => a + b, 0), JSON.stringify(total));
await b.close();
