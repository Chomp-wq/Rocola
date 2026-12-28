// LA LETRA DE DIA (la 65, 28-12-2026; el dueno mando la foto: «todo el texto se ve casi igual de blanco, y hay que acercarse mucho para distinguir cuáles
// palabras se van iluminando»). De noche, lo que falta por cantar va a 0,42 y sobre el cielo negro se distingue solo. De dia no: el cielo claro pone lo que
// le falta al blanco (y ademas se subia a 0,62, y el renglon que sigue, a 1). Con luz de dia LO CANTADO SE VUELVE DORADO y lo que falta se queda blanco: se
// distingue por el color, de lejos y con el reflejo del sol en el vidrio. DE NOCHE NO CAMBIA NADA (K = 0: las mismas cuentas de antes, bit a bit).
// Clave `letra_dia` (de fabrica 1; en 0, como en la 64; la registra letra_cielo y vale al momento; Ctrl+F3 y celular: Pantalla, Más claro). El cambio tarda segundo y medio y va con holgura (entra con 0,35 de dia y sale con 0,25), para que
// al amanecer y al anochecer no se quede a medias ni vaya y venga.
using System;

namespace Rocola
{
    internal static class RocolaOsLetraDia
    {
        internal const string F = "letra_dia";
        internal const uint Oro = 0xFFB814;          // lo cantado, de dia
        internal const float Falta = 0.86f;          // lo que se ve lo que falta por cantar, de dia (blanco)
        internal const float Entra = 0.35f, Sale = 0.25f, CambioMs = 1500f;

        internal static float K;                     // 0: de noche (como siempre); 1: de dia
        private static bool deDia; private static double antes;

        // cuanto hay de dia en el cielo que se ve: el del cielo nuevo; con el «Anterior» (o sin cielo_nuevo_luz), la misma cuenta con la altura del sol, para que
        // cambie a la misma hora en los dos. Sin cielo dinamico, o con los colores del dia apagados (cielo_sol=0), el cielo es siempre el de la noche
        internal static float Luz()
        {
            if (RocolaOsCnLz.Va) return RocolaOsCnLz.Lim(RocolaOsCn.Luz.Dia);
            RocolaOsCieloFoto f = RocolaOsCielo.Va ? RocolaOsCielo.Foto : null;
            return f != null && (f.DN1 || RocolaOsCn.Va) ? DeSol(f.SolAlt) : 0f;
        }
        internal static float DeSol(double alto) { float u = RocolaOsCnLz.Lim((float)((alto + 7) / 16)); return u * u * (3f - 2f * u); }   // (la de RocolaOs.Cn59CalculoCuadro.cs: Su(-7, 9, gs))

        // una vez por cuadro; seVe: si la letra ya esta en pantalla (si no, se pone de una vez)
        internal static void Paso(double ms, bool seVe) { Paso(ms, seVe, RocolaOs.Activo && RocolaOs.AjusteSiNo(F), Luz()); }
        internal static void Paso(double ms, bool seVe, bool va, float dia)
        {
            deDia = va && dia >= (deDia ? Sale : Entra);
            float meta = deDia ? 1f : 0f, paso = (float)Math.Max(0.0, Math.Min(100.0, ms - antes)) / CambioMs;
            antes = ms;
            K = !seVe ? meta : K < meta ? Math.Min(meta, K + paso) : Math.Max(meta, K - paso);
        }

        // cob: cuanto se canto de ese punto (0 a 1); noche: lo que se veria de noche
        internal static float Alfa(float cob, float noche) { float d = Falta + (1f - Falta) * cob; return noche + (d - noche) * K; }
        internal static uint Color(float cob, uint tinte) { return Mezcla(tinte, Oro, cob * K); }
        // el verso que se canta entero (sin palabra por palabra): cuanto dorado lleva segun lo que le falta para llegar a su sitio (dv: 1 al empezar, 0 en su sitio)
        internal static float Llega(float dv) { return 1f - RocolaOsLetraModelo.Suave(Math.Min(1f, Math.Max(0f, dv))); }
        // los versos que siguen: de dia, sin el empujon que los dejaba igual de blancos que el que se canta (dv: su distancia; menor que 0, los que ya pasaron)
        internal static float Verso(float dv, float a) { float n = RocolaOsCnLz.Verso(a); return dv > 0f ? n + (a - n) * K : n; }
        private static uint Mezcla(uint a, uint b, float k)
        {
            uint r = 0;
            for (int s = 0; s < 24; s += 8) { float x = (a >> s) & 255, y = (b >> s) & 255; r |= (uint)(x + (y - x) * k + 0.5f) << s; }
            return r;
        }
    }

    internal sealed partial class GpuPanel
    {
        private bool letraDiaPal;   // se estan pintando las tiras del verso que se canta: al[] trae cuanto se canto, no la alfa
        // el color de un punto de una tira: el de siempre, o el de dia en el verso que se canta
        private uint LetraDiaCol(float y, float mult, float al)
        {
            if (!letraDiaPal) return LetraCol(y, mult * al);
            uint t = letraTinte; letraTinte = RocolaOsLetraDia.Color(al, t);
            uint c = LetraCol(y, mult * RocolaOsLetraDia.Alfa(al, MezclaNoche(al)));
            letraTinte = t; return c;
        }
    }
}
