# Medir solo con la rocola libre

`prueba.sh BIN` (carpeta con `rocola-xp.dll`, o el nativo). Crea 16 canciones de ruido, y con los hilos de verdad del repaso y de la cola comprueba:
libre o no libre, la pausa a media canción (menos de 50 ms), que lo medido con pausas es igual bit a bit, lo pedido antes que el repaso, los casos en
que piden justo la que está en pausa, soltar la que lleva mucho en pausa, cambiar la curva de la B, dos hilos y cerrar. Usa 2 núcleos (`CPUS`).
Unos 2 minutos (con la máquina cargada, más). No mide rapidez ni cuadros.
También: el renglón «medida al entrar a la cola» de lo pedido que acaba el repaso, la suelta justo antes de marcarla urgente, el paso de la cadena A a
la B con una de la A a medias o soltada, que los dos hilos empiecen al acabar de revisar la lista y que una prueba de bocinas cuente como que algo suena.
