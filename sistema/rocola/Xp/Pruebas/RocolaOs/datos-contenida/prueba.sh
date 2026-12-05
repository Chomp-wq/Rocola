#!/bin/bash
# LA PRUEBA DE «LO GRANDE, CONTENIDO» (la 48.1, 5-12-2026; Nativo/DatosGrandes.cs, RocolaOs/RocolaOs.DatosContenida*.cs): la orden --prueba-datos-contenida con carpetas falsas, y la
# rocola entera fuera de pantalla (1024x768, llvmpipe, sin sonido, con un servidor falso que apunta cada peticion) con una biblioteca de prueba de 10 discos con portada y tres
# respaldos viejos, CON y SIN la marca de «disco sin revisar», comparando lo que cae en la carpeta de datos con lo que cae con el programa de antes (la base 2a24854e).
#   bash prueba.sh PROGRAMA [REFERENCIA]
#   PROGRAMA: la carpeta con rocola-xp.dll; REFERENCIA: la del programa de antes (opcional)
#   DATOS0: los datos de partida, W: donde se trabaja, SEG: segundos que vive la rocola (60), DISCOS: cuantos discos (10)
set -u
prog="${1:?uso: prueba.sh PROGRAMA [REFERENCIA]}"; ref="${2:-}"
G=$(cd "$(dirname "$0")" && pwd)
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
W=${W:-/root/rocola-trabajo/s481/prueba-contenida}
SEG=${SEG:-60}; DISCOS=${DISCOS:-10}
export ROCOLA_CLIMA_API="http://127.0.0.1:7" ROCOLA_LUGAR_API="http://127.0.0.1:7/lugar" ROCOLA_LETRA_API="http://127.0.0.1:7" ROCOLA_GENIUS_API="http://127.0.0.1:7"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
rm -rf "$W"; mkdir -p "$W"
RX() { dotnet "$(cd "$1" && pwd)/rocola-xp.dll" "${@:2}"; }
# ---- 1. la orden
D="$W/orden"; mkdir -p "$D/datos" "$D/run"
echo "== --prueba-datos-contenida"
ROCOLA_OS=1 ROCOLA_DATOS="$D/datos" ROCOLA_RUN="$D/run" ROCOLA_RESPALDO_MARGEN_MB=0 RX "$prog" --prueba-datos-contenida 2>&1 | tee "$W/orden.log" | grep -E "^(BIEN|MAL|resumen)"
si "la orden: todo bien" grep -q "0 mal" "$W/orden.log"
rm -rf "$D"
# ---- 2. el servidor falso (catalogo, portadas, API de Spotify)
P=$(python3 -c 'import socket; s=socket.socket(); s.bind(("127.0.0.1",0)); print(s.getsockname()[1]); s.close()')
python3 "$G/servidor.py" "$P" "$W/peticiones.txt" & SRV=$!
trap 'kill $SRV 2>/dev/null' EXIT
sleep 1
# ---- 3. la rocola entera
python3 "$G/biblioteca.py" "$DATOS0" "$W/datos-base" "$DISCOS"
corre() {   # corre NOMBRE PROGRAMA CON_MARCA(0|1)
	local n="$1" p="$2" marca="$3" d="$W/$1"
	rm -rf "$d"; mkdir -p "$d/run"; cp -r "$W/datos-base" "$d/datos"
	printf 'spotify=1\n' > "$d/datos/rocola_os.txt"; printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$d/datos/rocola_spotify_api.txt"; chmod 600 "$d/datos/rocola_spotify_api.txt"
	local i; for i in 1 2 3; do mkdir -p "$d/datos/respaldo/2026-11-0${i}_000000000_viejo$i"; echo viejo > "$d/datos/respaldo/2026-11-0${i}_000000000_viejo$i/rocola_config.txt"; touch -d "2026-11-0$i" "$d/datos/respaldo/2026-11-0${i}_000000000_viejo$i"; done
	[ "$marca" = 1 ] && echo /dev/sda1 > "$d/run/rocola-disco-revisar"
	: > "$W/peticiones.txt"
	( cd "$d" && exec env ROCOLA_OS=1 ROCOLA_DATOS="$d/datos" ROCOLA_RUN="$d/run" ROCOLA_ALSA=null ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_CATALOGO_ESPERA_S=0 \
	  ROCOLA_SPOTIFY_API="http://127.0.0.1:$P/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:$P" ROCOLA_CATALOGO_URL="http://127.0.0.1:$P/catalogo" ROCOLA_PORTADAS_CATALOGO="http://127.0.0.1:$P" \
	  ROCOLA_DATOS_CHICOS_MB=1 ROCOLA_RESPALDO_MARGEN_MB=1 timeout -s TERM "$SEG" dotnet "$(cd "$p" && pwd)/rocola-xp.dll" > "$d/salida.log" 2>&1 )
	cp "$W/peticiones.txt" "$d/peticiones.txt"
}
cuenta_mini() { find "$1/datos" -path '*rocola_miniaturas*' -type f 2>/dev/null | wc -l; }
cuenta_resp() { find "$1/datos/respaldo" -mindepth 1 -maxdepth 1 -type d -name '20*' 2>/dev/null | wc -l; }
cat_pide() { grep -c "/catalogo/" "$1/peticiones.txt" 2>/dev/null; }
resumen() { echo "  $1: miniaturas en datos $(cuenta_mini "$W/$1"), respaldos $(cuenta_resp "$W/$1"), peticiones al catalogo $(cat_pide "$W/$1"), carpeta del catalogo: $([ -d "$W/$1/datos/catalogo" ] && echo si || echo no), previews32: $([ -e "$W/$1/datos/rocola_miniaturas/previews32-v1.bin" ] && echo si || echo no)"; }
echo "== la rocola entera, con la marca"
corre nuevo-marca "$prog" 1; resumen nuevo-marca
si "con la marca: ninguna miniatura nueva en datos" test "$(cuenta_mini "$W/nuevo-marca")" -eq 0
si "con la marca: UN solo respaldo (el nuevo; los tres viejos se fueron)" test "$(cuenta_resp "$W/nuevo-marca")" -eq 1
si "con la marca: no crea previews32-v1.bin" test ! -e "$W/nuevo-marca/datos/rocola_miniaturas/previews32-v1.bin"
si "con la marca: no crea la carpeta del catalogo" test ! -d "$W/nuevo-marca/datos/catalogo"
si "con la marca: ninguna peticion al catalogo ni a las portadas" test "$(cat_pide "$W/nuevo-marca")" -eq 0
si "con la marca: la bitacora dice que el catalogo no se baja" grep -q "el catalogo no se baja" "$W/nuevo-marca/datos/rocola_os_bitacora.txt"
echo "== la rocola entera, sin la marca (como hoy)"
corre nuevo-libre "$prog" 0; resumen nuevo-libre
si "sin la marca: hay miniaturas (control)" test "$(cuenta_mini "$W/nuevo-libre")" -gt 0
si "sin la marca: tres respaldos como XP" test "$(cuenta_resp "$W/nuevo-libre")" -eq 3
si "sin la marca: el catalogo SI pregunta a la red (control)" test "$(cat_pide "$W/nuevo-libre")" -gt 0
si "sin la marca: la carpeta del catalogo se crea (control)" test -d "$W/nuevo-libre/datos/catalogo"
if [ -n "$ref" ]; then
	echo "== el programa de antes, con la marca y sin ella"
	corre ref-marca "$ref" 1; resumen ref-marca
	corre ref-libre "$ref" 0; resumen ref-libre
	si "sin la marca: las mismas miniaturas que el programa de antes" test "$(cuenta_mini "$W/nuevo-libre")" -eq "$(cuenta_mini "$W/ref-libre")"
	si "sin la marca: los mismos respaldos que el programa de antes" test "$(cuenta_resp "$W/nuevo-libre")" -eq "$(cuenta_resp "$W/ref-libre")"
	si "sin la marca: la misma carpeta del catalogo que el programa de antes" test "$([ -d "$W/nuevo-libre/datos/catalogo" ] && echo si)" = "$([ -d "$W/ref-libre/datos/catalogo" ] && echo si)"
	si "(control) con la marca el programa de antes SI escribia miniaturas" test "$(cuenta_mini "$W/ref-marca")" -gt 0
	si "(control) con la marca el programa de antes dejaba los tres respaldos o mas" test "$(cuenta_resp "$W/ref-marca")" -ge 3
fi
echo "resumen: $bien bien y $mal mal"
[ "$mal" -eq 0 ]
