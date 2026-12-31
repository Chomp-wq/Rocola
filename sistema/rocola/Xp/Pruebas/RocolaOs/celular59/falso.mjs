// Rocola de mentira para probar la pagina del celular (celular59.html) sin la rocola: contesta el contrato de api/c59 y las rutas de siempre,
// apunta cada orden que llega y deja que la prueba cambie el estado. Uso suelto: node falso.mjs PUERTO
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const AQUI = path.dirname(fileURLToPath(import.meta.url));
const HTML = process.env.HTML || path.join(AQUI, '../../../RocolaOs/Recursos/celular59.html');   // (HTML: otra pagina, para comparar con la de antes)
export const CSP = "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; img-src 'self'; manifest-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'";
export const MALO = 'Don\'t "Stop" <img src=x onerror=window.__mal=1> & </script> fin';
export const LARGO = 'Una canción con un nombre larguísimo que no cabe en un renglón del celular ni en dos porque sigue y sigue (versión en vivo desde la Arena, remasterizada)';
const C = (ref, titulo, artista, mas = {}) => Object.assign({ ref, titulo, artista, disco: 'Disco ' + artista, seg: 200, spotify: 0, apagada: 0, tapa: 'p' + ref }, mas);

export function nuevaRocola() {
  const titulos = [['De música ligera', 'Soda Stereo', 'moneda'], ['Persiana americana', 'Soda Stereo', 'celular'], ['Matador', 'Los Fabulosos Cadillacs', 'encargado'], ['La célula que explota', 'Caifanes', 'nada'], [LARGO, 'Un grupo de nombre también muy largo para probar', 'celular'], [MALO, MALO, 'moneda']];
  let k = 100;
  const R = {
    ordenes: [], peticiones: 0, caida: false, quitado: false, rol: 'dueno', aj: { p: 0 }, quitada: null,
    cola: titulos.map(([t, a, por]) => ({ k: ++k, t, a, de: por == 'celular' ? 'telefono' : 'cliente', pv: 'p' + k, cv: '', por })),
    suena: { t: 'Lamento boliviano', a: 'Los Enanitos Verdes', de: 'cliente', pv: 'p1', cv: '' },
    pos: 83, dur: 221, vol: { pct: 70, db: -10, mudo: false }, noche: { on: true, desde: 46, textoDesde: '23:00', pct: 80, min: 40, max: 100, prueba: 0 },
    c59: { aleatorio: 0, repetir: 0, nuevo: 1, cambios: 2, version: 59, respaldo: 'Hace 3 días', silencio: { on: 0, texto: '' }, avisos: [{ id: 'd1', tono: 'ojo', texto: 'Queda poco espacio en el disco', mas: 'Quedan 2 GB.', boton: 'Ver la papelera', ruta: 'api/c59/visto' }], fiesta: { on: 0, hasta: '8:00 AM', libre: 0, puede: 1, pausa: { on: 0, desde_seg: 0 }, lista: [{ ok: 1, texto: 'Hay internet' }, { ok: 0, texto: 'El volumen está bajo', boton: 'Arreglar', ruta: 'api/reabrir' }] }, inf: { on: 1, animo: 0, porque: 'Lamento boliviano', cinco: [1, 2, 3, 4, 5].map(i => ({ id: 'i' + i, titulo: 'Infinita ' + i, artista: 'Banda ' + i, porque: 'mismo género', spotify: i % 2, tapa: 'pi' + i })) }, ab: { on: 1, lado: 'ahora', que: 'Mejor claridad' } },
    anuncio: { on: false, texto: '2x1 hasta las 9', dias: 31, desde: 1080, hasta: 1260, max: 60, sale: false }, mon: { on: false }, algo: null,
    sistema: { resumen: 'Sistema 59', texto: 'Estás al día.', fase: 'quieto', fraccion: -1, detalle: '', motivo: '', trabaja: false, lista: false, puedeMirar: true, programa: '', progAviso: '', progLista: false, noReabre: '', reabreTexto: 'Calla unos segundos.', puedeBajar: false, noReinicia: '', reiniciaTexto: 'Reinicia la rocola.' },
    bitacora: { fase: '', texto: '', nombre: '' }, diagnostico: { fase: '', texto: '' },
    perfiles: { activo: 'semana', min: 40, max: 100, lista: [['semana', 'Entre semana'], ['finde', 'Fin de semana'], ['evento', 'Evento'], ['limpieza', 'Limpieza']].map(([k, n]) => ({ k, n, vol: 70, mudo: false, noche: true, npct: 80, billar: true })) },
  };
  return R;
}
function estado(R) {
  const enc = R.rol == 'encargado';
  const fila = R.cola.slice(0, 24).map((q, i) => ({ id: 1000 + q.k, seg: 200, min: 2 + i * 3, por: q.por }));
  const c59 = enc ? { fila, resta: R.dur - R.pos, pos: R.pos, oye: R.oye, dur: R.dur } : Object.assign({ fila, resta: R.dur - R.pos, oye: R.oye }, R.c59);   // oye: lo que se oye (sin el, la letra va con pos)
  const E = {
    nombre: enc ? 'Ana' : 'Teléfono del Dueño', suena: { hay: !!R.suena, titulo: R.suena?.t, artista: R.suena?.a, deLaCasa: false }, cola: R.cola.length, creditos: R.creditos ?? 2, version: 'sistema-59',
    pedir: { on: true, creditos: R.creditos ?? 2, suena: R.suena, cola: R.cola.slice(0, 24).map(({ por, ...q }) => q), mas: Math.max(0, R.cola.length - 24), regresa: false, motivoRegresa: 'No hay canción anterior.', salta: true, motivoSalta: '', spotify: { ok: true, aviso: '' }, deshacer: R.quitada ? { hay: true, t: R.quitada.q.t, seg: 5 } : { hay: false }, inf: { on: !!R.c59.inf?.on, animo: R.c59.inf?.animo || 0, sigue: 'Infinita 1', de: 'local', aviso: '' }, tope: 6 },
    c59, t55tel: enc ? { rol: 'encargado' } : { rol: 'dueno', agrega: true, agregaSeguro: true, avisoEnlazar: false }, algoPaso: { on: true },
  };
  if (!enc) Object.assign(E, {
    spotify: { disponible: true, encendida: false }, volumen: R.vol, noche: R.noche, anuncio: R.anuncio, mon: R.mon, sistema: R.sistema, reabrir: { posible: true, motivo: '', texto: 'La rocola se cierra y vuelve a abrir.' }, bitacora: R.bitacora, diagnostico: R.diagnostico,
    ideas: { avisos: R.rojos || [], fila: { creditos: R.creditos ?? 2, suena: { t: R.suena?.t, a: R.suena?.a, pos: R.pos, dur: R.dur }, sigue: [], mas: 0 }, diario: { noches: [] }, perfiles: R.perfiles, subida: { puede: true, motivo: '', ultimo: '', tope: 524288000 }, pantalla: { libre: true, motivo: '' }, recorrido: { puede: true, motivo: '', suena: false, lado: '', restan: 0, ultimos: [{ cuando: 'ayer', zonas: [{ z: 'La barra', n: 'bien' }] }] } },
  });
  return E;
}
// la letra de lo que suena, con lo que el dueno la movio (R.letraAj, ms; sin tiempos: R.letraPlana)
const letra = R => Object.assign({ ref: 'x', titulo: R.suena?.t, sincronizada: R.letraPlana ? 0 : 1, renglones: Array.from({ length: 40 }, (_, i) => [Math.max(0, i * 8 - (R.letraAj || 0) / 1000), i == 12 ? LARGO : 'Renglón número ' + i + ' de la letra']), estado: 'si', lv: R.c59.lv || 0 }, R.rol == 'encargado' || R.letraPlana || R.sinAjuste ? {} : { aj: R.letraAj || 0 });
const FILAS = [
  { k: 'i', n: 'Modo noche', d: 'Baja el volumen de noche.', v: 1, nuevo: true },
  { k: 'd', n: 'Volumen de noche', d: '', v: 80, min: 40, max: 100, paso: 5, tv: '80 %', fab: '80 %', tx: Array.from({ length: 13 }, (_, i) => 40 + i * 5 + ' %') },
  { k: 'e', n: 'Sonido', d: 'Cuál cadena suena.', v: 1, o: ['Normal', 'Modo billar', 'Otra forma con nombre largo'] },
  { k: 'b', b: [{ t: 'Probar el pitido' }, { t: 'Solo en la rocola', fuera: true, g: 'x' }] },
  { k: 't', t: 'Todo bien.', luz: 1 }, { k: 't', t: 'Disco casi lleno.', luz: 2, grande: true },
  { k: 'l', el: true, sel: 0, i: [['Memoria 1', 'puesta'], ['Memoria 2', '']] },
  { k: 'barra', f: 0.4 }, { k: 'curva', hz: [20, 100, 1000, 10000, 20000], fijo: [-10, 0, 1, 0, -3], tuya: [0, 2, 0, -2, 0], suma: [-10, 2, 1, -2, -3] }, { k: 'x' },
];
const SECCIONES = [['sonido', 'Sonido'], ['bocinas', 'Bocinas'], ['billar', 'Billar'], ['spotify', 'Spotify'], ['cielo', 'Cielo'], ['pantalla', 'Pantalla'], ['equipo', 'Equipo'], ['actualizaciones', 'Actualizaciones'], ['archivos', 'Archivos'], ['telefono', 'Teléfono']].map(([id, nombre]) => ({ id, nombre, sub: '', luz: 0 }));
const ENC_POST = /^api\/(pedir\/(poner|saltar|regresar|mover)|t55\/algo-paso|c59\/siguiente)$/;
const ENC_GET = /^api\/(estado|pedir\/buscar|pedir\/portada|portada|c59\/(buscar|disco|artista|letra))$/;

export function servidor(R) {
  const manda = (res, st, j) => { const t = JSON.stringify(j), ya = () => { res.writeHead(st, { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store' }); res.end(t); }; if (R.lento) setTimeout(ya, R.lento); else ya(); };   // (R.lento: un WiFi lento)
  return http.createServer((req, res) => {
    const u = new URL(req.url, 'http://x'), m = u.pathname.match(/^\/t\/LLAVE\/(.*)$/);
    R.peticiones++;
    if (R.caida) { req.socket.destroy(); return; }
    if (!m) { res.writeHead(404); res.end(); return; }
    const r = m[1], q = Object.fromEntries(u.searchParams), post = req.method == 'POST';
    req.resume();
    if (r == '') { res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8', 'Content-Security-Policy': CSP }); res.end(fs.readFileSync(HTML, 'utf8').split('\n<!--ENLAZA\n')[0]); return; }
    if (r.startsWith('api/pedir/portada') || r.startsWith('api/portada') || r.startsWith('icono') || r == 'api/pantalla.jpg') {
      const n = [...String(q.id || r)].reduce((a, c) => a + c.charCodeAt(0), 0) * 47 % 360;
      res.writeHead(200, { 'Content-Type': 'image/svg+xml' }); res.end(`<svg xmlns="http://www.w3.org/2000/svg" width="100" height="100"><rect width="100" height="100" fill="hsl(${200 + n % 90},60%,40%)"/><circle cx="50" cy="50" r="28" fill="hsl(${220 + n % 60},60%,20%)"/></svg>`); return;
    }
    if (r == 'manifest.webmanifest') { manda(res, 200, {}); return; }
    if (R.quitado) { res.writeHead(401); res.end('401'); return; }
    if (R.rol == 'encargado' && !(post ? ENC_POST : ENC_GET).test(r)) { R.ordenes.push('403 ' + r); manda(res, 403, { error: 'Este teléfono no puede hacer eso.' }); return; }
    if (post) R.ordenes.push(r + u.search);
    const E = () => manda(res, 200, estado(R));
    const ok = x => manda(res, 200, Object.assign({ ok: 1 }, x, estado(R)));
    if (!post) {
      if (r == 'api/estado') return E();
      if (r == 'api/pedir/buscar') return manda(res, 200, { busca: { q: q.q, local: [], spotify: { estado: 'ok', lista: [] } } });
      if (r == 'api/c59/buscar') {
        if (q.q.startsWith('nada')) return manda(res, 200, { q: q.q, local: [], localTotal: 0, spotify: [], discos: [], artistas: [], frenado: 0 });
        const n = q.q.startsWith('muchas') ? 200 : 8;
        return manda(res, 200, { q: q.q, local: Array.from({ length: n }, (_, i) => C('l' + i, i == 1 ? MALO : i == 2 ? LARGO : 'Canción ' + i, i == 1 ? MALO : 'Artista ' + i, { apagada: i == 3 ? 1 : 0 })), localTotal: n, spotify: [0, 1, 2].map(i => C('s' + i, 'En Spotify ' + i, 'Otro ' + i, { spotify: 1 })), discos: [{ clave: 'd1', disco: MALO, artista: 'Soda Stereo', anio: 1990, canciones: 3, seg: 600, spotify: 0, tapa: 'pd1' }], artistas: [{ clave: 'a1', artista: 'Soda Stereo', discos: 4, canciones: 40, spotify: 0, tapa: 'pa1' }], frenado: 0 });
      }
      if (r == 'api/c59/disco') return manda(res, 200, { disco: 'Canción animal', artista: 'Soda Stereo', anio: 1990, genero: 'Rock en español', seg: 2400, tapa: 'pd1', canciones: Array.from({ length: 12 }, (_, i) => C('t' + i, i ? 'Pista ' + i : LARGO, 'Soda Stereo')) });
      if (r == 'api/c59/artista') return manda(res, 200, { artista: 'Soda Stereo', mejores: [C('m1', 'En la ciudad de la furia', 'Soda Stereo'), C('m2', 'Persiana americana', 'Soda Stereo')], discos: [{ clave: 'd1', disco: 'Canción animal', artista: 'Soda Stereo', anio: 1990, canciones: 12, seg: 2400, spotify: 0, tapa: 'pd1' }] });
      if (r == 'api/c59/letra') return manda(res, 200, letra(R));
      if (r == 'api/c59/apagar-que') return manda(res, 200, { suena: R.suena?.t, fila: R.cola.length, creditos: 2 });
      if (r == 'api/c59/cambios') return manda(res, 200, { cambios: [{ id: 'c1', cuando: 'hoy 9:10 PM', que: 'Volumen de noche', de: '80 %', a: '70 %', puede: 1 }, { id: 'c2', cuando: 'ayer', que: MALO, de: 'sí', a: 'no', puede: 0 }] });
      if (r == 'api/c59/revisa') return manda(res, 200, { pasos: [{ ok: 1, texto: 'La tarjeta de sonido está puesta' }, { ok: 0, texto: 'El volumen está en silencio' }], final: 'Quita el silencio y vuelve a probar.', boton: 'Sonar un pitido', ruta: 'api/c59/pitido' });
      if (r == 'api/c59/nuevo') return manda(res, 200, { renglones: ['El celular es nuevo.', 'Puedes mover la fila con el dedo.'] });
      if (r == 'api/c59/noche-hoy') return manda(res, 200, { fecha: 'lunes 21 de diciembre', canciones: 64, monedas: 41, celular: 9, cortes: 0, pico: '10 PM', horas: [['8 PM', 3], ['9 PM', 9], ['10 PM', 21], ['11 PM', 12], ['12 AM', 8], ['1 AM', 4]], parejas: { si: 62, de: 64, no: [[MALO, 'Casi no tiene grave']] }, antes: [{ fecha: 'domingo', canciones: 40, monedas: 30 }, { fecha: 'sábado', canciones: 90, monedas: 70 }] });
      if (r == 'api/dueno/semana') return manda(res, 200, { semana: { rango: '15 al 21 de diciembre', total: 210, dif: '+12 %', sube: true, pasada: 188, dias: ['L', 'M', 'M', 'J', 'V', 'S', 'D'].map((l, i) => ({ l, a: 10 + i * 8, p: 15 + i * 5 })), fuerte: 'domingo', horas: Array.from({ length: 9 }, (_, i) => ({ h: (20 + i) % 24, n: i * 5, pico: i == 8 })), pico: '4 h', picoN: 40 } });
      if (r == 'api/dueno/revision') return manda(res, 200, { revision: { hay: true, cuando: 'hoy', discos: 120, canciones: 1400, corriendo: false, nPar: 1, nRep: 1, nSin: 1, nDan: 1, par: [{ k: 'p1', n: ['Los Bukis', 'Bukis'], d: [3, 1] }], rep: [{ t: MALO, a: 'Alguien', c: [{ r: 'r1', d: LARGO, s: 200 }, { r: 'r2', d: 'Otro', s: 201, no: 'está en la fila' }] }], sin: [{ n: 'Un disco', a: 'Alguien' }], dan: [{ r: 'r3', t: '', a: 'Alguien', m: 'no abre' }], jun: [{ k: 'j1', n: 'Café Tacuba', v: ['Cafe Tacvba'] }], pap: [{ p: 'pp', n: 'Vieja.mp3', dia: '1 de diciembre', quedan: 10 }] } });
      if (r == 'api/dueno/escondidas') return manda(res, 200, { escondidas: { lista: [{ t: 'c', r: 'e1', n: MALO, a: 'Alguien', dia: '2 de diciembre' }], canciones: 1, discos: 0 } });
      if (r == 'api/dueno/buscar') return manda(res, 200, { halla: { lista: [{ id: 'h1', disco: false, t: 'Canción hallada', a: 'Alguien', d: 'Su disco' }] } });
      if (r == 'api/ajustes') return manda(res, 200, { aj: { secciones: SECCIONES } });
      if (r == 'api/ajustes/ver') {
        if (q.s == 'archivos') return manda(res, 200, { aj: { s: 'archivos', p: 0, h: '', titulo: 'Archivos', sub: '', nativo: 'archivos', t: [] } });
        return manda(res, 200, { aj: { s: q.s, p: +q.p, h: q.h || '', nombre: q.s, titulo: q.h ? 'Más de ' + q.s : (SECCIONES.find(x => x.id == q.s) || {}).nombre, sub: 'Lo de esta sección.', pestanas: q.s == 'cielo' && !q.h ? ['Fondo', 'Letra', 'Fiestas'] : null, t: [{ titulo: 'Lo de siempre', f: FILAS }, { titulo: '', f: [{ k: 'b', b: [{ t: 'Abrir más' }] }] }] } });
      }
      if (r == 'api/ajustes/papelera') return manda(res, 200, { aj: { papelera: [{ n: MALO, carpeta: false, mb: 3 }, { n: 'Un disco viejo', carpeta: true, mb: 80 }], total: 2, dias: 30 } });
      if (r == 'api/sonomal') return manda(res, 200, { lista: [] });   // (no quedo grabacion)   (es GET: aqui, antes del 404)
      return manda(res, 404, { error: 'No existe.' });
    }
    // ---- ordenes
    const c = R.c59;
    if (r == 'api/volumen') { R.vol = { pct: +q.pct, db: 0, mudo: false }; return E(); }
    if (r == 'api/mudo') { R.vol.mudo = q.on == '1'; c.silencio = { on: +q.on, texto: 'Lo pusiste tú.' }; return E(); }
    if (r == 'api/noche') { if (q.on != null) R.noche.on = q.on == '1'; if (q.desde) { R.noche.desde = +q.desde; R.noche.textoDesde = 'a las ' + q.desde; } if (q.pct) R.noche.pct = +q.pct; return E(); }
    if (r == 'api/pedir/poner') { const l = R.cola.length + 1; R.cola.push({ k: 900 + l, t: 'Recién puesta', a: q.id, de: 'telefono', pv: '', cv: '', por: R.rol == 'encargado' ? 'encargado' : 'celular' }); return ok({ id: 1000 + 900 + l, lugar: l, min: 3 * l }); }
    if (r == 'api/pedir/mover') { const i = R.cola.findIndex(x => x.k == +q.k); if (i < 0) return manda(res, 409, { error: 'Esa ya no está.' }); R.cola.splice(+q.a, 0, R.cola.splice(i, 1)[0]); return E(); }
    if (r == 'api/c59/letra-ajuste') {
      if (R.letraFalla) return manda(res, 409, { error: 'Ya está sonando otra canción.' });
      R.letraAj = q.normal ? 0 : Math.max(-10000, Math.min(10000, (R.letraAj || 0) + +q.d)); R.c59.lv = (R.c59.lv || 0) + 1; return ok({ letra: letra(R) });
    }
    if (r == 'api/c59/siguiente') { const i = R.cola.findIndex(x => 1000 + x.k == +q.id); if (i >= 0) R.cola.unshift(R.cola.splice(i, 1)[0]); return ok({}); }
    if (r == 'api/pedir/quitar') { const i = R.cola.findIndex(x => x.k == +q.k); R.quitada = { i, q: R.cola.splice(i, 1)[0] }; return E(); }
    if (r == 'api/pedir/deshacer') { R.cola.splice(R.quitada.i, 0, R.quitada.q); R.quitada = null; return E(); }
    if (r == 'api/pedir/infinito') { if (q.on != null) c.inf.on = +q.on; if (q.animo != null) c.inf.animo = +q.animo; return E(); }
    if (r == 'api/c59/aleatorio') { c.aleatorio = +q.on; return ok({}); }
    if (r == 'api/c59/repetir') { c.repetir = +q.modo; return ok({}); }
    if (r == 'api/c59/fiesta') { c.fiesta.on = +q.on; c.fiesta.libre = +q.libre; c.fiesta.pausa.on = 0; return ok({}); }
    if (r == 'api/c59/pausa') { c.fiesta.pausa = { on: +q.on, desde_seg: 0 }; return ok({}); }
    if (r == 'api/c59/visto') { c.nuevo = 0; return ok({}); }
    if (r == 'api/c59/enterado') { c.avisos = c.avisos.filter(a => a.id != q.id); return ok({}); }
    if (r == 'api/c59/ab') { c.ab.lado = q.lado; return ok({}); }
    if (r == 'api/c59/pon-disco') return ok({ entraron: 12, fuera: 0, min: 40, ids: [1, 2, 3] });
    if (r == 'api/t55/algo-paso') return manda(res, 200, Object.assign({ apuntado: '22:15' }, estado(R)));
    if (r == 'api/t55/anuncio') { Object.assign(R.anuncio, { on: q.on == '1', texto: q.texto, dias: +q.dias, desde: +q.desde, hasta: +q.hasta }); return E(); }
    if (r == 'api/t55/encargado') return manda(res, 200, Object.assign({ qr: { n: 21, d: 'a5'.repeat(56), cifrado: false, num: 'n1', seg: 600, nombre: q.nombre } }, estado(R)));
    if (r == 'api/dueno/esconder') return manda(res, 200, Object.assign({ resultado: { t: 'c', r: 'h1', n: 'Canción hallada' } }, estado(R)));
    if (r == 'api/dueno/borrar') return manda(res, 200, Object.assign({ resultado: { t: 'tk', seg: 5 } }, estado(R)));
    if (r == 'api/dueno/juntar') return manda(res, 200, Object.assign({ resultado: { n: 'Los Bukis' } }, estado(R)));
    if (r == 'api/ajustes/pon') return manda(res, 200, { aj: { hecho: true } });
    if (r == 'api/ajustes/boton') {
      if (q.l == 'Abrir más') return manda(res, 200, { aj: { abre: 'mas' } });
      if (q.confirmo) return manda(res, 200, { aj: { hecho: true } });
      return manda(res, 200, { aj: { pregunta: { t: '¿Seguro?', x: 'Va a sonar.', si: 'Sí, que suene' } } });
    }
    if (r == 'api/ajustes/papelera/vacia') return manda(res, 200, { aj: q.confirmo ? { vaciando: true } : { pregunta: { t: '¿Vaciar la papelera?', x: 'No se puede deshacer.' } } });
    if (/^api\/(ajustes\/(lista|sal|cierra|monitor))$/.test(r)) return manda(res, 200, { aj: {} });
    if (r == 'api/bitacora/preparar') { R.bitacora = { fase: 'lista', texto: 'Lista para descargar.', nombre: 'b.zip' }; return E(); }
    if (r == 'api/diagnostico/pedir') { R.diagnostico = { fase: 'esperando', texto: 'Esperando a que esté libre.' }; return E(); }
    return ok({});
  });
}
if (process.argv[1] && fileURLToPath(import.meta.url) == process.argv[1]) { const R = nuevaRocola(); servidor(R).listen(+process.argv[2] || 19470, '127.0.0.1'); }
