#!/bin/bash
# LAS IDEAS NUEVAS DEL TELEFONO NO CAMBIAN LO QUE SE VE NI LO QUE SE OYE (la 55, encargo TB): la rocola de ANTES (la base, programa de referencia) y la de AHORA con las mismas teclas, a 1024x768 y a
# 1280x1024, y las capturas deben salir IGUALES byte a byte (reposo, pedir una cancion, el buscador, Ctrl+F3 -> Teléfono con un telefono enlazado y mirando la pantalla).
#   bash igual.sh BASE AHORA        (carpetas con rocola-xp.dll)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
base="${1:?uso: igual.sh BASE AHORA}"; ahora="${2:?}"
W=${W:-/root/rocola-trabajo/v55/TB-igual}; D0=${D0:-/root/rocola-trabajo/obra49-AR/w/datos0}
export ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7
rm -rf "$W"; mkdir -p "$W/alsa"
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
bien=0; mal=0
corre() {   # corre PROG NOMBRE RESOLUCION "PULSA" "CAPTURAS" SEGUNDOS
  local prog="$1" n="$2" res="$3" pulsa="$4" cap="$5" seg="$6"
  local d="$W/datos-$n" o="$W/$n"; rm -rf "$d" "$o"; mkdir -p "$d" "$o/run"; cp -r "$D0"/. "$d"/
  cat > "$o/alsa.conf" <<EOC
pcm_type.reloj { lib "$W/alsa/libasound_module_pcm_reloj.so" }
pcm.reloj { type reloj  file "$o/sonado.raw"  registro "$o/registro.txt" }
EOC
  ( cd "$d" && exec env -u ROCOLA_OS -u ROCOLA_PANTALLA ROCOLA_PANTALLA=fuera:$res ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_RED_PRUEBA=0 ROCOLA_CIELO_FECHA="2026-12-08 14:00" ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=18761 ROCOLA_TELEFONO_IP=127.0.0.1 \
      ROCOLA_TELEFONO_PROV_ARCHIVO="$o/prov.txt" ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA="$cap" ROCOLA_CAPTURA_SALE=1 dotnet "$prog/rocola-xp.dll" > "$o/salida.txt" 2>&1 ) >/dev/null 2>&1 &
  local p=$!
  ( sleep "$seg"; kill -TERM $p 2>/dev/null; sleep 20; kill -KILL $p 2>/dev/null ) >/dev/null 2>&1 & local v=$!
  wait $p 2>/dev/null; kill $v 2>/dev/null
}
iguales() { cmp -s "$1" "$2"; }
for res in 1024x768 1280x1024; do
  # a) reposo y una cancion pedida; el buscador; y la ventana de Ctrl+F3 en la seccion Telefono (con y sin un telefono mirando la pantalla)
  P="3:67,3.4:67,4:13,5.5:13,12:27+38,15:27,18:17+114,20:toca:UnicaSeccion:telefono"
  for q in base ahora; do
    prog=$base; [ $q = ahora ] && prog=$ahora
    mkdir -p "$W/$q-$res"; o="$W/$q-$res"
    corre "$prog" "$q-$res" "$res" "$P" "9:$o/a.png,14:$o/b.png,17:$o/c.png,23:$o/d.png" 40
  done
  for x in a b c d; do
    if [ -f "$W/base-$res/$x.png" ] && iguales "$W/base-$res/$x.png" "$W/ahora-$res/$x.png"; then echo "BIEN  $res: la captura $x es IGUAL byte a byte ($(stat -c %s "$W/base-$res/$x.png") bytes)"; bien=$((bien + 1))
    else echo "MAL   $res: la captura $x NO es igual (o falta)"; mal=$((mal + 1)); fi
  done
done
echo "$bien bien y $mal mal"
[ "$mal" = 0 ]
