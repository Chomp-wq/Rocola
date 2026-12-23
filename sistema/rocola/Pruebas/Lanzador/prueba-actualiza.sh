#!/bin/bash
# LA PRUEBA DE rocola-actualiza CON SU ESTADO Y SUS ORDENES (4-12-2026, la seccion «Actualizaciones» de Ctrl+F3): usr/bin/rocola-actualiza con el
# BusyBox de esta maquina («busybox ash»; sin bashismos ni stat en el guion), el curl y el jq de aqui y un GitHub de mentira (gh_falso.py, con su modo
# «lento» para ver el progreso moverse). Ordenes: mirar (sin bajar), bajar (con progreso), detener (a medias, sin restos y sin marcar la version como
# mala), la de siempre (con «Actualizarse sola» apagado MIRA pero no baja) y el error sin red. Todo corre en un espacio de procesos y de montajes
# aparte (unshare -p -m): no hay reboot, killall ni cambio de hora en nada de esto, y lo que quede vivo muere con la prueba.
#   bash prueba-actualiza.sh
if [ -z "${ACT_NS:-}" ]; then ACT_NS=1 exec unshare -p -m -f --mount-proc bash "$0" "$@"; fi
set -u
G=$(cd "$(dirname "$0")" && pwd); SIS=$(cd "$G/../../.." && pwd)
ACT="$SIS/board/rocola/rootfs_overlay/usr/bin/rocola-actualiza"
W=$(mktemp -d /tmp/prueba-actualiza.XXXXXX); trap 'rm -rf "$W"' EXIT
mkdir -p "$W/gh/assets" "$W/run" "$W/datos" "$W/disco/rocola-os/a" "$W/disco/rocola-os/b"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
python3 "$G/gh_falso.py" "$W/gh" "$W/puerto" & PID=$!
for i in $(seq 1 50); do [ -s "$W/puerto" ] && break; sleep 0.1; done
API=http://127.0.0.1:$(cat "$W/puerto")
# el sistema nuevo: una imagen de 3 MB (de relleno al azar, comprimida), el nucleo y el initrd, y sus sumas
head -c 3000000 /dev/urandom | gzip > "$W/gh/assets/201"; echo nucleo > "$W/gh/assets/202"; echo initrd > "$W/gh/assets/203"
( cd "$W/gh/assets" && cp 201 sistema.img.gz && cp 202 bzImage && cp 203 initrd.gz && sha256sum sistema.img.gz bzImage initrd.gz > 204 && rm sistema.img.gz bzImage initrd.gz )
T1=$(wc -c < "$W/gh/assets/201"); T2=$(wc -c < "$W/gh/assets/202"); T3=$(wc -c < "$W/gh/assets/203"); T4=$(wc -c < "$W/gh/assets/204")
publica() {   # publica N (el sistema N con esos archivos y su tamano) o «nada»
	if [ "$1" = nada ]; then echo '[]' > "$W/gh/releases.json"; return; fi
	cat > "$W/gh/releases.json" <<EOF
[{"tag_name":"programa-99","draft":false,"assets":[]},
 {"tag_name":"sistema-$1","draft":false,"assets":[{"name":"sistema.img.gz","id":201,"size":$T1},{"name":"bzImage","id":202,"size":$T2},{"name":"initrd.gz","id":203,"size":$T3},{"name":"sha256.txt","id":204,"size":$T4}]}]
EOF
}
echo 'set rocola_slot=a
set rocola_otro=b' > "$W/disco/rocola-os/arranque.cfg"
export ROCOLA_API="$API" ROCOLA_SIN_HORA=1 ROCOLA_RUN="$W/run" ROCOLA_DATOS="$W/datos" ROCOLA_DISCO="$W/disco" ROCOLA_SISTEMA_VERSION="$W/version"
export ROCOLA_XP_BIN="$W/no-hay/rocola-xp"
export ROCOLA_LOOP=/dev/null ROCOLA_CMDLINE="$W/cmdline"   # (la 59: que copia corre; nada de las imagenes montadas en esta maquina)
export ROCOLA_ACT_MEM_MB=0   # (53, Y3: lo de antes se prueba sin el freno de la memoria; el freno, abajo)
echo 7 > "$W/version"
act() { busybox ash "$ACT" "$@" > "$W/sale" 2>&1; echo $? > "$W/rc"; }
campo() { sed -n "s/^$1=//p" "$W/run/rocola-actualiza-estado" | head -1; }
limpia() { rm -rf "$W/run/"* "$W/disco/rocola-os/a/"* "$W/disco/rocola-os/b/"* "$W/disco/rocola-os/probando" "$W/disco/rocola-os/sistema-malas" "$W/disco/rocola-os/sistema.txt" "$W/datos/rocola_config.txt" "$W/gh/api.log" "$W/gh/lento"
	printf 'set rocola_slot=a\nset rocola_otro=b\n' > "$W/disco/rocola-os/arranque.cfg"; : > "$W/gh/api.log"; echo 7 > "$W/version"; }
bajo() { grep -c 'releases/assets/' "$W/gh/api.log"; }
espera() { local t=$1; shift; for i in $(seq 1 $((t * 10))); do "$@" && return 0; sleep 0.1; done; return 1; }

si "sh -n (BusyBox ash) del guion" busybox ash -n "$ACT"
si "sin stat ni bashismos ([[ ]], local, arreglos)" bash -c "! grep -nE '^[^#]*\\bstat\\b|\\[\\[ |^[[:space:]]*local |\\\$\\{[a-z]+\\[' '$ACT'"
si "no escribe el nombre de nadie en la linea de ordenes: solo mirar, bajar y detener" bash -c "busybox ash '$ACT' basura >/dev/null 2>&1; [ \$? = 2 ]"

echo "== mirar: pregunta a GitHub sin bajar nada"
limpia; publica 8
act mirar
si "hay una nueva: fase=hay_nueva, corre=7, ultima=8" bash -c "[ '$(campo fase)' = hay_nueva ] && [ '$(campo corre)' = 7 ] && [ '$(campo ultima)' = 8 ]"
si "no bajo ningun archivo (ni asset)" bash -c "[ $(bajo) = 0 ]"
si "la frase de siempre sigue en /run/rocola-actualiza.txt" bash -c "sed 's/^[0-9:]* //' '$W/run/rocola-actualiza.txt' | grep -q 'sistema 8 nuevo (sin bajar)'"
si "el estado se escribio de una pieza (ningun temporal) y trae la hora de /proc/uptime" bash -c "[ ! -e '$W/run/rocola-actualiza-estado.n' ] && [ -n '$(campo t)' ] && [ -n '$(campo hora)' ]"
publica 7
act mirar
si "sin nada mas nuevo: fase=al_dia, ultima=7" bash -c "[ '$(campo fase)' = al_dia ] && [ '$(campo ultima)' = 7 ]"
publica nada
act mirar
si "sin versiones publicadas: al dia (ultima = la que corre)" bash -c "[ '$(campo fase)' = al_dia ] && [ '$(campo ultima)' = 7 ]"

echo "== sin red: el error en palabras sencillas y lo ultimo que se supo se queda"
publica 8; act mirar
sv=$ROCOLA_API; ROCOLA_API=http://127.0.0.1:9; act mirar; ROCOLA_API=$sv
si "fase=error, sin internet, y ultima sigue siendo 8 (lo ultimo que se supo)" bash -c "[ '$(campo fase)' = error ] && grep -q '^error=No hay internet' '$W/run/rocola-actualiza-estado' && [ '$(campo ultima)' = 8 ]"

echo "== bajar con progreso (GitHub lento: unos 400 KB/s)"
limpia; publica 8; echo 400000 > "$W/gh/lento"
busybox ash "$ACT" bajar > "$W/sale" 2>&1 &
BAJA=$!
vio_bajando=; mono=1; ant=-1; vio_total=
espera 20 bash -c "grep -q '^fase=bajando' '$W/run/rocola-actualiza-estado' 2>/dev/null && [ \"\$(sed -n 's/^bytes=//p' '$W/run/rocola-actualiza-estado')\" -gt 0 ]"
for i in $(seq 1 60); do
	f=$(campo fase); b=$(campo bytes); t=$(campo total)
	[ "$f" = bajando ] && [ "${b:-0}" -gt 0 ] && [ "${b:-0}" -lt "${t:-0}" ] && [ "$(campo archivo)" = sistema.img.gz ] && vio_bajando=1
	[ "${b:-0}" -lt "$ant" ] && [ "$f" = bajando ] && [ "$(campo archivo)" = sistema.img.gz ] && mono=
	[ "$f" = bajando ] && ant=${b:-0}; [ "$t" = "$T1" ] && vio_total=1
	[ "$f" != bajando ] && [ -n "$vio_bajando" ] && break
	sleep 0.3
done
si "mientras baja: fase=bajando, archivo=sistema.img.gz, bytes entre 0 y el total (lo que midio GitHub: $T1)" bash -c "[ -n '$vio_bajando' ] && [ -n '$vio_total' ]"
si "los bytes solo suben" bash -c "[ -n '$mono' ]"
wait $BAJA
si "al acabar: fase=lista, ultima=8 y el sistema en la otra copia (b)" bash -c "[ '$(campo fase)' = lista ] && [ '$(campo ultima)' = 8 ] && [ -s '$W/disco/rocola-os/b/sistema.img' ] && [ \"\$(cat '$W/disco/rocola-os/b/version')\" = 8 ]"
si "la imagen es la que se bajo (descomprimida: 3000000 bytes)" bash -c "[ \$(wc -c < '$W/disco/rocola-os/b/sistema.img') = 3000000 ]"
si "arranque.cfg apunta a b y queda probando=0 (como siempre)" bash -c "grep -q 'rocola_slot=b' '$W/disco/rocola-os/arranque.cfg' && [ \"\$(cat '$W/disco/rocola-os/probando')\" = 0 ]"
si "deja /run/rocola-reinicio-sistema con el 8" bash -c "[ \"\$(cat '$W/run/rocola-reinicio-sistema')\" = 8 ]"
si "la frase de siempre: «sistema 8 listo (entra al siguiente encendido)»" bash -c "sed 's/^[0-9:]* //' '$W/run/rocola-actualiza.txt' | grep -q 'sistema 8 listo (entra al siguiente encendido)'"
si "sin restos: la carpeta de descarga y el cerrojo ya no estan" bash -c "[ ! -e '$W/disco/rocola-os/b/descarga' ] && [ ! -e '$W/run/rocola-actualiza.cerrojo' ] && [ ! -e '$W/run/rocola-actualiza.d' ]"
act mirar
si "tras estar lista, una busqueda (mirar) la sigue diciendo lista (y no baja otra vez)" bash -c "[ '$(campo fase)' = lista ] && [ '$(campo ultima)' = 8 ]"
rm -f "$W/run/rocola-reinicio-sistema"; act mirar
si "ya reiniciado y en prueba (probando): fase=probando" bash -c "[ '$(campo fase)' = probando ]"

echo "== detener a medias: sin restos y SIN marcar la version como mala"
limpia; publica 8; echo 300000 > "$W/gh/lento"
busybox ash "$ACT" bajar > "$W/sale" 2>&1 &
BAJA=$!
espera 20 bash -c "[ \"\$(sed -n 's/^bytes=//p' '$W/run/rocola-actualiza-estado' 2>/dev/null)\" -gt 100000 ] 2>/dev/null && grep -q '^fase=bajando' '$W/run/rocola-actualiza-estado'"
act detener
si "«detener» sale enseguida con 0" bash -c "[ $(cat "$W/rc") = 0 ]"
wait $BAJA
si "fase=detenido" bash -c "[ '$(campo fase)' = detenido ]"
si "sin restos: ni la carpeta de descarga, ni sistema.img, ni curl vivo" bash -c "[ ! -e '$W/disco/rocola-os/b/descarga' ] && [ ! -e '$W/disco/rocola-os/b/sistema.img' ] && [ -z \"\$(ls -A '$W/disco/rocola-os/b')\" ] && ! pidof curl >/dev/null"
si "la version NO queda como mala (no hay sistema-malas) ni se toca arranque.cfg" bash -c "[ ! -e '$W/disco/rocola-os/sistema-malas' ] && grep -q 'rocola_slot=a' '$W/disco/rocola-os/arranque.cfg' && [ ! -e '$W/disco/rocola-os/probando' ]"
si "queda en la bitacora y el aviso de detener se consumio" bash -c "grep -q 'Descarga del sistema 8 detenida a mano' '$W/datos/rocola_actualizaciones.txt' && [ ! -e '$W/run/rocola-actualiza-detener' ]"
b0=$(bajo)
act
si "la de cada hora NO la baja sola otra vez (la detuvo el dueno): hay_nueva, nada bajado" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo) = $b0 ]"
rm -f "$W/gh/lento"
act bajar
si "«bajar» la baja cuando se pide, y queda lista" bash -c "[ '$(campo fase)' = lista ] && [ -s '$W/disco/rocola-os/b/sistema.img' ]"
si "un «detener» sin nada que detener no estorba a la siguiente (se borra al empezar)" bash -c "busybox ash '$ACT' detener; rm -rf '$W/run/rocola-reinicio-sistema' '$W/disco/rocola-os/probando'; busybox ash '$ACT' mirar; [ ! -e '$W/run/rocola-actualiza-detener' ]"

echo "== (la 59, sistema-1) detener al bajar NO borra la version anterior que esta en la otra copia (la vuelta atras)"
limpia; publica 8; echo 300000 > "$W/gh/lento"
echo viejo > "$W/disco/rocola-os/b/sistema.img"; echo nucleo-viejo > "$W/disco/rocola-os/b/bzImage"
busybox ash "$ACT" bajar > "$W/sale" 2>&1 &
BAJA=$!
espera 20 bash -c "[ \"\$(sed -n 's/^bytes=//p' '$W/run/rocola-actualiza-estado' 2>/dev/null)\" -gt 100000 ] 2>/dev/null && grep -q '^fase=bajando' '$W/run/rocola-actualiza-estado'"
act detener
wait $BAJA
si "sistema-1: fase=detenido y b/sistema.img (la version anterior) sigue igual, sin la carpeta de descarga" bash -c "[ '$(campo fase)' = detenido ] && [ \"\$(cat '$W/disco/rocola-os/b/sistema.img' 2>/dev/null)\" = viejo ] && [ -s '$W/disco/rocola-os/b/bzImage' ] && [ ! -e '$W/disco/rocola-os/b/descarga' ] && grep -q 'rocola_slot=a' '$W/disco/rocola-os/arranque.cfg'"
rm -f "$W/gh/lento"
echo "-- y tocado en el ultimo segundo de «comprobando» (el ultimo archivo), tampoco"
limpia; publica 8
echo viejo > "$W/disco/rocola-os/b/sistema.img"
busybox ash "$ACT" bajar > "$W/sale" 2>&1 &
BAJA=$!
for i in $(seq 1 3000); do grep -q '^fase=comprobando' "$W/run/rocola-actualiza-estado" 2>/dev/null && grep -q '^archivo=initrd.gz$' "$W/run/rocola-actualiza-estado" && break; sleep 0.01; done
sleep 0.25; act detener; wait $BAJA
si "sistema-1: detenida al comprobar el ultimo archivo: b/sistema.img (la version anterior) sigue" bash -c "[ '$(campo fase)' = detenido ] && [ \"\$(cat '$W/disco/rocola-os/b/sistema.img' 2>/dev/null)\" = viejo ]"

echo "== «Actualizarse sola» apagado: mira pero no baja (y lo pedido a mano si baja)"
limpia; publica 8; echo 'actualizar_solo=0' > "$W/datos/rocola_config.txt"
act
si "la de cada hora: fase=hay_nueva y NO baja nada" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo) = 0 ] && [ ! -e '$W/disco/rocola-os/b/sistema.img' ]"
si "dice por que en la frase de siempre" bash -c "sed 's/^[0-9:]* //' '$W/run/rocola-actualiza.txt' | grep -q 'no se baja solo'"
limpia; publica 8; echo 'actualizar_solo=0' > "$W/datos/rocola_config.txt"
act bajar
si "«bajar» a mano tambien baja con el interruptor apagado" bash -c "[ '$(campo fase)' = lista ]"
limpia; publica 8; echo 'actualizar_solo=1' > "$W/datos/rocola_config.txt"
act
si "encendido (de fabrica): la de cada hora baja sola" bash -c "[ '$(campo fase)' = lista ]"
echo "-- la clave de rocola-xp (rocola_os.txt en sus datos) manda sobre la de antes"
mkdir -p "$W/datos/xp"
limpia; publica 8; echo 'actualizar_solo=1' > "$W/datos/rocola_config.txt"; echo 'actualizar_solo=0' > "$W/datos/xp/rocola_os.txt"
act
si "rocola_os.txt dice 0 y el de antes 1: mira y no baja" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo) = 0 ]"
limpia; publica 8; echo 'actualizar_solo=0' > "$W/datos/rocola_config.txt"; echo 'actualizar_solo=1' > "$W/datos/xp/rocola_os.txt"
act
si "rocola_os.txt dice 1 y el de antes 0: baja" bash -c "[ '$(campo fase)' = lista ]"
rm -rf "$W/datos/xp"

echo "== los casos que no se bajan"
limpia; publica 8; echo 8 > "$W/disco/rocola-os/sistema-malas"
act bajar
si "una version en sistema-malas no se ofrece ni se baja: al dia" bash -c "[ '$(campo fase)' = al_dia ] && [ $(bajo) = 0 ]"
limpia; publica 8; : > "$W/run/rocola-disco-revisar"
act bajar
si "con el disco sin revisar: fase=espera (no baja)" bash -c "[ '$(campo fase)' = espera ] && [ $(bajo) = 0 ]"
si "(la 59, sistema-bug-2) y dice apagar y prender (ya no manda a Windows XP)" bash -c "grep -q '^mensaje=.*apaga y prende la rocola; al prender lo revisa sola' '$W/run/rocola-actualiza-estado' && ! grep -q 'Windows XP' '$W/run/rocola-actualiza-estado' '$W/run/rocola-actualiza.txt'"
limpia; publica 8; rm -f "$W/disco/rocola-os/arranque.cfg"
act mirar
si "sin sistema instalado en el disco: fase=sin_disco (y dice cual es la ultima: 8)" bash -c "[ '$(campo fase)' = sin_disco ] && [ '$(campo ultima)' = 8 ]"
printf 'set rocola_slot=a\nset rocola_otro=b\n' > "$W/disco/rocola-os/arranque.cfg"
echo "-- sin sitio: un disco de 2 MB (tmpfs) en lugar del de la prueba"
limpia; publica 8
mkdir -p "$W/chico"; mount -t tmpfs -o size=2m tmpfs "$W/chico"; mkdir -p "$W/chico/rocola-os/a" "$W/chico/rocola-os/b"; cp "$W/disco/rocola-os/arranque.cfg" "$W/chico/rocola-os/"
ROCOLA_DISCO="$W/chico" act bajar
si "fase=error y lo dice con palabras («No hay sitio en el disco…»); no baja nada" bash -c "[ '$(campo fase)' = error ] && grep -q '^error=No hay sitio en el disco' '$W/run/rocola-actualiza-estado' && [ $(bajo) = 0 ]"
umount "$W/chico"
echo "-- sumas que no cuadran: se tira lo bajado y se dice"
limpia; publica 8; cp "$W/gh/assets/204" "$W/gh/assets/204.bien"; sed -i 's/^./0/' "$W/gh/assets/204"
act bajar
si "fase=error («no cuadran las sumas»), sin restos y sin tocar arranque.cfg" bash -c "[ '$(campo fase)' = error ] && grep -q '^error=Lo bajado no es el sistema 8 completo' '$W/run/rocola-actualiza-estado' && [ ! -e '$W/disco/rocola-os/b/descarga' ] && grep -q 'rocola_slot=a' '$W/disco/rocola-os/arranque.cfg'"
mv "$W/gh/assets/204.bien" "$W/gh/assets/204"

echo "== (revision 51) lo escrito en el NTFS se comprueba ANTES de cambiar arranque.cfg (G1), el disco que se marca a media copia (G2) y detener al preparar (G6)"
# trucos: un cp y un zcat de mentira por delante en el PATH (dejan hacer lo suyo o fallan a proposito segun un archivo de la prueba)
mkdir -p "$W/shim"
cat > "$W/shim/cp" <<'EOF'
#!/bin/sh
[ -e "$ROCOLA_PRUEBA_RUN/cp-llena" ] && case "$2" in *bzImage.nuevo) head -c 3 "$1" > "$2"; exit 1 ;; esac
/bin/cp "$@" || exit 1
[ -e "$ROCOLA_PRUEBA_RUN/cp-corrompe" ] && case "$2" in *initrd.gz.nuevo) echo x >> "$2" ;; esac
exit 0
EOF
cat > "$W/shim/zcat" <<'EOF'
#!/bin/sh
[ -e "$ROCOLA_PRUEBA_RUN/zcat-revisar" ] && : > "$ROCOLA_PRUEBA_RUN/rocola-disco-revisar"
[ -e "$ROCOLA_PRUEBA_RUN/zcat-lento" ] && sleep 6
[ -e "$ROCOLA_PRUEBA_RUN/zcat-largo" ] && sleep 13
[ -e "$ROCOLA_PRUEBA_RUN/zcat-revisar-tarde" ] && { sleep 1; : > "$ROCOLA_PRUEBA_RUN/rocola-disco-revisar"; sleep 25; }
if [ -e "$ROCOLA_PRUEBA_RUN/zcat-corta" ]; then gzip -dc "$1" | head -c 1000; else gzip -dc "$1"; fi
EOF
cat > "$W/shim/sync" <<'EOF'
#!/bin/sh
echo x >> "$ROCOLA_PRUEBA_RUN/sync.log"
exec /bin/sync "$@"
EOF
chmod +x "$W/shim/cp" "$W/shim/zcat" "$W/shim/sync"
export ROCOLA_PRUEBA_RUN="$W/run"
PATH_ANTES=$PATH
actc() { PATH="$W/shim:$PATH_ANTES" act "$@"; }
sin_restos() { [ ! -e "$W/disco/rocola-os/b/sistema.img" ] && [ ! -e "$W/disco/rocola-os/b/sistema.img.nuevo" ] && [ ! -e "$W/disco/rocola-os/b/bzImage.nuevo" ] && [ ! -e "$W/disco/rocola-os/b/initrd.gz.nuevo" ] && [ ! -e "$W/disco/rocola-os/probando" ] && [ ! -e "$W/disco/rocola-os/arranque.cfg.nuevo" ] && [ ! -e "$W/disco/rocola-os/b/descarga" ] && grep -q 'rocola_slot=a' "$W/disco/rocola-os/arranque.cfg" && [ "$(cat "$W/disco/rocola-os/arranque.cfg" | wc -l)" = 2 ] && [ ! -e "$W/run/rocola-reinicio-sistema" ]; }
# (revision 52) con el disco marcado no se borra NADA del NTFS: la imagen a medias («sistema.img.nuevo») puede quedarse; lo demas, igual que sin_restos
sin_tocar_marcado() { [ ! -e "$W/disco/rocola-os/b/sistema.img" ] && [ ! -e "$W/disco/rocola-os/b/bzImage.nuevo" ] && [ ! -e "$W/disco/rocola-os/b/initrd.gz.nuevo" ] && [ ! -e "$W/disco/rocola-os/probando" ] && [ ! -e "$W/disco/rocola-os/arranque.cfg.nuevo" ] && [ ! -e "$W/disco/rocola-os/b/descarga" ] && grep -q 'rocola_slot=a' "$W/disco/rocola-os/arranque.cfg" && [ "$(cat "$W/disco/rocola-os/arranque.cfg" | wc -l)" = 2 ] && [ ! -e "$W/run/rocola-reinicio-sistema" ]; }
limpia; publica 8; : > "$W/run/cp-llena"; actc bajar
si "G1: se llena el disco al copiar el nucleo: fase=error, arranque.cfg intacto, sin probando ni sistema.img ni provisionales" bash -c "[ '$(campo fase)' = error ] && grep -q '^error=No se pudo preparar el sistema 8' '$W/run/rocola-actualiza-estado'"
si "G1: (lo mismo) sin restos y sin tocar nada del arranque" sin_restos
limpia; publica 8; : > "$W/run/cp-corrompe"; actc bajar
si "G1: lo copiado no cuadra con su sha256: fase=error y arranque.cfg intacto" bash -c "[ '$(campo fase)' = error ] && grep -q 'no cuadra con su suma' '$W/run/rocola-actualiza.txt'"
si "G1: (lo mismo) sin restos" sin_restos
limpia; publica 8; : > "$W/run/zcat-corta"; actc bajar
si "G1: la imagen escrita mide menos que su ISIZE: fase=error y arranque.cfg intacto" bash -c "[ '$(campo fase)' = error ] && grep -q 'no mide lo que debe' '$W/run/rocola-actualiza.txt'"
si "G1: (lo mismo) sin restos" sin_restos
limpia; publica 8; actc bajar
si "G1: sin trucos: lista, con sistema.img, bzImage e initrd.gz en su sitio, sin provisionales" bash -c "[ '$(campo fase)' = lista ] && [ -s '$W/disco/rocola-os/b/sistema.img' ] && [ -s '$W/disco/rocola-os/b/bzImage' ] && [ -s '$W/disco/rocola-os/b/initrd.gz' ] && [ ! -e '$W/disco/rocola-os/b/bzImage.nuevo' ] && grep -q 'rocola_slot=b' '$W/disco/rocola-os/arranque.cfg'"
limpia; publica 8; : > "$W/run/zcat-revisar"; actc bajar
si "G2: el disco se marca «sin revisar» despues de bajar y antes de escribir: fase=espera, no se toca arranque.cfg" bash -c "[ '$(campo fase)' = espera ] && grep -q 'sin revisar' '$W/run/rocola-actualiza-estado'"
si "G2: (lo mismo) nada borrado ni cambiado en el NTFS marcado (arranque.cfg intacto)" sin_tocar_marcado
limpia; publica 8; : > "$W/run/zcat-lento"
PATH="$W/shim:$PATH_ANTES" busybox ash "$ACT" bajar > "$W/sale" 2>&1 &
BAJA=$!
espera 20 bash -c "grep -q '^fase=preparando' '$W/run/rocola-actualiza-estado' 2>/dev/null"
act detener
wait $BAJA
si "G6: «detener» al preparar: fase=detenido, sin restos, la version no es mala" bash -c "[ '$(campo fase)' = detenido ] && [ ! -e '$W/disco/rocola-os/sistema-malas' ]"
si "G6: (lo mismo) sin restos y arranque.cfg intacto" sin_restos
rm -f "$W/run/zcat-lento"

# (revision 52, R1) sync cada ~10 s mientras se descomprime, y si el disco se marca a media escritura se deja de escribir
limpia; publica 8; : > "$W/run/zcat-largo"; rm -f "$W/run/sync.log"; actc bajar
n_antes=$(wc -l < "$W/run/sync.log" 2>/dev/null || echo 0)
si "R1: una descompresion de 13 s hace al menos un sync DURANTE ella (ademas del del rm y los del final): fase=lista" bash -c "[ '$(campo fase)' = lista ] && [ \"$n_antes\" -ge 4 ]"
rm -f "$W/run/zcat-largo"
limpia; publica 8; : > "$W/run/zcat-revisar-tarde"; actc bajar
si "R1: el disco se marca a media descompresion: se corta, fase=espera, sin restos ni arranque.cfg tocado" bash -c "[ '$(campo fase)' = espera ] && grep -q 'sin revisar' '$W/run/rocola-actualiza-estado'"
si "R1: (lo mismo) nada borrado ni cambiado en el NTFS marcado (arranque.cfg intacto)" sin_tocar_marcado
rm -f "$W/run/zcat-revisar-tarde"

echo "== el progreso de lo que se lee (descomprimir): el desplazamiento del archivo leido"
f="$W/leido"; head -c 70000 /dev/urandom > "$f"
tail -c +1 -f "$f" > /dev/null & TP=$!
sleep 0.5
eval "$(sed -n '/^pos_de() {/,/^}/p' "$ACT")"
si "pos_de da el desplazamiento de un proceso en un archivo (sin stat ni leer el archivo entero)" bash -c "[ \"$(pos_de $TP "$f")\" = 70000 ]"
kill $TP 2>/dev/null

echo "== (53, Y3) la corrida automatica no baja con la memoria justa, ni con la rocola en uso, ni tras 3 fallos del dia; lo pedido a mano si"
mem() { printf 'MemTotal:        2500680 kB\nMemFree:          100000 kB\nMemAvailable:   %8d kB\n' $(($1 * 1024)) > "$W/meminfo"; }
vivo() { : > "$W/run/rocola-vivo.txt"; for kv in "$@"; do echo "$kv" >> "$W/run/rocola-vivo.txt"; done; }
cp "$(command -v sleep)" "$W/rocola-xp"   # (un proceso que se llama «rocola-xp»: la rocola abierta)
limpia; publica 8; mem 400
ROCOLA_ACT_MEM_MB=600 ROCOLA_MEMINFO="$W/meminfo" act
si "con 400 MB libres: fase=hay_nueva, nada bajado y la bitacora dice por que (una vez)" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo) = 0 ] && [ ! -e '$W/disco/rocola-os/b/sistema.img' ] && [ \$(grep -c 'no se baja solo ahora (la memoria no esta holgada' '$W/datos/rocola_actualizaciones.txt') = 1 ]"
ROCOLA_ACT_MEM_MB=600 ROCOLA_MEMINFO="$W/meminfo" act
si "la siguiente vuelta con lo mismo no repite el renglon de la bitacora" bash -c "[ \$(grep -c 'no se baja solo ahora' '$W/datos/rocola_actualizaciones.txt') = 1 ]"
ROCOLA_ACT_MEM_MB=600 ROCOLA_MEMINFO="$W/meminfo" act bajar
si "«bajar» (el boton «Descargar») la baja aunque la memoria este justa" bash -c "[ '$(campo fase)' = lista ]"
limpia; publica 8; mem 1500
ROCOLA_ACT_MEM_MB=600 ROCOLA_MEMINFO="$W/meminfo" act
si "con 1500 MB libres y la rocola sin abrir: la baja sola" bash -c "[ '$(campo fase)' = lista ]"
limpia; publica 8; "$W/rocola-xp" 600 & RX=$!; sleep 0.3
ROCOLA_ACT_MEM_MB=600 ROCOLA_MEMINFO="$W/meminfo" act
si "rocola-xp abierta sin rocola-vivo.txt: no la baja" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo) = 0 ] && grep -q 'la rocola esta abierta y no dice si esta libre' '$W/datos/rocola_actualizaciones.txt'"
vivo libre=0 suena=1 "actualizado=$(date +%s)"
ROCOLA_ACT_MEM_MB=600 ROCOLA_MEMINFO="$W/meminfo" act
si "abierta y en uso (libre=0): no la baja" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo) = 0 ] && grep -q 'la rocola esta en uso' '$W/datos/rocola_actualizaciones.txt'"
vivo libre=1 suena=0 "actualizado=$(( $(date +%s) - 300 ))"
ROCOLA_ACT_MEM_MB=600 ROCOLA_MEMINFO="$W/meminfo" act
si "libre=1 pero de hace 5 minutos: no vale, no la baja" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo) = 0 ]"
vivo libre=1 suena=0 "actualizado=$(date +%s)"
ROCOLA_ACT_MEM_MB=600 ROCOLA_MEMINFO="$W/meminfo" act
si "libre=1 de hace un momento: la baja" bash -c "[ '$(campo fase)' = lista ]"
kill $RX 2>/dev/null
limpia; publica 8; hoy=$(date +%F); printf '8 %s\n8 %s\n8 %s\n' "$hoy" "$hoy" "$hoy" > "$W/run/rocola-actualiza-fallos"
act
si "tres fallos de ese sistema hoy: sola no (dice cuantos) y deja la fase hay_nueva" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo) = 0 ] && grep -q 'ya fallo 3 veces hoy' '$W/datos/rocola_actualizaciones.txt'"
act bajar
si "a mano si" bash -c "[ '$(campo fase)' = lista ]"
limpia; publica 8; printf '8 1999-01-01\n8 1999-01-01\n8 1999-01-01\n7 %s\n' "$hoy" > "$W/run/rocola-actualiza-fallos"
act
si "fallos de otro dia o de otro sistema no cuentan: la baja" bash -c "[ '$(campo fase)' = lista ]"
echo "-- un fallo al bajar se cuenta (lo siguiente se frena tras 3)"
limpia; publica 8; sed -i 's/"id":201/"id":999/' "$W/gh/releases.json"
act; act; act
si "tres bajadas que fallan (el archivo no existe): tres renglones de fallo de ese sistema hoy" bash -c "[ \$(grep -c '^8 ' '$W/run/rocola-actualiza-fallos') = 3 ] && [ '$(campo fase)' = error ]"
b0=$(bajo); act
si "la cuarta vuelta ya no lo intenta sola (no pide ningun archivo mas)" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo) = $b0 ] && grep -q 'ya fallo 3 veces hoy' '$W/datos/rocola_actualizaciones.txt'"

echo "== (53, Y6) el cerrojo lleva su PID: uno de un proceso muerto se quita al momento"
limpia; publica 8; mkdir "$W/run/rocola-actualiza.cerrojo"; echo 4000000 > "$W/run/rocola-actualiza.cerrojo/pid"
act mirar
si "cerrojo con un PID que ya no vive: «mirar» corre (fase=hay_nueva) y el cerrojo se quita al acabar" bash -c "[ '$(campo fase)' = hay_nueva ] && [ ! -e '$W/run/rocola-actualiza.cerrojo' ]"
limpia; publica 8; sleep 30 & SP=$!; mkdir "$W/run/rocola-actualiza.cerrojo"; echo $SP > "$W/run/rocola-actualiza.cerrojo/pid"
act mirar
si "cerrojo con un PID vivo: no hace nada (ni estado) y respeta el cerrojo" bash -c "[ ! -e '$W/run/rocola-actualiza-estado' ] && [ -d '$W/run/rocola-actualiza.cerrojo' ]"
kill $SP 2>/dev/null
limpia; publica 8; mkdir "$W/run/rocola-actualiza.cerrojo"
act mirar
si "cerrojo sin PID (otra copia justo arrancando): se respeta" bash -c "[ ! -e '$W/run/rocola-actualiza-estado' ] && [ -d '$W/run/rocola-actualiza.cerrojo' ]"
rm -rf "$W/run/rocola-actualiza.cerrojo"
limpia; publica 8
act mirar
si "el cerrojo se quita al acabar y mientras corre lleva su PID" bash -c "[ ! -e '$W/run/rocola-actualiza.cerrojo' ]"

echo "== (53, Y7) sin internet lo dice pronto, sin esperar al NTP (30 s) ni a GitHub (20 s)"
limpia; mkdir -p "$W/bin"; printf '#!/bin/sh\nsleep 30\n' > "$W/bin/ntpd"; chmod 755 "$W/bin/ntpd"
t0=$(date +%s); sv=$ROCOLA_API; PATH="$W/bin:$PATH" ROCOLA_SIN_HORA= ROCOLA_API=http://127.0.0.1:9 act mirar; t1=$(date +%s)
si "sin red y con un ntpd que tarda 30 s: dice «No hay internet» en menos de 12 s (tardo $((t1 - t0)) s)" bash -c "[ '$(campo fase)' = error ] && grep -q '^error=No hay internet' '$W/run/rocola-actualiza-estado' && [ $((t1 - t0)) -lt 12 ]"
si "y sin NTP: no toco la hora" bash -c "[ ! -e '$W/run/rocola-hora' ]"

echo "== (la 55, B8) EL PROGRAMA SOLO: programa-xp-N se baja, se comprueba, se pone en programa-xp/actual y queda esperando la reapertura"
# el programa de mentira: un guion que contesta --version con la linea de su «version» (como el de verdad), empaquetado como lo hace rocola-programa.yml
export ROCOLA_PROGRAMA_XP="$W/px"
mkdir -p "$W/no-hay"; echo "rocola-xp programa 5 (aaaaaaa) compilado 1700000000" > "$W/no-hay/version"
mem() { printf 'MemTotal:        2500680 kB\nMemFree:          100000 kB\nMemAvailable:   %8d kB\n' $(($1 * 1024)) > "$W/meminfo"; }
arma_prog() {   # arma_prog N COMPILADO MINIMO [variante]: los assets 301 (tar.gz), 302 (requiere.txt) y 303 (sha256.txt) y el release programa-xp-N
	local n=$1 comp=$2 min=$3 var=${4:-} d="$W/paq"
	rm -rf "$d"; mkdir -p "$d"
	case "$var" in
		nocorre) printf '#!/bin/sh\nexit 1\n' > "$d/rocola-xp" ;;
		*) printf '#!/bin/sh\n[ "$1" = --version ] && head -1 "$(dirname "$0")/version"\nexit 0\n' > "$d/rocola-xp" ;;
	esac
	chmod 755 "$d/rocola-xp"; head -c ${PAQ_KB:-5}000 /dev/urandom > "$d/libSkiaSharp.so"
	case "$var" in
		otrafecha) echo "rocola-xp programa $n (bbbbbbb) compilado $((comp + 1))" > "$d/version" ;;
		*) echo "rocola-xp programa $n (bbbbbbb) compilado $comp" > "$d/version" ;;
	esac
	local lista="rocola-xp libSkiaSharp.so version"; [ "$var" = extra ] && { echo x > "$d/extra"; lista="$lista extra"; }
	tar -C "$d" -czf "$W/gh/assets/301" $lista
	printf 'sistema_minimo=%s\ncompilado=%s\n' "$min" "$comp" > "$W/gh/assets/302"
	( cd "$W/gh/assets" && cp 301 programa-xp.tar.gz && cp 302 requiere.txt && sha256sum programa-xp.tar.gz requiere.txt > 303 && rm programa-xp.tar.gz requiere.txt )
	[ "$var" = sumas ] && sed -i 's/^./0/' "$W/gh/assets/303"
	PT=$(wc -c < "$W/gh/assets/301"); PR=$(wc -c < "$W/gh/assets/302"); PS=$(wc -c < "$W/gh/assets/303")
	cat > "$W/gh/releases.json" <<FIN
[{"tag_name":"programa-99","draft":false,"assets":[]},
 {"tag_name":"programa-xp-$n","draft":false,"assets":[{"name":"programa-xp.tar.gz","id":301,"size":$PT},{"name":"requiere.txt","id":302,"size":$PR},{"name":"sha256.txt","id":303,"size":$PS}]}]
FIN
}
bajo_tar() { grep -c 'releases/assets/301' "$W/gh/api.log"; }
nada_del_programa() { [ ! -e "$W/px/actual" ] && [ ! -e "$W/px/nuevo" ] && [ ! -e "$W/run/rocola-reinicio-programa" ] && [ -z "$(ls -A "$W/datos/xp/programa-xp.descarga" 2>/dev/null)" ]; }
limpia_px() { rm -rf "$W/px" "$W/datos/xp" "$W/datos/grande"; }
sin_tocar_ntfs() { [ -z "$(find "$W/disco" -newer "$W/marca-ntfs" -type f 2>/dev/null)" ] && [ "$(wc -l < "$W/disco/rocola-os/arranque.cfg")" = 2 ] && grep -q 'rocola_slot=a' "$W/disco/rocola-os/arranque.cfg"; }
version_de() { head -1 "$1/version" | sed 's/.*programa \([0-9]*\).*/\1/'; }
export W; export -f nada_del_programa sin_tocar_ntfs version_de bajo_tar campo

limpia; limpia_px; arma_prog 12 1800000000 7
act mirar
si "mirar: hay un programa nuevo (fase=hay_nueva, que=programa) y no baja el paquete" bash -c "[ '$(campo fase)' = hay_nueva ] && [ '$(campo que)' = programa ] && grep -q '^mensaje=Hay un programa nuevo: el 12' '$W/run/rocola-actualiza-estado' && [ $(bajo_tar) = 0 ]"
si "la frase de siempre lo dice" bash -c "sed 's/^[0-9:]* //' '$W/run/rocola-actualiza.txt' | grep -q 'programa 12 nuevo (sin bajar)'"
touch "$W/marca-ntfs"; sleep 1
act bajar
si "bajar: fase=programa_lista, que=programa y /run/rocola-reinicio-programa dice 12" bash -c "[ '$(campo fase)' = programa_lista ] && [ '$(campo que)' = programa ] && [ \"\$(cat '$W/run/rocola-reinicio-programa')\" = 12 ]"
si "queda en programa-xp/actual con rocola-xp ejecutable, libSkiaSharp.so, version, requiere.txt y el marcador estrenando" bash -c "[ -x '$W/px/actual/rocola-xp' ] && [ -f '$W/px/actual/libSkiaSharp.so' ] && [ -f '$W/px/actual/version' ] && [ -f '$W/px/actual/requiere.txt' ] && [ \"\$(cat '$W/px/actual/estrenando')\" = 12 ]"
si "lo corre de verdad: --version dice su linea" bash -c "[ \"\$('$W/px/actual/rocola-xp' --version)\" = 'rocola-xp programa 12 (bbbbbbb) compilado 1800000000' ]"
si "sin restos: ni la carpeta nuevo, ni la descarga, ni el cerrojo" bash -c "[ ! -e '$W/px/nuevo' ] && [ ! -e '$W/datos/xp/programa-xp.descarga' ] && [ ! -e '$W/run/rocola-actualiza.cerrojo' ]"
si "NO se escribio nada en el disco de la musica (el NTFS): arranque.cfg intacto, sin probando ni copias" sin_tocar_ntfs
si "y la frase y la bitacora dicen que entra al reabrir (no hay reinicio del equipo)" bash -c "sed 's/^[0-9:]* //' '$W/run/rocola-actualiza.txt' | grep -q 'programa 12 listo' && grep -q 'Bajado el programa 12' '$W/datos/rocola_actualizaciones.txt' && [ ! -e '$W/run/rocola-reinicio-sistema' ]"
b0=$(bajo_tar); act mirar
si "ya puesto: otra mirada sigue diciendo programa_lista y no lo baja otra vez" bash -c "[ '$(campo fase)' = programa_lista ] && [ $(bajo_tar) = $b0 ]"
rm -f "$W/run/rocola-reinicio-programa"; printf 'de=bajado\nnumero=12\ncompilado=1800000000\n' > "$W/run/rocola-programa-xp"
act mirar
si "ya corriendo (lo dice /run/rocola-programa-xp): al dia, y la frase dice cual corre" bash -c "[ '$(campo fase)' = al_dia ] && sed 's/^[0-9:]* //' '$W/run/rocola-actualiza.txt' | grep -q 'programa rocola-xp 12 (bajado)'"
rm -f "$W/run/rocola-programa-xp"

echo "-- el siguiente programa deja el de ahora como anterior"
arma_prog 13 1800000100 7; rm -f "$W/run/rocola-reinicio-programa"
act bajar
si "programa 13: actual pasa a anterior (el 12) y el 13 queda como actual" bash -c "[ \"\$(version_de '$W/px/actual')\" = 13 ] && [ \"\$(version_de '$W/px/anterior')\" = 12 ] && [ '$(campo fase)' = programa_lista ]"

echo "-- lo que NO se baja"
limpia; limpia_px; arma_prog 12 1700000000 7
act bajar
si "un programa que no es mas nuevo que el del sistema (misma fecha): al dia, no baja el paquete" bash -c "[ '$(campo fase)' = al_dia ] && [ $(bajo_tar) = 0 ] && nada_del_programa"
limpia; limpia_px; arma_prog 12 1800000000 9
act bajar
si "sistema_minimo 9 y corre el 7: no se baja (se espera al sistema), con la frase que lo dice" bash -c "[ '$(campo fase)' = al_dia ] && [ $(bajo_tar) = 0 ] && sed 's/^[0-9:]* //' '$W/run/rocola-actualiza.txt' | grep -q 'pide el sistema 9 (corre el 7)' && nada_del_programa"
limpia; limpia_px; arma_prog 12 1800000000 7; mkdir -p "$W/px"; echo 12 > "$W/px/malas"
act bajar
si "un programa en programa-xp/malas no se ofrece ni se baja" bash -c "[ '$(campo fase)' = al_dia ] && [ $(bajo_tar) = 0 ] && nada_del_programa"
limpia; limpia_px; arma_prog 12 1800000000 7
cat > "$W/gh/releases.json" <<FIN
[{"tag_name":"programa-xp-12","draft":false,"assets":[{"name":"programa-xp.tar.gz","id":301,"size":$PT},{"name":"requiere.txt","id":302,"size":$PR},{"name":"sha256.txt","id":303,"size":$PS}]},
 {"tag_name":"sistema-8","draft":false,"assets":[{"name":"sistema.img.gz","id":201,"size":$T1},{"name":"bzImage","id":202,"size":$T2},{"name":"initrd.gz","id":203,"size":$T3},{"name":"sha256.txt","id":204,"size":$T4}]}]
FIN
act bajar
si "con un sistema nuevo en camino se prefiere la via de siempre: baja el sistema 8 (lista) y NO el programa" bash -c "[ '$(campo fase)' = lista ] && [ '$(campo ultima)' = 8 ] && [ $(bajo_tar) = 0 ] && nada_del_programa"
limpia; limpia_px; arma_prog 12 1800000000 7
act
si "la de cada hora (auto, rocola sin abrir y memoria sin freno): lo baja sola" bash -c "[ '$(campo fase)' = programa_lista ]"
limpia; limpia_px; arma_prog 12 1800000000 7; echo 'actualizar_solo=0' > "$W/datos/rocola_config.txt"
act
si "«Actualizarse sola» apagado: mira y no baja" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo_tar) = 0 ] && nada_del_programa"
act bajar
si "«bajar» a mano si" bash -c "[ '$(campo fase)' = programa_lista ]"
limpia; limpia_px; arma_prog 12 1800000000 7; mem 400
ROCOLA_ACT_MEM_MB=600 ROCOLA_MEMINFO="$W/meminfo" act
si "con la memoria justa la corrida automatica lo deja para despues (la bitacora dice por que)" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo_tar) = 0 ] && grep -q 'Programa 12: no se baja solo ahora (la memoria no esta holgada' '$W/datos/rocola_actualizaciones.txt'"
limpia; limpia_px; arma_prog 12 1800000000 7; hoy=$(date +%F); printf 'programa-12 %s\nprograma-12 %s\nprograma-12 %s\n' "$hoy" "$hoy" "$hoy" > "$W/run/rocola-actualiza-fallos"
act
si "tras 3 fallos del dia sola no" bash -c "[ '$(campo fase)' = hay_nueva ] && [ $(bajo_tar) = 0 ] && grep -q 'ya fallo 3 veces hoy' '$W/datos/rocola_actualizaciones.txt'"
act bajar
si "a mano si" bash -c "[ '$(campo fase)' = programa_lista ]"

echo "-- lo que sale mal: se tira todo, el que corre no se toca y queda dicho"
for v in sumas nocorre otrafecha extra; do
	limpia; limpia_px; touch "$W/marca-ntfs"; sleep 1; arma_prog 12 1800000000 7 $v
	act bajar
	case $v in sumas) q="lo bajado no cuadra con sus sumas" ;; nocorre) q="no corre en este sistema" ;; otrafecha) q="su fecha de compilacion no es la de requiere.txt" ;; extra) q="solo rocola-xp, libSkiaSharp.so y version" ;; esac
	si "$v: fase=error («$q»), sin restos, sin programa-xp/actual y sin aviso de reapertura" bash -c "[ '$(campo fase)' = error ] && grep -q '^error=.*$q' '$W/run/rocola-actualiza-estado' && nada_del_programa"
	si "$v: no se escribio nada en el disco de la musica y queda un fallo del dia" bash -c "sin_tocar_ntfs && grep -q '^programa-12 ' '$W/run/rocola-actualiza-fallos'"
done
echo "-- un programa que ya hay NO se pisa si el nuevo sale mal"
limpia; limpia_px; arma_prog 12 1800000000 7; act bajar; rm -f "$W/run/rocola-reinicio-programa"
arma_prog 13 1800000100 7 sumas; act bajar
si "el 12 sigue en actual (el 13 no entro) y no hay anterior" bash -c "[ '$(campo fase)' = error ] && [ \"\$(version_de '$W/px/actual')\" = 12 ] && [ ! -e '$W/px/anterior' ] && [ ! -e '$W/px/nuevo' ]"

echo "-- sin sitio: unos datos de 2 MB (tmpfs)"
limpia; limpia_px; arma_prog 12 1800000000 7
mkdir -p "$W/chicod"; mount -t tmpfs -o size=2m tmpfs "$W/chicod"; mkdir -p "$W/chicod/xp"
ROCOLA_DATOS="$W/chicod" ROCOLA_PROGRAMA_XP="$W/chicod/programa-xp" act bajar
si "fase=error («No hay sitio para el programa 12») y no baja el paquete" bash -c "[ '$(campo fase)' = error ] && grep -q '^error=No hay sitio para el programa 12' '$W/run/rocola-actualiza-estado' && [ $(bajo_tar) = 0 ]"
umount "$W/chicod"
echo "-- sin internet"
limpia; limpia_px; arma_prog 12 1800000000 7
sv=$ROCOLA_API; ROCOLA_API=http://127.0.0.1:9 act bajar; ROCOLA_API=$sv
si "sin internet: fase=error con palabras sencillas y nada puesto" bash -c "[ '$(campo fase)' = error ] && grep -q '^error=No hay internet' '$W/run/rocola-actualiza-estado' && nada_del_programa"
echo "-- con el disco de la musica marcado «sin revisar»: el programa SI entra (va a los datos, ext4, no al NTFS) y el NTFS no se toca"
limpia; limpia_px; arma_prog 12 1800000000 7; : > "$W/run/rocola-disco-revisar"; touch "$W/marca-ntfs"; sleep 1
act bajar
si "fase=programa_lista con el disco marcado, y nada escrito en el NTFS" bash -c "[ '$(campo fase)' = programa_lista ] && sin_tocar_ntfs"

echo "-- detener a medias: sin restos y sin marcarlo como malo"
limpia; limpia_px; PAQ_KB=3000 arma_prog 12 1800000000 7
echo 300000 > "$W/gh/lento"
busybox ash "$ACT" bajar > "$W/sale" 2>&1 &
BAJA=$!
espera 20 bash -c "[ \"\$(sed -n 's/^bytes=//p' '$W/run/rocola-actualiza-estado' 2>/dev/null)\" -gt 100000 ] 2>/dev/null && grep -q '^fase=bajando' '$W/run/rocola-actualiza-estado' && grep -q '^archivo=programa-xp.tar.gz' '$W/run/rocola-actualiza-estado'"
si "mientras baja: fase=bajando, que=programa, archivo=programa-xp.tar.gz" bash -c "[ '$(campo fase)' = bajando ] && [ '$(campo que)' = programa ] && [ '$(campo archivo)' = programa-xp.tar.gz ]"
act detener
wait $BAJA
si "detenido: fase=detenido, sin restos, sin programa-xp/actual" bash -c "[ '$(campo fase)' = detenido ] && nada_del_programa && ! pidof curl >/dev/null && grep -q 'Descarga del programa 12 detenida' '$W/datos/rocola_actualizaciones.txt'"
rm -f "$W/gh/lento"; b0=$(bajo_tar)
act
si "la de cada hora no lo baja sola otra vez (lo detuvo el dueno): nada nuevo bajado" bash -c "[ $(bajo_tar) = $b0 ]"
act bajar
si "«bajar» si, y queda listo" bash -c "[ '$(campo fase)' = programa_lista ]"
limpia_px
unset ROCOLA_PROGRAMA_XP

echo "== arranque.cfg vacio o en ceros (un apagon al cambiarle el nombre): la copia que corre no se toca (la 59)"
# corre la A (lo que GRUB arranca con el archivo asi). usa ARRANQUE LOOP LINEA: deja los tres y baja el sistema 8
usa() { limpia; publica 8; echo EN-USO-A > "$W/disco/rocola-os/a/sistema.img"; echo EN-USO-B > "$W/disco/rocola-os/b/sistema.img"
	printf "$1" > "$W/disco/rocola-os/arranque.cfg"; printf '%s\n' "$2" > "$W/loop"; echo "$3" > "$W/cmdline"; ROCOLA_LOOP="$W/loop" act bajar; }
esta() { [ "$(cat "$W/disco/rocola-os/$1/sistema.img")" = "EN-USO-$(echo $1 | tr ab AB)" ]; }
nuevo() { [ "$(wc -c < "$W/disco/rocola-os/$1/sistema.img")" = 3000000 ] && grep -qx "set rocola_slot=$1" "$W/disco/rocola-os/arranque.cfg"; }
LA=/rocola/disco/rocola-os/a/sistema.img; LB=/rocola/disco/rocola-os/b/sistema.img
usa '' "$LA" "rocola.slot=a rocola.disco=1234"; si "vacio, corre la A (la dice la imagen montada): la A intacta y el nuevo en la B" bash -c "$(declare -f esta nuevo); W='$W'; esta a && nuevo b"
usa '' "" "rocola.slot=a rocola.disco=1234"; si "vacio y sin poder leer la imagen montada: la dice la linea del nucleo" bash -c "$(declare -f esta nuevo); W='$W'; esta a && nuevo b"
usa '\0\0\0\0\0\0\0\0\0\0\0\0\0\0\0\0\0\0' "$LA" "rocola.slot=a"; si "en ceros, corre la A: lo mismo" bash -c "$(declare -f esta nuevo); W='$W'; esta a && nuevo b"
usa '' "$LB" "rocola.slot=b"; si "vacio, corre la B: la B intacta y el nuevo en la A" bash -c "$(declare -f esta nuevo); W='$W'; esta b && nuevo a"
usa 'set rocola_slot=b\nset rocola_otro=a\n' "$LA" "rocola.slot=a"; si "arranque.cfg dice B pero corre la A: manda la que corre (la A intacta)" bash -c "$(declare -f esta nuevo); W='$W'; esta a && nuevo b"
usa 'set rocola_slot=b\nset rocola_otro=a\n' "" "rocola.slot=a"; si "la linea del nucleo pide la A pero el initramfs uso la B (y lo dejo en arranque.cfg): la B intacta" bash -c "$(declare -f esta nuevo); W='$W'; esta b && nuevo a"
usa 'set rocola_slot=a\nset rocola_otro=b\n' "$LA" "rocola.slot=a"; si "lo normal: como siempre, la A intacta y el nuevo en la B" bash -c "$(declare -f esta nuevo); W='$W'; esta a && nuevo b"
usa '' "" "console=tty1"; si "si nada dice cual corre: no se escribe en ninguna, no se baja y lo dice" bash -c "$(declare -f esta); W='$W'; esta a && esta b && [ ! -e '$W/disco/rocola-os/probando' ] && [ '$(campo fase)' = error ] && [ $(bajo) = 0 ]"
limpia

kill $PID 2>/dev/null
echo
if [ "$mal" = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; fi
[ "$mal" = 0 ]
