#!/bin/bash
# LA PRUEBA DE LAS TECNICAS DESDE EL TELEFONO (la 55, 17-12-2026; RocolaOs.TelefonoAjustes.cs y RocolaOs.Tecnicas*.cs). La rocola entera fuera de pantalla (llvmpipe), sin sonido
# de verdad (ROCOLA_ALSA=null), con datos INVENTADOS y dos telefonos ya enlazados en rocola_telefonos_llave.txt: «Teléfono del Dueño» (dueno) y «Teléfono del Encargado» (T2).
# El «telefono» es Python (tecnicas.py) contra 127.0.0.1 (ROCOLA_TELEFONO_PRUEBA=1). Nada de esto es el A4 ni un telefono de verdad.
#   bash prueba.sh PROGRAMA [capturas]      PROGRAMA: carpeta con rocola-xp.dll (JIT) o aot:CARPETA
#   capturas: ademas saca las fotos del telefono a 390x844 con Chromium (fotos.mjs; necesita NODE y NODE_PATH con playwright-core y @sparticuz/chromium) en capturas/
#   W (carpeta de trabajo, se rehace), DATOS0 (los datos de partida, se copian), PUERTO
# Al final «N bien y M mal» (y sale con 1 si hay alguna MAL).
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [capturas]}"; shift
W=${W:-/tmp/rocola-telefono-tecnicas}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
PUERTO=${PUERTO:-18831}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W/run"
d="$W/datos"; mkdir -p "$d"; cp -r "$DATOS0"/. "$d"/
# las tecnicas apagadas (de fabrica), sin la llave segura (T1) y con los roles (T2) encendidos; el modo billar encendido
{ for k in tecnica_radio tecnica_mono_bandas tecnica_eq_reactivo tecnica_curva_volumen tecnica_retardo tecnica_tope tecnica_paso_alto tecnica_zumbido_mas tecnica_tono_parejo_nuevo golpes_sueltos; do
    printf '%s=0\r\n' "$k"; done; printf 'telefono_seguro=0\r\ntelefono_roles=1\r\ncelular_nuevo=0\r\n'; } > "$d/rocola_os.txt"
sed -i '/^local_auto=/d' "$d/rocola_config.txt" 2>/dev/null; printf 'local_auto=1\r\n' >> "$d/rocola_config.txt"
llave() { python3 -c 'import secrets,base64;print(base64.urlsafe_b64encode(secrets.token_bytes(32)).decode().rstrip("="))'; }
hash_de() { printf %s "$1" | sha256sum | cut -c1-64; }
KD=$(llave); KE=$(llave); ahora=$(date +%s)
printf '%s\t%s\t%s\t%s\n' "$(hash_de "$KD")" "Teléfono del Dueño" "$ahora" "$ahora" > "$d/rocola_telefonos_llave.txt"
printf '%s\t%s\t%s\t%s\te\n' "$(hash_de "$KE")" "Teléfono del Encargado" "$ahora" "$ahora" >> "$d/rocola_telefonos_llave.txt"
chmod 600 "$d/rocola_telefonos_llave.txt"
( cd "$d" && exec env ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$W/run" ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 \
    ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
    ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PUERTO ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff \
    timeout 900 "${RX[@]}" > "$W/salida.txt" 2>&1 ) &
PID=$!
B=http://127.0.0.1:$PUERTO
for i in $(seq 1 300); do python3 -c "import urllib.request,sys;urllib.request.urlopen('$B/t/$KD/api/estado',timeout=3)" 2>/dev/null && break; sleep 0.5; done
sleep 2
python3 "$G/tecnicas.py" "$B/t/$KD" "$B/t/$KE" "$d"; r=$?
if [ "${1:-}" = capturas ]; then
  "${NODE:-node}" "$G/fotos.mjs" "$B/t/$KD" "$G/capturas" || r=1
fi
if grep -rqF -e "$KD" -e "$KE" "$d/rocola_os_bitacora.txt" "$W/salida.txt" 2>/dev/null; then echo "MAL   una llave quedo escrita en la bitacora o en la salida"; r=1; else echo "BIEN  ninguna llave en la bitacora ni en la salida"; fi
kill $PID 2>/dev/null; pkill -P $PID 2>/dev/null; wait $PID 2>/dev/null
exit $r
