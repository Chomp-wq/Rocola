#!/bin/bash
# LA PRUEBA DE FV1 (la 55; RocolaOs/RocolaOs.FvCola.cs): la cola a la vista del cliente: F1 (aviso al pedir con la portada), F2 (la fila sobre «A CONTINUACION»),
# F20 («elige todas de una vez») y F24 («¡Tu canción ya suena!»). Cada una APAGADA de fabrica: con todas apagadas, igual que la base.
#   bash prueba.sh PROGRAMA [escenas...]     PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA
#   REF: la base (por defecto junta25-bin); W: la carpeta de trabajo; CAP: las capturas para el dueno
# escenas: apagado (todo apagado = la base, capturas byte a byte), f1, f2, f20, f24
. "$(dirname "$0")/lib.sh"
set -u
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-apagado f1 f2 f20 f24}"
REF=${REF:-/root/rocola-trabajo/v55/junta25-bin}
CAP=${CAP:-/root/rocola-trabajo/v55/VIS/FV1}
mkdir -p "$W" "$CAP"
est() { tr -d '\r' < "$1" 2>/dev/null; }
igual() { cmp -s "$1" "$2"; }
for e in $escenas; do
  echo "== $e"
  case "$e" in
  apagado)
    # una moneda y tres canciones pedidas; fotos de la pared, con la cola y al acabar: el programa nuevo con TODO apagado (por defecto) contra la base. El cielo de XP se
    # mueve (dos corridas de la MISMA base nunca dan los mismos puntos): lo que se pide es que nuevo-base no difiera mas que base-base (mide.py ruido)
    for med in 1280x1024 1024x768; do
      for q in base base2 nuevo; do
        n="apagado-$med-$q"; pr=$prog; [ $q != nuevo ] && pr=$REF
        d=$(datos "$n") || exit 1
        abre "$n" "$d" "$pr" "6:$COIN,10:$VERDE,11:$VERDE,11.6:$ABA,12.1:$VERDE,12.7:$ABA,13.2:$VERDE,14:$REG" 40 $med "13:$W/$n-a.png,20:$W/$n-b.png,36:$W/$n-c.png" "13:$W/$n-est-a.txt"
      done
      for f in a b c; do si "apagado $med: la captura $f con todo apagado no difiere de la base mas que la base de si misma ($(python3 "$G/mide.py" ruido "$W/apagado-$med-base-$f.png" "$W/apagado-$med-base2-$f.png" "$W/apagado-$med-nuevo-$f.png"))" python3 "$G/mide.py" ruido "$W/apagado-$med-base-$f.png" "$W/apagado-$med-base2-$f.png" "$W/apagado-$med-nuevo-$f.png"; done
    done ;;
  f1)
    for med in 1280x1024 1024x768; do
      for modo in on off; do
        n="f1-$med-$modo"; extra=(); [ $modo = on ] && extra=("cola_aviso=1")
        d=$(datos "$n" "${extra[@]}") || exit 1
        # moneda; el verde abre el primer disco; pide la 1.a (suena ya: «suena ahora»), baja y pide la 2.a (puesto 1) y la 3.a (puesto 2)
        abre "$n" "$d" "$prog" "6:$COIN,10:$VERDE,11:$VERDE,12.5:$ABA,13:$VERDE,15.5:$ABA,16:$VERDE" 22 $med "11.5:$W/$n-suena.png,13.5:$W/$n-puesto1.png,16.5:$W/$n-puesto2.png" "17:$W/$n-est.txt"
        si "f1 $med $modo: se pidieron 3 canciones (creditos 1, cola 2, suena la primera)" bash -c "[ \"\$(tr -d '\\r' < $W/$n-est.txt | sed -n 's/^creditos=//p')\" = 1 ] && tr -d '\\r' < $W/$n-est.txt | grep -q '^cola=2'"
      done
      for f in suena puesto1 puesto2; do si "f1 $med: $f encendido es DISTINTO del apagado en el aviso (arriba a la derecha: lleva la portada y el texto nuevo)" python3 "$G/mide.py" region "$W/f1-$med-on-$f.png" "$W/f1-$med-off-$f.png" 0.55 0.07 1 0.16 6
        cp "$W/f1-$med-on-$f.png" "$CAP/F1-$med-DESPUES-$f.png"; cp "$W/f1-$med-off-$f.png" "$CAP/F1-$med-ANTES-$f.png"; done
    done ;;
  f2)
    for med in 1280x1024 1024x768; do
      for modo in on off; do
        n="f2-$med-$modo"; extra=(); [ $modo = on ] && extra=("cola_fila=1")
        d=$(datos "$n" "${extra[@]}") || exit 1
        abre "$n" "$d" "$prog" "6:$COIN,6.5:$COIN,10:$VERDE,11:$VERDE,11.6:$ABA,12.1:$VERDE,12.7:$ABA,13.2:$VERDE,13.8:$ABA,14.3:$VERDE,15:$REG" 24 $med "19:$W/$n-fila.png" "19:$W/$n-est.txt"
        si "f2 $med $modo: hay 3 en la cola" bash -c "tr -d '\\r' < $W/$n-est.txt | grep -q '^cola=3'"
      done
      si "f2 $med: encendido es DISTINTO del apagado sobre «A CONTINUACION» (franja de abajo)" python3 "$G/mide.py" region "$W/f2-$med-on-fila.png" "$W/f2-$med-off-fila.png" 0.40 0.88 0.72 0.99 6
      cp "$W/f2-$med-on-fila.png" "$CAP/F2-$med-DESPUES-la-fila-sobre-a-continuacion.png"; cp "$W/f2-$med-off-fila.png" "$CAP/F2-$med-ANTES.png"
    done ;;
  f20)
    for med in 1280x1024 1024x768; do
      for modo in on off; do
        n="f20-$med-$modo"; extra=(); [ $modo = on ] && extra=("elige_todas=1")
        d=$(datos "$n" "${extra[@]}") || exit 1
        # una moneda (4 creditos); pide 1 (20 s) y se acaba a los ~31 s: sale el letrero (~32 s); foto a 34; (la 66) moverse a los 40 ya no lo quita, se va solo a los 55; foto a 58; a 47 otra moneda y otra pedida
        # que acaba a los ~... (no: la tanda es la misma, no sale otra vez; se mira con el estado y la foto)
        abre "$n" "$d" "$prog" "6:$COIN,10:$VERDE,11:$VERDE,12:$REG,40:$DER" 60 $med "27:$W/$n-sonando.png,34:$W/$n-letrero.png,43:$W/$n-sin.png,58:$W/$n-final.png" "34:$W/$n-est.txt"
      done
      si "f20 $med: con la funcion encendida el letrero sale (la franja de abajo de 34 s es DISTINTA de la apagada)" python3 "$G/mide.py" region "$W/f20-$med-on-letrero.png" "$W/f20-$med-off-letrero.png" 0.02 0.88 0.60 0.99 6
      si "f20 $med: a los 15 s del primer boton se quito (la franja de 58 s ya casi igual a la apagada)" python3 "$G/mide.py" quieta "$W/f20-$med-on-final.png" "$W/f20-$med-off-final.png" 0.02 0.88 0.60 0.99 4
      si "f20 $med: antes de acabar la cancion (27 s) todavia no hay letrero" python3 "$G/mide.py" quieta "$W/f20-$med-on-sonando.png" "$W/f20-$med-off-sonando.png" 0.02 0.88 0.60 0.99 4
      cp "$W/f20-$med-on-letrero.png" "$CAP/F20-$med-DESPUES-letrero.png"; cp "$W/f20-$med-off-letrero.png" "$CAP/F20-$med-ANTES.png"
    done ;;
  f24)
    for med in 1280x1024 1024x768; do
      for modo in on off; do
        n="f24-$med-$modo"; extra=(); [ $modo = on ] && extra=("festejo_pedida=1")
        d=$(datos "$n" "${extra[@]}") || exit 1
        # dos monedas; pide la 1.a (suena ya) y la 2.a (espera); la 1.a acaba a los ~31 s y entra la 2.a: festejo a ~32 s
        abre "$n" "$d" "$prog" "6:$COIN,10:$VERDE,11:$VERDE,12.5:$ABA,13:$VERDE,14:$REG" 40 $med "20:$W/$n-antes.png,32.8:$W/$n-festejo.png,37:$W/$n-despues.png" "33:$W/$n-est.txt"
      done
      si "f24 $med: el festejo sale (arriba a la derecha, DISTINTO del apagado)" python3 "$G/mide.py" region "$W/f24-$med-on-festejo.png" "$W/f24-$med-off-festejo.png" 0.55 0.07 1 0.16 6
      cp "$W/f24-$med-on-festejo.png" "$CAP/F24-$med-DESPUES-festejo.png"; cp "$W/f24-$med-off-festejo.png" "$CAP/F24-$med-ANTES.png"
    done ;;
  esac
done
echo; echo "TOTAL: $bien BIEN, $mal MAL"
[ "$mal" = 0 ]
