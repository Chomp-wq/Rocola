#!/bin/bash
# LA PRUEBA DE LO DEL TELEFONO DE LA 55 (rama claude/55-telefono: F35 anuncio_bar, B29 algo_paso, T1 telefono_seguro, T2 telefono_roles; RocolaOs/RocolaOs.Telefono55*.cs).
# La rocola entera fuera de pantalla (llvmpipe), con la tarjeta con reloj (reloj.c), datos INVENTADOS, y el «telefono» es curl (y node para la firma de T1) contra 127.0.0.1
# (ROCOLA_TELEFONO_PRUEBA=1). Nada de esto es un telefono, el A4 ni una tarjeta de sonido de verdad.
#   bash prueba.sh PROGRAMA [escenas]       PROGRAMA: carpeta con rocola-xp.dll (JIT) o aot:CARPETA;  REF: la base de la MISMA version (la 59 de antes del cambio que se prueba; no la 58: la 59
#   cambio a proposito la pagina vieja y la letra de Ctrl+F3) compilada, para «apagada» y para comparar Ctrl+F3.  El lector de QR de «roles» pide OpenCV (cv2; si esta en otra
#   carpeta, PYTHONPATH): sin el, esa comprobacion se salta y se dice
#   escenas: apagada  (todo apagado: la pagina IGUAL BYTE A BYTE a la de la base, el estado con las mismas claves, las ordenes nuevas 404)
#            anuncio  (F35: guardar el anuncio, el texto limpio y acotado, el archivo, la bitacora con el nombre del telefono)
#            pantalla (F35: la rocola con el anuncio en la atraccion y en el reposo con musica; capturas)
#            algo     (B29: los cuatro tipos, la carpeta con las bitacoras, vivo, nucleo, cola y creditos; «Sono mal» con su WAV de 20 s; tope de 20)
#            seguro   (T1: enlazar por el fragmento, ordenes firmadas, la repetida y la mal firmada se rechazan, los viejos siguen, el nuevo ya no entra por /t/)
#            roles    (T2: el encargado recibe 403 en todo lo que no le toca; el dueno agrega un encargado con un QR de un solo uso de 10 min; tope de 5)
#            f3       (Ctrl+F3 -> Telefono con telefonos INVENTADOS: «Telefonos» y «Mas funciones», apagado y encendido; capturas)
#            pagina   (el JS de la pagina con todo encendido: sintaxis con node)
#   W (carpeta de trabajo), D0 (datos de partida), PUERTO, CAPTURAS (donde se copian las capturas)
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-apagada anuncio pantalla algo seguro roles f3 pagina}"
W=${W:-/tmp/rocola-telefono55}
D0=${D0:-/home/claude/datos0}
REF=${REF:-/home/claude/base/sistema/rocola/Xp/bin/Release/net10.0}
PUERTO=${PUERTO:-18791}
CAPTURAS=${CAPTURAS:-}
NODE=${NODE:-$(command -v node || echo /opt/node22/bin/node)}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W/alsa"
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || { echo "MAL   no compila la tarjeta con reloj"; exit 1; }
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
# datos NOMBRE "clave=valor ..." : copia de los datos de partida con esas claves en rocola_os.txt
datos() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$D0"/. "$d"/; # FAB2: las 15 claves nuevas van ENCENDIDAS de fabrica; aqui parten en 0 (lo que cada escena enciende va despues y manda)
  : > "$d/rocola_os.txt"; local kv; for kv in acaba_de_sonar ya_en_cola portada_paquete respaldo_usb telefono_semana revisa_biblioteca esconder nostalgia_dia_como_hoy nostalgia_decadas nostalgia_ficha_anio algo_paso anuncio_bar telefono_seguro telefono_roles telefono_pedir celular_nuevo; do echo "$kv=0" >> "$d/rocola_os.txt"; done; for kv in ${2:-}; do echo "$kv" >> "$d/rocola_os.txt"; done; echo "$d"; }
F3=17+114
PF3="7.0:$F3,9.5:toca:UnicaSeccion:telefono,25:toca:UnicaListo"
HOY=$(date +%F)   # (lo que se guarda lleva la fecha de hoy)
PID=0; VIG=0
arranca() {   # arranca NOMBRE DATOS SEGUNDOS "PULSA" [VAR=valor ...]
  local n="$1" d="$2" seg="$3" pulsa="$4"; shift 4
  local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run"
  cat > "$o/alsa.conf" <<EOC
pcm_type.reloj { lib "$W/alsa/libasound_module_pcm_reloj.so" }
pcm.reloj { type reloj  file "$o/sonado.raw"  registro "$o/registro.txt" }
EOC
  ( cd "$d" && exec env -u ROCOLA_OS -u ROCOLA_PANTALLA ROCOLA_PANTALLA=fuera:1280x1024 ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_RED_PRUEBA=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
      ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PUERTO ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff ROCOLA_TELEFONO_PROV_ARCHIVO="$o/prov.txt" \
      ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  PID=$!
  ( sleep "$seg"; kill -TERM $PID 2>/dev/null; sleep 30; kill -KILL $PID 2>/dev/null ) >/dev/null 2>&1 & VIG=$!
}
fin() { wait $PID 2>/dev/null; echo $? > "$W/$1/salio"; kill $VIG 2>/dev/null; wait $VIG 2>/dev/null; }
espera_puerto() { local i; for i in $(seq 1 300); do curl -s -o /dev/null --max-time 2 "http://127.0.0.1:$PUERTO/" 2>/dev/null && return 0; kill -0 $PID 2>/dev/null || return 1; sleep 0.2; done; return 1; }
espera_prov() { local i; for i in $(seq 1 150); do [ -s "$W/$1/prov.txt" ] && return 0; sleep 0.2; done; return 1; }
B=http://127.0.0.1:$PUERTO
H() { curl -s --max-time 20 "$@"; }
cod() { curl -s -o /dev/null -w '%{http_code}' --max-time 20 "$@"; }
J() { python3 -c 'import sys,json; d=json.load(sys.stdin); print(eval(sys.argv[1], {"d": d}))' "$1" 2>/dev/null; }
PY() { python3 -c 'import json,sys; d=json.load(open(sys.argv[1])); sys.exit(0 if eval(sys.argv[2], {"d": d}) else 1)' "$1" "$2" 2>/dev/null; }
q() { python3 -c 'import sys,urllib.parse;print(urllib.parse.quote(sys.argv[1], safe=""))' "$1"; }
# enlaza a la vieja (la llave en la direccion, como la base): deja T y K
enlaza() {
  espera_puerto && espera_prov "$1" || return 1
  local P; P=$(cat "$W/$1/prov.txt")
  K=$(H -X POST "$B/e/$P/enlaza?nombre=$(q "${2:-Telefono de prueba}")" | J 'd.get("llave","")')
  T=$B/t/$K; [ "${#K}" = 43 ]
}
estado() { H "$T/api/estado"; }
orden() { H -X POST "$T/$1"; sleep 0.3; }
claves_iguales() { python3 - "$1" "$2" <<'EOF'
import json,sys
def claves(d,p=''):
    r=set()
    if isinstance(d,dict):
        for k,v in d.items(): r.add(p+'/'+k); r|=claves(v,p+'/'+k)
    return r
a=json.load(open(sys.argv[1])); b=json.load(open(sys.argv[2]))
sys.exit(0 if claves(a)==claves(b) else 1)
EOF
}
guarda() { [ -n "$CAPTURAS" ] && [ -f "$1" ] && { mkdir -p "$CAPTURAS"; cp "$1" "$CAPTURAS/$2"; }; return 0; }
# (Ctrl+F3 -> Telefono ensena el QR de enlazar, que lleva una llave de prueba: se tapa antes de copiarla)
guarda_tapado() { [ -n "$CAPTURAS" ] && [ -f "$1" ] && { mkdir -p "$CAPTURAS"; python3 "$G/tapaqr.py" "$1" "$CAPTURAS/$2"; }; return 0; }
capturas() { local n="$1" desde="$2" hasta="$3" paso="$4" s r=""; for s in $(seq "$desde" "$paso" "$hasta"); do r="$r${r:+,}$s:$W/$n/c$(printf %05.1f "$s").png"; done; echo "$r"; }

# ====================================================================================================================================
if [[ " $escenas " == *" apagada "* ]]; then
  echo "== apagada (las cuatro claves apagadas: todo como en la base)"
  d=$(datos apagada); arranca apagada "$d" 40 "$PF3"
  if enlaza apagada; then
    sleep 3; H "$T/" > "$W/apagada/pagina.html"; estado > "$W/apagada/estado.json"
    H "$T/manifest.webmanifest" > "$W/apagada/manifest.json"
    si "apagada: la pagina no trae nada de lo nuevo (anuncio, algo paso, firma, encargado)" bash -c "! grep -qE 'api/t55|anVista|apBoton|X-Rocola-Firma|t55enc' '$W/apagada/pagina.html'"
    si "apagada: el estado no trae «anuncio» ni «t55»" bash -c "! grep -qE '\"anuncio\"|\"t55\"' '$W/apagada/estado.json'"
    si "apagada: la orden del anuncio da 404" test "$(cod -X POST "$T/api/t55/anuncio?on=1&texto=hola")" = 404
    si "apagada: la orden de «Algo paso» da 404" test "$(cod -X POST "$T/api/t55/algo-paso?que=moneda")" = 404
    si "apagada: agregar encargado da 404" test "$(cod -X POST "$T/api/t55/encargado?nombre=x")" = 404
    si "apagada: /s/ no existe (404, como en la base)" test "$(cod "$B/s/")" = 404
    si "apagada: los numeros para firmar no existen (404)" test "$(cod "$B/s/api/num")" = 404
  else echo "MAL   apagada: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin apagada
  if [ -f "$REF/rocola-xp.dll" ]; then
    RXSAVE=("${RX[@]}"); RX=(dotnet "$REF/rocola-xp.dll")
    d=$(datos apagadaref); arranca apagadaref "$d" 40 "$PF3"
    if enlaza apagadaref; then
      sleep 3; H "$T/" > "$W/apagadaref/pagina.html"; estado > "$W/apagadaref/estado.json"; H "$T/manifest.webmanifest" > "$W/apagadaref/manifest.json"
      si "apagada: la pagina es IGUAL BYTE A BYTE a la de la base ($(wc -c < "$W/apagadaref/pagina.html") bytes)" cmp -s "$W/apagada/pagina.html" "$W/apagadaref/pagina.html"
      si "apagada: el manifiesto es igual byte a byte al de la base" cmp -s "$W/apagada/manifest.json" "$W/apagadaref/manifest.json"
      si "apagada: el estado tiene las mismas claves que el de la base" claves_iguales "$W/apagada/estado.json" "$W/apagadaref/estado.json"
      si "apagada: el archivo de llaves tiene la misma forma que el de la base (4 columnas)" bash -c "awk -F'\t' 'NF!=4{m=1} END{exit m}' '$W/datos-apagada/rocola_telefonos_llave.txt'"
    else echo "MAL   apagadaref: no se pudo enlazar"; mal=$((mal + 1)); fi
    fin apagadaref; RX=("${RXSAVE[@]}")
  else echo "  (sin la base en $REF: no se compara la pagina)"; fi
fi

# ====================================================================================================================================
if [[ " $escenas " == *" anuncio "* ]]; then
  echo "== anuncio (F35, anuncio_bar)"
  d=$(datos anuncio "anuncio_bar=1"); arranca anuncio "$d" 45 "$PF3"
  if enlaza anuncio "Telefono del Dueno"; then
    sleep 2; estado > "$W/anuncio/e0.json"; H "$T/" > "$W/anuncio/pagina.html"
    si "anuncio: el estado trae «anuncio» apagado y vacio, con el tope de 60" PY "$W/anuncio/e0.json" 'd["anuncio"]["on"]==False and d["anuncio"]["texto"]=="" and d["anuncio"]["max"]==60'
    si "anuncio: la pagina trae «Anuncios del bar» en «Y mas»" grep -q 'Anuncios del bar' "$W/anuncio/pagina.html"
    si "anuncio: encender sin texto se rechaza (400)" test "$(cod -X POST "$T/api/t55/anuncio?on=1&texto=&dias=127&desde=18:00&hasta=21:00")" = 400; sleep 0.3
    largo=$(python3 -c 'print("Hoy 2x1 en cervezas "*6)')
    raro=$(printf 'Hoy\x07 <b>2x1</b>\t\tcervezas\xe2\x80\xae  ')
    orden "api/t55/anuncio?on=1&texto=$(q "$raro")&dias=127&desde=00:00&hasta=00:00" > "$W/anuncio/o1.json"
    si "anuncio: el texto llega limpio (sin controles ni cambios de direccion, espacios juntos) y queda como texto" PY "$W/anuncio/o1.json" 'd["anuncio"]["texto"]=="Hoy <b>2x1</b> cervezas" and d["anuncio"]["on"]'
    orden "api/t55/anuncio?on=1&texto=$(q "$largo")&dias=127&desde=00:00&hasta=00:00" > "$W/anuncio/o2.json"
    si "anuncio: un texto largo se acota a 60 letras (sin el espacio del final)" PY "$W/anuncio/o2.json" '59<=len(d["anuncio"]["texto"])<=60 and "x".join(["Hoy 2x1 en cervezas"]*6).startswith(d["anuncio"]["texto"].replace(" Hoy","xHoy"))'
    orden "api/t55/anuncio?on=1&texto=$(q 'Hoy 2x1 en cervezas hasta las 9')&dias=127&desde=00:00&hasta=00:00" > "$W/anuncio/o3.json"
    si "anuncio: guardado y saliendo ahora (todos los dias, todo el dia)" PY "$W/anuncio/o3.json" 'd["anuncio"]["sale"] and d["anuncio"]["dias"]==127'
    si "anuncio: se guarda en rocola_anuncio_bar.txt de los datos" grep -q '^texto=Hoy 2x1 en cervezas hasta las 9$' "$d/rocola_anuncio_bar.txt"
    orden "api/t55/anuncio?on=1&texto=$(q 'Solo viernes')&dias=16&desde=18:00&hasta=21:00" > "$W/anuncio/o4.json"
    si "anuncio: dias y horas se guardan (viernes de 18:00 a 21:00)" PY "$W/anuncio/o4.json" 'd["anuncio"]["dias"]==16 and d["anuncio"]["desde"]==1080 and d["anuncio"]["hasta"]==1260'
    si "anuncio: dias fuera de 0..127 se rechazan (400)" test "$(cod -X POST "$T/api/t55/anuncio?on=1&texto=x&dias=999")" = 400
    sleep 0.3
    si "anuncio: una hora que no existe se rechaza (400)" test "$(cod -X POST "$T/api/t55/anuncio?on=1&texto=x&dias=1&desde=25:00")" = 400
    si "anuncio: la bitacora apunta el cambio con el NOMBRE del telefono" bash -c "grep -i 'anuncio' '$d/rocola_os_bitacora.txt' | grep -q 'Telefono del Dueno'"
  else echo "MAL   anuncio: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin anuncio
fi

# ====================================================================================================================================
if [[ " $escenas " == *" pantalla "* ]]; then
  echo "== pantalla (F35: el anuncio en la rocola; capturas cada pocos segundos)"
  for c in encendido apagado; do
    n=atraccion-$c; kv="anuncio_bar=1"; [ $c = apagado ] && kv="anuncio_bar=0"
    d=$(datos $n "$kv"); printf 'encendido=1\ntexto=Hoy 2x1 en cervezas hasta las 9\ndias=127\ndesde=00:00\nhasta=00:00\n' > "$d/rocola_anuncio_bar.txt"
    arranca $n "$d" 110 "" ROCOLA_CIELO_FECHA="2026-12-12 21:00" ROCOLA_CAPTURA="$(capturas $n 44 104 2.5)"; fin $n
    n=reposo-$c; d=$(datos $n "$kv"); printf 'encendido=1\ntexto=Hoy 2x1 en cervezas hasta las 9\ndias=127\ndesde=00:00\nhasta=00:00\n' > "$d/rocola_anuncio_bar.txt"
    # (solo aqui la cancion «Larga» dura 3 minutos: el reposo con musica llega tras unos 40 s sin botones y la de 20 s ya habria acabado)
    rm -f "$d/rocola_duracion.txt" "$d/rocola_medida_nueva.txt"
    ffmpeg -loglevel error -y -f lavfi -i "sine=frequency=330:duration=180" -ac 2 -ar 44100 -b:a 128k "$d/musica/Larga Duracion - Disco Largo/01 Larga.mp3"
    arranca $n "$d" 150 "18:67,18.4:67,19:40,19.6:40,20:13,21.5:13" ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_CIELO_FECHA="2026-12-12 21:00" ROCOLA_CAPTURA="$(capturas $n 60 135 3)"; fin $n
  done
  si "pantalla: hay capturas de la atraccion y del reposo, encendido y apagado" bash -c "for n in atraccion-encendido atraccion-apagado reposo-encendido reposo-apagado; do ls '$W/'\$n/c*.png >/dev/null 2>&1 || exit 1; done"
  si "pantalla: con el anuncio encendido la atraccion cambia (sale el turno del aviso) y apagado no hay nada dorado de mas" python3 "$G/dorado.py" "$W/atraccion-encendido" "$W/atraccion-apagado"
  si "pantalla: en el reposo con musica el aviso sale arriba encendido y no sale apagado" python3 "$G/dorado.py" "$W/reposo-encendido" "$W/reposo-apagado"
  # al informe: la mejor captura encendida (la de mas dorado) y la apagada del MISMO segundo
  for n in atraccion reposo; do
    m=$(cat "$W/$n-encendido/mejor.txt" 2>/dev/null); [ -n "$m" ] || continue
    guarda "$m" "f35-rocola-$n-encendido.png"; guarda "$W/$n-apagado/$(basename "$m")" "f35-rocola-$n-apagado.png"
  done
fi

# ====================================================================================================================================
if [[ " $escenas " == *" algo "* ]]; then
  echo "== algo (B29, algo_paso)"
  d=$(datos algo "algo_paso=1"); mkdir -p "$d/rocola_algo_paso"
  # 21 guardados viejos inventados (del 1 de diciembre): al guardar el siguiente deben quedar 20 y el mas viejo fuera (con su WAV)
  for k in $(seq -w 1 21); do echo viejo > "$d/rocola_algo_paso/algo-paso-2026-12-01-0000$k-otra.txt"; done; echo RIFF > "$d/rocola_algo_paso/algo-paso-2026-12-01-000001-otra.wav"
  # dos monedas y dos canciones que suenan (la salida nueva llena su anillo)
  arranca algo "$d" 130 "$PF3,28:67,28.4:67,29:40,29.6:40,30:13,31.5:13" ROCOLA_SALIDA_NUEVA_PCM=reloj
  if enlaza algo "Telefono del Dueno"; then
    sleep 2; H "$T/" > "$W/algo/pagina.html"; estado > "$W/algo/e0.json"
    si "algo: la pagina trae el boton «Algo pasó» debajo de «Ahora suena» (antes de Spotify)" python3 -c 'import sys;s=open(sys.argv[1]).read();a=s.find("id=\"tAhora\"");b=s.find("id=\"apBoton\"");c=s.find("id=\"tSp\"");sys.exit(0 if 0<a<b<c else 1)' "$W/algo/pagina.html"
    si "algo: la pagina trae las cuatro opciones" bash -c "for x in moneda trabo sono_mal otra; do grep -q \"data-q=\\\"\$x\\\"\" '$W/algo/pagina.html' || exit 1; done"
    si "algo: el estado trae «algoPaso»" PY "$W/algo/e0.json" 'd["algoPaso"]["on"] and not d["algoPaso"]["guardando"]'
    si "algo: algo que no es de las cuatro se rechaza (400)" test "$(cod -X POST "$T/api/t55/algo-paso?que=borra")" = 400; sleep 0.3
    sleep 36   # (que suene: el anillo de 20 s se llena; las canciones se piden a los 28-31 s, ya cerrado Ctrl+F3)
    orden "api/t55/algo-paso?que=sono_mal" > "$W/algo/o1.json"
    si "algo: «Sonó mal» contesta con la hora (HH:MM)" PY "$W/algo/o1.json" '__import__("re").match(r"^\d\d:\d\d$", d["apuntado"])'
    sleep 6
    TX=$(ls "$d/rocola_algo_paso/"algo-paso-$HOY-*-sono_mal.txt 2>/dev/null | head -1); WV=${TX%.txt}.wav
    si "algo: se guardo el archivo de texto en rocola_algo_paso/ de los datos" test -s "$TX"
    si "algo: lleva la hora, el NOMBRE del telefono y lo que paso" bash -c "grep -q '^Hora: 20' '$TX' && grep -q '^Telefono: Telefono del Dueno$' '$TX' && grep -q '^Que paso: Sonó mal$' '$TX'"
    si "algo: lleva lo que veia el telefono (lo que suena, cola y creditos), vivo.txt, el nucleo y las bitacoras" bash -c "grep -q '\"creditos\"' '$TX' && grep -q '^== /run/rocola-vivo.txt' '$TX' && grep -q '^== El nucleo' '$TX' && grep -q '^== rocola_os_bitacora.txt' '$TX'"
    si "algo: de la bitacora solo van los ultimos 10 minutos (ningun renglon con fecha de antes)" python3 - "$TX" <<'EOF'
import sys,datetime,re
t=open(sys.argv[1],encoding='utf-8').read(); h=datetime.datetime.strptime(re.search(r'^Hora: (.*)$',t,re.M).group(1),'%Y-%m-%d %H:%M:%S')
p=t.split('== rocola_os_bitacora.txt (')[1].split('\n== ')[0]
fs=[datetime.datetime.strptime(m,'%Y-%m-%d %H:%M:%S') for m in re.findall(r'^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d)',p,re.M)]
sys.exit(0 if fs and min(fs)>=h-datetime.timedelta(minutes=10) else 1)
EOF
    si "algo: ninguna llave en lo guardado" bash -c "! grep -qF '$K' '$TX'"
    si "algo: el WAV es de 20 s, estereo, 44,1 kHz, 16 bits y no es silencio" python3 - "$WV" <<'EOF'
import sys,wave,array,math
w=wave.open(sys.argv[1]); n=w.getnframes(); ok=w.getnchannels()==2 and w.getframerate()==44100 and w.getsampwidth()==2 and abs(n/44100-20)<0.1
a=array.array('h',w.readframes(n)); s=a[::97]; rms=math.sqrt(sum(x*x for x in s)/max(1,len(s)))
print("   (el WAV: %.2f s, rms %.0f)"%(n/44100,rms)); sys.exit(0 if ok and rms>50 else 1)
EOF
    for x in moneda trabo otra; do orden "api/t55/algo-paso?que=$x" > "$W/algo/o-$x.json"; sleep 3; done
    si "algo: los otros tres tambien se guardan (sin WAV)" bash -c "for x in moneda trabo otra; do ls '$d/rocola_algo_paso/'algo-paso-$HOY-*-\$x.txt >/dev/null 2>&1 || exit 1; ls '$d/rocola_algo_paso/'algo-paso-$HOY-*-\$x.wav >/dev/null 2>&1 && exit 1; done; exit 0"
    si "algo: se quedan como mucho 20 (los mas viejos fuera, con su WAV)" bash -c "[ \$(ls '$d/rocola_algo_paso/'*.txt | wc -l) = 20 ] && [ ! -e '$d/rocola_algo_paso/algo-paso-2026-12-01-000001-otra.txt' ] && [ ! -e '$d/rocola_algo_paso/algo-paso-2026-12-01-000001-otra.wav' ]"
    si "algo: la bitacora apunta cada uno con el NOMBRE del telefono" bash -c "[ \$(grep -c 'Algo pasó» desde el telefono «Telefono del Dueno»' '$d/rocola_os_bitacora.txt') -ge 4 ]"
    sleep 1.2; H -X POST "$T/api/bitacora/preparar" > /dev/null; sleep 6
    H -o "$W/algo/bitacora.zip" "$T/descarga/bitacora.zip"
    si "algo: lo guardado sale en la bitacora del telefono (el .zip), con el WAV" bash -c "unzip -l '$W/algo/bitacora.zip' | grep -q 'sono_mal.txt' && unzip -l '$W/algo/bitacora.zip' | grep -q 'sono_mal.wav'"
  else echo "MAL   algo: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin algo
fi

# ---- T1: lo que hace el telefono seguro (la firma con el JS que sirve la rocola: firma.js lo saca de la pagina guardada)
FJ="$G/firma.js"
llave_nueva() { python3 -c 'import secrets,base64;print(base64.urlsafe_b64encode(secrets.token_bytes(32)).decode().rstrip("="))'; }
hash_de() { printf %s "$1" | sha256sum | cut -c1-64; }
num() { H "$B/$1/api/num?n=1" | J 'd["num"][0]'; }
# firmada SALIDA METODO DESTINO LLAVE PAGINA [mas de curl] -> el codigo (y deja en $W/ult el numero y la firma, para repetirla)
firmada() {
  local o="$1" m="$2" r="$3" ll="$4" pg="$5" n f; shift 5
  n=$(num "${r:1:1}"); f=$("$NODE" "$FJ" "$pg" "$ll" "$m" "$r" "$n"); printf '%s %s\n' "$n" "$f" > "$W/ult"
  curl -s -o "$o" -w '%{http_code}' --max-time 20 -X "$m" -H "X-Rocola-Num: $n" -H "X-Rocola-Firma: $f" "$@" "$B$r"
}
# repite SALIDA METODO DESTINO: la misma peticion, con el mismo numero y la misma firma (lo que haria quien la copio de la red)
repite() { local n f; read -r n f < "$W/ult"; curl -s -o "$1" -w '%{http_code}' --max-time 20 -X "$2" -H "X-Rocola-Num: $n" -H "X-Rocola-Firma: $f" "$B$3"; }
# enlaza_seguro ESCENA NOMBRE PROVISIONAL -> el codigo (la pagina /e/ se guarda; la provisional se vuelve la llave del telefono)
enlaza_seguro() { H "$B/e/" > "$W/$1/e.html"; firmada "$W/$1/enlaza.json" POST "/e/enlaza?nombre=$(q "$2")" "$3" "$W/$1/e.html"; }
# viejo LLAVE NOMBRE BANDERAS DATOS: un telefono enlazado de antes (su llave va en la direccion), escrito a mano en el archivo de llaves
viejo() { local ahora; ahora=$(date +%s); printf '%s\t%s\t%s\t%s%s\n' "$(hash_de "$1")" "$2" "$ahora" "$ahora" "${3:+	$3}" >> "$4/rocola_telefonos_llave.txt"; chmod 600 "$4/rocola_telefonos_llave.txt"; }

if [[ " $escenas " == *" seguro "* ]]; then
  echo "== seguro (T1, telefono_seguro)"
  d=$(datos seguro "telefono_seguro=1 algo_paso=1")
  KV=$(llave_nueva); viejo "$KV" "Telefono viejo" "" "$d"
  arranca seguro "$d" 70 "$PF3"
  if espera_puerto && espera_prov seguro; then
    P=$(cat "$W/seguro/prov.txt"); o="$W/seguro"
    si "seguro: el QR nuevo NO vale con la llave en la direccion (/e/<llave>/ da 401)" test "$(cod "$B/e/$P/")" = 401
    H "$B/e/" > "$o/e.html"
    si "seguro: la pagina de enlazar (/e/) trae la firma y no lleva la llave" bash -c "grep -q 'var T55K=' '$o/e.html' && ! grep -qF '$P' '$o/e.html'"
    n=$(num e); si "seguro: enlazar con una firma mala da 401" test "$(cod -X POST -H "X-Rocola-Num: $n" -H "X-Rocola-Firma: $(printf '0%.0s' $(seq 64))" "$B/e/enlaza?nombre=Intruso")" = 401
    si "seguro: enlazar con la firma buena (llave del fragmento) da 200" test "$(enlaza_seguro seguro 'Telefono Seguro' "$P")" = 200
    si "seguro: ... y contesta «seguro» (la pagina se va a /s/ con la llave en el «#»)" PY "$o/enlaza.json" 'd["seguro"] is True'
    si "seguro: el QR sirve una sola vez (repetir el enlace da 401)" test "$(repite "$o/r.json" POST "/e/enlaza?nombre=$(q 'Telefono Seguro')")" = 401
    si "seguro: el archivo de llaves lo apunta como seguro («s») y el viejo sigue con 4 columnas; 0600" bash -c "grep -P '\tTelefono Seguro\t.*\ts$' '$d/rocola_telefonos_llave.txt' >/dev/null && grep -P '\tTelefono viejo\t' '$d/rocola_telefonos_llave.txt' | awk -F'\t' 'NF!=4{exit 1}' && [ \$(stat -c %a '$d/rocola_telefonos_llave.txt') = 600 ]"
    H "$B/s/" > "$o/s.html"; H "$B/s/manifest.webmanifest" > "$o/s-manifest.json"
    si "seguro: la pagina /s/ es la misma para todos (no lleva la llave ni el nombre) y trae la firma" bash -c "grep -q 'var T55K=' '$o/s.html' && ! grep -qF '$P' '$o/s.html' && ! grep -q 'Telefono Seguro' '$o/s.html'"
    si "seguro: el manifiesto de /s/ no lleva start_url (el icono abre la direccion con su «#»)" bash -c "! grep -q start_url '$o/s-manifest.json' && grep -q '\"scope\"' '$o/s-manifest.json'"
    c=$(firmada "$o/e1.json" GET /s/api/estado "$P" "$o/s.html" -D "$o/e1.h" -c "$o/galletas")
    si "seguro: el estado firmado da 200, con su nombre y «seguro», sin aviso" bash -c "[ $c = 200 ] && python3 -c 'import json,sys;d=json.load(open(sys.argv[1]));t=d[\"t55tel\"];sys.exit(0 if d[\"nombre\"]==\"Telefono Seguro\" and t[\"seguro\"] and t[\"rol\"]==\"dueno\" and not t[\"avisoEnlazar\"] else 1)' '$o/e1.json'"
    si "seguro: la rocola da el pase de las imagenes (galleta HttpOnly, SameSite=Strict, solo /s/, 10 min)" grep -qiE '^Set-Cookie: rp=[A-Za-z0-9_-]+; Path=/s/; Max-Age=600; HttpOnly; SameSite=Strict' "$o/e1.h"
    si "seguro: una orden COPIADA y repetida se rechaza (428)" test "$(repite "$o/r1.json" GET /s/api/estado)" = 428
    c=$(firmada "$o/a1.json" POST "/s/api/t55/algo-paso?que=otra" "$P" "$o/s.html")
    si "seguro: una orden firmada pasa (Algo paso: 200)" test "$c" = 200
    si "seguro: ... y la misma orden repetida se rechaza (428) y no se apunta dos veces" bash -c "[ \$(curl -s -o /dev/null -w '%{http_code}' -X POST -H \"X-Rocola-Num: \$(cut -d' ' -f1 '$W/ult')\" -H \"X-Rocola-Firma: \$(cut -d' ' -f2 '$W/ult')\" '$B/s/api/t55/algo-paso?que=otra') = 428 ] && sleep 4 && [ \$(grep -c 'Algo pasó» desde el telefono «Telefono Seguro»' '$d/rocola_os_bitacora.txt') = 1 ]"
    n=$(num s); f=$("$NODE" "$FJ" "$o/s.html" "$P" GET /s/api/estado "$n"); fm=$(printf %s "$f" | tr '0-9a-f' '1-9a-f0')
    si "seguro: una firma MALA se rechaza (401)" test "$(cod -H "X-Rocola-Num: $n" -H "X-Rocola-Firma: $fm" "$B/s/api/estado")" = 401
    n=$(num s); f=$("$NODE" "$FJ" "$o/s.html" "$P" GET /s/api/estado "$n")
    si "seguro: una firma de otra orden no sirve para esta (401)" test "$(cod -X POST -H "X-Rocola-Num: $n" -H "X-Rocola-Firma: $f" "$B/s/api/volumen?pct=100")" = 401
    n=$(llave_nueva | cut -c1-32); f=$("$NODE" "$FJ" "$o/s.html" "$P" GET /s/api/estado "$n")
    si "seguro: un numero inventado (que no dio la rocola) se rechaza (428)" test "$(cod -H "X-Rocola-Num: $n" -H "X-Rocola-Firma: $f" "$B/s/api/estado")" = 428
    n=$(num s); f=$("$NODE" "$FJ" "$o/s.html" "$KV" GET /s/api/estado "$n")
    si "seguro: el telefono viejo no entra por /s/ firmando con su llave (401: /s/ es solo de los seguros)" test "$(cod -H "X-Rocola-Num: $n" -H "X-Rocola-Firma: $f" "$B/s/api/estado")" = 401
    si "seguro: sin firma no hay nada (401)" test "$(cod "$B/s/api/estado")" = 401
    si "seguro: el seguro YA NO entra con la llave en la direccion (/t/<llave>/: 401)" test "$(cod "$B/t/$P/api/estado")" = 401
    H "$B/t/$KV/api/estado" > "$o/viejo.json"
    si "seguro: el telefono VIEJO sigue entrando como hoy (/t/<llave>/) y trae el aviso de «vuelve a enlazar»" PY "$o/viejo.json" 'd["nombre"]=="Telefono viejo" and d["t55tel"]["avisoEnlazar"] and not d["t55tel"]["seguro"]'
    H "$B/t/$KV/" > "$o/viejo.html"
    si "seguro: la pagina del viejo trae el aviso (escondido hasta que el estado lo pide)" grep -q 'id="t1Aviso"' "$o/viejo.html"
    si "seguro: con el pase, una descarga de solo leer pasa; sin el pase, 401" bash -c "[ \$(curl -s -o /dev/null -w '%{http_code}' -b '$o/galletas' '$B/s/descarga/diagnostico.txt') != 401 ] && [ \$(curl -s -o /dev/null -w '%{http_code}' '$B/s/descarga/diagnostico.txt') = 401 ]"
    si "seguro: el pase no sirve para mandar (POST con la galleta y sin firma: 401)" test "$(curl -s -o /dev/null -w '%{http_code}' -b "$o/galletas" -X POST "$B/s/api/volumen?pct=100")" = 401
    si "seguro: la bitacora apunta el enlace seguro con el nombre" grep -q 'se enlazo el telefono «Telefono Seguro» de la forma segura, como dueno' "$d/rocola_os_bitacora.txt"
    si "seguro: ninguna llave en la bitacora ni en lo que escribe el programa" bash -c "! grep -rqF -e '$P' -e '$KV' '$d/rocola_os_bitacora.txt' '$o/salida.txt' '$o/run'"
  else echo "MAL   seguro: no arranco"; mal=$((mal + 1)); fi
  fin seguro
fi

# ====================================================================================================================================
if [[ " $escenas " == *" roles "* ]]; then
  echo "== roles (T2, telefono_roles; con T1 y pedir encendidos)"
  d=$(datos roles "telefono_roles=1 telefono_seguro=1 telefono_pedir=1 algo_paso=1 anuncio_bar=1")
  KD=$(llave_nueva); KE=$(llave_nueva); viejo "$KD" "Dueno viejo" "" "$d"; viejo "$KE" "Encargado viejo" "e" "$d"
  arranca roles "$d" 120 "$PF3"; T0=$(date +%s)
  if espera_puerto && espera_prov roles; then
    o="$W/roles"; P=$(cat "$o/prov.txt")
    si "roles: el dueno se enlaza (de entrada, «Dueño (todo)»)" test "$(enlaza_seguro roles 'Celular del dueno' "$P")" = 200
    H "$B/s/" > "$o/s.html"; TE=$B/t/$KE
    H "$TE/api/estado" > "$o/enc.json"
    si "roles: el encargado ve su estado (200) y dice «encargado», sin «agregar»" PY "$o/enc.json" 'd["t55tel"]["rol"]=="encargado" and not d["t55tel"]["agrega"]'
    : > "$o/403.txt"
    for x in "GET api/ajustes" "GET api/ajustes/ver" "POST api/ajustes?k=v" "POST api/volumen?pct=100" "POST api/mudo" "POST api/noche?on=1" "POST api/noche/probar" "POST api/spotify?on=1" "POST api/reabrir" \
             "POST api/bitacora/preparar" "GET descarga/bitacora.zip" "GET descarga/diagnostico.txt" "POST api/diagnostico/pedir" "POST api/sistema/mirar" "POST api/sistema/reiniciar" \
             "POST api/t55/anuncio?on=1&texto=x" "POST api/t55/encargado?nombre=x" "GET api/pantalla.jpg" "POST api/perfil/poner?id=1" "POST api/subir" "POST api/inventada"; do
      set -- $x; c=$(cod -X "$1" "$TE/$2"); [ "$c" = 403 ] || echo "   ($x: $c)"; echo "$c" >> "$o/403.txt"
    done
    si "roles: el encargado recibe 403 en TODO lo que no le toca (21 ordenes: volumen, noche, ajustes, Y mas, descargas, agregar...)" bash -c "[ \$(grep -c '^403$' '$o/403.txt') = 21 ]"
    H "$TE/api/estado" > "$o/enc2.json"
    si "roles: ... y nada cambio (el volumen sigue igual)" bash -c "python3 -c 'import json,sys;a=json.load(open(sys.argv[1]));b=json.load(open(sys.argv[2]));sys.exit(0 if a[\"volumen\"]==b[\"volumen\"] and a[\"noche\"][\"on\"]==b[\"noche\"][\"on\"] else 1)' '$o/enc.json' '$o/enc2.json'"
    si "roles: el encargado SI puede «Algo pasó» (200)" test "$(curl -s -o "$o/algo.json" -w '%{http_code}' --max-time 20 -X POST "$TE/api/t55/algo-paso?que=moneda")" = 200; sleep 0.4
    # (la 59, ERRORES-59 punto 13) la respuesta de una orden trae tambien lo de este telefono: la pagina no «olvida» un rato que es de encargado
    si "roles: la respuesta de una orden del encargado dice «encargado» (t55tel), como su estado" PY "$o/algo.json" 'd["t55tel"]["rol"]=="encargado" and not d["t55tel"]["agrega"]'
    si "roles: el encargado SI puede buscar canciones (200)" test "$(cod "$TE/api/pedir/buscar?q=Cancion")" = 200
    c=$(cod -X POST "$TE/api/pedir/saltar"); si "roles: el encargado SI llega a la fila (TF contesta, no 403: $c)" test "$c" != 403 -a "$c" != 401; sleep 0.4
    H "$TE/" > "$o/enc.html"; H "$B/t/$KD/" > "$o/dueno.html"
    si "roles: la pagina del encargado es la misma de todos (lo esconde el estado; la rocola comprueba)" cmp -s "$o/enc.html" "$o/dueno.html"
    si "roles: el dueno VIEJO (sin firma) no puede agregar encargados con la llave segura encendida (409)" test "$(cod -X POST "$B/t/$KD/api/t55/encargado?nombre=Celular%20de%20Ana")" = 409
    c=$(firmada "$o/q1.json" POST "/s/api/t55/encargado?nombre=$(q 'Celular de Ana')" "$P" "$o/s.html")
    si "roles: el dueno seguro agrega un encargado: 200 con un QR (cifrado con su llave)" bash -c "[ $c = 200 ] && python3 -c 'import json,sys;q=json.load(open(sys.argv[1]))[\"qr\"];sys.exit(0 if q[\"cifrado\"] and 590<=q[\"seg\"]<=600 and q[\"nombre\"]==\"Celular de Ana\" else 1)' '$o/q1.json'"
    si "roles: ... y la respuesta trae lo de este telefono (dueno, seguro, puede agregar): la tarjeta del QR no se esconde (la 59, punto 13)" PY "$o/q1.json" 'd["t55tel"]["rol"]=="dueno" and d["t55tel"]["seguro"] and d["t55tel"]["agrega"]'
    PA=$(cat "$o/prov.txt"); QN=$(J 'd["qr"]["n"]' < "$o/q1.json"); QD=$(J 'd["qr"]["d"]' < "$o/q1.json"); QM=$(J 'd["qr"]["num"]' < "$o/q1.json")
    QB=$("$NODE" "$FJ" "$o/s.html" "$P" qr "$QM" "$QD"); URL=$(python3 "$G/qr.py" "$QN" "$QB" "$o/qr-encargado.png")
    if python3 -c "import cv2" 2>/dev/null; then
    si "roles: el QR, descifrado con la llave del dueno, se lee (OpenCV) y es /e/#<llave nueva> (la llave despues del «#»)" test "$URL" = "$B/e/#$PA"
    URL2=$(python3 "$G/qr.py" "$QN" "$QD"); si "roles: sin la llave del dueno el QR no se lee (va cifrado)" test "$URL2" != "$B/e/#$PA"
    else echo "SIN   roles: no hay OpenCV (cv2): no se lee el QR del encargado"; fi
    si "roles: el QR pedido por el telefono no vale en la direccion (401)" test "$(cod "$B/e/$PA/")" = 401
    si "roles: un encargado no puede agregar telefonos (403)" test "$(cod -X POST "$TE/api/t55/encargado?nombre=Otro")" = 403
    # (Ctrl+F3 se cierra a los 25 s: cerrarlo anula el QR que se veia ahi, NO el que pidio el telefono del dueno)
    while [ $(( $(date +%s) - T0 )) -lt 28 ]; do sleep 0.5; done
    si "roles: el empleado escanea (ya cerrado Ctrl+F3) y queda enlazado (200)" test "$(enlaza_seguro roles 'cualquier cosa' "$PA")" = 200
    si "roles: ... como ENCARGADO y con el nombre que escribio el dueno" grep -qP '\tCelular de Ana\t.*\tse$' "$d/rocola_telefonos_llave.txt"
    si "roles: el QR del encargado sirve una sola vez" test "$(repite "$o/r.json" POST "/e/enlaza?nombre=$(q 'cualquier cosa')")" = 401
    c=$(firmada "$o/ana.json" GET /s/api/estado "$PA" "$o/s.html")
    si "roles: el encargado nuevo (seguro) ve su estado: encargado" bash -c "[ $c = 200 ] && python3 -c 'import json,sys;d=json.load(open(sys.argv[1]));sys.exit(0 if d[\"nombre\"]==\"Celular de Ana\" and d[\"t55tel\"][\"rol\"]==\"encargado\" else 1)' '$o/ana.json'"
    c=$(firmada "$o/ana2.json" POST "/s/api/volumen?pct=100" "$PA" "$o/s.html"); si "roles: el encargado seguro, bien firmado, tampoco mueve el volumen (403)" test "$c" = 403
    c=$(firmada "$o/ana3.json" POST "/s/api/t55/encargado?nombre=Beto" "$PA" "$o/s.html"); si "roles: ni agrega telefonos (403)" test "$c" = 403
    c=$(firmada "$o/q2.json" POST "/s/api/t55/encargado?nombre=$(q 'Dueno viejo')" "$P" "$o/s.html"); si "roles: no se puede usar el nombre de un telefono de dueno (409)" test "$c" = 409
    c=$(firmada "$o/q3.json" POST "/s/api/t55/encargado?nombre=Beto" "$P" "$o/s.html"); PB=$(cat "$o/prov.txt")
    si "roles: el quinto telefono se agrega" bash -c "[ $c = 200 ]" && si "roles: ... y se enlaza" test "$(enlaza_seguro roles x "$PB")" = 200
    c=$(firmada "$o/q4.json" POST "/s/api/t55/encargado?nombre=Caro" "$P" "$o/s.html"); si "roles: con 5 telefonos no se puede pedir otro QR (409, el mismo tope)" test "$c" = 409
    c=$(firmada "$o/q5.json" POST "/s/api/t55/encargado?nombre=" "$P" "$o/s.html"); si "roles: sin nombre se rechaza (400)" test "$c" = 400
    si "roles: la bitacora apunta quien pidio el QR y como quedo el encargado" bash -c "grep -q 'el telefono «Celular del dueno» pidio un QR para enlazar al encargado «Celular de Ana»' '$d/rocola_os_bitacora.txt' && grep -q 'telefono «Celular de Ana» de la forma segura, como encargado (su QR lo pidio el telefono «Celular del dueno»)' '$d/rocola_os_bitacora.txt'"
    si "roles: ninguna llave en la bitacora ni en lo que escribe el programa" bash -c "! grep -rqF -e '$P' -e '$PA' -e '$PB' -e '$KD' -e '$KE' '$d/rocola_os_bitacora.txt' '$o/salida.txt' '$o/run'"
  else echo "MAL   roles: no arranco"; mal=$((mal + 1)); fi
  fin roles
fi

# ====================================================================================================================================
if [[ " $escenas " == *" f3 "* ]]; then
  echo "== f3 (Ctrl+F3 -> Telefono: las pestanas «Telefonos» y «Mas funciones», apagado y encendido)"
  # cuatro telefonos INVENTADOS (huellas de 64 «a», «b», ... que no son de ninguna llave): uno viejo, uno seguro, un encargado seguro y un encargado viejo
  ahora=$(date +%s)
  falsos() { printf '%s\tCelular del Dueno\t%s\t%s\n%s\tTablet de la barra\t%s\t%s\ts\n%s\tCelular de Ana\t%s\t%s\tse\n%s\tCelular de Beto\t%s\t%s\te\n' \
      "$(printf 'a%.0s' $(seq 64))" $((ahora-86400*9)) $((ahora-300)) "$(printf 'b%.0s' $(seq 64))" $((ahora-86400*3)) $((ahora-7200)) \
      "$(printf 'c%.0s' $(seq 64))" $((ahora-86400)) $((ahora-60)) "$(printf 'd%.0s' $(seq 64))" $((ahora-86400*2)) $((ahora-86400)); }
  for c in apagado encendido; do
    kv=""; [ $c = encendido ] && kv="anuncio_bar=1 algo_paso=1 telefono_seguro=1 telefono_roles=1"
    # (apagado: los telefonos como estan hoy, 4 columnas; encendido: con las banderas «s» y «e» de T1 y T2)
    d=$(datos f3-$c "$kv"); if [ $c = encendido ]; then falsos; else falsos | cut -f1-4; fi > "$d/rocola_telefonos_llave.txt"; chmod 600 "$d/rocola_telefonos_llave.txt"
    o="$W/f3-$c"
    # 7 s: Ctrl+F3; 9.5 s: la seccion Telefono (pestana «Telefonos»); 12 s: captura; 13 s: «Encargado»; 14.5 s: captura; 16 s: «Mas funciones»; 18 s: captura
    pulsa="7.0:$F3,9.5:toca:UnicaSeccion:telefono"; cap="12:$o/telefonos.png"
    [ $c = encendido ] && { pulsa="$pulsa,13:toca:Unica:¿Quién lo va a usar?:1"; cap="$cap,14.5:$o/encargado.png"; }
    pulsa="$pulsa,16:toca:UnicaPestana3"; cap="$cap,18:$o/mas.png"
    arranca f3-$c "$d" 24 "$pulsa,21:toca:UnicaListo" ROCOLA_CAPTURA="$cap"; fin f3-$c
  done
  si "f3: hay capturas de las dos pestanas, apagado y encendido" bash -c "ls '$W/f3-apagado/telefonos.png' '$W/f3-apagado/mas.png' '$W/f3-encendido/telefonos.png' '$W/f3-encendido/encargado.png' '$W/f3-encendido/mas.png' >/dev/null"
  si "f3: con todo encendido la pestana «Telefonos» se ve distinta (la lista de dos renglones y «¿Quien lo va a usar?»)" bash -c "! cmp -s '$W/f3-apagado/telefonos.png' '$W/f3-encendido/telefonos.png'"
  si "f3: elegir «Encargado» cambia la pantalla" bash -c "! cmp -s '$W/f3-encendido/telefonos.png' '$W/f3-encendido/encargado.png'"
  si "f3: los telefonos inventados siguen en el archivo (Ctrl+F3 no los quito ni les cambio la forma)" bash -c "[ \$(wc -l < '$W/datos-f3-encendido/rocola_telefonos_llave.txt') = 4 ] && [ \$(stat -c %a '$W/datos-f3-encendido/rocola_telefonos_llave.txt') = 600 ]"
  guarda_tapado "$W/f3-apagado/telefonos.png" t-rocola-telefonos-apagado.png; guarda_tapado "$W/f3-apagado/mas.png" t-rocola-mas-apagado.png
  guarda_tapado "$W/f3-encendido/telefonos.png" t1-t2-rocola-telefonos-encendido.png; guarda_tapado "$W/f3-encendido/encargado.png" t2-rocola-enlazar-encargado.png
  guarda_tapado "$W/f3-encendido/mas.png" t-rocola-mas-encendido.png
  # la base con los mismos telefonos (solo para mirarla junto a la apagada: con todo apagado deben verse iguales, salvo el QR y la cuarta pestana)
  if [ -f "$REF/rocola-xp.dll" ]; then
    RXSAVE=("${RX[@]}"); RX=(dotnet "$REF/rocola-xp.dll")
    d=$(datos f3-base ""); falsos | cut -f1-4 > "$d/rocola_telefonos_llave.txt"; o="$W/f3-base"
    arranca f3-base "$d" 20 "7.0:$F3,9.5:toca:UnicaSeccion:telefono,17:toca:UnicaListo" ROCOLA_CAPTURA="12:$o/telefonos.png"; fin f3-base; RX=("${RXSAVE[@]}")
    guarda_tapado "$W/f3-base/telefonos.png" t-rocola-telefonos-base.png
  fi
  # apagada contra la base: la tarjeta «Telefonos enlazados» (a la derecha, sin el QR ni la hora del QR) debe salir igual punto por punto
  [ -f "$W/f3-base/telefonos.png" ] && si "f3: apagado, la lista de telefonos se ve IGUAL que en la base" python3 -c "
from PIL import Image, ImageChops
import sys
a=Image.open(sys.argv[1]).convert('RGB').crop((735,280,1100,640)); b=Image.open(sys.argv[2]).convert('RGB').crop((735,280,1100,640))
sys.exit(0 if ImageChops.difference(a,b).getbbox() is None else 1)" "$W/f3-apagado/telefonos.png" "$W/f3-base/telefonos.png"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" pagina "* ]]; then
  echo "== pagina (el JS con todo encendido)"
  for f in "$W/roles/s.html" "$W/roles/enc.html" "$W/roles/e.html"; do
    [ -f "$f" ] || continue
    python3 - "$f" "$W/js-$(basename "$f").js" <<'EOF'
import re,sys
s=open(sys.argv[1],encoding='utf-8').read(); js=re.findall(r'<script>(.*?)</script>',s,re.S)
open(sys.argv[2],'w',encoding='utf-8').write('\n;\n'.join('(function(){'+j+'\n})' for j in js))
EOF
    si "pagina: el JS de $(basename "$f") es JavaScript valido (node --check)" "$NODE" --check "$W/js-$(basename "$f").js"
  done
fi

echo "$bien bien y $mal mal"
[ "$mal" = 0 ]
