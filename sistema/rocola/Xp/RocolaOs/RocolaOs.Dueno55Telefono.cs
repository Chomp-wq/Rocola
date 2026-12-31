// ROCOLA OS (la 55, encargo del dueno: X8, X9 y X10 en el TELEFONO). Las ordenes api/dueno/... y lo que la pagina del telefono pone para ellas.
//   La semana (X8, clave telefono_semana)        GET api/dueno/semana
//   Revisar la biblioteca (X9, revisa_biblioteca) GET api/dueno/revision;  POST api/dueno/revisar, listo, juntar?k=&n=, separar?k=, distintos?k=, borrar?r=, deshacer?t=, devolver-papelera?p=
//   Cosas escondidas (X10, esconder)             GET api/dueno/escondidas, api/dueno/buscar?q=;  POST api/dueno/esconder?id=&disco=, devolver?t=&r=
// Todo corre en el hilo de la pantalla (RocolaOsTelefonoMando.Ejecuta -> RocolaOs.Encarga), como lo de Ctrl+F3, y la bitacora apunta el NOMBRE del telefono.
// Solo el telefono del DUENO: uno de encargado (RocolaOsDueno.EsEncargado, que pone la rama de los encargados) recibe 403.
// La pagina: cuatro propiedades (Css, HtmlVistas, HtmlMas, Js) que dan texto VACIO si sus claves estan apagadas, asi la pagina sale igual que la base byte a byte.
// El JS es ES5 como el de las demas piezas, escapa todo lo que escribe y no usa nada fuera de la propia rocola.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        // lo que el buscador propio de «Cosas escondidas» encontro (token -> Track o Album), 10 minutos
        private sealed class DuenoHallado { internal object Dato; internal long Hasta; internal string Tel; }
        private readonly Dictionary<string, DuenoHallado> duenoHallados = new Dictionary<string, DuenoHallado>(StringComparer.Ordinal);

        private static string DQ(string s) { return RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(s ?? "")); }

        // (en el hilo de la pantalla) orden: api/dueno/<...>
        internal string RocolaOsDuenoOrden(string nombre, string orden, Dictionary<string, string> q, out int codigo, out string mal)
        {
            codigo = 200; mal = null; string v;
            string que = orden.Substring("api/dueno/".Length);
            if (RocolaOsDueno.EsEncargado(nombre)) { codigo = 403; mal = "Eso solo lo puede hacer el teléfono del dueño."; return null; }
            switch (que)
            {
                case "semana":
                    if (!RocolaOsDueno.Semana) break;
                    return TfRespuesta("\"semana\":" + RocolaOsSemanaMonedas.Json(DateTime.Now, RocolaOsSemanaMonedas.DelDiario()));
                case "revision":
                    if (!RocolaOsDueno.RevisaTel) break;
                    return TfRespuesta("\"revision\":" + RocolaOsDuenoRevisionJson());
                case "revisar":
                    if (!RocolaOsDueno.RevisaTel) break;
                    if (RocolaOsRevisa.Corriendo) return TfRespuesta("\"resultado\":{\"ok\":true,\"ya\":true}");
                    RocolaOsRevisaPide();
                    RocolaOs.Apunta(RocolaOsDueno.Bitacora, "el telefono «" + nombre + "» pidio revisar la biblioteca ahora");
                    return TfRespuesta("\"resultado\":{\"ok\":true}");
                case "listo":   // (cel-6) salio de «Revisar la música» o de «Escondidas»: la biblioteca se vuelve a leer ya, sin esperar los 15 s
                    if (!RocolaOsDueno.RevisaTel && !RocolaOsDueno.EsconderTel) break;
                    RocolaOsDuenoReleeYa();
                    return TfRespuesta("\"resultado\":{\"ok\":true}");
                case "juntar":
                case "separar":
                case "distintos":
                {
                    if (!RocolaOsDueno.RevisaTel) break;
                    if (!q.TryGetValue("k", out v) || string.IsNullOrEmpty(v)) { codigo = 400; mal = "Falta qué artista."; return null; }
                    return RocolaOsDuenoArtistas(nombre, que, v, q, out codigo, out mal);
                }
                case "borrar":
                {
                    if (!RocolaOsDueno.RevisaTel) break;
                    if (!q.TryGetValue("r", out v) || string.IsNullOrEmpty(v)) { codigo = 400; mal = "Falta qué archivo."; return null; }
                    return RocolaOsDuenoBorra(nombre, v, out codigo, out mal);
                }
                case "deshacer":
                {
                    if (!RocolaOsDueno.RevisaTel) break;
                    long t;
                    if (!q.TryGetValue("t", out v) || !long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out t)) { codigo = 400; mal = "Falta qué deshacer."; return null; }
                    if (!RocolaOsPapeleraDeshace(t, nombre)) { codigo = 409; mal = "Ya no se puede deshacer: ya pasó a la papelera de la música (de ahí se devuelve)."; return null; }
                    return TfRespuesta("\"resultado\":{\"ok\":true}");
                }
                case "devolver-papelera":
                {
                    if (!RocolaOsDueno.RevisaTel) break;
                    return RocolaOsDuenoDevuelvePapelera(nombre, q, out codigo, out mal);
                }
                case "escondidas":
                    if (!RocolaOsDueno.EsconderTel) break;
                    return TfRespuesta("\"escondidas\":" + RocolaOsDuenoEscondidasJson());
                case "buscar":
                    if (!RocolaOsDueno.EsconderTel) break;
                    q.TryGetValue("q", out v);
                    return TfRespuesta("\"halla\":" + RocolaOsDuenoBusca(nombre, v));
                case "esconder":
                {
                    if (!RocolaOsDueno.EsconderTel) break;
                    if (!q.TryGetValue("id", out v) || string.IsNullOrEmpty(v)) { codigo = 400; mal = "Falta qué esconder."; return null; }
                    string d; bool disco = q.TryGetValue("disco", out d) && d == "1";
                    return RocolaOsDuenoEsconde(nombre, v, disco, out codigo, out mal);
                }
                case "devolver":
                {
                    if (!RocolaOsDueno.EsconderTel) break;
                    string r;
                    if (!q.TryGetValue("t", out v) || v == null || v.Length != 1 || "cds".IndexOf(v[0]) < 0 || !q.TryGetValue("r", out r) || string.IsNullOrEmpty(r)) { codigo = 400; mal = "Falta qué devolver."; return null; }
                    RocolaOsEscondida e = RocolaOsAliasEsconder.Devuelve(v[0], r);
                    if (e == null) { codigo = 404; mal = "Eso ya no está escondido."; return null; }
                    RocolaOs.Apunta(RocolaOsDueno.Bitacora, "el telefono «" + nombre + "» devolvio " + (e.Tipo == 'd' ? "el disco" : "la cancion") + " «" + e.Titulo + "» (" + e.Ref + ")");
                    RocolaOsDuenoRelee("se devolvio algo escondido");
                    return TfRespuesta("\"resultado\":{\"ok\":true,\"t\":" + DQ(e.Titulo) + "}");
                }
            }
            codigo = 404; mal = "Eso está apagado en esta rocola."; return null;
        }

        // ================================================================== X9: lo que vio la revision
        private string RocolaOsDuenoRevisionJson()
        {
            RocolaOsRevisa.Resultado r = RocolaOsRevisa.Ultimo;
            StringBuilder s = new StringBuilder(4096);
            s.Append("{\"corriendo\":").Append(RocolaOsRevisa.Corriendo ? "true" : "false");
            s.Append(",\"aviso\":").Append(DQ(RocolaOsDuenoAviso));
            // borrar: en gris con el motivo si el disco quedo «sin revisar» (cada archivo dice luego si su disco es de solo lectura)
            RocolaOsPapeleraMusica.FotoDisco disco = RocolaOsPapeleraMusica.Foto ?? RocolaOsPapeleraMusica.TomaFoto(AllMusicRoots().ToArray());   // (cel-4) ya leida por el hilo del telefono
            string general = disco.General;
            s.Append(",\"noBorra\":").Append(DQ(general));
            Func<string, string> motivo = delegate (string ruta)
            {
                if (general != null) return general;
                string raiz = RocolaOsPapeleraMusica.RaizDe(ruta, disco.Raices);
                if (raiz == null) return "Ese archivo ya no está en la música de la rocola.";
                string m; disco.No.TryGetValue(raiz, out m); return m;
            };
            if (r == null) s.Append(",\"hay\":false");
            else
            {
                DateTime hoy = DateTime.Now.Date;
                string cuando = r.Cuando.Date == hoy ? "hoy a las " + r.Cuando.ToString("HH:mm", CultureInfo.InvariantCulture)
                    : r.Cuando.Date == hoy.AddDays(-1) ? "ayer a las " + r.Cuando.ToString("HH:mm", CultureInfo.InvariantCulture)
                    : "el " + r.Cuando.Day + " de " + RocolaOsDueno.Mes(r.Cuando.Month) + " a las " + r.Cuando.ToString("HH:mm", CultureInfo.InvariantCulture);
                s.Append(",\"hay\":true,\"cuando\":").Append(DQ(cuando)).Append(",\"discos\":").Append(r.Discos).Append(",\"canciones\":").Append(r.Canciones)
                 .Append(",\"nPar\":").Append(r.NParecidos).Append(",\"nRep\":").Append(r.NRepetidas).Append(",\"nSin\":").Append(r.NSinPortada).Append(",\"nDan\":").Append(r.NDanados);
                s.Append(",\"par\":[");
                int n = 0;
                foreach (RocolaOsRevisa.Parecido p in r.Parecidos)
                {
                    if (RocolaOsAliasEsconder.EsDistinto(p.Clave) || RocolaOsAliasEsconder.EstaJuntado(p.Clave)) continue;
                    s.Append(n++ > 0 ? "," : "").Append("{\"k\":").Append(DQ(p.Clave)).Append(",\"n\":[");
                    for (int i = 0; i < p.Nombres.Count; i++) s.Append(i > 0 ? "," : "").Append(DQ(p.Nombres[i]));
                    s.Append("],\"d\":[");
                    for (int i = 0; i < p.Discos.Count; i++) s.Append(i > 0 ? "," : "").Append(p.Discos[i]);
                    s.Append("]}");
                }
                s.Append("],\"rep\":[");
                n = 0;
                foreach (RocolaOsRevisa.Repetida rp in r.Repetidas)
                {
                    s.Append(n++ > 0 ? "," : "").Append("{\"t\":").Append(DQ(rp.Titulo)).Append(",\"a\":").Append(DQ(rp.Artista)).Append(",\"c\":[");
                    for (int i = 0; i < rp.Copias.Count; i++)
                    {
                        RocolaOsRevisa.Copia c = rp.Copias[i];
                        s.Append(i > 0 ? "," : "").Append("{\"r\":").Append(RocolaOsTelefonoServidor.Q(c.Ruta)).Append(",\"d\":").Append(DQ(c.Disco)).Append(",\"s\":").Append(((int)Math.Round(c.Seg)).ToString(CultureInfo.InvariantCulture))
                         .Append(",\"e\":").Append(RocolaOsPapeleraEsperando(c.Ruta)).Append(",\"no\":").Append(DQ(motivo(c.Ruta))).Append('}');
                    }
                    s.Append("]}");
                }
                s.Append("],\"sin\":[");
                n = 0;
                foreach (RocolaOsRevisa.SinPortada sp in r.SinPortadas) s.Append(n++ > 0 ? "," : "").Append("{\"a\":").Append(DQ(sp.Artista)).Append(",\"n\":").Append(DQ(sp.Nombre)).Append('}');
                s.Append("],\"dan\":[");
                n = 0;
                foreach (RocolaOsRevisa.Danado d in r.Danados)
                    s.Append(n++ > 0 ? "," : "").Append("{\"r\":").Append(RocolaOsTelefonoServidor.Q(d.Ruta)).Append(",\"t\":").Append(DQ(d.Titulo)).Append(",\"a\":").Append(DQ(d.Artista))
                     .Append(",\"m\":").Append(DQ(d.Motivo)).Append(",\"e\":").Append(RocolaOsPapeleraEsperando(d.Ruta)).Append(",\"no\":").Append(DQ(motivo(d.Ruta))).Append('}');
                s.Append(']');
            }
            s.Append(",\"jun\":[");
            int nj = 0;
            foreach (RocolaOsJuntado j in RocolaOsAliasEsconder.Juntados())
            {
                s.Append(nj++ > 0 ? "," : "").Append("{\"k\":").Append(DQ(j.Clave)).Append(",\"n\":").Append(DQ(j.Nombre)).Append(",\"v\":[");
                for (int i = 0; i < j.Variantes.Count; i++) s.Append(i > 0 ? "," : "").Append(DQ(j.Variantes[i]));
                s.Append("]}");
            }
            s.Append("],\"pap\":[");
            List<RocolaOsPiezaMusica> pap = disco.Piezas;
            duenoPapelera = pap;
            for (int i = 0; i < pap.Count && i < 200; i++)
            {
                RocolaOsPiezaMusica p = pap[i];
                string rel = p.Original ?? p.Nombre;
                try { if (p.Original != null && p.Original.StartsWith(p.Raiz, StringComparison.OrdinalIgnoreCase)) rel = p.Original.Substring(p.Raiz.Length).TrimStart('/'); } catch { }
                s.Append(i > 0 ? "," : "").Append("{\"i\":").Append(i).Append(",\"p\":").Append(RocolaOsTelefonoServidor.Q(p.Ruta)).Append(",\"n\":").Append(DQ(rel)).Append(",\"dia\":").Append(DQ(p.Cuando.Day + " " + RocolaOsDueno.MesCorto(p.Cuando.Month)))
                 .Append(",\"quedan\":").Append(Math.Max(0, RocolaOsPapeleraMusica.Dias - (int)(DateTime.Now - p.Cuando).TotalDays)).Append('}');
            }
            s.Append("]}");
            return s.ToString();
        }
        private List<RocolaOsPiezaMusica> duenoPapelera;

        private string RocolaOsDuenoArtistas(string nombre, string que, string k, Dictionary<string, string> q, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            DateTime ahora = DateTime.Now;
            if (que == "juntar")
            {
                RocolaOsRevisa.Resultado r = RocolaOsRevisa.Ultimo;
                RocolaOsRevisa.Parecido p = r == null ? null : r.Parecidos.Find(x => x.Clave == k);
                if (p == null || p.Nombres.Count < 2) { codigo = 404; mal = "Ese par ya no está en la revisión."; return null; }
                // el nombre que se queda: el que pidio el telefono (si es uno de ellos) o el de mas discos
                string n, quiere; int mejor = 0;
                for (int i = 1; i < p.Nombres.Count; i++) if (p.Discos[i] > p.Discos[mejor]) mejor = i;
                n = p.Nombres[mejor];
                if (q.TryGetValue("n", out quiere) && quiere != null && p.Nombres.Contains(quiere)) n = quiere;
                if (!RocolaOsAliasEsconder.Junta(k, n, p.Nombres, ahora)) { codigo = 409; mal = "No se pudo juntar."; return null; }
                RocolaOs.Apunta(RocolaOsDueno.Bitacora, "el telefono «" + nombre + "» junto los artistas «" + string.Join("», «", p.Nombres) + "» como «" + n + "»");
                RocolaOsDuenoRelee("se juntaron artistas");
                return TfRespuesta("\"resultado\":{\"ok\":true,\"n\":" + DQ(n) + "}");
            }
            if (que == "separar")
            {
                RocolaOsJuntado j = RocolaOsAliasEsconder.Separa(k, false, ahora);
                if (j == null) { codigo = 404; mal = "Esos artistas ya no están juntados."; return null; }
                RocolaOs.Apunta(RocolaOsDueno.Bitacora, "el telefono «" + nombre + "» separo otra vez «" + j.Nombre + "» (" + string.Join(", ", j.Variantes) + ")");
                RocolaOsDuenoRelee("se separaron artistas");
                return TfRespuesta("\"resultado\":{\"ok\":true}");
            }
            // «son distintos»: no vuelve a preguntar por ese par
            RocolaOsAliasEsconder.Separa(k, true, ahora);
            RocolaOsRevisa.QuitaParecido(k);
            RocolaOs.Apunta(RocolaOsDueno.Bitacora, "el telefono «" + nombre + "» dijo que son artistas distintos (" + k + ")");
            return TfRespuesta("\"resultado\":{\"ok\":true}");
        }

        // BORRAR (que nunca borra): solo una copia de una repetida o un archivo danado que la revision vio; a la papelera de la musica en 5 s
        private string RocolaOsDuenoBorra(string nombre, string ruta, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            RocolaOsRevisa.Resultado r = RocolaOsRevisa.Ultimo;
            if (r == null) { codigo = 404; mal = "Aún no hay revisión."; return null; }
            string que = null;
            foreach (RocolaOsRevisa.Repetida rp in r.Repetidas)
            {
                int i = rp.Copias.FindIndex(c => string.Equals(c.Ruta, ruta, StringComparison.Ordinal));
                if (i < 0) continue;
                // siempre queda al menos una copia: no se manda la ultima que no esta ya en camino a la papelera
                int otras = 0;
                foreach (RocolaOsRevisa.Copia c in rp.Copias) if (c.Ruta != ruta && RocolaOsPapeleraEsperando(c.Ruta) == 0 && File.Exists(c.Ruta)) otras++;
                if (otras == 0) { codigo = 409; mal = "Es la única copia que queda de esa canción: no se borra."; return null; }
                que = rp.Titulo + " · " + rp.Artista + " (en «" + rp.Copias[i].Disco + "»)";
                break;
            }
            if (que == null)
                foreach (RocolaOsRevisa.Danado d in r.Danados) if (string.Equals(d.Ruta, ruta, StringComparison.Ordinal)) { que = (d.Titulo ?? "") + " · " + (d.Artista ?? "") + " (dañado)"; break; }
            if (que == null) { codigo = 404; mal = "Ese archivo no está en la revisión: solo se borran repetidas y dañadas."; return null; }
            if (!File.Exists(ruta)) { RocolaOsRevisa.Quita(ruta); codigo = 404; mal = "Ese archivo ya no está."; return null; }
            long token;
            string no = RocolaOsPapeleraPide(ruta, nombre, que, out token);
            if (no != null) { codigo = 409; mal = no; return null; }
            return TfRespuesta("\"resultado\":{\"ok\":true,\"t\":" + token.ToString(CultureInfo.InvariantCulture) + ",\"seg\":" + (RocolaOsPapeleraMusica.DeshacerMs / 1000) + ",\"suena\":" + (RocolaOsEnColaOSonando(ruta) ? "true" : "false") + "}");
        }

        private string RocolaOsDuenoDevuelvePapelera(string nombre, Dictionary<string, string> q, out int codigo, out string mal)
        {
            codigo = 200; mal = null; string v; int i;
            string raiz, pieza;
            if (q.TryGetValue("p", out v))
            {   // (la 59, ERRORES-59 punto 18) por su nombre (la ruta en la papelera): la que se ve en ESTE telefono, aunque otro haya cambiado la lista
                if (!RocolaOsPapeleraMusica.DeRuta(v, AllMusicRoots(), out raiz, out pieza)) { codigo = 404; mal = "Eso ya no está en la papelera de la música. Vuelve a abrir la lista."; return null; }
            }
            else
            {   // (una pagina de antes, sin recargar: por su lugar en la lista, como antes)
                List<RocolaOsPiezaMusica> l = duenoPapelera;
                if (l == null || !q.TryGetValue("i", out v) || !int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out i) || i < 0 || i >= l.Count) { codigo = 404; mal = "La lista cambió. Vuelve a abrirla."; return null; }
                raiz = l[i].Raiz; pieza = l[i].Nombre;
            }
            string no = RocolaOsPapeleraMusica.NoSePuede(Path.Combine(raiz, RocolaOsPapeleraMusica.Carpeta, pieza));
            if (no != null) { codigo = 409; mal = no; return null; }
            duenoPapelera = null;
            RocolaOs.Hilo("dueno:papelera-devuelve", delegate
            {
                string original, rd = RocolaOsPapeleraMusica.Devuelve(raiz, pieza, out original);
                RocolaOs.Apunta(RocolaOsDueno.Bitacora, rd == null ? "el telefono «" + nombre + "» devolvio de la papelera de la musica: " + original : "no se pudo devolver «" + pieza + "» de la papelera (pidio «" + nombre + "»): " + rd);
                RocolaOs.Encarga("dueno:papelera-devuelta", delegate { RocolaOsDuenoAviso = rd; if (rd == null) RocolaOsDuenoRelee("se devolvio algo de la papelera de la musica"); });
            });
            return TfRespuesta("\"resultado\":{\"ok\":true}");
        }

        // ================================================================== X10: esconder
        private string RocolaOsDuenoEscondidasJson()
        {
            List<RocolaOsEscondida> l = RocolaOsAliasEsconder.Escondidas();
            l.Reverse();   // lo ultimo escondido, arriba
            int nc = 0, nd = 0;
            StringBuilder s = new StringBuilder(1024);
            s.Append("{\"lista\":[");
            for (int i = 0; i < l.Count; i++)
            {
                RocolaOsEscondida e = l[i]; if (e.Tipo == 'd') nd++; else nc++;
                string dia = "";
                DateTime f; if (DateTime.TryParseExact(e.Dia, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out f)) dia = f.Day + " " + RocolaOsDueno.MesCorto(f.Month);
                s.Append(i > 0 ? "," : "").Append("{\"t\":\"").Append(e.Tipo).Append("\",\"r\":").Append(RocolaOsTelefonoServidor.Q(e.Ref)).Append(",\"n\":").Append(DQ(e.Titulo)).Append(",\"a\":").Append(DQ(e.Artista)).Append(",\"dia\":").Append(DQ(dia)).Append('}');
            }
            s.Append("],\"canciones\":").Append(nc).Append(",\"discos\":").Append(nd).Append('}');
            return s.ToString();
        }

        // el buscador propio (canciones y discos de la musica de la rocola), por si «Pedir musica» esta apagado o para esconder un disco entero
        private string RocolaOsDuenoBusca(string nombre, string texto)
        {
            texto = (texto ?? "").Trim(); if (texto.Length > 80) texto = texto.Substring(0, 80);
            long ahora = Environment.TickCount64;
            foreach (string k in new List<string>(duenoHallados.Keys)) if (duenoHallados[k].Hasta < ahora) duenoHallados.Remove(k);
            if (duenoHallados.Count > 400) TfPodaViejos(duenoHallados, 300, v => v.Hasta, v => v.Tel);
            string norm = MotorBusqueda.Normaliza(texto);
            StringBuilder s = new StringBuilder(2048);
            s.Append("{\"q\":").Append(RocolaOsTelefonoServidor.Q(texto)).Append(",\"lista\":[");
            int n = 0;
            if (norm.Length >= 2 && !libBuilding && albums != null)
            {
                string[] toks = norm.Split(' ');
                int nd = 0;
                foreach (Album a in albums)
                {
                    if (nd >= 6) break;
                    if (a == null || a.IsTop || string.IsNullOrEmpty(a.Folder) || a.Tracks.Count == 0 || RocolaOsAliasEsconder.Disco(a.Folder)) continue;   // (la 70) el que ya esta escondido, no
                    string key = MotorBusqueda.Normaliza((a.Name ?? "") + " " + (a.Artist ?? ""));
                    bool todas = true;
                    foreach (string t in toks) if (t.Length > 0 && key.IndexOf(t, StringComparison.Ordinal) < 0) { todas = false; break; }
                    if (!todas) continue;
                    string id = TfToken(); duenoHallados[id] = new DuenoHallado { Dato = a, Hasta = ahora + 600000, Tel = nombre };
                    s.Append(n++ > 0 ? "," : "").Append("{\"id\":").Append(RocolaOsTelefonoServidor.Q(id)).Append(",\"disco\":true,\"t\":").Append(DQ(a.Name)).Append(",\"a\":").Append(DQ(a.Artist)).Append(",\"c\":").Append(a.Tracks.Count).Append('}');
                    nd++;
                }
                HashSet<string> vistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                int nc = 0;
                foreach (SearchItem si in TfBuscaLocal(texto, norm))
                {
                    if (nc >= 12) break;
                    if (si.Kind != 2 || si.TrackRef == null || string.IsNullOrEmpty(si.TrackRef.Path) || !vistas.Add(si.TrackRef.Path)) continue;
                    if (RocolaOsAliasEsconder.Cancion(si.TrackRef.Path) || (si.AlbumRef != null && RocolaOsAliasEsconder.Disco(si.AlbumRef.Folder))) continue;
                    string id = TfToken(); duenoHallados[id] = new DuenoHallado { Dato = si, Hasta = ahora + 600000, Tel = nombre };
                    s.Append(n++ > 0 ? "," : "").Append("{\"id\":").Append(RocolaOsTelefonoServidor.Q(id)).Append(",\"disco\":false,\"t\":").Append(DQ(TelTitulo(si.TrackRef.Title, si.TrackRef.Path))).Append(",\"a\":").Append(DQ(RocolaOsD59bQuien(si.AlbumRef, si.TrackRef, si.TrackRef.Artist)))
                     .Append(",\"d\":").Append(DQ(si.TrackRef.Album)).Append('}');
                    nc++;
                }
            }
            s.Append("]}");
            return s.ToString();
        }

        // esconder: el id es de una busqueda de «Pedir musica» (tfRes) o del buscador propio; disco=1 esconde el disco entero de esa cancion
        private string RocolaOsDuenoEsconde(string nombre, string id, bool disco, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            long ahora = Environment.TickCount64;
            object dato = null;
            TfResultado tr; DuenoHallado dh;
            if (tfRes.TryGetValue(id, out tr) && tr.Hasta >= ahora) dato = tr.Dato;
            else if (duenoHallados.TryGetValue(id, out dh) && dh.Hasta >= ahora) dato = dh.Dato;
            if (dato == null) { codigo = 404; mal = "Esa búsqueda ya caducó. Busca otra vez."; return null; }
            char tipo; string r, titulo, artista;
            SearchItem si = dato as SearchItem; Album al = dato as Album; RocolaOsSpotifyPista sp = dato as RocolaOsSpotifyPista;
            if (si != null && si.AlbumRef != null && (disco || si.TrackRef == null) && !si.AlbumRef.IsTop) al = si.AlbumRef;
            if (al != null && (disco || si == null))
            {
                if (al.IsTop || string.IsNullOrEmpty(al.Folder)) { codigo = 409; mal = "Ese disco no se puede esconder."; return null; }
                tipo = 'd'; r = al.Folder; titulo = al.Name ?? ""; artista = al.Artist ?? "";
            }
            else if (si != null && si.TrackRef != null && !string.IsNullOrEmpty(si.TrackRef.Path))
            {
                tipo = 'c'; r = si.TrackRef.Path; titulo = si.TrackRef.Title ?? ""; artista = si.TrackRef.Artist ?? "";
            }
            else if (sp != null && !string.IsNullOrEmpty(sp.Uri))
            {
                tipo = 's'; r = sp.Uri; titulo = sp.Titulo ?? ""; artista = sp.Artista ?? "";
            }
            else { codigo = 409; mal = "Eso no se puede esconder."; return null; }
            if (!RocolaOsAliasEsconder.Esconde(tipo, r, titulo, artista, DateTime.Now))
                return TfRespuesta("\"resultado\":{\"ok\":true,\"t\":\"" + tipo + "\",\"r\":" + RocolaOsTelefonoServidor.Q(r) + ",\"n\":" + DQ(titulo) + ",\"ya\":true}");
            RocolaOs.Apunta(RocolaOsDueno.Bitacora, "el telefono «" + nombre + "» escondio " + (tipo == 'd' ? "el disco" : tipo == 's' ? "la cancion de Spotify" : "la cancion") + " «" + titulo + "» de «" + artista + "» (" + r + "); el archivo no se toca");
            if (tipo != 's') RocolaOsDuenoRelee("se escondio algo");
            return TfRespuesta("\"resultado\":{\"ok\":true,\"t\":\"" + tipo + "\",\"r\":" + RocolaOsTelefonoServidor.Q(r) + ",\"n\":" + DQ(titulo) + "}");
        }
    }

    // ====================================================================== LA PAGINA
    internal static class RocolaOsDuenoPagina
    {
        private static bool Alguna { get { return RocolaOsDueno.Semana || RocolaOsDueno.RevisaTel || RocolaOsDueno.EsconderTel; } }
        internal static string Css { get { return Alguna ? css : ""; } }
        internal static string HtmlVistas
        {
            get
            {
                if (!Alguna) return "";
                return (RocolaOsDueno.Semana ? vSemana : "") + (RocolaOsDueno.RevisaTel ? vRevisa : "") + (RocolaOsDueno.EsconderTel ? vEsc : "") + comun;
            }
        }
        internal static string HtmlMas
        {
            get
            {
                if (!Alguna) return "";
                return "<div class=\"t lista\" id=\"duMas\">\n" + (RocolaOsDueno.Semana ? filaSemana : "") + (RocolaOsDueno.RevisaTel ? filaRevisa : "") + (RocolaOsDueno.EsconderTel ? filaEsc : "") + "</div>\n";
            }
        }
        internal static string Js
        {
            get
            {
                if (!Alguna) return "";
                return "var DU={sem:" + (RocolaOsDueno.Semana ? "1" : "0") + ",rev:" + (RocolaOsDueno.RevisaTel ? "1" : "0") + ",esc:" + (RocolaOsDueno.EsconderTel ? "1" : "0") + "};\n" + js;
            }
        }

        private const string css = """
.duc{background:var(--t2);border:1px solid var(--bd);border-radius:12px;padding:10px 12px;margin:8px 0}.duc b{font-size:16px}.duc .pq{margin-top:2px}
.dutot{display:flex;justify-content:space-between;align-items:flex-start;gap:8px}.dutot .g{font-size:44px;font-weight:800;line-height:1}.dutot .d{font-size:22px;font-weight:800;text-align:right}.dutot .d.up{color:var(--ve)}.dutot .d.dn{color:var(--ro)}
.dubars{display:flex;align-items:flex-end;gap:8px;height:150px;margin:10px 0 4px}.dubars .dd{flex:1;display:flex;align-items:flex-end;gap:3px;height:100%}.dubars .dd i{flex:1;border-radius:3px 3px 0 0;min-height:2px;background:#3a4668}.dubars .dd i.a{background:var(--am)}
.duhrs{display:flex;align-items:flex-end;gap:4px;height:120px;margin:10px 0 4px}.duhrs i{flex:1;border-radius:3px 3px 0 0;min-height:2px;background:#a7762f}.duhrs i.p{background:var(--am)}
.dulab{display:flex;gap:4px;font-size:12px;color:var(--mu)}.dulab span{flex:1;text-align:center}.dulab.d{gap:8px}
.duley{font-size:13px;color:var(--mu);margin-top:4px}.duley i{display:inline-block;width:10px;height:10px;border-radius:2px;background:var(--am);margin-right:4px}.duley i.p{background:#3a4668}
.duk{font-size:12px;font-weight:800;border-radius:99px;padding:1px 8px;background:rgba(184,106,0,.18);color:var(--am);border:1px solid #7a5a1a;flex:none}.duk.z{background:var(--t2);color:var(--mu);border-color:var(--bd)}
.dupar{background:var(--t2);border:1px solid var(--bd);border-radius:12px;padding:10px 12px;margin:8px 0}.dupar .nn{display:flex;justify-content:space-between;gap:8px;font-weight:700;font-size:16px}.dupar .nn span{font-weight:400;color:var(--mu);font-size:14px;white-space:nowrap}
.dubt{display:flex;gap:8px;margin-top:8px}.dubt button{flex:1;margin:0}
.dufil{display:flex;gap:8px;align-items:center;padding:8px 0;border-top:1px solid var(--bd)}.dufil:first-of-type{border-top:0}.dufil .tx{flex:1;min-width:0}.dufil b,.dufil .pq{display:block;overflow:hidden;text-overflow:ellipsis}.dufil button{flex:none;margin:0;width:auto;padding:8px 12px}
.dusnack{position:fixed;left:12px;right:12px;bottom:calc(74px + env(safe-area-inset-bottom));max-width:496px;margin:0 auto;background:#10151f;color:#eef1fa;border:1px solid var(--bd);border-radius:12px;padding:10px 12px;display:flex;justify-content:space-between;align-items:center;gap:10px;z-index:41;box-shadow:0 6px 22px rgba(0,0,0,.45)}.dusnack b{white-space:nowrap;overflow:hidden;text-overflow:ellipsis;display:block}.dusnack button{background:none;border:0;color:var(--am);font-weight:800;font-size:15px;padding:6px 4px;cursor:pointer;flex:none}.dusnack.oculto{display:none}
#vDuRevisa .li>div:first-child{flex:1}
.duhoja{position:fixed;left:0;right:0;top:0;bottom:0;background:rgba(0,0,0,.55);z-index:42;display:flex;align-items:flex-end;justify-content:center}.duhoja.oculto{display:none}.duhoja>div{background:var(--t1);border:1px solid var(--bd);border-radius:18px 18px 0 0;padding:14px 16px calc(16px + env(safe-area-inset-bottom));width:100%;max-width:520px}.duhoja h2{margin:6px 0 8px;font-size:19px}.duhoja .asa{width:46px;height:5px;border-radius:9px;background:var(--bd);margin:0 auto}
button.du-e{flex:none;width:auto;margin:0 6px 0 0;padding:8px 12px}
""";

        private const string filaSemana = """
 <div class="li" data-du="Semana"><div><b>La semana</b><span class="idn">IDEA NUEVA</span><div class="pq">Monedas por día y por hora, contra la semana pasada.</div></div>›</div>

""";
        private const string filaRevisa = """
 <div class="li" data-du="Revisa"><div><b>Revisar la biblioteca</b><span class="idn">IDEA NUEVA</span><div class="pq">Artistas que parecen el mismo, repetidas, sin portada y dañadas.</div></div>›</div>

""";
        private const string filaEsc = """
 <div class="li" data-du="Esc"><div><b>Cosas escondidas</b><span class="idn">IDEA NUEVA</span><div class="pq">Las canciones y discos que escondiste; devuélvelas aquí.</div></div>›</div>

""";

        private const string vSemana = """
<div class="t oculto" id="vDuSemana"><button class="atras" data-duvuelve="mas" type="button">‹ Y más</button><h2>La semana</h2><div class="pq" id="duSemRango"></div><div id="duSemC" class="pq" style="margin-top:8px">Cargando…</div></div>

""";
        private const string vRevisa = """
<div class="t oculto" id="vDuRevisa"><button class="atras" data-duvuelve="mas" type="button">‹ Y más</button><h2>Revisar la biblioteca</h2><div class="pq" id="duRevTx">Cargando…</div>
 <div class="lista" id="duRevLista" style="margin-top:8px">
  <div class="li" data-du="RevPar"><div><b>Artistas que parecen el mismo</b><div class="pq" id="duRevParEj">Escritos distinto, con o sin acento</div></div><span class="duk" id="duNPar">0</span>›</div>
  <div class="li" data-du="RevRep"><div><b>Canciones repetidas</b><div class="pq">La misma en dos discos, con la misma duración</div></div><span class="duk" id="duNRep">0</span>›</div>
  <div class="li" data-du="RevSin"><div><b>Discos sin portada</b><div class="pq">Salen con la portada dibujada</div></div><span class="duk" id="duNSin">0</span>›</div>
  <div class="li" data-du="RevDan"><div><b>Archivos dañados</b><div class="pq">No se pueden tocar; no se piden</div></div><span class="duk" id="duNDan">0</span>›</div>
 </div>
 <div class="lista" style="margin-top:8px">
  <div class="li" data-du="RevJun"><div><b>Artistas juntados</b><div class="pq">Los que juntaste; aquí los separas otra vez</div></div><span class="duk z" id="duNJun">0</span>›</div>
  <div class="li" data-du="RevPap"><div><b>Papelera de la música</b><div class="pq">Lo que borraste; se devuelve igual. Se vacía sola a los 30 días.</div></div><span class="duk z" id="duNPap">0</span>›</div>
 </div>
 <button class="btn s" id="duRevYa" type="button">Revisar ahora</button><div class="pq" id="duRevEst"></div></div>
<div class="t oculto" id="vDuRevPar"><button class="atras" data-duvuelve="Revisa" type="button">‹ Revisar la biblioteca</button><h2>Artistas que parecen el mismo</h2>
 <div class="pq"><b>Juntar</b>: la rocola los muestra como uno solo, en la pared y en el buscador. No cambia ni mueve ningún archivo y se puede deshacer. <b>Son distintos</b>: no vuelve a preguntar por ese par.</div><div id="duParL"></div><div class="pq" id="duParPie"></div></div>
<div class="t oculto" id="vDuRevRep"><button class="atras" data-duvuelve="Revisa" type="button">‹ Revisar la biblioteca</button><h2>Canciones repetidas</h2>
 <div class="pq">La misma canción en dos discos. «Borrar» nunca borra de verdad: manda ese archivo a la papelera de la música, en el mismo disco, de donde se devuelve igual. Siempre queda al menos una copia.</div><div id="duRepL"></div><div class="pq" id="duRepPie"></div></div>
<div class="t oculto" id="vDuRevSin"><button class="atras" data-duvuelve="Revisa" type="button">‹ Revisar la biblioteca</button><h2>Discos sin portada</h2>
 <div class="pq">Salen en la pared con la portada dibujada. Para ponerles una, copia una imagen (folder.jpg) en la carpeta del disco.</div><div id="duSinL"></div><div class="pq" id="duSinPie"></div></div>
<div class="t oculto" id="vDuRevDan"><button class="atras" data-duvuelve="Revisa" type="button">‹ Revisar la biblioteca</button><h2>Archivos dañados</h2>
 <div class="pq">La rocola no los puede tocar y no se pueden pedir. «Borrar» los manda a la papelera de la música (no se borran de verdad).</div><div id="duDanL"></div><div class="pq" id="duDanPie"></div></div>
<div class="t oculto" id="vDuRevJun"><button class="atras" data-duvuelve="Revisa" type="button">‹ Revisar la biblioteca</button><h2>Artistas juntados</h2>
 <div class="pq">La rocola los muestra con un solo nombre. «Separar» los deja como estaban; los archivos nunca se tocaron.</div><div id="duJunL"></div></div>
<div class="t oculto" id="vDuRevPap"><button class="atras" data-duvuelve="Revisa" type="button">‹ Revisar la biblioteca</button><h2>Papelera de la música</h2>
 <div class="pq">Lo que se mandó a la papelera desde aquí. «Devolver» lo regresa a su carpeta, idéntico. También se devuelve en la rocola: Ctrl+F3 → Archivos → Papelera.</div><div id="duPapL"></div></div>

""";
        private const string vEsc = """
<div class="t oculto" id="vDuEsc"><button class="atras" data-duvuelve="mas" type="button">‹ Y más</button><h2>Cosas escondidas</h2>
 <div class="pq">Lo que escondiste. No sale en la pared ni en el buscador; los archivos siguen en el disco. «Devolver» la hace salir otra vez.</div>
 <div class="duc" id="duEscC"><div class="pq">Cargando…</div></div>
 <div class="pq" style="margin-top:12px">ESCONDER OTRA</div><input type="text" id="duEscQ" maxlength="80" placeholder="Canción, disco o artista" autocomplete="off" autocapitalize="off" spellcheck="false"><div id="duEscR"></div></div>

""";
        private const string comun = """
<div class="dusnack oculto" id="duSnack"><b id="duSnackT"></b><button id="duSnackB" type="button">Deshacer</button></div>
<div class="duhoja oculto" id="duHoja"><div><div class="asa"></div><h2 id="duHojaT"></h2><p id="duHojaX"></p><p class="pq" id="duHojaP"></p><button class="btn" id="duHojaSi" type="button"></button><button class="btn s oculto" id="duHojaOtro" type="button"></button><button class="btn s" id="duHojaNo" type="button">Cancelar</button></div></div>

""";

        private const string js = """
/* ---- la 55, el dueno: la semana (X8), revisar la biblioteca (X9) y cosas escondidas (X10) ---- */
(function(){
var G=function(i){return document.getElementById(i)},R=null,vis='',snT=null,snFin=0,snUndo=null,hojaCb=null,hojaCb2=null,escTim=null,escUlt='';
function e(s){return String(s==null?'':s).replace(/[&<>"']/g,function(c){return {'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]})}
function avisa(m){if(window.avisa)window.avisa(m)}
function pide(ruta,metodo,q){return fetch(B+'api/dueno/'+ruta+(q?'?'+q:''),{method:metodo||'GET',cache:'no-store'}).then(function(r){if(r.status==401){quitado();return null}
 return r.json().catch(function(){return {}}).then(function(j){j=j||{};j._st=r.status;if(j.error)avisa(j.error);return j})},function(){if(metodo=='POST')avisa('No llegó a la rocola. Revisa el WiFi.');return null}).catch(function(){return null})}
function mmss(s){var m=Math.floor(s/60),x=s%60;return m+':'+(x<10?'0':'')+x}
function n0(n){return String(n).replace(/\B(?=(\d{3})+(?!\d))/g,' ')}
/* las vistas */
var V=['vDuSemana','vDuRevisa','vDuRevPar','vDuRevRep','vDuRevSin','vDuRevDan','vDuRevJun','vDuRevPap','vDuEsc'];
var MAP={Semana:'vDuSemana',Revisa:'vDuRevisa',RevPar:'vDuRevPar',RevRep:'vDuRevRep',RevSin:'vDuRevSin',RevDan:'vDuRevDan',RevJun:'vDuRevJun',RevPap:'vDuRevPap',Esc:'vDuEsc'};
/* (ARR55, E1) las vistas del dueno se abren DENTRO de «Y mas», como la de Anuncios del bar: la pestana «Y mas» queda marcada y arriba no salen el
   aviso ni «Algo paso» del Inicio. Al cargar se pasan a #pMas; el aviso de abajo y la hoja de confirmar van al body (se usan en las dos pestanas) */
(function(){var M=G('pMas');if(!M)return;for(var i=0;i<V.length;i++){var el=G(V[i]);if(el)M.appendChild(el)}var s=G('duSnack'),h=G('duHoja');if(s)document.body.appendChild(s);if(h)document.body.appendChild(h)})();
function duVe(x){var id=MAP[x]||'',M=G('pMas');vis=id?x:'';
 if(M){var l=M.children;for(var i=0;i<l.length;i++){var c=l[i];if(V.indexOf(c.id)>=0)continue;var d=c.getAttribute('data-du-d');
  if(id&&d===null){c.setAttribute('data-du-d',c.style.display||'-');c.style.display='none'}else if(!id&&d!==null){c.style.display=d=='-'?'':d;c.removeAttribute('data-du-d')}}}
 for(var j=0;j<V.length;j++){var el=G(V[j]);if(el)el.className='t'+(V[j]==id?'':' oculto')}
 window.scrollTo(0,0);
 if(x=='Semana')semana();else if(x&&x.indexOf('Rev')==0)revision();else if(x=='Esc')escondidas()}
function abre(x){if(tab!='mas')irTab('mas');duVe(x)}
var duIrTab=irTab;irTab=function(t){if(vis)duVe('');duIrTab(t)};window.irTab=irTab;
document.addEventListener('click',function(ev){var t=ev.target.closest?ev.target.closest('[data-du],[data-duvuelve]'):null;if(!t)return;ev.preventDefault();
 var d=t.getAttribute('data-du');if(d){abre(d);return}var v=t.getAttribute('data-duvuelve');if(v=='mas')duVe('');else abre(v)});
/* las filas de «Y más» van en la misma lista de las ideas, antes del recorrido de bocinas */
(function(){var L=G('idMasLista'),D=G('duMas');if(!L||!D)return;var ref=L.querySelector('[data-ir="Rec"]');while(D.firstChild){var c=D.firstChild;if(c.nodeType==1)L.insertBefore(c,ref);else D.removeChild(c)}D.parentNode.removeChild(D)})();
/* el aviso de abajo con «Deshacer» (5 s) */
function snack(txt,seg,undo){var s=G('duSnack');snUndo=undo;snFin=Date.now()+seg*1000;G('duSnackT').textContent=txt;s.className='dusnack';clearInterval(snT);
 function tic(){var q=Math.max(0,Math.ceil((snFin-Date.now())/1000));G('duSnackB').textContent='Deshacer ('+q+')';if(q<=0){clearInterval(snT);s.className='dusnack oculto';snUndo=null;if(vis)duVe(vis)}}
 G('duSnackB').style.display=undo?'':'none';tic();snT=setInterval(tic,300)}
G('duSnackB').onclick=function(){var u=snUndo;snUndo=null;clearInterval(snT);G('duSnack').className='dusnack oculto';if(u)u()};
/* la pregunta (hoja de abajo) */
function hoja(t,x,p,si,cb,otro,cb2){G('duHojaT').textContent=t;G('duHojaX').innerHTML=x;G('duHojaP').textContent=p||'';G('duHojaSi').textContent=si;hojaCb=cb;hojaCb2=cb2||null;
 var o=G('duHojaOtro');o.className='btn s'+(otro?'':' oculto');o.textContent=otro||'';G('duHoja').className='duhoja'}
function cierra(){G('duHoja').className='duhoja oculto';hojaCb=null;hojaCb2=null}
G('duHojaSi').onclick=function(){var c=hojaCb;cierra();if(c)c()};G('duHojaOtro').onclick=function(){var c=hojaCb2;cierra();if(c)c()};G('duHojaNo').onclick=cierra;
G('duHoja').addEventListener('click',function(ev){if(ev.target===G('duHoja'))cierra()});
/* ---- X8 la semana ---- */
function semana(){if(!DU.sem)return;pide('semana').then(function(j){var S=j&&j.semana;if(!S)return;G('duSemRango').textContent=S.rango;
 var mx=1,i;for(i=0;i<S.dias.length;i++)mx=Math.max(mx,S.dias[i].a,S.dias[i].p);
 var h='<div class="duc"><div class="dutot"><div><div class="g">'+n0(S.total)+'</div><div class="pq">monedas esta semana</div></div><div><div class="d '+(S.sube?'up':'dn')+'">'+e(S.dif||'—')+'</div><div class="pq" style="text-align:right">la pasada: '+n0(S.pasada)+'</div></div></div></div>';
 h+='<div class="duc"><div class="pq">MONEDAS POR DÍA</div><div class="dubars">';
 for(i=0;i<S.dias.length;i++){var d=S.dias[i];h+='<div class="dd" title="'+e(d.l)+': '+d.a+' (la pasada '+d.p+')"><i style="height:'+Math.max(1,Math.round(d.p*100/mx))+'%"></i><i class="a" style="height:'+Math.max(1,Math.round(d.a*100/mx))+'%"></i></div>'}
 h+='</div><div class="dulab d">';for(i=0;i<S.dias.length;i++)h+='<span>'+e(S.dias[i].l)+'</span>';
 h+='</div><div class="duley"><i></i>esta semana &nbsp;<i class="p"></i>la pasada'+(S.fuerte?' · día más fuerte: <b>'+e(S.fuerte)+'</b>':'')+'</div></div>';
 if(S.horas.length){var mh=1;for(i=0;i<S.horas.length;i++)mh=Math.max(mh,S.horas[i].n);
  h+='<div class="duc"><div class="pq">POR HORA (TODA LA SEMANA)</div><div class="duhrs">';for(i=0;i<S.horas.length;i++)h+='<i'+(S.horas[i].pico?' class="p"':'')+' style="height:'+Math.max(1,Math.round(S.horas[i].n*100/mh))+'%" title="'+S.horas[i].h+' h: '+S.horas[i].n+'"></i>';
  h+='</div><div class="dulab">';for(i=0;i<S.horas.length;i++)h+='<span>'+S.horas[i].h+'</span>';h+='</div><div class="pq" style="margin-top:6px">Hora pico: <b>'+e(S.pico)+'</b> ('+S.picoN+' monedas)</div></div>'}
 else h+='<div class="duc"><div class="pq">POR HORA</div><div class="pq">Aún no hay monedas por hora esta semana: se cuentan desde que se prendió «La semana».</div></div>';
 h+='<p class="pq">Son solo conteos de monedas. No dice qué canciones fueron las más pedidas.</p>';G('duSemC').innerHTML=h})}
/* ---- X9 revisar la biblioteca ---- */
function revision(){if(!DU.rev)return;pide('revision').then(function(j){if(!j||!j.revision)return;R=j.revision;pintaRev()})}
function pintaRev(){var r=R;if(!r)return;
 G('duRevTx').innerHTML=(r.hay?'Revisada '+e(r.cuando)+': '+n0(r.discos)+' discos y '+n0(r.canciones)+' canciones. Solo mira y avisa: <b>nada se borra de verdad</b> (lo que mandes a la papelera se devuelve igual).':'Aún no se ha revisado: se revisa sola una vez al día con la rocola libre.')+(r.corriendo?' Revisando ahora…':'');
 G('duNPar').textContent=r.nPar||0;G('duNRep').textContent=r.nRep||0;G('duNSin').textContent=r.nSin||0;G('duNDan').textContent=r.nDan||0;G('duNJun').textContent=r.jun.length;G('duNPap').textContent=r.pap.length;
 if(r.par&&r.par.length)G('duRevParEj').textContent='«'+r.par[0].n[0]+'» y «'+r.par[0].n[1]+'»';
 G('duRevYa').disabled=!!r.corriendo;G('duRevEst').textContent=r.aviso?'Lo último no salió: '+r.aviso:'';
 var h='',i,k;
 /* artistas */
 var P=r.par||[];for(i=0;i<P.length;i++){var p=P[i],nn='';for(k=0;k<p.n.length;k++)nn+='<div class="nn">'+e(p.n[k])+'<span>'+p.d[k]+(p.d[k]==1?' disco':' discos')+'</span></div>';
  h+='<div class="dupar" data-k="'+e(p.k)+'">'+nn+'<div class="dubt"><button class="btn" data-a="juntar" type="button">Juntar</button><button class="btn s" data-a="distintos" type="button">Son distintos</button></div></div>'}
 G('duParL').innerHTML=h||'<p class="pq">No hay artistas que se parezcan.</p>';G('duParPie').textContent=P.length?P.length+' de '+(r.nPar||P.length)+(P.length<r.nPar?' (los primeros)':''):'';
 /* repetidas */
 h='';var Q=r.rep||[];for(i=0;i<Q.length;i++){var q=Q[i],c='';for(k=0;k<q.c.length;k++){var x=q.c[k];
   c+='<div class="dufil"><div class="tx"><span class="pq">en «'+e(x.d)+'» · '+mmss(x.s)+(x.e?' · <b>'+(x.e==2?'va a la papelera al acabar de sonar':'a la papelera en un momento')+'</b>':'')+'</span>'+(x.no?'<span class="pq">'+e(x.no)+'</span>':'')+'</div><button class="btn s" data-b="'+e(x.r)+'" data-que="'+e('«'+q.t+'» en «'+x.d+'»')+'" type="button"'+(x.no||x.e?' disabled':'')+'>Borrar</button></div>'}
  h+='<div class="duc"><b>'+e(q.t)+'</b> <span class="pq" style="display:inline">· '+e(q.a)+'</span>'+c+'</div>'}
 G('duRepL').innerHTML=h||'<p class="pq">No hay canciones repetidas.</p>';G('duRepPie').textContent=Q.length?Q.length+' de '+(r.nRep||Q.length)+'. Una que está en la fila o sonando espera a que acabe.':'';
 /* sin portada */
 h='';var S=r.sin||[];for(i=0;i<S.length;i++)h+='<div class="dufil"><div class="tx"><b>'+e(S[i].n)+'</b><span class="pq">'+e(S[i].a)+'</span></div></div>';
 G('duSinL').innerHTML=h?'<div class="duc">'+h+'</div>':'<p class="pq">Todos los discos tienen portada.</p>';G('duSinPie').textContent=S.length?S.length+' de '+(r.nSin||S.length):'';
 /* danados */
 h='';var D=r.dan||[];for(i=0;i<D.length;i++){var d=D[i];h+='<div class="dufil"><div class="tx"><b>'+e(d.t||'(sin título)')+'</b><span class="pq">'+e(d.a)+(d.m?' · '+e(d.m):'')+(d.e?' · <b>a la papelera en un momento</b>':'')+'</span>'+(d.no?'<span class="pq">'+e(d.no)+'</span>':'')+'</div><button class="btn s" data-b="'+e(d.r)+'" data-que="'+e('«'+(d.t||'(sin título)')+'» (dañado)')+'" type="button"'+(d.no||d.e?' disabled':'')+'>Borrar</button></div>'}
 G('duDanL').innerHTML=h?'<div class="duc">'+h+'</div>':'<p class="pq">No hay archivos dañados.</p>';G('duDanPie').textContent=D.length?D.length+' de '+(r.nDan||D.length):'';
 /* juntados */
 h='';var J=r.jun||[];for(i=0;i<J.length;i++)h+='<div class="dufil" data-k="'+e(J[i].k)+'"><div class="tx"><b>'+e(J[i].n)+'</b><span class="pq">'+e(J[i].v.join(' · '))+'</span></div><button class="btn s" data-a="separar" type="button">Separar</button></div>';
 G('duJunL').innerHTML=h?'<div class="duc">'+h+'</div>':'<p class="pq">No has juntado ningún artista.</p>';
 /* papelera */
 h='';var Pp=r.pap||[];for(i=0;i<Pp.length;i++)h+='<div class="dufil"><div class="tx"><b>'+e(Pp[i].n)+'</b><span class="pq">el '+e(Pp[i].dia)+' · se borra para siempre en '+Pp[i].quedan+(Pp[i].quedan==1?' día':' días')+'</span></div><button class="btn s" data-p="'+e(Pp[i].p)+'" type="button"'+(r.noBorra?' disabled':'')+'>Devolver</button></div>';
 G('duPapL').innerHTML=h?'<div class="duc">'+h+'</div>':'<p class="pq">La papelera de la música está vacía.</p>'+(r.noBorra?'<p class="pq">'+e(r.noBorra)+'</p>':'')}
if(DU.rev){
 G('duRevYa').onclick=function(){this.disabled=true;pide('revisar','POST').then(function(j){G('duRevEst').textContent=j&&j.resultado?'Se revisa en cuanto la rocola esté libre (sin música, fila ni créditos). Puede tardar unos minutos.':'';revision()})};
 G('duParL').addEventListener('click',function(ev){var b=ev.target.closest?ev.target.closest('[data-a]'):null;if(!b)return;var box=b.closest('.dupar'),k=box.getAttribute('data-k'),a=b.getAttribute('data-a');b.disabled=true;
  pide(a,'POST','k='+encodeURIComponent(k)).then(function(j){if(!j||!j.resultado){b.disabled=false;return}
   if(a=='juntar'){box.querySelector('.dubt').outerHTML='<div class="pq" style="margin-top:6px"><b style="color:var(--ve)">✓ Juntados</b> · la rocola los muestra como «'+e(j.resultado.n)+'» · <a href="#" class="idl" data-sep="'+e(k)+'">Deshacer</a></div>'}
   else box.parentNode.removeChild(box)})});
 G('duParL').addEventListener('click',function(ev){var a=ev.target.closest?ev.target.closest('[data-sep]'):null;if(!a)return;ev.preventDefault();pide('separar','POST','k='+encodeURIComponent(a.getAttribute('data-sep'))).then(function(){revision()})});
 G('duJunL').addEventListener('click',function(ev){var b=ev.target.closest?ev.target.closest('[data-a]'):null;if(!b)return;var k=b.closest('.dufil').getAttribute('data-k');b.disabled=true;pide('separar','POST','k='+encodeURIComponent(k)).then(function(){revision()})});
 function borra(ev){var b=ev.target.closest?ev.target.closest('[data-b]'):null;if(!b||b.disabled)return;var ruta=b.getAttribute('data-b'),que=b.getAttribute('data-que');
  hoja('¿Borrar '+que+'?','No se borra de verdad: el archivo va a la <b>papelera de la música</b>, en el mismo disco, y de ahí se devuelve idéntico (aquí o en Ctrl+F3 → Archivos → Papelera). Se vacía sola a los 30 días.','Tienes 5 segundos para deshacerlo. Si está en la fila o sonando, espera a que acabe.','Borrar',function(){
   b.disabled=true;pide('borrar','POST','r='+encodeURIComponent(ruta)).then(function(j){if(!j||!j.resultado){b.disabled=false;return}var t=j.resultado.t;
    snack('A la papelera · '+que,j.resultado.seg||5,function(){pide('deshacer','POST','t='+t).then(function(){revision()})});revision()})})}
 G('duRepL').addEventListener('click',borra);G('duDanL').addEventListener('click',borra);
 G('duPapL').addEventListener('click',function(ev){var b=ev.target.closest?ev.target.closest('[data-p]'):null;if(!b||b.disabled)return;b.disabled=true;
  pide('devolver-papelera','POST','p='+encodeURIComponent(b.getAttribute('data-p'))).then(function(j){if(j&&j.resultado){b.textContent='Devuelta ✓';setTimeout(revision,1500)}else b.disabled=false})});
}
/* ---- X10 esconder ---- */
function escondidas(){if(!DU.esc)return;pide('escondidas').then(function(j){var X=j&&j.escondidas;if(!X)return;var h='',i;
 var cab=[];if(X.canciones)cab.push(X.canciones+(X.canciones==1?' canción':' canciones'));if(X.discos)cab.push(X.discos+(X.discos==1?' disco':' discos'));
 if(!X.lista.length)h='<div class="pq">No has escondido nada.</div>';else h='<div class="pq">'+e(cab.join(' y ').toUpperCase())+'</div>';
 for(i=0;i<X.lista.length;i++){var x=X.lista[i];h+='<div class="dufil"><div class="tx"><b>'+e(x.n)+(x.t=='d'?' (disco)':'')+'</b><span class="pq">'+e(x.a)+(x.t=='s'?' · Spotify':'')+(x.dia?' · '+(x.t=='d'?'escondido':'escondida')+' el '+e(x.dia):'')+'</span></div><button class="btn s" data-dt="'+x.t+'" data-dr="'+e(x.r)+'" type="button">Devolver</button></div>'}
 G('duEscC').innerHTML=h})}
function devuelve(t,r){return pide('devolver','POST','t='+t+'&r='+encodeURIComponent(r))}
function esconde(id,disco,titulo,btn){return pide('esconder','POST','id='+encodeURIComponent(id)+(disco?'&disco=1':'')).then(function(j){if(!j||!j.resultado){if(btn)btn.disabled=false;return}var R2=j.resultado;
 if(btn){var fila=btn.closest('.idr,.dufil,.pdi');if(fila)fila.style.opacity='.4';if(!/pdmas/.test(btn.className))btn.textContent='Escondida'}
 snack((R2.t=='d'?'Escondido':'Escondida')+' · '+(R2.n||titulo),5,function(){devuelve(R2.t,R2.r).then(function(){if(btn){btn.disabled=false;if(!/pdmas/.test(btn.className))btn.textContent='Esconder';var f=btn.closest('.idr,.dufil,.pdi');if(f)f.style.opacity=''}if(vis=='Esc')escondidas()})});
 if(vis=='Esc')escondidas()})}
function preguntaEsconde(id,titulo,disco,discoNombre,btn){
 hoja('¿Esconder «'+titulo+'»?','Ya no sale en la pared ni en el buscador. El archivo <b>no se toca</b>: sigue en el disco y sigue en tus respaldos.','La devuelves cuando quieras en «Cosas escondidas» (Y más).',disco?'Esconder el disco':'Esconder',
  function(){btn.disabled=true;esconde(id,disco,titulo,btn)},
  (!disco&&discoNombre)?'Esconder todo el disco «'+discoNombre+'»':null,function(){btn.disabled=true;esconde(id,true,discoNombre,btn)})}
if(DU.esc){
 G('duEscC').addEventListener('click',function(ev){var b=ev.target.closest?ev.target.closest('[data-dt]'):null;if(!b)return;b.disabled=true;devuelve(b.getAttribute('data-dt'),b.getAttribute('data-dr')).then(function(){escondidas()})});
 G('duEscQ').addEventListener('input',function(){var q=this.value.trim();escUlt=q;clearTimeout(escTim);if(q.length<2){G('duEscR').innerHTML='';return}
  escTim=setTimeout(function(){pide('buscar','GET','q='+encodeURIComponent(q)).then(function(j){if(!j||!j.halla||q!=escUlt)return;var L=j.halla.lista,h='',i;
   for(i=0;i<L.length;i++){var x=L[i];h+='<div class="dufil"><div class="tx"><b>'+e(x.t)+(x.disco?' (disco) · '+x.c+(x.c==1?' canción':' canciones'):'')+'</b><span class="pq">'+e(x.a)+(x.d?' · '+e(x.d):'')+'</span></div><button class="btn s" data-eid="'+e(x.id)+'" data-et="'+e(x.t)+'" data-ed="'+(x.disco?'1':'')+'" data-en="'+e(x.disco?'':x.d||'')+'" type="button">Esconder</button></div>'}
   G('duEscR').innerHTML=h||'<p class="pq">Nada en la música de la rocola con eso.</p>'})},400)});
 function clicEsc(ev){var b=ev.target.closest?ev.target.closest('[data-eid]'):null;if(!b||b.disabled)return;ev.stopPropagation();
  preguntaEsconde(b.getAttribute('data-eid'),b.getAttribute('data-et'),b.getAttribute('data-ed')=='1',b.getAttribute('data-en'),b)}
 G('duEscR').addEventListener('click',clicEsc);
 /* «Esconder» en los resultados de «Poner una canción»: desde la 57 es «⋯» despues de «Poner» (la fila nueva .pdi, con portada y el nombre completo, necesita el ancho); abre la misma hoja de siempre */
 var res=[G('pdRes'),G('pdSp')];
 function ponBotones(box){var bs=box.querySelectorAll('button[data-pid]');for(var i=0;i<bs.length;i++){var p=bs[i];if(p.nextSibling&&p.nextSibling.getAttribute&&p.nextSibling.getAttribute('data-eid'))continue;
  var fila=p.closest('.pdi,.idr'),t=fila?fila.querySelector('b'):null,pq=fila?fila.querySelector('.pa,.pq'):null,d='';if(pq&&box.id=='pdRes'){var m=pq.textContent.split(' · ');d=m.length>1?m.slice(1).join(' · '):''}
  var b=document.createElement('button');b.type='button';b.className='pdmas du-e';b.textContent='⋯';b.setAttribute('aria-label','Esconder');b.title='Esconder';b.setAttribute('data-eid',p.getAttribute('data-pid'));b.setAttribute('data-et',t?t.textContent:'');b.setAttribute('data-ed','');b.setAttribute('data-en',d);p.parentNode.insertBefore(b,p.nextSibling)}}
 for(var r=0;r<res.length;r++)if(res[r]){(function(box){box.addEventListener('click',clicEsc,true);if(window.MutationObserver)new MutationObserver(function(){ponBotones(box)}).observe(box,{childList:true})})(res[r])}
}
})();
""";
    }
}
