# Medir solo con la rocola libre

`prueba.sh BIN` (carpeta con `rocola-xp.dll`, o el nativo). Crea 16 canciones de ruido, y con los hilos de verdad del repaso y de la cola comprueba:
libre o no libre, la pausa a media canción (menos de 50 ms), que lo medido con pausas es igual bit a bit, lo pedido antes que el repaso, los casos en
que piden justo la que está en pausa, soltar la que lleva mucho en pausa, cambiar la curva de la B, dos hilos y cerrar. Usa 2 núcleos (`CPUS`).
Unos 2 minutos (con la máquina cargada, más). No mide rapidez ni cuadros.
También: el renglón «medida al entrar a la cola» de lo pedido que acaba el repaso, la suelta justo antes de marcarla urgente, el paso de la cadena A a
la B con una de la A a medias o soltada, que los dos hilos empiecen al acabar de revisar la lista y que una prueba de bocinas cuente como que algo suena.

## La regla del dueño (30-12-2026): lo que está en la fila se mide siempre
`SOLO=cola bash prueba.sh BIN` (unos 110 s; `dotnet` en el PATH). Rocola entera, `medida_solo_callada=1`, música sonando y 30 en la fila sin medir (puestas por el estado vivo, como tras un apagón): a los 30 s hay 17 medidas (la que suena y las 16 siguientes) y la biblioteca sigue en pausa; con SALTAR se miden las demás conforme avanzan; ninguna suena sin medida (`en_vivo=0`) y las 12 canciones que nadie pidió no se miden. Si se quita la medida de la fila (el bucle de las 16 en `RocolaOsLatidoMedida`), falla. La que el repaso tenía en pausa y entra a la fila la mira `--prueba-medida-libre` («urgente»).
