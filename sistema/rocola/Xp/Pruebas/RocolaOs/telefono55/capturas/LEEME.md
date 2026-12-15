# Capturas de la 55 en el teléfono (claude/55-telefono)

Son del programa de verdad, corriendo fuera de pantalla con `ROCOLA_PANTALLA=fuera:1280x1024`. Las saca `Pruebas/RocolaOs/telefono55/prueba.sh` con datos de prueba (tonos inventados).

El QR de enlazar sale tapado de gris («QR tapado (llave de prueba)») porque lleva una llave de prueba, y las llaves no van al repositorio. El QR del encargado que lee la prueba con OpenCV no se guarda aquí por la misma razón.

## F35, anuncios del bar (escena «pantalla»)

| Archivo | Qué es |
|---|---|
| `f35-rocola-atraccion-encendido.png` | La atracción con `anuncio_bar` encendida: el anuncio «Hoy 2x1 en cervezas hasta las 9» con su etiqueta «AVISO DEL BAR» y borde dorado, en el turno de los avisos bajo la ficha del disco. |
| `f35-rocola-atraccion-apagado.png` | El mismo momento con la clave apagada: no hay anuncio. |
| `f35-rocola-reposo-encendido.png` | El reposo con música, con el anuncio arriba al centro. La canción «01 Larga» dura 3 minutos porque el reposo llega tras unos 40 s sin tocar botones. |
| `f35-rocola-reposo-apagado.png` | El mismo reposo con la clave apagada. |

## T1 y T2 en Ctrl+F3 → Teléfono (escena «f3»)

Se usan cuatro teléfonos inventados: dos dueños y dos encargados; uno de cada tipo enlazado de la forma nueva y otro de la de antes.

| Archivo | Qué es |
|---|---|
| `t-rocola-telefonos-base.png` | La base (98c2e7f9), con los mismos teléfonos. |
| `t-rocola-telefonos-apagado.png` | Esta rama con todo apagado: la lista es igual punto por punto a la de la base (la prueba compara la tarjeta). |
| `t1-t2-rocola-telefonos-encendido.png` | Con `telefono_seguro` y `telefono_roles` encendidas: «¿Quién lo va a usar?» con «Dueño» elegido (de entrada), y en la lista el tipo de cada uno y «seguro» o «enlazar otra vez». |
| `t2-rocola-enlazar-encargado.png` | Lo mismo con «Encargado» elegido. |
| `t-rocola-mas-apagado.png` | La pestaña nueva «Más funciones» con los cuatro interruptores apagados, como vienen de fábrica. |
| `t-rocola-mas-encendido.png` | La misma pestaña con los cuatro encendidos. |

## Lo que falta

No hay capturas de la página del teléfono, la de Chrome a 390x844. En esta máquina no se pudo bajar Chrome: la descarga está cerrada. La página se probó con curl y node (firma, sintaxis y byte a byte contra la base). Para sacarlas, en una máquina con Chrome se puede seguir el modo de `Pruebas/RocolaOs/telefono/pedir.sh`.
