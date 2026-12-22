# cielo59: cuanto pesa el cielo (la 59, «Cielo, luna y vidrio»)

`bash pesa.sh PROGRAMA_ANTES PROGRAMA_NUEVO [SALIDA]` corre la rocola entera fuera de pantalla en escenas cortas y fijas (clima x hora; `extendido`
= el cielo grande tras pedir una cancion, `pared` = sin tocar nada) y saca: Mpx que rellenan los triangulos por cuadro, dibujos, y ms de procesador
del hilo de la pantalla, media / p99 / maximo, antes y nuevo. No toca ni recompila el programa: `mide_gl.c` se carga con LD_PRELOAD.

- Los Mpx y los dibujos no dependen de la carga de la maquina (solo cuentan los cuadros que repintan; los de solo componer se apartan). El mismo
  programa dos veces difiere menos de 1 % (estrellas fugaces y azar): por eso «cabe» admite +0,5 % en la media y +1 % en el p99.
- Los ms son de llvmpipe (los vertices en el hilo de la pantalla): solo para comparar, alternando (`TIEMPOS=3`), nunca para el A4.
- Los Mpx no dicen lo que cuesta cada pixel (una textura es mas cara que un color de vertice).
- Variables: `ESC`, `VISTAS`, `CLAVES_NUEVO`, `CLAVES_ANTES`, `TIEMPOS`, `PAR`, `D0`, `RES`. Para el costo solo de las nubes: restar una corrida con `nubes=0`.
