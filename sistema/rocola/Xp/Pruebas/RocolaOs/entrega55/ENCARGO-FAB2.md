# Encargo FAB2 (la 55): ENCENDER DE FABRICA lo nuevo de las cuatro ramas de la otra cuenta (decision del dueno del 16-12-2026)

EL DUENO: «No me mandes capturas, deja todo habilitado, y si algo me molesta yo lo desactivo». Lee antes /root/rocola-trabajo/v55/COMUN-55.md,
las reglas de AGENTS.md y como se hizo lo mismo la vez pasada: /root/rocola-trabajo/v55/ENCARGO-FAB.md e INFORME-FAB.md.
Trabajas en TU worktree sobre la rama local junta42: `git checkout -b fab2 5087eb29`. Commits en espanol (git commit -q -m), SIN nombre de
modelo ni Co-Authored-By. NO subas nada ni lances nada en GitHub. NO toques /root/rocola-trabajo/v55/j42 ni mates procesos que no arrancaste
(corren baterias de pruebas y otro programador, ARR55, que toca RocolaOs.Telefono55Pagina.cs, RocolaOs.Dueno55Telefono.cs, el lanzador, el
init y RocolaOs.DiscoErrores*: no cambies esos archivos salvo lo minimo para la clave).

QUE SE ENCIENDE DE FABRICA (el segundo argumento de RocolaOsClave.SiNo, o lo equivalente):
  Pantalla55: F31 «Lo que acaba de sonar», F32 «Esa ya esta en la cola», F33 la portada del paquete.
  Dueno55: X5 respaldo_usb, X8 la semana, X9 revisar la biblioteca (con borrar a la papelera), X10 esconder.
  Nostalgia: F28 «Un dia como hoy», F29 atajos por decada, F30 el ano en la ficha.
  Telefono55: B29 algo_paso, F35 anuncio_bar, T1 telefono_seguro, T2 telefono_roles.
  Y F12 telefono_pedir (RocolaOs.TelefonoPedir.cs): el dueno decidio encenderla JUNTO CON T1; ahora T1 va encendida, asi que F12 tambien.
NO SE TOCA: F7 (letra_grande) sigue APAGADA (decision expresa del dueno); las tecnicas de sonido avanzadas (1, 3, 4, 5, 9, 10, 11, 13, 23, 25)
siguen APAGADAS; zram, gc_*, mesa_glthread y cpu_gobernador siguen como estan.
Sin marca de una vez: como FAB, rocola_os.txt solo guarda lo que alguien puso, asi que la rocola del bar no las trae en 0. Comprueba que eso es
verdad para estas claves (que ninguna se escribio en 0 en el archivo del bar por otro camino) y que encenderlas no trabaja de mas en el arranque
(los repasos de fondo a nice 19 y con ioprio IDLE; nada en el hilo de la pantalla).

LAS PRUEBAS QUE COMPARAN CON EL PROGRAMA DE ANTES O CON XP (las que ya ponen las 15 claves de FAB en 0, guia_atraccion=0, fondo_capa_fabrica=1
y pantalla_1024=0: busca con grep «pedidas_para_hora» o «guia_atraccion» en Pruebas/): anadeles estas 15 claves en 0 tambien; y las baterias
propias de las cuatro ramas (pantalla55, telefono55, dueno55, nostalgia, telefono/pedir.sh) que dan por hecho «apagado de fabrica»: ajustalas a
«encendido de fabrica» (la escena «apagado» pone las claves en 0 a mano) sin perder lo que comprueban. Las ordenes --prueba-pantalla55,
--prueba-telefono55, --prueba-dueno55, --prueba-nostalgia, --prueba-telefono-pedir que miran «de fabrica en 0»: ajustalas igual. Y
--prueba-unica (Ctrl+F3 cabe y cada mando pone y lee lo suyo).

COMPILA: cd sistema/rocola/Xp && nice dotnet build RocolaXp.csproj -c Release -o /root/rocola-trabajo/v55/fab2-bin (0 errores; los 10 avisos);
ganchos.py TODO BIEN. CORRE con ROCOLA_OS=1 (datos: copia de /root/rocola-trabajo/port/ventanas/datos0): --prueba-unica, --prueba-telefono,
--prueba-telefono-pedir, --prueba-telefono55, --prueba-dueno55, --prueba-nostalgia, --prueba-pantalla55, --prueba-memoria-cuadro, --prueba-teclas,
--prueba-guia; las huellas del sonido y del cielo (ver COMUN-55.md); y las baterias telefono55 (D0=/root/rocola-trabajo/port/ventanas/datos0
REF=/root/rocola-trabajo/v55/junta41-bin), dueno55, nostalgia (BASE=junta41-bin), pantalla55 (REF=junta41-bin DATOS0=datos0), y UNA de las
que comparan con el programa de antes con las claves nuevas: calma igual (REF=BASE=/root/rocola-trabajo/v55/junta38-bin). Con 2 nucleos
(taskset -c 0,1), mide el cuadro en el reposo con musica y en la atraccion con todo lo nuevo encendido contra junta41-bin (p50, p95, p99, max):
no debe empeorar.
Al terminar: /root/rocola-trabajo/v55/INFORME-FAB2.md (que cambiaste, archivo y linea, pruebas con numeros, lo medido) y respuesta final
corta con el ultimo commit y la ruta de tu worktree.
