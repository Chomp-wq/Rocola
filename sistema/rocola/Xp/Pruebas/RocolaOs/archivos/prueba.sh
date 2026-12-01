#!/bin/bash
# LA PRUEBA DEL GESTOR DE ARCHIVOS DE LA VENTANA UNICA DE AJUSTES (Ctrl+F3 -> Archivos: RocolaOs/RocolaOs.UnicaArchivos.cs, tres pestanas: Datos, Memoria USB,
# Papelera; antes la hoja Archivos de Ctrl+F4, ya borrada). Fase 11, grupo archivos: RocolaOs/RocolaOs.Archivos*.cs y RocolaOs.Papelera.cs;
# FASE11_navegador-archivos.md; antes tambien probaba el navegador y las descargas, que se quitaron el 27-11-2026). Con datos INVENTADOS
# (los de partida de las escenas de ventanas, DATOS0), una memoria USB DE MENTIRA (una carpeta: ROCOLA_ARCHIVOS_USB) y llaves de mentira;
# fuera de pantalla y sin sonido. NADA de esto es el A4.
#   bash prueba.sh PROGRAMA [orden archivos sin]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT, con el ejecutable rocola-xp)
#   W: la carpeta de trabajo (de fabrica /root/rocola-trabajo/fase11/archivos/prueba); se rehace en cada corrida
#   CAPTURAS: donde se copian las capturas que se ensenan (de fabrica, ninguna)
#   DATOS0
export ROCOLA_VENTANA_UNICA=1   # (sobra desde que Ctrl+F3 abre siempre la ventana unica; inofensivo)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SIS=$(cd "$XP/../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-orden archivos sin}"
W=${W:-/root/rocola-trabajo/fase11/archivos/prueba}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
CAPTURAS=${CAPTURAS:-}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "${W:?}"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
nocontiene() { ! grep -qF -- "$2" "$1" 2>/dev/null; }
modo() { stat -c %a "$1" 2>/dev/null; }   # (en la maquina de pruebas; los guiones del sistema no usan stat)
medida() { python3 -c "import struct,sys; d=open(sys.argv[1],'rb').read(24); print('%dx%d' % struct.unpack('>II', d[16:24]))" "$1" 2>/dev/null; }
guarda_captura() { [ -n "$CAPTURAS" ] && [ -f "$1" ] && { mkdir -p "$CAPTURAS"; cp "$1" "$CAPTURAS/$2"; }; return 0; }
escribe() { python3 "$G/teclas.py" "$@"; }

# las llaves de mentira (nada real)
API_PRUEBA=$'client_id=IDDEPRUEBA0123456789\nclient_secret=SECRETODEPRUEBA9876543210\n'
SOLOIST_PRUEBA=$'LLAVEDESOLOIST-prueba-000111\n'
GENIUS_PRUEBA='GENIUS-prueba_125=ok/x'
export API_PRUEBA SOLOIST_PRUEBA GENIUS_PRUEBA

# ------------------------------------------------------------------ orden: la regla de no salir, las llaves, copiar, guardar (--prueba-archivos)
if [[ " $partes " == *" orden "* ]]; then
  echo "== orden (rocola-xp --prueba-archivos: la regla de no salir de las carpetas, las llaves, copiar, guardar, renombrar, borrar)"
  mkdir -p "$W/orden"
  env ROCOLA_PANTALLA=fuera:64x64 ROCOLA_DATOS="$W/orden/datos" timeout 60 "${RX[@]}" --prueba-archivos "$W/orden/datos" "$W/orden/usb" "$W/orden/FUERA" 2>&1 | grep -v '^Pantalla: ' > "$W/orden.txt"
  r=${PIPESTATUS[0]}
  sed 's/^/   /' "$W/orden.txt"
  si "--prueba-archivos sale con 0 ($(tail -1 "$W/orden.txt"))" test "$r" = 0
fi

# ------------------------------------------------------------------ las escenas (la rocola entera fuera de pantalla)
# (la moneda en el «5», la de un teclado sin rocola_teclas.txt: la de DATOS0 es la «C», que se comeria la «c» de lo que se escribe en la
# lista de la ventana, que cuenta monedas como Ctrl+F3)
datos() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$DATOS0"/. "$d"/; printf 'spotify=0\n' > "$d/rocola_os.txt"; sed -i 's/^moneda=.*/moneda=53/' "$d/rocola_teclas.txt"; echo "$d"; }
abre() {
  local n="$1" d="$2" pulsa="$3" caps="$4" seg="$5" sen="$6"; shift 6
  local o="$W/$n"; mkdir -p "$o/run"
  local c=""; IFS=',' read -ra L <<< "$caps"
  for x in "${L[@]}"; do [ -z "$x" ] && continue; c="$c,${x%%:*}:$o/${x#*:}.png"; done; c="${c#,}"
  ( cd "$d" && exec env ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=null ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA="$c" \
      ROCOLA_CAPTURA_SALE=0 ROCOLA_VENTANA_UNICA_VA=archivos "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$!
  echo $p > "$o/pid"
  if [ "$sen" != NADA ]; then sleep "$seg"; kill -"$sen" $p 2>/dev/null; fi
  ( sleep $((seg + 40)); kill -KILL $p 2>/dev/null ) & local v=$!
  wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
}
# la USB de mentira y lo de fuera
usb() {
  local u="$W/usb-$1" f="$W/FUERA-$1"; rm -rf "$u" "$f"; mkdir -p "$u/carpeta" "$f"
  echo "lo de fuera" > "$f/secreto.txt"
  printf '%s' "$API_PRUEBA" > "$u/rocola_spotify_api.txt"; printf '%s' "$SOLOIST_PRUEBA" > "$u/rocola_spotify.txt"; echo "texto" > "$u/leeme.txt"
  head -c 70000 /dev/zero | tr '\0' 'x' > "$u/grande.txt"
  ln -s "$f" "$u/fuga"; ln -s "$f/secreto.txt" "$u/fuga.txt"
  echo "$u"
}

# Como se maneja (1024x768; la ventana unica se abre directo en la seccion Archivos, ROCOLA_VENTANA_UNICA_VA): las pestanas por su nombre
# (UnicaPestana0 «Datos», UnicaPestana1 «Memoria USB», UnicaPestana2 «Papelera»), los botones por su texto («toca:Unica:Copiar a los datos», «Renombrar»,
# «Borrar», «Archivo nuevo», «Ver», «Devolver a su sitio», «Vaciar la papelera»; el primero cambia de texto: «Abrir» en los datos, «Ver» en la USB y la
# papelera) y los renglones de la lista con el teclado: «toca:UnicaLista» (da el foco), y la lista salta al renglon cuyo nombre empieza con lo que se
# escribe (como el Explorador) o con Inicio (36) al primero; Intro abre. Los dialogos (la confirmacion, el editor) por sus nombres: ConfirmaSi, ConfirmaNo,
# EditorMuestra; el nombre que se pide y el editor, escribiendo y con Intro / Ctrl+S / Esc.
if [[ " $partes " == *" archivos "* ]]; then
  echo "== archivos (ver, copiar de la USB, la llave tapada y «Mostrar», un archivo nuevo con el teclado, renombrar, borrar a la papelera y devolver; vaciar la papelera con y sin confirmar)"
  d=$(datos archivos); u=$(usb archivos); o="$W/archivos"; f="$W/FUERA-archivos"
  printf 'hola\r\nmundo\r\n' > "$d/notas.txt"
  ln -s "$f" "$d/fuga"
  # dos para tirar a la papelera: un texto y una llave (0600)
  echo "de internet" > "$d/0_bajado.txt"
  printf 'token=TOKENBAJADODEPRUEBA-0123456789\n' > "$d/0_token_bajado.txt"; chmod 600 "$d/0_token_bajado.txt"
  # (la lista salta al nombre que se escribe: «rocola_spotify_a» -la llave de la API- y «rocola_spotify.» -la de Soloist-, «grande», «notas», «0_bajado», «0_token»)
  P="6:17+114,8:toca:UnicaPestana1"
  P="$P,10.5:toca:UnicaLista,$(escribe 11 0.12 rocola_spotify_a),13.5:toca:Unica:Copiar a los datos"
  P="$P,15.5:toca:UnicaLista,$(escribe 16 0.12 rocola_spotify.),18.5:toca:Unica:Copiar a los datos"
  P="$P,20:toca:UnicaLista,$(escribe 20.5 0.12 grande),21.8:toca:Unica:Ver"
  P="$P,23.5:toca:UnicaPestana0,25:toca:UnicaLista,$(escribe 25.5 0.12 rocola_spotify_a),27.8:13,29.5:toca:EditorMuestra,31.2:toca:ConfirmaSi,33.5:27"
  P="$P,34.5:toca:Unica:Archivo nuevo,$(escribe 35.5 0.12 rocola_genius.txt),39:13,$(escribe 40.5 0.12 "$GENIUS_PRUEBA"),43.8:17+83,46.5:27"
  P="$P,47.5:toca:UnicaLista,$(escribe 48 0.12 notas),49.5:toca:Unica:Renombrar,50.8:8,51:8,51.2:8,51.4:8,$(escribe 51.7 0.12 2.txt),52.8:13"
  P="$P,54:toca:Unica:Borrar,56:toca:ConfirmaSi"
  # la papelera: notas2.txt, devolver. 0_bajado.txt y la llave, a la papelera
  P="$P,58.5:toca:UnicaPestana2,60.5:toca:UnicaLista,61:36,61.5:toca:Unica:Devolver a su sitio"
  P="$P,64:toca:UnicaPestana0,65.5:toca:UnicaLista,$(escribe 66 0.12 0_bajado),67.5:toca:Unica:Borrar,69:toca:ConfirmaSi"
  P="$P,70.5:toca:UnicaLista,$(escribe 71 0.12 0_token),72.5:toca:Unica:Borrar,74:toca:ConfirmaSi"
  # la papelera con las dos: ver la llave (tapada, sin «Mostrar»); vaciar: primero «No» (Intro con el foco en No), luego «Sí»
  P="$P,76:toca:UnicaPestana2,78:toca:UnicaLista,$(escribe 78.5 0.12 0_token),80:toca:Unica:Ver,82.5:27,83.5:toca:Unica:Vaciar la papelera,85.5:13,87:toca:Unica:Vaciar la papelera,88.5:toca:ConfirmaSi,91.5:27"
  abre archivos "$d" "$P" "7:archivos-datos,10.2:archivos-usb,15:archivos-copiada,23:archivos-grande,29:llave-tapada,30.5:mostrar-confirma,32.5:llave-mostrada,38.5:nombre-nuevo,45:genius-guardada,55:borrar-confirma,57.5:archivos-borrado,59.5:papelera,62.8:papelera-devuelto,64.8:datos-con-bajados,70:bajado-tirado,77.5:papelera-llena,81.8:papelera-llave-tapada,84.5:vaciar-confirma,86:vaciar-no,90.5:papelera-vacia" \
    94 TERM ROCOLA_OS=archivos ROCOLA_ARCHIVOS_USB="$u"
  b="$d/rocola_os_bitacora.txt"
  si "sale con 0" test "$(cat $o/salio)" = 0
  CAPS="archivos-datos archivos-usb archivos-copiada archivos-grande llave-tapada mostrar-confirma llave-mostrada nombre-nuevo genius-guardada borrar-confirma archivos-borrado papelera papelera-devuelto datos-con-bajados bajado-tirado papelera-llena papelera-llave-tapada vaciar-confirma vaciar-no papelera-vacia"
  n=0; for x in $CAPS; do [ "$(medida $o/$x.png)" = 1024x768 ] && n=$((n + 1)); done
  si "las 20 capturas (1024x768): $n" test $n = 20
  si "copiada de la USB: rocola_spotify_api.txt igual y con permisos 0600 ($(modo $d/rocola_spotify_api.txt))" bash -c "cmp -s '$u/rocola_spotify_api.txt' '$d/rocola_spotify_api.txt' && [ \"\$(stat -c %a '$d/rocola_spotify_api.txt')\" = 600 ]"
  si "rocola_spotify.txt de la USB quedo como rocola_spotify_llave.txt (0600) y no piso la bitacora de Spotify" bash -c "cmp -s '$u/rocola_spotify.txt' '$d/rocola_spotify_llave.txt' && [ \"\$(stat -c %a '$d/rocola_spotify_llave.txt')\" = 600 ] && ! cmp -s '$u/rocola_spotify.txt' '$d/rocola_spotify.txt' 2>/dev/null"
  si "el grande (70 KB) no se abre y lo dice; nada se escribio en la USB" bash -c "[ \$(ls -A '$u' | wc -l) = 7 ] && cmp -s <(printf '%s' \"\$API_PRUEBA\") '$u/rocola_spotify_api.txt'"
  si "archivo nuevo escrito con el teclado (nombre y contenido) y Ctrl+S: rocola_genius.txt = «$GENIUS_PRUEBA» y 0600" bash -c "[ \"\$(cat '$d/rocola_genius.txt')\" = '$GENIUS_PRUEBA' ] && [ \"\$(stat -c %a '$d/rocola_genius.txt')\" = 600 ] && [ \"\$(tail -c 1 '$d/rocola_genius.txt' | od -An -c | tr -d ' ')\" = '\\n' ]"
  si "renombrado notas.txt -> notas2.txt, borrado con su confirmacion A LA PAPELERA y devuelto (igual, en su sitio)" bash -c "[ ! -e '$d/notas.txt' ] && cmp -s '$d/notas2.txt' <(printf 'hola\r\nmundo\r\n') && grep -qF 'renombrado: notas.txt -> notas2.txt' '$b' && grep -qF 'a la papelera: notas2.txt' '$b' && grep -qF 'devuelto de la papelera: notas2.txt' '$b'"
  si "dos a la papelera: 0_bajado.txt y la llave (ya no estan en los datos)" bash -c "[ ! -e '$d/0_bajado.txt' ] && [ ! -e '$d/0_token_bajado.txt' ] && grep -qF 'a la papelera: 0_bajado.txt' '$b' && grep -qF 'a la papelera: 0_token_bajado.txt' '$b'"
  si "vaciar: con «No» no se vacia; con «Sí» si (una sola vez: 2 cosas) y la papelera queda vacia" bash -c "[ \$(grep -c 'papelera vaciada' '$b') = 1 ] && grep -qF 'papelera vaciada: 2' '$b' && [ -z \"\$(ls -A '$d/papelera')\" ]"
  si "la llave de la papelera se vio tapada: nunca «a la vista» (ni en la bitacora)" bash -c "! grep -qF 'llave a la vista: token_bajado.txt' '$b'"
  si "lo de fuera, intacto (y el enlace de los datos que sale, sin tocar)" bash -c "[ \"\$(cat '$f/secreto.txt')\" = 'lo de fuera' ] && [ \$(ls -A '$f' | wc -l) = 1 ] && [ -L '$d/fuga' ]"
  si "la bitacora: copias, la llave a la vista, lo guardado (sin lo de dentro)" bash -c "grep -qF 'copiado de la USB a los datos: rocola_spotify_api.txt (llave, 0600)' '$b' && grep -qF 'copiado de la USB a los datos: rocola_spotify_llave.txt (llave, 0600)' '$b' && grep -qF 'llave a la vista: rocola_spotify_api.txt' '$b' && grep -qF 'guardado: rocola_genius.txt (llave, 0600)' '$b'"
  si "NINGUNA llave en las bitacoras, rocola_error.txt ni la salida (ni la de la API, ni la de Soloist, ni la de Genius)" bash -c "! grep -rqE 'SECRETODEPRUEBA|IDDEPRUEBA|LLAVEDESOLOIST|GENIUS-prueba|TOKENBAJADO' '$d'/rocola_os_bitacora.txt '$d'/rocola_error.txt '$o/salida.txt'"
  si "rocola_error.txt sin fallos de Rocola OS" nocontiene "$d/rocola_error.txt" "Rocola OS"
  for x in $CAPS; do guarda_captura "$o/$x.png" "$x.png"; done
fi

# ------------------------------------------------------------------ sin ROCOLA_OS: nada
if [[ " $partes " == *" sin "* ]]; then
  echo "== sin (sin ROCOLA_OS: Ctrl+F4 ya no abre nada y la ventana unica no toca los archivos de la rocola; ni las USB)"
  d=$(datos sin); u=$(usb sin); o="$W/sin"; mkdir -p "$o"
  abre sin "$d" "6:17+115,7:17+114,9:toca:UnicaPestana1,11:toca:UnicaPestana2,13:27" "10:sin-ctrlf4" 15 TERM ROCOLA_ARCHIVOS_USB="$u"
  si "sale con 0" test "$(cat $o/salio)" = 0
  si "nada de los archivos en la bitacora (desde el 28-11-2026 el sonido la escribe tambien sin ROCOLA_OS)" bash -c "! grep -qF '[archivos]' '$d/rocola_os_bitacora.txt' 2>/dev/null"
fi

echo "== $bien bien, $mal mal"
[ "$mal" = 0 ]
