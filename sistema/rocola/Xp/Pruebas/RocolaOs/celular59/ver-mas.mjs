// ver-mas.mjs [PAGINA]: «Ver más» y «Ver las N de tu música» mientras Spotify todavía contesta: la lista que ya se abrió no se encoge ni brinca al llegar lo de Spotify.
//   NODE_PATH=$(npm root -g) [CHROME=...] [HTML=otra-pagina.html] node ver-mas.mjs [PUERTO]     (la rocola falsa de falso.mjs: no necesita la de verdad)
import { createRequire } from 'module';
import { nuevaRocola, servidor } from './falso.mjs';
const { chromium } = createRequire(import.meta.url)('playwright');
const PUERTO = +process.argv[2] || 19476, R = nuevaRocola(); servidor(R).listen(PUERTO, '127.0.0.1');
let bien = 0, mal = 0; const si = (q, v, d) => { v ? bien++ : mal++; console.log((v ? 'BIEN  ' : 'MAL   ') + q + (v || d === undefined ? '' : '   [' + JSON.stringify(d) + ']')); };
const b = await chromium.launch({ executablePath: process.env.CHROME || undefined, args: ['--no-sandbox'] }), p = await b.newPage({ viewport: { width: 390, height: 844 } });
const errs = []; p.on('pageerror', e => errs.push(e.message)); R.c59.nuevo = 0;
const C = (r, t, sp) => ({ ref: r, titulo: t, artista: 'Alguien', disco: 'Disco', seg: 200, spotify: sp ? 1 : 0, apagada: 0, tapa: '' });
const TOTAL = 45; let listo = false, vez = 0; const pide = [];
await p.route('**/api/c59/buscar*', async r => {
  const u = new URL(r.request().url());
  {
    const d = +u.searchParams.get('desde') || 0, t = u.searchParams.get('tipo'); pide.push([d, Date.now()]); if (!d) vez++;
    await new Promise(k => setTimeout(k, 60));
    return r.fulfill({ json: { q: u.searchParams.get('q'), local: Array.from({ length: Math.max(0, Math.min(20, TOTAL - d)) }, (_, i) => C('v' + vez + 'l' + (d + i), 'Mia ' + (d + i))), localTotal: TOTAL,
      spotify: listo && t == 'todo' ? [C('s1', 'De Spotify uno', 1), C('s2', 'De Spotify dos', 1)] : [], discos: [], artistas: [], buscando: listo ? 0 : 1, frenado: 0 } });
  }
});
const mias = () => p.evaluate(() => [...document.querySelectorAll('[data-k="loc"] b')].map(e => e.textContent).filter(t => t.startsWith('Mia')));
const espera = async (f, ms = 6000) => { const h = Date.now() + ms; while (Date.now() < h) { if (await f()) return true; await p.waitForTimeout(40); } return false; };
await p.goto(`http://127.0.0.1:${PUERTO}/t/LLAVE/`); await p.waitForSelector('#v .con [data-a="poner-ir"]'); await p.click('#v .con [data-a="poner-ir"]'); await p.waitForSelector('#q');
await p.fill('#q', 'mia');
si('salen las primeras 20', await espera(async () => (await mias()).length == 20), (await mias()).length);
await p.click('[data-a="mas-res"]');
si('«Ver más»: 40', await espera(async () => (await mias()).length == 40), (await mias()).length);
let menos = 999; for (let i = 0; i < 60; i++) { menos = Math.min(menos, (await mias()).length); await p.waitForTimeout(50); }   // (Spotify sigue buscando: se vuelve a preguntar)
si('mientras Spotify contesta, la lista no se encoge', menos >= 40, menos);
listo = true; si('llega lo de Spotify', await espera(() => p.evaluate(() => !!document.querySelector('[data-k="sp"]'))));
await p.waitForTimeout(300); let l = await mias();
si('... y siguen las 40 que se abrieron', l.length == 40, l.length);
si('en su orden y sin repetir', l.every((t, i) => t == 'Mia ' + i) && new Set(l).size == l.length, l.slice(16, 24));
si('... con «Ver más» para las que faltan', await p.evaluate(() => /40 de 45/.test(document.querySelector('[data-a="mas-res"]')?.textContent || '')));
await p.click('[data-a="mas-res"]').catch(() => {}); si('y se llega a las 45', await espera(async () => (await mias()).length == 45, 1500), (await mias()).length);
si('sin preguntas de mas a la rocola', pide.length <= 12, pide.length);
// otra busqueda empieza corta otra vez
await p.fill('#q', 'mia otra'); await p.waitForTimeout(900); l = await mias(); si('una búsqueda nueva empieza con lo suyo (5 y «Ver las 45»)', l.length == 5 && await p.evaluate(() => !!document.querySelector('[data-a="ver-tuyas"]')), l.length);
si('sin errores en la pagina', !errs.length, errs);
await b.close(); console.log(bien + ' bien, ' + mal + ' mal'); process.exit(mal ? 1 : 0);
