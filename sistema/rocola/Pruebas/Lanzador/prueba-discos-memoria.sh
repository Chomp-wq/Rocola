#!/bin/sh
# PRUEBA DE LA MEMORIA DE rocola-discos (30-11-2026, rendimiento), sin montar nada: discos de mentira (carpetas), un find falso (funcion) que cuenta
# sus llamadas, y las funciones del guion (ROCOLA_DISCOS_SOLO_FUNCIONES=1). Correr con:  busybox ash prueba-discos-memoria.sh
# (opcional: ROCOLA_PRUEBA_APPLETS=1 pone delante los applets de busybox: awk, sed, grep, sort... como en el sistema)
AQUI=$(cd "$(dirname "$0")" && pwd)
GUION=$AQUI/../../../board/rocola/rootfs_overlay/usr/bin/rocola-discos
T=$(mktemp -d)
trap 'rm -rf "$T"' EXIT
mkdir -p "$T/bin" "$T/run" "$T/datos"
# find falso: una funcion (gana a un applet de busybox y a cualquier find del PATH) que apunta cada llamada y llama al verdadero
find() { echo x >> "$T/cuenta"; command find "$@"; }
if [ -n "$ROCOLA_PRUEBA_APPLETS" ]; then
	for a in awk sed grep sort cut tr head cat date basename readlink mktemp mv rm mkdir wc; do ln -sf "$(command -v busybox)" "$T/bin/$a"; done
fi
PATH="$T/bin:$PATH"
export ROCOLA_DISCOS_MEMORIA="$T/datos/rocola_discos_memoria.txt" ROCOLA_RUN="$T/run" ROCOLA_DISCOS_SOLO_FUNCIONES=1
. "$GUION"
esta_montado() { [ -d "$1" ]; }   # discos de mentira
MAL=0
bien() { echo "BIEN: $1"; }
mal() { echo "MAL: $1"; MAL=$((MAL + 1)); }
prueba() { case "$2" in *0*|"") mal "$1" ;; *) bien "$1" ;; esac; }
llamadas() { if [ -f "$T/cuenta" ]; then wc -l < "$T/cuenta" | tr -d ' '; else echo 0; fi; }
reinicia_cuenta() { rm -f "$T/cuenta"; }

# los discos de mentira: A y B fijos, R removible
A=$T/discoA; B=$T/discoB; R=$T/memoriaR
mkdir -p "$A/Musica/Rock" "$A/otra/MUSICA" "$A/\$RECYCLE.BIN/S-1/musica" "$A/Datos viejos/Releasé" "$A/x/y/z/Rocola ñ" \
	"$B/dir con espacios/musica" "$B/Rocola" "$B/System Volume Information/musica" "$R/algo"
echo 1 > "$A/Datos viejos/Releasé/rocola_config.txt"
echo 1 > "$A/x/y/z/Rocola ñ/rocola_stats.txt"
echo 1 > "$A/Musica/rocola_config.txt"            # dentro de la musica: no cuenta
echo 1 > "$A/\$RECYCLE.BIN/S-1/rocola_config.txt" # en la Papelera: no cuenta
echo 1 > "$B/Rocola/rocola_sonoridad.txt"

enciende() { # un encendido: los tres discos (A, B y la memoria R)
	empieza
	procesa_disco sda1 AAAA "$A" 0
	procesa_disco sdb1 BBBB "$B" 0
	procesa_disco sdc1 RRRR "$R" 1
	guarda_pendiente
}
enciende_solo_fijos() { empieza; procesa_disco sda1 AAAA "$A" 0; procesa_disco sdb1 BBBB "$B" 0; guarda_pendiente; }
esperado_musica() { printf '%s\n' "$A/Musica" "$A/otra/MUSICA" "$B/dir con espacios/musica" "$R"; }
esperado_xp() { printf '%s\n' "$A/Datos viejos/Releasé" "$A/x/y/z/Rocola ñ" "$B/Rocola"; }
igual_a() { # lista de /run contra la esperada, sin importar el orden
	[ "$(sort "$1")" = "$($2 | sort)" ]
}
# prueba que corre una condicion y da 1 si se cumple
si() { if "$@"; then printf 1; else printf 0; fi; }
tiene() { grep -q "$1" "$2"; }
no_tiene() { ! grep -q "$1" "$2"; }
cmp_s() { cmp -s "$1" "$2"; }

echo "== a) sin memoria"
enciende > "$T/sal" 2>&1
prueba "a: musica como los find de hoy (sin Papelera ni System Volume Information)" "$(si igual_a "$LISTA" esperado_musica)"
prueba "a: carpetas de XP como los find de hoy" "$(si igual_a "$TODAS" esperado_xp)"
prueba "a: se llamo a find" "$(si test "$(llamadas)" -gt 0)"
prueba "a: se escribio la memoria de A y B" "$(si tiene "^V	AAAA	4" "$MEMORIA")$(si tiene "^V	BBBB	2" "$MEMORIA")"
prueba "a: la memoria no tiene el disco removible" "$(si no_tiene RRRR "$MEMORIA")"
prueba "a: rutas relativas en la memoria" "$(si tiene "^M	AAAA	Musica$" "$MEMORIA")"
cp "$LISTA" "$T/m1"; cp "$TODAS" "$T/x1"

echo "== b) con memoria valida"
reinicia_cuenta
enciende > "$T/sal" 2>&1
prueba "b: misma lista de musica (mismas lineas y orden)" "$(si cmp_s "$LISTA" "$T/m1")"
prueba "b: misma lista de XP (mismas lineas y orden)" "$(si cmp_s "$TODAS" "$T/x1")"
reinicia_cuenta
enciende_solo_fijos > "$T/sal2" 2>&1
prueba "b: A y B sin ninguna llamada a find" "$(si test "$(llamadas)" = 0)"
prueba "b: mensaje de la memoria" "$(si tiene 'sda1: musica y datos de XP de la memoria del arranque anterior (' "$T/sal2")"

echo "== c) se borra una carpeta recordada"
rm -rf "$A/otra/MUSICA"
reinicia_cuenta
enciende_solo_fijos > "$T/sal" 2>&1
prueba "c: vuelve al find" "$(si test "$(llamadas)" -gt 0)"
prueba "c: ya no sale la borrada" "$(si no_tiene 'otra/MUSICA' "$LISTA")"
prueba "c: la memoria se rehizo" "$(si no_tiene 'otra/MUSICA' "$MEMORIA")$(si tiene '^V	AAAA	3' "$MEMORIA")"
mkdir -p "$A/otra/MUSICA"; rm -f "$MEMORIA"; enciende > /dev/null 2>&1   # se repone y se rehace la memoria desde cero

echo "== d) carpeta nueva con memoria valida"
mkdir -p "$B/nueva/musica"
reinicia_cuenta
enciende_solo_fijos > "$T/sal" 2>&1
prueba "d: la nueva NO sale en este encendido" "$(si no_tiene 'nueva' "$LISTA")"
repasa > "$T/rep" 2>&1
prueba "d: --repasa la dice" "$(si tiene "en /dev/sdb1 hay ahora .*nueva/musica.*(se vera al siguiente encendido)" "$T/rep")"
prueba "d: deja la lista nueva" "$(si tiene 'nueva/musica' "$RUN/rocola-discos-nuevo.txt")"
prueba "d: no toca lo que se esta usando" "$(si no_tiene 'nueva' "$LISTA")"
prueba "d: no avisa de A (sin cambios)" "$(si no_tiene sda1 "$T/rep")"
prueba "d: la memoria se actualizo" "$(si tiene '^M	BBBB	nueva/musica' "$MEMORIA")$(si tiene '^V	BBBB	3' "$MEMORIA")"
reinicia_cuenta
enciende_solo_fijos > "$T/sal" 2>&1
prueba "d: en el siguiente encendido SI sale" "$(si tiene "$B/nueva/musica" "$LISTA")"
prueba "d: y sin find" "$(si test "$(llamadas)" = 0)"
repasa > "$T/rep" 2>&1
prueba "d: un repaso sin cambios no avisa" "$(si no_tiene 'hay ahora' "$T/rep")"

echo "== e) disco removible"
reinicia_cuenta
empieza; procesa_disco sdc1 RRRR "$R" 1; guarda_pendiente
n1=$(llamadas); reinicia_cuenta
empieza; procesa_disco sdc1 RRRR "$R" 1; guarda_pendiente
prueba "e: el removible siempre hace find" "$(si test "$n1" -gt 0)$(si test "$(llamadas)" -gt 0)"
prueba "e: sin carpeta musica sale entero" "$(si test "$(cat "$LISTA")" = "$R")"
prueba "e: no se guarda" "$(si no_tiene RRRR "$MEMORIA")"
# aunque la memoria tuviera su UUID, no se usa
printf 'V\tRRRR\t1\nM\tRRRR\talgo\n' >> "$MEMORIA"
reinicia_cuenta; empieza; procesa_disco sdc1 RRRR "$R" 1
prueba "e: ni con la memoria puesta a mano" "$(si test "$(llamadas)" -gt 0)$(si test "$(cat "$LISTA")" = "$R")"

echo "== f) memoria corrupta"
rm -rf "$B/nueva"
for caso in vacio basura sinruta uuidvacio cuentamala puntos solov; do
	case "$caso" in
		vacio) : > "$MEMORIA" ;;
		basura) printf 'hola\n\t\t\nM\n' > "$MEMORIA" ;;
		sinruta) printf 'V\tAAAA\t1\nM\tAAAA\n' > "$MEMORIA" ;;
		uuidvacio) printf 'V\t\t0\nM\t\tMusica\n' > "$MEMORIA" ;;
		cuentamala) printf 'V\tAAAA\t5\nM\tAAAA\tMusica\n' > "$MEMORIA" ;;
		puntos) printf 'V\tAAAA\t1\nM\tAAAA\t../etc\nV\tBBBB\t1\nM\tBBBB\t.\n' > "$MEMORIA" ;;
		solov) printf 'V\tAAAA\n' > "$MEMORIA" ;;
	esac
	reinicia_cuenta
	enciende > "$T/sal" 2> "$T/err"
	prueba "f/$caso: sale lo de siempre" "$(si igual_a "$LISTA" esperado_musica)$(si igual_a "$TODAS" esperado_xp)"
	prueba "f/$caso: con find" "$(si test "$(llamadas)" -gt 0)"
	prueba "f/$caso: sin errores" "$(si test ! -s "$T/err")"
	reinicia_cuenta
	enciende_solo_fijos > /dev/null 2>&1
	prueba "f/$caso: memoria rehecha y valida (siguiente encendido sin find)" "$(si test "$(llamadas)" = 0)"
done
# disco sin UUID: find y nada guardado
: > "$MEMORIA"; reinicia_cuenta; empieza; procesa_disco sda1 "" "$A" 0; guarda_pendiente
prueba "f: sin UUID: find y nada en la memoria" "$(si test "$(llamadas)" -gt 0)$(si test ! -s "$MEMORIA")"

echo "== g) UUID de un disco que hoy no esta"
printf 'V\tZZZZ\t2\nM\tZZZZ\tmusica\nX\tZZZZ\tdatos/Rocola\n' > "$MEMORIA"
enciende > /dev/null 2>&1
prueba "g: conserva las lineas del ausente" "$(si tiene '^V	ZZZZ	2' "$MEMORIA")$(si tiene '^M	ZZZZ	musica$' "$MEMORIA")$(si tiene '^X	ZZZZ	datos/Rocola$' "$MEMORIA")"
prueba "g: y escribe los presentes" "$(si tiene '^V	AAAA' "$MEMORIA")$(si tiene '^V	BBBB' "$MEMORIA")"
enciende_solo_fijos > /dev/null 2>&1; repasa > /dev/null 2>&1
prueba "g: tambien tras --repasa" "$(si tiene '^M	ZZZZ	musica$' "$MEMORIA")"

echo "== h) memoria que no se puede escribir"
MEMORIA_BUENA=$MEMORIA; MEMORIA=/proc/no/existe/memoria.txt
empieza; procesa_disco sda1 AAAA "$A" 0; guarda_pendiente > "$T/sal" 2>&1; rc=$?
prueba "h: no falla el arranque" "$(si test "$rc" = 0)$(si tiene 'se sigue sin ella' "$T/sal")"
MEMORIA=$MEMORIA_BUENA

echo
if [ "$MAL" = 0 ]; then echo "TODO BIEN"; else echo "$MAL MAL"; fi
[ "$MAL" = 0 ]
