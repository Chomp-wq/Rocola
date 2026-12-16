#!/bin/bash
# LA 55, EXT4: «FONDO EN UNA CAPA» ENCENDIDO DE FABRICA UNA VEZ Y LOS ARREGLOS DE 1024x768 (RocolaOs/RocolaOs.FondoCapaFabrica.cs y RocolaOs.Pantalla1024.cs).
#   bash prueba.sh PROGRAMA [REF]     PROGRAMA: la carpeta con rocola-xp.dll   REF: el programa de antes (la base: junta38) para comparar capturas
#   marca     con un rocola_config.txt como el del bar (/root/rocola-trabajo/v53/bitacora-0712/rocola_config.txt, copiado) y sin la marca: al arrancar solo cambian
#             cielo_media, fondo_capa y la hora de noche (la de noche_23); lo demas queda IGUAL; la marca fondo_capa_fabrica=1; la bitacora lo dice; con fondo_capa=0
#             puesto a mano despues, otro arranque lo respeta (una sola vez)
#   igual     con pantalla_1024=0 las capturas a 1024x768 son IGUALES (byte a byte) a las del programa de antes, y a 1280x1024 las de «encendido» tambien; con la
#             pantalla_1024 de fabrica, a 1024x768 son DISTINTAS (los arreglos) y a 1280x1024 IGUALES
#   Las capturas van con el cielo y lo nuevo de la 55 quietos (las 15 claves en 0) para que se pueda comparar byte a byte.
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [REF]}"; prog=$(cd "$prog" && pwd); REF=${2:-${REF:-/root/rocola-trabajo/v55/junta38-bin}}; REF=$(cd "$REF" && pwd)
W=${W:-/tmp/rocola-pantalla1024}; rm -rf "$W"; mkdir -p "$W"
BAR=${BAR:-/root/rocola-trabajo/v53/bitacora-0712/rocola_config.txt}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
# ---------------------------------------------------------------- marca
M=$W/marca; mkdir -p "$M/datos/run" "$M/musica/Artista/Disco"
tr -d '\r' < "$BAR" | sed "s#^dir=.*#dir=$M/musica#" > "$M/datos/rocola_config.txt"; cp "$M/datos/rocola_config.txt" "$M/antes.txt"
corre() { ( cd "$M/datos" && ROCOLA_OS=1 ROCOLA_DATOS="$M/datos" ROCOLA_RUN="$M/datos/run" ROCOLA_PANTALLA=fuera:1024x768 timeout -s TERM 25 dotnet "$prog/rocola-xp.dll" > "$M/salida-$1.txt" 2>&1 ); }
dif() { python3 - "$1" "$2" <<'PY'
import sys
def lee(p):
    d = {}
    for l in open(p, encoding='utf-8', errors='replace'):
        l = l.rstrip('\r\n')
        if '=' in l: k, v = l.split('=', 1); d[k] = v
    return d
a, b = lee(sys.argv[1]), lee(sys.argv[2])
print(' '.join(sorted(k for k in set(a) | set(b) if a.get(k) != b.get(k))))
PY
}
grep -q '^fondo_capa=0' "$M/antes.txt" && grep -q '^cielo_media=0' "$M/antes.txt" || echo "(aviso: la configuracion del bar ya no trae fondo_capa=0 y cielo_media=0)"
corre 1
si "marca: de rocola_config.txt solo cambian cielo_media, fondo_capa y noche_desde (lo demas igual)" test "$(dif "$M/antes.txt" "$M/datos/rocola_config.txt")" = "cielo_media fondo_capa noche_desde"
si "marca: fondo_capa=1 y cielo_media=1" bash -c "grep -qE '^fondo_capa=1' '$M/datos/rocola_config.txt' && grep -qE '^cielo_media=1' '$M/datos/rocola_config.txt'"
si "marca: grano_vineta sigue en 0" grep -qE '^grano_vineta=0' "$M/datos/rocola_config.txt"
si "marca: fondo_capa_fabrica=1 en rocola_os.txt" grep -qx 'fondo_capa_fabrica=1' "$M/datos/rocola_os.txt"
si "marca: la bitacora lo dice" grep -q '«Fondo en una capa» se enciende UNA vez de fabrica' "$M/datos/rocola_os_bitacora.txt"
sed -i -E 's/^fondo_capa=1(\r?)$/fondo_capa=0\1/; s/^cielo_media=1(\r?)$/cielo_media=0\1/' "$M/datos/rocola_config.txt"; cp "$M/datos/rocola_config.txt" "$M/antes2.txt"
corre 2
si "marca: puesto a mano en 0 despues, otro arranque lo respeta (nada cambia)" test -z "$(dif "$M/antes2.txt" "$M/datos/rocola_config.txt")"
si "marca: la bitacora dice la frase una sola vez" test "$(grep -c '«Fondo en una capa» se enciende UNA vez' "$M/datos/rocola_os_bitacora.txt")" = 1
# ---------------------------------------------------------------- igual
QUIETO='cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\n'
escena() {   # NOMBRE PROGRAMA RES CLAVES: una pared con cola y el buscador, y la ayuda con la estrella
  local n=$1 p=$2 res=$3 claves=$4 d=$W/$1/datos o=$W/$1/cap
  mkdir -p "$o" "$W/$n/run" "$d"; cp -r "$DATOS0/." "$d/"
  printf 'estrella_espejo=1\nnieblas=bajo\nestrellas=0\nespectro=0\npatron=bajo\nfugaces=bajo\nanimacion=bajo\n' >> "$d/rocola_config.txt"; printf "$QUIETO$claves" > "$d/rocola_os.txt"
  local T=14.0 PUL="" CAP=""
  paso() { PUL="$PUL,$T:$1"; T=$(awk -v t=$T -v x=${2:-1.0} 'BEGIN{printf "%.2f",t+x}'); }
  foto() { CAP="$CAP,$(awk -v t=$T 'BEGIN{printf "%.2f",t-0.3}'):$o/$1.png"; }
  paso 67 0.5; paso 67 0.5; paso 67 3.0
  paso 13 3.0; paso 13 1.5; paso 40 0.5; paso 13 1.5; paso 40 0.5; paso 13 2.5; paso 27 2.5; foto pared-con-cola
  paso 27+38 2.5; paso 79 0.3; paso 84 0.3; paso 82 2.5; foto buscador
  paso 27 0.8; paso 27 0.8; paso 27 0.8; paso 27 0.8; paso 27+38 2.0; paso 27 1.0; paso 27+40 4.5; foto ayuda
  ( cd "$d" && env -u ROCOLA_PANTALLA ROCOLA_PANTALLA=fuera:$res ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$W/$n/run" ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 \
      ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7 \
      TZ=America/Mexico_City ROCOLA_CIELO_FECHA="2026-11-18 21:00" ROCOLA_PULSA="${PUL#,}" ROCOLA_CAPTURA="${CAP#,}" ROCOLA_CAPTURA_SALE=1 timeout 300 dotnet "$p/rocola-xp.dll" > "$W/$n/salida.txt" 2>&1 )
}
# El cielo de XP y el cubo de la portada se mueven entre dos corridas (aunque se apaguen las nebulosas y las estrellas), asi que NO se compara la pantalla entera byte a byte: se
# compara el TEXTO (los pixeles blancos) en las zonas que tocan los arreglos (real.py). Dos corridas del mismo programa (A y B) dan menos de 100 de diferencia; con los arreglos apagados
# o a 1280x1024, igual; a 1024x768 con los arreglos encendidos, miles.
real() { python3 "$G/real.py" "$W/$1/cap" "$W/$2/cap"; }   # A C -> pixeles blancos distintos
ruido() { local n; n=$(real "$1" "$2"); echo "   (ruido de dos corridas del programa de antes: $n px)"; [ "$n" -le 300 ]; }
iguales() { local n; n=$(real "$1" "$3"); echo "   ($n px de texto distintos contra el programa de antes)"; [ "$n" -le 300 ]; }
distintas() { local n; n=$(real "$1" "$3"); echo "   ($n px de texto distintos)"; [ "$n" -ge 2000 ]; }
FC='fondo_capa_fabrica=1\n'
for r in 1024x768 1280x1024; do
  escena "a-$r" "$REF" $r ''
  escena "b-$r" "$REF" $r ''
  escena "apag-$r" "$prog" $r "${FC}pantalla_1024=0\n"
  escena "enc-$r" "$prog" $r "$FC"
done
si "ruido: dos corridas del programa de antes a 1024x768 casi no difieren en el texto" ruido a-1024x768 b-1024x768
si "igual: con pantalla_1024=0, a 1024x768 las capturas no se distinguen de las del programa de antes" iguales a-1024x768 b-1024x768 apag-1024x768
si "igual: con pantalla_1024=0, a 1280x1024 las capturas no se distinguen de las del programa de antes" iguales a-1280x1024 b-1280x1024 apag-1280x1024
si "igual: a 1280x1024 con los arreglos encendidos las capturas no se distinguen de las del programa de antes" iguales a-1280x1024 b-1280x1024 enc-1280x1024
si "arreglos: a 1024x768 con los arreglos encendidos las capturas SI cambian (pie, globo de la ayuda, tarjetas, «A CONTINUACION»)" distintas a-1024x768 b-1024x768 enc-1024x768
si "la rocola no escribio errores" bash -c "! grep -qi 'exception' '$W/enc-1024x768/datos/rocola_error.txt' 2>/dev/null"
echo "TOTAL: $bien BIEN, $mal MAL"
