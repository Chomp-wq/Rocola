// `rocola-xp --prueba-portada-fija` (spotify-11, spotify-bug-4): la portada de una cancion de la fila o del celular va por el bajador del catalogo:
// como mucho 2 a la vez, y si la primera bajada falla por la red se vuelve a pedir sola (a los 15 s).
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsPortadaFijaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-portada-fija", Corre); }
        private static int Corre(string[] a)
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = (que, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; };
            string dir = Path.Combine(Path.GetTempPath(), "rocola-portada-fija-" + Environment.ProcessId), portadas = Path.Combine(dir, "portadas");
            Directory.CreateDirectory(portadas);
            System.Net.HttpListener l = new System.Net.HttpListener();
            int puerto = 19000 + Environment.ProcessId % 300;
            try
            {
                l.Prefixes.Add("http://127.0.0.1:" + puerto + "/"); l.Start();
                byte[] jpg; using (SKBitmap b = new SKBitmap(64, 64)) { b.Erase(new SKColor(30, 30, 200)); using (SKData d = SKImage.FromBitmap(b).Encode(SKEncodedImageFormat.Jpeg, 80)) jpg = d.ToArray(); }
                int ahora = 0, maximo = 0;
                ConcurrentDictionary<string, int> veces = new ConcurrentDictionary<string, int>();
                Thread servidor = new Thread(delegate ()
                {
                    while (l.IsListening)
                    {
                        System.Net.HttpListenerContext c;
                        try { c = l.GetContext(); } catch { return; }
                        string r = c.Request.Url.AbsolutePath;
                        int v = veces.AddOrUpdate(r, 1, (k, n) => n + 1);
                        int n2 = Interlocked.Increment(ref ahora); if (n2 > maximo) maximo = n2;
                        new Thread(delegate ()
                        {
                            try
                            {
                                Thread.Sleep(300);
                                bool falla = r.EndsWith("/falla.jpg") && v == 1;
                                c.Response.StatusCode = falla ? 503 : 200;
                                Interlocked.Decrement(ref ahora);
                                if (!falla) { c.Response.ContentLength64 = jpg.Length; c.Response.OutputStream.Write(jpg, 0, jpg.Length); }
                                c.Response.Close();
                            }
                            catch { }
                        }) { IsBackground = true }.Start();
                    }
                }) { IsBackground = true };
                servidor.Start();
                string[] nombres = { "a", "b", "c", "d", "e", "falla" };
                foreach (string n in nombres)
                    RocolaOsSpotifyCatalogoPortadas.BajaFija("http://127.0.0.1:" + puerto + "/" + n + ".jpg", Path.Combine(portadas, n + ".jpg"), new RocolaOsSpotifyPista { Uri = "spotify:track:" + n });
                string falla = Path.Combine(portadas, "falla.jpg");
                for (int i = 0; i < 100 && !(File.Exists(Path.Combine(portadas, "e.jpg")) && veces.ContainsKey("/falla.jpg")); i++) Thread.Sleep(100);
                si("las 5 buenas llegaron", File.Exists(Path.Combine(portadas, "a.jpg")) && File.Exists(Path.Combine(portadas, "e.jpg")));
                si("como mucho 2 a la vez (" + maximo + ")", maximo == 2);
                for (int i = 0; i < 250 && !File.Exists(falla); i++) Thread.Sleep(100);
                int pedidas; veces.TryGetValue("/falla.jpg", out pedidas);
                si("la que fallo (503) se vuelve a pedir sola y llega (" + pedidas + " pedidas)", File.Exists(falla) && pedidas == 2);
            }
            catch (Exception ex) { si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { try { l.Stop(); } catch { } try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
