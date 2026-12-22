#!/bin/bash
# LA PRUEBA DEL DUENO (la 55, X5, X8, X9 y X10; RocolaOs/RocolaOs.Dueno55*.cs). La rocola entera fuera de pantalla (llvmpipe), con la tarjeta con reloj
# (Pruebas/Windows/alsa/reloj.c), los datos INVENTADOS de datos.sh, y el «telefono» es curl contra 127.0.0.1 (ROCOLA_TELEFONO_PRUEBA=1). Nada de esto es un
# telefono, el A4, una memoria USB ni una tarjeta de sonido de verdad. Lo de fondo sin pantalla (el respaldo de ida y vuelta, la papelera, juntar,
# esconder, la semana) lo mira `rocola-xp --prueba-dueno55`; esto mira lo mismo por el telefono, con la rocola prendida.
#   bash prueba.sh PROGRAMA [escenas]     PROGRAMA: carpeta con rocola-xp.dll (JIT) o aot:CARPETA;  REF: carpeta con el rocola-xp.dll de la base
#   escenas: logica    (--prueba-dueno55)
#            apagada   (sin las claves: la pagina del telefono IGUAL BYTE A BYTE a la de la base, el estado con las mismas claves, las ordenes dan 404)
#            dueno     (encendidas: la semana, revisar, juntar y deshacer, borrar y deshacer, borrar y devolver de la papelera (sha256), con el disco
#                       marcado «sin revisar» no se borra, esconder y devolver una cancion y un disco, la bitacora con el nombre del telefono)
#            encargado (un telefono de encargado recibe 403 en todo lo del dueno)
#            pagina    (el JS de la pagina con las claves: sintaxis con node, nada fuera de la rocola)
#   W (la carpeta de trabajo), PUERTO
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-logica apagada dueno encargado pagina}"
W=${W:-/tmp/rocola-dueno55}
PUERTO=${PUERTO:-18771}
REF=${REF:-}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W/alsa"
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || { echo "MAL   no compila la tarjeta con reloj"; exit 1; }
bash "$G/datos.sh" "$W/datos0" > /dev/null || { echo "MAL   no se hicieron los datos (ffmpeg)"; exit 1; }
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
# datos NOMBRE CLAVES: una copia de los datos de partida con su rocola_os.txt
# FAB2: las 15 claves nuevas van ENCENDIDAS de fabrica; aqui parten en 0 (lo que cada escena enciende va despues y manda)
Z15="acaba_de_sonar ya_en_cola portada_paquete respaldo_usb telefono_semana revisa_biblioteca esconder nostalgia_dia_como_hoy nostalgia_decadas nostalgia_ficha_anio algo_paso anuncio_bar telefono_seguro telefono_roles telefono_pedir celular_nuevo"
datos() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$W/datos0"/. "$d"/; { for k in $Z15; do echo "$k=0"; done; printf '%b' "$2"; } > "$d/rocola_os.txt"; echo "$d"; }
CLAVES='telefono_pedir=1\nrespaldo_usb=1\ntelefono_semana=1\nrevisa_biblioteca=1\nesconder=1\n'
PF3="7.0:17+114,9.5:toca:UnicaSeccion:telefono,15:toca:UnicaListo"
PID=0
arranca() {
  local n="$1" d="$2" seg="$3" pulsa="$4"; shift 4
  local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run"
  cat > "$o/alsa.conf" <<EOC
pcm_type.reloj { lib "$W/alsa/libasound_module_pcm_reloj.so" }
pcm.reloj { type reloj  file "$o/sonado.raw"  registro "$o/registro.txt" }
EOC
  ( cd "$d" && exec env -u ROCOLA_OS -u ROCOLA_PANTALLA ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_RED_PRUEBA=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
      ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PUERTO ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff ROCOLA_TELEFONO_PROV_ARCHIVO="$o/prov.txt" \
      ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  PID=$!
  ( sleep "$seg"; kill -TERM $PID 2>/dev/null; sleep 30; kill -KILL $PID 2>/dev/null ) >/dev/null 2>&1 & VIG=$!
}
fin() { kill -TERM $PID 2>/dev/null; wait $PID 2>/dev/null; echo $? > "$W/$1/salio"; kill $VIG 2>/dev/null; wait $VIG 2>/dev/null; }
espera_puerto() { local i; for i in $(seq 1 300); do curl -s -o /dev/null --max-time 2 "http://127.0.0.1:$PUERTO/" 2>/dev/null && return 0; kill -0 $PID 2>/dev/null || return 1; sleep 0.2; done; return 1; }
espera_prov() { local i; for i in $(seq 1 150); do [ -s "$W/$1/prov.txt" ] && return 0; sleep 0.2; done; return 1; }
H() { curl -s --max-time 20 "$@"; }
cod() { curl -s -o /dev/null -w '%{http_code}' --max-time 20 "$@"; }
J() { python3 -c 'import sys,json; d=json.load(sys.stdin); print(eval(sys.argv[1], {"d": d}))' "$1" 2>/dev/null; }
PY() { python3 -c 'import json,sys; d=json.load(open(sys.argv[1])); sys.exit(0 if eval(sys.argv[2], {"d": d}) else 1)' "$1" "$2" 2>/dev/null; }
U() { python3 -c 'import sys,urllib.parse; print(urllib.parse.quote(sys.argv[1], safe=""))' "$1"; }
# enlaza NOMBRE [nombre del telefono]: deja T (la direccion con la llave)
enlaza() {
  espera_puerto && espera_prov "$1" || return 1
  sleep 1
  local B=http://127.0.0.1:$PUERTO P; P=$(cat "$W/$1/prov.txt")
  K=$(H -X POST "$B/e/$P/enlaza?nombre=$(U "${2:-Telefono del dueno}")" | J 'd.get("llave","")')
  T=$B/t/$K; [ "${#K}" = 43 ]
}
du() { H "$T/api/dueno/$1"; }                       # GET
dp() { H -X POST "$T/api/dueno/$1"; sleep 0.3; }   # POST (el tope de 5 por segundo)
shaf() { sha256sum "$1" 2>/dev/null | cut -c1-64; }
bita() { cat "$1/rocola_os_bitacora.txt" 2>/dev/null; }

# ====================================================================================================================================
if [[ " $escenas " == *" logica "* ]]; then
  echo "== logica (--prueba-dueno55)"
  mkdir -p "$W/logica"
  ( cd "$W/logica" && env -u ROCOLA_DATOS -u ROCOLA_RUN -u ROCOLA_ACTUALIZA_DATOS ROCOLA_PANTALLA=fuera:1024x768 "${RX[@]}" --prueba-dueno55 ) > "$W/logica/salida.txt" 2>&1
  grep -E '^(BIEN|MAL)' "$W/logica/salida.txt" | sed 's/^/    /'
  si "logica: $(grep -E '^resumen' "$W/logica/salida.txt")" grep -q '^resumen: [0-9]* bien y 0 mal' "$W/logica/salida.txt"
fi

# ====================================================================================================================================
apagada_una() {   # apagada_una NOMBRE: la pagina y el estado con todo apagado
  local n=$1 d; d=$(datos "$n" ''); arranca "$n" "$d" 45 "$PF3"
  if enlaza "$n"; then
    sleep 2
    H "$T/" > "$W/$n/pagina.html"; H "$T/api/estado" > "$W/$n/estado.json"
    for o in semana revision escondidas "buscar?q=tema"; do echo "$o $(cod "$T/api/dueno/$o")"; done > "$W/$n/codigos.txt"
    echo "esconder $(cod -X POST "$T/api/dueno/esconder?id=x")" >> "$W/$n/codigos.txt"
  else echo "MAL   $n: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin "$n"
}
if [[ " $escenas " == *" apagada "* ]]; then
  echo "== apagada (sin las claves: como la base)"
  apagada_una apagada
  si "apagada: la pagina no trae nada del dueno (duMas, vDuSemana, api/dueno)" bash -c "[ -s '$W/apagada/pagina.html' ] && ! grep -qE 'duMas|vDuSemana|vDuRevisa|vDuEsc|api/dueno' '$W/apagada/pagina.html'"
  si "apagada: el estado no trae nada del dueno" bash -c "[ -s '$W/apagada/estado.json' ] && ! grep -qE '\"(semana|revision|escondidas)\"' '$W/apagada/estado.json'"
  si "apagada: todas las ordenes del dueno dan 404 ($(tr '\n' ' ' < "$W/apagada/codigos.txt"))" bash -c "[ \$(grep -c ' 404$' '$W/apagada/codigos.txt') = 5 ]"
  si "apagada: no se escribio ninguna tabla del dueno" bash -c "! ls '$W/datos-apagada' | grep -qE 'rocola_(escondidas|juntados|semana_monedas|revision)\.txt'"
  if [ -n "$REF" ] && [ -f "$REF/rocola-xp.dll" ]; then
    RXSAVE=("${RX[@]}"); RX=(dotnet "$REF/rocola-xp.dll")
    apagada_una apagadaref
    RX=("${RXSAVE[@]}")
    si "apagada: la pagina es IGUAL BYTE A BYTE a la de la base ($(wc -c < "$W/apagadaref/pagina.html") bytes)" cmp -s "$W/apagada/pagina.html" "$W/apagadaref/pagina.html"
    si "apagada: el estado tiene las mismas claves que el de la base" python3 - "$W/apagada/estado.json" "$W/apagadaref/estado.json" <<'EOF'
import json,sys
def claves(d,p=''):
    r=set()
    if isinstance(d,dict):
        for k,v in d.items(): r.add(p+'/'+k); r|=claves(v,p+'/'+k)
    return r
a=json.load(open(sys.argv[1])); b=json.load(open(sys.argv[2]))
sys.exit(0 if claves(a)==claves(b) else 1)
EOF
  else echo "  (sin REF: no se compara con la base)"; fi
fi

# ====================================================================================================================================
if [[ " $escenas " == *" dueno "* ]]; then
  echo "== dueno (todo encendido, desde el telefono del dueno)"
  d=$(datos dueno "$CLAVES"); o="$W/dueno"; M="$d/musica"
  C1="$M/Los Ejemplos - Disco Uno/01 Cancion 1.mp3"; C2="$M/Los Ejémplos - Grandes Exitos/01 Cancion 1.mp3"; T2="$M/Otra Banda/02 Tema 2.mp3"
  sha2=$(shaf "$C2")
  # dos monedas a los 30 s (la semana las cuenta por hora)
  arranca dueno "$d" 260 "$PF3,30:67,30.5:67"
  if enlaza dueno "Telefono del dueno"; then
    sleep 2
    H "$T/" > "$o/pagina.html"
    si "dueno: la pagina trae las tres filas de «Y más» y sus vistas" bash -c "for i in duMas vDuSemana vDuRevisa vDuEsc duSnack duHoja; do grep -q \"id=\\\"\$i\\\"\" '$o/pagina.html' || { echo falta \$i; exit 1; }; done"
    du semana > "$o/semana0.json"
    si "semana: responde con los 7 dias (lunes a domingo) y el rango" PY "$o/semana0.json" 'len(d["semana"]["dias"])==7 and [x["l"] for x in d["semana"]["dias"]]==list("LMXJVSD") and d["semana"]["rango"].startswith("Del lunes")'
    # --- revisar
    dp revisar > "$o/revisar.json"
    si "revisar: el telefono la pide (sin esperar a que la rocola este libre)" PY "$o/revisar.json" 'd["resultado"]["ok"]'
    for i in $(seq 1 40); do sleep 1; du revision > "$o/rev1.json"; PY "$o/rev1.json" 'd["revision"]["hay"]' && break; done
    si "revision: artistas parecidos «Los Ejemplos» y «Los Ejémplos»" PY "$o/rev1.json" 'any(set(p["n"])=={"Los Ejemplos","Los Ejémplos"} for p in d["revision"]["par"])'
    si "revision: la repetida «Cancion 1» con sus dos copias (20 y 21 s)" PY "$o/rev1.json" 'any(len(r["c"])==2 and "Cancion 1" in r["t"] for r in d["revision"]["rep"])'
    si "revision: los discos sin portada (y el que tiene folder.jpg no sale)" PY "$o/rev1.json" 'd["revision"]["nSin"]==3 and not any(x["n"]=="Disco Uno" for x in d["revision"]["sin"])'
    si "revision: con el disco bien, se puede borrar (sin motivo en gris)" PY "$o/rev1.json" 'd["revision"]["noBorra"]==""'
    # --- el MP3 danado: la rocola lo ve al intentar tocarlo (pedido desde el telefono: se crea el credito y se gasta)
    for i in $(seq 1 60); do cr0=$(H "$T/api/estado" | J 'd["pedir"]["creditos"]'); [ "$cr0" = 8 ] && break; sleep 1; done   # (las dos monedas ya cayeron: con la maquina lenta llegaban en medio)
    idr=$(H "$T/api/pedir/buscar?q=rota" | J 'next((x["id"] for x in d["busca"]["local"] if "Rota" in x["t"]),"")')
    [ -n "$idr" ] && H -X POST "$T/api/pedir/poner?id=$idr" > "$o/poner-rota.json"; sleep 6
    dp revisar > /dev/null
    for i in $(seq 1 30); do sleep 1; du revision > "$o/rev2.json"; PY "$o/rev2.json" 'd["revision"]["nDan"]>=1' && break; done
    si "revision: el MP3 danado sale despues de que la rocola no lo pudo abrir" PY "$o/rev2.json" 'any(x["r"].endswith("09 Rota.mp3") for x in d["revision"]["dan"])'
    H "$T/api/estado" > "$o/estado-rota.json"
    cr1=$(J 'd["pedir"]["creditos"]' < "$o/estado-rota.json")
    si "creditos: el danado no regalo ni perdio creditos (antes $cr0, despues $cr1)" test "$cr0" = "$cr1"
    # --- juntar y deshacer
    k=$(J 'next((p["k"] for p in d["revision"]["par"] if "Los Ejemplos" in p["n"]),"")' < "$o/rev2.json")
    dp "juntar?k=$(U "$k")&n=$(U "Los Ejemplos")" > "$o/juntar.json"; du revision > "$o/rev3.json"
    si "juntar: se juntan y salen en «Artistas juntados» (ya no como parecidos)" PY "$o/rev3.json" 'any(j["k"]=="'"$k"'" and j["n"]=="Los Ejemplos" for j in d["revision"]["jun"]) and not any(p["k"]=="'"$k"'" for p in d["revision"]["par"])'
    dp "separar?k=$(U "$k")" > "$o/separar.json"; du revision > "$o/rev4.json"
    si "juntar: deshacer los vuelve a separar" PY "$o/rev4.json" 'd["revision"]["jun"]==[] and any(p["k"]=="'"$k"'" for p in d["revision"]["par"])'
    dp "distintos?k=$(U "$k")" > /dev/null; du revision > "$o/rev5.json"
    si "son distintos: ya no se proponen" PY "$o/rev5.json" 'not any(p["k"]=="'"$k"'" for p in d["revision"]["par"])'
    dp "separar?k=$(U "$k")" > /dev/null
    # --- borrar y deshacer (antes de 5 s)
    dp "borrar?r=$(U "$C2")" > "$o/borrar1.json"
    t1=$(J 'd["resultado"]["t"]' < "$o/borrar1.json")
    si "borrar: pide 5 s para deshacer" PY "$o/borrar1.json" 'd["resultado"]["ok"] and d["resultado"]["seg"]==5'
    sleep 1; dp "deshacer?t=$t1" > "$o/deshacer1.json"; sleep 6
    si "borrar y deshacer: el archivo sigue en su sitio, identico (sha256), y la papelera vacia" bash -c "[ '$(shaf "$C2")' = '$sha2' ] && [ -z \"\$(ls -A '$M/.rocola-papelera' 2>/dev/null | grep -v '^diario.txt$')\" ]"
    si "borrar: la ultima copia que queda no se borra" test "$(cod -X POST "$T/api/dueno/borrar?r=$(U "$C2")")" = 200
    sleep 0.4; si "  ... (la otra copia, con la primera en camino a la papelera, da 409)" test "$(cod -X POST "$T/api/dueno/borrar?r=$(U "$C1")")" = 409
    # --- borrar y devolver de la papelera
    sleep 7
    si "borrar: a los 5 s se movio a .rocola-papelera en la raiz de la musica (nada se borro)" bash -c "[ ! -e '$C2' ] && ls '$M/.rocola-papelera/' | grep -q 'Cancion 1.mp3' && [ \"\$(sha256sum '$M/.rocola-papelera/'*'Cancion 1.mp3' | cut -c1-64)\" = '$sha2' ]"
    du revision > "$o/rev6.json"
    si "papelera: sale en la lista para devolver" PY "$o/rev6.json" 'len(d["revision"]["pap"])==1 and d["revision"]["pap"][0]["n"].endswith("Cancion 1.mp3")'
    # (la 59, ERRORES-59 punto 18) se devuelve por su nombre (la ruta en la papelera que trae la lista, como la pagina), no por su lugar en la lista
    si "papelera: la lista trae la ruta de cada pieza en la papelera (para devolverla por su nombre)" PY "$o/rev6.json" 'd["revision"]["pap"][0]["p"].startswith("'"$M"'/.rocola-papelera/")'
    dp "devolver-papelera?p=$(U "$(J 'd["revision"]["pap"][0]["p"]' < "$o/rev6.json")")" > "$o/devolver.json"; sleep 3
    si "devolver: el archivo vuelve a su sitio, IDENTICO (sha256 despues de devolver = antes de borrar)" test "$(shaf "$C2")" = "$sha2"
    du revision > "$o/rev6b.json"
    si "devolver: la papelera queda vacia" PY "$o/rev6b.json" 'd["revision"]["pap"]==[]'
    # (lo devuelto vuelve a la revision con la siguiente revision)
    dp revisar > /dev/null
    for i in $(seq 1 30); do sleep 1; du revision > "$o/rev6c.json"; PY "$o/rev6c.json" 'any(len(r["c"])==2 for r in d["revision"]["rep"])' && break; done
    # --- con el disco «sin revisar» no se borra
    touch "$o/run/rocola-disco-revisar"; du revision > "$o/rev7.json"
    si "disco «sin revisar»: el telefono lo pinta en gris con el motivo" PY "$o/rev7.json" '"sin revisar" in d["revision"]["noBorra"]'
    c=$(cod -X POST "$T/api/dueno/borrar?r=$(U "$C2")"); sleep 7
    si "disco «sin revisar»: borrar da 409 y el archivo no se mueve ($c)" bash -c "[ '$c' = 409 ] && [ '$(shaf "$C2")' = '$sha2' ]"
    rm -f "$o/run/rocola-disco-revisar"
    # --- esconder y devolver
    id2=$(du "buscar?q=tema" | J 'next((x["id"] for x in d["halla"]["lista"] if "Tema 2" in x["t"]),"")')
    dp "esconder?id=$id2" > "$o/esconder.json"
    si "esconder: «Tema 2» se esconde" PY "$o/esconder.json" 'd["resultado"]["ok"]'
    du escondidas > "$o/esc1.json"
    si "esconder: sale en «Cosas escondidas»" PY "$o/esc1.json" 'any(x["t"]=="c" and x["r"].endswith("02 Tema 2.mp3") for x in d["escondidas"]["lista"])'
    H "$T/api/pedir/buscar?q=tema" > "$o/pedir-esc.json"
    si "esconder: ya no sale en el buscador del telefono" PY "$o/pedir-esc.json" 'not any("Tema 2" in x["t"] for x in d["busca"]["local"]) and any("Tema 1" in x["t"] for x in d["busca"]["local"])'
    si "esconder: el archivo no se toco" test -s "$T2"
    dp "devolver?t=c&r=$(U "$T2")" > "$o/devolver-esc.json"
    H "$T/api/pedir/buscar?q=tema" > "$o/pedir-dev.json"; du escondidas > "$o/esc2.json"
    si "devolver: vuelve al buscador y sale de la lista" bash -c "PY() { python3 -c 'import json,sys; d=json.load(open(sys.argv[1])); sys.exit(0 if eval(sys.argv[2], {\"d\": d}) else 1)' \"\$1\" \"\$2\"; }; PY '$o/pedir-dev.json' 'any(\"Tema 2\" in x[\"t\"] for x in d[\"busca\"][\"local\"])' && PY '$o/esc2.json' 'd[\"escondidas\"][\"lista\"]==[]'"
    idd=$(du "buscar?q=larga" | J 'next((x["id"] for x in d["halla"]["lista"] if x["disco"]),"")')
    dp "esconder?id=$idd&disco=1" > "$o/esconder-d.json"; du escondidas > "$o/esc3.json"
    si "esconder: un disco entero" PY "$o/esc3.json" 'd["escondidas"]["discos"]==1 and any(x["t"]=="d" and x["r"].endswith("Disco Largo") for x in d["escondidas"]["lista"])'
    dp "devolver?t=d&r=$(U "$M/Larga Duracion - Disco Largo")" > /dev/null; du escondidas > "$o/esc4.json"
    si "devolver: el disco" PY "$o/esc4.json" 'd["escondidas"]["lista"]==[]'
    # --- la semana con las dos monedas
    du semana > "$o/semana1.json"
    si "semana: las dos monedas en la hora de ahora" PY "$o/semana1.json" 'sum(x["n"] for x in d["semana"]["horas"])==2 and d["semana"]["picoN"]==2'
    sleep 1
  else echo "MAL   dueno: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin dueno
  bita "$d" > "$o/bitacora.txt"
  si "bitacora: cada cosa con el nombre del telefono (revisar, juntar, borrar, devolver, esconder)" bash -c "for p in 'pidio revisar' 'junto' 'papelera' 'escondio' 'devolvio'; do grep 'Telefono del dueno' '$o/bitacora.txt' | grep -q \"\$p\" || { echo falta \$p; exit 1; }; done"
  si "la rocola se cerro bien ($(cat "$o/salio" 2>/dev/null))" bash -c "[ \"\$(cat '$o/salio')\" = 0 ] || [ \"\$(cat '$o/salio')\" = 143 ]"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" encargado "* ]]; then
  echo "== encargado (un telefono de encargado no puede nada del dueno)"
  d=$(datos encargado "$CLAVES"); o="$W/encargado"
  arranca encargado "$d" 50 "$PF3" ROCOLA_DUENO_ENCARGADO_PRUEBA=Encargado
  if enlaza encargado Encargado; then
    sleep 2
    for g in semana revision escondidas "buscar?q=tema"; do echo "GET $g $(cod "$T/api/dueno/$g")"; done > "$o/codigos.txt"
    for p in revisar "juntar?k=losejemplos&n=x" "borrar?r=$(U "$d/musica/Otra Banda/01 Tema 1.mp3")" "esconder?id=x" "devolver?t=c&r=x" "devolver-papelera?i=0"; do echo "POST $p $(cod -X POST "$T/api/dueno/$p")"; sleep 0.3; done >> "$o/codigos.txt"
    si "encargado: las 10 ordenes del dueno dan 403 ($(awk '{print $NF}' "$o/codigos.txt" | tr '\n' ' '))" bash -c "[ \$(grep -c ' 403$' '$o/codigos.txt') = 10 ]"
    si "encargado: lo demas del telefono sigue (api/estado 200)" test "$(cod "$T/api/estado")" = 200
  else echo "MAL   encargado: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin encargado
  si "encargado: nada se movio ni se escondio" bash -c "[ -s '$d/musica/Otra Banda/01 Tema 1.mp3' ] && [ ! -e '$d/musica/.rocola-papelera' ] && ! grep -q '^E|' '$d/rocola_escondidas.txt' 2>/dev/null"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" pagina "* ]]; then
  echo "== pagina (el JS del dueno)"
  p="$W/dueno/pagina.html"
  if [ -s "$p" ]; then
    python3 - "$p" "$W/pagina-js" <<'EOF'
import re,sys,os
s=open(sys.argv[1],encoding='utf-8').read(); os.makedirs(sys.argv[2],exist_ok=True)
for i,m in enumerate(re.findall(r'<script[^>]*>(.*?)</script>',s,re.S)): open(os.path.join(sys.argv[2],'s%d.js'%i),'w',encoding='utf-8').write(m)
EOF
    si "pagina: todo el JS de la pagina (con lo del dueno) sin errores de sintaxis (node --check, $(ls "$W/pagina-js" | wc -l) scripts)" bash -c "cd '$W/pagina-js' && for f in *.js; do node --check \$f || exit 1; done"
    si "pagina: no se pide nada fuera de la rocola (ni http:// ni https:// ni CDN)" bash -c "! grep -qE 'https?://|//cdn' '$XP/RocolaOs/RocolaOs.Dueno55Telefono.cs'"
    si "pagina: el JS del dueno no usa eval ni document.write" bash -c "! grep -qE 'eval\\(|document\\.write' '$XP/RocolaOs/RocolaOs.Dueno55Telefono.cs'"
  else echo "MAL   pagina: falta la pagina de la escena dueno"; mal=$((mal + 1)); fi
fi

echo
echo "resumen: $bien bien y $mal mal"
[ $mal = 0 ]
