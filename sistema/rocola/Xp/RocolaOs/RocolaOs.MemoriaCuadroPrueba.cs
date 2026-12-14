// `rocola-xp --prueba-memoria-cuadro` (la 55, B12, 14-12-2026; RocolaOs.MemoriaCuadro.cs): la medida de la memoria que pide el hilo de la pantalla
// por cuadro. Que medir no pida memoria (100 000 cuadros en 0 B); que lo pedido entre dos cuadros vaya a la escena de ahora y a su cubo; que una
// escena fuera de la lista cuente como «otra»; que lo del latido se reste del cuadro y se cuente aparte; que otro hilo no cuente (ni sus cuadros
// ni sus latidos); el renglon de la bitacora cada 30 min (y nada si no hubo cuadros) y la ventana limpia despues; los renglones de
// rocola-vivo.txt; que apagada no cuente; que Anfitrion.AlComponer se ponga y se quite; y que ReproductorVideo.Vivos de la misma foto de un
// cuadro al otro. No necesita ROCOLA_OS, pantalla ni datos; no escribe en la bitacora.
using System;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsMemoriaCuadroPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-memoria-cuadro", Corre); }   // (con hilos: la parte «otro hilo no cuenta» arranca un hilo)

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int escenaPrueba;
        private static int Escena() { return escenaPrueba; }
        // lo pedido hasta aqui (los Console.WriteLine de las comprobaciones) va a «otra»; los cuadros que siguen solo llevan lo suyo
        private static void Vacia() { escenaPrueba = RocolaOsMemoriaCuadro.Otra; RocolaOsMemoriaCuadro.Cuadro(); }
        // 'n' cuadros seguidos y lo que pidio este hilo mientras (optimizado desde el principio: sin compilarse a medias en el bucle)
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.AggressiveOptimization)]
        private static long Cuadros(int n)
        {
            long m0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < n; i++) RocolaOsMemoriaCuadro.Cuadro();
            return GC.GetAllocatedBytesForCurrentThread() - m0;
        }

        private static int Corre(string[] a)
        {
            const int Reposo = RocolaOsMemoriaCuadro.Reposo, Atraccion = RocolaOsMemoriaCuadro.Atraccion, Otra = RocolaOsMemoriaCuadro.Otra, C = RocolaOsMemoriaCuadro.Cubos;
            RocolaOsMemoriaCuadro.Cuenta T = RocolaOsMemoriaCuadro.Total;
            try
            {
                RocolaOsMemoriaCuadro.ReiniciaParaPrueba();
                Func<int> esc = Escena;
                RocolaOsMemoriaCuadro.Arranca(esc);
                Si("al arrancar se engancha antes de cada cuadro (Anfitrion.AlComponer)", Anfitrion.AlComponer != null);

                // ---- medir no pide memoria
                escenaPrueba = Reposo;
                Cuadros(2000); Thread.Sleep(300); Cuadros(2000);   // (calienta; el primero toma el hilo)
                Vacia(); escenaPrueba = Reposo;
                long cu0 = T.Cuadros[Reposo], pi0 = T.Pidieron[Reposo];
                long pide = Cuadros(100000);
                long cu1 = T.Cuadros[Reposo], pi1 = T.Pidieron[Reposo];
                Si("100 000 cuadros de la medida no piden memoria (" + pide + " B)", pide == 0);
                Si("los 100 000 se cuentan en el reposo, todos en 0 B (" + (cu1 - cu0) + " cuadros, " + (pi1 - pi0) + " pidieron)", cu1 - cu0 == 100000 && pi1 - pi0 == 0);
                Si("y van al cubo de 0 B", T.PorCubo[Reposo * C] == T.Cuadros[Reposo] - T.Pidieron[Reposo]);

                // ---- lo pedido entre dos cuadros va a la escena de ahora y a su cubo
                Vacia(); escenaPrueba = Reposo;
                long r3 = T.PorCubo[Reposo * C + 3], rp = T.Pidieron[Reposo];
                byte[] b1 = new byte[2000];
                RocolaOsMemoriaCuadro.Cuadro();
                GC.KeepAlive(b1);
                long ultimo = RocolaOsMemoriaCuadro.Ultimo, mayorReposo = T.Mayor[Reposo];
                Si("un arreglo de 2000 B entre dos cuadros: un cuadro del reposo que pidio (" + (T.Pidieron[Reposo] - rp) + ")", T.Pidieron[Reposo] - rp == 1);
                Si("en el cubo «hasta 4 KB»", T.PorCubo[Reposo * C + 3] - r3 == 1);
                Si("ese cuadro pidio entre 2000 y 4095 B (" + ultimo + ")", ultimo >= 2000 && ultimo < 4096);

                Vacia(); escenaPrueba = Atraccion;
                byte[] b2 = new byte[20000];
                RocolaOsMemoriaCuadro.Cuadro();
                byte[] b3 = new byte[70000];
                RocolaOsMemoriaCuadro.Cuadro();
                GC.KeepAlive(b2); GC.KeepAlive(b3);
                Si("la atraccion: 2 cuadros, los 2 pidieron (" + T.Cuadros[Atraccion] + ", " + T.Pidieron[Atraccion] + ")", T.Cuadros[Atraccion] == 2 && T.Pidieron[Atraccion] == 2);
                Si("uno en «hasta 64 KB» y otro en «mas»", T.PorCubo[Atraccion * C + 5] == 1 && T.PorCubo[Atraccion * C + 6] == 1);
                Si("la suma de la atraccion, al menos 90 000 B (" + T.Suma[Atraccion] + ")", T.Suma[Atraccion] >= 90000 && T.Suma[Atraccion] < 100000);
                Si("lo de la atraccion no se cuela en el reposo", T.Mayor[Reposo] == mayorReposo);

                Vacia();
                long ot0 = T.Cuadros[Otra];
                escenaPrueba = 99; RocolaOsMemoriaCuadro.Cuadro();
                escenaPrueba = -1; RocolaOsMemoriaCuadro.Cuadro();
                Si("una escena fuera de la lista cuenta como «otra»", T.Cuadros[Otra] - ot0 == 2);

                // ---- el latido se resta del cuadro y se cuenta aparte
                long la0 = T.Latidos;
                Vacia(); escenaPrueba = Reposo;
                long rp2 = T.Pidieron[Reposo], rc2 = T.Cuadros[Reposo];
                long l0 = GC.GetAllocatedBytesForCurrentThread();
                byte[] x1 = new byte[5000];
                RocolaOsMemoriaCuadro.DelLatido(GC.GetAllocatedBytesForCurrentThread() - l0);
                RocolaOsMemoriaCuadro.Cuadro();
                GC.KeepAlive(x1);
                Si("un latido de 5000 B entre dos cuadros: el cuadro queda en 0 B", T.Cuadros[Reposo] - rc2 == 1 && T.Pidieron[Reposo] == rp2);
                Si("y el latido se cuenta aparte (" + (T.Latidos - la0) + " vez, el mayor " + T.LatidoMayor + " B)", T.Latidos - la0 == 1 && T.LatidoMayor >= 5000 && T.LatidoMayor < 6000);

                Vacia(); escenaPrueba = Reposo;
                long r3b = T.PorCubo[Reposo * C + 3];
                byte[] y1 = new byte[3000];
                long l1 = GC.GetAllocatedBytesForCurrentThread();
                byte[] x2 = new byte[5000];
                RocolaOsMemoriaCuadro.DelLatido(GC.GetAllocatedBytesForCurrentThread() - l1);
                RocolaOsMemoriaCuadro.Cuadro();
                GC.KeepAlive(y1); GC.KeepAlive(x2);
                Si("3000 B del cuadro y 5000 del latido: el cuadro lleva solo los suyos (cubo «hasta 4 KB»)", T.PorCubo[Reposo * C + 3] - r3b == 1);

                // ---- otro hilo no cuenta
                Vacia();
                long todos0 = T.TodosLosCuadros(), oh0 = RocolaOsMemoriaCuadro.OtroHilo, la1 = T.Latidos;
                Thread h = new Thread(() => { RocolaOsMemoriaCuadro.Cuadro(); RocolaOsMemoriaCuadro.DelLatido(1000); });
                h.Start(); h.Join();
                Si("un cuadro desde otro hilo no se cuenta (y se dice)", T.TodosLosCuadros() == todos0 && RocolaOsMemoriaCuadro.OtroHilo - oh0 == 1);
                Si("ni un latido desde otro hilo", T.Latidos == la1);

                // ---- el renglon de la bitacora cada 30 min
                long v = RocolaOsMemoriaCuadro.VentanaMs;
                Si("el primer latido solo empieza la ventana", RocolaOsMemoriaCuadro.Late(1000) == null);
                Si("antes de 30 min, nada", RocolaOsMemoriaCuadro.Late(1000 + v - 1) == null);
                long nr = T.Cuadros[Reposo], npr = T.Pidieron[Reposo];   // (la ventana empezo con el arranque de la prueba: lleva lo mismo que el total)
                string r = RocolaOsMemoriaCuadro.Late(1000 + v);
                Console.WriteLine("      " + r);
                Si("a los 30 min, el renglon", r != null && r.StartsWith("(30 min): ", StringComparison.Ordinal));
                Si("con el reposo, sus cuadros y cuantos pidieron", r != null && r.Contains("reposo " + nr + " cuadros, pidieron " + npr + ", media "));
                Si("con la atraccion y el latido", r != null && r.Contains("atraccion 2 cuadros, pidieron 2, media ") && r.Contains("latido 2 veces, media "));
                Si("y el cuadro de otro hilo", r != null && r.Contains("1 cuadros de otro hilo (sin contar)"));
                Si("la ventana queda limpia (el total no)", RocolaOsMemoriaCuadro.Ventana.TodosLosCuadros() == 0 && RocolaOsMemoriaCuadro.Ventana.Latidos == 0 && T.TodosLosCuadros() > 0);
                Si("30 min sin cuadros: sin renglon", RocolaOsMemoriaCuadro.Late(1000 + 2 * v) == null);
                Si("los tamanos en palabras", RocolaOsMemoriaCuadro.Bytes(0) == "0 B" && RocolaOsMemoriaCuadro.Bytes(1023) == "1023 B" && RocolaOsMemoriaCuadro.Bytes(3277) == "3.2 KB" && RocolaOsMemoriaCuadro.Bytes(3L * 1024 * 1024) == "3.0 MB");
                Si("los cubos", RocolaOsMemoriaCuadro.Cubo(0) == 0 && RocolaOsMemoriaCuadro.Cubo(1) == 1 && RocolaOsMemoriaCuadro.Cubo(255) == 1 && RocolaOsMemoriaCuadro.Cubo(256) == 2
                    && RocolaOsMemoriaCuadro.Cubo(1024) == 3 && RocolaOsMemoriaCuadro.Cubo(4096) == 4 && RocolaOsMemoriaCuadro.Cubo(16384) == 5 && RocolaOsMemoriaCuadro.Cubo(65536) == 6);

                // ---- los renglones de rocola-vivo.txt (desde el arranque)
                StringBuilder sb = new StringBuilder();
                RocolaOsMemoriaCuadro.Renglones(sb);
                string[] ls = sb.ToString().TrimEnd('\n').Split('\n');
                Si("rocola-vivo.txt: 6 escenas, el latido y el otro hilo (" + ls.Length + " renglones)", ls.Length == 8);
                string at = Array.Find(ls, l => l.StartsWith("cuadro_mem_atraccion=", StringComparison.Ordinal));
                Console.WriteLine("      " + at);
                Si("la atraccion: 2 cuadros, 2 pidieron, y sus cubos", at != null && at.StartsWith("cuadro_mem_atraccion=2 2 ", StringComparison.Ordinal) && at.EndsWith(" 0/0/0/0/0/1/1", StringComparison.Ordinal));
                string re = Array.Find(ls, l => l.StartsWith("cuadro_mem_reposo=", StringComparison.Ordinal));
                Si("el reposo: sus cuadros", re != null && re.StartsWith("cuadro_mem_reposo=" + T.Cuadros[Reposo] + " " + T.Pidieron[Reposo] + " ", StringComparison.Ordinal));
                Si("el latido y el otro hilo", Array.IndexOf(ls, "cuadro_mem_otro_hilo=1") >= 0 && Array.Exists(ls, l => l.StartsWith("cuadro_mem_latido=2 ", StringComparison.Ordinal)));
                string bu = Array.Find(ls, l => l.StartsWith("cuadro_mem_buscador=", StringComparison.Ordinal));
                Si("una escena sin cuadros, en ceros", bu == "cuadro_mem_buscador=0 0 0 0 0/0/0/0/0/0/0");

                // ---- apagada no cuenta y se desengancha
                RocolaOsMemoriaCuadro.Apaga();
                long todos1 = T.TodosLosCuadros();
                RocolaOsMemoriaCuadro.Cuadro(); RocolaOsMemoriaCuadro.Cuadro();
                Si("apagada no cuenta cuadros", T.TodosLosCuadros() == todos1);
                Si("y se quita de antes de cada cuadro", Anfitrion.AlComponer == null);

                // ---- los videos: la misma foto de un cuadro al otro
                ReproductorVideo[] v1 = ReproductorVideo.Vivos(), v2 = ReproductorVideo.Vivos();
                Si("ReproductorVideo.Vivos da la misma foto si nadie entra ni sale (sin videos: vacia)", ReferenceEquals(v1, v2) && v1.Length == 0);
            }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { RocolaOsMemoriaCuadro.ReiniciaParaPrueba(); }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
