// Lo esencial en pocas palabras: si la rocola esta en linea, si la actualizacion ya esta, los errores... (para el tablero y la terminal).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace RocolaCasa
{
    internal static class Resumen
    {
        internal static string S(JsonNode n) { try { return n == null ? "" : n.GetValueKind() == System.Text.Json.JsonValueKind.String ? n.GetValue<string>() : n.ToJsonString(); } catch { return ""; } }
        private static int I(string s) { return int.TryParse((s ?? "").Trim(), out int n) ? n : -1; }

        // Cuando escribio la rocola por ultima vez (null si no se sabe).
        internal static DateTimeOffset? Visto(JsonNode estado)
        {
            if (estado == null) return null;
            string f = S(estado["fecha"]), z = S(estado["zona"]);
            if (DateTimeOffset.TryParseExact(f + " " + (z.Length == 5 ? z.Substring(0, 3) + ":" + z.Substring(3) : "+00:00"), "yyyy-MM-dd HH:mm:ss zzz",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset d)) return d;
            return null;
        }
        private static JsonObject V(string nivel, string titulo, string texto) { return new JsonObject { ["nivel"] = nivel, ["titulo"] = titulo, ["texto"] = texto }; }
        internal static string Hace(TimeSpan t)
        {
            if (t.TotalMinutes < 1) return "hace un momento";
            if (t.TotalMinutes < 60) return "hace " + (int)t.TotalMinutes + " min";
            if (t.TotalHours < 48) return "hace " + (int)t.TotalHours + " h " + t.Minutes + " min";
            return "hace " + (int)t.TotalDays + " dias";
        }

        // "clave=valor" por linea (lo que sube el buzon del vigilante de Soloist y de la rocola)
        private static System.Collections.Generic.Dictionary<string, string> Kv(string t)
        {
            var d = new System.Collections.Generic.Dictionary<string, string>();
            foreach (string l in (t ?? "").Split('\n')) { int i = l.IndexOf('='); if (i > 0) d[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim(); }
            return d;
        }
        // Los dias de vida de Soloist que el vigilante (rocola-soloist, UMBRAL) toma por «caduca pronto»: con menos de 21 baja el nuevo
        internal const int UmbralSoloist = 21;
        // (2-12-2026, revision R4-13) lo de Spotify que le interesa al dueno desde casa: Soloist caduca, sin llave, sin programa, sin cuenta
        private static void Spotify(JsonNode e, JsonArray l)
        {
            JsonNode sp = e["spotify"];
            if (sp == null) return;
            string modo = S(sp["modo"]).Trim();
            if (modo.StartsWith("0")) return;   // modo apagado a proposito: nada que avisar (de fabrica va encendido: «1 (de fabrica)»)
            var vg = Kv(S(sp["vigilante"])); var ro = Kv(S(sp["rocola"]));
            string fase = vg.TryGetValue("fase", out string f0) ? f0 : "";
            // los dias de vida: null si el vigilante no los sabe (todavia no arranco el programa, o no lo dice)
            int? dias = vg.TryGetValue("dias", out string d0) && int.TryParse(d0, out int dn) ? dn : (int?)null;
            if (S(sp["llave"]) != "si") { l.Add((JsonNode)V("mal", "Spotify", "Sin llave de Soloist: Spotify no suena (rocola_spotify.txt en una memoria USB, o «spotify llave» en la consola).")); return; }
            if (fase == "muerto") { l.Add((JsonNode)V("mal", "Spotify", "El vigilante de Soloist ya no corre (murio): Spotify no suena hasta que se reinicie el programa de la rocola.")); return; }
            if (fase == "sin_programa") { l.Add((JsonNode)V("mal", "Spotify", "Sin programa de Soloist: no se pudo bajar de Spotify (internet, o el servidor). " + vg.GetValueOrDefault("error", ""))); return; }
            if (fase == "caducado" || dias < 0) { l.Add((JsonNode)V("mal", "Spotify", "Soloist CADUCADO: Spotify no suena hasta bajar uno nuevo (la rocola lo reintenta sola; hace falta internet).")); return; }
            if (fase == "sin_llave") { l.Add((JsonNode)V("mal", "Spotify", "Sin llave de Soloist (el vigilante la espera).")); return; }
            if (dias != null && dias < UmbralSoloist)
                l.Add((JsonNode)V(dias < 7 ? "mal" : "aviso", "Spotify", "Soloist caduca en " + dias + " dias" + (vg.GetValueOrDefault("caduca", "").Length > 0 ? " (" + vg.GetValueOrDefault("caduca", "") + ")" : "") + ": la rocola baja uno nuevo sola" + (vg.GetValueOrDefault("pendiente", "") == "1" ? " (ya bajado: se cambia cuando no suene nada de Spotify)." : "; si no lo logra, mira el buzon.")));
            else if (fase == "corriendo") l.Add((JsonNode)V("ok", "Spotify", "Soloist en marcha" + (dias != null ? " (le quedan " + dias + " dias)." : ".")));
            if (fase == "corriendo" && ro.TryGetValue("sesion", out string ses) && (ses == "0" || ses == "no"))
                l.Add((JsonNode)V("aviso", "Spotify", "Soloist no tiene cuenta (sin emparejar): hace falta elegir la bocina de la rocola una vez desde la app de Spotify, o «spotify emparejar» en la consola."));
            string err = vg.GetValueOrDefault("error", "");
            if (err.Length > 0 && fase != "corriendo" && fase != "sin_programa") l.Add((JsonNode)V("aviso", "Spotify", "Ultimo problema del vigilante de Soloist: " + err));
        }

        // (2-12-2026, paquete V) lo que la rocola dice de si misma: el arranque seguro y la falta de musica (los deja el lanzador en /run), y la biblioteca vacia
        private static void Rocola(JsonNode e, JsonArray l)
        {
            JsonNode ro = e["rocola"];
            if (ro == null) return;
            string seguro = S(ro["modo_seguro"]).Trim(), sinMusica = S(ro["sin_musica"]).Trim();
            if (seguro.Length > 0) l.Add((JsonNode)V("mal", "Arranque seguro", "La rocola se cayo varias veces seguidas y se abrio sin lo propio de Rocola OS (cielo, Spotify, buscador nuevo). Revisa rocola_error.txt y rocola.txt. " + seguro));
            if (sinMusica.Length > 0) l.Add((JsonNode)V("mal", "Musica", "La rocola no encontro ninguna carpeta de musica. " + sinMusica));
            if (S(ro["corriendo"]) != "si") return;
            var vivo = Kv(S(ro["vivo"]));
            // con la biblioteca ya armada (no mientras escanea) y ninguna cancion: abierta y muda
            if (vivo.TryGetValue("biblioteca", out string b) && b == "listo" && vivo.TryGetValue("canciones", out string c) && I(c) == 0 && sinMusica.Length == 0)
                l.Add((JsonNode)V("mal", "Musica", "La rocola esta abierta y no tiene ninguna cancion (¿falta el disco de la musica?)."));
        }

        internal static JsonArray Veredictos(JsonObject r)
        {
            JsonArray l = new JsonArray();
            JsonNode e = r["estado"];
            // EN LINEA: escribe al menos una vez por hora
            if (r["buzon_ok"]?.GetValue<bool>() != true) l.Add((JsonNode)V("mal", "Buzon", "No se puede leer el buzon: " + S(r["buzon_error"]) + ". Revisa Ajustes."));
            DateTimeOffset? visto = Visto(e);
            if (visto == null) l.Add((JsonNode)V("aviso", "Conexion", "La rocola aun no ha escrito en el buzon (le falta el sistema con el buzon o su llave rocola_buzon.txt)."));
            else
            {
                TimeSpan t = DateTimeOffset.Now - visto.Value;
                if (t.TotalMinutes <= 70) l.Add((JsonNode)V("ok", "Conexion", "En linea: escribio " + Hace(t) + "."));
                else l.Add((JsonNode)V("mal", "Conexion", "Sin noticias desde " + Hace(t) + ": apagada, sin internet o el buzon se detuvo. Prueba «Despertar»."));
            }
            JsonNode ver = r["versiones"];
            int ultP = I(S(ver?["programa"]?["n"])), ultS = I(S(ver?["sistema"]?["n"]));
            if (e != null)
            {
                int p = I(S(e["versiones"]?["programa"])), s = I(S(e["versiones"]?["sistema"]));
                // (2-12-2026, G3-02) el canal del programa esta apagado desde el 14-11-2026: rocola-xp llega con el sistema; ya no se compara con «programa-N»
                if (p >= 0) l.Add((JsonNode)V("ok", "Programa", "Version " + p + " (llega junto con el sistema)."));
                if (ultS >= 0 && s >= 0)
                {
                    string prueba = S(e["versiones"]?["sistema_en_prueba"]), pend = S(e["versiones"]?["reinicio_pendiente"]), malas = S(e["versiones"]?["sistema_malas"]);
                    if ((" " + malas.Replace('\n', ' ') + " ").Contains(" " + ultS + " ") || (" " + malas.Replace('\n', ' ') + " ").Contains(" sistema-" + ultS + " "))
                        l.Add((JsonNode)V("mal", "Sistema", "El sistema " + ultS + " no arranco bien y la rocola volvio al " + s + ": no se vuelve a bajar solo. Revisa los registros (sistema.txt) o espera uno nuevo."));
                    else if (s >= ultS) l.Add((JsonNode)V("ok", "Sistema", "Al dia: sistema " + s + (prueba == "si" ? " (en prueba: se confirma a los 3 min)" : "") + "."));
                    else if (pend.Contains("sistema")) l.Add((JsonNode)V("aviso", "Sistema", "El sistema " + ultS + " ya esta bajado: se pone cuando la rocola se reinicie (tiene el " + s + ")."));
                    else l.Add((JsonNode)V("aviso", "Sistema", "Tiene el sistema " + s + "; el ultimo es el " + ultS + ". Se baja en su revision (cada hora) o con «Buscar actualizacion»."));
                }
                string act = S(e["actualizacion"]?["estado"]);
                if (act.Length > 0) l.Add((JsonNode)V(act.Contains("no ") || act.Contains("falta") || act.Contains("sin internet") ? "aviso" : "ok", "Actualizacion", act));
                // (2-12-2026, G3-02) el disco de la musica marcado «sin revisar» (un apagon lo dejo asi: no se instala nada nuevo hasta revisarlo con Windows XP)
                if (S(e["equipo"]?["disco_rocola"]).Contains("SIN REVISAR"))
                    l.Add((JsonNode)V("mal", "Disco", "El disco de la musica quedo SIN REVISAR por un apagon: prende en Windows XP y deja que lo revise (no toques botones). Mientras, no se instalan versiones nuevas."));
                // (2-12-2026, G3-02) los datos de la rocola (la imagen de 512 MB) casi llenos
                int libresMb = I(S(e["equipo"]?["datos_libres_mb"]));
                if (libresMb >= 0 && libresMb < 64) l.Add((JsonNode)V("mal", "Datos", "Los datos de la rocola casi no tienen espacio (" + libresMb + " MB libres): se pueden perder ajustes y bitacoras. Mira Archivos -> Papelera."));
                if (S(e["rocola"]?["corriendo"]) != "si") l.Add((JsonNode)V("mal", "Rocola", "El programa de la rocola no esta corriendo (¿se esta reiniciando o se cae al arrancar?). Mira Registros -> rocola.txt."));
                // (2-12-2026, G3-02) los de las ultimas 24 horas, no el archivo entero (que nunca baja de cero)
                int nerr = I(S(e["errores"]?["ultimas_24h"]));
                if (nerr > 0) l.Add((JsonNode)V("aviso", "Errores", nerr + " errores en las ultimas 24 horas (rocola_error.txt). Mira la pestaña Errores."));
                Rocola(e, l);
                int temp = I(S(e["equipo"]?["temperatura_c"]));
                if (temp >= 75) l.Add((JsonNode)V("mal", "Equipo", "Temperatura alta: " + temp + " °C."));
                Spotify(e, l);
            }
            // las compilaciones en curso o fallidas
            if (r["compilaciones"] is JsonArray comp)
                foreach (string nombre in new[] { "Programa", "Sistema" })
                    foreach (JsonNode c in comp)
                    {
                        if (!S(c["nombre"]).StartsWith(nombre)) continue;
                        string est = S(c["estado"]), res = S(c["resultado"]);
                        if (est != "completed") l.Add((JsonNode)V("aviso", "Compilacion", S(c["nombre"]) + " #" + S(c["numero"]) + ": en curso."));
                        else if (res != "success") l.Add((JsonNode)V("mal", "Compilacion", S(c["nombre"]) + " #" + S(c["numero"]) + ": termino mal (" + res + ")."));
                        break;   // solo la ultima de cada una
                    }
            return l;
        }

        internal static string Texto(JsonObject r)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("ROCOLA EN CASA ").Append(Program.Version).Append('\n');
            if (r["veredictos"] is JsonArray v)
                foreach (JsonNode x in v)
                {
                    string n = S(x["nivel"]);
                    sb.Append(n == "ok" ? "  [ok]    " : n == "mal" ? "  [MAL]   " : "  [ojo]   ").Append(S(x["titulo"])).Append(": ").Append(S(x["texto"])).Append('\n');
                }
            JsonNode e = r["estado"];
            if (e != null)
            {
                sb.Append("\nLo que pasa ahora:\n").Append(Sangra(S(e["rocola"]?["vivo"])));
                sb.Append("\nEquipo: carga ").Append(S(e["equipo"]?["carga"])).Append(", ").Append(S(e["equipo"]?["temperatura_c"])).Append(" °C, memoria ").Append(S(e["equipo"]?["memoria"]))
                  .Append(", datos ").Append(S(e["equipo"]?["disco_datos"])).Append(", disco ").Append(S(e["equipo"]?["disco_rocola"])).Append('\n');
                sb.Append("Red: ").Append(S(e["red"]?["ip"])).Append("  MAC ").Append(S(e["red"]?["mac"])).Append("  Wake-on: ").Append(S(e["red"]?["wake_on_lan"])).Append('\n');
                string err = S(e["errores"]?["ultimos"]);
                if (err.Length > 0) { sb.Append("\nUltimos errores:\n"); string[] ls = err.Split('\n'); for (int i = Math.Max(0, ls.Length - 12); i < ls.Length; i++) sb.Append("  ").Append(ls[i]).Append('\n'); }
            }
            return sb.ToString();
        }
        private static string Sangra(string s) { StringBuilder b = new StringBuilder(); foreach (string l in (s ?? "").Split('\n')) if (l.Length > 0) b.Append("  ").Append(l).Append('\n'); return b.ToString(); }
    }
}
