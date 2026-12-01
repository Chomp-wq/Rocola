#!/bin/bash
# LA PRUEBA DEL CIELO Y DEL VIDRIO DE LA VENTANA UNICA DE AJUSTES (Ctrl+F3 -> Cielo y Pantalla: RocolaOs/RocolaOs.UnicaCielo.cs y RocolaOs.UnicaPantalla.cs; antes la
# hoja Imagen de Ctrl+F4, ya borrada; 27-11-2026; RocolaOs/RocolaOs.VentanaImagen.cs y RocolaOs.VentanaImagenFechas.cs;
# FASE11_hoja-imagen.md). Con datos INVENTADOS (los de partida de las escenas de ventanas, DATOS0), fuera de pantalla (1024x768) y sin sonido.
# NADA de esto es el A4.
#   bash prueba.sh PROGRAMA [orden interruptores ver raton tecla fechas coordenadas sin]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT, con el ejecutable rocola-xp)
#   W (de fabrica /root/rocola-trabajo/fase11/imagen/prueba), DATOS0, CAPTURAS (donde se copian las capturas que se ensenan)
# Las cuatro funciones del cielo vienen encendidas de fabrica (27-11-2026): la escena «interruptores» las parte de APAGADAS a mano (rocola_os.txt); las demas las
# encienden en rocola_os.txt para que el cielo vivo ande y se pueda «Ver como se veria».
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
export ROCOLA_VENTANA_UNICA=1   # (sobra desde que Ctrl+F3 abre siempre la ventana unica; inofensivo)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-orden interruptores ver raton tecla fechas coordenadas sin}"
W=${W:-/root/rocola-trabajo/fase11/imagen/prueba}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
CAPTURAS=${CAPTURAS:-}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "${W:?}"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
nocontiene() { ! grep -qF -- "$2" "$1" 2>/dev/null; }
medida() { python3 -c "import struct,sys; d=open(sys.argv[1],'rb').read(24); print('%dx%d' % struct.unpack('>II', d[16:24]))" "$1" 2>/dev/null; }
export -f medida
guarda_captura() { [ -n "$CAPTURAS" ] && [ -f "$1" ] && { mkdir -p "$CAPTURAS"; cp "$1" "$CAPTURAS/$2"; }; return 0; }
escribe() { python3 "$G/../archivos/teclas.py" "$@"; }

# (la moneda en la «Q»: la «C» de DATOS0 se comeria letras de lo que se escribe, y la «5» una cifra de la fecha)
datos() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$DATOS0"/. "$d"/; printf 'spotify=0\n%b' "${2:-}" > "$d/rocola_os.txt"; sed -i 's/^moneda=.*/moneda=81/' "$d/rocola_teclas.txt"; echo "$d"; }
abre() {
  local n="$1" d="$2" pulsa="$3" caps="$4" seg="$5" sen="$6"; shift 6
  local o="$W/$n"; mkdir -p "$o/run"
  local c=""; IFS=',' read -ra L <<< "$caps"
  for x in "${L[@]}"; do [ -z "$x" ] && continue; c="$c,${x%%:*}:$o/${x#*:}.png"; done; c="${c#,}"
  ( cd "$d" && exec env ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=null ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA="$c" \
      ROCOLA_CAPTURA_SALE=0 ROCOLA_TRAZA_VENTANAS="$o/traza.txt" ROCOLA_VENTANA_UNICA_VA="${VA:-cielo}" "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$!
  if [ "$sen" != NADA ]; then sleep "$seg"; kill -"$sen" $p 2>/dev/null; fi
  ( sleep $((seg + 40)); kill -KILL $p 2>/dev/null ) & local v=$!
  wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
}
# Como se maneja (1024x768): la ventana unica se abre directo en una seccion o pestana (ROCOLA_VENTANA_UNICA_VA: «cielo» = Cielo > Dia y noche, «cielo#2» = Clima y fiestas,
# «cielo#4» = Probar, «pantalla» = Pantalla), con Ctrl+F3 (17+114), y los mandos se tocan por su NOMBRE: «toca:Unica:<mando>» (un interruptor, un deslizador o un boton),
# «toca:Unica:<eleccion>:<N>» (una opcion), «toca:Unica:lista:<N>» (un renglon visible de una lista), «toca:UnicaSeccion:<id>», «toca:UnicaVolver» (‹ Cielo). Un deslizador:
# se toca (queda con el foco) y se mueve con Inicio (36), Fin (35) y las flechas (37, 39: un paso cada una). El nombre que no esta a la vista o esta en gris NO se toca
# (la salida dice «ROCOLA_PULSA toca: no hay una pieza «...» a la vista»): asi se comprueba un mando en gris.
IMAGEN="6:17+114"
TODO=$'cielo=1\nfiestas=1\nclima=1\nvidrio=1\n'
veces() { python3 -c "import sys; t,p,n,vk=float(sys.argv[1]),float(sys.argv[2]),int(sys.argv[3]),sys.argv[4]; print(','.join('%.2f:%s' % (t+i*p, vk) for i in range(n)))" "$@"; }

if [[ " $partes " == *" orden "* ]]; then
  echo "== orden (las fechas propias: leer, agregar y quitar renglones sin tocar lo demas; --prueba-imagen)"
  mkdir -p "$W/orden"
  env ROCOLA_PANTALLA=fuera:64x64 ROCOLA_DATOS="$W/orden/datos" timeout 60 "${RX[@]}" --prueba-imagen 2>&1 | grep -v '^Pantalla: ' > "$W/orden.txt"
  r=${PIPESTATUS[0]}
  sed 's/^/   /' "$W/orden.txt"
  si "--prueba-imagen sale con 0 ($(tail -1 "$W/orden.txt"))" test "$r" = 0
fi

if [[ " $partes " == *" interruptores "* ]]; then
  echo "== interruptores (las cuatro funciones puestas en 0 a mano: la ventana las enciende; una idea en gris no se toca ni se guarda; la ciudad; el vidrio)"
  d=$(datos interruptores 'cielo=0\nfiestas=0\nclima=0\nvidrio=0\n')   # (de fabrica vienen encendidas desde el 27-11-2026: aqui se parten de 0 a mano)
  # (sol en gris: «El sol cruza el cielo» con «Cielo vivo» apagado; Cielo vivo; una idea apagada y encendida -Nubes pintadas-, con una copia de rocola_os.txt entre las
  # dos; la ciudad: «De la lista…», «Elegir la ciudad…» y su 3.er renglon; ‹ Cielo; Pantalla; «Vidrio que desenfoca»; se guarda al cerrar)
  P="$IMAGEN,9.4:toca:Unica:El sol cruza el cielo,9.8:toca:Unica:Cielo vivo,11:toca:Unica:Nubes pintadas,12.4:toca:Unica:Nubes pintadas,13.4:toca:Unica:Ciudad:1,14.4:toca:Unica:Elegir la ciudad…,15.4:toca:Unica:lista:2,16.4:toca:UnicaVolver,17.2:toca:UnicaSeccion:pantalla,18.4:toca:Unica:Vidrio que desenfoca,20.4:27"
  ( sleep 11.7; cp "$d/rocola_os.txt" "$W/interruptores-nubes0.txt" 2>/dev/null ) &
  abre interruptores "$d" "$P" "9.2:imagen-dia-apagado,13:imagen-dia-encendido,17.9:imagen-vidrio,19.6:imagen-vidrio-encendido" 22 TERM ROCOLA_OS=1 ROCOLA_EQUIPO_HOLGADO=0   # (30-11-2026, A10) el equipo corto: lo de fabrica del vidrio no depende de los nucleos de esta maquina
  wait
  o="$W/interruptores"
  si "sale con 0" test "$(cat $o/salio)" = 0
  si "una idea en gris (el sol, con «Cielo vivo» apagado) no se deja tocar (no hay pieza a la vista) y no guarda nada" bash -c "grep -qF 'no hay una pieza «Unica:El sol cruza el cielo» a la vista' '$o/salida.txt' && ! grep -q '^sol=' '$d/rocola_os.txt'"
  si "el interruptor de la funcion «Cielo vivo»: cielo=1 guardado" grep -qx 'cielo=1' "$d/rocola_os.txt"
  si "una idea apagada y encendida (Nubes pintadas): en medio nubes=0 y al final nubes=1, no 0" bash -c "grep -qx 'nubes=0' '$W/interruptores-nubes0.txt' && grep -qx 'nubes=1' '$d/rocola_os.txt' && ! grep -qx 'nubes=0' '$d/rocola_os.txt'"
  si "la ciudad: «De la lista…» y el 3.er renglon de la hoja: ciudad_bar=3 guardado, y apuntado" bash -c "grep -qx 'ciudad_bar=3' '$d/rocola_os.txt' && grep -qF 'Cielo: ciudad_bar=3' '$d/rocola_os_bitacora.txt'"
  si "con las cuatro funciones en 0 al arrancar, el cielo no arranca: ni la marca de «una vez» (vidrio_luna_encendidos) ni luna_camino quedan escritos (se escriben al siguiente arranque con el cielo encendido: cielo-vidrio/fabrica.sh)" bash -c "! grep -q '^vidrio_luna_encendidos=' '$d/rocola_os.txt' && ! grep -q '^luna_camino=' '$d/rocola_os.txt'"
  # (el vidrio: «Vidrio que desenfoca» de la ventana unica escribe LAS CUATRO piezas -ficha, franja, lista y buscador- y la funcion; «Pastillas y filo» no se toco)
  si "el vidrio: «Vidrio que desenfoca» guarda vidrio=1 y las cuatro piezas (vidrio_ficha, vidrio_franja, vidrio_lista, vidrio_buscador = 1), y no toca las pastillas" bash -c "grep -qx 'vidrio=1' '$d/rocola_os.txt' && for k in vidrio_ficha vidrio_franja vidrio_lista vidrio_buscador; do grep -qx \"\$k=1\" '$d/rocola_os.txt' || exit 1; done; ! grep -q '^vidrio_pastillas=' '$d/rocola_os.txt'"
  si "ninguna otra clave se cambio sola (fiestas y clima sin guardar)" bash -c "! grep -qE '^(fiestas|clima)=1' '$d/rocola_os.txt'"
  si "la captura de la ventana mide 1024x768" bash -c "[ \"\$(medida $o/imagen-dia-encendido.png)\" = 1024x768 ]"
  si "rocola_error.txt sin fallos de Rocola OS" nocontiene "$d/rocola_error.txt" "Rocola OS"
  for f in imagen-dia-apagado imagen-dia-encendido imagen-vidrio imagen-vidrio-encendido; do guarda_captura "$o/$f.png" "$f.png"; done
fi

# (el boton de «Verlo» cambia de texto -«Elige algo que cambiar» al armar la hoja, «Verlo 30 segundos» despues- pero su nombre para ROCOLA_PULSA se queda con el primero)
# ver: Ver como se veria con la hora cambiada: se ve 30 s, vuelve solo y no guarda nada
if [[ " $partes " == *" ver "* ]]; then
  echo "== ver («Ver como se veria»: la hora de las 20:00, 30 s; no guarda nada)"
  d=$(datos ver "$TODO"); cp "$d/rocola_os.txt" "$W/ver-antes.txt"
  # Cielo > Probar (cielo#4): el deslizador «Hora» (de -1 = «Ahora» a 47 = 23:30, medias horas): Fin y siete flechas a la izquierda = 40 = 20:00; «Verlo 30 segundos»
  P="$IMAGEN,9:toca:Unica:Hora,9.3:35,$(veces 9.6 0.1 7 37),11:toca:Unica:Elige algo que cambiar"
  VA="cielo#4" abre ver "$d" "$P" "10.6:imagen-ver,14:imagen-ver-rocola" 48 TERM ROCOLA_OS=1 ROCOLA_CLIMA_YA=1
  b="$d/rocola_os_bitacora.txt"; o="$W/ver"
  si "sale con 0" test "$(cat $o/salio)" = 0
  si "la bitacora: ver como se veria a las 20:00 por 30 s, con la ventana cerrada para verlo" bash -c "grep -qE 'ver como se veria: [0-9-]+ 20:00 \(30 s\)' '$b' && grep -qF '[ventana-unica] Ctrl+F3 (la ventana unica) abierta' '$b'"
  si "se acaban los 30 s solos" bash -c "grep -qF 'ver como se veria: se acaban los 30 s' '$b'"
  si "los 30 s pasan de verdad (entre 28 y 33 s de la bitacora)" python3 - "$b" <<'E'
import sys,datetime
L=[l for l in open(sys.argv[1]) if '[cielo]' in l and 'ver como se veria' in l]
f=lambda l: datetime.datetime.strptime(l[:19],'%Y-%m-%d %H:%M:%S')
a=[f(l) for l in L if '(30 s)' in l]; z=[f(l) for l in L if 'se acaban' in l]
d=(z[-1]-a[-1]).total_seconds() if a and z else -1; print('   %.0f s' % d); sys.exit(0 if 28 <= d <= 33 else 1)
E
  # (1-12-2026) la marca vidrio_luna_encendidos=1 la escribe sola la funcion «cielo» al arrancar: no es un ajuste guardado por «ver como se veria»
  si "no se guardo nada: rocola_os.txt igual que antes (salvo la marca de «la luna y el vidrio, una vez»)" bash -c "grep -vx 'vidrio_luna_encendidos=1' '$d/rocola_os.txt' | cmp -s - <(grep -vx 'vidrio_luna_encendidos=1' '$W/ver-antes.txt')"
  si "la captura de la hoja y la de la rocola con lo elegido miden 1024x768" bash -c "[ \"\$(medida $o/imagen-ver.png)\" = 1024x768 ] && [ \"\$(medida $o/imagen-ver-rocola.png)\" = 1024x768 ]"
  si "rocola_error.txt sin fallos de Rocola OS" nocontiene "$d/rocola_error.txt" "Rocola OS"
  guarda_captura "$o/imagen-ver.png" "imagen-ver.png"; guarda_captura "$o/imagen-ver-rocola.png" "imagen-ver-rocola.png"
fi

# raton: el raton que solo se mueve NO quita «Ver como se veria» (repaso del 27-11-2026, g438); una tecla si
if [[ " $partes " == *" raton "* ]]; then
  echo "== raton (mover el raton tras «Verlo» no lo quita; 2 s de gracia tras ponerlo; una tecla despues si)"
  d=$(datos raton "$TODO")
  P="$IMAGEN,9:toca:Unica:Hora,9.3:35,$(veces 9.6 0.1 7 37),11:toca:Unica:Elige algo que cambiar,12:raton:700:400,14:raton:300:300,17:raton:620:500,20:raton:100:100,26:38"
  VA="cielo#4" abre raton "$d" "$P" "" 31 TERM ROCOLA_OS=1 ROCOLA_CLIMA_YA=1
  b="$d/rocola_os_bitacora.txt"; o="$W/raton"
  si "sale con 0" test "$(cat $o/salio)" = 0
  si "ver como se veria puesto (30 s)" bash -c "grep -qE 'ver como se veria: [0-9-]+ 20:00 \(30 s\)' '$b'"
  si "el raton que solo se mueve (4 veces, hasta el segundo 20) no lo quita: solo se quita con la tecla del 26, unos 15 s despues de ponerlo" python3 - "$b" <<'E2'
import sys,datetime
L=[l for l in open(sys.argv[1]) if '[cielo]' in l and 'ver como se veria' in l]
f=lambda l: datetime.datetime.strptime(l[:19],'%Y-%m-%d %H:%M:%S')
a=[f(l) for l in L if '(30 s)' in l]; z=[f(l) for l in L if 'se quita' in l]
d=(z[0]-a[0]).total_seconds() if a and z else -1; print('   se quito a los %.0f s' % d); sys.exit(0 if 13 <= d <= 18 else 1)
E2
  si "una tecla en el segundo 26 si lo quita («se toco un boton»)" bash -c "grep -qF 'ver como se veria: se quita (se toco un boton)' '$b'"
  si "rocola_error.txt sin fallos de Rocola OS" nocontiene "$d/rocola_error.txt" "Rocola OS"
fi

# tecla: un boton de la rocola quita lo que se ve
if [[ " $partes " == *" tecla "* ]]; then
  echo "== tecla (un boton de la rocola quita «Ver como se veria»; el clima forzado)"
  d=$(datos tecla "$TODO")
  # el deslizador «Clima» (de -1 = «Ahora» a 8): Inicio y una flecha a la derecha = 0 = despejado
  P="$IMAGEN,9:toca:Unica:Clima,9.3:36,9.6:39,11:toca:Unica:Elige algo que cambiar,15:38"
  VA="cielo#4" abre tecla "$d" "$P" "" 19 TERM ROCOLA_OS=1
  b="$d/rocola_os_bitacora.txt"; o="$W/tecla"
  si "sale con 0" test "$(cat $o/salio)" = 0
  si "ver como se veria con clima despejado (sin cambiar hora ni fecha)" bash -c "grep -qE 'ver como se veria: la hora de ahora con despejado \(30 s\)' '$b'"
  si "un boton lo quita al momento: «se toco un boton» y no «se acaban los 30 s»" bash -c "grep -qF 'ver como se veria: se quita (se toco un boton)' '$b' && ! grep -qF 'se acaban los 30 s' '$b'"
  si "rocola_error.txt sin fallos de Rocola OS" nocontiene "$d/rocola_error.txt" "Rocola OS"
fi

# fechas: agregar un cumpleanos (nombre y fecha en los dialogos de texto), elegirlo y quitarlo
if [[ " $partes " == *" fechas "* ]]; then
  echo "== fechas (tus fechas: agregar un cumpleanos con el teclado y quitarlo)"
  d=$(datos fechas "$TODO")
  printf '# mis fechas\n31-10;mensaje;Pasen a bailar\n' > "$d/rocola_fechas.txt"
  # Cielo > Clima y fiestas (cielo#2), la tarjeta «Tus fechas»: «Agregar cumpleaños» pide el nombre y el dia
  P="$IMAGEN,10.5:toca:Unica:Agregar cumpleaños,$(escribe 12 0.15 Juan),13.5:13,$(escribe 15 0.15 15-03),16.2:13"
  VA="cielo#2" abre fechas "$d" "$P" "9.5:imagen-fechas-antes,17.6:imagen-fechas" 19 TERM ROCOLA_OS=1
  b="$d/rocola_os_bitacora.txt"; o="$W/fechas"
  si "sale con 0" test "$(cat $o/salio)" = 0
  si "rocola_fechas.txt: lo que tenia (el comentario y el mensaje) sigue y se agrego «15-03;cumple;Juan»" bash -c "grep -qx '# mis fechas' '$d/rocola_fechas.txt' && grep -qx '31-10;mensaje;Pasen a bailar' '$d/rocola_fechas.txt' && grep -qx '15-03;cumple;Juan' '$d/rocola_fechas.txt'"
  si "la bitacora lo apunta, y el hilo del cielo lo leyo (la fecha nueva)" bash -c "grep -qF 'se agrego un cumpleaños a rocola_fechas.txt' '$b' && grep -qE 'rocola_fechas.txt: 2 fechas' '$b'"
  si "la captura mide 1024x768" bash -c "[ \"\$(medida $o/imagen-fechas.png)\" = 1024x768 ]"
  si "rocola_error.txt sin fallos de Rocola OS" nocontiene "$d/rocola_error.txt" "Rocola OS"
  guarda_captura "$o/imagen-fechas-antes.png" "imagen-fechas-antes.png"; guarda_captura "$o/imagen-fechas.png" "imagen-fechas.png"
  # sin elegir nada, «Quitar la elegida» esta en gris (no se deja tocar); elegido el renglon de Juan (el 2.o de la lista: «Unica:lista:1»), «Quitar la elegida»
  P2="$IMAGEN,9:toca:Unica:Quitar la elegida,12:27"
  VA="cielo#2" abre fechas2 "$d" "$P2" "" 14 TERM ROCOLA_OS=1
  si "sin elegir nada, «Quitar la elegida» esta en gris (no hay pieza a la vista): no quita nada (los dos renglones siguen)" bash -c "grep -qF 'no hay una pieza «Unica:Quitar la elegida» a la vista' '$W/fechas2/salida.txt' && grep -qx '15-03;cumple;Juan' '$d/rocola_fechas.txt' && grep -qx '31-10;mensaje;Pasen a bailar' '$d/rocola_fechas.txt'"
  P3="$IMAGEN,10:toca:Unica:lista:1,11:toca:Unica:Quitar la elegida,13:27"
  VA="cielo#2" abre fechas3 "$d" "$P3" "10.5:imagen-fechas-elegida,12:imagen-fechas-quitada" 15 TERM ROCOLA_OS=1
  si "elegido el renglon de Juan y «Quitar la elegida»: ya no esta, y lo demas queda como estaba" bash -c "! grep -q 'Juan' '$d/rocola_fechas.txt' && grep -qx '# mis fechas' '$d/rocola_fechas.txt' && grep -qx '31-10;mensaje;Pasen a bailar' '$d/rocola_fechas.txt'"
  for f in imagen-fechas-elegida imagen-fechas-quitada; do guarda_captura "$W/fechas3/$f.png" "$f.png"; done
fi

# coordenadas: la latitud y la longitud exactas del bar (bar_lat= y bar_lon=) en Cielo > Dia y noche, tarjeta «Donde esta el bar»: «Ciudad» = «A mano…» y «Poner coordenadas…»;
# una que no vale se rechaza (y Esc no guarda), las dos por separado, las dos pegadas de un mapa, y quitarlas (con «Ciudad» = «Automatica»)
if [[ " $partes " == *" coordenadas "* ]]; then
  echo "== coordenadas (bar_lat y bar_lon desde la ventana)"
  d=$(datos coordenadas "$TODO")
  P="$IMAGEN,9:toca:Unica:Ciudad:2,10:toca:Unica:Poner coordenadas…,$(escribe 11.5 0.15 95),13.5:13,14.5:27,16:toca:Unica:Poner coordenadas…,$(escribe 17.5 0.15 20.6597),19:13,$(escribe 20 0.15 -103.3496),21.7:13"
  abre coordenadas "$d" "$P" "14:imagen-coordenadas-error,23:imagen-coordenadas" 25 TERM ROCOLA_OS=1
  b="$d/rocola_os_bitacora.txt"; o="$W/coordenadas"
  si "sale con 0" test "$(cat $o/salio)" = 0
  si "una latitud de 95 se rechaza y Esc no guarda nada de ella; las dos separadas si: bar_lat=20.6597 y bar_lon=-103.3496" \
     bash -c "! grep -q '^bar_lat=95' '$d/rocola_os.txt' && grep -qx 'bar_lat=20.6597' '$d/rocola_os.txt' && grep -qx 'bar_lon=-103.3496' '$d/rocola_os.txt' && grep -qF 'Cielo: bar_lat=20.6597 bar_lon=-103.3496' '$b'"
  si "el cielo se mueve a las coordenadas («coordenadas del bar (20.66, -103.35)» en la bitacora, sin pedir el lugar por internet)" \
     bash -c "grep -qF 'coordenadas del bar (20.66, -103.35)' '$b'"
  si "la captura mide 1024x768" bash -c "[ \"\$(medida $o/imagen-coordenadas.png)\" = 1024x768 ]"
  guarda_captura "$o/imagen-coordenadas-error.png" "imagen-coordenadas-error.png"; guarda_captura "$o/imagen-coordenadas.png" "imagen-coordenadas.png"
  # quitarlas (con «Ciudad» = «Automatica»), y despues pegar las dos de un mapa («19.4326, -99.1332»)
  P3="$IMAGEN,9:toca:Unica:Ciudad:0"
  abre coordenadas3 "$d" "$P3" "" 13 TERM ROCOLA_OS=1
  si "«Ciudad» = «Automatica»: ya no estan bar_lat ni bar_lon (vuelve a la ciudad o a internet) y lo demas sigue" bash -c "! grep -q '^bar_' '$d/rocola_os.txt' && grep -qx 'cielo=1' '$d/rocola_os.txt'"
  P2="$IMAGEN,9:toca:Unica:Ciudad:2,10:toca:Unica:Poner coordenadas…,$(escribe 11.5 0.15 '19.4326, -99.1332'),15.5:13"
  abre coordenadas2 "$d" "$P2" "" 18 TERM ROCOLA_OS=1
  si "pegadas las dos («19.4326, -99.1332») de una vez: bar_lat=19.4326 y bar_lon=-99.1332" bash -c "grep -qx 'bar_lat=19.4326' '$d/rocola_os.txt' && grep -qx 'bar_lon=-99.1332' '$d/rocola_os.txt'"
fi

# sin: sin ROCOLA_OS, Ctrl+F4 ya no abre nada y la ventana unica (Ctrl+F3) no guarda ninguna idea del cielo (XP tal cual)
if [[ " $partes " == *" sin "* ]]; then
  echo "== sin (sin ROCOLA_OS: Ctrl+F4 ya no abre nada, y con Ctrl+F3 nada del cielo se guarda)"
  d=$(datos sin); cp "$d/rocola_os.txt" "$W/sin-antes.txt"
  abre sin "$d" "6:17+115,7:17+114,9:toca:Unica:Cielo vivo,10.5:toca:Unica:Nubes pintadas,12:27" "9.5:sin-ctrlf3" 14 TERM
  si "sin ROCOLA_OS: nada del cielo se guarda (rocola_os.txt igual que antes y sin «Cielo:» en la bitacora)" bash -c "cmp -s '$d/rocola_os.txt' '$W/sin-antes.txt' && ! grep -q 'Cielo:' '$d/rocola_os_bitacora.txt' 2>/dev/null"
fi

echo; echo "bien: $bien  mal: $mal"
[ "$mal" = 0 ]
