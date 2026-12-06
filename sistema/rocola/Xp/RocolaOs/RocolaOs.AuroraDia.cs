// LA AURORA DE DIA (la 52; queja del dueno del 5-12-2026 con una foto de la 51 en el bar: «de dia la aurora boreal se ve muy tenue en el modo
// extendido»). La clave `aurora_dia` (0 a 4; rocola_os.txt; vale al momento) sube de dia lo que la regla 3 bajaba de mas. De fabrica 4 «Como de noche»
// (decision del dueno del 5-12-2026, tras ver las capturas); 0 = COMO HOY (la 51, bit a bit): las pruebas que comparan con la 51 o con XP escriben aurora_dia=0. De noche (NocheCuadro = 1) todas las opciones son la aurora de siempre.
//   0 como hoy: lineas y bruma a .15 de su luz de dia, y el relleno (CuerpoK 1,35) solo de noche
//   1 lineas y bruma a .45 de dia
//   2 lo de 1 y ademas el relleno sin atenuar de dia (CuerpoK entero todo el dia)
//   4 «de dia como de noche»: lineas y bruma a 1 de su luz y el relleno entero (la aurora de la noche a cualquier hora)
//   3 las lineas de abajo (junto a la raya) a .65 y bajan hacia .15 en la de arriba, que es la que mas se acerca a la letra; bruma a .45; relleno entero
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsAuroraDia
    {
        internal const string Clave = "aurora_dia";
        internal static readonly float[] LuzAbajo = { 0.15f, 0.45f, 0.45f, 0.65f, 1f }, LuzArriba = { 0.15f, 0.45f, 0.45f, 0.15f, 1f }, LuzBrumaDia = { 0.15f, 0.45f, 0.45f, 0.45f, 1f };
        internal static readonly bool[] CuerpoDia = { false, false, true, true, true };
        // el nivel que vale (lo lee el latido; 0 sin ROCOLA_OS o sin la clave: como hoy)
        internal static int Nivel;
        internal static int Forzado = -1;   // (pruebas)
        [ModuleInitializer]
#pragma warning disable CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-aurora-dia", Prueba); }
#pragma warning restore CA2255
        // `rocola-xp --prueba-aurora-dia`: las cuentas puras de la aurora de dia (sale con 0 si todo bien)
        private static int Prueba(string[] a)
        {
            int bien = 0, mal = 0; int guardado = Nivel;
            Action<string, bool> si = (d, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + d); if (ok) bien++; else mal++; };
            float[] ns = { 0f, 0.05f, 0.3f, 0.5f, 0.99f, 1f, -1f, 2f };
            Nivel = 0; bool igual = true;
            foreach (float n in ns) { float k = Math.Max(0f, Math.Min(1f, n)); igual &= Luz(n, false) == 0.15f + 0.85f * k && Luz(n, true) == 0.15f + 0.85f * k && LuzBruma(n) == 0.15f + 0.85f * k && PesoCuerpo(n) == k; }
            si("nivel 0 (de fabrica): la luz de las lineas, la bruma y el realce del cuerpo son EXACTOS los de la 51 con cualquier noche", igual);
            for (int nv = 0; nv <= 4; nv++) { Nivel = nv; si("nivel " + nv + ": de noche (1) todo vale 1 exacto", Luz(1f, false) == 1f && Luz(1f, true) == 1f && LuzBruma(1f) == 1f && PesoCuerpo(1f) == 1f); }
            for (int nv = 1; nv <= 4; nv++) { Nivel = nv; si("nivel " + nv + ": de dia las lineas valen mas que hoy (.15) y de dia el cuerpo " + (CuerpoDia[nv] ? "va entero" : "como hoy"), Luz(0f, false) > 0.15f && (CuerpoDia[nv] ? PesoCuerpo(0f) == 1f : PesoCuerpo(0f) == 0f)); }
            Nivel = 4; si("nivel 4: de dia lineas, bruma y cuerpo valen 1 como de noche", Luz(0f, false) == 1f && Luz(0f, true) == 1f && LuzBruma(0f) == 1f && PesoCuerpo(0f) == 1f);
            Nivel = 3; si("nivel 3: la linea de arriba queda a .15 de dia (junto a la letra) y la de abajo a .65", Luz(0f, true) == 0.15f && Luz(0f, false) == 0.65f);
            // la malla: con luzArriba = luz (o sin ella) los vertices son los mismos, uno por uno
            int puntos = AurCols0 + 1; float[] hs = new float[puntos], ni = new float[puntos], li = new float[puntos]; uint[] cp = new uint[puntos], cn = new uint[puntos];
            for (int i = 0; i < puntos; i++) { float fx = (float)i / AurCols0; hs[i] = 120f + 90f * (float)Math.Sin(fx * 7.0); ni[i] = .5f; li[i] = .7f; cp[i] = 0x00305FD0u; cn[i] = 0x0090FFC8u; }
            float[] e = { .9f, .8f, .7f, .6f, .5f, .4f, .3f, .2f };
            Tarjeta.Vtx[] v1 = new Tarjeta.Vtx[RocolaOsAuroraVibra.Lineas * 100 * 30], v2 = new Tarjeta.Vtx[v1.Length], v3 = new Tarjeta.Vtx[v1.Length];
            int n1 = GpuPanel.RocolaOsVibraArma(v1, hs, cp, cn, li, ni, 1024, 640, e, 1.5, 1f, 12, 0.15f);
            int n2 = GpuPanel.RocolaOsVibraArma(v2, hs, cp, cn, li, ni, 1024, 640, e, 1.5, 1f, 12, 0.15f, 400f, 1f, 0.15f);
            int n3 = GpuPanel.RocolaOsVibraArma(v3, hs, cp, cn, li, ni, 1024, 640, e, 1.5, 1f, 12, 0.15f, 400f, 1f, 0.9f);
            bool mismo = n1 == n2; for (int i = 0; mismo && i < n1; i++) mismo = v1[i].Color == v2[i].Color && v1[i].X == v2[i].X && v1[i].Y == v2[i].Y;
            si("la malla de las lineas con luzArriba igual a la luz sale igual vertice por vertice (" + n1 + ")", mismo);
            bool distinto = false; for (int i = 0; i < n3 && !distinto; i++) distinto = v3[i].Color != v1[i].Color;
            si("con luzArriba distinta (.9) la malla cambia de color", n3 == n1 && distinto);
            Nivel = guardado;
            Console.WriteLine("aurora de dia: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
        private const int AurCols0 = 144;
        // (pruebas) ROCOLA_AURORA_DIA_SECUENCIA="NIVEL:SEGUNDO,..." (segundos desde que arranco la rocola, de menor a mayor): el nivel cambia a media corrida
        private static readonly long inicio = Environment.TickCount64; private static string[] sec; private static bool secLeida;
        private static int Secuencia()
        {
            if (!secLeida) { secLeida = true; string e = Environment.GetEnvironmentVariable("ROCOLA_AURORA_DIA_SECUENCIA"); if (!string.IsNullOrEmpty(e)) sec = e.Split(','); }
            if (sec == null) return -1;
            double t = (Environment.TickCount64 - inicio) / 1000.0; int r = -1;
            foreach (string x in sec) { string[] q = x.Split(':'); int nv; double sg; if (q.Length == 2 && int.TryParse(q[0], out nv) && double.TryParse(q[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sg) && t >= sg && nv >= 0 && nv <= 4) r = nv; }
            return r;
        }
        // el nivel que guarda el archivo de ajustes (de fabrica 4; sin la clave declarada -una orden de pruebas sola-, tambien); lo que ensena el mando de Ctrl+F3
        internal static int NivelClave()
        {
            if (RocolaOs.ClaveDe(Clave) == null) return 4;
            int n = RocolaOs.AjusteEntero(Clave);
            return n < 0 || n > 4 ? 4 : n;
        }
        // el mando ensena cuatro de las cinco (la 2 no sale, pero la clave la acepta): su lugar y su valor
        internal static readonly int[] ValorDeLugar = { 0, 1, 3, 4 };
        internal static int LugarDeValor(int v) { return v <= 0 ? 0 : v <= 2 ? 1 : v == 3 ? 2 : 3; }
        internal static void Lee()
        {
            int n = 0;
            if (Forzado >= 0) n = Forzado;
            else if (Secuencia() >= 0) n = Secuencia();
            else if (RocolaOs.Activo) n = NivelClave();
            if (n == Nivel) return;
            Nivel = n;
            unchecked { RocolaOsCieloDia.FirmaAuroraExtra += 4099; }   // la malla se rehace con la luz nueva
        }
        private static float K(float noche) { return noche < 0f ? 0f : (noche > 1f ? 1f : noche); }
        // la luz de las lineas de la aurora G con la noche de este cuadro; 'arriba': la de la linea de mas arriba (sube hacia ella segun la altura)
        internal static float Luz(float noche, bool arriba)
        {
            float d = arriba ? LuzArriba[Nivel] : LuzAbajo[Nivel];
            return d + (1f - d) * K(noche);
        }
        internal static float LuzBruma(float noche) { float d = LuzBrumaDia[Nivel]; return d + (1f - d) * K(noche); }
        // cuanto del realce del relleno (CuerpoK) vale: de noche entero; de dia solo si la opcion lo pide
        internal static float PesoCuerpo(float noche) { return CuerpoDia[Nivel] ? 1f : K(noche); }
    }
}
