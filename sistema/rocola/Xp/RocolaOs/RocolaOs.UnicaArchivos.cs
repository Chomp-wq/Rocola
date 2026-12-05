// ROCOLA OS (ventana unica de ajustes): LA SECCION «ARCHIVOS» (la maqueta, S[7]; REDISENO_AJUSTES/PROPUESTA.md; rehecha el 4-12-2026, encargo AR, con la
// maqueta OBRA_49/maquetas/archivos). Antes eran tres pestanas (Datos, Memoria USB, Papelera) con una lista y una fila de botones; ahora es UN gestor como
// el de una distribucion de Linux de escritorio: sin pestanas, con los LUGARES a la izquierda (los datos de la rocola, la musica de la rocola -solo para
// mirar-, cada memoria USB con su nombre y su sitio libre, y la papelera), la ruta tocable arriba, los archivos con su icono (o en lista), los botones con
// su dibujito abajo y una sola linea de estado. El gestor entero esta en RocolaOs.ArchivosGestor.cs (el que decide) y RocolaOs.ArchivosGestorPiezas.cs
// (lo que se pinta); la logica de siempre (RocolaOs.Archivos.cs: las rutas que no salen de su raiz, los enlaces, las llaves que nunca se ensenan enteras y
// se guardan 0600, la papelera de 30 dias y su tope) y los dialogos de siempre (RocolaOsAbreTexto, RocolaOsPideNombre y RocolaOsConfirma) no cambian.
// Aqui solo queda lo que une el gestor con la ventana: el registro de la seccion, lo que se hace al cerrarla y lo que se hace al acabar una copia.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly Color unicaArOro = Color.FromArgb(255, 196, 120), unicaArAzul = Color.FromArgb(150, 190, 255), unicaArRojo = Color.FromArgb(255, 150, 140);

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsUnicaRegistraArchivos()
        {
            UnicaRegistra(new UnicaSeccion
            {
                Id = "archivos", Nombre = "Archivos", Orden = 80, Color = unicaArOro,
                Subtitulo = "Solo lo de la rocola: sus datos, las memorias USB y la papelera.",
                Tarjetas = (f, u, p) => f.UnicaArchivosTarjetas(u),
                AlCerrar = f => f.UnicaArchivosAlCerrar(),
            });
        }

        private static string unicaArDirDatos;   // donde se estuvo por ultima vez en los datos (a ahi va «Copiar a los datos»)
        private static bool unicaArMontoUsb;     // se miraron las USB con la ventana abierta (hay que desmontar al cerrar)
        private void UnicaArchivosAlCerrar()
        {
            unicaArDirDatos = null;
            // con una copia de musica en marcha la USB se queda montada (la copia la sigue leyendo; se desmonta cuando acabe); y la musica ya copiada entra en
            // la pared ahora que se cierra la ventana
            RocolaOsMusicaCopia c = RocolaOsMusicaCopia.Actual;
            if (c != null && c.Corriendo) return;
            RocolaOsArchivosSueltaUsb();
            try { RocolaOsMusicaEscanea("al cerrar la ventana"); } catch (Exception ex) { RocolaOs.Falla(RocolaOsArchivos.Nombre, "actualizar la biblioteca", ex); }
        }
        // al acabar una copia de musica (en la pantalla): la biblioteca, si la rocola esta libre, y la USB fuera si la ventana ya no esta
        internal void RocolaOsMusicaAlTerminar()
        {
            RocolaOsMusicaLatido();
            RocolaOsArchivosSueltaUsb();
        }
        // (revision 51, D2) la USB que monto la ventana se suelta cuando ya nada la usa: ni con una copia en marcha ni con «Guardar la bitacora» escribiendola (la guarda
        // la tiene montada con escritura y desmontarla por debajo la cortaria); si no se pudo, el latido de «archivos» lo vuelve a intentar
        internal void RocolaOsArchivosSueltaUsb()
        {
            if (!unicaArMontoUsb || ajustesAbiertos) return;
            RocolaOsMusicaCopia c = RocolaOsMusicaCopia.Actual;
            if ((c != null && c.Corriendo) || RocolaOsGuardaUsb.Corriendo) return;
            unicaArMontoUsb = false;
            try { RocolaOsArchivos.Desmonta(); } catch { }
        }

        // una sola tarjeta SIN tarjeta (plana): el gestor ocupa toda la pagina
        private UnicaTarjeta[] UnicaArchivosTarjetas(UnicaCtx u)
        {
            UnicaTarjeta t = UnicaTarjeta.Nueva("", unicaArOro, -1, new UnicaFilaGestor { Nombre = "gestor de archivos", F = this, Separacion = 0 });
            t.Plana = true;
            return new[] { t };
        }
    }
}
