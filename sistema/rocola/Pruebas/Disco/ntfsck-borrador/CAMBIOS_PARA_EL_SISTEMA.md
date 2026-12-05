# Lo que hay que añadir (borrador, nada aplicado al repositorio)

## 1. sistema/Config.in  (el menú de paquetes propios)
    source "$BR2_EXTERNAL_ROCOLA_PATH/package/ntfsprogs-plus/Config.in"
(y copiar la carpeta package/ntfsprogs-plus a sistema/package/; external.mk ya incluye todos los *.mk)

## 2. sistema/configs/rocola_a4_defconfig
    # NTFS: ntfsck (ntfsprogs-plus) revisa y arregla el NTFS que un corte de luz dejo «sucio»
    BR2_PACKAGE_NTFSPROGS_PLUS=y
(ntfs-3g con ntfsprogs sigue como esta; ntfsck no choca: se llama distinto y solo se instala ese archivo)
Pide la compilacion COMPLETA (paquete nuevo).

## 3. sistema/board/rocola/post-build.sh, junto al bloque de e2fsck (ya copia ld-linux, libc, libm y libresolv al initramfs)
    # ntfsck (ntfsprogs-plus) para revisar el NTFS «sucio» al arrancar sin esperar a Windows XP. Solo necesita libc (ya copiada arriba).
    if [ -x "$TARGET_DIR/usr/sbin/ntfsck" ]; then
        cp -L "$TARGET_DIR/usr/sbin/ntfsck" "$I/bin/"
    fi
(comprobado con ldd: la version dinamica solo pide libc.so.6; 406 KB sin simbolos. La estatica -LDFLAGS=-all-static- mide 1,3 MB y no pide nada.)

## 4. initramfs/init (idea, NO probada con el init real): en monta(), antes de montar con escritura
    if ntfsck -C "$1" >/dev/null 2>&1; then :; else   # -C sale 4 si esta sucio
        ntfsck -a "$1" > /run/ntfsck.txt 2>&1; r=$?     # 0 o 1 = quedo bien; otro = no tocar, montar con force como hoy o dejar solo lectura
    fi
Ojo: -C sale 0 limpio / 4 sucio; ntfsck -a sale 0 (nada), 1 (arreglo algo), 4 (quedan errores), 8 (no pudo trabajar). Poner un tope de tiempo (timeout 600).
