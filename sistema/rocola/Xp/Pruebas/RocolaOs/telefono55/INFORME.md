# La 55 en el teléfono: anuncios del bar, «Algo pasó», llave segura y encargados (rama claude/55-telefono)

Rama `claude/55-telefono`, hecha desde `98c2e7f9` (claude/modest-carson-fa2v2n). Un commit por punto, y uno más con las pruebas y este informe.

| Punto | Clave en rocola_os.txt | De fábrica | Commit |
|---|---|---|---|
| F35, anuncios del bar | `anuncio_bar` | apagada | F35 |
| B29, «Algo pasó» | `algo_paso` | apagada | B29 |
| T1, la llave ya no viaja por el WiFi | `telefono_seguro` | apagada | T1 |
| T2, teléfonos de encargado | `telefono_roles` | apagada | T2 |

Los cuatro interruptores están en Ctrl+F3 → Teléfono, en una pestaña nueva, **«Más funciones»**. En «Teléfonos» no cabían sin desplazar, y TF hizo lo mismo con «Pedir música».

**Con las cuatro apagadas, la página del teléfono es igual byte a byte a la de la base.** La prueba compila la base aparte (98c2e7f9), enlaza un teléfono en las dos y compara la página (61 482 bytes), el manifiesto y las claves del estado. La rocola también se ve igual: en Ctrl+F3 → Teléfonos, la lista de teléfonos sale igual punto por punto que en la base. Lo único nuevo con todo apagado es la cuarta pestaña con los interruptores.

**Ganchos: ninguno.** No se tocó `Rocola/` ni `sistema/rocola/Xp/Codigo/`. Todo lo nuevo va en `RocolaOs/RocolaOs.*.cs`. F35 usa dos ganchos que ya existían, g136 (el mensajero del escaparate) y g138 (la capa «antes del estado»), por medio del cielo. `python3 Pruebas/RocolaOs/ganchos.py`: TODO BIEN.

---

## 1. F35: anuncios del bar (`anuncio_bar`)

- **En el teléfono del dueño:** en «Y más» aparece «Anuncios del bar» con el interruptor, el texto (hasta 60 letras, con vista previa), los días, «desde» y «hasta», y «Guardar». Hay un solo anuncio a la vez.
- **Dónde se guarda:** en `rocola_anuncio_bar.txt` de los datos, con el texto, los días y las horas. No guarda nada de nadie.
- **Cómo se limpia el texto que llega:** es solo texto. Se quitan los controles, los cambios de dirección (U+202E y similares), los separadores de renglón, los espacios de ancho cero y los emojis partidos, y se juntan los espacios. Se corta a 60 letras, contando un emoji como una letra. Si llega `<b>`, se queda como texto.
- **En la rocola:** sale con la etiqueta «AVISO DEL BAR» y borde dorado.
  - En la atracción, entra en el turno de los avisos que se van turnando bajo la ficha del disco.
  - En el reposo con música, sale arriba al centro, encima de la franja «AHORA SUENA».
  - Nunca sale mientras alguien elige (la calma del cielo, `RocolaOsCieloEscena.Eligiendo`). Se va y vuelve con un fundido.
- **Memoria y A4:** la imagen de la cápsula se hace solo cuando cambia el texto o el alto de la pantalla, fuera del cuadro. En cada cuadro solo se mira un número y se dibuja una textura. El horario se revisa una vez por segundo.
- **Bitácora:** apunta cada cambio con el nombre del teléfono.

| Qué | Dónde |
|---|---|
| Lo guardado, la limpieza y el horario | `RocolaOs/RocolaOs.Telefono55Anuncio.cs`: `Limpia` l. 102, `SaleAhora` l. 141, `Guarda` l. 156 |
| Lo que se dibuja | mismo archivo: `Dibuja` l. 215, el pintor y el mensajero desde l. 272, `Registra` l. 336, `RocolaOsAnuncioTurno` l. 348, `RocolaOsAnuncioReposo` l. 358 |
| La orden `api/t55/anuncio` y el estado | `RocolaOs/RocolaOs.Telefono55.cs` l. 25; entra por `RocolaOs.TelefonoMando.cs` l. 80 (estado) y l. 112 (órdenes) |
| La página | `RocolaOs/RocolaOs.Telefono55Pagina.cs`; se pega en `RocolaOs.TelefonoPagina.cs` l. 422, en los mismos sitios que las ideas de TB y lo de TF |

## 2. B29: «Algo pasó» (`algo_paso`)

- **El botón:** va debajo de «Ahora suena» y tiene cuatro opciones grandes de un toque: «Se tragó una moneda», «Se trabó», «Sonó mal» y «Otra cosa». No hay que escribir nada. Al tocar, sale la confirmación «Guardado» como en la maqueta b29-3.
- **Lo que guarda:** un archivo de texto en `rocola_algo_paso/` con la hora, el **nombre del teléfono**, lo elegido, lo que suena, la cola, los créditos, `/run/rocola-vivo.txt`, lo último del núcleo y los últimos 10 minutos de cada bitácora.
  - Lo del núcleo son los últimos 10 minutos de `/dev/kmsg`, leídos con el mismo lector de `Plataforma/TeclasBitacora.cs`.
  - El texto pasa por el mismo tapado de llaves que la USB y el .zip.
- **«Sonó mal»:** además guarda un WAV con los últimos 20 s de lo que salió al convertidor (estéreo, 16 bits, 44,1 kHz).
- **Tope:** se guardan como mucho los últimos 20. Al pasar de 20 se borra el más viejo, con su WAV.
- **Cómo se sacan:** entran en lo que se saca con la USB y en el .zip del teléfono (`RocolaOsGuardaUsb.Lista`).
- **Encargados:** el encargado también lo ve y lo puede usar.
- **El anillo de los 20 s:**
  - Se reserva una sola vez (3,4 MB) al encender la clave, desde el latido en el hilo de la pantalla, y se suelta al apagarla.
  - El hilo de la salida nueva (tiempo real) lo llena después de cada periodo, con la mezcla final que va a la tarjeta, sin pedir memoria, sin cerrojos y sin esperar a nadie.
  - Con la clave apagada, el anillo es null y ese hilo solo hace una lectura y sigue.
- **Hilos:** la orden corre en el hilo de la pantalla, porque lo que suena, la cola y los créditos se leen ahí. Escribir los archivos va en otro hilo, para no frenar la pantalla. Si llega otro aviso mientras se guarda uno, se le contesta que espere.

| Qué | Dónde |
|---|---|
| La orden y el guardado | `RocolaOs/RocolaOs.Telefono55AlgoPaso.cs`: `Orden` l. 56, `Guarda` l. 81, `Nucleo` l. 165, `EscribeWav` l. 197, `Recorta` (tope de 20) l. 212, `PonEnLista` l. 225 |
| El anillo | `RocolaOs/RocolaOs.SalidaNuevaAnillo.cs` (`AnilloLlena` l. 34); una línea en `RocolaOs.SalidaNuevaMotor.cs` l. 264 |
| USB y .zip | una línea en `RocolaOs.GuardaUsb.cs` l. 136 |

## 3. T1: la llave ya no viaja por el WiFi (`telefono_seguro`)

### Cómo funciona la firma, en palabras simples

1. **El QR lleva la llave después del «#»:** `http://rocola:8741/e/#LLAVE`. Lo que va después del «#» el navegador **nunca** lo manda por la red; la página lo lee de su propia dirección. Así la llave sale de la pantalla de la rocola y llega a la cámara del teléfono, pero no cruza el WiFi.
2. **La página segura vive en `/s/`.** Es la misma para todos los teléfonos y no lleva nada de ninguno. Guarda la llave en su propio «#», y por eso el icono de la pantalla de inicio la conserva; en iPhone el icono no comparte lo guardado en Safari.
3. **Cada orden va firmada.** Antes de mandar algo, la página le pide a la rocola un número (`/s/api/num`). Ese número vale 2 minutos y **una sola vez**. Con él calcula la firma: **HMAC-SHA256** del texto «MÉTODO ⏎ dirección con lo que lleva ⏎ número».
   - La llave de la firma es el **SHA-256 de la llave del teléfono**, que es justo lo que la rocola ya guarda en `rocola_telefonos_llave.txt`. Por eso no cambió lo guardado.
   - La firma va en las cabeceras `X-Rocola-Num` y `X-Rocola-Firma`.
   - El SHA-256 y el HMAC están hechos en JavaScript simple, porque en http no existe `crypto.subtle`.
4. **Lo que puede hacer alguien que copie una orden de la red:**
   - No la puede repetir, porque su número ya se gastó: la rocola contesta **428**.
   - No la puede cambiar, porque la firma ya no cuadra: **401**.
   - No puede inventar otra, porque no sabe la llave: **401**.
5. **Los números:**
   - Llevan su hora y una marca de la rocola (un HMAC con un secreto que nace al abrir el programa y nunca sale de la memoria).
   - Por eso la rocola no tiene que guardar los que reparte: solo recuerda los ya gastados, durante 2 minutos.
   - Un número solo se gasta con una orden bien firmada.
6. **Imágenes y descargas:** las portadas, la foto de la pantalla y las descargas no pueden llevar cabeceras. Para ellas, cada lectura firmada del estado da un **pase** en una galleta (HttpOnly, SameSite=Strict, solo para `/s/`, 10 minutos). El pase **solo** sirve para leer esas cuatro cosas; nunca para cambiar algo.
7. **Los teléfonos ya enlazados siguen funcionando** como hoy, por `/t/<llave>/`, hasta que se vuelvan a enlazar.
   - En su página sale el aviso suave de t1-tel-aviso.
   - En Ctrl+F3 → Teléfono cada uno dice «● seguro» o «● enlazar otra vez».
   - Uno enlazado de la forma nueva **ya no entra** con la llave en la dirección.

| Qué | Dónde |
|---|---|
| Números, mensaje, pase y rutas de `/e/` y `/s/` | `RocolaOs/RocolaOs.Telefono55Seguro.cs`: `NumNuevo` l. 73, `NumVale` l. 83, `Mensaje` l. 116, `PaseNuevo` l. 143, el JS de la firma desde l. 172, `RutaSegura` l. 243 |
| La bandera «s» y lo que ya no entra por `/t/` | `RocolaOs/RocolaOs.Telefono.cs`: claves l. 47, `Seguro` l. 65, l. 227, `ValidaFirma` l. 297, `EnlazaSegura` l. 325 |
| Leer las cabeceras y entrar por `RutaSegura` | `RocolaOs/RocolaOs.TelefonoServidor.cs` l. 212 y l. 276 |
| La lista de dos renglones en Ctrl+F3 | `RocolaOs/RocolaOs.UnicaTelefono55.cs` (`UnicaFilaLista2` l. 126) |

## 4. T2: teléfonos de encargado (`telefono_roles`)

- **Al enlazar en Ctrl+F3** se elige «Dueño (todo)», que es la opción de entrada, o «Encargado (poner canciones y la fila)». Son dos cajas, como en la maqueta.
- **La lista** dice el tipo de cada teléfono. Con lo que hay hoy, todos son «Dueño».
- **Lo que ve el encargado:** solo el Inicio: «Ahora suena», «Algo pasó», la fila (mover, SALTAR, REGRESAR y quitar, de TF) y pedir canciones (con `telefono_pedir` encendida). No ve el volumen, el modo noche, los ajustes ni «Y más».
- **La rocola lo comprueba en cada orden** (`LeToca`). Si un encargado pide algo que no le toca, recibe **403** aunque la página no lo enseñe, y nada cambia.
- **Agregar un encargado desde el teléfono del dueño:**
  1. El dueño toca «Agregar teléfono de encargado» y escribe el nombre.
  2. La rocola arma un QR de un solo uso que dura 10 minutos, con su propio generador (`RocolaOs.Qr.cs`), y la página lo dibuja.
  3. El empleado lo escanea y queda enlazado como encargado, con el nombre que escribió el dueño.
- **Reglas de esos teléfonos:**
  - El tope de 5 teléfonos es el mismo.
  - Un encargado no puede agregar teléfonos.
  - Quitar teléfonos sigue siendo **solo** desde Ctrl+F3.
- **Cerrar Ctrl+F3** anula el QR que se veía ahí, como siempre. El QR que pidió el teléfono del dueño sigue sus 10 minutos.
- **El archivo:** el tipo va en una quinta columna de `rocola_telefonos_llave.txt` («e»; la «s» es de T1). Esa columna solo se escribe si no está vacía, así que con lo de hoy el archivo queda igual que antes, con 4 columnas y permisos 0600.

| Qué | Dónde |
|---|---|
| Lo que le toca al encargado | `RocolaOs/RocolaOs.Telefono55Seguro.cs` `LeToca` l. 49; el 403 en `RocolaOs.TelefonoServidor.cs` l. 317 |
| Agregar encargado | `RocolaOs.TelefonoServidor.cs` l. 318 → `AgregaEncargado` (`Telefono55Seguro.cs` l. 319), `QrHex` l. 224, `RocolaOsTelefono.NuevaProvisionalEncargado` (`Telefono.cs` l. 264) |
| «¿Quién lo va a usar?» | `RocolaOs/RocolaOs.UnicaTelefono55.cs` `UnicaFilaQuien` l. 33; se pone en `RocolaOs.UnicaTelefono.cs` l. 113 |
| Cerrar Ctrl+F3 | `RocolaOsTelefono.AnulaProvisionalDeLaRocola` (`Telefono.cs` l. 364) |

---

## Pruebas

Las corridas se hicieron con datos inventados: tonos de 20 s hechos con ffmpeg, en las carpetas que pide el encargo; `rocola_teclas.txt`; y `ROCOLA_DATOS`, `ROCOLA_RUN` y `ROCOLA_PANTALLA=fuera:1280x1024`. Nada de esto es la computadora del bar.

| Prueba | Resultado |
|---|---|
| `dotnet build RocolaXp.csproj -c Release` | 0 errores, 10 avisos (los de siempre, los mismos que la base). Cada commit compila solo. |
| `dotnet publish ... -r linux-x64 -p:RocolaPerfil=a4` | sin avisos IL ni AOT (solo los 10 avisos de siempre del compilador); el ejecutable mide 21 MB |
| `--prueba-unica` | 731 bien, **1 mal**: «Pantalla > La pared y el disco: todo cabe sin desplazar (771 de 554 px)». **La base da el mismo mal** (711 bien, 1 mal) con los mismos datos y con datos vacíos: es de la sección Pantalla, que esta rama no toca. Esta rama hace 20 comprobaciones más que la base, y todas dan bien. |
| `--prueba-telefono` | 54 bien, 0 mal |
| `--prueba-telefono-pedir` | 16 bien, 0 mal |
| `--prueba-teclas` | TODO BIEN (72 comprobaciones) |
| `--prueba-memoria-cuadro` | 35 bien, 0 mal |
| `--prueba-telefono55` (nueva) | 42 bien, 0 mal |
| `Pruebas/RocolaOs/telefono/prueba.sh` | 113 bien, 0 mal. La primera vez fallaron 9 de la escena «sistema» porque en esta máquina no había busybox, que esa escena usa para correr el guion de actualizar. Con busybox instalado, «sistema» da 15 bien, 0 mal. |
| `Pruebas/RocolaOs/telefono/ideas.sh` | 69 bien, 0 mal |
| `Pruebas/RocolaOs/telefono/pedir.sh` | 52 bien, 0 mal |
| `Pruebas/RocolaOs/telefono/pedir-spotify.sh` | 11 bien, 0 mal (con la API falsa y el Soloist falso compilados aparte) |
| `Pruebas/RocolaOs/salida-nueva/prueba.sh` (por el anillo) | TODO BIEN (168 comprobaciones). Para ver el anillo en el hilo de tiempo real, se repitieron las partes flujo, cadena, xrun y atascada con `algo_paso=1` en el rocola_os.txt de cada escena (una copia temporal del guion que ya se borró): TODO BIEN (42 comprobaciones). |
| `Pruebas/RocolaOs/telefono55/prueba.sh` (nueva) | **101 bien, 0 mal** |
| `python3 Pruebas/RocolaOs/ganchos.py` | TODO BIEN. Avisa que no compara Codigo/ byte a byte porque el clon no trae la base 2e03c01; `git diff 98c2e7f9 HEAD -- sistema/rocola/Xp/Codigo Rocola` sale vacío. |

### La orden nueva `--prueba-telefono55` (`RocolaOs/RocolaOs.Telefono55Prueba.cs`)

Prueba esto sin red:

- **Las claves:** las cuatro están declaradas, apagadas de fábrica y ninguna activa.
- **Con todo apagado:** todas las piezas de la página salen vacías; no hay «t55tel» en el estado de un teléfono viejo; el anillo no está reservado; y no hay U+2028 ni U+2029 en la página.
- **La limpieza del anuncio:** el texto se corta a 60 letras; los controles, los cambios de dirección y los espacios de ancho cero se quitan; un emoji partido se quita; y `<b>` se queda como texto.
- **Horas y horarios:** se aceptan y se rechazan bien, y el horario de viernes de 22:00 a 02:00 cruza la medianoche.
- **El anillo:** llenar 911 periodos pide **0 bytes**; la copia mide 20 s exactos y no es silencio; y la cabecera del WAV es correcta.
- **Números y firma:** los números valen una sola vez, y uno cambiado o inventado no vale. La firma de la rocola coincide con la del mensaje.
- **QR y encargado:** el QR cifrado sale con la llave del dueño y sin ella no. `LeToca` deja pasar 10 órdenes del encargado y rechaza 13 que no le tocan.

### La batería nueva `Pruebas/RocolaOs/telefono55/prueba.sh`

Corre el programa de verdad fuera de pantalla, con la tarjeta con reloj. El «teléfono» es curl, y para la firma usa node con **el mismo JavaScript** que sirve la rocola: `firma.js` lo saca de la página guardada.

| Escena | Qué prueba | Resultado |
|---|---|---|
| apagada | La página, el manifiesto y las claves del estado son iguales a la base; las órdenes nuevas dan 404; `/s/` da 404; el archivo de llaves tiene 4 columnas | 11 bien |
| anuncio | El texto limpio y acotado, el archivo, los días y horas, los 400 y la bitácora con el nombre | 11 bien |
| pantalla | La rocola con el anuncio en la atracción y en el reposo con música, encendido contra apagado; cuenta el dorado del borde (`dorado.py`) | 3 bien |
| algo | Los cuatro tipos, la carpeta con bitácoras, vivo, núcleo, cola y créditos; «Sonó mal» con su WAV de 20 s; el tope de 20; el .zip; ninguna llave | 15 bien |
| seguro | Enlazar por el fragmento; órdenes firmadas; la **repetida da 428** y la **mal firmada da 401**; los viejos siguen; el nuevo ya no entra por `/t/`; ninguna llave en la bitácora | 26 bien |
| roles | El encargado recibe **403 en las 21 órdenes** que no le tocan y nada cambia; sí puede «Algo pasó», buscar y la fila; el QR de un solo uso, cifrado y leído con OpenCV (`qr.py`); el tope de 5; cerrar Ctrl+F3 no anula el QR del encargado | 27 bien |
| f3 | Ctrl+F3 → Teléfono con teléfonos inventados, apagado y encendido; apagado, la lista igual punto por punto que en la base | 5 bien |
| pagina | El JS de las páginas con todo encendido pasa `node --check` | 3 bien |

En la escena «pantalla» del reposo, la canción «Larga» dura 3 minutos. El reposo con música llega tras unos 40 s sin botones, y una canción de 20 s ya habría terminado.

## Capturas

Están en `capturas/`, con su `LEEME.md`. Son de la rocola de verdad, fuera de pantalla: el anuncio en la atracción y en el reposo (encendido y apagado), y Ctrl+F3 → Teléfono apagado, encendido, con «Encargado» elegido y la pestaña «Más funciones». El QR de enlazar aparece tapado porque lleva una llave de prueba.

## Lo que no hice y por qué

- **No hay capturas de la página del teléfono con Chrome a 390x844.** En esta máquina no hay Chrome: la descarga de Google da 403 y el sitio de los navegadores de Playwright está cerrado por el entorno, y no lo rodeé. La página sí se probó entera con curl, con node (firma y sintaxis) y byte a byte contra la base. Falta que alguien la abra en un teléfono o con `Pruebas/RocolaOs/telefono/pedir.sh` en una máquina con Chrome.
- **No se probó en un iPhone de verdad** que el icono de la pantalla de inicio conserve el «#». El manifiesto de `/s/` no lleva `start_url`, para que el icono guarde la dirección con su «#».
- **El cuerpo de una subida (`api/subir`) no entra en la firma.** Sí entran el método, la dirección y el número, así que no se puede repetir ni mandar a otro sitio, pero alguien en medio podría cambiar el archivo de esa subida.
- **Ningún flujo de GitHub Actions** se lanzó, y no se tocó otra rama.

## Decisiones mías que el dueño puede cambiar

1. **La página es una sola para todos los teléfonos.** Lo propio de cada uno llega en el estado («t55tel»). La página solo esconde; quien comprueba cada orden es la rocola.
2. **Con T1 encendida, un dueño enlazado a la vieja no puede agregar encargados** (409), porque su QR viajaría por el WiFi. Tiene que enlazarse otra vez.
3. **El QR del encargado va cifrado** con la llave del dueño cuando el dueño es seguro, para que tampoco viaje en claro.
4. **El QR que pide un teléfono no se dibuja en Ctrl+F3** y anula el que hubiera. Cerrar Ctrl+F3 solo anula el de la rocola.
5. **El nombre del encargado no puede repetir el de un teléfono de dueño** (409).
6. **Los números valen 2 minutos**, el pase 10 minutos y el QR del encargado 10 minutos.
7. **El anuncio depende del cielo** («cielo» encendido) y en el reposo usa el mismo fundido que la franja «AHORA SUENA».
8. **El WAV de «Sonó mal» solo se hace con la salida nueva por tarjeta**, que es la que tiene el anillo, y va sin tramado: es la mezcla redondeada a 16 bits.
9. **Con T1 o T2 en uso, la lista de Ctrl+F3 es de dos renglones.** Si se apagan las claves pero queda algún teléfono «seguro» o «encargado», la lista sigue diciéndolo, y `/s/` sigue viva mientras haya un teléfono seguro. Así apagar la clave no deja fuera a nadie.

## Posibles choques al juntar con las otras ramas de la 55

Lo que esta rama toca en archivos compartidos son pocas líneas, cada una marcada con «la 55, claude/55-telefono»:

- **`RocolaOs.TelefonoPagina.cs`:** el `Replace` de `Principal()` (l. 422) y la marca `<!--T55-TRAS-AHORA-->` (l. 174).
- **`RocolaOs.UnicaTelefono.cs`:** las `Pestanas` (l. 63), la pestaña 3 (l. 97), la lista y «¿Quién lo va a usar?» (l. 108-142) y `AlCerrar` (l. 66).
- **`RocolaOs.Telefono.cs`:** las claves (l. 42-48), `Latido`, la quinta columna y las rutinas nuevas (l. 256-366).
- **`RocolaOs.TelefonoMando.cs`** (l. 80 y 112), **`RocolaOs.TelefonoServidor.cs`** (la clase ahora es `partial`; la petición tiene campos nuevos), **`RocolaOs.GuardaUsb.cs`** (l. 136, `Lista`) y **`RocolaOs.SalidaNuevaMotor.cs`** (l. 264, el bucle de la salida).

`claude/55-pantalla` (F31-F33) y `claude/55-fondo-programa` pueden tocar el cielo, la salida o la USB. Si chocan, conviene juntar a mano, dejando las dos líneas.
