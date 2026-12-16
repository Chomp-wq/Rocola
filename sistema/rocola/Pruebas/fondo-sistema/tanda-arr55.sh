#!/bin/bash
# tanda-arr55.sh: los caminos nuevos de B21 (ARR55) en QEMU: el tope que se duplica, el corte con KILL, dejar de intentar tras 3 cortes, el espejo
# desigual que ntfsck -n da por bueno y la firma NTFS. Necesita lo de armar.sh (BB, NK, BR, REPO) y NUCLEO=bzImage; despues de armar.sh hay que
# cambiar el ntfsck del initramfs por lento.sh (el de verdad queda como ntfsck.real; lo hace «arma_lento» de abajo). lento.sh obedece:
# px.lento=S (tarda S s en -a), px.lenton=S (en -n), px.sordo=1 (ignora TERM: hace falta el KILL de «timeout -k») y px.n0=1 (-n sale 0).
cd "$(dirname "$0")"
: "${NUCLEO:?}"
arma_lento() { rm -rf irf2; mkdir irf2; (cd irf2 && zcat ../irf.cpio.gz | cpio -id --quiet); mv irf2/bin/ntfsck irf2/bin/ntfsck.real; cp lento.sh irf2/bin/ntfsck
  cp "${REPO:-../../../..}/sistema/board/rocola/initramfs/init" irf2/init; (cd irf2 && find . | cpio -o -H newc --quiet | gzip -1 > ../irf.cpio.gz); }
muestra() { tr -d '\r' < serie-$1.txt | grep -a "PX##\|Revis\|no se reviso" | cut -c1-300 | grep -v "|     \|sin vigilante\|no tiene vigilante" | tail -${2:-6}; }
[ -f base1g.img ] || ./disco.sh base1g.img 1024 3000
arma_lento
nuevo() { cp --sparse=always base1g.img $1.img; cp base1g.img.uuid $1.img.uuid; }
echo "== 1) -a cortado con KILL (ignora TERM), tope explicito 5 s; luego sin tope explicito: el doble"
nuevo t; CORTA_EN="##PX## ESCRIBIENDO" CORTA_TRAS=6 ./corre.sh c1 t.img "px.fase=escribe" > /dev/null
./corre.sh c2 t.img "px.fase=ve rocola.ntfsck_tope=5 px.lento=60 px.sordo=1" > /dev/null; muestra c2 4
./corre.sh c3 t.img "px.fase=ve" > /dev/null; muestra c3 4
echo "== 2) tres cortes seguidos: se deja de intentar; con tope explicito se fuerza"
nuevo u; CORTA_EN="##PX## ESCRIBIENDO" CORTA_TRAS=6 ./corre.sh d1 u.img "px.fase=escribe" > /dev/null
for k in 1 2 3; do ./corre.sh d2$k u.img "px.fase=ve rocola.ntfsck_tope=3 px.lento=60" > /dev/null; done; muestra d23 3
./corre.sh d3 u.img "px.fase=ve" > /dev/null; muestra d3 3
./corre.sh d4 u.img "px.fase=ve rocola.ntfsck_tope=900" > /dev/null; muestra d4 3
echo "== 3) espejo desigual SIN marca con ntfsck -n 0: no se corre -a y la segunda vez ni se revisa"
nuevo e; ./espejo.sh e.img
./corre.sh e1 e.img "px.fase=ve px.n0=1" > /dev/null; muestra e1 3
./corre.sh e2 e.img "px.fase=ve px.n0=1" > /dev/null; echo "   revisiones en la segunda vez: $(grep -ac 'Revisando el disco' serie-e2.txt)"
