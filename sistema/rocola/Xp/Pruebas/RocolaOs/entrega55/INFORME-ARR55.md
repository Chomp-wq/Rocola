# INFORME ARR55 (la 55): lo que faltaba del encargo ENCARGO-ARR55.md

Rama `claude/55-arr55`. Ya estaban hechos y subidos A (B21, 47a03f5f), B (B23, bea77104) y lo de C no hacia falta (CONFIG_WATCHDOG ya va
en busybox.fragment). Aqui: D (B25), E (los cuatro del telefono), F (la barra a 1024x768) y la revision pedida de initramfs/init.
Compilado con `dotnet build RocolaXp.csproj -c Release`: 0 errores, los 10 avisos de siempre. `python3 Pruebas/RocolaOs/ganchos.py`: TODO BIEN
(91 archivos de Codigo/ comparados con 2e03c01, 45 con ganchos). **Codigo/ no se toco**: todo lo nuevo esta en RocolaOs/. Ningun flujo de
GitHub Actions lanzado. La base para comparar es el commit 5087eb29 compilado aqui (las rutas /root/rocola-trabajo del encargo son de otra
maquina).

## Que cambie (archivo y linea)

### D. B25: los errores del disco de la musica (commit 9c1df45b)
- `RocolaOs/RocolaOs.DiscoErrores.cs:17, 27-29`: los renglones de ntfs3 y EXT4 que deja un apagon («Mark volume as dirty...», «EXT4-fs ... error»)
  se siguen reconociendo pero van APARTE: solo a la bitacora, no cuentan para el aviso rojo «respalda tu musica», ni para Equipo, ni para
  rocola-vivo. Solo cuentan los de E/S y ata del disco de la musica.
- `RocolaOs.DiscoErrores.cs:221` (fsTotal y lo de los de ntfs3/EXT4), `:224` (yaDichos) y `:307-325` (la marca): el resumen «al abrir» sale una vez
  por encendido. Se guarda en `$ROCOLA_RUN/rocola-disco-errores-dichos` cuantos ya se dijeron (en /run: se borra al apagar); al reabrir la rocola
  en el mismo encendido no se repiten, y si hubo nuevos dice solo los que faltaban.
- `RocolaOs/RocolaOs.DiscoErroresPrueba.cs:8, 131-176`: casos nuevos (reabrir con el mismo error viejo, reabrir con uno nuevo, un apagon de ntfs3 y
  de EXT4 que no prenden el aviso, mezclados con uno de E/S que si).

### E. El telefono (lo de las capturas, CAP55-LEEME.md)
1. **Las vistas del dueno salian debajo del Inicio.** `RocolaOs/RocolaOs.Dueno55Telefono.cs:483-493, 495, 500`: las vistas (La semana, Revisar la
   biblioteca y sus hojas, Cosas escondidas) se mueven dentro de `#pMas` al cargar, y se abren como la de Anuncios del bar: `duVe()` esconde lo
   demas de «Y mas» y muestra la vista; `abre()` pasa primero a la pestana «Y mas»; al cambiar de pestana (envoltura de `irTab`) la vista se
   cierra y «Y mas» vuelve a su lista. Ya no se toca la `ve()` de la pagina base, asi que el aviso y «Algo paso» del Inicio no se mezclan.
2. **«Apagado» con el interruptor encendido.** `RocolaOs/RocolaOs.Telefono55Pagina.cs:65-70`: nueva `anPintaEstTx()`, la llaman el formulario y el
   estado: si el interruptor se movio y no se ha guardado dice «Encendido · sin guardar» (o «Apagado · sin guardar»); guardado dice lo de siempre.
3. **El telefono viejo y «Agregar telefono de encargado».** `RocolaOs.Telefono55Pagina.cs:120` (CSS `.t2gris`), `:128-130` (la nota `#t2No`),
   `:138-140` (`t2Aplica`) y `:147` (el boton no hace nada en gris): si la llave segura esta encendida y este telefono se enlazo a la forma vieja
   (`agregaSeguro=false`, que la rocola ya mandaba: RocolaOs.Telefono55Seguro.cs:70, lo mismo que decide el 409), la tarjeta sale en gris con
   «Primero vuelve a enlazar este telefono (Ctrl+F3 → Telefono); despues ya puedes agregar encargados desde aqui.» y el nombre y el boton apagados.
4. **El MP3 roto no salia como danado.** Por que: la revision (X9) no lee los archivos de musica; solo sabia de los danados que la rocola no pudo
   abrir AL TOCARLOS en esta sesion (Codigo/AperturaAudio.cs) y de los incompatibles. En las capturas (CAP55-w/prep.py) el MP3 roto nunca se pidio,
   asi que no podia salir. Es del programa: la medida de fondo SI intenta abrir cada cancion, pero cuando fallaba no lo apuntaba en ningun lado.
   - nuevo `RocolaOs/RocolaOs.DanadasMedida.cs`: una tabla en memoria ruta → firma del archivo (la misma AudioFileSignature de la rocola). Solo
     apunta si el error es de archivo danado (`Form1.EsArchivoDanado`, el mismo criterio de al tocar); un fallo del disco (IOException) no.
     Si el archivo cambia (otra firma) deja de contar.
   - `RocolaOs/RocolaOs.MedidaTabla.cs:676`: en el `catch` de `RocolaOsAbreParaMedir` se apunta (`RocolaOsDanadasMedida.Apunta`).
   - `RocolaOs/RocolaOs.Dueno55Revisa.cs:12, 264-265`: la revision lo pone en «Archivos danados» con «No se pudo abrir al medirlo: el archivo esta
     danado.» No escribe nada en el disco de la musica (solo lee la tabla en memoria). Al reabrir la rocola se vuelve a ver cuando la medida
     lo intente otra vez.
   - `RocolaOs/RocolaOs.Dueno55Prueba.cs:46, 203-221`: 5 comprobaciones nuevas en --prueba-dueno55.

### F. La barra de instrucciones a 1024x768: NO hizo falta cambiar nada
Lo medi con una compilacion de depuracion aparte (un renglon a stderr en `Medida` y en la creacion de `hbFont`, Form1.cs ~2672 y ~2699; no se
subio y Form1.cs quedo igual). A 1024x768 la primera medida (alto 44) y `hbFont` ya ven la ventana en 1024x768 con `Chica`=si; a 1280x1024,
1280x1024 con `Chica`=no. Nunca se mide antes de que la ventana tenga su tamano final, asi que la barra se reserva y se dibuja con la misma letra.
Lo de meter `Chica` en la clave del cache (REV55B) seria blindaje para algo que hoy no pasa: no lo hice para no tocar Codigo/ sin necesidad.

## La revision de initramfs/init: si «ntfsck -a» se corto, ¿se monta con force y con escritura? SI (no lo cambie)
`sistema/board/rocola/initramfs/init`, `monta()` (lineas 56-63): primero `mount ... rw` normal; si falla, `revisa` y otra vez normal; si `revisa`
devuelve 1, la linea 62 monta **`rw,noatime,force`** y pone FORZADO=1. `revisa()` devuelve 1 cuando `-a` se corto por el tope (linea 157,
`*tope*` → `_cortada=1`), cuando se renuncio tras 3 cortes (lineas ~121-126) y siempre que la revision no dejo el disco bien (linea 173; con `-a` cortado el mensaje lo dice en la 169: «se trata como marcado»). O sea:
con `-a` cortado, el NTFS SI se monta con force y con escritura. Lo unico que lo contiene hoy es FORZADO: no se agranda datos.img ni se crean
imagenes nuevas (comentario de la linea 343), S99rocola apunta `/run/rocola-disco-revisar` (lo contenido de la rocola) y la rocola solo escribe
dentro de datos.img y sistema.img, que ya existen. Un caso aparte: el espejo del MFT distinto SIN marca, con `-a` cortado, monta normal sin
force (linea 60) porque el disco no estaba marcado.

No lo cambie porque no tengo como probarlo bien aqui y el riesgo es dejar la rocola sin arrancar: montar el NTFS de solo lectura obliga a que
sistema.img y datos.img (que viven en el NTFS) se monten tambien de solo lectura, y entonces la rocola arranca sin poder guardar creditos ni
cola. Eso hay que probarlo con el sistema entero en QEMU (Buildroot y el nucleo 6.12.47), que aqui no esta. Opciones para que decidas:
1. NTFS `ro` cuando `-a` se corto, sistema.img `ro` y los datos en un tmpfs (se pierden al apagar; el telefono avisa en rojo).
2. Igual que la 1, pero los datos de solo lectura y los creditos solo en memoria.
3. Dejar como esta (force, pero sin agrandar ni crear nada) y dar mas tiempo a `-a` (B21 ya da el doble la siguiente vez, hasta 40 min).

## Las pruebas (numeros)
| Prueba | Resultado |
|---|---|
| `--prueba-disco-errores` | 57 bien, 0 mal |
| `--prueba-dueno55` | 74 bien, 0 mal (5 nuevas de E4) |
| `--prueba-telefono55` | 47 bien, 0 mal |
| `--prueba-telefono` | 54 bien, 0 mal |
| `--prueba-unica` | 761 bien, 0 mal, 1 aviso (el de siempre) |
| Bateria `dueno55/prueba.sh` (REF = 5087eb29) | 119 bien, 0 mal (con «apagada»: la pagina igual byte a byte a la de la base) |
| Bateria `telefono55/prueba.sh` (D0 = los datos inventados de dueno55/datos.sh, REF = 5087eb29) | 100 bien, 1 mal en la corrida entera: el 1 mal fue que a esta maquina le faltaba OpenCV para leer el QR (`qr.py`: «No module named cv2»), no del programa. Con OpenCV puesto, la escena «roles» otra vez: 27 bien, 0 mal. O sea 101 bien, 0 mal (con «apagada»: la pagina igual byte a byte a la de la base, 61905 bytes) |
| `Pruebas/Lanzador` caso presion | 9 BIEN, 0 MAL |

El lanzador se corrio con el BusyBox 1.36.1 de Ubuntu (estatico) como «sistema», no con el 1.37 compilado de la rocola: aqui no hay un
sistema Buildroot compilado. El `sh -n` de los guiones paso con ese BusyBox.

## Capturas (Playwright, 390x844, datos inventados)
En `entrega55/arr55-capturas/`, con el guion que las saca (`corre.sh`, `fotos.mjs`, `ht.py`): la rocola fuera de pantalla con los datos de
`dueno55/datos.sh` (bandas y canciones inventadas, «Telefono del dueno»), Chromium sin pantalla como telefono, puerto 18801.
- `e1-1` a `e1-4`: «Y mas» → La semana se abre dentro de «Y mas» (pestana «Y mas» marcada); al ir a Inicio la vista se cierra y el Inicio sale
  normal; al volver a «Y mas» esta la lista.
- `e2-1` a `e2-3`: Anuncio «Apagado» → interruptor encendido sin guardar dice «Encendido · sin guardar» → guardado «Encendido · todos los dias,
  de 18:00 a 21:00».
- `e3-1`: con la llave segura encendida, el telefono enlazado a la vieja ve «Telefonos de encargado» en gris con la nota.
- `e4-1` y `e4-2`: «Revisar la biblioteca» → «Archivos danados» con «09 Rota» SIN haberla tocado («No se pudo abrir al medirlo»).
Ninguna pagina dio errores de JavaScript.

## Lo que no hice y por que
- **El montaje con force tras un `-a` cortado**: explicado arriba; queda para que decidas una de las opciones.
- **F**: no habia nada que arreglar.
- **El NativeAOT y las huellas**: no son de este encargo (los pide el de juntar).
- **Juntar arr55 y fab2 en claude/modest-carson-fa2v2n**: es el paso siguiente, otra tarea; esta rama no toca fab2.
