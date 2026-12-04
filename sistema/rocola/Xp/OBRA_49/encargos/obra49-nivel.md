# Encargo N (sistema-49): las canciones aún sin medir, con una estimación que aprende de la biblioteca

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y en
`PENDIENTE.md` §1a el renglón **«CANCIONES QUE AHORA SUENAN MUY BAJO»** ENTERO (por qué pasa y las ideas (a) a (e)). En `AGENTS.md`, la
entrada del 4-12-2026 que empieza «Pregunta del usuario del 4 de diciembre de 2026 (la 48 le llegó sola al bar…)» y las del 27 y 28-11-2026
sobre la cadena nueva (D1: -18 LUFS y techo -1 dBTP; D2: las que no caben quedan más bajas; NADA que mueva el volumen a media canción; SIN
limitador). Documentos: `sistema/rocola/Xp/CADENA_NUEVA.md` y `CADENA_NUEVA_A.md` (la ganancia fija, P10 «esperar la medida»).

## Lo distinto de la base para este encargo
- Tu letra: **N**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-N` (compila a `.../obra49-N/bin`; baterías en `.../obra49-N/w`).
  El candado de las baterías pesadas: `/root/rocola-trabajo/fase11/pesado.lock` (otros programadores lo usan: espera tu turno).
- EL PROGRAMA DE REFERENCIA (la rama sin tus cambios) ya está compilado en `/root/rocola-trabajo/ref-e80bfb7`.
- La regla «HASTA LAS 19:30 UTC…» de la base NO vale aquí.
- Tus ganchos libres: **g760 a g769** (lo esperado: ninguno; todo vive en `RocolaOs/`).
- Commits: en español (qué y por qué), terminando cada mensaje con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` y sin ningún nombre de modelo de IA.
- Tus archivos: `RocolaOs/RocolaOs.CadenaNuevaGanancia.cs` (solo lo de la estimación), `RocolaOs/RocolaOs.SalidaNuevaTecho.cs` (solo lo mínimo para llamar la cuenta del nivel), `RocolaOs/RocolaOs.MedidaArreglos.cs` (solo
  `RocolaOsEstimaEtiqueta`/`RocolaOsEstimaParaB` si hace falta), archivos NUEVOS tuyos (`RocolaOs.CadenaNuevaEstima*.cs`), la orden de prueba
  de la cadena nueva (`RocolaOs.CadenaNuevaPrueba.cs`: una parte nueva) y `Pruebas/RocolaOs/cadena-nueva/`. Otros programadores trabajan a la
  vez en el cielo (`RocolaOs.Cielo*.cs`, `AuroraVibra*`), la ventana Ctrl+F3 (`RocolaOs.Unica*.cs`), la pared (`RocolaOs.ParedGeneros*.cs`) y
  el modo noche y el repaso de fondo (`RocolaOs.Noche*.cs`, `RocolaOs.MedidaTabla.cs`, `RocolaOs.MedidaTrabajo*`, `RocolaOs.MedidaFichaHoja.cs`):
  NO toques esos (lee lo que exponen).

## Lo que pasa hoy (compruébalo en el código)
`RocolaOsGananciaDe` (`RocolaOs.CadenaNuevaGanancia.cs`) da a una canción SIN su medida nueva (caso 5) la ganancia de `RocolaOsEstimaVieja`:
- con la integrada de XP: su LKFS y su pico de muestra **+3 dB** (`RocolaOsEstimaPicoDb`);
- con la etiqueta del MP3 (ReplayGain 2 o LAME, P10): lo que diga;
- con el K-RMS de XP: `2,32 + 20·log10(rms)` y **+3 dBTP supuestos**;
- SIN NADA: **-8 LUFS y +3 dBTP**, o sea **-10 dB a ciegas**.
Las constantes son fijas y muy prudentes: una canción vieja y suave que, ya medida, llevaría -3 dB, suena hasta 7 dB más baja la primera vez.
Cuándo pasa: la canción que se pide con la rocola callada y cuya medida no termina en los 2,5 s de P10, o la de la cola si su medida no llegó
a tiempo (en el A4 con música mide UN hilo a nice 19).

## Lo que hay que hacer
1. **QUE LA ESTIMACIÓN APRENDA DE LO YA MEDIDO** (automático, sin interruptor: sigue siendo UNA ganancia fija por canción decidida antes de su
   primer cuadro; nada se mueve a media canción):
   - **Con la integrada de XP o el K-RMS**: con las canciones que tienen A LA VEZ el dato de XP y su medida nueva (de la misma cadena, A o B),
     saca cuánto se equivoca cada dato de XP: la diferencia de sonoridad (`L nueva - L de XP`) y la de pico (`TP nuevo - pico de XP`, o el TP
     nuevo a secas para el K-RMS, que no trae pico). Usa un percentil PRUDENTE (el que deja al 90 % de esas canciones sin pasar el techo ni el
     nivel: la sonoridad del lado fuerte, el pico del lado alto) en vez de los +3 dB fijos. Sin bastantes parejas (decide el mínimo, ~30, y
     dilo), las constantes de hoy.
   - **Sin nada de XP**: con las canciones ya medidas de la biblioteca (de esa cadena), la sonoridad y el pico típicos del lado prudente (el
     percentil 75 de la sonoridad y el 90 del pico, o mejor: el percentil 10 de las GANANCIAS que llevan las ya medidas, que junta las dos
     cosas; mira cuál es más honesto y dilo) en vez de -8 LUFS y +3 dBTP. Sin bastantes medidas, lo de hoy.
   - La etiqueta del MP3 (P10) y la B (`RocolaOsEstimaParaB`) siguen como están, salvo que veas que también deben usar lo aprendido (dilo).
   - Se calcula UNA vez y se rehace solo cuando cambia lo medido (`RocolaOsMedidaTabla.Version`), en un hilo que no sea el del sonido ni el
     de la pantalla, y nunca a media canción: la canción que ya suena no cambia.
   - `r.Como` (la bitácora de la cadena) dice de dónde salió: «sin medir: aprendido de 412 medidas (percentil 10 de sus ganancias): -6,8 dB».
2. **LA CUENTA DEL NIVEL CON LOS DATOS DEL BAR** (para cuando el dueño mande `rocola_medida_nueva.txt` de la rocola): una orden
   `--cuenta-niveles` (con `ROCOLA_DATOS` apuntando a una carpeta con ese archivo y, si están, `rocola_os.txt` y el ecualizador del dueño) que
   imprima, para cada nivel de -16 a -24 LUFS, qué parte de la biblioteca cabe entera, cuántas quedan más bajas y cuánto como mucho, y cuántas
   faltan por medir. LA MISMA cuenta que «La biblioteca» de Ctrl+F3 -> Sonido (está en `RocolaOs.SalidaNuevaTecho.cs`, `RocolaOsTechoNivel`, y la usa `RocolaOs.UnicaSonido.cs`; USA ESA FUNCIÓN, sin
   copiarla: si hace falta abrirla un poco para llamarla desde la orden, lo mínimo y dilo). Solo lee; no escribe nada.
3. Nada más del sonido cambia: lo medido suena igual (las 26 huellas de `--prueba-cadena-nueva hashcadena` IGUALES a las de la referencia),
   el nivel (`nivel_lufs`) y el techo no cambian de fábrica, y Spotify la primera vez sigue con su mediana (`RocolaOsSpotifyEstimada`).

## Cómo se prueba
- Una parte nueva de `--prueba-cadena-nueva` (por ejemplo `estimada`) con tablas inventadas: el percentil sale bien; con menos medidas de
  las necesarias, lo de hoy; una biblioteca de canciones viejas y suaves (ya medidas a -16 LUFS, pico -3 dBTP) da a las no medidas una
  ganancia mucho mejor que -10 dB; una biblioteca de masters modernos fuertes (-7 LUFS, +1 dBTP) NO sube las no medidas por encima de lo
  prudente; lo de la otra cadena (A o B) no se mezcla; la canción que ya suena no cambia al llegar una medida nueva.
- La rocola entera fuera de pantalla (como hace `cadena-nueva/prueba.sh`): con una biblioteca de prueba en la que se midió la mitad, pedir una
  sin medir y leer en la bitácora la ganancia y su `Como`; compara con la referencia (cuántos dB cambia).
- `--cuenta-niveles` con una tabla inventada (y comprueba que da lo mismo que «La biblioteca» con esa tabla: `--prueba-unica` u otra vía).
- Baterías (con el candado, comparando cada MAL con la referencia): `cadena-nueva` ENTERA, `mp3.sh`, `billar-nuevo`, `salida-nueva`
  (`volumen` y `techo`); `--prueba-unica`; ganchos TODO BIEN; 0 errores y 10 avisos.

## El informe
Además de lo de la base: con la biblioteca de prueba, una tabla «antes / ahora» de la ganancia de las no medidas en cada caso (XP integrada,
K-RMS, nada), lo que dio `--cuenta-niveles`, y cuántas canciones de verdad pueden salir más FUERTES que su medida (el riesgo) según los
percentiles que elegiste. Documenta en `CADENA_NUEVA_A.md` (un apartado nuevo al final). NO toques `AGENTS.md` ni `PENDIENTE.md`.
