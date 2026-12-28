// rocola-xp --prueba-celular59 (la 59, el celular nuevo): lo que se puede mirar sin abrir la rocola: que rutas le tocan al encargado, las fechas en
// palabras, el porque de las que no salen parejas y «Lo que moviste» con mandos de mentira. Las rutas por el servidor de verdad, con la rocola entera:
// Pruebas/RocolaOs/telefono59-nuevo/prueba.sh. Pide ROCOLA_OS=1 y ROCOLA_DATOS (una carpeta de prueba).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsC59Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-celular59", Corre); }

        private static int bien, mal;
        internal static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre(string[] a)
        {
            Si("Rocola OS encendido (hay que correr con ROCOLA_OS=1)", RocolaOs.Activo);
            Si("ROCOLA_DATOS puesto (carpeta de prueba, no la de verdad)", !Form1.CarpetaDatos.StartsWith("/rocola", StringComparison.Ordinal));
            if (mal == 0) Form1.RocolaOsPruebaC59(Si);
            Console.WriteLine(bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }

    public partial class Form1
    {
        internal static void RocolaOsPruebaC59(Action<string, bool> si)
        {
            // ------------------------------------------------------------ (la 65) los dias de los anuncios: con la letra grande, en dos renglones (44 px o mas)
            si("anuncios: con menos de 358 px los siete días van en dos renglones", (RocolaOsC59Pagina.Principal() ?? "").Contains("@media (max-width:357px){[data-k=dias]{flex-wrap:wrap}[data-k=dias] .mo{flex:1 0 22%}}", StringComparison.Ordinal));
            si("anuncios: con menos de 304 px el + de las horas no se sale de su caja", (RocolaOsC59Pagina.Principal() ?? "").Contains("@media (max-width:303px){[data-k=hs] .f{gap:2px!important}[data-k=hs] .num{width:auto!important}}", StringComparison.Ordinal));

            // ------------------------------------------------------------ a quien le toca cada ruta
            string[] de = { "GET buscar", "GET disco", "GET artista", "GET letra", "POST siguiente" };
            string[] no = { "POST pon-disco", "POST quita-varias", "POST aleatorio", "POST repetir", "GET apagar-que", "POST apagar", "POST reiniciar", "GET cambios",
                "POST cambio", "GET encender", "GET revisa", "POST pitido", "POST enterado", "POST visto", "GET nuevo", "GET noche-hoy" };
            foreach (string r in de) { string[] p = r.Split(' '); si("encargado: " + r + " sí", RocolaOsTelSeguro.LeToca(p[0], "api/c59/" + p[1])); }
            foreach (string r in no) { string[] p = r.Split(' '); si("encargado: " + r + " no", !RocolaOsTelSeguro.LeToca(p[0], "api/c59/" + p[1])); }

            // ------------------------------------------------------------ (la 65) encender la rocola desde el celular: lo que dejo S99rocola en /run/rocola-wol
            string wol = RocolaOs.Run(RocolaOsEncender.Archivo); Directory.CreateDirectory(Path.GetDirectoryName(wol));
            Func<string, string> encender = v => { if (v == null) File.Delete(wol); else File.WriteAllText(wol, v); RocolaOsEncender.Olvida(); return RocolaOsEncender.Respuesta("02:00:5e:10:00:01"); };
            const string laMac = "\"mac\":\"02:00:5E:10:00:01\"";
            si("encender: con «g» dice lista, con la MAC", encender("g\n") == laMac + ",\"lista\":1" && RocolaOsEncender.Renglon("g") == "la tarjeta de red quedo lista para encender la rocola por la red");
            si("encender: con «d» dice que no quedó", encender("d\n") == laMac + ",\"lista\":0" && RocolaOsEncender.Renglon("d") == "la tarjeta de red no quedo lista (dijo d)");
            si("encender: sin archivo, vacío o con basura, no dice nada de la tarjeta", encender(null) == laMac && encender("") == laMac && encender("ethtool: no hay\n") == laMac);
            si("encender: si la página pregunta antes que el latido, la bitácora igual lo apunta", encender("g\n").EndsWith(",\"lista\":1", StringComparison.Ordinal) && RocolaOsEncender.PorApuntar);
            RocolaOsEncender.Olvida(); File.Delete(wol);

            // ------------------------------------------------------------ la misma orden no se hace dos veces
            int hechas = 0, cod; string m9; Action d9;
            RocolaOsC59Repetida.Hace pon = (RocolaOsC59Toque to, out int co, out string ma, out Action de) => { hechas++; co = hechas == 1 ? 200 : 409; ma = null; de = () => { }; return "\"n\":" + hechas; };
            string r1 = RocolaOsC59Repetida.Una("tel", "api/pedir/saltar", "t1", 1000, pon, out cod, out m9, out d9);
            string r2 = RocolaOsC59Repetida.Una("tel", "api/pedir/saltar", "t1", 2000, pon, out cod, out m9, out d9);
            si("la misma orden (mismo numero) a 1 s: se hace una vez, contesta lo mismo y sin lo de despues", hechas == 1 && r1 == r2 && cod == 200 && d9 == null);
            RocolaOsC59Repetida.Una("otro", "api/pedir/saltar", "t1", 2100, pon, out cod, out m9, out d9);
            RocolaOsC59Repetida.Una("tel", "api/pedir/regresar", "t1", 2200, pon, out cod, out m9, out d9);
            RocolaOsC59Repetida.Una("tel", "api/pedir/saltar", null, 2300, pon, out cod, out m9, out d9);
            RocolaOsC59Repetida.Una("tel", "api/pedir/saltar", "t1", 1000 + RocolaOsC59Repetida.Dura, pon, out cod, out m9, out d9);
            si("otro telefono, otra ruta, sin numero o pasados 60 s: se hace", hechas == 5);
            // (la 65, D-2 y D-3) saltar o «Esta no» para una cancion que ya no es la que suena
            si("saltar: la misma cancion, o una pagina de antes (sin decir cual), se salta; si ya suena otra, no",
                !Form1.TfEsOtra("Ánimo & \"X\"", "Ánimo & \"X\"") && !Form1.TfEsOtra(null, "A") && !Form1.TfEsOtra("", "A") && !Form1.TfEsOtra("A", "") && Form1.TfEsOtra("A", "B") && !Form1.TfEsOtra("a\uFFFD", "a\uD83D"));

            // ------------------------------------------------------------ (cel-1) la que ya empezo y va lenta (la «pantalla» de mentira tarda 11 s)
            int veces = 0, luego = 0; Func<Action, bool> pantalla = w => { new Thread(() => w()) { IsBackground = true }.Start(); return true; };
            Func<string, RocolaOsC59Repetida.Hace> lenta = clave => (RocolaOsC59Toque to, out int co, out string ma, out Action de) =>
                RocolaOsTelefonoMando.CorrePrueba("tel\napi/pedir/poner\nid=" + clave, pantalla, () => { Thread.Sleep(11000); return "\"v\":" + Interlocked.Increment(ref veces); }, to, out co, out ma, out de, () => Interlocked.Increment(ref luego));
            int cA = 0, cB = 0, cC = 0; string mA = null, tB = null, tC = null; Action dA, dB, dC;
            long t0 = Environment.TickCount64, tA = 0; string pr = "prueba-" + Guid.NewGuid().ToString("N");   // (lo de /run de otra vez no cuenta)
            Thread hA = new Thread(() => { RocolaOsC59Repetida.Una(pr, "api/pedir/poner", "L1", Environment.TickCount64, lenta("k"), out cA, out mA, out dA); tA = Environment.TickCount64 - t0; });
            Thread hD = new Thread(() => { int c; string m; Action d; RocolaOsC59Repetida.Una(pr, "api/pedir/poner", "L3", Environment.TickCount64, lenta("sola"), out c, out m, out d); });
            hA.Start(); hD.Start(); Thread.Sleep(2000);
            tB = RocolaOsC59Repetida.Una(pr, "api/pedir/poner", "L2", Environment.TickCount64, lenta("k"), out cB, out m9, out dB);   // (la persona repite)
            tC = RocolaOsC59Repetida.Una(pr, "api/pedir/poner", "L1", Environment.TickCount64, lenta("k"), out cC, out m9, out dC, true);   // (la pagina pregunta por el primer toque)
            hA.Join(); hD.Join(); for (int i = 0; i < 100 && Volatile.Read(ref luego) < 1; i++) Thread.Sleep(20);
            si("orden de 11 s: el primero sabe a los " + tA + " ms que ya se esta haciendo (codigo " + cA + ")", cA == RocolaOsTelefonoMando.Sigue && mA == RocolaOsTelefonoMando.YaVa && tA >= 9900 && tA < 10900);
            si("la repetida se junta con ella y las dos reciben lo mismo (" + tB + "); se hizo una vez", cB == 200 && cC == 200 && tB != null && tB == tC && veces == 2);   // (2: la de «k» y la «sola»)
            si("lo que sigue a la orden (reiniciar, apagar) se hace una vez aunque ya nadie espere", luego == 1 && dB != null && dC == null);
            // (revision) la pantalla ocupada 3 s y en la cola volumen 50, 60 y otra vez 50: queda en 50 (la tercera no es la persona repitiendo la primera). Y «poner» con otra orden en medio, una vez
            int vol50 = 0, pone = 0; Queue<Action> enFila = new Queue<Action>(); Func<Action, bool> ocupada = w => { lock (enFila) enFila.Enqueue(w); return true; };
            Action<string, Func<string>> manda = (cl, que) => new Thread(() => { int c; string m; Action d; RocolaOsTelefonoMando.CorrePrueba("tel\n" + cl, ocupada, que, null, out c, out m, out d); }) { IsBackground = true }.Start();
            Func<int, Func<string>> pct = n => () => { vol50 = n; return ""; };
            manda("api/volumen\npct=50", pct(50)); Thread.Sleep(200); manda("api/pedir/poner\nid=z", () => { pone++; return ""; }); Thread.Sleep(200); manda("api/volumen\npct=60", pct(60)); Thread.Sleep(1500);
            manda("api/volumen\npct=50", pct(50)); manda("api/pedir/poner\nid=z", () => { pone++; return ""; }); Thread.Sleep(300); int enCola = vol50; Action[] hazlas; lock (enFila) hazlas = enFila.ToArray(); foreach (Action w in hazlas) w();   // (la pantalla vuelve)
            si("volumen 50, 60 y 50 con la pantalla ocupada: queda en 50 (" + vol50 + "); poner la misma con otra orden en medio: una vez (" + pone + ")", enCola == 0 && hazlas.Length == 4 && vol50 == 50 && pone == 1);
            // la pantalla ocupada: nadie la tomo en 4 s, no se hace nunca
            Action guardada = null; int hizo = 0; t0 = Environment.TickCount64;
            string tE = RocolaOsC59Repetida.Una(pr, "api/pedir/poner", "L4", t0, (RocolaOsC59Toque to, out int co, out string ma, out Action de) =>
                RocolaOsTelefonoMando.CorrePrueba("ocupada", w => { guardada = w; return true; }, () => { hizo++; return "\"v\":0"; }, to, out co, out ma, out de), out cod, out m9, out d9);
            tA = Environment.TickCount64 - t0; guardada();
            si("nadie la toma en 4 s: se anula, lo dice («" + m9 + "») y no se hace despues", tE == null && cod == 503 && m9 == RocolaOsTelefonoMando.NoSeHizo && hizo == 0 && tA >= 3900 && tA < 6000);

            // ------------------------------------------------------------ (cel-2) la rocola se reabre a media orden
            RocolaOsC59Repetida.Hace entera = (RocolaOsC59Toque to, out int co, out string ma, out Action de) => { hizo++; to.Empieza(); co = 200; ma = null; de = null; to.Acaba(200, null, "\"n\":1"); return "\"n\":1"; };
            RocolaOsC59Repetida.Hace amedias = (RocolaOsC59Toque to, out int co, out string ma, out Action de) => { hizo++; to.Empieza(); throw new OperationCanceledException(); };
            Directory.CreateDirectory(Path.GetDirectoryName(RocolaOs.Run("x")));   // (ROCOLA_RUN de la prueba)
            long ah = Environment.TickCount64; hizo = 0;
            RocolaOsC59Repetida.Una(pr, "api/c59/pon-disco", "R1", ah, entera, out cod, out m9, out d9);
            try { RocolaOsC59Repetida.Una(pr, "api/pedir/saltar", "R2", ah, amedias, out cod, out m9, out d9); } catch (OperationCanceledException) { }
            RocolaOsC59Repetida.ReabrePrueba();
            tE = RocolaOsC59Repetida.Una(pr, "api/c59/pon-disco", "R1", ah + 3000, entera, out cod, out m9, out d9);
            si("reabierta: el disco que ya quedo no entra otra vez (codigo " + cod + ")", hizo == 2 && cod == 200 && tE == null);
            RocolaOsC59Repetida.Una(pr, "api/pedir/saltar", "R2", ah + 3000, amedias, out cod, out m9, out d9);
            si("reabierta a la mitad de «Saltar»: no se repite y lo dice (" + cod + " «" + m9 + "»)", hizo == 2 && cod == 409 && m9 == RocolaOsC59Repetida.AMedias);
            // (24-12-2026) si lo guardado es de antes de que empezara, no quedo y se dice; con cualquier duda, lo de siempre
            const string poner = "api/pedir/poner";
            si("a media orden: solo se dice «no quedó» si lo guardado es de antes, se sabe de cuando es y la orden es de la fila",
                RocolaOsC59Repetida.SeSabeQueNo(100, 50, poner) && RocolaOsC59Repetida.SeSabeQueNo(100, 50, "api/c59/pon-disco") && RocolaOsC59Repetida.SeSabeQueNo(100, 50, "api/pedir/saltar")
                && !RocolaOsC59Repetida.SeSabeQueNo(100, 150, poner) && !RocolaOsC59Repetida.SeSabeQueNo(100, 100, poner) && !RocolaOsC59Repetida.SeSabeQueNo(0, 50, poner)
                && !RocolaOsC59Repetida.SeSabeQueNo(100, 0, poner) && !RocolaOsC59Repetida.SeSabeQueNo(100, -1, poner) && !RocolaOsC59Repetida.SeSabeQueNo(100, 50, "api/c59/aleatorio") && !RocolaOsC59Repetida.SeSabeQueNo(100, 50, "api/volumen"));
            RocolaOsC59Repetida.Una(pr, "api/c59/pon-disco", "R1", ah + RocolaOsC59Repetida.Dura + 5000, entera, out cod, out m9, out d9);
            RocolaOsC59Repetida.Una(pr, "api/pedir/saltar", "nunca", ah, entera, out cC, out m9, out d9, true);
            RocolaOsC59Repetida.Una(pr, "api/pedir/saltar", null, ah, entera, out int cS, out m9, out d9, true);
            si("pasados 60 s se hace; y con «sabe» nunca se hace nada (tampoco sin numero de toque)", hizo == 3 && cod == 200 && cC == 409 && cS == 409);
            RocolaOsC59Toque tarde = new RocolaOsC59Toque { K = "tarde", Desde = ah }; tarde.Acaba(200, null, "x"); tarde.Empieza();
            string ultRen = File.ReadAllLines(RocolaOs.Run("rocola-c59-toques"))[^1];
            si("la repetida que se junta cuando la primera ya acababa no deja una «E» detras de su «H»", ultRen.StartsWith("H\ttarde", StringComparison.Ordinal));
            for (int i = 0; i < 450; i++) RocolaOsC59Repetida.Una(pr, "api/pedir/mover", "M" + i, Environment.TickCount64, entera, out cod, out m9, out d9);
            RocolaOsC59Repetida.ReabrePrueba(); hizo = 0;
            RocolaOsC59Repetida.Una(pr, "api/pedir/mover", "M449", Environment.TickCount64, entera, out cod, out m9, out d9);
            int ren = File.ReadAllLines(RocolaOs.Run("rocola-c59-toques")).Length;
            si("450 toques seguidos: el archivo de /run no crece sin fin (" + ren + " renglones) y el ultimo se recuerda", ren <= 900 && hizo == 0 && cod == 200);

            // ------------------------------------------------------------ las fechas y las parejas
            DateTime hoy = new DateTime(2026, 12, 21, 21, 14, 0);
            si("«Hoy 9:14 PM», «Ayer 12:05 AM», «15 dic 1:00 PM»", C59Cuando(hoy, hoy) == "Hoy 9:14 PM" && C59Cuando(new DateTime(2026, 12, 20, 0, 5, 0), hoy) == "Ayer 12:05 AM" && C59Cuando(new DateTime(2026, 12, 15, 13, 0, 0), hoy) == "15 dic 1:00 PM");
            si("respaldo: «Hoy», «Ayer», «Hace 3 días»", C59Hace(hoy, hoy) == "Hoy" && C59Hace(hoy.AddDays(-1), hoy) == "Ayer" && C59Hace(hoy.AddDays(-3), hoy) == "Hace 3 días");
            si("pareja a 1 dB o menos; fuera dice por qué", C59PorQueNo(-19.0, -18, 'c') == null && C59PorQueNo(-17.0, -18, 'e') == null && C59PorQueNo(-21.0, -18, 'b') == "esa grabación no da para más"
                && C59PorQueNo(-15.5, -18, 'c') == "quedó 2.5 dB más fuerte que las demás" && C59PorQueNo(-12.0, -18, 'e') == "era la primera vez: aún no estaba medida");

            // ------------------------------------------------------------ «Lo que moviste»
            bool sw = false; int niv = 5, vol = 3;
            UnicaMando m = (UnicaMando)UnicaFilas.Interruptor("Prueba de interruptor", null, () => sw, v => sw = v);
            UnicaMando d = (UnicaMando)UnicaFilas.Deslizador("Prueba de nivel", null, 0, 100, () => niv, v => niv = v, v => v + " dB");
            UnicaMando v0 = (UnicaMando)UnicaFilas.Deslizador("Volumen de la rocola", null, 0, 100, () => vol, v => vol = v, v => v + " %");
            C59CambiosLee(); c59Cambios.Clear();
            m.Establece(1);
            si("un interruptor se apunta: No -> Sí, puede 1", c59Cambios.Count == 1 && c59Cambios[0].De == "No" && c59Cambios[0].A == "Sí" && c59Cambios[0].Puede && sw);
            d.Establece(6); d.Establece(8); d.Establece(9);
            si("un arrastre es un solo cambio: 5 dB -> 9 dB", c59Cambios.Count == 2 && c59Cambios[1].De == "5 dB" && c59Cambios[1].A == "9 dB");
            d.Establece(5);
            si("volver a donde estaba lo quita", c59Cambios.Count == 1);
            v0.Establece(60);
            si("el volumen no entra", c59Cambios.Count == 1 && vol == 60);
            d.Establece(7); c59Cambios[c59Cambios.Count - 1].Cuando -= TimeSpan.FromSeconds(11).Ticks; d.Establece(8);
            si("pasados 10 s es otro cambio", c59Cambios.Count == 3);
            UnicaMando q = (UnicaMando)UnicaFilas.Interruptor("Prueba que pregunta", null, () => sw, v => { C59Preguntas++; sw = v; });
            q.Establece(0);
            si("lo que pide confirmar: puede 0", c59Cambios[c59Cambios.Count - 1].Puede == false);
            for (int i = 0; i < 30; i++) { d.Establece(10 + i); c59Cambios[c59Cambios.Count - 1].Cuando -= TimeSpan.FromSeconds(11).Ticks; }
            si("se guardan los 20 últimos, con número creciente", c59Cambios.Count == 20 && c59Cambios[19].Id > c59Cambios[0].Id);
            string ruta = C59Ruta(C59CambiosArchivo);
            bool escrito = false; for (int i = 0; i < 100 && !escrito; i++) { Thread.Sleep(50); try { string[] l = File.ReadAllLines(ruta); escrito = l.Length == 20 && l[19].StartsWith(c59Cambios[19].Id + "\t") && l[19].Contains("39 dB"); } catch { } }
            si("quedan en el archivo (escrito aparte)", escrito);
            long ultimo = c59Cambios[19].Id;
            c59Cambios.Clear(); c59CambiosLeidos = false; C59CambiosLee();
            si("se leen igual al volver", c59Cambios.Count == 20 && c59Cambios[19].Id == ultimo && c59Cambios[19].A == "39 dB");
        }
    }
}
