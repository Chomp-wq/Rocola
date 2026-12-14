// `rocola-xp --prueba-previas-calentador` (la 55, 14-12-2026; RocolaOs.PreviasCalentador.cs): que el calentador de miniaturas acabe aunque las
// previas de 32 px no quepan todas. Mira el sitio libre del almacen (vacio, a medias, lleno, lleno con una mas y vuelto a abrir desde el archivo)
// y la regla del censo (las miniaturas del disco siempre; las previas solo hasta llenar el sitio). No necesita ROCOLA_OS ni datos: usa una
// carpeta temporal propia y la borra al acabar.
using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsPreviasCalentadorPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-previas-calentador", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-previas-" + Guid.NewGuid().ToString("N"));
            try { Directory.CreateDirectory(dir); Almacen(dir); Censo(); }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static string Identidad(int i) { return i.ToString("x16") + "_256_v2.png"; }

        private static void Almacen(string dir)
        {
#if ROCOLA_GPU
            string pack = Path.Combine(dir, "previews32-v1.bin");
            GpuPreviewStore st = new GpuPreviewStore(pack, 18);   // 18: el minimo que admite el almacen
            byte[] px = new byte[GpuPreviewStore.Bytes];
            Si("el almacen nuevo tiene sitio para 18 (" + st.RocolaOsSitioLibre() + ")", st.RocolaOsCapacidad == 18 && st.RocolaOsSitioLibre() == 18);
            for (int i = 1; i <= 10; i++) { px[0] = (byte)i; st.Save(Identidad(i), px); }
            Si("con 10 guardadas quedan 8 (" + st.RocolaOsSitioLibre() + ")", st.RocolaOsSitioLibre() == 8);
            st.Save(Identidad(3), px);
            Si("guardar otra vez una que ya esta no gasta sitio (" + st.RocolaOsSitioLibre() + ")", st.RocolaOsSitioLibre() == 8);
            for (int i = 11; i <= 18; i++) { px[0] = (byte)i; st.Save(Identidad(i), px); }
            Si("con 18 queda lleno (" + st.RocolaOsSitioLibre() + ")", st.RocolaOsSitioLibre() == 0);
            px[0] = 19; st.Save(Identidad(19), px);
            Si("una mas expulsa a la mas vieja y sigue lleno", st.RocolaOsSitioLibre() == 0 && st.Contains(Identidad(19)) && !st.Contains(Identidad(1)));
            GpuPreviewStore otra = new GpuPreviewStore(pack, 18);
            Si("vuelto a abrir desde el archivo, sigue lleno (" + otra.RocolaOsSitioLibre() + ")", otra.RocolaOsSitioLibre() == 0 && otra.Contains(Identidad(19)));
            GpuPreviewStore grande = new GpuPreviewStore(pack, 64);
            Si("el mismo archivo con un almacen mas grande tiene sitio (" + grande.RocolaOsSitioLibre() + ")", grande.RocolaOsSitioLibre() > 0);
#else
            Si("(sin ROCOLA_GPU no hay almacen de previas)", true);
#endif
        }

        private static void Censo()
        {
            Si("la miniatura del disco que falta cuenta aunque el almacen este lleno", Form1.CabeEnCenso(true, true, 5000, 0));
            Si("una previa con el almacen lleno no cuenta", !Form1.CabeEnCenso(false, true, 0, 0));
            Si("una previa con sitio cuenta", Form1.CabeEnCenso(false, true, 0, 1));
            Si("las previas se apuntan solo hasta llenar el sitio libre (24 de sitio: la 24 no)", Form1.CabeEnCenso(false, true, 23, 24) && !Form1.CabeEnCenso(false, true, 24, 24));
            Si("sin previas (sin tarjeta o sin LOD) no hay tope", Form1.CabeEnCenso(false, false, 9999, 0));
            // Lo que pasaba en el banco: 8 433 discos, todas las miniaturas hechas, el almacen de 1 024 lleno: antes 7 400 por hacer, ahora 0.
            int apuntadas = 0;
            for (int i = 0; i < 8433; i++) if (Form1.CabeEnCenso(false, true, apuntadas, 0)) apuntadas++;
            Si("la biblioteca del banco con el almacen lleno: 0 por hacer (" + apuntadas + ")", apuntadas == 0);
            apuntadas = 0;
            for (int i = 0; i < 8433; i++) if (Form1.CabeEnCenso(false, true, apuntadas, 1024)) apuntadas++;
            Si("con el almacen vacio: 1 024 por hacer y no 8 433 (" + apuntadas + ")", apuntadas == 1024);
        }
    }
}
