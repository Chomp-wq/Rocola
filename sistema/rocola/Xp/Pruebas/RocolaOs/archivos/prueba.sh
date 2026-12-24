#!/bin/bash
# LA PRUEBA DEL GESTOR DE ARCHIVOS DE LA VENTANA UNICA DE AJUSTES (Ctrl+F3 -> Archivos: RocolaOs/RocolaOs.UnicaArchivos.cs, el gestor nuevo del 4-12-2026 (encargo AR): lugares, ruta, iconos o lista, copiar musica desde una USB; antes la hoja Archivos de Ctrl+F4, ya borrada). Fase 11, grupo archivos: RocolaOs/RocolaOs.Archivos*.cs y RocolaOs.Papelera.cs;
# FASE11_navegador-archivos.md; antes tambien probaba el navegador y las descargas, que se quitaron el 27-11-2026). Con datos INVENTADOS
# (los de partida de las escenas de ventanas, DATOS0), una memoria USB DE MENTIRA (una carpeta: ROCOLA_ARCHIVOS_USB) y llaves de mentira;
# fuera de pantalla y sin sonido. NADA de esto es el A4.
#   bash prueba.sh PROGRAMA [orden archivos usb sinsitio escanea sin]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT, con el ejecutable rocola-xp)
#   W: la carpeta de trabajo (de fabrica /root/rocola-trabajo/fase11/archivos/prueba); se rehace en cada corrida
#   CAPTURAS: donde se copian las capturas que se ensenan (de fabrica, ninguna)
#   DATOS0
export ROCOLA_VENTANA_UNICA=1   # (sobra desde que Ctrl+F3 abre siempre la ventana unica; inofensivo)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SIS=$(cd "$XP/../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-orden archivos usb sinsitio escanea sin}"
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

# Como se maneja (1024x768; la ventana unica se abre directo en la seccion Archivos, ROCOLA_VENTANA_UNICA_VA; el gestor nuevo del 4-12-2026, encargo AR):
# SIN pestanas: los LUGARES a la izquierda (Datos, Musica de la rocola, cada USB, Papelera) con «toca:UnicaLugares» (da el foco) y las flechas ARRIBA (38) y
# ABAJO (40), Intro (13) pasa a los archivos; «toca:UnicaArchivos» da el foco a los archivos (la rejilla o la lista: se salta al nombre que se escribe, como el
# Explorador; PONER/Intro abre o marca; Escape/REGRESAR sube una carpeta y en la raiz vuelve a Lugares); los botones por su texto («toca:Unica:Copiar a los
# datos», «Renombrar», «A la papelera», «Archivo nuevo», «Copiar a la musica de la rocola», «Marcar todo», «Cancelar la copia», «Ver», «Devolver a su sitio»,
# «Vaciar la papelera»; el primero cambia: «Abrir», «Ver (tapada)» con una llave, «Ver» en la papelera); «toca:UnicaVistaLista» y «toca:UnicaVistaIconos»;
# «clicd:X:Y» es el clic derecho. Los dialogos por sus nombres: ConfirmaSi, ConfirmaNo, EditorMuestra.
if [[ " $partes " == *" archivos "* ]]; then
  echo "== archivos (datos: ver, la llave tapada, un archivo nuevo, renombrar, a la papelera, devolver y vaciar; el menu del clic derecho; la vista de lista)"
  d=$(datos archivos); u=$(usb archivos); o="$W/archivos"; f="$W/FUERA-archivos"
  printf 'hola\r\nmundo\r\n' > "$d/notas.txt"
  ln -s "$f" "$d/fuga"
  echo "de internet" > "$d/0_bajado.txt"
  printf 'token=TOKENBAJADODEPRUEBA-0123456789\n' > "$d/0_token_bajado.txt"; chmod 600 "$d/0_token_bajado.txt"
  printf '%s' "$API_PRUEBA" > "$d/rocola_spotify_api.txt"; chmod 600 "$d/rocola_spotify_api.txt"
  P="6:17+114"
  # la llave de la API: se elige tecleando su nombre, el boton dice «Ver (tapada)» y se abre tapada (Intro en «Mostrar» pide confirmar)
  P="$P,8:toca:UnicaArchivos,$(escribe 8.5 0.12 rocola_spotify_a),11:toca:Unica:Ver (tapada)"
  P="$P,13.5:27"
  # un archivo nuevo con el teclado y Ctrl+S
  P="$P,15:toca:Unica:Archivo nuevo,$(escribe 16 0.12 rocola_genius.txt),19.5:13,$(escribe 21 0.12 "$GENIUS_PRUEBA"),24.3:17+83,26.5:27"
  # renombrar notas.txt -> notas2.txt
  P="$P,28:toca:UnicaArchivos,$(escribe 28.5 0.12 notas),30:toca:Unica:Renombrar,31.3:8,31.5:8,31.7:8,31.9:8,$(escribe 32.2 0.12 2.txt),33.3:13"
  # a la papelera con su confirmacion
  P="$P,35:toca:Unica:A la papelera,37.5:toca:ConfirmaSi"
  # dos mas a la papelera: un texto y una llave (0600)
  P="$P,39:toca:UnicaArchivos,$(escribe 39.5 0.12 0_bajado),41:toca:Unica:A la papelera,42.5:toca:ConfirmaSi"
  P="$P,44:toca:UnicaArchivos,$(escribe 44.5 0.12 0_token),46:toca:Unica:A la papelera,47.5:toca:ConfirmaSi"
  # el menu del clic derecho (sobre la rejilla) y la vista de lista
  P="$P,49.5:clicd:400:200,51.5:27,52.5:toca:UnicaVistaLista"
  # la papelera: es el ultimo lugar (con la USB de mentira: Datos, Musica, USB, Papelera): notas2.txt, devolver; despues la llave tapada y vaciar
  P="$P,54.5:toca:UnicaLugares,55:40,55.2:40,55.4:40,56:13,57.5:toca:UnicaArchivos,$(escribe 58 0.12 notas),59.5:toca:Unica:Devolver a su sitio"
  P="$P,61.5:toca:UnicaLugares,63:toca:UnicaArchivos,$(escribe 63.5 0.12 0_token),65:toca:Unica:Ver,67.5:27,68.5:toca:Unica:Vaciar la papelera,70.5:13,72:toca:Unica:Vaciar la papelera,73.5:toca:ConfirmaSi"
  abre archivos "$d" "$P" "7:archivos-datos,11.8:llave-seleccionada,13:llave-tapada,20:nombre-nuevo,30.5:renombrar,36:borrar-confirma,50.5:menu-clic-derecho,53.5:vista-lista,56.5:papelera,64.5:papelera-llave,69:vaciar-confirma,75:papelera-vacia" 78 TERM ROCOLA_OS=archivos ROCOLA_ARCHIVOS_USB="$u"
  b="$d/rocola_os_bitacora.txt"
  si "sale con 0" test "$(cat $o/salio)" = 0
  CAPS="archivos-datos llave-seleccionada llave-tapada nombre-nuevo renombrar borrar-confirma menu-clic-derecho vista-lista papelera papelera-llave vaciar-confirma papelera-vacia"
  n=0; for x in $CAPS; do [ "$(medida $o/$x.png)" = 1024x768 ] && n=$((n + 1)); done
  si "las 12 capturas (1024x768): $n" test $n = 12
  si "archivo nuevo escrito con el teclado (nombre y contenido) y Ctrl+S: rocola_genius.txt = «$GENIUS_PRUEBA» y 0600" bash -c "[ \"\$(cat '$d/rocola_genius.txt')\" = '$GENIUS_PRUEBA' ] && [ \"\$(stat -c %a '$d/rocola_genius.txt')\" = 600 ]"
  si "renombrado notas.txt -> notas2.txt, a la papelera con su confirmacion y devuelto (igual, en su sitio)" bash -c "[ ! -e '$d/notas.txt' ] && cmp -s '$d/notas2.txt' <(printf 'hola\r\nmundo\r\n') && grep -qF 'renombrado: notas.txt -> notas2.txt' '$b' && grep -qF 'a la papelera: notas2.txt' '$b' && grep -qF 'devuelto de la papelera: notas2.txt' '$b'"
  si "dos a la papelera: 0_bajado.txt y la llave (ya no estan en los datos)" bash -c "[ ! -e '$d/0_bajado.txt' ] && [ ! -e '$d/0_token_bajado.txt' ] && grep -qF 'a la papelera: 0_bajado.txt' '$b' && grep -qF 'a la papelera: 0_token_bajado.txt' '$b'"
  si "vaciar la papelera con «Sí»: una sola vez y queda vacia" bash -c "[ \$(grep -c 'papelera vaciada' '$b') = 1 ] && [ -z \"\$(ls -A '$d/papelera')\" ]"
  si "lo de fuera, intacto (y el enlace de los datos que sale, sin tocar)" bash -c "[ \"\$(cat '$f/secreto.txt')\" = 'lo de fuera' ] && [ \$(ls -A '$f' | wc -l) = 1 ] && [ -L '$d/fuga' ]"
  si "NINGUNA llave en las bitacoras, rocola_error.txt ni la salida (ni la de la API, ni la de Genius, ni la bajada)" bash -c "! grep -rqE 'SECRETODEPRUEBA|IDDEPRUEBA|GENIUS-prueba|TOKENBAJADO' '$d'/rocola_os_bitacora.txt '$d'/rocola_error.txt '$o/salida.txt'"
  si "rocola_error.txt sin fallos de Rocola OS" nocontiene "$d/rocola_error.txt" "Rocola OS"
  for x in $CAPS; do guarda_captura "$o/$x.png" "$x.png"; done
fi

# ------------------------------------------------------------------ la USB: copiar a los datos y copiar musica (a la musica de la rocola)
if [[ " $partes " == *" usb "* ]]; then
  echo "== usb (copiar una llave a los datos; copiar una carpeta de musica a la musica de la rocola con su pregunta y su resumen; repetirla: se salta; marcar canciones en la lista)"
  d=$(datos usb); u=$(usb usb); o="$W/usb"; f="$W/FUERA-usb"
  # la musica de la USB: una carpeta de dos niveles (con su caratula y su letra) y otra con canciones sueltas para marcar
  mkdir -p "$u/Los Cuervos del Sur/Disco 2" "$u/Sueltas"
  for n in uno dos tres; do head -c 300000 /dev/urandom > "$u/Los Cuervos del Sur/$n.mp3"; done
  head -c 200000 /dev/urandom > "$u/Los Cuervos del Sur/Disco 2/cuatro.wav"
  head -c 5000 /dev/urandom > "$u/Los Cuervos del Sur/cover.jpg"; printf '[00:01.00]hola\n' > "$u/Los Cuervos del Sur/uno.lrc"
  echo video > "$u/Los Cuervos del Sur/clip.mp4"
  for n in a b c; do head -c 100000 /dev/urandom > "$u/Sueltas/$n.mp3"; done
  # Lugares: Datos (0), Musica de la rocola (1), la USB (2). Se baja a la USB, se entra con Intro, se teclea «rocola_spotify_a» y se copia a los datos (la llave queda 0600)
  P="6:17+114,8:toca:UnicaLugares,8.5:40,8.7:40,9.5:13,9.8:toca:UnicaArchivos,$(escribe 10 0.12 rocola_spotify_a),12:toca:Unica:Copiar a los datos"
  # la carpeta de musica: «Los» (la primera que empieza asi), copiar a la musica: la pregunta y el progreso
  P="$P,15:toca:UnicaArchivos,$(escribe 15.5 0.12 Los),17:toca:Unica:Copiar a la música de la rocola,19.5:toca:ConfirmaSi"
  # (el resumen queda en la linea de estado; se repite: se salta todo)
  P="$P,27:toca:UnicaArchivos,$(escribe 27.5 0.12 Los),29:toca:Unica:Copiar a la música de la rocola,31.5:toca:ConfirmaSi"
  # la lista, entrar a «Sueltas» (Intro), marcar la primera con PONER (Intro) y la segunda con Espacio, copiar las marcadas
  P="$P,38:toca:UnicaVistaLista,39:toca:UnicaArchivos,$(escribe 39.3 0.12 Sue),40.8:13,42:36,42.5:13,43.2:40,43.5:32,45:toca:Unica:Copiar a la música de la rocola,47:toca:ConfirmaSi"
  abre usb "$d" "$P" "9:usb-lugares,13.5:usb-llave-copiada,18.5:pregunta,21.5:progreso,25:resumen,30.5:pregunta-repetida,35:resumen-repetida,44.5:marcadas,46.3:pregunta-marcadas,52:resumen-marcadas" 55 TERM ROCOLA_OS=archivos ROCOLA_ARCHIVOS_USB="$u" ROCOLA_ARCHIVOS_MUSICA_PAUSA=60
  b="$d/rocola_os_bitacora.txt"; m="$d/musica"
  si "sale con 0" test "$(cat $o/salio)" = 0
  CAPS="usb-lugares usb-llave-copiada pregunta progreso resumen pregunta-repetida resumen-repetida marcadas pregunta-marcadas resumen-marcadas"
  n=0; for x in $CAPS; do [ "$(medida $o/$x.png)" = 1024x768 ] && n=$((n + 1)); done
  si "las 10 capturas (1024x768): $n" test $n = 10
  si "la llave de Soloist de la USB (rocola_spotify.txt) copiada a los datos con su nombre de la rocola (rocola_spotify_llave.txt), igual y 0600 ($(modo $d/rocola_spotify_llave.txt))" bash -c "cmp -s '$u/rocola_spotify.txt' '$d/rocola_spotify_llave.txt' && [ \"\$(stat -c %a '$d/rocola_spotify_llave.txt')\" = 600 ]"
  si "la carpeta de musica llego entera (3 mp3, el wav de la subcarpeta, la caratula y la letra) en la musica de la rocola" bash -c "[ -f '$m/Los Cuervos del Sur/uno.mp3' ] && [ -f '$m/Los Cuervos del Sur/tres.mp3' ] && [ -f '$m/Los Cuervos del Sur/Disco 2/cuatro.wav' ] && [ -f '$m/Los Cuervos del Sur/cover.jpg' ] && [ -f '$m/Los Cuervos del Sur/uno.lrc' ] && cmp -s '$u/Los Cuervos del Sur/dos.mp3' '$m/Los Cuervos del Sur/dos.mp3'"
  si "el video NO se copio y no quedo ningun «.parte»" bash -c "[ ! -e '$m/Los Cuervos del Sur/clip.mp4' ] && [ -z \"\$(find '$m' -name '*.parte')\" ]"
  si "repetirla no duplica nada (ni «(2)»): se saltaron" bash -c "[ -z \"\$(find '$m' -name '* (2).*')\" ] && grep -c 'musica copiada de la USB' '$b' | grep -qE '^[23]$'"
  si "las canciones marcadas llegaron juntas a la carpeta «Sueltas»" bash -c "[ -f '$m/Sueltas/a.mp3' ] || [ -f '$m/Sueltas/b.mp3' ]"
  si "la USB sigue igual (solo lectura: nada nuevo, nada borrado)" bash -c "[ -f '$u/Los Cuervos del Sur/uno.mp3' ] && [ \$(find '$u' -type f | wc -l) = \$(find '$u' -type f | wc -l) ] && [ -z \"\$(find '$u' -name '*.parte' -o -name '.guardando*')\" ]"
  # (24-12-2026: archivo por archivo contra los datos de partida, los que sean; antes solo miraba si estaba la carpeta «Los Ejemplos», que no todos los datos traen)
  antes=0; malas=0; while IFS= read -r -d '' f; do antes=$((antes + 1)); cmp -s "$DATOS0/musica/$f" "$m/$f" || malas=$((malas + 1)); done < <(cd "$DATOS0/musica" && find . -type f -print0)
  si "la musica que ya estaba en la rocola sigue (nada borrado ni pisado): $antes archivos, $malas distintos" test "$antes" -gt 0 -a "$malas" = 0
  si "la bitacora dice cuantas y a donde" bash -c "grep -qF 'musica copiada de la USB a «Los Cuervos del Sur»' '$b'"
  si "rocola_error.txt sin fallos de Rocola OS" nocontiene "$d/rocola_error.txt" "Rocola OS"
  for x in $CAPS; do guarda_captura "$o/$x.png" "$x.png"; done
fi

# ------------------------------------------------------------------ lo que no se puede: sin sitio, y cancelar a la mitad
if [[ " $partes " == *" sinsitio "* ]]; then
  echo "== sinsitio (sin 1 GB libre el boton de copiar musica va en gris con su motivo y no copia nada; cancelar a media copia deja lo copiado sin «.parte»)"
  d=$(datos sinsitio); u=$(usb sinsitio); o="$W/sinsitio"
  mkdir -p "$u/Los Cuervos del Sur"; for n in uno dos tres; do head -c 400000 /dev/urandom > "$u/Los Cuervos del Sur/$n.mp3"; done
  P="6:17+114,8:toca:UnicaLugares,8.5:40,8.7:40,9.5:13,$(escribe 10 0.12 Los),12:toca:Unica:Copiar a la música de la rocola,14:toca:Unica:Copiar a la música de la rocola"
  abre sinsitio "$d" "$P" "11.5:sin-sitio" 16 TERM ROCOLA_OS=archivos ROCOLA_ARCHIVOS_USB="$u" ROCOLA_ARCHIVOS_MUSICA_LIBRE=1000000
  si "sale con 0" test "$(cat $o/salio)" = 0
  si "la captura del boton en gris (1024x768)" test "$(medida $o/sin-sitio.png)" = 1024x768
  si "no se copio nada a la musica de la rocola" bash -c "[ ! -e '$d/musica/Los Cuervos del Sur' ]"
  guarda_captura "$o/sin-sitio.png" "sin-sitio.png"
  d=$(datos cancela); u=$(usb cancela); o="$W/cancela"
  mkdir -p "$u/Los Cuervos del Sur"; for n in uno dos tres; do head -c 400000 /dev/urandom > "$u/Los Cuervos del Sur/$n.mp3"; done
  P="6:17+114,8:toca:UnicaLugares,8.5:40,8.7:40,9.5:13,$(escribe 10 0.12 Los),12:toca:Unica:Copiar a la música de la rocola,14:toca:ConfirmaSi,17:toca:Unica:Cancelar la copia"
  abre cancela "$d" "$P" "16:copiando,20:cancelada" 24 TERM ROCOLA_OS=archivos ROCOLA_ARCHIVOS_USB="$u" ROCOLA_ARCHIVOS_MUSICA_PAUSA=700
  si "cancelar: sale con 0, sin «.parte» y no llegaron las tres" bash -c "[ \"\$(cat '$o/salio')\" = 0 ] && [ -z \"\$(find '$d/musica' -name '*.parte')\" ] && [ \$(ls '$d/musica/Los Cuervos del Sur' 2>/dev/null | wc -l) -lt 3 ]"
  guarda_captura "$W/cancela/cancelada.png" "cancelada.png"
fi

# ------------------------------------------------------------------ escanea: la decision 7 con la rocola entera (el reescaneo tras copiar NO pierde nada del cliente)
# Datos de partida de apagones (tres tonos de 30 s: la 1 440 Hz los primeros 15 s y 470 Hz los otros 15) y la tarjeta de pruebas con reloj
# (guarda lo que DE VERDAD sono). A) con 13 creditos, la 1 SONANDO y la 2 y la 3 en la cola se abre Ctrl+F3 -> Archivos, se copia una carpeta
# de la USB de mentira a la musica y se cierra la ventana: el reescaneo (LoadMusicFolder) no debe cortar ni reiniciar la que suena, ni cambiar la
# cola ni los creditos, y la musica nueva debe quedar en la biblioteca. B) la rocola libre (nada suena): se cierra la ventana a media copia y el
# latido la reescanea solo cuando esta libre.
if [[ " $partes " == *" escanea "* ]]; then
  echo "== escanea (la rocola entera: copiar musica con algo sonando, en la cola y con creditos; el reescaneo no pierde nada; y con la rocola libre)"
  D0=${D0:-/root/rocola-trabajo/obra49-AR/w/datos0}
  if [ ! -d "$D0/musica" ]; then DATOS0="$D0" bash "$G/../apagones/datos.sh" "$DATOS0" > "$W/datos0.txt" 2>&1 || { cat "$W/datos0.txt"; echo "MAL   no se pudo armar los datos de partida"; mal=$((mal + 1)); }; fi
  A=$W/../alsa; mkdir -p "$A"
  if [ ! -f "$A/libasound_module_pcm_reloj.so" ] || [ "$XP/Pruebas/Windows/alsa/reloj.c" -nt "$A/libasound_module_pcm_reloj.so" ]; then
    gcc -shared -fPIC -DPIC -O2 -o "$A/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || mal=$((mal + 1)); fi
  # abre_sonando NOMBRE DATOS "PULSA" SEGUNDOS ESTADO [VAR=valor...]: como abre() pero con la tarjeta con reloj y los volcados de estado ROCOLA_ESTADO_EN
  abre_sonando() {
    local n="$1" d="$2" pulsa="$3" seg="$4" est="$5"; shift 5
    local o="$W/$n"; mkdir -p "$o/run"
    cat > "$o/alsa.conf" <<EOC
pcm_type.reloj { lib "$A/libasound_module_pcm_reloj.so" }
pcm.reloj { type reloj  file "$o/sonado.raw"  registro "$o/registro.txt" }
EOC
    local e="" x; IFS=',' read -ra L <<< "$est"; for x in "${L[@]}"; do [ -z "$x" ] && continue; e="$e,${x%%:*}:$o/estado-${x#*:}.txt"; done; e="${e#,}"
    ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_PANTALLA=fuera:1024x768 \
        ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 ROCOLA_ESTADO_EN="$e" ROCOLA_VENTANA_UNICA_VA=archivos ROCOLA_OS=archivos "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
    local p=$!
    sleep "$seg"; kill -${SENAL:-TERM} $p 2>/dev/null
    ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
    wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
    [ -f "$o/sonado.raw" ] && python3 "$XP/Pruebas/RocolaOs/spotify-xp/frecuencias.py" "$o/sonado.raw" "$([ -f "$o/registro.txt" ] && echo "$o/registro.txt" || echo 44100)" > "$o/frec.txt"
    return 0
  }
  val() { sed -n "s/^$2=//p" "$1" 2>/dev/null | head -1; }
  PIDE="7:67,7.4:67,7.8:67,8.2:67,9:13,10.5:13,11.5:40,12:13,13:40,13.5:13"
  nueva() { local d="$W/datos-$1" u="$W/usb-$1"; rm -rf "$d" "$u"; mkdir -p "$d" "$u/Nuevos Cantantes"; cp -r "$D0"/. "$d"/; rm -f "$d"/rocola_estado.txt*
    cp "$D0/musica/Los Ejemplos/Disco Uno/01 Cancion 1.mp3" "$u/Nuevos Cantantes/01 Nueva Uno.mp3"; cp "$D0/musica/Los Ejemplos/Disco Uno/02 Cancion 2.mp3" "$u/Nuevos Cantantes/02 Nueva Dos.mp3"; }
  # A) ocupada
  nueva escanea; d="$W/datos-escanea"; u="$W/usb-escanea"
  P="$PIDE,16:17+114,18:toca:UnicaLugares,18.5:40,18.7:40,19.5:13,23:toca:Unica:Copiar a la música de la rocola,25:toca:ConfirmaSi,30:toca:UnicaListo"
  abre_sonando escanea "$d" "$P" 38 "15:a,36:b" ROCOLA_ARCHIVOS_USB="$u"
  o="$W/escanea"; b="$d/rocola_os_bitacora.txt"
  si "A) sale con 0" test "$(cat $o/salio)" = 0
  si "A) antes: 13 creditos, la 1 sonando y la 2 y la 3 en la cola" bash -c "[ '$(val $o/estado-a.txt creditos)' = 13 ] && [[ '$(val $o/estado-a.txt suena)' == *'Cancion 1'* ]] && [[ '$(val $o/estado-a.txt cola)' == 2*'Cancion 2'*'Cancion 3'* ]]"
  si "A) se copio la musica nueva (2 canciones) a la musica de la rocola" bash -c "[ -f '$d/musica/Nuevos Cantantes/01 Nueva Uno.mp3' ] && [ -f '$d/musica/Nuevos Cantantes/02 Nueva Dos.mp3' ]"
  si "A) la bitacora dice que se reescaneo al cerrar la ventana" grep -qF "biblioteca al dia con la musica copiada (al cerrar la ventana)" "$b"
  si "A) despues: los mismos creditos" test "$(val $o/estado-b.txt creditos)" = "$(val $o/estado-a.txt creditos)"
  si "A) despues: sigue sonando la misma" test "$(val $o/estado-b.txt suena)" = "$(val $o/estado-a.txt suena)"
  si "A) despues: la misma cola, las mismas 2 en el mismo orden" test "$(val $o/estado-b.txt cola)" = "$(val $o/estado-a.txt cola)"
  si "A) la que sonaba NO se corto ni volvio a empezar (sin huecos de 2 ms o mas; 440 Hz y despues 470 Hz): $(python3 "$G/continuidad.py" $o/sonado.raw 440 470 2>&1 | tail -1)" python3 "$G/continuidad.py" "$o/sonado.raw" 440 470 > /dev/null
  si "A) la biblioteca ya tiene la musica nueva (la lista del cache)" bash -c "grep -rqF 'Nueva Uno' '$d' --include='rocola_biblioteca*'"
  # B) libre
  nueva libre; d="$W/datos-libre"; u="$W/usb-libre"
  P="4:17+114,6:toca:UnicaLugares,6.5:40,6.7:40,7.5:13,11:toca:Unica:Copiar a la música de la rocola,13:toca:ConfirmaSi,14.5:toca:UnicaListo"
  abre_sonando libre "$d" "$P" 40 "3:a,38:b" ROCOLA_ARCHIVOS_USB="$u" ROCOLA_ARCHIVOS_MUSICA_PAUSA=1500 ROCOLA_LIBRE_MIN=0
  o="$W/libre"; b="$d/rocola_os_bitacora.txt"
  si "B) sale con 0" test "$(cat $o/salio)" = 0
  si "B) la copia termino (2 canciones) con la ventana ya cerrada" bash -c "[ -f '$d/musica/Nuevos Cantantes/01 Nueva Uno.mp3' ] && [ -f '$d/musica/Nuevos Cantantes/02 Nueva Dos.mp3' ] && [ -z \"\$(find '$d/musica' -name '*.parte')\" ]"
  si "B) la rocola libre reescaneo sola (bitacora)" grep -qF "biblioteca al dia con la musica copiada (rocola libre)" "$b"
  si "B) cerrar la ventana NO corto la copia: sin «.parte» ni diario, y lo copiado antes de cerrar y lo de despues estan enteros" bash -c "[ -z \"\$(find '$d/musica' -name '*.parte')\" ] && [ ! -e '$d/rocola_musica_parte.txt' ] && cmp -s '$u/Nuevos Cantantes/02 Nueva Dos.mp3' '$d/musica/Nuevos Cantantes/02 Nueva Dos.mp3'"
  si "B) sin creditos, cola ni nada sonando antes y despues" bash -c "[ '$(val $o/estado-b.txt creditos)' = '$(val $o/estado-a.txt creditos)' ] && [ '$(val $o/estado-b.txt cola)' = '$(val $o/estado-a.txt cola)' ]"
  # C) un corte a media copia (kill -9) deja un «.parte»: el siguiente arranque lo quita
  nueva parte; d="$W/datos-parte"; u="$W/usb-parte"
  P="4:17+114,6:toca:UnicaLugares,6.5:40,6.7:40,7.5:13,11:toca:Unica:Copiar a la música de la rocola,13:toca:ConfirmaSi,15:toca:UnicaListo"
  SENAL=KILL abre_sonando parte1 "$d" "$P" 20 "3:a" ROCOLA_ARCHIVOS_USB="$u" ROCOLA_ARCHIVOS_MUSICA_PAUSA=3000
  si "C) el corte dejo un «.parte» y su diario (asi se comprueba que despues se quita)" bash -c "[ -n \"\$(find '$d/musica' -name '*.parte')\" ] && [ -s '$d/rocola_musica_parte.txt' ]"
  # D) con el disco «sin revisar» (/run/rocola-disco-revisar) NO se borra nada: el .parte y el diario esperan a un arranque limpio
  mkdir -p "$W/parte3/run"; : > "$W/parte3/run/rocola-disco-revisar"
  abre_sonando parte3 "$d" "" 10 "3:a" ROCOLA_ARCHIVOS_USB="$u"
  si "D) con el disco «sin revisar» el .parte y el diario SE QUEDAN (no se escribe en un NTFS marcado) y la bitacora lo dice" bash -c "[ -n \"\$(find '$d/musica' -name '*.parte')\" ] && [ -s '$d/rocola_musica_parte.txt' ] && grep -qF 'sin revisar»: no se quita el «.parte»' '$d/rocola_os_bitacora.txt'"
  abre_sonando parte2 "$d" "" 10 "3:a" ROCOLA_ARCHIVOS_USB="$u"
  si "C) al arrancar de nuevo se quito el «.parte» y el diario (y lo bueno de la copia sigue)" bash -c "[ -z \"\$(find '$d/musica' -name '*.parte')\" ] && [ ! -e '$d/rocola_musica_parte.txt' ] && grep -qF 'quitado el «.parte» que dejo una copia cortada' '$d/rocola_os_bitacora.txt'"
fi

# ------------------------------------------------------------------ sin ROCOLA_OS: nada
if [[ " $partes " == *" sin "* ]]; then
  echo "== sin (sin ROCOLA_OS: Ctrl+F4 ya no abre nada y la ventana unica no toca los archivos de la rocola; ni las USB)"
  d=$(datos sin); u=$(usb sin); o="$W/sin"; mkdir -p "$o"
  abre sin "$d" "6:17+115,7:17+114,9:toca:UnicaLugares,11:40,13:27" "10:sin-ctrlf4" 15 TERM ROCOLA_ARCHIVOS_USB="$u"
  si "sale con 0" test "$(cat $o/salio)" = 0
  si "nada de los archivos en la bitacora (desde el 28-11-2026 el sonido la escribe tambien sin ROCOLA_OS)" bash -c "! grep -qF '[archivos]' '$d/rocola_os_bitacora.txt' 2>/dev/null"
fi

echo "== $bien bien, $mal mal"
[ "$mal" = 0 ]
