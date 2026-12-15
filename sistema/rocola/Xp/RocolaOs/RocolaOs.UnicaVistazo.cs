// (la 55, encargo FV4, 14-12-2026) F9 de AGENTS.md (9-12-2026): EL ESTADO DE UN VISTAZO. Con la clave ajustes_vistazo (apagada de fabrica), Ctrl+F3
// abre en «De un vistazo»: una tarjeta ancha con lo importante (el sonido, Spotify, el disco, lo aprendido, la memoria, la version y cuantas canciones
// faltan por medir), cada renglon con su luz y al dia (lo refresca el latido de la ventana, 0,5 s). No es una seccion: es el primer boton de la
// columna, encima de las secciones (que bajan un lugar); el telefono no cambia. Ctrl+RePag desde la primera seccion vuelve aqui; Ctrl+AvPag, a ella.
// Aqui tambien lo que F8 y F9 comparten con el marco (RocolaOs.UnicaVentana.cs): la pagina especial, la columna y el teclado.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        internal sealed partial class UnicaVentana
        {
            private int railDesde = -1;
            private int RailDesde { get { if (railDesde < 0) railDesde = RocolaOsFv4.Vistazo ? 1 : 0; return railDesde; } }
            private UnicaBotonSeccion botonVistazo;
            private static readonly Color ColorVistazo = Color.FromArgb(120, 190, 255);

            // al final de ArmaMarco: lo que piden las claves de hoy
            private void ArmaExtras()
            {
                if (RailDesde == 1) PonBotonVistazo();
                if (RocolaOsFv4.Buscar) PonCaja(true);
            }
            private void PonBotonVistazo()
            {
                botonVistazo = new UnicaBotonSeccion("De un vistazo", ColorVistazo, false, fNom);
                botonVistazo.SetBounds(10, 58, 148, 38);
                ((IPieza)botonVistazo).Caja.Name = "UnicaSeccion:vistazo";
                botonVistazo.Elige += delegate { IrAVistazo(); };
                rail.Controls.Add(botonVistazo);
            }
            // si alguien enciende o apaga F8 o F9 con la ventana abierta (las dos estan en Equipo > Hora y reinicio)
            private void LatidoExtras()
            {
                try
                {
                    bool v = RocolaOsFv4.Vistazo, b = RocolaOsFv4.Buscar, rehace = false;
                    if (v != (botonVistazo != null))
                    {
                        railDesde = v ? 1 : 0;
                        for (int i = 0; i < botones.Count; i++) botones[i].SetBounds(10, 58 + (i + railDesde) * 43, 148, 38);
                        if (v) PonBotonVistazo();
                        else
                        {
                            rail.Controls.Remove(botonVistazo); ((IPieza)botonVistazo).Caja.Desecha(null); botonVistazo = null;
                            if (especial == EspVistazo) especial = 0;
                        }
                        rehace = true;
                    }
                    if (b != (caja != null)) { PonCaja(b); rehace = true; }
                    if (rehace) Pagina();
                }
                catch (Exception ex) { RocolaOs.Falla("ventana-unica", "encender o apagar F8 o F9", ex); }
            }
            private void MarcaExtras() { if (botonVistazo != null) botonVistazo.Activa = especial == EspVistazo; }

            // donde abre: con «donde» (quien abre la ventana pide un sitio) o ROCOLA_VENTANA_UNICA_VA de una seccion, alli; si no, «De un vistazo» si esta
            // encendida. Para las capturas: ROCOLA_VENTANA_UNICA_VA=vistazo o =buscar:noche
            private void EligeAlAbrir(string donde, string va)
            {
                if (donde != null) return;
                if (!string.IsNullOrEmpty(va) && va.StartsWith("buscar:", StringComparison.Ordinal))
                {
                    if (caja == null) return;
                    string t = va.Substring(7); caja.Pon(t);
                    string q = UnicaNormaliza(t);
                    if (q.Trim().Length >= 2) PreparaBusqueda(t, q);
                    return;
                }
                if (botonVistazo != null && (string.IsNullOrEmpty(va) || va == "vistazo")) { sec = 0; pest = 0; pila.Clear(); especial = EspVistazo; }
            }
            private void IrAVistazo()
            {
                if (especial == EspVistazo) return;
                SalirDeLaHoja(); DejaEspecial();
                sec = 0; pest = 0; pila.Clear(); focoAlAbrir.Clear(); especial = EspVistazo;
                Pagina();
            }
            private void DejaEspecial()
            {
                if (especial == EspBusca) { buscado = ""; if (caja != null) caja.Pon(""); }
                especial = 0;
            }

            // el teclado: true si fue nuestro
            private bool AlTeclaExtra(PulsoTecla ke)
            {
                if (ke.KeyData == (Tecla.Control | Tecla.F) && caja != null) { Hoja.PonFoco(caja, true); return true; }
                if (ke.KeyData == Tecla.Escape && especial == EspBusca)
                {
                    if (caja != null) caja.Pon("");
                    Restaura();
                    if (caja != null) Hoja.PonFoco(caja, true);
                    return true;
                }
                if (ke.KeyData == (Tecla.Control | Tecla.PageDown) && especial == EspVistazo) { VaASeccion(0); return true; }
                if (ke.KeyData == (Tecla.Control | Tecla.PageUp) && especial == 0 && sec == 0 && botonVistazo != null) { IrAVistazo(); return true; }
                return false;
            }

            // ---------------------------------------------------------------- la pagina especial de ahora
            private UnicaTarjeta[] TarjetasEspeciales() { return especial == EspBusca ? TarjetasBusca() : TarjetasVistazo(); }
            private string TituloEspecial() { return especial == EspBusca ? "Buscar" : "De un vistazo"; }
            private string SubtituloEspecial()
            {
                if (especial == EspBusca)
                {
                    if (hallados.Count == 0) return "Nada con «" + buscado.Trim() + "». Esc vuelve a donde estabas.";
                    return (halladosTotal == 1 ? "Un ajuste" : halladosTotal + " ajustes") + " con «" + buscado.Trim() + "». Elige uno y te lleva a su mando; Esc vuelve.";
                }
                return "Lo importante de la rocola ahora. Se pone al día solo.";
            }

            private UnicaTarjeta[] TarjetasVistazo()
            {
                return new[]
                {
                    UnicaTarjeta.Nueva("DE UN VISTAZO", ColorVistazo, -1,
                        UnicaFilas.Texto(() => { UnicaLuz l; return UnicaEstadoSonido(out l); }, () => { UnicaLuz l; UnicaEstadoSonido(out l); return l; }),
                        UnicaFilas.Texto(() => { UnicaLuz l; return UnicaEstadoSpotify(out l); }, () => { UnicaLuz l; UnicaEstadoSpotify(out l); return l; }),
                        UnicaFilas.Texto(() => { UnicaLuz l; return UnicaEstadoDisco(out l); }, () => { UnicaLuz l; UnicaEstadoDisco(out l); return l; }),
                        UnicaFilas.Texto(() => { UnicaLuz l; return UnicaEstadoAprendido(out l); }, () => { UnicaLuz l; UnicaEstadoAprendido(out l); return l; }),
                        UnicaFilas.Texto(() => { UnicaLuz l; return UnicaVistazoMemoria(out l); }, () => { UnicaLuz l; UnicaVistazoMemoria(out l); return l; }),
                        UnicaFilas.Texto(() => "Versión: " + UnicaEstadoSistema()),
                        UnicaFilas.Texto(() => { UnicaLuz l; return UnicaVistazoMedir(out l); }, () => { UnicaLuz l; UnicaVistazoMedir(out l); return l; })),
                    UnicaTarjeta.Nueva("ESTA PÁGINA", ColorVistazo, -1,
                        UnicaFilas.Texto(() => "Sale al abrir porque está encendido «Estado de un vistazo» (Equipo › Hora y reinicio). Ctrl+AvPag va a la primera sección.")),
                };
            }
        }

        // ---------------------------------------------------------------- los renglones propios de «De un vistazo»
        private static long vistazoMemMs = long.MinValue / 2; private static string vistazoMemTexto = "Memoria: no se sabe."; private static UnicaLuz vistazoMemLuz = UnicaLuz.Ninguna;
        // la memoria: lo que usa la rocola (VmRSS) y lo libre del equipo (MemAvailable de MemTotal); se lee cuando mucho cada 2 s
        private static string UnicaVistazoMemoria(out UnicaLuz luz)
        {
            long ahora = Environment.TickCount64;
            if (ahora - vistazoMemMs >= 2000)
            {
                vistazoMemMs = ahora;
                try
                {
                    Dictionary<string, long> m = RocolaOsDiagMemoria.LeeMeminfo(File.ReadAllText("/proc/meminfo"));
                    long total, libre, rss = -1;
                    m.TryGetValue("MemTotal", out total); m.TryGetValue("MemAvailable", out libre);
                    try
                    {
                        foreach (string ln in File.ReadAllLines("/proc/self/status"))
                            if (ln.StartsWith("VmRSS:", StringComparison.Ordinal)) { string[] pp = ln.Substring(6).Trim().Split(' '); long.TryParse(pp[0], out rss); break; }
                    }
                    catch { }
                    if (total > 0)
                    {
                        string t = "Memoria: " + (rss > 0 ? "la rocola usa " + UnicaVistazoMb(rss) + "; " : "") + "libres " + UnicaVistazoMb(libre) + " de " + UnicaVistazoMb(total) + ".";
                        double fr = (double)libre / total;
                        vistazoMemLuz = fr < 0.05 ? UnicaLuz.Mal : fr < 0.15 ? UnicaLuz.Aviso : UnicaLuz.Bien;
                        if (vistazoMemLuz != UnicaLuz.Bien) t += " Queda poca.";
                        vistazoMemTexto = t;
                    }
                }
                catch { vistazoMemTexto = "Memoria: no se sabe."; vistazoMemLuz = UnicaLuz.Ninguna; }
            }
            luz = vistazoMemLuz; return vistazoMemTexto;
        }
        private static string UnicaVistazoMb(long kb)
        {
            if (kb < 1024L * 1024) return (kb / 1024) + " MB";
            return (kb / (1024.0 * 1024)).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " GB";
        }
        private static string UnicaVistazoMedir(out UnicaLuz luz)
        {
            int falta = 0; try { falta = RocolaOsMedidaTrabajo.FaltanPorMedir; } catch { }
            luz = falta > 0 ? UnicaLuz.Ninguna : UnicaLuz.Bien;
            string t = ""; try { t = RocolaOsRepasoTexto(); } catch { }
            if (string.IsNullOrEmpty(t)) t = falta > 0 ? "Faltan " + falta + " canciones por medir." : "Todas medidas.";
            return "Medir el sonido: " + char.ToLowerInvariant(t[0]) + t.Substring(1);
        }
    }
}
