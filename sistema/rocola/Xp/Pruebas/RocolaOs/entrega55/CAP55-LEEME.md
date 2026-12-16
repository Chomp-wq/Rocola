# Capturas de la página del teléfono, 55 (CAP55)
Programa: junta43-bin (JIT), rocola fuera de pantalla, datos INVENTADOS (artistas "Los Ejemplos", "Otra Banda"...). Navegador: Chromium de Playwright, 390x844 a escala 2.
Nadie real: nombres de teléfonos inventados (Celular de Dueno, Celular de Beto, Celular del dueño, Celular de Ana). El QR del encargado está TAPADO (rectángulo gris «QR tapado (llave de prueba)»).
Los dos teléfonos enlazados "de la forma vieja" se escribieron a mano en rocola_telefonos_llave.txt (como en las pruebas); el del dueño seguro se enlazó de verdad abriendo /e/#llave en el navegador.

APAGADO (como hoy, rocola sin ninguna clave nueva): b29-apagado-inicio, b29-apagado-inicio-abajo, f35-x8-x9-x10-apagado-y-mas(-abajo): sin «Algo pasó», sin Anuncios, semana, revisar, escondidas, encargados.
ENCENDIDO (todas las claves):
- b29-1, b29-1b (botón «Algo pasó» debajo de «Ahora suena»), b29-2 (las 4 opciones), b29-3 (confirmación «Apuntado»).
- f35-1 (fila en «Y más»), f35-2 (vacío), f35-3 (texto, días J-V..., horas, vista previa sin guardar), f35-4 (guardado), f35-5 (reabierto: queda guardado).
- t1-viejo-aviso-enlazar-otra-vez (teléfono enlazado de la forma vieja con telefono_seguro: aviso «Vuelve a enlazar este teléfono»), t1-enlazar-pagina-del-QR-nuevo, t1-dueno-seguro-enlazado-inicio.
- t2-encargado-inicio(-abajo): página del encargado (etiqueta «Encargado», sin pestañas Ajustes/Y más, sin volumen ni modo noche); t2-dueno-y-mas-agregar-encargado-card y t2-dueno-qr-del-encargado-TAPADO.
- x8-0, x8-1, x8-2: «La semana» (datos inventados 7-15 dic; la semana actual está a medias, por eso sale -85 %).
- x9-1, x9-1b, x9-2 (artistas «Los Ejemplos»/«Los Ejémplos»: Juntar / Son distintos), x9-2b/2c (juntados + Deshacer), x9-3 (repetidas), x9-3-...confirmacion y ...borrada-con-deshacer-5s, x9-4 (sin portada), x9-5 (dañados: «No hay archivos dañados», el MP3 roto no lo detectó), x9-6 (artistas juntados: Separar), x9-7 (papelera).
- x10-1..x10-5: escondidas vacío, buscar, pregunta, «Escondida · Deshacer (4)», lista con «Devolver».
F12: no se copió (ya tiene sus capturas).

HALLAZGOS (no se arregló nada):
1. B29 BUG REAL: la hoja «¿Qué pasó?» sale ABIERTA y tapando la página nada más cargarla (b29-BUG-hoja-visible-sin-tocar-nada.png) y no deja tocar nada. Causa: en la página `.apVelo{display:flex}` (cssB29) gana a `.oculto{display:none}` (misma fuerza, va después). Mismo riesgo con otras clases propias que usen `oculto` junto a display. Las demás capturas se hicieron con un parche solo del navegador (`.apVelo.oculto{display:none}`).
2. Con las vistas de lo del dueño (semana, revisar, escondidas) la pestaña marcada es «Inicio» y arriba se ven el aviso y «Algo pasó»; se dibujan sobre el Inicio. Posible fallo de navegación o diseño.
3. El teléfono viejo con telefono_seguro ve la tarjeta «Agregar teléfono de encargado» aunque la rocola le contesta 409 (solo el seguro puede).
