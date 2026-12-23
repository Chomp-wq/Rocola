#!/bin/bash
# LA PRUEBA DEL SITIO APARTADO PARA LOS CREDITOS (la 59): revisa_reserva, sacada tal cual de usr/bin/rocola, con el BusyBox que se diga (BUSYBOX=RUTA, si
# no el de esta maquina) y un datos.img de verdad (ext4 hecho con las mismas opciones de mke2fs que /init, de 512 MB y de 20 GB sin escribir, montado por loop con dirsync) que se llena HASTA EL ULTIMO
# BLOQUE. Mira que el sitio se aparta (sin escribirlo), que con el disco lleno no se puede guardar, que al soltarlo si, y que no hace nada donde no debe.
#   bash prueba-reserva.sh      (hace falta root: monta; todo en su propio espacio de montajes)
if [ -z "${RES_NS:-}" ]; then RES_NS=1 exec unshare -m bash "$0" "$@"; fi
set -u
command -v "${BUSYBOX:-busybox}" > /dev/null || { echo 'falta busybox (BUSYBOX=RUTA)' >&2; exit 2; }
G=$(cd "$(dirname "$0")" && pwd); L="$G/../../../board/rocola/rootfs_overlay/usr/bin/rocola"; BB=${BUSYBOX:-busybox}
W=$(mktemp -d "${TMPDIR:-/tmp}/prueba-reserva.XXXXXX"); trap 'umount "$W/datos" 2>/dev/null; rm -rf "$W"' EXIT
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
{ echo 'apunta() { echo "$*" >> "$BITA"; }'; sed -n '/^RESERVA=/p; /^revisa_reserva() {/,/^}/p' "$L"; echo 'revisa_reserva'; } > "$W/pieza.sh"
revisa() { BITA="$W/bita" ROCOLA_RESERVA="$W/datos/.reserva" "$BB" ash "$W/pieza.sh"; }
df_kb() { df -Pk "$W/datos" | awk 'NR == 2 {print $2 - $3}'; }
estado() { echo "creditos=$1" > "$W/datos/xp/rocola_estado.txt.n" 2>/dev/null && [ -s "$W/datos/xp/rocola_estado.txt.n" ] && mv "$W/datos/xp/rocola_estado.txt.n" "$W/datos/xp/rocola_estado.txt"; }
nuevo() { umount "$W/datos" 2>/dev/null; rm -rf "$W/datos" "$W/d.img" "$W/bita"; mkdir -p "$W/datos"; : > "$W/bita"
	truncate -s "$1"M "$W/d.img"; mke2fs -q -t ext4 -L DATOS -F "$W/d.img"; mount -o loop,dirsync "$W/d.img" "$W/datos"; mkdir "$W/datos/xp"; }
llena() { fallocate -l $(( ($(df_kb) - 40960) * 1024 )) "$W/datos/lleno0" 2>/dev/null; dd if=/dev/zero of="$W/datos/lleno" bs=1M 2>/dev/null; dd if=/dev/zero of="$W/datos/lleno2" bs=4k 2>/dev/null; dd if=/dev/zero of="$W/datos/lleno3" bs=512 2>/dev/null; }
si "la pieza esta en el lanzador, y se llama cada minuto junto al recorte del registro" bash -c "[ \$(grep -c . '$W/pieza.sh') -gt 10 ] && grep -q 'recorta_registro; revisa_reserva; }' '$L'"
si "sh -n (BusyBox ash)" "$BB" ash -n "$W/pieza.sh"
for mb in 512 20480; do echo "== datos.img de $mb MB"
nuevo $mb; a=$(df_kb); t0=$(date +%s%N); revisa; ms=$(( ($(date +%s%N) - t0) / 1000000 )); b=$(df_kb)
si "con sitio de sobra: aparta 16 MB ($((a - b)) KB menos libres, $ms ms) y no apunta nada" bash -c "[ \$(wc -c < '$W/datos/.reserva') = 16777216 ] && [ $((a - b)) -ge 16384 ] && [ $((a - b)) -lt 16600 ] && [ ! -s '$W/bita' ]"
revisa; si "otra vuelta: nada" bash -c "[ $(df_kb) = $b ] && [ ! -s '$W/bita' ]"
estado 13; llena; q=$(df_kb)
si "lleno hasta el ultimo bloque (quedan $q KB): el estado nuevo no se puede guardar" bash -c "! (echo creditos=17 > '$W/datos/xp/rocola_estado.txt.n') 2>/dev/null || [ ! -s '$W/datos/xp/rocola_estado.txt.n' ]"
si "y en el disco sigue el de antes" grep -qx creditos=13 "$W/datos/xp/rocola_estado.txt"
rm -f "$W/datos/xp/rocola_estado.txt.n"; llena; revisa; c=$(df_kb)
si "la vuelta siguiente suelta lo apartado (quedan $c KB) y lo apunta una vez" bash -c "[ ! -e '$W/datos/.reserva' ] && [ $c -ge 16000 ] && [ \$(grep -c 'los datos estan llenos' '$W/bita') = 1 ]"
estado 17; si "y ya se guarda" grep -qx creditos=17 "$W/datos/xp/rocola_estado.txt"
revisa; revisa; si "con poco sitio no se aparta otra vez ni se repite el aviso" bash -c "[ ! -e '$W/datos/.reserva' ] && [ \$(grep -c . '$W/bita') = 1 ]"
rm -f "$W"/datos/lleno*; revisa; si "al hacer sitio se aparta otra vez" test -s "$W/datos/.reserva"
umount "$W/datos"; e2fsck -fn "$W/d.img" > "$W/fsck" 2>&1; si "e2fsck: el ext4 queda sano" test $? = 0
done; echo "== donde no debe"
nuevo 100; revisa; si "un datos.img chico (100 MB): no se aparta" test ! -e "$W/datos/.reserva"
umount "$W/datos"; revisa; si "sin los datos montados aparte: no hace nada" bash -c "[ ! -e '$W/datos/.reserva' ] && [ ! -s '$W/bita' ]"
echo; if [ "$mal" = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; fi
[ "$mal" = 0 ]
