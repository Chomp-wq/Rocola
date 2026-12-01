# El cielo de noche: nebulosas y luna nuevas (maqueta)

Peticiones del dueno del 1-12-2026: que vuelvan las nebulosas, pero mas naturales para un cielo de noche, y una luna mas realista.
**Estado: presentacion publicada, espera su eleccion. Nada programado en la rocola.**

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
- **Las nubes de gas** (B y C): se dibujan con ruido (rosa, violeta y azul verdoso), sin imagen.
- La regla 3 del cielo vivo sigue: el cielo no pasa de la luminancia que deja leer la letra; hay que medirlo con la fuerza que elija el dueno.
