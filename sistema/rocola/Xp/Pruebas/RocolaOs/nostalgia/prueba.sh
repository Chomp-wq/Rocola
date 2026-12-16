#!/bin/bash
# LA PRUEBA DE NOSTALGIA (la 55: el año de cada cancion, F28 «Un dia como hoy», F29 los atajos por decada y F30 el año en la ficha del disco;
# RocolaOs/RocolaOs.NostalgiaAnios.cs, RocolaOs.Nostalgia.cs y RocolaOs.ZzNostalgiaPrueba.cs).
#   BASE=<la base compilada> bash prueba.sh PROGRAMA [escenas...]
#   PROGRAMA y BASE: la carpeta con rocola-xp.dll. W: la carpeta de trabajo (/tmp/nostalgia-prueba; se rehace).
#   DATOS0: los datos de partida (si no se dan, datos.sh los arma con ffmpeg en W/datos0).
# escenas (todas si no se dicen):
#   orden     la orden --prueba-nostalgia (sin pantalla): las etiquetas, la tabla, los discos, los aniversarios, el orden y la ficha
#   tabla     la rocola entera con las tres claves: rocola_anios.txt con los seis MP3 y sus años (TYER y TDRC de verdad, de ffmpeg), y vivo.txt
#   f28       la atraccion el 15-12-2026 (40 años de «Disco Uno», fecha exacta: sale), el 16-12-2026 (nada), el 15-12-2028 (50 de «Otra Banda»,
#             pero solo se sabe el año: no sale), el 1-6-2044 (50 de «Disco Largo»: sale) y el 15-12-2026 con la clave apagada (nada)
#   f29       los tres atajos con lo pedido de la semana: cada uno trae las de su decada, lo pedido primero; apagado no hay atajos
#   f30       la ficha del disco enfocado con y sin la clave
#   apagado   con todo apagado contra la base: sin rocola_anios.txt, sin renglon en vivo.txt, y la pared, el buscador y la atraccion a 1280x1024
#             y 1024x768 no difieren de la base mas que la base de si misma (el cielo de XP se mueve: dos corridas nunca dan los mismos puntos)
set -u
G=$(cd "$(dirname "$0")" && pwd); R=$(cd "$G/.." && pwd)
prog=$(cd "${1:?uso: BASE=... prueba.sh PROGRAMA [escenas]}" && pwd); shift
escenas="${*:-orden tabla f28 f29 f30 apagado}"
export W=${W:-/tmp/nostalgia-prueba}; rm -rf "$W"; mkdir -p "$W"
if [ -z "${DATOS0:-}" ]; then bash "$G/datos.sh" "$W/datos0" > /dev/null || exit 1; DATOS0=$W/datos0; fi
export DATOS0 SALIDA=$W/capturas TZ=${TZ:-America/Mexico_City}
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
corre() { bash "$R/fv4/corre.sh" "$@" > /dev/null; }
TODO='nostalgia_dia_como_hoy=1\nnostalgia_decadas=1\nnostalgia_ficha_anio=1\n'
SEM=$'9|Otra Banda/01 Tema 1.mp3\n5|Otra Banda/03 Tema 3.mp3\n3|Los Ejemplos - Disco Uno/02 Cancion 2.mp3'
vivo() { tr -d '\r' < "$W/$1/run/rocola-vivo.txt" 2>/dev/null | grep '^nostalgia=' | tail -1; }
bita() { tr -d '\r' < "$W/$1/datos/rocola_os_bitacora.txt" 2>/dev/null | grep '\[nostalgia\]'; }
# el renglon de vivo.txt contiene el texto
vivo_dice() { vivo "$1" | grep -qF -- "$2"; }
for e in $escenas; do
  echo "== $e"
  case "$e" in
  orden)
    mkdir -p "$W/orden-datos"
    ( cd "$W" && ROCOLA_OS=1 ROCOLA_DATOS="$W/orden-datos" ROCOLA_PANTALLA=fuera:64x64 timeout 300 dotnet "$prog/rocola-xp.dll" --prueba-nostalgia > "$W/orden.txt" 2>&1 )
    grep -E "^(MAL|MEDIDA)" "$W/orden.txt"
    si "--prueba-nostalgia: $(grep -E '^(TODO BIEN|HAY MAL)' "$W/orden.txt")" grep -q "^TODO BIEN" "$W/orden.txt" ;;
  tabla)
    corre "$prog" tabla 1280x1024 "" "34:tabla-fin" 37 "$TODO"   # (vivo.txt se rehace cada tanto: a los 34 s ya trae lo repasado)
    t=$W/tabla/datos/rocola_anios.txt
    # «nombre año fecha» de cada renglon (el dato: año-1800 << 18 | fecha-1800 << 9 | mes << 5 | dia)
    python3 - "$t" > "$W/tabla.txt" <<'PY'
import sys
for l in open(sys.argv[1], encoding='utf-8'):
    c = l.rstrip('\n').split('\t'); d = int(c[3]); a = (d >> 18) & 511; fa = (d >> 9) & 511; m = (d >> 5) & 15; dd = d & 31
    print('%s %d %s' % (c[0].split('/musica/')[1], a + 1800 if a else 0, '%04d-%02d-%02d' % (fa + 1800, m, dd) if fa else '-'))
PY
    cat "$W/tabla.txt" | sed 's/^/      /'
    si "rocola_anios.txt: los seis MP3" test "$(wc -l < "$t" 2>/dev/null)" = 6
    si "TDRC de ffmpeg (ID3v2.4): «01 Cancion 1» 1986, fecha 1986-12-15" grep -qF "Disco Uno/01 Cancion 1.mp3 1986 1986-12-15" "$W/tabla.txt"
    si "TYER de ffmpeg (ID3v2.3): «01 Tema 1» 1978, sin fecha" grep -qF "Otra Banda/01 Tema 1.mp3 1978 -" "$W/tabla.txt"
    si "TYER 1983: «03 Tema 3»" grep -qF "Otra Banda/03 Tema 3.mp3 1983 -" "$W/tabla.txt"
    si "TYER y TDAT (ID3v2.3): «01 Larga» 1994, fecha 1994-06-01" grep -qF "Disco Largo/01 Larga.mp3 1994 1994-06-01" "$W/tabla.txt"
    si "vivo.txt: $(vivo tabla)" vivo_dice tabla "mirados=6 con_anio=6 con_fecha=3 discos=3 discos_fecha=2"
    si "la bitacora: 70/80/90: 2/3/1" bash -c "$(declare -f bita); bita tabla | grep -qF '70/80/90: 2/3/1'" ;;
  f28)
    # entra la atraccion a los ~40 s (ArmaMensajes): vivo.txt dice lo que entro (cada corrida sale con su ultima captura: al cerrar por las buenas
    # vivo.txt se queda)
    corre "$prog" f28-hoy 1280x1024 "" "47:f28-hoy,52:f28-hoy-b,57:f28-hoy-c,62:f28-hoy-d" 66 "$TODO" ROCOLA_CIELO_FECHA="2026-12-15 21:00" &
    corre "$prog" f28-manana 1280x1024 "" "49:f28-manana" 52 "$TODO" ROCOLA_CIELO_FECHA="2026-12-16 21:00" &
    corre "$prog" f28-solo-anio 1280x1024 "" "49:f28-solo-anio" 52 "$TODO" ROCOLA_CIELO_FECHA="2028-12-15 21:00" &
    wait
    corre "$prog" f28-2044 1280x1024 "" "49:f28-2044" 52 "$TODO" ROCOLA_CIELO_FECHA="2044-06-01 21:00" &
    corre "$prog" f28-apagada 1280x1024 "" "49:f28-apagada" 52 'nostalgia_decadas=1\nnostalgia_ficha_anio=1\n' ROCOLA_CIELO_FECHA="2026-12-15 21:00" &
    wait
    si "15-12-2026: $(vivo f28-hoy)" vivo_dice f28-hoy "dia_como_hoy=Hace 40 años salió «Disco Uno» | de Los Ejemplos"
    si "16-12-2026 (ningun aniversario): nada" vivo_dice f28-manana "dia_como_hoy=nada"
    si "15-12-2028 (50 de «Otra Banda», pero solo hay año): nada" vivo_dice f28-solo-anio "dia_como_hoy=nada"
    si "1-6-2044 (50 de «Disco Largo», fecha de TYER+TDAT): $(vivo f28-2044 | sed 's/.*dia_como_hoy=//')" vivo_dice f28-2044 "dia_como_hoy=Hace 50 años salió «Disco Largo» | de Larga Duracion"
    si "con la clave apagada no se pone (vivo.txt sin dia_como_hoy)" bash -c "$(declare -f vivo); ! vivo f28-apagada | grep -q dia_como_hoy" ;;
  f29)
    # 1280x1024: los atajos en 106, 270 y 432 (x) y 137 (y), sin «Lo mas pedido hoy» (nada sonó)
    i=0; for x in 106 270 432; do d=$((70 + 10 * i)); i=$((i + 1))
      SEMANA="$SEM" corre "$prog" f29-$d 1280x1024 "7:67,8:27+38,9.5:clic:$x:137" "9.2:f29-atajos,11.5:f29-$d" 13 "$TODO" &
    done
    SEMANA="$SEM" corre "$prog" f29-apagado 1280x1024 "7:67,8:27+38,9.5:clic:270:137" "9.2:f29-atajos-apagado,11.5:f29-80-apagado" 13 'nostalgia_dia_como_hoy=1\nnostalgia_ficha_anio=1\n' &
    wait
    si "«Éxitos de los 70»: $(bita f29-70 | grep -o 'Éxitos de los 70.*')" bash -c "$(declare -f bita); bita f29-70 | grep -qF 'Éxitos de los 70: 2 canciones: 01 Tema 1, 02 Tema 2'"
    si "«Éxitos de los 80» (lo pedido primero: Tema 3 5 veces, Cancion 2 3): $(bita f29-80 | grep -o 'Éxitos de los 80.*')" bash -c "$(declare -f bita); bita f29-80 | grep -qF 'Éxitos de los 80: 3 canciones: 03 Tema 3, 02 Cancion 2, 01 Cancion 1'"
    si "«Éxitos de los 90»: $(bita f29-90 | grep -o 'Éxitos de los 90.*')" bash -c "$(declare -f bita); bita f29-90 | grep -qF 'Éxitos de los 90: 1 canción: 01 Larga'"
    si "con la clave apagada no hay atajos (el toque cae en un sitio vacio)" bash -c "$(declare -f bita); ! bita f29-apagado | grep -q 'Éxitos'"
    si "la fila de los atajos cambia con la clave ($(python3 "$R/fv3/mide.py" region "$SALIDA/f29-atajos-apagado.png" "$SALIDA/f29-atajos.png" 0 .1 .45 .16 3))" python3 "$R/fv3/mide.py" region "$SALIDA/f29-atajos-apagado.png" "$SALIDA/f29-atajos.png" 0 .1 .45 .16 3 ;;
  f30)
    for m in apagado encendido; do k=''; [ $m = encendido ] && k='nostalgia_ficha_anio=1\n'
      corre "$prog" f30-$m 1280x1024 "" "10:f30-$m" 12 "$k" & corre "$prog" f30-$m-768 1024x768 "" "10:f30-$m-768" 12 "$k" &   # (a los 10 s: la tabla del año llega a los 5 o 6)
    done; wait
    # la pastilla del disco enfocado (el primero: «Disco Largo», 1994) va bajo su portada, arriba a la izquierda
    for r in "" -768; do
      si "ficha$r: con la clave la pastilla lleva el año ($(python3 "$R/fv3/mide.py" region "$SALIDA/f30-apagado$r.png" "$SALIDA/f30-encendido$r.png" 0 .2 .17 .34 2))" python3 "$R/fv3/mide.py" region "$SALIDA/f30-apagado$r.png" "$SALIDA/f30-encendido$r.png" 0 .2 .17 .34 2
    done ;;
  apagado)
    B=${BASE:?apagado: BASE=<la base compilada>}
    # la atraccion elige al azar el orden de los discos del cubo: para comparar, unos datos con una sola portada (un solo disco en el escaparate)
    rm -rf "$W/datos-uno"; cp -r "$DATOS0" "$W/datos-uno"; rm -f "$W/datos-uno/musica/Otra Banda/cover.jpg" "$W/datos-uno/musica/Larga Duracion - Disco Largo/cover.jpg"
    for med in 1280x1024 1024x768; do
      for q in base base2 nuevo; do pr=$prog; [ $q != nuevo ] && pr=$B
        corre "$pr" ap-$q-$med $med "7:67,8:27+38,9.5:84,9.75:69" "6:ap-$med-$q-pared,11:ap-$med-$q-buscador" 15 '' ROCOLA_CIELO_FECHA="2026-12-15 21:00" &
      done; wait
      for q in base base2 nuevo; do pr=$prog; [ $q != nuevo ] && pr=$B
        DATOS0="$W/datos-uno" corre "$pr" apa-$q-$med $med "" "57:ap-$med-$q-atr1,62:ap-$med-$q-atr2" 66 '' ROCOLA_CIELO_FECHA="2026-12-15 21:00" &
      done; wait
      for f in pared buscador atr1 atr2; do
        si "apagado $med: $f no difiere de la base mas que la base de si misma ($(python3 "$R/fv3/mide.py" ruido "$SALIDA/ap-$med-base-$f.png" "$SALIDA/ap-$med-base2-$f.png" "$SALIDA/ap-$med-nuevo-$f.png"))" python3 "$R/fv3/mide.py" ruido "$SALIDA/ap-$med-base-$f.png" "$SALIDA/ap-$med-base2-$f.png" "$SALIDA/ap-$med-nuevo-$f.png"
      done
      si "apagado $med: no se crea rocola_anios.txt" test ! -e "$W/apa-nuevo-$med/datos/rocola_anios.txt"
      si "apagado $med: vivo.txt sin renglon de nostalgia" bash -c "! grep -q '^nostalgia=' '$W/apa-nuevo-$med/run/rocola-vivo.txt'"
      si "apagado $med: ni una palabra de nostalgia en la bitacora salvo la lista de funciones" bash -c "! grep -q '\[nostalgia\]' '$W/apa-nuevo-$med/datos/rocola_os_bitacora.txt'"
    done ;;
  esac
done
echo "TOTAL: $bien BIEN, $mal MAL"
[ $mal = 0 ]
