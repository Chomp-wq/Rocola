// LA PRUEBA DEL ARMADO DE UNA LETRA DE LA PARED CON EL CATALOGO (5-12-2026, encargo de la 51: «al pasar rapido de letras teniendo 500 paginas por letra
// [...] el rendimiento decae; optimizalo»). `rocola-xp --prueba-pared-armado CARPETA [LETRAS|-] [PAGINAS] [VUELTAS]` corre aqui y acaba el programa.
// CARPETA: la de un catalogo (rocola_catalogo.tsv.gz: el de prueba de Pruebas/RocolaOs/pared-generos/catalogo.py o el publicado). Fuera de la pantalla y
// sin hilos, con «a la mano» todas las portadas del catalogo menos las de los mbid que acaban en 0 (como el Cover Art Archive falso de las pruebas), unos
// discos tuyos inventados (algunos que el catalogo tambien trae, con y sin la cola de edicion, para el parecido) y unos escondidos:
//   1. LA LECTURA: cada letra entera leida poco a poco (RocolaOsPgLectura) es, artista por artista y disco por disco, la que leia el codigo de antes
//      (RocolaOsPgLeeLetraAntes, copiado tal cual de la base, sin guardar el ano);
//   2. LAS MARCAS: las de cada disco del catalogo (y unos nombres a proposito) con el filtro nuevo son las de antes (MarcasSinFiltro);
//   3. EL ARMADO: cada letra armada (con PAGINAS, 100 y 1 000 paginas, y otra vez sobre la armada, que reusa sus discos) es casilla por casilla la del
//      codigo de antes (RocolaOsPgArmaAntes, copiado tal cual): los mismos discos, en el mismo orden, con las mismas pastillas, las mismas cuentas y los
//      mismos que faltan;
//   4. LO QUE CUESTA: por letra, la mediana de VUELTAS de lo que tarda y lo que pide de memoria leer y armar la letra con lo de antes y con lo de ahora
//      (sin nada leido de antes: la letra a la que se llega), y lo que se queda en la memoria.
// Lo de antes que esta aqui es SOLO para comparar: la pared no lo usa.
// (14-12-2026, la 55, PP) ROCOLA_PGP_PAQUETE=CARPETA: a la mano, el paquete de portadas de esa carpeta (y lo que cuesta cargar su indice);
// ROCOLA_PGP_HOJEA=N: ademas, lo que cuesta hojear N letras seguidas (5.).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaParedArmado() { RocolaOsOrdenes.Si("--prueba-pared-armado", RocolaOsPgArmadoPrueba); }

        private static int pgpBien, pgpMal;
        private static void PgpEs(bool ok, string que, string dato = "") { if (ok) pgpBien++; else pgpMal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + (dato.Length > 0 ? "  (" + dato + ")" : "")); }
        private static string PgpMs(List<double> l) { l.Sort(); return l[l.Count / 2].ToString("0.0", CultureInfo.InvariantCulture); }
        private static long PgpMed(List<long> l) { l.Sort(); return l[l.Count / 2]; }

        private static int RocolaOsPgArmadoPrueba(string[] a)
        {
            if (a.Length < 1) { Console.Error.WriteLine("uso: rocola-xp --prueba-pared-armado CARPETA_DEL_CATALOGO [LETRAS|-] [PAGINAS] [VUELTAS]"); return 2; }
            string dir = a[0];
            string letras = a.Length > 1 && a[1] != "-" ? a[1] : null;
            int paginas = a.Length > 2 ? int.Parse(a[2], CultureInfo.InvariantCulture) : 500;
            int vueltas = a.Length > 3 ? int.Parse(a[3], CultureInfo.InvariantCulture) : 3;
            pgpBien = pgpMal = 0;
            string err;
            byte[] datos = RocolaOsPgDescarga.Descomprime(File.ReadAllBytes(Path.Combine(dir, "rocola_catalogo.tsv.gz")), out err);
            RocolaOsPgCatalogo c = datos == null ? null : RocolaOsPgIndexa(datos, out err);
            if (c == null) { Console.WriteLine("ERROR el catalogo: " + err); return 1; }
            List<char> todas = new List<char>(c.Bloques.Keys); todas.Sort();
            List<char> ls = letras != null ? new List<char>(letras.ToCharArray()) : todas;
            Console.WriteLine("catalogo: " + c.Discos + " discos de " + c.Artistas + " artistas en " + c.Bloques.Count + " letras");

            // 1. LA LECTURA, letra por letra, contra la de antes
            Dictionary<char, List<RocolaOsPgArtista>> antes = new Dictionary<char, List<RocolaOsPgArtista>>();
            int nArt = 0, nDis = 0; string dif = null;
            foreach (char l in todas)
            {
                List<RocolaOsPgArtista> va = RocolaOsPgLeeLetraAntes(c, l);
                antes[l] = va;
                List<RocolaOsPgArtista> vn = new RocolaOsPgLectura(c, l).Todos();
                if (dif == null) dif = PgpDiferenciaLeida(l, va, vn);
                nArt += va.Count; foreach (RocolaOsPgArtista x in va) nDis += x.Discos.Count;
            }
            pgpAniosAntes.Clear();
            PgpEs(dif == null, "la lectura poco a poco es la de antes en las " + todas.Count + " letras (" + nArt + " artistas, " + nDis + " discos, campo por campo)", dif ?? "");
            // (y poco a poco: pedir un artista lee hasta el, y ni uno mas)
            {
                char l0 = todas[todas.Count / 2]; RocolaOsPgLectura lec = new RocolaOsPgLectura(c, l0);
                RocolaOsPgArtista x5 = lec.Artista(5);
                PgpEs(x5 != null && ReferenceEquals(x5.Nombre, x5.Nombre) && x5.Nombre == antes[l0][5].Nombre && lec.Leidos == 6 && lec.Artista(antes[l0].Count) == null && lec.Leidos == antes[l0].Count,
                    "la lectura poco a poco: el artista 5 de la " + l0 + " lee 6 y despues la letra entera", "leidos " + lec.Leidos);
            }

            // 2. LAS MARCAS de cada disco: con el filtro, las de antes
            {
                List<string> nombres = new List<string>();
                foreach (List<RocolaOsPgArtista> va in antes.Values) foreach (RocolaOsPgArtista x in va) foreach (RocolaOsPgDisco d in x.Discos) nombres.Add(d.Nombre);
                nombres.AddRange(new[] { "", " ", "!!!", "Bad (OST)", "Bad - OST", "Bad: Soundtrack", "Bad \u2013 BSO", "Soundtrack", "O.S.T.", "(ost)", "Bad [Original Score]",
                    "The Lion King (Original Motion Picture Soundtrack)", "Songs from the Game", "Lullaby for the Working Class", "Binaural", "Karaoke Hits, Vol. 1",
                    "M\u00fasica de la Pel\u00edcula", "Banda Sonora Original", "The Soundtrack of Our Lives", "Lost", "Ghost", "Children's Songs", "Kidz Bop 2020",
                    "Music for Sleeping", "Sleep", "Deep  Sleep", "Rain\tSounds", "Ocean-Waves", "Video Game Music", "VideoGames", "Broadway Cast Recording", "Highlights From The Musical",
                    "{Score}", "Bad (Deluxe) [OST", "Bad (", "Bad )OST(", "\u00d3st", "BSO", "bso - ost", "A: ", " - ", "Game\u00a0Ost", "SOUNDTRACK", "o s t", "O S T" });
                int malas = 0; string primera = null;
                foreach (string n in nombres)
                {
                    string ref0 = RocolaOsPgExclusiones.MarcasSinFiltro(n), x1 = RocolaOsPgExclusiones.MarcasDisco(n), x2 = RocolaOsPgExclusiones.Marcas(n, null, null);
                    if (x1 != ref0 || x2 != ref0) { malas++; if (primera == null) primera = "«" + n + "»: antes «" + ref0 + "», MarcasDisco «" + x1 + "», Marcas «" + x2 + "»"; }
                }
                int conMarca = 0; foreach (string n in nombres) if (RocolaOsPgExclusiones.MarcasSinFiltro(n).Length > 0) conMarca++;
                PgpEs(malas == 0, "las marcas con el filtro son las de antes en " + nombres.Count + " nombres (" + conMarca + " con alguna marca)", primera ?? "");
            }

            // A LA MANO: lo que daria el paquete de las pruebas (las de portada «1», menos los mbid que acaban en 0)
            // (8-12-2026, la 55, PB) con ROCOLA_PGP_MANO=N (de 1 a 16) solo las de los mbid que acaban en una de las N primeras cifras de 0123456789abcdef
            // sin el 0 (como un paquete que no las trae todas: en el banco, 60 000 de 189 000 discos), para medir con lo que entra en la pared del bar
            int manoN = 16; { string mv = Environment.GetEnvironmentVariable("ROCOLA_PGP_MANO"); int x; if (mv != null && int.TryParse(mv, out x) && x >= 1 && x <= 16) manoN = x; }
            // (14-12-2026, la 55, PP) con ROCOLA_PGP_PAQUETE=CARPETA, A LA MANO es lo que trae el PAQUETE DE PORTADAS de esa carpeta (las partes .pak con su «.ok»,
            // como las deja la bajada; p. ej. las 25 partes del paquete completo): el armado pregunta al indice del paquete (RocolaOsPgPaquete.Tiene) y la cache
            // no tiene ninguna. Se mide lo que cuesta cargar el indice (CargaIndice): lo que tarda, lo que pide y lo que se queda en la memoria
            string paqDir = Environment.GetEnvironmentVariable("ROCOLA_PGP_PAQUETE");
            if (!string.IsNullOrEmpty(paqDir))
            {
                RocolaOsPgPaquete.PruebaCarpeta(paqDir);
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                long q0 = GC.GetTotalMemory(true), qa = GC.GetAllocatedBytesForCurrentThread(); Stopwatch sq = Stopwatch.StartNew();
                RocolaOsPgPaquete.CargaIndice();
                double qms = sq.Elapsed.TotalMilliseconds; long qpide = GC.GetAllocatedBytesForCurrentThread() - qa;
                long q1 = GC.GetTotalMemory(true);
                Console.WriteLine("a la mano: el paquete de " + paqDir + ", " + RocolaOsPgPaquete.Discos + " portadas en " + RocolaOsPgPaquete.Partes + " partes (cargar el indice: "
                    + qms.ToString("0.0", CultureInfo.InvariantCulture) + " ms, pidio " + (qpide / 1024) + " KB, se queda " + ((q1 - q0) / 1024) + " KB); " + paginas + " paginas por letra; " + vueltas + " vueltas (la mediana)");
            }
            else
            {
                List<string> mano = new List<string>();
                foreach (List<RocolaOsPgArtista> va in antes.Values)
                    foreach (RocolaOsPgArtista ar in va)
                        foreach (RocolaOsPgDisco d in ar.Discos)
                            if (d.Portada && d.Mbid.Length > 0 && !d.Mbid.EndsWith("0", StringComparison.Ordinal) && "123456789abcdef0".IndexOf(char.ToLowerInvariant(d.Mbid[d.Mbid.Length - 1])) < manoN) mano.Add(d.Mbid);
                RocolaOsPgPortadas.PruebaALaMano(mano);
                Console.WriteLine("a la mano " + mano.Count + " portadas; " + paginas + " paginas por letra; " + vueltas + " vueltas (la mediana)");
            }

            // 3. EL ARMADO, contra el de antes
            // (8-12-2026, la 55, PB) con ROCOLA_PGP_VOLCADO=CARPETA, cada letra armada por lo de ahora se vuelca como en la pared (ROCOLA_PARED_VOLCADO): en
            // CARPETA/PAGINAS/ y, la rearmada, en CARPETA/PAGINAS-rearmada/ (para comparar los volcados de dos programas)
            string volc = Environment.GetEnvironmentVariable("ROCOLA_PGP_VOLCADO");
            foreach (int pg in new[] { paginas, 100, 1000 })
            {
                int iguales = 0; string d0 = null; int reusa = 0, reusaAntes = 0;
                foreach (char l in todas)
                {
                    RocolaOsPgEncargo e = RocolaOsPgPruebaEncargo(c, l, pg, antes[l]);
                    RocolaOsPgSueltaLetras();
                    if (!string.IsNullOrEmpty(volc)) e.Volcado = Path.Combine(volc, pg.ToString(CultureInfo.InvariantCulture));
                    RocolaOsPgLetra rn = RocolaOsPgArma(e), ra = RocolaOsPgArmaAntes(e, antes[l]);
                    string df = PgpDiferenciaArmada(rn, ra);
                    // otra vez sobre la armada (como al rearmar por generos o portadas): reusa los mismos discos del catalogo
                    if (!string.IsNullOrEmpty(volc)) e.Volcado = Path.Combine(volc, pg.ToString(CultureInfo.InvariantCulture) + "-rearmada");
                    e.Previa = rn; RocolaOsPgLetra rn2 = RocolaOsPgArma(e);
                    e.Volcado = null;
                    e.Previa = ra; RocolaOsPgLetra ra2 = RocolaOsPgArmaAntes(e, antes[l]);
                    if (df == null) df = PgpDiferenciaArmada(rn2, ra2);
                    for (int i = 0; df == null && i < rn2.Lista.Count; i++)
                    {
                        bool n1 = ReferenceEquals(rn2.Lista[i], rn.Lista[i]), a1 = ReferenceEquals(ra2.Lista[i], ra.Lista[i]);
                        if (n1 != a1) df = "letra " + l + ", rearmada: la casilla " + i + (n1 ? " reusa el disco y antes no" : " no reusa el disco y antes si");
                        if (n1) reusa++; if (a1) reusaAntes++;
                    }
                    if (df == null) iguales++; else if (d0 == null) d0 = df;
                }
                PgpEs(d0 == null, "el armado con " + pg + " paginas es el de antes en " + iguales + " de " + todas.Count + " letras (y rearmada, " + reusa + " casillas que reusan su disco)", d0 ?? "");
            }

            // 4. LO QUE CUESTA (la letra a la que se llega: nada leido de antes)
            long retA = 0, retN = 0, leeA = 0, leeN = 0; int nl = 0;
            double sumA = 0, sumN = 0; long sumKa = 0, sumKn = 0;
            foreach (char l in ls)
            {
                if (!c.Bloques.ContainsKey(l)) continue;
                RocolaOsPgEncargo e = RocolaOsPgPruebaEncargo(c, l, paginas, antes[l]);
                List<double> msA = new List<double>(), msN = new List<double>(); List<long> kbA = new List<long>(), kbN = new List<long>();
                RocolaOsPgLetra r = null; int leidos = 0;
                for (int v = 0; v < vueltas; v++)
                {
                    // antes: leer la letra entera y armarla
                    pgpAniosAntes.Clear(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                    long b0 = GC.GetAllocatedBytesForCurrentThread(); Stopwatch sw = Stopwatch.StartNew();
                    List<RocolaOsPgArtista> la = RocolaOsPgLeeLetraAntes(c, l); r = RocolaOsPgArmaAntes(e, la);
                    msA.Add(sw.Elapsed.TotalMilliseconds); kbA.Add((GC.GetAllocatedBytesForCurrentThread() - b0) / 1024);
                    la = null; r = null; pgpAniosAntes.Clear();
                    // ahora: armarla leyendo lo que hace falta
                    RocolaOsPgSueltaLetras(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                    b0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart();
                    r = RocolaOsPgArma(e);
                    msN.Add(sw.Elapsed.TotalMilliseconds); kbN.Add((GC.GetAllocatedBytesForCurrentThread() - b0) / 1024);
                    leidos = RocolaOsPgLeeLetra(c, l).Leidos;
                    r = null;
                }
                // lo que se queda: lo leido y la letra armada
                RocolaOsPgSueltaLetras(); pgpAniosAntes.Clear(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                long m0 = GC.GetTotalMemory(true);
                List<RocolaOsPgArtista> lr = RocolaOsPgLeeLetraAntes(c, l); RocolaOsPgLetra rr = RocolaOsPgArmaAntes(e, lr);
                long m1 = GC.GetTotalMemory(true);
                GC.KeepAlive(lr); GC.KeepAlive(rr); lr = null; rr = null; pgpAniosAntes.Clear(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                long m2 = GC.GetTotalMemory(true);
                RocolaOsPgLetra rn = RocolaOsPgArma(e);
                long m3 = GC.GetTotalMemory(true);
                GC.KeepAlive(rn);
                // (8-12-2026, la 55, PB) Y LO LEIDO SOLO (sin la letra armada): lo que una letra leida deja vivo mientras esta en la memoria de letras
                // (lo que copia cada limpieza al hojear): la lectura de antes (todo en cadenas) y la de ahora (los textos se quedan en el catalogo)
                rn = null; RocolaOsPgSueltaLetras(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                long l0 = GC.GetTotalMemory(true);
                List<RocolaOsPgArtista> soloA = RocolaOsPgLeeLetraAntes(c, l);
                long l1 = GC.GetTotalMemory(true);
                GC.KeepAlive(soloA); soloA = null; pgpAniosAntes.Clear(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                long l2 = GC.GetTotalMemory(true);
                RocolaOsPgLectura soloN = new RocolaOsPgLectura(c, l); soloN.Todos();
                long l3 = GC.GetTotalMemory(true);
                GC.KeepAlive(soloN); soloN = null;
                leeA += l1 - l0; leeN += l3 - l2;
                rn = RocolaOsPgArma(e);
                retA += m1 - m0; retN += m3 - m2; nl++;
                double ma = double.Parse(PgpMs(msA), CultureInfo.InvariantCulture), mn = double.Parse(PgpMs(msN), CultureInfo.InvariantCulture);
                long ka = PgpMed(kbA), kn = PgpMed(kbN);
                sumA += ma; sumN += mn; sumKa += ka; sumKn += kn;
                Console.WriteLine("letra " + l + ": " + rn.Lista.Count + " casillas (" + rn.DelCatalogo + " del catalogo); leidos " + leidos + " de " + antes[l].Count + " artistas"
                    + "; leer y armar: antes " + ma.ToString("0.0", CultureInfo.InvariantCulture) + " ms y " + ka + " KB, ahora " + mn.ToString("0.0", CultureInfo.InvariantCulture) + " ms y " + kn + " KB"
                    + "; se queda: antes " + ((m1 - m0) / 1024) + " KB, ahora " + ((m3 - m2) / 1024) + " KB; lo leido solo: antes " + ((l1 - l0) / 1024) + " KB, ahora " + ((l3 - l2) / 1024) + " KB");
                rn = null;
            }
            if (nl > 0)
                Console.WriteLine("MEDIA por letra (" + nl + " letras, " + paginas + " paginas): leer y armar antes " + (sumA / nl).ToString("0.0", CultureInfo.InvariantCulture) + " ms y " + (sumKa / nl) + " KB, ahora "
                    + (sumN / nl).ToString("0.0", CultureInfo.InvariantCulture) + " ms y " + (sumKn / nl) + " KB; se queda antes " + (retA / nl / 1024) + " KB, ahora " + (retN / nl / 1024) + " KB"
                    + "; lo leido solo antes " + (leeA / nl / 1024) + " KB, ahora " + (leeN / nl / 1024) + " KB");

            // 5. (14-12-2026, la 55, PP) EL HOJEO: con ROCOLA_PGP_HOJEA=N, N letras seguidas desde la de despues de la A (como ROJO+DERECHA en la escena hojea500 de
            // pared-generos: cada letra a la que se llega se arma entera, la que se mira, con las letras leidas en su memoria de 3 y las 4 ultimas armadas vivas, como
            // la pared), VUELTAS veces: lo que tarda, lo que pide, las limpiezas de memoria (gen0/1/2) y sus pausas. Solo mide (no compara nada)
            string hj = Environment.GetEnvironmentVariable("ROCOLA_PGP_HOJEA");
            int nh;
            if (!string.IsNullOrEmpty(hj) && int.TryParse(hj, NumberStyles.Integer, CultureInfo.InvariantCulture, out nh) && nh > 0)
            {
                int ia = todas.IndexOf('A'); if (ia < 0) ia = 0;
                List<RocolaOsPgEncargo> es = new List<RocolaOsPgEncargo>();
                for (int i = 1; i <= nh; i++) { char l = todas[(ia + i) % todas.Count]; es.Add(RocolaOsPgPruebaEncargo(c, l, paginas, antes[l])); }
                List<double> hms = new List<double>(), hpausa = new List<double>(); List<long> hkb = new List<long>(), hg0 = new List<long>(), hg1 = new List<long>(), hg2 = new List<long>();
                for (int v = 0; v < vueltas; v++)
                {
                    RocolaOsPgSueltaLetras(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                    List<RocolaOsPgLetra> vivas = new List<RocolaOsPgLetra>();
                    int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
                    TimeSpan p0 = GC.GetTotalPauseDuration(); long b0 = GC.GetAllocatedBytesForCurrentThread(); Stopwatch sw = Stopwatch.StartNew();
                    foreach (RocolaOsPgEncargo e in es) { vivas.Add(RocolaOsPgArma(e)); if (vivas.Count > 4) vivas.RemoveAt(0); }
                    hms.Add(sw.Elapsed.TotalMilliseconds); hkb.Add((GC.GetAllocatedBytesForCurrentThread() - b0) / 1024);
                    hpausa.Add((GC.GetTotalPauseDuration() - p0).TotalMilliseconds);
                    hg0.Add(GC.CollectionCount(0) - g0); hg1.Add(GC.CollectionCount(1) - g1); hg2.Add(GC.CollectionCount(2) - g2);
                    GC.KeepAlive(vivas);
                }
                StringBuilder sh = new StringBuilder();
                foreach (RocolaOsPgEncargo e in es) sh.Append(e.Letra);
                Console.WriteLine("HOJEO de " + nh + " letras (" + sh + ", " + paginas + " paginas; mediana de " + vueltas + "): " + PgpMs(hms) + " ms, pidio " + PgpMed(hkb) + " KB, limpiezas "
                    + PgpMed(hg0) + "/" + PgpMed(hg1) + "/" + PgpMed(hg2) + ", pausas " + PgpMs(hpausa) + " ms");
            }
            RocolaOsPgSueltaLetras();
            Console.WriteLine((pgpMal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + pgpBien + " bien, " + pgpMal + " mal");
            return pgpMal == 0 ? 0 : 1;
        }

        // la primera diferencia entre dos lecturas de una letra (null: iguales)
        private static string PgpDiferenciaLeida(char l, List<RocolaOsPgArtista> a, List<RocolaOsPgArtista> b)
        {
            if (a.Count != b.Count) return "letra " + l + ": " + a.Count + " artistas antes y " + b.Count + " ahora";
            for (int i = 0; i < a.Count; i++)
            {
                RocolaOsPgArtista x = a[i], y = b[i];
                if (x.Nombre != y.Nombre || x.Genero != y.Genero || x.IdSpotify != y.IdSpotify || x.Marcas != y.Marcas || x.Fama != y.Fama || x.Discos.Count != y.Discos.Count)
                    return "letra " + l + ", artista " + i + " «" + x.Nombre + "»";
                if (y.ClaveParecida != RocolaOsPgNombres.ClaveArtista(x.Nombre)) return "letra " + l + ", la clave del artista " + i;
                for (int j = 0; j < x.Discos.Count; j++)
                {
                    RocolaOsPgDisco p = x.Discos[j], q = y.Discos[j];
                    if (!ReferenceEquals(q.Art, y) || p.Nombre != q.Nombre || p.IdSpotify != q.IdSpotify || p.Mbid != q.Mbid || p.Portada != q.Portada || p.Marcas != q.Marcas || p.Clave != q.Clave
                        || p.Excluido != q.Excluido || p.ClaveParecida != q.ClaveParecida)
                        return "letra " + l + ", artista «" + x.Nombre + "», disco " + j + " «" + p.Nombre + "»";
                }
            }
            return null;
        }
        // la primera diferencia entre dos letras armadas (null: iguales): casilla por casilla (los tuyos, el mismo objeto; los del catalogo, la misma carpeta,
        // nombre, artista, letra y disco del catalogo), el genero y la pastilla de cada una, y las cuentas
        private static string PgpDiferenciaArmada(RocolaOsPgLetra n, RocolaOsPgLetra a)
        {
            string l = "letra " + a.Letra + ": ";
            if (n.Lista.Count != a.Lista.Count) return l + n.Lista.Count + " casillas ahora y " + a.Lista.Count + " antes";
            if (n.Locales != a.Locales || n.DelCatalogo != a.DelCatalogo || n.Excluidos != a.Excluidos || n.SinPortada != a.SinPortada || n.OcultosN != a.OcultosN || n.Ligera != a.Ligera
                || n.Paginas != a.Paginas || n.Pastillas.Count != a.Pastillas.Count || n.Catalogo.Count != a.Catalogo.Count || n.Generos.Length != a.Generos.Length)
                return l + "las cuentas (ahora " + n.DelCatalogo + "/" + n.Excluidos + "/" + n.SinPortada + "/" + n.Pastillas.Count + ", antes " + a.DelCatalogo + "/" + a.Excluidos + "/" + a.SinPortada + "/" + a.Pastillas.Count + ")";
            if (n.Faltan.Count != a.Faltan.Count) return l + "los que faltan";
            for (int i = 0; i < n.Faltan.Count; i++) if (n.Faltan[i] != a.Faltan[i]) return l + "el que falta " + i;
            for (int i = 0; i < n.Lista.Count; i++)
            {
                Album x = n.Lista[i], y = a.Lista[i];
                RocolaOsPgDisco dx, dy;
                bool cx = n.Catalogo.TryGetValue(x, out dx), cy = a.Catalogo.TryGetValue(y, out dy);
                if (cx != cy) return l + "la casilla " + i + " es de otro sitio";
                if (!cx && !ReferenceEquals(x, y)) return l + "la casilla " + i + " es otro disco tuyo";
                if (cx && (x.Folder != y.Folder || x.Name != y.Name || x.Artist != y.Artist || x.Letter != y.Letter || dx.Clave != dy.Clave || dx.Nombre != dy.Nombre || x.CoverPath != y.CoverPath))
                    return l + "la casilla " + i + " es «" + x.Artist + " - " + x.Name + "» ahora y «" + y.Artist + " - " + y.Name + "» antes";
                if (n.Generos[i] != a.Generos[i]) return l + "el genero de la casilla " + i;
                string px, py; bool hx = n.Pastillas.TryGetValue(x, out px), hy = a.Pastillas.TryGetValue(y, out py);
                if (hx != hy || px != py) return l + "la pastilla de la casilla " + i;
            }
            return null;
        }

        // el encargo de una letra como lo arma la pantalla (RocolaOsPgEncarga), con unos discos tuyos inventados EN EL ORDEN DE XP y unos escondidos
        private static RocolaOsPgEncargo RocolaOsPgPruebaEncargo(RocolaOsPgCatalogo c, char l, int paginas, List<RocolaOsPgArtista> arts)
        {
            List<Album> loc = new List<Album>();
            HashSet<string> ocultos = new HashSet<string>(StringComparer.Ordinal);
            string[] gens = { null, "Rock", "Pop", null, "Regional" };
            int n = 0;
            for (int i = 0; i < arts.Count; i++)
            {
                RocolaOsPgArtista ar = arts[i];
                if (ar.Discos.Count == 0) continue;
                if (i % 37 == 3) loc.Add(new Album { Folder = "/musica/" + ar.Nombre + " - " + ar.Discos[0].Nombre, Artist = ar.Nombre.ToUpperInvariant(), Name = ar.Discos[0].Nombre, Letter = l });   // el mismo disco (parecido)
                if (i % 53 == 5) loc.Add(new Album { Folder = "/musica/" + ar.Nombre + " - x", Artist = ar.Nombre, Name = ar.Discos[ar.Discos.Count - 1].Nombre + " (Deluxe Edition)", Letter = l });   // con la cola de edicion
                if (i % 71 == 7) loc.Add(new Album { Folder = "/musica/" + ar.Nombre, Artist = ar.Nombre, Name = "", Letter = l });   // un disco sin nombre
                if (i % 29 == 1) loc.Add(new Album { Folder = "/musica/" + ar.Nombre + " - propio " + i, Artist = ar.Nombre, Name = "Disco Propio " + i, Letter = l });   // uno que el catalogo no trae
                if (i % 61 == 9) loc.Add(new Album { Folder = "/musica/" + ar.Nombre + " feat. Otro - " + ar.Discos[0].Nombre, Artist = ar.Nombre + " feat. Otro", Name = ar.Discos[0].Nombre + " - Remastered 2011", Letter = l });   // el artista con otro y la edicion
                foreach (RocolaOsPgDisco d in ar.Discos) if (++n % 101 == 0) ocultos.Add(d.Clave);
            }
            for (int i = 0; i < 25; i++) loc.Add(new Album { Folder = "/musica/local " + i, Artist = l + "rtista Local " + i, Name = "Disco Local " + i, Letter = l });
            loc.Sort(delegate (Album x, Album y) { int k = RocolaOsPgOrdenXp(x.Artist, x.Name, y.Artist, y.Name); return k != 0 ? k : string.CompareOrdinal(x.Folder, y.Folder); });
            string[] gen = new string[loc.Count];
            for (int i = 0; i < loc.Count; i++) gen[i] = gens[i % gens.Length];
            return new RocolaOsPgEncargo
            {
                Letra = l, Cat = c, Locales = loc, GenerosLocales = gen, GenSig = 1, Mano = RocolaOsPgPortadas.ManoSig, Paginas = paginas, Previa = null,
                Ocultos = ocultos, AlbumsDeXp = loc, Volcado = null, Urgente = true, SoloFaltan = false,
            };
        }

        // ================================================================= LO DE ANTES (solo para comparar; copiado tal cual de la base, 5-12-2026) ==========
        private static readonly List<string> pgpAniosAntes = new List<string>();

        private static List<RocolaOsPgArtista> RocolaOsPgLeeLetraAntes(RocolaOsPgCatalogo c, char letra)
        {
            List<RocolaOsPgArtista> l = new List<RocolaOsPgArtista>();
            int[] b;
            if (c == null || !c.Bloques.TryGetValue(letra, out b)) return l;
            byte[] d = c.Datos;
            int[] lim = new int[16];
            Dictionary<string, string> etiquetas = new Dictionary<string, string>(StringComparer.Ordinal);
            int pos = b[0], n = Math.Min(b[1], d.Length);
            RocolaOsPgArtista ar = null;
            while (pos < n)
            {
                int fin = Array.IndexOf(d, (byte)'\n', pos, n - pos);
                if (fin < 0) fin = n;
                int f = fin;
                if (f > pos && d[f - 1] == (byte)'\r') f--;
                if (f > pos + 1 && d[pos + 1] == (byte)'\t')
                {
                    int k = RocolaOsPgCampos(d, pos, f, lim);
                    if (d[pos] == (byte)'A')
                    {
                        string g = RocolaOsPgTexto(d, lim, 2, k), et;
                        if (!etiquetas.TryGetValue(g, out et)) { et = GenreLabel(g); etiquetas[g] = et; }
                        int fama; int.TryParse(RocolaOsPgTexto(d, lim, 3, k), NumberStyles.Integer, CultureInfo.InvariantCulture, out fama);
                        ar = new RocolaOsPgArtista { Nombre = RocolaOsPgTexto(d, lim, 1, k).Trim(), Genero = et, Fama = fama, IdSpotify = RocolaOsPgTexto(d, lim, 4, k).Trim() };
                        if (ar.Nombre.Length > 0) { ar.Marcas = RocolaOsPgExclusiones.MarcasArtista(ar.Nombre, et); l.Add(ar); } else ar = null;
                    }
                    else if (d[pos] == (byte)'D' && ar != null)
                    {
                        pgpAniosAntes.Add(RocolaOsPgTexto(d, lim, 2, k).Trim());   // (el ano, que se leia y se guardaba en cada disco)
                        RocolaOsPgDisco x = new RocolaOsPgDisco
                        {
                            Art = ar, Nombre = RocolaOsPgTexto(d, lim, 1, k).Trim(),
                            IdSpotify = RocolaOsPgTexto(d, lim, 3, k).Trim(), Mbid = RocolaOsPgTexto(d, lim, 4, k).Trim(), Portada = RocolaOsPgTexto(d, lim, 5, k).Trim() == "1",
                        };
                        if (x.Nombre.Length == 0) { pos = fin + 1; continue; }
                        if (!RocolaOsPgMbidValido(x.Mbid)) { x.Mbid = ""; x.Portada = false; }
                        x.Marcas = RocolaOsPgExclusiones.Junta(RocolaOsPgTexto(d, lim, 6, k), RocolaOsPgExclusiones.MarcasSinFiltro(x.Nombre));
                        x.Clave = x.Mbid.Length > 0 ? x.Mbid : x.IdSpotify.Length > 0 ? "sp-" + x.IdSpotify : "n-" + MotorBusqueda.Normaliza(ar.Nombre) + "|" + MotorBusqueda.Normaliza(x.Nombre);
                        ar.Discos.Add(x);
                    }
                }
                pos = fin + 1;
            }
            return l;
        }

        private static RocolaOsPgLetra RocolaOsPgArmaAntes(RocolaOsPgEncargo e, List<RocolaOsPgArtista> leida)
        {
            Stopwatch sw = Stopwatch.StartNew();
            // (4-12-2026, encargo P) LA QUE SE MIRA, SIN NINGUNA PORTADA DEL CATALOGO A LA MANO, NO LEE EL CATALOGO: no podria poner ni un disco del catalogo (sin su portada a
            // la mano no entran), asi que lo que se ve es lo mismo (tus discos y sus pastillas) sin leer la letra entera, mirar exclusiones ni parecidos. Cuando se queda
            // quieta, RocolaOsPgVecinasSiQuieta pide el armado entero (SoloFaltan) para darle al relleno lo que falta
            bool ligera = e.Urgente && !e.SoloFaltan && !RocolaOsPgPortadas.AlgunaALaMano(e.Cat, e.Letra);
            List<RocolaOsPgArtista> arts = ligera ? new List<RocolaOsPgArtista>() : leida;
            // tus artistas: su nombre (el primero en el orden de XP) y el genero que mas se repite entre tus discos de el (sin los que XP no sabe)
            Dictionary<string, string> nombreTuyo = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, Dictionary<string, int>> votos = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
            HashSet<string> tuyos = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < e.Locales.Count; i++)
            {
                Album a = e.Locales[i];
                // (27-11-2026) el PARECIDO: el artista principal y el disco sin su edicion (RocolaOs.ParedNombres.cs): «Bad» tuyo es «Bad (Deluxe)» de Spotify
                string k = RocolaOsPgNombres.ClaveArtista(a.Artist ?? "");
                if (!nombreTuyo.ContainsKey(k)) nombreTuyo[k] = a.Artist ?? "";
                tuyos.Add(k + "\n" + RocolaOsPgNombres.ClaveDisco(a.Name ?? ""));
                // (XP: una carpeta sin « - » es un disco sin nombre de ese artista; cuenta como el disco que se llama como el)
                if (string.IsNullOrEmpty(a.Name)) tuyos.Add(k + "\n" + k);
                string g = e.GenerosLocales[i];
                if (g == null) continue;
                Dictionary<string, int> v;
                if (!votos.TryGetValue(k, out v)) { v = new Dictionary<string, int>(StringComparer.Ordinal); votos[k] = v; }
                int n; v.TryGetValue(g, out n); v[g] = n + 1;
            }
            Dictionary<string, string> generoTuyo = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, Dictionary<string, int>> kv in votos)
            {
                string mejor = null; int mejorN = 0;
                foreach (KeyValuePair<string, int> g in kv.Value) if (g.Value > mejorN || (g.Value == mejorN && string.CompareOrdinal(g.Key, mejor) < 0)) { mejor = g.Key; mejorN = g.Value; }
                generoTuyo[kv.Key] = mejor;
            }
            // LO QUE ENTRA DEL CATALOGO: los primeros del archivo (del artista mas famoso al menos) hasta llenar las paginas de la letra (pared_paginas=) con los tuyos
            int tope = e.Paginas * PageSize;
            int quedan = Math.Max(0, tope - e.Locales.Count);
            List<RocolaOsPgEntrada> entran = new List<RocolaOsPgEntrada>(Math.Min(quedan, e.Cat.Discos));
            // (27-11-2026) lo que NO va: bandas sonoras, videojuegos... (el suyo o el de su artista) y los discos sin portada; y lo que todavia no tiene su
            // portada a la mano (RocolaOs.ParedPortadas.cs): estos esperan a que llegue y no gastan un sitio de las 500 paginas
            int excluidos = 0, sinMano = 0;
            List<string> faltan = new List<string>();
            foreach (RocolaOsPgArtista ar in arts)
            {
                if (quedan <= 0) break;
                if (e.Cancelado) return null;   // (4-12-2026, encargo P) ya no hace falta
                string k = RocolaOsPgNombres.ClaveArtista(ar.Nombre);
                if (k.Length == 0) continue;
                string suyo, gen;
                if (!nombreTuyo.TryGetValue(k, out suyo)) suyo = ar.Nombre;
                if (!generoTuyo.TryGetValue(k, out gen) || gen == null) gen = ar.Genero == "Otros" || string.IsNullOrEmpty(ar.Genero) ? null : ar.Genero;
                foreach (RocolaOsPgDisco d in ar.Discos)
                {
                    if (quedan <= 0) break;
                    if (d.Excluido) { excluidos++; continue; }
                    if (e.Ocultos.Contains(d.Clave) || tuyos.Contains(k + "\n" + d.ClaveParecida)   /* (30-11-2026, rendimiento) la clave se calcula una vez por disco */) continue;
                    // (revision 27-11-2026) los que ya se sabe que no tienen portada (404) o fallaron hace poco no van al relleno: antes los primeros 400
                    // del archivo, si eran 404, atascaban el relleno para siempre
                    if (!RocolaOsPgPortadas.ALaMano(d.Mbid)) { sinMano++; if (faltan.Count < RocolaOsPgFaltanMax && !RocolaOsPgPortadas.NoVale(d.Mbid)) faltan.Add(d.Mbid); continue; }
                    entran.Add(new RocolaOsPgEntrada { D = d, Artista = suyo, Pastilla = gen, N = entran.Count });
                    quedan--;
                }
            }
            // en el orden de XP (a igualdad, en el del archivo)
            entran.Sort(delegate (RocolaOsPgEntrada x, RocolaOsPgEntrada y)
            {
                int c = RocolaOsPgOrdenXp(x.Artista, x.D.Nombre, y.Artista, y.D.Nombre);
                return c != 0 ? c : x.N.CompareTo(y.N);
            });
            // INTERCALADOS con los tuyos (que ya vienen en el orden de XP): a igualdad, lo tuyo antes
            RocolaOsPgLetra r = new RocolaOsPgLetra { Letra = e.Letra, De = e.Cat, AlbumsDeXp = e.AlbumsDeXp, GenSig = e.GenSig, Mano = e.Mano, Paginas = e.Paginas, Ligera = ligera, SoloFaltan = e.SoloFaltan, Catalogo = new Dictionary<Album, RocolaOsPgDisco>(entran.Count) };
            // (revision) los discos del catalogo de la de antes, por su clave: el mismo objeto (sus canciones ya pedidas, su portada, la eleccion)
            Dictionary<string, Album> previos = null;
            if (e.Previa != null && e.Previa.Catalogo != null)
            {
                previos = new Dictionary<string, Album>(e.Previa.Catalogo.Count, StringComparer.Ordinal);
                foreach (KeyValuePair<Album, RocolaOsPgDisco> kv in e.Previa.Catalogo) previos[kv.Value.Clave] = kv.Key;
            }
            List<Album> lista = new List<Album>(e.Locales.Count + entran.Count);
            List<string> generos = new List<string>(lista.Capacity);
            Dictionary<Album, string> pastillas = new Dictionary<Album, string>(lista.Capacity);
            int il = 0, ic = 0;
            while (il < e.Locales.Count || ic < entran.Count)
            {
                bool tuyo;
                if (ic >= entran.Count) tuyo = true;
                else if (il >= e.Locales.Count) tuyo = false;
                else
                {
                    Album t = e.Locales[il]; RocolaOsPgEntrada c = entran[ic];
                    tuyo = RocolaOsPgOrdenXp(t.Artist, t.Name, c.Artista, c.D.Nombre) <= 0;
                }
                Album a; string g;
                if (tuyo) { a = e.Locales[il]; g = e.GenerosLocales[il]; il++; }
                else
                {
                    RocolaOsPgEntrada c = entran[ic++];
                    Album p0;
                    if (previos != null && previos.TryGetValue(c.D.Clave, out p0) && p0.Name == c.D.Nombre && p0.Artist == c.D.Art.Nombre && p0.Letter == e.Letra) a = p0;
                    else a = new Album { Folder = RocolaOsPgCarpeta + c.D.Clave, Name = c.D.Nombre, Artist = c.D.Art.Nombre, Letter = e.Letra };
                    r.Catalogo[a] = c.D;
                    g = c.Pastilla;
                }
                lista.Add(a); generos.Add(g);
                if (g != null) pastillas[a] = g;
            }
            r.Lista = lista; r.Generos = generos.ToArray(); r.Pastillas = pastillas;
            r.Locales = e.Locales.Count; r.DelCatalogo = entran.Count; r.Excluidos = excluidos; r.SinPortada = sinMano; r.Faltan = faltan; r.OcultosN = e.Ocultos.Count;
            r.Ms = sw.ElapsedMilliseconds;
            return r;
        }
    }
}
