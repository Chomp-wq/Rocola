#!/bin/bash
# Capturas REALES de «Hoy» del gestor de Archivos (Ctrl+F3 -> Archivos), con datos y memoria USB INVENTADOS.
# Uso: flock -o /root/rocola-trabajo/fase11/pesado.lock bash cap.sh
set -u
W=/root/rocola-trabajo/obra49-MA; REF=/root/rocola-trabajo/ref-e80bfb7
D=$W/datos; U=$W/usb; O=$W/caps2; rm -rf "$D" "$U" "$O"; mkdir -p "$D" "$U" "$O/run"
cp /root/rocola-trabajo/port/ventanas/datos0/rocola_teclas.txt "$D/"; sed -i 's/^moneda=.*/moneda=53/' "$D/rocola_teclas.txt"
cp -r /root/rocola-trabajo/port/ventanas/datos0/musica "$D/musica"
printf 'spotify=0\n' > "$D/rocola_os.txt"
printf 'volumen=80\nmoneda=1\n' > "$D/rocola_config.txt"
printf 'cumple|Mi cumple|12|8\n' > "$D/rocola_fechas.txt"
printf 'Pendientes del bar\r\n- cambiar el foco del escaparate\r\n- preguntar por la funda del disco\r\n' > "$D/notas.txt"
printf 'token=LLAVEINVENTADA-0123456789abcdef\n' > "$D/rocola_genius.txt"; chmod 600 "$D/rocola_genius.txt"
echo "de internet" > "$D/0_bajado.txt"
mkdir -p "$D/letras" "$D/respaldo"; echo x > "$D/letras/a.lrc"; echo x > "$D/respaldo/viejo.txt"
head -c 52000 /dev/urandom > "$D/rocola_historial.txt"
m() { mkdir -p "$U/$(dirname "$1")"; truncate -s "$2" "$U/$1"; }
for t in "01 Camino de tierra" "02 La noche larga" "03 Lluvia en el patio" "04 Vuelve al mar" "05 Sin prisa"; do m "Los Cuervos del Sur/Mar de Fondo/$t.mp3" 4M; done
m "Los Cuervos del Sur/Mar de Fondo/cover.jpg" 300K
for t in "01 Domingo" "02 Cumbia del tren" "03 Ya no hay vuelta"; do m "Los Cuervos del Sur/Tierra Caliente/$t.mp3" 5M; done
for t in "01 Azul" "02 Una mas"; do m "Trio Aguamarina/Primeras Olas/$t.mp3" 3M; done
m "Chavela Montes/Boleros de Madrugada/01 Quedate.mp3" 4M
m "Fotos de la boda/IMG_0001.jpg" 2M; m "Programas/instalar.exe" 8M; m "lista de canciones.txt" 2K
E() { python3 /home/user/Rocola/.claude/worktrees/agent-aff2e6a69af19b8b7/sistema/rocola/Xp/Pruebas/RocolaOs/archivos/teclas.py "$@"; }
P="6:17+114,8:toca:UnicaLista,$(E 8.5 0.12 rocola_gen),10.5:13"
P="$P,13:27,14:toca:UnicaLista,$(E 14.5 0.12 notas),16:13,19:27"
P="$P,20:toca:UnicaLista,$(E 20.5 0.12 0_baj),22.5:toca:Unica:Borrar,25:toca:ConfirmaSi,27:toca:UnicaPestana2"
C="12:hoy-llave,18:hoy-texto,24:hoy-confirma,29.5:hoy-papelera"
c=""; IFS=',' read -ra L <<< "$C"; for x in "${L[@]}"; do c="$c,${x%%:*}:$O/${x#*:}.png"; done; c="${c#,}"
cd "$D"
env ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_DATOS="$D" ROCOLA_RUN="$O/run" ROCOLA_ALSA=null ROCOLA_PULSA="$P" ROCOLA_CAPTURA="$c" ROCOLA_CAPTURA_SALE=0 \
  ROCOLA_VENTANA_UNICA_VA=archivos ROCOLA_OS=archivos ROCOLA_ARCHIVOS_USB="$U" dotnet "$REF/rocola-xp.dll" > "$O/salida.txt" 2>&1 &
p=$!; sleep 34; kill -TERM $p 2>/dev/null; sleep 3; kill -KILL $p 2>/dev/null; wait $p 2>/dev/null; ls -la "$O"
