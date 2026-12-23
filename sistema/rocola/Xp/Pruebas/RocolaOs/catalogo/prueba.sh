#!/bin/bash
# LA PRUEBA DEL CATALOGO DE SPOTIFY (fase 11, grupo catalogo: RocolaOs/RocolaOs.SpotifyCatalogo*.cs; FASE11_catalogo.md). La rocola entera,
# fuera de pantalla, sin sonido, con datos INVENTADOS (los de partida de las escenas de ventanas, DATOS0) y la API web de Spotify FALSA
# (ApiFalsa/, en 127.0.0.1, con artistas, discos y canciones de mentira). Las teclas, con ROCOLA_PULSA (codigos de Windows: las del datos0
# son arriba 38, abajo 40, izq 37, der 39, poner 13, regresar 27, moneda 67).
#   bash prueba.sh PROGRAMA [escenas...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   API: la carpeta con api-falsa.dll (por defecto /root/rocola-trabajo/fase11/catalogo/api-falsa; se compila si falta o si cambio)
#   W: la carpeta de trabajo (por defecto /root/rocola-trabajo/fase11/catalogo/prueba; se rehace)
#   CAPTURAS: si se pone, las capturas para el dueno van ahi (PNG)
# escenas: apagado cero busca mezcla disco artista fallos cuenta sinsesion suena llavemala reabre sinred (las del catalogo) y pared
#   canciones todos unida atajos pared429 (las de las paredes del buscador, grupo paredes-buscador: FASE11_paredes-buscador.md) y mantenido tiempo
#   (las de su revision: el rojo mantenido; la atraccion, la moneda y el buscador cerrado por tiempo) y hojea (la de la revision
#   cuota-hilos-y-fallos: hojear deprisa una pared de 17 paginas con la red lenta, y un 503 a media pared) y atajos503 (los atajos de SP9
#   que no llegaron por un 503 se vuelven a pedir al abrir el buscador pasado un minuto) y sinllave ayuda (la 2a revision funcionamiento-y-reglas:
#   el modo encendido sin llaves es XP; la ayuda con ROJO+ABAJO en medio de la pila) y miente portadas (la 2a pasada de cuota-hilos-y-fallos:
#   el «total» de search que dice de mas no hace pedir solo hasta el final; las portadas que no se bajaron por la red se vuelven a pedir);
#   y inactivo (22-11-2026: lo que se queda abierto del buscador se cierra solo) y cargando (23-11-2026: con Spotify lento el buscador no
#   ensena lo de antes: «Buscando…», el anillo de carga y «Cargando…», y todo junto al llegar) y siempre (23-11-2026: un disco o un artista tuyo elegido
#   en el buscador abre siempre el disco dentro del buscador o una pared del buscador, nunca la pared de verdad); todas, de fabrica
#   y colgada y recorte (24-11-2026, revision de mejoras: A3 la API que no contesta se recuerda «sin red» y no ocupa el hilo; A8 el recorte de /run); la escena
#   y sinanidar (26-11-2026: ni otro buscador ni la estrella dentro de lo del buscador: g279, g280); la escena
#   y dorado sindorado sinmejores (1-12-2026: el disco dorado «Lo mejor de ARTISTA», primera casilla de la pared de un artista, con una cancion tuya;
#   lo mismo con disco_dorado=0; y que el atajo «LAS MEJORES CANCIONES DE...» ya no existe; g670-g673; RocolaOs.DiscoDorado.cs; sustituyen a mejores, mejoresn y
#   mejoresteclas, y la escena atajos ya no lleva la flecha derecha del atajo quitado); la escena
#   cuenta (A1) ya NO espera las peticiones de la cuenta (la letra ♫ no esta en la pared: ni se piden), y sinred prueba el «sin red» recordado
# (27-11-2026, las seis mejoras de Spotify que el dueno eligio: FASE11_paredes-buscador.md, ultima seccion, y FASE11_hoja-spotify.md) las escenas
#   repetidas (la misma cancion en tu musica y en Spotify sale una vez), ediciones (sin ediciones repetidas en la pared y «Canciones de» filtrado),
#   teclea (esperar mas tras la ultima letra), memoria (lo que contesto Spotify, en disco: 4 arranques, el 4.o con los archivos truncados) y hoja (la seccion «Spotify» de Ctrl+F3 -
#   su hoja interior «det», y el mando de paginas por letra -; antes la hoja Spotify de Ctrl+F4; con su captura a 1024x768); usan /control/nuevas de la API falsa
# (1-12-2026, el buscador nuevo, encargo S: lo de Spotify en el buscador nuevo; RocolaOs.BuscadorEspera.cs) las escenas espera (lo del disco al instante, UNA pregunta a
#   los 400 ms de la ultima tecla y ya corregida, las casillas «Buscando en Spotify» reservadas, lo de arriba que no se mueve al llegar y la 2.a vez sin pregunta ni casillas;
#   tambien a 1920x1080 en espera1080) y viejo (con buscador2=0, lo de hoy: lo de Spotify tras las 8 primeras y la lista escondida mientras se espera); busca, suena, teclea,
#   cargando (ahora con buscador2=0: la tarjeta «BUSCANDO / Cargando…» es de antes) y memoria (la 2.a vez ya completa lo escrito) estan puestas al dia
# (2-12-2026, paquete R de las mejoras de rendimiento) la escena sugsinred: con la API de Spotify caida («sin red») el panel de sugerencias ya no corrige con el catalogo ni con lo aprendido
# (2-12-2026, paquete C de la revision de Spotify: la API web, el catalogo en memoria y el buscador) las escenas unidades (las cuentas de --prueba-buscador-spotify con su carpeta de memoria),
#   lenta (quien teclea despacio no pregunta por cada letra, C12), tardia, tardia2 y tardia3 (una respuesta tardia no pisa un atajo ni un buscador cerrado y vuelto a abrir, y al cerrar no sale lo que faltaba, C2 y C7),
#   fallos2 (401, 503 y 429 CON EL MOTOR NUEVO), prohibido (un 403 fijo, C4), llaverechazada (el 400 de las llaves: sin casillas y caduca, C4), discolargo (un disco de 60 canciones sin su 2.a pagina, C6),
#   portadacalla (una portada callada a medio cuerpo, C3) y paredrapida (la pared recorrida pide pocos discos, C1)
# (la 59, ERRORES-59 punto 6) las escenas doradodiscos («Lo mejor de» un artista cuya busqueda solo trae canciones de otro: se completa desde sus discos y nunca dice
#   «No hay canciones») y doradocinco (la busqueda da 5 con «total» 5: una sonda y su disco; como mucho 2 peticiones de mas por artista). PUERTO: el primero de los
#   puertos de la API falsa (cada escena usa el siguiente); API y FALSO, mejor una carpeta propia si corren otras pruebas a la vez
# I6 es el NUCLEO de verdad (grupo spotify-xp, juntado: RocolaOs/RocolaOs.SpotifyPide.cs): las pedidas se cuentan por sus lineas «COBRADA» en
# su bitacora (rocola_spotify.txt) y por los «play» que le llegan al Soloist FALSO del nucleo (Pruebas/RocolaOs/spotify-xp/SoloistFalso, abierto
# por su vigilante falso; NUNCA el Soloist de verdad). FALSO: la carpeta del Soloist falso compilado (se compila si falta, con el candado).
# (junta 3, revision) con ROCOLA_OS=1 el cielo pide el lugar y el clima por internet sin llave, y la letra va a LRCLIB: en la prueba,
# todo eso va al sumidero 127.0.0.1:7 (nada escucha) para no depender de la red ni de lo que conteste un servicio de fuera; una escena
# que ponga su propio falso lo pone delante y manda
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
export ROCOLA_VENTANA_UNICA=1   # (sobra desde que Ctrl+F3 abre siempre la ventana unica; inofensivo)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-apagado cero busca mezcla disco artista fallos cuenta sinsesion suena llavemala reabre sinred pared canciones todos unida atajos pared429 mantenido tiempo hojea atajos503 sinllave ayuda miente portadas inactivo cargando siempre colgada recorte sinanidar dorado sindorado sinmejores repetidas ediciones teclea memoria hoja espera espera1080 viejo artistaspot sugsinred unidades lenta tardia tardia2 tardia3 fallos2 prohibido llaverechazada discolargo portadacalla paredrapida explicitas explicitasdisco explicitasdorado explicitaspide semanasp spcaido spdorado spcargando spcargandorapido cortas spbreve sincanciones doradotarde doradosinbusca doradomemoria doradono doradofiltro doradodiscos doradored doradocinco}"
API=${API:-/root/rocola-trabajo/fase11/catalogo/api-falsa}
W=${W:-/root/rocola-trabajo/fase11/catalogo/prueba}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
CAPTURAS=${CAPTURAS:-}
FALSO=${FALSO:-/root/rocola-trabajo/fase11/catalogo/falso}
# (se rehace si su Program.cs no es el de esta rama: la carpeta la comparten los agentes de varias ramas; antes contaba la fecha)
if [ ! -f "$API/api-falsa.dll" ] || ! cmp -s "$G/ApiFalsa/Program.cs" "$API/Program.cs"; then
  echo "(compilando la API falsa en $API)"; mkdir -p "$API"
  flock /root/rocola-trabajo/fase11/falsos.lock dotnet build "$G/ApiFalsa/ApiFalsa.csproj" -c Release -o "$API" --disable-build-servers \
    -p:UseSharedCompilation=false -p:BaseIntermediateOutputPath="$API/obj/" > "$API/build.txt" 2>&1 || { cat "$API/build.txt"; exit 1; }
  cp "$G/ApiFalsa/Program.cs" "$API/Program.cs"
fi
SX="$G/../spotify-xp"
# la tarjeta de prueba con reloj (Pruebas/Windows/alsa/reloj.c, la del nucleo): suena a su ritmo (con «null» una cancion de 30 s se acaba en 2)
AL=$(dirname "$FALSO")/alsa; mkdir -p "$AL"
[ -f "$AL/libasound_module_pcm_reloj.so" ] || gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
# (se rehace si su Program.cs no es el de esta rama: la carpeta la comparten los agentes de varias ramas; antes contaba la fecha)
if [ ! -f "$FALSO/soloist-falso.dll" ] || ! cmp -s "$SX/SoloistFalso/Program.cs" "$FALSO/Program.cs"; then
  echo "(compilando el Soloist falso en $FALSO)"; mkdir -p "$FALSO"
  flock /root/rocola-trabajo/fase11/falsos.lock dotnet build "$SX/SoloistFalso/SoloistFalso.csproj" -c Release -o "$FALSO" --disable-build-servers \
    -p:UseSharedCompilation=false -p:BaseIntermediateOutputPath="$FALSO/obj/" > "$FALSO/build.txt" 2>&1 || { cat "$FALSO/build.txt"; exit 1; }
  cp "$SX/SoloistFalso/Program.cs" "$FALSO/Program.cs"
fi
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
# colores PNG R G B X Y W H: cuantos puntos de ese color (a 28 por canal) hay en el rectangulo
colores() { python3 -c "import sys;from PIL import Image;a=Image.open(sys.argv[1]).convert('RGB');r,g,b,x,y,w,h=map(int,sys.argv[2:9]);c=a.crop((x,y,x+w,y+h));print(sum(1 for p in c.getdata() if abs(p[0]-r)<=28 and abs(p[1]-g)<=28 and abs(p[2]-b)<=28))" "$@" 2>/dev/null || echo 0; }
# tono A REGLA X Y W H: cuantos puntos cumplen la regla de color (r, g, b), para lo que la luz del cielo aclara u oscurece (la 59)
tono() { python3 -c "import sys;from PIL import Image;a=Image.open(sys.argv[1]).convert('RGB');x,y,w,h=map(int,sys.argv[3:7]);f=eval('lambda r,g,b: '+sys.argv[2]);print(sum(1 for p in a.crop((x,y,x+w,y+h)).getdata() if f(*p)))" "$@" 2>/dev/null || echo 0; }
# distintos A B X Y W H U: cuantos puntos difieren mas de U entre las dos capturas en el rectangulo
distintos() { python3 -c "import sys;from PIL import Image,ImageChops;a=Image.open(sys.argv[1]).convert('RGB');b=Image.open(sys.argv[2]).convert('RGB');x,y,w,h,u=map(int,sys.argv[3:8]);d=ImageChops.difference(a.crop((x,y,x+w,y+h)),b.crop((x,y,x+w,y+h)));print(sum(1 for p in d.getdata() if max(p)>u))" "$@" 2>/dev/null || echo 0; }
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
nocontiene() { ! grep -qF -- "$2" "$1" 2>/dev/null; }
cuenta() { local n; n=$(grep -cE -- "$2" "$1" 2>/dev/null); echo "${n:-0}"; }

# LA API FALSA: un puerto libre, su carpeta y su registro de peticiones
P=${PUERTO:-$((20000 + $$ % 20000))}   # (la 59: PUERTO para no chocar con otras corridas a la vez; cada escena usa el siguiente)
apifalsa() {   # NOMBRE [MISMO]: arranca una API falsa nueva (sin peticiones) para la escena; deja su registro en $W/NOMBRE/api/peticiones.txt
  local o="$W/$1/api"; mkdir -p "$o"; [ -n "${2:-}" ] || P=$((P + 1))   # (con MISMO, en el puerto de antes: el que ya tiene la rocola)
  dotnet "$API/api-falsa.dll" $P "$o" id-de-prueba secreto-de-prueba refresco-1 > "$o/salida.txt" 2>&1 &
  APIPID=$!
  for i in $(seq 1 100); do [ -f "$o/listo" ] && break; sleep 0.1; done
  : > "$o/peticiones.txt"
}
control() { curl -s --noproxy '*' "http://127.0.0.1:$P/control/$1" > /dev/null; }

# LA ROCOLA: abre NOMBRE DATOS "PULSA" SEGUNDOS [VAR=valor...]: fuera de pantalla con esos datos; a los SEGUNDOS, SIGTERM (el apagado)
abre() {
  local n="$1" d="$2" pulsa="$3" seg="$4"; shift 4
  local o="$W/$n"; mkdir -p "$o/run" "$o/soloist"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" > "$o/alsa.conf"
  ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_PANTALLA="${PANTALLA:-fuera:1024x768}" ROCOLA_PULSA="$pulsa" \
      ROCOLA_CAPTURA_SALE=0 ROCOLA_TRAZA_VENTANAS="$o/traza.txt" ROCOLA_SPOTIFY_API="http://127.0.0.1:$P/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:$P" \
      ROCOLA_CATALOGO_URL="http://127.0.0.1:$P/catalogo" ROCOLA_PORTADAS_CATALOGO="http://127.0.0.1:$P" \
      ROCOLA_SOLOIST_DATOS="$o/soloist" ROCOLA_SOLOIST_BIN="$SX/vigilante-falso.sh" SOLOIST_FALSO_BIN="$FALSO" \
      SOLOIST_FALSO_LOG="$o/falso.txt" VIGILANTE_FALSO_LOG="$o/vigilante.txt" \
      "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  ROCOLA=$!
  ( sleep "$seg"; kill -TERM $ROCOLA 2>/dev/null; sleep 30; kill -KILL $ROCOLA 2>/dev/null ) & VIG=$!
}
espera() { wait $ROCOLA; echo $? > "$W/$1/salio"; [ "$1" = suena ] || rm -f "$W/$1/sonado.raw"; kill $VIG 2>/dev/null; wait $VIG 2>/dev/null; kill $APIPID 2>/dev/null; wait $APIPID 2>/dev/null; }
datos() {   # NOMBRE MODO(apagado|encendido|cuenta): los datos de partida con lo de la escena
  local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$DATOS0"/. "$d"/
  case "$2" in
    encendido) printf 'spotify=1\n' > "$d/rocola_os.txt"; printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$d/rocola_spotify_api.txt" ;;
    cuenta) printf 'spotify=1\n' > "$d/rocola_os.txt"; printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\nrefresh_token=refresco-1\nusuario=dueno-falso\n' > "$d/rocola_spotify_api.txt" ;;
    apagado) printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$d/rocola_spotify_api.txt" ;;
  esac
  # (15-12-2026) lo de la 55 encendido de fabrica (F1-F27) en 0: las escenas cuentan teclas y tarjetas del buscador de antes (el teclado facil, F14, mueve la cuenta)
  printf 'cola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n' >> "$d/rocola_os.txt"
  [ -f "$d/rocola_spotify_api.txt" ] && chmod 600 "$d/rocola_spotify_api.txt"
  echo "$d"
}
# (1-12-2026) las escenas que comparan dos capturas de la MISMA pared tomadas con segundos de diferencia (inactivo, sinanidar) fallaban
# desde sistema-47, tambien con aquel programa: con el cielo vivo, el clima y las fiestas encendidos de fabrica (27-11-2026) las nubes
# derivan y los adornos de la fecha (los copos de diciembre) se mueven detras de las portadas, y pasan de los 20 000 puntos. Lo que
# esas escenas miran es el buscador y sus paredes, no el cielo: corren con las cuatro funciones del cielo y la aurora que vibra apagadas
# (comprobado con el programa del 1-12-2026: inactivo 10 de 10 y sinanidar 10 de 10; con el cielo en marcha, 5 MAL, igual que sistema-47)
# (1-12-2026) y sin el disco dorado: su aura late (2,8 s) en la primera casilla de la pared de un artista y dos capturas de esa pared ya no salen iguales
# (sinanidar: 90 000 puntos distintos); apagado, la primera casilla es el mismo disco dibujado como uno cualquiera, quieto
cieloquieto() { printf 'cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\ndisco_dorado=0\n' >> "$1/rocola_os.txt"; }
cap() { [ -n "$CAPTURAS" ] && echo "$1:$CAPTURAS/$2.png" || echo "$1:$W/$2.png"; }
[ -n "$CAPTURAS" ] && mkdir -p "$CAPTURAS"
# teclas: «inventad» y otras palabras, desde el segundo S, una letra cada 0,2 s
escribe() { local s="$1" pal="$2" r="" i c; for ((i = 0; i < ${#pal}; i++)); do c=$(printf '%d' "'${pal:$i:1}"); c=$((c - 32)); r="$r,$(echo "$s + $i * 0.25" | bc):$c"; done; echo "${r#,}"; }
derechas() { local s="$1" n="$2" r="" i; for ((i = 0; i < n; i++)); do r="$r,$(echo "$s + $i * 0.15" | bc):39"; done; echo "${r#,}"; }
v1() { grep -c ' /v1/' "$1" 2>/dev/null; }
# las pedidas que entraron (I6 del nucleo): sus «COBRADA» en la bitacora del nucleo, y los «play» que recibio el Soloist falso
cobradas() { grep -F 'COBRADA spotify:track:' "$W/datos-$(basename "$1")/rocola_spotify.txt" 2>/dev/null; }
pedidos() { cobradas "$1" | wc -l; }
pedido() { cobradas "$1" | sed -n "$2p" | sed 's/.*COBRADA \(spotify:track:[A-Za-z0-9]*\).*/pedida	\1/'; }
plays() { grep -P '	orden	' "$1/falso.txt" 2>/dev/null | grep '"play"' | grep -o 'spotify:track:[A-Za-z0-9]*' | tr '\n' ' '; }
export -f cobradas plays; export W
sinsecretos() {   # ninguna llave ni el secreto en lo que escribe la rocola (datos y /run), salvo en el propio archivo de la llave
  ! grep -rlE 'secreto-de-prueba|app-[0-9]+|cuenta-[0-9]+|refresco-[0-9]+' "$1" "$2" 2>/dev/null | grep -v 'rocola_spotify_api.txt' | grep -q .
}
# lo que hace la rocola en todas: moneda a los 7 s, abre el buscador a los 8 s (REGRESAR+ARRIBA) y escribe desde los 9,5 s
BASE="7:67,8:27+38"
# (paredes) LA CUOTA DE LA ESCENA: cuantas peticiones vio la API falsa, por clase (sin las portadas, que no son de la API)
cuota() { local a="$1"; echo "   cuota: $(grep -c ' /v1/' "$a") a /v1 = $(grep -c '/v1/search app [0-9]* q=[^ ]*$' "$a") busquedas, $(grep -c '/v1/search.* off=' "$a") paginas de busqueda, $(grep -c '/v1/artists/' "$a") de artista, $(grep -c '/v1/albums/' "$a") discos, $(grep -c '/v1/me/' "$a") de la cuenta; $(grep -c '/api/token' "$a") llaves"; }
# (27-11-2026) como «escribe», pero con espacios y cifras (sus teclas son las de Windows: letras = ASCII - 32, el resto igual)
escribe2() { local s="$1" pal="$2" r="" i ch c; for ((i = 0; i < ${#pal}; i++)); do ch="${pal:$i:1}"; c=$(printf '%d' "'$ch"); case "$ch" in [a-z]) c=$((c - 32)) ;; esac; r="$r,$(echo "$s + $i * 0.25" | bc):$c"; done; echo "${r#,}"; }
# (2-12-2026) como «escribe», pero con el paso que se diga (las flechas de la rocola: casi 1 s por letra), y N veces BORRAR desde S, una cada 0,1 s
escribeV() { local s="$1" pal="$2" paso="$3" r="" i c; for ((i = 0; i < ${#pal}; i++)); do c=$(printf '%d' "'${pal:$i:1}"); c=$((c - 32)); r="$r,$(echo "$s + $i * $paso" | bc):$c"; done; echo "${r#,}"; }
borra() { local s="$1" n="$2" r="" i; for ((i = 0; i < n; i++)); do r="$r,$(echo "$s + $i * 0.1" | bc):8"; done; echo "${r#,}"; }
# una sola vez cada pagina (PATRON), y ninguna otra de esa clase
una() { [ "$(grep -c -- "$2" "$1")" = 1 ]; }

for e in $escenas; do
  echo "== $e"
  case "$e" in
  apagado|cero)
    # SIN EL MODO: sin ROCOLA_OS (apagado) y con ROCOLA_OS=1 y spotify=0 (cero): ni una peticion, ni la letra, ni nada en /run
    apifalsa $e
    # (paredes: y despues, ya en la pared de XP, REGRESAR, un disco, REGRESAR dentro, ARRIBA y REGRESAR otra vez: g53 y g54 sin el modo)
    T="$BASE,$(escribe 9.5 inventad),$(derechas 14 14),17:13,19:27+38,20.5:27,21:13,22.5:27,23:38,23.5:27"
    if [ $e = apagado ]; then d=$(datos $e apagado); abre $e "$d" "$T" 26 ROCOLA_OS=
    else d=$(datos $e apagado); printf 'spotify=0\n' > "$d/rocola_os.txt"; abre $e "$d" "$T" 26 ROCOLA_OS=1; fi
    espera $e; o="$W/$e"
    si "$e: sale con 0" test "$(cat $o/salio)" = 0
    si "$e: ninguna peticion a la API falsa (ni la llave)" test "$(wc -l < $o/api/peticiones.txt)" = 0
    si "$e: nada de Spotify en /run" test ! -e "$o/run/rocola-xp/spotify"
    si "$e: en la traza nada de RocolaOs:spotify" nocontiene "$o/traza.txt" "spotify"
    if [ $e = cero ]; then
      R=${RUIDO_SIGTERM:-/root/rocola-trabajo/port/ventanas/ruido/sigterm.json}
      python3 "$XP/Pruebas/Ventanas/guiones/compara_trazas.py" "$W/apagado/traza.txt" "$o/traza.txt" --ignora RocolaOs: --holgura 80 > "$o/compara.txt" 2>&1; r=$?
      sed 's/^/   /' "$o/compara.txt" | head -8
      si "cero: la traza igual a la de sin ROCOLA_OS quitando lo de RocolaOs (compara_trazas.py --ignora, holgura 80)" test $r = 0
    fi ;;
  busca)
    # EL BUSCADOR: «inventad» (XP no tiene nada): las de Spotify llegan, se entra a las tarjetas y se piden la 1a y la 2a
    apifalsa $e; d=$(datos $e encendido)
    # (paredes: el artista de Spotify «Los Inventados» va arriba, porque XP no da artistas: las canciones son la 2a y la 3a tarjeta)
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),$(derechas 14 14),17.4:40,17.9:13,18.4:37,18.9:13" 25 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 13.8 buscador-solo-spotify),$(cap 20.5 buscador-pedidas)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    si "busca: sale con 0" test "$(cat $o/salio)" = 0
    si "busca: las busquedas a la API (desde 3 letras, a los 300 ms de dejar de escribir): $(grep -c '/v1/search' $a), la ultima con todo lo escrito" bash -c "[ \$(grep -c '/v1/search' '$a') -le 4 ] && grep '/v1/search' '$a' | tail -1 | grep -q ' q=inventad$'"
    si "busca: una sola llave de la app (client_credentials)" test "$(grep -c '^POST /api/token basic 200' $a)" = 1
    si "busca: ninguna otra peticion a /v1 que las busquedas y el disco que lo escrito deja elegido sin querer ($(v1 $a))" test "$(v1 $a)" -le "$(( $(grep -c '/v1/search' $a) + 1 ))"
    si "busca: dos pedidas por I6 ($(pedidos $o))" test "$(pedidos $o)" = 2
    # (1-12-2026, el buscador nuevo, encargo S) con UN SOLO ORDEN las de Spotify se ordenan por puntos y no por el orden de Spotify: las de titulo «Cancion
    # Inventada N» (llevan «inventad» en el titulo) suben sobre «Tema Tema de Mentira», que solo lo lleva en el artista: la tarjeta de abajo a la derecha de la 1.a fila de canciones es can0005 y su izquierda can0002; y ahora la artista de Spotify va primero
    si "busca: la 1a pedida es la 1a cancion que se ve con «inventad» en el titulo (spotify:track:can0005)" test "$(pedido $o 1)" = "$(printf 'pedida\tspotify:track:can0005')"
    si "busca: la 2a es la de su izquierda (spotify:track:can0002)" test "$(pedido $o 2)" = "$(printf 'pedida\tspotify:track:can0002')"
    si "busca: la 1a con su titulo y su artista en la bitacora del nucleo (1 credito, su turno)" bash -c "cobradas $o | sed -n 1p | grep -qF 'COBRADA spotify:track:can0005 «Cancion Inventada 6» de «Los Inventados»: 1 credito, '"
    si "busca: al Soloist falso le llego el play de la 1a ($(plays $o))" bash -c "[ \"\$(plays $o | cut -d' ' -f1)\" = spotify:track:can0005 ]"
    si "busca: las portadas en /run/rocola-xp/spotify/portadas (y ninguna en los datos)" bash -c "ls '$o/run/rocola-xp/spotify/portadas/'*.jpg >/dev/null 2>&1 && ! find '$d' -newer '$d/rocola_os.txt' -name '*.jpg' | grep -q ."
    si "busca: las miniaturas de las portadas de Spotify, en /run (no en rocola_miniaturas)" bash -c "ls '$o/run/rocola-xp/spotify/miniaturas/' 2>/dev/null | grep -q . && [ \"\$(find '$d/rocola_miniaturas' -newer '$d/rocola_os.txt' -type f | wc -l)\" = 0 ]"
    si "busca: el estado del catalogo (api=bien, y las busquedas que vio la API falsa)" bash -c "grep -qx 'api=bien' '$o/run/rocola-xp/spotify/catalogo' && grep -qx \"busquedas=\$(grep -c '/v1/search' '$a')\" '$o/run/rocola-xp/spotify/catalogo'"
    si "busca: ni el secreto ni las llaves en los datos ni en /run" sinsecretos "$d" "$o/run"
    si "busca: lo de Spotify no entro a la biblioteca de XP (rocola_biblioteca.txt sin spotify:)" nocontiene "$d/rocola_biblioteca.txt" "spotify:"
    si "busca: los encargos con su nombre (RocolaOs:spotify_catalogo:resultados)" contiene "$o/traza.txt" "RocolaOs:spotify_catalogo:resultados" ;;
  mezcla)
    # LO DE XP Y LO DE SPOTIFY JUNTOS: «tema» (XP tiene «Tema 1..3» de Otra Banda; la API falsa, canciones y discos con «Tema»): las de XP
    # primero y en su orden, despues las de Spotify; la casilla cuenta todas
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 tema)" 17 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 13.5 buscador-xp-y-spotify)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    si "mezcla: sale con 0" test "$(cat $o/salio)" = 0
    si "mezcla: una o dos busquedas, la ultima «tema»" bash -c "[ \$(grep -c '/v1/search' '$a') -le 2 ] && grep '/v1/search' '$a' | tail -1 | grep -q ' q=tema$'" ;;
  disco)
    # UN DISCO: «mentira» da [cancion, disco, «Todos los discos de...»]; se elige el disco (2a tarjeta), se abre en la vista de XP y se piden
    # la 1a y la 2a con PONER. REGRESAR (paredes, pedido del 7-11-2026): el disco NO estaba en la letra de Spotify -> vuelve AL BUSCADOR con
    # lo escrito y la misma eleccion: PONER lo abre otra vez (de memoria) y se pide la 3a. Ahora ya esta en la letra: REGRESAR -> la pared
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 mentira),$(derechas 13.5 14),16.5:13,19:13,20:40,21:13,22.5:27,24.5:13,26.5:40,27:40,27.6:13,29:27" 33 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 16 buscador-disco),$(cap 20.7 disco-de-spotify),$(cap 24 buscador-al-volver-del-disco),$(cap 31 pared-letra-spotify)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    si "disco: sale con 0" test "$(cat $o/salio)" = 0
    si "disco: las busquedas y UN disco (/v1/albums/dis000), aunque se abrio dos veces: $(v1 $a) peticiones a /v1" bash -c "[ \$(grep -c 'GET /v1/albums/dis000 app 200' '$a') = 1 ] && [ \$(grep -c ' /v1/' '$a') = \$((\$(grep -c '/v1/search' '$a') + 1)) ]"
    si "disco: dos pedidas con PONER: la 1a y la 2a del disco" bash -c "[ '$(pedido $o 1)' = \"\$(printf 'pedida\tspotify:track:can0000')\" ] && [ '$(pedido $o 2)' = \"\$(printf 'pedida\tspotify:track:can0001')\" ]"
    si "disco: REGRESAR volvio al buscador con «mentira» y el disco elegido: PONER lo abrio otra vez y se pidio la 3a (can0002)" test "$(pedido $o 3)" = "$(printf 'pedida\tspotify:track:can0002')"
    si "disco: solo esas tres pedidas ($(pedidos $o))" test "$(pedidos $o)" = 3 ;;
  artista)
    # UN ARTISTA: «imaginario» da el artista (arriba: XP no da artistas; el otro que da la API, «Grupo Ficticio», no contiene lo escrito y no
    # sale), 8 canciones y 2 discos; se elige y abre SU PARED (paredes): «Canciones de Trio Imaginario» y sus 2 discos; a la derecha, el 1o
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 imaginario),$(derechas 14 14),16.5:37,17.5:13,20:39" 25 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 17 buscador-artista),$(cap 19.5 pared-artista-pocos),$(cap 22 pared-discos-del-artista)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    si "artista: sale con 0" test "$(cat $o/salio)" = 0
    si "artista: las busquedas, los dos bloques de su pared a la vez (la 53, A1: off=0 y off=10, aunque tiene 2) y UNA del disco que se queda elegido en la pared (g52: /v1/albums/dis006)" bash -c "[ \$(grep -c 'GET /v1/artists/art03/albums app 200 t=album,single off=0$' '$a') = 1 ] && [ \$(grep -c 'GET /v1/artists/art03/albums app 200 t=album,single off=10$' '$a') = 1 ] && [ \$(grep -c 'GET /v1/albums/dis006 app 200' '$a') = 1 ] && [ \$(grep -c ' /v1/' '$a') = \$((\$(grep -c '/v1/search' '$a') + 3)) ]"
    si "artista: la pared en la bitacora (3 casillas: «Canciones de» y los 2 discos)" contiene "$d/rocola_os_bitacora.txt" "pared del buscador: pared_artista (3 casillas)"
    si "artista: nada de «Grupo Ficticio» (no contiene lo escrito: su foto no se bajo)" bash -c "! grep -q 'artista-art02' '$a'"
    si "artista: nada pedido (solo se abrio)" test "$(pedidos $o)" = 0 ;;
  fallos)
    # 401 (llave vencida): otra llave y otra vez; 503: otra vez al segundo; 429: nada mas hasta su Retry-After. La API falsa cambia de
    # humor segun lo que ya contesto (no por reloj): vence las llaves tras «inventad», da 503 tras «inventa» y 429 tras «invent»
    # (1-12-2026) con el buscador nuevo cada prefijo de «inventad» se completa al artista que Spotify ya contesto («los inventados»): una sola pregunta en vez de una por
    # prefijo. Esta escena prueba la API (401, 503, 429) con preguntas distintas, asi que corre con buscador2=0
    apifalsa $e; d=$(datos $e encendido); printf 'buscador2=0\n' >> "$d/rocola_os.txt"
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),15:8,18.5:8,22:8,25:8,27:8" 31 ROCOLA_OS=1
    a="$W/$e/api/peticiones.txt"
    ( t=0; paso() { until grep -q "$1" "$a" 2>/dev/null || [ $t -gt 400 ]; do sleep 0.1; t=$((t + 1)); done; }
      paso ' 200 q=inventad$'; control vence; paso ' 200 q=inventa$'; control 5xx?n=1; paso ' 200 q=invent$'; control "429?seg=60&cuota=1" ) &
    espera $e; o="$W/$e"
    grep -v '/img/' "$a" | sed 's/^/   /' | head -20
    si "fallos: sale con 0" test "$(cat $o/salio)" = 0
    si "fallos: 401 con la llave vencida (inventa) -> otra llave -> la misma otra vez, 200" bash -c "grep -v '/img/' '$a' | grep -A2 ' 401 q=inventa$' | tr '\n' '|' | grep -q 'POST /api/token basic 200|GET /v1/search app 200 q=inventa|' && [ \$(grep -c 'POST /api/token basic 200' '$a') = 2 ]"
    si "fallos: 503 (invent) -> la misma otra vez al segundo, 200" bash -c "grep -v '/img/' '$a' | grep -A1 ' 503 q=invent$' | tail -1 | grep -q ' 200 q=invent$'"
    si "fallos: 429 una vez (inven), y despues NINGUNA peticion mas a /v1 (inve e inv no preguntan)" bash -c "[ \$(grep -c ' 429 ' '$a') = 1 ] && grep ' /v1/' '$a' | tail -1 | grep -q ' 429 q=inven$'"
    si "fallos: «Spotify frena» en la bitacora, con la cuota" bash -c "grep -q 'Spotify frena (429): no se le pregunta nada en 60 s (QUOTA_EXCEEDED' '$d/rocola_os_bitacora.txt'"
    si "fallos: el estado dice api=frena (y frena_s con la cuota)" bash -c "grep -qx 'api=frena' '$o/run/rocola-xp/spotify/catalogo' && grep -qE '^frena_s=[0-9]+ cuota$' '$o/run/rocola-xp/spotify/catalogo'"
    si "fallos: ni el secreto ni las llaves en los datos ni en /run" sinsecretos "$d" "$o/run" ;;
  cuenta)
    # LA CUENTA (refresh_token) SIN LA LETRA ♫ EN LA PARED (24-11-2026, revision de mejoras, A1): lo de la cuenta (/me/tracks, /me/albums,
    # /me/playlists) solo alimenta esa letra, que no sale (RocolaOsSpotifyLetraEnLaPared = false): ni se pide. Antes esta escena esperaba las tres
    # peticiones, la lista propia y la renovacion de la llave de la cuenta; ahora nada de eso (los atajos de SP9, que si usan la cuenta, tienen su escena)
    apifalsa $e; d=$(datos $e cuenta)
    abre $e "$d" "7:67,10:27+37,12:39,12.6:39,13.2:39,14:13,16.5:13,18:27" 22 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 11.5 pared-cuenta)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    sed 's/^/   /' "$a" | grep -v '/img/' | head -12
    si "cuenta: sale con 0" test "$(cat $o/salio)" = 0
    si "cuenta: ninguna peticion de la cuenta (nada de /v1/me/)" bash -c "! grep -q '/v1/me/' '$a'"
    si "cuenta: ninguna peticion a /v1 ni a la llave (la letra no sale: nada que pedir)" test "$(wc -l < $a)" = 0
    si "cuenta: ni el secreto ni las llaves en los datos ni en /run" sinsecretos "$d" "$o/run" ;;
  suena)
    # LO QUE SUENA CON UNA DE SPOTIFY: se pide la 1a de «inventad», se cierra el buscador y la barra de abajo de XP dice lo que suena. Con la
    # tarjeta de prueba con reloj: suena a su ritmo y no se acaba en un momento
    apifalsa $e; d=$(datos $e encendido); o="$W/$e"
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),$(derechas 14 14),17.4:40,17.9:13,19.5:27+38" 25 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 19.2 buscador-sonando-spotify),$(cap 22.5 suena-spotify)"
    espera $e
    si "suena: sale con 0" test "$(cat $o/salio)" = 0
    # (1-12-2026, el buscador nuevo) la 1a que se elige ya no es can0000 sino can0002 (un solo orden por puntos: ver la escena busca)
    si "suena: una pedida, y Soloist la toca ($(plays $o))" bash -c "[ $(pedidos $o) = 1 ] && [ \"\$(plays $o)\" = 'spotify:track:can0005 ' ]"
    si "suena: la pedida va con la portada que bajo el catalogo (una sola por disco: dis000.jpg)" bash -c "cobradas $o | grep -q 'COBRADA spotify:track:can0005 .*; con portada' && [ -f '$o/run/rocola-xp/spotify/portadas/dis000.jpg' ] && [ ! -e '$o/run/rocola-xp/spotify/portadas/can0005.jpg' ]"
    si "suena: el nucleo dice que suena (y no que acabo)" bash -c "grep -qF 'suena spotify:track:can0005' '$d/rocola_spotify.txt' && ! grep -qF 'acabo spotify:track:can0005' '$d/rocola_spotify.txt'"
    si "suena: por la tarjeta salio sonido (sonado.raw de mas de 1 s)" test "$(cat "$o/sonado.raw" 2>/dev/null | wc -c)" -gt 352800; rm -f "$o/sonado.raw"
    si "suena: nada de Spotify en los datos de XP (solo en rocola_spotify.txt, la bitacora del nucleo, la de Rocola OS -la cadena nueva apunta la ganancia de cada una desde el 28-11-2026- y la llave)" bash -c "! grep -rlE 'spotify:|can0000|dis000|Inventados' '$d' | grep -vE '/(rocola_spotify\.txt|rocola_spotify_api\.txt|rocola_semana_spotify\.txt(\.bak)?|rocola_os_bitacora\.txt|rocola_pedidas\.txt(\.bak)?)$' | grep -q ." ;;
  llavemala)
    # LLAVES MALAS: client_secret que Spotify rechaza (400 invalid_client): se pide UNA vez y no otra con el mismo archivo, aunque se busque
    # mas; XP sigue igual. Al poner el bueno (el archivo cambia) se pide otra vez y se busca (y cuenta: una sola llave buena)
    apifalsa $e; d=$(datos $e encendido); printf 'client_id=id-de-prueba\nclient_secret=secreto-malo\n' > "$d/rocola_spotify_api.txt"; chmod 600 "$d/rocola_spotify_api.txt"
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),$(escribe 13 x),$(escribe 14 y),20:8,20.5:8,$(escribe 21 o)" 26 ROCOLA_OS=1
    ( sleep 16.5; printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$d/rocola_spotify_api.txt.n"; chmod 600 "$d/rocola_spotify_api.txt.n"; mv "$d/rocola_spotify_api.txt.n" "$d/rocola_spotify_api.txt" ) &
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    grep -v '/img/' "$a" | sed 's/^/   /' | head -8
    si "llavemala: sale con 0" test "$(cat $o/salio)" = 0
    si "llavemala: la llave mala se pidio UNA sola vez ($(grep -c 'POST /api/token basic 400' $a)) aunque se busco 6 veces" test "$(grep -c 'POST /api/token basic 400' $a)" = 1
    si "llavemala: con la mala, ninguna peticion a /v1" bash -c "! sed '/POST \/api\/token basic 200/,\$d' '$a' | grep -q ' /v1/'"
    si "llavemala: la bitacora dice el 400 una vez, y en las 6 busquedas no se llena ($(grep -c 'no valen' $d/rocola_os_bitacora.txt) renglones)" bash -c "[ \$(grep -c '\] la llave no se dio (400: client_id o client_secret no valen)' '$d/rocola_os_bitacora.txt') = 1 ] && [ \$(grep -c 'no valen' '$d/rocola_os_bitacora.txt') -le 3 ]"
    si "llavemala: con el archivo bueno, una llave (200) y la busqueda (200)" bash -c "[ \$(grep -c 'POST /api/token basic 200' '$a') = 1 ] && grep -q 'GET /v1/search app 200' '$a'"
    si "llavemala: ni el secreto ni las llaves en los datos ni en /run" bash -c "! grep -rlE 'secreto-malo|secreto-de-prueba|app-[0-9]+' '$d' '$o/run' 2>/dev/null | grep -v 'rocola_spotify_api.txt' | grep -q ." ;;
  reabre)
    # EL 429 VALE TAMBIEN SI ROCOLA-XP SE VUELVE A ABRIR (se cayo y el lanzador la abrio): la 1a vez la API contesta 429 con Retry-After como
    # FECHA (RFC 9110) de dentro de 120 s; la 2a vez (otro rocola-xp, el mismo /run) no le pregunta nada aunque se busque
    apifalsa $e; d=$(datos $e encendido); control "429?seg=120&cuota=1&fecha=1"
    abre $e "$d" "$BASE,$(escribe 9.5 inventad)" 15 ROCOLA_OS=1
    wait $ROCOLA; echo $? > "$W/$e/salio1"; kill $VIG 2>/dev/null; wait $VIG 2>/dev/null
    a="$W/$e/api/peticiones.txt"; antes=$(v1 $a)
    abre $e "$d" "$BASE,$(escribe 9.5 imaginario),15:8,15.5:8,$(escribe 16 x)" 20 ROCOLA_OS=1
    espera $e; o="$W/$e"
    grep -v '/img/' "$a" | sed 's/^/   /' | head -6
    si "reabre: sale con 0 las dos veces" test "$(cat $o/salio1)$(cat $o/salio)" = 00
    si "reabre: la 1a vez, un 429 y nada mas a /v1 ($antes)" bash -c "[ $antes = 1 ] && grep -q ' 429 q=inv' '$a'"
    si "reabre: el plazo del 429 en /run (catalogo.frena, con la cuota)" bash -c "grep -qE '^[0-9]+ cuota$' '$o/run/rocola-xp/spotify/catalogo.frena'"
    si "reabre: la 2a vez, NINGUNA peticion a /v1 ni a la llave ($(v1 $a) a /v1 en total)" bash -c "[ \$(grep -c ' /v1/' '$a') = 1 ] && [ \$(grep -c 'POST /api/token' '$a') = 1 ]"
    si "reabre: la 2a vez la bitacora dice que sigue frenando (unos 100 s)" bash -c "grep -qE 'Spotify sigue frenando \(429 de antes de abrir\): no se le pregunta nada en (9[0-9]|1[01][0-9]) s \(QUOTA_EXCEEDED' '$d/rocola_os_bitacora.txt'"
    si "reabre: el estado dice api=frena con la cuota" bash -c "grep -qx 'api=frena' '$o/run/rocola-xp/spotify/catalogo' && grep -qE '^frena_s=[0-9]+ cuota$' '$o/run/rocola-xp/spotify/catalogo'" ;;
  sinred)
    # SIN INTERNET AL ARRANCAR (la API no contesta: nada escucha en su puerto) con la cuenta: XP sigue; lo buscado no traba ni llena la
    # bitacora (el mismo renglon una vez). (24-11-2026, A3) el «sin red» se RECUERDA: tras el primer fallo no se vuelve a preguntar en 15 s (lo
    # escrito despues contesta «sin red» al instante, sin tocar la red); la API vuelve a los 12 s, pero hasta pasar el plazo nadie la prueba; pasado,
    # una peticion de prueba (la busqueda a los 28 s) sale bien y todo vuelve
    d=$(datos $e cuenta); P=$((P + 1)); o="$W/$e"; mkdir -p "$o/api"; : > "$o/api/peticiones.txt"
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),$(escribe 11.4 x),28:8" 36 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 11.8 buscador-sin-red)"
    sleep 12.5; apifalsa $e mismo
    espera $e; a="$o/api/peticiones.txt"
    grep -v '/img/' "$a" | sed 's/^/   /' | head -8
    si "sinred: sale con 0" test "$(cat $o/salio)" = 0
    si "sinred: sin red, el renglon «sin red: Spotify no contesta» UNA vez en la bitacora aunque se busco varias veces ($(grep -c 'sin red: Spotify no contesta' $d/rocola_os_bitacora.txt))" test "$(grep -c 'sin red: Spotify no contesta' $d/rocola_os_bitacora.txt)" = 1
    si "sinred: la API que volvio a los 12 s NO recibio nada hasta pasar el plazo (nada de lo escrito entre 12,5 s y 25 s llego a ella: solo la prueba de los 28 s)" bash -c "[ \$(grep -c '/v1/search' '$a') = 1 ] && grep '/v1/search' '$a' | grep -q ' 200 q=inventad\$'"
    si "sinred: la prueba pidio una llave y salio bien (una sola)" bash -c "[ \$(grep -c '^POST /api/token' '$a') = 1 ]"
    si "sinred: la cuenta no se pide (A1: ni /v1/me ni reintentos de la cuenta)" bash -c "! grep -q '/v1/me/' '$a' && ! grep -q 'se vuelve a intentar solo' '$d/rocola_os_bitacora.txt'"
    si "sinred: al salir bien, el estado dice api=bien y con la hora del ultimo exito" bash -c "grep -qx 'api=bien' '$o/run/rocola-xp/spotify/catalogo' && grep -qE '^ultimo_exito=20[0-9-]+T[0-9:]+Z\$' '$o/run/rocola-xp/spotify/catalogo'" ;;
  colgada)
    # LA API QUE NO CONTESTA (24-11-2026, A3): un puerto que acepta la conexion y se queda callado. Lo que alguien espera (busqueda, la llave) vale 6 s
    # en total (antes 15 s de tiempo y 8 de conexion, con un reintento tras dormir 1 s); al agotarse se recuerda «sin red» y lo escrito despues
    # contesta al instante sin abrir otra conexion. El estado dice api=sin_red
    d=$(datos $e encendido); P=$((P + 1)); o="$W/$e"; mkdir -p "$o/api"
    python3 - "$P" "$o/api/conexiones.txt" <<'PY' &
import socket, sys
s = socket.socket(); s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1); s.bind(("127.0.0.1", int(sys.argv[1]))); s.listen(16)
guardadas = []; f = open(sys.argv[2], "a")
while True:
    c, _ = s.accept(); guardadas.append(c); f.write("conexion\n"); f.flush()
PY
    APIPID=$!; sleep 0.5
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),$(escribe 11.4 x)" 23 ROCOLA_OS=1
    t0=$(date +%s)
    espera $e
    si "colgada: sale con 0" test "$(cat $o/salio)" = 0
    si "colgada: la rocola salio a su hora (no se quedo esperando a la API: $(( $(date +%s) - t0 )) s)" test $(( $(date +%s) - t0 )) -le 40
    si "colgada: UNA sola conexion a la API (la de la llave, que se corto a los 6 s); lo escrito despues no abrio otras ($(grep -c conexion $o/api/conexiones.txt))" test "$(grep -c conexion $o/api/conexiones.txt)" = 1
    si "colgada: el estado dice api=sin_red" bash -c "grep -qx 'api=sin_red' '$o/run/rocola-xp/spotify/catalogo'"
    si "colgada: «sin red: Spotify no contesta» una vez en la bitacora" test "$(grep -c 'sin red: Spotify no contesta' $d/rocola_os_bitacora.txt)" = 1 ;;
  semanasp)
    # (4-12-2026, encargo SV) LO MAS PEDIDO DE LA SEMANA MEZCLADO: una de Spotify en rocola_semana_spotify.txt (7 veces, la mas pedida) sale en el panel de
    # abajo del teclado con la marca de Spotify; ABAJO x4 entra al primer renglon (la de Spotify) y PONER la pide por Soloist y cobra
    apifalsa $e; d=$(datos $e encendido)
    dia=$(date -d '8 hours ago' +%F)   # (5-12-2026: con la hora de esta maquina, la misma que usa el programa; con la de Mexico, entre las 8 y las 14 UTC caia otro dia)
    printf 'semana=1\n%s|7|spotify:track:f440d030sem\nM|spotify:track:f440d030sem|30000|0|Artista Semana|Cancion de la Semana\n' "$dia" > "$d/rocola_semana_spotify.txt"
    abre $e "$d" "$BASE,12:40,12.4:40,12.8:40,13.2:40,16:13" 24 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 10 semana-mezclada),$(cap 15 semana-spotify-elegida)"
    espera $e; o="$W/$e"
    si "semanasp: sale con 0" test "$(cat $o/salio)" = 0
    si "semanasp: PONER en el renglon de Spotify la pide (cobra)" test "$(pedido $o 1)" = "$(printf 'pedida\tspotify:track:f440d030sem')"
    si "semanasp: la pedida entra a la semana de Spotify (8 veces)" bash -c "grep -q '|8|spotify:track:f440d030sem' '$d/rocola_semana_spotify.txt'" ;;
  spcaido)
    # SPOTIFY QUE CAE Y VUELVE (encargo SV): «tema» da tus «Tema 1..3» y las de Spotify; Soloist pierde la sesion (guion) y la recupera. Con el buscador a la vista:
    # antes (13 s) -> Spotify cae (captura a los 21 s, con su margen de 2 s) -> un clic en una tarjeta de Spotify apagada (22 s) no cobra ni pide -> vuelve (captura a los 37 s)
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"; ca="${CAPTURAS:-$W}"
    # (la 53, 7-12-2026) «no disponible» espera unos 10 s: la captura de «caido» es a los 12 s de caer (13 -> 25) y el clic a los 26 s; Soloist vuelve a los 29 s (se enciende a los 2 s)
    abre $e "$d" "$BASE,$(escribe 9.5 tema),26:clic:880:290" 40 ROCOLA_OS=1 SOLOIST_FALSO_GUION="13:sinsesion;29:sesion" \
      ROCOLA_CAPTURA="$(cap 12.5 spcaido-0-antes),$(cap 25 spcaido-1-caido),$(cap 28 spcaido-2-tras-el-clic),$(cap 38 spcaido-3-vuelve)"
    espera $e; o="$W/$e"
    R="524 152 478 94"; R2="524 342 478 275"
    si "spcaido: sale con 0" test "$(cat $o/salio)" = 0
    si "spcaido: el clic en una de Spotify apagada no cobro ni pidio nada ($(pedidos $o) cobradas, plays: $(plays $o))" bash -c "[ $(pedidos $o) = 0 ] && [ -z \"\$(plays $o)\" ]"
    ambar0=$(colores "$ca/spcaido-0-antes.png" 255 226 150 700 34 300 28); ambar1=$(colores "$ca/spcaido-1-caido.png" 255 226 150 700 34 300 28); ambar3=$(colores "$ca/spcaido-3-vuelve.png" 255 226 150 700 34 300 28)
    si "spcaido: el aviso «Spotify no disponible ahora» (ambar) sale solo mientras cae: antes $ambar0, caido $ambar1, al volver $ambar3 puntos" bash -c "[ $ambar0 -lt 5 ] && [ $ambar1 -gt 40 ] && [ $ambar3 -lt 5 ]"
    dc=$(( $(distintos "$ca/spcaido-0-antes.png" "$ca/spcaido-1-caido.png" $R 24) + $(distintos "$ca/spcaido-0-antes.png" "$ca/spcaido-1-caido.png" $R2 24) ))
    si "spcaido: al caer las tarjetas cambian de brillo ($dc puntos distintos)" bash -c "[ $dc -gt 1500 ]"
    dv=$(( $(distintos "$ca/spcaido-0-antes.png" "$ca/spcaido-3-vuelve.png" $R 24) + $(distintos "$ca/spcaido-0-antes.png" "$ca/spcaido-3-vuelve.png" $R2 24) ))
    si "spcaido: al volver todo queda como antes, en la MISMA casilla ($dv puntos distintos de antes a despues, bajo 2200)" bash -c "[ $dv -lt 2200 ]"
    dk=$(( $(distintos "$ca/spcaido-1-caido.png" "$ca/spcaido-2-tras-el-clic.png" $R 24) + $(distintos "$ca/spcaido-1-caido.png" "$ca/spcaido-2-tras-el-clic.png" $R2 24) ))
    si "spcaido: el clic no movio ni cambio nada de las tarjetas ($dk puntos distintos, bajo 2500: solo el aviso chico)" bash -c "[ $dk -lt 2500 ]"
    si "spcaido: el texto de la bitacora no dice «solo tu música» ni «lo tuyo»" bash -c "! grep -qiE 'solo tu m|lo tuyo' '$d/rocola_os_bitacora.txt'" ;;
  spbreve)
    # (la 53, 7-12-2026) SPOTIFY QUE SE VA 5 S Y VUELVE: no se apaga nada. Como «spcaido», pero Soloist pierde la sesion solo 5 s (a los 13 s y vuelve a los 18): las capturas de
    # antes (12,5 s), con Soloist caido (16 s, a los 3 s de caer) y ya de vuelta (24 s) son IGUALES (ningun aviso ambar, ninguna tarjeta tenue)
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"; ca="${CAPTURAS:-$W}"
    abre $e "$d" "$BASE,$(escribe 9.5 tema)" 28 ROCOLA_OS=1 SOLOIST_FALSO_GUION="13:sinsesion;18:sesion" \
      ROCOLA_CAPTURA="$(cap 12.5 spbreve-0-antes),$(cap 16 spbreve-1-caido),$(cap 20.5 spbreve-2-justo-despues),$(cap 26 spbreve-3-vuelve)"
    espera $e; o="$W/$e"
    R="524 152 478 94"; R2="524 342 478 275"
    si "spbreve: sale con 0" test "$(cat $o/salio)" = 0
    ambar1=$(colores "$ca/spbreve-1-caido.png" 255 226 150 700 34 300 28); ambar2=$(colores "$ca/spbreve-2-justo-despues.png" 255 226 150 700 34 300 28)
    si "spbreve: ningun aviso ambar mientras Soloist esta caido 3 s ni al volver ($ambar1, $ambar2 puntos)" bash -c "[ $ambar1 -lt 5 ] && [ $ambar2 -lt 5 ]"
    dc=$(( $(distintos "$ca/spbreve-0-antes.png" "$ca/spbreve-1-caido.png" $R 24) + $(distintos "$ca/spbreve-0-antes.png" "$ca/spbreve-1-caido.png" $R2 24) ))
    si "spbreve: las tarjetas no cambiaron de brillo con Soloist caido ($dc puntos distintos, bajo 600)" bash -c "[ $dc -lt 600 ]"
    dv=$(( $(distintos "$ca/spbreve-0-antes.png" "$ca/spbreve-3-vuelve.png" $R 24) + $(distintos "$ca/spbreve-0-antes.png" "$ca/spbreve-3-vuelve.png" $R2 24) ))
    si "spbreve: al volver todo igual que antes ($dv puntos distintos, bajo 2200)" bash -c "[ $dv -lt 2200 ]"
    si "spbreve: nada pedido ni cobrado" test "$(pedidos $o)" = 0 ;;
  spdorado)
    # (SV) LA PARED DE UN ARTISTA Y SU DISCO DORADO CON SPOTIFY CAIDO: como «dorado» hasta la pared unida de «otra» (la 1.a casilla es el disco dorado); Soloist pierde la sesion
    # (guion) con la pared a la vista: las casillas de Spotify se apagan en su sitio, sale la pastilla «Spotify no disponible» arriba a la derecha y PONER sobre el disco
    # dorado (apagado) no lo abre ni pide nada
    apifalsa $e; d=$(datos $e encendido); ca="${CAPTURAS:-$W}"
    mkdir -p "$d/musica/Otra Banda/Primer Disco"; ffmpeg -loglevel error -y -f lavfi -i "sine=frequency=440:duration=150" -ac 2 -ar 44100 -b:a 48k "$d/musica/Otra Banda/Primer Disco/04 Cancion Lejana 2.mp3"
    # (la 53) con el margen de unos 10 s: Soloist cae a los 19 s, la captura de «apagada» es a los 31 s y PONER a los 32 s
    abre $e "$d" "$BASE,$(escribe 9.5 otra),$(derechas 12.5 14),15.2:37,16.5:13,32:13" 38 ROCOLA_OS=1 SOLOIST_FALSO_GUION="19:sinsesion" \
      ROCOLA_CAPTURA="$(cap 18 spdorado-0-pared),$(cap 31 spdorado-1-apagada),$(cap 35 spdorado-2-tras-poner)"
    espera $e; o="$W/$e"
    si "spdorado: sale con 0" test "$(cat $o/salio)" = 0
    pa=$(colores "$ca/spdorado-0-pared.png" 255 226 150 600 55 424 45); pb=$(colores "$ca/spdorado-1-apagada.png" 255 226 150 600 55 424 45)
    echo "NOTA  spdorado: la pastilla ambar de la pared (antes $pa, caido $pb puntos) solo cabe junto a la capsula desde unos 1280 px de ancho; a 1024 la pared solo se apaga"
    dp=$(distintos "$ca/spdorado-0-pared.png" "$ca/spdorado-1-apagada.png" 0 100 1024 560 24)
    si "spdorado: las casillas de Spotify (el disco dorado entre ellas) se apagan ($dp puntos distintos en la pared)" bash -c "[ $dp -gt 4000 ]"
    dq=$(distintos "$ca/spdorado-1-apagada.png" "$ca/spdorado-2-tras-poner.png" 0 100 1024 560 24)
    si "spdorado: nada pedido ni cobrado" test "$(pedidos $o)" = 0 ;;
  spcargando)
    # «Cargando de Spotify…»: con Soloist lento (los primeros 3 s en silencio) se ve en la franja y en la bitacora del sonido el primer sonido llega despues
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 mentira),$(derechas 13.5 14),16:13,17:13" 30 ROCOLA_OS=1 SOLOIST_FALSO_LENTO=3 ROCOLA_CAPTURA="$(cap 18.6 spotify-cargando),$(cap 27 spotify-sonando)"
    espera $e; o="$W/$e"
    si "spcargando: sale con 0" test "$(cat $o/salio)" = 0
    ca="${CAPTURAS:-$W}"
    # la zona del anillo y el texto: a la derecha del artista (x 250 a 440, y 710 a 734 a 1024x768), SIN la barra de avance (y 745), sin el contador y sin el titulo (y 693)
    dr=$(distintos "$ca/spotify-cargando.png" "$ca/spotify-sonando.png" 250 710 190 24 40)
    si "spcargando: a la derecha del artista, mientras no llega nada de Soloist (LENTO=3) sale el anillo con su texto y con el primer sonido se va ($dr puntos distintos)" bash -c "[ $dr -gt 120 ]" ;;
  spcargandorapido)
    # Soloist rapido: sin silencio inicial NO sale el «Cargando de Spotify…»
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 mentira),$(derechas 13.5 14),16:13,17:13" 30 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 18.6 spotify-sin-cargando-a),$(cap 27 spotify-sin-cargando)"
    espera $e; o="$W/$e"; ca="${CAPTURAS:-$W}"
    si "spcargandorapido: sale con 0" test "$(cat $o/salio)" = 0
    dq=$(distintos "$ca/spotify-sin-cargando-a.png" "$ca/spotify-sin-cargando.png" 250 710 190 24 40)
    si "spcargandorapido: con Soloist rapido NO sale el anillo (esa zona igual a los 1,6 s y a los 10 s: $dq puntos distintos, bajo 40)" bash -c "[ $dq -lt 40 ]" ;;
  sinsesion)
    # (1-12-2026, el buscador nuevo) la 1.a tarjeta que se elige es una cancion (una fila mas abajo: la primera era el artista de Spotify y su disco)
    # SOLOIST SIN SESION (I6 dice que no esta listo: el vigilante sale al momento y no hay Soloist): no se pide ni se cobra; el aviso de XP
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),$(derechas 14 14),17.4:40,17.9:13" 22 ROCOLA_OS=1 ROCOLA_SOLOIST_BIN=/bin/true ROCOLA_CAPTURA="$(cap 17.8 buscador-spotify-no-listo)"
    espera $e; o="$W/$e"
    si "sinsesion: sale con 0" test "$(cat $o/salio)" = 0
    si "sinsesion: nada pedido" test "$(pedidos $o)" = 0
    echo "NOTA  sinsesion: con Soloist sin sesion la tarjeta de Spotify ya sale apagada (SV) y el clic no llega a pedir: la bitacora ya no dice «no estaba listo»; lo que vale es que no se pidio ni cobro nada" ;;
  pared)
    # LA PARED DE UN ARTISTA QUE SOLO ESTA EN SPOTIFY: «interminable» (XP no tiene nada) da sus artistas arriba (Banda Interminable y Orquesta
    # Interminable, en el orden de la API: Orquesta y Banda; «Grupo Ficticio» no); se elige Banda (la 2a) (40 discos: su pared tiene 41 casillas, 3 paginas). Se abre con su 1a pagina (off=0 y
    # off=10); ARRIBA (la pagina siguiente, como en XP) pide off=20 y off=30; se entra al 1er disco de esa pagina y se pide su 1a; REGRESAR: la
    # pared en la misma pagina y casilla (PONER entra al mismo disco y se pide la 2a); REGRESAR: el buscador con lo escrito y la misma eleccion
    # (PONER abre otra vez la pared de Banda, de memoria); REGRESAR y REGRESAR+ARRIBA: el buscador se cierra y queda la pared de XP de antes
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,20:38,22.5:13,25:13,26:27,27:13,28:40,28.6:13,29.5:27,31:27,33.5:13,35.5:27,37:27+38" 40 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 15.5 buscador-artistas-de-spotify),$(cap 19 pared-artista),$(cap 22 pared-artista-pagina2),$(cap 24.5 disco-de-la-pared),$(cap 30.5 pared-al-volver-del-disco),$(cap 32.5 buscador-al-volver-de-la-pared),$(cap 35 pared-otra-vez),$(cap 39 pared-xp-al-cerrar-el-buscador)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    si "pared: sale con 0" test "$(cat $o/salio)" = 0
    si "pared: la 1a pagina con DOS peticiones (off=0 y off=10) y la 2a con otras DOS (off=20 y off=30), una vez cada una aunque se abrio dos veces" bash -c "for n in 0 10 20 30; do [ \$(grep -c 'GET /v1/artists/art50/albums app 200 t=album,single off='\$n'$' '$a') = 1 ] || exit 1; done; [ \$(grep -c '/v1/artists/' '$a') = 4 ]"
    si "pared: la 3a pagina no se pidio (nadie la miro)" bash -c "! grep -q 'art50/albums.* off=40' '$a'"
    si "pared: el disco de la 2a pagina con UNA peticion (/v1/albums/dis518), y nada mas que las busquedas: $(v1 $a) a /v1" bash -c "[ \$(grep -c 'GET /v1/albums/dis518 app 200' '$a') = 1 ] && [ \$(grep -c ' /v1/' '$a') = \$((\$(grep -c '/v1/search' '$a') + 5)) ]"
    si "pared: la 1a pedida es la 1a del disco de la casilla 19 (can5181)" test "$(pedido $o 1)" = "$(printf 'pedida\tspotify:track:can5181')"
    si "pared: REGRESAR dejo la pared en la misma pagina y casilla: PONER entro al mismo disco y la 2a pedida es su 2a (can5182)" test "$(pedido $o 2)" = "$(printf 'pedida\tspotify:track:can5182')"
    si "pared: solo esas dos pedidas ($(pedidos $o))" test "$(pedidos $o)" = 2
    si "pared: el buscador volvio con lo escrito y la misma eleccion (PONER abrio otra vez la de Banda: 2 veces en la bitacora; de Orquesta, nada)" bash -c "[ \$(grep -c 'pared del buscador: pared_artista (41 casillas)' '$d/rocola_os_bitacora.txt') = 2 ] && ! grep -q '/v1/.*art99' '$a'"
    si "pared: de «Canciones de» solo su 1a pagina (off=0: se quedo elegida al abrir, para que la ficha diga cuantas trae); las demas no (nadie entro)" bash -c "[ \$(grep -c 'q=artist:' '$a') = 1 ] && grep -q 'q=artist:\"Banda Interminable\" t=track off=0$' '$a'"
    si "pared: sin la cuenta, nada de la cuenta ni de los atajos (/v1/me)" bash -c "! grep -q '/v1/me/' '$a'"
    si "pared: el estado cuenta las paginas del artista (artistas=4)" bash -c "grep -qx 'artistas=4' '$o/run/rocola-xp/spotify/catalogo'"
    si "pared: nada de Spotify en los datos de XP (solo la bitacora del nucleo y la llave)" bash -c "! grep -rlE 'spotify:|can5|dis5|Interminable' '$d' | grep -vE '/(rocola_spotify\.txt|rocola_spotify_api\.txt|rocola_semana_spotify\.txt(\.bak)?|rocola_os_bitacora\.txt|rocola_pedidas\.txt(\.bak)?)$' | grep -q ."
    # (22-11-2026, el dueno: en la pared del buscador no va el abecedario: «REGRESAR AL BUSCADOR» con el boton rojo, y «DISCOS · ARTISTA» con
    # el icono de Spotify; RocolaOs/RocolaOs.ParedLetrero.cs). En 1024x768 la barra va en la franja y=58..94 y la cabecera en la fila de arriba
    ca="${CAPTURAS:-$W}"
    rojos=$(colores "$ca/pared-artista.png" 228 72 72 0 58 1024 36); franja=$(distintos "$ca/pared-artista.png" "$ca/pared-xp-al-cerrar-el-buscador.png" 0 58 1024 36 40)
    verdes=$(colores "$ca/pared-artista.png" 29 185 84 600 0 424 56); verdesxp=$(colores "$ca/pared-xp-al-cerrar-el-buscador.png" 29 185 84 600 0 424 56)
    rojosxp=$(colores "$ca/pared-xp-al-cerrar-el-buscador.png" 228 72 72 300 58 424 36)
    si "pared: sin el abecedario: en su franja, el boton rojo del letrero ($rojos puntos rojos) y la franja distinta de la de XP ($franja puntos)" test "$rojos" -gt 60 -a "$franja" -gt 3000
    si "pared: la cabecera con el icono de Spotify ($verdes puntos verdes); en la pared de XP no ($verdesxp)" test "$verdes" -gt 60 -a "$verdesxp" -lt 10
    si "pared: al cerrar el buscador, la pared de XP con su abecedario (sin el boton rojo del letrero: $rojosxp puntos rojos en medio de la franja)" test "$rojosxp" -lt 40 ;;
  canciones)
    # EL DISCO DORADO «LO MEJOR DE ARTISTA» (1-12-2026; sustituye a «Canciones de ARTISTA»): la casilla 1 de la pared de Banda Interminable; al entrar se
    # piden sus canciones (search artist:"..." de 10 en 10) hasta 10 (15-12-2026, el dueno: «las mejores 10 canciones del artista»; antes 20: 1 sola peticion, todas son
    # suyas y sin ediciones repetidas); PONER pide la 1a; ARRIBA desde la 1a da la vuelta a la ultima (la 10a) y se pide
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,19:13,21.5:13,24:38,24.6:13,26:27,27:27" 30 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 20.8 disco-canciones-de),$(cap 25.5 disco-canciones-de-al-final)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    si "canciones: sale con 0" test "$(cat $o/salio)" = 0
    si "canciones: UNA peticion de canciones (off=0) y ninguna mas (con 10 ya basta)" bash -c "[ \$(grep -c 'GET /v1/search app 200 q=artist:\"Banda Interminable\" t=track off=0\$' '$a') = 1 ] && [ \$(grep -c 'q=artist:' '$a') = 1 ]"
    si "canciones: la bitacora dice 10 canciones en 1 pagina, y la bitacora de la casilla es la dorada" bash -c "grep -q 'Lo mejor de Banda Interminable»: 10 canciones (0 tuyas, en 1 paginas)' '$d/rocola_os_bitacora.txt' && grep -q 'la portada dorada horneada' '$d/rocola_os_bitacora.txt'"
    si "canciones: la 1a pedida es la 1a de la busqueda por artista (can5011)" test "$(pedido $o 1)" = "$(printf 'pedida\tspotify:track:can5011')"
    si "canciones: la 2a es la 10a (can5041): llegaron las 10, no mas" test "$(pedido $o 2)" = "$(printf 'pedida\tspotify:track:can5041')"
    si "canciones: solo esas dos pedidas ($(pedidos $o))" test "$(pedidos $o)" = 2 ;;
  todos)
    # «TODOS LOS DISCOS DE «LO ESCRITO»»: la ultima tarjeta de los discos de Spotify (la 14a: 6 abajo); su pared con los 41 discos de la
    # busqueda (3 paginas): se abre con off=0 y off=10; ARRIBA, off=20 y off=30; ARRIBA, off=40; ARRIBA en la ultima no hace nada (ni pide);
    # ABAJO dos veces vuelve a la 1a (de memoria); REGRESAR: el buscador
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),16.4:40,16.8:40,17.2:40,17.6:40,18:40,18.4:40,19.5:13,22:38,23.5:38,25.5:38,26.5:40,27:40,28:27" 32 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 19.2 buscador-todos-los-discos),$(cap 21.5 pared-todos),$(cap 25 pared-todos-pagina3),$(cap 29.5 buscador-al-volver-de-todos)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    si "todos: sale con 0" test "$(cat $o/salio)" = 0
    si "todos: 5 paginas de la busqueda de discos (off=0 a 40), una vez cada una, ninguna mas" bash -c "for n in 0 10 20 30 40; do [ \$(grep -c 'GET /v1/search app 200 q=interminable t=album off='\$n'$' '$a') = 1 ] || exit 1; done; [ \$(grep -c 't=album off=' '$a') = 5 ]"
    si "todos: lo demas, las busquedas y como mucho un disco por pagina mirada (g52; el de 60 canciones son 2): $(v1 $a) a /v1" bash -c "n=\$(grep -c '/v1/albums/' '$a'); [ \$n -le 4 ] && [ \$(grep -c ' /v1/' '$a') = \$((\$(grep -c '/v1/search app [0-9]* q=[^ ]*$' '$a') + 5 + n)) ]"
    si "todos: la pared en la bitacora (41 casillas)" contiene "$d/rocola_os_bitacora.txt" "pared del buscador: pared_todos (41 casillas)"
    si "todos: el estado cuenta las paginas de las paredes (paredes=5)" bash -c "grep -qx 'paredes=5' '$o/run/rocola-xp/spotify/catalogo'" ;;
  unida)
    # LA PARED UNIDA (23-11-2026, el dueno: «unificar los discos locales con los de Spotify»; sustituye a «ARTISTA · mas en Spotify»):
    # «otra» da tu artista «Otra Banda» (la tarjeta de XP de siempre) y ya NO sale otra tarjeta detras. Spotify la tiene (3 discos): tu
    # tarjeta abre la pared unida, al momento: tu disco primero (tu carpeta «Otra Banda» no lleva « - »: para XP es un disco sin nombre de
    # «Otra Banda», y cuenta como el disco «Otra Banda» de Spotify, que no se repite), «Canciones de Otra Banda» y los discos de Spotify que
    # no tienes (Segundo y Tercero). Tres a la derecha (la 4a casilla: el Tercero) y PONER; REGRESAR dos veces: el buscador, con tu tarjeta
    # elegida; PONER la abre otra vez (de memoria) y PONER entra a TU disco (la 1a casilla); REGRESAR vuelve a la pared unida
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 otra),$(derechas 12.5 14),15.2:37,16.5:13,19:39,19.15:39,19.3:39,19.8:13,22:27,23:27,25:13,26.5:13,28.5:27" 31 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 15.8 buscador-tu-artista-sin-mas),$(cap 18.5 pared-unida),$(cap 21.5 disco-de-spotify-en-la-unida),$(cap 24.5 buscador-al-volver-de-la-unida),$(cap 27.5 disco-tuyo-en-la-unida),$(cap 30 pared-unida-al-volver-de-tu-disco)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    si "unida: sale con 0" test "$(cat $o/salio)" = 0
    si "unida: sus dos bloques (off=0 y off=10: la 53, A1; tiene 3), una vez cada uno aunque se abrio dos veces" bash -c "[ \$(grep -c 'GET /v1/artists/art60/albums app 200 t=album,single off=0$' '$a') = 1 ] && [ \$(grep -c '/v1/artists/' '$a') = 2 ]"
    # (la 59, ERRORES-59 punto 6) si PONER entra al disco dorado (con menos de 10 canciones) se completa con hasta 2 de sus discos: esos si se piden (lo dice la bitacora)
    nc=$(grep -o 'Lo mejor de Otra Banda».*de sus discos +[0-9]* ([0-9]* discos, [0-9]* pedidos)' "$d/rocola_os_bitacora.txt" | grep -o '[0-9]* pedidos' | grep -o '[0-9]*'); nc=${nc:-0}
    si "unida: sin repetir el disco que ya tienes: la 4a casilla es el Tercero (/v1/albums/dis651), y del que tienes (dis649) nada (salvo para completar el dorado: $nc)" bash -c "[ \$(grep -c 'GET /v1/albums/dis651 app 200' '$a') = 1 ] && { ! grep -q 'albums/dis649' '$a' || grep -q 'Lo mejor de Otra Banda»: de su disco «Otra Banda» entran' '$d/rocola_os_bitacora.txt'; }"
    si "unida: tu tarjeta abrio la pared del buscador dos veces (al momento, con tu disco)" bash -c "[ \$(grep -c 'pared del buscador: pared_artista (' '$d/rocola_os_bitacora.txt') = 2 ]"
    si "unida: las peticiones: las busquedas, la pared (2 bloques) y el disco de Spotify (tu disco no pide nada; y los $nc para completar el dorado, 2 como mucho)" bash -c "[ $nc -le 2 ] && [ \$(grep -c ' /v1/' '$a') = \$((\$(grep -c '/v1/search' '$a') + 3 + $nc)) ]"
    si "unida: nada pedido (solo se entro)" test "$(pedidos $o)" = 0 ;;
  siempre)
    # SIEMPRE UNA PARED DEL BUSCADOR O EL DISCO DENTRO DEL BUSCADOR (23-11-2026, el dueno: «siempre si se escoge la opcion de artista o album
    # en el buscador, se abra ya sea una pared de discos temporal, o el disco dentro del buscador»; antes, lo tuyo salia a la pared de XP).
    # Tres rondas con datos de XP inventados (Los Ejemplos - Disco Uno, que Spotify NO conoce; Otra Banda, que si):
    #  a) un DISCO TUYO elegido en el buscador (14 a la derecha y una abajo: la tarjeta «Disco Uno» de «ejemplos»; 1-12-2026, con el buscador nuevo
    #     el orden es el artista, sus canciones y despues su disco: antes el disco era la 2a tarjeta): se abre dentro del buscador; REGRESAR
    #     vuelve al buscador con lo escrito y la misma tarjeta (PONER lo abre otra vez); sin tocar nada, a los 30 s se cierra todo
    #  b) un ARTISTA TUYO que Spotify no conoce (13 a la derecha): una pared del buscador SOLO con tus discos, sin pedir nada a la pared de la
    #     API y sin el icono de Spotify; PONER entra a su disco, REGRESAR a la pared, REGRESAR al buscador, PONER otra vez la pared; a los 60 s
    #     sin tocar, se cierra todo
    #  c) un ARTISTA TUYO que Spotify tiene y del que ya tienes TODOS sus discos (los de Spotify estan en tu carpeta): se abre la pared unida
    #     (tus 3 discos y «Canciones de Otra Banda», con el icono de Spotify), tambien cuando su pagina ya esta en memoria (antes: lo de XP)
    apifalsa $e-a; da=$(datos $e-a encendido)
    abre $e-a "$da" "$BASE,$(escribe 9.5 ejemplos),$(derechas 12.5 14),15:40,16:13,19:27,22:13" 62 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 15.5 buscador-disco-tuyo-elegido),$(cap 18 disco-tuyo-dentro-del-buscador),$(cap 21 buscador-al-volver-del-disco-tuyo),$(cap 25 disco-tuyo-otra-vez),$(cap 57 pared-xp-tras-30-s-en-el-disco-tuyo)"
    espera $e-a; oa="$W/$e-a"; aa="$oa/api/peticiones.txt"
    si "siempre a: sale con 0" test "$(cat $oa/salio)" = 0
    si "siempre a: el disco tuyo se abrio dentro del buscador (la bitacora, dos veces: la de PONER y la de PONER otra vez)" test "$(cuenta $da/rocola_os_bitacora.txt 'disco tuyo abierto desde el buscador')" = 2
    si "siempre a: REGRESAR volvio al buscador con lo escrito (la bitacora dice «ejemplos»)" contiene "$da/rocola_os_bitacora.txt" "REGRESAR: de vuelta al buscador con «ejemplos»"
    si "siempre a: sin tocar nada, a los 30 s se cerro todo (la pared de XP)" contiene "$da/rocola_os_bitacora.txt" "se cierra todo lo del buscador (un disco del buscador, 30 s sin tocar nada)"
    si "siempre a: lo de Spotify no se mezclo: ninguna pared ni disco de la API, solo la busqueda ($(v1 $aa) a /v1)" bash -c "[ \$(grep -c ' /v1/' '$aa') = \$(grep -c '/v1/search' '$aa') ]"
    si "siempre a: nada pedido" test "$(pedidos $oa)" = 0
    # (b) el artista tuyo que Spotify no conoce
    apifalsa $e-b; db=$(datos $e-b encendido)
    abre $e-b "$db" "$BASE,$(escribe 9.5 ejemplos),$(derechas 12.5 10),16:13,19:13,22:27,24:27,28:13" 100 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 17.5 pared-solo-tus-discos),$(cap 20.5 disco-de-la-pared-solo-tus-discos),$(cap 26 buscador-al-volver-de-la-pared-solo-tus-discos),$(cap 29.5 pared-solo-tus-discos-otra-vez),$(cap 98 pared-xp-tras-60-s)"
    espera $e-b; ob="$W/$e-b"; ab="$ob/api/peticiones.txt"
    ca="${CAPTURAS:-$W}"
    si "siempre b: sale con 0" test "$(cat $ob/salio)" = 0
    si "siempre b: la pared del buscador con solo tus discos (1 casilla), abierta dos veces" test "$(cuenta $db/rocola_os_bitacora.txt 'pared del buscador: tuyos \(1 casillas\)')" = 2
    si "siempre b: ninguna peticion de pared ni de artista ni de disco a la API (solo busquedas: $(v1 $ab) a /v1)" bash -c "[ \$(grep -c ' /v1/' '$ab') = \$(grep -c '/v1/search' '$ab') ] && ! grep -q '/v1/artists/' '$ab' && ! grep -q 'q=artist:' '$ab'"
    si "siempre b: REGRESAR de la pared volvio al buscador con «ejemplos»" contiene "$db/rocola_os_bitacora.txt" "REGRESAR: de vuelta al buscador con «ejemplos»"
    verdesb=$(colores "$ca/pared-solo-tus-discos.png" 29 185 84 0 0 1024 100); rojosb=$(colores "$ca/pared-solo-tus-discos.png" 228 72 72 0 58 1024 36)
    si "siempre b: sin el icono de Spotify en la cabecera ni en el letrero ($verdesb puntos verdes), pero con el letrero de REGRESAR ($rojosb puntos rojos)" test "$verdesb" -lt 10 -a "$rojosb" -gt 60
    si "siempre b: a los 60 s sin tocar, se cerro todo (la pared de XP)" contiene "$db/rocola_os_bitacora.txt" "se cierra todo lo del buscador (una pared del buscador, 60 s sin tocar nada)"
    si "siempre b: nada pedido" test "$(pedidos $ob)" = 0
    # (c) tu artista que Spotify tiene, con todos sus discos ya tuyos: «Otra Banda - Segundo Disco» y «Tercer Disco» junto a tu «Otra Banda»
    apifalsa $e-c; dc=$(datos $e-c encendido)
    for n in "Otra Banda - Segundo Disco" "Otra Banda - Tercer Disco"; do mkdir -p "$dc/musica/$n"; cp "$dc/musica/Otra Banda/01 Tema 1.mp3" "$dc/musica/$n/01 Tema.mp3"; done
    abre $e-c "$dc" "$BASE,$(escribe 9.5 otra),$(derechas 12.5 10),17:13" 26 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 15.5 buscador-tu-artista-con-todo),$(cap 20 pared-unida-con-todo-tuyo)"
    espera $e-c; oc="$W/$e-c"; ac="$oc/api/peticiones.txt"
    si "siempre c: sale con 0" test "$(cat $oc/salio)" = 0
    si "siempre c: se abrio la pared unida (de Spotify: pared_artista), aunque tienes todos sus discos" test "$(cuenta $dc/rocola_os_bitacora.txt 'pared del buscador: pared_artista \(')" = 1
    si "siempre c: UNA pagina de su pared (art60 off=0) y ningun disco de Spotify (todos son tuyos)" bash -c "[ \$(grep -c 'GET /v1/artists/art60/albums app 200 t=album,single off=0\$' '$ac') = 1 ] && ! grep -q '/v1/albums/' '$ac'"
    verdesc=$(colores "$ca/pared-unida-con-todo-tuyo.png" 29 185 84 0 0 1024 100)
    si "siempre c: con el icono de Spotify ($verdesc puntos verdes)" test "$verdesc" -gt 60
    ;;
  atajos)
    # SP9, LOS ATAJOS DEL BUSCADOR (con la cuenta): al abrir el buscador se piden «tus mas escuchadas» y «escuchado hace poco» (una vez cada
    # una por sesion) y salen como los atajos de XP, detras de los suyos. ARRIBA dos veces: a los atajos; a la derecha, «Tus mas escuchadas»:
    # sus canciones; PONER pide la 1a. REGRESAR sale del atajo; otra vez a los atajos y «Escuchado hace poco» (sin repetidas): PONER pide la 1a.
    # Se cierra y se abre el buscador: no se pide nada mas
    apifalsa $e; d=$(datos $e cuenta)
    # (1-12-2026) La fila de atajos es «Tus mas escuchadas» y «Escuchado hace poco» (llegan de la API al abrir el buscador y se arman cuando contestan;
    # el atajo «LAS MEJORES CANCIONES DE...», que iba primero, se quito con el disco dorado): ARRIBA dos veces llega a la primera, sin flecha derecha;
    # 3 s de holgura tras abrir el buscador para que lleguen; la 2.a vuelta aprieta 3 derechas y se queda en la ultima (no pasa de ella)
    abre $e "$d" "7:67,8:27+38,13:38,13.5:38,15.5:13,17.5:13,19:27,19.8:38,20.1:39,20.4:39,20.9:39,21.5:13,23.5:13,25:27+38,26.5:27+38" 30 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 14.5 buscador-atajos-spotify),$(cap 17 buscador-tus-mas-escuchadas),$(cap 23 buscador-escuchado-hace-poco)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    si "atajos: sale con 0" test "$(cat $o/salio)" = 0
    si "atajos: UNA peticion de tus mas escuchadas y UNA de lo escuchado hace poco, con la llave de la cuenta (aunque se abrio el buscador dos veces)" bash -c "[ \$(grep -c 'GET /v1/me/top/tracks cuenta 200' '$a') = 1 ] && [ \$(grep -c 'GET /v1/me/player/recently-played cuenta 200' '$a') = 1 ]"
    si "atajos: la 1a pedida es la 1a de tus mas escuchadas (can0012)" test "$(pedido $o 1)" = "$(printf 'pedida\tspotify:track:can0012')"
    si "atajos: la 2a es la 1a de lo escuchado hace poco (can0002)" test "$(pedido $o 2)" = "$(printf 'pedida\tspotify:track:can0002')"
    si "atajos: solo esas dos pedidas ($(pedidos $o))" test "$(pedidos $o)" = 2
    si "atajos: el estado cuenta los atajos (atajos=2)" bash -c "grep -qx 'atajos=2' '$o/run/rocola-xp/spotify/catalogo'"
    si "atajos: ni el secreto ni las llaves en los datos ni en /run" sinsecretos "$d" "$o/run" ;;
  pared429)
    # 429 A MEDIA PARED: se abre la de Banda Interminable (off=0 y off=10); entonces Spotify frena (429, 60 s); ARRIBA: la 2a pagina pide off=20
    # (429) y off=30 ya no sale; ABAJO y ARRIBA otra vez: nada a la red (frena); REGRESAR: el buscador (de memoria); elegir Orquesta: nada a la
    # red, el aviso de XP y el buscador se queda
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,20:38,22.5:40,23.5:38,25:27,26:37,26.5:13" 30 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 21.5 pared-429),$(cap 27.2 buscador-429-artista)"
    a="$W/$e/api/peticiones.txt"
    ( t=0; until grep -q 'art50/albums app 200 t=album,single off=10$' "$a" 2>/dev/null || [ $t -gt 400 ]; do sleep 0.1; t=$((t + 1)); done; control "429?seg=60" ) &
    espera $e; o="$W/$e"; cuota "$a"
    si "pared429: sale con 0" test "$(cat $o/salio)" = 0
    si "pared429: UN 429 y despues NINGUNA peticion a /v1 (la 2a pagina, off=20, nunca llego)" bash -c "[ \$(grep -c ' 429 ' '$a') = 1 ] && grep ' /v1/' '$a' | tail -1 | grep -q ' 429 ' && ! grep -q 'app 200 t=album,single off=20$' '$a'"
    si "pared429: de Orquesta nada (frena)" bash -c "! grep -q '/v1/.*art99' '$a'"
    si "pared429: la bitacora dice que frena y que la pagina no llego" bash -c "grep -q 'Spotify frena (429)' '$d/rocola_os_bitacora.txt' && grep -q 'no llego una pagina de la pared: Spotify frena' '$d/rocola_os_bitacora.txt'"
    si "pared429: el estado dice api=frena" bash -c "grep -qx 'api=frena' '$o/run/rocola-xp/spotify/catalogo'" ;;
  mantenido)
    # (revision funcionamiento-y-reglas) EL ROJO MANTENIDO EN LA PILA: con la repeticion de XP (a los 500 ms, ~30 por segundo). En un disco de
    # la pared, el rojo mantenido 1,5 s lleva a la pared y ahi se queda (sus repeticiones no siguen hasta el buscador): PONER entra al mismo
    # disco y PONER pide su 1a (can5181); REGRESAR: la pared. En la pared, el rojo mantenido 1,5 s: el buscador, y sus repeticiones NO borran lo escrito (PONER abre
    # otra vez la pared de Banda: 2a vez en la bitacora). ROJO+ARRIBA en la pared (el rojo primero, como se abre el buscador): el buscador se
    # queda abierto con lo escrito (PONER la abre una 3a vez), no se cierra dejando la pared de XP
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,20:38,22.5:13,24.5:27~1500,27:13,28.5:13,30:27,31:27~1500,34:13,36:27~1200,36.4:38,38.5:13,40.5:27" 43 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 26.5 pared-tras-el-rojo-mantenido-en-un-disco),$(cap 33.5 buscador-tras-el-rojo-mantenido),$(cap 38 buscador-tras-rojo-y-arriba-en-la-pared)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    si "mantenido: sale con 0" test "$(cat $o/salio)" = 0
    si "mantenido: el rojo mantenido en el disco se quedo en la pared: la 1a pedida es la 1a del mismo disco (can5181)" test "$(pedido $o 1)" = "$(printf 'pedida\tspotify:track:can5181')"
    si "mantenido: solo esa pedida ($(pedidos $o))" test "$(pedidos $o)" = 1
    si "mantenido: el rojo mantenido en la pared no borro lo escrito y ROJO+ARRIBA no cerro el buscador (la pared de Banda abierta 3 veces: $(grep -c 'pared del buscador: pared_artista (41 casillas)' $d/rocola_os_bitacora.txt))" bash -c "[ \$(grep -c 'pared del buscador: pared_artista (41 casillas)' '$d/rocola_os_bitacora.txt') = 3 ]"
    si "mantenido: de Orquesta nada, y la pared de Banda de memoria (4 peticiones de artista: off=0..30)" bash -c "! grep -q '/v1/.*art99' '$a' && [ \$(grep -c '/v1/artists/' '$a') = 4 ]" ;;
  tiempo)
    # (revision funcionamiento-y-reglas) LA PILA CON LA ATRACCION, MONEDAS Y EL BUSCADOR CERRADO POR TIEMPO: la pared de Banda abierta y nada
    # mas: a los 40 s entra la atraccion; la moneda la despierta (y acredita) y la pared sigue ahi; REGRESAR: el buscador con lo escrito
    # (PONER la abre otra vez, de memoria); REGRESAR: el buscador; un minuto sin tocar el buscador (solo dos monedas, que no lo cuentan como
    # uso pero alejan la atraccion): se cierra solo y queda la pared de XP de antes de abrirlo; ahi REGRESAR no hace nada (XP) y PONER entra
    # al disco de XP elegido (si siguiera el buscador, abriria la pared de Banda; si quedara una pared de Spotify, pediria un disco a /v1);
    # REGRESAR vuelve a su pared (XP, BackToAlbums)
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,62:67,63.5:27,65:13,66.5:27,90:67,120:67,128:27,129:13,131.5:27" 134 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 60 atraccion-sobre-la-pared),$(cap 63 pared-tras-la-moneda),$(cap 64.5 buscador-tras-la-moneda),$(cap 68 buscador-otra-vez),$(cap 127.5 pared-xp-tras-cerrarse-por-tiempo),$(cap 130.5 disco-xp-tras-el-tiempo),$(cap 133 pared-xp-al-final)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    si "tiempo: sale con 0" test "$(cat $o/salio)" = 0
    si "tiempo: tras la atraccion y la moneda, REGRESAR volvio al buscador con lo escrito (la pared de Banda abierta 2 veces)" bash -c "[ \$(grep -c 'pared del buscador: pared_artista (41 casillas)' '$d/rocola_os_bitacora.txt') = 2 ]"
    si "tiempo: la pared de Banda de memoria la 2a vez (2 peticiones de artista) y nada de Orquesta" bash -c "[ \$(grep -c '/v1/artists/' '$a') = 2 ] && ! grep -q '/v1/.*art99' '$a'"
    si "tiempo: nada de Spotify pedido ($(pedidos $o))" test "$(pedidos $o)" = 0
    si "tiempo: el buscador se cerro solo y quedo la pared de XP: PONER entro a un disco de XP (ningun disco pedido a /v1 ni la pared de Banda otra vez)" bash -c "! grep -q '/v1/albums/' '$a' && [ \$(grep -c 'pared del buscador: pared_artista' '$d/rocola_os_bitacora.txt') = 2 ]" ;;
  hojea)
    # (revision cuota-hilos-y-fallos) HOJEAR DEPRISA CON LA RED LENTA: Banda Interminable con 300 discos (/control/muchos: su pared, 301 casillas,
    # 17 paginas) y cada peticion a /v1 400 ms mas lenta. Se abre la pared y se MANTIENE ARRIBA 2,5 s (la repeticion de XP la lleva hasta la
    # ultima pagina): las paginas que pasaron sin que nadie las mirara NO se piden despues (de la cola se quitan las que ya no se miran); la
    # ultima (off=280 y 290) si, una vez. Despues un 503 a media pared (2 seguidos: la peticion y su reintento): ABAJO pide lo que le falta
    # a la 16a (off=260 y 270, o solo uno si el otro llego al pasar) y el primero da 503; ARRIBA y ABAJO otra vez: se pide de nuevo y llega.
    # Lo que se dejo no se apunta como fallo.
    # (2-12-2026: desde C4 dos 5xx seguidos frenan la API 15 s -una sonda por plazo-: el ABAJO que vuelve a mirar la pagina va a los 45 s, pasado
    # el freno del 503 de los 26-28 s; antes iba a los 30 s y ya no pedia nada)
    apifalsa $e; d=$(datos $e encendido); control muchos; control "lento?ms=400"
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,20:38~2500,26:40,29:38,45:40" 50 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 19.5 pared-hojea-al-abrir),$(cap 25.5 pared-hojea-ultima),$(cap 28.5 pared-hojea-503),$(cap 49 pared-hojea-tras-el-503)"
    ( sleep 25.7; control "5xx?n=2" ) &
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    grep '/v1/artists/' "$a" | sed 's/^/   /' | tr '\n' ';' | cut -c1-900; echo
    na=$(grep -c '/v1/artists/art50/albums' "$a")
    si "hojea: sale con 0" test "$(cat $o/salio)" = 0
    si "hojea: hojeando deprisa, las paginas que nadie miro no se pidieron ($na peticiones de la pared, de las 30 que harian falta para todas; tope 16)" test "$na" -le 16
    si "hojea: la ultima pagina (off=280 y off=290) se pidio una vez cada una y llego" bash -c "for n in 280 290; do [ \$(grep -c 'art50/albums app 200 t=album,single off='\$n'$' '$a') = 1 ] || exit 1; done"
    x=$(grep -m1 'art50/albums app 503 ' "$a" | sed 's/.* off=//')
    si "hojea: el 503 a media pared: el bloque que faltaba en la 16a (off=${x:-ninguno}) dio 503 (la peticion y su reintento) y despues, al volver a mirar la pagina, llego una vez" bash -c "[ -n '$x' ] && [ \$(grep -c 'art50/albums app 503 t=album,single off=$x$' '$a') = 2 ] && [ \$(grep -c 'art50/albums app 200 t=album,single off=$x$' '$a') = 1 ] && [ \$(grep -n 'art50/albums app 200 t=album,single off=$x$' '$a' | cut -d: -f1) -gt \$(grep -n 'art50/albums app 503 ' '$a' | tail -1 | cut -d: -f1) ] && for n in 260 270; do [ \$(grep -c 'art50/albums app 200 t=album,single off='\$n'$' '$a') = 1 ] || exit 1; done"
    si "hojea: la bitacora dice el 503 de la pagina y nada de las que se dejaron" bash -c "grep -q 'no llego una pagina de la pared: la API contesto 503' '$d/rocola_os_bitacora.txt' && ! grep -q 'ya no se mira' '$d/rocola_os_bitacora.txt'"
    si "hojea: el estado cuenta las dejadas (dejadas=N, N > 0)" bash -c "grep -qE '^dejadas=[1-9][0-9]*$' '$o/run/rocola-xp/spotify/catalogo'" ;;
  atajos503)
    # (revision cuota-hilos-y-fallos) LOS ATAJOS DE SP9 CON SPOTIFY CAIDO AL ABRIR EL BUSCADOR: los dos dan 503 (sin reintento: no los espera
    # nadie mirando; 1-12-2026: sin la flecha derecha: «Tus mas escuchadas» es ahora el primer atajo); se cierra el buscador y, abierto otra vez antes del minuto, nada se pide; pasado el minuto (una moneda despierta de la
    # atraccion), al abrirlo se piden otra vez, llegan y en «Tus mas escuchadas» PONER pide su 1a. Ni una peticion mas.
    apifalsa $e; d=$(datos $e cuenta)
    ( sleep 7.6; control "5xx?n=2" ) &
    abre $e "$d" "7:67,8:27+38,10:27+38,30:27+38,31.5:27+38,69:67,70.5:27+38,73:38,73.5:38,75.5:13,77.5:13" 80 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 9.5 buscador-atajos-503),$(cap 72.5 buscador-atajos-tras-el-minuto)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    grep '/v1/me/' "$a" | sed 's/^/   /'
    si "atajos503: sale con 0" test "$(cat $o/salio)" = 0
    si "atajos503: lo de la cuenta de la letra (me/tracks, me/albums, me/playlists) NO se pide (24-11-2026, A1: sin la letra en la pared no se ve)" bash -c "! grep -qE 'GET /v1/me/(tracks|albums|playlists) ' '$a'"
    si "atajos503: cada atajo, un 503 y despues (pasado el minuto) un 200, nada mas" bash -c "for r in top/tracks player/recently-played; do [ \$(grep -c \"GET /v1/me/\$r cuenta 503\" '$a') = 1 ] && [ \$(grep -c \"GET /v1/me/\$r cuenta 200\" '$a') = 1 ] && [ \$(grep -c \"/v1/me/\$r\" '$a') = 2 ] || exit 1; done"
    si "atajos503: la 1a pedida es la 1a de tus mas escuchadas (can0012)" test "$(pedido $o 1)" = "$(printf 'pedida\tspotify:track:can0012')"
    si "atajos503: solo esa pedida ($(pedidos $o))" test "$(pedidos $o)" = 1
    si "atajos503: la bitacora dice que un atajo no llego (503)" contiene "$d/rocola_os_bitacora.txt" "un atajo no llego: la API contesto 503" ;;
  sinllave)
    # (2a revision funcionamiento-y-reglas) EL MODO ENCENDIDO (como viene de fabrica en la junta) SIN NINGUNA LLAVE (ni la de la API ni la
    # cuenta): las mismas teclas que apagado/cero (buscar, elegir, la pared de XP, un disco de XP, REGRESAR, ARRIBA, REGRESAR): ni una
    # peticion, ninguna pared ni vuelta del buscador, nada cobrado, y la traza igual a la de sin ROCOLA_OS quitando lo de RocolaOs
    apifalsa $e
    T="$BASE,$(escribe 9.5 inventad),$(derechas 14 14),17:13,19:27+38,20.5:27,21:13,22.5:27,23:38,23.5:27"
    d=$(datos $e apagado); rm -f "$d/rocola_spotify_api.txt" "$d/rocola_os.txt"; abre $e "$d" "$T" 26 ROCOLA_OS=1   # (la junta) sin rocola_os.txt: el modo va ENCENDIDO DE FABRICA
    espera $e; o="$W/$e"
    si "sinllave: sale con 0" test "$(cat $o/salio)" = 0
    si "sinllave: ninguna peticion a la API falsa (ni la llave)" test "$(wc -l < $o/api/peticiones.txt)" = 0
    si "sinllave: ninguna pared ni vuelta del buscador en la bitacora" bash -c "! grep -qE 'pared del buscador|vuelta al buscador' '$d/rocola_os_bitacora.txt' 2>/dev/null"
    si "sinllave: nada cobrado de Spotify ($(pedidos $o)) ni un play al Soloist falso" bash -c "[ $(pedidos $o) = 0 ] && [ -z \"\$(plays '$o')\" ]"
    if [ -f "$W/apagado/traza.txt" ]; then
      python3 "$XP/Pruebas/Ventanas/guiones/compara_trazas.py" "$W/apagado/traza.txt" "$o/traza.txt" --ignora RocolaOs: --holgura 80 > "$o/compara.txt" 2>&1; r=$?
      sed 's/^/   /' "$o/compara.txt" | head -8
      si "sinllave: la traza igual a la de sin ROCOLA_OS quitando lo de RocolaOs (compara_trazas.py --ignora, holgura 80)" test $r = 0
    fi ;;
  ayuda)
    # (2a revision funcionamiento-y-reglas; CAMBIADA el 26-11-2026: antes la ayuda se abria en medio de la pila, y el dueno pidio que NO se abra
    # dentro del buscador ni de sus paredes y discos: g280, escena sinanidar) LA AYUDA (EL ASISTENTE) EN MEDIO DE LA PILA NO SE ABRE. En la pared de
    # Banda, ROJO+ABAJO: el rojo es REGRESAR (el buscador) y ABAJO con el buscador abierto no abre la estrella; PONER abre la pared otra vez, PONER
    # un disco de ella (casilla 1), ROJO+ABAJO: la pared y la estrella tampoco se abre; REGRESAR: el buscador con lo escrito. El rojo va PRIMERO y
    # mantenido 1 s, y ABAJO 0,3 s despues (como la escena asistente de las ventanas)
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,19.5:27~1000,19.8:40,22.5:13,24.5:13,26.5:27~1000,26.8:40,29.5:27,31:13" 36 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 21.5 ayuda-sobre-el-buscador-desde-la-pared),$(cap 24 pared-otra-vez),$(cap 28.5 ayuda-sobre-la-pared-desde-un-disco),$(cap 30.5 buscador-al-final-de-ayuda)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    si "ayuda: sale con 0" test "$(cat $o/salio)" = 0
    # la ayuda abierta se veria en su captura: el circulo verde de «Poner una cancion» del globo (948,350: con el modo y la llave la pregunta
    # lleva cuatro opciones, un poco mas juntas -asistente-spotify, g76-; con las tres de XP iria en 948,369); cerrada, no
    ca="${CAPTURAS:-$W}"; verde() { python3 -c "import sys;from PIL import Image;p=Image.open(sys.argv[1]).convert('RGB').getpixel((948,350));sys.exit(0 if (p[1]>=200 and p[0]<160)==(sys.argv[2]=='1') else 1)" "$ca/$1.png" "$2"; }
    si "ayuda: la ayuda NO se abrio ni sobre el buscador (desde la pared) ni sobre la pared (desde un disco de ella) (capturas) ni hay rastro en la bitacora" bash -c "$(declare -f verde); ca='$ca'; verde ayuda-sobre-el-buscador-desde-la-pared 0 && verde ayuda-sobre-la-pared-desde-un-disco 0 && verde buscador-al-final-de-ayuda 0 && ! grep -q 'la ayuda con lo de Spotify' '$d/rocola_os_bitacora.txt'"
    si "ayuda: el buscador seguia con lo escrito (REGRESAR de la pared, y otra vez al final) y la pared se abrio tres veces (PONER al final la abre otra vez)" bash -c "[ \$(grep -c 'pared del buscador: pared_artista (41 casillas)' '$d/rocola_os_bitacora.txt') = 3 ] && [ \$(grep -c 'REGRESAR: de vuelta al buscador con «interminable»' '$d/rocola_os_bitacora.txt') = 2 ]"
    si "ayuda: nada pedido ($(pedidos $o)) y de Orquesta nada" bash -c "[ $(pedidos $o) = 0 ] && ! grep -q '/v1/.*art99' '$a'" ;;
  miente)
    # (revision cuota-hilos-y-fallos, 2a pasada) EL «TOTAL» DE SEARCH QUE DICE DE MAS: Spotify da en search un «total» estimado que puede
    # quedarse muy por encima (aqui 1000 para los 41 discos de «interminable»). Se abre «Todos los discos» y ARRIBA hasta la 3a pagina (la
    # ultima de verdad: off=40 trae 1) y otra vez; despues 7 s sin tocar nada. Sin el arreglo, cada bloque vacio corria la lista, la pagina
    # pedia los siguientes y asi solo hasta off=990 (unas 95 peticiones); con el, la lista se acaba donde se acaba: off=0 a 50 como mucho
    apifalsa $e; d=$(datos $e encendido); control "miente?total=1000"
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),16.4:40,16.8:40,17.2:40,17.6:40,18:40,18.4:40,19.5:13,22:38,23.5:38,25.5:38,27:38" 35 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 21.5 pared-todos-miente),$(cap 33 pared-todos-miente-al-final)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    na=$(grep -c 't=album off=' "$a")
    si "miente: sale con 0" test "$(cat $o/salio)" = 0
    si "miente: las 5 paginas de verdad (off=0 a 40) una vez cada una" bash -c "for n in 0 10 20 30 40; do [ \$(grep -c 'GET /v1/search app 200 q=interminable t=album off='\$n'$' '$a') = 1 ] || exit 1; done"
    si "miente: nada mas alla del final ($na paginas de la busqueda de discos; como mucho 7: off=50 y 60 pueden salir con la 3a pagina; la 53, A1)" bash -c "[ $na -le 7 ] && ! grep -qE 't=album off=([7-9][0-9]|[1-9][0-9][0-9])$' '$a'"
    si "miente: la pared en la bitacora (con el total que dijo Spotify, 1000 casillas)" contiene "$d/rocola_os_bitacora.txt" "pared del buscador: pared_todos (1000 casillas)" ;;
  portadas)
    # (revision cuota-hilos-y-fallos, 2a pasada) LAS PORTADAS QUE NO SE BAJARON POR LA RED: el servidor de imagenes da 503 a todo hasta los
    # 21 s (el buscador y la pared de Banda Interminable ya se abrieron); antes se quedaban sin portada toda la sesion. Ahora cada una se pide
    # otra vez a los 15 s (y a los 60 s): todas llegan, como mucho 3 veces cada una, y la bitacora lo dice una sola vez
    apifalsa $e; d=$(datos $e encendido); control "imgfalla?n=100000"
    ( sleep 21; control "imgfalla?n=0" ) &
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13" 42 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 20 pared-portadas-sin-red),$(cap 40 pared-portadas-al-volver-la-red)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    n503=$(grep -c ' /img/.* img 503' "$a"); n200=$(grep -c ' /img/.* img 200' "$a")
    echo "   portadas: $n503 con 503, $n200 con 200"
    si "portadas: sale con 0" test "$(cat $o/salio)" = 0
    si "portadas: cada portada que dio 503 llego despues (200) y ninguna se pidio mas de 3 veces ($n503 con 503, $n200 con 200)" bash -c "[ $n503 -gt 0 ] && for f in \$(grep ' img 503' '$a' | awk '{print \$2}' | sort -u); do grep -q \"GET \$f img 200\" '$a' || exit 1; [ \$(grep -c \"GET \$f img\" '$a') -le 3 ] || exit 1; done"
    si "portadas: estan en /run (las de la pared y el buscador: $(ls $o/run/rocola-xp/spotify/portadas 2>/dev/null | grep -c 'jpg$'))" bash -c "[ \$(ls '$o/run/rocola-xp/spotify/portadas' | grep -c 'jpg$') -ge $n200 ] && [ $n200 -gt 0 ]"
    si "portadas: la bitacora lo dice una sola vez ($(grep -c 'una portada no se bajo' $d/rocola_os_bitacora.txt) renglones)" bash -c "[ \$(grep -c 'una portada no se bajo (503)' '$d/rocola_os_bitacora.txt') = 1 ]" ;;
  inactivo)
    # LO QUE SE QUEDA ABIERTO SE CIERRA SOLO (22-11-2026, el dueno: «si un cliente se queda dentro de una pared de discos temporal de
    # Spotify, despues de cierto tiempo se debe cerrar eso y el buscador [...] y tambien si alguien se queda dentro de un disco, despues de
    # 30 segundos se saldra automaticamente de el»). (1) la pared de Banda (17,5 s) sin tocar nada: a los 59 s sigue, a los 61 s se cerro
    # toda y queda la pared de XP de antes (la moneda de los 81 s despierta la atraccion); (2) «mentira»: su disco desde el buscador (90,5 s):
    # a los 31 s, la pared de XP (no el buscador); (3) la pared de Banda y su 1a casilla («Canciones de»): a los 31 s, la pared de XP;
    # (4) un disco de XP (PONER en la pared de XP): a los 30 s, su pared, como siempre
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,81:67,82:27+38,$(escribe 83.5 mentira),$(derechas 86.5 14),90.5:13,124:67,125:27+38,$(escribe 126.5 interminable),$(derechas 130.5 14),133:37,133.5:13,136:13,170:13" 206 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 80 inactivo-pared-xp-tras-60-s),$(cap 119.5 inactivo-disco-del-buscador-a-los-29-s),$(cap 123 inactivo-pared-xp-tras-30-s-en-el-disco),$(cap 165 inactivo-disco-de-la-pared-a-los-29-s),$(cap 168.5 inactivo-pared-xp-tras-30-s-en-el-disco-de-la-pared),$(cap 171.5 inactivo-disco-xp),$(cap 199 inactivo-disco-xp-a-los-29-s),$(cap 203 inactivo-pared-xp-tras-30-s-en-el-disco-xp)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"; cuota "$a"; ca="${CAPTURAS:-$W}"
    grep 'se cierra todo lo del buscador' "$b" | sed 's/^/   /'
    si "inactivo: sale con 0" test "$(cat $o/salio)" = 0
    si "inactivo: la pared del buscador se cerro sola a los 60 s (una vez)" bash -c "[ \$(grep -c 'se cierra todo lo del buscador (una pared del buscador, 60 s sin tocar nada)' '$b') = 1 ]"
    si "inactivo: el disco del buscador se cerro solo a los 30 s (una vez)" bash -c "[ \$(grep -c 'se cierra todo lo del buscador (un disco del buscador, 30 s sin tocar nada)' '$b') = 1 ]"
    si "inactivo: el disco de la pared del buscador se cerro solo a los 30 s (una vez)" bash -c "[ \$(grep -c 'se cierra todo lo del buscador (un disco de una pared del buscador, 30 s sin tocar nada)' '$b') = 1 ]"
    l=$(grep 'se cierra todo lo del buscador' "$b" | sed 's/.*letra //' | sort -u)
    si "inactivo: las tres veces quedo la pared de XP en la letra de antes de abrir el buscador (letra $(echo $l | tr '\n' ' '))" bash -c "[ \$(echo '$l' | wc -l) = 1 ] && [ -n '$l' ] && [ '$l' != '♪' ]"
    # (a los 59 s la atraccion de XP -40 s- tapa la pared; la hora del cierre la dice la bitacora)
    rojo61=$(colores "$ca/inactivo-pared-xp-tras-60-s.png" 228 72 72 300 58 424 36)
    si "inactivo: tras los 60 s, la pared de XP sin el letrero de la pared del buscador ($rojo61 puntos rojos)" test "$rojo61" -lt 40
    dd=$(distintos "$ca/inactivo-disco-del-buscador-a-los-29-s.png" "$ca/inactivo-pared-xp-tras-30-s-en-el-disco.png" 0 100 1024 600 40)
    si "inactivo: a los 29 s el disco del buscador seguia abierto y a los 31 s no ($dd puntos distintos)" test "$dd" -gt 20000
    dx=$(distintos "$ca/inactivo-disco-xp-a-los-29-s.png" "$ca/inactivo-pared-xp-tras-30-s-en-el-disco-xp.png" 0 100 1024 600 40); dp=$(distintos "$ca/inactivo-pared-xp-tras-30-s-en-el-disco-de-la-pared.png" "$ca/inactivo-pared-xp-tras-30-s-en-el-disco-xp.png" 0 100 1024 600 40)
    si "inactivo: el disco de XP salio solo a los 30 s a su pared, como siempre ($dx puntos distintos del disco; $dp de la pared de antes)" test "$dx" -gt 20000 -a "$dp" -lt 20000
    si "inactivo: el buscador no se volvio a abrir solo (solo las 3 veces que se abrio a mano)" bash -c "[ \$(grep -c 'pared del buscador: pared_artista (41 casillas)' '$b') = 2 ]"
    si "inactivo: nada de Spotify pedido ($(pedidos $o))" test "$(pedidos $o)" = 0 ;;
  cargando)
    # (23-11-2026) EL ANILLO DE CARGA: con Spotify 1,2 s mas lento (/control/lento) y «tema» escrito, el buscador NO ensena resultados mientras espera:
    # la casilla dice «Buscando…», a los 150 ms sale el anillo (arco de color de genero girando una vuelta cada 0,9 s) con «Cargando…» debajo, y al
    # llegar Spotify salen las tarjetas de XP y de Spotify juntas y el anillo se va. Capturas: durante la espera (dos angulos) y despues.
    # (1-12-2026) la tarjeta «BUSCANDO / Cargando…» es de ANTES del buscador nuevo (con el, lo del disco sale al instante y lo de Spotify llega a casillas reservadas:
    # escena espera): aqui con buscador2=0
    apifalsa $e; d=$(datos $e encendido); control "lento?ms=1700"; printf 'buscador2=0\n' >> "$d/rocola_os.txt"
    abre $e "$d" "$BASE,$(escribe 9.5 tema)" 17 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 10.6 cargando-1),$(cap 11.35 cargando-2),$(cap 11.95 cargando-3),$(cap 14.5 cargando-resultados)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; ca="${CAPTURAS:-$W}"
    si "cargando: sale con 0" test "$(cat $o/salio)" = 0
    si "cargando: la busqueda a Spotify se hizo una vez con todo lo escrito (q=tema)" bash -c "grep '/v1/search' '$a' | tail -1 | grep -q ' q=tema\$'"
    # el anillo: dentro de los resultados, centrado, a un cuarto de su alto (RocolaOs.BuscadorCargando.cs): su recuadro, de 220x110, tomado de la captura
    A1=$(python3 "$G/anillo.py" "$ca/cargando-1.png" "$ca/cargando-2.png" "$ca/cargando-3.png" "$ca/cargando-resultados.png" 2>&1); echo "$A1" | sed 's/^/   /'
    si "cargando: durante la espera sale el anillo (a unos 0,5 s de empezar a esperar, en su sitio)" bash -c "echo '$A1' | grep -q 'ring1=ok'"
    si "cargando: el anillo gira (el arco no esta en el mismo sitio en dos capturas con 0,4 s)" bash -c "echo '$A1' | grep -q 'gira=ok'"
    si "cargando: sin tarjetas mientras se espera, y con ellas (y sin anillo) al llegar Spotify" bash -c "echo '$A1' | grep -q 'tarjetas=ok'"
    si "cargando: el aviso de XP «Sin resultados para...» no sale mientras se espera (el sitio de arriba de los resultados queda vacio)" bash -c "echo '$A1' | grep -q 'aviso=ok'"
    si "cargando: la casilla de arriba cambia al llegar (de «Buscando…» al numero)" bash -c "echo '$A1' | grep -q 'casilla=ok'" ;;
  recorte)
    # EL RECORTE DE /run (24-11-2026, A8): al abrir el buscador, un hilo de fondo suma portadas y miniaturas de Spotify de /run y, si pasan del tope
    # (aqui 100 KB, ROCOLA_SPOTIFY_RECORTE_BYTES), borra las de acceso mas viejo, nunca las de menos de 30 min ni las protegidas. Se preparan en /run
    # 20 portadas falsas de 10 KB y 10 miniaturas, todas de hace dos horas salvo una portada de ayer-noche y dos recientes (de hace 5 min)
    apifalsa $e; d=$(datos $e encendido); o="$W/$e"
    r="$o/run/rocola-xp/spotify"; mkdir -p "$r/portadas" "$r/miniaturas"
    for i in $(seq 1 20); do head -c 10240 /dev/zero > "$r/portadas/vieja$i.jpg"; done
    for i in $(seq 1 10); do head -c 10240 /dev/zero > "$r/miniaturas/mini$i.png"; done
    touch -d '2 hours ago' "$r"/portadas/vieja*.jpg "$r"/miniaturas/mini*.png
    for i in 1 2; do head -c 10240 /dev/zero > "$r/portadas/reciente$i.jpg"; touch -d '5 minutes ago' "$r/portadas/reciente$i.jpg"; done
    abre $e "$d" "$BASE" 14 ROCOLA_OS=1 ROCOLA_SPOTIFY_RECORTE_BYTES=102400
    espera $e
    n=$(ls "$r/portadas" "$r/miniaturas" | grep -cE 'jpg|png'); mb=$(cat "$r"/portadas/* "$r"/miniaturas/* 2>/dev/null | wc -c)
    si "recorte: sale con 0" test "$(cat $o/salio)" = 0
    si "recorte: queda por debajo del tope de 100 KB entre las dos carpetas ($mb bytes en $n archivos)" test "$mb" -le 102400
    si "recorte: se borraron las mas viejas (y quedan algunas: no se barrio todo)" bash -c "[ $n -gt 2 ] && [ \$(ls '$r/portadas' | grep -c vieja) -lt 20 ]"
    si "recorte: las recientes (5 min) siguen" bash -c "[ -f '$r/portadas/reciente1.jpg' ] && [ -f '$r/portadas/reciente2.jpg' ]" ;;
  sinanidar)
    # NI OTRO BUSCADOR NI LA ESTRELLA DENTRO DE LO DEL BUSCADOR (26-11-2026, el dueno: «se puede abrir otro buscador dentro de una pared de discos
    # temporal, y dentro del buscador se puede abrir el asistente, tampoco se debe poder abrir el asistente dentro de una pared de discos
    # temporal»; g279 en Form1.cs, g280 en AsistenteRocola.cs; RocolaOs.BuscadorSinAnidar.cs). OJO: en una pared o un disco del buscador el rojo
    # (REGRESAR) actua AL BAJAR (g53, g54): el rojo solo ya vuelve (del disco a la pared, de la pared al buscador) y la 2a tecla del combo llega
    # cuando ya se esta un paso mas atras. La pared de Banda se abre a los 17 s y su disco a los 19,5 s:
    #  a) del disco, ROJO+ARRIBA (21,5 s): el rojo vuelve a la pared y ARRIBA no abre otro buscador encima de ella (antes si)
    #  c) del disco otra vez (25 s), ROJO+ABAJO (26,5 s): vuelve a la pared y la estrella no se abre encima de ella (antes si)
    #  b) ROJO+ABAJO en la pared (30,5 s): el rojo vuelve al buscador con lo escrito y la estrella no se abre encima de el (antes si)
    #  d) en la pared de XP: ROJO+ARRIBA abre el buscador (38,5 s) y lo cierra (41,5 s), ROJO+ABAJO abre la estrella (45 s) y el rojo la cierra (49 s)
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,19.5:13,21.5:27~1000,21.8:38,25:13,26.5:27~1000,26.8:40,30.5:27~1000,30.8:40,34.5:27~1000,34.8:38,38.5:27~1000,38.8:38,41.5:27~1000,41.8:38,45:27~1000,45.3:40,49:27" 53 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 18.5 sinanidar-pared),$(cap 20.8 sinanidar-disco),$(cap 23.5 sinanidar-pared-tras-rojo-arriba),$(cap 28.5 sinanidar-pared-tras-rojo-abajo),$(cap 32.5 sinanidar-buscador-tras-rojo-abajo),$(cap 36.5 sinanidar-pared-de-xp),$(cap 40.5 sinanidar-buscador-abierto-en-xp),$(cap 43.5 sinanidar-pared-de-xp-otra-vez),$(cap 47.5 sinanidar-estrella-en-xp),$(cap 51 sinanidar-estrella-cerrada)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    ca="${CAPTURAS:-$W}"; b="$d/rocola_os_bitacora.txt"
    verde() { python3 -c "import sys;from PIL import Image;p=Image.open(sys.argv[1]).convert('RGB').getpixel((948,350));sys.exit(0 if (p[1]>=200 and p[0]<160)==(sys.argv[2]=='1') else 1)" "$ca/$1.png" "$2"; }
    dif() { distintos "$ca/sinanidar-$1.png" "$ca/sinanidar-$2.png" 0 0 1024 768 40; }
    # (1-12-2026) «la misma pared» = menos de 60 000 puntos distintos (antes 20 000): entre dos capturas de la pared cambian el cubo de la casilla elegida,
    # que gira, su letrero («10 canciones» y, tras entrar, «20 canciones») y la estrella: unos 20 000 puntos; un buscador o un disco encima son mas de 400 000
    si "sinanidar: sale con 0" test "$(cat $o/salio)" = 0
    si "sinanidar: la pared de Banda se abrio una vez (17 s) y ninguna mas" test "$(cuenta $b 'pared del buscador: pared_artista \(41 casillas\)')" = 1
    si "sinanidar: el disco de la pared se abrio ($(dif pared disco) puntos distintos de la pared)" test "$(dif pared disco)" -gt 20000
    si "sinanidar a: del disco, ROJO+ARRIBA volvio a la pared y no abrio otro buscador ($(dif pared pared-tras-rojo-arriba) puntos distintos de la pared)" test "$(dif pared pared-tras-rojo-arriba)" -lt 60000
    si "sinanidar c: del disco, ROJO+ABAJO volvio a la pared y no abrio la estrella (sin el circulo verde; $(dif pared pared-tras-rojo-abajo) puntos distintos de la pared)" bash -c "$(declare -f verde); ca='$ca'; verde sinanidar-pared-tras-rojo-abajo 0 && [ $(dif pared pared-tras-rojo-abajo) -lt 60000 ]"
    si "sinanidar b: de la pared, ROJO+ABAJO volvio al buscador con lo escrito (una vez) y no abrio la estrella (sin verde; $(dif pared buscador-tras-rojo-abajo) puntos distintos de la pared: es el buscador)" bash -c "$(declare -f verde); ca='$ca'; verde sinanidar-buscador-tras-rojo-abajo 0 && [ $(dif pared buscador-tras-rojo-abajo) -gt 20000 ] && [ $(cuenta $b 'REGRESAR: de vuelta al buscador con «interminable»') = 1 ]"
    si "sinanidar: la estrella no se abrio hasta la pared de XP (una sola apertura en la bitacora)" test "$(cuenta $b 'la ayuda con lo de Spotify')" = 1
    si "sinanidar d: en la pared de XP, ROJO+ARRIBA abrio el buscador ($(dif pared-de-xp buscador-abierto-en-xp) puntos distintos) y otro ROJO+ARRIBA lo cerro (vuelve la pared: $(dif pared-de-xp pared-de-xp-otra-vez))" bash -c "[ $(dif pared-de-xp buscador-abierto-en-xp) -gt 20000 ] && [ $(dif pared-de-xp pared-de-xp-otra-vez) -lt 20000 ]"
    si "sinanidar d: en la pared de XP, ROJO+ABAJO abrio la estrella (circulo verde) y el rojo la cerro" bash -c "$(declare -f verde); ca='$ca'; verde sinanidar-estrella-en-xp 1 && verde sinanidar-estrella-cerrada 0"
    si "sinanidar: nada pedido" test "$(pedidos $o)" = 0 ;;
  espera|espera1080)
    # EL BUSCADOR NUEVO CON SPOTIFY (1-12-2026, encargo S: B5, B7 y V1 de REDISENO_BUSCADOR/PROPUESTA.md; RocolaOs.BuscadorEspera.cs): «los imbentados» (con una falta)
    # tecleado despacio, con tu artista «Los Inventados» (3 canciones tuyas) y la API falsa 2,5 s mas lenta (/control/lento).
    #  (1) a los 0,3 s de la ultima letra ya se ven las del disco (el artista y sus canciones, por B6) y NO la tarjeta «BUSCANDO / Cargando…»;
    #  (2) a Spotify le sale UNA sola pregunta, a unos 400 ms de la ultima tecla y con lo escrito ya corregido (q=los inventados);
    #  (3) mientras contesta hay cuatro casillas punteadas «BUSCANDO EN SPOTIFY» detras de lo fuerte del disco y la casilla de arriba dice «N resultados · y Spotify…»;
    #  (4) al llegar la respuesta las casillas se llenan con lo de Spotify y lo de arriba no se movio;
    #  (5) se borra todo y se vuelve a teclear lo mismo: de memoria, sin otra pregunta y sin casillas, todo en un solo orden.
    # espera1080: lo mismo a 1920x1080 (la unica captura de esa medida)
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"; control "lento?ms=2500"
    mp=$(find "$d/musica" -name "02 Cancion 2.mp3" | sort | head -1); pd="$d/musica/Los Inventados - Disco Dos"; mkdir -p "$pd"
    for i in 1 2 3; do ffmpeg -v error -y -i "$mp" -c copy -metadata artist="Los Inventados" -metadata album="Disco Dos" -metadata title="Tema Propio $i" "$pd/0$i Tema Propio $i.mp3"; done
    r=$(for i in $(seq 0 13); do printf ',%s:8' "$(echo "17.5 + $i * 0.1" | bc)"; done)
    pant=fuera:1024x768; [ $e = espera1080 ] && pant=fuera:1920x1080
    abre $e "$d" "$BASE,$(escribe2 9.5 'los imbentados')$r,$(escribe2 20 'los imbentados')" 28 ROCOLA_OS=1 ROCOLA_PANTALLA=$pant \
      ROCOLA_CAPTURA="$(cap 13.05 S-$e-1-disco-al-instante),$(cap 13.7 S-$e-2-casillas),$(cap 17.2 S-$e-3-llego),$(cap 24.3 S-$e-4-de-memoria)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; ca="${CAPTURAS:-$W}"; b="$d/rocola_os_bitacora.txt"; est="$o/run/rocola-xp/spotify/catalogo"
    grep -v '/img/' "$a" | sed 's/^/   /' | head -8
    ms=$(grep '^busqueda_desde_tecla_ms=' "$est" 2>/dev/null | cut -d= -f2); echo "   la pregunta salio a $ms ms de la ultima tecla"
    # el rectangulo de los resultados en esa medida (x, y, ancho, alto de la zona de tarjetas y de sus dos primeras filas)
    if [ $e = espera1080 ]; then ZX=910; ZY=263; ZW=971; ZH=635; FH=312; else ZX=524; ZY=152; ZW=478; ZH=465; FH=180; fi
    verde() { colores "$ca/S-$e-$1.png" 47 124 97 $ZX $ZY $ZW $ZH; }   # los puntos del borde punteado verdoso de las casillas
    dif() { distintos "$ca/S-$e-$1.png" "$ca/S-$e-$2.png" $ZX $ZY $ZW $FH 40; }   # lo que cambio en las dos primeras filas
    echo "   verde: 1=$(verde 1-disco-al-instante) 2=$(verde 2-casillas) 3=$(verde 3-llego) 4=$(verde 4-de-memoria); dos primeras filas, de las casillas a la llegada: $(dif 2-casillas 3-llego) puntos distintos"
    si "$e: sale con 0" test "$(cat $o/salio)" = 0
    si "$e: UNA sola pregunta a Spotify y con lo escrito ya corregido (q=los inventados; $(grep -c '/v1/search' $a) busquedas)" bash -c "[ \$(grep -c '/v1/search' '$a') = 1 ] && grep '/v1/search' '$a' | grep -q ' q=los inventados\$'"
    si "$e: la pregunta salio a unos 400 ms de la ultima tecla ($ms ms)" bash -c "[ '${ms:--1}' -ge 380 ] && [ '${ms:--1}' -le 700 ]"
    interior=$(colores "$ca/S-$e-1-disco-al-instante.png" 25 32 67 $ZX $ZY $ZW $ZH)   # (los puntos del fondo de las tarjetas; el borde punteado y el resto de verdes: unos 220 de base)
    si "$e: a los 0,3 s de la ultima letra ya hay resultados del disco en pantalla ($interior puntos de tarjeta; no la tarjeta grande «BUSCANDO / Cargando…» que lo tapa todo) y ya las casillas ($(verde 1-disco-al-instante) puntos verdes)" bash -c "[ $interior -gt 40000 ] && [ $(verde 1-disco-al-instante) -gt 1000 ]"
    si "$e: mientras Spotify contesta (0,95 s despues) siguen las casillas reservadas (borde punteado verdoso: $(verde 2-casillas) puntos)" test "$(verde 2-casillas)" -gt 1000
    si "$e: al llegar la respuesta las casillas se van ($(verde 3-llego) puntos verdes)" test "$(verde 3-llego)" -lt 600
    si "$e: lo de arriba no se movio al llegar la respuesta ($(dif 2-casillas 3-llego) puntos distintos en las dos primeras filas)" test "$(dif 2-casillas 3-llego)" -lt 1500
    si "$e: y lo de las casillas si cambio (llego lo de Spotify: $(distintos $ca/S-$e-2-casillas.png $ca/S-$e-3-llego.png $ZX $((ZY + FH)) $ZW $((ZH - FH)) 40) puntos distintos debajo)" test "$(distintos $ca/S-$e-2-casillas.png $ca/S-$e-3-llego.png $ZX $((ZY + FH)) $ZW $((ZH - FH)) 40)" -gt 8000
    si "$e: la 2.a vez que se teclea lo mismo: sin casillas ($(verde 4-de-memoria) puntos verdes) y sin otra pregunta (una sola busqueda en total)" bash -c "[ $(verde 4-de-memoria) -lt 600 ] && [ \$(grep -c '/v1/search' '$a') = 1 ]"
    si "$e: ni el secreto ni las llaves en los datos ni en /run" sinsecretos "$d" "$o/run"
    si "$e: nada pedido" test "$(pedidos $o)" = 0 ;;
  viejo)
    # LO DE HOY, CON buscador2=0 (1-12-2026): sin el buscador nuevo la lista del disco se esconde mientras Spotify contesta (la tarjeta «BUSCANDO / Cargando…», escena
    # cargando) y, cuando se sabe, lo de Spotify entra DETRAS de las primeras 8 del disco. «tema» con 13 canciones tuyas con «tema» (3 y 10 mas); se escribe, se borra y se vuelve
    # a escribir (la 2.a vez de memoria); ROCOLA_BUSCADOR2_VUELCA apunta cada lista que quedo
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"; control "lento?ms=1200"; printf 'buscador2=0\n' >> "$d/rocola_os.txt"
    mp=$(find "$d/musica" -name "02 Cancion 2.mp3" | sort | head -1)
    for i in $(seq 1 10); do ffmpeg -v error -y -i "$mp" -c copy -metadata artist="Otra Banda" -metadata title="Tema Extra $i" "$d/musica/Otra Banda/1$i Tema Extra $i.mp3"; done
    r=$(for i in $(seq 0 3); do printf ',%s:8' "$(echo "14 + $i * 0.1" | bc)"; done)
    abre $e "$d" "$BASE,$(escribe 9.5 tema)$r,$(escribe 17 tema)" 22 ROCOLA_OS=1 ROCOLA_BUSCADOR2_VUELCA="$W/$e/vuelca.txt"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    python3 - "$o/vuelca.txt" > "$o/orden.txt" <<'PY'
import sys
ls = [l.rstrip("\n").split("\t", 2) for l in open(sys.argv[1], encoding="utf-8")]
tema = [l for l in ls if len(l) == 3 and l[0] == "tema"]
print("primera", tema[0][1] if tema else -1)
if tema:
    it = tema[-1][2].split(";;") if tema[-1][2] else []
    print("ultima", len(it), next((i for i, x in enumerate(it) if x.split(":", 1)[1].startswith("Los Inventados - ")), -1))
PY
    sed 's/^/   /' "$o/orden.txt"
    si "viejo: sale con 0" test "$(cat $o/salio)" = 0
    si "viejo: sin el buscador nuevo, la 1.a vez la lista se esconde mientras Spotify contesta (el motor viejo, sin casillas: lista vacia)" bash -c "grep -qx 'primera 0' '$o/orden.txt'"
    si "viejo: la 2.a vez (de memoria) lo de Spotify entra detras de las primeras 8 del disco (la 1.a de Spotify es la novena)" bash -c "grep -qx 'ultima [0-9]* 8' '$o/orden.txt'"
    # (el buscador de antes deja salir la pregunta pendiente de «tem» al teclear «tema» de memoria: una busqueda de mas, la de «tem»; el nuevo la cancela, escena artistaspot)
    si "viejo: «tema» se pregunta UNA vez (la 2.a, de memoria, no vuelve a preguntar: $(grep -c ' q=tema$' $a) veces)" test "$(grep -c ' q=tema$' $a)" = 1
    si "viejo: ni «Buscando en Spotify» ni casillas reservadas en la bitacora" nocontiene "$d/rocola_os_bitacora.txt" "Buscando en Spotify" ;;
  artistaspot)
    # B6 CON UN ARTISTA DE SPOTIFY (1-12-2026): «inventad» (en tu musica no hay nadie asi; en Spotify el artista «Los Inventados» y sus canciones) tecleado dos veces. La 1.a, el
    # diccionario aun no lo conoce: lo de Spotify en el orden de los puntos. Entre las dos, lo que contesto Spotify se aprendio (RocolaOsBuscador2.Aprende): la 2.a, de memoria y
    # sin otra pregunta, su tarjeta va PRIMERO y enseguida sus canciones de esa misma respuesta
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"
    r=$(for i in $(seq 0 7); do printf ',%s:8' "$(echo "13 + $i * 0.1" | bc)"; done)
    abre $e "$d" "$BASE,$(escribe 9.5 inventad)$r,$(escribe 17 inventad)" 24 ROCOLA_OS=1 ROCOLA_BUSCADOR2_VUELCA="$W/$e/vuelca.txt" ROCOLA_CAPTURA="$(cap 21 S-artistaspot-2a-vez)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    python3 - "$o/vuelca.txt" > "$o/orden.txt" <<'PY'
import sys
ls = [l.rstrip("\n").split("\t", 2) for l in open(sys.argv[1], encoding="utf-8")]
q = [l for l in ls if len(l) == 3 and l[0] == "inventad"]
if len(q) >= 2:
    it = q[-1][2].split(";;") if q[-1][2] else []
    print("ultima", len(it), it[0] if it else "-")
    print("suyas", sum(1 for x in it[1:6] if x.startswith("2:Los Inventados - ")))
else: print("ultima 0 -")
PY
    sed 's/^/   /' "$o/orden.txt"
    si "artistaspot: sale con 0" test "$(cat $o/salio)" = 0
    si "artistaspot: UNA sola pregunta a Spotify (la 2.a vez, de memoria: $(grep -c '/v1/search' $a))" test "$(grep -c '/v1/search' $a)" = 1
    # (la lista de la 2.a vez es la MISMA que la de la 1.a: lo aprendido entre las dos no reordena las tarjetas -la misma eleccion al volver de una pared, escena pared-; el artista
    # de Spotify va primero, B6, cuando ya se conocia antes de ensenar la lista por 1.a vez)
    si "artistaspot: la 2.a vez la lista es la de la 1.a (13 tarjetas, la misma de antes aunque ya se aprendio el artista)" bash -c "grep -qx 'ultima 13 .*' '$o/orden.txt'" ;;
  sugsinred)
    # R5 (2-12-2026): SUGERIR Y CORREGIR CON LA API DE SPOTIFY CAIDA. A los 9,5 s «inventad» (se borra a los 13 s) y a los 14 s, con la API arriba, «los imbentados» (con una falta): el panel de abajo dice «¿QUISISTE DECIR?» en ambar (se
    # corrige con lo que hay en el diccionario: el catalogo abierto y lo que Spotify contesto) y se le pregunta a Spotify «los inventados». A los 18,6 s se cae la API (nada escucha en su
    # puerto); lo que se teclea despues («zzzqx», que Spotify no tenia) no la encuentra: Spotify no contesta («sin red», recordado 15 s) y a los 27 s «los imbentadoz» (otra falta, otro
    # texto) ya NO se corrige con lo de Spotify (llevaria a nada): sin ambar en el panel
    # (6-12-2026, la 53, A5) lo aprendido de Spotify ya no se rehace con el buscador abierto (entra al cerrarlo): «inventad» se borra, el buscador se CIERRA a
    # los 14 s (ROJO+ARRIBA) y se vuelve a abrir a los 17,5 s; lo de despues va 4,2 s mas tarde que antes
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"
    r0=$(for i in $(seq 0 7); do printf ',%s:8' "$(echo "13 + $i * 0.1" | bc)"; done)
    r=$(for i in $(seq 0 13); do printf ',%s:8' "$(echo "23.7 + $i * 0.1" | bc)"; done)
    r2=$(for i in $(seq 0 4); do printf ',%s:8' "$(echo "29.7 + $i * 0.1" | bc)"; done)
    ( sleep 22.8; kill $APIPID 2>/dev/null ) &
    abre $e "$d" "$BASE,$(escribe 9.5 inventad)$r0,14:27+38,17.5:27+38,$(escribe2 18.2 'los imbentados')$r,$(escribe2 25.7 'zzzqx')$r2,$(escribe2 31.2 'los imbentadoz')" 40 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 22.4 S-sugsinred-con-api),$(cap 36.2 S-sugsinred-sin-api)"
    espera $e; o="$W/$e"; b="$d/rocola_os_bitacora.txt"
    amb() { python3 -W ignore -c "import sys;from PIL import Image;a=Image.open(sys.argv[1]).convert('RGB').crop((24,390,478,636));print(sum(1 for r,g,b in a.getdata() if r>200 and g>150 and b<150 and r-b>90))" "$1"; }
    if [ -n "$CAPTURAS" ]; then ca=$(amb "$CAPTURAS/S-sugsinred-con-api.png"); cs=$(amb "$CAPTURAS/S-sugsinred-sin-api.png"); else ca=$(amb "$W/S-sugsinred-con-api.png"); cs=$(amb "$W/S-sugsinred-sin-api.png"); fi
    si "sugsinred: sale con 0" test "$(cat $o/salio)" = 0
    si "sugsinred: con la API arriba el panel corrige «los imbentados» (ambar en el panel: $ca puntos)" bash -c "[ $ca -gt 120 ]"
    si "sugsinred: Spotify dijo «sin red» al teclear con la API caida (el renglon en la bitacora)" contiene "$b" "sin red"
    si "sugsinred: con la API caida («sin red») el panel ya no ofrece la correccion con lo de Spotify (ambar en el panel: $cs puntos)" bash -c "[ $cs -lt 20 ]" ;;
  repetidas)
    # SIN REPETIDAS EN EL BUSCADOR (27-11-2026): «cancion 2» (tus dos «Cancion 2» de XP; la API falsa: la de «Disco Uno» (el artista de tu cancion sin etiquetas), de 3,239 s como la tuya, y otra
    # de «Grupo Distinto»): la de Los Ejemplos es la MISMA grabacion de la tuya y no sale; la de otro artista si. Despues «cancion 3» (la de Spotify dice
    # «- Remastered 2012»: la misma) y «cancion 1» (la de Spotify es «(En Vivo)»: otra grabacion, sale)
    # (30-11-2026) los datos de prueba ya no son los de antes (los MP3 traen etiquetas, «Los Ejemplos», y duran 20 s, no 3,2 s; y no hay «Cancion 3»): la API
    # falsa copia el artista y la duracion del MP3 «02 Cancion 2» de los datos, y la escena le anade su «03 Cancion 3» (la misma grabacion, otro titulo)
    mp2=$(find "$DATOS0/musica" -name "02 Cancion 2.mp3" | sort | head -1); art2=$(basename "$(dirname "$mp2")");   # (revision 51) el artista como lo ve XP: la rocola lo toma de la carpeta del disco («Disco Uno»), no de la etiqueta del MP3 («Los Ejemplos») ms2=$(ffprobe -v error -show_entries format=duration -of default=nw=1:nk=1 "$mp2" | awk '{printf "%d", $1 * 1000}')
    apifalsa $e; control "nuevas?artista=${art2// /%20}&ms=${ms2:-3239}"; d=$(datos $e encendido)
    mp3=$(find "$d/musica" -name "02 Cancion 2.mp3" | sort | head -1); ffmpeg -v error -y -i "$mp3" -c copy -metadata title="Cancion 3" "$(dirname "$mp3")/03 Cancion 3.mp3"
    sed -i 's/moneda=67/moneda=90/' "$d/rocola_teclas.txt"   # (la moneda en la Z: la «c» de «cancion» era la moneda)
    abre $e "$d" "7:90,8:27+38,$(escribe2 9.5 'cancion 2'),15:8,15.1:8,15.2:8,15.3:8,15.4:8,15.5:8,15.6:8,15.7:8,15.8:8,$(escribe2 16.5 'cancion 3'),24:8,24.1:8,24.2:8,24.3:8,24.4:8,24.5:8,24.6:8,24.7:8,24.8:8,$(escribe2 25.5 'cancion 1')" 36 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 14 repetidas-cancion-2),$(cap 22 repetidas-cancion-3),$(cap 33 repetidas-cancion-1)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"
    grep 'ya estan en tu musica' "$b" | sort -u | sed 's/^/   /'
    si "repetidas: sale con 0" test "$(cat $o/salio)" = 0
    si "repetidas: «cancion 2»: la de Los Ejemplos no sale (la tuya si)" contiene "$b" "«Cancion 2» de ${art2:-Disco Uno}"
    si "repetidas: «cancion 2»: la de Grupo Distinto se queda (otro artista)" nocontiene "$b" "«Cancion 2» de Grupo Distinto"
    si "repetidas: «cancion 3»: la «- Remastered 2012» tampoco sale (la remasterizada es la misma grabacion)" contiene "$b" "«Cancion 3 - Remastered 2012» de ${art2:-Disco Uno}"
    si "repetidas: «cancion 1»: la «(En Vivo)» si sale (otra grabacion)" nocontiene "$b" "«Cancion 1 (En Vivo)»"
    si "repetidas: nada pedido" test "$(pedidos $o)" = 0 ;;
  ediciones)
    # SIN EDICIONES REPETIDAS Y EL DISCO DORADO FILTRADO (27-11-2026, 1-12-2026): «quinteto» da el artista «Quinteto Eco» (solo esta en Spotify: 7 discos, de ellos
    # Eco Total x3 -original, Remastered 2011 y Deluxe-, Eco Segundo x2 -Deluxe de 9 y 25th Anniversary de 5-, Eco En Vivo y Eco Total (Taylor's Version),
    # que son otros). Su pared: «Canciones de» y 4 discos (queda el original de Eco Total y, de Eco Segundo, el de mas canciones). Entrando a «Canciones
    # de Quinteto Eco» (21 s): la busqueda por artista trae 27 (24 suyas, dos versiones de otro grupo con su nombre en el titulo y un dueto donde
    # canta con otro): las 2 de otros se quitan y el dueto se queda
    apifalsa $e; control nuevas; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 quinteto),$(derechas 13.5 14),16:37,17:13,21:13" 28 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 19 ediciones-pared),$(cap 25 ediciones-canciones-de)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"; cuota "$a"
    grep 'edicion repetida\|no son de' "$b" | sed 's/^.*  //' | sort -u | sed 's/^/   /'
    si "ediciones: sale con 0" test "$(cat $o/salio)" = 0
    si "ediciones: la pared del artista: 5 casillas (Canciones de + 4 discos)" contiene "$b" "pared del buscador: pared_artista (5 casillas)"
    si "ediciones: Eco Total (Remastered 2011) y (Deluxe Edition) no salen: queda «Eco Total»" bash -c "grep -q 'edicion repetida: «Eco Total (Remastered 2011)» no sale (queda «Eco Total»)' '$b' && grep -q 'edicion repetida: «Eco Total (Deluxe Edition)» no sale (queda «Eco Total»)' '$b'"
    si "ediciones: de Eco Segundo queda la Deluxe (9 canciones) y no sale la 25th Anniversary (5)" contiene "$b" "edicion repetida: «Eco Segundo - 25th Anniversary Edition» no sale (queda «Eco Segundo (Deluxe Edition)»)"
    si "ediciones: Eco En Vivo y Eco Total (Taylor's Version) SI salen (otros discos)" bash -c "! grep -q 'edicion repetida: «Eco En Vivo' '$b' && ! grep -q \"edicion repetida: «Eco Total (Taylor's\" '$b'"
    si "ediciones: «Lo mejor de Quinteto Eco»: 10 canciones con 1 pagina (las 2 de otro grupo estan en la 3a: ni off=10 ni off=20 hacen falta)" bash -c "grep -q 'Lo mejor de Quinteto Eco»: 10 canciones (0 tuyas, en 1 paginas)' '$b' && ! grep -q 'q=artist:.*off=[12]0' '$a'"
    si "ediciones: nada pedido" test "$(pedidos $o)" = 0 ;;
  teclea)
    # ESPERAR MAS AL TECLEAR (27-11-2026; el buscador nuevo, 1-12-2026, B7): a Spotify se le pregunta a los 400 ms de la ULTIMA tecla (antes 220 + 650).
    # «inve», una pausa de 0,3 s y «ntad»: UNA sola busqueda, con todo lo escrito (antes con 0,5 s de pausa tampoco habia dos; ahora 0,5 s ya pasa de los 400 ms).
    # Despues se borra todo, «tem», una pausa de 0,6 s y «a»: dos busquedas (la de «tem» no espera mas de lo debido), y «tema» no se pregunta dos veces
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 inve),$(escribe 10.55 ntad),12:8,12.1:8,12.2:8,12.3:8,12.4:8,12.5:8,12.6:8,12.7:8,$(escribe 14 tem),$(escribe 15.1 a)" 20 ROCOLA_OS=1
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    echo "   busquedas: $(grep '/v1/search' "$a" | sed 's/.* q=//' | tr '\n' ' ')"
    si "teclea: sale con 0" test "$(cat $o/salio)" = 0
    si "teclea: «inve» + 0,3 s + «ntad»: UNA sola busqueda, con todo lo escrito (q=inventad)" bash -c "grep '/v1/search' '$a' | grep -c ' q=inve' | grep -qx 1 && grep '/v1/search' '$a' | grep -q ' q=inventad\$'"
    si "teclea: «tem» + 0,6 s + «a»: dos busquedas, la de «tem» y la de «tema»" bash -c "grep '/v1/search' '$a' | grep -q ' q=tem\$' && grep '/v1/search' '$a' | grep -q ' q=tema\$'"
    si "teclea: en total tres (inventad, tem y tema): $(grep -c '/v1/search' $a)" test "$(grep -c '/v1/search' $a)" = 3 ;;
  memoria)
    # LA MEMORIA EN DISCO (27-11-2026): tres arranques con el mismo disco aparte (ROCOLA_IA_DATOS) y una API falsa nueva cada vez: abrir «quinteto», su
    # pared y «Canciones de». (1) todo se pregunta y se guarda; (2) apagar y volver: la API NO ve ninguna peticion a /v1 (todo del disco); (3) con las
    # busquedas guardadas hace 8 dias (vencen a los 7; antes del buscador nuevo, 30 h y 12 h) se vuelven a preguntar, pero la pared (7 dias desde el 2-12-2026; antes 3) y sus paginas siguen del disco. Sin disco aparte
    # (las otras escenas): nada en la carpeta de datos
    d=$(datos $e encendido); G1="$W/grande-memoria"; mkdir -p "$G1"
    T="$BASE,$(escribe 9.5 quinteto),$(derechas 13.5 14),16:37,17:13,21:13"
    for r in 1 2 3 4; do
      n="$e$r"; apifalsa $n; control nuevas
      [ $r = 3 ] && find "$G1/rocola_spotify_cache" -name 'busqueda-*' -exec touch -d '8 days ago' {} +   # (1-12-2026, el buscador nuevo: lo guardado vale 7 dias, antes 12 h)
      if [ $r = 4 ]; then   # (revision 27-11-2026) un apagon tras el cambio de nombre deja archivos TRUNCADOS: a todos se les quita la ultima linea
        c4="$G1/rocola_spotify_cache"; cierre=$(for f in "$c4"/*.txt; do tail -n1 "$f" | cut -f1; done | sort | uniq -c | tr -s ' ' | tr '\n' ';')
        for f in "$c4"/*.txt; do sed -i '$d' "$f"; done
      fi
      abre $n "$d" "$T" 27 ROCOLA_OS=1 ROCOLA_IA_DATOS="$G1"
      espera $n
      echo "   arranque $r: $(grep -c ' /v1/' "$W/$n/api/peticiones.txt") peticiones a /v1 ($(grep -c '/v1/search' "$W/$n/api/peticiones.txt") busquedas); $(ls "$G1/rocola_spotify_cache" 2>/dev/null | wc -l) archivos en la memoria"
    done
    c="$G1/rocola_spotify_cache"
    si "memoria: los tres arranques salieron con 0" bash -c "[ \$(cat $W/${e}1/salio) = 0 ] && [ \$(cat $W/${e}2/salio) = 0 ] && [ \$(cat $W/${e}3/salio) = 0 ]"
    si "memoria: 1.er arranque: pregunto a Spotify ($(grep -c ' /v1/' $W/${e}1/api/peticiones.txt)) y guardo ($(ls $c | wc -l) archivos)" bash -c "[ \$(grep -c ' /v1/' '$W/${e}1/api/peticiones.txt') -ge 4 ] && [ \$(ls '$c' | wc -l) -ge 4 ]"
    si "memoria: 2.o arranque: NINGUNA peticion a /v1 (todo del disco)" test "$(grep -c ' /v1/' $W/${e}2/api/peticiones.txt)" = 0
    si "memoria: 2.o arranque: el estado dice los aciertos del disco" bash -c "grep -E '^cache_aciertos=[1-9]' '$W/${e}2/run/rocola-xp/spotify/catalogo'"
    si "memoria: 3.er arranque: solo la busqueda vencida se volvio a preguntar (ninguna pagina de pared)" bash -c "[ \$(grep -c '/v1/search' '$W/${e}3/api/peticiones.txt') -ge 1 ] && ! grep -q '/v1/artists/' '$W/${e}3/api/peticiones.txt'"
    si "memoria: todos los archivos guardados terminan con su linea de cierre «fin» (antes de truncarlos: $cierre)" bash -c "[ -n '$cierre' ] && [ \$(echo '$cierre' | tr ';' '\n' | grep -v '^\$' | grep -vc ' fin\$' ) = 0 ]"
    si "memoria: 4.o arranque con los archivos truncados: NINGUNO se acepta, todo se vuelve a preguntar ($(grep -c ' /v1/' $W/${e}4/api/peticiones.txt) peticiones) y se vuelve a guardar completo" bash -c "[ \$(grep -c ' /v1/' '$W/${e}4/api/peticiones.txt') -ge 4 ] && [ \$(cat $W/${e}4/salio) = 0 ] && [ -z \"\$(for f in '$c'/*.txt; do tail -n1 \"\$f\" | grep -v '^fin' ; done)\" ]"
    si "memoria: la memoria solo lleva datos publicos (sin el secreto, ni refresco, ni llaves)" bash -c "! grep -rlE 'secreto-de-prueba|refresco-|app-[0-9]+|cuenta-[0-9]+' '$c'"
    si "memoria: sin disco aparte, nada en la carpeta de datos" test ! -e "$d/rocola_spotify_cache" ;;
  doradotarde)
    # (15-12-2026, encargo DORADO: la pared de tu artista SIEMPRE unida cuando Spotify lo conoce; la foto de «El Komander»: solo sus discos, sin el dorado ni los de Spotify)
    # TU ARTISTA ELEGIDO ANTES DE QUE CONTESTE SPOTIFY: la API falsa tarda LENTO ms (4 s; con mas de 6 s la rocola da la peticion por perdida) en cada peticion; «otra» y, antes de
    # que llegue la busqueda (a los ~15 s), la tarjeta de tu «Otra Banda» (11 flechas a la derecha, una a la izquierda: la tarjeta de artista) y PONER (13,8 s): la pared se abre
    # AL MOMENTO con tus discos (solo tuyos: sin dorado, sin los de Spotify, sin el icono). Se pide el id de Spotify por su nombre (search type=artist, 1 peticion; llega a los ~20 s)
    # y la pared se CONVIERTE EN LA UNIDA en su sitio (el dorado primero, tu disco, el icono de Spotify, los discos de Spotify detras) sin sacar al cliente de donde esta: PONER
    # (17 s) entro a TU disco ANTES de que llegara; REGRESAR (27 s) vuelve a la unida (con la eleccion en TU disco: PONER a los 30,5 s entra a el y no al dorado)
    apifalsa $e; control lento?ms=${LENTO:-4000}; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 otra),$(derechas 11 11),13.3:37,13.8:13,17:13,27:27,30.5:13" 36 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 14.5 dorado-tarde-antes),$(cap 18.5 dorado-tarde-dentro),$(cap 28.5 dorado-tarde-despues),$(cap 33 dorado-tarde-disco)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"; cuota "$a"
    ca="${CAPTURAS:-$W}"
    si "doradotarde: sale con 0" test "$(cat $o/salio)" = 0
    si "doradotarde: la pared se abrio al momento con SOLO tus discos (1 casilla), antes de que contestara Spotify" bash -c "grep -q 'pared del buscador: tuyos (1 casillas)' '$b'"
    si "doradotarde: UNA peticion del id de Spotify del artista por su nombre (type=artist sola) y ninguna mas por el" bash -c "[ \$(grep -c '/v1/search app 200 q=Otra Banda\$' '$a') = 1 ]"
    si "doradotarde: al llegar el id la pared se convirtio en la unida (la bitacora lo dice, una vez, con el id art60 y de donde salio: de peticion)" bash -c "[ \$(grep -c 'pared de «Otra Banda»: Spotify si lo tiene (id art60, de peticion), ahora unida' '$b') = 1 ]"
    si "doradotarde: pidio las paginas de la unida DESPUES (los dos bloques de sus discos, y las canciones del dorado)" bash -c "grep -q 'GET /v1/artists/art60/albums app 200 t=album,single off=0\$' '$a'"
    dor0=$(colores "$ca/dorado-tarde-antes.png" 244 197 66 20 90 140 160); dor1=$(colores "$ca/dorado-tarde-despues.png" 244 197 66 20 90 140 160)
    v0=$(colores "$ca/dorado-tarde-antes.png" 29 185 84 0 0 1024 100); v1x=$(colores "$ca/dorado-tarde-despues.png" 29 185 84 0 0 1024 100)
    si "doradotarde: ANTES, solo tus discos: sin dorado ($dor0 puntos dorados) y sin el icono de Spotify ($v0 puntos verdes)" test "$dor0" -lt 300 -a "$v0" -lt 10
    si "doradotarde: DESPUES, la unida: el disco dorado primero ($dor1 puntos dorados) y el icono de Spotify ($v1x puntos verdes)" test "$dor1" -gt 100 -a "$v1x" -gt 60
    gd=$(colores "$ca/dorado-tarde-disco.png" 244 197 66 40 170 360 380)
    si "doradotarde: la eleccion no salto: tras REGRESAR, PONER entro a TU disco y no al dorado ($gd puntos dorados en el disco abierto)" test "$gd" -lt 300
    si "doradotarde: nada pedido ni cobrado" test "$(pedidos $o)" = 0 ;;
  doradosinbusca)
    # (15-12-2026, encargo DORADO) LA BUSQUEDA DE LO ESCRITO NO TRAE AL ARTISTA (/control/sinartistas: los 10 artistas que da /search no incluyen a «Otra Banda», como cuando se
    # escribe una cancion o un disco y se baja a la tarjeta del artista): antes, tu tarjeta abria una pared SOLO con tus discos para siempre. Ahora se pide su id por su nombre y
    # la pared es la unida (el dorado primero, los de Spotify y el icono), con el id de la peticion; el dorado trae sus canciones al entrar
    apifalsa $e; control sinartistas; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 otra),$(derechas 12.5 14),15.2:37,16.5:13,22:13" 30 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 20 dorado-sinbusca-pared),$(cap 24 dorado-sinbusca-disco)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"; cuota "$a"
    ca="${CAPTURAS:-$W}"
    si "doradosinbusca: sale con 0" test "$(cat $o/salio)" = 0
    si "doradosinbusca: la busqueda de lo escrito no trajo artistas (la unida no se apunto por ella)" bash -c "grep -q 'GET /v1/search app 200 q=otra' '$a'"
    si "doradosinbusca: UNA peticion del id del artista por su nombre" bash -c "[ \$(grep -c '/v1/search app 200 q=Otra Banda\$' '$a') = 1 ]"
    si "doradosinbusca: la pared es la unida (ya abierta o convertida al llegar el id, de la peticion)" bash -c "grep -qE 'pared del buscador: pared_artista|ahora unida' '$b' && grep -q 'id art60, de peticion' '$b'"
    dor=$(colores "$ca/dorado-sinbusca-pared.png" 244 197 66 20 90 140 160); ver=$(colores "$ca/dorado-sinbusca-pared.png" 29 185 84 0 0 1024 100)
    si "doradosinbusca: el disco dorado primero ($dor puntos dorados) y el icono de Spotify ($ver puntos verdes)" test "$dor" -gt 400 -a "$ver" -gt 60
    si "doradosinbusca: los discos de Spotify de la unida (off=0 y off=10) y las canciones del dorado al entrar (1 pagina de 10)" bash -c "grep -q 'art60/albums app 200 t=album,single off=0\$' '$a' && [ \$(grep -c 'q=artist:' '$a') = 1 ]"
    si "doradosinbusca: nada pedido" test "$(pedidos $o)" = 0 ;;
  doradomemoria)
    # (15-12-2026, encargo DORADO) LA MEMORIA DEL ID DEL ARTISTA (7 dias, en el disco aparte) Y LA 2.a VEZ SIN PEDIR NADA: dos arranques con el mismo disco aparte y la busqueda
    # sin artistas. (1) todo se pregunta y se guarda; (2) apagar y volver con Spotify FRENANDO (el archivo del plazo del 429): la unida sale igual, el id, la busqueda, las paginas
    # y el dorado de la memoria, y la API falsa NO ve ni una peticion a /v1
    d=$(datos $e encendido); G1="$W/grande-doradomemoria"; mkdir -p "$G1"
    T="$BASE,$(escribe 9.5 otra),$(derechas 12.5 14),15.2:37,16.5:13,22:13"
    for r in 1 2; do
      n="$e$r"; apifalsa $n; control sinartistas
      if [ $r = 2 ]; then mkdir -p "$W/$n/run/rocola-xp/spotify"; echo "$(( $(date +%s) * 1000 + 600000 )) cuota" > "$W/$n/run/rocola-xp/spotify/catalogo.frena"; fi
      abre $n "$d" "$T" 30 ROCOLA_OS=1 ROCOLA_IA_DATOS="$G1" ROCOLA_CAPTURA="$(cap 20 dorado-memoria-$r)"
      espera $n
      echo "   arranque $r: $(grep -c ' /v1/' "$W/$n/api/peticiones.txt") peticiones a /v1; $(ls "$G1/rocola_spotify_cache" 2>/dev/null | wc -l) archivos en la memoria"
      cp "$d/rocola_os_bitacora.txt" "$W/$n/bitacora.txt"
    done
    ca="${CAPTURAS:-$W}"
    si "doradomemoria: los dos arranques salieron con 0" bash -c "[ \$(cat $W/${e}1/salio) = 0 ] && [ \$(cat $W/${e}2/salio) = 0 ]"
    nid=$(grep -c '/v1/search app 200 q=Otra Banda$' $W/${e}1/api/peticiones.txt)
    si "doradomemoria: 1.er arranque: el id se pidio ($nid) y se guardo (archivo artistaid-*)" bash -c "[ \$(grep -c '/v1/search app 200 q=Otra Banda\$' '$W/${e}1/api/peticiones.txt') = 1 ] && ls '$G1/rocola_spotify_cache' | grep -q '^artistaid-'"
    si "doradomemoria: la memoria del id lleva solo el nombre normalizado y el id (ni llaves ni nada de la cuenta)" bash -c "! grep -rlE 'secreto-de-prueba|refresco-|app-[0-9]+|cuenta-[0-9]+' '$G1/rocola_spotify_cache' && grep -q 'art60' '$G1'/rocola_spotify_cache/artistaid-*"
    si "doradomemoria: 2.o arranque con Spotify frenando: NINGUNA peticion a /v1 (todo de la memoria)" test "$(grep -c ' /v1/' $W/${e}2/api/peticiones.txt)" = 0
    si "doradomemoria: 2.o arranque: la bitacora dice que Spotify frena y que el id salio de la memoria" bash -c "grep -q 'Spotify sigue frenando' '$W/${e}2/bitacora.txt' && grep -qE 'id art60, de memoria' '$W/${e}2/bitacora.txt'"
    dor=$(colores "$ca/dorado-memoria-2.png" 244 197 66 20 90 140 160); ver=$(colores "$ca/dorado-memoria-2.png" 29 185 84 0 0 1024 100)
    si "doradomemoria: 2.o arranque: la unida con el dorado primero ($dor puntos dorados) y el icono ($ver puntos verdes)" test "$dor" -gt 400 -a "$ver" -gt 60 ;;
  doradono)
    # (15-12-2026, encargo DORADO) UN ARTISTA QUE SPOTIFY NO TIENE («Los Ejemplos», tuyo): solo tus discos, sin aviso y sin icono; UNA peticion del id (la respuesta «no lo tiene»
    # se recuerda 1 dia: abrirla otra vez no pide nada) y, tras apagar y volver, NINGUNA (memoria en disco aparte)
    d=$(datos $e encendido); G1="$W/grande-doradono"; mkdir -p "$G1"
    T="$BASE,$(escribe 9.5 ejemplos),$(derechas 12.5 10),16:13,19:27,21:13"
    for r in 1 2; do
      n="$e$r"; apifalsa $n
      abre $n "$d" "$T" 28 ROCOLA_OS=1 ROCOLA_IA_DATOS="$G1" ROCOLA_CAPTURA="$(cap 18 dorado-no-$r)"
      espera $n
      echo "   arranque $r: $(grep -c '/v1/search app 200 q=Los Ejemplos$' "$W/$n/api/peticiones.txt") peticiones del id; $(grep -c ' /v1/' "$W/$n/api/peticiones.txt") a /v1"
      cp "$d/rocola_os_bitacora.txt" "$W/$n/bitacora.txt"
    done
    ca="${CAPTURAS:-$W}"
    si "doradono: los dos arranques salieron con 0" bash -c "[ \$(cat $W/${e}1/salio) = 0 ] && [ \$(cat $W/${e}2/salio) = 0 ]"
    si "doradono: 1.er arranque: UNA peticion del id aunque la pared se abrio dos veces (se recuerda: 1 dia)" test "$(grep -c '/v1/search app 200 q=Los Ejemplos$' $W/${e}1/api/peticiones.txt)" = 1
    si "doradono: nada de artistas ni de discos ni de canciones de Spotify (solo busquedas)" bash -c "! grep -q '/v1/artists/\|/v1/albums/\|q=artist:' '$W/${e}1/api/peticiones.txt'"
    si "doradono: la bitacora dice que Spotify no lo tiene y la pared sigue con 1 casilla (solo tus discos)" bash -c "grep -q 'pared de «Los Ejemplos»: Spotify no lo tiene (peticion)' '$W/${e}1/bitacora.txt' && grep -q 'pared del buscador: tuyos (1 casillas)' '$W/${e}1/bitacora.txt'"
    si "doradono: 2.o arranque: NINGUNA peticion del id (de la memoria del disco: «no lo tiene», 1 dia)" test "$(grep -c '/v1/search app 200 q=Los Ejemplos$' $W/${e}2/api/peticiones.txt)" = 0
    si "doradono: 2.o arranque: la bitacora dice que lo supo de la memoria" bash -c "grep -q 'pared de «Los Ejemplos»: Spotify no lo tiene (memoria)' '$W/${e}2/bitacora.txt'"
    ver=$(colores "$ca/dorado-no-2.png" 29 185 84 0 0 1024 100)
    si "doradono: sin el icono de Spotify ($ver puntos verdes)" test "$ver" -lt 10 ;;
  doradofiltro)
    # (15-12-2026, encargo DORADO) EL DORADO DE 10 CON UN FILTRO QUE QUITA: «Mixto Doble» (solo en Spotify, /control/mezcla): su busqueda por artista trae en las 10 primeras 7
    # canciones suyas y 3 de «Voces Ajenas» que dicen su nombre en el titulo (se quitan): con 7 no basta, pide la 2.a pagina (off=10) y llega a 10; ni una peticion mas
    apifalsa $e; control mezcla; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 mixto),$(derechas 13.5 14),16:37,17:13,21:13,23:13,26:38,26.6:13" 32 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 19 dorado-filtro-pared),$(cap 24.5 dorado-filtro-disco)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"; cuota "$a"
    grep 'Lo mejor de Eco' "$b" | sed 's/^.*  //' | sed 's/^/   /'
    si "doradofiltro: sale con 0" test "$(cat $o/salio)" = 0
    si "doradofiltro: el dorado llega a 10 canciones con 2 paginas (la 1.a: 7 suyas y 3 ajenas)" contiene "$b" "Lo mejor de Mixto Doble»: 10 canciones (0 tuyas, en 2 paginas)"
    si "doradofiltro: DOS peticiones de canciones (off=0 y off=10), una vez cada una, y ninguna mas" bash -c "[ \$(grep -c 'q=artist:' '$a') = 2 ] && grep -q 'artist:\"Mixto Doble\" t=track off=0\$' '$a' && grep -q 'artist:\"Mixto Doble\" t=track off=10\$' '$a'"
    si "doradofiltro: las 3 ajenas se quitaron (la bitacora dice 3 que no son de Mixto Doble)" bash -c "grep -q 'de la pagina 1 se quitan 3 que no son de Mixto Doble' '$b'"
    p1=$(pedido $o 1); p2=$(pedido $o 2)
    si "doradofiltro: la 1.a pedida es la 1.a suya y la 2.a la 10.a, sin ninguna ajena (can94001 y can94010)" test "$p1" = "$(printf 'pedida\tspotify:track:can94001')" -a "$p2" = "$(printf 'pedida\tspotify:track:can94010')" ;;
  doradodiscos)
    # (la 59, ERRORES-59 punto 6; el bar el 18-12-2026: «Lo mejor de Creed» trajo 5 de «Creedence», las quito todas y la ficha dijo «No hay canciones de este artista», 7 dias).
    # «Sendero» (solo en Spotify, /control/sendero): su busqueda «artist:"Sendero"» trae 5 canciones de «Banda Imitadora» («total» 5); las suyas solo estan en sus discos
    # («Grandes Exitos», 6, y «Otro Disco», 4). El dorado se completa abriendo SUS DISCOS (la recopilacion primero), con 2 peticiones de mas: 10 canciones; la ficha nunca
    # dice «No hay canciones»; PONER (29 s) pide la 1.a, que es suya. Con el programa de antes: 0 canciones y «No hay canciones»
    apifalsa $e; control sendero; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 10.5 sendero),$(derechas 15 14),18:37,19:13,24:13,29:13" 35 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 27 dorado-discos-disco)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"; cuota "$a"
    grep -E 'Lo mejor de Sendero|spotify_ficha' "$b" | sed 's/^.*  //' | sed 's/^/   /' | head -12
    si "doradodiscos: sale con 0" test "$(cat $o/salio)" = 0
    si "doradodiscos: la busqueda por artista no trajo ninguna suya (fin: ninguna suya) y se completo desde sus discos: 10 canciones" bash -c "grep -q 'Lo mejor de Sendero»: 10 canciones.*fin: ninguna suya\].*de sus discos +10 (2 discos, 2 pedidos)' '$b'"
    si "doradodiscos: UNA busqueda por artista y 2 discos suyos abiertos (la recopilacion primero): 2 peticiones de mas" bash -c "[ \$(grep -c 'q=artist:' '$a') = 1 ] && [ \$(grep -c 'GET /v1/albums/dis968' '$a') = 2 ] && grep 'GET /v1/albums/dis968' '$a' | head -1 | grep -q dis9681"
    si "doradodiscos: la ficha y el renglon nunca dicen «No hay canciones»" bash -c "! grep -q 'No hay canciones de este artista\|Sin canciones en Spotify' '$b'"
    p1=$(pedido $o 1)
    si "doradodiscos: PONER pidio la 1.a, suya (Himno Firme 1: can96811)" test "$p1" = "$(printf 'pedida\tspotify:track:can96811')"
    si "doradodiscos: ni el secreto ni las llaves en los datos ni en /run" sinsecretos "$d" "$o/run" ;;
  doradored)
    # (d60, punto 5 de let) «Sendero» otra vez, pero sus discos llegan CORTADOS (200 con el JSON a medias, corta.py) hasta el s 26: la ficha dice «Spotify no disponible
    # ahora» (s 24) y nunca «No hay canciones de este artista»; se regresa al buscador y, con la red bien (s 46, ya sin el freno de 15 s), se vuelve a su pared y se entra: las 10. Con el programa de antes: se
    # daba por acabado y ya no salia ninguna en toda la sesion
    apifalsa $e; control sendero; d=$(datos $e encendido); touch "$W/$e/corta"; python3 "$G/corta.py" $((P + 20)) $P '^/v1/albums/dis968' "$W/$e/corta" > "$W/$e/corta.txt" 2>&1 & CORTA=$!
    ( sleep 26; rm -f "$W/$e/corta" ) &
    abre $e "$d" "$BASE,$(escribe 10.5 sendero),$(derechas 15 14),18:37,19:13,30:27,46:13,50:13" 60 ROCOLA_OS=1 ROCOLA_SPOTIFY_API="http://127.0.0.1:$((P + 20))/v1" ROCOLA_CAPTURA="$(cap 24 dorado-red-cortada),$(cap 56 dorado-red-vuelve)"
    espera $e; kill $CORTA 2>/dev/null; o="$W/$e"; b="$d/rocola_os_bitacora.txt"
    grep -E 'Lo mejor de Sendero|spotify_ficha' "$b" | sed 's/^.*  //' | sed 's/^/   /' | head -12; sed 's/^/   /' "$o/corta.txt" | head -6
    si "doradored: sale con 0" test "$(cat $o/salio)" = 0
    si "doradored: algun disco suyo llego cortado" grep -q CORTADA "$o/corta.txt"
    si "doradored: la ficha y el renglon nunca dicen «No hay canciones»" bash -c "! grep -q 'No hay canciones de este artista\|Sin canciones en Spotify' '$b'"
    si "doradored: con la red bien, al volver a entrar se completa desde sus discos: 10 canciones" bash -c "grep -q 'Lo mejor de Sendero»: 10 canciones.*de sus discos +10' '$b'" ;;
  doradocinco)
    # (la 59, ERRORES-59 punto 6; el bar desde el 17-12-2026: las 11 busquedas por artista dijeron «[Total 5, Crudos 5, fin: total]»). «Lluvia Breve» (solo en Spotify,
    # /control/lluvia): su busqueda da 5 con «total» 5 y su disco «Lluvia y Mas» tiene 8. El dorado prueba UNA vez la pagina desde la 5.a (la sonda: llega vacia, el 5 era
    # verdad) y completa con su disco: 8 canciones, 2 peticiones de mas en total (la sonda y el disco; si la ficha de la pared ya abrio el disco, de la memoria
    # de la sesion: no cuenta). Con el programa de antes: 5 canciones
    apifalsa $e; control lluvia; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 10.5 lluvia),$(derechas 15 14),18:37,19:13,24:13" 32 ROCOLA_OS=1
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"; cuota "$a"
    grep -E 'Lo mejor de Lluvia' "$b" | sed 's/^.*  //' | sed 's/^/   /' | head -8
    si "doradocinco: sale con 0" test "$(cat $o/salio)" = 0
    si "doradocinco: 8 canciones: 5 de la busqueda, la sonda vacia y 3 de su disco" bash -c "grep -q 'Lo mejor de Lluvia Breve»: 8 canciones (0 tuyas, en 2 paginas) \[Total 5, Crudos 5+0, fin: vacia\]; de sus discos +3 (1 discos, [01] pedidos)' '$b'"
    si "doradocinco: las peticiones: off=0, la sonda off=5 y su disco (2 de mas, ninguna otra)" bash -c "[ \$(grep -c 'q=artist:' '$a') = 2 ] && grep -q 'artist:\"Lluvia Breve\" t=track off=0\$' '$a' && grep -q 'artist:\"Lluvia Breve\" t=track off=5\$' '$a' && [ \$(grep -c 'GET /v1/albums/' '$a') = 1 ] && grep -q 'GET /v1/albums/dis9700' '$a'" ;;
  hoja)
    # LA SECCION «SPOTIFY» DE CTRL+F3 (27-11-2026 como la hoja «Spotify» de Ctrl+F4; 1-12-2026 sobre la ventana unica, RocolaOs.UnicaSpotify.cs): Ctrl+F3 abierta directo en
    # su hoja interior «det» (ROCOLA_VENTANA_UNICA_VA=spotify/det: el vigilante sembrado -corriendo, caduca en 82 dias-, la API, las ultimas de la bitacora y la cache; antes,
    # Tab x3 + Intro); Esc vuelve a la pagina de Spotify; ahi el mando «Paginas por letra» (tocado por su NOMBRE, ROCOLA_PULSA «toca:»; Inicio -36- lo pone en 10 y diecinueve
    # flechas a la derecha -39, de 10 en 10-, en 200; antes, dos flechas a la derecha desde 100) y Escape: guardado pared_paginas=200
    apifalsa $e; d=$(datos $e encendido); mkdir -p "$W/$e/run/rocola-soloist"
    printf 'fase=corriendo\nversion=1.3.10.86 build 20261119\ncaduca=2027-02-17\ndias=82\npid=1234\nreinicios=0\n' > "$W/$e/run/rocola-soloist/estado"
    printf '2026-11-27 21:02:11  acabo spotify:track:can0001 (Tema de Mentira): termino, sono 187.4 s [huecos]\n2026-11-27 21:08:40  DEVUELTA spotify:track:can0002 (Otra Tonada 2): Soloist no la empezo, sono 0.0 s [huecos]: se devuelve el credito\n2026-11-27 21:15:02  acabo spotify:track:can0003 (Cancion Inventada 3): termino, sono 201.0 s [huecos]\n' > "$d/rocola_spotify.txt"
    fl=""; for k in $(seq 0 18); do fl="$fl,$(python3 -c "print('%.2f' % (10.8 + $k * 0.1))"):39"; done
    abre $e "$d" "6:17+114,9:27,10:toca:Unica:Páginas por letra,10.4:36$fl,13.5:27" 16 ROCOLA_OS=1 ROCOLA_VENTANA_UNICA_VA=spotify/det ROCOLA_IA_DATOS="$W/grande-hoja" ROCOLA_CAPTURA="$(cap 8.3 hoja-spotify),$(cap 12.9 hoja-spotify-ajustada)"
    espera $e; o="$W/$e"; b="$d/rocola_os_bitacora.txt"
    grep -F 'no hay una pieza' "$o/salida.txt" | sed 's/^/   AVISO: /'; grep pared_paginas "$d/rocola_os.txt" | sed 's/^/   rocola_os.txt: /'
    si "hoja: sale con 0" test "$(cat $o/salio)" = 0
    si "hoja: Ctrl+F3 (la ventana unica) abierta, ningun mando sin pieza (ROCOLA_PULSA toca) y sin fallos de Rocola OS en rocola_error.txt" bash -c "grep -q 'Ctrl+F3 (la ventana unica) abierta' '$b' && ! grep -qF 'no hay una pieza' '$o/salida.txt' && ! grep -q 'Rocola OS' '$d/rocola_error.txt' 2>/dev/null"
    si "hoja: la captura mide 1024x768" bash -c "python3 -c \"from PIL import Image;import sys;sys.exit(0 if Image.open('${CAPTURAS:-$W}/hoja-spotify.png').size==(1024,768) else 1)\""
    si "hoja: el mando guardo pared_paginas=200" bash -c "grep -qx 'pared_paginas=200' '$d/rocola_os.txt'"
    si "hoja: ni una llave en lo que se escribio" sinsecretos "$d" "$o/run" ;;
  dorado)
    # EL DISCO DORADO «LO MEJOR DE ARTISTA» CON UNA CANCION TUYA (1-12-2026; RocolaOs.DiscoDorado.cs; g670-g673; sustituye a «LAS MEJORES CANCIONES DE...»).
    # Datos: tu «Otra Banda» (Primer Disco, mas una cancion tuya de 150 s, «04 Cancion Lejana 2», que se llama como la 2a de Spotify). Spotify (la API
    # falsa) tiene de Otra Banda 9 canciones («Cancion Lejana 1» a «3» en tres discos): 3 distintas. El buscador (8 s), «otra» y su tarjeta (la pared
    # unida, 16,5 s): la PRIMERA casilla es el disco dorado (antes de tu disco). PONER (20 s) lo abre; PONER (24 s) pide la 1a (Spotify: 1 credito, 1
    # pedida); ABAJO y PONER (28 s) pide la 2a (la tuya: suena de tu MP3, no es una pedida de Spotify); REGRESAR (31 s) vuelve a la pared
    apifalsa $e; d=$(datos $e encendido)
    mkdir -p "$d/musica/Otra Banda/Primer Disco"; ffmpeg -loglevel error -y -f lavfi -i "sine=frequency=440:duration=150" -ac 2 -ar 44100 -b:a 48k "$d/musica/Otra Banda/Primer Disco/04 Cancion Lejana 2.mp3"
    abre $e "$d" "$BASE,$(escribe 9.5 otra),$(derechas 12.5 14),15.2:37,16.5:13,20:13,24:13,27.4:40,28:13,31:27" 36 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 18.5 dorado-pared),$(cap 22.5 dorado-disco),$(cap 26 dorado-pedida-spotify),$(cap 30 dorado-pedida-tuya),$(cap 33 dorado-de-vuelta)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; cuota "$a"
    ca="${CAPTURAS:-$W}"; b="$d/rocola_os_bitacora.txt"
    si "dorado: sale con 0" test "$(cat $o/salio)" = 0
    si "dorado: la portada se horneo UNA vez" test "$(cuenta $b 'la portada dorada horneada')" = 1
    si "dorado: la pared unida se abre con el dorado y tu disco (2 casillas; los de Spotify llegan detras), ya o al llegar el id de Spotify de tu artista (15-12-2026)" bash -c "grep -qE 'pared del buscador: pared_artista \(2 casillas\)|ahora unida' '$b'"
    dor=$(colores "$ca/dorado-pared.png" 244 197 66 20 90 140 160)
    si "dorado: la 1a casilla de la pared se ve dorada ($dor puntos dorados en su sitio)" test "$dor" -gt 400
    gdor=$(tono "$ca/dorado-disco.png" 'r>150 and g>110 and b<130 and r-b>70' 40 170 360 380)   # (la 59: el dorado de noche, con la luz del cielo)
    si "dorado: el disco abierto lleva la portada dorada ($gdor puntos dorados)" test "$gdor" -gt 1500
    si "dorado: UNA pagina de canciones del artista (artist:\"Otra Banda\" off=0: son 9, no hay 2a)" bash -c "[ \$(grep -c 'q=artist:' '$a') = 1 ] && grep -q 'q=artist:\"Otra Banda\" t=track off=0\$' '$a'"
    si "dorado: el disco con 3 canciones (3 distintas), 1 tuya, en el orden de Spotify" contiene "$b" "Lo mejor de Otra Banda»: 3 canciones (1 tuyas, en 1 paginas)"
    np=$(pedidos $o); p1=$(pedido $o 1)
    si "dorado: la de Spotify se pidio (1 sola pedida: $np) y la tuya sono de su MP3 (no es una pedida de Spotify)" test "$np" = 1 -a "$p1" = "$(printf 'pedida\tspotify:track:can6491')"
    si "dorado: las dos cobraron 1 credito cada una (la de Spotify: quedan 3 de 4)" bash -c "cobradas $o | sed -n 1p | grep -qF 'quedan 3 creditos'"
    pun=$(tono "$ca/dorado-pedida-tuya.png" 'g-r>12 and g-b>12' 446 245 548 44)   # (la 59: el verde de la fila elegida, sobre el vidrio y el cielo que toque; sin pedir da 0)
    si "dorado: la tuya quedo EN COLA en su sitio de la lista (la fila verde de la lista: $pun puntos) y suena ya la de Spotify (cobro 2: quedan 2)" test "$pun" -gt 600
    si "dorado: ni el secreto ni las llaves en los datos ni en /run" sinsecretos "$d" "$o/run" ;;
  aura)
    # EL AURA DORADA (1-12-2026): la pared unida de «otra» con el disco dorado en la casilla 1: elegida (4 capturas a un cuarto del latido de 2,8 s: alto y
    # bajo) y, tras mover la eleccion a la casilla de al lado (derecha, 21 s), SIN elegir (otras 4). El aura se pinta DETRAS de la casilla (la portada nitida)
    # y fuera de ella: se mide en la franja de la izquierda de la casilla (x 2 a 20 de 1024x768), contra la misma pared con disco_dorado=0
    apifalsa $e; d=$(datos $e encendido)
    mkdir -p "$d/musica/Otra Banda/Primer Disco"; ffmpeg -loglevel error -y -f lavfi -i "sine=frequency=440:duration=150" -ac 2 -ar 44100 -b:a 48k "$d/musica/Otra Banda/Primer Disco/04 Cancion Lejana 2.mp3"
    abre $e "$d" "$BASE,$(escribe 9.5 otra),$(derechas 12.5 14),15.2:37,16.5:13,21:39" 28 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 18.5 aura-elegida-1),$(cap 19.2 aura-elegida-2),$(cap 19.9 aura-elegida-3),$(cap 20.6 aura-elegida-4),$(cap 22.5 aura-sin-elegir-1),$(cap 23.2 aura-sin-elegir-2),$(cap 23.9 aura-sin-elegir-3),$(cap 24.6 aura-sin-elegir-4)"
    espera $e; o="$W/$e"; ca="${CAPTURAS:-$W}"
    si "aura: sale con 0" test "$(cat $o/salio)" = 0
    for k in elegida-1 elegida-2 elegida-3 elegida-4 sin-elegir-1 sin-elegir-2 sin-elegir-3 sin-elegir-4; do
      au=$(distintos "$ca/aura-$k.png" "$ca/sindorado-pared.png" 2 100 20 140 40)
      si "aura: $k: se ve luz dorada fuera de la casilla ($au puntos distintos en la franja de la izquierda)" test "$au" -gt 150
    done
    for k in 1 2 3 4; do
      nit=$(colores "$ca/aura-sin-elegir-$k.png" 42 30 5 52 114 36 40)
      si "aura: sin-elegir-$k: la portada sigue nitida (su fondo casi negro no se tine de luz: $nit de 1440 puntos en su sitio, 745 sin aura)" test "$nit" -gt 600
    done
    halo=$(distintos "$ca/aura-sin-elegir-1.png" "$ca/aura-sin-elegir-3.png" 2 100 20 140 6)
    si "aura: el aura de fuera late ($halo puntos distintos entre dos momentos)" test "$halo" -gt 30 ;;
  largo)
    # UN ARTISTA DE NOMBRE LARGO («Los Tigres del Norte de Prueba», solo en Spotify, con /control/nuevas): en la ficha de la casilla dorada el titulo
    # es «Lo mejor» (entero) y el nombre del artista va debajo; en la casilla, el rotulo en una sola linea en dorado y el disco abierto con su titulo
    apifalsa $e; control nuevas; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 tigres),$(derechas 13.5 14),16:37,17:13,22:13" 28 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 20 largo-pared),$(cap 25 largo-disco)"
    espera $e; o="$W/$e"; ca="${CAPTURAS:-$W}"; b="$d/rocola_os_bitacora.txt"
    si "largo: sale con 0" test "$(cat $o/salio)" = 0
    si "largo: el disco dorado del artista largo (4 canciones, la pagina 1)" contiene "$b" "Lo mejor de Los Tigres del Norte de Prueba»: 4 canciones"
    cl=$(colores "$ca/largo-pared.png" 255 241 184 280 125 200 30)
    si "largo: la ficha lleva «Lo mejor» entero en dorado claro ($cl puntos claros en su renglon)" test "$cl" -gt 150 ;;
  cortas)
    # (la 53, A3) UNA PAGINA CORTA NO ES EL FIN DE LA LISTA: «Reyes Breves» (solo en Spotify, 40 canciones; /control/corta?n=5: la 1.a pagina de sus canciones trae 5 de las 10 pedidas y
    # el «total» dice 40, como Spotify con «market»). El disco dorado llega a las 10 (15-12-2026; antes 20; con la regla de antes se quedaba con 5: «Banda San Miguel» en el bar) y el renglon de la bitacora dice
    # el Total, los Crudos de cada pagina y por que acabo. Mide cuanto tarda el dorado entero con la red lenta (/control/lento?ms=400)
    apifalsa $e; control corta?n=5; control lento?ms=${LENTO:-400}; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 10.5 reyes),$(derechas 15 14),18:37,19:13,24:13" 40 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 22 cortas-pared),$(cap 30 cortas-disco)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"
    si "cortas: sale con 0" test "$(cat $o/salio)" = 0
    si "cortas: el disco dorado llega a las 10 canciones (la 1.a pagina trajo 5)" contiene "$b" "Lo mejor de Reyes Breves»: 10 canciones"
    si "cortas: el renglon dice el Total (40), los Crudos de cada pagina (5+10) y el fin (diez)" contiene "$b" "Total 40, Crudos 5+10, fin: diez]"
    si "cortas: 2 paginas de canciones del artista (off=0 y 10; una 3.a solo si el adelanto sale en carrera con la pantalla)" bash -c "[ \$(grep -c 'q=artist:' '$a') -ge 2 ] && [ \$(grep -c 'q=artist:' '$a') -le 3 ] && grep -q 'off=0\$' '$a' && grep -q 'off=10\$' '$a'"
    ini=$(grep -m1 "Lo mejor de Reyes Breves" "$b" | cut -c1-8); echo "   dorado entero: $(grep -c 'q=artist:' "$a") peticiones, ultima a las ${ini:-?} (red a ${LENTO:-400} ms por peticion)" ;;
  sincanciones)
    # (la 55, E1) EL DISCO DORADO QUE ACABA SIN NINGUNA CANCION YA NO DICE «CARGANDO» PARA SIEMPRE: «Voz Ajena» (solo en Spotify, /control/ajenas): lo que Spotify da con artist:"Voz Ajena" son
    # canciones de OTRO artista (todas se quitan). La peticion termina (Acabado) sin dejar nada: la ficha de la pared, la cabecera y el renglon del disco abierto dicen «No hay canciones de este
    # artista en Spotify» (en la cabecera «NO HAY CANCIONES EN SPOTIFY»); mientras pedia, «Cargando canciones…»; PONER sobre el renglon (27 s) no cobra ni pide
    apifalsa $e; control ajenas; control lento?ms=300; d=$(datos $e encendido)
    PANTALLA=${PANTALLA:-fuera:1280x1024} abre $e "$d" "$BASE,$(escribe 10.5 voz),$(derechas 15 14),18:37,19:13,24:13,27:13" 34 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 22.5 sincanciones-pared),$(cap 30 sincanciones-disco)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"
    grep -E 'spotify_ficha|spotify_catalogo' "$b" | sed 's/^/   /' | head -20
    si "sincanciones: sale con 0" test "$(cat $o/salio)" = 0
    si "sincanciones: la peticion acabo sin ninguna cancion (0 canciones)" contiene "$b" "Lo mejor de Voz Ajena»: 0 canciones"
    si "sincanciones: mientras pedia, la ficha dijo «Cargando canciones…»" bash -c "grep 'spotify_ficha' '$b' | grep -q 'dice Cargando canciones'"
    si "sincanciones: al acabar, la ficha dice «No hay canciones de este artista en Spotify»" bash -c "grep 'spotify_ficha' '$b' | grep -q 'dice No hay canciones de este artista en Spotify'"
    si "sincanciones: abierto, el renglon dice «Sin canciones en Spotify» (mas corto: cabe en la fila)" bash -c "grep 'spotify_ficha' '$b' | grep -q 'abierto, el renglon dice Sin canciones en Spotify'"
    si "sincanciones: lo ultimo que dijo la ficha NO es «Cargando»" bash -c "! grep 'spotify_ficha' '$b' | tail -1 | grep -q 'Cargando'"
    si "sincanciones: PONER sobre el renglon no cobro ni pidio nada (0 pedidas, 0 play)" test "$(pedidos $o)" = 0 -a -z "$(plays $o)"
    si "sincanciones: ni el secreto ni las llaves en los datos ni en /run" sinsecretos "$d" "$o/run" ;;
  sindorado)
    # CON disco_dorado=0: la primera casilla es el mismo disco con las mismas canciones, pero como uno cualquiera: sin la portada dorada, sin
    # halo ni rotulo dorado («OTRA BANDA - LO MEJOR» con la foto del artista)
    apifalsa $e; d=$(datos $e encendido); printf 'disco_dorado=0\n' >> "$d/rocola_os.txt"
    mkdir -p "$d/musica/Otra Banda/Primer Disco"; ffmpeg -loglevel error -y -f lavfi -i "sine=frequency=440:duration=150" -ac 2 -ar 44100 -b:a 48k "$d/musica/Otra Banda/Primer Disco/04 Cancion Lejana 2.mp3"
    abre $e "$d" "$BASE,$(escribe 9.5 otra),$(derechas 12.5 14),15.2:37,16.5:13,20:13,24:13" 28 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 18.5 sindorado-pared),$(cap 22.5 sindorado-disco)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    ca="${CAPTURAS:-$W}"; b="$d/rocola_os_bitacora.txt"
    si "sindorado: sale con 0" test "$(cat $o/salio)" = 0
    si "sindorado: la portada dorada no se horneo" nocontiene "$b" "portada dorada"
    dor=$(colores "$ca/sindorado-pared.png" 244 197 66 20 90 140 160); gdor=$(colores "$ca/sindorado-disco.png" 244 197 66 40 170 360 380)
    si "sindorado: ni la casilla ni el disco abierto llevan oro ($dor y $gdor puntos dorados)" test "$dor" -lt 300 -a "$gdor" -lt 300
    si "sindorado: el mismo disco con las mismas canciones (3, 1 tuya) y la misma pared (2 casillas al abrir)" bash -c "grep -q 'Otra Banda»: 3 canciones (1 tuyas, en 1 paginas)' '$b' && grep -q 'pared_artista (2 casillas)' '$b'"
    si "sindorado: las mismas peticiones (UNA de canciones)" test "$(grep -c 'q=artist:' $a)" = 1 ;;
  sinmejores)
    # SIN EL MODO (sin ROCOLA_OS, y con ROCOLA_OS=1 y spotify=0): ningun atajo «LAS MEJORES...» (ni ambar, ni en la bitacora), ARRIBA y PONER
    # en la fila de atajos hacen lo de XP, y lo escrito se ve como siempre
    for m in apagado cero encendido; do
      apifalsa $e-$m; d=$(datos $e-$m apagado)
      if [ $m = cero ]; then printf 'spotify=0\n' > "$d/rocola_os.txt"; V=1; elif [ $m = encendido ]; then d=$(datos $e-$m encendido); V=1; else V=; fi
      abre $e-$m "$d" "7:67,8:27+38,12:38,12.5:38,13.5:13,$(escribe 15 otra)" 21 ROCOLA_OS=$V ROCOLA_CAPTURA="$(cap 19 sinmejores-$m)"
      espera $e-$m; o="$W/$e-$m"; ca="${CAPTURAS:-$W}"
      ambar=$(colores "$ca/sinmejores-$m.png" 255 198 104 20 90 230 36)
      si "sinmejores $m: sale con 0" test "$(cat $o/salio)" = 0
      si "sinmejores $m: sin el atajo ni su ambar en la fila de atajos ($ambar puntos)" test "$ambar" -lt 20
      si "sinmejores $m: nada de «LAS MEJORES» en la bitacora ni en la traza" bash -c "! grep -q 'MEJORES' '$d/rocola_os_bitacora.txt' 2>/dev/null && ! grep -q 'Mejores' '$o/traza.txt' 2>/dev/null"
      [ $m = encendido ] || si "sinmejores $m: ninguna peticion a la API falsa" test "$(wc -l < $o/api/peticiones.txt)" = 0
    done ;;
  unidades)
    # (2-12-2026, paquete C de la revision de Spotify) LAS CUENTAS SIN LA ROCOLA ENTERA: la orden --prueba-buscador-spotify con una carpeta aparte para la memoria en disco
    # (ROCOLA_IA_DATOS) y la de /run: la espera segun el ritmo con que se teclea (C12), las fusiones con tope (C14), el diccionario que no se ordena entero en cada Aprende (C11) ni
    # rejuvenece lo del disco (C10), la memoria con la fecha de su archivo y lo vencido solo 2 veces (C10), la limpieza que no borra con el reloj mal (C13) y el tope de 24 h del 429 (C5)
    mkdir -p "$W/$e/datos" "$W/$e/grande" "$W/$e/run"
    ROCOLA_OS=1 ROCOLA_DATOS="$W/$e/datos" ROCOLA_IA_DATOS="$W/$e/grande" ROCOLA_RUN="$W/$e/run" ROCOLA_PANTALLA=fuera:64x64 "${RX[@]}" --prueba-buscador-spotify > "$W/$e/salida.txt" 2>&1
    grep -E '^(BIEN|MAL)' "$W/$e/salida.txt" | grep -E '(C|S)[0-9]+:|MAL' | sed 's/^/   /'
    si "unidades: la orden da 0 MAL" bash -c "grep -qE '^RESULTADO: [0-9]+ BIEN, 0 MAL' '$W/$e/salida.txt'"
    si "unidades: y las de la revision corrieron (C5, C10, C11, C12, C13 y C14; al menos 16 BIEN)" bash -c "[ \$(grep -cE '^BIEN  C[0-9]+:' '$W/$e/salida.txt') -ge 16 ]"
    # (2-12-2026, S2) las cuentas de «Ocultar las canciones explicitas» y de la memoria de 7 dias (RocolaOs.SpotifyExplicitasPrueba.cs): con la memoria en disco son 20
    si "unidades: y las de S2 (explicitas y memoria de 7 dias) corrieron: al menos 20 BIEN y ninguna MAL" bash -c "[ \$(grep -cE '^BIEN  S2:' '$W/$e/salida.txt') -ge 20 ] && ! grep -qE '^MAL   S2:' '$W/$e/salida.txt'" ;;
  lenta)
    # C12, QUIEN TECLEA DESPACIO NO PREGUNTA POR CADA LETRA (2-12-2026; el dueno: «nada de preguntar a Spotify en cada tecla»): en la rocola las letras se eligen con las flechas, casi
    # 1 s por letra. «inventad» a una letra por segundo: antes (400 ms tras cada tecla) salian SEIS preguntas (de la 3.a letra a la 8.a); ahora UNA, 1,2 s despues de la ultima letra.
    # Lo del disco sigue saliendo al instante (el buscador nuevo). El estado dice cuantas se ahorro
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"
    abre $e "$d" "$BASE,$(escribeV 9.5 inventad 1.0)" 24 ROCOLA_OS=1
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; est="$o/run/rocola-xp/spotify/catalogo"
    grep '/v1/search' "$a" | sed 's/^/   /'
    ms=$(grep '^busqueda_desde_tecla_ms=' "$est" 2>/dev/null | cut -d= -f2); ah=$(grep '^busquedas_ahorradas_teclas=' "$est" 2>/dev/null | cut -d= -f2)
    echo "   la pregunta salio a $ms ms de la ultima tecla; preguntas ahorradas: $ah"
    si "lenta: sale con 0" test "$(cat $o/salio)" = 0
    si "lenta: UNA sola pregunta a Spotify, con todo lo escrito ($(grep -c '/v1/search' $a) busquedas)" bash -c "[ \$(grep -c '/v1/search' '$a') = 1 ] && grep '/v1/search' '$a' | grep -q ' q=inventad\$'"
    si "lenta: salio a 1,2 s de la ultima letra ($ms ms)" bash -c "[ '${ms:--1}' -ge 1150 ] && [ '${ms:--1}' -le 1700 ]"
    si "lenta: el estado cuenta las preguntas que se ahorro (busquedas_ahorradas_teclas=$ah: la 3.a letra a la 7.a)" bash -c "[ '${ah:-0}' -ge 4 ]"
    si "lenta: la bitacora dice que se teclea despacio, una vez" bash -c "[ \$(grep -c 'se teclea despacio' '$d/rocola_os_bitacora.txt') = 1 ]" ;;
  tardia)
    # C2 (a), UNA RESPUESTA TARDIA DE SPOTIFY NO PISA LO QUE SE VE (2-12-2026): «tema» escrito con Spotify 3,5 s mas lento; antes de que conteste se sube a los atajos y se elige el
    # primero («Tus mas escuchadas»: sus canciones, sin nada escrito). Al llegar la respuesta de «tema» (a los 3,5 s) NO se mezcla en la lista del atajo (antes la pisaba con las
    # tarjetas de «tema» y la casilla dejaba el rotulo del atajo). Las capturas de antes y despues de que llegue deben ser iguales en la zona de resultados
    apifalsa $e; d=$(datos $e cuenta); cieloquieto "$d"
    ( t=0; until grep -q 'recently-played' "$W/$e/api/peticiones.txt" 2>/dev/null || [ $t -gt 200 ]; do sleep 0.1; t=$((t + 1)); done; control "lento?ms=3500" ) &
    abre $e "$d" "$BASE,$(escribe 11 tema),12.9:38,13.4:38,13.9:13" 24 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 15.0 tardia-1-atajo),$(cap 18.5 tardia-2-despues)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; ca="${CAPTURAS:-$W}"; b="$d/rocola_os_bitacora.txt"
    grep -v '/img/' "$a" | grep -E 'search|top|recently' | sed 's/^/   /'
    ZX=524; ZY=152; ZW=478; ZH=465
    dif=$(distintos "$ca/tardia-1-atajo.png" "$ca/tardia-2-despues.png" $ZX $ZY $ZW $ZH 40)
    echo "   la zona de resultados antes y despues de llegar «tema»: $dif puntos distintos"
    si "tardia: sale con 0" test "$(cat $o/salio)" = 0
    si "tardia: «tema» se pregunto y Spotify contesto despues de elegir el atajo" bash -c "grep '/v1/search' '$a' | grep -q ' 200 q=tema\$'"
    si "tardia: lo que llego tarde NO se mezclo: la zona de resultados no cambio ($dif puntos distintos)" test "$dif" -lt 2500
    si "tardia: la bitacora dice que llego tarde y no se mezcla" contiene "$b" "llego tarde lo de Spotify"
    si "tardia: ni el secreto ni las llaves en los datos ni en /run" sinsecretos "$d" "$o/run" ;;
  tardia2)
    # C2 (b) y (c), EL BUSCADOR CERRADO Y VUELTO A ABRIR NO RECIBE RESULTADOS FANTASMA (2-12-2026): «tema» con Spotify 3,5 s mas lento; a los 0,5 s de preguntar se cierra el buscador
    # (ROJO+ARRIBA) y se vuelve a abrir (otra vez ROJO+ARRIBA), vacio. Cuando llega la respuesta (a los 3,5 s) el buscador sigue vacio: sin tarjetas y sin las casillas «Buscando en Spotify»
    # ni «y Spotify…» en la casilla de arriba. La que estaba por salir al cerrarse ya no se pregunta (C7), cosa que se mira en tardia3
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"; control "lento?ms=3500"
    abre $e "$d" "$BASE,$(escribe 11 tema),12.6:27+38,13.4:27+38" 22 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 14.5 tardia2-reabierto),$(cap 18 tardia2-despues)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; ca="${CAPTURAS:-$W}"
    ZX=524; ZY=152; ZW=478; ZH=465
    t1=$(colores "$ca/tardia2-reabierto.png" 25 32 67 $ZX $ZY $ZW $ZH); t2=$(colores "$ca/tardia2-despues.png" 25 32 67 $ZX $ZY $ZW $ZH)
    v2=$(colores "$ca/tardia2-despues.png" 47 124 97 $ZX $ZY $ZW $ZH); dif=$(distintos "$ca/tardia2-reabierto.png" "$ca/tardia2-despues.png" $ZX $ZY $ZW $ZH 40)
    echo "   puntos de tarjeta: reabierto $t1, despues de la respuesta $t2; verdes de las casillas $v2; zona distinta: $dif"
    si "tardia2: sale con 0" test "$(cat $o/salio)" = 0
    si "tardia2: la pregunta salio y Spotify la contesto con el buscador ya vuelto a abrir" bash -c "grep '/v1/search' '$a' | grep -q ' 200 q=tema\$'"
    si "tardia2: el buscador reabierto sigue sin tarjetas despues de la respuesta tardia ($t2 puntos de tarjeta, ni casillas: $v2 verdes)" bash -c "[ $t2 -lt 15000 ] && [ $v2 -lt 600 ]"
    si "tardia2: la zona de resultados es la misma antes y despues de llegar la respuesta ($dif puntos distintos)" test "$dif" -lt 2500 ;;
  tardia3)
    # C7, AL CERRAR EL BUSCADOR LA PREGUNTA QUE FALTABA POR SALIR NO SALE (2-12-2026): «tema» y, a los 0,2 s de la ultima letra (faltan 200 ms para preguntar), se cierra el buscador (ROJO+ARRIBA): la pregunta
    # ya no sale (antes salia y gastaba cuota que nadie miraba). Se vuelve a abrir y a escribir «tema» a los 3 s: esa si
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"
    abre $e "$d" "$BASE,$(escribe 10 tema),10.95:27+38,15:27+38,$(escribe 16 prueba)" 24 ROCOLA_OS=1
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    grep '/v1/search' "$a" | sed 's/^/   /'
    si "tardia3: sale con 0" test "$(cat $o/salio)" = 0
    si "tardia3: «tema» NO se pregunto (el buscador se cerro antes de los 400 ms)" bash -c "! grep '/v1/search' '$a' | grep -q ' q=tema\$'"
    si "tardia3: lo que se escribio despues de reabrir si («prueba»)" bash -c "grep '/v1/search' '$a' | grep -q ' q=prueba\$'" ;;
  fallos2)
    # 401, 503 Y 429 CON EL MOTOR NUEVO (2-12-2026; la escena fallos los prueba con buscador2=0): palabras distintas una tras otra (con el buscador nuevo, lo que ya se aprendio de
    # Spotify cambia lo que se pregunta: «inventad» se completa solo al artista y no vuelve a preguntar; por eso cada paso usa una palabra nueva). «inventad» (200) y la llave
    # vence: «tema» -> 401, otra llave y la misma otra vez (200). «prueba» con UN 503: la misma al segundo (200). «tonada» -> 429 (60 s, con la cuota): despues, NINGUNA peticion mas
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),$(borra 13 8),$(escribe 14.5 tema),$(borra 19 4),$(escribe 20 prueba),$(borra 25 6),$(escribe 26 tonada),$(borra 31 7),$(escribe 32 mentira)" 38 ROCOLA_OS=1
    a="$W/$e/api/peticiones.txt"
    ( t=0; paso() { until grep -q "$1" "$a" 2>/dev/null || [ $t -gt 450 ]; do sleep 0.1; t=$((t + 1)); done; }
      paso ' 200 q=inventad$'; control vence; paso ' 200 q=tema$'; control 5xx?n=1; paso ' 200 q=prueba$'; control "429?seg=60&cuota=1" ) &
    espera $e; o="$W/$e"
    grep -v '/img/' "$a" | sed 's/^/   /' | head -24
    si "fallos2: sale con 0" test "$(cat $o/salio)" = 0
    # (con la maquina cargada las teclas se atrasan y la pregunta puede salir con «tem» y no «tema»: se compara la pregunta que dio 401 con la que se repite, sin atar el nombre)
    q401=$(grep -v '/img/' "$a" | grep ' 401 q=' | head -1 | sed 's/.* q=//')
    si "fallos2: 401 con la llave vencida ($q401) -> otra llave -> la misma otra vez, 200" bash -c "[ -n '$q401' ] && grep -v '/img/' '$a' | grep -A2 ' 401 q=$q401\$' | tr '\n' '|' | grep -q \"POST /api/token basic 200|GET /v1/search app 200 q=$q401|\" && [ \$(grep -c 'POST /api/token basic 200' '$a') = 2 ]"
    q503=$(grep -v '/img/' "$a" | grep ' 503 q=' | head -1 | sed 's/.* q=//')
    si "fallos2: 503 ($q503) -> la misma otra vez al segundo, 200" bash -c "[ -n '$q503' ] && grep -v '/img/' '$a' | grep -A1 ' 503 q=$q503\$' | tail -1 | grep -q ' 200 q=$q503\$'"
    si "fallos2: 429 una vez (tonada), y despues NINGUNA peticion mas a /v1 (mentira no pregunta)" bash -c "[ \$(grep -c ' 429 ' '$a') = 1 ] && grep ' /v1/' '$a' | tail -1 | grep -q ' 429 q=tonada\$'"
    si "fallos2: «Spotify frena» en la bitacora, con la cuota" bash -c "grep -q 'Spotify frena (429): no se le pregunta nada en 60 s (QUOTA_EXCEEDED' '$d/rocola_os_bitacora.txt'"
    si "fallos2: el estado dice api=frena (y frena_s con la cuota)" bash -c "grep -qx 'api=frena' '$o/run/rocola-xp/spotify/catalogo' && grep -qE '^frena_s=[0-9]+ cuota\$' '$o/run/rocola-xp/spotify/catalogo'"
    si "fallos2: ni el secreto ni las llaves en los datos ni en /run" sinsecretos "$d" "$o/run" ;;
  prohibido)
    # C4 (a), UN 403 FIJO EN /v1/search NO SE PREGUNTA UNA Y OTRA VEZ (2-12-2026): la app bloqueada (o sin permiso) contesta 403 a toda busqueda, siempre. Antes cada busqueda mandaba otra
    # peticion, para siempre; ahora el primer 403 pone el freno corto (15 s, creciente: 30 s, 1 min... hasta 5), el estado dice api=falla y lo que se escribe mientras dura no pregunta nada.
    # Pasado el plazo sale UNA de prueba (otra vez 403: el plazo se duplica). «inventad» (403, freno), «tema» y «prueba» a los 4 y 8 s (nada), «tonada» a los 30 s (la prueba)
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"; control "prohibido?ruta=search"
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),$(borra 14 8),$(escribe 15 tema),$(borra 19 4),$(escribe 20 prueba),$(borra 31 6),$(escribe 32 tonada),$(borra 36 7),$(escribe 37 mentira)" 44 ROCOLA_OS=1
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; est="$o/run/rocola-xp/spotify/catalogo"
    grep '/v1/search' "$a" | sed 's/^/   /'
    si "prohibido: sale con 0" test "$(cat $o/salio)" = 0
    si "prohibido: el primer 403 (de lo que se alcanzo a preguntar de «inventad») y NADA mas mientras dura el freno: «tema» y «prueba» no preguntaron" bash -c "grep '/v1/search' '$a' | head -1 | grep -qE ' 403 q=inv' && ! grep -q ' q=tem' '$a' && ! grep -q ' q=prue' '$a'"
    si "prohibido: pasado el plazo sale UNA de prueba (tonada: tambien 403), y la siguiente (mentira) ya no ($(grep -c '/v1/search' $a) preguntas en total)" bash -c "[ \$(grep -c '/v1/search' '$a') = 2 ] && grep '/v1/search' '$a' | tail -1 | grep -q ' 403 q=tonada\$'"
    si "prohibido: el estado dice api=falla" bash -c "grep -qx 'api=falla' '$est' || grep -qx 'api=sin_red' '$est' && grep -q '403' '$d/rocola_os_bitacora.txt'"
    si "prohibido: la bitacora dice el 403 y el freno, una sola vez cada uno" bash -c "[ \$(grep -c 'Spotify contesta 403 a lo publico' '$d/rocola_os_bitacora.txt') = 1 ]" ;;
  llaverechazada)
    # C4 (b) y (c), LA LLAVE RECHAZADA NO PARPADEA Y CADUCA (2-12-2026): el servidor de llaves contesta 400 (un fallo pasajero: invalid_client) a la primera. «inventad» -> sin llave
    # (400): la llave queda como rechazada; «tema» a los 4 s: ni otra peticion de llave (antes tampoco) ni las casillas «Buscando en Spotify» (antes parpadeaban 400 ms en cada
    # busqueda). A los 10 s (aqui acortado: ROCOLA_SPOTIFY_RECHAZADA_MS=8000) la rocola vuelve a probar: el servidor ya contesta bien y Spotify vuelve a funcionar («tonada» a los 22 s)
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"; control "token400?n=1"
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),$(borra 14 8),$(escribe 15 tema),$(borra 22 4),$(escribe 23 tonada)" 32 ROCOLA_OS=1 ROCOLA_SPOTIFY_RECHAZADA_MS=8000 ROCOLA_CAPTURA="$(cap 16.3 llave-rechazada-sin-casillas)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; ca="${CAPTURAS:-$W}"
    ZX=524; ZY=152; ZW=478; ZH=465
    grep -v '/img/' "$a" | sed 's/^/   /' | head
    v=$(colores "$ca/llave-rechazada-sin-casillas.png" 47 124 97 $ZX $ZY $ZW $ZH)
    echo "   puntos verdes de casillas con la llave rechazada: $v"
    si "llaverechazada: sale con 0" test "$(cat $o/salio)" = 0
    si "llaverechazada: UNA llave rechazada (400) y ninguna otra peticion de llave ni busqueda mientras dura" bash -c "grep -v '/img/' '$a' | head -1 | grep -q 'POST /api/token basic 400' && ! grep -q ' q=tema\$' '$a'"
    si "llaverechazada: con la llave rechazada no se ensenan las casillas «Buscando en Spotify» ($v puntos verdes)" test "$v" -lt 600
    si "llaverechazada: pasado el plazo se vuelve a probar y Spotify funciona (tonada, 200)" bash -c "grep '/v1/search' '$a' | tail -1 | grep -q ' 200 q=tonada\$'" ;;
  discolargo)
    # C6, UN DISCO LARGO SIN SU 2.a PAGINA NO QUEDA COMO COMPLETO (2-12-2026): «sesenta» da el disco de 60 canciones (la API da 50 y la 2.a pagina aparte). Dos 503 seguidos en la 2.a pagina
    # (la peticion y su reintento): el disco se abre con las 50 que llegaron, pero NO se queda en memoria como completo ni se guarda. REGRESAR y abrirlo otra vez (a los 17 s, pasado el
    # freno de los 5xx): se vuelve a pedir el disco y su 2.a pagina, que ahora llega
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"; control "tracks503?n=2"
    # (2-12-2026: REGRESAR iba 1 s despues de PONER y el disco tarda algo mas de 1 s en abrir -el reintento del 503 espera un segundo-: llegaba con
    # el buscador aun delante, borraba la ultima letra y el disco ya no se abria. Ahora va a los 3 s, y la reapertura a los 38 s, 4 s pasado el freno.)
    abre $e "$d" "$BASE,$(escribe 9.5 sesenta),$(derechas 13.5 14),16:37,16.5:13,19.5:27,38:13" 46 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 18.8 discolargo-50),$(cap 44 discolargo-60)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    grep -E 'albums' "$a" | sed 's/^/   /'
    si "discolargo: sale con 0" test "$(cat $o/salio)" = 0
    si "discolargo: la 2.a pagina (/tracks) dio 503 dos veces y despues llego (200): se volvio a pedir al abrirlo otra vez" bash -c "[ \$(grep -c 'albums/dis999/tracks app 503' '$a') = 2 ] && [ \$(grep -c 'albums/dis999/tracks app 200' '$a') = 1 ]"
    si "discolargo: el disco se pidio dos veces (la 1.a quedo marcada incompleta; la 2.a llego entera)" test "$(grep -c 'GET /v1/albums/dis999 app 200' $a)" = 2
    si "discolargo: la bitacora dice que llego sin su segunda pagina" contiene "$d/rocola_os_bitacora.txt" "llego sin su segunda pagina" ;;
  portadacalla)
    # C3, UNA PORTADA QUE SE QUEDA CALLADA A MEDIO CUERPO NO CUELGA UN HILO PARA SIEMPRE (2-12-2026): las primeras 6 portadas que pide la rocola mandan sus cabeceras y 1 KB y se
    # quedan calladas 40 s (la red que se cae a medio cuerpo). Antes los 6 hilos de portadas se quedaban esperando (el Read no tenia tiempo) y ninguna otra se bajaba; ahora la bajada
    # entera tiene su tiempo (aqui 2,5 s: ROCOLA_SPOTIFY_PORTADA_TOPE_MS) y se cuenta como fallo de red (otra vez a los 15 s). «tema»: las portadas de sus tarjetas
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"; control "imgcalla?n=6"
    abre $e "$d" "$BASE,$(escribe 9.5 tema)" 34 ROCOLA_OS=1 ROCOLA_SPOTIFY_PORTADA_TOPE_MS=2500
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    n=$(grep ' /img/' "$a" | awk '{print $2}' | sort -u | wc -l); f=$(ls $o/run/rocola-xp/spotify/portadas 2>/dev/null | grep -c 'jpg$')
    echo "   portadas pedidas distintas: $n; en /run: $f"
    si "portadacalla: sale con 0" test "$(cat $o/salio)" = 0
    si "portadacalla: las primeras 6 se quedaron calladas y los hilos SE LIBERARON: se pidieron mas de 6 portadas distintas ($n) y estan en /run ($f)" bash -c "[ $n -gt 6 ] && [ $f -ge $n ]"
    si "portadacalla: la bitacora dice que una portada no se bajo (una sola vez el mismo renglon)" bash -c "[ \$(grep -c 'una portada no se bajo' '$d/rocola_os_bitacora.txt') -ge 1 ]" ;;
  paredrapida)
    # C1, RECORRER UNA PARED NO PIDE UN DISCO POR CADA CASILLA (2-12-2026): la de Banda Interminable (40 discos) recorrida con la eleccion cada 700 ms (cada disco se queda elegido mas de
    # los 0,6 s de g52): antes cada uno pedia su /v1/albums (unas 60 por minuto); ahora, como mucho una cada 3 s y 6 por pared. Abrir un disco de verdad (PONER) sigue pidiendolo al
    # momento: al final se abre el que quede elegido
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"
    r=$(for i in $(seq 0 19); do printf ',%s:39' "$(echo "21 + $i * 0.7" | bc)"; done)
    abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13$r,36:13" 42 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 40 pared-recorrida-disco-abierto)"
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"
    na=$(grep -c 'GET /v1/albums/dis5' "$a"); echo "   discos pedidos (/v1/albums/dis5xx): $na"; grep 'GET /v1/albums/' "$a" | sed 's/^/   /' | head -12
    si "paredrapida: sale con 0" test "$(cat $o/salio)" = 0
    # (6-12-2026, la ficha) el tope de 6 por pared se fue: el disco que se queda quieto 0,4 s se pide ya (la ficha nunca dice «0 canciones»). Lo que frena el recorrido deprisa:
    # pasar de largo a 0,7 s por casilla (de 0,4 s quieto) pide como mucho uno por cada casilla donde se paro, y cada uno una sola vez
    si "paredrapida: cada disco pedido una sola vez ($na pedidos; la pared tiene 40)" bash -c "[ $na -le 22 ] && [ \$(grep 'GET /v1/albums/dis5[0-9]* app 200' '$a' | awk '{print \$2}' | sort | uniq -d | wc -l) = 0 ]"
    si "paredrapida: pero se pidio alguno (la ficha no se quedo siempre en «0 canciones»: $na)" test "$na" -ge 2
    ;;
  fichapared)
    # (6-12-2026, la ficha) LA FICHA DE UN DISCO DE UNA PARED DEL BUSCADOR NUNCA DICE «0 CANCIONES»: la pared de Banda Interminable (40 discos) con la red lenta (400 ms por
    # peticion) recorrida con la derecha cada 1,3 s (cada disco se queda elegido mas de 1,1 s: sale su ficha). Cada disco donde se paro el cursor pide SU lista (nada del tope
    # de 6 ni de los 3 s de C1) una sola vez, y la bitacora (renglones «spotify_ficha») dice de cada uno lo que la ficha ensena: nunca 0 canciones, y al llegar la lista, sus
    # canciones. La casilla 1 («Canciones de» / el disco dorado) no trae su numero: «Cargando canciones…» (capturas a 1280x1024: cargando, llena)
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"; control "lento?ms=400"
    r=$(for i in $(seq 0 9); do printf ',%s:39' "$(echo "22 + $i * 1.3" | bc)"; done)
    PANTALLA=${PANTALLA:-fuera:1280x1024} abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13$r" 40 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 19.6 ficha-cargando),$(cap 24.3 ficha-disco-llena),$(cap 33.8 ficha-ultima)"
    ( sleep 18.2; control "lento?ms=3500" ) & ( sleep 21; control "lento?ms=400" ) &
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"
    grep 'spotify_ficha' "$b" | sed 's/^/   /' | head -40
    nd=$(grep -c 'GET /v1/albums/dis5[0-9]* app 200' "$a"); nr=$(grep -c 'spotify_ficha.*(llegaron)' "$b")
    si "fichapared: sale con 0" test "$(cat $o/salio)" = 0
    si "fichapared: nunca dice «0 canciones» ni «0 cancion» ($(grep -c 'spotify_ficha.*dice 0 canci' "$b") veces)" bash -c "! grep 'spotify_ficha' '$b' | grep -qE 'dice 0 canci'"
    si "fichapared: se pidieron los discos donde se paro el cursor ($nd /v1/albums/dis5xx, mas de los 6 de antes) y cada uno una sola vez" bash -c "[ $nd -ge 8 ] && [ \$(grep 'GET /v1/albums/dis5[0-9]* app 200' '$a' | awk '{print \$2}' | sort | uniq -d | wc -l) = 0 ]"
    si "fichapared: la ficha de cada uno acabo con sus canciones (llegaron: $nr)" test "$nr" -ge 8
    si "fichapared: antes de llegar, la ficha dijo el numero que trae el disco (total_tracks), no cero" bash -c "grep 'spotify_ficha' '$b' | grep -qE 'dice [1-9][0-9]* canciones\$'"
    si "fichapared: la casilla 1 dijo «Cargando canciones…» mientras llegaba" bash -c "grep 'spotify_ficha' '$b' | grep -q 'dice Cargando canciones'"
    si "fichapared: sin «Spotify no disponible» (la red solo iba lenta)" bash -c "! grep 'spotify_ficha' '$b' | grep -q 'no disponible'" ;;
  fichapared429)
    # (6-12-2026, la ficha) CON EL FRENO DEL 429: se abre la pared (off=0 y off=10) y Spotify frena (429, 60 s); el cursor se queda en un disco: no se pide nada a la red (lo que no esta en la
    # memoria no llega) y su ficha dice la verdad: su numero de canciones y «Spotify no disponible ahora», nunca cero. Capturas a 1280x1024
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"
    PANTALLA=${PANTALLA:-fuera:1280x1024} abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,20:39,23:39" 30 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 22.5 ficha-sin-spotify),$(cap 26 ficha-sin-spotify-2)"
    a="$W/$e/api/peticiones.txt"
    ( t=0; until grep -q 'art50/albums app 200 t=album,single off=10$' "$a" 2>/dev/null || [ $t -gt 400 ]; do sleep 0.1; t=$((t + 1)); done; control "429?seg=60" ) &
    espera $e; o="$W/$e"; b="$d/rocola_os_bitacora.txt"
    grep 'spotify_ficha' "$b" | sed 's/^/   /' | head -20
    si "fichapared429: sale con 0" test "$(cat $o/salio)" = 0
    si "fichapared429: nunca dice «0 canciones»" bash -c "! grep 'spotify_ficha' '$b' | grep -qE 'dice 0 canci'"
    si "fichapared429: dice «Spotify no disponible ahora» de lo que no llego" bash -c "grep 'spotify_ficha' '$b' | grep -q 'Spotify no disponible ahora'"
    si "fichapared429: tras el 429 ninguna peticion mas a /v1" bash -c "grep ' /v1/' '$a' | tail -1 | grep -q ' 429 ' || [ \$(grep -c ' 429 ' '$a') = 1 ]"
    si "fichapared429: ni un disco pedido despues del 429" bash -c "! awk '/ 429 /{f=1;next} f' '$a' | grep -q 'GET /v1/albums/dis5'" ;;
  fichadentro|fichadentro429)
    # (6-12-2026, la ficha) DENTRO DEL DISCO TAMPOCO FALTA INFORMACION: se entra a un disco de la pared del buscador ANTES de los 400 ms (la derecha y PONER a 0,2 s) con la red lenta
    # (fichadentro: 3,5 s por peticion) o con el freno del 429 (fichadentro429). La lista no queda vacia: un renglon «Cargando canciones…» (o «Spotify no disponible ahora»);
    # PONER sobre el no cobra ni pide nada; y en fichadentro, al llegar, sus canciones (la fila elegida, la primera)
    apifalsa $e; d=$(datos $e encendido); cieloquieto "$d"
    if [ $e = fichadentro ]; then
      PANTALLA=${PANTALLA:-fuera:1280x1024} abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,20:39,20.2:13,23:13,28.5:40" 34 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 21.8 disco-abierto-cargando),$(cap 24 disco-abierto-tras-poner),$(cap 31 disco-abierto-llegaron)"
      ( sleep 19.5; control "lento?ms=3500" ) & ( sleep 25.5; control "lento?ms=0" ) &
    else
      PANTALLA=${PANTALLA:-fuera:1280x1024} abre $e "$d" "$BASE,$(escribe 9.5 interminable),$(derechas 14 14),17:13,20:39,20.2:13,23:13" 30 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 22 disco-abierto-sin-spotify),$(cap 24.5 disco-abierto-sin-spotify-tras-poner)"
      a0="$W/$e/api/peticiones.txt"
      ( t=0; until grep -q 'art50/albums app 200 t=album,single off=10$' "$a0" 2>/dev/null || [ $t -gt 400 ]; do sleep 0.1; t=$((t + 1)); done; control "429?seg=60" ) &
    fi
    espera $e; o="$W/$e"; a="$o/api/peticiones.txt"; b="$d/rocola_os_bitacora.txt"
    grep 'spotify_ficha' "$b" | sed 's/^/   /' | head -20
    si "$e: sale con 0" test "$(cat $o/salio)" = 0
    si "$e: el disco abierto llevo su renglon (no quedo vacio)" bash -c "grep 'spotify_ficha' '$b' | grep -q 'abierto, el renglon dice'"
    si "$e: PONER sobre el renglon no cobro ni pidio nada (0 pedidas, 0 play)" test "$(pedidos $o)" = 0 -a -z "$(plays $o)"
    if [ $e = fichadentro ]; then
      si "fichadentro: el renglon dijo «Cargando canciones…» y despues llegaron las canciones" bash -c "grep 'spotify_ficha' '$b' | grep -q 'abierto, el renglon dice Cargando canciones' && grep 'spotify_ficha' '$b' | grep -qE 'abierto, [1-9][0-9]* canciones \(llegaron\)'"
      si "fichadentro: sin «Spotify no disponible» (la red solo iba lenta)" bash -c "! grep 'spotify_ficha' '$b' | grep -q 'no disponible'"
    else
      si "fichadentro429: el renglon dijo «Spotify no disponible ahora»" bash -c "grep 'spotify_ficha' '$b' | grep -q 'abierto, el renglon dice Spotify no disponible ahora'"
      si "fichadentro429: tras el 429 ninguna peticion mas a /v1" bash -c "! awk '/ 429 /{f=1;next} f' '$a' | grep -q ' /v1/'"
    fi ;;
  explicitas)
    # S2, «OCULTAR LAS CANCIONES EXPLICITAS DE SPOTIFY» EN EL BUSCADOR (2-12-2026; RocolaOs.SpotifyExplicitas.cs, la lista del dueno numero 9): la API falsa marca como explicit las
    # pistas pares de «Los Inventados» (can0001, can0003, can0005...). Dos arranques con lo mismo, «inventad» y pedir las dos primeras tarjetas de canciones (como la escena busca):
    #   APAGADO (spotify_sin_explicitas=0, lo de fabrica): EXACTAMENTE lo de hoy: las pedidas son can0005 y can0002 (las de busca) y la bitacora no dice nada de escondidas;
    #   ENCENDIDO: la explicita no sale (ni can0005): ninguna de las pedidas es explicita, la bitacora cuenta las escondidas, y lo que entra es lo siguiente de la lista
    for r in apagado encendido; do
      n="$e-$r"; apifalsa $n; d=$(datos $n encendido); cieloquieto "$d"
      [ $r = encendido ] && printf 'spotify_sin_explicitas=1\n' >> "$d/rocola_os.txt"
      abre $n "$d" "$BASE,$(escribe 9.5 inventad),$(derechas 14 14),17.4:40,17.9:13,18.4:37,18.9:13" 25 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 13.8 explicitas-$r)"
      espera $n
    done
    oa="$W/$e-apagado"; da="$W/datos-$e-apagado"; oe="$W/$e-encendido"; de="$W/datos-$e-encendido"; ex="$oe/api/explicitas.txt"
    echo "   apagado: pedidas: $(cobradas $oa | grep -o 'spotify:track:[A-Za-z0-9]*' | tr '\n' ' ')"; echo "   encendido: pedidas: $(cobradas $oe | grep -o 'spotify:track:[A-Za-z0-9]*' | tr '\n' ' ')"
    si "explicitas: los dos arranques salen con 0" bash -c "[ \$(cat $oa/salio) = 0 ] && [ \$(cat $oe/salio) = 0 ]"
    si "explicitas: la API falsa dice explicit=true de can0005 (y de las pistas pares de Los Inventados)" bash -c "grep -qx can0005 '$ex' && grep -qx can0001 '$ex' && ! grep -qx can0002 '$ex'"
    pa1=$(pedido $oa 1); pa2=$(pedido $oa 2); pe1=$(pedido $oe 1)
    si "explicitas: APAGADO (de fabrica) es lo de siempre: pide can0005 y can0002 y no esconde ninguna" bash -c "[ '$pa1' = \"\$(printf 'pedida\tspotify:track:can0005')\" ] && [ '$pa2' = \"\$(printf 'pedida\tspotify:track:can0002')\" ] && ! grep -q 'no salen (explicitas' '$da/rocola_os_bitacora.txt'"
    si "explicitas: ENCENDIDO: la bitacora cuenta las que no salen (explicitas)" contiene "$de/rocola_os_bitacora.txt" "cancion(es) de Spotify no salen (explicitas"
    si "explicitas: ENCENDIDO: ninguna de las pedidas es explicita (y se pidio alguna: $(pedidos $oe))" bash -c "[ \$(cat '$W/datos-$e-encendido/rocola_spotify.txt' | grep -c 'COBRADA spotify:track:') -ge 1 ] && ! cobradas $oe | grep -o 'spotify:track:[A-Za-z0-9]*' | sed 's/spotify:track://' | grep -qxFf '$ex'"
    si "explicitas: ENCENDIDO: la lista cambio (la 1.a pedida ya no es can0005: $(pedido $oe 1 | cut -f2))" bash -c "[ '$pe1' != \"\$(printf 'pedida\tspotify:track:can0005')\" ]"
    si "explicitas: la clave sola cambia lo que hay que cambiar: la memoria en disco y los datos sin llaves" sinsecretos "$de" "$oe/run" ;;
  explicitasdisco)
    # S2, EL DISCO SIN LAS EXPLICITAS (2-12-2026): como la escena «disco» (mentira, elegir el disco, PONER abre, PONER pide la 1a, ABAJO, PONER pide la que queda 2.a) pero con el disco
    # de «Los Inventados», cuyas pistas pares (can0001, can0003...) dicen explicit=true. APAGADO: lo de siempre: la 2.a de la lista es can0001. ENCENDIDO: el disco sale con las demas y
    # la 2.a de la lista es can0002; ninguna explicita se pide ni se cobra
    for r in apagado encendido; do
      n="$e-$r"; apifalsa $n; d=$(datos $n encendido); [ $r = encendido ] && printf 'spotify_sin_explicitas=1\n' >> "$d/rocola_os.txt"
      abre $n "$d" "$BASE,$(escribe 9.5 mentira),$(derechas 13.5 14),16.5:13,19:13,20:40,21:13,22.5:27,24.5:13" 28 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 20.7 explicitasdisco-$r)"
      espera $n
    done
    oa="$W/$e-apagado"; oe="$W/$e-encendido"; ex="$oe/api/explicitas.txt"
    echo "   apagado: pedidas: $(cobradas $oa | grep -o 'spotify:track:[A-Za-z0-9]*' | tr '\n' ' ')"; echo "   encendido: pedidas: $(cobradas $oe | grep -o 'spotify:track:[A-Za-z0-9]*' | tr '\n' ' ')"
    si "explicitasdisco: los dos arranques salen con 0" bash -c "[ \$(cat $oa/salio) = 0 ] && [ \$(cat $oe/salio) = 0 ]"
    pa1=$(pedido $oa 1); pa2=$(pedido $oa 2); pe1=$(pedido $oe 1); pe2=$(pedido $oe 2)
    si "explicitasdisco: APAGADO es lo de siempre: pide can0000 y can0001 (la 1.a y la 2.a del disco)" bash -c "[ '$pa1' = \"\$(printf 'pedida\tspotify:track:can0000')\" ] && [ '$pa2' = \"\$(printf 'pedida\tspotify:track:can0001')\" ]"
    si "explicitasdisco: ENCENDIDO: la 2.a de la lista ya no es can0001 (explicita) sino can0002, y ninguna pedida es explicita" bash -c "[ '$pe1' = \"\$(printf 'pedida\tspotify:track:can0000')\" ] && [ '$pe2' = \"\$(printf 'pedida\tspotify:track:can0002')\" ] && ! cobradas $oe | grep -o 'spotify:track:[A-Za-z0-9]*' | sed 's/spotify:track://' | grep -qxFf '$ex'"
    si "explicitasdisco: ENCENDIDO: la bitacora cuenta las del disco que no salen" contiene "$W/datos-$e-encendido/rocola_os_bitacora.txt" "canciones no salen (explicitas" ;;
  explicitasdorado)
    # S2, EL DISCO DORADO SIN LAS EXPLICITAS (2-12-2026): como la escena «dorado» (tu «Otra Banda» con «Cancion Lejana 2» en MP3; Spotify: «Cancion Lejana 1» a «3» en tres ediciones; la API falsa
    # marca explicita la «Cancion Lejana 1» de la 1.a edicion, can6491). APAGADO: la 1.a del dorado es can6491. ENCENDIDO: la explicita no gasta el titulo: entra la «Cancion Lejana 1» limpia
    # de otra edicion (la 1.a del dorado ya no es can6491, ni ninguna pedida es explicita), y la tuya sigue en su sitio
    for r in apagado encendido; do
      n="$e-$r"; apifalsa $n; d=$(datos $n encendido); [ $r = encendido ] && printf 'spotify_sin_explicitas=1\n' >> "$d/rocola_os.txt"
      mkdir -p "$d/musica/Otra Banda/Primer Disco"; ffmpeg -loglevel error -y -f lavfi -i "sine=frequency=440:duration=150" -ac 2 -ar 44100 -b:a 48k "$d/musica/Otra Banda/Primer Disco/04 Cancion Lejana 2.mp3"
      # ENCENDIDO: la 1.a de la lista es tu MP3 (no cuesta nada de Spotify); se baja dos veces a la 3.a («Cancion Lejana 1», la edicion limpia) y esa se pide
      abajo=""; [ $r = encendido ] && abajo="22.6:40,23.2:40,"
      abre $n "$d" "$BASE,$(escribe 9.5 otra),$(derechas 12.5 14),15.2:37,16.5:13,20:13,${abajo}24:13" 28 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 22.5 explicitasdorado-$r)"
      espera $n
    done
    oa="$W/$e-apagado"; oe="$W/$e-encendido"; ex="$oe/api/explicitas.txt"
    pa1=$(pedido $oa 1); pe1=$(pedido $oe 1)
    echo "   apagado: pedidas: $(cobradas $oa | grep -o 'spotify:track:[A-Za-z0-9]*' | tr '\n' ' ')"; echo "   encendido: pedidas: $(cobradas $oe | grep -o 'spotify:track:[A-Za-z0-9]*' | tr '\n' ' ')"
    si "explicitasdorado: los dos arranques salen con 0" bash -c "[ \$(cat $oa/salio) = 0 ] && [ \$(cat $oe/salio) = 0 ]"
    si "explicitasdorado: la API falsa dice explicit=true de can6491" grep -qx can6491 "$ex"
    si "explicitasdorado: APAGADO es lo de siempre: la 1.a del dorado es can6491" bash -c "[ '$pa1' = \"\$(printf 'pedida\tspotify:track:can6491')\" ]"
    si "explicitasdorado: ENCENDIDO: la 1.a del dorado es otra (la edicion limpia) y no es explicita" bash -c "[ -n '$pe1' ] && [ '$pe1' != \"\$(printf 'pedida\tspotify:track:can6491')\" ] && ! cobradas $oe | grep -o 'spotify:track:[A-Za-z0-9]*' | sed 's/spotify:track://' | grep -qxFf '$ex'"
    si "explicitasdorado: ENCENDIDO: la bitacora dice que quito una explicita del dorado" contiene "$W/datos-$e-encendido/rocola_os_bitacora.txt" "explicitas (o sin saber" ;;
  explicitaspide)
    # S2, UNA EXPLICITA NUNCA SE PIDE NI SE COBRA (2-12-2026), por la via de pruebas del nucleo (la funcion spotify-prueba, como spotify-xp): con spotify_sin_explicitas=1 una
    # pedida que dice explicita (EXPLICITA=1) o que no se sabe (-1) no entra ni cobra; la que dice 0 entra y cobra. APAGADO, la explicita entra como siempre
    for r in encendido apagado; do
      n="$e-$r"; apifalsa $n; d=$(datos $n encendido); [ $r = encendido ] && printf 'spotify_sin_explicitas=1\n' >> "$d/rocola_os.txt"
      mkdir -p "$W/$n/run/rocola-xp/spotify"; pd="$W/$n/run/rocola-xp/spotify/prueba-pide"
      ( sleep 13; printf '%s\n' "busca spotify:track:can0001|Otra Tonada 2|Los Inventados|Tema de Mentira|157311||spotify:album:dis000|1" > "$pd"
        sleep 1.6; printf '%s\n' "busca spotify:track:can0003|Otra Tonada 4|Los Inventados|Tema de Mentira|157311||spotify:album:dis000|-1" > "$pd"
        sleep 1.6; printf '%s\n' "busca spotify:track:can0002|Cancion Inventada 3|Los Inventados|Tema de Mentira|157311||spotify:album:dis000|0" > "$pd" ) &
      abre $n "$d" "7:67" 24 ROCOLA_OS=spotify,spotify-prueba
      espera $n; wait
    done
    ol="$W/$e-encendido/run/rocola-xp/spotify/prueba-pide.log"; al="$W/$e-apagado/run/rocola-xp/spotify/prueba-pide.log"
    sed 's/^/   encendido: /' "$ol"; sed 's/^/   apagado: /' "$al"
    si "explicitaspide: los dos arranques salen con 0" bash -c "[ \$(cat $W/$e-encendido/salio) = 0 ] && [ \$(cat $W/$e-apagado/salio) = 0 ]"
    si "explicitaspide: ENCENDIDO: la explicita (1) NO entra y no cobra (creditos N->N)" bash -c "grep -E 'busca spotify:track:can0001 listo=1 entro=0 creditos ([0-9]+)->\1 ' '$ol'"
    si "explicitaspide: ENCENDIDO: la que no se sabe (-1) tampoco entra ni cobra" bash -c "grep -E 'busca spotify:track:can0003 listo=1 entro=0 creditos ([0-9]+)->\1 ' '$ol'"
    si "explicitaspide: ENCENDIDO: la que dice 0 entra y cobra un credito" bash -c "grep -E 'busca spotify:track:can0002 listo=1 entro=1 creditos 4->3 ' '$ol'"
    si "explicitaspide: ENCENDIDO: solo una COBRADA (la limpia) y el Soloist falso solo recibio su play" bash -c "[ \$(grep -c 'COBRADA' '$W/datos-$e-encendido/rocola_spotify.txt') = 1 ] && grep -q 'COBRADA spotify:track:can0002' '$W/datos-$e-encendido/rocola_spotify.txt' && [ \"\$(plays $W/$e-encendido | tr -d ' ')\" = spotify:track:can0002 ]"
    si "explicitaspide: ENCENDIDO: la bitacora dice por que no se pidieron (sin cobrar)" bash -c "grep -c 'no se pide spotify:track:can000[13]: es explicita' '$W/datos-$e-encendido/rocola_spotify.txt' | grep -qx 2"
    si "explicitaspide: APAGADO: la explicita entra como siempre (cobra y entra)" bash -c "grep -E 'busca spotify:track:can0001 listo=1 entro=1 creditos 4->3 ' '$al'"
    ;;
  esac
done

echo
if [ $mal = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; fi
[ $mal = 0 ]
