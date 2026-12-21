#!/bin/bash
# LA PRUEBA DE LA RED AL PRENDER (la 59, sistema-4 y sistema-10): S41red de verdad (con ip, udhcpc, hostname y sleep de mentira y un
# /sys/class/net fingido) y la espera de red y hora de rocola-soloist (sus funciones, sacadas del guion). Con el BusyBox de ROCOLA_BUSYBOX.
# No toca la red de la maquina. Cada comprobacion dice BIEN o MAL y al final cuantas. (ROCOLA_PRUEBA_OVERLAY: otros guiones, para comparar)
AQUI=$(cd "$(dirname "$0")" && pwd); REPO=$(cd "$AQUI/../../../.." && pwd)
O=${ROCOLA_PRUEBA_OVERLAY:-$REPO/sistema/board/rocola/rootfs_overlay}
BB=${ROCOLA_BUSYBOX:-$(command -v busybox)}; [ -x "$BB" ] || { echo "hace falta busybox (ROCOLA_BUSYBOX)"; exit 1; }
T=$(mktemp -d); trap 'rm -rf "$T"' EXIT
BIEN=0; MAL=0
ok() { if [ "$1" = "$2" ]; then BIEN=$((BIEN + 1)); echo "  BIEN: $3 [$1]"; else MAL=$((MAL + 1)); echo "  MAL: $3 [sale «$1», se esperaba «$2»]"; fi; }
mkdir -p "$T/bin" "$T/sys/eth0" "$T/run"
m() { printf '#!/bin/sh\n%s\n' "$2" > "$T/bin/$1"; chmod 755 "$T/bin/$1"; }
m ip ':'
m hostname 'echo rocola'
m udhcpc 'echo "$*" > '"$T"'/udhcpc.args'
# cada vuelta de espera se apunta; a la tercera el cable enlaza (si $T/enlaza existe)
m sleep 'echo s >> '"$T"'/sleeps; [ -f '"$T"'/enlaza ] && [ $(wc -l < '"$T"'/sleeps) -ge 3 ] && echo 1 > '"$T"'/sys/eth0/carrier'
red() {   # red: corre S41red start y espera a que llame a udhcpc
	rm -f "$T/udhcpc.args" "$T/sleeps"; : > "$T/sleeps"; echo "${CABLE:-1}" > "$T/sys/eth0/carrier"
	ROCOLA_RED_SYS=$T/sys ROCOLA_RED_ULTIMA=$T/red-ultima PATH=$T/bin:$PATH "$BB" sh "$O/etc/init.d/S41red" start
	for _i in $(seq 100); do [ -s "$T/udhcpc.args" ] && break; /bin/sleep 0.05; done
}
pide() { sed -n 's/.* -r \([^ ]*\) .*/\1/p' "$T/udhcpc.args"; }
vueltas() { wc -l < "$T/sleeps" | tr -d ' '; }
echo "=== (sistema-4) a que el cable enlace"
rm -f "$T/red-ultima"; CABLE=1; red; ok "$(vueltas)/$(grep -c -- '-i eth0' "$T/udhcpc.args")" "0/1" "con enlace, pide al momento"
touch "$T/enlaza"; CABLE=0; red; ok "$(vueltas)" 3 "enlaza a la tercera vuelta y pide entonces"
rm -f "$T/enlaza"; CABLE=0; red; ok "$(vueltas)/$(grep -c -- '-i eth0' "$T/udhcpc.args")" "10/1" "sin cable: 10 s y pide igual (como antes)"
CABLE=1
echo "=== (sistema-10) la direccion de la vez pasada"
rm -f "$T/red-ultima"; red; ok "$(pide)/$(grep -c -- ' -r ' "$T/udhcpc.args")" "/0" "sin red-ultima: como antes"
echo 192.168.1.57 > "$T/red-ultima"; red; ok "$(pide)" 192.168.1.57 "se pide la de la vez pasada"
for mala in basura '192.168.1' '192.168.1.300' '1.2.3.4.5' '192.168.1.57;reboot' '0.0.0.0' '192.168.1.255' '' '192..1.2'; do
	printf '%s\n' "$mala" > "$T/red-ultima"; red; ok "$(grep -c -- ' -r ' "$T/udhcpc.args")/$(grep -c -- '-p /run/udhcpc.eth0.pid' "$T/udhcpc.args")" "0/1" "«$mala» no se pide (y la red se pide igual)"
done
echo "=== (sistema-4) rocola-soloist: red y hora antes de abrirlo la primera vez"
sed -n '/^RED_ESPERA=/p; /^hay_red_y_hora() {$/,/^}/p; /^espera_red() {$/,/^}/p' "$O/usr/bin/rocola-soloist" > "$T/red.sh"
printf 'Iface\tDestination\tGateway\neth0\t00000000\t0101A8C0\n' > "$T/con-ruta"; printf 'Iface\tDestination\tGateway\neth0\t0001A8C0\t00000000\n' > "$T/sin-ruta"
soloist() {   # soloist RUTAS ESPERA [aparece]: corre espera_red dos veces; dice «vueltas/apuntes»
	rm -rf "$T/aqui"; mkdir -p "$T/aqui"; : > "$T/sleeps"; : > "$T/apuntes"
	"$BB" sh -c '
		T=$1; RUN=$T/run; AQUI=$T/aqui; ROCOLA_RUTAS=$2; ROCOLA_SOLOIST_RED=$3; A=$4
		apunta() { echo "$*" >> "$T/apuntes"; }
		duerme() { echo s >> "$T/sleeps"; [ -n "$A" ] && [ $(wc -l < "$T/sleeps") -ge "$A" ] && cp "$T/con-ruta" "$RUTAS"; return 0; }
		. "$T/red.sh"
		espera_red; espera_red' s "$T" "$1" "$2" "$3"
	echo "$(vueltas)/$(wc -l < "$T/apuntes" | tr -d ' ')"
}
ok "$(soloist "$T/con-ruta" 15)" 0/0 "con red y reloj bueno: ni espera ni apunta"
ok "$(soloist "$T/sin-ruta" 15)" 15/1 "sin red: 15 s una sola vez por encendido (la segunda llamada no espera) y se arranca igual"
cp "$T/sin-ruta" "$T/llega"; ok "$(soloist "$T/llega" 15 4)" 4/1 "la red llega a los 4 s: se arranca entonces"
ok "$(soloist "$T/sin-ruta" 0)" 0/0 "ROCOLA_SOLOIST_RED=0: como antes"
echo "=== RESUMEN: $BIEN BIEN, $MAL MAL"
[ $MAL = 0 ]
