import chromium from '/home/claude/pwc/node_modules/@sparticuz/chromium/build/index.js';
import { chromium as pw } from '/home/claude/pwc/node_modules/playwright-core/index.mjs';
const [fase, T, OUT] = process.argv.slice(2);
const b = await pw.launch({ executablePath: await chromium.executablePath(), args: chromium.args, headless: true });
const p = await b.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, locale: 'es-MX' });
const errores = []; p.on('pageerror', e => errores.push(String(e)));
const foto = async n => { await p.waitForTimeout(700); await p.screenshot({ path: `${OUT}/${n}.png` }); console.log('foto', n); };
const tab = async t => { await p.click(`#nav button[data-t="${t}"]`); await p.waitForTimeout(500); };
const vis = async id => p.evaluate(i => { const e = document.getElementById(i); return !!e && e.offsetParent !== null; }, id);
await p.goto(T + '/', { waitUntil: 'networkidle' }); await p.waitForTimeout(2500);
const res = {};
try {
if (fase == 'uno') {
  // E1: las vistas del dueno se abren dentro de «Y mas» y se cierran al cambiar de pestana
  await tab('mas'); await foto('e1-1-y-mas');
  await p.click('[data-du="Semana"]'); await p.waitForTimeout(1500); await foto('e1-2-la-semana-dentro-de-y-mas');
  res.e1_semana_visible = await vis('vDuSemana'); res.e1_lista_mas_oculta = !(await vis('anFila'));
  res.e1_nav_mas = await p.evaluate(() => document.querySelector('#nav button[data-t="mas"]').className);
  await tab('inicio'); await foto('e1-3-inicio-sin-la-semana');
  res.e1_inicio_sin_semana = !(await vis('vDuSemana')); res.e1_pinicio_visible = await vis('pInicio');
  await tab('mas'); res.e1_mas_otra_vez_lista = (await vis('anFila')) && !(await vis('vDuSemana')); await foto('e1-4-y-mas-otra-vez-la-lista');
  // E2: el estado del anuncio dice lo mismo que el interruptor
  await p.click('#anFila'); await p.waitForTimeout(800);
  res.e2_antes = await p.textContent('#anEst'); await foto('e2-1-anuncio-apagado');
  await p.click('#anOn'); await p.fill('#anTx', 'Hoy 2x1 en micheladas hasta las 10'); await p.waitForTimeout(500);
  res.e2_sin_guardar = await p.textContent('#anEst'); await foto('e2-2-encendido-sin-guardar');
  await p.click('#anGuarda'); await p.waitForTimeout(2500);
  res.e2_guardado = await p.textContent('#anEst'); await foto('e2-3-encendido-guardado');
  await p.click('#anAtras'); await p.waitForTimeout(500);
  // E4: el MP3 roto sale en «Archivos danados» sin haberlo tocado (la medida de fondo no lo pudo abrir)
  let dan = 0;
  for (let i = 0; i < 60 && dan < 1; i++) {
    const r = await p.evaluate(async u => { await fetch(u + '/api/dueno/revisar', { method: 'POST' }); await new Promise(r => setTimeout(r, 4000)); const j = await (await fetch(u + '/api/dueno/revision', { cache: 'no-store' })).json(); return j.revision; }, T);
    dan = (r && r.nDan) || 0; res.e4_dan = r && r.dan; res.e4_intentos = i + 1;
  }
  await p.click('[data-du="Revisa"]'); await p.waitForTimeout(1500); await foto('e4-1-revisar-la-biblioteca');
  if (dan > 0) { await p.click('[data-du="RevDan"]'); await p.waitForTimeout(1200); await foto('e4-2-archivos-danados'); }
} else {
  // E3: con la llave segura encendida, este telefono (enlazado a la vieja) no puede agregar encargados: la tarjeta en gris y por que
  await tab('mas'); await p.waitForTimeout(1500);
  const c = await p.$('#t2Card'); if (c) await c.scrollIntoViewIfNeeded(); await foto('e3-1-encargados-en-gris');
  res.e3_clase = await p.evaluate(() => (document.getElementById('t2Card') || {}).className);
  res.e3_nota = await p.evaluate(() => { const e = document.getElementById('t2No'); return e && e.offsetParent !== null ? e.textContent : null; });
  res.e3_desactivado = await p.evaluate(() => document.getElementById('t2Pide').disabled && document.getElementById('t2Nom').disabled);
}
} catch (e) { res.fallo = String(e); }
res.errores_js = errores;
console.log(JSON.stringify(res, null, 1));
await b.close();
