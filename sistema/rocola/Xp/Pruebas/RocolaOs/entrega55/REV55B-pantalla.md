# REV55B (pantalla): tecopt, guia F6B, «Fondo en una capa» de fabrica, 1024x768
Revision de solo lectura, rama claude/modest-carson-fa2v2n, c8e61264 (diff b40712ac..c8e61264). Ruta base: sistema/rocola/Xp/RocolaOs/.

## Resumen
Ningun GRAVE ni MEDIO. No encontre cobro doble, credito perdido, sonido sin credito, escritura al NTFS ni caida. 5 hallazgos MENORES.

## (1) tecopt (sonido, bit a bit)
BIEN, revisado linea por linea contra la version de antes:
- CadenaNuevaPiezas.cs (tono parejo, campanas): mismo orden de cuentas por filtro; el estado x1,x2,y1,y2 (st[e..e+3]) se devuelve a st al final del bloque, por filtro y por canal; un float impar de sobra se deja igual que antes. Mismos bits.
- TecnicasZumbido.cs DosCanales (:84-124): el mismo indice de estado (canal 1 en nm*4+k*4), la rampa `mezcla` sube una vez por cuadro como antes, mismas formulas de mezcla. Solo entra con ch==2, canal==0 y n par; si no, el camino de antes.
- TecnicasRadio.cs / Reactivo.cs / Volumen.cs: RocolaOsBq es struct (TecnicasB.cs:111); copiado a variables y devuelto ANTES de Limpia()/FinDeTrozo() (se devuelve en :148-149 antes de la linea 150-151 que limpia y llama FinDeTrozo; en Reactivo y Volumen igual). El vaciado de desnormales queda al final del trozo despues de devolver el estado (lo que pide AGENTS).
- RocolaOsMemo (Radio): clave por bits del double, no caduca mal; sin estado heredado (Hereda no lo copia) solo recalcula una vez. Es campo no readonly, asi que la mutacion de struct persiste. `lentaLista/rapidaLista`: 1-(1-a)^vistos solo crece, y vistos solo crece: correcto.
- TecnicasMono.cs (Pow memoizado, bAnt inicial = bits de -1.0, que gdb nunca toma) y Billar2Etapa.cs LadoCero (un lado todo en cero -> FFT de ceros; Calcula solo usa cuadrados: TecnicasMono.cs:107): igual. TecnicasTono.cs: no copia al buf los bloques que no se analizan; llena=0 al crear la pieza, asi que nunca queda un bloque medio copiado.
- Hilos: ninguna pieza nueva comparte buffers entre hilos (xl/xr/zl/zr son de la instancia, una por cadena).
- TecnicasHuella.cs solo registra la orden --prueba-tecnicas-huella; nada se enciende.

## (2) Guia F6B (Fv3Guia.cs, Fv3.cs)
BIEN: tiempos (PrimeraMs 12000, RepiteMs 70000 contados desde t.Fin, Fv3Guia.cs:803-812); CreditsPerCoin es const 4 (Form1.cs:631), el paso 1 y el numero DISP1 salen de ese valor; no sale con searchOpen, configMode, ajustesAbiertos, Asistente, video, ni tapa «lo mas pedido» (se para y rebobina al inicio del paso); apagada (guia_atraccion=0) no hornea nada: Prepara sale con Bmp==null. Cada cuadro no pide memoria (arreglos fv3Items[48], rutas estaticas, maximo 30 dibujos por cuadro segun la prueba). La subida a la tarjeta es poco a poco (1,3 MB por cuadro) y la guia solo sale con t.Subida==t.Ver. El horneo va en hilo «guia-hornea» (RocolaOs.Hilo, nice 19); el reemplazo y Dispose de los bitmaps viejos se hacen en el hilo de la pantalla.
Hallazgos:
- MENOR: Fv3Guia.cs:849-863. Si Hornea lanza excepcion, Horneando vuelve a false y Nuevo sigue null, asi que cada latido (1 s) vuelve a lanzar el hilo, a hornear 62 dibujos y a apuntar el fallo, sin parar mientras dure la atraccion. Arreglo minimo: guardar un `t.FalloHasta = ahora + 60000` en el catch y no pedir horneo antes.
- MENOR: Fv3Guia.cs:~437 (Hornea): si truena a mitad, los SKBitmap ya hechos del arreglo local `r` no se sueltan (fuga de unos MB, una vez por fallo). Arreglo: try/catch que haga Dispose de los no nulos y relance.
- MENOR (comportamiento): cuando la atraccion se cierra con la guia en pantalla, t.Has/t.Fin solo se ponen al volver a pasar RocolaOsFv3Pinta (Fv3Guia.cs:921-935). Al volver a la atraccion termina en el primer cuadro y fija Fin=ahora, asi que la siguiente sale a los 70 s y no a los 12 s que dice la regla. No es danino. Arreglo: en el Latido, si !attractOn y t.Has, poner t.Salida/Has=false y Fin al salir.
- MENOR: la guia no se aparta de los avisos de la atraccion que ya estan a la vista cuando sale (AvisoClaro() solo se mira al arrancar, :816); no tapa nada que alguien elija (la atraccion se va con cualquier boton).

## (3) «Fondo en una capa» una vez (FondoCapaFabrica.cs)
BIEN: corre en el Latido con RocolaOsConfigLeida (no en Arranca), igual que noche_23; marca `fondo_capa_fabrica`, SaveConfigPrefs solo si hubo cambio (cuando ya estaban puestos no escribe rocola_config.txt); pone cieloMedia y fondoCapa igual que el mando (UnicaEquipo.cs:423); el grano no se toca; la calidad «Alta» lo tolera (UnicaEquipo.cs:347-350, no pasa a «a mano»). Una excepcion deja la marca sin poner pero no reintenta en la sesion (mirado=true): no pasa nada, se reintenta al reabrir. Unico efecto para el dueno: pisa UNA vez un fondo_capa=0 que ya tuviera, como lo decidio.

## (4) Pantalla 1024x768 (Pantalla1024.cs, g1690-g1695)
BIEN: `Chica` solo es true con alto<900 y ancho<1180 y la funcion encendida; con cualquier otra medida cada gancho devuelve exactamente el valor de XP (PuntosPie, PxAyuda, Cuenta, TituloAyuda y RocolaOsSiguienteIzq devuelven lo mismo que reciben; BuscadorLetraGrande.cs:165 solo actua con Chica). A 1280x1024 sale igual. GANCHOS.tsv trae los 6 ganchos con su linea original. `Puntos` de Letra existe en pixeles y puntos (Nativo/Letras.cs:44).
Hallazgos:
- MENOR: Form1.cs:2672 (Medida) cachea el ancho de la barra de instrucciones por `alto` solo, y hbFont se crea una sola vez (:2699). Ambos usan Chica, que depende de ClientSize: si algun dia se mide antes de que la ventana tenga su tamano final (Height==0 -> no Chica) la barra se reserva con 9,5 pt y se dibuja con 10,5 pt, y el texto se saldria. No comprobado que pase (la ventana es de tamano fijo desde el arranque en la rocola); si se quiere blindar, meter Chica en la clave del cache.
- MENOR: RocolaOsSiguienteIzq llama TextoSiguiente() otra vez por cada llamada a CajaSiguienteForma (solo a 1024x768); si ese metodo arma un string nuevo, son bytes de mas por cuadro. Arreglo: reusar el `next` que ya calcula CajaSiguienteForma.
- MENOR: TituloAyuda (Pantalla1024.cs:~66) usa una Letra estatica compartida sin candado; si el globo se horneara desde dos hilos podrian pisarse. Hoy lo llama el hilo que hornea el globo (uno solo): sin problema comprobado.

## Fuera de mi parte
No revise fondo-programa ni fondo-sistema.
