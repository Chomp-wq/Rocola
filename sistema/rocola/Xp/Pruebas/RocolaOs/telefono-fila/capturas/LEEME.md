# La fila y el buscador del teléfono con portadas (la 57, capturas a 390x844)

Hechas el 17 de diciembre de 2026 con Chromium a 390x844 (toque, tema oscuro salvo la 8), la rocola corriendo fuera de
pantalla con la música INVENTADA de `../datos.sh` (nombres largos a propósito y un disco sin portada). El teléfono se
llama «Teléfono del Dueño». La tarjeta «⚑ Algo pasó» de arriba es de otra función y sale igual antes y después.

## Antes del parche (el programa del commit a2bc73b8)

- `antes-1-buscar.png`: Poner una canción. Cada resultado sin portada, el nombre cortado con «…» y dos botones
  («Esconder» y «Poner») que le quitan ancho al nombre.
- `antes-2-fila.png`: La fila. La que suena y las que siguen en renglones chicos con ▲ ▼ y «Quitar».

## Después del parche

1. `1-buscar.png`: buscar «noche». Cada canción con su portada a la izquierda, el nombre COMPLETO (ocupa los
   renglones que necesite), el artista y el disco abajo en gris, «Poner» y «⋯» (el «Esconder» del dueño de siempre,
   que abre la misma hoja).
2. `2-recientes.png`: la caja vacía muestra «Búsquedas recientes» (las que acabaron en «Poner»; se borran con
   «Borrar»), y el aviso verde de la que se acaba de poner.
3. `3-buscar-otra.png`: buscar «cartas»: un nombre muy largo se lee entero.
4. `4-fila.png`: La fila. Arriba «Suena ahora» con la portada grande y la misma portada borrosa de fondo, y los
   botones redondos «Regresar», «Saltar» y «Poner». Abajo «A continuación» con la cuenta, y cada canción con su
   portada, el nombre, el artista, «desde un teléfono» y «≡» para arrastrarla.
5. `5-arrastrando.png`: arrastrando la tercera con «≡» hasta arriba.
6. `6-quitada-deshacer.png`: deslizar a la izquierda la quita y sale «Quitada · … Deshacer (5)», como antes.
7. `7-fila-despues-de-saltar.png`: después de «Saltar», ya se puede «Regresar».
8. `8-raton-claro.png`: con ratón y tema claro (una computadora): en lugar de «≡» salen ▲ ▼ y «Quitar», como antes.

Las portadas las manda la rocola a 128 px (256 px la de «Suena ahora»), hechas una sola vez por un hilo de fondo con
prioridad baja y guardadas en memoria (hasta 160 chicas y 12 grandes). Un disco sin portada muestra la portada que la
rocola le dibuja, como ya pasaba en la fila de antes.
