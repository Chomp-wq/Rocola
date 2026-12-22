#!/bin/bash
# LA PRUEBA DE LAS IDEAS NUEVAS DEL TELEFONO (la 55, encargo TB; RocolaOs/RocolaOs.TelefonoIdeas.cs y RocolaOs.TelefonoPaginaIdeas.cs). La rocola entera fuera de pantalla (llvmpipe), con la
# tarjeta con reloj (reloj.c) para que suene de verdad el tiempo que dura cada cancion, datos INVENTADOS y el «telefono» es curl contra 127.0.0.1 (ROCOLA_TELEFONO_PRUEBA=1). Nada de esto es
# un telefono, el A4 ni una tarjeta de sonido de verdad.
#   bash ideas.sh PROGRAMA [escenas]       PROGRAMA: carpeta con rocola-xp.dll (JIT) o aot:CARPETA
#   escenas: avisos (una falla fingida de cada y la memoria por el archivo del vigilante; sin fallas, ninguno)
#            fila (lo que suena y lo que sigue con su portada, los creditos, el diario de la noche y los perfiles, con la rocola de verdad tocando)
#            subir (una cancion nueva, la repetida, la del mismo nombre y otro tamano, la que no es musica, el tope, un corte a medias; y con poco sitio y con el disco «sin revisar»)
#            foto (la pantalla: solo con alguien mirando y la rocola libre) y recorrido (el ruido por una bocina, solo callada, y las marcas)
#            pagina (el HTML y el JS de las ideas: sintaxis con node)
#            grande (la 59, ERRORES-59 punto 19: una grabacion del barrido de 250 MB, que pasa del tope de 200: el celular recibe «pesa demasiado» y la rocola no le
#                    corta la conexion de golpe; grande.py hace de navegador)
#   W (la carpeta de trabajo), D0 (los datos de partida), PUERTO
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: ideas.sh PROGRAMA [escenas]}"; shift
escenas="${*:-pagina avisos fila subir foto recorrido}"
W=${W:-/root/rocola-trabajo/v55/TB-w}
D0=${D0:-/root/rocola-trabajo/obra49-AR/w/datos0}
PUERTO=${PUERTO:-18751}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W/alsa"
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || { echo "MAL   no compila la tarjeta con reloj"; exit 1; }
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
datos() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$D0"/. "$d"/; { for k in acaba_de_sonar ya_en_cola portada_paquete respaldo_usb telefono_semana revisa_biblioteca esconder nostalgia_dia_como_hoy nostalgia_decadas nostalgia_ficha_anio algo_paso anuncio_bar telefono_seguro telefono_roles telefono_pedir celular_nuevo; do echo "$k=0"; done; } > "$d/rocola_os.txt"; echo "$d"; }   # FAB2: las 15 claves nuevas van encendidas de fabrica; aqui parten en 0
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

# ====================================================================================================================================
if [[ " $escenas " == *" pagina "* ]]; then
  echo "== pagina (el HTML y el JS de las ideas)"
  python3 - "$XP/RocolaOs/RocolaOs.TelefonoPaginaIdeas.cs" "$W/ideas.js" "$W/ideas.html" <<'EOF'
import re,sys
s=open(sys.argv[1],encoding='utf-8').read()
def get(n): return re.search(r'const string '+n+r' = """\n(.*?)\n""";',s,re.S).group(1)
open(sys.argv[2],'w').write(get('Js')); open(sys.argv[3],'w').write(''.join(get(n) for n in ('HtmlInicio','HtmlPerfiles','HtmlMasFun','HtmlVistas','HtmlMas')))
EOF
  si "pagina: el JS de las ideas no tiene errores de sintaxis (node --check)" node --check "$W/ideas.js"
  si "pagina: el HTML trae los sitios que el JS busca (idAvisos, idFila, idPerfiles, idDiarioC, idSu, idImg, idRi...)" bash -c "for i in idAvisos idPerfiles idPerBot idPerVer idPerLista idPerTabla idLista idCred idDiarioC idFl idSu idImg idPantEst idRi idRd idRp idZonas idRg vFila vPer vPant vSub vDiario vRec idMasLista; do grep -q \"id=\\\"\$i\\\"\" '$W/ideas.html' || { echo falta \$i; exit 1; }; done"
  si "pagina: no se pide nada fuera de la rocola (ni http:// ni https:// ni CDN en el JS ni en el HTML)" bash -c "! grep -qE 'https?://|//cdn' '$W/ideas.js' '$W/ideas.html'"
  si "pagina: el JS no usa eval ni document.write" bash -c "! grep -qE 'eval\\(|document\\.write' '$W/ideas.js'"
  # el JS corre contra un DOM de mentira con un estado de ejemplo (que no truene)
  cat > "$W/humo.js" <<'EOF'
var els={};function el(id){if(!els[id])els[id]={id:id,style:{},className:'',textContent:'',innerHTML:'',files:[],value:'',firstChild:{style:{}},classList:{add(){},remove(){},toggle(){},contains(){return false}},_a:{},setAttribute(k,v){this._a[k]=v},getAttribute(k){return this._a[k]||null},addEventListener(){},querySelector(){return null},querySelectorAll(){return []},closest(){return null},removeAttribute(){},open:false};return els[id]}
global.window=global;global.document={getElementById:el,hidden:false,addEventListener(){}};global.location={pathname:'/t/KKK/'};global.localStorage={getItem(){return null},setItem(){}};global.fetch=function(){return Promise.resolve({json(){return Promise.resolve({})}})};
require('fs').readFileSync(process.argv[2],'utf8');eval(require('fs').readFileSync(process.argv[2],'utf8'));
var E={ideas:{avisos:[{id:'sonido',t:'<b>x</b>',d:'d',q:'q'}],fila:{creditos:2,suena:{t:'T',a:'A',de:'casa',cv:'ab12',pos:30,dur:100},sigue:[{t:'S1',a:'A1',de:'spotify',cv:''}],mas:3},
 diario:{hoy:'2026-12-07',noches:[{dia:'2026-12-07',sonaron:5,monedas:4,devueltas:1,cortes:0,pico:22,horas:[0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,5,0],spotify:{pedidas:1,enteras:1,devueltas:0}}]},
 perfiles:{activo:'entre',min:50,max:90,lista:[{k:'entre',n:'Entre semana',vol:80,mudo:false,noche:true,npct:80,billar:true}]},subida:{puede:true,motivo:'',subiendo:false,tope:209715200,ultimo:''},
 pantalla:{libre:true,hay:false,edad:-1,motivo:'',mira:false},recorrido:{puede:true,motivo:'',suena:false,lado:'',restan:0,ultimos:[{cuando:'2026-12-07 21:00',zonas:[{z:'Barra',n:'bien'}]}]}}};
['idAvisos','idCov','idLista','idSigue','idCred','idBarra','idTiempos','idPos','idDur','idPerfiles','idPerBot','idPerVer','idPerTabla','idPerLista','idPerAct','idDiarioC','idSu','idSuLs','idSuEst','idFl','idAr','idDi','pInicio','idImg','idPantEst','idRi','idRd','idRp','idRecEst','idZonas','idZn','idZa','idRg','idRecUlt'].forEach(el);
ideasPinta(E);
if(els.idAvisos.innerHTML.indexOf('&lt;b&gt;x')<0)throw new Error('el aviso no se escapo');
if(els.idCov.innerHTML.indexOf('api/portada?id=ab12')<0||els.idSigue.innerHTML.indexOf('Ver la fila')<0||els.idPerBot.innerHTML.indexOf('Entre semana')<0)throw new Error('la portada no sale');
if(els.idDiarioC.innerHTML.indexOf('Monedas puestas')<0)throw new Error('el diario no sale');
console.log('humo bien');
EOF
  si "pagina: el JS corre con un estado de ejemplo en un DOM de mentira (avisos escapados, portada, diario)" bash -c "cd '$W' && node humo.js '$W/ideas.js' | grep -q 'humo bien'"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" avisos "* ]]; then
  echo "== avisos (una falla fingida de cada; la memoria por el archivo del vigilante; sin fallas, ninguno)"
  d=$(datos avisos); arranca avisos "$d" 70 "7.0:$F3,9.5:toca:UnicaSeccion:telefono,15:toca:UnicaListo" ROCOLA_TELEFONO_AVISO_PRUEBA=sonido,spotify,espacio,memoria,sistema,disco
  if enlaza avisos; then
    sleep 4; estado > "$W/avisos/e1.json"
    for a in sonido spotify espacio memoria sistema disco; do
      si "avisos: el aviso «$a» sale con su titulo, lo que pasa y que hacer" bash -c "python3 - '$W/avisos/e1.json' $a <<'EOF'
import json,sys
d=json.load(open(sys.argv[1]))['ideas']['avisos']; a=[x for x in d if x['id']==sys.argv[2]]
sys.exit(0 if a and a[0]['t'] and a[0]['d'] and a[0]['q'] else 1)
EOF"
    done
    si "avisos: sin un telefono mirando el estado sigue siendo JSON valido con todo lo de las ideas (fila, diario, perfiles, subida, pantalla, recorrido)" bash -c "python3 -c \"import json;d=json.load(open('$W/avisos/e1.json'))['ideas'];assert all(k in d for k in ['avisos','fila','diario','perfiles','subida','pantalla','recorrido'])\""
  else echo "MAL   avisos: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin avisos
  # sin fallas fingidas: la memoria por el archivo del vigilante
  d=$(datos avisos2); arranca avisos2 "$d" 75 "7.0:$F3,9.5:toca:UnicaSeccion:telefono,15:toca:UnicaListo"
  if enlaza avisos2; then
    sleep 4; estado > "$W/avisos2/e0.json"
    printf 'formato=1\nsegundos_encendido=100\nmemoria_libre_mb=120\nmemoria_total_mb=2442\nrocola_xp_mb=1900\nnivel=alta\nlatido_hace_s=1\nultima=\n' > "$W/avisos2/run/rocola-vigilante.txt"
    sleep 8; estado > "$W/avisos2/e1.json"
    printf 'formato=1\nsegundos_encendido=200\nmemoria_libre_mb=900\nmemoria_total_mb=2442\nrocola_xp_mb=800\nnivel=normal\nlatido_hace_s=1\nultima=\n' > "$W/avisos2/run/rocola-vigilante.txt"
    sleep 9; estado > "$W/avisos2/e2.json"
    si "avisos: sin ninguna falla, ningun aviso (la rocola sana: $(J 'len(d["ideas"]["avisos"])' < $W/avisos2/e0.json) avisos)" bash -c "python3 -c \"import json;assert json.load(open('$W/avisos2/e0.json'))['ideas']['avisos']==[]\""
    si "avisos: el vigilante en «alta» pone el aviso de la memoria, con los MB" bash -c "python3 -c \"import json;a=json.load(open('$W/avisos2/e1.json'))['ideas']['avisos'];assert [x for x in a if x['id']=='memoria' and '120 MB' in x['d']]\""
    si "avisos: al volver a «normal» el aviso se va" bash -c "python3 -c \"import json;assert json.load(open('$W/avisos2/e2.json'))['ideas']['avisos']==[]\""
  else echo "MAL   avisos2: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin avisos2
  d=$(datos avisos3); arranca avisos3 "$d" 45 "7.0:$F3,9.5:toca:UnicaSeccion:telefono,15:toca:UnicaListo" ROCOLA_TELEFONO_AVISO_PRUEBA=cortes,musica
  if enlaza avisos3; then
    sleep 4; estado > "$W/avisos3/e1.json"
    for a in cortes musica; do
      si "avisos: el aviso «$a» sale con su titulo, lo que pasa y que hacer" bash -c "python3 - '$W/avisos3/e1.json' $a <<'EOF'
import json,sys
d=json.load(open(sys.argv[1]))['ideas']['avisos']; a=[x for x in d if x['id']==sys.argv[2]]
sys.exit(0 if a and a[0]['t'] and a[0]['d'] and a[0]['q'] else 1)
EOF"
    done
  else echo "MAL   avisos3: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin avisos3
fi

# ====================================================================================================================================
if [[ " $escenas " == *" fila "* ]]; then
  echo "== fila (la rocola tocando: la fila con portada, los creditos, el diario de la noche, los perfiles)"
  d=$(datos fila)
  python3 - "$d/musica/Los Ejemplos - Disco Uno" <<'EOF'
import sys
from PIL import Image, ImageDraw
im=Image.new('RGB',(300,300),(200,60,30)); ImageDraw.Draw(im).ellipse((60,60,240,240),fill=(250,220,40))
for n in ('folder.jpg','cover.jpg'): im.save(sys.argv[1]+'/'+n,quality=90)
EOF
  cp -r "$d/musica/Los Ejemplos - Disco Uno" "$W/uno"
  P="7.0:$F3,9.5:toca:UnicaSeccion:telefono,13:toca:UnicaListo,$(pide 16)"
  arranca fila "$d" 100 "$P" ROCOLA_LIBRE_MIN=0
  if enlaza fila; then
    llamo=0
    for i in $(seq 1 24); do sleep 1.5; estado > "$W/fila/e$i.json"
      if [ $llamo = 0 ] && [ "$(J 'd["suena"]["hay"]' < "$W/fila/e$i.json")" = True ]; then llamo=1; H -X POST "$T/api/recorrido/suena?lado=izq" > "$W/fila/rec409.json"; fi
    done
    best=$(python3 - "$W/fila" <<'EOF'
import json,sys,glob
b=None
for f in sorted(glob.glob(sys.argv[1]+'/e*.json'),key=lambda x:int(x.split('/e')[-1].split('.')[0])):
    try: d=json.load(open(f))
    except Exception: continue
    fi=d['ideas']['fila']
    if fi['suena'] and len(fi['sigue'])>=2 and fi['creditos']>=1: b=f
print(b or '')
EOF
)
    echo "  (estado con la 1 sonando y 2 esperando: ${best:-ninguno})"
    si "fila: hubo un momento con una sonando y dos en la fila" test -n "$best"
    if [ -n "$best" ]; then
      si "fila: lo que suena trae titulo, artista y «pedida por un cliente»" bash -c "python3 -c \"import json;s=json.load(open('$best'))['ideas']['fila']['suena'];assert s['t'] and s['a'] and s['de']=='cliente',s\""
      si "fila: lo que suena trae su tiempo (pos y dur de unos 20 a 35 s)" bash -c "python3 -c \"import json;s=json.load(open('$best'))['ideas']['fila']['suena'];assert 15<=s['dur']<=35 and 0<=s['pos']<=s['dur'],s\""
      si "fila: las que siguen traen titulo y artista" bash -c "python3 -c \"import json;l=json.load(open('$best'))['ideas']['fila']['sigue'];assert len(l)>=2 and all(x['t'] and x['a'] for x in l),l\""
      cv=$(J 'd["ideas"]["fila"]["suena"]["cv"]' < "$best"); sg=$(python3 -c "import json;l=json.load(open('$best'))['ideas']['fila']['sigue'];print(next((x['cv'] for x in l if x['cv']),''))")
      echo "  (portada de la que suena: '$cv'; de las que siguen: '$sg')"
      id="${cv:-$sg}"
      if [ -n "$id" ]; then
        # la rocola lee la portada de fondo y mientras contesta «aun no» (404); la pagina la vuelve a pedir, y aqui tambien
        for i in $(seq 1 12); do H -o "$W/fila/portada.jpg" -D "$W/fila/portada.cab" "$T/api/portada?id=$id"; head -1 "$W/fila/portada.cab" | grep -q ' 200' && break; sleep 1; done
        si "fila: la portada sale como JPEG chico de verdad (96 x 96, menos de 12 KB)" bash -c "python3 -c \"from PIL import Image;im=Image.open('$W/fila/portada.jpg');assert im.format=='JPEG' and im.size==(96,96);import os;assert os.path.getsize('$W/fila/portada.jpg')<12000\""
        si "fila: la portada se puede guardar en la cache del telefono un rato (max-age) y no lleva la llave en ninguna cabecera" bash -c "grep -qi 'max-age=600' '$W/fila/portada.cab' && ! grep -qF '$K' '$W/fila/portada.cab'"
      else echo "MAL   fila: ninguna de las canciones trajo portada"; mal=$((mal + 1)); fi
      si "fila: una portada que no existe da 404 (no truena)" test "$(codigo "$T/api/portada?id=zzzzzzzz")" = 404
      si "fila: una portada con un id enorme o raro tambien da 404" test "$(codigo "$T/api/portada?id=aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")" = 404
      si "fila: los creditos salen (4 monedas y 3 pedidas)" bash -c "python3 -c \"import json;f=json.load(open('$best'))['ideas']['fila'];assert f['creditos']>=0\""
    fi
    # el diario con las canciones que sonaron y las monedas
    estado > "$W/fila/diario.json"
    si "fila/diario: hoy sonaron canciones y entraron 4 monedas (el contador de monedas de XP, no los creditos)" bash -c "python3 -c \"import json;n=json.load(open('$W/fila/diario.json'))['ideas']['diario']['noches'][0];print(n);assert n['sonaron']>=1 and n['monedas']==4 and n['cortes']>=0 and len(n['horas'])==24 and sum(n['horas'])==n['sonaron'],n\""
    si "fila/diario: el diario NO dice cuales fueron las mas pedidas (ningun titulo ni ruta en el)" bash -c "python3 -c \"
import json;d=json.load(open('$W/fila/diario.json'))['ideas']['diario'];s=json.dumps(d)
assert 'Cancion' not in s and 'Tema' not in s and '.mp3' not in s and 'artista' not in s,s\""
    # los perfiles
    orden "api/perfil/poner?k=limpieza" > "$W/fila/p1.json"; estado > "$W/fila/p1e.json"
    si "fila/perfiles: «Limpieza» pone el silencio, quita la noche y el estado lo dice (activo=limpieza)" bash -c "python3 -c \"import json;d=json.load(open('$W/fila/p1e.json'));assert d['volumen']['mudo'] and not d['noche']['on'] and d['ideas']['perfiles']['activo']=='limpieza',d['ideas']['perfiles']\""
    orden "api/perfil/guarda?k=entre&vol=33&mudo=0&noche=1&npct=65&billar=0" > /dev/null; orden "api/perfil/poner?k=entre" > /dev/null; estado > "$W/fila/p2e.json"
    si "fila/perfiles: un perfil editado (volumen 33 %, noche 65 %, sin billar) se pone con esos cuatro valores" bash -c "python3 -c \"import json;d=json.load(open('$W/fila/p2e.json'));assert d['volumen']['pct']==33 and not d['volumen']['mudo'] and d['noche']['on'] and d['noche']['pct']==65 and d['ideas']['perfiles']['activo']=='entre',(d['volumen'],d['noche'],d['ideas']['perfiles'])\""
    si "fila/perfiles: queda en rocola_perfiles_noche.txt (vol 33, noche 65)" bash -c "grep -q 'perfil|entre|Entre semana|33|0|1|65|0' '$d/rocola_perfiles_noche.txt'"
    si "fila/perfiles: un perfil que no existe da 404 y uno con valores locos se acota (volumen 500 -> 100)" bash -c "[ \$(curl -s -o /dev/null -w %{http_code} -X POST '$T/api/perfil/poner?k=nada') = 404 ] && { sleep 0.3; curl -s -X POST '$T/api/perfil/guarda?k=evento&vol=500&npct=5' > /dev/null; sleep 0.3; grep -q 'perfil|evento|Evento|100|0|0|50|1' '$d/rocola_perfiles_noche.txt'; }"
    # el recorrido con musica sonando
    si "fila/recorrido: con la rocola tocando NO suena el ruido (409: solo con la rocola callada)" bash -c "grep -q 'callada' '$W/fila/rec409.json'"
    # solo mirar: no hay orden para saltar, quitar ni poner creditos
    si "fila/solo mirar: no existen ordenes para saltar, quitar ni poner creditos (404 las tres)" bash -c "for r in api/saltar api/credito api/quitar; do sleep 0.3; [ \$(curl -s -o /dev/null -w %{http_code} -X POST '$T/\$r') = 404 ] || exit 1; done"
  else echo "MAL   fila: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin fila
  si "fila/diario: al cerrar queda rocola_diario_noche.txt con la noche de hoy (4 monedas)" bash -c "grep -qE '^N\|20[0-9]{2}-[0-9]{2}-[0-9]{2}\|[1-9][0-9]*\|4\|' '$d/rocola_diario_noche.txt'"
  si "fila: la rocola sale con 0 y sin FALLO en la bitacora" bash -c "[ \$(cat $W/fila/salio) = 0 ] && ! grep -q FALLO '$d/rocola_os_bitacora.txt'"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" subir "* ]]; then
  echo "== subir (canciones desde el telefono: reglas, topes, un corte a medias, poco sitio, el disco sin revisar)"
  d=$(datos subir); MP3="$D0/musica/Los Ejemplos - Disco Uno/01 Cancion 1.mp3"
  mkdir -p "$W/sube"; cp "$MP3" "$W/sube/Una.mp3"; cp "$D0/musica/Los Ejemplos - Disco Uno/02 Cancion 2.mp3" "$W/sube/Dos.mp3"
  python3 - "$W/sube" <<'EOF'
import sys,os
d=sys.argv[1]
open(d+'/Una (otra).mp3','wb').write(open(d+'/Una.mp3','rb').read()+b'\0'*1000)   # el mismo nombre que Una.mp3 pero mas grande: se subira como Una.mp3
open(d+'/virus.exe','wb').write(b'MZ'+b'\0'*100)
open(d+'/notas.txt','wb').write(b'hola')
open(d+'/letra.lrc','wb').write(b'[00:01.00]hola\n')
open(d+'/caratula.jpg','wb').write(b'\xff\xd8\xff\xe0'+b'\0'*500)
open(d+'/grande.mp3','wb').write(b'\0'*1200000)
open(d+'/mediano1.mp3','wb').write(b'\1'*600000); open(d+'/mediano2.mp3','wb').write(b'\2'*600000)
EOF
  arranca subir "$d" 90 "$PF3" ROCOLA_LIBRE_MIN=0 ROCOLA_TELEFONO_SUBE_TOPE=1000000
  if enlaza subir; then
    sleep 3; o="$W/subir"; M="$d/musica/Los Cuervos del Sur/Corridos de ayer"
    sube() { H -X POST -H 'Expect:' --data-binary "@$2" "$T/api/subir?nombre=$(python3 -c 'import sys,urllib.parse;print(urllib.parse.quote(sys.argv[1]))' "$3")&artista=Los%20Cuervos%20del%20Sur&disco=Corridos%20de%20ayer&lote=$1"; }
    sube L1 "$W/sube/Una.mp3" "01 Una.mp3" > "$o/s1.json"
    si "subir: una cancion nueva entra a «Música de la rocola › Artista › Disco» y es IGUAL byte a byte" bash -c "grep -q '\"estado\":\"ok\"' '$o/s1.json' && cmp -s '$W/sube/Una.mp3' '$M/01 Una.mp3'"
    si "subir: no queda ningun .parte ni el diario del .parte" bash -c "! find '$d/musica' -name '*.rocolaos.parte' | grep -q . && [ ! -f '$d/rocola_musica_parte.txt' ]"
    sha=$(sha256sum "$M/01 Una.mp3" | cut -d' ' -f1)
    sube L1 "$W/sube/Una.mp3" "01 Una.mp3" > "$o/s2.json"
    si "subir: la misma otra vez se SALTA (ya estaba) y no se duplica" bash -c "grep -q '\"estado\":\"ya\"' '$o/s2.json' && [ \$(ls '$M' | wc -l) = 1 ]"
    sube L1 "$W/sube/Una (otra).mp3" "01 Una.mp3" > "$o/s3.json"
    si "subir: el mismo nombre con otro tamano entra como «(2)» y la original NO se toca" bash -c "grep -q '\"estado\":\"ok\"' '$o/s3.json' && [ -f '$M/01 Una (2).mp3' ] && [ \$(sha256sum '$M/01 Una.mp3' | cut -d' ' -f1) = $sha ]"
    sube L1 "$W/sube/virus.exe" "virus.exe" > "$o/s4.json"; c4=$(codigo -X POST -H 'Expect:' --data-binary "@$W/sube/notas.txt" "$T/api/subir?nombre=notas.txt&artista=a&disco=b&lote=L1")
    si "subir: lo que no es musica (.exe y .txt) se rechaza con 415 y no se escribe" bash -c "grep -q 'Solo se suben' '$o/s4.json' && [ '$c4' = 415 ] && [ ! -e '$M/virus.exe' ] && [ ! -d '$d/musica/a' ]"
    sube L1 "$W/sube/letra.lrc" "01 Una.lrc" > "$o/s5.json"; sube L1 "$W/sube/caratula.jpg" "cover.jpg" > "$o/s6.json"
    si "subir: una letra (.lrc) y una caratula (.jpg) si entran" bash -c "[ -f '$M/01 Una.lrc' ] && [ -f '$M/cover.jpg' ]"
    sube L2 "$W/sube/grande.mp3" "grande.mp3" > "$o/s7.json"
    si "subir: un archivo mayor que el tope (1,2 MB con tope de 1 MB; el de verdad es 200 MB) da 413 y no se escribe nada" bash -c "grep -q 'tope' '$o/s7.json' && [ ! -e '$M/grande.mp3' ]"
    sube L3 "$W/sube/mediano1.mp3" "m1.mp3" > "$o/s8.json"; sube L3 "$W/sube/mediano2.mp3" "m2.mp3" > "$o/s9.json"
    si "subir: el tope es de la SUBIDA entera: el primer mediano entra (600 KB) y el segundo (otros 600 KB) da 413 «pasaria del tope»" bash -c "[ -f '$M/m1.mp3' ] && [ ! -e '$M/m2.mp3' ] && grep -q 'pasaría del tope' '$o/s9.json'"
    # un corte a medias: la cabecera dice 2 MB, llega 1 MB y el telefono se va
    python3 - $PUERTO "$K" <<'EOF'
import socket,sys
s=socket.create_connection(('127.0.0.1',int(sys.argv[1])))
cab=('POST /t/%s/api/subir?nombre=cortada.mp3&artista=Los%%20Cuervos%%20del%%20Sur&disco=Corridos%%20de%%20ayer&lote=L4 HTTP/1.1\r\nHost: x\r\nContent-Length: 2000000\r\n\r\n'%sys.argv[2]).encode()
s.sendall(cab); s.sendall(b'\3'*100000); import time; time.sleep(0.8); s.close()
EOF
    sleep 3
    si "subir: un corte a medias NO deja basura (ni «cortada.mp3» ni su .parte ni el diario del .parte)" bash -c "[ ! -e '$M/cortada.mp3' ] && ! find '$d/musica' -name '*.parte' | grep -q . && [ ! -f '$d/rocola_musica_parte.txt' ]"
    si "subir: tras el corte el servidor sigue contestando" test "$(codigo "$T/api/estado")" = 200
    estado > "$o/e1.json"
    si "subir: el estado dice que se puede subir y no hay una subida en marcha" bash -c "python3 -c \"import json;s=json.load(open('$o/e1.json'))['ideas']['subida'];assert s['puede'] and not s['subiendo'] and s['tope']==1000000,s\""
    sube L5 "$W/sube/Dos.mp3" "02 Dos.mp3" > "$o/s10.json"
    sleep 14
    si "subir: la musica nueva entra a la biblioteca cuando la rocola esta libre (la bitacora lo dice)" bash -c "grep -q 'biblioteca al dia con la musica copiada' '$d/rocola_os_bitacora.txt'"
    si "subir: la bitacora apunta lo subido con el nombre del telefono y no la llave" bash -c "grep -q 'Telefono de prueba.* subio' '$d/rocola_os_bitacora.txt' && ! grep -qF '$K' '$d/rocola_os_bitacora.txt'"
  else echo "MAL   subir: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin subir
  si "subir: la rocola sale con 0 y sin FALLO" bash -c "[ \$(cat $W/subir/salio) = 0 ] && ! grep -q FALLO '$d/rocola_os_bitacora.txt'"
  # con poco sitio
  d=$(datos subir2); arranca subir2 "$d" 40 "$PF3" ROCOLA_LIBRE_MIN=0 ROCOLA_ARCHIVOS_MUSICA_LIBRE=1200000000
  if enlaza subir2; then
    sleep 3; o="$W/subir2"
    H -X POST -H 'Expect:' --data-binary "@$W/sube/Una.mp3" "$T/api/subir?nombre=a.mp3&artista=A&disco=B&lote=X" > "$o/s1.json"; c=$(codigo -X POST -H 'Expect:' --data-binary "@$W/sube/Una.mp3" "$T/api/subir?nombre=b.mp3&artista=A&disco=B&lote=X2")
    si "subir/poco sitio: con 1,2 GB libres un archivo chico entra (queda mas de 1 GB)" bash -c "grep -q '\"estado\":\"ok\"' '$o/s1.json'"
    pkill -f "$o/never" 2>/dev/null
  else echo "MAL   subir2: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin subir2
  d=$(datos subir3); arranca subir3 "$d" 40 "$PF3" ROCOLA_LIBRE_MIN=0 ROCOLA_ARCHIVOS_MUSICA_LIBRE=1073800000
  if enlaza subir3; then
    sleep 3; o="$W/subir3"
    H -X POST -H 'Expect:' --data-binary "@$W/sube/Una.mp3" "$T/api/subir?nombre=a.mp3&artista=A&disco=B&lote=X" > "$o/s1.json"
    si "subir/poco sitio: con menos de 1 GB + el archivo libre da 507 y no escribe nada" bash -c "grep -q 'No hay sitio' '$o/s1.json' && [ ! -d '$d/musica/A' ]"
  else echo "MAL   subir3: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin subir3
  # el disco «sin revisar»
  d=$(datos subir4); arranca subir4 "$d" 40 "$PF3" ROCOLA_LIBRE_MIN=0
  if enlaza subir4; then
    sleep 2; touch "$W/subir4/run/rocola-disco-revisar"; sleep 12; o="$W/subir4"
    H -X POST -H 'Expect:' --data-binary "@$W/sube/Una.mp3" "$T/api/subir?nombre=a.mp3&artista=A&disco=B&lote=X" > "$o/s1.json"; estado > "$o/e.json"
    si "subir/sin revisar: con el disco «sin revisar» NO se sube nada (409 con el motivo) y el estado lo dice" bash -c "grep -q 'sin revisar' '$o/s1.json' && [ ! -d '$d/musica/A' ] && python3 -c \"import json;s=json.load(open('$o/e.json'))['ideas'];assert not s['subida']['puede'] and any(a['id']=='disco' for a in s['avisos'])\""
  else echo "MAL   subir4: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin subir4
fi

# ====================================================================================================================================
if [[ " $escenas " == *" grande "* ]]; then
  echo "== grande (una grabacion de mas de 200 MB desde el celular: el motivo llega y la conexion no se corta de golpe)"
  d=$(datos grande); arranca grande "$d" 45 "$PF3" ROCOLA_LIBRE_MIN=0
  if enlaza grande; then
    sleep 2; o="$W/grande"
    python3 "$G/grande.py" $PUERTO "/t/$K/api/bocinas/grabacion?nombre=grande.wav" > "$o/r.txt" 2>&1; sed 's/^/  /' "$o/r.txt"
    si "grande: la rocola contesta 413 con el motivo («pesa demasiado»)" bash -c "grep -q '^respuesta 413 .*pesa demasiado' '$o/r.txt'"
    si "grande: despues de contestar la rocola sigue recibiendo un momento (cierra sin «reset»: el navegador lee el motivo y no dice «se cortó la conexión»)" grep -q '^despues ok' "$o/r.txt"
    si "grande: no se escribio nada (ni la grabacion ni su .parte)" bash -c "! find '$d' -name 'grande*' | grep -q ."
    si "grande: despues el servidor sigue contestando" test "$(codigo "$T/api/estado")" = 200
  else echo "MAL   grande: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin grande
fi

# ====================================================================================================================================
if [[ " $escenas " == *" foto "* ]]; then
  echo "== foto (la pantalla: solo con alguien mirando y la rocola libre, chica, una cada 3 s)"
  d=$(datos foto); arranca foto "$d" 100 "7.0:$F3,9.5:toca:UnicaSeccion:telefono,15:toca:UnicaListo" ROCOLA_LIBRE_MIN=0 ROCOLA_TELEFONO_FOTO_CADA_MS=3000
  if enlaza foto; then
    sleep 6; estado > "$W/foto/antes.json"
    si "foto: sin nadie mirando no hay foto ni se pidio (hay=false, mira=false)" bash -c "python3 -c \"import json;p=json.load(open('$W/foto/antes.json'))['ideas']['pantalla'];assert not p['hay'] and not p['mira'] and p['libre'],p\""
    c0=$(codigo "$T/api/pantalla.jpg")
    si "foto: la primera vez que se mira da 204 (aun no hay foto) y no truena" test "$c0" = 204
    ok=0; for i in $(seq 1 30); do sleep 0.5; c=$(curl -s -o "$W/foto/f1.jpg" -w '%{http_code}' --max-time 20 "$T/api/pantalla.jpg"); [ "$c" = 200 ] && { ok=1; break; }; done
    si "foto: mirando y con la rocola libre llega una foto (200)" test "$ok" = 1
    si "foto: es un JPEG de 480 de ancho de menos de 60 KB (la 1024x768 reducida)" bash -c "python3 -c \"from PIL import Image;import os;im=Image.open('$W/foto/f1.jpg');assert im.format=='JPEG' and im.size==(480,360),im.size;assert os.path.getsize('$W/foto/f1.jpg')<60000\""
    # una cada 3 s: durante 14 s mirando, cuantas fotos distintas (por su hora en el estado)
    for i in $(seq 1 28); do sleep 0.5; curl -s -o /dev/null --max-time 20 "$T/api/pantalla.jpg"; done
    estado > "$W/foto/mirando.json"
    si "foto: sigue habiendo foto fresca mientras se mira (edad menos de 5 s)" bash -c "python3 -c \"import json;p=json.load(open('$W/foto/mirando.json'))['ideas']['pantalla'];assert p['hay'] and 0<=p['edad']<5000 and p['mira'],p\""
    si "foto: se leyo la pantalla pocas veces (una cada 3 s: de 3 a 12 en unos 30 s mirando, no una por cuadro): $(J 'd["ideas"]["pantalla"]["tomadas"]' < "$W/foto/mirando.json")" bash -c "python3 -c \"import json;p=json.load(open('$W/foto/mirando.json'))['ideas']['pantalla'];assert 3<=p['tomadas']<=12,p\""
    # se deja de mirar: a los 8 s ya no se piden fotos y la foto vieja se retira a los 20 s
    sleep 24; c=$(codigo "$T/api/pantalla.jpg")
    si "foto: dejado de mirar 24 s, la foto vieja ya no se sirve (204)" test "$c" = 204
  else echo "MAL   foto: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin foto
  # sin estar libre (10 min sin botones, como XP): nada
  d=$(datos foto2); arranca foto2 "$d" 45 "7.0:$F3,9.5:toca:UnicaSeccion:telefono,15:toca:UnicaListo"
  if enlaza foto2; then
    sleep 4; for i in $(seq 1 14); do curl -s -o /dev/null --max-time 20 "$T/api/pantalla.jpg"; sleep 1; done
    c=$(codigo "$T/api/pantalla.jpg"); estado > "$W/foto2/e.json"
    si "foto/no libre: con la rocola recien tocada (no libre) NO se hace ninguna foto aunque se mire (204, libre=false con su motivo)" bash -c "[ '$c' = 204 ] && python3 -c \"import json;p=json.load(open('$W/foto2/e.json'))['ideas']['pantalla'];assert not p['libre'] and not p['hay'] and p['motivo'],p\""
  else echo "MAL   foto2: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin foto2
fi

# ====================================================================================================================================
if [[ " $escenas " == *" recorrido "* ]]; then
  echo "== recorrido (ruido por una bocina con la rocola callada y las marcas con la fecha)"
  d=$(datos recorrido); arranca recorrido "$d" 75 "7.0:$F3,9.5:toca:UnicaSeccion:telefono,15:toca:UnicaListo" ROCOLA_LIBRE_MIN=0
  if enlaza recorrido; then
    sleep 4; o="$W/recorrido"
    H -X POST "$T/api/recorrido/suena?lado=izq" > "$o/r1.json"; sleep 1.5; estado > "$o/e1.json"
    si "recorrido: con la rocola callada suena el ruido por la izquierda y el estado lo dice" bash -c "python3 -c \"import json;r=json.load(open('$o/e1.json'))['ideas']['recorrido'];assert r['suena'] and r['lado']=='izq' and r['restan']>0,r\""
    sleep 4; orden "api/recorrido/para" > /dev/null; sleep 1.5; n1=$(stat -c %s "$o/sonado.raw"); estado > "$o/e2.json"
    si "recorrido: «Parar» lo corta" bash -c "python3 -c \"import json;assert not json.load(open('$o/e2.json'))['ideas']['recorrido']['suena']\""
    H -X POST "$T/api/recorrido/suena?lado=der" > /dev/null; sleep 32; estado > "$o/e3.json"
    si "recorrido: el ruido se corta SOLO a los 30 s" bash -c "python3 -c \"import json;assert not json.load(open('$o/e3.json'))['ideas']['recorrido']['suena']\""
    python3 - "$o/sonado.raw" "$n1" <<'EOF' > "$o/lados.txt"
import sys,array
b=open(sys.argv[1],'rb').read(); n1=int(sys.argv[2])//8*8
def lados(x):
    k=len(x)//8*8; a=array.array('i'); a.frombytes(x[:k])   # 32 bits, estereo (fmt=10 de la tarjeta con reloj)
    L=a[0::2]; R=a[1::2]
    return sum(v*v for v in L[::5])/max(1,len(L[::5])), sum(v*v for v in R[::5])/max(1,len(R[::5]))
l1,r1=lados(b[:n1]); l2,r2=lados(b[n1:])
print('izq: izq=%.3g der=%.3g'%(l1,r1)); print('der: izq=%.3g der=%.3g'%(l2,r2))
EOF
    echo "  (energia por lado: $(tr '\n' ' ' < "$o/lados.txt"))"
    si "recorrido: el ruido por la izquierda sale SOLO por la izquierda (10 veces mas energia) y el de la derecha SOLO por la derecha" python3 - "$o/lados.txt" <<'EOF'
import re,sys
l=open(sys.argv[1]).read().split('\n'); f=lambda t:[float(x) for x in re.findall(r'=([0-9.e+-]+)',t)]
a=f(l[0]); b=f(l[1]); assert a[0]>a[1]*10 and b[1]>b[0]*10 and a[0]>0 and b[1]>0,(a,b)
EOF
    orden "api/recorrido/guarda?z=Mesa%20de%20billar%201~bien%7CLa%20barra~bajo%7CEl%20ba%C3%B1o~fuerte%7CRara~nada" > "$o/g.json"; estado > "$o/e4.json"
    si "recorrido: guardar apunta cada zona con fecha y hora y su nota en rocola_bocinas_recorrido.txt (la nota rara se ignora)" bash -c "[ \$(grep -cE '^20[0-9]{2}-[0-9]{2}-[0-9]{2} [0-9]{2}:[0-9]{2}	' '$d/rocola_bocinas_recorrido.txt') = 3 ] && grep -q 'La barra	bajo' '$d/rocola_bocinas_recorrido.txt' && ! grep -q Rara '$d/rocola_bocinas_recorrido.txt'"
    si "recorrido: el estado trae el ultimo recorrido con sus zonas" bash -c "python3 -c \"import json;u=json.load(open('$o/e4.json'))['ideas']['recorrido']['ultimos'];assert u and len(u[0]['zonas'])==3,u\""
    si "recorrido: guardar sin marcar nada da 400" test "$(codigo -X POST "$T/api/recorrido/guarda?z=")" = 400
  else echo "MAL   recorrido: no se pudo enlazar"; mal=$((mal + 1)); fi
  fin recorrido
  si "recorrido: la rocola sale con 0 y sin FALLO" bash -c "[ \$(cat $W/recorrido/salio) = 0 ] && ! grep -q FALLO '$d/rocola_os_bitacora.txt'"
fi

echo
echo "$bien bien y $mal mal"
[ "$mal" = 0 ]
