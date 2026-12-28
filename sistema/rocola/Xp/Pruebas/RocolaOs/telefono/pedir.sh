#!/bin/bash
# LA PRUEBA DE PEDIR MUSICA DESDE EL TELEFONO (la 55, encargo TF, F12; RocolaOs/RocolaOs.TelefonoPedir.cs y RocolaOs.TelefonoPedirPagina.cs). La rocola entera fuera de pantalla (llvmpipe), con la
# tarjeta con reloj (reloj.c) para que suene de verdad lo que dura cada cancion, datos INVENTADOS, y el «telefono» es curl contra 127.0.0.1 (ROCOLA_TELEFONO_PRUEBA=1). Nada de esto es un telefono,
# el A4 ni una tarjeta de sonido de verdad.
#   bash pedir.sh PROGRAMA [escenas]       PROGRAMA: carpeta con rocola-xp.dll (JIT) o aot:CARPETA;  REF: el programa de antes (para «apagada»)
#   escenas: apagada (sin la clave: el estado y la pagina salen como en el programa de antes y las ordenes dan 404)
#            pone (buscar, poner con el credito que se crea y se gasta, la repetida, mover, quitar y deshacer, saltar, regresar, el tope por minuto y el diario)
#            cliente (lo que pidio un cliente con sus creditos: quitar y saltar devuelven el credito, deshacer lo toma otra vez; mover no cambia nada; regresar no cobra)
#            rota (la cancion que no se puede abrir: el credito que puso el telefono NO se devuelve)
#            apagon (la 59, ERRORES-59 punto 25: lo que puso el telefono pasa un apagon con su marca: el estado vivo dice «T», al volver no da creditos
#                    -tampoco la que ya no esta en el disco- y quitarla no devuelve nada; necesita D0 con «Otra Banda/01 Tema 1.mp3» y sus hermanas,
#                    las de dueno55/datos.sh)
#            tokens (la 59, telefono-2: con dos telefonos, las busquedas de uno -mas de 400 resultados- no dejan al otro con «Esa búsqueda ya caducó»;
#                    con D0=/tmp/rocola-infinito/datos0 o cualquier musica donde «la» encuentre algo)
#            relevo (la 59, ERRORES-59 punto 22: quitar la siguiente cuando ya esta armada para entrar sin pausa; la quitada NO suena. Necesita D0 con la musica de
#                    telefono-fila/datos.sh: tonos de 25 s)
#            pagina (el JS: sintaxis con node, sin nada fuera de la rocola)
#            web (la pagina en Chrome con el tamano de un celular: buscar, poner, deslizar, deshacer; capturas; solo si hay node con playwright y chrome)
#   W (la carpeta de trabajo), D0 (los datos de partida), PUERTO, CAPTURAS (donde se copian las capturas)
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: pedir.sh PROGRAMA [escenas]}"; shift
escenas="${*:-apagada pone cliente rota tokens apagon relevo pagina web caps}"
W=${W:-/root/rocola-trabajo/v55/TF-w}
D0=${D0:-/root/rocola-trabajo/obra49-AR/w/datos0}
PUERTO=${PUERTO:-18761}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W/alsa"
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || { echo "MAL   no compila la tarjeta con reloj"; exit 1; }
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
datos() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$D0"/. "$d"/; echo "$d"; }
F3=17+114
PF3="7.0:$F3,9.5:toca:UnicaSeccion:telefono,15:toca:UnicaListo"   # (abre Ctrl+F3 en Telefono para que salga el QR y se pueda enlazar; a los 15 s se cierra; con la maquina cargada 12 s no daba tiempo a enlazar)
PID=0
# arranca NOMBRE DATOS SEGUNDOS "PULSA" [VAR=valor ...]: la rocola con la tarjeta con reloj y el puerto del telefono; se cierra sola a los SEGUNDOS
arranca() {
  local n="$1" d="$2" seg="$3" pulsa="$4"; shift 4
  local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run"
  cat > "$o/alsa.conf" <<EOC
pcm_type.reloj { lib "$W/alsa/libasound_module_pcm_reloj.so" }
pcm.reloj { type reloj  file "$o/sonado.raw"  registro "$o/registro.txt" }
EOC
  ( cd "$d" && exec env -u ROCOLA_OS -u ROCOLA_PANTALLA ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_RED_PRUEBA=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
      ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PUERTO ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff ROCOLA_TELEFONO_PROV_ARCHIVO="$o/prov.txt" \
      ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  PID=$!
  ( sleep "$seg"; kill -TERM $PID 2>/dev/null; sleep 30; kill -KILL $PID 2>/dev/null ) >/dev/null 2>&1 & VIG=$!
}
fin() { wait $PID 2>/dev/null; echo $? > "$W/$1/salio"; kill $VIG 2>/dev/null; wait $VIG 2>/dev/null; }
espera_puerto() { local i; for i in $(seq 1 300); do curl -s -o /dev/null --max-time 2 "http://127.0.0.1:$PUERTO/" 2>/dev/null && return 0; kill -0 $PID 2>/dev/null || return 1; sleep 0.2; done; return 1; }
espera_prov() { local i; for i in $(seq 1 150); do [ -s "$W/$1/prov.txt" ] && return 0; sleep 0.2; done; return 1; }
H() { curl -s --max-time 20 "$@"; }
codigo() { curl -s -o /dev/null -w '%{http_code}' --max-time 20 "$@"; }
J() { python3 -c 'import sys,json; d=json.load(sys.stdin); print(eval(sys.argv[1], {"d": d}))' "$1" 2>/dev/null; }
# enlaza el «telefono» (curl) con la provisional de la rocola NOMBRE: deja T (la direccion con la llave) y K
enlaza() {
  espera_puerto && espera_prov "$1" || return 1
  local B=http://127.0.0.1:$PUERTO P; P=$(cat "$W/$1/prov.txt")
  K=$(H -X POST "$B/e/$P/enlaza?nombre=Telefono%20de%20prueba" | J 'd.get("llave","")')
  T=$B/t/$K; [ "${#K}" = 43 ]
}
estado() { H "$T/api/estado"; }
ideas() { estado | J "$1"; }
orden() { H -X POST "$T/$1"; sleep 0.3; }   # (el tope de 5 ordenes por segundo)
# PIDE: cuatro monedas (16 creditos) y tres canciones a la cola (la 1 suena y la 2 y la 3 esperan), a partir del segundo $1
pide() { local b=$1; python3 -c "
import sys
b=float(sys.argv[1]); t=[(0,'67'),(0.4,'67'),(0.8,'67'),(1.2,'67'),(2.0,'39'),(3.0,'13'),(4.5,'13'),(5.5,'40'),(6.0,'13'),(7.0,'27'),(7.6,'39'),(8.6,'13'),(10.0,'13')]
print(','.join('%g:%s'%(b+x,k) for x,k in t))" "$b"; }

CAPTURAS=${CAPTURAS:-}
REF=${REF:-/root/rocola-trabajo/v55/junta26-bin}
datosP() { local d; d=$(datos "$1"); { for k in acaba_de_sonar ya_en_cola portada_paquete respaldo_usb telefono_semana revisa_biblioteca esconder nostalgia_dia_como_hoy nostalgia_decadas nostalgia_ficha_anio algo_paso anuncio_bar telefono_seguro telefono_roles telefono_pedir celular_nuevo; do echo "$k=0"; done; printf 'telefono_pedir=%s\n' "${2:-1}"; } > "$d/rocola_os.txt"; echo "$d"; }   # FAB2: las demas claves nuevas parten en 0
J1() { python3 -c 'import sys,json; d=json.load(sys.stdin); print(eval(sys.argv[1], {"d": d}))' "$1" 2>/dev/null; }
# POST con el tope respetado (5 por segundo por telefono)
pm() { H -X POST "$T/api/pedir/$1"; sleep 0.3; }
busca() { H "$T/api/pedir/buscar?q=$(python3 -c 'import sys,urllib.parse;print(urllib.parse.quote(sys.argv[1]))' "$1")"; }
# id del primer resultado local cuyo titulo contiene $2 en la busqueda $1
idde() { busca "$1" | python3 -c 'import sys,json; b=json.load(sys.stdin)["busca"]; t=sys.argv[1].lower(); print(next((x["id"] for x in b["local"] if t in x["t"].lower()),""))' "$2"; }
poner() { local id; id=$(idde "$1" "$2"); [ -n "$id" ] || { echo '{"error":"sin_resultado"}'; return; }; pm "poner?id=$id"; }
cod() { curl -s -o /dev/null -w '%{http_code}' --max-time 20 "$@"; }
titulos() { python3 -c 'import sys,json; p=json.load(sys.stdin)["pedir"]; print("|".join(x["t"] for x in p["cola"]))'; }
bita() { cat "$1/rocola_os_bitacora.txt" 2>/dev/null; }
PF3="7.0:$F3,9.5:toca:UnicaSeccion:telefono,15:toca:UnicaListo"
# PY: python con el JSON de un archivo en d y una condicion (sale 0 si vale)
PY() { python3 -c 'import json,sys; d=json.load(open(sys.argv[1])); sys.exit(0 if eval(sys.argv[2], {"d": d}) else 1)' "$1" "$2" 2>/dev/null; }

# ====================================================================================================================================
if [[ " $escenas " == *" apagada "* ]]; then
  echo "== apagada (sin telefono_pedir: la pagina, el estado y las ordenes salen como antes)"
  d=$(datosP apagada 0); arranca apagada "$d" 40 "$PF3"
  if enlaza apagada; then
    sleep 3
    H "$T/" > "$W/apagada/pagina.html"; estado > "$W/apagada/estado.json"
    si "apagada: el estado no trae «pedir»" bash -c "! grep -q '\"pedir\"' '$W/apagada/estado.json'"
    si "apagada: la pagina no trae nada de pedir (pdBarra, vPoner, pdLista, api/pedir)" bash -c "! grep -qE 'pdBarra|vPoner|pdLista|telefono_pedir|api/pedir' '$W/apagada/pagina.html'"
    si "apagada: buscar da 404" test "$(cod "$T/api/pedir/buscar?q=tema")" = 404
    si "apagada: poner da 404" test "$(cod -X POST "$T/api/pedir/poner?id=abc")" = 404
    NP=$(npm root -g 2>/dev/null):/opt/node-tools/node_modules:/opt/node22/lib/node_modules
    if [ -n "$CAPTURAS" ] && [ -x /usr/bin/google-chrome ]; then mkdir -p "$CAPTURAS"; NODE_PATH=$NP SOLO_APAGADA=1 CAPS="$CAPTURAS" TEL="$T" node "$G/pedir-web.js" > /dev/null 2>&1; fi
  else echo "MAL   apagada: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin apagada
  if [ -f "$REF/rocola-xp.dll" ]; then
    RXSAVE=("${RX[@]}"); RX=(dotnet "$REF/rocola-xp.dll")
    d=$(datosP apagadaref 0); arranca apagadaref "$d" 40 "$PF3"
    if enlaza apagadaref; then
      sleep 3; H "$T/" > "$W/apagadaref/pagina.html"; estado > "$W/apagadaref/estado.json"
      si "apagada: la pagina es IGUAL BYTE A BYTE a la del programa de antes ($(wc -c < "$W/apagadaref/pagina.html") bytes)" cmp -s "$W/apagada/pagina.html" "$W/apagadaref/pagina.html"
      si "apagada: el estado tiene las mismas claves que el del programa de antes" python3 - "$W/apagada/estado.json" "$W/apagadaref/estado.json" <<'EOF'
import json,sys
def claves(d,p=''):
    r=set()
    if isinstance(d,dict):
        for k,v in d.items(): r.add(p+'/'+k); r|=claves(v,p+'/'+k)
    return r
a=json.load(open(sys.argv[1])); b=json.load(open(sys.argv[2]))
sys.exit(0 if claves(a)==claves(b) else 1)
EOF
    else echo "MAL   apagadaref: no se pudo enlazar"; mal=$((mal + 1)); fi
    fin apagadaref; RX=("${RXSAVE[@]}")
  else echo "  (sin el programa de antes en $REF: no se compara la pagina)"; fi
fi

# ====================================================================================================================================
if [[ " $escenas " == *" pone "* ]]; then
  echo "== pone (buscar, poner con credito que se crea y se gasta, mover, quitar, deshacer, saltar, regresar, tope y diario)"
  d=$(datosP pone 1)
  arranca pone "$d" 170 "$PF3"
  if enlaza pone; then
    sleep 2; estado > "$W/pone/e0.json"
    si "pone: con la clave el estado trae «pedir» con la fila vacia y 0 creditos" PY "$W/pone/e0.json" 'd["pedir"]["on"] and d["pedir"]["creditos"]==0 and d["pedir"]["suena"] is None and d["pedir"]["cola"]==[] and not d["pedir"]["regresa"]'
    busca tema > "$W/pone/busca1.json"; busca t > "$W/pone/busca0.json"
    si "pone: buscar «tema» trae las tres de Otra Banda, y Spotify dice que no (sin llave)" PY "$W/pone/busca1.json" 'len([x for x in d["busca"]["local"] if "Tema" in x["t"]])>=3 and d["busca"]["spotify"]["estado"]=="no"'
    si "pone: una sola letra no busca (nada local)" PY "$W/pone/busca0.json" 'd["busca"]["local"]==[]'
    si "pone: poner sin un id valido da 404" test "$(cod -X POST "$T/api/pedir/poner?id=noexiste")" = 404
    poner tema "tema 1" > "$W/pone/p1.json"
    si "pone: poner «Tema 1» con la rocola callada: suena al instante, de «telefono» y SIN creditos" PY "$W/pone/p1.json" 'd["resultado"]["ok"] and d["pedir"]["suena"]["de"]=="telefono" and "Tema 1" in d["pedir"]["suena"]["t"] and d["pedir"]["creditos"]==0'
    poner tema "tema 2" > "$W/pone/p2.json"; poner tema "tema 3" > "$W/pone/p3.json"
    estado > "$W/pone/e1.json"
    si "pone: Tema 2 y Tema 3 esperan en la fila, pagadas por el telefono, y los creditos siguen en 0" PY "$W/pone/e1.json" '[x["t"].lstrip("0123456789 ") for x in d["pedir"]["cola"]]==["Tema 2","Tema 3"] and all(x["de"]=="telefono" for x in d["pedir"]["cola"]) and d["pedir"]["creditos"]==0'
    poner tema "tema 3" > "$W/pone/p3b.json"; estado > "$W/pone/e1b.json"
    si "pone: la que ya va seguida no entra y el credito que se creo se quita (creditos 0, fila igual)" PY "$W/pone/p3b.json" '"error" in d' 
    si "pone: ... y despues el estado sigue con 0 creditos y las mismas dos en la fila" PY "$W/pone/e1b.json" 'd["pedir"]["creditos"]==0 and len(d["pedir"]["cola"])==2'
    k3=$(J1 'd["pedir"]["cola"][1]["k"]' < "$W/pone/e1.json"); k2=$(J1 'd["pedir"]["cola"][0]["k"]' < "$W/pone/e1.json")
    pm "mover?k=$k3&a=0" > "$W/pone/m1.json"
    si "pone: mover Tema 3 al lugar 1 cambia el orden y no toca los creditos" PY "$W/pone/m1.json" '[x["t"].lstrip("0123456789 ") for x in d["pedir"]["cola"]]==["Tema 3","Tema 2"] and d["pedir"]["creditos"]==0'
    pm "quitar?k=$k2" > "$W/pone/q1.json"
    si "pone: quitar una que puso el telefono no devuelve nada (creditos 0) y sale «Quitada · Deshacer»" PY "$W/pone/q1.json" '[x["t"].lstrip("0123456789 ") for x in d["pedir"]["cola"]]==["Tema 3"] and d["pedir"]["creditos"]==0 and d["pedir"]["deshacer"]["hay"] and "Tema 2" in d["pedir"]["deshacer"]["t"]'
    pm deshacer > "$W/pone/d1.json"
    si "pone: deshacer la devuelve a su lugar, sin tocar creditos" PY "$W/pone/d1.json" '[x["t"].lstrip("0123456789 ") for x in d["pedir"]["cola"]]==["Tema 3","Tema 2"] and d["pedir"]["creditos"]==0 and not d["pedir"]["deshacer"]["hay"]'
    pm "quitar?k=$k2" > /dev/null; sleep 6
    pm deshacer > "$W/pone/d2.json"
    si "pone: pasados 5 s ya no se puede deshacer" PY "$W/pone/d2.json" '"error" in d and "tiempo" in d["error"]'
    pm saltar > "$W/pone/s1.json"
    si "pone: saltar la que puso el telefono: suena la siguiente (Tema 3) y los creditos siguen en 0" PY "$W/pone/s1.json" '"Tema 3" in d["pedir"]["suena"]["t"] and d["pedir"]["creditos"]==0 and d["pedir"]["regresa"]'
    pm regresar > "$W/pone/r1.json"
    si "pone: regresar vuelve a Tema 1 desde el principio, Tema 3 queda delante en la fila y no se cobra nada" PY "$W/pone/r1.json" '"Tema 1" in d["pedir"]["suena"]["t"] and [x["t"].lstrip("0123456789 ") for x in d["pedir"]["cola"]]==["Tema 3"] and d["pedir"]["creditos"]==0 and not d["pedir"]["regresa"]'
    pm regresar > "$W/pone/r2.json"
    si "pone: regresar otra vez dice que no hay anterior (no se va y viene)" PY "$W/pone/r2.json" '"error" in d and "anterior" in d["error"]'
    poner larga "larga" > "$W/pone/p4.json"; poner "cancion 1" "cancion 1" > "$W/pone/p5.json"; poner "cancion 2" "cancion 2" > "$W/pone/p6.json"; poner tema "tema 2" > "$W/pone/p7.json"
    n=0; for i in 4 5 6; do PY "$W/pone/p$i.json" 'd.get("resultado",{}).get("ok")' && n=$((n+1)); done
    si "pone: la 4.a, 5.a y 6.a puestas del minuto entran ($n de 3)" test "$n" = 3
    si "pone: la 7.a del minuto tambien entra (la 65: el dueno, sin tope por minuto)" PY "$W/pone/p7.json" 'd["resultado"]["ok"] and d["pedir"]["tope"]==0 and d["pedir"]["creditos"]==0'
    estado > "$W/pone/e9.json"
    si "pone: el diario de la noche cuenta las puestas aparte («desde el telefono» = 7) y las monedas siguen en 0" PY "$W/pone/e9.json" 'd["ideas"]["diario"]["noches"][0]["desdeTelefono"]==7 and d["ideas"]["diario"]["noches"][0]["monedas"]==0'
    sleep 2; bita "$d" > "$W/pone/bitacora.txt"
    si "pone: la bitacora apunta cada cosa con el NOMBRE del telefono (puso, movio, quito, deshizo, salto, regreso)" bash -c "f='$W/pone/bitacora.txt'; grep -q 'puso «01 Tema 1»' \$f && grep -qE 'movio «(03 )?Tema 3»' \$f && grep -q 'quito de la fila' \$f && grep -q 'deshizo' \$f && grep -q 'salto' \$f && grep -q 'regreso' \$f && grep -q 'Telefono de prueba' \$f"
    si "pone: ninguna llave en la bitacora" bash -c "! grep -q '$K' '$W/pone/bitacora.txt'"
  else echo "MAL   pone: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin pone
fi

# ====================================================================================================================================
if [[ " $escenas " == *" cliente "* ]]; then
  echo "== cliente (lo que pidio un cliente con sus creditos: quitar, saltar, deshacer, mover, regresar)"
  d=$(datosP cliente 1)
  P="7.0:$F3,9.5:toca:UnicaSeccion:telefono,13:toca:UnicaListo,$(pide 16)"
  arranca cliente "$d" 130 "$P" ROCOLA_LIBRE_MIN=0
  if enlaza cliente; then
    ok=0
    for i in $(seq 1 30); do sleep 1.5; estado > "$W/cliente/e.json"
      if [ "$(J1 'len(d["pedir"]["cola"])>=2 and d["pedir"]["suena"] is not None' < "$W/cliente/e.json")" = True ]; then ok=1; break; fi
    done
    si "cliente: hubo un momento con una sonando y dos o mas en la fila pedidas por clientes" test "$ok" = 1
    if [ "$ok" = 1 ]; then
      c0=$(J1 'd["pedir"]["creditos"]' < "$W/cliente/e.json"); t0=$(titulos < "$W/cliente/e.json")
      echo "  (creditos $c0; fila: $t0)"
      si "cliente: las pedidas por clientes salen como «cliente»" PY "$W/cliente/e.json" 'd["pedir"]["suena"]["de"]=="cliente" and all(x["de"]=="cliente" for x in d["pedir"]["cola"])'
      kB=$(J1 'd["pedir"]["cola"][1]["k"]' < "$W/cliente/e.json")
      pm "mover?k=$kB&a=0" > "$W/cliente/m.json"
      si "cliente: mover una pedida por un cliente no cambia los creditos (sigue pagada)" test "$(J1 'd["pedir"]["creditos"]' < "$W/cliente/m.json")" = "$c0"
      pm "quitar?k=$kB" > "$W/cliente/q.json"
      si "cliente: quitar una pedida por un cliente DEVUELVE su credito (+1)" test "$(J1 'd["pedir"]["creditos"]' < "$W/cliente/q.json")" = "$((c0 + 1))"
      pm deshacer > "$W/cliente/d.json"
      si "cliente: deshacer la deja otra vez en la fila y TOMA el credito de nuevo (vuelve a $c0)" test "$(J1 'd["pedir"]["creditos"]' < "$W/cliente/d.json")" = "$c0"
      si "cliente: ... y la fila tiene otra vez las mismas canciones" test "$(titulos < "$W/cliente/d.json" | tr '|' '\n' | sort | tr '\n' '|')" = "$(echo "$t0" | tr '|' '\n' | sort | tr '\n' '|')"
      pm saltar > "$W/cliente/s.json"
      si "cliente: saltar una de un cliente antes de su mitad devuelve su credito (+1: $((c0 + 1)))" test "$(J1 'd["pedir"]["creditos"]' < "$W/cliente/s.json")" = "$((c0 + 1))"
      pm regresar > "$W/cliente/r.json"
      # (la 65) regresar a la que se salto toma otra vez el credito que devolvio saltarla (antes sonaba y ademas quedaba el credito)
      si "cliente: regresar la vuelve a tocar y toma el credito que devolvio saltarla (vuelve a $c0)" test "$(J1 'd["pedir"]["creditos"]' < "$W/cliente/r.json")" = "$c0"
      kC=$(estado | J1 'd["pedir"]["cola"][-1]["k"]'); c1=$(estado | J1 'd["pedir"]["creditos"]')   # (la ultima: la que regresar puso delante ya sono y no devuelve nada)
      pm "quitar?k=$kC" > "$W/cliente/q2.json"; sleep 6; pm deshacer > /dev/null
      si "cliente: pasados los 5 s el credito devuelto se queda devuelto (+1 mas: $((c1 + 1)))" test "$(estado | J1 'd["pedir"]["creditos"]')" = "$((c1 + 1))"
      sleep 1; estado > "$W/cliente/e2.json"; sleep 1
      # (la 59, ERRORES-59 punto 27) quitar (+1), deshacer (-1: el credito se tomo otra vez), saltar (+1 si fue antes de su mitad) y quitar sin deshacer a tiempo
      # (+1): 2; antes contaba 3. (Con la maquina muy cargada saltar puede llegar ya pasada la mitad y no devolver: entonces 1, y antes 2.)
      # (la 65) y regresar toma otra vez el de saltar: queda solo la que se quito sin deshacer a tiempo: 1
      dv=1
      si "cliente: en el diario las devueltas son $dv (la que se deshizo y la que se regreso ya no cuentan) y no hay puestas desde el telefono" PY "$W/cliente/e2.json" 'd["ideas"]["diario"]["noches"][0]["devueltas"]=='"$dv"' and "desdeTelefono" not in d["ideas"]["diario"]["noches"][0]'
      bita "$d" > "$W/cliente/bitacora.txt"
      si "cliente: la bitacora dice que el credito volvio a la rocola" grep -q 'el credito volvio a la rocola' "$W/cliente/bitacora.txt"
    fi
  else echo "MAL   cliente: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin cliente
fi

# ====================================================================================================================================
if [[ " $escenas " == *" rota "* ]]; then
  echo "== rota (una cancion que no se puede abrir, puesta desde el telefono: NO se regala el credito)"
  d=$(datosP rota 1); head -c 4000 /dev/urandom > "$d/musica/Otra Banda/09 Rota.mp3"
  arranca rota "$d" 60 "$PF3"
  if enlaza rota; then
    sleep 3
    poner rota "rota" > "$W/rota/p.json"
    for i in 1 2 3 4 5 6; do sleep 1.5; estado > "$W/rota/e$i.json"; done
    si "rota: la rocola acepto la rota o dijo que esta danada (se creo el credito y se gasto, o se quito)" PY "$W/rota/p.json" 'd.get("resultado",{}).get("ok") or "error" in d'
    si "rota: tras fallar al abrirse los creditos siguen en 0 (el credito del telefono no se devolvio)" test "$(J1 'd["pedir"]["creditos"]' < "$W/rota/e6.json")" = 0
    bita "$d" > "$W/rota/bitacora.txt"
    si "rota: la bitacora dice que la puso el telefono (o que no pudo)" bash -c "grep -qE 'puso «|no pudo poner' '$W/rota/bitacora.txt'"
  else echo "MAL   rota: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin rota
fi

# ====================================================================================================================================
# (la 59, telefono-2) DOS TELEFONOS QUE BUSCAN: antes los resultados de todos iban en un solo diccionario y al pasar de 400 se borraban TODOS; el
# primero tocaba «Poner» y le salia «Esa búsqueda ya caducó». Los dos telefonos se enlazan antes de abrir la rocola (su hash en el archivo de llaves).
if [[ " $escenas " == *" tokens "* ]]; then
  echo "== tokens (dos telefonos: las busquedas de uno no borran lo que el otro tiene en pantalla)"
  d=$(datosP tokens)
  llave() { python3 -c 'import secrets,base64;print(base64.urlsafe_b64encode(secrets.token_bytes(32)).decode().rstrip("="))'; }
  KD=$(llave); KO=$(llave); ahora=$(date +%s)
  for par in "$KD Dueno" "$KO Otro"; do set -- $par; printf '%s\t%s\t%s\t%s\n' "$(printf %s "$1" | sha256sum | cut -c1-64)" "$2" "$ahora" "$ahora" >> "$d/rocola_telefonos_llave.txt"; done
  chmod 600 "$d/rocola_telefonos_llave.txt"
  arranca tokens "$d" 120 ""
  if espera_puerto; then
    B=http://127.0.0.1:$PUERTO; o="$W/tokens"
    for i in $(seq 1 60); do H "$B/t/$KD/api/pedir/buscar?q=la" > "$o/d.json"; n=$(J1 'len(d["busca"]["local"])' < "$o/d.json"); [ "${n:-0}" -gt 0 ] && break; sleep 0.5; done
    ID=$(J1 'd["busca"]["local"][0]["id"]' < "$o/d.json"); n=0; total=0
    while [ $total -le 450 ] && [ $n -lt 200 ]; do
      q=$(echo "la noche de amanecer cartas faroles ruido mirando" | cut -d' ' -f$((n % 8 + 1)))
      c=$(H "$B/t/$KO/api/pedir/buscar?q=$q" | J1 'len(d["busca"]["local"])'); total=$((total + ${c:-0})); n=$((n + 1)); sleep 0.22
    done
    echo "  (el otro telefono: $n busquedas, $total resultados)"
    c=$(curl -s -o "$o/pone.json" -w '%{http_code}' --max-time 20 -X POST "$B/t/$KD/api/pedir/poner?id=$ID")
    si "tokens: el dueno pone lo que tenia en pantalla despues de $total resultados del otro telefono ($c; antes 404 «Esa búsqueda ya caducó»)" test "$c" = 200
  else echo "MAL   tokens: no abrio el puerto"; mal=$((mal + 1)); fi
  kill -TERM $PID 2>/dev/null; fin tokens
fi

# ====================================================================================================================================
if [[ " $escenas " == *" apagon "* ]]; then
  echo "== apagon (lo que puso el telefono pasa un apagon con su marca: no vuelve como credito ni devuelve al quitarlo)"
  d=$(datosP apagon 1)
  arranca apagon "$d" 90 "$PF3"
  if enlaza apagon; then
    sleep 3
    poner tema "tema 1" > /dev/null; poner tema "tema 2" > /dev/null; poner tema "tema 3" > /dev/null
    sleep 2; estado > "$W/apagon/e1.json"; tr -d '\r' < "$d/rocola_estado.txt" > "$W/apagon/estado1.txt"
    si "apagon: suena Tema 1 y esperan Tema 2 y Tema 3, puestas por el telefono, con 0 creditos" PY "$W/apagon/e1.json" '"Tema 1" in d["pedir"]["suena"]["t"] and len(d["pedir"]["cola"])==2 and all(x["de"]=="telefono" for x in d["pedir"]["cola"]) and d["pedir"]["creditos"]==0'
    si "apagon: el estado vivo dice «T» (la puso el telefono) en lo que suena y en la fila" bash -c "grep -q '^sonando=T|.*01 Tema 1.mp3\$' '$W/apagon/estado1.txt' && [ \$(grep -c '^cola=T|' '$W/apagon/estado1.txt') = 2 ] && grep -qx 'creditos=0' '$W/apagon/estado1.txt'"
    kill -KILL $PID 2>/dev/null   # EL APAGON
  else echo "MAL   apagon: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin apagon
  rm -f "$d/musica/Otra Banda/03 Tema 3.mp3"   # (y al volver, Tema 3 ya no esta en el disco)
  arranca apagon2 "$d" 60 ""
  if espera_puerto; then
    ok=0; for i in $(seq 1 40); do sleep 1; estado > "$W/apagon2/e.json"; PY "$W/apagon2/e.json" 'd["pedir"]["suena"] is not None' && { ok=1; break; }; done
    si "apagon: al volver se reanuda (suena Tema 1 otra vez)" PY "$W/apagon2/e.json" '"Tema 1" in d["pedir"]["suena"]["t"]'
    si "apagon: ... con 0 creditos: ni la de la fila ni la que ya no esta en el disco vuelven como credito (antes, 1)" PY "$W/apagon2/e.json" 'd["pedir"]["creditos"]==0'
    si "apagon: ... y lo que vuelve sigue siendo «del telefono» (lo que suena y Tema 2 en la fila)" PY "$W/apagon2/e.json" 'd["pedir"]["suena"]["de"]=="telefono" and [x["t"].lstrip("0123456789 ") for x in d["pedir"]["cola"]]==["Tema 2"] and d["pedir"]["cola"][0]["de"]=="telefono"'
    k2=$(J1 'd["pedir"]["cola"][0]["k"]' < "$W/apagon2/e.json")
    pm "quitar?k=$k2" > "$W/apagon2/q.json"
    si "apagon: quitar Tema 2 (del telefono) despues del apagon no devuelve nada (creditos 0; antes, +1)" PY "$W/apagon2/q.json" 'd["resultado"]["ok"] and d["pedir"]["creditos"]==0 and d["pedir"]["cola"]==[]'
  else echo "MAL   apagon2: no arranco el puerto"; mal=$((mal + 1)); fi
  fin apagon2
fi

# ====================================================================================================================================
if [[ " $escenas " == *" relevo "* ]]; then
  echo "== relevo (quitar la siguiente en los ultimos 12 s de la que suena, con el relevo sin pausa ya armado)"
  d=$(datosP relevo 1)
  arranca relevo "$d" 120 "$PF3"
  if enlaza relevo; then
    sleep 3
    poner faroles "faroles en la noche" > "$W/relevo/p1.json"; t0=$(date +%s)
    poner luna "mirando la luna" > "$W/relevo/p2.json"; poner "nunca termina" "nunca termina" > "$W/relevo/p3.json"
    estado > "$W/relevo/e1.json"
    si "relevo: suena Faroles y esperan Mirando la Luna y la de nunca termina" PY "$W/relevo/e1.json" '"Faroles" in d["pedir"]["suena"]["t"] and len(d["pedir"]["cola"])==2 and "Luna" in d["pedir"]["cola"][0]["t"]'
    kB=$(J1 'd["pedir"]["cola"][0]["k"]' < "$W/relevo/e1.json")
    while [ $(( $(date +%s) - t0 )) -lt 16 ]; do sleep 0.5; done   # (tonos de 25 s: el relevo se arma a los 12 s del final; aqui quedan ~9 s)
    bita "$d" > "$W/relevo/bitacora1.txt"
    pm "quitar?k=$kB" > "$W/relevo/q.json"
    si "relevo: quitar Mirando la Luna a ~9 s del final se acepta" PY "$W/relevo/q.json" 'd.get("resultado",{}).get("ok") and all("Luna" not in x["t"] for x in d["pedir"]["cola"])'
    sleep 15; estado > "$W/relevo/e2.json"
    si "relevo: al acabar Faroles suena la de nunca termina y NO la quitada" PY "$W/relevo/e2.json" 'd["pedir"]["suena"] is not None and "nunca termina" in d["pedir"]["suena"]["t"]'
    bita "$d" > "$W/relevo/bitacora.txt"
    si "relevo: la bitacora no dice que saliera Mirando la Luna" bash -c "! grep -qE 'salida de .*Mirando la Luna|entra .*Mirando la Luna' '$W/relevo/bitacora.txt'"
  else echo "MAL   relevo: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin relevo
fi

# ====================================================================================================================================
if [[ " $escenas " == *" pagina "* ]]; then
  echo "== pagina (el JS de pedir)"
  python3 - "$XP/RocolaOs/RocolaOs.TelefonoPedirPagina.cs" "$W/pedir.js" "$W/pedir.html" <<'EOF'
import re,sys
s=open(sys.argv[1],encoding='utf-8').read()
def get(n): return re.search(r'const string '+n+r' = """\n(.*?)\n""";',s,re.S).group(1)
open(sys.argv[2],'w').write(get('js')); open(sys.argv[3],'w').write(get('htmlInicio')+get('htmlVistas'))
EOF
  si "pagina: el JS no tiene errores de sintaxis (node --check)" bash -c "cd '$W' && printf '(function(){var B,E,\$,ve,pinta,quitado,vista;%s})();' \"\$(cat pedir.js)\" > pedir-env.js && node --check pedir-env.js"
  si "pagina: no se pide nada fuera de la rocola (ni http:// ni https:// ni CDN)" bash -c "! grep -qE 'https?://|//cdn' '$W/pedir.js' '$W/pedir.html'"
  si "pagina: el JS no usa eval ni document.write" bash -c "! grep -qE 'eval\\(|document\\.write' '$W/pedir.js'"
  si "pagina: el HTML trae los sitios que el JS busca" bash -c "for i in pdNota pdBarra pdReg pdSal pdPon pdCol pdEst pdQ pdRes pdSp pdAv pdCred pdLista pdAyuda pdUndo pdUndoT pdUndoB vPoner vCola; do grep -q \"id=\\\"\$i\\\"\" '$W/pedir.html' || { echo falta \$i; exit 1; }; done"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" web "* ]]; then
  echo "== web (la pagina en Chrome con el tamano de un celular; capturas)"
  NP=$(npm root -g 2>/dev/null):/opt/node-tools/node_modules:/opt/node22/lib/node_modules
  if [ -x /usr/bin/google-chrome ] && NODE_PATH=$NP node -e "require('playwright')" 2>/dev/null; then
    d=$(datosP web 1)
    arranca web "$d" 200 "$PF3"
    if enlaza web; then
      sleep 2
      NODE_PATH=$NP CAPS="$W/web" TEL="$T" node "$G/pedir-web.js" > "$W/web/salida-web.txt" 2>&1; echo $? > "$W/web/salio-web"
      sed 's/^/  /' "$W/web/salida-web.txt"
      si "web: el recorrido de la pagina en el navegador (buscar, poner, fila, deslizar, quitar, deshacer) sin un solo error" bash -c "grep -q '^TODO BIEN' '$W/web/salida-web.txt' && ! grep -q '^MAL' '$W/web/salida-web.txt'"
      if [ -n "$CAPTURAS" ]; then mkdir -p "$CAPTURAS"; cp "$W/web"/*.png "$CAPTURAS"/ 2>/dev/null; fi
    else echo "MAL   web: no se pudo enlazar"; mal=$((mal + 1)); fi
    fin web
  else echo "  (sin Chrome o playwright: no se corre)"; fi
fi

# ====================================================================================================================================
if [[ " $escenas " == *" caps "* ]]; then
  echo "== caps (la pantalla de la rocola cuando el telefono pone, quita y salta; a 1280x1024 y 1024x768)"
  for res in 1280x1024 1024x768; do
    d=$(datosP caps$res 1)
    o="$W/caps$res"
    t0=$(date +%s.%N)
    arranca caps$res "$d" 95 "$PF3" ROCOLA_PANTALLA=fuera:$res ROCOLA_CAPTURA="46:$W/caps$res-1-atraccion.png,50.5:$W/caps$res-2-puesta.png,56:$W/caps$res-3-fila.png,59.5:$W/caps$res-4-quitada.png,66:$W/caps$res-5-saltada.png" ROCOLA_CAPTURA_SALE=0
    if enlaza caps$res; then
      espera() { python3 -c "
import time,sys
t0=float(sys.argv[1]); t=float(sys.argv[2])
d=t0+t-time.time()
time.sleep(max(0,d))" "$t0" "$1"; }
      espera 48;   poner tema "tema 1" > /dev/null
      espera 52;   poner tema "tema 2" > /dev/null; poner tema "tema 3" > /dev/null
      espera 58;   k=$(estado | J1 'd["pedir"]["cola"][0]["k"]'); pm "quitar?k=$k" > /dev/null
      espera 62;   pm saltar > /dev/null
      sleep 12
      for n in 1-atraccion 2-puesta 3-fila 4-quitada 5-saltada; do si "caps $res: la captura $n existe" test -s "$W/caps$res-$n.png"; done
      if [ -n "$CAPTURAS" ]; then mkdir -p "$CAPTURAS"; for n in 1-atraccion 2-puesta 3-fila 4-quitada 5-saltada; do cp "$W/caps$res-$n.png" "$CAPTURAS/rocola-$res-$n.png" 2>/dev/null; done; fi
    else echo "MAL   caps: no se pudo enlazar"; mal=$((mal + 1)); fi
    fin caps$res
  done
fi

echo; echo "$bien bien y $mal mal"; [ "$mal" = 0 ]
