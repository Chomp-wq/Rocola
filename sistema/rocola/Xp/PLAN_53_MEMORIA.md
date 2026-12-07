# La version 53: la rocola que se traba (memoria llena y buscador)

Peticion del dueno del 6-12-2026: «La rocola esta en la resolucion maximo en el preset ligero, y se traba mucho, en el buscador empezo a
trabarse demasiado, quiza se lleno la memoria o el cpu, busca mas optimizaciones». Despues: «Version 52, 1280X1024, se empezo a trabar
cuando le exigi mucho» y la bitacora del bar (sacada por el telefono el 5-12-2026 a las 23:01, sistema-51). Y: «Anota todo lo que se va a
hacer, ya no hay limite».

## Lo que dice la bitacora del bar

- La biblioteca: 117 934 canciones y 8 432 discos; el catalogo de 182 418 discos y 500 paginas por letra.
- El A4 solo deja 2 442 MB a Linux (la tarjeta se queda el resto). rocola-xp empieza en ~150 MB y en 2-3 horas de uso llega a
  ~1 980 MB de memoria de trabajo (privada 2 740), con solo 350-520 MB de objetos vivos de .NET; la maquina queda al 97 %
  (85 MB libres). Pasa cada noche desde el 22-11-2026 (versiones 4x): la 51 y la 52 lo agravan, no lo empezaron.
- Con la memoria al limite, la limpieza de memoria de .NET (GC) para TODO el programa: ~100 ms cada pocos minutos y de 470 a
  1 568 ms cuando se uso mucho (22:46-22:52 del 5-12): la pantalla parada de 0,5 a 1,8 s y 19 cortes del sonido.
- Una busqueda del motor nuevo llego a 685 ms (lo normal, 15 ms).
- La calidad puesta el 5-12 a las 23:01 era «Alta» (no «Ligera»: animacion=alto, los ahorros en 0, la aurora de 216 trozos) y los
  cuatro vidrios que desenfocan estaban encendidos a mano (con 2 nucleos van apagados de fabrica); nebulosas_fuerza=160.

- MIRADA OTRA VEZ el 7-12-2026 (el dueno mando el mismo zip: «te dira varios de los sintomas que debes revisar»; desempacado fuera del
  repositorio en /root/rocola-trabajo/v53/bitacora-0512/): de 22:46 a 22:52 hubo «Pantalla parada» de 2,7, 3,0, 3,6 y 4,4 s SIN
  limpieza de memoria de por medio (gc 0/0/0), con 85-89 MB libres y rocola-xp en 1 982 MB (el monton de .NET, 485-516 MB): son
  paradas de la MAQUINA SIN MEMORIA (el nucleo tirando y releyendo paginas de los programas), el mismo mal que dejo la rocola congelada
  todo el dia el 7-12 (punto C). Ya a 169 MB libres habia paradas de 1 s. Lo de C de rocola-xp (~1,4 GB fuera del monton) es lo
  primero que hay que bajar (A1). De los 649 renglones de rocola_os_bitacora.txt (solo de 21:03 a 23:01), 338 son «ficha de …» del
  repaso: se comen la bitacora (A8). La medida al entrar a la cola tardo de 5,6 a 19 s por cancion (aqui 1,6 s) con siete pedidas
  seguidas (22:45-22:49), justo cuando la parada de 1,5 s: el procesador y la memoria a tope. El trabajo de fondo nunca acaba
  (repaso_faltan=112 542 a 374 por hora, ~300 h; huecos repasando; agudos_mp3=1 y tono_parejo=1 puestos a mano). EL EQUIPO (dmesg):
  placa Gigabyte F2A68HM-H, 2 de 4 ranuras de memoria ocupadas, la memoria llega hasta 3 GB (2 469 MB para Linux, 512 MB para la
  tarjeta) y NADA por encima de 4 GB: o tiene 3 GB puestos, o tiene 4 GB y la placa no recoloca lo que tapa el hueco de 3-4 GB. Se le
  pregunta al dueno que memoria tiene puesta (mas memoria DDR3 es lo mas barato que quitaria el problema de raiz; lo decide el).

## Lo que se va a hacer (automatico: no cambia lo que se ve ni lo que se oye; cada cosa se demuestra igual)

### A. La memoria
1. LA MEMORIA DE C (malloc de glibc): con muchos hilos pidiendo mapas de bits de 1 a 5 MB (portadas, capas de 1280x1024), glibc
   abre hasta 16 «arenas» y deja huecos que no devuelve. Se pone en el lanzador `MALLOC_ARENA_MAX=2`,
   `MALLOC_MMAP_THRESHOLD_=262144` (lo de 256 KB o mas va y vuelve al sistema) y `MALLOC_TRIM_THRESHOLD_`, y la rocola llama a
   `malloc_trim(0)` cada pocos minutos de fondo. Se mide antes y despues con la sesion larga (memoria por /proc/PID/smaps).
2. LA LIMPIEZA DE MEMORIA DE .NET: el seguro «mientras alguien elige» (LowLatency, del 24-10-2026) no hace nada con el GC de
   servidor de la 49: pasa a SustainedLowLatency; y se prueba `GCConserveMemory` (compacta el LOH fragmentado) o un tope de monton.
   Se mide (no se vuelve al GC de estacion sin medir: la 49 lo cambio por los cortes del sonido).
3. LA ESTIMACION QUE APRENDE (la 51, encargo N): se recalcula entera cada 5 s mientras el repaso mide (en el bar, unas 300 horas):
   ~20 MB del LOH cada 5 s. Arreglos reutilizados y el percentil sin ordenar todo (mismo resultado bit a bit) y como mucho cada
   60 s o con un 1 % de medidas nuevas.
4. LA FAMA DEL BUSCADOR: un arreglo de 128 000 numeros nuevo en cada recalculo (en plena tecla): reutilizado.
5. LO APRENDIDO DE SPOTIFY (hasta 20 000 nombres): no se rehace con el buscador abierto o tecleando; al cerrarlo o con la rocola libre.
6. LAS PORTADAS DE SPOTIFY EN /run (que es memoria): el recorte cada 10 min y un tope menor con poca RAM.
7. LOS HILOS: con 2 nucleos, los de las portadas de la pared de 12 a 4 y los de Spotify de 6 a 3.
8. LA BITACORA DICE LA MEMORIA DE VERDAD: los renglones «Pantalla parada» y rocola-vivo.txt con lo comprometido y lo fragmentado de
   .NET (GC.GetGCMemoryInfo) y lo de C (mallinfo2), y la bitacora sin el renglon «canciones de Spotify no salen» en cada tecla
   (se comia la bitacora en 2 horas).
9. libmpg123: su mango con finalizador (por si una cancion cortada no lo suelta).

### B. El buscador y el cielo (lo que se hace de mas por tecla o por cuadro)
10. Las tarjetas: se guarda la imagen de cada una por su firma y solo se repintan y suben las que cambian (hoy, las 12 enteras dos o
    tres veces por tecla).
11. Las letras grandes (51): el ancho de cada palabra se mide una vez (hoy, Substring y medida por cada espacio).
12. La miniatura de cada portada se hace en el hilo de las portadas, no en el de la pantalla.
13. Las casillas «BUSCANDO EN SPOTIFY»: los objetos de Skia reutilizados y solo se sube el rectangulo de cada casilla.
14. El renglon «Resultados de «…» (escribiste …)» con su propia pieza: ya no rehace la pantalla quieta entera (5 MB) por tecla.
15. «Interpreta» (el diccionario de 226 000 nombres) fuera del hilo de la pantalla.
16. La mezcla con Spotify: los nombres normalizados se recuerdan durante la busqueda.
17. «Cargando de Spotify…»: el anillito como pieza propia, no la franja entera 8 veces por segundo.
18. Las tarjetas apagadas de Spotify (g881): la transparencia se calcula al cambiar la eleccion, no en cada cuadro.
19. La guirnalda de Navidad: la malla del pino se guarda; por cuadro solo se mueve el vaiven.
20. La memoria de letras de Skia de 2 MB a 8-16 MB (las letras grandes de la 51 la vaciaban).
21. Firmas por cuadro sin armar textos (g850).

### C. Que nunca se quede congelada (aviso del dueno del 7-12-2026)
«la versión 51 en la resolución máxima no era lo suficientemente optimizada para el A4, y todo el dia de hoy se estuvo congelado e
incluso sin apagarse al presionar el boton, estuvo fuera de servicio hoy». El sistema no tiene swap, zram ni nada contra la falta de
memoria: con la memoria acabada Linux se queda releyendo los programas sin matar a nadie, el lanzador no ve nada raro y el guion del
boton (/etc/acpi/PWRF/00000080) no acaba. Por eso, aunque A y B quiten la causa:
22. EL VIGILANTE DE LA MEMORIA: mira MemAvailable y la memoria de rocola-xp; con la memoria alta reabre la rocola en orden (SIGUSR1:
    conserva creditos, cola y lo que suena) con la rocola libre y entre canciones; al borde, ya.
23. EL LATIDO: si rocola-xp se cuelga sin caerse (el proceso vivo, la pantalla parada), el lanzador la reabre (kill -9 conserva el estado).
24. EL BOTON QUE SIEMPRE APAGA: kill -9 a los 20 s, sync con tope, poweroff y, si sigue prendido, poweroff -f.
25. EL NUCLEO PROTEGE LO IMPORTANTE: oom_score_adj (rocola-xp la primera; acpid, el lanzador, init protegidos) y, si se mide que ayuda,
    vm.min_free_kbytes. Lo que pida la compilacion completa (SysRq, watchdog, PSI) solo se propone.
26. LA BITACORA dice cada reapertura (hora, memoria, motivo).

## Lo que solo decide el dueno (cambia lo que se ve)
- Que «Ligera» tambien aligere lo de Rocola OS (nebulosas, nubes y clima, fiestas, la aurora G, la letra del cielo).
- Que Ctrl+F3 -> Equipo diga claro que calidad esta puesta.
- Que «Spotify no disponible» espere unos 10 s antes de apagar las tarjetas (con la red que va y viene, rehornea el buscador).
- Probar 1280x1024 a 60 Hz (16,7 ms por cuadro en vez de 13,3).
- Lo de ahora mismo, en el bar: apagar los cuatro vidrios que desenfocan (Ctrl+F3 -> Pantalla) y poner de verdad «Ligera».

## Como se trabaja
Como siempre: un medidor (la escena del bar fuera de pantalla, 2 nucleos, la 50 contra la 52 y una sesion larga), programadores en
ramas aparte, el orquestador revisa, junta y prueba (las 26 huellas del sonido, las 3 del cielo, `--prueba-unica`, las baterias del
buscador, catalogo, pared y sugerencias, NativeAOT) y se publica como la 53 cuando el dueno lo pida.
