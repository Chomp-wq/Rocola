// LA SALIDA NUEVA: UN DOBLE PARA LAS PRUEBAS (Pruebas/RocolaOs/salida-nueva/prueba.sh), como «calidad-prueba». No hace nada en la rocola: la
// funcion «salida_nueva-prueba» solo va con ROCOLA_OS=lista que la nombre (SoloEnLaLista). En su latido (hilo de la pantalla) lee
// $ROCOLA_RUN/rocola-xp-salida-nueva-prueba, un renglon por orden, y apunta lo que paso en el mismo archivo con «.log» detras:
//   pon FINAL     pide la cancion (AddSong) o el video (AddVideoToQueue) cuya ruta acaba en FINAL, como PONER (cobro y turno)
//   salta         lo que suena, como SALTAR (SkipSong)
//   vol N / mudo  N dB al volumen del dueno / el silencio (como los botones de atras)
//   mide          la medida del convertidor (la de la hoja); «medida» apunta lo que dio
//   mide-verde    la de la salida verde de la placa (abierta aparte; ROCOLA_SALIDA_NUEVA_VERDE la nombra); «medida-verde» lo que dio
//   ajuste / ajuste-mira / ajuste-para   la senal para ajustar el amplificador (la de su hoja)
//   salud         lo que dice la hoja de la salud; «constante» empieza la prueba de ganancia constante y «constante-mira» dice su resultado
//   techo N       poner el techo N (y el nivel con el, como la hoja Cadena); «techo-texto» lo que dice la hoja de cuantas caben
//   hambre MS     (solo pruebas) la cancion «no llega a tiempo» esos ms: un corte de la fuente
//   retraso-video el audio-delay que se le pone a mpv (calculado o medido)
//   mira          el resumen de la salida nueva y sus fuentes
// Y la orden «rocola-xp --prueba-salida-nueva elige» (sin la rocola): que tarjeta toca con ROCOLA_ASOUND y ROCOLA_TARJETA_TXT.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraSalidaNuevaPrueba()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "salida_nueva-prueba",
                Que = "el doble de la salida nueva, solo para las pruebas (ROCOLA_OS=...,salida_nueva-prueba)",
                DeFabrica = false,
                SoloEnLaLista = true,
                Latido = f => f.RocolaOsLatidoSalidaNuevaPrueba(),
            });
            RocolaOsOrdenes.Si("--prueba-salida-nueva", RocolaOsPruebaSalidaNuevaOrden);
        }
        private static int RocolaOsPruebaSalidaNuevaOrden(string[] a)
        {
            if (a.Length > 0 && a[0] == "elige")
            {
                SalidaNueva.Eleccion e = SalidaNueva.Elige();
                if (e == null) { Console.WriteLine("ELIGE ninguna"); return 0; }
                Console.WriteLine("ELIGE pcm=" + e.Pcm + " tarjeta=" + e.Tarjeta + " usb=" + (e.Usb ? 1 : 0) + " | " + e.Porque + " | aviso=" + e.Aviso);
                return 0;
            }
            if (a.Length > 0 && a[0] == "verde") { int t; Console.WriteLine("VERDE salida=" + (SalidaNuevaMide.SalidaVerde() ?? "ninguna") + " entrada=" + (SalidaNuevaMide.EntradaAutomatica(out t) ?? "ninguna")); return 0; }
            if (a.Length > 0 && a[0] == "techo") return RocolaOsPruebaTechoTextos();
            if (a.Length > 0 && a[0] == "xrun") return RocolaOsPruebaRampaCorte();
            if (a.Length > 0 && a[0] == "control") return RocolaOsPruebaControlTarjeta();
            Console.Error.WriteLine("uso: rocola-xp --prueba-salida-nueva elige|verde|techo|xrun|control");
            return 2;
        }
        // ---------- (1-12-2026, paquete S) lo que dicen la hoja «La biblioteca» (S2) y la rampa tras un corte de la tarjeta (S1), con cuentas inventadas
        private static int pruebaBien, pruebaMal;
        private static void PruebaSi(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) pruebaBien++; else pruebaMal++; }
        private static RocolaOsTechoNivel.Cuenta CuentaInventada(int n, int noCaben, double hasta, double mediana, double plr95, double t, double c, bool tipico)
        {
            return new RocolaOsTechoNivel.Cuenta { N = n, NoCaben = noCaben, HastaDb = hasta, MedianaDb = mediana, Plr95 = plr95, Tipico = tipico, T = t, C = c, Cadena = 'A',
                CabePct = n == 0 ? double.NaN : 100.0 * (n - noCaben) / n };
        }
        private static int RocolaOsPruebaTechoTextos()
        {
            pruebaBien = pruebaMal = 0;
            RocolaOsTechoNivel.Cuenta k;
            PruebaSi("sin cuenta todavia: «Contando…»", RocolaOsTechoNivel.TextoCuantasCaben(null) == "Contando…");
            k = CuentaInventada(10, 0, 0, 0, 17, -18, -1, true);
            PruebaSi("con menos de 20 medidas: «Aún no hay bastantes canciones medidas para saberlo.»", RocolaOsTechoNivel.TextoCuantasCaben(k) == "Aún no hay bastantes canciones medidas para saberlo.");
            int n0;
            PruebaSi("con menos de 20 medidas no propone otro nivel", !RocolaOsTechoNivel.OtroNivel(k, -18, out n0));
            k = CuentaInventada(20010, 0, 0, 0, 16.5, -18, -1, false);
            string t = RocolaOsTechoNivel.TextoCuantasCaben(k);
            PruebaSi("todas caben: «Todas suenan a su volumen.» (" + t + ")", t == "Todas suenan a su volumen.");
            PruebaSi("todas caben y el nivel de ahora (-18) ya es el que cabe (-17,5 redondea a -18): no propone otro", !RocolaOsTechoNivel.OtroNivel(k, -18, out n0));
            k = CuentaInventada(20010, 737, 3.14, 1.15, 16.5, -18, -1, false);
            t = RocolaOsTechoNivel.TextoCuantasCaben(k).Replace("\n", " | ");
            PruebaSi("4 % no caben: «El 96 % suena a su volumen.» y «Las otras 737 quedan hasta 3,1 dB más bajas (la mitad, menos de 1,2).» (" + t + ")",
                t == "El 96 % suena a su volumen. | Las otras 737 quedan hasta 3,1 dB más bajas (la mitad, menos de 1,2).");
            k = CuentaInventada(20010, 1578, 4.0, 1.0, 19.2, -18, -1, false);
            t = RocolaOsTechoNivel.TextoCuantasCaben(k).Replace("\n", " | ");
            PruebaSi("las que no caben con miles se escriben con espacio («1 578»): " + t, t.Contains("Las otras 1 578 quedan hasta 4,0 dB"));
            k = CuentaInventada(20010, 20009, 4.0, 1.0, 19.2, -18, -1, false);
            t = RocolaOsTechoNivel.TextoCuantasCaben(k);
            PruebaSi("casi ninguna cabe: nunca dice «100 %» ni «0 %» de mas (" + t.Replace("\n", " | ") + ")", t.StartsWith("El 0 % suena", StringComparison.Ordinal));
            k = CuentaInventada(20010, 1, 0.8, 0.8, 17.0, -18, -1, false);
            t = RocolaOsTechoNivel.TextoCuantasCaben(k).Replace("\n", " | ");
            PruebaSi("una sola que no cabe: «La otra queda 0,8 dB más baja.» y el porcentaje no llega a 100 (" + t + ")", t == "El 99 % suena a su volumen. | La otra queda 0,8 dB más baja.");
            // el nivel que empareja (Propone: el nivel con el que cabe el 95 %, nunca mas alto que -18)
            k = CuentaInventada(20010, 737, 3.14, 1.15, 19.2, -18, -1, false);
            int nivel;
            PruebaSi("con el 95 % entre pico y sonoridad a 19,2 dB y techo -1: el nivel propuesto es -21 y es mas bajo que -18, asi que SALE el boton", RocolaOsTechoNivel.OtroNivel(k, -18, out nivel) && nivel == -21);
            PruebaSi("el renglon dice «el nivel tendría que ser −21 (ahora −18).»", RocolaOsTechoNivel.TextoOtroNivel(nivel, -18) == "Para que casi todas suenen igual de fuerte, el nivel tendría que ser −21 (ahora −18).");
            PruebaSi("si el dueno ya lo puso en -21, igual: ya no sale (nada de renglon ni boton)", !RocolaOsTechoNivel.OtroNivel(k, -21, out nivel));
            PruebaSi("si el dueno lo puso mas bajo (-24), tampoco sale (nunca propone subirlo)", !RocolaOsTechoNivel.OtroNivel(k, -24, out nivel));
            k = CuentaInventada(20010, 737, 3.14, 1.15, 14.0, -18, -1, false);
            PruebaSi("con un convertidor limpio (el 95 % a 14 dB): el nivel que cabe saldria -15 pero Propone nunca pasa de -18: no es mas bajo que el de ahora, no sale", !RocolaOsTechoNivel.OtroNivel(k, -18, out nivel));
            k = CuentaInventada(20010, 737, 3.14, 1.15, 19.2, -18, -1, true);
            PruebaSi("con la cuenta de lo tipico (Tipico, aunque haya N de sobra): no sale", !RocolaOsTechoNivel.OtroNivel(k, -18, out nivel));
            PruebaSi("los textos nuevos no pasan de 2 renglones razonables (cada frase menos de 100 letras)", RocolaOsTechoNivel.TextoOtroNivel(-30, -6).Length < 100);
            Console.WriteLine();
            Console.WriteLine((pruebaMal == 0 ? "TODO BIEN: " : "FALLAN: ") + pruebaBien + " bien, " + pruebaMal + " mal");
            return pruebaMal == 0 ? 0 : 1;
        }
        // ---------- (la 59, ERRORES-59 punto 20) LO QUE DICE DEL CONTROL DE VOLUMEN DE LA TARJETA, con un amixer de mentira delante en el PATH: la tarjeta 7
        // tiene «PCM», la 8 ninguno (amixer sale bien sin nada: el SMSL del bar) y la 9 no existe (amixer sale con error)
        private static int RocolaOsPruebaControlTarjeta()
        {
            pruebaBien = pruebaMal = 0;
            string dir = Path.Combine(Path.GetTempPath(), "rocola-amixer-" + Guid.NewGuid().ToString("N"));
            string antes = Environment.GetEnvironmentVariable("PATH") ?? "";
            try
            {
                Directory.CreateDirectory(dir);
                string am = Path.Combine(dir, "amixer");
                File.WriteAllText(am, "#!/bin/sh\ncase \"$2\" in\n 7) [ \"$3\" = scontents ] && printf \"Simple mixer control 'PCM',0\\n  Capabilities: pvolume pswitch\\n\"; exit 0 ;;\n"
                    + " 8) exit 0 ;;\n 9) echo \"amixer: Mixer attach hw:9 error: No such file or directory\" >&2; exit 1 ;;\nesac\nexit 1\n");
                File.SetUnixFileMode(am, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                Environment.SetEnvironmentVariable("PATH", dir + ":" + antes);
                string t7 = SalidaNueva.PonMezcladorTexto(7, false), t8 = SalidaNueva.PonMezcladorTexto(8, true), t9 = SalidaNueva.PonMezcladorTexto(9, true);
                PruebaSi("una tarjeta con «PCM»: lo pone al 100 % (" + t7 + ")", t7 == "PCM (al 100 %, una vez)");
                PruebaSi("una tarjeta sin controles (amixer sale bien sin nada, como el SMSL del bar): «ninguno», no «no se pudo preguntar» (" + t8 + ")", t8 == "ninguno (la tarjeta no tiene control de volumen)");
                PruebaSi("amixer con error de verdad (la tarjeta no esta): «no se pudo preguntar» (" + t9 + ")", t9 == "no se pudo preguntar (amixer)");
                int c;
                PruebaSi("AmixerConCodigo da lo que escribio y su codigo", SalidaNueva.AmixerConCodigo("-c 9 scontents", out c) == "" && c == 1 && SalidaNueva.AmixerConCodigo("-c 8 scontents", out c) == "" && c == 0);
            }
            finally { Environment.SetEnvironmentVariable("PATH", antes); try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine();
            Console.WriteLine((pruebaMal == 0 ? "TODO BIEN: " : "FALLAN: ") + pruebaBien + " bien, " + pruebaMal + " mal");
            return pruebaMal == 0 ? 0 : 1;
        }
        private static int RocolaOsPruebaRampaCorte()
        {
            pruebaBien = pruebaMal = 0;
            const int R = SalidaNueva.RampaCorteCuadros;
            PruebaSi("la rampa dura 441 cuadros (10 ms a 44 100 Hz)", R == 441 && R * 1000 / SalidaNueva.Tasa == 10);
            // una senal constante de 1: tras la rampa sale la media curva de coseno exacta; en dos periodos de 300 cuadros seguidos (la rampa cruza el limite)
            float[] a = new float[600], b = new float[600];
            for (int i = 0; i < a.Length; i++) { a[i] = 1f; b[i] = 1f; }
            int pos = 0;
            SalidaNueva.RampaDeEntrada(a, 300, ref pos);
            PruebaSi("tras el primer periodo de 300 cuadros la rampa va por 300", pos == 300);
            SalidaNueva.RampaDeEntrada(b, 300, ref pos);
            PruebaSi("tras el segundo periodo, por 441 (no pasa de ahi)", pos == R);
            bool exacta = true; double peor = 0;
            for (int i = 0; i < 600; i++)
            {
                float v = i < 300 ? a[2 * i] : b[2 * (i - 300)];
                double esperado = i >= R ? 1.0 : 0.5 * (1.0 - Math.Cos(Math.PI * i / R));
                double e = Math.Abs(v - esperado); if (e > peor) peor = e;
                if (e > 1e-6) exacta = false;
            }
            PruebaSi("cuadro a cuadro es 0,5·(1−cos(π·i/441)): el primero es 0, el 441 es 1 y despues no cambia nada (error mayor " + peor.ToString("0.0e+0", System.Globalization.CultureInfo.InvariantCulture) + ")", exacta && a[0] == 0f);
            PruebaSi("los dos canales llevan lo mismo", a[0] == a[1] && a[100] == a[101] && b[250] == b[251]);
            float[] c = new float[200];
            for (int i = 0; i < c.Length; i++) c[i] = 0.25f;
            int p2 = R;
            SalidaNueva.RampaDeEntrada(c, 100, ref p2);
            bool intacto = true; for (int i = 0; i < c.Length; i++) if (c[i] != 0.25f) intacto = false;
            PruebaSi("con la rampa ya cumplida no toca ni una muestra", intacto && p2 == R);
            float sube = a[2 * 100], mitad = a[2 * 220];
            PruebaSi("sube sin escalones: en el cuadro 220 (mitad de la rampa) vale 0,5 (" + a[2 * 220].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + ")", Math.Abs(mitad - 0.5f) < 0.01f && sube < mitad);
            Console.WriteLine();
            Console.WriteLine((pruebaMal == 0 ? "TODO BIEN: " : "FALLAN: ") + pruebaBien + " bien, " + pruebaMal + " mal");
            return pruebaMal == 0 ? 0 : 1;
        }
        private SalidaNuevaPruebaSonido rocolaOsPruebaSonido;
        private void RocolaOsLatidoSalidaNuevaPrueba()
        {
            string ruta = RocolaOs.Run("rocola-xp-salida-nueva-prueba");
            if (!File.Exists(ruta)) return;
            string[] ls;
            try { ls = File.ReadAllLines(ruta); File.Delete(ruta); } catch { return; }
            StringBuilder log = new StringBuilder();
            foreach (string l0 in ls)
            {
                string l = l0.Trim();
                if (l.Length == 0) continue;
                log.Append(DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)).Append(' ');
                if (l == "mira")
                {
                    log.Append("mira ").Append(SalidaNueva.Resumen()).Append(" | pcm=").Append(SalidaNueva.PcmNombre).Append(" formato=").Append(SalidaNueva.FormatoAbierto)
                       .Append(" hz=").Append(SalidaNueva.TasaAbierta).Append(" control=").Append(SalidaNueva.ControlHw).Append(" videos=").Append(SalidaNueva.VideosPorLaRocola ? 1 : 0)
                       .Append(" ganancia_video=").Append(SalidaNueva.GananciaVideo.ToString("0.0000", CultureInfo.InvariantCulture)).Append(" aviso=").Append(SalidaNueva.Aviso);
                    foreach (SalidaNuevaCliente c in SalidaNueva.Fuentes)
                        log.Append(" | fuente ").Append(c.Nombre).Append(' ').Append(c.TasaIn).Append(" Hz tramos=").Append(c.Tramos).Append(c.Cerrada ? " cerrada" : "");
                    log.Append('\n');
                    continue;
                }
                if (l == "salta") { SkipSong(); log.Append("salta\n"); continue; }
                if (l == "mudo") { SalidaNueva.CambiaVolumen(0, true); log.Append("mudo ").Append(SalidaNueva.Mudo ? 1 : 0).Append('\n'); continue; }
                if (l.StartsWith("vol ", StringComparison.Ordinal))
                {
                    int n; int.TryParse(l.Substring(4), NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
                    SalidaNueva.CambiaVolumen(n, false); log.Append("vol ").Append(SalidaNueva.VolumenDb).Append('\n'); continue;
                }
                if (l == "prueba" || l == "prueba-larga")
                {
                    // una prueba de sonido sola por el mismo flujo: 500 Hz a 48 kHz, un canal, 3 s (la larga, 20 s), a la mitad (-6 dB), con el volumen
                    // del dueno
                    SalidaNuevaPruebaSonido p = SalidaNueva.EmpiezaPrueba(new RocolaOsSenoDePrueba(48000, 500, l == "prueba" ? 3.0 : 20.0), "prueba del doble", 0.5f, true);
                    log.Append("prueba ").Append(p != null ? "empieza" : "no se pudo").Append('\n'); rocolaOsPruebaSonido = p; continue;
                }
                if (l == "prueba-oida")
                {
                    SalidaNuevaPruebaSonido p = rocolaOsPruebaSonido;
                    log.Append("prueba-oida ").Append(p == null ? "-" : p.SegundosOidos.ToString("0.00", CultureInfo.InvariantCulture) + " s" + (p.Sonando ? " sonando" : " acabo")).Append('\n'); continue;
                }
                if (l == "mide") { log.Append("mide ").Append(SalidaNuevaMide.EmpiezaEnLaRocola() ? "empieza" : "no se pudo").Append('\n'); continue; }
                if (l == "mide-verde") { log.Append("mide-verde ").Append(SalidaNuevaMide.EmpiezaEnLaRocola("verde") ? "empieza" : "no se pudo (" + SalidaNuevaMide.Estado + ")").Append('\n'); continue; }
                if (l == "medida-verde")
                {
                    SalidaNuevaMide.Informe inf = SalidaNuevaMide.UltimoVerde;
                    log.Append("medida-verde ").Append(SalidaNuevaMide.Midiendo ? "midiendo " : "").Append(inf == null ? "ninguna (" + SalidaNuevaMide.Estado + ")" : inf.Texto().Replace("\n", " || ")).Append('\n');
                    continue;
                }
                if (l == "ajuste") { string r0 = RocolaOsAjusteEmpieza(); log.Append("ajuste ").Append(r0.Length == 0 ? "empieza" : r0).Append('\n'); continue; }
                if (l == "ajuste-mira") { log.Append("ajuste-mira ").Append(RocolaOsAjusteEstado()).Append(RocolaOsAjusteSonando ? " [sonando]" : "").Append('\n'); continue; }
                if (l == "ajuste-para") { RocolaOsAjustePara(); log.Append("ajuste-para\n"); continue; }
                if (l == "salud") { log.Append("salud ").Append(RocolaOsSalidaNuevaSaludTexto().Replace("\n", " || ")).Append('\n'); continue; }
                if (l == "constante") { RocolaOsSaludPruebaConstante(); log.Append("constante empieza\n"); continue; }
                if (l == "constante-mira") { log.Append("constante-mira ").Append(SalidaNueva.ConstanteTexto).Append('\n'); continue; }
                if (l == "techo-texto") { log.Append("techo-texto ").Append(RocolaOsTechoTexto()).Append('\n'); continue; }
                if (l.StartsWith("techo ", StringComparison.Ordinal))
                {
                    int c; int.TryParse(l.Substring(6), NumberStyles.Integer, CultureInfo.InvariantCulture, out c);
                    log.Append("techo ").Append(RocolaOsPonTecho(c)).Append(" | nivel_lufs=").Append(RocolaOsCadenasNuevas.T).Append(" techo_dbtp=").Append(RocolaOsCadenasNuevas.C).Append('\n');
                    continue;
                }
                if (l.StartsWith("hambre ", StringComparison.Ordinal))
                {
                    int ms; int.TryParse(l.Substring(7), NumberStyles.Integer, CultureInfo.InvariantCulture, out ms);
                    SalidaNueva.HambreHasta = Environment.TickCount64 + ms; log.Append("hambre ").Append(ms).Append(" ms\n"); continue;
                }
                if (l == "retraso-video") { string como; double r1 = SalidaNueva.RetrasoVideoAhora(out como); log.Append("retraso-video ").Append(r1.ToString("0.000", CultureInfo.InvariantCulture)).Append(" s ").Append(como).Append('\n'); continue; }
                if (l == "medida")
                {
                    SalidaNuevaMide.Informe inf = SalidaNuevaMide.Ultimo;
                    log.Append("medida ").Append(SalidaNuevaMide.Midiendo ? "midiendo " : "").Append(inf == null ? "ninguna (" + SalidaNuevaMide.Estado + ")" : inf.Texto().Replace("\n", " || ")).Append('\n');
                    continue;
                }
                if (!l.StartsWith("pon ", StringComparison.Ordinal)) { log.Append("no entiendo: ").Append(l).Append('\n'); continue; }
                string fin = l.Substring(4);
                Track t = null; Album d = null;
                foreach (Album a in albums)
                {
                    if (a == null || a.Tracks == null) continue;
                    foreach (Track x in a.Tracks) if (x != null && x.Path != null && x.Path.EndsWith(fin, StringComparison.Ordinal)) { t = x; d = a; break; }
                    if (t != null) break;
                }
                int antes = credits;
                if (t != null) AddSong(t, d);
                else
                {
                    string v = null;
                    foreach (string x in RocolaOsTodosLosVideos()) if (x.EndsWith(fin, StringComparison.Ordinal)) { v = x; break; }
                    if (v == null) { log.Append("pon ").Append(fin).Append(" no esta en la biblioteca\n"); continue; }
                    AddVideoToQueue(v, null);
                }
                log.Append("pon ").Append(fin).Append(" creditos ").Append(antes).Append("->").Append(credits).Append(" cola=").Append(queue.Count).Append('\n');
            }
            try { File.AppendAllText(ruta + ".log", log.ToString()); } catch { }
        }
    }

    // (el doble) un seno de prueba: frecuencia, duracion y un canal
    internal sealed class RocolaOsSenoDePrueba : NAudio.Wave.ISampleProvider
    {
        private readonly NAudio.Wave.WaveFormat f; private readonly double hz; private readonly long total; private long pos;
        internal RocolaOsSenoDePrueba(int tasa, double hz, double seg) { f = NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(tasa, 1); this.hz = hz; total = (long)(tasa * seg); }
        public NAudio.Wave.WaveFormat WaveFormat { get { return f; } }
        public int Read(Span<float> d)
        {
            int n = (int)Math.Min(d.Length, total - pos);
            for (int i = 0; i < n; i++, pos++) d[i] = (float)Math.Sin(2 * Math.PI * hz * pos / f.SampleRate);
            return Math.Max(0, n);
        }
    }
}
