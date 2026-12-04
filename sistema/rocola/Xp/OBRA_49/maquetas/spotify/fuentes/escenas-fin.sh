for e in $escenas; do
  echo "== $e"
  case "$e" in
  hoy1)  # buscador con Spotify, pedir una, cerrar, ver la franja en pared y en reposo
    apifalsa $e; d=$(datos $e encendido); o="$W/$e"
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),$(derechas 14 14),17.4:40,17.9:13,19.5:27+38,40:67" 95 ROCOLA_OS=1 \
      ROCOLA_CAPTURA="$(cap 13.8 hoy-buscador-spotify),$(cap 18.6 hoy-pedida),$(cap 22.5 hoy-pared-suena),$(cap 70 hoy-reposo-suena),$(cap 85 hoy-reposo-suena2)"
    espera $e;;
  hoy2)  # Soloist sin sesion
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 inventad),$(derechas 14 14),17.4:40,17.9:13" 22 ROCOLA_OS=1 ROCOLA_SOLOIST_BIN=/bin/true ROCOLA_CAPTURA="$(cap 13.8 hoy-sinsoloist-lista),$(cap 17.8 hoy-sinsoloist-aviso)"
    espera $e;;
  hoy3)  # pared de artista de Spotify
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE,$(escribe 9.5 imaginario),$(derechas 14 14),16.5:37,17.5:13,20:39" 25 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 17 hoy-buscador-artista),$(cap 19.5 hoy-pared-artista)"
    espera $e;;
  hoy4)  # buscador abierto, teclado vacio
    apifalsa $e; d=$(datos $e encendido)
    abre $e "$d" "$BASE" 15 ROCOLA_OS=1 ROCOLA_CAPTURA="$(cap 12 hoy-buscador-vacio)"
    espera $e;;
  esac
done
echo "bien=$bien mal=$mal"
