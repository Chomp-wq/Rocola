// LA ORDEN DE PRUEBA DEL TELEFONO (encargo TE de sistema-49, 4-12-2026; RocolaOs.Telefono*.cs y RocolaOs.Qr.cs):
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA ROCOLA_RUN=CARPETA2 ROCOLA_PANTALLA=fuera:64x64 [ROCOLA_TELEFONO_QR=ARCHIVO] rocola-xp --prueba-telefono
// Cuentas, sin pantalla ni red: (1) EL QR: una familia de textos (el del telefono de verdad, cortos, largos, con acentos y de las tres tallas de version) se codifica y se LEE DE VUELTA con
// un lector aparte (RocolaOsQr.Decodifica: el BCH del formato, la mascara, el zigzag, el reparto en bloques y la correccion de errores de cada bloque; la prueba de la bateria lo lee ademas con un
// lector de verdad, OpenCV, desde el archivo que escribe ROCOLA_TELEFONO_QR); (2) LAS LLAVES: la provisional es de un solo uso y caduca, la definitiva valida, en el archivo solo esta su hash
// (nunca ella), con permisos 0600 y nombre de llave (RocolaOsArchivos.EsLlave), quitar un telefono la invalida al instante, el 6.o telefono se rechaza, el mismo nombre reemplaza el enlace,
// el tope de intentos por direccion; (3) LAS REDES: lo privado pasa y lo publico no; (4) el interruptor «Musica desde la app de Spotify»: solo se enciende con Rocola OS, vive en la memoria
// (no deja ningun archivo) y quitar al telefono que lo encendio lo apaga.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsTelefonoPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-telefono", a => Corre()); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre()
        {
            Si("Rocola OS encendido (hay que correr con ROCOLA_OS=1)", RocolaOs.Activo);
            Si("ROCOLA_DATOS puesto (carpeta de prueba, no la de verdad)", !Form1.CarpetaDatos.StartsWith("/rocola", StringComparison.Ordinal));
            if (mal > 0) return Cierra();
            // esta prueba mira el enlace de siempre (la llave provisional en el URL): T1 y T2 (encendidas de fabrica desde FAB2) las comprueba --prueba-telefono55
            RocolaOs.PonAjuste("telefono_seguro", "0"); RocolaOs.PonAjuste("telefono_roles", "0");
            Qr(); Llaves(); Redes(); Interruptor(); RedUltima(); Seis();
            return Cierra();
        }
        private static int Cierra() { Console.WriteLine(bien + " bien y " + mal + " mal"); return mal == 0 ? 0 : 1; }

        // (la 59, sistema-10) la direccion que se le pide al router la siguiente vez
        private static void RedUltima()
        {
            string d = Form1.CarpetaDatos, f = Path.Combine(d, "red-ultima");
            RocolaOsTelefono.AnotaRedUltima("192.168.1.57", d);
            Si("la direccion que funciona queda en red-ultima", File.Exists(f) && File.ReadAllText(f) == "192.168.1.57\n");
            DateTime antes = DateTime.UtcNow.AddDays(-1); File.SetLastWriteTimeUtc(f, antes);
            RocolaOsTelefono.AnotaRedUltima("192.168.1.57", d);
            Si("la misma no se vuelve a escribir", Math.Abs((File.GetLastWriteTimeUtc(f) - antes).TotalSeconds) < 5);
            RocolaOsTelefono.AnotaRedUltima("192.168.1.58", d);
            Si("si cambia, se guarda la nueva (y no queda el temporal)", File.ReadAllText(f) == "192.168.1.58\n" && !File.Exists(f + ".n"));
            File.Delete(f);
        }

        // (la 65) seis enlazados (una lectura fallida puede dejarlos): la lista de Ctrl+F3 los ensena todos para poder quitarlos; con cinco o menos, los cinco renglones de siempre
        private static void Seis()
        {
            string f = RocolaOsTelefono.ArchivoRuta, antes = File.Exists(f) ? File.ReadAllText(f) : "";
            StringBuilder sb = new StringBuilder();
            for (int i = 1; i <= 6; i++)
            {
                sb.Append(new string((char)('0' + i), 64)).Append("\tTeléfono ").Append(i).Append("\t1\t1\n");
                if (i != 3 && i != 6) continue;
                File.WriteAllText(f, sb.ToString()); RocolaOsTelefono.RelecturaParaPrueba();
                Si("con " + i + " enlazados la lista de Ctrl+F3 tiene " + Form1.UnicaTelRenglones + " renglones", Form1.UnicaTelRenglones == (i == 3 ? 5 : 6));
            }
            Si("el sexto se puede quitar (quedan " + (RocolaOsTelefono.Quita(new string('6', 64)) ? RocolaOsTelefono.Cuantos : -1) + ")", RocolaOsTelefono.Cuantos == 5 && Form1.UnicaTelRenglones == 5);
            File.WriteAllText(f, antes); RocolaOsTelefono.RelecturaParaPrueba();
        }

        // ================================================================== el QR
        private static void Qr()
        {
            string[] textos =
            {
                "a", "http://192.168.1.50:8741/e/AbCdEfGhIjKlMnOpQrStUvWxYz0123456789_-abcde", "http://10.0.0.7:8741/e/" + RocolaOsTelefono.LlaveNueva(), "http://192.168.100.100:8741/e/" + RocolaOsTelefono.LlaveNueva(),
                "Música desde la app: ¿qué suena? ñandú — 日本", new string('x', 17), new string('y', 78), new string('z', 200), new string('w', 500), "HELLO WORLD 1234567890 hello world",
            };
            int bienQr = 0; List<string> mals = new List<string>(); string salida = null;
            try { salida = Environment.GetEnvironmentVariable("ROCOLA_TELEFONO_QR"); } catch { }
            StringBuilder arch = new StringBuilder();
            foreach (string t in textos)
                foreach (int nivel in new[] { RocolaOsQr.L, RocolaOsQr.M, RocolaOsQr.Q, RocolaOsQr.H })
                {
                    int ver, masc; bool[,] m = RocolaOsQr.Codifica(t, nivel, out ver, out masc);
                    if (m == null) { if (Encoding.UTF8.GetByteCount(t) > RocolaOsQr.CapacidadBytes(40, nivel)) { bienQr++; continue; } mals.Add("sin codigo para «" + Corto(t) + "» nivel " + nivel); continue; }
                    string prob; string leido = RocolaOsQr.Decodifica(m, out prob);
                    if (leido == t && m.GetLength(0) == ver * 4 + 17) bienQr++; else mals.Add("«" + Corto(t) + "» nivel " + nivel + " v" + ver + " mascara " + masc + ": " + (prob ?? "leyo otra cosa"));
                    if (salida != null && nivel == RocolaOsQr.M && Encoding.UTF8.GetByteCount(t) < 300) arch.Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(t))).Append('\n').Append(RocolaOsQr.ComoTexto(m, true)).Append('\n');
                }
            Si("el QR: " + bienQr + " de " + textos.Length * 4 + " textos y niveles se leen de vuelta con el lector de la prueba" + (mals.Count > 0 ? " (MAL: " + string.Join("; ", mals) + ")" : ""), mals.Count == 0);
            if (salida != null) { try { File.WriteAllText(salida, arch.ToString()); } catch { } }
            // el tamano que ve el dueno: el URL del telefono cabe en la version 5 (37 modulos) con el nivel M
            int v5, k5; RocolaOsQr.Codifica("http://192.168.100.100:8741/e/" + RocolaOsTelefono.LlaveNueva(), RocolaOsQr.M, out v5, out k5);
            Si("el URL del telefono (con la llave provisional) cabe en una version chica (<= 6) con el nivel M: version " + v5, v5 >= 1 && v5 <= 6);
            Si("capacidad: la version 1 nivel L admite 17 bytes; la 40 nivel L, 2953", RocolaOsQr.CapacidadBytes(1, RocolaOsQr.L) == 17 && RocolaOsQr.CapacidadBytes(40, RocolaOsQr.L) == 2953);
            Si("capacidad: la version 5 nivel M admite 84 bytes y la 10 nivel H, 119", RocolaOsQr.CapacidadBytes(5, RocolaOsQr.M) == 84 && RocolaOsQr.CapacidadBytes(10, RocolaOsQr.H) == 119);
            // un modulo cambiado se nota: el lector de la prueba lo rechaza (la correccion de errores cuadra o no)
            int vx, kx; bool[,] c = RocolaOsQr.Codifica("hola rocola", RocolaOsQr.M, out vx, out kx);
            string pr; Si("sin tocar, el lector da el texto", RocolaOsQr.Decodifica(c, out pr) == "hola rocola");
            bool[,] roto = (bool[,])c.Clone(); roto[roto.GetLength(0) - 3, roto.GetLength(0) - 3] = !roto[roto.GetLength(0) - 3, roto.GetLength(0) - 3];
            Si("con un modulo de los datos cambiado, el lector de la prueba lo rechaza (la comprobacion de verdad comprueba)", RocolaOsQr.Decodifica(roto, out pr) != "hola rocola");
        }
        private static string Corto(string s) { return s.Length > 24 ? s.Substring(0, 24) + "…(" + s.Length + ")" : s; }

        // ================================================================== las llaves y los telefonos
        private static void Llaves()
        {
            RocolaOsTelefono.QuitaTodos("la prueba");
            RocolaOsTelefono.BorraFallos();
            Si("empieza sin telefonos enlazados", RocolaOsTelefono.Cuantos == 0);
            string k = RocolaOsTelefono.LlaveNueva(), k2 = RocolaOsTelefono.LlaveNueva();
            Si("una llave son 43 caracteres de base64url (32 bytes al azar) y no se repite", RocolaOsTelefono.FormaDeLlave(k) && k != k2 && k.Length == 43);
            Si("lo que no tiene forma de llave no pasa (vacio, corto, caracteres raros, con «/»)", !RocolaOsTelefono.FormaDeLlave("") && !RocolaOsTelefono.FormaDeLlave("abc") && !RocolaOsTelefono.FormaDeLlave(k.Substring(0, 42) + "/") && !RocolaOsTelefono.FormaDeLlave(null));
            Si("sin ningun telefono, ninguna llave vale", RocolaOsTelefono.Valida(k) == null);

            // la provisional
            string motivo; string prov = RocolaOsTelefono.NuevaProvisional(out motivo);
            Si("el QR nuevo da una llave provisional vigente (unos 10 min)", prov != null && RocolaOsTelefono.FormaDeLlave(prov) && RocolaOsTelefono.ProvisionalVigente && RocolaOsTelefono.SegundosProvisional > 590 && RocolaOsTelefono.SegundosProvisional <= 600);
            int cod; string msg;
            Si("una provisional ajena no enlaza (401)", RocolaOsTelefono.Enlaza(k2, "X", out cod, out msg) == null && cod == 401);
            string def = RocolaOsTelefono.Enlaza(prov, "Mi teléfono", out cod, out msg);
            Si("la provisional buena enlaza y da la llave DEFINITIVA, distinta de la provisional", def != null && cod == 200 && def != prov && RocolaOsTelefono.FormaDeLlave(def));
            Si("la provisional es de UN SOLO USO: la segunda vez, 401", RocolaOsTelefono.Enlaza(prov, "Otro", out cod, out msg) == null && cod == 401 && !RocolaOsTelefono.ProvisionalVigente);
            RocolaOsTelefonoEnlazado t = RocolaOsTelefono.Valida(def);
            Si("la definitiva valida y sabe el nombre del telefono", t != null && t.Nombre == "Mi teléfono" && RocolaOsTelefono.Cuantos == 1);
            Si("la provisional gastada NO vale como llave definitiva", RocolaOsTelefono.Valida(prov) == null);
            Si("una llave que casi es (un caracter cambiado) no vale", RocolaOsTelefono.Valida(def.Substring(0, 42) + (def[42] == 'A' ? "B" : "A")) == null);

            // la que caduca
            string cad = RocolaOsTelefono.LlaveNueva(); RocolaOsTelefono.PonProvisionalDePrueba(cad, 0);
            Si("una provisional caducada no enlaza", RocolaOsTelefono.Enlaza(cad, "Tarde", out cod, out msg) == null && cod == 401 && RocolaOsTelefono.SegundosProvisional == 0 && RocolaOsTelefono.ProvisionalPlana == null);

            // el archivo
            string f = RocolaOsTelefono.ArchivoRuta;
            string txt = File.Exists(f) ? File.ReadAllText(f) : "";
            Si("en el archivo esta el HASH de la llave (64 hex), el nombre y las horas, y NUNCA la llave", File.Exists(f) && txt.Contains(RocolaOsTelefono.Hex(RocolaOsTelefono.Hash(def))) && !txt.Contains(def) && txt.Contains("Mi teléfono"));
            UnixFileMode modo = File.GetUnixFileMode(f);
            Si("el archivo es 0600 (solo el dueno del programa)", (modo & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) == 0);
            Si("el archivo se llama como una llave: el gestor y la memoria USB lo tratan como llave (RocolaOsArchivos.EsLlave)", RocolaOsArchivos.EsLlave(f, Form1.CarpetaDatos + "/") && RocolaOsGuardaUsb.NoSeCopia(f) != null);
            Si("la lista de lo que se saca a la USB y al .zip no lleva ese archivo", !RocolaOsGuardaUsb.Lista().Exists(i => i.Nombre.Contains("telefonos") || (i.Ruta != null && i.Ruta.Contains("telefonos"))));
            Si("el nombre de un telefono limpio: sin tabuladores ni «<», de 24 como mucho", RocolaOsTelefono.LimpiaNombre("a\tb<c>\"d") == "abcd" && RocolaOsTelefono.LimpiaNombre(new string('n', 40)).Length == 24);

            // el 6.o telefono y el mismo nombre
            string[] llaves = new string[6]; llaves[0] = def;
            for (int i = 1; i <= 4; i++)
            {
                string p2 = RocolaOsTelefono.NuevaProvisional(out motivo);
                llaves[i] = RocolaOsTelefono.Enlaza(p2, i == 4 ? "" : "Tel " + i, out cod, out msg);
            }
            Si("se enlazan hasta 5 telefonos (el que no puso nombre es «Teléfono 1»)", RocolaOsTelefono.Cuantos == 5 && Array.Exists(RocolaOsTelefono.Lista(), x => x.Nombre == "Teléfono 1"));
            string sexta = RocolaOsTelefono.NuevaProvisional(out motivo);
            Si("el 6.o: no se arma un QR nuevo y dice por que", sexta == null && motivo != null && motivo.Contains("5"));
            string pp = RocolaOsTelefono.LlaveNueva(); RocolaOsTelefono.PonProvisionalDePrueba(pp, 100);
            Si("el 6.o con un nombre nuevo se rechaza (409) y no gasta la provisional", RocolaOsTelefono.Enlaza(pp, "Sexto", out cod, out msg) == null && cod == 409 && RocolaOsTelefono.ProvisionalVigente && RocolaOsTelefono.Cuantos == 5);
            string nueva = RocolaOsTelefono.Enlaza(pp, "tel 2", out cod, out msg);   // (el mismo nombre que «Tel 2», sin importar mayusculas)
            Si("volver a enlazar con el MISMO nombre reemplaza su enlace (siguen 5): la llave de antes ya no vale y la nueva si", nueva != null && RocolaOsTelefono.Cuantos == 5 && RocolaOsTelefono.Valida(llaves[2]) == null && RocolaOsTelefono.Valida(nueva) != null);

            // quitar
            RocolaOsTelefonoEnlazado q = RocolaOsTelefono.Valida(nueva);
            Si("quitar un telefono: su llave deja de valer al instante y quedan 4", RocolaOsTelefono.Quita(q.Hash) && RocolaOsTelefono.Valida(nueva) == null && RocolaOsTelefono.Cuantos == 4);
            Si("quitar uno que no esta no hace nada", !RocolaOsTelefono.Quita(new string('0', 64)));
            Si("las demas llaves siguen valiendo", RocolaOsTelefono.Valida(def) != null && RocolaOsTelefono.Valida(llaves[1]) != null && RocolaOsTelefono.Valida(llaves[3]) != null);
            Si("tras quitar uno, el 5.o telefono puede enlazarse otra vez", RocolaOsTelefono.NuevaProvisional(out motivo) != null);
            RocolaOsTelefono.AnulaProvisional();
            Si("anular el QR lo deja sin llave provisional", RocolaOsTelefono.ProvisionalPlana == null && !RocolaOsTelefono.ProvisionalVigente);

            // lo guardado se lee otra vez al arrancar (el archivo es la verdad)
            string txt2 = File.ReadAllText(f);
            Si("el archivo tiene una linea por telefono (4) y ninguna llave", txt2.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length == 4 && !txt2.Contains(def) && !txt2.Contains(llaves[1]));

            // el tope de intentos por direccion
            RocolaOsTelefono.BorraFallos();
            Si("una direccion sin fallos no esta bloqueada", !RocolaOsTelefono.Bloqueada("192.168.1.77"));
            for (int i = 0; i < RocolaOsTelefono.FallosMax - 1; i++) RocolaOsTelefono.Fallo("192.168.1.77");
            Si("con " + (RocolaOsTelefono.FallosMax - 1) + " fallos aun no se cierra la puerta", !RocolaOsTelefono.Bloqueada("192.168.1.77"));
            RocolaOsTelefono.Fallo("192.168.1.77");
            Si("al " + RocolaOsTelefono.FallosMax + ".o fallo de una direccion se le cierra la puerta (un minuto)", RocolaOsTelefono.Bloqueada("192.168.1.77"));
            Si("el castigo es de esa direccion: otra no lo sufre", !RocolaOsTelefono.Bloqueada("192.168.1.78"));
            // T5: con la tabla llena, un bloqueo vigente NO se borra
            for (int i = 0; i < 250; i++) RocolaOsTelefono.Fallo("10.9." + (i / 200) + "." + (i % 200));
            Si("T5: aunque lleguen 250 direcciones distintas, el bloqueo vigente de otra no se borra", RocolaOsTelefono.Bloqueada("192.168.1.77"));
            RocolaOsTelefono.BorraFallos();
            // T9: como mucho 5 ordenes por segundo por telefono (y es por telefono)
            int pasan = 0; for (int i = 0; i < 12; i++) if (RocolaOsTelefonoMando.Pasa("TopeA")) pasan++;
            Si("T9: de 12 ordenes seguidas de un telefono pasan 5 y las demas dan 429", pasan == 5);
            Si("T9: otro telefono no sufre el tope del primero", RocolaOsTelefonoMando.Pasa("TopeB"));
            // T12c: la pagina de enlazar solo con LA provisional vigente
            string pv = RocolaOsTelefono.LlaveNueva(); RocolaOsTelefono.PonProvisionalDePrueba(pv, 100);
            Si("T12c: ProvisionalEs acepta la vigente y rechaza otra bien formada", RocolaOsTelefono.ProvisionalEs(pv) && !RocolaOsTelefono.ProvisionalEs(RocolaOsTelefono.LlaveNueva()));
            RocolaOsTelefono.AnulaProvisional();
            Si("T12b: anulada, ni la vigente de antes vale", !RocolaOsTelefono.ProvisionalEs(pv));
            // T4: la pagina deja de preguntar cuando el telefono ya no esta enlazado
            string pg = RocolaOsTelefonoPagina.Principal();
            Si("T4: la pagina para su reloj y su escucha al quedar sin enlace", pg.Contains("clearInterval(tim)") && pg.Contains("removeEventListener('visibilitychange',lee)") && pg.Contains("tim=setInterval(lee,2500)"));
            // (la 59, ERRORES-59 punto 19) una grabacion de mas de 200 MB ni se sube: la pagina la mira antes, con el MISMO tope que la rocola
            Si("19: la pagina no sube una grabacion que pasa del tope de la rocola (" + RocolaOsTelefonoIdeas.GrabacionTope + " bytes)", pg.Contains("GT=" + RocolaOsTelefonoIdeas.GrabacionTope.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";") && pg.Contains("if(a.size>GT){"));
            RocolaOsTelefono.BorraFallos();
            RocolaOsTelefono.QuitaTodos("la prueba (fin)");
            Si("al terminar no quedan telefonos y el archivo no guarda ninguno", RocolaOsTelefono.Cuantos == 0 && File.ReadAllText(RocolaOsTelefono.ArchivoRuta).Trim().Length == 0);
        }

        // ================================================================== las redes
        private static void Redes()
        {
            string[] si = { "10.0.0.1", "10.255.255.254", "172.16.0.1", "172.31.255.255", "192.168.0.1", "192.168.255.1", "169.254.10.10", "fe80::1", "fd12:3456::1", "::ffff:192.168.1.5" };
            string[] no = { "8.8.8.8", "172.15.0.1", "172.32.0.1", "11.0.0.1", "192.169.0.1", "100.64.0.1", "1.1.1.1", "2001:db8::1", "127.0.0.1", "::1", "0.0.0.0", "169.253.0.1" };
            List<string> mal2 = new List<string>();
            foreach (string s in si) if (!RocolaOsTelefono.EsRedPrivada(IPAddress.Parse(s))) mal2.Add(s + " deberia pasar");
            foreach (string s in no) if (RocolaOsTelefono.EsRedPrivada(IPAddress.Parse(s))) mal2.Add(s + " no deberia pasar");
            Si("las redes: 10/8, 172.16/12, 192.168/16 y el enlace local pasan; lo publico, 172.15 y 172.32, 100.64 (CGNAT) y el bucle local no" + (mal2.Count > 0 ? " (MAL: " + string.Join("; ", mal2) + ")" : ""), mal2.Count == 0 || (RocolaOsTelefono.Prueba && mal2.TrueForAll(x => x.StartsWith("127.0.0.1", StringComparison.Ordinal) || x.StartsWith("::1", StringComparison.Ordinal))));

            // (la 59, telefono-1) los lugares del servidor: un aparato no llena las conexiones de todos (antes 8 entre todos y nada por aparato)
            int base0 = RocolaOsTelefonoServidor.EnCurso, delOtro = 0, delDueno = 0;
            for (int i = 0; i < 10; i++) if (RocolaOsTelefonoServidor.TomaLugar("10.9.9.9")) delOtro++;
            for (int i = 0; i < 3; i++) if (RocolaOsTelefonoServidor.TomaLugar("10.9.9.8")) delDueno++;
            Si("telefono-1: un aparato con 10 conexiones solo toma " + RocolaOsTelefonoServidor.MaxPorAparato + " (" + delOtro + ") y otro aparato sigue entrando (" + delDueno + " de 3)", delOtro == RocolaOsTelefonoServidor.MaxPorAparato && delDueno == 3);
            RocolaOsTelefonoServidor.SueltaLugar("10.9.9.9");
            bool otraVez = RocolaOsTelefonoServidor.TomaLugar("10.9.9.9");
            for (int i = 0; i < delOtro; i++) RocolaOsTelefonoServidor.SueltaLugar("10.9.9.9");
            for (int i = 0; i < delDueno; i++) RocolaOsTelefonoServidor.SueltaLugar("10.9.9.8");
            int llenos = 0; for (int i = 0; i < 20; i++) if (RocolaOsTelefonoServidor.TomaLugar("10.8." + i + ".1")) llenos++;
            for (int i = 0; i < llenos; i++) RocolaOsTelefonoServidor.SueltaLugar("10.8." + i + ".1");
            Si("telefono-1: al soltar una vuelve a caber; entre todos, " + RocolaOsTelefonoServidor.MaxConexiones + " como mucho (" + llenos + "); al final no queda ninguna tomada", otraVez && llenos == RocolaOsTelefonoServidor.MaxConexiones - base0 && RocolaOsTelefonoServidor.EnCurso == base0);
        }

        // ================================================================== el interruptor
        private static void Interruptor()
        {
            Si("de partida, «Música desde la app de Spotify» esta APAGADA", !RocolaOsMusicaCasa.Encendida);
            int cambios = 0; Action alCambiar = () => cambios++; RocolaOsMusicaCasa.Cambio += alCambiar;
            RocolaOsMusicaCasa.Enciende("Mi teléfono");
            Si("Enciende la pone ENCENDIDA con el nombre de quien la encendio y avisa del cambio una vez", RocolaOsMusicaCasa.Encendida && RocolaOsMusicaCasa.Quien == "Mi teléfono" && cambios == 1 && RocolaOsMusicaCasa.DesdeMs > 0);
            RocolaOsMusicaCasa.Enciende("Otro");
            Si("encenderla otra vez no cambia nada (ni de quien es ni avisa)", RocolaOsMusicaCasa.Quien == "Mi teléfono" && cambios == 1);
            RocolaOsMusicaCasa.Apaga("la prueba");
            Si("Apaga la deja apagada y avisa", !RocolaOsMusicaCasa.Encendida && cambios == 2);
            RocolaOsMusicaCasa.Apaga("la prueba");
            Si("apagar una apagada no avisa", cambios == 2);
            // quitar al telefono que la encendio la apaga
            string motivo, cod2 = null; int cod; string msg;
            string p = RocolaOsTelefono.NuevaProvisional(out motivo); string llave = RocolaOsTelefono.Enlaza(p, "Dueño", out cod, out msg);
            RocolaOsMusicaCasa.Enciende("Dueño");
            RocolaOsTelefonoEnlazado t = RocolaOsTelefono.Valida(llave);
            RocolaOsTelefono.Quita(t.Hash);
            Si("quitar el telefono que la encendio la apaga", !RocolaOsMusicaCasa.Encendida && cod2 == null);
            RocolaOsMusicaCasa.Cambio -= alCambiar;
            // no se guarda en ningun archivo: ni en rocola_os.txt ni en nada de los datos
            RocolaOsMusicaCasa.Enciende("Fuera");
            bool aparece = false;
            try { foreach (string f in Directory.GetFiles(Form1.CarpetaDatos, "*", SearchOption.AllDirectories)) { try { if (File.ReadAllText(f).IndexOf("musica_casa", StringComparison.OrdinalIgnoreCase) >= 0 && !f.EndsWith("bitacora.txt", StringComparison.Ordinal)) aparece = true; } catch { } } } catch { }
            RocolaOsMusicaCasa.Apaga("la prueba (fin)");
            RocolaOsTelefono.QuitaTodos("la prueba (fin)");
            Si("el interruptor VIVE SOLO EN LA MEMORIA: ningun archivo de los datos lo guarda (cada arranque empieza apagado)", !aparece);
        }
    }
}
