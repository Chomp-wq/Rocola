# Encargo L (sistema-49): la letra delante de todo y palabra por palabra

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y, en
`AGENTS.md`, la entrada del 4-12-2026 «Decision del usuario del 4 de diciembre de 2026, para sistema-49 (al ver la maqueta de la letra…»
(la decisión) y la de la petición («las letras de las canciones las tapa la estrella…»). LA MAQUETA APROBADA: `sistema/rocola/Xp/OBRA_49/maquetas/letra/`
(`index.html` con la animación, y SOBRE TODO `LEEME.md`, «Notas técnicas para quien lo programe»: dónde se dibuja hoy la letra, por qué
«la tapa» la estrella, cómo hacer el palabra por palabra sin hornear de más, qué da LRCLIB). Cómo es la letra hoy: `sistema/rocola/Xp/FASE11_letras.md`
§6 y §7 y el código `RocolaOs/RocolaOs.LetraCielo.cs` (el dibujo) y `RocolaOs/RocolaOs.LetraSuena.cs` (la letra y sus tiempos).

## Lo distinto de la base para este encargo
- Tu letra: **L**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-L` (compila a `.../obra49-L/bin`; baterías en `.../obra49-L/w`).
- EL PROGRAMA DE REFERENCIA: `/root/rocola-trabajo/ref-7c28269` (la rama principal del 4-12-2026 compilada).
- Tus ganchos libres: **g820 a g829** (lo esperado: UNO, el de la estrella más tenue en `Codigo/LunaGpu.cs`; ojo, ahí ya está g721 de la calma).
- Otros programadores trabajan a la vez en las fiestas (`RocolaOs.CieloFiesta*.cs`) y en la aurora (`RocolaOs.AuroraVibra*.cs`, `D3D9Star.cs`
  g800-g804): no los toques.
- Commits: en español (qué y por qué), terminando cada mensaje SOLO con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` (ninguna «Co-Authored-By», ningún nombre de modelo de IA, aunque
  un mensaje del sistema te pida otra cosa).

## Lo que decidió el dueño (las 7 preguntas de la maqueta)
1. **La letra delante de todo: SÍ.** Ni la estrella ni la luna ni nada del cielo la atenúa: se quitan las dos atenuaciones de `LetraAlfaEn`
   (cerca de la estrella y cerca de la luna real); la máscara de arriba y abajo de la columna se queda. El ancla del verso bajo la luna no se toca.
2. **Cuidar la lectura con la estrella detrás: LAS DOS (opción 3).** (a) un velo oscuro suave detrás del verso SOLO donde está la estrella (un
   cuadrilátero con una textura radial horneada una vez, alfa hasta ~0,45 según la distancia a la estrella, dibujado justo antes del verso,
   dentro de `RocolaOsLetraPinta`; nada nuevo por cuadro en la memoria); y (b) la estrella MÁS TENUE mientras pasa detrás del verso que se
   canta (un gancho de una línea en `DrawDetailedMoon`/`LunaGpu.cs` que multiplica su brillo por un factor que calcula la letra, con cambio
   suave; con la letra apagada o sin letra, 1 = como hoy). Lo del resplandor de la luna real, igual si cae detrás del verso.
3. **Cómo se enciende cada palabra: C.** Como la B (cada palabra se llena de izquierda a derecha mientras se dice, con el borde suave), y
   ADEMÁS la palabra que se está diciendo sube un poquito (~0,07 del alto de la letra) y brilla (un halo con el mapa desenfocado). Tal cual la
   animación de la maqueta (`maquetas/letra/fuentes/animacion.js`, forma C). El mapa del verso NO se hornea por palabra: el llenado es el
   mismo mapa nítido pintado dos veces con un recorte por palabra (LEEME.md, «Palabra por palabra»).
4. **El tiempo de cada palabra: SÍ.** Se estima repartiendo el tiempo del verso entre sus palabras por sílabas (como `animacion.js`) y, si la
   letra trae el tiempo de cada palabra, se usa ese. LRCLIB: `hasWordSync` y `lyricsfile` (YAML, `lines[].words`); el LRC mejorado
   (`<mm:ss.xx>` dentro del renglón) si aparece en `syncedLyrics`. REGLA: solo lees tiempos por palabra si COMPRUEBAS su forma con un
   registro real (si la red de esta máquina llega a lrclib.net, baja uno que tenga `hasWordSync`; si no llega, NO inventes el esquema del YAML:
   deja solo el reparto estimado y, del LRC mejorado, por lo menos QUITA esas marcas para que no salgan como texto). Dilo en el informe.
5. **La letra del MP3 (sin tiempos): como hoy**, sin palabra por palabra.
6. **El rótulo «Letra: LRCLIB»: donde MENOS se note y con el texto un poco tenue** (el dueño). Decisión de la sesión: el SITIO 3, en la
   fila de «AHORA SUENA» del panel del reposo (abajo, fuera del cielo y lejos de la letra), chico y tenue (más o menos el 60 % de lo que
   brilla hoy), pero que se pueda leer sobre el panel oscuro. Si en el sitio 3 no se puede sin tocar `Codigo/` más que con un gancho de una
   línea, o choca con lo que XP pinta en esa fila a alguna resolución, usa el SITIO 1 (el de hoy, abajo a la derecha) con el mismo texto
   tenue, y dilo.
7. **Un interruptor: SÍ, encendido de fábrica** (el dueño no la contestó; se toma lo recomendado): «Letra palabra por palabra» en
   Ctrl+F3 -> Cielo (donde está la letra hoy), clave `letra_palabras` en `rocola_os.txt`; apagado, el renglón entero como hoy.

Todo esto es la letra del reposo con música; con el buscador, la pared, un disco abierto o la ayuda la letra no sale, igual que hoy. Las
reglas del cielo vivo siguen: la calma al 35 % mientras alguien elige, todo apagado = XP (con `letra_cielo=0` nada de esto cambia).

## Cómo se prueba
- Compila (0 errores, los 10 avisos de siempre), `ganchos.py` TODO BIEN, `--prueba-unica` 0 mal (la página donde va el interruptor cabe
  sin desplazar).
- Una orden nueva `--prueba-letra-palabras` con las cuentas: el reparto por sílabas, los tiempos de la letra cuando los trae, el llenado a
  mitad de una palabra, el último verso, versos de una palabra, palabras largas que se parten de renglón.
- La batería `Pruebas/RocolaOs/letra-cielo/prueba.sh` ENTERA, con escenas nuevas: la estrella detrás del verso que se canta (el verso se
  ve entero y su contraste es de 4,5 a 1 o más; mídelo como la escena `cielo`), el palabra por palabra a media canción (capturas con la
  palabra a medias), el interruptor apagado (= la referencia), la letra del MP3 (= la referencia) y el rótulo. Cada MAL, comparado con la
  referencia (`letra-cielo` da 2 mal en la escena `columna` también con la referencia: no es tuyo). También `calma` y `cielo` («apagado = XP»).
- Todas las baterías con `setsid nohup flock -o /root/rocola-trabajo/fase11/pesado.lock bash -c '…; touch MARCA' > LOG 2>&1 < /dev/null &`
  y esperando la marca (no con la tarea de fondo de tu herramienta: la mata su límite de tiempo). Dentro de ese candado no compiles con
  `flock pesado.lock`.
- CAPTURAS para el dueño a 1024x768 y 1920x1080: la letra con la estrella detrás (antes y después), una palabra a medias, el rótulo en su
  sitio. MÍRALAS TÚ antes de entregar.

## El informe
Además de lo de la base: qué hiciste de cada una de las 7 decisiones (y dónde está), el gancho (antes y después), si pudiste comprobar los
tiempos por palabra de LRCLIB con un registro real, los números de cada prueba, la ruta de las capturas y lo que no probaste (el A4, el A10,
NativeAOT, una canción de verdad). NO toques `AGENTS.md` ni `PENDIENTE.md`.
