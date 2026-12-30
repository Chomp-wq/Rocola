#!/bin/bash
# LA PRUEBA DE LA CADENA DE SONIDO NUEVA (la A y el marco comun; CADENA_NUEVA.md, CADENA_NUEVA_A.md; RocolaOs/RocolaOs.CadenaNueva*.cs y
# RocolaOs.Medida*.cs). Senales INVENTADAS (senales.py: «musica» sintetica, ruido rosa, senos) codificadas aqui con ffmpeg (LAME); nada se oyo:
# son cuentas. La mayoria con la orden de prueba del programa (--prueba-cadena-nueva: RocolaOs.CadenaNuevaPrueba.cs); las escenas, con la
# rocola de verdad fuera de pantalla y la tarjeta de prueba con reloj (Pruebas/Windows/alsa/reloj.c), y la de Spotify con el Soloist falso de
# spotify-xp. Lo que sono se mide con el ebur128 de ffmpeg (otra implementacion de BS.1770) y analiza.py.
#   bash prueba.sh PROGRAMA [partes...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   partes (de fabrica todas): decodifica sinhuecos medidor mide ganancia constante disco arreglos costo eqdueno eqvivo convierte dsee noche escena
#   billar hoy sinros spotify relevo respaldo opciones (las del 28-11-2026, los arreglos de CADENA_NUEVA_A.md: eqdueno eqvivo convierte dsee noche
#   relevo respaldo opciones) y las mejoras del 28-11-2026 (P3, P6, P9, P10; CADENA_NUEVA_A.md «Las mejoras»): a441 nochepareja copias (cuentas) y
#   a441e noche2 espera copiase (escenas con la rocola de verdad); estimada (cuentas) y estimadae (escena) de la estimacion que aprende (4-12-2026, encargo N);
#   repaso (U2, 2-12-2026; 29-12-2026 «medir solo con la rocola libre», de fabrica encendido; escena con la rocola de verdad)
#   W (/root/rocola-trabajo/fase11/cadena-nueva/prueba; se rehace), DATOS0 (/root/rocola-trabajo/port/ventanas/datos0, se copia),
#   FALSO (el Soloist falso compilado de spotify-xp, /root/rocola-trabajo/fase11/spotify-xp/falso; se compila si falta)
# Cada comprobacion: BIEN o MAL en una linea; al final «TODO BIEN (N comprobaciones)» o cuantas MAL (y sale con 1).
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
export ROCOLA_VENTANA_UNICA=1   # (sobra desde que Ctrl+F3 abre siempre la ventana unica; inofensivo)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SP="$G/../spotify-xp"
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-decodifica sinhuecos medidor mide ganancia constante disco arreglos invertido crcmalo costo eqdueno eqvivo convierte dsee noche escena billar sinros spotify relevo respaldo opciones a441 nochepareja copias a441e noche2 espera copiase estimada estimadae repaso}"
W=${W:-/root/rocola-trabajo/fase11/cadena-nueva/prueba}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
FALSO=${FALSO:-/root/rocola-trabajo/fase11/spotify-xp/falso}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
py() { python3 -c "import sys; sys.exit(0 if ($1) else 1)"; }
num() { sed -n "s/.* $2=\([^ ]*\).*/\1/p" "$1" | head -1; }   # num ARCHIVO CLAVE (la primera linea que la tenga)
lin() { grep "^$2 $3 " "$1" | head -1; }                          # lin ARCHIVO PARTE NOMBRE
de() { echo "$1" | sed -n "s/.* $2=\([^ ]*\).*/\1/p"; }            # de LINEA CLAVE
cn() { "${RX[@]}" --prueba-cadena-nueva "$@" 2>&1 | grep -v '^Pantalla: '; }
# el ebur128 de ffmpeg de un WAV (o de un trozo de sonado.raw): «I TP»
# (28-11-2026) lo que sono por la salida nueva (la unica) llega en S32_LE (fmt=10 en el registro de la tarjeta con reloj): entonces s16le -> s32le
ebur() { local a=("${@:2}"); if grep -q 'fmt=10 ' "$(dirname "$1")/registro.txt" 2>/dev/null; then a=("${a[@]/s16le/s32le}"); fi
  ffmpeg -nostats -hide_banner "${a[@]}" -i "$1" -af ebur128=peak=true -f null - 2>&1 | awk '/Integrated loudness:/{f=1} f && /I:/{i=$2} /True peak:/{g=1} g && /Peak:/{p=$2} END{print i, p}'; }
export ROCOLA_PANTALLA=fuera:64x64

# ---------- las senales y los MP3 ----------
M=$W/mp3; mkdir -p "$M"
python3 "$G/senales.py" "$M" > /dev/null || exit 1
enc() { ffmpeg -hide_banner -loglevel error -y "$@" || exit 1; }
enc -i "$M/fuerte.wav" -c:a libmp3lame -b:a 192k "$M/fuerte.mp3"
enc -i "$M/fuerte.wav" -c:a libmp3lame -q:a 2 "$M/fuerte_vbr.mp3"
enc -i "$M/medio.wav" -c:a libmp3lame -b:a 192k "$M/medio.mp3"
enc -i "$M/medio.wav" -ar 22050 "$M/medio22.wav"; enc -i "$M/medio22.wav" -c:a libmp3lame -b:a 64k "$M/mpeg2.mp3"
enc -i "$M/medio.wav" -ar 11025 "$M/medio11.wav"; enc -i "$M/medio11.wav" -c:a libmp3lame -b:a 32k "$M/mpeg25.mp3"
# (2-12-2026) MPEG-2 MONO a 48 kbps: el cuadro de su etiqueta mide menos de 190 bytes (la cuenta del CRC de ffmpeg se rellena con ceros): parte crcmalo
enc -i "$M/medio22.wav" -ac 1 -c:a libmp3lame -b:a 48k "$M/mono22.mp3"
python3 -I "$G/marcas.py" "$M/fuerte.mp3" "$M/itunes.mp3" "$M/vbri.mp3" > "$W/marcas.txt" || exit 1
python3 -I "$G/marcas.py" "$M/mpeg2.mp3" "$M/itunes2.mp3" "$M/vbri2.mp3" >> "$W/marcas.txt" || exit 1
enc -i "$M/disco.wav" -t 15.3 -c:a libmp3lame -b:a 192k "$M/disco1.mp3"; enc -ss 15.3 -i "$M/disco.wav" -c:a libmp3lame -b:a 192k "$M/disco2.mp3"
enc -i "$M/rango.wav" -c:a libmp3lame -b:a 192k "$M/rango.mp3"
# ruido rosa MONO: el MISMO trozo de 2 s repetido a 0, +10 y -10 dB (la escena de la ganancia constante: con una cadena que no depende del
# nivel, cada escalon sale con la misma ganancia aunque la cadena no sea plana, como la del billar)
python3 - "$M/ruido.wav" <<'EOP'
import sys, wave, numpy as np
fs=44100; m=2*fs; rng=np.random.default_rng(5)
w=rng.standard_normal(m); f=np.fft.rfftfreq(m,1/fs); f[0]=1; X=np.fft.rfft(w)/np.sqrt(f); X[f<30]=0; w=np.fft.irfft(X,m); w=w/np.max(np.abs(w))*0.12
y=np.concatenate([w*(1.0 if k%3==0 else (3.162 if k%3==1 else 0.3162)) for k in range(7)])
y=np.clip(y,-1,1); s=np.round(y*32767).astype('<i2')
with wave.open(sys.argv[1],'wb') as wf: wf.setnchannels(1); wf.setsampwidth(2); wf.setframerate(fs); wf.writeframes(s.tobytes())
EOP
enc -i "$M/ruido.wav" -c:a libmp3lame -b:a 192k "$M/ruido.mp3"
enc -i "$M/ruido.mp3" -f f32le -ac 2 "$M/ruido.dec.f32"
enc -i "$M/disco.wav" -t 12 -c:a libmp3lame -b:a 192k "$M/corto.mp3"; enc -ss 12 -t 12 -i "$M/disco.wav" -c:a libmp3lame -b:a 192k "$M/corto1b.mp3"
enc -i "$M/corto2.wav" -c:a libmp3lame -b:a 192k "$M/corto2.mp3"

# ---------------------------------------------------------------- decodifica
if [[ " $partes " == *" decodifica "* ]]; then
  echo "== decodifica (el de hoy, 16 bits, frente al nuevo, coma flotante)"
  cn decodifica "$M/fuerte.mp3" "$M/fuerte_vbr.mp3" "$M/medio.mp3" > "$W/decodifica.txt"; sed 's/^/   /' "$W/decodifica.txt"
  for f in fuerte fuerte_vbr; do l=$(lin "$W/decodifica.txt" DECODIFICA $f.mp3)
    si "decodifica $f: en coma flotante pasa de 0 dBFS ($(de "$l" pico_f_db) dBFS, $(de "$l" sobre_0dbfs_f) muestras) y nada se recorta; hoy, al tope ($(de "$l" al_tope_16))" py "$(de "$l" pico_f_db) > 1.0 and $(de "$l" sobre_0dbfs_f) > 100 and $(de "$l" al_tope_16) > 100 and $(de "$l" pico_16_db) <= 0.0"
  done
  l=$(lin "$W/decodifica.txt" DECODIFICA medio.mp3)
  si "decodifica medio (sin pasar de 0 dBFS): las mismas muestras y solo el redondeo de 16 bits de diferencia ($(de "$l" dif_rel_db) dB)" py "$(de "$l" muestras_16) == $(de "$l" muestras_f) and $(de "$l" dif_rel_db) < -75"
  si "decodifica: con libmpg123 en coma flotante" bash -c "grep -q 'motor=libmpg123_(coma_flotante)' '$W/decodifica.txt'"
fi

# ---------------------------------------------------------------- sinhuecos
if [[ " $partes " == *" sinhuecos "* ]]; then
  echo "== sinhuecos (las tres marcas, MPEG-1, 2 y 2.5, frente al WAV original)"
  sed 's/^/   /' "$W/marcas.txt"
  { cn sinhuecos "$M/fuerte.wav" "$M/fuerte.mp3" "$M/fuerte_vbr.mp3" "$M/itunes.mp3" "$M/vbri.mp3"; cn sinhuecos "$M/medio22.wav" "$M/mpeg2.mp3" "$M/itunes2.mp3" "$M/vbri2.mp3"; cn sinhuecos "$M/medio11.wav" "$M/mpeg25.mp3"; } > "$W/sinhuecos.txt"
  sed 's/^/   /' "$W/sinhuecos.txt"
  for f in fuerte:LAME:1 fuerte_vbr:LAME:1 itunes:iTunSMPB:1 mpeg2:LAME:2 itunes2:iTunSMPB:2 mpeg25:LAME:25; do n=${f%%:*}; r=${f#*:}; mk=${r%%:*}; v=${r#*:}; l=$(lin "$W/sinhuecos.txt" SINHUECOS $n.mp3)
    si "sinhuecos $n ($mk, MPEG-$v): empieza en su muestra y acaba en la suya (desfase $(de "$l" desfase), sobra $(de "$l" sobra))" py "'$(de "$l" marca)' == '$mk' and '$(de "$l" version)' == '$v' and $(de "$l" desfase) == 0 and $(de "$l" sobra) == 0"
  done
  for n in vbri vbri2; do l=$(lin "$W/sinhuecos.txt" SINHUECOS $n.mp3)
    si "sinhuecos $n (VBRI, sin relleno): empieza en su muestra; el final, el relleno de menos el del descompresor ($(de "$l" sobra))" py "'$(de "$l" marca)' == 'VBRI' and $(de "$l" desfase) == 0 and 0 <= $(de "$l" sobra) < 1152"
  done
fi

# ---------------------------------------------------------------- medidor
if [[ " $partes " == *" medidor "* ]]; then
  echo "== medidor (senales conocidas; el ruido rosa contra MedidorBs1770 de XP)"
  cn medidor > "$W/medidor.txt"; sed 's/^/   /' "$W/medidor.txt"
  l=$(lin "$W/medidor.txt" MEDIDOR seno997); si "medidor: un seno de 997 Hz a -20 dBFS en los dos canales da -20,00 LUFS ($(de "$l" lufs))" py "abs($(de "$l" lufs) + 20.0) <= 0.02"
  l=$(lin "$W/medidor.txt" MEDIDOR fs4); si "medidor: el seno en fs/4 a 45 grados: pico de muestra -9,03 y pico real -6,02 ($(de "$l" pico) y $(de "$l" tp))" py "abs($(de "$l" pico) + 9.03) <= 0.02 and abs($(de "$l" tp) + 6.02) <= 0.05"
  l=$(lin "$W/medidor.txt" MEDIDOR 11k); si "medidor: un seno de 11 kHz a -1 dBFS: pico real -1,00 a 0,05 dB ($(de "$l" tp))" py "abs($(de "$l" tp) + 1.0) <= 0.05"
  for t in 44100 48000; do l=$(lin "$W/medidor.txt" MEDIDOR rosa$t)
    si "medidor: ruido rosa a $t Hz con escalones: la integrada y el LRA de XP ($(de "$l" lufs)/$(de "$l" xp) LUFS, $(de "$l" lra)/$(de "$l" lra_xp) LU)" py "abs($(de "$l" lufs) - $(de "$l" xp)) <= 0.01 and abs($(de "$l" lra) - $(de "$l" lra_xp)) <= 0.15 and $(de "$l" tp) >= $(de "$l" pico)"
  done
  si "medidor: el silencio sale mudo" bash -c "grep -q 'silencio muda=1' '$W/medidor.txt'"
fi

# ---------------------------------------------------------------- mide y ganancia (con el ebur128 de ffmpeg)
if [[ " $partes " == *" mide "* || " $partes " == *" ganancia "* ]]; then
  mkdir -p "$W/sale"
  cn mide "$M/fuerte.mp3" "$M/medio.mp3" "$M/rango.mp3" "$M/mpeg2.mp3" > "$W/mide.txt"
  ROCOLA_CN_SALIDA="$W/sale" cn ganancia "$M/fuerte.mp3" "$M/medio.mp3" "$M/rango.mp3" "$M/mpeg2.mp3" > "$W/ganancia.txt"
fi
if [[ " $partes " == *" mide "* ]]; then
  echo "== mide (la cancion entera en coma flotante por la cadena; lo que sale, tambien con el ebur128 de ffmpeg)"
  sed 's/^/   /' "$W/mide.txt"
  for f in fuerte medio rango mpeg2; do l=$(lin "$W/mide.txt" MIDE $f.mp3)
    si "mide $f: cancion entera, renglon de 24 campos con 30 tercios ($(de "$l" veces_tiempo_real) veces el tiempo real)" py "$(de "$l" segundos) > 10 and '$(de "$l" tercios)' == '30' and '$(de "$l" renglon_campos)' == '24'"
    g=$(lin "$W/ganancia.txt" GANANCIA $f.mp3); e=$(ebur "$W/sale/$f.sale.wav")
    si "mide $f: lo que sale, por el medidor y por ffmpeg: $(de "$g" sale_lufs)/${e% *} LUFS y $(de "$g" sale_tp)/${e#* } dBTP" py "abs($(de "$g" sale_lufs) - (${e% *})) <= 0.15 and abs($(de "$g" sale_tp) - (${e#* })) <= 0.35"
  done
fi
if [[ " $partes " == *" ganancia "* ]]; then
  echo "== ganancia (g = min(T - L, C - TP), T = -18 LUFS, C = -1 dBTP)"
  sed 's/^/   /' "$W/ganancia.txt"
  a=$(lin "$W/ganancia.txt" GANANCIA fuerte.mp3); b=$(lin "$W/ganancia.txt" GANANCIA medio.mp3); c=$(lin "$W/ganancia.txt" GANANCIA rango.mp3); d=$(lin "$W/ganancia.txt" GANANCIA mpeg2.mp3)
  si "ganancia: la fuerte ($(de "$a" lufs) LUFS) y la media ($(de "$b" lufs)) salen a -18 a 0,5 LU entre ellas ($(de "$a" sale_lufs) y $(de "$b" sale_lufs))" py "abs($(de "$a" sale_lufs) - $(de "$b" sale_lufs)) <= 0.5 and abs($(de "$a" sale_lufs) + 18) <= 0.5 and abs($(de "$b" sale_lufs) + 18) <= 0.5"
  si "ganancia: y la de MPEG-2 tambien ($(de "$d" sale_lufs))" py "abs($(de "$d" sale_lufs) + 18) <= 0.5"
  si "ganancia: ninguna pasa el techo de -1 dBTP ($(de "$a" sale_tp), $(de "$b" sale_tp), $(de "$c" sale_tp), $(de "$d" sale_tp))" py "max($(de "$a" sale_tp), $(de "$b" sale_tp), $(de "$c" sale_tp), $(de "$d" sale_tp)) <= -0.9"
  si "ganancia: la de mucho rango no cabe y queda mas baja ($(de "$c" sale_lufs) LUFS) con el pico real en el techo ($(de "$c" sale_tp))" py "'$(de "$c" cabe)' == '0' and $(de "$c" sale_lufs) < -18.5 and abs($(de "$c" sale_tp) + 1.0) <= 0.1"
fi

# ---------------------------------------------------------------- constante
if [[ " $partes " == *" constante "* ]]; then
  echo "== constante (ruido rosa mono con escalones de +-10 dB: la ganancia por bloque de 10 ms)"
  cn constante > "$W/constante.txt"; sed 's/^/   /' "$W/constante.txt"
  l=$(lin "$W/constante.txt" CONSTANTE nueva); si "constante: la cadena nueva, la misma ganancia en todos los bloques (vaiven $(de "$l" vaiven_db) dB)" py "$(de "$l" vaiven_db) <= 0.05 and $(de "$l" bloques) > 2000"
fi

# ---------------------------------------------------------------- disco
if [[ " $partes " == *" disco "* ]]; then
  echo "== disco (dos pistas seguidas de un disco continuo, frente a las dos juntas por una sola cadena)"
  cn disco "$M/disco1.mp3" "$M/disco2.mp3" "$M/disco.wav" > "$W/disco.txt"; sed 's/^/   /' "$W/disco.txt"
  l=$(lin "$W/disco.txt" DISCO "union=$(num "$W/disco.txt" union)")
  si "disco: sin hueco (las dos pistas miden lo que el WAV entero: $(num "$W/disco.txt" largo)/$(num "$W/disco.txt" largo_wav))" py "$(num "$W/disco.txt" largo) == $(num "$W/disco.txt" largo_wav)"
  si "disco: fuera de la union, lo mismo que una sola cadena ($(num "$W/disco.txt" err_resto_db) dB)" py "$(num "$W/disco.txt" err_resto_db) <= -150"
  si "disco: en la union solo el empalme del grave del lado, sin escalon (el mayor, $(num "$W/disco.txt" err_union_max_db) dB del nivel)" py "$(num "$W/disco.txt" err_union_max_db) <= -20"
fi

# ---------------------------------------------------------------- invertido (1-12-2026, M1: el canal invertido se decide con mas cuidado)
if [[ " $partes " == *" invertido "* ]]; then
  echo "== invertido (el grave en contrafase con la voz en fase no se voltea; lo ya medido con el criterio viejo se revisa)"
  cn invertido > "$W/invertido.txt"; sed 's/^/   /' "$W/invertido.txt"
  si "invertido: las comprobaciones de la orden ($(grep -c '^BIEN' "$W/invertido.txt") bien)" py "$(grep -c '^MAL' "$W/invertido.txt") == 0 and $(grep -c '^BIEN' "$W/invertido.txt") >= 14"
fi

# ---------------------------------------------------------------- crcmalo (1-12-2026, M3: la etiqueta LAME con el CRC malo vale si todo lo demas cuadra)
if [[ " $partes " == *" crcmalo "* ]]; then
  echo "== crcmalo (la etiqueta LAME con el CRC estropeado sigue valiendo; si la cuenta de cuadros no cuadra, no)"
  cn crcmalo "$M/fuerte.mp3" "$M/mpeg2.mp3" "$M/mono22.mp3" > "$W/crcmalo.txt"; sed 's/^/   /' "$W/crcmalo.txt"
  si "crcmalo: las comprobaciones de la orden ($(grep -c '^BIEN' "$W/crcmalo.txt") bien)" py "$(grep -c '^MAL' "$W/crcmalo.txt") == 0 and $(grep -c '^BIEN' "$W/crcmalo.txt") >= 18"
  # (2-12-2026) el CRC bien contado: la etiqueta de un MP3 mono de 22 kHz (cuadro de menos de 190 bytes) ya no sale «CRC malo» estando buena
  si "crcmalo: el mono de 22 kHz (cuadro de la etiqueta de menos de 190 bytes) intacto es «LAME», no «CRC malo»" grep -q "^BIEN  mono22.mp3: el intacto sale con su marca «LAME» " "$W/crcmalo.txt"
fi

# ---------------------------------------------------------------- arreglos
if [[ " $partes " == *" arreglos "* ]]; then
  echo "== arreglos (canal invertido, canal mudo, continua: se detectan y se arreglan)"
  cn arreglos "$W/arreglos" > "$W/arreglos.txt"; sed 's/^/   /' "$W/arreglos.txt"
  l=$(lin "$W/arreglos.txt" ARREGLOS invertido); si "arreglos: el canal invertido se ve y sale volteado (correlacion del grave $(de "$l" sale_correlacion))" py "'$(de "$l" invertido)' == '1' and $(de "$l" sale_correlacion) > 0.9"
  l=$(lin "$W/arreglos.txt" ARREGLOS mudo); si "arreglos: el canal mudo se ve y se le copia el otro ($(de "$l" sale_izq_db)/$(de "$l" sale_der_db) dB)" py "'$(de "$l" mudo)' == '0' and abs($(de "$l" sale_izq_db) - $(de "$l" sale_der_db)) < 0.1"
  l=$(lin "$W/arreglos.txt" ARREGLOS continua); si "arreglos: la continua se ve ($(de "$l" continuaL)/$(de "$l" continuaR)) y se quita ($(de "$l" sale_continuaL)/$(de "$l" sale_continuaR))" py "abs($(de "$l" continuaL) - 0.02) < 0.003 and abs($(de "$l" continuaR) + 0.01) < 0.003 and abs($(de "$l" sale_continuaL)) < 0.0005 and abs($(de "$l" sale_continuaR)) < 0.0005"
  l=$(lin "$W/arreglos.txt" ARREGLOS sano); si "arreglos: la sana, ninguno" py "'$(de "$l" mudo)' == '-1' and '$(de "$l" invertido)' == '0' and $(de "$l" continuaL) == 0 and $(de "$l" continuaR) == 0"
fi

# ---------------------------------------------------------------- costo
if [[ " $partes " == *" costo "* ]]; then
  echo "== costo (tiempo de procesador del hilo por segundo de musica, la mejor de 5 vueltas)"
  cn costo "$M/medio.mp3" > "$W/costo.txt"; cn costo "$M/fuerte_vbr.mp3" >> "$W/costo.txt"; sed 's/^/   /' "$W/costo.txt"
  for f in medio fuerte_vbr; do l=$(lin "$W/costo.txt" COSTO $f.mp3)
    si "costo $f: la cadena nueva cuesta poco ($(de "$l" nueva_ms_por_s) ms por segundo de musica, decodificar incluido; la cadena sola $(de "$l" cadena_nueva_ms_por_s); la de XP se borro el 28-11-2026)" py "0 < $(de "$l" nueva_ms_por_s) < 100"
  done
fi

# ---------------------------------------------------------------- las escenas con la rocola de verdad
AL=$W/alsa; mkdir -p "$AL"
gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
datos() {   # un disco con dos pistas seguidas (la media partida en dos, 12 s cada una), otro con la fuerte (12 s) y otro con el ruido de los
            # escalones (14 s); sin el modo noche (el reloj)
  local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d/musica/Grupo Prueba/Disco Prueba" "$d/musica/Grupo Fuerte/Disco Fuerte" "$d/musica/Otro Grupo/Ruido"
  cp "$DATOS0/rocola_teclas.txt" "$d/"; printf 'noche=0\r\n' > "$d/rocola_config.txt"
  cp "$M/corto.mp3" "$d/musica/Grupo Prueba/Disco Prueba/01 media.mp3"; cp "$M/corto1b.mp3" "$d/musica/Grupo Prueba/Disco Prueba/02 media.mp3"
  cp "$M/corto2.mp3" "$d/musica/Grupo Fuerte/Disco Fuerte/01 fuerte.mp3"
  cp "$M/ruido.mp3" "$d/musica/Otro Grupo/Ruido/01 ruido.mp3"
  printf 'medida_solo_callada=0\n' > "$d/rocola_os.txt"   # (la biblioteca medida ANTES de sonar; «solo libre» lo prueba `repaso`)
  echo "$d"
}
# escena NOMBRE DATOS SEGUNDOS [VAR=valor...]: cuatro monedas, a los 16 s las cuatro canciones (el doble calidad-prueba), la foto de vivo.txt a
# los 50, Ctrl+F3 a los 68 s (la ventana unica, abierta en Sonido: ROCOLA_VENTANA_UNICA_VA=sonido; antes Ctrl+F4 con la pestana Cadena, Tab x4 + Intro) y su captura
# a los 71,5 s, la seccion Bocinas (donde quedaron el nivel y el tope: «Calibrar») tocada por su nombre a los 72 s y su captura a los 73,5, y a los SEGUNDOS el cierre (SIGTERM)
escena() {
  local n="$1" d="$2" seg="$3"; shift 3
  local o="$W/$n"; mkdir -p "$o/run/rocola-xp/spotify"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" > "$o/alsa.conf"
  ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_VENTANA_UNICA_VA=sonido ROCOLA_PULSA="7:67,7.5:67,8:67,8.5:67,68:17+114,72:toca:UnicaSeccion:bocinas,75:27" \
      ROCOLA_CAPTURA="71.5:$o/cadena.png,73.5:$o/calibrar.png" ROCOLA_CAPTURA_SALE=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
      "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$!
  sleep 16; printf 'pon Disco Prueba/01 media.mp3\npon Disco Prueba/02 media.mp3\npon 01 fuerte.mp3\npon 01 ruido.mp3\n' >> "$o/run/rocola-xp/spotify/prueba-xp"
  sleep 34; cp "$o/run/rocola-os-prueba-vivo.txt" "$o/vivo.txt" 2>/dev/null
  sleep $((seg - 50)); kill -TERM $p 2>/dev/null
  ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
  wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
}
trozos() {   # trozos ESCENA: el ebur128 de ffmpeg de lo que sono (las dos del disco juntas y cada una, la fuerte) y la ganancia por bloque del ruido
  local o="$W/$1" i; i=$(python3 "$G/analiza.py" inicio "$o/sonado.raw" | sed -n 's/.* segundo=\([^ ]*\).*/\1/p')
  t() { python3 -c "print('%.4f' % ($i + $1))"; }
  echo "inicio $i" > "$o/trozos.txt"
  echo "disco $(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 0.5)" -t 23)" >> "$o/trozos.txt"
  echo "media1 $(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 0.5)" -t 11)" >> "$o/trozos.txt"
  echo "media2 $(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 12.5)" -t 11)" >> "$o/trozos.txt"
  echo "fuerte $(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 24.5)" -t 11)" >> "$o/trozos.txt"
  python3 "$G/analiza.py" constante "$o/sonado.raw" "$M/ruido.dec.f32" 0.5 13 "$(t 36)" > "$o/constante.txt" 2>&1
  sed 's/^/   /' "$o/trozos.txt" "$o/constante.txt"
}
val() { awk -v k="$2" -v c="$3" '$1==k {print $c}' "$W/$1/trozos.txt"; }
if [[ " $partes " == *" escena "* ]]; then
  echo "== escena (la rocola de verdad con la cadena nueva: medida antes de sonar, a -18 LUFS, ganancia constante, Ctrl+F3 -> Sonido y Bocinas)"
  d=$(datos nueva); escena nueva "$d" 78 ROCOLA_OS=cadena_nueva,medida_nueva,calidad-prueba,prueba-andamio
  o=$W/nueva; b="$d/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" 2>/dev/null | sed 's/^/   bitacora: /' | cut -c1-260; grep -F '[medida_nueva]' "$b" 2>/dev/null | sed 's/^/   bitacora: /' | cut -c1-200
  grep -E '^cadena_nueva|^medida_nueva' "$o/vivo.txt" 2>/dev/null | sed 's/^/   vivo: /'
  trozos nueva
  si "escena nueva: sale con 0" test "$(cat $o/salio)" = 0
  si "escena nueva: el repaso de fondo midio las cuatro (rocola_medida_nueva.txt: cabecera y cuatro renglones de la A)" bash -c "[ \$(grep -c '^A	' '$d/rocola_medida_nueva.txt') = 4 ] && head -1 '$d/rocola_medida_nueva.txt' | grep -qx 'ROCOLA-MEDIDA-NUEVA v1'"
  si "escena nueva: la tabla solo trae la ruta y numeros (24 campos: con el mapa de silencios, el zumbido y lo util desde el 28-11-2026)" bash -c "awk -F'\t' 'NR>1 && NF != 24 {bad=1} END {exit bad}' '$d/rocola_medida_nueva.txt'"
  si "escena nueva: las cuatro sonaron por la cadena A con su medida (la bitacora), las dos del disco con una sola ganancia, la del disco" bash -c "[ \$(grep -F '[cadena_nueva]' '$b' | grep -c '] A .*: ganancia ') = 4 ] && ! grep -F '[cadena_nueva]' '$b' | grep -q 'sin medir' && [ \$(grep -F '[cadena_nueva]' '$b' | grep -c 'media.mp3: ganancia .* (el disco (2 de 2 pistas medidas)') = 2 ] && [ \$(grep -F '[cadena_nueva]' '$b' | grep -F ': ganancia ' | grep -c '(medida ') = 2 ]"
  si "escena nueva: abiertas en coma flotante y sin huecos con LAME" bash -c "grep -F '[cadena_nueva]' '$b' | grep -q 'libmpg123 (coma flotante), sin huecos: LAME'"
  si "escena nueva: vivo.txt dice que suena la nueva" bash -c "grep -q '^cadena_nueva=suena armadas=[1-9]' '$o/vivo.txt'"
  si "escena nueva: el disco entero y la fuerte sonaron a -18 LUFS a 0,5 LU ($(val nueva disco 2) y $(val nueva fuerte 2), ebur128 de ffmpeg)" py "abs($(val nueva disco 2) + 18) <= 0.5 and abs($(val nueva fuerte 2) + 18) <= 0.5"
  si "escena nueva: sin pasar el techo de -1 dBTP ($(val nueva media1 3), $(val nueva media2 3) y $(val nueva fuerte 3))" py "max($(val nueva media1 3), $(val nueva media2 3), $(val nueva fuerte 3)) <= -0.7"
  si "escena nueva: el ruido de los escalones, ganancia constante por bloque de 10 ms ($(num "$o/constante.txt" vaiven_db) dB de vaiven; escalones $(num "$o/constante.txt" escalones_db))" py "$(num "$o/constante.txt" vaiven_db) <= 0.05 and $(num "$o/constante.txt" bloques) > 1000 and $(num "$o/constante.txt" escalones_db) <= 0.05"
  si "escena nueva: Ctrl+F3 -> Sonido y -> Bocinas (donde quedo lo de la hoja Cadena de Ctrl+F4) se arman (capturas, sin «no hay una pieza») y ningun fallo de la cadena nueva en rocola_error.txt" bash -c "[ -s '$o/cadena.png' ] && [ -s '$o/calibrar.png' ] && ! grep -qF 'no hay una pieza' '$o/salida.txt' && ! grep -q 'Rocola OS: cadena_nueva\|Rocola OS: medida_nueva\|la hojita Cadena' '$d/rocola_error.txt' 2>/dev/null"
fi
if [[ " $partes " == *" billar "* ]]; then
  echo "== billar (la misma escena con el modo billar guardado: la B entera, medida despues de sus piezas)"
  d=$(datos billar); printf 'noche=0\r\nlocal_auto=1\r\n' > "$d/rocola_config.txt"; printf 'eq_auto_billar=0\n' >> "$d/rocola_os.txt"
  escena billar "$d" 78 ROCOLA_OS=cadena_nueva,medida_nueva,calidad-prueba,prueba-andamio
  o=$W/billar; b="$d/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" 2>/dev/null | grep '] B ' | sed 's/^/   bitacora: /' | cut -c1-300
  trozos billar
  si "escena billar: sale con 0" test "$(cat $o/salio)" = 0
  si "escena billar: medidas con la B y la huella de sus piezas (cuatro renglones B, ninguno A)" bash -c "[ \$(grep -c '^B	' '$d/rocola_medida_nueva.txt') = 4 ] && ! grep -q '^A	' '$d/rocola_medida_nueva.txt' && ! grep '^B	' '$d/rocola_medida_nueva.txt' | cut -f7 | grep -qx -- '-\|sin-piezas'"
  si "escena billar: las cuatro por la B con su medida, las del disco con la del disco" bash -c "[ \$(grep -F '[cadena_nueva]' '$b' | grep -c '] B .*: ganancia ') = 4 ] && ! grep -F '[cadena_nueva]' '$b' | grep -q 'sin medir' && [ \$(grep -F '[cadena_nueva]' '$b' | grep -c 'media.mp3: ganancia .* (el disco (2 de 2') = 2 ]"
  si "escena billar: el disco entero y la fuerte a -18 LUFS a 0,5 LU despues de las piezas del billar ($(val billar disco 2) y $(val billar fuerte 2))" py "abs($(val billar disco 2) + 18) <= 0.5 and abs($(val billar fuerte 2) + 18) <= 0.5"
  si "escena billar: sin pasar el techo de -1 dBTP ($(val billar media1 3), $(val billar media2 3) y $(val billar fuerte 3))" py "max($(val billar media1 3), $(val billar media2 3), $(val billar fuerte 3)) <= -0.7"
  # (28-11-2026, con el bajo virtual por bandas encendido de fabrica en la B: tope 0,1 dB) el MP3 codifica distinto cada escalon (LAME a otro
  # nivel), asi que lo que entra no es el mismo trozo escalado: con la B, que no es plana, y el bajo virtual, que vive del grave, las medianas
  # se apartan 0,05 dB. Con el trozo exacto de antes del MP3 el tramo B sale a 0,000 dB entre escalones con y sin el bajo virtual (billar-nuevo,
  # parte «pasa» y su «constante»: lo de no depender del nivel lo mide esa); aqui, del MP3, 0,014 dB sin el bajo y 0,020 con el, el tramo solo.
  si "escena billar: el ruido de los escalones de +-10 dB sale con la misma ganancia en cada escalon (las medianas a $(num "$o/constante.txt" escalones_db) dB; cada bloque varia lo que la curva del billar le hace a su tono y el MP3 codifica distinto cada escalon)" py "$(num "$o/constante.txt" escalones_db) <= 0.1 and $(num "$o/constante.txt" escalones) >= 5"
  si "escena billar: ningun fallo de la cadena nueva ni de las piezas del billar en rocola_error.txt" bash -c "! grep -q 'Rocola OS: cadena_nueva\|Rocola OS: medida_nueva\|Rocola OS: billar_nuevo\|la hojita' '$d/rocola_error.txt' 2>/dev/null"
fi
if [[ " $partes " == *" sinros "* ]]; then
  echo "== sinros (sin ROCOLA_OS: la cadena nueva igual, es la unica desde el 28-11-2026; la de XP se borro)"
  # (sin ROCOLA_OS no hay ordenes de prueba: una moneda y PONER dos veces, el primer disco de la pared y su primera cancion, como un cliente)
  d=$(datos sinros); rm -f "$d/rocola_os.txt"; escena sinros "$d" 62 env -u ROCOLA_OS ROCOLA_PULSA="7:67,7.5:67,16:13,17.5:13"
  b="$d/rocola_os_bitacora.txt"
  si "escena sin ROCOLA_OS: sale con 0, con la medida nueva (rocola_medida_nueva.txt) y las canciones por la cadena nueva (la bitacora)" bash -c "[ \$(cat $W/sinros/salio) = 0 ] && [ -s '$d/rocola_medida_nueva.txt' ] && grep -F '[cadena_nueva]' '$b' | grep -q ': ganancia '"
  si "escena sin ROCOLA_OS: sin rocola_os.txt (lo de Rocola OS sigue apagado: solo el sonido)" test ! -e "$d/rocola_os.txt"
fi

# ---------------------------------------------------------------- spotify (el Soloist falso de spotify-xp)
if [[ " $partes " == *" spotify "* ]]; then
  echo "== spotify (la primera vez fija y estimada, sin el nivelado en vivo; se mide entera; la segunda, con su medida)"
  if [ ! -f "$FALSO/soloist-falso.dll" ] || ! cmp -s "$SP/SoloistFalso/Program.cs" "$FALSO/Program.cs"; then
    echo "(compilando el Soloist falso en $FALSO)"
    mkdir -p "$FALSO"; flock /root/rocola-trabajo/fase11/falsos.lock dotnet build "$SP/SoloistFalso/SoloistFalso.csproj" -c Release -o "$FALSO" --disable-build-servers \
      -p:UseSharedCompilation=false -p:BaseIntermediateOutputPath="$FALSO/obj/" > "$W/falso-build.txt" 2>&1 || { cat "$W/falso-build.txt"; exit 1; }
    cp "$SP/SoloistFalso/Program.cs" "$FALSO/Program.cs"
  fi
  P="Prueba|Artista inventado|Disco inventado"
  sp() {   # sp NOMBRE DATOS SEGUNDOS: una de Spotify (440 Hz, 34 s) pedida a los 9 s
    local n="$1" d="$2" seg="$3"; local o="$W/$n"; mkdir -p "$o/run/rocola-xp/spotify" "$o/soloist"
    printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" > "$o/alsa.conf"
    ( cd "$d" && exec env ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj \
        ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="7:67" ROCOLA_CAPTURA_SALE=0 \
        ROCOLA_SOLOIST_DATOS="$o/soloist" ROCOLA_SOLOIST_BIN="$SP/vigilante-falso.sh" SOLOIST_FALSO_BIN="$FALSO" SOLOIST_FALSO_LOG="$o/falso.txt" VIGILANTE_FALSO_LOG="$o/vigilante.txt" \
        ROCOLA_OS=spotify,spotify-prueba,spotify_nivela,cadena_nueva,medida_nueva "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
    local p=$!
    sleep 9; echo "pide spotify:track:f440d034q30|$P|34000" >> "$o/run/rocola-xp/spotify/prueba-pide"
    sleep $((seg - 9)); kill -TERM $p 2>/dev/null
    ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
    wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
    python3 -c "import sys; sys.path.insert(0, sys.argv[1]); from niveles import niveles; [print('%.2f %.3f' % q) for q in niveles(sys.argv[2], sys.argv[3], 440)]" "$SP" "$o/sonado.raw" "$o/registro.txt" > "$o/niveles.txt" 2>/dev/null
  }
  rangos() { python3 - "$1" <<'EOP'
import sys
L=[l.split() for l in open(sys.argv[1]).read().splitlines() if l.strip()]
v=[(float(a),float(b)) for a,b in L]
if not v: print("ini=-99 fin=-99 salto=99"); sys.exit()
t0=v[0][0]; ini=[b for a,b in v if t0+3<=a<=t0+5]; fin=[b for a,b in v if t0+26<=a<=t0+32]; mid=[b for a,b in v if t0+3<=a<=t0+32]
med=lambda x: sorted(x)[len(x)//2] if x else -99
print("ini=%.2f fin=%.2f salto=%.3f" % (med(ini), med(fin), max(abs(mid[i+1]-mid[i]) for i in range(len(mid)-1)) if len(mid) > 1 else 99))
EOP
  }
  d=$(datos sp1); rm -rf "$d/musica"; mkdir -p "$d/musica"
  { echo "ROCOLA-SPOTIFY-NIVELES v1"; for i in $(seq 10 34); do printf 'semilla%s\t-1\t-2\t-4\t-10\t1700000000\n' $i; done; } > "$d/rocola_spotify_niveles.txt"
  sp sp1 "$d" 56; o=$W/sp1; b="$d/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" 2>/dev/null | grep 'spotify:' | sed 's/^/   bitacora: /' | cut -c1-260
  r1=$(rangos "$o/niveles.txt"); echo "   primera vez: $r1"
  si "spotify 1.a vez: sale con 0" test "$(cat $o/salio)" = 0
  si "spotify 1.a vez: por la cadena A con la ganancia fija estimada (de las 25 medidas por XP)" bash -c "grep -F '[cadena_nueva]' '$b' | grep -q 'spotify:track:f440d034q30: ganancia .*Spotify la primera vez: fija, estimada (mediana de 25 medidas por XP'"
  si "spotify 1.a vez: sin el nivelado en vivo: el nivel no sube ni da brincos ($r1)" py "abs($(echo "$r1" | sed 's/.*fin=\([^ ]*\).*/\1/') - ($(echo "$r1" | sed 's/ini=\([^ ]*\).*/\1/'))) <= 0.5 and $(echo "$r1" | sed 's/.*salto=//') <= 0.3"
  si "spotify 1.a vez: sono entera y se midio en vivo (rocola_medida_nueva.txt)" bash -c "grep -q '^A	spotify:track:f440d034q30	' '$d/rocola_medida_nueva.txt'"
  d2="$W/datos-sp2"; rm -rf "$d2"; cp -r "$d" "$d2"; rm -f "$d2/rocola_estado.txt"
  sp sp2 "$d2" 56; o=$W/sp2; b="$d2/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" 2>/dev/null | grep 'spotify:' | sed 's/^/   bitacora: /' | cut -c1-260
  r2=$(rangos "$o/niveles.txt"); echo "   segunda vez: $r2"
  si "spotify 2.a vez: con su medida (la bitacora)" bash -c "grep -F '[cadena_nueva]' '$b' | grep -q 'spotify:track:f440d034q30: ganancia .*(medida '"
  si "spotify 2.a vez: sin brincos y sin nivelado en vivo: el nivel no se mueve ($r2)" py "$(echo "$r2" | sed 's/.*salto=//') <= 0.3 and abs($(echo "$r2" | sed 's/.*fin=\([^ ]*\).*/\1/') - ($(echo "$r2" | sed 's/ini=\([^ ]*\).*/\1/'))) <= 0.5"
  si "spotify 2.a vez: mas fuerte que la 1.a (la estimada de las medidas por XP era -10 LKFS; el tono del falso, mucho mas bajo)" py "$(echo "$r2" | sed 's/ini=\([^ ]*\).*/\1/') > $(echo "$r1" | sed 's/ini=\([^ ]*\).*/\1/') + 10"
fi

# ================================================================ LOS ARREGLOS DEL 28-11-2026 (CADENA_NUEVA_A.md «Arreglos»)
# ---------------------------------------------------------------- eqdueno (a1: el pico con el ecualizador del dueno)
if [[ " $partes " == *" eqdueno "* ]]; then
  echo "== eqdueno (a1: cuanto sube el pico real con curvas del dueno: de verdad, lo que estima la cadena y lo de antes, lo maximo de la curva)"
  cn eqdueno "$M/aplastada.wav" "$M/bolero.wav" > "$W/eqdueno.txt"; sed 's/^/   /' "$W/eqdueno.txt" | cut -c1-330
  ok=1; while read -r l; do py "$(de "$l" sube_nueva) >= $(de "$l" sube_real) - 0.05 and $(de "$l" sale_tp_nueva) <= -0.95" || { ok=0; echo "   (corta: $l)" | cut -c1-200; }; done < <(grep -v 'curva=ninguna' "$W/eqdueno.txt")
  si "eqdueno: en las 14 (dos canciones, siete curvas) lo estimado no se queda corto y nada pasa el techo de -1 dBTP" test $ok = 1 -a "$(grep -vc 'curva=ninguna' "$W/eqdueno.txt")" = 14
  l=$(lin "$W/eqdueno.txt" EQDUENO "bolero.wav curva=63+6")
  si "eqdueno: el bolero con +6 dB en 63 Hz: su pico sube $(de "$l" sube_real) dB; se supone $(de "$l" sube_nueva) (antes $(de "$l" sube_hoy)) y sale a $(de "$l" sale_tp_nueva) dBTP, $(de "$l" sale_lufs_nueva) LUFS (antes $(de "$l" sale_tp_hoy), $(de "$l" sale_lufs_hoy))" py "$(de "$l" sale_tp_nueva) >= -2.0 and $(de "$l" g_nueva) - $(de "$l" g_hoy) >= 4.5"
  l=$(lin "$W/eqdueno.txt" EQDUENO "bolero.wav curva=63+6_125+6")
  si "eqdueno: el bolero con +6 en 63 y 125: $(de "$l" sale_tp_nueva) dBTP (antes $(de "$l" sale_tp_hoy))" py "$(de "$l" sale_tp_nueva) >= -2.5 and $(de "$l" g_nueva) - $(de "$l" g_hoy) >= 4.5"
  l=$(lin "$W/eqdueno.txt" EQDUENO "aplastada.wav curva=63+6_125+6")
  # (28-11-2026: la aplastada es mono y con mucho bajo 20 Hz: desde «El MP3 al maximo» la A le pone el paso alto de 20 Hz (P11) y su pico sube
  # menos con la curva -5,3 dB, antes 8,3-, asi que lo maximo de la curva ya no se queda corto con ella; lo que importa sigue: lo estimado no)
  si "eqdueno: en la aplastada lo estimado no se queda corto ($(de "$l" sube_nueva) dB, sube $(de "$l" sube_real); lo maximo de la curva, $(de "$l" sube_hoy))" py "$(de "$l" sube_nueva) >= $(de "$l" sube_real)"
  l=$(lin "$W/eqdueno.txt" EQDUENO "bolero.wav curva=63+6")
  si "eqdueno: sin espectro, la sonoridad con +6 en 63 Hz sube lo de un espectro tipico ($(de "$l" dl_sin_espectro) LU), no lo maximo ($(de "$l" dl_sin_espectro_hoy))" py "$(de "$l" dl_sin_espectro) < 2.0 and $(de "$l" dl_sin_espectro_hoy) >= 5.9"
fi
if [[ " $partes " == *" eqvivo "* ]]; then
  echo "== eqvivo (a1: el dueno sube +12 dB en 2, 4 y 8 kHz a media cancion; con el tope la ganancia baja y no pasa el techo)"
  cn eqvivo "$M/bolero.wav" > "$W/eqvivo.txt"; sed 's/^/   /' "$W/eqvivo.txt"
  a=$(lin "$W/eqvivo.txt" EQVIVO "bolero.wav tope=1"); b=$(lin "$W/eqvivo.txt" EQVIVO "bolero.wav tope=0")
  si "eqvivo: con el tope, la segunda mitad no pasa el techo ($(de "$a" tp_segunda_mitad) dBTP; sin el tope, $(de "$b" tp_segunda_mitad)) y la primera sigue igual ($(de "$a" tp_primera_mitad)/$(de "$b" tp_primera_mitad))" py "$(de "$a" tp_segunda_mitad) <= -0.95 and $(de "$b" tp_segunda_mitad) > 0 and abs($(de "$a" tp_primera_mitad) - ($(de "$b" tp_primera_mitad))) < 0.01 and $(de "$a" efectiva_al_final) < $(de "$a" g)"
fi
# ---------------------------------------------------------------- convierte (a5)
if [[ " $partes " == *" convierte "* ]]; then
  echo "== convierte (a5: la conversion de frecuencia de la salida de hoy; con una cadena nueva, sin el limitador de XP)"
  cn convierte > "$W/convierte.txt"; sed 's/^/   /' "$W/convierte.txt"
  a=$(lin "$W/convierte.txt" CONVIERTE nueva)
  si "convierte: con una cadena nueva, el convertidor solo (sin limitador ni cebado): el seno de $(de "$a" entra_db) dBFS sale a $(de "$a" pico_db) (el limitador de XP se borro el 28-11-2026)" py "'$(de "$a" limitador)' == '0' and '$(de "$a" retardo)' == '0' and abs($(de "$a" pico_db) - ($(de "$a" entra_db))) < 0.05"
fi
# ---------------------------------------------------------------- dsee (a7)
if [[ " $partes " == *" dsee "* ]]; then
  echo "== dsee (a7: el corte de agudos medido, fijo por cancion; el DSEE con el, frente al que sigue a la musica)"
  cn dsee "$W/dsee" > "$W/dsee.txt"; sed 's/^/   /' "$W/dsee.txt"
  m=$(lin "$W/dsee.txt" DSEE medida); a=$(lin "$W/dsee.txt" DSEE fijo); b=$(lin "$W/dsee.txt" DSEE sigue); b3=$(lin "$W/dsee.txt" DSEE b3)
  si "dsee: la medida da el corte del codificador (16 kHz) aunque la mitad de la cancion vaya apagada hasta 11 kHz ($(de "$m" corte) Hz)" py "15700 <= $(de "$m" corte) <= 16600"
  si "dsee: con el corte fijo, en la parte apagada no recrea nada entre 11,5 y 15,5 kHz ($(de "$a" apagada_11k5_15k5_db) dB; siguiendo a la musica, $(de "$b" apagada_11k5_15k5_db)) y en la de agudos recrea lo mismo ($(de "$a" con_agudos_16k5_19k5_db)/$(de "$b" con_agudos_16k5_19k5_db))" py "$(de "$a" apagada_11k5_15k5_db) < -90 and $(de "$b" apagada_11k5_15k5_db) > -60 and abs($(de "$a" con_agudos_16k5_19k5_db) - ($(de "$b" con_agudos_16k5_19k5_db))) < 3"
  si "dsee (B3): corte exacto (22 kHz=$(de "$b3" c22), 32 kHz=$(de "$b3" c32), MP3=$(de "$b3" c44), falso=$(de "$b3" cfalso)), escala graduada ($(de "$b3" e22)/$(de "$b3" e15)/$(de "$b3" e175)/$(de "$b3" e185)) y 22 kHz recrea agudos ($(de "$b3" b22_in_db) -> $(de "$b3" b22_out_db) dB)" \
    py "10000 <= $(de "$b3" c22) <= 10400 and 14900 <= $(de "$b3" c32) <= 15100 and $(de "$b3" c44) == 15400 and $(de "$b3" cfalso) == 14200 and $(de "$b3" e22) == 1.0 and $(de "$b3" e15) == 1.0 and 0.7 <= $(de "$b3" e175) <= 0.85 and $(de "$b3" e185) == 0.0 and $(de "$b3" b22_in_db) < -80 and $(de "$b3" b22_out_db) > -35"
fi
# ---------------------------------------------------------------- noche (a8)
if [[ " $partes " == *" noche "* ]]; then
  echo "== noche (a8: la pieza de la ganancia toma la noche que publica el reloj de la pantalla)"
  cn noche > "$W/noche.txt"; sed 's/^/   /' "$W/noche.txt"
  ok=1; while read -r l; do py "abs($(de "$l" sale_db) - ($(de "$l" espera_db))) < 0.02" || ok=0; done < <(grep '^NOCHE' "$W/noche.txt")
  si "noche: lo publicado (1 y 0,5) es lo que aplica la ganancia" test $ok = 1 -a "$(grep -c '^NOCHE' "$W/noche.txt")" = 2
fi

# ---------------------------------------------------------------- las escenas de los arreglos
# escena2 NOMBRE DATOS SEGUNDOS «PON A LOS 16 s» SEGUNDO «PON A ESE SEGUNDO» [VAR=valor...]: cuatro monedas, lo pedido a los 16 s y lo demas despues
escena2() {
  local n="$1" d="$2" seg="$3" p1="$4" t2="$5" p2="$6"; shift 6
  local o="$W/$n"; mkdir -p "$o/run/rocola-xp/spotify"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" > "$o/alsa.conf"
  ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="7:67,7.5:67,8:67,8.5:67" ROCOLA_CAPTURA_SALE=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
      "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$!
  sleep 16; printf "$p1" >> "$o/run/rocola-xp/spotify/prueba-xp"
  sleep $((t2 - 16)); printf "$p2" >> "$o/run/rocola-xp/spotify/prueba-xp"
  sleep $((seg - t2 - 10)); cp "$o/run/rocola-os-prueba-vivo.txt" "$o/vivo.txt" 2>/dev/null
  sleep 10; kill -TERM $p 2>/dev/null
  ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
  wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
}
gan() { grep -F '[cadena_nueva]' "$1" | grep -F "] $2 $3: " | tail -1 | sed -n 's/.*: ganancia \([-+0-9.]*\) dB.*/\1/p'; }   # gan BITACORA CADENA ARCHIVO
if [[ " $partes " == *" relevo "* ]]; then
  echo "== relevo (a3 y b10: un recopilatorio continuo con la misma ganancia en sus dos pistas; una racha que sigue el modo de su primera pista)"
  enc -i "$M/corto_baja.wav" -c:a libmp3lame -b:a 192k "$M/corto_baja.mp3"
  enc -i "$M/largo_fuerte.wav" -c:a libmp3lame -b:a 192k "$M/largo_fuerte.mp3"; enc -i "$M/largo_suave.wav" -c:a libmp3lame -b:a 192k "$M/largo_suave.mp3"
  d="$W/datos-relevo"; rm -rf "$d"; mkdir -p "$d/musica/Varios/Recopilatorio" "$d/musica/Grupo Normal/Disco Normal"
  cp "$DATOS0/rocola_teclas.txt" "$d/"; printf 'noche=0\r\n' > "$d/rocola_config.txt"
  cp "$M/largo_fuerte.mp3" "$d/musica/Varios/Recopilatorio/01 fuerte.mp3"; cp "$M/largo_suave.mp3" "$d/musica/Varios/Recopilatorio/02 suave.mp3"
  cp "$M/corto.mp3" "$d/musica/Grupo Normal/Disco Normal/01 media.mp3"; cp "$M/corto1b.mp3" "$d/musica/Grupo Normal/Disco Normal/02 media.mp3"
  cp "$M/corto_baja.mp3" "$d/musica/Grupo Normal/Disco Normal/03 baja.mp3"
  escena2 relevo "$d" 116 'pon Recopilatorio/01 fuerte.mp3\npon Recopilatorio/02 suave.mp3\npon Disco Normal/01 media.mp3\n' 86 'pon Disco Normal/03 baja.mp3\n' ROCOLA_OS=cadena_nueva,medida_nueva,calidad-prueba,prueba-andamio
  o=$W/relevo; b="$d/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" 2>/dev/null | grep ': ganancia ' | sed 's/^/   bitacora: /' | cut -c1-330
  i=$(python3 "$G/analiza.py" inicio "$o/sonado.raw" | sed -n 's/.* segundo=\([^ ]*\).*/\1/p'); t() { python3 -c "print('%.4f' % ($i + $1))"; }
  { echo "inicio $i"; echo "r1 $(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 0.5)" -t 31)"; echo "r2 $(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 32.5)" -t 31)"
    echo "d1 $(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 64.5)" -t 11)"; echo "d3 $(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 76.5)" -t 11)"; } > "$o/trozos.txt"
  sed 's/^/   /' "$o/trozos.txt"
  g1=$(gan "$b" A "01 fuerte.mp3"); g2=$(gan "$b" A "02 suave.mp3")
  si "relevo: sale con 0" test "$(cat $o/salio)" = 0
  si "relevo (a3): el recopilatorio (32 s cada una, 7 dB entre ellas) empezo cancion por cancion y la segunda, continua, lleva la ganancia de la primera ($g1 y $g2 dB: sin escalon en el cambio de pista)" bash -c "[ -n '$g1' ] && [ '$g1' = '$g2' ] && grep -F '[cadena_nueva]' '$b' | grep -F '] A 02 suave.mp3: ' | grep -q 'disco continuo: la de la anterior' && ! grep -F '[cadena_nueva]' '$b' | grep -F '] A 01 fuerte.mp3: ' | grep -q 'el disco ('"
  si "relevo (a3): la primera a -18 LUFS y la segunda tan por debajo como en el disco ($(val relevo r1 2) y $(val relevo r2 2) LUFS; antes, las dos a -18 con el escalon en la union)" py "abs($(val relevo r1 2) + 18) <= 0.5 and $(val relevo r1 2) - $(val relevo r2 2) >= 5"
  si "relevo (b10): la racha del disco normal empezo cancion por cancion (la 1 sola en la cola) y la 3 la sigue: por su medida, no por la del disco" bash -c "grep -F '[cadena_nueva]' '$b' | grep -F '] A 03 baja.mp3: ' | grep -q 'la racha va cancion por cancion' && ! grep -F '[cadena_nueva]' '$b' | grep -F '] A 03 baja.mp3: ' | grep -q 'el disco (' && ! grep -F '[cadena_nueva]' '$b' | grep -F '] A 01 media.mp3: ' | grep -q 'el disco ('"
  si "relevo (b10): la 1 y la 3 del disco normal, las dos a -18 LUFS ($(val relevo d1 2) y $(val relevo d3 2))" py "abs($(val relevo d1 2) + 18) <= 0.5 and abs($(val relevo d3 2) + 18) <= 0.5"
fi
if [[ " $partes " == *" respaldo "* ]]; then
  echo "== respaldo (a6: la cadena nueva falla al armarse; suena el respaldo minimo, a su nivel, y nunca la de XP)"
  d=$(datos respaldo); escena respaldo "$d" 62 ROCOLA_OS=cadena_nueva,medida_nueva,calidad-prueba,prueba-andamio ROCOLA_CN_FALLA=armar
  o=$W/respaldo; b="$d/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" 2>/dev/null | grep 'RESPALDO' | sed 's/^/   bitacora: /' | cut -c1-260
  trozos respaldo
  si "respaldo: sale con 0" test "$(cat $o/salio)" = 0
  si "respaldo: las cuatro por el respaldo minimo, con el fallo apuntado en rocola_error.txt" bash -c "[ \$(grep -F '[cadena_nueva]' '$b' | grep -c 'RESPALDO MINIMO (fallo al armar') = 4 ] && grep -q 'armar la cadena nueva' '$d/rocola_error.txt'"
  si "respaldo: a su nivel, el disco y la fuerte a -18 LUFS a 0,5 LU ($(val respaldo disco 2) y $(val respaldo fuerte 2)), sin pasar -1 dBTP ($(val respaldo media1 3), $(val respaldo fuerte 3))" py "abs($(val respaldo disco 2) + 18) <= 0.5 and abs($(val respaldo fuerte 2) + 18) <= 0.5 and max($(val respaldo media1 3), $(val respaldo media2 3), $(val respaldo fuerte 3)) <= -0.7"
  si "respaldo: vivo.txt lo cuenta" bash -c "grep -q 'respaldos=[1-9]' '$o/vivo.txt'"
fi
if [[ " $partes " == *" opciones "* ]]; then
  echo "== opciones (a7: agudos_mp3 con el corte fijo y fuera de XP; a8: de noche desde el arranque)"
  enc -i "$M/corto2.wav" -c:a libmp3lame -b:a 128k "$M/corto2_128.mp3"
  d=$(datos opciones); cp "$M/corto2_128.mp3" "$d/musica/Grupo Fuerte/Disco Fuerte/01 fuerte.mp3"
  h=$(date +%-H); printf 'noche=1\r\nnoche_desde=%d\r\nnoche_hasta=%d\r\nnoche_pct=80\r\nnoche_graves=0\r\nnoche_corte=0\r\nnoche_madrugada=0\r\n' "$h" $(( (h + 3) % 24 )) > "$d/rocola_config.txt"
  printf 'agudos_mp3=1\nnoche_desde_min=0\n' >> "$d/rocola_os.txt"
  escena opciones "$d" 62 ROCOLA_OS=cadena_nueva,medida_nueva,calidad-prueba,prueba-andamio
  o=$W/opciones; b="$d/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" 2>/dev/null | grep ': ganancia ' | sed 's/^/   bitacora: /' | cut -c1-300; grep '^cadena_nueva' "$o/vivo.txt" 2>/dev/null | sed 's/^/   vivo: /'
  i=$(python3 "$G/analiza.py" inicio "$o/sonado.raw" | sed -n 's/.* segundo=\([^ ]*\).*/\1/p')   # (28-11-2026: el que mira el formato, S32_LE por la salida nueva)
  t() { python3 -c "print('%.4f' % ($i + $1))"; }
  { echo "inicio $i"; echo "disco $(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 0.5)" -t 23)"; echo "fuerte $(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 24.5)" -t 11)"; } > "$o/trozos.txt"; sed 's/^/   /' "$o/trozos.txt"
  ndb=$(python3 -c "import math; print('%.2f' % (10 * math.log2(0.8)))")
  si "opciones: sale con 0" test "$(cat $o/salio)" = 0
  si "opciones (a8): de noche desde el arranque, el volumen que publica el reloj ($(num "$o/vivo.txt" noche)) y lo que sono: el disco y la fuerte a -18 ${ndb} dB ($(val opciones disco 2) y $(val opciones fuerte 2) LUFS)" py "abs($(num "$o/vivo.txt" noche) - 0.6905) < 0.002 and abs($(val opciones disco 2) - (-18 + $ndb)) <= 0.5 and abs($(val opciones fuerte 2) - (-18 + $ndb)) <= 0.5"
  si "opciones (a7): la fuerte (LAME 128, corte medido de unos 17 kHz) con el DSEE de corte fijo (vivo.txt: dsee=$(num "$o/vivo.txt" dsee) dsee_corte=$(num "$o/vivo.txt" dsee_corte))" bash -c "grep -F '[cadena_nueva]' '$b' | grep -F '] A 01 fuerte.mp3: ' | grep -q 'DSEE con el corte fijo de 1[67][0-9][0-9][0-9] Hz' && grep -q ' dsee=1 dsee_corte=1[67][0-9][0-9][0-9]' '$o/vivo.txt'"
  si "opciones: ningun fallo de la cadena nueva en rocola_error.txt" bash -c "! grep -q 'Rocola OS: cadena_nueva\|Rocola OS: medida_nueva' '$d/rocola_error.txt' 2>/dev/null"
fi

# ================================================================ LAS MEJORAS DEL 28-11-2026 (P3, P6, P9, P10; CADENA_NUEVA_A.md «Las mejoras»)
mj() { timeout 600 "${RX[@]}" --prueba-mejoras-cadena "$@" 2>&1 | grep -v '^Pantalla: '; }   # (con tope: un programa sin la orden abre la rocola entera)
MJ=$W/mejoras; mkdir -p "$MJ"; python3 "$G/mejoras.py" "$MJ" > /dev/null || exit 1
tag() { local o="${@: -1}"; enc "${@:1:$#-1}" -metadata title="Cielito Lindo" -metadata artist="Pedro Prueba" -id3v2_version 3 "$o"; }
tag -i "$MJ/cielito.wav" -c:a libmp3lame -b:a 128k -cutoff 15000 "$MJ/peor.mp3"
tag -i "$MJ/cielito.wav" -c:a libmp3lame -b:a 320k "$MJ/mejor.mp3"
tag -i "$MJ/remaster.wav" -c:a libmp3lame -b:a 320k "$MJ/remaster.mp3"
tag -i "$MJ/otra.wav" -c:a libmp3lame -b:a 320k "$MJ/otra.mp3"
tag -i "$MJ/larga.wav" -c:a libmp3lame -b:a 320k "$MJ/larga.mp3"
enc -i "$MJ/cielito.wav" -c:a libmp3lame -b:a 320k -metadata title="Cielito Lindo (En vivo)" -metadata artist="Pedro Prueba" -id3v2_version 3 "$MJ/envivo.mp3"
# ---------------------------------------------------------------- a441 (P6, cuentas)
if [[ " $partes " == *" a441 "* ]]; then
  echo "== a441 (P6: todo a 44,1 kHz al entrar con el sinc de la rocola: lo que deja de un tono, imagenes, el disco continuo, la medida)"
  mj a441 "$MJ/t22.wav" "$MJ/t48.wav" "$M/mpeg2.mp3" > "$W/a441.txt"; sed 's/^/   /' "$W/a441.txt"
  l=$(lin "$W/a441.txt" A441 tono22)
  si "a441: una de 22,05 kHz trabaja a 44,1 en la cadena (la primera pieza: receta $(de "$l" receta_tasa) Hz) y da sus cuadros exactos ($(de "$l" cuadros)/$(de "$l" esperados))" py "'$(de "$l" tasa_cadena)' == '44100' and '$(de "$l" receta_tasa)' == '44100' and $(de "$l" piezas) == 1 and abs($(de "$l" cuadros) - $(de "$l" esperados)) <= 1"
  si "a441: el tono de 9 kHz pasa entero con el sinc ($(de "$l" tono9k_db) dB; la interpolacion lineal, $(de "$l" lineal9k_db)) y sin imagen en 13 kHz ($(de "$l" imagen_db) dB; lineal $(de "$l" imagen_lineal_db))" py "abs($(de "$l" tono9k_db)) <= 0.1 and $(de "$l" lineal9k_db) <= -1.0 and $(de "$l" imagen_db) <= -80 and $(de "$l" imagen_lineal_db) > -40"
  l=$(lin "$W/a441.txt" A441 tono48)
  si "a441: una de 48 kHz: el de 1 kHz entero ($(de "$l" tono1k_db) dB) y lo de 23 kHz se va sin doblarse a 21,1 kHz ($(de "$l" alias23k_db) dB)" py "'$(de "$l" receta_tasa)' == '44100' and abs($(de "$l" tono1k_db)) <= 0.05 and $(de "$l" alias23k_db) <= -80"
  si "a441: una de 44,1 kHz va tal cual (sin pieza)" bash -c "grep -q 'A441 tal44 sin_pieza=1' '$W/a441.txt'"
  l=$(lin "$W/a441.txt" A441 disco)
  si "a441: el disco continuo partido en dos sale como una sola conversion ($(de "$l" err_db) dB; sin seguirse, $(de "$l" err_sin_seguir_db))" py "$(de "$l" err_db) <= -120 and $(de "$l" err_sin_seguir_db) > -60 and $(de "$l" cuadros) == $(de "$l" una_sola)"
  l=$(lin "$W/a441.txt" A441 medida)
  si "a441: la medida de un MP3 de 22,05 kHz se hace a 44,1 ($(de "$l" tasa_medida) Hz)" py "'$(de "$l" tasa_medida)' == '44100'"
fi
# ---------------------------------------------------------------- nochepareja (P9, cuentas)
if [[ " $partes " == *" nochepareja "* ]]; then
  echo "== nochepareja (P9: lo que baja de noche cada cancion con 8 dB de graves y el corte de 80 Hz enteros; la compensacion, la mitad frente a la tipica)"
  mj nochepareja "$M/aplastada.wav" "$M/bolero.wav" "$M/medio.wav" > "$W/nochepareja.txt"; sed 's/^/   /' "$W/nochepareja.txt" | cut -c1-260
  l=$(lin "$W/nochepareja.txt" NOCHEPAREJA resumen); a=$(lin "$W/nochepareja.txt" NOCHEPAREJA archivo=aplastada.wav); b=$(lin "$W/nochepareja.txt" NOCHEPAREJA archivo=bolero.wav)
  si "nochepareja: sin compensar, la aplastada baja $(de "$a" baja_sin) LU y el bolero $(de "$b" baja_sin) (entre las tres $(de "$l" dif_sin) LU)" py "$(de "$l" dif_sin) >= 1.5"
  # (28-11-2026) con el paso alto de 20 Hz de P11 la aplastada (mono y con mucho bajo de 20 Hz) cambia de espectro y la compensacion deja algo mas
  # que la mitad (1,47 LU frente a 1,22): se acepta hasta la mitad + 0,3 LU, siempre menos que sin compensar
  si "nochepareja: con la compensacion la diferencia queda en la mitad o poco mas ($(de "$l" dif_con) LU frente a $(de "$l" dif_sin))" py "$(de "$l" dif_con) <= 0.5 * $(de "$l" dif_sin) + 0.3 and $(de "$l" dif_con) < $(de "$l" dif_sin)"
  si "nochepareja: la que tiene mucho grave sube ($(de "$a" comp8_db) dB) y la que tiene poco baja ($(de "$b" comp8_db)); nunca mas de 3 dB" py "$(de "$a" comp8_db) > 0.2 and $(de "$b" comp8_db) < -0.1 and abs($(de "$a" comp8_db)) <= 3"
  si "nochepareja: de dia sale bit a bit como sin ella; a media noche, menos compensacion que con la noche entera (la misma rampa)" py "'$(de "$l" dia_igual)' == '1' and '$(de "$l" rampa)' == '1'"
fi
# ---------------------------------------------------------------- copias (P3, cuentas)
if [[ " $partes " == *" copias "* ]]; then
  echo "== copias (P3: nombre, duracion, forma del volumen y tono; la mejor, claramente)"
  mj copias "$MJ/peor.mp3|x|y" "$MJ/mejor.mp3|x|y" "$MJ/remaster.mp3|x|y" "$MJ/otra.mp3|x|y" "$MJ/larga.mp3|x|y" "$MJ/envivo.mp3|x|y" > "$W/copias.txt"; sed 's/^/   /' "$W/copias.txt" | cut -c1-300
  p() { grep "^COPIAS par=$1 " "$W/copias.txt" | head -1; }
  si "copias: por la etiqueta, las cinco con el mismo nombre y la «(En vivo)» aparte" bash -c "[ \$(grep '^COPIAS archivo=' '$W/copias.txt' | grep -c 'clave=cielito_lindo||pedro_prueba ') = 5 ] && grep '^COPIAS archivo=envivo.mp3' '$W/copias.txt' | grep -q 'clave=cielito_lindo|vivo|pedro_prueba'"
  l=$(p peor-mejor); si "copias: la de 128 kbps y la de 320, la misma grabacion (forma r $(de "$l" r), tono $(de "$l" espectro_db) dB) y suena la de 320 (sus agudos)" py "$(de "$l" estado) == 1 and $(de "$l" mejor) == 2 and $(de "$l" r) >= 0.95 and $(de "$l" espectro_db) <= 1.5"
  l=$(p peor-remaster); si "copias: el remasterizado con otro tono no es la misma ($(de "$l" espectro_db) dB)" py "$(de "$l" estado) == -1 and $(de "$l" espectro_db) > 1.5"
  l=$(p peor-otra); si "copias: otra grabacion (otras frases): otra forma (r $(de "$l" r))" py "$(de "$l" estado) == -1 and $(de "$l" r) < 0.95"
  l=$(p peor-larga); si "copias: la que dura 1,5 s mas no es la misma ($(de "$l" dif_seg) s)" py "$(de "$l" estado) == -1 and $(de "$l" dif_seg) > 0.5"
  l=$(p mejor-envivo); si "copias: la misma musica con otro nombre (en vivo) no se junta por nombre" py "$(de "$l" mismo_nombre) == 0"
fi

# ---------------------------------------------------------------- las escenas de las mejoras
# escena3 NOMBRE DATOS SEGUNDOS «T1:ORDENES» «T2:ORDENES»... -- [VAR=valor...]: cuatro monedas y lo pedido a cada segundo (con «\n» entre
# ordenes); la foto de vivo.txt 2 s antes del cierre
escena3() {
  local n="$1" d="$2" seg="$3"; shift 3
  local o="$W/$n"; mkdir -p "$o/run/rocola-xp/spotify"; local cmds=()
  while [ $# -gt 0 ] && [ "$1" != "--" ]; do cmds+=("$1"); shift; done; [ "${1:-}" = "--" ] && shift
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" > "$o/alsa.conf"
  ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="7:67,7.5:67,8:67,8.5:67" ROCOLA_CAPTURA_SALE=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
      "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$! t=0 c
  for c in "${cmds[@]}"; do local cuando=${c%%:*}; sleep $((cuando - t)); t=$cuando; printf "${c#*:}" > "$o/pxp.tmp"; mv "$o/pxp.tmp" "$o/run/rocola-xp/spotify/prueba-xp"; done   # (de un golpe: el latido no lo lee a medias)
  sleep $((seg - 2 - t)); cp "$o/run/rocola-os-prueba-vivo.txt" "$o/vivo.txt" 2>/dev/null
  sleep 2; kill -TERM $p 2>/dev/null
  ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
  wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
}
# (estas escenas necesitan la biblioteca medida ANTES de sonar, sin esperar 20 s de rocola libre: medida_solo_callada=0; «solo libre» lo prueba `repaso`)
datos3() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d/musica"; cp "$DATOS0/rocola_teclas.txt" "$d/"; printf 'noche=0\r\n' > "$d/rocola_config.txt"; printf 'medida_solo_callada=0\n' > "$d/rocola_os.txt"; echo "$d"; }
LOS="ROCOLA_OS=cadena_nueva,medida_nueva,copias,calidad-prueba,prueba-andamio"
if [[ " $partes " == *" a441e "* ]]; then
  echo "== a441e (P6: la rocola de verdad con una de 22,05 kHz partida en dos pistas de un disco y una de 48 kHz: todo sale a 44,1)"
  enc -i "$M/corto.mp3" -ar 22050 -c:a libmp3lame -b:a 64k "$MJ/d22a.mp3"; enc -i "$M/corto1b.mp3" -ar 22050 -c:a libmp3lame -b:a 64k "$MJ/d22b.mp3"
  enc -i "$M/corto2.wav" -ar 48000 -c:a libmp3lame -b:a 192k "$MJ/f48.mp3"
  d=$(datos3 a441e); mkdir -p "$d/musica/Grupo 22/Disco 22" "$d/musica/Grupo 48/Disco 48"
  cp "$MJ/d22a.mp3" "$d/musica/Grupo 22/Disco 22/01 a22.mp3"; cp "$MJ/d22b.mp3" "$d/musica/Grupo 22/Disco 22/02 b22.mp3"; cp "$MJ/f48.mp3" "$d/musica/Grupo 48/Disco 48/01 f48.mp3"
  escena3 a441e "$d" 58 '16:pon Disco 22/01 a22.mp3\npon Disco 22/02 b22.mp3\npon Disco 48/01 f48.mp3\n' -- $LOS
  o=$W/a441e; b="$d/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" 2>/dev/null | grep ': ganancia ' | sed 's/^/   bitacora: /' | cut -c1-300; grep -o 'ARRANCA.*rate=[0-9]*' "$o/registro.txt" | sed 's/^/   registro: /' | cut -c1-120
  si "a441e: sale con 0" test "$(cat $o/salio)" = 0
  si "a441e: las tres sonaron por la cadena nueva convertidas al entrar (22050 y 48000 a 44,1 kHz)" bash -c "[ \$(grep -F '[cadena_nueva]' '$b' | grep ': ganancia ' | grep -c 'a 44,1 kHz desde 22050 Hz') = 2 ] && grep -F '[cadena_nueva]' '$b' | grep ': ganancia ' | grep -q 'a 44,1 kHz desde 48000 Hz'"
  si "a441e: la tarjeta solo se abrio a 44 100 Hz (nunca a 22 050 ni a 48 000)" bash -c "grep -q 'rate=44100' '$o/registro.txt' && ! grep -q 'rate=22050\|rate=48000' '$o/registro.txt'"
  si "a441e: las dos del disco de 22,05 kHz y la de 48 kHz, sin cerrar la salida entre ellas (un solo ARRANCA)" bash -c "[ \$(grep -c 'ARRANCA' '$o/registro.txt') = 1 ]"
fi
if [[ " $partes " == *" noche2 "* ]]; then
  echo "== noche2 (P9: de noche desde el arranque, una cumbia aplastada y un bolero: lo que baja cada una frente a su nivel de dia)"
  enc -i "$M/aplastada.wav" -c:a libmp3lame -b:a 192k "$MJ/aplastada.mp3"; enc -i "$M/bolero.wav" -c:a libmp3lame -b:a 192k "$MJ/bolero.mp3"
  d=$(datos3 noche2); mkdir -p "$d/musica/Grupo Cumbia/Cumbias" "$d/musica/Trio/Boleros" "$d/musica/Grupo Prueba/Disco Prueba"
  cp "$MJ/aplastada.mp3" "$d/musica/Grupo Cumbia/Cumbias/01 aplastada.mp3"; cp "$MJ/bolero.mp3" "$d/musica/Trio/Boleros/01 bolero.mp3"; cp "$M/corto.mp3" "$d/musica/Grupo Prueba/Disco Prueba/01 media.mp3"
  h=$(date +%-H); printf 'noche=1\r\nnoche_desde=%d\r\nnoche_hasta=%d\r\nnoche_pct=80\r\nnoche_graves=8\r\nnoche_corte=80\r\nnoche_madrugada=0\r\n' "$h" $(( (h + 3) % 24 )) > "$d/rocola_config.txt"
  printf 'noche_desde_min=0\n' >> "$d/rocola_os.txt"
  escena3 noche2 "$d" 64 '18:pon Cumbias/01 aplastada.mp3\npon Boleros/01 bolero.mp3\n' -- $LOS
  o=$W/noche2; b="$d/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" 2>/dev/null | grep ': ganancia ' | sed 's/^/   bitacora: /' | cut -c1-340
  i=$(python3 "$G/analiza.py" inicio "$o/sonado.raw" | sed -n 's/.* segundo=\([^ ]*\).*/\1/p'); t() { python3 -c "print('%.4f' % ($i + $1))"; }
  la=$(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 0.5)" -t 19); lb=$(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 20.5)" -t 19)
  dia() { grep -F '[cadena_nueva]' "$b" | grep -F "] A 01 $1.mp3: ganancia" | tail -1 | sed -n 's/.*: ganancia \([-+0-9.]*\) dB (medida \([-0-9.]*\) LUFS.*/\1 \2/p' | awk '{printf "%.2f", $1 + $2}'; }
  da=$(dia aplastada); db=$(dia bolero); echo "   aplastada: de dia $da LUFS, de noche ${la% *}; bolero: de dia $db, de noche ${lb% *}"
  si "noche2: sale con 0" test "$(cat $o/salio)" = 0
  si "noche2: las dos con su compensacion de noche (la bitacora: «noche pareja»)" bash -c "[ \$(grep -F '[cadena_nueva]' '$b' | grep ': ganancia ' | grep -c 'noche pareja') = 2 ]"
  si "noche2: de noche bajan casi lo mismo: la aplastada $(python3 -c "print('%.2f' % (${la% *} - (${da:-0})))") LU y el bolero $(python3 -c "print('%.2f' % (${lb% *} - (${db:-0})))") (sin la compensacion, unos 2,5 LU de diferencia)" py "abs((${la% *} - (${da:-0})) - (${lb% *} - (${db:-0}))) <= 1.6 and (${la% *} - (${da:-0})) < -3.0 and (${lb% *} - (${db:-0})) < -3.0"
fi
if [[ " $partes " == *" espera "* ]]; then
  echo "== espera (P10: con la rocola callada, una nunca medida espera su medida hasta 2,5 s; sin el repaso de fondo para que no este medida)"
  d=$(datos3 espera); mkdir -p "$d/musica/Grupo Fuerte/Disco Fuerte" "$d/musica/Grupo Prueba/Disco Prueba"; cp "$M/corto2.mp3" "$d/musica/Grupo Fuerte/Disco Fuerte/01 fuerte.mp3"; cp "$M/corto.mp3" "$d/musica/Grupo Prueba/Disco Prueba/01 media.mp3"
  d2=$(datos3 espera0); cp -r "$d/musica" "$d2/"
  escena3 espera "$d" 34 '16:pon Disco Fuerte/01 fuerte.mp3\n' -- $LOS ROCOLA_CN_SIN_REPASO=1
  escena3 espera0 "$d2" 34 '16:pon Disco Fuerte/01 fuerte.mp3\n' -- $LOS ROCOLA_CN_SIN_REPASO=1 ROCOLA_CN_ESPERA_MS=1
  b="$d/rocola_os_bitacora.txt"; b2="$d2/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" "$b2" 2>/dev/null | grep 'espera la medida\|: ganancia ' | sed 's/^/   bitacora: /' | cut -c1-300
  i=$(python3 "$G/analiza.py" inicio "$W/espera/sonado.raw" | sed -n 's/.* segundo=\([^ ]*\).*/\1/p'); t() { python3 -c "print('%.4f' % ($i + $1))"; }
  lf=$(ebur "$W/espera/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 0.5)" -t 11)
  si "espera: sale con 0 (las dos)" bash -c "[ \$(cat $W/espera/salio) = 0 ] && [ \$(cat $W/espera0/salio) = 0 ]"
  si "espera: espero su medida (lista antes de 2,5 s) y empezo con su ganancia medida, no con la estimacion" bash -c "grep -F '[cadena_nueva]' '$b' | grep -q 'espera la medida de 01 fuerte.mp3 con la rocola callada: [0-9]* ms (lista' && grep -F '[cadena_nueva]' '$b' | grep -F '] A 01 fuerte.mp3: ganancia' | grep -q '(medida ' && ! grep -F '[cadena_nueva]' '$b' | grep -F '] A 01 fuerte.mp3: ganancia' | grep -q 'sin medir'"
  si "espera: y sono a -18 LUFS (${lf% *}, ebur128 de ffmpeg)" py "abs(${lf% *} + 18) <= 0.5"
  si "espera0 (el tope en 1 ms): no da tiempo, empieza con la estimacion y lo dice" bash -c "grep -F '[cadena_nueva]' '$b2' | grep -q 'espera la medida de 01 fuerte.mp3 .*no dio tiempo' && grep -F '[cadena_nueva]' '$b2' | grep -F '] A 01 fuerte.mp3: ganancia' | grep -q 'sin medir'"
fi
if [[ " $partes " == *" copiase "* ]]; then
  echo "== copiase (P3: la rocola de verdad con dos copias de la misma grabacion: al pedir la peor suena la mejor, sin cambios a la vista, y no se repite)"
  d=$(datos3 copiase); mkdir -p "$d/musica/Pedro Prueba/Disco Viejo" "$d/musica/Varios/Lo Mejor" "$d/musica/Pedro Prueba/En Vivo" "$d/musica/Grupo Prueba/Disco Prueba"
  disco() { enc -i "$1" -c:a copy -metadata album="$2" -id3v2_version 3 "$3"; }   # (con su disco en la etiqueta: tres discos distintos)
  disco "$MJ/peor.mp3" "Disco Viejo" "$d/musica/Pedro Prueba/Disco Viejo/01 cielito.mp3"; disco "$MJ/mejor.mp3" "Lo Mejor" "$d/musica/Varios/Lo Mejor/07 cielito.mp3"
  disco "$MJ/envivo.mp3" "En Vivo" "$d/musica/Pedro Prueba/En Vivo/03 cielito.mp3"
  cp "$M/corto.mp3" "$d/musica/Grupo Prueba/Disco Prueba/01 media.mp3"
  escena3 copiase "$d" 46 '28:pon Disco Viejo/01 cielito.mp3\npon Lo Mejor/07 cielito.mp3\npon En Vivo/03 cielito.mp3\n' '31:mira\n' -- $LOS
  o=$W/copiase; b="$d/rocola_os_bitacora.txt"; lg="$o/run/rocola-xp/spotify/prueba-xp.log"
  grep -F '[copias]' "$b" 2>/dev/null | sed 's/^/   bitacora: /' | cut -c1-260; grep -F '[cadena_nueva]' "$b" 2>/dev/null | grep ': ganancia ' | sed 's/^/   bitacora: /' | cut -c1-260
  sed 's/^/   prueba-xp: /' "$lg" 2>/dev/null | cut -c1-260; grep '^copias' "$o/vivo.txt" 2>/dev/null | sed 's/^/   vivo: /'
  i=$(python3 "$G/analiza.py" inicio "$o/sonado.raw" | sed -n 's/.* segundo=\([^ ]*\).*/\1/p')
  agudos=$(python3 - "$o/sonado.raw" "${i:-0}" <<'EOP'
import sys, numpy as np
import os
r = os.path.join(os.path.dirname(sys.argv[1]), 'registro.txt'); s32 = os.path.exists(r) and 'fmt=10 ' in open(r, errors='replace').read()
x = (np.fromfile(sys.argv[1], dtype='<i4').astype(np.float64) / 2147483648.0 if s32 else np.fromfile(sys.argv[1], dtype='<i2').astype(np.float64) / 32768.0).reshape(-1, 2)[:, 0]
a = int((float(sys.argv[2]) + 1.0) * 44100); y = x[a:a + 8 * 44100]
if len(y) < 44100: print("-200"); sys.exit()
P = np.abs(np.fft.rfft(y * np.hanning(len(y)))) ** 2; f = np.fft.rfftfreq(len(y), 1 / 44100)
print("%.1f" % (10 * np.log10(P[(f > 16500) & (f < 19000)].mean() / P[(f > 4000) & (f < 8000)].mean())))
EOP
)
  echo "   agudos de 16,5 a 19 kHz frente a los de 4 a 8 kHz en lo que sono: $agudos dB"
  si "copiase: sale con 0" test "$(cat $o/salio)" = 0
  si "copiase: las dos copias son la misma grabacion y la de 320 es la mejor (vivo.txt: mismas=1 con_mejor=1); la «(En vivo)» aparte" bash -c "grep -q '^copias .* mismas=1 con_mejor=1' '$o/vivo.txt'"
  si "copiase: al pedir la peor sono la mejor, con su propia ganancia medida (la bitacora)" bash -c "grep -F '[copias]' '$b' | grep -q 'suena la mejor copia: 01 cielito.mp3 -> .*Lo Mejor/07 cielito.mp3' && grep -F '[cadena_nueva]' '$b' | grep -F '] A 01 cielito.mp3 (desde la mejor copia: ' | grep -q ': ganancia .*(medida '"
  si "copiase: lo que sono trae los agudos de la de 320 ($agudos dB de 16,5 a 19 kHz; la de 128 corta en 15 kHz)" py "$agudos > -45"
  si "copiase: sin cambios a la vista: lo que suena es la que se pidio (su ruta, su disco)" bash -c "grep '^mira ' '$lg' | grep -q 'Disco Viejo/01 cielito.mp3 | Cielito Lindo | Pedro Prueba | Disco Viejo'"
  si "copiase: la otra copia no entra detras (la misma grabacion: no se repite, no se cobra) y la «(En vivo)» si" bash -c "python3 '$G/creditos.py' '$lg' && grep -F '[copias]' '$b' | grep -q 'no entra'"
  si "copiase: rocola_copias.txt con los cuatro archivos y la forma de los que tienen pareja de nombre (12 campos, solo la ruta y numeros)" bash -c "[ \$(grep -vc '^ROCOLA-COPIAS' '$d/rocola_copias.txt') -ge 4 ] && awk -F'\t' 'NR>1 && NF != 12 {bad=1} END {exit bad}' '$d/rocola_copias.txt' && grep 'Lo Mejor/07' '$d/rocola_copias.txt' | tail -1 | cut -f12 | grep -q ';'"
  si "copiase: ningun fallo de las copias ni de la cadena nueva en rocola_error.txt" bash -c "! grep -q 'Rocola OS: copias\|Rocola OS: cadena_nueva\|Rocola OS: medida_nueva' '$d/rocola_error.txt' 2>/dev/null"
fi

if [[ " $partes " == *" estimada "* ]]; then
  echo "== estimada (4-12-2026, encargo N: la estimacion de las canciones sin medir aprende de la biblioteca; tablas inventadas)"
  cn estimada > "$W/estimada.txt"; sed 's/^/   /' "$W/estimada.txt"
  si "estimada: las comprobaciones de la orden ($(grep -c '^BIEN' "$W/estimada.txt") bien)" py "$(grep -c '^MAL' "$W/estimada.txt") == 0 and $(grep -c '^BIEN' "$W/estimada.txt") >= 20"
fi
if [[ " $partes " == *" estimadae "* ]]; then
  echo "== estimadae (la rocola de verdad: con 60 canciones medidas en la tabla, una sin medir y sin nada de XP suena con la ganancia aprendida, no con -10 dB)"
  d=$(datos3 estimadae); mkdir -p "$d/musica/Grupo Fuerte/Disco Fuerte" "$d/musica/Grupo Prueba/Disco Prueba"; cp "$M/corto2.mp3" "$d/musica/Grupo Fuerte/Disco Fuerte/01 fuerte.mp3"; cp "$M/corto.mp3" "$d/musica/Grupo Prueba/Disco Prueba/01 media.mp3"
  # 60 canciones tuyas medidas (inventadas, sus archivos no existen): -16 LUFS y -3 dBTP, de ganancia -2 dB con -18 y -1
  python3 - "$d/rocola_medida_nueva.txt" <<'EOP'
import sys
f = open(sys.argv[1], "w"); f.write("ROCOLA-MEDIDA-NUEVA v1\n")
for i in range(60):
    f.write("\t".join(["A", "/inventada/cancion%02d.mp3" % i, "1000", "1", "1", "1", "-", "200.00", "-16.00", "-3.00", "-3.50", "8.0", "-1", "0", "0.000000", "0.000000", "0", "-", "1700000000"]) + "\n")
EOP
  escena3 estimadae "$d" 34 '16:pon Disco Fuerte/01 fuerte.mp3\n' -- $LOS ROCOLA_CN_SIN_REPASO=1 ROCOLA_CN_ESPERA_MS=1
  b="$d/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" 2>/dev/null | grep 'espera la medida\|: ganancia ' | sed 's/^/   bitacora: /' | cut -c1-300
  si "estimadae: sale con 0" test "$(cat $W/estimadae/salio)" = 0
  si "estimadae: la sin medir sono con lo aprendido: «sin medir: aprendido de 60 medidas (percentil 10 de sus ganancias): -2.0 dB»" bash -c "grep -F '[cadena_nueva]' '$b' | grep -F '] A 01 fuerte.mp3: ganancia' | grep -q 'sin medir: aprendido de 60 medidas (percentil 10 de sus ganancias): -2.0 dB'"
  si "estimadae: y su ganancia fue -2,0 dB (la bitacora), no -10" bash -c "grep -F '[cadena_nueva]' '$b' | grep -F '] A 01 fuerte.mp3: ganancia' | grep -q ': ganancia -2.0 dB'"
fi

if [[ " $partes " == *" repaso "* ]]; then
  echo "== repaso («Medir tu música solo con la rocola libre»: con la musica sonando el repaso no avanza y la cola SI se mide; apagado, el repaso corre con musica)"
  enc -stream_loop 5 -i "$M/disco.wav" -t 125 -c:a libmp3lame -b:a 128k -metadata title="Larga" "$MJ/larga125.mp3"
  LOSR="ROCOLA_OS=cadena_nueva,medida_nueva,medida-repaso,calidad-prueba,prueba-andamio"
  # una larga que suena, una corta en la cola (las dos se miden SIEMPRE) y cinco que nadie pidio (las del repaso), todas de contenido distinto
  armar() { local d; d=$(datos3 "$1"); mkdir -p "$d/musica/Grupo Largo/Disco Largo" "$d/musica/Grupo Otras/Disco Otras"
    cp "$MJ/larga125.mp3" "$d/musica/Grupo Largo/Disco Largo/01 larga.mp3"; cp "$M/corto.mp3" "$d/musica/Grupo Largo/Disco Largo/02 cola.mp3"
    cp "$M/fuerte.mp3" "$d/musica/Grupo Otras/Disco Otras/01 fuerte.mp3"; cp "$M/medio.mp3" "$d/musica/Grupo Otras/Disco Otras/02 medio.mp3"; cp "$M/ruido.mp3" "$d/musica/Grupo Otras/Disco Otras/03 ruido.mp3"
    cp "$M/rango.mp3" "$d/musica/Grupo Otras/Disco Otras/04 rango.mp3"; cp "$M/mpeg2.mp3" "$d/musica/Grupo Otras/Disco Otras/05 mpeg2.mp3"
    printf 'medida_solo_callada=%s\n' "$2" > "$d/rocola_os.txt"; echo "$d"; }
  # la rocola de verdad con la tarjeta de prueba y las 4 monedas de siempre, y una foto del estado vivo en cada segundo de SNAPS
  # (0:174 = un boton de volumen al prender: recien prendida y sin tocar la rocola cuenta como libre, y el repaso se llevaba la corta antes de la primera moneda)
  corre_repaso() {
    local n="$1" d="$2" seg="$3" snaps="$4" tope="$5"; local o="$W/$n"; mkdir -p "$o/run/rocola-xp/spotify"
    printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" > "$o/alsa.conf"
    ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
        ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="0:174,2:67,2.5:67,3:67,3.5:67" ROCOLA_CAPTURA_SALE=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
        $LOSR "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
    local p=$! t=0 k
    sleep 16; printf 'pon Disco Largo/01 larga.mp3\npon Disco Largo/02 cola.mp3\n' > "$o/pxp.tmp"; mv "$o/pxp.tmp" "$o/run/rocola-xp/spotify/prueba-xp"; t=16
    for k in $snaps; do sleep $((k - t)); t=$k; cp "$o/run/rocola-os-prueba-vivo.txt" "$o/vivo-$k.txt" 2>/dev/null; done
    sleep $((seg - t)); t=$seg
    # y vivo-fin: cuando ya midio las siete (con la maquina cargada tarda mas), o a los 'tope' segundos
    while cp "$o/run/rocola-os-prueba-vivo.txt" "$o/vivo-fin.txt" 2>/dev/null; [ "$(nuevas "$o/vivo-fin.txt")0" -lt 70 ] && [ $t -lt $tope ]; do sleep 3; t=$((t + 3)); done
    kill -TERM $p 2>/dev/null
    ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
    wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
  }
  nuevas() { grep -F ' nuevas=' "$1" 2>/dev/null | sed -n 's/.* nuevas=\([0-9]*\).*/\1/p' | head -1; }
  da=$(armar repasosolo 1); db=$(armar repasolibre 0)
  corre_repaso repasosolo "$da" 225 "60 110 205" 330; corre_repaso repasolibre "$db" 62 "40 60" 135   # (a los 135 s la larga sigue sonando)
  a=$W/repasosolo; b=$W/repasolibre
  for k in 60 110 205; do echo "   solo callada, a los $k s: nuevas=$(nuevas "$a/vivo-$k.txt") $(grep -o 'repaso_faltan=[0-9-]* [^ ]* solo_callada=[01]' "$a/vivo-$k.txt" 2>/dev/null)"; done
  for k in 40 60; do echo "   sin el mando, a los $k s: nuevas=$(nuevas "$b/vivo-$k.txt") $(grep -o 'repaso_faltan=[0-9-]* [^ ]* solo_callada=[01]' "$b/vivo-$k.txt" 2>/dev/null)"; done
  grep -F '[medida_nueva]' "$da/rocola_os_bitacora.txt" 2>/dev/null | grep -i 'medida al entrar a la cola' | sed 's/^/   bitacora (solo callada): /' | cut -c1-200
  si "repaso: las dos salen con 0 (con SIGTERM)" bash -c "[ \$(cat $a/salio) = 0 ] && [ \$(cat $b/salio) = 0 ]"
  si "repaso (sin el mando, como hoy): con la musica sonando el repaso midio las cinco que nadie pidio y la cola las dos pedidas (nuevas=$(nuevas "$b/vivo-fin.txt"), 7)" test "$(nuevas "$b/vivo-fin.txt")" -ge 7
  si "repaso (con el mando): con la larga sonando (a los 110 s: pasaron mas de 60 s de la ultima tecla, la de los 3,5 s, el repaso SOLO esta frenado por la musica) no midio ninguna de las cinco: nuevas=$(nuevas "$a/vivo-110.txt") (solo las dos de la cola)" test "$(nuevas "$a/vivo-110.txt")" = 2
  # (la larga y la corta que espera las pide la cola: cada una deja su renglon. Que la larga empiece ya medida o con la estimacion depende de lo rapida que
  # vaya la maquina: basta que quede medida mientras suena. Que fue con la musica lo dice nuevas=2)
  si "repaso (con el mando): la cola SI se midio con la musica sonando: la que suena y la corta que espera, «medida al entrar a la cola» en la bitacora" bash -c "[ \$(grep -F '[medida_nueva]' '$da/rocola_os_bitacora.txt' | grep -c 'medida al entrar a la cola en [0-9]* ms: 01 larga.mp3') = 1 ] && [ \$(grep -F '[medida_nueva]' '$da/rocola_os_bitacora.txt' | grep -c 'medida al entrar a la cola en [0-9]* ms: 02 cola.mp3') = 1 ]"
  si "repaso (con el mando): sigue en 2 a los 60 s" test "$(nuevas "$a/vivo-60.txt")" = 2
  si "repaso (con el mando): cuando acaba la musica y queda callada el repaso corre y mide las cinco (nuevas=$(nuevas "$a/vivo-fin.txt"))" test "$(nuevas "$a/vivo-fin.txt")" -ge 7
  si "repaso: ningun fallo de la medida ni de la cadena en rocola_error.txt (las dos)" bash -c "! grep -q 'Rocola OS: cadena_nueva\|Rocola OS: medida_nueva\|Rocola OS: medida-repaso' '$da/rocola_error.txt' '$db/rocola_error.txt' 2>/dev/null"
fi

echo
if [ $mal = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; exit 1; fi
