// ROCOLA OS (ventana unica de ajustes): LA SECCION «BOCINAS» (la maqueta, S[1]; REDISENO_AJUSTES/PROPUESTA.md). Cada mando hace lo mismo que el suyo de
// Ctrl+F3 (la prueba de bocinas) o de Ctrl+F4 (Sonido, la salida nueva, Cadena): las mismas funciones de datos y de estado, sin duplicar cuentas.
//   Por donde sale el sonido: la lista de RocolaOs.Salida.cs (Automatica y las numeradas), «Usar la elegida» (RocolaOs.EligeSalida: rocola_tarjeta.txt, la
//     prueba de rocola_salida_prueba.txt y la rocola que se reabre conservando el estado; al volver, «¿Se oye bien?» lo pregunta el latido de la funcion
//     salida_audio, RocolaOsLatidoSalida, que no depende de ninguna ventana) y «Probar un pitido» (RocolaOs.ProbarSalida, solo por otra tarjeta que la que suena).
//   Prueba de bocinas: ProbarBocinas (SalaLocal.cs), la misma de Ctrl+F3; al cerrar la ventana, ParaPruebaBocinas.
//   Calibrar: nivel_lufs (de -30 a -6) y techo_dbtp (de -20 a 0; RocolaOsPonTecho mueve con el el nivel, como los botones de la hoja Cadena), las hojas
//     «Medir el convertidor» (SalidaNuevaMide) y «Ajustar el amplificador» (RocolaOsAjusteEmpieza/Para; al salir de la hoja la senal se para), y la luz de salud.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsUnicaRegistraBocinas()
        {
            UnicaRegistra(new UnicaSeccion
            {
                Id = "bocinas", Nombre = "Bocinas", Orden = 20, Color = Color.FromArgb(255, 196, 120),
                Subtitulo = "Por dónde sale el sonido y cómo comprobarlo. Se toca al instalar.",
                Hojas = new[] { "medir", "ampli", "retardo", "tope", "graves", "camino", "ruido" },   // (la 55, TEC) las hojas de las tecnicas del equipo
                Tarjetas = (f, u, p) => f.UnicaBocinasTarjetas(u),
                Hoja = (f, u, n) => f.UnicaBocinasHoja(u, n),
                AlCerrar = f => { f.ParaPruebaBocinas(); f.RocolaOsAjustePara(); f.RocolaOsTecPara(); },   // (ni la prueba de bocinas ni la senal del amplificador siguen sonando con la ventana cerrada)
            });
        }

        // ---------------------------------------------------------------- la pagina
        private UnicaTarjeta[] UnicaBocinasTarjetas(UnicaCtx u)
        {
            Form1 f = this;
            Color cVerde = Color.FromArgb(120, 230, 165), cNaranja = Color.FromArgb(255, 196, 120), cAzul = Color.FromArgb(120, 190, 255);
            // ---- las salidas del equipo (se leen al armar la hoja: son las del encendido; «Automatica» va primero)
            bool va = RocolaOs.Encendida(RocolaOs.NombreSalida);
            List<RocolaOsSalida> salidas = RocolaOs.SalidasDeSonido();
            int sel = 0;
            { string uso = RocolaOs.SalidaEnUso(salidas); for (int i = 0; i < salidas.Count; i++) if (salidas[i].Clave == uso) sel = i + 1; }
            bool uno = RocolaOs.AjusteEntero(RocolaOsProcesadorParejo.Clave) == 3;   // (la 69: el paso de un solo nucleo, que solo se elige en la hoja «ruido»)
            string estado = null; bool estadoBien = false;
            int filas = Math.Min(salidas.Count, 8) + 1;
            Func<RocolaOsSalida> elegida = delegate
            {
                if (sel > 0 && sel - 1 < salidas.Count) return salidas[sel - 1];
                return RocolaOs.SalidaAutomatica(salidas);
            };
            Action<string> elige = delegate (string clave)
            {
                string uso = RocolaOs.SalidaEnUso(salidas);
                RocolaOsSalida auto = RocolaOs.SalidaAutomatica(salidas);
                string destino = clave == RocolaOs.SalidaAuto ? (auto != null ? auto.Clave : "default") : clave;
                string err;
                if (destino == uso)
                {
                    if (RocolaOs.GuardaSalida(clave, out err)) { estado = "Guardado (ya era la que suena: no hace falta volver a abrir)."; estadoBien = true; }
                    else { estado = "No se pudo guardar: " + err; estadoBien = false; }
                    return;
                }
                if (!RocolaOs.EligeSalida(clave, out err)) { estado = "No se pudo guardar: " + err; estadoBien = false; return; }
                estado = "Guardado: la rocola se vuelve a abrir con la salida nueva..."; estadoBien = true;
                try { if (u.Dlg != null) u.Dlg.Close(); } catch { }   // (la ventana se cierra primero, como la de Ctrl+F4)
                RocolaOs.ReabreConservando("otra salida de sonido (Ctrl+F3)");
            };
            Func<bool> sinElegida = delegate
            {
                if (!va) return true;
                if (sel == 0) return RocolaOs.SalidaGuardada() == null;   // (la automatica: solo si ahora hay una a mano)
                return sel - 1 >= salidas.Count || salidas[sel - 1].Clave == RocolaOs.SalidaEnUso(salidas);
            };
            Func<bool> sinPitido = delegate
            {
                RocolaOsSalida e = elegida();
                int uso = -1; string clave = RocolaOs.SalidaEnUso(salidas);
                foreach (RocolaOsSalida s in salidas) if (s.Clave == clave) uso = s.Tarjeta;
                return !va || e == null || e.Tarjeta == uso || RocolaOs.Probando;
            };
            string pruAviso = "";
            Action<PruebaModo> prueba = delegate (PruebaModo m)
            {
                string r = f.ProbarBocinas(m);
                pruAviso = r.StartsWith("Sonando") ? "" : r;
            };

            return new[]
            {
                UnicaTarjeta.Nueva("POR DÓNDE SALE EL SONIDO", cVerde, 0,
                    UnicaFilas.Lista(filas, () =>
                    {
                        List<string[]> l = new List<string[]>();
                        string uso = RocolaOs.SalidaEnUso(salidas);
                        RocolaOsSalida auto = RocolaOs.SalidaAutomatica(salidas);
                        l.Add(new[] { "Automática", auto != null ? "la de la " + (auto.Usb ? "USB" : "placa") : "" });
                        for (int i = 0; i < salidas.Count && i < filas - 1; i++)
                        {
                            RocolaOsSalida s = salidas[i];
                            string nom = s.Nombre.Length > 0 ? s.Nombre : s.NombreTarjeta.Length > 0 ? s.NombreTarjeta : s.Clave;
                            l.Add(new[] { s.Numero + " · " + s.Tipo + " · " + nom, s.Clave == uso ? "suena ahora" : "" });
                        }
                        return l;
                    }, () => sel, k => { sel = k; estado = null; estadoBien = false; }),
                    UnicaFilas.Botones(
                        UnicaFilas.Boton(() => sel == 0 ? "Usar la automática" : "Usar la elegida", () => { estado = null; elige(sel == 0 ? RocolaOs.SalidaAuto : salidas[sel - 1].Clave); }, sinElegida),
                        UnicaFilas.Boton(() => RocolaOs.Probando ? "Sonando el pitido…" : "Probar un pitido", () =>
                        {
                            RocolaOsSalida e = elegida(); if (e == null) return;
                            if (RocolaOs.ProbarSalida(e)) { estado = "Sonando 3 s por la salida " + e.Numero + " (" + e.Clave + "): escucha el amplificador."; estadoBien = true; }
                        }, sinPitido)),
                    UnicaFilas.Texto(() => f.UnicaSalidaNuevaLinea(), () => f.UnicaSalidaNuevaLuz()),
                    UnicaFilas.Texto(() =>
                    {
                        if (estado != null) return estado;
                        if (!va) return RocolaOs.Activo ? "No se puede: la hoja Sonido está apagada (" + RocolaOs.NombreSalida + "=0 en rocola_os.txt)." : UnicaFila.SinRocolaOs;
                        RocolaOsSalida e = elegida();
                        string uso = RocolaOs.SalidaEnUso(salidas); int tu = -1; foreach (RocolaOsSalida s in salidas) if (s.Clave == uso) tu = s.Tarjeta;
                        if (sel > 0 && e != null && e.Tarjeta == tu && e.Clave != uso) return "Esa salida es de la misma tarjeta que suena: no se puede probar aparte.";
                        return "Al cambiar pregunta «¿Se oye bien?». Si nadie contesta en " + RocolaOs.SalidaPruebaSegundos + " s, vuelve sola a la de antes.";
                    }, () => estado == null ? UnicaLuz.Ninguna : estadoBien ? UnicaLuz.Bien : UnicaLuz.Aviso)),
                // (la 55, TEC) lo del equipo del bar, que se mide una vez: el camino hasta el convertidor (tecnica 13) y las hojas de las tecnicas 9, 10 y 11
                UnicaTarjeta.Nueva("PARA TU EQUIPO (UNA VEZ)", cAzul, 0,
                    UnicaFilas.Texto(() => RocolaOsTecnicasCamino.Ahora().Linea, () => RocolaOsTecnicasCamino.Ahora().Ok ? UnicaLuz.Bien : UnicaLuz.Aviso),
                    UnicaFilas.Botones(UnicaFilas.Boton("Camino…", () => u.Abre("camino")), UnicaFilas.Boton("Retraso…", () => u.Abre("retardo"))),
                    UnicaFilas.Botones(UnicaFilas.Boton("Tope…", () => u.Abre("tope")), UnicaFilas.Boton("Graves…", () => u.Abre("graves")))),
                // (la 68: RocolaOs.ProcesadorParejo.cs) el ruido que salia al dejar de trabajar parejo el procesador
                UnicaTarjeta.Nueva("RUIDO ELÉCTRICO", cNaranja, 0,
                    UnicaFilas.Eleccion("Procesador despierto", "Quita el ruido que sale al usarla.", new[] { "No", "A medias", "Del todo", uno ? "1 núcleo" : "Máximo" },
                        () => Math.Min(3, RocolaOs.AjusteEntero(RocolaOsProcesadorParejo.Clave)), v => RocolaOs.PonAjuste(RocolaOsProcesadorParejo.Clave, v == 3 && !uno ? "4" : v.ToString(CultureInfo.InvariantCulture)),
                        fabrica: 0, clave: RocolaOsProcesadorParejo.Clave),
                    UnicaFilas.Botones(UnicaFilas.Boton("Comparar de oído y quitar el ruido…", () => u.Abre("ruido")))),
                UnicaTarjeta.Nueva("PRUEBA DE BOCINAS", cNaranja, 1,
                    UnicaFilas.Botones(UnicaFilas.Boton("Solo izquierda", () => prueba(PruebaModo.Izquierda)), UnicaFilas.Boton("Solo derecha", () => prueba(PruebaModo.Derecha))),
                    UnicaFilas.Botones(UnicaFilas.Boton("Las dos", () => prueba(PruebaModo.Ambas)), UnicaFilas.Boton("Polaridad", () => prueba(PruebaModo.Polaridad))),
                    UnicaFilas.Texto(() => { string a = f.EstadoPrueba(); return a.Length > 0 ? a : pruAviso.Length > 0 ? pruAviso : "Un ruido suave para revisar cada bocina. Con la rocola callada."; })),
                UnicaTarjeta.Nueva("CALIBRAR (SE HACE UNA VEZ)", cAzul, 1,
                    UnicaFilas.Deslizador("Volumen fijo de cada canción", "En LUFS: a qué nivel suena cada una. Más a la izquierda, más bajo.", -30, -6, () => (int)RocolaOsCadenasNuevas.T,
                        v => { if (RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveNivel, v.ToString(CultureInfo.InvariantCulture))) RocolaOsCadenasNuevas.Apunta("Ctrl+F3 (ventana única): nivel_lufs=" + v); },
                        v => UnicaMen(v, "").TrimEnd(), fabrica: -18, clave: RocolaOsCadenasNuevas.ClaveNivel, noDeFabrica: true),   // (la calibracion es de la instalacion: «todo de fabrica» no la toca)
                    UnicaFilas.Deslizador("Tope de los picos", "En dBTP: lo más alto que puede llegar un pico. Mueve el volumen con él.", -20, 0, () => (int)RocolaOsCadenasNuevas.CBase,
                        v => { f.RocolaOsPonTecho(v); },   // (el techo mueve el nivel con el: P8, RocolaOs.SalidaNuevaTecho.cs)
                        v => UnicaMen(v, "").TrimEnd(), fabrica: -1, clave: RocolaOsCadenasNuevas.ClaveTecho, noDeFabrica: true),
                    UnicaFilas.Botones(UnicaFilas.Boton("Medir el convertidor…", () => u.Abre("medir"))),
                    UnicaFilas.Botones(UnicaFilas.Boton("Ajustar el amplificador…", () => u.Abre("ampli"))),
                    UnicaFilas.Texto(() => f.UnicaSaludLinea(), () => f.UnicaSaludLuz())),
            };
        }

        // ---------------------------------------------------------------- lo que dicen las luces
        // el estado de la salida nueva, en un renglon
        private string UnicaSalidaNuevaLinea()
        {
            if (!RocolaOs.Encendida(SalidaNueva.NombreFuncion)) return "Con esta lista de ROCOLA_OS (pruebas) no va la salida nueva.";
            if (!SalidaNueva.Abierta) return "Sin tarjeta ahora: " + (SalidaNueva.Motivo.Length > 0 ? SalidaNueva.Motivo : "abriendo") + " (se vuelve a buscar cada segundo).";
            if (SalidaNueva.Respaldo.Length > 0) return "Respaldo: " + (SalidaNueva.Respaldo.StartsWith("respaldo: ", StringComparison.OrdinalIgnoreCase) ? SalidaNueva.Respaldo.Substring(10) : SalidaNueva.Respaldo) + ".";
            string t = "Abierta: " + SalidaNueva.TextoFormato() + " por " + (SalidaNueva.TarjetaNombre.Length > 0 ? SalidaNueva.TarjetaNombre : SalidaNueva.PcmNombre) + (SalidaNueva.TarjetaUsb ? " (USB)" : "") + ".";
            if (SalidaNueva.Aviso.Length > 0) t += " Aviso: " + SalidaNueva.Aviso;
            return t;
        }
        private UnicaLuz UnicaSalidaNuevaLuz()
        {
            if (!RocolaOs.Encendida(SalidaNueva.NombreFuncion)) return UnicaLuz.Aviso;
            return SalidaNueva.Abierta && SalidaNueva.Respaldo.Length == 0 && SalidaNueva.Aviso.Length == 0 && SalidaNueva.ProteccionVeces == 0 ? UnicaLuz.Bien : UnicaLuz.Aviso;
        }
        // la salud, en un renglon: lo que cuentan los contadores de la salida nueva (la hoja larga de Ctrl+F4 los detallaba)
        private bool UnicaSaludMal() { return SalidaNueva.CortesFuente > 0 || SalidaNueva.Xruns > 0 || SalidaNueva.Caidas > 0 || SalidaNueva.SobreTechoMuestras > 0 || SalidaNueva.ProteccionVeces > 0; }
        private string UnicaSaludLinea()
        {
            if (!UnicaSaludMal()) return "Sin cortes de sonido en esta sesión.";
            List<string> l = new List<string>();
            if (SalidaNueva.CortesFuente > 0) l.Add(SalidaNueva.CortesFuente + " cortes de una fuente");
            if (SalidaNueva.Xruns > 0) l.Add(SalidaNueva.Xruns + " xruns");
            if (SalidaNueva.Caidas > 0) l.Add(SalidaNueva.Caidas + " caídas de la tarjeta");
            if (SalidaNueva.ProteccionVeces > 0) l.Add("la protección de 0 dBFS actuó " + SalidaNueva.ProteccionVeces + " veces");
            if (SalidaNueva.SobreTechoMuestras > 0) l.Add(SalidaNueva.SobreTechoMuestras + " muestras sobre el techo");
            return string.Join(", ", l) + " en esta sesión.";
        }
        private UnicaLuz UnicaSaludLuz() { return UnicaSaludMal() ? UnicaLuz.Aviso : UnicaLuz.Bien; }

        // ---------------------------------------------------------------- las hojas interiores
        private UnicaHoja UnicaBocinasHoja(UnicaCtx u, string nombre)
        {
            switch (nombre)
            {
                case "medir": return UnicaHojaMedir(u);
                case "ampli": return UnicaHojaAmpli(u);
                case "retardo": return UnicaTecHojaRetardo(u);   // (la 55, TEC)
                case "tope": return UnicaTecHojaTope(u);
                case "graves": return UnicaTecHojaGraves(u);
                case "camino": return UnicaTecHojaCamino(u);
                case "ruido": return UnicaHojaRuido(u);         // (la 69: RocolaOs.RuidoHoja.cs)
            }
            return null;
        }

        // MEDIR EL CONVERTIDOR (RocolaOs.SalidaNuevaHojaMas.cs, RocolaOsSalidaNuevaHojaMide): la medida sigue de fondo aunque se salga de la hoja
        private UnicaHoja UnicaHojaMedir(UnicaCtx u)
        {
            Form1 f = this;
            string guardado = null;
            bool verdeEsLaSalida = false;
            try { verdeEsLaSalida = SalidaNuevaMide.SalidaVerde() == SalidaNueva.PcmNombre; } catch { }
            Func<bool> ocupada = () => SalidaNuevaMide.Midiendo;
            return new UnicaHoja
            {
                Titulo = "Medir el convertidor",
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("LA MEDIDA", Color.FromArgb(120, 190, 255), 0,
                        UnicaFilas.Texto(() => "Suenan tonos de prueba durante 50 s. Con la rocola callada y el amplificador bajo."),
                        UnicaFilas.Botones(UnicaFilas.Boton(() => SalidaNuevaMide.Midiendo && SalidaNuevaMide.QueMide == "convertidor" ? "Midiendo… " + (int)(SalidaNuevaMide.Avance * 100) + " %" : "Medir el convertidor (50 s)",
                            () => { guardado = null; SalidaNuevaMide.EmpiezaEnLaRocola("convertidor"); }, () => !SalidaNueva.Va || !SalidaNueva.Abierta || ocupada())),
                        UnicaFilas.Botones(UnicaFilas.Boton(() => SalidaNuevaMide.Midiendo && SalidaNuevaMide.QueMide == "verde" ? "Midiendo… " + (int)(SalidaNuevaMide.Avance * 100) + " %" : verdeEsLaSalida ? "La placa ya es la salida de la rocola" : "Medir la salida de la placa",
                            () => { SalidaNuevaMide.EmpiezaEnLaRocola("verde"); }, () => !SalidaNueva.Va || ocupada() || verdeEsLaSalida)),
                        UnicaFilas.Texto(() => !SalidaNueva.Va ? "Necesita la salida nueva abierta (o «rocola-mide-dac» desde la consola de mantenimiento)."
                            : SalidaNuevaMide.Estado == "Listo." ? "" : SalidaNuevaMide.Estado)),
                    UnicaTarjeta.Nueva("EL RESULTADO", Color.FromArgb(120, 230, 165), 1,
                        UnicaFilas.Texto(() =>
                        {
                            SalidaNuevaMide.Informe inf = SalidaNuevaMide.DeLaSalida(), v = SalidaNuevaMide.DeLaVerde();
                            string t = inf == null ? "Aún sin medir. Al terminar dice hasta dónde llega limpio y propone el tope de los picos." : inf.Resumen().TrimEnd('\n');
                            if (v != null) t += "\nSalida de la placa:\n" + v.Resumen().TrimEnd('\n');
                            if (guardado != null) t += "\n" + guardado + ".";
                            return t;
                        }),
                        UnicaFilas.Botones(UnicaFilas.Boton("Usar el tope propuesto", () =>
                        {
                            SalidaNuevaMide.Informe inf = SalidaNuevaMide.DeLaSalida();
                            if (inf == null || double.IsNaN(inf.Techo)) return;
                            guardado = f.RocolaOsPonTecho((int)inf.Techo);
                            RocolaOs.Apunta(SalidaNueva.NombreFuncion, guardado + " (de la medida del convertidor)");
                        }, () =>
                        {
                            SalidaNuevaMide.Informe inf = SalidaNuevaMide.DeLaSalida();
                            return inf == null || double.IsNaN(inf.Techo) || RocolaOs.ClaveDe(RocolaOsCadenasNuevas.ClaveTecho) == null || (int)RocolaOsCadenasNuevas.CBase == (int)inf.Techo;
                        }))),
                },
            };
        }

        // AJUSTAR EL AMPLIFICADOR (RocolaOsSalidaNuevaHojaAjuste): al salir de la hoja o cerrar la ventana la senal se para
        private UnicaHoja UnicaHojaAmpli(UnicaCtx u)
        {
            Form1 f = this;
            string dice = "";
            return new UnicaHoja
            {
                Titulo = "Ajustar el amplificador",
                AlSalir = ff => ff.RocolaOsAjustePara(),
                Tarjetas = new[]
                {
                    // (1-12-2026, paquete S3) los pasos para el amplificador del bar: de perifoneo, con dos entradas de la rocola (A y B) y perillas de microfono
                    UnicaTarjeta.Nueva("CUATRO PASOS", Color.FromArgb(255, 196, 120), 0,
                        UnicaFilas.Texto(() => "1. Baja a cero las perillas del amplificador: las de la rocola y las de micrófono."),
                        UnicaFilas.Texto(() => "2. Toca la señal y sube las perillas de la rocola (las dos por igual) hasta lo más fuerte que quieras oír el local."),
                        UnicaFilas.Texto(() => "3. Si el amplificador tiene luz de recorte (CLIP o PEAK), que no se prenda con los golpes fuertes de la señal."),
                        UnicaFilas.Texto(() => "4. Déjalas ahí. Las de micrófono, en cero si no se usan. El día a día, con los botones de volumen de la rocola."),
                        UnicaFilas.Botones(UnicaFilas.Boton(() => f.RocolaOsAjusteSonando ? "Parar la señal" : "Tocar la señal de ajuste (3 min)",
                            () => { if (f.RocolaOsAjusteSonando) { f.RocolaOsAjustePara(); dice = "Parada."; } else dice = f.RocolaOsAjusteEmpieza(); },
                            () => !RocolaOs.Activo || !SalidaNueva.Va || !SalidaNueva.Abierta)),   // (lo que se ajusta se guarda en rocola_os.txt: sin Rocola OS no hay donde)
                        UnicaFilas.Texto(() => { string e = f.RocolaOsAjusteEstado(); return e.Length > 0 ? e : dice; })),
                },
            };
        }
    }
}
