# Maqueta del gestor de archivos nuevo (Ctrl+F3 -> Archivos) con «agregar música desde una USB» (4-12-2026)

Encargo MA (`OBRA_49/encargos/obra49-maqueta-archivos.md`). NADA está programado: es una página para que el dueño apruebe cómo se verá
(`index.html`, se ve bien en el teléfono). Los archivos, discos y artistas de las imágenes son INVENTADOS (ninguna llave ni dato del dueño).

## De dónde sale cada imagen
- `hoy-*.jpg`: capturas REALES de la rocola (programa de referencia `/root/rocola-trabajo/ref-e80bfb7`, 1024x768, fuera de pantalla), sacadas
  con `fuentes/cap.sh` (datos inventados, una memoria USB inventada con `ROCOLA_ARCHIVOS_USB`, `ROCOLA_VENTANA_UNICA_VA=archivos`, `ROCOLA_PULSA`
  con las teclas y `ROCOLA_CAPTURA`; es el mismo método de `Pruebas/RocolaOs/archivos/prueba.sh`). Bajo el candado `pesado.lock`.
- `prop-*.jpg`: la PROPUESTA, dibujada con `fuentes/ventana.html` (HTML y CSS con los colores de la ventana de hoy: `CFondo`, `CTexto`,
  `CTenue`, los botones y la columna de `RocolaOs.UnicaVentana.cs`) PUESTA SOBRE la captura real `hoy-datos` (solo se tapa la zona de la página:
  x 188..940, y 72..668 de la ventana; todo lo demás —columna de secciones, título, «Listo»— es el de verdad). Se rehace con
  `NODE_PATH=$(npm root -g) node fuentes/arma.js CARPETA_DE_CAPTURAS . OX OY` (OX, OY: dónde cae la ventana en la captura; ver abajo).
  Los iconos son trazos simples dibujados a mano en SVG: en el programa irían dibujados con SkiaSharp igual, sin imágenes con derechos.
- `fuentes/base.png` es la captura base usada por `ventana.html`.

## Notas técnicas para quien lo programe (NO van en la página del dueño)
**Qué sirve del marco de la ventana única** (`RocolaOs.Unica*.cs`): la sección «Archivos» ya se registra con `UnicaRegistra`; el marco da la columna, el título
y el pie. Para el gestor nuevo conviene declararla SIN `Pestanas` y con UNA tarjeta ancha (`UnicaTarjeta.Nueva(..., -1, ...)`) cuyo contenido sea UNA
sola `UnicaFilas.Pieza(alto, ancho => ...)` de unos 752 x 590 px que dibuje todo lo de dentro (la página mide 752 de ancho y va de y=72 a y=668).
Así se evita que el marco coloque filas sueltas y se manda el gestor como una pieza viva (`UnicaPiezaViva { Pieza, Refresca }`, el mismo mecanismo de
`UnicaArchivosCtl.CreaLista`; `Refresca` se llama cada 0,5 s: ahí se miran las USB cada 2 s como hoy).
**Piezas nuevas** (todas `IPieza` con `CajaPieza`, pintadas con SkiaSharp como `RocolaOsListaArchivos` de `RocolaOs.ArchivosPiezas.cs`):
1. panel de LUGARES (lista vertical con icono, nombre y dos líneas; un lugar por USB conectada: sustituye a «Otra memoria»);
2. barra de MIGAS (clic en cada trozo) con ◀ y ▲ y los botones de vista (iconos/lista);
3. REJILLA DE ICONOS (columnas según el ancho: 5 a 752 px; recorrido con las flechas por filas; la selección y el foco) y la LISTA (ya existe:
   `RocolaOsListaArchivos`, se le añade el icono de tipo y, para la USB, la columna de casillas);
4. BARRA DE ACCIONES (botones con icono: se puede reusar `BotonPlano` de `Nativo/PiezasAjustesXp.cs` y `UnicaFilas.Boton`, que ya sabe ponerse gris con una función);
5. MENÚ CONTEXTUAL (lo que no existe en el marco: una hoja pequeña sin título sobre la ventana, como `RocolaOsConfirma` pero sin pregunta; se cierra con Escape o
   un clic fuera; las acciones son las mismas funciones de `UnicaArchivosCtl`: `Abre`, `Renombra`, `Borra`, `Nuevo`, `Copia`, `Devuelve`);
6. el diálogo de la pregunta (se reusa `RocolaOsConfirma`; ya admite título, texto de varias líneas y el texto del botón «Sí») y la barra de progreso
   (el parche a medias de A tiene una, `RocolaOsBarraCopia`, de 10 px).
Lo que NO cambia: toda la lógica de `RocolaOs.Archivos.cs` (`RocolaOsArchivos`, `RocolaOsPapelera`: rutas que no salen de su raíz, llaves 0600, papelera, tope),
el editor de texto y los diálogos (`RocolaOsAbreTexto`, `RocolaOsPideNombre`).
**Iconos**: seis funciones de dibujo con trazos (`DibujaIcono(SKCanvas, tipo, caja)`) para carpeta, texto, imagen, música, llave y otro; más USB, datos, papelera
y la música con candado para los lugares. El tipo sale de la extensión (como `tipo()` en `fuentes/ventana.html`); «llave» ya lo decide `RocolaOsArchivos.EsLlave`.
Un `Dictionary<tipo, SKPicture>` evita rehacerlos cada cuadro. La rocola es lenta (A4): dibujar la rejilla solo cuando algo cambia, como las demás piezas.
**Con los botones de la rocola**: llegan como teclas (`rocola_teclas.txt`: arriba/abajo/izquierda/derecha = 38/40/37/39, PONER = Intro 13, REGRESAR = Escape 27). Hoy
la ventana única cierra con Escape (`RocolaOs.UnicaVentana.cs`, ~línea 382: «Escape desde una sección cierra») y mueve el foco con Tab y las flechas (~392). Para la
propuesta (tres zonas: Lugares, Archivos, Acciones) la pieza debe QUERER las flechas, Intro y Escape cuando tiene el foco (`IPieza.QuiereTecla`, como `RocolaOsListaArchivos`)
y devolver el foco al marco solo desde Lugares; la moneda cuenta en esta hoja como en Ctrl+F3, así que la tecla de la moneda no sirve para «escribir para saltar» (igual que hoy).
**Agregar música: lo averiguado (leído en el código; NO probado en una rocola de verdad)**: `rocola-discos` monta los DEMÁS discos y las USB siempre de solo lectura y deja en
`/run/rocola-musica` las carpetas «musica»; el disco donde está instalado Rocola OS (el NTFS de Windows XP) lo monta el initramfs CON escritura en `/rocola/disco`
(las conversiones ya escriben ahí, `ROCOLA_CONVERTIDAS`). El programa junta esas carpetas con las suyas en `Form1.AllMusicRoots()` (`Codigo/Form1.Datos.cs`). El parche a medias
(`OBRA_49/a-medias/A/`, SIN revisar) elige como destino la primera raíz de `AllMusicRoots()` que cuelga de un montaje con «rw» (si no hay, el botón sale gris con el motivo), copia
solo .mp3/.wav, carátulas y .lrc, junta carpetas sin pisar (mismo nombre y tamaño se salta; mismo nombre y otro tamaño → «(2)»), escribe a `.rocolaos.parte` y renombra, pide 1 GB libre
de margen y mira `/run/rocola-disco-revisar`. Para que la biblioteca se entere propone llamar a `LoadMusicFolder()` (`Codigo/Form1.cs`, lo de F5 y Ctrl+F2) cuando la
rocola está libre (`RocolaOsLibre()`) o al cerrar la ventana; ese comportamiento («aparecen en la pared sin apagar») NO se comprobó: si no funcionara, el resumen dice
«Aparecerán al reabrir la rocola.». Falta averiguar antes de programar: (a) si en el A4 el disco de la rocola tiene su carpeta de música dentro de la partición montada con
escritura (el parche lo da por hecho; si la música está en OTRO disco, no se puede escribir y el mando queda gris); (b) cuánto tarda `LoadMusicFolder` con la biblioteca real;
(c) la marca de «sucio» de ntfs3 tras copiar (S99rocola hace `sync` a los 15 s de escribir: comprobar que cubre una copia larga o hacer un `sync` al acabar).

## Lo que no pude comprobar
- Las propuestas son dibujos HTML sobre una captura real; el aspecto exacto de las letras de la rocola (usa las de XP del disco de Windows o DejaVu Sans) puede variar un poco.
- Que todo quepa a 1024x768 con la letra de la rocola: el alto está medido en la maqueta (596 px de página), la rejilla de 5 columnas con nombres largos puede pedir 3 renglones.
- Nada de copiar música ni de la biblioteca se probó (no se programó nada).
