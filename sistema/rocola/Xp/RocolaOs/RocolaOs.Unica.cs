// ROCOLA OS (rediseno de los ajustes, 1-12-2026; REDISENO_AJUSTES/PROPUESTA.md y maqueta-ventana-unica.html): LA VENTANA UNICA DE AJUSTES, EL MARCO.
// Una sola ventana (Ctrl+F3), la UNICA de ajustes del dueno: desde el 1-12-2026 sustituye a la de XP (Codigo/Form1.Ajustes.cs, borrada) y a la de
// Rocola OS (Ctrl+F4, que ya no existe). Ctrl+F3 la abre siempre, con o sin ROCOLA_OS (gancho g655 en Codigo/Form1.cs, ProcessCmdKey).
//
// COMO SE HACE UNA SECCION (lo que tienen que leer los demas programadores). Todo es «partial class Form1»: en tu archivo RocolaOs.UnicaXxx.cs
//     [ModuleInitializer] internal static void RocolaOsUnicaRegistraBocinas()
//     {
//         UnicaRegistra(new UnicaSeccion {
//             Id = "bocinas", Nombre = "Bocinas", Orden = 20, Color = Color.FromArgb(255, 196, 120),
//             Subtitulo = "Por donde sale el sonido y como comprobarlo.",
//             Pestanas = null,                                   // o new[] { "Dia y noche", "Clima" }: Tarjetas recibe el numero de la pestana
//             Hojas = new[] { "medir" },                         // nombres de sus hojas interiores (las abre un boton con u.Abre("medir"))
//             Tarjetas = (f, u, pestana) => new[] {
//                 UnicaTarjeta.Nueva("VOLUMEN", Color.FromArgb(120, 230, 165), 0,              // 0 = columna izquierda, 1 = derecha, -1 = ancha
//                     UnicaFilas.Interruptor("Silencio", "El mismo de la tecla de silencio.", () => f.Mudo, v => f.Mudo = v, fabrica: false, clave: "volumen_mudo"),
//                     UnicaFilas.Deslizador("Cuanto", null, 0, 100, () => f.Algo, v => f.Algo = v, v => v + " %", fabrica: 50, claveConfig: "algo"),
//                     UnicaFilas.Botones(UnicaFilas.Boton("Probar", () => f.Prueba()), UnicaFilas.Boton("Mas…", () => u.Abre("medir")))) },
//             Hoja = (f, u, nombre) => new UnicaHoja { Titulo = "Medir el convertidor", Tarjetas = new[] { /* tarjetas, igual */ } },
//         });
//     }
// Una tarjeta es un titulo, un color y una lista de FILAS; el marco las coloca solo (la tarjeta crece lo que haga falta; si el contenido pasa del
// alto se desplaza con la rueda, RePag/AvPag, o al tabular) y apunta en la bitacora («ventana-unica») lo que no cabe. Las filas, en UnicaFilas:
//   Interruptor(nombre, descripcion, lee, pon, ...)     la pastilla con su nombre y UN renglon que dice que hace
//   Deslizador(nombre, descripcion, min, max, lee, pon, texto, ...)   nombre y valor (en el color de la tarjeta), la barra, descripcion; compacto: true = una sola linea
//   Eleccion(nombre, descripcion, opciones, lee, pon, ...)            una fila de botones, uno elegido
//   Botones(Boton(texto, accion), ...)                  de uno a cinco botones iguales (el texto puede ser una funcion; gris con una funcion)
//   Texto(() => texto, () => UnicaLuz.Bien)             uno o dos renglones, con una luz opcional delante; el texto se vuelve a leer cada 0,5 s
//   Lista(filas, () => items, lee, pon)                 renglones elegibles (izquierda, derecha tenue); lee y pon nulos: solo se ve
//   Pieza(alto, ancho => new UnicaPiezaViva { ... })    cualquier pieza de hoy (CurvaEqView...) con su alto y lo que hace cada 0,5 s
// Cada fila de mando (interruptor, deslizador, eleccion) lleva LEE y PON (los mismos que usa el mando de hoy), y opcionalmente: clave (la de
// rocola_os.txt), claveConfig (el nombre en rocola_config.txt; los dos solo para la prueba), fabrica (su valor de fabrica: «Dejar todo como de
// fabrica» recorre las filas y lo pone con su PON; nulo = no declarado), noDeFabrica: true (que esa fila no la toque), motivo (una funcion que
// devuelve el texto ambar de por que esta en gris, o null si se puede usar) y nuevo: true (la etiqueta NUEVO). Cada 0,5 s el marco vuelve a
// llamar a LEE de cada fila y solo repinta lo que cambio (asi se ve un cambio hecho desde fuera: los botones de volumen).
// u (UnicaCtx): u.Abre(nombre) abre una hoja interior (se vuelve con «‹ Seccion» o Escape), u.Reconstruye() la vuelve a armar, u.Refresca() vuelve a leer todo ya, u.Cambio() apunta
// que algo cambio (el cierre guarda y avisa; las filas ya lo hacen solas).
// Si una seccion aun no existe, el marco la deja en la columna en gris («Falta»). El orden de las secciones es Orden.
// HOJAS: sus tarjetas se arman con el mismo formato (UnicaHoja.Tarjetas); AlSalir se llama al salir de la hoja o de la ventana.
// PRUEBA: `ROCOLA_OS=1 ROCOLA_DATOS=... ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-unica [volcado.txt]` recorre todo lo registrado.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        // ================================================================== lo que declara una seccion
        internal enum UnicaLuz { Ninguna = 0, Bien = 1, Aviso = 2, Mal = 3 }   // (Mal, rojo: el disco sin revisar y lo aprendido casi lleno, la 48.1)

        internal sealed class UnicaSeccion
        {
            public string Id, Nombre, Subtitulo;
            public string NombreCorto;      // (4-12-2026) el de la columna, si el nombre no cabe en ella (148 px)
            public int Orden;
            public Color Color = Color.FromArgb(120, 230, 165);
            public Func<Color?> ColorVivo;  // (3-12-2026) la barrita de la columna con la luz de su estado (cada 2 s); null: su Color
            public string[] Pestanas;       // null o vacio: sin pestanas
            public string[] Hojas;          // los nombres de sus hojas interiores
            public string[] HojasPrestadas; // (la 57) hojas de OTRA seccion que esta tambien abre (el boton «Medir…» de una tecnica): no se buscan aqui otra vez
            public bool Falta;              // (la pone el marco a las que aun no se arman)
            public Func<Form1, UnicaCtx, int, UnicaTarjeta[]> Tarjetas;
            public Func<Form1, UnicaCtx, string, UnicaHoja> Hoja;
            public Action<Form1> AlCerrar;  // la ventana se cierra
            internal int NumPestanas { get { return Pestanas == null || Pestanas.Length == 0 ? 1 : Pestanas.Length; } }
        }

        internal sealed class UnicaHoja
        {
            public string Titulo, Subtitulo;
            public UnicaTarjeta[] Tarjetas;
            public Action<Form1> AlSalir;
        }

        internal sealed class UnicaTarjeta
        {
            public string Titulo;
            public Color Acento;
            public int Col;                 // 0 izquierda, 1 derecha, -1 ancha
            public bool Plana;              // (AR, 4-12-2026) sin tarjeta alrededor ni titulo: las filas ocupan todo el ancho desde arriba (el gestor de archivos)
            public UnicaFila[] Filas;
            internal Grupo Pieza;           // (la tarjeta: la arma el marco)
            internal int Alto;
            public static UnicaTarjeta Nueva(string titulo, Color acento, int col, params UnicaFila[] filas)
            { return new UnicaTarjeta { Titulo = titulo, Acento = acento, Col = col, Filas = filas }; }
        }

        // ================================================================== el registro
        private static readonly List<UnicaSeccion> unicaSecciones = new List<UnicaSeccion>();
        private static readonly object unicaCerrojo = new object();

        // Registra (o reemplaza, si el Id ya estaba) una seccion. Para ModuleInitializer.
        internal static void UnicaRegistra(UnicaSeccion s)
        {
            if (s == null || string.IsNullOrEmpty(s.Id)) return;
            lock (unicaCerrojo) { unicaSecciones.RemoveAll(x => x.Id == s.Id); unicaSecciones.Add(s); }
        }

        // Las secciones de la maqueta: las que aun no se registraron salen en gris.
        private static readonly string[][] unicaPrevistas =
        {
            new[] { "sonido", "Sonido", "10", "120,230,165" }, new[] { "bocinas", "Bocinas", "20", "255,196,120" }, new[] { "billar", "Billar", "30", "120,190,255" },
            new[] { "spotify", "Spotify", "40", "29,185,84" }, new[] { "cielo", "Cielo", "50", "140,220,232" }, new[] { "pantalla", "Pantalla", "60", "178,152,255" },
            new[] { "equipo", "Equipo", "70", "255,150,190" }, new[] { "archivos", "Archivos", "80", "255,196,120" },
        };

        internal static UnicaSeccion[] UnicaTodas()
        {
            lock (unicaCerrojo)
            {
                List<UnicaSeccion> l = new List<UnicaSeccion>(unicaSecciones);
                foreach (string[] p in unicaPrevistas)
                    if (!l.Exists(x => x.Id == p[0]))
                    {
                        string[] c = p[3].Split(',');
                        l.Add(new UnicaSeccion { Id = p[0], Nombre = p[1], Orden = int.Parse(p[2]), Color = Color.FromArgb(int.Parse(c[0]), int.Parse(c[1]), int.Parse(c[2])),
                            Subtitulo = "Esta seccion aun no esta armada.", Falta = true });
                    }
                l.Sort((a, b) => a.Orden.CompareTo(b.Orden));
                return l.ToArray();
            }
        }

        // ================================================================== lo que reciben las secciones
        internal sealed class UnicaCtx
        {
            internal Form1 F;
            internal Hoja Dlg;
            internal Rocola.Nativo.Letra FTit, FSub, FNom, FVal, FDes, FBot, FRiel;
            internal Color CTexto = Color.FromArgb(222, 230, 250), CTenue = Color.FromArgb(138, 149, 182), CApagado = Color.FromArgb(96, 104, 128),
                CFondo = Color.FromArgb(11, 14, 32), CAviso = Color.FromArgb(255, 196, 96), COk = Color.FromArgb(120, 230, 165), CCorrido = Color.FromArgb(170, 180, 212);
            internal Action<string> AbreFn;
            internal Action ReconstruyeFn, RefrescaFn, VuelveFn;
            internal bool Hubo;                    // algo cambio con la ventana abierta
            public void Abre(string hoja) { if (AbreFn != null) AbreFn(hoja); }
            public void Vuelve() { if (VuelveFn != null) VuelveFn(); }   // sale de la hoja interior en que esta, un paso (como «‹ Seccion» o Escape)
            public void Reconstruye() { if (ReconstruyeFn != null) ReconstruyeFn(); }
            public void Cambio() { Hubo = true; }
            // lo que el dueno toco con la ventana abierta (el nombre del mando y su ultimo valor), para apuntarlo UNA vez al cerrar: quien mira la
            // bitacora (o la memoria USB) ve que se movio (la ventana vieja lo apuntaba mando a mando; al derribarla se perdio)
            internal readonly List<string> TocadosOrden = new List<string>();
            internal readonly Dictionary<string, int> Tocados = new Dictionary<string, int>();
            internal void Tocado(string nombre, int valor)
            {
                if (string.IsNullOrEmpty(nombre)) return;
                if (!Tocados.ContainsKey(nombre)) TocadosOrden.Add(nombre);
                Tocados[nombre] = valor;
            }
            internal string TocadosTexto()
            {
                if (TocadosOrden.Count == 0) return null;
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                foreach (string n in TocadosOrden) { if (sb.Length > 0) sb.Append("; "); if (sb.Length > 600) { sb.Append("…"); break; } sb.Append(n).Append(" = ").Append(Tocados[n]); }
                return sb.ToString();
            }
            public void Refresca() { if (RefrescaFn != null) RefrescaFn(); }
            // (la 55, TEA) LA DESCRIPCION AL PASAR EL RATON: una fila que trae `ayuda` (el texto largo de lo que hace un mando) la muestra en el pie de la
            // ventana mientras el raton esta encima o el mando tiene el foco; null la quita. Sirve para cualquier fila de interruptor.
            internal Action<string> AyudaFn;
            public void Ayuda(string texto) { if (AyudaFn != null) AyudaFn(texto); }
        }

        // ================================================================== DEJAR TODO COMO DE FABRICA (lo usara el boton de Equipo)
        // Recorre las filas de mando de todas las secciones (sus pestanas y sus hojas) que declaran valor de fabrica y no se excluyen, y le pone
        // a cada una el suyo con su PON. Devuelve cuantas cambio. Sin ventana: arma las filas con un contexto vacio.
        internal static int RocolaOsUnicaDejaDeFabrica(Form1 f)
        {
            int n = 0;
            UnicaCtx u = new UnicaCtx { F = f };
            foreach (UnicaFila fila in UnicaTodasLasFilas(f, u))
            {
                UnicaMando m = fila as UnicaMando;
                if (m == null || m.NoDeFabrica || !m.Fabrica.HasValue) continue;
                try { if (m.Valor() != m.Fabrica.Value) { m.Establece(m.Fabrica.Value); n++; } }
                catch (Exception ex) { RocolaOs.Falla("ventana-unica", "dejar de fabrica «" + m.Nombre + "»", ex); }
            }
            return n;
        }

        // Todas las filas que declaran las secciones registradas: cada pestana y cada hoja interior (y las que abren esas). Con la seccion armada
        // de nuevo cada vez: son objetos sueltos, sin piezas.
        internal static List<UnicaFila> UnicaTodasLasFilas(Form1 f, UnicaCtx u)
        {
            List<UnicaFila> l = new List<UnicaFila>();
            foreach (UnicaSeccion s in UnicaTodas())
            {
                if (s.Falta) continue;
                if (s.Tarjetas != null)
                    for (int p = 0; p < s.NumPestanas; p++) AnadeFilas(l, s.Tarjetas(f, u, p));
                if (s.Hojas != null && s.Hoja != null)
                    foreach (string h in s.Hojas) { UnicaHoja uh = s.Hoja(f, u, h); if (uh != null) AnadeFilas(l, uh.Tarjetas); }
            }
            return l;
        }
        private static void AnadeFilas(List<UnicaFila> l, UnicaTarjeta[] ts)
        {
            if (ts == null) return;
            foreach (UnicaTarjeta t in ts) if (t != null && t.Filas != null) foreach (UnicaFila fila in t.Filas) if (fila != null) l.Add(fila);
        }
    }
}
