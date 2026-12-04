# Inventario de Ctrl+F4 (ventana «Rocola OS»), 1 de diciembre de 2026

> **Nota del 4-12-2026 (encargo Q de sistema-49):** «Rocola en casa» (`sistema/casa`), el buzón de la rocola (`rocola-buzon`) y lo que solo existía para ellos (la orden «ajuste» y los avisos `/run/rocola-buscar-ya`, `rocola-reinicia-programa-ya` y `rocola-pide-diagnostico`) se quitaron por decisión del dueño. Lo que los sustituye: guardar la bitácora y el diagnóstico en una memoria USB (Ctrl+F3 -> Equipo), «Buscar ahora» en Ctrl+F3 -> Actualizaciones y la página del teléfono, que pide el diagnóstico completo (`RocolaOsVidaDiagnostico`). Lo que sigue y habla del buzón o de «Rocola en casa» es historia.

Solo lectura del codigo de `sistema/rocola/Xp` (sin compilar ni ejecutar). Todo lo de abajo sale de leer el codigo; donde no se pudo comprobar se dice. Rutas relativas a `sistema/rocola/Xp/RocolaOs/` salvo que se diga otra cosa. «Linea» es la de la creacion del mando en el archivo.

Convenciones: **Fabrica** = valor si la clave no esta en `rocola_os.txt`. **Vale** = cuando se nota. Diagnostico: ACTIVO / SIN EFECTO / DUPLICADO / HERRAMIENTA / SOLO INFORMACION.

---------------------------------------------------------------------------------------------------

## 0. Cifras

| Cosa | Cantidad |
|---|---|
| Pestanas de la ventana | **7**: Pantalla, Imagen, Sonido, Spotify, Cadena, Billar, Archivos |
| Pestanas internas | **6** (solo Imagen: Dia y noche, Fiestas, Clima, Vidrio, Aurora, Ver como se veria) |
| Sub-hojas «de pantalla casi completa» (960x732, modales sobre Ctrl+F4) | **6**: La salida nueva, Medir el convertidor, Ajustar el amplificador (las tres desde Sonido); La biblioteca y Las copias repetidas (desde Cadena, son paneles que sustituyen a las tarjetas, no hojas aparte); el editor de texto de Archivos |
| Dialogos chicos modales | **7**: ¿Se ve bien? (Pantalla), ¿Se oye bien? (Sonido, al reabrir), Latitud/longitud (x2 pasos, Imagen), Agregar cumpleanos/aniversario (x2 pasos, Imagen), Renombrar / Archivo nuevo (Archivos), Confirmar (Archivos) |
| Mandos accionables en las pestanas (sin contar «Listo», las 7 pestanas ni los 6 botones de pestana interna) | Pantalla 10, Imagen 55, Sonido 13 (12 reales + 1 deshabilitado), Spotify 2, Cadena 10 (2 son indicadores deshabilitados), Billar 29, Archivos 12 = **131** |
| Mandos dentro de sub-hojas y dialogos | Sonido: 13 en sub-hojas + 2 en el dialogo «¿Se oye bien?»; Cadena: 3; Pantalla: 2; Imagen: 6 (editor+botones x2 dialogos); Archivos: unos 10 (editor de texto 3 botones + editor, pide nombre 2 + editor, confirma 2) |
| Claves de `rocola_os.txt` declaradas (sin las de prueba) | 83 (56 con mando, 27 sin mando; ver §6) |
| Claves declaradas SIN ningun mando en Ctrl+F4 | 27 (ver §6.1), mas `noche_desde_min` que ni esta declarada |

---------------------------------------------------------------------------------------------------

## 1. El arbol

```
Ctrl+F4  «Rocola OS»  (Hoja 960x732, titulo grande a la izquierda, 7 pestanas a la derecha, «Listo» abajo a la derecha)
|  subtitulo fijo: «Lo propio de Rocola OS. Ctrl+F3 sigue siendo el de siempre.»
|
+-- PANTALLA  (orden 10)                                  RocolaOs.VentanaPantalla.cs
|    +-- tarjeta RESOLUCION Y HERCIOS
|    |     info Ahora/«La que guardaste»; slider Resolucion; slider Hercios; boton Probar N x M a H Hz (15 s);
|    |     boton Volver a lo automatico; textos de ayuda/estado/tarjeta
|    |     +-- dialogo «¿Se ve bien?»  [No (vuelve en N s)] [Si, se ve bien]
|    +-- tarjeta COLORES DEL MONITOR
|          sliders Brillo, Contraste, Gamma, Temperatura de color, Saturacion; boton Restablecer los colores (de fabrica)
|
+-- IMAGEN  (orden 12)                                    RocolaOs.VentanaImagen.cs (+ AuroraVibraHoja, VentanaImagenFechas)
|    botones de pestana interna: [Dia y noche] [Fiestas] [Clima] [Vidrio] [Aurora] [Ver como se veria]
|    +-- DIA Y NOCHE: tarjeta EL CIELO · DIA Y NOCHE (8 interruptores), tarjeta LA CIUDAD DEL BAR (slider + 2 botones
|    |     +-- dialogo Latitud y longitud del bar (1 o 2 pasos)), tarjeta LA LETRA EN EL CIELO (1 interruptor)
|    +-- FIESTAS: tarjeta LAS FIESTAS (7 interruptores), tarjeta TUS FECHAS (lista de 8 renglones + 5 botones
|    |     +-- dialogo Agregar un cumpleanos / aniversario (2 pasos: nombre, dia))
|    +-- CLIMA: tarjeta EL CLIMA (5 interruptores), tarjeta EL CLIMA DE AFUERA, AHORA (solo texto)
|    +-- VIDRIO: tarjeta EL VIDRIO (7 interruptores), tarjeta QUE HACE Y CUANTO CUESTA (solo texto)
|    +-- AURORA: tarjeta LA AURORA (1 interruptor + texto + estado)
|    +-- VER COMO SE VERIA: tarjeta VER COMO SE VERIA (3 interruptores, 3 sliders, 2 botones de fiesta, Verlo, Quitar), tarjeta COMO FUNCIONA (texto)
|
+-- SONIDO  (orden 15)                                    RocolaOs.VentanaSalida.cs (+ SalidaNuevaHoja, SalidaNuevaHojaMas)
|    +-- tarjeta SALIDAS DE SONIDO: hasta 8 renglones (boton por salida) + nota por renglon
|    +-- tarjeta LA QUE SE USA: Usar la salida N / Probar un pitido / Automatica + texto + estado
|    |     +-- bloque «SALIDA NUEVA · 24 bits, 44,1 kHz, siempre abierta»: texto de diagnostico, boton deshabilitado «Siempre encendida», boton «Mas y medir el DAC...»
|    |           +-- sub-hoja LA SALIDA NUEVA: tarjeta LO QUE ESTA ABIERTO (-1 dB, +1 dB, Silencio), tarjeta LA SALUD (Probar que la ganancia es constante), botones Medir el convertidor... / Ajustar el amplificador... / Listo
|    |                 +-- sub-hoja MEDIR EL CONVERTIDOR: tarjeta COMO SE MIDE (Medir el convertidor, Medir la salida verde), tarjeta LO QUE DIO EL CONVERTIDOR (Guardar techo), Listo
|    |                 +-- sub-hoja AJUSTAR EL AMPLIFICADOR: tarjeta LOS PASOS (texto), tarjeta LA SENAL (Tocar/Parar la senal), Listo
|    +-- dialogo «¿Se oye bien?» (solo al volver de cambiar de salida; lo abre el latido, no un boton)
|
+-- SPOTIFY  (orden 16)                                   RocolaOs.VentanaSpotify.cs
|    +-- tarjeta SOLOIST Y LA CUENTA (solo texto), tarjeta LO PEDIDO (solo texto), tarjeta LA CACHE (boton Vaciar la cache), tarjeta LA PARED (slider Paginas por letra)
|
+-- CADENA  (orden 17, titulo «Cadena de sonido»)         RocolaOs.CadenaNuevaHoja.cs (+ MedidaFichaHoja, CadenaNuevaCopias)
|    +-- tarjeta CUAL SUENA: 2 botones-indicador (A, B), texto, «Lo que suena ahora», boton «La biblioteca: la ficha de calidad...»
|    |     +-- panel LA BIBLIOTECA + LAS MAS PEDIDAS QUE PEOR SUENAN (sustituye a las dos tarjetas; boton «Volver a la cadena»)
|    +-- tarjeta LA CADENA NUEVA: Nivel -1/+1, Techo -1/+1, Agudos y huecos, Tono parejo, texto «La medida», boton «Copias repetidas: N parejas · ver la lista»
|          +-- panel LAS COPIAS REPETIDAS (sustituye a las dos tarjetas; «Mas parejas», «Volver a la cadena»)
|
+-- BILLAR  (orden 18)                                    RocolaOs.Billar2Hoja.cs
|    +-- tarjeta AFINAR CON EL CELULAR: 8 botones de punto, «Tocar las 8 bandas», 8 sliders de banda, dBA/dBC, Borrar este punto
|    +-- tarjeta LA CURVA DEL BILLAR: dibujo, 4 sliders, 2 interruptores, slider de mezcla, 2 botones de armonicos
|
+-- ARCHIVOS  (orden 30)                                  RocolaOs.ArchivosHoja.cs (+ ArchivosPiezas)
     +-- fila de apartados (hasta 5): Datos de la rocola, Papelera, y cada memoria USB
     +-- lista (RocolaOsListaArchivos) + 6 botones (Abrir/Entrar/Ver, Subir, Copiar a los datos/Devolver, Renombrar, Borrar/Borrar ya, Archivo nuevo/Vaciar papelera)
          +-- editor de texto (hoja 960x732): Guardar, Mostrar/Tapar, Cerrar
          +-- dialogos Renombrar / Archivo nuevo (RocolaOsPideNombre) y confirmaciones (RocolaOsConfirma)
```

---------------------------------------------------------------------------------------------------

## 2. La ventana en general (punto 5 del encargo)

Archivo: `RocolaOs.Ventana.cs`.

| Cosa | Que hay |
|---|---|
| Tamano | `dlg.ClientSize = 960 x 732` (linea 90 aprox.), marco `MarcoXp.Dialogo`, fondo `CFondo` (11,14,32). Como Ctrl+F3 («con su barra cabe en 1024x768»). Cada pagina es un `Grupo` de 960x580 en `y = 96`. |
| Titulo | `Rotulo lTit` (22,10,284x28), letra 15 pt negrita; cambia con la pestana (el `Titulo` de cada pagina: Pantalla, Imagen, Sonido, Spotify, **Cadena de sonido**, Billar, Archivos). La barra del marco dice «Rocola OS - <Titulo>». |
| Subtitulo | Texto fijo (24,42): «Lo propio de Rocola OS. Ctrl+F3 sigue siendo el de siempre.» |
| Pestanas | Un `BotonPlano` por pagina, a la derecha del renglon del titulo, terminando en x=942, y=8, alto 30. Con mas de 6, paso = `min(106, 630/n)`; con 7 = 90 px (boton de 84). Activa: relleno (28,62,104) y borde (150,205,255). |
| Boton «Listo» | `BotonPlano` verde (30,96,70) en (804,680) 140x38; cierra con `dlg.Close()`. Linea 87-89. |
| Como se cierra | «Listo», **Escape** (`TeclaAntes`), «la X o el cierre de la rocola» (comentario del codigo; la hoja es de marco Dialogo). **No hay cierre por inactividad** en Ctrl+F4 (no lo encontre en `RocolaOs.Ventana.cs`). Los sub-dialogos se cierran con su boton o Escape; Escape cierra solo la hoja de arriba. |
| Que teclas la abren | `Ctrl+F4` (gancho **g85**, `Codigo/Form1.cs:2044`, justo delante de Ctrl+F2, dentro de `ProcessCmdKey`). Sin `ROCOLA_OS`, `RocolaOsCtrlF4` devuelve false y la tecla no hace nada. |
| Reglas de apertura | Las que ya tenia Ctrl+F2/F3 en `ProcessCmdKey`: en la atraccion (`attractOn`) la tecla solo despierta; con el asistente de botones (`configMode`), el video a pantalla completa (`wasFull`: sale del video y no abre) o el asistente estrella no abre. Con el buscador abierto lo cierra (`CloseSearch`). |
| Efecto al abrir | `maintMode = true` (la rocola no esta «libre»), `PantallaRocola.EnsenaFlecha()` (se ve el puntero); al cerrar se devuelve `maintMode`, se esconde la flecha y `ForceFocus()`. |
| Ctrl+F3 con Ctrl+F4 abierta | **No hace nada**: con una hoja activa (`Hoja.Activa != null`) cada tecla va solo a la hoja (`PantallaRocola.Vistas.cs`, `LlegaTecla`) y una hoja «no tiene menus ni aceleradores» (`Hoja.Entrada.cs`, `TeclaDeMando` devuelve false). Lo mismo al reves: Ctrl+F4 con Ctrl+F3 abierta. Ademas los dos usan flags distintos (`rocolaOsVentanaAbierta` y `ajustesAbiertos`), asi que no se «ven» entre si. Esto lo deduje leyendo el codigo; no lo ejecute. |
| Cambios al instante | Si, casi todos: cada interruptor/boton llama a `RocolaOs.PonAjuste(clave, valor)` en el momento (se guarda en `rocola_os.txt` con `GuardaDetras`: archivo de paso + `.bak` + renombrar). Excepciones: los sliders de la ciudad (`ciudad_bar`), de las paginas por letra (`pared_paginas`) y los colores del monitor se guardan cuando se deja quieto 0,5 s y al cerrar. Lo que **vale** cuando: ver la columna «Vale» de cada tabla (las 4 funciones del cielo y la aurora, letra: al siguiente arranque; cadena y billar: desde la siguiente cancion; colores: al instante; resolucion: al instante con prueba de 15 s; salida de sonido: reabre la rocola conservando estado). |
| Monedas | La hoja principal llama a `MonedaTambienAqui(dlg)` (una moneda cuenta con la ventana abierta). Los dialogos donde se escribe texto (Renombrar, Archivo nuevo, Latitud, Agregar fecha, editor de Archivos) **no**: una moneda seria una tecla. |
| Reloj | Un `Reloj("RocolaOs:ventana")` de 500 ms que llama al `CadaMedioSegundo` de cada pagina (todas, visibles o no; cada pagina decide si pinta). `AlCerrar` de cada pagina corre en el `finally`. |

Texto general (copiado): **subtitulo** «Lo propio de Rocola OS. Ctrl+F3 sigue siendo el de siempre.»

---------------------------------------------------------------------------------------------------

## 3. Las hojas, mando por mando

Notas comunes: la columna «Gris» dice cuando el mando sale deshabilitado. `Interruptor.PonNecesita(texto)` muestra en ambar junto al nombre el texto de lo que le falta. El «tipo» de deslizador es siempre entero (`Deslizador.Minimum..Maximum`, paso 1; flechas = 1, AvPag/RePag = 10 si el rango es >= 40, si no 2).

### 3.1 PANTALLA (`RocolaOs.VentanaPantalla.cs`)

Guarda en `rocola_pantalla.txt` (carpeta de datos: claves `modo=`, `brillo=`, `contraste=`, `gamma=`, `temperatura=`, `saturacion=`, `sin_confirmar=`, `modo_malo=`; solo escribe lo que difiere de fabrica; `RocolaOs.Pantalla.cs:84-96`). La funcion `pantalla` (clave `pantalla=` en `rocola_os.txt`, fabrica 1) enciende la hoja; sin modos KMS (fuera de pantalla) todo sale en gris.

Texto largo de la hoja (copiado):
- Resolucion, explicacion: «Las que da el monitor, de 1024 x 768 para arriba / (las ventanas de la rocola miden 966 x 764).»
- Hercios, explicacion: «Las veces por segundo que se pinta la pantalla, / las que da el monitor a esa resolucion.»
- Info bajo los botones: «Al probar, la pantalla cambia y pregunta «¿Se ve bien?»: si nadie contesta en 15 s, vuelve sola a la de antes. Lo confirmado se guarda para siempre; «rocola-pantalla auto» en la consola de mantenimiento lo deshace.»
- Sin KMS: «No se puede: la pantalla no se abrio por KMS (fuera de pantalla) / o la hoja Pantalla esta apagada (pantalla=0 en rocola_os.txt).»
- Colores, brillo: «Mas oscuro a la izquierda, mas claro a la derecha.»; contraste: «La diferencia entre lo claro y lo oscuro.»; gamma: «Mas de 1,00 aclara los tonos medios; menos, los oscurece.»; temperatura: «Mas calido (rojizo) a la izquierda, mas frio (azulado) a la derecha.»; saturacion: «Lo vivo de los colores (0 % = blanco y negro).»
- Pie de colores: «Lo hace la tarjeta con su tabla de gamma (N valores): se ve / al instante y no le cuesta nada a la rocola en cada cuadro. / Se guarda para siempre y se pone al arrancar.»
- Linea de tarjeta: «* = lo automatico. Tarjeta: <controlador>, tabla de gamma por <via> (o «sin tabla de gamma»), con CTM. / sin CTM.»

| Id | Rotulo exacto | Tipo | Se guarda | Fabrica | Que hace | Archivo:linea | Gris / depende / vale | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| P1 | «Resolución» (valor «1024 x 768») | Deslizador entero 0..N-1 (N = resoluciones distintas del monitor >= 1024x768; se invierte: izquierda = la mas chica) | No: solo elige; se guarda al confirmar con P3 | lo automatico | Elige la resolucion que se probara | VentanaPantalla.cs:94 | Gris si no hay KMS o `pantalla=0` o solo hay una resolucion. Valor mostrado «-» | ACTIVO |
| P2 | «Hercios» (valor «60 Hz», «(entrelazado)», «*» = automatico) | Deslizador entero 0..M-1 (los Hz de la resolucion elegida) | No (idem) | lo automatico | Elige los Hz | :95 | Gris igual, o si la resolucion solo tiene un modo | ACTIVO |
| P3 | «Probar 1920 x 1080 a 60 Hz (15 s)» (o «Probar este modo (15 s)») | Boton | `rocola_pantalla.txt` `modo=` (solo si «Si») | - | Cambia a ese modo ya, pregunta «¿Se ve bien?» 15 s; sin respuesta o «No» vuelve al anterior | :98 | Gris si no hay KMS o el modo elegido ya es el puesto | ACTIVO (con dialogo P3a/P3b) |
| P3a | «No (vuelve en N s)» | Boton (foco por defecto; Intro y Escape = No) | - | - | Vuelve al modo anterior | :327 | Cuenta atras 1 s por reloj | ACTIVO |
| P3b | «Sí, se ve bien» | Boton verde | guarda `modo=` | - | Confirma y guarda para siempre | :329 | - | ACTIVO |
| P4 | «Volver a lo automático» | Boton | borra `modo=` (`GuardaModoPantalla(null)`) | - | Vuelve a lo automatico y lo guarda | :99 | Gris si ya es automatico y no hay modo guardado | ACTIVO |
| P5 | «Brillo» (valor «+10») | Deslizador -50..50 | `rocola_pantalla.txt` `brillo=` | 0 | Brillo por la tabla de gamma de KMS | :211 | Gris + texto ambar «Necesita una tarjeta con tabla de gamma; la de esta rocola (X) no la tiene.» o «Necesita la hoja Pantalla (pantalla=1 y la pantalla por KMS).» | ACTIVO |
| P6 | «Contraste» (valor «100 %») | Deslizador 50..150 | `contraste=` | 100 | Contraste | :212 | idem P5 | ACTIVO |
| P7 | «Gamma» (valor «1,00») | Deslizador 50..200 (centesimas) | `gamma=` | 100 | Gamma | :213 | idem P5 | ACTIVO |
| P8 | «Temperatura de color» (valor «Neutra / Cálida n / Fría n») | Deslizador -50..50 | `temperatura=` | 0 | Calido a frio | :214 | idem P5 | ACTIVO |
| P9 | «Saturación» (valor «100 %») | Deslizador 0..200 | `saturacion=` | 100 | Saturacion (por la matriz de color CTM) | :215 | Gris con «Necesita una tarjeta con matriz de color (CTM); la de esta rocola (X) no la tiene.» | ACTIVO (depende del hardware) |
| P10 | «Restablecer los colores (de fábrica)» | Boton | borra los 5 valores | - | Pone los 5 en fabrica y guarda | :221 | Gris si no hay gamma ni CTM | ACTIVO |

Informacion (no mandos): `lAhora` «Ahora: 1024 x 768 a 60 Hz» (:~88), `lAhora2` «Lo automático (lo que da el monitor para la rocola de XP)» / «La que guardaste» / «Sin guardar», `lResEstado` (avisos de la prueba, ambar; verde si «Guardado»), `lTarjeta`, `lColInfo`.
Refresco: no hay repintado periodico de la informacion; solo `CadaMedioSegundo` guarda los colores a los 0,5 s de quietud. Un reloj `RocolaOs:colores` de 50 ms aplica los colores (maximo uno cada 50 ms).
Solapamiento con Ctrl+F3: **ninguno** (Ctrl+F3 no tiene resolucion, hercios ni colores de monitor; su pagina «La pantalla» es otra cosa: paredes, letras, disco, atraccion, buscador).

### 3.2 IMAGEN (`RocolaOs.VentanaImagen.cs`, `RocolaOs.AuroraVibraHoja.cs`, `RocolaOs.VentanaImagenFechas.cs`)

Seis botones de pestana interna (y=2, alto 30; anchos 160, 130, 130, 130, 110, 200; separacion 8): «Día y noche», «Fiestas», «Clima», «Vidrio», «Aurora», «Ver cómo se vería» (lineas 367-394; la elegida se recuerda en `imagenSub` mientras la rocola siga abierta). Cada tarjeta de interruptores trae arriba una linea de estado de su funcion («En marcha.» verde; «Encendida: empieza en el siguiente arranque.» y «Apagada: se quita en el siguiente arranque.» ambar; «Apagada (de fábrica aquí). Enciéndela y reabre la rocola.» gris; `RocolaOsImagenEstadoFuncion`, :88).

Mecanismo comun (`armaInterruptores`, :118): cada fila = `Interruptor` de 424x26 + una linea de explicacion de 18 px; paso vertical 54 px; `CheckedChanged` -> `RocolaOs.PonAjuste(clave, "1"/"0")` y bitacora «Imagen: clave=valor». Cada medio segundo se **relee** lo guardado y se sincroniza el interruptor (asi cambia si lo toca el buzon). Las «ideas» (todas menos la primera de cada grupo) van en gris con texto ambar **«necesita «cielo»»** (o «fiestas», «clima», «vidrio») si la funcion madre esta apagada **en rocola_os.txt** (se mira la clave guardada, no lo decidido al arrancar). La madre vale **al siguiente arranque** (funcion decidida una vez por arranque: `RocolaOs.Encendida`); las ideas, en vivo (`EnVivo = true`).

#### 3.2.a Dia y noche

| Id | Rotulo exacto | Tipo | Clave (rocola_os.txt) | Fabrica | Que hace (la linea que ve el dueno) | Linea | Gris / vale | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| I1 | «Cielo vivo (todo este grupo)» | Interruptor | `cielo` | 1 | «Enciende o apaga las de abajo. Vale al siguiente arranque.» | VentanaImagen.cs:45 | Nunca gris. Vale al siguiente arranque | ACTIVO (funcion madre) |
| I2 | «Colores del cielo según el sol» | Interruptor | `cielo_sol` | 1 | «Alba, mañana, tarde dorada y atardecer; la noche es la de siempre.» | :46 | Gris «necesita «cielo»» | ACTIVO; **DUPLICADO parcial** con Ctrl+F3 Fondo «Cielo según la hora» (`cieloPorHora`, `Codigo/Rendimiento.cs:1272`): el cielo vivo «sustituye al tinte CieloHora de XP» (AGENTS.md, 27-11), no comprobe cual manda cuando los dos estan encendidos |
| I3 | «El sol cruza el cielo» | Interruptor | `sol` | 1 | «Siempre detrás de todo; en la pared solo asoma al salir y al ponerse.» | :47 | idem | ACTIVO |
| I4 | «La luna en su camino real» | Interruptor | `luna_camino` | 1 (fabrica desde el 30-11-2026) | «Apagada: la luna se queda en su sitio de siempre, con su fase real.» | :48 | idem | ACTIVO; **relacionado** con Ctrl+F3 Fondo «Luna con su fase real» (`lunaDelCielo`) |
| I5 | «Estrellas que se encienden al anochecer» | Interruptor | `estrellas_anochecer` | 1 | «Una a una, según la hora; de noche, las de siempre.» | :49 | idem | ACTIVO |
| I6 | «La raya del horizonte con la luz de la hora» | Interruptor | `horizonte_hora` | 1 | «El color de la raya sigue al sol (la de la noche es la de siempre).» | :50 | idem | ACTIVO |
| I7 | «Nubes con la luz del sol o de la luna» | Interruptor | `nubes` | 1 | «Nubes pintadas, de día y de noche.» | :51 | idem | ACTIVO |
| I8 | «Nebulosas del cielo de XP» | Interruptor | `nebulosas` | **0** (decision 27-11) | «Las manchas de color del fondo de siempre. Apagadas con el cielo vivo.» | :52 | idem | ACTIVO (gancho g320: `RocolaOsSinNebulosas`, `Codigo/D3D9Star.cs:3822`); **DUPLICADO** con Ctrl+F3 Fondo «Nebulosas azul / violeta» y «Nebulosas con detalle natural» (`nebulosasCine`...): con el cielo vivo y `nebulosas=0`, esos dos no dibujan nada aunque esten encendidos |
| I9 | (slider sin rotulo; el rotulo es el nombre de la ciudad: «Automática (por internet)» / «Coordenadas exactas del bar» / una de 41) | Deslizador 0..41 | `ciudad_bar` (se guarda a los 0,5 s) | 0 | Elige la ciudad del bar para el sol, la luna y el clima | :168 | Nunca gris; las coordenadas (I10) mandan sobre la ciudad | ACTIVO |
| I10 | «Poner latitud y longitud» | Boton -> dialogo 1 o 2 pasos | `bar_lat`, `bar_lon` | vacio | Pide latitud (se puede pegar «20.6597, -103.3496») y longitud | :171 | - | ACTIVO |
| I11 | «Quitar las coordenadas» | Boton | borra `bar_lat`/`bar_lon` | - | Vuelve a la ciudad de la barra | :172 | - (no se pone en gris aunque no haya coordenadas) | ACTIVO |
| I12 | «La letra de lo que suena, en el cielo» (tarjeta «LA LETRA EN EL CIELO») | Interruptor | `letra_cielo` | 1 | «Pide la letra (LRCLIB o la del MP3). Vale al siguiente arranque.» + «La letra se canta en el reposo con música (el verso que suena en blanco y los demás desenfocados); sin letra sincronizada va quieta.» | :231, :409-443 | Gris solo si la clave no esta registrada (nunca hoy) | ACTIVO. **Texto posiblemente desfasado**: AGENTS.md (20-11) dice que el verso se llena de ambar y el siguiente va en lavanda, no «blanco y desenfocados»; no lo pude comprobar en pantalla |

Informacion de la hoja (copiada):
- Tarjeta LA CIUDAD DEL BAR, `ciuInfo`: automatica: «El lugar sale de internet una vez por semana (aproximado: puede caer en otra ciudad). Para lo exacto, pon las coordenadas del bar.»; con ciudad: «Fija la ciudad (su centro): el sol, la luna y el clima son los de allí. Para lo exacto, pon las coordenadas del bar.»; con coordenadas: «Las coordenadas del bar mandan sobre la ciudad y sobre internet. Quítalas para volver a la ciudad de la barra.»
- `ciuAhora` (cada 0,5 s): «De dónde sale: ... / Ahora: <lugar> (lat, lon) / Hora del cielo HH:mm, sol a N° (sube|baja), fase «...».» o «El cielo vivo no va en esta sesión (sus cuatro funciones están apagadas): aquí no hay hora del sol que ver.» y «Lugar sin saber: elige la ciudad.»
- Dialogos de lat/lon: titulo «Latitud y longitud del bar»; «Latitud (norte +, sur -; de -90 a 90, como 20.6597). Puedes pegar las dos: 20.6597, -103.3496.»; «Longitud (este +, oeste -; de -180 a 180, como -103.3496). En México es negativa.»; errores «No es una latitud: un número de -90 a 90, como 20.6597.» / «No es una longitud: un número de -180 a 180, como -103.3496.» Botones «Cancelar» y «Seguir»/«Guardar» (`RocolaOsImagenPideTexto`, :534).

#### 3.2.b Fiestas

| Id | Rotulo | Tipo | Clave | Fabrica | Linea de ayuda | Linea | Gris | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| I13 | «Fiestas (todo este grupo)» | Interruptor | `fiestas` | 1 | «Sin internet. Vale al siguiente arranque.» | :55 | nunca | ACTIVO (madre) |
| I14 | «La aurora con los colores de la fecha» | Interruptor | `aurora_fiesta` | 1 | «La aurora de siempre, con los colores de la fiesta.» | :56 | necesita «fiestas» | ACTIVO |
| I15 | «Adornos sobre la raya del horizonte» | Interruptor | `horizonte_fiesta` | 1 | «Una fila baja de farolitos, flores, luces...» | :57 | idem | ACTIVO |
| I16 | «La fugaz dorada con la estela de la fecha» | Interruptor | `fugaz_fiesta` | 1 | «Sin fugaces nuevas: la de siempre, con otro color.» | :58 | idem | ACTIVO |
| I17 | «Fuegos artificiales» | Interruptor | `fuegos` | 1 | «Solo el Grito (15-9, 23 h) y Año Nuevo (00 h, con cuenta de 10 s).» | :59 | idem | ACTIVO |
| I18 | «Papel picado y mensaje de la fecha» | Interruptor | `escaparate_fiesta` | 1 | «Solo en el escaparate (la atracción).» | :60 | idem | ACTIVO (el texto dice «solo en el escaparate»; el codigo dice «escaparate y reposo; la pared, mas tenue»: desfase menor) |
| I19 | «Tus fechas» | Interruptor | `fechas_propias` | 1 | «Cumpleaños y aniversarios de la lista de la derecha.» | :61 | idem | ACTIVO |

Tarjeta **TUS FECHAS** (`armaFechas`, :447; archivo `rocola_fechas.txt` en la carpeta de datos, renglones «DD-MM;tipo;texto»; se guarda aparte, no en `rocola_os.txt`):

| Id | Rotulo | Tipo | Que hace | Linea | Gris | Diagnostico |
|---|---|---|---|---|---|---|
| I20-I27 | (8 renglones, texto «01-01 · cumpleaños · Fulano» o «Todavía no hay ninguna fecha tuya.»; los que no valen salen ambar con «(no vale)») | 8 botones de lista | Elegir un renglon | :457 | gris el que esta vacio | ACTIVO |
| I28 | «Quitar la elegida» | Boton | Borra el renglon elegido del archivo (escritura atomica) | :460 | gris sin renglon elegido | ACTIVO |
| I29 | «▲ Antes» | Boton | Pagina anterior (de 8 en 8) | :461 | gris en la primera | ACTIVO |
| I30 | «Más ▼» | Boton | Pagina siguiente | :462 | gris en la ultima | ACTIVO |
| I31 | «Agregar un cumpleaños» | Boton -> 2 dialogos (nombre, dia) | Agrega «DD-MM;cumple;NOMBRE» | :463 | - | ACTIVO |
| I32 | «Agregar un aniversario» | Boton -> 2 dialogos | Agrega «DD-MM;aniversario;NOMBRE» | :464 | - | ACTIVO |

Textos: nota «rocola_fechas.txt: ese día el escaparate dice «¡Feliz cumpleaños, NOMBRE!» y suben globos y confeti. Toca un renglón para elegirlo.»; pie «... Fiestas propias, mensajes, fuegos y quitar una fiesta se escriben a mano en Ctrl+F4 → Archivos (rocola_fechas.txt, un renglón «DD-MM;tipo;texto»).»; «Hay N renglones: se ven 8 a la vez.»; avisos «Quitada.», «Agregado. Se ve ese día con las fiestas encendidas.», «No se pudo guardar rocola_fechas.txt.». Dialogos: «Agregar un cumpleaños/aniversario»: «¿De quién es? (como saldrá: «¡Feliz cumpleaños, NOMBRE!»)» / «¿De qué es? (como saldrá: «¡Feliz aniversario, NOMBRE!»)», luego «¿Qué día? Día y mes, como 15-03.». Maximo 60 caracteres de nombre (`MaxTexto`).

#### 3.2.c Clima

| Id | Rotulo | Tipo | Clave | Fabrica | Ayuda | Linea | Gris | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| I33 | «Clima de afuera (todo este grupo)» | Interruptor | `clima` | 1 | «Pide el clima cada 15 min (Open-Meteo). Vale al reabrir.» | :64 | nunca | ACTIVO (madre) |
| I34 | «Lluvia» | Interruptor | `lluvia` | 1 | «Detrás de la música, con el viento de afuera.» | :65 | necesita «clima» | ACTIVO |
| I35 | «Relámpagos» | Interruptor | `tormenta` | 1 | «Dentro de las nubes, sin destellos de pantalla ni sonido.» | :66 | idem | ACTIVO |
| I36 | «Neblina» | Interruptor | `neblina` | 1 | «Una franja sobre el horizonte.» | :67 | idem | ACTIVO |
| I37 | «El clima en el escaparate» | Interruptor | `clima_escaparate` | 1 | «La pastilla «hora · °C · tiempo» y un mensaje.» | :68 | idem | ACTIVO |

Tarjeta «EL CLIMA DE AFUERA, AHORA» (solo texto, 2 s de refresco real: 0,5 s): estado (`cliAhora`): «<Nombre> / Nubes N %, lluvia X mm/h, viento N km/h, T °C / Medido dd-MM HH:mm / <fuente>»; o «El cielo vivo no va en esta sesión: no se sabe.», «Lugar sin saber: elige la ciudad en la hoja «Día y noche». Sin el lugar no se pide ni se enseña el clima.», «Todavía no se sabe el clima de afuera (se ve despejado).». Texto fijo: «Cada 15 minutos: si hay un aeropuerto a 40 km o menos con un reporte (METAR) de menos de 90 minutos, se ve lo que midió ese aeropuerto; si no, el pronóstico de Open-Meteo para las coordenadas del bar (hoja «Día y noche»). Sin internet el último dato vale 3 horas y después el cielo vuelve a lo normal. Nada se pide mientras la función «clima» está apagada.\n\nPara ver cómo quedaría un clima que hoy no hace, usa «Ver cómo se vería».»

#### 3.2.d Vidrio

| Id | Rotulo | Tipo | Clave | Fabrica | Ayuda | Linea | Gris | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| I38 | «Vidrio (todo este grupo)» | Interruptor | `vidrio` | 1 | «Las piezas de siempre, de vidrio. Vale al siguiente arranque.» | :71 | nunca | ACTIVO (madre) |
| I39 | «Pastillas de vidrio» | Interruptor | `vidrio_pastillas` | 1 | «BUSCAR, AYUDA, letras, En cola y créditos. Costo bajo.» | :72 | necesita «vidrio» | ACTIVO |
| I40 | «El filo de luz sigue al cielo» | Interruptor | `vidrio_luz` | 1 | «Costo bajo.» | :73 | idem | ACTIVO |
| I41 | «La ficha de vidrio» | Interruptor | `vidrio_ficha` | 1 con >= 4 nucleos, 0 con menos (`EquipoHolgado`) | «Desenfoca lo de detrás.» | :74 | idem | ACTIVO |
| I42 | «La franja «AHORA SUENA» de vidrio» | Interruptor | `vidrio_franja` | idem | «Desenfoca lo de detrás.» | :75 | idem | ACTIVO |
| I43 | «La lista del disco de vidrio» | Interruptor | `vidrio_lista` | idem | «Teñida por la portada; desenfoca lo de detrás.» | :76 | idem | ACTIVO |
| I44 | «El buscador, los avisos y las ventanas» | Interruptor | `vidrio_buscador` | idem | «Desenfoca lo de detrás.» | :77 | idem | ACTIVO |

Texto de la tarjeta «QUÉ HACE Y CUÁNTO CUESTA»: «Son las mismas piezas de siempre, en su sitio, con su tamaño, colores y letra: solo cambia el material.\n\nLas pastillas y el filo de luz cuestan poco y van encendidas cuando enciendes «Vidrio».\n\nLa ficha, la franja «AHORA SUENA», la lista del disco y el buscador DESENFOCAN lo de detrás y cuestan más de dibujar: vienen encendidas con 4 núcleos o más (el A10) y apagadas con menos (el A4). Si algo va lento, apágalas.\n\nUn vidrio nunca tapa un texto: si algo no se lee, apágalo.»

#### 3.2.e Aurora

| Id | Rotulo | Tipo | Clave | Fabrica | Ayuda | Linea | Gris | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| I45 | «La aurora que vibra» (tarjeta «LA AURORA») | Interruptor | `aurora_vibra` | 1 | «La aurora de siempre con siete líneas de luz por dentro que ondulan con la música.» + texto largo (abajo) | AuroraVibraHoja.cs:20 | Gris solo si la clave no esta registrada; vale al siguiente arranque; necesita el cielo vivo | ACTIVO. **Relacionado** con Ctrl+F3 Fondo «Aurora con bandas más definidas», «Aurora mas limpia», «Reflejo de la aurora» y el ahorro «Aurora» de Rendimiento: varias palancas de la aurora en dos ventanas |

Texto largo: «La aurora de siempre, con sus ocho bandas, su forma y su filo de neón, y por dentro siete líneas de luz que van del horizonte hasta el filo y ondulan con la música: los graves las mecen anchas y despacio, los agudos las rizan fino. Usa los mismos datos de la música que la aurora de siempre, los colores de la canción y los de las fiestas, y se calma al 35 % mientras alguien elige.\n\nApagada, la aurora es la de XP, sin líneas.\n\nVale al siguiente arranque. Necesita el cielo vivo (la hoja «Día y noche»).» Mas una linea viva: «Ahora: en marcha, N vértices, armada en X ms.» / «Ahora: apagada (la aurora es la de XP).» / «Ahora: sin el cielo vivo en esta sesión (la aurora es la de XP).»
Observacion: la tarjeta de la aurora es la que mas espacio vacio deja (un interruptor y texto, 456x530).

#### 3.2.f Ver como se veria (herramienta; no guarda nada)

`RocolaOsCielo.VerComo` (RocolaOs.Cielo.cs:435): 30 s, no se guarda; **cierra la ventana** al pulsar «Verlo».

| Id | Rotulo | Tipo | Se guarda | Fabrica | Que hace | Linea | Gris | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| I46 | «Cambiar la hora» | Interruptor | no | apagado | Activa el slider de hora | :278 | gris + «necesita el cielo vivo» si `RocolaOsCielo.Va` es false | HERRAMIENTA |
| I47 | (slider de hora, valor «HH:00»/«HH:30») | Deslizador 0..47 (pasos de 30 min; empieza en 40 = 20:00) | no | 40 | Hora a ver | :280 | gris si I46 apagado | HERRAMIENTA |
| I48 | «Cambiar la fecha» | Interruptor | no | apagado | Activa el slider de fecha | :281 | idem | HERRAMIENTA |
| I49 | (slider de fecha, 0..364/365; valor «15 de septiembre / nombre de la fiesta») | Deslizador | no | hoy | Dia a ver | :282 | gris si I48 apagado | HERRAMIENTA |
| I50 | «« Fiesta anterior» | Boton | no | - | Salta a la fiesta de fabrica anterior | :284 | gris si I48 apagado | HERRAMIENTA |
| I51 | «Fiesta siguiente »» | Boton | no | - | Salta a la siguiente | :285 | idem | HERRAMIENTA |
| I52 | «Cambiar el clima» | Interruptor | no | apagado | Activa el slider de clima | :286 | gris sin cielo vivo | HERRAMIENTA |
| I53 | (slider de clima 0..8; valores «despejado, poco nublado, nublado, neblina, llovizna, lluvia, aguacero, tormenta, nieve») | Deslizador | no | 0 | Clima a ver | :287 | gris si I52 apagado | HERRAMIENTA |
| I54 | «Verlo 30 segundos (cierra esta ventana)» / «Elige algo que cambiar» / «Necesita el cielo vivo andando» | Boton verde | no | - | Pone la hora/fecha/clima 30 s y cierra Ctrl+F4 | :289 | gris sin cielo vivo o sin nada elegido | HERRAMIENTA |
| I55 | «Quitar lo que se ve y volver a lo de ahora» | Boton | no | - | Quita el «Ver como se veria» activo | :290 | gris si no hay uno activo | HERRAMIENTA |

Texto de «CÓMO FUNCIONA» (copiado): «Elige una hora, una fecha o una fiesta, y un clima; «Verlo» cierra esta ventana y muestra la rocola con eso durante 30 segundos.\n\nNo se guarda nada: vuelve sola a los 30 segundos, o en cuanto alguien toca un botón.\n\nLo que no cambies sigue siendo de ahora (la hora, la fecha o el clima de afuera). Con la fecha de una fiesta se ven sus colores y adornos; los fuegos del Grito y de Año Nuevo piden además su hora (23:00 y 00:00).\n\nMientras alguien elige, el cielo se calma al 35 %: los efectos se ven a medio brillo en los primeros 15 segundos tras el último botón, y completos después.\n\nHace falta el cielo vivo andando: alguna de sus cuatro funciones encendida desde el arranque.» Notas: «Ahora se está viendo un «Ver cómo se vería».»; «El cielo vivo no va en esta sesión. Enciende «Cielo vivo» (u otra de las cuatro funciones) en su hojita y reabre la rocola: vale desde el siguiente arranque.»

Tambien: mientras la hoja Imagen esta armada, `RocolaOsCielo.HojasAbiertas` sube (el cielo se calma, «regla 5»), y baja en `AlCerrar`.

### 3.3 SONIDO (`RocolaOs.VentanaSalida.cs`, `RocolaOs.SalidaNuevaHoja.cs`, `RocolaOs.SalidaNuevaHojaMas.cs`)

Funcion `salida_audio` (fabrica 1). Guarda en `/rocola/datos/rocola_tarjeta.txt` («plughw:T,S» o sin archivo = automatica; `RocolaOs.Salida.cs:55-59`) y `rocola_salida_prueba.txt` (la prueba pendiente; sobrevive a un apagon).

Textos (copiados): info de la tarjeta LA QUE SE USA: ««Usar» la guarda y la rocola se reabre sin perder créditos, cola ni lo que suena; al volver pregunta «¿Se oye bien?» y sin respuesta en 15 s vuelve sola a la de antes. «Probar»: 3 s por otra tarjeta. La automática: la primera que no es HDMI (con la salida nueva, la USB).»; sin tarjetas: «Linux no ve ninguna salida de sonido (/proc/asound sin tarjetas). En la consola de mantenimiento, «rocola-sonido» dice más.»; mas de 8: «Hay N salidas: aquí se ven las primeras 8. Las demás, con «rocola-sonido» en la consola de mantenimiento.»; hoja apagada: «No se puede: la hoja Sonido está apagada (salida_audio=0 en rocola_os.txt).»; «Esa salida es de la misma tarjeta que suena: no se puede probar aparte (úsala y contesta «¿Se oye bien?»).».

| Id | Rotulo exacto | Tipo | Se guarda | Fabrica | Que hace | Linea | Gris / vale | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| S1-S8 | «N · placa|HDMI|USB · nombre  (suena ahora)» (hasta 8 renglones, nota debajo «tarjeta T, salida D (plughw:...) · nombre · la automática») | Boton por salida (seleccion) | no (solo elige) | la que suena | Elige una salida en la lista | VentanaSalida.cs:57 | gris si `salida_audio=0` | ACTIVO |
| S9 | «Usar la salida N (prueba de 15 s)» | Boton verde | `rocola_tarjeta.txt`; reabre la rocola conservando el estado (`ReabreConservando`); al volver «¿Se oye bien?» | automatica | Cambia la salida de sonido | :76 | gris si ya es la que suena o hoja apagada | ACTIVO |
| S10 | «Probar un pitido por la N (3 s)» / «Sonando el pitido...» | Boton | no | - | Pitido de 3 s por otra tarjeta, sin cambiar nada | :78 | gris si es la tarjeta que suena o ya esta probando | HERRAMIENTA |
| S11 | «Automática (la salida N)» | Boton | borra `rocola_tarjeta.txt` | - | Vuelve a la eleccion automatica | :79 | gris si no hay salida guardada | ACTIVO |
| S12 | «Siempre encendida» (en el bloque SALIDA NUEVA) | Boton **deshabilitado siempre** | - | - | Era el interruptor de la salida nueva; desde el 28-11 solo informa | SalidaNuevaHoja.cs:27, 38-41 | siempre gris (`bNueva.Enabled = false`) | **SOLO INFORMACION disfrazada de boton** (SIN EFECTO al pulsarlo) |
| S13 | «Más y medir el DAC...» | Boton | - | - | Abre la sub-hoja «La salida nueva» | :28 | gris si `salida_audio=0` | ACTIVO (puerta) |
| SD1 | «No (vuelve en N s)» / SD2 «Sí, se oye bien» | Dialogo «¿Se oye bien?» (lo abre `RocolaOsLatidoSalida`, 3 s despues de volver; 15 s) | confirma o vuelve a `p.Antes` | - | Confirma/deniega la salida nueva | VentanaSalida.cs:221-223 | - | ACTIVO |

Texto vivo del bloque SALIDA NUEVA (`RocolaOsSalidaNuevaTexto(false)`, cada 0,5 s; en ambar si algo no va): «Tarjeta: <nombre> (USB) · <pcm> / Abierta: <formato> · búfer N ms / Volumen por hardware: ... / Volumen del dueño: N dB (digital) [· EN SILENCIO] / Protección 0 dBFS: no ha actuado|ACTUÓ N veces (...) / Videos: por la rocola (N medidos)|mpv directo (la tarjeta se suelta en cada video)» + «AVISO: ...» / «RESPALDO: ...» / «Sin tarjeta ahora: ... (se vuelve a buscar cada segundo).». Titulo: «SALIDA NUEVA · 24 bits, 44,1 kHz, siempre abierta». Si la lista de ROCOLA_OS es de pruebas: «Con esta lista de ROCOLA_OS (pruebas) no va: lo de XP (la tarjeta por su número, plughw, 16 bits y a la frecuencia de cada canción).»

**Sub-hoja «La salida nueva»** (hoja 960x732; `RocolaOsSalidaNuevaHoja`, SalidaNuevaHojaMas.cs:~56; reloj de 500 ms que repinta todo):

| Id | Rotulo | Tipo | Se guarda | Fabrica | Que hace | Linea | Gris | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| SN1 | «−1 dB» | Boton | `volumen_db` (rocola_os.txt, entero -60..0 (`VolumenMinDb`/`VolumenMaxDb`, SalidaNuevaMotor.cs:39); `SalidaNueva.CambiaVolumen(-1)`) | 0 | Baja el volumen del dueno 1 dB (digital) | :70 | gris en el minimo o sin salida nueva | ACTIVO; **DUPLICADO** funcional con los botones fisicos de volumen de la rocola (teclas de volumen, 1 dB por toque): misma clave y misma accion |
| SN2 | «+1 dB» | Boton | `volumen_db` | 0 | Sube 1 dB | :71 | gris en el maximo | ACTIVO; duplicado igual |
| SN3 | «Silencio» / «Quitar silencio» | Boton | `volumen_mudo` | 0 | Silencio del dueno | :72 | gris sin salida nueva | ACTIVO; duplicado con la tecla de silencio |
| SN4 | «Probar que la ganancia es constante» / «Probando la ganancia constante...» | Boton | no | - | Corre una cuenta (ruido por la cadena con escalones de +10/-10 dB; no suena) | :80 | gris mientras corre | HERRAMIENTA |
| SN5 | «Medir el convertidor...» | Boton ambar | - | - | Abre la sub-hoja de medir | :84 | gris sin salida nueva | ACTIVO (puerta) |
| SN6 | «Ajustar el amplificador...» | Boton ambar | - | - | Abre la sub-hoja de ajustar | :86 | idem | ACTIVO (puerta) |
| SN7 | «Listo» | Boton verde | - | - | Cierra la sub-hoja | :88 | - | - |

Textos: tarjeta «LO QUE ESTÁ ABIERTO» (`RocolaOsSalidaNuevaTexto(true)`: lo del bloque mas «Aperturas de la tarjeta: N · caídas: N · xruns: N · fuentes: N / Frecuencias: cada canción sale de su cadena a la suya y la salida nueva la lleva a 44,1 kHz con el sinc de XP, sin limitador (la frecuencia de salida de Ctrl+F3 no se usa). / Pico más alto antes de la protección: ... / Sonido de los videos: ...»); «Volumen del dueño: N dB (en silencio)»; aviso: «El volumen del dueño es el de los botones de atrás de la rocola: 1 dB por toque (apretado, unos 10 por segundo); el silencio con su tecla. Es digital, en coma flotante, antes de la única cuantización a 24 bits; se guarda y vale al volver a arrancar. El control de la tarjeta se puso una vez al 100 % y no se toca. La protección de 0 dBFS no debería actuar nunca: si actúa, se apunta (bitácora de Rocola OS).»; tarjeta «LA SALUD» (`RocolaOsSalidaNuevaSaludTexto`): «Sobre el techo (N dBTP, antes del volumen): ninguna muestra (bien: la meta es cero)|N muestras en N veces (MAL...) / Lo más alto que dieron las fuentes: ... / Protección de 0 dBFS: ... / Cortes de una fuente (no llegó a tiempo): N ... · xruns · caídas / Linux dice del aparato: ... / Las últimas canciones (lo que sale de la cadena, sin la noche ni el volumen): N medidas que cabían: X LU de su objetivo de media, dispersión Y LU — bien|MAL (meta 0,5 o menos) / aparte: ... / la última: ...»; ayuda de la prueba constante: «El mismo ruido por la cadena de ahora, tal cual y con escalones de +10 y -10 dB: si nada mueve el nivel, sale igual de 10 ms en 10 ms (no suena: es una cuenta).»; pie: «Medir el convertidor: su techo, ruido, zumbido, respuesta y retraso (con un cable a la entrada azul). Ajustar el amplificador: una señal y los pasos para su ganancia y su master.»

**Sub-hoja «Medir el convertidor»** (`RocolaOsSalidaNuevaHojaMide`, :~126; reloj 500 ms):

| Id | Rotulo | Tipo | Se guarda | Que hace | Linea | Gris | Diagnostico |
|---|---|---|---|---|---|---|---|
| SM1 | «Medir el convertidor (unos 50 s)» / «Midiendo el convertidor... N %» | Boton ambar | no (resultados en memoria / informe) | Mide ruido, zumbido, chasquido (retraso), tonos 1 kHz/100 Hz/6 kHz de 0 a -14 dBFS y barrido; propone techo | :150 | gris sin salida nueva abierta o midiendo | HERRAMIENTA |
| SM2 | «Medir la salida verde de la placa» / «La verde ya es la salida de la rocola» | Boton | no | Mide la salida verde de la placa con un adaptador a la entrada azul | :151 | gris si ya es la salida o midiendo | HERRAMIENTA |
| SM3 | «Guardar techo N dBTP (y el nivel con él)» / «Guardar el techo (después de medir)» | Boton | `techo_dbtp` y `nivel_lufs` (`RocolaOsPonTecho`) | Pone el techo medido y el nivel que cabe | :158 | gris sin medida, si ya es ese techo o recien guardado | ACTIVO; **DUPLICADO** con Cadena «Techo −1/+1» (misma clave y misma funcion `RocolaOsPonTecho`) |
| SM4 | «Listo» | Boton | - | Cierra | :160 | - | - |

Texto de instrucciones (copiado, 5 pasos): «1. Un cable RCA de la SALIDA del convertidor (el SMSL SU-1) a la entrada de línea AZUL de la placa (izquierdo y derecho, o solo uno).\n2. Apaga el amplificador o bájalo al mínimo: suenan tonos hasta 0 dBFS (unos 50 s).\n3. Con la rocola callada: mientras mide, lo que suene sigue su curso en silencio.\n4. «Medir»: silencio (ruido y zumbido de 60, 120 y 180 Hz), un chasquido (el retraso real, para los videos), tonos de 1 kHz, 100 Hz y 6 kHz de 0 a -14 dBFS de 1 en 1 dB y a -20 (desde dónde recorta, y si de un solo lado) y un barrido de 15 Hz a 22 kHz (la respuesta). Propone el techo de la cadena nueva: el nivel más alto limpio menos 1 dB, del tono que peor salga.\nLa salida verde de la placa se mide igual, con el cable desde ella. (En la consola: rocola-mide-dac.)» Estado: «Necesita la salida nueva abierta (o «rocola-mide-dac» desde la consola de mantenimiento).»; «La salida verde de la placa» + «Sin medir. Con un adaptador de 3,5 mm a RCA desde la salida verde a la entrada azul, «Medir la salida verde»: para saber cómo sale la placa, por si se usa.»; resultados «Aún sin medir.» / `inf.Resumen()`; `RocolaOsTechoTexto()` (cuantas caben).

**Sub-hoja «Ajustar el amplificador»** (`RocolaOsSalidaNuevaHojaAjuste`, :~204; reloj 250 ms; al cerrar para la senal):

| Id | Rotulo | Tipo | Se guarda | Que hace | Linea | Gris | Diagnostico |
|---|---|---|---|---|---|---|---|
| SA1 | «Tocar la señal de ajuste (3 min)» / «Parar la señal» | Boton verde/rojo | no | Ruido rosa en mono al nivel de una cancion (con la curva del billar si el modo billar esta puesto) y rafagas de 80 Hz / 1 kHz al techo; 3 min; se corta si alguien pide una cancion | :236 | gris sin salida nueva abierta | HERRAMIENTA |
| SA2 | «Listo» | Boton | - | Cierra (y para la senal) | :240 | - | - |

Texto de pasos (`RocolaOsAjustePasos`, copiado): «1. Antes: baja a cero las perillas de micrófono del amplificador (aunque no haya micrófonos conectados) y apaga lo que mueva el volumen solo: limitador, compresor, «loudness» o prioridad de micrófono (la que baja la música cuando alguien habla), si los tiene.\n2. Con la rocola callada, toca la señal (abajo). Suena un ruido parejo, así de fuerte suena una canción, y cada 4 segundos una ráfaga corta de bajo (80 Hz) o de tono (1 kHz): lo más fuerte que la rocola puede mandar. Va con el volumen de la rocola en 0 dB, aunque los botones estén más abajo.\n3. El master: con el ruido sonando, ponlo en lo más fuerte que el bar necesite en una noche llena.\n4. La ganancia del canal de la rocola (A o B): súbela poco a poco hasta que el foquito de recorte (clip o peak) apenas parpadee con las ráfagas; luego bájala un poco, hasta que ya no parpadee.\n5. Listo: la ganancia ya no se toca. El día a día, con los botones de volumen de la rocola (1 dB por toque).» + «Ruido rosa en mono a -18 LUFS (el nivel de cada canción)[, con la curva del billar (el modo billar está puesto)], y ráfagas de 80 Hz y de 1 kHz con el pico en -1 dBFS (el techo). Dura 3 minutos; si alguien pide una canción, se corta sola.» + «Con el ruido sonando, la app del celular marca lo que marcará una canción. El techo y el nivel salen de la hoja Cadena (y de la medida del convertidor); si cambian, vuelve a ajustar la ganancia.»

Refresco de la pestana Sonido: `CadaMedioSegundo` solo repinta la lista al cambiar el estado «probando»; el bloque SALIDA NUEVA se repinta cada 0,5 s.

### 3.4 SPOTIFY (`RocolaOs.VentanaSpotify.cs`)

Casi toda la hoja es informacion; se repinta cada 0,5 s solo si la pestana esta a la vista (el vigilante y la bitacora se releen cada 5 s o si cambia tamano/fecha). **Nunca se muestra una llave.** Si el modo Spotify esta apagado dice «el modo Spotify está apagado (spotify=0)».

| Id | Rotulo | Tipo | Clave | Fabrica | Que hace | Linea | Gris / vale | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| SP1 | «Vaciar la caché» (con aviso verde «Vaciada: N archivos. Se vuelve a pedir a Spotify cuando haga falta.») | Boton | borra archivos en `rocola_spotify_cache/` | - | Borra lo que la rocola recordaba de lo que contesto Spotify | :304, :372 | gris si no hay cache en disco o esta vacia | ACTIVO |
| SP2 | «Páginas por letra en la pared» (valor «100 · de fábrica») | Deslizador de 29 pasos (10..100 de 10 en 10; 150..1000 de 50 en 50) | `pared_paginas` (rocola_os.txt, a los 0,5 s de quietud y al cerrar) | 100 | Cuantas paginas por letra en la pared con el catalogo | :312 | gris si la clave no esta declarada (nunca hoy); «vale en unos segundos»; infoPar: «Portadas: como mucho X (N discos); el paquete trae unas 60 000. Vale en unos segundos.» | ACTIVO. Solo actua con la funcion `pared` y el modo Spotify |

Filas de solo informacion (SOLO INFORMACION): tarjeta **SOLOIST Y LA CUENTA**: «El programa de Spotify (Soloist)»: «Vigilante» (en marcha/arrancando/bajando uno nuevo/esperando su llave/sin programa/CADUCÓ/esperando/parado/sin vigilante), «Versión», «Días que le quedan» (ambar < 21, rojo <= 7), «Conectado a la rocola», «Emparejado (sesión)» («no: falta emparejarlo desde la app de Spotify»), «Bocina», «Soloist está» (tocando/en pausa/cargando/sin tocar); «La cuenta de la API web»: «Estado» (bien / Spotify frena (429) / sin red / falla / sin su llave), «Llave y cuenta», «Último código», «Peticiones, última hora», «Último éxito (UTC)», «Último 429 (UTC)»; nota: «Soloist es el programa oficial de Spotify que toca la música; el vigilante lo baja y lo cambia solo cuando le quedan menos de 21 dias (cada versión caduca a los 90) y nunca con una pedida de Spotify sonando. La API web busca y abre discos; con «Spotify frena (429)» espera sola. Aquí no se ve ninguna llave.» Tarjeta **LO PEDIDO**: «Cobradas N · devueltas N · no pedidas N · en cola N»; «Las últimas canciones de Spotify (la más nueva arriba):» y 7 renglones «HH:MM  acabó|DEVUELTA|NO PEDIDO: titulo / motivo, sono N s» (o «Todavía no ha sonado ninguna de Spotify.»). Tarjeta **LA CACHÉ**: «N archivos, X MB en el disco de la rocola (tope 48 MB)» / «sin disco aparte: no se guarda nada en disco»; «Aciertos N · vencidas servidas N · guardadas N»; «Búsquedas 12 h, discos 30 días, artistas 3 días.»

La hoja **no tiene mando** para: encender/apagar Spotify (`spotify`), el nombre de la bocina (`spotify_nombre`), la sustitucion de calidad (`calidad_spotify`), el sin silencio (`spotify_arranque`), la pared con catalogo (`pared`).

### 3.5 CADENA (`RocolaOs.CadenaNuevaHoja.cs`, `RocolaOs.MedidaFichaHoja.cs`, `RocolaOs.CadenaNuevaCopias.cs`)

Titulo de pagina: «Cadena de sonido». Se repinta cada 0,5 s; con la biblioteca visible solo repinta esa (cada 5 s por dentro).

| Id | Rotulo exacto | Tipo | Clave | Fabrica | Que hace | Linea | Gris / vale | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| C1 | «✓ A, la normal» | Boton **deshabilitado** (radio de solo mirar) | - | - | Indica que suena la cadena A | CadenaNuevaHoja.cs:49, 78-87 | Siempre sin Click: gris si no es la que suena; la que suena queda «habilitada, sin Click» solo para que se pinte con color | **SOLO INFORMACION disfrazada de boton** (la cadena la elige el «Modo billar» de Ctrl+F3: `localAuto`) |
| C2 | «✓ B, la del billar (el modo billar de Ctrl+F3)» | idem | - | - | Indica que suena la B | :49 | idem | **SOLO INFORMACION**; ver DUPLICADO con el interruptor «Modo billar» de Ctrl+F3 |
| C3 | «Nivel −1» | Boton | `nivel_lufs` | -18 (rango -30..-6) | Baja 1 LUFS el nivel de cada cancion; desde la siguiente cancion | :60, :134 | sin gris | ACTIVO |
| C4 | «Nivel +1» | Boton | `nivel_lufs` | -18 | Sube 1 | :61 | idem | ACTIVO |
| C5 | «Techo −1» | Boton | `techo_dbtp` **y `nivel_lufs`** (`RocolaOsPonTecho`: el techo mueve el nivel con el) | -1 (rango -20..0) | Baja el techo del pico real | :63 | idem | ACTIVO; **DUPLICADO** con SM3 de «Medir el convertidor» (Sonido); tambien ojo: pulsar Techo cambia ademas el Nivel |
| C6 | «Techo +1» | Boton | idem | -1 | Sube el techo | :64 | idem | ACTIVO |
| C7 | «Agudos y huecos del MP3 (DSEE y R1): encendido|apagado» | Boton-interruptor (cambia de color) | `agudos_mp3` | 0 | DSEE de curva fija; ademas el relleno de huecos R1 solo en la A | :65 | sin gris | ACTIVO; **ojo**: la etiqueta dice «DSEE y R1» y el codigo del abrir (`RocolaOs.CadenaNueva.cs:129`) usa `agudos_mp3 && !localAuto` como «conRelleno» del lector; la clave `relleno_huecos` (sin mando) solo gobierna el camino viejo de XP (g260/g261). Es decir: este boton controla las dos cosas |
| C8 | «Tono parejo por canción (±3 dB): encendido|apagado» | Boton-interruptor | `tono_parejo` | 0 | EQ fijo por cancion, suave | :65 | sin gris | ACTIVO |
| C9 | «La biblioteca: la ficha de calidad...» | Boton | - | - | Cambia las dos tarjetas por el panel LA BIBLIOTECA | :55 | si no hay cadena nueva: aviso «La biblioteca: sin la cadena nueva no hay fichas.» | HERRAMIENTA (ver) |
| C10 | «Copias repetidas: N parejas · ver la lista» | Boton | - | - | Cambia las tarjetas por el panel de copias | :69 | - | HERRAMIENTA (ver) |

Textos: `lCual`: «Suena siempre la cadena nueva (la de antes ya no está). El modo billar (Ctrl+F3) elige la B; vale desde la siguiente canción. Una sola ganancia fija por canción (o por disco), sin limitador ni nada que mueva el volumen; el MP3 en coma flotante y sin huecos.» (+ «(Las piezas del billar aún no están: la B va de paso.)»); «Lo que suena ahora» + (`lAhora`): «Cadena A|B: ganancia ±N dB, fija. / <como> / <resumen de la medida> o «Sin medir: se mide mientras suena (la siguiente vez, con su medida).» / Arreglos: canal mudo copiado; canal invertido volteado; continua quitada; zumbido de N Hz; o «Sin arreglos.» / Agudos del MP3. Tono parejo. / <fuente>»; o «No suena nada.», «Un video (no pasa por la cadena).», «Suena con la cadena de hoy.»; `lNivel` «Nivel de cada canción: −18 LUFS (de fábrica −18)»; `lTecho` «Techo del pico real: −1 dBTP (de fábrica −1)»; «La medida»: «N medidas en rocola_medida_nueva.txt; esta sesión N (y N en vivo). / En la cola: N. El repaso de fondo: N por medir (o «(sin la cadena nueva no trabaja)»). / La última tardó N ms. El descompresor: <motor>. / Spotify: N medidas, X LUFS de media, dispersión Y LU (muy chica: Soloist las entrega ya normalizadas)|hacen falta 2 para la dispersión.»; `lCaben` = `RocolaOsTechoTexto()` (cuantas caben enteras al nivel y techo elegidos). Aviso tras un cambio: «Nivel −17 LUFS (desde la siguiente canción).» / «No se pudo guardar <clave>.»; con lista de pruebas «Con ROCOLA_OS de lista (pruebas) la cadena la manda la lista.»

**Panel LA BIBLIOTECA** (tarjetas «LA BIBLIOTECA» y «LAS MÁS PEDIDAS QUE PEOR SUENAN», `MedidaFichaHoja.cs:119`; repinta cada 5 s):

| Id | Rotulo | Tipo | Que hace | Diagnostico |
|---|---|---|---|---|
| CB1 | «Volver a la cadena» (`BibliotecaVolver`) | Boton | Vuelve a las dos tarjetas (:132; lo crea la hoja Cadena, :138) | ACTIVO |
| - | resto | Solo texto | resumen de fichas («N fichas en <archivo>... Codificadas con LAME N, ffmpeg N, FhG N, iTunes N, sin etiqueta N ...; Menos de 128 kbps: N; 128: N; ...; Rotas: N (N tramos tapados al sonar), CRC de la música mal N, descargas cortadas N; Falsos 320: N; agudos bajo 16 kHz: N; con huecos: N; pre-eco: N; Se arreglan solas: énfasis N, mono en estéreo N, retumbe bajo 20 Hz N...; Caben enteras a -18 LUFS con el techo en -1 dBTP: N de N medidas (las demás suenan más bajas).»), medida, «La que suena», y las 12 mas pedidas que peor suenan («Veces pedida por lo que le falta (roto, falso, agudos cortados, pocos kbps...). Para reemplazar el archivo.») | SOLO INFORMACION |

**Panel LAS COPIAS REPETIDAS** (tarjeta de 928x568, `CadenaNuevaCopias.cs:622`):

| Id | Rotulo | Tipo | Que hace | Diagnostico |
|---|---|---|---|---|
| CC1 | «Más parejas» | Boton | Pagina siguiente (8 en 8; vuelve al principio) | ACTIVO; gris con 8 o menos parejas |
| CC2 | «Volver a la cadena» | Boton | Cierra el panel | ACTIVO |
| - | texto | `RocolaOsCopias.Resumen()` + «Al pedir la peor suena la mejor sin que se note (mismo nombre, portada, crédito y estado). Bórrala o reemplázala si quieres.» (+ «(Solo suena así con la cadena nueva.)») y «N. a.mp3  y  b.mp3 / por ...»; vacio: «Ninguna pareja todavía (se buscan de fondo: mismo titulo y artista, o el mismo ISRC).» | SOLO INFORMACION |

### 3.6 BILLAR (`RocolaOs.Billar2Hoja.cs`, claves en `RocolaOs.Billar2.cs:56-76`)

Se ve SIEMPRE con ROCOLA_OS (`RocolaOsBillar2HojaVisible = RocolaOs.Activo`), sin importar `billar_nuevo` ni el modo billar de Ctrl+F3. Los cambios se guardan al momento con `PonAjuste` y valen **desde la siguiente cancion** (se vuelve a medir); cada cambio dispara `RocolaOsBillar2.Precalienta(44100)` (disena en un hilo). Las claves son `EnVivo`.

Texto fijo de la tarjeta de afinar (copiado): «Rocola callada, app en lento: toca las bandas y anota cada una donde está la gente. Con un punto basta; con más (hasta 8) se promedia la forma de cada uno. Corrige el 70 % (80 % con 3 o más): baja hasta 6 dB, sube hasta 3 (63 Hz nunca, ni un hueco).» Texto fijo de la curva (`lNota`): «Vale desde la siguiente canción (se vuelve a medir). El dibujo: la B (paso alto y curva), tu curva del billar (Ctrl+F3 → Ecualizador) y la suma. El bajo virtual hace armónicos de cada banda del grave que las bocinas no dan, sin mover el volumen. Suena la B (cadena nueva y modo billar). | La cadena nueva está elegida; sin el modo billar suena la A. | Ahora suena la cadena de hoy: la B suena con la cadena nueva (hoja «Cadena») y el modo billar.» Otras lineas: «Punto N: vale.|le faltan bandas de la voz (250 Hz a 2 kHz).|vacío. / Puntos que valen: N (corrige el N %).»; «Sin afinación medida: la curva es el objetivo y la claridad (lo que se supone de unas bocinas planas).» / «Corrige|Corregiría (apagado): 63 +1,0 125 ... / <banda>: <motivo>.».

| Id | Rotulo exacto | Tipo | Clave | Fabrica | Que hace | Linea | Gris | Diagnostico |
|---|---|---|---|---|---|---|---|---|
| B1-B8 | «1» ... «8» (`Billar2Punto1..8`) | 8 botones (seleccion de punto; borde verde si vale) | - | punto 1 | Elige a que punto del local se anotan las lecturas | :63 | - | ACTIVO |
| B9 | «Tocar las 8 bandas (de grave a agudo, en mono)» (`Billar2Tocar`) | Boton | - | - | Suena cada banda (8 s) para afinar con el celular; la banda actual en grande («Suena: 125 Hz»); se para al cerrar la hoja | :68 | - | HERRAMIENTA |
| B10-B17 | «63 Hz» ... «8 kHz» + slider (`Billar2Db0..7`) + valor «N dB»/«sin anotar» | 8 deslizadores | `billar_afina_1`..`billar_afina_8` (texto «63;125;250;500;1k;2k;4k;8k» en dB, x = sin anotar) | vacio | Anota lo que marca la app del celular en esa banda del punto elegido | :77 | - | ACTIVO. Rango `AfinaSinMedir=39` (= sin medir) a `AfinaMaxDb=120`, `AfinaMinDb=40` (`Codigo/AfinarLocal.cs:9`) |
| B18 | «dBA» | Boton | `billar_afina_pond` | C | La app mide en dBA | :88 | - | ACTIVO |
| B19 | «dBC» | Boton | idem | C | La app mide en dBC | :88 | - | ACTIVO |
| B20 | «Borrar este punto» (`Billar2Borra`) | Boton | borra `billar_afina_N` | - | Limpia las 8 lecturas del punto | :91 | - | ACTIVO |
| B21 | (dibujo, sin rotulo; `Billar2Curva`) `CurvaEqView` 424x150 | Dibujo | - | - | Curva de la B, curva del dueno (memoria del billar de Ctrl+F3) y la suma | :98 | - | SOLO INFORMACION (dibujo) |
| B22 | «Paso alto» (valor «80 Hz») | Deslizador 10..30 (x5 Hz = 50..150) | `billar_paso_alto` | 80 | Donde las bocinas dejan de sonar (24 dB/oct, fase lineal) | :109 | - | ACTIVO |
| B23 | «Agudos (por oct.)» (valor «-0,75 dB») | Deslizador 0..6 (x -0,25 dB = 0..-1,5) | `billar_inclinacion` | -0,75 | Inclinacion de agudos sobre 1 kHz | :110 | - | ACTIVO |
| B24 | «Claridad 250-400» (valor «-2 dB») | Deslizador 0..8 (x0,5 dB = 0..4) | `billar_claridad_graves` | 2 | dB que se quitan en 250-400 Hz | :111 | - | ACTIVO |
| B25 | «Claridad 2-4 kHz» (valor «+2 dB») | Deslizador 0..6 (x0,5 dB = 0..3) | `billar_claridad_agudos` | 2 | dB que se ponen en 2-4 kHz | :112 | - | ACTIVO |
| B26 | «Usar la afinación del celular» (`Billar2UsarAfinacion`) | Interruptor | `billar_afinacion` | 1 | Aplica la correccion medida con el celular | :113 | - | ACTIVO |
| B27 | «Bajo virtual por bandas» (`Billar2BajoVirtual`) | Interruptor | `billar_bajo_virtual` | 1 | Armonicos del grave sin mover el nivel | :115 | - | ACTIVO |
| B28 | «Mezcla del bajo» (valor «-10 dB») | Deslizador -14..-6 | `billar_bajo_virtual_db` | -10 | Mezcla del 2.o armonico | :117 | gris si B27 apagado | ACTIVO |
| B29 | «Impares (nota)» / «Pares (octava)» (`Billar2BajoModoImpares/Pares`) | 2 botones (radio) | `billar_bajo_virtual_modo` | impares | Que armonicos usa | :124 | gris si B27 apagado | ACTIVO |

Contraparte en Ctrl+F3 (no esta aqui): el interruptor **«Modo billar»** y el **«Ecualizador...»** (curva del billar, memoria `eq_dueno_billar`). Para configurar el billar hay que pasar por las dos ventanas.

### 3.7 ARCHIVOS (`RocolaOs.ArchivosHoja.cs`, `RocolaOs.ArchivosPiezas.cs`, `RocolaOs.Archivos.cs`, `RocolaOs.Papelera.cs`)

Funcion `archivos` (fabrica 1; clave `papelera_tope_mb` sin mando). Gestor SOLO de los datos de la rocola, la papelera y memorias USB (solo lectura). Cada medio segundo `pideRaices` mira las USB (cada 2 s busca nuevas, solo con la pestana a la vista).

Texto fijo de estado (copiado): datos: «Los datos de la rocola. Las llaves (llave, key, api, token, secret...) se ven tapadas y se guardan 0600. «Borrar» manda a la papelera.»; USB: «Memoria USB: solo se ve y se copia a los datos (a <carpeta>, donde estuviste por última vez).»; papelera: «La papelera: lo que se borra en los datos. Se vacía sola a los 30 días o al pasar su tope de 64 MB (lo más viejo primero). «Devolver» lo pone donde estaba, sin pisar nada.»; sin funcion: «Necesita la función «archivos» (archivos=1 en rocola_os.txt).»; «Un momento...»; «N enlaces salen de la carpeta: no se muestran.»

| Id | Rotulo exacto | Tipo | Que hace | Linea | Gris | Diagnostico |
|---|---|---|---|---|---|---|
| A1-A5 | «Datos de la rocola», «Papelera», y el nombre de cada USB (hasta 5 botones, 178x34) | Botones de apartado | Cambia de apartado | ArchivosHoja.cs:60 | invisibles los que no existen | ACTIVO |
| A6 | (la lista: carpetas primero; nombre, tamano, fecha; llaves con icono; flechas, Intro = Abrir, Retroceso = Subir) | Lista (`RocolaOsListaArchivos`) | Seleccion | :66 | - | ACTIVO |
| A7 | «Abrir» / «Entrar» / «Ver» | Boton (130) | Entra a una carpeta o abre un texto en su editor (hasta 64 KB) | :73 | gris sin seleccion o `archivos=0`; en la papelera no sobre carpetas | ACTIVO |
| A8 | «Subir» | Boton (120) | Carpeta de arriba | :73 | gris en la raiz y en la papelera | ACTIVO |
| A9 | «Copiar a los datos» / «Devolver» (papelera) | Boton (190) | De una USB a la carpeta de datos donde se estuvo (pregunta si reemplaza; el de antes va a la papelera); o devolver de la papelera | :73 | solo con USB (no carpetas) o papelera | ACTIVO |
| A10 | «Renombrar» | Boton (150) | Pide nombre nuevo (dialogo) | :73 | gris en USB y papelera | ACTIVO |
| A11 | «Borrar» (rojizo) / «Borrar ya» (papelera) | Boton (130) | Manda a la papelera con confirmacion («¿A la papelera?»; mas grande que el tope: «¿Borrar?»); en papelera, borra para siempre («¿Borrar para siempre?») | :73 | gris en USB | ACTIVO |
| A12 | «Archivo nuevo» / «Vaciar papelera» | Boton (160) | Crea un texto en los datos; o vacia la papelera («¿Vaciar la papelera?») | :73 | solo en datos; papelera si hay cosas | ACTIVO |

Sub-hoja **editor de texto** (`RocolaOsAbreTexto`, :480; hoja 960x732; reloj 250 ms; sin monedas): editor de hasta 64 KB (`RocolaOsEditor`), botones «Guardar» (verde; tambien Ctrl+S), «Mostrar» / «Tapar» (solo llaves, pide «¿Mostrar la llave?»), «Cerrar» (pregunta «¿Cerrar sin guardar?» si hay cambios). Texto de la cabecera: «<ruta> (nuevo) / Está en la papelera: solo se ve... | Solo se ve (memoria USB). | Es una llave: se ve tapada (de cada renglón, los 3 primeros y los 3 últimos...». Linea de estado: «Renglón N de M, columna N · con cambios sin guardar · tapada|A LA VISTA». Dialogos: **RocolaOsPideNombre** (:443; «Renombrar» / «El nombre nuevo de «x»:» o «Archivo nuevo» / «El nombre del archivo nuevo (por ejemplo rocola_genius.txt):»; botones «Cancelar», y «Renombrar»/«Crear»); **RocolaOsConfirma** (:564; «No» con foco y boton rojo «Sí, ...»).

Observaciones: el boton A12 cambia de funcion segun el apartado; en USB y en papelera hay botones que no aplican y quedan en gris (6 botones fijos con textos que cambian).

---------------------------------------------------------------------------------------------------

## 4. Hojas y dialogos modales (resumen de desde donde se abre cada uno)

| Sub-hoja o dialogo | Se abre desde | Tamano | Archivo |
|---|---|---|---|
| ¿Se ve bien? | Pantalla > Probar (P3) | 500x200 | VentanaPantalla.cs:312 |
| ¿Se oye bien? | Latido de la rocola al volver de cambiar de salida (no un boton); tambien si hay 3 arranques sin contestar vuelve sola | 500x220 | VentanaSalida.cs:187 |
| La salida nueva | Sonido > «Más y medir el DAC...» | 960x732 | SalidaNuevaHojaMas.cs:~56 |
| Medir el convertidor | La salida nueva > «Medir el convertidor...» | 960x732 | SalidaNuevaHojaMas.cs:~126 |
| Ajustar el amplificador | La salida nueva > «Ajustar el amplificador...» | 960x732 | SalidaNuevaHojaMas.cs:~204 |
| Latitud y longitud del bar | Imagen > Dia y noche > «Poner latitud y longitud» | 600x230 | VentanaImagen.cs:534 |
| Agregar un cumpleaños / aniversario | Imagen > Fiestas > Tus fechas | 600x230 (2 pasos) | VentanaImagen.cs:511-517 |
| Panel La biblioteca | Cadena > «La biblioteca: la ficha de calidad...» | panel 960x580 que tapa las tarjetas | MedidaFichaHoja.cs:119 |
| Panel Las copias repetidas | Cadena > «Copias repetidas: N parejas · ver la lista» | panel de 928x568 | CadenaNuevaCopias.cs:622 |
| Renombrar / Archivo nuevo | Archivos | 600x230 | ArchivosHoja.cs:443 |
| Editor de texto | Archivos > Abrir/Ver/Archivo nuevo | 960x732 | ArchivosHoja.cs:480 |
| Confirmar | Archivos (borrar, vaciar, copiar con reemplazo, cerrar sin guardar, mostrar llave) | 520x200 | ArchivosHoja.cs:564 |

Un modo de ver la jerarquia: «Ver como se veria» (Imagen) cierra la ventana al pulsar «Verlo»; es el unico mando que cierra Ctrl+F4 por si mismo.

---------------------------------------------------------------------------------------------------

## 5. Como se guarda cada cosa (archivos)

| Archivo | Quien lo escribe | Contenido |
|---|---|---|
| `rocola_os.txt` (carpeta de datos, `/rocola/datos/xp`) | `RocolaOs.PonAjuste` (hilo propio, atomico con `.bak`) | Todas las claves de §6 y §3 (solo las que se cambiaron; el resto vale lo de fabrica) |
| `rocola_pantalla.txt` | `RocolaOs.GuardaPantalla` / `GuardaModoPantalla` | modo, brillo, contraste, gamma, temperatura, saturacion, sin_confirmar, modo_malo |
| `/rocola/datos/rocola_tarjeta.txt` | `RocolaOs.GuardaSalida` | «plughw:T,S» de la salida elegida |
| `rocola_salida_prueba.txt` | `GuardaPruebaSalida` | la prueba pendiente (nueva, antes, arranques) |
| `rocola_fechas.txt` | `RocolaOsImagenFechas.Guarda` | «DD-MM;tipo;texto» (cumple, aniversario, fiesta, quitar, mensaje, fuegos) |
| `rocola_spotify_cache/` | `RocolaOsSpotifyMemoria` | respuestas de Spotify (Vaciar la cache) |
| carpeta `papelera` | `RocolaOsPapelera` | lo borrado en Archivos (30 dias, tope `papelera_tope_mb`) |
| `rocola_medida_nueva.txt`, fichas, `rocola_copias.txt` | Cadena/medida | solo se leen aqui |

---------------------------------------------------------------------------------------------------

## 6. Claves de `rocola_os.txt` declaradas: con y sin mando

Mecanismo (`RocolaOs.Ajustes.cs`, `RocolaOs.cs:111-130`): cada funcion (`RocolaOsFuncion`) se registra sola con `[ModuleInitializer]`; `Registra` declara **automaticamente la clave de la funcion misma** (su `Nombre`: «1»/«0»; «se ignora» si `Siempre`) y las de su lista `Claves`. «EnVivo» = cambia sin reabrir; las claves de funcion no son EnVivo (valen al siguiente arranque, `RocolaOs.Encendida` decide una vez). Una clave solo se acepta por el buzon/«ajuste» si esta declarada. Las funciones `SoloEnLaLista` (de prueba) no declaran clave propia.

### 6.1 Declaradas SIN NINGUN MANDO en Ctrl+F4 (solo a mano o con el buzon)

| Clave | Funcion que la declara | Fabrica | EnVivo | Que hace | Riesgo/nota |
|---|---|---|---|---|---|
| `archivos` | archivos (RocolaOs.ArchivosHoja.cs:29) | 1 | no | Enciende el gestor de la pestana Archivos | A 0 la pestana sigue y dice «Necesita la función «archivos»» |
| `billar_nuevo` | billar_nuevo (Billar2.cs:139) | **0** | no | Funcion «hojita Billar»: arranca el pre-diseno; el comentario dice que muestra la hoja | **SIN EFECTO real sobre la hoja**: la hoja Billar sale siempre con ROCOLA_OS (`RocolaOsBillar2HojaVisible = Activo`) y `RocolaOsCadenaB.Arma` se enchufa en el `ModuleInitializer` sin mirar la clave. Solo cambia el `Arranca` (Precalienta) y el `Vivo` |
| `cadena_nueva` | cadena_nueva (CadenaNueva.cs:71) | 1 (Siempre) | no | «se ignora: con ROCOLA_OS=1 va siempre» | **SIN EFECTO** (se ignora); pero la nota del billar la lee con `AjusteSiNo` (Billar2Hoja.cs:~179) |
| `medida_nueva` | medida_nueva (CadenaNueva.cs:85) | 1 (Sonido) | no | Medida de fondo de la cadena nueva | Sin mando; la hoja Cadena solo muestra su estado |
| `copias` | copias (CadenaNuevaCopias.cs:470) | 1 (Sonido) | no | Copias repetidas: suena la mejor | Sin mando (solo la lista) |
| `calidad_spotify` | calidad_spotify (Calidad.cs:373) | 1 | no | Sustitucion invisible por Spotify | Sin mando |
| `caratulas-rapidas` | caratulas-rapidas (Caratulas.cs:59) | 1 | no | Caratulas mas rapidas | Sin mando |
| `portadas_dct` | idem | 1 | si | Decodificar JPEG grande reducido | El plan decia que iria en la hoja Imagen (AGENTS.md, 21-11); **no esta** |
| `portadas_dos_lectores` | idem | 1 | si | Segundo lector de portadas | idem |
| `convierte` | convierte (Convierte.cs:50) | 1 | no | «MP3» que son otro formato, convertidos con ffmpeg | Sin mando |
| `huecos_mide` | huecos_mide (Huecos.cs:368) | 1 (Sonido) | no | Medir huecos de los MP3 | Sin mando |
| `relleno_huecos` | relleno_huecos (Huecos.cs:380) | **0** | no | Relleno R1 por el camino de XP (g260/g261, `AbreMp3`) | **Probablemente SIN EFECTO** en el camino normal: la cadena nueva abre los MP3 por g462 y su relleno lo manda `agudos_mp3`. Solo valdria en el respaldo de XP. No lo comprobe ejecutando |
| `letras_mp3` | letras_mp3 (Letras.cs:329) | 1 | no | Palabras sueltas de la letra de tus MP3 (L3) | Sin mando |
| `busca_letra` | busca_letra (Letras.cs:340) | **0** | no | Genius (necesita llave) | Sin mando; decision del dueno |
| `noche_video` | noche_video (NocheVideo.cs:31) | 1 | no | Filtro de noche en mpv | Sin mando (el modo noche es de Ctrl+F3) |
| `pantalla` | pantalla (Pantalla.cs:315) | 1 | no | Enciende la hoja Pantalla | Sin mando (si 0, todo sale en gris) |
| `pared` | pared (ParedGeneros.cs:78) | 1 | no | Discos del catalogo en la pared | Sin mando; la hoja Spotify solo regula sus paginas |
| `salida_audio` | salida_audio (Salida.cs:314) | 1 | no | Enciende la hoja Sonido (selector de salida) | Sin mando |
| `salida_nueva` | salida_nueva (SalidaNueva.cs:48) | 1 (Siempre) | no | «se ignora» | SIN EFECTO (ignorada); en la hoja el boton dice «Siempre encendida» |
| `salida_nueva_bufer_ms` | idem | 200 (60..500) | no | Bufer de la tarjeta (ms) | Sin mando; la hoja solo lo muestra |
| `salida_nueva_videos` | idem | 1 | no | Sonido de los videos por la rocola o mpv directo | Sin mando |
| `salida_nueva_video_lufs` | idem | -18 (-30..-6) | no | Sonoridad de los videos | Sin mando |
| `papelera_tope_mb` | archivos | 64 (16..256) | si | Tope de la papelera | Sin mando; el texto del estado lo menciona |
| `spotify` | spotify (SpotifyPide.cs:87) | 1 | no | Modo Spotify | Sin mando (lo dice la hoja Spotify: «spotify=0») |
| `spotify_nombre` | idem | «Rocola» | no | Nombre de la bocina de Spotify Connect | Sin mando |
| `spotify_arranque` | spotify_arranque (SpotifyArranque.cs:51) | 1 | no | Sin silencio al empezar las de Spotify | Sin mando |
| `vidrio_luna_encendidos` | vidrio (Cielo.cs:192) | 0 | no | Marca interna (ya se encendieron luna y vidrio una vez); «no sale en la hoja» | Interna, no es un ajuste |

Mas, **sin declarar** pero leidas con `RocolaOs.Ajuste` (se leen del archivo aunque no esten en el registro; la orden «ajuste» del buzon no las acepta): `noche_desde_min` (`RocolaOs.Noche2230.cs:12`, 30 de fabrica, 0..59, se relee cada minuto; minutos de inicio del modo noche). Sin mando ni declaracion.

Y las funciones de prueba (SoloEnLaLista; claves solo con `ROCOLA_OS=lista`): `prueba-andamio` (+`.numero`, `.texto`, `.contador`, `.cierre_ms`, `.falla`; `PruebaAndamio.cs:40-44`), `calidad-prueba`, `salida_nueva-prueba`, `spotify-prueba` y las de `Pruebas/Rapido*/Mide.cs` (`medir-general`, etc.): no son de interes del dueno.

### 6.2 Declaradas CON mando (para completar la lista)

Pantalla: ninguna en `rocola_os.txt` (usa `rocola_pantalla.txt`). Imagen: `cielo`, `cielo_sol`, `sol`, `luna_camino`, `estrellas_anochecer`, `horizonte_hora`, `nubes`, `nebulosas`, `bar_lat`, `bar_lon`, `ciudad_bar`, `letra_cielo`, `fiestas`, `aurora_fiesta`, `horizonte_fiesta`, `fugaz_fiesta`, `fuegos`, `escaparate_fiesta`, `fechas_propias`, `clima`, `lluvia`, `tormenta`, `neblina`, `clima_escaparate`, `vidrio`, `vidrio_pastillas`, `vidrio_luz`, `vidrio_ficha`, `vidrio_franja`, `vidrio_lista`, `vidrio_buscador`, `aurora_vibra`. Sonido: `volumen_db`, `volumen_mudo` (sub-hoja). Spotify: `pared_paginas`. Cadena: `nivel_lufs`, `techo_dbtp`, `agudos_mp3`, `tono_parejo`. Billar: `billar_paso_alto`, `billar_inclinacion`, `billar_claridad_graves`, `billar_claridad_agudos`, `billar_afinacion`, `billar_afina_pond`, `billar_afina_1`..`billar_afina_8`, `billar_bajo_virtual`, `billar_bajo_virtual_modo`, `billar_bajo_virtual_db`.

### 6.3 Mandos cuya clave NO esta declarada

Ninguno guarda en una clave sin declarar de `rocola_os.txt`. Los que guardan en **otros archivos** (no son claves de `rocola_os.txt`): todos los de Pantalla (`rocola_pantalla.txt`), la salida de sonido de Sonido (`rocola_tarjeta.txt`), Tus fechas (`rocola_fechas.txt`) y todo Archivos. Las tablas de la hoja Imagen se comprueban con `--prueba-imagen` (que cada clave exista; `RocolaOs.VentanaImagenPrueba.cs`).

---------------------------------------------------------------------------------------------------

## 7. Listas-resumen

### (a) Mandos SIN EFECTO (candidatos a quitar)
1. **«Siempre encendida»** (Sonido > SALIDA NUEVA, `SalidaNuevaHoja.cs:27`): boton deshabilitado para siempre (`bNueva.Enabled = false`).
2. **«✓ A, la normal»** y **«✓ B, la del billar (el modo billar de Ctrl+F3)»** (Cadena): dos botones deshabilitados que solo informan (la A/B la decide el «Modo billar» de Ctrl+F3). Se pintan como un radio pero no se pueden pulsar.
3. Clave `billar_nuevo` (sin mando, 0 de fabrica): no gobierna la hoja ni la cadena B (comprobado en el codigo).
4. Claves `cadena_nueva` y `salida_nueva`: «se ignoran» (Siempre).
5. `relleno_huecos`: probablemente sin efecto en la cadena nueva (solo el camino de XP g260/g261); el boton C7 ya controla R1.
6. Los 8 renglones de `ImagenFila` con `Funcion == null` y la rama `registrada == false` de `armaInterruptoresUno` y `RocolaOsAuroraVibraTarjeta` («Esta versión no trae...») son codigo muerto hoy (las dos claves estan registradas).
7. «Quitar las coordenadas» nunca se pone en gris aunque no haya coordenadas (no hace dano, pero «no hace nada»).

### (b) DUPLICADOS (con su pareja)
| Mando de Ctrl+F4 | Pareja | Ventana |
|---|---|---|
| Sonido > La salida nueva: «−1 dB», «+1 dB», «Silencio» (`volumen_db`, `volumen_mudo`) | Botones fisicos de volumen y tecla de silencio (misma clave, misma accion) | hardware |
| Sonido > Medir el convertidor > «Guardar techo...» | Cadena > «Techo −1» / «Techo +1» (`techo_dbtp` + `nivel_lufs` por `RocolaOsPonTecho`) | Ctrl+F4 (otra pestana) |
| Imagen > «Nebulosas del cielo de XP» (`nebulosas`) | Ctrl+F3 > Fondo > «Nebulosas azul / violeta» y «Nebulosas con detalle natural» (F4 manda: con `nebulosas=0` y cielo vivo no se dibuja ninguna) | Ctrl+F3 |
| Imagen > «Colores del cielo según el sol» (`cielo_sol`) | Ctrl+F3 > Fondo > «Cielo según la hora» (`cieloPorHora`) | Ctrl+F3 |
| Imagen > «La luna en su camino real» (`luna_camino`) | Ctrl+F3 > Fondo > «Luna con su fase real» (relacionado) | Ctrl+F3 |
| Imagen > Aurora > «La aurora que vibra» (`aurora_vibra`) | Ctrl+F3 > Fondo > «Aurora con bandas más definidas», «Aurora más limpia», «Reflejo de la aurora»; Imagen y rendimiento > Performance «Aurora» (varias palancas de la aurora en dos ventanas) | Ctrl+F3 |
| Cadena > botones-indicador A/B | Ctrl+F3 > Sonido > interruptor «Modo billar» (`localAuto`): es lo que decide cual suena | Ctrl+F3 |
| Billar > dibujo de la curva «tu curva del billar» (solo lectura) | Ctrl+F3 > Ecualizador... (la edita) | Ctrl+F3 |
| Imagen > «Vidrio» (todo) y sus 6 ideas | Ctrl+F3 > Imagen y rendimiento > Performance (ahorros del estado/ficha, no comprobado en detalle si hay otro mando de «vidrio») | Ctrl+F3 |

Sin pareja (solo en Ctrl+F3): Modo noche (y sus graves de noche, corte, madrugada), «Saltar silencios largos», «Tipo de disco» (Automatico/SSD/Disco duro), Ecualizador, paredes/letras/disco/atraccion/buscador («La pantalla»), colores del fondo, Performance.
Nota de nombres que confunden: Ctrl+F4 «Pantalla» (resolucion/colores del monitor) frente a Ctrl+F3 «La pantalla» (paredes y letras); y Ctrl+F4 «Imagen» (cielo vivo) frente a Ctrl+F3 «Imagen y rendimiento».

### (c) Conteos
| Pestana | Mandos accionables | Interruptores | Deslizadores | Botones | Solo informacion/estado |
|---|---|---|---|---|---|
| Pantalla | 10 (+2 del dialogo) | 0 | 7 | 3 | 5 textos |
| Imagen | 55 (+6 botones de pestana interna, +6 de dialogos) | 32 reales + 3 de «Ver como» = 35 | 4 (ciudad + hora + fecha + clima) | 16 (10 de Tus fechas + 2 de coordenadas + 2 de fiesta + 2 de Verlo/Quitar; y 8 renglones) | 3 tarjetas casi solo de texto (Clima ahora, Vidrio, Como funciona) + estados |
| Sonido | 13 (12 + 1 deshabilitado), +13 en sub-hojas, +2 dialogo | 0 | 0 | 38 | casi toda la tarjeta de la salida nueva |
| Spotify | 2 | 0 | 1 | 1 | **toda la demas hoja** |
| Cadena | 10 (2 deshabilitados), +3 de paneles | 0 (2 botones-interruptor) | 0 | 10 | media pestana (texto) y la biblioteca/copias |
| Billar | 29 | 2 | 12 (8 bandas + 4) + 1 de mezcla = 13 | 14 | dibujo y 5 textos |
| Archivos | 12 + editor y dialogos | 0 | 0 | 12 | estado |
| **Total pestanas** | **131** | ~37 | ~25 | ~94 | - |

### (d) Pestanas casi solo informacion/estado
- **Spotify**: 2 mandos (vaciar cache y paginas por letra) frente a ~25 renglones de estado.
- **Cadena**: la mitad son textos (lo que suena, la medida, la biblioteca, las copias); los mandos reales son 8 botones de ±1 y 2 de interruptor; 2 son indicadores.
- **Sonido**: casi toda la hoja principal es el bloque de estado de la salida nueva; los mandos reales estan en sub-hojas.
- **Imagen > Clima (tarjeta derecha), Vidrio (tarjeta derecha), Ver como (tarjeta derecha), Aurora**: tarjetas que son un parrafo.
- **Pantalla**: bien proporcionada (mandos reales), con 5 textos.

---------------------------------------------------------------------------------------------------

## 8. Como esta hecha

**Clases de mando** (todas son `private sealed` anidadas en `Form1` de `Codigo/Form1.Ajustes.cs`, **compartidas con Ctrl+F3**; la mitad nativa, por partial, en `Nativo/PiezasAjustes.cs`):
- `Tarjeta : Grupo` (Form1.Ajustes.cs:379): recuadro redondeado (22,28,56) con borde (46,58,104), barrita de acento a la izquierda del titulo y titulo 10,5 pt negrita en (28,12). `Titulo` y `Acento`.
- `Deslizador : IPieza` (:415): `Minimum`, `Maximum`, `Value`, evento `Scroll`, `Acento`; alto 22; ratón (arrastrar y pulsar), flechas, AvPag/RePag, Inicio/Fin. Sin pasos decimales: los valores no enteros se mapean a mano (ej. Billar x0,25).
- `Interruptor : IPieza` (:505): pastilla de 40x20 + texto; `Checked`, `CheckedChanged`, `Necesita`/`PonNecesita(texto)` (texto ambar si esta en gris), `DosRenglones`.
- `BotonPlano : IPieza` (:577): `Relleno`, `Borde`, `Font`, `Text`, `Click`; verde para confirmar (30,96,70)/(72,182,132), ambar para medir (96,70,30)/(200,150,72), rojizo para borrar (70,34,44)/(170,84,96).
- `Rotulo` y `Grupo` (`Nativo/Rotulo.cs`): texto y contenedor. `CurvaEqView` (`Form1.EcualizadorDueno.cs:101`), `RocolaOsListaArchivos` y `RocolaOsEditor` (`RocolaOs.ArchivosPiezas.cs:18, :144`).
- `Hoja` (`Nativo/Hoja.cs:35`, partials Entrada/Foco/Pinta): la ventana, con `MarcoXp.Dialogo`, `MuestraModal(padre)`, `TeclaAntes`, `Controls`, foco por Tab (`TabIndex`) y raton; `Reloj` (`Nativo/Reloj.cs`) para los tics.

**Colocacion**: todo con coordenadas a mano (`SetBounds(x, y, ancho, alto)`), sin Layout. Ventana 960x732; pagina `Grupo` 960x580 en y=96; dos tarjetas de 456 de ancho en x=16 y x=488 con 568 de alto (o 530/568/subpestanas a y=40 en Imagen); dentro, filas a 16 px de margen y 424 de ancho util. Mucha geometria repetida (cada hoja redefine su propia funcion `rot`, `fila`, `boton`).

**Letras** (`FamiliaUi()`, `RocolaOs.Ventana.cs:81-88`): titulo 15 pt negrita (`FTit`), subtitulo 9,5 (`FSub`), nombre 10 negrita (`FNom`), valor 11 negrita (`FVal`), descripcion 8,5 (`FDes`), boton 10 negrita (`FBot`), interruptor 9,5 negrita (`FInt`). Colores del contexto (`RocolaOsVentanaCtx`): `CTexto` (222,230,250), `CTenue` (138,149,182), `CApagado` (96,104,128), `CFondo` (11,14,32), `CAviso` (255,196,96).

**Colores de acento por hoja/tarjeta** (no hay un tema; cada hoja trae los suyos): Pantalla azul (150,190,255) y naranja (255,196,120); Imagen: cielo (120,190,255), fiesta (255,196,120), clima (150,215,255), vidrio (190,160,255), ver (255,150,190), aurora (150,255,210), letra (255,206,120); Sonido verde menta (150,230,180) y azul (150,190,255), HDMI naranja; Spotify verde Spotify (29,185,84), azul, naranja, lila; Cadena verde (150,230,180) y azul; Billar (120,200,255), verde (150,230,180), naranja (255,196,120); Archivos usa los de la ventana.

**Como se anade una pestana**: crear un archivo con `[ModuleInitializer]` que llame `RocolaOsHojitas.Registra(new RocolaOsHojita { Nombre = "X", Orden = N, Arma = (f, x) => f.RocolaOsPaginaX(x) })`; `RocolaOsPaginaX` devuelve un `RocolaOsPagina { Panel (Grupo 960x580), Titulo, CadaMedioSegundo, AlCerrar }` (devolver null la omite). El orden actual: Pantalla 10, Imagen 12, Sonido 15, Spotify 16, Cadena 17, Billar 18, Archivos 30. La ventana reparte las pestanas sola (con mas de 6 las angosta a 630/n). Hay **7**: con 8 quedarian en 78 px.

**Como se refresca**: un `Reloj("RocolaOs:ventana")` de 500 ms llama a todos los `CadaMedioSegundo` (incluso de pestanas ocultas; Imagen y Spotify comprueban `pg.Visible`); las hojas modales (Salida nueva 500 ms, Ajustar 250 ms, Editor 250 ms, pruebas 1 s) tienen su propio `Reloj`. No hay observacion de cambios: se vuelve a leer cada vez y se compara el texto/`Checked` (`if (x.Text != t) x.Text = t`) para no repintar. Lo costoso (bitacora, vigilante) se memoriza 5 s; lo lento (papelera, copiar) va a un hilo.

---------------------------------------------------------------------------------------------------

## 9. Lo que no pude determinar

- Que pasa en pantalla al abrir F4 sin ROCOLA_OS (se dice que Ctrl+F4 «no hace nada», por `RocolaOsCtrlF4`): no ejecutado.
- Si la «X» de la barra de titulo existe en la hoja del A4 (el codigo del marco `MarcoXp.Dialogo` no lo comprobe).
- Si con `ROCOLA_OS` en forma de lista (pruebas) alguna pestana desaparece (Billar siempre con Activo; Cadena se llama igual).
- Cual manda, `cielo_sol` (F4) o `cieloPorHora` (F3 Fondo), cuando los dos estan encendidos, y si las opciones F3 «Estrellas finas», «Luna con su fase real» siguen existiendo con el cielo vivo; solo comprobe que son dos mandos para temas cercanos.
- Si el texto de la letra en el cielo (blanco/desenfocado) coincide con lo dibujado.
- Capturas de pantalla: no hechas (otro revisor).
