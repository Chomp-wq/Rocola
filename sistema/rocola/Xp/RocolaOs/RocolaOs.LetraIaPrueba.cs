// LA PRUEBA DE «LETRA A TIEMPO CON IA» (la 64; RocolaOs.LetraIa.cs): con la rocola de verdad (su hilo «letra_alinea», su tabla y el hilo de la letra)
// contra un rocola-letra DE MENTIRA (Pruebas/RocolaOs/letra-ia/rocola-letra-mentira.py), y la comprobacion de lo que contesta.
//   rocola-xp --prueba-letra-ia CANCION.mp3 LETRA.lrc MENTIRA.py CARPETA        (todo: Pruebas/RocolaOs/letra-ia/prueba.sh)
//   rocola-xp --prueba-letra-ia real CANCION.mp3 LETRA.lrc                       con el programa de verdad que va dentro: lo saca, lo pregunta y mide
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsLetraIaPrueba
    {
        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static string mentiraDir, mp3, lrc;
        private static int copias;

        private static RocolaOsLetra Letra(string ruta)
        {
            List<double> t = new List<double>(); List<string> v = new List<string>();
            foreach (string s in File.ReadAllLines(lrc))
            {
                int c = s.IndexOf(']');
                if (!s.StartsWith("[", StringComparison.Ordinal) || c < 0 || s.Length < 6 || !char.IsDigit(s[1])) continue;
                string[] m = s.Substring(1, c - 1).Split(':');
                t.Add(int.Parse(m[0], CultureInfo.InvariantCulture) * 60 + double.Parse(m[1], CultureInfo.InvariantCulture));
                v.Add(s.Substring(c + 1).Trim());
            }
            return new RocolaOsLetra(ruta, "LRCLIB", true, t.ToArray(), v.ToArray());
        }
        private static string Copia() { string r = Path.Combine(Path.GetTempPath(), "ia-" + Environment.ProcessId + "-" + (++copias) + ".mp3"); File.Copy(mp3, r, true); return r; }
        private static RocolaOsLetraSuena.Pedido Ped(string r) { return new RocolaOsLetraSuena.Pedido { Ruta = r, Titulo = "Prueba", Artista = "Nadie", Disco = "Disco", Mp3 = r, Duracion = 75 }; }
        private static RocolaOsLetra Actual { get { return RocolaOsLetraSuena.Actual; } }
        private static void Suena(string r)
        {
            RocolaOsLetraSuena.PonEnMemoria(r, Letra(r));
            RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(r); RocolaOsLetraSuena.Pide(Ped(r));
        }
        private static void Siguiente(string r) { RocolaOsLetraSuena.PonEnMemoria(r, Letra(r)); RocolaOsLetraAlinea.Siguiente(Ped(r)); }
        private static bool Espera(Func<bool> f, double s)
        {
            long fin = Environment.TickCount64 + (long)(s * 1000);
            while (Environment.TickCount64 < fin) { if (f()) return true; Thread.Sleep(30); }
            return f();
        }
        private static bool Quieto() { return Espera(() => !RocolaOsLetraAlinea.Midiendo, 60); }
        private static string[] Veces() { string f = Path.Combine(mentiraDir, "veces"); return File.Exists(f) ? File.ReadAllLines(f) : new string[0]; }
        private static bool Vivo(string renglon) { return Directory.Exists("/proc/" + renglon.Split(' ')[0]); }   // (un zombi tambien tiene carpeta)
        private static string Tabla() { try { return File.ReadAllText(RocolaOsLetraAlineaTabla.Ruta); } catch { return ""; } }
        private static int EnTabla(string ruta, string algoritmo)
        {
            int n = 0;
            foreach (string s in Tabla().Split('\n')) { string[] c = s.Split('\t'); if (c.Length > 5 && c[0] == ruta && c[4] == algoritmo) n++; }
            return n;
        }
        private static void Modo(string m) { File.WriteAllText(Path.Combine(mentiraDir, "modo"), m); }
        private static void Limpia(bool tabla)
        {
            RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(null); RocolaOsLetraAlinea.Siguiente(null);
            Thread.Sleep(100); Quieto();
            RocolaOsLetraIa.Olvida(); RocolaOsLetraAlinea.Olvida();
            if (tabla) { try { File.Delete(RocolaOsLetraAlineaTabla.Ruta); } catch { } }
            RocolaOsLetraAlineaTabla.Olvida();
            try { File.Delete(Path.Combine(mentiraDir, "veces")); } catch { }
            RocolaOs.PonAjuste("letra_ia", "1"); RocolaOs.PonAjuste("letra_alinea", "1");
        }
        // todos los tiempos de una letra, de renglon y de palabra
        private static string Todo(RocolaOsLetra l)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < l.Tiempos.Length; i++)
            {
                sb.Append(l.Tiempos[i].ToString("R", CultureInfo.InvariantCulture)).Append(':');
                if (l.Palabras != null && l.Palabras[i] != null) sb.Append(string.Join(",", l.Palabras[i].Ini)).Append('/').Append(string.Join(",", l.Palabras[i].Fin));
                sb.Append(';');
            }
            return sb.ToString();
        }
        private static bool Iguales(RocolaOsLetra a, RocolaOsLetra b)
        {
            if (a == null || b == null || a.Tiempos.Length != b.Tiempos.Length) return false;
            for (int i = 0; i < a.Tiempos.Length; i++) if (Math.Abs(a.Tiempos[i] - b.Tiempos[i]) > 0.0015) return false;
            return true;
        }

        internal static int Corre(string[] a)
        {
            bool real = a.Length > 2 && a[0] == "real";
            if (!real && a.Length < 4) { Console.WriteLine("uso: --prueba-letra-ia CANCION.mp3 LETRA.lrc MENTIRA.py CARPETA"); return 2; }
            mp3 = a[real ? 1 : 0]; lrc = a[real ? 2 : 1];
            RocolaOs.PonAjuste("letra_cielo", "1"); RocolaOs.PonAjuste("letra_alinea", "1"); RocolaOs.PonAjuste("letra_ia", "1");
            if (real && a.Length > 3) return Muestra(a[3]);
            if (real) return Real();
            string mentira = a[2]; mentiraDir = a[3];
            Environment.SetEnvironmentVariable("ROCOLA_MENTIRA_DIR", mentiraDir);
            Environment.SetEnvironmentVariable("ROCOLA_LETRA_IA_PROGRAMA", mentira);

            Contestaciones();
            Si("la clave letra_ia viene encendida de fabrica", RocolaOsUnicaFabrica());

            // 1. apagada: igual que antes
            Limpia(true); RocolaOs.PonAjuste("letra_ia", "0"); Modo("bien0");
            string m = Copia(); Suena(m);
            bool alineo = Espera(() => Actual != null && Actual.Original != null, 60); Quieto();
            RocolaOsLetra deSiempre = Actual;
            Si("apagada: la alinea la de siempre, no se abre nada y en la tabla solo su algoritmo 2", alineo && !deSiempre.DeIa && Veces().Length == 0 && EnTabla(m, "2") == 1 && EnTabla(m, "31") == 0);

            // 2. lo que suena: primero la de siempre, despues la IA
            Limpia(true); Modo("tarda");
            m = Copia(); Suena(m);
            bool antes = Espera(() => Actual != null && Actual.Original != null && !Actual.DeIa, 60);
            Si("suena: primero se pone la de siempre (con la IA aun trabajando)", antes);
            bool despues = Espera(() => Actual != null && Actual.DeIa, 60); Quieto();
            RocolaOsLetra ia = Actual;
            Si("suena: despues la cambia la IA; uso 100", despues && Veces().Length == 1 && Veces()[0].EndsWith(" 100", StringComparison.Ordinal));
            RocolaOsLetra o = Letra(m);
            double[] bas = o.Tiempos;
            Si("suena: el primer verso empieza donde dice la IA (" + (ia != null ? ia.Tiempos[0].ToString("0.000", CultureInfo.InvariantCulture) : "?") + ")", despues && Math.Abs(ia.Tiempos[0] - (bas[0] - 1.8 + 0.1)) < 0.0015 && ia.Palabras[0] != null);
            int conTexto = 0, tercero = -1; for (int i = 0; i < o.Versos.Length; i++) if (o.Versos[i].Length > 0 && ++conTexto == 3) { tercero = i; break; }
            Si("suena: el verso con U=0 queda como venia mas el desfase", despues && Math.Abs(ia.Tiempos[tercero] - (bas[tercero] - 1.8)) < 0.0015);
            bool orden = despues; for (int i = 1; despues && i < ia.Tiempos.Length; i++) if (ia.Tiempos[i] < ia.Tiempos[i - 1]) orden = false;
            Si("suena: los tiempos quedan en orden y cada verso con sus palabras", orden && ia.Palabras[1].Ini.Length == RocolaOsLetraPalabras.Tokens(o.Versos[1]).Length);
            Si("suena: en la tabla, la de siempre (2) y la de la IA (31)", EnTabla(m, "2") == 1 && EnTabla(m, "31") == 1);
            Si("suena: el proceso ya no esta (ni zombi)", !Vivo(Veces()[0]) && RocolaOsLetraIa.Hechas == 1);

            // 3. guardada y releida: nada se vuelve a abrir
            RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(null); Thread.Sleep(200);
            RocolaOsLetraAlinea.Olvida(); RocolaOsLetraIa.Olvida(); RocolaOsLetraAlineaTabla.Olvida(); File.Delete(Path.Combine(mentiraDir, "veces"));
            Suena(m);
            bool leida = Espera(() => Actual != null && Actual.DeIa, 20); Quieto();
            Si("tabla releida: la misma letra de la IA sin abrir nada", leida && Iguales(Actual, ia) && Veces().Length == 0);

            // 4. apagar la clave con la letra de la IA puesta: vuelve la de siempre; encenderla: vuelve la de la IA
            RocolaOs.PonAjuste("letra_ia", "0");
            RocolaOsLetraSuena.Mira(m, 0.1);
            bool vuelve = Espera(() => { RocolaOsLetraSuena.Mira(m, 0.1); return Actual != null && !Actual.DeIa && Actual.Original != null; }, 20);
            Si("apagar la clave: la letra vuelve a la de siempre", vuelve);
            RocolaOs.PonAjuste("letra_ia", "1");
            Si("encenderla con la cancion sonando: vuelve la de la IA", Espera(() => { RocolaOsLetraSuena.Mira(m, 0.1); return Actual != null && Actual.DeIa; }, 20));

            // 5. el cambio a media cancion: hasta el verso que se canta, lo que se veia
            RocolaOsLetra mez = RocolaOsLetraIa.Cambia(deSiempreDe(o, deSiempre), RocolaOsLetraIa.Aplica(o, null, "S|-1800|90|" + Todos(o, -1.7)), o.Tiempos[5] - 1.8 + 0.5);
            RocolaOsLetra ds = deSiempreDe(o, deSiempre);
            int i0 = ds.En(o.Tiempos[5] - 1.8 + 0.5, out _);
            bool igualAntes = mez != null; for (int i = 0; igualAntes && i <= i0; i++) if (mez.Tiempos[i] != ds.Tiempos[i]) igualAntes = false;
            Si("a media cancion: hasta el verso " + i0 + " como se veia y desde el siguiente la IA", igualAntes && i0 >= 1 && Math.Abs(mez.Tiempos[i0 + 1] - (o.Tiempos[i0 + 1] - 1.7)) < 0.0015);

            // 6. la siguiente: la IA directo, al 60 %
            Limpia(true); Modo("bien");
            string s = Copia(); Siguiente(s);
            bool enTabla = Espera(() => EnTabla(s, "31") == 1, 60); Quieto();
            Si("siguiente: la IA directo (sin medir la de siempre), uso 60", enTabla && EnTabla(s, "2") == 0 && Veces().Length == 1 && Veces()[0].EndsWith(" 60", StringComparison.Ordinal));
            Suena(s); RocolaOsLetraAlinea.Siguiente(null);
            Si("siguiente: al sonar ya sale la de la IA, sin abrir otra vez", Espera(() => Actual != null && Actual.DeIa, 10) && Veces().Length == 1);

            // 7. la siguiente empieza a sonar con la IA a medias: mientras, la de siempre
            Limpia(true); Modo("tarda");
            s = Copia(); Siguiente(s);
            Espera(() => Veces().Length == 1, 30);
            Suena(s); RocolaOsLetraAlinea.Siguiente(null);
            bool mientras = Espera(() => Actual != null && Actual.Original != null && !Actual.DeIa, 5.5);
            Si("siguiente ya sonando: la de siempre mientras la IA acaba", mientras);
            Si("siguiente ya sonando: despues la de la IA, con un solo proceso", Espera(() => Actual != null && Actual.DeIa, 30) && Veces().Length == 1);

            // 8. no segura
            foreach (string modo in new[] { "nosegura", "nocuadra" })
            {
                Limpia(true); Modo(modo); m = Copia(); Suena(m);
                Espera(() => EnTabla(m, "31") == 1, 60); Quieto();
                Si(modo + ": se guarda el «no» y se queda la de siempre", Tabla().Contains("\t31\tN|", StringComparison.Ordinal) && Actual != null && !Actual.DeIa && RocolaOsLetraIa.NoSeguras == 1 && RocolaOsLetraIa.Fallas == 0);
                Limpia(true); Modo(modo); s = Copia(); Siguiente(s);
                Espera(() => EnTabla(s, "2") == 1, 60); Quieto();
                Si(modo + " en la siguiente: entonces la de siempre", EnTabla(s, "31") == 1 && EnTabla(s, "2") == 1);
            }

            // 8b. la que tumbo el programa no se vuelve a intentar, y las demas si
            Limpia(true); Modo("muere"); m = Copia(); Suena(m);
            bool una = Espera(() => RocolaOsLetraIa.Fallas == 1, 40); Quieto();
            Modo("bien0"); RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(null); Thread.Sleep(200);
            Suena(m); Espera(() => Actual != null && Actual.Original != null, 60); Thread.Sleep(800); Quieto();
            Si("la que tumbo el programa vuelve a sonar: no se abre otra vez", una && Veces().Length == 1 && RocolaOsLetraIa.Fallas == 1 && Actual != null && !Actual.DeIa);
            m = Copia(); Suena(m);
            Si("y otra cancion si se hace", Espera(() => Actual != null && Actual.DeIa, 60) && Quieto() && Veces().Length == 2);

            // 9. muere a medias, no contesta, basura: fallas; a la tercera seguida no se intenta mas
            Limpia(true); Environment.SetEnvironmentVariable("ROCOLA_LETRA_IA_TOPE_S", "4");
            int n = 0;
            foreach (string modo in new[] { "muere", "nunca", "basura" })
            {
                Modo(modo); m = Copia(); Suena(m); n++;
                bool cayo = Espera(() => RocolaOsLetraIa.Fallas == n, 40); Quieto();
                Si(modo + ": cuenta como falla, no se guarda nada de la IA, se queda la de siempre y no queda proceso",
                    cayo && EnTabla(m, "31") == 0 && Actual != null && !Actual.DeIa && Actual.Original != null && Veces().Length == n && !Vivo(Veces()[n - 1]));
            }
            Modo("bien"); m = Copia(); Suena(m);
            Espera(() => Actual != null && Actual.Original != null, 60); Thread.Sleep(500); Quieto();
            Si("la memoria que pide: 450 una de 4 minutos (se queda en el piso de 500) y 850 una de 20", RocolaOsLetraIa.MinimaDe(240) == 450 && RocolaOsLetraIa.MinimaDe(5000) == 850);
            Si("3 fallas seguidas: ya no se abre mas", RocolaOsLetraIa.Rendida && Veces().Length == 3 && !Actual.DeIa);
            Environment.SetEnvironmentVariable("ROCOLA_LETRA_IA_TOPE_S", null);

            // 10. tarda y la cancion cambia: se mata
            Limpia(true); Modo("nunca"); m = Copia(); Suena(m);
            Espera(() => Veces().Length == 1, 40);
            RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(null);
            Si("cambia la cancion: se mata y no cuenta como falla", Espera(() => !Vivo(Veces()[0]), 3) && Quieto() && RocolaOsLetraIa.Fallas == 0);

            // 10b. diez saltos seguidos con la IA a medias
            Limpia(true); Modo("tarda");
            string[] diez = new string[10];
            for (int i = 0; i < diez.Length; i++) { diez[i] = Copia(); Suena(diez[i]); Espera(() => Veces().Length > i, i % 2 == 0 ? 1.5 : 0.1); }
            bool laUltima = Espera(() => Actual != null && Actual.Ruta == diez[9] && Actual.DeIa, 90); Quieto();
            int vivos = 0, deOtras = 0; foreach (string x in Veces()) if (Vivo(x)) vivos++;
            for (int i = 0; i < 9; i++) deOtras += EnTabla(diez[i], "31");
            Si("10 saltos seguidos: la ultima con su IA, " + Veces().Length + " procesos y ninguno vivo ni zombi, nada de la IA de las saltadas, sin fallas",
                laUltima && vivos == 0 && deOtras == 0 && RocolaOsLetraIa.Fallas == 0);

            // 10c. lo que se saca a RUN no cabe: no se queda a medias ocupandola
            string lleno = Path.Combine(mentiraDir, "lleno"); Directory.CreateDirectory(Path.Combine(lleno, RocolaOsLetraIa.Recurso));   // (una carpeta donde va el programa: el cambio de nombre falla)
            bool fallo = false; try { fallo = RocolaOsLetraIa.Saca(lleno) == null; } catch { fallo = true; }
            Si("si sacar el programa falla, no queda la copia a medias", fallo && !File.Exists(Path.Combine(lleno, RocolaOsLetraIa.Recurso + ".t")));

            // 10d. (la 68) se muere por una instruccion que no existe (132): se abre otra vez sin XOP, no cuenta como falla y ya va asi
            Limpia(true); Modo("ilegal"); m = Copia(); Suena(m);
            bool sinXop = Espera(() => Actual != null && Actual.DeIa, 60); Quieto();
            int dosVeces = Veces().Length;
            string m2 = Copia(); Suena(m2);
            bool sinXop2 = Espera(() => Actual != null && Actual.Ruta == m2 && Actual.DeIa, 60); Quieto();
            Si("muere con 132: se abre otra vez sin XOP y sale la de la IA, sin fallas; la siguiente ya se abre sin XOP (" + dosVeces + " y " + (Veces().Length - dosVeces) + " veces)",
                sinXop && sinXop2 && dosVeces == 2 && Veces().Length == 3 && RocolaOsLetraIa.Fallas == 0);
            Limpia(true); Modo("ilegal-siempre"); m = Copia(); Suena(m);
            bool dos132 = Espera(() => Veces().Length == 2 && RocolaOsLetraIa.Fallas == 1, 60); Quieto();
            Si("con 132 tambien sin XOP: una sola vez mas y cuenta como una falla", dos132 && Veces().Length == 2 && RocolaOsLetraIa.Fallas == 1 && Actual != null && !Actual.DeIa);

            // 11. apagar la clave a la mitad
            Limpia(true); Modo("nunca"); m = Copia(); Suena(m);
            Espera(() => Veces().Length == 1, 40);
            RocolaOs.PonAjuste("letra_ia", "0");
            Si("apagar la clave a la mitad: se mata, sin falla, y queda la de siempre", Espera(() => !Vivo(Veces()[0]), 3) && Quieto() && RocolaOsLetraIa.Fallas == 0 && Actual != null && !Actual.DeIa);

            // 11b. y volver a encenderla en la misma cancion: se vuelve a pedir
            RocolaOsLetraSuena.Mira(m, 0.1); Thread.Sleep(300); Modo("bien"); RocolaOs.PonAjuste("letra_ia", "1");
            Si("volver a encenderla en la misma cancion: se pide otra vez y sale la de la IA", Espera(() => { RocolaOsLetraSuena.Mira(m, 0.1); return Actual != null && Actual.DeIa; }, 30));
            Quieto();

            // 12. sin AVX/FMA
            Limpia(true); Modo("bien");
            string cpu = Path.Combine(mentiraDir, "cpuinfo"); File.WriteAllText(cpu, "processor\t: 0\nflags\t\t: fpu sse sse2 avx\n");
            Environment.SetEnvironmentVariable("ROCOLA_LETRA_IA_CPUINFO", cpu);
            m = Copia(); Suena(m); Espera(() => Actual != null && Actual.Original != null, 60); Quieto();
            Si("sin FMA: no se abre y se queda la de siempre", Veces().Length == 0 && !Actual.DeIa && Actual.Original != null);
            Environment.SetEnvironmentVariable("ROCOLA_LETRA_IA_CPUINFO", null);

            // 12b. a media cancion y despues la misma otra vez; el celular se entera; la posicion no es la de hace un segundo
            Limpia(true); Modo("tarda"); m = Copia(); Suena(m);
            Espera(() => Actual != null && Actual.Original != null, 60);
            RocolaOsLetraSuena.Mira(m, 30);
            int cambios = RocolaOsLetraSuena.Cambios;
            Thread.Sleep(600);
            double vista = RocolaOsLetraSuena.PosVista;
            Si("la posicion que ve la IA cuenta lo pasado desde el ultimo latido (" + vista.ToString("0.00", CultureInfo.InvariantCulture) + " s, visto 30)", vista > 30.55 && vista < 31.6);
            bool llego = Espera(() => Actual != null && Actual.DeIa, 60); Quieto();
            RocolaOsLetra mezcla = Actual;
            Si("a media cancion: mezcla, con la de la IA entera a la mano, y el celular se entera (cambios " + cambios + " -> " + RocolaOsLetraSuena.Cambios + ")",
                llego && mezcla.Entera != null && !Iguales(mezcla, mezcla.Entera) && RocolaOsLetraSuena.Cambios > cambios);
            RocolaOsLetraSuena.Mira(m, 31);
            bool sigueIgual = ReferenceEquals(Actual, mezcla);
            RocolaOsLetraSuena.Mira(m, 0.2);
            Si("la misma otra vez (repetir): la de la IA entera desde el primer verso", llego && sigueIgual && ReferenceEquals(Actual, mezcla.Entera));

            // 12c. la tabla con un renglon a medias (apagon): el que sigue no se pega a el
            Limpia(true);
            string ta = RocolaOsLetraAlineaTabla.Ruta, ka = "/a.mp3\t1\t2\t3\t31", kb = "/b.mp3\t1\t2\t3\t31";
            RocolaOsLetraAlineaTabla.Pon(ka, "N|uno");
            File.AppendAllText(ta, "/c.mp3\t1\t2\t3\t31\tS|0|80|100,2");
            RocolaOsLetraAlineaTabla.Olvida();
            RocolaOsLetraAlineaTabla.Pon(kb, "N|dos");
            RocolaOsLetraAlineaTabla.Olvida();
            Si("renglon a medias: se quita; los demas se leen", RocolaOsLetraAlineaTabla.Lee(ka) == "N|uno" && RocolaOsLetraAlineaTabla.Lee(kb) == "N|dos"
                && RocolaOsLetraAlineaTabla.Lee("/c.mp3\t1\t2\t3\t31") == null && RocolaOsLetraAlineaTabla.Renglones == 2);

            // 12d. (la 65) lo medido con el programa de antes: se mide UNA vez mas, lo demas de la tabla no se toca, y al volver al de antes sigue lo suyo
            Limpia(true); Modo("bien"); m = Copia();
            RocolaOsLetraAlineaTabla.Pon(ka, "N|uno"); Suena(m);
            Espera(() => EnTabla(m, "31") == 1, 60); Quieto();
            string antesT = Tabla();
            void Otra(string version)
            {
                RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(null); Thread.Sleep(200); Quieto();
                RocolaOsLetraAlinea.Olvida(); RocolaOsLetraIa.Olvida(); RocolaOsLetraAlineaTabla.Olvida();
                File.WriteAllText(Path.Combine(mentiraDir, "version"), version); Modo("tarda"); Suena(m);
            }
            Otra("2");
            bool sale = Espera(() => Actual != null && Actual.Original != null && !Actual.DeIa, 5);
            bool mide = Espera(() => Actual != null && Actual.DeIa, 60); Quieto(); string nuevaT = Tabla();
            Si("programa nuevo: la letra sale mientras (la de siempre, sin medirla otra vez), se mide una vez y solo se anade su renglon",
                sale && mide && Veces().Length == 2 && EnTabla(m, "32") == 1 && EnTabla(m, "2") == 1 && nuevaT.StartsWith(antesT, StringComparison.Ordinal) && nuevaT.Split('\n').Length == antesT.Split('\n').Length + 1);
            Otra("2");
            Si("y ya no se vuelve a medir", Espera(() => Actual != null && Actual.DeIa, 5) && Quieto() && Veces().Length == 2 && Tabla() == nuevaT);
            Otra("1");
            Si("de vuelta con el de antes: lo suyo, sin medir ni tocar la tabla", Espera(() => Actual != null && Actual.DeIa, 5) && Quieto() && Veces().Length == 2 && Tabla() == nuevaT);
            File.Delete(Path.Combine(mentiraDir, "version"));

            // 12e. (la 67) la misma letra con sus palabras llega con la IA a medias: no se corta ni se vuelve a medir, y se pone sobre ella
            void Llega(string r, RocolaOsLetra l) { RocolaOsLetraSuena.PonEnMemoria(r, l); RocolaOsLetraSuena.Quita(); RocolaOsLetraSuena.Pide(Ped(r)); }
            Limpia(true); Modo("tarda"); m = Copia(); Suena(m);
            Espera(() => Veces().Length == 1, 40);
            Llega(m, ConPalabras(Letra(m), 0));
            bool puesta = Espera(() => Actual != null && Actual.DeIa, 60); Quieto();
            Si("la letra con palabras a media IA: una sola medida, puesta sobre ella, y la de siempre de las dos", puesta && Veces().Length == 1 && EnTabla(m, "31") == 2 && EnTabla(m, "2") == 2);
            // y despues de medida, cualquiera de las dos sale sin medir (la memoria y la tabla)
            RocolaOsLetraAlinea.Olvida(); RocolaOsLetraIa.Olvida(); RocolaOsLetraAlineaTabla.Olvida();
            Llega(m, ConPalabras(Letra(m), 0));
            Si("medida sin palabras: con ellas no se vuelve a medir", Espera(() => Actual != null && Actual.DeIa, 20) && Quieto() && Veces().Length == 1);
            // 12f. otro tiempo de renglon (10 ms) es otra entrada: se corta y se mide la que llego
            Limpia(true); Modo("tarda"); m = Copia(); Suena(m);
            Espera(() => Veces().Length == 1, 40);
            Llega(m, ConPalabras(Letra(m), 0.01));
            bool otra = Espera(() => Veces().Length == 2 && Actual != null && Actual.DeIa, 60); Quieto();
            Si("un renglon 10 ms movido: otra medida (la primera se corta)", otra && EnTabla(m, "31") == 1);
            // 12g. lo que midio la 66 con palabras (su clave) no se vuelve a medir
            Limpia(true); Modo("bien"); m = Copia(); RocolaOsLetra conP = ConPalabras(Letra(m), 0);
            RocolaOsLetraAlineaTabla.Pon(RocolaOsLetraAlinea.ClaveDe(m, RocolaOsAlineaCalcula.Huella(conP), "31"), "N|lo de la 66");
            Llega(m, conP); RocolaOsLetraAlinea.Suena(m);
            Si("lo que midio la 66 con palabras: no se vuelve a medir", Espera(() => EnTabla(m, "2") == 1, 40) && Quieto() && Veces().Length == 0);

            // 12h. sin desfase, el verso que la IA no da se queda como lo deja la de siempre de ESA letra: medida sin palabras y despues con ellas (sin abrir la IA),
            // igual que si hubiera llegado con palabras
            Limpia(true); Modo("bien0"); m = Copia(); Suena(m);
            bool sinP = Espera(() => Actual != null && Actual.DeIa, 60) && Quieto();
            Llega(m, ConPalabras(Letra(m), 0));
            bool con = Espera(() => Actual != null && Actual.DeIa && Actual.Original.Palabras != null, 60) && Quieto();
            RocolaOsLetra vale = Actual.Entera ?? Actual; int abiertas = Veces().Length;
            Limpia(true); s = Copia(); RocolaOsLetraAlinea.Suena(s); Llega(s, ConPalabras(Letra(s), 0));
            bool directa = Espera(() => Actual != null && Actual.DeIa, 60) && Quieto();
            Si("la que se aprovecha queda igual que midiendola con palabras, tambien el verso que la IA no da", sinP && con && abiertas == 1 && directa && Veces().Length == 1
                && Todo(vale) == Todo(Actual.Entera ?? Actual) && Math.Abs(vale.Tiempos[tercero] - o.Tiempos[tercero]) > 0.05);

            // 13. cerrar la rocola a la mitad (la ultima: el hilo ya no vuelve)
            Limpia(true); Modo("nunca"); m = Copia(); Suena(m);
            Espera(() => Veces().Length == 1 && Vivo(Veces()[0]), 40);
            long t0 = Environment.TickCount64;
            RocolaOsLetraSuena.Para(); RocolaOsLetraAlinea.Para();
            Si("cerrar la rocola a la mitad: sin huerfanos (en " + (Environment.TickCount64 - t0) + " ms)", Espera(() => !Vivo(Veces()[0]), 3));

            Console.WriteLine(bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
        private static bool RocolaOsUnicaFabrica() { return Form1.UnicaB.Fab(RocolaOsLetraIa.Clave); }
        // una «de siempre» con los mismos versos que o
        private static RocolaOsLetra deSiempreDe(RocolaOsLetra o, RocolaOsLetra de)
        {
            double[] t = new double[o.Tiempos.Length];
            for (int i = 0; i < t.Length; i++) t[i] = o.Tiempos[i] - 1.8;
            return new RocolaOsLetra(o.Ruta, "LRCLIB", true, t, o.Versos) { Original = o };
        }
        private static string Todos(RocolaOsLetra o, double mueve)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < o.Versos.Length; i++)
            {
                int n = RocolaOsLetraPalabras.Tokens(o.Versos[i]).Length; if (n == 0) continue;
                for (int q = 0; q <= n; q++) sb.Append((long)Math.Round((o.Tiempos[i] + mueve + q * 0.2) * 1000)).Append(q < n ? ',' : ';');
            }
            return sb.ToString();
        }

        // la misma letra como la da LRCLIB con palabras (mueve: el primer renglon, en s)
        private static RocolaOsLetra ConPalabras(RocolaOsLetra l, double mueve)
        {
            double[] t = (double[])l.Tiempos.Clone(); t[0] += mueve;
            RocolaOsLetra r = new RocolaOsLetra(l.Ruta, "LRCLIB", true, t, l.Versos) { Palabras = new RocolaOsLetraPal[l.Versos.Length] };
            for (int i = 0; i < t.Length; i++)
            {
                int n = RocolaOsLetraPalabras.Tokens(l.Versos[i]).Length; if (n == 0) continue;
                double[] a = new double[n], b = new double[n];
                for (int q = 0; q < n; q++) { a[q] = t[i] + q * 0.2; b[q] = a[q] + 0.2; }
                r.Palabras[i] = new RocolaOsLetraPal(a, b);
            }
            return r;
        }

        // LO QUE CONTESTA, comprobado (sin procesos)
        private static void Contestaciones()
        {
            var l = new RocolaOsLetra("/x.mp3", "LRCLIB", true, new[] { 10.0, 14, 18, 21 }, new[] { "uno dos", "tres", "", "cuatro cinco" });
            var con = new List<int> { 0, 1, 3 };
            const string Ok = "OK idioma=es usa=1 seguridad=0.8 desfase=0.5 renglones=3/3 cpu=1 memoria=200 porque=bien\n";
            string V(string a, string b, string c) { return Ok + a + "\n" + b + "\n" + c + "\n"; }
            var r = RocolaOsLetraIa.Lee(V("0 1 0.9 10.5 11 12", "1 0 0.1 14.5 15", "2 1 0.9 21.5 22 23"), l, con, 30);
            Si("contesta bien: segura", r != null && r.Segura && r.Texto == "S|500|80|10500,11000,12000;0;21500,22000,23000;");
            var x = RocolaOsLetraIa.Aplica(l, null, r.Texto);
            Si("aplicada: 10,5  14,5  (vacio 18,5)  21,5 y sus palabras", x != null && x.DeIa && x.Original == l && x.Tiempos[0] == 10.5 && x.Tiempos[1] == 14.5 && x.Tiempos[2] == 18.5 && x.Tiempos[3] == 21.5 && x.Palabras[0].Fin[1] == 12 && x.Palabras[1] == null);
            var z = RocolaOsLetraIa.Aplica(l, null, "S|0|80|10000,11000,19500;0;21000,22000,23000;");
            Si("aplicada: el que la IA no dio espera a que acabe lo cantado, el vacio que lo cierra tambien, y el orden se respeta", z != null && z.Tiempos[1] == 19.5 && z.Tiempos[2] == 21 && z.Tiempos[3] == 21);
            var z2 = RocolaOsLetraIa.Aplica(l, null, "S|0|80|10000,11000,12000;14000,19500;21000,22000,23000;");
            Si("aplicada: el vacio no empieza antes de que acabe lo cantado", z2 != null && z2.Tiempos[1] == 14 && z2.Tiempos[2] == 19.5 && z2.Tiempos[3] == 21);
            // (la 65) LOS QUE LA IA NO DIO, entre vecinos que se corrieron otra cosa que la cancion: con ellos; sin cortar al de antes ni taparlo; y en orden
            var lc = new RocolaOsLetra("/x.mp3", "LRCLIB", true, new[] { 10.0, 14, 18, 22, 26, 30 }, new[] { "uno dos", "tres", "cuatro", "cinco", "", "seis" });
            string Ts(RocolaOsLetra q) { return q == null ? "nada" : string.Join(" ", Array.ConvertAll(q.Tiempos, t => t.ToString("0.##", CultureInfo.InvariantCulture))); }
            void Va(string que, string texto, string debe) { string sale = Ts(RocolaOsLetraIa.Aplica(lc, null, texto)); Si(que + ": " + sale, sale == debe); }
            Va("sin dar entre dos corridos +2 y +4", "S|0|80|10000,11000,12000;16000,17000;0;26000,27000;0;", "10 16 21 26 28 32");
            Va("de otra version (-3 s): el final tambien se corre", "S|0|80|10000,11000,12000;11000,13000;15000,16000;0;0;", "10 11 15 19 23 27");
            Va("solo uno se movio: los demas en su hora", "S|0|80|10000,11000,12000;0;20000,21000;0;30000,31000;", "10 14 20 22 26 30");
            Va("el de antes aun se canta: no se corta", "S|0|80|10000,11000,15500;0;18000,19000;22000,23000;30000,31000;", "10 15.5 18 22 26 30");
            Va("y no se tapa aunque el de antes se haya ido mas lejos", "S|0|80|15000,16000,17500;0;18000,19000;22000,23000;30000,31000;", "15 17.5 18 22 26 30");
            Va("todos menos el de en medio, -0,5 de desfase", "S|-500|80|0;0;17500,18000;0;0;", "9.5 13.5 17.5 21.5 25.5 29.5");
            lc = new RocolaOsLetra("/x.mp3", "LRCLIB", true, new[] { 10.0, 10, 10, 22, 26, 30 }, lc.Versos);
            Va("tres a la misma hora y solo se dio el primero: los otros dos se reparten el hueco", "S|0|80|10000,11000,13000;0;0;17000,19000;30000,31000;", "10 13 13.75 17 26 30");
            void Otra(params double[] t) { lc = new RocolaOsLetra("/x.mp3", "LRCLIB", true, t, lc.Versos); }
            Otra(10, 14, 18, 22, 22, 22);
            Va("los ultimos de la letra a la misma hora, sin dar: uno tras otro", "S|0|80|10000,11000,12000;14000,15000;18000,19000;0;0;", "10 14 18 22 22.68 22.68");
            Otra(10, 14, 18, 22, 22, 30);
            Va("sin dar y con su vacio a la misma hora: no lo tapa", "S|0|80|10000,11000,12000;14000,15000;18000,19000;0;30000,31000;", "10 14 18 22 23.35 30");
            Otra(10, 14, 18, 22, 26, 27);
            Va("el vacio que espero no atrasa al que sigue", "S|0|80|10000,11000,12000;14000,15000;18000,25000;0;0;", "10 14 18 25 27 27");
            Otra(10, 14, 18, 18, 26, 30);
            Va("dos a la misma hora y la IA dio el segundo, mas tarde: el primero cabe antes", "S|0|80|12000,13000,14000;16000,17000;0;21000,22000;32000,33000;", "12 16 20.33 21 28.33 32");
            Otra(10, 14, 18, 22, 26, 30);
            Va("la ultima palabra del de antes, 0,3 s", "S|0|80|13000,14000,14010;0;18000,19000;22000,23000;30000,31000;", "13 14.3 18 22 26 30");
            // a media cancion: el que entra tarde trae sus palabras en su hora
            var tarde = new RocolaOsLetra("/x.mp3", "LRCLIB", true, new[] { 14.0, 18, 22, 26, 30, 34 }, lc.Versos);
            var cam = RocolaOsLetraIa.Cambia(tarde, RocolaOsLetraIa.Aplica(lc, null, "S|0|80|10000,11000,12000;13000,17000;17000,20000;22000,23000;30000,31000;"), 14.5);
            Si("a media cancion, el verso que ya se cantaba sale con sus palabras en su hora", cam.Tiempos[0] == 14 && Math.Abs(cam.Tiempos[1] - 14.01) < 1e-9 && cam.Palabras[1].Ini[0] == 13 && cam.Tiempos[2] == 17);
            string[] malas = {
                V("0 1 0.9 10.5 11", "1 1 0.9 14.5 15", "2 1 0.9 21.5 22 23"),      // faltan palabras
                V("0 1 0.9 11 10.5 12", "1 1 0.9 14.5 15", "2 1 0.9 21.5 22 23"),   // hacia atras
                V("0 1 0.9 10.5 11 12", "1 1 0.9 25 26", "2 1 0.9 21.5 22 23"),     // movido de mas
                V("0 1 0.9 10.5 11 12", "1 1 0.9 14.5 15", "2 1 0.9 21.5 22 99"),   // fuera de la cancion
                V("0 1 0.9 10.5 11 12", "1 1 0.9 14.5 NaN", "2 1 0.9 21.5 22 23"),
                V("0 1 0.9 10.5 11 12", "2 1 0.9 14.5 15", "1 1 0.9 21.5 22 23"),   // otro numero
                Ok + "0 1 0.9 10.5 11 12\n" };
            int no = 0; foreach (string s in malas) { var y = RocolaOsLetraIa.Lee(s, l, con, 30); if (y != null && !y.Segura && y.Texto.StartsWith("N|", StringComparison.Ordinal)) no++; }
            Si("lo que no cuadra es «no segura» (" + no + " de " + malas.Length + ")", no == malas.Length);
            // (la 65) lo que el programa no acepta no se le da (contaba como falla)
            bool Cabe(int n, string v) { string[] vs = new string[n]; Array.Fill(vs, v); double[] ts = new double[n]; var ks = new List<int>(); for (int i = 0; i < n; i++) { ts[i] = i * 0.1; ks.Add(i); } return RocolaOsLetraIa.Cabe(new RocolaOsLetra("/x.mp3", "LRCLIB", true, ts, vs), ks); }
            string la = string.Concat(System.Linq.Enumerable.Repeat("la ", 1300)).Trim();   // (3899 bytes)
            Si("una letra enorme no se le da: 2000 renglones si, 2001 no; uno de 3899 bytes si, de 3902 no; 58 485 bytes si, 62 384 no",
                Cabe(2000, "la vida es bella") && !Cabe(2001, "la") && Cabe(1, la) && !Cabe(1, la + " la") && Cabe(15, la) && !Cabe(16, la));
            // la columna con otras cosas (los tiempos nuevos ponen o quitan tramos sin voz): cada verso horneado sabe a donde pasa
            var c1 = RocolaOsLetraModelo.Arma(new RocolaOsLetra("/x.mp3", "LRCLIB", true, new[] { 10.0, 14, 16, 30 }, new[] { "uno", "dos", "", "tres" }), 40);
            var c2 = RocolaOsLetraModelo.Arma(new RocolaOsLetra("/x.mp3", "LRCLIB", true, new[] { 2.0, 9, 27, 30 }, new[] { "uno", "dos", "", "tres" }), 40);
            int[] mapa = RocolaOsLetraModelo.Mapa(c1, c2);
            Si("otra forma: [" + string.Join(",", c1.Verso) + "] a [" + string.Join(",", c2.Verso) + "] = [" + string.Join(",", mapa) + "]",
                !RocolaOsLetraModelo.MismaForma(c1, c2) && string.Join(",", mapa) == "-1,0,1,-1,2");
            Si("basura: ni se entiende", RocolaOsLetraIa.Lee("hola\n", l, con, 30) == null && RocolaOsLetraIa.Lee("OK usa=1\n", l, con, 30) == null);
        }

        // CON EL PROGRAMA DE VERDAD que va dentro de rocola-xp
        // «real CANCION LETRA SALIDA.json»: lo que se veria hoy (la de siempre) y con la IA, palabra por palabra (para ensenarlo o medirlo fuera)
        private static int Muestra(string salida)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder("{");
            foreach (string clave in new[] { "0", "1" })
            {
                Limpia(true); RocolaOs.PonAjuste("letra_ia", clave);
                string m = Copia(); Suena(m);
                Espera(() => Tabla().Contains(m, StringComparison.Ordinal) && (clave == "0" || Tabla().Contains("\t" + RocolaOsLetraIa.Algoritmo + "\t", StringComparison.Ordinal)), 120); Quieto();
                RocolaOsLetra l = Actual ?? Letra(m);
                sb.Append(clave == "0" ? "\"hoy\":[" : "],\"ia\":[");
                bool primero = true;
                for (int i = 0; i < l.Versos.Length; i++)
                {
                    string[] pal; double[] x, y; bool suyos = RocolaOsLetraPalabras.TiemposDe(l, i, 0, out pal, out x, out y);
                    if (pal.Length == 0) continue;
                    if (!primero) sb.Append(','); primero = false;
                    sb.Append("{\"suyos\":").Append(suyos ? 1 : 0).Append(",\"p\":[");
                    for (int q = 0; q < pal.Length; q++) sb.Append(q > 0 ? "," : "").Append("[\"").Append(pal[q].Replace("\\", "").Replace("\"", "'")).Append("\",")
                        .Append(x[q].ToString("0.000", CultureInfo.InvariantCulture)).Append(',').Append(y[q].ToString("0.000", CultureInfo.InvariantCulture)).Append(']');
                    sb.Append("]}");
                }
                Console.WriteLine((clave == "0" ? "hoy: " : "con la IA: ") + (l.DeIa ? "la de la IA" : l.Original != null ? "alineada como siempre" : "como venia"));
            }
            File.WriteAllText(salida, sb.Append("]}").ToString());
            return 0;
        }
        private static int Real()
        {
            string d = RocolaOs.Run("rocola-xp");
            string p = RocolaOsLetraIa.Saca(d);
            Si("va dentro y se saca a " + p, p != null);
            if (p == null) return 1;
            DateTime f = File.GetLastWriteTimeUtc(p);
            Thread.Sleep(1100);
            Si("la segunda vez no se copia; permisos 0700", RocolaOsLetraIa.Saca(d) == p && File.GetLastWriteTimeUtc(p) == f
                && File.GetUnixFileMode(p) == (UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute));
            Si("listo para usarse (su version: algoritmo " + (RocolaOsLetraIa.Prepara() ? RocolaOsLetraIa.Algoritmo : "?") + ")", RocolaOsLetraIa.Prepara());
            string m = Copia();
            long t0 = Environment.TickCount64;
            var r = RocolaOsLetraIa.Mide(m, Letra(m), 100, () => true, null);
            Si("mide la cancion y contesta algo que se entiende (" + (Environment.TickCount64 - t0) + " ms): " + (r != null ? (r.Segura ? "segura; " : r.Texto + "; ") + r.Resumen : "nada"), r != null);
            // (la 68) entre canciones el programa no se queda en RUN; sacado otra vez lleva la misma fecha, y lo ya oido sirve
            bool propio = Environment.GetEnvironmentVariable("ROCOLA_LETRA_IA_PROGRAMA") == null;
            if (propio)
            {
                long ocupa = 0; foreach (string q in Directory.GetFiles(d, RocolaOsLetraIa.Recurso + "*")) ocupa += new FileInfo(q).Length;
                Si("despues de medir el programa no queda en RUN; lo que queda de la letra ocupa " + (ocupa / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB",
                    !File.Exists(p) && ocupa < 8 << 20);
                t0 = Environment.TickCount64;
                var r2 = RocolaOsLetraIa.Mide(m, Letra(m), 100, () => true, null);
                Si("la misma otra vez: contesta lo mismo (" + (Environment.TickCount64 - t0) + " ms) " + (r2 != null ? r2.Resumen : "nada"), r != null && r2 != null && r2.Texto == r.Texto && !File.Exists(p));
                Si("la bitacora dice con que cuentas la primera vez y «-» con lo ya oido", r != null && r2 != null
                    && (r.Resumen.Contains("cuentas dos", StringComparison.Ordinal) || r.Resumen.Contains("cuentas xop", StringComparison.Ordinal)) && r2.Resumen.Contains("cuentas -", StringComparison.Ordinal));
                Si("sacado otra vez, la misma fecha", RocolaOsLetraIa.Saca(d) == p && File.GetLastWriteTimeUtc(p) == f);
                // RUN donde no se puede sacar (una carpeta en su sitio hace de RUN llena): sin IA y sin falla
                File.Delete(p); Directory.CreateDirectory(p);
                var r3 = RocolaOsLetraIa.Mide(m, Letra(m), 100, () => true, null);
                Si("si no se puede sacar, esa cancion va sin IA y no cuenta como falla", r3 == null && RocolaOsLetraIa.Fallas == 0 && !File.Exists(p + ".t"));
                Directory.Delete(p);
            }
            // y por el camino de la rocola: suena, primero la de siempre y despues la IA
            string c = Copia(); t0 = Environment.TickCount64; Suena(c);
            bool de = Espera(() => (Actual != null && Actual.DeIa) || Tabla().Contains(c, StringComparison.Ordinal) && Tabla().Contains("\t" + RocolaOsLetraIa.Algoritmo + "\tN|", StringComparison.Ordinal), 120); Quieto();
            RocolaOsLetra x = Actual, o = Letra(c);
            double suma = 0; int n = 0; for (int i = 0; x != null && i < o.Versos.Length; i++) if (o.Versos[i].Length > 0) { suma += x.Tiempos[i] - o.Tiempos[i]; n++; }
            Si("por la rocola: " + (x != null && x.DeIa ? "la letra de la IA a los " + (Environment.TickCount64 - t0) + " ms; los versos se movieron " + (suma / Math.Max(1, n)).ToString("0.00", CultureInfo.InvariantCulture) + " s de media" : "sin IA (no segura)"), de);
            // (la 68) sacado y sin quedar listo, o un error a media IA: tampoco se queda en RUN
            if (propio)
            {
                Limpia(true); RocolaOsLetraIa.PruebaVersion = _ => null;
                bool nada = true; for (int i = 0; i < 3; i++) nada &= !RocolaOsLetraIa.Prepara() && !File.Exists(p);
                Si("--version no contesta 3 veces: la IA se rinde y el programa no se queda en RUN", nada && RocolaOsLetraIa.Rendida && !File.Exists(p));
                Limpia(true); RocolaOsLetraIa.PruebaVersion = _ => throw new IOException("prueba");
                Si("abrirlo lanza un error: tampoco se queda", !RocolaOsLetraIa.Prepara() && RocolaOsLetraIa.Fallas == 1 && !File.Exists(p));
                RocolaOsLetraIa.PruebaVersion = null;
                Limpia(true); bool lanzo = false;
                RocolaOsLetraAlinea.PruebaHaceIa = () => { lanzo = File.Exists(p); throw new InvalidOperationException("prueba"); };
                Suena(Copia());
                Si("un error a media IA (con el programa recien sacado): no se queda", Espera(() => lanzo, 60) && Quieto() && Espera(() => !File.Exists(p), 5));
                RocolaOsLetraAlinea.PruebaHaceIa = null;
            }
            Console.WriteLine(bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
