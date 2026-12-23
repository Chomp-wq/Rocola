#!/bin/bash
# LA COMPILACION RAPIDA DEL SISTEMA (peticion del dueno del 7-11-2026: que las compilaciones sean mas rapidas). La mayoria de los cambios
# del sistema son scripts (el instalador, el actualizador...), el arranque del sistema instalado (initramfs), el menu de la
# memoria USB o el programa de la rocola: para eso no hace falta que Buildroot lo rehaga todo (unos 30 min). Esto toma la ultima version
# COMPLETA publicada (la «base») y le pone encima todo lo que cambio desde entonces: unos minutos.
#
#   rapida.sh decide BASE_SHA          dice «rapida» o «completa» (lo que cambio desde BASE_SHA, el commit de la base)
#   rapida.sh arma BASE_SHA BASE SALIDA   BASE: la carpeta con sistema.img.gz, disk.img.gz, bzImage e initrd.gz de la base;
#                                         SALIDA: donde deja sistema.img.gz, bzImage, initrd.gz, sha256.txt, disk.img.gz(.sha256)
#                                         (ROCOLA_SISTEMA_VERSION: el numero de esta version, en /etc/rocola-sistema-version)
#
# Lo que la rapida sabe poner (si cambio cualquier otra cosa del sistema -la configuracion de Buildroot, el nucleo, los paquetes,
# post-build.sh, el menu de UEFI...- hace falta la completa):
#   board/rocola/rootfs_overlay/   se copia entero encima (como Buildroot: root, u=rwX,go=rX) y se quita lo que se borro
#   board/rocola/initramfs/init    initrd.gz se rehace con el init nuevo (lo demas de dentro es de la base)
#   board/rocola/grub-bios.cfg     el menu de la memoria USB (/boot/grub/grub.cfg)
#   rocola/Xp                      EL PROGRAMA: la rocola traducida de XP (rocola-xp), el unico de Rocola OS desde el 14-11-2026
#                                  (BR2_PACKAGE_ROCOLA_XP=y en configs/rocola_a4_defconfig; sistema/INTEGRACION_ROCOLA_XP.md): se compila
#                                  (NativeAOT, perfil del A4) y va en /usr/lib/rocola-xp, si cambio (o lo que toma de rocola/Consola y
#                                  rocola/Motor: Gl.cs, Kms.cs y Botones.cs) o si la base no lo trae. rocola-consola ya NO se compila: el de
#                                  una base que lo traiga (sistema-36 y anteriores) se queda en /usr/bin sin usarse hasta la siguiente completa.
#   rocola/pulso                   EL PUENTE DE SONIDO DE SPOTIFY SOLOIST (rocola-pulso, nuestro libpulse.so.0; sistema/SPOTIFY_SOLOIST.md):
#                                  si esta en la configuracion (BR2_PACKAGE_ROCOLA_PULSO=y), se compila con el gcc del servidor (make -C
#                                  sistema/rocola/pulso todo) y va en /usr/lib/rocola-pulso, si cambio o si la base no lo trae; antes se
#                                  comprueba que da las funciones que busca Soloist (package/rocola-pulso/funciones.txt) y que no pide
#                                  una glibc mas nueva que la del sistema. (El paquete en si -package/rocola-pulso, Config.in, el
#                                  defconfig- pide la completa, como todo paquete; con «rapida_ya» se pone igual, por aqui.)
# y lo que no va dentro del sistema: los .md, casa/ (Rocola en casa: se quito el 4-12-2026; el patron se queda porque contra una base vieja
# sus archivos borrados aparecen en la diferencia y no deben pedir la completa), el resto de rocola/ (rocola-consola, retirado) y todo lo de fuera de
# sistema/.
set -e
REPO=$(cd "$(dirname "$0")/.." && pwd)
B=sistema/board/rocola
# rocola-xp (la traduccion de XP) va en el sistema si la configuracion lo pide (desde el 14-11-2026, si)
con_xp() { grep -q '^BR2_PACKAGE_ROCOLA_XP=y' "$REPO/sistema/configs/rocola_a4_defconfig"; }
con_pulso() { grep -q '^BR2_PACKAGE_ROCOLA_PULSO=y' "$REPO/sistema/configs/rocola_a4_defconfig"; }

# los archivos de sistema/ que cambiaron desde la base y que la rapida NO sabe poner
no_rapidos() {
	git -C "$REPO" diff --no-renames --name-only "$1" HEAD -- sistema | grep -v \
		-e '\.md$' -e '^sistema/casa/' -e '^sistema/rocola/' -e "^$B/rootfs_overlay/" -e "^$B/initramfs/init\$" -e "^$B/grub-bios.cfg\$" \
		-e '^sistema/rapida.sh$' | { if con_xp; then cat; else grep -v '^sistema/package/rocola-xp/'; fi; } || true
	# (el paquete de rocola-xp, si estuviera apagado, no cambiaria el sistema: no pediria la completa)
}

if [ "$1" = decide ]; then
	# sin la base en la historia (otra rama, historia reescrita) no se sabe que cambio: la completa
	if ! git -C "$REPO" merge-base --is-ancestor "$2" HEAD 2>/dev/null; then echo completa; exit 0; fi
	n=$(no_rapidos "$2")
	if [ -n "$n" ]; then echo "$n" | sed 's/^/necesita la completa: /' >&2; echo completa; else echo rapida; fi
	exit 0
fi

[ "$1" = arma ] || { echo "uso: rapida.sh decide BASE_SHA | arma BASE_SHA BASE SALIDA" >&2; exit 2; }
BASE_SHA=$2; BASE=$(cd "$3" && pwd); mkdir -p "$4"; SALIDA=$(cd "$4" && pwd)
# «rapida_ya» (RAPIDA_YA=1): se hace aunque haya cambios que piden la completa; esos (nucleo, paquetes...) no entran hasta la siguiente
if [ -n "$(no_rapidos "$BASE_SHA")" ]; then
	if [ "$RAPIDA_YA" = 1 ]; then no_rapidos "$BASE_SHA" | sed 's/^/rapida ya: no entra hasta la completa: /' >&2
	else echo "rapida.sh: hay cambios que necesitan la compilacion completa" >&2; exit 1; fi
fi
cambio() { git -C "$REPO" diff --no-renames --name-only "$BASE_SHA" HEAD -- "$@" | grep -q .; }
T=$(mktemp -d); M=$T/raiz
trap 'mountpoint -q "$M" && sudo umount "$M"; rm -rf "$T"' EXIT
mkdir -p "$M"

# 1. EL SISTEMA (rootfs.ext2 de la base), montado
gzip -dc "$BASE/sistema.img.gz" > "$T/sistema.img"
sudo mount -o loop "$T/sistema.img" "$M"

# 2. LO DE rootfs_overlay: entero encima, como lo pone Buildroot, y fuera lo que se borro desde la base
sudo rsync -a --chmod=u=rwX,go=rX --chown=0:0 --exclude .empty --exclude '*~' "$REPO/$B/rootfs_overlay/" "$M/"
git -C "$REPO" diff --no-renames --name-only --diff-filter=D "$BASE_SHA" HEAD -- "$B/rootfs_overlay" | while read -r f; do
	r=${f#"$B/rootfs_overlay"}; [ -e "$REPO/$f" ] || { echo "se quita $r"; sudo rm -f "$M$r"; }
done

# 2b. (la 59) LOS GUIONES, AL MENOS BIEN ESCRITOS, antes de compilar nada: la prueba de arranque del flujo (QEMU con el sistema solo) no pasa por el
# initramfs ni llega a la rocola, asi que un /init o un guion con una comilla de menos se publicaba y el bar no arrancaba. Con el sh de aqui y, si
# corre en este procesador, con el BusyBox del propio sistema (el que los corre en el bar)
bb_sis() { sudo "$M/lib/ld-linux-x86-64.so.2" --library-path "$M/lib:$M/usr/lib" "$M/bin/busybox" "$@"; }
[ "$(bb_sis echo bien 2>/dev/null)" = bien ] && con_bb=1 || con_bb=
nguiones=0
while read -r f; do
	nguiones=$((nguiones + 1))
	sh -n "$f" < /dev/null || { echo "rapida.sh: ${f#"$REPO/"} esta mal escrito (sh -n): no se publica" >&2; exit 1; }
	[ -n "$con_bb" ] || continue
	bb_sis ash -n "$f" < /dev/null && r=0 || r=$?
	if [ "$r" -gt 128 ]; then con_bb=; echo "guiones: el ash del sistema no corre entero en este procesador (codigo $r): se sigue solo con sh"   # (una senal no es un error del guion)
	elif [ "$r" != 0 ]; then echo "rapida.sh: ${f#"$REPO/"} esta mal escrito (el ash del sistema): no se publica" >&2; exit 1; fi
done < <(echo "$REPO/$B/initramfs/init"; grep -rlE -m1 '^#! ?/bin/(sh|ash)' "$REPO/$B/rootfs_overlay")
[ "$nguiones" -ge 10 ] || { echo "rapida.sh: solo se encontraron $nguiones guiones que revisar" >&2; exit 1; }
echo "guiones: $nguiones bien escritos (sh${con_bb:+ y el ash del sistema})"

# 3. EL MENU DE LA MEMORIA USB (post-build.sh lo copia igual)
sudo cp -f "$REPO/$B/grub-bios.cfg" "$M/boot/grub/grub.cfg"

# 4. EL ARRANQUE DEL SISTEMA INSTALADO: el initrd.gz de la base con el init de ahora
mkdir "$T/initrd"
(cd "$T/initrd" && gzip -dc "$BASE/initrd.gz" | sudo cpio -id --quiet)
sudo install -m 755 "$REPO/$B/initramfs/init" "$T/initrd/init"
(cd "$T/initrd" && sudo find . | sudo cpio -o -H newc --quiet | gzip -9) > "$T/initrd.gz"
sudo install -D -m 644 "$T/initrd.gz" "$M/usr/share/rocola/instalar/initrd.gz"

# 5. EL PROGRAMA: rocola-xp (la rocola traducida de XP), si esta en la configuracion: si cambio (o lo que toma de rocola-consola: Gl.cs,
# Kms.cs y Botones.cs) o la base no lo trae (sistema-36 y anteriores: ahi estaba rocola-consola). Lo mismo que el paquete rocola-xp de
# Buildroot (package/rocola-xp/rocola-xp.mk): el programa y, a su lado, libSkiaSharp.so (las demas bibliotecas -libmpv, libmpg123, ALSA,
# EGL/GLES, GBM, DRM- ya estan en la base), su version (/usr/lib/rocola-xp/version: lo que dice «rocola-xp --version», compilado con el
# numero de este sistema y su commit) y la cancion de prueba (/usr/share/rocola/prueba.mp3 y el disco «Rocola OS - Prueba», que ponia
# rocola-consola). (rocola-consola ya no se compila ni se pone: el de la base se queda sin usarse hasta la siguiente completa.)
if con_xp && { [ ! -x "$M/usr/lib/rocola-xp/rocola-xp" ] || cambio sistema/rocola/Xp sistema/rocola/Consola/Pantalla/Gl.cs sistema/rocola/Consola/Pantalla/Kms.cs sistema/rocola/Motor/Botones.cs; }; then
	echo "rocola-xp (la traduccion de XP): se compila"
	V=${ROCOLA_SISTEMA_VERSION:-0}; F=$(date +%s)
	C=${GITHUB_SHA:-$(git -C "$REPO" rev-parse HEAD 2>/dev/null)}; C=${C:-local}; C=${C:0:7}
	# (lo que dice la compilacion va a un archivo; si falla, su final sale en el registro de GitHub: es el unico programa de la rocola)
	(cd "$REPO/sistema/rocola/Xp" && DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 dotnet publish -c Release -r linux-x64 \
		-p:RocolaPerfil=a4 -p:RocolaVersion="$V" -p:RocolaCommit="$C" -p:RocolaFecha="$F" -o "$T/programa-xp" > "$T/publica-xp.txt" 2>&1) \
		|| { tail -n 60 "$T/publica-xp.txt" >&2; echo "rapida.sh: rocola-xp no compilo" >&2; exit 1; }
	esperada="rocola-xp programa $V ($C) compilado $F"
	linea=$(timeout 30 "$T/programa-xp/rocola-xp" --version 2>"$T/version-xp.txt") && rc=0 || rc=$?
	linea=$(echo "$linea" | head -1)
	# (la 59) si no contesta, solo se perdona que a ESTE procesador le falten las instrucciones del A4 (132, o lo que dice el programa al abrir); con
	# cualquier otra cosa no se publica: seria un programa que no abre
	if [ -z "$linea" ] && [ "$rc" != 132 ] && ! grep -qi 'instruction set' "$T/version-xp.txt"; then
		cat "$T/version-xp.txt" >&2; echo "rapida.sh: rocola-xp --version no contesta (codigo $rc): no se publica" >&2; exit 1; fi
	if [ -z "$linea" ]; then echo "rocola-xp: aqui no corre --version; se apunta la linea esperada: $esperada"; linea=$esperada
	elif [ "$linea" != "$esperada" ]; then echo "rapida.sh: rocola-xp --version dice «$linea» y se esperaba «$esperada»" >&2; exit 1; fi
	sudo install -D -m 755 "$T/programa-xp/rocola-xp" "$M/usr/lib/rocola-xp/rocola-xp"
	sudo install -D -m 644 "$T/programa-xp/libSkiaSharp.so" "$M/usr/lib/rocola-xp/libSkiaSharp.so"
	echo "$linea" | sudo tee "$M/usr/lib/rocola-xp/version" >/dev/null
	sudo install -D -m 644 "$REPO/sistema/rocola/Consola/prueba.mp3" "$M/usr/share/rocola/prueba.mp3"
	sudo install -D -m 644 "$REPO/sistema/rocola/Consola/prueba.mp3" "$M/rocola/musica/Rocola OS - Prueba/prueba.mp3"
	sudo mkdir -p "$M/rocola/datos"
	echo "rocola-xp: $linea"
fi

# 5b. EL PUENTE DE SONIDO DE SPOTIFY SOLOIST: rocola-pulso (nuestro libpulse.so.0), si esta en la configuracion: si cambio o la base no lo
# trae (sistema-37 y anteriores). Lo mismo que el paquete de Buildroot (package/rocola-pulso/rocola-pulso.mk), con el gcc del servidor
# (Ubuntu 24.04: glibc 2.39; el sistema trae la 2.42) y para cualquier x86-64 (el A4 y QEMU). Se comprueba antes de ponerlo: que da TODAS
# las funciones que busca Soloist y que no pide ninguna version de glibc que no este en el sistema (si no, Soloist no lo podria cargar y
# no sonaria nada de Spotify). (Soloist no va en el sistema: lo baja la rocola.)
if con_pulso && { [ ! -f "$M/usr/lib/rocola-pulso/libpulse.so.0" ] || cambio sistema/rocola/pulso; }; then
	echo "rocola-pulso (el sonido de Spotify Soloist): se compila"
	P=$T/pulso; cp -a "$REPO/sistema/rocola/pulso" "$P"
	make -C "$P" limpia > /dev/null 2>&1 || true   # (lo compilado a mano en la carpeta, fuera: se compila todo aqui)
	make -C "$P" CC=gcc CFLAGS="-O2 -g0 -pipe -fPIC -march=x86-64 -mtune=generic" todo > "$T/pulso.txt" 2>&1 \
		|| { tail -n 40 "$T/pulso.txt" >&2; echo "rapida.sh: rocola-pulso no compilo" >&2; exit 1; }
	L=$P/libpulse.so.0
	[ -f "$L" ] || { echo "rapida.sh: rocola-pulso no dejo libpulse.so.0" >&2; exit 1; }
	da=$(nm -D --defined-only "$L" | awk '$2 ~ /^[TtWiI]$/ {sub(/@.*/, "", $3); print $3}')
	n=0; for f in $(grep -v '^#' "$REPO/sistema/package/rocola-pulso/funciones.txt"); do
		echo "$da" | grep -qx "$f" || { echo "rapida.sh: rocola-pulso no da $f (Soloist la busca)" >&2; exit 1; }; n=$((n + 1))
	done
	hay=$(for b in "$M"/lib/libc.so.6 "$M"/lib/libm.so.6; do objdump -T "$b" 2>/dev/null; done | grep -o 'GLIBC_[0-9][0-9.]*' | sort -u) || true
	[ -n "$hay" ] || { echo "rapida.sh: no se encontro la libc del sistema ($M/lib/libc.so.6) para comprobar rocola-pulso" >&2; exit 1; }
	pide=$(objdump -T "$L" | grep -o 'GLIBC_[0-9][0-9.]*' | sort -u) || true
	for v in $pide; do echo "$hay" | grep -qx "$v" || { echo "rapida.sh: rocola-pulso pide $v y el sistema no la tiene" >&2; exit 1; }; done
	strip --strip-unneeded "$L"
	sudo install -D -m 755 "$L" "$M/usr/lib/rocola-pulso/libpulse.so.0"
	echo "rocola-pulso: libpulse.so.0 con las $n funciones que busca Soloist; glibc hasta $(echo "$pide" | sort -V | tail -1 | grep . || echo '(ninguna)') (el sistema trae hasta $(echo "$hay" | sort -V | tail -1))"
fi

# 6. LA VERSION
echo "${ROCOLA_SISTEMA_VERSION:-0}" | sudo tee "$M/etc/rocola-sistema-version" >/dev/null
sync; sudo umount "$M"
sudo e2fsck -fy "$T/sistema.img" >/dev/null 2>&1 || [ $? -le 1 ] || { echo "rapida.sh: el sistema quedo con errores" >&2; exit 1; }

# 7. LA MEMORIA USB: el disk.img de la base con el sistema nuevo en su particion 1 (el mismo tamano; GRUB, el nucleo y la de UEFI no
# cambian)
gzip -dc "$BASE/disk.img.gz" > "$T/disk.img"
read -r inicio sectores < <(python3 -c "
import struct,sys; d=open(sys.argv[1],'rb').read(512); s,n=struct.unpack('<II',d[454:462]); print(s,n)" "$T/disk.img")
[ $((sectores * 512)) -eq "$(stat -c %s "$T/sistema.img")" ] || { echo "rapida.sh: la particion 1 de disk.img no mide lo que el sistema" >&2; exit 1; }
dd if="$T/sistema.img" of="$T/disk.img" bs=512 seek="$inicio" conv=notrunc status=none

# 8. LO QUE SE PUBLICA (los mismos archivos que la completa)
gzip -9c "$T/sistema.img" > "$SALIDA/sistema.img.gz"; rm -f "$T/sistema.img"
cp "$BASE/bzImage" "$SALIDA/bzImage"
cp "$T/initrd.gz" "$SALIDA/initrd.gz"
(cd "$SALIDA" && sha256sum sistema.img.gz bzImage initrd.gz > sha256.txt)
gzip -9c "$T/disk.img" > "$SALIDA/disk.img.gz"
(cd "$SALIDA" && sha256sum disk.img.gz > disk.img.gz.sha256)
mv "$T/disk.img" "$SALIDA/disk.img"   # para la prueba de arranque (no se publica)
echo "rapida.sh: listo en $SALIDA"
