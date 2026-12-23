// LA MEDIDA NUEVA (cadena de sonido nueva, CADENA_NUEVA.md §1.2 y §5): LO MEDIDO DE UNA CANCION. Los datos; el medidor esta en
// RocolaOs.Medida.cs y la tabla, el repaso y la medida al entrar a la cola en RocolaOs.MedidaTabla.cs.
//
// Se mide la cancion ENTERA, decodificada en coma flotante (libmpg123 ENC_FLOAT_32: RocolaOs.CadenaNuevaMp3.cs) y pasada por la cadena nueva
// (la A, o la B con las piezas del billar) a GANANCIA 1 y sin el ecualizador del dueno: lo que sale de la cadena justo antes del ecualizador
// del dueno y de la ganancia. De ahi:
//   Lufs       la sonoridad integrada de ITU-R BS.1770-4 (ponderacion K, bloques de 400 ms con 75 % de solape, puertas de -70 LUFS y de
//              -10 LU), en LUFS
//   TpDb       el pico real (anexo 2 de BS.1770: sobremuestreo 8x con un FIR de fase lineal), en dBTP
//   PicoDb     el pico de muestra, en dBFS
//   Lra        el rango de sonoridad (EBU Tech 3342: ventanas de 3 s, puertas de -70 LUFS y -20 LU, del percentil 10 al 95), en LU
//   Tercios    el espectro de potencia en tercios de octava (30 bandas, de 20 Hz a 20 kHz: Hz(k)), en dB respecto del total: con el se estima
//              cuanto cambia la sonoridad el ecualizador del dueno y el tono parejo (RocolaOs.CadenaNuevaGanancia.cs)
//   y los ARREGLOS FIJOS, de lo que sale del decodificador (antes de la cadena): CanalMudo (un canal 30 dB o mas por debajo de la cancion entera),
//   Invertido (la correlacion del grave, por debajo de 150 Hz, de -0,6 o menos con grave de verdad Y, desde el 1-12-2026, que en toda la
//   banda el lado gane al centro: la suma de izquierda por derecha de la cancion entera, negativa; si no, el grave en contrafase con la voz en fase
//   NO se voltea: en el billar, mono, voltear ahi borraria la voz), ContinuaL/R (la media de cada canal) y
//   ZumbidoHz (el que mide el repaso de XP, T6: se usa el de su tabla al medir, y se guarda con la medida).
//   (28-11-2026) PicosEq: el pico de muestra de lo que deja pasar la sonda de cada banda del ecualizador del dueno (RocolaOsSondasEq), para
//   estimar cuanto sube el pico real con su curva sin suponer lo maximo (RocolaOsPicosEq); CorteHz: el corte de agudos de la cancion (el
//   percentil 90 del acantilado de cada FFT con musica), para el DSEE de agudos_mp3 con su corte fijo.
// Si la cancion necesita un arreglo, la medida se repite con el arreglo puesto (segunda pasada): lo guardado es SIEMPRE lo que sale de la
// cadena tal como va a sonar.
using System;
using System.Globalization;

namespace Rocola
{
    internal sealed class RocolaOsMedidaNueva
    {
        internal const int Algoritmo = 1;
        internal const int Bandas = 30;                    // tercios de octava: 1000 * 2^(k/3), k = -16..13 (19,7 Hz a 20,2 kHz)
        internal static double Hz(int banda) { return 1000.0 * Math.Pow(2.0, (banda - 16) / 3.0); }

        internal string Ruta;
        internal char Cadena = 'A';
        internal string HuellaB = "-";                     // con la B: RocolaOsCadenaB.HuellaAhora cuando se midio
        internal long Largo, Creada, Escrita;              // el sello del archivo (como rocola_fuentes.txt; 0 0 0 para Spotify)
        internal int Alg = Algoritmo;
        internal double Segundos;
        internal double Lufs = double.NegativeInfinity;
        internal double TpDb = -200.0, PicoDb = -200.0;
        internal double Lra = -1.0;                        // -1: no hay (menos de 3 s)
        internal float[] Tercios;                          // null: sin espectro
        internal int CanalMudo = -1;
        internal bool Invertido;
        internal float ContinuaL, ContinuaR;
        internal int ZumbidoHz;
        internal long Unix;
        internal float[] PicosEq;                          // (28-11-2026) el pico de muestra de cada sonda del EQ del dueno (10, dBFS; null: medida de antes)
        internal float CorteHz;                            // (28-11-2026) el corte de agudos de la cancion (el DSEE de agudos_mp3); 0: sin medir
        // (28-11-2026, para la fase 2 del borrado de la cadena vieja) EL MAPA DE SILENCIOS de lo crudo (PicosBloques.Mapa: bloques de 100 ms, -60 dBFS;
        // Dura = lo que dura lo crudo) y EL ZUMBIDO que busco la medida nueva (MedidorZumbido): -1 no lo busco (renglon de antes), 0 no hay, 50 o 60.
        // ZumbidoHz (arriba) es el que se le QUITO al medir: con ZumbidoMedido >= 0, el mismo
        internal MapaSilencios Silencios = MapaSilencios.Mudo(0f);
        internal bool ConSilencios;
        internal int ZumbidoMedido = -1;
        internal float InicioUtil = float.NaN, FinUtil = float.NaN;   // donde empieza y acaba de verdad (RocolaOsMedidor.Utiles); NaN: no se sabe
        internal static string SilenciosTexto(bool con, MapaSilencios s)
        {
            if (!con) return "-";
            return MapaSilencios.Texto(s.Desde) + ";" + MapaSilencios.Texto(s.Hasta) + ";" + MapaSilencios.Texto(s.HuecoDesde) + ";" + MapaSilencios.Texto(s.HuecoHasta) + ";" + MapaSilencios.Texto(s.Dura);
        }
        internal static bool LeeSilencios(string t, out MapaSilencios s)
        {
            s = MapaSilencios.Mudo(0f);
            if (string.IsNullOrEmpty(t) || t == "-") return false;
            string[] p = t.Split(';');
            if (p.Length != 5) return false;
            float a, b, c, d, e;
            if (!MapaSilencios.Lee(p[0], out a) || !MapaSilencios.Lee(p[1], out b) || !MapaSilencios.Lee(p[2], out c) || !MapaSilencios.Lee(p[3], out d) || !MapaSilencios.Lee(p[4], out e)) return false;
            s.Desde = a; s.Hasta = b; s.HuecoDesde = c; s.HuecoHasta = d; s.Dura = e;
            return s.Valido;
        }
        internal bool Puente;                              // (la 59) la de otra curva corregida a la de ahora: solo en memoria (RocolaOs.Puente59.cs)
        internal double PuenteSobraDb;                     // (la 59) con Puente: lo que TpDb lleva de margen sobre la correccion de la curva
        internal RocolaOsMedidaNueva Otra;                 // (la 59) la del mismo archivo con (o sin) la tecnica 3: al quitarla vale otra vez sin medir de nuevo (RocolaOs.MedidaTabla.cs)
        internal object PuenteHecha;                       // (la 59) en una de la tabla: su puente ya hecha (RocolaOsPuente.De); solo en memoria
        internal double TpCurvaDb { get { return TpDb - PuenteSobraDb; } }   // el pico sin ese margen (para medianas y niveles, que ya ponen el suyo)
        internal bool Rapida;                              // (la 55, MR) una medida rapida al pedir (RocolaOs.MedidaRapida.cs): solo en memoria, nunca va a la tabla
        internal int Tasa;                                 // (28-11-2026, P6) a que tasa se midio (44 100 si se convirtio al entrar); solo en memoria, no va a la tabla
        internal bool Muda { get { return double.IsNegativeInfinity(Lufs) || Lufs < -69.0; } }
        internal RocolaOsMedidaNueva Copia() { RocolaOsMedidaNueva m = (RocolaOsMedidaNueva)MemberwiseClone(); m.PuenteHecha = null; m.Otra = null; if (Tercios != null) m.Tercios = (float[])Tercios.Clone(); if (PicosEq != null) m.PicosEq = (float[])PicosEq.Clone(); return m; }   // (P11: el mismo contenido con otro nombre)

        internal static string F(double v, string fmt) { return v.ToString(fmt, CultureInfo.InvariantCulture); }
        internal string Resumen()
        {
            return Cadena + ": " + (Muda ? "muda" : F(Lufs, "0.0") + " LUFS") + ", pico real " + F(TpDb, "0.0") + " dBTP (muestra " + F(PicoDb, "0.0")
                + "), LRA " + (Lra >= 0 ? F(Lra, "0.0") : "-") + (CanalMudo >= 0 ? ", canal " + (CanalMudo == 0 ? "izquierdo" : "derecho") + " mudo" : "")
                + (Invertido ? ", canal invertido" : "") + (ContinuaL != 0f || ContinuaR != 0f ? ", continua " + F(ContinuaL, "0.0000") + "/" + F(ContinuaR, "0.0000") : "")
                + (ZumbidoHz > 0 ? ", zumbido " + ZumbidoHz + " Hz" : "");
        }
    }
}
