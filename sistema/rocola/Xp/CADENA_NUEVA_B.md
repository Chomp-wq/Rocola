# La cadena nueva del billar (B): sus piezas

Parte de la cadena de audio nueva (peticion del dueno del 27-11-2026, plan aprobado el mismo dia: `CADENA_NUEVA.md`, §3 y §8). Aqui: las
piezas de la B (mono, paso alto, curva del billar, bajo virtual), la afinacion de varios puntos y su hojita. Las hizo un agente Opus; el marco
(la medida, la ganancia, la cadena A, el contrato de las piezas) y la salida nueva son de los otros dos. Solo Rocola OS; **sin ganchos**.
NADA de esto se oyo ni se probo en el billar ni en el A4: todo son cuentas con senales sinteticas.

El billar: bocinas repartidas por zonas (dos medios-graves de 6,5" y dos tweeters en el gabinete; tres cajas de 12" con puertos en la nave),
y, segun el dueno, una parte de graves encerrada en el mueble (no se sabe cual ni donde resuena), varias en paralelo en el mismo amplificador, sala
ruidosa. La B trata todo eso con piezas FIJAS: ninguna sigue a la musica.

## 0. Donde esta

| Archivo (RocolaOs/) | Que |
|---|---|
| `RocolaOs.Billar2.cs` | la funcion `billar_nuevo`, sus claves de `rocola_os.txt`, los parametros, la huella, el diseno de fondo y `RocolaOsCadenaB.Arma/Huella` (el contrato del marco) |
| `RocolaOs.Billar2Etapa.cs` | EL TRAMO B: una sola pieza (`IRocolaOsPieza`) con mono -> paso alto (y noche) -> curva -> bajo virtual; el disco continuo |
| `RocolaOs.Billar2Curva.cs` | la curva (objetivo, afinacion, claridad), el paso alto, el diseno del FIR (`RocolaOsBillar2Diseno`) y la afinacion de varios puntos (`RocolaOsBillar2Afinacion`) |
| `RocolaOs.Billar2Bajo.cs` | el bajo virtual por bandas (28-11-2026): las bandas de 1/3 de octava, sus armonicos exactos, los filtros de despues y la vuelta a la tasa entera |
| `RocolaOs.Billar2Fft.cs` | la FFT real en coma flotante doble |
| `RocolaOs.Billar2Bandas.cs` | el ruido rosa por bandas EN MONO para afinar con el celular |
| `RocolaOs.Billar2Hoja.cs` | la hojita «Billar» de Ctrl+F4 |
| `RocolaOs.Billar2Prueba.cs` | la orden `rocola-xp --prueba-billar2 PARTE...` |
| `Pruebas/RocolaOs/billar-nuevo/prueba.sh` | la bateria (las cuentas, guardar y leer, y la hojita con la rocola de verdad fuera de pantalla) |

Las claves (todas con su valor de fabrica; se leen al armar cada cancion: un cambio vale desde la siguiente, que se mide otra vez):

| Clave | Fabrica | Que |
|---|---|---|
| `billar_nuevo` | 0 | la hojita «Billar» siempre a la vista (sin ella sale con `cadena_nueva=1`, la cadena nueva elegida en la hojita «Cadena» del marco). El tramo B NO depende de ella |
| `billar_paso_alto` | 80 | Hz, de 50 a 150: donde las bocinas dejan de sonar (hasta medirlo) |
| `billar_inclinacion` | -0.75 | dB por octava sobre 1 kHz, de 0 a -1.5 (la curva objetivo) |
| `billar_claridad_graves` | 2 | dB que se quitan en 250-400 Hz, de 0 a 4 |
| `billar_claridad_agudos` | 2 | dB que se ponen en 2-4 kHz, de 0 a 3 |
| `billar_afinacion` | 1 | usar lo medido con el celular (si un punto tiene las bandas de la voz) |
| `billar_afina_pond` | C | la app mide en dBA (A) o dBC (C) |
| `billar_afina_1` ... `_8` | (vacio) | lo que marco la app en cada punto: `63;125;250;500;1k;2k;4k;8k` en dB, `x` = sin anotar |
| `billar_bajo_virtual` | **1** | el bajo virtual por bandas (encendido de fabrica: decision del dueno del 28-11-2026, §4) |
| `billar_bajo_virtual_modo` | impares | sus armonicos: `impares` (2.o, 3.o, 4.o y 6.o: la nota que se toco) o `pares` (2.o, 4.o y 6.o: una octava arriba) |
| `billar_bajo_virtual_db` | -10 | su mezcla, de -14 a -6 dB |

## 1. El mono completo: (L + R)/2

`m = (L + s·R)/2` a los dos canales (`s = -1` solo si un canal viene al reves y nadie lo volteo antes; con el marco, los arreglos fijos ya lo
voltearon y aqui `s = +1`). Desde ahi todo el tramo es UN canal (la mitad de trabajo) y L y R salen iguales bit a bit.

**La ley: -6 dB (la media), no -3 dB (entre raiz de 2).** La ganancia de la cancion se mide DESPUES de la cadena (la sonoridad integrada y el
pico real de lo que sale, §1.2): una constante delante del mono se la come la ganancia y no cambia nada de lo que se oye. Lo que cambia con el
material (mono, estereo abierto, todo a un lado) es la SUMA misma, igual con las dos leyes; la ley solo pone el nivel de dentro. Asi que se
elige la que nunca sube un pico: la media no pasa del mayor de los dos canales (|(L+R)/2| <= max(|L|, |R|)), y lo mono pasa bit a bit; la de
-3 dB sube 3 dB lo mono (y su pico real), sin ganar nada. Medido (`mono`): la proporcion pico/eficaz sale igual con las dos (12,01 a 12,31 dB
segun el material) y con -6 dB el pico nunca pasa del de la entrada:

| Material | -6 dB: eficaz / pico | -3 dB: eficaz / pico |
|---|---|---|
| mono (L = R) | 0,0 / 0,0 dB | +3,0 / +3,0 dB |
| estereo sin correlacion | -3,1 / -2,9 | -0,1 / +0,1 |
| mezcla (voz al centro y ancho) | -0,6 / -1,0 | +2,4 / +2,0 |
| todo a un lado | -3,0 / -6,0 | 0,0 / -3,0 |

Un canal al reves sin voltear se cancela entero (-6000 dB en la prueba); volteado, sale la musica entera. Un canal mudo da la mitad (los
arreglos del marco copian el que suena antes).

## 2. El paso alto: Butterworth de 24 dB/oct, en fase lineal

La magnitud de un Butterworth de cuarto orden (-3 dB en `billar_paso_alto`, -24 dB una octava abajo) con FASE CERO: el grave que queda no se
mueve de sitio (un paso alto de fase minima gira el grave y SUBE los picos de lo masterizado aplastado: medido en `GraveMono.cs`, de 1,5 a 2,7
dB), y el tramo no tiene retardo (lee por delante). Es la misma curva del subgrave y del corte de noche de hoy.

**Por que 24 y no 12 dB por octava** (`pasoalto`, con 80 Hz):

| | 12 dB/oct | 18 dB/oct | 24 dB/oct |
|---|---|---|---|
| a 40 Hz (una octava abajo) | -12,3 dB | -18,1 | -24,1 |
| a 120 Hz (1,5 veces) | -0,78 | -0,37 | -0,17 |
| a 160 Hz | -0,26 | -0,07 | -0,02 |
| a un bombo de 50 Hz le quita | 8,8 dB | 11,9 | 14,8 |
| a uno de 60 Hz | 6,3 | 8,1 | 9,8 |
| su eco previo (frente al golpe) | -23,3 dB, desde 14 ms antes | -23,2, 24 ms | -23,4, 29 ms |

Las cajas de 12" tienen puertos: debajo de la sintonia del puerto el cono se queda sin freno y lo que llega solo gasta amplificador (cuatro
bocinas en paralelo) y mueve el cono de mas. Con 24 dB/oct se le quitan 6 dB mas al grave que no se oye (el bombo de 50 Hz), y lo que las
bocinas si dan (120-160 Hz, el bajo electrico) queda entero (-0,17 dB contra -0,78). El eco previo de la fase lineal es el mismo (-23 dB del
golpe) y empieza antes (29 ms), pero es grave de 60-80 Hz, justo donde las bocinas ya caen. Es la misma curva del corte de noche: los dos
caben en una sola.

**El corte de noche, en la misma curva.** Si `noche_corte=` (80 Hz) es MAYOR que el paso alto, el diseno trae otro filtro igual con el paso
alto en el corte de noche, y sale `(1 - m)·dia + m·noche`, con `m` = la mezcla del modo noche (`GraveMono.NocheMezcla`, su bajada de una hora
pareja en dB); con el filtro de fase cero eso es UNA curva cuyo paso alto va del uno al otro. Si no es mayor (80 y 80, lo de fabrica), no hay
nada mas: el paso alto de dia ya corta eso. Nunca dos filtros en serie. `m` se lee una vez por bloque (unos 87 ms) y va en linea recta de un
bloque al otro: con 0 a 1 en 2 s sobre un tono de 95 Hz, el paso mas grande entre dos muestras es 0,92 del del tono (sin escalones).
**El marco NO debe poner su `GraveMono.DeNoche` en la B** (ver §6).

**El diseno** (`RocolaOsBillar2Diseno`): la respuesta de fase cero `M(f) = paso alto · 10^(C/20)` muestreada en `L = 8K` puntos, su
respuesta al impulso recortada a `2K + 1` coeficientes con una ventana de TUKEY (plana en el 70 % del centro), `K = 4` periodos del paso
alto (2 205 a cada lado a 80 Hz y 44,1 kHz: 50 ms). La de Kaiser del subgrave de hoy estrecha la respuesta del grave: con ella el error era de
0,8 a 1,3 dB; con Tukey y 4 periodos, 0,004 dB (medido con numpy antes y en la prueba despues). Se aplica por FFT (solapar y guardar) de
`N = 8192` (la potencia de 2 de `2K + 1024` o mas): bloques de 3 782 cuadros y la primera lectura de 136 ms (con Spotify, que llega a su ritmo
con unos 250 ms de colchon, cabe). Se guarda por parametros y tasa (hasta 8): cancion tras cancion es el mismo; hacerlo cuesta 8 ms (aqui) y
se hace de fondo al arrancar la funcion, al abrir la hojita y al cambiar algo.

Medido (`pasoalto`, con 50, 80 y 120 Hz): contra el Butterworth, 0,003 a 0,005 dB donde esta sobre -20 dB y 0,010 sobre -40; rizo arriba de 2
veces el corte, 0,014 dB; la respuesta al impulso simetrica alrededor del impulso a 1e-16 y la fase a 1e-12 rad: retardo de grupo constante (0
muestras) de 20 Hz a 20 kHz.

## 3. La curva del billar: UNA etapa de tono, en fase lineal

`C(f) = T(f) + A(f) + V(f)`, acotada de -9 a +3 dB, y por el mismo FIR que el paso alto (un solo filtro: un solo leer por delante, el mismo
para las dos). **Por que fase lineal**: va en el mismo filtro que el paso alto (que es de fase lineal por el plan); no gira la fase, asi que no
sube los picos (la ganancia de las canciones que tope el pico real no baja); y es una curva suave, de octavas, cuyo eco previo es corto y
chico. La afinacion por octavas con un celular en varios puntos mide la tendencia del local (bocinas y nave promediadas), no los modos de un
punto, donde la de fase minima tendria ventaja.

- **T, la curva objetivo**: plana hasta 1 kHz y despues `billar_inclinacion` dB por octava (-0,75 de fabrica, en medio de lo que dice el plan:
  -0,5 a -1), con la rodilla suave (un cuarto de octava). Sin afinacion medida es todo lo del local (lo que se supone de unas bocinas planas,
  como la `InclinacionBillar` estimada de hoy).
- **A, la afinacion con el celular** (abajo).
- **V, la claridad de la voz**: una campana de -2 dB en 315 Hz (lo de 250-400, donde la voz se embarra en una nave) y otra de +2 dB en 2,8 kHz
  (2-4 kHz, las consonantes), de 0,4 octavas de sigma: a media altura en 230-430 Hz y 2-3,8 kHz. Moderadas (la investigacion: -2/-3 y
  +1,5/+3), ajustables de 0 a 4 y de 0 a 3.

La de fabrica sin afinacion (con el paso alto): 63 Hz -8,9 · 125 -0,1 · 250 -1,4 · 315 -2,0 · 500 -0,5 · 1k -0,1 · 2k +0,2 · 2,8k +0,9 · 4k
-0,6 · 8k -2,2 · 16k -3,0 dB. Medido (`curva`): la curva sola contra lo pedido, 0,009 dB de 20 Hz a 20 kHz, simetrica; paso alto y curva en un
solo filtro, 0,036 dB donde esta sobre -20 dB; con todo al extremo, de -7,3 a +3,0 (los topes).

### La afinacion de varios puntos (`RocolaOsBillar2Afinacion`)

La de Ctrl+F3 (`AfinarLocal.cs`) tenia un punto (el dueno pidio el 27-10-2026 «lo mas simple posible»). Aqui, de 1 a 8: con uno basta.

1. La rocola, callada, toca ruido rosa por octavas (63 Hz a 8 kHz), 8 s cada una con 1,5 s de silencio, a -20 dB eficaces, **EN MONO**: la B
   toca lo mismo por todas las bocinas, y en el grave dos bocinas repartidas se suman o se restan segun donde este uno; eso es lo que hay que
   medir (el de Ctrl+F3 le da a cada canal su ruido, lo justo para la cadena estereo de hoy).
2. En cada punto, el dueno anota lo que marca la app (dBA o dBC: se le devuelve lo que la ponderacion le quita a cada banda, IEC 61672).
3. De cada punto vale su **FORMA**: cada banda menos la media de la zona de la voz (250 Hz a 2 kHz) del mismo punto; un punto sin esas cuatro
   no vale. Asi un punto pegado a una bocina (que marca todo 10 dB mas) pesa igual que uno lejano.
4. La forma del local por banda: la media de los puntos que la tienen; con 5 o mas, sin el mas alto ni el mas bajo (un punto junto al woofer
   no manda en 63 Hz). Y su dispersion (cuanto cambia de un punto a otro).
5. La correccion: `-fuerza · forma`, con la fuerza al 70 % con un punto (como la de hoy: un celular no es un microfono de medida) y al 80 % con
   tres o mas (lo de en medio, en linea recta); 1 dB de zona muerta; baja hasta 6 dB y sube hasta 3 (8 kHz hasta 2, 63 Hz nunca); y **nunca
   se sube un hueco**: una banda 3 dB o mas por debajo de su vecina mas baja, o (con 3 puntos o mas) que cambia mas de 4 dB de un punto a otro
   (un modo o una cancelacion: subirla solo gasta amplificador).
6. Entre bandas, media curva de coseno en octavas; debajo de 63 Hz, lo de 63; de 8 a 16 kHz se va a la mitad (el microfono de un celular lee de
   menos arriba).

Medido (`afinacion`): ocho puntos iguales dan la forma de uno sin dispersion; un punto con todo +10 dB no cambia la forma; seis puntos con uno
de 63 Hz +15 dB: se quita (queda en +0,00); un hueco de 7 dB en 1 kHz no sube; una banda que cambia 5 dB entre puntos no sube; los topes (-6,
+3, +2 y 0 en 63 Hz); un punto sin 250 Hz no vale; un local plano medido en dBA sale plano; el texto de `rocola_os.txt` va y vuelve.

## 4. El bajo virtual por bandas (ENCENDIDO de fabrica en la B, 28-11-2026)

Las bocinas no dan lo de debajo del paso alto; el oido reconstruye un bajo que no suena si oye sus armonicos. Decision del dueno del 28-11-2026
(«la cadena nueva es la unica [...] el bajo virtual por bandas encendido en la B»; sustituye «decide la prueba ciega»). Lo rehizo un agente Opus
el 28-11-2026 a partir de la revision de ese dia (scratchpad `mejoras-audio/revision/`, `s3_bajo.py`, `s3c_impares.py`); las cuentas previas
de este diseno, en el scratchpad `bajo-bandas/` (`sim.py`, `s1.py` a `s5.py`).

**Por que se rehizo.** El de antes era `|x|` de TODO el grave junto. Con dos notas a la vez (el bajo en 41,2 Hz y el bombo en 55) `|x|` de la
suma sacaba lo mas fuerte en 96 Hz = 41 + 55: una nota que no esta (la intermodulacion con 7 dB mas energia que los armonicos). Y `|x|` solo da
armonicos PARES (2f, 4f, 6f): con ellos el oido arma una nota una octava arriba, no la que se toco.

**Como es ahora** (`RocolaOs.Billar2Bajo.cs`; todo dentro del tramo, sin ganchos):

1. **La fuente**, la de antes: lo que el paso alto quita (`1 - |paso alto|`), sin lo de debajo de 25 Hz (Butterworth de 2.o orden).
2. **Las bandas de 1/3 de octava**, con orillas en las nominales (IEC 61260) hasta el paso alto: con 80 Hz, siete bandas (<25, 25-31,5,
   31,5-40, 40-50, 50-63, 63-80 y >80 Hz; la de abajo y la de arriba abiertas); con 150 Hz, diez. Orillas de coseno de +-0,15 octavas, como
   resta de dos subidas: los pesos suman 1 exacto (0 de error medido de 5 Hz a 2 kHz) y las bandas suman la fuente.
3. **La senal analitica de cada banda** `z = x + j·H(x)` sale de la MISMA FFT del bloque del tramo: cada banda es un FIR complejo de fase cero
   (la parte real par, la de Hilbert impar) de +-Kb coeficientes (2 101 a 80 Hz: 48 ms), dentro de lo que el tramo ya lee por delante, asi que
   el solapar y guardar le vale igual que al paso alto. Se calcula a **1/8 de la tasa** (5 513 Hz; una FFT compleja de 1 024 por banda y
   bloque): basta, porque lo que sale es grave.
4. **Los armonicos exactos**: con `u = z/|z|` (la fase de la banda) y `A = |z|`, el armonico n es `A·Re(u^n) = A·cos(n·fase)`: el polinomio de
   Chebyshev de grado n de la banda normalizada por su envolvente (`Re(z^3)/|z|^2` es el 3.o; Oo, Gan y Hawksford, JAES 2011). Con una nota
   es EXACTAMENTE su armonico, nada mas: sin continua, sin envolvente (la «continua» de `|x|` subia y bajaba con el grave), sin la serie
   infinita de `|x|` (sin aliasing). Dos modos (`billar_bajo_virtual_modo=`):
   - **impares (de fabrica)**: 2.o, 3.o, 4.o y 6.o con pesos 1, 0,6, -0,2 y 3/35 (la serie de `|x|` de una nota mas el 3.o de la revision).
     Con 2f, 3f y 4f seguidos el oido arma la FUNDAMENTAL: la nota que se toco.
   - **pares**: 2.o, 4.o y 6.o con las alturas de `|x|` (1, -0,2, 3/35): lo mismo que `|x|` de cada banda con una nota, sin su continua, sin
     lo de arriba del 6.o (que el paso bajo de despues quita casi entero) y sin aliasing. Suena una octava arriba, como el de antes. Se eligio
     asi y no `|x|` literal por banda porque `|x|` necesita la tasa entera (7 FFT inversas de 8 192 mas por bloque) y lleva la envolvente; con
     una nota, la intermodulacion y el espectro son los de `|x|` por banda (comprobado en numpy: `s3.py`, «absx» contra «pares», 0,3 dB).
5. **Homogeneo de grado 1**: con `a·z`, `u` no cambia y `A` pasa a `a·A`; lo demas es lineal y fijo. Si la cancion sube 20 dB, los armonicos
   suben exactamente 20 dB: **no mueve el nivel** (ni ataques, ni caidas, ni nada que siga a la musica).
6. **Despues, a la tasa baja**: la suma de las bandas por el paso alto Butterworth de 4.o orden en el corte (lo que caeria donde las bocinas no
   suenan) y el paso bajo de 2.o en 4 veces el corte (320 Hz), los de antes pero a 5,5 kHz.
7. **De vuelta a la tasa entera sin costo**: lo de la tasa baja con ceros entre muestra y muestra, por un paso bajo de fase cero de +-96
   coeficientes (Kaiser beta 9; plano hasta 1,4 kHz, -41 dB en 3,9 kHz, -166 en 5,5), con la mezcla, se SUMA AL ESPECTRO DEL BLOQUE antes de
   su FFT inversa (la misma del paso alto y la curva): ya no hay la otra inversa del de antes ni nada por muestra a 44,1 kHz.
8. **La mezcla** (`billar_bajo_virtual_db=`, **-10 de fabrica, de -14 a -6**): donde queda el 2.o armonico de una nota de la fuente frente a
   esa nota (antes de los filtros de despues). Medido con una nota de 45 Hz a 0 dBFS: 2.o -11,0 dB, 3.o -16,0, 4.o -23,9, 6.o -32,7; en
   pares el 3.o y el 5.o a -196 dB.
9. **La medida de la cancion lo cuenta**: el tramo que arma el marco para medir (`r.Midiendo`) es el mismo con el bajo virtual, y la huella
   lleva `;bv2;MODO;DB` (la `;bv;` del de antes ya no vale): la ganancia fija se mide con el.

**El disco continuo, igual de exacto que el resto del tramo.** La tasa baja va en una REJILLA FIJA de la pista: los cuadros `t` con
`(t + Fase)` multiplo de 8; la siguiente del mismo disco hereda la Fase corrida por el largo de la anterior (pegadas, es la misma rejilla), el
estado de los filtros de despues y lo ultimo entregado a la tasa baja (lo que el paso bajo de vuelta necesita de antes del bloque). Lo de
despues del bloque sale de una vista adelantada que no toca el estado. Medido: modo exacto 3,7e-9 (-150 dB del eficaz; con el de antes 1,9e-9)
y, con el empalme, el escalon del cambio 0,0007 del eficaz y, pasados 200 ms, igual que una sola pista (3,7e-9). En el empalme, lo que le falto
a la ultima de la anterior se descuenta de la senal analitica de cada banda en rampa de 25 ms (como el resto del tramo).

**Lo que se mide** (`bajo` en la prueba; NativeAOT y JIT iguales):

| Dos notas a -6 dBFS cada una | el de antes (`|x|` de todo) | impares | pares |
|---|---|---|---|
| mi1 41 Hz (bajo) + bombo 55 | +7,0 dB | -12,9 | -14,8 |
| fa1 + sib1 (tuba) | +6,1 | -16,0 | -18,3 |
| sol1 49 + bombo 60 | +5,7 | -4,1 | -6,0 |
| la1 55 + do2 65 | +4,7 | -5,9 | -7,4 |
| mi1 + si1 (quinta) | +5,8 | -22,0 | -23,6 |
| la1 + re2 (cuarta) | +0,6 | -22,6 | -25,8 |
| re1 37 + la1 55 (bombo) | +7,8 | -16,2 | -18,8 |
| fa#1 + si1 | +5,2 | -10,9 | -14,5 |
| **promedio** | **+5,4** | **-13,8** | **-16,2** |

(la energia de la intermodulacion, hasta el orden 8 de cada nota, frente a la de los armonicos de las dos). Lo que sale con mi1 + bombo de 55:
el de antes, lo mas fuerte es 96,2 Hz (la nota inventada) a -10,7 dB y los armonicos de verdad a -19,5 y -21,7; impares, 82,1 y 110,4 Hz (los
2.os) a -13,7 y -14,0, 123,1 y 165,5 (los 3.os) a -18,0 y -19,0, y la de 96,2 Hz baja a -26,3 dB.

**Lo que no se puede con las bandas**: dos notas en la MISMA banda (sol1 con un bombo de 60 Hz, la1 con do2: 3 a 4 semitonos) se mezclan igual
(-4 a -7 dB). Y la separacion de las bandas la limita lo que el tramo lee por delante (+-48 ms): con filtros ideales (infinitos) la revision
llegaba a -42 dB con mi1 + bombo; con 100 ms por delante (otra FFT de 16 384 y la primera lectura de 272 ms, demasiado para Spotify) seria unos
-23 de promedio (`s3.py`). Mas largos tambien dan mas eco previo: un FIR de fase lineal de una banda estrecha suena un poco antes del golpe.
Medido con un bombo de 55 Hz: lo que el bajo virtual suma antes del golpe es -19,7 dB de su energia (-20 dB de su pico a 5-20 ms antes, -25 a
30 ms, nada desde 55 ms); se eligio la ventana de las bandas (Tukey 0,5) por eso: con 0,3 separaba 1,5 dB mejor pero con 4 dB mas de eco
previo (`s5.py`). Como el bajo virtual va 10 dB debajo del grave, ese eco previo queda unos -30 dB frente al golpe, menos que el del propio paso
alto (-23 dB desde 29 ms antes).

**Sin aliasing**: con una nota (35, 45 y 70 Hz, periodos justos) lo mas alto fuera de sus armonicos queda de -147 a -152 dB del 2.o armonico; con
dos (40,4 + 56,5 Hz, bins multiplos de 12), lo mas alto fuera de sus combinaciones a -150 dB.

## 5. La hojita «Billar» de Ctrl+F4

Sale con la cadena nueva elegida (`cadena_nueva=1`, la hojita «Cadena» del marco) o con `billar_nuevo=1`; si no, no sale y las pestanas de
siempre no se mueven (las pruebas de las demas hojas cuentan pestanas y apuntan a su sitio). Con ella son seis o siete; va pegada a la
derecha delante de «Archivos» (en 818,54 de la pantalla de 1024x768, con o sin la «Cadena» del marco).

- **AFINAR CON EL CELULAR**: los botones 1 a 8 eligen el punto (verde = vale; ambar = le faltan bandas de la voz), «Tocar las 8 bandas (de
  grave a agudo, en mono)» con la que suena en grande, una barra por banda (lo que marca la app, 40 a 120 dB, o «sin anotar»), «Tu app dice:
  dBA / dBC», «Borrar este punto», «Traer la de Ctrl+F3» (la de un punto de la cadena de hoy, al punto elegido) y cuantos puntos valen.
- **LA CURVA DEL BILLAR**: el dibujo (la `CurvaEqView` de Ctrl+F3: lo que hace la B -paso alto y curva-, la curva del dueno de la memoria del
  billar y la suma), lo que la afinacion corrige banda por banda y por que una no sube, y los mandos: paso alto (de 5 en 5 Hz), agudos por
  octava (de 0,25 en 0,25), las dos campanas de la claridad (de 0,5 en 0,5 dB), «Usar la afinacion del celular», «Bajo virtual por bandas» (encendido), su mezcla (de -14 a -6 dB) y sus armonicos («Impares (nota)» /
  «Pares (octava)»; en (757, 602) y (893, 602) de la pantalla de 1024x768).

Cada cambio se guarda al momento en `rocola_os.txt` y vale desde la siguiente cancion (la que se vuelve a medir: cambia la huella). El ruido por
bandas suena por su propia salida (`CreaWaveOut`, como la prueba de bocinas de XP) con la rocola callada: **con la salida nueva (siempre abierta
en `hw:`) eso choca**: el agente de la salida tiene que darle un camino (ver §6).

## 6. Como se arma el tramo B (el contrato del marco, CADENA_NUEVA.md §8.1)

- En el `[ModuleInitializer]` de `RocolaOs.Billar2.cs`: `RocolaOsCadenaB.Arma = RocolaOsBillar2ArmaB` y `RocolaOsCadenaB.Huella =
  RocolaOsBillar2.Huella`.
- `Arma(receta, entrada)`: lee los ajustes (una foto de `rocola_os.txt`: nada del estado de XP), busca el diseno (hecho de fondo casi siempre;
  si no, lo hace: 8 ms aqui la primera vez despues de un cambio) y devuelve UNA pieza, `RocolaOsBillar2Tramo`, anotada con `r.Anota`. No
  voltea nada (los arreglos del marco ya voltearon el canal invertido). Con `r.Midiendo`: de dia (sin la mezcla de noche) y sin leer nada de XP;
  sonando: con el corte de noche (`NocheCorteHz()`) y la mezcla (`GraveMono.NocheMezcla`). Si algo lanza, el marco pone una pieza de paso.
- `Huella()`: el paso alto, la curva (objetivo, claridad y la correccion de la afinacion ya calculada) y el bajo virtual; SIN la noche. Si
  cambia, lo medido con la B ya no vale. Una lectura del celular que no cambia la curva (un hueco que no sube, un tope) no la cambia.
- **El disco continuo** (`Sigue(IRocolaOsPieza anterior)`, como pide el contrato). EL MODO EXACTO: si `Sigue` se llama ANTES de que acabe la
  pista de antes (al preparar el relevo), la de antes, al acabar su origen, lee los primeros K cuadros (50 ms) del origen de la siguiente (en el
  hilo del sonido), sale con ellos y se los pasa a la siguiente, que empieza por ellos: lo que sale es cuadro a cuadro lo de las dos pistas
  pegadas en una sola (0 de diferencia; 3,7e-9 con el bajo virtual por bandas, §4). Si `Sigue` llega tarde (la de antes ya acabo): EL EMPALME, como el grave
  en mono de hoy: sin escalon en el cambio (el salto de la muestra -1 a la 0 es el de la musica), pero la cola de la de antes (sus ultimos 50
  ms) salio como si despues viniera silencio: el paso alto deja pasar ahi la mitad del grave que quita (+4,9 dB sobre el eficaz de lo que sale
  con un bajo muy cargado) y lo de arriba de 1 kHz cambia -14 dB del eficaz alrededor del cambio: un posible chasquido. Por eso EL MARCO DEBE
  LLAMAR A `Sigue` AL PREPARAR EL RELEVO, no al empezar la siguiente. El modo exacto no se hace si la siguiente lleva cebado (`Cebado`, para
  etapas de delante que lean por delante: no hay en la B), ya empezo o es de otro diseno; `ExactoAlFinal = false` lo apaga (si algo mas leyera
  el origen de la siguiente antes de que suene).
- **Lo que el marco tiene que hacer distinto en la B**: (1) NO poner su `GraveMono.DeNoche` (el corte de 80 Hz de noche) despues de la ganancia:
  ya va dentro del paso alto, en la misma curva (dos en serie es lo que el plan prohibe); los graves de noche de 120 Hz (`SalaLocal`) y el
  `FactorNoche` si son suyos; (2) llamar a `Sigue` al preparar el relevo (arriba). (3) El agente de la salida nueva: un camino para el ruido por
  bandas (o la hojita lo dice: «No se pudo abrir la salida de sonido»).

## 7. Las pruebas (`Pruebas/RocolaOs/billar-nuevo/prueba.sh`)

`bash prueba.sh PROGRAMA [partes]` (JIT: la carpeta con `rocola-xp.dll`; NativeAOT: `aot:CARPETA`); con otros agentes trabajando, con el candado
de lo pesado (`flock -o /root/rocola-trabajo/fase11/pesado.lock`). Resultado el 27-11-2026, rama del agente (sobre `2832875`, el contrato del
marco): **86 de 86 en NativeAOT** y en JIT. `dotnet build`: 0 errores, los 13 avisos de siempre; `dotnet publish` NativeAOT: 0 avisos IL/AOT;
`ganchos.py`: TODO BIEN (no hay ganchos nuevos). La hoja con la rocola de verdad se repitio 6 veces: bien con el candado; una vez, sin el y con
la maquina a carga 10-15 (otros tres agentes), la pantalla se quedo parada mas de 30 s antes de cambiar de pestana (no se volvio a ver).
Con el bajo virtual por bandas (28-11-2026, rama del agente sobre `6fa11f4`, juntada la principal): **109 de 109 en NativeAOT** (todas las
partes, con la hoja) y 98 de 98 las cuentas en JIT; `dotnet publish` NativeAOT con los 13 avisos de siempre y ninguno IL/AOT; `ganchos.py`
TODO BIEN (sin ganchos nuevos).

| Parte | Que | Resultado |
|---|---|---|
| fft | la FFT real contra la DFT directa e ida y vuelta | 6,6e-12 / 6,7e-16 |
| mono | lo mono igual, el canal al reves, el mudo, las dos leyes | ver §1 |
| pasoalto | respuesta, fase lineal, 24 dB/oct, el orden y el eco previo | ver §2 |
| curva | la curva sola, con el paso alto, los topes | 0,009 / 0,036 dB |
| noche | una sola curva con la mezcla en 0, 0,5 y 1 (0,036, 0,032, 0,015 dB), la rampa sin escalones | ver §2 |
| bajo | de fabrica encendido (impares, -10); las bandas suman la fuente (0,09 dB); una nota: sus armonicos en los dos modos, homogeneo (20,0000 dB; muestra a muestra 1,4e-7), sin continua, sin aliasing (-147 a -152 dB; con dos notas -150); la intermodulacion con ocho pares de bajo y bombo o tuba contra el de antes; lo que sale; el eco previo de un bombo | ver §4 |
| constante | ruido rosa con escalones de +-10 dB cada 2 s, en bloques de 10 ms contra la misma sin escalones: mono, paso alto, curva, todo, con el bajo virtual (impares y pares) y con la noche a 0,7 | 0,000000 dB (tope 0,05); el control, un compresor de juguete: 5,0 dB (la prueba si ve la dinamica) |
| disco | dos pistas seguidas contra una sola: modo exacto y empalme, con y sin el bajo virtual | ver §6 |
| afinacion | formas, recorte, huecos, dispersion, topes, dBA, el texto | ver §3 |
| guarda | `rocola_os.txt` con `ROCOLA_OS=billar_nuevo`: guardar (tambien el modo y la mezcla del bajo), lo que no vale (la mezcla en -4, un modo que no existe), volver a leer, los parametros, la huella (cambia con el modo) | 8 de 8 |
| cpu | ms de procesador por segundo de musica (NativeAOT, aqui, la mejor de 3; con otros agentes en la maquina, de una vuelta a otra cambia hasta 1 ms) | de dia 1,9-2,4; en la bajada de la noche 3,4-3,8; con el bajo virtual por bandas 3,4-5,0 (el de antes, medido igual en las mismas vueltas: 3,0-4,0); todo 4,4-5,4 (antes 3,9-4,9): 0,2 a 0,5 % de un nucleo. El diseno con el bajo, 17-33 ms una vez (de fondo; antes 7-12) |
| hoja | la rocola fuera de pantalla: Ctrl+F4, la pestana, una lectura, dBA, el paso alto, tocar las bandas, «Pares» del bajo virtual; desde el 28-11-2026 sale siempre con ROCOLA_OS (la cadena nueva es la unica) | 11 de 11 |

## Retoques del 1-12-2026 (M2 y M4: la afinación y el bajo virtual de noche)

**M2. La ponderación A y C de la afinación con el celular es la efectiva para ESTE ruido** (`RocolaOsBillar2Afinacion.Ponderacion`,
`RocolaOs.Billar2Curva.cs`). La tabla de antes tenía la curva en el CENTRO de cada banda, pero el celular pondera un ruido rosa de UNA octava (el
de `PruebaBanda.Generador`: el rosa de Paul Kellet por dos paso-banda RBJ de una octava en serie) y, como la curva A es muy empinada en el
grave, lo que de verdad le quita a la banda es menos. Valores nuevos (dB, 63 Hz a 8 kHz): A −24,1 · −15,1 · −8,2 · −3,1 · −0,1 · +1,1 · +0,9 ·
−1,0 (antes −26,2 · −16,1 · −8,6 · −3,2 · 0 · +1,2 · +1,0 · −1,1: con dBA el 63 Hz del local salía 2,1 dB de más y el 125 Hz, 1 dB); C −0,9 ·
−0,2 · 0 · 0 · 0 · −0,2 · −0,9 · −2,9. `--prueba-billar2 afinacion` los RECALCULA (la respuesta del generador al cuadrado por |paso-banda|⁴,
integrada cada 0,5 Hz con las curvas A y C de IEC 61672) y exige ±0,15 dB (la peor diferencia: 0,04 dB).

**M4. De noche, el bajo virtual baja lo mismo que los graves** (`RocolaOsBillar2Tramo`, `RocolaOs.Billar2Etapa.cs`). El modo noche quita graves
(`SalaLocal.GravesNocheDb`: 8 dB de fábrica de noche y 12 de madrugada, con su rampa de una hora) con un estante de 120 Hz que casi no toca los
armónicos del bajo virtual (100 a 320 Hz): de noche seguía casi entero. Ahora lo que el bajo virtual suma en cada bloque (~86 ms) se multiplica por
10^(−G/20), con G leído UNA vez por bloque; el estado del bajo virtual y lo que entrega a sus filtros siguen siendo los sin bajar (solo se escala lo
que se suma al espectro del bloque). Solo en la cadena que SUENA: el tramo recibe `gravesNoche` (un `Func<double>`) y la armada para MEDIR le pasa
`null`, así la medida de la canción es la de día y no cambia con la noche puesta. Con G = 0 sale bit a bit lo de antes. Con la rampa de una hora el
escalón entre bloques es de 0,0002 dB. Prueba: `--prueba-billar2 bajonoche` (6): G = 0 idéntico bit a bit, sin bajo virtual no cambia nada, con
8 dB lo que suma el bajo queda 8,00 dB más bajo y lo demás igual (6,8e−8 del pico), y lo que sale para medir es idéntico con 8 dB puestos mientras la
que suena sí cambia.

## 8. Lo no probado

- NADA se oyo. Nada en el billar ni en el A4: ni el paso alto en sus bocinas (80 Hz es un supuesto hasta medir donde dejan de sonar), ni la
  curva objetivo, ni la claridad, ni el bajo virtual por bandas (encendido de fabrica: el dueno lo cambia de oido en la hojita; si suena a
  «mas grave» de verdad, si -10 dB es la mezcla justa, y si impares le gana a pares con musica real, nadie lo ha oido). Sus medidas son con
  tonos y un bombo sinteticos.
- La afinacion de varios puntos no se ha hecho con un celular de verdad; el ruido por bandas en mono no se ha oido; con la salida nueva no tiene
  por donde sonar todavia.
- El costo en el A4 o el A10 (aqui, 0,2-0,5 % de un nucleo; el A4 es mas lento por ciclo).
- Juntado con el marco: la B armada por `RocolaOsCadenaNueva` de verdad (este agente solo tenia el contrato, `2832875`), el relevo llamando a
  `Sigue` a tiempo, y que el marco quite su corte de noche en la B.
- Con Spotify (llega a su ritmo: la primera lectura de 136 ms cabe en su colchon de unos 250 ms; no medido con Soloist).

## 9. Corregir las bocinas con el celular (encargo D de sistema-49, 4-12-2026)

Decisión del dueño del 3-12-2026 («La opción 2 sí me gusta»): corregir las bocinas con una grabación del celular. **Una curva FIJA** que entra en la
curva del billar como un término más (`C = T + A + V + D`; D = la corrección del celular) y sustituye a la afinación de 8 bandas (A) cuando está
guardada y encendida: mismo FIR de fase lineal, mismo tope (−9 a +3 dB) y misma caché de diseños (la huella lleva `;cel` + 8 hex). Nada mueve el volumen
a media canción, ni IA, ni toca la cadena A. Sin corrección guardada (o apagada) la B sale **bit a bit** igual que antes (`--prueba-bocinas-celular`
parte `billar` y la escena `bits` de la batería).

### Qué toca la rocola (`RocolaOs.BocinasCelularSenal.cs`, 31,4 s, 44,1 kHz, mono por los dos canales, pico 0,18 = −14,9 dBFS)
1,5 s de silencio; la **marca** (dos barridos lineales de 1,5 a 5 kHz de 0,3 s, a 1,5 y 2,1 s); la **escalera** (tres pitidos de 1 kHz a −18, −9 y 0 dB);
el **barrido de subida** (seno exponencial de Farina, 40 Hz a 16 kHz en 10 s) y el **de bajada**; 3 s de silencio (cola de la nave). 10 s por barrido
porque la energía crece con la duración (35 a 40 dB sobre el ruido de un bar); dos barridos (subida y bajada) porque se promedian y, sobre todo, se
comparan: una ganancia que cambia con el tiempo da dos respuestas distintas, y un local no. El pico no recorta nada y la energía es la de la música.

### Qué mide (`RocolaOs.BocinasCelularMide.cs`)
ffmpeg lee cualquier formato (WAV, M4A, MP3, OGG, FLAC, 3GP, AMR…, `file:` por delante) a mono de 44,1 kHz. La **marca** se encuentra por correlación
(FFT por bloques); el resto se coloca respecto a ella (no importa cuándo se puso a grabar). Deconvolución de Farina (división espectral regularizada)
de cada barrido: la respuesta lineal queda antes que los armónicos (caen fuera de la ventana de −3 a +350 ms alrededor del pico). Potencia por **41
nodos a 1/6 de octava, de 100 Hz a 10,16 kHz**; se promedian la subida y la bajada; la parte media (500 Hz a 2 kHz) queda en 0.
Cada problema se avisa en palabras sencillas, con lo que hay que hacer: **ganancia automática** (la escalera no queda a 9 dB entre pitidos, el segundo
barrido de la marca sale a otro nivel o la subida y la bajada difieren más de `DiferenciaMaxDb`); **quitaruido** (el silencio del principio y del final llega
como ceros exactos o muy por debajo del resto); **saturada** (muestras en el techo); **cortada** (dura menos que la señal, falta la bajada);
**sin marca** (no se encuentran los dos pitidos); **ruido** (poca señal sobre el ruido en la banda); **muy corta**. Una grabación con un problema
grave NO sirve (y dice cuál); con uno leve sirve y avisa.

### La curva (`RocolaOs.BocinasCelularCurva.cs`)
Solo entre 100 Hz y 10 kHz (con media curva de coseno de 3 nodos en las orillas: 0 en los dos nodos de cada extremo); la voz (500 Hz a 2 kHz) queda
en 0. Respuesta de cada lugar menos la curva objetivo (con la inclinación del dueño), promediada entre lugares. **Corta** con zona muerta de 1 dB al 70 %
(80 % con tres lugares o más), hasta 8 dB; **sube** poco: zona muerta de 2 dB al 50 %, hasta 2,5 dB, y NUNCA un hueco estrecho (más de 3 dB bajo sus
vecinos en 1/6 de octava: una cancelación no se arregla subiendo); donde los lugares no se parecen (desviación de más de 4 dB) corta a la mitad y no sube;
con poca señal sobre el ruido (8 a 16 dB) la corrección se desvanece a 0. **T no entra dos veces.** Las reglas se deciden sobre e = R − T (R: cómo suena el local, T: lo que la rocola quiere, la inclinación del dueño; las dos con la parte
media en 0), así una caída que coincide con T no se toma por algo que falta. Pero la curva del billar YA suma T (`C = T + D + V`): si D fuera x(e) se oiría
R + T + x(e) ≈ 2T. Lo que se GUARDA es **D = x(e) − w·T** (w, el taper de las orillas): dentro de la banda R + T + D = R + x(e) ≈ T; fuera, R + T como sin corrección;
y si el dueño cambia la inclinación después de guardar, D ≈ −R y lo que se oye sigue la T nueva. Los topes de −8 y +2,5 dB son de x(e) (lo que la corrección mueve frente a
lo que la rocola quiere, y lo que la hoja enseña como «corrección»); D guardada puede pasar de +2,5 donde T baja (se acepta hasta ±15 dB) y el tope total de la curva
(`CurvaMaxDb`) sigue mandando. Lo que queda contra T es exactamente e + x(e): lo que la zona muerta, el 70–80 % y el «subir poco» dejan sin corregir (por eso el ±1,5 dB
solo vale donde el local se apartaba 1,6 dB o menos; más allá, que quede algo es el diseño). La hoja dibuja también «quedará» (R + x(e)) junto a «lo que quiere la rocola» (T).
Se guarda como `bocinas_celular_curva=FECHA|LUGARES|41 números` en
`rocola_os.txt` y `bocinas_celular_usar` (encendida de fábrica); lo que no vale (40 números, 90 dB, fecha rara) no se acepta.

### La hoja (Ctrl+F3 → Billar → «Corregir las bocinas con el celular…», `RocolaOs.BocinasCelularHoja.cs`)
1 **Tocar el barrido** (instrucciones: RecForge II, WAV, 48 kHz, fuente sin procesar, 2 o 3 lugares; se puede parar; dice cuánto va). 2 **Leer las
grabaciones** de la memoria USB (solo se lee; hilo de fondo a nice 19; dice por cada grabación si sirve o qué le pasó). 3 **Lo que se midió**: la
gráfica (cada lugar, el promedio, lo que se busca y la corrección) y cuánto baja y sube. 4 **Decidir de oído**: «Escuchar con la corrección» /
«sin ella» (cambio en una rampa de 0,3 s, sin escalones, como el mezclador de la noche; no se guarda; se apaga a los 10 min o al salir), «Quedarme con
la corrección», el interruptor «Usar la corrección de las bocinas» y «Quitar la corrección guardada». Con la ventana cerrada ni el barrido ni la
comparación siguen. Todo queda en la bitácora (`[bocinas_celular]`).

### Pruebas
`rocola-xp --prueba-bocinas-celular` (partes `senal decon suaviza curva billar grabaciones fallos escucha guarda`) y `Pruebas/RocolaOs/bocinas-celular/prueba.sh`
(`orden guarda hoja bits`). Con un local inventado (modos de 140 y 260 Hz, un hueco estrecho a 2,5 kHz, un déficit ancho a 4,2 kHz, un hueco por lugar,
cola de sala, ruido de bar) y un micrófono de celular inventado (sin grave, +2 dB sobre 6 kHz): la respuesta que sale está a 0,03 dB de la verdadera sin
ruido y a 0,06 a 0,10 dB con ruido de bar y en WAV, M4A, MP3, OGG, FLAC y 3GP; la corrección de tres lugares es igual a la que da la respuesta verdadera.
**Lo que NO se sabe sin el bar:** cómo mide el Poco X8 Pro Max (su micrófono y su respuesta por debajo de 100 Hz y encima de 10 kHz), si RecForge II
trae de verdad la fuente sin procesar, la sala real (sus modos cambian con la gente y la temperatura), el SU-1 puesto y si la rocola suena mejor de oído.

## Tecnicas de procesamiento avanzadas (la 55, encargo TEA; apagadas de fabrica)

El apartado «Tecnicas de procesamiento avanzadas» (Ctrl+F3 -> Billar) y sus tres primeras: la 3 (mono sin cancelaciones), la 23 (el zumbido a fondo) y la 25
(el tono parejo con la medida nueva). Como se agrega una tecnica: el comentario de `RocolaOs/RocolaOs.Tecnicas.cs`. Las tres, apagadas: bit a bit como antes.
- 3, `tecnica_mono_bandas` (`RocolaOs.TecnicasMono.cs`, en `RocolaOs.Billar2Etapa.cs`): en la FFT del bloque, antes del paso alto, la curva y el bajo virtual, el centro (L+R)/2 se
  sube por bandas de 1/3 de octava (125 Hz a 16 kHz) lo que L+R anula (g² = (Pm+Ps)/(2 Pm) con rodilla de 0,6 dB, tope de +3 dB, cambio maximo de 0,8 dB por bloque); entra en la
  huella de la B («;mb1»). Grado 1 (no depende del nivel); una cancion mono sale igual bit a bit.
- 23, `tecnica_zumbido_mas` (`RocolaOs.TecnicasZumbido.cs`): el zumbido YA se quitaba siempre (4 muescas); con la tecnica, 6 (hasta el 6.o armonico). No entra en la huella.
- 25, `tecnica_tono_parejo_nuevo` (`RocolaOs.TecnicasTono.cs`): el tono (8 bandas de EqCentros) se mide junto a la medida y va a `rocola_tono_nuevo.txt`; el objetivo es el promedio de
  la biblioteca (30 canciones o mas); las 8 campanas de `tono_parejo`, tambien en la B, despues de la B y antes del ecualizador del dueno.
- Pruebas: `--prueba-tecnicas-a` (registro, mono, zumbido, tono, cpu); la prueba de oido: `--escucha-tecnicas-a` (RocolaOs.TecnicasEscucha.cs).

## Tecnicas 1, 4 y 5 del billar (la 55, encargo TEB; apagadas de fabrica)

Las tres que de verdad mueven el nivel o el tono DURANTE la cancion (decision expresa del dueno del 9-12-2026, solo con el modo billar). Van en el apartado de TEA, cada una con
su interruptor (`RocolaOs.TecnicasB.cs` las declara). En la cadena B, DESPUES del ecualizador del dueno y ANTES de la ganancia fija de la cancion, en este orden: 4, 5, 1
(`RocolaOsTecnicasB.Pon`, llamado desde `RocolaOsArmaNueva`). No cambian lo que se mide (la medida B, su huella y la ganancia salen de antes): encenderlas no obliga a medir de nuevo. Apagadas
ni se arman (bit a bit como antes). Leen a mono ((L+R)/2) y trabajan en trozos de posicion fija (el resultado no depende de como se lea); sin retardo; disco continuo: siguen con el estado de la anterior.
- 1, `tecnica_radio` + `tecnica_radio_grado` (0 suave, 1 media, 2 radio; `RocolaOs.TecnicasRadio.cs`): control lento del nivel contra T (sube lo bajito hasta 3/6/10 dB y baja lo fuerte hasta
  2/3/4 dB, constantes de 3 s para subir y 1,5 s para bajar; no sube cuando la musica cae ni en silencios), compresor de 3 bandas (LR4 en 250 Hz y 3 kHz; solo comprime lo que pasa de su
  promedio lento de 4 s) y recorte suave (tanh) en el techo C - 0,3 dBTP, todo en el dominio final (la pieza conoce la ganancia fija y su tope).
- 4, `tecnica_eq_reactivo` (`RocolaOs.TecnicasReactivo.cs`): campanas en 3,2 kHz (Q 1) y 7 kHz (Q 1,5) que bajan 0 a 6 dB cuando la razon de su zona con el cuerpo (800 Hz) pasa de su
  promedio lento (5 s) por un umbral (4,5 y 8 dB), pendiente 0,6; entra en 6 ms, sale en 100 ms; medio dB o menos de media con musica de verdad.
- 5, `tecnica_curva_volumen` (`RocolaOs.TecnicasVolumen.cs`): curvas ISO 226 con dos estantes (220 Hz y 7 kHz, ajustados por minimos cuadrados) que reponen lo que el oido pierde al bajar el volumen
  (referencia: volumen 0 y nivel -24 = nada; 75 fonios), con rampa de 6 dB/s; de noche el estante de graves se escala por (1 - lo que la noche ya quito); acotado por la holgura de la cancion.
- Pruebas: `--prueba-tecnicas-b` (registro, volumen, reactivo, radio, cpu); la prueba de oido: `--escucha-tecnicas-b` (RocolaOs.TecnicasBEscucha.cs).
