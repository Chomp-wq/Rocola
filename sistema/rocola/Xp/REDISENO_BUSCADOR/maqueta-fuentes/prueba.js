const { DATOS } = require("./datos.js"); const { Motor } = require("./motor.js");
const ix = Motor.arma(DATOS);
const n = x => x.tipo === "artista" ? "[" + x.nombre + "]" : x.titulo + " (" + x.artista.nombre + ")";
const casos = process.argv.slice(2).length ? process.argv.slice(2) : ["jose j","juan gavriel","visente fernandes","triste jose","tigres jefe","el rei","bohemian rapsody","sinatra","como te boi a olbidar","selena flor","la puerta","santanera boa","ke no kede uella","maicol jakson","volver","amor eterno","los tigres del norte","rayando sol mana","j","jo","luismi","bad buny","peso","cumbia","querida","te hubieras ido","criden","bitles","ramon ayala tragos","intocabel"];
for (const q of casos) {
  const t0 = performance.now(); const r = Motor.busca(ix, q); const ms = performance.now() - t0;
  const v = Motor.hoyMezcla(ix, q);
  console.log(`\n«${q}»  (${ms.toFixed(1)} ms)  hoy: ${v.length ? v.slice(0,3).map(n).join(", ") : "NADA"}`);
  if (r.correccion) console.log("   ¿quisiste decir? " + r.correccion);
  console.log("   sugiere: " + r.sugerencias.map(s => s.texto + (s.de ? " · " + s.de : "")).join("  |  "));
  console.log("   nuevo:   " + r.resultados.slice(0, 6).map(n).join(", ") + (r.resultados.length > 6 ? `  (+${r.resultados.length - 6})` : ""));
}
