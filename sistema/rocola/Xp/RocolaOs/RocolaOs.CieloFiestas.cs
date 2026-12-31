// EL CIELO VIVO DE ROCOLA OS, NUCLEO: EL CALENDARIO DE LAS FIESTAS (PLAN_CIELO_VIVO.md §6) Y LAS FECHAS PROPIAS (rocola_fechas.txt, §2).
// Solo datos y cuentas, sin dibujo ni disco: lo que se pinta en cada fecha lo hace el grupo de las fiestas (FI1-FI6) leyendo esto en la
// foto del cielo (RocolaOsCieloFoto.Hoy: Fiestas, Propias, Mensajes, ProximosFuegos, CuentaFuegos). Sin internet: las fechas las sabe la rocola.
//
// rocola_fechas.txt (en la carpeta de datos; lo lee el hilo del cielo cuando cambia, RocolaOs.CieloClima.cs; lo edita Ctrl+F3 -> Cielo -> Clima y fiestas
// (TUS FECHAS) o Ctrl+F3 -> Archivos, nunca la orden «ajuste»): un renglon por fecha, «DD-MM;tipo;texto», UTF-8, finales LF o CRLF; lo que empieza
// por «#» es comentario y un renglon que no vale se salta (la bitacora lo dice una vez). Los tipos:
//   cumple        «15-03;cumple;Juan»               FI6: ese dia, «¡Feliz cumpleaños, Juan!» y globos en el escaparate
//   aniversario   «02-08;aniversario;El Billar»     FI6: «¡Feliz aniversario, El Billar!»
//   fiesta        «12-10;fiesta;Mi fiesta»          una fiesta mas del calendario (colores de fabrica: oro y azul); con «|#rrggbb,#rrggbb» al
//                                                   final del texto, sus colores («12-10;fiesta;Mi fiesta|#ff0000,#ffffff»)
//   quitar        «31-10;quitar;muertos»            quita esa fiesta del calendario en esa fecha (su clave: abajo); sin texto, todas las de ese dia
//   mensaje       «16-09;mensaje;¡Viva México!»     el mensaje del escaparate de ese dia (FI5) en lugar del de fabrica (varios: se turnan)
//   sangre        «21-01;sangre;»  esa noche (de las 19:00 a las 6:00 del dia siguiente) la luna es de sangre, entrando y saliendo en 10 minutos (lunas especiales)
//   fuegos        «15-09;fuegos;23:00» o «;no»       la hora de los fuegos de ese dia (FI4), o sin fuegos
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace Rocola
{
    // UNA FIESTA DEL CALENDARIO (inmutable)
    internal sealed class RocolaOsFiesta
    {
        internal readonly string Clave;     // «anio_nuevo», «reyes»... (la de «quitar»); las de rocola_fechas.txt, «propia»
        internal readonly string Nombre;    // «Año Nuevo»
        internal readonly uint[] Colores;   // ARGB (opacos), los de la fecha (FI1 la aurora, FI3 la estela, FI2 y FI5 los adornos)
        internal readonly string Adorno;    // lo que ademas lleva (§6): «fuegos», «estrella_guia», «farolitos», «corazones», «bandera», «flores_moradas»,
                                            // «globos», «flores», «papel_picado», «veladoras_flores», «notas», «rosas», «farolitos_luces», «arbolitos», «calabazas», «lapices», «cruces», «plumas», «jacarandas», «» ninguno (4-12-2026)
        internal readonly string Donde;     // donde va el adorno: «horizonte» (FI2), «escaparate» (FI5), «aurora» (las notas de Santa Cecilia) o «»
        internal readonly string Mensaje;   // el mensaje de fabrica para el escaparate (FI5; el grupo de las fiestas lo puede afinar)
        internal RocolaOsFiesta(string clave, string nombre, uint[] colores, string adorno, string donde, string mensaje)
        { Clave = clave; Nombre = nombre; Colores = colores; Adorno = adorno; Donde = donde; Mensaje = mensaje; }
    }

    // UNA FECHA PROPIA DE HOY (FI6)
    internal sealed class RocolaOsFechaPropia
    {
        internal readonly string Tipo;      // «cumple» o «aniversario»
        internal readonly string Texto;     // el nombre que escribio el dueno
        internal RocolaOsFechaPropia(string tipo, string texto) { Tipo = tipo; Texto = texto; }
        internal string Mensaje { get { return Tipo == "cumple" ? "¡Feliz cumpleaños, " + Texto + "!" : "¡Feliz aniversario, " + Texto + "!"; } }
    }

    // LO QUE DICE rocola_fechas.txt, YA LEIDO (inmutable: el hilo del cielo pone uno nuevo entero cuando cambia el archivo)
    internal sealed class RocolaOsFechasArchivo
    {
        internal sealed class Renglon { internal int Dia, Mes; internal string Tipo, Texto; }
        internal readonly Renglon[] Renglones;
        internal readonly string[] Malos;   // los renglones que no valieron (para la bitacora)
        internal static readonly RocolaOsFechasArchivo Vacio = new RocolaOsFechasArchivo(new Renglon[0], new string[0]);
        private RocolaOsFechasArchivo(Renglon[] r, string[] m) { Renglones = r; Malos = m; }
        internal static readonly string[] Tipos = { "cumple", "aniversario", "fiesta", "quitar", "mensaje", "fuegos", "sangre" };

        // LEE EL TEXTO DEL ARCHIVO (sin tocar el disco: el texto ya leido). Nunca lanza.
        internal static RocolaOsFechasArchivo Lee(string texto)
        {
            List<Renglon> r = new List<Renglon>(); List<string> malos = new List<string>();
            if (string.IsNullOrEmpty(texto)) return Vacio;
            string[] lineas = texto.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lineas.Length; i++)
            {
                string l = lineas[i].Trim();
                if (i == 0 && l.Length > 0 && l[0] == '﻿') l = l.Substring(1).Trim();   // (la marca de UTF-8, si un editor la puso)
                if (l.Length == 0 || l[0] == '#') continue;
                Renglon x = Renglon1(l);
                if (x == null) { if (malos.Count < 20) malos.Add((i + 1).ToString(CultureInfo.InvariantCulture) + ": " + (l.Length > 60 ? l.Substring(0, 60) + "..." : l)); continue; }
                r.Add(x);
            }
            return new RocolaOsFechasArchivo(r.ToArray(), malos.ToArray());
        }
        private static Renglon Renglon1(string l)
        {
            int p1 = l.IndexOf(';'); if (p1 < 0) return null;
            int p2 = l.IndexOf(';', p1 + 1);
            string fecha = l.Substring(0, p1).Trim(), tipo = (p2 < 0 ? l.Substring(p1 + 1) : l.Substring(p1 + 1, p2 - p1 - 1)).Trim().ToLowerInvariant();
            string texto = p2 < 0 ? "" : l.Substring(p2 + 1).Trim();
            int dia, mes;
            if (!Fecha(fecha, out dia, out mes)) return null;
            if (Array.IndexOf(Tipos, tipo) < 0) return null;
            if ((tipo == "cumple" || tipo == "aniversario" || tipo == "fiesta" || tipo == "mensaje") && texto.Length == 0) return null;
            if (tipo == "fuegos" && texto != "no") { TimeSpan h; if (!Hora(texto, out h)) return null; }
            if (texto.Length > 120) texto = texto.Substring(0, 120);
            return new Renglon { Dia = dia, Mes = mes, Tipo = tipo, Texto = texto };
        }
        // «DD-MM» (tambien «D-M» y con «/»)
        internal static bool Fecha(string s, out int dia, out int mes)
        {
            dia = mes = 0;
            string[] p = s.Split('-', '/');
            if (p.Length != 2) return false;
            if (!int.TryParse(p[0], NumberStyles.None, CultureInfo.InvariantCulture, out dia) || !int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out mes)) return false;
            if (mes < 1 || mes > 12 || dia < 1) return false;
            return dia <= DateTime.DaysInMonth(2024, mes);   // (bisiesto: el 29-02 vale)
        }
        // «HH:MM»
        internal static bool Hora(string s, out TimeSpan h)
        {
            h = TimeSpan.Zero;
            string[] p = s.Split(':');
            int hh, mm;
            if (p.Length != 2 || !int.TryParse(p[0], NumberStyles.None, CultureInfo.InvariantCulture, out hh) || !int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out mm)) return false;
            if (hh > 23 || mm > 59) return false;
            h = new TimeSpan(hh, mm, 0); return true;
        }
    }

    // LO DE HOY: las fiestas, las fechas propias, los mensajes del escaparate y los proximos fuegos (lo calcula el latido para la foto)
    internal sealed class RocolaOsCalendarioHoy
    {
        internal readonly RocolaOsFiesta[] Fiestas;          // las de hoy (casi siempre una; dos si rocola_fechas.txt anade otra), sin las quitadas
        internal readonly RocolaOsFechaPropia[] Propias;     // cumpleanos y aniversarios de hoy
        internal readonly string[] Mensajes;                 // los del escaparate de hoy (los de rocola_fechas.txt mandan sobre los de fabrica)
        internal readonly DateTime? ProximosFuegos;          // cuando empiezan los proximos fuegos (hora local), si es dentro de las proximas 24 h
        internal readonly int CuentaFuegos;                  // los segundos de la cuenta antes de los fuegos (10 en Ano Nuevo, 0 en el Grito)
        internal static readonly RocolaOsCalendarioHoy Nada = new RocolaOsCalendarioHoy(new RocolaOsFiesta[0], new RocolaOsFechaPropia[0], new string[0], null, 0);
        internal RocolaOsCalendarioHoy(RocolaOsFiesta[] f, RocolaOsFechaPropia[] p, string[] m, DateTime? fuegos, int cuenta)
        { Fiestas = f; Propias = p; Mensajes = m; ProximosFuegos = fuegos; CuentaFuegos = cuenta; }
        private string nombres;   // (la 55, B12) el texto de los nombres, armado una vez (el objeto no cambia)
        internal string Nombres
        {
            get
            {
                string ya = nombres; if (ya != null) return ya;
                StringBuilder sb = new StringBuilder();
                foreach (RocolaOsFiesta x in Fiestas) sb.Append(sb.Length > 0 ? ", " : "").Append(x.Clave);
                foreach (RocolaOsFechaPropia x in Propias) sb.Append(sb.Length > 0 ? ", " : "").Append(x.Tipo).Append(' ').Append(x.Texto);
                return nombres = sb.Length > 0 ? sb.ToString() : "ninguna";
            }
        }
    }

    internal static class RocolaOsCalendario
    {
        // los colores (§6)
        private const uint Oro = 0xFFFFC83Cu, Plata = 0xFFD8DEE8u, Azul = 0xFF3C78FFu, Rojo = 0xFFE03C3Cu, Blanco = 0xFFF4F4F4u, Rosa = 0xFFFF7AB8u,
            VerdeBandera = 0xFF00A05Au, RojoBandera = 0xFFD8202Eu, Morado = 0xFF8E44C8u, Cempasuchil = 0xFFFF9A1Au, Naranja = 0xFFFF8A2Au, Verde = 0xFF22A05Au,
            // (4-12-2026, la maqueta de las fiestas aprobada) Halloween: naranja calabaza, morado y verde acido; Maestro, Santa Cruz, Carnaval y Primavera
            NaranjaHalloween = 0xFFFF8A14u, MoradoHalloween = 0xFF9646DCu, VerdeAcido = 0xFFA0FF3Cu, Celeste = 0xFF50BEFFu, Amarillo = 0xFFFFC828u,
            Vela = 0xFFFFC878u;
        private static readonly uint[] Tricolor = { VerdeBandera, Blanco, RojoBandera };

        private static RocolaOsFiesta F(string clave, string nombre, uint[] c, string adorno, string donde, string msg) { return new RocolaOsFiesta(clave, nombre, c, adorno, donde, msg); }
        internal static readonly RocolaOsFiesta AnioNuevo = F("anio_nuevo", "Año Nuevo", new[] { Oro, Plata }, "fuegos", "", "¡Feliz Año Nuevo! Empieza el año con tu canción");
        internal static readonly RocolaOsFiesta FinDeAnio = F("anio_nuevo", "Año Nuevo", new[] { Oro, Plata }, "fuegos", "", "¡Feliz Año Nuevo! Despide el año con tu canción");   // (31-12-2026, el dueno: «Si») los mismos adornos desde el 31 de diciembre, como en la maqueta; solo cambia lo que dice
        internal static readonly RocolaOsFiesta Reyes = F("reyes", "Día de Reyes", new[] { Oro, Azul }, "estrella_guia", "horizonte", "Día de Reyes: ¡pon la canción que te traiga suerte!");
        internal static readonly RocolaOsFiesta Candelaria = F("candelaria", "Candelaria", new[] { Rojo, Vela }, "farolitos", "horizonte", "Día de la Candelaria: ¿a quién le tocan los tamales?");
        internal static readonly RocolaOsFiesta Amor = F("amor", "Amor y amistad", new[] { Rosa, Rojo }, "corazones", "escaparate", "Amor y amistad: dedica una canción");
        internal static readonly RocolaOsFiesta Bandera = F("bandera", "Día de la Bandera", Tricolor, "bandera", "escaparate", "Día de la Bandera: ¡Viva México!");
        internal static readonly RocolaOsFiesta Mujer = F("mujer", "Día de la Mujer", new[] { Morado, 0xFFC890F0u }, "flores_moradas", "horizonte", "Día de la Mujer: una canción para ellas");
        internal static readonly RocolaOsFiesta Nino = F("nino", "Día del Niño", new[] { 0xFFFF4F6Eu, 0xFFFFC93Cu, 0xFF3CC8FFu, 0xFF7CD957u }, "globos", "escaparate", "Día del Niño: ¡que suene la alegría!");
        internal static readonly RocolaOsFiesta Madres = F("madres", "Día de las Madres", new[] { Rosa, Blanco }, "flores", "horizonte", "10 de mayo: una canción para mamá");
        internal static readonly RocolaOsFiesta Padre = F("padre", "Día del Padre", new[] { Azul, Oro }, "globos", "escaparate", "Día del Padre: una canción para papá");
        internal static readonly RocolaOsFiesta Independencia = F("independencia", "Independencia", Tricolor, "papel_picado", "escaparate", "¡Viva México! Pon tu ranchera favorita");
        internal static readonly RocolaOsFiesta Muertos = F("muertos", "Día de Muertos", new[] { Cempasuchil, Morado }, "veladoras_flores", "horizonte", "Día de Muertos: la canción que le gustaba a quien recuerdas");
        internal static readonly RocolaOsFiesta Revolucion = F("revolucion", "Revolución", Tricolor, "papel_picado", "escaparate", "Día de la Revolución: ¡pon un corrido!");
        internal static readonly RocolaOsFiesta SantaCecilia = F("santa_cecilia", "Santa Cecilia", new[] { Oro, Rojo }, "notas", "aurora", "Santa Cecilia, patrona de los músicos: ¡que suene la música!");
        internal static readonly RocolaOsFiesta Guadalupana = F("guadalupana", "Guadalupana", new[] { Azul, Rosa, Blanco }, "rosas", "horizonte", "12 de diciembre: las mañanitas a la Virgen");
        internal static readonly RocolaOsFiesta Posadas = F("posadas", "Posadas", new[] { Naranja, Oro }, "farolitos_luces", "horizonte", "Posadas: ¡pon la canción de la fiesta!");
        internal static readonly RocolaOsFiesta Navidad = F("navidad", "Navidad", new[] { Rojo, Verde, Oro, Blanco }, "arbolitos", "horizonte", "Feliz Navidad: pon tu canción favorita");
        // LAS FIESTAS NUEVAS (4-12-2026, la maqueta aprobada de las fiestas): Halloween solo el 31 de octubre, el Dia del Maestro, el de la Santa Cruz, el
        // Carnaval (fecha movil) y la Primavera
        internal static readonly RocolaOsFiesta Halloween = F("halloween", "Halloween", new[] { NaranjaHalloween, MoradoHalloween, VerdeAcido }, "calabazas", "horizonte", "¡Feliz Halloween! Pon una canción de miedo");
        internal static readonly RocolaOsFiesta Maestro = F("maestro", "Día del Maestro", new[] { Azul, Amarillo }, "lapices", "horizonte", "Día del Maestro: una canción para quien nos enseñó");
        internal static readonly RocolaOsFiesta SantaCruz = F("santa_cruz", "Día de la Santa Cruz", new[] { Rosa, Oro, Celeste, Blanco }, "cruces", "horizonte", "Santa Cruz: ¡salud por los que construyen!");
        internal static readonly RocolaOsFiesta Carnaval = F("carnaval", "Carnaval", new[] { 0xFFFF3CA0u, 0xFF3CDC78u, Amarillo, Azul }, "plumas", "horizonte", "¡Carnaval! Pon una canción para bailar");
        internal static readonly RocolaOsFiesta Primavera = F("primavera", "Primavera", new[] { 0xFF78DC78u, 0xFFFFA0C8u, 0xFFFFE15Au, 0xFFAA78E6u }, "jacarandas", "horizonte", "Llegó la primavera: ¡una canción para celebrarla!");
        internal static readonly TimeSpan GritoHora = new TimeSpan(23, 0, 0);   // los fuegos del Grito: el 15-9 a las 23:00
        internal const int CuentaAnioNuevo = 10;                                // y los de Ano Nuevo: el 1-1 a las 00:00, tras 10 s de cuenta
        internal const int FuegosMinutos = 4;                                   // los fuegos duran 4 minutos (§6)

        // EL TERCER DOMINGO DE JUNIO del ano (el Dia del Padre)
        internal static DateTime TercerDomingoDeJunio(int anio)
        {
            DateTime d = new DateTime(anio, 6, 1);
            while (d.DayOfWeek != DayOfWeek.Sunday) d = d.AddDays(1);
            return d.AddDays(14);
        }

        // EL DOMINGO DE PASCUA del ano (el algoritmo anonimo gregoriano, de Meeus/Jones/Butcher; vale de 1583 en adelante)
        internal static DateTime Pascua(int anio)
        {
            int a = anio % 19, b = anio / 100, c = anio % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
            int mes = (h + l - 7 * m + 114) / 31, dia = (h + l - 7 * m + 114) % 31 + 1;
            return new DateTime(anio, mes, dia);
        }
        // EL SABADO DONDE EMPIEZA EL CARNAVAL del ano (4-12-2026): del sabado al martes antes del Miercoles de Ceniza, que cae 46 dias antes de la Pascua
        internal static DateTime SabadoDeCarnaval(int anio) { return Pascua(anio).AddDays(-50); }
        internal static bool EsCarnaval(DateTime dia)
        {
            DateTime sab = SabadoDeCarnaval(dia.Year).Date;
            return dia.Date >= sab && dia.Date <= sab.AddDays(3);
        }

        // LAS FIESTAS DE FABRICA DE UNA FECHA (sin rocola_fechas.txt), en el orden de la tabla
        internal static List<RocolaOsFiesta> DeFabrica(DateTime dia)
        {
            List<RocolaOsFiesta> l = new List<RocolaOsFiesta>(2);
            int m = dia.Month, d = dia.Day;
            if (m == 1 && d == 1) l.Add(AnioNuevo);   // (la cuenta y los fuegos, desde las 23:59:50 del 31)
            if (m == 12 && d == 31) l.Add(FinDeAnio);   // (31-12-2026, decision del dueno: el 31 ya es Ano Nuevo; antes seguia Navidad)
            if (m == 1 && d == 6) l.Add(Reyes);
            if (m == 2 && d == 2) l.Add(Candelaria);
            if (m == 2 && d == 14) l.Add(Amor);
            if (EsCarnaval(dia)) l.Add(Carnaval);   // (4-12-2026) fecha movil: del sabado al martes antes del Miercoles de Ceniza; con Amor y amistad en 2026 (14-02) van las dos
            if (m == 2 && d == 24) l.Add(Bandera);
            if (m == 3 && d == 8) l.Add(Mujer);
            if (m == 3 && d == 21) l.Add(Primavera);
            if (m == 4 && d == 30) l.Add(Nino);
            if (m == 5 && d == 3) l.Add(SantaCruz);
            if (m == 5 && d == 10) l.Add(Madres);
            if (m == 5 && d == 15) l.Add(Maestro);
            if (m == 6 && dia.Date == TercerDomingoDeJunio(dia.Year)) l.Add(Padre);
            if (m == 9 && (d == 15 || d == 16)) l.Add(Independencia);
            if (m == 10 && d == 31) l.Add(Halloween);   // (4-12-2026, decision del dueno) Halloween SOLO el 31 de octubre y Muertos SOLO el 1 y 2 de noviembre (antes empezaba el 31)
            if (m == 11 && (d == 1 || d == 2)) l.Add(Muertos);
            if (m == 11 && d == 20) l.Add(Revolucion);
            if (m == 11 && d == 22) l.Add(SantaCecilia);
            // (27-11-2026, decision del dueno: diciembre es de Navidad, salvo la Guadalupana, SOLO el 12, y las posadas, SOLO del 16 al 23: sus nueve noches
            // acaban en Nochebuena, y el 24 ya es Navidad sin alternar con las posadas)
            if (m == 12 && d == 12) l.Add(Guadalupana);
            if (m == 12 && d >= 16 && d <= 23) l.Add(Posadas);
            if (m == 12 && d != 12 && d != 31 && !(d >= 16 && d <= 23)) l.Add(Navidad);
            return l;
        }

        // LO DE HOY (la hora local del cielo, con rocola_fechas.txt ya leido)
        // (la 55, B12) lo de hoy se arma una vez por dia y por archivo de fechas (antes, cada segundo, con las listas, los arreglos y el texto de los nombres); lo unico que
        // corre con la hora son los proximos fuegos y su cuenta: si son los mismos, sale el mismo objeto (inmutable)
        private sealed class HoyGuardado { internal DateTime Dia; internal RocolaOsFechasArchivo Archivo; internal RocolaOsCalendarioHoy Hoy; }
        private static HoyGuardado hoyGuardado;
        internal static RocolaOsCalendarioHoy De(DateTime local, RocolaOsFechasArchivo archivo)
        {
            if (archivo == null) archivo = RocolaOsFechasArchivo.Vacio;
            DateTime dia = local.Date;
            int cuenta0; DateTime? fuegos0 = ProximosFuegos(local, archivo, out cuenta0);
            HoyGuardado g = Volatile.Read(ref hoyGuardado);
            if (g != null && g.Dia == dia && ReferenceEquals(g.Archivo, archivo) && g.Hoy.ProximosFuegos == fuegos0 && g.Hoy.CuentaFuegos == cuenta0) return g.Hoy;
            RocolaOsCalendarioHoy nuevo = ArmaHoy(local, dia, archivo);
            Volatile.Write(ref hoyGuardado, new HoyGuardado { Dia = dia, Archivo = archivo, Hoy = nuevo });
            return nuevo;
        }
        private static RocolaOsCalendarioHoy ArmaHoy(DateTime local, DateTime dia, RocolaOsFechasArchivo archivo)
        {
            List<RocolaOsFiesta> fiestas = DeFabrica(dia);
            List<RocolaOsFechaPropia> propias = new List<RocolaOsFechaPropia>();
            List<string> mensajes = new List<string>();
            foreach (RocolaOsFechasArchivo.Renglon r in archivo.Renglones)
            {
                if (!EsEseDia(r, dia)) continue;
                if (r.Tipo == "quitar")
                {
                    string q = r.Texto.Trim().ToLowerInvariant();
                    fiestas.RemoveAll(x => q.Length == 0 || x.Clave == q || Sin(x.Nombre) == Sin(q));
                }
            }
            foreach (RocolaOsFechasArchivo.Renglon r in archivo.Renglones)
            {
                if (!EsEseDia(r, dia)) continue;
                if (r.Tipo == "cumple" || r.Tipo == "aniversario") propias.Add(new RocolaOsFechaPropia(r.Tipo, r.Texto));
                else if (r.Tipo == "fiesta") fiestas.Add(Propia(r.Texto));
                else if (r.Tipo == "mensaje") mensajes.Add(r.Texto);
            }
            if (mensajes.Count == 0) foreach (RocolaOsFiesta f in fiestas) if (!string.IsNullOrEmpty(f.Mensaje)) mensajes.Add(f.Mensaje);
            int cuenta;
            DateTime? fuegos = ProximosFuegos(local, archivo, out cuenta);
            return new RocolaOsCalendarioHoy(fiestas.ToArray(), propias.ToArray(), mensajes.ToArray(), fuegos, cuenta);
        }
        private static RocolaOsFiesta Propia(string texto)
        {
            string nombre = texto; uint[] colores = { Oro, Azul };
            int b = texto.IndexOf('|');
            if (b >= 0)
            {
                nombre = texto.Substring(0, b).Trim();
                List<uint> c = new List<uint>();
                foreach (string s in texto.Substring(b + 1).Split(','))
                {
                    string t = s.Trim().TrimStart('#'); uint v;
                    if (t.Length == 6 && uint.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) c.Add(0xFF000000u | v);
                }
                if (c.Count > 0) colores = c.ToArray();
            }
            return new RocolaOsFiesta("propia", nombre, colores, "", "", "¡Hoy es " + nombre + "!");
        }
        // sin acentos y en minusculas (para «quitar»; sin ICU: a mano, lo de las fiestas)
        private static string Sin(string s)
        {
            StringBuilder sb = new StringBuilder(s.Length);
            foreach (char ch in s.ToLowerInvariant())
            {
                int i = "áéíóúüñ".IndexOf(ch);
                sb.Append(i >= 0 ? "aeiouun"[i] : ch == ' ' ? '_' : ch);
            }
            return sb.ToString();
        }

        // (30-11-2026, revision) un renglon del 29-02 vale el 28-02 en los anos que no son bisiestos.
        private static bool EsEseDia(RocolaOsFechasArchivo.Renglon r, DateTime dia)
        {
            if (r.Dia == dia.Day && r.Mes == dia.Month) return true;
            return r.Dia == 29 && r.Mes == 2 && dia.Month == 2 && dia.Day == 28 && !DateTime.IsLeapYear(dia.Year);
        }

        // LOS PROXIMOS FUEGOS (FI4): su comienzo (hora local) si es en las proximas 24 h o empezaron hace menos de 4 min; si no, null. De fabrica:
        // el Grito (15-9, 23:00) y Ano Nuevo (1-1, 00:00, con 10 s de cuenta antes). rocola_fechas.txt manda en su fecha («fuegos;HH:MM» o «;no»).
        internal static DateTime? ProximosFuegos(DateTime local, RocolaOsFechasArchivo archivo, out int cuenta)
        {
            cuenta = 0;
            for (int k = -1; k <= 1; k++)
            {
                DateTime dia = local.Date.AddDays(k);
                TimeSpan? h = null; int c = 0;
                if (dia.Month == 9 && dia.Day == 15) h = GritoHora;
                if (RocolaOsDoce.Va && dia.Month == 12 && dia.Day == 25) h = TimeSpan.Zero;   // (las 12 de Nochebuena: RocolaOs.LasDoce.cs)
                if (dia.Month == 1 && dia.Day == 1) { h = TimeSpan.Zero; c = CuentaAnioNuevo; }
                if (archivo != null)
                    foreach (RocolaOsFechasArchivo.Renglon r in archivo.Renglones)
                        if (r.Tipo == "fuegos" && EsEseDia(r, dia))
                        {
                            TimeSpan x;
                            if (r.Texto == "no") h = null; else if (RocolaOsFechasArchivo.Hora(r.Texto, out x)) { h = x; c = (x == TimeSpan.Zero && dia.Month == 1 && dia.Day == 1) ? CuentaAnioNuevo : 0; }
                        }
                if (!h.HasValue) continue;
                DateTime inicio = dia + h.Value;
                if (local >= inicio.AddSeconds(RocolaOsDoce.Vigente(inicio))) continue;
                if (inicio - local > TimeSpan.FromHours(24)) continue;
                cuenta = c;
                return inicio;
            }
            return null;
        }
    }
}
