#!/bin/bash
# LA PRUEBA DE «EL MP3 AL MAXIMO» (la medida nueva ampliada: P1 cuadros rotos, P2 la ficha, P4 des-enfasis, P5 mono, P10 la estimacion, P11 la
# clave del contenido, el paso alto de 20 Hz y el pico real 8x; el repaso de fondo mas deprisa con la rocola libre. CADENA_NUEVA_A.md,
# «El MP3 al maximo»; RocolaOs/RocolaOs.Medida*.cs). Senales INVENTADAS (senales.py) y MP3 armados aqui (mp3danos.py: LAME por ctypes con su
# CRC, su enfasis y su etiqueta; ffmpeg para shine y MPEG-2/2.5); cuadros rotos como exp/e1 de la investigacion. Nada se oyo: son cuentas.
#   bash mp3.sh PROGRAMA [partes...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   partes (de fabrica todas): sanos danos ganancia suena enfasis mono sub estima clave silencios estimab tapa filtros picoreal costo escena callada
#   W (/root/rocola-trabajo/fase11/mp3max/prueba; se rehace), DATOS0 (/root/rocola-trabajo/port/ventanas/datos0, se copia)
# Con el programa de ANTES (sin la medida ampliada) fallan: la orden --prueba-medida-mp3 no existe, «ganancia» deja las danadas de 3 a 18 dB
# mas bajas y la escena no tiene fichas ni tapa (la danada suena baja).
# Cada comprobacion: BIEN o MAL en una linea; al final «TODO BIEN (N comprobaciones)» o cuantas MAL (y sale con 1).
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
export ROCOLA_VENTANA_UNICA=1   # (sobra desde que Ctrl+F3 abre siempre la ventana unica; inofensivo)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: mp3.sh PROGRAMA [partes]}"; shift
partes="${*:-sanos danos ganancia suena enfasis mono sub estima clave silencios estimab tapa filtros picoreal costo escena callada}"
W=${W:-/root/rocola-trabajo/fase11/mp3max/prueba}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
py() { python3 -c "import sys; sys.exit(0 if ($1) else 1)" 2>/dev/null; }
lin() { grep "^$2 $3 " "$1" | head -1; }                          # lin ARCHIVO PARTE NOMBRE
de() { echo "$1" | sed -n "s/.* $2=\([^ ]*\).*/\1/p"; }            # de LINEA CLAVE
num() { sed -n "s/.* $2=\([^ ]*\).*/\1/p" "$1" | head -1; }
v() { local x; x=$(de "$1" "$2"); echo "${x:-nan}"; }               # (para py: nan si falta)
mp() { [ "$ORDEN" = 1 ] || return 0; timeout 900 "${RX[@]}" --prueba-medida-mp3 "$@" 2>&1 | grep -v '^Pantalla: '; }
cn() { "${RX[@]}" --prueba-cadena-nueva "$@" 2>&1 | grep -v '^Pantalla: '; }
# (28-11-2026) lo que sono por la salida nueva (la unica) llega en S32_LE (fmt=10 en el registro de la tarjeta con reloj): entonces s16le -> s32le
ebur() { local a=("${@:2}"); if grep -q 'fmt=10 ' "$(dirname "$1")/registro.txt" 2>/dev/null; then a=("${a[@]/s16le/s32le}"); fi
  ffmpeg -nostats -hide_banner "${a[@]}" -i "$1" -af ebur128=peak=true -f null - 2>&1 | awk '/Integrated loudness:/{f=1} f && /I:/{i=$2} /True peak:/{g=1} g && /Peak:/{p=$2} END{print i, p}'; }
export ROCOLA_PANTALLA=fuera:64x64
# (un programa sin la orden --prueba-medida-mp3, el de antes, la ignora y abre la rocola: se mira una vez con tope de 60 s)
ORDEN=1; timeout 60 "${RX[@]}" --prueba-medida-mp3 filtros 2>/dev/null | grep -q '^FILTROS ' || { ORDEN=0; echo "(este programa no tiene --prueba-medida-mp3: sus partes salen MAL)"; }

# ---------- las senales y los MP3
M=$W/mp3; mkdir -p "$M"
python3 "$G/senales.py" "$M" > /dev/null || exit 1
python3 -I "$G/mp3danos.py" "$M/medio.wav" "$M" > "$W/mp3danos.txt" || exit 1
sed 's/^/   /' "$W/mp3danos.txt"
SANOS="limpio limpio_crc l320 shine128 vbr lavf mpeg2 mpeg25 palmadas falso320 falso320s etiquetas rg2 enfasis mono sub"
if [[ " $partes " == *" sanos "* || " $partes " == *" danos "* || " $partes " == *" mono "* || " $partes " == *" sub "* || " $partes " == *" estima "* ]]; then
  for f in $SANOS danado_lateral danado_ganancia danado_cuadro danado_datos crc_lateral mpeg2_danado cortada; do mp ficha "$M/$f.mp3"; done > "$W/ficha.txt"
  sed 's/^/   /' "$W/ficha.txt" | cut -c1-400
fi

# ---------------------------------------------------------------- sanos: ningun falso aviso
if [[ " $partes " == *" sanos "* ]]; then
  echo "== sanos (LAME CBR, con CRC, 320 y VBR; shine; ffmpeg; MPEG-2 y 2.5; palmadas sobre casi silencio; falsos 320): ningun cuadro roto"
  for f in $SANOS; do l=$(lin "$W/ficha.txt" FICHA $f.mp3)
    si "sanos $f: ningun tramo tapado ni cuadro roto ($(de "$l" tramos) tramos, $(de "$l" malos) cuadros, CRC $(de "$l" crc_mal) mal de $(de "$l" crc_con)), no cortada" py "'$(de "$l" tramos)' == '0' and '$(de "$l" malos)' == '0' and '$(de "$l" crc_mal)' == '0' and '$(de "$l" cortada)' == '0'"
  done
  l=$(lin "$W/ficha.txt" FICHA limpio_crc.mp3); si "sanos limpio_crc: el CRC de cada cuadro se revisa ($(de "$l" crc_con) con CRC) y cuadra" py "$(v "$l" crc_con) > 500 and '$(de "$l" crc_mal)' == '0'"
  for f in limpio etiquetas rg2 l320 vbr; do l=$(lin "$W/ficha.txt" FICHA $f.mp3)
    si "sanos $f: el CRC de la musica de la etiqueta LAME cuadra ($(de "$l" crc_musica)), codificador $(de "$l" cod) $(de "$l" ajuste)" py "'$(de "$l" crc_musica)' == '1' and '$(de "$l" cod)'.startswith('LAME')"
  done
  l=$(lin "$W/ficha.txt" FICHA l320.mp3); f=$(lin "$W/ficha.txt" FICHA falso320.mp3); s=$(lin "$W/ficha.txt" FICHA falso320s.mp3)
  si "sanos: el 320 de verdad no es falso (corte $(de "$l" corte) Hz, huecos $(de "$l" huecos_pct) %)" py "'$(de "$l" falso)' == '0' and $(v "$l" corte) > 18500"
  si "sanos: el 128 inflado a 320 es falso (corte $(de "$f" corte) Hz; el de shine inflado no se ve: huecos $(de "$s" huecos_pct) % frente a $(de "$l" huecos_pct))" py "'$(de "$f" falso)' == '1' and $(v "$f" corte) < 17500"
  l=$(lin "$W/ficha.txt" FICHA shine128.mp3); m=$(lin "$W/ficha.txt" FICHA lavf.mp3)
  si "sanos shine128: sin bloques cortos, como shine (aunque ffmpeg firme $(de "$l" cod)); el LAME de ffmpeg, con ellos" py "'$(de "$l" sin_cortos)' == '1' and '$(de "$m" sin_cortos)' == '0'"
  l=$(lin "$W/ficha.txt" FICHA vbr.mp3); si "sanos vbr: VBR ($(de "$l" ajuste), $(de "$l" kbps) kbps de media)" py "'$(de "$l" vbr)' == '1' and 100 < $(v "$l" kbps) < 320"
  l=$(lin "$W/ficha.txt" FICHA mpeg2.mp3); m=$(lin "$W/ficha.txt" FICHA mpeg25.mp3)
  si "sanos: MPEG-2 ($(de "$l" version), $(de "$l" tasa) Hz) y MPEG-2.5 ($(de "$m" version), $(de "$m" tasa) Hz) revisados" py "'$(de "$l" version)' == '2' and '$(de "$l" tasa)' == '22050' and '$(de "$m" version)' == '25' and '$(de "$m" tasa)' == '11025'"
  si "sanos: la ficha cabe en un renglon de 36 campos (34 y el mapa de silencios y el zumbido) y se vuelve a leer" bash -c "! grep '^FICHA ' '$W/ficha.txt' | grep -v 'renglon_campos=36' | grep -q ."
fi

# ---------------------------------------------------------------- danos: los cuadros rotos y su sitio
if [[ " $partes " == *" danos "* ]]; then
  echo "== danos (tres cuadros rotos a 5, 10 y 15 s; el CRC; MPEG-2; una descarga cortada)"
  for f in danado_lateral danado_ganancia danado_cuadro mpeg2_danado; do l=$(lin "$W/ficha.txt" FICHA $f.mp3)
    si "danos $f: encontrados ($(de "$l" tramos) tramos, $(de "$l" malos) cuadros imposibles)" py "$(v "$l" tramos) >= 1"
  done
  for f in danado_lateral danado_ganancia danado_cuadro danado_datos; do l=$(lin "$W/ficha.txt" FICHA $f.mp3)
    si "danos $f: el CRC de la musica de la etiqueta LAME ya no cuadra ($(de "$l" crc_musica))" py "'$(de "$l" crc_musica)' == '0'"
  done
  l=$(lin "$W/ficha.txt" FICHA crc_lateral.mp3); si "danos crc_lateral: el CRC de los cuadros dice cuales ($(de "$l" crc_mal) mal) y se tapan ($(de "$l" tramos) tramos)" py "$(v "$l" crc_mal) >= 3 and $(v "$l" tramos) >= 3"
  l=$(lin "$W/ficha.txt" FICHA cortada.mp3); si "danos cortada: la descarga cortada se ve (fundido hasta la muestra $(de "$l" fin))" py "'$(de "$l" cortada)' == '1' and $(v "$l" fin) > 800000"
fi

# ---------------------------------------------------------------- ganancia: la orden de la cadena nueva (la misma con el programa de antes)
if [[ " $partes " == *" ganancia "* ]]; then
  echo "== ganancia (--prueba-cadena-nueva ganancia: medir, nivelar y medir lo que sale; las danadas como la limpia)"
  cn ganancia "$M/limpio.mp3" "$M/danado_lateral.mp3" "$M/danado_ganancia.mp3" "$M/danado_cuadro.mp3" "$M/danado_datos.mp3" > "$W/ganancia.txt"; sed 's/^/   /' "$W/ganancia.txt"
  r=$(lin "$W/ganancia.txt" GANANCIA limpio.mp3)
  for f in danado_lateral danado_ganancia danado_cuadro danado_datos; do l=$(lin "$W/ganancia.txt" GANANCIA $f.mp3)
    si "ganancia $f: suena como la limpia ($(de "$l" sale_lufs) frente a $(de "$r" sale_lufs) LUFS) y sin pasar el techo ($(de "$l" sale_tp) dBTP)" py "abs($(v "$l" sale_lufs) - $(v "$r" sale_lufs)) <= 0.5 and $(v "$l" sale_tp) <= -0.9"
  done
fi

# ---------------------------------------------------------------- suena: el camino de la reproduccion
if [[ " $partes " == *" suena "* || " $partes " == *" enfasis "* || " $partes " == *" mono "* || " $partes " == *" sub "* ]]; then
  mkdir -p "$W/sale"
  ROCOLA_CN_SALIDA="$W/sale" mp suena "$M/limpio.mp3" "$M/danado_ganancia.mp3" "$M/danado_cuadro.mp3" "$M/crc_lateral.mp3" "$M/cortada.mp3" "$M/mpeg2_danado.mp3" "$M/enfasis.mp3" "$M/sin_enfasis.mp3" "$M/mono.mp3" "$M/sub.mp3" > "$W/suena.txt"
fi
if [[ " $partes " == *" suena "* ]]; then
  echo "== suena (lo que sonaria: la tapa en lo que sale del descompresor, la cadena A con lo de la ficha, a su ganancia)"
  sed 's/^/   /' "$W/suena.txt" | cut -c1-330
  for f in limpio danado_ganancia danado_cuadro crc_lateral cortada mpeg2_danado; do l=$(lin "$W/suena.txt" SUENA $f.mp3); e=$(ebur "$W/sale/$f.suena.wav")
    si "suena $f: a -18 LUFS ($(de "$l" sale_lufs); ffmpeg ${e% *}) sin pasar -1 dBTP ($(de "$l" sale_tp); ffmpeg ${e#* })" py "abs($(v "$l" sale_lufs) + 18) <= 0.5 and $(v "$l" sale_tp) <= -0.9 and abs(${e% *} + 18) <= 0.6 and ${e#* } <= -0.7"
  done
  for f in danado_ganancia danado_cuadro crc_lateral; do l=$(lin "$W/suena.txt" SUENA $f.mp3)
    si "suena $f: lo roto se tapa repitiendo lo de antes ($(de "$l" tapados) muestras tapadas, $(de "$l" repetidos) repetidas, $(de "$l" a_cero) a cero)" py "$(v "$l" tapados) > 0 and $(v "$l" repetidos) >= $(v "$l" a_cero)"
  done
  python3 - "$W/sale/cortada.suena.wav" > "$W/cortada.txt" <<'EOP'
import sys, wave, numpy as np
from scipy.io import wavfile
fs, y = wavfile.read(sys.argv[1])
y = y.astype(float); n = int(0.005 * fs)
print("ultimo_ms=%.6f antes=%.4f" % (np.abs(y[-int(0.001 * fs):]).max(), np.abs(y[-int(0.2 * fs):-int(0.1 * fs)]).max()))
EOP
  si "suena cortada: acaba en silencio con su fundido de 50 ms ($(cat "$W/cortada.txt"))" py "$(sed 's/ultimo_ms=\([^ ]*\).*/\1/' "$W/cortada.txt") < 0.001 and $(sed 's/.*antes=//' "$W/cortada.txt") > 0.1"
fi

# ---------------------------------------------------------------- enfasis
if [[ " $partes " == *" enfasis "* ]]; then
  echo "== enfasis (P4: la bandera de 50/15 us: el des-enfasis fijo; lo medido, despues de el)"
  e=$(lin "$W/ficha.txt" FICHA enfasis.mp3); l=$(lin "$W/ficha.txt" FICHA limpio.mp3)
  si "enfasis: la ficha lee la bandera (enfasis $(de "$e" enfasis); la limpia $(de "$l" enfasis))" py "'$(de "$e" enfasis)' == '1' and '$(de "$l" enfasis)' == '0'"
  a=$(lin "$W/suena.txt" SUENA enfasis.mp3); b=$(lin "$W/suena.txt" SUENA sin_enfasis.mp3)
  si "enfasis: suena con el des-enfasis ($(de "$a" piezas)); la misma sin la bandera, sin el" bash -c "echo '$(de "$a" piezas)' | grep -q DesEnfasis && ! echo '$(de "$b" piezas)' | grep -q DesEnfasis"
  python3 - "$W/sale/enfasis.suena.wav" "$W/sale/sin_enfasis.suena.wav" "$M/enfasis_fuente.wav" > "$W/enfasis.txt" <<'EOP'
import sys, numpy as np
from scipy.io import wavfile
from scipy import signal
def banda(p):
    fs, y = wavfile.read(p); y = y.astype(float)
    if y.ndim > 1: y = y.mean(axis=1)
    f, P = signal.welch(y, fs=fs, nperseg=8192)
    b = lambda a, z: P[(f >= a) & (f < z)].sum()
    return 10 * np.log10(b(7000, 12000) / b(500, 2000))
c, s, o = banda(sys.argv[1]), banda(sys.argv[2]), banda(sys.argv[3])
print("con=%.2f sin=%.2f original=%.2f" % (c, s, o))
EOP
  si "enfasis: los agudos (7 a 12 kHz frente a 0,5-2) vuelven a los del original ($(cat "$W/enfasis.txt")); sin la bandera quedan subidos" py "abs($(sed 's/.*con=\([^ ]*\).*/\1/' "$W/enfasis.txt") - $(sed 's/.*original=\([^ ]*\).*/\1/' "$W/enfasis.txt")) <= 1.5 and $(sed 's/.*sin=\([^ ]*\).*/\1/' "$W/enfasis.txt") - $(sed 's/.*con=\([^ ]*\).*/\1/' "$W/enfasis.txt") >= 5"
  si "enfasis: medida despues del des-enfasis: suena a -18 LUFS ($(de "$a" sale_lufs)) sin pasar -1 dBTP ($(de "$a" sale_tp))" py "abs($(v "$a" sale_lufs) + 18) <= 0.5 and $(v "$a" sale_tp) <= -0.9"
fi

# ---------------------------------------------------------------- mono
if [[ " $partes " == *" mono "* ]]; then
  echo "== mono (P5: el lado a -30 dB o menos del centro: la A lo suma a mono fijo)"
  m=$(lin "$W/ficha.txt" FICHA mono.mp3); l=$(lin "$W/ficha.txt" FICHA limpio.mp3)
  si "mono: el mono metido en estereo se ve (lado $(de "$m" lado_db) dB) y el estereo de verdad no (lado $(de "$l" lado_db) dB)" py "'$(de "$m" mono)' == '1' and $(v "$m" lado_db) <= -30 and '$(de "$l" mono)' == '0'"
  a=$(lin "$W/suena.txt" SUENA mono.mp3)
  python3 - "$W/sale/mono.suena.wav" > "$W/mono.txt" <<'EOP'
import sys, numpy as np
from scipy.io import wavfile
fs, y = wavfile.read(sys.argv[1]); y = y.astype(float)
print("lado_sale_db=%.1f" % (10 * np.log10((np.mean((y[:, 0] - y[:, 1]) ** 2) + 1e-30) / np.mean((y[:, 0] + y[:, 1]) ** 2))))
EOP
  si "mono: suena con el mono fijo ($(de "$a" piezas)) y los dos canales salen iguales ($(cat "$W/mono.txt"))" py "'MonoFijo' in '$(de "$a" piezas)' and $(sed 's/.*=//' "$W/mono.txt") < -100"
  si "mono: a -18 LUFS ($(de "$a" sale_lufs)) sin pasar -1 dBTP ($(de "$a" sale_tp))" py "abs($(v "$a" sale_lufs) + 18) <= 0.5 and $(v "$a" sale_tp) <= -0.9"
fi

# ---------------------------------------------------------------- sub
if [[ " $partes " == *" sub "* ]]; then
  echo "== sub (P11: mucha energia bajo 20 Hz: paso alto fijo de 20 Hz en la A)"
  s=$(lin "$W/ficha.txt" FICHA sub.mp3); l=$(lin "$W/ficha.txt" FICHA limpio.mp3)
  si "sub: el retumbe de 8 Hz se ve ($(de "$s" sub_db) dB bajo 20 Hz) y en la limpia no ($(de "$l" sub_db) dB)" py "'$(de "$s" sub)' == '1' and '$(de "$l" sub)' == '0'"
  a=$(lin "$W/suena.txt" SUENA sub.mp3)
  ffmpeg -hide_banner -loglevel error -y -i "$M/sub.mp3" -f wav "$W/sub_entra.wav"
  python3 - "$W/sale/sub.suena.wav" "$W/sub_entra.wav" > "$W/sub.txt" <<'EOP'
import sys, numpy as np
from scipy.io import wavfile
from scipy import signal
def r(p):
    fs, y = wavfile.read(p); y = y.astype(float).mean(axis=1)
    f, P = signal.welch(y, fs=fs, nperseg=65536)
    return 10 * np.log10(P[(f > 5) & (f < 11)].sum() / P[(f > 40) & (f < 4000)].sum())
print("baja_db=%.1f" % (r(sys.argv[2]) - r(sys.argv[1])))
EOP
  si "sub: suena con el paso alto ($(de "$a" piezas)) y lo de 8 Hz baja frente a lo que entra ($(cat "$W/sub.txt"); la curva: 32 dB en 8 Hz)" py "'Subsonico' in '$(de "$a" piezas)' and $(sed 's/.*=//' "$W/sub.txt") > 25"
fi

# ---------------------------------------------------------------- estima
if [[ " $partes " == *" estima "* ]]; then
  echo "== estima (P10: lo nunca medido, con el ReplayGain del MP3 en vez de -8 LUFS y +3 dBTP)"
  mp estima "$M/rg2.mp3" "$M/limpio.mp3" "$M/shine128.mp3" > "$W/estima.txt"; sed 's/^/   /' "$W/estima.txt"
  r=$(lin "$W/estima.txt" ESTIMA rg2.mp3); l=$(lin "$W/estima.txt" ESTIMA limpio.mp3); s=$(lin "$W/estima.txt" ESTIMA shine128.mp3); m=$(lin "$W/ficha.txt" FICHA limpio.mp3)
  si "estima: el TXXX de ReplayGain 2 da la sonoridad medida ($(de "$r" rg2_lufs) frente a $(de "$m" lufs) LUFS) y el pico ($(de "$r" rg2_tp) frente a $(de "$m" tp) dBTP)" py "abs($(v "$r" rg2_lufs) - $(v "$m" lufs)) <= 0.3 and $(v "$r" rg2_tp) >= $(v "$m" tp) - 0.2"
  si "estima: sin TXXX, el de la etiqueta LAME ($(de "$l" lame_lufs) frente a $(de "$m" lufs) LUFS; exp/e0: 1,6 dB)" py "'$(de "$l" rg2)' == '0' and abs($(v "$l" lame_lufs) - $(v "$m" lufs)) <= 2.5"
  si "estima: sin ninguno (shine), nada" py "'$(de "$s" rg2)' == '0' and '$(de "$s" lame)' == '0'"
fi

# ---------------------------------------------------------------- clave
if [[ " $partes " == *" clave "* ]]; then
  echo "== clave (P11: la del contenido: la misma con otras etiquetas o portada; otra si cambia un cuadro)"
  mp clave "$M/limpio.mp3" "$M/etiquetas.mp3" "$M/rg2.mp3" "$M/danado_datos.mp3" "$M/l320.mp3" > "$W/clave.txt"; sed 's/^/   /' "$W/clave.txt"
  a=$(de "$(lin "$W/clave.txt" CLAVE limpio.mp3)" clave)
  si "clave: la misma con otra ID3v2, una portada y una ID3v1 ($(de "$(lin "$W/clave.txt" CLAVE etiquetas.mp3)" clave)) y con el TXXX ($a)" py "'$a' != '-' and '$a' == '$(de "$(lin "$W/clave.txt" CLAVE etiquetas.mp3)" clave)' == '$(de "$(lin "$W/clave.txt" CLAVE rg2.mp3)" clave)'"
  si "clave: otra con 24 bytes rotos a media cancion y otra para otro MP3" py "'$a' != '$(de "$(lin "$W/clave.txt" CLAVE danado_datos.mp3)" clave)' and '$a' != '$(de "$(lin "$W/clave.txt" CLAVE l320.mp3)" clave)'"
fi

# ---------------------------------------------------------------- tapa, filtros, picoreal, costo
# ---------------------------------------------------------------- silencios: el mapa, el zumbido y lo util de lo crudo (para borrar el repaso de XP)
if [[ " $partes " == *" silencios "* ]]; then
  echo "== silencios (el mapa de silencios, el zumbido y donde empieza y acaba, al final del renglon de la medida nueva y en la ficha)"
  for f in silencios zumbido limpio; do mp silencios "$M/$f.mp3"; done > "$W/silencios.txt"; sed 's/^/   /' "$W/silencios.txt"
  l=$(lin "$W/silencios.txt" SILENCIOS silencios.mp3); IFS=';' read -r a b c d e <<< "$(de "$l" mapa)"
  si "silencios: el renglon lleva 24 campos ($(de "$l" campos))" py "'$(de "$l" campos)' == '24'"
  si "silencios: el mapa dice 3 s mudos al principio, el hueco de 13 a 20 s y el final a los 30 de 34 ($(de "$l" mapa))" py "abs(float('${a:-nan}') - 3) <= 0.15 and abs(float('${b:-nan}') - 30) <= 0.2 and abs(float('${c:-nan}') - 13) <= 0.2 and abs(float('${d:-nan}') - 20) <= 0.2 and abs(float('${e:-nan}') - 34) <= 0.1"
  IFS=';' read -r ui uf <<< "$(de "$l" utiles)"
  si "silencios: empieza y acaba de verdad a los 3 y a los 30 s ($(de "$l" utiles))" py "abs(float('${ui:-nan}') - 3) <= 0.5 and abs(float('${uf:-nan}') - 30) <= 0.5"
  si "silencios: el renglon se lee otra vez igual (mapa $(de "$l" lee_mapa), lo util $(de "$l" lee_utiles))" py "'$(de "$l" lee_mapa)' == '$(de "$l" mapa)' and '$(de "$l" lee_utiles)' == '$(de "$l" utiles)'"
  si "silencios: un renglon de antes (21 campos) va sin mapa y sin zumbido propio ($(de "$l" viejo_mapa), $(de "$l" viejo_zumbido)); una ficha de antes tambien ($(de "$l" ficha_vieja_mapa), $(de "$l" ficha_vieja_zumbido))" py "'$(de "$l" viejo_mapa)' == '0' and '$(de "$l" viejo_zumbido)' == '-1' and '$(de "$l" ficha_vieja_mapa)' == '0' and '$(de "$l" ficha_vieja_zumbido)' == '-1'"
  si "silencios: la ficha lleva el mismo mapa y MapaDe (g510) lo da ($(de "$l" mapa_nuevo))" py "'$(de "$l" ficha_mapa)' == '$(de "$l" mapa)' and '$(de "$l" mapa_nuevo)' == '$(de "$l" mapa)'"
  z=$(lin "$W/silencios.txt" SILENCIOS zumbido.mp3); c0=$(lin "$W/silencios.txt" SILENCIOS limpio.mp3)
  si "silencios: el zumbido de 60 Hz se encuentra en lo crudo ($(de "$z" zumbido_medido)), se le quita al medir (la segunda pasada: $(de "$z" zumbido)) y va en la ficha ($(de "$z" ficha_zumbido))" py "'$(de "$z" zumbido_medido)' == '60' and '$(de "$z" zumbido)' == '60' and '$(de "$z" ficha_zumbido)' == '60'"
  si "silencios: la limpia no tiene zumbido ($(de "$c0" zumbido_medido), quitado $(de "$c0" zumbido)) y sin silencios largos su hueco es «-» ($(de "$c0" mapa))" py "'$(de "$c0" zumbido_medido)' == '0' and '$(de "$c0" zumbido)' == '0' and '$(de "$c0" mapa)'.split(';')[2] == '-'"
fi

# ---------------------------------------------------------------- estimab: la B sin medir y Spotify con su propia medida
if [[ " $partes " == *" estimab "* ]]; then
  echo "== estimab (la B sin medir: con su A o con la mediana de B - A; Spotify la 1.a vez con su propia medida de XP)"
  mkdir -p "$W/datos-estimab"; ROCOLA_DATOS="$W/datos-estimab" mp estimab "$M/limpio.mp3" > "$W/estimab.txt"; sed 's/^/   /' "$W/estimab.txt"
  p=$(grep '^ESTIMAB pares=' "$W/estimab.txt"); s0=$(lin "$W/estimab.txt" ESTIMAB sin_a); sa=$(lin "$W/estimab.txt" ESTIMAB cadena_a); ca=$(lin "$W/estimab.txt" ESTIMAB con_a)
  sp=$(lin "$W/estimab.txt" ESTIMAB spotify); so=$(lin "$W/estimab.txt" ESTIMAB spotify_otra); sb=$(lin "$W/estimab.txt" ESTIMAB spotify_b)
  si "estimab: la B le hace -2 LU y +0,5 dB de pico a una media de 6 ($(de "$p" pares) pares: $(de "$p" dl), $(de "$p" dtp))" py "'$(de "$p" pares)' == '6' and abs($(v "$p" dl) + 2) < 0.01 and abs($(v "$p" dtp) - 0.5) < 0.01"
  si "estimab: la B sin ninguna medida nueva: lo de XP con eso (-8/+3 -> $(de "$s0" lufs)/$(de "$s0" tp)); la A no cambia ($(de "$sa" lufs)/$(de "$sa" tp))" py "abs($(v "$s0" lufs) + 10) < 0.01 and abs($(v "$s0" tp) - 3.5) < 0.01 and abs($(v "$sa" lufs) + 8) < 0.01 and abs($(v "$sa" tp) - 3) < 0.01"
  si "estimab: la B con su medida A parte de ella ($(de "$ca" a_lufs) LUFS -> $(de "$ca" lufs); pico $(de "$ca" a_tp) + 0,5 + 1 -> $(de "$ca" tp))" py "abs($(v "$ca" lufs) - ($(v "$ca" a_lufs) - 2)) < 0.01 and abs($(v "$ca" tp) - ($(v "$ca" a_tp) + 1.5)) < 0.01"
  si "estimab: Spotify con su propia medida de XP (-9,5 LKFS, pico -0,3 + 2: $(de "$sp" lufs)/$(de "$sp" tp)); otra sin ella va a la mediana ($(de "$so" suya)); con la B, mas la diferencia ($(de "$sb" lufs)/$(de "$sb" tp))" py "'$(de "$sp" suya)' == '1' and abs($(v "$sp" lufs) + 9.5) < 0.01 and abs($(v "$sp" tp) - 1.7) < 0.01 and '$(de "$so" suya)' == '0' and abs($(v "$sb" lufs) + 11.5) < 0.01 and abs($(v "$sb" tp) - 2.2) < 0.01"
fi

if [[ " $partes " == *" tapa "* ]]; then
  echo "== tapa (un seno con un estallido de dos cuadros, un hueco mudo, basura al principio y un corte)"
  mp tapa > "$W/tapa.txt"; sed 's/^/   /' "$W/tapa.txt"; l=$(lin "$W/tapa.txt" TAPA "pico=$(num "$W/tapa.txt" pico)")
  t=$(grep '^TAPA ' "$W/tapa.txt"); s=$(grep '^TAPASALTO ' "$W/tapa.txt")
  si "tapa: ni el estallido ni NaN pasan (pico $(de "$t" pico), raro $(de "$t" raro)) y sin chasquidos (el mayor salto $(de "$t" salto_max), el seno sube 0,019)" py "$(v "$t" pico) <= 0.301 and '$(de "$t" raro)' == '0' and $(v "$t" salto_max) <= 0.03"
  si "tapa: lo roto se llena con lo de antes (rms $(de "$t" rms_en_el_estallido) en el estallido; el seno, 0,212), y lo del principio a cero ($(de "$t" a_cero))" py "0.15 <= $(v "$t" rms_en_el_estallido) <= 0.25 and $(v "$t" repetidos) > 2000 and $(v "$t" a_cero) >= 88"
  si "tapa: tras el corte, silencio ($(de "$t" cola_tras_el_corte))" py "$(v "$t" cola_tras_el_corte) == 0"
  si "tapa: tras un salto sin lo de antes, a cero ($(de "$s" a_cero) muestras, pico $(de "$s" pico))" py "$(v "$s" a_cero) > 2000 and $(v "$s" pico) <= 0.301"
fi
if [[ " $partes " == *" filtros "* ]]; then
  echo "== filtros (el des-enfasis frente al de la norma; el paso alto de 20 Hz)"
  mp filtros > "$W/filtros.txt"; sed 's/^/   /' "$W/filtros.txt"
  for t in 44100 48000; do l=$(lin "$W/filtros.txt" FILTROS desenfasis$t)
    si "filtros: el des-enfasis a $t Hz, a 0,5 dB del analogico de 50/15 us hasta 10 kHz ($(de "$l" peor_hasta_10k) dB; en 10 kHz $(de "$l" d10000)/$(de "$l" a10000))" py "$(v "$l" peor_hasta_10k) <= 0.5 and abs($(v "$l" d100)) < 0.05"
  done
  l=$(lin "$W/filtros.txt" FILTROS subsonico)
  si "filtros: el paso alto de 20 Hz: -3 en 20 Hz ($(de "$l" d20)), casi nada en 30 ($(de "$l" d30)) y 100 Hz ($(de "$l" d100)), mucho en 10 ($(de "$l" d10))" py "abs($(v "$l" d20) + 3.01) <= 0.1 and $(v "$l" d30) >= -0.3 and $(v "$l" d100) >= -0.01 and $(v "$l" d10) <= -20"
fi
if [[ " $partes " == *" picoreal "* ]]; then
  echo "== picoreal (8x: senos de 15 a 20 kHz con fases al azar)"
  mp picoreal > "$W/picoreal.txt"; ROCOLA_TP_SOBRE=4 mp picoreal | sed 's/^PICOREAL/PICOREAL4/' >> "$W/picoreal.txt"
  mp partes "$M/l320.mp3" > "$W/partes.txt"; ROCOLA_TP_SOBRE=4 mp partes "$M/l320.mp3" | sed 's/^PARTES/PARTES4/' >> "$W/partes.txt"; sed 's/^/   /' "$W/picoreal.txt" "$W/partes.txt"
  l=$(grep '^PICOREAL ' "$W/picoreal.txt"); c=$(grep '^PICOREAL4 ' "$W/picoreal.txt"); p8=$(grep '^PARTES ' "$W/partes.txt"); p4=$(grep '^PARTES4 ' "$W/partes.txt")
  si "picoreal: 8x, ninguno se lee mas de 0,2 dB bajo ($(de "$l" peor_bajo_db) dB; con 4x, $(de "$c" peor_bajo_db))" py "'$(de "$l" sobre)' == '8' and $(v "$l" peor_bajo_db) <= 0.2 and $(v "$c" peor_bajo_db) > $(v "$l" peor_bajo_db)"
  mp sondas "$M/l320.mp3" > "$W/sondas.txt"; sed 's/^/   /' "$W/sondas.txt"; so=$(grep '^SONDAS l320' "$W/sondas.txt"); sa=$(grep '^SONDAS avx' "$W/sondas.txt")
  si "picoreal: las sondas del EQ con AVX (sin pedir AVX2) dan lo mismo bit a bit que la escalar ($(de "$so" iguales); $(de "$so" medidor_vectores_ms_por_s) frente a $(de "$so" medidor_escalar_ms_por_s) ms por s; avx=$(de "$sa" avx), con_vectores=$(de "$sa" con_vectores))" py "'$(de "$so" iguales)' == '1' and ('$(de "$sa" avx)' == '0' or '$(de "$sa" con_vectores)' == '1')"
  si "picoreal: con musica (l320) el medidor a 8x cuesta casi lo de 4x ($(de "$p8" medidor_ms_por_s) frente a $(de "$p4" medidor_ms_por_s) ms por segundo)" py "$(v "$p8" medidor_ms_por_s) < 1.5 * $(v "$p4" medidor_ms_por_s) + 0.3"
fi
if [[ " $partes " == *" costo "* ]]; then
  echo "== costo (la primera pasada con la revision de los cuadros y el analisis, frente a sin ellos)"
  mp costo "$M/limpio.mp3" > "$W/costo.txt"; mp costo "$M/l320.mp3" >> "$W/costo.txt"; sed 's/^/   /' "$W/costo.txt"
  for f in limpio l320; do l=$(lin "$W/costo.txt" COSTO $f.mp3)
    si "costo $f: la ficha cuesta $(de "$l" de_mas_ms_por_s) ms mas por segundo de musica ($(de "$l" con_ficha_ms_por_s) en total; $(de "$l" veces_tiempo_real) veces el tiempo real)" py "$(v "$l" de_mas_ms_por_s) < 12 and $(v "$l" veces_tiempo_real) > 30"
  done
fi

# ---------------------------------------------------------------- la escena (la rocola de verdad, fuera de pantalla, con la tarjeta con reloj)
AL=$W/alsa; mkdir -p "$AL"
gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
escena() {   # escena NOMBRE DATOS SEGUNDOS PULSA PIDE [VAR=valor...]
  local n="$1" d="$2" seg="$3" pulsa="$4" pide="$5"; shift 5
  local o="$W/$n"; mkdir -p "$o/run/rocola-xp/spotify"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" > "$o/alsa.conf"
  ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA="73:$o/biblioteca.png" ROCOLA_CAPTURA_SALE=0 \
      ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$!
  sleep 16; [ -n "$pide" ] && printf "$pide" >> "$o/run/rocola-xp/spotify/prueba-xp"
  sleep 34; cp "$o/run/rocola-os-prueba-vivo.txt" "$o/vivo.txt" 2>/dev/null
  sleep $((seg - 50)); cp "$o/run/rocola-os-prueba-vivo.txt" "$o/vivo2.txt" 2>/dev/null; kill -TERM $p 2>/dev/null
  ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
  wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
}
if [[ " $partes " == *" escena "* ]]; then
  echo "== escena (la rocola de verdad con la cadena nueva: la danada, la mono y la limpia; la misma limpia con otras etiquetas en otra carpeta)"
  d="$W/datos-escena"; rm -rf "$d"; mkdir -p "$d/musica/Grupo Uno/Disco Uno" "$d/musica/Grupo Dos/Disco Dos" "$d/musica/Grupo Tres/Disco Tres" "$d/musica/Grupo Cuatro/Copia"
  cp "$DATOS0/rocola_teclas.txt" "$d/"; printf 'noche=0\r\n' > "$d/rocola_config.txt"
  cp "$M/corto_danado.mp3" "$d/musica/Grupo Uno/Disco Uno/01 danada.mp3"; cp "$M/corto_mono.mp3" "$d/musica/Grupo Dos/Disco Dos/01 mono.mp3"
  cp "$M/corto_limpio.mp3" "$d/musica/Grupo Tres/Disco Tres/01 limpia.mp3"; cp "$M/corto_etiquetas.mp3" "$d/musica/Grupo Cuatro/Copia/01 copia.mp3"
  # cuatro monedas; a los 16 s las tres; Ctrl+F3 a los 68 s (la ventana unica abierta en Sonido, ROCOLA_VENTANA_UNICA_VA=sonido) y en ella el boton «La biblioteca…»
  # tocado por su nombre (antes: Ctrl+F4, la pestana Cadena en (720,54) y el boton en (250,655)); la hoja interior es «sonido/bib»
  escena escena "$d" 80 "7:67,7.5:67,8:67,8.5:67,68:17+114,70:toca:Unica:La biblioteca…,76:27" 'pon 01 danada.mp3\npon 01 mono.mp3\npon 01 limpia.mp3\n' ROCOLA_OS=cadena_nueva,medida_nueva,calidad-prueba,prueba-andamio ROCOLA_VENTANA_UNICA_VA=sonido
  o=$W/escena; b="$d/rocola_os_bitacora.txt"
  grep -F '[cadena_nueva]' "$b" 2>/dev/null | grep ': ganancia ' | sed 's/^/   bitacora: /' | cut -c1-330; grep -F '[medida_nueva]' "$b" 2>/dev/null | sed 's/^/   bitacora: /' | cut -c1-260
  grep -E '^medida_nueva' "$o/vivo.txt" 2>/dev/null | sed 's/^/   vivo: /'
  i=$(python3 "$G/analiza.py" inicio "$o/sonado.raw" | sed -n 's/.* segundo=\([^ ]*\).*/\1/p')
  t() { python3 -c "print('%.4f' % ($i + $1))"; }
  ed=$(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 0.5)" -t 13); em=$(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 14.5)" -t 13); el=$(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$(t 28.5)" -t 13)
  echo "   sono: danada $ed / mono $em / limpia $el (ebur128 de ffmpeg: I TP)"
  si "escena: sale con 0" test "$(cat $o/salio 2>/dev/null)" = 0
  si "escena: rocola_ficha.txt con la cabecera y renglones de 36 campos (solo la ruta, el codificador y numeros)" bash -c "head -1 '$d/rocola_ficha.txt' 2>/dev/null | grep -qx 'ROCOLA-FICHA v1' && [ \$(grep -c 'mp3	' '$d/rocola_ficha.txt') -ge 4 ] && awk -F'\t' 'NR>1 && NF != 36 {bad=1} END {exit bad}' '$d/rocola_ficha.txt'"
  si "escena: la danada sono con la tapa de sus cuadros rotos" bash -c "grep -F '[cadena_nueva]' '$b' | grep '01 danada.mp3: ganancia' | grep -q 'tapa de sus cuadros rotos'"
  si "escena: la mono sono con el mono fijo" bash -c "grep -F '[cadena_nueva]' '$b' | grep '01 mono.mp3: ganancia' | grep -q '; mono'"
  si "escena: la danada sono a -18 LUFS como las otras (${ed% *}, ${em% *}, ${el% *}) sin pasar -1 dBTP (${ed#* })" py "abs(${ed% *} + 18) <= 0.6 and abs(${el% *} + 18) <= 0.6 and abs(${em% *} + 18) <= 0.6 and ${ed#* } <= -0.7"
  si "escena: la copia con otras etiquetas no se midio otra vez: el mismo contenido (la bitacora)" bash -c "grep -F '[medida_nueva]' '$b' | grep -q 'el mismo contenido que'"
  si "escena: la hoja «La biblioteca» de Ctrl+F3 -> Sonido se arma (captura, sin «no hay una pieza») y ningun fallo de la medida en rocola_error.txt" bash -c "[ -s '$o/biblioteca.png' ] && ! grep -qF 'no hay una pieza' '$o/salida.txt' && ! grep -q 'Rocola OS: medida_nueva\|la hojita Biblioteca' '$d/rocola_error.txt' 2>/dev/null"
  # otra vez, con las etiquetas de la limpia cambiadas en su sitio: no se mide de nuevo
  d2="$W/datos-escena2"; rm -rf "$d2"; cp -a "$d" "$d2"; rm -f "$d2/rocola_estado.txt"
  python3 - "$d2/musica/Grupo Tres/Disco Tres/01 limpia.mp3" <<'EOP'
import sys, struct
p = sys.argv[1]; b = open(p, 'rb').read()
t = b'\x00Titulo nuevo con otra etiqueta'
fr = b'TIT2' + struct.pack('>I', len(t)) + b'\x00\x00' + t
n = len(fr)
open(p, 'wb').write(b'ID3\x03\x00\x00' + bytes([(n >> 21) & 0x7f, (n >> 14) & 0x7f, (n >> 7) & 0x7f, n & 0x7f]) + fr + b)
EOP
  escena escena2 "$d2" 52 "" "" ROCOLA_OS=cadena_nueva,medida_nueva,calidad-prueba,prueba-andamio
  b2="$d2/rocola_os_bitacora.txt"
  grep -F '[medida_nueva]' "$b2" 2>/dev/null | tail -n +$(($(grep -cF '[medida_nueva]' "$b" 2>/dev/null) + 1)) | sed 's/^/   bitacora 2: /' | cut -c1-260
  # (la copia con cp -a no conserva la fecha de creacion, que es parte del sello: TODAS pasan por su clave, a la misma ruta, sin medir)
  si "escena2: la limpia con otra etiqueta paso sin medir (el mismo contenido) y ninguna se volvio a medir (ninguna ficha nueva)" bash -c "grep -F '[medida_nueva]' '$b2' | grep -q '01 limpia.mp3: el mismo contenido' && ! grep -F '[medida_nueva]' '$b2' | tail -n +\$((\$(grep -cF '[medida_nueva]' '$b') + 1)) | grep -q '] ficha de '"
fi
if [[ " $partes " == *" callada "* ]]; then
  echo "== callada (la rocola libre: sin musica ni botones 20 s, el repaso de fondo deprisa, un hilo por nucleo)"
  d="$W/datos-callada"; rm -rf "$d"; mkdir -p "$d/musica/Grupo Uno/Disco Uno"
  cp "$DATOS0/rocola_teclas.txt" "$d/"; printf 'noche=0\r\n' > "$d/rocola_config.txt"
  for k in 1 2 3; do cp "$M/corto_limpio.mp3" "$d/musica/Grupo Uno/Disco Uno/0$k cancion.mp3"; done
  # la primera foto (a los 50 s) con una moneda a los 40: hace menos de 20 s; la segunda (a los 80), libre
  escena callada "$d" 80 "40:67" "" ROCOLA_OS=cadena_nueva,medida_nueva,prueba-andamio
  o=$W/callada
  grep -E '^medida_nueva' "$o/vivo.txt" "$o/vivo2.txt" 2>/dev/null | sed 's/^/   vivo: /'
  si "callada: a los 50 s (una moneda a los 40: hace menos de 20 s) aun despacio; a los 80, libre y deprisa con un hilo por nucleo ($(grep -h '^medida_nueva' "$o/vivo2.txt" | sed -n 's/.*\(deprisa=[^ ]* hilos=[^ ]*\).*/\1/p'))" bash -c "grep -q '^medida_nueva.* deprisa=0' '$o/vivo.txt' && grep -q '^medida_nueva.* deprisa=1 hilos=$(nproc) ' '$o/vivo2.txt'"
  # (30-11-2026, A10) con la moneda hace menos de 20 s (alguien eligiendo): DOS con 4 nucleos o mas (ROCOLA_CN_CON_MUSICA=1|2 lo fija), uno con menos
  con_musica=$(( ${ROCOLA_CN_CON_MUSICA:-$(( $(nproc) >= 4 ? 2 : 1 ))} )); [ "$con_musica" -gt $(( $(nproc) > 1 ? $(nproc) - 1 : 1 )) ] && con_musica=$(( $(nproc) > 1 ? $(nproc) - 1 : 1 ))
  si "callada: con alguien eligiendo (a los 50 s) miden $con_musica a la vez" bash -c "grep -q '^medida_nueva.* deprisa=0 hilos=$con_musica ' '$o/vivo.txt'"
fi

echo
if [ $mal = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; exit 1; fi
