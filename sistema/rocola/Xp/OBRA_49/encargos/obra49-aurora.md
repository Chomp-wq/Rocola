# Encargo AU (sistema-49): la aurora MÁS SUAVE, como ajuste gráfico

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y, en
`AGENTS.md`, la entrada del 4-12-2026 «Petición del usuario del 4 de diciembre de 2026, para sistema-49 («mas subdivisiónes en la aurora
boreal para que se vea mas suave, como un setting grafico…»)», su punto (1). (Su punto (2), los colores de la fiesta solo sin música, lo
hace el encargo de las fiestas, no tú.) Cómo es la aurora hoy: la de XP (`Codigo/D3D9Star.cs`, `DrawAurora`, su malla de `AurCols` = 144
trozos a lo ancho y `AurContCols`) y las líneas de la aurora G que vibran encima (`RocolaOs/RocolaOs.AuroraVibra*.cs`, una línea cada 12 px,
16 con «AuroraLigera»; `FASE11_aurora-vibra.md`); y la «Calidad de la imagen» de Ctrl+F3 -> Equipo (los presets Alta, Media, Baja y Ligera).

## Lo distinto de la base para este encargo
- Tu letra: **AU**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-AU` (compila a `.../obra49-AU/bin`; baterías en `.../obra49-AU/w`).
  El candado de las baterías pesadas: `/root/rocola-trabajo/fase11/pesado.lock` (otros programadores lo usan: espera tu turno).
- EL PROGRAMA DE REFERENCIA: el orquestador te dice en el mensaje de arranque cuál usar (la rama con la calma ya juntada).
- Tus ganchos libres: **g800 a g809** (los menos posibles).
- Commits: en español (qué y por qué), terminando cada mensaje SOLO con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` (ninguna «Co-Authored-By», ningún nombre de modelo de IA).
- Tus archivos: `RocolaOs/RocolaOs.AuroraVibra*.cs` (lo de las líneas), archivos NUEVOS tuyos (`RocolaOs.AuroraSuave*.cs`), lo mínimo en
  `RocolaOs/RocolaOs.UnicaCielo.cs` (tu mando, en un bloque marcado «(AU)») y en `RocolaOs.UnicaVentanaPrueba.cs`, los ganchos en
  `Codigo/D3D9Star.cs` (una línea cada uno, en `GANCHOS.tsv`), y las pruebas de la aurora (`Pruebas/RocolaOs/aurora-vibra/`). Otros
  programadores trabajan a la vez en las fiestas del cielo (`RocolaOs.CieloFiesta*.cs`): no lo toques.

## Lo que hay que hacer
1. **UN MANDO «Suavidad de la aurora»** en Ctrl+F3 -> Cielo, pestaña de la aurora, con el aspecto de los demás (una elección, por ejemplo
   «Como hoy / Suave / Muy suave»), guardado en `rocola_os.txt` con una clave nueva declarada como las demás. «Como hoy» es BIT A BIT lo de
   hoy (la malla de 144 y las líneas cada 12 px; con «AuroraLigera», 16): compruébalo con capturas o huellas iguales a la referencia.
   «Suave» y «Muy suave»: más trozos en la malla de XP (por ejemplo 216 y 288 a lo ancho; tú decides y lo mides) y las líneas de la aurora G
   más juntas (por ejemplo cada 9 y cada 6 px), sin cambiar nada más de la aurora (los colores, la forma, la música, la calma).
2. **LA MALLA DE XP ES UNA CONSTANTE** (`AurCols`, y `AurContCols` sale de ella): para que sea un ajuste hace falta que se lea del mando con
   ganchos de UNA línea (la declaración y lo que dependa de ella como constante: los arreglos que se arman con su tamaño). Hazlo con los
   menos ganchos posibles, sin cambiar ninguna otra cuenta de XP, y que cambiar el mando rehaga la malla sola (sin reabrir la rocola, si se
   puede sin riesgo; si no, «vale al reabrir la rocola» como otros mandos, y lo dice en ámbar).
3. **LO QUE CUESTA**: mide el trabajo por cuadro de la aurora en cada nivel (vértices, triángulos y milisegundos: mira `ROCOLA_CIELO_RELOJ`
   y cómo lo mide la batería `aurora-vibra`), en JIT y en NativeAOT, en esta máquina, y estima lo que sería en el A4 y en el A10 (sin decir
   que funciona allí). Si «Muy suave» cuesta demasiado para el A4, dilo.
4. **EL VALOR DE FÁBRICA LO DECIDE EL DUEÑO** con las capturas: de fábrica queda «Como hoy» hasta que él diga. Y la «Calidad de la imagen»
   (Ligera, etc.) ¿debe bajar la suavidad? Propónlo, no lo hagas sin decirlo.
5. **CAPTURAS de ANTES y DESPUÉS** a 1024x768 y a 1920x1080, de noche y con música (la aurora G vibrando), en cada nivel, y RECORTES
   AMPLIADOS de la aurora (donde se ven los escalones de la malla: el filo de arriba y las vetas) para que la diferencia se vea en el teléfono
   del dueño. Una página chica `sistema/rocola/Xp/OBRA_49/maquetas/aurora/index.html` con esas capturas lado a lado y lo que cuesta cada nivel
   (en palabras sencillas: «Suave: casi igual de ligera»), para que el orquestador se la enseñe al dueño.

## Cómo se prueba
- La rocola entera fuera de pantalla: «Como hoy» igual a la referencia (huellas o capturas, como hace `aurora-vibra apagado` y las huellas
  del cielo: `--prueba-cielo-huella`); «Suave» y «Muy suave» con la aurora entera (sin huecos ni costuras entre trozos, sin el filo
  cortado), con la calma (al elegir, baja igual que en «Como hoy») y con la fiesta puesta.
- El mando: `--prueba-unica` entera bien (con tu mando: se pone, se lee y queda como estaba), y la batería `unica` (la escena de Cielo).
- Baterías (con el candado, comparando cada MAL con la referencia): `aurora-vibra` entera, `cielo` («apagado = XP»), `calma`, `letra-cielo`.
  ganchos TODO BIEN; 0 errores y 10 avisos.

## El informe
Además de lo de la base: los ganchos (cada uno con su línea de antes y de después), la tabla de lo que cuesta cada nivel, las rutas de las
capturas y de la página, y tu recomendación para el valor de fábrica. Documenta en `FASE11_aurora-vibra.md` (un apartado nuevo al final) y
en `REDISENO_AJUSTES/PROPUESTA.md` («Dónde quedó cada cosa»). NO toques `AGENTS.md` ni `PENDIENTE.md`.
