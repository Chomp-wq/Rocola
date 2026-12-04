#!/bin/bash
# Capturas REALES de «Hoy» del gestor de Archivos (Ctrl+F3 -> Archivos), con datos y memoria USB INVENTADOS.
# Uso: flock -o /root/rocola-trabajo/fase11/pesado.lock bash cap.sh
set -u
W=/root/rocola-trabajo/obra49-MA; REF=/root/rocola-trabajo/ref-e80bfb7
D=$W/datos; U=$W/usb; O=$W/caps; rm -rf "$D" "$U" "$O"; mkdir -p "$D" "$U" "$O/run"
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
P="6:17+114,8.5:toca:UnicaPestana1"
P="$P,12:toca:UnicaLista,12.3:76,12.45:79,12.6:83,14:13"
P="$P,17:toca:UnicaPestana0,18.5:toca:UnicaLista,18.8:82,18.92:79,19.04:67,19.16:79,19.28:76,19.4:65,19.52:95,19.64:71,19.76:69,19.88:78,21:13"
P="$P,24:27,25:toca:UnicaLista,25.3:78,25.42:79,25.54:84,25.66:65,25.78:83,27:13,30:27"
P="$P,31:toca:UnicaLista,31.3:48,31.42:95,31.54:66,31.66:65,31.78:74,33:toca:Unica:Borrar,36:toca:ConfirmaSi,38:toca:UnicaPestana2"
C="7.5:hoy-datos,11:hoy-usb,15:hoy-usb-dentro,22.5:hoy-llave,28.5:hoy-texto,34.5:hoy-confirma,41:hoy-papelera"
c=""; IFS=',' read -ra L <<< "$C"; for x in "${L[@]}"; do c="$c,${x%%:*}:$O/${x#*:}.png"; done; c="${c#,}"
cd "$D"
env ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_DATOS="$D" ROCOLA_RUN="$O/run" ROCOLA_ALSA=null ROCOLA_PULSA="$P" ROCOLA_CAPTURA="$c" ROCOLA_CAPTURA_SALE=0 \
  ROCOLA_VENTANA_UNICA_VA=archivos ROCOLA_OS=archivos ROCOLA_ARCHIVOS_USB="$U" dotnet "$REF/rocola-xp.dll" > "$O/salida.txt" 2>&1 &
p=$!; sleep 44; kill -TERM $p 2>/dev/null; sleep 3; kill -KILL $p 2>/dev/null; wait $p 2>/dev/null; ls -la "$O"
