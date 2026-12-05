#!/bin/bash
# dia.sh PROGRAMA NOMBRE "AAAA-MM-DD HH:MM" "lineas de rocola_os.txt (separadas por \n)" [SEGUNDOS_CAPTURA] [VAR=valor...]
# (arreglo 52, la aurora de dia) El reposo CON MUSICA a 1280x1024 fuera de pantalla, con la hora y la fecha que se pida: una captura en
# $CAPTURAS/NOMBRE.png. Usa los datos de aurora-vibra (musica sintetica que mueve las ocho bandas, MP3 con su letra inventada en la USLT).
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="$1"; n="$2"; f="$3"; os="$4"; cap="${5:-110}"; shift 5 2>/dev/null || shift $#   # cap: un tiempo (s) o varios separados por comas (las capturas van a $W/frames/NOMBRE-S.png y la del medio tambien a $CAPTURAS/NOMBRE.png)
W=${W:-/root/rocola-trabajo/arreglos52/aurora-w}; CAPTURAS=${CAPTURAS:-/root/rocola-trabajo/arreglos52/aurora-capturas}
RES=${RES:-1280x1024}
mkdir -p "$W/frames" "$W/$n/run" "$W/$n/datos" "$CAPTURAS"
( cd "$W/datos-frios" && tar cf - --exclude=./musica . ) | ( cd "$W/$n/datos" && tar xf - )
printf 'dir=%s\r\n' "$W/datos-frios/musica" > "$W/$n/datos/rocola_config.txt"
printf '%b' "$os" > "$W/$n/datos/rocola_os.txt"
AL=$W/alsa; mkdir -p "$AL"
[ -f "$AL/libasound_module_pcm_reloj.so" ] || gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$W/$n/alsa.conf"
IFS=, read -ra ts <<< "$cap"; lista=""; for t in "${ts[@]}"; do lista="$lista,$t:$W/frames/$n-$t.png"; done; lista=${lista#,}; ultimo=${ts[$((${#ts[@]}-1))]}; medio=${ts[$((${#ts[@]}/2))]}
PULSA="20:45,21:45,32:13,38:13,44:27"
rx="dotnet $(cd "$prog" && pwd)/rocola-xp.dll"
( cd "$W/$n/datos" && exec env -u ROCOLA_OS ROCOLA_OS=1 ROCOLA_DATOS="$W/$n/datos" ROCOLA_RUN="$W/$n/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$W/$n/alsa.conf \
   ROCOLA_PANTALLA=fuera:$RES ROCOLA_LETRAS_XP=/nonexistent TZ=America/Mexico_City ROCOLA_CIUDAD="19.43,-99.13,Ciudad de México" ROCOLA_CLIMA_API=http://127.0.0.1:9 \
   ROCOLA_CIELO_FECHA="$f" ROCOLA_PULSA="$PULSA" ROCOLA_CAPTURA="$lista" ROCOLA_CAPTURA_SALE=1 "$@" timeout -s TERM $((ultimo + 40)) $rx ) > "$W/$n/salida.txt" 2>&1
cp "$W/frames/$n-$medio.png" "$CAPTURAS/$n.png" 2>/dev/null; echo "$n: $(ls -la $CAPTURAS/$n.png 2>&1 | awk '{print $5}')"
