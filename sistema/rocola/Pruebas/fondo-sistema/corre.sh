#!/bin/bash
# corre.sh NOMBRE DISCO.img "linea del nucleo extra" : un arranque en QEMU (sin KVM) con el nucleo NUCLEO= y irf.cpio.gz.
# env: CORTA_EN="texto" y CORTA_TRAS=seg -> kill -9 de QEMU (un corte de luz) CORTA_TRAS s despues de ver ese texto en la consola serie;
#      TOPE=seg (de fabrica 900); QEMU_EXTRA="..." (p. ej. -device i6300esb -watchdog-action reset); REINICIA=1: sin -no-reboot (para el
#      vigilante: cada reinicio cuenta) y se acaba con «##PX## FIN» o el tope; MEM=MB (de fabrica 1024)
cd "$(dirname "$0")"
N=$1; D=$2; EXTRA=$3
UUID=$(cat "$D.uuid"); S=serie-$N.txt; rm -f $S; TOPE=${TOPE:-900}; T0=$(date +%s)
NR=-no-reboot; [ -n "$REINICIA" ] && NR=
qemu-system-x86_64 -m ${MEM:-1024} -smp 2 -cpu qemu64 -kernel "${NUCLEO:?pon NUCLEO=el bzImage}" -initrd irf.cpio.gz \
  -append "console=ttyS0 loglevel=4 rocola.disco=$UUID rocola.slot=a rocola.datos_mb=256 $EXTRA" \
  -drive file=$D,format=raw,if=ide,cache=writeback -display none -serial file:$S -monitor none $NR $QEMU_EXTRA &
Q=$!; vio=
while kill -0 $Q 2>/dev/null; do
  sleep 0.5; t=$(date +%s)
  if [ -n "$CORTA_EN" ]; then
    [ -z "$vio" ] && grep -aqF -- "$CORTA_EN" $S 2>/dev/null && vio=$t
    if [ -n "$vio" ] && [ $((t - vio)) -ge "$CORTA_TRAS" ]; then kill -9 $Q; echo "[corre] $N: CORTE (kill -9) a los $((t - vio)) s de «$CORTA_EN»"; break; fi
  fi
  if grep -aq "##PX## FIN" $S 2>/dev/null; then sleep 1; kill -9 $Q 2>/dev/null; break; fi
  if [ $((t - T0)) -gt $TOPE ]; then echo "[corre] $N: TOPE"; kill -9 $Q; break; fi
done
wait $Q 2>/dev/null; echo "[corre] $N duro $(( $(date +%s) - T0 )) s"
