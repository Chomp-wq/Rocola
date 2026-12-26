// letra-cambia.mjs [PAGINA]: la rocola cambia la letra de lo que suena a media cancion (alineada, o con la IA): el celular la vuelve a pedir, una sola vez.
//   NODE_PATH=$(npm root -g) node letra-cambia.mjs [../../../RocolaOs/Recursos/celular59.html]     (estado falso: no necesita la rocola)
import { createRequire } from 'module'; import fs from 'fs';
const { chromium } = createRequire(import.meta.url)('playwright');
const html = fs.readFileSync(process.argv[2] || new URL('../../../RocolaOs/Recursos/celular59.html', import.meta.url), 'utf8');
let bien = 0, mal = 0; const si = (q, v, d) => { v ? bien++ : mal++; console.log((v ? 'BIEN  ' : 'MAL   ') + q + (v || d === undefined ? '' : '   [' + JSON.stringify(d) + ']')); };
const b = await chromium.launch(), p = await b.newPage({ viewport: { width: 390, height: 844 } });
let lv = 1, falla = false, pedidas = 0; const errs = []; p.on('pageerror', e => errs.push(e.message));
await p.route('**/*', r => {
  const u = r.request().url();
  if (u.includes('api/c59/letra')) { pedidas++; if (falla) return r.abort(); return r.fulfill({ json: { ref: 'x', titulo: 'Uno', sincronizada: 1, estado: 'si', lv, renglones: lv == 1 ? [[1, 'vieja uno'], [20, 'vieja dos']] : [[1, 'nueva uno'], [4, 'nueva dos']] } }); }
  if (u.includes('api/estado')) return r.fulfill({ json: { suena: { hay: true, titulo: 'Uno', artista: 'Nadie' }, cola: 0, creditos: 0, hace: 0, c59: { lv, oye: 5, pos: 5, dur: 200 } } });
  if (u.includes('api/')) return r.fulfill({ json: {} });
  return r.fulfill({ contentType: 'text/html; charset=utf-8', body: html });
});
const ver = () => p.evaluate(() => [...document.querySelectorAll('#letra .ver')].map(e => e.textContent).join(' / '));
await p.goto('http://rocola.test/'); await p.waitForSelector('[data-v="letra"]'); await p.click('[data-v="letra"]'); await p.waitForTimeout(3500);
si('abre con la letra que hay', (await ver()).startsWith('vieja uno'), await ver());
lv = 2; await p.waitForTimeout(6000);
si('la rocola la cambio: el celular ensena la nueva', (await ver()).startsWith('nueva uno'), await ver());
let n = pedidas; await p.waitForTimeout(4000); si('sin cambios no la pide de mas', pedidas == n, pedidas - n);
falla = true; lv = 3; await p.waitForTimeout(6000);
si('si al volver a pedirla falla la red, se queda la que se ve', (await ver()).startsWith('nueva uno'), await ver());
si('sin errores en la pagina', !errs.length, errs);
await b.close(); console.log(bien + ' bien, ' + mal + ' mal'); process.exit(mal ? 1 : 0);
