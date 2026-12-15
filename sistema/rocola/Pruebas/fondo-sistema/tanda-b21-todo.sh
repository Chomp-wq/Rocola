#!/bin/bash
# tanda-b21-todo.sh : B21 sin depender de Windows XP (15-12-2026): -a arregla todo lo que -n encontro y otro -n lo confirma.
# Muchos cortes en 1 GB (para dar con los apagones que dejan algo mas que el espejo del MFT), unos en 4 GB y unos a media revision.
cd "$(dirname "$0")"
{
for v in 1 2 3; do for K in 2 3 4 5 6 7 8 9 10 11 12; do ./ciclo.sh t1g-$K-$v d1g.img $K; done; done
for K in 3 5 7 9; do ./ciclo.sh t4g-$K d4g.img $K; done
for CR in 1 2 3 4; do ./ciclo.sh tr16g-$CR d16g.img 5 $CR; done
} 2>&1 | tee resultados-b21-todo.txt
echo TANDA-FIN >> resultados-b21-todo.txt
