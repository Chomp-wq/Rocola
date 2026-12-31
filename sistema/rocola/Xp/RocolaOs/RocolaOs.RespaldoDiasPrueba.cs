// `rocola-xp --prueba-respaldo-dias` (la 55, B10, 14-12-2026; RocolaOs.RespaldoDias.cs): que del respaldo se queden las 3 copias mas nuevas y la
// mas nueva de cada uno de los ultimos 7 dias con respaldo, sin tocar lo que no es una copia; y que una tabla en ceros vuelva de su .bak o de la
// copia sana mas nueva del respaldo, y que nada mas se toque. Usa una carpeta temporal propia (no necesita ROCOLA_OS ni datos) y la borra al
// acabar. Que el gancho g890 use esta poda solo en el espacio de Rocola OS lo decide RocolaOsBitacoraDias.EnEspacioPropio (la prueba de B2 no lo
// mira: depende del disco); `--prueba-datos-contenida` sigue mirando que fuera de ese espacio todo es como antes (una o tres copias).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsRespaldoDiasPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-respaldo-dias", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-respaldo-dias-" + Guid.NewGuid().ToString("N"));
            try { Directory.CreateDirectory(dir); Poda(dir); Pendientes(dir); Ceros(dir); Vuelve(dir); Futuro(dir); }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static readonly DateTime D0 = new DateTime(2026, 12, 14);

        // una copia de respaldo como las de XP (yyyy-MM-dd_HHmmssfff_guid) con su fecha de carpeta
        private static string Copia(string raiz, DateTime cuando, string tabla, byte[] contenido)
        {
            string d = Path.Combine(raiz, cuando.ToString("yyyy-MM-dd_HHmmssfff", System.Globalization.CultureInfo.InvariantCulture) + "_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d);
            File.WriteAllBytes(Path.Combine(d, tabla), contenido);
            Directory.SetLastWriteTime(d, cuando);
            return d;
        }
        private static byte[] Txt(string s) { return new UTF8Encoding(false).GetBytes(s); }

        // ---- cuales se quedan
        private static void Poda(string dir)
        {
            string raiz = Path.Combine(dir, "respaldo");
            Directory.CreateDirectory(raiz);
            List<string> deben = new List<string>(), sobran = new List<string>();
            // hoy, tres arranques: las tres se quedan (las 3 mas nuevas)
            deben.Add(Copia(raiz, D0.AddHours(8), "rocola_config.txt", Txt("a")));
            deben.Add(Copia(raiz, D0.AddHours(12), "rocola_config.txt", Txt("a")));
            deben.Add(Copia(raiz, D0.AddHours(20), "rocola_config.txt", Txt("a")));
            // los dias de antes, con huecos (el 11 y el 7 el bar no abrio): de cada uno, la mas nueva, hasta juntar 7 dias con hoy
            foreach (int k in new[] { 1, 2, 4, 5, 6, 8 })
            {
                deben.Add(Copia(raiz, D0.AddDays(-k).AddHours(21), "rocola_config.txt", Txt("a")));
                if (k == 4) sobran.Add(Copia(raiz, D0.AddDays(-k).AddHours(9), "rocola_config.txt", Txt("a")));   // la de la manana de ese dia sobra
            }
            sobran.Add(Copia(raiz, D0.AddDays(-9).AddHours(21), "rocola_config.txt", Txt("a")));   // el octavo dia ya no
            sobran.Add(Copia(raiz, D0.AddDays(-10).AddHours(21), "rocola_config.txt", Txt("a")));
            // lo que XP no cuenta como copia: no se toca
            string vacia = Path.Combine(raiz, "2026-12-01_000000000_vacia"); Directory.CreateDirectory(vacia); Directory.SetLastWriteTime(vacia, D0.AddDays(-13));
            string otra = Path.Combine(raiz, "rocola-os"); Directory.CreateDirectory(otra); File.WriteAllText(Path.Combine(otra, "x.txt"), "x");
            string pend = Path.Combine(raiz, ".rocola_backup_pending_x"); Directory.CreateDirectory(pend); File.WriteAllText(Path.Combine(pend, "x.txt"), "x");
            string rara = Path.Combine(raiz, "2026-12-13x"); Directory.CreateDirectory(rara); File.WriteAllText(Path.Combine(rara, "x.txt"), "x");

            Si("XP cuenta " + (deben.Count + sobran.Count) + " copias (no la vacia, ni rocola-os, ni la de a medias, ni un nombre raro)", RocolaOsRespaldoDias.Validas(raiz).Count == deben.Count + sobran.Count);
            // (barrido 70) sin hora (la pila muerta) no se borra ninguna; con hora, las que tocan
            RocolaOsRespaldoDias.Ahora = () => new DateTime(2000, 1, 1, 0, 5, 0);
            Si("con el reloj en el ano 2000 no se borra ningun respaldo", !RocolaOs.Activo || RocolaOsRespaldoDias.Poda(raiz) == 0);
            if (RocolaOs.Activo)
            {   // (la 70) meses sin hora: una copia por arranque; se queda en 20 y las que tienen fecha buena no se tocan
                List<string> malas = new List<string>(); for (int i = 0; i < 25; i++) malas.Add(Copia(raiz, new DateTime(2000, 1, 1, 0, 0, 0).AddMinutes(i), "rocola_config.txt", Txt("a")));
                int antes = RocolaOsRespaldoDias.Validas(raiz).Count, van = RocolaOsRespaldoDias.Poda(raiz);
                Si("sin hora y con " + antes + " copias: se queda en 20, con la de ahora y todas las de fecha buena (" + van + ")", RocolaOsRespaldoDias.Validas(raiz).Count == 20 && Directory.Exists(malas[24]) && deben.TrueForAll(Directory.Exists) && sobran.TrueForAll(Directory.Exists));
                foreach (string m in malas) if (Directory.Exists(m)) Directory.Delete(m, true);
            }
            RocolaOsRespaldoDias.Ahora = () => DateTime.Now;
            int q = RocolaOsRespaldoDias.Poda(raiz);
            Si("se borran " + sobran.Count + ": la segunda de un dia, y las de antes de los 7 dias con respaldo (" + q + ")", q == sobran.Count && sobran.TrueForAll(d => !Directory.Exists(d)));
            Si("se quedan las 3 de hoy y la mas nueva de cada uno de los 6 dias de antes con respaldo (" + deben.Count + ")", deben.TrueForAll(Directory.Exists));
            // (la 59, ERRORES-59 punto 17) la poda no toca lo que no es una copia, tampoco el temporal a medias: a ese lo barre el respaldo al empezar (abajo)
            Si("lo que no es una copia sigue ahi (la poda no barre el temporal a medias: lo barre el respaldo al empezar)", Directory.Exists(vacia) && Directory.Exists(otra) && Directory.Exists(pend) && Directory.Exists(rara));
            Si("otra poda no quita nada mas", RocolaOsRespaldoDias.Poda(raiz) == 0 && deben.TrueForAll(Directory.Exists));
        }

        // ---- (la 59, ERRORES-59 punto 17) los temporales a medias («.rocola_backup_pending_*», una copia entera de las tablas cada uno): con Rocola OS
        // el respaldo los barre SIEMPRE al empezar (antes solo con lo grande contenido: en el espacio de 20 GB se quedaban para siempre); el de ahora no
        private static void Pendientes(string dir)
        {
            string raiz = Path.Combine(dir, "respaldo-pendientes");
            Directory.CreateDirectory(raiz);
            string viejo = Path.Combine(raiz, ".rocola_backup_pending_viejo"), nuevo = Path.Combine(raiz, ".rocola_backup_pending_nuevo");
            Directory.CreateDirectory(viejo); File.WriteAllText(Path.Combine(viejo, "rocola_config.txt"), "a"); Directory.SetLastWriteTimeUtc(viejo, DateTime.UtcNow.AddHours(-3));
            Directory.CreateDirectory(nuevo); File.WriteAllText(Path.Combine(nuevo, "rocola_config.txt"), "a");
            string origen = Path.Combine(dir, "rocola_config.txt"); File.WriteAllText(origen, "volumen=50\n");
            string r = Form1.RocolaOsPruebaRespaldo(raiz, origen, false);
            if (RocolaOs.Activo)
                Si("con Rocola OS, al empezar un respaldo se barre el temporal a medias de un corte (de hace 3 h) y el de ahora se queda (" + r + ")", r == "ok" && !Directory.Exists(viejo) && Directory.Exists(nuevo));
            else
                Si("sin Rocola OS (como XP) el respaldo no toca los temporales a medias (" + r + ")", r == "ok" && Directory.Exists(viejo) && Directory.Exists(nuevo));
        }

        // ---- (la 65, I) la hora estuvo adelantada: tres copias de 2038 y una buena por dia. Con el tope de 3 las buenas se quedan (antes cada una se borraba recien
        // hecha) y la tabla en ceros vuelve de la ultima buena, no de la del futuro
        private static void Futuro(string dir)
        {
            string raiz = Path.Combine(dir, "f-respaldo"), desde; Directory.CreateDirectory(raiz); DateTime hoy = DateTime.Now.Date.AddHours(1); string ultima = null;
            for (int i = 0; i < 3; i++) Copia(raiz, new DateTime(2038, 1, 1, 8 + i, 0, 0), "rocola_volumenes.txt", Txt("futuro\n"));
            System.Reflection.MethodInfo poda = typeof(Form1).GetMethod("PruneBackups", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            if (poda == null) { Si("(sin PruneBackups por reflexion: este caso se corre con dotnet)", true); return; }
            for (int d = 5; d >= 0; d--) { ultima = Copia(raiz, hoy.AddDays(-d), "rocola_volumenes.txt", Txt("dia " + d + "\n")); poda.Invoke(null, new object[] { raiz, 3 }); }
            if (!RocolaOs.Activo) { Si("sin Rocola OS, el orden de XP: las de 2038 se quedan", Directory.GetDirectories(raiz, "2038*").Length == 3); return; }
            Si("con 3 copias de 2038 y tope de 3: se quedan las 3 buenas mas nuevas", Directory.GetDirectories(raiz).Length == 3 && Directory.GetDirectories(raiz, "2038*").Length == 0 && Directory.Exists(ultima));
            Copia(raiz, new DateTime(2038, 1, 1), "rocola_volumenes.txt", Txt("futuro\n"));
            string t = Path.Combine(dir, "rocola_volumenes.txt"); File.WriteAllBytes(t, new byte[300]);
            Si("y una tabla en ceros vuelve de la ultima buena, no de la de 2038", RocolaOsRespaldoDias.RecuperaTabla(t, raiz, out desde) == RocolaOsRespaldoDias.Vuelta.DelRespaldo && File.ReadAllText(t) == "dia 0\n" && desde == ultima);
        }

        // ---- en ceros, sana
        private static void Ceros(string dir)
        {
            string vacia = Path.Combine(dir, "c-vacia.txt"), ceros = Path.Combine(dir, "c-ceros.txt"), texto = Path.Combine(dir, "c-texto.txt"), lejos = Path.Combine(dir, "c-lejos.bin");
            File.WriteAllBytes(vacia, new byte[0]); File.WriteAllBytes(ceros, new byte[5000]); File.WriteAllText(texto, "abc\n");
            byte[] l = new byte[70001]; l[70000] = (byte)'x'; File.WriteAllBytes(lejos, l);
            Si("vacia: ni en ceros ni sana (de una vacia ya se encarga XP con su .bak)", !RocolaOsRespaldoDias.EnCeros(vacia) && !RocolaOsRespaldoDias.Sana(vacia));
            Si("todo ceros: en ceros", RocolaOsRespaldoDias.EnCeros(ceros) && !RocolaOsRespaldoDias.Sana(ceros));
            Si("con texto: sana", !RocolaOsRespaldoDias.EnCeros(texto) && RocolaOsRespaldoDias.Sana(texto));
            Si("ceros y un byte al final, pasado el primer trozo de 64 KB: sana", !RocolaOsRespaldoDias.EnCeros(lejos) && RocolaOsRespaldoDias.Sana(lejos));
            Si("la que no existe: ni en ceros ni sana", !RocolaOsRespaldoDias.EnCeros(Path.Combine(dir, "no-esta")) && !RocolaOsRespaldoDias.Sana(Path.Combine(dir, "no-esta")));
        }

        // ---- la tabla vuelve
        private static void Vuelve(string dir)
        {
            string datos = Path.Combine(dir, "v-datos"), raiz = Path.Combine(dir, "v-respaldo"), desde;
            Directory.CreateDirectory(datos); Directory.CreateDirectory(raiz);
            string t = Path.Combine(datos, "rocola_volumenes.txt");

            File.WriteAllText(t, "bien\n");
            Si("una tabla sana no se toca", RocolaOsRespaldoDias.RecuperaTabla(t, raiz, out desde) == RocolaOsRespaldoDias.Vuelta.Nada && File.ReadAllText(t) == "bien\n");

            File.WriteAllBytes(t, new byte[300]); File.WriteAllText(t + ".bak", "de la copia\n");
            Si("en ceros con su .bak sana: vuelve de la .bak, que se queda", RocolaOsRespaldoDias.RecuperaTabla(t, raiz, out desde) == RocolaOsRespaldoDias.Vuelta.DeSuCopia
                && File.ReadAllText(t) == "de la copia\n" && File.ReadAllText(t + ".bak") == "de la copia\n" && desde == t + ".bak");

            // la .bak tambien en ceros; en el respaldo: la mas vieja v1, luego v2, y la mas nueva ya en ceros (se respaldo despues del apagon)
            File.WriteAllBytes(t, new byte[300]); File.WriteAllBytes(t + ".bak", new byte[300]);
            Copia(raiz, D0.AddDays(-2), "rocola_volumenes.txt", Txt("v1\n"));
            string v2 = Copia(raiz, D0.AddDays(-1), "rocola_volumenes.txt", Txt("v2\n"));
            Copia(raiz, D0, "rocola_volumenes.txt", new byte[300]);
            Copia(raiz, D0.AddHours(1), "otra_tabla.txt", Txt("no es esta\n"));   // la mas nueva de todas no la tiene
            Si("en ceros y su .bak tambien: vuelve de la copia SANA mas nueva del respaldo (v2), no de la que ya estaba en ceros",
                RocolaOsRespaldoDias.RecuperaTabla(t, raiz, out desde) == RocolaOsRespaldoDias.Vuelta.DelRespaldo && File.ReadAllText(t) == "v2\n" && desde == v2);

            string t2 = Path.Combine(datos, "rocola_teclas.txt");
            File.WriteAllBytes(t2, new byte[100]);
            Si("en ceros y sin nada sano: se queda como estaba (lo dice en rocola_error.txt)", RocolaOsRespaldoDias.RecuperaTabla(t2, raiz, out desde) == RocolaOsRespaldoDias.Vuelta.SinNadaSano
                && RocolaOsRespaldoDias.EnCeros(t2) && new FileInfo(t2).Length == 100);

            string t3 = Path.Combine(datos, "otra_tabla.txt");
            Si("una tabla que falta no vuelve (puede ser que se borro a proposito; XP ya trae la de su .bak)", RocolaOsRespaldoDias.RecuperaTabla(t3, raiz, out desde) == RocolaOsRespaldoDias.Vuelta.Nada && !File.Exists(t3));

            Si("no quedan temporales", Directory.GetFiles(datos, "*.rocola-os-vuelve").Length == 0);
        }
    }
}
