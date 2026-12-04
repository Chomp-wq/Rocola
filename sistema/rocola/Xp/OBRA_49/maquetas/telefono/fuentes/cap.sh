#!/bin/bash
# capturas de MT (maqueta del telefono): bash cap.sh  (una sola tanda, dentro del candado)
W=/root/rocola-trabajo/obra49-MT; MF=/root/rocola-trabajo/obra49-MF; prog=/root/rocola-trabajo/ref-e80bfb7; AL=$MF/alsa; LETRAS=$MF/letras
DATOS=$MF/datos-calientes; MUSICA=$MF/datos-frios/musica; CAP=$W/capturas; mkdir -p $CAP
CIUDAD="19.43,-99.13,Ciudad de México"; SINRED="http://127.0.0.1:9"
corre() { local n="$1" seg="$2"; shift 2; local o="$W/run-$n"; rm -rf "$o"; mkdir -p "$o/run" "$o/datos"
  ( cd "$DATOS" && tar cf - . ) | ( cd "$o/datos" && tar xf - ); rm -f "$o/datos/rocola_estado.txt"
  printf 'dir=%s\r\n' "$MUSICA" >> "$o/datos/rocola_config.txt"
  printf 'fiestas=0\ncielo=0\nclima=0\nvidrio=0\n' > "$o/datos/rocola_os.txt"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$o/alsa.conf"
  ( cd "$o/datos" && exec env -u ROCOLA_OS ROCOLA_OS=1 ROCOLA_DATOS="$o/datos" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_LETRAS_XP="$LETRAS" TZ=America/Mexico_City ROCOLA_CIUDAD="$CIUDAD" ROCOLA_CLIMA_API=$SINRED ROCOLA_CIELO_FECHA="2026-11-18 21:00" "$@" timeout -s TERM "$seg" dotnet $prog/rocola-xp.dll ) > "$o/salida.txt" 2>&1 &
}
corre ventana-spotify 60 ROCOLA_VENTANA_UNICA_VA=spotify ROCOLA_PULSA="8:17+114" ROCOLA_CAPTURA="30:$CAP/ventana-spotify.png" ROCOLA_CAPTURA_SALE=1
corre ventana-sonido 60 ROCOLA_VENTANA_UNICA_VA=sonido ROCOLA_PULSA="8:17+114" ROCOLA_CAPTURA="30:$CAP/ventana-sonido.png" ROCOLA_CAPTURA_SALE=1
corre pared 70 ROCOLA_CAPTURA="24:$CAP/pared.png,58:$CAP/escaparate.png" ROCOLA_CAPTURA_SALE=1
wait
corre reposo 140 ROCOLA_PULSA="20:45,21:45,32:13,38:13,44:27" ROCOLA_CAPTURA="110:$CAP/reposo.png" ROCOLA_CAPTURA_SALE=1
wait
