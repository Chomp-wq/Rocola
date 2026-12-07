#!/usr/bin/env python3
# SISTEMA3 de la 55 (sistema/rocola/Pruebas/Disco/datos-sincrono/LEEME.md): /rocola/datos SIN dirsync y con el atributo +D (chattr) solo donde el
# estado importa. En QEMU con el nucleo de la rocola: un corte de luz (quit del monitor) 0,5 s despues del 5.o guardado de XP.
#   prueba.py MODO...   MODO: dirsync (como la 54), nada (control: sin dirsync ni +D: pierde el 5.o), D (la 55), persiste (+D visto en otro
#                       arranque), idem (idempotente y heredado), tiempo (crear+renombrar en grande y en xp, con dirsync y con +D)
#   Variables: ROCOLA_TRABAJO (donde estan bb48w/salida-qemu/target/bin/busybox del sistema y la carpeta de trabajo), KERNEL (un bzImage 6.12 de la rocola),
#   TRABAJO (donde se arma, /tmp/datos-sincrono). Hace falta root (mount -o loop), qemu-system-x86_64, mkfs.ext4 y cpio. Prueba la funcion REAL
#   datos_sincrono de board/rocola/initramfs/init (la saca por sus marcas).
import os, re, subprocess, sys, time, socket, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
REPO_INIT = os.path.abspath(os.path.join(AQUI, "../../../../board/rocola/initramfs/init"))
KERNEL = os.environ.get("KERNEL", "/root/rocola-trabajo/v53/R/qemu/bzImage")
BB = os.environ.get("BUSYBOX", os.path.join(os.environ.get("ROCOLA_TRABAJO", "/root/rocola-trabajo"), "bb48w/salida-qemu/target/bin/busybox"))
A = os.environ.get("TRABAJO", "/tmp/datos-sincrono")
def sh(c): subprocess.run(c, shell=True, check=True)
def prepara():
    # la raiz de la prueba: el BusyBox del sistema (y sus bibliotecas) y el init de la prueba
    sh("rm -rf %s/ini && mkdir -p %s/ini/bin %s/ini/lib %s/ini/dev %s/ini/proc %s/ini/sys %s/ini/run %s/ini/raiz/rocola/datos" % ((A,) * 8))
    sh("cp %s %s/ini/bin/busybox && cp %s/init-prueba.sh %s/ini/init && chmod +x %s/ini/init" % (BB, A, AQUI, A, A))
    sh("for l in $(ldd %s | grep -o '/[^ ]*'); do cp -L $l %s/ini/lib/; done; ln -s lib %s/ini/lib64; true" % (BB, A, A))
def funcion():
    t = open(REPO_INIT).read()
    m = re.search(r"# >>> datos_sincrono\n(.*?)\ndatos_sincrono\n# <<< datos_sincrono", t, re.S)
    open(A + "/ini/datos_sincrono.sh", "w").write(m.group(1) + "\n")
    sh("cd %s/ini && find . | cpio -o -H newc --quiet | gzip > ../ini.cpio.gz" % A)
def disco():
    img = A + "/disco.img"
    if os.path.exists(img): os.remove(img)
    sh("truncate -s 128M %s && mkfs.ext4 -q -F %s" % (img, img))
    m = A + "/m"
    sh("mkdir -p %s && mount -o loop %s %s && mkdir -p %s/xp %s/grande/ia-xp/rocola_miniaturas %s/xp/mesa-cache %s/xp/rocola_spotify_cache && echo v=0 > %s/xp/estado && echo png > %s/grande/ia-xp/rocola_miniaturas/m1.png && sync && umount %s" % (m, img, m, m, m, m, m, m, m, m))
def corre(modo, extra="", corta=None):
    mon = A + "/mon.sock"
    if os.path.exists(mon): os.remove(mon)
    p = subprocess.Popen(["qemu-system-x86_64", "-accel", "tcg", "-cpu", "max", "-smp", "2", "-m", "512M", "-kernel", KERNEL, "-initrd", A + "/ini.cpio.gz",
        "-append", "console=ttyS0 rdinit=/init modo=%s %s loglevel=3 panic=1" % (modo, extra), "-drive", "file=%s/disco.img,format=raw,if=virtio" % A,
        "-nographic", "-no-reboot", "-monitor", "unix:%s,server,nowait" % mon, "-serial", "stdio"], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
    salida = []; t0 = time.time()
    while True:
        l = p.stdout.readline()
        if not l: break
        salida.append(l.rstrip())
        if corta and corta in l:
            time.sleep(0.5)     # el corte a los 0,5 s
            s = socket.socket(socket.AF_UNIX); s.connect(mon); s.recv(1000); s.sendall(b"quit\n"); time.sleep(0.2); s.close()
            break
        if time.time() - t0 > 600: p.kill(); break
    p.wait(timeout=30)
    return [x for x in salida if re.search(r"(MONTADO|LISTO|ESTADO|ATTR|TIEMPO|FIN|^-|\(un|FALLO)", x)]
os.makedirs(A, exist_ok=True); prepara(); funcion()
for modo in sys.argv[1:]:
    if modo in ("dirsync", "nada", "D"):
        disco()
        r1 = corre(modo, corta="LISTO 5")
        r2 = corre("mira")
        print("=== %s: guardado y corte; despues de volver a prender:" % modo); print("\n".join(r1 + r2), flush=True)
    elif modo == "tiempo":
        for opc in ("dirsync", "D"):
            disco(); r = corre("tiempo", "opc=" + opc); print("=== tiempo %s" % opc); print("\n".join(r), flush=True)
    elif modo == "idem":
        disco(); print("=== idem"); print("\n".join(corre("idem")), flush=True)
    elif modo == "persiste":   # +D puesto en un arranque, visto en el siguiente (otro arranque y otro corte)
        disco(); corre("D", corta="LISTO 5"); print("=== persiste"); print("\n".join(corre("mira")), flush=True)
