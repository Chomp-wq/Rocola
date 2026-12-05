# Un revisor de NTFS en Linux: ntfsck (ntfsprogs-plus), BORRADOR (5-12-2026, sin activar)

El punto 3 de la decisión del dueño del 5-12-2026: «de respaldo, un revisor de NTFS de Linux para que, si aun así queda marcado, Rocola OS
lo revise sola». Investigado y probado fuera de la rocola; NO va en el sistema todavía: no viene en Buildroot 2026.02.3 (ahí solo está
ntfs-3g con `ntfsfix`, que solo quita la marca y no revisa nada), así que es un paquete propio y pide la COMPILACIÓN COMPLETA.

- Qué es: `ntfsck` de ntfsprogs-plus (https://github.com/ntfsprogs-plus/ntfsprogs-plus), basado en ntfs-3g. GPL-2.0 o posterior
  (libntfs, LGPL-2.0 o posterior). Probado el commit 3fe890434082973aa98fd441d65ae84e5d6e5fc8 (26-8-2026). autotools; para ntfsck no
  pide ninguna biblioteca (solo libc: la que ya va al initramfs con e2fsck). 406 KB.
- Códigos: 0 limpio, 1 arregló algo, 4 quedan errores, 8 no pudo trabajar. `-n` revisa sin tocar, `-a` arregla sin preguntar.
- Lo probado (en esta máquina, imágenes de 64 MB a 1,5 GB hechas con mkntfs, y en QEMU con el núcleo de la rocola y BusyBox 1.37):
  la marca de un apagón con ntfs3 escribiendo (9 cortes: siempre solo la marca y `$MFTMirr` distinto en el registro 3) la revisa, la
  quita y después ntfs3 monta sin force; daños hechos a mano en `$Bitmap`, un índice de carpeta y el registro 0 del MFT los arregla sin
  perder nada; un registro del MFT a medio escribir lo quita (ese archivo se pierde); el sector de arranque a ceros NO lo arregla.
  `ntfsfix` no ve ninguno de esos daños.
- Lo que NO está probado: el disco real del bar (cientos de GB), un corte de luz a media revisión, el A4, y el paquete dentro de
  Buildroot (el hash del tar de GitHub queda PENDIENTE: se calcula en la primera compilación).
- Cómo iría (CAMBIOS_PARA_EL_SISTEMA.md): el paquete en sistema/package, `BR2_PACKAGE_NTFSPROGS_PLUS=y`, post-build.sh lo copia al
  initramfs, y el init, con el disco marcado, primero `ntfsck -n` y solo si sale 0 o 1, `ntfsck -a`, con tope de tiempo y la salida en
  sistema.txt; si sale 4 u 8, como hoy (sin escribir nada nuevo en el disco), y nunca con force para crear nada.
- Con el espacio de Rocola OS (initramfs/init, 5-12-2026) el disco casi nunca debería quedar marcado: esto es el respaldo.

Los guiones de prueba (`hace.sh`, `dano.py`, `sucio.py`, `flag.py`, `prueba.sh`) son los que se usaron; esperan sus rutas de trabajo.
