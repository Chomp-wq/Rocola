# Capturas de la 55, pantalla (F31, F32 y F33)

Capturas de verdad del programa de la rama `claude/55-pantalla`, fuera de pantalla (`ROCOLA_PANTALLA=fuera:1280x1024` y
`fuera:1024x768`), manejado con `ROCOLA_PULSA` y tomado con `ROCOLA_CAPTURA`. Cada cosa sale **apagada** (como viene de fábrica: la
rocola igual que la base) y **encendida** (solo su clave en `rocola_os.txt`). Van en PNG de 256 colores para que pesen poco; la
batería compara las originales, sin reducir.

Los datos son los de las baterías: seis tonos de 20 s (`Los Ejemplos - Disco Uno`, `Otra Banda`, `Larga Duracion - Disco Largo`),
con el cielo, las fiestas, el clima, el vidrio y la aurora apagados para que se vea lo que cambia. En `F32-*-encendido.png` el aviso
dice «suena enseguida» porque la repetida es la primera de la cola. Para F33, 40 discos sin portada con
nombres del catálogo (`../biblioteca33.py`), el catálogo completo de la pared (20261114.3) y su paquete de portadas, sin red.

`../capturas.sh` las vuelve a sacar (Ctrl+F3 aparte; F31, F32 y F33 con `../prueba.sh`, que además comprueba lo que se ve en ellas).

## Qué es cada una (el número es la medida de la pantalla)

| Archivo | Qué se ve |
|---|---|
| `Ctrl+F3-*-apagado.png` / `-encendido.png` | Ctrl+F3 › Pantalla › «La cola a la vista»: la tarjeta nueva «SONÓ, LA COLA Y PORTADAS» con sus tres interruptores, apagados y encendidos. |
| `F31-*-apagado.png` | El buscador recién abierto como en la base (con estos datos no hay atajos: solo «Escribe para buscar»). |
| `F31-*-encendido.png` | F31 (`acaba_de_sonar=1`): el atajo «Lo que acaba de sonar» arriba de las teclas (donde van los de siempre) y «o elige un atajo de arriba». |
| `F31-*-encendido-lista.png` | Tras VERDE en el atajo: las que sonaron enteras, la más reciente primero, con «hace 4 min», «hace 12 min», «hace 1 h» donde va la duración. |
| `F32-*-apagado.png` | Se pidió una canción que ya espera en la cola: como en la base, se cobra y entra otra vez. |
| `F32-*-encendido.png` | F32 (`ya_en_cola=1`): no se cobra; el aviso ámbar «Esa ya está en la cola» con su lugar, cuánto falta y «VERDE otra vez: pedirla de nuevo». |
| `F33-*-apagado.png` | El buscador con «ahab»: el disco tuyo «Ahab - Live Prey» (sin portada en su carpeta) con el cuadro de la «A» de siempre. |
| `F33-*-encendido.png` | F33 (`portada_paquete=1`): el mismo disco con la portada que el paquete del catálogo tiene para él. |
