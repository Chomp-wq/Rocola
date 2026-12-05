# Encargo AR (sistema-49): el gestor de archivos nuevo y agregar música desde una memoria USB

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y, en
`AGENTS.md`, la entrada del 4-12-2026 «Decisiones del usuario del 4 de diciembre de 2026, para sistema-49, al ver TRES maquetas…», su punto (3), y la
petición del 4-12-2026 «mejorar el aspecto del gestor de archivos…». LA MAQUETA APROBADA: `sistema/rocola/Xp/OBRA_49/maquetas/archivos/`
(`index.html`: cómo se ve todo, y SOBRE TODO `LEEME.md`, «Notas técnicas para quien lo programe»: qué sirve del marco de la ventana única, las piezas
nuevas, los iconos, los botones de la rocola y lo averiguado de agregar música). EL ENCARGO VIEJO DE AGREGAR MÚSICA, `obra2-A.md` (lo que pide y cómo
se prueba: SIGUE VALIENDO donde la maqueta no diga otra cosa) y su PARCHE A MEDIAS SIN REVISAR, `OBRA_49/a-medias/A/0001-*.patch`: úsalo como punto de
partida para la copia (`RocolaOs.ArchivosMusica*.cs`), REVISÁNDOLO línea por línea (no lo des por bueno). El gestor de hoy: `RocolaOs/RocolaOs.Archivos*.cs`
y `RocolaOs/RocolaOs.UnicaArchivos.cs`.

## Lo distinto de la base para este encargo
- Tu letra: **AR**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-AR` (compila a `.../bin`; baterías en `.../w`).
- EL PROGRAMA DE REFERENCIA: compila tú la rama principal tal como la recibes en `/root/rocola-trabajo/obra49-AR/ref` y compara contra ella.
- Tus ganchos libres: **g860 a g869** (lo esperado: ninguno, o uno para que la biblioteca se entere de la música nueva).
- A la vez trabajan TE (el teléfono: una sección nueva en Ctrl+F3) y otros; ya está juntado G (guardar la bitácora en una memoria USB,
  `RocolaOs.GuardaUsb.cs`: monta la USB con escritura SOLO mientras guarda; si la ventana de Archivos la tenía de solo lectura, la remonta y vuelve a
  dejarla de solo lectura): que lo tuyo y lo suyo no se pisen (las dos cosas montan USB: usa la misma vía de montar/desmontar y el mismo candado si lo hay).
- Commits: en español (qué y por qué), terminando cada mensaje SOLO con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` (ninguna «Co-Authored-By», ningún nombre de modelo de IA).

## Lo que decidió el dueño (las 11, todas como lo recomendado; «se me hace muy completo»)
1. **Vista de fábrica: ICONOS.** Los botones ▦ ☰ la cambian y la rocola la recuerda (una clave de `rocola_os.txt`).
2. **«Música de la rocola» como un LUGAR SOLO PARA MIRAR** (ahí no se renombra, ni se borra, ni se edita; sirve para ver qué hay y comprobar que lo
   copiado llegó).
3. **El clic derecho** con las mismas acciones que los botones (un menú chico que se cierra con Escape o un clic fuera).
4. **Fuera las tres pestañas**: Datos de la rocola, Música de la rocola, cada memoria USB (con su nombre y cuánto le queda) y la Papelera son LUGARES a la
   izquierda; arriba la ruta tocable (migas) con ◀ ▲ y los botones de vista; en el centro los archivos con icono por tipo (carpeta, texto, imagen, música,
   llave, otro); abajo la barra de acciones con dibujito («A la papelera» en rojo suave) y una línea corta de estado (lo elegido y cuánto sitio queda). Los
   botones «Subir» y «Otra memoria» desaparecen; «Abrir / Entrar / Ver» se llama siempre «Abrir». Una llave: el botón dice «Ver (tapada)» y el editor de
   hoy la enseña tapada. La Papelera: devolver, borrar ya o vaciar. En una USB, lo que no es música (fotos, programas) se ve apagado: se mira, no se copia.
5. **Elegir canciones: una carpeta entera o canciones marcadas con casillas** (en la vista de lista dentro de un disco de la USB; con los botones, PONER
   marca o quita la marca).
6. **La pregunta, como en la maqueta:** «8 canciones, 34 MB, a Música de la rocola → «Los Cuervos del Sur»; ya están 2: se saltan».
7. **La música nueva sale en la pared cuando la rocola esté libre** (sin música sonando, sin cola ni créditos: `RocolaOsLibre()`) **o al cerrar la
   ventana**, con un aviso corto («Música nueva: buscando canciones…»), para que la pared no se mueva mientras alguien elige. COMPRUEBA que de verdad
   funciona (la vía que propone el parche es `LoadMusicFolder()` de `Codigo/Form1.cs`, la de F5 y Ctrl+F2; mira que no pierda la cola, lo que suena ni
   los créditos y cuánto tarda con una biblioteca grande de prueba). Si no se puede bien, el resumen dice «Aparecerán al reabrir la rocola.» y dilo.
8. **Qué se copia: canciones (.mp3 y .wav), carátulas y letras (.lrc).** Los videos no se tocan (no reciben soporte).
9. **Margen de sitio: 1 GB libre de más** antes de empezar.
10. **REGRESAR (los botones de la rocola) sube una carpeta y, en la raíz, vuelve a Lugares; Escape cierra la ventana desde Lugares.** Tres zonas (Lugares,
    Archivos, Acciones): ◀ ▶ (o Tab) pasan de una a otra, ▲ ▼ y ◀ ▶ dentro de los iconos mueven el recuadro, PONER abre; escribir las primeras letras
    salta a un nombre, como hoy (la moneda no escribe).
11. **DOS botones para copiar:** verde «Copiar a la música de la rocola» y gris «Copiar a los datos» (para llaves y archivos de la rocola, como hoy).

Cuando no se puede, el botón va en gris y la línea de abajo dice por qué y qué hacer (como el resto de los ajustes): sin memoria conectada, sin sitio,
el disco «sin revisar» (`/run/rocola-disco-revisar`), «Música de la rocola» solo para mirar, y si la música está en un disco que no se puede escribir.
Reglas que NO cambian: toda la lógica de `RocolaOs.Archivos.cs` (rutas que no salen de su raíz, la Papelera y su tope, las llaves 0600 sin enseñarse
enteras), el editor de texto; NUNCA se borra ni se pisa nada de la música (mismo nombre y tamaño se salta; mismo nombre y otro tamaño, «(2)»); la USB
sigue de solo lectura salvo copiar desde ella; cada archivo se escribe a un nombre provisional y se renombra al final; cancelar deja lo copiado y quita
el archivo a medias; sacar la USB o llenar el disco para la copia sin romper nada y lo dice; la copia en un hilo de fondo a prioridad baja que no tira de
la música que suena; al acabar un `sync` (la marca de «sucio» de ntfs3: `ACT_sistema-activa.md`); la bitácora dice cuántas y a dónde. Sin `ROCOLA_OS`, no
se ofrece. Todo cabe en la ventana de hoy a 1024x768 sin desplazar (`--prueba-unica` lo comprueba) y se ve bien a 1920x1080; la rocola es lenta (el A4):
la rejilla se dibuja solo cuando algo cambia.

## Cómo se prueba
- Compila (0 errores, los 10 avisos de siempre), `ganchos.py` TODO BIEN, `--prueba-unica` 0 mal.
- Tu orden (la del parche, `--prueba-archivos-musica` o la que sea) con las cuentas de la copia: juntar sin pisar, «(2)», nombres para NTFS, el margen,
  qué extensiones, cancelar.
- La batería `Pruebas/RocolaOs/archivos/prueba.sh` ENTERA, puesta al día con el gestor nuevo (lugares en vez de pestañas, los nombres nuevos de los
  botones) y con las escenas de copiar de `obra2-A.md` (una carpeta con dos niveles; juntar con una que ya existe; repetido de otro tamaño; sin sitio
  fingido con una variable solo de pruebas; el disco «sin revisar»; cancelar a la mitad; la USB que desaparece; nombres raros; canciones marcadas; la
  música nueva que aparece en la pared con la rocola libre y al cerrar la ventana). En las pruebas el «disco de la música» es una carpeta de la prueba:
  NUNCA escribas fuera de tu carpeta de trabajo. Y la batería `unica` entera, `guarda-usb` (que lo de G siga bien) y `--prueba-guarda-usb` (con
  `ROCOLA_DISCO` puesto). Cada MAL comparado con tu referencia.
- Todas las baterías con `setsid nohup flock -o /root/rocola-trabajo/fase11/pesado.lock bash -c '…; touch MARCA' > LOG 2>&1 < /dev/null &` y esperando
  la marca (no con la tarea de fondo de tu herramienta). Dentro de ese candado no compiles con `flock pesado.lock`.
- CAPTURAS para el dueño a 1024x768 y 1920x1080, como las de la maqueta: los datos, una USB, dentro de un disco en lista con casillas, el clic derecho,
  una llave, la papelera, sin ratón (el recuadro en cada zona), la pregunta, el progreso, el resumen, y los grises. MÍRALAS TÚ y compáralas con la maqueta.

## El informe
Además de lo de la base: lo hecho de cada decisión, lo que averiguaste (dónde vive la música y si se puede escribir; si la música nueva sale en la pared
sin reabrir y cuánto tarda), qué cambiaste del parche a medias y por qué, los números de cada prueba, la ruta de las capturas y lo que no se puede probar
aquí (una USB y el disco NTFS de verdad, el A4). Documenta en el documento del gestor de Archivos y en `REDISENO_AJUSTES/PROPUESTA.md` («Dónde quedó cada
cosa»). NO toques `AGENTS.md` ni `PENDIENTE.md`.
