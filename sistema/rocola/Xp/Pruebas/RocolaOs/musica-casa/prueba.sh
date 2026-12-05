#!/bin/bash
# LA PRUEBA DE «MUSICA DESDE LA APP DE SPOTIFY» (sistema-49, encargo TS; RocolaOs/RocolaOs.MusicaCasa*.cs). rocola-xp de verdad, fuera de pantalla,
# con la misma instalacion que Pruebas/RocolaOs/spotify-xp/prueba.sh (tarjeta con reloj, Soloist FALSO, vigilante falso, el doble del catalogo): se
# toma de alla la cabecera (abre, datos, oye...) y aqui solo estan las escenas. «La app de Spotify» es el guion del Soloist falso
# («SEG:celular:URI»: Soloist toca algo que la rocola no pidio) y el telefono enlazado, el archivo casa-prueba que lee la funcion «musica-casa»
# (ROCOLA_MUSICA_CASA_PRUEBA=1): «enciende NOMBRE» y «apaga» (en la rocola, lo hace un telefono enlazado). Los renglones de PIDE que empiezan
# por «casa-» van a ese archivo.
#   bash prueba.sh PROGRAMA [escenas...]     (de fabrica: apagado casa siguiente pagada ocupada apaga estadistica)
# NUNCA el Soloist de verdad. Cada comprobacion: BIEN o MAL; al final «TODO BIEN (N comprobaciones)».
MIO=$(cd "$(dirname "$0")" && pwd); SP="$MIO/../spotify-xp"
export W="${W:-/root/rocola-trabajo/obra49-TS/w}" FALSO="${FALSO:-/root/rocola-trabajo/obra49-TS/falso}"
cab=$(mktemp)
sed -n '1,/^P="Prueba/p' "$SP/prueba.sh" \
  | sed "s#^G=\$(cd \"\$(dirname \"\$0\")\" \&\& pwd);#G=$SP;#" \
  | sed 's#else echo "\$l" >> "\$o/run/rocola-xp/spotify/prueba-pide"; fi; done#else case "$l" in casa-*) echo "${l\#casa-}" >> "$o/run/rocola-xp/spotify/casa-prueba";; *) echo "$l" >> "$o/run/rocola-xp/spotify/prueba-pide";; esac; fi; done#' \
  | sed 's#^partes="\${\*:-.*#partes="${*:-apagado casa siguiente pagada ocupada apaga estadistica}"#' > "$cab"
grep -q casa-prueba "$cab" || { echo "no se pudo adaptar la cabecera de spotify-xp"; exit 1; }
source "$cab"
export ROCOLA_MUSICA_CASA_PRUEBA=1
LISTA=spotify,spotify-prueba,musica-casa
# los tonos oidos que NO son HZ (segundos): para saber si algo de otro tono se oyo despues de HZ, o antes
otros_despues() { awk -v f="$2" '($3<f-15 || $3>f+15) && $3>=100 {if ($2-$1>=0.3 && $1>=h) n++} $3>=f-15 && $3<=f+15 && $2-$1>=0.3 {h=$2} END {print n+0}' "$1"; }
otros_antes() { awk -v f="$2" '$3>=f-15 && $3<=f+15 && $2-$1>=0.3 {print $1; exit}' "$1" > "$1.p"; p=$(cat "$1.p"); awk -v f="$2" -v p="${p:-0}" '($3<f-15 || $3>f+15) && $3>=100 {if ($2-$1>=0.3 && $2<=p+0.3) n++} END {print n+0}' "$1"; }
cred() { sed -n 's/^creditos=//p' "$1/rocola_estado.txt" 2>/dev/null | tr -d '\r'; }
sonando() { grep -c "^sonando=\|^cola=" "$1/rocola_estado.txt" 2>/dev/null; }

# ---------------------------------------------------------------- apagado: sin el interruptor, lo de la app es un NO PEDIDO como siempre
if [[ " $partes " == *" apagado "* ]]; then
  echo "== apagado (el interruptor no se enciende: lo que la app pone se pausa y no suena)"
  d=$(datos casa-apagado); T0=$(date +%s.%N)
  abre casa-apagado "$d" "7:67" "20:copia" 21 USR1 ROCOLA_OS=$LISTA SOLOIST_FALSO_GUION="9:celular:spotify:track:f660d020aa"
  o="$W/casa-apagado"; f="$o/frec.txt"; b="$d/rocola_spotify.txt"
  sed 's/^/   /' "$f" | head -10
  si "apagado: sale con 0" test "$(cat $o/salio)" = 0
  si "apagado: lo de la app NO suena (660 Hz: $(oye "$f" 660) s)" entre "$(oye "$f" 660)" 0 0.1
  si "apagado: se pauso como un NO PEDIDO de siempre" contiene "$b" "NO PEDIDO: Soloist tocaba «spotify:track:f660d020aa»"
  si "apagado: la bitacora no dice nada de «casa:»" nocontiene "$b" "casa:"
  si "apagado: casa=0 en el estado" test "$(estado $o casa)" = 0
  si "apagado: los creditos siguen como estaban (con la moneda: 4)" test "$(cred $d)" = 4
fi

# ---------------------------------------------------------------- casa: encendido, lo de la app suena sin creditos
if [[ " $partes " == *" casa "* ]]; then
  echo "== casa (encendido: la cancion que pone la app suena sin creditos, sin cobrar ni devolver)"
  d=$(datos casa); T0=$(date +%s.%N)
  abre casa "$d" "7:67" "6:casa-enciende Telefono de prueba;16:copia" 17 USR1 ROCOLA_OS=$LISTA SOLOIST_FALSO_GUION="9:celular:spotify:track:f660d030aa"
  o="$W/casa"; f="$o/frec.txt"; b="$d/rocola_spotify.txt"
  sed 's/^/   /' "$f" | head -10
  si "casa: sale con 0" test "$(cat $o/salio)" = 0
  si "casa: lo de la app SUENA (660 Hz: $(oye "$f" 660) s en unos 8 s)" entre "$(oye "$f" 660)" 5 12
  si "casa: la bitacora la ofrece, la pantalla la acepta y la toma sin mandar play" bash -c "grep -q 'casa: Soloist toca' '$b' && grep -q 'casa: la pantalla acepta spotify:track:f660d030aa' '$b' && grep -q 'la rocola la toma sin mandar play' '$b'"
  si "casa: la rocola NO le mando play (solo el del guion existe: 0 plays)" test "$(grep -c '"play"' "$o/falso.txt")" = 0
  si "casa: no es un NO PEDIDO ni se pauso" bash -c "! grep -q 'NO PEDIDO' '$b'"
  si "casa: SuenaDeLaCasa (casa=1 en el estado)" test "$(estado $o casa)" = 1
  si "casa: sin cobrar: la moneda queda (4 creditos) y nada se guardo del estado vivo de la casa" bash -c "[ '$(cred $d)' = 4 ] && ! grep -q 'f660d030aa' '$d/rocola_estado.txt'"
  si "casa: no cuenta para lo mas sonado ni la semana ni el diario" bash -c "! grep -rq 'f660d030aa' '$d/rocola_semana.txt' '$d/rocola_noche.txt' '$d/rocola_spotify_dias.txt' 2>/dev/null"
fi

# ---------------------------------------------------------------- siguiente: la app pasa a la siguiente de su cola y sigue sonando, sin credito
if [[ " $partes " == *" siguiente "* ]]; then
  echo "== siguiente (la app pasa a la siguiente de su cola: tambien suena, sin pausas ni NO PEDIDO)"
  d=$(datos casa-siguiente); T0=$(date +%s.%N)
  abre casa-siguiente "$d" "7:67" "6:casa-enciende Telefono de prueba;27:copia" 28 USR1 ROCOLA_OS=$LISTA SOLOIST_FALSO_GUION="9:celular:spotify:track:f660d008aa;9.5:cola:spotify:track:f770d008bb;10:cola:spotify:track:f880d008cc" SOLOIST_FALSO_FIN=cola
  o="$W/casa-siguiente"; f="$o/frec.txt"; b="$d/rocola_spotify.txt"
  sed 's/^/   /' "$f" | head -12
  si "siguiente: sale con 0" test "$(cat $o/salio)" = 0
  si "siguiente: suena la primera (660: $(oye "$f" 660) s) y la segunda (770: $(oye "$f" 770) s)" bash -c "awk 'BEGIN{exit !('$(oye "$f" 660)'>=6.5 && '$(oye "$f" 770)'>=6.5)}'"
  si "siguiente: no hubo NO PEDIDO ni DEVUELTA" bash -c "! grep -q 'NO PEDIDO\|DEVUELTA' '$b'"
  si "siguiente: la bitacora dice que acabo la primera sin pausar a Soloist" contiene "$b" "casa: acabo spotify:track:f660d008aa"
  si "siguiente: los creditos intactos (4)" test "$(cred $d)" = 4
fi

# ---------------------------------------------------------------- pagada: la casa suena y alguien paga una: la pagada ESPERA (nunca corta a la casa)
if [[ " $partes " == *" pagada "* ]]; then
  echo "== pagada (opcion A: lo pagado nunca corta lo de la casa; espera y suena detras)"
  d=$(datos casa-pagada); T0=$(date +%s.%N)
  abre casa-pagada "$d" "7:67,14:13,15.5:13" "6:casa-enciende Telefono de prueba;50:copia" 51 USR1 ROCOLA_OS=$LISTA SOLOIST_FALSO_GUION="9:celular:spotify:track:f660d015aa" SOLOIST_FALSO_FIN=parar
  o="$W/casa-pagada"; f="$o/frec.txt"; b="$d/rocola_spotify.txt"
  sed 's/^/   /' "$f" | head -12
  si "pagada: sale con 0" test "$(cat $o/salio)" = 0
  si "pagada: la casa suena ENTERA (660: $(oye "$f" 660) s de unos 15)" entre "$(oye "$f" 660)" 13.5 16.5
  si "pagada: la pagada (de XP) suena DESPUES (otros tonos despues del ultimo 660: $(otros_despues "$f" 660))" bash -c "[ $(otros_despues "$f" 660) -ge 1 ] && [ $(otros_antes "$f" 660) = 0 ]"
  si "pagada: la pagada costo su credito (4 - 1 = 3)" test "$(cred $d)" = 3
  si "pagada: no hubo NO PEDIDO" bash -c "! grep -q 'NO PEDIDO' '$b'"
fi

# ---------------------------------------------------------------- ocupada: algo pagado suena y la app pone algo: se pausa, se recuerda y, al acabar lo pagado, la app recupera la palabra
if [[ " $partes " == *" ocupada "* ]]; then
  echo "== ocupada (opcion A: la casa nunca corta lo pagado; se pausa, se recuerda y despues se devuelve la palabra a la app)"
  d=$(datos casa-ocupada); T0=$(date +%s.%N)
  abre casa-ocupada "$d" "7:67,9.5:13,11:13" "6:casa-enciende Telefono de prueba;48:copia" 49 USR1 ROCOLA_OS=$LISTA SOLOIST_FALSO_GUION="12.5:celular:spotify:track:f660d012aa" SOLOIST_FALSO_FIN=parar
  o="$W/casa-ocupada"; f="$o/frec.txt"; b="$d/rocola_spotify.txt"
  sed 's/^/   /' "$f" | head -12
  si "ocupada: sale con 0" test "$(cat $o/salio)" = 0
  si "ocupada: se pauso y se recordo (algo pagado suena)" contiene "$b" "casa: algo pagado suena o espera: spotify:track:f660d012aa se pausa y se recuerda"
  si "ocupada: lo pagado acabo y la rocola devuelve la palabra a la app (play sin uri)" contiene "$b" "casa: lo pagado acabo: la rocola devuelve la palabra a la app (play, sin uri"
  si "ocupada: y entonces suena lo de la app (660: $(oye "$f" 660) s de unos 12), DESPUES de lo pagado" bash -c "awk 'BEGIN{exit !('$(oye "$f" 660)'>=9)}' && [ $(otros_antes "$f" 660) -ge 1 ]"
  si "ocupada: lo pagado sono sin cortes (un solo tono antes del 660)" bash -c "[ $(otros_antes "$f" 660) = 1 ]"
  si "ocupada: la casa no cobro ni devolvio nada (4 - 1 = 3)" test "$(cred $d)" = 3
fi

# ---------------------------------------------------------------- apaga: se apaga el interruptor con la de la app sonando
if [[ " $partes " == *" apaga "* ]]; then
  echo "== apaga (se apaga el interruptor: lo que suena se corta como un NO PEDIDO y todo vuelve a ser como hoy)"
  d=$(datos casa-apaga); T0=$(date +%s.%N)
  abre casa-apaga "$d" "7:67" "6:casa-enciende Telefono de prueba;18:casa-apaga;28:copia" 29 USR1 ROCOLA_OS=$LISTA SOLOIST_FALSO_GUION="9:celular:spotify:track:f660d040aa;24:celular:spotify:track:f770d040bb"
  o="$W/casa-apaga"; f="$o/frec.txt"; b="$d/rocola_spotify.txt"
  sed 's/^/   /' "$f" | head -12
  si "apaga: sale con 0" test "$(cat $o/salio)" = 0
  si "apaga: sono la primera hasta apagarse (660: $(oye "$f" 660) s, entre 6 y 12)" entre "$(oye "$f" 660)" 6 12
  si "apaga: la bitacora dice que se corta por el interruptor y pausa" bash -c "grep -q 'casa: el interruptor se apago: se corta spotify:track:f660d040aa' '$b' && grep -q 'pause' '$o/falso.txt'"
  si "apaga: una nueva de la app ya NO suena (770: $(oye "$f" 770) s) y es un NO PEDIDO" bash -c "awk 'BEGIN{exit !('$(oye "$f" 770)'<=0.1)}' && grep -q 'NO PEDIDO: Soloist tocaba «spotify:track:f770d040bb»' '$b'"
  si "apaga: casa=0 y los creditos intactos (4)" bash -c "[ '$(estado $o casa)' = 0 ] && [ '$(cred $d)' = 4 ]"
fi

# ---------------------------------------------------------------- estadistica: nada de la casa se cuenta como pedida de Spotify
if [[ " $partes " == *" estadistica "* ]]; then
  echo "== estadistica (la casa no cuenta como pedida: ni cobradas, ni devueltas, ni diario)"
  d=$(datos casa-estadistica); T0=$(date +%s.%N)
  abre casa-estadistica "$d" "7:67" "6:casa-enciende Telefono de prueba;22:copia" 23 USR1 ROCOLA_OS=$LISTA SOLOIST_FALSO_GUION="9:celular:spotify:track:f660d008aa" SOLOIST_FALSO_FIN=parar
  o="$W/casa-estadistica"; b="$d/rocola_spotify.txt"
  si "estadistica: cobradas=0 devueltas=0" bash -c "[ '$(estado $o cobradas)' = 0 ] && [ '$(estado $o devueltas)' = 0 ]"
  si "estadistica: se apunto «casa: acabo»" contiene "$b" "casa: acabo spotify:track:f660d008aa"
  si "estadistica: el diario no cuenta pedidas (dia_pedidas=0 o sin dia)" bash -c "p='$(estado $o dia_pedidas)'; [ -z \"\$p\" ] || [ \"\$p\" = 0 ]"
fi

# ---------------------------------------------------------------- telefono: de punta a punta con la pagina del telefono de verdad (RocolaOs.Telefono*.cs): enlazar y encender por HTTP
# (no va en las escenas de fabrica: bash prueba.sh PROGRAMA telefono)
if [[ " $partes " == *" telefono "* ]]; then
  echo "== telefono (el telefono enlazado enciende el interruptor por HTTP, como en Pruebas/RocolaOs/telefono: lo de la app suena sin creditos; apagarlo corta)"
  d=$(datos casa-telefono); PT=${PUERTO:-18742}; B=http://127.0.0.1:$PT; o="$W/casa-telefono"; mkdir -p "$o"; rm -f "$o/prov.txt"
  (
    for i in $(seq 1 300); do [ -s "$o/prov.txt" ] && curl -s -o /dev/null --max-time 2 "$B/" && break; sleep 0.2; done
    P=$(cat "$o/prov.txt" 2>/dev/null)
    K=$(curl -s --max-time 8 -X POST "$B/e/$P/enlaza?nombre=Telefono%20de%20prueba" | python3 -c 'import sys,json; print(json.load(sys.stdin).get("llave",""))')
    echo "$K" > "$o/llave.txt"
    sleep 3; curl -s --max-time 8 -X POST "$B/t/$K/api/spotify?on=1" > "$o/on.json"
    sleep 12; curl -s --max-time 8 "$B/t/$K/api/estado" > "$o/estado-sonando.json"
    sleep 14; curl -s --max-time 8 -X POST "$B/t/$K/api/spotify?on=0" > "$o/off.json"
  ) &
  T0=$(date +%s.%N)
  abre casa-telefono "$d" "5:67,7:17+114,9.5:toca:UnicaSeccion:telefono" "46:copia" 48 USR1 ROCOLA_OS=1 SOLOIST_FALSO_GUION="14:celular:spotify:track:f660d050aa;41:celular:spotify:track:f770d050bb" ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PT ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff ROCOLA_TELEFONO_PROV_ARCHIVO="$o/prov.txt" ROCOLA_RED_PRUEBA=0
  wait
  f="$o/frec.txt"; b="$d/rocola_spotify.txt"
  sed 's/^/   /' "$f" | head -12
  si "telefono: sale con 0" test "$(cat $o/salio)" = 0
  si "telefono: el telefono enlazo (llave de 43 caracteres) y encendio el interruptor" bash -c "[ \$(wc -c < '$o/llave.txt') -ge 44 ] && grep -q '\"encendida\":true' '$o/on.json'"
  si "telefono: lo de la app suena sin creditos (660: $(oye "$f" 660) s)" entre "$(oye "$f" 660)" 5 25
  si "telefono: la pagina dice que suena la de la casa" bash -c "grep -qi 'casa' '$o/estado-sonando.json'"
  si "telefono: el telefono lo apaga y la siguiente de la app ya no suena (770: $(oye "$f" 770) s)" bash -c "grep -q '\"encendida\":false' '$o/off.json' && awk 'BEGIN{exit !('$(oye "$f" 770)'<=0.1)}'"
  si "telefono: los creditos intactos (4)" test "$(cred $d)" = 4
fi

# ---------------------------------------------------------------- capturas: lo que ve el cliente (la marquita y el letrerito), a 1024x768 y 1920x1080, con el cielo vivo (ROCOLA_OS=1)
# (no va en las escenas de fabrica: bash prueba.sh PROGRAMA capturas; las deja en $CAPTURAS, de fabrica $W/capturas)
if [[ " $partes " == *" capturas "* ]]; then
  echo "== capturas (la marquita «Puesta por la casa» y el letrerito «Musica de la casa · encendida»)"
  CAPTURAS=${CAPTURAS:-$W/capturas}; mkdir -p "$CAPTURAS"
  for res in ${CASA_RES:-1024x768 1920x1080}; do   # (CASA_RES: otras medidas, p. ej. 1280x1024, la del monitor del bar)
    d=$(datos casa-cap-$res); T0=$(date +%s.%N)
    abre casa-cap-$res "$d" "7:67" "6:casa-enciende Telefono de prueba" 72 USR1 ROCOLA_OS=1 ROCOLA_PANTALLA=fuera:$res SOLOIST_FALSO_GUION="9:celular:spotify:track:f660d090aa" \
      ROCOLA_CAPTURA="20:$CAPTURAS/casa-pared-$res.png,66:$CAPTURAS/casa-reposo-$res.png"
    o="$W/casa-cap-$res"
    si "capturas $res: sale con 0 y las dos capturas existen" bash -c "[ \"\$(cat $o/salio)\" = 0 ] && [ -s '$CAPTURAS/casa-pared-$res.png' ] && [ -s '$CAPTURAS/casa-reposo-$res.png' ]"
  done
fi

echo
if [ $mal = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; fi
[ $mal = 0 ]
