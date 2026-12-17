# Las técnicas de sonido desde el teléfono (capturas a 390x844)

Hechas el 16 y 17 de diciembre de 2026 con Chromium a 390x844, la rocola corriendo fuera de pantalla con datos
inventados y el Modo billar encendido. El teléfono se llama «Teléfono del Dueño» y es un teléfono de dueño.

## Antes del parche (el programa del commit 1a67445)

- `antes-1-billar-boton-tecnicas.png`: Ajustes → Billar. El botón «Técnicas de procesamiento avanzadas…» sale en
  gris con «Esto solo se hace en la rocola.», así que la hoja de las técnicas no se podía abrir.
- `antes-6-bocinas-para-tu-equipo.png`: Ajustes → Bocinas. «Camino…», «Retraso…», «Tope…» y «Graves…» salen en gris
  con el mismo letrero.

## Después del parche

1. `1-billar-boton-tecnicas.png`: el botón de las técnicas ya se puede tocar.
2. `2-tecnicas-arriba.png` y `3-tecnicas-abajo.png`: la hoja de las técnicas: un interruptor por técnica (1, 3, 4, 5,
   9, 10, 11, 23 y 25) con su descripción en letra chica, y el grado de la técnica 1.
3. `4-tecnica-1-encendida-en-radio.png`: la técnica 1 encendida y su grado en «radio».
4. `5-tecnicas-sin-modo-billar.png`: con el Modo billar apagado, las técnicas 1, 3, 4, 5, 9 y 11 salen en gris con
   «Solo con el Modo billar (Ctrl+F3 → Billar).»; la 10, la 23 y la 25 siguen valiendo porque actúan también sin él.
5. `6-bocinas-para-tu-equipo.png`: Bocinas, con «Camino…», «Retraso…», «Tope…» y «Graves…» ya abiertos.
6. `7-retraso.png` y `8-retraso-abajo.png`: la hoja «retardo» (técnica 9): tocar y parar los clics, el retraso a mano
   con el deslizador, el canal y «Usar el retraso». «Leer la grabación de la USB» sigue en gris (lo de la USB se
   queda en la rocola), y por eso «Poner el retraso propuesto» también sale en gris: necesita esa grabación.
7. `9-tope.png` y `10-tope-abajo.png`: la hoja «tope» (técnica 10): tocar y parar las ráfagas, el escalón donde se
   oyó mal y «Usar este tope».
8. `11-graves.png` y `12-graves-abajo.png`: la hoja «graves» (técnica 11): tocar y parar los tonos, desde cuál se oyen
   bien y «Usar este paso alto».
9. `13-camino.png`: la hoja «camino» (técnica 13): el camino del sonido, solo para leer.

## Lo que se pregunta antes de que suene algo

Lo que hace sonar las bocinas pregunta en el teléfono con la ventana de confirmar del navegador, que no sale en las
fotos. Sus textos exactos están en `preguntas.json`. Las tres recuerdan bajar las perillas del amplificador. Para las
fotos se contestó que no, así que no sonó nada.

## Cómo sacarlas otra vez

    bash Pruebas/RocolaOs/telefono-tecnicas/prueba.sh /carpeta/del/programa capturas

(con `DATOS0` apuntando a unos datos inventados y Playwright en `PW_DIR`). Las de «antes» salen con
`node fotos.mjs URL CARPETA antes` sobre el programa viejo.
