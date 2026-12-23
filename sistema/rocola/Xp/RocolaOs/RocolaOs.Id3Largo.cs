// ROCOLA OS (la 59): EL MP3 CUYA ETIQUETA ID3 DICE MEDIR MAS QUE EL ARCHIVO. El audio se buscaba donde la etiqueta dice que acaba: fuera del archivo,
// asi que no habia ni un cuadro. La cadena nueva no la abria: sonaba con el lector de respaldo de XP, tras 2,5 s de espera cada vez, siempre a -10 dB y
// sin medirse nunca (comprobado pidiendola: se cobraba y no quedaba danada). Ahora, solo en ese caso, se busca el audio de verdad detras de la cabecera
// de la etiqueta: el primer sitio con cinco cuadros seguidos de la misma frecuencia (una portada dentro de la etiqueta no los tiene). Si no hay, como
// antes. Los demas MP3 no pasan por aqui: ni se lee de mas.
using System;
using System.IO;

namespace Rocola
{
    internal static class RocolaOsId3Largo
    {
        private const int Tope = 16 << 20, Seguidos = 5;   // (bytes que se miran como mucho)
        // 'ini': donde la etiqueta dice que empieza el audio; 'tras': justo detras de su cabecera de 10 bytes. La posicion del flujo no cambia
        internal static long Inicio(Stream s, long tras, long ini)
        {
            long largo = s.Length;
            if (ini < largo || tras >= largo || !s.CanSeek) return ini;
            long aqui = s.Position;
            byte[] d = null;
            try
            {
                int n = (int)Math.Min(Tope, largo - tras), hay = 0, r;
                d = System.Buffers.ArrayPool<byte>.Shared.Rent(n);
                s.Position = tras;
                while (hay < n && (r = s.Read(d, hay, n - hay)) > 0) hay += r;
                for (int i = 0; i + 4 <= hay; i++)
                {
                    if (d[i] != 0xFF) continue;
                    int p = i, tasa = -1, k = 0;
                    RocolaOsCuadroMp3 c;
                    while (k < Seguidos && RocolaOsCuadroMp3.Lee(d, p, hay, out c) && (tasa < 0 || c.TasaIdx9 == tasa)) { tasa = c.TasaIdx9; p += c.Largo; k++; }
                    if (k == Seguidos) return tras + i;
                }
                return ini;
            }
            finally { s.Position = aqui; if (d != null) System.Buffers.ArrayPool<byte>.Shared.Return(d); }
        }
    }
}
