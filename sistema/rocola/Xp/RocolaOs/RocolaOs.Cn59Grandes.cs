// LAS ESTRELLAS GRANDES Y MEDIANAS DEL CIELO NUEVO (la 59; el dueno: «faltan estrellas grandes como en la version anterior, que reaccionen con la
// musica y se noten mas»). Son las estrellas de verdad mas brillantes del catalogo, en su lugar, dibujadas ademas como estrellas grandes con destello
// en cruz (port de la maqueta, S/cielos/cielo.src.js, VE y FE). Las grandes crecen con el golpe de graves y las medianas chispean con la voz y los
// agudos; mientras alguien elige bajan al 35 % de brillo y no crecen con la musica. Van en un dibujo aparte (las finas siguen con su sombreador). El corte de magnitud
// se ajusta solo para que a la vista queden unas 30 grandes y 105 medianas en cualquier fecha y hora.
using System;

namespace Rocola
{
    internal static class RocolaOsCnGrandes
    {
        internal const string Clave = "cielo_nuevo_grandes";
        internal const float Limite = 5.8f;       // las candidatas del catalogo
        internal const int Grandes = 30, Medianas = 105;
        internal static bool Encendido = true;    // la clave, leida en el Latido

        // LAS CANDIDATAS (se arman una vez, con los datos del cielo): (rumbo, altura, magnitud, color) como las finas; donde hay varias juntas
        // (las Pleyades) solo entra la mas brillante; las del cinturon de Orion entran mas chicas (su rumbo lleva dos vueltas de mas)
        internal static float[] Arma(float[] estrellas, int catalogo)
        {
            var br = new System.Collections.Generic.List<int>();
            for (int i = 0; i < catalogo; i++) if (estrellas[i * 4 + 2] < Limite) br.Add(i);
            br.Sort((p, q) => { int c = estrellas[p * 4 + 2].CompareTo(estrellas[q * 4 + 2]); return c != 0 ? c : p - q; });
            var ya = new float[br.Count * 3]; var sale = new float[br.Count * 4]; int n = 0, m = 0;
            foreach (int i in br)
            {
                float ra = estrellas[i * 4], de = estrellas[i * 4 + 1], mag = estrellas[i * 4 + 2];
                float x = MathF.Cos(de) * MathF.Cos(ra), y = MathF.Cos(de) * MathF.Sin(ra), z = MathF.Sin(de);
                bool junta = false;
                for (int k = 0; k < n && !junta; k++) junta = ya[k * 3] * x + ya[k * 3 + 1] * y + ya[k * 3 + 2] * z > .99905f;
                if (junta) { if (mag >= 2.4f) continue; ra += 4 * MathF.PI; }
                else { ya[n * 3] = x; ya[n * 3 + 1] = y; ya[n * 3 + 2] = z; n++; }
                sale[m * 4] = ra; sale[m * 4 + 1] = de; sale[m * 4 + 2] = mag; sale[m * 4 + 3] = estrellas[i * 4 + 3]; m++;
            }
            Array.Resize(ref sale, m * 4);
            return sale;
        }

        // ------------------------------------------------------------ la musica (una vez por cuadro, sin memoria)
        internal static float Graves, Agudos;                 // lo que entra en el dibujo (ya con la calma y «cuanto es de la cancion»)
        internal static readonly float[] Genero = new float[4], Portada = new float[4];
        private static double golpe, medio, chispa, refAg = .15, w;

        // golpeGrave: el de la aurora y las nebulosas (0 a 1); b: las ocho bandas
        internal static void Musica(double golpeGrave, float[] b, bool hay, bool suena, uint genero, uint portada, double calma, double dt)
        {
            if (!(dt > 0)) dt = 0; else if (dt > .25) dt = .25;
            w += ((suena && hay ? 1 : 0) - w) * (1 - Math.Exp(-dt / .35));
            double g = hay ? golpeGrave : 0;
            // lo que sobresale de lo de hace un momento: un bajo sostenido no las deja grandes todo el rato
            medio += (g - medio) * (1 - Math.Exp(-dt / 1.2));
            double sube = Math.Max(0, Math.Min(1, (g - medio) * 2.5 + .2 * g));
            golpe = Math.Max(sube, golpe * Math.Exp(-dt * 4.5));        // sube de golpe, baja suave
            double ag = hay ? (Sana(b[5]) + Sana(b[6]) + Sana(b[7])) / 3 : 0;
            refAg = Math.Max(ag, .15 + (refAg - .15) * Math.Exp(-dt / 20));
            double an = Math.Min(1, ag / refAg);
            chispa += (an - chispa) * (1 - Math.Exp(-dt / (an > chispa ? .05 : .2)));
            double k = w * (calma >= 1 ? 1 : Math.Max(0, (calma - .35) / .65));   // calmadas del todo no crecen
            Graves = (float)(golpe * k); Agudos = (float)(chispa * k);
            Color(Genero, genero, (float)w); Color(Portada, portada, 1);
        }
        private static double Sana(float v) { return !(v > 0f) ? 0 : v > 1f ? 1 : v; }
        private static void Color(float[] d, uint argb, float cuanto)   // a todo su brillo (vivo() de la maqueta)
        {
            float r = (argb >> 16) & 255, g = (argb >> 8) & 255, b = argb & 255, k = 235f / Math.Max(1f, Math.Max(r, Math.Max(g, b)));
            d[0] = Math.Min(1, r * k / 255); d[1] = Math.Min(1, g * k / 255); d[2] = Math.Min(1, b * k / 255); d[3] = cuanto;
        }

        // ------------------------------------------------------------ cuantas quedan a la vista
        internal static float CorteG = 3.2f, CorteM = 4.5f;   // la magnitud de corte de ahora (con paso suave)
        private static float metaG = 3.2f, metaM = 4.5f;
        private static float[] vista = new float[0];
        private static readonly Comparison<float> DeMenosAMas = (p, q) => p.CompareTo(q);   // (la 60: Array.Sort sin comparacion crea una, 48 bytes, cada vez en NativeAOT)
        private static double espera;
        private static bool primera = true;
        internal static void Olvida() { primera = true; espera = 0; }

        // las magnitudes de las candidatas que caen en la pantalla, sobre el horizonte; cuantas son
        internal static int ALaVista(float[] e, float[] giro, float[] cam, float[] mags)
        {
            int n = 0;
            for (int i = 0; i < e.Length; i += 4)
            {
                float ra = e[i], de = e[i + 1];
                if (ra > 6.2832f && ra <= 12.566f) continue;
                float dx = MathF.Cos(de) * MathF.Cos(ra), dy = MathF.Cos(de) * MathF.Sin(ra), dz = MathF.Sin(de);
                float vy = giro[1] * dx + giro[4] * dy + giro[7] * dz;
                if (vy < .08f) continue;
                float vx = giro[0] * dx + giro[3] * dy + giro[6] * dz, vz = giro[2] * dx + giro[5] * dy + giro[8] * dz;
                float cz = vz * cam[3] + vy * cam[2];
                if (cz < .05f) continue;
                float qx = vx / cz / cam[0] + .5f, qy = (vy * cam[3] - vz * cam[2]) / cz / cam[1] + .5f;
                if (qx < .01f || qx > .99f || qy < 0f || qy > .99f) continue;
                mags[n++] = e[i + 2];
            }
            return n;
        }
        // cada segundo y medio se vuelve a contar; los cortes se mueven despacio
        internal static void Corte(float[] e, float[] giro, float[] cam, double dt)
        {
            if (vista.Length < e.Length / 4) vista = new float[e.Length / 4];
            espera -= dt;
            if (primera || espera <= 0)
            {
                espera = 1.5;
                int n = ALaVista(e, giro, cam, vista);
                if (n > 0)
                {
                    new Span<float>(vista, 0, n).Sort(DeMenosAMas);
                    metaG = n > Grandes ? vista[Grandes] : Limite;
                    metaM = n > Grandes + Medianas ? vista[Grandes + Medianas] : Limite;
                }
                if (primera) { CorteG = metaG; CorteM = metaM; primera = false; }
            }
            float k = (float)(1 - Math.Exp(-Math.Max(0, Math.Min(.25, dt)) / 3));
            CorteG += (metaG - CorteG) * k; CorteM += (metaM - CorteM) * k;
        }
    }
}
