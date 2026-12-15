# Capturas del dueño (la 55, X5)

Sacadas con `bash ../capturas.sh /tmp/dueno-bin /tmp/base-bin` el 15-12-2026: la rocola fuera de pantalla (llvmpipe), con los datos inventados de
`../datos.sh` y una carpeta que hace de memoria USB (`ROCOLA_GUARDA_USB`, la misma de «Sacar la bitácora»). Nada de esto es el A4 ni una memoria de verdad.

| Archivo | Qué se ve |
|---|---|
| `equipo-apagado-1024x768.png`, `equipo-apagado-1280x1024.png` | Ctrl+F3 → Equipo con todo apagado (de fábrica): tres pestañas, sin «Respaldo». La ventana de Ajustes es **igual píxel a píxel** a la de la base (lo de atrás, el cielo, se mueve solo y no se compara). |
| `respaldo-sin-usb-*.png` | Encendido (`respaldo_usb=1`), sin memoria: los botones en gris con el motivo. |
| `respaldo-con-usb-*.png` | Con la memoria puesta: «Guardar en la memoria USB» y «Traer de la memoria USB…». |
| `respaldo-guardado-*.png` | Después de guardar: el aviso verde con cuántos archivos, el tamaño y la carpeta `rocola-respaldo-AAAA-MM-DD-HHMM`. |
| `respaldo-traer-*.png` | Al tocar «Traer…»: el respaldo ya comprobado archivo por archivo, con «Traer este respaldo…», «Otro más viejo» (en gris: solo hay uno) y «No traerlo». Al tocar «Traer este respaldo…» sale la pregunta de siempre (RocolaOsConfirma). |

**Del teléfono no hay capturas**: en esta máquina no se pudo bajar un navegador sin pantalla (el proxy no deja bajar Chrome ni el de Playwright).
La página del teléfono se probó de otra forma en `../prueba.sh`: con todo apagado es **igual byte a byte** a la de la base, y encendida su JS
pasa `node --check` y cada orden se prueba con curl. Las maquetas aprobadas (x8, x9, x10 de `maquetas-pendiente/`) son la guía de cómo se ve.
