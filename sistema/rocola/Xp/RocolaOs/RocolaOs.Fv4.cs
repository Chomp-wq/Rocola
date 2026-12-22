// (la 55, encargo FV4, 14-12-2026) F8, F9, F21, F22 y F27 (AGENTS.md: F8 y F9 del 9-12-2026; F21, F22 y F27 del 10-12-2026). TODO CAMBIA LO QUE SE VE,
// asi que cada cosa va con SU CLAVE de rocola_os.txt, APAGADA DE FABRICA, y su interruptor en Ctrl+F3. Con las seis apagadas, la rocola sale igual que antes
// (lo unico nuevo son las dos tarjetas de Ctrl+F3 con los interruptores).
//   ajustes_buscar         F8: una caja arriba a la derecha de Ctrl+F3; se escribe una palabra y lleva directo al mando (RocolaOs.UnicaBusca.cs)
//   ajustes_vistazo        F9: al entrar a Ctrl+F3, «De un vistazo»: sonido, Spotify, disco, memoria, version y canciones por medir (RocolaOs.UnicaVistazo.cs)
//   pedidas_guardar        guarda que se pide junto (la misma tanda de creditos o seguidas), la hora y el dia de cada pedida: solo rutas, ids de Spotify y
//                          numeros (rocola_pedidas.txt, RocolaOs.Pedidas.cs). Se guarda tambien con F21 o F27 encendidas: sin datos no pueden salir
//   pedidas_juntas         F21: al pedir en el buscador, «Quienes pidieron esta también pidieron…» con 3 (RocolaOs.PedidasVista.cs)
//   pedidas_semana_marca   F22: «N× esta semana» en la lista del disco y en las tarjetas del buscador, desde 3 veces (RocolaOs.PedidasVista.cs)
//   pedidas_para_hora      F27: el atajo «Para esta hora» del buscador: 6 canciones, las mas pedidas a esta hora y este dia de la semana (RocolaOs.PedidasVista.cs)
// Las tarjetas de Ctrl+F3: «ESTA VENTANA» (Equipo > Hora y reinicio, con F8 y F9) y «LO QUE SE PIDE AQUÍ» (Pantalla > La pared y el disco, con las otras cuatro).
using System;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsFv4
    {
        internal const string FAjustes = "ajustes_ayudas", FPedidas = "pedidas_bar";
        internal const string KBuscar = "ajustes_buscar", KVistazo = "ajustes_vistazo";
        internal const string KGuardar = "pedidas_guardar", KJuntas = "pedidas_juntas", KSemana = "pedidas_semana_marca", KHora = "pedidas_para_hora";
        internal const int SemanaDesde = 3;   // F22: la marquita sale desde 3 pedidas en la semana (decision de la sesion: el dueno la puede cambiar)

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = FAjustes,
                Que = "ayudas de Ctrl+F3: buscar un ajuste (F8) y el estado de un vistazo (F9); las dos con su clave, encendidas de fabrica",
                DeFabrica = true,
                Claves = new[]
                {
                    RocolaOsClave.SiNo(KBuscar, true, true, "Ctrl+F3: una caja para buscar un ajuste por una palabra (F8)"),
                    RocolaOsClave.SiNo(KVistazo, true, true, "Ctrl+F3: al entrar, «De un vistazo» con el estado de la rocola (F9)"),
                },
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = FPedidas,
                Que = "lo que se pide en este bar: guardar que se pide junto y a que hora (solo canciones y numeros), «tambien pidieron» (F21), «N veces esta semana» (F22) y «Para esta hora» (F27); cada una con su clave, encendidas de fabrica (la 55)",
                DeFabrica = true,
                Claves = new[]
                {
                    RocolaOsClave.SiNo(KGuardar, true, true, "guardar que canciones se piden juntas y a que hora y dia (solo rutas, ids de Spotify y numeros; rocola_pedidas.txt)"),
                    RocolaOsClave.SiNo(KJuntas, true, true, "al pedir en el buscador, 3 sugerencias de lo que se pide junto en este bar (F21)"),
                    RocolaOsClave.SiNo(KSemana, true, true, "«N× esta semana» en la lista del disco y en las tarjetas del buscador, desde 3 (F22)"),
                    RocolaOsClave.SiNo(KHora, true, true, "el atajo «Para esta hora» del buscador: las 6 mas pedidas a esta hora y dia (F27)"),
                },
                Latido = f => f.RocolaOsPedidasLatido(),
                AlCerrar = (f, razon) => f.RocolaOsPedidasGuarda(false),
                Vivo = (f, sb) => RocolaOsPedidas.Vivo(sb),
            });
        }

        // lo que vale ahora (barato: lo miran el dibujo y el buscador)
        internal static bool Buscar { get { return RocolaOs.Activo && RocolaOs.Encendida(FAjustes) && RocolaOs.AjusteSiNo(KBuscar); } }
        internal static bool Vistazo { get { return RocolaOs.Activo && RocolaOs.Encendida(FAjustes) && RocolaOs.AjusteSiNo(KVistazo); } }
        private static bool Pedidas { get { return RocolaOs.Activo && RocolaOs.Encendida(FPedidas); } }
        internal static bool Juntas { get { return Pedidas && RocolaOs.AjusteSiNo(KJuntas); } }
        internal static bool Semana { get { return Pedidas && RocolaOs.AjusteSiNo(KSemana); } }
        internal static bool Hora { get { return Pedidas && RocolaOs.AjusteSiNo(KHora); } }
        // se guarda lo pedido si lo pide su interruptor o si lo necesitan F21 o F27
        internal static bool Guardar { get { return Pedidas && (RocolaOs.AjusteSiNo(KGuardar) || RocolaOs.AjusteSiNo(KJuntas) || RocolaOs.AjusteSiNo(KHora)); } }
    }

    public partial class Form1
    {
        // Equipo > Hora y reinicio: F8 y F9 (columna izquierda, debajo de FECHA Y HORA)
        private UnicaTarjeta UnicaTarjetaEstaVentana(UnicaCtx u)
        {
            return UnicaTarjeta.Nueva("ESTA VENTANA", Color.FromArgb(120, 190, 255), 0,
                UnicaB.Os("Buscar un ajuste", "Una caja arriba: escribes una palabra y te lleva.", RocolaOsFv4.KBuscar, nuevo: true),
                UnicaB.Os("Estado de un vistazo", "Al abrir, una tarjeta con lo importante.", RocolaOsFv4.KVistazo, nuevo: true));
        }

        // Pantalla > La pared y el disco: lo que se pide en este bar (columna izquierda, debajo de LA PARED)
        private UnicaTarjeta UnicaTarjetaPedidas(UnicaCtx u)
        {
            return UnicaTarjeta.Nueva("LO QUE SE PIDE AQUÍ", Color.FromArgb(255, 196, 120), 0,
                UnicaB.Os("Guardar lo que se pide junto", "Canción, hora y día; nada de los clientes.", RocolaOsFv4.KGuardar, nuevo: true),
                UnicaB.Os("«También pidieron…»", "Al pedir en el buscador, 3 que se piden junto.", RocolaOsFv4.KJuntas,
                    motivo: () => RocolaOsSugerencias.Activa ? null : "Necesita «Sugerencias al buscar».", nuevo: true),
                UnicaB.Os("«Pedida N veces esta semana»", "En el disco y en el buscador, desde 3 veces.", RocolaOsFv4.KSemana, nuevo: true),
                UnicaB.Os("Atajo «Para esta hora»", "En el buscador: las 6 más pedidas a esta hora.", RocolaOsFv4.KHora, nuevo: true));
        }
    }
}
