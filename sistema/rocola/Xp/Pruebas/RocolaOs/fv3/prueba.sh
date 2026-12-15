#!/bin/bash
# LA PRUEBA DE FV3 (la 55; RocolaOs/RocolaOs.Fv3.cs): para quien no sabe usar la rocola: F6 (la guia de 3 pasos en la atraccion), F18 («¿Necesitas ayuda?» de la estrella) y F14 (el teclado facil
# del buscador). Cada una APAGADA de fabrica: con todas apagadas, igual que la base.
#   bash prueba.sh PROGRAMA [escenas...]     PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA
#   REF: la base (por defecto junta27-bin); W: la carpeta de trabajo; CAP: las capturas para el dueno
# escenas: apagado (todo apagado = la base, capturas byte a byte), f6, f18, f18no, f18sin, f14
. "$(dirname "$0")/lib.sh"
set -u
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-apagado f6 f18 f18no f18sin f14}"
REF=${REF:-/root/rocola-trabajo/v55/junta27-bin}
CAP=${CAP:-/root/rocola-trabajo/v55/VIS/FV3}
mkdir -p "$W" "$CAP"
bita() { tr -d '\r' < "$1/rocola_os_bitacora.txt" 2>/dev/null; }
for e in $escenas; do
  echo "== $e"
  case "$e" in
  apagado)
    # tres escenas con TODO apagado, programa nuevo contra la base (el cielo de XP se mueve: lo que se pide es que nuevo-base no difiera mas que base-base):
    #   la pared a los 41 s con una moneda (donde F18 preguntaria), el buscador con «los» escrito, y la atraccion
    for med in 1280x1024 1024x768; do
      for q in base base2 nuevo; do
        n="apagado-$med-$q"; pr=$prog; [ $q != nuevo ] && pr=$REF
        d=$(datos "$n") || exit 1
        abre "$n" "$d" "$pr" "17:67,43:67,44:27+38,46:76,46.3:79,46.6:83" 63 $med "40:$W/$n-pared.png,52:$W/$n-buscador.png" ""
        d=$(datos "$n-atr") || exit 1
        abre "$n-atr" "$d" "$pr" "" 66 $med "57:$W/$n-atr1.png,62:$W/$n-atr2.png" ""
      done
      for f in pared buscador; do si "apagado $med: $f con todo apagado no difiere de la base mas que la base de si misma ($(python3 "$G/mide.py" ruido "$W/apagado-$med-base-$f.png" "$W/apagado-$med-base2-$f.png" "$W/apagado-$med-nuevo-$f.png"))" python3 "$G/mide.py" ruido "$W/apagado-$med-base-$f.png" "$W/apagado-$med-base2-$f.png" "$W/apagado-$med-nuevo-$f.png"; done
      for f in atr1 atr2; do si "apagado $med: la atraccion ($f) con todo apagado no difiere de la base mas que la base de si misma ($(python3 "$G/mide.py" ruido "$W/apagado-$med-base-$f.png" "$W/apagado-$med-base2-$f.png" "$W/apagado-$med-nuevo-$f.png"))" python3 "$G/mide.py" ruido "$W/apagado-$med-base-$f.png" "$W/apagado-$med-base2-$f.png" "$W/apagado-$med-nuevo-$f.png"; done
    done ;;
  f6)
    # (VIS2, 15-12-2026) F6 rehecha como ANIMACION de 5 pasos de 3,8 s (RocolaOs.Fv3Guia.cs): entra la atraccion a los ~40 s y la guia sale ~12 s despues
    # (~52 s) y dura 19 s: paso 1 (~54 s), 2 (~58), 3 (~62), 4 (~66), 5 (~70); a los 80 s ya se fue
    Z="0.08 0.66 0.92 0.98"
    for med in 1280x1024 1024x768; do
      for modo in on off; do
        n="f6-$med-$modo"; extra=(); [ $modo = on ] && extra=("guia_atraccion=1")
        d=$(datos "$n" "${extra[@]}") || exit 1
        abre "$n" "$d" "$prog" "" 92 $med "48:$W/$n-antes.png,54:$W/$n-p1.png,58:$W/$n-p2.png,62:$W/$n-p3.png,66:$W/$n-p4.png,70:$W/$n-p5.png,82:$W/$n-despues.png" ""
      done
      for p in p1 p2 p3 p4 p5; do
        si "f6 $med: la animacion ($p) sale abajo (DISTINTA del apagado)" python3 "$G/mide.py" region "$W/f6-$med-on-$p.png" "$W/f6-$med-off-$p.png" $Z 6
        cp "$W/f6-$med-on-$p.png" "$CAP/F6-$med-DESPUES-$p.png"; cp "$W/f6-$med-off-$p.png" "$CAP/F6-$med-ANTES-$p.png"
      done
      si "f6 $med: antes de que salga (48 s) no hay nada (casi igual al apagado)" python3 "$G/mide.py" quieta "$W/f6-$med-on-antes.png" "$W/f6-$med-off-antes.png" $Z 4
      si "f6 $med: al acabar (82 s) ya se fue (casi igual al apagado)" python3 "$G/mide.py" quieta "$W/f6-$med-on-despues.png" "$W/f6-$med-off-despues.png" $Z 4
      si "f6 $med: los pasos son distintos entre si (la animacion avanza: 1 contra 3 y 3 contra 5)" bash -c "python3 '$G/mide.py' region '$W/f6-$med-on-p1.png' '$W/f6-$med-on-p3.png' $Z 3 && python3 '$G/mide.py' region '$W/f6-$med-on-p3.png' '$W/f6-$med-on-p5.png' $Z 3"
      si "f6 $med: la guia se horneo (la bitacora lo dice)" bash -c "tr -d '\\r' < '$W/datos-f6-$med-on/rocola_os_bitacora.txt' | grep -q 'guia_atraccion.*horneados'"
      si "f6 $med: la estrella NO se abrio (ninguna pregunta de ayuda en la bitacora)" bash -c "! tr -d '\\r' < '$W/datos-f6-$med-on/rocola_os_bitacora.txt' | grep -q 'necesitas_ayuda'"
    done ;;
  f18|f18no|f18sin)
    for med in 1280x1024 1024x768; do
      for modo in on off; do
        n="$e-$med-$modo"; extra=(); [ $modo = on ] && extra=("necesitas_ayuda=1")
        d=$(datos "$n" "${extra[@]}") || exit 1
        case "$e" in
          f18)   P="17:67,44:13";;        # moneda a los 17 s; la pregunta sale a los ~38 s; VERDE a los 44 s = SI
          f18no) P="17:67,44:27";;        # ROJO = NO
          f18sin) P="";;                  # sin moneda: no pregunta
        esac
        abre "$n" "$d" "$prog" "$P" 56 $med "30:$W/$n-antes.png,42:$W/$n-pregunta.png,50:$W/$n-despues.png" ""
      done
      b="$W/datos-$e-$med-on"
      if [ $e = f18sin ]; then
        si "$e $med: sin moneda la estrella no pregunta" bash -c "! tr -d '\\r' < '$b/rocola_os_bitacora.txt' | grep -q 'necesitas_ayuda.*pregunta'"
        # (15-12-2026) a los 30 s, no a los 42: sin botones la atraccion entra a los ~40 s y ensena un disco al azar (las dos capturas salian distintas sin que nada saliera)
        si "$e $med: la pared a los 30 s es casi igual a la apagada (no sale nada)" python3 "$G/mide.py" quieta "$W/$e-$med-on-antes.png" "$W/$e-$med-off-antes.png" 0.0 0.1 1.0 1.0 4
      else
        si "$e $med: la estrella pregunta (la bitacora)" bash -c "tr -d '\\r' < '$b/rocola_os_bitacora.txt' | grep -q 'necesitas_ayuda.*la estrella pregunta'"
        si "$e $med: antes de los 20 s no hay globo (30 s casi igual al apagado)" python3 "$G/mide.py" quieta "$W/$e-$med-on-antes.png" "$W/$e-$med-off-antes.png" 0.3 0.1 1.0 0.8 4
        si "$e $med: el globo con «¿Necesitas ayuda?» se ve (DISTINTO del apagado, zona del globo)" python3 "$G/mide.py" region "$W/$e-$med-on-pregunta.png" "$W/$e-$med-off-pregunta.png" 0.40 0.12 0.98 0.78 20
        cp "$W/$e-$med-on-pregunta.png" "$CAP/F18-$med-DESPUES-pregunta.png"; cp "$W/$e-$med-off-pregunta.png" "$CAP/F18-$med-ANTES.png"
        if [ $e = f18 ]; then
          si "$e $med: con VERDE dijo que si (bitacora)" bash -c "tr -d '\\r' < '$b/rocola_os_bitacora.txt' | grep -q 'necesitas_ayuda.*dijo que si'"
          si "$e $med: despues de SI esta el buscador con el teclado (DISTINTO de la pared apagada)" python3 "$G/mide.py" region "$W/$e-$med-on-despues.png" "$W/$e-$med-off-despues.png" 0.0 0.1 0.6 0.55 20
          si "$e $med: y la estrella sigue guiando (la guia de buscar, abajo a la derecha)" python3 "$G/mide.py" region "$W/$e-$med-on-despues.png" "$W/$e-$med-off-despues.png" 0.55 0.62 1.0 0.9 6
          cp "$W/$e-$med-on-despues.png" "$CAP/F18-$med-DESPUES-si.png"
        else
          si "$e $med: con ROJO dijo que no (bitacora)" bash -c "tr -d '\\r' < '$b/rocola_os_bitacora.txt' | grep -q 'necesitas_ayuda.*dijo que no'"
          si "$e $med: despues de NO se fue la estrella (50 s casi igual al apagado)" python3 "$G/mide.py" quieta "$W/$e-$med-on-despues.png" "$W/$e-$med-off-despues.png" 0.0 0.1 1.0 0.9 4
          cp "$W/$e-$med-on-despues.png" "$CAP/F18-$med-DESPUES-no.png"
          si "$e $med: pregunto UNA sola vez (no vuelve con esos creditos)" bash -c "[ \$(tr -d '\\r' < '$b/rocola_os_bitacora.txt' | grep -c 'necesitas_ayuda.*la estrella pregunta') = 1 ]"
        fi
      fi
    done ;;
  f14)
    for med in 1280x1024 1024x768; do
      for modo in on off; do
        n="f14-$med-$modo"; extra=(); [ $modo = on ] && extra=("teclado_facil=1")
        d=$(datos "$n" "${extra[@]}") || exit 1
        # moneda; el buscador (ROJO + ARRIBA) a los 8 s; «l» a los 10, «lo» a 10,3, «los» a 10,6; foto sin letras a los 9,5 s, con 1 letra a 10,2 y con 3 a los 13
        abre "$n" "$d" "$prog" "7:67,8:27+38,10:76,10.3:79,10.6:83" 16 $med "9.5:$W/$n-vacio.png,10.2:$W/$n-una.png,13:$W/$n-los.png" ""
      done
      si "f14 $med: el teclado facil es DISTINTO del de siempre (zona del teclado)" python3 "$G/mide.py" region "$W/f14-$med-on-vacio.png" "$W/f14-$med-off-vacio.png" 0.0 0.2 0.5 0.6 10
      si "f14 $med: las sugerencias de abajo con 3 letras son distintas (grandes, 3 renglones)" python3 "$G/mide.py" region "$W/f14-$med-on-los.png" "$W/f14-$med-off-los.png" 0.0 0.6 0.5 0.9 8
      cp "$W/f14-$med-on-vacio.png" "$CAP/F14-$med-DESPUES-teclado.png"; cp "$W/f14-$med-off-vacio.png" "$CAP/F14-$med-ANTES-teclado.png"
      cp "$W/f14-$med-on-los.png" "$CAP/F14-$med-DESPUES-sugerencias.png"; cp "$W/f14-$med-off-los.png" "$CAP/F14-$med-ANTES-sugerencias.png"; cp "$W/f14-$med-on-una.png" "$CAP/F14-$med-DESPUES-una-letra.png"
    done ;;
  esac
done
echo; echo "TOTAL: $bien BIEN, $mal MAL"
[ "$mal" = 0 ]
