#!/bin/bash
# LA PRUEBA DEL TELEFONO DEL DUENO (encargo TE de sistema-49, 4-12-2026; RocolaOs.Telefono*.cs, RocolaOs.Qr.cs, RocolaOs.UnicaTelefono.cs). Datos INVENTADOS, la rocola fuera
# de pantalla (llvmpipe), sin sonido y sin red de verdad; el «telefono» es curl contra 127.0.0.1 (ROCOLA_TELEFONO_PRUEBA=1 deja entrar el bucle local; en la rocola
# real solo entran las redes privadas). Nada de esto es el A4 ni un telefono ni un router.
#   bash prueba.sh PROGRAMA [escenas]       PROGRAMA: carpeta con rocola-xp.dll (JIT) o aot:CARPETA
#   escenas: orden (la orden --prueba-telefono y el QR leido con OpenCV si esta)
#            web (enlazar, pagina, estado, interruptor, volumen, modo noche, zip, llaves en disco)
#            seguridad (sin llave, llave mala, provisional inventada, 10 fallos y el cierre de la puerta, la ruta no se apunta)
#            inunda (la 59, telefono-1: otro aparato de la red abre 8 conexiones vacias cada 4 s y el telefono del dueno sigue entrando)
#            ajustes (la 55, TA: el JSON de los ajustes de Ctrl+F3 en el telefono: recorre todas las secciones y cambia un mando de cada clase, ajustes.py)
#            foto (la 53, Q6 y la 59: la foto del estado se arma al pedirla; cabeceras de guardar; la pagina comprimida)
#            caps (capturas de la seccion)
#   W, DATOS0, CAPTURAS (donde se copian las capturas), PUERTO
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-orden web seguridad inunda sistema ajustes foto caps}"
W=${W:-/root/rocola-trabajo/obra49-TE/w/telefono}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
CAPTURAS=${CAPTURAS:-}
PUERTO=${PUERTO:-18741}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
datos() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$DATOS0"/. "$d"/; { for k in acaba_de_sonar ya_en_cola portada_paquete respaldo_usb telefono_semana revisa_biblioteca esconder nostalgia_dia_como_hoy nostalgia_decadas nostalgia_ficha_anio algo_paso anuncio_bar telefono_seguro telefono_roles telefono_pedir celular_nuevo; do echo "$k=0"; done; } > "$d/rocola_os.txt"; echo "$d"; }   # FAB2: las 15 claves nuevas van encendidas de fabrica; aqui parten en 0
guarda_captura() { [ -n "$CAPTURAS" ] && [ -f "$1" ] && { mkdir -p "$CAPTURAS"; cp "$1" "$CAPTURAS/$2"; }; return 0; }
F3=17+114
PID=0
# la rocola de la escena NOMBRE con la seccion «Teléfono» abierta; la provisional (lo que lleva el QR) queda en $W/NOMBRE/prov.txt; sale sola tras la ultima captura
arranca() {   # arranca NOMBRE DATOS SEGUNDO_DE_SALIDA [VAR=valor ...]
  local n="$1" d="$2" seg="$3"; shift 3
  local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run"
  ( cd "$d" && exec env -u ROCOLA_OS -u ROCOLA_PANTALLA ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 \
      ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
      ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PUERTO ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff ROCOLA_TELEFONO_PROV_ARCHIVO="$o/prov.txt" \
      ROCOLA_PULSA="7.0:$F3,9.5:toca:UnicaSeccion:telefono" ROCOLA_CAPTURA="12.0:$o/seccion.png,$seg:$o/fin.png" ROCOLA_CAPTURA_SALE=1 \
      "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  PID=$!
}
espera_puerto() { local i; for i in $(seq 1 250); do curl -s -o /dev/null --max-time 2 "http://127.0.0.1:$PUERTO/" 2>/dev/null && return 0; kill -0 $PID 2>/dev/null || return 1; sleep 0.2; done; return 1; }
espera_prov() { local i; for i in $(seq 1 150); do [ -s "$W/$1/prov.txt" ] && return 0; sleep 0.2; done; return 1; }
H() { curl -s --max-time 8 "$@"; }
codigo() { curl -s -o /dev/null -w '%{http_code}' --max-time 8 "$@"; }
J() { python3 -c 'import sys,json; d=json.load(sys.stdin); print(eval(sys.argv[1], {"d": d}))' "$1" 2>/dev/null; }
jvalido() { python3 -c 'import json,sys; json.load(open(sys.argv[1]))' "$1" 2>/dev/null; }

# ====================================================================================================================================
if [[ " $escenas " == *" orden "* ]]; then
  echo "== orden (--prueba-telefono; el QR de la prueba se lee de vuelta con OpenCV si esta)"
  d=$(datos orden); mkdir -p "$W/orden/run"
  ( cd "$d" && env ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$W/orden/run" ROCOLA_PANTALLA=fuera:64x64 ROCOLA_TELEFONO_QR="$W/orden/qr.txt" "${RX[@]}" --prueba-telefono > "$W/orden/salida.txt" 2>&1 ); echo $? > "$W/orden/salio"
  si "orden: --prueba-telefono sin un solo MAL" bash -c "! grep -q '^MAL' '$W/orden/salida.txt' && grep -qE '^[0-9]+ bien y 0 mal' '$W/orden/salida.txt'"
  si "orden: --prueba-telefono acaba con 0" test "$(cat "$W/orden/salio")" = 0
  if python3 -c 'import cv2, numpy' 2>/dev/null; then
    r=$(python3 -I "$(dirname "$0")/lee_qr.py" "$W/orden/qr.txt")
    echo "  (OpenCV leyo: $r)"
    si "orden: OpenCV, un lector que no es el nuestro, lee de vuelta los QR de la prueba (ninguno mal y al menos 3)" bash -c "set -- $r; [ \"\$2\" = 0 ] && [ \"\$1\" -ge 3 ]"
  else echo "  (sin OpenCV: no se comprueba el QR con un lector externo)"; fi
fi

# ====================================================================================================================================
if [[ " $escenas " == *" web "* ]]; then
  echo "== web (el telefono es curl: enlazar, la pagina, el estado, el interruptor, el volumen, el modo noche, el zip)"
  d=$(datos web); arranca web "$d" 80
  if espera_puerto && espera_prov web; then
    B=http://127.0.0.1:$PUERTO; P=$(cat "$W/web/prov.txt"); o=$W/web
    si "web: la pagina de enlace /e/PROVISIONAL/ se sirve (200)" test "$(codigo "$B/e/$P/")" = 200
    H -X POST "$B/e/$P/enlaza?nombre=Telefono%20del%20dueno" > "$o/enlaza.json"
    K=$(J 'd.get("llave","")' < "$o/enlaza.json")
    si "web: enlazar da una llave definitiva de 43 caracteres" test "${#K}" = 43
    si "web: la provisional ya no sirve (un solo uso)" test "$(codigo -X POST "$B/e/$P/enlaza?nombre=otro")" = 401
    T=$B/t/$K
    si "web: /t/LLAVE (sin barra) lleva a /t/LLAVE/" test "$(codigo "$T")" = 301
    si "web: la pagina del telefono (200), su manifiesto y su icono" bash -c "[ \$(curl -s -o /dev/null -w %{http_code} $T/) = 200 ] && [ \$(curl -s -o /dev/null -w %{http_code} $T/manifest.webmanifest) = 200 ] && [ \$(curl -s -o /dev/null -w %{http_code} $T/icono-192.png) = 200 ]"
    H -D "$o/cab.txt" -o "$o/pagina.html" "$T/"
    si "web: la pagina no se guarda en cache y lleva su politica de contenido" bash -c "grep -qi 'cache-control: .*no-store' '$o/cab.txt' && grep -qi 'content-security-policy' '$o/cab.txt'"
    H "$T/icono-192.png" -o "$o/icono.png"
    si "web: el icono es un PNG de verdad de 192 x 192" bash -c "file '$o/icono.png' | grep -q 'PNG image data, 192 x 192'"
    H "$T/api/estado" > "$o/estado0.json"
    si "web: el estado es JSON valido" jvalido "$o/estado0.json"
    si "web: el interruptor de la musica de casa parte APAGADO" test "$(J 'd["spotify"]["encendida"]' < "$o/estado0.json")" = False
    H -X POST "$T/api/spotify?on=1" > "$o/casa1.json"
    si "web: el telefono enciende «Música desde la app de Spotify» y el estado lo dice (o dice que Spotify no esta activo: 409)" bash -c "grep -q '\"encendida\":true' '$o/casa1.json' || grep -qi 'no está activo' '$o/casa1.json'"
    H -X POST "$T/api/spotify?on=0" > "$o/casa2.json"
    si "web: el telefono la apaga" bash -c "grep -q '\"encendida\":false' '$o/casa2.json'"
    H -X POST "$T/api/volumen?pct=55" > "$o/vol.json"
    si "web: el volumen al 55 % responde y el estado lo dice" bash -c "grep -q '\"pct\":55' '$o/vol.json'"
    H -X POST "$T/api/noche/probar" > "$o/noche.json"
    si "web: probar el modo noche responde JSON" jvalido "$o/noche.json"
    H -X POST "$T/api/noche/probar" > /dev/null
    # (revision 51, T9) cada telefono puede mandar 5 ordenes por segundo (la sexta da 429): se espera un segundo, como un dedo de verdad
    sleep 1.2
    H -X POST "$T/api/bitacora/preparar" > "$o/prep.json"; sleep 5
    H "$T/api/estado" > "$o/estado1.json"
    H -o "$o/bitacora.zip" "$T/descarga/bitacora.zip"
    si "web: la bitacora sale en un .zip valido con varios archivos" bash -c "python3 -c 'import zipfile,sys;z=zipfile.ZipFile(sys.argv[1]);assert z.testzip() is None;assert len(z.namelist())>2' '$o/bitacora.zip'"
    si "web: en el .zip no hay ninguna llave (ni la del telefono ni archivos de llave)" bash -c "! unzip -p '$o/bitacora.zip' 2>/dev/null | grep -qF '$K' && ! unzip -l '$o/bitacora.zip' | grep -qiE 'telefonos_llave|github|genius|buzon'"
    si "web: el estado lista el telefono enlazado" bash -c "grep -q 'Telefono del dueno' '$o/estado1.json'"
    si "web: el archivo de llaves es 0600 y no trae la llave (solo su hash)" bash -c "f='$d/rocola_telefonos_llave.txt'; [ \$(stat -c %a \$f) = 600 ] && ! grep -qF '$K' \$f"
    si "web: la bitacora de Rocola OS apunta al telefono por su nombre y NO lleva la llave ni la ruta" bash -c "grep -q 'Telefono del dueno' '$d/rocola_os_bitacora.txt' && ! grep -qF '$K' '$d/rocola_os_bitacora.txt' && ! grep -qE '/t/|/e/' '$d/rocola_os_bitacora.txt'"
    si "web: una llave con un caracter cambiado da 401" test "$(codigo "$B/t/${K%?}$([ "${K: -1}" = A ] && echo B || echo A)/api/estado")" = 401
  else echo "MAL   web: la rocola no abrio el puerto o no dio la provisional"; mal=$((mal + 1)); fi
  wait $PID 2>/dev/null
  si "web: sin FALLO en la bitacora ni errores de Rocola OS" bash -c "! grep -q FALLO '$d/rocola_os_bitacora.txt' && ! grep -q 'Rocola OS' '$d/rocola_error.txt' 2>/dev/null"
  guarda_captura "$W/web/seccion.png" telefono-seccion-enlazado.png
fi

# ====================================================================================================================================
if [[ " $escenas " == *" seguridad "* ]]; then
  echo "== seguridad (sin llave, llave mala, 10 fallos cierran la puerta)"
  d=$(datos seg); arranca seg "$d" 60
  if espera_puerto; then
    B=http://127.0.0.1:$PUERTO
    si "seg: la raiz y /api/estado sin llave dan 404" bash -c "[ \$(curl -s -o /dev/null -w %{http_code} $B/) = 404 ] && [ \$(curl -s -o /dev/null -w %{http_code} $B/api/estado) = 404 ]"
    si "seg: una llave inventada da 401" test "$(codigo "$B/t/AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA/api/estado")" = 401
    si "seg: una provisional inventada no enlaza (401)" test "$(codigo -X POST "$B/e/BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB/enlaza?nombre=x")" = 401
    for i in $(seq 1 15); do curl -s -o /dev/null --max-time 5 -H "Sec-Fetch-Site: cross-site" "$B/t/EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE$i/api/estado"; curl -s -o /dev/null --max-time 5 -H "Origin: http://pagina-ajena.example" "$B/t/FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF$i/api/estado"; done
    si "seg: T3: 30 peticiones de una pagina ajena (cross-site u Origin ajeno) con llave mala NO cierran la puerta" test "$(codigo "$B/t/GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG/api/estado")" = 401
    si "seg: T12c: la pagina de enlazar con una provisional inventada da 401 (GET)" test "$(codigo "$B/e/HHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHH/")" = 401
    for i in $(seq 1 12); do curl -s -o /dev/null --max-time 5 "$B/t/CCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCC$i/api/estado"; done
    si "seg: tras 10 fallos la puerta se cierra para esa direccion (429)" test "$(codigo "$B/t/DDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD/api/estado")" = 429
    si "seg: la bitacora no guarda ninguna ruta con llave" bash -c "! grep -qE '/t/|/e/' '$d/rocola_os_bitacora.txt'"
  else echo "MAL   seg: no abrio el puerto"; mal=$((mal + 1)); fi
  wait $PID 2>/dev/null
fi

# ====================================================================================================================================
# (la 59, telefono-1) UN APARATO QUE LLENA LAS CONEXIONES: otro aparato de la red (aqui 127.0.0.2; el telefono del dueno es 127.0.0.1) abre 8
# conexiones, manda 1 byte en cada una y las vuelve a abrir cada 4 s. Antes el tope era 8 entre todos: el telefono del dueno se quedaba sin respuesta.
if [[ " $escenas " == *" inunda "* ]]; then
  echo "== inunda (otro aparato con 8 conexiones vacias; el telefono del dueno debe seguir entrando)"
  d=$(datos inunda); arranca inunda "$d" 60
  if espera_puerto && espera_prov inunda; then
    B=http://127.0.0.1:$PUERTO; P=$(cat "$W/inunda/prov.txt")
    K=$(H -X POST "$B/e/$P/enlaza?nombre=Duenno" | J 'd.get("llave","")')
    r=$(python3 -I - "$PUERTO" "$K" <<'PY'
import socket, sys, threading, time, http.client
PORT = int(sys.argv[1]); K = sys.argv[2]
def legit():
    try:
        c = http.client.HTTPConnection('127.0.0.1', PORT, timeout=6); c.request('GET', '/t/' + K + '/api/estado'); r = c.getresponse(); r.read(); return str(r.status)
    except Exception as e: return type(e).__name__
antes = legit(); stop = False
def atacante():
    while not stop:
        ss = []
        for i in range(8):
            try:
                s = socket.socket(); s.bind(('127.0.0.2', 0)); s.connect(('127.0.0.1', PORT)); s.send(b'G'); ss.append(s)
            except Exception: pass
        t0 = time.time()
        while time.time() - t0 < 4 and not stop: time.sleep(0.05)
        for s in ss: s.close()
th = threading.Thread(target=atacante); th.start(); time.sleep(0.5)
res = []
for i in range(10): res.append(legit()); time.sleep(1)
stop = True; th.join(); time.sleep(1)
print(antes, sum(1 for x in res if x == '200'), len(res), legit(), ' '.join(res))
PY
)
    echo "  (antes, bien durante de 10, despues: $r)"
    set -- $r
    si "inunda: con otro aparato llenando 8 conexiones, el telefono del dueno entra (10 de 10 con 200; antes ninguna)" test "${1:-}" = 200 -a "${2:-0}" = 10 -a "${4:-}" = 200
    si "inunda: la bitacora lo dice (demasiadas conexiones a la vez de 127.0.0.2) sin la llave" bash -c "grep -q 'demasiadas conexiones a la vez de 127.0.0.2' '$d/rocola_os_bitacora.txt' && ! grep -qF '$K' '$d/rocola_os_bitacora.txt'"
  else echo "MAL   inunda: no abrio el puerto"; mal=$((mal + 1)); fi
  kill $PID 2>/dev/null; wait $PID 2>/dev/null
fi

# ====================================================================================================================================
# (7-12-2026) FORZAR UNA ACTUALIZACION DESDE EL TELEFONO: el guion de verdad (rocola-actualiza, con el BusyBox de aqui) contra un GitHub de
# mentira (Pruebas/Lanzador/gh_falso.py) y el reinicio por la via que conserva (la rocola solo deja su marca y se cierra: nunca se reinicia ESTA
# maquina). Lo mismo que hace la escena actualiza-sistema de la bateria unica con los botones de Ctrl+F3.
if [[ " $escenas " == *" sistema "* ]]; then
  echo "== sistema (forzar una actualizacion desde el telefono: buscar, bajar y reiniciar para instalar)"
  RAIZ=$(cd "$(dirname "$0")/../../../../.." && pwd)
  GUION="$RAIZ/board/rocola/rootfs_overlay/usr/bin/rocola-actualiza"; GHF="$RAIZ/rocola/Pruebas/Lanzador/gh_falso.py"
  FALSO="$W/falso-bin"; mkdir -p "$FALSO"
  printf '#!/bin/sh\nexec busybox ash "$ACT_GUION" "$@"\n' > "$FALSO/rocola-actualiza"; chmod 755 "$FALSO/rocola-actualiza"
  d=$(datos sistema); printf 'actualiza_madrugada=0\n' >> "$d/rocola_os.txt"
  a="$W/act"; rm -rf "$a"; mkdir -p "$a/gh/assets" "$a/disco/rocola-os/a" "$a/disco/rocola-os/b"
  python3 -I "$GHF" "$a/gh" "$a/puerto" > /dev/null 2>&1 & GHPID=$!
  for i in $(seq 1 50); do [ -s "$a/puerto" ] && break; sleep 0.1; done
  head -c 3000000 /dev/urandom | gzip > "$a/gh/assets/201"; echo nucleo > "$a/gh/assets/202"; echo initrd > "$a/gh/assets/203"
  ( cd "$a/gh/assets" && cp 201 sistema.img.gz && cp 202 bzImage && cp 203 initrd.gz && sha256sum sistema.img.gz bzImage initrd.gz > 204 && rm sistema.img.gz bzImage initrd.gz )
  cat > "$a/gh/releases.json" <<EOF
[{"tag_name":"sistema-8","draft":false,"assets":[{"name":"sistema.img.gz","id":201,"size":$(wc -c < "$a/gh/assets/201")},{"name":"bzImage","id":202,"size":$(wc -c < "$a/gh/assets/202")},{"name":"initrd.gz","id":203,"size":$(wc -c < "$a/gh/assets/203")},{"name":"sha256.txt","id":204,"size":$(wc -c < "$a/gh/assets/204")}]}]
EOF
  printf 'set rocola_slot=a\nset rocola_otro=b\n' > "$a/disco/rocola-os/arranque.cfg"; echo 7 > "$a/version"
  echo 600000 > "$a/gh/lento"
  arranca sistema "$d" 170 PATH="$FALSO:$PATH" ACT_GUION="$GUION" ROCOLA_API="http://127.0.0.1:$(cat "$a/puerto")" ROCOLA_DISCO="$a/disco" ROCOLA_SIN_HORA=1 \
    ROCOLA_SISTEMA_VERSION="$a/version" ROCOLA_XP_BIN="$a/no-hay/rocola-xp" ROCOLA_XP_DATOS="$d" ROCOLA_LANZADOR=1 ROCOLA_ACTUALIZA_LIBRE_S=7200
  fase() { H "$T/api/estado" | J 'd["sistema"]["fase"]'; }
  espera_fase() { local i; for i in $(seq 1 120); do [ "$(fase)" = "$1" ] && return 0; sleep 0.5; done; return 1; }
  o=$W/sistema
  if espera_puerto && espera_prov sistema; then
    B=http://127.0.0.1:$PUERTO; P=$(cat "$o/prov.txt")
    K=$(H -X POST "$B/e/$P/enlaza?nombre=Telefono%20del%20dueno" | J 'd.get("llave","")'); T=$B/t/$K
    H "$T/api/estado" > "$o/e0.json"
    pm=$(J 'd["sistema"]["puedeMirar"]' < "$o/e0.json"); li=$(J 'd["sistema"]["lista"]' < "$o/e0.json")
    si "sistema: el estado del telefono dice que se puede buscar y aun no hay nada listo (puedeMirar=$pm, lista=$li)" test "$pm:$li" = True:False
    si "sistema: «Reiniciar» sin confirmar da 400" test "$(codigo -X POST "$T/api/sistema/reiniciar")" = 400; sleep 0.3
    si "sistema: «Reiniciar» sin el sistema listo da 409 (nada se cierra)" test "$(codigo -X POST "$T/api/sistema/reiniciar?confirmo=1")" = 409; sleep 0.3
    si "sistema: «Descargar» sin haber buscado da 409" test "$(codigo -X POST "$T/api/sistema/bajar")" = 409; sleep 1.2
    si "sistema: «Buscar ahora» desde el telefono responde 200" test "$(codigo -X POST "$T/api/sistema/mirar")" = 200
    si "sistema: encuentra el sistema 8 (fase hay_nueva) y deja bajarlo" bash -c "$(declare -f H J fase espera_fase); T='$T'; espera_fase hay_nueva && for i in \$(seq 1 40); do [ \"\$(H '$T/api/estado' | J 'd[\"sistema\"][\"puedeBajar\"]')\" = True ] && exit 0; sleep 0.25; done; exit 1"; echo "  (la fase tras buscar: $(fase))"
    si "sistema: «Descargar» desde el telefono responde 200" test "$(codigo -X POST "$T/api/sistema/bajar")" = 200
    # (la sesion, 8-12-2026) hasta 8 s a que el guion empiece a bajar (con la maquina cargada tarda mas de 1,5 s en arrancar)
    for _i in $(seq 1 32); do sleep 0.25; H "$T/api/estado" > "$o/e-bajando.json"; [ "$(J 'd["sistema"]["trabaja"]' < "$o/e-bajando.json")" = True ] && break; done
    tr=$(J 'd["sistema"]["trabaja"]' < "$o/e-bajando.json"); fr=$(J 'd["sistema"]["fraccion"]' < "$o/e-bajando.json")
    si "sistema: a medias dice que baja, con su avance (trabaja=$tr, fraccion=$fr), y «Reiniciar» aun da 409" bash -c "[ '$tr' = True ] && [ \$(curl -s -o /dev/null -w %{http_code} -X POST '$T/api/sistema/reiniciar?confirmo=1') = 409 ]"
    si "sistema: el sistema queda listo (fase lista) y el telefono lo sabe, con lo que dira antes de reiniciar" bash -c "$(declare -f H J fase espera_fase); T='$T'; espera_fase lista && H '$T/api/estado' > '$o/e-lista.json' && [ \"\$(J 'd[\"sistema\"][\"lista\"]' < '$o/e-lista.json')\" = True ] && J 'd[\"sistema\"][\"reiniciaTexto\"]' < '$o/e-lista.json' | grep -qF 'sistema 8'"
    si "sistema: el guion dejo el sistema en la otra copia (b) y el aviso del reinicio" bash -c "[ -s '$a/disco/rocola-os/b/sistema.img' ] && [ \"\$(cat '$o/run/rocola-reinicio-sistema')\" = 8 ]"
    sleep 1.2
    si "sistema: «Reiniciar ahora e instalar» con confirmacion responde 200" test "$(codigo -X POST "$T/api/sistema/reiniciar?confirmo=1")" = 200
  else echo "MAL   sistema: la rocola no abrio el puerto o no dio la provisional"; mal=$((mal + 1)); fi
  wait $PID 2>/dev/null; echo $? > "$o/salio"; kill $GHPID 2>/dev/null
  si "sistema: la rocola se cierra SOLA y sale con 0" test "$(cat "$o/salio")" = 0
  si "sistema: deja /run/rocola-reinicia-equipo-ya con el motivo (desde el telefono)" bash -c "grep -qF 'desde el teléfono' '$o/run/rocola-reinicia-equipo-ya'"
  si "sistema: la bitacora apunta lo que pidio el telefono por su nombre y el reinicio del equipo" bash -c "grep -qF '«Telefono del dueno»: buscar un sistema nuevo ahora' '$d/rocola_os_bitacora.txt' && grep -qF '«Telefono del dueno»: bajar el sistema nuevo ahora' '$d/rocola_os_bitacora.txt' && grep -qF 'pide reiniciar ahora para instalar el sistema 8' '$d/rocola_os_bitacora.txt' && grep -qF 'REINICIO DEL EQUIPO para instalar el sistema nuevo' '$d/rocola_os_bitacora.txt'"
  si "sistema: se cierra por la via que CONSERVA creditos, cola y lo que suena (TaskManagerClosing), nunca la del boton de poder (WindowsShutDown)" bash -c "grep -qF 'cierre (TaskManagerClosing)' '$d/rocola_os_bitacora.txt' && ! grep -q WindowsShutDown '$d/rocola_os_bitacora.txt' '$o/salida.txt'"
fi

# ====================================================================================================================================
# (la 55, encargo TA) LOS AJUSTES DE CTRL+F3 EN EL TELEFONO: ajustes.py (el telefono es Python con urllib) recorre el JSON de todas las secciones, pestanas y hojas y cambia
# un interruptor, un deslizador, una eleccion y el ecualizador, comprobando rocola_os.txt y rocola_config.txt. La ventana de Ctrl+F3 NO se abre en la rocola.
if [[ " $escenas " == *" ajustes "* ]]; then
  echo "== ajustes (la 55: todo Ctrl+F3 en el telefono, armado de las mismas declaraciones)"
  d=$(datos ajustes); AS="$W/asound"; SISA="$W/ajustes-sis"; mkdir -p "$AS/card0/pcm3p" "$AS/card1/pcm0p" "$AS/card1/pcm1p" "$AS/card1/pcm0c" "$SISA"
  # (el /proc/asound del A4, simulado, como en la bateria salida-audio: una HDMI y una placa con la analogica y la digital)
  printf ' 0 [HDMI           ]: HDA-Intel - HDA ATI HDMI\n                      HDA ATI HDMI at 0xf0144000 irq 33\n 1 [Generic        ]: HDA-Intel - HD-Audio Generic\n                      HD-Audio Generic at 0xf0140000 irq 34\n' > "$AS/cards"
  echo HDMI > "$AS/card0/id"; printf 'Codec: ATI R6xx HDMI\nAddress: 0\n' > "$AS/card0/codec#0"; printf 'monitor_present\t\t1\n' > "$AS/card0/eld#0.0"
  printf 'card: 0\ndevice: 3\nsubdevice: 0\nstream: PLAYBACK\nid: HDMI 0\nname: HDMI 0\n' > "$AS/card0/pcm3p/info"
  echo Generic > "$AS/card1/id"; printf 'Codec: Realtek ALC892\nAddress: 0\n' > "$AS/card1/codec#0"
  printf 'card: 1\ndevice: 0\nsubdevice: 0\nstream: PLAYBACK\nid: ALC892 Analog\nname: ALC892 Analog\n' > "$AS/card1/pcm0p/info"
  printf 'card: 1\ndevice: 1\nsubdevice: 0\nstream: PLAYBACK\nid: ALC892 Digital\nname: ALC892 Digital\n' > "$AS/card1/pcm1p/info"
  printf 'card: 1\ndevice: 0\nstream: CAPTURE\nname: ALC892 Analog\n' > "$AS/card1/pcm0c/info"
  ajv=("ROCOLA_PULSA=7.0:$F3,9.5:toca:UnicaSeccion:telefono,22.0:toca:UnicaListo" "ROCOLA_ASOUND=$AS" "ROCOLA_TARJETA_TXT=$SISA/rocola_tarjeta.txt")
  ajv2=("ROCOLA_PULSA=" "ROCOLA_ASOUND=$AS" "ROCOLA_TARJETA_TXT=$SISA/rocola_tarjeta.txt")
  fase() {   # fase NOMBRE_DE_LA_RONDA FASE_DE_PYTHON  (la rocola de la ronda ya esta arrancada)
    python3 -I "$(dirname "$0")/ajustes.py" "$B/t/$K" "$d" "$2" > "$W/ajustes/$1.txt" 2>&1
    while IFS= read -r l; do
      case "$l" in OK\ *) si "ajustes: ${l#OK }" true;; NO\ *) si "ajustes: ${l#NO }" false;; *) echo "  $l";; esac
    done < "$W/ajustes/$1.txt"
  }
  espera_sale() { local i; for i in $(seq 1 100); do kill -0 $PID 2>/dev/null || return 0; sleep 0.3; done; return 1; }
  arranca ajustes "$d" 150 "${ajv[@]}"
  if espera_puerto && espera_prov ajustes; then
    B=http://127.0.0.1:$PUERTO; P=$(cat "$W/ajustes/prov.txt"); o=$W/ajustes
    H -X POST "$B/e/$P/enlaza?nombre=Telefono%20de%20ajustes" > "$o/enlaza.json"; K=$(J 'd.get("llave","")' < "$o/enlaza.json")
    fase base base
    fase texto texto
    si "ajustes: la bitacora apunta lo que cambio el telefono por su nombre y sin la llave" bash -c "grep -q 'Telefono de ajustes.*ajuste Sonido' '$d/rocola_os_bitacora.txt' && ! grep -qF '$K' '$d/rocola_os_bitacora.txt'"
    # cambiar la salida de sonido: pregunta en el telefono, se reabre (la rocola de prueba sale con SIGUSR1) y al volver la pregunta «¿Se oye bien?» sale en el telefono
    fase cambia cambia
    si "ajustes: la rocola se reabre sola al confirmar el cambio de salida (sale por SIGUSR1)" espera_sale
    wait $PID 2>/dev/null
    arranca ajustes2 "$d" 60 "${ajv2[@]}"
    if espera_puerto; then
      fase salida-si salida-si
      si "ajustes: confirmado «Sí», la prueba se borra (queda la salida nueva)" bash -c "[ ! -e '$d/rocola_salida_prueba.txt' ]"
      # otra vez, y esta NO se confirma: vuelve sola a la de antes y reabre
      fase cambia2 cambia
      espera_sale; wait $PID 2>/dev/null
      arranca ajustes3 "$d" 90 "${ajv2[@]}"
      if espera_puerto; then
        fase salida-nada salida-nada
        espera_sale
        si "ajustes: sin confirmar, la rocola VUELVE SOLA a la salida de antes (sin prueba y reabierta)" bash -c "[ ! -e '$d/rocola_salida_prueba.txt' ] && grep -q 'sin confirmar .* (desde el telefono): vuelve a' '$d/rocola_os_bitacora.txt'"
      else echo "MAL   ajustes: la rocola no volvio (3)"; mal=$((mal + 1)); fi
    else echo "MAL   ajustes: la rocola no volvio (2)"; mal=$((mal + 1)); fi
  else echo "MAL   ajustes: la rocola no abrio el puerto o no dio la provisional"; mal=$((mal + 1)); fi
  kill $PID 2>/dev/null; wait $PID 2>/dev/null
  si "ajustes: sin FALLO en la bitacora de Rocola OS" bash -c "! grep -q FALLO '$d/rocola_os_bitacora.txt'"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" foto "* ]]; then
  echo "== foto (la 53, Q6: la foto del estado no se arma cada segundo si nadie la pide; con la pagina abierta, una por pregunta; y la primera peticion sale fresca)"
  d=$(datos foto); arranca foto "$d" 120
  fotos() { sed -n 's/^telefono_fotos=//p' "$W/foto/run/rocola-vivo.txt" 2>/dev/null | head -1; }
  if espera_puerto && espera_prov foto; then
    B=http://127.0.0.1:$PUERTO; P=$(cat "$W/foto/prov.txt")
    H -X POST "$B/e/$P/enlaza?nombre=Telefono%20de%20prueba" > "$W/foto/enlaza.json"; K=$(J 'd.get("llave","")' < "$W/foto/enlaza.json")
    sleep 20; a=$(fotos); sleep 20; b=$(fotos)
    echo "  (sin que nadie la pida: $a fotos y 20 s despues $b)"
    si "foto: sin nadie mirando, en 20 s se arma la foto 1 vez como mucho (antes, 20)" test "$(( ${b:-999} - ${a:-0} ))" -le 1
    H "$B/t/$K/api/estado" > "$W/foto/estado-primera.json"
    si "foto: la primera peticion tras un rato sin mirar da un estado valido y lleva el telefono" bash -c "python3 -c 'import json,sys; json.load(open(sys.argv[1]))' '$W/foto/estado-primera.json' && grep -q 'Telefono de prueba' '$W/foto/estado-primera.json'"
    # (la 59) ya no se arma cada segundo: se arma cuando la pagina la pide, y la pagina pregunta cada 2,5 s
    # (rocola-vivo.txt se escribe cada 15 s: se cuenta de una escritura nueva a otra nueva, no con la que hubiera)
    vivonuevo() { local m0 i; m0=$(stat -c %Y "$W/foto/run/rocola-vivo.txt"); for i in $(seq 1 80); do [ "$(stat -c %Y "$W/foto/run/rocola-vivo.txt")" != "$m0" ] && break; sleep 0.25; done; }
    vivonuevo; b=$(fotos); for i in 1 2 3 4 5 6 7 8; do H "$B/t/$K/api/estado" > /dev/null; sleep 2.5; done; vivonuevo; c=$(fotos)
    echo "  (preguntando cada 2,5 s durante 20 s: $(( ${c:-0} - ${b:-0} )) fotos)"
    si "foto: con la pagina abierta se arma una por pregunta (entre 6 y 12; antes, unas 20)" bash -c "n=$(( ${c:-0} - ${b:-0} )); [ \$n -ge 6 ] && [ \$n -le 12 ]"
    # (la 59) una sola orden de guardar por respuesta, y la pagina comprimida es la misma de siempre
    cab() { H -o /dev/null -D - "$B/t/$K/$1" | tr -d '\r' | grep -i '^cache-control' | tr '\n' ' '; }
    si "cabeceras: la pagina y el estado, UN «no-store»" test "$(cab '')|$(cab api/estado)" = "Cache-Control: no-store |Cache-Control: no-store "
    si "cabeceras: los iconos y el manifiesto se guardan (una sola orden)" test "$(cab icono-192.png)|$(cab icono-512.png)|$(cab manifest.webmanifest)" = "Cache-Control: private, max-age=86400 |Cache-Control: private, max-age=86400 |Cache-Control: private, max-age=86400 "
    H "$B/t/$K/" > "$W/foto/pagina.html"; H -H 'Accept-Encoding: gzip' -D "$W/foto/gz.cab" "$B/t/$K/" > "$W/foto/pagina.gz"
    echo "  (pagina: $(wc -c < "$W/foto/pagina.html") bytes; comprimida: $(wc -c < "$W/foto/pagina.gz"))"
    si "comprimida: descomprimida es byte a byte la normal, con su Content-Encoding" bash -c "grep -qi '^content-encoding: gzip' '$W/foto/gz.cab' && gzip -dc < '$W/foto/pagina.gz' | cmp - '$W/foto/pagina.html'"
  else echo "MAL   foto: la rocola no abrio el puerto o no dio la provisional"; mal=$((mal + 1)); fi
  wait $PID 2>/dev/null
fi

# ====================================================================================================================================
if [[ " $escenas " == *" caps "* ]]; then
  echo "== caps (la seccion «Teléfono» con el QR y sin telefonos)"
  d=$(datos caps); arranca caps "$d" 16; wait $PID 2>/dev/null
  si "caps: la captura de la seccion existe" test -s "$W/caps/seccion.png"
  guarda_captura "$W/caps/seccion.png" telefono-seccion-qr.png
fi
echo; echo "$bien bien y $mal mal"; [ $mal = 0 ]
