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
        // (pruebas) quien lleva un encargo a la pantalla, y cuantas veces se ha ordenado
        internal static Func<string, Action, bool> RocolaOsB2Encarga;
        internal static int RocolaOsB2Ordenes;
        // hasta que las listas sean de la pantalla (BuildSearchIndex corre en el hilo que lee la biblioteca). false: esa biblioteca ya no vale
        private bool RocolaOsB2EsperaListas(int ver)
        {
            while (libBuilding && ver == Volatile.Read(ref rocolaOsB2Ver)) Thread.Sleep(100);
            return ver == Volatile.Read(ref rocolaOsB2Ver);
        }
        // EL PRIMER ORDEN SE TIRABA: se hacia antes de que existiera la tabla de titulos sin numero (dudas_59), y al salir ella ya no valia; la primera busqueda iba sin orden y
        // ordenaba otra vez, justo con alguien escribiendo. Ahora se pide la tabla de ESTA biblioteca (la pantalla copia la lista de discos y otro hilo limpia) y se espera aqui
        private void RocolaOsB2EsperaTitulos()
        {
            if (!RocolaOsD59b.Va) return;
            Thread limpia = null; ManualResetEventSlim hecho = new ManualResetEventSlim(false);   // (sin Dispose: si no contesta a tiempo, el encargo aun puede avisar)
            Func<string, Action, bool> encarga = RocolaOsB2Encarga ?? RocolaOs.Encarga;
            if (!encarga("buscador2-titulos", delegate { try { RocolaOsD59bTitulos(); limpia = rocolaOsD59bHilo; } finally { hecho.Set(); } })) return;   // (sin pantalla: se ordena ya)
            if (hecho.Wait(30000)) limpia?.Join();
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
                    Interlocked.Increment(ref RocolaOsB2Ordenes); long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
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
                    if (cuenta == Volatile.Read(ref rocolaOsB2Titulos))   // ninguno cambio mientras se ordenaba
                    {
                        l.Listo = true; Volatile.Write(ref ya, l);
                        RocolaOs.Apunta(RocolaOsBuscador2.Funcion, "los nombres, ya ordenados para el desempate (" + (limpios != null ? "con" : "sin") + " titulos limpios): " + (long)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency) + " ms");
                        return;
                    }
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
            try
            {
                if (!RocolaOsB2EsperaListas(ver)) return;
                RocolaOsB2EsperaTitulos();
                ordena();
            }
            finally { Volatile.Write(ref ordenando, 0); }
        }
    }
}
#endif
