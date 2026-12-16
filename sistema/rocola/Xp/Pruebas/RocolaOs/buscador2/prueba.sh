#!/bin/bash
# LA PRUEBA DEL BUSCADOR NUEVO (Rocola OS, encargo M: RocolaOs/RocolaOs.Buscador2*.cs; REDISENO_BUSCADOR/PROPUESTA.md, B1-B8).
#   bash prueba.sh PROGRAMA [escenas...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   W: la carpeta de trabajo (por defecto /root/rocola-trabajo/fase11/buscador2/prueba; se rehace)
#   CAPTURAS: si se pone, las capturas van ahi (PNG)
#   CATALOGO: un catalogo de verdad (rocola_catalogo.txt o .tsv.gz) para los tiempos; sin el, uno sintetico del mismo tamano
# escenas: orden (la orden --prueba-buscador2: las cuentas contra motor.js, el motor entero, lo nuevo, los tiempos y la memoria) rocola (la rocola
#   entera fuera de pantalla: se abre el buscador y se escribe «loz ejenplos», con una falta en cada palabra, que XP no encuentra y el motor nuevo si:
#   la bitacora dice que armo su indice y cuenta la busqueda al cerrarse, y la captura ensena las tarjetas) apagado (lo mismo con buscador2=0: XP, sin
#   indice y sin resultados) igual (con la funcion apagada, y sin ROCOLA_OS, las MISMAS listas que XP en una docena de busquedas (las 40 y en su orden, de los
#   vuelcos de ROCOLA_BUSCADOR2_VUELCA) y las capturas de la zona de resultados casi iguales) y nuevo (la misma docena con el motor nuevo: solo las capturas, y que haya resultados) y pedidas (B5 y B6: «los bukis» con y
#   sin lo pedido en rocola_stats.txt: el artista primero y enseguida sus canciones, las mas pedidas antes; con lo pedido el orden cambia)
# Las escenas de la rocola entera corren con datos INVENTADOS: una carpeta por artista de musica.tsv con MP3 inventados (biblioteca.py) y sin Spotify.
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-orden rocola apagado igual nuevo pedidas}"
W=${W:-/root/rocola-trabajo/fase11/buscador2/prueba}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
CAPTURAS=${CAPTURAS:-}
CATALOGO=${CATALOGO:-}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"; [ -n "$CAPTURAS" ] && mkdir -p "$CAPTURAS"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
nocontiene() { ! grep -qF -- "$2" "$1" 2>/dev/null; }
# distintos A B X Y W H U: cuantos puntos difieren mas de U entre las dos capturas en el rectangulo
distintos() { python3 -W ignore -c "import sys;from PIL import Image,ImageChops;a=Image.open(sys.argv[1]).convert('RGB');b=Image.open(sys.argv[2]).convert('RGB');x,y,w,h,u=map(int,sys.argv[3:8]);d=ImageChops.difference(a.crop((x,y,x+w,y+h)),b.crop((x,y,x+w,y+h)));print(sum(1 for p in d.getdata() if max(p)>u))" "$@" 2>/dev/null || echo 999999; }
# vacio A X Y W H: cuantos puntos de la zona no son del fondo mas oscuro (para saber si hay tarjetas)
claro() { python3 -W ignore -c "import sys;from PIL import Image;a=Image.open(sys.argv[1]).convert('RGB');x,y,w,h=map(int,sys.argv[2:6]);u=int(sys.argv[6]) if len(sys.argv)>6 else 330;c=a.crop((x,y,x+w,y+h));print(sum(1 for p in c.getdata() if sum(p)>u))" "$@" 2>/dev/null || echo 0; }
# vuelca_cmp A B Q1 Q2...: de las dos listas apuntadas (ROCOLA_BUSCADOR2_VUELCA), para cada consulta Q la ULTIMA lista que quedo (el cuerpo es «cuantas<TAB>Tipo:Nombre;;...»);
# imprime «iguales N distintas M faltan K» (faltan: consultas que no estan en alguna) y, de las distintas, la primera
vuelca_cmp() { python3 - "$@" <<'PY'
import sys
def lee(p):
    d = {}
    try:
        for l in open(p, encoding="utf-8"):
            l = l.rstrip("\n"); f = l.split("\t", 2)
            if len(f) == 3: d[f[0]] = (f[1], f[2])
    except OSError: pass
    return d
a, b = lee(sys.argv[1]), lee(sys.argv[2]); ig = di = fa = 0; ej = ""
for q in sys.argv[3:]:
    if q not in a or q not in b: fa += 1; continue
    if a[q] == b[q]: ig += 1
    else:
        di += 1
        if not ej: ej = q + ": " + a[q][0] + " contra " + b[q][0]
print("iguales %d distintas %d faltan %d %s" % (ig, di, fa, ej))
PY
}
# vuelca_dato ARCHIVO CONSULTA n|primera: de la ULTIMA lista apuntada para esa consulta, cuantas hay o su primera («Tipo:Nombre»)
vuelca_dato() { python3 - "$@" <<'PY'
import sys
ult = None
try:
    for l in open(sys.argv[1], encoding="utf-8"):
        f = l.rstrip("\n").split("\t", 2)
        if len(f) == 3 and f[0] == sys.argv[2]: ult = f
except OSError: pass
if ult is None: print(-1 if sys.argv[3] == "n" else "")
elif sys.argv[3] == "n": print(ult[1])
else: print(ult[2].split(";;")[0])
PY
}
cap() { [ -n "$CAPTURAS" ] && echo "$1:$CAPTURAS/$2.png" || echo "$1:$W/$2.png"; }
# teclas: letras (ASCII - 32), cifras y espacio como son, una cada 0,25 s desde el segundo S; borra N letras (REGRESAR) cada 0,2 s
escribe() { local s="$1" pal="$2" r="" i c; for ((i = 0; i < ${#pal}; i++)); do c=$(printf '%d' "'${pal:$i:1}"); [ "$c" -ge 97 ] && c=$((c - 32)); r="$r,$(echo "$s + $i * 0.25" | bc):$c"; done; echo "${r#,}"; }
borra() { local s="$1" n="$2" r="" i; for ((i = 0; i < n; i++)); do r="$r,$(echo "$s + $i * 0.2" | bc):27"; done; echo "${r#,}"; }
BASE="7:67,8:27+38"

# LOS DATOS: la biblioteca inventada y los ajustes de la escena
datos() {   # NOMBRE [ajustes de rocola_os.txt]
  local d="$W/datos-$1"; python3 "$G/biblioteca.py" "$DATOS0" "$d" > /dev/null || return 1
  # el cielo quieto: lo que se compara es el buscador, no las nubes ni los copos (como en la bateria catalogo)
  # (15-12-2026) lo de la 55 encendido de fabrica (F1-F27) en 0: aqui se prueba el buscador de antes de ellas (F14 y F22 se prueban en fv3 y fv4)
  printf 'cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n%b' "${2:-}" > "$d/rocola_os.txt"
  echo "$d"
}
# LA ROCOLA: abre NOMBRE DATOS "PULSA" SEGUNDOS [VAR=valor...]
abre() {
  local n="$1" d="$2" pulsa="$3" seg="$4"; shift 4
  local o="$W/$n"; mkdir -p "$o/run"
  ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 TZ=America/Mexico_City \
      "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  ROCOLA=$!
  ( sleep "$seg"; kill -TERM $ROCOLA 2>/dev/null; sleep 30; kill -KILL $ROCOLA 2>/dev/null ) & VIG=$!
}
espera() { wait $ROCOLA; echo $? > "$W/$1/salio"; kill $VIG 2>/dev/null; wait $VIG 2>/dev/null; }

# la docena de busquedas (todas con acierto literal en la biblioteca inventada: XP las encuentra) y las capturas de cada una
# (sin la letra «c»: su tecla, la 67, es la moneda de la rocola y no escribe; ni las flechas, 37 a 40)
QS=("jose" "los" "amor eterno" "mana" "tigres" "a" "el" "rey" "mi mayor" "juan" "selena flor" "ramon")
# pulsa y capturas de la docena: cada busqueda se escribe, 1,4 s despues se captura y se borra
docena() {   # PREFIJO: deja en las variables PULSA_D y CAP_D lo que pasarle a abre
  local t=9.5 k q r="$BASE" c=""
  for ((k = 0; k < ${#QS[@]}; k++)); do
    q="${QS[$k]}"; r="$r,$(escribe $t "$q")"
    t=$(echo "$t + ${#q} * 0.25 + 1.4" | bc); c="$c,$(cap $t "$1-$(printf '%02d' $k)")"
    t=$(echo "$t + 0.2" | bc); r="$r,$(borra $t ${#q})"; t=$(echo "$t + ${#q} * 0.2 + 0.8" | bc)
  done
  PULSA_D="$r"; CAP_D="${c#,}"; FIN_D=$(echo "$t + 10" | bc)
}
# la zona de resultados a 1024x768 (la de las tarjetas: x524 y152, 478x465)
ZX=524; ZY=152; ZW=478; ZH=465

for e in $escenas; do
  echo "== $e"
  case "$e" in
  orden)
    # LA ORDEN: las cuentas, el motor, lo nuevo, los tiempos y la memoria; su ultimo renglon dice RESULTADO: N BIEN, M MAL
    mkdir -p "$W/orden/datos"
    ROCOLA_OS=1 ROCOLA_DATOS="$W/orden/datos" ROCOLA_PANTALLA=fuera:64x64 "${RX[@]}" --prueba-buscador2 "$G" ${CATALOGO:+"$CATALOGO"} > "$W/orden/salida.txt" 2>&1
    echo $? > "$W/orden/salio"
    grep -E '^(BIEN|MAL) |^      |^-- |^RESULTADO' "$W/orden/salida.txt"
    si "orden: sale con 0 y ninguna comprobacion mal" bash -c "[ \"\$(cat '$W/orden/salio')\" = 0 ] && grep -qE '^RESULTADO: [0-9]+ BIEN, 0 MAL' '$W/orden/salida.txt'"
    si "orden: sin la funcion (sin ROCOLA_OS) la orden no estorba: --prueba-buscador2 sin ROCOLA_OS tambien corre" bash -c "mkdir -p '$W/orden/datos2' && ROCOLA_DATOS='$W/orden/datos2' ROCOLA_PANTALLA=fuera:64x64 ${RX[*]} --prueba-buscador2 '$G' > '$W/orden/sin.txt' 2>&1; grep -qE '^RESULTADO: [0-9]+ BIEN, 0 MAL' '$W/orden/sin.txt'" ;;
  rocola)
    # LA ROCOLA ENTERA CON EL MOTOR NUEVO: «loz ejenplos» (dos palabras con falta o sonido: XP no encuentra nada, que pide UNA errata y solo si nada casa literal)
    d=$(datos rocola) || exit 1
    # (con la biblioteca de musica.tsv: «los angeles azules» es la que se parece; «loz anheles asules» tiene una falta o un sonido en cada palabra)
    abre rocola "$d" "$BASE,$(escribe 9.5 'loz anheles asules')" 20 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 17 rocola-loz-anheles)" ROCOLA_BUSCADOR2_VUELCA="$W/rocola-vuelca.txt"
    espera rocola; o="$W/rocola"
    si "rocola: sale con 0" test "$(cat $o/salio)" = 0
    si "rocola: la bitacora dice que armo el indice del buscador nuevo" contiene "$d/rocola_os_bitacora.txt" "el indice del buscador nuevo:"
    si "rocola: la bitacora dice que creo el archivo de apodos de ejemplo" contiene "$d/rocola_os_bitacora.txt" "rocola_apodos.txt no existia"
    si "rocola: el archivo de apodos esta en los datos (para el gestor de archivos) y todo comentado" bash -c "[ -f '$d/rocola_apodos.txt' ] && ! grep -vq '^#' '$d/rocola_apodos.txt'"
    si "rocola: al cerrarse la bitacora cuenta las busquedas del motor nuevo y la ultima consulta, con aciertos" bash -c "grep -E '\[buscador2\] hizo [1-9][0-9]* busquedas; la ultima «loz anheles asules» con [1-9][0-9]* aciertos en ' '$d/rocola_os_bitacora.txt' > /dev/null"
    si "rocola: la lista de resultados de «loz anheles asules» tiene al artista «Los Ángeles Azules» primero y sus canciones ($(vuelca_dato $W/rocola-vuelca.txt 'loz anheles asules' n) en total)" bash -c "[ \"$(vuelca_dato $W/rocola-vuelca.txt 'loz anheles asules' primera)\" = '0:Los Ángeles Azules' ] && [ $(vuelca_dato $W/rocola-vuelca.txt 'loz anheles asules' n) -ge 5 ]"
    si "rocola: la captura ensena las tarjetas ($(claro "${CAPTURAS:-$W}/rocola-loz-anheles.png" $ZX $ZY $ZW $ZH 450) puntos claros en la zona de resultados)" bash -c "[ $(claro "${CAPTURAS:-$W}/rocola-loz-anheles.png" $ZX $ZY $ZW $ZH 450) -gt 5000 ]" ;;
  apagado)
    # LO MISMO CON LA FUNCION APAGADA: XP, sin indice del motor, sin la busqueda contada y sin tarjetas para lo escrito
    d=$(datos apagado 'buscador2=0\nbuscador_letra=0\n') || exit 1
    abre apagado "$d" "$BASE,$(escribe 9.5 'loz anheles asules')" 20 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 17 apagado-loz-anheles)" ROCOLA_BUSCADOR2_VUELCA="$W/apagado-vuelca.txt"
    espera apagado; o="$W/apagado"
    si "apagado: sale con 0" test "$(cat $o/salio)" = 0
    si "apagado: la bitacora no dice que armo ningun indice" nocontiene "$d/rocola_os_bitacora.txt" "el indice del buscador nuevo"
    si "apagado: no crea el archivo de apodos" bash -c "[ ! -f '$d/rocola_apodos.txt' ]"
    si "apagado: la bitacora no habla del buscador nuevo" nocontiene "$d/rocola_os_bitacora.txt" "[buscador2]"
    si "apagado: XP no encuentra nada con tantas faltas (la lista de «loz anheles asules» queda con $(vuelca_dato $W/apagado-vuelca.txt 'loz anheles asules' n) resultados y la zona de resultados casi sin puntos claros: $(claro "${CAPTURAS:-$W}/apagado-loz-anheles.png" $ZX $ZY $ZW $ZH 450))" bash -c "[ $(vuelca_dato $W/apagado-vuelca.txt 'loz anheles asules' n) = 0 ] && [ $(claro "${CAPTURAS:-$W}/apagado-loz-anheles.png" $ZX $ZY $ZW $ZH 450) -lt 3500 ]" ;;
  igual)
    # APAGADO = XP: la docena de busquedas, sin ROCOLA_OS y con ROCOLA_OS=1 y buscador2=0: las mismas tarjetas (la zona de resultados igual)
    docena xp
    d=$(datos xp) || exit 1; rm -f "$d/rocola_os.txt"
    abre xp "$d" "$PULSA_D" "$FIN_D" ROCOLA_CAPTURA="$CAP_D" ROCOLA_BUSCADOR2_VUELCA="$W/xp-vuelca.txt"; espera xp
    docena apa
    d=$(datos apa 'buscador2=0\nbuscador_letra=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n')   # (15-12-2026) y lo de la 55 encendido de fabrica, apagado: compara con XP || exit 1
    abre apa "$d" "$PULSA_D" "$FIN_D" ROCOLA_OS=1 ROCOLA_CAPTURA="$CAP_D" ROCOLA_BUSCADOR2_VUELCA="$W/apa-vuelca.txt"; espera apa
    si "igual: las dos salen con 0" bash -c "[ \"\$(cat $W/xp/salio)\" = 0 ] && [ \"\$(cat $W/apa/salio)\" = 0 ]"
    r=$(vuelca_cmp "$W/xp-vuelca.txt" "$W/apa-vuelca.txt" "${QS[@]}"); echo "   $r"
    si "igual: con la funcion apagada, las MISMAS listas (las 40 y en su orden) que XP en las ${#QS[@]} busquedas ($r)" bash -c "[ \"${r%% distintas*}\" = \"iguales ${#QS[@]}\" ] && echo '$r' | grep -q 'faltan 0'"
    for ((k = 0; k < ${#QS[@]}; k++)); do
      n=$(printf '%02d' $k); A="$W/xp-$n.png"; B="$W/apa-$n.png"; [ -n "$CAPTURAS" ] && { A="$CAPTURAS/xp-$n.png"; B="$CAPTURAS/apa-$n.png"; }
      c=$(claro "$A" $ZX $ZY $ZW $ZH)
      si "igual: «${QS[$k]}»: las mismas tarjetas con XP y con la funcion apagada (${c} puntos claros; $(distintos "$A" "$B" $ZX $ZY $ZW $ZH 24) distintos)" bash -c "[ \$(python3 -W ignore -c \"import sys;from PIL import Image,ImageChops;a=Image.open(sys.argv[1]).convert('RGB');b=Image.open(sys.argv[2]).convert('RGB');d=ImageChops.difference(a.crop(($ZX,$ZY,$ZX+$ZW,$ZY+$ZH)),b.crop(($ZX,$ZY,$ZX+$ZW,$ZY+$ZH)));print(sum(1 for p in d.getdata() if max(p)>24))\" '$A' '$B') -lt 700 ]"
    done ;;
  nuevo)
    # LA MISMA DOCENA CON EL MOTOR NUEVO (solo se miran las capturas a ojo y que haya resultados; el orden ya no es el de XP a proposito)
    docena nue
    d=$(datos nue) || exit 1
    abre nue "$d" "$PULSA_D" "$FIN_D" ROCOLA_OS=1 ROCOLA_CAPTURA="$CAP_D" ROCOLA_BUSCADOR2_VUELCA="$W/nue-vuelca.txt"; espera nue
    si "nuevo: sale con 0" test "$(cat $W/nue/salio)" = 0
    si "nuevo: el motor nuevo hizo las busquedas (la bitacora al cerrar: mas de 30)" bash -c "grep -E '\[buscador2\] hizo ([3-9][0-9]|[1-9][0-9]{2,}) busquedas' '$d/rocola_os_bitacora.txt' > /dev/null"
    for ((k = 0; k < ${#QS[@]}; k++)); do
      n=$(printf '%02d' $k); B="$W/nue-$n.png"; [ -n "$CAPTURAS" ] && B="$CAPTURAS/nue-$n.png"
      si "nuevo: «${QS[$k]}» sale con resultados ($(vuelca_dato $W/nue-vuelca.txt "${QS[$k]}" n) en la lista, la primera «$(vuelca_dato $W/nue-vuelca.txt "${QS[$k]}" primera)»)" bash -c "[ $(vuelca_dato $W/nue-vuelca.txt "${QS[$k]}" n) -gt 0 ]"
    done ;;
  pedidas)
    # B5 y B6 EN LA ROCOLA ENTERA: «los bukis» (el artista y sus canciones); con lo pedido (rocola_stats.txt: una cancion 9 veces, otra 4) las mas pedidas van antes
    d=$(datos sinpedidas) || exit 1
    abre sinpedidas "$d" "$BASE,$(escribe 9.5 'los bukis')" 18 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 15 pedidas-sin)"; espera sinpedidas
    d2=$(datos conpedidas) || exit 1
    m="$d2/musica/Los Bukis - Grandes Exitos"
    printf 'ROCOLA-STATS v1\ntotal-reproducciones=13\n[CANCIONES]\n9|%s\n4|%s\n[ARTISTAS]\n13|Los Bukis\n' "$m/05 Navidad Sin Ti.mp3" "$m/06 Necesito una Compañera.mp3" > "$d2/rocola_stats.txt"
    abre conpedidas "$d2" "$BASE,$(escribe 9.5 'los bukis')" 18 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 15 pedidas-con)"; espera conpedidas
    A="$W/pedidas-sin.png"; B="$W/pedidas-con.png"; [ -n "$CAPTURAS" ] && { A="$CAPTURAS/pedidas-sin.png"; B="$CAPTURAS/pedidas-con.png"; }
    si "pedidas: las dos salen con 0" bash -c "[ \"\$(cat $W/sinpedidas/salio)\" = 0 ] && [ \"\$(cat $W/conpedidas/salio)\" = 0 ]"
    si "pedidas: sin lo pedido hay tarjetas (artista y sus canciones)" bash -c "[ $(claro "$A" $ZX $ZY $ZW $ZH) -gt 3000 ]"
    si "pedidas: con lo pedido el orden de las tarjetas cambia ($(distintos "$A" "$B" $ZX $ZY $ZW $ZH 24) puntos distintos)" bash -c "[ $(distintos "$A" "$B" $ZX $ZY $ZW $ZH 24) -gt 800 ]" ;;
  *) echo "no conozco la escena $e" ;;
  esac
done
echo
echo "TOTAL: $bien BIEN, $mal MAL"
[ "$mal" = 0 ]
