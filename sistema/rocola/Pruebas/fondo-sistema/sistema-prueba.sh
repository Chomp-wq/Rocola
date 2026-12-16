#!/bin/sh
# /etc/init.d/S98prueba del sistema de PRUEBA de la 55 (armar.sh). Hace lo que diga px.fase= en la linea del nucleo y lo cuenta por la
# consola serie con renglones «##PX## ...» (corre.sh los lee).
#   escribe   escribe en el NTFS (archivos nuevos, renglones anadidos, cambios de nombre, borrados) sin parar: corre.sh corta la luz (kill -9)
#   ve        cuenta como quedo el arranque (la marca del NTFS al montar y ahora, si se monto con force, lo que apunto el init) y se apaga
#   vigila    (B22) dice si hay vigilante y quien lo alimenta; px.que=congela|apaga|reinicia|cuelga|nada (ver abajo)
#   memoria   (B23) llena la memoria poco a poco y cuenta MemAvailable, la presion (PSI) y la swap; px.zram=0|1
[ "$1" = start ] || exit 0
P() { echo "##PX## $*" > /dev/console; }
arg() { tr ' ' '\n' < /proc/cmdline | sed -n "s/^px\.$1=//p" | head -1; }
FASE=$(arg fase)
VI=$(ls /proc/fs/ntfs3/*/volinfo 2>/dev/null | head -1)
O=/rocola/disco/rocola-os
P "ARRANQUE fase=$FASE uptime $(cut -d' ' -f1 /proc/uptime)"
case "$FASE" in
escribe)
	mkdir -p /rocola/disco/prueba; cd /rocola/disco/prueba || exit 0
	i=0; P "ESCRIBIENDO"
	while :; do
		i=$((i+1)); d=d$((i % 30)); mkdir -p $d
		dd if=/dev/urandom of=$d/f$i bs=32k count=$((1 + i % 6)) 2>/dev/null
		echo "renglon $i" >> bitacora.txt
		[ $((i % 3)) = 0 ] && mv -f $d/f$i $d/g$i
		[ $((i % 5)) = 0 ] && rm -f d$(((i+7) % 30))/*
		[ $((i % 40)) = 0 ] && sync
	done ;;
ve)
	P "NTFS al montar (linea 6): $(sed -n 6p "$VI")  ahora (linea 7): $(sed -n 7p "$VI")"
	P "montaje: $(grep ' /rocola/disco ' /proc/mounts | cut -d' ' -f4)"
	P "rocola-disco-revisar (el aviso rojo): $([ "$(sed -n 6p "$VI")" = dirty ] && echo SI || echo no)"
	P "sistema.txt (lo ultimo):"; tail -n 12 $O/sistema.txt 2>/dev/null | sed 's/^/##PX##   | /' > /dev/console
	P "bitacora (lo ultimo):"; tail -n 3 /rocola/datos/rocola_actualizaciones.txt 2>/dev/null | sed 's/^/##PX##   | /' > /dev/console
	P "rocola_ntfsck_estado.txt: $(tr '\n' ' ' < /rocola/datos/rocola_ntfsck_estado.txt 2>/dev/null || echo no hay)"
	P "rocola_ntfsck.txt: $(wc -l < /rocola/datos/rocola_ntfsck.txt 2>/dev/null || echo no hay) renglones"
	P "FIN"; sync; poweroff -f ;;
vigila)
	# B22. Cada arranque dice si hay vigilante, quien lo alimenta y bootstatus (32 = el anterior acabo en un reinicio suyo), y lo que
	# apunto el init. px.que=:
	#   congela   SIGSTOP al que lo alimenta (como si todo se congelara): a los 60 s el vigilante debe reiniciar el equipo (y otra vez, y otra)
	#   apaga     a los 20 s, un apagado normal (poweroff: init, rcK, S01vigilante stop): QEMU debe acabar, sin reiniciar
	#   reinicia  a los 20 s, un reinicio normal (reboot); en el segundo arranque, apagado normal: dos arranques y QEMU acaba
	#   boton     a los 20 s, el guion del boton de encendido (/etc/acpi/PWRF/00000080, el de la 53) con un guion de parada que se atora
	#             (S50cuelga): debe apagar a los 30 s con «poweroff -f», sin reiniciar
	QUE=$(arg que); W=/sys/class/watchdog/watchdog0
	VP=$(cat /run/vigilante.pid 2>/dev/null)
	P "VIGILANTE: /dev/watchdog $([ -c /dev/watchdog ] && echo si || echo no); $(cat $W/identity 2>/dev/null); bootstatus=$(cat $W/bootstatus 2>/dev/null); timeout=$(cat $W/timeout 2>/dev/null) s; estado=$(cat $W/state 2>/dev/null); lo alimenta pid=$VP nice=$(cut -d' ' -f19 /proc/$VP/stat 2>/dev/null) oom=$(cat /proc/$VP/oom_score_adj 2>/dev/null)"
	P "bitacora: $(grep -i vigilante /rocola/datos/rocola_actualizaciones.txt 2>/dev/null | tail -2 | tr '\n' '|')"
	case "$QUE" in
	congela)
		sleep 5; P "CONGELO al que alimenta el vigilante (kill -STOP $VP) en t=$(cut -d' ' -f1 /proc/uptime)"; kill -STOP "$VP"
		( while :; do sleep 5; P "sigo vivo t=$(cut -d' ' -f1 /proc/uptime)"; done ) & ;;
	apaga) sleep 20; P "APAGO (poweroff normal) t=$(cut -d' ' -f1 /proc/uptime)"; poweroff ;;
	reinicia)
		if [ -f /rocola/datos/prueba-reinicio ]; then rm -f /rocola/datos/prueba-reinicio; sync; sleep 5; P "segundo arranque: APAGO"; poweroff
		else : > /rocola/datos/prueba-reinicio; sync; sleep 20; P "REINICIO (reboot normal) t=$(cut -d' ' -f1 /proc/uptime)"; reboot; fi ;;
	boton)
		printf '#!/bin/sh\n[ "$1" = stop ] && { echo "##PX## S50cuelga: me atoro al parar" > /dev/console; sleep 9999; }\nexit 0\n' > /etc/init.d/S50cuelga
		chmod 755 /etc/init.d/S50cuelga
		sleep 20; P "BOTON (el guion de la 53) t=$(cut -d' ' -f1 /proc/uptime)"
		( /etc/acpi/PWRF/00000080 & ) ;;
	esac ;;
memoria)
	# B23. Con px.zram=1, rocola_os.txt lleva zram=1 y se corre zram_pon, la funcion DE VERDAD del lanzador (/usr/bin/rocola, sacada con sed
	# junto con lo que pide). Luego «memoria» (memoria.c) llena la memoria de a 32 MB hasta px.tope MB o hasta que el nucleo la mata.
	mkdir -p /rocola/datos/xp; : > /rocola/datos/xp/rocola_os.txt
	[ "$(arg zram)" = 1 ] && echo "zram=1" > /rocola/datos/xp/rocola_os.txt
	BITACORA=/rocola/datos/rocola_actualizaciones.txt; REGISTRO=/tmp/registro.txt
	eval "$(sed -n '/^apunta() /p;/^lee1() /p;/^apunta_fondo() /p;/^CR_OS=/p;/^ZRAM_SYS=/p;/^clave_os() {/,/^}/p;/^zram_pon() {/,/^}/p' /usr/bin/rocola)"
	zram_pon; sleep 1
	P "swap: $(tail -n +2 /proc/swaps | tr -s ' ' | tr '\n' '|') algoritmo: $(cat /sys/block/zram0/comp_algorithm 2>/dev/null)"
	P "bitacora: $(grep zram $BITACORA 2>/dev/null | tail -1)"
	P "PSI: $([ -r /proc/pressure/memory ] && echo si || echo no); MGLRU: $(cat /sys/kernel/mm/lru_gen/enabled 2>/dev/null); memoria: $(grep MemTotal /proc/meminfo)"
	/usr/bin/memoria "$(arg tope)" 2>&1 | sed 's/^/##PX## /' > /dev/console
	P "el nucleo mato procesos por falta de memoria: $(dmesg | grep -c 'Killed process') ($(dmesg | grep 'Killed process' | sed 's/.*Killed process [0-9]* (\([^)]*\)).*/\1/' | tr '\n' ' '))"
	P "zram al final (mm_stat): $(cat /sys/block/zram0/mm_stat 2>/dev/null)"
	P "FIN"; sync; poweroff -f ;;
esac
