# «No me acuerdo quién canta» con la rocola entera

    export PATH=/root/.dotnet:$PATH
    W=/tmp/adivina-prueba DATOS0=<carpeta con musica/ y rocola_teclas.txt> REF=<programa de antes> bash prueba.sh <programa> [escenas]

`biblioteca.py` arma una biblioteca INVENTADA (una carpeta por artista de `RocolaOs/Recursos/adivina.tsv`, con un tono como canción).
Las cuentas (sin pantalla): `rocola-xp --prueba-adivina`.

Escenas: completa (menú, preguntas, 8 portadas, abrir, regresar, poner la canción: 1 crédito, aprende), regresa, atras, ninguno (tres veces,
buscador y empezar otra vez), quieta (45 s), moneda (y saltar), memoria (ida y vuelta un minuto entre la pregunta y las 8), clasica (ROJO + ABAJO), sinmusica, apagado (`adivina=0`: globos iguales a REF).

Resultado del 23-12-2026 (máquina de pruebas, muy cargada): los 29 puntos bien. 15 de ellos («completa», «ninguno», «moneda») solo con `ESCALA=2.5`
(teclas más separadas): con la máquina cargada, lo que se aprieta mientras se arma la pantalla no cuenta. Memoria, un minuto de ida y vuelta: 356 a 358 MB.

Lo que esto NO prueba: el A4, el monitor del bar, Spotify de verdad ni el disco «Lo mejor de» con canciones.
