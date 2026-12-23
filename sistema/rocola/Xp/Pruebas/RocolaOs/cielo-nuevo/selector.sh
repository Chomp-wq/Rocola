#!/bin/bash
# «ESTILO DEL CIELO» con la rocola entera abierta: ida y vuelta por Ctrl+F3 y desde el celular, sin reabrir.
#   B=carpeta_del_programa DATOS0=carpeta_de_datos [PUERTO=18795] [W=trabajo] bash selector.sh   (fotos y bitacora en W)
G=$(cd "$(dirname "$0")" && pwd); B=$(readlink -f "${B:?falta B}"); W=${W:-/tmp/cn-selector}; PUERTO=${PUERTO:-18795}; export PATH=/root/.dotnet:$PATH
rm -rf $W; mkdir -p $W/run; cp -r "${DATOS0:?}" $W/datos; printf 'telefono_seguro=0\r\nnecesitas_ayuda=0\r\ncielo_nuevo_nivel=2\r\n' > $W/datos/rocola_os.txt
t0=$(date +%s.%N)
P="12.5:17+114,14:toca:UnicaSeccion:cielo,15.5:toca:UnicaPestana5,20:toca:Unica:Estilo del cielo:0,25:toca:UnicaListo,32:17+114,34:toca:UnicaSeccion:cielo,36:toca:UnicaPestana5,40:toca:Unica:Estilo del cielo:1,44:toca:UnicaListo"
C="6:$W/0-nuevo.png,18:$W/1-fila-nuevo.png,23:$W/2-fila-anterior.png,29:$W/3-pared-anterior.png,42:$W/4-fila-nuevo-otra.png,57:$W/5-pared-nuevo-otra.png,67:$W/6-telefono-anterior.png,86:$W/7-telefono-nuevo.png"
( cd $W/datos && exec env ROCOLA_PANTALLA=fuera:1280x1024 ROCOLA_OS=1 ROCOLA_DATOS=$W/datos ROCOLA_RUN=$W/run ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 ROCOLA_CLIMA=pocas ROCOLA_CLIMA_YA=1 ROCOLA_CLIMA_API=http://127.0.0.1:7 \
    ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/c ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 TZ=America/Mexico_City ROCOLA_CIELO_FECHA="2026-12-24 13:00" \
    ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PUERTO ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff ROCOLA_TELEFONO_PROV_ARCHIVO=$W/prov.txt \
    ROCOLA_PULSA="7:17+114,7.5:toca:UnicaSeccion:telefono,11:toca:UnicaListo,$P" ROCOLA_CAPTURA="$C" ROCOLA_CAPTURA_SALE=1 timeout -s TERM 130 dotnet $B/rocola-xp.dll > $W/salida.txt 2>&1 ) & R=$!
for i in $(seq 1 200); do [ -s $W/prov.txt ] && break; sleep 0.2; done
python3 -I $G/selector.py http://127.0.0.1:$PUERTO "$(cat $W/prov.txt)" $W/datos $t0 60:0 73:1 | tee $W/telefono.txt; wait $R
grep -a "\[cielo\]" $W/datos/rocola_os_bitacora.txt | grep -a "estilo\|no puede\|Cielo nuevo" | cut -c1-200
grep -a -E "el nuevo no puede|Cielo nuevo, |Unhandled|cielo nuevo: (sus cuentas|pintar|abrir)" $W/datos/rocola_os_bitacora.txt $W/salida.txt | head -3
ls $W/*.png | wc -l
