#!/bin/sh
# (dentro de la raiz de prueba: lo corre prueba.sh) los guiones del sistema con un rocola-xp falso y el BusyBox del sistema. Cada
# comprobacion dice «BIEN» o «MAL»; prueba.sh las cuenta. Los relojes del lanzador se acortan con sus variables de prueba (ROCOLA_ESPERAS,
# ROCOLA_SEGUIDA, ROCOLA_SOLA, ROCOLA_CONFIRMA, ROCOLA_IMPORTA_MAX); lo de verdad no cambia.
mount -t proc proc /proc
export ROCOLA_ASOUND=/asound ROCOLA_VT_ACTIVA=/run/vt PATH=/usr/bin:/bin
unset http_proxy https_proxy HTTP_PROXY HTTPS_PROXY ALL_PROXY all_proxy
API=http://127.0.0.1:$(cat /tmp/gh.puerto)
XPD=/rocola/datos/xp
limpia() {
	killall rocola rocola-sonido rocola-prueba 2>/dev/null; killall -KILL rocola-xp sleep con-terminal 2>/dev/null; sleep 1
	umount /rocola/disco 2>/dev/null
	rm -rf /run/* /tmp/falso.* /tmp/tty1 /tmp/sonido.txt /rocola/datos/* /rocola/datos/.[!.]* /rocola/disco /rocola/discos /root/rocola.txt \
		/root/rocola-prueba.txt /tmp/rocola-prueba-xp /etc/rocola-sistema-version
	echo tty1 > /run/vt
}
log() { sed 's/^/    /' /tmp/falso.log 2>/dev/null; }
bit() { sed 's/^[0-9: -]*/    bitacora: /' /rocola/datos/rocola_actualizaciones.txt 2>/dev/null; }
# cuantas lineas de ARCHIVO tienen TEXTO (0 si ninguna o no esta)
n() { c=$(grep -c -- "$1" "${2:-/tmp/falso.log}" 2>/dev/null); echo "${c:-0}"; }
si() { if [ "$@" ]; then echo si; else echo no; fi; }
ok() { if [ "$1" = "$2" ]; then echo "  BIEN: $3 [$1]"; else echo "  MAL: $3 [sale «$1», se esperaba «$2»]"; fi; }
# lanza [VAR=valor...]: el lanzador como lo abre S99rocola (su pantalla, tty1, va a /tmp/tty1)
lanza() { ( [ $# -gt 0 ] && export "$@"; exec setsid rocola </dev/null >/tmp/tty1 2>&1 ) & }
# la linea N de lo que apunto el rocola-xp falso, sin la hora
linea() { sed -n "$1p" /tmp/falso.log | sed 's/ \[[0-9]*\]//'; }
# los segundos (redondeados) desde que la rocola se cerro hasta que se volvio a abrir, uno por cada vez que se volvio a abrir
esperas() {
	grep -E 'rocola-xp: \[[0-9]+\] (arranca|sale con)' /tmp/falso.log | sed 's/^rocola-xp: \[\([0-9]*\)\] \([a-z]*\).*/\1 \2/' \
		| awk '$2 == "sale" {s = $1} $2 == "arranca" {if (n++) printf "%s%d", (n > 2 ? " " : ""), ($1 - s + 500) / 1000}'
}
# el estado de los procesos del lanzador (T = parado, S = esperando); sin los que acaban mientras se miran (sus $(...) tambien se llaman rocola)
estado_lanzador() { for p in $(pidof rocola); do awk '{print $3}' "/proc/$p/stat" 2>/dev/null; done | sort -u | tr '\n' ' '; }
# «parado» si alguno de sus procesos esta parado (T); si no, «sigue» (esperando o, un instante, corriendo)
parado() { case "$(estado_lanzador)" in *T*) echo parado ;; *) echo sigue ;; esac; }
datos_xp() { mkdir -p /rocola/disco/Rocola/Release; printf 'teclas\r\n' > /rocola/disco/Rocola/Release/rocola_teclas.txt; echo /rocola/disco/Rocola/Release > /run/rocola-datos-xp; }
# «si» si el proceso PID tiene SIGHUP ignorada (/proc/PID/status, SigIgn: el bit 0 es SIGHUP)
sighup_ignorada() { m=$(awk '/^SigIgn:/ {print $2}' "/proc/$1/status" 2>/dev/null); case "$m" in *[13579bdfBDF]) echo si ;; *) echo no ;; esac; }
# el lanzador como en la rocola: en una sesion nueva con una terminal (aqui una pseudoterminal; alli tty1) como terminal de control
lanza_con_terminal() {
	mountpoint -q /dev/pts || { mkdir -p /dev/pts; mount -t devpts -o newinstance,ptmxmode=0666 devpts /dev/pts && ln -sf pts/ptmx /dev/ptmx; }
	( exec con-terminal rocola ) &
}

# (2-12-2026, paquete L) los milisegundos desde que prendio el equipo, como los de falso.c (CLOCK_MONOTONIC: «[ms]» de cada linea)
ahora_ms() { read -r up _ < /proc/uptime; echo "${up%.*}${up#*.}0"; }
# espera hasta que la condicion (un texto para eval) se cumpla, de 0,2 s en 0,2 s, hasta N vueltas (100 de fabrica = 20 s)
hasta() { i=0; while ! eval "$1" && [ $i -lt ${2:-100} ]; do sleep 0.2; i=$((i + 1)); done; }
# espera a que pasen N segundos DE /proc/uptime (el reloj que usa el lanzador: «sleep N» y el uptime no siempre van a la par en la raiz de prueba)
pasan() { read -r a _ < /proc/uptime; a=${a%.*}; while read -r b _ < /proc/uptime && [ $(( ${b%.*} - a )) -lt "$1" ]; do sleep 0.2; done; }
# los ROCOLA_OS con que se fueron abriendo las rocolas falsas, en una linea («1» con Rocola OS, «-» sin ella)
oses() { sed 's/^$/-/' /tmp/falso.os 2>/dev/null | tr '\n' ' ' | sed 's/ $//'; }
# S99rocola «start» DE VERDAD, sin las dos lineas que escriben los sysctl de la maquina (/proc/sys/vm es de todo el equipo, no de la raiz de
# prueba) ni acpid; con /dev/tty1 como archivo para que la rocola falsa se abra. Las variables que lleguen se las ve S99rocola.
s99_arranca() {
	sed '/proc\/sys\/vm/d; /^\t\tacpid/d' /etc/init.d/S99rocola > /tmp/s99-start.sh
	touch /dev/tty1; touch /rocola/datos/prueba_hecha
	( [ $# -gt 0 ] && export "$@"; sh /tmp/s99-start.sh start >/tmp/s99.out 2>&1 )
}
# un rocola-discos de mentira: apunta cada llamada y deja /run/rocola-musica segun /tmp/falso.discos («siempre»; «segunda»: desde la 2.a
# llamada; «nunca»)
discos_falso() {
	cat > /usr/bin/rocola-discos <<'FIN'
#!/bin/sh
read -r up _ < /proc/uptime
n=$(cat /tmp/falso.discos.n 2>/dev/null || echo 0); n=$((n + 1)); echo $n > /tmp/falso.discos.n
echo "rocola-discos: [${up%.*}${up#*.}0] llamada $n" >> /tmp/falso.log
: > /run/rocola-musica
case "$(cat /tmp/falso.discos 2>/dev/null)" in
	siempre) echo /rocola/disco/musica > /run/rocola-musica ;;
	segunda) [ $n -ge 2 ] && echo /rocola/disco/musica > /run/rocola-musica ;;
esac
exit 0
FIN
	chmod 755 /usr/bin/rocola-discos
}
limpia
case "$1" in
arranque)   # siempre rocola-xp: el importador primero (el contrato), sus datos, la musica, las letras de XP; rocola_programa.txt se ignora
	mkdir -p /rocola/disco/WINDOWS/Fonts /rocola/disco/Rocola/musica "/rocola/discos/sdb1/Mi musica"; datos_xp
	printf '/rocola/disco/Rocola/musica\n/rocola/discos/sdb1/Mi musica\n/no/esta\n' > /run/rocola-musica
	echo "programa=consola" > /rocola/datos/rocola_programa.txt
	lanza ROCOLA_SOLA=2; sleep 3; log
	ok "$(linea 1)" "rocola-xp: importa args=[--importa-xp /run/rocola-datos-xp] DATOS=$XPD IA=-" "primero el importador, con el contrato"
	ok "$(linea 2)" "rocola-xp: importa sale con 0" "el importador acaba antes de abrir la rocola"
	ok "$(linea 3)" "rocola-xp: arranca args=[] DATOS=$XPD LETRAS=/rocola/disco/WINDOWS/Fonts ALSA=plughw:1,0 PANTALLA=- IA=-" "despues la rocola, con su entorno (2-12-2026: la tarjeta USB primero, desde el 28-11-2026)"
	ok "$(tr -d '\r' < $XPD/rocola_config.txt | tr '\n' '|')" "dir=/rocola/disco/Rocola/musica|dir=/rocola/discos/sdb1/Mi musica|" "las carpetas de /run/rocola-musica como dir= (sin la que no esta)"
	ok "$(cat /rocola/datos/rocola_programa.txt)" "programa=consola" "rocola_programa.txt no se borra"
	ok "$(n 'ya no se usa' /rocola/datos/rocola.txt)" 1 "y rocola.txt dice que ya no se usa"
	ok "$(si -e /rocola/disco/Rocola/Release/rocola_os_escribe.tmp -o -e /rocola/disco/Rocola/Release/rocola_de_xp.txt)" no "en la carpeta de XP no se escribe nada"
	echo "  -- se cierra con 0 a los 3 s (Alt+F4; con ROCOLA_SOLA=2 no es una caida): otra vez en 2 s, con el importador antes"
	echo 0 > /tmp/falso.cierra; sleep 4; log | tail -3
	ok "$(n 'importa args')/$(n 'arranca')" "2/2" "el importador antes de cada arranque"
	ok "$(esperas)" 2 "segundos hasta volver a abrirla"
	ok "$(tr -d '\r' < $XPD/rocola_config.txt | grep -c '^dir=')" 2 "los dir= no se repiten"
	ok "$(n 'se cayo\|se cerro sola' /rocola/datos/rocola_actualizaciones.txt)" 0 "cerrarla no es una caida" ;;
ia)   # el material de la IA: /rocola/disco/rocola-os/ia-xp solo con el disco de la rocola montado con escritura
	mkdir -p /rocola/disco; mount -t tmpfs tmpfs /rocola/disco; mkdir -p /rocola/disco/rocola-os; datos_xp
	lanza; sleep 3; log
	ok "$(linea 1 | sed 's/.* IA=//')" /rocola/disco/rocola-os/ia-xp "con escritura: al importador"
	ok "$(linea 3 | sed 's/.* IA=//')" /rocola/disco/rocola-os/ia-xp "y a la rocola"
	ok "$(si -d /rocola/disco/rocola-os/ia-xp)" si "la carpeta se crea"
	killall rocola; killall -KILL rocola-xp; sleep 1; rm -f /tmp/falso.log; mount -o remount,ro /rocola/disco
	lanza; sleep 2; ok "$(grep arranca /tmp/falso.log | sed 's/.* IA=//')" - "en solo lectura: sin la variable"
	killall rocola; killall -KILL rocola-xp; sleep 1; rm -f /tmp/falso.log; umount /rocola/disco; mkdir -p /rocola/disco
	lanza; sleep 2; ok "$(grep arranca /tmp/falso.log | sed 's/.* IA=//')" - "sin el disco de la rocola (la memoria USB): sin la variable" ;;
importa)   # el importador: sin la carpeta de XP no se llama; si falla o tarda demasiado, se apunta y la rocola se abre igual
	lanza; sleep 2; ok "$(n 'importa args')/$(n arranca)" "0/1" "sin /run/rocola-datos-xp no se llama"
	limpia; datos_xp; echo "3 0" > /tmp/falso.importa
	lanza ROCOLA_SOLA=1; sleep 2; echo 0 > /tmp/falso.cierra; sleep 4; log
	ok "$(n 'importa args')/$(n arranca)" "2/2" "sale con 3: la rocola se abre igual, y se vuelve a intentar al reabrirla"
	ok "$(n 'codigo 3' /rocola/datos/rocola_actualizaciones.txt)" 1 "en la bitacora una vez"
	ok "$(n 'salio con 3' /rocola/datos/rocola.txt)" 2 "en rocola.txt cada vez"
	limpia; datos_xp; echo "0 30" > /tmp/falso.importa
	lanza ROCOLA_IMPORTA_MAX=4 ROCOLA_SOLA=1; sleep 7; log; bit
	ok "$(n 'importa sale')/$(n arranca)" "0/1" "tarda mas que el tope (aqui 4 s): se corta y la rocola se abre"
	ok "$(n 'no acabo en 4 s' /rocola/datos/rocola_actualizaciones.txt)" 1 "queda en la bitacora"
	ok "$(n 'trayendo lo aprendido' /tmp/tty1)" 1 "el aviso en la pantalla (paso de 3 s)"
	ok "$(tail -c 7 /tmp/tty1 | od -An -c | tr -s ' ' | sed 's/^ //')" '033 [ 2 J 033 [ H' "y se borra al acabar"
	echo 0 > /tmp/falso.cierra; sleep 4
	ok "$(n 'importa args')/$(n arranca)" "1/2" "en este encendido ya no se vuelve a intentar"
	limpia; datos_xp; lanza; sleep 2; ok "$(n 'trayendo' /tmp/tty1)" 0 "si acaba en menos de 3 s no se ve nada en la pantalla" ;;
caidas)   # se cae al arrancar una y otra vez: cada vez espera mas (aqui 1, 2, 3 y 4 s; en la rocola 2, 10, 30 s y 2 min)
	echo "134 0" > /tmp/falso.sale
	lanza ROCOLA_ESPERAS="1 2 3 4" ROCOLA_SEGUIDA=5 ROCOLA_SOLA=2; sleep 16
	ok "$(esperas)" "1 2 3 4 4" "segundos entre un arranque y el siguiente"
	bit | head -6
	ok "$(n 'se cayo (codigo 134) a los 0 s: se vuelve a abrir en 1 s' /rocola/datos/rocola_actualizaciones.txt)" 1 "la primera, en la bitacora"
	ok "$(n '5 veces seguidas: se vuelve a abrir en 4 s' /rocola/datos/rocola_actualizaciones.txt)" 1 "la quinta seguida, tambien"
	echo "  -- aguanta mas de 5 s (ROCOLA_SEGUIDA) y se cae: vuelve a la primera espera"
	echo "0 600" > /tmp/falso.sale; sleep 10; echo 134 > /tmp/falso.cierra; sleep 3
	ok "$(esperas | awk '{print $NF}')" 1 "segundos hasta volver a abrirla"
	ok "$(tail -1 /rocola/datos/rocola_actualizaciones.txt | sed -n 's/.*se cayo (codigo 134) a los \([0-9]*\) s: se vuelve a abrir en \([0-9]*\) s$/\1 \2/p' | awk '{print ($1 >= 5) "/" $2}')" "1/1" "en la bitacora (a los 5 s o mas: no es seguida)"
	echo "  -- se cierra sola (con 0) al arrancar: tambien cuenta"
	echo "0 0" > /tmp/falso.sale; echo 0 > /tmp/falso.cierra; sleep 6; bit | tail -3
	ok "$(n 'se cerro sola a los 0 s: se vuelve a abrir en 1 s' /rocola/datos/rocola_actualizaciones.txt)" 1 "la primera, en la bitacora"
	ok "$(n 'se cerro sola a los 0 s, 2 veces seguidas: se vuelve a abrir en 2 s' /rocola/datos/rocola_actualizaciones.txt)" 1 "y la segunda cuenta como seguida" ;;
confirma)   # un sistema nuevo solo se confirma si rocola-xp aguanta en pie ROCOLA_CONFIRMA s seguidos (en la rocola, 120)
	echo "134 2" > /tmp/falso.sale
	lanza ROCOLA_CONFIRMA=6 ROCOLA_ESPERAS="1 1 1 1"; sleep 20
	ok "$(si -f /run/rocola-confirmado)/$(si $(n arranca) -ge 5)" "no/si" "se cae cada 2 s (5 veces o mas en 20 s): no se confirma"
	limpia; datos_xp; echo "0 10" > /tmp/falso.importa; echo "134 1" > /tmp/falso.sale
	lanza ROCOLA_CONFIRMA=6 ROCOLA_ESPERAS="1 1 1 1"; sleep 16
	ok "$(si -f /run/rocola-confirmado)/$(n 'importa sale')" "no/1" "el importador (10 s) no cuenta, y despues la rocola se cae: no se confirma"
	limpia; lanza ROCOLA_CONFIRMA=6; sleep 4
	ok "$(si -f /run/rocola-confirmado)" no "a los 4 s, todavia no"
	sleep 8; ok "$(si -f /run/rocola-confirmado)" si "aguanta 6 s seguidos: se confirma (a lo mas 5 s despues)" ;;
consola)   # Ctrl+Alt+F2: se cierra con SIGUSR1 (conserva el estado), no se abre en la consola y vuelve con Ctrl+Alt+F1
	datos_xp; lanza; sleep 3
	echo tty2 > /run/vt; sleep 6; log
	ok "$(pidof rocola-xp | wc -w)/$(n SIGUSR1)/$(n SIGTERM)/$(n arranca)" "0/1/0/1" "en la consola: cerrada con SIGUSR1, nunca SIGTERM, y no se vuelve a abrir"
	echo tty1 > /run/vt; sleep 4; log | tail -3; bit
	ok "$(n arranca)/$(n 'importa args')" "2/2" "al volver a la 1 se abre otra vez, con el importador antes"
	ok "$(n 'consola de mantenimiento' /rocola/datos/rocola_actualizaciones.txt)/$(n 'se cayo' /rocola/datos/rocola_actualizaciones.txt)" "1/0" "apuntado, y no es una caida"
	echo "  -- a la consola mientras se trae lo de XP (6 s): el importador sigue; la rocola no se abre hasta volver"
	limpia; datos_xp; echo "0 6" > /tmp/falso.importa
	lanza; sleep 2; echo tty2 > /run/vt; sleep 7
	ok "$(n 'importa sale con 0')/$(n arranca)" "1/0" "el importador acabo y la rocola no se abrio en la consola"
	rm -f /tmp/falso.importa; echo tty1 > /run/vt; sleep 4
	ok "$(n arranca)" 1 "al volver, se abre" ;;
reinicia)   # «reiniciar el programa ya» (buzon): SIGUSR1, ordenado (sale con 0) o cortado al arrancar (138); uno que no se cierra, a los 20 s
	for modo in ordenado muere; do
		limpia; echo $modo > /tmp/falso.usr1
		lanza; sleep 3
		for i in 1 2; do touch /run/rocola-reinicia-programa-ya; sleep 9; done
		ok "$(pidof rocola-xp | wc -w)/$(n arranca)/$(n SIGTERM)" "1/3/0" "$modo: dos reinicios, abierta otra vez, nunca SIGTERM"
		ok "$(n 'reiniciarse (pedido desde casa)' /rocola/datos/rocola_actualizaciones.txt)/$(n 'se cayo' /rocola/datos/rocola_actualizaciones.txt)" "2/0" "$modo: apuntados y no son caidas"
		ok "$(si -f /run/rocola-reinicia-programa-ya)/$(si -f /run/rocola-xp-reinicio)" "no/no" "$modo: los avisos se quitan"
	done
	ok "$(n 'SIGUSR1 (cierre ordenado')" 0 "muere: sin cierre ordenado (138, como un apagon)"
	limpia; echo sordo > /tmp/falso.usr1; lanza; sleep 3; touch /run/rocola-reinicia-programa-ya; sleep 27; bit
	ok "$(n 'no se cerro en 20 s: se corto' /rocola/datos/rocola_actualizaciones.txt)/$(n arranca)" "1/2" "sordo: se corta a los 20 s, se apunta y se abre otra" ;;
boton)   # el boton de encendido: el lanzador y la rocola (SIGTERM: el apagado, que borra el estado) y se apaga
	lanza; sleep 3; sh /etc/acpi/PWRF/00000080; sleep 1; log
	ok "$(pidof rocola rocola-xp | wc -w)/$(n SIGTERM)/$(n SIGUSR1)/$(n 'poweroff:')" "0/1/0/1" "ni lanzador ni rocola, con SIGTERM, y se apaga" ;;
colgar)   # (revision) el lanzador con su terminal de control, como lo abre S99rocola en tty1: al matarlo (boton, S99rocola, las «ya» del
	# buzon), el nucleo manda SIGHUP al grupo de primer plano, el de rocola-xp; si no la ignora, muere en seco antes de su SIGTERM/SIGUSR1
	lanza_con_terminal; sleep 3; log
	ok "$(sighup_ignorada "$(pidof rocola-xp)")" si "rocola-xp lleva SIGHUP ignorada (la hereda del lanzador)"
	sh /etc/acpi/PWRF/00000080; sleep 1; log | tail -2
	ok "$(n SIGTERM)/$(n 'poweroff:')/$(pidof rocola rocola-xp | wc -w)" "1/1/0" "el boton: rocola-xp recibe su SIGTERM (borra el estado) y no muere antes por SIGHUP"
	limpia; mkdir -p /rocola/disco/rocola-os; touch /rocola/disco/rocola-os/probando; echo 7 > /etc/rocola-sistema-version
	sed -n '/^\t\tif \[ -f \/rocola\/disco\/rocola-os\/probando \]; then$/,/^\t\tfi$/p' /etc/init.d/S99rocola | sed 's/-lt 90/-lt 2/; s/sleep 10/sleep 1/' > /tmp/s99.sh
	lanza_con_terminal; sleep 3; sh /tmp/s99.sh; sleep 4; log | tail -2
	ok "$(n SIGUSR1)/$(n 'reboot:')/$(pidof rocola rocola-xp | wc -w)" "1/1/0" "S99rocola sin confirmar: rocola-xp se cierra en orden con su SIGUSR1 (conserva el estado) y no muere antes por SIGHUP"
	limpia; printf 'llave-de-prueba\nprueba/buzon\n' > /rocola/datos/rocola_buzon.txt; rm -rf /gh/repo
	echo '[{"id":"20","orden":"apagar","arg":"ya"}]' > /gh/ordenes.json
	lanza_con_terminal; sleep 3; env ROCOLA_API=$API ROCOLA_RUN=/run ROCOLA_DATOS=/rocola/datos ROCOLA_DISCO=/rocola/disco rocola-buzon una; sleep 1; log | tail -2
	ok "$(n SIGTERM)/$(n 'poweroff:')/$(pidof rocola rocola-xp | wc -w)" "1/1/0" "«apagar ya» del buzon: rocola-xp recibe su SIGTERM (borra el estado) y no muere antes por SIGHUP" ;;
sinprograma)   # un sistema sin rocola-xp: el aviso en la pantalla y en la bitacora, sin dar vueltas
	mv /usr/lib/rocola-xp/rocola-xp /usr/lib/rocola-xp/x
	lanza; sleep 4; sed 's/^/    tty1: /' /tmp/tty1; bit
	ok "$(pidof rocola | wc -w)/$(n 'NO TRAE EL PROGRAMA' /rocola/datos/rocola_actualizaciones.txt)" "0/1" "el lanzador se va (sin bucle) y lo apunta una vez"
	ok "$(n 'este sistema no trae el programa' /tmp/tty1)/$(n 'version anterior del sistema' /tmp/tty1)" "1/1" "el aviso en la pantalla"
	limpia; mkdir -p /rocola/disco/rocola-os; touch /rocola/disco/rocola-os/probando; lanza; sleep 3
	ok "$(n 'vuelve solo al anterior' /tmp/tty1)" 1 "un sistema nuevo en prueba: vuelve solo al anterior"
	mv /usr/lib/rocola-xp/x /usr/lib/rocola-xp/rocola-xp ;;
sonido)   # rocola-sonido: para el lanzador mientras suena; si la rocola estaba abierta, SIGUSR1 y la vuelve a abrir; «usar N»
	lanza; sleep 3; echo tty2 > /run/vt; sleep 3
	rocola-sonido > /tmp/sonido.txt 2>&1 & s=$!; sleep 3
	ok "$(estado_lanzador)" "T " "desde la consola: el lanzador parado mientras suena"
	wait $s; sleep 1
	ok "$(parado)" sigue "y sigue al acabar"
	ok "$(n 'speaker-test: -D plughw:0,0')/$(n 'speaker-test: -D plughw:1,0')/$(n SIGUSR1)" "1/1/1" "las dos salidas; la rocola solo se cerro al ir a la consola"
	echo tty1 > /run/vt; sleep 4; ok "$(n arranca)" 2 "al volver, se abre"
	limpia; lanza; sleep 3; rocola-sonido > /tmp/sonido.txt 2>&1; sleep 4; log; bit
	ok "$(n SIGUSR1)/$(n SIGTERM)/$(n arranca)" "1/0/2" "con la rocola abierta: SIGUSR1 y se abre al acabar"
	ok "$(n 'reiniciarse (la prueba de sonido (rocola-sonido))' /rocola/datos/rocola_actualizaciones.txt)/$(n 'se cayo' /rocola/datos/rocola_actualizaciones.txt)" "1/0" "apuntado, no es una caida"
	limpia; lanza; sleep 3; rocola-sonido usar 2 > /dev/null; sleep 4
	ok "$(cat /rocola/datos/rocola_tarjeta.txt)/$(grep arranca /tmp/falso.log | tail -1 | sed 's/.*ALSA=\([^ ]*\).*/\1/')" "plughw:CARD=Device,DEV=0/plughw:1,0" "usar 2: se abre otra vez con esa salida (guardada por su nombre desde el 28-11-2026)"
	rocola-sonido auto > /dev/null; sleep 4
	ok "$(si -f /rocola/datos/rocola_tarjeta.txt)/$(grep arranca /tmp/falso.log | tail -1 | sed 's/.*ALSA=\([^ ]*\).*/\1/')" "no/plughw:1,0" "auto: otra vez la automatica (la USB primero)"
	ok "$(n 'se cayo' /rocola/datos/rocola_actualizaciones.txt)" 0 "ninguna caida"
	limpia; lanza; sleep 3; echo tty2 > /run/vt; sleep 3
	# (SIGTERM solo al guion: el trap corre cuando acaba lo que esta haciendo, hasta 4 s; con Ctrl+C en la consola, al momento)
	rocola-sonido > /dev/null 2>&1 & s=$!; sleep 2; kill -TERM $s; sleep 6
	ok "$(parado)" sigue "cortada a medias: el lanzador sigue" ;;
prueba)   # rocola-prueba: la cancion de prueba con mpg123 y la pantalla con rocola-xp 20 s (SIGUSR1, datos de prueba que se borran)
	mkdir -p /rocola/disco/WINDOWS/Fonts
	setsid rocola-prueba </dev/null >/tmp/tty1 2>&1 & sleep 29; log
	ok "$(n 'mpg123: -q -o alsa -a plughw:1,0 /usr/share/rocola/prueba.mp3')/$(n 'Rocola: toco la cancion de prueba' /root/rocola-prueba.txt)" "1/1" "la cancion de prueba"
	ok "$(grep arranca /tmp/falso.log | sed 's/.*arranca //')" "args=[] DATOS=/tmp/rocola-prueba-xp LETRAS=/rocola/disco/WINDOWS/Fonts ALSA=plughw:1,0 PANTALLA=- IA=-" "rocola-xp con datos de prueba"
	ok "$(n SIGUSR1)/$(n SIGTERM)" "1/0" "a los 20 s, SIGUSR1 (nunca SIGTERM)"
	ok "$(n 'Pantalla de la rocola: se dibujo 20 s (y se cerro bien)' /root/rocola-prueba.txt)" 1 "lo que apunta"
	ok "$(si -e /tmp/rocola-prueba-xp)/$(si -e $XPD)/$(si -f /rocola/datos/prueba_hecha)" "no/no/si" "los datos de prueba se borran y los de verdad no se tocan"
	ok "$(n 'kmscube: -c 900')" 1 "el cubo"
	killall rocola-prueba sleep 2>/dev/null ;;
s99)   # S99rocola, un sistema nuevo en prueba (con 2 vueltas de 1 s en lugar de 90 de 10 s): sin confirmar, SIGUSR1 y a reiniciar
	sed -n '/^\t\tif \[ -f \/rocola\/disco\/rocola-os\/probando \]; then$/,/^\t\tfi$/p' /etc/init.d/S99rocola | sed 's/-lt 90/-lt 2/; s/sleep 10/sleep 1/' > /tmp/s99.sh
	echo "  (trozo de S99rocola: $(wc -l < /tmp/s99.sh) lineas)"
	mkdir -p /rocola/disco/rocola-os; touch /rocola/disco/rocola-os/probando; echo 7 > /etc/rocola-sistema-version
	lanza; sleep 3; sh /tmp/s99.sh; sleep 6; log
	ok "$(n SIGUSR1)/$(n SIGTERM)/$(n 'reboot:')/$(pidof rocola rocola-xp | wc -w)" "1/0/1/0" "sin confirmar: la rocola con SIGUSR1 (conserva el estado), sin lanzador, y a reiniciar"
	ok "$(n 'el sistema 7 no llego a confirmarse' /rocola/disco/rocola-os/sistema.txt)" 1 "apuntado en sistema.txt"
	limpia; mkdir -p /rocola/disco/rocola-os; touch /rocola/disco/rocola-os/probando /run/rocola-confirmado; echo 7 > /etc/rocola-sistema-version
	sh /tmp/s99.sh; sleep 2
	ok "$(si -f /rocola/disco/rocola-os/probando)/$(n 'el sistema 7 quedo bien' /rocola/disco/rocola-os/sistema.txt)/$(n 'reboot:')" "no/1/0" "confirmado: queda bien" ;;
buzon)   # rocola-buzon con un GitHub de mentira: lo «cuando este libre» espera (desde el 2-12-2026); los archivos de rocola-xp; el estado; las «ya»
	B="ROCOLA_API=$API ROCOLA_RUN=/run ROCOLA_DATOS=/rocola/datos ROCOLA_DISCO=/rocola/disco"
	rm -rf /gh/repo /gh/api.log
	printf 'llave-de-prueba\nprueba/buzon\n' > /rocola/datos/rocola_buzon.txt; echo secreto > /rocola/datos/rocola_github.txt
	mkdir -p $XPD; printf 'error de xp 1\r\nerror de xp 2\r\n' > $XPD/rocola_error.txt; echo secreto > $XPD/rocola_github.txt
	echo "error viejo de rocola-consola" > /rocola/datos/rocola_error.txt; echo "lo que dijo la rocola" > /rocola/datos/rocola.txt
	cat > /gh/ordenes.json <<'EOF'
[{"id":"1","orden":"reiniciar_programa"},{"id":"2","orden":"apagar"},{"id":"3","orden":"reiniciar_equipo"},{"id":"4","orden":"diagnostico"},
 {"id":"5","orden":"archivo","arg":"rocola_error.txt"},{"id":"6","orden":"archivo","arg":"rocola.txt"},{"id":"7","orden":"archivo","arg":"rocola_github.txt"},
 {"id":"8","orden":"registros"},{"id":"9","orden":"cancelar"}]
EOF
	lanza; sleep 3; env $B rocola-buzon una
	r() { jq -r --arg i "$1" '.[] | select(.id == $i) | .respuesta' /gh/repo/rocola/respuestas.json; }
	for i in 1 2 3 4 5 6 7 8 9; do echo "    respuesta $i: $(r $i)"; done
	# (2-12-2026, paquete V) lo «cuando este libre» y el diagnostico ya se aceptan: esperan a que la rocola diga libre=1 (hasta 6 h); como esta
	# rocola de prueba no escribe /run/rocola-vivo.txt, se quedan esperando y no dejan nada en /run (lo de punta a punta: Xp/Pruebas/RocolaOs/vida)
	ok "$(r 1 | grep -c 'esperando a que la rocola este libre')/$(r 2 | grep -c 'esperando a que la rocola este libre')/$(r 3 | grep -c 'esperando a que la rocola este libre')/$(r 4 | grep -c 'esperando a que la rocola este libre')" "1/1/1/1" "lo «cuando este libre» y el diagnostico: esperan a que la rocola este libre y lo dicen"
	ok "$(ls /run | grep -c 'rocola-reinicia-programa\|rocola-apaga-equipo\|rocola-reinicia-equipo\|rocola-pide-diagnostico')" 0 "y no se deja nada pendiente"
	ok "$(tr -d '\r' < /gh/repo/rocola/archivos/rocola_error.txt | tail -1)/$(head -1 /gh/repo/rocola/archivos/rocola.txt)" "error de xp 2/lo que dijo la rocola" "archivo: el de rocola-xp primero; si no, el de /rocola/datos"
	ok "$(r 7 | grep -c 'no se puede pedir')/$(si -e /gh/repo/rocola/archivos/rocola_github.txt)" "1/no" "las llaves no (tampoco la de la carpeta de rocola-xp)"
	ok "$(jq -r 'keys | map(select(. == "xp_rocola_error.txt" or . == "rocola_error.txt" or . == "rocola.txt")) | join(",")' /gh/repo/rocola/registros.json)" "rocola.txt,rocola_error.txt,xp_rocola_error.txt" "registros: tambien los de rocola-xp (xp_...)"
	ok "$(jq -r '.versiones | [.programa, .programa_linea, .programa_cual, .programa_nueva, .programa_malas] | join("|")' /gh/repo/rocola/estado.json)" "0|rocola-xp programa 0 (local) compilado 1700000000|rocola-xp||" "el estado: la version de rocola-xp"
	ok "$(jq -r '.rocola.corriendo + "|" + (.errores.ultimos | split("\n") | last) + "|" + (.errores.total_lineas | tostring)' /gh/repo/rocola/estado.json)" "si|error de xp 2|2" "el estado: rocola-xp corre y sus errores"
	echo "  -- «reiniciar_programa ya»: el lanzador la cierra con SIGUSR1 y la vuelve a abrir"
	echo '[{"id":"10","orden":"reiniciar_programa","arg":"ya"}]' > /gh/ordenes.json; env $B rocola-buzon una; sleep 8
	ok "$(n SIGUSR1)/$(n SIGTERM)/$(n arranca)" "1/0/2" "cerrada con SIGUSR1 y abierta otra vez"
	echo "  -- «reiniciar_equipo ya»: primero el lanzador, la rocola con SIGUSR1, y a reiniciar"
	echo '[{"id":"11","orden":"reiniciar_equipo","arg":"ya"}]' > /gh/ordenes.json; env $B rocola-buzon una; sleep 1
	ok "$(n SIGUSR1)/$(n SIGTERM)/$(n 'reboot:')/$(pidof rocola rocola-xp | wc -w)" "2/0/1/0" "conserva el estado y reinicia"
	echo "  -- «apagar ya»: la rocola con SIGTERM (como el boton) y se apaga"
	limpia; printf 'llave-de-prueba\nprueba/buzon\n' > /rocola/datos/rocola_buzon.txt; lanza; sleep 3
	echo '[{"id":"12","orden":"apagar","arg":"ya"}]' > /gh/ordenes.json; env $B rocola-buzon una; sleep 1
	ok "$(n SIGUSR1)/$(n SIGTERM)/$(n 'poweroff:')/$(pidof rocola rocola-xp | wc -w)" "0/1/1/0" "borra el estado y se apaga"
	echo "  -- «reiniciar_equipo ya» con la rocola cerrada (en la consola): el lanzador se para igual (que no la abra mientras se apaga)"
	limpia; printf 'llave-de-prueba\nprueba/buzon\n' > /rocola/datos/rocola_buzon.txt; lanza; sleep 3; echo tty2 > /run/vt; sleep 4
	echo '[{"id":"13","orden":"reiniciar_equipo","arg":"ya"}]' > /gh/ordenes.json; env $B rocola-buzon una; sleep 1
	ok "$(n 'reboot:')/$(pidof rocola rocola-xp | wc -w)/$(n arranca)" "1/0/1" "sin lanzador y sin volver a abrirla" ;;
actualiza)   # rocola-actualiza: el canal del programa apagado (nada de programa-N) y el sistema como siempre (con el texto nuevo)
	rm -rf /gh/assets /gh/api.log; mkdir -p /gh/assets
	echo "sistema de prueba" | gzip > /gh/assets/201; echo nucleo > /gh/assets/202; echo initrd > /gh/assets/203
	( cd /gh/assets && cp 201 sistema.img.gz && cp 202 bzImage && cp 203 initrd.gz && sha256sum sistema.img.gz bzImage initrd.gz > 204 && rm sistema.img.gz bzImage initrd.gz )
	echo programa > /gh/assets/101
	cat > /gh/releases.json <<'EOF'
[{"tag_name":"programa-99","draft":false,"published_at":"2026-11-13T00:00:00Z","assets":[{"name":"rocola-consola-a4.gz","id":101},{"name":"rocola-consola-generico.gz","id":101},{"name":"sha256.txt","id":101}]},
 {"tag_name":"sistema-8","draft":false,"published_at":"2026-11-13T00:00:00Z","assets":[{"name":"sistema.img.gz","id":201},{"name":"bzImage","id":202},{"name":"initrd.gz","id":203},{"name":"sha256.txt","id":204}]}]
EOF
	# (el disco de la rocola, montado: df tiene que encontrarlo para ver si caben los 1,4 GB)
	mkdir -p /rocola/disco; mount -t tmpfs -o size=2g tmpfs /rocola/disco
	echo 7 > /etc/rocola-sistema-version; mkdir -p /rocola/disco/rocola-os/a /rocola/disco/rocola-os/b
	printf 'set rocola_slot=a\nset rocola_otro=b\n' > /rocola/disco/rocola-os/arranque.cfg
	A="ROCOLA_API=$API ROCOLA_SIN_HORA=1 ROCOLA_RUN=/run ROCOLA_DATOS=/rocola/datos ROCOLA_DISCO=/rocola/disco"
	env $A rocola-actualiza; sed 's/^/    api: /' /gh/api.log; echo "    dice: $(cat /run/rocola-actualiza.txt)"; bit
	ok "$(grep -c 'assets/101' /gh/api.log)/$(si -e /rocola/datos/programa)" "0/no" "del programa (programa-99) no se baja nada, ni se crea su carpeta"
	ok "$(sed 's/^[0-9:]* //' /run/rocola-actualiza.txt)" "programa rocola-xp 0 (llega con el sistema); sistema 8 listo (entra al siguiente encendido)" "lo que dice"
	ok "$(cat /rocola/disco/rocola-os/b/sistema.img)/$(sed -n 's/^set rocola_slot=//p' /rocola/disco/rocola-os/arranque.cfg)/$(cat /rocola/disco/rocola-os/probando)" "sistema de prueba/b/0" "el sistema nuevo, como siempre"
	ok "$(n 'Bajado el sistema 8: entra al siguiente encendido' /rocola/datos/rocola_actualizaciones.txt)" 1 "en la bitacora"
	echo "  -- con lo que bajo rocola-consola en /rocola/datos/programa: no se toca ni se usa"
	mkdir -p /rocola/datos/programa; echo 57 > /rocola/datos/programa/version; echo x > /rocola/datos/programa/rocola-consola.nueva
	env $A rocola-actualiza
	ok "$(cat /rocola/datos/programa/version)/$(ls /rocola/datos/programa | tr '\n' ' ')" "57/rocola-consola.nueva version " "se queda como estaba"
	ok "$(sed 's/^[0-9:]* //' /run/rocola-actualiza.txt)" "programa rocola-xp 0 (llega con el sistema); sistema nuevo en prueba" "lo que dice" ;;
seguro)   # (2-12-2026, L1) si se cae en bucle, tras 4 caidas seguidas la siguiente apertura va SIN Rocola OS y sigue tocando
	echo "  -- 4 caidas seguidas: la 5.a apertura sin ROCOLA_OS"
	echo "134 0" > /tmp/falso.sale
	lanza ROCOLA_ESPERAS="1 1 1 1" ROCOLA_SEGUIDA=5 ROCOLA_SOLA=2 ROCOLA_SEGURO_MIN=6; hasta '[ "$(n arranca)" -ge 6 ]' 100
	ok "$(oses | cut -d' ' -f1-6)" "1 1 1 1 - -" "las cuatro primeras con Rocola OS, de la quinta en adelante sin ella"
	ok "$(n 'arranque seguro: 4 caidas seguidas' /rocola/datos/rocola_actualizaciones.txt)" 1 "queda en la bitacora (una vez)"
	ok "$(sed 's/^[0-9-]* [0-9:]* //' /run/rocola-modo-seguro 2>/dev/null)" "4 caidas seguidas" "y /run/rocola-modo-seguro dice cuantas caidas (para que el buzon lo suba)"
	ok "$(n 'sin ROCOLA_OS' /rocola/datos/rocola.txt | awk '{print ($1 >= 2)}')" 1 "rocola.txt lo dice en cada apertura segura"
	echo "  -- 3 caidas, un reinicio pedido en medio y 3 caidas mas: nunca llega a 4 seguidas"
	limpia; echo "134 0" > /tmp/falso.sale
	lanza ROCOLA_ESPERAS="1 1 1 1" ROCOLA_SEGUIDA=5 ROCOLA_SOLA=2
	hasta '[ "$(n arranca)" -ge 3 ]' 50; echo "0 600" > /tmp/falso.sale   # (la 4.a se queda abierta)
	hasta '[ "$(n arranca)" -ge 4 ]' 50; sleep 1; echo pedido > /run/rocola-xp-reinicio; echo 0 > /tmp/falso.cierra   # (el reinicio pedido en medio: contador a 0)
	hasta '[ "$(n arranca)" -ge 5 ]' 50; echo "134 0" > /tmp/falso.sale; sleep 0.3
	echo 134 > /tmp/falso.cierra   # (la 5.a se cae: la 1.a seguida de nuevo)
	hasta '[ "$(n arranca)" -ge 7 ]' 100; echo "0 600" > /tmp/falso.sale
	hasta '[ "$(n arranca)" -ge 8 ]' 100; sleep 1
	ok "$(oses)" "1 1 1 1 1 1 1 1" "con el reinicio pedido en medio ninguna apertura va sin Rocola OS"
	ok "$(si -f /run/rocola-modo-seguro)/$(n 'arranque seguro' /rocola/datos/rocola_actualizaciones.txt)" "no/0" "ni el archivo ni la bitacora del modo seguro"
	echo "  -- 3 caidas y una vuelta buena: todo normal"
	limpia; echo "134 0" > /tmp/falso.sale
	lanza ROCOLA_ESPERAS="1 1 1 1" ROCOLA_SEGUIDA=5 ROCOLA_SOLA=2
	hasta '[ "$(n arranca)" -ge 3 ]' 50; echo "0 600" > /tmp/falso.sale
	hasta '[ "$(n arranca)" -ge 4 ]' 50; pasan 4; echo 0 > /tmp/falso.cierra; hasta '[ "$(n arranca)" -ge 5 ]' 50; sleep 1
	ok "$(oses)" "1 1 1 1 1" "la 5.a (tras una buena) sigue con Rocola OS"
	echo "  -- sale del modo seguro: tras ROCOLA_SEGURO_MIN s en pie y un cierre por otra causa"
	limpia; echo "134 0" > /tmp/falso.sale
	lanza ROCOLA_ESPERAS="1 1 1 1" ROCOLA_SEGUIDA=5 ROCOLA_SOLA=2 ROCOLA_SEGURO_MIN=6
	hasta '[ "$(n arranca)" -ge 4 ]' 50; echo "0 600" > /tmp/falso.sale   # (la 5.a, ya segura, se queda abierta)
	hasta '[ "$(n arranca)" -ge 5 ]' 50; pasan 3; echo 0 > /tmp/falso.cierra   # (a los 3 s: menos que SEGURO_MIN: sigue seguro)
	hasta '[ "$(n arranca)" -ge 6 ]' 50; pasan 8; echo 0 > /tmp/falso.cierra   # (a los 8 s: vuelve a lo normal)
	hasta '[ "$(n arranca)" -ge 7 ]' 50; sleep 1
	ok "$(oses | cut -d' ' -f5-7)" "- - 1" "5.a y 6.a sin Rocola OS (la 5.a aguanto menos de 6 s), la 7.a vuelve a lo normal"
	ok "$(si -f /run/rocola-modo-seguro)/$(n 'arranque seguro terminado' /rocola/datos/rocola_actualizaciones.txt)" "no/1" "se quita el archivo y queda en la bitacora" ;;
registro)   # (2-12-2026, L4) rocola.txt no crece sin freno con la rocola abierta: pasado el tope, se deja solo el final
	echo "20" > /tmp/falso.escribe   # (20 KB cada 100 ms = 200 KB/s: aqui el tope es 1,5 MB y se mira cada 5 s)
	lanza ROCOLA_REGISTRO_TOPE=1500000 ROCOLA_REGISTRO_CADA=1; mx=0; t=0; tope=
	while [ $t -lt 60 ]; do   # (hasta 2 recortes vistos y 6 vueltas mas, o 60 vueltas)
		sleep 1; t=$((t + 1)); z=$(wc -c < /rocola/datos/rocola.txt); [ "$z" -gt "$mx" ] && mx=$z
		[ "$(n 'rocola.txt recortado' /rocola/datos/rocola_actualizaciones.txt)" -ge 2 ] && { [ -n "$tope" ] || tope=$t; [ $t -ge $((tope + 6)) ] && break; }
	done
	z=$(wc -c < /rocola/datos/rocola.txt)
	echo "    tamano maximo visto: $mx bytes; al final: $z bytes"
	ok "$(si $mx -lt 3500000)" si "el tamano nunca paso de tope + lo que escribe en 5 s + el recorte (maximo $mx)"
	ok "$(n 'rocola.txt recortado' /rocola/datos/rocola_actualizaciones.txt | awk '{print ($1 >= 2)}')" 1 "se recorto varias veces (queda en la bitacora)"
	ok "$(n 'recortado: pasaba' /rocola/datos/rocola.txt | awk '{print ($1 >= 1)}')" 1 "y rocola.txt lo dice donde se corto"
	ok "$(tr -cd '\000' < /rocola/datos/rocola.txt | wc -c)" 0 "sin ceros: el programa sigue escribiendo al final nuevo, no donde iba"
	ok "$(grep -o '^linea [0-9]*' /rocola/datos/rocola.txt | awk '{if ($2 <= p) m++; p = $2} END {print m + 0}')" 0 "las lineas siguen en orden despues de los recortes"
	;;
tarjeta)   # (2-12-2026, L5) la espera de la tarjeta: vueltas de 0,2 s y UNA sola llamada a rocola-tarjeta por apertura
	mv /usr/bin/rocola-tarjeta /usr/bin/rocola-tarjeta.real
	printf '#!/bin/sh\necho "rocola-tarjeta: llamada $*" >> /tmp/falso.log\nexec /usr/bin/rocola-tarjeta.real "$@"\n' > /usr/bin/rocola-tarjeta; chmod 755 /usr/bin/rocola-tarjeta
	datos_xp; lanza; hasta '[ "$(n arranca)" -ge 1 ]' 50; sleep 0.5
	ok "$(n 'rocola-tarjeta: llamada')" 1 "con tarjeta desde el principio: UNA llamada a rocola-tarjeta en la primera apertura (antes dos)"
	ok "$(grep arranca /tmp/falso.log | sed 's/.*ALSA=\([^ ]*\).*/\1/')" "$(/usr/bin/rocola-tarjeta.real)" "y la rocola recibe la tarjeta elegida"
	echo 0 > /tmp/falso.cierra; hasta '[ "$(n arranca)" -ge 2 ]' 100; sleep 0.5
	ok "$(n 'rocola-tarjeta: llamada')/$(n arranca)" "2/2" "la segunda apertura vuelve a elegir (una llamada mas)"
	echo "  -- la tarjeta aparece a los 0,3 s"
	limpia; mkdir -p /asound.off; mv /asound/card0 /asound/card1 /asound/cards /asound.off/
	t0=$(ahora_ms); lanza ROCOLA_SOLA=2
	( sleep 0.3; mv /asound.off/card0 /asound.off/card1 /asound.off/cards /asound/ ) &
	hasta '[ "$(n arranca)" -ge 1 ]' 100
	a=$(grep arranca /tmp/falso.log | sed 's/^rocola-xp: \[\([0-9]*\)\].*/\1/'); dt=$((a - t0))
	echo "    de lanzar el lanzador a abrirse la rocola: $dt ms (con vueltas de 1 s eran mas de 1000)"
	ok "$(si $dt -lt 900)" si "abre en menos de 0,9 s (la tarjeta aparecio a los 0,3 s)"
	ok "$(grep arranca /tmp/falso.log | sed 's/.*ALSA=\([^ ]*\).*/\1/')" "$(/usr/bin/rocola-tarjeta.real)" "con la tarjeta que aparecio"
	echo "  -- la tarjeta no aparece: se abre igual a los 20 s (por el reloj, no por contar vueltas)"
	limpia; mkdir -p /asound.off; mv /asound/card0 /asound/card1 /asound/cards /asound.off/
	t0=$(ahora_ms); lanza; hasta '[ "$(n arranca)" -ge 1 ]' 150
	a=$(grep arranca /tmp/falso.log | sed 's/^rocola-xp: \[\([0-9]*\)\].*/\1/'); dt=$((a - t0))
	echo "    se abrio a los $dt ms"
	ok "$(si $dt -ge 19000 -a $dt -le 22500)" si "sin tarjeta: unos 20 s de espera, como antes"
	ok "$(grep arranca /tmp/falso.log | sed 's/.*ALSA=\([^ ]*\).*/\1/')" "default" "y con «default», como antes"
	mv /asound.off/card0 /asound.off/card1 /asound.off/cards /asound/ ;;
letras)   # (2-12-2026, L5) con la marca .completo y Tahoma copiada no se busca \WINDOWS\Fonts en cada apertura
	mkdir -p /rocola/disco/WINDOWS/Fonts; datos_xp
	lanza; sleep 2.5; ok "$(grep arranca /tmp/falso.log | sed 's/.*LETRAS=\([^ ]*\) ALSA.*/\1/')" /rocola/disco/WINDOWS/Fonts "sin la marca: se busca, como siempre"
	killall rocola; killall -KILL rocola-xp; sleep 1; rm -f /tmp/falso.log
	mkdir -p /rocola/datos/letras; : > /rocola/datos/letras/.completo
	lanza; sleep 2.5; ok "$(grep arranca /tmp/falso.log | sed 's/.*LETRAS=\([^ ]*\) ALSA.*/\1/')" /rocola/disco/WINDOWS/Fonts "con la marca pero sin Tahoma copiada: se busca (Verdana solo la trae el disco de Windows)"
	killall rocola; killall -KILL rocola-xp; sleep 1; rm -f /tmp/falso.log
	: > /rocola/datos/letras/tahoma.ttf
	lanza; sleep 2.5; ok "$(grep arranca /tmp/falso.log | sed 's/.*LETRAS=\([^ ]*\) ALSA.*/\1/')" "" "con la marca y Tahoma: no se busca, ROCOLA_LETRAS_XP va vacia (rocola-xp lee /rocola/datos/letras)"
	ok "$(n 'letras de XP en copiadas en /rocola/datos/letras' /rocola/datos/rocola.txt)" 1 "y rocola.txt lo dice (no «no hay: las del sistema»)" ;;
hora)   # (2-12-2026, L2) S99rocola reintenta el NTP cada 2 minutos mientras falte /run/rocola-hora
	discos_falso; echo siempre > /tmp/falso.discos
	printf '#!/bin/sh\nn=$(cat /tmp/falso.ntp.n 2>/dev/null || echo 0); n=$((n + 1)); echo $n > /tmp/falso.ntp.n\necho "ntpd: llamada $n: $*" >> /tmp/falso.log\n[ "$n" = "$(cat /tmp/falso.ntp.cuelga 2>/dev/null)" ] && exec sleep 100\n[ "$n" -ge "$(cat /tmp/falso.ntp.ok 2>/dev/null || echo 99)" ]\n' > /usr/bin/ntpd
	printf '#!/bin/sh\nshift 2\nexec "$@"\n' > /usr/bin/nice   # (la raiz de prueba solo trae el BusyBox; en el sistema nice es /usr/bin/nice)
	chmod 755 /usr/bin/ntpd /usr/bin/nice
	echo "  -- falla 2 veces y a la 3.a sale bien (intentos cada 1 s en la prueba)"
	echo 3 > /tmp/falso.ntp.ok; datos_xp
	s99_arranca ROCOLA_HORA_INICIO=0 ROCOLA_HORA_CADA=1; hasta '[ -f /run/rocola-hora ]' 100; pasan 3; log | grep 'ntpd'
	ok "$(n 'ntpd: llamada')/$(si -f /run/rocola-hora)" "3/si" "3 intentos, la marca de la hora y se acabo el bucle (ninguno despues de salir bien). (El hwclock -w -l que sigue lo toma el applet de BusyBox, no un programa falso: no se ve aqui)"
	ok "$(n 'pool.ntp.org')" 3 "con el mismo servidor que rocola-actualiza"
	ok "$(si -e /rocola/datos/rocola_actualizaciones.txt)" no "y no escribe en ninguna bitacora"
	echo "  -- con hora ya puesta no se hace nada"
	limpia; echo siempre > /tmp/falso.discos; echo 99 > /tmp/falso.ntp.ok; touch /run/rocola-hora
	s99_arranca ROCOLA_HORA_INICIO=0 ROCOLA_HORA_CADA=1; sleep 3
	ok "$(n 'ntpd: llamada')" 0 "con /run/rocola-hora: ningun intento"
	echo "  -- sin hora y con ROCOLA_SIN_HORA: ningun intento"
	limpia; echo siempre > /tmp/falso.discos; echo 99 > /tmp/falso.ntp.ok
	s99_arranca ROCOLA_HORA_INICIO=0 ROCOLA_HORA_CADA=1 ROCOLA_SIN_HORA=1; sleep 3
	ok "$(n 'ntpd: llamada')" 0 "con ROCOLA_SIN_HORA: ninguno"
	echo "  -- un intento que se cuelga se corta por el tope y se sigue"
	limpia; echo siempre > /tmp/falso.discos; echo 1 > /tmp/falso.ntp.cuelga; echo 2 > /tmp/falso.ntp.ok
	s99_arranca ROCOLA_HORA_INICIO=0 ROCOLA_HORA_CADA=1 ROCOLA_HORA_TOPE=2; hasta '[ -f /run/rocola-hora ]' 100; sleep 1
	ok "$(n 'ntpd: llamada')/$(si -f /run/rocola-hora)" "2/si" "el 1.o se cuelga, el tope lo corta a los 2 s y el 2.o sale bien" ;;
musica)   # (2-12-2026, L3) S99rocola: sin ninguna carpeta de musica, hasta 2 intentos mas antes de abrir la rocola
	discos_falso; datos_xp
	echo "  -- con musica a la primera: ni un segundo de mas"
	echo siempre > /tmp/falso.discos
	s99_arranca ROCOLA_DISCOS_REINTENTO=1; hasta '[ "$(n arranca)" -ge 1 ]' 50; log | grep 'rocola-discos'
	ok "$(n 'rocola-discos: .* llamada')/$(si -e /run/rocola-sin-musica)/$(grep -c 'otro intento' /run/rocola-arranque.txt)" "1/no/0" "una sola llamada, sin aviso ni archivo"
	echo "    marcas: $(grep 'S99rocola empieza\|rocola-discos acabo' /run/rocola-arranque.txt | awk '{printf "%s ", $1}')"
	ok "$(awk '/S99rocola empieza/ {a = $1} /rocola-discos acabo/ {b = $1} END {print ((b - a) < 0.25)}' /run/rocola-arranque.txt)" 1 "de «S99rocola empieza» a «rocola-discos acabo»: menos de 0,25 s (sin espera de mas)"
	limpia; discos_falso; datos_xp
	echo "  -- la musica aparece en el 2.o intento"
	echo segunda > /tmp/falso.discos
	s99_arranca ROCOLA_DISCOS_REINTENTO=1; hasta '[ "$(n arranca)" -ge 1 ]' 50; log | grep 'rocola-discos\|arranca'
	ok "$(n 'rocola-discos: .* llamada')/$(si -e /run/rocola-sin-musica)/$(grep -c 'otro intento' /run/rocola-arranque.txt)" "2/no/1" "dos llamadas, un aviso, sin archivo de «sin musica»"
	ok "$(awk '/rocola-discos: / {d = $2} /rocola-xp: .*arranca/ {a = $2} END {gsub(/[^0-9]/, "", d); gsub(/[^0-9]/, "", a); print (a + 0 > d + 0)}' /tmp/falso.log)" 1 "la rocola se abre despues del 2.o intento"
	limpia; discos_falso; datos_xp
	echo "  -- nunca hay musica: 3 llamadas, 10 s de espera en la rocola (aqui 1 s), se abre igual y queda apuntado"
	echo nunca > /tmp/falso.discos; t0=$(ahora_ms)
	s99_arranca ROCOLA_DISCOS_REINTENTO=1; hasta '[ "$(n arranca)" -ge 1 ]' 50
	a=$(grep arranca /tmp/falso.log | sed 's/^rocola-xp: \[\([0-9]*\)\].*/\1/'); dt=$((a - t0)); echo "    se abrio a los $dt ms"
	ok "$(n 'rocola-discos: .* llamada')/$(grep -c 'otro intento' /run/rocola-arranque.txt)/$(si -e /run/rocola-sin-musica)" "3/2/si" "tres llamadas, dos avisos y el archivo /run/rocola-sin-musica"
	ok "$(n 'ninguna carpeta de musica' /rocola/datos/rocola_actualizaciones.txt)/$(n arranca)" "1/1" "una linea en la bitacora y la rocola se abre igual"
	ok "$(si $dt -ge 2000 -a $dt -le 3500)" si "espero 2 s (2 reintentos de 1 s) y abrio" ;;
equipo)   # (2-12-2026, U1) lo que el lanzador le da a la rocola para «Reabrir la rocola ahora» y «instalar el sistema nuevo de madrugada»
	echo "  -- el lanzador le dice a rocola-xp que la vigila (ROCOLA_LANZADOR=1): sin eso, sus botones de reabrir y de reiniciar van en gris"
	lanza; sleep 3
	ok "$(tr '\n' ' ' < /tmp/falso.lanzador | sed 's/ $//')" "1" "la rocola se abre con ROCOLA_LANZADOR=1"
	echo "  -- «reabrir la rocola ahora»: la marca rocola-xp-reinicio y SIGUSR1 (lo que hace RocolaOs.ReabreConservando): se cierra en orden y se abre otra vez"
	echo "reabrir de prueba" > /run/rocola-xp-reinicio; killall -USR1 rocola-xp; sleep 5
	ok "$(n SIGUSR1)/$(n SIGTERM)/$(n arranca)/$(n 'poweroff:')$(n 'reboot:')" "1/0/2/00" "se cerro con SIGUSR1 y se abrio otra vez, sin reiniciar nada"
	ok "$(n 'se cerro para reiniciarse (reabrir de prueba)' /rocola/datos/rocola_actualizaciones.txt)/$(n 'se cayo' /rocola/datos/rocola_actualizaciones.txt)" "1/0" "apuntado con el motivo, y no es una caida"
	echo "  -- el sistema nuevo de madrugada: rocola-xp deja /run/rocola-reinicia-equipo-ya (y se cierra con SIGUSR1); el lanzador reinicia con ella cerrada"
	limpia; lanza; sleep 3
	echo "sistema nuevo 49 (de madrugada)" > /run/rocola-reinicia-equipo-ya; killall -USR1 rocola-xp; sleep 3; log
	# (el reboot lo corre el applet del BusyBox de la raiz, que no pasa por el PATH: no se cuenta como «reboot:» en falso.log; dentro de este espacio
	# de procesos solo cierra a quien lo llama. Lo que se ve es que el lanzador lo pidio, apuntandolo justo antes, y que ya no abrio la rocola)
	ok "$(n SIGUSR1)/$(n SIGTERM)/$(n arranca)/$(pidof rocola-xp | wc -w)" "1/0/1/0" "cerrada con SIGUSR1 (nunca SIGTERM) y NO se abre otra vez"
	ok "$(n 'Reinicio del equipo pedido por la rocola (sistema nuevo 49 (de madrugada))' /rocola/datos/rocola_actualizaciones.txt)/$(si -f /run/rocola-reinicia-equipo-ya)" "1/no" "queda apuntado con el motivo y el pedido se consume"
	echo "  -- si el archivo lo deja otro y la rocola sigue abierta (el vigilante de 5 s la cierra en orden)"
	limpia; lanza; sleep 3; echo "pedido de prueba" > /run/rocola-reinicia-equipo-ya; sleep 8; log
	ok "$(n SIGUSR1)/$(n SIGTERM)/$(n arranca)/$(pidof rocola-xp | wc -w)/$(n 'Reinicio del equipo pedido por la rocola (pedido de prueba)' /rocola/datos/rocola_actualizaciones.txt)" "1/0/1/0/1" "el vigilante la cierra con SIGUSR1 y el lanzador pide el reinicio del equipo"
	echo "  -- sin el archivo no pasa nada"
	limpia; lanza; sleep 8
	ok "$(n SIGUSR1)/$(n 'Reinicio del equipo' /rocola/datos/rocola_actualizaciones.txt)/$(pidof rocola-xp | wc -w)" "0/0/1" "la rocola sigue abierta y no se reinicia nada" ;;
contrato)   # el contrato con el importador DE VERDAD (prueba.sh con ROCOLA_XP_REAL): el lanzador lo llama, trae lo de XP y sale con 0
	if [ ! -x /usr/lib/rocola-xp/real/rocola-xp ]; then echo "  (sin ROCOLA_XP_REAL: no se prueba)"
	else
		mkdir -p /usr/lib/rocola-xp/falso; mv /usr/lib/rocola-xp/rocola-xp /usr/lib/rocola-xp/falso/rocola-xp
		printf '#!/bin/sh\n[ "$1" = --importa-xp ] && exec /usr/lib/rocola-xp/real/rocola-xp "$@"\nexec /usr/lib/rocola-xp/falso/rocola-xp "$@"\n' > /usr/lib/rocola-xp/rocola-xp
		chmod 755 /usr/lib/rocola-xp/rocola-xp
		mkdir -p /rocola/disco/Rocola/Release /rocola/disco/Rocola/musica
		printf '38\r\n40\r\n37\r\n39\r\n13\r\n8\r\n53\r\n83\r\n' > /rocola/disco/Rocola/Release/rocola_teclas.txt
		printf 'noche=1\r\nnoche_pct=80\r\n' > /rocola/disco/Rocola/Release/rocola_config.txt
		echo /rocola/disco/Rocola/Release > /run/rocola-datos-xp; echo /rocola/disco/Rocola/musica > /run/rocola-musica
		antes=$(cd /rocola/disco/Rocola/Release && ls -la --full-time . 2>/dev/null | md5sum; cat * | md5sum)
		lanza ROCOLA_SOLA=1; sleep 6; grep 'importa-xp' /rocola/datos/rocola.txt | sed 's/^/    | /'
		ok "$(n 'traer lo aprendido en XP salio' /rocola/datos/rocola.txt)/$(si -f $XPD/rocola_importado_xp.txt)/$(n arranca)" "0/si/1" "sale con 0, deja su marca y la rocola se abre"
		ok "$(cmp -s /rocola/disco/Rocola/Release/rocola_teclas.txt $XPD/rocola_teclas.txt && echo igual)/$(tr -d '\r' < $XPD/rocola_config.txt | tr '\n' '|')" "igual/noche=1|noche_pct=80|dir=/rocola/disco/Rocola/musica|" "los botones tal cual; la configuracion de XP y despues el dir= del lanzador"
		ok "$(cd /rocola/disco/Rocola/Release && ls -la --full-time . 2>/dev/null | md5sum; cat * | md5sum)" "$antes" "la carpeta de XP no cambio"
		echo 0 > /tmp/falso.cierra; sleep 5
		ok "$(n 'ya importado de /rocola/disco/Rocola/Release' /rocola/datos/rocola.txt)/$(n 'traer lo aprendido en XP salio' /rocola/datos/rocola.txt)/$(n arranca)" "1/0/2" "la segunda vez: «ya importado», sale con 0 y se abre"
		ok "$(tr -d '\r' < $XPD/rocola_config.txt | grep -c '^dir=')" 1 "el dir= no se repite"
		killall rocola; killall -KILL rocola-xp; sleep 1
		rm -f /usr/lib/rocola-xp/rocola-xp; mv /usr/lib/rocola-xp/falso/rocola-xp /usr/lib/rocola-xp/rocola-xp
	fi ;;
esac
limpia
