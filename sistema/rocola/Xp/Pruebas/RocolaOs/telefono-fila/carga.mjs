// (la 57, telefono-fila) LO QUE HACE UN TELEFONO MIENTRAS SE MIDE (medida.sh): lo MISMO con la pagina de antes y con la nueva, solo con lo que las dos tienen
// (#pdPon, #pdQ, «Poner» = button[data-pid], #pdCol, «‹ Volver»). Chromium a 390x844 con toque; la rocola no se entera de cual es, solo de lo que pide.
//   node carga.mjs URL_DUENO [QUIETA_S BUSCA_S FILA_S]      Imprime «FASE nombre desde_ms hasta_ms» (hora de la maquina, ms) de cada fase.
//   1. prepara: pone una cancion (para que suene algo)   2. quieta: el Inicio abierto (la pagina pregunta el estado cada poco)
//   3. busca: palabra tras palabra, espera a que salgan los resultados (y, en la nueva, sus portadas), baja hasta el final; cada 3 pone la primera;
//      cada 4 abre «La fila» un momento   4. fila: «La fila» abierta   5. reposo: el Inicio quieto otra vez (QUIETA_S).
const PW = process.env.PW_DIR || '/home/claude/pwc';
const chromium = (await import(PW + '/node_modules/@sparticuz/chromium/build/index.js')).default;
const { chromium: pw } = await import(PW + '/node_modules/playwright-core/index.mjs');
const [TD, QS, BS, FS] = process.argv.slice(2);
const Q = (+QS || 35) * 1000, BU = (+BS || 60) * 1000, FI = (+FS || 30) * 1000;
const dormir = ms => new Promise(r => setTimeout(r, ms));
const b = await pw.launch({ executablePath: await chromium.executablePath(), args: chromium.args, headless: true });
const ctx = await b.newContext({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true, colorScheme: 'dark', locale: 'es-MX' });
const p = await ctx.newPage();
let pedidas = 0, portadas = 0;
p.on('request', r => { if (/api\/(pedir\/)?portada/.test(r.url())) pedidas++; });
p.on('response', r => { if (/api\/(pedir\/)?portada/.test(r.url()) && r.status() === 200) portadas++; });
await p.goto(TD + '/', { waitUntil: 'networkidle' });
await p.waitForSelector('#pdBarra:not(.oculto)', { timeout: 20000 });
const volver = async () => { const l = p.locator('.t:not(.oculto) [data-atras], .t:not(.oculto) .atras'); if (await l.count()) await l.first().click(); await dormir(300); };
const busca = async (q) => {
  await p.fill('#pdQ', q);
  await p.waitForFunction(q => { const r = document.querySelectorAll('#pdRes button[data-pid]'); return r.length > 0 || /Nada|nada/.test(document.getElementById('pdRes').textContent); }, q, { timeout: 10000 }).catch(() => { });
};
// 1. prepara
await p.click('#pdPon'); await busca('amor'); await p.locator('#pdRes button[data-pid]').first().click(); await dormir(1500); await volver();
// 2. quieta
let t = Date.now(); await dormir(Q); console.log('FASE quieta', t, Date.now());
// 3. busca
const PAL = ['luna', 'fuego', 'camino', 'corazon', 'lluvia', 'noche', 'bailar', 'grupo 1', 'otra', 'amor', 'disco de la luna', 'número 4'];
t = Date.now(); let i = 0;
while (Date.now() - t < BU) {
  const q = PAL[i % PAL.length];
  if (!(await p.isVisible('#vPoner'))) await p.click('#pdPon');
  await busca(q); await dormir(2500);
  await p.evaluate(() => window.scrollTo(0, document.body.scrollHeight)); await dormir(1200);
  if (i % 3 === 2) { const l = p.locator('#pdRes button[data-pid]:not([disabled])'); if (await l.count()) await l.first().click(); await dormir(600); }
  if (i % 4 === 3) { await volver(); await p.click('#pdCol'); await dormir(2000); await volver(); }
  await p.evaluate(() => window.scrollTo(0, 0));
  i++;
}
console.log('FASE busca', t, Date.now());
// 4. fila
if (await p.isVisible('#vPoner')) await volver();
await p.click('#pdCol'); t = Date.now(); await dormir(FI); console.log('FASE fila', t, Date.now());
// 5. reposo: otra vez el Inicio quieto, ya pasado el arranque de la rocola (lo de «quieta» cae en sus primeros 40 s, cuando aun lee la biblioteca)
await volver(); t = Date.now(); await dormir(Q); console.log('FASE reposo', t, Date.now());
console.log('BUSQUEDAS', i, 'PORTADAS_PEDIDAS', pedidas, 'PORTADAS_200', portadas);
await b.close();
