# rocola-letra

Pone la hora a cada palabra de la letra oyendo la cancion. Un solo ejecutable, con los pesos (8 bits) y el diccionario dentro;
no lee ni escribe archivos (salvo el de abajo). Se abre como proceso aparte; va al fondo (la prioridad del hilo de fondo de la rocola que lo abre, `nice_fondo`; 19 si lo abre otro; disco en reposo) y muere con quien lo abrio.

## Compilar (desde ESTA carpeta)
`cargo build --release` -> `target/release/rocola-letra` (13 MB). `.cargo/config.toml` pide AVX y FMA sin AVX2; cargo solo lo lee
si se compila desde aqui (si no, `build.rs` para la compilacion). Sin paquetes de fuera.

## Protocolo
- `rocola-letra --version` -> `rocola-letra N` (N sube cuando cambian los resultados). Sin argumentos: codigo 2.
- `rocola-letra --mide`, por la entrada: `LETRA1 TASA MUESTRAS RENGLONES USO\n`; RENGLONES de `INI FIN\tVERSO\n`; y el sonido
  float32 little-endian mono hasta que se cierra la entrada.
- Salida: `OK idioma=es|en|otro usa=0|1 seguridad=X desfase=S renglones=USADOS/TODOS cpu=S memoria=MB mult=COMO porque=TEXTO` y por renglon
  `I U SEG T0 .. Tn-1 FIN`. `porque`: bien, sin-letra, sin-sonido, demasiado-larga (mas de 20 min), otro-idioma, no-se-oye,
  letra-no-coincide. `seguridad` y `SEG`: de 0 a 1.
- Falla: codigo distinto de 0 y un renglon en el error estandar. Si la entrada calla 2 minutos, sale.
- Los renglones cuentan en `USADOS/TODOS` por todos los que llegaron.

- `ROCOLA_LETRA_OIDO=ARCHIVO` (lo pone la rocola, en RUN): guarda ahi lo que oyeron las dos redes de la ultima cancion (unos 2 MB: las probabilidades y lo
  fuerte que suena la voz en cada cuadro, no la voz) y, si la
  siguiente vez llegan el mismo sonido y los mismos pedazos, no las vuelve a correr. Sale bit a bit lo mismo. Sin la variable, nada.

## Que hace
1. Lleva el sonido a 44 100 Hz; separa la voz (solo donde hay letra, con 5 s de margen) y saca la probabilidad de cada sonido.
2. Alinea TODA la letra de una vez (un camino por la cancion entera; entre versos puede sonar voz que no esta en la letra) sin pegarla a
   ninguna hora: el corrimiento de la letra es el que dicen mas versos a la vez. Si no se ponen de acuerdo (se va corriendo, o es de otra
   version), cada verso puede llevar el suyo.
3. La alinea otra vez, cada verso cerca de su hora ya corrida, y compara cada uno contra otros pedazos de la misma letra; si casi ninguno
   gana, no toca la cancion. Un verso que se va muy lejos no se da (los demas si).
4. El final de cada renglon se alarga mientras la voz siga sonando.

## Las cuentas
Las redes corren con los pesos en 8 bits, como vienen, y la entrada en 16 (`src/ent16.rs`): sumas exactas en enteros de 32. En un AMD con XOP (el A4)
multiplica y suma en una instruccion (`vpmadcswd`); si no la hay, en dos, y sale bit a bit lo mismo. Antes de usarla se comprueba con una cuenta chica
contra las dos; `ROCOLA_LETRA_SIN_XOP=1` la prohibe (la rocola la pone si el programa murio por instruccion desconocida, codigo 132). `mult=` dice como
quedo: `xop`, `dos`, `xop-mal` (la comprobacion no salio igual) o `-` (no se hicieron cuentas: ya estaban guardadas o no se oyo).
Con `--features pruebas`, `ROCOLA_LETRA_MULT=0|1|2`: dos instrucciones, XOP o AVX-VNNI (la misma cuenta que XOP, para probarla en un Intel nuevo), y
`ROCOLA_LETRA_CPU_XOP=1` hace como que el procesador la tiene.

## Pruebas
- `python3 -I pruebas/corta.py` (sin datos de fuera): protocolo y aguante. Dice BIEN o MAL.
- `cargo test --release`: las filas sueltas y los ceros contra la cuenta hecha a mano, y la comprobacion de XOP.
- `python3 -I pruebas/filas.py ANTES AHORA` y `pruebas/raro.py ANTES AHORA`: sin datos de fuera, contra el programa de antes de tocar las redes (los dos con
  `--features pruebas`; sin la marca no guardan nada y dicen MAL): el ultimo pedazo de 0 a 7 cuadros y sonido raro.
- `python3 -I pruebas/marca.py` (sin datos ni programas): que esas dos no digan BIEN sin haber comparado.
- `python3 -I pruebas/instrucciones.py`: que no haya AVX2 ni nada que el A4 no tenga.
- `pruebas/canciones.py`: con JamendoLyrics (no esta aqui; `ROCOLA_JAM`), el acierto. Ver su cabecera.
  `raras CARPETA N`: letras maltratadas al azar; ninguna salida debe ser de las que `LetraIa.cs` tira.
- `--features pruebas` deja guardar y leer las probabilidades en archivos; el ejecutable de la rocola se compila SIN eso.

## Rehacer los pesos
`python3 -I herramientas/arma_pesos.py vocals-b62c91ce.pth checkpoint_Baseline cmudict.dict pesos` (ver LICENCIAS.txt).

No se ha probado en el A4.
