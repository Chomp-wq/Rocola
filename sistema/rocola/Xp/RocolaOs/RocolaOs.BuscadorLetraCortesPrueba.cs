// LA PRUEBA DE LOS CORTES EN DOS RENGLONES (la 53, B11; RocolaOs.BuscadorLetraGrande.cs): `rocola-xp --prueba-letra-cortes`. Con las letras de verdad de las tarjetas
// (el titulo y el nombre del artista, en negrita, a varias escalas: 1024x768, 1280x1024 y 1920x1080) y el mismo formato con que mide el buscador (tipografico, contando
// los espacios del final, sin partir), corta MILES de titulos (palabras de la biblioteca de prueba, con acentos, dobles espacios, palabras largas, una sola palabra)
// en muchos anchos con la cuenta de la 52 y con la de ahora: los dos renglones tienen que salir IGUALES en todos; cuenta cuanto se mide con la memoria de cortes
// en 30 teclas de 12 tarjetas horneadas 3 veces; y que la memoria solo devuelve lo de la misma letra, modo, ancho y texto.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using Rocola.Nativo;

namespace Rocola
{
    internal static class RocolaOsBuscadorLetraCortesPrueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-letra-cortes", Prueba); }

        private static readonly string[] Palabras = {
            "Los", "Tigres", "del", "Norte", "La", "Sonora", "Santanera", "Amor", "Eterno", "Cancion", "Mixteca", "José", "José", "Ángel", "Ñandú", "corazón",
            "El", "Buki", "Bésame", "Mucho", "Juan", "Gabriel", "Querida", "Hasta", "que", "te", "conocí", "Vicente", "Fernández", "Volver", "volver", "a",
            "Rocío", "Dúrcal", "Me", "Gustas", "Mucho", "Rigo", "Tovar", "Mi", "Matamoros", "Querido", "(En", "Vivo)", "[Remasterizado", "2009]", "-", "Versión",
            "Acústica", "Banda", "El", "Recodo", "de", "Cruz", "Lizárraga", "Chavela", "Vargas", "Macorina", "Supercalifragilisticoespialidoso", "Xochimilco",
            "MTV", "Unplugged", "Pedro", "Infante", "Cien", "Años", "Agustín", "Lara", "Solamente", "Una", "Vez", "Café", "Tacvba", "Eres", "Ojalá", "Que",
            "Llueva", "Café", "en", "el", "Campo", "Juan", "Luis", "Guerra", "4.40", "Bachata", "Rosa", "Soda", "Stereo", "Música", "Ligera", "W", "iiii",
        };

        // la de la 52 (RocolaOsDosRenglones, RocolaOs.BuscadorLetraGrande.cs), tal cual
        private static void CortesAntes(string t, float ancho, Func<string, float> mide, out string l1, out string resto)
        {
            l1 = t; resto = "";
            if (mide(t) <= ancho) return;
            int mejor = -1;
            for (int i = 1; i < t.Length; i++)
            {
                if (t[i] != ' ') continue;
                if (mide(t.Substring(0, i)) <= ancho) mejor = i; else break;
            }
            if (mejor <= 0) return;
            l1 = t.Substring(0, mejor); resto = t.Substring(mejor + 1).TrimStart();
        }
        internal static int Prueba(string[] a)
        {
            Console.WriteLine("--prueba-letra-cortes");
            int bien = 0, mal = 0;
            FormatoTexto sf = new FormatoTexto(FormatoTexto.TipograficoCompartido);
            sf.Banderas |= BanderasTexto.ContarEspacios | BanderasTexto.SinPartir;   // (el sfMide del buscador con portadas, Codigo/BuscadorPortadasGpu.cs)
            Random rnd = new Random(53);
            List<string> titulos = new List<string>();
            for (int i = 0; i < 1500; i++)
            {
                int n = 1 + rnd.Next(11);
                StringBuilder b = new StringBuilder();
                for (int k = 0; k < n; k++)
                {
                    if (k > 0) b.Append(rnd.Next(25) == 0 ? "  " : " ");
                    b.Append(Palabras[rnd.Next(Palabras.Length)]);
                }
                if (rnd.Next(40) == 0) b.Append(' ');
                titulos.Add(b.ToString());
            }
            titulos.Add(""); titulos.Add("Supercalifragilisticoespialidoso"); titulos.Add(" Los Tigres"); titulos.Add("Los Tigres del Norte");
            float[] escalas = { 1f, 1.25f, 1.333f, 1.875f };
            long casos = 0, distintos = 0, sinMemo = 0, conMemo = 0, cpuSin = 0, cpuCon = 0;
            foreach (float s in escalas)
                foreach (bool artista in new[] { false, true })
                {
                    float px = (artista ? RocolaOsBuscadorLetra.ArtistaNombre : RocolaOsBuscadorLetra.Titulo) * s;
                    using (Letra f = Letra.EnPixeles(Letras.SinRemates, Math.Max(artista ? 15f : 13f, px), true, false))
                    {
                        Func<string, float> mide = delegate (string x) { return string.IsNullOrEmpty(x) ? 0f : TextoGdiPlus.Mide(x, f, AjusteLetra.SuaveAjustada, new SizeF(99999, 999999f), sf).Width; };
                        foreach (string t in titulos)
                            for (int ancho = 40; ancho <= 520; ancho += 37)
                            {
                                string a1, r1, a2, r2;
                                CortesAntes(t, ancho, mide, out a1, out r1);
                                RocolaOsCortes.DosRenglones(t, ancho, mide, out a2, out r2);
                                casos++;
                                if (a1 != a2 || r1 != r2)
                                {
                                    if (++distintos <= 10) Console.WriteLine("   DISTINTO «" + t + "» ancho " + ancho + " escala " + s + ": antes «" + a1 + "|" + r1 + "», ahora «" + a2 + "|" + r2 + "»");
                                }
                            }
                        // lo que se ahorra en el buscador: 30 teclas, cada una con 12 tarjetas a la vista (casi las mismas de una tecla a la otra) horneadas 3 veces
                        RocolaOsCortes mem = new RocolaOsCortes(); int tw = (int)(200 * s);
                        long m0 = RocolaOsCortes.Medidas, t0 = RocolaOsPgMide.CpuNs();
                        for (int tecla = 0; tecla < 30; tecla++)
                            for (int horno = 0; horno < 3; horno++)
                                for (int ct = 0; ct < 12; ct++)
                                {
                                    string t = titulos[(tecla / 3 * 4 + ct) % titulos.Count], s1, r;
                                    RocolaOsCortes.DosRenglones(t, tw, mide, out s1, out r);
                                }
                        sinMemo += RocolaOsCortes.Medidas - m0; cpuSin += RocolaOsPgMide.CpuNs() - t0;
                        m0 = RocolaOsCortes.Medidas; t0 = RocolaOsPgMide.CpuNs();
                        for (int tecla = 0; tecla < 30; tecla++)
                            for (int horno = 0; horno < 3; horno++)
                                for (int ct = 0; ct < 12; ct++)
                                {
                                    string t = titulos[(tecla / 3 * 4 + ct) % titulos.Count], s1, r;
                                    RocolaOsCortes.Corte cc;
                                    if (mem.Busca(f, AjusteLetra.SuaveAjustada, tw, t, out cc)) continue;
                                    RocolaOsCortes.DosRenglones(t, tw, mide, out s1, out r);
                                    mem.Guarda(f, AjusteLetra.SuaveAjustada, tw, t, s1, r);
                                }
                        conMemo += RocolaOsCortes.Medidas - m0; cpuCon += RocolaOsPgMide.CpuNs() - t0;
                    }
                }
            bool ok = distintos == 0 && casos > 100000;
            Console.WriteLine((ok ? "BIEN  " : "MAL   ") + "los mismos dos renglones que la 52 en " + casos + " cortes (" + titulos.Count + " titulos, 4 escalas, titulo y artista, 13 anchos): " + distintos + " distintos");
            if (ok) bien++; else mal++;
            ok = conMemo * 3 <= sinMemo;
            Console.WriteLine((ok ? "BIEN  " : "MAL   ") + "con la memoria, 30 teclas de 12 tarjetas horneadas 3 veces miden " + conMemo + " textos en vez de " + sinMemo + " (" + (sinMemo > 0 ? (100.0 * conMemo / sinMemo).ToString("0") : "-") + " %); procesador " + (cpuCon / 1e6).ToString("0.0") + " ms en vez de " + (cpuSin / 1e6).ToString("0.0") + " ms (de 4 escalas x 2 letras x 30 teclas: por tecla " + (cpuCon / 240e3).ToString("0") + " us en vez de " + (cpuSin / 240e3).ToString("0") + " us)");
            if (ok) bien++; else mal++;
            // la memoria de cortes: lo guardado es lo mismo que cortar otra vez; otra letra, otro modo u otro ancho no lo toman
            RocolaOsCortes memo = new RocolaOsCortes();
            object l1 = new object(), l2 = new object();
            memo.Guarda(l1, AjusteLetra.SuaveAjustada, 100f, "Los Tigres del Norte", "Los Tigres", "del Norte");
            RocolaOsCortes.Corte c;
            ok = memo.Busca(l1, AjusteLetra.SuaveAjustada, 100f, "Los Tigres del Norte", out c) && c.L1 == "Los Tigres" && c.Resto == "del Norte"
                && !memo.Busca(l2, AjusteLetra.SuaveAjustada, 100f, "Los Tigres del Norte", out c)
                && !memo.Busca(l1, AjusteLetra.Suave, 100f, "Los Tigres del Norte", out c)
                && !memo.Busca(l1, AjusteLetra.SuaveAjustada, 101f, "Los Tigres del Norte", out c)
                && !memo.Busca(l1, AjusteLetra.SuaveAjustada, 100f, "Los Tigres del Sur", out c);
            Console.WriteLine((ok ? "BIEN  " : "MAL   ") + "la memoria de cortes solo devuelve lo de la misma letra, modo, ancho y texto");
            if (ok) bien++; else mal++;
            for (int i = 0; i < RocolaOsCortes.Tope + 10; i++) memo.Guarda(l1, AjusteLetra.SuaveAjustada, i, "x", "x", "");
            ok = !memo.Busca(l1, AjusteLetra.SuaveAjustada, 100f, "Los Tigres del Norte", out c) || c.L1 == "Los Tigres";
            Console.WriteLine((ok ? "BIEN  " : "MAL   ") + "la memoria tiene tope (" + RocolaOsCortes.Tope + ") y se vacia sin dar nada viejo equivocado");
            if (ok) bien++; else mal++;
            Console.WriteLine("--prueba-letra-cortes: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
