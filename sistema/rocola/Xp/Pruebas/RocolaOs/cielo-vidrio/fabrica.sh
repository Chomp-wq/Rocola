#!/bin/bash
# (30-11-2026, A10) Lo de fabrica de la luna en su camino y las cuatro de vidrio que desenfocan, y la marca «se encienden una vez».
# Uso: fabrica.sh [CARPETA_DE_SALIDA_O_PROGRAMA]   (rapido: unos segundos; no necesita pantalla ni musica).
P="${1:-/root/rocola-trabajo/ag-vidrio}"; [ -d "$P" ] && P="$P/rocola-xp"
mal=0; bien=0
escena() {  # NOMBRE HOLGADO CONTENIDO_DEL_ARCHIVO
  local d; d=$(mktemp -d); printf "$3" > "$d/rocola_os.txt"
  local salida; salida=$(cd "$d" && env ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$d/run" ROCOLA_PANTALLA=fuera:64x64 ROCOLA_EQUIPO_HOLGADO=$2 timeout 60 "$P" --prueba-vidrio-fabrica "$1" 2>&1 | grep -v '^Pantalla: ')
  echo "$salida" | sed 's/^/    /'
  if echo "$salida" | grep -q '^TODO BIEN'; then bien=$((bien+1)); else mal=$((mal+1)); echo "MAL: escena $1 holgado=$2"; fi
  rm -rf "$d"
}
V0='vidrio_ficha=0\nvidrio_franja=0\nvidrio_lista=0\nvidrio_buscador=0\nluna_camino=0\nluna_real=0\naurora_suave=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n'
for h in 1 0; do
  escena fabrica $h ''
  escena sin-marca $h "$V0"
  escena con-marca $h 'vidrio_luna_encendidos=1\nvidrio_ficha=0\nluna_camino=0\nluna_real=0\naurora_suave=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n'
done
echo "$bien escenas BIEN, $mal MAL"; [ $mal = 0 ]
