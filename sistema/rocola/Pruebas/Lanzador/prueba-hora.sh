#!/bin/bash
# LA PRUEBA DE rocola-hora (2-12-2026, mejora «Poner la fecha y la hora a mano»): el guion del sistema que pone la hora de internet o a mano
# (usr/bin/rocola-hora), con el BusyBox de esta maquina («busybox ash»; nada de bashismos en el guion: sh -n tambien).
#   bash prueba-hora.sh
# NUNCA SE CAMBIA LA HORA DE ESTA MAQUINA: el guion toma date, hwclock y ntpd de ROCOLA_HORA_DATE, ROCOLA_HORA_HWCLOCK y ROCOLA_HORA_NTPD (la
# ruta de un programa de mentira que solo apunta lo que le piden; el shell de BusyBox corre esos tres como applets sin pasar por el PATH, asi
# que un «falso delante en el PATH» NO sirve) y, por si alguna vez faltara una de las tres, esta prueba se niega a correr el guion sin ellas y
# lo corre en un espacio de procesos aparte (unshare -p). Cada comprobacion dice BIEN o MAL.
if [ -z "${HORA_NS:-}" ]; then HORA_NS=1 exec unshare -p -f --mount-proc bash "$0" "$@"; fi
set -u
G=$(cd "$(dirname "$0")" && pwd); SIS=$(cd "$G/../../.." && pwd)
HORA="$SIS/board/rocola/rootfs_overlay/usr/bin/rocola-hora"
W=$(mktemp -d); trap 'rm -rf "$W"' EXIT
mkdir -p "$W/run"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
# los tres programas de mentira: apuntan en $W/log lo que les piden; el date de mentira solo contesta la hora de ahora para «+FORMATO»
cat > "$W/date" <<EOF
#!/bin/sh
echo "date: \$*" >> "$W/log"
[ "\$1" = -s ] && { [ -f "$W/date_falla" ] && exit 1; exit 0; }
exec /bin/date "\$@"
EOF
cat > "$W/hwclock" <<EOF
#!/bin/sh
echo "hwclock: \$*" >> "$W/log"
exit 0
EOF
cat > "$W/ntpd" <<EOF
#!/bin/sh
echo "ntpd: \$*" >> "$W/log"
[ -f "$W/ntpd_falla" ] && exit 1
exit 0
EOF
chmod 755 "$W/date" "$W/hwclock" "$W/ntpd"
export ROCOLA_RUN="$W/run" ROCOLA_HORA_DATE="$W/date" ROCOLA_HORA_HWCLOCK="$W/hwclock" ROCOLA_HORA_NTPD="$W/ntpd"
# (la guarda: sin los tres falsos no se corre nada)
[ -x "$ROCOLA_HORA_DATE" ] && [ -x "$ROCOLA_HORA_HWCLOCK" ] && [ -x "$ROCOLA_HORA_NTPD" ] || { echo "MAL   faltan los programas de mentira: no se corre nada"; exit 1; }
hora() { : > "$W/log"; busybox ash "$HORA" "$@" > "$W/sale" 2>&1; echo $? > "$W/rc"; }
rc() { cat "$W/rc"; }
sale() { cat "$W/sale"; }
llamadas() { grep -c "^$1:" "$W/log"; }

si "sh -n (BusyBox ash) del guion" busybox ash -n "$HORA"
si "no usa stat ni bashismos ([[ ]], local, arreglos)" bash -c "! grep -nE '\\bstat\\b|\\[\\[|^[[:space:]]*local |\\\$\\{[a-z]+\\[' '$HORA'"

echo "== poner: lo que SI vale"
touch "$W/run/rocola-hora"   # (revision 51, G7) la de internet de antes se quita al poner la hora a mano
hora poner 2026-12-05 21:40
si "2026-12-05 21:40: sale con 0 y dice «bien»" bash -c "[ $(rc) = 0 ] && grep -q '^bien: la hora quedo en 2026-12-05 21:40' '$W/sale'"
si "puso el reloj UNA vez, con la hora local y los segundos en 00" bash -c "[ $(llamadas date) = 1 ] && grep -qx 'date: -s 2026-12-05 21:40:00' '$W/log'"
si "y lo guardo en el reloj de la placa en hora local (hwclock -w -l, como S99rocola)" bash -c "grep -qx 'hwclock: -w -l' '$W/log'"
si "deja la marca de «a mano» con lo que se puso y QUITA la de internet (la hora se corrige sola cuando llegue)" bash -c "[ \"\$(cat '$W/run/rocola-hora-mano')\" = '2026-12-05 21:40' ] && [ ! -e '$W/run/rocola-hora' ]"
hora poner 2028-02-29 00:00
si "29 de febrero de 2028 (bisiesto), a las 00:00: vale (los ceros del octal no estorban)" bash -c "[ $(rc) = 0 ] && grep -qx 'date: -s 2028-02-29 00:00:00' '$W/log'"
hora poner 2026-08-09 08:09
si "mes 08, dia 09, 08:09 (cifras que en una cuenta de ash serian octales malas): vale" bash -c "[ $(rc) = 0 ] && grep -qx 'date: -s 2026-08-09 08:09:00' '$W/log'"
hora poner 2099-12-31 23:59
si "el ultimo minuto de 2099: vale" bash -c "[ $(rc) = 0 ]"

echo "== poner: lo que NO vale (el reloj no se toca: ninguna llamada a date -s ni a hwclock)"
rechaza() {   # rechaza ARG...: sale con 1 y «mal», sin tocar el reloj
	local d="$1"; shift
	hora "$@"
	si "$d" bash -c "[ $(rc) = 1 ] && grep -q '^mal: ' '$W/sale' && [ $(llamadas date) = 0 ] && [ $(llamadas hwclock) = 0 ]"
}
rechaza "2025-12-31 23:59 (de antes de 2026)" poner 2025-12-31 23:59
rechaza "2000-01-01 00:00 (la fecha de una placa sin pila)" poner 2000-01-01 00:00
rechaza "2100-01-01 00:00 (despues de 2099)" poner 2100-01-01 00:00
rechaza "0026-01-01 00:00 (un octal disfrazado de ano)" poner 0026-01-01 00:00
rechaza "2026-02-29 12:00 (2026 no es bisiesto)" poner 2026-02-29 12:00
rechaza "2027-02-29 12:00" poner 2027-02-29 12:00
rechaza "2026-04-31 (abril tiene 30)" poner 2026-04-31 12:00
rechaza "2026-13-01 (mes 13)" poner 2026-13-01 12:00
rechaza "2026-00-10 (mes 0)" poner 2026-00-10 12:00
rechaza "2026-05-00 (dia 0)" poner 2026-05-00 12:00
rechaza "2026-05-32 (dia 32)" poner 2026-05-32 12:00
rechaza "2026-05-10 24:00 (hora 24)" poner 2026-05-10 24:00
rechaza "2026-05-10 12:60 (minuto 60)" poner 2026-05-10 12:60
rechaza "fecha con letras" poner 2026-05-1a 12:00
rechaza "fecha con una orden pegada (2026-05-10;reboot)" poner '2026-05-10;reboot' 12:00
rechaza "hora con una orden pegada" poner 2026-05-10 '12:00;reboot'
rechaza "hora con un comando entre comillas (\$(reboot))" poner 2026-05-10 '$(reboot)'
rechaza "una sola cifra (2026-5-10)" poner 2026-5-10 12:00
rechaza "hora sin minutos" poner 2026-05-10 12
rechaza "numeros negativos" poner -2026-05-10 12:00
hora poner 2026-05-10
si "faltan argumentos: uso y 2, sin tocar nada" bash -c "[ $(rc) = 2 ] && grep -q '^uso:' '$W/sale' && [ $(llamadas date) = 0 ]"
hora poner 2026-05-10 12:00 extra
si "sobran argumentos: uso y 2, sin tocar nada" bash -c "[ $(rc) = 2 ] && [ $(llamadas date) = 0 ]"
hora
si "sin nada: uso y 2" bash -c "[ $(rc) = 2 ] && grep -q '^uso:' '$W/sale'"
hora apagar
si "una orden que no es suya (apagar): uso y 2, sin tocar nada" bash -c "[ $(rc) = 2 ] && [ $(llamadas date) = 0 ] && [ $(llamadas hwclock) = 0 ]"
touch "$W/date_falla"; hora poner 2026-12-06 10:00
si "si date -s falla, lo dice y no apunta la marca ni toca la placa" bash -c "[ $(rc) = 1 ] && grep -q '^mal: no se pudo poner la hora' '$W/sale' && [ $(llamadas hwclock) = 0 ] && [ \"\$(cat '$W/run/rocola-hora-mano')\" = '2099-12-31 23:59' ]"
rm -f "$W/date_falla"

echo "== internet"
hora internet
si "ntpd sale bien: 0, «bien», la marca de internet, el reloj de la placa, y quita la de «a mano»" bash -c "[ $(rc) = 0 ] && grep -q '^bien: la hora salio de internet' '$W/sale' && [ -e '$W/run/rocola-hora' ] && [ ! -e '$W/run/rocola-hora-mano' ] && grep -qx 'hwclock: -w -l' '$W/log'"
si "ntpd con los mismos argumentos que S99rocola y rocola-actualiza (-n -q -p pool.ntp.org)" bash -c "grep -qx 'ntpd: -n -q -p pool.ntp.org' '$W/log'"
rm -f "$W/run/rocola-hora"; touch "$W/ntpd_falla"; printf '2026-12-05 21:40\n' > "$W/run/rocola-hora-mano"
hora internet
si "ntpd falla: 1, «mal», sin la marca de internet, sin tocar la placa y SIN quitar la de «a mano»" bash -c "[ $(rc) = 1 ] && grep -q '^mal: no se pudo traer la hora de internet' '$W/sale' && [ ! -e '$W/run/rocola-hora' ] && [ -e '$W/run/rocola-hora-mano' ] && [ $(llamadas hwclock) = 0 ]"
hora internet ya
si "«internet» con argumentos de mas: uso y 2" bash -c "[ $(rc) = 2 ]"

echo
[ $mal = 0 ] && echo "TODO BIEN ($bien comprobaciones)" || echo "$mal MAL de $((bien + mal))"
[ $mal = 0 ]
