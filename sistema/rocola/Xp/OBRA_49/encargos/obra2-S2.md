# Encargo S2: «El catálogo de Spotify» (los números 2 y 9 de la lista del dueño)

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes) y `sistema/rocola/Xp/REVISION_MEJORAS_2026-12-02.md` §3.
- Tu letra: **S2**. Tu carpeta de salida: `<TU_CARPETA_DE_TRABAJO>/m2S2` (trabajo de baterías: `<TU_CARPETA_DE_TRABAJO>/m2S2-w`). Tus ganchos libres: **g740 a g749** (ojalá ninguno).
- Tus archivos: `RocolaOs/RocolaOs.SpotifyCatalogo*.cs`, `RocolaOs.SpotifyCatalogoMemoria.cs`, `RocolaOs.DiscoDorado*.cs`, `RocolaOs.BuscadorEspera.cs`, `RocolaOs.SpotifyPide.cs`, `RocolaOs.SpotifyEdiciones.cs`, y `Pruebas/RocolaOs/catalogo/` (la API falsa y la batería).
- Compartidos (lo mínimo, en un bloque aparte marcado «(S2)»): `RocolaOs.UnicaSpotify.cs` (tu fila, AL FINAL de la tarjeta que toque; otro programador, S1, añade dos filas en esa misma hoja), `RocolaOs.UnicaVentanaPrueba.cs`.
- NO toques `RocolaOs.SpotifyFuente.cs`, `RocolaOs.Spotify.cs` ni `pulso/` (son de S1) ni lo del buscador que se VE (`RocolaOs.BuscadorSugerencias*.cs`, `RocolaOs.BuscadorCargando.cs`: va en otra obra, con maqueta).
- El detalle: `sistema/rocola/Xp/OBRA_49/informes/G4.md` (G4-04 y G4-C2). Documentos: `sistema/rocola/Xp/FASE11_catalogo.md` (§13: la memoria temporal, la poda), `REDISENO_BUSCADOR/PROPUESTA.md`.

## 2. La memoria de «Lo mejor de ARTISTA» y de las paredes de artista, a 7 días
- `RocolaOs.SpotifyCatalogoMemoria.cs`, `CaducaHoras`: `ParedCanciones` (48 h) y `ParedArtista` (72 h) pasan a 7 días (168 h), como las búsquedas. Los discos siguen en 30 días. Sigue siendo memoria TEMPORAL con fecha (los términos de Spotify): lo leído del disco no estrena vida y lo vencido solo se sirve lo que ya está decidido (no cambies esas reglas).
- Pon al día lo que DICE esos tiempos: Ctrl+F3 → Spotify (los textos que salen de `CaducaHoras`), la orden `--prueba-unica-spotify` y la escena de la memoria de `catalogo`.
- Di en tu informe cuántas peticiones ahorra según el código (el revisor cuenta de ~4 a ~1,7 por artista y semana).

## 9. Ocultar las canciones explícitas de Spotify
Spotify marca cada canción con `explicit` y hoy el programa lo ignora. En un billar con familias el dueño quiere poder esconderlas.
- Clave `spotify_sin_explicitas` de `rocola_os.txt` (0 de fábrica = como hoy) e interruptor en Ctrl+F3 → Spotify: **«Ocultar las canciones explícitas de Spotify»** («No salen en el buscador ni en los discos de Spotify. Tu música no cambia.»). Se aplica al momento (lo que ya está en pantalla se rehace o, como mucho, vale desde la siguiente búsqueda: dilo).
- Lee `explicit` en TODOS los sitios donde se leen canciones de Spotify (la búsqueda, las canciones de un disco, el disco dorado, las canciones de un artista) y guárdalo con la canción en la memoria de la pantalla y en la memoria de disco. Mira qué guarda hoy la memoria de disco: si guarda lo que contestó Spotify tal cual, el dato ya está; si guarda un resumen sin ese campo, lo guardado de antes no lo trae: entonces, con el interruptor encendido, lo que no se sabe si es explícito se vuelve a pedir (no se enseña a ciegas ni se esconde a ciegas). Decide y explícalo.
- Encendido: una canción explícita NO sale en los resultados del buscador, ni en la lista de un disco de Spotify (el disco sale con las demás; si TODAS lo son, el disco no sale o sale vacío con un aviso: elige lo más claro y dilo), ni en el disco dorado, ni cuenta para completar listas. Y NUNCA se puede pedir ni cobrar: además del filtro, la pedida de una explícita se rechaza en el punto donde se pide (`RocolaOs.SpotifyPide.cs`) sin cobrar, por si queda una lista vieja en pantalla.
- Tu música no cambia: los MP3 del dueño salen siempre; la sustitución invisible (tu MP3 sonando desde su misma grabación de Spotify) NO se toca.
- El orden y las casillas de lo demás no cambian (lo que entra en el sitio de una escondida es lo siguiente de la lista de siempre). Con el interruptor apagado, EXACTAMENTE lo de hoy (compruébalo: las baterías que comparan listas deben dar lo mismo).
- Pruebas: la API falsa de `catalogo` debe marcar algunas canciones como explícitas (mira cómo inventa sus canciones; añade las que hagan falta sin cambiar lo que devuelve a las escenas de hoy); `--prueba-buscador-spotify` con cuentas nuevas (el filtro, la mezcla, el dorado) y una escena nueva `explicitas` en `catalogo/prueba.sh` (apagado: salen; encendido: no salen en el buscador ni en el disco ni en el dorado; pedir una por la vía de pruebas no cobra).

## Al terminar
- Compila (0 errores, los 10 avisos de siempre), `ganchos.py` TODO BIEN, `--prueba-unica` entera, `--prueba-unica-spotify`, `--prueba-buscador-spotify` (también con su carpeta de memoria: `ROCOLA_IA_DATOS`), y las baterías `catalogo` (ENTERA: con `EL PROGRAMA DE REFERENCIA (el de la rama sin tus cambios, compilado aparte: ver OBRA_49/LEEME.md)` da 360 o más bien y 0 mal) y `buscador2/prueba.sh`.
- Documenta: `sistema/rocola/Xp/FASE11_catalogo.md` (un apartado nuevo al final). NO toques `AGENTS.md` ni `PENDIENTE.md`.
- Una captura a 1024x768 de Ctrl+F3 → Spotify con la fila nueva, y del buscador con y sin las explícitas.
