// LAS CUENTAS DEL ESTADO VIVO Y DE LA FILA (la 59): rocola-xp --prueba-estado-vivo. Con la rocola entera, en Pruebas/RocolaOs/estado-vivo/prueba.sh.
// Escribe solo en ROCOLA_DATOS (una carpeta de prueba).
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsEstadoVivoPruebaRegistra() { RocolaOsOrdenes.ConHilos("--prueba-estado-vivo", RocolaOsEstadoVivoPrueba); }

        private static int RocolaOsEstadoVivoPrueba(string[] args)
        {
            int mal = 0;
            Action<string, bool> si = (que, v) => { Console.WriteLine((v ? "BIEN  " : "MAL   ") + que); if (!v) mal++; };
            Action<Form1, string, object> pon = (f, k, v) => typeof(Form1).GetField(k, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, v);
            if (!RocolaOs.Activo) { Console.WriteLine("MAL   falta ROCOLA_OS=1"); return 1; }

            // ---------- el archivo cortado
            string ruta = RocolaOs.Datos("prueba_estado_vivo.txt");
            Func<int, int, DateTime, string> texto = delegate (int cr, int filas, DateTime t)
            {
                string s = "ROCOLA-ESTADO v1\r\nts=" + t.Ticks + "\r\ncreditos=" + cr + "\r\nsonando=S|/m/0.mp3\r\n";
                for (int i = 1; i <= filas; i++) s += "cola=S|/m/cancion numero " + i + ".mp3\r\n";
                return s;
            };
            Func<string[], string> que = delegate (string[] l)
            {
                if (l == null) return "nada";
                int c = 0; string cr = "?"; foreach (string s in l) { if (s.StartsWith("cola=")) c++; if (s.StartsWith("creditos=")) cr = s.Substring(9); }
                return cr + "/" + c;
            };
            DateTime ya = DateTime.Now;
            string viejo = texto(13, 4, ya), nuevo = RocolaOsEstadoMarca(texto(13, 4, ya)), copia = RocolaOsEstadoMarca(texto(13, 3, ya));
            File.WriteAllText(ruta, viejo); File.WriteAllText(ruta + ".bak", copia);
            si("uno de la 58, sin renglon final: se lee igual (" + que(RocolaOsEstadoLee(ruta)) + ")", que(RocolaOsEstadoLee(ruta)) == "13/4");
            File.WriteAllText(ruta, nuevo);
            si("uno entero de ahora: se lee ese y no la copia (" + que(RocolaOsEstadoLee(ruta)) + ")", que(RocolaOsEstadoLee(ruta)) == "13/4");
            int buenas = 0, cortes = 0;
            for (int n = "ROCOLA-ESTADO v1\r\n".Length; n < nuevo.Length - 2; n++)   // (cortado en CUALQUIER letra)
            { cortes++; File.WriteAllText(ruta, nuevo.Substring(0, n)); if (que(RocolaOsEstadoLee(ruta)) == "13/3") buenas++; }
            si("cortado en cualquier letra: la copia (" + buenas + " de " + cortes + ")", buenas == cortes);
            File.WriteAllText(ruta, nuevo.Substring(0, 90) + new string('\0', 40) + nuevo.Substring(130));
            si("con ceros a la mitad: la copia (" + que(RocolaOsEstadoLee(ruta)) + ")", que(RocolaOsEstadoLee(ruta)) == "13/3");
            string moneda = RocolaOsEstadoMarca(texto(17, 4, ya));
            File.WriteAllText(ruta, moneda.Substring(0, moneda.IndexOf("cancion numero 2")));
            si("cortado al guardar una moneda: no se pierden sus 4 creditos (" + que(RocolaOsEstadoLee(ruta)) + ")", que(RocolaOsEstadoLee(ruta)) == "17/3");
            File.WriteAllText(ruta + ".bak", RocolaOsEstadoMarca(texto(9, 9, ya.AddDays(-3))));
            si("cortado y la copia es de otra noche: lo que quedo (" + que(RocolaOsEstadoLee(ruta)) + ")", que(RocolaOsEstadoLee(ruta)) == "17/2");
            File.WriteAllText(ruta + ".bak", viejo);
            si("cortado y la copia es de la 58: la copia (" + que(RocolaOsEstadoLee(ruta)) + ")", que(RocolaOsEstadoLee(ruta)) == "17/4");
            try { File.Delete(ruta + ".bak"); } catch { }
            si("cortado y sin copia: lo que quedo (" + que(RocolaOsEstadoLee(ruta)) + ")", que(RocolaOsEstadoLee(ruta)) == "17/2");
            try { File.Delete(ruta); } catch { }

            // ---------- la fecha de 1970
            DateTime f70 = new DateTime(1970, 1, 1, 0, 5, 0), hace = DateTime.Now.AddDays(-2);
            si("guardado en 1970 y ya con hora: cuenta como de ahora", Math.Abs((RocolaOsEstadoFecha(f70) - DateTime.Now).TotalMinutes) < 1);
            si("guardado hace dos dias: con su fecha (se descarta como siempre)", RocolaOsEstadoFecha(hace) == hace);

            // ---------- «Repetir la lista» en la fiesta: los topes
            string antes = RocolaOs.Ajuste(RocolaOsFiestaClaveHasta) ?? "", libre = RocolaOs.Ajuste(RocolaOsFiestaClaveLibre) ?? "";
            RocolaOs.PonAjuste(RocolaOsFiestaClaveHasta, DateTime.Now.AddHours(3).ToString("yyyy-MM-dd HH:mm")); RocolaOs.PonAjuste(RocolaOsFiestaClaveLibre, "1");
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                pon(f, "queue", new List<PlayItem>()); pon(f, "c59ModosLeidos", true);
                Func<int, PlayItem> cancion = i => new PlayItem { Song = new Track { Path = "/m/" + i + ".mp3", Title = "C" + i } };
                for (int i = 0; i < 80; i++) { PlayItem p = cancion(i); f.TfDe(p, true).Tel = true; f.queue.Add(p); }
                AddResult r; int entran = 0;
                Func<bool> cabe = delegate   // (¿el invitado puede? sin llegar a AddItem: con la fila llena, RocolaOsFiestaPone avisa)
                {
                    f.rocolaOsFiestaLlena = false;
                    try { f.RocolaOsFiestaPone(cancion(1000 + entran), out r); } catch { }
                    return !f.rocolaOsFiestaLlena;
                };
                si("sin repetir, con 80 en la fila: llena, como siempre", !cabe());
                pon(f, "c59Repetir", 1);
                while (entran < 60 && cabe()) { PlayItem p = cancion(500 + entran); f.TfDe(p, true).NoDevuelve = true; f.queue.RemoveAll(x => x.Song.Path.Length >= "/m/1000.mp3".Length); f.queue.Add(p); entran++; }
                si("con «Repetir la lista» y 80 del dueno: caben 30 de los invitados (" + entran + ") y la 31 avisa", entran == 30 && f.queue.Count == 110);
                si("lo que pone el dueno sigue topado en 80 (cuenta " + f.TfFilaVa + " de " + TfFilaMax + ")", f.TfFilaVa == 80 && TfFilaMax == 80);
            }
            RocolaOs.PonAjuste(RocolaOsFiestaClaveHasta, antes); RocolaOs.PonAjuste(RocolaOsFiestaClaveLibre, libre);

            // ---------- el infinito: cada cuantas toca una navidena, tras un corte de luz
            {
                string h = RocolaOs.Datos(RocolaOsInfArchivoHistorial); byte[] habia = File.Exists(h) ? File.ReadAllBytes(h) : null;
                Func<Form1> una = delegate { Form1 x = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1)); pon(x, "rocolaOsInfVistos", new List<InfVisto>()); pon(x, "rocolaOsInfDesdeNavidena", -1); pon(x, "dataWritesLock", new object()); pon(x, "dataWritesIdle", new ManualResetEvent(true)); return x; };
                // (se guarda en otro hilo: se espera a que lo nuevo este en el archivo)
                Action<string> llego = delegate (string t) { for (int i = 0; i < 150; i++) { try { if (File.Exists(h) && File.ReadAllText(h).Contains(t)) return; } catch { } Thread.Sleep(20); } };
                Form1 a = una(), b = una();
                InfVisto v = RocolaOsInfVistoDe("Una", "Alguien", "/m/una.mp3", ""); v.Ms = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); v.DeInf = true; a.rocolaOsInfVistos.Add(v);
                a.rocolaOsInfDesdeNavidena = 8; a.RocolaOsInfGuardaHistorial();
                llego("#desde_navidena=8\n");
                b.RocolaOsInfLeeHistorial();
                si("tras un corte de luz van 8 desde la ultima navidena (" + b.rocolaOsInfDesdeNavidena + ") y el historial se lee igual (" + b.rocolaOsInfVistos.Count + ")", b.rocolaOsInfDesdeNavidena == 8 && b.rocolaOsInfVistos.Count == 1);
                v.Ms -= 13L * 3600000; a.RocolaOsInfGuardaHistorial();
                llego("\n" + v.Ms.ToString() + "\t");
                Form1 c = una(); c.RocolaOsInfLeeHistorial();
                si("de otra noche: empieza a media vuelta, como siempre (" + c.rocolaOsInfDesdeNavidena + ")", c.rocolaOsInfDesdeNavidena == -1);
                try { if (habia == null) File.Delete(h); else File.WriteAllBytes(h, habia); File.Delete(h + ".bak"); } catch { }
            }

            // ---------- el infinito: con nada sonando y las pensadas ya viejas, piensa otra vez
            {
                string on = RocolaOs.Ajuste(RocolaOsInfClaveOn) ?? "", f12 = RocolaOs.Ajuste(RocolaOsTelefonoPedir.Clave) ?? "";
                RocolaOs.PonAjuste(RocolaOsInfClaveOn, "1"); RocolaOs.PonAjuste(RocolaOsTelefonoPedir.Clave, "1");
                Func<bool, Form1> una = delegate (bool pensando)
                {
                    Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                    pon(f, "queue", new List<PlayItem>()); pon(f, "rocolaOsInfVistos", new List<InfVisto>()); pon(f, "rocolaOsInfHistLeido", true); pon(f, "rocolaOsInfCerrojo", new object());
                    pon(f, "rocolaOsInfPensadas", new List<InfEleccion>()); pon(f, "rocolaOsInfTachadas", new HashSet<string>()); pon(f, "rocolaOsInfNoEstan", new HashSet<string>());
                    pon(f, "rocolaOsInfRechazados", new Dictionary<string, long>()); pon(f, "rocolaOsInfDespierta", new AutoResetEvent(false)); pon(f, "rocolaOsInfHilo", new Thread(delegate () { }));
                    f.rocolaOsInfPensadas.Add(new InfEleccion { Pieza = new InfPieza { Titulo = "Vieja", Artista = "De antes", Ruta = "/no/existe/vieja.mp3", ArtKey = "a", TitKey = "v" } });
                    f.rocolaOsInfPensadasFirma = "lo de antes"; f.rocolaOsInfPensando = pensando;
                    return f;
                };
                foreach (bool pensando in new[] { false, true })
                {
                    Form1 f = una(pensando); string falla = "";
                    try { f.RocolaOsInfLatido(); } catch (Exception ex) { falla = " (" + ex.GetType().Name + ")"; }
                    si("callada y las pensadas viejas" + (pensando ? ", mientras ya pensaba otra" : "") + ": se tiran (" + f.rocolaOsInfPensadas.Count + ") y piensa otra vez, de prisa" + falla,
                        f.rocolaOsInfPensadas.Count == 0 && f.rocolaOsInfPedido != null && f.rocolaOsInfPedido.Callada && f.rocolaOsInfPedido.Vez == f.rocolaOsInfPensadasVez);
                    if (pensando) { f.rocolaOsInfVezPensando = f.rocolaOsInfPensadasVez - 1; si("y lo que se estaba pensando se suelta al momento", f.RocolaOsInfSuelta); f.rocolaOsInfVezPensando++; si("(si el pedido es el mismo, no)", !f.RocolaOsInfSuelta); }
                    // lo que se solto acaba (pensando = false) y el hilo recoge el pedido nuevo: mientras lo piensa, el latido no debe encargar otro (no sabria lo que
                    // va a salir de este: la misma cancion o el mismo artista dos veces)
                    f.rocolaOsInfPensando = false; InfPedido va = f.RocolaOsInfRecoge();
                    try { f.RocolaOsInfLatido(); } catch { }
                    si("mientras piensa el pedido nuevo no se encarga otro igual", va != null && f.rocolaOsInfPedido == null);
                    f.rocolaOsInfPedido = null; f.rocolaOsInfPensando = true; f.RocolaOsInfRecoge();
                    si("si el pedido se retiro antes de recogerlo, no se queda «pensando» para siempre", !f.rocolaOsInfPensando);
                }
                // la de repuesto que el dueno ya quito de la lista
                Form1 g = una(false); InfEleccion rep = new InfEleccion { Pieza = new InfPieza { Titulo = "R", Artista = "R", Ruta = "/m/r.mp3", ArtKey = "r", TitKey = "r" } };
                bool antesDe = g.RocolaOsInfYaNo(rep); g.rocolaOsInfTachadas.Add(rep.Pieza.Clave);
                si("la de repuesto que el dueno quito de la lista ya no entra", !antesDe && g.RocolaOsInfYaNo(rep));
                RocolaOs.PonAjuste(RocolaOsInfClaveOn, on); RocolaOs.PonAjuste(RocolaOsTelefonoPedir.Clave, f12);
            }
            Console.WriteLine(mal == 0 ? "PRUEBA ESTADO VIVO: TODO BIEN" : "PRUEBA ESTADO VIVO: " + mal + " MAL");
            return mal;
        }
    }
}
