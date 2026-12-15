# Capturas de FV4 (F8, F9, F21, F22 y F27)

Capturas de verdad del programa de la rama `claude/55-fv4`, fuera de pantalla (`ROCOLA_PANTALLA=fuera:1280x1024` y `fuera:1024x768`),
manejado con `ROCOLA_PULSA` y tomado con `ROCOLA_CAPTURA`. Cada cosa sale **apagada** (como viene de fábrica: la rocola igual que la
base) y **encendida** (solo su clave en `rocola_os.txt`). Para que pesen poco van en PNG de 256 colores; los contrastes del
INFORME se midieron en las capturas originales, sin reducir.

Los datos son los de las baterías: seis tonos de 20 s (`Los Ejemplos - Disco Uno`, `Otra Banda`, `Larga Duracion - Disco Largo`),
con el cielo, las fiestas, el clima, el vidrio y la aurora apagados para que se vea lo que cambia. Lo que se pidió en la semana y en
cada tanda es inventado y se escribe antes de arrancar:

- `rocola_semana.txt` (F22 y F21): 02 Tema 2 nueve veces, 01 Cancion 1 cinco, 01 Tema 1 cuatro, 01 Larga tres y 03 Tema 3 dos.
- `rocola_pedidas.txt` (F21): cinco tandas de hace 3 días; 01 Tema 1 va junto con 02 Tema 2 y con 01 Cancion 1 en tres tandas
  y con 03 Tema 3 en dos.
- `rocola_pedidas.txt` (F27): los tres lunes anteriores a esta misma hora, 63 pedidas de 6 canciones.

`../capturas.sh` las vuelve a sacar.

## Qué es cada una (el número es el ancho de la pantalla)

| Archivo | Qué se ve |
|---|---|
| `*-f9f8-ctrlf3-apagado.png` | Ctrl+F3 como en la base: abre en «Sonido» y no hay caja de búsqueda ni «De un vistazo». Sirve de «apagado» para F8 y F9. |
| `*-f9f8-ctrlf3-encendido.png` | F9 (`ajustes_vistazo=1`): Ctrl+F3 abre en «De un vistazo»: sonido, Spotify, disco de la música, espacio de Rocola OS, memoria, versión y cuántas canciones faltan por medir. |
| `*-f8-busca-noche-encendido.png` | F8 (`ajustes_buscar=1`): se escribió «noche» en «Buscar un ajuste» (arriba a la derecha): 28 ajustes, cada uno con su sección y su hoja. |
| `*-f8-elegido-encendido.png` | Lo mismo tras Entrar en el primero: lleva a «Sonido» con «Modo noche» elegido. |
| `*-f22-lista-disco-larga-apagado.png` / `-encendido.png` | F22 (`pedidas_semana_marca=1`) en la lista del disco «Larga Duracion»: «3× ESTA SEMANA». |
| `*-f22-lista-disco-apagado.png` / `-encendido.png` | F22 en «Otra Banda», que lleva la pastilla de género «Regional». A 1024x768 sale la corta («9× SEMANA», «4× SEMANA»; 03 Tema 3 tiene 2 y no sale). A 1280x1024 **no sale**: la letra crece más que la lista y no cabe sin tapar el nombre (ver decisiones). |
| `*-f22-tarjetas-buscador-apagado.png` / `-encendido.png` | F22 en las tarjetas del buscador («tema»): «9× SEMANA», «4× SEMANA». |
| `*-f21-al-pedir-apagado.png` / `-encendido.png` | F21 (`pedidas_juntas=1`): se pidió «01 Tema 1» (cobró 1 de 4 créditos) y el panel de abajo dice «QUIENES PIDIERON ESTA TAMBIÉN PIDIERON»: 02 Tema 2, 01 Cancion 1 y 03 Tema 3. Apagado, el panel de sugerencias de siempre. |
| `*-f27-atajos-apagado.png` / `-encendido.png` | F27 (`pedidas_para_hora=1`): el botón «Para esta hora» en la fila de atajos del buscador, antes de escribir. |
| `*-f27-para-esta-hora-apagado.png` / `-encendido.png` | Tras tocarlo: «Los lunes a esta hora», 6 canciones. Apagado no hay botón (el toque cae en un sitio vacío). |

## Decisiones mías que el dueño puede cambiar

1. **F8**: la tecla C es la moneda, así que la búsqueda no cuenta las «c» («nohe» encuentra «noche») y no distingue acentos. Un
   mando que está apagado (gris) también sale: lleva a su hoja sin ponerle el foco.
2. **F9**: es una página más del riel, arriba de «Sonido», y es donde abre Ctrl+F3 si está encendida. El interruptor está en
   Equipo › Hora y reinicio. Se pone al día solo cada segundo.
3. **F22**: sale **desde 3 veces** en la semana. En la lista del disco: «N× ESTA SEMANA», y si no cabe, «N× SEMANA». Sale solo si
   le deja al nombre el 60 % de su sitio o si el nombre cabe entero junto a ella; si no, no sale y el renglón queda igual que en la
   base. En las tarjetas del buscador cabe casi siempre solo la corta, «N× SEMANA». La pastilla es oscura por dentro con la letra
   clara (8,6:1 en el renglón elegido, 13:1 en los otros).
4. **F21**: sale en el panel de sugerencias del buscador, en lugar de las sugerencias, durante **20 segundos** o hasta que se escribe
   otra cosa, y solo con las sugerencias encendidas. Una canción entra si se pidió junto con esta en **2 tandas distintas o más**;
   hacen falta 3 o no sale. No salen las que ya están en la cola o sonando. Elegir una cobra su crédito como cualquier pedida. No
   sale al pedir desde la lista del disco (ahí no hay panel donde ponerla sin tapar la lista).
5. **F27**: el botón va en la fila de atajos del buscador, **junto a «Lo más pedido hoy»** (o el primero si no está). A esta hora
   (±1 h) y este día de la semana, en las últimas 8 semanas, hacen falta **12 pedidas y 6 canciones distintas**; si no, pone las
   6 más pedidas de la semana y lo dice en el título («Lo más pedido de la semana»).
6. **Tandas**: dos pedidas son de la misma tanda si van seguidas con menos de **10 min** entre ellas, o con menos de **60 min** si
   quedaban créditos de la moneda anterior.
7. **Lo que se guarda** (`rocola_pedidas.txt`): como mucho **4000 pedidas**; las locales duran **56 días** y las de Spotify **7**.
   Solo rutas, ids de Spotify y números.
