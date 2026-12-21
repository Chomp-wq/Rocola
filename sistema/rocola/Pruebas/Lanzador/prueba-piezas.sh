#!/bin/bash
# LAS PIEZAS SUELTAS DE LOS GUIONES DEL SISTEMA (la 59, puntos 3, 32, 33 y 34 de la revision de errores, y los bugs nuevos sistema-2 y sistema-3): cada pieza se saca TAL CUAL de su guion (por
# sus renglones: si el guion cambia de forma, la prueba dice MAL en vez de probar otra cosa) y se corre aparte, con todo lo que toca el equipo de
# mentira. No hace falta el sistema compilado (como prueba.sh): solo bash y, si hay, un BusyBox («busybox» en el PATH, o la ruta en BUSYBOX) para
# las piezas que dependen de como contesta su ash.
#   bash prueba-piezas.sh
# Lo que se prueba:
#   espera   (rocola y rocola-soloist, punto 32): `read -t` sobre la tuberia: con un read que al pasar el tiempo sale con 142 (el de bash; quiza el de
#            un BusyBox nuevo) la espera ya no dura el doble; con el ash de BusyBox (1, o 2 sin decimales) dura lo que debe y nunca menos.
#   hres_lee (rocola, punto 33): hres_active=1, hres_active=0 sin la linea (el nucleo sin CONFIG_HIGH_RES_TIMERS) y nada sin el archivo.
#   probando (initramfs/init, punto 3): el contador se sube lo primero en cuanto el disco esta montado, con basura o vacio no tumba al /init y a la
#            tercera se vuelve a la otra copia; el menu de rocola-instalar lleva panic=10 en sus tres lineas «linux».
#   la hora  (S99rocola y rocola-actualiza, punto 34): al traer la hora de internet se quita la marca de la hora puesta a mano.
#   ntfsck   (initramfs/init, sistema-2): con un ntfsck pegado que no sale ni con KILL, el $(ntfsck_paso ...) regresa al abandonarlo.
#   e2fsck   (initramfs/init, sistema-3): con el NTFS marcado «sin revisar», la reparacion de datos.img no se anexa a sistema.txt del NTFS.
# NADA toca el equipo: reboot, umount, sleep y hwclock son funciones de mentira dentro de cada pieza, ntpd y nice programas de mentira, y todo corre en
# su propio espacio de procesos (unshare -p: un reboot que se escapara solo acabaria con ese espacio, como en prueba.sh). Cada comprobacion dice BIEN o MAL.
if [ -z "${PIEZAS_NS:-}" ]; then PIEZAS_NS=1 exec unshare -p -f --mount-proc bash "$0" "$@"; fi
set -u
G=$(cd "$(dirname "$0")" && pwd); SIS=$(cd "$G/../../.." && pwd)
O="$SIS/board/rocola/rootfs_overlay"; INIT="$SIS/board/rocola/initramfs/init"
W=$(mktemp -d); trap 'rm -rf "$W"' EXIT
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
BB=${BUSYBOX:-$(command -v busybox || true)}
# saca ARCHIVO PRINCIPIO FIN: los renglones desde el primero que empieza por PRINCIPIO hasta el primero (despues) que empieza por FIN, los dos incluidos
# (sin contar los espacios y tabuladores del principio de cada renglon; con PRINCIPIO igual a FIN, un solo renglon)
saca() {
	awk -v a="$2" -v b="$3" '{ l = $0; sub(/^[ \t]+/, "", l) }
		f == 0 { if (index(l, a) == 1) { f = 1; print; if (a == b) exit }; next }
		{ print; if (index(l, b) == 1) exit }' "$1"
}

echo "== espera (punto 32)"
mkfifo "$W/tubo"
# corre la espera de GUION con SHELL y dice cuantos milisegundos tardo «espera 0.5» (medido desde aqui: el date de un BusyBox puede no tener %N; lo que
# tarda en abrir el shell son unos pocos ms)
espera_ms() {
	local guion=$1 sh=$2 f="$W/espera.sh" a b
	{ echo 'ESPERA_OK=1; exec 7<>"$TUBO"'; saca "$guion" 'espera() {' '}'; echo 'espera 0.5'; } > "$f"
	a=$(date +%s%N); TUBO="$W/tubo" $sh "$f" 2>/dev/null; b=$(date +%s%N)
	echo $(( (b - a) / 1000000 ))
}
for g in rocola rocola-soloist; do
	si "$g: la pieza «espera» esta y acepta los codigos mayores a 128 de read -t" grep -q '_esp_r -gt 128' "$O/usr/bin/$g"
	ms=$(espera_ms "$O/usr/bin/$g" bash)
	si "$g con bash (read -t sale con 142 al pasar el tiempo): «espera 0.5» dura 0,5 s y no el doble (tardo ${ms:-?} ms)" bash -c "[ '${ms:-0}' -ge 450 ] && [ '${ms:-9999}' -lt 850 ]"
	if [ -n "$BB" ]; then
		ms=$(espera_ms "$O/usr/bin/$g" "$BB ash")
		si "$g con el ash de BusyBox ($BB): «espera 0.5» dura 0,5 s, ni menos ni el doble (tardo ${ms:-?} ms)" bash -c "[ '${ms:-0}' -ge 450 ] && [ '${ms:-9999}' -lt 850 ]"
	else echo "(sin BusyBox en el PATH ni en BUSYBOX: no se prueba la espera con su ash)"; fi
done

echo "== hres_lee (punto 33)"
L="$O/usr/bin/rocola"
{ saca "$L" 'TIMER_LIST=' 'TIMER_LIST='; saca "$L" 'hres_lee() {' '}'; echo 'hres_lee; echo "[$_h][$_hx]"'; } > "$W/hres.sh"
printf 'Timer List Version: v0.9\ncpu: 0\n  .expires_next   : 1 nsecs\n  .hres_active    : 1\n  .nr_events      : 9\n' > "$W/tl1"
printf 'Timer List Version: v0.9\ncpu: 0\n clock 0:\n  .base:       0\n  .get_time:   ktime_get\n' > "$W/tl0"
sh_h="bash"; [ -n "$BB" ] && sh_h="$BB ash"
h1=$(ROCOLA_TIMER_LIST="$W/tl1" $sh_h "$W/hres.sh" 2>&1); h0=$(ROCOLA_TIMER_LIST="$W/tl0" $sh_h "$W/hres.sh" 2>&1); hn=$(ROCOLA_TIMER_LIST="$W/no-hay" $sh_h "$W/hres.sh" 2>&1)
si "con la linea .hres_active : 1: «hres_active=1» y sin explicacion ($h1)" [ "$h1" = "[hres_active=1][]" ]
si "el archivo sin la linea (nucleo sin CONFIG_HIGH_RES_TIMERS): «hres_active=0» y dice por que, no «?» ($h0)" bash -c "case '$h0' in '[hres_active=0][ (sin la linea .hres_active: el nucleo no trae CONFIG_HIGH_RES_TIMERS)]') exit 0 ;; esac; exit 1"
si "sin el archivo: nada (el archivo y la bitacora dicen que no se pudo leer) ($hn)" [ "$hn" = "[][]" ]
si "el diagnostico del archivo y el renglon de la bitacora usan hres_lee (y ninguno lee /proc/timer_list por su cuenta)" bash -c "[ \$(grep -c '^[[:space:]]*hres_lee\$' '$L') = 2 ] && [ \$(grep -c '/proc/timer_list 2>' '$L') = 0 ]"

echo "== el contador del sistema en prueba (punto 3)"
# la pieza de /init, de donde se sube el contador hasta que se decide volver a la otra copia; las rutas del disco a una carpeta de aqui
saca "$INIT" 'P=/disco$OS/probando; PRUEBA_N=' '# El sistema. Si esta copia' | sed -e 's|/disco|$DISCO|g' -e 's|/proc/cmdline|$CMDLINE|g' > "$W/init-pieza"
si "la pieza de /init esta (P=/disco\$OS/probando; PRUEBA_N= ... hasta «El sistema»)" bash -c "grep -q 'PRUEBA_N=\$((' '$W/init-pieza' && grep -q 'reboot -f' '$W/init-pieza'"
# el contador se escribe antes que cualquier otra cosa en el NTFS: antes del primer «apunta» (que escribe sistema.txt) y de pon_arranque
nc=$(grep -n 'echo "$PRUEBA_N" > "$P"' "$INIT" | head -1 | cut -d: -f1); na=$(grep -n '^apunta() {' "$INIT" | head -1 | cut -d: -f1); nd=$(grep -n '^if \[ -z "$encontrado" \]; then' "$INIT" | head -1 | cut -d: -f1)
si "el contador se sube justo despues de encontrar y montar el disco, antes de escribir nada mas en el NTFS (renglones $nd < $nc < $na)" bash -c "[ -n '$nc' ] && [ -n '$na' ] && [ -n '$nd' ] && [ '$nd' -lt '$nc' ] && [ '$nc' -lt '$na' ]"
# corre la pieza con el contenido de probando (o «-» sin archivo) y la linea del nucleo; deja el disco de mentira en $W/d
# (PIEZA PROBANDO LINEA [RANURA]: RANURA es la de siempre en arranque.cfg antes de arrancar; de fabrica b, la que arranca)
pieza() {
	rm -rf "$W/d"; mkdir -p "$W/d/rocola-os/a" "$W/d/rocola-os/b"; : > "$W/log"
	local r=${3:-b} o=a; [ "$r" = a ] && o=b
	printf 'set rocola_slot=%s\nset rocola_otro=%s\n' "$r" "$o" > "$W/d/rocola-os/arranque.cfg"; echo "sistema 9 bbbb" > "$W/d/rocola-os/b/version"; echo "sistema 10 aaaa" > "$W/d/rocola-os/a/version"
	[ "$1" = - ] || printf '%s' "$1" > "$W/d/rocola-os/probando"
	echo "rocola.slot=b rocola.disco=1234 $2" > "$W/cmdline"
	{ echo 'reboot() { echo "reboot $*" >> "$LOG"; exit 0; }; umount() { echo "umount $*" >> "$LOG"; }; sleep() { :; }'
	  echo 'OS=/rocola-os; SLOT=b; OTRO=a; FORZADO=; NTFSCK=; NTFSCK_Q='; cat "$W/init-pieza"; echo 'echo "sigue" >> "$LOG"'; } > "$W/init.sh"
	DISCO="$W/d" CMDLINE="$W/cmdline" LOG="$W/log" $sh_h "$W/init.sh" > "$W/init.sale" 2>&1; echo $? > "$W/init.rc"
}
cuenta() { cat "$W/d/rocola-os/probando" 2>/dev/null || echo no; }
ranura() { sed -n 's/^set rocola_slot=//p' "$W/d/rocola-os/arranque.cfg"; }
pieza 0 ""
si "probando=0 (recien actualizado): queda en 1, sigue arrancando y no reinicia" bash -c "[ '$(cuenta)' = 1 ] && grep -qx sigue '$W/log' && ! grep -q reboot '$W/log' && [ '$(ranura)' = b ]"
pieza 1 ""
si "probando=1: queda en 2 y sigue" bash -c "[ '$(cuenta)' = 2 ] && grep -qx sigue '$W/log'"
pieza 2 ""
si "probando=2 (la tercera vuelta sin confirmar): vuelve a la otra copia (arranque.cfg en a), apunta la version como mala, quita probando y reinicia" \
	bash -c "[ '$(ranura)' = a ] && grep -q 'sistema 9 bbbb' '$W/d/rocola-os/sistema-malas' && [ ! -e '$W/d/rocola-os/probando' ] && grep -qx 'reboot -f' '$W/log' && ! grep -qx sigue '$W/log' && grep -q 'no arranco bien: se volvio al anterior (a)' '$W/d/rocola-os/sistema.txt'"
pieza 'x7 z!' ""
si "probando con basura (un apagon a media escritura): no tumba al /init, cuenta como 0 y queda en 1 (rc $(cat "$W/init.rc"))" bash -c "[ '$(cuenta)' = 1 ] && grep -qx sigue '$W/log'"
pieza '' ""
si "probando vacio: queda en 1 y sigue" bash -c "[ '$(cuenta)' = 1 ] && grep -qx sigue '$W/log'"
pieza '08' ""
si "probando=08 (con cero delante, octal malo en ash): no truena y lo toma por 8 (pasa de 2: vuelve a la otra)" bash -c "[ '$(ranura)' = a ] && grep -qx 'reboot -f' '$W/log'"
pieza 99999999999999999999 ""
si "un numero enorme no desborda la cuenta: vuelve a la otra" bash -c "[ '$(ranura)' = a ] && grep -qx 'reboot -f' '$W/log'"
pieza - ""
si "sin probando (un arranque normal): no crea el archivo ni toca el arranque" bash -c "[ '$(cuenta)' = no ] && grep -qx sigue '$W/log' && [ '$(ranura)' = b ]"
pieza 1 rocola.anterior b
si "con «rocola.anterior» y esa ya como la de siempre: no cuenta ni toca nada (como antes de la 59)" bash -c "[ '$(cuenta)' = 1 ] && [ '$(ranura)' = b ] && grep -qx sigue '$W/log'"
pieza 1 rocola.anterior a
si "elegida a mano «la version anterior» (b) con la nueva (a) como la de siempre: b queda como la de siempre, a a la lista de malas y fuera probando" \
	bash -c "[ '$(ranura)' = b ] && [ '$(cuenta)' = no ] && grep -q 'sistema 10 aaaa' '$W/d/rocola-os/sistema-malas' && grep -qx sigue '$W/log'"
si "el menu de rocola-instalar lleva panic=10 en sus tres lineas «linux» (un nucleo que truena antes de /init se reinicia solo)" bash -c "[ \$(grep -c '^[[:space:]]*linux /\$OS/.*panic=10\$' '$O/usr/bin/rocola-instalar') = 3 ] && [ \$(grep -c '^[[:space:]]*linux /\$OS/' '$O/usr/bin/rocola-instalar') = 3 ]"

echo "== la hora de internet quita la de «a mano» (punto 34)"
mkdir -p "$W/bin" "$W/run"
printf '#!/bin/sh\necho "ntpd $*" >> "%s/log"\n[ -f "%s/ntpd_falla" ] && exit 1\nexit 0\n' "$W" "$W" > "$W/bin/ntpd"
printf '#!/bin/sh\nshift 2\nexec "$@"\n' > "$W/bin/nice"; chmod 755 "$W/bin/ntpd" "$W/bin/nice"
si "(la guarda) ntpd y nice son los de mentira: nada cambia la hora de esta maquina" bash -c "PATH='$W/bin':\$PATH; [ \"\$(command -v ntpd)\" = '$W/bin/ntpd' ] && [ \"\$(command -v nice)\" = '$W/bin/nice' ]"
# S99rocola: el bucle del NTP (cada 2 minutos mientras falte la marca), con /run en una carpeta de aqui
saca "$O/etc/init.d/S99rocola" 'while [ ! -f /run/rocola-hora ]; do' 'done' | sed -e 's|/run/|$RUN/|g' -e 's/done ).*/done/' > "$W/s99-pieza"
{ echo 'hwclock() { echo "hwclock $*" >> "$LOG"; }; sleep() { :; }'; cat "$W/s99-pieza"; } > "$W/s99.sh"
# rocola-actualiza: el NTP de cada hora
saca "$O/usr/bin/rocola-actualiza" 'if [ -z "$ROCOLA_SIN_HORA" ] && [ ! -f "$RUN/rocola-hora" ]; then' 'fi' > "$W/act-pieza"
{ echo 'hwclock() { echo "hwclock $*" >> "$LOG"; }; escribe_estado() { :; }; ROCOLA_SIN_HORA='; cat "$W/act-pieza"; } > "$W/act.sh"
si "las dos piezas estan (el bucle de S99rocola y el NTP de rocola-actualiza)" bash -c "grep -q 'ntpd -n -q' '$W/s99-pieza' && grep -q 'ntpd -n -q' '$W/act-pieza'"
for p in s99 act; do
	rm -f "$W/run/"* "$W/ntpd_falla"; : > "$W/log"; printf '2026-12-05 21:40\n' > "$W/run/rocola-hora-mano"
	PATH="$W/bin:$PATH" RUN="$W/run" LOG="$W/log" ROCOLA_HORA_TOPE=5 bash "$W/$p.sh" > /dev/null 2>&1
	si "$p: la hora de internet sale bien con la hora puesta a mano: la marca de internet, el reloj de la placa y SIN la de «a mano»" \
		bash -c "[ -e '$W/run/rocola-hora' ] && [ ! -e '$W/run/rocola-hora-mano' ] && grep -qx 'hwclock -w -l' '$W/log' && grep -q '^ntpd -n -q -p pool.ntp.org' '$W/log'"
done
rm -f "$W/run/"*; : > "$W/log"; touch "$W/ntpd_falla"; printf '2026-12-05 21:40\n' > "$W/run/rocola-hora-mano"
PATH="$W/bin:$PATH" RUN="$W/run" LOG="$W/log" bash "$W/act.sh" > /dev/null 2>&1
si "act: si el NTP falla, la de «a mano» se queda (y no hay marca de internet ni se toca la placa)" bash -c "[ ! -e '$W/run/rocola-hora' ] && [ -e '$W/run/rocola-hora-mano' ] && ! grep -q hwclock '$W/log'"
echo "== ntfsck pegado en el disco: el arranque no se queda esperando para siempre (la 59, sistema-2)"
# la funcion ntfsck_paso de /init tal cual, con sus archivos en una carpeta de aqui; «timeout» es de mentira y NO sale (como un ntfsck en estado D, que
# ni con KILL sale: aqui un sleep de 8 s que el killall de mentira no alcanza); el sleep del bucle es de 0,05 s para no esperar los 42 s de verdad
saca "$INIT" 'ntfsck_paso() {' '}' | sed -e 's|/ntfsck|$NT/ntfsck|g' -e 's|/dev/console|/dev/null|g' > "$W/ntfsck-pieza"
si "la pieza de /init esta (ntfsck_paso con su bucle y el abandono)" bash -c "grep -q 'abandonado' '$W/ntfsck-pieza' && grep -q 'timeout -k 10' '$W/ntfsck-pieza'"
{ echo 'timeout() { command sleep 8; return 137; }; killall() { :; }; sleep() { command sleep 0.05; }; TOPE_EF=1'
  echo 'FIN_TOTAL=$(( $(cut -d. -f1 /proc/uptime) + 3600 ))'
  cat "$W/ntfsck-pieza"
  echo 'a=$(cut -d" " -f1 /proc/uptime); r=$(ntfsck_paso -n /dev/nada); b=$(cut -d" " -f1 /proc/uptime)'
  echo 'echo "$r $a $b"'; } > "$W/ntfsck.sh"
mkdir -p "$W/nt"
sh_n=bash; [ -n "$BB" ] && sh_n="$BB ash"
NT="$W/nt" $sh_n "$W/ntfsck.sh" > "$W/ntfsck.sale" 2>&1
read -r nr na nb < "$W/ntfsck.sale"
nms=$(awk -v a="$na" -v b="$nb" 'BEGIN { printf "%d", (b - a) * 1000 }')
si "con el ntfsck pegado la funcion lo abandona («tope») y el \$(...) regresa al abandonarlo (${nms} ms; sin el arreglo, hasta que el pegado sale: 8 s)" bash -c "[ '$nr' = tope ] && [ '$nms' -lt 6000 ] && grep -q abandonado '$W/nt/ntfsck.txt'"

echo "== e2fsck repara datos.img con el NTFS marcado: no se agranda sistema.txt (la 59, sistema-3)"
{ saca "$INIT" 'apunta() {' 'apunta() {'; saca "$INIT" 'sucio() {' 'sucio() {'; saca "$INIT" '[ $r -ge 4 ] && ' '[ $r -ge 4 ] && '; } \
	| sed -e 's|/disco|$DISCO|g' -e 's|/proc/fs|$PROC/fs|g' > "$W/e2-pieza"
si "las piezas de /init estan (apunta, sucio y el renglon de la reparacion de datos.img)" bash -c "[ \$(wc -l < '$W/e2-pieza') = 3 ] && grep -q 'tuvo que repararlo' '$W/e2-pieza'"
e2() {   # e2 FORZADO VOLINFO_LINEA6 R: corre el renglon y deja el disco de mentira en $W/e2d
	rm -rf "$W/e2d" "$W/e2p"; mkdir -p "$W/e2d/rocola-os" "$W/e2p/fs/ntfs3/sda1"
	printf 'a\nb\nc\nd\ne\n%s\n' "$2" > "$W/e2p/fs/ntfs3/sda1/volinfo"
	{ echo "sync() { :; }; OS=/rocola-os; encontrado=/dev/sda1; FORZADO=$1; r=$3"; cat "$W/e2-pieza"; echo 'exit 0'; } > "$W/e2.sh"
	DISCO="$W/e2d" PROC="$W/e2p" $sh_n "$W/e2.sh" > /dev/null 2>&1
}
e2 1 clean 8
si "montado con force (FORZADO=1) y e2fsck devolvio 8: NO se escribe sistema.txt en el NTFS" bash -c "[ ! -e '$W/e2d/rocola-os/sistema.txt' ]"
e2 '' dirty 4
si "sucio al montar (volinfo dice dirty) y e2fsck devolvio 4: tampoco" bash -c "[ ! -e '$W/e2d/rocola-os/sistema.txt' ]"
e2 '' clean 4
si "con el NTFS sano y e2fsck devolvio 4: si se apunta (como antes)" bash -c "grep -q 'tuvo que repararlo (devolvio 4)' '$W/e2d/rocola-os/sistema.txt'"
e2 '' clean 1
si "con el NTFS sano y e2fsck devolvio 1 (lo de siempre tras un apagon): no se apunta en sistema.txt (como antes)" bash -c "[ ! -e '$W/e2d/rocola-os/sistema.txt' ]"

if [ -n "$BB" ]; then
	for f in s99 act; do si "sh -n (BusyBox ash) de la pieza $f" $BB ash -n "$W/$f.sh"; done
	si "sh -n (BusyBox ash) de la pieza de /init y de los guiones tocados" bash -c "$BB ash -n '$W/init.sh' && $BB ash -n '$INIT' && for g in usr/bin/rocola usr/bin/rocola-soloist usr/bin/rocola-actualiza usr/bin/rocola-instalar etc/init.d/S99rocola; do $BB ash -n '$O/'\$g || exit 1; done"
fi

echo
[ $mal = 0 ] && echo "TODO BIEN ($bien comprobaciones)" || echo "$mal MAL de $((bien + mal))"
[ $mal = 0 ]
