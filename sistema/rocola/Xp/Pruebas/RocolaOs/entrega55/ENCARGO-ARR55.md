# Encargo ARR55 (la 55): arreglar lo que encontraron la revision REV55B y las capturas del telefono

Lee antes /root/rocola-trabajo/v55/COMUN-55.md y las reglas de AGENTS.md (Codigo/ solo con ganchos de una linea en GANCHOS.tsv;
lo nuevo en RocolaOs/RocolaOs.*.cs; guiones en BusyBox ash sin `stat`; nunca escribir en el NTFS de la musica marcado; nada de Rocola
OS toca rocola_config.txt antes de leerla). Trabajas en TU worktree (el que te da la herramienta) sobre la rama local junta42 (commit
5087eb29): git checkout -b arr55 5087eb29 si hace falta. Commits en espanol con git commit -q -m, SIN nombre de modelo ni Co-Authored-By.
NO subas nada ni lances nada en GitHub. Compila: cd sistema/rocola/Xp && nice dotnet build RocolaXp.csproj -c Release -o /root/rocola-trabajo/v55/arr55-bin
(0 errores, los 10 avisos de siempre); python3 Pruebas/RocolaOs/ganchos.py debe decir TODO BIEN.

LOS INFORMES: /root/rocola-trabajo/v55/REV55B-fondo.md y REV55B-pantalla.md (lee los dos enteros) y /root/rocola-trabajo/v55/CAP55/LEEME.md.

QUE ARREGLAR (lo minimo y seguro; si algo no te convence, dilo y no lo hagas):
A. EL ARRANQUE (sistema/board/rocola/initramfs/init, B21 ntfsck), los cuatro MEDIO del informe de fondo:
   1. el tope: recordar en datos.img (no en el NTFS) que la revision anterior se corto por tiempo y la siguiente vez darle el doble
      (con un tope total razonable, p. ej. 40 min), y si sigue sin acabar, dejar de intentar en cada arranque hasta que cambie algo;
   2. `timeout -k 10` (o lo que tenga el BusyBox del sistema: compruebalo en el codigo de BusyBox 1.37 o en su fragmento) y un tope total del bucle;
   3. si `-a` se corto (tope o lo que sea), NO montar el NTFS con force con escritura: seguir como «marcado» (lo contenido, como hoy con 4 u 8);
   4. el espejo del MFT distinto SIN marca: no correr `-a` si `-n` dio 0; recordar la huella para no repetir la revision grande cada arranque.
   Y el MENOR: que espejo_distinto compruebe la firma «NTFS» (o FILE) del sector. Pruebalo como hizo la otra cuenta (sistema/rocola/Pruebas/Disco/,
   el LEEME de ntfs-limpio y el INFORME de sistema/rocola/Pruebas/fondo-sistema): al menos con el BusyBox 1.37 compilado aqui
   (/root/rocola-trabajo/bb48/target o el de las pruebas del lanzador) los caminos nuevos del guion; QEMU si puedes.
B. LA PRESION DE MEMORIA (B23, vg_nivel del lanzador sistema/board/rocola/rootfs_overlay/usr/bin/rocola): la presion PSI sola sube como mucho a
   «critica» (nunca a «borde», que reabre aunque suene algo) y hace falta en DOS lecturas seguidas. Prueba: Pruebas/Lanzador caso presion
   (ROCOLA_TRABAJO=/root/rocola-trabajo/v55/bbt ROCOLA_PRUEBA_LIBS_TODAS=1 bash prueba.sh presion) debe seguir bien, ajustado a la regla nueva.
C. B22: CONFIG_WATCHDOG=y explicito en sistema/board/rocola/busybox.fragment (si ya va, nada).
D. B25 (errores del disco de la musica): los renglones de NTFS/ext4 que deja un apagon no cuentan como «errores del disco» para el aviso rojo
   «respalda tu musica»: solo errores de E/S o de ata del disco de la musica; y el resumen «al abrir» una vez por encendido, no por reapertura.
   --prueba-disco-errores debe seguir bien (pon casos nuevos).
E. EL TELEFONO (lo de las capturas, CAP55/LEEME.md):
   1. las vistas del dueno (La semana, Revisar la biblioteca y sus hojas, Cosas escondidas: RocolaOs.Dueno55Telefono.cs) se abren desde «Y mas»
      pero salen DEBAJO del Inicio (con la pestana Inicio marcada y el aviso y «Algo paso» arriba): que se vean como las demas vistas de «Y mas»
      (mira como lo hace la de Anuncios del bar de RocolaOs.Telefono55Pagina.cs, que si sale bien, y la funcion ve() de RocolaOs.TelefonoPagina.cs);
   2. en Anuncios del bar el interruptor encendido dice «Apagado» debajo mientras no se guarda: que diga lo que muestra el interruptor (o «sin guardar»);
   3. un telefono viejo con la llave segura encendida ve la tarjeta «Agregar telefono de encargado» y la rocola le contesta 409: que la tarjeta diga
      antes (en gris) que primero hay que enlazar este telefono otra vez;
   4. X9 «archivos danados»: en las capturas un MP3 roto no salio como danado. Mira por que (CAP55-w/prep.py arma los datos) y si es del programa, arreglalo.
   Prueba: --prueba-telefono55, --prueba-dueno55, --prueba-telefono, --prueba-unica, y las baterias Pruebas/RocolaOs/telefono55/prueba.sh
   (con D0=/root/rocola-trabajo/port/ventanas/datos0 REF=/root/rocola-trabajo/v55/junta41-bin) y dueno55/prueba.sh; con todo apagado la pagina
   sigue IGUAL byte a byte a la de la base (lo comprueban esas baterias). Y una captura con Playwright (390x844) de cada arreglo de E en
   /root/rocola-trabajo/v55/CAP55/arr/ (puedes reusar los guiones de /root/rocola-trabajo/v55/CAP55-w; usa puertos 18801-18810; datos inventados,
   nada del dueno: ningun nombre real).
F. LA GUIA (REV55B-pantalla MENOR 4): comprueba si a 1024x768 el ancho de la barra de instrucciones y hbFont (Form1.cs ~2672 y ~2699, ganchos
   g1690/g1691) se calculan antes de que la ventana tenga su tamano final; si si, arreglalo. Si no, dilo.

OJO: en la maquina corre a la vez una bateria de pruebas (/root/rocola-trabajo/v55/prueba-junta44.sh y luego otras): NO toques
/root/rocola-trabajo/v55/j42 ni mates procesos que no arrancaste. Al terminar escribe /root/rocola-trabajo/v55/INFORME-ARR55.md (que cambiaste,
archivo y linea, las pruebas con sus numeros, lo que no hiciste y por que) y la respuesta final un resumen corto con el ultimo commit.
