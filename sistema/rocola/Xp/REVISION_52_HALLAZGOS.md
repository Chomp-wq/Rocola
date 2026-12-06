# Hallazgos de la revision para la 52 (comprobados por el orquestador)

## Pared y portadas (revisor P)
- P1 CONFIRMADO (rendimiento) ParedGenerosCatalogo.cs Mide (~966) y Recorta (~982): EnumerateFiles(AllDirectories) con FileInfo de TODA la cache (con miniaturas), Mide cada 64 portadas desde el hilo que baja. Enumerar sin FileInfo (FileSystemEnumerable con Length) y un solo medidor a la vez (CompareExchange).
- P2 CONFIRMADO (rendimiento) el tope de la cache (300 MB, TopeBytes ~730) incluye las miniaturas de XP (~110-140 KB cada una): con 500 paginas por letra caben ~2 400 discos; Recorta borra primero lo «no usado» comparando por mbid (las miniaturas tienen otro nombre: cuentan como no usadas) y al volver a una pagina XP rehace la miniatura (decodificar + escalar + PNG). Con el espacio propio (datos.img de 20 GB) subir el tope (p. ej. 2 GB, dejando sitio) y/o no borrar miniaturas de portadas en uso.
- P3 (rendimiento, disco) ParedPortadas.cs Extrae: EscribeAtomico con fsync por cada portada sacada del paquete (regenerable): sin fsync cuando la carpeta esta en el espacio propio (ext4), con el en el NTFS.
- P4 ParedPortadas.cs BajaParte: al reemplazar una parte, el indice viejo sigue hasta CargaIndice: Tiene()=true y Extrae()=0 -> las portadas de esa parte se piden a la red unos minutos. Actualizar el indice junto con el Move; y revalidar la parte despues de abrir el FileStream (B).
- P5 (menor) Extrae: byte[] por portada -> arreglo por hilo.

## Lo arreglado en la revision 51 (revisor R)
- R1 CONFIRMADO rocola-actualiza: el zcat de >1 GB al NTFS (y el rm de sistema.img antes) sin ningun sync durante minutos: un apagon ahi deja el NTFS «sin revisar». sync cada ~10 s en el bucle del zcat (volviendo a mirar rocola-disco-revisar) y uno tras el rm.
- R2 CONFIRMADO ArchivosGestor.cs:222 Carga en hilo sin numero de generacion: dos lecturas a la vez (USB lenta) -> la ultima en acabar pisa la lista; l==null sin estado. Contador de generacion; con l==null, el motivo en el estado.
- R3 UnicaArchivos.cs RocolaOsArchivosSueltaUsb: pone unicaArMontoUsb=false antes de Desmonta; si el umount falla no se reintenta (inofensivo: queda de solo lectura).
- R4 (probable) TelefonoServidor: las conexiones en RocolaOs.Hilo (nice 19, Lowest): con el A4 cargado el telefono puede dar «Sin conexion». Prioridad normal.
- R5 (menor) Ajena salta el conteo de fallos con una cabecera (la llave es de 32 bytes: no explotable). Contador aparte con tope mas alto.
- R6 (menor) QuitaPartesViejas repite el aviso de la linea que no vale en cada arranque.

## Sonido (revisor S)
- S1 CONFIRMADO Billar2Etapa.cs:281: el tramo B lee RocolaOsBocinasEscucha.Objetivo (la comparacion «con o sin la correccion») tambien cuando se arma PARA MEDIR (Billar2.cs:168 r.Midiendo / :182 paraMedir; de dia obj.Noche==D.Noche==null pasa): si el dueno compara mientras el repaso mide con la B, se guarda una medida B hecha con la curva candidata (y la huella de la guardada) -> volumen mal fijado de esa cancion. Parametro «sigueLaComparacion» solo al armar para sonar.
- S2 (probable) SalidaNuevaMotor.cs ~205-215/465: una tarjeta que abre bien y falla al momento (USB a medio desconectar) se reabre sin pausa en el hilo FIFO, con dos renglones de bitacora por vuelta. Si duro abierta menos de 2 s, esperar ~1 s antes de reabrir y apuntar como mucho uno por segundo.
- S3 (probable) BocinasCelular LeeLaUsb no mira si suena algo: lee cada grabacion entera (hasta 200 s) y reserva ~100 MB en el LOH por archivo -> limpiezas de memoria con musica pagada sonando. Esperar a la rocola callada (como el barrido) y/o reservar menos.
- S4 (menor) BocinasCelular LeeRaices: si Calcula truena, la USB se queda montada (finally Desmonta).
- S5 (K3, conocido) SalidaNuevaCliente.Escribe crea RemuestreoContinuo dentro del cerrojo que espera el hilo FIFO (solo fuentes que no son de 44,1 kHz).
- S6 (menor) BocinasCelularSenal.Todo() se calcula en el hilo de la pantalla la primera vez (~2,6 M senos, 20 MB): hornearla de fondo al abrir la hoja.

## Buscador y Spotify (revisor B) — nada cobra dos veces ni suena sin creditos
- B1 (rendimiento, probable) MusicaCasaPantalla.cs RocolaOsCasaPinta -> RocolaOsCasaRectTitulo: con una de la casa sonando y la pared/disco/buscador a la vista, cada cuadro mide texto y busca la escala del titulo (bucle de CabeConLetra). Guardar el rectangulo por su clave.
- B2 (menor) MusicaCasaNucleo CasaNoPedido: mientras XP no suelta la anterior, cada 500 ms un renglon «se ofrece a la rocola» y un encargo: apuntar una vez por uri.
- B3 (menor) SpotifyCatalogoMemoria ~190: un archivo con fecha futura (reloj adelantado) se trata como recien hecho: con horas<0, vencido.
- B4 (mejora) DiscoDoradoCubierta: hornear la portada dorada (512x512, PNG) de fondo al arrancar, no en el hilo de la pantalla la primera vez.

## El sistema y Ctrl+F3 (revisor 5)
- V1 CONFIRMADO Archivos.cs:233 (regresion de la 51, D10) y GuardaUsb.cs:373 (desde la obra G): saltan todo montaje bajo /rocola*, pero rocola-discos monta al prender cada USB puesta en /rocola/discos/sdX1 (solo lectura): una USB que ya estaba puesta al prender no sale en Archivos ni en «Guardar en la memoria USB» hasta quitarla y ponerla. Excluir solo /, /boot, /rocola, /rocola/disco(/...) y /rocola/datos(/...); dejar /rocola/discos/*; en GuardaUsb, si ya esta montada ahi, remontar rw solo mientras guarda (nosuid,nodev,noexec) y devolverla a ro (como ya hace con la de Archivos).
- V2 (probable) Vida.cs RocolaOsLibre(): no cuenta una copia de Archivos en marcha (tras cerrar la ventana), RocolaOsGuardaUsb.Corriendo ni la bajada del paquete de portadas: el reinicio de madrugada puede cortarlas. Anadirlas.
- V3 (a sabiendas, sin cambio) init crece_hazlo: un apagon durante el llenado con ceros de los 20 GB deja el NTFS marcado (una sola vez, con «NO APAGUES»).
- Mejora a: RocolaOsActualiza.Luz() llama a UltimoSuceso() sin cache cada 2 s en el hilo de la pantalla (lee sistema.txt y sistema-malas del NTFS): cache de 2 s como unicaActSuceso.
