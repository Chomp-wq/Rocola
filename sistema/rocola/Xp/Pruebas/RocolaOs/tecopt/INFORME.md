# tecopt: barrido de optimización de las técnicas del billar (versión 55)

Rama `claude/55-tecopt`, hecha desde `f67f0450` de `claude/modest-carson-fa2v2n`. 15-12-2026.

## En corto

- **Lo que se oye queda igual bit a bit.** La orden nueva `--prueba-tecnicas-huella` saca el SHA-256 de lo que sale de las cadenas B y A en 35 casos (cada técnica sola, la 1 en sus 3 grados, todas juntas, apagado; de día y de noche). La lista de la base y la final son idénticas, en JIT y en NativeAOT, renglón por renglón y también con el SHA de cada señal por separado.
- **Lo que bajó** (NativeAOT, ms de procesador por segundo de música, lo que suma la técnica sobre el apagado):
  - 25 (tono parejo): de 2,07 a 0,86 en la B y de 2,21 a 0,88 en la A. Su acumulador (al medir): de 0,19 a 0,09.
  - 3 (mono por bandas): de 0,82 a 0,54.
  - 23 (zumbido a fondo), en la canción con zumbido: de +0,6 a −0,5 (ahora cuesta menos que las muescas de siempre).
  - 4 (ecualizador que reacciona): de 0,53 a 0,40.
  - Todas juntas: de 6,17 a 4,39 en la B y de 2,26 a 0,84 en la A.
- **Lo que casi no se movió:** la 1 y la 5 (les dejé los filtros en variables, pero lo que cuesta es que cada filtro espera su propia salida, ver abajo; la diferencia queda dentro del ruido), la 9, la 10, la 11 y la 13 (no tienen trabajo por muestra que se pueda quitar sin cambiar bits).
- No se tocó `Rocola/` ni `sistema/rocola/Xp/Codigo/` (sin ganchos nuevos). Claves, valores de fábrica, textos y la huella de la cadena B (`RocolaOsBillar2Params.Huella`) quedan igual.

## La prueba de que queda igual: `--prueba-tecnicas-huella`

Archivo nuevo `RocolaOs/RocolaOs.TecnicasHuella.cs`. Con `ROCOLA_OS=1` y un `ROCOLA_DATOS` propio:

```
rocola-xp --prueba-tecnicas-huella [cpu] [detalle] [solo=t25,t3] [senal=zumbido]
```

- Siete señales fijas generadas en el código (semilla fija, 44,1 kHz, estéreo, 30 s cada una): banda (tuba de 40 a 120 Hz, metales con armónicos, bombo), voz con eses (ráfagas de ruido de 4 a 9 kHz), intro a −30 dB que luego sube, silencio, mono (la banda con L = R), la banda con el canal derecho invertido, y la voz 12 dB más bajita con zumbido de 60 Hz y sus armónicos (hasta el sexto) a −48 dBFS.
- Casos de la B: apagado, t1-1, t1-2, t1-3, t3, t4, t5, t9, t10, t11, t23, t25 y todas. De la A: apagado, t23, t25 y todas. Cada uno de día y de noche. Más el acumulador de la 25 (`acum25`). Un renglón por caso con el SHA-256 de las muestras de salida de las 7 señales seguidas y la huella de la B con que se armó.
- Cada técnica entra de verdad: la ganancia de cada señal sale de `RocolaOsG(sonoridad, pico)` con lo medido (así la 10 baja la de las que no caben bajo su tope de −6 dBFS) y su techo de C − pico. La 9 lleva su retraso (529 cuadros, 12 ms, en el canal derecho, al final como lo pone el motor), la 11 su paso alto (120 Hz) y recorte (9 kHz), y la 23 su zumbido de 60 Hz solo en la señal del zumbido.
- Los ajustes que pone (tope, paso alto, recorte) se devuelven como estaban al terminar.
- `cpu` mide además los ms de procesador del hilo por segundo de música de cada caso (de día, el mejor de 3, `RocolaOsBillar2Prueba.CpuMs`) y lo que pide de memoria por bloque ya en marcha. `detalle` añade el SHA de cada señal. `solo=` y `senal=` sirven para medir rápido unos casos o una sola señal.
- `huella-base.txt` y `huella-final-aot.txt` (en esta carpeta) son las dos salidas completas con `detalle`, para comparar después.

Cómo se comparó: después de cada optimización, `grep '^HUELLA '` de la salida contra la de la base. Salió idéntica después de cada una.

### La lista de la base (f67f0450 más la prueba, JIT; NativeAOT da la misma)

```
HUELLA acum25 3cf756f0ca2775fd1de572fa657e7582c8b3097f223745b7e8e9320ee94108ed
HUELLA B dia apagado 73da3cedc0f6f056ce389986331f9f1c70cdc0720d9b28e6d51833946641998b muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t1-1 82d54ae55604a42d26494fa0281ab18e3297a951308642b41869db4c24939215 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t1-2 0767dee783527ca65a4d814c53f2994fb0e306b19896b8f11adbc1d31e73b1f7 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t1-3 c1cbeaa3fdbb5dc89a3d62716cd4ef5070318746ab3758c6a4ee0027e7548881 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t3 f0b57e8805942866785170cf85e3ff3bcbd2be7ed660631533e7d2cdfcb41d45 muestras=18522000 huellaB=6f1e24e36774
HUELLA B dia t4 c02711ce9754cc1c02af082c1abdd07839840993b612452e16ef45cd1178c397 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t5 6aed7a1b18f3269c6aa92cbf84416d03c1a254913b550c508596f1c7a490ee5a muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t9 4debd9ac08ab095fff266d23de32d3e6e0bb8256fd66784a8c2d4a5db9da3012 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t10 f698e88e9622b5370d82a3ae74a7e6706acc6bf03f8553f90fb4f04fe61231b5 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t11 825ed0abd42f155879df562a9d1438fcdc785ae863a2742a0e529cb8d92e60a2 muestras=18522000 huellaB=cde34e1d8932
HUELLA B dia t23 d1985cc3e725ea034228b7eff9da16463312eff9f421c44b1f6fca5c2eac505c muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t25 d2236e613953848a5c70246362b80492f55060a257a85d0e1bc7942f583caba5 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia todas ade8b13b2671b45e46a75cfd8a7e76075c29c676283049a69616710fc1e63433 muestras=18522000 huellaB=9d6af0f7001f
HUELLA A dia apagado 8060dfb70c1debd4cb511872e55c2c2e1c1bd7ec9577985db36566615a0944e5 muestras=18522000 huellaB=-
HUELLA A dia t23 dc0059aa350be2d91093c217028d67f24b32c439e28307e526ab8ab1a70d7337 muestras=18522000 huellaB=-
HUELLA A dia t25 11eed3845d528040df12f4eb3559d0a56dca6d1405a04b2f18f19119c916c097 muestras=18522000 huellaB=-
HUELLA A dia todas 36ce309ca2f197faf2c64696409cc01ab2fb093b83e472d5778e41553f548a4a muestras=18522000 huellaB=-
HUELLA B noche apagado 9142cff19f8f1b8eed73f363abf207a6cd44ec45df1ed074265a4acadea5daf6 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t1-1 ff7c006035944130f2f416b42d9e3fe88ed101d70251a4b6761121e52a9dfc56 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t1-2 56aec78b00d0d3942290347c940e308a9cdd682b4bca196c2f29334752031253 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t1-3 948efeedc4b6f1e4213c1b3922409d7d6d0115b5b2c9ce2cf9ea7d28a800f66b muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t3 f1fa7ecd2bf34c0c8edbd3ed9d82e2f437933a8d0da3f55e627b9dde17b35aef muestras=18522000 huellaB=6f1e24e36774
HUELLA B noche t4 6ca5c9880a928a28cbc29dda50977916604bb35e3a0a690296348d77bebe004a muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t5 2a35b10613ead470bfceae3a9ff7ef4258074026a22262b69ac16fd94db90f55 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t9 0a6b00cbd19956c373a62b4fe3110a3db1948e96c21e7010fccdc8424e8859c8 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t10 8049d656be79c6d45ca37158441144f1f7cffad94fbc85c144bed09299f72b42 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t11 b0c84c9954536c8b27fb8c54ec8c9ce63dfc63507e47c3439fd99de444be2202 muestras=18522000 huellaB=cde34e1d8932
HUELLA B noche t23 7090dda4a6949ed77305e283197b9979ab13a94dfd218245bb06ba8bfea2b63e muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t25 059d7bb4fd3b733229f293ef3a6bf67091f2ed75d03fff005d0d6227cc062595 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche todas 9c349044546f7ab41d498a7d09329c384bfb9ce45414a45bc2747327004bdabc muestras=18522000 huellaB=9d6af0f7001f
HUELLA A noche apagado fca4c5971d71b329ca39122c7673c50f13fff3b4bbcfe2d4f09fe1575703c801 muestras=18522000 huellaB=-
HUELLA A noche t23 2e81ada05bd82d6ac9bf909772bbd1ee8c9fae0b644d30443fb4fb1b71fdce66 muestras=18522000 huellaB=-
HUELLA A noche t25 a4561fe925c8f24ee18a438bc63efd6f40efb5976fe72c8218d4c076d2946745 muestras=18522000 huellaB=-
HUELLA A noche todas 892d4af2d9273f896ba0fcf418d53c71cc5fd5024bb2992df51c770329929bd0 muestras=18522000 huellaB=-
```

### La lista final (NativeAOT; JIT da la misma)

```
HUELLA acum25 3cf756f0ca2775fd1de572fa657e7582c8b3097f223745b7e8e9320ee94108ed
HUELLA B dia apagado 73da3cedc0f6f056ce389986331f9f1c70cdc0720d9b28e6d51833946641998b muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t1-1 82d54ae55604a42d26494fa0281ab18e3297a951308642b41869db4c24939215 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t1-2 0767dee783527ca65a4d814c53f2994fb0e306b19896b8f11adbc1d31e73b1f7 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t1-3 c1cbeaa3fdbb5dc89a3d62716cd4ef5070318746ab3758c6a4ee0027e7548881 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t3 f0b57e8805942866785170cf85e3ff3bcbd2be7ed660631533e7d2cdfcb41d45 muestras=18522000 huellaB=6f1e24e36774
HUELLA B dia t4 c02711ce9754cc1c02af082c1abdd07839840993b612452e16ef45cd1178c397 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t5 6aed7a1b18f3269c6aa92cbf84416d03c1a254913b550c508596f1c7a490ee5a muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t9 4debd9ac08ab095fff266d23de32d3e6e0bb8256fd66784a8c2d4a5db9da3012 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t10 f698e88e9622b5370d82a3ae74a7e6706acc6bf03f8553f90fb4f04fe61231b5 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t11 825ed0abd42f155879df562a9d1438fcdc785ae863a2742a0e529cb8d92e60a2 muestras=18522000 huellaB=cde34e1d8932
HUELLA B dia t23 d1985cc3e725ea034228b7eff9da16463312eff9f421c44b1f6fca5c2eac505c muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia t25 d2236e613953848a5c70246362b80492f55060a257a85d0e1bc7942f583caba5 muestras=18522000 huellaB=9cb53909ecee
HUELLA B dia todas ade8b13b2671b45e46a75cfd8a7e76075c29c676283049a69616710fc1e63433 muestras=18522000 huellaB=9d6af0f7001f
HUELLA A dia apagado 8060dfb70c1debd4cb511872e55c2c2e1c1bd7ec9577985db36566615a0944e5 muestras=18522000 huellaB=-
HUELLA A dia t23 dc0059aa350be2d91093c217028d67f24b32c439e28307e526ab8ab1a70d7337 muestras=18522000 huellaB=-
HUELLA A dia t25 11eed3845d528040df12f4eb3559d0a56dca6d1405a04b2f18f19119c916c097 muestras=18522000 huellaB=-
HUELLA A dia todas 36ce309ca2f197faf2c64696409cc01ab2fb093b83e472d5778e41553f548a4a muestras=18522000 huellaB=-
HUELLA B noche apagado 9142cff19f8f1b8eed73f363abf207a6cd44ec45df1ed074265a4acadea5daf6 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t1-1 ff7c006035944130f2f416b42d9e3fe88ed101d70251a4b6761121e52a9dfc56 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t1-2 56aec78b00d0d3942290347c940e308a9cdd682b4bca196c2f29334752031253 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t1-3 948efeedc4b6f1e4213c1b3922409d7d6d0115b5b2c9ce2cf9ea7d28a800f66b muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t3 f1fa7ecd2bf34c0c8edbd3ed9d82e2f437933a8d0da3f55e627b9dde17b35aef muestras=18522000 huellaB=6f1e24e36774
HUELLA B noche t4 6ca5c9880a928a28cbc29dda50977916604bb35e3a0a690296348d77bebe004a muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t5 2a35b10613ead470bfceae3a9ff7ef4258074026a22262b69ac16fd94db90f55 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t9 0a6b00cbd19956c373a62b4fe3110a3db1948e96c21e7010fccdc8424e8859c8 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t10 8049d656be79c6d45ca37158441144f1f7cffad94fbc85c144bed09299f72b42 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t11 b0c84c9954536c8b27fb8c54ec8c9ce63dfc63507e47c3439fd99de444be2202 muestras=18522000 huellaB=cde34e1d8932
HUELLA B noche t23 7090dda4a6949ed77305e283197b9979ab13a94dfd218245bb06ba8bfea2b63e muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche t25 059d7bb4fd3b733229f293ef3a6bf67091f2ed75d03fff005d0d6227cc062595 muestras=18522000 huellaB=9cb53909ecee
HUELLA B noche todas 9c349044546f7ab41d498a7d09329c384bfb9ce45414a45bc2747327004bdabc muestras=18522000 huellaB=9d6af0f7001f
HUELLA A noche apagado fca4c5971d71b329ca39122c7673c50f13fff3b4bbcfe2d4f09fe1575703c801 muestras=18522000 huellaB=-
HUELLA A noche t23 2e81ada05bd82d6ac9bf909772bbd1ee8c9fae0b644d30443fb4fb1b71fdce66 muestras=18522000 huellaB=-
HUELLA A noche t25 a4561fe925c8f24ee18a438bc63efd6f40efb5976fe72c8218d4c076d2946745 muestras=18522000 huellaB=-
HUELLA A noche todas 892d4af2d9273f896ba0fcf418d53c71cc5fd5024bb2992df51c770329929bd0 muestras=18522000 huellaB=-
```

## Qué se optimizó, técnica por técnica

Todo con las mismas operaciones en el mismo orden (sin FMA, sin SIMD, sin reordenar sumas). Lo que cambia es dónde vive el estado (variables en vez de campos o arreglos), cuántas veces se calcula lo mismo, y saltarse trabajo cuyo resultado no se usa.

| Técnica | Archivo y línea | Qué |
|---|---|---|
| 25 | `RocolaOs.CadenaNuevaPiezas.cs:175-208` (`RocolaOsTonoParejo.Read`) | Las campanas se pasan filtro por filtro sobre todo el bloque (cada campana solo depende de lo que le entra y de su estado), con coeficientes y estado en variables y los dos canales a la par. El bloque en double se guarda en dos arreglos que se piden una vez (`xl`, `xr`, línea 210). |
| 25 (al medir) | `RocolaOs.TecnicasTono.cs:49-61` (`RocolaOsTonoAcum.Procesa`) | Solo se analiza 1 de cada 4 bloques y `Analiza` solo lee el bloque que se acaba de llenar: los otros 3 ya no se copian. |
| 3 | `RocolaOs.TecnicasMono.cs:134` y `:143-149` (`Aplica`) | `Math.Pow(10, gdb/20)` solo cuando `gdb` (bit a bit) cambia respecto al bin de al lado: arriba del último centro (16 kHz) y entre bandas con la misma ganancia todos los bins llevan la misma. |
| 3 | `RocolaOs.Billar2Etapa.cs:195` y `:249` | Si la ventana del lado es toda cero (L = R), su FFT daría puros ceros y `Calcula` solo usa sus cuadrados: se ponen en cero sin hacer la FFT. Ayuda en las canciones mono. |
| 23 | `RocolaOs.TecnicasZumbido.cs:64` y `:83-125` (`DosCanales`) | En estéreo con cuadros enteros, muesca por muesca sobre el bloque con coeficientes y estado en variables y los dos canales a la par; la rampa de entrada, igual. Lo demás (mono, cuadros partidos) sigue por la vuelta de siempre. |
| 1 | `RocolaOs.TecnicasRadio.cs:121-150` | El estado del trozo (10 filtros, potencias, ganancias) en variables. |
| 1 | `RocolaOs.TecnicasRadio.cs:160-162` y `:210-219` (`RocolaOsMemo`) | Los `Pow` y `Log10` de `Prepara` (y el `Db` del promedio lento de cada banda, `:192`) no se repiten si la entrada es la misma bit a bit. |
| 1 | `RocolaOs.TecnicasRadio.cs:171-176` | La corrección del arranque `1 − (1 − a)^vistos` deja de calcularse cuando ya llegó a 0,999 (de una vuelta a otra `vistos` sube un trozo y la potencia se aleja de 1 miles de veces más que el error de `Math.Pow`: ya no vuelve a bajar). `Db(pl)` una vez en vez de dos. |
| 4 | `RocolaOs.TecnicasReactivo.cs:64-82` | Detectores y campanas en la misma vuelta (los detectores leen la entrada antes de que las campanas la cambien), con el estado en variables. |
| 4 | `RocolaOs.TecnicasReactivo.cs:93` y `:40` | `Db(pRef)` una vez en vez de tres; el `Math.Exp` de los primeros 3 s se calcula una vez en el constructor. |
| 5 | `RocolaOs.TecnicasVolumen.cs:150-157` | Los dos estantes en variables y una vuelta para cada caso (los dos, solo graves, solo agudos). |
| 9, 10, 11, 13 | — | Nada: la 9 ya es un anillo que intercambia una muestra por cuadro; la 10 solo cambia la decisión de la ganancia (sin trabajo por muestra); la 13 no tiene bytes; la 11 es de diseño (ver «Lo que no hice»). |

## Los ms de procesador por segundo de música

`taskset -c 0,1`, Intel Xeon a 2,30 GHz (máquina de la nube, 4 núcleos), .NET 10.0.116, Ubuntu 24.04. Cada número es el mejor de 3 dentro de la corrida, y de ahí el menor de 3 corridas de la base y 3 de la final (NativeAOT, `cpu` completo). La columna JIT es una corrida con `DOTNET_TieredCompilation=0` (con los escalones del JIT los números salen altos y brincan). «Suma» es lo que la técnica añade sobre el apagado de su cadena. El ruido entre corridas es de unos ±0,1 ms/s.

| Caso | NativeAOT antes | NativeAOT después | Suma antes | Suma después | JIT suma antes → después |
|---|---|---|---|---|---|
| B apagado | 2,502 | 2,542 | — | — | — |
| B t1-1 | 3,445 | 3,392 | 0,943 | 0,850 | 0,83 → 0,96 |
| B t1-2 | 3,434 | 3,529 | 0,932 | 0,987 | 0,91 → 1,00 |
| B t1-3 | 3,404 | 3,492 | 0,902 | 0,950 | 1,02 → 1,03 |
| B t3 | 3,325 | 3,081 | 0,823 | 0,539 | 0,86 → 0,63 |
| B t4 | 3,031 | 2,937 | 0,529 | 0,395 | 0,47 → 0,41 |
| B t5 | 2,900 | 2,864 | 0,398 | 0,322 | 0,31 → 0,35 |
| B t9 | 2,476 | 2,533 | −0,026 | −0,009 | 0,03 → 0,06 |
| B t10 | 2,479 | 2,434 | −0,023 | −0,108 | 0,04 → 0,01 |
| B t11 | 3,317 | 3,516 | 0,815 | 0,974 | 0,88 → 0,82 |
| B t23 | 2,546 | 2,494 | 0,044 | −0,048 | 0,10 → 0,01 |
| B t25 | 4,570 | 3,404 | 2,068 | 0,862 | 2,41 → 1,02 |
| **B todas** | **8,674** | **6,931** | **6,172** | **4,389** | 5,81 → 4,24 |
| A apagado | 0,964 | 0,959 | — | — | — |
| A t23 | 1,017 | 0,895 | 0,053 | −0,064 | 0,06 → −0,03 |
| A t25 | 3,178 | 1,834 | 2,214 | 0,875 | 2,19 → 0,91 |
| **A todas** | **3,226** | **1,801** | **2,262** | **0,842** | 2,19 → 0,85 |
| acum25 (al medir) | 0,191 | 0,091 | — | — | 0,19 → 0,09 |

La 23 solo trabaja en la señal del zumbido, así que arriba sale diluida entre las 7. Medida solo con esa señal (`solo=t23 senal=zumbido`, JIT sin escalones, dos corridas): la B pasa de 3,95 y 4,06 a 2,93 y 3,15 ms/s, y la A de 2,46 y 2,58 a 1,65 y 1,68. Lo que suma sobre las muescas de siempre pasa de +0,57 / +0,62 a −0,48 / −0,54.

Las variaciones de la 1, la 5, la 9, la 10 y la 11 están dentro del ruido. El apagado no cambió de código (las optimizaciones solo corren con su técnica encendida); su diferencia de una corrida a otra es ruido.

### La memoria por bloque ya en marcha

Igual que en la base: B 2,5 bytes por bloque de 2048 muestras en JIT (1,9 en NativeAOT), con la 11 o todas 8,1 (6,1); A 131,5 (98,6). Lo de la A ya estaba en la base con todo apagado: no es de las técnicas. Los arreglos nuevos (`xl`/`xr` de la 25, `zl`/`zr` de la 23) se piden en la primera lectura y no vuelven a pedirse mientras los bloques no crezcan.

## Las pruebas

- `dotnet build RocolaXp.csproj -c Release`: 0 errores, los 10 avisos de siempre (SYSLIB0054, SYSLIB0050, CA2022 y CA2014 en `Codigo/` y `Plataforma/`).
- `dotnet publish RocolaXp.csproj -c Release -r linux-x64 -p:RocolaPerfil=a4`: sin avisos IL ni AOT (los mismos 10 de arriba).
- Con `ROCOLA_OS=1`, `ROCOLA_DATOS` propio (las 6 canciones de tonos de 20 s hechas con ffmpeg y el `rocola_teclas.txt` pedido), `ROCOLA_RUN=<carpeta>/run`, `ROCOLA_PANTALLA=fuera:1024x768`, con el programa JIT y con el NativeAOT (mismos números en los dos y en la base):

| Orden | Resultado |
|---|---|
| `--prueba-tecnicas-a` | TODO BIEN (44 comprobaciones) |
| `--prueba-tecnicas-b` | TODO BIEN (79 comprobaciones) |
| `--prueba-tecnicas-c` | TODO BIEN (48 comprobaciones) |
| `--prueba-billar2` | TODO BIEN (99 comprobaciones) |
| `--prueba-unica` | TODO BIEN: 648 bien, 0 mal, 1 aviso (el mismo de la base: no se pudo armar el texto de `rocola_config.txt`) |
| `--prueba-telefono` | 54 bien y 0 mal |
| `--prueba-noche-finde` | TODO BIEN: 46 bien, 0 mal |
| `--prueba-tecnicas-huella` | idéntica a la base (JIT y NativeAOT) |

- `Pruebas/RocolaOs/ganchos.py`: TODO BIEN (avisa que esta copia no trae la base 2e03c01 para comparar `Codigo/` byte a byte; `git diff f67f045 -- sistema/rocola/Xp/Codigo Rocola` sale vacío).
- Ningún flujo de GitHub Actions lanzado.

## Lo que NO hice y por qué (propuestas)

Todo esto cambiaría lo que se oye aunque sea en el último bit, o necesita tu visto bueno:

1. **La 11 cuesta por su diseño, no por su código.** Con el paso alto en 120 Hz el filtro sale más corto (K = 1470) y el programa escoge N = 4096, que deja B = 1156 cuadros por bloque; con 80 Hz son N = 8192 y B = 3782. Eso es un 50 % más de FFT por muestra. Escoger N = 8192 también con 120 Hz (B = 5252) bajaría la FFT por muestra a menos de la mitad, pero cambia el redondeo (otros bits) y lo que tarda la primera lectura. Propuesta.
2. **La 1, la 4 y la 5: los filtros esperan su propia salida.** Ya van en registros (lo revisé en el código máquina del JIT, sin FMA). Cada bicuadrada necesita su salida anterior para la siguiente muestra (unos 16 ciclos por muestra), y eso no se acorta sin cambiar las cuentas. La única forma bit a bit que queda es hacer dos filtros independientes a la vez con SIMD de 2 carriles (por ejemplo `l1a` con `h1a` en la 1), cada carril con su misma cuenta: no reordena nada, pero es código más difícil y no sé qué procesador tiene la rocola del bar. Propuesta, solo si quieres.
3. **La 3: el `Math.Pow` por bin es de la técnica.** Cada bin entre dos bandas con distinta ganancia lleva una ganancia distinta. Calcularla interpolando en lineal, con tabla o con `Exp` cambiaría los bits. Juntar las dos FFT reales (centro y lado) en una sola compleja también. Propuestas.
4. **La 25:** una FFT real (de la mitad de tamaño) en el acumulador cambiaría los bits del tono que se guarda. Propuesta.
5. **Fuera del encargo:** la cadena A con todo apagado pide unos 131 bytes por bloque en marcha (98 en NativeAOT). No es de ninguna técnica; lo anoto por si quieres buscarlo.
