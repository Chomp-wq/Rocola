// LA ORDEN DE PRUEBA DE LOS ARREGLOS DE LA 59 AL CELULAR:
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA ROCOLA_RUN=CARPETA2 ROCOLA_PANTALLA=fuera:1024x768 rocola-xp --prueba-telefono-59 [pagina FICHERO]
// Sin pantalla ni red: cuentas sobre un Form1 sin construir. Con «pagina FICHERO» solo escribe la pagina del telefono (para las pruebas con navegador de
// Pruebas/RocolaOs/telefono/pagina59.js).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsTelPag59Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-telefono-59", Corre); }

        private static int bien, mal;
        internal static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre(string[] a)
        {
            int p = Array.IndexOf(a, "pagina");
            if (p >= 0 && p + 1 < a.Length) { File.WriteAllText(a[p + 1], RocolaOsTelefonoPagina.Principal()); return 0; }
            Si("Rocola OS encendido (hay que correr con ROCOLA_OS=1)", RocolaOs.Activo);
            Si("ROCOLA_DATOS puesto (carpeta de prueba, no la de verdad)", !Form1.CarpetaDatos.StartsWith("/rocola", StringComparison.Ordinal));
            if (mal == 0) Form1.RocolaOsTelPag59(Si);
            Console.WriteLine(bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }

    public partial class Form1
    {
        internal static void RocolaOsTelPag59(Action<string, bool> si)
        {
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            typeof(Form1).GetField("queue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(f, new List<PlayItem>());
            TelPag59Fila(si);
            TelPag59Ajustes(f, si);
        }

        // b9, diseno-bug-1 y bug-3: la fila que se manda al telefono
        [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "solo la prueba: son listas que la rocola ya construye")]
        private static void TelPag59Fila(Action<string, bool> si)
        {
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            List<PlayItem> cola = new List<PlayItem>();
            typeof(Form1).GetField("queue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(f, cola);
            foreach (System.Reflection.FieldInfo c in typeof(Form1).GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                if ((c.Name == "tfSpPedidas" || c.Name == "tfSpFallos" || c.Name == "tfSpQuiere" || c.Name == "tfSpUltima" || c.Name == "rocolaOsInfPensadas") && c.GetValue(f) == null) c.SetValue(f, Activator.CreateInstance(c.FieldType));
                else if (c.FieldType == typeof(object) && c.GetValue(f) == null) c.SetValue(f, new object());   // los candados: el Form1 sin construir no los tiene
            for (int i = 0; i < 30; i++) cola.Add(new PlayItem { IsVideo = false, Song = new Track { Path = "/m/" + i + ".mp3", Title = "03 - Cielito Lindo " + i, Artist = "A" } });
            f.TfDe(cola[0], true).Tel = true;
            string t = "", ideas = "";
            try { t = f.RocolaOsTfEstado(); System.Text.StringBuilder b = new System.Text.StringBuilder(); f.IdeasFila(b); ideas = b.ToString(); }
            catch (Exception ex) { Console.WriteLine("      " + ex.ToString()); }
            si("b9: con 30 en la fila se mandan las 30 (ninguna en «y N mas»)", System.Text.RegularExpressions.Regex.Matches(t, "\"k\":").Count == 30 && t.Contains("\"mas\":0"));
            si("bug-3: los nombres salen sin el numero de pista, en la fila y en la del Inicio", t.Contains("\"t\":\"Cielito Lindo 0\"") && !t.Contains("03 - ") && ideas.Contains("\"t\":\"Cielito Lindo 0\"") && !ideas.Contains("03 - "));
            si("bug-3: el titulo guardado no cambia; uno de Spotify con numero se queda", cola[0].Song.Title == "03 - Cielito Lindo 0" && TelTitulo("7 - Nada", "spotify:track:abc") == "7 - Nada" && TelTitulo("7 - Nada", "/m/x.mp3") == "Nada");
            si("bug-1: la puesta desde un telefono sale «telefono» en la fila del Inicio (antes «cliente»)", ideas.Contains("\"de\":\"telefono\"") && ideas.Contains("\"de\":\"cliente\""));
        }

        // dueno-f3-b1, b2, b3 y b6: lo que sale en «Ajustes» del celular
        private static void TelPag59Ajustes(Form1 f, Action<string, bool> si)
        {
            UnicaCtx u = new UnicaCtx { F = f };
            int mandos = 0, sinSalir = 0, aviso = 0; string cuales = "";
            foreach (UnicaSeccion s in UnicaTodas())
            {
                if (s.Falta) continue;
                List<UnicaTarjeta[]> ts = new List<UnicaTarjeta[]>();
                if (s.Tarjetas != null) for (int p = 0; p < s.NumPestanas; p++) ts.Add(s.Tarjetas(f, u, p));
                if (s.Hojas != null && s.Hoja != null) foreach (string h in s.Hojas) { UnicaHoja uh = s.Hoja(f, u, h); if (uh != null) ts.Add(uh.Tarjetas); }
                TelAjVista v = new TelAjVista { S = s };
                foreach (UnicaTarjeta[] t in ts)
                    if (t != null)
                        foreach (UnicaTarjeta tj in t)
                        {
                            if (tj == null || tj.Filas == null) continue;
                            foreach (UnicaFila fila in tj.Filas)
                            {
                                if (!(fila is UnicaMando) || fila.Oculta) continue;
                                mandos++; if (fila is UnicaFilaInterruptorAviso) aviso++;
                                if (f.TelAjFila(v, tj, fila) == "{\"k\":\"x\"}") { sinSalir++; cuales += " «" + fila.Nombre + "»"; }
                            }
                        }
            }
            si("b1: los " + mandos + " mandos visibles de Ctrl+F3 salen en el celular (ninguno «x»; " + aviso + " de los que empiezan al reabrir)" + cuales, sinSalir == 0 && aviso > 10);

            // poner uno de los que empiezan al reabrir: se guarda y la respuesta avisa
            Dictionary<string, string> q = new Dictionary<string, string> { { "s", "cielo" }, { "p", "0" } };
            int cod; string mal; Action d;
            string ver = f.RocolaOsTelefonoAjustesOrden("prueba", "api/ajustes/ver", q, out cod, out mal, out d);
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(ver ?? "", "\"k\":\"i\",\"n\":\"Cielo vivo\"[^}]*?\"v\":([01])");
            bool hay = m.Success;
            si("b1: «Cielo vivo» sale en Ajustes › Cielo como interruptor", hay);
            if (hay)
            {
                int tI = -1, fI = -1;
                TelAjVista vc = f.TelAjVistaDe("cielo", 0, "", false, out mal);
                for (int i = 0; vc != null && i < vc.T.Length; i++) for (int j = 0; vc.T[i] != null && j < vc.T[i].Filas.Length; j++) if (vc.T[i].Filas[j].Nombre == "Cielo vivo") { tI = i; fI = j; }
                bool antes = RocolaOs.AjusteSiNo("cielo");
                q["t"] = tI.ToString(); q["f"] = fI.ToString(); q["n"] = "Cielo vivo"; q["v"] = antes ? "0" : "1";
                string r = null; string err = "";
                try { r = f.RocolaOsTelefonoAjustesOrden("prueba", "api/ajustes/pon", q, out cod, out mal, out d); } catch (Exception ex) { err = ex.GetType().Name; }
                si("b1: tocarlo desde el celular lo guarda (sin fallo de conversion " + err + ") y responde", r != null && RocolaOs.AjusteSiNo("cielo") == !antes);
                q["v"] = antes ? "1" : "0"; f.RocolaOsTelefonoAjustesOrden("prueba", "api/ajustes/pon", q, out cod, out mal, out d);
            }

            // b2 y b6: la pestana de Telefono
            string letrero = "";
            foreach (int pest in new[] { 0, 1, 2, 3 })
                letrero += f.RocolaOsTelefonoAjustesOrden("prueba", "api/ajustes/ver", new Dictionary<string, string> { { "s", "telefono" }, { "p", pest.ToString() } }, out cod, out mal, out d) ?? "";
            si("b2: el celular no pide escanear un QR que no sale", !letrero.Contains("Escanéalo"));
            si("b6: «La direccion» ya no dice que solo se puede la app de Spotify, el volumen y la noche", !letrero.Contains("sacar la bitácora y el diagnóstico y reabrir") && letrero.Contains("sube canciones"));
            si("b3: «Reabrir ahora» (programa nuevo) esta en la lista de botones del celular y pregunta", TelAjClase("Reabrir ahora") == "conf");
            UnicaFilaLista2 l2 = new UnicaFilaLista2 { Nombre = "lista", Filas = 5 };
            si("b2: la lista de dos renglones sale en el celular solo para mirar", f.TelAjFila(new TelAjVista { S = UnicaTodas()[0] }, null, l2).StartsWith("{\"k\":\"l\",\"el\":false", StringComparison.Ordinal));
            f.TelAjCierra();
        }
    }
}
