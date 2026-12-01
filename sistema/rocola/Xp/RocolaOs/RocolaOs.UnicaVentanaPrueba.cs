// ROCOLA OS (ventana unica de ajustes): LA ORDEN DE PRUEBA.
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-unica [VOLCADO.txt]
// Sin que nadie pulse nada, arma la ventana (una Hoja sin mostrar) con todas las secciones registradas, cada pestana y cada hoja interior, y comprueba:
// que ninguna fila se sale de su tarjeta ni ninguna tarjeta de la zona, que ningun nombre, descripcion, valor ni boton se corta (se mide con la letra
// de verdad), que cada clave declarada existe (rocola_os.txt: la declara una funcion; rocola_config.txt: la guarda XP), y, mando por mando, que PONER y
// luego LEER devuelve lo puesto y que al final todo queda como estaba. Tambien «dejar todo como de fabrica» (que no toque lo que dice que no) y que cada
// mando declare su valor de fabrica (los que no, salen como AVISO). Escribe BIEN/MAL por comprobacion y sale con 0 si ninguna esta mal. Con un
// argumento vuelca el arbol entero (seccion > pestana > tarjeta > fila, con su tipo, su clave, su valor y su valor de fabrica).
// El Form1 es uno sin construir (GetUninitializedObject): basta para las variables de XP que tocan los mandos; lo de la interfaz viva, no.
// NOTA: la orden corre en el inicializador de este archivo, asi que solo ve las secciones de archivos que van ANTES por orden alfabetico (este se
// llama «...UnicaVentanaPrueba» para ir despues de RocolaOs.UnicaSonido.cs, UnicaBocinas.cs, UnicaSpotify.cs...); las que falten salen «(falta)».
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Rocola.Nativo;

namespace Rocola
{
    internal static class RocolaOsUnicaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-unica", Corre); }

        private static int bien, mal, avisos;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static void Aviso(string que) { Console.WriteLine("AVISO " + que); avisos++; }

        private static int Corre(string[] a)
        {
            StringBuilder arbol = new StringBuilder();
            Si("Rocola OS encendido (hay que correr con ROCOLA_OS=1: sin el no se guardan las claves de rocola_os.txt)", RocolaOs.Activo);
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            Form1.UnicaVentana v = new Form1.UnicaVentana(f);
            try
            {
                Form1.UnicaSeccion[] secs = v.Secs;
                Si("hay " + secs.Length + " secciones en la columna: " + string.Join(", ", Array.ConvertAll(secs, s => s.Nombre + (s.Falta ? " (falta)" : ""))), secs.Length == 8);
                Si("las luces de estado dicen algo: " + string.Join(" | ", v.LucesTexto), v.LucesTexto.Count == 4 && v.LucesTexto.TrueForAll(t => !string.IsNullOrEmpty(t)));
                string cfg = null;
                try { cfg = f.UnicaTextoConfig(); } catch (Exception ex) { Aviso("no se pudo armar el texto de rocola_config.txt (" + ex.GetType().Name + "): las claves de XP no se comprueban"); }

                // ---- 1) recorrer: cada seccion, cada pestana, cada hoja interior (se anota cada mando y su valor)
                Dictionary<Form1.UnicaMando, int> antes = new Dictionary<Form1.UnicaMando, int>();
                List<Form1.UnicaMando> todos = new List<Form1.UnicaMando>();
                for (int i = 0; i < secs.Length; i++)
                {
                    Form1.UnicaSeccion s = secs[i];
                    arbol.Append(s.Nombre).Append(s.Falta ? "  (falta)" : "").Append('\n');
                    if (s.Falta) continue;
                    for (int p = 0; p < s.NumPestanas; p++)
                    {
                        v.VaASeccion(i); v.VaAPestana(p);
                        Pagina(v, s.Nombre + (s.Pestanas != null && s.Pestanas.Length > 0 ? " > " + s.Pestanas[p] : ""), arbol, cfg, antes, todos);
                    }
                    if (s.Hojas != null)
                        foreach (string h in s.Hojas)
                        {
                            v.VaASeccion(i); v.VaAPestana(0); v.Abre(h);
                            Si(s.Nombre + " > hoja «" + h + "» se abre (la barra dice «" + v.Dlg.Text + "»)", v.HojaAbierta == h && v.Dlg.Text.EndsWith(" · " + v.TituloActual));
                            Pagina(v, s.Nombre + " > [" + h + "]", arbol, cfg, antes, todos);
                            v.Vuelve();
                            Si(s.Nombre + " > hoja «" + h + "»: «‹» vuelve a la seccion", v.HojaAbierta == null);
                        }
                    v.VaASeccion(i);
                }

                // ---- 2) PONER y LEER, mando por mando
                int probados = 0;
                foreach (Form1.UnicaMando m in todos)
                {
                    int orig;
                    try { orig = m.Valor(); } catch (Exception ex) { Si("«" + m.Nombre + "»: leer fallo (" + ex.GetType().Name + ")", false); continue; }
                    bool todo = true; string dice = "";
                    foreach (int val in m.ValoresDePrueba())
                    {
                        try { m.Establece(val); int got = m.Valor(); if (got != val) { todo = false; dice += " puso " + val + " y leyo " + got + ";"; } }
                        catch (Exception ex) { todo = false; dice += " puso " + val + " y fallo (" + ex.GetType().Name + ");"; }
                    }
                    try { m.Establece(orig); } catch { }
                    Si("PONER y LEER de «" + m.Nombre + "»" + (m.Clave != null ? " (" + m.Clave + ")" : m.ClaveConfig != null ? " (" + m.ClaveConfig + ")" : "") + ":" + (todo ? " igual" : dice), todo);
                    probados++;
                }
                Si("se probaron " + probados + " mandos", probados > 20);
                bool igual = true;
                foreach (KeyValuePair<Form1.UnicaMando, int> kv in antes)
                {
                    int ahora = kv.Key.Valor();
                    if (ahora != kv.Value) { igual = false; Console.WriteLine("      («" + kv.Key.Nombre + "»: era " + kv.Value + " y ahora " + ahora + ")"); }
                }
                Si("al final todo quedo como estaba (" + antes.Count + " mandos comparados)", igual);

                // ---- 3) «dejar todo como de fabrica»
                int vol0 = SalidaNueva.VolumenDb; bool mudo0 = SalidaNueva.Mudo;
                SalidaNueva.UnicaPon(-17, true);   // algo que no es de fabrica: «todo de fabrica» NO debe tocarlo
                int cambio = Form1.RocolaOsUnicaDejaDeFabrica(f);
                bool todasFab = true; int conFab = 0;
                foreach (Form1.UnicaMando m in todos)
                    if (!m.NoDeFabrica && m.Fabrica.HasValue)
                    {
                        conFab++;
                        if (m.Valor() != m.Fabrica.Value) { todasFab = false; Console.WriteLine("      («" + m.Nombre + "» quedo en " + m.Valor() + " y su fabrica es " + m.Fabrica.Value + ")"); }
                    }
                Si("dejar todo de fabrica: " + conFab + " mandos quedan en su valor de fabrica (cambio " + cambio + ")", todasFab && conFab > 10);
                Si("dejar todo de fabrica NO toca el volumen ni el silencio (siguen en -17 dB y en silencio)", SalidaNueva.VolumenDb == -17 && SalidaNueva.Mudo);
                int otra = Form1.RocolaOsUnicaDejaDeFabrica(f);
                Si("dejar todo de fabrica otra vez no cambia nada (devolvio " + otra + ")", otra == 0);
                SalidaNueva.UnicaPon(vol0, mudo0);
                foreach (KeyValuePair<Form1.UnicaMando, int> kv in antes) { try { kv.Key.Establece(kv.Value); } catch { } }
                bool vuelto = true;
                foreach (KeyValuePair<Form1.UnicaMando, int> kv in antes) if (kv.Key.Valor() != kv.Value) vuelto = false;
                Si("se restauro lo de antes de la prueba (todos los mandos)", vuelto);
                v.AlCerrar();
            }
            finally { v.Dispose(); }
            Console.WriteLine();
            Console.WriteLine((mal == 0 ? "TODO BIEN: " : "FALLAN: ") + bien + " bien, " + mal + " mal, " + avisos + " avisos");
            if (a.Length > 0)
            {
                try { File.WriteAllText(a[0], arbol.ToString(), new UTF8Encoding(false)); Console.WriteLine("arbol en " + a[0]); }
                catch (Exception ex) { Console.WriteLine("no se pudo escribir " + a[0] + ": " + ex.Message); }
            }
            return mal == 0 ? 0 : 1;
        }

        // las comprobaciones de una pagina armada (con su visor, sus tarjetas y sus filas)
        private static void Pagina(Form1.UnicaVentana v, string que, StringBuilder arbol, string cfg, Dictionary<Form1.UnicaMando, int> antes, List<Form1.UnicaMando> todos)
        {
            v.Latido(true);
            Grupo cont = v.Cont;
            bool dentro = true, sinTraslape = true, filasDentro = true; string dice = "";
            List<string> cortes = new List<string>();
            arbol.Append("  ").Append(que).Append("  [zona ").Append(cont.Width).Append('x').Append(cont.Height).Append(" en un visor de ").Append(v.Visor.Width).Append('x').Append(v.Visor.Height).Append("]\n");
            for (int i = 0; i < v.Tarjetas.Count; i++)
            {
                Form1.UnicaTarjeta t = v.Tarjetas[i];
                Rectangle b = ((IPieza)t.Pieza).Caja.Bounds;
                if (b.X < 0 || b.Y < 0 || b.Right > cont.Width || b.Bottom > cont.Height) { dentro = false; dice += " [tarjeta «" + t.Titulo + "» " + b + " fuera de la zona]"; }
                for (int j = i + 1; j < v.Tarjetas.Count; j++)
                    if (b.IntersectsWith(((IPieza)v.Tarjetas[j].Pieza).Caja.Bounds)) { sinTraslape = false; dice += " [«" + t.Titulo + "» se traslapa con «" + v.Tarjetas[j].Titulo + "»]"; }
                if (!string.IsNullOrEmpty(t.Titulo) && 28 + v.AnchoTituloTarjeta(t.Titulo) + 16 > b.Width) cortes.Add("el titulo de la tarjeta «" + t.Titulo + "» no cabe en " + b.Width + " px");
                arbol.Append("    tarjeta «").Append(t.Titulo).Append("» col ").Append(t.Col).Append(' ').Append(b.Width).Append('x').Append(b.Height).Append(" en (").Append(b.X).Append(',').Append(b.Y).Append(")\n");
                for (int k = 0; k < t.Pieza.Controls.Count; k++)
                {
                    IPieza p = t.Pieza.Controls[k]; Rectangle pb = p.Caja.Bounds;
                    if (!p.Caja.VisiblePropio) continue;
                    if (pb.X < 0 || pb.Y < 0 || pb.Right > b.Width || pb.Bottom > b.Height - 6) { filasDentro = false; dice += " [una pieza de «" + t.Titulo + "» " + pb + " se sale de su tarjeta " + b.Width + "x" + b.Height + "]"; }
                }
                foreach (Form1.UnicaFila fila in t.Filas)
                {
                    if (fila == null) continue;
                    foreach (string pr in fila.Problemas()) cortes.Add(pr);
                    arbol.Append("      ").Append(fila.Describe()).Append('\n');
                    Form1.UnicaMando m = fila as Form1.UnicaMando;
                    if (m == null) continue;
                    todos.Add(m);
                    try { antes[m] = m.Valor(); } catch { }
                    if (m.Clave != null) Si("«" + m.Nombre + "»: la clave de rocola_os.txt «" + m.Clave + "» esta declarada", RocolaOs.ClaveDe(m.Clave) != null);
                    if (m.ClaveConfig != null && cfg != null) Si("«" + m.Nombre + "»: la clave de rocola_config.txt «" + m.ClaveConfig + "» la guarda XP", cfg.StartsWith(m.ClaveConfig + "=") || cfg.Contains("\n" + m.ClaveConfig + "="));
                    if (!m.Fabrica.HasValue) { if (!m.NoDeFabrica) Aviso("«" + m.Nombre + "» (" + que + ") no declara su valor de fabrica"); continue; }
                    int fab = m.Fabrica.Value, mn = int.MaxValue, mx = int.MinValue;
                    foreach (int x in m.ValoresDePrueba()) { mn = Math.Min(mn, x); mx = Math.Max(mx, x); }
                    Si("«" + m.Nombre + "»: su valor de fabrica " + fab + " esta en su rango " + mn + ".." + mx, fab >= mn && fab <= mx);
                    RocolaOsClave c = m.Clave != null ? RocolaOs.ClaveDe(m.Clave) : null;
                    int dd;
                    // (los minutos de la noche valen 30 y la fila habla de medias horas: se comprueba en la hoja del 22:30)
                    if (c != null && m.Clave != "noche_desde_min" && int.TryParse(c.DeFabrica, out dd)) Si("«" + m.Nombre + "»: su valor de fabrica " + fab + " es el de la clave " + m.Clave + " (" + c.DeFabrica + ")", dd == fab);
                }
            }
            Si(que + ": ninguna tarjeta se sale de la zona ni se traslapa" + (dentro && sinTraslape ? "" : dice), dentro && sinTraslape);
            Si(que + ": ninguna pieza se sale de su tarjeta" + (filasDentro ? "" : dice), filasDentro);
            Si(que + ": ningun nombre, descripcion, valor ni boton se corta" + (cortes.Count == 0 ? "" : ": " + string.Join("; ", cortes)), cortes.Count == 0);
            bool cabe = cont.Height <= v.Visor.Height;
            Console.WriteLine("      " + que + ": " + (cabe ? "cabe sin desplazar (" + cont.Height + " de " + v.Visor.Height + " px)" : "NO cabe: pide " + cont.Height + " px de " + v.Visor.Height + " (se desplaza)"));
        }
    }
}
