# MAQ: maquetas de las mejoras nuevas (la 55) — para que el dueño apruebe ANTES de programar

Hechas sobre CAPTURAS REALES del programa de hoy (junta30, fuera de pantalla, 1280x1024) con lo nuevo dibujado encima con los colores, medidas y letra de la rocola.
La pagina del telefono es la pagina REAL (capturada con Chrome a 390x844 x2) con lo nuevo anadido en su HTML. Nada de esto esta programado.
Aclaraciones: los discos/canciones/artistas son de prueba (la «portada real» de F33 es una ilustracion de ejemplo, no una portada de verdad); la letra sale en DejaVu porque esta maquina no tiene las letras de la rocola; las canciones de prueba duran 20 s.
Las fuentes para rehacerlas: /root/rocola-trabajo/v55/MAQ/trab (lib.py, f31.py ... tel_cap.js).

## F31 «Lo que acaba de sonar» (buscador)
Un atajo nuevo junto a «Lo más pedido hoy»: abre la lista de las últimas 10 que sonaron, con portada, nombre, artista y «hace 5 min». Se pide con su crédito como siempre.
Imágenes: f31-antes.png (hoy), f31-despues-atajo.png (el atajo), f31-despues-lista.png (la lista).
Decisiones:
1. Orden: recomiendo la más reciente primero (como se ve): es lo que alguien busca («la que acaba de sonar»).
2. Qué entra: recomiendo solo lo que sonó entera o casi (no las saltadas en los primeros 30 s), sin repetidas seguidas; si prefieres que cuente todo, dilo.
3. Junto a «Para esta hora» (F27, si la apruebas) el atajo va a la derecha de los otros.

## F32 «Esa ya está en la cola»
Al pedir una canción que ya espera en la cola (no la última): aviso ámbar «Esa ya está en la cola · lugar 4 · suena en unos 14 min» (la numeración es la de la rocola: «EN COLA 4» = lugar 4).
Imágenes: f32-antes.png (hoy: la acepta y cobra), f32-a.png (opción A), f32-a2.png (A, segundo verde en 3 s: se pide y cobra; sale como hoy), f32-b.png (opción B).
Decisiones:
- A: solo avisa; para pedirla otra vez, VERDE de nuevo en 3 s (cobra). B: no la deja y no cobra (como «ya va seguida»).
- Recomiendo A: protege al cliente que la pidió por error sin quitarle el derecho de repetirla a propósito (una cancion muy querida en el bar), y nunca cobra dos veces sin que lo confirme.

## F33 Portada de verdad para tus discos sin portada
En la rocola sale del paquete de 158 000 portadas del catálogo, sin internet (solo discos que el paquete conoce; el resto sigue con la dibujada de F5 o la genérica).
Imágenes: f33-antes.png (hoy: casilla genérica vacía), f33-dibujada-f5.png (F5, portada dibujada con el nombre), f33-despues.png (portada real; aquí una ilustración de ejemplo).
Decisiones:
1. Orden: recomiendo primero la del paquete, luego la dibujada F5, luego la genérica.
2. Parecido: recomiendo exigir que artista y disco coincidan bien (si dudo, la dibujada): una portada equivocada es peor que una dibujada.

## F34 «Dónde voy» al hojear rápido
Con la flecha mantenida sale un letrero translúcido grande en el centro: «Página 230 de 458», la letra, y «Marco Antonio Solís — Mazz» (primer y último artista de la página). Sale a los 0,5 s de mantener y se va 0,6 s después de soltar.
Imágenes: f34-antes.png, f34-despues.png.
Decisiones: tiempos (0,5 s / 0,6 s) y sitio (centro; recomiendo el centro porque tapa solo lo que ya pasa rápido y no hay nada que elegir). Con cielo vivo el letrero queda sobre la pared sin tapar los botones de arriba.

## F35 Anuncios del bar
Teléfono: en «Y más», fila «Anuncios del bar» y su vista: encendido, texto (hasta 60 letras, con vista previa), días, desde/hasta, Guardar. Rocola: el anuncio sale entre los avisos de la atracción y arriba en el reposo con música; nunca mientras alguien elige.
Imágenes: f35-tel-antes-lista.png, f35-tel-lista.png, f35-tel-form.png (y f35-tel-form-largo.png, la página entera), f35-rocola-antes-atraccion.png / f35-rocola-despues-atraccion.png, f35-rocola-antes-reposo.png / f35-rocola-despues-reposo.png.
Decisiones:
1. Estilo: recomiendo la cápsula con borde ámbar y la etiqueta «AVISO DEL BAR» (se distingue de los avisos de la rocola, para que no parezca un error). Alternativa: mismo estilo de los demás avisos (se nota menos).
2. Un solo anuncio (recomendado: simple) o varios.
3. En el reposo va arriba (no choca con la letra del cielo); en la atracción ocupa el sitio del renglón de avisos.
4. Solo texto: nada de fotos ni datos de personas.

## B29 «Algo pasó» en el teléfono
Botón en el Inicio (bajo «Ahora suena»); 4 opciones grandes (Se tragó una moneda, Se trabó, Sonó mal, Otra cosa) y la confirmación con la hora.
Imágenes: b29-1-boton.png, b29-2-opciones.png, b29-3-guardado.png.
Decisiones:
1. Sitio del botón: recomiendo bajo «Ahora suena» (a la vista sin bajar mucho). Alternativa: arriba de todo.
2. Texto de confirmación: «Guardado a las 21:42 con lo que pasó en esos minutos. Sale en la bitácora que sacas con el teléfono o la USB.»
3. «Otra cosa»: recomiendo sin escribir nada (solo la hora) para que sea de un toque.

## T1 La llave que no viaja
Solo se ve: en un teléfono enlazado antes del cambio, un aviso suave ámbar arriba; y en Ctrl+F3 → Teléfono, junto a cada teléfono, «seguro» o «enlazar otra vez» (en dos renglones; la nota de abajo lo explica).
Imágenes: t1-tel-aviso.png, t1-rocola-telefonos.png.
Decisiones: recomiendo el aviso suave y que NO se quite el acceso viejo de golpe (sigue funcionando hasta que lo enlaces otra vez); si prefieres cortarlo ya, dilo (los teléfonos viejos quedarían sin acceso hasta enlazarlos).

## T2 Teléfonos de encargado
Al enlazar se elige «Dueño (todo)» o «Encargado (poner canciones y la fila)». El encargado ve solo Inicio: «Ahora suena», la fila y pedir canciones; sin pestañas Ajustes ni Y más (ni barra de abajo).
Imágenes: t2-rocola-enlazar.png (Dueño elegido), t2-rocola-enlazar-encargado.png (Encargado elegido, y la lista con el tipo de cada teléfono), t2-tel-encargado.png, t2-tel-encargado-fila.png.
Decisiones:
1. Recomiendo dejar al encargado «Regresar» y «Saltar» (como en la maqueta) porque es lo que hace el encargado; si no, se quitan.
2. Recomiendo que «Dueño» sea lo elegido de entrada (como hoy).
3. Un encargado no ve volumen ni modo noche. Si quieres que pueda subir/bajar volumen, dilo.

## Lo que eligio el dueno (15-12-2026)
F31 si (solo las que sonaron enteras o casi); F32 opcion A; F33 si (solo si artista y disco coinciden bien); F34 NO; F35 si (un anuncio a la vez, con «AVISO DEL BAR» y borde dorado); B29 si (debajo de «Ahora suena»; «Otra cosa» de un toque); T1 si (los telefonos ya enlazados siguen funcionando hasta enlazarlos otra vez); T2 si (el encargado salta y regresa; no mueve el volumen) y el telefono del dueno puede agregar telefonos de encargado. Las imagenes de aqui son las de la pagina (WebP a 1024 px de ancho; las del telefono a 540 px).
