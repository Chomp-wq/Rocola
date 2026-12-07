// EL CIELO VIVO DE ROCOLA OS, FIESTAS: LA GUIRNALDA PROPIA DE CADA FECHA (4-12-2026, encargo F de la 49; maqueta aprobada OBRA_49/maquetas/fiestas/).
// Hasta la 48 TODAS las fechas colgaban papel picado de colores (la Navidad parecia noche mexicana). Ahora el papel picado solo es de Independencia, Revolucion,
// Muertos, Posadas y tus fechas (RocolaOsFiestaAmbiente.PapelPicado); las demas cuelgan lo suyo de las mismas dos cuerdas en curva (la misma geometria, el mismo
// recogido con la lista de lo mas pedido, el mismo alfa y la misma calma): la Navidad una guirnalda de PINO con esferas, monos y foquitos de luz calida de la
// que cuelgan estrellas, esferas y copos; el resto banderines lisos, farolitos, corazones, banderitas, flores, notas... En la pared no hay guirnalda
// (arriba van los botones). Ningun cuadro reserva memoria.
using System;

namespace Rocola
{
    internal sealed partial class RocolaOsFiestaAmbiente
    {
        // el recogido de la guirnalda cuando la lista de lo mas pedido esta a la vista (1 = colgada, 0 = recogida arriba)
        private float VisGuirnalda(GpuPanel p)
        {
            float vis = 1f;
            if (escap) { bool vit, lista; float ficha; if (p.RocolaOsEscaparate(out vit, out lista, out ficha) && lista) vis = Suave(Math.Max(0f, Math.Min(1f, ficha))); }
            return vis;
        }
        private void Guirnalda(RocolaOsCieloFoto f, RocolaOsCieloEscena e, GpuPanel p)
        {
            if (lib < 0.02f) return;
            string k = null;
            foreach (RocolaOsFiesta x in f.Hoy.Fiestas) { k = x.Clave; break; }
            bool papel = RocolaOsCieloFiestas.HayPropias(f);
            foreach (RocolaOsFiesta x in f.Hoy.Fiestas)
                if (x.Clave == "independencia" || x.Clave == "revolucion" || x.Clave == "muertos" || x.Clave == "posadas") papel = true;
            if (papel || k == null) { PapelPicado(f, e, p); return; }
            float vis = VisGuirnalda(p); if (vis < 0.01f) return;
            int tipo;
            switch (k)
            {
                case "navidad": tipo = 1; break;
                case "candelaria": tipo = 3; break;
                case "amor": tipo = 4; break;
                case "bandera": tipo = 5; break;
                case "mujer": case "madres": case "guadalupana": case "primavera": tipo = 6; break;
                case "santa_cecilia": tipo = 7; break;
                default: tipo = 2; break;
            }
            uint[] col = RocolaOsCieloFiestas.Colores(f);
            if (col.Length == 0) col = RocolaOsCieloFiestas.Fiesta;
            colgCol = col;
            float pk = escap ? 1f : 0.84f, wk = W / 1024f;
            float pitch = (tipo == 1 ? 9f : 47f) * S * pk, sag = 46f * S * pk, bh = 54f * S * pk;
            if (k == "halloween")   // (5-12-2026) las telaranas en las dos esquinas de arriba, como la maqueta
            { float ra = kAlfa * Suave(lib) * vis * 0.8f, rr = 95f * S * pk; m.Telarana(0f, 0f, rr, 1f, ra); m.Telarana(W, 0f, rr, -1f, ra); }
            float y0 = -2f * S - (1f - vis) * (bh + sag + 14f * S);
            float a = kAlfa * Suave(lib) * vis;
            uint cuerda = RocolaOsFiestaMalla.Con(0xE8D8B8, 0.75f * a);
            for (int g = 0; g < 2; g++)
            {
                float xs = g == 0 ? -10f * wk : W * 0.5f, span = W * 0.5f + 10f * wk;
                int n = Math.Max(4, (int)(span / pitch));
                float xa = xs, ya = y0;
                for (int i = 0; i <= n; i++)
                {
                    float u = (i + 0.5f) / n; if (i == n) u = 1f;
                    float x = xs + span * u, ys = y0 + sag * 4f * u * (1f - u);
                    if (tipo != 1) m.Linea(xa, ya, x, ys, 1.5f * Math.Min(1.3f, S), cuerda);
                    xa = x; ya = ys;
                    if (i == n) break;
                    int id = g * 400 + i;
                    float al = a * Z(x, ys + bh * 0.5f, 8f * S); if (al < 0.01f) continue;
                    float sw = (float)Math.Sin(tm * 1.5 + id * 0.7) * 3.2f * S * Mueve;
                    if (tipo == 1) Pino(x, ys, id, al, S * pk, pitch);
                    else Colgado(tipo, k, col, x, ys, id, al, sw, S * pk);
                }
            }
        }

        // ---- la guirnalda de pino: un trozo de rama (agujas verdes), y de vez en cuando una esfera, un mono, un foquito o un colgante
        private static readonly uint[] verdesPino = { 0x0F5A30u, 0x167A3Cu, 0x1F9448u, 0x2AA854u };
        private static readonly uint[] bolasNav = { 0xE0262Eu, 0xFFC83Cu, 0xF4F4F4u, 0xE0262Eu };
        // (6-12-2026, la 53, B19) LO QUIETO DE CADA TRAMO SE GUARDA: las agujas, las esferas, el mono y el foquito de un tramo salen de su sitio (x, y), su numero, su alfa, la
        // escala y el paso, y nada mas (la malla de este pintor no se oscurece: Tono 1). Si en este cuadro son los mismos que en el anterior (lo normal con la guirnalda
        // colgada y quieta), sus vertices se copian tal cual en vez de volver a calcular senos, cosenos y colores; si algo cambio (entra, se recoge, la calma, una
        // zona de texto), se arman como antes y se guardan. Lo que se mueve (el brillo de los foquitos y lo que cuelga) se hace en cada cuadro, en el mismo orden:
        // la malla sale con los mismos vertices y en el mismo orden que armandola entera.
        private sealed class PinoTramo { internal float X, Y, Al, Q, Pitch, Tono; internal int Id = -1; internal Tarjeta.Vtx[] V = new Tarjeta.Vtx[0]; internal int N; }
        private readonly PinoTramo[] pinoTramos = new PinoTramo[1024];
        internal static long PinoCopiados, PinoArmados;   // (las pruebas y la medida)
        private bool pinoSinMemoria;   // (la prueba: armarlo todo como antes, para comparar)
        // (pruebas: ROCOLA_PRUEBA_PINO=1) en la rocola de verdad, cada tramo que se copia se arma tambien como antes y se comparan los vertices; la bitacora lo dice
        private static readonly bool pinoComprueba = Environment.GetEnvironmentVariable("ROCOLA_PRUEBA_PINO") == "1";
        internal static long PinoComprobados, PinoDistintos;
        private void PinoComprueba(PinoTramo tr, float x, float y, int id, float al, float q, float pitch)
        {
            int n0 = m.N;
            PinoQuieto(x, y, id, al, q, pitch);
            bool igual = m.N - n0 == tr.N;
            for (int i = 0; igual && i < tr.N; i++)
            {
                Tarjeta.Vtx a = m.V[n0 + i], b = tr.V[i];
                igual = a.X == b.X && a.Y == b.Y && a.Z == b.Z && a.Rhw == b.Rhw && a.Color == b.Color && a.U == b.U && a.V == b.V;
            }
            m.N = n0;
            PinoComprobados++; if (!igual) PinoDistintos++;
            if (PinoComprobados % 20000 == 1 || !igual) RocolaOs.Apunta("fiestas", "[pino] " + PinoComprobados + " tramos copiados comprobados contra armarlos de nuevo: " + PinoDistintos + " distintos");
        }
        private void Pino(float x, float y, int id, float al, float q, float pitch)
        {
            PinoTramo tr = !pinoSinMemoria && id >= 0 && id < pinoTramos.Length ? (pinoTramos[id] ?? (pinoTramos[id] = new PinoTramo())) : null;
            if (tr != null && tr.Id == id && tr.X == x && tr.Y == y && tr.Al == al && tr.Q == q && tr.Pitch == pitch && tr.Tono == m.Tono)
            {
                if (pinoComprueba) PinoComprueba(tr, x, y, id, al, q, pitch);
                m.Pega(tr.V, tr.N); PinoCopiados++;
            }
            else
            {
                int n0 = m.N;
                PinoQuieto(x, y, id, al, q, pitch);
                PinoArmados++;
                if (tr != null)
                {
                    int n = m.N - n0;
                    if (tr.V.Length < n) tr.V = new Tarjeta.Vtx[n];
                    Array.Copy(m.V, n0, tr.V, 0, n);
                    tr.N = n; tr.Id = id; tr.X = x; tr.Y = y; tr.Al = al; tr.Q = q; tr.Pitch = pitch; tr.Tono = m.Tono;
                }
            }
            int h = id % 40;
            if (h % 5 == 1)
            {
                uint c = Pal(RocolaOsFiestaMalla.PinoCol, id);
                float ti = 0.75f + 0.25f * (float)Math.Sin(tm * 2.2 + id);   // los foquitos calidos, medios, sin parpadeo duro
                Glow(x, y + 7f * q, 17f * q, c, 0.34f * ti * al * (0.4f + 0.6f * RocolaOsCielo.NocheCuadro));
            }
            // lo que cuelga: estrellas doradas, esferas y copos, cada ocho tramos, con su hilo
            if (h % 8 == 5)
            {
                float largo = (34f + 22f * Rnd(id, 50)) * q, sx = x + (float)Math.Sin(tm * 1.1 + id) * 2.5f * q * Mueve, sy = y + 4f * q + largo;
                float al2 = al * Z(sx, sy, 10f * q); if (al2 < 0.01f) return;
                m.Linea(x, y + 4f * q, sx, sy - 7f * q, 1.1f * q, RocolaOsFiestaMalla.Con(0xE8D8B8, 0.7f * al2));
                int t = (id / 8) % 3;
                if (t == 0) m.EstrellaOro(sx, sy, 9f * q, 0xFFC83C, al2);
                else if (t == 1) m.EsferaChica(sx, sy, 7f * q, Pal(bolasNav, id), al2);
                else m.Copo(sx, sy, 8f * q, (float)(tm % 65536.0) * 0.3f + id, RocolaOsFiestaMalla.Con(0xEAF4FF, 0.95f * al2));
            }
        }

        // (la prueba de la 53, --prueba-buscador-piezas) la guirnalda de pino de muchos cuadros con la memoria y sin ella (como antes): la malla y los brillos tienen
        // que salir IGUALES cuadro a cuadro (los mismos vertices, en el mismo orden). Los cuadros cambian el reloj (el vaiven y los foquitos) en todos y, de vez en
        // cuando, el alfa (entra, la calma), la caida (se recoge) o el tamano. Devuelve null si todo igual, o lo que fallo; 'copiados' cuantos tramos se copiaron.
        internal static string PruebaPino(int cuadros, out long copiados, out long armados)
        {
            RocolaOsFiestaAmbiente a = new RocolaOsFiestaAmbiente(), b = new RocolaOsFiestaAmbiente { pinoSinMemoria = true };
            long c0 = PinoCopiados, a0 = PinoArmados;
            string mal = null;
            for (int f = 0; f < cuadros && mal == null; f++)
            {
                float W = f < cuadros / 2 ? 1280f : 1024f, H = W == 1280f ? 1024f : 768f, S = Math.Max(0.8f, Math.Min(1.6f, H / 768f));
                float alfa = (f % 23 == 7) ? 0.6f + 0.01f * f % 0.3f : 0.92f;   // (de vez en cuando cambia el alfa)
                float y0 = -2f * S - ((f / 40) % 3 == 1 ? 0.25f * (f % 40) : 0f);   // (a ratos se recoge)
                foreach (RocolaOsFiestaAmbiente x in new[] { a, b })
                {
                    x.W = W; x.H = H; x.S = S; x.calma = (f / 50) % 2 == 0 ? 1f : 0.35f; x.yLim = H - 40f; x.nex = 0; x.tm = f * 0.0133;
                    x.m.Limpia(); x.gn = 0;
                    float pk = 0.84f, pitch = 9f * S * pk, sag = 46f * S * pk, wk = W / 1024f;
                    for (int g = 0; g < 2; g++)
                    {
                        float xs = g == 0 ? -10f * wk : W * 0.5f, span = W * 0.5f + 10f * wk;
                        int n = Math.Max(4, (int)(span / pitch));
                        for (int i = 0; i < n; i++)
                        {
                            float u = (i + 0.5f) / n, px = xs + span * u, ys = y0 + sag * 4f * u * (1f - u);
                            x.Pino(px, ys, g * 400 + i, alfa * x.Z(px, ys + 27f * S * pk, 8f * S), S * pk, pitch);
                        }
                    }
                }
                if (a.m.N != b.m.N) mal = "cuadro " + f + ": " + a.m.N + " vertices con la memoria y " + b.m.N + " sin ella";
                else for (int i = 0; i < a.m.N && mal == null; i++)
                    {
                        Tarjeta.Vtx p = a.m.V[i], q = b.m.V[i];
                        if (p.X != q.X || p.Y != q.Y || p.Z != q.Z || p.Rhw != q.Rhw || p.Color != q.Color || p.U != q.U || p.V != q.V) mal = "cuadro " + f + ": el vertice " + i + " es distinto";
                    }
                if (mal == null && a.gn != b.gn) mal = "cuadro " + f + ": " + a.gn + " brillos con la memoria y " + b.gn + " sin ella";
                for (int i = 0; i < a.gn && mal == null; i++)
                    if (a.gx[i] != b.gx[i] || a.gy[i] != b.gy[i] || a.gr[i] != b.gr[i] || a.gc[i] != b.gc[i]) mal = "cuadro " + f + ": el brillo " + i + " es distinto";
            }
            copiados = PinoCopiados - c0; armados = PinoArmados - a0;
            return mal;
        }

        // (la medida de la 53) lo que cuesta armar la guirnalda de pino de un cuadro a 1280x1024, quieta y colgada (lo normal), con la memoria y sin ella: el procesador
        // del hilo (CLOCK_THREAD_CPUTIME_ID) por cuadro, en ns, de 'cuadros' cuadros tras 20 de calentamiento
        internal static void MidePino(int cuadros, out double nsAntes, out double nsAhora)
        {
            nsAntes = nsAhora = 0;
            foreach (bool memoria in new[] { false, true, false, true })
            {
                RocolaOsFiestaAmbiente x = new RocolaOsFiestaAmbiente { pinoSinMemoria = !memoria };
                x.W = 1280f; x.H = 1024f; x.S = 1024f / 768f; x.calma = 1f; x.yLim = x.H - 40f; x.nex = 0;
                float pk = 0.84f, pitch = 9f * x.S * pk, sag = 46f * x.S * pk, wk = x.W / 1024f;
                long t = 0;
                for (int f = 0; f < cuadros + 20; f++)
                {
                    if (f == 20) t = RocolaOsPgMide.CpuNs();
                    x.tm = f * 0.0133; x.m.Limpia(); x.gn = 0;
                    for (int g = 0; g < 2; g++)
                    {
                        float xs = g == 0 ? -10f * wk : x.W * 0.5f, span = x.W * 0.5f + 10f * wk;
                        int n = Math.Max(4, (int)(span / pitch));
                        for (int i = 0; i < n; i++)
                        {
                            float u = (i + 0.5f) / n, px = xs + span * u, ys = -2f * x.S + sag * 4f * u * (1f - u);
                            x.Pino(px, ys, g * 400 + i, 0.92f * x.Z(px, ys + 27f * x.S * pk, 8f * x.S), x.S * pk, pitch);
                        }
                    }
                }
                double ns = (RocolaOsPgMide.CpuNs() - t) / (double)cuadros;
                if (memoria) nsAhora = nsAhora == 0 ? ns : Math.Min(nsAhora, ns); else nsAntes = nsAntes == 0 ? ns : Math.Min(nsAntes, ns);
            }
        }

        // lo quieto de un tramo (los vertices que guarda Pino), en el orden de siempre
        private void PinoQuieto(float x, float y, int id, float al, float q, float pitch)
        {
            for (int j = 0; j < 3; j++)
            {
                float a = 1.57f + (Rnd(id, 10 + j) - 0.5f) * 2.3f, l = (13f + 7f * Rnd(id, 20 + j)) * q;
                m.Aguja(x + (Rnd(id, 30 + j) - 0.5f) * pitch, y - 1f * q, a, l, 2.0f * q, RocolaOsFiestaMalla.Con(Pal(verdesPino, id + j), 0.97f * al));
            }
            int h = id % 40;
            if (h == 3 || h == 13 || h == 24 || h == 33) m.EsferaChica(x, y + 5f * q, 5.2f * q, Pal(bolasNav, id / 7 + h), 0.97f * al);
            if (h == 8 || h == 28) m.Mono(x, y + 3f * q, 13f * q, 0xE0262E, al);
            if (h % 5 == 1) m.EsferaChica(x, y + 7f * q, 2.4f * q, Pal(RocolaOsFiestaMalla.PinoCol, id), al);   // el foquito (su brillo, en Pino: se mueve)
        }

        // ---- lo que cuelga de cada cuerda (un banderin o un objeto cada 47 px)
        private static readonly uint[] floresPrim = { 0xF4F4F4u, 0xFFE15Au, 0xFFA0C8u, 0xAA78E6u };
        private static readonly uint[] palHal = { 0xFF8C1Eu, 0x8C3CC8u, 0xA0FF3Cu };
        private void Colgado(int tipo, string k, uint[] col, float x, float ys, int id, float al, float sw, float q)
        {
            float bw = 44f * q, bh = 54f * q; uint c = Pal(col, id);
            switch (tipo)
            {
                case 2:
                    if (k == "halloween") c = Pal(palHal, id);
                    m.BanderinTri(x, ys, bw, bh * 0.9f, c, 0.96f * al, sw);
                    if ((id & 3) == 2) Pendiente(k, col, x, ys + bh * 0.9f * 0.4f, id, al, q);
                    break;
                case 3:
                    m.FarolitoL(x, ys + 22f * q, 13f * q, 17f * q, (id & 1) == 0 ? 0xD8202Eu : 0xFFF3DCu, 0.96f * al);
                    m.Linea(x, ys, x, ys + 5f * q, 1.1f * q, RocolaOsFiestaMalla.Con(0xD8D0B8, 0.8f * al));
                    Glow(x, ys + 22f * q, 30f * q, (id & 1) == 0 ? 0xFFB347u : 0xFFF3DCu, 0.3f * al * (0.4f + 0.6f * RocolaOsCielo.NocheCuadro));
                    break;
                case 4: m.CorazonL(x, ys + 18f * q, (22f + 8f * Rnd(id, 4)) * q, c, 0.96f * al); break;
                case 5: m.BanderitaCuerda(x, ys, 30f * q, 19f * q, 0x00A05A, 0xF4F4F4, 0xD8202E, 0.97f * al); break;
                case 6:
                    if (k == "primavera")
                    {
                        // (5-12-2026, la maqueta) flores blancas, amarillas, rosas y moradas, la jacaranda cada tercera y mariposas monarca de vez en cuando
                        if (id % 9 == 4) m.Mariposa(x, ys + 14f * q, 15f * q, 0.5f + 0.5f * (float)Math.Sin(tm * 6.0 + id), 0.97f * al);
                        else if (id % 3 == 0) { m.Jacaranda(x, ys + 12f * q, 13f * q, 0.96f * al); m.Hoja(x + 8f * q, ys + 6f * q, 7f * q, 0.7f, 0x3C9650, 0.9f * al); }
                        else { m.FlorPlana(x, ys + 12f * q, 12f * q, 5, Pal(floresPrim, id), (id & 1) == 0 ? 0xFFE066u : 0xFFFFFFu, (id % 5) * 0.6f, 0.96f * al); m.Hoja(x + 11f * q, ys + 6f * q, 7f * q, 0.5f, 0x3C9650, 0.9f * al); }
                    }
                    else if (k == "madres" || k == "guadalupana") { m.RosaPlana(x, ys + 12f * q, 12f * q, c, (id % 5) * 0.6f, 0.96f * al); m.Hoja(x + 11f * q, ys + 6f * q, 7f * q, 0.5f, 0x3C9650, 0.9f * al); }
                    else { m.FlorPlana(x, ys + 12f * q, 12f * q, 5, c, 0xFFE066, (id % 5) * 0.6f, 0.96f * al); m.Hoja(x + 11f * q, ys + 6f * q, 7f * q, 0.5f, 0x3C9650, 0.9f * al); }
                    break;
                case 7: if ((id & 1) == 0) m.Nota(x, ys + 34f * q, 30f * q, RocolaOsFiestaMalla.Con(c, 0.95f * al)); else m.NotaDoble(x, ys + 34f * q, 30f * q, RocolaOsFiestaMalla.Con(c, 0.95f * al)); break;
            }
        }
        // el colgante de cada fecha de banderines (cada cuatro): su cosa
        private void Pendiente(string k, uint[] col, float x, float y, int id, float al, float q)
        {
            float py = y + 40f * q; al *= Z(x, py, 10f * q); if (al < 0.01f) return;
            m.Linea(x, y, x, py - 8f * q, 1.1f * q, RocolaOsFiestaMalla.Con(0xD8D0B8, 0.75f * al));
            switch (k)
            {
                case "halloween": m.Arana(x, py, 11f * q, al); break;
                case "reyes": m.Corona(x, py, 20f * q, 15f * q, 0xFFC83C, 0.96f * al); break;
                case "maestro": m.Lapiz(x, py, 11f * q, 0xFFC83C, 0f, al); break;
                case "santa_cruz": m.CruzFlores(x, py, 24f * q, al); break;
                case "carnaval": m.Antifaz(x, py, 11f * q, Pal(col, id), al); break;
                case "anio_nuevo":
                    // (5-12-2026, la maqueta) estrellas doradas y globos plata y blancos
                    if (((id >> 2) & 1) == 0) m.EstrellaOro(x, py, 8f * q, 0xFFC83C, al);
                    else m.Globo(x, py, 16f * q, 21f * q, ((id >> 3) & 1) == 0 ? 0xD8DEE8u : 0xF4F4F4u, 0.96f * al, (float)(tm % 65536.0) * 1.3f + id, 0xFFFFFF);
                    break;
                default: m.Globo(x, py, 16f * q, 21f * q, Pal(col, id), 0.96f * al, (float)(tm % 65536.0) * 1.3f + id, 0xEFEFEF); break;
            }
        }

        // ---- lo que flota de las fechas nuevas y de la Navidad
        private void Flota(int clase, int n, int bas, bool sube)
        {
            for (int j = 0; j < n; j++)
            {
                int id = bas + j; float dur = (clase == 1 ? 12f : 26f) + Rnd(id, 1) * 10f, u = Frac(tm / dur + Rnd(id, 2));
                float r = (clase == 0 ? 11f : clase == 1 ? 12f : clase == 2 ? 15f : 13f) * S * (0.8f + 0.5f * Rnd(id, 4));
                float y = sube ? H + 2f * r - u * (H + 4f * r) : -2f * r + u * (H + 4f * r);
                float x = ((j + 0.3f + Rnd(id, 3) * 0.5f) / n) * W + (float)Math.Sin(tm * (clase == 1 ? 1.1 : 0.55) + id * 2.3) * 26f * S * Mueve;
                float al = Al(x, y, 36f * S) * Math.Min(1f, Math.Min(u * 8f, (1f - u) * 8f)); if (al < 0.01f) continue;
                float ph = (float)(tm % 65536.0);
                switch (clase)
                {
                    case 0: m.EstrellaOro(x, y, r, 0xFFC83C, 0.96f * al); Glow(x, y, r * 2.6f, 0xFFC83Cu, 0.4f * al * (0.4f + 0.6f * RocolaOsCielo.NocheCuadro)); break;
                    case 1: m.Murcielago(x, y, r * 1.3f, 0x2A1C3C, 0.97f * al, 0.5f + 0.5f * (float)Math.Sin(ph * 7f + id)); break;
                    case 2: m.Fantasma(x, y, r * 1.5f, 0.9f * al); break;
                    case 3: m.Lapiz(x, y, r, Pal(palOro, id), ph * 0.4f + id, 0.96f * al); break;
                    case 4: m.Manzana(x, y, r * 0.8f, 0.96f * al); break;
                    case 5: m.Cohete(x, y, r, Pal(palCruz, id), (float)Math.Sin(ph * 0.5 + id) * 0.3f, 0.96f * al); break;
                    case 6: m.Pluma(x, y, r * 1.3f, Pal(colgCol, id), ph * 0.5f + id, 0.96f * al); break;
                    case 7: m.Antifaz(x, y, r * 1.2f, Pal(colgCol, id), 0.96f * al); break;
                    default: m.Mariposa(x, y, r * 1.3f, 0.5f + 0.5f * (float)Math.Sin(ph * 6f + id), 0.97f * al); break;
                }
            }
        }
        private void EstrellasDoradas(int n, int bas) { Flota(0, n, bas, false); }
        private void Murcielagos(int n, int bas) { Flota(1, n, bas, true); }
        private void Fantasmas(int n, int bas) { Flota(2, n, bas, true); }
        private void Lapices(int n, int bas) { Flota(3, n, bas, false); }
        private void Manzanas(int n, int bas) { Flota(4, n, bas, false); }
        private void Cohetes(int n, int bas) { Flota(5, n, bas, true); }
        private void Plumas(int n, int bas) { Flota(6, n, bas, false); }
        private void Antifaces(int n, int bas) { Flota(7, n, bas, false); }
        private void Mariposas(int n, int bas) { Flota(8, n, bas, true); }
    }
}
