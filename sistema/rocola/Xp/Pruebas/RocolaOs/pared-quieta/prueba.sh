#!/bin/bash
# prueba.sh CARPETA_DEL_PROGRAMA [MODO]: la pared callada del reposo (RocolaOs/RocolaOs.ParedQuieta.cs), con la rocola entera fuera de pantalla.
# Arma una biblioteca chica (40 discos con portada), pone una cancion, deja que llegue el reposo, relee la biblioteca (45+10 s), pasa de pagina
# (65+10 s) y sale del reposo con una flecha. MODO: mira (la rocola tal cual), siempre (nunca se calla: como la 67), sinaviso (sin despertarla con la
# basura de portadas: la prueba tiene que cazarlo). Sin MODO corre los tres. Unos 100 s cada uno. Se apunta en la bitacora; W=carpeta de trabajo.
B=$(readlink -f "$1"); export PATH=/root/.dotnet:$PATH DOTNET_ROOT=${DOTNET_ROOT:-/root/.dotnet}
W=${W:-$(mktemp -d /dev/shm/pared-XXXX)}
for modo in ${2:-mira siempre sinaviso}; do
  d=$W/$modo; rm -rf $d; mkdir -p $d/datos/musica $d/run $d/tmp
  python3 - $d/datos/musica <<'P'
import os, random, sys, wave
from PIL import Image, ImageDraw
random.seed(68); base = sys.argv[1]; una = base + '/../una.wav'
w = wave.open(una, 'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(8000); w.writeframes(b'\0\0' * 8000 * 240); w.close()
for i in range(40):
    c = '%s/Artista %02d - Disco de prueba' % (base, i); os.makedirs(c)
    for k in range(8): os.link(una, '%s/%02d Cancion %d de %d.wav' % (c, k + 1, k + 1, i))
    im = Image.new('RGB', (300, 300), tuple(random.randrange(256) for _ in range(3))); g = ImageDraw.Draw(im)
    for k in range(8):
        x, y = random.randrange(250), random.randrange(250); g.ellipse([x, y, x + 90, y + 90], fill=tuple(random.randrange(256) for _ in range(3)))
    im.save(c + '/folder.jpg')
P
  printf 'huecos_mide=0\r\ncopias=0\r\nmedida_nueva=0\r\nelige_todas=0\r\n' > $d/datos/rocola_os.txt
  printf 'dir=%s\r\ngpu=1\r\n' $d/datos/musica > $d/datos/rocola_config.txt
  printf 'arriba=38\r\nabajo=40\r\nizquierda=37\r\nderecha=39\r\nponer=13\r\nregresar=27\r\nmoneda=45\r\nsaltar=16\r\n' > $d/datos/rocola_teclas.txt
  ( cd $d/datos && exec env MESA_SHADER_CACHE_DISABLE=true LIBGL_ALWAYS_SOFTWARE=1 ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_OS=1 ROCOLA_DATOS=$d/datos ROCOLA_RUN=$d/run TMPDIR=$d/tmp ROCOLA_ALSA=null \
      ROCOLA_RED_PRUEBA=0 ROCOLA_ACTUALIZA=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/c ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 ROCOLA_LETRA_API=http://127.0.0.1:9 ROCOLA_GENIUS_API=http://127.0.0.1:9 \
      ROCOLA_PRUEBA_PARED="mira,$([ $modo = mira ] || echo "$modo,")relee@55,pagina@75" ROCOLA_PULSA="9:45,9.5:45,10:45,11:39,11.3:39,12.5:13,15:40,16.5:13,18.5:27,95:39" \
      timeout -s TERM ${SEG:-103} dotnet $B/rocola-xp.dll ) > $d/log 2>&1
  grep -a "\[pared\]" $d/datos/rocola_os_bitacora.txt | cut -c21- | awk -v m="$modo: " '/ cuadros, /{u=$0; next} /se relee|se pasa|sale del reposo, cuadro 1/{if(u!="")print m u; u=""} {print m $0} END{if(u!="")print m u}'
  grep -a -m3 "Unhandled\|Exception" $d/log | sed "s/^/$modo: EXCEPCION /"
  [ -n "$GUARDA" ] && cp $d/datos/rocola_os_bitacora.txt $GUARDA/pared-$modo.bit
  [ -n "$GUARDA" ] && { cp $d/datos/*error* $d/datos/rocola_config.txt $GUARDA/ ; ls $d/datos > $GUARDA/ls.txt; cp $d/log $GUARDA/log; }
  rm -rf $d
done
[ -z "$2" ] && rmdir $W 2>/dev/null; exit 0
