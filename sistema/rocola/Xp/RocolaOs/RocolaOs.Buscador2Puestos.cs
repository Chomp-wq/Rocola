// (la 68) EL DESEMPATE POR NOMBRE, YA ORDENADO. Con pocas letras empatan miles de canciones y cada comparacion volvia a sacar el titulo sin su numero de pista de las dos (era la
// tercera parte del trabajo de cada letra, en la rocola y en el celular). Ahora el hilo que arma el indice ordena UNA vez las 126 000 cosas por ese mismo nombre, con la misma
// comparacion (sin mayusculas), y la busqueda compara dos numeros: sale el mismo orden (a nombres iguales, el mismo lugar y decide el numero de la cosa, como siempre). Lo que cambia
// de titulo al sonar (la etiqueta del archivo, g4002) y las rutas repetidas llevan -1: esas se comparan por su nombre de ahora, como antes. Si cambia lo que limpia los titulos
// (dudas_59, los textos) no vale ninguno hasta que se ordenen otra vez, en un hilo de fondo.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private static int rocolaOsB2Titulos;   // cuantas veces cambio el titulo de una cancion (al leer su etiqueta)
        private static B2Lugares rocolaOsB2LugaresYa;   // los que valen ahora (Volatile)
        private static readonly bool rocolaOsB2SinPuestos = Environment.GetEnvironmentVariable("ROCOLA_SIN_PUESTOS") == "1";   // (medidas y pruebas) como antes
        private sealed class B2Lugares { internal int[] De; internal Dictionary<string, int> PorRuta; internal object Limpios; internal bool Textos; internal volatile bool Listo; }
        // quien cambia el titulo, justo despues de cambiarlo, en su hilo: primero la cuenta y luego la marca (quien ordena mira la cuenta DESPUES de publicar: o lo ve, o la marca ya cae en los nuevos)
        internal static void RocolaOsB2TituloNuevo(string ruta)
        {
            Interlocked.Increment(ref rocolaOsB2Titulos);
            B2Lugares l = Volatile.Read(ref rocolaOsB2LugaresYa); int i;
            if (l != null && ruta != null && l.PorRuta.TryGetValue(ruta, out i)) Volatile.Write(ref l.De[i], -1);
        }
        // en el hilo de fondo que arma el indice, ya publicado (hasta que acaba, se comparan los nombres, como siempre). ver: la de esa biblioteca
        private void RocolaOsB2Ordena(B2Indice ix, SearchItem[] foto, Dictionary<string, int> porRuta, int ver)
        {
            if (rocolaOsB2SinPuestos) return;
            B2Lugares ya = null; int ordenando = 1;
            Action ordena = delegate
            {
                for (int vez = 0; vez < 5 && ver == Volatile.Read(ref rocolaOsB2Ver); vez++)
                {
                    int cuenta = Volatile.Read(ref rocolaOsB2Titulos); object limpios = RocolaOsD59b.Limpios; bool textos = RocolaOsVista59.Textos;
                    int n = foto.Length; string[] nombre = new string[n]; int[] quien = new int[n], de = new int[n]; List<int> aparte = new List<int>();
                    for (int i = 0; i < n; i++)
                    {
                        SearchItem si = foto[i]; nombre[i] = RocolaOsB2Nombre(si); quien[i] = i; int q;
                        if (si.Kind == 2 && (si.TrackRef == null || string.IsNullOrEmpty(si.TrackRef.Path) || !porRuta.TryGetValue(si.TrackRef.Path, out q) || q != i)) aparte.Add(i);
                    }
                    Array.Sort(nombre, quien, StringComparer.OrdinalIgnoreCase);
                    int lugar = 0;
                    for (int k = 0; k < n; k++) { if (k > 0 && string.Compare(nombre[k - 1], nombre[k], StringComparison.OrdinalIgnoreCase) != 0) lugar = k; de[quien[k]] = lugar; }
                    foreach (int i in aparte) de[i] = -1;
                    B2Lugares l = new B2Lugares { De = de, PorRuta = porRuta, Limpios = limpios, Textos = textos };
                    lock (rocolaOsB2Lista)   // (comprobar la version y publicar, de una vez, como el indice)
                    {
                        if (ver != Volatile.Read(ref rocolaOsB2Ver)) return;
                        Interlocked.Exchange(ref rocolaOsB2LugaresYa, l);   // desde aqui, un titulo que cambie se marca en estos
                    }
                    if (cuenta == Volatile.Read(ref rocolaOsB2Titulos)) { l.Listo = true; Volatile.Write(ref ya, l); return; }   // ninguno cambio mientras se ordenaba
                }
            };
            ix.LugaresYa = delegate
            {
                string z = "000"; RocolaOsD59b.Limpio(ref z);   // (como antes al comparar: cada 5 s mira si cambio la biblioteca)
                B2Lugares l = Volatile.Read(ref ya);
                if (l != null && l.Listo && ReferenceEquals(l, Volatile.Read(ref rocolaOsB2LugaresYa)) && ReferenceEquals(l.Limpios, RocolaOsD59b.Limpios) && l.Textos == RocolaOsVista59.Textos) return l.De;
                if (ver == Volatile.Read(ref rocolaOsB2Ver) && Interlocked.CompareExchange(ref ordenando, 1, 0) == 0) RocolaOs.Hilo("buscador2-puestos", delegate { try { ordena(); } finally { Volatile.Write(ref ordenando, 0); } });
                return null;
            };
            try { ordena(); } finally { Volatile.Write(ref ordenando, 0); }
        }
    }
}
#endif
