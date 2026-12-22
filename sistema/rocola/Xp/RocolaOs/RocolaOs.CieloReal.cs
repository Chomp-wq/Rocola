// EL CIELO SIGUE AL CLIMA DE VERDAD (la 59, 22-12-2026; pedido del dueno: «El cielo debe ser completamente dinamico dependiendo el clima, o lo mas posible: cambiar la
// densidad de las nubes dependiendo los datos de la vida real, entre otras cosas»). Hasta la 58 el clima eran nueve tipos (despejado, poco nublado...) con numeros
// fijos cada uno: dos dias «nublados» distintos se veian igual y el cambio llegaba de golpe cada 15 minutos.
//
// AQUI ESTA LA PIEZA COMUN: UNA MUESTRA del cielo en valores CONTINUOS (que tan tapado esta por capas, que tan gruesa y crecida la nube, cuanta agua, bruma, viento y
// rafagas) y su version SUAVIZADA por cuadro, que es lo que leen las nubes, el sol, la luna, los colores y la lluvia. De donde salen los numeros: RocolaOsCieloMuestra.De (el
// clima de ahora) y, con la rama del clima, la serie de 15 en 15 minutos. Clave clima_real (de fabrica 1; funcion clima): en 0, lo de antes (nueve tipos).
// Sin red, sin disco y sin memoria nueva por cuadro.
using System;

namespace Rocola
{
    // LO QUE HAY EN EL CIELO en un momento (inmutable). Todo de 0 a 1 salvo lo que diga su unidad.
    internal sealed class RocolaOsCieloMuestra
    {
        internal float Bajas, Medias, Altas;   // que parte del cielo tapa cada capa: cumulos y estratos (hasta ~2 km), nube media (2 a 6 km) y cirros (mas de 6 km)
        internal float Total;                  // que parte del cielo esta tapada (no es la suma: se enciman)
        internal float Espesor;                // 0 nube blanca y delgada; 1 nube oscura y gruesa (lo que antes era «gris»)
        internal float Desarrollo;             // 0 nube plana; 1 torres que crecen (cumulonimbos: aire inestable o el aeropuerto dice TCU o CB)
        internal float LluviaMm, NieveMm;      // mm/h
        internal float Tormenta;               // 0 nada; 1 tormenta encima (truenos observados); en medio, posible o lejos
        internal float Bruma;                  // 0 aire limpio; 1 neblina cerrada (sale de la visibilidad y la humedad)
        internal float Viento, Rafaga;         // km/h (el que mueve las nubes; la rafaga, nunca menor que el viento)
        internal float Direccion = 270f;       // grados, de donde viene
        internal bool Sabida;                  // false: no se sabe el clima (el cielo de adorno)
        internal static readonly RocolaOsCieloMuestra SinSaber = new RocolaOsCieloMuestra { Bajas = 0.16f, Altas = 0.1f, Total = 0.22f, Viento = 4f, Rafaga = 4f };

        private static float U(float v) { return v > 0f ? (v < 1f ? v : 1f) : 0f; }   // (NaN: 0)
        // LA MUESTRA QUE SALE DEL CLIMA DE AHORA (total de nubes, tipo, mm/h, viento y visibilidad): sin las capas, se reparten por el tipo de clima
        internal static RocolaOsCieloMuestra De(RocolaOsClima c)
        {
            if (c == null || c.Tipo == RocolaOsClimaTipo.SinSaber) return SinSaber;
            RocolaOsCieloMuestra m = new RocolaOsCieloMuestra { Sabida = true, Viento = c.Viento, Rafaga = c.Viento, Direccion = c.Direccion, Total = U(c.Nubes) };
            float n = m.Total;
            switch (c.Tipo)
            {
                case RocolaOsClimaTipo.Despejado: m.Bajas = n * 0.7f; m.Altas = n * 0.4f; break;
                case RocolaOsClimaTipo.PocoNublado: m.Bajas = n * 0.8f; m.Altas = n * 0.35f; m.Espesor = 0.05f; break;
                case RocolaOsClimaTipo.Nublado: m.Bajas = n * 0.75f; m.Medias = n * 0.6f; m.Espesor = 0.40f; break;
                case RocolaOsClimaTipo.Neblina: m.Total = Math.Max(n, 0.35f); m.Bajas = 0.35f; m.Espesor = 0.30f; m.Bruma = RocolaOsCieloClimaVista.Niebla01(c.Visibilidad); break;
                case RocolaOsClimaTipo.Llovizna: m.Total = Math.Max(n, 0.85f); m.Bajas = m.Total; m.Medias = 0.6f; m.Espesor = 0.50f; m.LluviaMm = Math.Max(0.2f, c.Lluvia); m.Bruma = 0.30f; break;
                case RocolaOsClimaTipo.Lluvia: m.Total = Math.Max(n, 0.90f); m.Bajas = m.Total; m.Medias = 0.8f; m.Espesor = 0.65f; m.LluviaMm = Math.Max(0.8f, c.Lluvia); m.Bruma = 0.12f; break;
                case RocolaOsClimaTipo.Aguacero: m.Total = 1f; m.Bajas = 1f; m.Medias = 0.9f; m.Espesor = 0.80f; m.Desarrollo = 0.6f; m.LluviaMm = Math.Max(6f, c.Lluvia); m.Bruma = 0.10f; break;
                case RocolaOsClimaTipo.Tormenta: m.Total = 1f; m.Bajas = 1f; m.Medias = 1f; m.Espesor = 0.90f; m.Desarrollo = 1f; m.LluviaMm = Math.Max(4f, c.Lluvia); m.Tormenta = 1f; break;
                case RocolaOsClimaTipo.Nieve: m.Total = Math.Max(n, 0.85f); m.Bajas = m.Total; m.Medias = 0.7f; m.Espesor = 0.45f; m.NieveMm = Math.Max(0.5f, c.Lluvia); m.Bruma = 0.30f; break;
            }
            Forzada(m);
            return m;
        }
        // (pruebas) ROCOLA_CIELO_REAL = «bajas=0.4;medias=0;altas=0.2;espesor=0.1;desarrollo=0;lluvia=0;bruma=0;viento=12;rafaga=20;direccion=270»: encima de lo del clima
        private static readonly string forzada = Environment.GetEnvironmentVariable("ROCOLA_CIELO_REAL");
        private static void Forzada(RocolaOsCieloMuestra m)
        {
            if (string.IsNullOrEmpty(forzada)) return;
            bool total = false;
            foreach (string par in forzada.Split(';'))
            {
                int i = par.IndexOf('='); if (i < 0) continue;
                if (!float.TryParse(par.Substring(i + 1).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) continue;
                switch (par.Substring(0, i).Trim())
                {
                    case "bajas": m.Bajas = U(v); break; case "medias": m.Medias = U(v); break; case "altas": m.Altas = U(v); break;
                    case "total": m.Total = U(v); total = true; break; case "espesor": m.Espesor = U(v); break; case "desarrollo": m.Desarrollo = U(v); break;
                    case "lluvia": m.LluviaMm = v; break; case "nieve": m.NieveMm = v; break; case "tormenta": m.Tormenta = U(v); break; case "bruma": m.Bruma = U(v); break;
                    case "viento": m.Viento = v; break; case "rafaga": m.Rafaga = v; break; case "direccion": m.Direccion = v; break;
                }
            }
            if (!total) m.Total = U(1f - (1f - m.Bajas) * (1f - m.Medias) * (1f - 0.6f * m.Altas));
        }
    }

    // LO DE AHORA, SUAVIZADO (lo leen los pintores en el hilo de la pantalla). Actualiza se llama una vez por cuadro con lo que paso (s): la primera vez, y con «Ver como se
    // veria», en 1,5 s; el clima de verdad cambia despacio (en un minuto y medio), como afuera.
    internal static class RocolaOsCieloReal
    {
        internal const string Clave = "clima_real";
        internal static float Bajas, Medias, Altas, Total, Espesor, Desarrollo, LluviaMm, NieveMm, Tormenta, Bruma, Viento, Rafaga, Direccion = 270f;
        internal static bool Listo;
        private static float H(float v, float o, float k) { return v + (o - v) * k; }
        internal static void Actualiza(RocolaOsCieloFoto f, float dt)
        {
            if (f == null) return;
            RocolaOsCieloMuestra m = f.Real ?? RocolaOsCieloMuestra.SinSaber;
            double tau = !Listo ? 0 : (f.VerComo || f.Salto || (f.ClimaSabido && f.Clima.Forzado) ? 1.5 : 90.0);
            float k = tau <= 0 ? 1f : 1f - (float)Math.Exp(-dt / tau);
            Bajas = H(Bajas, m.Bajas, k); Medias = H(Medias, m.Medias, k); Altas = H(Altas, m.Altas, k); Total = H(Total, m.Total, k);
            Espesor = H(Espesor, m.Espesor, k); Desarrollo = H(Desarrollo, m.Desarrollo, k); LluviaMm = H(LluviaMm, m.LluviaMm, k); NieveMm = H(NieveMm, m.NieveMm, k);
            Tormenta = H(Tormenta, m.Tormenta, k); Bruma = H(Bruma, m.Bruma, k); Viento = H(Viento, m.Viento, k); Rafaga = H(Rafaga, m.Rafaga, k);
            // la direccion, por el camino corto (de 350 a 10 grados pasa por 0)
            float d = m.Direccion - Direccion; d -= 360f * (float)Math.Floor((d + 180f) / 360f);
            Direccion += d * k; Direccion -= 360f * (float)Math.Floor(Direccion / 360f);
            Listo = true;
        }
    }
}
