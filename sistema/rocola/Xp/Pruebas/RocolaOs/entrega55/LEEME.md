# Entrega de la 55 a la otra cuenta (16-12-2026)

El dueno pidio pasar lo que falta de la 55 a la otra cuenta. Lo de la sesion de antes trabajaba con carpetas de su maquina
(/root/rocola-trabajo/...) que la otra cuenta NO tiene: los encargos de aqui las nombran solo como referencia; donde digan
«compara con junta41-bin» o «junta38-bin», compila tu mismo el programa del commit que corresponda (ver abajo).

## Como esta (rama claude/modest-carson-fa2v2n)

- Todo lo de la 55 juntado, probado y anotado en AGENTS.md, MAS la junta de las cuatro ramas de la otra cuenta
  (55-pantalla, 55-telefono, 55-dueno, 55-nostalgia) con los arreglos de sus dos revisores y de la sesion (commit 5087eb29 y la junta).
  En ese punto TODO LO NUEVO DE LAS CUATRO RAMAS ESTA APAGADO DE FABRICA.
- Pruebas de esa junta (JIT): las 26 huellas del sonido y las 3 del cielo IGUALES a las de la 52; --prueba-pantalla55 61/0,
  --prueba-telefono55 47/0, --prueba-dueno55 69/0, --prueba-nostalgia 76/0, --prueba-unica 761/0, --prueba-telefono 54/0,
  --prueba-telefono-pedir 16/0, --prueba-memoria-cuadro 35/0, --prueba-teclas 72, --prueba-guia 66/0; baterias telefono55, dueno55,
  nostalgia, pantalla55, telefono, pedir e ideas bien (con la junta sin los ultimos arreglos). NO SE ALCANZARON A CORRER con la junta:
  buscador2/prueba.sh y sugerencias.sh, asistente, catalogo (pared siempre doradomemoria dorado), atraccion-semana, pq y teclas/prueba.sh,
  ni fv3 con su cambio nuevo (la atraccion con un solo disco).

## Lo que falta (en orden)

1. RAMA claude/55-arr55 (A MEDIAS, sobre 5087eb29): los arreglos de la revision REV55B (REV55B-fondo.md, REV55B-pantalla.md) y de las
   capturas del telefono (CAP55-LEEME.md). Encargo completo: ENCARGO-ARR55.md. Hecho y en commits: B21 (la revision del disco sin XP:
   el tope que se recuerda y se duplica, timeout -k, el espejo del MFT, la firma NTFS, CONFIG_WATCHDOG=y) y B23 (la presion de memoria
   sola no pasa de «critica»). A MEDIAS sin compilar: B25 (RocolaOs.DiscoErrores.cs). FALTA: terminar B25, E (las vistas del dueno en el
   telefono salen bajo el Inicio; el interruptor de anuncios dice «Apagado»; la tarjeta de encargado con un telefono viejo; X9 «danados»
   que no detecto el MP3 roto), F (la barra a 1024x768), y probar todo (lo dice el encargo). Ojo B21-3: si «-a» se corto, NO montar el
   NTFS con force con escritura: compruebalo en el init.
2. RAMA claude/55-fab2 (A MEDIAS, sobre 5087eb29): encender de fabrica lo nuevo de las cuatro ramas (decision del dueno del 16-12-2026,
   primera entrada de AGENTS.md). Encargo: ENCARGO-FAB2.md. Hecho: los valores de fabrica y las pruebas que comparan con antes con las
   15 claves en 0 (a7a782f7); a medias sin probar: las baterias propias. FALTA: probarlo todo.
3. Juntar arr55 y fab2 en claude/modest-carson-fa2v2n y correr TODO con todo junto: las huellas, las ordenes, y las baterias que no se
   alcanzaron (punto de arriba), con la regla de siempre (cada MAL mirado; los de tiempos se repiten solos; los que comparan con el
   programa de antes ponen las claves nuevas en 0). Anotarlo en AGENTS.md con los numeros.
4. NativeAOT (dotnet publish RocolaXp.csproj -c Release -r linux-x64 -p:RocolaPerfil=a4): sin avisos IL ni AOT, y las huellas iguales.
5. LA 54 CONTRA LA 55 en las mismas escenas (procesador, memoria, tirones -p50, p95, p99 y maximo del cuadro-, arranque y botones) con
   2 nucleos (taskset -c 0,1), 1280x1024, NativeAOT; el banco de medida esta en Pruebas/RocolaOs/banco. Si algo sale peor, no se publica
   hasta arreglarlo (decision del dueno).
6. La compilacion COMPLETA del sistema de la 55 (rocola-sistema.yml): SOLO CUANDO EL DUENO LA PIDA. La rocola del bar se la baja sola.
