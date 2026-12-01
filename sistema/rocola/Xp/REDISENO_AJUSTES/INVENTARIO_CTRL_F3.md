# Inventario de Ctrl+F3 (ventana de ajustes heredada de XP), tal como esta HOY en el codigo

Fecha del inventario: 1-12-2026. Rama de trabajo del repositorio `/home/user/Rocola`, carpeta `sistema/rocola/Xp`.
Todo lo de abajo sale de leer el codigo (no se ejecuto el programa ni se compilo). Cuando algo no se pudo comprobar, se dice.

Abreviaturas de archivos (todos bajo `sistema/rocola/Xp/Codigo/` salvo que se diga otra cosa):
`AJ` = `Form1.Ajustes.cs`; `REN` = `Rendimiento.cs`; `PAN` = `PantallaVivaGpu.cs`; `FLU` = `FluidezAnimaciones.cs`; `HF` = `HojasFondo.cs`; `CAR` = `CaratulasAdaptativas.cs`; `AV` = `AjustesVivos.cs`; `DAT` = `Form1.Datos.cs`; `SON` = `Form1.Sonido.cs`.

Convenciones de la columna **Dx** (diagnostico): **ACTIVO** (hace algo hoy en Rocola OS), **SIN EFECTO**, **DUPLICADO**, **SOLO XP**, **HERRAMIENTA** (no es un ajuste: prueba, diagnostico, boton de accion o navegacion).
Todas las claves se guardan en `rocola_config.txt` (carpeta de datos del programa: `RutaDatos(...)`, `DAT:313`; en Rocola OS la carpeta es `/rocola/datos/xp/` segun AGENTS.md, la variable `ROCOLA_DATOS` la puede cambiar, `DAT:280`) salvo que diga otra cosa. «de f.» = valor de fabrica.

---------------------------------------------------------------------------------------------------

## 1. LA VENTANA ENTERA

### 1.1 Como se abre y se cierra
- Se abre con **Ctrl+F3** (`Form1.cs:2049-2052` -> `ShowVolumeManager()`, `AJ:628`). Ctrl+F4 (otra ventana, la de Rocola OS) se atiende en la linea anterior (`Form1.cs:2044`, gancho g85).
- `ShowVolumeManager` llama a `VentanaAjustes()` (`AJ:660`) en bucle: si desde Imagen se pulso **«Medir este equipo»** o **«Diagnóstico completo»** la ventana se CIERRA sola, se mide/recorre con la pantalla libre (`MideRendimiento()` / `DiagnosticoCompletoF3()`) y la ventana se VUELVE A ABRIR sola en la pestana Imagen (`f3Pagina = 1`). Si alguien toca la rocola durante el diagnostico (o se esta cerrando el programa) no vuelve. Al salir del todo `f3Pagina = 0` (siempre abre en Sonido).
- No se puede anidar: si `ajustesAbiertos` ya es true, se ignora la pulsacion (`AJ:633`).
- Se cierra con: boton **«Listo»** (`bOk`, `AJ:992`, `dlg.Close()`), tecla **Escape** (`AJ:1128`, `dlg.TeclaAntes`), o la **X de la barra de titulo** (`Hoja.CajaCerrar`, `Nativo/Hoja.cs:111`). No hay «Cancelar» ni «Aplicar»: todo se aplica al instante.
- Mientras esta abierta: es un dialogo MODAL (`dlg.MuestraModal(this)`, `AJ:1141`), `maintMode = true` (el vigia de foco se pausa, se restaura en el `finally`, `AJ:1151`), se muestra la flecha del raton (`PantallaRocola.EnsenaFlecha()`), **la musica sigue sonando** (no se pausa nada; «Todo se oye al instante en la cancion que suena.» dice el subtitulo), y una **moneda** (tecla de moneda) tambien cuenta (`MonedaTambienAqui(dlg)`, `AJ:1129`).
- El teclado: Tab / Shift+Tab cambian de mando, Espacio o Intro activan interruptores y botones, flechas/RePag/AvPag/Inicio/Fin mueven los deslizadores (`AJ:439-460`). Con el raton se usa todo igual. (Si los 8 botones fisicos de la rocola operan esta ventana: NO determinado en el codigo que lei.)
- La ventana se arma ENTERA cada vez que se abre (`OlvidaRequisitos()` + todas las `PaginaXxx(...)` se vuelven a construir en `AJ:1069-1073`).

### 1.2 Marco, titulo, tamano
- `Hoja(MarcoXp.Dialogo)`; `dlg.ClientSize = 960 x 732` (`AJ:696`); con la barra de titulo de 26 px y el borde de 3 px mide 966 x 764 (cabe justo en 1024x768) — comentario de `Nativo/Hoja.cs:34-37`. Fondo `Color.FromArgb(11,14,32)`.
- Texto de la barra de titulo: **«Rocola - <nombre de la pestana>   ·   Esta rocola es del dd/MM/yyyy HH:mm»** (`AJ:1096`; el sello es la fecha de escritura del ejecutable, `DeCuandoEs()`, `Form1.cs:939`).
- Titulo grande dentro de la ventana (`lTit`, `AJ:703`, 15 pt negrita, x22 y10 284x28): cambia con la pestana: «Sonido», «Imagen y rendimiento», «Detalles que dan vida», «Colores del fondo», «El fondo y sus adornos», «La pantalla» (`nomPag`, `AJ:1074`).
- Subtitulo (`lSub`, `AJ:748`, x24 y42 380x18, solo en Sonido): **«Todo se oye al instante en la cancion que suena.»**

### 1.3 Pestanas (6) — `AJ:720-740`, se muestran en el renglon del titulo, x desde 312, 100x30, y8
Orden en pantalla (de izquierda a derecha) y `f3Pagina`:
| x | Rotulo | f3Pagina | Pagina (funcion) |
|---|---|---|---|
| 312 | Colores | 3 | `PaginaColores` (`REN:1413`) |
| 418 | Detalles | 2 | `PaginaDetalles` (`REN:1007`) |
| 524 | Sonido | 0 | armada dentro de `VentanaAjustes` (`AJ:759-1050`) |
| 630 | Imagen | 1 | `PaginaImagen` (`REN:1583`) |
| 736 | Fondo | 4 | `PaginaFondo` (`REN:1121`) + `MontaHojasFondo` (`HF`) |
| 842 | Pantalla | 5 | `PaginaPantalla` (`PAN:62`) |
La pestana activa se pinta con relleno (28,62,104) y borde (150,205,255); las demas con relleno (28,34,62) y texto gris (`pintaPag`, `AJ:1075-1106`). Cambiar de pestana = `f3Pagina = k; pintaPag()` (cada `Click`, `AJ:1107-1116`). Cada pagina de Imagen/Detalles/Colores/Fondo/Pantalla es un `Grupo` de 960x636 en (0,96).

### 1.4 Botones generales
- **«Listo»** (`bOk`, x804 y680 140x38, relleno verde (30,96,70)): cierra. Visible en todas las pestanas.
- **«Dejar como de fabrica»** (`bReset`, x16 y680 220x38, `AJ:990`): **solo existe en la pestana Sonido** (se esconde en las demas: `pintaPag` esconde todo control no excluido salvo en f3Pagina==0, `AJ:1084-1086`). Restaura EXACTAMENTE (`AJ:1053-1063`): saltar silencios = ON; modo noche ON, 80 %, graves de noche 8 dB, corte 80 Hz (indice 5), madrugada ON al 70 % desde la 1 (valor de barra 25); modo billar OFF; las DOS memorias del ecualizador del dueno a 0; tipo de disco = automatico (y se borran lo medido por unidad, `discoLento`/`discoMediana`). NO restaura: `noche_desde`/`noche_hasta` (no tienen mando), nada de las otras pestanas.
- Cada una de las otras 5 pestanas tiene SU PROPIO boton de fabrica, solo para si misma: **«Graficos como de fabrica»** (Imagen, `REN:1741`), **«Detalles como de fabrica»** (`REN:1062`), **«Colores como de fabrica»** (`REN:1520`), **«Fondo como de fabrica»** (`REN:1312`), **«Pantalla como de fabrica»** (`PAN:241`). Cada uno avisa con un aviso («toast») verde excepto el de Imagen.
- Avisos al cerrar: si `changed` (algo del Sonido) o `f3CambioGraf`, se guarda (`SaveConfigPrefs()`) y sale un toast: «Sonido actualizado» (si hubo cambio de sonido) o «Imagen actualizada» (`AJ:1147`).

### 1.5 Aplicacion y guardado
- **Todo se aplica en el instante en que se toca** (cada mando cambia su variable y llama a `AplicaEfectosGpu()` (`REN:205`) o, en Sonido, a `apply`/`updateLabels`).
- **Guardado al momento (A2, `AV:175-235`)**: un reloj de 500 ms (`tTrain`, `AJ:1131-1138`) llama a `GuardaAlMomento()`: si el texto de configuracion (`TextoConfig()`, `DAT:529-654`) cambio y lleva 0,5 s quieto, lo escribe en segundo plano por `EscribeSeguro` (archivo temporal + `fsync` + renombrar + copia `.bak`). Reintento a los 2 s si falla. Al cerrar se guarda otra vez (`AJ:1147`). Un guardado atrasado no pisa a uno nuevo (numeros de turno).
- Rutina de seguridad: si algo truena dentro de la ventana, el `catch` (`AJ:1150`) devuelve a su valor anterior perfilDisco, saltar silencios, modo billar, noche (todas las claves) y las dos memorias del EQ (copias `bk...` de `AJ:665`).
- El mismo `tTrain` solo refresca etiquetas del Sonido (`updateLabels`) y el EQ.
- **Dependencias vivas (A1, `AV:23-173`)**: despues de CUALQUIER cambio (`EnganchaRequisitos`) se repasan: un interruptor que depende de otro se pone en gris (`Enabled=false`) y dice «Necesita: ...» o «Sin efecto: ...» (debajo del nombre si es `DosRenglones`, o en una nota); sin tarjeta grafica (`HayTarjeta()` = `gpuEnabled`) todo lo marcado `SoloConTarjeta` va en gris y la pagina lo dice una vez con `TextoSinTarjeta`: **«Esta rocola dibuja ahora SIN tarjeta grafica: lo que esta en gris\nen esta pagina solo se ve con ella.»**

---------------------------------------------------------------------------------------------------

## 2. EL ARBOL COMPLETO

```
CTRL+F3 (Hoja 960x732, titulo «Rocola - <pestana>  ·  Esta rocola es del ...»)
├─ barra superior: titulo (lTit) + 6 pestanas + (solo Sonido) subtitulo
├─ [Colores]  (f3Pagina 3)
│    ├─ tarjeta «DE QUE COLOR ES CADA CANCION»   3 botones de eleccion
│    ├─ tarjeta «CUANTO AZUL»                    3 botones
│    ├─ tarjeta «CUANTO NEGRO»                   3 botones
│    ├─ tarjeta «CUANTO AIRE HAY EN EL CIELO»    4 botones
│    └─ pie: nota + «Colores como de fabrica»
├─ [Detalles]  (f3Pagina 2)
│    ├─ tarjeta «AL PEDIR CANCIONES»  3 interruptores
│    ├─ tarjeta «EL FONDO Y LA BARRA» 3 interruptores
│    └─ pie: nota + «Detalles como de fabrica»
├─ [Sonido]  (f3Pagina 0)   ← pagina principal; hay DOS SUB-HOJAS que la sustituyen por dentro
│    ├─ tarjeta «EL MODO NOCHE»: Modo noche (interruptor), deslizador %, «Probar», boton «Graves, corte y madrugada...» (abre SUB-HOJA NOCHE), «Saltar silencios largos»
│    ├─ tarjeta «EL BILLAR»: «Modo billar», boton «Ecualizador...» (abre SUB-HOJA ECUALIZADOR), texto, «Prueba de bocinas» (4 botones + resultado + nota de polaridad)
│    ├─ tarjeta «TU BIBLIOTECA»: solo texto
│    ├─ fila «Tipo de disco»: Automatico / SSD / Disco duro (+ texto)
│    ├─ SUB-HOJA ECUALIZADOR (tarjetas «ECUALIZADOR» y «LA CURVA»): 10 deslizadores, «Todo en 0», «Sin ecualizador», dibujo de la curva, «Volver al sonido»
│    ├─ SUB-HOJA NOCHE (tarjetas «DE NOCHE, MENOS GRAVE HACIA AFUERA» y «DE MADRUGADA»): graves de noche, corte del grave, «Probar la noche»; madrugada (interruptor, %, hora), «Probar la madrugada», «Volver al volumen»
│    └─ pie: «Dejar como de fabrica» + «Listo»
├─ [Imagen]  (f3Pagina 1)
│    ├─ columna izquierda: tarjeta «ESTE EQUIPO» (Medir, Diagnostico, tabla de 6 pantallas), tarjeta «LA PROPUESTA» (Aplicar lo recomendado, Solo Performance), botones «Comparar perfiles» (abre ventana modal) y «Graficos como de fabrica»
│    └─ columna derecha: UNA tarjeta con TRES HOJITAS (pestanas «Efectos» / «Fluidez» / «Performance»)
│         ├─ Efectos: «Todo de golpe» (Bajo/Medio/Alto/Performance), 6 efectos x 3 niveles, 5 interruptores
│         ├─ Fluidez: «Ondas de sonido» y «Todos los cubos» (24/50/60 FPS)
│         └─ Performance: 5 hojitas (Cielo, Grano, Aurora, Estrella, Estado) con 13 ahorros + texto fijo de abajo
├─ [Fondo]  (f3Pagina 4)   ← 5 HOJITAS por pestanas propias (y4, 180x32 cada una): Cielo y aurora / Interfaz / Estrella / Cielo vivo / Pulido; cada una con 2 tarjetas
│    ├─ Cielo y aurora: «CIELO Y AURORA» (8 interruptores) + «DETALLE DE LAS NEBULOSAS» (1 deslizador)
│    ├─ Interfaz: «BARRA Y COLA» (6) + «INTERIOR Y TRANSICIONES» (3)
│    ├─ Estrella: «SUPERFICIE Y ESTELA» (6) + «MOVIMIENTO Y REPOSO» (2)
│    ├─ Cielo vivo: «LA LUNA Y LAS FUGACES» (3) + «PROFUNDIDAD, HORA Y REFLEJO» (3)
│    ├─ Pulido: «COLORES Y DEGRADADOS» (4) + «LA ESTRELLA Y LA PORTADA» (6)
│    └─ pie: «Fondo como de fabrica» + nota de «solo tarjeta grafica»
└─ [Pantalla]  (f3Pagina 5)   ← 3 HOJITAS por botones grandes (300x36): «La pared y el disco» / «Reproducción y carátulas» / «La atracción y el estilo»
     ├─ La pared y el disco: «LA PARED Y LAS LETRAS» (5) + «DENTRO DEL DISCO» (4)
     ├─ Reproducción y carátulas: «LO QUE SUENA Y LOS CREDITOS» (4) + «CARGA DE CARATULAS» (4 botones de perfil + 1 interruptor)
     ├─ La atracción y el estilo: «MODO ATRACCION» (2) + «ESTILO GENERAL» (3) + «BUSCADOR Y AYUDA» (2)
     └─ pie: nota + «Pantalla como de fabrica»
```
Sub-hojas contadas: Sonido 2 (Ecualizador, Noche); Imagen 3 hojitas (Efectos, Fluidez, Performance) + 5 hojitas dentro de Performance + 1 ventana modal («Comparar perfiles») ; Fondo 5; Pantalla 3 = **19 sub-hojas/hojitas** (y 2 flujos que cierran y reabren la ventana: Medir y Diagnostico). Pestanas: **6**.

---------------------------------------------------------------------------------------------------

## 3. PESTANA SONIDO (f3Pagina 0)

Titulo de la pagina: «Sonido». Todo lo siguiente es de `AJ`. Hay 3 tarjetas fijas y las 2 sub-hojas (que ocultan las dos primeras tarjetas, pero NO la de biblioteca ni la fila del disco).

### 3.1 Tarjeta «EL MODO NOCHE» (`tVol`, `AJ:759`, x16 y100 456x398; gancho g564 cambio el titulo, en XP era «VOLUMEN AL LIMITE»)
| Rotulo exacto | Tipo | Clave / archivo | De f. | Que hace | Archivo:linea | Condiciones / gris | Dx |
|---|---|---|---|---|---|---|---|
| **«Modo noche (de 22 a 7 h)»** (los numeros salen de `nocheDesde`/`nocheHasta`) | interruptor (`swNoche`, 16,40) | `noche=` | ON | Enciende la bajada de volumen de noche. | `AJ:767-769` | No se pone en gris. OJO: el rotulo dice «de 22 a 7 h» pero en Rocola OS empieza a las 22:30 (gancho g235, `RocolaOs.Noche2230.cs`, `noche_desde_min=30` de `rocola_os.txt`) y llega a su nivel a las 23:30. | ACTIVO |
| (valor «NN %» a la derecha del deslizador) | texto `vNoche` | — | — | Muestra el porcentaje. Se pone gris (cApagado) con el modo noche apagado. | `AJ:770`, `updateLabels` 1004,1010 | — | ACTIVO (rotulo) |
| (sin rotulo; deslizador debajo del interruptor) | deslizador 50-90 paso 1 (`barNoche`, 16,70 300x22) | `noche_pct=` | 80 | Cuanto se oye de noche, en % de lo que suena de dia; 50 % = -10 dB (`10*log2(pct/100)`). | `AJ:772-773` (rango `NochePctMin/Max` = 50/90, `SON:78`) | Siempre activo (se puede ajustar con el modo apagado) | ACTIVO |
| **«Probar»** / **«Quitar prueba»** | boton (`bNoche`, 330,66 110x30; nombre interno `SonidoNocheProbar`) | no se guarda | — | Pone el nivel de la noche ya, hasta otro toque o 30 min; no sobrevive a un reinicio. | `AJ:774`, click 1040 (`PruebaNoche()`, `SON:187`) | — | HERRAMIENTA |
| **«Graves, corte y madrugada...»** | boton (`bNocheMas`, 16,104 424x30) | — | — | Abre la SUB-HOJA NOCHE (3.4). | `AJ:778-779`, click 1110 | — | HERRAMIENTA (navegacion) |
| **«Saltar silencios largos»** | interruptor (`swSil`, 16,160 424x26) — esta DENTRO de la tarjeta del modo noche (gancho g570 lo movio desde la tarjeta de calidad de XP) | `saltar_silencios=` | ON | Salta los silencios largos del medio de las canciones (usa el mapa de silencios de la medida nueva). | `AJ:784-787` | Si se cambia, `SiguienteConElInterruptor()` (`SinSilencios.cs:240`) rehace la cancion que viene. | ACTIVO (comprobado: `SinSilencios.cs:220,262` lee `saltaSilencios`; `RocolaOs.MedidaArreglos.cs:223`) |

### 3.2 Tarjeta «EL BILLAR» (`tBil`, `AJ:760`, x488 y100 456x398, `Name="SonidoBillar"`)
| Rotulo exacto | Tipo | Clave | De f. | Que hace | Linea | Condiciones | Dx |
|---|---|---|---|---|---|---|---|
| **«Modo billar»** | interruptor (`swAutoL`, 16,40 236x26, `Name="SonidoLocalAuto"`) | `local_auto=` (se guarda tal cual, gancho g560) | OFF | Elige la cadena B (bocinas del billar: mono, paso alto, curva; se afina en Ctrl+F4 -> Billar) en vez de la A. Vale desde la siguiente cancion. | `AJ:796-798`; lo lee `RocolaOs.CadenaNueva.cs:222,376` (`localAuto ? 'B' : 'A'`) | — | ACTIVO |
| **«Ecualizador...»** | boton (`bAju`, 256,38 184x30, `Name="SonidoAjustesAbrir"`; gancho g572: en XP decia «Ajustes del sonido...») | — | — | Abre la SUB-HOJA ECUALIZADOR (3.3). | `AJ:799-801`, click 1108 | — | HERRAMIENTA (navegacion) |
| (texto `lBil`, SonidoBillarTexto, 16,72 424x80) | texto | — | — | Con el modo encendido: **«Encendido: suena la cadena B, la del billar (mono, el paso alto y\nla curva de tus bocinas). Se ajusta en Ctrl+F4 -> Billar.\nVale desde la siguiente cancion.»**; apagado: **«Apagado: suena la cadena A (la normal). Encendido, la B, hecha\npara las bocinas del billar (por zonas y sin subwoofer).\nVale desde la siguiente cancion; se ajusta en Ctrl+F4 -> Billar.»** | `AJ:802`, `updateLabels` 997 | — | ACTIVO (texto) |
| **«Prueba de bocinas»** (rotulo `lPruT`, 16,158) + nota: **«Un ruido suave por donde elijas: para igualar IN A e IN B del\namplificador y revisar cada bocina. Con la rocola callada.»** | texto | — | — | Titulo de la prueba. | `AJ:805-807` | — | — |
| **«Solo izquierda»** (`bPruI`, 16,214 204x32) | boton | no se guarda | — | Ruido rosa a -20 dB solo por la izquierda (3 s por canal). | `AJ:808`, `prueba` 1044 -> `ProbarBocinas(Izquierda)` `SalaLocal.cs:406` | Si hay musica sonando o video: dice «Hay musica sonando: la prueba es con la rocola callada.» | HERRAMIENTA |
| **«Solo derecha»** (`bPruD`, 236,214) | boton | — | — | Idem por la derecha. | `AJ:809` | idem | HERRAMIENTA |
| **«Las dos»** (`bPruA`, 16,252) | boton | — | — | Ruido por las dos. | `AJ:810` | idem | HERRAMIENTA |
| **«Polaridad»** (`bPruP`, 236,252) | boton | — | — | Prueba si una bocina esta al reves: suena el grave igual y luego con una al reves, dos veces. | `AJ:811` | idem | HERRAMIENTA |
| (resultado `lPru`, 16,290 424x40, amarillo) | texto | — | — | «Sonando: ...» / «Polaridad: AL REVES (...)» / «Polaridad: IGUAL por las dos.» / avisos de error (`EstadoPrueba()` `SalaLocal.cs:457`). Se refresca cada 500 ms. | `AJ:813` | — | — |
| (nota) **«Polaridad: el grave suena igual por las dos y luego con una al\nreves, dos veces. Si AL REVES se oye con MAS grave, una\nbocina esta conectada al reves (rojo con negro).»** | texto | — | — | — | `AJ:815` | — | — |
Observacion: la prueba abre su PROPIA salida (`CreaWaveOut()`, `SalidaSonido.cs:246`: `WaveOutPropio`, no la salida nueva de la rocola) — NO determine si esa ruta pasa por el volumen del dueno/por la tarjeta elegida en Ctrl+F4 -> Sonido.

### 3.3 SUB-HOJA ECUALIZADOR (`pEq`, `AJ:821`, x16 y100 928x398, `Name="SonidoEq"`; se abre desde «Ecualizador...»)
Dos tarjetas. Visible solo con `verEq`; esconde las tarjetas «EL MODO NOCHE» y «EL BILLAR».
Tarjeta **«ECUALIZADOR»** (`tEq`, 456x398):
| Rotulo | Tipo | Clave | De f. | Que hace | Linea | Gris | Dx |
|---|---|---|---|---|---|---|---|
| **«31 Hz»**, **«63 Hz»**, **«125 Hz»**, **«250 Hz»**, **«500 Hz»**, **«1 kHz»**, **«2 kHz»**, **«4 kHz»**, **«8 kHz»**, **«16 kHz»** (10 filas, y=40+30*i; valor a la derecha «+x,x dB»/«0 dB») | 10 deslizadores 0-48 (= medios dB +24; -12..+12 dB en pasos de 0,5), `Name="SonidoEqBanda0..9"` (270 de ancho) | `eq_dueno=` (memoria NORMAL) y `eq_dueno_billar=` (memoria del BILLAR): elige la que corresponde a `local_auto` | 0 en todas | Curva del dueno que se suma a la cadena nueva (A y B). Se oye al momento; el cambio se guarda al soltar (0,5 s quieto). | `AJ:862-878`, `EqDuenoCambiaBanda` (`Form1.EcualizadorDueno.cs`) | Una banda con `Hz >= 0,45*tasa` no vale (`EcualizadorDueno.Vale`); la cadena sale siempre a 44,1 kHz (g604). | ACTIVO (comprobado: `RocolaOs.CadenaNueva.cs:455-` usa `RocolaOsEqDuenoPieza`) |
| **«Todo en 0»** (`bEqCero`, 16,346 204x34, `Name="SonidoEqCero"`) | boton | — | — | Pone en 0 la memoria en uso (la del modo billar si esta puesto). | `AJ:879-881` | — | HERRAMIENTA |
| **«Sin ecualizador»** / **«Ponerlo (N s)»** (`bEqSin`, 236,346 204x34, `Name="SonidoEqSin"`) | boton | no se guarda | — | E1: quita el ecualizador 15 s para oir la diferencia; otro toque, mover algo o salir de la hoja lo vuelve a poner. | `AJ:883-885` | — | HERRAMIENTA |
Tarjeta **«LA CURVA»** (`tEqC`, x472):
- Renglon `lEqUsa` (`SonidoEqUsando`): **«Usando: la del modo billar»** o **«Usando: la normal (modo billar apagado)»** (+ « - quitado para comparar»). 
- Nota: **«Cada una se guarda aparte y cambia sola al prender o\napagar el modo billar.»** (`AJ:837`)
- Dibujo `CurvaEqView` (16,98 424x168, `SonidoEqCurva`): curva fija, la tuya y la suma; solo se ve, no se toca. **Dibujo.**
- **«Volver al sonido»** (`bVolverEq`, 16,346 424x34) — vuelve a las dos tarjetas. HERRAMIENTA (navegacion).

### 3.4 SUB-HOJA NOCHE (`pNoche`, `AJ:890`, `Name="SonidoNoche"`; se abre desde «Graves, corte y madrugada...»)
Tarjeta izquierda **«DE NOCHE, MENOS GRAVE HACIA AFUERA»** (`tNocG`):
| Rotulo | Tipo | Clave | De f. | Que hace | Linea | Gris | Dx |
|---|---|---|---|---|---|---|---|
| **«Graves de noche»** (+ valor «apagado»/«−N dB») | deslizador 0-12 paso 1 (`barGraN`, 16,95) | `noche_graves=` | 8 | Cuantos dB se quitan de los graves (de 120 Hz para abajo) de noche con la misma bajada de una hora. | `AJ:896-902`; consumido en `SON:147,269` -> `SalaLocal.GravesNocheDb` y `RocolaOs.NocheVideo.cs:43` | Gris cuando no hay noche viva (modo noche apagado y sin «Probar») sin texto de motivo | ACTIVO |
| nota **«Lo de 120 Hz para abajo baja estos dB, con la misma bajada de\nuna hora: es lo que mas atraviesa el muro. 8 de fabrica.»** | texto | — | — | — | `AJ:900` | — | — |
| **«Cortar el grave mas hondo»** (+ valor «apagado»/«NN Hz») | deslizador 0-9 (0 = apagado; k = 30+10k Hz: 40..120), (`barCorN`, 16,185) | `noche_corte=` (Hz) | 80 (barra = 5) | Quita el grave hondo de noche sin mover los picos. | `AJ:903-911` | Gris sin noche viva | ACTIVO (`RocolaOs.CadenaNueva.cs:464`, `Billar2.cs:116`) |
| nota **«De noche quita lo de debajo, sin mover los picos (el bombo\ny el 808 mas secos). 80 Hz de fabrica; a la izquierda, nada.»** | texto | — | — | — | `AJ:908` | — | — |
| nota larga: **«Juntos (8 dB y 80 Hz), medido con canciones de prueba: afuera\n3 dB menos de graves y 5,7 menos de golpes que la noche de\nantes; dentro se oye 1,4 dB mas bajito. Nada medido en el\nbar. El corte nuevo vale desde la siguiente cancion.»** | texto | — | — | — | `AJ:912` | — | — |
| **«Probar la noche»** / **«Quitar prueba»** (`bNocheP`, 16,300 204x32, `SonidoNocheProbarHoja`) | boton | no se guarda | — | Lo mismo que «Probar» de la pagina principal. | `AJ:913-914` | — | HERRAMIENTA — **DUPLICADO** de `bNoche` («Probar»), misma accion `PruebaNoche()` |
Tarjeta derecha **«DE MADRUGADA»** (`tNocM`):
| **«Mas bajo de madrugada»** | interruptor (`swMad`, `SonidoNocheMadrugada`) | `noche_madrugada=` | ON | Segunda bajada (otra hora) hasta un % mas bajo, con graves a 12 dB y el corte. | `AJ:919-920` | — | ACTIVO |
| (valor `vMad`) y deslizador 50-90 (`barMad`, 16,70) | deslizador | `noche_madrugada_pct=` | 70 | Cuanto se oye de madrugada (nunca mas que el de la noche: si es mayor muestra «N % (noche)»). | `AJ:921-924` | Gris salvo noche encendida Y madrugada encendida, o probando la madrugada | ACTIVO |
| **«Desde las»** (+ valor «N h») | deslizador 22-30 (= hora 22..6; `% 24`) (`barMadH`, 16,126) | `noche_madrugada_desde=` | 1 (barra 25) | Hora en que empieza la madrugada. | `AJ:925-930` | Igual que el anterior | ACTIVO |
| nota **«Desde esa hora, otra bajada de una hora hasta este porcentaje\n(nunca mas alto que el de la noche), con los graves de noche\na 12 dB y el corte del grave. A las 7 todo sube en 20 s, como\nsiempre. Medido al 70 %: afuera 6,5 dB menos de graves y 9,3\nmenos de golpes; dentro se oye 3,8 dB mas bajito.»** | texto | — | — | — | `AJ:931` | — | — |
| **«Probar la madrugada»** / **«Quitar prueba»** (`bMadP`, 16,250) | boton | no se guarda | — | Pone toda la madrugada ya, hasta otro toque. | `AJ:932`; `PruebaMadrugada()` `SON:189` | — | HERRAMIENTA |
| nota **«Lo que mas pesa suele no ser del programa: puertas, ventanas\ny bocinas pegadas al muro del vecino o en una esquina.»** | texto | — | — | — | `AJ:934` | — | — |
| **«Volver al volumen»** (`bVolverNoche`, 16,346 424x34, `SonidoNocheVolver`) | boton | — | — | Cierra la sub-hoja. | `AJ:935-936` | — | HERRAMIENTA (navegacion). El rotulo esta desfasado: ya no hay «volumen» en la pagina principal, la tarjeta se llama «EL MODO NOCHE». |

### 3.5 Tarjeta «TU BIBLIOTECA» (`tBib`, x16 y508 928x160)
Solo un texto (`hint`, 16,40 896x104), SIN mandos: **«Cada cancion se mide sola de fondo, lo mas rapido que deja la musica: el volumen\nfijo de cada una, su pico real y su ficha de calidad (Ctrl+F4 -> Cadena -> Biblioteca).»** + (si `durScanLeft > 0`) **«\nDuraciones: faltan N.»** + **«\nLa cadena de sonido y la salida: Ctrl+F4 -> Sonido y Cadena.»** (`AJ:942-944`, texto en `updateLabels` 999; gancho g579). Dx: texto informativo (remite a Ctrl+F4).

### 3.6 Fila «Tipo de disco» (en la pagina, fuera de tarjeta; `AJ:952-987`)
| Rotulo | Tipo | Clave | De f. | Que hace | Linea | Dx |
|---|---|---|---|---|---|---|
| **«Tipo de disco»** (`lDskT`, 252,678) | rotulo | — | — | — | `AJ:953` | — |
| **«Automatico»** (`bDskA`, 408,676 122x34) | boton de eleccion (3 exclusivos, el activo se pinta azul) | `disco=` (`auto`/`ssd`/`hdd`) | auto | Deja que la rocola mida si la musica esta en SSD o disco duro. | `AJ:955` ; `AplicaPerfilDisco()` `Form1.cs:292` | ACTIVO |
| **«SSD»** (`bDskS`, 538,676 104x34) | idem | `disco=ssd` | — | Fuerza el modo SSD (mas lecturas a la vez). | `AJ:956` | ACTIVO |
| **«Disco duro»** (`bDskH`, 650,676 142x34) | idem | `disco=hdd` | — | Fuerza el modo disco duro (de uno en uno). | `AJ:957` | ACTIVO |
| (texto `lDskS`, 252,712) | texto | — | — | **«Lo mide sola y se adapta a cada unidad.   Medido: <texto>»** o **«Fijado a mano: SSD|disco duro.   Medido: <texto>»** (`perfilTexto` o «aun sin medir»). | `AJ:958,974-976` | — |
Al fijar a mano se borra lo medido por unidad (`discoLento`, `discoMediana`).
NOTA: la tarjeta «TU BIBLIOTECA», esta fila del disco, «Dejar como de fabrica» y el subtitulo se siguen viendo tambien DENTRO de las dos sub-hojas (Ecualizador y Noche), porque `pintaPag` solo esconde `tVol`/`tBil` y deja visible todo lo demas de la pagina Sonido.

### 3.7 Pie de la pagina
`bReset` («Dejar como de fabrica») y `bOk` («Listo»): ver 1.4.

---------------------------------------------------------------------------------------------------

## 4. PESTANA IMAGEN (f3Pagina 1) — titulo «Imagen y rendimiento» (`PaginaImagen`, `REN:1583`)

Pagina 960x636. Dos columnas: izquierda (tarjetas ESTE EQUIPO y LA PROPUESTA + botones inferiores), derecha (tarjeta de 456x624 con tres hojitas).

### 4.1 Tarjeta «ESTE EQUIPO» (`tMide`, x16 y4 456x400, acento azul)
| Rotulo exacto | Tipo | Clave | Que hace | Linea | Dx |
|---|---|---|---|---|---|
| **«Medir este equipo»** (`bMedir`, 16,40 208x36) | boton | no se guarda | Cierra la ventana, mide 6 pantallas y los efectos con la pantalla libre (unos minutos) y vuelve a abrirse en Imagen con los numeros. Alimenta la tabla, «LA PROPUESTA» y los costes. | `REN:1605`, click 1925 (`f3Medir = true`) | HERRAMIENTA |
| **«Diagnóstico completo»** (`bDiag`, 232,40 208x36) | boton | no se guarda | Varias escenas duras, tirones, procesador por hilo e informe a un archivo (`DiagnosticoCompleto.cs`, 3 a 6 min); la ventana vuelve sola. | `REN:1609`, click 1931 | HERRAMIENTA |
| (texto `lTarda`, 16,82) | texto | — | **«Medir: unos minutos. Diagnóstico: 3 a 6 min e informe.\nIncluyen el estado extendido. Música actual, o una muda.»**; cambia a `diagResumen` (verde) o al contexto de la medida de caratulas. | `REN:1613-1616` | texto |
| cabecera de tabla (5 rotulos): **«PANTALLA»**, **«CUADRO»**, **«PROCESO»**, **«TARJETA»**, **«CUADROS/S»** | texto | — | Tabla de 6 filas, una por pantalla medida (`NombreEscena`, `REN:499`): **«Pasando de pagina»**, **«Cambiando de letra»**, **«Escribiendo en el buscador»**, **«Entrando a discos»**, **«Pantalla de atraccion»**, **«Estado extendido»**; cada fila con ms de cuadro, ms de procesador, ms de espera a la tarjeta y cuadros por segundo. Sin medir: oculta y dice **«Aun sin medir.\n\nAqui no hay ningun numero porque ninguno seria de verdad: los de este equipo salen de medirlo.»** | `REN:1624-1642` | texto/dibujo |
| `lTecho`, `lSinMus`, `lVer` | texto | — | «lo que frena» («Cada cuadro: N ordenes de dibujo (N a la tarjeta), N pantallas.»), advertencias («OJO: no se pudo poner ninguna cancion y se midio en\nsilencio...», «OJO: esta tarjeta no deja soltar el monitor...»), «La peor: "X", N ms: N cuadros/s...», «Cabe en los N de esta pantalla: no hace falta bajar nada.» / «Para N (pantalla de N Hz) hace falta N ms o menos.», paginas P95/P99, o «Esta rocola NO esta dibujando con la tarjeta grafica.\nPor ese camino el techo son 24 cuadros por segundo...». | `REN:1643-1648, 1831-1916` | texto |

### 4.2 Tarjeta «LA PROPUESTA» (`tProp`, x16 y412 456x160, acento naranja)
| **«Aplicar lo recomendado»** (`bApli`, 16,112 208x34) | boton | — | Pone los niveles y ahorros que salieron de la medida; en gris si no hay propuesta, si la medida es de otro perfil/resolucion o si no hay tarjeta. Aviso: «Graficos ajustados a este equipo». | `REN:1655`, click 1962 | HERRAMIENTA |
| **«Solo Performance»** (`bSoloPerf`, 232,112 208x34) | boton | — | Enciende los 13 ahorros de Performance sin tocar los efectos; en gris si ya estan todos. Aviso «Performance encendido». | `REN:1658`, click 1973 | HERRAMIENTA — **DUPLICADO** con el boton «Performance» de «Todo de golpe» (que ademas deja efectos en Alto) y con los 13 interruptores de la hojita Performance |
| texto `lProp` (16,36 424x70): **«Sin medir todavia. La propuesta sale de lo que se mida en ESTE equipo, no de una lista de equipos buenos y malos escrita a mano.»**, o **«Poner <que>. <meta> <comprobado>»**, o **«Nada que cambiar: ...»**, **«Esta medida corresponde a otro perfil o resolucion. Vuelve a medir antes de aplicar una propuesta.»**, **«Sin tarjeta grafica no hay nada que proponer aqui: bajar efectos no sube un techo que no es de la tarjeta.»** | texto | — | — | `REN:1653,1839-1916,2164-2214` | texto |

### 4.3 Botones inferiores de la columna izquierda (directamente en la pagina)
| **«Comparar perfiles»** (`bHistorial`, 328,590 144x38) | boton; en gris si no hay historial | — | Abre una ventana modal (`ShowCoverHistory`, `CAR:82`) con una tabla de las ultimas 12 pruebas de carga de caratulas (titulo **«COMPARACIÓN DE CARGA DE CARÁTULAS»**, columnas Perfil / Resolución / Inicio / P95 / P99 (ms) / FPS / Listas/pedidas / GPU previas / Hora / audio, boton «Cerrar»). | `REN:1617`, `CAR:47-98` | HERRAMIENTA |
| **«Graficos como de fabrica»** (`bResetG`, 16,590 300x38) | boton | — | Efectos a Alto, `fpsTope=0`, ondas/cubos a 60, los 5 interruptores a ON, los 13 ahorros OFF. NO toca Fondo, Detalles, Colores ni Pantalla. | `REN:1741`, click 1980 | HERRAMIENTA |

### 4.4 Columna derecha: tarjeta con 3 hojitas (`MontaFluidezGrafica`, `FLU:25`)
Tres pestanitas dentro de la tarjeta (136x28, y6, x16+144*i): **«Efectos»**, **«Fluidez»**, **«Performance»** (repetidas en cada hojita). Cambiar = `selectedSheet`.

#### 4.4.1 Hojita «Efectos» (tarjeta `tEfe`, `REN:1602`)
Texto `lGen` (16,38): **«Todo de golpe:»** (+ «        (ahora esta a medida)» si los 6 efectos no coinciden). 
Cuatro botones **«Bajo»**, **«Medio»**, **«Alto»**, **«Performance»** (`bGen`, y58; 92 / 92 / 92 / 124 de ancho): `AplicaPresetGrafico(k)` (`REN:2014`): pone los 6 efectos al nivel, y — salvo en «Alto» — enciende los 13 ahorros y apaga el reflejo de la estrella (`estrellaEspejo`). De f.: «Alto» activo. Dx: HERRAMIENTA (preajuste).
Seis efectos, cada uno con 3 botones **«Bajo»/«Medio»/«Alto»** (`bNiv`, 96x26 en y+22) y el coste medido a la derecha («-N.N ms» / «no se nota» / «ya esta abajo» / «sin medir» / «no hizo falta»), filas cada 52 px desde y=94 (`REN:1684-1700`); lo que se pierde en cada nivel se muestra abajo (`lPierde`, 280 de ancho) como **«<Efecto> en <nivel>:\n<texto>»**:
| Rotulo (`Nombre`) | Clave | De f. | Bajo | Medio | Alto | Dx |
|---|---|---|---|---|---|---|
| **«Nieblas y nebulosas»** | `nieblas=` (0/1/2) | 2 (Alto) | «Cielo liso: sin las manchas de color del genero.» | «Se queda la nebulosa de color y se va el velo de encima.» | «Nebulosa de color y velo, las dos capas.» | ACTIVO PARCIAL: con el cielo vivo de Rocola OS y `nebulosas=0` (de fabrica, gancho g320) la «nebulosa» no se dibuja; solo queda el velo, asi que Medio = Bajo a la vista y solo Alto se ve. |
| **«Cuantas estrellas»** | `estrellas=` (% 30/60/100) | Alto (100) | «Un tercio de las estrellas: el cielo se ve bastante mas vacio.» | «Seis de cada diez. De lejos casi no se distingue.» | «Todas.» | ACTIVO |
| **«Aurora del horizonte»** | `espectro=` (% 0/30/55) | Alto (55) | «Apagada: el suelo deja de teñirse con la musica.» | «A media altura: se sigue viendo latir, mas discreta.» | «Sube hasta media pantalla en los golpes fuertes.» | ACTIVO (la aurora «G» de Rocola OS, `aurora_vibra`, se dibuja encima; este mando sigue fijando la altura de la de XP) |
| **«Patron nuevo de estrellas»** | `patron=` | Alto | «Nunca: el cielo se queda con las estrellas que tiene.» | «Cada tres minutos en vez de cada uno.» | «Cada minuto, con las dos constelaciones cruzandose.» | ACTIVO |
| **«Estrellas fugaces»** | `fugaces=` | Alto | «Ninguna.» | «Una cada 15-30 segundos, en vez de dos cada 7-16.» | «Hasta dos a la vez, cada 7-16 segundos.» | ACTIVO |
| **«Zoom al entrar a un disco»** | `animacion=` | Alto | «Sin animacion: el disco se abre de golpe.» | «El vuelo dura 160 ms en vez de 260.» | «El vuelo completo, 260 ms.» | ACTIVO |
(Definidos en `Efectos()` `REN:133-162`; guardados por `PonNivel`/`LeeNivel` `REN:173-200`; todos se aplican con `AplicaEfectosGpu()` -> `gpuPanel.*`, `REN:205-260`.)
Cinco interruptores debajo de las filas (`REN:1714-1734`, empiezan en y=94+6*52+8=414, cada 30 px, en `tEfe`):
| Rotulo | Clave | De f. | Que hace | Gris | Dx |
|---|---|---|---|---|---|
| **«Ocultar caratulas en hojeo rapido»** | `hojeo_ligero=` | ON | Mientras la pagina esta en movimiento se aligera (sin caratulas). | Solo con tarjeta (`SoloConTarjeta(sw)`) | ACTIVO (`albumView.HojeoLigero`) |
| **«Ocultar discos en reposo con musica»** | `muro_reposo=` | ON | La pared se oculta en reposo con musica (de ahi sale el «estado extendido»). | Solo con tarjeta | ACTIVO |
| **«Estado ampliado en reposo»** | `estado_expandido=` | ON | Muestra el estado extendido en reposo. | Necesita «Ocultar discos en reposo con musica»: texto **«Necesita: la de arriba»** (`REN:2001`) | ACTIVO |
| **«Lista de canciones transparente»** | `canciones_transparentes=` | ON | La lista de canciones del disco deja ver el fondo. | Solo con tarjeta | ACTIVO |
| **«Miniaturas provisionales durante la carga»** | `caratulas_lod=` | ON | Mientras llegan las caratulas se ven versiones chicas. | Solo con tarjeta | ACTIVO (`albumView.PortadasLod`) |

#### 4.4.2 Hojita «Fluidez» (`FLU:33-120`)
Dos grupos (y=54 y y=212), cada uno con rotulo (`normal`), descripcion y 3 botones **«24 FPS»**, **«50 FPS»**, **«60 FPS»** (136x36):
| Rotulo | Clave | De f. | Descripcion exacta | Gris | Dx |
|---|---|---|---|---|---|
| **«Ondas de sonido»** | `anim_ondas_fps=` | 60 | «Frecuencia de la aurora y sus ondas reactivas.\nNo cambia la calidad del sonido ni su análisis.» | Solo con tarjeta | ACTIVO (`gpuPanel.OndasFps`) |
| **«Todos los cubos»** | `anim_cubos_fps=` | 60 | «Cadencia del giro, bamboleo y transiciones de cubos.\nNo cambia su calidad, carga ni la respuesta al toque.» | Solo con tarjeta | ACTIVO (`gpuPanel.CubosFps`) |
Nota inferior (`note`, 16,382): **«60 FPS: máximo detalle temporal. 50 FPS: intermedio.\n24 FPS: menos actualizaciones de estas animaciones.\n\nSon objetivos visuales, no el límite general de FPS.\nLa cadencia real depende del equipo y de la pantalla.\nSe guardan al momento. De fábrica: 60 / 60.»**

#### 4.4.3 Hojita «Performance» (`LlenaHojaPerformance`, `REN:2031`) — 13 ahorros en 5 hojitas
Cabecera fija: **«Casi igual, más ligero»** (`tit`, 16,42) y **«Para equipos modestos: menos trabajo para la tarjeta con\ncambios que casi no se notan. Performance los enciende.»**. Cinco pestanitas (78x28, y102): **«Cielo»**, **«Grano»**, **«Aurora»**, **«Estrella»**, **«Estado»** (`GrupoAhorro`, `REN:2029`). Cada ahorro: interruptor + 2 renglones de explicacion + una linea con lo medido en este equipo (`TextoAhorro`: «Sin medir. «Medir este equipo» lo prueba aquí.» / «No hizo falta probarlo: la pantalla ya llegaba.» / «Esta tarjeta no puede: se dibuja como siempre.» / «Medido aquí: -N.N ms por cuadro.» / «Medido aquí: no se nota en este equipo.»). Todos **OFF de f.**, se encienden con el preset Performance/Medio/Bajo o «Solo Performance». Todos van en gris cuando no hacen nada ahora (`NecesitaMotivo`... salvo el #10) con un texto de motivo (`MotivoSinAhorro`, `REN:387`), y todos con `SoloConTarjeta`.
| # | Hojita | Rotulo exacto (`NombreAhorro`, `REN:327`) | Clave | Explicacion exacta | Motivos de gris (texto exacto) | Dx |
|---|---|---|---|---|---|---|
| 0 | Cielo | **«Cielo a media resolución»** | `cielo_media=` | «El cielo, las nebulosas y la vía láctea se pintan a la mitad\ny se estiran una vez: casi idéntico, un cuarto de píxeles.» | «No disponible: esta tarjeta no admite este ahorro» / «Necesita: Nieblas y nebulosas en Medio o Alto (Efectos)» | ACTIVO (no determine si el gancho g122/g123 de Rocola OS deja util este ahorro cuando las nebulosas estan apagadas; el codigo lo sigue ofreciendo) |
| 1 | Grano | **«Grano y viñeta en una pasada»** | `grano_vineta=` | «Grano y viñeta mezclados a la vez: la pantalla se lee y escribe\nuna vez y no dos. El grano queda también sobre las estrellas.» | «Sin efecto: Fondo sin grano (Performance)» / «Necesita: Viñeta suave (Fondo)» / «Sin efecto: ya va dentro del cielo (Fondo en una sola capa)» | ACTIVO |
| 2 | Cielo | **«Fondo en una sola capa»** | `fondo_capa=` | «El grano y la viñeta van dentro del cielo y solo se pintan\ncuando cambia. Casi igual; el grano, algo más grueso.» | «Necesita: Cielo a media resolución (arriba)» / «Necesita: Nieblas y nebulosas en Medio o Alto (Efectos)» | ACTIVO |
| 3 | Cielo | **«Cielo a un cuarto de resolución»** | `cielo_cuarto=` | «El cielo a un cuarto: las nebulosas ya vienen de ese tamaño.\nAlgo más suaves; pasar de página pesa mucho menos.» | idem #2 | ACTIVO |
| 4 | Estado | **«Estado extendido opaco»** | `estado_opaco_perf=` | «Fondo sólido en el estado extendido: deja de transparentar\nel cielo y evita dibujar sus capas bajo esa zona.» | «Necesita: Estado ampliado en reposo (Imagen)» / «Necesita: Ocultar discos en reposo (Imagen)» | ACTIVO |
| 5 | Aurora | **«Aurora con menos columnas»** | `aurora_ligera_perf=` | «La cortina y su filo usan la mitad de segmentos.\nLa música sigue guiando la forma, algo más suave.» | «Necesita: Aurora del horizonte en Medio o Alto» | ACTIVO |
| 6 | Aurora | **«Sin reflejo de aurora en reposo»** | `reposo_sin_reflejo=` | «Con el estado abierto se omite el reflejo bajo el horizonte.\nLa aurora principal y la reacción a la música siguen igual.» | estado extendido (arriba) / «Sin efecto: el estado opaco ya tapa ese reflejo» / aurora / «Necesita: Reflejo de la aurora (Fondo / Cielo vivo)» | ACTIVO |
| 7 | Estrella | **«Sin estela de estrella en reposo»** | `reposo_sin_estela=` | «En reposo se dibuja la estrella sin sus copias de estela.\nConserva sus giros, gestos y ayuda; vuelve al navegar.» | estado extendido / «Necesita: Astro principal en el cielo (Detalles)» / «Necesita: Estrella viajera con orbitas (Fondo)» / «Necesita: Ecos de color de la estrella (Fondo)» | ACTIVO |
| 8 | Estrella | **«Corona de estrella compacta»** | `corona_compacta=` | «Los dos halos grandes de la estrella cubren menos espacio.\nEl cuerpo, el polvo y sus movimientos siguen completos.» | «Necesita: Astro principal en el cielo (Detalles)» / «Necesita: Corona estelar (Fondo / Estrella)» | ACTIVO |
| 9 | Estado | **«Color directo del estado extendido»** | `estado_color_directo=` | «El estado toma el nuevo color de una vez, sin transición.\nEvita redibujarlo por cada paso del cambio de canción.» | estado extendido (arriba) | ACTIVO |
| 10 | Grano | **«Fondo sin grano»** | `sin_grano_perf=` | «Quita la textura de grano del cielo, también en su caché.\nConserva el degradado, las nebulosas y la viñeta.» | solo «No disponible: esta tarjeta no admite este ahorro» | ACTIVO |
| 11 | Aurora | **«Aurora sin velo inferior»** | `aurora_sin_suelo=` | «Omite el velo de luz que ocupa la zona bajo el horizonte.\nConserva la cortina, el filo y las ocho bandas de música.» | «Necesita: Aurora del horizonte en Medio o Alto» | ACTIVO |
| 12 | Aurora | **«Halo de aurora compacto»** | `aurora_halo_compacto=` | «Estrecha el resplandor de la cresta de la aurora.\nConserva su línea luminosa, la cortina y el horizonte.» | idem | ACTIVO |
Orden de las filas dentro de cada hojita = indice ascendente (`GrupoDeAhorro = {0,1,0,0,4,2,2,3,3,4,1,2,2}`, `REN:2030`): Cielo {0,2,3}, Grano {1,10}, Aurora {5,6,11,12}, Estrella {7,8}, Estado {4,9}. Cada fila mide 86 px (`altoFila`).
Texto fijo debajo de las hojitas (`REN:2118-2134`): **«Automático: mapas y reloj por recuadros»** + **«Reutilizar mapas y texturas; no subir textos ocultos.\nJuntar órdenes y no repetir el cielo. Misma imagen.»** (esto NO es un mando: dice que hay optimizaciones siempre activas); una cuenta («En "X": N órdenes por cuadro,\nN a la tarjeta; N pantallas pintadas.») y la nota **«De fábrica, apagados. Se guardan al momento.»**

---------------------------------------------------------------------------------------------------

## 5. PESTANA DETALLES (f3Pagina 2) — titulo «Detalles que dan vida» (`PaginaDetalles`, `REN:1007`)

Dos tarjetas (456x280, x16 y x488, y4): **«AL PEDIR CANCIONES»** (verde (150,220,180)) y **«EL FONDO Y LA BARRA»** (azul). Seis interruptores (filas cada 72 px desde y=40, cada uno con su explicacion de 2 renglones debajo). Sin dependencias ni gris (no usan `SoloConTarjeta`; algunas tambien funcionan en el dibujo por CPU).
| Rotulo exacto | Clave | De f. | Explicacion exacta | Linea (nombre / creacion) | Dx |
|---|---|---|---|---|---|
| **«Decir cuando suena tu cancion»** | `turno=` | ON | «Al pedir una cancion, el aviso dice que puesto ocupa y cuantos\nminutos faltan, en vez de solo "Cancion agregada".» | `REN:1022` / 1042 | ACTIVO (`Form1.cs`, `SuenaVivoGpu.cs`) |
| **«Marcar los discos que ya pediste»** | `marca_cola=` | ON | «Un palomito verde en la esquina de los discos de los que ya hay\nalgo pedido o sonando, para no volver a pedir lo mismo.» | `REN:1023` | ACTIVO |
| **«Ensenar las portadas de la cola»** | `cola_portadas=` | ON | «En la capsula de "En cola", las caratulas de las tres proximas.\nSi hay mas de tres, la ultima lleva un "+2".» | `REN:1024` | ACTIVO |
| **«Que el fondo tome el color de la portada»** | `fondo_portada=` | ON | «Del disco se toma SOLO de que color es. Lo oscuro y lo vivo lo\nsigue mandando el genero: ninguna portada estropea la pantalla.» | `REN:1025` | ACTIVO |
| **«Media vuelta al cambiar de cancion»** | `relevo=` | ON | «El cubito de la barra de abajo gira media vuelta y la portada\nnueva aparece en el camino, en vez de cambiar de golpe.» | `REN:1026` | ACTIVO |
| **«Astro principal en el cielo»** | `luna=` (OJO: no es `luna_activa=`) | ON | «Estrella de color musical y corona en GPU.\nEl renderizador CPU conserva la luna clasica.» | `REN:1027` | ACTIVO (nombre confuso: es LA ESTRELLA, no la luna) |
Pie (`lPie`, 16,508): **«Nada de esto le quita ni le pone rendimiento a la rocola: no son las perillas de la pestaña de Imagen,\nque ahi si se cambia trabajo por bonito. Estas son de gusto, y apagarlas no gana nada mas que quitarlas\nde la vista. Lo que se toque aqui se guarda al momento.»**
**«Detalles como de fabrica»** (`bResetD`, 16,572 300x38): pone los 6 a ON. HERRAMIENTA.

---------------------------------------------------------------------------------------------------

## 6. PESTANA COLORES (f3Pagina 3) — titulo «Colores del fondo» (`PaginaColores`, `REN:1413`)

Cuatro tarjetas apretadas de 928 de ancho; en cada una un texto y una fila de botones de eleccion exclusiva (192x30, separados 200 px; el elegido se pinta azul). Cada cambio llama a `RepintaFondo()` (el fondo cambia al instante detras de la ventana).
| Tarjeta | Rotulo exacto de los botones | Clave | De f. | Que hace | Texto de la tarjeta | Gris | Dx |
|---|---|---|---|---|---|---|---|
| **«DE QUE COLOR ES CADA CANCION»** (y2, 148 alto) | **«Disco 20%»**, **«Mitad y mitad»**, **«Disco 100%»** (valores 20/50/100) | `portada_manda=` (%) | 50 (Mitad y mitad) | Cuanto manda el tono de la portada del disco (frente al genero) en el acento. | **«Los botones dan al tono del DISCO un peso de 20%, 50% o 100% en el acento; el resto viene del GENERO.\nPaleta completa (en Fondo): hasta ocho colores del disco. BTS/Bangtan con genero conserva el morado fijo.\nSin genero reconocido, manda todo el tono disponible del disco, incluso con Mitad y mitad.\nSe conservan brillo, viveza y degradados del cielo; no se copia el RGB de la portada como un fondo plano.»** | Los tres botones en gris si «Que el fondo tome el color de la portada» (Detalles) esta apagado: **«Que el fondo tome el color\nde la portada (Detalles)»** (nota `lNec1`, 620,108) | ACTIVO |
| **«CUANTO AZUL»** (y154, 134 alto) | **«Poco azul»**, **«Normal»**, **«Todo azul»** (35/70/100) | `cielo_azul=` (%) | 100 (Todo azul) | Cuanto azul noche lleva el medio del cielo. | **«El medio del cielo es azul noche y casi no depende de la cancion, a proposito: es lo que hace que parezca cielo.\nBajando el azul, el color de la cancion sube desde el horizonte y tine mucha mas pantalla.»** | — | ACTIVO |
| **«CUANTO NEGRO»** (y292) | **«Mas negro»**, **«Normal»**, **«Menos negro»** (58/42/30) | `cielo_negro=` (%) | 42 (Normal) | Donde acaba el negro de arriba y empieza el azul. | **«Arriba del todo el cielo es casi negro, y ahi es donde mejor se ven las estrellas. Este es el punto donde acaba\nese negro y empieza el azul: mas negro deja una noche mas cerrada, menos negro deja una pantalla mas encendida.»** | — | ACTIVO |
| **«CUANTO AIRE HAY EN EL CIELO»** (y430, 146 alto) | **«Plano»**, **«Suave»**, **«Normal»**, **«Fuerte»** (0..3) | `cielo_aire=` | 2 (Normal) | Cuanto se apagan, enrojecen y centellean las estrellas de abajo. | **«En un cielo de verdad, mirando al horizonte se atraviesa muchisimo mas aire que mirando arriba: las estrellas\nde abajo salen mas apagadas, tiran a naranja y centellean mucho mas. Eso es lo que le da FONDO al cielo.\nY ademas le deja el sitio al resplandor del genero, que vive justo ahi abajo. En PLANO salen todas iguales.»** (si no hay tarjeta, la ultima frase se cambia por **«AHORA MISMO esta rocola dibuja SIN tarjeta grafica: esto se guarda, pero aqui no se va a ver.»**) | — | ACTIVO |
Pie (`lPie`, 330,580 460x46): **«La pared esta detras de esta ventana: toca una y mirala.\nTodo se guarda al momento. El coste depende del equipo:\ncompruebalo con el medidor (Imagen).»**. **«Colores como de fabrica»** (`bReset`, 16,580 300x38): `PesoPortada("50")`, `AzulCielo("100")`, `CorteCielo("42")`, `PasoDelAire("2")`; aviso verde. HERRAMIENTA.

---------------------------------------------------------------------------------------------------

## 7. PESTANA FONDO (f3Pagina 4) — titulo «El fondo y sus adornos» (`PaginaFondo`, `REN:1121`; las hojitas las monta `MontaHojasFondo`, `HF`)

Cinco pestanitas propias (180x32, y4, x=16+186*i): **«Cielo y aurora»**, **«Interfaz»**, **«Estrella»**, **«Cielo vivo»**, **«Pulido»** (`HF:81`); cada una enseña 2 tarjetas de 456x410 en y48 (izquierda x16, derecha x488). Los interruptores se recolocan en filas de 40 px desde y=40 (`HF:44`). TODOS estos mandos son «SoloConTarjeta» (`REN:1396-1397`): sin tarjeta grafica van en gris y la pagina dice (nota `lAdSin`, 340,598): **«Esta rocola dibuja ahora SIN tarjeta grafica...»**; con tarjeta dice (nota `lAd`): **«Todo lo de esta pagina es de la tarjeta grafica: el coste depende\ndel equipo. Pruebalos con musica; se apagan por separado.»**. Boton **«Fondo como de fabrica»** (`bResetF`, 16,594 300x38): enciende todo (y fuerza «Fuerza del detalle natural» a 55 %, `NebNaturalDef`).
Tarjeta, titulo exacto, y sus mandos (todos de f. ON salvo que se diga):
### 7.1 Hojita «Cielo y aurora»
**«CIELO Y AURORA»** (`tAd`, acento (150,190,255)):
| Rotulo exacto | Clave | Que hace | Gris | Dx |
|---|---|---|---|---|
| **«Nebulosas azul / violeta»** (`nebulosasCine`) | `nebulosas_cine=` | Tine las nebulosas de azul/violeta (en vez del color del genero). | — | **SIN EFECTO hoy en Rocola OS (por defecto)**: su unica lectura es el tinte de la nebulosa dentro de `DibujaNieblas`, `D3D9Star.cs:3836-3837,3590`; con el cielo vivo y `nebulosas=0` (de fabrica, `RocolaOs.Cielo.cs:132`) esa nebulosa no se dibuja (`D3D9Star.cs:3822`, gancho g320). Vuelve a hacer algo si se pone `nebulosas=1` en Ctrl+F4 -> Imagen. |
| **«Nebulosas con detalle natural»** (`cieloProfundo`) | `cielo_profundo=` | Hornea la nebulosa «natural» (mapa con relieve) en vez de la clasica. | — | **SIN EFECTO hoy (por defecto)**: solo cambia el mapa `nebTex` (`D3D9Star.cs:3447-3471`), que g320 no dibuja. |
| **«Aurora con bandas mas definidas»** | `aurora_bandas=` | Dos pasadas mas de suavizado en la aurora (apagarlo cuesta MAS, comentario `REN:1111`). | «Necesita: Aurora del horizonte en Medio o Alto» | ACTIVO |
| **«Ondas suaves»** | `ondas_suaves=` | Multiplica tres numeros de la aurora (onda mas suave). | idem | ACTIVO |
| **«Estrellas finas»** | `estrellas_finas=` | Estrellas mas finas. | — | ACTIVO |
| **«Viñeta suave»** | `vineta_suave=` | Oscurece suavemente los bordes. | — | ACTIVO |
| **«Colores del espectro en movimiento»** (`swFlujo`) | `colores_fluidos=` | Los colores de la aurora fluyen con la musica. | — | ACTIVO |
| **«Paleta completa de caratula»** (`swPaleta`) | `paleta_completa=` | Usa hasta ocho colores del disco. | «Necesita: Que el fondo tome el color de la portada (Detalles)» | ACTIVO |
Nota fija: **«La paleta musical fluye por la aurora.\nEl cielo alto conserva su aspecto nocturno.»**
**«DETALLE DE LAS NEBULOSAS»** (`tNat`, acento igual):
| **«Fuerza del detalle natural»** (+ valor «N %») | deslizador 0-100 (`barNat`, 16,106) | `cielo_profundo_fuerza=` | 55 | Cuanta bruma lleva la nebulosa natural. Texto bajo el rotulo: **«Menos bruma deja ver mas el relieve y el degradado.»** | Gris con el texto «Necesita: Nebulosas con detalle natural (hoja Cielo y aurora)» si `cielo_profundo` esta apagado | **SIN EFECTO hoy (por defecto)** (mismo motivo: `nebNaturalFuerza` solo entra en `BakeNatural`, `D3D9Star.cs:3447-3471`, `REN:1321-1325`) |
Notas: **«La fuerza controla el detalle de las nebulosas;\ncada efecto se ajusta por separado.»** y **«Fluidez de ondas y cubos: se ajusta en Imagen.\nColores de carátula y género: se ajustan en Colores.»** (`HF:77-80`).

### 7.2 Hojita «Interfaz»
**«BARRA Y COLA»**:
| **«Halo de seleccion»** | `halo_seleccion=` | Halo alrededor del disco elegido (solo con disco abierto). | — | ACTIVO |
| **«Estado ampliado transparente»** | `estado_transparente=` | El estado extendido deja ver el cielo. | «Necesita: Estado ampliado en reposo (Imagen)» / «Necesita: Ocultar discos en reposo (Imagen)» / «Sin efecto: estado opaco (Performance)» | ACTIVO |
| **«Barra de progreso neon»** | `progreso_neon=` | La barra de abajo como tubo luminoso. | — | ACTIVO |
| **«Neon de progreso intenso»** | `neon_intenso=` | Mas intenso. | «Necesita: Barra de progreso neon (esta hoja)» | ACTIVO |
| **«Progreso ultrafluido»** | `progreso_fluido=` | La barra avanza en cada cuadro. | — | ACTIVO |
| **«Cola ampliada de 12 canciones»** | `cola_doce=` | En el estado ampliado caben 12 (en vez de 3). | Necesita estado ampliado (mismo motivo de arriba) | ACTIVO |
**«INTERIOR Y TRANSICIONES»**:
| **«Interior de discos con cristal»** | `canciones_cristal=` | Interior del disco como cristal. | «Necesita: Lista de canciones transparente (Imagen)» | ACTIVO |
| **«Vidrio por capas y color vivo»** (`extras[0]`) | `glass_capas=` | Capas de vidrio y color vivo. | — | ACTIVO |
| **«Transiciones de vista y seleccion»** (`tactile[0]`) | `transiciones_tacto=` | Transiciones suaves entre vistas. | — | ACTIVO |
Nota (`lExtras`): **«Apagados, vuelven el velo plano dentro del disco\ny las tres canciones del estado ampliado.»**
(Comentario: «Transiciones suaves de color» y «Respuesta inmediata al toque» y «Ondas unidas al estado» se retiraron el 13-10-2026 y ya no tienen mando.)

### 7.3 Hojita «Estrella»
**«SUPERFICIE Y ESTELA»**:
| **«Superficie detallada de la estrella»** | `luna_realista=` | Textura detallada de la estrella. | — | ACTIVO |
| **«Corona estelar»** | `halo_lunar=` | Halo/corona. | — | ACTIVO |
| **«Polvo estelar orbital»** | `polvo_lunar=` | Polvo orbitando. | — | ACTIVO |
| **«Realzar estrella en reposo»** | `luna_protagonista=` | La estrella gana protagonismo en reposo. | — | ACTIVO |
| **«Estrella en 3D girando»** | `estrella_3d=` | La estrella como esfera 3D; apagado vuelve la plana del icono. | — | ACTIVO |
| **«Ecos de color de la estrella»** | `estela_estelar=` | Estela de copias de color. | «Necesita: Estrella viajera con orbitas (esta hoja)» | ACTIVO |
**«MOVIMIENTO Y REPOSO»**:
| **«Estrella viajera con orbitas»** (`extras[1]`) | `luna_activa=` | La estrella viaja por orbitas. | — | ACTIVO |
| **«Ocultar controles en reposo»** (`extras[2]`) | `controles_reposo=` | En el reposo se esconden los controles. | Necesita estado ampliado (arriba) | ACTIVO |
Textos: rotulo gris **«ESTRELLA: superficie, corona y polvo independientes»** (`lMoon`, que ahora esta recolocada como nota de esta tarjeta y no describe a esta tarjeta) y nota **«Al entrar en reposo la estrella gana protagonismo.\nAl tocar los controles el movimiento se calma.\n\nEl estado ampliado se activa en Imagen; ocultar\nlos controles no impide volver a usarlos.»** (`HF:81-84`).

### 7.4 Hojita «Cielo vivo»  (nombre repetido: en Ctrl+F4 -> Imagen hay otro grupo llamado «Cielo vivo»)
**«LA LUNA Y LAS FUGACES»**:
| **«Luna con su fase real»** | `luna_del_cielo=` | La luna del cielo con su fase de verdad (cerca de luna nueva no se ve). | — | ACTIVO (lo respeta tambien la luna de Rocola OS: `RocolaOs.CieloLuna.cs:147`). **DUPLICADO parcial** de Ctrl+F4 -> Imagen -> «La luna en su camino real» (`luna_camino`) |
| **«Lluvias de estrellas en sus fechas»** | `lluvias_estrellas=` | Perseidas (agosto) y Geminidas (diciembre). | — | ACTIVO |
| **«Fugaz al poner una cancion»** | `fugaz_festejo=` | Una fugaz dorada al meter moneda o poner una cancion. | — | ACTIVO (relacionado con Ctrl+F4 «La fugaz dorada con la estela de la fecha», `fugaz_fiesta`) |
Nota: **«La luna sigue su fase de verdad: cerca de la luna nueva\nno se ve. Las lluvias, en sus fechas (agosto: Perseidas;\ndiciembre: Geminidas).»**
**«PROFUNDIDAD, HORA Y REFLEJO»**:
| **«Mas profundidad al pasar de pagina»** | `profundidad_pagina=` | Las nebulosas/velo se corren al pasar de pagina. | «Necesita: Pasar de pagina deslizando (Pantalla)» | ACTIVO (el empuje se aplica a `nebEmpuje`/`hazEmpuje`; con las nebulosas apagadas solo mueve el velo) |
| **«Cielo segun la hora»** | `cielo_por_hora=` | Cielo mas hondo de madrugada y calido al anochecer (tinte de XP). | — | ACTIVO PARCIAL: de dia el cielo lo pinta Ctrl+F4 (`cielo_sol`, DN1: `RocolaOsPintaCielo`, `RocolaOs.CieloEnchufes.cs:365`, «sin el tinte por la hora de XP»); de noche sigue valiendo. **DUPLICADO parcial** de Ctrl+F4 -> Imagen -> «Colores del cielo según el sol» |
| **«Reflejo de la aurora»** | `reflejo_aurora=` | El reflejo de la aurora bajo el horizonte. | «Necesita: Aurora del horizonte en Medio o Alto» | ACTIVO (el piso mojado del clima de Rocola OS se apoya en el) |
Nota: **«Con la hora cambia solo el cielo de abajo: mas\nhondo de madrugada y calido al anochecer.»**

### 7.5 Hojita «Pulido»  (diez opciones del 14-10-2026)
**«COLORES Y DEGRADADOS»**:
| **«Cielo de muchas paradas»** | `cielo_suave=` | Degradado del cielo en doce franjas (sin escalones). | — | ACTIVO |
| **«Colores con mas profundidad»** | `colores_profundos=` | Mezcla de colores «como luz», mas profundos. | — | ACTIVO |
| **«Aurora mas limpia»** | `aurora_limpia=` | Cruces de la aurora mas limpios. | «Necesita: Aurora del horizonte en Medio o Alto» | ACTIVO |
| **«Interfaz sin escalones»** | `interfaz_tramada=` | Degradados de la interfaz con trama (sin quiebres); se rehornea. | — | ACTIVO |
Nota: **«Los colores se mezclan como luz y no como numeros:\nlos cruces salen limpios y vivos. Los degradados,\nsin quiebres ni escalones.»**
**«LA ESTRELLA Y LA PORTADA»** (los cinco primeros con el mismo gris: **«Necesita: Estrella en 3D girando (hoja Estrella)»**, salvo el 10.o):
| **«Estrella con facetas en degradado»** | `estrella_degradado=` | ACTIVO |
| **«La estrella refleja el cielo»** | `estrella_refleja=` | ACTIVO |
| **«Destello nitido en cruz»** | `estrella_destello=` | ACTIVO |
| **«Borde de luz en la estrella»** | `estrella_borde=` | ACTIVO |
| **«Reflejo de la estrella en el horizonte»** | `estrella_espejo=` | ACTIVO (los presets Medio/Bajo/Performance lo apagan) |
| **«Brillo de cristal en la portada elegida»** | `portada_brillo=` | ACTIVO (sin gris) |
Nota: **«La estrella como metal pulido: refleja el cielo y el\ncolor de la cancion. Sin cara, como siempre.»**

---------------------------------------------------------------------------------------------------

## 8. PESTANA PANTALLA (f3Pagina 5) — titulo «La pantalla» (`PaginaPantalla`, `PAN:62`)

Tres botones grandes (300x36, y4, x=16+312*i) que cambian de hojita (`MuestraHoja`): **«La pared y el disco»**, **«Reproducción y carátulas»**, **«La atracción y el estilo»**. TODOS los mandos son `SoloConTarjeta` (en gris sin GL). Pie (`lPie`, 16,508): **«Las ideas que se eligieron del lienzo de bocetos. Solo se ven con la tarjeta grafica: sin ella la pantalla\nsale exactamente como siempre. Ninguna le quita rendimiento que se note; son de gusto, y todo lo que se\ntoque aqui se guarda al momento.»**. **«Pantalla como de fabrica»** (`bReset`, 16,572 300x38): pone todo a ON/0.
Todos los interruptores de f. ON salvo `caratulas_carga` (0) y `caratulas_jpeg` (OFF). Cada interruptor lleva su explicacion de 2 renglones.
### 8.1 Hojita «La pared y el disco»
**«LA PARED Y LAS LETRAS»**:
| Rotulo | Clave | Explicacion | Dx |
|---|---|---|---|
| **«Portada enfocada»** | `portada_enfocada=` | «La portada elegida crece, brilla con su propio color y dice cuantas\ncanciones trae y cuanto dura. Las demas se apagan un poco.» | ACTIVO |
| **«Ficha rápida del disco»** | `ficha_disco=` | «Si el cursor se queda un segundo en un disco, sale una tarjeta con\nsus canciones mas pedidas y cuantas van ya en la cola.» | ACTIVO |
| **«Pasar de página deslizando»** | `pagina_desliza=` | «La pagina vieja sale mientras entra la nueva, columna a columna,\ny el cielo se corre un poco mas despacio: da profundidad.» | ACTIVO |
| **«Barra de letras con lupa»** | `letras_lupa=` | «La letra elegida y sus vecinas se ven mas grandes, y una rayita\ndebajo de cada una dice cuanta musica tiene.» | ACTIVO (`letterBar.LupaGpu`, `Form1.Vistas.cs:640`) |
| **«Guía al mantener el botón rojo»** | `guia_rojo=` | «Rojo + izquierda/derecha: cambiar de letra. Rojo + arriba:\nabrir el buscador. Las flechas brillan al presionarlas.» | ACTIVO (`GuiaRojoGpu.cs:14`) |
**«DENTRO DEL DISCO»**:
| **«Lista grande»** | `lista_grande=` | «Filas mas altas y letra mas grande dentro del disco: se lee de\nlejos. Caben menos canciones por pagina.» | ACTIVO |
| **«Ecualizador en la que suena»** | `eq_sonando=` | «La cancion que suena lleva cuatro barritas que se mueven con\nla musica, en vez del triangulito.» | ACTIVO |
| **«En cola, con los minutos»** | `cola_minutos=` | «Las canciones pedidas dicen tambien cuanto falta para que\nsuenen: "EN COLA 3 · en ~9 min".» | ACTIVO |
| **«Ver adónde va la canción»** | `vuelo_cola=` | «Al pedir una cancion, su boleto vuela desde la fila hasta "En\ncola" y el numero sube cuando llega.» | ACTIVO |
### 8.2 Hojita «Reproducción y carátulas»
**«LO QUE SUENA Y LOS CREDITOS»**:
| **«Lo que suena, en grande»** | `suena_grande=` | «En reposo, el titulo va en una linea que se desliza si no cabe\ny dice cuanto falta, tambien de las que siguen.» | ACTIVO |
| **«La moneda que cae»** | `moneda_cae=` | «Al meter una moneda cae una moneda dorada en la capsula de\ncreditos, el numero rueda y sube "+4 creditos".» | ACTIVO |
| **«Sin creditos, invitar»** | `sin_creditos_invita=` | «Si alguien pide algo sin creditos, en vez del letrero naranja\nsale una tarjeta amable que invita a meter una moneda.» | ACTIVO |
| **«Avisos que se entienden»** | `avisos_claros=` | «Los avisos entran por la derecha con su color y su icono, en\ndos renglones, y una linea dice cuanto les queda.» | ACTIVO |
**«CARGA DE CARATULAS»** (`TarjetaCargaCaratulas`, `CAR:115`): 4 botones de eleccion exclusiva (424x30, y=44+66*i, cada uno con su descripcion): **«Automático»** («Se adapta al margen del equipo. Recomendado para empezar.»), **«Fluidez»** («Menos trabajo a la vez y una página de colchón: equipos débiles.»), **«Equilibrado»** («Un punto intermedio entre suavidad y velocidad de carga.»), **«Carga rápida»** («Más trabajo y páginas listas si hay margen; retrocede si satura.»); clave `caratulas_carga=` (0 Automatico de f.), ACTIVO (`coverGovernor.SetProfile`). + interruptor **«Carátulas en JPEG (más rápidas)»** (`caratulas_jpeg=`, **OFF** de f.; nota **«6 veces menos disco: más páginas listas, también en disco duro.\nAlgo menos nitidez en letras y bordes. Las transparentes, sin pérdida.»**, ACTIVO) + nota **«Solo GPU. Los perfiles no cambian la calidad de las carátulas.\nHDD y dos hilos: un solo lector. Compara en Imagen > Medir.»**
### 8.3 Hojita «La atracción y el estilo»
**«MODO ATRACCION»**:
| **«El escaparate»** | `escaparate=` | «Cuando nadie usa la rocola, el cubo se mece a la izquierda y a\nsu lado sale el disco en grande, con mensajes que se turnan.» | ACTIVO |
| **«Lo más pedido esta noche»** | `top_noche=` | «Cada 30 segundos, la lista de las cinco más pedidas desde las\n8 de la mañana, con barras que crecen.» | ACTIVO pero **texto desfasado**: en Rocola OS la lista y su cabecera son «Lo mas pedido de la semana» (ganchos g271-g278, `AtraccionGpu.cs:43,414,994`) |
**«ESTILO GENERAL»**:
| **«Letra para leer de lejos»** | `letra_lejos=` | «El titulo de lo que suena, abajo, crece y lo que sigue pasa a la\nderecha en un gris mas claro: se lee de pie, a dos metros.» | ACTIVO |
| **«El color del género en todo»** | `color_genero=` | «La portada de lo que suena y la de dentro de un disco brillan con\nel color del genero, y tambien el pulso de la letra elegida.» | ACTIVO |
| **«Títulos largos deslizantes»** | `textos_deslizantes=` | «Los nombres que no caben se deslizan en bucle, con pausas\npara leer el principio y el final, sin reducir la letra.» | ACTIVO |
**«BUSCADOR Y AYUDA»**:
| **«Buscador con portadas»** | `buscador_portadas=` | «Teclado compacto y resultados en tarjetas con su portada. Arriba,\natajos: lo más pedido hoy, videos, karaoke y lo último buscado.» | ACTIVO |
| **«Animación del asistente»** | `asistente_animado=` | «La ayuda se abre con ROJO + ABAJO o con su casilla. Sin rostro:\nanima postura, brazos y pasos. Apagado, la ayuda sigue igual.» | ACTIVO (la clave NO se aplica con `AplicaEfectosGpu`: solo `f3CambioGraf`; `AsistenteRocola.cs:302`) |

---------------------------------------------------------------------------------------------------

## 9. TEXTOS LARGOS QUE SE LE EXPLICAN HOY AL DUENO (donde estan)
Ya copiados literalmente arriba, junto a su mando. Indice: Sonido: subtitulo (1.2), texto del billar (3.2), nota de prueba de bocinas y de polaridad (3.2), notas de la sub-hoja Ecualizador (3.3), 5 notas de la sub-hoja Noche (3.4), texto de «TU BIBLIOTECA» (3.5), texto del tipo de disco (3.6). Imagen: `lTarda`, tabla, `lProp`, `lVer`, `lPierde`, notas de Fluidez, cabecera y pie fijo de Performance, 13 explicaciones de ahorros (4.x). Detalles: 6 explicaciones + pie (5). Colores: 4 textos largos + pie (6). Fondo: 2 notas globales, 8 notas de hojita (7). Pantalla: 22 explicaciones de 2 renglones + pie (8). Textos de «motivo de gris»: ver tabla 10.4.

---------------------------------------------------------------------------------------------------

## 10. LISTAS-RESUMEN

### 10.1 (a) Candidatos a quitar (SIN EFECTO / SOLO XP)
SIN EFECTO hoy en Rocola OS (con las funciones de fabrica; se comprobo por grep del uso de cada variable):
1. **«Nebulosas azul / violeta»** (`nebulosas_cine=`, Fondo > Cielo y aurora): solo tine la nebulosa de XP, que el cielo vivo (funcion «cielo», `nebulosas=0` de fabrica) no dibuja (`D3D9Star.cs:3822`, g320).
2. **«Nebulosas con detalle natural»** (`cielo_profundo=`): solo cambia el mapa de esa misma nebulosa.
3. **«Fuerza del detalle natural»** (`cielo_profundo_fuerza=`, deslizador): idem (`nebNaturalFuerza` solo entra en `BakeNatural`).
   (Los tres vuelven a tener efecto si el dueno pone `nebulosas=1` en Ctrl+F4 -> Imagen; son «SIN EFECTO POR DEFECTO», no borrados del codigo.)
Casi sin efecto / dudosos (no se pudo determinar a ojo del codigo): el nivel **«Medio»** de «Nieblas y nebulosas» (con las nebulosas apagadas, Medio se ve igual que Bajo) y los 3 ahorros **«Cielo a media resolución»**, **«Fondo en una sola capa»**, **«Cielo a un cuarto de resolución»** (su gris exige «Nieblas y nebulosas en Medio o Alto»; no verifique que sigan ahorrando algo con las nebulosas apagadas y el cielo de Rocola OS pintando el degradado).
SOLO XP: **ninguno completo**. No encontre ningun mando de Windows (todo lo de «Windows» ya esta traducido). Rotulos/textos con jerga de XP que ya no cuadran: «Tipo de disco» (vale en Linux), nota de la hoja Pantalla «lienzo de bocetos» (jerga interna).
Textos DESFASADOS (no son mandos, pero estan mal): «Modo noche (de 22 a 7 h)» (empieza a las 22:30), **«Lo más pedido esta noche»** + su explicacion (en Rocola OS es «de la semana»), **«Volver al volumen»** (la hoja ya no se llama volumen), el rotulo gris **«ESTRELLA: superficie, corona y polvo independientes»** que quedo como nota suelta de la hoja «Estrella > MOVIMIENTO Y REPOSO».
Claves que se leen y se guardan SIN mando en Ctrl+F3 (solo editables a mano en `rocola_config.txt`): `gpu=`, `tope_fps=`, `video_gpu=`, `diagnostico=`, `respaldo_dir=`, `fundido=`, `dir=` (carpetas extra de musica: las gestiona Ctrl+F2), `noche_desde=`, `noche_hasta=`, y las marcas `noche_desde_22=1`, `noche_graves_8=1` (`DAT:529-654`). Ademas `noche_desde_min=` (minuto de inicio de la noche) vive en `rocola_os.txt` de Rocola OS, sin mando en ninguna ventana.

### 10.2 (b) Duplicados (con su pareja)
Dentro de Ctrl+F3:
- **«Probar»** (tarjeta «EL MODO NOCHE») = **«Probar la noche»** (sub-hoja Noche): misma accion `PruebaNoche()`.
- **Boton «Performance»** de «Todo de golpe» = **«Solo Performance»** (tarjeta «LA PROPUESTA») = los **13 interruptores** de la hojita Performance = parte de **«Aplicar lo recomendado»**: cuatro caminos al mismo estado de ahorros. «Medio» y «Bajo» tambien los encienden.
- **«Dejar como de fabrica»** (Sonido) + 5 botones de fabrica de las otras pestanas: 6 botones de «restaurar» cada uno con un alcance distinto (ninguno restaura la ventana entera).
- «Modo noche» (interruptor) vs **«Mas bajo de madrugada»** + sus deslizadores: dos bajadas encadenadas, no duplicado, pero conviven en dos hojas.
Con Ctrl+F4 (`RocolaOs/RocolaOs.Ventana*.cs`):
- **«Luna con su fase real»** (Fondo > Cielo vivo, `luna_del_cielo=`) <-> **«La luna en su camino real»** (Ctrl+F4 > Imagen, `luna_camino=`): dos interruptores para la luna; el de F3 la apaga, el de F4 elige su camino.
- **«Cielo segun la hora»** (Fondo > Cielo vivo, `cielo_por_hora=`) <-> **«Colores del cielo según el sol»** (Ctrl+F4 > Imagen, `cielo_sol=`): el segundo sustituye al primero de dia.
- **«Nebulosas azul / violeta»**, **«Nebulosas con detalle natural»**, **«Fuerza del detalle natural»**, nivel de **«Nieblas y nebulosas»** <-> **«Nebulosas del cielo de XP»** (Ctrl+F4 > Imagen, `nebulosas=`): el de F4 manda sobre los de F3.
- **«Reflejo de la aurora»**, **«Aurora del horizonte»** (nivel), **«Aurora con bandas...»**, **«Ondas suaves»**, **«Aurora mas limpia»** <-> hoja **«Aurora»** de Ctrl+F4 (`aurora_vibra`): todos afectan la misma aurora.
- **«Fugaz al poner una cancion»** (`fugaz_festejo=`) <-> **«La fugaz dorada con la estela de la fecha»** (Ctrl+F4, `fugaz_fiesta`): relacionados.
- **«El escaparate»**, **«Lo más pedido esta noche»** (Pantalla) <-> «Papel picado y mensaje de la fecha» y «El clima en el escaparate» (Ctrl+F4 > Imagen): mismo escaparate, dos ventanas.
- Nombre repetido sin ser lo mismo: hojita **«Cielo vivo»** (F3 Fondo, 6 mandos de 12-10-2026) y grupo **«Cielo vivo (todo este grupo)»** (F4 Imagen, el de Rocola OS).
- Modo billar: el **interruptor** esta en F3 (Sonido > «EL BILLAR»), la **afinacion** y la curva en F4 (Billar), el **ecualizador del dueno** en F3 colgando de esa tarjeta aunque tambien aplica a la cadena A; el texto de F3 remite a F4.

### 10.3 (c) Conteos
Pestanas (6): Colores 14 mandos + 0 nav; Detalles 7; Sonido 35 + 2 generales (Listo, Dejar como de fabrica); Imagen 52 (+8 botones de pestanita); Fondo 43 (+5 pestanitas); Pantalla 26 (+3 hojitas).
| Pestana | Mandos | de ellos interruptores | deslizadores | botones de eleccion | botones de accion/navegacion/fabrica |
|---|---|---|---|---|---|
| Sonido (incl. 2 sub-hojas) | 35 | 4 (Modo noche, Saltar silencios, Modo billar, Mas bajo de madrugada) | 15 (noche %, graves, corte, madrugada %, hora de madrugada, 10 bandas del EQ) | 3 (tipo de disco) | 13 |
| Imagen | 52 | 5 + 13 = 18 | 0 | 6x3 niveles + 6 (24/50/60 x 2) = 24 | 10 (4 presets de «Todo de golpe» + Medir, Diagnostico, Aplicar, Solo Performance, Comparar, Graficos como de fabrica = 4+6) |
| Detalles | 7 | 6 | 0 | 0 | 1 |
| Colores | 14 | 0 | 0 | 13 | 1 |
| Fondo | 43 | 41 | 1 | 0 | 1 |
| Pantalla | 26 | 21 | 0 | 4 (perfil de carga de caratulas) | 1 |
| General (Listo + Dejar como de fabrica de Sonido) | 2 | — | — | — | 2 |
(Conteo de Imagen: 18 interruptores + 24 botones de eleccion + 10 botones de accion = 52.)
**TOTAL: 179 mandos** (177 en las 6 pestanas + los 2 generales), de los cuales unos **29 son herramientas/acciones/navegacion/fabrica** y unos **150 son ajustes que se guardan**. Ademas hay **22 botones de pestana/hojita** de navegacion (6 pestanas + 5 de Fondo + 3 de Imagen + 5 de Performance + 3 de Pantalla). **Sub-hojas/hojitas: 19** (2 sonido + 3 + 5 imagen + 5 fondo + 3 pantalla + 1 ventana modal «Comparar perfiles»). **Interruptores totales: ~90** (4 + 18 + 6 + 41 + 21), todos con valor de fabrica ON salvo los 13 ahorros de Performance, el modo billar y «Carátulas en JPEG».
Tarjetas con titulo: Sonido 3 + 4 (sub-hojas) = 7; Imagen 3 (ESTE EQUIPO, LA PROPUESTA, la de Efectos/Fluidez/Performance sin titulo); Detalles 2; Colores 4; Fondo 10; Pantalla 7 (LA PARED Y LAS LETRAS, DENTRO DEL DISCO, LO QUE SUENA Y LOS CREDITOS, CARGA DE CARATULAS, MODO ATRACCION, ESTILO GENERAL, BUSCADOR Y AYUDA).

### 10.4 Textos de «motivo de gris» (A1) que aparecen hoy
«Necesita: Estado ampliado en reposo (Imagen)» · «Necesita: Ocultar discos en reposo (Imagen)» · «Sin efecto: estado opaco (Performance)» · «Necesita: Aurora del horizonte en Medio o Alto» · «Necesita: Barra de progreso neon (esta hoja)» · «Necesita: Lista de canciones transparente (Imagen)» · «Necesita: Que el fondo tome el color de la portada (Detalles)» · «Necesita: Nebulosas con detalle natural (hoja Cielo y aurora)» · «Necesita: Estrella viajera con orbitas (esta hoja)» · «Necesita: Pasar de pagina deslizando (Pantalla)» · «Necesita: Estrella en 3D girando (hoja Estrella)» · «Necesita: la de arriba» · «Necesita: Nieblas y nebulosas en Medio o Alto (Efectos)» · «Necesita: Viñeta suave (Fondo)» · «Sin efecto: Fondo sin grano (Performance)» · «Sin efecto: ya va dentro del cielo (Fondo en una sola capa)» · «Sin efecto: el estado opaco ya tapa ese reflejo» · «Necesita: Reflejo de la aurora (Fondo / Cielo vivo)» · «Necesita: Astro principal en el cielo (Detalles)» · «Necesita: Corona estelar (Fondo / Estrella)» · «Necesita: Ecos de color de la estrella (Fondo)» · «Necesita: Cielo a media resolución (arriba)» · «No disponible: esta tarjeta no admite este ahorro» · y los de los deslizadores de noche (gris sin texto).

---------------------------------------------------------------------------------------------------

## 11. LOS 15 HALLAZGOS MAS IMPORTANTES PARA EL REDISENO
1. **Dos tercios de la ventana es «gusto visual» de GPU**: Detalles (6) + Fondo (41 interruptores + 1 deslizador) + Pantalla (25) = ~73 mandos, casi todos ON de fabrica, que casi nadie debe tocar; ademas Imagen/Performance (13 apagados). Candidatos a quitar de la UI y dejar como constantes, o a juntar en 1 hoja «Avanzado».
2. **Solo 5 cosas de sonido de verdad** viven aqui (modo noche + sus 5 mandos de sub-hoja, saltar silencios, modo billar, ecualizador del dueno, tipo de disco), mientras casi todo el sonido (salida, cadena, billar) esta en Ctrl+F4; F3 remite a F4 tres veces en sus textos. El EQ del dueno aplica a las dos cadenas pero cuelga de la tarjeta «EL BILLAR».
3. **«Saltar silencios largos» esta dentro de la tarjeta «EL MODO NOCHE»** (movido a ese hueco por un gancho); nada tiene que ver con la noche.
4. **Nombres que se pisan entre ventanas**: hojita «Cielo vivo» (F3) vs grupo «Cielo vivo» (F4); luna/cielo por hora/nebulosas/aurora/fugaz/escaparate existen en las dos ventanas con interruptores distintos (ver 10.2).
5. **Tres mandos de nebulosas sin efecto por defecto** (y el nivel Medio de «Nieblas y nebulosas» tampoco cambia nada): son tres filas muertas desde que el cielo vivo apago las nebulosas (decision del 27-11-2026). Y el interruptor que las gobierna esta en OTRA ventana.
6. **Profundidad de navegacion de hasta 3 niveles**: pestana -> hojita -> hojita (Imagen > Performance > Estrella) y sub-hojas que sustituyen tarjetas (Sonido > Ecualizador / Noche). 19 hojitas en total para ~150 ajustes; Fondo reparte 41 interruptores en 5 hojitas de 2 tarjetas.
7. **Cinco caminos al mismo estado de rendimiento**: 4 presets, «Solo Performance», «Aplicar lo recomendado», 6 efectos x 3 niveles y 13 ahorros; con una red de gris con 22 textos de motivo (10.4) que crean dependencias entre pestanas distintas (Fondo depende de Imagen, Detalles y Pantalla). Es lo mas dificil de explicar.
8. **Rendimiento (Medir / Diagnostico / Comparar / Propuesta / tabla) mezclado con ajustes**: son herramientas de un tecnico, no del dueno del bar; ademas «Medir» y «Diagnostico» CIERRAN y REABREN la ventana (flujo inusual).
9. **Seis botones «como de fabrica» distintos**, cada uno solo para su pestana (el de Sonido no esta en las demas, y ninguno restaura todo). Para el dueno no existe «volver a todo de fabrica».
10. **Terminologia inconsistente**: «estado ampliado» / «estado extendido» / «estado expandido»; «estrella» / «astro» / «luna» / «luna» (clave `luna=` es la estrella, `luna_activa=` otra cosa); «caratula» / «portada»; «Performance» es preset, hojita y boton; «Alto» como nivel y como sufijo.
11. **Textos desfasados** (ver 10.1): «Modo noche (de 22 a 7 h)» (real 22:30-23:30), «Lo más pedido esta noche» (real: semana), «Volver al volumen», nota suelta «ESTRELLA:...», tarjeta «TU BIBLIOTECA» solo con texto.
12. **Prueba de bocinas, «Probar» (x2), «Probar la madrugada», «Sin ecualizador»**: 9 botones de prueba mezclados con los ajustes; «Probar» esta duplicado.
13. **Ajustes guardados sin ningun mando** (`noche_desde=`, `noche_hasta=`, `noche_desde_min=`, `fundido=`, `tope_fps=`, `gpu=`...): el dueno no puede cambiar a que hora empieza la noche, que es de lo mas pedido por vecinos.
14. **Toda la mitad GPU lleva una rama «sin tarjeta grafica» (3 notas, gris general)**: no determine si en Rocola OS `gpuEnabled` puede ser false; si no, es codigo muerto de UI.
15. **Layout a mano en 960x732 (sin barra de desplazamiento) y apretado**: Colores acaba exactamente en y576, Imagen > Efectos cabe «a ras», varias notas se parten a mano con `\n`; cualquier fila nueva exige recalcular posiciones (hay comentarios con medidas por todo el codigo). Cambiar la tipografia o agregar un mando es costoso.

---------------------------------------------------------------------------------------------------

## 12. COMO ESTA HECHA

### 12.1 Clases de mando (todas propias, sin WinForms; dibujan con SkiaSharp)
- **`Hoja`** (`Nativo/Hoja.cs`, `Hoja.*.cs`): la ventana modal; `new Hoja(MarcoXp.Dialogo)`; `ClientSize`, `Text`, `BackColor`, `Controls`, `MuestraModal(duena)`, `Close()`, `TeclaAntes` (evento de teclado previo, usado para Escape). Marco de XP: barra de 26 px y borde de 3 px (`AltoBarra`, `Marco`); X de cerrar en la barra.
- **`Grupo`** (`Nativo/Rotulo.cs:59`): contenedor sin dibujo propio (reemplaza a `Panel`); cada pagina es un `Grupo` 960x636 en (0,96); mueve sus hijos; `Visible` en bloque.
- **`Tarjeta : Grupo`** (`AJ:379`): recuadro redondeado (radio 12, relleno (22,28,56), borde (46,58,104)) con barrita de acento (4x14 en x16 y15) y titulo en 10,5 pt negrita (color (226,234,255)) en x28 y12.
- **`Rotulo`** (`Nativo/Rotulo.cs:16`): texto fijo (reemplaza a `Label`); `ForeColor`, `Font`, `TextAlign` (p. ej. `TopRight`), `BackColor = Transparent`, `UseMnemonic=false` en F4.
- **`Interruptor`** (`AJ:505`): pastilla 40x20 + texto; `Checked`, `Acento`, `Text`, `CheckedChanged`; `DosRenglones` (alto 38) para escribir el «Necesita: ...» debajo; en gris con `Enabled=false`; Espacio/Intro o clic lo cambian; el clic va en cualquier parte del renglon.
- **`Deslizador`** (`AJ:415`): riel de 6 px, tirador de radio 9; `Minimum`, `Maximum`, `Value`, `Scroll`; flechas (±1), RePag/AvPag (±10 si el rango es >= 40, si no ±2), Inicio/Fin; arrastrable con el raton. No muestra su valor: cada uno tiene un `Rotulo` aparte alineado a la derecha.
- **`BotonPlano`** (`AJ:577`): boton redondeado (radio 9) con `Relleno`/`Borde` propios; se usa tambien como pestana y como «boton de eleccion» (se pinta azul el activo a mano con `Relleno`, `Borde`, `ForeColor`); `Click`; en gris con `Enabled=false`.
- **`CurvaEqView`** (`Form1.EcualizadorDueno.cs:101`): dibujo de la curva (solo se ve).
- **`BarraAvance`**: no se usa en F3 (solo la barra de progreso de la rocola).
- Las mitades «nativas» de cada pieza (propiedades `SetBounds`, `Font`, `Text`...) estan en `Nativo/PiezasAjustes.cs`.
- No hay «grupo de botones de radio» ni «lista» ni «caja de texto» ni «combo»: la eleccion exclusiva se simula con 3 o 4 `BotonPlano` y una funcion que repinta (`Pinta3`, `pintaDsk`, `paintSheets`...).

### 12.2 Colocacion
- **Coordenadas a mano con `SetBounds(x, y, ancho, alto)`** en pixeles, sin administrador de diseno (no hay layout automatico, ni redimensionado: la ventana mide siempre 960x732). Ejemplos: tarjetas de dos columnas en x16 / x488 (456 de ancho), filas de interruptores cada 30-72 px, separaciones de 4 px entre tarjetas.
- `MontaHojasFondo` es la unica que reordena por programa (las filas de interruptores cada 40 px en x16 ancho 424); `LlenaHojaPerformance` y las pestanas de Efectos/Fluidez/Performance tambien calculan filas (`86 px` por ahorro).
- Letras (`Nativo/Letras.cs`; `FamiliaUi()`, `AJ:360`): familia «Segoe UI», si no «Tahoma», si no «Verdana», si no «Microsoft Sans Serif»; tamanos: titulo 15 pt negrita, subtitulo 9,5, nombre de mando 10 negrita, valor 11 negrita, descripcion 8,5, boton 10 negrita (y `fInt` 9,5 negrita que no se usa). Todo `Letra.EnPuntos(familia, puntos, negrita)`.
- Colores de la ventana: fondo (11,14,32); texto principal (222,230,250) `cTexto`; texto tenue (138,149,182) `cTenue`; apagado (96,104,128) `cApagado`; boton activo relleno (28,62,104) borde (150,205,255); inactivo relleno (28,34,62) borde (60,72,118); «Listo» verde (30,96,70)/(72,182,132); un color de acento por tarjeta (verde (120,230,165) volumen/noche, azul (140,205,255), naranja (255,160,140), cian (140,220,232), lila (178,152,255), ambar (255,176,122), amarillo (255,214,140), naranja claro (255,176,102)).

### 12.3 Cambio de pestana y de sub-hoja
- Una sola funcion `pintaPag()` (`AJ:1075`): pone `f3Pagina`, muestra uno de los 5 `Grupo` (`pImg`, `pDet`, `pCol`, `pFon`, `pPan`) o, para Sonido, todos los hijos «sueltos» de la ventana (no excluidos) mas `pEq` / `pNoche` / `tVol`+`tBil` segun `verEq`/`verNoche`; cambia el titulo y la barra de titulo; repinta las 6 pestanas. NO esconde por lista de nombres a proposito (comentario `AJ:1079-1083`): todo control nuevo de Sonido se muestra solo en Sonido.
- Cada pagina interna (Fondo, Imagen, Pantalla) trae su propio `paintSheets`/`MuestraHoja` con sus botones de hojita.
- El teclado salta de mando a mando por el orden de `TabIndex`/de insercion (`Hoja`); en el codigo de esta ventana no vi atajos de teclado para cambiar de pestana.
- Todos los eventos de interruptores/botones pasan despues por `RefrescaRequisitos()` (A1).

### 12.4 Ganchos de Rocola OS dentro de los archivos de Ctrl+F3 (lineas `// ROCOLA OS gNNN:`) y que mando cambian
Sonido (todos del 28-11-2026, «cadena vieja borrada»): **g563** (copias de seguridad), **g564** (titulo «EL MODO NOCHE»), **g565-g568** (el interruptor, el valor, el deslizador y «Probar» del modo noche suben a la parte de arriba de esa tarjeta), **g569** («Graves, corte y madrugada...» ocupa el sitio de «Graves de noche»), **g570-g571** («Saltar silencios largos» pasa a esa tarjeta), **g572** («Ecualizador...» en lugar de «Ajustes del sonido...»), **g573** («Volver al sonido»), **g574-g575** (el EQ del dueno ya no resta el margen por cancion), **g576-g577** (hint de biblioteca), **g578** (texto del billar), **g579** (texto de biblioteca), **g580** (`apply` solo para el modo billar), **g581-g584** (que esconder/mostrar por pestana), **g585** (el boton abre el EQ), **g586** (sin el renglon de salida de Windows `lSal`), **g587** (reloj de la ventana), **g588** (recuperacion en caso de error). **g560** (`DAT`: `local_auto=` se guarda tal cual). **g561** (`EcualizadorDueno` ya no es etapa de XP, solo cuentas). **g603**, **g604** (`Form1.EcualizadorDueno.cs`: el modo del EQ es `localAuto`; tasa fija 44,1 kHz). **g235** (`SON:108`: la noche empieza en `noche_desde_min`). **g466** (`SON:269`: `PublicaNoche` avisa a la cadena nueva), **g609-g610** (`SalaLocal.cs`: la prueba de bocinas sin ruido por bandas). **g608** (`REN:670`: el texto del diagnostico ya no pone «repaso_pendiente»).
Otros que cambian el SIGNIFICADO de mandos de F3 sin tocar el archivo de ajustes: **g320** (`D3D9Star.cs:3822`: nebulosas apagadas de fabrica), **g120-g139** y **g121/g122/g123** (el cielo de dia lo pinta Rocola OS: `cielo_por_hora`, ahorros de cielo a media resolucion), **g132/g302** (la luna de Rocola OS respeta `luna_del_cielo`), **g500-g501** (la aurora «G» se suma a «Aurora del horizonte»), **g271-g278** (`AtraccionGpu.cs`: «Lo mas pedido» es de la semana), **g52**/**g361** (pared/ficha, no cambian mandos). Ctrl+F4 se atiende en la misma linea que Ctrl+F2 (**g85**, `Form1.cs:2044`).

---------------------------------------------------------------------------------------------------

## 13. LO QUE NO PUDE DETERMINAR (y por que)
1. Si los 8 botones fisicos de la rocola (verde, rojo, flechas...) manejan Ctrl+F3: la hoja usa teclado y raton; no revise `Botones.cs`/`PantallaRocola.Teclado.cs` para ver si hay traduccion de los botones a Tab/Intro dentro de una `Hoja`.
2. Si `gpuEnabled` puede ser false en rocola-xp (entonces todo lo «SoloConTarjeta» iria en gris). El proyecto define `ROCOLA_GPU` (`RocolaXp.csproj:10`); no lei como se decide `gpuEnabled` en Linux.
3. Si los 3 ahorros de «Cielo» (media resolucion, una capa, un cuarto) siguen ahorrando algo con las nebulosas apagadas y el degradado de Rocola OS.
4. Si «Prueba de bocinas» (que abre su propia salida con `WaveOutPropio`) pasa por la tarjeta/volumen elegidos en Ctrl+F4 > Sonido o por el camino de respaldo.
5. El efecto fino de algunos interruptores de Fondo/Pantalla (por ejemplo «Halo de seleccion», «Estrellas finas») lo describi a partir de los comentarios del codigo, no lei cada gancho de dibujo uno por uno; que cada uno «es ACTIVO» significa que su variable llega a `gpuPanel` o a un lector real (comprobado por grep de cada variable en archivos distintos del de la ventana), no que lo haya visto en pantalla.
6. Que ruta exacta tiene `rocola_config.txt` en Rocola OS (AGENTS.md dice `/rocola/datos/xp/`; el codigo lo resuelve por `CarpetaDatos`/`ROCOLA_DATOS`, `DAT:259-307`, no segui la cadena entera).
7. Capturas/aspecto real (lo hace otro revisor); mis medidas salen de `SetBounds` y de los comentarios de medidas del codigo.
