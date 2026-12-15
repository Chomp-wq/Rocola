#!/bin/bash
# tanda-b21.sh : la tanda de B21 que va en el INFORME: cortes a media escritura en discos de 1, 4 y 16 GB, y cortes a media revision (16 GB)
cd "$(dirname "$0")"
{
for K in 2 3 4 5 6 8 10 12; do ./ciclo.sh e1g-$K d1g.img $K; done
for K in 2 4 6 8 10; do ./ciclo.sh e4g-$K d4g.img $K; done
for K in 3 6 9 12; do ./ciclo.sh e16g-$K d16g.img $K; done
for CR in 1 2 3 4 5 1 2 3; do ./ciclo.sh r16g-$CR-$RANDOM d16g.img 5 $CR; done
for CR in 1 2; do ./ciclo.sh r4g-$CR d4g.img 5 $CR; done
} 2>&1 | tee resultados-b21.txt
echo TANDA-FIN >> resultados-b21.txt
