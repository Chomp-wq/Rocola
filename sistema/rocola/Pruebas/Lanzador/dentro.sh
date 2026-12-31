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
	killall rocola rocola-sonido rocola-prueba 2>/dev/null; killall -CONT rocola 2>/dev/null; killall -KILL rocola-xp sleep con-terminal 2>/dev/null; sleep 1
	umount /rocola/disco 2>/dev/null; rm -f /usr/bin/sync
	rm -rf /run/* /tmp/falso.* /tmp/meminfo /tmp/psi /tmp/tty1 /tmp/sonido.txt /rocola/datos/* /rocola/datos/.[!.]* /rocola/disco /rocola/discos /root/rocola.txt \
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
# (7-12-2026, version 53) EL VIGILANTE DE LA MEMORIA Y DE LOS CUELGUES: un /proc/meminfo fingido (MemTotal del A4, 2 500 680 kB, y los MB
# libres que se digan), el /run/rocola-vivo.txt que escribiria rocola-xp, el PID de la rocola que vigila el lanzador y lo que tiene el nucleo
mem() { printf 'MemTotal:        2500680 kB\nMemFree:          100000 kB\nMemAvailable:   %8d kB\n' $(($1 * 1024)) > /tmp/meminfo; }
vivo() { : > /run/rocola-vivo.txt; for kv in "$@"; do echo "$kv" >> /run/rocola-vivo.txt; done; }
xppid() { cut -d' ' -f1 /run/rocola-xp.pid 2>/dev/null; }
adj() { cat "/proc/$1/oom_score_adj" 2>/dev/null; }
# (la 55, B23) y la presion de la memoria (PSI) fingida en /tmp/psi: sin el archivo, como un nucleo sin PSI (lo de antes, sin depender de
# la presion de la maquina de pruebas, que /proc/pressure muestra aunque sea otro espacio de procesos)
psi() { printf 'some avg10=%s.00 avg60=0.00 avg300=0.00 total=1\nfull avg10=%s.00 avg60=0.00 avg300=0.00 total=1\n' "$1" "$2" > /tmp/psi; }
VIG="ROCOLA_PSI=/tmp/psi ROCOLA_MEMINFO=/tmp/meminfo ROCOLA_VIGILA_CADA=1 ROCOLA_REABRE_ENTRE=0 ROCOLA_REABRE_BORDE_ENTRE=0 ROCOLA_MEM_XP_PLAN=10 ROCOLA_MEM_XP_BORDE=10"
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
	echo "0 0" > /tmp/falso.sale; echo 0 > /tmp/falso.cierra; sleep 6; bit | tail -6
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
reinicia)   # (4-12-2026) el aviso /run/rocola-reinicia-programa-ya del buzon YA NO se atiende (el buzon se quito): el lanzador no cierra la rocola
	limpia; lanza; sleep 3
	touch /run/rocola-reinicia-programa-ya; sleep 12
	ok "$(pidof rocola-xp | wc -w)/$(n arranca)/$(n SIGUSR1)/$(n SIGTERM)" "1/1/0/0" "con el aviso viejo la rocola sigue abierta: ni se cierra ni se vuelve a abrir"
	rm -f /run/rocola-reinicia-programa-ya
	ok "$(grep -c 'rocola-buzon' /usr/bin/rocola)" 0 "el lanzador ya no nombra a rocola-buzon" ;;
boton)   # el boton de encendido: el lanzador y la rocola (SIGTERM: el apagado, que borra el estado) y se apaga
	lanza; sleep 3; ROCOLA_BOTON_FUERZA=2 sh /etc/acpi/PWRF/00000080; sleep 1; log
	ok "$(pidof rocola rocola-xp | wc -w)/$(n SIGTERM)/$(n SIGUSR1)/$(n 'poweroff: -n$')" "0/1/0/1" "ni lanzador ni rocola, con SIGTERM, y se apaga («poweroff -n»: el sync ya se hizo)"
	ok "$(n 'poweroff: -f -n$')" 1 "(7-12-2026) si a los 30 s (aqui 2) sigue prendido -este poweroff es de mentira-, el apagado directo del nucleo" ;;
boton2)   # (7-12-2026, version 53) el boton SIEMPRE apaga: una rocola que no acaba se corta, un sync que no acaba no lo detiene
	echo sordo > /tmp/falso.term; lanza; sleep 3
	t0=$(ahora_ms); ROCOLA_BOTON_ESPERA=3 ROCOLA_BOTON_FUERZA=2 sh /etc/acpi/PWRF/00000080; t1=$(ahora_ms); sleep 1; log
	ok "$(pidof rocola rocola-xp | wc -w)/$(n SIGTERM)/$(n 'poweroff: -n$')/$(n 'poweroff: -f -n$')" "0/0/1/1" "rocola-xp no atiende SIGTERM: a los 3 s (en la rocola 20) se corta y se apaga igual"
	d=$(( (t1 - t0 + 500) / 1000 )); ok "$(( d >= 5 && d <= 9 ))" 1 "segundos que tardo el guion: $d (3 de espera, 2 hasta el apagado directo y los dos sync de verdad de esta maquina: de 5 a 9)"
	echo "  -- un sync que no acaba (un disco que no contesta): se le espera ROCOLA_BOTON_SYNC s (aqui 2; en la rocola 10) y se apaga igual"
	limpia; printf '#!/bin/sh\necho "sync colgado" >> /tmp/falso.log\nexec sleep 60\n' > /usr/bin/sync; chmod 755 /usr/bin/sync
	lanza; sleep 3; t0=$(ahora_ms); ROCOLA_BOTON_SYNC=2 ROCOLA_BOTON_FUERZA=1 sh /etc/acpi/PWRF/00000080; t1=$(ahora_ms); log
	ok "$(n 'sync colgado')/$(n 'poweroff: -n$')/$(n 'poweroff: -f -n$')" "2/1/1" "los dos sync se esperan con tope y el equipo se apaga"
	d=$(( (t1 - t0 + 500) / 1000 )); ok "$(( d >= 8 && d <= 10 ))" 1 "segundos que tardo: $d (2 del primer sync, 1 hasta el apagado directo, 5 del ultimo sync y hasta 1 de cerrar la rocola: de 8 a 10)"
	killall -KILL sleep 2>/dev/null; rm -f /usr/bin/sync ;;
apaga)   # (la 59, sistema-2) apagar y reiniciar SIEMPRE terminan: un sync que no acaba no detiene nada, y si el mandato no hace efecto, el forzado
	printf '#!/bin/sh\necho "sync colgado" >> /tmp/falso.log\nexec sleep 60\n' > /usr/bin/sync; chmod 755 /usr/bin/sync
	t0=$(ahora_ms); ROCOLA_APAGA_SYNC=2 ROCOLA_APAGA_FUERZA=2 rocola-apaga reiniciar; t1=$(ahora_ms); log
	ok "$(n 'reboot: -n$')/$(n 'reboot: -f -n$')/$(n 'sync colgado')" "1/1/2" "reiniciar: lo pide, no pasa nada (es de mentira) y acaba en el forzado, con los dos sync colgados"
	d=$(( (t1 - t0 + 500) / 1000 )); ok "$(( d >= 8 && d <= 11 ))" 1 "segundos que tardo: $d (2 del sync, 2 de espera y 5 del ultimo sync: de 8 a 11)"
	killall -KILL sleep 2>/dev/null; rm -f /usr/bin/sync; limpia
	ROCOLA_APAGA_FUERZA=1 rocola-apaga apagar; ok "$(n 'poweroff: -n$')/$(n 'poweroff: -f -n$')/$(n 'reboot:')" "1/1/0" "apagar: poweroff, y forzado"
	limpia; mkdir /run/rocola-boton; ROCOLA_APAGA_FUERZA=1 rocola-apaga reiniciar; ok "$(n 'reboot: -n$')/$(n 'reboot: -f -n$')" "1/0" "si tocan el boton mientras tanto, no se fuerza el reinicio (manda el boton)"
	rocola-apaga basura 2>/dev/null; ok "$?" 2 "otra palabra: uso y nada"
	echo "  -- el lanzador, con el reinicio que pide la rocola (sistema nuevo) y un sync que no acaba: llega al forzado"
	limpia; printf '#!/bin/sh\nexec sleep 60\n' > /usr/bin/sync; chmod 755 /usr/bin/sync; echo "0 2" > /tmp/falso.sale; echo "sistema nuevo" > /run/rocola-reinicia-equipo-ya
	lanza ROCOLA_APAGA_SYNC=1 ROCOLA_APAGA_FUERZA=1; hasta '[ "$(n "reboot: -f -n\$")" = 1 ]' 100; log
	ok "$(n 'reboot: -n$')/$(n 'reboot: -f -n$')/$(n 'Reinicio del equipo pedido por la rocola (sistema nuevo)' /rocola/datos/rocola_actualizaciones.txt)" "1/1/1" "pide el reinicio, lo fuerza y queda apuntado"
	killall -KILL sleep 2>/dev/null; rm -f /usr/bin/sync ;;
pegada)   # (la 59, sistema-3) cortada y SIGUE VIVA (un «kill» de mentira que no mata, como un proceso en estado D): a los 60 s (aqui 3) se reinicia el equipo, con tope de 2 por hora
	R=/rocola/datos/rocola_reinicios_cuelgue
	pegada() { echo "para 2" > /tmp/falso.latido; lanza ROCOLA_VIGILA_CADA=1 ROCOLA_CUELGUE=4 ROCOLA_CUELGUE_PEGADO=3 ROCOLA_VG_MATA=true ROCOLA_APAGA_SYNC=1 ROCOLA_APAGA_FUERZA=1 ROCOLA_ESPERAS="1 1 1 1"; sleep 1; rm -f /tmp/falso.latido; }
	mkdir -p /rocola/datos; pegada; hasta '[ "$(n "reboot: -f -n\$")" = 1 ]' 150; sleep 2; bit
	ok "$(n 'reboot: -n$')/$(n 'reboot: -f -n$')/$(wc -l < $R)" "1/1/1" "se pide el reinicio (y forzado), con la hora apuntada"
	ok "$(n 'atorado en el nucleo' /rocola/datos/rocola_actualizaciones.txt)/$(n arranca)" "1/1" "en la bitacora, y no se abre otra rocola encima"
	sleep 8; ok "$(n 'reboot: -n$')" 1 "un solo intento por programa pegado"
	echo "  -- la segunda en la misma hora si; la tercera ya no"
	cp $R /tmp/r.1; limpia; mkdir -p /rocola/datos; cp /tmp/r.1 $R; pegada; hasta '[ "$(n "reboot: -f -n\$")" = 1 ]' 150; sleep 2
	ok "$(n 'reboot: -n$')/$(wc -l < $R)" "1/2" "segunda"
	cp $R /tmp/r.2; limpia; mkdir -p /rocola/datos; cp /tmp/r.2 $R; pegada; sleep 16; bit
	ok "$(n 'reboot:')/$(n 'no se reinicia mas' /rocola/datos/rocola_actualizaciones.txt)/$(wc -l < $R)" "0/1/2" "tercera: ninguno, y queda dicho"
	echo "  -- las de hace mas de una hora no cuentan"
	limpia; mkdir -p /rocola/datos; printf '%s\n%s\n' 100 200 > $R; pegada; hasta '[ "$(n "reboot: -f -n\$")" = 1 ]' 150; sleep 2
	ok "$(n 'reboot: -n$')/$(wc -l < $R)" "1/1" "se reinicia, y las viejas se quitan"
	echo "  -- (barrido 70) las de mucho despues (el reloj se atraso) tampoco: si no, se quedaba pegada para siempre"
	limpia; mkdir -p /rocola/datos; printf '%s\n%s\n' $(( $(date +%s) + 34560000 )) $(( $(date +%s) + 34560100 )) > $R; pegada; hasta '[ "$(n "reboot: -f -n\$")" = 1 ]' 150; sleep 2
	ok "$(n 'reboot: -n$')/$(wc -l < $R)" "1/1" "se reinicia, y las del futuro se quitan"
	echo "  -- si no se puede apuntar la hora, no se reinicia (podria dar vueltas)"
	limpia; mkdir -p /rocola/datos $R.n; pegada; sleep 25; bit
	ok "$(n 'reboot:')/$(n 'no se pudo apuntar la hora' /rocola/datos/rocola_actualizaciones.txt)" "0/1" "sin poder guardar: nada"
	echo "  -- con la nota de cierre del programa (rocola-xp-reinicio) no se toca"
	limpia; mkdir -p /rocola/datos; pegada; sleep 3; echo "cerrando" > /run/rocola-xp-reinicio; sleep 14
	ok "$(n 'reboot:')/$(si -f $R)" "0/no" "nada" ;;
colgar)   # (revision) el lanzador con su terminal de control, como lo abre S99rocola en tty1: al matarlo (boton, S99rocola), el nucleo manda SIGHUP al grupo de primer plano, el de rocola-xp; si no la ignora, muere en seco antes de su SIGTERM/SIGUSR1
	lanza_con_terminal; sleep 3; log
	ok "$(sighup_ignorada "$(pidof rocola-xp)")" si "rocola-xp lleva SIGHUP ignorada (la hereda del lanzador)"
	ROCOLA_BOTON_FUERZA=1 sh /etc/acpi/PWRF/00000080; sleep 1; log | tail -2
	ok "$(n SIGTERM)/$(n 'poweroff: -n$')/$(pidof rocola rocola-xp | wc -w)" "1/1/0" "el boton: rocola-xp recibe su SIGTERM (borra el estado) y no muere antes por SIGHUP"
	limpia; mkdir -p /rocola/disco/rocola-os; touch /rocola/disco/rocola-os/probando; echo 7 > /etc/rocola-sistema-version
	sed -n '/^\t\tif \[ -f \/rocola\/disco\/rocola-os\/probando \]; then$/,/^\t\tfi$/p' /etc/init.d/S99rocola | sed 's/-lt 90/-lt 2/; s/sleep 10/sleep 1/' > /tmp/s99.sh
	lanza_con_terminal; sleep 3; sh /tmp/s99.sh; sleep 7; log | tail -2   # (rocola-apaga espera hasta 1 s al sync antes de pedirlo)
	ok "$(n SIGUSR1)/$(n 'reboot:')/$(pidof rocola rocola-xp | wc -w)" "1/1/0" "S99rocola sin confirmar: rocola-xp se cierra en orden con su SIGUSR1 (conserva el estado) y no muere antes por SIGHUP" ;;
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
	ok "$(si -f /rocola/disco/rocola-os/probando)/$(n 'el sistema 7 quedo bien' /rocola/disco/rocola-os/sistema.txt)/$(n 'reboot:')" "no/1/0" "confirmado: queda bien"
	echo "  -- (la 59, sistema-bug-3) con el disco «sin revisar»: «probando» se borra igual, pero el renglon va dentro y no a sistema.txt"
	limpia; mkdir -p /rocola/disco/rocola-os; touch /rocola/disco/rocola-os/probando /run/rocola-confirmado /run/rocola-disco-revisar; echo 7 > /etc/rocola-sistema-version
	sh /tmp/s99.sh; sleep 2
	ok "$(si -f /rocola/disco/rocola-os/probando)/$(n 'quedo bien' /rocola/disco/rocola-os/sistema.txt)/$(n 'el sistema 7 quedo bien' /rocola/datos/rocola_actualizaciones.txt)" "no/0/1" "confirmado y sin revisar"
	echo "  -- (la 59, sistema-bug-1) lo aprendido no monto: directo a la rocola, sin la prueba de sonido de fabrica"
	{ sed -n '/^\t\tif \[ -f \/dev\/rocola-sin-aprendido \]; then$/,/^\t\tfi$/p' /etc/init.d/S99rocola
	  sed -n '/^\t\tif grep -q rocola.prueba/,/^\t\tfi$/p' /etc/init.d/S99rocola; } | sed "s|setsid sh -c 'exec /usr/bin/\([a-z-]*\).*|echo \1 >> /tmp/lanzo|; /repasa/d; s/ &\$//" > /tmp/s99-prueba.sh
	for m in si no; do
		limpia; rm -f /tmp/lanzo /dev/rocola-sin-aprendido; [ $m = si ] && : > /dev/rocola-sin-aprendido
		sh /tmp/s99-prueba.sh
		if [ $m = si ]; then ok "$(cat /tmp/lanzo)/$(si -f /run/rocola-sin-aprendido)/$(n 'no monto' /rocola/datos/rocola_actualizaciones.txt)" "rocola/si/1" "con la marca: la rocola, el aviso en /run y en la bitacora"
		else ok "$(cat /tmp/lanzo)/$(si -f /run/rocola-sin-aprendido)" "rocola-prueba/no" "sin la marca y sin prueba_hecha: la primera vez, como siempre"; fi
	done
	rm -f /dev/rocola-sin-aprendido /tmp/lanzo ;;
noaguanta)   # (la 59) un sistema en prueba cuyo programa no aguanta: S99rocola reinicia a la 4a caida, sin esperar los 15 minutos
	OSD=/rocola/disco/rocola-os
	# el trozo de S99rocola con sus 90 vueltas, de 1 s (en la rocola, de 10)
	sed -n '/^\t\tif \[ -f \/rocola\/disco\/rocola-os\/probando \]; then$/,/^\t\tfi$/p' /etc/init.d/S99rocola | sed 's/do sleep 10;/do sleep 1;/' > /tmp/s99.sh
	enprueba() { limpia; mkdir -p $OSD /rocola/datos; echo "${1:-1}" > $OSD/probando; echo 9 > /etc/rocola-sistema-version; }
	enprueba; echo "134 1" > /tmp/falso.sale; t0=$(ahora_ms); sh /tmp/s99.sh; lanza ROCOLA_ESPERAS="1 1 1 9"; hasta '[ "$(n "reboot: -n\$")" -ge 1 ]' 250; t1=$(ahora_ms); log; bit
	d=$(( (t1 - t0 + 500) / 1000 )); ok "$(n arranca)/$(n 'reboot: -n$')/$(( d < 25 ))" "4/1/1" "se cae siempre: a la 4a se reinicia (a los $d s; antes, a las 90 vueltas)"
	ok "$(n 'no llego a confirmarse (el programa no aguanta: se cayo con el codigo 134' $OSD/sistema.txt)/$(cat $OSD/probando)" "1/1" "sistema.txt dice por que, y la cuenta del initramfs no se toca"
	ok "$(sort -u /tmp/falso.os | tr '\n' '|')/$(si -f /run/rocola-confirmado)" "1|/no" "no llego a abrirse sin Rocola OS (el arranque seguro) ni a darse por bueno asi"
	enprueba; echo "134 1" > /tmp/falso.sale; lanza ROCOLA_ESPERAS="1 1 1 1"; hasta '[ "$(n "sale con 134")" -ge 3 ]' 100; rm -f /tmp/falso.sale; sleep 4
	ok "$(cat /run/rocola-caidas-prueba)/$(si -e /run/rocola-no-aguanta)/$(pidof rocola-xp | wc -w)" "3/no/1" "tres caidas y a la cuarta aguanta: sigue en pie, sin reiniciar (se confirmara a los 2 minutos)"
	echo "  -- SIN un sistema en prueba: las mismas caidas no dejan ninguna marca, y lo de siempre (el arranque seguro a la 4a)"
	limpia; mkdir -p $OSD /rocola/datos; echo "134 0" > /tmp/falso.sale; lanza ROCOLA_ESPERAS="1 1 1 1"; hasta '[ "$(n arranca)" -ge 5 ]' 100
	ok "$(si -e /run/rocola-no-aguanta)/$(si -e /run/rocola-caidas-prueba)/$(si -f /run/rocola-modo-seguro)" "no/no/si" "nada nuevo fuera de la prueba"
	echo "  -- ya confirmado: tampoco"
	enprueba; : > /run/rocola-confirmado; echo "134 0" > /tmp/falso.sale; lanza ROCOLA_ESPERAS="1 1 1 1"; hasta '[ "$(n arranca)" -ge 4 ]' 100
	ok "$(si -e /run/rocola-no-aguanta)/$(si -e /run/rocola-caidas-prueba)" "no/no" "con el sistema ya dado por bueno no se cuenta"
	echo "  -- reabrirla (la nota rocola-xp-reinicio: Ctrl+F3 o la memoria) no es una caida"
	enprueba; lanza ROCOLA_ESPERAS="1 1 1 1"
	for i in 1 2 3 4; do hasta "[ \"\$(n arranca)\" -ge $i ] && pidof rocola-xp >/dev/null" 50; sleep 1; echo "memoria" > /run/rocola-xp-reinicio; killall -USR1 rocola-xp; done
	hasta '[ "$(n arranca)" -ge 5 ]' 50; ok "$(n arranca)/$(si -e /run/rocola-no-aguanta)/$(si -e /run/rocola-caidas-prueba)" "5/no/no" "cuatro reaperturas y ninguna cuenta"
	echo "  -- colgada desde que se abre (nunca late): no se da por buena, y al 2o corte se reinicia"
	enprueba; echo no > /tmp/falso.latido; sh /tmp/s99.sh; lanza ROCOLA_CONFIRMA=4 ROCOLA_VIGILA_CADA=1 ROCOLA_CUELGUE_ARRANQUE=9 ROCOLA_ESPERAS="1 1 1 1"; hasta '[ "$(n "reboot: -n\$")" -ge 1 ]' 300; bit
	ok "$(si -f /run/rocola-confirmado)/$(n 'reboot: -n$')/$(n 'el programa no aguanta: se colgo' $OSD/sistema.txt)" "no/1/1" "antes se daba por buena a los 120 s aunque su pantalla nunca hubiera dado una vuelta"
	echo "  -- las de un programa bajado no son del sistema (ese tiene su propia vuelta atras)"
	enprueba; P=/rocola/datos/programa-xp/actual; mkdir -p $P; cp /usr/lib/rocola-xp/rocola-xp $P/; : > $P/libSkiaSharp.so; echo "rocola-xp programa 12 (local) compilado 1800000000" > $P/version; echo "sistema_minimo=1" > $P/requiere.txt
	echo "134 0" > /tmp/falso.sale; lanza ROCOLA_ESPERAS="1 1 1 1"; hasta '[ "$(n "se cayo con el codigo" /rocola/datos/rocola_actualizaciones.txt)" -ge 1 ] || [ "$(n arranca)" -ge 4 ]' 60
	ok "$(cat /run/rocola-caidas-prueba 2>/dev/null || echo 0)" 0 "las caidas del bajado: el sistema sigue en 0"
	echo "  -- un sistema sin rocola-xp: se reinicia ya"
	enprueba; mv /usr/lib/rocola-xp/rocola-xp /usr/lib/rocola-xp/x; sh /tmp/s99.sh; lanza; hasta '[ "$(n "reboot: -n\$")" -ge 1 ]' 100
	ok "$(n 'reboot: -n$')/$(n 'no trae rocola-xp' $OSD/sistema.txt)" "1/1" "no se esperan los 15 minutos"
	mv /usr/lib/rocola-xp/x /usr/lib/rocola-xp/rocola-xp ;;
botonprueba)   # (la 59) el boton con un sistema en prueba: un apagado limpio no cuenta como arranque fallido; todo lo demas si
	OSD=/rocola/disco/rocola-os
	toca() { ROCOLA_BOTON_ESPERA=${1:-20} ROCOLA_BOTON_FUERZA=0 sh /etc/acpi/PWRF/00000080; }
	enprueba() { limpia; mkdir -p $OSD /rocola/datos; echo "${1:-2}" > $OSD/probando; }
	enprueba 2; lanza; sleep 5; toca; ok "$(cat $OSD/probando)/$(n SIGTERM)/$(n 'poweroff: -n$')" "1/1/1" "sana (late desde hace 5 s): 2 pasa a 1, se cierra con SIGTERM y se apaga"
	enprueba 1; lanza; sleep 5; toca; ok "$(cat $OSD/probando)" 0 "1 pasa a 0"
	enprueba 0; lanza; sleep 5; toca; ok "$(cat $OSD/probando)" 0 "0 se queda en 0"
	limpia; mkdir -p $OSD; lanza; sleep 5; toca; ok "$(si -e $OSD/probando)/$(n 'poweroff: -n$')" "no/1" "sin un sistema en prueba no se crea nada, y se apaga"
	enprueba 2; toca; ok "$(cat $OSD/probando)/$(n 'poweroff: -n$')" "2/1" "la rocola no llego a abrir: cuenta como siempre"
	enprueba 2; lanza; sleep 1; toca; ok "$(cat $OSD/probando)/$(n 'poweroff: -n$')" "2/1" "recien abierta (menos de 3 latidos): cuenta"
	enprueba 2; echo "para 3" > /tmp/falso.latido; lanza; sleep 20; toca; ok "$(cat $OSD/probando)/$(n 'poweroff: -n$')" "2/1" "la pantalla congelada (el ultimo latido, de hace mas de 15 s): cuenta"
	enprueba 2; echo no > /tmp/falso.latido; lanza; sleep 5; toca; ok "$(cat $OSD/probando)" 2 "colgada desde que se abrio: cuenta"
	enprueba 2; echo sordo > /tmp/falso.term; lanza; sleep 5; toca 2; ok "$(cat $OSD/probando)/$(n 'poweroff: -n$')" "2/1" "no se cerro al pedirselo (se corto): cuenta"
	enprueba 2; echo "134 0" > /tmp/falso.sale; lanza ROCOLA_ESPERAS="1 1 1 1"; hasta '[ -f /run/rocola-caidas-prueba ]' 40; rm -f /tmp/falso.sale; sleep 7; toca; ok "$(cat $OSD/probando)/$(n 'poweroff: -n$')" "2/1" "se cayo una vez en este encendido aunque ahora este en pie: cuenta"
	enprueba 2; lanza; : > /run/rocola-disco-revisar; sleep 5; toca; ok "$(cat $OSD/probando)/$(n 'poweroff: -n$')" "2/1" "con el disco «sin revisar» no se escribe en el"
	enprueba 'x y'; lanza; sleep 5; toca; ok "$(cat $OSD/probando)/$(n 'poweroff: -n$')" "x y/1" "con basura en el archivo no se toca (el initramfs la toma por 0) y se apaga"
	echo "  -- (24-12-2026) «Apagar» del celular: la rocola lanza el mismo guion, aparte (setsid), y ella se cierra: el mismo descuento"
	enprueba 2; echo 'if command -v setsid >/dev/null 2>&1; then setsid sh /etc/acpi/PWRF/00000080 >/dev/null 2>&1 & else sh /etc/acpi/PWRF/00000080 >/dev/null 2>&1 & fi' > /tmp/falso.manda
	lanza ROCOLA_BOTON_FUERZA=0; hasta '[ "$(n "poweroff: -n\$")" -ge 1 ]' 150; ok "$(cat $OSD/probando)/$(n SIGTERM)/$(n 'poweroff: -n$')" "1/1/1" "sana y apagada desde el celular: 2 pasa a 1"
	enprueba 2; echo no > /tmp/falso.latido; echo 'setsid sh /etc/acpi/PWRF/00000080 >/dev/null 2>&1 &' > /tmp/falso.manda; lanza ROCOLA_BOTON_FUERZA=0; hasta '[ "$(n "poweroff: -n\$")" -ge 1 ]' 150
	ok "$(cat $OSD/probando)/$(n 'poweroff: -n$')" "2/1" "sin haber latido: cuenta"
	enprueba 2; lanza; sleep 5; echo "basura" > /run/rocola-latido.b; killall -STOP rocola-xp; printf '%-31s\n' "zz yy" > /run/rocola-latido; killall -CONT rocola-xp; killall -KILL rocola; toca; ok "$(n 'poweroff: -n$')" 1 "un latido con basura: se apaga igual" ;;
reinicioprueba)   # (la 59, 24-12-2026) «Reiniciar» desde el celular, Ctrl+F3 o la madrugada con un sistema en prueba: con la rocola sana no cuenta como arranque fallido
	OSD=/rocola/disco/rocola-os
	enprueba() { limpia; mkdir -p $OSD /rocola/datos; echo "${1:-2}" > $OSD/probando; }
	# como RocolaOsActualizaMadrugada.PideReinicio: la nota y SIGUSR1 a si misma
	pide() { echo "pedido desde el telefono" > /run/rocola-reinicia-equipo-ya; killall -USR1 rocola-xp; }
	reinicio() { hasta '[ "$(n "reboot: -n\$")" -ge 1 ]' 200; }
	enprueba 2; lanza; sleep 5; pide; reinicio; bit; ok "$(cat $OSD/probando)/$(n SIGUSR1)/$(n SIGTERM)/$(n 'reboot: -n$')/$(n arranca)" "1/1/0/1/1" "sana: 2 pasa a 1, se cierra con SIGUSR1 (creditos y fila siguen) y reinicia una vez"
	enprueba 1; lanza; sleep 5; pide; reinicio; ok "$(cat $OSD/probando)" 0 "1 pasa a 0"
	enprueba 0; lanza; sleep 5; pide; reinicio; ok "$(cat $OSD/probando)" 0 "0 (el sistema nuevo ya puesto y esperando el reinicio) se queda en 0"
	limpia; mkdir -p $OSD; lanza; sleep 5; pide; reinicio; ok "$(si -e $OSD/probando)/$(n 'reboot: -n$')" "no/1" "sin un sistema en prueba no se crea nada, y se reinicia"
	enprueba 2; lanza; sleep 1; pide; reinicio; ok "$(cat $OSD/probando)/$(n 'reboot: -n$')" "2/1" "recien abierta (menos de 3 latidos): cuenta"
	enprueba 2; echo no > /tmp/falso.latido; lanza; sleep 5; pide; reinicio; ok "$(cat $OSD/probando)" 2 "sin haber latido: cuenta"
	enprueba 2; echo muere > /tmp/falso.usr1; lanza; sleep 5; pide; reinicio; ok "$(cat $OSD/probando)/$(n 'reboot: -n$')" "2/1" "no se cerro en orden (salio con 138): cuenta"
	enprueba 2; echo sordo > /tmp/falso.usr1; lanza; sleep 5; pide; hasta '[ "$(n "reboot: -n\$")" -ge 1 ]' 250; ok "$(cat $OSD/probando)/$(n 'reboot: -n$')" "2/1" "no se cerro al pedirselo (se corto a los 20 s): cuenta"
	enprueba 2; echo "134 0" > /tmp/falso.sale; lanza ROCOLA_ESPERAS="1 1 1 1"; hasta '[ -f /run/rocola-caidas-prueba ]' 40; rm -f /tmp/falso.sale; sleep 7; pide; reinicio; ok "$(cat $OSD/probando)" 2 "se cayo una vez en este encendido: cuenta"
	enprueba 2; lanza; : > /run/rocola-disco-revisar; sleep 5; pide; reinicio; ok "$(cat $OSD/probando)/$(n 'reboot: -n$')" "2/1" "con el disco «sin revisar» no se escribe en el, y se reinicia"
	enprueba 'x y'; lanza; sleep 5; pide; reinicio; ok "$(cat $OSD/probando)/$(n 'reboot: -n$')" "x y/1" "con basura en el archivo no se toca, y se reinicia" ;;
corteprueba)   # (la 59, 24-12-2026) un corte de luz con la rocola ya andando se perdona UNA vez por version del sistema; lo demas cuenta como siempre
	OSD=/rocola/disco/rocola-os; M="ROCOLA_MONTAJES=/tmp/montajes ROCOLA_PERDONA=6"
	echo "/dev/loop1 /rocola/datos ext4 rw 0 0" > /tmp/montajes
	enprueba() { limpia; mkdir -p $OSD /rocola/datos; echo "${1:-2}" > $OSD/probando; echo 59 > /etc/rocola-sistema-version; }
	perdonada() { cut -d' ' -f1 /rocola/datos/rocola_prueba_perdonada 2>/dev/null || echo no-hay; }
	enprueba 2; lanza $M; sleep 4; ok "$(cat $OSD/probando)" 2 "a los 4 s todavia cuenta"
	hasta '[ -f /run/rocola-prueba-perdonada ]' 60; sleep 2; bit; ok "$(cat $OSD/probando)/$(perdonada)/$(n 'este arranque no cuenta' /rocola/datos/rocola_actualizaciones.txt)" "1/59/1" "en pie y latiendo: 2 pasa a 1, queda apuntado que a la 59 ya se le perdono"
	ROCOLA_BOTON_FUERZA=0 sh /etc/acpi/PWRF/00000080; ok "$(cat $OSD/probando)/$(n 'poweroff: -n$')" "1/1" "y el boton no lo quita dos veces"
	echo "  -- el siguiente encendido de la misma version: ya no"
	killall -KILL rocola-xp 2>/dev/null; rm -rf /run/*; echo tty1 > /run/vt; echo 2 > $OSD/probando; : > /tmp/falso.log; lanza $M; sleep 14; ok "$(cat $OSD/probando)/$(si -f /run/rocola-prueba-perdonada)" "2/no" "una sola vez por version"
	echo "  -- otra version del sistema: otra vez una"
	enprueba 1; echo "58 2026-12-18 10:00" > /rocola/datos/rocola_prueba_perdonada; lanza $M; hasta '[ -f /run/rocola-prueba-perdonada ]' 60; sleep 2; ok "$(cat $OSD/probando)/$(perdonada)" "0/59" "1 pasa a 0"
	echo "  -- perdonada y despues se cae (o se cuelga) en ese mismo encendido: se le vuelve a sumar"
	enprueba 2; lanza $M ROCOLA_ESPERAS="1 1 1 1"; hasta '[ -f /run/rocola-prueba-perdonada ]' 60; sleep 2; a=$(cat $OSD/probando); echo 134 > /tmp/falso.cierra; hasta '[ "$(n arranca)" -ge 2 ]' 60; sleep 1
	ok "$a/$(cat $OSD/probando)/$(si -f /run/rocola-prueba-perdonada)/$(cat /run/rocola-caidas-prueba)" "1/2/no/1" "2 pasa a 1 y con la caida vuelve a 2"
	sleep 12; ok "$(cat $OSD/probando)" 2 "y ya no se perdona en ese encendido"
	enprueba 2; lanza $M ROCOLA_VIGILA_CADA=1 ROCOLA_CUELGUE=5 ROCOLA_ESPERAS="1 1 1 1"; hasta '[ -f /run/rocola-prueba-perdonada ]' 60; sleep 1; kill -STOP "$(xppid)"; hasta '[ "$(n arranca)" -ge 2 ]' 80; sleep 1
	ok "$(cat $OSD/probando)/$(cat /run/rocola-caidas-prueba)" "2/2" "lo mismo con un cuelgue"
	echo "  -- lo que nunca se perdona"
	enprueba 2; echo no > /tmp/falso.latido; lanza $M; sleep 14; ok "$(cat $OSD/probando)/$(perdonada)" "2/no-hay" "la que nunca latio"
	enprueba 2; echo "para 3" > /tmp/falso.latido; lanza $M ROCOLA_PERDONA=20; sleep 28; ok "$(cat $OSD/probando)/$(perdonada)" "2/no-hay" "la que latio al principio y se congelo"
	enprueba 2; lanza $M; : > /run/rocola-disco-revisar; sleep 14; ok "$(cat $OSD/probando)" 2 "con el disco «sin revisar» no se escribe en el"
	enprueba 2; lanza ROCOLA_PERDONA=6; sleep 14; ok "$(cat $OSD/probando)/$(perdonada)" "2/no-hay" "sin lo aprendido montado aparte (no quedaria apuntado): cuenta"
	enprueba 2; mkdir /rocola/datos/rocola_prueba_perdonada.n; lanza $M; sleep 14; ok "$(cat $OSD/probando)/$(si -f /run/rocola-prueba-perdonada)" "2/no" "si no se puede apuntar (los datos llenos): cuenta"
	limpia; mkdir -p $OSD /rocola/datos; echo 59 > /etc/rocola-sistema-version; lanza $M; sleep 14; ok "$(si -e $OSD/probando)/$(perdonada)" "no/no-hay" "sin un sistema en prueba no se escribe nada"
	rm -f /tmp/montajes ;;
paradaprueba)   # (la 59, 24-12-2026) un sistema en prueba que se queda PARADO al abrir se corta mucho antes de los 240 s; una rocola lenta que trabaja, no
	OSD=/rocola/disco/rocola-os
	sed -n '/^\t\tif \[ -f \/rocola\/disco\/rocola-os\/probando \]; then$/,/^\t\tfi$/p' /etc/init.d/S99rocola | sed 's/do sleep 10;/do sleep 1;/' > /tmp/s99.sh
	enprueba() { limpia; mkdir -p $OSD /rocola/datos; echo "${1:-1}" > $OSD/probando; echo 9 > /etc/rocola-sistema-version; echo "$2" > /tmp/falso.latido; printf 'nr_free_pages 1\npgpgin 1000\n' > /tmp/vmstat; }
	latidos() { _n=; { read -r _ _n _ < /run/rocola-latido; } 2>/dev/null; si "${_n:-0}" -gt 0; }
	# (/proc/vmstat es de toda la maquina: aqui, uno quieto; «lee» lo sube. El nucleo de la rocola no trae /proc/PID/io: el guion no puede depender de el)
	V="ROCOLA_VIGILA_CADA=1 ROCOLA_CUELGUE_PARADA=6 ROCOLA_CUELGUE_ARRANQUE=40 ROCOLA_ESPERAS=1 ROCOLA_VMSTAT=/tmp/vmstat"
	ok "$(grep -v '^[[:space:]]*#' /usr/bin/rocola | grep -c '/proc/[^ ]*/io["; ]')/$(grep -c '^pgpgin ' /proc/vmstat)" "0/1" "no se usa /proc/PID/io, y /proc/vmstat trae pgpgin"
	for m in quieta fondo; do
		enprueba 1 $m; t0=$(ahora_ms); sh /tmp/s99.sh; lanza $V; hasta '[ "$(n "reboot: -n\$")" -ge 1 ]' 300; t1=$(ahora_ms); [ $m = quieta ] && bit
		d=$(( (t1 - t0 + 500) / 1000 )); ok "$(n arranca)/$(n 'reboot: -n$')/$(( d < 30 ))/$(n 'el programa no aguanta: se colgo' $OSD/sistema.txt)/$(n 'sin hacer nada' /rocola/datos/rocola_actualizaciones.txt)" "2/1/1/1/2" "«$m»: dos cortes y se reinicia (a los $d s; sin esto, 80)"
	done
	for m in "gira 15" "lee 15" "disco 15" "tarda 15"; do
		enprueba 1 "$m"; lanza $V; sleep 21; [ "$(n arranca)" = 1 ] && [ "$(latidos)" = si ] || { log; bit; }; ok "$(n arranca)/$(n colgada /rocola/datos/rocola_actualizaciones.txt)/$(si -f /run/rocola-caidas-prueba)/$(latidos)" "1/0/no/si" "«$m»: lenta pero trabajando 15 s sin latir (mas del doble del tope): no se toca, y late"
	done
	echo "  -- fuera de la prueba, y ya confirmado: los 240 s de siempre"
	limpia; mkdir -p $OSD /rocola/datos; echo quieta > /tmp/falso.latido; lanza $V; sleep 20; ok "$(n arranca)/$(n colgada /rocola/datos/rocola_actualizaciones.txt)" "1/0" "sin \\rocola-os\\probando no se corta antes"
	enprueba 1 quieta; : > /run/rocola-confirmado; lanza $V; sleep 20; ok "$(n arranca)/$(n colgada /rocola/datos/rocola_actualizaciones.txt)" "1/0" "ya confirmado, tampoco"
	enprueba 1 quieta; rm -f /tmp/vmstat; lanza $V; sleep 20; ok "$(n arranca)/$(n colgada /rocola/datos/rocola_actualizaciones.txt)" "1/0" "sin poder saber cuanto se lee, tampoco" ;;
cadena)   # (la 59) los encendidos seguidos con los guiones de verdad: la cuenta de /init, S99rocola, el lanzador y el boton
	OSD=/rocola/disco/rocola-os
	{ echo 'reboot() { echo "init: reboot $*" >> /tmp/cadena; exit 7; }; umount() { :; }; sleep() { :; }; apunta() { echo "$*" >> "/disco$OS/sistema.txt"; }; OS=/rocola-os'
	  sed -n '/^P=\/disco\$OS\/probando; PRUEBA_N=$/,/^fi$/p; /^pon_arranque() {/p; /^if grep -q rocola.anterior \/proc\/cmdline; then$/,/^fi$/p' /init.sh; } > /tmp/init-p.sh
	sh -n /tmp/init-p.sh || echo "  MAL: la pieza de init"
	# (con su nombre propio, para poder quitar en cada encendido el vigilante del anterior: aqui el equipo no se apaga de verdad)
	{ echo '#!/bin/sh'; sed -n '/^\t\tif \[ -f \/rocola\/disco\/rocola-os\/probando \]; then$/,/^\t\tfi$/p' /etc/init.d/S99rocola | sed 's/do sleep 10;/do sleep 1;/'; } > /tmp/s99cadena; chmod 755 /tmp/s99cadena
	ln -sfn /rocola/disco /disco
	disco() { limpia; mkdir -p $OSD/a $OSD/b /rocola/datos/xp; echo 58 > $OSD/a/version; echo 59 > $OSD/b/version; echo 0 > $OSD/probando; printf 'set rocola_slot=b\nset rocola_otro=a\n' > $OSD/arranque.cfg; echo creditos=7 > /rocola/datos/xp/rocola_estado.txt; rm -f /tmp/cadena; }
	# un encendido: /run limpio; GRUB lee el slot; la cuenta de init; si no vuelve, S99rocola y el lanzador
	prende() { killall -KILL s99cadena 2>/dev/null; killall rocola 2>/dev/null; killall -KILL rocola-xp sleep 2>/dev/null; sleep 1; rm -rf /run/*; echo tty1 > /run/vt; : > /tmp/falso.log; SLOT=$(sed -n 's/^set rocola_slot=//p' $OSD/arranque.cfg); OTRO=a; [ "$SLOT" = a ] && OTRO=b
		SLOT=$SLOT OTRO=$OTRO sh /tmp/init-p.sh; r=$?; if [ $r = 7 ]; then echo "encendido slot=$SLOT: init vuelve al otro" >> /tmp/cadena; return 7; fi
		cat $OSD/$SLOT/version > /etc/rocola-sistema-version; /tmp/s99cadena; lanza "$@"; }
	cuenta() { cat $OSD/probando 2>/dev/null || echo NO-HAY; }
	echo "  -- la 59 se cae siempre"
	disco; echo "134 1" > /tmp/falso.sale; t0=$(ahora_ms); v=0
	while [ $v -lt 6 ]; do v=$((v + 1)); prende ROCOLA_ESPERAS="1 1 1 9" || continue; [ "$SLOT" = a ] && break; hasta '[ "$(n "reboot: -n\$")" -ge 1 ]' 200; echo "encendido $v slot=$SLOT probando=$(cuenta) reinicio=$(n 'reboot: -n$') estado=$(cat /rocola/datos/xp/rocola_estado.txt)" >> /tmp/cadena; done
	sed 's/^/    /' /tmp/cadena; sed 's/^/    sistema.txt: /' $OSD/sistema.txt
	ok "$v/$(n 'reinicio=1' /tmp/cadena)/$SLOT/$(cuenta)/$(cat $OSD/sistema-malas)/$(cat /rocola/datos/xp/rocola_estado.txt)" "4/2/a/NO-HAY/59/creditos=7" "dos encendidos malos que se reinician solos, al tercero vuelve y el cuarto ya es la 58; los creditos siguen"
	echo "  -- el boton cinco veces con la 59 sana, y luego se queda prendida"
	disco; l=; for v in 1 2 3 4 5; do prende; sleep 5; ROCOLA_BOTON_FUERZA=0 sh /etc/acpi/PWRF/00000080; l="$l$SLOT$(cuenta) "; done
	prende ROCOLA_CONFIRMA=4; hasta '[ ! -e /rocola/disco/rocola-os/probando ]' 150
	ok "$l$SLOT$(cuenta)/$(si -e $OSD/sistema-malas)" "b0 b0 b0 b0 b0 bNO-HAY/no" "nunca vuelve, y al quedarse prendida se confirma"
	echo "  -- mezcla: una caida en bucle, un boton sano y otra caida en bucle"
	disco; echo "134 1" > /tmp/falso.sale; prende ROCOLA_ESPERAS="1 1 1 9"; hasta '[ "$(n "reboot: -n\$")" -ge 1 ]' 200; l="$(cuenta) "
	rm -f /tmp/falso.sale; prende; sleep 5; ROCOLA_BOTON_FUERZA=0 sh /etc/acpi/PWRF/00000080; l="$l$(cuenta) "
	echo "134 1" > /tmp/falso.sale; prende ROCOLA_ESPERAS="1 1 1 9"; hasta '[ "$(n "reboot: -n\$")" -ge 1 ]' 200; l="$l$(cuenta) "
	prende; r=$?; ok "$l$r/$(sed -n 's/^set rocola_slot=//p' $OSD/arranque.cfg)" "1 1 2 7/a" "las dos malas cuentan y la sana no"
	echo "  -- la 59 se cae 3 veces y se queda: se confirma"
	disco; echo "134 1" > /tmp/falso.sale; prende ROCOLA_ESPERAS="1 1 1 1" ROCOLA_CONFIRMA=5; hasta '[ "$(n "sale con 134")" -ge 3 ]' 100; rm -f /tmp/falso.sale; hasta '[ ! -e /rocola/disco/rocola-os/probando ]' 150
	ok "$(cuenta)/$(n 'reboot: -n$')/$(n 'quedo bien' $OSD/sistema.txt)" "NO-HAY/0/1" "tres caidas pasajeras no la tumban"
	echo "  -- (24-12-2026) «Reiniciar» desde el celular cinco veces con la 59 sana"
	disco; l=; for v in 1 2 3 4 5; do prende; sleep 5; echo "pedido desde el telefono" > /run/rocola-reinicia-equipo-ya; killall -USR1 rocola-xp; hasta '[ "$(n "reboot: -n\$")" -ge 1 ]' 100; l="$l$SLOT$(cuenta) "; done
	prende; ok "$l$SLOT/$(si -e $OSD/sistema-malas)" "b0 b0 b0 b0 b0 b/no" "nunca vuelve (antes, al tercero)"
	echo "  -- la luz se va tres veces seguidas con la 59 ya andando (y sin andar): tres cortes la aguantan una vez"
	echo "/dev/loop1 /rocola/datos ext4 rw 0 0" > /tmp/montajes; corte() { killall -KILL rocola s99cadena rocola-xp sleep 2>/dev/null; }   # (como un corte: nadie se despide)
	disco; l=; for v in 1 2 3 4 5; do prende ROCOLA_MONTAJES=/tmp/montajes ROCOLA_PERDONA=6 || { l="${l}vuelve"; break; }; sleep 13; corte; l="$l$SLOT$(cuenta) "; done
	ok "$l" "b0 b1 b2 vuelve" "con la rocola andando: dos cortes ya no vuelven al anterior; al cuarto encendido, si"
	disco; l=; for v in 1 2 3 4 5; do prende ROCOLA_MONTAJES=/tmp/montajes ROCOLA_PERDONA=6 || { l="${l}vuelve"; break; }; sleep 3; corte; l="$l$SLOT$(cuenta) "; done
	ok "$l" "b1 b2 vuelve" "sin llegar a andar: como siempre, al tercero"
	disco; l=; prende ROCOLA_MONTAJES=/tmp/montajes ROCOLA_PERDONA=6; sleep 13; corte; l="$(cuenta) "; prende ROCOLA_MONTAJES=/tmp/montajes ROCOLA_PERDONA=6; sleep 3; corte; l="$l$(cuenta) "; prende ROCOLA_MONTAJES=/tmp/montajes ROCOLA_PERDONA=6 ROCOLA_CONFIRMA=8; hasta '[ ! -e /rocola/disco/rocola-os/probando ]' 150
	ok "$l$SLOT$(cuenta)/$(si -e $OSD/sistema-malas)" "0 1 bNO-HAY/no" "dos cortes y al tercero se queda prendida: se confirma"
	rm -f /tmp/montajes; killall -KILL s99cadena 2>/dev/null; rm -f /disco ;;
sinbuzon)   # (4-12-2026) el buzon se quito: S99rocola ya no lo arranca y borra UNA vez la llave que alguna rocola tuviera guardada
	ok "$(si -e /usr/bin/rocola-buzon)" no "rocola-buzon ya no esta en el sistema"
	ok "$(grep -c 'exec .*rocola-buzon' /etc/init.d/S99rocola)" 0 "S99rocola no tiene ninguna linea que lo ejecute"
	mkdir -p $XPD; printf 'llave-de-prueba\nprueba/buzon\n' > /rocola/datos/rocola_buzon.txt; cp /rocola/datos/rocola_buzon.txt $XPD/rocola_buzon.txt
	echo "una orden vieja" > /rocola/datos/rocola_buzon_hechas.txt; echo secreto > /rocola/datos/rocola_github.txt; echo secreto > $XPD/rocola_genius.txt
	grep '^[[:space:]]*rm -f /rocola/datos/rocola_buzon.txt' /etc/init.d/S99rocola > /tmp/s99-buzon.sh
	ok "$(wc -l < /tmp/s99-buzon.sh | tr -d ' ')" 1 "la linea que quita la llave del buzon esta en S99rocola"
	sh /tmp/s99-buzon.sh
	ok "$(si -e /rocola/datos/rocola_buzon.txt)/$(si -e $XPD/rocola_buzon.txt)/$(si -e /rocola/datos/rocola_buzon_hechas.txt)" "no/no/no" "se borran la llave del buzon (en los datos y en los de rocola-xp) y su cuaderno"
	ok "$(si -s /rocola/datos/rocola_github.txt)/$(si -s $XPD/rocola_genius.txt)" "si/si" "la llave de GitHub (rocola-actualiza) y la de Genius se quedan"
	sh /tmp/s99-buzon.sh; ok "$?" 0 "sin llave que quitar no falla ni hace nada" ;;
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
	ok "$(sed 's/^[0-9-]* [0-9:]* //' /run/rocola-modo-seguro 2>/dev/null)" "4 caidas seguidas" "y /run/rocola-modo-seguro dice cuantas caidas (para que la memoria USB lo guarde)"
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
	printf '2026-12-05 21:40\n' > /run/rocola-hora-mano   # (la 59, punto 34) la hora se habia puesto a mano antes de que llegara internet
	s99_arranca ROCOLA_HORA_INICIO=0 ROCOLA_HORA_CADA=1; hasta '[ -f /run/rocola-hora ]' 100; pasan 3; log | grep 'ntpd'
	ok "$(n 'ntpd: llamada')/$(si -f /run/rocola-hora)" "3/si" "3 intentos, la marca de la hora y se acabo el bucle (ninguno despues de salir bien). (El hwclock -w -l que sigue lo toma el applet de BusyBox, no un programa falso: no se ve aqui)"
	ok "$(si -e /run/rocola-hora-mano)" no "(la 59, punto 34) y quita la marca de la hora puesta a mano (Ctrl+F3 ya no dice «se puso a mano»)"
	ok "$(n 'pool.ntp.org')" 3 "con el mismo servidor que rocola-actualiza"
	ok "$(grep -v "\[gc\]" /rocola/datos/rocola_actualizaciones.txt 2>/dev/null | wc -l)" 0 "y no escribe en ninguna bitacora (el renglon de [gc] es del lanzador, de cada encendido)"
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
usb)   # (la 68) la espera de una memoria USB puesta al prender, con un /sys fingido: cada aparato es un directorio como el de usb-storage
	discos_falso; datos_xp
	U=/sys/bus/usb/drivers/usb-storage
	# aparato N TIPO: un aparato N que ya contesto (TIPO 0 = disco, 5 = lector de CD; sin TIPO, aun no contesta)
	aparato() { d=$U/$1:1.0/host$1/target$1:0:0/$1:0:0:0; mkdir -p $d; [ -z "$2" ] || echo $2 > $d/type; }
	disco() { d=$U/$1:1.0/host$1/target$1:0:0/$1:0:0:0/block/sdz; mkdir -p $d/sdz1; echo 1000 > $d/size; : > $d/sdz1/partition; }
	# corre: S99rocola de verdad; deja en ms lo que tardo de «S99rocola empieza» a «rocola-discos acabo»
	corre() {
		rm -f /run/rocola-arranque.txt /tmp/falso.log /tmp/falso.discos.n; echo siempre > /tmp/falso.discos
		s99_arranca; hasta '[ "$(n arranca)" -ge 1 ]' 50
		ms=$(awk '/S99rocola empieza/ {a = $1} /rocola-discos acabo/ {b = $1} END {printf "%d", (b - a) * 1000}' /run/rocola-arranque.txt)
		echo "    tardo $ms ms"; killall rocola rocola-xp 2>/dev/null; sleep 1; rm -rf /sys/bus
	}
	corre; ok "$(si $ms -lt 250)" si "sin nada USB no se espera"
	aparato 1 5; corre; ok "$(si $ms -lt 250)" si "un CD USB (o un modem que se presenta como CD) no alarga el encendido"
	aparato 1 0; corre; ok "$(si $ms -ge 3000 -a $ms -le 4500)" si "un disco que contesto y nunca da su disco: se espera el tope (3 s) y sigue"
	aparato 1 14; ( sleep 1; disco 1 ) & corre
	ok "$(si $ms -ge 900 -a $ms -le 2500)" si "una memoria que se presenta con otro tipo de disco (14): tambien se espera"
	aparato 1; ( sleep 1; echo 0 > $U/1:1.0/host1/target1:0:0/1:0:0:0/type; disco 1 ) & corre
	ok "$(si $ms -ge 900 -a $ms -le 2500)" si "una memoria que tarda 1 s en dar su disco: se espera hasta que sale"
	aparato 1 5; aparato 2 0; ( sleep 1; disco 2 ) & corre
	ok "$(si $ms -ge 900 -a $ms -le 2500)" si "un CD junto a una memoria pendiente: se espera a la memoria"
	rm -rf /sys/bus /usr/bin/rocola-discos ;;
horas)   # (la 68) las horas del encendido: el filtro del dmesg de equipo_sistema, con renglones como los que escribe el nucleo del bar
	cat > /usr/bin/dmesg <<'FIN'
#!/bin/sh
cat <<'L'
[    0.950000] usb 3-2: new high-speed USB device number 2 using ehci-pci
[    1.000000] usb 5-1.4: new full-speed USB device number 3 using xhci_hcd
[    1.100000] usb-storage 3-1:1.0: USB Mass Storage device detected
[    1.200000] snd_hda_intel 0000:00:01.1: enabling device (0000 -> 0002)
[    1.300000] [drm] radeon kernel modesetting enabled.
[    1.400000] un renglon que no dice nada del encendido
L
FIN
	chmod 755 /usr/bin/dmesg
	l=$(grep 'dmesg 2>/dev/null | grep -iE' /usr/bin/rocola); l=${l%;;*}; eval "$l" > /tmp/horas.txt; sed 's/^/    /' /tmp/horas.txt
	ok "$(n 'new high-speed USB device' /tmp/horas.txt)/$(n 'new full-speed' /tmp/horas.txt)" "1/1" "dice cuando se reconocio cada aparato USB (el SU-1, una memoria)"
	ok "$(n 'USB Mass Storage' /tmp/horas.txt)/$(n 'snd_hda_intel' /tmp/horas.txt)/$(n 'radeon' /tmp/horas.txt)" "1/1/1" "y la memoria, el sonido de la placa y la Radeon"
	ok "$(n 'no dice nada' /tmp/horas.txt)" 0 "lo demas no entra"
	rm -f /usr/bin/dmesg ;;
equipo)   # (2-12-2026, U1) lo que el lanzador le da a la rocola para «Reabrir la rocola ahora» y «instalar el sistema nuevo de madrugada»
	echo "  -- el lanzador le dice a rocola-xp que la vigila (ROCOLA_LANZADOR=1): sin eso, sus botones de reabrir y de reiniciar van en gris"
	lanza; sleep 3
	ok "$(tr '\n' ' ' < /tmp/falso.lanzador | sed 's/ $//')" "1" "la rocola se abre con ROCOLA_LANZADOR=1"
	echo "  -- (la 53, I, Q4) la cache de sombreadores de Mesa va a los datos de la rocola (dura entre encendidos), con tope; la carpeta se crea"
	ok "$(sed 's/ $//' /tmp/falso.mesa | tail -1)" "/rocola/datos/xp/mesa-cache 32M" "MESA_SHADER_CACHE_DIR y MESA_SHADER_CACHE_MAX_SIZE puestos"
	ok "$(si -d /rocola/datos/xp/mesa-cache)" si "la carpeta de la cache existe"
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
sana)   # (7-12-2026, version 53) con la rocola sana el vigilante NO hace nada: lee la memoria de verdad, ve latir a la rocola y lo apunta en /run
	lanza ROCOLA_VIGILA_CADA=1 ROCOLA_CUELGUE=6; sleep 3
	p=$(xppid); l=$(pidof rocola | tr ' ' '\n' | sort -n | head -1)
	# (bajarlo a -1000 pide CAP_SYS_RESOURCE: la rocola corre como root con todo; una maquina de pruebas en un contenedor puede no tenerlo)
	if ( echo -1000 > /proc/self/oom_score_adj ) 2>/dev/null; then baja=-1000; else baja=0; echo "  (esta maquina no deja bajar oom_score_adj -sin CAP_SYS_RESOURCE-: el lanzador queda en 0)"; fi
	ok "$(adj "$l")/$(adj "$p")" "$baja/1000" "el lanzador (y su vigilante) con oom_score_adj -1000; rocola-xp con 1000 (la primera que corta el nucleo)"
	ok "$(cut -d' ' -f1 /run/rocola-latido)" "$p" "rocola-xp late: /run/rocola-latido lleva su PID"
	a1=$(cut -d' ' -f2 /run/rocola-latido); sleep 14; a2=$(cut -d' ' -f2 /run/rocola-latido)
	ok "$(si "$a2" -gt "$a1")" si "y el numero avanza"
	ok "$(n arranca)/$(n SIGUSR1)/$(n SIGTERM)/$(xppid)" "1/0/0/$p" "17 s (el cuelgue se juzga a los 6): la misma rocola, sin tocarla"
	ok "$(grep 'memoria\|colgada' /rocola/datos/rocola_actualizaciones.txt | grep -cv '\[gc\]')" 0 "nada en la bitacora"   # (la 67: el renglon [gc] de fabrica no cuenta)
	ok "$(sed -n 's/^nivel=//p' /run/rocola-vigilante.txt)/$(sed -n 's/^reaperturas_por_memoria=//p' /run/rocola-vigilante.txt)/$(sed -n 's/^cortes_por_cuelgue=//p' /run/rocola-vigilante.txt)" "normal/0/0" "/run/rocola-vigilante.txt: nivel normal, cero reaperturas y cero cortes"
	ok "$(sed -n 's/^latido_hace_s=//p' /run/rocola-vigilante.txt | awk '{print ($1 <= 2)}')" 1 "y el ultimo latido, de hace un momento"
	echo "  -- el importador va con oom_score_adj 0 (no hereda el -1000 del lanzador)"
	limpia; datos_xp; echo "0 4" > /tmp/falso.importa; lanza; sleep 2
	ok "$(for q in $(pidof rocola-xp); do adj $q; done)" 0 "mientras trae lo de XP" ;;
memoria)   # (7-12-2026, version 53) LA MEMORIA QUE SE ACABA (fingida en /tmp/meminfo; la rocola falsa ocupa 30 MB): cada nivel y lo que hace
	echo 30 > /tmp/falso.come; mem 2000
	lanza $VIG ROCOLA_REABRE_ENTRE=8 ROCOLA_CRITICA_TOPE=14; sleep 4   # (8 s entre reaperturas: la rocola falsa no reescribe rocola-vivo.txt)
	ok "$(sed -n 's/^rocola_xp_mb=//p' /run/rocola-vigilante.txt | awk '{print ($1 >= 30)}')/$(sed -n 's/^memoria_libre_mb=//p' /run/rocola-vigilante.txt)" "1/2000" "lee lo que ocupa rocola-xp (VmRSS) y lo libre (MemAvailable)"
	echo "  -- aviso (700 MB libres): solo se apunta, una vez"
	mem 700; sleep 5
	ok "$(n 'memoria: aviso (700 MB libres de 2442 MB, rocola-xp' /rocola/datos/rocola_actualizaciones.txt)/$(n arranca)" "1/1" "en la bitacora, y la rocola sigue"
	echo "  -- alta (450 MB): sin rocola-vivo.txt (sin Rocola OS) o con alguien usandola, espera"
	mem 450; sleep 4; vivo libre=0 suena=1 pos_s=30 dur_s=200 cola=2 ultimo_boton_min=0 "actualizado=$(date +%s)"; sleep 4
	ok "$(n 'memoria: alta' /rocola/datos/rocola_actualizaciones.txt)/$(n arranca)/$(n SIGUSR1)" "1/1/0" "apuntada; la rocola no se toca"
	echo "  -- libre: se reabre conservando creditos, cola y lo que suena (SIGUSR1 y la marca del reinicio; nunca SIGTERM)"
	vivo libre=1 suena=0 cola=0 creditos=0 ultimo_boton_min=12 "actualizado=$(date +%s)"; hasta '[ "$(n arranca)" -ge 2 ]' 50; sleep 2; bit | tail -3
	ok "$(n SIGUSR1)/$(n SIGTERM)/$(n arranca)" "1/0/2" "cerrada en orden y abierta otra vez"
	ok "$(n 'memoria alta (450 MB libres de 2442 MB, rocola-xp [0-9]* MB; la rocola esta libre): se reabre la rocola conservando' /rocola/datos/rocola_actualizaciones.txt)/$(n 'se cerro para reiniciarse (vigilante: memoria alta' /rocola/datos/rocola_actualizaciones.txt)/$(n 'se cayo' /rocola/datos/rocola_actualizaciones.txt)" "1/1/0" "en la bitacora con la memoria y el motivo; no es una caida"
	ok "$(sed -n 's/^reaperturas_por_memoria=//p' /run/rocola-vigilante.txt)" 1 "y en /run/rocola-vigilante.txt"
	echo "  -- critica (250 MB) con una cancion a la mitad: espera; cuando la siguiente acaba de empezar, se reabre"
	mem 250; vivo libre=0 suena=1 pos_s=100 cola=1 ultimo_boton_min=0 "actualizado=$(date +%s)"; sleep 4
	ok "$(n arranca)" 2 "a la mitad de la cancion no se corta"
	vivo libre=0 suena=1 pos_s=1 cola=0 ultimo_boton_min=0 "actualizado=$(date +%s)"; hasta '[ "$(n arranca)" -ge 3 ]' 60
	ok "$(n 'memoria critica (250 MB libres.*la cancion acaba de empezar' /rocola/datos/rocola_actualizaciones.txt)/$(n arranca)" "1/3" "entre canciones (aunque alguien la use)"
	echo "  -- critica sin momento entre canciones: a los ROCOLA_CRITICA_TOPE s (aqui 14; en la rocola 10 min), ya"
	vivo libre=0 suena=1 pos_s=100 cola=1 ultimo_boton_min=0 "actualizado=$(date +%s)"; t0=$(ahora_ms); sleep 8
	ok "$(n arranca)" 3 "a los 8 s, todavia no"
	hasta '[ "$(n arranca)" -ge 4 ]' 60; t1=$(ahora_ms)
	ok "$(n '[0-9]* s esperando un momento entre canciones' /rocola/datos/rocola_actualizaciones.txt)/$(n arranca)/$(( (t1 - t0) / 1000 >= 12 ))" "1/4/1" "a los 14 s, se reabre"
	echo "  -- vuelve a haber memoria: se apunta una vez (tras 6 lecturas, con margen)"
	mem 2000; sleep 9
	ok "$(n 'memoria: vuelve a normal' /rocola/datos/rocola_actualizaciones.txt)/$(sed -n 's/^nivel=//p' /run/rocola-vigilante.txt)" "1/normal" "en la bitacora y en /run"
	ok "$(n arranca)/$(n 'no se cerro en' /rocola/datos/rocola_actualizaciones.txt)" "4/0" "y ya no se reabre (ni se corto ninguna: cada una se cerro en orden)"
	echo "  -- al borde (150 MB) con musica: YA; la rocola que no se cierra en orden en 10 s se corta (SIGKILL)"
	limpia; echo 30 > /tmp/falso.come; echo sordo > /tmp/falso.usr1; mem 2000; lanza $VIG; sleep 3
	vivo libre=0 suena=1 pos_s=100 cola=3 ultimo_boton_min=0 "actualizado=$(date +%s)"; mem 150; t0=$(ahora_ms)
	hasta '[ "$(n "no se cerro en 10 s" /rocola/datos/rocola_actualizaciones.txt)" -ge 1 ]' 100; t1=$(ahora_ms); mem 2000
	hasta '[ "$(n arranca)" -ge 2 ]' 30; bit | tail -3
	ok "$(n 'memoria al borde (150 MB libres.*al borde: ya): se reabre' /rocola/datos/rocola_actualizaciones.txt)/$(n arranca)/$(n SIGTERM)" "1/2/0" "reabierta aunque sonaba, sin SIGTERM"
	ok "$(( (t1 - t0 + 500) / 1000 ))" "$(( (t1 - t0 + 500) / 1000 >= 11 && (t1 - t0 + 500) / 1000 <= 14 ? (t1 - t0 + 500) / 1000 : -1 ))" "segundos desde que falto la memoria hasta cortarla (2 lecturas y 10 s de cierre en orden: de 11 a 14)"
	echo "  -- al borde con rocola-xp chica (se la come otro): a los ROCOLA_OTRO_TRAS s (aqui 3) se corta el de mas oom_score, uno por minuto"
	echo "     (con ROCOLA_OTRO_MIN=0: aqui los que se comen la memoria son dos sleep de 1 MB; en la rocola, solo los de 32 MB o mas)"
	limpia; echo 30 > /tmp/falso.come; mem 2000; lanza $VIG ROCOLA_MEM_XP_BORDE=500 ROCOLA_OTRO_TRAS=3 ROCOLA_OTRO_MIN=0; sleep 3
	sleep 600 & v1=$!; echo 900 > /proc/$v1/oom_score_adj; sleep 600 & v2=$!; echo 800 > /proc/$v2/oom_score_adj
	mem 150; hasta '[ "$(n "y no es rocola-xp" /rocola/datos/rocola_actualizaciones.txt)" -ge 1 ]' 40; sleep 4; bit | tail -2
	ok "$(si -d /proc/$v1)/$(si -d /proc/$v2)/$(n arranca)" "no/si/1" "cortado el de 900 (no el de 800, ni rocola-xp, ni los protegidos)"
	ok "$(n 'y no es rocola-xp: se corta «sleep» (PID '"$v1" /rocola/datos/rocola_actualizaciones.txt)" 1 "en la bitacora, con su nombre y su PID"
	mem 2000; kill $v2 2>/dev/null
	echo "  -- lo mismo con el minimo de fabrica (32 MB): los de 1 MB no se cortan (no liberarian nada), y nunca el lanzador ni su vigilante"
	limpia; echo 30 > /tmp/falso.come; mem 2000; lanza $VIG ROCOLA_MEM_XP_BORDE=500 ROCOLA_OTRO_TRAS=3; sleep 3
	sleep 600 & v1=$!; echo 900 > /proc/$v1/oom_score_adj; l=$(pidof rocola | tr ' ' '
' | sort -n | head -1)
	mem 150; sleep 10; s1=$(sed -n 's/^segundos_encendido=//p' /run/rocola-vigilante.txt); sleep 3; s2=$(sed -n 's/^segundos_encendido=//p' /run/rocola-vigilante.txt)
	ok "$(si -d /proc/$v1)/$(n 'y no es rocola-xp' /rocola/datos/rocola_actualizaciones.txt)/$(si -d /proc/$l)/$(si "$s2" -gt "$s1")/$(n arranca)" "si/0/si/si/1" "nadie cortado: ni el sleep de 1 MB, ni el lanzador, ni su vigilante (sigue mirando), ni rocola-xp"
	mem 2000; kill $v1 2>/dev/null ;;
cuelgue)   # (7-12-2026, version 53) ROCOLA-XP COLGADA (viva pero sin latir): SIGKILL y se vuelve a abrir; no es una caida
	echo "para 2" > /tmp/falso.latido
	lanza ROCOLA_VIGILA_CADA=1 ROCOLA_CUELGUE=5 ROCOLA_ESPERAS="1 1 1 1"; sleep 1; rm -f /tmp/falso.latido   # (la rocola falsa lo lee al abrirse)
	hasta '[ "$(n arranca)" -ge 2 ]' 80; sleep 2; bit
	ok "$(n 'rocola-xp colgada (lleva [5-7] s sin latir; estado S' /rocola/datos/rocola_actualizaciones.txt)/$(n SIGUSR1)/$(n SIGTERM)/$(n 'se cayo' /rocola/datos/rocola_actualizaciones.txt)" "1/0/0/0" "deja de latir a los 2 s: a los 5 s sin latir se corta (SIGKILL) y no cuenta como caida"
	ok "$(sed -n 's/^cortes_por_cuelgue=//p' /run/rocola-vigilante.txt)" 1 "y /run/rocola-vigilante.txt lo cuenta"
	sleep 8; ok "$(n arranca)" 2 "la nueva late: no se vuelve a cortar"
	echo "  -- SIGSTOP a la rocola (congelada de verdad): se corta igual"
	p=$(xppid); kill -STOP "$p"; hasta '[ "$(n arranca)" -ge 3 ]' 60
	ok "$(n 'colgada (lleva [5-7] s sin latir; estado T' /rocola/datos/rocola_actualizaciones.txt)/$(si -d /proc/$p)" "1/no" "parada (estado T): cortada"
	echo "  -- tres cortes en 30 minutos: la siguiente apertura va sin Rocola OS (como las caidas en bucle)"
	p=$(xppid); kill -STOP "$p"; hasta '[ "$(n arranca)" -ge 4 ]' 60; sleep 3
	ok "$(oses)" "1 1 1 -" "las tres primeras con Rocola OS, la cuarta sin ella"
	ok "$(n 'arranque seguro: 3 cuelgues en 30 minutos' /rocola/datos/rocola_actualizaciones.txt)" 1 "en la bitacora"
	echo "  -- recien abierta y sin empezar a latir: se corta a los ROCOLA_CUELGUE_ARRANQUE s (aqui 4); dos veces seguidas y ya no"
	limpia; echo no > /tmp/falso.latido
	lanza ROCOLA_VIGILA_CADA=1 ROCOLA_CUELGUE=5 ROCOLA_CUELGUE_ARRANQUE=4 ROCOLA_ESPERAS="1 1 1 1"; sleep 22; bit
	ok "$(n 'abierta hace [4-6] s y no empezo a latir' /rocola/datos/rocola_actualizaciones.txt)/$(n 'ya no se corta por eso' /rocola/datos/rocola_actualizaciones.txt)/$(n arranca)" "2/1/3" "dos cortes y la tercera se queda (un rocola-xp que no sabe latir no se corta sin fin)"
	echo "  -- el lanzador parado (rocola-sonido lo para mientras suena su prueba): lo que no vio no lo juzga"
	limpia; lanza ROCOLA_VIGILA_CADA=1 ROCOLA_CUELGUE=5 ROCOLA_ESPERAS="1 1 1 1"; sleep 3
	echo "para 4" > /tmp/falso.latido; echo 0 > /tmp/falso.cierra; hasta '[ "$(n arranca)" -ge 2 ]' 30; sleep 1
	killall -STOP rocola; sleep 20; killall -CONT rocola; t0=$(ahora_ms)
	hasta '[ "$(n "colgada" /rocola/datos/rocola_actualizaciones.txt)" -ge 1 ]' 60; t1=$(ahora_ms)
	ok "$(( (t1 - t0) / 1000 >= 4 ))" 1 "al seguir no la corta al momento (sin latir desde hace 17 s, pero el vigilante no lo vio): espera sus 5 s"
	rm -f /tmp/falso.latido ;;
cuelguemem)   # (la 55, K6) UN CUELGUE CON LA MEMORIA AL BORDE (critica o peor) SE VUELVE A ABRIR Y QUEDA EN LA BITACORA, PERO NO CUENTA PARA EL ARRANQUE SEGURO
	echo "  -- tres cortes por cuelgue con la memoria critica (250 MB libres): ninguno cuenta, la cuarta apertura sigue con Rocola OS"
	mem 250; echo "para 2" > /tmp/falso.latido
	lanza $VIG ROCOLA_CUELGUE=5 ROCOLA_ESPERAS="1 1 1 1"; sleep 1; rm -f /tmp/falso.latido
	hasta '[ "$(n arranca)" -ge 2 ]' 80
	p=$(xppid); kill -STOP "$p"; hasta '[ "$(n arranca)" -ge 3 ]' 60
	p=$(xppid); kill -STOP "$p"; hasta '[ "$(n arranca)" -ge 4 ]' 60; sleep 3; bit
	ok "$(oses)" "1 1 1 1" "las cuatro aperturas con Rocola OS"
	ok "$(n 'arranque seguro: ' /rocola/datos/rocola_actualizaciones.txt)/$(si -e /run/rocola-modo-seguro)" "0/no" "no entro al arranque seguro"
	ok "$(n 'cuelgue con la memoria al borde' /rocola/datos/rocola_actualizaciones.txt)" 3 "cada corte dice en la bitacora que fue con la memoria al borde"
	ok "$(n 'colgada (' /rocola/datos/rocola_actualizaciones.txt)" 3 "y los tres cortes siguen apuntados (se reabrio cada vez)"
	echo "  -- tres cortes por cuelgue con la memoria sana: como hoy, entra al arranque seguro"
	limpia; mem 2000; echo "para 2" > /tmp/falso.latido
	lanza $VIG ROCOLA_CUELGUE=5 ROCOLA_ESPERAS="1 1 1 1"; sleep 1; rm -f /tmp/falso.latido
	hasta '[ "$(n arranca)" -ge 2 ]' 80
	p=$(xppid); kill -STOP "$p"; hasta '[ "$(n arranca)" -ge 3 ]' 60
	p=$(xppid); kill -STOP "$p"; hasta '[ "$(n arranca)" -ge 4 ]' 60; sleep 3; bit
	ok "$(oses)" "1 1 1 -" "las tres primeras con Rocola OS, la cuarta sin ella"
	ok "$(n 'arranque seguro: 3 cuelgues en 30 minutos' /rocola/datos/rocola_actualizaciones.txt)/$(n 'cuelgue con la memoria al borde' /rocola/datos/rocola_actualizaciones.txt)" "1/0" "entra al seguro y no dice nada de memoria"
	;;
vivoviejo)   # (53, K1) EL VIGILANTE NO SE FIA DE UN rocola-vivo.txt VIEJO, y la rocola que se abre lo borra
	echo 30 > /tmp/falso.come; mem 2000
	lanza $VIG ROCOLA_REABRE_ENTRE=8; sleep 3
	echo "  -- alta (450 MB) con un archivo que dice «libre» pero es de hace 5 minutos (arranque seguro, otra rocola, una que se colgo): no se toca"
	mem 450; vivo libre=1 suena=0 cola=0 ultimo_boton_min=12 "actualizado=$(( $(date +%s) - 300 ))"; sleep 9
	ok "$(n arranca)/$(n SIGUSR1)/$(n 'memoria alta (450' /rocola/datos/rocola_actualizaciones.txt)" "1/0/0" "con el archivo viejo no hay «buen momento»: no se reabre (en la bitacora solo el aviso de nivel)"
	echo "  -- el reloj salto hacia atras (el archivo es «del futuro»): tampoco"
	vivo libre=1 suena=0 cola=0 ultimo_boton_min=12 "actualizado=$(( $(date +%s) + 500 ))"; sleep 9
	ok "$(n arranca)/$(n SIGUSR1)" "1/0" "un archivo con la hora de adelante tampoco vale"
	echo "  -- sin actualizado= (de otra version): no vale"
	vivo libre=1 suena=0 cola=0 ultimo_boton_min=12; sleep 9
	ok "$(n arranca)/$(n SIGUSR1)" "1/0" "sin hora, nada"
	echo "  -- el mismo archivo fresco: se reabre"
	vivo libre=1 suena=0 cola=0 ultimo_boton_min=12 "actualizado=$(date +%s)"; hasta '[ "$(n arranca)" -ge 2 ]' 60
	ok "$(n arranca)/$(n SIGUSR1)" "2/1" "con el archivo de hace un momento y libre=1, si"
	ok "$(si -e /run/rocola-vivo.txt)" no "y la rocola nueva se abre sin el archivo de la anterior (lo borra el lanzador antes de abrirla)"
	echo "  -- la cancion que va a mitad con un archivo viejo que dice «acaba de empezar» (critica): no se corta"
	mem 250; vivo libre=0 suena=1 pos_s=1 cola=1 ultimo_boton_min=0 "actualizado=$(( $(date +%s) - 120 ))"; sleep 12
	ok "$(n arranca)" 2 "critica con un archivo de hace 2 minutos: espera"
	mem 2000 ;;
gobernador)   # (la 55, SF6 y SF3) cpu_gobernador= y mesa_glthread= de rocola_os.txt: el lanzador los aplica al abrir la rocola (con un /sys fingido) y la bitacora dice cual quedo
	mkdir -p $XPD; for c in 0 1; do mkdir -p /tmp/cpu/cpu$c/cpufreq; echo performance > /tmp/cpu/cpu$c/cpufreq/scaling_governor; echo "performance schedutil ondemand" > /tmp/cpu/cpu$c/cpufreq/scaling_available_governors; done
	: > /tmp/cpu/cpufreq-no-es-un-nucleo
	lanza ROCOLA_SYS_CPU=/tmp/cpu; sleep 3; sleep 1
	ok "$(cat /tmp/cpu/cpu0/cpufreq/scaling_governor)/$(cat /tmp/cpu/cpu1/cpufreq/scaling_governor)" "performance/performance" "sin la clave se queda como hoy: performance"
	ok "$(n '\[cpu\]\|\[mesa\]' /rocola/datos/rocola_actualizaciones.txt)" 0 "sin las claves el lanzador no apunta nada de esto (el [equipo] dice el gobernador que hay)"
	ok "$(cat /tmp/falso.glthread)" "-" "sin la clave, mesa_glthread no se pone"
	killall rocola rocola-xp 2>/dev/null; sleep 1; rm -f /tmp/falso.glthread
	printf 'cpu_gobernador=schedutil\r\nmesa_glthread=1\r\n' > $XPD/rocola_os.txt
	lanza ROCOLA_SYS_CPU=/tmp/cpu; sleep 3; sleep 1
	ok "$(cat /tmp/cpu/cpu0/cpufreq/scaling_governor)/$(cat /tmp/cpu/cpu1/cpufreq/scaling_governor)" "schedutil/schedutil" "cpu_gobernador=schedutil se aplica a cada nucleo"
	hasta '[ "$(n "gobernador del procesador: schedutil" /rocola/datos/rocola_actualizaciones.txt)" -ge 1 ]' 50
	ok "$(n 'gobernador del procesador: schedutil (antes performance); 2 nucleo' /rocola/datos/rocola_actualizaciones.txt)" 1 "la bitacora dice cual quedo, el de antes y cuantos nucleos"
	ok "$(cat /tmp/falso.glthread)" "true" "mesa_glthread=1 pone mesa_glthread=true a la rocola"
	killall rocola rocola-xp 2>/dev/null; sleep 1
	printf 'cpu_gobernador=powersave\n' > $XPD/rocola_os.txt
	lanza ROCOLA_SYS_CPU=/tmp/cpu; sleep 3; sleep 1
	ok "$(cat /tmp/cpu/cpu0/cpufreq/scaling_governor)" "schedutil" "un nombre que no es de los tres se ignora y se deja como esta"
	hasta '[ "$(n "no es uno de performance" /rocola/datos/rocola_actualizaciones.txt)" -ge 1 ]' 50
	ok "$(si "$(n 'no es uno de performance' /rocola/datos/rocola_actualizaciones.txt)" -ge 1)" si "y la bitacora lo dice"
	killall rocola rocola-xp 2>/dev/null; sleep 1
	printf 'cpu_gobernador=ondemand\n' > $XPD/rocola_os.txt; echo "performance schedutil" > /tmp/cpu/cpu0/cpufreq/scaling_available_governors
	lanza ROCOLA_SYS_CPU=/tmp/cpu; sleep 3; sleep 1
	ok "$(cat /tmp/cpu/cpu0/cpufreq/scaling_governor)" "schedutil" "un gobernador que el nucleo no tiene se deja como esta"
	hasta '[ "$(n "no tiene el gobernador ondemand" /rocola/datos/rocola_actualizaciones.txt)" -ge 1 ]' 50
	ok "$(si "$(n 'no tiene el gobernador ondemand' /rocola/datos/rocola_actualizaciones.txt)" -ge 1)" si "y la bitacora dice cuales tiene"
	killall rocola rocola-xp 2>/dev/null; sleep 1
	rm -rf /tmp/cpu; lanza ROCOLA_SYS_CPU=/tmp/cpu; sleep 3; sleep 1
	printf 'cpu_gobernador=schedutil\n' > $XPD/rocola_os.txt
	lanza ROCOLA_SYS_CPU=/tmp/cpu; sleep 3; sleep 1
	hasta '[ "$(n "sin cpufreq" /rocola/datos/rocola_actualizaciones.txt)" -ge 1 ]' 50
	ok "$(si "$(n 'sin cpufreq' /rocola/datos/rocola_actualizaciones.txt)" -ge 1)" si "sin cpufreq no pasa nada y, con la clave puesta, la bitacora lo dice" ;;
radeonhilo)   # (la 69) radeon_hilo= de rocola_os.txt: de fabrica RADEON_THREAD=0 (la pantalla manda ella las ordenes de la tarjeta); con 1, si o true, como antes. Y lo demas no se mueve
	mkdir -p $XPD
	rh() { killall rocola rocola-xp 2>/dev/null; sleep 1; rm -f /tmp/falso.radeon /tmp/falso.gc /tmp/falso.glthread /tmp/falso.mesa /tmp/falso.os; lanza; hasta '[ -s /tmp/falso.mesa ]' 100; sleep 1; }
	rm -f $XPD/rocola_os.txt; rh
	ok "$(cat /tmp/falso.radeon)" 0 "sin rocola_os.txt: RADEON_THREAD=0"
	ok "$(cat /tmp/falso.gc)/$(cat /tmp/falso.glthread)/$(cat /tmp/falso.os)" "- - 2 800000 400000/-/1" "y la limpieza de memoria, mesa_glthread y ROCOLA_OS, como siempre"
	printf 'gc_heaps=1\r\nmesa_glthread=1\r\nradeon_hilo=0\r\n' > $XPD/rocola_os.txt; rh
	ok "$(cat /tmp/falso.radeon)" 0 "radeon_hilo=0: igual"
	ok "$(cat /tmp/falso.gc)/$(cat /tmp/falso.glthread)/$(cat /tmp/falso.os)" "- - 1 800000 400000/true/1" "y no pisa las demas claves"
	for v in 1 si true; do printf "radeon_hilo=$v\r\n" > $XPD/rocola_os.txt; rh; ok "$(cat /tmp/falso.radeon)" - "radeon_hilo=$v: como antes, sin la variable"; done
	printf 'radeon_hilo=1\nradeon_hilo=0' > $XPD/rocola_os.txt; rh
	ok "$(cat /tmp/falso.radeon)" 0 "repetida, manda la ultima (y sin salto de linea al final)"
	printf 'radeon_hilo=\nxradeon_hilo=1\n' > $XPD/rocola_os.txt; rh
	ok "$(cat /tmp/falso.radeon)" 0 "vacia, o con otro nombre: la de fabrica"
	: > $XPD/rocola_os_apagado; rm -f $XPD/rocola_os.txt; rh
	ok "$(cat /tmp/falso.radeon)/$(cat /tmp/falso.os)" "0/" "sin Rocola OS (apagado de emergencia): lo mismo" ;;
gcclaves)   # (la 55, SF2) gc_gen0_mb=, gc_conserve= y gc_heaps= de rocola_os.txt ponen DOTNET_GCgen0size / GCConserveMemory / GCHeapCount (hexadecimal) a la rocola; sin ellas, nada
	mkdir -p $XPD
	lanza; hasta '[ -s /tmp/falso.gc ]' 100; sleep 1
	ok "$(cat /tmp/falso.gc)" "- - 2 800000 400000" "sin las claves, (la 67) los topes de fabrica: 8 MB lo nuevo, 4 MB la generacion 1 y 2 montones"
	killall rocola rocola-xp 2>/dev/null; sleep 1; rm -f /tmp/falso.gc
	printf 'gc_gen0_mb=64\ngc_conserve=5\ngc_heaps=2\n' > $XPD/rocola_os.txt
	lanza; hasta '[ -s /tmp/falso.gc ]' 100; sleep 1
	ok "$(cat /tmp/falso.gc)" "4000000 5 2 800000 400000" "64 MB = 0x4000000, conserve 5, 2 hilos"
	ok "$(n '\[gc\] la limpieza de memoria con ajustes' /rocola/datos/rocola_actualizaciones.txt)" 2 "la bitacora los dice (el renglon de fabrica y este)"
	killall rocola rocola-xp 2>/dev/null; sleep 1; rm -f /tmp/falso.gc
	printf 'gc_gen0_mb=abc\ngc_conserve=12\ngc_heaps=-3\n' > $XPD/rocola_os.txt
	lanza; hasta '[ -s /tmp/falso.gc ]' 100; sleep 1
	ok "$(cat /tmp/falso.gc)" "- - 2 800000 400000" "valores que no valen se ignoran"
	killall rocola rocola-xp 2>/dev/null; sleep 1; rm -f /tmp/falso.gc
	printf 'gc_tope_mb=0\n' > $XPD/rocola_os.txt
	lanza; hasta '[ -s /tmp/falso.gc ]' 100; sleep 1
	ok "$(cat /tmp/falso.gc)" "- - - - -" "(la 67) gc_tope_mb=0: como antes, sin ningun ajuste"
	killall rocola rocola-xp 2>/dev/null; sleep 1; rm -f /tmp/falso.gc
	printf 'gc_tope_mb=16\n' > $XPD/rocola_os.txt
	lanza; hasta '[ -s /tmp/falso.gc ]' 100; sleep 1
	ok "$(cat /tmp/falso.gc)" "- - 2 1000000 400000" "(la 67) gc_tope_mb=16 cambia el de lo nuevo"
	killall rocola rocola-xp 2>/dev/null; sleep 1; rm -f /tmp/falso.gc
	printf 'gc_tope_mb=08\n' > $XPD/rocola_os.txt
	lanza; hasta '[ -s /tmp/falso.gc ]' 100; sleep 1
	ok "$(cat /tmp/falso.gc)" "- - - - -" "(la 67) gc_tope_mb=08 (ash lo toma por octal y no vale): sin ajuste, no uno vacio" ;;
arranquerenglon)   # (la 55, SF5) UN renglon [arranque] en la bitacora con lo que tardo cada paso (de /run/rocola-arranque.txt)
	printf '1.50 S99rocola empieza\nRocola OS: buscando la musica\n3.25 rocola-discos acabo\n3.40 el lanzador (rocola) empieza\n' > /run/rocola-arranque.txt
	lanza; sleep 9
	ok "$(n '\[arranque\] pasos del arranque' /rocola/datos/rocola_actualizaciones.txt)" 1 "un renglon por encendido"
	ok "$(n 'S99rocola empieza 1750 ms; rocola-discos acabo 150 ms' /rocola/datos/rocola_actualizaciones.txt)" 1 "con lo que tardo cada paso hasta el siguiente (1,75 s y 0,15 s)"
	echo 0 > /tmp/falso.cierra; sleep 1; killall -USR1 rocola-xp 2>/dev/null; sleep 6
	ok "$(n '\[arranque\] pasos' /rocola/datos/rocola_actualizaciones.txt)" 1 "al reabrir la rocola no se repite" ;;
equipodiag)   # (la 55) EL DIAGNOSTICO DEL SISTEMA, UNA VEZ POR ENCENDIDO: /run/rocola-equipo-sistema.txt (hres_active, gobernador, memoria...) y un renglon [equipo] en la bitacora; al reabrir la rocola no se repite
	lanza; sleep 9
	ok "$(n 'hres_active=' /run/rocola-equipo-sistema.txt)/$(n '^MemTotal:' /run/rocola-equipo-sistema.txt)" "1/1" "el archivo trae hres_active y MemTotal (una vez)"
	ok "$(n '\[equipo\] al abrir la rocola: hres_active=' /rocola/datos/rocola_actualizaciones.txt)" 1 "la bitacora dice el reloj, la Radeon, la CPU y la temperatura"
	echo 0 > /tmp/falso.cierra; sleep 1; killall -USR1 rocola-xp 2>/dev/null; sleep 6
	ok "$(n '^--- al abrir la rocola' /run/rocola-equipo-sistema.txt)" 1 "al reabrir la rocola no se vuelve a tomar"
	echo "  -- (la 59, sistema-13) el turbo del procesador: se apunta si esta puesto, quitado o no lo hay (con un /sys fingido)"
	for _v in 0 1 nada; do
		limpia; rm -rf /tmp/sys-cpu; mkdir -p /tmp/sys-cpu/cpufreq; [ $_v = nada ] || echo $_v > /tmp/sys-cpu/cpufreq/boost
		lanza ROCOLA_SYS_CPU=/tmp/sys-cpu; sleep 9
		case $_v in 0) e=quitado; a=quitado ;; 1) e=puesto; a=puesto ;; *) e='no lo trae'; a=no_hay ;; esac
		ok "$(n "^turbo (cpufreq/boost): $e" /run/rocola-equipo-sistema.txt)/$(n "turbo=$a;" /rocola/datos/rocola_actualizaciones.txt)" "1/1" "boost=$_v: «$e» en el archivo y en la bitacora"
	done
	echo "  -- (la 59, punto 33) un nucleo sin CONFIG_HIGH_RES_TIMERS: /proc/timer_list sin la linea .hres_active"
	limpia; printf 'Timer List Version: v0.9\ncpu: 0\n clock 0:\n' > /tmp/timer_list0
	lanza ROCOLA_TIMER_LIST=/tmp/timer_list0; sleep 9
	ok "$(n 'timer_list: hres_active=0 (sin la linea .hres_active' /run/rocola-equipo-sistema.txt)" 1 "el archivo dice hres_active=0 y por que (no «sin hres_active»)"
	ok "$(n '\[equipo\] al abrir la rocola: hres_active=0 (nucleo sin CONFIG_HIGH_RES_TIMERS)' /rocola/datos/rocola_actualizaciones.txt)" 1 "la bitacora dice hres_active=0 (no «hres_active ?»)"
	;;
sinsleep|consleep)   # (la 55, SISTEMA6) LOS VIGILANTES DE FONDO DEL LANZADOR YA NO LANZAN UN sleep POR VUELTA (read -t sobre una tuberia). Un sleep que apunta quien lo
	# llamo; entre los 4 y los 12 s de rocola abierta (el vigilante de la consola cada 1 s, los de 5 s y el de la memoria: antes ~15 sleeps) el lanzador
	# llama a: sinsleep, ninguno; consleep (ROCOLA_SIN_ESPERA=1, sin tuberia: como antes), 8 o mas (la prueba distingue)
	printf '#!/bin/sh\nread -r c < /proc/$PPID/comm; echo "$c $*" >> /tmp/sleeps.txt\nexec /bin/busybox sleep "$@"\n' > /usr/bin/sleep; chmod 755 /usr/bin/sleep
	: > /tmp/sleeps.txt
	if [ "$1" = consleep ]; then lanza ROCOLA_SIN_ESPERA=1; else lanza; fi
	sleep 4; a=$(grep -c '^rocola ' /tmp/sleeps.txt); sleep 8; b=$(grep -c '^rocola ' /tmp/sleeps.txt); d=$((b - a))
	if [ "$1" = consleep ]; then ok "$([ $d -ge 8 ] && echo si || echo no)" si "sin la tuberia el lanzador y sus vigilantes llaman sleep (en 8 s: $d veces)"
	else ok "$d" 0 "con la tuberia el lanzador y sus vigilantes no llaman ningun sleep en 8 s"; fi
	rm -f /usr/bin/sleep ;;
vigsleep)   # (53, K3) SI sleep FALLA (sin memoria), EL VIGILANTE SIGUE; y si muere, el lanzador lo dice y lo vuelve a lanzar
	# un sleep que falla mientras exista /tmp/sleep.falla: el de 7 s (la cadencia del vigilante en esta prueba) y, cuando lo llama el
	# lanzador (su proceso se llama «rocola»), tambien el de 1 s; los sleep de la prueba (su padre es prueba.sh) no se tocan
	printf '#!/bin/sh\nif [ -e /tmp/sleep.falla ]; then\n  case "$1" in 7) exit 1 ;; 1) read -r c < /proc/$PPID/comm; [ "$c" = rocola ] && exit 1 ;; esac\nfi\nexec /bin/busybox sleep "$@"\n' > /usr/bin/sleep; chmod 755 /usr/bin/sleep
	echo 30 > /tmp/falso.come; mem 2000
	lanza ROCOLA_SIN_ESPERA=1 ROCOLA_PSI=/tmp/psi ROCOLA_MEMINFO=/tmp/meminfo ROCOLA_VIGILA_CADA=7 ROCOLA_REABRE_ENTRE=0 ROCOLA_MEM_XP_PLAN=10; sleep 3   # (la 55: sin la tuberia de espera, que ya no llama a sleep)
	touch /tmp/sleep.falla; sleep 9
	mem 450; vivo libre=1 suena=0 cola=0 ultimo_boton_min=12 "actualizado=$(date +%s)"
	hasta '[ "$(n arranca)" -ge 2 ]' 100; bit | tail -4
	ok "$(n arranca)/$(n SIGUSR1)" "2/1" "con sleep fallando (los dos intentos) el vigilante sigue vivo: la rocola se reabre por la memoria"
	ok "$(n 'sleep fallo' /rocola/datos/rocola_actualizaciones.txt | awk '{print ($1 >= 1 && $1 <= 3)}')" 1 "y la bitacora dice que sleep fallo (hasta 3 veces)"
	rm -f /tmp/sleep.falla; mem 2000
	echo "  -- si el vigilante muere (otro hilo, un OOM...), la siguiente apertura lo apunta y lo lanza otra vez"
	mm=$(pidof rocola | tr ' ' '\n' | sort -n | head -1)
	for q in $(pidof rocola); do [ "$q" = "$mm" ] && continue; read -r st < /proc/$q/stat; st=${st##*) }; set -- $st; [ "$2" = "$mm" ] && kill -KILL $q; done; sleep 1
	s1=$(sed -n 's/^segundos_encendido=//p' /run/rocola-vigilante.txt); sleep 9; s2=$(sed -n 's/^segundos_encendido=//p' /run/rocola-vigilante.txt)
	ok "$(si "$s2" = "$s1")" si "el vigilante esta muerto (su archivo ya no cambia)"
	echo 0 > /tmp/falso.cierra; hasta '[ "$(n arranca)" -ge 3 ]' 60; sleep 9
	ok "$(n 'el vigilante de la memoria y los cuelgues habia muerto' /rocola/datos/rocola_actualizaciones.txt)/$(si "$(sed -n 's/^segundos_encendido=//p' /run/rocola-vigilante.txt)" != "$s2")" "1/si" "al reabrirse la rocola el lanzador lo apunta y lo lanza otra vez"
	rm -f /usr/bin/sleep ;;
boton3)   # (53, K8 y K9) EL BOTON: un segundo toque no lanza otro guion, y rocola-actualiza y sus escritores se paran antes del sync
	lanza; sleep 3
	ROCOLA_BOTON_FUERZA=3 sh /etc/acpi/PWRF/00000080 & b1=$!; sleep 0.5
	sh /etc/acpi/PWRF/00000080; wait $b1; sleep 1; log | tail -4
	ok "$(n 'poweroff: -n$')/$(n 'poweroff: -f -n$')/$(n SIGTERM)" "1/1/1" "el segundo toque (a los 0,5 s del primero) no hace nada: un solo «poweroff -n», un solo apagado directo y un solo SIGTERM"
	echo "  -- sin /run para la carpeta de cerrojo (de solo lectura): el guion sigue como siempre"
	limpia; lanza; sleep 3
	ROCOLA_RUN=/no/existe ROCOLA_BOTON_FUERZA=1 sh /etc/acpi/PWRF/00000080; sleep 1
	ok "$(n 'poweroff: -n$')" 1 "si no se puede crear el cerrojo, apaga igual"
	echo "  -- rocola-actualiza, gunzip y curl escribiendo al NTFS: se paran antes del sync (los que no atienden TERM, con KILL)"
	limpia; lanza; sleep 3
	cp /usr/bin/rocola-actualiza /tmp/rocola-actualiza.orig   # (el verdadero se devuelve al acabar: los demas casos lo usan)
	for g in rocola-actualiza gunzip; do printf '#!/bin/sh\nsleep 300\n' > /usr/bin/$g; chmod 755 /usr/bin/$g; done
	printf '#!/bin/sh\ntrap "" TERM\nwhile :; do sleep 1; done\n' > /usr/bin/zcat; chmod 755 /usr/bin/zcat
	/usr/bin/rocola-actualiza & /usr/bin/gunzip & /usr/bin/zcat & sleep 1
	ok "$(pidof rocola-actualiza gunzip zcat | wc -w)" 3 "(los tres de mentira corren)"
	t0=$(ahora_ms); ROCOLA_BOTON_FUERZA=1 sh /etc/acpi/PWRF/00000080; t1=$(ahora_ms); sleep 1
	ok "$(pidof rocola-actualiza gunzip zcat | wc -w)/$(n 'poweroff: -n$')" "0/1" "al apagar no queda ninguno corriendo (el de zcat que ignora TERM cayo con KILL a los 3 s) y se apaga"
	d=$(( (t1 - t0 + 500) / 1000 )); ok "$(( d >= 3 && d <= 8 ))" 1 "segundos que tardo el guion: $d (3 de espera al TERM, los sync y 1 hasta el apagado directo)"
	killall -KILL sleep 2>/dev/null; rm -f /usr/bin/gunzip /usr/bin/zcat; cp /tmp/rocola-actualiza.orig /usr/bin/rocola-actualiza; chmod 755 /usr/bin/rocola-actualiza; rm -f /tmp/rocola-actualiza.orig ;;
cortediag)   # (53, K2 y K7) EL CORTE POR CUELGUE: la senal ANTES que el apunte (un disco que no contesta no la retrasa) y el apunte dice que hacia rocola-xp
	echo "para 2" > /tmp/falso.latido; mkfifo /tmp/bit.fifo   # (la bitacora es una tuberia SIN lector: apuntar se queda esperando)
	lanza ROCOLA_BITACORA=/tmp/bit.fifo ROCOLA_VIGILA_CADA=1 ROCOLA_CUELGUE=5 ROCOLA_ESPERAS="1 1 1 1"; sleep 1; rm -f /tmp/falso.latido
	hasta '[ -n "$(xppid)" ]' 30; p=$(xppid); t0=$(ahora_ms)
	hasta '[ ! -d /proc/$p ]' 150; t1=$(ahora_ms)
	d=$(( (t1 - t0 + 500) / 1000 )); ok "$(( d >= 3 && d <= 9 ))" 1 "rocola-xp cortada a los $d s de dejar de latir (5 de espera + hasta 2 de vueltas), con la bitacora atorada: no espera a apuntar"
	cat /tmp/bit.fifo > /tmp/bit.out & sleep 3
	ok "$(n 'rocola-xp colgada' /tmp/bit.out)" 1 "al atender la tuberia, el apunte sale (de fondo)"
	l=$(grep 'rocola-xp colgada' /tmp/bit.out | head -1)
	ok "$(echo "$l" | grep -c 'esperaba en .* (syscall .*), [0-9]* hilos en estado D, carga [0-9.]*, fallos_mayores=[0-9]* refaults_archivo=[0-9]* allocstall=[0-9]*')" 1 "dice en que esperaba, los hilos en D, la carga, los fallos mayores y los refaults: $(echo "$l" | sed 's/^.*MB), //; s/^.*MB libres de [0-9]* MB, //' | cut -c1-200)"
	ok "$(echo "$l" | grep -c 'de ellos [0-9]* MB anonima')" 1 "y lo anonimo de rocola-xp (RssAnon)"
	killall cat 2>/dev/null; rm -f /tmp/bit.fifo /tmp/bit.out ;;
costo)   # (7-12-2026, version 53) LO QUE CUESTA EL LANZADOR CON SU VIGILANTE: con la rocola sana, 120 s con las esperas de fabrica (el vigilante cada
	# 5 s): el procesador que gastan todos los procesos del lanzador (los de «rocola»: el bucle, sus vigilantes y lo que esperan de ellos)
	lanza; sleep 5
	t0=$(ahora_ms); c0=0; for q in $(pidof rocola); do set -- $(sed 's/^.*) //' /proc/$q/stat); c0=$((c0 + ${12} + ${13} + ${14} + ${15})); done
	pasan 120
	t1=$(ahora_ms); c1=0; for q in $(pidof rocola); do set -- $(sed 's/^.*) //' /proc/$q/stat); c1=$((c1 + ${12} + ${13} + ${14} + ${15})); done
	r=$(sed -n 's/^VmRSS: *//p' /proc/$(pidof rocola | tr ' ' '\n' | sort -n | sed -n 2p)/status 2>/dev/null)
	echo "    el lanzador gasto $((c1 - c0)) centesimas de procesador en $(( (t1 - t0) / 1000 )) s (con lo que esperan: sleep, date...); un proceso del lanzador ocupa $r"
	ok "$(( (c1 - c0) * 1000 / ((t1 - t0) / 10) <= 5 ))" 1 "menos del 0,5 % de un nucleo (en esta maquina; el A4 es unas 3 veces mas lento: menos del 1,5 %)"
	ok "$(grep 'memoria\|colgada' /rocola/datos/rocola_actualizaciones.txt | grep -cv '\[gc\]')/$(n arranca)" "0/1" "y no hizo nada" ;;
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
		ok "$(n 'ya importado de /rocola/disco/Rocola/Release' /rocola/datos/rocola.txt)/$(n 'traer lo aprendido en XP salio' /rocola/datos/rocola.txt)/$(n arranca)" "0/0/2" "la segunda vez el lanzador ni llama al importador (desde el 30-11-2026: ya esta importado) y se abre"
		ok "$(tr -d '\r' < $XPD/rocola_config.txt | grep -c '^dir=')" 1 "el dir= no se repite"
		killall rocola; killall -KILL rocola-xp; sleep 1
		rm -f /usr/lib/rocola-xp/rocola-xp; mv /usr/lib/rocola-xp/falso/rocola-xp /usr/lib/rocola-xp/rocola-xp
	fi ;;
programa)   # (la 55, B8) EL PROGRAMA SOLO: el lanzador elige cual rocola-xp abre (el bajado en programa-xp/actual o el del sistema) y vuelve atras si no se queda en pie
	PX=/rocola/datos/programa-xp
	echo 7 > /etc/rocola-sistema-version
	# prog N COMPILADO MINIMO [estrenando]: un programa bajado (el falso de siempre con su carpeta: libSkiaSharp.so, version, requiere.txt)
	prog() {
		rm -rf "$PX/actual"; mkdir -p "$PX/actual"; cp /usr/lib/rocola-xp/rocola-xp "$PX/actual/rocola-xp"; echo x > "$PX/actual/libSkiaSharp.so"
		echo "rocola-xp programa $1 (ccccccc) compilado $2" > "$PX/actual/version"; printf 'sistema_minimo=%s\ncompilado=%s\n' "$3" "$2" > "$PX/actual/requiere.txt"
		[ -n "$4" ] && echo "$1" > "$PX/actual/estrenando"
	}
	exes() { tr '\n' ' ' < /tmp/falso.exe 2>/dev/null; }
	campo() { sed -n "s/^$1=//p" /run/rocola-programa-xp 2>/dev/null | head -1; }
	echo "  -- uno bajado y mas nuevo que el del sistema, estrenando: se abre ese, con su version"
	prog 12 1800000000 7 1; touch /run/rocola-reinicio-programa
	lanza ROCOLA_CONFIRMA=6; sleep 3
	ok "$(exes)" "$PX/actual/rocola-xp " "se abre el bajado (programa-xp/actual), no el del sistema"
	ok "$(campo de)/$(campo numero)/$(campo compilado)/$(campo estrenando)" "bajado/12/1800000000/1" "/run/rocola-programa-xp dice cual corre, de donde y que esta a prueba"
	ok "$(si -e /run/rocola-reinicio-programa)" no "el aviso de «programa nuevo listo» se borra al abrirlo"
	ok "$(n 'programa bajado, estrenando' /rocola/datos/rocola.txt)" 1 "en rocola.txt dice que es el bajado y esta estrenando"
	sleep 10
	ok "$(si -e $PX/actual/estrenando)/$(campo estrenando)/$(n 'se da por bueno' /rocola/datos/rocola_actualizaciones.txt)" "no/0/1" "a los 6 s (aqui 120) seguidos en pie se da por bueno: sin marcador, el estado lo dice y queda en la bitacora"
	killall rocola; killall -KILL rocola-xp; sleep 1
	echo "  -- mas viejo que el del sistema: se abre el del sistema y el bajado se aparta a «superada»"
	limpia; echo 7 > /etc/rocola-sistema-version; prog 12 1600000000 7; lanza; sleep 3
	ok "$(exes)/$(si -d $PX/superada)/$(si -d $PX/actual)" "/usr/lib/rocola-xp/rocola-xp /si/no" "se abre el del sistema; el bajado, a superada"
	ok "$(campo de)" sistema "y el estado dice «sistema»"
	killall rocola; killall -KILL rocola-xp; sleep 1
	echo "  -- lo que no vale: pide un sistema mas nuevo, marcado mala, sin libSkiaSharp.so, o ROCOLA_XP_BIN puesto desde fuera"
	for caso in minimo mala sinskia fuera; do
		limpia; echo 7 > /etc/rocola-sistema-version
		case $caso in
			minimo) prog 12 1800000000 9 ;;
			mala) prog 12 1800000000 7; : > $PX/actual/mala ;;
			sinskia) prog 12 1800000000 7; rm $PX/actual/libSkiaSharp.so ;;
			fuera) prog 12 1800000000 7 ;;
		esac
		if [ $caso = fuera ]; then lanza ROCOLA_XP_BIN=/usr/lib/rocola-xp/rocola-xp; else lanza; fi
		sleep 3
		ok "$(exes)" "/usr/lib/rocola-xp/rocola-xp " "$caso: se abre el del sistema"
		killall rocola; killall -KILL rocola-xp; sleep 1
	done
	echo "  -- estrenando que se cae: vuelta atras al del sistema, sin esperar a nada mas"
	limpia; echo 7 > /etc/rocola-sistema-version; prog 12 1800000000 7 1; echo "134 1" > /tmp/falso.sale
	lanza ROCOLA_ESPERAS="1 1 1 1" ROCOLA_CONFIRMA=100 ROCOLA_SOLA=2; sleep 7
	ok "$(exes | cut -d' ' -f1-2)" "$PX/actual/rocola-xp /usr/lib/rocola-xp/rocola-xp" "la primera con el bajado; tras caerse, la siguiente ya es la del sistema"
	ok "$(si -d $PX/mala-12)/$(cat $PX/malas)/$(si -d $PX/actual)" "si/12/no" "queda en mala-12 y en «malas» (no se vuelve a bajar)"
	ok "$(n 'el programa 12 fallo' /rocola/datos/rocola_actualizaciones.txt)/$(cut -d'|' -f2,4 $PX/aviso)/$(campo de)" "1/12|sistema/sistema" "la bitacora, el aviso para Ctrl+F3 y el estado lo dicen"
	killall rocola; killall -KILL rocola-xp; sleep 1
	echo "  -- lo mismo con un programa anterior bueno: vuelve a ese, no al del sistema"
	limpia; echo 7 > /etc/rocola-sistema-version; prog 12 1800000000 7 1; mkdir -p $PX/anterior; cp -r $PX/actual/. $PX/anterior/; rm $PX/anterior/estrenando
	echo "rocola-xp programa 11 (ddddddd) compilado 1750000000" > $PX/anterior/version; echo "134 1" > /tmp/falso.sale
	lanza ROCOLA_ESPERAS="1 1 1 1" ROCOLA_CONFIRMA=100 ROCOLA_SOLA=2; sleep 7
	ok "$(exes | cut -d' ' -f1-2)" "$PX/actual/rocola-xp $PX/actual/rocola-xp" "se abre el 12, cae, y se abre el anterior (el 11, que ahora es el actual)"
	ok "$(si -d $PX/mala-12)/$(version=; head -1 $PX/actual/version | sed 's/.*programa \([0-9]*\).*/\1/')/$(cut -d'|' -f4 $PX/aviso)" "si/11/bajado" "el 12 a mala-12, el 11 en actual y el aviso dice a donde volvio (el programa bajado anterior)"
	killall rocola; killall -KILL rocola-xp; sleep 1
	echo "  -- uno ya confirmado que se cae 3 veces en menos de 10 min tambien se aparta"
	limpia; echo 7 > /etc/rocola-sistema-version; prog 12 1800000000 7; echo "134 1" > /tmp/falso.sale
	lanza ROCOLA_ESPERAS="1 1 1 1" ROCOLA_CONFIRMA=100 ROCOLA_SOLA=2; sleep 12
	ok "$(exes | cut -d' ' -f1-4)" "$PX/actual/rocola-xp $PX/actual/rocola-xp $PX/actual/rocola-xp /usr/lib/rocola-xp/rocola-xp" "tres caidas con el bajado y a la cuarta ya es el del sistema"
	ok "$(si -d $PX/mala-12)" si "queda en mala-12"
	killall rocola; killall -KILL rocola-xp; sleep 1
	echo "  -- una reapertura pedida (Reabrir ahora) con el estrenando NO es una caida: sigue siendo el bajado"
	limpia; echo 7 > /etc/rocola-sistema-version; prog 12 1800000000 7 1; lanza ROCOLA_CONFIRMA=100; sleep 3
	touch /run/rocola-xp-reinicio; killall -USR1 rocola-xp; sleep 4
	ok "$(exes)/$(si -d $PX/mala-12)" "$PX/actual/rocola-xp $PX/actual/rocola-xp /no" "se abre otra vez el bajado y no se marca mala"
	killall rocola; killall -KILL rocola-xp; sleep 1 ;;
presion)   # (la 55, B23) LA PRESION DE LA MEMORIA (PSI, fingida en /tmp/psi): solo sube el nivel, y solo con menos de 800 MB libres
	echo 30 > /tmp/falso.come; mem 2000; psi 80 60
	lanza $VIG; sleep 4
	ok "$(sed -n 's/^nivel=//p' /run/rocola-vigilante.txt)/$(n arranca)" "normal/1" "con 2000 MB libres, ni con 60 % de presion se mueve nada"
	ok "$(sed -n 's/^presion_memoria_some=//p' /run/rocola-vigilante.txt)/$(sed -n 's/^presion_memoria_full=//p' /run/rocola-vigilante.txt)" "80/60" "pero /run/rocola-vigilante.txt la dice"
	echo "  -- 700 MB libres (aviso, como siempre); con presion sube"
	psi 0 0; mem 700; sleep 4
	ok "$(sed -n 's/^nivel=//p' /run/rocola-vigilante.txt)" aviso "sin presion: aviso, lo de antes"
	ok "$(n 'memoria: aviso (700 MB libres de 2442 MB, rocola-xp [0-9]* MB, de ellos [0-9]* MB anonima; presion de la memoria (10 s): 0 % alguno, 0 % todos)' /rocola/datos/rocola_actualizaciones.txt)" 1 "en la bitacora, con la presion"
	psi 35 0; sleep 4
	ok "$(sed -n 's/^nivel=//p' /run/rocola-vigilante.txt)/$(n 'memoria: alta (700 MB libres.*35 % alguno, 0 % todos)' /rocola/datos/rocola_actualizaciones.txt)" "alta/1" "some 35 %: alta"
	psi 50 25; sleep 4
	ok "$(sed -n 's/^nivel=//p' /run/rocola-vigilante.txt)/$(n 'memoria: critica (700 MB libres.*50 % alguno, 25 % todos)' /rocola/datos/rocola_actualizaciones.txt)" "critica/1" "full 25 %: critica"
	# (ARR55) la presion sola nunca pasa de «critica»: con 55 % «full» (antes: borde, que reabre aunque suene algo) sigue en critica; el borde es de MemAvailable
	psi 90 55; sleep 4
	ok "$(sed -n 's/^nivel=//p' /run/rocola-vigilante.txt)/$(n 'memoria: borde' /rocola/datos/rocola_actualizaciones.txt)" "critica/0" "full 55 %: critica, nunca borde"
	mem 150; sleep 4
	ok "$(sed -n 's/^nivel=//p' /run/rocola-vigilante.txt)" borde "con 150 MB libres si es borde (lo de la memoria, no la presion)"
	echo "  -- sin PSI (un nucleo sin ella): 700 MB es aviso, como siempre"
	limpia; echo 30 > /tmp/falso.come; mem 700
	lanza $VIG; sleep 4
	ok "$(sed -n 's/^nivel=//p' /run/rocola-vigilante.txt)/$(sed -n 's/^presion_memoria_full=//p' /run/rocola-vigilante.txt)/$(n 'presion de la memoria' /rocola/datos/rocola_actualizaciones.txt)" "aviso//0" "aviso, y de la presion nada" ;;
esac
limpia
