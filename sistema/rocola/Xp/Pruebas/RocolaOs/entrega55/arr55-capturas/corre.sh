#!/bin/bash
# capturas de los arreglos E del telefono (ARR55) a 390x844, datos INVENTADOS (dueno55/datos.sh); el telefono es Chromium headless contra 127.0.0.1
# Hace falta: la rocola compilada (BIN), los datos de Pruebas/RocolaOs/dueno55/datos.sh en /home/claude/d0, y en /home/claude/pwc
# `npm install @sparticuz/chromium playwright-core@1.63.0` (el Chromium de las descargas de Playwright no se pudo bajar aqui).
set -u
BIN=${BIN:-/home/claude/arr55-bin}; W=${W:-/tmp/cap-arr55}; PUERTO=${PUERTO:-18801}; OUT=${OUT:-/home/claude/cap/out}
rm -rf "$W"; mkdir -p "$W" "$OUT"; cp -r /home/claude/d0 "$W/datos"
export ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7
PF3="7.0:17+114,9.5:toca:UnicaSeccion:telefono,15:toca:UnicaListo"
HT() { python3 /home/claude/cap/ht.py "$@"; }
arranca() { local n=$1 seg=$2; mkdir -p "$W/$n/run"; rm -f "$W/$n/prov.txt"
  ( cd "$W/datos" && exec env ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_OS=1 ROCOLA_DATOS="$W/datos" ROCOLA_RUN="$W/$n/run" ROCOLA_ALSA=null \
    ROCOLA_RED_PRUEBA=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
    ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PUERTO ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff ROCOLA_TELEFONO_PROV_ARCHIVO="$W/$n/prov.txt" \
    ROCOLA_PULSA="$PF3" ROCOLA_CAPTURA_SALE=0 timeout $seg dotnet "$BIN/rocola-xp.dll" > "$W/$n/salida.txt" 2>&1 ) & PID=$!; }
espera_puerto() { for i in $(seq 1 300); do HT GET "http://127.0.0.1:$PUERTO/" > /dev/null && return 0; sleep 0.3; done; return 1; }
espera_prov() { for i in $(seq 1 150); do [ -s "$W/$1/prov.txt" ] && return 0; sleep 0.3; done; return 1; }
alto() { kill -TERM $PID 2>/dev/null; wait $PID 2>/dev/null; }
# 1) con todo lo del dueno y el anuncio, SIN la llave segura: el telefono se enlaza a la vieja
printf 'telefono_pedir=1\nrespaldo_usb=1\ntelefono_semana=1\nrevisa_biblioteca=1\nesconder=1\nanuncio_bar=1\ntelefono_roles=1\n' > "$W/datos/rocola_os.txt"
arranca uno 500; espera_puerto && espera_prov uno || { echo "no enlaza"; alto; exit 1; }
sleep 1; P=$(cat "$W/uno/prov.txt")
K=$(HT POST "http://127.0.0.1:$PUERTO/e/$P/enlaza?nombre=Telefono%20del%20dueno" | python3 -c 'import sys,json;print(json.load(sys.stdin).get("llave",""))')
T="http://127.0.0.1:$PUERTO/t/$K"; echo "llave de ${#K}"
PATH=/opt/node22/bin:$PATH node /home/claude/cap/fotos.mjs uno "$T" "$OUT"; echo "fotos uno: $?"
alto
# 2) lo mismo con la llave segura encendida: el telefono viejo sigue, pero ya no puede agregar encargados (E3)
printf 'telefono_pedir=1\nrespaldo_usb=1\ntelefono_semana=1\nrevisa_biblioteca=1\nesconder=1\nanuncio_bar=1\ntelefono_roles=1\ntelefono_seguro=1\n' > "$W/datos/rocola_os.txt"
arranca dos 200; espera_puerto; sleep 3
PATH=/opt/node22/bin:$PATH node /home/claude/cap/fotos.mjs dos "$T" "$OUT"; echo "fotos dos: $?"
alto
