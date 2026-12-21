#!/bin/bash
# LA PRUEBA DE PEDIR DESDE EL TELEFONO CON SPOTIFY (la 55, encargo TF): la rocola entera fuera de pantalla con la API web de Spotify FALSA (catalogo/ApiFalsa) y el Soloist FALSO (spotify-xp/SoloistFalso)
# abierto por su vigilante falso (NUNCA el Soloist de verdad) y el «telefono» es curl contra 127.0.0.1. Complementa pedir.sh (que prueba lo de la musica de la rocola).
#   bash pedir-spotify.sh PROGRAMA [escenas]    escenas: falla (la 59: la API que tarda), spotify (buscar en Spotify, poner, la fila, quitar una puesta por el telefono) y rechaza (Soloist rechaza el play: el credito del telefono NO se devuelve)
#   API, FALSO, D0, W, PUERTO
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SX="$G/../spotify-xp"
prog="${1:?uso: pedir-spotify.sh PROGRAMA [escenas]}"; shift
escenas="${*:-spotify rechaza}"
API=${API:-/root/rocola-trabajo/fase11/catalogo/api-falsa}
FALSO=${FALSO:-/root/rocola-trabajo/fase11/catalogo/falso}
D0=${D0:-/root/rocola-trabajo/obra49-AR/w/datos0}
W=${W:-/root/rocola-trabajo/v55/TF-ws}
PUERTO=${PUERTO:-18771}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W/alsa"
[ -f "$API/api-falsa.dll" ] && [ -f "$FALSO/soloist-falso.dll" ] || { echo "MAL   faltan la API falsa o el Soloist falso compilados ($API, $FALSO): corre antes catalogo/prueba.sh"; exit 1; }
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || { echo "MAL   no compila la tarjeta con reloj"; exit 1; }
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
J1() { python3 -c 'import sys,json; d=json.load(sys.stdin); print(eval(sys.argv[1], {"d": d}))' "$1" 2>/dev/null; }
PY() { python3 -c 'import json,sys; d=json.load(open(sys.argv[1])); sys.exit(0 if eval(sys.argv[2], {"d": d}) else 1)' "$1" "$2" 2>/dev/null; }
H() { curl -s --noproxy '*' --max-time 20 "$@"; }
F3=17+114
PF3="7.0:$F3,9.5:toca:UnicaSeccion:telefono,15:toca:UnicaListo"
P=$((20000 + $$ % 20000)); PID=0; VIG=0; APIPID=0
datos() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$D0"/. "$d"/; { for k in acaba_de_sonar ya_en_cola portada_paquete respaldo_usb telefono_semana revisa_biblioteca esconder nostalgia_dia_como_hoy nostalgia_decadas nostalgia_ficha_anio algo_paso anuncio_bar telefono_seguro telefono_roles telefono_pedir celular_nuevo; do echo "$k=0"; done; printf 'spotify=1\ntelefono_pedir=1\n'; } > "$d/rocola_os.txt"
  printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$d/rocola_spotify_api.txt"; chmod 600 "$d/rocola_spotify_api.txt"; echo "$d"; }
apifalsa() { local o="$W/$1/api"; mkdir -p "$o"; P=$((P + 1)); dotnet "$API/api-falsa.dll" $P "$o" id-de-prueba secreto-de-prueba refresco-1 > "$o/salida.txt" 2>&1 & APIPID=$!
  for i in $(seq 1 100); do [ -f "$o/listo" ] && break; sleep 0.1; done; : > "$o/peticiones.txt"; }
arranca() {   # NOMBRE DATOS SEGUNDOS [VAR=valor ...]
  local n="$1" d="$2" seg="$3"; shift 3
  local o="$W/$n"; mkdir -p "$o/run" "$o/soloist"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$W/alsa/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" > "$o/alsa.conf"
  ( cd "$d" && exec env -u ROCOLA_PANTALLA ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="$PF3" \
      ROCOLA_CAPTURA_SALE=0 ROCOLA_SPOTIFY_API="http://127.0.0.1:$P/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:$P" ROCOLA_RED_PRUEBA=0 \
      ROCOLA_CATALOGO_URL="http://127.0.0.1:$P/catalogo" ROCOLA_PORTADAS_CATALOGO="http://127.0.0.1:$P" \
      ROCOLA_SOLOIST_DATOS="$o/soloist" ROCOLA_SOLOIST_BIN="$SX/vigilante-falso.sh" SOLOIST_FALSO_BIN="$FALSO" SOLOIST_FALSO_LOG="$o/falso.txt" VIGILANTE_FALSO_LOG="$o/vigilante.txt" \
      ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PUERTO ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff ROCOLA_TELEFONO_PROV_ARCHIVO="$o/prov.txt" \
      "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  PID=$!
  ( sleep "$seg"; kill -TERM $PID 2>/dev/null; sleep 30; kill -KILL $PID 2>/dev/null ) >/dev/null 2>&1 & VIG=$!
}
fin() { wait $PID 2>/dev/null; echo $? > "$W/$1/salio"; kill $VIG 2>/dev/null; wait $VIG 2>/dev/null; kill $APIPID 2>/dev/null; wait $APIPID 2>/dev/null; }
espera_puerto() { local i; for i in $(seq 1 300); do curl -s -o /dev/null --max-time 2 "http://127.0.0.1:$PUERTO/" 2>/dev/null && return 0; kill -0 $PID 2>/dev/null || return 1; sleep 0.2; done; return 1; }
espera_prov() { local i; for i in $(seq 1 150); do [ -s "$W/$1/prov.txt" ] && return 0; sleep 0.2; done; return 1; }
enlaza() { espera_puerto && espera_prov "$1" || return 1; local B=http://127.0.0.1:$PUERTO PR; PR=$(cat "$W/$1/prov.txt"); K=$(H -X POST "$B/e/$PR/enlaza?nombre=Telefono%20de%20prueba" | J1 'd.get("llave","")'); T=$B/t/$K; [ "${#K}" = 43 ]; }
estado() { H "$T/api/estado"; }
pm() { H -X POST "$T/api/pedir/$1"; sleep 0.3; }
busca() { H "$T/api/pedir/buscar?q=$(python3 -c 'import sys,urllib.parse;print(urllib.parse.quote(sys.argv[1]))' "$1")"; }
plays() { grep -P '\torden\t' "$1/falso.txt" 2>/dev/null | grep '"play"' | grep -o 'spotify:track:[A-Za-z0-9]*' | tr '\n' ' '; }
# busca TEXTO hasta que Spotify contesta (estado ok) o se acaba el intento; deja el JSON en $1
busca_sp() { local f="$1" q="$2" i; for i in $(seq 1 10); do busca "$q" > "$f"; [ "$(J1 'd["busca"]["spotify"]["estado"]' < "$f")" = ok ] && return 0; sleep 1.5; done; return 1; }
idsp() { python3 -c 'import sys,json; b=json.load(open(sys.argv[1]))["busca"]["spotify"]["lista"]; i=int(sys.argv[2]); print(b[i]["id"] if len(b)>i else "")' "$1" "$2"; }

if [[ " $escenas " == *" spotify "* ]]; then
  echo "== spotify (buscar en Spotify desde el telefono, poner, fila, quitar la que puso el telefono)"
  d=$(datos spotify); apifalsa spotify; arranca spotify "$d" 120
  if enlaza spotify; then
    sleep 4
    si "spotify: con la clave, Spotify disponible en el estado de pedir" test "$(estado | J1 'd["pedir"]["spotify"]["ok"]')" = True
    busca_sp "$W/spotify/b.json" inventad; si "spotify: buscar «inventad» trae canciones de Spotify (la API falsa) en menos de 15 s" PY "$W/spotify/b.json" 'd["busca"]["spotify"]["estado"]=="ok" and len(d["busca"]["spotify"]["lista"])>=2'
    id1=$(idsp "$W/spotify/b.json" 0); id2=$(idsp "$W/spotify/b.json" 1)
    pm "poner?id=$id1" > "$W/spotify/p1.json"
    si "spotify: poner una de Spotify: entra, de «telefono», y los creditos siguen en 0 (se creo uno y se gasto)" PY "$W/spotify/p1.json" 'd["resultado"]["ok"] and d["pedir"]["creditos"]==0 and (d["pedir"]["suena"] or {}).get("de")=="telefono"'
    sleep 3
    si "spotify: Soloist recibio el play de esa cancion" test -n "$(plays "$W/spotify")"
    si "spotify: el estado vivo la guarda como de telefono (T), no como de un cliente: tras un apagon no vuelve como credito" bash -c "grep -q '^sonando=T|spotify:' '$d/rocola_estado.txt' && ! grep -qE '^(sonando|cola)=S\\|spotify:' '$d/rocola_estado.txt'"
    pm "poner?id=$id2" > "$W/spotify/p2.json"
    si "spotify: la segunda espera en la fila, de telefono, creditos 0" PY "$W/spotify/p2.json" 'len(d["pedir"]["cola"])==1 and d["pedir"]["cola"][0]["de"]=="telefono" and d["pedir"]["creditos"]==0'
    si "spotify: y la segunda, en la fila, tambien (T)" bash -c "grep -q '^cola=T|spotify:' '$d/rocola_estado.txt' && ! grep -qE '^(sonando|cola)=S\\|spotify:' '$d/rocola_estado.txt'"
    k=$(J1 'd["pedir"]["cola"][0]["k"]' < "$W/spotify/p2.json"); pm "quitar?k=$k" > "$W/spotify/q.json"
    si "spotify: quitar la que puso el telefono no devuelve nada (creditos 0) y la fila queda vacia" PY "$W/spotify/q.json" 'd["pedir"]["cola"]==[] and d["pedir"]["creditos"]==0'
    sleep 1; cp "$d/rocola_spotify.txt" "$W/spotify/nucleo.txt" 2>/dev/null; cp "$d/rocola_os_bitacora.txt" "$W/spotify/bitacora.txt" 2>/dev/null
    si "spotify: el nucleo cobro UNA (COBRADA) por la primera y la bitacora dice que la puso el telefono" bash -c "grep -c 'COBRADA spotify:track' '$W/spotify/nucleo.txt' | grep -q '^[12]\$' && grep -q 'puso «' '$W/spotify/bitacora.txt'"
  else echo "MAL   spotify: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin spotify
fi

if [[ " $escenas " == *" rechaza "* ]]; then
  echo "== rechaza (Soloist rechaza el play: el credito que creo el telefono NO se devuelve)"
  d=$(datos rechaza); apifalsa rechaza; arranca rechaza "$d" 90 SOLOIST_FALSO_RECHAZA=spotify:track:can0000
  if enlaza rechaza; then
    sleep 4; busca_sp "$W/rechaza/b.json" inventad; id1=$(idsp "$W/rechaza/b.json" 0)
    pm "poner?id=$id1" > "$W/rechaza/p1.json"
    for i in 1 2 3 4 5 6; do sleep 2; estado > "$W/rechaza/e$i.json"; done
    sleep 8; estado > "$W/rechaza/e9.json"; cp "$d/rocola_spotify.txt" "$W/rechaza/nucleo.txt" 2>/dev/null
    si "rechaza: la rocola la acepto al pedirla (el credito se creo y se gasto)" PY "$W/rechaza/p1.json" 'd.get("resultado",{}).get("ok")'
    si "rechaza: Soloist rechazo el play y el nucleo lo vio (su bitacora lo dice)" grep -q 'acabo spotify:track:can0000.*Soloist rechazo el play' "$W/rechaza/nucleo.txt"
    si "rechaza: pero los creditos siguen en 0: el credito del telefono no se devolvio" test "$(J1 'd["pedir"]["creditos"]' < "$W/rechaza/e9.json")" = 0
    si "rechaza: el nucleo no devuelve nada (ningun DEVUELTA): la puso un telefono" bash -c "! grep -q 'DEVUELTA' '$W/rechaza/nucleo.txt'"
  else echo "MAL   rechaza: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin rechaza
fi
if [[ " $escenas " == *" falla "* ]]; then
  echo "== falla (la 59: Spotify no contesta a tiempo: el telefono no se queda en «buscando»; y con la red normal, dos telefonos no se estorban)"
  d=$(datos falla); apifalsa falla; arranca falla "$d" 150
  if enlaza falla; then
    sleep 4
    H "http://127.0.0.1:$P/control/lento?ms=300" >/dev/null; : > "$W/falla/api/peticiones.txt"
    t0=$(date +%s%3N); for i in 0.3 0.5 0.8 1.5 1.5 1.5; do busca ficticio > "$W/falla/r.json"; [ "$(J1 'd["busca"]["spotify"]["estado"]' < "$W/falla/r.json")" = ok ] && break; sleep $i; done
    echo "      (con la API 300 ms lenta, lista a la vista a los $(( $(date +%s%3N) - t0 )) ms)"
    si "falla: con 300 ms de lentitud la lista llega a la primera o segunda pregunta rapida" test $(( $(date +%s%3N) - t0 )) -lt 1700
    si "falla: y a Spotify se le pregunto UNA vez" test "$(grep -c '/v1/search' "$W/falla/api/peticiones.txt")" = 1
    H "http://127.0.0.1:$P/control/lento?ms=7000" >/dev/null; : > "$W/falla/api/peticiones.txt"; e=buscando
    t0=$(date +%s); for i in $(seq 1 14); do busca inventad > "$W/falla/s.json"; e=$(J1 'd["busca"]["spotify"]["estado"]' < "$W/falla/s.json"); [ "$e" != buscando ] && break; sleep 1.5; done
    echo "      (API que no contesta: estado «$e» a los $(( $(date +%s) - t0 )) s; aviso «$(J1 'd["busca"]["spotify"]["aviso"]' < "$W/falla/s.json")»; preguntas $(grep -c '/v1/search' "$W/falla/api/peticiones.txt"))"
    si "falla: a los 20 s ya no dice «buscando»: dice que Spotify no puede" bash -c "[ '$e' = no ] && [ $(( $(date +%s) - t0 )) -le 20 ]"
    si "falla: se pregunto a Spotify como mucho 2 veces" test "$(grep -c '/v1/search' "$W/falla/api/peticiones.txt")" -le 2
  else echo "MAL   falla: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin falla
fi
echo; echo "$bien bien y $mal mal"; [ "$mal" = 0 ]
