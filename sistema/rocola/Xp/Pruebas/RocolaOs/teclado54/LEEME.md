# El teclado de la 54 otra vez en el buscador (la 57, arreglo de emergencia)

El dueño (17-12-2026): «devuelve el teclado anterior en el buscador [...] el teclado actual del buscador es simplificado, no me gusta, quiero que sea
como el de la versión 54 otra vez».

- Entre sistema-54 (`19cfb64a`) y la 57 lo único que cambió el teclado del buscador es F14 `teclado_facil` (la 55, `RocolaOs.Fv3.cs`, ganchos
  g1490-g1492), encendida de fábrica el 15-12-2026. Ahora va **apagada de fábrica**: sin la clave en `rocola_os.txt` sale el teclado de XP de la 54
  (números, QWERTY con la Ñ, ESPACIO y BORRAR) y las sugerencias de siempre (desde 1 letra, de tamaño normal, hasta 5). El interruptor se queda en
  Ctrl+F3 > Pantalla > Para quien no sabe usarla.
- **Pendiente del dueño:** el paso 10 de la guía de F6 (`RocolaOs.Fv3Guia.cs`, «Escribe el nombre») dibuja el teclado ABC de F14
  (`capturas/guia-paso10-contra-teclado.jpg`). No se tocó.

## Capturas y números (JIT, datos de `dueno55/datos.sh`, dos corridas de cada una)

`capturas/buscador-1280x1024-vacio.jpg` y `capturas/buscador-1280x1024-los.jpg`: la 54, la 57 sin el arreglo y la 57 con el arreglo.

Diferencia media de `fv3/mide.py` contra la primera corrida de la 54 (0 a 255):

| Medida | Momento | Teclado: otra corrida de la 54 / con el arreglo / sin el arreglo | Sugerencias: con el arreglo / sin el arreglo |
|---|---|---|---|
| 1280x1024 | vacío | 0,35 / 0,45 / 24,13 | |
| 1280x1024 | «l» | 0,39 / 0,45 / 24,93 | |
| 1280x1024 | «los» | 0,36 / 0,52 / 24,77 | 0,44 / 18,31 |
| 1024x768 | vacío | 0,38 / 0,10 / 26,06 | |
| 1024x768 | «l» | 0,32 / 0,11 / 26,27 | 0,10 / 30,19 |
| 1024x768 | «los» | 0,25 / 0,24 / 26,24 | 0,15 / 20,98 |

Órdenes con el arreglo, igual que sin él: `unica` 761/0, `telefono` 54/0, `telefono-pedir` 16/0, `telefono55` 47/0, `dueno55` 79/0,
`nostalgia` 77/0, `pantalla55` 63/0, `memoria-cuadro` 35/0, `teclas` 72, `guia` 66/0, `buscador2` 183/0, `buscador-piezas` 6/0, `fv2` 33/0,
`fv4` 45/0 (una vez 44/1 en «100 000 vueltas... piden 12336 B», luego 3 de 3 bien con y sin el arreglo: de tiempos), `tecnicas-vivo` 39.
Huellas iguales: cielo 3, sonido 26 (`hashcadena`, 13 MP3), técnicas 35 (todas juntas `24c9095d`). `ganchos.py` TODO BIEN. NativeAOT sin avisos IL/AOT.
