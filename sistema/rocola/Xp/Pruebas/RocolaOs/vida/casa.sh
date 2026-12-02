#!/bin/bash
# Rocola en casa con un buzon de mentira (buzon_falso.py): --estado con los avisos del paquete V (sistema malo, disco sin revisar, datos llenos, errores de 24 h, arranque seguro, sin canciones) y la orden ajuste. Uso: bash casa.sh CARPETA_DE_CASA_COMPILADA (cd sistema/casa && dotnet build -c Release -o CARPETA)
T=${W:-/root/rocola-trabajo/mjV-w}/casa-t; rm -rf $T; mkdir -p $T/gh/repo/rocola $T/cfg/rocola-casa
cat > $T/cfg/rocola-casa/config.json <<'EOF'
{"llave":"llave-de-prueba-1234","repo":"p/rocola","rama":"x","buzon":"p/buzon"}
EOF
NOW=$(date '+%Y-%m-%d %H:%M:%S'); Z=$(date '+%z')
cat > $T/gh/repo/rocola/estado.json <<EOF
{"fecha":"$NOW","zona":"$Z","versiones":{"sistema":"47","programa":"47","sistema_malas":"48 ","sistema_en_prueba":"","reinicio_pendiente":""},"actualizacion":{"estado":""},"equipo":{"temperatura_c":"50","datos_libres_mb":40,"disco_rocola":"1G libres de 2G; SIN REVISAR (un apagon)"},"rocola":{"corriendo":"si","vivo":"formato=1\nbiblioteca=listo\ncanciones=0\nsuena=0\nlibre=1","modo_seguro":"la rocola se cayo 4 veces","sin_musica":""},"errores":{"total_lineas":900,"ultimas_24h":3,"ultimos":""}}
EOF
echo '[{"tag_name":"sistema-48","name":"s48","published_at":"2026-12-01T00:00:00Z","html_url":"u"}]' > $T/gh/releases.json
python3 -I "$(cd "$(dirname "$0")" && pwd)/buzon_falso.py" $T/gh $T/puerto >/dev/null 2>&1 &
FP=$!
sleep 1
export XDG_CONFIG_HOME=$T/cfg ROCOLA_CASA_API=http://127.0.0.1:$(cat $T/puerto)
D=${1:-/root/rocola-trabajo/mjV-w/casa}; C=$D/RocolaCasa; [ -x "$C" ] || C=$D/rocola-casa

$C --estado 2>&1 | head -20
echo "--- orden ajuste"
$C --orden ajuste "pared_paginas=50" 2>&1 | head -3
$C --orden ajuste "sin igual" 2>&1 | head -3
grep -c ajuste $T/gh/ordenes.json 2>/dev/null
kill $FP
