# (la 55, EXT) LAS CUATRO CALIDADES DE CTRL+F3 -> EQUIPO como renglones para el banco: `. calidad.sh; calidad alta|media|baja|ligera` pone CONFIG_X y EXTRA_OS
# (lo que escribe AplicaPresetGrafico + RocolaOsLigera53.PonVidrios). Uso: CAL=media bash prueba.sh ... (con `eval "$(bash calidad.sh media)"` antes).
AHO='cielo_media=1\ngrano_vineta=1\nfondo_capa=1\ncielo_cuarto=1\nestado_opaco_perf=1\naurora_ligera_perf=1\nreposo_sin_reflejo=1\nreposo_sin_estela=1\ncorona_compacta=1\nestado_color_directo=1\nsin_grano_perf=1\naurora_sin_suelo=1\naurora_halo_compacto=1\nestrella_espejo=0'
BASE_OS='agudos_mp3=1\ntono_parejo=1\nnivel_lufs=-24\nluna_camino=1\nnebulosas=0'
case "${1:-alta}" in
  alta)   echo "export CONFIG_X='estrella_espejo=1'" ;;
  media)  echo "export CONFIG_X='nieblas=medio\nestrellas=60\nespectro=30\npatron=medio\nfugaces=medio\nanimacion=medio\n$AHO'" ;;
  baja)   echo "export CONFIG_X='nieblas=bajo\nestrellas=30\nespectro=0\npatron=bajo\nfugaces=bajo\nanimacion=bajo\n$AHO'" ;;
  ligera) echo "export CONFIG_X='$AHO'"; echo "export EXTRA_OS='$BASE_OS\nvidrio_ficha=0\nvidrio_franja=0\nvidrio_lista=0\nvidrio_buscador=0'" ;;
esac
