#!/bin/bash
# (14-12-2026, la 55, PP) LA ESCENA pubpaq DE DOS PROGRAMAS, COMPARADA: lo que decide lo que se ve en la pared con el paquete completo. Una captura entera no
# sale igual dos veces (el cielo de detras y sus destellos se mueven con el reloj, tambien por encima de las portadas), asi que se compara lo que la pinta:
#   - el volcado de cada letra armada (casilla por casilla: de donde, artista, disco, pastilla), con la carpeta de cada prueba igualada;
#   - las portadas sacadas del paquete a la cache (las del mismo nombre, los mismos bytes);
#   - del estado de la pared, la letra, la pagina, las portadas del paquete y cuantas se sacaron.
#   compara_pubpaq.sh W_DE_UNO W_DEL_OTRO      (las W con que se corrio prueba.sh ... pubpaq; sale con 0 si todo es igual)
set -u
a="${1:?uso: compara_pubpaq.sh W1 W2}"; b="${2:?uso: compara_pubpaq.sh W1 W2}"; mal=0; n=0; r=0
for f in $(cd "$a/pubpaq/volcado" && ls *.tsv); do
  [ -f "$b/pubpaq/volcado/$f" ] || { echo "solo en el primero: $f"; continue; }
  n=$((n + 1)); r=$((r + $(wc -l < "$a/pubpaq/volcado/$f")))
  cmp -s <(sed "s|$a/|W/|g" "$a/pubpaq/volcado/$f") <(sed "s|$b/|W/|g" "$b/pubpaq/volcado/$f") || { echo "DISTINTO el volcado $f"; mal=$((mal + 1)); }
done
echo "volcados: $n letras ($r casillas), $mal distintos"
ca="$a/pubpaq/disco/catalogo/portadas"; cb="$b/pubpaq/disco/catalogo/portadas"; i=0; d=0
for f in $(cd "$ca" 2>/dev/null && ls *.jpg); do [ -f "$cb/$f" ] || continue; if cmp -s "$ca/$f" "$cb/$f"; then i=$((i + 1)); else d=$((d + 1)); fi; done
echo "portadas sacadas del paquete: $(ls "$ca" 2>/dev/null | grep -c '\.jpg$') y $(ls "$cb" 2>/dev/null | grep -c '\.jpg$'); del mismo nombre $i iguales y $d distintas"
[ $d = 0 ] || mal=$((mal + 1))
for k in letra pagina paquete_portadas paquete_partes paquete_extraidas; do
  x=$(grep -m1 "^$k=" "$a/pubpaq/run/rocola-xp/pared/estado" | cut -d= -f2-); y=$(grep -m1 "^$k=" "$b/pubpaq/run/rocola-xp/pared/estado" | cut -d= -f2-)
  [ "$x" = "$y" ] || { echo "DISTINTO $k: $x y $y"; mal=$((mal + 1)); }
done
echo "estado: letra $(grep -m1 '^letra=' "$a/pubpaq/run/rocola-xp/pared/estado" | cut -d= -f2), pagina $(grep -m1 '^pagina=' "$a/pubpaq/run/rocola-xp/pared/estado" | cut -d= -f2)"
[ $mal = 0 ] && echo "TODO IGUAL" || echo "HAY DIFERENCIAS ($mal)"
[ $mal = 0 ]
