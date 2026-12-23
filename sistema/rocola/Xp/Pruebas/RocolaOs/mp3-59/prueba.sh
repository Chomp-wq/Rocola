#!/bin/bash
# LA PRUEBA DE LOS ARREGLOS DEL MP3 Y DEL SONIDO DE LA 59 (puntos 5, 21 y 26 de planes-59/ERRORES-59.md). Datos INVENTADOS hechos aqui con ffmpeg
# (cada cancion con su tono, para saber cual se oyo); nada se oyo de verdad: lo que sono lo dice la tarjeta de prueba con reloj
# (Pruebas/Windows/alsa/reloj.c) y frecuencias.py de spotify-xp. Las cuentas, con la orden de prueba (--prueba-cadena-nueva otrafrecuencia y
# salto: RocolaOs/RocolaOs.ZzMp3Prueba59.cs); las escenas, con la rocola de verdad fuera de pantalla y el doble «calidad-prueba» (pon FINAL pide
# la cancion con AddSong de XP, mira dice lo que suena y los creditos).
#   bash prueba.sh PROGRAMA [partes...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   partes (de fabrica todas):
#     id3largo        un MP3 cuya etiqueta ID3 dice medir mas que el archivo abre, da las mismas muestras y se mide igual, y pedida en la rocola suena entera y se cobra una vez (RocolaOs.Id3Largo.cs)
#     otrafrecuencia  (punto 5, cuentas) un MP3 con un cuadro de 32 kHz a la mitad se abre reconstruido, da las muestras del original, se mide igual
#     salto           (punto 21, cuentas) despues de un salto sigue justo donde va de corrido, tambien con una cabecera «Info» o «VBRI» del mismo
#                     modo de canales que la musica (MP3 mono, estereo sin «joint», MPEG-2 y VBRI)
#     frecuencia      (punto 5, escena) esa misma cancion pedida en la rocola: suena por la cadena nueva (no por el lector de XP), entera, se
#                     mide, y pedida otra vez se cobra (no quedo «danada»)
#     unafalla        (control, escena) una que falla al leer y una buena: la buena suena enseguida, el credito de la mala se devuelve (como hoy)
#     tresfallas      (punto 26, escena) tres que fallan al leer y una buena: tras las tres, a los 15 s (ROCOLA_TRES_FALLAS_MS) suena la buena y los
#                     tres creditos se devuelven
#     apagon          (punto 26, escena) lo mismo, pero se corta la luz (kill -9) en la espera: al volver no suena otra vez la ultima que fallo
#                     (su credito ya se habia devuelto) y la buena, que esperaba en la cola, suena sola al reabrir (gancho g1781)
#   W (/tmp/rocola-mp3-59; se rehace), DATOS0 (de donde sale rocola_teclas.txt; /tmp/rocola-infinito/datos0)
# Para que una cancion falle al leer a media cancion (un disco que deja de contestar), ROCOLA_CN_FALLA_LEER=rota: las MP3 con «rota» en el nombre
# fallan a los 2 s de musica (RocolaOs/RocolaOs.CadenaNuevaMp3.cs). Cada comprobacion: BIEN o MAL; al final «TODO BIEN (N)» o cuantas MAL.
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SX="$G/../spotify-xp"; CN="$G/../cadena-nueva"
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-otrafrecuencia id3largo salto frecuencia unafalla tresfallas apagon}"
W=${W:-/tmp/rocola-mp3-59}
DATOS0=${DATOS0:-/tmp/rocola-infinito/datos0}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
sec() { echo "== $1"; }
AL=$W/alsa; mkdir -p "$AL"
gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1

# ---------- los MP3 inventados ----------
M=$W/mp3; mkdir -p "$M"
enc() { ffmpeg -hide_banner -loglevel error -y "$@" || exit 1; }
tono() {   # NOMBRE HZ SEG [mas argumentos de salida]
  local n="$1" hz="$2" s="$3"; shift 3
  enc -f lavfi -i "sine=frequency=$hz:sample_rate=44100:duration=$s" -ac 2 -metadata title="${n#* }" -metadata artist="Grupo Prueba" -metadata album="Disco Prueba" -c:a libmp3lame -b:a 192k "$@" "$M/$n.mp3"
}
# para las cuentas: ruido rosa (un seno se parece a si mismo corrido un periodo: el desfase no se veria)
enc -f lavfi -i "anoisesrc=d=10:c=pink:r=44100:a=0.3" -ac 2 -c:a libmp3lame -b:a 192k "$M/conjunto.mp3"            # (ffmpeg: «Info» en estereo y la musica en joint: el arreglo de 1.9 ya lo saltaba)
enc -f lavfi -i "anoisesrc=d=10:c=pink:r=44100:a=0.3" -ac 2 -c:a libmp3lame -b:a 128k -joint_stereo 0 "$M/estereo.mp3"   # («Info» y musica en estereo)
enc -f lavfi -i "anoisesrc=d=10:c=pink:r=44100:a=0.3" -ac 1 -c:a libmp3lame -b:a 128k "$M/mono.mp3"                    # («Info» y musica en mono)
enc -f lavfi -i "anoisesrc=d=8:c=pink:r=22050:a=0.3" -ac 1 -c:a libmp3lame -b:a 64k "$M/mpeg2.mp3"                     # (MPEG-2, mono)
python3 -I "$CN/marcas.py" "$M/estereo.mp3" "$M/itunes.mp3" "$M/vbri.mp3" > /dev/null || exit 1                        # (VBRI en el lugar de la «Info»)
cn() { "${RX[@]}" --prueba-cadena-nueva "$@" 2>&1 | grep -v '^Pantalla: '; }
cuenta() {   # SALIDA_DE_LA_ORDEN: suma sus BIEN y MAL a los de aqui
  local b m; b=$(grep -c '^BIEN' "$1"); m=$(grep -c '^MAL' "$1"); grep -E '^(BIEN|MAL)' "$1"
  bien=$((bien + b)); mal=$((mal + m)); [ "$b" -gt 0 ] || { echo "MAL   la orden no dijo nada"; mal=$((mal + 1)); }
}
export ROCOLA_PANTALLA=fuera:64x64
if [[ " $partes " == *" otrafrecuencia "* ]]; then
  sec "otrafrecuencia (punto 5: cuentas)"
  d=$W/d-of; mkdir -p "$d"; ROCOLA_OS=1 ROCOLA_DATOS=$d ROCOLA_RUN=$d/run cn otrafrecuencia "$M/conjunto.mp3" "$M/estereo.mp3" > "$W/otrafrecuencia.txt"; cuenta "$W/otrafrecuencia.txt"
fi
if [[ " $partes " == *" id3largo "* ]]; then
  sec "id3largo (la etiqueta ID3 dice medir mas que el archivo: cuentas)"
  d=$W/d-id; mkdir -p "$d"; ROCOLA_OS=1 ROCOLA_DATOS=$d ROCOLA_RUN=$d/run cn id3largo "$M/conjunto.mp3" "$M/mono.mp3" "$M/mpeg2.mp3" > "$W/id3largo.txt"; cuenta "$W/id3largo.txt"
fi
if [[ " $partes " == *" salto "* ]]; then
  sec "salto (punto 21: cuentas)"
  d=$W/d-sa; mkdir -p "$d"; ROCOLA_OS=1 ROCOLA_DATOS=$d ROCOLA_RUN=$d/run cn salto "$M/conjunto.mp3" "$M/estereo.mp3" "$M/mono.mp3" "$M/mpeg2.mp3" "$M/vbri.mp3" "$M/itunes.mp3" > "$W/salto.txt"
  grep '^SALTO' "$W/salto.txt" | sed 's/^/   /'; cuenta "$W/salto.txt"
fi
unset ROCOLA_PANTALLA

# ---------- las escenas ----------
tono "01 rota uno" 440 20; tono "02 rota dos" 550 20; tono "03 rota tres" 660 20; tono "04 buena" 330 10
# la de la otra frecuencia: 12 s a 770 Hz con un cuadro de 32 kHz (callado) a la mitad, como en la orden
tono "05 mezcla limpia" 770 12
python3 - "$M/05 mezcla limpia.mp3" "$M/05 mezcla.mp3" <<'EOP' || exit 1
import sys
d = open(sys.argv[1], 'rb').read()
i = 0
if d[:3] == b'ID3': i = 10 + ((d[6] & 0x7f) << 21 | (d[7] & 0x7f) << 14 | (d[8] & 0x7f) << 7 | (d[9] & 0x7f))
kb = [0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320]
cs = []
while i + 4 <= len(d) and d[i] == 0xFF and d[i + 1] & 0xE0 == 0xE0:
    cs.append(i); i += 144000 * kb[d[i + 2] >> 4] // 44100 + ((d[i + 2] >> 1) & 1)
p = cs[len(cs) // 2]; br = d[p + 2] >> 4
c = bytearray(144000 * kb[br] // 32000); c[0] = 0xFF; c[1] = d[p + 1] | 1; c[2] = (br << 4) | (2 << 2); c[3] = d[p + 3]
open(sys.argv[2], 'wb').write(d[:p] + bytes(c) + d[p:])
EOP
rm -f "$M/05 mezcla limpia.mp3"
datos() {   # NOMBRE CANCIONES...: la carpeta de datos (sin nada aprendido) con esas canciones en «musica/Grupo Prueba/Disco Prueba»
  local d="$W/datos-$1"; shift; rm -rf "$d"; mkdir -p "$d/musica/Grupo Prueba/Disco Prueba"
  cp "$DATOS0/rocola_teclas.txt" "$d/"
  for x in "$@"; do cp -p "$M/$x.mp3" "$d/musica/Grupo Prueba/Disco Prueba/"; done
  echo "$d"
}
# abre NOMBRE DATOS "PULSA" "ORDENES" SEGUNDOS FIN [VAR=valor...]: la rocola con esas teclas y las ORDENES del doble a su hora; a los SEGUNDOS, se
# cierra: FIN=term (el boton de poder) o kill (un apagon: kill -9). Deja en $W/NOMBRE: salida.txt, run/, frec.txt, salio y log.txt.
abre() {
  local n="$1" d="$2" pulsa="$3" ord="$4" seg="$5" fin="$6"; shift 6
  local o="$W/$n"; mkdir -p "$o/run"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" > "$o/alsa.conf"
  local T0; T0=$(date +%s.%N)
  ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 ROCOLA_CN_FALLA_LEER=rota ROCOLA_TRES_FALLAS_MS=15000 "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$!
  ( IFS=';'; for x in $ord; do [ -z "$x" ] && continue; s="${x%%:*}"; l="${x#*:}"
      while [ "$(echo "$(date +%s.%N) - $T0 < $s" | bc)" = 1 ]; do sleep 0.1; done
      mkdir -p "$o/run/rocola-xp/spotify"; echo "$l" >> "$o/run/rocola-xp/spotify/prueba-xp"; done ) &
  local q=$!
  sleep "$seg"; kill $q 2>/dev/null
  if [ "$fin" = kill ]; then kill -KILL $p 2>/dev/null; pkill -KILL -f "ROCOLA_RUN=$o/run" 2>/dev/null; else kill -TERM $p 2>/dev/null; fi
  ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
  wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
  cp "$o/run/rocola-xp/spotify/prueba-xp.log" "$o/log.txt" 2>/dev/null || : > "$o/log.txt"
  [ -f "$o/sonado.raw" ] && python3 "$SX/frecuencias.py" "$o/sonado.raw" "$([ -f "$o/registro.txt" ] && echo "$o/registro.txt" || echo 44100)" > "$o/frec.txt"
  [ -f "$o/frec.txt" ] || : > "$o/frec.txt"
  rm -f "$o/sonado.raw"
}
oye() { [ -f "$1" ] || { echo 0.00; return; }; awk -v f="$2" '$3>=f-15 && $3<=f+15 {s+=$2-$1} END {printf "%.2f\n", s+0}' "$1"; }
entre() { python3 -c "import sys; v=float(sys.argv[1]); sys.exit(0 if float(sys.argv[2]) <= v <= float(sys.argv[3]) else 1)" "$1" "$2" "$3"; }
cobro() { grep -F "pon $2 creditos" "$W/$1/log.txt" | sed -n "${3:-1}p" | sed 's/.*creditos \([0-9]*\)->\([0-9]*\).*/\1 \2/'; }   # «antes despues» de la N-esima vez que se pidio
cred() { grep '^mira' "$W/$1/log.txt" | grep 'creditos=' | sed -n "${2:-1}p" | sed -n 's/.*creditos=\([0-9]*\).*/\1/p'; }   # los creditos de la N-esima «mira» con algo sonando
bit() { echo "$1/rocola_os_bitacora.txt"; }
# (el doble «calidad-prueba» solo va si ROCOLA_OS lo nombra: SoloEnLaLista; la cadena y la salida nuevas van con cualquier lista)
LISTA="ROCOLA_OS=calidad-prueba,cadena_nueva,salida_nueva,medida_nueva"
PIDE="10:pon 01 rota uno.mp3;10.3:pon 02 rota dos.mp3;10.6:pon 03 rota tres.mp3;10.9:pon 04 buena.mp3"

if [[ " $partes " == *" frecuencia "* ]]; then
  sec "frecuencia (punto 5: la cancion con un cuadro de otra frecuencia, pedida en la rocola)"
  d=$(datos frecuencia "05 mezcla" "04 buena")
  abre frecuencia "$d" "7:67" "10:pon 05 mezcla.mp3;14:mira;28:pon 05 mezcla.mp3;30:mira" 45 term $LISTA
  o="$W/frecuencia"; f="$o/frec.txt"; b=$(bit "$d")
  sed 's/^/   /' "$o/log.txt"
  si "frecuencia: sale con 0" test "$(cat $o/salio)" = 0
  si "frecuencia: suena entera la primera vez y la segunda (770 Hz: $(oye "$f" 770) s de 24)" entre "$(oye "$f" 770)" 22.5 24.6
  si "frecuencia: suena por la cadena nueva reconstruida (la bitacora), no por el lector de XP" bash -c "grep -q 'reconstruido a una sola frecuencia' '$b' && ! grep -q 'suena con el lector de XP' '$b'"
  c1=$(cobro frecuencia "05 mezcla.mp3" 1); c2=$(cobro frecuencia "05 mezcla.mp3" 2)
  si "frecuencia: las dos veces se cobro (${c1:-?}; ${c2:-?}): no quedo danada" bash -c "[ -n '$c1' ] && [ -n '$c2' ] && [ \$(echo '$c1' | awk '{print \$1-\$2}') = 1 ] && [ \$(echo '$c2' | awk '{print \$1-\$2}') = 1 ]"
  si "frecuencia: se midio (rocola_medida_nueva.txt la tiene)" bash -c "grep -q '05 mezcla.mp3' '$d/rocola_medida_nueva.txt'"
  si "frecuencia: nada en rocola_incompatibles.txt" bash -c "[ ! -s '$d/rocola_incompatibles.txt' ]"
fi

if [[ " $partes " == *" id3largo "* ]]; then
  sec "id3largo (la cancion con la etiqueta mal medida, pedida dos veces en la rocola)"
  tono "06 etiqueta larga" 880 12
  python3 - "$M/06 etiqueta larga.mp3" <<'EOP' || exit 1
import sys
d = bytearray(open(sys.argv[1], 'rb').read()); n = len(d) + 1000000
assert d[:3] == b'ID3'
d[6:10] = bytes([n >> 21 & 127, n >> 14 & 127, n >> 7 & 127, n & 127])
open(sys.argv[1], 'wb').write(d)
EOP
  d=$(datos id3largo "06 etiqueta larga" "04 buena")
  abre id3largo "$d" "7:67" "10:pon 06 etiqueta larga.mp3;14:mira;28:pon 06 etiqueta larga.mp3;30:mira" 45 term $LISTA
  o="$W/id3largo"; f="$o/frec.txt"
  sed 's/^/   /' "$o/log.txt"
  si "id3largo: sale con 0" test "$(cat $o/salio)" = 0
  si "id3largo: suena entera las dos veces (880 Hz: $(oye "$f" 880) s de 24)" entre "$(oye "$f" 880)" 22.5 24.6
  c1=$(cobro id3largo "06 etiqueta larga.mp3" 1); c2=$(cobro id3largo "06 etiqueta larga.mp3" 2)
  si "id3largo: las dos veces se cobro un credito (${c1:-?}; ${c2:-?}): ni devuelto ni danada" bash -c "[ -n '$c1' ] && [ -n '$c2' ] && [ \$(echo '$c1' | awk '{print \$1-\$2}') = 1 ] && [ \$(echo '$c2' | awk '{print \$1-\$2}') = 1 ] && [ \$(echo '$c1' | awk '{print \$2}') = \$(echo '$c2' | awk '{print \$1}') ]"
  si "id3largo: se midio y no esta en rocola_incompatibles.txt" bash -c "grep -q '06 etiqueta larga.mp3' '$d/rocola_medida_nueva.txt' && [ ! -s '$d/rocola_incompatibles.txt' ]"
fi

if [[ " $partes " == *" unafalla "* ]]; then
  sec "unafalla (control: una que falla al leer y una buena)"
  d=$(datos unafalla "01 rota uno" "04 buena")
  abre unafalla "$d" "7:67" "10:pon 01 rota uno.mp3;10.3:pon 04 buena.mp3;21:mira" 30 term $LISTA   # (la que falla empieza a los ~14 s: antes espera su medida 2,5 s, que tambien falla)
  o="$W/unafalla"; f="$o/frec.txt"; a=$(cobro unafalla "01 rota uno.mp3" | cut -d' ' -f1)
  sed 's/^/   /' "$o/log.txt"
  si "unafalla: sale con 0" test "$(cat $o/salio)" = 0
  si "unafalla: la que falla se oye unos 2 s (440 Hz: $(oye "$f" 440) s) y la buena entera (330: $(oye "$f" 330) s)" bash -c "entre() { python3 -c 'import sys; v=float(sys.argv[1]); sys.exit(0 if float(sys.argv[2]) <= v <= float(sys.argv[3]) else 1)' \"\$@\"; }; entre $(oye "$f" 440) 0.5 2.6 && entre $(oye "$f" 330) 9.0 10.6"
  si "unafalla: el credito de la que fallo se devolvio (de $a: queda la buena cobrada, $(cred unafalla))" test "$(cred unafalla)" = "$((a - 1))"
fi

if [[ " $partes " == *" tresfallas "* ]]; then
  sec "tresfallas (punto 26: tres que fallan al leer y una buena)"
  d=$(datos tresfallas "01 rota uno" "02 rota dos" "03 rota tres" "04 buena")
  abre tresfallas "$d" "7:67,7.4:67" "$PIDE;36:mira" 48 term $LISTA
  o="$W/tresfallas"; f="$o/frec.txt"; b=$(bit "$d"); a=$(cobro tresfallas "01 rota uno.mp3" | cut -d' ' -f1)
  sed 's/^/   /' "$o/log.txt"; grep -F -e '3 canciones seguidas' -e 'tras 3 fallas' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'
  si "tresfallas: sale con 0" test "$(cat $o/salio)" = 0
  si "tresfallas: las tres que fallan se oyen unos 2 s cada una (440: $(oye "$f" 440), 550: $(oye "$f" 550), 660: $(oye "$f" 660) s)" bash -c "for x in $(oye "$f" 440) $(oye "$f" 550) $(oye "$f" 660); do python3 -c 'import sys; sys.exit(0 if 0.5 <= float(sys.argv[1]) <= 2.6 else 1)' \$x || exit 1; done"
  si "tresfallas: despues SUENA LA BUENA, entera (330 Hz: $(oye "$f" 330) s de 10)" entre "$(oye "$f" 330)" 9.0 10.6
  si "tresfallas: los tres creditos devueltos (de $a: queda la buena cobrada, $(cred tresfallas))" test "$(cred tresfallas)" = "$((a - 1))"
  si "tresfallas: la bitacora dice la espera y que siguio" bash -c "grep -q '3 canciones seguidas fallaron al sonar' '$b' && grep -q 'tras 3 fallas seguidas, sigue la siguiente de la cola' '$b'"
fi

if [[ " $partes " == *" apagon "* ]]; then
  sec "apagon (punto 26: se corta la luz durante la espera tras las tres fallas)"
  d=$(datos apagon "01 rota uno" "02 rota dos" "03 rota tres" "04 buena")
  abre apagon1 "$d" "7:67,7.4:67" "$PIDE" 25 kill $LISTA   # (la tercera acaba de fallar a los ~20 s; la buena seguiria a los ~35)
  a=$(cobro apagon1 "01 rota uno.mp3" | cut -d' ' -f1)
  grep -a -E '^(creditos|sonando|cola)=' "$d/rocola_estado.txt" | tr -d '\r' | sed 's/^/   estado: /'
  si "apagon: antes del corte se habian oido las tres que fallan y la buena no (440+550+660: $(oye "$W/apagon1/frec.txt" 440)+$(oye "$W/apagon1/frec.txt" 550)+$(oye "$W/apagon1/frec.txt" 660) s, 330: $(oye "$W/apagon1/frec.txt" 330) s)" \
    bash -c "python3 -c 'import sys; sys.exit(0 if $(oye "$W/apagon1/frec.txt" 660) >= 0.5 and $(oye "$W/apagon1/frec.txt" 330) <= 0.1 else 1)'"
  si "apagon: el estado vivo ya no dice que suena la que fallo" bash -c "! grep -a '^sonando=' '$d/rocola_estado.txt' | grep -q rota"
  abre apagon2 "$d" "" "5:mira;8:mira" 25 term $LISTA   # (la buena empieza a los ~2 s, al reabrir)
  f="$W/apagon2/frec.txt"; sed 's/^/   /' "$W/apagon2/log.txt"
  si "apagon: al volver NO suena otra vez la ultima que fallo (660 Hz: $(oye "$f" 660) s)" bash -c "python3 -c 'import sys; sys.exit(0 if $(oye "$f" 660) <= 0.1 else 1)'"
  si "apagon: al volver suena la buena (330 Hz: $(oye "$f" 330) s)" entre "$(oye "$f" 330)" 5.0 10.6
  si "apagon: ningun credito de mas (de $a antes de pedir: con la buena cobrada, $(cred apagon2))" test "$(cred apagon2)" = "$((a - 1))"
fi

echo
if [ "$mal" -eq 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; exit 0; fi
echo "$mal MAL de $((bien + mal))"; exit 1
