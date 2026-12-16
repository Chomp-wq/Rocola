#!/bin/bash
# LA PRUEBA DE LA PANTALLA DE LA 55 (F31 acaba_de_sonar, F32 ya_en_cola, F33 portada_paquete): la rocola entera fuera de pantalla (corre.sh). Cada cosa
# APAGADA de fabrica: con todas apagadas, igual que la base.
#   DATOS0=... bash prueba.sh PROGRAMA [escenas...]     PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA
#   REF: la base compilada (la carpeta con su rocola-xp.dll, del commit 98c2e7f9); W: la carpeta de trabajo; CAP: donde se copian las capturas
#   CATALOGO: el catalogo de la pared y su paquete ya bajados (ver corre.sh; sin el, la escena f33 no corre y lo dice)
# escenas: apagado (todo apagado = la base: creditos, cola y capturas), f31, f32, f32tarde, f33
# Los botones (rocola_teclas.txt de DATOS0): 67 moneda (4 creditos), 13 VERDE (poner), 27 regresar, 37/38/39/40 flechas; 27+38 abre el buscador.
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-apagado f31 f32 f32tarde f33}"
REF=${REF:-/home/claude/base/sistema/rocola/Xp/bin/Release/net10.0}
export W=${W:-/tmp/p55-prueba} DATOS0=${DATOS0:?DATOS0: la carpeta de partida (musica/ con los tonos y rocola_teclas.txt)}
CAP=${CAP:-$W/capturas-dueno}; mkdir -p "$W" "$CAP"; export SALIDA=$W/cap
export SALE=0   # (las capturas no cierran la rocola: los estados van despues)
CAT33=${CATALOGO:-}; unset CATALOGO MUSICA SIGUE ACABA   # (corre.sh las lee del entorno: solo la escena f33 lleva el catalogo)
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
val() { tr -d '\r' < "$1" 2>/dev/null | sed -n "s/^$2=//p" | head -1; }
mide() { python3 "$G/../fv1/mide.py" "$@"; }
bit() { cat "$W/$1/datos/rocola_os_bitacora.txt" 2>/dev/null; }
corre() { bash "$G/corre.sh" "$@" > /dev/null; }
# La pedida doble (F32): moneda (4 creditos); VERDE abre «Larga Duracion» y la pide (suena ya); regresa, a la derecha «Los Ejemplos»: pide Cancion 1
# (lugar 1), abajo y Cancion 2 (lugar 2), arriba y Cancion 1 OTRA VEZ a los 13 s (la que ya espera: XP la cobra y la pone; F32 la frena)
DOBLE="7:67,8:13,9:13,9.5:27,10:39,10.5:13,11:13,11.5:40,12:13,12.5:38,13:13"
# FAB2: las 15 claves nuevas ENCENDIDAS de fabrica; lo que compara con la base o con «apagado» las pone en 0 (y la escena «on» pone la suya en 1 despues)
Z15='acaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\n'
ACABA0=$'4|Otra Banda/02 Tema 2.mp3\n12|Otra Banda/01 Tema 1.mp3\n95|Los Ejemplos - Disco Uno/02 Cancion 2.mp3'

for e in $escenas; do
  echo "== $e"
  case "$e" in
  apagado)
    # la pedida doble, un VERDE de mas a los 14,5 s y el buscador a los 20 s, con el archivo de F31 puesto: con todo apagado, lo mismo que la base
    for med in 1280x1024 1024x768; do
      for q in base base2 nuevo; do
        n="apagado-$med-$q"; pr=$prog; cl="$Z15"; [ $q != nuevo ] && { pr=$REF; cl=''; }   # (FAB2: este programa con las 15 en 0; la base no las conoce)
        ACABA="$ACABA0" corre "$pr" "$n" $med "$DOBLE,14.5:13,20:27+38" "13.6:$n-a,21.5:$n-b" 25 "$cl" ROCOLA_ESTADO_EN="13.8:$W/$n-e1.txt,19:$W/$n-e2.txt"
      done
      for k in e1 e2; do for v in creditos cola; do
        si "apagado $med: $v en $k igual a la base ($(val $W/apagado-$med-nuevo-$k.txt $v))" test "$(val $W/apagado-$med-nuevo-$k.txt $v)" = "$(val $W/apagado-$med-base-$k.txt $v)"
      done; done
      for f in a b; do si "apagado $med: la captura $f no difiere de la base mas que la base de si misma ($(mide ruido $SALIDA/apagado-$med-base-$f.png $SALIDA/apagado-$med-base2-$f.png $SALIDA/apagado-$med-nuevo-$f.png))" \
        mide ruido $SALIDA/apagado-$med-base-$f.png $SALIDA/apagado-$med-base2-$f.png $SALIDA/apagado-$med-nuevo-$f.png; done
      si "apagado $med: nada de la 55 en la bitacora" bash -c "! grep -q '\[pantalla_55\]' $W/apagado-$med-nuevo/datos/rocola_os_bitacora.txt"
      si "apagado $med: no se crea ni se toca rocola_acaba_de_sonar.txt" bash -c "[ \"\$(wc -l < $W/apagado-$med-nuevo/datos/rocola_acaba_de_sonar.txt)\" = 4 ]"
    done ;;
  f31)
    for med in 1280x1024 1024x768; do
      for modo in on off; do
        n="f31-$med-$modo"; cl="$Z15"; [ $modo = on ] && cl="${Z15}acaba_de_sonar=1\n"
        # el buscador a los 8 s: el atajo arriba (9,2 s); arriba, arriba y VERDE lo abre (11,5 s: la lista); se cierra y se pide «Larga Duracion»
        # (20 s, a los 14 s) y suena entera: a los 36 s debe estar la primera del archivo
        ACABA="$ACABA0" corre "$prog" "$n" $med "7:67,8:27+38,9.5:38,10:38,10.5:13,12:27+38,13:13,14:13" "9.2:$n-buscador,11.5:$n-lista" 38 "$cl" ROCOLA_ESTADO_EN="36:$W/$n-e.txt"
      done
      si "f31 $med: encendido, el buscador lleva el atajo «Lo que acaba de sonar» (arriba a la izquierda)" mide region $SALIDA/f31-$med-on-buscador.png $SALIDA/f31-$med-off-buscador.png 0 0.10 0.2 0.15 6
      si "f31 $med: encendido, el atajo abre la lista (arriba a la derecha)" mide region $SALIDA/f31-$med-on-lista.png $SALIDA/f31-$med-off-lista.png 0 0 1 0.3 4
      si "f31 $med: encendido, la que sono entera queda primera en el archivo" bash -c "sed -n 2p $W/f31-$med-on/datos/rocola_acaba_de_sonar.txt | grep -q 'Larga'"
      si "f31 $med: apagado, el archivo no cambia" bash -c "! grep -q 'Larga' $W/f31-$med-off/datos/rocola_acaba_de_sonar.txt"
      si "f31 $med: apagado y encendido, se pidio una y se cobro una (creditos $(val $W/f31-$med-on-e.txt creditos) y $(val $W/f31-$med-off-e.txt creditos))" bash -c "[ \"$(val $W/f31-$med-on-e.txt creditos)\" = 3 ] && [ \"$(val $W/f31-$med-off-e.txt creditos)\" = 3 ]"
      cp $SALIDA/f31-$med-on-lista.png "$CAP/F31-$med-encendido-lista.png"
      cp $SALIDA/f31-$med-on-buscador.png "$CAP/F31-$med-encendido.png"; cp $SALIDA/f31-$med-off-buscador.png "$CAP/F31-$med-apagado.png"
    done ;;
  f32)
    # encendida: la pedida doble NO se cobra (sale el aviso); el segundo VERDE a los 14,5 s (en 3 s) SI, una vez; un VERDE mas a los 18 s ya no hay creditos
    for med in 1280x1024 1024x768; do
      for modo in on off; do
        n="f32-$med-$modo"; cl="$Z15"; [ $modo = on ] && cl="${Z15}ya_en_cola=1\n"
        corre "$prog" "$n" $med "$DOBLE,14.5:13,18:13" "13.6:$n-aviso" 21 "$cl" ROCOLA_ESTADO_EN="13.8:$W/$n-e1.txt,16:$W/$n-e2.txt,20:$W/$n-e3.txt"
      done
      on=$W/f32-$med-on; off=$W/f32-$med-off
      si "f32 $med: apagada, la doble se cobra al primer VERDE como en XP (creditos $(val $off-e1.txt creditos), cola $(val $off-e1.txt cola | cut -c1-1))" bash -c "[ \"$(val $off-e1.txt creditos)\" = 0 ] && [ \"$(val $off-e1.txt cola | cut -c1-1)\" = 3 ]"
      si "f32 $med: encendida, la doble NO se cobra sin el segundo VERDE (creditos $(val $on-e1.txt creditos), cola $(val $on-e1.txt cola | cut -c1-1))" bash -c "[ \"$(val $on-e1.txt creditos)\" = 1 ] && [ \"$(val $on-e1.txt cola | cut -c1-1)\" = 2 ]"
      si "f32 $med: encendida, el segundo VERDE la pide y la cobra UNA vez (creditos $(val $on-e2.txt creditos), cola $(val $on-e2.txt cola))" bash -c "[ \"$(val $on-e2.txt creditos)\" = 0 ] && [ \"$(val $on-e2.txt cola | cut -c1-1)\" = 3 ]"
      si "f32 $med: encendida, sin creditos un VERDE mas no pone nada" bash -c "[ \"$(val $on-e3.txt creditos)\" = 0 ] && [ \"$(val $on-e3.txt cola | cut -c1-1)\" = 3 ]"
      si "f32 $med: la bitacora dice frenada y luego pedida otra vez" bash -c "grep -q 'ya esta en la cola (lugar 1): no se cobra' $on/datos/rocola_os_bitacora.txt && grep -q 'la pidieron otra vez: entra y se cobra' $on/datos/rocola_os_bitacora.txt"
      si "f32 $med: el aviso encendido es DISTINTO del de XP" mide region $SALIDA/f32-$med-on-aviso.png $SALIDA/f32-$med-off-aviso.png 0.45 0 1 0.3 2
      cp $SALIDA/f32-$med-on-aviso.png "$CAP/F32-$med-encendido.png"; cp $SALIDA/f32-$med-off-aviso.png "$CAP/F32-$med-apagado.png"
    done ;;
  f32tarde)
    # el segundo VERDE pasados los 3 s NO cuenta (se frena otra vez, sin cobrar); un tercero ya dentro de los 3 s la pide y la cobra una vez
    n=f32tarde
    corre "$prog" $n 1280x1024 "$DOBLE,17:13,18:13" "" 21 "${Z15}ya_en_cola=1\n" ROCOLA_ESTADO_EN="17.5:$W/$n-e1.txt,20:$W/$n-e2.txt"
    si "f32tarde: VERDE a los 4 s de la doble: frenada otra vez, sin cobrar (creditos $(val $W/$n-e1.txt creditos))" bash -c "[ \"$(val $W/$n-e1.txt creditos)\" = 1 ] && [ \"$(val $W/$n-e1.txt cola | cut -c1-1)\" = 2 ]"
    si "f32tarde: y el siguiente VERDE (en 3 s) la cobra una sola vez (creditos $(val $W/$n-e2.txt creditos))" bash -c "[ \"$(val $W/$n-e2.txt creditos)\" = 0 ] && [ \"$(val $W/$n-e2.txt cola | cut -c1-1)\" = 3 ]"
    si "f32tarde: dos frenadas y una pedida en la bitacora" bash -c "[ \"\$(grep -c 'no se cobra' $W/$n/datos/rocola_os_bitacora.txt)\" = 2 ] && [ \"\$(grep -c 'entra y se cobra' $W/$n/datos/rocola_os_bitacora.txt)\" = 1 ]"
    ;;
  f33)
    if [ -z "$CAT33" ]; then echo "(sin CATALOGO: la escena f33 necesita el catalogo y el paquete de portadas bajados; no corre)"; continue; fi
    # 40 discos SIN portada con nombres del catalogo (biblioteca33.py); a los 38 s se abre el buscador y se escribe «ahab» (un disco tuyo que
    # el paquete si tiene): encendida, sus tarjetas llevan la portada; apagada, la letra gris de siempre
    m=$W/b33-40; [ -d "$m/musica" ] || python3 -I "$G/biblioteca33.py" "$CAT33/rocola_catalogo.tsv.gz" "$DATOS0/musica/Los Ejemplos - Disco Uno/01 Cancion 1.mp3" "$m" 40 > /dev/null
    for med in 1280x1024 1024x768; do
      for modo in on off; do
        n="f33-$med-$modo"; cl="$Z15"; [ $modo = on ] && cl="${Z15}portada_paquete=1\n"
        MUSICA=$m/musica CATALOGO=$CAT33 corre "$prog" "$n" $med "38:27+38,40:65,40.25:72,40.5:65,40.75:66" "43:$n-ahab" 46 "$cl"
      done
      on=$W/f33-$med-on; off=$W/f33-$med-off
      si "f33 $med: encendida, el indice se hizo ($(grep -o 'portadas del paquete: [0-9]* discos tuyos sin portada mirados en [0-9]* ms' $on/datos/rocola_os_bitacora.txt))" grep -q 'portadas del paquete: .* mirados en' $on/datos/rocola_os_bitacora.txt
      si "f33 $med: encendida, algunos discos ya tienen la suya ($(grep -o '[0-9]* discos tuyos ya tienen la suya' $on/datos/rocola_os_bitacora.txt))" grep -q 'discos tuyos ya tienen la suya' $on/datos/rocola_os_bitacora.txt
      si "f33 $med: encendida, las portadas quedan en el espacio propio (ia/portadas-tuyas), con su indice" test -s $on/ia/portadas-tuyas/rocola_portadas_tuyas.txt
      si "f33 $med: apagada, no se crea nada ni se apunta nada" bash -c "[ ! -e $off/ia/portadas-tuyas ] && ! grep -q 'portadas del paquete' $off/datos/rocola_os_bitacora.txt"
      si "f33 $med: encendida, la tarjeta de tu disco «Ahab - Live Prey» es DISTINTA (lleva la portada del paquete)" mide region $SALIDA/f33-$med-on-ahab.png $SALIDA/f33-$med-off-ahab.png 0.5 0.15 1 0.5 3
      cp $SALIDA/f33-$med-on-ahab.png "$CAP/F33-$med-encendido.png"; cp $SALIDA/f33-$med-off-ahab.png "$CAP/F33-$med-apagado.png"
    done
    # el segundo arranque con el indice ya hecho: no se vuelve a mirar el catalogo, las portadas salen desde el armado
    n=f33-1280x1024-on
    SIGUE=1 CATALOGO=$CAT33 corre "$prog" $n 1280x1024 "" "" 30 "${Z15}portada_paquete=1\n"
    si "f33: al segundo arranque no se rehace el indice (una sola vuelta en la bitacora)" test "$(grep -c 'mirados en' $W/$n/datos/rocola_os_bitacora.txt)" = 1
    ;;
  *) echo "(escena desconocida: $e)" ;;
  esac
done
echo
[ $mal = 0 ] && echo "TODO BIEN: $bien bien, 0 mal" || echo "HAY MAL: $bien bien, $mal mal"
exit $([ $mal = 0 ] && echo 0 || echo 1)
