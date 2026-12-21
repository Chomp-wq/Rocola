# La tabla de parecidos del infinito (la 59)

`RocolaOs/Recursos/infinito_parecidos.tsv` va dentro del programa. La rocola no pregunta nada a internet por ella. Trae unos 1 500 artistas de
todos los géneros que se piden en un bar o una fiesta (no son gustos de nadie: el dueño pidió «que se adapte a todo, ya que no voy a ser el único
poniendo canciones»). De cada uno dice:

- `A nombre clase año idioma género`: clase `R` regional (ranchero, norteño, grupero, banda), `T` tropical (cumbia, salsa…) o `N`; el año solo si
  el catálogo no lo sabe, está mal o es un regional «de antes»; idioma `es`, `en` u `ot` (manda sobre el país del catálogo: Selena es de Estados
  Unidos y canta en español); género solo si el catálogo no lo sabe o está mal. Columna vacía: vale lo del catálogo.
- `P parecido peso`: los artistas que escucha la misma gente (hasta 14), con su peso de 1 a 100.
- `C título segundos intensidad puesto`: sus canciones más conocidas (hasta 8) con la intensidad medida (0 tranquila a 1 movida).
- `S nombre clase idioma i:peso,…` (al final): unos 1 900 artistas más, los más famosos del catálogo que no están arriba, **solo con sus parecidos**
  (hasta 8, siempre de los de arriba: `i` es el número del renglón `A`, desde 0). Sus canciones salen de tu música o de «lo mejor», como antes. Se
  buscaron 3 500 (`EXTRAS`); quedan los que tienen 2 parecidos o más entre los de arriba. Su identificador sale de uno de sus discos del catálogo
  (ListenBrainz, 40 de una vez). `CON_EXTRAS=0` no los escribe.

Aparte, la rocola suma al armar su índice lo que ya sabe: artistas de tu música pedidos en la misma tanda en 2 noches o más (peso 0,3;
`RocolaOs.InfinitoTandas.cs`).

## De dónde sale

1. **La siembra** (`siembra.txt`): unos 380 artistas escritos a mano por secciones (rock en español, pop, baladas, cumbia, salsa, reggaetón,
   regional de antes, éxitos en inglés, los 80, electrónica), más los de la lista de arranque (`infinito_gustos.tsv`).
2. **El identificador de cada uno**: MusicBrainz (CC0), de 10 en 10 nombres por consulta.
3. **Los parecidos**: ListenBrainz, `similar-artists` (datos abiertos, CC0), que sale de qué artistas se escuchan en la misma sesión. A la siembra
   se le suman, por turnos, los 6 más parecidos de cada artista y después los que más se repiten, hasta 1 500. No entran los artistas de la lista
   de corridos y banda de ahora del programa (`RocolaOsInfModernos`) ni lo infantil, lo hablado o el karaoke.
4. **Las canciones más conocidas y su muestra**: la lista pública de las 30 más escuchadas de cada artista y su muestra de 30 s (Deezer, sin
   llave). `filtro.py` quita las navideñas (las buenas salen de la lista fija del programa), karaoke y entradas, deja la de estudio antes que la de
   en vivo o la remezcla, y entran las 8 primeras. De la muestra solo se guarda un número: la intensidad que da el medidor de la rocola (`RocolaOs.InfinitoSonido.cs`). El audio no
   se guarda ni va en el repositorio.
5. **La clase** (`tabla.py`): la sección de la siembra, las listas del programa y la etiqueta del catálogo; los demás la toman de sus parecidos
   (si la mitad o más de su peso va a artistas regionales, es regional). Así un grupo de corridos que el catálogo no conoce no pasa por «pop».
6. **Contra los «parecidos de todos»** (`tabla.py`): el peso de cada parecido se baja por lo repetido que está (peso × (1 − 0,5 × repetido)) y por
   cantar en otro idioma (× 0,75), y nadie sale en más de 90 listas (The Beatles salía en 295 de 1 500).
7. **Lo revisado a mano** (`correcciones.tsv`): clase, año, idioma, género y, para unos pocos, sus parecidos; «fuera» saca a la música de
   videojuegos y a los grupos que solo se oyen en Navidad.

## Cómo se rehace

```
X=../../../..    # sistema/rocola/Xp
SSL_CERT_FILE=/ruta/ca.crt python3 arma.py $X/RocolaOs/Recursos/infinito_gustos.tsv siembra.txt rocola_catalogo.tsv.gz $X/RocolaOs/RocolaOs.Infinito.cs CARPETA
./mide.sh CARPETA_DEL_PROGRAMA_COMPILADO CARPETA        # mide cada muestra (por tandas) a CARPETA/medidas.txt y la borra
python3 tabla.py CARPETA CARPETA/medidas.txt siembra.txt rocola_catalogo.tsv.gz $X/RocolaOs/RocolaOs.Infinito.cs $X/RocolaOs/Recursos/infinito_parecidos.tsv
```

`arma.py` tarda cerca de una hora (unas 12 000 muestras, que se borran al medirlas) y se puede cortar y volver a lanzar: sigue donde iba. Las
direcciones de las muestras caducan a los pocos minutos: si fallan, pide otras.
`rocola_catalogo.tsv.gz` es el de la publicación «catalogo» de GitHub.

`muestras.py LISTA.tsv CARPETA columna_del_título columna_del_artista` baja la muestra de cada canción de una lista (así se midió la lista de
arranque y la calibración).

## La calibración del medidor

`calibracion.tsv`: 68 canciones conocidas calificadas a mano de 1 (muy tranquila) a 5 (muy intensa). Con sus muestras se ajustó la fórmula
(`RocolaOsInfMedidor.Junta`): intensidad = 0,7112 + 0,0076 × cruces por cero − 0,0398 × cresta (dB) + 0,0161 × graves (dB). Acierta la
tendencia (r = 0,73; error medio 0,2 sobre 1), no cada canción. No está oído en el bar.
