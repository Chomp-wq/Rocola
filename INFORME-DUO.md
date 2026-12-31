# Informe de `claude/duo-errores`

Sale de `claude/modest-carson-fa2v2n`, commit 6de6855d (la 68). No se tocó ningún archivo cerrado, ni `Codigo/`, ni `GANCHOS.tsv`: no hay ganchos nuevos.
NADA se probó en el equipo del bar, con Spotify de verdad ni con un celular de verdad. Todo es de la máquina de pruebas, con música y letras inventadas.

## 1. Errores arreglados (cada uno falla con la 68 y pasa aquí)

| Qué pasaba | Dónde se arregló | Con la 68 | Aquí |
|---|---|---|---|
| Escribir todo junto («losbukis», «acdc», «blink182») daba la lista vacía en el celular y sin canciones en la rocola | `RocolaOs.BuscaPegado.cs` (nuevo); una línea en `Buscador2.cs` (Prepara, PonLocal, ParaSpotify), `Buscador2Indice.cs`, `Celular59Busca.cs` y `TelefonoAdelanta.cs` | 23 bien, 17 mal | 40 bien |
| «Ver más» se encogía: con 40 canciones a la vista regresaba a 20 y luego a 5 al contestar Spotify | `Recursos/celular59.html` (`busca`, `mas-res`) | 7 bien, 4 mal | 11 bien |
| Tras «Enterado» en «La rocola está en silencio», otro silencio en las 12 horas siguientes no avisaba | `Celular59Rocola.cs` | 5 bien, 6 mal (junto con la de abajo) | 11 bien |
| Una portada que falló se quedaba sin salir la primera vez que se pedía ya pasados los 10 minutos | `TelefonoTapas.cs` | 2 bien, 1 mal | 3 bien |
| Con una palabra común («amor») en una biblioteca grande, «Todo» en el celular enseñaba discos y artistas y ninguna canción, o una, habiendo cientos | `TelefonoAdelanta.cs` (`TfBuscaCuentas`, un renglón) | 0 o 1 canción | todas, detrás de lo que ya salía |

Clave nueva: `busca_pegado` (encendida). En 0, busca como la 68. Solo entra si lo escrito no es una palabra de la biblioteca ni el principio de una.

## 2. Los dos botones de la letra (el dueño escogió la A el 30-12-2026, sobre una maqueta)

Commit aparte (b82b4f3a), para poder dejarlo fuera sin perder lo de arriba.

- En la letra del celular del dueño: «¿La letra no va a tiempo?» abre «La letra va tarde», «La letra va adelantada» y «Regresar a normal». Medio segundo por toque, hasta 10 s. Mueve la letra del celular y la del cielo.
- Clave nueva: `letra_ajuste` (encendida). Archivo nuevo de datos: `rocola_letra_ajuste.txt` (hasta 1000 canciones; entra en el respaldo). Orden nueva: `POST api/c59/letra-ajuste`, solo el dueño; el encargado recibe 403.
- `RocolaOs.LetraAjuste.cs` (nuevo). `RocolaOsLetraSuena.Actual` ahora da la letra ya movida y `Cruda` la que llegó: quien alinea o busca una mejor sigue con `Cruda`. Nadie cambia la letra guardada.
- Junto con el ajuste se guarda la hora de 8 versos: si después la rocola pone esa letra a tiempo sola, el ajuste se descuenta y no se mueve dos veces. Si la letra cambia por otra, no se aplica.

## 3. Pruebas

- Compilar: 0 errores y los 10 avisos de siempre. NativeAOT: sin avisos IL ni AOT. `ganchos.py`: TODO BIEN.
- Huellas iguales a la 68: sonido 26, técnicas 35 (76dbe5b4…), cielo 3.
- Nuevas: `Pruebas/RocolaOs/duo-errores/prueba.sh` (órdenes `--prueba-busca-pegado`, `--prueba-tapa-vencida`, `--prueba-letra-ajuste`; `entera.py` y `letra.py` con la rocola entera), `celular59/ver-mas.mjs` y `celular59/letra-ajuste.mjs`.
- Con la rocola entera en NativeAOT: `telefono59-nuevo` 167 bien (todas sus escenas), `infinito` 36, `duo-errores` 94, y 4 más con una canción del Spotify de mentira (se ajusta y se recuerda igual). `fiesta` 49 (en dotnet, como pide su guion).
- Página del celular en un navegador de computadora: `pagina.mjs` 711, `dedos.mjs` 214, `tropiezos.mjs` 23, `letra-cambia.mjs` 5, `ver-mas.mjs` 11, `letra-ajuste.mjs` 21; contra la rocola entera, `pausa.mjs` 19 y `reproductor.mjs` 15.
- Órdenes en dotnet: buscador2 183, busca65 143 (una de sus pruebas esperaba que en «Todo» no saliera ninguna canción: ahora espera que salgan), bus68 12, bus69 11, letra-cielo-modelo 21, letra-alinea 42, letra-a-tiempo 16.
- Todas las de arriba, 0 mal. No se corrieron: `letra-ia` (pide la IA y su guion aparte), `letra-cielo/prueba.sh` ni `telefono-fila/prueba.sh`.
- Toques al azar sobre la 68, para buscar créditos perdidos: 14 vueltas, unas 12 mil órdenes (poner, quitar, saltar, monedas, fiesta, infinito, cierres con `kill -9`), 6 de ellas con un Spotify de mentira que se cae. Ni un crédito perdido, regalado ni cobrado dos veces. Los cobros al saltar son los de la regla (ya pasada la mitad).

## 4. Sospechas (no se cambió nada)

- **«04 Alphaville» como artista.** En archivos sin etiquetas llamados «04 Alphaville - Forever Young.mp3», el número de pista se queda pegado al artista (`Codigo/Form1.Biblioteca.cs`, FromFile y SplitArtist). Quitarlo cambia lo que se ve, y «10 Years» o «50 Cent» se confundirían: lo decide el dueño.
- **Avisos de «memoria» y «Spotify»:** igual que el de silencio, tras un «Enterado» no vuelven en 12 horas aunque pase otra vez. No se cambió porque no se sabe si eso es lo que se quería.
- **Textos con uno solo:** «Poner las 1», «1 ya no cupieron», «Entraron 1» y «1 canciones» en el diario. Cambian lo que se ve.
- **«Varios Artistas» y el nombre del disco, todo junto,** no da canciones; y lo pegado solo se separa desde el principio del nombre.
- **Los 4 segundos callados del infinito al saltar a una sin medir** (visto en el bar con la 62): aquí, saltando 5 seguidas, la siguiente suena en 0.5 s. No se pudo comprobar en el bar.
- **Sin leer completos:** `InfinitoSonido.cs`, `TelefonoIdeas.cs`, los `Telefono55*`, `TresFallas.cs` y el final de `Infinito.cs`.

## 5. Para la otra sesión, al juntar

- **La rama base ya se movió:** `claude/modest-carson-fa2v2n` está en d303320b (la 69, publicada). Esta rama sigue saliendo de la 68: no se juntó ni se rebasó. Una junta de prueba, sin subirla, no da ningún choque, y ya junta pasan `duo-errores` y `telefono59-nuevo` (177 bien, 0 mal; la junta se hizo antes del arreglo de «Todo»).
- **La letra de Spotify de la 69** corrige el reloj de la canción (`SpotifyFuente.cs`); el ajuste a mano mueve los tiempos de la letra. Son dos cosas aparte y no se estorban. Un ajuste guardado con la 68 en una de Spotify quedaría de más con la 69, pero estos botones nunca se han publicado, así que no hay ninguno.
- **«Amor» en «Todo»** va en su propio commit. La 67 había dejado «Todo» sin tocar a propósito al arreglar la pestaña «Canciones»; si se prefiere así, se quita ese commit solo.
- **Archivos cerrados:** no hizo falta cambiar ninguno. `LetraCielo.cs` y `LetraIa.cs` se leyeron y siguen igual; `LetraCielo.cs` toma la letra de `RocolaOsLetraSuena.Actual`, así que ya sale movida.
- **`Recursos/celular59.html`:** la 69 no la cambió. Si cambia después, repetir `pagina.mjs`, `ver-mas.mjs` y `letra-ajuste.mjs`.
- **Para `AGENTS.md`, `PENDIENTE.md` y `HISTORIA.md`:** con esto queda contestado el pendiente «Letra de Spotify con tiempos corridos de LRCLIB» (sección 8g). Anotar las dos claves nuevas, el archivo de datos nuevo, la decisión del dueño (la A, dos botones) y las sospechas de arriba.
