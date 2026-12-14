// ROCOLA OS (la 55, TEA): EL APARTADO «TECNICAS DE PROCESAMIENTO AVANZADAS» (las reglas del dueno del 9-12-2026: cada tecnica integrada en el modo billar o
// no entra, todas en un apartado de Ctrl+F3, cada una con su interruptor y, al poner el raton encima, una descripcion de lo que hace) y las tres de este
// encargo: la 3 (pasar a mono sin cancelaciones, RocolaOs.TecnicasMono.cs), la 23 (el zumbido de la corriente, RocolaOs.TecnicasZumbido.cs) y la 25 (el tono
// parejo con la medida nueva, RocolaOs.TecnicasTono.cs). Las tres APAGADAS de fabrica: con cada una apagada todo sale bit a bit como antes.
//
// COMO SE AGREGA UNA TECNICA (lo que tienen que leer los demas encargos: la 1, 4, 5, 9, 10, 11 y 13): en un [ModuleInitializer] de su archivo
//     RocolaOsTecnicas.Registra(new RocolaOsTecnica {
//         Id = "mi_tecnica", Orden = 40, Nombre = "Mi tecnica", Clave = "tecnica_mi_tecnica",   // la clave de rocola_os.txt (declarala con RocolaOsClave.SiNo en tus Claves)
//         Que = "UN renglon (hasta ~75 caracteres) de lo que hace.",                           // se ve bajo el interruptor
//         Ayuda = "Hasta ~190 caracteres: que mejora, si mueve el volumen o el tono y cuanto.", // se ve en el pie de la ventana al pasar el raton (o con el foco) y,
//                                                                                              // en el telefono, en letra chica bajo el interruptor
//     });
// y ya sale en la hoja (Ctrl+F3 -> Billar -> «Tecnicas de procesamiento avanzadas…») y en la pagina del telefono (que se arma de las mismas filas).
// Cambiar un interruptor guarda la clave, lo apunta en la bitacora y rehace el diseno de fondo del billar (RocolaOsBillar2.Precalienta); vale desde la siguiente
// cancion. Si la tecnica cambia lo que sale de la cadena B, su parte de la huella (RocolaOsBillar2Params.Huella) la pone quien la programa: asi, al encenderla,
// la biblioteca se vuelve a medir con la B una vez (todas las tecnicas se estrenan juntas).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal sealed class RocolaOsTecnica
    {
        public string Id, Nombre, Que, Ayuda, Clave;
        public int Orden;
        public Func<string> Motivo;     // el texto ambar de por que esta en gris (null: se puede usar)
    }

    internal static class RocolaOsTecnicas
    {
        private static readonly List<RocolaOsTecnica> lista = new List<RocolaOsTecnica>();
        private static readonly object cerrojo = new object();
        internal static void Registra(RocolaOsTecnica t)
        {
            if (t == null || string.IsNullOrEmpty(t.Id) || string.IsNullOrEmpty(t.Clave)) return;
            lock (cerrojo) { lista.RemoveAll(x => x.Id == t.Id); lista.Add(t); }
        }
        internal static RocolaOsTecnica[] Todas()
        {
            lock (cerrojo) { List<RocolaOsTecnica> l = new List<RocolaOsTecnica>(lista); l.Sort((a, b) => a.Orden != b.Orden ? a.Orden.CompareTo(b.Orden) : string.CompareOrdinal(a.Id, b.Id)); return l.ToArray(); }
        }
        internal static bool Encendida(string clave) { return RocolaOs.AjusteSiNo(clave); }

        // las claves de las tres de este encargo (APAGADAS de fabrica)
        internal const string KMono = "tecnica_mono_bandas", KZumbido = "tecnica_zumbido_mas", KTono = "tecnica_tono_parejo_nuevo";
        // (solo las herramientas de escucha y las pruebas: encender una tecnica dentro del proceso sin tocar rocola_os.txt; null = lo que dice el archivo)
        internal static bool? ForzarMono, ForzarZumbido, ForzarTono;
        internal static bool Mono { get { return ForzarMono ?? Encendida(KMono); } }
        internal static bool ZumbidoMas { get { return ForzarZumbido ?? Encendida(KZumbido); } }
        internal static bool TonoNuevo { get { return ForzarTono ?? Encendida(KTono); } }
        internal static RocolaOsClave[] Claves()
        {
            return new[]
            {
                RocolaOsClave.SiNo(KMono, false, true, "tecnica 3 del billar: pasar a mono sin cancelaciones (por bandas, cuidando la energia); vale desde la siguiente cancion y vuelve a medir la biblioteca con la B"),
                RocolaOsClave.SiNo(KZumbido, false, true, "tecnica 23: quitar tambien el 5.o y el 6.o armonico del zumbido de la corriente (hasta 360 Hz), en las canciones con zumbido medido; vale desde la siguiente cancion"),
                RocolaOsClave.SiNo(KTono, false, true, "tecnica 25: el tono parejo con la medida nueva (el tono de cada cancion se mide al medirla; sin IA); vale desde la siguiente cancion"),
            };
        }

        [ModuleInitializer]
        internal static void RegistraDeEsteEncargo()
        {
            Registra(new RocolaOsTecnica
            {
                Id = "mono_bandas", Orden = 30, Clave = KMono, Nombre = "Pasar a mono sin cancelaciones",
                Que = "Junta izquierda y derecha por bandas, sin que se anulen.",
                Ayuda = "Al pasar a mono, lo que difiere entre los canales (ecos, coros abiertos) se cancela y suena hueco. Esto lo repone por bandas, hasta +3 dB y con cambios lentos. No mueve el volumen. Solo con el Modo billar.",
            });
            Registra(new RocolaOsTecnica
            {
                Id = "zumbido_mas", Orden = 230, Clave = KZumbido, Nombre = "Quitar el zumbido de la corriente, a fondo",
                Que = "Quita también los armónicos 5 y 6 del zumbido (hasta 360 Hz).",
                Ayuda = "Ya se quita siempre el zumbido de 60 Hz y sus 3 primeros armónicos en las canciones donde se midió. Esto añade el 5.º y el 6.º. No mueve el volumen ni el tono; solo actúa en canciones con zumbido.",
            });
            Registra(new RocolaOsTecnica
            {
                Id = "tono_parejo_nuevo", Orden = 250, Clave = KTono, Nombre = "Tono parejo con la medida nueva",
                Que = "Acerca el tono de cada canción al promedio de tu biblioteca.",
                Ayuda = "Corrige el tono de cada canción hacia el promedio de tu biblioteca, a la mitad y hasta 3 dB por banda (sin IA). Es fijo por canción: no mueve el volumen. Se llena conforme se miden las canciones.",
            });
        }
    }

    public partial class Form1
    {
        // la hoja «Tecnicas de procesamiento avanzadas» de la seccion Billar: una tarjeta ancha, un interruptor por tecnica (con su descripcion al pasar el raton)
        private UnicaHoja UnicaBillarHojaTecnicas(UnicaCtx u)
        {
            Color cTec = Color.FromArgb(255, 196, 120);
            List<UnicaFila> filas = new List<UnicaFila>();
            filas.Add(UnicaFilas.Texto(() => "Cada técnica se enciende por separado y vale desde la siguiente canción. Apagadas, todo suena como siempre. Pasa el ratón por un interruptor (o muévete con las flechas) para leer qué hace."));
            foreach (RocolaOsTecnica t in RocolaOsTecnicas.Todas())
            {
                RocolaOsTecnica tt = t;
                filas.Add(UnicaFilas.Interruptor(tt.Nombre, tt.Que, () => RocolaOs.AjusteSiNo(tt.Clave), v => UnicaTecnicaPon(tt.Clave, v), fabrica: false, clave: tt.Clave, motivo: tt.Motivo, ayuda: tt.Ayuda));
            }
            return new UnicaHoja
            {
                Titulo = "Técnicas de procesamiento avanzadas",
                Tarjetas = new[] { UnicaTarjeta.Nueva("TÉCNICAS", cTec, -1, filas.ToArray()) },
            };
        }
        private static void UnicaTecnicaPon(string clave, bool v)
        {
            if (RocolaOs.PonAjuste(clave, v ? "1" : "0")) { RocolaOs.Apunta("ventana", "Técnicas: " + clave + "=" + (v ? "1" : "0")); RocolaOsBillar2.Precalienta(44100); }
        }
    }
}
