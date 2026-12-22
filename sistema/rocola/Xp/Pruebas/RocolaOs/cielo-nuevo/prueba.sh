#!/bin/bash
# EL CIELO NUEVO (la 59) con la rocola entera, fuera de pantalla. Tres arranques en la pared:
#   1) cielo_nuevo=0: no abre nada suyo ni se mide.  2) de fabrica (en pruebas: nivel alto): pinta, sin fallos en la bitacora.
#   3) ROCOLA_CN_MIDE=ya: se mide sola; con tiempos inventados (ROCOLA_CN_INVENTA) se ve la regla entera: 60, entre 30 y 60 y menos de 30.
# El selector: selector.sh
# Uso: B=carpeta_del_programa [DATOS0=carpeta_de_datos] [W=carpeta_de_trabajo] prueba.sh
B=$(readlink -f "${B:?falta B=carpeta del programa}"); DATOS0=${DATOS0:-}; W=${W:-$(mktemp -d /tmp/cn-XXXX)}; mkdir -p $W
export PATH=/root/.dotnet:$PATH; buenas=0; malas=0
ve() { if eval "$1"; then buenas=$((buenas+1)); echo "  bien  $2"; else malas=$((malas+1)); echo "  MAL   $2"; fi; }
corre() {   # nombre, segundos, claves; lo demas va al entorno
  local d=$W/$1; rm -rf $d; mkdir -p $d/datos $d/run; [ -n "$DATOS0" ] && cp -r $DATOS0/. $d/datos/
  printf "telefono_pedir=1\r\n$3" > $d/datos/rocola_os.txt
  ( cd $d/datos && ROCOLA_PANTALLA=fuera:1280x1024 ROCOLA_OS=1 ROCOLA_DATOS=$d/datos ROCOLA_RUN=$d/run ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 ROCOLA_CLIMA=pocas ROCOLA_CLIMA_YA=1 \
    ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/c ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
    TZ=America/Mexico_City ROCOLA_CIELO_FECHA="2026-12-24 21:00" ROCOLA_CAPTURA="$(($2-4)):$W/$1.png" ROCOLA_CAPTURA_SALE=1 timeout -s TERM $(($2+30)) dotnet $B/rocola-xp.dll > $d/salida.txt 2>&1 )
  BIT=$d/datos/rocola_os_bitacora.txt; TXT=$d/datos/rocola_os.txt; SAL=$d/salida.txt
}
FALLOS='el nuevo no puede|Cielo nuevo, |Unhandled|cielo nuevo: (sus cuentas|pintar|abrir)'
corre apagado 24 'cielo_nuevo=0\r\n'
ve "[ -f $W/apagado.png ]" "con cielo_nuevo=0 arranca y hay foto"
ve "! grep -q 'cielo_nuevo_medido=v' $TXT && ! grep -qE '$FALLOS' $BIT $SAL" "apagado: no se mide ni se queja"
corre fabrica 34 ''
ve "[ -f $W/fabrica.png ]" "de fabrica arranca y hay foto"
ve "! grep -qE '$FALLOS' $BIT $SAL" "de fabrica: ni un fallo del cielo nuevo"
ve "python3 -I -c 'from PIL import Image,ImageChops,ImageStat as s;import sys;a,b=[Image.open(x).convert(\"RGB\") for x in sys.argv[1:]];sys.exit(0 if sum(s.Stat(ImageChops.difference(a,b)).mean)/3>4 else 1)' $W/apagado.png $W/fabrica.png" "la foto con el cielo nuevo no es la de antes"
export ROCOLA_CN_MIDE=ya ROCOLA_CN_MIDE_SEG=1
dato() { grep -a '^cielo_nuevo_medido' $TXT | tr -d '\r'; }
corre medida 45 ''   # tiempos de verdad de esta maquina (lentisima sin tarjeta)
ve "grep -qE 'medida \(pared\), ligero: tarjeta .* procesador' $BIT" "se mide sola: dice los ms de tarjeta y de procesador"
ve "! grep -qE '$FALLOS' $BIT $SAL" "midiendose: ni un fallo"
ROCOLA_CN_INVENTA=8,12,14 corre rapido 45 ''
ve "dato | grep -q '=v2 1280x1024 2 '" "todo cabe en 60: queda alto ($(dato))"
ve "grep -q 'estilo Nuevo, nivel alto' $BIT" "y la bitacora dice estilo y nivel"
ROCOLA_CN_INVENTA=9,20,25 corre justo 40 ''
ve "dato | grep -q '=v2 1280x1024 0 '" "solo el ligero cabe en 60: queda ligero ($(dato))"
ROCOLA_CN_INVENTA=22,28,31 corre medio 40 ''
ve "dato | grep -q '=v2 1280x1024 0 ' && ! grep -q 'no puede con el nuevo' $BIT" "entre 30 y 60: ligero, el estilo nuevo sigue ($(dato))"
ROCOLA_CN_INVENTA=45,60,80 ROCOLA_CN_MIDE_CADA=5 corre lento 60 ''
ve "dato | grep -q '=v2 1280x1024 -1 '" "ni el ligero llega a 30, dos veces: el anterior ($(dato))"
ve "grep -q 'tu equipo no puede con el nuevo' $BIT && grep -q 'estilo Anterior (tu equipo no puede con el nuevo)' $BIT" "y lo dice la bitacora"
ve "! grep -q '^cielo_nuevo=0' $TXT" "lo escogido en el selector no se toca"
ve "! grep -qE '$FALLOS' $BIT $SAL" "ni un fallo"
grep -a -E 'medida \(|\[cielo\] (estilo|ni |la guardia)' $W/lento/datos/rocola_os_bitacora.txt | cut -c22-260
echo "cielo-nuevo: $buenas bien, $malas mal (fotos en $W)"; [ $malas -eq 0 ]
