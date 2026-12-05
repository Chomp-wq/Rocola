# Fase 11: la aurora que vibra (opcion G)

28-11-2026. Decision del dueno del 27-11-2026 (de la presentacion de la aurora, maqueta `aurora.html`, `drawFusion`): «la G es increible, esa
sera». Solo Rocola OS, solo la tarjeta. Archivos: `RocolaOs/RocolaOs.AuroraVibra.cs` (la funcion, el cliente del cuerpo, la malla, el banco),
`RocolaOs/RocolaOs.AuroraVibraHoja.cs` (la hojita «Aurora» de Ctrl+F4) y dos ganchos en `Codigo/D3D9Star.cs` (g500 y g501, dentro de
`DrawAurora`). Prueba: `Pruebas/RocolaOs/aurora-vibra/` (`prueba.sh`, `datos.sh`, `musica.sh`, `hoja.py`).

## Que es

La aurora de hoy (sus 8 bandas, la forma de lomas que suben con las frecuencias, el filo de neon arriba y la raya del horizonte abajo) con
**siete lineas de luz por dentro** (fracciones 0, .17, .33, .5, .67, .84 y 1 de la altura de la aurora en cada x: la de abajo es la raya del
horizonte, la de arriba el filo de neon) que ondulan con la musica: suma por banda de senos con longitudes de onda 920, 620, 400, 260, 160, 100,
62 y 38 px y amplitudes 26, 22, 17, 13, 9, 6, 4 y 2,6 px por la energia de cada una de las 8 bandas (graves anchas y lentas, agudos finas y
rapidas). Cada linea es una cinta de cuatro bandas (borde, halo, nucleo, halo, borde) que suma luz; el nucleo se aclara hacia el blanco (.5 la
de abajo, .45 la de arriba, .28 las de en medio). El color va del pie a la punta (el pie de la columna, el de su cortina arriba) y de los
graves a los agudos.

## Como se enchufa

- **Funcion `aurora_vibra`** (rocola_os.txt, ENCENDIDA de fabrica; vale al siguiente arranque, como la letra en el cielo). Hace falta el cielo
  vivo en marcha (alguna de sus cuatro funciones): sin el, sin ROCOLA_OS o con `aurora_vibra=0`, la aurora es la de XP exacta (`Toma` es false y
  los dos ganchos devuelven lo de XP; la prueba `apagado` lo compara con la cinta de la tarjeta).
- **g500** (`DrawAurora`): con G, el brillo de XP (el filo de neon y la raya: `AurBrilloConHalo`) no se arma (`nb2 = 0`); las lineas de arriba y
  de abajo de G lo sustituyen.
- **g501** (`DrawAurora`, tras el brillo de XP): `RocolaOsVibraPinta`: la bruma de la raya (como la de hoy) y las siete lineas, sumando luz
  (`DrawMeshAdd`). La malla se rehace cuando se rehace la aurora (cada muestra de la onda) y se vuelve a dibujar cada cuadro.
- **El cuerpo**, un poco mas tenue (alfa por 0,78: la maqueta lo pone `.38+.42v` frente a `.5+.5v`): un cliente de la columna de la aurora
  (`RocolaOsVibraCuerpo`, orden de las fiestas + 50: despues de FI1; DN5 va despues de todos).
- **El reflejo** bajo el horizonte es el de hoy (lee `aurHs`, `aurNc`, `aurNi`, que no cambian).
- **Los colores de la cancion y de las fiestas (FI1)**: salen de las mismas tablas (`aurLc` el pie, `aurNc` la punta), ya con lo de las
  fiestas puesto por g128. **La regla 3 de dia**: el brillo de las lineas es el de la raya (`aurLi`, con la luz de la hora de DN5) a la del
  filo (`aurNi`), asi que DN5 sigue bajando lo que baja.
- **La calma (regla 5)**: el brillo y la amplitud se multiplican por la calma (1 normal, 0,35 mientras alguien elige).
- **Sin musica** (reposo): la energia de cada banda es la quieta de la maqueta (`STEADY * .5`), mezclada con la de la musica segun `au.Calma`.
- Hoja Imagen de Ctrl+F4: pestana «Aurora» con el interruptor, lo que hace y si esta en marcha (vertices y milisegundos de la ultima malla).
- `/run/rocola-vivo.txt`: `aurora_vibra=1 lineas=7 vertices=N armados=N ultimo_ms=X`.

## Brillo y luz (ajustes del 28-11-2026, tras ver la hoja contra la maqueta)

- Las lineas tienen una base siempre visible (`.9 + .3 v`, con `v` la energia de la columna sacada de su altura) y no siguen a `aurLi`/`aurNi` hasta apagarse.
  La navegacion las baja poco (`.8 + .2 Dim`) y la calma (regla 5) baja su brillo a .7 con el 35 % (el movimiento si baja del todo).
- Nucleo claro de 1,6 px arriba y 1,4 px abajo, halo a .45 del nucleo, resplandor de 13 y 11 px.
- El cuerpo de la aurora de XP sube 1,35 veces (`CuerpoK`), con tope de 1.
- De dia (regla 3) las lineas y la bruma suman `.15 + .85 noche` de su luz y el cuerpo no sube (`CuerpoK` solo de noche): con el brillo nuevo y media luz la regla 3 daba MAL (reposo 0,271); medido de nuevo con `.15 + .85 noche`: 8/8 (reposo 0,119 con G y 0,121 con XP, escaparate 0,119 y 0,128, pared ya BIEN).

## Costo (28-11-2026, `rocola-xp --prueba-aurora-vibra`, un nucleo de esta maquina, JIT, 1024 px)

| | ms por malla | vertices | llamadas de dibujo |
|---|---|---|---|
| G, paso 12 px | 0,225 | 16 092 | 2 (bruma y lineas) |
| G, paso 16 px (AuroraLigera) | 0,160 | 12 132 | 2 |
| XP: relleno + brillo | 0,121 | 16 632 | 2 |
| XP: solo el brillo (lo que G sustituye) | 0,057 | 7 992 | 1 |

Neto de G sobre la aurora de XP: +0,10 ms por malla y ningun vertice de mas (G no arma el brillo de XP). La malla se rehace con cada muestra de la onda (24 a 60 por segundo): en la rocola entera, 3 104 mallas en 70 s, 0,308 ms de media (≈1,4 % de un nucleo). CPU total de la rocola en 70 s: 224,8 s con G y 235,6 s con la aurora de XP (maquina cargada y llvmpipe: no es una medida del A4, solo dice que no se nota). No medido en el A4.

## Suavidad de la aurora (4-12-2026, obra 49, encargo AU)

Peticion del dueno: «mas subdivisiones en la aurora boreal para que se vea mas suave, como un setting grafico». Mando nuevo en Ctrl+F3 -> Cielo -> Aurora y nebulosas, en la tarjeta «LA AURORA»: **Suavidad de la aurora** (`aurora_suave=`, 0 a 2, se declara en la funcion `aurora_vibra`, vale en vivo):

| Grado | Trozos de la malla de XP (`AurCols`) | Contorno | Lineas de la aurora G (paso en px) |
|---|---|---|---|
| 0 «Como hoy» | 144 | 288 | 12 (16 con AuroraLigera) |
| 1 «Suave» (de fabrica) | 216 | 432 | 9 (12 con AuroraLigera) |
| 2 «Muy suave» | 288 | 576 | 6 (8 con AuroraLigera) |

**Como hoy es lo de siempre bit a bit**: con el grado 0 el gancho de suavizado devuelve falso (corre el codigo de XP), las tablas de perfil son las mismas y el paso de las lineas es el de antes (cintas iguales a la referencia: parte `suave` de la bateria `aurora-vibra`).

Ganchos (una linea cada uno, `Codigo/`): g800 `AurCols` (de constante a `RocolaOsAuroraSuave.Cols`), g801 `AurContCols` y g802 `AurBrilloVtx` (siguen a `AurCols`), g803 `AurSuaviza` (con mas trozos el 1-4-6-4-1 de 5 columnas se toma a pasos fraccionarios para que el ancho en pixeles sea el mismo; `RocolaOsAurSuaviza`), g804 `AurPerfilColumna` (las tablas de perfil por grado, `RocolaOsPerfil`). Al cambiar el mando `RocolaOsAuroraSuaveCambia` (colgado de la funcion g129 que ya vigila la aurora) tira los arreglos de la malla y la rehace sola. Codigo: `RocolaOs/RocolaOs.AuroraSuave.cs`; orden `--prueba-aurora-suave` (33 comprobaciones: la media de XP igual a 144, el mismo perfil y la misma silueta a mas trozos, mallas continuas sin huecos ni costuras, lineas de G completas, reflejo).

Costo por malla (JIT, un nucleo de esta maquina, 1024 px; ms y vertices):

| | relleno XP | filo XP | G (bruma y lineas) | G ligera |
|---|---|---|---|---|
| Como hoy | 0,012 (8 640) | 0,014 (7 992) | 0,05-0,06 (16 092) | 0,04-0,05 (11 700) |
| Suave | 0,018 (12 960) | 0,021 (11 448) | 0,064-0,075 (21 312) | 0,05 (15 660) |
| Muy suave | 0,024-0,028 (17 280) | 0,027 (14 904) | 0,095 (31 752) | 0,07-0,086 (23 400) |

Subida de vertices por cuadro: ~25 000 (0,7 MB) hoy, ~49 000 (1,4 MB) en Muy suave. Suave es casi igual de ligera; Muy suave duplica la subida y es lo que pesaria en el A4 (sin medir alli). Valor de fabrica: Como hoy hasta que el dueno vea las capturas (OBRA_49/maquetas/aurora). Propuesta (no hecha): «Calidad de la imagen» Ligera (y Baja) deberia dejar la suavidad en «Como hoy».

**Decision del dueno (4-12-2026, al ver la pagina): «La aurora esta bien en suave».** DE FABRICA `aurora_suave=1` (Suave; `RocolaOsClave.Entero` con 1 y `NivelClave()` devuelve 1 si el valor falta o no vale). La pregunta 2 no la contesto: se toma lo recomendado: con «Calidad de la imagen: Ligera» (Ctrl+F3 -> Equipo, el preset Performance; `RocolaOsAuroraSuave.Ligera()` pregunta a `Form1.RocolaOsCalidadLigera()` = `UnicaCalidadAhora() == 3`, como mucho cada 0,5 s) la suavidad que VALE vuelve a «Como hoy» (0); el mando sigue ensenando lo guardado y dice en gris «Con «Calidad de la imagen: Ligera» la aurora va como hoy.»; con Alta, Media o Baja vale lo guardado. Sin clave nueva ni gancho nuevo. Las pruebas que comparan con XP escriben `aurora_suave=0` (cielo, aurora-vibra, calma, letra-cielo, cielo-vidrio/fabrica, cielo-sol, cielo-clima).
