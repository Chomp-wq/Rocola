# Encargo C (sistema-49): LA CALMA DE LOS EFECTOS mientras el cliente usa la rocola

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella), en
`PENDIENTE.md` §1a el renglón **«Los efectos que no se calman mientras el cliente usa la rocola»**, y en `AGENTS.md` la entrada del
4-12-2026 «Peticiones del usuario del 4 de diciembre de 2026, para sistema-49 («busca si algo causa que la rocola se trage monedas…»)»,
punto (3), y la del 20-11-2026 sobre el cielo vivo (la regla 5: «se calma al 35 % mientras alguien elige»).

## Lo distinto de la base para este encargo
- Tu letra: **C**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-C` (compila a `.../obra49-C/bin`; baterías en `.../obra49-C/w`).
  El candado de las baterías pesadas: `/root/rocola-trabajo/fase11/pesado.lock` (otro programador lo usa a la vez: espera tu turno).
- EL PROGRAMA DE REFERENCIA (la rama sin tus cambios) ya está compilado en `/root/rocola-trabajo/ref-e80bfb7`.
- La regla «HASTA LAS 19:30 UTC…» de la base NO vale aquí.
- Tus ganchos libres: **g720 a g729** (lo esperado: UNO en `dimTgt`, `Codigo/Form1.cs` 2398; alguno más solo si de verdad no hay otra forma).
- Commits: en español (qué y por qué), terminando cada mensaje con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` y sin ningún nombre de modelo de IA.
- Otro programador trabaja a la vez en las teclas (`Plataforma/TeclasLinux.cs`, `Nativo/PantallaRocola.Vistas.cs`, `Nativo/PantallaRocola.Teclado.cs`,
  `Nativo/Hoja.Entrada.cs`): NO toques esos archivos.

## Lo que pidió el dueño
«con el buscador abierto, o como en otras cosas, mientras el cliente esté usando la rocola deben bajar la intensidad de efectos para no
molestar a la vista; en este caso identifiqué que la aurora boreal no baja su intensidad, pero podría haber más efectos que no sigan esta
norma, revísalo también». Es la regla que el dueño YA decidió (20-11-2026): **todo se calma al 35 % mientras alguien elige**. No pide
maqueta, pero sí CAPTURAS de antes y después de cada cosa que cambie, para enseñárselas.

## Lo que se sabe (compruébalo en el código antes de tocar nada)
- Hay DOS calmas. La de Rocola OS (`RocolaOsCielo.Escena.Calma`, `RocolaOsCieloEligiendo`: un botón hace menos de 15 s, o el buscador, la
  ayuda o Ctrl+F3 abiertos) la siguen las líneas de la aurora G, las nebulosas, las nubes, la lluvia, la luz del clima y las fiestas.
- La de XP (`bgDim`, `Codigo/Form1.cs` 2398: `dimTgt = (nowPlaying != null && !attractOn && (DateTime.Now - lastInput).TotalSeconds <
  BgDimIdleSecs) ? BgDimLevel : 1f;`) solo baja si suena una canción Y se tocó un botón hace menos de 10 s, y NO mira si el buscador está
  abierto. Con ella van el CUERPO de la aurora (`g.Dim`, `Codigo/Form1.Sonido.cs` 781), las estrellas y sus destellos (`bgDimResp`, `formStars.Dim`), y lo que lea `albumView.BgDim` / `panelSongs.BgDim`. Con el buscador abierto y el cliente pensando, a los 10 s la aurora y las estrellas
  vuelven a todo su brillo; y sin música no bajan nunca.
- No siguen ninguna calma: el sol y su halo, la luna y el rojo de la luna de sangre (`RocolaOs.CieloLuna*.cs`, el cuadrilátero que
  multiplica), las estrellas que se encienden al anochecer (DN4). La fugaz dorada de la moneda es un festejo a propósito: se queda.

## Lo que hay que hacer
1. **La calma de XP cuenta «eligiendo» también sin música**: con Rocola OS y el cielo vivo encendido, `dimTgt` baja a `BgDimLevel` cuando
   `RocolaOsCieloEligiendo` (o lo que ya diga «alguien elige»: buscador, ayuda, Ctrl+F3, un disco abierto, las paredes del buscador; repasa
   que la lista esté completa y que el disco abierto y las paredes del buscador cuenten) además de lo de XP. Un gancho de una línea en
   `dimTgt` que llame a una función tuya de `RocolaOs/`. Sin `ROCOLA_OS`, o con el cielo vivo apagado, XP exacto (bit a bit).
   CUIDADO: comprueba qué atenúa `bgDim` además del cielo (`albumView.BgDim`, `panelSongs.BgDim`, la rejilla, el buscador). Las PORTADAS,
   los TEXTOS y lo que el cliente lee NO deben atenuarse más de lo que hoy se atenúan con música; si `bgDim` los tocara en algún sitio
   donde hoy no se ven atenuados (por ejemplo la pared sin música), dilo con capturas y no lo dejes así: busca la forma (el orquestador
   decide si hace falta preguntar al dueño).
2. **Revisa UNO POR UNO los efectos que no se calman** y haz que sigan la calma de Rocola OS, con la misma suavidad que los demás
   (sin saltos): el sol y su halo, la luna (su brillo y su resplandor), el rojo de la luna de sangre (lo que tiñe el cielo: que baje con la
   calma como los demás efectos, sin que la luna deje de verse), las estrellas del anochecer. Busca TÚ si hay más (las fugaces que no son el
   festejo de la moneda, los relámpagos, los fuegos -ya tienen su 35 %-, el filo de vidrio, lo que pinte el cielo vivo y no lea la calma).
   Para cada uno di en el informe: qué hacía, qué hace ahora y su captura.
3. Nada cambia cuando nadie elige: el cielo en reposo, la atracción y el escaparate quedan IGUAL (compruébalo con capturas o con las
   huellas del cielo: `--prueba-cielo-huella` y las baterías `cielo`, `aurora-vibra`, `cielo-fiestas`, `letra-cielo` deben dar lo mismo que
   la referencia donde nadie elige).

## Cómo se prueba
- Amplía una orden de prueba del cielo (o una nueva `--prueba-calma`) con comprobaciones que fallen con el código de hoy: con el buscador
  abierto y sin tocar nada 12 s, el factor de la aurora XP sigue en `BgDimLevel`; sin música y eligiendo, también; nadie eligiendo, 1; el
  sol, la luna, el rojo de sangre y DN4 bajan al 35 % al elegir y vuelven al dejar de elegir.
- CAPTURAS a 1024x768 (mira cómo las sacan las baterías `cielo`, `aurora-vibra` y `catalogo`: `ROCOLA_CAPTURA`, `ROCOLA_CIELO_FECHA`, la
  hora forzada, `ROCOLA_CIELO_LUNA_TIPO=sangre`): para cada efecto, ANTES (referencia) y DESPUÉS (tu programa) en el mismo instante
  forzado: (a) buscador abierto de noche con la aurora, sin tocar nada 12 s, con música y sin música; (b) de día con el sol, eligiendo;
  (c) luna de sangre, eligiendo; (d) anochecer con DN4, eligiendo; (e) el reposo sin nadie (debe ser IGUAL). Déjalas en tu carpeta de
  apuntes con un índice (qué es cada una) y míralas tú: que nada quede raro (saltos, algo que desaparece, textos atenuados).
- Baterías (con el candado, comparando cada MAL con la referencia): `cielo`, `aurora-vibra`, `cielo-fiestas`, `letra-cielo`, `catalogo`
  (sus partes del buscador y las paredes), `buscador2`. `python3 Pruebas/RocolaOs/ganchos.py` TODO BIEN; 0 errores y los 10 avisos.

## Lo que NO es tuyo
- La aurora más suave (`AurCols`) y los colores de la fiesta solo sin música: van en otro encargo, con maqueta.
- Nada de las decoraciones de las fiestas (otro encargo, con maqueta).
