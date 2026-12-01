# El cielo de noche: nebulosas y luna nuevas (maqueta)

Peticiones del dueno del 1-12-2026: que vuelvan las nebulosas, pero mas naturales para un cielo de noche, y una luna mas realista.
**Estado (1-12-2026): la LUNA real (L1) esta aprobada y programandose (`luna_real`). Las NEBULOSAS elegidas son las de la primera vuelta (dibujadas con ruido: la franja con nubes de gas), reactivas a la musica en color e intensidad; confirmadas el mismo dia: la 1 (franja con nubes de color), reaccion FUERTE; se estan programando (`nebulosas_musica`). Las LUNAS ESPECIALES (luna de sangre, eclipse parcial, superluna, luna dorada) estan en la cuarta version de la pagina y esperan su respuesta. La franja de foto de la NASA (opcion A de la segunda version, `via-lactea.jpg` de `arma.py`) NO fue la elegida.**

- `maqueta-nebulosas-y-luna.html`: la pagina que se le enseno (artefacto `8XT3Jio9YwEP7vpxES3cWA`). Dibuja sobre una captura real del reposo
  de noche (`cielo/hoy.png`, sin nebulosas; `cielo/xp.png`, con las de XP): las nebulosas A (via lactea), B (nubes de gas) y C (las dos),
  y la luna L1 (real), L2 (real con resplandor) y L3 (pintada).
- `arma.py`: saca de las imagenes de la NASA lo que usa la pagina: el disco de la luna (`luna-color.jpg`, 512 x 512), su relieve como normales
  (`luna-relieve.png`), la luna pintada (`luna-pintada.jpg`) y la franja de la via lactea ya puesta sobre la pantalla (`via-lactea.jpg`, 1024 x 470).
  Las rutas son las del taller de la sesion: hay que cambiarlas para correrlo otra vez. Las imagenes no van en el repositorio todavia.

## De donde salen las imagenes (NASA, uso libre; se pide dar el credito)
- La luna: «CGI Moon Kit», https://svs.gsfc.nasa.gov/4720 (`lroc_color_poles_2k.tif`, el color; `ldem_3_8bit.jpg`, las alturas).
  Credito: NASA's Scientific Visualization Studio.
- La via lactea: «Deep Star Maps 2020», https://svs.gsfc.nasa.gov/4851 (`milkyway_2020_4k_gal.exr`, 4096 x 2048, coordenadas de la galaxia).
  Credito: NASA/Goddard Space Flight Center Scientific Visualization Studio. Gaia DR2: ESA/Gaia/DPAC.

## Como se hace cada cosa (para cuando se programe)
- **La luna**: proyeccion ortografica de la cara visible (el mapa esta centrado en la longitud 0), ladeada 14 grados. La luz: mezcla de
  Lommel-Seeliger (2·mu0/(mu0+mu), que deja la luna llena plana como la de verdad) y Lambert; el relieve (la normal torcida por la pendiente del
  terreno, exagerada) solo cuenta cerca de la sombra y lejos del borde; un revelado `1-(1-v)^1.55` la aclara contra el cielo. La parte oscura es
  transparente (se ve el cielo) con un poco de luz cenicienta en las fases finas. En la rocola: hornearla con Skia una vez por fase (como hoy
  `HorneaLuna`), a partir de dos mapas chicos embebidos.
- **La via lactea**: sobre la misma recta que la via lactea de hoy (`BakeViaLactea`: de (-0,08·ancho, 0,86·alto) a (1,08·ancho, 0,06·alto)), a
  0,125 grados por pixel, con el centro de la galaxia abajo a la izquierda (se pierde en el horizonte). Solo se suma lo que sobresale del velo gris
  del mapa, llevado hacia el azul plata del cielo de la rocola, con una envolvente a lo ancho y apagandose hacia abajo. Es una textura horneada
  una vez, como las nebulosas de XP.
- **Las nebulosas elegidas** (funciones `franja` y `nube` de la pagina): ruido de valor con semilla (fbm), sin imagen. La franja: envolvente a lo ancho de la recta, nubosidad deformada, vetas oscuras por el centro y polvo de estrellas; las nubes de gas: rosa, violeta y azul verdoso con hilos. Para la musica la pagina guarda cada capa dos veces (con sus colores naturales y en gris) y mezcla: natural·(1-k) + gris·color de la cancion·k, a la intensidad `fuerza·(1 - e/2 + e·fuerza de la musica + p·golpe del bajo)`; «media» es p=0,32, e=0,42, k=0,72. En la rocola: dos texturas horneadas una vez (blancas, como `BakeNebulosas`) y el color y el alfa en el vertice, que es como XP ya pintaba las suyas (`DibujaNieblas`).
- **Las lunas especiales** (cuarta version de la pagina; ESPERAN la respuesta del dueno, no programadas): en la funcion `luna(R,p,tipo)`, la de
  sangre es la luna llena por `f = 0,4 + 0,2·g` (g = x·0,6 - y·0,8, mas clara hacia un borde) con el verde por `0,36 + 0,14·g+` y el azul por
  `0,2 + 0,07·g+`; el eclipse parcial oscurece lo que cae dentro de un circulo de 2,6 radios (la sombra de la Tierra) con el borde suave; la
  superluna es un 14 % mayor; la dorada, verde ·0,8 y azul ·0,5. El rojo «en todo lo demas»: se multiplica el cielo por (255, 255-66q, 255-78q)
  y la franja de abajo por (255, 255-30q, 255-38q), un resplandor rojo alrededor de la luna y los colores de las nebulosas un 45 %·q hacia el
  rojo (q = el deslizador, 0,7 propuesto). Fechas reales de los eclipses: tablas de la NASA, https://eclipse.gsfc.nasa.gov/LEdecade/LEdecade2021.html
  y `LEdecade2031.html` (hora TD del maximo, tipo, magnitud y duraciones); conviene embeber la tabla hasta 2040 y no calcular el eclipse.
- La regla 3 del cielo vivo sigue: el cielo no pasa de la luminancia que deja leer la letra; hay que medirlo con la fuerza que elija el dueno.
