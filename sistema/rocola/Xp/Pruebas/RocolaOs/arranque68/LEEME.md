# El arranque de la 68 (la pared antes de comprobar todo el disco)

`bash prueba.sh PROGRAMA [escenas]` (PROGRAMA: carpeta con `rocola-xp.dll`, o `aot:CARPETA`). Tarda unos 5 minutos entera (pide gcc para «infinito», «anios» y «media»); `W` (de fábrica `/dev/shm/rocola-arr68`)
tiene que ser tmpfs, por el archivo con fecha 1601. Biblioteca inventada de 3 a 8 canciones, tarjeta nula, Soloist FALSO. No es el A4, ni NTFS de verdad, ni Spotify.

| escena | la falla |
| --- | --- |
| vacia | una carpeta de música vacía o un archivo con fecha cero apagaban la mejora para siempre y sin decirlo |
| renombrada | renombrar y reponer la fecha de la carpeta: decía «son los mismos nombres» sin compararlos |
| cortada | biblioteca guardada a la mitad y un archivo reescrito: no se volvía a guardar |
| indice | reanudando sin índice que valga, el índice del buscador se armaba y no se guardaba |
| mft | tabla NTFS muy partida: se leía un trozo y la bitácora decía que entera (imágenes de `mft.py`) |
| listas | la lista de carpetas quedaba en memoria toda la sesión |
| spotify | la pared esperaba hasta 18 s a Spotify. Ahora no espera nada; solo recién prendido, la canción de Spotify que se reanuda conserva su turno. Con `spotify_espera=0` no hay turno (se quedaba callada) |
| red | recién prendido con la red sin subir, «sin internet» soltaba ese turno y sonaba antes la tuya |
| infinito | con el catálogo más tarde que la biblioteca ya publicada, el ∞ se quedaba sin catálogo hasta 6 horas |
| anios | el ∞ armaba su índice antes de acabar de leer los años (`rocola_anios.txt`) y no lo rehacía hasta 6 horas (venía de la 67) |
| anios_una | con una sola pensada y «no hay otra que pensar», el índice de los años esperaba el reintento de 60 s (podía callar entre dos canciones) |
| anios_copia | copiando música con la rocola abierta, el índice se quedaba con la tabla de años vieja (un regional de 2020 pasaba por el año de su artista) |
| media | biblioteca guardada cortada y el catálogo llega a media lectura: no se volvía a guardar |

`ROCOLA_ARR68=0` quita lo de publicar antes; `ROCOLA_ARR68_FRIO=1|0` fuerza «recién prendido»; `ROCOLA_MFT=0|imagen` quita o sustituye la tabla del disco.
