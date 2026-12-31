# Informe de `claude/duo-picos`

Sale de `claude/modest-carson-fa2v2n`, commit 6de6855d (la 68). La rama base ya va en d303320b (la 69): no se juntó ni se rebasó.
**Nada se midió ni se oyó en el equipo del bar.** Todo es NativeAOT en la máquina de pruebas con la rocola en dos núcleos (`taskset -c 0,1`), 24 mil canciones inventadas, sin Spotify ni celular de verdad. Es el ritmo del trabajo del procesador, no el ruido: eso solo se sabe oyéndolo.

## Lo que hay que saber

1. **Un pico quitado, y ya va encendido (`cuentas_parejas`):** cada canción que empieza después de una de Spotify arrancaba con unas 2 décimas de segundo a un núcleo lleno o más (aquí; en el A4, varias veces más). Era una cuenta de toda la biblioteca medida. Ahora va poco a poco: de 1.5 o 2 subidas de golpe por canción a 0.2 u 0.8.
2. **El pico más grande está en un archivo cerrado:** preparar la letra de la siguiente (canciones MP3). Lo que se puede repartir desde los archivos abiertos, solo, no gana (12 subidas de golpe por canción contra 11), así que quedó **apagado** (`letra_pareja = 0`). Junto con **una línea de `Letra/src/uso.rs`** baja de 12 a 15 subidas a 1. Está en la sección 4.
3. **Buscar desde el celular no hace pico.** No hay nada que repartir ahí.

## 1. Qué se junta

Trabajo de la rocola en los núcleos 0 y 1, sin contar el dibujo por programa (aquí no hay Radeon).

**Al pasar solo de una canción a la siguiente** (canciones de 110 s):

| Segundos después del cambio | Hilo | Trabajo |
|---|---|---|
| 1 a 2.5 | `letra_alinea`: decodifica el MP3 de la SIGUIENTE para la IA | unos 160 ms, un núcleo al 100 % |
| 2 a 5.5 | `rocola-letra` (la IA, con la siguiente) | unos 2 000 ms, en golpes de 200 ms al 100 % con 133 de descanso |
| 5 a 6 | `letra_alinea`: la alineación de siempre, si la IA no quedó segura | unos 200 ms al 100 % |
| 0 a 2 | `letra-hornea`: los versos del cielo | unos 80 ms, ya repartidos |
| siempre | pantalla, sonido y lo demás | parejo: no cambia al empezar una canción |

En el A4 todo tarda varias veces más.

**Al pedir una con la rocola callada:** además, la medida de lo que entra a la fila, unos 330 ms por canción sin medir (`MedidaTabla`, cerrado), y la IA con la que suena, a toda velocidad. Esas dos no se deben atrasar.

**Al buscar desde el celular:** cada letra cuesta de 1 a 4 ms en el hilo del celular; las portadas de una búsqueda, de 9 a 27 ms en total. La pantalla no cambia.

**Al empezar una canción después de una de Spotify** (Spotify de mentira, 118 mil canciones medidas, las que el código anota para el bar): en las 3 décimas alrededor del cambio, los hilos `cadena-nueva-tipico` y compañía, de 150 a 300 ms. Cada canción de Spotify deja su medida al acabar, y con eso se vuelven a sacar 40 medianas de toda la biblioteca. Con 24 mil medidas eran 41 ms. Después, `letra-hornea`, unos 85 ms ya repartidos en 2 s. La IA de la letra no trabaja con Spotify.

## 2. Qué se hizo

`cuentas_parejas` (**nueva, encendida**): las cuentas de fondo de toda la biblioteca medida (lo típico, las parejas A y B y lo aprendido) trabajan un pedacito y descansan, a un 10 % de un núcleo. Ya eran de fondo y nadie las espera: mientras salen se usa la cuenta anterior, igual que antes. La primera, la que sí se espera, sigue a toda velocidad. Los números salen iguales bit a bit.

`letra_pareja` (**nueva, apagada de fábrica**): el hilo `letra_alinea` prepara la letra de la SIGUIENTE poco a poco, a un 10 % de un núcleo, en vez de un jalón al 100 %. Lo que ya suena, o si a la que suena le falta menos de un minuto, va a toda velocidad como siempre. El resultado es idéntico cifra por cifra.

| Archivo | Qué cambia |
|---|---|
| `RocolaOs/RocolaOs.CuentasParejas.cs` (nuevo) | la clave `cuentas_parejas` y el descanso |
| `RocolaOs/RocolaOs.CuentasParejasPrueba.cs` (nuevo) | la orden `--prueba-cuentas-parejas` |
| `RocolaOs/RocolaOs.CadenaNuevaPicos.cs`, `RocolaOs.MedidaArreglos.cs`, `RocolaOs.CadenaNuevaEstima.cs` | llaman al descanso dentro de sus cuentas; las cuentas no cambian |
| `RocolaOs/RocolaOs.LetraPareja.cs` (nuevo) | la clave `letra_pareja` y el paso |
| `RocolaOs/RocolaOs.LetraParejaPrueba.cs` (nuevo) | la orden `--prueba-letra-pareja` |
| `RocolaOs/RocolaOs.LetraAlinea.cs` | descansa tras cada pedazo de audio, solo con la siguiente |
| `RocolaOs/RocolaOs.LetraSuena.cs` | el latido le dice cuánto falta para que acabe la que suena |
| `Pruebas/RocolaOs/duo-picos/` (nuevo) | `prueba.sh`, y `mide.py` y `ritmo.py` para repetir estas medidas |

No se tocó `Codigo/`, `GANCHOS.tsv` ni ningún archivo cerrado.

## 3. Antes y después

«Subidas de golpe»: veces que una décima de segundo trabaja más de 30 puntos por encima de la anterior. «La décima más cargada»: en % de un núcleo. NativeAOT, núcleos 0 y 1.

**Canciones de Spotify** (de mentira; media de 4 canciones por corrida, de 2 s antes a 23 después de empezar):

| | Subidas de golpe | Décima más cargada | Trabajo total |
|---|---|---|---|
| 68, corrida 1 | 1.5 | 122 % | 3 248 ms |
| 68, corrida 2 | 2.0 | 111 % | 3 409 ms |
| con `cuentas_parejas`, corrida 1 | 0.2 | 46 % | 3 623 ms |
| con `cuentas_parejas`, corrida 2 | 0.8 | 67 % | 3 673 ms |

En la corrida 2 una canción de cuatro llegó a 141 %: fue la limpieza de memoria de .NET (`.NET BGC`, unos 130 ms). Cae al empezar una canción, una de cada 5 o 10, también en la 68 (corrida 1: 154 %). No se tocó.

Cuesta un poco más de trabajo en total (los descansos enfrían la memoria del procesador) y sale en 2 s en vez de 0.14 (118 mil medidas, un solo hilo).

**Canciones MP3 de 110 s** (30 s desde 1 s después de empezar; la segunda canción, un cambio natural):

| | Subidas de golpe | Décima más cargada | Vaivén cada 20 ms |
|---|---|---|---|
| 68 (dos corridas) | 12 y 13 | 121 y 120 % | 27 y 29 |
| solo `letra_pareja` | 11 | 119 % | 25 |
| solo `PEDAZO` de 2 ms (cerrado) | 3 | 115 % | 23 |
| **los dos** (dos corridas) | **1 y 1** | **82 y 83 %** | **24 y 21** |
| los dos, y la siguiente al 25 % en vez de 60 | 0 | 55 % | 13 |

La primera canción de cada corrida da lo mismo: de 12 a 15 en la 68 y 1 con los dos.

**Lo que cuesta la IA en pedacitos:** gasta de 8 a 25 % más de procesador (de unos 2.0 a 2.5 s) y la letra de la siguiente queda lista unos 3 s después aquí. Sobra tiempo, salvo si alguien salta la canción en los primeros segundos: entonces la letra de la nueva se acomoda un poco más tarde que hoy. Eso y que falta la línea cerrada son la razón de dejarlo apagado.

## 4. Lo que falta: una línea de un archivo cerrado

- **`Letra/src/uso.rs`, línea 13:** `const PEDAZO: u64 = 200_000_000;` → `2_000_000`. Hoy la IA trabaja 200 ms seguidos y descansa 133: eso es casi todo el sube y baja. Con 2 ms el trabajo es el mismo y sale parejo. La que suena va a 100 y no descansa: no cambia. La 69 trae ese archivo igual. Se midió en una copia aparte; en la rama no se cambió.
- **Después, `RocolaOs.LetraPareja.cs`:** `DeFabrica = true`. Con solo la línea de la IA bajan de 12 a 3; con solo `letra_pareja`, casi nada.
- **Opcional, `RocolaOs.LetraAlinea.cs:458` (abierto, no se cambió):** el tope de la siguiente, de `60` a `25`. Quita también el último escalón, pero la letra tarda más del doble en quedar lista, y si saltan la canción la IA sigue a ese paso. En el A4 puede ser más de un minuto. No lo recomiendo sin medirlo allí.

**Ojo antes de encenderlo en el bar:** pedazos de 2 ms cambian un sube y baja de 3 veces por segundo por uno de cientos de veces por segundo. En las cuentas es más parejo; si en las bocinas suena menos o suena distinto, solo se sabe oyéndolo. Con el relleno de la 69 encendido (`RocolaOs.Relleno.cs`) los núcleos ya no descansan, y entonces esto casi no debería notarse: no se midió con él.

## 5. Pruebas

Todo en NativeAOT, con el programa final:

- Compila con 0 errores y los 10 avisos de siempre; NativeAOT sin avisos IL ni AOT. `ganchos.py`: TODO BIEN.
- Huellas iguales a las de la 68: sonido 26, técnicas 35 (76dbe5b4…), cielo 3.
- `duo-picos/prueba.sh`: `--prueba-cuentas-parejas` 8 bien, 0 mal; `--prueba-letra-pareja` 7 bien, 0 mal.
- `cadena-nueva/prueba.sh` (ganancia, arreglos, nochepareja, estimada, espera, spotify): 24 bien, 0 mal.
- `--prueba-picos-tipico` 28 bien; `--prueba-medida-repaso` 56 bien; `--prueba-cadena-nueva estimada` 29 bien; `--prueba-letra-alinea` 42; `--prueba-letra-a-tiempo` 16; `--prueba-letra-cielo-modelo` 21; 0 mal en todas.
- `telefono59-nuevo`, escena `letra`: 24 bien, 0 mal.

**La prueba que falla antes:** con `cuentas_parejas=0` la cuenta de 118 mil llena un núcleo de un jalón (139 a 174 ms); con 1 ocupa menos del 20 %.

## 6. No se probó

- En el A4-6300, con la Radeon, con el sonido de verdad ni de oído.
- Con Spotify de verdad ni con un celular de verdad.
- En modo billar con la rocola entera: las cuentas son las mismas, pero se midió sin él.
- Con el relleno, el turbo fijo ni lo demás de la 69.
- Con la IA oyendo voz de verdad: la música de prueba no tiene voz y la IA contesta «no se oye». El trabajo que hace es el mismo hasta ahí, pero con voz puede hacer más.

## 7. Al juntar

- Con la 69 (d303320b) se junta sin choques, y con `claude/duo-errores` (cb8793b7) también: las dos cambian `RocolaOs.LetraSuena.cs` en lugares distintos. Solo choca este informe, que se llama igual en las dos ramas: hay que quedarse con los dos. Las tres juntas compilan con 0 errores y, con dotnet, pasan `duo-picos`, `duo-errores`, `--prueba-busca65` (143), `--prueba-letra-alinea` (42), `--prueba-picos-tipico` (28) y la escena `letra` del celular (31 bien): 0 mal. Esa junta fue solo para probar; no se subió.
- Si se cambia `uso.rs`, repetir `ritmo.py` con la 69 y `Pruebas/RocolaOs/letra-ia/prueba.sh`.
- `cuentas_parejas` se puede juntar sola: es el primer commit y no depende de `letra_pareja`.
- Para `HISTORIA.md`: `cuentas_parejas`, encendida, y `letra_pareja`, apagada, y por qué. Para `PENDIENTE.md`: oír en el bar la IA en pedacitos.
