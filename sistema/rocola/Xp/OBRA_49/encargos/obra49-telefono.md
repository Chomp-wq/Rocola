# Encargo TE (sistema-49): el teléfono del dueño (la página, el QR y la sección «Teléfono»)

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y, en
`AGENTS.md`, la entrada del 4-12-2026 «Decisiones del usuario del 4 de diciembre de 2026, para sistema-49, al ver TRES maquetas…»,
su punto (1) (la decisión) y la de la petición («en configuración pon un apartado que diga teléfono…»). LA MAQUETA APROBADA: `sistema/rocola/Xp/OBRA_49/maquetas/telefono/`
(`index.html`: cómo se ve todo; y SOBRE TODO `LEEME.md`, «NOTAS TÉCNICAS para el programador»: quién sirve la página, el icono en la pantalla
de inicio con `http://`, la llave, lo que no se pudo comprobar). La página que hagas debe parecerse a la de la maqueta (las pantallas del
teléfono dibujadas en `index.html`).

ESTE ENCARGO VA A LA VEZ QUE OTRO: el encargo TS (`obra49-musica-casa.md`) hace lo que cambia DENTRO de la rocola con «Música desde la app de
Spotify» encendida (que no se pause lo que pone la app, la marquita «Puesta por la casa», las pedidas pagadas). TÚ haces el teléfono y el
interruptor; ÉL lo que el interruptor provoca. Os une un archivo, `RocolaOs/RocolaOs.MusicaCasa.cs`, que los DOS escribís IGUAL, letra por letra
(abajo, «El contrato»), para que cada uno compile solo; no le añadas nada.

## Lo distinto de la base para este encargo
- Tu letra: **TE**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-TE` (compila a `.../bin`; baterías en `.../w`).
- EL PROGRAMA DE REFERENCIA: `/root/rocola-trabajo/ref-7c28269`.
- Tus ganchos libres: **g840 a g849** (lo esperado: ninguno; todo vive en `RocolaOs/`).
- No toques `RocolaOs.Spotify*.cs` (es del encargo TS) ni lo de la letra, las fiestas o la aurora (otros programadores).
- Commits: en español (qué y por qué), terminando cada mensaje SOLO con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` (ninguna «Co-Authored-By», ningún nombre de modelo de IA).

## Lo que decidió el dueño (todo lo recomendado en la maqueta)
1. **La forma: SÍ.** Un QR en Ctrl+F3 que enlaza el teléfono PARA SIEMPRE (hasta que se quite desde la rocola), y una página servida por la
   propia rocola en la red del bar, que se pone como icono en la pantalla de inicio (un atajo: no depender de service worker ni de HTTPS).
2. **El nombre de la sección: «Teléfono».** En la columna de Ctrl+F3 (la ventana única), con su luz como las demás.
3. **La rocola solo APAGA** «Música desde la app de Spotify»; encenderla solo desde un teléfono enlazado. En la sección «Teléfono» se ve si
   está encendida (y desde qué teléfono) y hay un botón «Apagar».
4. y 5. (las pedidas pagadas con el modo encendido, la marquita y el letrerito): son del encargo TS.
6. **Las funciones extra: las tres recomendadas**, en «Más funciones» de la página: (a) **Sacar la bitácora y el diagnóstico**: prepara un archivo
   (un .zip) con LO MISMO que guarda la memoria USB (`RocolaOs.GuardaUsb.cs`: su `Lista()`, su regla de nunca llaves y su `Redacta`: reúsalo,
   no lo copies) y el teléfono lo descarga (con `http://` el menú de compartir del navegador no funciona: un enlace de descarga; si el navegador
   deja compartir, mejor); «Sacar el diagnóstico» pide el diagnóstico completo a pedido, cuando la rocola esté libre (el que hoy está en
   `RocolaOs.Vida.cs`; el encargo Q, que quita «Rocola en casa», tiene orden de NO quitarlo: úsalo; si a la vez Q lo movió, coordínalo con lo
   que haya en la rama principal al juntar) y, cuando acaba, deja bajar el informe; (b) **Reabrir la rocola** (la misma de Ctrl+F3 -> Equipo ->
   «Hora y reinicio», que conserva créditos, cola y lo que suena; pide confirmar y dice si suena algo, como la maqueta); (c) **Sistema nuevo y su
   avance**: solo mirar, lo que dice la sección «Actualizaciones» (`RocolaOs.Actualiza*.cs`: la versión, si hay una nueva, cuánto lleva bajado,
   si está lista); instalar sigue en la rocola. NO van: lo más pedido, apagar la pantalla, quitar teléfonos desde el teléfono, saltar o pausar,
   poner un crédito.
   Además, en la pantalla principal de la página (la maqueta): el interruptor **«Música desde la app de Spotify»** (llama al contrato), **el volumen**
   (el mismo de los botones de volumen de la rocola: subir, bajar y ver dónde está) y **el modo noche** (encendido/apagado, «Empieza a las», «Cuánto
   se oye de noche» y «Probar 15 segundos»: los MISMOS ajustes que Ctrl+F3 -> Sonido, con sus mismos límites, guardados igual).
7. **Hasta 5 teléfonos** enlazados. Cada uno con un nombre (el teléfono lo pide al enlazar; «Teléfono 1» si no).
8. **La dirección de la rocola:** el dueño aún no dice si tiene acceso al router. La sección «Teléfono» muestra la dirección de la rocola y su MAC y
   un texto corto: «Para que el icono no deje de funcionar, pide en el router que a esta MAC le dé siempre la misma dirección». Si la dirección
   cambia, el QR nuevo la lleva (volver a enlazar ese teléfono con el MISMO nombre reemplaza su enlace).

## Cómo (de la maqueta; donde haya algo mejor, dilo)
- El servidor DENTRO de `rocola-xp` (un `TcpListener` con HTTP mínimo a mano: nada de dependencias nuevas; que funcione en NativeAOT), en un hilo
  de fondo, en un puerto alto fijo (elígelo y documéntalo). Solo escucha cuando hay al menos un teléfono enlazado o un QR a la vista. Rechaza
  todo lo que no venga de una red privada (10/8, 172.16/12, 192.168/16, enlace local). La página, su icono y su `manifest.webmanifest` van
  embebidos en el programa, en español, ligeros (el A4), en claro y oscuro.
- LA LLAVE: como dice `LEEME.md` §3: 32 bytes al azar por teléfono; el QR lleva una llave PROVISIONAL de un solo uso que dura 10 minutos; al
  enlazar, el teléfono recibe su llave definitiva y la guarda en la dirección del icono (`/t/<llave>/`); la rocola guarda SOLO el SHA-256 de cada
  llave, en un archivo propio de los datos con permisos 0600 (que `RocolaOsArchivos.EsLlave` reconozca como llave por su nombre: así nunca sale
  en la memoria USB ni en la bitácora); comparación en tiempo constante; tope de intentos por IP; sin llave, 401 y nada más. Nunca una llave en
  una bitácora, en la pantalla ni en la línea de órdenes. Lo que cambia un teléfono se apunta en la bitácora con el NOMBRE del teléfono.
- TODO LO QUE TOQUE EL PROGRAMA (el volumen, la noche, el interruptor, reabrir) se hace en el hilo de la pantalla, por la vía que el programa
  ya usa para encargar cosas a ese hilo (búscala; no toques los campos de `Form1` desde el hilo del servidor).
- EL QR: un generador propio de QR (no hay en el programa). Puedes portar el «QR Code generator library» de Project Nayuki (licencia MIT): pon
  su aviso de licencia en la cabecera del archivo y una línea en el documento; nada que se baje de internet al compilar. Dibújalo con SkiaSharp.
- La sección «Teléfono» de Ctrl+F3 (con el aspecto de las demás; regla del 2-12-2026: sin maqueta aparte, se le enseña en capturas): el QR
  grande con «Escanéalo con la cámara de tu teléfono» y cuánto le queda (10 min), el botón «Enlazar otro teléfono», la lista de teléfonos con su
  última conexión y «Quitar» (pide confirmar), el estado de «Música desde la app de Spotify» con «Apagar», y la dirección y la MAC con su
  explicación. Que quepa sin desplazar a 1024x768 (`--prueba-unica` lo comprueba) y que se maneje con los botones de la rocola.
- La función «telefono» de Rocola OS (`RocolaOs.Registra`), ENCENDIDA de fábrica; sin `ROCOLA_OS`, nada de esto existe.
- Cuéntale al dueño (en el informe, para que yo se lo diga): con `http://` la llave viaja sin cifrar por el WiFi del bar.

## El contrato (el archivo `RocolaOs/RocolaOs.MusicaCasa.cs`, IGUAL en los dos encargos; no le añadas nada)
En la pantalla principal de la página, «AHORA SUENA EN LA ROCOLA» dice «puesta por ti desde Spotify» si `SuenaDeLaCasa` y, si no, «pedida por
un cliente» (sin nada sonando: «No suena nada»).
```csharp
// ROCOLA OS (sistema-49, encargos TE y TS): «MUSICA DESDE LA APP DE SPOTIFY». El interruptor que SOLO un telefono enlazado enciende (RocolaOs.Telefono*.cs)
// y que la rocola solo apaga (Ctrl+F3 -> Telefono). VIVE SOLO EN LA MEMORIA: no se guarda en ningun archivo; cada arranque del programa empieza apagado
// (decision del dueno del 4-12-2026, por seguridad). Lo que provoca dentro de la rocola esta en RocolaOs.MusicaCasa*.cs y RocolaOs.Spotify*.cs (encargo TS).
using System;

namespace Rocola
{
    internal static class RocolaOsMusicaCasa
    {
        private static volatile bool encendida;
        private static string quien = "";
        private static long desdeMs;
        // encendida de verdad (sin Rocola OS, nunca)
        internal static bool Encendida { get { return encendida && RocolaOs.Activo; } }
        internal static string Quien { get { return quien; } }          // el nombre del telefono que la encendio
        internal static long DesdeMs { get { return desdeMs; } }        // Environment.TickCount64 de cuando se encendio
        internal static event Action Cambio;                            // (en el hilo de quien llama a Enciende o Apaga)
        // lo escribe el encargo TS: true mientras suena una «puesta por la casa» (la pagina del telefono lo dice)
        internal static volatile bool SuenaDeLaCasa;

        internal static void Enciende(string telefono)
        {
            if (encendida || !RocolaOs.Activo) return;
            quien = telefono ?? ""; desdeMs = Environment.TickCount64; encendida = true;
            RocolaOs.Apunta("telefono", "musica desde la app de Spotify: ENCENDIDA desde «" + quien + "»");
            Action c = Cambio; if (c != null) c();
        }
        internal static void Apaga(string porQuien)
        {
            if (!encendida) return;
            encendida = false;
            RocolaOs.Apunta("telefono", "musica desde la app de Spotify: apagada (" + (porQuien ?? "") + ")");
            Action c = Cambio; if (c != null) c();
        }
    }
}
```

## Cómo se prueba
- Compila (0 errores, los 10 avisos de siempre), `ganchos.py` TODO BIEN, `--prueba-unica` 0 mal (la sección nueva cabe sin desplazar).
- Una orden `--prueba-telefono` con las cuentas: el QR (que un lector lo lea: con `zbarimg` si está en la máquina, o comparando con vectores de
  prueba conocidos), las llaves (provisional de un solo uso, caducada, la definitiva, el hash, el tope de intentos, quitar un teléfono, el 6.º
  teléfono), las redes privadas y las que no.
- Una batería nueva `Pruebas/RocolaOs/telefono/prueba.sh`: la rocola entera fuera de pantalla con su servidor, y `curl` haciendo de teléfono
  (enlazar con el QR provisional, la página, cada mando: el volumen sube y se guarda, la noche, el interruptor enciende y se apaga desde la rocola,
  401 sin llave, la llave quitada, la bitácora sin llaves, el .zip sin llaves, reabrir conserva créditos y cola, al reabrir el interruptor vuelve
  apagado). Con el candado, lanzada despegada: `setsid nohup flock -o /root/rocola-trabajo/fase11/pesado.lock bash -c '…; touch MARCA' > LOG 2>&1 < /dev/null &`
  y esperando la marca (no con la tarea de fondo de tu herramienta). Dentro de ese candado no compiles con `flock pesado.lock`.
- La página, vista en Chromium (Playwright está en la máquina) a 400 px y a 1280 px: capturas, sin desbordarse, sin errores de consola.
- La batería `unica` entera (cada MAL comparado con la referencia).
- CAPTURAS para el dueño: la sección «Teléfono» a 1024x768 y 1920x1080 (con QR, con dos teléfonos, con el modo encendido) y la página en el
  teléfono (principal, «Más funciones», bitácora, reabrir). MÍRALAS TÚ antes de entregar.

## El informe
Además de lo de la base: lo hecho de cada decisión, el puerto, cómo se guarda la llave, los números de cada prueba, la ruta de las capturas, lo
que el dueño tiene que hacer (la reserva en el router) y lo que no se puede saber sin el bar (su Xiaomi, su router, el WiFi que separa los
teléfonos del cable). NO toques `AGENTS.md` ni `PENDIENTE.md`.
