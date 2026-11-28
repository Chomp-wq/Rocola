// LA HOJITA «BIBLIOTECA» DE CTRL+F4 (P2 de «El MP3 al maximo», aprobado por el dueno el 28-11-2026; CADENA_NUEVA_A.md): lo que dicen las fichas
// de calidad de las canciones (RocolaOs.MedidaFicha.cs), para saber que archivos conviene reemplazar. Dos tarjetas como las de Ctrl+F3:
//   LA BIBLIOTECA: cuantas fichas; con que se codificaron (LAME, ffmpeg, FhG, iTunes, sin etiqueta; cuantas «sin bloques cortos», como shine) y a
//     cuantos kbps; lo roto (tramos tapados, CRC de la musica, descargas cortadas), los «falsos 320», los agudos cortados, los huecos y el pre-eco;
//     lo que la cadena arregla sola (el enfasis, el mono metido en estereo, el retumbe bajo 20 Hz); cuantas caben enteras al nivel y techo
//     elegidos (las demas quedan mas bajas); y la ficha de la que suena.
//   LAS MAS PEDIDAS QUE PEOR SUENAN: las doce con mas «veces pedida x lo que le falta» (su Defecto), con lo que les pasa.
// Solo sale con la cadena nueva puesta (como la hojita «Billar»: antes de la cadena nueva las pestanas no se mueven). Se refresca cada 5 s con la
// ventana abierta; solo lee.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraHojitaBiblioteca()
        {
            // (Orden 19: despues de «Billar» (18) y antes de «Archivos» (30))
            RocolaOsHojitas.Registra(new RocolaOsHojita { Nombre = "Biblioteca", Orden = 19, Arma = (f, x) => f.RocolaOsPaginaBiblioteca(x) });
            // la regla de las dos copias (P3, RocolaOs.CadenaNuevaCopias.cs) lee los danos, el «falso 320», el corte y los huecos de la ficha
            RocolaOsCopias.Ficha = r =>
            {
                RocolaOsFicha f = RocolaOsFichas.Valida(r);
                return f == null ? null : new RocolaOsCopiaFicha { Danos = f.Danada ? 1 : 0, Falsa = f.Falso ? 1 : 0, CorteHz = f.CorteHz, Huecos = f.HuecosDb >= RocolaOsHuecos.UmbralDb ? 1 : 0 };
            };
        }
        // (28-11-2026) SOLO con biblioteca_hoja=1 en rocola_os.txt y fichas: una octava pestana angosta todas las de Ctrl+F4 y las mueve de su sitio
        // (las pruebas de otras hojas, y la mano del dueno, las buscan donde estaban); falta decidir donde va para siempre (CADENA_NUEVA_A.md)
        internal static bool RocolaOsBibliotecaVisible
        {
            get
            {
                string a = null; try { a = RocolaOs.Ajuste("biblioteca_hoja"); } catch { }
                return a != null && a.Trim() == "1" && (RocolaOsCadenasNuevas.Suena || RocolaOsMedidaTrabajo.Pedida) && RocolaOsFichas.Cuantas > 0;
            }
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
            sb.Append("Menos de 128 kbps: ").Append(k128).Append("; 128: ").Append(k128e).Append("; 160 a 192: ").Append(k192).Append("; mas: ").Append(k320).Append("; VBR: ").Append(vbr)
              .Append(lsf > 0 ? "; MPEG-2/2.5: " + lsf : "").Append(".\n");
            sb.Append("Rotas: ").Append(danadas).Append(" (").Append(tramos).Append(" tramos tapados al sonar), CRC de la musica mal ").Append(crc).Append(", descargas cortadas ").Append(cortadas).Append(".\n");
            sb.Append("Falsos 320: ").Append(falsos).Append("; agudos bajo 16 kHz: ").Append(corte).Append("; con huecos: ").Append(huecos).Append("; pre-eco: ").Append(preeco).Append(".\n");
            sb.Append("Se arreglan solas: enfasis ").Append(enfasis).Append(", mono en estereo ").Append(mono).Append(", retumbe bajo 20 Hz ").Append(sub).Append(". Sin marcas de sin huecos: ").Append(marcas).Append(".\n");
            sb.Append("Caben enteras a ").Append(t.ToString("0", CultureInfo.InvariantCulture)).Append(" LUFS con el techo en ").Append(c.ToString("0", CultureInfo.InvariantCulture))
              .Append(" dBTP: ").Append(caben).Append(" de ").Append(medidas).Append(" medidas (las demas suenan mas bajas).");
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

        private RocolaOsPagina RocolaOsPaginaBiblioteca(RocolaOsVentanaCtx x)
        {
            if (!RocolaOsBibliotecaVisible) return null;
            Color cBib = Color.FromArgb(150, 190, 255), cPeor = Color.FromArgb(255, 196, 120);
            Grupo pg = new Grupo(); pg.SetBounds(0, 96, 960, 580); pg.BackColor = x.CFondo;
            Tarjeta tBib = new Tarjeta(); tBib.SetBounds(16, 4, 456, 568); tBib.Titulo = "LA BIBLIOTECA"; tBib.Acento = cBib;
            Tarjeta tPeor = new Tarjeta(); tPeor.SetBounds(488, 4, 456, 568); tPeor.Titulo = "LAS MAS PEDIDAS QUE PEOR SUENAN"; tPeor.Acento = cPeor;
            pg.Controls.Add(tBib); pg.Controls.Add(tPeor);
            Func<int, int, int, Rotulo> rot = delegate (int y, int alto, int tipo)
            {
                Rotulo r = new Rotulo(); r.SetBounds(16, y, 424, alto); r.BackColor = Color.Transparent;
                r.ForeColor = tipo == 0 ? x.CTexto : x.CTenue; r.Font = tipo == 0 ? x.FNom : x.FDes;
                return r;
            };
            Rotulo lRes = rot(40, 330, 1);
            Rotulo lSuenaT = rot(380, 20, 0); lSuenaT.Text = "La que suena";
            Rotulo lSuena = rot(404, 150, 1);
            tBib.Controls.Add(lRes); tBib.Controls.Add(lSuenaT); tBib.Controls.Add(lSuena);
            Rotulo lPeorD = rot(40, 40, 1); lPeorD.Text = "Veces pedida por lo que le falta (roto, falso, agudos cortados, pocos kbps...). Para reemplazar el archivo.";
            Rotulo lPeor = rot(88, 470, 1);
            tPeor.Controls.Add(lPeorD); tPeor.Controls.Add(lPeor);
            long ultimo = long.MinValue;
            Action pinta = delegate
            {
                long ahora = Environment.TickCount64;
                if (ahora - ultimo < 5000) return;
                ultimo = ahora;
                char cad = LocalAutoAGuardar ? 'B' : 'A';
                ICollection<RocolaOsFicha> todas = RocolaOsFichas.Todas;
                lRes.Text = RocolaOsBibliotecaResumen(todas, cad, RocolaOsCadenasNuevas.T, RocolaOsCadenasNuevas.C)
                    + "\nLa medida: " + RocolaOsMedidaTrabajo.Pendientes + " por medir en el repaso" + (RocolaOsMedidaTrabajo.Deprisa ? " (la rocola callada: deprisa, " + RocolaOsMedidaTrabajo.Permitidos + " a la vez)" : "")
                    + "; " + Interlocked.Read(ref RocolaOsMedidaTrabajo.Reubicadas) + " pasadas sin medir (el mismo contenido con otro nombre).";
                PlayItem np = nowPlaying;
                RocolaOsFicha fs = np != null && np.Song != null ? RocolaOsFichas.Busca(np.Song.Path) : null;
                lSuena.Text = np == null ? "No suena nada." : fs == null ? Path.GetFileNameWithoutExtension(np.Song != null ? np.Song.Path ?? "" : "") + ": aun sin ficha."
                    : Path.GetFileNameWithoutExtension(fs.Ruta) + ": " + fs.Resumen() + ".";
                StringBuilder sb = new StringBuilder();
                List<KeyValuePair<RocolaOsFicha, int>> peor = RocolaOsPeorSuenan(todas, songCounts, 12);
                if (peor.Count == 0) sb.Append("Ninguna (o aun no hay fichas).");
                foreach (KeyValuePair<RocolaOsFicha, int> kv in peor)
                    sb.Append(kv.Value).Append("x  ").Append(Path.GetFileNameWithoutExtension(kv.Key.Ruta)).Append(": ").Append(kv.Key.Que()).Append('\n');
                lPeor.Text = sb.ToString().TrimEnd('\n');
            };
            pinta();
            RocolaOsPagina pag = new RocolaOsPagina();
            pag.Panel = pg; pag.Titulo = "La biblioteca";
            pag.CadaMedioSegundo = delegate { pinta(); };
            return pag;
        }
    }
}
