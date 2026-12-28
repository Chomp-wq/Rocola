# La tabla de «quién escribió cada canción» (`RocolaOs/Recursos/autores.tsv`)

Fuente: MusicBrainz (https://musicbrainz.org), datos básicos (artistas, obras y sus relaciones), que están en dominio público con licencia **CC0**.

Rehacerla (desde esta carpeta):

    python3 -I baja.py CARPETA_CACHE     # 1 petición por segundo; lo ya bajado no se repite; a ratos contesta 503 y se insiste
    python3 -I arma.py CARPETA_CACHE     # escribe el .tsv
    rocola-xp --prueba-autores65

- `autores.txt`: nombre | país | otros nombres | MBID (comprobado; un homónimo mete basura).
- `a_mano.txt`: canciones conocidas que en MusicBrainz no traen a su autor.
- Solo cuentan las relaciones `composer`, `lyricist` y `writer` (no traductor, arreglista, dedicatoria ni quien solo la canta).
- Un título con tres o más autorías distintas entre los de la lista se quita (no dice nada), salvo que esté en `a_mano.txt`.
- De cada autor se bajan hasta 1200 obras.
