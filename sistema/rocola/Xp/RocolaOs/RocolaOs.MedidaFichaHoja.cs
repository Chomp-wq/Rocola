// LO QUE QUEDA DE LA HOJITA «BIBLIOTECA» DE LA ANTIGUA VENTANA DE CTRL+F4 (P2 de «El MP3 al maximo», aprobado por el dueno el 28-11-2026; CADENA_NUEVA_A.md): lo que
// dicen las fichas de calidad de las canciones (RocolaOs.MedidaFicha.cs), para saber que archivos conviene reemplazar; hoy se ve en Ctrl+F3 -> Sonido -> La
// biblioteca (RocolaOs.UnicaSonido.cs). Aqui quedan el enlace de la ficha con la regla de las dos copias y las dos cuentas, puras sobre lo que se les da (tambien las usa la prueba):
//   RocolaOsBibliotecaResumen   cuantas fichas; con que se codificaron (LAME, ffmpeg, FhG, iTunes, sin etiqueta; cuantas «sin bloques cortos», como shine) y a
//     cuantos kbps; lo roto (tramos tapados, CRC de la musica, descargas cortadas), los «falsos 320», los agudos cortados, los huecos y el pre-eco;
//     lo que la cadena arregla sola (el enfasis, el mono metido en estereo, el retumbe bajo 20 Hz); cuantas caben enteras al nivel y techo elegidos.
//   RocolaOsPeorSuenan   las que mas veces se piden x lo que les falta (su Defecto), con lo que les pasa.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsEnlazaFichaDeCopias()
        {
            // la regla de las dos copias (P3, RocolaOs.CadenaNuevaCopias.cs) lee los danos, el «falso 320», el corte y los huecos de la ficha
            RocolaOsCopias.Ficha = r =>
            {
                RocolaOsFicha f = RocolaOsFichas.Valida(r);
                return f == null ? null : new RocolaOsCopiaFicha { Danos = f.Danada ? 1 : 0, Falsa = f.Falso ? 1 : 0, CorteHz = f.CorteHz, Huecos = f.HuecosDb >= RocolaOsHuecos.UmbralDb ? 1 : 0 };
            };
        }

        // EL RESUMEN Y LA LISTA (puro sobre lo que se le da: tambien lo usa la prueba)
        internal static string RocolaOsBibliotecaResumen(ICollection<RocolaOsFicha> fichas, char cadena, double t, double c)
        {
            int n = 0, lame = 0, lav = 0, fhg = 0, itunes = 0, sin = 0, otros = 0, sinCortos = 0, k128 = 0, k128e = 0, k192 = 0, k320 = 0, vbr = 0, lsf = 0;
            int danadas = 0, tramos = 0, crc = 0, cortadas = 0, falsos = 0, corte = 0, huecos = 0, preeco = 0, enfasis = 0, mono = 0, sub = 0, marcas = 0, noMp3 = 0;
            foreach (RocolaOsFicha f in fichas)
            {
                if (f == null || f.Alg != RocolaOsFicha.Algoritmo) continue;
                n++;
                if (!f.Mp3) { noMp3++; continue; }
                string cod = f.Codificador ?? "-";
                if (cod.StartsWith("LAME", StringComparison.Ordinal)) lame++;
                else if (cod.StartsWith("Lav", StringComparison.Ordinal)) lav++;
                else if (cod.StartsWith("FhG", StringComparison.Ordinal)) fhg++;
                else if (cod == "iTunes") itunes++;
                else if (cod == "-" || cod == "Xing") sin++;
                else otros++;
                if (f.SinCortos) sinCortos++;
                if (f.Vbr) vbr++; else if (f.Kbps < 128) k128++; else if (f.Kbps == 128) k128e++; else if (f.Kbps <= 192) k192++; else k320++;
                if (f.Version != 1) lsf++;
                if (f.TramosN > 0) { danadas++; tramos += f.TramosN; }
                if (f.CrcMusica == 0) crc++;
                if (f.Cortada) cortadas++;
                if (f.Falso) falsos++;
                if (f.CorteHz > 100 && f.CorteHz < 16000) corte++;
                if (f.HuecosDb >= RocolaOsHuecos.UmbralDb) huecos++;
                if (f.PreEco) preeco++;
                if (f.Enfasis == 1) enfasis++;
                if (f.Mono) mono++;
                if (f.Subsonico) sub++;
                if (f.SinMarcas) marcas++;
            }
            int medidas = 0, caben = 0;
            foreach (RocolaOsFicha f in fichas)
            {
                if (f == null) continue;
                RocolaOsMedidaNueva m = RocolaOsMedidaTabla.Busca(f.Ruta, cadena);
                if (m == null || m.Alg != RocolaOsMedidaNueva.Algoritmo || m.Muda) continue;
                medidas++;
                if (m.TpDb + (t - m.Lufs) <= c + 0.05) caben++;
            }
            StringBuilder sb = new StringBuilder();
            sb.Append(n).Append(" fichas en ").Append(RocolaOsFichas.Archivo).Append(noMp3 > 0 ? " (" + noMp3 + " no son MP3)" : "").Append(".\n");
            sb.Append("Codificadas con LAME ").Append(lame).Append(", ffmpeg ").Append(lav).Append(", FhG ").Append(fhg).Append(", iTunes ").Append(itunes)
              .Append(", sin etiqueta ").Append(sin).Append(otros > 0 ? ", otros " + otros : "").Append(sinCortos > 0 ? " (" + sinCortos + " sin bloques cortos, como shine)" : "").Append(".\n");
            sb.Append("Menos de 128 kbps: ").Append(k128).Append("; 128: ").Append(k128e).Append("; 160 a 192: ").Append(k192).Append("; más: ").Append(k320).Append("; VBR: ").Append(vbr)
              .Append(lsf > 0 ? "; MPEG-2/2.5: " + lsf : "").Append(".\n");
            sb.Append("Rotas: ").Append(danadas).Append(" (").Append(tramos).Append(" tramos tapados al sonar), CRC de la música mal ").Append(crc).Append(", descargas cortadas ").Append(cortadas).Append(".\n");
            sb.Append("Falsos 320: ").Append(falsos).Append("; agudos bajo 16 kHz: ").Append(corte).Append("; con huecos: ").Append(huecos).Append("; pre-eco: ").Append(preeco).Append(".\n");
            sb.Append("Se arreglan solas: énfasis ").Append(enfasis).Append(", mono en estéreo ").Append(mono).Append(", retumbe bajo 20 Hz ").Append(sub).Append(". Sin marcas de sin huecos: ").Append(marcas).Append(".\n");
            sb.Append("Caben enteras a ").Append(t.ToString("0", CultureInfo.InvariantCulture)).Append(" LUFS con el techo en ").Append(c.ToString("0", CultureInfo.InvariantCulture))
              .Append(" dBTP: ").Append(caben).Append(" de ").Append(medidas).Append(" medidas (las demás suenan más bajas).");
            return sb.ToString();
        }
        internal static List<KeyValuePair<RocolaOsFicha, int>> RocolaOsPeorSuenan(ICollection<RocolaOsFicha> fichas, Dictionary<string, int> veces, int cuantas)
        {
            List<KeyValuePair<RocolaOsFicha, int>> l = new List<KeyValuePair<RocolaOsFicha, int>>();
            foreach (RocolaOsFicha f in fichas)
            {
                if (f == null || f.Alg != RocolaOsFicha.Algoritmo || f.Defecto <= 0) continue;
                int v = 0; if (veces != null && f.Ruta != null) veces.TryGetValue(f.Ruta, out v);
                l.Add(new KeyValuePair<RocolaOsFicha, int>(f, v));
            }
            l.Sort((a, b) =>
            {
                double pa = Math.Max(1, a.Value) * a.Key.Defecto, pb = Math.Max(1, b.Value) * b.Key.Defecto;
                int r = pb.CompareTo(pa);
                return r != 0 ? r : string.Compare(a.Key.Ruta, b.Key.Ruta, StringComparison.OrdinalIgnoreCase);
            });
            if (l.Count > cuantas) l.RemoveRange(cuantas, l.Count - cuantas);
            return l;
        }

    }
}
