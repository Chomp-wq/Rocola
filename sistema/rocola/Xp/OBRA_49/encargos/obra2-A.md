# Encargo A: «Archivos» (el número 5 de la lista del dueño: agregar música desde una memoria USB)

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes) y `sistema/rocola/Xp/REVISION_MEJORAS_2026-12-02.md` §3.
- Tu letra: **A**. Tu carpeta de salida: `<TU_CARPETA_DE_TRABAJO>/m2A` (trabajo de baterías: `<TU_CARPETA_DE_TRABAJO>/m2A-w`). Tus ganchos libres: **g720 a g729** (ojalá ninguno).
- Tus archivos: `RocolaOs/RocolaOs.Archivos*.cs`, `RocolaOs/RocolaOs.UnicaArchivos.cs`, archivos NUEVOS tuyos (`RocolaOs.ArchivosMusica*.cs`), y `Pruebas/RocolaOs/archivos/`. De los guiones del sistema solo si de verdad hace falta (`usr/bin/rocola-discos`, `etc/init.d/S99rocola`), lo mínimo, y dilo.
- Compartidos (lo mínimo, en un bloque aparte marcado «(A)»): `RocolaOs.UnicaVentanaPrueba.cs` y `Pruebas/RocolaOs/unica/prueba.sh` (tus escenas AL FINAL, con nombres que empiecen por `archivos`).
- El detalle: `sistema/rocola/Xp/OBRA_49/informes/G3.md` (C-01). Documentos: `sistema/rocola/Xp/FASE11_archivos.md` (o como se llame el del gestor: búscalo), `sistema/INTEGRACION_ROCOLA_XP.md`, `sistema/ACT_sistema-activa.md` y en `AGENTS.md` lo del gestor de Archivos (20 y 21-11-2026), lo del disco «sin revisar» (7-11 y 30-11-2026) y `rocola-discos` (la memoria de dónde está la música, 30-11/1-12-2026).

## Lo que pide el dueño
Hoy, para meter música nueva a la rocola hay que arrancar Windows XP. Quiere hacerlo desde la propia rocola: conectar una memoria USB, abrir Ctrl+F3 → Archivos, elegir una carpeta (o varias canciones) de la USB y **«Copiar a la música de la rocola»**; y que aparezca en la pared.

## Lo que tienes que averiguar ANTES de programar (y decir en tu informe)
1. DÓNDE vive la música de la rocola en Rocola OS y si se puede escribir ahí: cómo encuentra `rocola-discos` las carpetas de música, cómo monta el initramfs/`S99rocola` el disco de la rocola (`/rocola/disco`, NTFS con ntfs3: ¿con escritura?; las conversiones ya escriben en él: `ROCOLA_CONVERTIDAS`), y qué raíces de música usa el programa (las de XP importadas). Elige el destino con una regla clara y segura: la carpeta de música del disco de la rocola que la rocola YA usa (si hay varias, la primera que esté en un disco con escritura; si ninguna se puede escribir, el mando sale en gris con el motivo).
2. Cómo se entera XP de canciones nuevas (el escaneo de la biblioteca: al arrancar, o con Ctrl+F2 «Actualizar»/«Agregar carpeta»): que lo copiado APAREZCA en la pared sin apagar; si solo aparece al reabrir, que lo diga claro al acabar («Aparecerán al reabrir la rocola.»). No uses nada de `Codigo/` más que llamándolo; un gancho solo si no hay otra forma.
3. Qué archivos reconoce la biblioteca de XP (extensiones de música y de carátulas) para copiar SOLO eso (música, carátulas y letras `.lrc`; nada de programas ni de lo demás). Los videos no reciben soporte: no les añadas nada (si XP los reconoce como parte de un disco, se copian como un archivo más; no hagas nada especial por ellos).

## Lo que tiene que hacer
- En la hoja de Archivos, con una carpeta o archivos de una memoria USB elegidos: el botón «Copiar a la música de la rocola». Pregunta antes diciendo cuánto es («312 canciones, 1,4 GB, a Música de la rocola → «Los Bukis»»).
- La carpeta conserva su nombre y su forma (artista/disco), saneando los nombres para NTFS. Si ya existe una carpeta con ese nombre, se JUNTA sin pisar nada: un archivo que ya está (mismo nombre y tamaño) se salta; uno con el mismo nombre y otro tamaño se copia con «(2)». NUNCA se borra ni se sobrescribe nada del disco de la música.
- La copia va en un hilo de fondo a prioridad baja (que no tire de la música que suena: `nice`, trozos chicos, cediendo), con PROGRESO a la vista (canción N de M, MB, cuánto falta más o menos) y botón «Cancelar» (lo copiado hasta ahí se queda; el archivo a medias se quita). Cada archivo se copia a un nombre temporal (`.parte`) y se renombra al acabar (un apagón no deja una canción cortada con nombre bueno); al final, que quede escrito en el disco de verdad (mira cómo cuida `S99rocola` el NTFS tras escribir: la marca de sucio).
- Antes de empezar: sitio libre de sobra (lo que pesa más un margen de 1 GB); el disco NO marcado «sin revisar» (`/run/rocola-disco-revisar`: entonces en gris, con el motivo y qué hacer); la USB sigue de solo lectura.
- Al acabar: un resumen («Copiadas 310. 2 ya estaban.» y lo que falló, con su nombre) y la biblioteca al día (punto 2). Queda apuntado en la bitácora (cuántas, a dónde; nunca rutas de llaves ni nada privado).
- Si se saca la USB a media copia, o el disco se llena: se para sin romper nada y lo dice.
- Sin `ROCOLA_OS` o fuera de Rocola OS: no se ofrece.
- Que se pueda manejar con el teclado, el ratón y los botones de la rocola, como el resto de la hoja.

## Pruebas
- La batería `archivos` ya monta USB falsas: escenas nuevas (copiar una carpeta con dos niveles; juntar con una que ya existe; un archivo repetido de otro tamaño; sin sitio —fíngelo con una variable solo de pruebas—; el disco «sin revisar»; cancelar a la mitad; la USB que desaparece; nombres raros; un archivo que no es música no se copia) y que la canción nueva aparezca en la biblioteca. La orden de cuentas de Archivos (`--prueba-archivos` o como se llame), ampliada con lo que sea cuenta pura (sanear nombres, decidir repetidos, sitio).
- En las pruebas, el «disco de la música» es una carpeta de la prueba: NUNCA escribas fuera de tu carpeta de trabajo.

## Al terminar
- Compila (0 errores, los 10 avisos de siempre), `ganchos.py` TODO BIEN, `--prueba-unica` entera bien, tu orden, y las baterías `archivos` (entera) y `unica`.
- Documenta en el documento del gestor de Archivos (un apartado nuevo al final) y en `sistema/rocola/Xp/REDISENO_AJUSTES/PROPUESTA.md` («Dónde quedó cada cosa»). NO toques `AGENTS.md` ni `PENDIENTE.md`.
- Capturas a 1024x768: el botón en la hoja, la pregunta, el progreso y el resumen.
