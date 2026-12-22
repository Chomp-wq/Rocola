// EL CIELO SIGUE AL CLIMA DE VERDAD (la 59, 22-12-2026; pedido del dueno: «El cielo debe ser completamente dinamico dependiendo el clima, o lo mas posible: cambiar la
// densidad de las nubes dependiendo los datos de la vida real, entre otras cosas»). Hasta la 58 el clima eran nueve tipos (despejado, poco nublado...) con numeros
// fijos cada uno: dos dias «nublados» distintos se veian igual y el cambio llegaba de golpe cada 15 minutos.
//
// AQUI ESTA LA PIEZA COMUN: UNA MUESTRA del cielo en valores CONTINUOS (que tan tapado esta por capas, que tan gruesa y crecida la nube, cuanta agua, bruma, viento y
// rafagas) y su version SUAVIZADA por cuadro, que es lo que leen las nubes, el sol, la luna, los colores y la lluvia. De donde salen los numeros: RocolaOsCieloMuestra.De (el
// clima de ahora) y, con la rama del clima, la serie de 15 en 15 minutos. Clave clima_real (de fabrica 1; funcion clima): en 0, lo de antes (nueve tipos).
// Sin red, sin disco y sin memoria nueva por cuadro.
using System;
using System.Globalization;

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
        internal static RocolaOsCieloMuestra De(RocolaOsClima c) { return De(c, DateTime.UtcNow); }
        // utc: el momento de la serie de 15 en 15 y la edad de lo observado (RocolaOs.CieloSerie.cs); una muestra de «Ver como se veria» es la que es
        internal static RocolaOsCieloMuestra De(RocolaOsClima c, DateTime utc)
        {
            if (c != null && c.Muestra != null) return c.Muestra;
            RocolaOsCieloMuestra m = DeClima(c);
            if (c != null && !c.Forzado && c.Tipo != RocolaOsClimaTipo.SinSaber && (c.Serie != null || c.Obs != null)) m = RocolaOsCieloDatos.De(c, utc, m);
            return Forzado.Length == 0 ? m : Encima(m, Forzado);
        }
        internal RocolaOsCieloMuestra Copia() { return (RocolaOsCieloMuestra)MemberwiseClone(); }
        // ROCOLA_CIELO_REAL (pruebas): «bajas=0.4;medias=0;altas=0.2;total=0.5;espesor=0.1;desarrollo=0;lluvia=0;nieve=0;tormenta=0;bruma=0;viento=12;rafaga=20;direccion=270»
        // (lo que no se diga queda como venia; sin «total», sale de las capas). Manda sobre el clima de afuera y sobre ROCOLA_CLIMA.
        internal static readonly string Forzado = Environment.GetEnvironmentVariable("ROCOLA_CIELO_REAL") ?? "";
        internal static RocolaOsCieloMuestra Encima(RocolaOsCieloMuestra deAntes, string texto)
        {
            RocolaOsCieloMuestra m = deAntes.Copia();
            m.Sabida = true;
            bool total = false, capas = false, rafaga = false;
            foreach (string r in (texto ?? "").Split(';'))
            {
                int i = r.IndexOf('=');
                float v;
                if (i <= 0 || !float.TryParse(r.AsSpan(i + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) || !float.IsFinite(v)) continue;
                switch (r.Substring(0, i).Trim().ToLowerInvariant())
                {
                    case "bajas": m.Bajas = U(v); capas = true; break;
                    case "medias": m.Medias = U(v); capas = true; break;
                    case "altas": m.Altas = U(v); capas = true; break;
                    case "total": m.Total = U(v); total = true; break;
                    case "espesor": m.Espesor = U(v); break;
                    case "desarrollo": m.Desarrollo = U(v); break;
                    case "lluvia": m.LluviaMm = Math.Max(0f, v); break;
                    case "nieve": m.NieveMm = Math.Max(0f, v); break;
                    case "tormenta": m.Tormenta = U(v); break;
                    case "bruma": m.Bruma = U(v); break;
                    case "viento": m.Viento = Math.Max(0f, v); break;
                    case "rafaga": m.Rafaga = Math.Max(0f, v); rafaga = true; break;
                    case "direccion": m.Direccion = v - 360f * (float)Math.Floor(v / 360f); break;
                }
            }
            if (capas && !total) m.Total = Tapado(m.Bajas, m.Medias, m.Altas);
            if (!rafaga || m.Rafaga < m.Viento) m.Rafaga = Math.Max(m.Rafaga, m.Viento);
            return m;
        }
        // que parte del cielo tapan tres capas que se enciman al azar (las altas, delgadas, a medias)
        internal static float Tapado(float bajas, float medias, float altas) { return U(1f - (1f - U(bajas)) * (1f - U(medias)) * (1f - 0.5f * U(altas))); }
        private static RocolaOsCieloMuestra DeClima(RocolaOsClima c)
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

    // EL NOMBRE DE LO QUE SE PINTA (la pastilla, el mensaje y Ctrl+F3), de la misma muestra que el cielo. 'antes': el nombre de la vez pasada;
    // para dejarlo hay que bajar un poco mas de lo que hizo falta para entrar (que no parpadee entre dos).
    internal static class RocolaOsCieloNombre
    {
        internal static RocolaOsClimaTipo De(RocolaOsCieloMuestra m, RocolaOsClimaTipo antes)
        {
            bool Pasa(float v, RocolaOsClimaTipo t, float entra, float sale) { return v >= (antes == t ? sale : entra); }
            if (Pasa(m.Tormenta, RocolaOsClimaTipo.Tormenta, 0.7f, 0.6f)) return RocolaOsClimaTipo.Tormenta;
            if (Pasa(m.NieveMm, RocolaOsClimaTipo.Nieve, 0.05f, 0.02f)) return RocolaOsClimaTipo.Nieve;
            if (Pasa(m.LluviaMm, RocolaOsClimaTipo.Aguacero, 6f, 5f)) return RocolaOsClimaTipo.Aguacero;
            if (Pasa(m.LluviaMm, RocolaOsClimaTipo.Lluvia, 0.5f, 0.4f)) return RocolaOsClimaTipo.Lluvia;
            if (Pasa(m.LluviaMm, RocolaOsClimaTipo.Llovizna, 0.05f, 0.02f)) return RocolaOsClimaTipo.Llovizna;
            if (Pasa(m.Bruma, RocolaOsClimaTipo.Neblina, 0.47f, 0.4f)) return RocolaOsClimaTipo.Neblina;
            if (Pasa(m.Total, RocolaOsClimaTipo.Nublado, 0.75f, 0.65f)) return RocolaOsClimaTipo.Nublado;
            if (Pasa(m.Total, RocolaOsClimaTipo.PocoNublado, 0.3f, 0.22f)) return RocolaOsClimaTipo.PocoNublado;
            return RocolaOsClimaTipo.Despejado;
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
        // LA VUELTA RAPIDA (1,5 s): dura VueltaS despues de «Ver como se veria» o de un clima forzado (la foto con Salto dura 1 s y con
        // 90 s seguiria lloviendo minutos), y la primera vez que se sabe el clima en la sesion (rocola_clima.txt se lee despues del primer cuadro)
        private const float VueltaS = 12f;
        private static float rapido; private static bool sabido;
        internal static bool Rapido { get { return rapido > 0f; } }
        // hacia donde inclina la lluvia (-1 a 1), suavizado en 1,5 s: al cruzar el norte o el sur DireccionX salta de 0,3 a -0,3
        internal static float DirX = -1f;
        internal static void Reinicia()   // (las pruebas)
        {
            Bajas = Medias = Altas = Total = Espesor = Desarrollo = LluviaMm = NieveMm = Tormenta = Bruma = Viento = Rafaga = rapido = 0f;
            Direccion = 270f; DirX = -1f; Listo = sabido = false;
        }
        private static int veces, vistas; private static double msVisto = -1;
        // (la lluvia lo llama: una vez por cuadro, y solo actualiza si nadie mas lo hizo desde el cuadro anterior)
        internal static void SiNadie(RocolaOsCieloFoto f, double ms, double dt)
        {
            if (ms == msVisto) return;
            msVisto = ms;
            if (veces == vistas) Actualiza(f, (float)dt);
            vistas = veces;
        }
        // LAS RAFAGAS: una cada 10 a 25 s, que dura de 2 a 4 s y sube y baja suave (0 a 1) a los s segundos. Pura.
        internal static float Soplo(double s)
        {
            long v = (long)Math.Floor(s / 17.5);
            double u = s - v * 17.5 - 7.5 * Azar(v, 1u), dura = 2.0 + 2.0 * Azar(v, 2u);
            if (u <= 0 || u >= dura) return 0f;
            double x = Math.Sin(Math.PI * u / dura);
            return (float)(x * x);
        }
        private static double Azar(long n, uint s) { uint a = ((uint)n * 2654435761u) ^ (s * 2246822519u); a ^= a >> 15; a *= 3266489917u; a ^= a >> 16; return (a & 0xFFFFFF) / 16777216.0; }
        internal static void Actualiza(RocolaOsCieloFoto f, float dt)
        {
            if (f == null) return;
            veces++;
            RocolaOsCieloMuestra m = f.Real ?? RocolaOsCieloMuestra.SinSaber;
            if (f.VerComo || f.Salto || (f.ClimaSabido && f.Clima.Forzado) || (m.Sabida && !sabido)) rapido = VueltaS;
            if (m.Sabida) sabido = true;
            double tau = !Listo ? 0 : (rapido > 0f ? 1.5 : 90.0);
            rapido = Math.Max(0f, rapido - dt);
            float k = tau <= 0 ? 1f : 1f - (float)Math.Exp(-dt / tau);
            Bajas = H(Bajas, m.Bajas, k); Medias = H(Medias, m.Medias, k); Altas = H(Altas, m.Altas, k); Total = H(Total, m.Total, k);
            Espesor = H(Espesor, m.Espesor, k); Desarrollo = H(Desarrollo, m.Desarrollo, k); LluviaMm = H(LluviaMm, m.LluviaMm, k); NieveMm = H(NieveMm, m.NieveMm, k);
            Tormenta = H(Tormenta, m.Tormenta, k); Bruma = H(Bruma, m.Bruma, k); Viento = H(Viento, m.Viento, k); Rafaga = H(Rafaga, m.Rafaga, k);
            // la direccion, por el camino corto (de 350 a 10 grados pasa por 0)
            float d = m.Direccion - Direccion; d -= 360f * (float)Math.Floor((d + 180f) / 360f);
            Direccion += d * k; Direccion -= 360f * (float)Math.Floor(Direccion / 360f);
            float x = RocolaOsCieloClimaVista.DireccionX(Direccion);
            DirX = !Listo ? x : H(DirX, x, 1f - (float)Math.Exp(-dt / 1.5));
            Listo = true;
        }
    }
}
