# Maqueta de las fiestas (encargo MF, sistema-49)

`index.html` es la página (se ve en teléfono y en computadora; las imágenes van al lado). No se programa nada del programa.

## De dónde sale cada imagen
- `hoy-*.jpg`: capturas REALES de la rocola de referencia (`/root/rocola-trabajo/ref-e80bfb7`, JIT, 1024x768 fuera de pantalla, tarjeta llvmpipe),
  de noche (21:00) con `ROCOLA_CIELO_FECHA` en la fecha de cada fiesta y solo la función `fiestas` encendida. Escaparate = la atracción a los 58 s
  (`fuentes/cap.sh tanda`); reposo = la franja «AHORA SUENA» con música (`fuentes/cap.sh reposo`, la fecha se cambia con «Ver como se veria»);
  pared = a los 24 s. `hoy-sin.jpg` es el cielo sin fiesta (16-03-2027). `hoy-cumple.jpg` lleva un `rocola_fechas.txt` con un cumpleaños.
- `prop-*.jpg`: la captura del MISMO instante pero SIN fiesta (cielo de XP puro), con lo propuesto dibujado encima en Python (Pillow + numpy):
  formas planas y resplandores sumados, de los tamaños de hoy (banderines de ~44x54, fila del horizonte de ~34 px, 19 px en la pared).
  La aurora se recolorea por bandas con los colores de la fecha (solo donde hay aurora brillante; no toca el cubo ni los textos).
  En el reposo con música NO se recolorea (decisión del 4-12: con música la aurora lleva los colores de la canción).
- Es una IMITACIÓN de lo que pintaría el programa (el programa no está tocado): las formas finales pueden variar un poco.

## Cómo se rehace
1. Capturas: `flock -o /root/rocola-trabajo/fase11/pesado.lock ./cap.sh calienta` (una vez), `./cap.sh tanda nombre:AAAA-MM-DD ...` y `./cap.sh reposo ...`
   (rutas y programa fijos dentro del guion; necesita los datos de `Pruebas/RocolaOs/cielo-fiestas/datos.sh`).
2. Imágenes y página: `python3 build.py DESTINO && python3 page.py DESTINO` (en `fuentes/`: `deco.py` formas, `arma.py` motor y Navidad,
   `fiestas.py` una función por fecha, `piezas.py` ayudas).

No hay fuentes de letras de Microsoft ni nada privado: las capturas usaron las letras libres de respaldo.
