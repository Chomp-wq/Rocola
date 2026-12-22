// PROVISIONAL (rama d59-vlu): el calculo de verdad es de vca y al juntar GANA SU ARCHIVO (este se borra entero). Solo pone la LUZ de la variable
// ROCOLA_CN_LUZ («x=.3;y=.2;r=1;g=.6;b=.3;k=.8;ar=.3;ag=.35;ab=.5;rayo=0;dia=1;noche=0;tapado=0;lluvia=0;viento=1;niebla=0;sol=5;rx=.4;ry=.8») y
// Va=true. Sin la variable, Va=false y la rocola se ve como antes. El cielo que se pinta es el de siempre.
using System;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static partial class RocolaOsCn
    {
        private static readonly string provEnv = Environment.GetEnvironmentVariable("ROCOLA_CN_LUZ");
        private static RocolaOsCnLuz provLuz;
        private static float provRx = .4f, provRy = .8f;
        private static bool provLeido;

        internal static void Calcula(GpuPanel p, in RocolaOsCieloEscena e)
        {
            if (!provLeido) { provLeido = true; if (provEnv != null) ProvLee(provEnv); }
            Va = provEnv != null && Encendido;
            Luz = Va ? provLuz : default(RocolaOsCnLuz);
            if (!Va) return;
            Cuadro.Rayo = provLuz.Rayo; Cuadro.RayoX = provRx; Cuadro.RayoY = provRy; Cuadro.Lluvia = provLuz.Lluvia; Cuadro.SolGrados = provLuz.SolGrados;
        }
        private static void ProvLee(string s)
        {
            provLuz = new RocolaOsCnLuz { Hay = true, X = .5f, Y = .2f, R = 1f, G = 1f, B = 1f, K = .7f, Ar = .3f, Ag = .35f, Ab = .5f, Viento = 1f, SolGrados = 30f, Dia = 1f };
            foreach (string par in s.Split(';'))
            {
                int i = par.IndexOf('=');
                if (i < 1) continue;
                string k = par.Substring(0, i).Trim();
                float v;
                if (!float.TryParse(par.Substring(i + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) continue;
                switch (k)
                {
                    case "x": provLuz.X = v; break; case "y": provLuz.Y = v; break;
                    case "r": provLuz.R = v; break; case "g": provLuz.G = v; break; case "b": provLuz.B = v; break; case "k": provLuz.K = v; break;
                    case "ar": provLuz.Ar = v; break; case "ag": provLuz.Ag = v; break; case "ab": provLuz.Ab = v; break;
                    case "rayo": provLuz.Rayo = v; break; case "dia": provLuz.Dia = v; break; case "noche": provLuz.Noche = v; break;
                    case "tapado": provLuz.Tapado = v; break; case "lluvia": provLuz.Lluvia = v; break; case "viento": provLuz.Viento = v; break;
                    case "niebla": provLuz.Niebla = v; break; case "sol": provLuz.SolGrados = v; break;
                    case "rx": provRx = v; break; case "ry": provRy = v; break;
                }
            }
        }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RegistraProvisional() { RocolaOsCielo.PonPintor(RocolaOsCieloCapa.TrasFondo, new RocolaOsCnProvisional()); }
    }
    internal sealed class RocolaOsCnProvisional : RocolaOsCieloPintor
    {
        internal RocolaOsCnProvisional() { Quien = "cn provisional"; Orden = RocolaOsCieloOrden.Nucleo; }
        internal override void Prepara(GpuPanel p) { RocolaOsCn.Calcula(p, RocolaOsCielo.Escena); }
        internal override void Pinta(GpuPanel p, int capa) { }
    }
}
