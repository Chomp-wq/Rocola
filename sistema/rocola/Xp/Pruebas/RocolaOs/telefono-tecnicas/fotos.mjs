// (la 55, telefono-tecnicas) LAS FOTOS DEL TELEFONO a 390x844 (Chromium de verdad, por Playwright) de la hoja de las tecnicas y de las herramientas de Bocinas.
//   node fotos.mjs URL_DEL_TELEFONO CARPETA [antes]   (antes: solo Billar y Bocinas, para el programa de antes, donde todo eso sale en gris)
//       PW_DIR: la carpeta con node_modules/playwright-core y node_modules/@sparticuz/chromium (de fabrica /home/claude/pwc)
// Las preguntas («¿Tocar los clics?»...) son el dialogo propio del telefono (confirm): no salen en la foto; su texto queda en preguntas.json.
const PW = process.env.PW_DIR || '/home/claude/pwc';
const chromium = (await import(PW + '/node_modules/@sparticuz/chromium/build/index.js')).default;
const { chromium: pw } = await import(PW + '/node_modules/playwright-core/index.mjs');
import { writeFileSync } from 'fs';
const [T, OUT, FASE] = process.argv.slice(2);
const b = await pw.launch({ executablePath: await chromium.executablePath(), args: chromium.args, headless: true });
const p = await b.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, locale: 'es-MX' });
const errores = [], preguntas = []; p.on('pageerror', e => errores.push(String(e)));
let acepta = false; p.on('dialog', async d => { preguntas.push(d.message()); if (acepta) await d.accept(); else await d.dismiss(); });
const espera = ms => p.waitForTimeout(ms);
const foto = async n => { await espera(900); await p.screenshot({ path: `${OUT}/${n}.png` }); console.log('foto', n); };
const arriba = async () => { await p.evaluate(() => window.scrollTo(0, 0)); await espera(300); };
const mira = async sel => { const e = p.locator(sel).first(); await e.scrollIntoViewIfNeeded(); await p.evaluate(() => window.scrollBy(0, 220)); await espera(300); };
const tab = async t => { await p.click(`#nav button[data-t="${t}"]`); await espera(1200); };
const sec = async s => { await p.click(`#ajc [data-a="sec"][data-s="${s}"]`); await espera(1800); };
const bot = l => `#ajc button[data-a="bot"][data-l^="${l}"]`;
const toca = async l => { const e = p.locator(bot(l)).first(); await e.scrollIntoViewIfNeeded(); await e.click(); await espera(1800); };
const inter = n => `#ajc button.int[data-n="${n}"]`;
const atras = async () => { await p.click('#ajc [data-a="atras"]'); await espera(1500); };
const res = {};
await p.goto(T + '/', { waitUntil: 'networkidle' }); await espera(2500);
if (FASE == 'antes') {
  await tab('aj'); await sec('billar'); await mira(bot('Técnicas de procesamiento')); await foto('antes-1-billar-boton-tecnicas');
  await p.click('#ajc [data-a="atras"]'); await espera(1500); await sec('bocinas'); await mira(bot('Camino')); await foto('antes-6-bocinas-para-tu-equipo');
  console.log(JSON.stringify({ errores_js: errores })); await b.close(); process.exit(errores.length ? 1 : 0);
}
try {
  await tab('aj'); await sec('billar');
  await mira(bot('Técnicas de procesamiento')); await foto('1-billar-boton-tecnicas');
  await toca('Técnicas de procesamiento');
  res.titulo = await p.textContent('#ajc h2');
  res.interruptores = await p.$$eval('#ajc button.int', l => l.map(x => x.getAttribute('data-n')));
  await arriba(); await foto('2-tecnicas-arriba');
  await mira(inter('Las dos zonas al mismo tiempo')); await foto('3-tecnicas-abajo');
  // la tecnica 1 encendida y en «Radio»
  await arriba(); await p.click(inter('Procesamiento tipo radio')); await espera(1800);
  await p.click('#ajc button[data-a="opc"][data-v="2"]'); await espera(1800);
  res.radio_grado = await p.$$eval('#ajc button[data-a="opc"].s', l => l.map(x => x.textContent));
  await arriba(); await foto('4-tecnica-1-encendida-en-radio');
  await p.click(inter('Procesamiento tipo radio')); await espera(1500);
  // sin el modo billar: en gris con el motivo
  await atras(); await p.click(inter('Modo billar')); await espera(1800);
  await toca('Técnicas de procesamiento');
  res.motivos = await p.$$eval('#ajc .mot', l => l.map(x => x.textContent));
  await arriba(); await foto('5-tecnicas-sin-modo-billar');
  await atras(); await p.click(inter('Modo billar')); await espera(1800);
  await atras(); await sec('bocinas');
  await mira(bot('Camino')); await foto('6-bocinas-para-tu-equipo');
  // las hojas de las tecnicas 9, 10, 11 y 13
  await toca('Retraso…'); await arriba(); await foto('7-retraso');
  await toca('Tocar los clics');                           // la pregunta sale (y se contesta «No»: no suena nada)
  await mira(bot('Leer la grabación')); await foto('8-retraso-abajo');
  await atras();
  await toca('Tope…');
  // el escalon que sono mal, como lo pone el deslizador (la misma orden que la pagina)
  await p.evaluate(async () => { const r = await fetch('api/ajustes/ver?s=bocinas&p=0&h=tope'); const a = (await r.json()).aj;
    a.t.forEach((t, ti) => t.f.forEach((f, fi) => { if (f.k == 'd' && f.n.startsWith('Primer escal')) window._pon = 's=bocinas&p=0&h=tope&t=' + ti + '&f=' + fi + '&n=' + encodeURIComponent(f.n) + '&v=6'; }));
    await fetch('api/ajustes/pon?' + window._pon, { method: 'POST' }); });
  await espera(3500);
  await toca('Tocar las ráfagas');
  await arriba(); await foto('9-tope');
  await mira(bot('Usar este tope')); await foto('10-tope-abajo');
  res.usar_tope_gris = await p.locator(bot('Usar este tope')).first().isDisabled();
  await atras();
  await toca('Graves…'); await toca('Tocar los tonos'); await arriba(); await foto('11-graves');
  await mira('#ajc button.int[data-n="Usar este paso alto"]'); await foto('12-graves-abajo');
  await atras();
  await toca('Camino…'); await arriba(); await foto('13-camino');
  await atras();
} catch (e) { res.fallo = String(e); }
res.errores_js = errores; res.preguntas = preguntas;
writeFileSync(`${OUT}/preguntas.json`, JSON.stringify({ preguntas }, null, 1) + '\n');
console.log(JSON.stringify(res, null, 1));
await b.close();
process.exit(res.fallo || errores.length || preguntas.length < 3 ? 1 : 0);
