// Arma, con el motor de la maqueta (REDISENO_BUSCADOR/maqueta-fuentes/motor.js, la verdad del algoritmo aprobado), los archivos que lee
// `rocola-xp --prueba-buscador2`:
//   musica.tsv        la musica de ejemplo (datos.js): artista, genero, fama, en el disco (1) o solo en Spotify (0), canciones («+» en el disco, «-» solo
//                     en Spotify, como las reparte la maqueta: las del artista que esta en el disco, menos una de cada tres)
//   golden-texto.tsv  lo que dan suena(), ingles(), distancia() y casa() de motor.js para las palabras de la musica y de las busquedas
//   banco-motor.tsv   para cada busqueda (las de prueba.js, las de los ejemplos y de la tabla de la maqueta): las 5 primeras que da el motor, la
//                     correccion y la primera sugerencia
// Uso: node genera.js   (desde esta carpeta; no cambia motor.js ni datos.js)
const fs = require("fs"), path = require("path");
const fuentes = path.join(__dirname, "../../../REDISENO_BUSCADOR/maqueta-fuentes");
const { DATOS } = require(path.join(fuentes, "datos.js"));
// motor.js tal cual, con lo que no exporta (casa, ingles, APODOS) a la vista
let src = fs.readFileSync(path.join(fuentes, "motor.js"), "utf8");
src = src.replace("return { arma, busca, hoy, hoyMezcla, limpia, suena, distancia };", "return { arma, busca, hoy, hoyMezcla, limpia, suena, distancia, ingles, casa, APODOS };");
src = src.replace(/if \(typeof module[\s\S]*$/, "");
const Motor = new Function(src + "; return Motor;")();
const ix = Motor.arma(DATOS);

// ---- musica.tsv ----
const lineas = DATOS.map(d => {
  const [nombre, genero, fama, local, lista] = d;
  const canciones = lista.split("|").map((t, k) => ((!!local && k % 3 !== 2) ? "+" : "-") + t).join("|");
  return [nombre, genero, fama, local, canciones].join("\t");
});
fs.writeFileSync(path.join(__dirname, "musica.tsv"), lineas.join("\n") + "\n");

// ---- las busquedas ----
const defecto = ["jose j", "juan gavriel", "visente fernandes", "triste jose", "tigres jefe", "el rei", "bohemian rapsody", "sinatra", "como te boi a olbidar", "selena flor", "la puerta", "santanera boa", "ke no kede uella", "maicol jakson", "volver", "amor eterno", "los tigres del norte", "rayando sol mana", "j", "jo", "luismi", "bad buny", "peso", "cumbia", "querida", "te hubieras ido", "criden", "bitles", "ramon ayala tragos", "intocabel"];
const maqueta = ["jose j", "juan gavriel", "ke no kede uella", "triste jose", "luismi", "chente", "bitles", "tigres jefe", "como te boi a olbidar", "maicol jakson"];
const tabla = ["visente fernandes", "ke no kede uella", "como te boi a olbidar", "luismi", "chente", "losbukis", "el rei", "juan gavriel", "triste jose", "jose", "tigres", "selena"];
const mias = ["bukis", "los bukis", "solis", "marco antonio", "mana", "queen", "frank sinatra", "balada", "ranchera", "norteno", "juanga", "el buki", "el potrillo", "creedence", "creedence clear", "los tigres", "la santanera", "la dinamita", "tu carcel", "mi eterno amor", "el triste jose jose", "amor", "el", "de la", "perfume gardenias", "perfum de gardenias", "gimme the power", "fly me", "hey jude beatles", "nodal", "bad bunny", "shakira antologia", "la ley del monte", "chalino", "las mañanitas", "mañanitas", "los angeles azules", "angeles azules", "ya superame", "adios amor nodal", "jose alfredo", "vicente fernandes mujeres", "volver volver", "rocio durcal"];
const todas = [...new Set([...defecto, ...maqueta, ...tabla, ...mias])];
const nom = x => x.tipo === "artista" ? "[" + x.nombre + "]" : x.titulo + " (" + x.artista.nombre + ")";
const banco = todas.map(q => {
  const r = Motor.busca(ix, q);
  const s = r.sugerencias[0];
  const sug = s ? s.texto + (s.de ? " · " + s.de : "") : "-";
  const esp = r.resultados.slice(0, 5).map(nom).join(";;") || "-";
  const qsT = r.texto ? r.texto.split(" ") : [];
  const art = r.artista && qsT.every(w => r.artista.pal.some(t => Motor.casa(w, t, true)[0] > 0)) ? r.artista.nombre : "-";
  return [q, 5, esp, r.correccion || "-", sug, r.apodo || "-", art].join("\t");
});
fs.writeFileSync(path.join(__dirname, "banco-motor.tsv"), banco.join("\n") + "\n");

// ---- lo de una palabra ----
const palabras = new Set();
const tokens = s => Motor.limpia(s).split(" ").filter(x => x);
DATOS.forEach(d => { tokens(d[0]).forEach(w => palabras.add(w)); tokens(d[1]).forEach(w => palabras.add(w)); d[4].split("|").forEach(t => tokens(t).forEach(w => palabras.add(w))); });
const consultas = new Set(); todas.forEach(q => { Motor.limpia(q).split(" ").forEach(w => { if (w) consultas.add(w); }); });
Object.keys(Motor.APODOS).forEach(k => k.split(" ").forEach(w => consultas.add(Motor.limpia(w))));
const salida = [];
[...new Set([...palabras, ...consultas])].sort().forEach(w => salida.push(["S", w, Motor.suena(w), Motor.ingles(w), (palabras.has(w) ? "p" : "") + (consultas.has(w) ? "q" : "")].join("\t")));
// distancia: parejas de palabras de largos parecidos (las que importan: cualquiera con tope 1 o 2)
const lista = [...palabras].sort(), qs = [...consultas].sort();
qs.forEach(q => lista.forEach(t => { if (Math.abs(q.length - t.length) > 2) return;
  for (const tope of [1, 2]) { const d = Motor.distancia(q, t, tope); if (d <= tope) salida.push(["D", q, t, tope, d].join("\t")); } }));
// casa: para cada palabra escrita (como ultima y como no ultima) contra todas las de la musica: lo que casa
qs.forEach(q => [0, 1].forEach(u => lista.forEach(t => { const [s, c] = Motor.casa(q, t, !!u); if (s > 0) salida.push(["C", q, t, u, s, c].join("\t")); })));
fs.writeFileSync(path.join(__dirname, "golden-texto.tsv"), salida.join("\n") + "\n");
console.log("musica.tsv: " + lineas.length + " artistas; banco-motor.tsv: " + banco.length + " busquedas; golden-texto.tsv: " + salida.length + " renglones");
