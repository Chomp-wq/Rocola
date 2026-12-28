// (la 65) LOS MENSAJES DEL ESCAPARATE, AL DIA. Se arman al entrar la atraccion y ya no cambiaban hasta que alguien tocara un boton: con la rocola quieta al dar
// las 12 del 31 de diciembre seguia saliendo «Feliz Navidad: pon tu canción favorita» debajo de los adornos de Año Nuevo (y el del clima, «llueve» con el cielo ya
// limpio; y «Un día como hoy» seguia con el de ayer). Ahora, cuando cambia el dia, la fecha, el clima o la fiesta libre, se arman otra vez entre un mensaje y el siguiente, con el renglon casi apagado (g2924).
using System;
using System.Collections.Generic;

namespace Rocola
{
    public partial class Form1
    {
        private RocolaOsCieloFoto rocolaOsMsgFoto; private string[] rocolaOsMsgFecha; private int rocolaOsMsgClima, rocolaOsMsgDia; private bool rocolaOsMsgLibre;
        // el clima del mensaje en un numero (tipo, de dia o de noche y los grados enteros), sin armar el texto; -1 = no sale
        private static int RocolaOsMsgClimaDe(RocolaOsCieloFoto f)
        {
            if (f == null || !f.CL5 || !f.ClimaSabido) return -1;
            float t = f.Clima.Temperatura; int g = float.IsNaN(t) || float.IsInfinity(t) ? 0 : 500 + (int)Math.Round(t, MidpointRounding.AwayFromZero);
            return ((int)f.Clima.Tipo * 2 + (f.SolAlt > 0 ? 1 : 0)) * 1000 + g;
        }
        private static int RocolaOsMsgDiaDe() { return RocolaOsNostalgia.Dia ? RocolaOsNostalgia.Hoy().DayOfYear : 0; }   // (el de «Un día como hoy»)
        // al armarlos: con que fecha, con que clima y que dia
        private void RocolaOsMensajesDe() { RocolaOsCieloFoto f = RocolaOsCielo.Foto; rocolaOsMsgFoto = f; rocolaOsMsgFecha = f != null && f.FI5 ? f.Hoy.Mensajes : null; rocolaOsMsgClima = RocolaOsMsgClimaDe(f); rocolaOsMsgDia = RocolaOsMsgDiaDe(); rocolaOsMsgLibre = rocolaOsFiestaPintadaLibre; }
        // true si se acaban de armar otra vez (hay que hornearlos)
        private bool RocolaOsMensajesOtros()
        {
            if (!RocolaOs.Activo) return false;
            RocolaOsCieloFoto f = RocolaOsCielo.Foto;   // (una por segundo: con la misma no hay nada que mirar)
            bool libre = rocolaOsFiestaPintadaLibre != rocolaOsMsgLibre;   // (empezo o acabo la fiesta libre: «Hoy todas son libres, sin moneda» ya no es cierto; lo mira el latido cada segundo)
            if (!libre && (f == null || ReferenceEquals(f, rocolaOsMsgFoto))) return false;
            if (!libre && RocolaOsMismos(f.FI5 ? f.Hoy.Mensajes : null, rocolaOsMsgFecha) && RocolaOsMsgClimaDe(f) == rocolaOsMsgClima && RocolaOsMsgDiaDe() == rocolaOsMsgDia) { rocolaOsMsgFoto = f; return false; }
            int k; float a, dy; FaseMensaje(GpuPanel.AhoraMs() - atrDesde, mensajes.Count, out k, out a, out dy);
            if (a > .2f) return false;   // (se espera al cambio de mensaje: no se ve el salto)
            ArmaMensajes(); return true;
        }
        private static bool RocolaOsMismos(string[] a, string[] b)
        {
            int n = a == null ? 0 : a.Length, m = b == null ? 0 : b.Length;
            if (n != m) return false;
            for (int i = 0; i < n; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
