// LOS ARREGLOS DE 1024x768 (la 55, EXT4; decision del dueno del 15-12-2026: «Dejar el bar a 1280x1024 y arreglar de todos modos lo que se ve mal a 1024x768»;
// la revision, en /root/rocola-trabajo/v55/VIS/EXT3/LEEME.md, puntos 1 a 6). Funcion «pantalla_1024», encendida de fabrica (pantalla_1024=0 en rocola_os.txt
// = como antes, para las pruebas que comparan; vale al reabrir la rocola). REGLA DE ORO: a 1280x1024 (y a cualquier medida que no sea la chica) la rocola
// sale BYTE A BYTE igual: todo lo de aqui solo actua con la pantalla chica (RocolaOsP1024.Chica: menos de 900 px de alto y menos de 1180 de ancho, la misma
// «angosta» con que XP decide las instrucciones justas de arriba, helpJusta = W < 1180). Sin ROCOLA_OS, XP tal cual. Ganchos g1690-g1699.
//   1. la letra chica de las instrucciones de arriba (Mover / Entrar / Volver) y de las de abajo del buscador (Mover / Poner / Cerrar): un par de puntos mas
//      (g1690, g1691, g1692); y los contadores de la barra de letras («2.4k») se esconden si su letra queda por debajo de lo que se lee (g1693);
//   2. el globo de la ayuda con la estrella: «¿Qué quieres hacer?» se achica lo justo para caber en UN renglon y no se encima con el texto de abajo (g1694);
//   3. las tarjetas del buscador: sin el renglon de la duracion («3 canciones», «2:30») a la derecha del rotulo, tan chico a esta medida: va en el renglon
//      de abajo, con el artista (el cambio esta en RocolaOs.BuscadorLetraGrande.cs);
//   4. «A CONTINUACION»: la tarjeta crece hacia la izquierda, hasta donde el titulo de la que suena conserva sus 240 px, para que el nombre de la que sigue quepa
//      entero (g1695); si aun asi no cabe, sigue corriendo como cinta, como siempre;
//   5. «Esa cancion ya va seguida»: NO SE CAMBIA (en la revision de EXT3 se vio a medio entrar, con los 64 px que recorre al llegar; ya parado queda a 18 px
//      del borde, como los demas avisos);
//   6. Ctrl+F3: no se cambia (cabe sin desplazar: --prueba-unica a 1024x768).
using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;

namespace Rocola
{
    internal static class RocolaOsP1024
    {
        internal const string Funcion = "pantalla_1024";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "la rocola a 1024x768 se ve mejor: la letra chica de los botones y del pie un poco mas grande, el globo de la ayuda en un renglon, las tarjetas del buscador sin la duracion a la derecha y «A CONTINUACION» mas ancha (EXT3, 15-12-2026); a 1280x1024 igual que siempre; vale al reabrir la rocola",
                DeFabrica = true,
            });
        }

        // ¿la pantalla es la chica? (alto menor de 900 y ancho menor de 1180). Se mira con el tamano de la ventana; el interruptor se lee una vez (vale al reabrir).
        private static int interruptor = -1;
        internal static bool Chica
        {
            get
            {
                Form1 f = RocolaOs.LaRocola;
                if (f == null || !RocolaOs.Activo) return false;
                if (interruptor < 0) interruptor = RocolaOs.Encendida(Funcion) ? 1 : 0;
                if (interruptor == 0) return false;
                Size s = f.ClientSize;
                return s.Height > 0 && s.Height < 900 && s.Width < 1180;
            }
        }

        // los puntos de mas de la letra chica de los botones de arriba: 9,5 pt -> 10,5 pt
        internal static float PuntosPie(float pt) { return Chica ? pt + 1f : pt; }
        // y los pixeles de mas de la de abajo del buscador (12 px a la escala .8 -> 13,5 px)
        internal static float PxAyuda(float px) { return Chica ? px + 1.5f : px; }

        // el texto de la cuenta de una letra de la barra, o nada si a esta medida su letra queda demasiado chica para leerse (menos de 7 puntos)
        internal static string Cuenta(string texto, Letra f)
        {
            if (f != null && f.Puntos < 7f && Chica) return "";
            return texto;
        }

        // el titulo del globo de la ayuda, en un renglon: la misma letra si cabe; si no, la que quepa (en la pantalla chica); una sola copia guardada
        private static Letra tituloAyuda; private static float tituloAyudaTam = -1f; private static string tituloAyudaFam;
        internal static Letra TituloAyuda(Letra titulo, string texto, float ancho)
        {
            if (titulo == null || !Chica) return titulo;
            try
            {
                float w = TextoGdiPlus.Mide(texto, titulo, AjusteLetra.Suave, new SizeF(0, 0), null).Width;
                if (w <= ancho - 2f) return titulo;
                float tam = Math.Max(16f, titulo.Tamano * (ancho - 4f) / w);
                if (tituloAyuda == null || tituloAyudaTam != tam || tituloAyudaFam != titulo.Familia)
                {
                    if (tituloAyuda != null) tituloAyuda.Dispose();
                    tituloAyuda = Letra.EnPixeles(titulo.Familia, tam, titulo.Negrita, titulo.Cursiva, titulo.Subrayada);
                    tituloAyudaTam = tam; tituloAyudaFam = titulo.Familia;
                }
                return tituloAyuda;
            }
            catch (Exception ex) { RocolaOs.Falla("pantalla_1024", "el titulo del globo de la ayuda", ex); return titulo; }
        }
    }

    public partial class Form1
    {
        // «A CONTINUACION»: el borde izquierdo de la tarjeta. 'left' es el de XP; en la pantalla chica se corre hacia la izquierda, hasta donde el titulo de la que suena
        // conserva sus 240 px, lo que haga falta para que el nombre de la que sigue quepa entero. Lo medido se recuerda (nada por cuadro).
        private string rocolaOsP1024Next; private float rocolaOsP1024Px = -1f; private int rocolaOsP1024Right = -1, rocolaOsP1024Izq;
        private int RocolaOsSiguienteIzq(int left, int right, int top)
        {
            if (!RocolaOsP1024.Chica) return left;
            try
            {
                string next = TextoSiguiente();
                if (next.Length == 0 || progress == null) return left;
                float px = Math.Max(12f, Math.Min(20f, Math.Max(0, progress.Top - top - 4) * .40f));
                int piso = lblNowTop.Left + 240;
                if (!(rocolaOsP1024Next == next) || rocolaOsP1024Px != px || rocolaOsP1024Right != right)
                {
                    using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(Letras.SinRemates, px, true))
                    {
                        float w = AnchoLejos(AjusteLetra.SuaveAjustada, next, f);
                        rocolaOsP1024Izq = Math.Max(piso, right - ((int)Math.Ceiling(w) + 24 + 6));
                    }
                    rocolaOsP1024Next = next; rocolaOsP1024Px = px; rocolaOsP1024Right = right;
                }
                return Math.Min(left, rocolaOsP1024Izq);
            }
            catch (Exception ex) { RocolaOs.Falla("pantalla_1024", "«A CONTINUACION» mas ancha", ex); return left; }
        }
    }
}
