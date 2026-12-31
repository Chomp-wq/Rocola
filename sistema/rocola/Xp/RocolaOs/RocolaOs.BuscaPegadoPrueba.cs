// --prueba-busca-pegado: lo escrito todo junto se separa como el nombre de verdad; lo que ya era una palabra (o su principio) no se toca; apagada la clave, lo escrito tal cual.
// Con musica escrita aqui. «vieja» como argumento: con la clave apagada (como la 68): las busquedas juntas salen vacias, y la prueba lo dice.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;

namespace Rocola
{
    internal static class RocolaOsBuscaPegadoPrueba
    {
        internal static int Prueba(string[] a)
        {
            RocolaOsBuscador2.Sincrono = true; RocolaOsBuscador2Apodos.SinArchivo = true;
            int bien = 0, mal = 0; Action<bool, string> Si = (si, que) => { if (si) bien++; else mal++; Console.WriteLine((si ? "BIEN  " : "MAL   ") + que); };
            RocolaOsBuscaPegado.PruebaVa = !(a.Length > 0 && a[0] == "vieja");
            string[] musica =
            {
                "Los Bukis|Tu Cárcel|Mi Mayor Necesidad", "AC/DC|Back in Black|Hells Bells", "blink-182|All the Small Things", "Sum 41|Fat Lip", "Soda Stereo|De Música Ligera|Persiana Americana",
                "José José|El Triste|Lo Dudo", "a-ha|Take On Me", "Eagles|01 Hotel California|New Kid in Town", "El Tri|A.D.O.|Triste Canción", "Michael Jackson|P.Y.T. (Pretty Young Thing)|Billie Jean",
                "Maná|12 Clavado en un Bar|En el Muelle de San Blas", "Vicente Fernández|El Rey|Volver, Volver", "Hombres G|Devuélveme a Mi Chica", "Juan Gabriel|Tu Recuerdo", "Los Tigres del Norte|Jefe de Jefes",
                "Queen|We Will Rock You|'39", "La Sonora Dinamita|Mil Horas", "U2|With or Without You",
                "Alguien|Que Romántico|A Mandar", "Un Grupo|Ram On", "Otra Banda|Quiero Dormir Cansado|Te Quiero",
            };
            B2Indice.Armador ar = new B2Indice.Armador(); List<string> nombre = new List<string>();
            foreach (string m in musica)
            {
                string[] f = m.Split('|'); int art = ar.Agrega(0, 60, true, MotorBusqueda.Normaliza(f[0]), null, null, null); nombre.Add(f[0]);
                for (int i = 1; i < f.Length; i++) { ar.PonDueno(ar.Agrega(2, 40, true, MotorBusqueda.Normaliza(f[i]), MotorBusqueda.Normaliza(f[0]), null, null), art); nombre.Add(f[i]); }
            }
            B2Indice ix = ar.Cierra(); ix.NombreDe = i => nombre[i]; ix.DeDe = i => null;
            RocolaOsBuscador2.PonLocal(ix);
            Func<string, string> primeras = q =>
            {
                B2Consulta c = RocolaOsBuscador2.Prepara(q); B2Analisis an = ix.Busca(c, 64, true); int art; int[] o = RocolaOsBuscador2.ListaFinal(ix, c, an, 40, out art);
                string s = ""; foreach (int i in o) if (ix.Tipo[i] == 2) s += (s.Length > 0 ? ", " : "") + nombre[i];
                return s;
            };
            // junto = lo mismo que separado (las canciones y su orden)
            string[,] juntas =
            {
                { "losbukis", "los bukis" }, { "acdc", "ac dc" }, { "ACDC", "ac/dc" }, { "blink182", "blink 182" }, { "sum41", "sum 41" }, { "sodastereo", "soda stereo" }, { "josejose", "jose jose" },
                { "aha", "a-ha" }, { "hotelcalifornia", "hotel california" }, { "ado", "a.d.o." }, { "clavadoenunbar", "clavado en un bar" }, { "enelmuelle", "en el muelle" }, { "elrey", "el rey" },
                { "michaeljackson", "michael jackson" }, { "sodaste", "soda ste" }, { "lostigresdelnorte", "los tigres del norte" }, { "losbukis carcel", "los bukis carcel" }, { "tu carcel losbukis", "tu carcel los bukis" },
            };
            for (int i = 0; i < juntas.GetLength(0); i++)
            {
                string j = primeras(juntas[i, 0]), s = primeras(juntas[i, 1]);
                Si(s.Length > 0 && j == s, "«" + juntas[i, 0] + "» como «" + juntas[i, 1] + "»: " + (j.Length > 0 ? j : "NADA"));
            }
            Si(primeras("pyt").StartsWith("P.Y.T.", StringComparison.Ordinal), "«pyt» encuentra P.Y.T.: " + primeras("pyt"));
            // lo que no se toca: palabras de la musica, principios, faltas, y lo que a medias podria ser otra cosa
            foreach (string q in new[] { "queen", "quee", "mana", "norte", "bukis", "jakson", "qeen", "tur", "turi", "u2", "39", "rock", "xyzxyz", "devuelveme", "los bukis", "a mi chica", "amanda", "" })
                Si(RocolaOsBuscador2.Prepara(q).Texto == RocolaOsBuscador2Apodos.Aplica(MotorBusqueda.Normaliza(q), out _), "«" + q + "» se queda como se escribió");
            Si(primeras("quero").Contains("Quiero Dormir Cansado"), "«quero» (quiero, mal escrito) no se parte en «que ro»: " + primeras("quero"));
            // a Spotify: el nombre entero, separado; a medias, como se escribio
            Si(RocolaOsBuscador2.Prepara("acdc").ParaSpotify == null, "«acdc» va a Spotify separado");
            Si(!RocolaOsBuscaPegado.Va || RocolaOsBuscador2.Prepara("turecu").ParaSpotify == "turecu", "«turecu» (a medias) va a Spotify como se escribió");
            Si(!RocolaOsBuscaPegado.Va || RocolaOsBuscador2.Prepara("ramon ayala").ParaSpotify == "ramon ayala", "«ramon ayala» va a Spotify como se escribió aunque «Ram On» esté en la música: " + RocolaOsBuscador2.Prepara("ramon ayala").ParaSpotify);
            Si(Form1.RocolaOsO65SinTipo("cancion turecu") == "turecu" && Form1.RocolaOsO65SinTipo("disco de sodaste") == "sodaste", "«canción turecu» va a Spotify como se escribió, sin la palabra de tipo");
            // de otros hilos a la vez no hace falta candado: solo lee. Y lo recordado no sirve para otra biblioteca
            RocolaOsBuscador2.PonLocal(null); Si(RocolaOsBuscador2.Prepara("losbukis").Texto == "losbukis", "sin biblioteca, tal cual");
            RocolaOsBuscador2.PonLocal(ix); RocolaOsBuscaPegado.PruebaVa = false; Si(RocolaOsBuscador2.Prepara("losbukis").Texto == "losbukis", "con busca_pegado=0, tal cual (como la 68)");
            RocolaOsBuscador2.PonLocal(null); RocolaOsBuscaPegado.PruebaVa = null;
            Console.WriteLine("--prueba-busca-pegado: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
#endif
