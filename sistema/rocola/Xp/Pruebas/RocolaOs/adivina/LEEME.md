# «No me acuerdo quién canta» con la rocola entera

    export PATH=/root/.dotnet:$PATH
    W=/tmp/adivina-prueba DATOS0=<carpeta con musica/ y rocola_teclas.txt> REF=<programa de antes> bash prueba.sh <programa> [escenas]

`biblioteca.py` arma una biblioteca INVENTADA (una carpeta por artista de `RocolaOs/Recursos/adivina.tsv`, con un tono como canción).
Las cuentas (sin pantalla): `rocola-xp --prueba-adivina`.

Escenas: completa (menú, preguntas, 8 portadas, abrir, regresar, poner la canción: 1 crédito, aprende), regresa, atras, ninguno (tres veces,
buscador y empezar otra vez), quieta (45 s), moneda (y saltar), clasica (ROJO + ABAJO), sinmusica, apagado (`adivina=0`: globos iguales a REF).

Resultado del 22-12-2026 (máquina de pruebas, con la tabla DE PRUEBA): 27 bien, 0 mal.

Lo que esto NO prueba: el A4, el monitor del bar, Spotify de verdad, el disco «Lo mejor de» con canciones (la tabla de prueba no trae los ids
de Spotify) ni la tabla definitiva.
