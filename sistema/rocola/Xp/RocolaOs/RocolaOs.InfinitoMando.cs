// ROCOLA OS (la 59, infinito-4, -5, -6, -7 y -10; decisiones F3 y F4): EL INFINITO, LO QUE EL DUENO LE MANDA DESDE EL CELULAR NUEVO.
//   - Las 5 pensadas con su porque; «Mas asi» (la que suena pasa a contar como puesta a mano); «Esta no» (salta y recuerda: solo esa cancion, el
//     artista por hoy, o el artista nunca en el infinito: rocola_infinito_no.txt); «Otras 5»; subir una a la fila (pasa a ser de telefono); quitarla.
//   - «¿Con que empezamos?»: un rumbo (infinito_rumbo = «ambiente|ms») que manda hasta que lo puesto despues lo vaya guiando.
//   Solo el telefono del dueno (las rutas no se apuntan para el encargado).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        internal const string RocolaOsInfClaveRumbo = "infinito_rumbo";
        private const string RocolaOsInfArchivoNo = "rocola_infinito_no.txt";

        // lo que hoy vale: en la fiesta manda su capa (RocolaOs.ModoFiesta.cs)
        internal static bool RocolaOsInfOn { get { return RocolaOs.AjusteSiNo(RocolaOsFiestaVa ? RocolaOsFiestaClaveInf : RocolaOsInfClaveOn); } }
        internal static int RocolaOsInfAnimo { get { return RocolaOs.AjusteEntero(RocolaOsFiestaVa ? RocolaOsFiestaClaveAnimo : RocolaOsInfClaveAnimo); } }
        // cambio el animo, la fiesta o el rumbo: se piensa otra vez (y las olas del animo Fiesta empiezan de nuevo)
        private void RocolaOsInfAnimoCambio()
        {
            rocolaOsInfOlaN = 0; rocolaOsInfOlaDesde = Environment.TickCount64;
            RocolaOsInfTiraPensadas(false);
        }
        private static int rocolaOsInfIds;
        private int rocolaOsInfOlaN; private long rocolaOsInfOlaDesde = Environment.TickCount64;

        // ---------------------------------------------------------------- lo que no quiere
        private sealed class InfNo { internal string Que = "", Clave = "", Texto = "", Dia = ""; internal readonly long Id = System.Threading.Interlocked.Increment(ref rocolaOsInfNoIds); }
        private static long rocolaOsInfNoIds;   // (la 65) el numero de cada una para «Regresar» del celular
        private List<InfNo> rocolaOsInfNo;
        private List<InfNo> RocolaOsInfNoLista()
        {
            if (rocolaOsInfNo != null) return rocolaOsInfNo;
            rocolaOsInfNo = new List<InfNo>();
            try
            {
                string[] rs = RocolaOsLeeLineas(RocolaOs.Datos(RocolaOsInfArchivoNo));   // (la 65: con su .bak si no se puede leer; antes quedaba vacia y la siguiente «Esta no» borraba las demas)
                if (rs != null)
                    foreach (string r in rs)
                    {
                        string[] c = r.Split('\t');
                        // (la 65, K-3) un «Varios» (o «www.musicagratis.com») que apunto el programa de antes no es un artista: dejaba fuera todos los recopilatorios. Con «|», es una cancion
                        if (c.Length >= 4 && c[0] != "cancion" && c[1].IndexOf('|') < 0 && (RocolaOsD59b.Generico(c[1]) || RocolaOsD59b.Generico(c[2]))) continue;
                        if (c.Length >= 4 && r[0] != '#') rocolaOsInfNo.Add(new InfNo { Que = c[0], Clave = c[1].Replace('|', '\n'), Texto = c[2], Dia = c[3] });
                    }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsInfFuncion, "leer lo que no quiere", ex); }
            return rocolaOsInfNo;
        }
        private void RocolaOsInfNoGuarda()
        {
            StringBuilder sb = new StringBuilder("# el infinito: lo que no quiere el dueno (cancion, hoy o nunca; clave, nombre, dia)\n");
            foreach (InfNo n in RocolaOsInfNoLista()) sb.Append(n.Que).Append('\t').Append(Limpio(n.Clave.Replace('\n', '|'))).Append('\t').Append(Limpio(n.Texto)).Append('\t').Append(n.Dia).Append('\n');
            string texto = sb.ToString();
            // (R3: el disco, en otro hilo; por RocolaOsEscribeDetras solo vale la ultima version: dos «Esta no» seguidos no dejan la lista vieja)
            string ruta = RocolaOs.Datos(RocolaOsInfArchivoNo);
            RocolaOsEscribeDetras.Guarda(RocolaOsGuardaDetras, ruta, () => RocolaOsEscribeSeguro(ruta, texto), ex => RocolaOs.Falla(RocolaOsInfFuncion, "guardar lo que no quiere", ex));
        }
        private static string RocolaOsInfHoy { get { return BusinessDay(DateTime.Now).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); } }
        // (RocolaOsInfPide) lo que nunca entra (no se perdona en ninguna vuelta)
        private void RocolaOsInfProhibe(InfPedido ped)
        {
            string hoy = RocolaOsInfHoy;
            foreach (InfNo n in RocolaOsInfNoLista()) if (n.Que != "hoy" || n.Dia == hoy) ped.Prohibidos.Add(n.Clave);
        }

        // ---------------------------------------------------------------- el porque, en palabras
        private static string RocolaOsInfPorqueCorto(InfEleccion e)
        {
            if (e == null) return "";
            if (e.Pieza != null && e.Pieza.Navidena) return "navideña de vez en cuando";
            if (e.Pieza != null && e.Pieza.Ancla.Length > 0) return (e.Pieza.AnclaManual ? "porque pusiste " : "parecida a ") + "«" + e.Pieza.Ancla + "»";
            return e.Por.StartsWith("sin nada", StringComparison.Ordinal) ? "lo que más suena aquí" : "al azar de tu música";
        }

        // ---------------------------------------------------------------- las rutas
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsInfApuntaRutas()
        {
            RocolaOsC59.Orden("inf/mas-asi", false, (f, p) => f.C59InfMasAsi(p));
            RocolaOsC59.Orden("inf/esta-no", false, (f, p) => f.C59InfEstaNo(p));
            RocolaOsC59.Orden("inf/otras", false, (f, p) => f.C59InfOtras(p));
            RocolaOsC59.Orden("inf/sube", false, (f, p) => f.C59InfSube(p));
            RocolaOsC59.Orden("inf/quita", false, (f, p) => f.C59InfQuita(p));
            RocolaOsC59.Orden("inf/empieza", false, (f, p) => f.C59InfEmpieza(p));
            RocolaOsC59.Orden("inf/nunca-quita", false, (f, p) => f.C59InfNuncaQuita(p));
            RocolaOsC59.Estados.Add((f, b, enc) => f.C59InfEstado(b, enc));
        }
        private string C59InfOk() { RocolaOsInfLatido(); return "\"ok\":1," + RocolaOsTelefonoCuerpo(); }
        private bool C59InfNoVa(RocolaOsC59Pide p) { if (RocolaOsInfVa && RocolaOsTelefonoPedir.Activa) return false; p.No(404, "El infinito está apagado en esta rocola."); return true; }

        private string C59InfMasAsi(RocolaOsC59Pide p)
        {
            if (C59InfNoVa(p)) return null;
            PlayItem n = nowPlaying;
            if (n == null || !RocolaOsInfEs(n)) return p.No(409, "Ahora no suena una del infinito.");
            if (TfEsOtra(p.Dato("cual"), TfTitulo(n))) return p.No(409, "Esa ya no suena.");   // (la 65, K-2) como «Esta no»: si ya empezo otra, no se anota la equivocada (la pagina de antes no la manda y vale igual)
            RocolaOsInfMiraLoQueSuena();
            if (rocolaOsInfVistos.Count > 0) rocolaOsInfVistos[rocolaOsInfVistos.Count - 1].Manual = true;   // (cuenta como puesta a mano: acerca los siguientes)
            RocolaOsInfRechazaNada();
            RocolaOsInfTiraPensadas(false); RocolaOsInfQuitaLaElegida(); RocolaOsInfGuardaHistorial();
            RocolaOs.Apunta(RocolaOsInfFuncion, "«" + p.Nombre + "»: mas asi («" + TfTitulo(n) + "»)");
            return C59InfOk();
        }
        // (mas asi / esta no) lo saltado desde aqui no cuenta como un salto corriente
        private void RocolaOsInfRechazaNada() { rocolaOsInfVistoMs = 0; }

        private string C59InfEstaNo(RocolaOsC59Pide p)
        {
            if (C59InfNoVa(p)) return null;
            string que = p.Dato("que");
            if (que != "cancion" && que != "hoy" && que != "nunca") return p.No(400, "Falta qué no quieres.");
            PlayItem n = nowPlaying;
            InfPieza x;
            if (n == null || !rocolaOsInfMarcas.TryGetValue(n, out x)) return p.No(409, "Ahora no suena una del infinito.");
            // (la 65, D-3) «cual»: la cancion que sonaba al abrir la hoja. Si acabo mientras se escogia, el «nunca» no le cae a la que empezo
            if (TfEsOtra(p.Dato("cual"), TfTitulo(n))) return p.No(409, "Esa ya no suena.");
            RocolaOsInfMiraLoQueSuena();   // (apunta la que suena antes de saltarla)
            List<InfNo> l = RocolaOsInfNoLista();
            string clave = que == "cancion" ? x.Clave : x.ArtKey, texto = que == "cancion" ? x.Titulo + " · " + x.Artista : x.Artista;
            if (que != "cancion" && RocolaOsD59b.Generico(x.ArtKey))
            {   // (la 65) una de un recopilatorio: su artista es el que canta, no «Varios» (se quedaban fuera TODOS los recopilatorios, y con «nunca», para siempre); si no se sabe, solo esa cancion
                string canta = RocolaOsD59bArtista(n, x.Artista);
                if (!RocolaOsD59b.Generico(canta)) { clave = RocolaOsInfArtKey(canta); texto = canta; }
                else { clave = x.Clave; texto = x.Titulo + " · " + x.Artista; if (que == "nunca") que = "cancion"; }
            }
            l.RemoveAll(v => v.Clave == clave || (v.Que == "hoy" && v.Dia != RocolaOsInfHoy));
            l.Add(new InfNo { Que = que, Clave = clave, Texto = texto, Dia = RocolaOsInfHoy });
            RocolaOsInfNoGuarda();
            rocolaOsInfTachadas.Add(x.Clave);
            RocolaOsInfRechazaNada();
            RocolaOsInfTiraPensadas(false); RocolaOsInfQuitaLaElegida();
            RocolaOs.Apunta(RocolaOsInfFuncion, "«" + p.Nombre + "»: esta no (" + que + "): «" + x.Titulo + "» de «" + x.Artista + "»");
            int codigo; string mal;
            string r = RocolaOsTfSalta(p.Nombre, null, out codigo, out mal);
            if (r == null) return p.No(codigo, mal);
            RocolaOsInfRechazaNada();
            return C59InfOk();
        }

        private string C59InfOtras(RocolaOsC59Pide p)
        {
            if (C59InfNoVa(p)) return null;
            lock (rocolaOsInfCerrojo) foreach (InfEleccion e in rocolaOsInfPensadas) rocolaOsInfTachadas.Add(e.Pieza.Clave);
            RocolaOsInfTiraPensadas(false);
            RocolaOs.Apunta(RocolaOsInfFuncion, "«" + p.Nombre + "» pidio otras 5");
            return C59InfOk();
        }

        private InfEleccion C59InfDe(string id)
        {
            int n; if (!int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out n)) return null;
            lock (rocolaOsInfCerrojo) foreach (InfEleccion e in rocolaOsInfPensadas) if (e.Id == n) return e;
            return null;
        }
        private string C59InfQuita(RocolaOsC59Pide p)
        {
            if (C59InfNoVa(p)) return null;
            InfEleccion e = C59InfDe(p.Dato("id"));
            if (e == null || !RocolaOsInfSiguienteQuita(e.Pieza.Clave)) return p.No(404, "Esa ya no está en la lista.");
            RocolaOs.Apunta(RocolaOsInfFuncion, "«" + p.Nombre + "» quito «" + e.Pieza.Titulo + "» de lo que sigue");
            return C59InfOk();
        }
        // subir una a la fila: pasa a ser del telefono (manda sobre el infinito, nunca devuelve credito)
        private string C59InfSube(RocolaOsC59Pide p)
        {
            if (C59InfNoVa(p)) return null;
            InfEleccion e = C59InfDe(p.Dato("id"));
            if (e == null) return p.No(404, "Esa ya no está en la lista.");
            if (TfFilaVa >= TfFilaMax) return p.No(409, "La fila está llena.");
            if (e.Pieza.PorResolver) { RocolaOsInfSiguienteToma(e.Pieza.Clave); return p.No(409, "Esa se está buscando en Spotify: tócala otra vez en un momento."); }
            InfEleccion t = RocolaOsInfTomaLista(e.Pieza.Clave);
            if (t == null) return p.No(404, "Esa ya no está en la lista.");
            PlayItem antesUltima = queue.Count > 0 ? queue[queue.Count - 1] : null, sonaba = nowPlaying;
            RocolaOsInfQuitaDeLaFila(false, "subio otra a la fila");
            if (!RocolaOsInfPone(t)) return p.No(409, "Esa no se pudo poner.");
            string ruta = t.Pieza.Ruta ?? t.Pieza.Uri;
            PlayItem it = TfLaNueva(antesUltima, sonaba, ruta);
            if (it != null)
            {
                rocolaOsInfMarcas.Remove(it);
                TfMarca m = TfDe(it, true); m.Tel = true; m.Quien = p.Nombre;
                if (ReferenceEquals(nowPlaying, it)) rocolaOsInfVisto = null;   // (se apunta como puesta a mano)
                SaveState();
            }
            RocolaOs.Apunta(RocolaOsInfFuncion, "«" + p.Nombre + "» subio a la fila «" + t.Pieza.Titulo + "»");
            return C59InfOk();
        }

        private static readonly string[] RocolaOsInfAmbientes = { "rock", "ochenta", "baladas", "cumbia", "pop", "electronica", "regueton", "rancheras", "aqui" };
        private string C59InfEmpieza(RocolaOsC59Pide p)
        {
            if (C59InfNoVa(p)) return null;
            string a = p.Dato("ambiente");
            if (Array.IndexOf(RocolaOsInfAmbientes, a) < 0) return p.No(400, "Ese ambiente no existe.");
            RocolaOs.PonAjuste(RocolaOsInfClaveRumbo, a + "|" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
            RocolaOs.PonAjuste(RocolaOsFiestaVa ? RocolaOsFiestaClaveInf : RocolaOsInfClaveOn, "1");
            lock (rocolaOsInfCerrojo) rocolaOsInfPensadas.Clear();
            RocolaOsInfAnimoCambio(); RocolaOsInfQuitaLaElegida(); RocolaOsInfDespierta();
            RocolaOs.Apunta(RocolaOsInfFuncion, "«" + p.Nombre + "» empezo el infinito por «" + a + "»");
            return C59InfOk();
        }
        private static bool RocolaOsInfRumboDe(out string ambiente, out long ms)
        {
            ambiente = null; ms = 0;
            string v = RocolaOs.Ajuste(RocolaOsInfClaveRumbo) ?? "";
            int i = v.IndexOf('|');
            if (i <= 0 || !long.TryParse(v.Substring(i + 1), NumberStyles.None, CultureInfo.InvariantCulture, out ms)) return false;
            ambiente = v.Substring(0, i);
            return Array.IndexOf(RocolaOsInfAmbientes, ambiente) >= 0;
        }

        private string C59InfNuncaQuita(RocolaOsC59Pide p)
        {
            // (la 65) por su numero y no por su lugar: con dos toques seguidos en «Regresar» la de abajo tomaba el lugar y tambien se quitaba
            List<InfNo> l = RocolaOsInfNoLista(); long id;
            int i = C59Num(p, "id", out id) ? l.FindIndex(n => n.Id == id) : -1; if (i < 0) return p.No(404, "Ya no está.");
            RocolaOs.Apunta(RocolaOsInfFuncion, "«" + p.Nombre + "» regreso «" + l[i].Texto + "»");
            l.RemoveAt(i); RocolaOsInfNoGuarda(); RocolaOsInfTiraPensadas(false);
            return C59InfOk();
        }

        // ---------------------------------------------------------------- el estado «c59.inf» (solo el dueno)
        private void C59InfEstado(StringBuilder b, bool encargado)
        {
            if (encargado || !RocolaOsInfVa || !RocolaOsTelefonoPedir.Activa) return;
            bool on = RocolaOsInfOn;
            b.Append("\"inf\":{\"on\":").Append(on ? 1 : 0).Append(",\"animo\":").Append(RocolaOsInfAnimo);
            InfPieza x;
            if (on && nowPlaying != null && rocolaOsInfMarcas.TryGetValue(nowPlaying, out x))
            {   // lo que suena es del infinito: por que
                string porque = x.Ancla.Length > 0 ? x.Ancla : x.Navidena ? "Navideña de vez en cuando" : "Al azar de tu música";
                string antes = x.Ancla.Length == 0 ? "" : x.AnclaManual ? "Porque pusiste" : "Se parece a";
                b.Append(",\"porque\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(porque))).Append(",\"antes\":").Append(RocolaOsTelefonoServidor.Q(antes));
            }
            if (on)
            {
                List<InfEleccion> l; lock (rocolaOsInfCerrojo) l = new List<InfEleccion>(rocolaOsInfPensadas);
                b.Append(",\"cinco\":[");
                for (int i = 0; i < l.Count && i < RocolaOsInfPensadasMax; i++)
                {
                    InfPieza q = l[i].Pieza;
                    string tapa = "";
                    try { tapa = q.D != null ? RocolaOsTelefonoTapas.Apunta(q.D.CoverPath, null) : ""; } catch { }
                    b.Append(i > 0 ? "," : "").Append("{\"id\":").Append(l[i].Id).Append(",\"titulo\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(TelTitulo(q.Titulo, q.Ruta ?? q.Uri ?? ""))))
                        .Append(",\"artista\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(q.Artista))).Append(",\"porque\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(RocolaOsInfPorqueCorto(l[i]))))
                        .Append(",\"spotify\":").Append(q.Ruta == null ? 1 : 0).Append(",\"tapa\":").Append(RocolaOsTelefonoServidor.Q(tapa)).Append('}');
                }
                b.Append(']');
            }
            List<InfNo> no = RocolaOsInfNoLista();
            b.Append(",\"nunca\":[");
            int k = 0;
            for (int i = 0; i < no.Count; i++)
                if (no[i].Que == "nunca" || no[i].Que == "cancion")
                    b.Append(k++ > 0 ? "," : "").Append("{\"id\":").Append(TelN(no[i].Id)).Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(no[i].Texto))).Append('}');
            b.Append("]},");
        }
        // ---------------------------------------------------------------- el animo «Fiesta»: sube dos horas y despues va por olas
        private static readonly double[] RocolaOsInfOla = { 0.0, 0.05, 0.10, 0.14, -0.10, -0.05 };   // cuatro subiendo y dos de descanso
        internal static double RocolaOsInfObjetivoFiesta(double deLoPuesto, double horas, int van, double sesgo)
        {
            double b = deLoPuesto >= 0 ? 0.5 * deLoPuesto + 0.30 : 0.60;
            double t = b + 0.14 * Math.Max(0, Math.Min(1.0, horas / 2.0)) + RocolaOsInfOla[Math.Abs(van) % RocolaOsInfOla.Length] + sesgo;
            return Math.Max(0.35, Math.Min(0.92, t));
        }

        // ---------------------------------------------------------------- «¿Con que empezamos?»
        private static readonly string[][] RocolaOsInfSiembra =
        {
            new[] { "rock", "Caifanes", "Maná", "Soda Stereo", "Héroes del Silencio", "Enanitos Verdes", "Café Tacvba", "Molotov", "La Ley", "Jaguares", "Hombres G" },
            new[] { "ochenta", "Michael Jackson", "Madonna", "Queen", "a-ha", "Cyndi Lauper", "Bon Jovi", "The Police", "Depeche Mode", "Duran Duran", "Phil Collins" },
            new[] { "baladas", "José José", "Camilo Sesto", "Juan Gabriel", "Luis Miguel", "Rocío Dúrcal", "José Luis Perales", "Ricardo Montaner", "Emmanuel", "Ana Gabriel", "Los Bukis" },
            new[] { "cumbia", "Los Ángeles Azules", "Celso Piña", "La Sonora Dinamita", "Marc Anthony", "Rubén Blades", "Joe Arroyo", "Grupo Niche", "Willie Colón", "Celia Cruz", "Aniceto Molina" },
            new[] { "pop", "Dua Lipa", "The Weeknd", "Harry Styles", "Taylor Swift", "Reik", "Sebastián Yatra", "Camila", "Ed Sheeran", "Bruno Mars", "Shakira" },
            new[] { "electronica", "David Guetta", "Daft Punk", "Avicii", "Calvin Harris", "Tiësto", "Martin Garrix", "The Chemical Brothers", "Swedish House Mafia", "Kygo", "Marshmello" },
            new[] { "regueton", "Daddy Yankee", "Don Omar", "Wisin & Yandel", "Bad Bunny", "J Balvin", "Karol G", "Tego Calderón", "Zion & Lennox", "Ozuna", "Maluma" },
            new[] { "rancheras", "Vicente Fernández", "Pedro Infante", "Javier Solís", "Antonio Aguilar", "Jorge Negrete", "José Alfredo Jiménez", "Lola Beltrán", "Amalia Mendoza", "Miguel Aceves Mejía", "Lucha Villa" },
        };
        // las semillas del ambiente: canciones de algunos de sus artistas (las de tu musica, o las conocidas de la tabla), como puestas a mano
        private static void RocolaOsInfSiembraAmbiente(InfIndice ix, string ambiente, List<InfSemilla> sem, Random rnd)
        {
            foreach (string[] e in RocolaOsInfSiembra)
            {
                if (e[0] != ambiente) continue;
                List<InfPieza> l = new List<InfPieza>();
                for (int i = 1; i < e.Length; i++)
                {
                    InfArtista a; if (!ix.Artistas.TryGetValue(RocolaOsInfArtKey(e[i]), out a) || ix.Fuera.Contains(a.Key)) continue;
                    RocolaOsInfArmaLocales(ix, a);
                    InfPieza x = a.Locales.Count > 0 ? a.Locales[rnd.Next(Math.Min(3, a.Locales.Count))] : a.Conocidas != null && a.Conocidas.Count > 0 ? a.Conocidas[0]
                        : a.DeSpotify != null && a.DeSpotify.Count > 0 ? a.DeSpotify[0] : new InfPieza { Titulo = "", Artista = a.Nombre, ArtKey = a.Key, Genero = a.Genero, Anio = a.Anio, Pais = a.Pais };
                    l.Add(x);
                }
                // (cuatro al azar, de peso parecido al de lo recien puesto: lo que se ponga despues tambien guia)
                for (int i = 0; i < 4 && l.Count > 0; i++) { int k = rnd.Next(l.Count); InfPieza p = l[k]; l.RemoveAt(k); RocolaOsInfCompleta(ix, p); sem.Add(new InfSemilla { P = p, Peso = 1.6, Manual = true }); }
            }
        }

    }
}
