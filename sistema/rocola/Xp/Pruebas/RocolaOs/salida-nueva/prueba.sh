#!/bin/bash
# LA PRUEBA DE LA SALIDA NUEVA (cadena de audio nueva, 27-11-2026; RocolaOs/RocolaOs.SalidaNueva*.cs; CADENA_NUEVA_salida.md). Fuera de pantalla,
# sin sonido de verdad: la tarjeta de prueba con reloj (Pruebas/Windows/alsa/reloj.c: suena a su ritmo y guarda lo que de verdad sono y cada
# apertura, arranque y cierre) y un convertidor de prueba en lazo (lazo.c: recorta desde un nivel y se graba de vuelta), un /proc/asound
# simulado (el A4 con el SMSL PO100 por USB) y un amixer falso. Musica inventada: tonos de 440 Hz (44,1 kHz), 1 kHz (48 kHz) y 2 kHz
# (32 kHz) en MP3 y un video con 3 kHz (48 kHz, AAC).
#   bash prueba.sh PROGRAMA [partes...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   partes (de fabrica todas): guiones elige convertidor flujo cadena mide prueba ajuste salud rendida volumen proteccion xrun atascada hoja sin
#   (y volumen-hoja, el mismo del volumen con el deslizador y el interruptor de la ventana unica)
#   W (/root/rocola-trabajo/fase11/salida-nueva/prueba; se rehace)
# Las partes:
#   guiones     rocola-tarjeta y rocola-sonido (los del sistema, con sh) con el /proc/asound simulado: lo de antes (plughw:N,M) sigue; por
#               nombre (plughw:CARD=id,DEV=n) con el numero de ahora; la guardada que no esta -> la automatica y lo dice; la USB primero
#               siempre (salvo con rocola_os_apagado; antes SOLO con salida_nueva=1); «rocola-sonido usar N» por nombre solo con ella; sin «stat»
#   elige       la eleccion de la tarjeta del motor (rocola-xp --prueba-salida-nueva elige): las mismas reglas
#   convertidor la medida del convertidor por la consola (rocola-xp --mide-convertidor con el lazo; P7 del 28-11-2026): recortando desde -10 dBFS
#               los tres tonos (1 kHz, 100 Hz, 6 kHz) limpios hasta -10 de 1 en 1 dB y propone -11; con menos margen en el grave, lo pone el de
#               100 Hz; un recorte de un solo lado (el negativo); el ruido, las rayas del zumbido de 60/120/180 Hz, la respuesta (-3 dB en el paso
#               bajo), la polaridad al reves y el retraso del aparato (15 y 40 ms); sin recortar, -1; sin senal y con la entrada que recorta, lo dice
#   flujo       la rocola entera con ROCOLA_OS=salida_nueva: tres canciones (44,1, 48 y 32 kHz), un salto a media cancion y un video, y la
#               medida del convertidor desde la rocola: la tarjeta se abre UNA vez (S32_LE a 44 100 Hz) y no se cierra hasta el final; 0,5 s
#               de ceros al abrir; 24 bits; cada tono a su frecuencia (convertido dentro); el video por el mismo flujo; el control de la
#               tarjeta al 100 % una vez; con frecuencia_salida=44100 en la configuracion de XP, la cadena NO convierte (ni con su limitador
#               detras): la de 48 y la de 32 kHz llegan a la salida nueva a su frecuencia y las convierte ella
#   cadena      la cadena nueva (A, cadena_nueva) con la salida nueva: tres canciones (44,1, 48 y 32 kHz) por la A (coma flotante, sin
#               limitador) a la salida nueva, que las convierte (sin el limitador de XP), una sola apertura, la proteccion sin actuar
#   mide        la medida desde la rocola (con una cancion sonando y el volumen del dueno en -6 dB: la medida va tal cual), guardada, el retraso de
#               ida y vuelta y el audio-delay de los videos medido; y la salida verde de la placa medida aparte con la musica sonando por la otra
#   prueba      una prueba de sonido sola por el mismo flujo (SalidaNueva.EmpiezaPrueba, la de la hojita del billar): en lugar de la musica;
#               «la musica manda»: una larga se corta sola en cuanto empieza una cancion pedida, que suena (no callada); y el ruido por bandas
#               de la hoja «Afinar con el celular» de Ctrl+F3 -> Billar (ROCOLA_OS=1, billar_nuevo=1, «Tocar las 8 bandas» por su nombre) por ese camino
#   ajuste      la senal para ajustar el amplificador (P7): ruido rosa en mono a -18 LUFS (ffmpeg ebur128) y rafagas de 80 Hz y 1 kHz con el pico en
#               -1 dBFS, con el volumen del dueno en -6 dB (no cuenta); con el modo billar, el ruido con la curva del billar (sin el grave hondo)
#   salud       la salud (P11) con la cadena nueva A: la sonoridad de salida de cada cancion entera y su dispersion, un corte de la fuente («hambre»),
#               lo que Linux dice del aparato (un stream0 de prueba), la prueba de ganancia constante, el techo y el nivel juntos (P8) y nada sobre
#               el techo; y con el techo de prueba en -40 dBFS, lo que pasa de el se cuenta
#   rendida     una tarjeta que no da 44,1 kHz por hw: la salida nueva se respalda sola por plug: (ya no hay camino de XP); una que no esta:
#               espera (no se rinde) y la cancion espera al aparato como en XP
#   volumen     los botones de volumen (las teclas multimedia 0xAF/0xAE/0xAD): 1 dB por toque, guardado en rocola_os.txt, el nivel de lo que
#               sono baja lo mismo, el silencio, y amixer no se toca
#   proteccion  con 40 dB de mas (ROCOLA_SALIDA_NUEVA_GANANCIA_DB=40, solo pruebas) la proteccion de 0 dBFS actua, se cuenta y se apunta
#   xrun        un corte de la tarjeta (XRUN, paquete S1 del 1-12-2026), fingido por el motor con ROCOLA_SN_FINGE_XRUN=N justo antes de mezclar el periodo N de
#               un tono de 440 Hz: la bitacora trae el renglon («CORTE DE LA TARJETA número 1», con los ms sin escribir), y ese periodo entra con 441
#               cuadros de media curva de coseno (empieza en cero y sigue 0,5·(1-cos) contra un seno ajustado a lo de antes y a lo de despues); lo
#               demas del tono no cambia; sin la variable no hay renglon (rampa.py)
#   atascada    (2-12-2026) la tarjeta de prueba se queda parada a media cancion SIN decirlo (RELOJ_ATASCA_MS: para ALSA sigue corriendo, dice que hay
#               sitio y no da ninguno): el motor la da por perdida a los 3 s («la tarjeta dice que hay sitio y no da ninguno»), la vuelve a abrir y
#               la musica vuelve; antes se quedaba muda para siempre con un nucleo entero dando vueltas
#   tiemporeal  (5-12-2026, la 48.1) el hilo del motor, Y SOLO EL, en tiempo real (SCHED_FIFO 10; los demas hilos del programa en SCHED_OTHER:
#               ninguno lo hereda, SCHED_RESET_ON_FORK), la bitacora y rocola-vivo.txt lo dicen; con ROCOLA_SN_TIEMPO_REAL=0, como antes (nice -16);
#               y EL SEGURO: con ROCOLA_SN_FINGE_GIRO (el hilo gira sin dormir 1,5 s, dos veces) frena 2 s la primera vez y la segunda deja el tiempo
#               real (el hilo vuelve a SCHED_OTHER), la musica vuelve despues y el XRUN de cada giro se apunta con su atraso. (Pide permiso de
#               tiempo real: root; si no, lo dice y no cuenta.) La medida con la maquina cargada va aparte: carga.sh
#   bitabit     (solo si se nombra, con BASE=carpeta del programa de antes) con salida_nueva=0, lo sonado igual que con el de antes
#   hoja        Ctrl+F3 -> Bocinas con ROCOLA_OS=1 (la ventana unica; antes Ctrl+F4 -> Sonido): la salida nueva siempre encendida (sin «Encender» ni
#               «¿Se oye bien?»: una prueba vieja se borra sin preguntar) y las hojas «Medir el convertidor…» y «Ajustar el amplificador…»
#   sin         sin ROCOLA_OS, o con una lista que no la nombra, y con salida_nueva=0: la salida nueva igual (la de XP se borro el 28-11-2026)
export ROCOLA_VENTANA_UNICA=1   # (sobra desde que Ctrl+F3 abre siempre la ventana unica; inofensivo)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SIS=$(cd "$XP/../../board/rocola/rootfs_overlay/usr/bin" && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-guiones elige convertidor flujo cadena mide prueba ajuste salud rendida volumen volumen-hoja proteccion xrun atascada tiemporeal hoja sin}"
W=${W:-/root/rocola-trabajo/fase11/salida-nueva/prueba}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
py() { python3 -c "import sys; sys.exit(0 if ($1) else 1)"; }
export ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7
export ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9

# ---------- el /proc/asound del A4 con el PO100 por USB (tarjeta 2) ----------
A=$W/asound; mkdir -p "$A/card0/pcm3p" "$A/card1/pcm0p" "$A/card1/pcm1p" "$A/card1/pcm0c" "$A/card2/pcm0p"
cat > "$A/cards" <<'E'
 0 [HDMI           ]: HDA-Intel - HDA ATI HDMI
                      HDA ATI HDMI at 0xfeb64000 irq 39
 1 [Generic        ]: HDA-Intel - HD-Audio Generic
                      HD-Audio Generic at 0xfeb60000 irq 40
 2 [PO100          ]: USB-Audio - SMSL USB AUDIO
                      SMSL SMSL USB AUDIO at usb-0000:00:12.0-1, high speed
E
echo HDMI > "$A/card0/id"; echo Generic > "$A/card1/id"; echo PO100 > "$A/card2/id"; echo 262a:1048 > "$A/card2/usbid"
printf 'card: 0\ndevice: 3\nid: HDMI 0\nname: HDMI 0\n' > "$A/card0/pcm3p/info"; : > "$A/card0/eld#0.0"
printf 'card: 1\ndevice: 0\nid: ALC892 Analog\nname: ALC892 Analog\n' > "$A/card1/pcm0p/info"
printf 'card: 1\ndevice: 1\nid: ALC892 Digital\nname: ALC892 Digital\n' > "$A/card1/pcm1p/info"
printf 'Codec: Realtek ALC892\n' > "$A/card1/codec#0"
printf 'card: 2\ndevice: 0\nid: USB Audio\nname: USB Audio\n' > "$A/card2/pcm0p/info"
# (lo que dice el nucleo del PO100: snd-usb-audio, como en un SMSL de verdad)
printf 'SMSL SMSL USB AUDIO at usb-0000:00:12.0-1, high speed : USB Audio\n\nPlayback:\n  Status: Running\n    Interface = 1\n    Altset = 1\n    Packet Size = 104\n    Momentary freq = 44100 Hz (0x5.8333)\n    Feedback Format = 16.16\n  Interface 1\n    Altset 1\n    Format: S32_LE\n    Channels: 2\n    Endpoint: 0x01 (1 OUT) (ASYNC)\n    Rates: 44100, 48000, 88200, 96000, 176400, 192000, 352800, 384000\n    Data packet interval: 125 us\n    Bits: 24\n    Channel map: FL FR\n' > "$A/card2/stream0"
# (sin el PO100: la tarjeta 2 no esta)
A2=$W/asound-sin-usb; cp -r "$A" "$A2"; rm -rf "$A2/card2"; sed -i '/PO100/,+1d' "$A2/cards"
# (el PO100 con otro numero: el 1, y la placa en el 2)
A3=$W/asound-renumerado; mkdir -p "$A3"; cp -r "$A/card0" "$A3/card0"; cp -r "$A/card2" "$A3/card1"; cp -r "$A/card1" "$A3/card2"
sed -e 's/^ 1 \[Generic/ 2 [Generic/' -e 's/^ 2 \[PO100/ 1 [PO100/' "$A/cards" > "$A3/cards"
# el amixer falso (apunta cada llamada; la tarjeta 2 tiene «PCM»)
mkdir -p "$W/bin"
cat > "$W/bin/amixer" <<'E'
#!/bin/sh
echo "$@" >> "${AMIXER_LOG:-/dev/null}"
case "$*" in *scontents*) printf "Simple mixer control 'PCM',0\n  Capabilities: pvolume pswitch\n  Playback channels: Front Left - Front Right\nSimple mixer control 'Mic',0\n  Capabilities: cvolume\n";; esac
exit 0
E
chmod +x "$W/bin/amixer"
# y el aplay -l falso (para rocola-sonido)
cat > "$W/bin/aplay" <<'E'
#!/bin/sh
printf 'card 0: HDMI [HDA ATI HDMI], device 3: HDMI 0 [HDMI 0]\ncard 1: Generic [HD-Audio Generic], device 0: ALC892 Analog [ALC892 Analog]\ncard 1: Generic [HD-Audio Generic], device 1: ALC892 Digital [ALC892 Digital]\ncard 2: PO100 [SMSL USB AUDIO], device 0: USB Audio [USB Audio]\n'
E
chmod +x "$W/bin/aplay"

# ---------------------------------------------------------------- guiones
if [[ " $partes " == *" guiones "* ]]; then
  # con BusyBox si esta (sus applets delante en el PATH, como en el sistema; aqui el de Ubuntu, no el de Buildroot); si no, el sh de la maquina
  if command -v busybox > /dev/null; then
    # (2-12-2026: con mv, que rocola-sonido usa desde el 30-11: el BusyBox de Ubuntu lo encontraba solo, el del sistema necesita su enlace como en /bin)
    mkdir -p "$W/bb"; for a in sh sed grep ls cat head tail sort cut date tr awk pidof killall sleep echo printf rm sync test tee mv; do ln -sf "$(command -v busybox)" "$W/bb/$a"; done
    SH="$W/bb/sh"; RUTA="$W/bin:$W/bb"
  else SH=sh; RUTA="$W/bin:$PATH"; fi
  echo "== guiones (rocola-tarjeta y rocola-sonido con $( [ "$SH" = sh ] && readlink -f /bin/sh || busybox | head -1 | cut -d' ' -f1-2))"
  si "los guiones no usan stat (el BusyBox del sistema no lo trae)" bash -c "! grep -nE '(^|[^a-z_])stat ' '$SIS/rocola-tarjeta' '$SIS/rocola-sonido' '$SIS/rocola-mide-dac'"
  D=$W/sis; mkdir -p "$D/xp"
  t() { env ROCOLA_ASOUND="${AS:-$A}" ROCOLA_DATOS="$D" PATH="$RUTA" "$SH" "$SIS/rocola-tarjeta" "$@" 2>"$W/tarjeta.err"; }
  rm -f "$D/rocola_tarjeta.txt" "$D/xp/rocola_os.txt"
  # (28-11-2026, «La cadena vieja borrada»: la salida nueva es la unica: la USB primero SIEMPRE, salvo con Rocola OS apagado, rocola_os_apagado)
  si "sin nada: la USB primero, ya sin salida_nueva= ($(t))" test "$(t)" = plughw:2,0
  si "y con -c, su numero ($(t -c))" test "$(t -c)" = 2
  printf 'salida_nueva=1\n' > "$D/xp/rocola_os.txt"
  si "con salida_nueva=1: la USB primero ($(t), -c $(t -c))" bash -c "[ '$(t)' = plughw:2,0 ] && [ '$(t -c)' = 2 ]"
  AS=$A2; si "con salida_nueva=1 y sin la USB: la placa ($(t))" test "$(t)" = plughw:1,0; unset AS
  printf 'salida_nueva=0\n' > "$D/xp/rocola_os.txt"
  si "con salida_nueva=0 (ya no se mira): la USB igual ($(t))" test "$(t)" = plughw:2,0
  : > "$D/xp/rocola_os_apagado"
  si "con Rocola OS apagado de emergencia: la placa, como antes ($(t))" test "$(t)" = plughw:1,0
  rm -f "$D/xp/rocola_os_apagado"
  echo plughw:0,3 > "$D/rocola_tarjeta.txt"
  si "lo de antes, a mano por numero (plughw:0,3): manda ($(t))" test "$(t)" = plughw:0,3
  echo plughw:CARD=PO100,DEV=0 > "$D/rocola_tarjeta.txt"
  si "por nombre (plughw:CARD=PO100,DEV=0): la tarjeta 2 ($(t), -c $(t -c))" bash -c "[ '$(t)' = plughw:2,0 ] && [ '$(t -c)' = 2 ]"
  AS=$A3; si "por nombre con el PO100 renumerado al 1: la 1 ($(t))" test "$(t)" = plughw:1,0; unset AS
  AS=$A2; r=$(t); si "por nombre sin el PO100 conectado: la automatica ($r) y lo dice ($(cat $W/tarjeta.err))" bash -c "[ '$r' = plughw:1,0 ] && grep -q 'PO100' '$W/tarjeta.err'"; unset AS
  echo hw:CARD=Generic,DEV=1 > "$D/rocola_tarjeta.txt"
  si "por nombre con hw: (hw:CARD=Generic,DEV=1): la 1,1 ($(t))" test "$(t)" = plughw:1,1
  # rocola-sonido usar N (sin que haya rocola abierta: no cierra nada)
  s() { env ROCOLA_ASOUND="$A" ROCOLA_DATOS="$D" ROCOLA_XP_DATOS="$D/xp" ROCOLA_RUN="$W/run-sis" PATH="$RUTA" "$SH" "$SIS/rocola-sonido" "$@" > "$W/sonido.out" 2>&1; }
  mkdir -p "$W/run-sis"
  : > "$D/xp/rocola_os_apagado"; s usar 4; rm -f "$D/xp/rocola_os_apagado"
  si "rocola-sonido usar 4 con Rocola OS apagado: por numero, como antes ($(cat $D/rocola_tarjeta.txt))" test "$(cat $D/rocola_tarjeta.txt)" = plughw:2,0
  printf 'salida_nueva=1\n' > "$D/xp/rocola_os.txt"; s usar 4
  si "rocola-sonido usar 4 con la salida nueva: por nombre ($(cat $D/rocola_tarjeta.txt))" test "$(cat $D/rocola_tarjeta.txt)" = plughw:CARD=PO100,DEV=0
  si "y rocola-tarjeta lo entiende ($(t))" test "$(t)" = plughw:2,0
  s auto
  si "rocola-sonido auto: borra lo guardado" test ! -e "$D/rocola_tarjeta.txt"
  # rocola-mide-dac sale con lo que diga rocola-xp (no con lo de tee): un rocola-xp falso que sale con 3
  printf '#!/bin/sh\necho "medida falsa: $*"\nexit 3\n' > "$W/bin/xp-falso"; chmod +x "$W/bin/xp-falso"
  env ROCOLA_ASOUND="$A" ROCOLA_DATOS="$D" ROCOLA_XP_DATOS="$D/xp" ROCOLA_RUN="$W/run-sis" ROCOLA_XP_BIN="$W/bin/xp-falso" PATH="$RUTA" "$SH" "$SIS/rocola-mide-dac" --verde > "$W/mide-dac.out" 2>&1; rmd=$?
  si "rocola-mide-dac sale con lo de rocola-xp (3), le pasa --verde y lo apunta en rocola_sonido.txt" bash -c "[ $rmd = 3 ] && grep -q 'medida falsa: --mide-convertidor --verde' '$W/mide-dac.out' && grep -q 'medida falsa' '$D/rocola_sonido.txt'"
fi

# ---------------------------------------------------------------- elige
if [[ " $partes " == *" elige "* ]]; then
  echo "== elige (la tarjeta del motor de la salida nueva)"
  e() { env ROCOLA_ASOUND="${AS:-$A}" ROCOLA_TARJETA_TXT="$W/elige-tarjeta.txt" ROCOLA_PANTALLA=fuera:64x64 "${RX[@]}" --prueba-salida-nueva elige 2>/dev/null | grep '^ELIGE'; }
  rm -f "$W/elige-tarjeta.txt"
  r=$(e); echo "   $r"; si "automatica: la USB, por nombre (hw:CARD=PO100,DEV=0)" bash -c "echo '$r' | grep -q 'pcm=hw:CARD=PO100,DEV=0 tarjeta=2 usb=1 | automática: la USB | aviso=$'"
  AS=$A2; r=$(e); echo "   $r"; si "sin la USB: la placa (hw:CARD=Generic,DEV=0)" bash -c "echo '$r' | grep -q 'pcm=hw:CARD=Generic,DEV=0 tarjeta=1'"; unset AS
  echo plughw:CARD=Generic,DEV=0 > "$W/elige-tarjeta.txt"
  r=$(e); echo "   $r"; si "guardada por nombre: la placa aunque este la USB" bash -c "echo '$r' | grep -q 'pcm=hw:CARD=Generic,DEV=0 .*la guardada (Generic)'"
  echo plughw:CARD=PO100,DEV=0 > "$W/elige-tarjeta.txt"
  AS=$A3; r=$(e); echo "   $r"; si "guardada por nombre con el PO100 renumerado: hw:CARD=PO100 (tarjeta 1)" bash -c "echo '$r' | grep -q 'pcm=hw:CARD=PO100,DEV=0 tarjeta=1'"; unset AS
  AS=$A2; r=$(e); echo "   $r"; si "guardada por nombre sin conectar: la mejor que hay y el aviso" bash -c "echo '$r' | grep -q 'pcm=hw:CARD=Generic,DEV=0 .*aviso=La tarjeta guardada «PO100» no está conectada'"; unset AS
  echo plughw:1,0 > "$W/elige-tarjeta.txt"
  r=$(e); echo "   $r"; si "la de antes por numero (plughw:1,0): esa, por su nombre" bash -c "echo '$r' | grep -q 'pcm=hw:CARD=Generic,DEV=0 .*la guardada (plughw:1,0)'"
  r=$(env ROCOLA_ASOUND="$A" ROCOLA_PANTALLA=fuera:64x64 "${RX[@]}" --prueba-salida-nueva verde 2>/dev/null | grep '^VERDE'); echo "   $r"
  si "la salida verde de la placa para medirla (la de la tarjeta de la entrada de linea, no la HDMI ni la USB)" bash -c "echo '$r' | grep -q 'salida=hw:CARD=Generic,DEV=0 entrada=hw:CARD=Generic,DEV=0'"
fi

# ---------------------------------------------------------------- convertidor
AC="$W/alsa"; mkdir -p "$AC"
gcc -shared -fPIC -DPIC -O2 -o "$AC/libasound_module_pcm_lazo.so" "$G/lazo.c" -lasound -lm || exit 1
gcc -shared -fPIC -DPIC -O2 -o "$AC/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
if [[ " $partes " == *" convertidor "* ]]; then
  echo "== convertidor (rocola-xp --mide-convertidor con el convertidor de prueba en lazo: unos 50 s cada una, de dos en dos)"
  printf 'pcm_type.lazo { lib "%s" }\npcm.lazo_sal { type lazo modo salida }\npcm.lazo_ent { type lazo modo entrada }\n' "$AC/libasound_module_pcm_lazo.so" > "$AC/lazo.conf"
  m() { local n=$1; shift; mkdir -p "$W/mide-datos-$n"; env ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$AC/lazo.conf ROCOLA_PANTALLA=fuera:64x64 ROCOLA_DATOS="$W/mide-datos-$n" "$@" timeout 120 "${RX[@]}" --mide-convertidor --salida lazo_sal --entrada lazo_ent > "$W/mide-$n.txt" 2>&1; echo $? > "$W/mide-$n.salio"; }
  m diez LAZO_RECORTA_DB=-10 & m limpio LAZO_RECORTA_DB=0.5 & wait
  m grave LAZO_RECORTA_DB=-9.5 LAZO_GRAVE_DB=6 & m unlado LAZO_RECORTA_DB=0.5 LAZO_RECORTA_NEG_DB=-6.5 & wait
  m zumbido LAZO_RECORTA_DB=0.5 LAZO_ZUMBIDO_DB=-80 LAZO_PASO_BAJO_HZ=12000 LAZO_INVIERTE=1 LAZO_RETRASO_MS=40 & m muda LAZO_GANANCIA_DB=-95 & wait
  m entrada LAZO_RECORTA_DB=0.5 LAZO_GANANCIA_DB=3
  for n in diez limpio grave unlado zumbido muda entrada; do
    echo "   -- $n (salio $(cat $W/mide-$n.salio))"
    grep -vE '^(1 kHz|100 Hz|6 kHz) [-+]?[0-9]' "$W/mide-$n.txt" | sed -n '/^Salida:/,$p' | sed 's/^/   /' | cut -c1-250
  done
  f=$W/mide-diez.txt
  si "recorta desde -10 dBFS: 1 kHz de 0 a -9 RECORTA y de -10 a -20 limpio, de 1 en 1 dB" bash -c "grep -q '^1 kHz 0,0 dBFS: .*RECORTA' '$f' && grep -q '^1 kHz -9,0 dBFS: .*RECORTA' '$f' && grep -q '^1 kHz -10,0 dBFS: .*limpio' '$f' && grep -q '^1 kHz -14,0 dBFS: .*limpio' '$f' && grep -q '^1 kHz -20,0 dBFS: .*limpio' '$f'"
  si "y los tres tonos limpios hasta -10 (techo -11 cada uno); propone techo_dbtp=-11 (sale con 0)" bash -c "grep -q '^1 kHz: limpio hasta -10 dBFS -> techo -11' '$f' && grep -q '^100 Hz: limpio hasta -10 dBFS -> techo -11' '$f' && grep -q '^6 kHz: limpio hasta -10 dBFS -> techo -11' '$f' && grep -q '^Propuesta: techo_dbtp=-11 ' '$f' && [ \$(cat $W/mide-diez.salio) = 0 ]"
  si "la distorsion a 0 dBFS pasa del 5 % (como la del PROZOR medido por GoldenSound)" bash -c "grep '^1 kHz 0,0 dBFS' '$f' | grep -qE 'THD\+N ([5-9][0-9]?|[1-9][0-9]),[0-9] %'"
  r=$(sed -n 's/^Retraso: ida y vuelta \([0-9,]*\) ms = la tarjeta \([0-9,]*\) ms + el aparato \([0-9,]*\) ms.*/\1 \2 \3/p' "$f" | tr ',' '.')
  si "el retraso: el aparato 15 ms (el del lazo) y la tarjeta por debajo de su bufer de 300 ms -la 55- ($r)" bash -c "set -- $r; python3 -c 'import sys; i,t,a=map(float,sys.argv[1:]); sys.exit(0 if 12<=a<=19 and 100<=t<=305 and abs(i-t-a)<0.2 else 1)' \$1 \$2 \$3"
  r=$(sed -n 's/^Silencio: ruido \([-0-9,]*\) dBFS.*/\1/p' "$f" | tr ',' '.')
  si "el ruido del silencio, el del lazo (-96 eficaces = -93 dBFS de seno: $r)" python3 -c "import sys; sys.exit(0 if abs(float('${r:-0}') + 93.0) < 1.0 else 1)"
  si "la polaridad, la misma; la respuesta plana (sin -3 dB de 20 Hz a 20 kHz)" bash -c "grep -q '^Polaridad: la misma' '$f' && grep -q -- '-3 dB: abajo de 20 Hz y arriba de 20 kHz' '$f'"
  f=$W/mide-limpio.txt
  si "sin recortar: los 48 tonos limpios y propone -1" bash -c "[ \$(grep -c ' — limpio' '$f') = 48 ] && grep -q '^Propuesta: techo_dbtp=-1 ' '$f'"
  f=$W/mide-grave.txt
  si "con menos margen en el grave: 1 kHz y 6 kHz hasta -10, 100 Hz hasta -13: propone -14 y lo pone el de 100 Hz" bash -c "grep -q '^1 kHz: limpio hasta -10 dBFS' '$f' && grep -q '^6 kHz: limpio hasta -10 dBFS' '$f' && grep -q '^100 Hz: limpio hasta -13 dBFS -> techo -14' '$f' && grep -q '^Propuesta: techo_dbtp=-14 (lo pone el de 100 Hz' '$f'"
  f=$W/mide-unlado.txt
  si "un recorte de un solo lado (el negativo desde -6,5): lo dice y propone -8" bash -c "grep -q '^Recorte de un solo lado: el negativo desde -[45],0 dBFS (1 kHz)' '$f' && grep -q '(de un solo lado)' '$f' && grep -q '^Propuesta: techo_dbtp=-8 ' '$f'"
  f=$W/mide-zumbido.txt
  z=$(sed -n 's/.*zumbido 60 Hz \([-0-9,]*\) · 120 Hz \([-0-9,]*\) · 180 Hz \([-0-9,]*\) dBFS.*/\1 \2 \3/p' "$f" | tr ',' '.')
  si "el zumbido: las rayas de 60, 120 y 180 Hz a -80, -86 y -90 dBFS ($z), y el ruido sin ellas" bash -c "set -- $z; python3 -c 'import sys; v=list(map(float,sys.argv[1:])); sys.exit(0 if abs(v[0]+80)<0.5 and abs(v[1]+86)<0.5 and abs(v[2]+90)<0.5 else 1)' \$1 \$2 \$3 && grep -q '^Silencio: ruido -9[234],' '$f'"
  r=$(sed -n 's/.*-3 dB: abajo de 20 Hz y en \([0-9,]*\) kHz.*/\1/p' "$f" | tr ',' '.')
  si "la respuesta: -3 dB en el paso bajo de 12 kHz del lazo (${r} kHz)" python3 -c "import sys; sys.exit(0 if 11.2 <= float('${r:-0}') <= 12.8 else 1)"
  si "la polaridad INVERTIDA y el aparato con 40 ms" bash -c "grep -q '^Polaridad: INVERTIDA' '$f' && grep -qE 'el aparato (3[89]|4[012]),[0-9] ms' '$f' && grep -q '^Propuesta: techo_dbtp=-1 ' '$f'"
  si "sin senal: lo dice (y sale con 3)" bash -c "grep -q 'No llega senal' '$W/mide-muda.txt' && [ \$(cat $W/mide-muda.salio) = 3 ]"
  f=$W/mide-entrada.txt
  si "con la entrada que recorta: lo dice, hasta donde se pudo medir, y el techo de lo de abajo" bash -c "grep -q 'la ENTRADA recorta' '$f' && grep -q 'La entrada de la placa recorta.*se pudo medir hasta -4,0 dBFS' '$f' && grep -q '^Propuesta: techo_dbtp=-5 ' '$f'"
fi

# ---------------------------------------------------------------- la musica de las escenas
M=$W/musica; mkdir -p "$M/Prueba Salida/Disco 44" "$M/Prueba Salida/Disco 48" "$M/Prueba Salida/Disco 32" "$M/Zeta Videos/Clips"
tono() { ffmpeg -hide_banner -loglevel error -y -f lavfi -i "sine=frequency=$1:sample_rate=$2:duration=$3" -af "volume=-12dB" -ac 2 -c:a libmp3lame -b:a 192k "$4" || exit 1; }
tono 440 44100 9 "$M/Prueba Salida/Disco 44/01 tono 440.mp3"
tono 1000 48000 9 "$M/Prueba Salida/Disco 48/01 tono 1000.mp3"
tono 2000 32000 9 "$M/Prueba Salida/Disco 32/01 tono 2000.mp3"
ffmpeg -hide_banner -loglevel error -y -f lavfi -i "sine=frequency=3000:sample_rate=48000:duration=8" -f lavfi -i "color=c=blue:s=160x120:r=25:d=8" -shortest \
  -af "volume=-20dB" -ac 2 -c:v libx264 -pix_fmt yuv420p -c:a aac -b:a 192k "$M/Zeta Videos/Clips/video 3000.mp4" || exit 1
datos() {   # la carpeta de datos de una escena: la musica y los botones de XP; rocola_os.txt con lo que se pida
  local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp "$DATOS0/rocola_teclas.txt" "$d/"; cp -r "$M" "$d/musica"
  { printf 'spotify=0\n'; printf '%b' "${2:-}"; } > "$d/rocola_os.txt"; echo "$d"
}
# escena NOMBRE DATOS SEGUNDOS "ORDENES" [VAR=valor...]: la rocola con la tarjeta con reloj (formato y aperturas en registro.txt, lo sonado en
# sonado.raw); ORDENES: «segundo:orden;segundo:orden» al doble (rocola-xp-salida-nueva-prueba); las monedas a los 4 s
escena() {
  local n="$1" d="$2" seg="$3" ords="$4"; shift 4
  local o="$W/$n"; mkdir -p "$o/run"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\npcm_type.lazo { lib "%s" }\npcm.lazo_sal { type lazo modo salida }\npcm.lazo_ent { type lazo modo entrada }\n' \
    "$AC/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" "$AC/libasound_module_pcm_lazo.so" > "$o/alsa.conf"
  : > "$o/amixer.txt"
  ( cd "$d" && exec env PATH="$W/bin:$PATH" AMIXER_LOG="$o/amixer.txt" ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ROCOLA_ASOUND="$A" \
      ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="4:67,4.3:67,4.6:67,4.9:67,5.2:67,5.5:67" \
      ROCOLA_CAPTURA_SALE=0 ROCOLA_TARJETA_TXT="$o/rocola_tarjeta.txt" "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$! t0=$(date +%s.%N) ya=0
  for x in $(echo "$ords" | tr ';' '\n' | sed 's/ /@/g'); do
    local s=${x%%:*} c=${x#*:}; c=${c//@/ }
    python3 -c "import time,sys; t0=float(sys.argv[1]); time.sleep(max(0, t0 + float(sys.argv[2]) - time.time()))" "$t0" "$s"
    if [ "${c#espera-medida }" != "$c" ]; then
      local pat=${c#espera-medida }; local cnt=${pat##* }; pat=${pat% *}
      # (30-11-2026, revision de sistema-48) grep -c ya imprime 0 (y sale con 1): sin «|| echo 0», que lo imprimia dos veces
      local _n=0
      for _i in $(seq 1 450); do
        _n=$(grep -cE "$pat" "$d/rocola_medida_nueva.txt" 2>/dev/null); _n=${_n:-0}
        [ "$_n" -ge "$cnt" ] && break
        sleep 0.2
      done
      [ "$_n" -ge "$cnt" ] || echo "   AVISO: la espera-medida se agoto (90 s) con $_n de $cnt medidas de «$pat»"
      t0=$(date +%s.%N)
      continue
    fi
    echo "$c" >> "$o/run/rocola-xp-salida-nueva-prueba"
  done
  python3 -c "import time,sys; t0=float(sys.argv[1]); time.sleep(max(0, t0 + float(sys.argv[2]) - time.time()))" "$t0" "$seg"
  [ -n "${ESCENA_MIRA:-}" ] && "$ESCENA_MIRA" "$p" > "$o/mira.txt" 2>&1   # (5-12-2026) lo que se quiera mirar del programa vivo, con su pid
  cp "$o/run/rocola-vivo.txt" "$o/vivo.txt" 2>/dev/null
  kill -TERM $p 2>/dev/null
  ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
  wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
  cp "$o/run/rocola-xp-salida-nueva-prueba.log" "$o/ordenes.log" 2>/dev/null
}
bit() { grep -F "[salida_nueva]" "$1/rocola_os_bitacora.txt" 2>/dev/null; }

# ---------------------------------------------------------------- flujo
if [[ " $partes " == *" flujo "* ]]; then
  echo "== flujo (la tarjeta siempre abierta: tres canciones de 44,1, 48 y 32 kHz, un salto, un video y la medida)"
  d=$(datos flujo 'salida_nueva=1\n'); printf 'frecuencia_salida=44100\r\nnoche=0\r\n' > "$d/rocola_config.txt"   # (sin el modo noche: el nivel del video no depende de la hora)
  escena flujo "$d" 48 "8:pon 01 tono 440.mp3;8.3:pon 01 tono 1000.mp3;8.6:pon 01 tono 2000.mp3;8.9:pon video 3000.mp4;22:salta;24:mira;35:mira;46:mira" \
    ROCOLA_OS=salida_nueva,salida_nueva-prueba,noche_video,medida_nueva ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_SALIDA_NUEVA_TARJETA=2
  o=$W/flujo
  bit "$d" | sed 's/^/   bit: /' | cut -c1-230
  sed 's/^/   ordenes: /' "$o/ordenes.log" | cut -c1-300
  sed 's/^/   registro: /' "$o/registro.txt" | head -12
  python3 "$G/analiza.py" "$o/sonado.raw" s32 44100 > "$o/analisis.txt"; sed 's/^/   analisis: /' "$o/analisis.txt"
  si "flujo: sale con 0" test "$(cat $o/salio)" = 0
  si "flujo: la tarjeta se abrio UNA vez (un PREPARA y un ARRANCA en todo) y se cerro solo al salir" \
    bash -c "[ \$(grep -c ' PREPARA ' '$o/registro.txt') = 1 ] && [ \$(grep -c ' ARRANCA ' '$o/registro.txt') = 1 ] && [ \$(grep -c ' CIERRA ' '$o/registro.txt') -le 1 ] && ! grep -q XRUN '$o/registro.txt'"
  si "flujo: S32_LE (24 bits) a 44 100 Hz, dos canales (todas las lineas del registro)" bash -c "! grep -v 'rate=44100 ch=2 fmt=10 ' '$o/registro.txt' | grep -q ."
  si "flujo: la bitacora: abierta (aqui la de prueba, reloj) en S32_LE a 44100 Hz, apertura 1, y ninguna otra" \
    bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'abierta reloj: S32_LE (24 bits) a 44100 Hz.*apertura 1\$' && [ \$(grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -c '\] abierta ') = 1 ]"
  si "flujo: 1 s de ceros de verdad al abrir ($(sed -n 's/^CEROS //p' $o/analisis.txt) s)" py "$(sed -n 's/^CEROS //p' $o/analisis.txt) >= 0.97"
  si "flujo: 24 bits de verdad (los 8 de abajo en 0)" grep -q '^BITS24 si' "$o/analisis.txt"
  for f in 440 1000 2000 3000; do
    si "flujo: el tono de $f Hz sono a su frecuencia (convertido dentro: $(grep "TRAMO f=$f " $o/analisis.txt | head -1))" grep -qE "^TRAMO f=($((f - 3))|$((f - 2))|$((f - 1))|$f|$((f + 1))|$((f + 2))|$((f + 3))) " "$o/analisis.txt"
  done
  si "flujo: el de 1 kHz se corto con el salto (menos de 8 s)" bash -c "awk '/^TRAMO f=(999|1000|1001) /{split(\$3,a,\"=\");split(\$4,b,\"=\"); if (a[2] < 40) d+=b[2]-a[2]} END{exit !(d>2 && d<8)}' '$o/analisis.txt'"
  si "flujo: el control de la tarjeta al 100 % una vez, solo el de reproduccion (amixer: $(grep sset $o/amixer.txt))" bash -c "[ \$(grep -c 'sset PCM,0 100% unmute' '$o/amixer.txt') = 1 ] && [ \$(grep -c sset '$o/amixer.txt') = 1 ]"
  si "flujo: el video por la rocola (la bitacora: su sonido, a 48000 Hz)" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'sonido de un video por la rocola: IeeeFloat 32 bits, 2 canales, 48000 Hz'"
  si "flujo: el video se midio de fondo con ffmpeg (rocola_videos_nivel.txt: $(grep 'video 3000' $d/rocola_videos_nivel.txt | cut -f4,5 | tr '\t' ' ') LUFS y dBTP)" \
    bash -c "awk -F'\t' '/video 3000.mp4/ && \$4+0 < -35 && \$4+0 > -41' '$d/rocola_videos_nivel.txt' | grep -q ."
  # el tono del video: -18 dBFS de lavfi y -20 dB = -38 dBFS de pico (-41 de RMS); medido a -38 LUFS y -18 de objetivo: +20 dB, pero con el tope de +12
  si "flujo: el video con su ganancia fija (a -18 LUFS, con el tope de +12 dB: el tono de 3 kHz a unos -32 dBFS: $(sed -n 's/^TRAMO f=3000 .* db=//p' $o/analisis.txt))" \
    bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'video video 3000.mp4: .*ganancia fija 12.0 dB' && awk '/^TRAMO f=3000 /{split(\$5,a,\"=\"); exit !(a[2] > -33 && a[2] < -31)}' '$o/analisis.txt'"
  si "flujo: «mira» dice fuentes y una sola apertura" bash -c "grep -q 'aperturas 1, caidas 0' '$o/ordenes.log'"
  si "flujo: la de 48 y la de 32 kHz ya llegan a 44,1 (la cadena nueva, la unica desde el 28-11-2026, las convierte al entrar: P6): la salida nueva no convierte canciones" \
    bash -c "grep -F '[cadena_nueva]' '$d/rocola_os_bitacora.txt' | grep -q ': ganancia ' && ! grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'cancion a \(48000\|32000\) Hz'"
  si "flujo: rocola_error.txt sin fallos de Rocola OS" bash -c "! grep -q 'Rocola OS' '$d/rocola_error.txt' 2>/dev/null"
fi

# ---------------------------------------------------------------- cadena (la cadena nueva A por la salida nueva)
if [[ " $partes " == *" cadena "* ]]; then
  echo "== cadena (la A de la cadena nueva por la salida nueva: 44,1, 48 y 32 kHz; la conversion es la de la salida, sin limitador)"
  d=$(datos cadena 'salida_nueva=1\ncadena_nueva=1\n'); printf 'noche=0\r\n' > "$d/rocola_config.txt"
  escena cadena "$d" 40 "8:pon 01 tono 440.mp3;8.3:pon 01 tono 1000.mp3;8.6:pon 01 tono 2000.mp3;20:mira;37:mira" \
    ROCOLA_OS=salida_nueva,salida_nueva-prueba,cadena_nueva,medida_nueva ROCOLA_SALIDA_NUEVA_PCM=reloj
  o=$W/cadena; b="$d/rocola_os_bitacora.txt"
  grep -E '\[(salida_nueva|cadena_nueva)\]' "$b" | sed 's/^/   bit: /' | cut -c1-230
  python3 "$G/analiza.py" "$o/sonado.raw" s32 44100 > "$o/analisis.txt"; sed 's/^/   analisis: /' "$o/analisis.txt"
  si "cadena: sale con 0" test "$(cat $o/salio)" = 0
  si "cadena: las tres sonaron por la A (la bitacora de la cadena nueva: «] A ...: ganancia»)" bash -c "[ \$(grep -F '[cadena_nueva]' '$b' | grep -c '] A .*: ganancia ') -ge 3 ]"
  si "cadena: la de 48 y la de 32 kHz ya llegaron a 44,1 (convertidas al entrar, P6): la salida nueva no convirtio canciones" \
    bash -c "! grep -F '[salida_nueva]' '$b' | grep -q 'cancion a \(48000\|32000\) Hz'"
  for f in 440 1000 2000; do
    si "cadena: el tono de $f Hz sono a su frecuencia ($(grep "TRAMO f=$f " $o/analisis.txt | head -1))" grep -qE "^TRAMO f=($((f - 3))|$((f - 2))|$((f - 1))|$f|$((f + 1))|$((f + 2))|$((f + 3))) " "$o/analisis.txt"
  done
  si "cadena: la tarjeta, abierta una vez en S32_LE a 44 100 Hz; la proteccion no actuo" \
    bash -c "[ \$(grep -c ' PREPARA ' '$o/registro.txt') = 1 ] && ! grep -v 'rate=44100 ch=2 fmt=10 ' '$o/registro.txt' | grep -q . && grep -q 'aperturas 1, caidas 0' '$o/ordenes.log' && ! grep -q 'proteccion [1-9]' '$o/ordenes.log'"
  si "cadena: rocola_error.txt sin fallos de Rocola OS" bash -c "! grep -q 'Rocola OS' '$d/rocola_error.txt' 2>/dev/null"
fi

# ---------------------------------------------------------------- mide (desde la rocola)
if [[ " $partes " == *" mide "* ]]; then
  echo "== mide (la medida desde la rocola: la senal la da el motor por la salida nueva, que aqui es el lazo que recorta desde -10; y la salida verde aparte)"
  d=$(datos mide 'salida_nueva=1\nvolumen_db=-6\n')
  escena mide "$d" 72 "7:pon 01 tono 440.mp3;9:mide;10:mira;67:medida;67.5:mira;68:retraso-video" ROCOLA_OS=salida_nueva,salida_nueva-prueba ROCOLA_SALIDA_NUEVA_PCM=lazo_sal \
    ROCOLA_SALIDA_NUEVA_ENTRADA=lazo_ent LAZO_RECORTA_DB=-10
  o=$W/mide
  sed 's/^/   ordenes: /' "$o/ordenes.log" | cut -c1-300
  sed 's/^/   guardada: /' "$d/rocola_medida_salida.txt" 2>/dev/null | grep -v '^   guardada: | [0-9]' | head -14
  si "mide: sale con 0" test "$(cat $o/salio)" = 0
  si "mide: con una cancion sonando y el volumen del dueno en -6 dB, la medida va tal cual: recorta hasta -9, limpio en -10 y propone -11" \
    bash -c "grep ' medida ' '$o/ordenes.log' | grep -q '1 kHz 0,0 dBFS: .*RECORTA.*1 kHz -9,0 dBFS: .*RECORTA.*1 kHz -10,0 dBFS: .*limpio.*Propuesta: techo_dbtp=-11 '"
  r=$(grep ' medida ' "$o/ordenes.log" | sed -n 's/.*Retraso: ida y vuelta \([0-9,]*\) ms = la tarjeta \([0-9,]*\) ms + el aparato \([0-9,]*\) ms.*/\1 \2 \3/p' | tr ',' '.')
  si "mide: el retraso de ida y vuelta por el motor: la tarjeta (su bufer de 300 ms -la 55-) y el aparato 15 ms ($r)" bash -c "set -- $r; python3 -c 'import sys; i,t,a=map(float,sys.argv[1:]); sys.exit(0 if 12<=a<=19 and 250<=t<=315 else 1)' \$1 \$2 \$3"
  si "mide: la bitacora lo apunta" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'medida del convertidor: .*techo_dbtp=-11'"
  si "mide: guardada en rocola_medida_salida.txt (la salida, el techo y el retraso del aparato)" bash -c "grep -qx 'salida=lazo_sal' '$d/rocola_medida_salida.txt' && grep -qx 'techo=-11' '$d/rocola_medida_salida.txt' && grep -qE '^aparato_ms=1[2-9]' '$d/rocola_medida_salida.txt' && grep -q '^| Propuesta: techo_dbtp=-11' '$d/rocola_medida_salida.txt'"
  v=$(sed -n 's/.* retraso-video \([0-9.]*\) s medido.*/\1/p' "$o/ordenes.log")
  si "mide: el audio-delay de los videos, medido (la tarjeta y el aparato medidos: $v s; el calculado, unos 0,377 con el colchon de 300 ms de la 55)" python3 -c "import sys; sys.exit(0 if 0.34 <= float('${v:-0}') <= 0.41 else 1)"
  si "mide: la tarjeta siguio abierta (una apertura)" bash -c "grep ' mira ' '$o/ordenes.log' | tail -1 | grep -q 'aperturas 1, caidas 0'"
  # la salida verde de la placa: abierta aparte (aqui el lazo, recortando desde -6), con la musica sonando por la salida nueva (la tarjeta con reloj)
  d=$(datos verde 'salida_nueva=1\n')
  escena verde "$d" 70 "7:pon 01 tono 440.mp3;7.3:pon 01 tono 1000.mp3;7.6:pon 01 tono 2000.mp3;9:mide-verde;66:medida-verde;66.5:mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba \
    ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_SALIDA_NUEVA_VERDE=lazo_sal ROCOLA_SALIDA_NUEVA_ENTRADA=lazo_ent LAZO_RECORTA_DB=-6
  o=$W/verde
  python3 "$G/analiza.py" "$o/sonado.raw" s32 44100 > "$o/analisis.txt"; grep TRAMO "$o/analisis.txt" | sed 's/^/   analisis: /'
  grep ' medida-verde ' "$o/ordenes.log" | sed 's/ || /\n   /g' | grep -E 'Retraso|Propuesta|Salida' | sed 's/^/   /' | cut -c1-200
  si "verde: medida aparte (desde la rocola, aparte): recorta desde -6 y propone -7" bash -c "grep ' medida-verde ' '$o/ordenes.log' | grep -q 'desde la rocola, aparte.*1 kHz -6,0 dBFS: .*limpio.*Propuesta: techo_dbtp=-7 '"
  si "verde: guardada aparte (rocola_medida_verde.txt) y la del convertidor no" bash -c "grep -qx 'techo=-7' '$d/rocola_medida_verde.txt' && [ ! -e '$d/rocola_medida_salida.txt' ]"
  si "verde: la musica siguio sonando por la salida nueva mientras (los tres tonos, una apertura)" bash -c "grep -q '^TRAMO f=440 ' '$o/analisis.txt' && grep -qE '^TRAMO f=(999|1000|1001) ' '$o/analisis.txt' && grep -qE '^TRAMO f=(1999|2000|2001) ' '$o/analisis.txt' && [ \$(grep -c ' PREPARA ' '$o/registro.txt') = 1 ]"
fi

# ---------------------------------------------------------------- prueba (una prueba de sonido sola por el mismo flujo)
if [[ " $partes " == *" prueba "* ]]; then
  echo "== prueba (SalidaNueva.EmpiezaPrueba: 3 s de 500 Hz a 48 kHz en lugar de la musica, que sigue callada, y la tarjeta sin cerrarse)"
  d=$(datos prueba 'salida_nueva=1\n')
  escena prueba "$d" 22 "7:pon 01 tono 440.mp3;10:prueba;11.5:prueba-oida;15:prueba-oida;15.5:mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba ROCOLA_SALIDA_NUEVA_PCM=reloj
  o=$W/prueba
  python3 "$G/analiza.py" "$o/sonado.raw" s32 44100 > "$o/analisis.txt"; sed 's/^/   analisis: /' "$o/analisis.txt"
  sed 's/^/   ordenes: /' "$o/ordenes.log" | cut -c1-200
  si "prueba: sale con 0" test "$(cat $o/salio)" = 0
  si "prueba: los 500 Hz (convertidos de 48 kHz) unos 3 s, a -9 dBFS (la mitad del seno)" bash -c "awk '/^TRAMO f=(499|500|501) /{split(\$3,a,\"=\");split(\$4,b,\"=\");split(\$5,c,\"=\"); exit !(b[2]-a[2] > 2.7 && b[2]-a[2] < 3.3 && c[2] > -9.5 && c[2] < -8.5)}' '$o/analisis.txt'"
  si "prueba: la cancion antes y despues, y no mientras (dos tramos de 440 Hz con la prueba en medio)" bash -c "[ \$(grep -c '^TRAMO f=440 ' '$o/analisis.txt') = 2 ]"
  si "prueba: lo oido a la mitad y al acabar (prueba-oida)" bash -c "grep -qE 'prueba-oida (1|0)\.[0-9]+ s sonando' '$o/ordenes.log' && grep -qE 'prueba-oida (2\.9|3\.0)[0-9] s acabo' '$o/ordenes.log'"
  si "prueba: la tarjeta, abierta una vez" bash -c "[ \$(grep -c ' PREPARA ' '$o/registro.txt') = 1 ] && grep -q 'aperturas 1, caidas 0' '$o/ordenes.log'"
  # la musica manda: una prueba de 20 s con la rocola callada; a los 3 s se pide una cancion: la prueba se corta y la cancion se oye
  d=$(datos manda 'salida_nueva=1\n')
  escena manda "$d" 22 "7:prueba-larga;8.5:prueba-oida;10:pon 01 tono 440.mp3;12:prueba-oida;16:mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba ROCOLA_SALIDA_NUEVA_PCM=reloj
  o=$W/manda
  python3 "$G/analiza.py" "$o/sonado.raw" s32 44100 > "$o/analisis.txt"; sed 's/^/   analisis: /' "$o/analisis.txt"
  sed 's/^/   ordenes: /' "$o/ordenes.log" | cut -c1-200
  si "manda: sale con 0" test "$(cat $o/salio)" = 0
  si "manda: la prueba larga se corto sola al empezar la cancion (prueba-oida: acabo con menos de 5 s oidos)" bash -c "grep -qE 'prueba-oida [0-4]\.[0-9]+ s acabo' '$o/ordenes.log'"
  si "manda: la bitacora lo dice («la prueba de sonido se corta: empieza a sonar cancion»)" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'la prueba de sonido se corta: empieza a sonar cancion'"
  si "manda: los 500 Hz menos de 5 s y despues la cancion de 440 Hz se oye (mas de 3 s)" bash -c "awk '/^TRAMO f=(499|500|501) /{split(\$3,a,\"=\");split(\$4,b,\"=\"); p+=b[2]-a[2]} /^TRAMO f=(439|440|441) /{split(\$3,a,\"=\");split(\$4,b,\"=\"); c+=b[2]-a[2]} END{exit !(p>1 && p<5 && c>3)}' '$o/analisis.txt'"
  # el ruido por bandas de la hoja «Afinar con el celular» de Ctrl+F3 -> Billar (RocolaOs.Billar2Bandas.cs): por la salida nueva, solo, con la rocola callada;
  # Esc (salir de la hoja) lo para. La ventana se abre directo en esa hoja (ROCOLA_VENTANA_UNICA_VA=billar/afinar) y el boton se toca por su nombre
  # (antes: la pestana Billar de Ctrl+F4 en (818,54) y el boton en (276,223))
  d=$(datos billar 'salida_nueva=1\nbillar_nuevo=1\n')
  escena billar "$d" 26 "" ROCOLA_OS=1 ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_VENTANA_UNICA_VA=billar/afinar ROCOLA_PULSA="6:17+114,9.5:toca:Unica:Tocar las 8 bandas (de grave a agudo),21.5:27,22.5:27" ROCOLA_CAPTURA="13:$W/billar/bandas.png"
  o=$W/billar; b="$d/rocola_os_bitacora.txt"
  grep -E '\[(salida_nueva|billar_nuevo)\]' "$b" | tail -6 | sed 's/^/   bit: /' | cut -c1-220
  r=$(python3 - "$o/sonado.raw" <<'PY'
import sys, struct, math
b = open(sys.argv[1], 'rb').read(); n = len(b) // 8; t = 4410; bloques = []
for k in range(n // t):
    s = 0.0
    for i in range(k * t, (k + 1) * t, 7):
        v = struct.unpack_from('<i', b, i * 8)[0] / 2147483648.0; s += v * v
    db = 10 * math.log10(max(1e-20, s / len(range(k * t, (k + 1) * t, 7))))
    bloques.append(db)
ruido = sum(1 for x in bloques if -24 < x < -6)
print("%.1f %.1f" % (ruido / 10.0, len(bloques) / 10.0))
PY
)
  echo "   billar: segundos con ruido (unos -13 dB eficaces) / segundos sonados: $r"
  python3 "$G/analiza.py" "$o/sonado.raw" s32 44100 > "$o/analisis.txt"
  si "billar: sale con 0" test "$(cat $o/salio)" = 0
  si "billar: las bandas por la salida nueva, solas («prueba de sonido «billar: las 8 bandas en mono» (sola, ganancia 0.0 dB, con el volumen del dueno)» y «(por la salida nueva)»)" \
    bash -c "grep -F '[salida_nueva]' '$b' | grep -q 'prueba de sonido «billar: las 8 bandas en mono» (sola, ganancia 0.0 dB, con el volumen del dueno)' && grep -q 'suenan las 8 bandas en mono para afinar con el celular (por la salida nueva;' '$b'"
  nb=$(sed -n 's/.*suenan las 8 bandas en mono para afinar con el celular (por la salida nueva; \([-0-9.]*\) dB eficaces.*/\1/p' "$b" | tail -1)
  si "billar: las bandas a unos C - 12 dB eficaces ($nb; C = -1) sin que ningun pico pase de C (pico $(sed -n 's/^PICO //p' $o/analisis.txt) dBFS)" \
    bash -c "python3 -c 'import sys; v=float(sys.argv[1]); sys.exit(0 if -15.5 <= v <= -12.9 else 1)' '${nb:-0}' && awk '/^PICO/ {exit !(\$2 <= -1.0 && \$2 > -4)}' '$o/analisis.txt'"
  si "billar: el ruido sono entre 8 y 13 s (dos bandas, la segunda cortada por Esc): $r" bash -c "set -- $r; python3 -c 'import sys; v=float(sys.argv[1]); sys.exit(0 if 8 <= v <= 13 else 1)' \$1"
  si "billar: la tarjeta, abierta una vez (S32_LE a 44 100 Hz)" bash -c "[ \$(grep -c ' PREPARA ' '$o/registro.txt') = 1 ] && ! grep -v 'rate=44100 ch=2 fmt=10 ' '$o/registro.txt' | grep -q ."
  si "billar: la captura de la hojita con la banda que suena" test -s "$o/bandas.png"
fi

# ---------------------------------------------------------------- ajuste (la senal para ajustar el amplificador)
if [[ " $partes " == *" ajuste "* ]]; then
  echo "== ajuste (ruido rosa en mono a T y rafagas de 80 Hz y 1 kHz con el pico en C, con el volumen digital en 0 dB aunque el del dueno este en -6)"
  for c in normal billar; do
    d=$(datos ajuste-$c 'salida_nueva=1\nvolumen_db=-6\n')
    if [ $c = billar ]; then printf 'noche=0\r\nlocal_auto=1\r\n' > "$d/rocola_config.txt"; else printf 'noche=0\r\n' > "$d/rocola_config.txt"; fi
    escena ajuste-$c "$d" 28 "7:ajuste;9:ajuste-mira;16:ajuste-mira;24:ajuste-mira;24.5:ajuste-para;25.5:ajuste-mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba ROCOLA_SALIDA_NUEVA_PCM=reloj
    o=$W/ajuste-$c
    sed 's/^/   ordenes: /' "$o/ordenes.log" | cut -c1-200
    grep -F '[salida_nueva]' "$d/rocola_os_bitacora.txt" | grep 'ajustar' | sed 's/^/   bit: /' | cut -c1-260
    python3 "$G/analiza.py" "$o/sonado.raw" s32 44100 > "$o/analisis.txt"; grep -E 'PICO|TRAMO f=(7[0-9]|8[0-9]|9[0-9][0-9]|10[0-9][0-9]) ' "$o/analisis.txt" | head -6 | sed 's/^/   analisis: /'
    # el ruido: 3 s desde que empieza (antes de la primera rafaga, a los 3,5 s), con el ebur128 de ffmpeg; mono; lo grave frente a lo medio
    python3 - "$o/sonado.raw" "$o/ruido.wav" > "$o/ruido.txt" <<'PY'
import sys, wave, numpy as np
d = np.frombuffer(open(sys.argv[1], 'rb').read(), dtype='<i4').reshape(-1, 2).astype(np.float64) / 2.0**31
nz = np.flatnonzero(np.abs(d[:, 0]) > 1e-5)
a = nz[0] + int(0.3 * 44100); b = a + 3 * 44100
x = d[a:b]
w = wave.open(sys.argv[2], 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(44100)
w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()); w.close()
f = np.fft.rfft(x[:, 0] * np.hanning(len(x))); p = np.abs(f) ** 2; hz = np.fft.rfftfreq(len(x), 1 / 44100)
def banda(a, b): return p[(hz >= a) & (hz < b)].sum()
print("MONO %d" % int(np.max(np.abs(d[nz[0]:nz[-1], 0] - d[nz[0]:nz[-1], 1])) * 2**31))
print("GRAVE %.1f" % (10 * np.log10(banda(20, 40) / banda(400, 800))))
PY
    i=$(ffmpeg -nostats -hide_banner -i "$o/ruido.wav" -af ebur128 -f null - 2>&1 | awk '/Integrated loudness:/{f=1} f && /I:/{print $2; exit}')
    echo "   ruido: $(tr '\n' ' ' < $o/ruido.txt) I=$i LUFS"
    si "ajuste $c: sale con 0" test "$(cat $o/salio)" = 0
    si "ajuste $c: el ruido a -18 LUFS (ffmpeg: $i) aunque el volumen del dueno este en -6 dB" python3 -c "import sys; sys.exit(0 if abs(float('${i:-0}') + 18.0) <= 0.5 else 1)"
    si "ajuste $c: en mono (los dos lados iguales, salvo el tramado de 24 bits)" bash -c "awk '/^MONO/ {exit !(\$2 <= 600)}' '$o/ruido.txt'"
    si "ajuste $c: las rafagas de 80 Hz y de 1 kHz con el pico en -1 dBFS (eficaz -4: $(grep -E 'TRAMO f=(79|80|81) ' $o/analisis.txt | head -1 | sed 's/.*db=//') y $(grep -E 'TRAMO f=(999|1000|1001) ' $o/analisis.txt | head -1 | sed 's/.*db=//'); pico $(sed -n 's/^PICO //p' $o/analisis.txt))" \
      bash -c "awk '/^TRAMO f=(79|80|81) /{split(\$5,a,\"=\"); if (a[2] > -4.4 && a[2] < -3.6) n++} /^TRAMO f=(999|1000|1001) /{split(\$5,a,\"=\"); if (a[2] > -4.4 && a[2] < -3.6) m++} END{exit !(n >= 1 && m >= 1)}' '$o/analisis.txt' && awk '/^PICO/ {exit !(\$2 <= -0.95 && \$2 >= -1.15)}' '$o/analisis.txt'"
    if [ $c = billar ]; then
      si "ajuste billar: con la curva del billar (lo de 20 a 40 Hz, mas de 20 dB bajo lo de 400 a 800 Hz) y lo dice" bash -c "awk '/^GRAVE/ {exit !(\$2 < -20)}' '$o/ruido.txt' && grep -q 'ruido rosa en mono a -18 LUFS con la curva del billar' '$d/rocola_os_bitacora.txt'"
    else
      si "ajuste normal: ruido rosa (lo de 20 a 40 Hz parejo con lo de 400 a 800 Hz, a 4 dB) y la bitacora lo dice (con el volumen digital en 0 dB)" bash -c "awk '/^GRAVE/ {exit !(\$2 > -4 && \$2 < 4)}' '$o/ruido.txt' && grep -q 'senal para ajustar el amplificador: ruido rosa en mono a -18 LUFS (pico real .*con el pico en -1 dBFS, con el volumen digital en 0 dB' '$d/rocola_os_bitacora.txt'"
    fi
    si "ajuste $c: lo que dice la hoja (el ruido, sonando) y despues de parar" bash -c "grep -q 'ajuste-mira Ruido rosa en mono a -18 LUFS.*\[sonando\]' '$o/ordenes.log' && grep -q 'ajuste-mira Se paró' '$o/ordenes.log'"
  done
fi

# ---------------------------------------------------------------- salud (P11, con la cadena nueva A) y el techo con el nivel (P8)
if [[ " $partes " == *" salud "* ]]; then
  echo "== salud (la sonoridad de salida de cada cancion y su dispersion, un corte de la fuente, stream0, la ganancia constante, el techo con el nivel)"
  # tres canciones de 32 s de ruido rosa a tres niveles y tres frecuencias, cada una en su disco (sin racha de disco)
  d=$(datos salud 'salida_nueva=1\ncadena_nueva=1\n'); printf 'noche=0\r\n' > "$d/rocola_config.txt"
  k=0; for x in "Ruido Uno/Disco A/01 ruido a:44100:0.5" "Ruido Dos/Disco B/01 ruido b:48000:0.22" "Ruido Tres/Disco C/01 ruido c:32000:0.11"; do
    r=${x%%:*}; q=${x#*:}; hz=${q%%:*}; amp=${q#*:}; mkdir -p "$d/musica/$(dirname "$r")"
    ffmpeg -hide_banner -loglevel error -y -f lavfi -i "anoisesrc=color=pink:amplitude=$amp:sample_rate=$hz:duration=32:seed=$((7 + k))" -ac 2 -c:a libmp3lame -b:a 192k "$d/musica/$r.mp3" || exit 1
    k=$((k + 1))
  done
  # esperar a que la medida de fondo termine las tres antes de pedirlas (determinista aunque la maquina este cargada)
  escena salud "$d" 115 "8:espera-medida 01.ruido.[abc]\.mp3 3;0:pon 01 tono 440.mp3;0.3:pon 01 ruido a.mp3;0.6:pon 01 ruido b.mp3;0.9:pon 01 ruido c.mp3;12:constante;22:hambre 400;52:constante-mira;108:salud;109:techo -11;109.5:techo-texto;110.5:techo-texto;111:techo -1;111.5:mira" \
    ROCOLA_OS=salida_nueva,salida_nueva-prueba,cadena_nueva,medida_nueva ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_SALIDA_NUEVA_TARJETA=2
  o=$W/salud; b="$d/rocola_os_bitacora.txt"
  grep -F '[salida_nueva]' "$b" | grep -E 'salida de|CORTE|PASO DEL|Ganancia constante' | sed 's/^/   bit: /' | cut -c1-220
  grep -E ' (salud|techo Techo|techo-texto|constante-mira) ' "$o/ordenes.log" | sed 's/ || /\n         /g; s/^/   ordenes: /' | cut -c1-260
  si "salud: sale con 0" test "$(cat $o/salio)" = 0
  si "salud: las tres de 32 s, medidas antes de sonar, salen a -18,00 LUFS (la bitacora: «salida de ...: medida y cabia»)" \
    bash -c "[ \$(grep -F '[salida_nueva]' '$b' | grep -cE 'salida de «01 ruido [abc].mp3»: -1(7\.9[5-9]|8\.0[0-5]) LUFS \(objetivo -18, .*medida y cabia\)') = 3 ]"
  si "salud: la dispersion de las que cabian, 0,05 LU o menos (meta 0,5) y lo dice la hoja" bash -c "grep ' salud ' '$o/ordenes.log' | grep -qE '3 medidas que cabían: .* dispersión 0,0[0-5] LU — bien'"
  si "salud: un corte de la fuente («hambre 400»: unos 400 ms con ceros) contado y apuntado" bash -c "grep ' salud ' '$o/ordenes.log' | grep -qE 'Cortes de una fuente \(no llegó a tiempo\): 1 \((3[6-9][0-9]|4[0-4][0-9]) ms' && grep -F '[salida_nueva]' '$b' | grep -q 'CORTE DE UNA FUENTE (cancion: no llego a tiempo'"
  si "salud: lo que Linux dice del aparato (el stream0 del PO100: S32_LE de 24 bits, ASYNC, 44100 Hz de verdad)" bash -c "grep ' salud ' '$o/ordenes.log' | grep -q 'Linux dice del aparato: sonando, S32_LE (24 bits), 2 canales, ASYNC (el reloj lo pone el convertidor).*frecuencia de verdad 44100 Hz'"
  si "salud: nada sobre el techo" bash -c "grep ' salud ' '$o/ordenes.log' | grep -q 'Sobre el techo (-1 dBTP, antes del volumen): ninguna muestra'"
  si "salud: la prueba de ganancia constante: vaiven de 0,1 dB o menos (BIEN)" bash -c "grep ' constante-mira ' '$o/ordenes.log' | grep -qE 'vaiven 0,0[0-9][0-9] dB — BIEN'"
  si "techo: -11 pone el nivel con el (-11 - 17 = -28: pocas medidas, lo tipico) y -1 lo devuelve a -18" \
    bash -c "grep ' techo Techo' '$o/ordenes.log' | head -1 | grep -q 'Techo -11 dBTP y con él el nivel -28 LUFS.*nivel_lufs=-28 techo_dbtp=-11' && grep ' techo Techo' '$o/ordenes.log' | tail -1 | grep -q 'nivel_lufs=-18 techo_dbtp=-1' && grep -qx 'nivel_lufs=-18' '$d/rocola_os.txt' && grep -qx 'techo_dbtp=-1' '$d/rocola_os.txt'"
  si "techo: cuantas caben con el techo y el nivel de ahora (todas) y lo que propone" bash -c "grep ' techo-texto ' '$o/ordenes.log' | tail -1 | grep -qE 'Con techo -11 dBTP y nivel -28 LUFS caben el 100 % de tus [3-9] canciones medidas\. Para este techo, el nivel -28 LUFS'"
  # lo que pasa del techo (con el de prueba en -40 dBFS: la musica pasa de el; solo se cuenta)
  d=$(datos sobretecho 'salida_nueva=1\ncadena_nueva=1\n'); printf 'noche=0\r\n' > "$d/rocola_config.txt"
  escena sobretecho "$d" 22 "7:pon 01 tono 440.mp3;20:mira;20.5:salud" ROCOLA_OS=salida_nueva,salida_nueva-prueba,cadena_nueva,medida_nueva ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_SALIDA_NUEVA_TECHO_DB=-40
  o=$W/sobretecho
  python3 "$G/analiza.py" "$o/sonado.raw" s32 44100 > "$o/analisis.txt"
  si "sobre el techo (de prueba, -40): se cuenta y se apunta, y no toca el sonido (el tono sono a su nivel: $(grep 'TRAMO f=440' $o/analisis.txt | head -1 | sed 's/.*db=//') dBFS)" \
    bash -c "grep -qE 'sobre el techo [1-9][0-9]* muestras' '$o/ordenes.log' && grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'PASO DEL TECHO' && grep ' salud ' '$o/ordenes.log' | grep -q 'MAL: la meta es cero' && awk '/^TRAMO f=440 /{split(\$5,a,\"=\"); exit !(a[2] > -21.5 && a[2] < -19)}' '$o/analisis.txt'"
fi

# ---------------------------------------------------------------- rendida (si la tarjeta no abre por hw:, la musica no se queda muda)
if [[ " $partes " == *" rendida "* ]]; then
  echo "== rendida (una tarjeta que solo da 48 kHz: la salida nueva ya no se rinde, se respalda sola por plug:; una que aun no esta: espera)"
  d=$(datos rendida 'salida_nueva=1\n')
  escena rendida "$d" 20 "7:pon 01 tono 440.mp3;12:mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba ROCOLA_SALIDA_NUEVA_PCM=lazo_sal LAZO_SOLO_TASA=48000
  o=$W/rendida
  grep -F '[salida_nueva]' "$d/rocola_os_bitacora.txt" | sed 's/^/   bit: /' | cut -c1-200
  # (28-11-2026, la cadena vieja borrada) el camino de XP (plughw por cancion) ya no existe: la salida nueva abre la misma tarjeta por plug: (ALSA
  # convierte de 44,1 a 48 kHz), con su motor, y lo apunta como RESPALDO; nunca dice «camino de siempre»
  # (OJO: el lazo de esta prueba es un ioplug con el que el remuestreo de ALSA no arma: hw_params da EINVAL por plug: y tambien con «type rate»,
  # comprobado aparte con ctypes; con una tarjeta de verdad, plug:/plughw: convierte. Asi que aqui se ve que lo intenta, apunta por que no
  # abre por hw: y se queda esperando sin rendirse; si el lazo deja abrir por plug:, tiene que decir RESPALDO)
  si "rendida: no abre por hw: a 44,1 kHz; prueba el respaldo por plug: (RESPALDO, o con este lazo, espera) y nunca el camino de siempre" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'RESPALDO: .*plug:lazo_sal\|aun no abre ninguna salida (lazo_sal: .*set_rate 44100' && ! grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'camino de siempre'"
  si "rendida: la cancion no va a la tarjeta de XP (nada en el registro de reloj: suena por el respaldo de la salida nueva)" bash -c "! grep -q 'ARRANCA' '$o/registro.txt' 2>/dev/null"
  si "rendida: «mira» ya no dice rendida" bash -c "! grep -q 'mira rendida' '$o/ordenes.log' 2>/dev/null"
  d=$(datos falta 'salida_nueva=1\n')
  escena falta "$d" 14 "7:pon 01 tono 440.mp3;12:mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba ROCOLA_SALIDA_NUEVA_PCM=no_esta_esta_tarjeta
  o=$W/falta
  si "falta: no se rinde (la tarjeta aun no esta): espera y lo vuelve a intentar" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'aun no abre' && ! grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'NO abrio' && grep -q 'mira sin tarjeta' '$o/ordenes.log'"
  si "falta: la cancion espera al aparato como en XP (no se da por danada ni se devuelve)" bash -c "grep -q 'fallo el dispositivo; se espera y se retoma la misma cancion' '$d/rocola_error.txt' && ! grep -qi 'danada\|incompatib' '$d/rocola_error.txt'"
fi

# ---------------------------------------------------------------- volumen
if [[ " $partes " == *" volumen "* ]]; then
  echo "== volumen (los botones: 1 dB por toque, guardado, y lo que suena baja lo mismo)"
  d=$(datos volumen 'salida_nueva=1\nvolumen_db=-3\n')
  escena volumen "$d" 30 "7:pon 01 tono 440.mp3;27:mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba,medida_nueva ROCOLA_SALIDA_NUEVA_PCM=reloj \
    ROCOLA_PULSA="4:67,4.3:67,9:174,9.3:174,9.6:174,9.9:174,10.2:174,10.5:174,12:175,12.3:175,13.6:173,14.8:173"
  o=$W/volumen
  python3 "$G/analiza.py" "$o/sonado.raw" s32 44100 > "$o/analisis.txt"
  python3 - "$o/sonado.raw" > "$o/niveles.txt" <<'E'
import sys, numpy as np
d = np.frombuffer(open(sys.argv[1],'rb').read(), dtype='<i4').reshape(-1,2)[:,0] / 2.0**31
v = 4410
for i in range(len(d)//v):
    s = d[i*v:(i+1)*v]; r = np.sqrt(np.mean(s*s)); print("%.1f %.2f" % (i*0.1, 20*np.log10(max(r,1e-12))))
E
  sed 's/^/   ordenes: /' "$o/ordenes.log" | cut -c1-200
  sed 's/^/   amixer: /' "$o/amixer.txt"
  si "volumen: sale con 0" test "$(cat $o/salio)" = 0
  si "volumen: -3 dB, seis toques abajo y dos arriba: guardado volumen_db=-7 ($(grep volumen_db $d/rocola_os.txt))" grep -qx 'volumen_db=-7' "$d/rocola_os.txt"
  si "volumen: el silencio puesto y quitado (volumen_mudo=0 al final)" grep -qx 'volumen_mudo=0' "$d/rocola_os.txt"
  si "volumen: amixer no se toco para el volumen (ningun «2%»)" bash -c "! grep -q '%[+-]' '$o/amixer.txt'"
  # el nivel: antes de los toques, despues de bajar 6 y de subir 2, y en silencio (la cancion suena de los 7,5 a los 16,5 s)
  nv() { awk -v a=$1 -v b=$2 '$1>=a && $1<=b {s+=$2; n++} END{if(n) printf "%.2f", s/n; else print "nan"}' "$o/niveles.txt"; }
  # (lo sonado empieza con la tarjeta: el tiempo de niveles.txt va 0,2 s detras del de la rocola mas lo que tardo en abrir; se mide por
  # diferencias entre mesetas)
  echo "   niveles: $(awk 'NR%10==1' $o/niveles.txt | tr '\n' ' ' | cut -c1-600)"
  python3 - "$o/niveles.txt" > "$o/mesetas.txt" <<'E'
import sys
L=[tuple(map(float,l.split())) for l in open(sys.argv[1])]
# las mesetas: tramos de 0,5 s o mas con el nivel a +-0,15 dB y sonando (> -80)
m=[]; a=0
for i in range(1,len(L)+1):
    if i==len(L) or abs(L[i][1]-L[a][1])>0.15:
        if i-a>=5 and L[a][1]>-80: m.append((L[a][0], L[i-1][0], sum(x[1] for x in L[a:i])/(i-a)))
        a=i
for x in m: print("%.1f %.1f %.2f" % x)
E
  sed 's/^/   meseta: /' "$o/mesetas.txt"
  si "volumen: el tono baja 6 dB con seis toques y sube 2 con dos (las mesetas del nivel)" python3 - "$o/mesetas.txt" <<'E'
import sys
m=[tuple(map(float,l.split())) for l in open(sys.argv[1])]
v=[x[2] for x in m]
ok=False
for i in range(len(v)-2):
    if abs((v[i]-v[i+1])-6)<0.3 and abs((v[i+2]-v[i+1])-2)<0.3: ok=True
# y el silencio: despues de subir, un tramo callado y otra vez el mismo nivel
ok = ok and len(v) >= 4 and abs(v[3]-v[2]) < 0.3
print("   ", [round(x,2) for x in v]); sys.exit(0 if ok else 1)
E
fi

# ---------------------------------------------------------------- volumen-hoja
# El mismo comportamiento que «volumen» (el volumen del dueno se guarda en dB, el nivel de lo que suena baja y sube lo mismo, el silencio calla y vuelve,
# amixer no se toca) pero por los mandos de la ventana unica, Ctrl+F3 -> Sonido: el deslizador «Volumen de la rocola» (de -60 a 0 dB, un dB por paso: un toque al
# centro lo pone a -30 y cada flecha derecha, 39, sube 1 dB) y el interruptor «Silencio». Sustituye a «−1 dB / +1 dB / Silencio» de la hoja de Ctrl+F4, que ya
# no existen (los dos botones de atras -teclas multimedia- siguen probandose en «volumen»). Se parte de -3 dB: -3 -> -30 (el toque) -> -3 (27 flechas) -> silencio -> sin silencio.
if [[ " $partes " == *" volumen-hoja "* ]]; then
  echo "== volumen-hoja (el deslizador y el interruptor de la ventana unica: -3 dB, un toque al centro (-30), 27 pasos arriba (-3), silencio y sin silencio)"
  d=$(datos volumenh 'salida_nueva=1\nvolumen_db=-3\n')
  fl=""; for k in $(seq 0 26); do fl="$fl,$(python3 -c "print('%.2f' % (10.5 + $k * 0.06))"):39"; done
  escena volumenh "$d" 27 "7:pon 01 tono 440.mp3;26:mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_VENTANA_UNICA_VA=sonido \
    ROCOLA_PULSA="4:67,4.3:67,6:17+114,9.3:toca:Unica:Volumen de la rocola$fl,13.2:toca:Unica:Silencio,14.6:toca:Unica:Silencio"
  o=$W/volumenh
  python3 - "$o/sonado.raw" > "$o/niveles.txt" <<'E2'
import sys, numpy as np
d = np.frombuffer(open(sys.argv[1],'rb').read(), dtype='<i4').reshape(-1,2)[:,0] / 2.0**31
v = 4410
for i in range(len(d)//v):
    s = d[i*v:(i+1)*v]; r = np.sqrt(np.mean(s*s)); print("%.1f %.2f" % (i*0.1, 20*np.log10(max(r,1e-12))))
E2
  python3 - "$o/niveles.txt" > "$o/mesetas.txt" <<'E2'
import sys
L=[tuple(map(float,l.split())) for l in open(sys.argv[1])]
m=[]; a=0
for i in range(1,len(L)+1):
    if i==len(L) or abs(L[i][1]-L[a][1])>0.15:
        if i-a>=5 and L[a][1]>-80: m.append((L[a][0], L[i-1][0], sum(x[1] for x in L[a:i])/(i-a)))
        a=i
for x in m: print("%.1f %.1f %.2f" % x)
E2
  sed 's/^/   ordenes: /' "$o/ordenes.log" | cut -c1-200; sed 's/^/   meseta: /' "$o/mesetas.txt"; grep -F 'no hay una pieza' "$o/salida.txt" | sed 's/^/   AVISO: /'; grep -E 'volumen|mudo' "$d/rocola_os.txt" | sed 's/^/   rocola_os.txt: /'
  si "volumen-hoja: sale con 0 y ningun mando quedo sin pieza (ROCOLA_PULSA toca)" bash -c "[ \$(cat $o/salio) = 0 ] && ! grep -qF 'no hay una pieza' '$o/salida.txt'"
  si "volumen-hoja: el volumen guardado al final es volumen_db=-3 (27 pasos de 1 dB desde el centro, -30) y el silencio quedo quitado (volumen_mudo=0)" bash -c "grep -qx 'volumen_db=-3' '$d/rocola_os.txt' && grep -qx 'volumen_mudo=0' '$d/rocola_os.txt'"
  si "volumen-hoja: amixer no se toco para el volumen (ningun «2%»)" bash -c "! grep -q '%[+-]' '$o/amixer.txt'"
  si "volumen-hoja: el tono baja 27 dB con el toque al centro y vuelve (las mesetas del nivel), y con el silencio calla y al quitarlo vuelve al mismo nivel" python3 - "$o/mesetas.txt" <<'E2'
import sys
m=[tuple(map(float,l.split())) for l in open(sys.argv[1])]
v=[x[2] for x in m]
ok=False
for i in range(len(v)-2):
    if abs((v[i]-v[i+1])-27)<0.6 and abs(v[i+2]-v[i])<0.6: ok=True; k=i
# el silencio: despues de volver a subir, un tramo callado (sin meseta) y otra vez el mismo nivel
ok = ok and len(v) >= k+4 and abs(v[k+3]-v[k+2]) < 0.6 and any(m[j+1][0]-m[j][1] > 1.5 for j in range(len(m)-1))
print("   ", [round(x,2) for x in v]); sys.exit(0 if ok else 1)
E2
fi

# ---------------------------------------------------------------- proteccion
if [[ " $partes " == *" proteccion "* ]]; then
  echo "== proteccion (60 dB de mas -el tono de prueba sin medir suena a unos -43 dBFS con la cadena nueva, sin el nivelado de XP-: la proteccion de 0 dBFS actua y se cuenta)"
  d=$(datos proteccion 'salida_nueva=1\n')
  escena proteccion "$d" 22 "7:pon 01 tono 440.mp3;20:mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_SALIDA_NUEVA_GANANCIA_DB=60
  o=$W/proteccion
  python3 "$G/analiza.py" "$o/sonado.raw" s32 44100 > "$o/analisis.txt"
  bit "$d" | grep -i protec | head -3 | sed 's/^/   bit: /' | cut -c1-200
  si "proteccion: actuo y se apunto (bitacora)" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'ACTUO LA PROTECCION'"
  si "proteccion: «mira» la cuenta (veces y muestras > 0)" bash -c "grep -qE 'proteccion [1-9][0-9]* veces / [1-9][0-9]* muestras' '$o/ordenes.log'"
  si "proteccion: nada paso de 0 dBFS (pico $(sed -n 's/^PICO //p' $o/analisis.txt) dBFS)" py "$(sed -n 's/^PICO //p' $o/analisis.txt) <= 0.0"
fi

# ---------------------------------------------------------------- xrun (paquete S1, 1-12-2026)
if [[ " $partes " == *" xrun "* ]]; then
  echo "== xrun (el motor finge un corte de la tarjeta antes del periodo N de un tono de 440 Hz: queda apuntado y el periodo entra con 10 ms de media curva de coseno)"
  # (el tono a +20 dB para una amplitud que se mida bien; sin la variable primero, para saber cuando empieza el tono en lo sonado)
  d=$(datos xrun0 'salida_nueva=1\n')
  escena xrun0 "$d" 22 "7:pon 01 tono 440.mp3;20:mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_SALIDA_NUEVA_GANANCIA_DB=20
  o0=$W/xrun0
  python3 "$G/analiza.py" "$o0/sonado.raw" s32 44100 > "$o0/analisis.txt"
  ceros=$(sed -n 's/^CEROS //p' "$o0/analisis.txt"); N=$(python3 -c "import math,sys; print(math.ceil((float(sys.argv[1]) + 3.0) * 44100 / 882))" "$ceros")
  si "xrun: sin la variable, ni renglon de corte (el tono empieza a los $ceros s de lo sonado)" bash -c "! grep -q 'CORTE' '$d/rocola_os_bitacora.txt' || ! grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'CORTE DE LA TARJETA'"
  d=$(datos xrun 'salida_nueva=1\n')
  escena xrun "$d" 22 "7:pon 01 tono 440.mp3;20:mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_SALIDA_NUEVA_GANANCIA_DB=20 ROCOLA_SN_FINGE_XRUN=$N
  o=$W/xrun
  bit "$d" | grep -i 'corte' | sed 's/^/   bit: /' | cut -c1-220
  python3 "$G/rampa.py" "$o/sonado.raw" "$N" 882 44100 440 > "$o/rampa.txt"; sed 's/^/   rampa: /' "$o/rampa.txt"
  si "xrun: sale con 0" test "$(cat $o/salio)" = 0
  si "xrun: la bitacora apunta el corte numero 1 con los ms que llevaba sin escribir y el fundido de 10 ms" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -qE 'CORTE DE LA TARJETA número 1 \\(XRUN: .*el motor llevaba [0-9]+ ms sin escribir[,)].*fundido de 10 ms'"
  si "xrun: uno solo (no se apunta dos veces)" bash -c "[ \$(grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -c 'CORTE DE LA TARJETA') = 1 ]"
  a1=$(sed -n 's/^AMP_ANTES //p' "$o/rampa.txt"); a2=$(sed -n 's/^AMP_DESPUES //p' "$o/rampa.txt")
  si "xrun: el tono suena igual de fuerte antes y despues ($a1 y $a2)" py "abs($a1 - $a2) < 0.01 * $a1 and $a1 > 0.02"
  si "xrun: el periodo entra en cero ($(sed -n 's/^PRIMERO //p' $o/rampa.txt) de la amplitud)" py "$(sed -n 's/^PRIMERO //p' $o/rampa.txt) < 0.001"
  si "xrun: los 441 cuadros siguen 0,5·(1-cos) (error $(sed -n 's/^ERR_RAMPA //p' $o/rampa.txt) de la amplitud) y NO son el seno tal cual (error $(sed -n 's/^ERR_SIN //p' $o/rampa.txt))" \
    py "$(sed -n 's/^ERR_RAMPA //p' $o/rampa.txt) < 0.01 and $(sed -n 's/^ERR_SIN //p' $o/rampa.txt) > 0.2"
  si "xrun: fuera de la rampa lo sonado es el seno de antes (error $(sed -n 's/^ERR_FUERA //p' $o/rampa.txt))" py "$(sed -n 's/^ERR_FUERA //p' $o/rampa.txt) < 0.005"
fi

# ---------------------------------------------------------------- atascada (2-12-2026)
if [[ " $partes " == *" atascada "* ]]; then
  echo "== atascada (a los 9 s de sonar la tarjeta de prueba se queda parada sin decirlo: el motor la da por perdida a los 3 s, la reabre y la musica vuelve)"
  d=$(datos atascada 'salida_nueva=1\n')
  escena atascada "$d" 30 "7:pon 01 tono 440.mp3;28:mira" ROCOLA_OS=salida_nueva,salida_nueva-prueba ROCOLA_SALIDA_NUEVA_PCM=reloj RELOJ_ATASCA_MS=9000
  o=$W/atascada
  bit "$d" | grep -iE 'sitio|perdio|abierta' | sed 's/^/   bit: /' | cut -c1-230
  grep -E 'ATASCA|ARRANCA|XRUN' "$o/registro.txt" | sed 's/^/   reg: /' | cut -c1-110
  si "atascada: sale con 0" test "$(cat $o/salio)" = 0
  si "atascada: la tarjeta de prueba se atasco una vez" bash -c "[ \$(grep -c ' ATASCA ' '$o/registro.txt') = 1 ]"
  si "atascada: la bitacora lo dice (la tarjeta dice que hay sitio y no da ninguno, 3 s) y la da por perdida" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'se perdio la tarjeta .*la tarjeta dice que hay sitio y no da ninguno (3 s)'"
  si "atascada: una sola vez (no se pierde otra vez despues)" bash -c "[ \$(grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -c 'se perdio la tarjeta') = 1 ]"
  si "atascada: se volvio a abrir (apertura 2)" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'apertura 2'"
  si "atascada: y la tarjeta volvio a arrancar despues de atascarse" bash -c "awk '/ ATASCA /{a=1} a && / ARRANCA /{ok=1} END{exit !ok}' '$o/registro.txt'"
  # lo que sono DESPUES de atascarse (el registro dice cuantos cuadros iban: «total=»): cuantos segundos de tono (tramos de 100 ms con sonido)
  tot=$(sed -n 's/.* ATASCA .* total=\([0-9]*\) .*/\1/p' "$o/registro.txt" | head -1)
  desp=$(python3 -c "
import sys, array, math
tot = int(sys.argv[2] or 0); a = array.array('i')
with open(sys.argv[1], 'rb') as f:
    f.seek(tot * 8); b = f.read(); a.frombytes(b[:len(b) // 8 * 8])
n = 0; paso = 4410 * 2
for i in range(0, len(a) - paso + 1, paso):
    t = a[i:i + paso:2]; r = math.sqrt(sum((x / 2147483648.0) ** 2 for x in t) / len(t))
    if r > 0.001: n += 1   # (el tono va a -12 dB y la cadena lo deja en unos 0,005 de la escala)
print('%.1f' % (n / 10.0))" "$o/sonado.raw" "${tot:-0}")
  si "atascada: la musica vuelve despues de la reapertura y la cancion sigue ($desp s de tono tras atascarse; de sus 9 s quedaban unos 7,5)" py "${desp:-0} >= 6.0"
  si "atascada: rocola-xp no se queda con un nucleo entero (el hilo ya no gira en vacio: lo dice la bitacora en menos de 5 s desde que se atasco)" bash -c "
    ta=\$(sed -n 's/^\([0-9.]*\) ATASCA .*/\1/p' '$o/registro.txt' | head -1); tp=\$(grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep 'se perdio la tarjeta' | head -1 | cut -c1-19)
    [ -n \"\$ta\" ] && [ -n \"\$tp\" ] && python3 -c \"import sys,time,datetime; ta=float(sys.argv[1]); tp=datetime.datetime.strptime(sys.argv[2], '%Y-%m-%d %H:%M:%S').timestamp(); sys.exit(0 if 2.0 <= tp - ta <= 5.5 else 1)\" \"\$ta\" \"\$tp\""
fi

# ---------------------------------------------------------------- tiemporeal (5-12-2026, la 48.1)
if [[ " $partes " == *" tiemporeal "* ]]; then
  echo "== tiemporeal (el hilo del motor en tiempo real, solo el; y el seguro que lo frena si gira sin dormir)"
  if chrt -f 10 true 2>/dev/null; then
    # cada hilo del programa vivo: nombre, politica y prioridad (chrt -p)
    hilos() { for t in /proc/$1/task/*; do printf '%s|%s\n' "$(cat $t/comm)" "$(chrt -p ${t##*/} 2>/dev/null | tr '\n' ' ')"; done; }
    d=$(datos tiemporeal 'salida_nueva=1\n')
    ESCENA_MIRA=hilos escena tiemporeal "$d" 16 "7:pon 01 tono 440.mp3" ROCOLA_OS=salida_nueva,salida_nueva-prueba,vida ROCOLA_SALIDA_NUEVA_PCM=reloj
    o=$W/tiemporeal
    grep -E '^sonido-motor' "$o/mira.txt" | sed 's/^/   hilo: /' | cut -c1-200
    bit "$d" | grep -i 'tiempo real' | sed 's/^/   bit: /' | cut -c1-230
    si "tiemporeal: sale con 0" test "$(cat $o/salio)" = 0
    si "tiemporeal: el hilo del motor en SCHED_FIFO con prioridad 10" bash -c "grep -E '^sonido-motor' '$o/mira.txt' | grep -q 'SCHED_FIFO.*priority: 10'"
    si "tiemporeal: con SCHED_RESET_ON_FORK (lo que nazca de el no hereda el tiempo real)" bash -c "grep -E '^sonido-motor' '$o/mira.txt' | grep -q 'RESET_ON_FORK'"
    si "tiemporeal: NINGUN otro hilo del programa en tiempo real ($(grep -c . $o/mira.txt) hilos)" bash -c "[ \$(grep -c . '$o/mira.txt') -gt 10 ] && ! grep -vE '^sonido-motor' '$o/mira.txt' | grep -qE 'SCHED_(FIFO|RR)'"
    si "tiemporeal: la bitacora lo dice (SCHED_FIFO 10)" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'el hilo del sonido en tiempo real (SCHED_FIFO 10)'"
    si "tiemporeal: rocola-vivo.txt lo dice (tiempo_real=fifo10) con el mayor atraso del motor ($(grep -o 'hueco_max_ms=[0-9]*' $o/vivo.txt))" bash -c "grep -q 'tiempo_real=fifo10 hueco_max_ms=[0-9]' '$o/vivo.txt'"
    si "tiemporeal: el tono suena entero sin XRUN" bash -c "! grep -q ' XRUN ' '$o/registro.txt'"
    d=$(datos tiemporeal-sin 'salida_nueva=1\n')
    ESCENA_MIRA=hilos escena tiemporeal-sin "$d" 12 "7:pon 01 tono 440.mp3" ROCOLA_OS=salida_nueva,salida_nueva-prueba,vida ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_SN_TIEMPO_REAL=0
    o=$W/tiemporeal-sin
    si "tiemporeal: con ROCOLA_SN_TIEMPO_REAL=0, como hasta la 48: SCHED_OTHER y nice -16 ($(grep -E '^sonido-motor' $o/mira.txt | cut -d'|' -f2 | cut -c1-60))" bash -c "
      grep -E '^sonido-motor' '$o/mira.txt' | grep -q 'SCHED_OTHER' && grep -q 'tiempo_real=apagado' '$o/vivo.txt' && grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'SIN tiempo real (solo pruebas)'"
    d=$(datos giro 'salida_nueva=1\n')
    ESCENA_MIRA=hilos escena giro "$d" 26 "7:pon 01 tono 440.mp3" ROCOLA_OS=salida_nueva,salida_nueva-prueba,vida ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_SN_FINGE_GIRO=10,13
    o=$W/giro
    bit "$d" | grep -iE 'seguro|tiempo real|CORTE' | sed 's/^/   bit: /' | cut -c1-250
    grep -E 'XRUN|ARRANCA' "$o/registro.txt" | sed 's/^/   reg: /' | cut -c1-110
    si "giro: sale con 0" test "$(cat $o/salio)" = 0
    si "giro: el primer giro, el seguro lo frena 2 s y lo dice" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'el seguro frena el hilo del sonido 2 s: gastaba el'"
    si "giro: el segundo (a los 3 s), DEJA EL TIEMPO REAL y lo dice" bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'EL HILO DEL SONIDO DEJA EL TIEMPO REAL para esta sesion: giro sin dormir dos veces en 10 s'"
    si "giro: el hilo ya en SCHED_OTHER al final ($(grep -E '^sonido-motor' $o/mira.txt | cut -d'|' -f2 | cut -c1-60)) y rocola-vivo.txt dice tiempo_real=dejado" bash -c "grep -E '^sonido-motor' '$o/mira.txt' | grep -q 'SCHED_OTHER' && grep -q 'tiempo_real=dejado' '$o/vivo.txt'"
    si "giro: cada giro dejo a la tarjeta sin sonido (XRUN) y se apunto con su atraso ($(bit $d | grep -c 'CORTE DE LA TARJETA') cortes)" bash -c "[ \$(grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -c 'CORTE DE LA TARJETA número') -ge 2 ] && grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep 'CORTE DE LA TARJETA número 1' | grep -qE 'el motor llevaba (1[4-9][0-9][0-9]|[2-9][0-9][0-9][0-9]) ms sin escribir'"
    si "giro: y la musica vuelve despues (la tarjeta arranca otra vez tras el ultimo XRUN)" bash -c "awk '/ XRUN /{x=NR} / ARRANCA /{a=NR} END{exit !(x && a > x)}' '$o/registro.txt'"
  else echo "   (sin permiso de tiempo real en esta maquina: no se prueba)"; fi
fi

# ---------------------------------------------------------------- sin
if [[ " $partes " == *" sin "* ]]; then
  echo "== sin (sin ROCOLA_OS, o con una lista que no la nombra: la salida nueva igual; la de XP se borro el 28-11-2026)"
  for c in xp:"" apagada:"ROCOLA_OS=salida_nueva-prueba"; do
    n=sin-${c%%:*}; os=${c#*:}
    d=$(datos $n 'salida_nueva=0\n')
    if [ -n "$os" ]; then escena $n "$d" 30 "8:pon 01 tono 440.mp3;8.3:pon 01 tono 1000.mp3" $os ROCOLA_SALIDA_NUEVA_PCM=reloj
    else escena $n "$d" 30 "" ROCOLA_PULSA="4:67,4.3:67" ROCOLA_SALIDA_NUEVA_PCM=reloj; fi
    o=$W/$n
    sed 's/^/   registro: /' "$o/registro.txt" | head -8
    si "$n: sale con 0" test "$(cat $o/salio)" = 0
    si "$n: la salida nueva abrio la tarjeta (su bitacora) a 44,1 kHz en S32_LE, una vez (salida_nueva=0 se ignora)" \
      bash -c "grep -F '[salida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'abierta reloj' && [ \$(grep -c ' PREPARA ' '$o/registro.txt') = 1 ] && ! grep -v 'rate=44100 ch=2 fmt=10 ' '$o/registro.txt' | grep -q ."
    if [ -n "$os" ]; then
      python3 "$G/analiza.py" "$o/sonado.raw" s32 44100 > "$o/analisis.txt"; sed 's/^/   analisis: /' "$o/analisis.txt"
      si "$n: los dos tonos (440 y 1000 Hz)" bash -c "grep -q '^TRAMO f=440 ' '$o/analisis.txt' && grep -qE '^TRAMO f=(999|1000|1001) ' '$o/analisis.txt'"
    fi
  done
fi

# ---------------------------------------------------------------- hoja (Ctrl+F3 -> Bocinas)
# (la ventana unica se abre en Bocinas con ROCOLA_VENTANA_UNICA_VA=bocinas y se tocan los botones por su NOMBRE: «Medir el convertidor…» y «Ajustar el amplificador…»
# abren sus hojas interiores «medir» y «ampli»; antes: la pestana Sonido de Ctrl+F4 en (606,54), «Encender/Apagar» en (639,616), «Mas y medir el convertidor...» en
# (857,616) y, en su hoja, los dos botones en (208,648) y (520,648))
if [[ " $partes " == *" hoja "* ]]; then
  echo "== hoja (Ctrl+F3 -> Bocinas: la salida nueva siempre encendida y las hojas de medir el convertidor y ajustar el amplificador)"
  d=$(datos hoja)
  difs() { python3 -c "import sys;from PIL import Image,ImageChops;a=Image.open(sys.argv[1]).convert('RGB');b=Image.open(sys.argv[2]).convert('RGB');x,y,w,h=map(int,sys.argv[3:7]);d=ImageChops.difference(a.crop((x,y,x+w,y+h)),b.crop((x,y,x+w,y+h)));print(sum(1 for q in d.getdata() if max(q)>40))" "$@" 2>/dev/null || echo 0; }
  # (28-11-2026) la salida nueva es la unica y va siempre: ya no hay «Encender (prueba de 15 s)» ni «¿Se oye bien?». 1: una prueba vieja de encenderla
  # que quedara en rocola_salida_prueba.txt se borra sin preguntar. (El boton «Encender/Apagar» ya no existe en la ventana unica: se quito el clic en el que
  # comprobaba que no hacia nada.)
  printf '# prueba\nantes=salida_nueva:0\nnueva=salida_nueva:1\narranques=0\n' > "$d/rocola_salida_prueba.txt"
  escena hoja-1 "$d" 16 "" ROCOLA_OS=1 ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_VENTANA_UNICA_VA=bocinas ROCOLA_PULSA="4:67,6:17+114" ROCOLA_CAPTURA="9.5:$W/hoja-1/apagada.png"
  o=$W/hoja-1
  si "hoja 1: la captura de la hoja (la salida nueva siempre encendida)" test -s "$o/apagada.png"
  si "hoja 1: la prueba vieja de encenderla se borro sin preguntar, nada se reabrio y nada se apago (salida_nueva=0 no se escribio)" \
    bash -c "[ ! -e '$d/rocola_salida_prueba.txt' ] && [ ! -e '$o/run/rocola-xp-reinicio' ] && [ \$(cat $o/salio) = 0 ] && ! grep -q 'salida_nueva=0' '$d/rocola_os.txt' 2>/dev/null"
  # 2: la hoja y las dos hojas interiores
  escena hoja-2 "$d" 30 "" ROCOLA_OS=1 ROCOLA_SALIDA_NUEVA_PCM=reloj ROCOLA_VENTANA_UNICA_VA=bocinas \
    ROCOLA_PULSA="8:17+114,13:toca:Unica:Medir el convertidor…,19:27,20:toca:Unica:Ajustar el amplificador…,25:27,26:27,27:27" \
    ROCOLA_CAPTURA="11.5:$W/hoja-2/encendida.png,16.5:$W/hoja-2/medir.png,22.5:$W/hoja-2/ajustar.png"
  o=$W/hoja-2; b="$d/rocola_os_bitacora.txt"
  grep -F 'no hay una pieza' "$o/salida.txt" | sed 's/^/   AVISO: /'
  si "hoja 2: abrio la salida nueva sin preguntar nada" bash -c "grep -F '[salida_nueva]' '$b' | grep -q 'abierta reloj' && [ ! -e '$d/rocola_salida_prueba.txt' ]"
  n3=$(difs $o/encendida.png $o/medir.png 40 40 900 600); n4=$(difs $o/encendida.png $o/ajustar.png 40 40 900 600)
  si "hoja 2: «Medir el convertidor…» y «Ajustar el amplificador…» abren sus hojas ($n3 y $n4 puntos distintos de la de Bocinas; sin «no hay una pieza»)" bash -c "[ $n3 -gt 20000 ] && [ $n4 -gt 20000 ] && ! grep -qF 'no hay una pieza' '$o/salida.txt'"
  si "hoja 2: rocola_error.txt sin fallos de Rocola OS" bash -c "! grep -q 'Rocola OS' '$d/rocola_error.txt' 2>/dev/null"
  mkdir -p "$W/capturas"; cp "$W/hoja-1/apagada.png" "$W/hoja-2/encendida.png" "$W/hoja-2/medir.png" "$W/hoja-2/ajustar.png" "$W/capturas/" 2>/dev/null
fi

# ---------------------------------------------------------------- bitabit (con BASE: el programa de antes de la salida nueva)
if [[ " $partes " == *" bitabit "* ]]; then
  echo "== bitabit (con salida_nueva=0, lo que suena es lo de antes: el programa de ahora contra BASE=${BASE:-?}, la misma escena)"
  if [ -z "${BASE:-}" ] || [ ! -f "$BASE/rocola-xp.dll" ]; then echo "FALTA BASE (una carpeta con el rocola-xp.dll de antes de la salida nueva)"; mal=$((mal + 1))
  else
    # (XP mide la biblioteca de fondo: si una cancion se mide antes o despues de prepararla cambia su nivel. Para que las dos corridas sean la
    # misma, primero se deja que el programa de antes la mida entera en unos datos y las dos corren con esa misma foto, en la misma carpeta)
    d=$(datos bit 'salida_nueva=0\n'); RX0=("${RX[@]}"); RX=(dotnet "$BASE/rocola-xp.dll")
    escena bit-calienta "$d" 25 "" ROCOLA_OS=calidad-prueba ROCOLA_PULSA=""
    RX=("${RX0[@]}"); mkdir -p "$W/bit-foto"; cp "$d"/rocola_*.txt "$W/bit-foto/"
    si "bitabit: la foto de la biblioteca ya medida (3 canciones en rocola_sonoridad.txt)" bash -c "[ \$(grep -c 'tono' '$W/bit-foto/rocola_sonoridad.txt') = 3 ]"
    for quien in base ahora; do
      rm -f "$d"/rocola_*.txt*; cp "$W/bit-foto"/rocola_*.txt "$d/"
      o=$W/bit-$quien; mkdir -p "$o/run/rocola-xp/spotify"
      ( sleep 8; echo "pon 01 tono 440.mp3" >> "$o/run/rocola-xp/spotify/prueba-xp"; echo "pon 01 tono 1000.mp3" >> "$o/run/rocola-xp/spotify/prueba-xp"; echo "pon 01 tono 2000.mp3" >> "$o/run/rocola-xp/spotify/prueba-xp" ) &
      if [ $quien = base ]; then RX0=("${RX[@]}"); RX=(dotnet "$BASE/rocola-xp.dll"); fi
      escena bit-$quien "$d" 40 "" ROCOLA_OS=calidad-prueba
      if [ $quien = base ]; then RX=("${RX0[@]}"); fi
      wait
    done
    python3 - "$W/bit-base/sonado.raw" "$W/bit-ahora/sonado.raw" > "$W/bitabit.txt" <<'E'
import sys, numpy as np
a = np.frombuffer(open(sys.argv[1],'rb').read(), dtype='<i2').astype(np.int32).reshape(-1, 2)
b = np.frombuffer(open(sys.argv[2],'rb').read(), dtype='<i2').astype(np.int32).reshape(-1, 2)
# (las dos empiezan cuando abre la tarjeta: se alinean por el primer sonido y el cuadro que mejor casa, +-40)
na = np.flatnonzero(np.abs(a[:, 0]) > 2)[0]; nb = np.flatnonzero(np.abs(b[:, 0]) > 2)[0]
mejor = min((np.abs(a[na:na + 44100, 0] - b[nb + o:nb + o + 44100, 0]).max(), o) for o in range(-40, 41) if nb + o >= 0)
x = a[na:]; y = b[nb + mejor[1]:]; n = min(len(x), len(y))
d = np.abs(x[:n] - y[:n])
print("CUADROS %d (base %d, ahora %d; corrido %d)" % (n, len(a) - na, len(b) - nb, mejor[1]))
print("MAXIMA %d" % d.max())
print("MAS_DE_2 %d" % int((d > 2).sum()))
print("MEDIA %.4f" % float((x[:n] - y[:n]).mean()))
E
    sed 's/^/   /' "$W/bitabit.txt"
    si "bitabit: lo que sono es lo mismo que con el programa de antes (a 2 escalones de 16 bits: los dos tramados TPDF de XP, con su semilla de la hora)" \
      bash -c "grep -q '^MAS_DE_2 0$' '$W/bitabit.txt' && awk '/^CUADROS/ {exit !(\$2 > 1000000)}' '$W/bitabit.txt'"
    si "bitabit: y la tarjeta igual: 16 bits por plughw, las mismas aperturas (registro)" bash -c "[ \"\$(awk '{print \$2, \$7, \$8, \$9}' '$W/bit-base/registro.txt')\" = \"\$(awk '{print \$2, \$7, \$8, \$9}' '$W/bit-ahora/registro.txt')\" ]"
  fi
fi

echo
if [ $mal = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; exit 1; fi
