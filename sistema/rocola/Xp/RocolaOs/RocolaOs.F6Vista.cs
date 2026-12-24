// LAS FECHAS NUEVAS EN LA PANTALLA: que fecha toca, su hoja, el estado de cada cuadro para el motor (RocolaOsF6) y los tramos.
// LO QUE USAN LOS QUE ENGANCHAN (S/f60/ENGANCHE.md, «El contrato entre los dos que enganchan»). Quien pinte algo de las fechas hace SIEMPRE:
//   if (RocolaOsF6Vista.Va) { RocolaOsF6Vista.Abre(); RocolaOsF6.Viste(...) ...; RocolaOsF6Vista.Cierra(p); }
// con las medidas en PUNTOS DE CUENTAS (los de la pantalla / RocolaOsF6Vista.K). Cada Abre/Cierra es UN dibujo de la tarjeta.
//
// Con `fechas_nuevas` (de fabrica) SUSTITUYEN a los adornos de la 59: la fila del horizonte (FI2) y el ambiente (FI5 y FI6) se callan mientras las nuevas van o su
// hoja se esta abriendo (Calla); si la hoja no abre, la fecha no esta hecha o algo falla, vuelven los de la 59 y la rocola sigue. Se quedan siempre la aurora de
// la fecha, la fugaz, los mensajes, los fuegos y Las Doce. Todo en el hilo de la pantalla y sin pedir memoria por cuadro.
#if ROCOLA_GPU
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static partial class RocolaOsF6Vista
    {
        internal const string Clave = "fechas_nuevas";
        internal static bool Va;            // en ESTE cuadro se pintan las fechas nuevas (clave, fecha, hoja lista, sin fallas)
        internal static float K = 1f;       // pixeles por punto de cuentas (Width / 1280)
        internal static bool Calla;         // los adornos de la 59 no se pintan: van las nuevas, o su hoja se esta abriendo
        internal static bool Caida;         // algo lanzo: el resto de la sesion, los de la 59
        private const double EsperaMax = 10;   // segundos: si la hoja no esta en ese tiempo, mientras tanto los de la 59

        // ---------- LOS TRAMOS
        // empieza un tramo: lo que se junte desde aqui va en el siguiente Cierra
        internal static void Abre() { RocolaOsF6.Limpia(); if (PruebaFalla > 0) MiraFalla(); }
        // (pruebas) ROCOLA_F6_FALLA=N[:S]: a los S segundos de puestas (10) lanza al abrir el tramo N del cuadro, o al prepararlo si N es 99
        private static int PruebaFalla = -1, abiertos; private static double fallaA = 10, puestaA = -1;
        private static void LeeFalla()
        {
            string[] q = (Environment.GetEnvironmentVariable("ROCOLA_F6_FALLA") ?? "").Split(':');
            int.TryParse(q[0], out PruebaFalla); if (q.Length > 1) double.TryParse(q[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out fallaA);
        }
        private static void MiraFalla()
        {
            if (puestaA >= 0 && escena.Ms / 1000.0 - puestaA > fallaA && ++abiertos == PruebaFalla) throw new InvalidOperationException("falla de prueba en el tramo " + PruebaFalla);
        }
        // manda lo juntado en UN dibujo. alfa multiplica todo el tramo; corteAbajo = no pintar debajo de esa y (en pixeles)
        internal static void Cierra(GpuPanel p, float alfa = 1f, float corteAbajo = float.MaxValue)
        {
            int nV = RocolaOsF6.nV, nI = RocolaOsF6.nI; GpuStarfield st = p.RocolaOsEstrellas;
            if (!Va || nI == 0 || st == null || !(alfa * salida > .004f)) { RocolaOsF6.Limpia(); return; }
            RocolaOsF6Vtx[] v = RocolaOsF6.V; alfa = Math.Min(1f, alfa * salida);
            // a puntos de la pantalla (menos medio: asi los pide el sombreador), los colores en el orden de la rocola (B, G, R, A) y la transparencia del tramo
            float k = K; uint m = (uint)(alfa * 256f + .5f);
            for (int i = 0; i < nV; i++)
            {
                ref RocolaOsF6Vtx q = ref v[i]; q.X = q.X * k - .5f; q.Y = q.Y * k - .5f;
                uint c = q.C, rb = c & 0x00FF00FFu, ga = (c >> 8) & 0x00FF00FFu;
                if (m < 256) { rb = (rb * m >> 8) & 0x00FF00FFu; ga = (ga * m >> 8) & 0x00FF00FFu; }
                q.C = rb >> 16 | rb << 16 | ga << 8;
            }
            nI = Poda(v, RocolaOsF6.I, nI);
            st.RocolaOsF6(RocolaOsF6Carga.Textura, v, nV, RocolaOsF6.I, nI, corteAbajo >= escena.Alto ? int.MaxValue : (int)Math.Ceiling(corteAbajo));
            if (nV > MaxV) MaxV = nV; Tramos++; VerticesCuadro += nV;
            RocolaOsF6.Limpia();
        }
        // lo que cae entero fuera de la pantalla, o entero debajo del panel de la guia (que es casi opaco), no se manda
        private static bool bajoGuia;
        private static int Poda(RocolaOsF6Vtx[] v, ushort[] idx, int nI)
        {
            float w = escena.Ancho, h = escena.Alto, gx0 = 1, gy0 = 1, gx1 = 0, gy1 = 0; int n = 0;
            RocolaOsGuiaTarjeta g = RocolaOsFv3.Guia;
            if (bajoGuia && g != null && g.Has && g.Env > .999f) { gx0 = g.Px + 8 * g.S; gy0 = g.Py + 8 * g.S; gx1 = g.Px + (RocolaOsGuia.PW - 8) * g.S; gy1 = g.Py + (RocolaOsGuia.PH - 8) * g.S; }
            for (int i = 0; i + 2 < nI; i += 3)
            {
                ref RocolaOsF6Vtx p = ref v[idx[i]]; ref RocolaOsF6Vtx q = ref v[idx[i + 1]]; ref RocolaOsF6Vtx r = ref v[idx[i + 2]];
                float x0 = Math.Min(p.X, Math.Min(q.X, r.X)), x1 = Math.Max(p.X, Math.Max(q.X, r.X)), y0 = Math.Min(p.Y, Math.Min(q.Y, r.Y)), y1 = Math.Max(p.Y, Math.Max(q.Y, r.Y));
                if (x1 < 0 || y1 < 0 || x0 > w || y0 > h || x0 >= gx0 && x1 <= gx1 && y0 >= gy0 && y1 <= gy1) continue;
                if (n != i) { idx[n] = idx[i]; idx[n + 1] = idx[i + 1]; idx[n + 2] = idx[i + 2]; }
                n += 3;
            }
            return n;
        }
        // algo lanzo dentro de un tramo: se apunta UNA vez y las fechas nuevas se apagan toda la sesion (vuelven los adornos de la 59)
        internal static void Falla(string donde, Exception ex)
        {
            Va = false; Calla = false;
            if (Caida) return;
            Caida = true; RocolaOs.Falla("fechas nuevas", donde + " (se apagan en esta sesion: salen los adornos de antes)", ex);
        }
        internal static int MaxV, Tramos, VerticesCuadro, VerticesAntes;   // (vivo.txt y pruebas)

        // ---------- QUE FECHA TOCA
        // UNA sola hoja. Del 24 al 25-12 y en las Posadas gana la fiesta; los demas dias, la del dueno (cumpleanos, aniversario o una fiesta suya: la hoja «cumple»);
        // luego la de fecha fija sobre el Carnaval; luego la primera. null: ninguna. Los colores, los mensajes y los fuegos siguen saliendo de todas
        internal static string Escoge(RocolaOsFiesta[] fiestas, bool propias, DateTime dia)
        {
            string primera = null; bool dueno = propias, grande = dia.Month == 12 && (dia.Day == 24 || dia.Day == 25);
            for (int i = 0; i < fiestas.Length; i++)
            {
                string c = fiestas[i].Clave;
                if (c == "propia") { dueno = true; continue; }
                if (c == "posadas") grande = true;
                if (primera == null || primera == "carnaval") primera = c;
            }
            return primera != null && (grande || !dueno) ? primera : dueno ? "cumple" : null;
        }
        private static RocolaOsCalendarioHoy hoyVisto; private static bool propiasVistas, siVisto; private static string toca;
        private static string Toca(RocolaOsCieloFoto f)
        {
            bool si = f.FechasNuevas, pr = f.FI6 && f.Hoy.Propias.Length > 0;
            if (ReferenceEquals(f.Hoy, hoyVisto) && pr == propiasVistas && si == siVisto) return toca;
            hoyVisto = f.Hoy; propiasVistas = pr; siVisto = si;
            string c = si ? Escoge(f.Hoy.Fiestas, pr, f.Local) : null;
            if (c != null) { RocolaOsF6Fecha x = RocolaOsF6Fechas.Nueva(c); if (x == null || !x.Hecha) { RocolaOs.Apunta("cielo", "fechas nuevas: la de hoy (" + c + ") no tiene: van los adornos de antes"); c = null; } }
            return toca = c;
        }

        // ---------- EL CUADRO (antes de abrirlo: aqui se sube la hoja y se le da el estado al motor)
        private static RocolaOsCieloEscena escena;
        private static float salida = 1f;                                   // la fecha que se va: de 1 a 0 antes de cambiar
        private static double esperaDesde = -1;
        private static readonly RocolaOsNebulosasMusica musica = new RocolaOsNebulosasMusica();
        private static readonly float[] bandasF = new float[8]; private static readonly double[] bandas = new double[8];
        internal static void Prepara(GpuPanel p)
        {
            Va = false; VerticesAntes = VerticesCuadro; VerticesCuadro = 0; Tramos = 0; if (PruebaFalla < 0) LeeFalla();
            if (Caida) { Calla = false; RocolaOsF6Carga.Paso(null); return; }
            try { Cuadro(p); } catch (Exception ex) { Falla("preparar el cuadro", ex); }
        }
        private static void Cuadro(GpuPanel p)
        {
            RocolaOsCieloFoto f = RocolaOsCielo.Foto; escena = RocolaOsCielo.Escena; GpuStarfield st = p.RocolaOsEstrellas;
            if (f == null || st == null || !st.Ok) { Calla = false; return; }
            double s = escena.Ms / 1000.0, dt = escena.Dt; string quiere = Toca(f);
            if (quiere == null) RocolaOsF6Carga.Rota = null; else if (quiere == RocolaOsF6Carga.Rota) quiere = null;     // (apagar y prender la vuelve a probar)
            // LA QUE SE VA (otra fecha ya lista, o ya no toca ninguna) se apaga en menos de medio segundo; la nueva entra sola (el motor la sube en 0,9 s)
            bool seVa = RocolaOsF6Carga.Puesta != null && (quiere == null || RocolaOsF6Carga.Pendiente);
            salida = seVa ? (escena.Modo == 0 ? 0f : salida - (float)(dt / .45)) : RocolaOsF6Carga.Pendiente ? 0f : Math.Min(1f, salida + (float)(dt / .45));
            RocolaOsF6Carga.Paso(quiere == null && salida > 0f ? RocolaOsF6Carga.Puesta : quiere);
            if (quiere == null && RocolaOsF6Carga.Puesta == null) { Calla = false; esperaDesde = -1; salida = 1f; if (RocolaOsF6.Fecha != null) RocolaOsF6.PonFecha(null, null); return; }
            if (salida <= 0f && RocolaOsF6Carga.Pendiente) { RocolaOsF6Fecha x; RocolaOsF6Hoja h; RocolaOsF6Carga.Cambia(out x, out h); RocolaOsF6.PonFecha(x, h); RocolaOsF6.Olvida(); salida = 1f; }
            bool puesta = RocolaOsF6Carga.Puesta != null && RocolaOsF6.Listo;
            // mientras se abre, ni las nuevas ni las viejas (saldrian un instante y se irian); si no abre o tarda, las viejas
            if (puesta || !RocolaOsF6Carga.Trabaja) esperaDesde = -1; else if (esperaDesde < 0) esperaDesde = s;
            Calla = puesta || RocolaOsF6Carga.Trabaja && s - esperaDesde < EsperaMax;
            if (!puesta || escena.Modo == 0 || escena.Ancho < 64 || escena.Alto < 64 || escena.Horizonte < 40f || escena.Horizonte > escena.Alto - 10f) return;
            K = escena.Ancho / 1280f; RocolaOsF6.lisDe = 100; RocolaOsF6.lisA = 1210; RocolaOsF6.lisAlza = 16;   // (GeometriaTop, AtraccionGpu.cs)
            RocolaOsF6Estado o = new RocolaOsF6Estado(); Llena(p, f, s, dt, ref o);
            RocolaOsF6.Cuadro(s, o, bandas);
            Form1 r = RocolaOs.LaRocola; if (r != null) r.RocolaOsF6Mira(s);          // los sucesos: despues de Cuadro (su hora es la de este cuadro) y antes de pintar
            Va = true;
            if (PruebaFalla > 0) { if (puestaA < 0) puestaA = s; abiertos = PruebaFalla == 99 ? 98 : 0; if (PruebaFalla == 99) MiraFalla(); }
        }

        // el estado de este cuadro, en puntos de cuentas
        private static void Llena(GpuPanel p, RocolaOsCieloFoto f, double s, double dt, ref RocolaOsF6Estado o)
        {
            Form1 r = RocolaOs.LaRocola; float k = K;
            // que pantalla: la ayuda y el menu rojo son la pared con su velo encima (nada se quita)
            int m = escena.Modo; o.modo = m == 4 ? RocolaOsF6.atraccion : m == 3 ? RocolaOsF6.disco : m == 2 ? RocolaOsF6.buscador : escena.Reposo > .5f ? RocolaOsF6.extendido : RocolaOsF6.normal;
            o.hora = f.Local.TimeOfDay.TotalHours; o.alto = escena.Alto / k; o.k = k; o.y0 = escena.Horizonte / k; o.ca = escena.Calma; o.reposo = m == 1 ? escena.Reposo : 0;
            float raya1, raya2, px, py, pl; p.RocolaOsF6Medidas(escena.Horizonte - escena.EstadoArriba, out raya1, out raya2, out px, out py, out pl); o.rayaPared = raya1 / k; o.rayaSuena = raya2 / k;
            float lista = m == 4 && r != null ? r.RocolaOsAtrLista() : 0f; Lugares(m, lista, px, py, pl, raya1, ref o);
            o.suena = r != null && r.RocolaOsFiestaSuena(); o.lista = lista > .5f; o.quieta = m == 4 && !o.lista && r != null && r.RocolaOsF6Quieta();
            // la luz: la del cielo nuevo; con el estilo «Anterior», la noche de XP y el clima suavizado
            if (RocolaOsCn.Va && RocolaOsCn.Luz.Hay)
            {
                ref RocolaOsCnLuz z = ref RocolaOsCn.Luz; o.ambR = z.Ar; o.ambG = z.Ag; o.ambB = z.Ab; o.noche = z.Noche; o.ta = z.Tapado; o.ll = z.Lluvia; o.dia = z.Dia; o.viento = Math.Max(-.6, Math.Min(4.0, z.Viento) - .6);
            }
            else
            {
                RocolaOsCieloClimaVista.Actualiza();
                o.ambR = .4; o.ambG = .45; o.ambB = .6; o.noche = RocolaOsCielo.NocheCuadro; o.dia = 1 - o.noche; o.ta = RocolaOsCieloClimaVista.Gris; o.ll = RocolaOsCieloClimaVista.Lluvia; o.viento = Math.Max(0, RocolaOsCieloClimaVista.VientoK - 1);
            }
            moja = o.ll > .02 || RocolaOsCieloClimaVista.Lluvia > .02f || RocolaOsCieloClimaVista.Niebla > .02f;
            // la musica: las ocho bandas de la aurora y el golpe del bajo (su propio maximo: con poco volumen se mueve igual). Sin musica, el respiro de la maqueta
            float reposo; bool hay = p.RocolaOsNebAudio(bandasF, out reposo); musica.Paso(bandasF, hay, reposo, dt);
            double w = musica.W; o.golpe = musica.Golpe * w;
            for (int i = 0; i < 8; i++) { double q = .3 + .1 * Math.Sin(s * (.5 + i * .2) + i * 2), b = hay ? bandasF[i] : 0; bandas[i] = q + ((b > 0 ? Math.Min(1, b) : 0) - q) * w; }
            // el disco elegido de la pared: donde se pinto el marco en el cuadro de antes (un cuadro de atraso no se ve)
            float x0, y0, x1, y1;
            if (m == 1 && p.RocolaOsF6Marco(out x0, out y0, out x1, out y1)) { o.hayElegida = true; o.elegidaX = (x0 + x1) / 2 / k; o.elegidaY = (y0 + y1) / 2 / k; o.elegidaL = 200; }
        }

        // donde esta la portada de esta pantalla y donde hay textos (lo que flota se apaga ahi). Son las cajas de verdad: el alto de la pantalla cambia el reparto
        private static readonly double[] zonas = new double[4 * 5]; private static int nZonas;
        private static void Lugares(int m, float lista, float px, float py, float pl, float raya, ref RocolaOsF6Estado o)
        {
            float k = K, w = escena.Ancho, h = escena.Alto; nZonas = 0;
            if (m == 4)
            {
                System.Drawing.RectangleF c = Form1.CuboEscaparate((int)w, (int)h); float x = c.X + c.Width / 2, y = c.Y + c.Height / 2;
                o.hayPortada = true; o.portadaX = x / k; o.portadaY = y / k; o.portadaL = c.Width * .9217f / k;      // (de frente, la cara del cubo mide eso: «Rocola mas viva»)
                Zona(c.Right + w * .06f - 26 * k, c.Y + 89 * k, w * .986f, c.Bottom + 23 * k, 1 - lista);             // la ficha y el aviso
                Zona(x - 236 * k, y - 235 * k, x + 236 * k, y + 281 * k, .6f * (1 - lista));                          // el cubo y su reflejo
                if (lista > 0f)
                {   // «Lo mas pedido» y el cubo, que se va a su esquina
                    System.Drawing.RectangleF q = Form1.CuboEsquina((int)w, (int)h);
                    Zona(w * .0625f, h * .0977f, w * .9336f, h * .9033f, lista); Zona(q.X - 10 * k, q.Y - 10 * k, q.Right + 10 * k, q.Bottom + 10 * k, lista);
                }
            }
            else if (m == 1 && escena.Reposo > .5f)
            {
                o.hayPortada = pl > 8; o.portadaX = (px + pl / 2) / k; o.portadaY = (py + pl / 2) / k; o.portadaL = pl * .868f / k;
                Zona(205 * k, h * .082f, 1275 * k, h * .535f, .88f);                                                  // la letra de la cancion
            }
            else { Zona(0, 0, w, h * .135f, 1); Zona(0, raya - 109 * k, w, raya + 19 * k, .7f); }                     // los botones y las letras; los titulos de la ultima fila
            o.zonas = zonas; o.nZonas = nZonas;
        }
        private static void Zona(float x0, float y0, float x1, float y1, float peso)
        { if (peso <= .004f) return; int i = nZonas++ * 5; zonas[i] = x0 / K; zonas[i + 1] = y0 / K; zonas[i + 2] = x1 / K; zonas[i + 3] = y1 / K; zonas[i + 4] = peso; }

        // ---------- D1, lo de atras: lo que flota, la fila del piso y la guirnalda, detras de la estrella y de las portadas
        // (de una pantalla a otra pinta las dos, una yendose y otra entrando: lo hace el motor; en el disco y en el buscador no hay nada atras)
        internal static void Fondo(GpuPanel p)
        {
            try { Abre(); RocolaOsF6.Tras(); topLleno = RocolaOsF6.lis > 0 && (topLleno || p.RocolaOsF6TopLleno); if (topLleno) ApagaElPiso(); if (moja) LucesDelPiso(); int v0 = RocolaOsF6.nV; RocolaOsF6.Arriba(); SubeConLaLista(v0); bajoGuia = true; Cierra(p); }
            catch (Exception ex) { Falla("lo de atras", ex); }
            finally { bajoGuia = false; }
        }

        // con «Lo mas pedido» la guirnalda se sube: su titulo empieza en 113 (en la maqueta, en 158) y las esferas quedaban detras de las letras
        private static void SubeConLaLista(int desde)
        {
            if (RocolaOsF6.lis <= 0) return;
            float q = (float)RocolaOsF6.lis, sube = 46f * q * q * (3f - 2f * q); RocolaOsF6Vtx[] v = RocolaOsF6.V;
            for (int i = desde; i < RocolaOsF6.nV; i++) v[i].Y -= sube;
        }

        // y con sus cinco renglones, el ultimo queda encima de la fila del piso (en la maqueta acaba arriba): entre x = 98 y 1190 la fila y el suelo se apagan casi por
        // completo, para que se lea; los de las dos puntas se quedan. (El color de cada vertice ya va multiplicado por su transparencia: apagar es bajar los cuatro)
        private static bool topLleno;          // (hasta que acaba de irse la lista)
        private static void ApagaElPiso()
        {
            float q = (float)RocolaOsF6.lis, baja = .88f * q * q * (3f - 2f * q), arriba = (float)RocolaOsF6.y0 - 125f; RocolaOsF6Vtx[] v = RocolaOsF6.V;
            for (int i = 0; i < RocolaOsF6.nV; i++)
            {
                if (v[i].Y < arriba) continue;
                float x = v[i].X, s = Math.Min(Math.Min(1f, (x - 98f) / 24f), (1190f - x) / 20f); if (s <= 0f) continue;
                uint f = (uint)((1f - baja * s) * 256f), c = v[i].C;
                v[i].C = ((c & 0xFF00FFu) * f >> 8 & 0xFF00FFu) | ((c >> 8 & 0xFF00FFu) * f & 0xFF00FF00u);
            }
        }

        // las luces de la fila, para el piso mojado y los halos de la neblina (las que FI2 le daba al clima): se leen de los propios vertices, los que llevan el
        // brillo redondo de la hoja (4 puntos el chico y 8 el recortado, el primero en su orilla izquierda). Solo si llueve o hay neblina
        private const int MaxLuces = 40;
        private static readonly float[] lx = new float[MaxLuces], ly = new float[MaxLuces], lr = new float[MaxLuces]; private static readonly uint[] lc = new uint[MaxLuces];
        private static bool moja;
        private static void LucesDelPiso()
        {
            RocolaOsF6Hoja h = RocolaOsF6.Hoja; RocolaOsF6Vtx[] v = RocolaOsF6.V; int n = 0, nV = RocolaOsF6.nV;
            float u0 = (float)(h.BrilloX / h.Ancho), v0 = (float)(h.BrilloY / h.Alto), v1 = (float)((h.BrilloY + 64) / h.Alto), e = .25f / h.Ancho;
            for (int i = 0; i + 3 < nV && n < MaxLuces; i++)
            {
                if (Math.Abs(v[i].U - u0) > e || v[i].V < v0 - e || v[i].V > v1) continue;
                int u = Math.Abs(v[i].V - v0) <= e ? 3 : 6; if (i + u >= nV) break;
                float r = (v[i + u].X - v[i].X) / 2, y = (v[i].Y + v[i + 1].Y) / 2; uint c = v[i].C, R = c & 255, G = c >> 8 & 255, B = c >> 16 & 255, m = Math.Max(R, Math.Max(G, B));
                i += u; if (r < 2 || m < 31) continue;
                lx[n] = (v[i - u].X + r) * K; ly[n] = y * K; lr[n] = r * K; lc[n++] = m << 24 | (R * 255 / m) << 16 | (G * 255 / m) << 8 | (B * 255 / m);
            }
            if (n > 0) RocolaOsClimaLuces.PonFiesta(lx, ly, lr, lr, lc, n, escena.Ms);
        }

        private sealed class Pintor : RocolaOsCieloPintor
        {
            internal Pintor() { Quien = "las fechas nuevas"; Orden = RocolaOsCieloOrden.Fiestas + 10; }
            internal override void Prepara(GpuPanel p) { RocolaOsF6Vista.Prepara(p); }
            internal override void Pinta(GpuPanel p, int capa) { if (Va) Fondo(p); }
        }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsCielo.PonPintor(RocolaOsCieloCapa.ConLaLuna, new Pintor()); }

        internal static void Vivo(System.Text.StringBuilder sb)
        { sb.Append("fechas_nuevas=").Append(Va ? RocolaOsF6Carga.Puesta : Caida ? "caidas" : RocolaOsF6Carga.Rota != null ? "rota_" + RocolaOsF6Carga.Rota : "no").Append(" vertices ").Append(VerticesAntes).Append(" perdidos ").Append(RocolaOsF6.Perdidos).Append(" sucesos ").Append(RocolaOsF6.Veces(RocolaOsF6.moneda)).Append('/').Append(RocolaOsF6.Veces(RocolaOsF6.elige)).Append('/').Append(RocolaOsF6.Veces(RocolaOsF6.cambia)).Append('/').Append(RocolaOsF6.Veces(RocolaOsF6.mueve)).Append('\n'); }
    }

    internal sealed partial class GpuPanel
    {
        // donde queda la raya en la pared y con «ahora suena» abierto (sobra: cuanto baja la raya de la orilla de la franja), y la portada grande de «ahora suena»
        internal void RocolaOsF6Medidas(float sobra, out float pared, out float suena, out float x, out float y, out float lado)
        {
            float chica = uiBotH > 0 ? uiBotH : Height * .1f; bool hay = idleH > chica;
            pared = Height - chica + sobra; suena = (hay ? Height - idleH : Height * .681f) + sobra;
            System.Drawing.Rectangle c = hay ? IdleCoverRect(Width, idleH) : System.Drawing.Rectangle.Empty; x = c.X; y = StatusTopY + c.Y; lado = c.Width;
        }
        // el marco del disco elegido, donde quedo en el ultimo cuadro que se pinto
        internal bool RocolaOsF6Marco(out float x0, out float y0, out float x1, out float y1)
        { x0 = contourQuad[0].X + .5f; y0 = contourQuad[0].Y + .5f; x1 = contourQuad[2].X + .5f; y1 = contourQuad[2].Y + .5f; return ShowAlbum && x1 - x0 > 8f && y1 - y0 > 8f; }
    }
}
#endif
