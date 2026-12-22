#!/bin/bash
# PESA (la 59, cielo): cuanto pesa el cielo, antes contra nuevo, en las mismas escenas cortas y fijas (clima x hora; extendido y pared).
#   bash pesa.sh PROGRAMA_ANTES PROGRAMA_NUEVO [SALIDA]     (PROGRAMA = carpeta con rocola-xp.dll)
# Por cuadro: Mpx que rellenan los triangulos (llvmpipe no sirve para el tiempo del A4; los Mpx y los dibujos si, y no dependen de la carga), dibujos, cambios de
# destino y ms de procesador del hilo de la pantalla: media y p99. Variables: ESC="..." (escenas), VISTAS="extendido pared", CLAVES_NUEVO='clave=0\r\n' (y
# CLAVES_ANTES), TIEMPOS=N (ademas, N corridas alternadas por programa en 2 nucleos y sin medir el area, para los ms; 0 de fabrica), PAR (corridas a la vez, 2),
# D0 (datos semilla; por defecto los de las fotos), RES (1280x1024).
G=$(cd "$(dirname "$0")" && pwd); export PATH=/root/.dotnet:$PATH
A=$(readlink -f "${1:?antes}"); N=$(readlink -f "${2:?nuevo}"); O=${3:-$(mktemp -d /tmp/pesa-XXXX)}; mkdir -p "$O"
ESC=${ESC:-"dia-poco dia-nublado tarde-poco noche-poco noche-nublado lluvia tormenta superluna sangre"}; VISTAS=${VISTAS:-"extendido pared"}; RES=${RES:-1280x1024}
D0=${D0:-/tmp/claude-0/s/518120779280/scratchpad/fotos-d0}
gcc -O2 -shared -fPIC -o "$O/mide_gl.so" "$G/mide_gl.c" -ldl -lm || exit 1

corre() {   # corre PROGRAMA ETIQUETA ESCENA VISTA AREA CPUS CLAVES
  local B=$1 et=$2 e=$3 v=$4 area=$5 cpus=$6 claves=$7 fe clima tipo=
  case $e in
    dia-poco) fe="2026-12-21 13:00"; clima=poco;;           dia-nublado) fe="2026-12-21 13:00"; clima=nublado;;
    tarde-poco) fe="2026-12-21 17:40"; clima=poco;;         noche-poco) fe="2026-12-21 21:00"; clima=poco;;
    noche-nublado) fe="2026-12-21 21:00"; clima=nublado;;   lluvia) fe="2026-12-21 21:00"; clima=lluvia;;
    tormenta) fe="2026-12-21 21:00"; clima=tormenta;;     superluna) fe="2026-12-24 21:00"; clima=despejado;;
    sangre) fe="2026-12-21 21:00"; clima=despejado; tipo=sangre;;       *) fe=${FE:-"2026-12-21 21:00"}; clima=$e;;
  esac
  local d; d=$(mktemp -d /tmp/pesad-XXXX); mkdir -p $d/datos $d/run; cp -r $D0/. $d/datos/
  printf 'telefono_pedir=1\r\n' > $d/datos/rocola_os.txt; [ -n "$claves" ] && printf "$claves" >> $d/datos/rocola_os.txt
  local pul="" fin foto
  if [ $v = extendido ]; then pul="14:67,14.4:67,14.8:13,16.8:13,17.8:40,18.2:13,19.2:27"; fin=54; foto=48; else fin=30; foto=26; fi
  ( cd $d/datos && env LD_PRELOAD=$O/mide_gl.so MIDE_GL_SALIDA=$O/$et-$e-$v.cuadros MIDE_GL_AREA=$area ROCOLA_PANTALLA=fuera:$RES ROCOLA_OS=1 ROCOLA_DATOS=$d/datos ROCOLA_RUN=$d/run \
    ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7 \
    ROCOLA_CATALOGO_URL=http://127.0.0.1:9/c ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 TZ=America/Mexico_City ROCOLA_CLIMA=$clima ROCOLA_CIUDAD=20.67,-103.35 ROCOLA_CIELO_LUNA=1 ${tipo:+ROCOLA_CIELO_LUNA_TIPO=$tipo} \
    ROCOLA_CIELO_FECHA="$fe" ${pul:+ROCOLA_PULSA=$pul} ROCOLA_CAPTURA="$foto:$O/$et-$e-$v.png" ${cpus:+taskset -c $cpus} timeout -s TERM $fin dotnet $B/rocola-xp.dll > $O/$et-$e-$v.salida 2>&1 )
  rm -rf $d
  echo "  $et $e $v: $(wc -l < $O/$et-$e-$v.cuadros 2>/dev/null) cuadros"
}
PAR=${PAR:-2}
espera() { while [ $(jobs -rp | wc -l) -ge $PAR ]; do wait -n; done; }
for e in $ESC; do for v in $VISTAS; do
  espera; corre $A antes $e $v 1 "" "${CLAVES_ANTES:-}" &
  espera; corre $N nuevo $e $v 1 "" "${CLAVES_NUEVO:-}" &
done; done; wait
for k in $(seq 1 ${TIEMPOS:-0}); do for e in $ESC; do for v in $VISTAS; do   # alternados y de uno en uno
  corre $A t$k-antes $e $v 0 0,1 "${CLAVES_ANTES:-}"; corre $N t$k-nuevo $e $v 0 0,1 "${CLAVES_NUEVO:-}"
done; done; done
python3 "$G/tabla_pesa.py" "$O" "$ESC" "$VISTAS"
echo "en $O"
