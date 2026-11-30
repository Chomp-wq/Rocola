using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        // La ruta y la duracion no identifican una grabacion. El sello es del ORIGINAL,
        // tambien cuando se reproduce una version alineada de Apollo. No lee el audio.
        private sealed class FuenteMedida
        {
            internal readonly long Largo, Creada, Escrita;
            internal FuenteMedida(long largo, long creada, long escrita) { Largo = largo; Creada = creada; Escrita = escrita; }
            internal bool Igual(FuenteMedida otra)
            { return otra != null && Largo == otra.Largo && Creada == otra.Creada && Escrita == otra.Escrita; }
        }
        private readonly object fuentesCerrojo = new object();
        // El sello pertenece a los bytes del lector abierto, no a lo que haya en la
        // ruta cuando BeginInvoke entregue ese lector o termine la precarga.
        private sealed class FuenteAudioSellada : IAudioSource
        {
            internal readonly string Ruta;
            internal readonly FuenteMedida Fuente;
            private readonly IAudioSource interior;
            internal FuenteAudioSellada(string ruta, FuenteMedida fuente, IAudioSource lector)
            { Ruta = ruta; Fuente = fuente; interior = lector; }
            public NAudio.Wave.WaveFormat WaveFormat { get { return interior.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // ROCOLA OS g639: (XP) return Puente.Lee(Read, destino); — (30-11-2026, rendimiento) el delegado de la lectura se guarda en un campo: sin reservar uno nuevo en cada lectura del hilo del sonido
            public int Read(float[] buffer, int offset, int count) { return interior.Read(buffer, offset, count); }
            public float Volume { set { interior.Volume = value; } }
            public TimeSpan CurrentTime { get { return interior.CurrentTime; } }
            public TimeSpan TotalTime { get { return interior.TotalTime; } }
            public void Salta(TimeSpan donde) { interior.Salta(donde); }
            public void Dispose() { interior.Dispose(); }
        }
        private static IAudioSource SellaFuenteAudio(string original, FuenteMedida inicio, IAudioSource lector)
        {
            FuenteMedida fin = CapturaFuente(original);
            // Un sello imposible rechaza las medidas de una apertura que cambio.
            // null esta reservado al respaldo de lectores sinteticos sin sello.
            FuenteMedida sello = inicio != null && inicio.Igual(fin) ? inicio : new FuenteMedida(-1, 0, 0);
            return new FuenteAudioSellada(original, sello, lector);
        }
        private FuenteMedida FuenteDeLector(string ruta, IAudioSource lector)
        {
            FuenteSinSilencios silencio = lector as FuenteSinSilencios;
            if (silencio != null) lector = silencio.Interior;
            FuenteSinRelleno relleno = lector as FuenteSinRelleno;
            if (relleno != null) lector = relleno.Interior;
            FuenteAudioSellada sellada = lector as FuenteAudioSellada;
            if (sellada == null) return null; // respaldo sintetico, no una apertura real
            return string.Equals(RutaOriginalDe(ruta), sellada.Ruta, StringComparison.OrdinalIgnoreCase)
                ? sellada.Fuente : new FuenteMedida(-1, 0, 0); // una ruta equivocada tampoco se certifica
        }
        private bool CoincideFuenteLector(string ruta, IAudioSource lector)
        {
            FuenteMedida fuente = FuenteDeLector(ruta, lector);
            return fuente != null && fuente.Igual(CapturaFuente(RutaOriginalDe(ruta)));
        }
        [ThreadStatic] private static FuenteMedida fuenteLeida;
        private static FuenteMedida TomaFuenteMedida() { return fuenteLeida; }
        private static FuenteMedida CapturaFuente(string ruta)
        {
            try { FileInfo f = new FileInfo(ruta); return f.Exists ? new FuenteMedida(f.Length, f.CreationTimeUtc.Ticks, f.LastWriteTimeUtc.Ticks) : null; }
            catch { return null; }
        }
        // El worker conserva el sello que habia ANTES de leer, no el de una edicion
        // que aparecio durante la medida. Una sustitucion a mitad descarta el resultado.
        private static bool TerminaFuenteLeida(string ruta, FuenteMedida inicio)
        {
            fuenteLeida = null;
            FuenteMedida fin = CapturaFuente(ruta);
            if (inicio != null && !inicio.Igual(fin)) return false;
            fuenteLeida = inicio;
            return true;
        }
    }
}
