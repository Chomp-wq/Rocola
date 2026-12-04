# Encargo U2 (sistema-49): terminar el paquete U2 de la lista del dueño, desde su parche a medias

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes) y **`sistema/rocola/Xp/OBRA_49/encargos/obra2-U2.md` (QUÉ hay
que hacer: es tu encargo de verdad)**; lo que aquí se dice de distinto MANDA sobre los dos. Y `sistema/rocola/Xp/OBRA_49/LEEME.md` (de dónde salen
los parches a medias).

## Lo distinto para este encargo
- Tu letra: **U2**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-U2` (compila a `.../obra49-U2/bin`; baterías en `.../obra49-U2/w`).
  El candado de las baterías pesadas: `/root/rocola-trabajo/fase11/pesado.lock` (otros programadores lo usan: espera tu turno).
- EL PROGRAMA DE REFERENCIA (la rama sin tus cambios) ya está compilado en `/root/rocola-trabajo/ref-e80bfb7` (lo de la rama de después, las
  teclas, no toca lo tuyo).
- La regla «HASTA LAS 19:30 UTC…» de la base NO vale aquí. Tus ganchos libres: **g770 a g779** (lo ideal: los menos posibles).
- Commits: en español (qué y por qué), terminando cada mensaje con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` y sin ningún nombre de modelo de IA.
- El parche a medias usa el gancho **g710** (`EsMadrugada` en `Codigo/Form1.Sonido.cs`): RENÚMÉRALO a **g770** (ese número ya es de otro encargo), en la línea de `Codigo/`, en `RocolaOs/GANCHOS.tsv`, en los comentarios y en los documentos.
- Otros programadores trabajan a la vez en: la sección «Actualizaciones» de Ctrl+F3 (`RocolaOs.Unica*.cs` nuevos, `RocolaOs.UnicaVentanaPrueba.cs`, `unica/prueba.sh`), la estimación de las canciones sin medir (`RocolaOs.CadenaNuevaGanancia.cs`, `cadena-nueva/`), el cielo y la pared. En los archivos compartidos, lo mínimo y en un bloque tuyo marcado «(U2)».

## Cómo se empieza
1. **Aplica el parche a medias** en tu rama: `git am -3 --keep-cr sistema/rocola/Xp/OBRA_49/a-medias/U2/*.patch` (SIN `--keep-cr` fallan los
   archivos de `Codigo/`, que van con CRLF). Si algo choca, júntalo a mano y dilo. Cambia los mensajes de esos commits (o haz uno encima) para
   que terminen con TU línea `Claude-Session` de arriba; quita cualquier otra línea de atribución que traigan.
2. **REVÍSALO LÍNEA POR LÍNEA CONTRA `obra2-U2.md`, como si fuera de otro y nadie lo hubiera mirado** (no lo está): que haga TODO lo que pide,
   que no haga nada que no pide, que lo apagado sea bit a bit lo de hoy, y que no rompa ninguna regla de siempre. Lo que esté mal, arréglalo;
   lo que falte, termínalo; lo que sobre, quítalo. Di en el informe, punto por punto, lo que encontraste mal en el parche y lo que cambiaste.
3. Las pruebas y la documentación que pide `obra2-U2.md` («Al terminar»), con el candado, comparando cada MAL con la referencia. Además:
   `--prueba-unica` entera; ganchos TODO BIEN; 0 errores y 10 avisos. Las capturas que pide, a 1024x768, en tu carpeta de trabajo.
   NO toques `AGENTS.md` ni `PENDIENTE.md`.
