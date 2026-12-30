# La cadena de audio nueva (aprobada el 27-11-2026)

> **Nota del 4-12-2026 (encargo Q de sistema-49):** «Rocola en casa» (`sistema/casa`), el buzón de la rocola (`rocola-buzon`) y lo que solo existía para ellos (la orden «ajuste» y los avisos `/run/rocola-buscar-ya`, `rocola-reinicia-programa-ya` y `rocola-pide-diagnostico`) se quitaron por decisión del dueño. Lo que los sustituye: guardar la bitácora y el diagnóstico en una memoria USB (Ctrl+F3 -> Equipo), «Buscar ahora» en Ctrl+F3 -> Actualizaciones y la página del teléfono, que pide el diagnóstico completo (`RocolaOsVidaDiagnostico`). Lo que sigue y habla del buzón o de «Rocola en casa» es historia.

Peticion del dueno del 27-11-2026: «vamos a disenar una nueva cadena de audio, una nueva cadena de audio para el modo billar, y si al final vemos que
genuinamente son mejores estas nuevas que haremos, estas reemplazaran a las actuales. Las nuevas tendras como meta exprimir al maximo el formato mp3,
que suenen lo mejor posible y con volumen constante, no quiero ninguna tecnica de procesamiento si esta hace que el volumen fluctue en tiempo real».
Plan presentado (artefacto 9s1k4u7xzzC7tsdLdpb1nj) y aprobado el mismo dia: «Haz todo lo que me recomiendas en la cadena de sonido».

Reglas de esta tarea: la hacen SOLO agentes Opus (sin Sonnet); solo Rocola OS (rocola-xp con ROCOLA_OS; sin el, XP tal cual); Codigo/ solo por
ganchos de una linea (RocolaOs/GANCHOS.tsv, `python3 Pruebas/RocolaOs/ganchos.py` TODO BIEN); las cadenas nuevas CONVIVEN con las actuales y solo
las reemplazan si ganan a ciegas al mismo volumen y pasan las medidas (el dueno decide). SUSTITUIDO el 28-11-2026: la nueva y la salida nueva son
las UNICAS y la cadena vieja se borra, tambien de Codigo/ (ver «La cadena vieja borrada», al final).

Inventarios y la investigacion que sostienen esto: el plan (artefacto) y los resumenes de la sesion. Lo esencial de la cadena actual: el MP3 se
decodifica a 16 bits con recorte (Nativo/DescompresorMp3.cs, ENC_SIGNED_16); el volumen iguala PICOS (GananciaAlLimite, Sonoridad.cs) con un
limitador de pico real que trabaja (PicoReal.cs, techo 0,88); cuatro regimenes de nivelado; piezas que suben nivel sin compensar (EQ automatico,
realce, bajo psicoacustico); 8 piezas en 250-500 Hz; salida S16 por plughw a la frecuencia de cada cancion, cerrada y reabierta en Spotify, videos,
saltos y relevos fallidos.

## 1. Reglas de las dos cadenas nuevas

1. NADA MUEVE EL NIVEL MIENTRAS SUENA UNA CANCION. Una sola ganancia fija por cancion (o por disco), decidida antes de empezar. Sin compresor,
   limitador, AGC, expansor, ecualizador dinamico, detector de presencia ni envolventes que sigan a la musica. Lo unico que cambia en el tiempo es
   lo que pone el dueno o el reloj: su volumen (botones) y el modo noche (su rampa de una hora, como hoy).
2. VOLUMEN IGUAL POR SONORIDAD: g(dB) = min(T - L, C - TP), con L la sonoridad integrada (ITU-R BS.1770-4/5, con puertas, LUFS) y TP el pico real
   (sobremuestreo 4x o mas) MEDIDOS SOBRE LA SALIDA DE LA CADENA a ganancia 1. T = -18 LUFS (nivel_lufs=), C = -1 dBTP (techo_dbtp=; puede bajar si
   el convertidor recorta, ver §4). Las canciones que no caben se quedan mas bajas (sin recorte suave). Discos: si suenan seguidas pistas del mismo
   disco, una sola ganancia del disco (L del disco = media de energia de sus pistas; TP = el mayor) — como el «album gain» de ReplayGain.
3. TODO EL MP3: libmpg123 en coma flotante (ENC_FLOAT_32), sin redondear ni recortar en ningun punto antes de la salida; gapless con las tres
   marcas (LAME/Xing-Info, VBRI de Fraunhofer, iTunSMPB de iTunes) y tambien MPEG-2/2.5.
4. CADA PIEZA UNA VEZ: un solo filtro de graves, una sola curva de tono del lugar, el ecualizador del dueno (sin su preganancia: la cuenta la
   ganancia de la cancion), una sola ganancia.
5. LO DUDOSO SOLO SI GANA A CIEGAS: con interruptor propio, apagado de fabrica, hasta que la prueba ciega diga.

## 2. Cadena normal (A)

Leer el MP3 en float + gapless → mono a dos canales iguales → arreglos FIJOS decididos por la medida previa (zumbido: el QuitaZumbido de hoy si se
midio; canal mudo: copiar el que suena; canal invertido: voltearlo; corriente continua: restar la medida) → [opcional, ciego] agudos y huecos del
MP3 (DSEE con cantidad fija por cancion, R1) → [opcional, ciego] tono parejo por cancion (EQ automatico fijo, suave, ±3 dB, filtros mejores) →
graves al centro abajo de 120 Hz (el FIR de fase lineal de hoy, sin S3, estrecho ni polaridad dinamica) → el ecualizador del dueno (memoria normal)
→ GANANCIA DE LA CANCION (§1.2) × modo noche (FactorNoche y sus filtros de graves de hoy) → salida (§4).

## 3. Cadena del billar (B)

Igual que A en leer, arreglos, ganancia, noche y salida. En medio: MONO COMPLETO (L+R)/2 (con el canal invertido ya volteado) → UN paso alto en el
punto donde las bocinas dejan de sonar (70-90 Hz, medido; fase lineal como el subgrave de hoy) → CURVA DEL BILLAR fija (la afinacion con el
celular, mejorada para promediar varios puntos, + curva objetivo plana hasta 1 kHz y -0,5 a -1 dB/oct despues + «claridad de la voz» fija: un poco
menos en 250-400 Hz, un poco mas en 2-4 kHz; cortes de hasta -6/-9 dB, subidas de no mas de +3) → [opcional, ciego] BAJO VIRTUAL FIJO (no
linealidad homogenea, p. ej. |x| del grave filtrado, sin envolvente ni detector, mezclado de -6 a -10 dB) → el ecualizador del dueno (memoria del
billar) → ganancia medida DESPUES de todo lo anterior → noche → salida. Sin agudos inventados ni relleno de huecos.

## 4. Salida nueva (para las dos cadenas Y para la actual: decision D10)

Funcion «salida_nueva» de rocola_os.txt (apagada de fabrica hasta que el dueno la pruebe con su convertidor; con la prueba de «¿Se oye bien?» de
la hoja Sonido): el dispositivo por `hw:` (no plughw), elegido por NOMBRE/id de la tarjeta (el convertidor USB primero si esta; avisar si no esta);
24 bits (S32_LE o S24_3LE, lo que de la tarjeta), 44 100 Hz FIJOS; lo que no venga a 44,1 kHz se convierte dentro de la rocola con el sinc de
alta calidad que ya existe (SinPausa.cs RemuestreoContinuo); el flujo SIEMPRE ABIERTO (silencio entre canciones, con Spotify, con videos; 0,5 s de
ceros al abrir); el volumen del dueno DIGITAL en dB, en coma flotante, antes de cuantizar (botones de atras: 1 dB por toque; el control de la
tarjeta, si existe, una vez en 0 dB); una proteccion en 0 dBFS que no deberia actuar nunca y que, si actua, se cuenta y se apunta; cuantizacion
final una sola vez. Los VIDEOS (decision D11) salen por el mismo camino sin reabrir nada y con su ganancia fija medida al mismo nivel T (no por la
perilla de mpv). Spotify ya entra por la rocola (rocola-pulso → anillo).

Herramienta para MEDIR EL CONVERTIDOR (D12): tonos de 1 kHz a 0, -3, -6, -10 y -20 dBFS por la salida elegida, grabados por la entrada de linea de
la placa (un cable RCA a la entrada azul), con su distorsion (THD+N) y el nivel donde deja de recortar; propone el techo C. Medidas publicadas de
un PROZOR (GoldenSound): 5,4 % THD a 0 dBFS, recorta hasta unos -10 dBFS; lleva CS8416 + CS4344 (~1 Vrms).

## 5. Spotify y lo que no se puede medir antes

Spotify la primera vez (D4): ganancia FIJA estimada (de lo ya medido de Spotify: mediana de su L y TP con margen), sin el nivelado en vivo de 30 s;
desde la segunda vez, la medida exacta. Revisar si Soloist ya entrega las canciones normalizadas por Spotify (dispersion de las L medidas). Una
cancion tuya sin medir se mide al entrar a la cola (decodificar en float es ~500x tiempo real); si no da tiempo, una estimacion conservadora de las
tablas viejas, fija toda la cancion.

## 6. Comparar (decide el dueno)

Herramienta ciega en Ctrl+F4 → Sonido: alterna cadena actual / nueva por tramos sin decir cual, IGUALADAS EN NIVEL a 0,1 dB (sonoridad medida de la
salida); voto por tramo; modo ABX de 16 intentos (12 o mas = se oye). Medidas: dispersion de LUFS de salida en una lista (meta ≤ 0,5 LU), cero
picos sobre el techo, prueba de ganancia constante (ruido rosa con escalones de ±10 dB: la ganancia por bloque de 10 ms constante a ±0,05 dB), CPU
en el A4. Las nuevas reemplazan a las actuales solo si el dueno las prefiere a ciegas (en casa la A, en el billar la B) y pasan las medidas.

## 7. Decisiones del dueno (todas las recomendadas)

D1 T = -18 LUFS · D2 las que no caben quedan mas bajas · D3 una ganancia por disco en pistas seguidas · D4 Spotify 1.a vez fija estimada · D5 noche
igual (rampa de una hora) · D6 billar mono completo · D7 bajo virtual fijo: decide la prueba ciega · D8 tono parejo por cancion: decide la prueba
ciega · D9 agudos y huecos (A): decide la prueba ciega · D10 la salida nueva tambien para la cadena actual · D11 los videos por la rocola · D12 medir
el PROZOR primero · D13 botones de volumen a 1 dB por toque.

## 8. Reparto (agentes Opus) y rangos de ganchos

| Parte | Archivos nuevos (RocolaOs/) | Ganchos |
|---|---|---|
| Salida nueva, tarjeta USB por nombre, volumen digital, videos por la rocola, medir el convertidor | RocolaOs.SalidaNueva*.cs | g440-g459 |
| Medida nueva (float, BS.1770, TP 4x, arreglos fijos), ganancia, cadena A, Spotify 1.a vez, marco comun de las cadenas | RocolaOs.CadenaNueva*.cs, RocolaOs.Medida*.cs | g460-g479 |
| Piezas de la cadena B (mono, paso alto, curva del billar, bajo virtual, afinacion de varios puntos) | RocolaOs.Billar2*.cs | g480-g489 |
| Comparacion ciega, ABX y medidas (despues) | RocolaOs.Compara*.cs | g490-g499 |

### 8.1 El contrato de las piezas (marco comun; RocolaOs/RocolaOs.CadenaNuevaPieza.cs) — lo siguen las piezas de la B

- UNA PIEZA es un `ISampleProvider` de NAudio 3 (como las etapas de hoy: `Read(Span<float>)` con `Puente.Lee` y `Read(float[], int, int)`), en
  coma flotante, DOS canales, a la tasa de la cancion, armada con sus parametros FIJOS antes de sonar (nada que siga a la musica). SIN RETARDO:
  cada cuadro sale en su sitio (si necesita lo que viene, lee por delante, como el grave en mono de hoy). Y ademas `IRocolaOsPieza`:
  `void Sigue(IRocolaOsPieza anterior)` para el DISCO CONTINUO: la misma pieza (mismo tipo, mismo puesto en la receta) de la cancion que acaba
  entera; se llama en el hilo de la pantalla antes de la primera lectura y la pieza la toma en su primera lectura (hilo del sonido) solo si
  cuadra (tasa, canales, parametros), como `Sigue/Hereda` de `GraveMono` o `EcualizadorDueno`. `RocolaOsPiezaDePaso` es la identidad.
- LA RECETA `RocolaOsReceta`: `Cadena` ('A'/'B'), `Ruta`, `Tasa`, `Midiendo` (true en la medida: hilo de fondo, NADA del estado de XP),
  `Medida` (`RocolaOsMedidaNueva`: Lufs, TpDb, PicoDb, Lra, Tercios, arreglos), los arreglos fijos ya decididos, `GananciaDb`, y `Piezas`
  (cada pieza se anota en orden con `r.Anota(p)`).
- LA B: el agente del billar asigna, en el `[ModuleInitializer]` de su archivo, `RocolaOsCadenaB.Arma = (receta, entrada) => salida` y
  `RocolaOsCadenaB.Huella = () => "texto corto con sus parametros"`. `entrada` es lo que sale de los arreglos fijos (canal mudo copiado,
  invertido volteado, continua y zumbido quitados); `salida` va al ecualizador del dueno (memoria del billar), la ganancia, la noche y la salida,
  que pone el marco. Sus piezas: mono (L+R)/2, el paso alto, la curva del billar, el bajo virtual fijo... cada una `IRocolaOsPieza` y anotada.
  `Arma` corre en el hilo de la pantalla o en el de la medida (`r.Midiendo`): nada pesado y, midiendo, nada de XP (lo suyo, de una foto).
  Mientras `Arma` sea null la B lleva una pieza de paso. Si `Huella` cambia, lo medido con la B se vuelve a medir. La medida de la B (L, TP,
  tercios) la hace el marco pasando la cancion por `Arma` con `Midiendo = true`.

### 8.2 Las piezas de la B (agente del billar; detalle, numeros y pruebas en CADENA_NUEVA_B.md) — HECHAS en su rama, sin oir

- `RocolaOsCadenaB.Arma` y `.Huella` los pone `RocolaOs.Billar2.cs`. `Arma` devuelve UNA pieza (`RocolaOsBillar2Tramo`, anotada): mono
  (L+R)/2 (la ley de -6 dB: la ganancia se mide despues; no sube picos) -> paso alto Butterworth de 24 dB/oct en `billar_paso_alto=` (80 Hz)
  -> curva del billar (objetivo plano hasta 1 kHz y -0,75 dB/oct, afinacion de 1 a 8 puntos, claridad -2 dB en 315 Hz y +2 en 2,8 kHz; de -9 a
  +3 dB), paso alto y curva en UN SOLO FIR DE FASE LINEAL (por FFT, lee 50 ms por delante, sin retardo) -> bajo virtual fijo (|x| del grave que
  se quita, homogeneo de grado 1; `billar_bajo_virtual=0`, apagado). Nada sigue a la senal (ganancia constante medida: 0,000000 dB). No voltea:
  los arreglos del marco ya voltearon el invertido. Midiendo: de dia, sin nada de XP. Huella: sin la noche.
- LA NOCHE EN LA B: el corte de noche (`noche_corte=`) va DENTRO del paso alto del tramo, en la misma curva (el mayor de los dos, con la mezcla
  `GraveMono.NocheMezcla`). **El marco NO debe poner `GraveMono.DeNoche` despues de la ganancia en la B** (serian dos filtros en serie); los
  graves de noche (120 Hz) y `FactorNoche` si.
- EL DISCO CONTINUO: `Sigue` llamado AL PREPARAR EL RELEVO (antes de que acabe la de antes) da el MODO EXACTO: la de antes lee del origen de la
  siguiente sus primeros 50 ms, sale con ellos y se los pasa (el cambio de pista sale cuadro a cuadro igual que las dos pegadas). Llamado tarde,
  el empalme de siempre: sin escalon, pero la cola de la de antes (50 ms) deja pasar grave y puede chasquear. Ninguna etapa de delante de la
  pieza debe leer por delante (`Cebado`); si algo mas leyera la siguiente antes de que suene, `ExactoAlFinal = false`.
- La hojita «Billar» de Ctrl+F4 (afinacion de varios puntos con el ruido por bandas EN MONO, la curva dibujada, los mandos) sale con
  `cadena_nueva=1` o `billar_nuevo=1`. El ruido por bandas suena por `CreaWaveOut` (como la prueba de bocinas de XP): con la salida nueva
  siempre abierta hace falta un camino suyo (agente de la salida). HECHO (28-11-2026, agente de la salida): con la salida nueva abierta va por
  `SalidaNueva.EmpiezaPrueba` (sola, en coma flotante, ganancia 1, con el volumen del dueno; se corta sola si empieza algo pedido); sin ella,
  `CreaWaveOut` como antes (CADENA_NUEVA_salida.md, «Las pruebas de sonido por el mismo flujo»).
- Pruebas: `Pruebas/RocolaOs/billar-nuevo/prueba.sh`, 86 de 86 en NativeAOT (respuesta, fase lineal, ganancia constante, bajo virtual
  homogeneo y sin aliasing, disco continuo, afinacion, guardar y leer, la hojita); 0,24-0,50 % de un nucleo aqui.

### 8.3 El marco, la medida nueva y la cadena A (agente del marco; detalle, numeros y pruebas en CADENA_NUEVA_A.md) — HECHOS, sin oir

- Funciones `cadena_nueva` (APAGADA; cual suena, en vivo desde la siguiente cancion: Ctrl+F4 -> Cadena; con el modo billar guardado, la B) y
  `medida_nueva` (encendida: solo mide, y solo con la nueva puesta o `RocolaOsMedidaTrabajo.Pedida`). Claves `nivel_lufs=-18`, `techo_dbtp=-1`,
  `agudos_mp3=0`, `tono_parejo=0`. Ganchos g460 (ArmaCadena), g461 (SigueA: el disco continuo, al PREPARAR el relevo, pieza con pieza del mismo
  tipo y orden) y g462 (OpenAudio: el MP3 en coma flotante). `ganchos.py` TODO BIEN.
- El MP3: libmpg123 `ENC_FLOAT_32` (NLayer en coma flotante sin ella), sin recorte; sin huecos con LAME, iTunSMPB y VBRI en MPEG-1/2/2.5.
- La medida: la cancion entera por la cadena (A, o B por `RocolaOsCadenaB.Arma` con `Midiendo`) a ganancia 1 sin el EQ del dueno: BS.1770-4,
  pico real 4x, LRA, pico de muestra, 30 tercios y los arreglos fijos (mudo, invertido, continua; el zumbido de XP). `rocola_medida_nueva.txt`
  con el sello del archivo. Al entrar a la cola, de fondo (nice 19, las mas pedidas primero) y en vivo (Spotify; o la que entro sin tiempo).
- La ganancia: `min(T - L', C - TP')` con el EQ del dueno y el tono parejo estimados por el espectro; los discos en racha, una del disco; sin
  medida, la estimacion conservadora de XP; Spotify la 1.a vez fija estimada y sin el nivelado en vivo; la sustitucion con la de Spotify o la
  de tu MP3. El modo noche: `FactorNoche` en la ganancia y los graves de noche (`SalaLocal`); el corte de 80 Hz (`GraveMono.DeNoche`) solo en la
  A: en la B va dentro de su paso alto (§8.2).
- Las piezas de la A y la B juntas en esta rama (la del billar, 9526e98, juntada): escena con la rocola de verdad y la tarjeta con reloj, A y B
  a -18,0 LUFS (ebur128 de ffmpeg) sin pasar -1 dBTP; ganancia constante (escalones de +-10 dB: 0,002 dB de vaiven en la A; la de hoy, 2,5).
  `Pruebas/RocolaOs/cadena-nueva/prueba.sh`.
- Para la salida nueva: las cadenas nuevas entregan float estereo a la tasa de la cancion en `CadenaCancion.Salida` (con el fundido de XP al
  final), sin limitador: la proteccion de 0 dBFS es de la salida.

Estado: EN CURSO desde el 27-11-2026. Nada probado en el A4 ni oido.

- Salida nueva (g440-g445): HECHA el 27-11-2026 y juntada con la A y la B el 28-11-2026, en su rama, sin publicar (CADENA_NUEVA_salida.md): la
  funcion «salida_nueva» (apagada de fabrica; se enciende en Ctrl+F4 -> Sonido con «¿Se oye bien?» 15 s), la tarjeta por hw: y por su nombre (la
  USB primero), siempre abierta con ceros (0,5 s al abrir), S32_LE de 24 bits a 44 100 Hz fijos, el volumen del dueno digital a 1 dB por toque,
  la proteccion de 0 dBFS contada, una sola cuantizacion TPDF, los videos por la rocola (tuberia del «file» de alsa-lib, ganancia fija medida con
  ffmpeg ebur128, noche como la musica), la medida del convertidor (Ctrl+F4 y rocola-mide-dac) y las pruebas de sonido por el mismo flujo
  (SalidaNueva.EmpiezaPrueba; el ruido por bandas del billar ya va por ahi; «la musica manda»: se cortan si empieza algo pedido). LA CONVERSION DE
  FRECUENCIA ES LA DE LA SALIDA, SIN LIMITADOR: con ella XP no convierte (g441-g443: ni `frecuencia_salida=`; g445: el relevo sin pausa solo con el
  mismo formato), porque su `ConvierteSalida` pone su limitador de pico real detras; la cadena (la de hoy, la A o la B) sale a la frecuencia de la
  cancion y la fuente del motor la lleva a 44,1 kHz con el mismo sinc, con solo la proteccion detras. Guiones cambiados: rocola-tarjeta,
  rocola-sonido y rocola-mide-dac nuevo (piden la compilacion rapida del sistema). Prueba Pruebas/RocolaOs/salida-nueva (JIT y NativeAOT). Nada en
  el A4, ni con el PO100 ni con el PROZOR de verdad.

## La cadena vieja borrada (28-11-2026)

Lo que pidio el dueno el 28-11-2026: «Elimina la cadena de sonido anterior y tambien el modo billar anterior, yo se que esta cadena de sonido
nueva sera mejor» y, el mismo dia, «Sobre las cadenas de audio viejas elimina todo de ellas, que no quede rastro». Ya no es ponerlas en gris:
se BORRAN de rocola-xp (tambien de Codigo/) la cadena de XP, el modo billar viejo, su repaso de fondo, sus mandos de Ctrl+F3, sus claves, sus
datos y sus pruebas, y la salida de XP (plughw, abrir y cerrar). Se queda, como parte de la cadena nueva, lo que la nueva usa. Sin ROCOLA_OS
tampoco habra cadena de XP: la rocola usara la nueva siempre (la regla «sin ROCOLA_OS = XP tal cual» deja de valer para el sonido; lo demas de
XP no cambia). La rocola de Windows XP (Rocola/) NO se toca.

Se hace en DOS FASES para no chocar con los agentes que trabajan a la vez en la cadena nueva (fallos g464-g479, medida g510-g519, salida y nivel
g530-g539, bajo virtual g540-g544): la FASE 1 (hecha) deja la nueva como la unica con ROCOLA_OS=1 y aparta lo que ya nadie lee; la FASE 2
(cuando el coordinador junte a los demas) borra de verdad, mueve la base de los ganchos y rehace las pruebas.

### Fase 1: lo hecho (en la rama del agente, sin publicar)

| que | donde |
|---|---|
| Una funcion de Rocola OS puede ser `Siempre`: con ROCOLA_OS=1 va siempre y su clave se ignora (su descripcion lo dice); con una lista, si la nombra | `RocolaOs/RocolaOs.cs` (`RocolaOsFuncion.Siempre`, `Decide`, `Pedida`, `Registra`) |
| `cadena_nueva` Siempre (de fabrica encendida): con ROCOLA_OS=1 es la UNICA cadena (la A; con el modo billar guardado, la B); `RocolaOsCadenasNuevas.Suena` ya no lee la clave ni tiene `Forzada` | `RocolaOs.CadenaNueva.cs` |
| `salida_nueva` Siempre (de fabrica encendida); ya no hay «Encender (prueba de 15 s)» ni «¿Se oye bien?»: el boton dice «Siempre encendida» en gris; una prueba de encenderla o apagarla que quedara en `rocola_salida_prueba.txt` se borra sin preguntar; elegir la TARJETA (con su «¿Se oye bien?») se queda | `RocolaOs.SalidaNueva.cs`, `RocolaOs.SalidaNuevaHoja.cs`, `RocolaOs.Salida.cs` |
| LA SALIDA SE RESPALDA SOLA: ya no se rinde al camino de XP (`Rendida` se queda en false). Si la elegida no abre por `hw:`, prueba la misma por `plughw:` (ALSA convierte), la del lanzador (`ROCOLA_ALSA`: el plughw de rocola-tarjeta; en las pruebas la tarjeta con reloj o «null») y `default`, siempre con su motor, su sinc, el volumen del dueno y la proteccion; lo dice en la bitacora («RESPALDO: ...») y en la hoja (en ambar). Si nada abre, espera y lo vuelve a intentar cada segundo. Con una salida sin reloj (el «null» de las pruebas) el motor va al ritmo del reloj (`AlRitmo`), sin escribir sin parar | `RocolaOs.SalidaNuevaTarjetas.cs` (`AbreLaTarjeta`, `Respaldo`), `RocolaOs.SalidaNuevaMotor.cs` (`Bucle`, `AlRitmo`) |
| La hoja «Cadena» de Ctrl+F4 ya no elige: dice cual va (la A, o la B por el modo billar de Ctrl+F3) | `RocolaOs.CadenaNuevaHoja.cs` |
| La hojita «Billar» de Ctrl+F4 siempre a la vista con ROCOLA_OS (siete pestanas: van mas angostas, d33b952; los clics de las pruebas siguen cayendo en su pestana: Imagen 500, Sonido 606, Billar 818, Archivos 924) | `RocolaOs.Billar2Hoja.cs` |
| `spotify_nivela`, `spotify_eq` y `spotify_brillo` (de la cadena de XP) ya no van con ROCOLA_OS=1 (`SoloEnLaLista`: solo con una lista de pruebas que las nombre); la tabla de los niveles de Spotify se carga SOLO PARA LEER (`RocolaOsSpotifyNivela.CargaParaLeer`): la cadena nueva la usa de respaldo para la ganancia fija estimada de Spotify la 1.a vez hasta tener 5 medidas suyas | `RocolaOs.SpotifyNivela.cs`, `RocolaOs.SpotifyEq.cs` |
| Gancho g550 (`Codigo/Form1.Sonido.cs:901`, MeasureFile): con Rocola OS no se junta material para la IA (la cosecha) | `RocolaOs.CadenaVieja.cs` (`RocolaOsCosechaIa`), `GANCHOS.tsv` |
| LOS DATOS VIEJOS QUE YA NADIE LEE, A LA PAPELERA de Archivos de Ctrl+F4 (se vacia sola a los 30 dias; se pueden devolver), una vez por lista (`rocola_cadena_vieja.txt`, `papelera=N`), 3 s despues de arrancar (para no cruzarse con lo que XP aparta al arrancar); un archivo que ya no esta no cuenta como fallo. El MATERIAL DE LA IA (hasta 24 GB, en el disco de la rocola: es derivado y no cabe en la papelera de datos.img) se BORRA (decision (4) del 28-11-2026, «elimina todo de la IA»): solo `rocola_ia_datos.bin`, `.idx` y `.generos.tsv`; las miniaturas y el respaldo de esa misma carpeta (`ROCOLA_IA_DATOS`) no se tocan. Lo llama el Arranca de `cadena_nueva` | `RocolaOs.CadenaVieja.cs` |
| El importador de XP ya no trae ningun modelo de IA (IAS/ ni sueltos), ni `rocola_ia_hechas.txt`, `rocola_billar_nivel.txt` ni `rocola_billar_bitacora.txt` (la carpeta de XP del disco de Windows se sigue solo leyendo) | `Nativo/ImportaXp.cs` (`Tablas`, `NombreModelo`) |
| rocola-tarjeta y rocola-sonido: la USB primero y la tarjeta guardada por su nombre SIEMPRE (salvo con Rocola OS apagado de emergencia, `rocola_os_apagado`); `salida_nueva=` ya no se mira. Piden la compilacion rapida del sistema | `sistema/board/rocola/rootfs_overlay/usr/bin/rocola-tarjeta`, `rocola-sonido` |

La lista 1 de la papelera (fase 1; solo lo que la cadena nueva ya no lee): `rocola_billar_nivel.txt` y `rocola_billar_nivel.antes-2026-11-18.txt`
(el volumen parejo del billar), `rocola_billar_bitacora.txt` y `.1` (la bitacora del billar), `rocola_spotify_eq.txt` (spotify_eq y
spotify_brillo), `IAS/rocola_eq_ia.bin` (la IA del EQ: «a la medida» y el EQ automatico) e `IAS/rocola_ia_genero_*.bin` (el DSEE por genero,
quitado el 18-11-2026) y, con la decision (4), TODOS los modelos de IA (`IAS/rocola_*.bin` -tambien `rocola_ia.bin`, el del DSEE, y la candidata
`rocola_ia.candidata.bin`-, sus `.anterior-N`, los sueltos de la carpeta de datos que XP aun no paso a IAS/), `rocola_ia_hechas.txt` y la carpeta
`IAS` si queda vacia. Sin `rocola_ia.bin`, el DSEE de `agudos_mp3` usa su CURVA FIJA (`EnvolventeClasica` de `SpectralTap`, Codigo/Form1.Sonido.cs:
`if (!((Red ?? NeuralEnv).Loaded && RegenNeural(...)) && !EnvolventeClasica(...))`; existe y funciona sola: es lo que hace sin modelo) desde el
siguiente arranque (en la sesion del primer arranque el modelo ya estaba cargado en memoria). BORRADO del disco: `rocola_ia_datos.bin`, `.idx` y
`.generos.tsv`. NO van todavia (la nueva aun los lee hasta que la fase 2 los porte, abajo): `rocola_volumen.txt`, `rocola_eq.txt`,
`rocola_sonoridad.txt`, `rocola_fuentes.txt`, `rocola_afondo.txt`, `rocola_calidad.txt` y `rocola_spotify_niveles.txt`.

Lo que en la fase 1 aun corre aunque es de la cadena vieja, porque la nueva todavia necesita lo que mide (se va en la fase 2): el REPASO DE XP
(`StartPreScan`: la primera tanda, `MeasureFile` -la estimacion K-RMS, la huella de tono de 8 bandas y el corte de agudos-, y la segunda,
`TandaIntegrada` -algoritmos 5 a 7: BS.1770, P90, LRA, pre-eco, el mapa de silencios, el inicio y el fin utiles y el zumbido-). Sin ROCOLA_OS (o
con una lista que no nombre `cadena_nueva`), la cadena de XP sigue armandose hasta la fase 2. Los mandos de Ctrl+F3 de la cadena vieja siguen a
la vista (con ROCOLA_OS=1 no hacen nada): se QUITAN en la fase 2 (no se ponen en gris).

### El inventario: lo que se BORRA en la fase 2

**Codigo/, archivos enteros** (la cadena de XP y el modo billar viejo; unas 5 700 lineas): `AfinarLocal.cs` (salvo `Generador`/`PruebaBanda`, que
usan `RocolaOs.Billar2Bandas.cs` y `RocolaOs.SalidaNuevaMide.cs`: pasan a RocolaOs/), `AsperezaDinamica.cs`, `AtaqueClaro.cs`,
`BitacoraBillar.cs`, `BomboSinHundir.cs`, `CadenaBillar.cs`, `CompararCiegas.cs`, `DiarioTablas.cs`, `Eses.cs`, `EtapaPorCuadros.cs`,
`LoQueSuena.cs`, `LocalAuto.cs` (salvo el campo `localAuto`/`local_auto=`, que con la nueva es «el modo billar»: elige la B), `NivelDisco.cs`
(salvo `RachaDeDisco`, que usa `RocolaOs.CadenaNuevaGanancia.cs`), `PicoReal.cs` (el limitador y el detector de XP), `PreEco.cs`,
`PresenciaSala.cs`, `Realce.cs`, `RetumbeDinamico.cs`, `Siseo.cs`, `SubirTodo.cs`, `VolumenParejo.cs`, `VolumenWindows.cs` (el 100 % lo pone la
salida nueva una vez, y el lanzador), `VozGolpeYRetumbe.cs`.

**Codigo/, archivos que se PARTEN** (se va lo de la cadena vieja; se queda lo dicho):

| archivo | se va | se queda (lo usa la nueva o no es del sonido) |
|---|---|---|
| `Form1.Sonido.cs` | el bajo psicoacustico y el DSEE de XP (`BassBaseNow`, `BassFactorFor`, `DseeDe`, `ExcitePara`, `IaMejoradaPara`...), las tablas de sonoridad (`LoudFile`, `EqFile`, `ReadLoudCache*`, `LoudTier*`, `NormGainFor`, `FinalizeLoudMeasure`, `CierraSonoridad`), `MeasureFile` entero (con la cosecha), el cuerpo de XP de `ArmaCadena` (todas sus etapas, `LevelTap`, la medida en vivo de XP, `curTap`), `FrecuenciaSalidaValida`/`AFrecuenciaDeLaTarjeta`/`CalientaFrecuenciaSalida` (la salida nueva va a 44,1 kHz fijos), `ApplyNormNow` y lo que solo la llama | el modo noche entero (`NocheDb`... `AvanzaModoNoche`, `FactorNoche`, `NocheCorteHz`, `GravesNocheDe`, `FactorVideoNoche`, `PruebaNoche*`), `PlayTrack`/`StartOpenedTrack` (sin `curTap`), `ArmaCadena` reducida a armar la nueva (o su respaldo «nueva minima» del agente de los fallos), `OpenAudio` (con g462: el MP3 en coma flotante; lo demas, `FileAudioSource`), `BuildCleanMp3`, lo de incompatibles, los bloques del espectro para lo que se ve (`EnqueueLevel`/`ConsumeLevels`/`ReportAudioBlock`), `ComoEstereo`, la aurora y el estado de la pantalla (no son del sonido) |
| `Form1.Datos.cs` | las claves de la cadena vieja (abajo) al leer y guardar `rocola_config.txt`, la carga y el guardado de `rocola_volumen/eq/sonoridad/fuentes/afondo/ia_hechas`, `DeclipVale`, el EQ automatico, el respaldo de esas tablas | lo demas de la configuracion, el estado, las estadisticas, los botones, la noche |
| `Form1.Biblioteca.cs`, `PlanBiblioteca.cs`, `Optimizaciones.cs` | el repaso (`StartPreScan`, `TandaPorMedir`, `CarrilesPara`, `RevisaCarriles`, `TurnoAnalisis`, `MeasureFileResponsive`, `TrabajoMedida`, `AudioFftPlan`, `MarkIaDone`, `MarkDeepDone`, `EscribeInformeCalidad`/`rocola_calidad.txt`) | el escaneo de la biblioteca y el de las duraciones (`StartDurScan`, `rocola_duracion.txt`: de ahi salen las duraciones, no del repaso), `LecturaBiblioteca`, las miniaturas, los tintes, el GC en baja latencia |
| `Form1.Ia.cs` | ENTERO (decision (4): «elimina todo de la IA»): la cosecha y su material (`IaDataFile`, `IaIndexFile`, `GenerosIa`, `iaDone`, `IaPasadas*`, `IaBudgetFull`, `IaInfoText`), la red (`RedChica`), el modelo del DSEE (`NeuralEnv`), la IA del EQ (`EqNet`), el DSEE por genero (`ModeloDseePara`, `dseeGeneros`, `CargaModelosPorGenero`), los generos interpretados para la IA | nada (de `SpectralTap` se quita la rama de la red: `Red`, `RegenNeural`, `iaIn/iaOut`; queda la curva fija `EnvolventeClasica`) |
| `Sonoridad.cs` | `SonoridadIntegrada`, `GananciaAlLimite`, `TandaIntegrada`, `MideIntegrada*`, `DisposicionBs1770` (mas de dos canales), la tabla `rocola_sonoridad.txt` | lo minimo de BS.1770 que usan `RocolaOs.Medida.cs` y `RocolaOs.CalidadFuente.cs` (los filtros K `Estante`/`PasoAlto`, `Potencia`, `Lkfs`, las puertas) y `PicosBloques` si la medida nueva hace el mapa de silencios con el |
| `GraveMono.cs` | el grave en mono, S3, el estrecho, el subgrave de XP | el corte del grave de noche (`GraveMono.DeNoche`, `NocheMezcla`: la A y el paso alto de la B) |
| `SalaLocal.cs` | el local (subgrave, estereo, claridad, partes suaves, balance, graves y agudos del local) | los graves de noche (el estante de 120 Hz, `GravesNocheDb`) y la prueba de bocinas (`PruebaBocinas`, `PruebaModo`) |
| `ArreglosGrabacion.cs` | `ArreglaGrabacion` (canal mudo y continua dinamicos de XP), los interruptores `canal_mudo=`/`quita_continua=`/`quita_zumbido=`, `ZumbidoDe` (lo da la medida nueva) | nada (los arreglos fijos son de `RocolaOs.CadenaNuevaPiezas.cs`) |
| `Zumbido.cs` | — | `MedidorZumbido` (pasa a la medida nueva) y `QuitaZumbido` (la nueva la usa) |
| `AudioControles.cs`, `Form1.SinPausa.cs`, `SinPausa.cs` | `FuenteOriginal`, `LevelTap`, `ConvierteSalida` y el limitador de la conversion de XP, lo de `CadenaCancion` que solo era de XP (`Margen`, sus taps) | `FormatoAudio`, `WavDirecto`, `AudioRamp`, el relevo sin pausa (`Encadenado`, `Relevo`, `Cierre`), `RemuestreoContinuo` y su tabla (los usa la salida nueva), `CadenaCancion` (lo que el marco usa) |
| `SinSilencios.cs`, `RellenoMp3.cs`, `Mp3Ligero.cs`, `FlotanteNLayer.cs`, `CancionEnMemoria.cs`, `AperturaAudio.cs`, `NoEsMp3.cs`, `Pcm16Directo.cs`, `BombaSonido.cs`, `SalidaSonido.cs`, `SalidaPropia.cs`, `EcualizadorDueno.cs`, `Form1.EcualizadorDueno.cs`, `FuentesMedidas.cs` | de `FuentesMedidas.cs`: `FuenteMedida`, `rocola_fuentes.txt`, `PublicaMedidaDeFuente`... (los sellos de las tablas de XP); de los del ecualizador: el margen E3 (`PreganCancionDb`: la nueva no tiene preganancia); de `SalidaSonido.cs`: lo de la salida de Windows (`TextoSalida`) | saltar los silencios y `FuenteSinRelleno` (sin huecos), el lector ligero, NLayer en coma flotante, el calentador, la apertura de fondo, `NoEsMp3`, la bomba del hilo de la musica (la usa Spotify), lo que XP hace cuando falla el aparato (la nueva lanza ENODEV y XP espera y retoma), `WaveOutPropio` como la cara de XP de la salida nueva, el ecualizador del dueno con sus dos memorias y «Sin ecualizador» |
| `Form1.Ajustes.cs`, `AjustesVivos.cs` | de la pagina de Sonido de Ctrl+F3 (lineas ~677-1860) todo lo de la cadena vieja (abajo); `TextoSalida` | la pagina de Sonido reducida (abajo), el asistente de botones, lo demas de Ctrl+F3 |
| `Form1.Video.cs`, `Form1.cs` | `VideoVolumeFor` y lo de la perilla de XP (`normTarget`, `videoVol`, `videoAuto`, `VideoBase`, `MasterLin`): los videos van por la rocola con su ganancia medida (si aun no se midieron, una fija conservadora); `ApplyBassAuto` (g431) | lo demas del video; mpv al 100 |

**Nativo/ y Plataforma/**: `Nativo/SalidaAlsa.cs` pierde su camino directo a ALSA (plughw, abrir y cerrar): `Abre` siempre da una fuente del
motor (los respaldos los hace el motor); `Nativo/DescompresorMp3.cs` (el MP3 de XP a 16 bits con recorte) se va si nada mas lo usa (con g462
siempre puesto solo lo usaria el repaso de XP, que se va; los WAV van por `FileAudioSource`); `Plataforma/VolumenTeclas.cs` pierde el 2 % por
amixer (los botones son el volumen digital de la salida nueva).

**RocolaOs/**: se van `RocolaOs.SpotifyNivela.cs` (con `rocola_spotify_niveles.txt`, cuando la medida nueva de Spotify o la estimacion de P10 lo
sustituya), `RocolaOs.SpotifyEq.cs`, `RocolaOs.NocheVideo.cs` (el filtro de noche de mpv: los videos van por la rocola con la noche del motor),
lo de `RocolaOs.Calidad.cs` que arma la sombra en la cadena de XP (g61, g62, g432-g437) y el nivel de la sombra con las tablas de XP; de
`RocolaOs.CadenaNueva*.cs`, `Medida*.cs` y `SalidaNueva*.cs`: lo que habla de «la de hoy», `Rendida`, `PruebaSalidaNueva`, `salida_nueva_videos=0`
(mpv directo), las claves `cadena_nueva`, `salida_nueva` y `billar_nuevo` (o se quedan declaradas e ignoradas un tiempo). `RocolaOs.CadenaVieja.cs`
se queda (la lista 2 de la papelera). Ganchos que se van con lo que tocaban: g01-g05 (la cosecha y su material), g23, g24, g61, g62, g102, g111,
g250-g254, g260/g261 (R1 en el lector de XP: R1 va en el descompresor nuevo), g430-g437, g441-g443, g445, g550; se rehacen en la base nueva o se
quedan: g13, g110, g112, g113, g235, g440, g444, g460-g463.

**TODA LA IA** (decision (4) del 28-11-2026: «elimina todo de la IA, al igual que lo de recolectar datos para entrenar IA»; se suma a lo de
arriba): en Codigo/ `Form1.Ia.cs` entero, la rama de la red de `SpectralTap` (Form1.Sonido.cs), lo de los modelos en `Form1.Datos.cs`
(`NombreCarpetaIas`, `CarpetaIas`, `OrdenaIas`, `RutaLectura` de los .bin, `PrefijoDseeGenero`), la carga en `Form1.cs` (`NeuralEnv.TryLoad`,
`EqNet`), los textos de los modelos en Ctrl+F3 (la hoja «Mejoras con IA» entera, que ya se va arriba, y «Juntar material para la IA»); el EQ
automatico con IA, I1 (a la medida), I2 (siseo), I3 (por genero, ya quitado el 18-11-2026); la cosecha (`MeasureFile`, ya en el repaso); los
ganchos g01-g05 y g550. En Nativo/: `DatosGrandes.cs` deja de hablar del material de la IA (`ReservaBytes` de la cosecha, la parada con menos
de 256 MB) y se queda solo para las miniaturas y el respaldo (la variable del lanzador `ROCOLA_IA_DATOS` y la carpeta `/rocola/disco/rocola-os/
ia-xp` conservan su nombre por las miniaturas; si se renombra, el lanzador `sistema/board/rocola/rootfs_overlay/usr/bin/rocola` y una mudanza en
el mismo disco); `ImportaXp.cs` ya no trae modelos (hecho en la fase 1). EntrenaIa, IaNueva, MaterialIa y CortesIa (la candidata y su
comparacion a ciegas) eran del programa retirado (`sistema/rocola/Motor`, rocola-consola): en rocola-xp no estan; si se quiere, `sistema/rocola/
Motor` y `sistema/rocola/Consola` (solo de referencia desde el 14-11-2026) pierden tambien esos archivos y los de su cadena (lo decide el
coordinador: rocola-xp todavia toma de ahi `Gl.cs`, `Kms.cs` y `Botones.cs`; alli estan `EntrenaIa.cs`, `IaNueva.cs`, `MaterialIa.cs`,
`CortesIa.cs`). La carpeta `ia/` de la raiz (los guiones para entrenar en otra PC) es de la rocola de Windows XP (Rocola/): NO se toca. Claves:
`ia_datos=`, `ia_datos_mb=`, `dsee_genero=`, `a_la_medida=`, `quita_siseo=`. Pruebas: las de la IA de rocola-xp que haya (se buscan por
`rocola_ia`, `NeuralEnv`, `EqNet` en `Pruebas/`).

**Claves de configuracion** que se van: de `rocola_config.txt` (XP) `normalizar=`, `nivel_objetivo=`, `nivel_fuerza=`, `video_vol=`,
`video_automatico=`, `eq_auto=`, `eq_automatico=`, `bajo=`, `bajo_automatico=`, `realce=`, `dsee=`, `dsee_forzar=`, `dsee_genero=`, `ia_datos=`,
`ia_datos_mb=`, `declip=`, `a_la_medida=`, `quita_siseo=`, `canal_mudo=`, `quita_continua=`, `estereo_auto=`, `quita_zumbido=`, `quita_preeco=`,
`suaviza_eses=`, `bombo_sin_hundir=`, `retumbe_dinamico=`, `ataque_claro=`, `aspereza_dinamica=`, `claridad_local=`, `partes_suaves=`,
`balance=`, `graves_local=`, `agudos_local=`, `presencia_sala=`, `corta_subgrave=`, `subgrave=`, `estereo_estrecho=`, `ancho_estereo=`,
`grave_mono=`, `tipo_local=`, `afinado_local=`, `afinado_ponderacion=`, `afinado_usar=`, `parejo_v2=`, `frecuencia_salida=`, y `relevo=` si solo
era de la salida de XP (se mira en la fase 2); de `rocola_os.txt`: `spotify_nivela=`, `spotify_eq=`, `spotify_brillo=`, `cadena_nueva=`,
`salida_nueva=`, `billar_nuevo=`, `salida_nueva_videos=`. Se quedan: `local_auto=` (el modo billar: la B), `eq_dueno=` y `eq_dueno_billar=`,
`noche*=`, `saltar_silencios=`, `fundido=`. La afinacion vieja de un punto (`afinado_local=`) se pasa UNA vez como punto 1 de la B si la B no tiene
ninguno (y se quita «Traer la de Ctrl+F3» de la hojita Billar). Al leer una configuracion vieja, las claves que se fueron se ignoran (y no se
vuelven a escribir).

**Ctrl+F3 -> Sonido** (se QUITAN, no van en gris): «Subir cada cancion hasta su limite», «Cuanto se sube cada cancion», «Videos y canciones aun sin
medir», «Volumen de los videos» (y su Auto), toda la tarjeta CALIDAD DEL SONIDO (EQ automatico, Graves, Realce, DSEE), las hojas «El local y sus
bocinas» (subgrave, estereo, claridad, partes suaves, balance, «Tarjeta a:» 0/44,1/48 kHz), «Tono y presencia» (graves y agudos del local, eses,
presencia), «Afinar el local con el celular» (las 8 barras, dBA/dBC, «Usar la afinacion»: la afinacion es la de Ctrl+F4 -> Billar), «Mejoras con
IA» (a la medida, siseo, los modelos), «Lo que suena ahora» («Escuchar sin mejoras», «Billar o fabrica», «Con o sin afinar», «Me gusta esta»,
canal mudo, continua, zumbido, pre-eco, estereo estrecho solo si hace falta: lo que suena ahora esta en Ctrl+F4 -> Cadena), «Voz, golpe y
retumbe», y de TU BIBLIOTECA «Repasar la biblioteca a fondo», «Juntar material para la IA» y el resumen de calidad (la ficha de calidad de la
medida nueva lo sustituye, agente de la medida). QUEDA la pagina de Sonido con: el modo noche (interruptor, cuanto se oye, «Probar» y su hoja
«Graves, corte y madrugada»), EL BILLAR (el interruptor «Modo billar», que elige la B, con su texto nuevo y «Ctrl+F4 -> Billar»; la prueba de
bocinas), «Ecualizador...» (su hoja entera: las dos memorias y «Sin ecualizador»; sin el renglon del margen), «Saltar silencios largos», el tipo de
disco, «Dejar como de fabrica» (solo lo que queda) y un renglon que manda a Ctrl+F4 -> Sonido y Cadena.

**Datos** (lista 2 de la papelera, en la fase 2, cuando la medida nueva ya de lo que la nueva leia de ellos): `rocola_volumen.txt`, `rocola_eq.txt`,
`rocola_sonoridad.txt`, `rocola_fuentes.txt`, `rocola_afondo.txt`, `rocola_ia_hechas.txt`, `rocola_calidad.txt`, `rocola_spotify_niveles.txt` y
sus copias de `respaldo/` (en el disco de la rocola: se apartan como el material de la IA). Lo que no quepa en el tope de la papelera (64 MB de
fabrica) se aparta en el disco como el material de la IA. Se queda `IAS/rocola_ia.bin`.

**Pruebas** que se van o cambian: `Pruebas/Windows/sonido.sh`, `difsonido.py` y `variantes.sh` (comparan el sonido de XP con la referencia
congelada: ya no hay sonido de XP que comparar), las escenas de `Pruebas/RocolaOs/spotify-xp` `nivela`, `speq` y las que dan por hecho el
nivelado de XP, `Pruebas/RocolaOs/noche-video` (el filtro de mpv), de `cadena-nueva` las escenas «hoy» y la comparacion con el limitador de hoy
(constante: 6,3 dB), de `salida-nueva` las partes `hoja` (encender con «¿Se oye bien?»), `rendida` (pasa a «respaldo»), `guiones` (la USB primero ya
no depende de `salida_nueva=1`), `sin` y `bitabit` (sin ROCOLA_OS tambien la salida nueva), de `andamio` y `pantalla` lo de «sin ROCOLA_OS ni
bitacora ni rocola_os.txt» para el sonido y el Tab de mas de la pestana Billar, de `billar-nuevo` la comprobacion de (818,54) «sin Billar»,
`salida-audio` (sus botones con la salida nueva siempre), `volumen` (amixer: pasa al volumen digital), `sustitucion` (la sombra en la cadena nueva)
y `huecos` (R1 en el descompresor nuevo). Las de la rocola de XP de Rocola/ (`billar18`, `billarparejo`, `compara-cadena`...) no se tocan.

### Los archivos de volumen y tono, uno por uno: ¿siguen sirviendo? (peticion del dueno del 28-11-2026)

«revisa que todos los archivos de volumenes y eso sigan siendo compatibles, o si no lo son, piensa si sirven de algo o simplemente requieren
alguna adaptacion». (a) = lo usa la nueva tal cual; (b) = sirve con una adaptacion; (c) = no sirve: a la papelera. Las tablas de XP las trae
`Nativo/ImportaXp.cs` de la rocola de XP (solo leyendo su carpeta) y despues las escribe el repaso de XP de rocola-xp; la medida nueva tiene la suya
(`rocola_medida_nueva.txt`, que manda siempre que exista para esa cancion y esa cadena).

| archivo (que trae) | veredicto | como se usa / la adaptacion |
|---|---|---|
| `rocola_sonoridad.txt`: la integrada BS.1770 (LKFS) del decodificado de 16 bits, el pico de muestra, P99, P90, LRA | (b) | ESTIMACION INICIAL de una cancion que la medida nueva aun no mide (ya lo hace `RocolaOsEstimaVieja`: L = su LKFS, TP = su pico + 3 dB, fija toda la cancion). Es la sonoridad de la cancion SIN la cadena: para la A casi igual (los graves al centro apenas la mueven); para la B (mono, paso alto, curva) se queda corta o larga 1-3 dB: por eso el margen. Mejora propuesta (la toca el agente de la medida, P10 «mejor estimacion de lo no medido», no se cambia aqui): para la B, sumarle a esa LKFS lo que la curva del billar le hace a una cancion media (de la mediana de las que ya tienen las dos medidas, A y B). P99, P90 y LRA: (c) (eran del «al limite» y del modo billar viejo) |
| `rocola_sonoridad.txt`: el mapa de silencios (algoritmo 3) | (a) | lo usa «Saltar los silencios largos» (`SinSilencios.MapaDe`) tal cual, para tus MP3 y para la nueva. Fase 2: la medida nueva saca el suyo y manda (punto 1 de abajo); el de XP queda de respaldo hasta que se mida |
| `rocola_sonoridad.txt`: inicio y fin utiles (algoritmo 6) | (a) | la frontera continua de un disco en la sustitucion invisible (`RocolaOsCalidadFronteraContinua`). Fase 2: del mapa de silencios nuevo |
| `rocola_sonoridad.txt`: el zumbido de 50/60 Hz (algoritmo 6) | (a) | el arreglo fijo del zumbido de la nueva (`ZumbidoDe` al medir y al armar). Fase 2: lo mide la medida nueva (`MedidorZumbido`) y el de XP queda de respaldo hasta que se mida |
| `rocola_sonoridad.txt`: el pre-eco (algoritmo 7) | (c) | era de R2 (QuitaPreEco, de la cadena vieja); la sustitucion ya no lo mira desde el 20-11-2026 |
| `rocola_volumen.txt` (`loudCache`): la estimacion K-RMS por tramos, y la duracion del repaso | (b) | la estimacion de lo no medido sin integrada (`RocolaOsEstimaVieja`: L = 2,32 + 20 log10 rms, +3 dBTP) y la regla de XP de los videos aun sin medir por ffmpeg (`VideoVolumeFor`). La duracion: las de verdad salen de `rocola_duracion.txt` (el escaneo rapido) |
| `rocola_eq.txt` (`eqCache`): la huella de tono de 8 bandas, el corte de agudos medido (`EqCut`/`EqCutLo`) y los recortes | (a)/(b) | el CORTE lo usa la sustitucion invisible tal cual (`RocolaOsCalidadMira`: «agudos cortados bajo 16 kHz»); la HUELLA la usa `tono_parejo` (opcional de la A, apagado) y la estimacion de lo que el tono parejo le hace a la ganancia. Fase 2: el corte de la ficha de calidad de la medida nueva (agente de la medida, P2) y los 30 tercios de la medida nueva en vez de la huella (punto 4 de abajo); los recortes: (c) (eran de DeclipVale) |
| `rocola_fuentes.txt`: el sello de cada medida de XP (que la medida sea de ese archivo) | (a) | mientras se lean las tablas de arriba, es lo que dice si siguen valiendo; se va con ellas |
| `rocola_afondo.txt`: que canciones ya tuvieron el repaso a fondo de XP | (c) | se va con el boton «Repasar la biblioteca a fondo» (abajo) |
| `rocola_ia_hechas.txt`, `rocola_ia_datos.*`, `IAS/*.bin` | (c) | fase 1: los modelos a la papelera, el material borrado (decision (4)) |
| `rocola_billar_nivel.txt` (y `.antes-2026-11-18.txt`): el volumen parejo aprendido del billar | (c) | eran dB de mas o de menos frente al LIMITADOR de XP con la cadena vieja; la nueva da `min(T - L, C - TP)` con su medida: no hay equivalente. Fase 1: a la papelera |
| `rocola_billar_bitacora.txt` (y `.1`) | (c) | la bitacora de la cadena vieja. Fase 1: a la papelera |
| `rocola_spotify_niveles.txt` (spotify_nivela): LKFS, pico, P99 y P90 de las de Spotify que sonaron enteras | (b) | hoy la nueva usa la MEDIANA de esa tabla para la 1.a vez de Spotify mientras no tenga 5 suyas (`RocolaOsSpotifyEstimada`; la tabla se carga solo para leer desde la fase 1). Adaptacion propuesta (es de la estimacion: agente de la medida, por el nombre de la funcion `RocolaOsSpotifyEstimada`): si la tabla tiene ESA cancion por su id, usar su LKFS y su pico + 2 dB (mas preciso que la mediana) hasta que la medida nueva la mida en vivo. Fase 2: a la papelera cuando la medida nueva de Spotify tenga suficientes |
| `rocola_spotify_eq.txt` (spotify_eq, spotify_brillo): la huella y el corte de las de Spotify | (c) | solo los usaban el EQ automatico y el realce de la cadena vieja (y una estimacion del tono parejo, apagado). Fase 1: a la papelera (la medida nueva de Spotify trae sus tercios) |
| `rocola_spotify_pares.txt`: las parejas de la sustitucion invisible | (a) | tal cual (la sustitucion se queda) |
| `rocola_huecos.txt`: la medida previa de R1 (`huecos_mide`) | (a) | tal cual (R1, el relleno de huecos, se queda: `agudos_mp3`) |
| `rocola_videos_nivel.txt`: la sonoridad y el pico de cada video (ffmpeg) | (a) | tal cual (la salida nueva, D11) |
| `rocola_medida_nueva.txt` | (a) | la de la nueva |
| `afinado_local=`, `afinado_ponderacion=` (`rocola_config.txt`): la afinacion de un punto del billar viejo (8 bandas, dBA/dBC) | (b) | son las mismas 8 bandas y la misma ponderacion que la afinacion nueva de la B: ya se pueden pasar a mano con «Traer la de Ctrl+F3» de la hojita Billar. Adaptacion (fase 2, al quitar Ctrl+F3 viejo; la hojita es del agente del billar): si la B no tiene ningun punto, pasarla UNA vez como punto 1, sola, y quitar el boton. `afinado_usar=`: (c) (la B siempre usa la suya) |
| `eq_dueno=`, `eq_dueno_billar=` | (a) | tal cual (las dos memorias del ecualizador del dueno; la nueva no les pone preganancia) |
| `noche*=`, `saltar_silencios=`, `fundido=`, `local_auto=` | (a) | tal cual (`local_auto=` es ahora «la B») |
| `normalizar=`, `nivel_objetivo=`, `nivel_fuerza=`, `video_vol=`, `video_automatico=` | (c)/(b) | del nivelado de XP: (c) para las canciones; `nivel_objetivo=`, `video_vol=` y `video_automatico=` aun dan la regla de los videos sin medir: (c) en la fase 2, cuando esos vayan con una ganancia fija conservadora |
| `rocola_calidad.txt` (el informe de XP) | (c) | lo sustituye la ficha de calidad de la medida nueva |

Ninguno es «incompatible» en el sentido de romper algo: los que se quedan se leen igual que hoy; los de (c) simplemente nadie los lee.

**El boton «Repasar la biblioteca a fondo»** de Ctrl+F3 (`preScanTurbo`, Form1.Ajustes.cs: el boton `bTrain`, `pintaTrain`, su barra `pbTrain`/
`lPct`, los textos de `hint` que hablan del repaso a fondo, el reset) SE QUITA con todo lo suyo en la fase 2 (es Codigo/: no cabe en un gancho de
una linea sin dejar la pieza en la hoja), junto con `preScanTurbo`/`StartPreScan(turbo)`, `deepDone`/`rocola_afondo.txt` y `MarkDeepDone`: la
medida nueva va siempre lo mas rapido posible de fondo (agente de la medida).

### Lo que la nueva necesita antes de borrar (se porta en la fase 2, sobre lo que junte el agente de la medida)

La cadena nueva y lo que se queda leen hoy de las tablas de XP (por eso su repaso sigue en la fase 1):
1. **Saltar los silencios largos** (`SinSilencios.MapaDe`): el mapa de silencios (algoritmo 3 de `rocola_sonoridad.txt`) -> la medida nueva lo
   saca de lo crudo (bloques de 100 ms con su pico, -60 dBFS, como `PicosBloques.Mapa`) y lo guarda en un campo mas del renglon
   (`desde;hasta;hueco_desde;hueco_hasta`, despues de los de hoy: el agente de la medida tambien anade campos, se juntan al final); un gancho en
   `MapaDe` mira primero la medida nueva.
2. **El zumbido** (`ZumbidoDe`, T6): `MedidorZumbido` dentro de `RocolaOsCrudo`; si lo encuentra y no se midio con el, la segunda pasada lo lleva
   puesto (como los demas arreglos).
3. **La sustitucion invisible**: el corte de agudos medido (`EqCut` de `rocola_eq.txt`) -> el de la ficha de calidad de la medida nueva (agente de
   la medida, P2); la frontera continua de un disco (`InicioUtil`/`FinUtil`) -> el mapa de silencios nuevo (punto 1); su nivel -> el de la medida
   nueva (ya lo es con la nueva).
4. **El tono parejo** (opcional de la A) y su estimacion en la ganancia: la huella de 8 bandas de `rocola_eq.txt` -> los 30 tercios de la medida
   nueva contra la media de la biblioteca (en tercios).
5. **Lo que aun no se midio** (`CadenaNuevaGanancia`: la integrada y la K-RMS de XP) -> la estimacion de P10 del agente de la medida; Spotify la
   1.a vez -> la mediana de las de Spotify de la medida nueva (y, mientras no haya 5, una fija conservadora).
6. **Los videos sin medir** (la regla de XP, `VideoVolumeFor` con `loudCache`) -> una ganancia fija conservadora hasta que ffmpeg los mida.
7. **El DSEE de `agudos_mp3`**: solo con la CURVA FIJA (`SpectralTap` sin `Red`/`NeuralEnv`: `EnvolventeClasica`), sin ningun modelo, sin cosecha ni
   entrenamiento (decision (4)). Se comprueba en la fase 2 con la prueba de `agudos_mp3` de cadena-nueva sin ningun .bin.

### Plan para Codigo/ y los ganchos (fase 2)

Borrar codigo de XP rompe la comparacion de `ganchos.py` contra la base 8c8cba0 (punto 5: devolviendo los ganchos, Codigo/ igual byte a byte que
la base) y mueve las lineas (las trazas nombran relojes y encargos por «archivo:linea», y la referencia congelada, /root/rocola-trabajo/
referencia-xp, tiene esas lineas). Como se hizo con 8c8cba0 (la junta 4), una BASE NUEVA documentada:
1. Con todo juntado (los otros agentes ya en claude/modest-carson-fa2v2n), un commit «Codigo/ sin la cadena vieja (base nueva de los ganchos)» en
   el que Codigo/ es la base 8c8cba0 (sin ganchos) MENOS lo del inventario: archivos quitados enteros y, en los partidos, metodos, campos y
   lineas enteras quitados (nunca reescritos: lo que queda es la traduccion de XP tal cual). Lo arma un guion que parte de la base pura
   (`ganchos.py` ya sabe devolver los ganchos), quita lo de la lista y no toca nada mas: el diff contra 8c8cba0 es SOLO de lineas quitadas (se
   revisa con el diff por archivos y con `diff-xp.py --sin-ganchos`).
2. Encima, otro commit con los ganchos que quedan, cada uno en su linea nueva (`GANCHOS.tsv` con los numeros nuevos, buscados por su «ahora»); lo
   que hoy son varias lineas de XP que la nueva sustituye (el cuerpo de `ArmaCadena`) se queda en una linea de la base que llama a RocolaOs/ (la
   nueva vive en RocolaOs/; Codigo/ solo la llama).
3. `ganchos.py` pasa a esa base (su `base` de fabrica y su comentario: «la base sin la cadena vieja, 28-11-2026: Codigo/ como 8c8cba0 menos lo de
   CADENA_NUEVA.md, La cadena vieja borrada»), y la regla de AGENTS.md del 8-11-2026 («Codigo/ es Rocola/ con solo las diferencias de traduccion»)
   dice la excepcion: sin la cadena de sonido de XP.
4. Las trazas por «archivo:linea» y las cintas: lo que no es sonido no cambia de contenido (solo de numero de linea en los archivos partidos); se
   vuelven a sacar las de referencia en esta rama (las de la referencia congelada, aef2211, dejan de valer para los archivos partidos: se apunta
   en PORT_JUNTAS.md). Los relojes con nombre fijo no cambian.

### Plan para que la nueva sea la de siempre, tambien sin ROCOLA_OS (fase 2)

Hoy sin ROCOLA_OS no corre nada de Rocola OS (ni latido, ni hilos, ni rocola_os.txt). El sonido deja de depender de ese interruptor:
1. En el andamio, una funcion puede ser «del sonido» (`RocolaOsFuncion.Sonido`): va aunque no este ROCOLA_OS (o con `rocola_os_apagado`): su
   Arranca, su latido (un reloj suyo con nombre fijo, sin el resto del latido) y sus hilos; sus claves se leen y se guardan en rocola_os.txt
   tambien sin ROCOLA_OS (el volumen del dueno, el techo medido del convertidor y la curva del billar no se pierden en el modo de emergencia); su
   bitacora, la de Rocola OS. Lo son `cadena_nueva`, `medida_nueva` y `salida_nueva`.
2. Los ganchos del sonido preguntan por esas funciones, no por `RocolaOs.Activo` (lo demas de Rocola OS sigue apagado sin ROCOLA_OS: Ctrl+F4,
   Spotify, el cielo...).
3. Con el camino directo de `SalidaAlsa` borrado, si la salida nueva no abre nada la musica espera al aparato (como XP).
4. Las pruebas de «sin ROCOLA_OS = XP bit a bit» dejan de comparar el sonido (las cintas y las escenas de pantalla siguen).

### El orden de la fase 2

(1) juntar claude/modest-carson-fa2v2n (los otros agentes); (2) portar a la medida nueva lo de «lo que la nueva necesita» (con el agente de la
medida si sigue); (3) la nueva sin ROCOLA_OS (andamio); (4) borrar (los dos commits de la base nueva) y la lista 2 de la papelera; (5) la pagina
de Sonido de Ctrl+F3 reducida; (6) las pruebas; (7) AGENTS.md, este documento, CADENA_NUEVA_A/B/salida.md.

### Fase 2: lo hecho (28-11-2026, en la rama del agente, sin publicar)

Sobre claude/modest-carson-fa2v2n juntada (a1e7014 y 63622f8: los arreglos a1-a8, la salida P7/P8/P11, el bajo virtual por bandas, las copias,
44,1 kHz al entrar, la noche pareja, la espera, la medida nueva con la ficha y lo heredado del repaso de XP, y la letra del reposo). BORRADO de
Codigo/ unas 11 500 lineas, SOLO quitadas (comprobado con un diff por archivo contra 8c8cba0 con los ganchos devueltos, y con `ganchos.py`):

| que | donde |
|---|---|
| LA CADENA DE XP: `ArmaCadena` queda en una linea que llama a la nueva (g460: `return RocolaOsCadenaNueva(...)`; si la nueva falla al armar, la «nueva minima»; nunca la de XP); `LevelTap`, el limitador de pico real y su detector, el realce, el bajo psicoacustico (`DeepBassProvider`), el des-recorte, el limitador con mirada adelante, la medida en vivo de XP, la conversion de la salida de XP con su limitador, `AFrecuenciaDeLaTarjeta` y «Tarjeta a:», `ApplyNormNow`, el nivelado de XP (`NormGainFor`, `GananciaAlLimite`, `GananciaNivelado`, las etapas, «Subir TODO», el nivel por disco de XP -queda `RachaDeDisco`-, el margen del tono), el letrero MEJORADA | archivos enteros `PicoReal.cs`, `Realce.cs`, `SubirTodo.cs`, `VolumenWindows.cs`, `EtapaPorCuadros.cs`; partidos `Form1.Sonido.cs`, `Form1.SinPausa.cs`, `AudioControles.cs`, `NivelDisco.cs`, `Sonoridad.cs`, `Form1.Fondo.cs`, `Form1.Video.cs`, `Form1.cs`, `BombaSonido.cs`, `EcualizadorDueno.cs` (queda la clase con las cuentas de la curva, estatica: g561), `Form1.EcualizadorDueno.cs` (sin margen ni lo fijo de XP) |
| EL MODO BILLAR VIEJO Y EL LOCAL: presencia, partes suaves, retumbe, ataque, asperos, eses, bombo, siseo, subgrave y estereo, claridad, balance, el tono del local, afinar con el celular de Ctrl+F3, el volumen parejo, la bitacora del billar, «Comparar a ciegas», «Escuchar sin mejoras» | `CadenaBillar.cs`, `PresenciaSala.cs`, `RetumbeDinamico.cs`, `AtaqueClaro.cs`, `AsperezaDinamica.cs`, `Eses.cs`, `BomboSinHundir.cs`, `Siseo.cs`, `VolumenParejo.cs`, `BitacoraBillar.cs`, `CompararCiegas.cs`, `LoQueSuena.cs`, `VozGolpeYRetumbe.cs` enteros; `LocalAuto.cs` (queda `localAuto`: elige la B), `AfinarLocal.cs` (quedan las 8 bandas, `PruebaBanda`, `Generador` y `LeeAfinado`), `GraveMono.cs` y `SalaLocal.cs` (pierden los mandos del local; quedan el corte y el estante de la noche que usan la A y la B, y la prueba de bocinas) |
| TODA LA IA: los modelos (`NeuralEnv`, `EqNet`, los de genero), la red, el DSEE con IA (el de `agudos_mp3` va con la curva fija: g562), el EQ automatico, I1/I2/I3, la cosecha y su material, «Juntar material para la IA» | `Form1.Ia.cs` entero, la rama de la red de `SpectralTap`, lo de los modelos en `Form1.Datos.cs` y `Form1.cs`, `RocolaOs.SpotifyEq.cs` entero; `Nativo/ImportaXp.cs` ya no copia ningun modelo |
| EL REPASO DE FONDO DE XP: `StartPreScan`, `MeasureFile`, `TandaIntegrada`, `TandaPorMedir`, los carriles, los turnos y los reclamos, la medida del calentador de la cola, el boton «Repasar la biblioteca a fondo» (`preScanTurbo`) con `rocola_afondo.txt`, `rocola_ia_hechas.txt`, el informe `rocola_calidad.txt`, los sellos `rocola_fuentes.txt` y el diario de las tablas (de `DiarioTablas.cs` queda `LineasSanas`, para leerlas). Lo que se leia del repaso lo da la medida nueva (CADENA_NUEVA_A.md, «Lo que la medida nueva hereda»): el mapa de silencios ya solo el suyo (g510 y g611: sin el de XP, que sin sus sellos ya no se podia certificar), el zumbido, el corte, la frontera del disco y la estimacion | `Form1.Biblioteca.cs`, `Form1.Datos.cs`, `FuentesMedidas.cs`, `Optimizaciones.cs`, `PlanBiblioteca.cs`, `Sonoridad.cs`, `FlotanteNLayer.cs`, `PreEco.cs` (queda el medidor del pre-eco, que usa la ficha), `SinSilencios.cs`, `Form1.Portadas.cs`, `Form1.DiagnosticoCompleto.cs`, `MedidasBitacora.cs`, `Rendimiento.cs` |
| CTRL+F3 -> SONIDO: se QUITAN (no van en gris) el volumen al limite, los videos y su Auto, CALIDAD DEL SONIDO, las hojas del local, del tono y la presencia, afinar con el celular, las mejoras con IA, lo que suena ahora, voz golpe y retumbe, «Mas ajustes del sonido», «Tarjeta a:», el renglon de la salida de Windows, y de TU BIBLIOTECA el repaso a fondo, el material de la IA y el resumen de calidad. QUEDAN: EL MODO NOCHE (con «Graves, corte y madrugada...») y «Saltar silencios largos» en la tarjeta de la izquierda; EL BILLAR («Modo billar», que elige la B, con su texto nuevo; «Ecualizador...» en el sitio de «Ajustes del sonido...»; la prueba de bocinas); TU BIBLIOTECA dice que se mide sola y manda a Ctrl+F4 -> Cadena; el tipo de disco; «Dejar como de fabrica» (lo que queda) | `Form1.Ajustes.cs` (ganchos g563-g588) |
| Las claves de `rocola_config.txt` de la cadena vieja (las de «El inventario»): ya no se leen ni se escriben (se van solas al primer guardado); `local_auto=` se guarda tal cual (g560); `afinado_local=`/`afinado_ponderacion=` se leen una vez y pasan como punto 1 de la afinacion de la B si la B no tiene ninguno (`Form1.RocolaOsMigraAfinacionVieja`; «Traer la de Ctrl+F3» de la hojita Billar, quitado) | `Form1.Datos.cs`, `RocolaOs.CadenaVieja.cs`, `RocolaOs.Billar2Hoja.cs` |
| LA SALIDA DE XP: `Nativo/SalidaAlsa.cs` ya no abre ALSA por su cuenta: es la cara de XP de la salida nueva (sin fuente aun, ENODEV: XP espera al aparato y vuelve a intentar con la misma); g444 se va | `Nativo/SalidaAlsa.cs` |
| LA NUEVA, LA DE SIEMPRE, TAMBIEN SIN ROCOLA_OS: una funcion puede ser `Sonido`: va sin ROCOLA_OS (su arranque, su latido, su cierre y sus hilos, con sus claves de fabrica y sin tocar `rocola_os.txt`); `Sonido` y `Siempre` (la cadena y la salida nuevas, las unicas) van tambien con cualquier lista de ROCOLA_OS. Lo son `cadena_nueva`, `medida_nueva`, `salida_nueva`, `copias` y `huecos_mide`. Lo demas de Rocola OS sigue apagado sin ROCOLA_OS (Ctrl+F4, Spotify, el cielo...) | `RocolaOs/RocolaOs.cs` (`Sonido`, `Encendida`, `Pedida`, `Decide`, `Arranca`), `RocolaOs.Cierre.cs`, `RocolaOs.Form1.cs`, `RocolaOs.CadenaNueva.cs` (`Suena`) |
| `spotify_nivela`: queda solo la tabla, para leer (la estimacion de la 1.a vez de una de Spotify por su id y la mediana); la sombra de la sustitucion invisible ya no se nivela con las tablas de XP (la nivela la cadena nueva) | `RocolaOs.SpotifyNivela.cs` (reescrito), `RocolaOs.Calidad.cs`, `RocolaOs.SpotifyFuente.cs`, `RocolaOs.SpotifyPide.cs`, `RocolaOs.SalidaNuevaVideo.cs` |
| La ficha «Biblioteca» ya no es una octava pestana de Ctrl+F4: es un boton de la hoja «Cadena» («La biblioteca: la ficha de calidad...», con «Volver a la cadena»), siempre a la vista; las siete pestanas no se mueven (`biblioteca_hoja=` ya no hace falta) | `RocolaOs.CadenaNuevaHoja.cs`, `RocolaOs.MedidaFichaHoja.cs` |
| La LISTA 2 de la papelera (`papelera=2` en `rocola_cadena_vieja.txt`): `rocola_afondo.txt`, `rocola_calidad.txt`, `rocola_fuentes.txt` y sus `.bak`, y el `.bak` de `rocola_ia_hechas.txt`. SE QUEDAN, solo para leer (la estimacion inicial de lo que la medida nueva aun no mide, como pidio el dueno en la decision (5)): `rocola_volumen.txt`, `rocola_eq.txt`, `rocola_sonoridad.txt` y `rocola_spotify_niveles.txt`; ya no las escribe nadie | `RocolaOs.CadenaVieja.cs` |

LA BASE NUEVA DE LOS GANCHOS: 966740d, un commit con Codigo/ como 8c8cba0 MENOS lo de arriba (solo lineas quitadas) y TODOS los ganchos devueltos (Codigo/,
Nativo/ y Plataforma/, como 8c8cba0); encima, el commit con los ganchos que quedan en su linea nueva (`GANCHOS.tsv`: de 246 a 218; se fueron
g01-g05, g23, g24, g61, g62, g250-g254, g430-g437, g441-g445, g465 y g550 con lo que tocaban; nuevos g560-g611) y `ganchos.py` con esa base de
fabrica. Como 8c8cba0, la base no compila sola (sus lineas de antes llaman a lo de Rocola OS que el commit siguiente pone): es la referencia de
`ganchos.py`. Las trazas por «archivo:linea» de los archivos partidos cambian de numero (la referencia congelada aef2211 ya no vale para ellos).

QUEDA (no se hizo en esta fase): ~~`Plataforma/VolumenTeclas.cs` conserva el 2 % por amixer como respaldo~~ (retirado el 29-11-2026: solo queda `Desvio` al volumen digital); `RocolaOs.NocheVideo.cs` sigue activo (filtro de graves de noche en mpv junto a `SalidaNuevaVideo`); `SpectralTap` conserva `FuenteOriginal` y `GraveMono`/`SalaLocal` sus cuentas internas en `Codigo/` (base `966740d`); `sistema/rocola/Motor` y `Consola` (solo de referencia) no se tocaron. Pruebas actualizadas el 29-11-2026: `volumen/prueba.sh`, `salida-audio/prueba.sh`, `noche-video/prueba.sh`, `sustitucion/prueba.sh`, `salida-nueva/prueba.sh` (`salud` determinista) y `cielo/prueba.sh` + `sol_y_calendario.py`; retiradas de `spotify-xp/prueba.sh` las escenas `nivela` (reemplazada por D4 en `cadena-nueva/prueba.sh`) y `speq` (`RocolaOs.SpotifyEq.cs` borrado con la cadena vieja). Quedan por correr en Linux y por rehacer `Pruebas/Windows` (`sonido.sh`, `difsonido.py`, `variantes.sh`) y las escenas de `nivel0` contra la referencia congelada.

## La revisión del 1/2-12-2026

Petición del dueño (1-12-2026): «revisa la cadena de sonido para ver si está hecha de la mejor manera o se le pueden hacer mejoras, o si ya
está bien hecha busca si se puede mejorar aún más». La hicieron cuatro revisores de solo lectura (la entrada y las piezas de la A; el billar y
la noche; la medida y la ganancia; la salida), con cuentas propias (numpy, ffmpeg), y después la sesión comprobó cada hallazgo en el código
antes de decidir. Las reglas de la cadena (§1) no se tocaron.

### El equipo del bar (visto en las fotos del dueño del 1-12-2026; las fotos no están en el repositorio)
- **El local:** una nave de billar grande, de piso de loseta, paredes y arcos de ladrillo, techo de lámina y un tapanco medio abierto: muy
  reverberante y con fugas hacia afuera.
- **Las bocinas:** cajas de perifoneo colgadas en alto (de 8 a 15 pulgadas con corneta) y las del mueble de la rocola (dos de 6,5 pulgadas en
  mueble abierto por detrás, cada una con su tweeter y su condensador). Cable dúplex delgado.
- **El amplificador:** de perifoneo, dos canales; entradas RCA «IN A» e «IN B», cada una con su perilla LEVEL, y dos de micrófono con su perilla
  (una estaba abierta sin micrófono: mete ruido). Marca ilegible. Varios pares de cable en un mismo borne (carga baja). No se sabe qué cajas van
  en cada canal: por eso en el bar conviene el modo billar (mono: lo mismo por los dos canales).
- **El convertidor:** SMSL SU-1 (AK4493S, 2 Vrms). CORREGIDO el 3-12-2026: el dueño nunca compró el PO100 (fue un error de la sesión); el SU-1 va por USB directo a la rocola y su salida RCA al amplificador con un adaptador (el cable del amplificador es uno solo con los dos canales).
- **La PC:** A4-6300, que pasa a A10-7870K.
- El dueño aún no ha oído la cadena nueva.

### El veredicto: la cadena está bien hecha
Comprobado con cuentas independientes: el filtro K por frecuencia (error ≤ 0,005 dB a 44,1 kHz), las puertas y el pico real 8x (lo mismo que
`ffmpeg ebur128`: −13,9 LUFS en las cuatro frecuencias y el pico a 0,1 dB); el convertidor sinc (192 coeficientes Blackman-Harris, 512 fases:
−0,005 dB a 20 kHz, rechazo ≥ 100 dB, de fase lineal) y el pico medido DESPUÉS de él; libmpg123 en coma flotante sin recorte y el retardo de
1 105 cuadros; los graves al centro (FIR de 1 333 coeficientes) y el paso alto y la curva del billar (un FIR de fase lineal que es un
Butterworth de 24 dB por octava con error < 0,04 dB); el bajo virtual por bandas (homogéneo, sin aliasing); la trama TPDF y el volumen digital
sin escalones; el motor de la salida sin reservas por periodo; la estimación del ecualizador del dueño (0,16 LU de error medio; el pico,
prudente). Con T = −18 LUFS y C = −1 dBTP el pico solo manda en las canciones con más de 17 dB entre su pico y su sonoridad. La salida
automática ya prefiere el convertidor USB (el PO100) y pone su mezclador al 100 % una vez.

### Lo que se cambió (dos paquetes juntados; programadores Sonnet, cada entrega revisada, compilada y probada por la sesión)
**La salida y la ventana** (detalle en `CADENA_NUEVA_salida.md`, «Retoques del 1-12-2026»):
- **Un corte de la tarjeta (XRUN) deja rastro y vuelve sin chasquido** (`RocolaOs.SalidaNuevaCortes.cs`): antes solo se contaba. Ahora cada
  corte queda en la bitácora de la salida con su número y los milisegundos que el motor llevaba sin escribir (los 10 primeros de la sesión uno
  por uno; después, un renglón por minuto), sin que el hilo del sonido escriba nada (un anillo fijo de 32 sucesos que apunta el hilo de la
  salud); y el primer periodo después de un corte recuperado entra con 10 ms de media curva de coseno (solo si el corte se vio antes de
  mezclarlo). Sin cortes no cambia ni un bit.
- **«La biblioteca» dice cuántas canciones no caben** (Ctrl+F3 → Sonido): «El 96 % suena a su volumen», cuántas quedan más bajas y hasta
  cuánto (con el ecualizador del dueño contado), y, solo si con otro nivel cabría el 95 %, el renglón «Para que casi todas suenen igual de
  fuerte, el nivel tendría que ser −N» con su botón «Poner el nivel en −N» (y «Después sube la perilla del amplificador para compensar»).
- **«Ajustar el amplificador»** (Ctrl+F3 → Bocinas) con cuatro pasos para ESTE amplificador: perillas de la rocola y de micrófono a cero, subir
  las dos de la rocola por igual con la señal, que no se prenda la luz de recorte, y las de micrófono en cero si no se usan.

**La medida y el billar** (detalle en `CADENA_NUEVA_A.md` y `CADENA_NUEVA_B.md`, «Retoques del 1-12-2026»):
- **El «canal invertido» se decide con más cuidado:** con el modo billar (mono) equivocarse borra la voz. Antes bastaba el grave en
  contrafase; ahora hace falta ADEMÁS que el lado gane al centro en toda la banda. Lo ya medido con el criterio viejo se revisa solo al
  arrancar (las fichas marcadas solo por el grave se corrigen y sus medidas se vuelven a pedir).
- **La afinación con el celular en dBA** usa la ponderación que de verdad sufre el ruido de una octava de la prueba (63 Hz: −24,1 en vez de
  −26,2; 125 Hz: −15,1 en vez de −16,1): con dBA el grave del local salía 2 dB de más.
- **La etiqueta LAME de «sin huecos»:** con el CRC malo también vale si su retraso es el de fábrica (576) y cuadra con el archivo; y, al
  revisarlo, **el CRC bien contado**: la cuenta solo estaba bien para MPEG-1 estéreo, y los MP3 en mono o de 22 kHz hechos con LAME (y los de
  ffmpeg con el cuadro corto) se quedaban sin su marca teniéndola buena (1 105 muestras de más delante y el relleno del final).
- **De noche, el bajo virtual del billar baja lo mismo que los graves** (8 dB de noche, 12 de madrugada): sus armónicos van de 100 a 320 Hz y el
  estante de noche (120 Hz) casi no los tocaba. De día, bit a bit como antes; la medida de la canción no cambia.

**Los videos: nada.** El tercer paquete (un video sin medir con ganancia estimada, los videos en mono con la curva del billar y su entrada
suave) quedó programado y **no se juntó**: el 2-12-2026 el dueño decidió que los videos ya no reciben soporte (`AGENTS.md`). Su parche, sin
aplicar, está en `VIDEOS_SIN_SOPORTE/`.

**Comprobado por la sesión con los dos paquetes juntos** (JIT, 4 núcleos; y repetido en NativeAOT como va en la rocola, 15,7 MB y sin avisos de IL ni de AOT: las mismas órdenes bien y las 26 huellas iguales a las de JIT): `--prueba-billar2` 98 comprobaciones en sus 11 partes,
`--prueba-cadena-nueva invertido` 14 y `crcmalo` 18, `--prueba-salida-nueva techo` 16 y `xrun` 7, `--prueba-unica` 398 (eran 381); las 26
huellas de la cadena A (`hashcadena`): 24 iguales a las de antes y las 2 del MP3 mono de 22 kHz cambian a propósito (ahora sale sin sus 1 105
muestras de más). Baterías: cadena-nueva 128 bien y 0 mal, `mp3.sh` 100/0, billar-nuevo 118/0, unica 130/0 (la lista de fábrica), huecos 65/0, volumen 16/0 y salida-nueva 145 bien y 1 mal (la escena `volumen-hoja`, que mide mesetas a tiempo fijo y corrió con la máquina muy cargada; repetida el 2-12-2026: la escena sola con la máquina libre, 4 de 4, y la batería entera con todo lo de ese día juntado, 146 bien y 0 mal; con aquella carga la batería `noche-video` dio 3 bien y 6 mal IGUAL con el programa de antes de la revisión: era la carga). Nada oído, ni en el A4 ni en el A10, ni con el SU-1.

### Lo que se miró y NO se hace (con el motivo, para no volver a mirarlo)
- **Paso alto del billar de fase mínima** (B7): el pre-eco del de fase lineal queda a −14…−25 dB y a 5-10 ms (no se oye) y la ventaja de pico no
  sirve con canciones de menos de 17 dB de pico a sonoridad.
- **Giro de fase fijo o pasa-todo para bajar picos** (B7): la polaridad no cambia el pico; un pasa-todo fijo lo EMPEORA en lo ya recortado
  (+7 dB en un rock aplastado).
- **Otro convertidor de frecuencia, trama con forma de ruido, sobremuestreo 16x, declip, quitar el pre-eco:** sin ganancia medible o piden
  ganancia que sigue a la música.
- **Subir el techo a −0,5 dBTP:** medio dB solo en las que no caben, a costa del margen del convertidor.
- **Estante de noche a 160 Hz de madrugada:** −1,6 dB(C) afuera en el modelo; solo si vuelve a haber quejas.
- **Hilo del sonido en tiempo real (SCHED_FIFO) y memoria fija:** con 200 ms de colchón sobra; solo si en el bar aparecen cortes (ahora quedan
  apuntados).
- **Un ecualizador del dueño que solo baja puede subir el pico real** (hasta +2 dB en un rock recortado): solo importaría en una canción justo en
  el techo, y esas (muy dinámicas) no lo hacen; el margen de 1 dB lo cubre.

### Lo que quedó apuntado para después (PENDIENTE.md §4)
El «tono parejo» con la medida nueva (hoy lee la huella de tono de XP, que ya nadie actualiza: las canciones nuevas no lo tendrían; la pieza va
apagada), el des-énfasis comprobado con el espectro, quitar el silencio digital exacto en MP3 sin marcas (B5), una medida rápida para la espera
P10 en el A4, el puente de la tabla B por espectro al cambiar un ajuste del billar, y el sinc en Spotify si un día no llegara a 44,1 kHz.

### Lo que le toca al dueño (de oído y de instalación)
Comprobar que «Modo billar» está encendido en el bar; las perillas de micrófono en cero; con el SU-1 puesto, repetir «Ajustar el
amplificador» y, si quiere, «Medir el convertidor» (la entrada de línea de la placa se satura con los 2 Vrms del SU-1: bajar la captura);
la afinación con el celular, mejor en dBC; y probar de oído, uno por uno, «agudos», «rellenar huecos» y «tono parejo» (vienen apagados).

## El horario de viernes y sábado y cuánto le falta al repaso (U2, 2-12-2026)

De la lista del dueño de `REVISION_MEJORAS_2026-12-02.md` §3 («Haz todo excepto el 12»), los números 6 y 13. Los dos con su mando en Ctrl+F3 → Sonido; con cada mando
en su valor de fábrica la rocola hace exactamente lo de antes (la cuenta de la noche, cada minuto de 14 días, sale igual; las 32 huellas de `hashcadena` de los MP3 de la batería iguales
que con `junta-8`).

### 6. El modo noche con otro horario viernes y sábado (`RocolaOs/RocolaOs.NocheFinde.cs`, `RocolaOs.Noche2230.cs`, `RocolaOs.UnicaSonido.cs`)
- **Claves de `rocola_os.txt`** (función `noche-horarios`, valen en vivo): `noche_finde` (0 de fábrica), `noche_finde_desde` (23) y `noche_finde_desde_min` (30), `noche_finde_madrugada`
  (2; de las 22 a las 6, como la de siempre). Con `noche_finde=1`, **la noche del viernes y la noche del sábado** empiezan a las 23:30 y su madrugada a las 2; las demás noches, como siempre
  (22:30 y la 1). **«La noche del viernes» va del viernes a mediodía al sábado a mediodía** (lo de después de medianoche es de la noche que empezó la víspera): el sábado a la 1:30 sigue
  la noche del viernes y le toca su horario; el domingo a las 23:00, el de entre semana. Lo demás NO cambia (la bajada de una hora pareja en dB, el final a las 7, los graves, el corte,
  «Probar», los videos, Spotify).
- **La cuenta es una función pura** (`RocolaOsNocheHorario`: `EsNocheDeFinde`, `EnNoche`, `EnMadrugada`; la fecha y las horas entran como datos, no se toca el reloj de la máquina). La
  usan los dos enchufes: **g235** (que ya estaba, `EsDeNoche`: `RocolaOsNocheEnRango` ahora llama a la cuenta pura) y **g770** (nuevo, una línea en `Codigo/Form1.Sonido.cs`,
  `EsMadrugada`: la hora de la madrugada sale de `RocolaOsMadrugadaDesde`). Todo lo que pregunta la hora de la noche (`EsDeNocheAhora`/`EsMadrugadaAhora`: la rampa, `FactorNoche`,
  el filtro de noche de los videos, Spotify, la tarjeta de «Rocola en casa») ve el horario del día que toca sin cambiar por dentro. Sin Rocola OS, o con el horario apagado, sale
  lo de siempre.
- **Sin escalón de volumen al cambiar de horario.** Los dos horarios cambian a mediodía, de día con cualquier hora que da la ventana (la noche empieza de las 20:00 a la 1:00: la
  prueba lo comprueba con las 121 parejas de horarios: entre las 11:00 y las 12:59 de cualquier día nunca es de noche). Si el dueño pusiera a mano horas raras en el archivo (una noche de fin
  de semana que empieza a las 10:00), «es de noche» cambia a mediodía pero el volumen lo mueve el avance de siempre (`AvanzaAvance`: baja en una hora, sube en 20 s): la prueba simula 8 días
  segundo a segundo y el avance sube como mucho 0,028 % por segundo y baja como mucho 5 % por segundo (la rampa de 20 s), nunca de golpe.
- **Ventana (Ctrl+F3 → Sonido):** en «De noche», debajo de «Empieza a las», el interruptor **«Otro horario viernes y sábado»** («Las noches de viernes y sábado baja más tarde (las
  horas, en «Graves y madrugada…»).»); las dos horas, **«Viernes y sábado desde las»** (de las 20:00 a la 1:00 de media en media hora, el mismo tope que «Empieza a las» de entre semana) y
  **«…y la madrugada desde las»** (de las 22 a las 6, nunca antes de que empiece la noche: la sube sola como la de entre semana), en la hoja «Graves y madrugada…» (tarjeta «Noches de
  viernes y sábado»), en gris con el motivo mientras el interruptor está apagado. **Decisión:** las dos horas no van en la página porque con las tres filas nuevas «De noche» pedía
  665 px de 596 y la página se desplazaba (antes 435); con solo el interruptor la página queda en 511 px y la hoja en 408. La orden «ajuste» del buzón también las cambia (vale al momento).
- **Pruebas:** `--prueba-noche-finde` (46 comprobaciones: los casos del encargo con y sin el otro horario; cada minuto de 14 días con seis combinaciones de horas igual a la cuenta de antes
  con el horario apagado, y las demás noches iguales con él encendido; cada viernes y sábado de dos semanas empieza a las 23:30 y su madrugada a las 2; el cambio de mediodía; el horario
  raro sin escalón; el camino de verdad por `rocola_os.txt`) y la escena `sonidonoche` de `unica/prueba.sh`.

### 13. Cuánto le falta al repaso de la biblioteca y «medir solo con la rocola libre» (`RocolaOs/RocolaOs.MedidaRepaso.cs`, `RocolaOs.MedidaTabla.cs`, `RocolaOs.UnicaSonido.cs`)
- **«La biblioteca» dice cuánto falta** (renglón nuevo en la tarjeta «La medida»): «Faltan 3 120 canciones por medir: unos 2 días con la rocola como va hoy.», «…unas 5 horas», «Todas
  medidas.», «Faltan N canciones por medir. Aún no se sabe cuánto tardará.» y «Aún no se sabe cuánto falta por medir.» mientras la lista del repaso se arma o se filtra.
- **Cómo se cuenta (sin inventar):** `RocolaOsRepasoRitmo` lleva cubos de 10 minutos (las últimas 6 horas de rocola prendida; con «solo libre» se guardan de un día para otro, ver abajo) con (a) las canciones que midió el
  repaso de fondo (las de la cola van aparte y siempre) y (b) los segundos con trabajo pendiente (cada latido de 1 s con algo por medir suma el suyo; uno atrasado más de 5 s no cuenta).
  El ritmo = medidas / horas de trabajo pendiente; **cuenta todo ese tiempo, con música (mide menos: uno o dos medidores y pausa si se atrasa el sonido) y con la rocola libre
  (todos los núcleos), y también las horas en que «solo con la rocola libre» lo tuvo esperando**: por eso dice «como va hoy» (si el bar queda libre más horas
  tardará menos, y si suena sin parar, más). No dice nada hasta 5 medidas y 3 minutos de trabajo. **Desde el 29-12-2026, con «solo libre»** (lo de fábrica): no dice tiempo hasta
  5 horas prendida con trabajo pendiente, la ventana de 6 horas se guarda de un día para otro (`rocola_repaso_ritmo.txt`) y lo dice en horas de rocola prendida, no en días. Las canciones que el repaso salta por estar ya medidas bajan lo que falta sin contar
  como medidas: la cuenta sale algo pesimista. «Lo que falta» es `FaltanPorMedir` (−1 mientras el hilo del fondo filtra la lista; antes `Pendientes` contaba entonces la biblioteca
  entera o ninguna, y la página principal decía «Medidas N de M» con un M falso unos segundos: ahora dice solo «Medidas N canciones.»).
- **«Medir tu música solo con la rocola libre»** (`medida_solo_callada`, 1 de fábrica desde el 29-12-2026, vale en vivo; interruptor en «La biblioteca»): encendido, el repaso solo mide con la
  rocola libre (nada sonando ni en la fila, sin video ni ajustes, 20 s sin tocar un botón) y **se pausa a media canción** (`RocolaOs.MedidaLibre.cs`); la **cola sigue siempre**
  (su hilo aparte). Con la rocola libre miden dos a la vez (`medida_hilos_libre`, 2 de fábrica; 1 = uno solo). Filtrar la lista del repaso (un `stat` por canción) sigue, para saber cuánto falta. La orden «ajuste» también lo cambia. El latido de `/run/rocola-vivo.txt` añade
  `repaso_faltan=N repaso_por_hora=X solo_callada=0|1 pausado=0|1 pausas=N sueltas=N urgentes=N` (pausado: el repaso está esperando; pausas: veces que se detuvo a media canción; sueltas: veces
  que la dejó a medias y la puso otra vez primera; urgentes: veces que la siguió porque la pidieron). Mientras suena una prueba de bocinas la rocola no cuenta como libre.
- **Pruebas:** `--prueba-medida-repaso` (las frases; el ritmo con un reloj de mentira —una hora de trabajo con 30 medidas da 30 por hora, dos horas sin trabajo no lo
  cambian, una hora de trabajo sin medir lo baja a la mitad, lo de hace más de 6 horas se olvida, un equipo dormido no cuenta—; y la clave) y las escenas `repaso` de
  `cadena-nueva/prueba.sh` (la rocola entera con música sonando y la cola) y `sonidobib` de `unica/prueba.sh`.
