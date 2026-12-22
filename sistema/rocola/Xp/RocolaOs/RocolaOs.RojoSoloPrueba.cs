// (la 59, encargo ROJ) `rocola-xp --prueba-rojo-solo`: con menu_rojo=1 ningun texto a la vista ensena una combinacion de botones; con menu_rojo=0 son los de antes, letra por
// letra; la guia de la atraccion dibuja el ROJO solo y el menu (mismos tiempos, misma memoria). La rocola entera la mira Pruebas/RocolaOs/rojo-solo/prueba.sh.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsRojoSoloPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RegistraOrden() { RocolaOsOrdenes.Si("--prueba-rojo-solo", Corre); }

        private static int bien, mal;
        private static void Si(bool ok, string que) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static readonly string[] Combinaciones = { "ROJO +", "Rojo +", "Mantén", "mantén", "flecha roja de", "Rojo apretado", "Rojo redondo apretado", "rojo redondo apretado" };
        private static bool Ensena(string t) { foreach (string c in Combinaciones) if (t.IndexOf(c, StringComparison.Ordinal) >= 0) return true; return false; }

        // todo lo que se lee: nombre -> texto (y para la estrella, sus botones dibujados)
        private static List<KeyValuePair<string, string>> Letreros()
        {
            List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
            Action<string, string> pon = (n, t) => l.Add(new KeyValuePair<string, string>(n, t));
            for (int p = 1; p <= 59; p++)
            {
                if (p > Form1.PasoCierraBuscador && p < Form1.RocolaOsPasoAbre) continue;
                string titulo, texto, teclas;
                if (p < Form1.RocolaOsPasoAbre) Form1.TextosGuia(p, out titulo, out texto, out teclas);
                else Form1.RocolaOsAsistenteTextos(p, out titulo, out texto, out teclas);
                pon("estrella, paso " + p, titulo + " | " + texto + " | " + teclas);
            }
            pon("logro aprender", RocolaOsRojoSolo.LogroAprender); pon("logro cancion", RocolaOsRojoSolo.LogroCancion);
            pon("logro artista", RocolaOsRojoSolo.LogroArtista); pon("logro spotify", RocolaOsRojoSolo.LogroSpotify);
            pon("adios", RocolaOsRojoSolo.Adios); pon("pie de la guia", RocolaOsRojoSolo.PieGuia);
            foreach (string m in Form1.MensajesAtraccion(1234, 4, "Una")) pon("atraccion", m);
            for (int p = 0; p < RocolaOsGuia.Pasos; p++) pon("guia, paso " + (p + 1), RocolaOsGuia.Titulos[p] + " | " + RocolaOsGuia.Explicacion(p));
            return l;
        }
        private static void Menu(bool si) { RocolaOs.PonAjuste(RocolaOsUso.KMenu, si ? "1" : "0"); RocolaOsGuia.MenuRojo = si; }
        private static bool Hay(List<KeyValuePair<string, string>> l, string t) { foreach (var x in l) if (x.Value.IndexOf(t, StringComparison.Ordinal) >= 0) return true; return false; }

        private static int Corre(string[] args)
        {
            Menu(true);
            Si(RocolaOsRojoSolo.Va && RocolaOsRojoSolo.Busca, "de fabrica: menu_rojo y uso_59 encendidos");
            List<KeyValuePair<string, string>> con = Letreros();
            int malos = 0;
            foreach (var x in con)
            {
                bool teclas = x.Key.StartsWith("estrella", StringComparison.Ordinal) && x.Value.Substring(x.Value.LastIndexOf('|')).Contains("+");
                if (Ensena(x.Value) || teclas) { malos++; Console.WriteLine("      combinacion en " + x.Key + ": " + x.Value); }
            }
            Si(malos == 0, "menu_rojo=1: ninguno de los " + con.Count + " letreros ensena una combinacion (ni en los botones dibujados)");
            foreach (string t in new[] { "Aprieta el botón rojo y elige «Buscar» con el verde.", "elige «Ir a una letra» y luego tu letra", "borra, y con la casilla vacía, sale", "¿Buscas una? Aprieta el botón rojo", "¿Primera vez? El rojo abre el menú", "elige «Aprender a moverme»" })
                Si(Hay(con, t), "menu_rojo=1 dice «" + t + "»");

            RocolaOsRojoSolo.RojoAbreMenu = true;
            Si(RocolaOsRojoSolo.PieGuia == "El rojo dos veces: guardar la ayuda", "en los discos el pie dice como guardar la estrella: «" + RocolaOsRojoSolo.PieGuia + "»");
            RocolaOsRojoSolo.RojoAbreMenu = false;

            Menu(false);
            List<KeyValuePair<string, string>> sin = Letreros();
            foreach (string t in new[] {
                "Mantén el botón ROJO y pulsa la flecha de ARRIBA. | B+U", "cambia la letra de arriba. | B+L/R", "Cierra el buscador | Mantén ROJO y pulsa la flecha de ARRIBA. | B+U",
                "Mantén el botón ROJO y pulsa la flecha de ARRIBA. Ahí salen también las canciones de Spotify. | B+U", "para buscar al artista. | B+U", "en la ♫ están los discos y listas de Spotify. | B+L/R",
                "Cuando quieras, pon una canción. Si me necesitas: ROJO + ABAJO.", "Ya va en camino. Si me necesitas otra vez: ROJO + ABAJO.", "El ROJO siempre te regresa. Si me necesitas otra vez: ROJO + ABAJO.",
                "Es de Spotify y suena como las tuyas. Si me necesitas otra vez: ROJO + ABAJO.", "Aquí estaré cuando me necesites: ROJO + ABAJO, o la casilla AYUDA.", "ROJO + ABAJO: guardar la ayuda",
                "¿Buscas una? ROJO + ARRIBA y escríbela", "¿Primera vez? ROJO + ABAJO y te guío", "Rojo redondo apretado y una flecha amarilla.", "Rojo apretado y flecha roja de arriba.", "Rojo apretado y flecha de abajo: te guía la estrella." })
            {
                string[] partes = t.Split(new[] { " | " }, StringSplitOptions.None);
                Si(partes.Length == 1 ? Hay(sin, t) : sin.Exists(x => x.Value.Contains(partes[partes.Length - 2]) && x.Value.EndsWith("| " + partes[partes.Length - 1], StringComparison.Ordinal)), "menu_rojo=0, como antes: «" + t + "»");
            }
            Si(!Hay(sin, "Aprieta el botón rojo") && !Hay(sin, "abre el menú") && !Hay(sin, "Aprieta el rojo"), "menu_rojo=0: ningun letrero nuevo");

            // uso_59=0: el ROJO no cierra el buscador, asi que ese paso sigue diciendo la combinacion
            Menu(true); RocolaOs.PonAjuste(RocolaOsUso.KDetalles, "0");
            { string a, b, c; Form1.TextosGuia(Form1.PasoCierraBuscador, out a, out b, out c); Si(c == "B+U", "uso_59=0: «Cierra el buscador» sigue diciendo ROJO + ARRIBA (es lo unico que lo cierra)"); }
            RocolaOs.PonAjuste(RocolaOsUso.KDetalles, "1");

            // ------------------------------------------------ la guia: mismos tiempos, mismos dibujos, y lo que hace la mano
            bool cortos = true;
            foreach (int p in new[] { 4, 8, 10 })
            {
                RocolaOsGuia.MenuRojo = true; int nuevas = RocolaOsGuia.Explicacion(p).Split(' ').Length;
                RocolaOsGuia.MenuRojo = false; int antes = RocolaOsGuia.Explicacion(p).Split(' ').Length;
                if (nuevas > antes) cortos = false;
                Console.WriteLine("      paso " + (p + 1) + ": " + nuevas + " palabras (antes " + antes + ")");
            }
            Si(cortos, "los pasos 5, 9 y 11 no tienen mas palabras que antes: se leen en el mismo tiempo");
            RocolaOsGuia.MenuRojo = true;
            RocolaOsGuiaItem[] it = new RocolaOsGuiaItem[48];
            foreach (int p in new[] { 4, 8, 10 })
            {
                bool rojo = false, menu = false, verde = false, mas = false, antesDelRojo = false; float fila = 0; int max = 0; bool dentro = true;
                for (double t = 0; t < RocolaOsGuia.Dur[p]; t += 20)
                {
                    int n = RocolaOsGuia.Arma(RocolaOsGuia.Ini[p] + t, 1f, it); max = Math.Max(max, n);
                    bool m = false; float sel = 0;
                    for (int i = 0; i < n; i++)
                    {
                        int id = it[i].Id;
                        if (id == RocolaOsGuia.ROJO_ON) rojo = true;
                        if (id == RocolaOsGuia.ESTRELLA && it[i].A > .9f) m = true;
                        if (id == RocolaOsGuia.OPC_SEL) sel = it[i].Y;
                        if (id == RocolaOsGuia.MAS) mas = true;
                        if (id == RocolaOsGuia.VERDE_ON && menu) verde = true;
                        if (id != RocolaOsGuia.MANO_DEDO && (it[i].X < 0 || it[i].X > RocolaOsGuia.PW || it[i].Y < 0 || it[i].Y > RocolaOsGuia.PH)) dentro = false;
                    }
                    if (m) { menu = true; if (!rojo) antesDelRojo = true; if (verde == false && sel > 0) fila = (sel - 140f) / 40f; }
                }
                int esperada = p == 4 ? 1 : p == 8 ? 0 : 2;
                Si(rojo && menu && !antesDelRojo && verde && !mas, "paso " + (p + 1) + ": un toque al ROJO, sale el menu y se elige con VERDE (sin «+»)");
                Si(Math.Abs(fila - esperada) < .05f, "paso " + (p + 1) + ": la opcion marcada al elegir es la " + (esperada + 1) + " (" + fila.ToString("0.00") + ")");
                Si(dentro && max <= 48, "paso " + (p + 1) + ": nada se sale del cuadro (" + max + " dibujos como mucho)");
            }
            long antesB = GC.GetAllocatedBytesForCurrentThread();
            for (double t = 0; t < RocolaOsGuia.TotalMs; t += 33) RocolaOsGuia.Arma(t, 1f, it);
            Si(GC.GetAllocatedBytesForCurrentThread() == antesB, "cada cuadro de la guia no pide memoria");
            Si(RocolaOsGuia.Bytes(1f) < 8 * 1024 * 1024, "los dibujos son los mismos en tamano (" + RocolaOsGuia.Bytes(1f) / 1024 + " KB)");
            RocolaOsGuia.MenuRojo = false;

            Console.WriteLine("prueba-rojo-solo: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
