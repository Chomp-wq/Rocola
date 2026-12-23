// LA PRUEBA DEL INDICE DE TU MUSICA GUARDADO (RocolaOs.Buscador2Musica.cs), dentro de --prueba-d60-let indice: que lo leido sea lo armado (arreglo por arreglo y en lo que
// contesta), que la clave cambie si cambia CUALQUIER texto del que depende el indice, y que un archivo danado, cortado, de otra version o de otra biblioteca no se use.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        static partial void RocolaOsD60IndiceNuevo(SearchItem[] foto, B2Indice armado, double armarMs, string suma)
        {
            string ruta = Path.Combine(Path.GetTempPath(), "d60-musica-" + Environment.ProcessId + ".bin");
            try
            {
                double c0 = RocolaOsD60Cpu(); byte[] clave = RocolaOsB2Clave(foto); double claveMs = RocolaOsD60Cpu() - c0;
                RocolaOsD60Si("indice: sin archivo no hay nada que leer (se arma)", RocolaOsBuscador2Musica.Lee(ruta, clave, foto.Length) == null);
                armado.Fama = (float[])armado.Fama.Clone(); for (int i = 0; i < armado.N; i += 7) armado.Fama[i] = 33f;   // (la fama ya puesta por lo pedido cuando se guarda)
                bool g = RocolaOsBuscador2Musica.Guarda(ruta, clave, armado);
                RocolaOsD60Si("indice: se guarda y, leido de vuelta, es igual (" + (RocolaOsBuscador2Musica.UltimoBytes / 1048576.0).ToString("0.0") + " MB, " + RocolaOsBuscador2Musica.UltimoGuardarMs + " ms)", g && File.Exists(ruta));
                RocolaOsD60Si("indice: no queda ningun temporal", Directory.GetFiles(Path.GetDirectoryName(ruta), Path.GetFileName(ruta) + ".t*").Length == 0);
                B2Indice leido = null; double leerMs = double.MaxValue; Dictionary<string, int> pr = null, pa = null;
                for (int i = 0; i < 3; i++) { c0 = RocolaOsD60Cpu(); byte[] k = RocolaOsB2Clave(foto); leido = RocolaOsBuscador2Musica.Lee(ruta, k, foto.Length); RocolaOsB2Nombres(leido, foto, out pr, out pa); leido.ArmaSuyas(); leerMs = Math.Min(leerMs, RocolaOsD60Cpu() - c0); }
                string suma2 = RocolaOsD60Suma(leido);
                RocolaOsD60Si("indice: el leido es IGUAL al armado, byte por byte (" + suma2 + ")", suma2 == suma);
                Console.WriteLine("      indice: con el guardado, clave + leer + nombres " + leerMs.ToString("0") + " ms de procesador (la clave sola " + claveMs.ToString("0") + "); armarlo, " + armarMs.ToString("0") + " ms");
                Dictionary<string, int> pr0, pa0; armado = RocolaOsB2Construye(foto, out pr0, out pa0); armado.ArmaSuyas();
                bool mismo = pr.Count == pr0.Count && pa.Count == pa0.Count;
                foreach (KeyValuePair<string, int> x in pr0) { int v; if (!pr.TryGetValue(x.Key, out v) || v != x.Value) mismo = false; }
                foreach (KeyValuePair<string, int> x in pa0) { int v; if (!pa.TryGetValue(x.Key, out v) || v != x.Value) mismo = false; }
                for (int i = 0; i < armado.N; i++) if (armado.NombreDe(i) != leido.NombreDe(i) || armado.DeDe(i) != leido.DeDe(i)) { mismo = false; break; }
                RocolaOsD60Si("indice: los nombres y las rutas, iguales (" + pr.Count + " y " + pa.Count + ")", mismo);
                Random r = new Random(7); int malas = 0, busca = 0, hay = 0;
                for (int i = 0; i < 1500; i++)
                {
                    string q = armado.NombreDe(r.Next(armado.N)) ?? "a"; q = MotorBusqueda.Normaliza(q); if (q.Length == 0) continue;
                    if (q.Length > 3 && i % 3 == 1) q = q.Substring(0, 2 + r.Next(q.Length - 2)).TrimEnd(); if (q.Length > 4 && i % 3 == 2) q = q.Remove(1 + r.Next(q.Length - 2), 1);
                    B2Consulta cq = RocolaOsBuscador2.Prepara(q); B2Analisis x = armado.Busca(cq, 40, true), y = leido.Busca(cq, 40, true); busca++;
                    bool ok = x.Total == y.Total && x.Top.Length == y.Top.Length && x.AlgunExacto == y.AlgunExacto; if (x.Total > 0) hay++;
                    for (int j = 0; ok && j < x.Top.Length; j++) ok = x.Top[j].It == y.Top[j].It && x.Top[j].Pts == y.Top[j].Pts && x.Top[j].Rel == y.Top[j].Rel;
                    if (!ok) malas++;
                }
                RocolaOsD60Si("indice: " + busca + " busquedas (" + hay + " con aciertos; enteras, a medio escribir y con faltas) contestan lo mismo (distintas: " + malas + ")", malas == 0 && busca > 1000);

                // LA CLAVE: cambia si cambia cualquier cosa de la que depende
                string kb = Convert.ToHexString(clave); int prob = 0, iguales = 0; List<string> cuales = new List<string>();
                Action<string, Action, Action> cambia = delegate (string que, Action pon, Action quita)
                {
                    pon(); prob++; bool igual = Convert.ToHexString(RocolaOsB2Clave(foto)) == kb; if (igual) { iguales++; cuales.Add(que); } quita();
                };
                SearchItem ca = null, di = null, ar = null; foreach (SearchItem s in foto) { if (ca == null && s.Kind == 2 && s.AlbumRef != null && !string.IsNullOrEmpty(s.TrackRef.Genre) && !string.IsNullOrEmpty(s.TrackRef.Title)) ca = s; if (di == null && s.Kind == 1 && s.AlbumRef != null && s.AlbumRef.Name != null) di = s; if (ar == null && s.Kind == 0) ar = s; }
                Track t = ca.TrackRef; Album al = di.AlbumRef; string o;
                cambia("el titulo", () => t.Title += "x", () => t.Title = t.Title.Substring(0, t.Title.Length - 1));
                o = t.Title; cambia("una mayuscula del titulo", () => t.Title = char.IsUpper(o[0]) ? o.ToLowerInvariant() : o.ToUpperInvariant(), () => t.Title = o);
                string oa = t.Artist; cambia("el artista de la cancion", () => t.Artist = "Otro", () => t.Artist = oa);
                string og = t.Genre; cambia("el genero de la cancion", () => t.Genre = "Otro genero", () => t.Genre = og);
                string on = al.Name; cambia("el nombre del disco", () => al.Name = "Otro", () => al.Name = on);
                string od = al.Artist; cambia("el artista del disco", () => al.Artist = "Otro", () => al.Artist = od);
                string ov = ar.Display; cambia("el nombre del artista", () => ar.Display = "Otro", () => ar.Display = ov);
                string of = VersionRocolaOs.Linea;
                Track prim = null; foreach (Track x in al.Tracks) if (!string.IsNullOrEmpty(x.Genre)) { prim = x; break; }
                if (prim != null) { string ogp = prim.Genre; cambia("el genero que da nombre al del disco", () => prim.Genre = "Otro genero", () => prim.Genre = ogp); }
                SearchItem s0 = foto[3], s1 = foto[foto.Length - 5]; cambia("el orden de dos cosas", () => { foto[3] = s1; foto[foto.Length - 5] = s0; }, () => { foto[3] = s0; foto[foto.Length - 5] = s1; });
                SearchItem[] entera = foto; cambia("una cancion menos", () => foto = entera.AsSpan(0, entera.Length - 1).ToArray(), () => foto = entera);
                cambia("una cancion mas", () => { foto = new SearchItem[entera.Length + 1]; entera.CopyTo(foto, 0); foto[entera.Length] = entera[entera.Length - 5]; }, () => foto = entera);
                Album ref0 = ca.AlbumRef; cambia("la cancion sin su disco", () => ca.AlbumRef = null, () => ca.AlbumRef = ref0);
                // cada texto de 3 000 cosas al azar: si cambia la clave no cambia, el indice tampoco puede cambiar (se mira por lo que se arma)
                RocolaOsD60Si("indice: la clave cambia con cada una de " + prob + " cosas cambiadas" + (iguales > 0 ? " MENOS: " + string.Join(", ", cuales) : ""), iguales == 0);
                RocolaOsD60Si("indice: y sin cambiar nada es la misma", Convert.ToHexString(RocolaOsB2Clave(foto)) == kb);
                // AL AZAR: bibliotecas chicas con una letra cambiada en algun texto: si el indice armado cambia, la clave tambien
                int probadas = 0, cambiaron = 0, peligro = 0; SearchItem[] chica = RocolaOsD60Biblioteca(400).ToArray();
                string kc = Convert.ToHexString(RocolaOsB2Clave(chica)); Dictionary<string, int> z1, z2; string sc = RocolaOsD60Suma(RocolaOsB2Construye(chica, out z1, out z2));
                for (int i = 0; i < 600; i++)
                {
                    SearchItem s = chica[r.Next(chica.Length)]; int cual = r.Next(6); Action quita = null;
                    Func<string, string> muta = delegate (string v) { if (string.IsNullOrEmpty(v)) return "z"; int p = r.Next(v.Length); switch (r.Next(4)) { case 0: return v.Remove(p, 1); case 1: return v.Insert(p, " "); case 2: return v.Substring(0, p) + (char)('a' + r.Next(26)) + v.Substring(p + 1); default: return r.Next(2) == 0 ? null : v.ToUpperInvariant(); } };
                    if (s.Kind == 0) { string v = s.Display; s.Display = muta(v); quita = () => s.Display = v; }
                    else if (s.Kind == 1 && s.AlbumRef != null) { Album x = s.AlbumRef; if (cual < 3) { string v = x.Name; x.Name = muta(v); quita = () => x.Name = v; } else { string v = x.Artist; x.Artist = muta(v); quita = () => x.Artist = v; } }
                    else if (s.TrackRef != null) { Track x = s.TrackRef; if (cual < 2) { string v = x.Title; x.Title = muta(v); quita = () => x.Title = v; } else if (cual < 4) { string v = x.Genre; x.Genre = muta(v); quita = () => x.Genre = v; } else { string v = x.Artist; x.Artist = muta(v); quita = () => x.Artist = v; } }
                    if (quita == null) continue;
                    probadas++; bool otro = RocolaOsD60Suma(RocolaOsB2Construye(chica, out z1, out z2)) != sc; if (otro) { cambiaron++; if (Convert.ToHexString(RocolaOsB2Clave(chica)) == kc) peligro++; }
                    quita();
                }
                RocolaOsD60Si("indice: " + probadas + " textos cambiados al azar: el indice cambio en " + cambiaron + " y en ninguno de ellos la clave se quedo igual (" + peligro + ")", cambiaron > 100 && peligro == 0);

                // LO DANADO
                byte[] bien = File.ReadAllBytes(ruta); int usados = 0, danos = 0;
                Action<string, byte[]> dana = delegate (string que, byte[] b) { File.WriteAllBytes(ruta, b); danos++; if (RocolaOsBuscador2Musica.Lee(ruta, clave, foto.Length) != null) { usados++; Console.WriteLine("      se uso con: " + que); } };
                dana("vacio", new byte[0]); dana("cortado a la mitad", bien.AsSpan(0, bien.Length / 2).ToArray()); dana("sin el ultimo byte", bien.AsSpan(0, bien.Length - 1).ToArray());
                byte[] mas = new byte[bien.Length + 1]; bien.CopyTo(mas, 0); dana("un byte de mas", mas);
                byte[] ceros = (byte[])bien.Clone(); Array.Clear(ceros, bien.Length / 3, 4096); dana("4 KB en ceros", ceros);
                for (int i = 0; i < 40; i++) { byte[] b = (byte[])bien.Clone(); b[r.Next(b.Length)] ^= (byte)(1 << r.Next(8)); dana("un bit cambiado", b); }
                byte[] largo = (byte[])bien.Clone(); BitConverter.TryWriteBytes(largo.AsSpan(4 + clave.Length + 8), (1 << 28) - 1); long pedido = GC.GetAllocatedBytesForCurrentThread();
                dana("un largo enorme", largo); pedido = GC.GetAllocatedBytesForCurrentThread() - pedido;
                RocolaOsD60Si("indice: con un largo danado (268 millones) no se aparta esa memoria (" + (pedido / 1048576.0).ToString("0.0") + " MB pedidos)", pedido < 16L << 20);
                RocolaOsD60Si("indice: danado de " + danos + " maneras (vacio, cortado, de mas, en ceros, un bit cambiado en 40 lugares): no se usa ninguna (" + usados + ")", usados == 0);
                File.WriteAllBytes(ruta, bien); byte[] otraClave = (byte[])clave.Clone(); otraClave[5] ^= 1;
                RocolaOsD60Si("indice: con otra clave (otra biblioteca, otro programa, otras reglas) no se usa; con la suya, si", RocolaOsBuscador2Musica.Lee(ruta, otraClave, foto.Length) == null && RocolaOsBuscador2Musica.Lee(ruta, clave, foto.Length) != null);
                // un disco donde no se puede escribir no tumba nada
                // la carpeta del catalogo todavia no existe (la primera vez): se crea y se guarda
                string carpeta = ruta + ".d", dentro = Path.Combine(carpeta, "catalogo", "x.bin");
                RocolaOsD60Si("indice: si su carpeta no existe, se crea y se guarda", RocolaOsBuscador2Musica.Guarda(dentro, clave, armado) && RocolaOsBuscador2Musica.Lee(dentro, clave, foto.Length) != null);
                Directory.Delete(carpeta, true);
                RocolaOsD60Si("indice: si no se puede guardar, se queda como hoy (sin tronar)", !RocolaOsBuscador2Musica.Guarda(Path.Combine(ruta, "no", "existe.bin"), clave, armado));
            }
            finally { try { File.Delete(ruta); } catch { } }
        }
    }
}
#endif
