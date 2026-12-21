#!/bin/bash
# LA PRUEBA DEL /init DEL SISTEMA INSTALADO (initramfs/init) sin QEMU: una raiz aparte con el BusyBox (ROCOLA_BUSYBOX; el 1.37 del sistema) y
# programas de mentira (mount, losetup, e2fsck, ntfsck, reboot...: nada se monta de verdad ni se reinicia), en su propio espacio de procesos y de
# montajes. Hace falta ser root. Cada comprobacion dice BIEN o MAL y al final cuantas. ROCOLA_INIT=otro init para compararlo.
AQUI=$(cd "$(dirname "$0")" && pwd); REPO=$(cd "$AQUI/../../../.." && pwd)
INIT=${ROCOLA_INIT:-$REPO/sistema/board/rocola/initramfs/init}
BB=${ROCOLA_BUSYBOX:-$(command -v busybox)}; [ -x "$BB" ] || { echo "hace falta busybox (ROCOLA_BUSYBOX)"; exit 1; }
T=$(mktemp -d); trap 'rm -rf "$T"' EXIT
BIEN=0; MAL=0
ok() { if [ "$1" = "$2" ]; then BIEN=$((BIEN + 1)); echo "  BIEN: $3 [$1]"; else MAL=$((MAL + 1)); echo "  MAL: $3 [sale «$1», se esperaba «$2»]"; fi; }
si() { if "$@" >/dev/null 2>&1; then echo si; else echo no; fi; }
# arma: una raiz nueva en $R
arma() {
	R=$T/r; rm -rf "$R"
	mkdir -p "$R"/{bin,lib,lib64,dev,proc/fs/ntfs3/sda1,proc/sys/kernel,sys/class/block/sda1,etc,disco,raiz}
cp "$BB" "$R/bin/busybox"; ln -s busybox "$R/bin/sh"
for l in $(ldd "$BB" | grep -o '/[^ ]*'); do cp -L "$l" "$R/lib/"; cp -L "$l" "$R/lib64/" ; mkdir -p "$R$(dirname $l)"; cp -L "$l" "$R$l"; done
cp "$INIT" "$R/init"; chmod 755 "$R/init"
: > "$R/log"; : > "$R/dev/console"; mknod "$R/dev/null" c 1 3; chmod 666 "$R/dev/null"; mknod "$R/dev/zero" c 1 5
echo basura > "$R/dev/sda1"; : > "$R/dev/loop0"; : > "$R/dev/loop1"; : > "$R/dev/loop2"
touch "$R/sys/class/block/sda1/partition" "$R/proc/uptime" "$R/proc/mounts"
echo "BOOT_IMAGE=/rocola-os/b/bzImage rocola.slot=b rocola.disco=1234ABCD console=tty1 quiet loglevel=3 panic=10" > "$R/proc/cmdline"
# los discos: ntfs (la musica), sis (la imagen del sistema) y dat (datos.img)
mkdir -p "$R/ntfs/rocola-os/a" "$R/ntfs/rocola-os/b" "$R/sis/rocola/datos" "$R/sis/dev" "$R/sis/etc" "$R/dat/xp"
echo x > "$R/ntfs/rocola-os/a/sistema.img"; echo x > "$R/ntfs/rocola-os/b/sistema.img"; echo 58 > "$R/ntfs/rocola-os/a/version"; echo 59 > "$R/ntfs/rocola-os/b/version"
printf 'set rocola_slot=b\nset rocola_otro=a\n' > "$R/ntfs/rocola-os/arranque.cfg"
truncate -s 20480M "$R/ntfs/rocola-os/datos.img"; echo 59 > "$R/sis/etc/rocola-sistema-version"
echo clean > "$R/est.ntfs"; echo 0 > "$R/e2.p"; echo 0 > "$R/e2.fy"
m() { cat > "$R/bin/$1"; chmod 755 "$R/bin/$1"; }
m mount <<'M'
#!/bin/sh
echo "mount $*" >> /log
t=; o=; d=; m=; mv=
while [ $# -gt 0 ]; do case $1 in -t) t=$2; shift 2 ;; -o) o=$2; shift 2 ;; --move) mv=1; shift ;; *) if [ -z "$d" ]; then d=$1; else m=$1; fi; shift ;; esac; done
[ -n "$mv" ] && exit 0
case $t in
	devtmpfs|proc|sysfs) exit 0 ;;
	ntfs3) s=$(cat /est.ntfs)
		case ",$o," in *,ro,*|*,force,*) ;; *) [ "$s" = dirty ] && exit 32 ;; esac
		printf '3.1\n4096\n1\n1\n1\n%s\n%s\n' "$s" "$s" > /proc/fs/ntfs3/sda1/volinfo
		exec busybox mount -o bind /ntfs "$m" ;;
	ext4) case $d in /dev/loop0) s=/sis ;; *) s=/dat ;; esac
		[ -e "/falla.${d##*/}" ] && exit 32
		[ "$d" = /dev/loop1 ] && echo "/dev/loop1 $m ext4 rw 0 0" >> /proc/mounts
		exec busybox mount -o bind $s "$m" ;;
esac
exit 1
M
m umount <<'M'
#!/bin/sh
echo "umount $*" >> /log
case "$1" in /proc|/sys) exit 0 ;; esac
exec busybox umount "$@"
M
m losetup <<'M'
#!/bin/sh
echo "losetup $*" >> /log; exit 0
M
m blkid <<'M'
#!/bin/sh
echo '/dev/sda1: UUID="1234ABCD" TYPE="ntfs"'
M
m hwclock <<'M'
#!/bin/sh
echo "hwclock $*" >> /log
M
m reboot <<'M'
#!/bin/sh
echo "reboot $* (probando=$(cat /ntfs/rocola-os/probando 2>/dev/null))" >> /log; kill -9 $PPID; sleep 1
M
m switch_root <<'M'
#!/bin/sh
echo "SWITCH_ROOT $*" >> /log
M
m killall <<'M'
#!/bin/sh
echo "killall $*" >> /log
M
m e2fsck <<'M'
#!/bin/sh
echo "e2fsck $*" >> /log; case "$1" in -p) exit $(cat /e2.p) ;; -fy) exit $(cat /e2.fy) ;; esac; exit 0
M
m sync <<'M'
#!/bin/sh
echo sync >> /log
M
m sleep <<'M'
#!/bin/sh
exec busybox sleep 0.03
M
# ntfsck de mentira: /ntfsck.guion dice, por linea, el codigo de cada llamada («D» = pegado: no sale en 6 s; «=limpio» deja el disco limpio)
m ntfsck <<'M'
#!/bin/sh
echo "ntfsck $*" >> /log
l=$(head -1 /ntfsck.guion); sed -i 1d /ntfsck.guion
case $l in
	D) echo "pegado"; exec busybox sleep 6 ;;
	*=limpio) echo clean > /est.ntfs; exit ${l%%=*} ;;
	*) exit ${l:-8} ;;
esac
M
}
# corre: /init en su propio espacio de montajes y procesos (no es el PID 1: el reboot de mentira lo mata)
corre() {
	timeout 60 unshare -m -p -f --propagation private bash -c '
R=$1; mount --bind "$R" "$R"; mount --bind /proc/uptime "$R/proc/uptime"
( cd "$R"; exec env -i PATH=/sbin:/usr/sbin:/bin:/usr/bin HOME=/ TERM=linux chroot "$R" /init ) > "$R.sale" 2>&1
echo "salio $?" >> "$R/log"' _ "$R"
}
sis() { grep -c "$1" "$R/ntfs/rocola-os/sistema.txt" 2>/dev/null || echo 0; }

echo "=== (sistema-bug-1) lo aprendido no monta"
arma; : > "$R/falla.loop1"; corre
ok "$(si test -f "$R/dev/rocola-sin-aprendido")" si "queda la marca para S99rocola"
ok "$(si grep -q SWITCH_ROOT "$R/log")" si "y arranca igual"
ok "$(sis 'sin lo aprendido')" 1 "en sistema.txt (el disco esta sano)"
arma; corre
ok "$(si test -f "$R/dev/rocola-sin-aprendido")" no "con datos.img montado no hay marca"
echo "=== (sistema-bug-3) con el disco «sin revisar» no se escribe en el"
arma; : > "$R/falla.loop1"; echo dirty > "$R/est.ntfs"; printf '8\n' > "$R/ntfsck.guion"; corre
ok "$(si grep -q 'force' "$R/log")" si "el disco se monto a la fuerza"
ok "$(si test -f "$R/dev/rocola-sin-aprendido")" si "queda la marca"
ok "$(sis 'sin lo aprendido')" 0 "y ni un renglon en sistema.txt"
ok "$(si grep -q SWITCH_ROOT "$R/log")" si "y arranca igual"
echo "=== RESUMEN: $BIEN BIEN, $MAL MAL"
[ $MAL = 0 ]
