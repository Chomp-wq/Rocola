#!/bin/bash
# LOS CREDITOS Y LA FILA CON LOS DATOS LLENOS (la 59, 24-12-2026): la rocola suelta ella misma lo apartado (.reserva) y guarda en ese momento.
#   bash reserva.sh PROGRAMA [PROGRAMA_DE_ANTES]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA. Con el segundo se ve que ANTES la moneda no quedaba guardada (esperaba a la vuelta
#   de cada minuto del lanzador, que aqui no corre).
# Hace falta root: un datos.img de verdad (ext4 con dirsync por loop, como el de la rocola), con sus 16 MB apartados. Con la rocola ya abierta se llena
# HASTA EL ULTIMO BLOQUE; despues entra una moneda (4 creditos) y se pone una cancion, y se corta con SIGKILL (como un corte de luz). Se mira lo que quedo
# en el disco tras desmontar y volver a montar. Y sin nada apartado: el fallo se apunta y se reintenta, como siempre.
#   W (carpeta de trabajo), DATOS0 (datos con musica/ y rocola_teclas.txt)
if [ -z "${RES_NS:-}" ]; then RES_NS=1 exec unshare -m bash "$0" "$@"; fi
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}" ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_CATALOGO_URL=http://127.0.0.1:7/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:7
set -u
prog="${1:?uso: reserva.sh PROGRAMA [PROGRAMA_DE_ANTES]}"; antes="${2:-}"
W=${W:-/tmp/prueba-guarda-reserva}; DATOS0=${DATOS0:-/tmp/rocola-infinito/datos0}
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
umount "$W/datos" 2>/dev/null; rm -rf "$W"; mkdir -p "$W/datos"; trap 'umount "$W/datos" 2>/dev/null; rm -rf "$W"' EXIT
libre_kb() { df -Pk "$W/datos" | awk 'NR == 2 {print $2 - $3}'; }
guardado() { { tr -d '\r' < "$W/datos/xp/rocola_estado.txt"; } 2>/dev/null; }
estado() { guardado | sed -n "s/^$1=//p"; }
llena() { fallocate -l $(( ($(libre_kb) - 40960) * 1024 )) "$W/datos/lleno0" 2>/dev/null; for b in 1M 4k 512; do dd if=/dev/zero of="$W/datos/lleno-$b" bs=$b 2>/dev/null; done; sync; }
# corre NOMBRE PROGRAMA APARTADO(si|no): deja VIO (creditos guardados a los 3 s de la moneda) y lo que hay tras el corte
corre() {
	local p=$2 R i; umount "$W/datos" 2>/dev/null; rm -f "$W/d.img"; truncate -s 700M "$W/d.img"; mke2fs -q -t ext4 -F "$W/d.img"; mount -o loop,dirsync "$W/d.img" "$W/datos" || return 1
	mkdir -p "$W/datos/xp" "$W/run-$1"; cp -r "$DATOS0"/. "$W/datos/xp/"; printf 'spotify=0\n' > "$W/datos/xp/rocola_os.txt"
	[ "$3" = si ] && fallocate -l 16M "$W/datos/.reserva"
	if [ "${p#aot:}" != "$p" ]; then set -- "$1" "$(cd "${p#aot:}" && pwd)/rocola-xp"; else set -- "$1" dotnet "$(cd "$p" && pwd)/rocola-xp.dll"; fi
	local n=$1; shift
	( cd "$W/datos/xp" && exec env ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_DATOS="$W/datos/xp" ROCOLA_RUN="$W/run-$n" ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 ROCOLA_CAPTURA_SALE=0 ROCOLA_OS=1 \
		ROCOLA_PULSA="24:67,28:39,29:13,30.5:13" "$@" > "$W/salida-$n.txt" 2>&1 ) & R=$!
	sleep 14; llena; LIBRE=$(libre_kb)
	sleep 13; VIO=$(estado creditos)   # (la moneda entro a los 24 s)
	sleep 8; kill -KILL $R 2>/dev/null; wait $R 2>/dev/null
	umount "$W/datos"; mount -o loop,dirsync "$W/d.img" "$W/datos"
	TRAS="$(estado creditos)/$(guardado | grep -c '^sonando=\|^cola=')/$([ -f "$W/datos/.reserva" ] && echo apartado || echo suelto)"
	echo "      ($n: lleno con $LIBRE KB que nadie puede usar; a los 3 s de la moneda, creditos guardados «$VIO»; tras el corte «$TRAS»)"
}
corre nuevo "$prog" si
si "a los 3 s de la moneda ya estan guardados los 4 creditos" [ "$VIO" = 4 ]
si "tras cortarla: 3 creditos, la cancion puesta y lo apartado suelto" [ "$TRAS" = 3/1/suelto ]
si "queda en la bitacora" grep -q 'se suelta lo apartado' "$W/datos/xp/rocola_os_bitacora.txt"
corre sin-apartado "$prog" no
si "sin nada apartado: no se puede guardar, la rocola sigue y el fallo se apunta una vez" bash -c "[ '$VIO' != 4 ] && ! grep -q 'Unhandled exception' '$W/salida-sin-apartado.txt'"
if [ -n "$antes" ]; then corre antes "$antes" si; si "la de ANTES: con el sitio apartado y sin soltar, la moneda no quedaba guardada" bash -c "[ '$VIO' != 4 ] && [ '${TRAS##*/}' = apartado ]"; fi
echo "bien $bien, mal $mal"; [ $mal = 0 ]
