// EL MOTOR DE LA MAQUETA: el algoritmo que se propone para el buscador de la rocola, en chico.
// Es la referencia de lo que despues se programara en C# (mismas reglas, mismos pesos).
//   Motor.arma(DATOS)            -> el indice (artistas, canciones, palabras)
//   Motor.busca(indice, texto)   -> { resultados, sugerencias, correccion, artista }
//   Motor.hoyMezcla(indice, texto) -> lo de hoy, con las reglas del programa (subcadenas, una errata, el empate por la clave mas corta)
const Motor = (() => {
  const VACIAS = new Set("el la los las de del y a en un una the of and mi tu su me te se lo que por con al".split(" "));

  // APODOS Y COMO SE DICE: lo que la gente escribe por otro nombre (se cambia antes de buscar)
  const APODOS = { "luismi": "luis miguel", "juanga": "juan gabriel", "chente": "vicente fernandez", "el potrillo": "alejandro fernandez",
    "el buki": "marco antonio solis", "el divo de juarez": "juan gabriel", "el principe de la cancion": "jose jose", "el sol de mexico": "luis miguel",
    "maicol": "michael", "maikol": "michael", "el charro de huentitan": "vicente fernandez", "los tigres": "los tigres del norte",
    "la santanera": "la sonora santanera", "la dinamita": "la sonora dinamita", "cri cri": "cri-cri", "creedence": "creedence clearwater revival" };

  // sin acentos, sin signos, en minusculas (la ñ se queda como n para comparar)
  function limpia(s) {
    return s.toLowerCase().normalize("NFD").replace(/[̀-ͯ]/g, "")
      .replace(/[^a-z0-9 ]+/g, " ").replace(/\s+/g, " ").trim();
  }
  // como suena en espanol: b/v, s/c/z, ll/y, h muda, qu/k, ge/je, ch/sh, ph/f, letras dobles
  function suena(p) {
    let s = p;
    s = s.replace(/ph/g, "f").replace(/sh/g, "ch").replace(/qu/g, "k").replace(/ll/g, "y");
    s = s.replace(/c([ei])/g, "s$1").replace(/g([ei])/g, "j$1").replace(/gu([ei])/g, "g$1");
    s = s.replace(/[ck]/g, "k").replace(/v/g, "b").replace(/z/g, "s").replace(/x/g, "s").replace(/w/g, "u");
    s = s.replace(/h/g, "").replace(/y$/g, "i").replace(/n([bp])/g, "m$1");
    s = s.replace(/(.)\1+/g, "$1");
    return s;
  }
  // un nombre en ingles como lo oye quien habla espanol: beatles -> bitles, creedence -> cridens, queen -> kuin
  function ingles(p) {
    let s = p.replace(/ea|ee/g, "i").replace(/oo|ou/g, "u").replace(/th/g, "t").replace(/ck/g, "k").replace(/igh/g, "ai").replace(/ph/g, "f");
    s = s.replace(/qu/g, "ku").replace(/([^aeiou])e$/g, "$1").replace(/y$/g, "i");
    return suena(s);
  }
  // distancia de edicion con tope (letras cambiadas, de mas, de menos o volteadas)
  function distancia(a, b, tope) {
    const la = a.length, lb = b.length;
    if (Math.abs(la - lb) > tope) return tope + 1;
    let prev2 = null, prev = new Array(lb + 1), cur = new Array(lb + 1);
    for (let j = 0; j <= lb; j++) prev[j] = j;
    for (let i = 1; i <= la; i++) {
      cur[0] = i; let min = cur[0];
      for (let j = 1; j <= lb; j++) {
        const c = a[i - 1] === b[j - 1] ? 0 : 1;
        let v = Math.min(prev[j] + 1, cur[j - 1] + 1, prev[j - 1] + c);
        if (i > 1 && j > 1 && a[i - 1] === b[j - 2] && a[i - 2] === b[j - 1]) v = Math.min(v, prev2[j - 2] + 1);
        cur[j] = v; if (v < min) min = v;
      }
      if (min > tope) return tope + 1;
      prev2 = prev; prev = cur; cur = new Array(lb + 1);
    }
    return prev[lb];
  }
  const faltas = n => n >= 7 ? 2 : n >= 4 ? 1 : 0;

  // que tan bien casa lo escrito (q) con una palabra del nombre (t): de 0 a 1, y como
  function casa(q, t, ultima) {
    if (q === t) return [1.0, "igual"];
    if (t.startsWith(q) && (ultima || q.length >= 3)) return [ultima ? 0.93 : 0.82, "empieza"];
    const sq = suena(q), st = suena(t);
    if (sq === st) return [0.88, "suena"];
    if (ultima && sq.length >= 2 && st.startsWith(sq)) return [0.80, "suena"];
    const si = ingles(t);
    if (si !== st && sq.length >= 4) { if (sq === si) return [0.84, "suena"]; if (ultima && si.startsWith(sq)) return [0.78, "suena"]; }
    const f = faltas(q.length);
    if (f > 0) {
      const d = distancia(q, t, f);
      if (d <= f) return [d === 1 ? 0.72 : 0.56, "falta"];
      const ds = distancia(sq, st, 1);
      if (sq.length >= 4 && ds <= 1) return [0.66, "falta"];
      if (ultima && t.length > q.length) {            // a medio escribir y con una falta
        const d2 = distancia(q, t.slice(0, q.length), 1);
        if (d2 <= 1) return [0.60, "falta"];
      }
    }
    if (q.length >= 4 && t.includes(q)) return [0.50, "dentro"];
    return [0, ""];
  }

  function arma(DATOS) {
    const artistas = [], canciones = [];
    DATOS.forEach((d, ia) => {
      const [nombre, genero, fama, local, lista] = d;
      const a = { tipo: "artista", nombre, genero, fama, local: !!local, pal: limpia(nombre).split(" "), gen: limpia(genero).split(" "), canciones: [] };
      artistas.push(a);
      lista.split("|").forEach((t, k) => {
        const c = { tipo: "cancion", titulo: t, artista: a, genero, puesto: k,
          fama: Math.max(20, fama - k * 6), local: !!local && k % 3 !== 2,
          pal: limpia(t).split(" "), };
        a.canciones.push(c); canciones.push(c);
      });
    });
    return { artistas, canciones };
  }

  // puntos de una cosa (artista o cancion) para lo escrito
  function puntua(x, qs, texto) {
    const campos = x.tipo === "artista" ? [[x.pal, 1.0], [x.gen, 0.55]] : [[x.pal, 1.0], [x.artista.pal, 0.9]];
    let suma = 0, casadas = 0, exactas = 0, peso = 0, como = {}, enNombre = 0;
    // PEGADAS: «luismiguel», «losbukis», «juanga...»: lo escrito sin espacios es el principio del nombre sin espacios
    const junto = texto.replace(/ /g, ""), nomJunto = x.pal.join("");
    if (junto.length >= 5 && qs.length === 1 && x.pal.length > 1 && nomJunto.startsWith(junto) && !x.pal[0].startsWith(junto))
      return { x, rel: 0.86, puntos: 860 + x.fama * 1.5 + (x.local ? 25 : 0) + (x.tipo === "artista" ? 40 : 0), exacto: true, enNombre: 1 };
    const n = qs.length, usadas = new Set();
    qs.forEach((q, i) => {
      const ultima = i === n - 1;
      const vacia = VACIAS.has(q) && n > 1;
      let mejor = 0, mc = "", mk = "";
      campos.forEach(([pal, w], ci) => pal.forEach((t, ti) => {
        const [s, c] = casa(q, t, ultima);
        const v = s * w * (usadas.has(ci + ":" + ti) ? 0.6 : 1);
        if (v > mejor) { mejor = v; mc = c; mk = ci + ":" + ti; }
      }));
      const p = vacia ? 0.35 : 1;
      peso += p;
      if (mejor > 0) { suma += mejor * p; casadas += vacia ? 0 : 1; usadas.add(mk); if (mc === "igual" || mc === "empieza") exactas++; como[mc] = 1; if (mk[0] === "0") enNombre++; }
    });
    const importantes = qs.filter((q) => !(VACIAS.has(q) && n > 1)).length || 1;
    const minimo = importantes >= 3 ? Math.ceil(importantes * 2 / 3) : importantes;
    if (casadas < minimo) return null;
    let rel = suma / peso;
    if (casadas < importantes) rel *= 0.72;                      // falto una palabra (dos de cada tres)
    const nombre = limpia(x.tipo === "artista" ? x.nombre : x.titulo);
    if (nombre === texto) rel += 0.30; else if (nombre.startsWith(texto)) rel += 0.18;
    else if (x.tipo === "cancion" && limpia(x.titulo + " " + x.artista.nombre).startsWith(texto)) rel += 0.10;
    if (rel < 0.42) return null;
    const exacto = !como.falta && !como.suena && !como.dentro;
    const puntos = rel * 1000 + x.fama * 1.5 + (x.local ? 25 : 0) + (x.tipo === "artista" ? 40 : 0);
    return { x, rel, puntos, exacto, enNombre };
  }

  function busca(ix, escrito) {
    let texto = limpia(escrito), apodo = null;
    if (!texto) return { resultados: [], sugerencias: [], correccion: null, artista: null, texto, apodo, rel: new Map() };
    for (const k in APODOS) {                       // el apodo entero, o al principio seguido de mas palabras
      if (texto === k || texto.startsWith(k + " ")) { apodo = APODOS[k]; texto = apodo + texto.slice(k.length); break; }
    }
    const qs = texto.split(" ");
    let hits = [];
    ix.artistas.forEach(a => { const h = puntua(a, qs, texto); if (h) hits.push(h); });
    ix.canciones.forEach(c => { const h = puntua(c, qs, texto); if (h) hits.push(h); });
    hits.sort((a, b) => b.puntos - a.puntos);
    // si hay cosas que casan bien, lo dudoso (muy por debajo de lo mejor) no estorba
    if (hits.length) { const tope = hits[0].rel; hits = hits.filter(h => h.rel >= tope - 0.42 || h.exacto); }
    const mejor = hits[0];
    // el artista que se esta buscando: si lo primero es un artista que casa bien, sus canciones mas conocidas suben junto a el
    let artista = null;
    if (mejor && mejor.x.tipo === "artista" && mejor.rel >= 0.8) artista = mejor.x;
    else if (mejor && mejor.x.tipo === "cancion") {
      const a = hits.find(h => h.x.tipo === "artista" && h.rel >= 0.9 && h.puntos > mejor.puntos - 120);
      if (a) artista = a.x;
    }
    let resultados = hits.slice(0, 40).map(h => h.x);
    if (artista && qs.every(q => artista.pal.some(t => casa(q, t, true)[0] > 0))) {
      // lo escrito es solo el nombre del artista: primero el, luego sus mas conocidas en su orden, luego lo demas
      const suyas = artista.canciones.slice(0, 7);
      resultados = [artista, ...suyas, ...resultados.filter(r => r !== artista && !suyas.includes(r))];
    }
    // sugerencias: nombres enteros que completan o corrigen lo escrito
    const vistos = new Set(), sugerencias = [];
    const orden = hits.filter(h => h.enNombre > 0).sort((a, b) => (b.x.tipo === "artista") - (a.x.tipo === "artista") || b.puntos - a.puntos);
    let nArt = 0;
    for (const h of orden) {
      if (h.x.tipo === "artista" && ++nArt > 3) continue;
      const s = h.x.tipo === "artista" ? h.x.nombre : h.x.titulo + " · " + h.x.artista.nombre;
      const k = limpia(s); if (vistos.has(k) || limpia(h.x.tipo === "artista" ? h.x.nombre : h.x.titulo) === texto) continue;
      vistos.add(k); sugerencias.push({ texto: h.x.tipo === "artista" ? h.x.nombre : h.x.titulo, de: h.x.tipo === "artista" ? null : h.x.artista.nombre, tipo: h.x.tipo, x: h.x, exacto: h.exacto });
      if (sugerencias.length >= 5) break;
    }
    // correccion: nada casa tal cual, pero algo conocido se parece
    let correccion = null;
    if (mejor && !hits.some(h => h.exacto) && mejor.rel >= 0.5)
      correccion = mejor.x.tipo === "artista" ? mejor.x.nombre : mejor.x.titulo;
    const rel = new Map(hits.map(h => [h.x, h.rel])); if (artista) artista.canciones.forEach(c => { if (!rel.has(c)) rel.set(c, 0.85); });
    return { resultados, sugerencias, correccion, artista, texto, apodo, rel };
  }

  // LO DE HOY, con las reglas del programa (inventario, 1.3 y 2.4): la clave de una cancion es «artista titulo»; un acierto es lo escrito
  // como subcadena (o todas sus palabras como subcadenas); una sola errata en una sola palabra de 4 letras o mas, y solo si no hubo NINGUN
  // acierto literal; el empate lo gana la clave mas corta (no lo mas pedido). Solo TU musica: lo de Spotify lo contesta Spotify.
  function puntosHoy(clave, titulo, q, toks) {
    let p = 0;
    if (clave === q) p = 10000;
    else if (clave.startsWith(q)) p = 6000 - Math.min(clave.length, 2000);
    else { const i = clave.indexOf(" " + q); if (i >= 0) p = Math.max(1, 4000 - (i + 1)); else { const k = clave.indexOf(q); if (k >= 0) p = 2000 - Math.min(k, 1500); } }
    if (!p && toks.length >= 2) { let s = 800;
      for (const t of toks) { const k = clave.indexOf(t); if (k < 0) { s = 0; break; } s += ((k === 0 || clave[k - 1] === " ") ? 300 : 150) - Math.min(k, 100); }
      p = s; }
    if (p && titulo !== null) { if (titulo === q) p = 12000; else if (q.length >= 3 && titulo.startsWith(q)) p = Math.max(p, 7000 - Math.min(titulo.length, 500)); }
    return p;
  }
  function unaErrata(a, b) { return a.length >= 4 && distancia(a, b, 1) === 1; }
  function hoy(ix, escrito) {
    const q = limpia(escrito); if (!q) return { tuyos: [], spotify: [], artistasSp: [] };
    const toks = q.split(" ");
    const cosas = [];
    ix.artistas.forEach(a => { if (a.local) cosas.push({ x: a, clave: limpia(a.nombre), titulo: null, tipo: 0 }); });
    ix.canciones.forEach(c => { if (c.local) cosas.push({ x: c, clave: limpia(c.artista.nombre) + " " + limpia(c.titulo), titulo: limpia(c.titulo), tipo: 2 }); });
    let hits = [];
    cosas.forEach(o => { const p = puntosHoy(o.clave, o.titulo, q, toks); if (p > 0) hits.push({ o, p }); });
    if (!hits.length && toks.some(t => t.length >= 4)) {                // la errata, solo si no hubo nada literal
      cosas.forEach(o => { const pal = o.clave.split(" "); let usada = false, ok = true, pos = 0;
        for (const t of toks) { const k = o.clave.indexOf(t); if (k >= 0) { pos = k; continue; }
          if (!usada && pal.some(w => unaErrata(t, w))) { usada = true; continue; } ok = false; break; }
        if (ok && usada) hits.push({ o, p: toks.length === 1 ? 750 : 500 - Math.min(pos, 200) }); });
    }
    hits.sort((a, b) => b.p - a.p || a.o.tipo - b.o.tipo || a.o.clave.localeCompare(b.o.clave));
    const tuyos = hits.slice(0, 40).map(h => h.o.x);
    // lo que contestaria Spotify no se puede saber aqui: en la maqueta, lo que casa tal cual con lo escrito (desde 3 letras), por fama
    let spotify = [], artistasSp = [];
    if (q.length >= 3) {
      const lit = clave => toks.every(t => clave.includes(t));
      spotify = ix.canciones.filter(c => !c.local && lit(limpia(c.artista.nombre) + " " + limpia(c.titulo))).sort((a, b) => b.fama - a.fama).slice(0, 8);
      artistasSp = ix.artistas.filter(a => !a.local && limpia(a.nombre).includes(q)).sort((a, b) => b.fama - a.fama).slice(0, 3);   // el nombre tiene que CONTENER lo escrito
    }
    return { tuyos, spotify, artistasSp };
  }
  // la lista de hoy ya mezclada: tus artistas primero si lo eran, los artistas de Spotify detras de ellos, y lo de Spotify tras tus primeras 8
  function hoyMezcla(ix, escrito) {
    const r = hoy(ix, escrito); let lideres = 0; while (lideres < r.tuyos.length && r.tuyos[lideres].tipo === "artista") lideres++;
    const m = r.tuyos.slice(); m.splice(lideres, 0, ...r.artistasSp);
    const arriba = Math.min(8 + r.artistasSp.length, m.length); m.splice(arriba, 0, ...r.spotify);
    return m.slice(0, 40);
  }
  return { arma, busca, hoy, hoyMezcla, limpia, suena, distancia };
})();
if (typeof module !== "undefined") module.exports = { Motor };
