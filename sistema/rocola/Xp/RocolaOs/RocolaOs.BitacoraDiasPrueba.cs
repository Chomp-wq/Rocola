// `rocola-xp --prueba-bitacora-dias` (la 55, B2, 14-12-2026; RocolaOs.BitacoraDias.cs): que una bitacora llena ya no se borre sino que se guarde
// con su fecha (o como .1, o se borre como en XP cuando toca), que se queden solo los ultimos dias y hasta su tope, y que pase de verdad por
// Bitacora (el gancho g1205). Usa una carpeta temporal propia (no necesita ROCOLA_OS ni datos) y la borra al acabar. Que la memoria USB y el
// telefono saquen las partes lo mira `--prueba-guarda-usb` (RocolaOs.GuardaUsbPrueba.cs).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsBitacoraDiasPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-bitacora-dias", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-bitacora-dias-" + Guid.NewGuid().ToString("N"));
            int dias = RocolaOsBitacoraDias.Dias; long una = RocolaOsBitacoraDias.TopePorBitacora, todas = RocolaOsBitacoraDias.TopeEntreTodas;
            try { Directory.CreateDirectory(dir); Nombres(); Decide(); Guarda(dir); Poda(dir); Reloj(dir); PorBitacora(dir); }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally
            {
                RocolaOsBitacoraDias.Dias = dias; RocolaOsBitacoraDias.TopePorBitacora = una; RocolaOsBitacoraDias.TopeEntreTodas = todas;
                RocolaOsBitacoraDias.CarpetaPrueba = null; RocolaOsBitacoraFirme.Reinicia();
                try { Directory.Delete(dir, true); } catch { }
            }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static readonly DateTime T0 = new DateTime(2026, 12, 14, 22, 15, 3);

        private static void Esc(string ruta, string t) { Directory.CreateDirectory(Path.GetDirectoryName(ruta)); File.WriteAllText(ruta, t); }
        private static string Lee(string ruta) { return File.Exists(ruta) ? File.ReadAllText(ruta) : null; }

        // ---- el nombre de una parte
        private static void Nombres()
        {
            string b; DateTime f;
            Si("«rocola_os_bitacora-2026-12-14-221503.txt» es una parte de rocola_os_bitacora, del 14-12-2026 22:15:03",
                RocolaOsBitacoraDias.Lee("rocola_os_bitacora-2026-12-14-221503.txt", out b, out f) && b == "rocola_os_bitacora" && f == T0);
            Si("con «-2» (dos en el mismo segundo) tambien", RocolaOsBitacoraDias.Lee("/x/rocola_error-2026-12-14-221503-2.txt", out b, out f) && b == "rocola_error" && f == T0);
            Si("una bitacora con guiones en el nombre", RocolaOsBitacoraDias.Lee("mi-bitacora-2026-01-02-030405.txt", out b, out f) && b == "mi-bitacora" && f == new DateTime(2026, 1, 2, 3, 4, 5));
            Si("no son partes: «rocola_error.txt.1», «otra-cosa.txt», una fecha imposible, sin nombre delante",
                !RocolaOsBitacoraDias.Lee("rocola_error.txt.1", out b, out f) && !RocolaOsBitacoraDias.Lee("otra-cosa.txt", out b, out f)
                && !RocolaOsBitacoraDias.Lee("x-2026-13-40-990000.txt", out b, out f) && !RocolaOsBitacoraDias.Lee("-2026-12-14-221503.txt", out b, out f)
                && !RocolaOsBitacoraDias.Lee("2026-12-14-221503.txt", out b, out f));
        }

        // ---- que hacer con la parte llena
        private static void Decide()
        {
            long mucho = DatosGrandes.ReservaBytes, poco = DatosGrandes.ReservaBytes - 1;
            Si("sin Rocola OS: se borra como en XP (aunque haya espacio propio)", RocolaOsBitacoraDias.Decide(false, false, true, mucho) == RocolaOsBitacoraDias.Destino.Borra);
            Si("con el espacio de Rocola OS y 256 MB libres: a las partes con fecha", RocolaOsBitacoraDias.Decide(true, false, true, mucho) == RocolaOsBitacoraDias.Destino.Partes);
            Si("con el espacio de Rocola OS pero sin 256 MB libres: como .1", RocolaOsBitacoraDias.Decide(true, false, true, poco) == RocolaOsBitacoraDias.Destino.Anterior);
            Si("sin espacio propio: como .1", RocolaOsBitacoraDias.Decide(true, false, false, mucho) == RocolaOsBitacoraDias.Destino.Anterior);
            Si("con lo aprendido apretado y sin espacio propio: se borra como en XP", RocolaOsBitacoraDias.Decide(true, true, false, mucho) == RocolaOsBitacoraDias.Destino.Borra);
        }

        // ---- guardar la parte llena
        private static void Guarda(string dir)
        {
            string datos = Path.Combine(dir, "g-datos"), partes = Path.Combine(dir, "g-partes"), ruta = Path.Combine(datos, "rocola_os_bitacora.txt");
            Esc(ruta, "uno\n");
            string r1 = RocolaOsBitacoraDias.Guarda(ruta, T0, RocolaOsBitacoraDias.Destino.Partes, partes);
            Si("a las partes: queda con su fecha, tal cual, y la bitacora ya no esta (empieza de nuevo)",
                r1 == Path.Combine(partes, "rocola_os_bitacora-2026-12-14-221503.txt") && Lee(r1) == "uno\n" && !File.Exists(ruta));
            Esc(ruta, "dos\n");
            string r2 = RocolaOsBitacoraDias.Guarda(ruta, T0, RocolaOsBitacoraDias.Destino.Partes, partes);
            Si("otra en el mismo segundo no pisa a la primera (-2)", r2 == Path.Combine(partes, "rocola_os_bitacora-2026-12-14-221503-2.txt") && Lee(r2) == "dos\n" && Lee(r1) == "uno\n");

            string ruta2 = Path.Combine(datos, "rocola_error.txt");
            Esc(ruta2, "vieja\n");
            string r3 = RocolaOsBitacoraDias.Guarda(ruta2, T0, RocolaOsBitacoraDias.Destino.Anterior, null);
            Esc(ruta2, "nueva\n");
            string r4 = RocolaOsBitacoraDias.Guarda(ruta2, T0, RocolaOsBitacoraDias.Destino.Anterior, null);
            Si("como .1: queda junto a la bitacora y la siguiente pisa a la anterior", r3 == ruta2 + ".1" && r4 == ruta2 + ".1" && Lee(ruta2 + ".1") == "nueva\n" && !File.Exists(ruta2));

            Esc(ruta2, "se va\n");
            Si("borrada como en XP", RocolaOsBitacoraDias.Guarda(ruta2, T0, RocolaOsBitacoraDias.Destino.Borra, null) == null && !File.Exists(ruta2));

            // la carpeta de las partes no se puede crear (en su lugar hay un archivo): se borra como en XP, nunca pasa de su tope
            string estorbo = Path.Combine(dir, "g-estorbo"); Esc(estorbo, "un archivo, no una carpeta\n");
            Esc(ruta2, "no cabe\n");
            Si("si no se puede guardar, se borra como en XP", RocolaOsBitacoraDias.Guarda(ruta2, T0, RocolaOsBitacoraDias.Destino.Partes, Path.Combine(estorbo, "partes")) == null && !File.Exists(ruta2));
        }

        // ---- lo que se queda
        private static void Poda(string dir)
        {
            string c = Path.Combine(dir, "p-partes");
            string cien = new string('x', 99) + "\n";
            Action<string, DateTime> parte = (b, f) => Esc(Path.Combine(c, b + "-" + f.ToString(RocolaOsBitacoraDias.FormatoFecha, System.Globalization.CultureInfo.InvariantCulture) + ".txt"), cien);
            for (int k = 0; k < 4; k++) parte("rocola_os_bitacora", T0.AddHours(-k));    // 4 de 100 bytes, la mas nueva T0
            parte("rocola_error", T0.AddHours(-1)); parte("rocola_error", T0.AddDays(-40));   // una de hace 40 dias
            Esc(Path.Combine(c, "otra-cosa.txt"), new string('y', 5000));                    // no es una parte: no se toca ni cuenta
            RocolaOsBitacoraDias.Dias = 30; RocolaOsBitacoraDias.TopePorBitacora = 250; RocolaOsBitacoraDias.TopeEntreTodas = 100000;
            int q = RocolaOsBitacoraDias.Poda(c, T0);
            List<RocolaOsBitacoraDias.Parte> l = RocolaOsBitacoraDias.PartesDe(c);
            Func<string, int> cuantas = b => l.FindAll(p => p.Bitacora == b).Count;
            Si("se va la de hace 40 dias y las mas viejas que pasan del tope por bitacora (quedan las 2 mas nuevas de 100 bytes con tope de 250)",
                q == 3 && cuantas("rocola_os_bitacora") == 2 && cuantas("rocola_error") == 1 && l[0].Fecha == T0 && File.Exists(Path.Combine(c, "otra-cosa.txt")));
            RocolaOsBitacoraDias.TopeEntreTodas = 250;
            q = RocolaOsBitacoraDias.Poda(c, T0);
            l = RocolaOsBitacoraDias.PartesDe(c);
            Si("con el tope entre todas, se va la mas vieja de todas (quedan las 2 mas nuevas)", q == 1 && l.Count == 2 && l[0].Fecha == T0 && l[1].Fecha == T0.AddHours(-1));
            Si("lo que dice la memoria USB de una parte", l[0].Que == "la bitacora de Rocola OS, una parte anterior (se lleno el 14-12-2026 a las 22:15)" && l[0].Nombre == "rocola_os_bitacora-2026-12-14-221503.txt");
        }

        // ---- (la 65) con la hora mal
        private static void Reloj(string dir)
        {
            string c = Path.Combine(dir, "r-partes"), cien = new string('x', 99) + "\n"; DateTime hoy = DateTime.Now;
            Action<DateTime> parte = f => Esc(Path.Combine(c, "rocola_os_bitacora-" + f.ToString(RocolaOsBitacoraDias.FormatoFecha, System.Globalization.CultureInfo.InvariantCulture) + ".txt"), cien);
            for (int k = 0; k < 20; k++) parte(hoy.AddDays(-k));   // 20 partes de los ultimos 20 dias
            RocolaOsBitacoraDias.Dias = 30; RocolaOsBitacoraDias.TopePorBitacora = 1 << 20; RocolaOsBitacoraDias.TopeEntreTodas = 1 << 20;
            foreach (int anos in new[] { 1, 12 })   // (2027: una fecha que el programa da por buena; y 2038, que no)
            {
                DateTime mal = hoy.AddYears(anos); parte(mal);
                RocolaOsBitacoraDias.Poda(c, mal);
                int quedan = RocolaOsBitacoraDias.PartesDe(c).FindAll(p => p.Fecha < hoy.AddDays(2)).Count;
                Si("una parte llena con la hora " + anos + " ano(s) adelantada no borra las 20 de verdad (quedan " + quedan + ")", quedan == 20);
            }
            // con la hora ya buena: una de hace 40 dias se va como siempre, y si no caben todas las primeras en irse son las del futuro
            parte(hoy.AddDays(-40)); parte(hoy.AddMinutes(1));
            RocolaOsBitacoraDias.TopePorBitacora = 2100;
            int q = RocolaOsBitacoraDias.Poda(c, hoy.AddMinutes(1));
            List<RocolaOsBitacoraDias.Parte> l = RocolaOsBitacoraDias.PartesDe(c);
            Si("con la hora buena y sitio para 21, se quedan las 21 de verdad y se van la de hace 40 dias y las dos del futuro (se fueron " + q + ", quedan " + l.Count + ")", q == 3 && l.Count == 21 && l[0].Fecha < hoy.AddDays(2));
        }

        // ---- de verdad, por Bitacora (el gancho g1205 en Bitacora.Pega)
        private static void PorBitacora(string dir)
        {
            string partes = Path.Combine(dir, "b-partes"), ruta = Path.Combine(dir, "b-datos", "prueba_bitacora.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(ruta));
            RocolaOsBitacoraDias.CarpetaPrueba = partes; RocolaOsBitacoraDias.Dias = 30; RocolaOsBitacoraDias.TopePorBitacora = 1 << 20; RocolaOsBitacoraDias.TopeEntreTodas = 1 << 20;
            StringBuilder todo = new StringBuilder();
            for (int k = 0; k < 10; k++)
            {
                string renglon = "renglon " + k.ToString("00", System.Globalization.CultureInfo.InvariantCulture) + " " + new string('z', 49) + "\n";   // 60 bytes
                todo.Append(renglon);
                Bitacora.Apunta(ruta, 200, renglon);
                Bitacora.Vacia(5000);
            }
            RocolaOsBitacoraDias.CarpetaPrueba = null;
            List<RocolaOsBitacoraDias.Parte> l = RocolaOsBitacoraDias.PartesDe(partes);
            StringBuilder junto = new StringBuilder();
            for (int i = l.Count - 1; i >= 0; i--) junto.Append(File.ReadAllText(l[i].Ruta));   // de la mas vieja a la mas nueva
            junto.Append(Lee(ruta) ?? "");
            Si("al pasar de su tope (200 bytes) la bitacora se guarda en partes y no se pierde ni un renglon (" + l.Count + " partes)", l.Count >= 2 && junto.ToString() == todo.ToString());
            Si("ninguna parte pasa mucho de su tope (lo que traia antes de pasarse)", l.TrueForAll(p => p.Bytes <= 200 + 60));
        }
    }
}
