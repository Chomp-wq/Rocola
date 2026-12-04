# Encargo U1: «Equipo» (los números 4, 7 y 3 de la lista del dueño)

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes) y `sistema/rocola/Xp/REVISION_MEJORAS_2026-12-02.md` §3.
- Tu letra: **U1**. Tu carpeta de salida: `<TU_CARPETA_DE_TRABAJO>/m2U1` (trabajo de baterías: `<TU_CARPETA_DE_TRABAJO>/m2U1-w`). Tus ganchos libres: **g700 a g709** (ojalá no uses ninguno).
- Tus archivos: `RocolaOs/RocolaOs.UnicaEquipo*.cs`, `RocolaOs/RocolaOs.Vida.cs`, archivos NUEVOS tuyos (`RocolaOs.Hora*.cs`, `RocolaOs.ActualizaMadrugada*.cs`), y de los guiones del sistema (`sistema/board/rocola/rootfs_overlay`): `usr/bin/rocola` (el lanzador), `usr/bin/rocola-actualiza`, `etc/init.d/S99rocola` y uno NUEVO `usr/bin/rocola-hora`. Pruebas: `Pruebas/RocolaOs/unica/`, `Pruebas/RocolaOs/vida/`, `sistema/rocola/Pruebas/Lanzador/`.
- Archivos COMPARTIDOS con otros programadores (toca lo mínimo, en un bloque nuevo aparte marcado «(U1)»): `RocolaOs.UnicaVentanaPrueba.cs` (la orden `--prueba-unica`) y `Pruebas/RocolaOs/unica/prueba.sh` (añade tus escenas AL FINAL, con nombres que empiecen por `equipo`).
- El detalle de cada idea, en el informe del revisor de funcionalidad: `sistema/rocola/Xp/OBRA_49/informes/G3.md` (C-02, C-04 y G3-04 punto 2).

## 4. «Reabrir la rocola ahora» (Ctrl+F3 → Equipo → La rocola)
Muchos mandos dicen en ámbar «vale al reabrir la rocola» y no hay cómo reabrirla sin apagar (que borra créditos y cola).
- Un botón **«Reabrir la rocola ahora»** con su renglón («Se cierra y vuelve en unos segundos. Conserva los créditos, la cola y lo que suena.») y CONFIRMACIÓN antes (como «Dejar todo como de fábrica», que ya pregunta).
- Usa lo que ya existe: `RocolaOs.ReabreConservando(porque)` (`RocolaOs.Salida.cs`; la usa la elección de la salida de sonido: marca de reinicio + SIGUSR1). Compruébalo de punta a punta: créditos, cola y lo que suena siguen (la batería `unica` ya tiene una escena `sigusr1`; mira también cómo lo prueba `salida-audio`).
- Sin `ROCOLA_OS` o fuera de Rocola OS (sin el lanzador que la reabre): en gris con el motivo, como los demás mandos que necesitan Rocola OS.

## 7. Poner la fecha y la hora a mano (Ctrl+F3 → Equipo)
Sin internet y con el reloj mal no hay forma de corregirlo (cuenta para el modo noche, las fiestas, la semana de «lo más pedido»).
- Una tarjeta **«Fecha y hora»**: dice la fecha y la hora que tiene la rocola ahora (se refresca) y, si se sabe, si vino de internet (mira en `S99rocola` cómo se pone la hora por internet y qué deja apuntado).
- **«Poner la hora de internet ahora»**: lanza lo mismo que hace `S99rocola` y dice si se pudo.
- **«Poner a mano…»**: una hojita/diálogo del mismo aspecto que las demás de la ventana, con día, mes, año, hora y minuto (que se pueda con el teclado, el ratón y los botones de la rocola, como el resto de la ventana), que confirme antes («¿Poner el 5 de diciembre de 2026 a las 21:40?») y rechace fechas imposibles o de antes de 2026.
- El cambio lo hace un guion NUEVO del sistema, `usr/bin/rocola-hora` (BusyBox ash, sin `stat`): `rocola-hora internet` y `rocola-hora poner AAAA-MM-DD HH:MM`; pone el reloj del sistema y lo guarda en el de la placa IGUAL que ya lo hace `S99rocola` (misma zona, mismo `hwclock`); valida sus argumentos y no acepta nada más. El programa lo llama por su nombre (por el `PATH`), sin intérprete de órdenes de por medio y sin texto del usuario en la línea salvo los números ya validados.
- Mira qué pasa en el programa cuando la hora salta (el cambio de día de XP a las 8, la semana, el modo noche con su rampa, las caducidades): que no borre créditos ni cola por el salto y que no quede una rampa de una hora a medias; dilo en el informe.
- EN LAS PRUEBAS NUNCA SE CAMBIA LA HORA DE ESTA MÁQUINA: un `rocola-hora` falso delante en el `PATH` que apunte lo que le piden; y el guion de verdad se prueba con `busybox ash` con `date`/`hwclock`/`ntpd` falsos delante (como `Pruebas/Lanzador`).
- Sin Rocola OS o sin el guion: en gris con el motivo.

## 3. Reiniciar sola de madrugada para instalar un sistema nuevo
Hoy `rocola-actualiza` baja el sistema nuevo y deja `/run/rocola-reinicio-sistema`; solo entra «al siguiente encendido». El dueño quiere que entre sola.
- Con un sistema nuevo esperando, la rocola **LIBRE media hora seguida** (el mismo «libre» que ya escribe `RocolaOs.Vida.cs`: sin música, sin cola, sin créditos, sin botones) y **entre las 4 y las 9 de la mañana** (hora de la rocola): se reinicia el equipo sola. Fuera de ese horario, o si alguien toca algo (la media hora empieza de nuevo), no.
- Claves nuevas de `rocola_os.txt`: `actualiza_madrugada` (1 de fábrica: el dueño lo aprobó), `actualiza_desde` (4) y `actualiza_hasta` (9). En Equipo, un interruptor **«Instalar las actualizaciones de madrugada»** («Si hay un sistema nuevo y la rocola lleva media hora libre, se reinicia sola entre las 4 y las 9.») y, cuando hay uno esperando, un texto que lo diga («Hay un sistema nuevo esperando: entra al reiniciar.»).
- Cómo reiniciar: usa el camino que YA existe para «reiniciar el equipo cuando esté libre» (lo conectó hoy el paquete V: mira `usr/bin/rocola-buzon`, `usr/bin/rocola`, `RocolaOs.Vida.cs` y `sistema/ACT_sistema-activa.md`); no inventes otro. Que conserve el estado como los demás reinicios propios de Rocola OS.
- SEGUROS: una sola vez por sistema pendiente (si tras reiniciar sigue pendiente —la instalación falló o el sistema volvió al anterior—, NO se reinicia otra vez por ese mismo: deja una marca en los datos con la versión); nunca con el reloj claramente mal (año menor que 2026); nunca con el diagnóstico, una medida del convertidor o la ventana de ajustes abierta; queda apuntado en la bitácora con la hora y el motivo.
- La decisión, en una función pura (pendiente, hora, libre desde cuándo, ya reiniciado por esta versión, ajustes) con su orden de prueba `--prueba-actualiza-madrugada` (muchos casos: 3:59, 4:00, 8:59, 9:00, 29 min libre, 30 min, apagado, ya reiniciado, reloj en 2025…). Y de punta a punta en `Pruebas/RocolaOs/vida/prueba.sh` (con `reboot` falso y en su espacio de procesos aparte: lee cómo lo hace ya).

## Al terminar
- Compila (0 errores, los 10 avisos de siempre), `ganchos.py` TODO BIEN, `--prueba-unica` entera bien (con tus mandos nuevos dentro), tus órdenes nuevas, y las baterías `unica`, `vida`, `Pruebas/Lanzador` (sus casos) y `salida-audio` (que no se rompió la reapertura).
- Documenta: `sistema/ACT_sistema-activa.md` (un apartado nuevo al final para el reinicio de madrugada y `rocola-hora`) y `sistema/rocola/Xp/REDISENO_AJUSTES/PROPUESTA.md` («Dónde quedó cada cosa»: las filas nuevas de Equipo). NO toques `AGENTS.md` ni `PENDIENTE.md` (los pone al día el orquestador).
- Capturas a 1024x768 de Equipo con las filas nuevas, del diálogo de la hora y de la confirmación de reabrir.
