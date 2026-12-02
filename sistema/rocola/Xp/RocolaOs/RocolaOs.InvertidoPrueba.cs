// LA PRUEBA DEL CANAL INVERTIDO (1-12-2026, M1 del paquete de la medida y el billar; CADENA_NUEVA_A.md, «Retoques del 1-12-2026»):
// `rocola-xp --prueba-cadena-nueva invertido` corre aqui. Cada comprobacion es una linea «BIEN ...» o «MAL ...»; sale con 0 solo si todo es BIEN.
// Senales INVENTADAS (senos y ruido con semilla fija): 1) una mezcla normal no se voltea; 2) la misma con el derecho volteado, si; 3) el grave en
// contrafase con la voz en fase (mas fuerte) NO se voltea (con el criterio de antes, solo la correlacion del grave, daba que si); 4) una mezcla muy
// abierta (correlacion de banda ancha +0,15) con el derecho volteado, si; 5) lo ya medido con el criterio viejo: una ficha con «invertido» y
// LadoDb = -6 deja de voltear y su medida se vuelve a pedir; con +8 sigue; sin analisis o sin ser MP3 se deja como esta.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        private static class RocolaOsInvertidoPrueba
        {
            private static int bien, mal;
            private static void Si(string que, bool ok) { if (ok) { bien++; Console.WriteLine("BIEN  " + que); } else { mal++; Console.WriteLine("MAL   " + que); } }
            private static string N(double v, string f = "0.00") { return v.ToString(f, CultureInfo.InvariantCulture); }
            private const int Tasa = 44100;

            // 8 s estereo: grave de 60 Hz con su signo en el derecho, la «voz» (400 Hz a 3 kHz, en fase en los dos) y ruido propio de cada canal
            private static float[] Mezcla(double graveAmp, double graveSignoR, double vozAmp, double ruidoAmp, int semilla)
            {
                int n = Tasa * 8; float[] x = new float[2 * n];
                Random rnd = new Random(semilla);
                double[] fv = { 400, 700, 1100, 1700, 2300, 3000 };
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)Tasa;
                    double g = graveAmp * Math.Sin(2 * Math.PI * 60 * t);
                    double v = 0; for (int k = 0; k < fv.Length; k++) v += Math.Sin(2 * Math.PI * fv[k] * t + k);
                    v *= vozAmp / fv.Length * 2;
                    x[2 * i] = (float)(g + v + ruidoAmp * Gauss(rnd));
                    x[2 * i + 1] = (float)(graveSignoR * g + v + ruidoAmp * Gauss(rnd));
                }
                return x;
            }
            private static float[] VoltealoDerecho(float[] x) { float[] y = (float[])x.Clone(); for (int i = 1; i < y.Length; i += 2) y[i] = -y[i]; return y; }
            private static RocolaOsMedidaNueva Crudo(float[] x, out double correl)
            {
                RocolaOsCrudo c = new RocolaOsCrudo(Tasa); c.Procesa(x, 0, x.Length);
                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva(); c.Arreglos(m); correl = c.Correlacion; return m;
            }
            private static double CorrelacionAncha(float[] x)
            {
                double lr = 0, ll = 0, rr = 0;
                for (int i = 0; i + 1 < x.Length; i += 2) { lr += x[i] * (double)x[i + 1]; ll += x[i] * (double)x[i]; rr += x[i + 1] * (double)x[i + 1]; }
                return lr / Math.Sqrt(ll * rr);
            }
            private static void EscribeWav(string ruta, float[] x)
            {
                using (WaveFileWriter w = new WaveFileWriter(ruta, WaveFormat.CreateIeeeFloatWaveFormat(Tasa, 2))) w.WriteSamples(x, 0, x.Length);
            }
            private static double Gauss(Random r) { double u = 1.0 - r.NextDouble(), v = r.NextDouble(); return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2 * Math.PI * v); }

            internal static int Corre()
            {
                string dir = Path.Combine(Path.GetTempPath(), "rocola-invertido-" + Environment.ProcessId); Directory.CreateDirectory(dir);
                double r;
                // 1) normal: bajo y voz al centro, algo a los lados
                float[] normal = Mezcla(0.2, 1.0, 0.15, 0.04, 1);
                RocolaOsMedidaNueva m = Crudo(normal, out r);
                Si("normal (bajo y voz al centro): no se voltea (correlacion del grave " + N(r) + ")", !m.Invertido && r > 0.6);
                // 2) la misma con el derecho volteado
                float[] volt = VoltealoDerecho(normal);
                m = Crudo(volt, out r);
                Si("la misma con el derecho volteado: SI se voltea (correlacion del grave " + N(r) + ")", m.Invertido && r <= RocolaOsCrudo.InvertidoR);
                // 3) grave en contrafase, voz en fase y mas fuerte
                float[] raro = Mezcla(0.2, -1.0, 0.45, 0.04, 2);
                m = Crudo(raro, out r);
                bool viejo = r <= RocolaOsCrudo.InvertidoR;   // (el criterio de antes: solo la correlacion del grave)
                Si("grave en contrafase y voz en fase mas fuerte: NO se voltea (correlacion del grave " + N(r) + "; el criterio de antes lo daba " + (viejo ? "SI" : "no") + ")", !m.Invertido && viejo);
                // 4) mezcla muy abierta (banda ancha +0,15): bajo comun (potencia 0,045) y ruido propio de cada canal (0,255 cada uno)
                float[] abierta = Mezcla(0.3, 1.0, 0.0, 0.505, 3);
                double corAncha = CorrelacionAncha(abierta);
                m = Crudo(VoltealoDerecho(abierta), out r);
                Si("mezcla muy abierta (banda ancha " + N(corAncha) + ") con el derecho volteado: SI se voltea (grave " + N(r) + ")", Math.Abs(corAncha - 0.15) < 0.04 && m.Invertido);
                m = Crudo(abierta, out r);
                Si("la misma mezcla abierta sin voltear: no se voltea", !m.Invertido);

                // por la medida entera (un WAV por la cadena A, como en la rocola): lo mismo en los casos 2 y 3
                string w2 = Path.Combine(dir, "volteada.wav"), w3 = Path.Combine(dir, "contrafase.wav");
                EscribeWav(w2, volt); EscribeWav(w3, raro);
                RocolaOsMedidaNueva m2 = RocolaOsMideCancion(w2, 'A', 0, null, null), m3 = RocolaOsMideCancion(w3, 'A', 0, null, null);
                Si("medida entera de la volteada: invertido", m2 != null && m2.Invertido);
                Si("medida entera de la de grave en contrafase: NO invertido (y al volver a medir una dudosa sale asi, sin marcarse otra vez)", m3 != null && !m3.Invertido);

                // 5) lo ya medido con el criterio viejo
                string rutaDudosa = Path.Combine(dir, "dudosa.mp3"), rutaBuena = Path.Combine(dir, "buena.mp3"), rutaSinAna = Path.Combine(dir, "sinana.mp3"), rutaWav = Path.Combine(dir, "otro.wav");
                PonFicha(rutaDudosa, true, true, -6f); PonFicha(rutaBuena, true, true, 8f); PonFicha(rutaSinAna, true, false, 0f); PonFicha(rutaWav, false, true, -6f);
                foreach (string ru in new[] { rutaDudosa, rutaBuena, rutaSinAna, rutaWav }) { PonMedida(ru, 'A'); PonMedida(ru, 'B'); }
                RocolaOsInvertidoRevisa.Hace();
                Si("ficha vieja con invertido y LadoDb -6: se trata como no invertida", !RocolaOsFichas.Busca(rutaDudosa).Invertido);
                Si("su medida de la A y la de la B se dan por no validas (se vuelven a pedir): " + RocolaOsInvertidoRevisa.MedidasQuitadas + " quitadas", RocolaOsMedidaTabla.Busca(rutaDudosa, 'A') == null && RocolaOsMedidaTabla.Busca(rutaDudosa, 'B') == null && RocolaOsInvertidoRevisa.MedidasQuitadas == 2);
                Si("con LadoDb +8 sigue invertida, con sus dos medidas", RocolaOsFichas.Busca(rutaBuena).Invertido && RocolaOsMedidaTabla.Busca(rutaBuena, 'A') != null && RocolaOsMedidaTabla.Busca(rutaBuena, 'B') != null);
                Si("sin analisis (LadoDb 0 de fabrica, que no es «LadoDb <= 0»): se deja como esta", RocolaOsFichas.Busca(rutaSinAna).Invertido && RocolaOsMedidaTabla.Busca(rutaSinAna, 'A') != null);
                Si("sin ser MP3: se deja como esta", RocolaOsFichas.Busca(rutaWav).Invertido && RocolaOsMedidaTabla.Busca(rutaWav, 'A') != null);
                RocolaOsInvertidoRevisa.Hace();
                Si("una segunda pasada no vuelve a quitar nada (sin bucle): fichas " + RocolaOsInvertidoRevisa.FichasCorregidas + ", medidas " + RocolaOsInvertidoRevisa.MedidasQuitadas, RocolaOsInvertidoRevisa.FichasCorregidas == 0 && RocolaOsInvertidoRevisa.MedidasQuitadas == 0);
                // la ficha corregida se lee igual de su renglon (con el bit del analisis) y una de antes del bit lo deduce de lo que dejo su analisis
                RocolaOsFicha leida, vieja;
                Renglon(RocolaOsFichas.Busca(rutaDudosa), out leida, out vieja);
                Si("el renglon de la ficha lleva el bit del analisis; sin el bit se deduce del corte medido", leida != null && vieja != null && leida.ConAna && !leida.Invertido && vieja.ConAna && !vieja.Invertido);

                try { Directory.Delete(dir, true); } catch { }
                Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
                return mal == 0 ? 0 : 1;
            }
            private static void PonFicha(string ruta, bool mp3, bool conAna, float lado)
            {
                RocolaOsFichas.PonEnMemoria(new RocolaOsFicha { Ruta = ruta, Mp3 = mp3, ConAna = conAna, Invertido = true, LadoDb = lado, CorteHz = conAna ? 16000f : 0f });
            }
            private static void PonMedida(string ruta, char cadena)
            {
                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva { Cadena = cadena, Ruta = ruta, Invertido = true, Alg = RocolaOsMedidaNueva.Algoritmo, Lufs = -20, TpDb = -3, Segundos = 200, HuellaB = cadena == 'B' ? RocolaOsCadenaB.HuellaAhora : "-" };
                RocolaOsMedidaTabla.Pon(m);
            }
            private static void Renglon(RocolaOsFicha f, out RocolaOsFicha leida, out RocolaOsFicha vieja)
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder(); f.Renglon(sb);
                string linea = sb.ToString().TrimEnd('\n');
                leida = RocolaOsFicha.DeRenglon(linea);
                string[] c = linea.Split('\t');
                long b = long.Parse(c[12], CultureInfo.InvariantCulture); c[12] = (b & ~1024L).ToString(CultureInfo.InvariantCulture);
                vieja = RocolaOsFicha.DeRenglon(string.Join("\t", c));
            }
        }
    }
}
