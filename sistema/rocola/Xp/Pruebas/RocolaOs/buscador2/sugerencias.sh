#!/bin/bash
# LA PRUEBA DE LAS SUGERENCIAS Y LA CORRECCION DEBAJO DEL TECLADO (Rocola OS, encargo V: RocolaOs/RocolaOs.BuscadorSugerencias*.cs; REDISENO_BUSCADOR/PROPUESTA.md, V2, V3 y V4).
#   bash sugerencias.sh PROGRAMA [escenas...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   W: la carpeta de trabajo (por defecto /root/rocola-trabajo/fase11/buscador2/sugerencias; se rehace)
#   CAPTURAS: si se pone, las capturas van ahi (PNG)
# escenas: semana (sin escribir nada: el panel «LO MAS PEDIDO DE LA SEMANA» con un rocola_semana.txt preparado; ABAJO desde ESPACIO entra, PONER pide la cancion y cobra un credito;
#   ARRIBA vuelve a las teclas), completa (se teclea medio nombre: salen las sugerencias; ABAJO + PONER escribe el nombre entero y la eleccion queda en la primera tarjeta; DERECHA pasa
#   a las tarjetas; el subrayado por palabra), raton (un clic en un renglon es PONER), corrige (con una falta: «¿QUISISTE DECIR?», el renglon de la correccion y «Resultados de...»; con un apodo la linea sin la cabecera ambar),
#   apagado (con sugerencias=0: nada de eso y ABAJO desde ESPACIO no hace nada), xp (sin ROCOLA_OS: el buscador de XP), grande (una captura a 1920x1080), vacia (sin pedidas no hay panel;
#   «Nada parecido»), quieto (paquete R de las mejoras, 2-12-2026: teclear una frase a 1024x768 y a 1920x1080 con ROCOLA_SUG_COMPARA=1: en cada horneado de la imagen quieta se hace ademas
#   el camino de siempre y se comparan los bytes, que NO deben diferir ni uno; las teclas, atajos y ayudas se hornean pocas veces y el resto se pega; sus tiempos de CPU salen en la bitacora)
# Las escenas corren la rocola entera fuera de pantalla con datos INVENTADOS (biblioteca.py, como prueba.sh): ojo, en estas escenas la tecla «c» es la moneda y no escribe.
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: sugerencias.sh PROGRAMA [escenas]}"; shift
escenas="${*:-semana raton completa corrige apagado xp vacia grande}"
W=${W:-/root/rocola-trabajo/fase11/buscador2/sugerencias}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
CAPTURAS=${CAPTURAS:-}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"; [ -n "$CAPTURAS" ] && mkdir -p "$CAPTURAS"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
nocontiene() { ! grep -qF -- "$2" "$1" 2>/dev/null; }
# distintos A B X Y W H U: cuantos puntos difieren mas de U entre las dos capturas en el rectangulo
distintos() { python3 -W ignore -c "import sys;from PIL import Image,ImageChops;a=Image.open(sys.argv[1]).convert('RGB');b=Image.open(sys.argv[2]).convert('RGB');x,y,w,h,u=map(int,sys.argv[3:8]);d=ImageChops.difference(a.crop((x,y,x+w,y+h)),b.crop((x,y,x+w,y+h))).convert('L');print(sum(1 for p in d.getdata() if p>u))" "$@"; }
# claro A X Y W H [U]: cuantos puntos de la zona son mas claros que U (suma de canales; por defecto 330)
claro() { python3 -W ignore -c "import sys;from PIL import Image;a=Image.open(sys.argv[1]).convert('RGB');x,y,w,h=map(int,sys.argv[2:6]);u=int(sys.argv[6]) if len(sys.argv)>6 else 330;c=a.crop((x,y,x+w,y+h));print(sum(1 for p in c.getdata() if sum(p)>u))" "$@"; }
# blanco A X Y W H: cuantos puntos de la zona son casi blancos (las letras de los renglones; las estrellas del cielo son unos pocos)
blanco() { python3 -W ignore -c "import sys;from PIL import Image;a=Image.open(sys.argv[1]).convert('RGB');x,y,w,h=map(int,sys.argv[2:6]);c=a.crop((x,y,x+w,y+h));print(sum(1 for p in c.getdata() if min(p)>215))" "$@"; }
# ambar A X Y W H: cuantos puntos de la zona son ambar (rojo y verde altos, azul bajo)
ambar() { python3 -W ignore -c "import sys;from PIL import Image;a=Image.open(sys.argv[1]).convert('RGB');x,y,w,h=map(int,sys.argv[2:6]);c=a.crop((x,y,x+w,y+h));print(sum(1 for r,g,b in c.getdata() if r>200 and g>150 and b<150 and r-b>90))" "$@"; }
# el renglon elegido (el vidrio de la 59, 22-12-2026) es BLANCO con las letras oscuras: el panel pasa de unos 2 300 puntos blancos (sus letras) a mas de 15 000 (antes era del azul
# de una tecla elegida, y esta prueba lo seguia buscando: daba un MAL falso). Se cuentan con «blanco»
ELEGIDO=12000; SIN_ELEGIR=5000
cap() { [ -n "$CAPTURAS" ] && echo "$1:$CAPTURAS/$2.png" || echo "$1:$W/$2.png"; }
pic() { [ -n "$CAPTURAS" ] && echo "$CAPTURAS/$1.png" || echo "$W/$1.png"; }
# teclas: letras (ASCII - 32), cifras y espacio como son, una cada 0,25 s desde el segundo S
escribe() { local s="$1" pal="$2" r="" i c; for ((i = 0; i < ${#pal}; i++)); do c=$(printf '%d' "'${pal:$i:1}"); [ "$c" -ge 97 ] && c=$((c - 32)); r="$r,$(echo "$s + $i * 0.25" | bc):$c"; done; echo "${r#,}"; }
BASE="7:67,8:27+38"
ABAJO=40; ARRIBA=38; DER=39; IZQ=37; PONER=13; REGRESA=27
# n pulsaciones de la tecla K desde el segundo S, una cada 0,4 s
pulsa() { local s="$1" k="$2" n="$3" r="" i; for ((i = 0; i < n; i++)); do r="$r,$(echo "$s + $i * 0.4" | bc):$k"; done; echo "${r#,}"; }

# LOS DATOS: la biblioteca inventada y los ajustes de la escena (el cielo quieto: lo que se compara es el buscador)
datos() {   # NOMBRE [ajustes de rocola_os.txt]
  local d="$W/datos-$1"; python3 "$G/biblioteca.py" "$DATOS0" "$d" > /dev/null || return 1
  # (15-12-2026) lo de la 55 encendido de fabrica (F1-F27) en 0: aqui se prueba el buscador de antes de ellas (F14 y F22 se prueban en fv3 y fv4)
  printf 'cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n%b' "${2:-}" > "$d/rocola_os.txt"
  echo "$d"
}
# lo pedido de la semana: «AAAA-MM-DD|veces|ruta» con la noche de hoy (de 8 de la manana a 8 de la manana, hora de Mexico)
semana() {   # DATOS: pone rocola_semana.txt con cinco canciones pedidas (la mas pedida primero)
  local d="$1" dia; dia=$(TZ=America/Mexico_City date -d '8 hours ago' +%F)
  { echo "semana=1"
    echo "$dia|9|$d/musica/Los Bukis - Grandes Exitos/05 Navidad Sin Ti.mp3"
    echo "$dia|7|$d/musica/Juan Gabriel - Grandes Exitos/02 Amor Eterno.mp3"
    echo "$dia|5|$d/musica/Los Tigres del Norte - Grandes Exitos/01 La Puerta Negra.mp3"
    echo "$dia|3|$d/musica/Vicente Fernández - Grandes Exitos/01 Volver, Volver.mp3"
    echo "$dia|2|$d/musica/José José - Grandes Exitos/01 El Triste.mp3"; } > "$d/rocola_semana.txt"
}
# LA ROCOLA: abre NOMBRE DATOS "PULSA" SEGUNDOS [VAR=valor...]
abre() {
  local n="$1" d="$2" pulsa="$3" seg="$4"; shift 4
  local o="$W/$n"; mkdir -p "$o/run"
  ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_PANTALLA="${PANTALLA:-fuera:1024x768}" ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 TZ=America/Mexico_City \
      "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  ROCOLA=$!
  ( sleep "$seg"; kill -TERM $ROCOLA 2>/dev/null; sleep 30; kill -KILL $ROCOLA 2>/dev/null ) & VIG=$!
}
espera() { wait $ROCOLA; echo $? > "$W/$1/salio"; kill $VIG 2>/dev/null; wait $VIG 2>/dev/null; }
# las zonas de 1024x768: el panel (x24 y390 454x246), la fila de la correccion (x524 y127 476x20), los resultados (x524 y152 478x465) y las ayudas (y644)
PX=24; PY=390; PW=454; PH=246
CX=524; CY=127; CW=476; CH=22
ZX=524; ZY=152; ZW=478; ZH=465

for e in $escenas; do
  echo "== $e"
  case "$e" in
  semana)
    # SIN ESCRIBIR NADA: lo mas pedido de la semana; ABAJO tres veces (a la fila de ESPACIO) y una mas entra al panel; ABAJO elige el segundo; PONER lo pide; ARRIBA y ARRIBA vuelven a las teclas
    d=$(datos semana) || exit 1; semana "$d"
    P="$BASE,$(pulsa 10 $ABAJO 3),11.3:$ABAJO,12.8:$ABAJO,14.4:$PONER,16.8:$ARRIBA,17.2:$ARRIBA"
    abre semana "$d" "$P" 22 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 9.6 S-semana-0),$(cap 12.2 S-semana-1),$(cap 13.8 S-semana-2),$(cap 16 S-semana-3),$(cap 19 S-semana-4)"; espera semana; o="$W/semana"
    si "semana: sale con 0" test "$(cat $o/salio)" = 0
    c0=$(blanco "$(pic S-semana-0)" $PX $PY $PW $PH)
    si "semana: sin escribir nada el panel de lo mas pedido se dibuja bajo el teclado ($c0 puntos blancos)" bash -c "[ $c0 -gt 1500 ]"
    si "semana: ABAJO desde ESPACIO entra al primer renglon: el panel cambia ($(distintos "$(pic S-semana-0)" "$(pic S-semana-1)" $PX $PY $PW $PH 24) puntos distintos)" bash -c "[ $(distintos "$(pic S-semana-0)" "$(pic S-semana-1)" $PX $PY $PW $PH 24) -gt 300 ]"
    si "semana: otro ABAJO pasa al segundo renglon ($(distintos "$(pic S-semana-1)" "$(pic S-semana-2)" $PX $PY $PW $PH 24) puntos distintos)" bash -c "[ $(distintos "$(pic S-semana-1)" "$(pic S-semana-2)" $PX $PY $PW $PH 24) -gt 300 ]"
    si "semana: PONER pide la cancion (rocola_noche.txt cuenta «1» de Amor Eterno, que antes no estaba)" bash -c "grep -q '^1|.*Amor Eterno' '$d/rocola_noche.txt'"
    si "semana: tras PONER el panel sigue (PONER no cierra nada: $(blanco "$(pic S-semana-3)" $PX $PY $PW $PH) puntos blancos)" bash -c "[ $(blanco "$(pic S-semana-3)" $PX $PY $PW $PH) -gt 1500 ]"
    az2=$(blanco "$(pic S-semana-2)" $PX $PY $PW $PH); az4=$(blanco "$(pic S-semana-4)" $PX $PY $PW $PH)
    si "semana: con un renglon elegido el panel tiene su franja blanca ($az2 puntos blancos) y tras ARRIBA y ARRIBA (de vuelta en las teclas) ya no ($az4)" bash -c "[ $az2 -gt $ELEGIDO ] && [ $az4 -lt $SIN_ELEGIR ]" ;;
  raton)
    # CON EL RATON: un clic en un renglon de lo mas pedido de la semana es PONER (lo pide y el renglon queda elegido)
    d=$(datos raton) || exit 1; semana "$d"
    P="$BASE,12:clic:250:480"
    abre raton "$d" "$P" 18 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 10 S-raton-0),$(cap 14 S-raton-1)"; espera raton; o="$W/raton"
    si "raton: sale con 0" test "$(cat $o/salio)" = 0
    si "raton: un clic en el segundo renglon pide la cancion (rocola_noche.txt cuenta «1» de Amor Eterno)" bash -c "grep -q '^1|.*Amor Eterno' '$d/rocola_noche.txt'"
    si "raton: el renglon del clic queda elegido (su franja blanca: $(blanco "$(pic S-raton-1)" $PX $PY $PW $PH) puntos; antes del clic $(blanco "$(pic S-raton-0)" $PX $PY $PW $PH))" bash -c "[ $(blanco "$(pic S-raton-1)" $PX $PY $PW $PH) -gt $ELEGIDO ] && [ $(blanco "$(pic S-raton-0)" $PX $PY $PW $PH) -lt $SIN_ELEGIR ]" ;;
  completa)
    # MEDIO NOMBRE: «tigres» -> «Los Tigres del Norte» arriba; ABAJO (3 hasta ESPACIO, 1 mas entra) y PONER escribe el nombre; la eleccion pasa a la primera tarjeta; el subrayado
    d=$(datos completa) || exit 1
    P="$BASE,$(escribe 9.5 'tigres'),13:$ABAJO,13.4:$ABAJO,13.8:$ABAJO,14.2:$ABAJO,16.6:$PONER"
    abre completa "$d" "$P" 22 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 12.5 S-completa-0),$(cap 15 S-completa-1),$(cap 19 S-completa-2)" ROCOLA_BUSCADOR2_VUELCA="$W/completa-vuelca.txt"; espera completa; o="$W/completa"
    si "completa: sale con 0" test "$(cat $o/salio)" = 0
    c0=$(blanco "$(pic S-completa-0)" $PX $PY $PW $PH)
    si "completa: al escribir «tigres» salen sugerencias bajo el teclado ($c0 puntos blancos)" bash -c "[ $c0 -gt 200 ]"
    si "completa: lo escrito sale en blanco y lo demas mas tenue (hay puntos blancos y puntos grises en el panel)" bash -c "python3 -W ignore -c \"from PIL import Image;a=Image.open('$(pic S-completa-0)').convert('RGB').crop(($PX,$PY,$((PX+PW)),$((PY+PH))));d=list(a.getdata());b=sum(1 for p in d if min(p)>235);g=sum(1 for p in d if 160<p[0]<205 and 170<p[1]<215 and p[2]>215);import sys;sys.exit(0 if b>30 and g>30 else 1)\""
    si "completa: ABAJO entra al primer renglon: el panel cambia ($(distintos "$(pic S-completa-0)" "$(pic S-completa-1)" $PX $PY $PW $PH 24) puntos distintos)" bash -c "[ $(distintos "$(pic S-completa-0)" "$(pic S-completa-1)" $PX $PY $PW $PH 24) -gt 300 ]"
    si "completa: PONER escribe el nombre entero (la bitacora del motor cuenta una busqueda de «los tigres del norte»)" bash -c "grep -q 'los tigres del norte' '$d/rocola_os_bitacora.txt' || grep -q '^los tigres del norte' '$W/completa-vuelca.txt'"
    si "completa: despues de PONER la eleccion esta en la primera tarjeta (el aro blanco de la tarjeta de arriba a la izquierda)" bash -c "python3 -W ignore -c \"from PIL import Image;a=Image.open('$(pic S-completa-2)').convert('RGB').crop(($ZX,$ZY,$((ZX+240)),$((ZY+110))));import sys;sys.exit(0 if sum(1 for p in a.getdata() if min(p)>235)>150 else 1)\""
    si "completa: las tarjetas salen con lo escrito subrayado palabra por palabra (hay puntos de resalte ambar en la zona de resultados: $(ambar "$(pic S-completa-2)" $ZX $ZY $ZW $ZH))" bash -c "[ $(ambar "$(pic S-completa-2)" $ZX $ZY $ZW $ZH) -gt 40 ]" ;;
  corrige)
    # CON UNA FALTA: «jose josr» no esta tal cual: «¿QUISISTE DECIR?» en ambar, el renglon de la correccion ambar y «Resultados de «José José»  (escribiste «jose josr»)»; con un apodo (el archivo de apodos de fabrica trae «el rey»? se prueba con un apodo puesto a mano)
    d=$(datos corrige) || exit 1
    printf 'tigres = los tigres del norte\n' > "$d/rocola_apodos.txt"
    P="$BASE,$(escribe 9.5 'jose josr'),15:$REGRESA"
    abre corrige "$d" "$P" 24 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 13 S-corrige-0)" ROCOLA_BUSCADOR2_VUELCA="$W/corrige-vuelca.txt"; espera corrige; o="$W/corrige"
    si "corrige: sale con 0" test "$(cat $o/salio)" = 0
    a1=$(ambar "$(pic S-corrige-0)" $PX $PY $PW $PH); a2=$(ambar "$(pic S-corrige-0)" $CX $CY $CW $CH)
    si "corrige: la cabecera y el renglon de la correccion salen en ambar bajo el teclado ($a1 puntos ambar en el panel)" bash -c "[ $a1 -gt 120 ]"
    si "corrige: encima de las tarjetas sale «Resultados de «...»  (escribiste «jose josr»)» con el nombre en ambar ($a2 puntos ambar en su fila)" bash -c "[ $a2 -gt 40 ]" ;;
  apagado)
    # CON sugerencias=0: ni panel ni linea de correccion ni subrayado nuevo; ABAJO desde ESPACIO no hace nada (como hoy: la eleccion se queda en ESPACIO)
    d=$(datos apagado 'sugerencias=0\n') || exit 1; semana "$d"
    P="$BASE,$(pulsa 10 $ABAJO 3),11.3:$ABAJO,12.1:$ABAJO,$(escribe 13.5 'jose josr')"
    abre apagado "$d" "$P" 20 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 9.6 S-apagado-0),$(cap 12.6 S-apagado-1),$(cap 17.5 S-apagado-2)"; espera apagado; o="$W/apagado"
    si "apagado: sale con 0" test "$(cat $o/salio)" = 0
    c0=$(blanco "$(pic S-apagado-0)" $PX $PY $PW $PH)
    si "apagado: bajo el teclado no hay panel ($c0 puntos blancos en el hueco; sin escribir)" bash -c "[ $c0 -lt 60 ]"
    si "apagado: ABAJO desde ESPACIO no hace nada: bajo el teclado sigue sin haber nada ($(blanco "$(pic S-apagado-1)" $PX $PY $PW $PH) puntos blancos)" bash -c "[ $(blanco "$(pic S-apagado-1)" $PX $PY $PW $PH) -lt 60 ]"
    si "apagado: con una falta no sale la linea de la correccion ni nada ambar ($(ambar "$(pic S-apagado-2)" $CX $CY $CW $CH) puntos ambar en su fila)" bash -c "[ $(ambar "$(pic S-apagado-2)" $CX $CY $CW $CH) -lt 5 ]" ;;
  xp)
    # SIN ROCOLA_OS: el buscador de XP tal cual (sin panel, sin linea de correccion)
    d=$(datos xp) || exit 1; rm -f "$d/rocola_os.txt"; semana "$d"
    P="$BASE,$(pulsa 10 $ABAJO 3),11.3:$ABAJO,$(escribe 13.5 'jose josr')"
    abre xp "$d" "$P" 20 ROCOLA_CAPTURA="$(cap 9.6 S-xp-0),$(cap 12.6 S-xp-1),$(cap 17.5 S-xp-2)"; espera xp; o="$W/xp"
    si "xp: sale con 0" test "$(cat $o/salio)" = 0
    si "xp: bajo el teclado no hay panel ($(blanco "$(pic S-xp-0)" $PX $PY $PW $PH) puntos blancos en el hueco)" bash -c "[ $(blanco "$(pic S-xp-0)" $PX $PY $PW $PH) -lt 60 ]"
    si "xp: ABAJO desde ESPACIO no hace nada ($(blanco "$(pic S-xp-1)" $PX $PY $PW $PH) puntos blancos)" bash -c "[ $(blanco "$(pic S-xp-1)" $PX $PY $PW $PH) -lt 60 ]" ;;
  vacia)
    # SIN NINGUNA PEDIDA (sin rocola_semana.txt): sin escribir, el panel no se dibuja; con letras que no se parecen a nada, «Nada parecido»
    d=$(datos vacia) || exit 1
    P="$BASE,$(escribe 10 'zzzqx')"
    abre vacia "$d" "$P" 18 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 9.6 S-vacia-0),$(cap 14 S-vacia-1)"; espera vacia; o="$W/vacia"
    si "vacia: sale con 0" test "$(cat $o/salio)" = 0
    si "vacia: sin pedidas y sin escribir, bajo el teclado no hay panel ($(blanco "$(pic S-vacia-0)" $PX $PY $PW $PH) puntos blancos)" bash -c "[ $(blanco "$(pic S-vacia-0)" $PX $PY $PW $PH) -lt 60 ]"
    si "vacia: con «zzzqx» el panel dice que no hay nada parecido ($(distintos "$(pic S-vacia-0)" "$(pic S-vacia-1)" $PX $PY $PW 70 24) puntos distintos en su cabecera y su aviso)" bash -c "[ $(distintos "$(pic S-vacia-0)" "$(pic S-vacia-1)" $PX $PY $PW 70 24) -gt 200 ]" ;;
  grande)
    # LA MISMA ESCENA A 1920x1080: solo la captura del panel con un renglon elegido
    d=$(datos grande) || exit 1; semana "$d"
    P="$BASE,$(pulsa 10 $ABAJO 3),11.3:$ABAJO"
    PANTALLA=fuera:1920x1080 abre grande "$d" "$P" 20 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 13 S-grande-0)"; espera grande; o="$W/grande"
    si "grande: sale con 0" test "$(cat $o/salio)" = 0
    si "grande: la captura existe y el panel se ve bajo el teclado" bash -c "[ -s '$(pic S-grande-0)' ] && [ $(blanco "$(pic S-grande-0)" 41 670 789 240) -gt 1500 ]" ;;
  letras)
    # LAS LETRAS MAS GRANDES DE LAS TARJETAS (5-12-2026, RocolaOs.BuscadorLetraGrande.cs): «los tigres» (su artista en dos renglones, canciones de titulo largo partido en dos y la duracion a la
    # derecha del rotulo) y «amor» (canciones y discos); y otra corrida con una cancion pedida (la marquita «EN COLA» en el rincon de la duracion). Con PANTALLA=fuera:1280x1024 se ve a la
    # medida del bar; las capturas con CAPTURAS (las de antes y despues se comparan a ojo)
    d=$(datos letras) || exit 1
    P="$BASE,$(escribe 9.5 'los tigres'),$(pulsa 15 8 10),$(escribe 17 'amor')"
    abre letras "$d" "$P" 22 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 13 S-letras-artista),$(cap 20 S-letras-amor)"; espera letras; o="$W/letras"
    si "letras: sale con 0" test "$(cat $o/salio)" = 0
    si "letras: las dos capturas existen" bash -c "[ -s '$(pic S-letras-artista)' ] && [ -s '$(pic S-letras-amor)' ]"
    d=$(datos letrascola) || exit 1
    P="$BASE,$(escribe 9.5 'los tigres'),$(pulsa 14 $DER 14),20:$DER,20.8:$PONER,21.5:67,22.2:$ABAJO,23:$PONER"
    abre letrascola "$d" "$P" 29 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 26 S-letras-cola)"; espera letrascola; o="$W/letrascola"
    si "letras: sale con 0 (con una pedida)" test "$(cat $o/salio)" = 0
    si "letras: la captura con la pedida existe" bash -c "[ -s '$(pic S-letras-cola)' ]" ;;
  quieto)
    # LA IMAGEN QUIETA, CADA TECLA SIN REHACER LAS TECLAS (R1): una frase tecleada letra a letra, con los dos caminos comparados byte a byte en cada horneado
    for med in 1024x768 1920x1080; do
      n="quieto-$med"; d=$(datos "$n") || exit 1; semana "$d"
      P="$BASE,$(escribe 9.5 'los tigres del norte puerta negra'),$(pulsa 19 $ABAJO 6),$(pulsa 22 $ARRIBA 5),$(escribe 25 'a'),$(escribe 27 'jose josr')"
      PANTALLA=fuera:$med abre "$n" "$d" "$P" 36 ROCOLA_OS=1 ROCOLA_SUG_COMPARA=1 ROCOLA_SUG_CPU=1; espera "$n"; o="$W/$n"
      b="$d/rocola_os_bitacora.txt"
      si "quieto $med: sale con 0" test "$(cat $o/salio)" = 0
      lin=$(grep -h '\[sugerencias\]' "$b" | tail -1)
      cmp=$(echo "$lin" | sed -n 's/.*comparadas con la entera de siempre \([0-9]*\) (\([0-9]*\) parciales), distintas \([0-9]*\) .*sin poder comparar \([0-9]*\).*/\1 \2 \3 \4/p')
      sim=$(echo "$lin" | sed -n 's/.*sobre una copia: \([0-9]*\), distintas de la entera \([0-9]*\).*/\1 \2/p')
      enteras=$(echo "$lin" | sed -n 's/.*la imagen quieta: \([0-9]*\) hornadas enteras y \([0-9]*\) solo del panel.*/\1/p')
      parc=$(echo "$lin" | sed -n 's/.*la imagen quieta: \([0-9]*\) hornadas enteras y \([0-9]*\) solo del panel.*/\2/p')
      si "quieto $med: lo que queda en la imagen tras rehacer solo el panel es lo MISMO, byte a byte, que rehacerla entera (comparaciones, parciales, distintas, sin comparar: $cmp)" bash -c "set -- $cmp; [ \"\${1:-0}\" -ge 20 ] && [ \"\${2:-0}\" -ge 15 ] && [ \"\${3:-1}\" = 0 ] && [ \"\${4:-1}\" = 0 ]"
      si "quieto $med: y sobre una copia de la hornada anterior tambien (parciales y distintas: $sim)" bash -c "set -- $sim; [ \"\${1:-0}\" -ge 15 ] && [ \"\${2:-1}\" = 0 ]"
      si "quieto $med: pocas hornadas son enteras (las del principio y las de un renglon elegido) ($enteras) y las demas teclas rehacen solo el panel ($parc)" bash -c "[ \"${enteras:-99}\" -le 12 ] && [ \"${parc:-0}\" -ge 15 ]"
      grep -h '\[sugerencias\]' "$b" | tail -1 | sed 's/^/      /' | cut -c1-900
    done ;;
  *) echo "no conozco la escena $e" ;;
  esac
done
echo
echo "TOTAL: $bien BIEN, $mal MAL"
[ "$mal" = 0 ]
