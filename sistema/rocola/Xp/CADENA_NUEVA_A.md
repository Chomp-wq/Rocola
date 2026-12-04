# La cadena de sonido nueva: el marco, la medida nueva y la cadena normal (A)

Parte de la cadena nueva aprobada por el dueno el 27-11-2026 (`CADENA_NUEVA.md` §1, §2, §5 y §8; las piezas de la B, `CADENA_NUEVA_B.md`).
Solo Rocola OS (`rocola-xp` con `ROCOLA_OS`); sin el, o con la cadena nueva sin elegir, la de hoy tal cual, bit a bit. Nada oido ni probado en
el A4: lo de abajo son cuentas con senales inventadas y la rocola de verdad fuera de pantalla con la tarjeta de prueba con reloj.

**28-11-2026 (fase 1 de «La cadena vieja borrada», CADENA_NUEVA.md): la cadena nueva va SIEMPRE con ROCOLA_OS=1 (`cadena_nueva` se ignora; la
hoja Cadena ya no elige) y la cadena de XP se borra en la fase 2. Lo de abajo sobre elegirla, «la de hoy» y «apagada de fabrica» es de antes.**

## Que es y como se elige

- **`cadena_nueva`** (funcion de Rocola OS, APAGADA de fabrica): cual suena. Se elige en **Ctrl+F4 -> Cadena** («La de hoy» / «La nueva») y
  vale **desde la siguiente cancion**, sin reiniciar: la clave se lee en vivo al armar cada cancion (con `ROCOLA_OS` de lista, lo que diga la
  lista). Con el modo billar GUARDADO (`local_auto=1`, `LocalAutoAGuardar`) la nueva es la **B**; si no, la **A**. Sus claves, desde la
  siguiente cancion: `nivel_lufs=` (T, -18, de -30 a -6), `techo_dbtp=` (C, -1, de -20 a 0), `agudos_mp3=` (0) y `tono_parejo=` (0).
- **`medida_nueva`** (ENCENDIDA de fabrica: solo mide, y SOLO si la cadena nueva suena o alguien la pide con `RocolaOsMedidaTrabajo.Pedida`,
  p. ej. la comparacion ciega): la tabla, la medida al entrar a la cola y el repaso de fondo.
- **La hoja Cadena** (Ctrl+F4, entre Spotify y Archivos): cual suena; lo que suena ahora (cadena, ganancia fija y de donde salio, lo medido,
  los arreglos, como se abrio); el nivel y el techo de uno en uno; los dos opcionales; como va la medida y la DISPERSION de la sonoridad de las
  de Spotify medidas (si es menor de 1 LU, Soloist ya las entrega normalizadas). Las pruebas de la pantalla (Tab desde la primera pestana) llevan
  un Tab mas: `Pruebas/RocolaOs/pantalla/prueba.sh` y `Pruebas/Qemu/pantalla.py`.

## Los ganchos (g460-g467, `RocolaOs/GANCHOS.tsv`)

| | | |
|---|---|---|
| g460 | `Codigo/Form1.Sonido.cs` `ArmaCadena` | con la nueva, la cadena de la cancion la arma `RocolaOsCadenaNueva` (el arranque de siempre y el relevo sin pausa); si algo falla al armarla, el respaldo minimo (a6, abajo), nunca la de XP; null y la de XP sin la nueva |
| g461 | `Codigo/Form1.SinPausa.cs` `SigueA` | el disco continuo entre dos cadenas nuevas lo hace el marco (cada pieza con la de su tipo y orden, al PREPARAR el relevo); entre una nueva y una de XP nada se hereda |
| g462 | `Codigo/Form1.Sonido.cs` `OpenAudio` | con la nueva, un MP3 se abre en coma flotante y sin huecos (lo de abajo), con saltar los silencios de XP por fuera |
| g463 | `Codigo/SinSilencios.cs` `SiguienteConElInterruptor` | la preparada que se retira sin empezar: la que suena ya no lee su principio (el disco continuo exacto del billar) |
| g464 | `Codigo/Form1.SinPausa.cs` `ConvierteSalida` | (a5, 28-11-2026) con una cadena nueva y la salida de hoy, la conversion de frecuencia va sin el limitador de pico real de XP detras (con la salida nueva XP ya no convierte: g441, g445) |
| g465 | `Codigo/Form1.Sonido.cs` `AFrecuenciaDeLaTarjeta` | (a5) una cadena nueva convertida sin limitador no deja cebado (con XP siempre hay limitador: lo de XP) |
| g466 | `Codigo/Form1.Sonido.cs` `PublicaNoche` | (a8) el reloj de la pantalla publica tambien el volumen de la noche (`RocolaOsNocheAhora`) para el hilo del sonido |
| g467 | `Codigo/Form1.Sonido.cs` `SpectralTap.PreparaCorteGrupo` | (a7) el DSEE de `agudos_mp3` recrea desde el corte FIJO medido de la cancion; los de XP no tienen corte fijo: lo de XP |

`ganchos.py`: TODO BIEN (112 archivos con la base 8c8cba0).

## Todo el MP3 (`RocolaOs.CadenaNuevaMp3.cs`)

- **libmpg123 en coma flotante** (`MPG123_ENC_FLOAT_32` y `FORCE_FLOAT`, modo «alimentar» con los cuadros del lector de XP: el mismo indice y
  los mismos saltos); se prueba una vez con el MP3 de medir de `RellenoMp3` que de verdad da coma flotante; si no (o `ROCOLA_SIN_MPG123=1`),
  **NLayer en coma flotante** (`MotorNLayer`). Ni recorte ni redondeo: un master aplastado llega con sus picos de +3,1 a +3,6 dBFS (737 a 3925
  muestras sobre 0 dBFS en 30 s que hoy salen al tope de 16 bits). Desde la memoria del calentador como XP (`CancionEnMemoria`), y con el lector
  ligero de XP. El primer cuadro, si es una cabecera (Xing, Info o VBRI), no se le da al descompresor.
- **Sin huecos con las tres marcas**, en MPEG-1, 2 y 2.5: la etiqueta **LAME** (Xing/Info con su CRC), el **iTunSMPB** de iTunes (un COMM de la
  ID3v2.2/2.3/2.4) y la cabecera **VBRI** de Fraunhofer (dice el retraso, no el relleno: se quita el principio y el final queda como viene). El
  retraso del descompresor se MIDE con este mismo camino (529 muestras con libmpg123 y con NLayer). Se recorta con la `FuenteSinRelleno` de XP,
  asi que saltar los silencios largos, el fundido y la duracion siguen como hoy. Solo si cuadra con el archivo (dos cuadros de margen).
- **R1** (relleno de huecos, con `agudos_mp3`): el `RocolaOsRellenoHuecos` de hoy envuelve al descompresor y ya suma en coma flotante.

## La medida nueva (`RocolaOs.MedidaNueva.cs`, `RocolaOs.Medida.cs`, `RocolaOs.MedidaTabla.cs`)

- **Que**: la cancion ENTERA decodificada en coma flotante y pasada por la cadena (la A, o la B con sus piezas, `Midiendo`) a GANANCIA 1 y sin el
  ecualizador del dueno: sonoridad integrada **BS.1770-4** con sus puertas (LUFS; los coeficientes K de `MedidorBs1770`), **pico real** con
  sobremuestreo 8x desde el 28-11-2026 (antes 4x; «El MP3 al maximo», abajo) (FIR de fase lineal, Kaiser beta 6, 20 coeficientes por fase, plano hasta 17,6 kHz, en vectores; un trozo que no puede pasar
  del pico ya medido no se calcula), **LRA** (EBU 3342), pico de muestra, el **espectro en 30 tercios** (para estimar lo que hace el EQ del
  dueno y el tono parejo) y, de lo que sale del decodificador, los **arreglos fijos**: canal mudo (30 dB o mas bajo que la cancion), canal
  invertido (correlacion del grave bajo 150 Hz de -0,6 o menos, con grave), continua (desde -50 dBFS) y el zumbido que midio el repaso de XP (T6).
  Si pide un arreglo, otra pasada con el arreglo puesto: lo guardado es lo que sale tal como va a sonar. Y (28-11-2026) los **picos de las
  sondas del EQ del dueno** (por cada una de sus diez bandas, el pico de muestra de lo que esa banda le suma a la musica al subirla, por dB: a1)
  y el **corte de agudos** de la cancion (en cada FFT con musica el acantilado como lo busca el DSEE de XP; el de la cancion, el percentil 90: a7).
- **La tabla** `rocola_medida_nueva.txt` (datos de rocola-xp; nunca las de XP): cabecera `ROCOLA-MEDIDA-NUEVA v1` y un renglon por cancion y
  cadena con el sello del archivo (largo, creada, escrita, como `rocola_fuentes.txt`), algoritmo, huella de la B, segundos, LUFS, dBTP, pico,
  LRA, arreglos, zumbido, los tercios, la hora y (desde el 28-11-2026) los picos de las sondas del EQ y el corte (21 campos, solo la ruta y
  numeros; un renglon de antes, de 19, se lee sin ellos) y despues el mapa de silencios, el zumbido propio y lo util (24 campos: «Lo que la
  medida nueva hereda del repaso de XP», abajo). Se anaden renglones; al leerla se compacta si sobra un tercio.
- **Quien mide**: (1) LA COLA: cada segundo el latido mira lo que suena y la cola; una tuya sin medida valida se mide YA en el hilo
  `medida_nueva-cola` (por debajo de lo normal de XP: debajo de la musica y la pantalla), por delante del repaso; (2) EL REPASO DE FONDO, hilo
  `medida_nueva-fondo` a nice 19, la biblioteca entera de la mas pedida a la menos (`songCounts`, y a igualdad la mas reciente), 50 ms entre una
  y otra; (3) EN VIVO, lo que no se pudo medir antes (Spotify, o una que entro sin tiempo), si suena entera (97 % y 30 s o mas, desde el
  principio); si pide un arreglo se guardan solo los arreglos (algoritmo 0) y se vuelve a medir con ellos.
- **Cuanto cuesta** (aqui, maquina compartida): 90-220 veces el tiempo real en JIT y unas 150 en NativeAOT (unos 1,6 s una cancion de 4 min);
  decodificar en coma flotante, 1,2 ms por segundo de musica. Las diez sondas del 28-11-2026 le suman un 25 % mas o menos (JIT, con la maquina
  cargada: 60-77 veces el tiempo real frente a 66-96 del programa de antes, en la misma vuelta). Desde el 28-11-2026, con la ficha y lo demas, 89-106 veces en NativeAOT: «La medida de
  fondo lo mas rapida posible», abajo.

## La ganancia (`RocolaOs.CadenaNuevaGanancia.cs`)

`g = min(T - L', C - TP')`, fija toda la cancion; L' y TP' = lo medido mas lo que le hara lo que va despues sin medirse: el **EQ del dueno**
de esa memoria (L': su curva sobre el espectro de tercios con la ponderacion K, y sin espectro el tipico de la biblioteca; TP': lo que sube de
verdad su pico, con los picos de sus sondas: abajo, a1), el **tono parejo** (lo maximo de su curva) y medio dB de pico con **agudos_mp3**. Las
que no caben **quedan mas bajas** (no hay limitador). Entre -40 y +20 dB. Si el dueno mueve el EQ mientras suena, esa cancion no pasa el techo
(el tope, a1).
- **Discos**: la racha de XP (`RachaDeDisco`) con sus reglas (2 pistas medidas o mas, la mitad del disco y la propia; no en recopilatorios de
  mas de 5 dB, contando solo las de 30 s o mas): L del disco = media de energia por lo que dura cada una; TP = el mayor. El MODO lo decide la
  primera pista de la racha y las demas lo siguen (b10); la que entra SIN PAUSA detras de la anterior del mismo disco lleva su misma ganancia
  mientras quepa en su techo (a3).
- **Sin medir a tiempo**: estimacion CONSERVADORA de las tablas viejas de XP: su integrada (LKFS) y su pico + 3 dB; sin integrada, su K-RMS y
  +3 dBTP; sin nada, -8 LUFS y +3 dBTP.
- **Spotify** (`spotify:track:`): la medida de la cadena nueva (en vivo, la vez que sono entera) o, la primera vez, **FIJA ESTIMADA**: la mediana
  de las de Spotify medidas por la cadena nueva (L' y TP' + 1,5 dB) con 5 o mas; si no, las de `rocola_spotify_niveles.txt` de XP (LKFS y su
  pico de muestra + 2 dB); sin nada, -8 LUFS y +1 dBTP. El **nivelado en vivo de 30 s** (`spotify_nivela`) NO se aplica en la nueva (su medida
  para las tablas de XP sigue). La **sustitucion invisible**: la medida de la version de Spotify o, sin ella, la de tu MP3.
- Nada mas mueve el nivel: ni limitador, ni preganancias, ni E3, ni el parejo del billar, ni el «al limite». Ctrl+F3 no la toca (la cadena nueva
  no tiene `LevelTap`; `curTap` es null).

## La cadena A y el marco (`RocolaOs.CadenaNueva.cs`, `RocolaOs.CadenaNuevaPiezas.cs`, el contrato en `RocolaOs.CadenaNuevaPieza.cs`)

`OpenAudio` (g462) -> **la entrada** (el pulso de las estrellas, `ReportAudioBlock`, y lo crudo si se mide en vivo) -> **el zumbido**
(`QuitaZumbido` de XP si se midio) -> **los arreglos fijos** (continua, invertido, mudo) -> [`agudos_mp3`: el **DSEE** de hoy (`SpectralTap`,
cantidad de fabrica: la banda recreada entera; su corte sigue a la cancion como hoy) y R1 en el descompresor] -> [`tono_parejo`: **8 campanas
de una octava cuyas ganancias se RESUELVEN para dar exactamente la curva pedida en el centro de cada banda** (sin el solape mal contado de hoy),
de la huella de XP frente a su objetivo, a la mitad y de +-3 dB, nada sobre el corte de la cancion] -> **graves al centro bajo 120 Hz** (el
lado pierde su grave con un FIR de fase lineal por FFT que lee por delante; sin S3, estrecho ni la vuelta dinamica de `GraveMono`; un estereo
con los dos canales iguales sale bit a bit) -> [la medida en vivo] -> **el EQ del dueno** (sus 10 bandas, memoria normal; en vivo con su rampa y
«Sin ecualizador»; SIN preganancia) -> **LA GANANCIA x el factor del modo noche** (el reloj: `FactorNoche`, alisado 20 ms) -> **el corte del grave
de noche** (`GraveMono.DeNoche`, solo la A) y **los graves de noche** (`SalaLocal` con todo lo demas apagado) -> **el fundido de XP** (el
`fundido=` del dueno y la entrada de 5 ms) -> la salida de siempre (o la nueva del otro agente, que se engancha despues). Retardo 0.

**La B** (el marco): lo mismo hasta los arreglos -> `RocolaOsCadenaB.Arma` (el tramo del billar: mono, paso alto con el corte de noche dentro,
curva, bajo virtual; mientras no este, de paso) -> el EQ del dueno con la memoria del billar -> la ganancia (medida DESPUES del tramo) -> los
graves de noche y el factor (su corte de 80 Hz NO: va dentro de su paso alto) -> el fundido -> la salida. El disco continuo: g461 llama a `Sigue`
al preparar el relevo (lo que la B usa para su modo exacto).

Lo de XP que se conserva a proposito: saltar los silencios largos y el fundido (son del dueno, no de la senal). Lo que NO se aplica: el balance
del local, «Escuchar sin mejoras», el aprendizaje de las tablas de XP mientras suena la nueva (las mide el repaso de XP como siempre).

## Pruebas (`Pruebas/RocolaOs/cadena-nueva/prueba.sh`; la orden `--prueba-cadena-nueva`, `RocolaOs.CadenaNuevaPrueba.cs`)

Con senales inventadas (`senales.py`), MP3 de LAME hechos con ffmpeg, iTunSMPB y VBRI armados con `marcas.py`, y la rocola fuera de pantalla
con la tarjeta con reloj; lo que sono se mide con el **ebur128 de ffmpeg** (otra implementacion de BS.1770) y `analiza.py`.

| parte | resultado |
|---|---|
| decodifica | coma flotante: +3,1/+3,4 dBFS sin recortar (hoy 737/3928 muestras al tope); sin pasar de 0 dBFS, solo el redondeo de 16 bits (-82 dB) |
| sinhuecos | LAME CBR (Info) y VBR (Xing), MPEG-2 y 2.5, iTunSMPB (MPEG-1 y 2): desfase 0 y el largo exacto; VBRI: desfase 0 y el final con el relleno menos 529 |
| medidor | seno de 997 Hz a -20 dBFS: -20,00 LUFS; seno en fs/4 a 45 grados: pico real -6,01 (debe -6,02), de muestra -9,03; 11 kHz a -1 dBFS: -0,99; ruido rosa a 44,1 y 48 kHz: igual que `MedidorBs1770` de XP (0,000 LU) y el mismo LRA |
| mide | lo que sale, medidor contra ffmpeg: a 0,05 LU y 0,05 dB de pico real |
| ganancia | fuerte (-9,1 LUFS) y media (-16,5) salen a -18,00; la de mucho rango no cabe y queda a -24,05 LUFS con -1,00 dBTP; ninguna pasa el techo |
| constante | ruido rosa con escalones de +-10 dB: la nueva 0,000 dB de vaiven por bloque de 10 ms; el limitador de hoy, 6,3 dB |
| disco | dos pistas de un disco continuo: sin hueco (el largo exacto), identico fuera de la union, en la union solo el empalme del grave del lado (-33 dB del nivel) |
| arreglos | invertido (sale con correlacion del grave 0,99), mudo (copiado: los dos canales iguales), continua (+0,0215/-0,0106 detectada, sale 0,0000) |
| costo | la cadena nueva 2,97-3,03 ms por segundo de musica en NativeAOT frente a 5,1-6,4 de lo de hoy que se arma sin la rocola (que es menos que la de hoy entera: le faltan el realce, el EQ automatico y la medida de XP); con decodificar, 4,2 frente a 6,5-7,8 |
| escena (A) | la rocola de verdad: las cuatro medidas por el repaso antes de sonar, abiertas en coma flotante y sin huecos, las dos del disco con su ganancia unica; el disco y la fuerte a -18,0 LUFS (ffmpeg) sin pasar -1 dBTP; el ruido de los escalones con 0,002 dB de vaiven a la salida de 16 bits (0,000 entre escalones); la hoja Cadena |
| billar (B) | la misma con el modo billar guardado y las piezas del billar (juntadas): las cuatro medidas con la B y la huella de sus piezas; el disco y la fuerte a -18,0 LUFS despues del tramo (ffmpeg), pico real de -4,8 a -6,1 dBTP; el MISMO trozo de ruido a 0, +10 y -10 dB sale con la misma ganancia en cada escalon (medianas a 0,025 dB; cada bloque de 10 ms varia hasta 4 dB por lo que la curva le hace a su tono) |
| hoy | la misma con la de hoy: ni tabla ni cadena A; el ruido de los escalones con 2,5 dB de vaiven |
| sinros | sin `ROCOLA_OS`: ni tabla ni bitacora |
| spotify | con el Soloist falso: la 1.a vez por la A con la ganancia fija estimada (25 medidas de XP) y SIN el nivelado en vivo (0,02 dB de salto); medida en vivo al sonar entera; la 2.a, con su medida y sin moverse |

Tambien: NLayer en coma flotante (`ROCOLA_SIN_MPG123=1`): decodifica y sin huecos igual. NativeAOT publicado sin avisos nuevos; `dotnet build`
con los 13 avisos de siempre. La prueba entera: **70 de 70 en NativeAOT** (`aot.log`, 27-11-2026). Lo de antes con la nueva APAGADA: `andamio`
101 de 101 (JIT), `pantalla` 59 bien y los 2 «NO» de siempre de esta maquina (sin el BusyBox de QEMU ni la referencia con trazas; el teclado,
con el Tab de mas), `billar-nuevo` 86 de 86 (NativeAOT; la hoja con el candado de lo pesado, y su comprobacion de la pestana de (818,54) ya con
la Cadena del marco). Con otros agentes trabajando conviene correr las escenas con el candado (`flock -o /root/rocola-trabajo/fase11/pesado.lock`).

## Arreglos del 28-11-2026 (la revision de la cadena nueva)

Un revisor encontro siete fallos (sus cuentas, en numpy, sobre copias de los disenos). Cada uno con su prueba en `prueba.sh` (partes nuevas
`eqdueno eqvivo convierte dsee noche relevo respaldo opciones`). Sin `ROCOLA_OS` o sin la cadena nueva, nada cambia: los ganchos nuevos (g464-g467)
devuelven lo de XP.

- **a1. El EQ del dueno ya no baja de mas a las dinamicas** (`RocolaOs.CadenaNuevaPicos.cs`). Antes TP' = TP + lo maximo que sube la curva: con
  +6 dB en 63 Hz se suponian 6 dB de pico en un bolero al que de verdad le suben 0,15 (y la ganancia quedaba 5,3 dB mas baja) y en un master
  aplastado; y lo maximo tampoco era una cota (con +6 en 63 y 125, la curva sube 7,2 y el pico de la aplastada 8,3). Ahora la MEDIDA guarda, por
  cada banda del EQ, el pico de lo que esa banda le suma a la musica al subirla (su SONDA: el limite de (H - 1)/(G - 1), la mas ancha) y TP' = TP
  + lo menor de tres cotas: la de las sondas (desigualdad del triangulo: TP + suma (G_b - 1) P_b), la de la respuesta al impulso de la curva
  (suma |h|, rigurosa) y lo maximo de la curva con 1,5 dB de margen (para las curvas anchas, donde las otras dos se pasan). Sin la medida
  (Spotify la 1.a vez, sin medir, medida de antes) los picos de sondas TIPICOS de la biblioteca (la mediana, relativa al pico real) y sin nada,
  la de la respuesta al impulso; la sonoridad sin espectro, con el espectro tipico (la mediana de los tercios) o el de un ruido rosa, nunca lo
  maximo. Si el dueno mueve el EQ mientras suena, la pieza del EQ vuelve a estimar con lo de esa cancion (con lo mas de lo que va y lo pedido
  mientras la rampa del EQ corre, y otra vez al asentarse) y, si pasaria el techo, la ganancia baja (`TopeLin`, rampa de 20 ms; nunca sube de su
  ganancia fija). Prueba `eqdueno` (las dos de la revision, siete curvas): en las 14 lo estimado no se queda corto y nada pasa -1 dBTP; el
  bolero con +6 en 63 Hz sale a -1,52 dBTP y -23,2 LUFS (antes -6,85 y -28,5), con +6 en 63 y 125 a -1,97 (antes -7,88); sin espectro, +6 en
  63 Hz sube la sonoridad 0,45 LU (antes 6). Lo unico peor que antes: una curva ancha (todo +6) se supone 1,5 dB mas alta que su maximo (el bolero
  sale a -5,2 dBTP en vez de -3,7; la aplastada sube de verdad 0,2 dB mas que el maximo). Prueba `eqvivo` (el bolero, +12 dB en 2, 4 y 8 kHz a
  media cancion): con el tope la segunda mitad queda en -4,7 dBTP (sin el, +8,5) y la primera igual.
- **a3. El disco continuo con la misma ganancia** (`RocolaOsGananciaNueva`): la que entra SIN PAUSA detras de la anterior del mismo disco (el
  relevo con `SiguienteDelDisco`) lleva la ganancia que lleva la que suena (la del disco si la racha va por disco; si no, la de la pista
  anterior), bajada solo si no cabe en su techo; la regla de los recopilatorios (mas de 5 dB) no parte un disco continuo. Escena `relevo` (la
  rocola de verdad con la tarjeta con reloj): un recopilatorio de dos pistas seguidas de 32 s con 7 dB entre ellas (empieza cancion por cancion:
  la primera a -18,0 LUFS): la segunda entra sin pausa con la ganancia de la primera (-8,9 y -8,9 dB) y suena a -25,7 LUFS, lo que le toca en
  el disco; con el programa de antes, -8,9 y -1,3 dB: un escalon de 7,6 dB en la union.
- **a5. Sin el limitador de XP al convertir de frecuencia con la salida de hoy** (g464 en `ConvierteSalida`, g465 en `AFrecuenciaDeLaTarjeta`):
  con una cadena nueva, el convertidor solo (sin limitador, sin cebado), y en el disco continuo el convertidor sigue al de la anterior. Con la
  salida nueva XP ya no convierte (g441, g445; sus lineas no se tocan): esto queda para la salida de hoy, el respaldo de emergencia. Prueba
  `convierte`: un seno a -0,45 dBFS sale a -0,45 (con una de XP, su limitador lo deja en -1,12). Escena `opciones` (`frecuencia_salida=48000`):
  las cuatro convertidas a 48 kHz sin el limitador (vivo.txt `convertidas_sin_limitador=4`).
- **a6. El respaldo que respeta el nivel** (`RocolaOsArmaMinima`): si la nueva falla al armarse (o la fuente no es de dos canales), ya no suena la
  de XP (de 4 a 9 dB mas fuerte que -18 LUFS): la NUEVA MINIMA, leer -> el pulso -> la ganancia fija (lo medido sin lo de despues, Spotify la
  1.a vez o las tablas viejas; si ni eso, la de -8 LUFS y +3 dBTP) con la noche -> el fundido de XP, cada paso con su red; el fallo va a
  `rocola_error.txt` y la bitacora dice «RESPALDO MINIMO»; vivo.txt cuenta `respaldos=`. Es el UNICO respaldo (decision del dueno del
  28-11-2026: en Rocola OS la cadena nueva es la unica). Escena `respaldo` con `ROCOLA_CN_FALLA=armar` (falla a proposito al armar cada una): las
  cuatro por el respaldo, el disco y la fuerte a -18,0 LUFS (ffmpeg) sin pasar -1 dBTP; antes habrian sonado por la de XP, a su nivel de hoy
  (la escena `hoy`, lo mismo con la de XP: el disco a -15,0 LUFS y la fuerte a -10,5).
- **a7. El DSEE de `agudos_mp3`, fuera del alcance de XP y con su corte fijo**: va en la armada (no en `CadenaCancion.Sbr`, que XP enciende y
  apaga: `ApplyNormNow`, «Escuchar sin mejoras»); su corte es el de la cancion (el de la medida nueva; sin el, el de su ficha de XP; sin nadie
  que lo midiera, o completa, sin DSEE) y no el que sigue a la musica ventana a ventana (g467). Prueba `dsee` (ruido con agudos hasta 16 kHz la
  mitad y apagado hasta 11 kHz la otra): la medida da 16 100 Hz; con el corte fijo, en la parte apagada no se recrea nada entre 11,5 y 15,5 kHz
  (-122 dB, lo de la entrada) y siguiendo a la musica se recreaba a -28 dB de lo de 4-8 kHz; donde hay agudos, lo mismo (-11,6 y -11,6).
  Escena `opciones` (`agudos_mp3=1`): la fuerte de LAME 128 con el corte fijo medido de 16 700 Hz, las del disco con 18 800, el ruido completo sin
  DSEE; vivo.txt `dsee=1 dsee_corte=16700 dsee_xp=0` (XP no lo ve).
- **a8. La noche sin `FactorNoche` en el hilo del sonido**: el reloj de la pantalla la publica en cada vuelta (`PublicaNoche`, g466) y la cadena
  al armarse; la pieza de la ganancia solo lee ese `volatile`. La rampa de una hora es la de XP, publicada tal cual. Prueba `noche`: lo publicado
  (1 y 0,5) es lo que aplica; escena `opciones` de noche desde el arranque (80 %): vivo.txt `noche=0.6903` y el disco y la fuerte a -21,2 LUFS
  (-18 - 3,22). (El fallo era una carrera entre hilos, no un nivel distinto: con el programa de antes la escena suena igual.)
- **b10. El modo de la racha lo decide su primera pista**: la carpeta y el modo (por disco o cancion por cancion) de la racha que va; las
  siguientes de la misma carpeta, detras de una de ella, lo siguen (antes, con la 2 pedida cuando ya sonaba la 1, la 1 iba por pista y la 2 por
  disco). Escena `relevo`: la 1 de un disco pedida sola (cancion por cancion) y la 3 pedida mientras suena la 1: la 3 va por su medida, -18,0
  LUFS como la 1; con el programa de antes, por la del disco (-20,2 LUFS).

Baterias (28-11-2026, NativeAOT publicado sin avisos IL/AOT; `dotnet build` con los 13 avisos de siempre; `ganchos.py` TODO BIEN): `cadena-nueva`
**94 de 94** (las 70 de antes con la tabla de 21 campos y las 24 nuevas), `billar-nuevo` **86 de 86**, `andamio` **101 de 101**. Las escenas
nuevas con el programa de ANTES (el mismo guion): `relevo` 4 MAL de 5 (el escalon de 7,6 dB y la 3 por la del disco) y `opciones` 3 MAL de 5
(lo que cuenta vivo.txt: sin convertir sin limitador, sin la noche publicada, el DSEE visible para XP); las partes de cuentas nuevas no existian.
La medida con las sondas cuesta un 25 % mas (88 veces el tiempo real en NativeAOT con la maquina cargada).

## El MP3 al maximo (28-11-2026: P1, P2, P4, P5, P10 y P11 de la medida; decision (1) del dueno)

Todo va DENTRO de la medida nueva (la misma pasada: sin otro repaso) y, al sonar, en piezas FIJAS por cancion: nada mueve el nivel en tiempo
real. Archivos: `RocolaOs.MedidaMp3.cs` (cabeceras, CRC, revision de cada cuadro, analisis de lo que sale, la tapa, la etiqueta LAME/VBRI/TXXX y
la clave del contenido), `RocolaOs.MedidaFicha.cs` (la ficha y su tabla), `RocolaOs.MedidaArreglos.cs` (des-enfasis, mono, paso alto, la ojeada,
la estimacion por etiqueta, lo que la fase 2 del borrado necesita), `RocolaOs.MedidaPreEco.cs` (el medidor de pre-eco, copiado de XP para no
depender de la cadena vieja), `RocolaOs.MedidaFichaHoja.cs` (la hojita «Biblioteca» de Ctrl+F4) y la orden `--prueba-medida-mp3`
(`RocolaOs.MedidaMp3Prueba.cs`). El lector de huecos de R1 (`RocolaOs.HuecosMp3.cs`, `HuecosTablas.cs`) aprende MPEG-2 y 2.5 (factores de escala
LSF, 9 tasas) y a decir POR QUE un cuadro es imposible (big_values, tabla, bloque, factores, Huffman, exceso, deposito); R1 no cambia (lo nuevo
solo con `ConLsf`).

- **P1, los cuadros rotos**. Se miran tres cosas: el CRC de la cabecera de cada cuadro que lo trae (CRC-16 0x8005), el CRC de la musica de la
  etiqueta LAME (CRC-16/ARC de todo el audio) y la lectura de cada cuadro por el lector de R1 (lo imposible: tablas, big_values, deposito...),
  ademas de basura entre cuadros y cambios de version o tasa; y en LO QUE SALE del descompresor, un detector por granulo de doble umbral
  (sobre 4 veces lo normal de la cancion -el percentil 98 de los picos por granulo- y sobre -12 dBFS, o 4 veces sus vecinos y 2 veces lo normal),
  y los granulos mudos en medio de la musica. Cada roto se vuelve un TRAMO (con un cuadro de mas por el deposito y el solape de la sintesis), que
  no cuenta para la sonoridad ni el pico (la segunda pasada la mide ya tapada) y al sonar lo TAPA una pieza fija (`RocolaOsTapa`) en lo que sale
  del descompresor: repite el audio de justo antes con fundidos de 5 ms (lo que dura el tramo), o si no hay antes, a cero en 3 ms; una descarga
  CORTADA (la etiqueta LAME o el tamano dicen mas musica de la que hay) acaba con un fundido de 50 ms. Topes: mas de 400 tramos o mas del 3 % de
  la cancion no se tapa (seria otra cancion) y queda en la ficha como danada. Ficha: `tramos`, `malos`, `crc_con/crc_mal`, `crc_musica`, `cortada`.
- **P2, la ficha de calidad** (`rocola_ficha.txt`, cabecera `ROCOLA-FICHA v1`, un renglon de ~200 bytes por ARCHIVO -la A y la B la
  comparten-, con su sello y su clave): codificador y ajuste (LAME, Xing, FhG/VBRI, iTunes, Lavf, «sin bloques cortos» como shine), kbps
  medios, VBR, tasa, version de MPEG, modos de estereo (con M/S e intensidad), el corte REAL de agudos (del espectro medio, sin lo roto) y si
  PARPADEA (la ultima linea con algo de cada granulo, del propio MP3), los huecos (de lo que sale y del MP3), el «falso 320» (224 kbps o mas con el
  corte bajo 17,5 kHz o mas del 2 % de huecos), el pre-eco, lo roto, la bandera de enfasis, el lado (dB del lado frente al centro), lo de bajo
  20 Hz, si le faltan las marcas de sin huecos, el PLR, los arreglos de XP y lo que la cadena le hace (des-enfasis, mono, paso alto, la tapa).
  `Defecto` y `Puntos` (0 = suena bien) los usan la sustitucion invisible (`RocolaOsFichas.SuenaPeor`: danada, cortada o falsa suena peor, ademas
  de las reglas del 20-11-2026) y la regla de las dos copias (otro agente). La hojita «Biblioteca» de Ctrl+F4 (con la cadena nueva) da el
  resumen (cuantas con ficha, danadas, cortadas, falsas, con enfasis, mono, retumbe) y **«las mas pedidas que peor suenan»** (veces x defecto).
- **P4, el des-enfasis**: con la bandera 50/15 us de la cabecera, un filtro de primer orden FIJO ajustado por busqueda a la curva analogica
  en cada tasa (a 0,04 dB hasta 10 kHz en 44,1 kHz, 0,03 en 48 kHz, 0,25 en 32 kHz; la bilineal se iba 1,5 dB), en la A y en la B, y medido
  DESPUES (lo guardado es lo que suena). CCITT J.17 se apunta y no se toca.
- **P5, el mono**: lado a -30 dB o menos del centro (sin lo roto) -> (L+R)/2 en los dos, fijo, solo en la A (la B ya es mono).
- **P11, el paso alto de 20 Hz**: con la energia bajo 20 Hz a -25 dB o mas del centro, un Butterworth de cuarto orden fijo a 20 Hz en la A
  (-24 dB en 10 Hz, -3 en 20, -0,17 en 30); **el pico real a 8x** (antes 4x: con senos cerca de Nyquist 4x se leia hasta 0,43 dB bajo; 8x, 0,000;
  con musica cuesta casi lo mismo, el trozo que no puede pasar del pico ya medido no se calcula; `ROCOLA_TP_SOBRE=4` solo para medir); y **la
  clave del contenido**: un hash de 64 bits de TODO el audio (sin ID3v2, ID3v1, APEv2 ni la etiqueta LAME): si el archivo se mueve o se le
  cambian las etiquetas o la portada, la ficha y sus medidas A y B pasan a la ruta nueva SIN medir (`RocolaOsFichas.Reubica`; la bitacora dice
  «el mismo contenido que ...»).
- **P10, lo nunca medido**: en `RocolaOsEstimaVieja` (cambio minimo, `RocolaOs.CadenaNuevaGanancia.cs`), despues de la integrada de XP y antes
  del K-RMS, el **ReplayGain 2** de un TXXX (L = -18 - ganancia, TP = pico + 1,5 dB) y, sin K-RMS, el de la **etiqueta LAME** (L = -18 - su RG
  de radio, TP = su pico + 3 dB); si no hay nada, -8 LUFS y +3 dBTP como antes.
- **La ojeada** (`RocolaOsOjeada`): antes de la primera pasada, 30 s del centro sin FFT deciden ya el mono y el paso alto, asi casi nunca hace
  falta la segunda pasada (una cancion mono de 30 s: de 29,8 a 15,8 ms por segundo de musica).

## La medida de fondo lo mas rapida posible (28-11-2026, decision (5) del dueno: sin el boton «Repasar la biblioteca a fondo»)

- **Donde se iba el tiempo** (`--prueba-medida-mp3 perfil`, ms de procesador por segundo de musica): decodificar ~1,2; la cadena A ~3-4 (el
  grave del lado: una FFT de fase lineal); el medidor ~2,5-4 (las diez sondas del EQ del dueno eran la mitad); la ficha ~5-7 (la revision de
  los cuadros, sobre todo Huffman, ~3,8-4,6; el analisis ~2). Arreglado sin cambiar un bit de lo medido: las **sondas en vectores** de 4 dobles
  (AVX, que tienen el A4 y el A10; las mismas cuentas en el mismo orden: bit a bit), el **grave del lado con la «FFT real»** (una compleja de la
  mitad con los pares y nones; diferencia 0,0 en coma flotante: la mitad de cuentas), la lectura de bits del lector de R1 con ventana de 32 bits,
  **una sola decodificacion** por pasada (la revision y el analisis van sobre lo que el descompresor ya saco), la ojeada que ahorra la segunda
  pasada, **no volver a medir** lo que ya tiene medida y ficha validas (sello) ni lo que solo se movio (la clave del contenido).
- **Los trabajadores** (`RocolaOsMedidaTrabajo`): hasta `nucleos - 1` hilos del fondo a nice 19 (A4: 1; A10: 3), todos con **la rocola
  callada** (nada sonando ni en la cola, sin video ni mantenimiento y 60 s sin botones: `Deprisa`, sin pausa entre canciones), y con musica
  o alguien eligiendo UNO (con 50 ms entre una y otra) o, con 4 nucleos o mas (A10-7870K), DOS a la vez (30-11-2026; sin pausa solo callada;
  las pruebas lo fijan con `ROCOLA_CN_CON_MUSICA=1|2`). **Cede**: si el latido llega tarde (mas de 1,6 s) o la salida nueva cuenta un subdesborde
  nuevo, 30 s de freno: uno solo y con una pausa del doble de lo que tardo la ultima. **Orden**: la cola primero (su propio hilo, por delante),
  luego las mas pedidas, luego el resto. La linea `vivo` de la bitacora dice `fichas`, `reubicadas`, `deprisa`, `hilos` y `frenos`.
- **Velocidad**: una cancion de 4 min (MP3 de 192 kbps y VBR V2 de la musica sintetica), la medida entera de la primera vez (`--prueba-cadena-nueva mide`,
  tres vueltas; un Xeon de 2,1 GHz de 4 nucleos compartido con otros agentes, NativeAOT con `x86-64-v2,avx` como para el A4):

  | programa | que mide | veces el tiempo real | canciones de 4 min por hora y nucleo |
  |---|---|---|---|
  | 47e07f9 (antes de las sondas y el corte de la revision) | sonoridad, pico real 4x, tercios | 125-163 | ~2 200 |
  | f39ae7f (la rama con las sondas del EQ y el corte, a1/a7) | + diez sondas, el corte | 77-106 | ~1 400 |
  | 0f93e6f (con la ficha, antes de lo rapido) | + la ficha, P1, 8x | 58-69 | ~1 000 |
  | bab4db0+ (lo rapido, sondas aun escalares en NativeAOT) | lo mismo | 73-82 | ~1 150 |
  | **c50264b (las sondas con AVX)** | lo mismo y el mapa, el zumbido y lo util | **89-106** | **~1 450** |

  La medida nueva hace mucho mas que la de 47e07f9 (la ficha, P1, el pico real 8x, las sondas, el corte, el mapa, el zumbido) y aun asi va
  mas deprisa que la rama sin la ficha. **Lo que mas pesaba sin verse**: las sondas «en vectores» pedian `Vector256.IsHardwareAccelerated`,
  que es AVX2: en NativeAOT para el A4 (sin AVX2) daba falso y las diez sondas iban por la escalar (4,9 ms por segundo de musica, la mitad de
  toda la medida); con `Avx` explicito (lo que si tienen el A4 y el A10), 2,3 ms, con el mismo resultado bit a bit (`--prueba-medida-mp3
  sondas`, en `mp3.sh` parte `picoreal`). Por partes (`perfil`/`partes`, NativeAOT): decodificar ~1 ms por segundo de musica, la cadena A
  ~2,5, el medidor ~2,3 (con 8x; con 4x casi igual), la revision de los cuadros ~1,6 y el analisis ~1,5.
- **Lo que tardaria una biblioteca de 10 000 canciones** (de 4 min; cuentas, no medido en la rocola): el A4-6300 (Piledriver de 3,7 GHz, 2 nucleos) se supone
  unas 2,5 veces mas lento por nucleo que esta maquina (~40 veces el tiempo real, ~580 canciones por hora con UN trabajador, que es lo que tiene
  con 2 nucleos: callada o no): **unas 17 horas** para 10 000 (dos noches calladas). El A10-7870K (Steamroller de 3,9 GHz, 4 nucleos) ~10 %
  mas por nucleo: con la rocola callada TRES trabajadores (~1 900 por hora) **unas 5 horas**; con musica, uno (~640 por hora), unas 16. Cada
  cancion se mide una vez (la cadena que suena; la otra cuando se use); lo que solo se movio o se reetiqueto pasa por su clave sin medir.

## Lo que la medida nueva hereda del repaso de XP (28-11-2026, para la fase 2 del borrado: CADENA_NUEVA.md, «Lo que la nueva necesita antes de borrar»)

- **El mapa de silencios** (punto 1): `RocolaOsCrudo` lleva el `PicosBloques` de XP (la misma cuenta: bloques de 100 ms, -60 dBFS) sobre lo que
  sale del decodificador (ya tapado y sin huecos); va en la FICHA y al final del renglon de la medida. **g510** (`Codigo/SinSilencios.cs`,
  `MapaDe`) mira primero el nuevo (`RocolaOsMapaNuevo`: la ficha, si no la medida A o B) y si no hay, el de XP tal cual.
- **El zumbido** (punto 2): `MedidorZumbido` de XP (T6) dentro de `RocolaOsCrudo`; si encuentra 50 o 60 Hz y la primera pasada no lo llevaba
  quitado (el de XP), la segunda pasada lo lleva puesto (lo guardado es lo que suena); va en la ficha. El que se le quita al armar la cancion y al
  medir sale de `RocolaOsZumbidoDe`: el de la ficha, y si aun no hay ficha, el de XP (`ZumbidoDe`).
- **El corte de agudos** (punto 3): ya en la ficha (P2) y en la medida (a7).
- **La frontera continua de un disco** (punto 3 de la sustitucion): `RocolaOsMedidor.Utiles`, la cuenta de `MedidorBs1770.Utiles` del algoritmo 6
  (el primer y el ultimo bloque de 400 ms a menos de 20 LU de la integrada), sobre lo medido; `RocolaOsCalidadFronteraContinua` lo mira primero
  (`RocolaOsUtilesNuevos`, la medida A y si no la B) y si no, el de XP.
- **Lo que aun no se midio** (punto 5): para **la B**, `RocolaOsEstimaParaB`: si la cancion ya tiene su medida A se parte de ella; y a las dos se
  les suma lo que la B le hace a una cancion media, la mediana de B - A de las que tienen las dos medidas (5 o mas; en la sonoridad, y en el pico
  solo si sube; con la A, +1 dB de margen, sin bastantes +3). Para **Spotify la primera vez**, `RocolaOsSpotifySuya`: si
  `rocola_spotify_niveles.txt` tiene ESA cancion por su id, su LKFS y su pico + 2 dB antes que la mediana (con la B, mas lo de la B).
- **El renglon de `rocola_medida_nueva.txt`**, campos al FINAL (24; uno de 21 se lee sin ellos, uno de 19 sin los dos de antes):
  22.o `desde;hasta;hueco_desde;hueco_hasta;dura` (segundos, `-` lo que no hay; `-` entero: sin mapa), 23.o el zumbido que busco la medida nueva
  (-1 no lo busco, 0 no hay, 50 o 60; el 17.o, `zumbido`, es el que se le quito al medir) y 24.o `inicio;fin` lo util (o `-`). La ficha lleva los
  dos primeros al final (36 campos; una de 34 va sin ellos).

## Pruebas de «El MP3 al maximo» (`Pruebas/RocolaOs/cadena-nueva/mp3.sh`; MP3 de `mp3danos.py`: LAME por ctypes con su CRC, su enfasis y su etiqueta, ffmpeg para shine y MPEG-2/2.5)

Partes: `sanos` (16 MP3 sanos: LAME CBR, con CRC, 320, VBR, shine, Lavf, MPEG-2, 2.5, palmadas sobre casi silencio, falsos 320, etiquetas,
RG2, enfasis, mono, retumbe: ningun falso aviso), `danos` (cuadros con la informacion lateral, la ganancia global, un cuadro entero o los datos
rotos, CRC de cuadro, MPEG-2 roto, descarga cortada), `ganancia` (las danadas suenan como la limpia), `suena`, `enfasis`, `mono`, `sub`,
`estima`, `clave`, `silencios`, `estimab`, `tapa`, `filtros`, `picoreal`, `costo`, `escena` (la rocola entera fuera de pantalla con Ctrl+F4 ->
Biblioteca, y otra vez con la limpia reetiquetada: pasa sin medir por su clave) y `callada` (deprisa y todos los hilos menos uno). Con el programa de
ANTES: la orden no existe (todo MAL) y `--prueba-cadena-nueva ganancia` deja `danado_ganancia` a -37,15 LUFS (la limpia a -18,00).
Resultados (28-11-2026, NativeAOT salvo `andamio`, JIT): `mp3.sh` **99 de 99**; `cadena-nueva` **128 de 129** y `billar-nuevo` **109 de 109** (juntado con la rama en 4d67a5f; el MAL es `nochepareja`: la aplastada, mono y con mucho
bajo 20 Hz, lleva ahora el paso alto de P11 y su espectro cambia, la compensacion de la noche pareja deja 1,47 LU de diferencia frente a 2,45
sin ella, y la prueba pide la mitad +-0,2, 1,22: la prueba es de otro agente y no se toco); `huecos` **62 de 62**;
`andamio` **101 de 101**; `ganchos.py` TODO BIEN (g510). En la primera vuelta fallaban lo que cambio a proposito: el renglon de la medida
(21 -> 24 campos) y de la ficha (34 -> 36), la `escena2` (la copia con `cp -a` cambia la fecha de creacion del sello: todas pasan por su clave,
ninguna se mide), la aplastada de `eqdueno` (mono y con mucho bajo 20 Hz: con el paso alto de P11 su pico sube 5,3 dB con la curva y no 8,3,
asi que «lo maximo de la curva se quedaba corto» ya no vale con ella; lo estimado sigue sin quedarse corto) y la hoja de `billar-nuevo` (la
octava pestana, Biblioteca, angostaba las de Ctrl+F4 y el clic en (818,54) caia en otra: ahora solo sale con `biblioteca_hoja=1` en
rocola_os.txt y fichas; donde va para siempre lo decide quien junte las hojas de Ctrl+F4). Y la `escena` con tres trabajadores media a la vez la
limpia y su copia: ahora un trabajador que encuentra su mismo contenido midiendose espera y pasa por su clave.

## Las mejoras del 28-11-2026 (P3, P6, P9 y P10 de «El MP3 al maximo»)

Decision del dueno del 28-11-2026 («Haz todo lo del sonido, de la forma que mas me recomiendas»; la presentacion `mejoras.html`). Las cuatro van
SIEMPRE con la cadena nueva (sin interruptor salvo la funcion `copias`, encendida de fabrica); ninguna mueve el nivel mientras suena. Sin
`ROCOLA_OS` o sin la cadena nueva, nada cambia. Ningun gancho nuevo en `Codigo/` (el rango g520-g529 queda libre): todo entra por los de antes
(g462 al abrir, g460 al armar, g445 el relevo, g466 la noche publicada, g230 no repetir).

- **P6, todo a 44,1 kHz al entrar** (`RocolaOs.CadenaNuevaA441.cs`). Lo que no viene a 44 100 Hz (22,05, 32, 48, 11,025 kHz) se convierte con el
  sinc de la rocola (`RemuestreoContinuo`, sin limitador) como PRIMERA pieza de la cadena (`RocolaOsA441`, anotada en la receta): la receta, la
  ganancia, los graves al centro, la B, el EQ del dueno, la noche y el fundido (sus cuadros, contados a 44,1) trabajan a 44,1 kHz; la medida
  tambien (`RocolaOsUnaPasada`, `RocolaOsMedidaNueva.Tasa` en memoria). Sin retardo (sinc centrado). El disco continuo: la pieza sigue al
  convertidor de la que acaba (`Sigue`), y si la preparada se retira (g463) `NoSigue`. La tabla del sinc: en la pantalla la ya calentada (si no,
  se hace ahi, una vez); en la medida, en su hilo. El relevo sin pausa con la salida nueva (g445, `RocolaOsSalidaNuevaRelevoConvierte`): una de
  otra frecuencia detras de una de 44,1 (o dos pistas de un disco de 22,05) ya no cierra la salida, porque su cadena sale tambien a 44,1. Lo que
  no se puede convertir (menos de 11 025 Hz, fuera del presupuesto del sinc) va como venia. El respaldo minimo (a6) tambien convierte.
- **P9, la noche pareja** (`RocolaOs.CadenaNuevaNochePareja.cs`). Al armar cada cancion, con sus tercios (medida nueva) y la ponderacion K: lo que
  le quitan el estante de graves de noche (el de `SalaLocal`, RBJ en 120 Hz) y el corte del grave (la A: Butterworth de cuarto orden en su corte
  con la mezcla; la B: su paso alto con el de noche, frente al de dia, solo si el de noche pasa del suyo) frente a la TIPICA (la mediana de los
  tercios medidos, `RocolaOsPicosEq.Tipico`; con menos de 3, sin compensacion), en una tabla de 25 x 11 (graves de 0 a 12 dB, mezcla de 0 a 1).
  La compensacion es la MITAD de la diferencia, de +-3 dB y sin dejarla mas fuerte que de dia (el factor de la noche por ella no pasa de 1). El
  hilo del sonido solo LEE lo que publica el reloj (`SalaLocal.GravesNocheDb`, `GraveMono.NocheMezcla`, g466) e interpola la tabla: la misma rampa
  de una hora (y la madrugada y «Probar»); de dia, el factor es exactamente 1. En el disco continuo, la tabla de la que suena (como a3). La
  bitacora dice la compensacion con 8 dB de graves y el corte, y la de madrugada.
- **P10, esperar la medida** (`RocolaOs.CadenaNuevaEspera.cs`). Con la rocola callada (`sonoAntes` null: no sonaba nada justo antes), una que
  nunca se midio espera hasta 2,5 s a su medida (pedida ya al hilo de la cola, por la pantalla) en el hilo que ABRE la cancion (OpenAudio por
  g462): para quien mira es una apertura algo mas lenta; la pantalla sigue y la salida nueva sigue abierta. Si no da tiempo, la estimacion de
  siempre (la medida sigue y vale para la siguiente vez, y la medida en vivo). No con Spotify (se mide en vivo) ni con la apertura para medir de
  Ctrl+F3. Con la mejor copia (P3), la medida de esa. `ROCOLA_CN_ESPERA_MS` y `ROCOLA_CN_SIN_REPASO=1` son solo de las pruebas.
- **P3, la mejor de dos copias** (`RocolaOs.CadenaNuevaCopias.cs`; funcion `copias`, ENCENDIDA de fabrica, solo con la cadena nueva). Un hilo
  propio (nice 19) lee de cada cancion de la biblioteca su etiqueta (titulo, artista e ISRC con `RocolaOsCalidad.LeeMp3`; sin etiqueta, lo que XP
  saca del nombre) y junta las de mismo TITULO BASE, mismas MARCAS DE VERSION y mismo ARTISTA PRINCIPAL (las reglas de la pareja de Spotify), o
  el mismo ISRC (grupos de 2 a 12). De esas, la FORMA del volumen (la energia por medio segundo, decodificada una vez). Una pareja es LA MISMA
  GRABACION si: dura lo mismo a 0,5 s (la medida nueva), la forma correlaciona r >= 0,95 (`RocolaOsCalidad.Compara`, con corrimiento de hasta
  1,5 s; una forma casi plana no decide) y el espectro en tercios (sin el nivel, de 40 Hz al corte de la peor entre 1,25) se aparta 1,5 dB
  eficaces como mucho (un remasterizado con otro tono no pasa). LA MEJOR, CLARAMENTE: una razon fuerte (sin danos, no falsa, 44,1 kHz frente a
  menos, el corte 1000 Hz o mas arriba, sin los huecos de R1) y ninguna en contra (mas danos, falsa, menos frecuencia, el corte 500 Hz abajo,
  con huecos). Los danos y el «falso 320» los da la ficha de calidad (P2) por `RocolaOsCopias.Ficha`: el enganche ya esta; al juntarla basta con
  ponerlo en su `[ModuleInitializer]`, p. ej. `RocolaOsCopias.Ficha = r => { RocolaOsFicha f = RocolaOsFichas.Valida(r); return f == null ? null :
  new RocolaOsCopiaFicha { Danos = f.Danada ? 1 : 0, Falsa = f.Falso ? 1 : 0, CorteHz = f.CorteHz, Huecos = f.HuecosDb >= RocolaOsHuecos.UmbralDb ? 1 : 0 }; };`
  (sin ella: el corte de la medida nueva, la frecuencia de la cabecera y los huecos de R1). AL PEDIR LA PEOR SUENA LA MEJOR, sin cambio visible
  (como la sustitucion por Spotify): al abrir (g462) se abre el archivo de la mejor y la cadena se arma con una copia de tu cancion con la ruta de
  la mejor (su medida, su ganancia, su zumbido, su DSEE); el PlayItem, la cola, el credito, lo mas sonado y el estado son los de la pedida. No en
  un disco que suena seguido (la de antes o la de despues en la cola es su vecina del mismo disco) ni si alguno de los dos archivos cambio. Con
  una mejor copia, la sustitucion por Spotify no toma la peor. NO REPETIR (g230, `RocolaOsMismaCancion`): dos copias de la misma grabacion
  cuentan como la misma (tambien sin el modo Spotify). LA LISTA: Ctrl+F4 -> Cadena -> «Copias repetidas» (un boton en la tarjeta de la nueva que
  cambia las dos tarjetas por la de las parejas, de 8 en 8, con su veredicto). LA TABLA `rocola_copias.txt` (12 campos: la ruta, su sello, el
  titulo base, las marcas y el artista normalizados, el ISRC, la frecuencia, los kbps, VBR y la forma en decimas de dB, solo de las que tienen
  pareja de nombre). vivo.txt: `copias archivos= candidatas= con_forma= parejas= mismas= con_mejor= sustituidas=`.

Pruebas (`prueba.sh`, partes nuevas `a441 nochepareja copias` con la orden `--prueba-mejoras-cadena` de `RocolaOs.CadenaNuevaMejorasPrueba.cs`
y las senales de `mejoras.py`, y las escenas `a441e noche2 espera copiase` con la rocola de verdad):

| parte | resultado |
|---|---|
| a441 | una de 22,05 kHz trabaja a 44,1 en la cadena (su primera pieza) con sus cuadros exactos; un tono de 9 kHz pasa entero (0,000 dB; la interpolacion lineal, como el plughw de ALSA, -3,85 dB y una imagen en 13 kHz a -8,9 dB; con el sinc, -140 dB); de 48 kHz, lo de 23 kHz se va sin doblarse (-117 dB); el disco continuo partido en dos sale igual que una sola conversion (-300 dB; sin seguirse, -13); la medida de un MP3 de 22,05 kHz a 44 100 Hz |
| nochepareja | sin compensar, de noche (8 dB de graves y el corte de 80 Hz enteros) la aplastada baja 3,29 LU y el bolero 0,84 (2,45 LU entre ellas, como `s5_noche.py`); con la compensacion (+0,45 y -0,70 dB) 1,30 LU: la mitad; de dia bit a bit; a media noche, menos compensacion (la misma rampa) |
| copias | por la etiqueta, las cinco del mismo nombre juntas y la «(En vivo)» aparte; la de 128 kbps y la de 320, la misma grabacion (r 1,000, tono 0,21 dB) y suena la de 320 (agudos hasta 20 000 frente a 15 500 Hz); el remasterizado (otro tono, 1,76 dB), otra grabacion (r 0,06) y la de 1,5 s mas, no |
| a441e | la rocola de verdad: las dos pistas de un disco de 22,05 kHz y una de 48 kHz convertidas al entrar; la tarjeta solo se abrio a 44 100 Hz y una sola vez (un solo ARRANCA para las tres) |
| noche2 | de noche desde el arranque: la aplastada baja 6,10 LU y el bolero 4,80 frente a su nivel de dia (1,30 de diferencia; sin la compensacion, unos 2,5) |
| espera | con la rocola callada y sin el repaso, espero 155 ms en NativeAOT (2412 en JIT, la primera medida del programa) y empezo con su ganancia medida, a -18,0 LUFS (ffmpeg); con el tope en 1 ms, la estimacion y lo dice |
| copiase | dos copias (128 y 320 kbps) y una «(En vivo)»: al pedir la peor sono la de 320 con su medida (agudos de 16,5 a 19 kHz a -4,8 dB de los de 4-8 kHz en lo que sono; la de 128 corta en 15 kHz), lo que suena es la pedida (su ruta y su disco), la otra copia no entra detras (sin cobrar) y la «(En vivo)» si; rocola_copias.txt de 12 campos |

## Retoques del 1-12-2026 (M1 y M3: la medida)

**M1. El «canal invertido» se decide con más cuidado.** Con el modo billar la canción se hace mono, (L + R)/2, y equivocarse en cualquiera de los
dos sentidos borra la voz. Antes bastaba con que la correlación del grave (bajo 150 Hz) entre izquierda y derecha fuera de −0,6 o menos; hay
grabaciones raras (falso estéreo, masters con el grave desfasado) con el grave en contrafase y la voz en fase, y voltear ahí es lo que NO hay que
hacer. Ahora (`RocolaOsCrudo.Arreglos`, `RocolaOs.Medida.cs`) se voltea solo si ADEMÁS la suma de izquierda por derecha de toda la canción es
negativa (`eLR < 0`: el lado gana al centro en toda la banda). Lo ya medido con el criterio viejo (`RocolaOsInvertidoRevisa`, en
`RocolaOs.MedidaFicha.cs`, una pasada única al acabar de leer las dos tablas): una ficha de MP3 con análisis (bit nuevo `ConAna`; en una ficha
de antes se deduce de que el análisis dejó algo suyo, porque `LadoDb` vale 0 de fábrica y «sin LadoDb» no es «LadoDb ≤ 0») marcada invertida con
`LadoDb ≤ 0` se corrige y se escribe corregida, y sus medidas de la A y de la B (la B se midió con el canal volteado) que dicen invertida se
quitan de la tabla: se vuelven a pedir (el repaso de fondo y la medida al entrar a la cola) y salen sin voltear; la bitácora de la medida apunta
cuántas fichas y cuántas medidas. No hay bucle: la medida nueva trae `Invertido = false` y la regla solo mira a las que dicen que sí; mientras el
renglón viejo siga en el archivo se vuelve a quitar en memoria en cada arranque (sin escribir nada) hasta que la medida nueva lo deje atrás.
Prueba: `--prueba-cadena-nueva invertido` (14 comprobaciones; con el criterio de antes fallan 2: el grave en contrafase con la voz en fase daba
«invertido», y su medida entera también).

**M3. La etiqueta LAME con el CRC malo también vale si todo lo demás cuadra** (`RocolaOsGapless.Lame`, `RocolaOs.CadenaNuevaMp3.cs`). Hay
programas que retocan la etiqueta (ReplayGain, arreglar la cabecera VBR) sin rehacer su CRC, y mpg123 y ffmpeg ni lo miran; descartarla dejaba la
canción «sin marca» (con sus 1 105 cuadros de delante y el relleno del final: un hueco de unos 25 ms entre pistas de un disco continuo). Ahora con
el CRC malo la marca se acepta solo si el retraso es el de fábrica de LAME (576 muestras; decisión de la sesión al revisar: el agente proponía
«hasta 3 000») y los cuadros y la música son mayores que cero, queda señalada (`CrcMalo`, y el texto «LAME (CRC malo)») y `Cuadra` (dos cuadros
de margen contra el archivo) sigue decidiendo si se usa. Los demás sitios que leen la etiqueta en `RocolaOs/` (`RocolaOs.MedidaMp3.cs`) usan esta
misma función o no miran su CRC.

**El CRC de la etiqueta, bien contado (2-12-2026, al revisar M3).** La causa de fondo de muchos «CRC malo» era nuestra: la cuenta solo estaba
bien para MPEG-1 estéreo. Hay DOS formas de calcularlo y ahora vale cualquiera de las dos:
- **LAME** lo calcula de todo lo de ANTES del campo: 190 bytes en MPEG-1 estéreo, 175 en MPEG-1 mono y en MPEG-2/2.5 estéreo, 167 en MPEG-2/2.5
  mono (el campo cae antes porque la información lateral es más corta).
- **ffmpeg** lo calcula SIEMPRE de 190 bytes de su cuadro con el campo a cero; si el cuadro de la etiqueta mide menos de 190 (MPEG-2 mono a
  56 kbps: 182) lo que falta son ceros, no el principio del cuadro siguiente (`LargoDelCuadro`).
Antes se hacía siempre la de 190 con lo que hubiera en el archivo: un MP3 de LAME de verdad en mono o de 22/24/16/11 kHz, y uno de ffmpeg con
el cuadro corto, tenían el CRC bueno y salían como malo: hasta el 1-12-2026 se quedaban SIN su marca (1 105 muestras de más delante y el relleno
del final). Con MPEG-1 estéreo, que es casi toda la biblioteca, las dos cuentas son la misma y nada cambia. «CRC malo» queda solo para las
etiquetas retocadas de verdad. Las fichas ya hechas de esas canciones siguen diciendo «sin marcas» hasta que se vuelvan a medir (solo es un
dato de la ficha: la canción ya suena sin el hueco).

Prueba: `--prueba-cadena-nueva crcmalo` (18 comprobaciones con tres MP3: 44,1 kHz estéreo, MPEG-2 estéreo y MPEG-2 mono de 48 kbps, cuyo cuadro
de etiqueta mide 182 bytes): el intacto es «LAME»; una copia con el CRC puesto a la manera de LAME también es «LAME» sin «CRC malo»; el CRC
estropeado a mano sale «LAME (CRC malo)» y con los mismos cuadros que el intacto; con la cuenta de cuadros falseada no se usa; con un retraso de
4 000 muestras, o de 1 152 (que no es el de fábrica), no se acepta. Con el programa de antes el mono de 22 kHz intacto salía «LAME (CRC malo)».
EFECTO MEDIDO: un MP3 MPEG-2 mono de ffmpeg salía con 1 105 muestras de más delante y ahora sin ellas (error −80,7 dB contra el WAV original y
desfase 0; antes, desfase 1 105). Por eso, de las 26 huellas de `hashcadena` (13 MP3, dos tamaños de lectura), las 2 de ese MP3 (22 050 Hz mono)
cambian a propósito (267 264 muestras → 264 600, sus 6 s justos) y las otras 24 son las mismas que antes de este paquete.

## Menos trabajo de fondo (2-12-2026, paquete F)

Todo automatico y sin cambiar lo que se ve ni lo que suena (`hashcadena`: las 26 huellas iguales que con el programa de antes; las huellas del cielo iguales). Orden de prueba `--prueba-trabajo-fondo texto|catalogo|huecos MP3` y bateria `Pruebas/RocolaOs/cadena-nueva/fondo.sh`. Medido en la maquina de pruebas (JIT, 4 nucleos, muy cargada; la rocola es unas 3 veces mas lenta), no en el A4.

- **F1, las copias.** `RocolaOsCopias.Corre` miraba TODA la biblioteca (un stat por cancion, los grupos de nombre, la forma de las parejas) cada 15 s para siempre y cada 2 s mientras hubiera una pareja por medir. Ahora esa pasada completa solo se hace cuando llega una foto (la biblioteca cambio, la de cada hora, o la hoja «Copias repetidas» se abre: `Despierta`); entre fotos solo se mira si cambio `RocolaOsMedidaTabla.Version` o la cadena y se publica con los grupos de la ultima pasada. Lo que se decide es lo mismo. Biblioteca inventada de 2 100 archivos (100 parejas), un minuto de reposo con el repaso acabado (strace `newfstatat`): antes 9 549, ahora 383 (en el «antes» aun corria el repaso de huecos; el hilo de las copias gastaba 15 ticks de 10 ms en ese minuto, ahora 0).
- **F2, los huecos.** `huecos_mide` leia 1,15 MB de cada MP3 para algo que solo usa el relleno (mando «Arreglar agudos y huecos de MP3 viejos», `agudos_mp3`, o la funcion `relleno_huecos`) y, sin ficha, un punto de la regla de las copias. Sin eso encendido ya no hay repaso (`RocolaOsHuecos.Sirve`); la regla de las copias mide a demanda solo el archivo que pregunta (`TraeHuecosParaCopias`, una vez por archivo y sello; con la ficha, que es lo normal, ni eso). Al encender el mando arranca el repaso con lo que suena y lo que espera en la cola primero (publicado al momento). Lo ya medido en `rocola_huecos.txt` se conserva. En la misma biblioteca el hilo `huecos` gasto 39,5 s de procesador en el primer repaso (ahora 0). Cambia el texto de `vivo.txt` («sin repaso (agudos_mp3 apagado)») y las escenas `apagado` y `sinros` de `huecos/prueba.sh` (se puso al dia una escena nueva `agudos`).
- **F3, las listas.** `medida_nueva`, `copias`, `letras_mp3` y `huecos_mide` rehacian su lista recorriendo la biblioteca en el hilo de la pantalla al cambiar Y cada hora, las cuatro en el mismo latido. Ahora la lista solo se rehace si cambio la biblioteca (o, la medida, la cadena), una por latido (`RocolaOs.TomaTurnoDeLista`); la pasada de cada hora se le da otra vez al hilo de fondo con su ultima lista. A proposito: el orden «lo mas pedido primero» del repaso de la medida ya no se refresca cada hora sino al cambiar la biblioteca (lo que se pide va por la cola).
- **F4, las tablas al arrancar.** `RocolaOs.TextoSpan.cs`: las tablas de la medida, la ficha, las copias y los huecos se leen por trozos y se parten por posiciones, sin una cadena por renglon ni por campo. Con 30 000 renglones, reservado: medida 118,8 -> 19,6 MB, ficha 76,9 -> 19,2 MB, copias 340,6 -> 20,8 MB; el tiempo, parecido (la maquina estaba cargada). Identico al lector de antes en 36 000 renglones de cada tabla (buenos y 6 000 raros) y en 14 fines de linea. La tabla de las letras no se toco.
- **F5.** El estado de la pared (`RocolaOsPgEscribeEstado`) se comparaba con `memoria_mb` y `gc_mb`, que siempre cambian: ahora se comparan sin ellas y se escribe cada 60 s como mucho (con las medidas de cuadros de las pruebas, como antes). La bitacora solo apunta una por una las fichas danadas y las falsas; mono, retumbe y enfasis se cuentan (`fichas_mono=` etc. en `vivo.txt`) y salen en un renglon resumen cada 500 o cada hora.
- **F6, las nebulosas.** `RocolaOsNebulosasPicos`: el «mayor golpe» solo se recalcula si cambia la reaccion, la luma de los tintes o los mapas, y la suma solo si cambian los cuatro pesos. Identico bit a bit con y sin la memoria en 2 400 cuadros de musica inventada; 2 105 cuentas en vez de 4 800; las dos cuentas por cuadro pasan de 105 a 46 us.
- **F7, el vidrio.** La primera vez de cada ranura se anota con el reloj atrasado (n mod 4)/4 del periodo para que sus desenfoques no caigan todos en el mismo cuadro; la bitacora dice una vez por que el desenfoque se dio por imposible. Sin medir en una tarjeta.
- **F8.** El catalogo abierto se descomprime con el tamano del final del gzip (24 MB: 53 -> 24 MB reservados); si no cuadra, el camino de antes.

## Lo no comprobado y lo que queda

- Nada en el A4 ni oido; ni con musica de verdad, ni con Spotify ni Soloist reales.
- El DSEE de `agudos_mp3` es el de curva fija (sin IA); desde el 29-11-2026 (**B3**) usa el corte exacto medido del MP3 (`RocolaOsFichas`: `CorteMp3Hz`, acotado al Nyquist original en 22/32 kHz e incluso sin medir) y una escala fija por cancion (`g562`: 1,0 en 22/32 kHz o <= 15 kHz, baja suave hasta 18,5 kHz y apagado desde ahi en 44,1/48 kHz).
- El empalme de los graves al centro en un disco continuo deja pasar algo del grave del lado de la pista que acaba en sus ultimos 15 ms (como
  `GraveMono` hoy), sin escalon (-33 dB del nivel con ruido rosa estereo, el peor caso).
- Si la siguiente la abrio el calentador ANTES de elegir la nueva, suena por la nueva con el lector de XP (16 bits) y no se mide en vivo.
- Cuando XP convierte de frecuencia en un relevo (una de 48 kHz detras de una de 44,1) o con `frecuencia_salida` y la salida de hoy (con la
  salida nueva, solo de emergencia si no pudo abrir la tarjeta), desde el 28-11-2026 convierte sin su limitador (a5).
- VBRI no dice el relleno: el final de esas canciones se queda como viene.
- Desde el 29-11-2026 (**B4**), R1 (`RocolaOs.HuecosMp3.cs`, `RocolaOs.Huecos.cs`) tambien soporta MPEG-2 y MPEG-2.5, evita rellenar en +-2 lineas junto a picos tonales, suaviza el parpadeo de las bandas altas (>= 6 kHz) y aplica el reparto de canales en estereo de intensidad.
- «El MP3 al maximo»: con MP3 armados aqui (LAME, shine, ffmpeg) y danos inventados, nunca con la biblioteca del bar. No se ve: un «falso 320»
  inflado desde shine (sin corte bajo ni huecos que lo delaten: el corte de shine llega alto), ni un dano de pocos bytes dentro de los datos de
  Huffman que el descompresor se traga sin estallar (el CRC de la musica lo cuenta como danada, pero no hay tramo que tapar: suena como esta).
  La tapa repite el audio de justo antes: en un golpe de bateria largo roto se oye como un eco corto, no como un trueno.
- La velocidad del repaso en el A4 y el A10 es una cuenta desde esta maquina (otros agentes la usaban a la vez), no una medida alli.
- (28-11-2026, las mejoras) P3: desde que se junto la ficha (P2), `RocolaOsCopias.Ficha` la lee (RocolaOs.MedidaFichaHoja.cs); sin ficha de un
  archivo, sus danos y el «falso 320» no cuentan. Una copia de un disco que suena seguido no se sustituye, pero si la vecina del disco se pide
  DESPUES de abierta la copia, sigue sin pausa detras de ella. Una forma casi plana (un master muy aplastado) no decide: esas no se juntan.
  P10: la primera medida del programa en JIT tarda casi los 2,5 s (en NativeAOT mucho menos); en el A4 una cancion larga puede no llegar.
  P9: sin 3 medidas no hay tipica (sin compensacion). Las medidas hechas antes de P6 de un archivo de otra frecuencia (solo en pruebas: nada se
  publico) siguen valiendo; la diferencia es de centesimas.

## La estimacion que aprende de la biblioteca (4-12-2026, encargo N de sistema-49)

**El problema.** Una cancion SIN su medida nueva (la que se pide con la rocola callada y cuya medida no acaba en los 2,5 s de P10, o la de la cola si
su medida no llego) llevaba una ganancia ESTIMADA con constantes fijas muy prudentes: el pico de XP + 3 dB, +3 dBTP o, sin nada de XP, -8 LUFS y
+3 dBTP (-10 dB a ciegas). Una cancion vieja y suave que, ya medida, llevaria -3 dB, sonaba hasta 7 dB mas baja la primera vez (queja del dueno del
4-12-2026: «varias canciones que antes se escuchaban a buen volumen ahora se escuchan demasiado bajo»).

**Lo que hace ahora** (`RocolaOs.CadenaNuevaEstima.cs`; sigue siendo UNA ganancia fija por cancion, decidida antes de su primer cuadro; sin
interruptor; lo ya medido suena igual):
- Con las canciones que tienen A LA VEZ su medida nueva (la tabla `rocola_medida_nueva.txt`, de esa cadena) y el dato de XP, se saca cuanto se
  equivoca cada dato de XP y se usa el **percentil 90** (el prudente: nueve de cada diez quedan sin pasar su nivel ni el techo):
  - integrada de XP: sonoridad = LKFS de XP + P90(L nueva - LKFS de XP) y pico = pico de muestra de XP + P90(TP nuevo - pico de XP) (en vez de +3 dB);
    sin pico de XP, el P90 del TP nuevo a secas;
  - K-RMS de XP: sonoridad = 2,32 + 20·log10(rms) + P90(L nueva - esa estimacion) y pico = P90 del TP nuevo (en vez de +3 dBTP).
- **Sin nada de XP**: el **percentil 10 de las GANANCIAS** `g = min(T - L, C - TP)` de las ya medidas (se eligio sobre «P75 de L + P90 de TP» porque
  junta la sonoridad y el pico en un solo numero: dos percentiles por separado, sumados, dan una cancion que no existe y sobreestiman el riesgo).
  Se usa como `L = T - g`, `TP = C - g`, y despues le cae encima lo de siempre (el ecualizador del dueno, el tono parejo, los agudos).
- **Minimo 30** parejas (o medidas) por cuenta; con menos, las constantes de hoy. Cotas de cordura: sonoridad -3..+6 LU, pico -3..+6 dB, K-RMS
  -6..+6 LU (si un dato de XP fuera basura, la estimacion no se va a otro mundo). Los NaN e infinitos no entran.
- **Se calcula una vez**, en un hilo de fondo (`cadena-nueva-estima`), y se rehace solo si cambio lo medido (`RocolaOsMedidaTabla.Version`, como
  mucho cada 5 s: el repaso suma canciones sin parar) o el nivel / el techo (si no, la ganancia «sin nada» seria de otro nivel; mientras se rehace
  esa cuenta no se usa y vale lo de hoy). El latido de 1 s de la cadena nueva la pide para que este lista ANTES de que se pida una cancion. Lo
  aprendido es un objeto que no se modifica: la cancion que ya suena tiene su ganancia fija y no se entera.
- **La B**: aprende de sus PROPIAS medidas si hay 30 o mas (entonces ya cuentan lo que la B le hace, y no se le suma otra vez la diferencia B-A de
  `RocolaOsEstimaParaB`); si no, de las de la A y la B le suma lo suyo como antes. (Retoque de la revision: lo de la B solo vale si de ella salen
  LAS DOS cosas de ese dato -la sonoridad y el pico; con «nada», la ganancia del mismo nivel y techo-, `RocolaOsAprendidaEntera`; con la mitad
  aprendida, la A y lo que la B le hace, para que al pico de la constante no le falte lo que la B le sube.) Las etiquetas del MP3 (P10: ReplayGain 2 y LAME) siguen como
  estaban (no hay con que contrastarlas).
- La bitacora lo dice: `sin medir: aprendido de 412 medidas (percentil 10 de sus ganancias): -6.8 dB`, o `la integrada de XP -14.0 LKFS y su pico -2.5
  (aprendido de la biblioteca; sonoridad -0.0 LU, percentil 90 de 500; pico +0.9 dB, percentil 90 de 500)`.
- **Spotify la primera vez** sigue con su mediana (`RocolaOsSpotifyEstimada`); no se toco.

**La cuenta del nivel con los datos del bar:** `rocola-xp --cuenta-niveles [A|B]` (con `ROCOLA_DATOS` apuntando a una carpeta con
`rocola_medida_nueva.txt` y, si estan, `rocola_os.txt`, `rocola_config.txt` -el ecualizador del dueno- y `rocola_volumen.txt` -lo que XP conoce, para
contar cuantas faltan por medir-) imprime, para cada nivel de -16 a -24 LUFS, que parte cabe entera, cuantas quedan mas bajas y cuanto como mucho
(`NIVEL -21 caben=99.3% ... no_caben=16 hasta=1.6 mediana=0.5`), el PLR del 95 % y el nivel que cabria, y lo que daria la estimacion sin nada de XP.
Es LA MISMA cuenta que «La biblioteca» de Ctrl+F3 -> Sonido (`RocolaOsTechoLp` y `RocolaOsTechoNivel.Calcula`, sin copiarla); solo lee.

**Pruebas:** `--prueba-cadena-nueva estimada` (20 comprobaciones con tablas inventadas: el percentil, el minimo, viejas suaves, masters fuertes,
cotas, NaN, el riesgo con validacion cruzada), `cadena-nueva/prueba.sh estimada estimadae` (la escena corre la rocola entera con 60 medidas inventadas).

**A sabiendas:** (1) la estimacion es un percentil, no una medida: el 10 % de las sin medir puede salir algo mas fuerte que su medida (con tablas
inventadas, de 5 a 12 % y hasta +2,6 dB; con la constante de hoy 19-41 %, hasta +3,3 dB, porque la constante de +3 dB sobra a veces y falta
otras); (2) con una biblioteca de masters fuertes la estimacion baja a -13 dB (mas prudente que los -10 de hoy: lo honesto); (3) mientras la tabla
tenga menos de 30 medidas, todo como antes.
