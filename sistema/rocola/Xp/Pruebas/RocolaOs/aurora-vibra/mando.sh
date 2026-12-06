#!/bin/bash
# mando.sh PROGRAMA RESOLUCION SALIDA.png: Ctrl+F3 -> Cielo -> «Aurora y nebulosas» (la ventana abierta ahi con ROCOLA_VENTANA_UNICA_VA) fuera de pantalla
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="$1"; res="$2"; sal="$3"
W=${W:-/root/rocola-trabajo/arreglos52/aurora-w}; n=mando-$res
rm -rf "$W/$n"; mkdir -p "$W/$n/run" "$W/$n/datos"
( cd "$W/datos-frios" && tar cf - --exclude=./musica . ) | ( cd "$W/$n/datos" && tar xf - )
printf 'dir=%s\r\n' "$W/datos-frios/musica" > "$W/$n/datos/rocola_config.txt"; : > "$W/$n/datos/rocola_os.txt"
AL=$W/alsa; printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$W/$n/alsa.conf"
( cd "$W/$n/datos" && exec env ROCOLA_OS=1 ROCOLA_DATOS="$W/$n/datos" ROCOLA_RUN="$W/$n/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$W/$n/alsa.conf \
   ROCOLA_PANTALLA=fuera:$res ROCOLA_LETRAS_XP=/nonexistent TZ=America/Mexico_City ROCOLA_CLIMA_API=http://127.0.0.1:9 ROCOLA_VENTANA_UNICA_VA="cielo#1" ROCOLA_PULSA="3:17+114" \
   ROCOLA_CAPTURA="20:$sal" ROCOLA_CAPTURA_SALE=1 timeout -s TERM 70 dotnet "$(cd "$prog" && pwd)/rocola-xp.dll" ) > "$W/$n/salida.txt" 2>&1
ls -la "$sal" | awk '{print $5}'
