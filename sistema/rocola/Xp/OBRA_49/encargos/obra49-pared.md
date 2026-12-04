# Encargo P (sistema-49): la pared va lenta al pasar rápido de letra, y los discos de Spotify no salen en la pared

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y en
`PENDIENTE.md` §1a el renglón **«LA 48 VA MAS LENTA AL PASAR RAPIDO DE LETRA»** ENTERO (las tres sospechas, lo que aclaró el dueño, el
paquete de portadas y «COMO MEDIRLO»). En `AGENTS.md`, la entrada del 4-12-2026 que empieza «Petición del usuario del 4 de diciembre de
2026, para sistema-49 («la version 48 decayo mucho el rendimiento al pasar rapido de letra…»)», y la del 27-11-2026 sobre la pared con
Spotify (las exclusiones, el parecido de nombres, «un disco del catálogo solo entra en la pared con su portada a la mano», `pared_paginas`).

## Lo distinto de la base para este encargo
- Tu letra: **P**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-P` (compila a `.../obra49-P/bin`; baterías en `.../obra49-P/w`).
  El candado de las baterías pesadas: `/root/rocola-trabajo/fase11/pesado.lock`.
- EL PROGRAMA DE REFERENCIA (la rama sin tus cambios) ya está compilado en `/root/rocola-trabajo/ref-e80bfb7`.
- La regla «HASTA LAS 19:30 UTC…» de la base NO vale aquí.
- Tus ganchos libres: **g740 a g749** (lo ideal: ninguno).
- Commits: en español (qué y por qué), terminando cada mensaje con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` y sin ningún nombre de modelo de IA.
- Otros programadores trabajan a la vez en: las teclas (`Plataforma/Teclas*.cs`, `Nativo/PantallaRocola.Vistas.cs`), la calma del cielo
  (`RocolaOs/RocolaOs.Cielo*.cs`), y las actualizaciones (`RocolaOs/RocolaOs.Unica*.cs`, `RocolaOs.Vida.cs`, los guiones del sistema y,
  en su fase 2, **`RocolaOs/RocolaOs.ParedPortadas.cs`**, el paquete de portadas). NO toques esos archivos; si de verdad necesitas algo de
  `RocolaOs.ParedPortadas.cs` (por ejemplo, saber si una letra tiene portadas a la mano), léelo por lo que ya expone y, si falta, dilo en el
  informe en vez de cambiarlo.
- **LAS MEDIDAS DE TIEMPO, CON LA MÁQUINA EN CALMA**: esta máquina la comparten otros programadores. Toma el candado para medir (también
  para las medidas que no son baterías), mira la carga (`uptime`) antes de cada tanda y repite cada medida 3 veces dando la mediana;
  compara siempre programas medidos en la misma tanda, uno detrás de otro. Di la carga que había. Son números de ESTA máquina, no de la
  rocola.

## Lo que hay que hacer
1. **MEDIR PRIMERO** (como dice «COMO MEDIRLO»): sistema-47 (`1ba798d9`) contra sistema-48 (`2a24854e`), compiladas aparte, fuera de
   pantalla con los mismos datos inventados y un catálogo de prueba, pasando de letra rápido con `ROCOLA_PULSA` (ROJO mantenido + DERECHA
   cada 150 ms, 20 letras) y, aparte, de página igual de rápido; los cuadros lentos (p95, p99, máximo) y lo que tarda armar cada letra (la
   bitácora de la pared lo dice: «letra X … armada en N ms»). Con y sin portadas a la mano en el catálogo de prueba (las dos situaciones del
   bar: antes del paquete y después). Si la 48 sale peor, parte los commits entre las dos (`git bisect`) hasta dar con el que lo causa. Mira
   también la sospecha 2 (`TexSubImage2D` contra `TexImage2D`): aquí solo hay `llvmpipe`, así que di lo que se puede y lo que no se puede
   saber sin la tarjeta de verdad.
2. **ARREGLAR, sin cambiar lo que se ve** (es automático: lo que se enseña en la pared queda IGUAL, demuéstralo con capturas o volcados de
   la pared antes y después):
   - que la pared NO arme lo del catálogo de una letra que no puede enseñar (sin ningún disco del catálogo con su portada a la mano en esa
     letra): que lo sepa sin leer la letra entera del catálogo;
   - que NO pida las letras vecinas mientras se pasa rápido de letra (solo con la letra quieta ~0,3 s) y que cancele o tire lo pedido de
     letras que ya se dejaron atrás;
   - el tope de 3 letras leídas (`letrasLeidas`): súbelo o cámbialo si la medida dice que se desaloja y se vuelve a leer al pasar rápido
     (mide la memoria que cuesta);
   - lo que la medida señale (el commit culpable, si lo hay).
   Mide la ganancia (antes y después, misma tanda).
3. **EL PAQUETE DE PORTADAS DE VERDAD**: ya está publicado (publicación «catalogo» del repositorio: `rocola_portadas.txt` y 6 partes
   `rocola_portadas_0N.pak` de ~150 MB, 39 260 portadas, catálogo 20261114.3). Comprueba de punta a punta que la rocola lo usa: baja
   (con `gh api` y el `Accept: application/octet-stream`, fuera del repositorio, en tu carpeta de trabajo) el manifiesto, el catálogo
   `rocola_catalogo.tsv.gz` y UNA parte `.pak`, ponlos donde la rocola los busca (mira `RocolaOs.ParedPortadas.cs`, sin cambiarlo) y abre la
   rocola fuera de pantalla con la pared con Spotify: que las letras con portadas de esa parte enseñen discos del catálogo con su portada
   (captura a 1024x768). Y que la descarga del paquete (con el GitHub falso de las pruebas: `ROCOLA_API`) baja solo lo que falta. NO subas
   al repositorio ni el paquete, ni el catálogo, ni capturas con portadas de discos (son de otros): solo los números y lo que viste.
4. Las baterías `pared-generos` (entera; toma el candado ella sola) y `catalogo` (sus partes de la pared), comparando cada MAL con la
   referencia; `--prueba-unica`; ganchos TODO BIEN; 0 errores y 10 avisos.

## El informe
Además de lo de la base: la tabla de las medidas (47, 48, tu programa; con y sin portadas; letra y página; p95, p99, máximo, ms por
letra) con la carga de la máquina, el commit culpable si lo hubo, y lo que viste con el paquete de verdad.
