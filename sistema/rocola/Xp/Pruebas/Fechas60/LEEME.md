# Las 22 fechas nuevas: cómo se pasa una de la maqueta a la rocola

La maqueta que aprobó el dueño (24-12-2026) está en `maqueta/` tal cual: `deco.js` es el motor y `f/CLAVE.js` cada fecha. No se toca. Aquí se pasa a C# línea por línea
y un comparador revisa, dibujo por dibujo, que salga lo mismo. No se arregla ni se mejora nada: **igual que la maqueta**, también en lo raro.

## Qué archivo es de quién

| Archivo | Qué es |
|---|---|
| `RocolaOs/RocolaOs.F6Fecha_CLAVE.cs` | **El único que tocas**: tu fecha |
| `RocolaOs/RocolaOs.F6Fecha.cs` | La clase base, las opciones de cada dibujo y la lista de las 22 (ya están todas) |
| `RocolaOs/RocolaOs.F6Motor*.cs` | El motor: solo cuentas y vértices, no toca la tarjeta |
| `RocolaOs/RocolaOs.F6Hojas.cs`, `Recursos/fechas/` | Hechos por `hojas.py`: los números de las imágenes, las hojas y sus datos |
| `RocolaOs/RocolaOs.F6Fecha_navidad.cs` | **El ejemplo**: léelo junto a `maqueta/f/navidad.js` antes de empezar |

Si crees que el motor está mal, no lo cambies: `motor/` lo prueba entero (`./prueba.sh compara todo1 todo2 todo3`) y sale IGUAL. Casi siempre es una opción mal pasada.
Si de verdad es el motor, dilo con el renglón de la diferencia.

## Cómo se trabaja

1. Quita `Hecha => false` de tu archivo, pon arriba `using D = Rocola.RocolaOsF6; using O = Rocola.RocolaOsF6O;` y pasa el constructor (lo que la fecha dice de sí misma).
2. Pasa las funciones de una en una y corre `./prueba.sh compara CLAVE` (unos 10 s). Las que faltan salen como «en C# falta».
3. Cuando diga `IGUAL CLAVE` y `IGUAL CLAVE (suave)`, corre `./prueba.sh brinca CLAVE` (debe decir `SIN BRINCOS`) y `./prueba.sh mide CLAVE` (debe decir
   `CERO bytes pedidos en todos los cuadros`).

## En JS se escribe así, en C# así

| Maqueta | C# |
|---|---|
| `DECO.fecha('x',{pie:9,nombre:..,aurora:['1,2,3'],gorro:{..},onda:['#ff4a55'],cabeza:{..}, …})` | el constructor: `pie = 9; nombre = ".."; aurora = new[] { C(1, 2, 3) }; gorro = new RocolaOsF6Gorro { .. }; onda = new uint[] { 0xff4a55 }; cabeza = new RocolaOsF6Cabeza { .. };` (`dice` no se pasa) |
| `viste:{arriba:{img:'n',alto:27,en:{barra:1.1,boton:.6}},abajo:..,esquina:..}` | `arriba = new RocolaOsF6Viste { img = I.n, alto = 27, en = En(barra: 1.1, boton: .6) }; abajo = ..; esquina = ..;` |
| `arriba(D){..}` `vuela(D)` `abajo(D)` `delante(D)` `elegido(D,a,b,m)` `alVestir(D,t,a,b,w,h,r)` | `internal override void Arriba() {..}` `Vuela()` `Abajo()` `Delante()` `Elegido(double a, double b, double m)` `AlVestir(int t, double a, double b, double w, double h, double r)` |
| `this.piso(D)`, `const f=(D,x)=>..`, `DECO.F.bandera.paloma(..)` | un método privado de tu clase (`static` si no usa sus variables) |
| al final, `{const f=DECO.F.x,ab=f.abajo;f.abajo=D=>{..ab.call(f,D)..}}` | `Abajo()` con lo de afuera, que llama a `Piso()` con lo de adentro (como en Navidad) |
| `D.lz.dia` | `D.dia` |
| `D.t D.e D.al D.y0 D.pie D.lis D.qui D.ca D.viento D.golpe D.suena D.hora D.cuota D.sinF` | igual, con el mismo nombre. `D.e`, `D.pie` y `D.al` se pueden cambiar y regresar, como en la maqueta |
| `D.b[i]\|\|0`, `const b=D.b` | `D.b[i]` (son 16 lugares; de 8 en adelante, cero), `double[] b = D.b` |
| `D.portada` `D.cu` | igual; pueden ser `null`. `D.portada[3]` (quieta) es 1 o 0: `D.portada[3] != 0` |
| `D.modo==='atraccion'` | `D.modo == D.atraccion` (`extendido normal disco buscador ayuda`) |
| `t==='barra'` en alVestir | `t == D.barra` (`letras boton buscar panel lista tarjeta pastilla lente marco cubo casilla`) |
| `D.hace('moneda')` `D.veces('elige')` `D.en('cambia',3)` | `D.Hace(D.moneda)` `D.Veces(D.elige)` `D.En(D.cambia, 3)` |
| `D.sp('mono',x,y,{h:62,ay:.16,voltea:true,crudo:1})` | `D.Sp(I.mono, x, y, new() { h = 62, ay = .16, voltea = true, crudo = true })` |
| `'copo'+i`, `'flor'+k` | `I.copo0 + i`; si la primera es `cor1`, `I.cor1 + (k - 1)`. Las series van seguidas |
| nombres con dos números: `D.vuelta('foil'+c,5,u,..)`, `s:['foil0','foil1'],cuadros:5` (foil, petalo, co, gis, papelito, pe) | `D.Vuelta(I.foil00 + c * 5, 5, u, ..)`, `s = { I.foil00, I.foil10 }` |
| `{...o,al:.5}` | `o with { al = .5 }` |
| `{h:9,...o}` | manda lo de `o`: pon `h` solo si `o` no la trae |
| `'255,206,120'` · `'#d9b45c'` | `C(255, 206, 120)` · `0xd9b45c` |
| `hilo:0` · `sombra:0` · `gira:0` | `hilo = 0` (sin hilo) · `sombra = 0` · `gira = 0` |
| `D.luz(x,y,r,'1,2,3',f,ry)` `D.sombra` `D.espejo` `D.ondea` `D.olaY` `D.cuelga` `D.vuelta('copo',8,u,x,y,{..})` `D.suelo` `D.tira(n,a,b,w,h,{al:f})` | `D.Luz(x, y, r, C(1, 2, 3), f, ry)` `D.Sombra` `D.Espejo` `D.Ondea` `D.OlaY` `D.Cuelga` `D.Vuelta(I.copo0, 8, u, x, y, new() {..})` `D.Suelo` `D.Tira(n, a, b, w, h, f)` |
| `const [X,Y,g]=D.cuelga(..)` · `const [fw,fh]=D.mide('n')` | `var p = D.Cuelga(..);` y `p.x p.y p.g` · `var (fw, fh) = D.Mide(I.n);` |
| `(DECO.puntos('arbol')\|\|[]).forEach((p,i)=>..)` | `var P = D.Puntos(I.arbol); for (int i = 0; i < P.Length; i++) { .. P[i][0], P[i][1] .. }` |
| `D.cae({s:['copo'],cuadros:8,n:24,tam:[13,36],halo:['1,2,3',1.4,.3]})` | `D.Cae(new() { s = COPO, cuadros = 8, n = 24, tam = (13, 36), halo = C(1, 2, 3), haloR = 1.4, haloF = .3 })`, con `private static readonly int[] COPO = { I.copo0 };` |
| `D.sube` `D.chispas` `D.estalla(['a','b'],x,y,u,{n:20,v:400,tam:[12,26]})` | igual: `D.Sube(new() {..})` `D.Chispas(new() { c = COLORES, .. })` `D.Estalla(LISTA, x, y, u, new() { n = 20, v = 400, tam = (12, 26) })` |
| `D.fila([['arbol',62,176,{pared:1,luces:[[.5,.06,34,'255,206,90',.6,'fijo']]}],['reno',262,128]])` | `D.Pon(I.arbol, 62, 176, new() { pared = true }); D.Foco(.5, .06, 34, C(255, 206, 90), .6, D.fijo); D.Pon(I.reno, 262, 128); D.Fila();` |
| la fila con `.filter` o `.map` | un `if` delante del `Pon`, o la cuenta hecha en las opciones de cada `Pon`. El orden y los que quedan importan |
| `D.late('vela',f)` `D.ola` `D.z` `D.racha` `D.lim` `D.mez` `D.sv` `D.az` `D.mod` | `D.Late(D.vela, f)` `D.Ola` `D.Z` `D.Racha` `D.Lim` `D.Mez` `D.Sv` `D.Az` `D.Mod` |
| `a\|\|b` · `a??b` (números) | `D.Or(a, b)` (también cambia el 0) · `D.Ni(a, b)` |
| `Math.round(v)` | `D.Round(v)` (el de C# redondea distinto) |
| `x**2`, `Math.pow(x,.6)`, `Math.hypot(a,b)`, `Math.sign(v)` | `x * x`, `Math.Pow(x, .6)`, `Math.Sqrt(a * a + b * b)`, `(v > 0 ? 1 : v < 0 ? -1 : 0)` |
| `for(const s of [-1,1])` | `for (int s = -1; s <= 1; s += 2)` |

## Los tropiezos

- **Entre enteros, C# tira los decimales.** `i/7` es `i / 7.0`; `(i+.5)/10` ya está bien. Es la falla más común.
- **Los `get`.** El de hasta afuera se quedó con lo que valía al cargar la página (en «atraccion»): `pie` es **siempre** 28 en bandera y 27 en santa_cruz. Los de adentro
  (`en`, `sube`, `cabeza.img`) sí cambian: van en `Ajusta()`, que corre antes de cada cuadro (`arriba.en[D.barra] = D.modo == D.extendido ? 0 : 1;`).
- **`DECO.modo` no existe** (el bueno es `DECO.D.modo`): en amor, madres y mujer `DECO.modo==='extendido'?A:B` vale siempre `B`. Se pasa `B`, porque así se aprobó.
  `D.chica` tampoco existe: es `false`. `D.hora` siempre viene.
- **`||` no es `??`.** Con `||`, un 0 también toma el otro valor. Las opciones que no pones valen «sin poner» (NaN) y el motor ya les da su valor de fábrica: no las rellenes.
- **`h:0` no pinta**; no poner `h` pinta a su tamaño. Si una cuenta puede dar 0 o menos, pásala igual.
- **Lo que la fecha guarda entre cuadros** (un `let` de afuera, `D.F=..` en candelaria, `DECO.F.amor.cabeza.alto=..`): una variable de tu clase, sin regresarla a cero sola.
- **`D.az(...)` y los relojes van en `double`**, con las mismas cuentas y en el mismo orden. Nada de `float`.
- **`D.t*(algo que cambia)` brinca en la rocola.** En la maqueta el viento no cambia; en el bar sí, y con horas de prendida `t*viento` salta de lugar en cada cuadro. Lo
  mismo con `D.suena` o una banda dentro del paréntesis. Se pasa a `D.Reloj(cual, algo)`: da lo mismo en el comparador y en la rocola se va sumando. `cual` es un número
  tuyo, uno por cosa (`0`, `1 + i`...). Donde sale: anio_nuevo (`D.t*(.16+(D.suena?.10:0))`), bandera, independencia y revolucion (`..*D.viento`), nino
  (`D.suena?7+5*D.b[6]:3`) y primavera (`x*v*(1+D.viento*.4)` es `D.Reloj(cual, v * (1 + D.viento * .4))`).
- **`D.suena ? a : b` en un lugar** (una pelota, las cuentas de un ábaco): al empezar o acabar la música salta de uno a otro. `D.Mez(b, a, D.musica)` da lo mismo en el
  comparador y en la rocola pasa en medio segundo. En una luz o un color no hace falta.
- **Una vuelta que se cuenta con `D.y0`** (`D.mod(v*D.t, D.y0-..)`, lo que sube o baja por su cuenta): la raya se mueve al abrir «ahora suena» y todo cambiaría de lugar.
  La vuelta se cuenta con `D.Raya` (la raya quieta de esa pantalla) y `D.y0` solo estira lo que sale: `k = D.Mod(.., D.Raya) / D.Raya`, `y = D.y0 * k`. Casi todo el que lo hace
  puede usar `Cae` o `Sube`, que ya lo traen.
- **Nada de memoria por cuadro**: ni `new` de clases o arreglos, ni textos, ni LINQ, ni `Func`/lambdas que usen variables de afuera. Las listas, `private static readonly`.
  Sí se vale: `new() {..}` de opciones (no pide memoria), tuplas, y funciones locales llamadas directo. Una tabla chica adentro: `ReadOnlySpan<double> R = [1, 2, 3];`.
- **`crudo`**: la hoja trae aparte las imágenes que se pintan crudas. Si el comparador dice «la hoja no la trae cruda», el `crudo` de tu C# no es el de la maqueta.
- **Lo que no se ve también cuenta**: el orden de los dibujos es el de la maqueta. Lo que queda fuera de la pantalla o con transparencia menor de .004 no se apunta en ninguno de los dos.

## Cómo se lee una diferencia

```
DIFERENCIA 1 en navidad
  escena 20, cuadro 1: normal, t=34.067, hora 21, con musica, viento 0.4, portada quieta
  pintando: delante
  dibujo 1 de 1: otro lugar, por 0.147 puntos
    maqueta imagen mono  centro 28.751, 144.774  mide 61.195 x 45.628 (cuadro completo 67.1 x 62)  giro -0.22  al 0.016
    C#      imagen mono  centro 28.763, 144.828  mide 61.392 x 45.775 (cuadro completo 67.316 x 62.2)  giro -0.22  al 0.016
  1350 llamadas con mono: otro lugar
```

- «pintando» dice en qué función buscar: `tras` = `Vuela` y luego `Abajo`; `arriba` = `Arriba`; `delante` = `Elegido` (en la pared) y luego `Delante`; `viste boton (..)` = las orillas,
  las esquinas y `AlVestir`; `gorro`; `avance` = la barra de la canción (`onda` y `cabeza`).
- El último número de «cuadro completo» es la `h`: aquí la maqueta puso 62 y el C# 62.2.
- «otra imagen», «otra clase de dibujo», «falta» o «sobra»: algo se pinta de más o de menos, o en otro orden, desde ahí. El renglón «el de antes, igual» dice hasta dónde iba bien.
- «sucesos» dice qué pasó antes: si solo falla después de `elige`, es lo de elegir.
- Si solo falla la corrida `(suave)`, algo usa `D.tViento`, `D.tCalma` o `D.Raya` con otra cuenta que la de la maqueta (lo de `D.Reloj` ahí no se compara: lo mira `brinca`).
- Si todavía te faltan funciones, las primeras diferencias son todas de «en C# falta»: la cuenta del final dice si además hay de otra clase.
- Solo se enseñan las primeras 3 (`CUANTAS=10 ./prueba.sh ..` para más) y al final la cuenta por imagen. Arregla la primera y vuelve a correr.
- Se perdonan 0,05 puntos de lugar y 0,004 de transparencia. Nada más.

Las escenas están en `momentos.js`: las seis pantallas, horas y climas, con y sin música, cada suceso 8 segundos a 15 cuadros por segundo, sucesos encimados, la lista que
entra y sale, la portada quieta y girando, y de una pantalla a otra. Los nombres quedan en `/tmp/f60-prueba-*/CLAVE.escenas`.

## Como corre en la rocola (no en la maqueta)

La maqueta cambia de pantalla de tajo y su calma y su viento no se mueven. En la rocola la calma baja cada vez que alguien toca un botón y las pantallas entran y salen
poco a poco. Por eso el motor tiene dos maneras: `DeTajo` (solo `compara`, igual a la maqueta) y la de la rocola. `compara` corre también la segunda (`suave`) con la calma
y el viento fijos, donde debe dar lo mismo; y `brinca` corre 38 segundos de rocola de verdad y revisa cuadro por cuadro que nada salte, salga ni se vaya de golpe
(lo que así es en la maqueta, como una tecla que se prende o una rueda que cruza de prisa, lo reconoce y no lo cuenta; `brinca` no mira los sucesos). `todo1` no sale limpio ahí: sus copos desaparecen al tocar el piso, para probar `posa:0`.
Para una fecha: mientras se cambia de pantalla tus funciones se llaman **dos veces** en el mismo cuadro, una con cada `D.modo`. No cuentes cuadros ni sumes `dt` ahí.

Para quien engancha (`RocolaOsF6Estado` y `RocolaOs.F6Motor.cs`):

- Todo va en puntos de cuentas: 1280 de ancho, `alto` = Height / k (en 0, 1024) y `k` = Width / 1280.
- `y0` es la raya de este cuadro, también mientras sube o baja; `rayaPared` y `rayaSuena`, donde queda quieta. Dar **siempre las dos**: lo que cae cuenta su recorrido con ellas.
- `reposo` = `Escena.Reposo`. De ahí sale la mezcla entre la pared y «ahora suena». Las demás pantallas se mezclan solas en 0,35 s, también al ir al disco y al buscador.
- `ta` es lo **nublado** (`Luz.Tapado`) y `dia`, `Luz.Dia` (sin él, el humo del Día del Padre sale de día como de noche).
- `hayPortada` con `portadaX/Y/L`, y `zonas` con `nZonas` (de cinco en cinco): lo de verdad. Sin ponerlos, lo de la maqueta. Se copian: el arreglo se puede reusar.
- `Pasa(suceso)` va **después** de `Cuadro` y antes de `Tras`.
- `Tras()` y `Arriba()` pintan ya las dos pantallas con su peso. `Delante()` pinta la de `modo`, con lo que lleva de entrada; `DelanteDe(pantalla)` pinta la que se le diga, también
  la que se va (nada si ya no está). `Peso(pantalla)` dice cuánto se ve (0 a 1).
- Al abrir y cerrar «ahora suena» se visten las dos franjas en el mismo cuadro, y varias fechas las visten distinto: `int h = RocolaOsF6.EnPantalla(RocolaOsF6.extendido);` antes de
  vestir la grande y sus tarjetas, `EnPantalla(RocolaOsF6.normal)` antes de la chica, y al acabar `EnPantalla(h)`. Sin eso, a la mitad cambian de golpe.

## Verlo con los ojos

`foto.js` pinta los vértices de C# en una sola llamada (como la rocola) y los pone junto a la maqueta y a lo que cambia (por 8):

```
node volcador.js navidad 2>/dev/null | dotnet /tmp/f60-prueba-XXXX/fechas60.dll vertices navidad CARPETA 1 30 21 25     (escena y cuadro)
ADORNOS=carpeta_con_pag_y_sal NODE_PATH=$(npm root -g) node foto.js navidad CARPETA 1 30 21 25
```

La guirnalda (`Ondea`) y las orillas (`Tira`) van en una sola malla continua; la maqueta las pega en rebanadas encimadas .4 y .7 puntos. Por eso ahí la foto cambia:
menos de un punto en reposo y hasta unos cinco cuando la guirnalda se sacude (la maqueta deja escalones entre rebanadas y aquí no). Es lo único que se hizo distinto a propósito.

`compara` revisa las dos cosas en cada dibujo: lo que el motor apunta contra la maqueta, y que los vértices que se mandan a la tarjeta (`Vertices.cs`) caigan donde eso dice, con su
color y sin tomar ni un punto de la imagen vecina. En la malla de la guirnalda pide que pase por la mitad de cada rebanada, a menos de 0,2 puntos.

## Rehacer las hojas

`python -I hojas.py CARPETA_DE_ADORNOS [CLAVE ..]` (PIL y numpy; `MALLAS=archivo` guarda las mallas, que son lo que tarda). Si una imagen cambia de «con tinta» a `crudo`, se
apunta en `CRUDAS` o `DOBLES`: `volcador.js` dice las listas al acabar. Quien suba la hoja a la tarjeta le pasa antes `RocolaOsF6Hoja.Aclara`.
