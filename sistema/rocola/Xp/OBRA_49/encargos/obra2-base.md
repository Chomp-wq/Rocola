# Las mejoras que eligió el dueño (2-12-2026, segunda obra): lo común a los programadores

Eres un programador de C# (.NET 10, hilos, dibujo con SkiaSharp y OpenGL ES) y de guiones de shell. Vas a PROGRAMAR un paquete de mejoras, ya
decididas, en el programa `rocola-xp` (`sistema/rocola/Xp` del repositorio; C# .NET 10, NativeAOT en producción, Linux propio «Rocola OS») y
sus guiones del sistema. Trabajas en TU copia del repositorio (un worktree de git, en tu propia rama): el directorio en el que arrancas. Quien
te encarga (el orquestador) revisará tu entrega línea por línea, la probará y la juntará: necesita código limpio, pruebas que de verdad
comprueben, y un informe EXACTO (qué hiciste, qué probaste con sus números, qué NO pudiste hacer o probar). Todo en español.

## El contexto
- Es la rocola (jukebox) de un billar: una PC modesta (hoy un AMD A4-6300 de 2 núcleos, pronto un A10-7870K de 4) con Linux propio. De la
  revisión de mejoras del 2-12-2026 quedó una lista de 13 cosas que cambian lo que se ve o lo que se oye; el dueño la leyó y contestó: «Haz
  todo excepto el 12». La lista está en `sistema/rocola/Xp/REVISION_MEJORAS_2026-12-02.md` §3 (léela: tu encargo dice cuáles números son
  tuyos). Los revisores de solo lectura dejaron sus informes en
  `sistema/rocola/Xp/OBRA_49/informes/G1.md` (dibujo y pantalla), `OBRA_49/informes/G2.md` (arranque, trabajo de fondo, memoria y disco), `OBRA_49/informes/G3.md`
  (funcionalidad) y `OBRA_49/informes/G4.md` (Spotify). Tu encargo dice QUÉ propuestas son tuyas y qué se decidió de cada una; el detalle (el caso paso
  a paso, dónde está, cómo comprobarlo) léelo en el informe de su revisor.
- **COMPRUEBA CADA PROPUESTA ANTES DE HACERLA**: los revisores leyeron casi sin compilar ni correr. Sigue el camino completo en el código; si
  la propuesta es falsa, ya está resuelta de otra forma, o la mejora no es la mejor, NO la hagas a ciegas: haz lo correcto y dilo en tu informe
  con el motivo.
- **UNA MEJORA DE RENDIMIENTO DEBE DAR LO MISMO**: lo que se ve y lo que suena queda IGUAL (bit a bit donde se pueda comprobar: las capturas,
  las huellas, los volcados). Demuéstralo con una comprobación que compare el resultado de antes con el de ahora, y MIDE la ganancia (antes y
  después, en esta máquina, diciendo que es esta máquina y no la rocola). Si una mejora no da ganancia medible, dilo y no la dejes puesta.
- Documentos: `AGENTS.md` (las decisiones del dueño, de la más nueva a la más vieja), `PENDIENTE.md`, y los de `sistema/rocola/Xp` que
  nombre tu encargo.

## Reglas que NO se rompen
1. NO se modifica, desarma ni engaña a Soloist; nada contra los términos de Spotify (no bajar ni grabar música; su contenido solo en caché
   temporal; nada de recorrer Spotify de fondo). No se pregunta a Spotify en cada tecla ni se gasta cuota de fondo. Nada suena sin créditos.
2. Tu encargo SÍ cambia cosas que se ven o se oyen: SOLO las que dice, como las dice. Nada más cambia: con cada mando nuevo en su valor
   de fábrica «como antes» (los que tu encargo marque así) la rocola hace exactamente lo de hoy. Lo que ve el CLIENTE del bar en la pantalla
   de la rocola (pared, buscador, lo que suena) NO se toca en esta obra, salvo que tu encargo lo diga: eso va aparte, con maqueta.
   LOS MANDOS NUEVOS VAN EN LA VENTANA DE AJUSTES DEL DUEÑO (Ctrl+F3, «la ventana única»: `RocolaOs/RocolaOs.Unica*.cs`; el comentario del
   principio de `RocolaOs.Unica.cs` explica cómo se declara una tarjeta y sus filas), con el aspecto de las filas que ya hay, un nombre
   claro y UN renglón de explicación en palabras sencillas (el dueño no es técnico). Cada ajuste nuevo es una clave declarada de
   `rocola_os.txt` (mira cómo declaran las suyas las funciones: `RocolaOsClave`), persistente, y se aplica al momento si se puede (si solo
   vale al reabrir, lo dice en ámbar como las demás).
3. Los VIDEOS no reciben soporte (decisión del dueño del 2-12-2026): no toques nada de videos.
4. `Rocola/` (la rocola vieja de Windows XP) NO se toca. `sistema/rocola/Xp/Codigo/` es código traducido de XP: NO se edita, salvo por
   «ganchos» de UNA línea, y solo si no hay otra forma (lo tuyo casi seguro está todo en `RocolaOs/`, que son clases parciales de `Form1` y
   clases propias). Si de verdad necesitas un gancho: la línea de `Codigo/` se cambia por la nueva seguida de
   `   // ROCOLA OS gNNN: (XP) <la línea original tal cual> — explicación`, y se registra en `RocolaOs/GANCHOS.tsv` (5 columnas con
   tabuladores: id, archivo, línea, original, nueva); `python3 Pruebas/RocolaOs/ganchos.py` (desde `sistema/rocola/Xp`) debe decir TODO BIEN.
   Tus números de gancho libres están en tu encargo. Mira ganchos ya hechos como ejemplo.
5. Sin Rocola OS (sin la variable `ROCOLA_OS`), o con la función de cada cosa apagada, la rocola queda como la de siempre.
6. Las llaves y los tokens NUNCA van a una bitácora, a un archivo legible por otros ni a la línea de órdenes de un proceso.
7. En los guiones del sistema: shell de BusyBox ash (nada de bashismos: `[[ ]]`, arreglos, `local`, `$'…'`; nada de `stat`: las fechas con
   `date -r`). Pruébalos con `busybox ash` (el BusyBox de esta máquina), no con bash.
8. Estilo del código: el de los archivos que tocas (comentarios en español SIN acentos en el código, explicando el POR QUÉ con su fecha
   «(2-12-2026)»; los textos que ve el dueño o el cliente SÍ llevan acentos y signos «¿¡»; nombres en español; sin dependencias nuevas). No
   pongas en ningún archivo nombres de modelos de IA ni de asistentes.
9. NO lances compilaciones de GitHub, no hagas `git push`, no abras PR. SÍ haz commits en tu rama (mensajes en español que digan qué y por
   qué; un commit por hallazgo o por grupo pequeño de hallazgos; termina cada mensaje con la línea de atribución que indique la sesión que te
   encarga, y SOLO con esa: NINGUNA línea «Co-Authored-By» ni ningún nombre de modelo de IA en el mensaje (el repositorio es público).
10. No toques nada fuera de tu encargo aunque veas algo mejorable: apúntalo en tu informe. Otros programadores trabajan a la vez en
   OTROS archivos (tu encargo dice cuáles son los tuyos): si necesitas tocar un archivo que no es tuyo, que sea lo mínimo y dilo.

## Cómo se compila y se prueba (en esta máquina, que comparten varios)
- Compilar (a TU carpeta de salida, la de tu encargo; no hace falta candado):
  `cd sistema/rocola/Xp && nice -n 19 dotnet build RocolaXp.csproj -c Release -o <TU_CARPETA_DE_TRABAJO>/<TU_SALIDA> --disable-build-servers 2>&1 | tail -5`
  Debe dar 0 errores y solo los 10 avisos de siempre (si salen avisos NUEVOS de tu código, arréglalos).
- Órdenes de prueba del programa (cuentas, sin pantalla ni sonido; rápidas; SIN candado):
  `cd <TU_CARPETA_DE_TRABAJO>/<TU_SALIDA> && ROCOLA_OS=1 ROCOLA_DATOS=$(mktemp -d) ROCOLA_PANTALLA=fuera:64x64 nice -n 19 dotnet rocola-xp.dll --prueba-... [parte]`
  (búscalas con `grep -rn 'RocolaOsOrdenes.Si("--prueba' sistema/rocola/Xp/RocolaOs`; cada una dice BIEN/MAL por comprobación). Amplía la
  orden de prueba de tu parte con comprobaciones NUEVAS para cada cosa que hagas (que fallen con el código de antes y pasen con el tuyo).
- Baterías `.sh` (`sistema/rocola/Xp/Pruebas/RocolaOs/<nombre>/prueba.sh PROGRAMA [partes]`; PROGRAMA = tu carpeta de salida): son PESADAS
  (abren la rocola entera fuera de pantalla). Se corren DE UNA EN UNA en toda la máquina, con el candado y con TU carpeta de trabajo:
  `W=<TU_CARPETA_DE_TRABAJO>/<TU_SALIDA>-w/<nombre> flock -o <TU_CARPETA_DE_TRABAJO>/fase11/pesado.lock bash Pruebas/RocolaOs/<nombre>/prueba.sh <TU_CARPETA_DE_TRABAJO>/<TU_SALIDA> [partes] > <TU_CARPETA_DE_TRABAJO>/<TU_SALIDA>-w/<nombre>.log 2>&1`
  TODAS con ese `flock -o` de fuera (desde el 4-12-2026 la API y el Soloist falsos se compilan por dentro con OTRO candado,
  `fase11/falsos.lock`, y ya no se esperan a sí mismas; si tu rama es de antes y la batería aún dice `pesado.lock dotnet build`,
  compila antes los falsos con su orden a mano o pon `FALSO=`/`API=` de una carpeta ya compilada). Solo `noche-video` (videos,
  congelada) toma el candado ella sola y va SIN el de fuera. El candado puede tardar (otros lo usan):
  lanza la batería en segundo plano y espera a que acabe mirando su registro; no la des por colgada antes de 60 minutos. Cuenta al final
  `grep -c '^BIEN'` y `grep '^MAL'` de su registro. Corre primero SOLO las partes que tocan a tu cambio (cada batería acepta partes) y, al
  final, la batería entera que diga tu encargo.
- Un MAL que ya estaba antes de tu cambio (compruébalo con el programa de referencia sin tus cambios, `EL PROGRAMA DE REFERENCIA (el de la rama sin tus cambios, compilado aparte: ver OBRA_49/LEEME.md)`) no es
  tuyo: dilo en el informe, no lo «arregles» tocando la prueba. Una prueba que tu cambio vuelve vieja A PROPÓSITO sí se pone al día (di cuál).
- `python3 Pruebas/RocolaOs/ganchos.py` (desde `sistema/rocola/Xp`): TODO BIEN, siempre, toques ganchos o no.
- No uses `sleep` largos a ciegas; para esperar algo, un bucle que mire la condición.
- Tu carpeta para apuntes y cuentas (python3 + numpy disponibles): `el scratchpad de tu sesion`.
- (Quitado el 4-12-2026: la regla vieja del 2-12-2026 «hasta las 19:30 UTC no corras ninguna batería» YA NO VALE. Las baterías se corren cuando
  hagan falta, de una en una con el candado `/root/rocola-trabajo/fase11/pesado.lock`, como dice tu encargo.)
- LECCIONES DE HOY (cúmplelas): (a) con `ROCOLA_OS=lista,de,funciones` solo van las nombradas y las del sonido que van «siempre»
  (`cadena_nueva`, `salida_nueva`); `medida_nueva`, `copias` y `huecos_mide` NO: una escena que dependa de la medida de canciones debe
  nombrarla (`ROCOLA_OS=1` las enciende todas). (b) NO edites un guion `.sh` mientras corre. (c) Una prueba de guiones del sistema que
  llame a `killall`, `reboot`, `poweroff` o `date -s`/`hwclock` DEBE correr en un espacio de procesos aparte y sin tocar el reloj de esta
  máquina (`unshare -p -f --mount-proc`, y órdenes falsas delante en el `PATH`, como hacen `sistema/rocola/Pruebas/Lanzador` y
  `Pruebas/RocolaOs/vida/prueba.sh`): NUNCA cambies la hora ni reinicies ESTA máquina. (d) El Soloist falso saca la duración de cada
  canción de su id (`dSSS`). (e) La tarjeta de sonido de las pruebas es `Pruebas/Windows/alsa/reloj.c` (cada batería la compila si falta).
- Al terminar cada cosa visible en la ventana de ajustes, saca una CAPTURA (las baterías `unica` y `archivos` muestran cómo: `ROCOLA_CAPTURA`,
  `ROCOLA_VENTANA_UNICA_VA`, `ROCOLA_PULSA="S:toca:Unica:<nombre del mando>"`) a 1024x768, mírala tú (que nada se corte ni se monte) y deja
  las capturas finales en tu carpeta de apuntes, con su ruta en el informe: el orquestador se las enseña al dueño.

## El informe final (tu última respuesta)
1. Qué hiciste, pieza por pieza: archivos y funciones, y las DECISIONES que tomaste donde el encargo te dejaba elegir (con el motivo).
2. Lo que probaste: cada orden y batería con sus números (BIEN/MAL), y las comprobaciones nuevas que añadiste (qué demuestran).
3. Lo que NO hiciste o NO pudiste probar, y cualquier duda o riesgo que veas. Sé honesto: un «no lo probé» vale más que un «debería andar».
4. Los commits (hash y título) de tu rama.
