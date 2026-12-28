// LA ORDEN DE PRUEBA DE LA 55 DEL TELEFONO (claude/55-telefono: F35, B29, T1 y T2):
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA ROCOLA_RUN=CARPETA2 ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-telefono55
// Cuentas sin pantalla ni red: las cuatro claves declaradas y APAGADAS de fabrica, y con ellas apagadas la pagina no lleva nada nuevo; el texto del anuncio
// se limpia y se acota, sus horarios; el anillo de 20 s de «Sonó mal» se llena sin pedir memoria y da un WAV de 20 s; los numeros de un solo uso y la firma
// de T1 (un numero gastado, cambiado o inventado no vale; la firma es la de la regla); el QR cifrado del encargado se descifra con la misma llave; y la lista
// de lo que le toca a un encargado (T2). Lo de la red (403, 401, 428, la pagina byte a byte) lo prueba Pruebas/RocolaOs/telefono55/prueba.sh.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsTelefono55Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-telefono55", a => Corre()); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre()
        {
            Si("Rocola OS encendido (hay que correr con ROCOLA_OS=1)", RocolaOs.Activo);
            Si("ROCOLA_DATOS puesto (carpeta de prueba, no la de verdad)", !Form1.CarpetaDatos.StartsWith("/rocola", StringComparison.Ordinal));
            if (mal > 0) return Cierra();
            Claves(); Anuncio(); Anillo(); Numeros(); Qr(); Encargado(); Reducido(); Pantalla();
            return Cierra();
        }
        private static int Cierra() { Console.WriteLine(bien + " bien y " + mal + " mal"); return mal == 0 ? 0 : 1; }

        private static void Claves()
        {
            foreach (string k in new[] { RocolaOsAnuncioBar.Clave, RocolaOsAlgoPaso.Clave, RocolaOsTelSeguro.Clave, RocolaOsTelSeguro.ClaveRoles })
            {
                RocolaOsClave c = RocolaOs.ClaveDe(k);
                Si("la clave " + k + " esta declarada y de fabrica en 1 (FAB2, 16-12-2026)", c != null && c.DeFabrica == "1");
                RocolaOs.PonAjuste(k, "0");   // el resto de la prueba parte de las cuatro apagadas, como antes
            }
            Si("con las cuatro en 0, nada de la 55 del telefono esta activo", !RocolaOsAnuncioBar.Activa && !RocolaOsAlgoPaso.Activa && !RocolaOsTelSeguro.Encendida && !RocolaOsTelSeguro.RolesActiva);
            Si("con todo apagado la pagina no recibe nada nuevo (CSS, Inicio, tras «Ahora suena», «Y más» y JS vacios)",
                RocolaOsTelefono55Pagina.Css.Length == 0 && RocolaOsTelefono55Pagina.HtmlInicio.Length == 0 && RocolaOsTelefono55Pagina.HtmlTrasAhora.Length == 0
                && RocolaOsTelefono55Pagina.HtmlMas.Length == 0 && RocolaOsTelefono55Pagina.Js.Length == 0);
            string p = RocolaOsTelefonoPagina.Principal();
            Si("... y la pagina no lleva ni la marca ni nada de F35, B29, T1 o T2", p.IndexOf("T55-TRAS-AHORA", StringComparison.Ordinal) < 0 && p.IndexOf("t1Aviso", StringComparison.Ordinal) < 0
                && p.IndexOf("t2Card", StringComparison.Ordinal) < 0 && p.IndexOf("apBoton", StringComparison.Ordinal) < 0 && p.IndexOf("anCard", StringComparison.Ordinal) < 0);
            Si("con todo apagado el estado de un telefono viejo no lleva «t55tel»", RocolaOsTelSeguro.DelTelefono(new RocolaOsTelefonoEnlazado { Hash = new string('0', 64), Nombre = "Viejo" }, false) == "");
            Si("el anillo de 20 s no existe con algo_paso apagada", !SalidaNueva.AnilloReservado);
            Si("la pagina (todo apagado) no lleva U+2028 ni U+2029 (rompen el script en los navegadores)", p.IndexOf('\u2028') < 0 && p.IndexOf('\u2029') < 0);
        }

        private static void Anuncio()
        {
            Si("anuncio: el texto se queda en 60 letras", RocolaOsAnuncioBar.Limpia(new string('a', 90)).Length == RocolaOsAnuncioBar.MaxLetras);
            Si("anuncio: un acento o un emoji cuentan una letra", new StringInfo(RocolaOsAnuncioBar.Limpia(new string('é', 70) + "\U0001F37A")).LengthInTextElements == 60);
            string lim = RocolaOsAnuncioBar.Limpia("  Hoy\n\r\tdos\u0000x\u202eal\u2028a\u200bun  precio ");
            Si("anuncio: los saltos, tabuladores y controles quedan en un espacio; los que voltean, separan renglones o esconden texto se quitan («" + lim + "»)", lim == "Hoy dos xal aun precio");
            Si("anuncio: un emoji partido (mitad sola) se quita", RocolaOsAnuncioBar.Limpia("a\uD83Cb") == "ab");
            Si("anuncio: <b> y comillas quedan como texto (la pagina y la rocola no las interpretan)", RocolaOsAnuncioBar.Limpia("<b>\"2x1\"</b>") == "<b>\"2x1\"</b>");
            int m;
            Si("anuncio: las horas 18:30 y 00:00 se leen; 24:00, 7:60, -1:00 y «ab» no", RocolaOsAnuncioBar.Minutos("18:30", out m) && m == 1110 && RocolaOsAnuncioBar.Minutos("00:00", out m) && m == 0
                && !RocolaOsAnuncioBar.Minutos("24:00", out m) && !RocolaOsAnuncioBar.Minutos("7:60", out m) && !RocolaOsAnuncioBar.Minutos("-1:00", out m) && !RocolaOsAnuncioBar.Minutos("ab", out m));
            RocolaOsAnuncioDatos d = new RocolaOsAnuncioDatos { Encendido = true, Texto = "2x1", Dias = 1 << 4, Desde = 22 * 60, Hasta = 2 * 60 };   // viernes de 22:00 a 02:00
            DateTime vie = new DateTime(2026, 12, 11, 23, 0, 0), sab = new DateTime(2026, 12, 12, 1, 0, 0), sab2 = new DateTime(2026, 12, 12, 23, 0, 0), vieT = new DateTime(2026, 12, 11, 21, 59, 0);
            Si("anuncio: «viernes de 22:00 a 02:00» sale el viernes a las 23 y el sabado a la 1", RocolaOsAnuncioBar.Sale(d, vie) && RocolaOsAnuncioBar.Sale(d, sab));
            Si("anuncio: ... y no el viernes a las 21:59 ni el sabado a las 23", !RocolaOsAnuncioBar.Sale(d, vieT) && !RocolaOsAnuncioBar.Sale(d, sab2));
            d.Encendido = false;
            Si("anuncio: apagado no sale nunca", !RocolaOsAnuncioBar.Sale(d, vie));
        }

        private static void Anillo()
        {
            SalidaNueva.AnilloReserva();
            try
            {
                float[] m = new float[1024 * 2];
                for (int i = 0; i < m.Length; i++) m[i] = (float)Math.Sin(i * 0.05) * 0.5f;
                SalidaNueva.AnilloLlena(m, 1024);   // (la primera vez fuera de la cuenta: lo que el JIT pida)
                long antes = GC.GetAllocatedBytesForCurrentThread();
                int vueltas = SalidaNueva.Tasa * SalidaNueva.AnilloSeg / 1024 + 50;
                for (int k = 0; k < vueltas; k++) SalidaNueva.AnilloLlena(m, 1024);
                long pidio = GC.GetAllocatedBytesForCurrentThread() - antes;
                Si("anillo: llenar " + vueltas + " periodos (mas de 20 s) no pide memoria (" + pidio + " bytes)", pidio == 0);
                short[] pcm; int n = SalidaNueva.AnilloCopia(out pcm);
                Si("anillo: la copia son 20 s exactos, estereo", n == SalidaNueva.Tasa * 2 * SalidaNueva.AnilloSeg);
                int noCero = 0; for (int i = 0; i < n; i++) if (pcm[i] != 0) noCero++;
                Si("anillo: y no es silencio", noCero > n / 2);
                string wav = Path.Combine(Path.GetTempPath(), "rocola-t55-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture) + ".wav");
                try
                {
                    RocolaOsAlgoPaso.EscribeWav(wav, pcm, n);
                    byte[] b = File.ReadAllBytes(wav);
                    Si("anillo: el WAV es RIFF/WAVE de 44 100 Hz, 2 canales, 16 bits y 20 s", b.Length == 44 + n * 2 && Encoding.ASCII.GetString(b, 0, 4) == "RIFF" && Encoding.ASCII.GetString(b, 8, 4) == "WAVE"
                        && BitConverter.ToInt32(b, 24) == 44100 && BitConverter.ToInt16(b, 22) == 2 && BitConverter.ToInt16(b, 34) == 16 && BitConverter.ToInt32(b, 40) / 4 == 44100 * 20);
                }
                finally { try { File.Delete(wav); } catch { } }
            }
            finally { SalidaNueva.AnilloSuelta(); }
            Si("anillo: soltado (la clave apagada no deja los 3,4 MB)", !SalidaNueva.AnilloReservado);
        }

        private static void Numeros()
        {
            string n = RocolaOsTelSeguro.NumNuevo();
            Si("numeros: miden 32 y son base64url", n.Length == 32 && n.IndexOfAny(new[] { '+', '/', '=' }) < 0);
            Si("numeros: uno nuevo vale", RocolaOsTelSeguro.NumVale(n, false));
            Si("numeros: preguntar no lo gasta; gastarlo una vez si", RocolaOsTelSeguro.NumVale(n, false) && RocolaOsTelSeguro.NumVale(n, true));
            Si("numeros: ya gastado no vale (una orden repetida)", !RocolaOsTelSeguro.NumVale(n, false) && !RocolaOsTelSeguro.NumVale(n, true));
            string m = RocolaOsTelSeguro.NumNuevo();
            char[] c = m.ToCharArray(); c[10] = c[10] == 'A' ? 'B' : 'A';
            Si("numeros: uno cambiado no vale (la marca de la rocola ya no cuadra)", !RocolaOsTelSeguro.NumVale(new string(c), false));
            byte[] inv = new byte[24]; RandomNumberGenerator.Fill(inv);
            Si("numeros: uno inventado no vale", !RocolaOsTelSeguro.NumVale(Convert.ToBase64String(inv).Replace('+', '-').Replace('/', '_'), false));
            Si("numeros: basura no vale", !RocolaOsTelSeguro.NumVale("hola", false) && !RocolaOsTelSeguro.NumVale(null, false) && !RocolaOsTelSeguro.NumVale(new string('!', 32), false));
            byte[] msg, firma;
            string llave = "la-llave-de-prueba-con-43-letras-0123456789";
            byte[] k = SHA256.HashData(Encoding.ASCII.GetBytes(llave));
            string f = Convert.ToHexString(HMACSHA256.HashData(k, Encoding.UTF8.GetBytes("POST\n/s/api/volumen?v=5\n" + m))).ToLowerInvariant();
            Si("firma: el mensaje es «METODO\\nDESTINO\\nNUMERO» y la firma su HMAC-SHA256 con el SHA-256 de la llave",
                RocolaOsTelSeguro.Mensaje("POST", "/s/api/volumen?v=5", m, f, out msg, out firma) && Encoding.UTF8.GetString(msg) == "POST\n/s/api/volumen?v=5\n" + m
                && CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(k, msg), firma));
            Si("firma: sin numero o con una firma que no mide 64 no hay mensaje", !RocolaOsTelSeguro.Mensaje("GET", "/s/api/estado", "", f, out msg, out firma)
                && !RocolaOsTelSeguro.Mensaje("GET", "/s/api/estado", m, f.Substring(2), out msg, out firma) && !RocolaOsTelSeguro.Mensaje("GET", "/s/api/estado", m, new string('z', 64), out msg, out firma));
            Si("pase: solo las portadas, la foto de la pantalla y las dos descargas", RocolaOsTelSeguro.EsDePase("api/portada") && RocolaOsTelSeguro.EsDePase("api/pedir/portada") && RocolaOsTelSeguro.EsDePase("descarga/bitacora.zip")
                && !RocolaOsTelSeguro.EsDePase("api/estado") && !RocolaOsTelSeguro.EsDePase("api/volumen") && !RocolaOsTelSeguro.EsDePase("api/t55/encargado"));
        }

        private static void Qr()
        {
            bool[,] q = RocolaOsQr.Codifica("http://192.168.1.20:8741/e/#la-llave-de-prueba-con-43-letras-0123456789", RocolaOsQr.M);
            byte[] k = SHA256.HashData(Encoding.ASCII.GetBytes("llave"));
            string plano = RocolaOsTelSeguro.QrHex(q, null, ""), cifrado = RocolaOsTelSeguro.QrHex(q, k, "NUM");
            Si("QR del encargado: cifrado no se parece al plano", plano.Length == cifrado.Length && plano != cifrado);
            byte[] p = Convert.FromHexString(plano), c = Convert.FromHexString(cifrado);
            for (int i = 0; i * 32 < c.Length; i++)
            {
                byte[] f = HMACSHA256.HashData(k, Encoding.UTF8.GetBytes("qr\n" + "NUM" + "\n" + i.ToString(CultureInfo.InvariantCulture)));
                for (int j = 0; j < 32 && i * 32 + j < c.Length; j++) c[i * 32 + j] ^= f[j];
            }
            Si("QR del encargado: con la llave del dueno (HMAC de «qr, numero, bloque») sale el plano", CryptographicOperations.FixedTimeEquals(p, c));
            Si("QR del encargado: con otro numero no sale", RocolaOsTelSeguro.QrHex(q, k, "OTRO") != cifrado);
        }

        private static void Encargado()
        {
            string[] suyo = { "GET ", "GET api/estado", "GET api/portada", "GET api/pedir/buscar", "POST api/pedir/poner", "POST api/pedir/mover", "POST api/pedir/saltar", "POST api/pedir/regresar", "POST api/t55/algo-paso" };
            string[] noSuyo = { "POST api/volumen", "POST api/noche", "GET api/ajustes", "POST api/ajustes/guardar", "POST api/t55/encargado", "POST api/t55/anuncio", "GET descarga/bitacora.zip",
                                "GET descarga/diagnostico.txt", "GET api/pantalla.jpg", "POST api/spotify", "POST api/reabrir", "POST api/subir", "GET api/t55/anuncio", "POST api/pedir/quitar", "POST api/pedir/deshacer" };
            bool todo = true; foreach (string s in suyo) { int i = s.IndexOf(' '); todo &= RocolaOsTelSeguro.LeToca(s.Substring(0, i), s.Substring(i + 1)); }
            Si("encargado: le toca el Inicio, la fila, pedir y «Algo pasó» (" + suyo.Length + ")", todo);
            bool nada = true; foreach (string s in noSuyo) { int i = s.IndexOf(' '); nada &= !RocolaOsTelSeguro.LeToca(s.Substring(0, i), s.Substring(i + 1)); }
            Si("encargado: NO le toca el volumen, el modo noche, los ajustes, agregar telefonos, el anuncio ni las descargas (" + noSuyo.Length + ")", nada);
            Si("encargado: la quinta columna se limpia (solo «s» y «e»)", RocolaOsTelefonoEnlazado.LimpiaBanderas("xe\tsz") == "se" && RocolaOsTelefonoEnlazado.LimpiaBanderas(null) == "");
        }

        // la segunda defensa lee la lista de telefonos; un enlace de encargado nunca reemplaza a un telefono de dueno
        private static void Reducido()
        {
            RocolaOsTelefono.QuitaTodos("prueba");
            string k1 = RocolaOsTelefono.LlaveNueva(), k2 = RocolaOsTelefono.LlaveNueva(), llave; int cod; string msg;
            RocolaOsTelSeguro.EligeEncargado = false;
            RocolaOsTelefono.PonProvisionalDePrueba(k1, 60);
            llave = RocolaOsTelefono.Enlaza(k1, "Jefe", out cod, out msg);
            Si("telefono de dueno: se enlaza (" + cod + ")", llave != null && cod == 200);
            RocolaOs.PonAjuste(RocolaOsTelSeguro.ClaveRoles, "1"); RocolaOsTelSeguro.EligeEncargado = true;
            RocolaOsTelefono.PonProvisionalDePrueba(k2, 60);
            llave = RocolaOsTelefono.Enlaza(k2, "jefe", out cod, out msg);
            Si("un enlace de encargado con el nombre de un telefono de dueno NO lo reemplaza (409)", llave == null && cod == 409);
            Si("... y el dueno sigue siendo dueno", !Array.Exists(RocolaOsTelefono.Lista(), t => t.Encargado) && RocolaOsTelefono.Lista().Length == 1);
            llave = RocolaOsTelefono.Enlaza(k2, "Mesa", out cod, out msg);
            Si("con otro nombre si se enlaza, como encargado", llave != null && cod == 200 && Array.Exists(RocolaOsTelefono.Lista(), t => t.Encargado && t.Nombre == "Mesa"));
            Si("la lista alimenta RocolaOsDueno.EsEncargado (la segunda defensa)", RocolaOsDueno.EsEncargado("Mesa") && !RocolaOsDueno.EsEncargado("Jefe"));
            RocolaOsTelSeguro.EligeEncargado = false; RocolaOs.PonAjuste(RocolaOsTelSeguro.ClaveRoles, "0"); RocolaOsTelefono.QuitaTodos("prueba");
        }

        // (la 65) la provisional de la pantalla (la pide el celular del dueno): 3 minutos, siempre de dueno, «este» reemplaza, con 5 llenos, anular
        private static void Pantalla()
        {
            RocolaOsTelefono.QuitaTodos("prueba");
            string k, mot, msg, nom; int cod;
            RocolaOs.PonAjuste(RocolaOsTelSeguro.Clave, "0"); RocolaOs.PonAjuste(RocolaOsTelSeguro.ClaveRoles, "1"); RocolaOsTelSeguro.EligeEncargado = true;
            Si("pantalla: el encargado no le toca (403)", !RocolaOsTelSeguro.LeToca("POST", "api/c59/enlaza-qr"));
            byte[] h = RocolaOsTelefono.NuevaProvisionalDePantalla(null, out k, out mot);
            int seg = RocolaOsTelefono.DePantalla(h, out nom);
            Si("pantalla: dura 3 minutos (" + seg + " s) y no la dibuja Ctrl+F3 como suya a los 10", h != null && seg > 170 && seg <= 180);
            string llave = RocolaOsTelefono.Enlaza(k, "Jefe", out cod, out msg);
            Si("pantalla: siempre de dueno aunque en Ctrl+F3 este elegido «Encargado»", llave != null && !RocolaOsTelefono.Lista()[0].Encargado);
            Si("pantalla: queda como usada con su nombre, y es de un solo uso", RocolaOsTelefono.DePantalla(h, out nom) == -1 && nom == "Jefe" && RocolaOsTelefono.Enlaza(k, "Otro", out cod, out msg) == null);
            for (int i = 2; i <= RocolaOsTelefono.Maximo; i++) { RocolaOsTelefono.PonProvisionalDePrueba(k = RocolaOsTelefono.LlaveNueva(), 60); RocolaOsTelSeguro.EligeEncargado = false; RocolaOsTelefono.Enlaza(k, "Tel " + i, out cod, out msg); }
            Si("pantalla: con 5 llenos, «otro» no (y dice por que)", RocolaOsTelefono.NuevaProvisionalDePantalla(null, out k, out mot) == null && mot != null && mot.Contains("Quita uno"));
            string viejo = RocolaOsTelefono.Lista()[0].Hash;
            h = RocolaOsTelefono.NuevaProvisionalDePantalla(viejo, out k, out mot);
            Si("pantalla: con «este», la pagina de enlazar no pregunta el nombre (que no cambia)", !RocolaOsTelefonoPagina.PaginaEnlaza(k).Contains("<label style=\"display:block;"));
            llave = RocolaOsTelefono.Enlaza(k, "Nombre Escrito", out cod, out msg);
            RocolaOsTelefonoEnlazado[] l = RocolaOsTelefono.Lista();
            Si("pantalla: «este» reemplaza con 5 llenos, con su mismo nombre, y el viejo ya no esta", llave != null && l.Length == RocolaOsTelefono.Maximo && l[0].Nombre == "Jefe" && l[0].Hash != viejo);
            h = RocolaOsTelefono.NuevaProvisionalDePantalla(l[1].Hash, out k, out mot);
            RocolaOsTelefono.Quita(l[1].Hash);
            Si("pantalla: si quitan ese celular mientras, la provisional se anula", RocolaOsTelefono.DePantalla(h, out nom) == 0 && RocolaOsTelefono.Enlaza(k, "", out cod, out msg) == null);
            h = RocolaOsTelefono.NuevaProvisionalDePantalla(null, out k, out mot);
            Si("pantalla: con «otro», si lo pregunta", RocolaOsTelefonoPagina.PaginaEnlaza(k).Contains("<label style=\"display:block;"));
            string motivo2; RocolaOsTelefono.NuevaProvisional(out motivo2);
            Si("pantalla: el QR de Ctrl+F3 la anula (solo hay una)", RocolaOsTelefono.DePantalla(h, out nom) == 0 && RocolaOsTelefono.Enlaza(k, "", out cod, out msg) == null);
            h = RocolaOsTelefono.NuevaProvisionalDePantalla(null, out k, out mot); RocolaOsTelefono.AnulaDePantalla(h);
            Si("pantalla: quitarla la anula", RocolaOsTelefono.DePantalla(h, out nom) == 0 && RocolaOsTelefono.Enlaza(k, "", out cod, out msg) == null);
            Si("pantalla: con el QR puesto no caminan los relojes que cierran el buscador, la reja de letras y el globo de la estrella", Form1.RocolaOsQrPruebaRelojes());
            Si("pantalla: al quitarse solo, el VERDE que venia en camino no elige (cobraba la cancion de detras)", Form1.RocolaOsQrPruebaVerde());
            RocolaOsTelSeguro.EligeEncargado = false; RocolaOs.PonAjuste(RocolaOsTelSeguro.Clave, "1"); RocolaOs.PonAjuste(RocolaOsTelSeguro.ClaveRoles, "0"); RocolaOsTelefono.QuitaTodos("prueba");
        }
    }

    public partial class Form1
    {
        internal static bool RocolaOsQrPruebaRelojes()
        {
            Form1 f = (Form1)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Form1));   // (sin construir: solo los relojes)
            f.asistenteVisible = true; f.RocolaOsQrSigueAhi();
            return f.searchLastActivity == f.lastInput && f.lastInput.Year > 2000 && f.rocolaOsLetrasActividad != 0 && f.asistenteActividadTick != 0;
        }
        internal static bool RocolaOsQrPruebaVerde()
        {
            Form1 f = (Form1)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            f.keyOK = Tecla.Enter; f.keyRight = Tecla.Right; f.RocolaOsQrSeQuito();
            return f.RocolaOsRecienAbierto(Tecla.Enter) && !f.RocolaOsRecienAbierto(Tecla.Right);
        }
    }
}
