// `rocola-xp --prueba-detalles-uso` (23-12-2026): lo de RocolaOs.DetallesUso.cs y las demas fallas que quedaban de la pantalla: el freno de las flechas con
// pulsaciones pegadas, los generos con acento (y su color), el renglon «Cargando canciones…» que cambia, el recorte que no parte un emoji, el globo del
// «¡Lo encontramos!» que ya no se queda sin responder y las nubes del estilo «Anterior», que se sueltan.
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA_NUEVA ROCOLA_RUN=CARPETA ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-detalles-uso
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsPruebaDetallesUso
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-detalles-uso", Form1.RocolaOsPruebaDu); }
    }

    public partial class Form1
    {
        // lo que hace ProcessCmdKey alrededor de g2620: true = la flecha movio
        private bool DuFlecha(Tecla k, bool repetida, long us, int ahora, bool deAntes)
        {
            TeclasLinux.HoraDeLaTecla = us;
            bool sobra = deAntes ? ahora - ultimaFlecha < MsEntreFlechas : RocolaOsFlechaSobra(k, repetida, ahora);
            TeclasLinux.HoraDeLaTecla = 0;
            if (!sobra) ultimaFlecha = ahora;
            return !sobra;
        }
        private static Form1 DuForma()
        {
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            f.ultimaFlecha = 0;
            return f;
        }

        internal static int RocolaOsPruebaDu(string[] args)
        {
            int bien = 0, mal = 0;
            void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

            // ---- las flechas: (hora del nucleo en ms, atendida en ms, repetida, tecla)
            int Cuantas(bool deAntes, params (int us, int ms, bool rep, Tecla k)[] l)
            {
                Form1 g = DuForma(); int b = 1000000, n = 0;
                foreach (var x in l) if (g.DuFlecha(x.k, x.rep, x.us < 0 ? 0 : 5000000000L + x.us * 1000L, b + x.ms, deAntes)) n++;
                return n;
            }
            var pegadas = new[] { (0, 0, false, Tecla.Right), (130, 1, false, Tecla.Right), (260, 2, false, Tecla.Right) };
            Si("tres pulsaciones a 130 ms que la pantalla atiende pegadas (1 ms): pasan " + Cuantas(false, pegadas) + " de 3 (antes, " + Cuantas(true, pegadas) + ")", Cuantas(false, pegadas) == 3 && Cuantas(true, pegadas) == 1);
            var dos = new[] { (0, 0, false, Tecla.Right), (15, 15, false, Tecla.Down) };
            Si("dos flechas distintas a 15 ms: pasan las dos (antes, " + Cuantas(true, dos) + ")", Cuantas(false, dos) == 2);
            var rebote = new[] { (0, 0, false, Tecla.Right), (6, 6, false, Tecla.Right), (13, 13, false, Tecla.Right) };
            Si("el rebote de un contacto (el mismo boton a 6 y 13 ms): cuenta una sola, como antes", Cuantas(false, rebote) == 1 && Cuantas(true, rebote) == 1);
            var tarde = new[] { (0, 0, false, Tecla.Right), (6, 90, false, Tecla.Right) };
            Si("el mismo rebote atendido con 90 ms de atraso: tampoco cuenta (antes contaba " + Cuantas(true, tarde) + ")", Cuantas(false, tarde) == 1);
            var sinHora = new[] { (-1, 0, false, Tecla.Right), (-1, 1, false, Tecla.Right) };
            Si("sin la hora del nucleo, una pulsacion nueva pasa siempre", Cuantas(false, sinHora) == 2);
            var atras = new[] { (5000, 0, false, Tecla.Right), (100, 50, false, Tecla.Right) };
            Si("si el reloj del equipo salta hacia atras, no se tira nada", Cuantas(false, atras) == 2);
            var sostenida = Enumerable.Range(0, 61).Select(i => (i == 0 ? 0 : -1, i == 0 ? 0 : 500 + (i - 1) * 16, i > 0, Tecla.Right)).ToArray();
            Si("el boton mantenido (60 repeticiones a 16 ms): " + Cuantas(false, sostenida) + " pasos, los mismos que antes", Cuantas(false, sostenida) == Cuantas(true, sostenida) && Cuantas(false, sostenida) <= 26);
            var mezcla = new[] { (0, 0, false, Tecla.Right), (-1, 20, true, Tecla.Right), (100, 25, false, Tecla.Left), (-1, 30, true, Tecla.Left) };
            Si("repeticion y pulsacion nueva mezcladas: se frena la repeticion, no la nueva", Cuantas(false, mezcla) == 2);

            // ---- el tope del menu del ROJO (el mismo de ROJO + ABAJO): 6 en 30 s y, pasado, su aviso cabe
            {
                TopeAperturas tope = new TopeAperturas(6, 30000, 700); int abre = 0;
                for (int i = 0; i < 9; i++) if (tope.Pide(100000 + i * 1800)) abre++;
                Si("el menu del ROJO: 9 veces en 15 s, abre " + abre + "; a las demas les contesta «" + RocolaOsT59.Texto("Espera un momento y vuelve a intentarlo") + "»", abre == 6 && RocolaOsT59.Texto("Espera un momento y vuelve a intentarlo") == (RocolaOsVista59.Textos ? "Espera un momento" : "Espera un momento y vuelve a intentarlo"));
            }

            // ---- los generos
            foreach (var (dentro, visto) in new[] { ("Electronica", "Electrónica"), ("Clasica", "Clásica"), ("Gotico", "Gótico") })
                Si("«" + dentro + "» se escribe «" + RocolaOsGenero.Visto(dentro) + "», con su mismo color", RocolaOsGenero.Visto(dentro) == visto && RocolaOsGenero.Interno(visto) == dentro
                    && ColorDeEtiqueta(visto) == ColorDeEtiqueta(dentro) && GenreLabel(visto) == dentro && GenreLabel(dentro) == dentro);
            string[] otros = { "Rock", "Hip-Hop", "K-Pop", "Navidad", "Otros", "", null };
            Si("los demas quedan igual", otros.All(o => ReferenceEquals(RocolaOsGenero.Visto(o), o) && ReferenceEquals(RocolaOsGenero.Interno(o), o)));
            Si("la pastilla de la pared: la de «Electronica» mide lo de «Electrónica»", RocolaOsPgHornea("Electronica", "DejaVu Sans", 8f).Width >= RocolaOsPgHornea("Pop", "DejaVu Sans", 8f).Width + 20);

            // ---- el recorte
            string familia = "Los \U0001F468\u200D\U0001F469\u200D\U0001F467 de Mexico \U0001F1F2\U0001F1FD y cafe\u0301 \U0001F44B\U0001F3FD fin";
            var trozos = new List<int>(); for (int i = 0; i < familia.Length;) { trozos.Add(i); i += System.Globalization.StringInfo.GetNextTextElementLength(familia, i); }
            trozos.Add(familia.Length);
            bool sano = true, nada = true;
            for (int n = 0; n <= familia.Length + 2; n++) { int c = RocolaOsCorte.Sano(familia, n); if (!trozos.Contains(c) || c > n) sano = false; if (trozos.Contains(n) && c != n) nada = false; }
            Si("recortar por cualquier lado (familia, bandera, acento suelto y tono de piel) nunca parte un caracter", sano);
            Si("si el corte ya caia entre dos caracteres, no se mueve", nada);
            Si("con letras normales corta donde se le dice", RocolaOsCorte.Sano("La Ñoña y el Pingüino", 7) == 7 && RocolaOsCorte.Sano("abc", 9) == 3 && RocolaOsCorte.Sano(null, 3) == 0 && RocolaOsCorte.Sano("abc", 0) == 0);
            using (Rocola.Nativo.Letra le = Rocola.Nativo.Letra.EnPuntos("DejaVu Sans", 14f, true))
            {
                bool roto = false; string largo = "El Fiestón \U0001F600\U0001F601\U0001F602\U0001F603\U0001F604\U0001F605\U0001F606\U0001F607\U0001F608\U0001F609\U0001F60A\U0001F60B»";
                for (float w = 60f; w < 420f; w += 1f)
                    foreach (string r in RocolaOsDudasCorta(largo, 1, le, Rocola.Nativo.AjusteLetra.DelSistema, w))
                        for (int i = 0; i < r.Length; i++) if (char.IsHighSurrogate(r[i]) && (i + 1 >= r.Length || !char.IsLowSurrogate(r[i + 1]))) roto = true;
                Si("el aviso de una cancion con doce emojis, recortado a 360 anchos: ninguno partido", !roto);
                // (el revisor, g2670 a g2672) una sola palabra de emojis que no cabe: «Ahora suena» en dos renglones, la ficha de «En esta rocola» y su cita
                string solo = "\U0001F600\U0001F601\U0001F602\U0001F603\U0001F604\U0001F605\U0001F606\U0001F607\U0001F608\U0001F609\U0001F60A\U0001F60B"; int partidos = 0, cortados = 0;
                bool Roto(string r) { for (int i = 0; i < r.Length; i++) { if (char.IsHighSurrogate(r[i])) { if (i + 1 >= r.Length || !char.IsLowSurrogate(r[i + 1])) return true; i++; } else if (char.IsLowSurrogate(r[i])) return true; } return false; }
                for (int w = 24; w < 260; w++)
                {
                    string arriba, abajo; PartirNow(solo, le, w, 24, out arriba, out abajo);
                    if (arriba.Length > 0 && abajo.Length > 0) cortados++;
                    if (arriba + abajo != solo || Roto(arriba) || Roto(abajo)) partidos++;
                    string uno = AcortaPorPalabras(Rocola.Nativo.AjusteLetra.DelSistema, solo, le, w, null), cita = AcortaCita(Rocola.Nativo.AjusteLetra.DelSistema, "Lo mas pedido: \u00ab" + solo + "\u00bb", le, w + 60, null);
                    if (uno != solo) cortados++;
                    if (Roto(uno) || Roto(cita)) partidos++;
                }
                Si("una sola palabra de doce emojis en 236 anchos («Ahora suena», la ficha y su cita): " + cortados + " cortes y " + partidos + " partidos", cortados > 100 && partidos == 0);
            }

            // ---- el renglon «Cargando canciones…»
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                f.songItems = new List<object>(); f.gpuEnabled = true; f.currentLetter = 'A';
                Album a = new Album { Folder = "::SP::x", Name = "Lo mejor de Alma", Artist = "Alma", Letter = 'A' };
                f.currentAlbum = a;
                Track una = new Track { Path = "spotify:track:0000000000000000000001", Title = "Volver", Artist = "Alma", Album = "x" };
                lock (RocolaOsSpotifyCatalogoNombres.PorRuta) RocolaOsSpotifyCatalogoNombres.PorRuta[una.Path] = "Volver";   // (como al llegar de Spotify)
                f.songList = PlVista(new[] { "x" }, 0, false, -1, new int[0], 0, 600, 300, 30);
                f.songList.GetCount = () => f.songItems.Count;
                f.songList.GetText = i => f.RocolaOsD59Nombre(i, ReferenceEquals(f.songItems[i], una) ? una.Title : f.songItems[i].ToString());
                f.songList.PageStart = 0; f.songList.Sel = -1;
                (string, ulong) Ve() { return (f.songList.GetText(0), f.songList.PlHuella(f.songList.BakeGpuListLayer(false))); }
                f.songItems.Add(rocolaOsFichaFila); PonTextoFila(1);
                var cargando = Ve(); string t0 = f.RocolaOsD59DatosDorado; int n0 = f.RocolaOsD59Cuantas;
                PonTextoFila(2); f.RocolaOsFichaFilaRepinta();
                var sinRed = Ve();
                f.songItems.Clear(); f.songItems.Add(una); f.songList.OlvidaPagina(); f.songList.Datos++;
                var lista = Ve(); string t1 = f.RocolaOsD59DatosDorado;
                Si("el titulo del dorado: «" + t0 + "» mientras carga y «" + t1 + "» al llegar una (antes «1 canción» las dos veces, sin rehacerse)", t0 == "Las más conocidas" && t1 == "1 canción · Las más conocidas" && n0 == 0 && f.RocolaOsD59Cuantas == 1);
                f.songItems.Clear(); f.songItems.Add(rocolaOsFichaFila); PonTextoFila(1); f.RocolaOsFichaFilaRepinta();
                var otra = Ve();
                Si("el renglon: «" + cargando.Item1 + "» -> «" + sinRed.Item1 + "» -> «" + lista.Item1 + "» -> «" + otra.Item1 + "»",
                    cargando.Item1 == "Cargando canciones…" && sinRed.Item1 == RocolaOsSpDisp.Aviso && lista.Item1 == "Volver" && otra.Item1 == cargando.Item1);
                Si("y lo pintado cambia con el (tres dibujos distintos y el primero otra vez)", cargando.Item2 != sinRed.Item2 && sinRed.Item2 != lista.Item2 && lista.Item2 != cargando.Item2 && otra.Item2 == cargando.Item2);
            }

            // ---- «¡Lo encontramos!» sin las 8 a que volver
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                f.startupClosing = true; f.asistenteVisible = true; f.asistenteInicioTick = 7; f.advInicio = 7; f.advOn = true; f.advP = AdvP.Acierto; f.asistenteMision = 0;
                f.asistenteAdiosTick = 1;
                bool antes = f.RocolaOsAdvAbierta;
                f.RocolaOsAdvReabre();
                Si("«¡Lo encontramos!» y no hay que abrir ni las 8 a que volver: el globo se cierra (antes, 45 s sin responder)", antes && !f.RocolaOsAdvAbierta && !f.advOn && !f.asistenteVisible);
                f.asistenteVisible = true; f.asistenteInicioTick = 7; f.advInicio = 7; f.advOn = true; f.advP = AdvP.Pregunta;
                f.RocolaOsAdvReabre();
                Si("en una pregunta no cierra nada", f.RocolaOsAdvAbierta);
            }

            // ---- las nubes del estilo «Anterior»
            {
                float[] c = new float[RocolaOsNubesAtlas.Colores]; for (int i = 0; i < c.Length; i++) c[i] = .1f + i * .02f;
                RocolaOsNubesAtlas.TenirAqui(c);
                uint p = RocolaOsNubesAtlas.Punto(3, 200, 70), q = RocolaOsNubesAtlas.Punto(0, 500, 90); bool cargado = RocolaOsNubesAtlas.Cargado;
                bool solto = RocolaOsNubesAtlas.Suelta() && !RocolaOsNubesAtlas.Cargado && !RocolaOsNubesAtlas.Lista && RocolaOsNubesAtlas.Libre;
                RocolaOsNubesAtlas.TenirAqui(c);
                Si("las nubes del estilo «Anterior» se sueltan y, si hacen falta otra vez, salen iguales", cargado && solto && p == RocolaOsNubesAtlas.Punto(3, 200, 70) && q == RocolaOsNubesAtlas.Punto(0, 500, 90));
                RocolaOsNubesAtlas.Suelta();
            }

            Console.WriteLine();
            Console.WriteLine("prueba-detalles-uso: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
