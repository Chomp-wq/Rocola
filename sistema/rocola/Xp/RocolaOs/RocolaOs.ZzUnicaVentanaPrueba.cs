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
            // (1-12-2026, paquete S2) la hoja «La biblioteca» con una cuenta inventada de las peores (20 010 medidas, 1 578 que no caben, hasta 12,3 dB mas bajas y
            // otro nivel mas bajo que el de ahora): los renglones mas largos y el boton nuevo a la vista
            RocolaOsTechoNivel.CuentaDePrueba = new RocolaOsTechoNivel.Cuenta { N = 20010, NoCaben = 1578, HastaDb = 12.3, MedianaDb = 3.1, Plr95 = 19.2, Tipico = false, T = RocolaOsCadenasNuevas.T, C = RocolaOsCadenasNuevas.C, Cadena = 'A', CabePct = 100.0 * (20010 - 1578) / 20010 };
            try
            {
                Form1.UnicaSeccion[] secs = v.Secs;
                Si("hay " + secs.Length + " secciones en la columna: " + string.Join(", ", Array.ConvertAll(secs, s => s.Nombre + (s.Falta ? " (falta)" : ""))), secs.Length == 10);   // (4-12-2026: con «Actualizaciones» y «Teléfono»)
                Si("las luces de estado dicen algo: " + string.Join(" | ", v.LucesTexto), v.LucesTexto.Count == 4 && v.LucesTexto.TrueForAll(t => !string.IsNullOrEmpty(t)));
                string cfg = null;
                try { cfg = f.UnicaTextoConfig(); } catch (Exception ex) { Aviso("no se pudo armar el texto de rocola_config.txt (" + ex.GetType().Name + "): las claves de XP no se comprueban"); }

                // ---- 0) (la 59, dueno-f3-b5 y b7) antes de ensenar «Telefono»: buscar (y armar sus tarjetas, como el celular) no crea ningun QR; «papelera» y «usb» salen en Archivos
                Environment.SetEnvironmentVariable("ROCOLA_TELEFONO_IP", "192.168.1.23");
                bool qrAntes = RocolaOsTelefono.HuboQr;
                List<string> pap = v.PruebaBusca("papelera"), usb = v.PruebaBusca("usb");
                Si("buscar «papelera» ensena la papelera de Archivos: " + string.Join(" / ", pap), pap.Exists(x => x.StartsWith("La papelera | Archivos", StringComparison.Ordinal)));
                Si("buscar «usb» ensena como agregar musica: " + string.Join(" / ", usb), usb.Exists(x => x.StartsWith("Agregar música desde una memoria USB | Archivos", StringComparison.Ordinal)));
                Si("buscar no crea ningun QR (hay red: " + (RocolaOsTelefono.Direccion ?? "no") + ")", !qrAntes && !RocolaOsTelefono.HuboQr);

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

                // ---- 1b) «La biblioteca» (S2): lo que dice, el renglon y el boton que solo salen si otro nivel emparejaria, y que el boton pone nivel_lufs
                Biblioteca(v, f, secs, arbol, cfg, antes, todos);
                SoloCadenaNormal(v, secs, arbol, cfg);

                // ---- 1c) (la 59, ERRORES-59 punto 31) Cielo > Dia y noche con el lugar generico de Mexico: sale el aviso «Lugar aproximado» y la pagina sigue cabiendo
                CieloAproximado(v, secs, arbol, cfg);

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
                    // (la 55, EXT3) los dos de «LA ALTA MAS LIGERA» los lleva el preset de «Calidad»: al probar «Calidad» con todos sus valores el ultimo preset
                    // (aqui «Baja») pone los ahorros, que no estaban puestos en esta rocola de prueba; se comprueban aparte (RocolaOsPruebaCalidad)
                    if (ahora != kv.Value && (kv.Key.ClaveConfig == "grano_vineta" || kv.Key.ClaveConfig == "fondo_capa")) continue;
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
                // (barrido 70)
                Si("de fabrica, la noche empieza a las 23:00", Form1.UnicaNocheInicio() == 46);
                Si("de fabrica, el ecualizador tambien queda en 0: el normal, el del billar y los retoques", f.RocolaOsPruebaEqDeFabrica());
                RocolaOs.PonAjuste(RocolaOsTecnicasC.KPasoAlto, "1");
                Form1.UnicaMando rec = todos.Find(m => m.Nombre == "Recorte suave de agudos");
                if (rec != null) { rec.Establece(rec.Fabrica.Value); rec.Establece(rec.Valor() + 1); Si("«Recorte suave de agudos» sube con la flecha desde «sin» (6 kHz)", RocolaOs.Ajuste(RocolaOsTecnicasC.KRecorteHz) == "6000"); rec.Establece(rec.Fabrica.Value); }
                if (rec != null) { rec.Establece(0); bool q = true; for (int kh = 1; kh <= 5; kh++) { rec.Establece(kh); q &= rec.Valor() == 6; } for (int kh = 4; kh >= 1; kh--) { rec.Establece(kh); q &= rec.Valor() == 0; } Si("arrastrando «Recorte suave» de 1 a 5 y de regreso no se alterna", q); rec.Establece(rec.Fabrica.Value); }
                else Si("«Recorte suave de agudos» esta en la lista", false);
                RocolaOs.PonAjuste(RocolaOsTecnicasC.KPasoAlto, "0");
                SalidaNueva.UnicaPon(vol0, mudo0);
                foreach (KeyValuePair<Form1.UnicaMando, int> kv in antes) { try { kv.Key.Establece(kv.Value); } catch { } }
                bool vuelto = true;
                foreach (KeyValuePair<Form1.UnicaMando, int> kv in antes) if (kv.Key.Valor() != kv.Value) vuelto = false;
                Si("se restauro lo de antes de la prueba (todos los mandos)", vuelto);
                try { f.RocolaOsPruebaCalidad(Si); } catch (Exception ex) { Si("la calidad (la 53): comprobaciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
                v.AlCerrar();
            }
            finally { RocolaOsTechoNivel.CuentaDePrueba = null; v.Dispose(); }
            Console.WriteLine();
            Console.WriteLine((mal == 0 ? "TODO BIEN: " : "FALLAN: ") + bien + " bien, " + mal + " mal, " + avisos + " avisos");
            if (a.Length > 0)
            {
                try { File.WriteAllText(a[0], arbol.ToString(), new UTF8Encoding(false)); Console.WriteLine("arbol en " + a[0]); }
                catch (Exception ex) { Console.WriteLine("no se pudo escribir " + a[0] + ": " + ex.Message); }
            }
            return mal == 0 ? 0 : 1;
        }

        private static Form1.UnicaFilaBotones BuscaBoton(Form1.UnicaVentana v, string empieza)
        {
            foreach (Form1.UnicaTarjeta t in v.Tarjetas)
                foreach (Form1.UnicaFila fila in t.Filas)
                {
                    Form1.UnicaFilaBotones b = fila as Form1.UnicaFilaBotones;
                    if (b != null && b.Botones.Length > 0 && b.Botones[0].Ahora.StartsWith(empieza, StringComparison.Ordinal)) return b;
                }
            return null;
        }
        private static string TextosDeLaPagina(Form1.UnicaVentana v)
        {
            StringBuilder sb = new StringBuilder();
            foreach (Form1.UnicaTarjeta t in v.Tarjetas) foreach (Form1.UnicaFila fila in t.Filas) if (fila != null && !fila.OcultaVista) sb.Append(fila.Describe()).Append('\n');
            return sb.ToString();
        }
        // (la 59, ERRORES-59 punto 31) con el lugar de internet en el centro de la Ciudad de Mexico (el que dan muchos servicios para cualquier conexion del pais) la
        // tarjeta «DÓNDE ESTÁ EL BAR» dice «Lugar aproximado» en ambar; con un lugar de verdad (Tonala) no sale ni ocupa sitio. La ciudad no cambia (ciudad_bar sigue en 0)
        private static void CieloAproximado(Form1.UnicaVentana v, Form1.UnicaSeccion[] secs, StringBuilder arbol, string cfg)
        {
            int ci = Array.FindIndex(secs, s => s.Id == "cielo");
            if (ci < 0 || secs[ci].Falta) { Si("la seccion Cielo esta para probar el aviso del lugar aproximado", false); return; }
            DateTime ahora = DateTime.UtcNow;
            RocolaOsLugar antes = RocolaOsCielo.CambiaLugarParaPrueba(new RocolaOsLugar(19.4285, -99.1277, "Mexico City", ahora));
            try
            {
                string ciudad0 = RocolaOs.Ajuste("ciudad_bar");
                v.VaASeccion(ci); v.VaAPestana(0);
                // (los mandos ya se probaron en el recorrido: aqui van a listas aparte)
                Pagina(v, "Cielo > Día y noche con el lugar aproximado de internet", arbol, cfg, new Dictionary<Form1.UnicaMando, int>(), new List<Form1.UnicaMando>());
                string tx = TextosDeLaPagina(v);
                Si("Cielo: con el lugar generico de Mexico (19.43, -99.13) sale el aviso «Lugar aproximado» en ambar", tx.Contains("texto «Lugar aproximado:") && tx.Contains("(con luz)"));
                Si("Cielo: y la ciudad no se cambia sola (ciudad_bar sigue en «" + (ciudad0 ?? "") + "»)", RocolaOs.Ajuste("ciudad_bar") == ciudad0 && RocolaOsCielo.CiudadElegida == 0);
                RocolaOsCielo.CambiaLugarParaPrueba(new RocolaOsLugar(20.6240, -103.2346, "Tonala", ahora));
                v.Latido(true);
                Si("Cielo: con un lugar de verdad (Tonala) no sale el aviso", !TextosDeLaPagina(v).Contains("Lugar aproximado"));
            }
            finally { RocolaOsCielo.CambiaLugarParaPrueba(antes); v.Latido(true); }
        }
        private static void Biblioteca(Form1.UnicaVentana v, Form1 f, Form1.UnicaSeccion[] secs, StringBuilder arbol, string cfg, Dictionary<Form1.UnicaMando, int> antes, List<Form1.UnicaMando> todos)
        {
            int si = Array.FindIndex(secs, s => s.Id == "sonido");
            if (si < 0) { Si("la seccion Sonido esta para probar «La biblioteca»", false); return; }
            string nivel0 = RocolaOs.Ajuste(RocolaOsCadenasNuevas.ClaveNivel); double t0 = RocolaOsCadenasNuevas.T;
            // 1) con otro nivel mas bajo: el renglon, el boton y el aviso de la perilla; nada cortado (Pagina lo comprueba)
            v.VaASeccion(si); v.VaAPestana(0); v.Abre("bib");
            Pagina(v, "Sonido > [bib] con la cuenta mala (otro nivel emparejaria)", arbol, cfg, antes, todos);
            string tx = TextosDeLaPagina(v);
            Form1.UnicaFilaBotones bt = BuscaBoton(v, "Poner el nivel en");
            Si("La biblioteca: dice «El 92 % suena a su volumen» y las otras 1 578 hasta 12.3 dB mas bajas", tx.Contains("El 92 % suena a su volumen.") && tx.Contains(RocolaOsDudas59.Va ? "Las otras 1 578 quedan hasta 12.3 dB más bajas (la mitad, menos de 3.1)." : "Las otras 1 578 quedan hasta 12,3 dB más bajas (la mitad, menos de 3,1)."));
            Si("La biblioteca: sale el renglon del nivel de −21 (ahora " + RocolaOsTechoNivel.Menos((int)t0) + ") y el aviso de la perilla", tx.Contains("el nivel tendría que ser −21 (ahora " + RocolaOsTechoNivel.Menos((int)t0) + ")") && tx.Contains("sube la perilla del amplificador"));
            Si("La biblioteca: sale el boton «Poner el nivel en −21» a la vista", bt != null && !bt.OcultaVista && bt.Botones[0].Ahora == "Poner el nivel en −21");
            if (bt != null)
            {
                bt.Botones[0].Accion();
                Si("el boton guarda nivel_lufs=-21 (T ahora " + RocolaOsCadenasNuevas.T + ")", RocolaOsCadenasNuevas.T == -21);
                RocolaOsTechoNivel.CuentaDePrueba.T = RocolaOsCadenasNuevas.T;
                v.Latido(true);
                Si("y con ese nivel el renglon, el boton y el aviso desaparecen (sin alto ni hueco)", bt.OcultaVista && !TextosDeLaPagina(v).Contains("tendría que ser") && !TextosDeLaPagina(v).Contains("sube la perilla"));
                RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveNivel, nivel0 ?? ((int)t0).ToString(System.Globalization.CultureInfo.InvariantCulture));
                RocolaOsTechoNivel.CuentaDePrueba.T = RocolaOsCadenasNuevas.T;
                Si("se deja el nivel como estaba (" + RocolaOsCadenasNuevas.T + ")", RocolaOsCadenasNuevas.T == t0);
            }
            // 2) con menos de 20 medidas: ni renglon ni boton
            RocolaOsTechoNivel.CuentaDePrueba = new RocolaOsTechoNivel.Cuenta { N = 12, Tipico = true, T = RocolaOsCadenasNuevas.T, C = RocolaOsCadenasNuevas.C, Cadena = 'A', CabePct = 100 };
            v.Vuelve(); v.Abre("bib");
            Pagina(v, "Sonido > [bib] con menos de 20 medidas", arbol, cfg, antes, todos);
            tx = TextosDeLaPagina(v);
            Si("La biblioteca con menos de 20 medidas: «Aún no hay bastantes canciones medidas para saberlo.» y nada que proponer", tx.Contains("Aún no hay bastantes canciones medidas para saberlo.") && BuscaBoton(v, "Poner el nivel en").OcultaVista && !tx.Contains("tendría que ser"));
            // 3) con otro nivel igual al de ahora (el que cabe es -18 o mas alto): tampoco
            RocolaOsTechoNivel.CuentaDePrueba = new RocolaOsTechoNivel.Cuenta { N = 20010, NoCaben = 100, HastaDb = 2.0, MedianaDb = 1.0, Plr95 = 16.0, Tipico = false, T = RocolaOsCadenasNuevas.T, C = RocolaOsCadenasNuevas.C, Cadena = 'A', CabePct = 99.5 };
            v.Vuelve(); v.Abre("bib");
            Pagina(v, "Sonido > [bib] con el nivel que ya cabe", arbol, cfg, antes, todos);
            tx = TextosDeLaPagina(v);
            Si("La biblioteca con el nivel de ahora ya bien: no sale el renglon ni el boton", BuscaBoton(v, "Poner el nivel en").OcultaVista && !tx.Contains("tendría que ser"));
            v.Vuelve();
            RocolaOsTechoNivel.CuentaDePrueba = new RocolaOsTechoNivel.Cuenta { N = 20010, NoCaben = 1578, HastaDb = 12.3, MedianaDb = 3.1, Plr95 = 19.2, Tipico = false, T = RocolaOsCadenasNuevas.T, C = RocolaOsCadenasNuevas.C, Cadena = 'A', CabePct = 100.0 * (20010 - 1578) / 20010 };
        }

        // (la 59) los dos interruptores de «Las canciones» que solo actuan en la cadena normal, con el modo billar: el de los MP3 sale en gris y lo dice; el del tono no sale
        private static void SoloCadenaNormal(Form1.UnicaVentana v, Form1.UnicaSeccion[] secs, StringBuilder arbol, string cfg)
        {
            int si = Array.FindIndex(secs, s => s.Id == "sonido");
            if (si < 0) { Si("la seccion Sonido esta para probar los interruptores de la cadena normal", false); return; }
            bool antes = Form1.localAuto;
            try
            {
                foreach (bool billar in new[] { true, false })
                {
                    Form1.localAuto = billar;
                    v.VaASeccion(si); v.VaAPestana(0); v.Latido(true);
                    Pagina(v, "Sonido > Las canciones " + (billar ? "con" : "sin") + " el modo billar", arbol, cfg, new Dictionary<Form1.UnicaMando, int>(), new List<Form1.UnicaMando>());
                    int grises = 0, motivos = 0; bool tonoOculto = false;
                    foreach (Form1.UnicaTarjeta t in v.Tarjetas) foreach (Form1.UnicaFila fila in t.Filas)
                    {
                        Form1.UnicaFilaInterruptor sw = fila as Form1.UnicaFilaInterruptor;
                        if (sw == null || (sw.Nombre != "Arreglar agudos y huecos de MP3 viejos" && sw.Nombre != "Tono parejo entre canciones")) continue;
                        if (sw.Nombre == "Tono parejo entre canciones") tonoOculto = sw.OcultaVista;
                        string m = sw.Motivo == null ? null : sw.Motivo();
                        if (m != null) { motivos++; if (m.StartsWith("Con el modo billar no actúa")) grises++; }
                    }
                    Si("Sonido " + (billar ? "con" : "sin") + " el modo billar: " + grises + " en gris con su motivo, tono parejo " + (tonoOculto ? "oculto" : "a la vista"), billar ? grises == 1 && tonoOculto : motivos == 0 && !tonoOculto);
                }
            }
            finally { Form1.localAuto = antes; v.Latido(true); }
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
                if (!((IPieza)t.Pieza).Caja.VisiblePropio) continue;   // (una tarjeta sin filas a la vista no sale)
                Rectangle b = ((IPieza)t.Pieza).Caja.Bounds;
                if (b.X < 0 || b.Y < 0 || b.Right > cont.Width || b.Bottom > cont.Height) { dentro = false; dice += " [tarjeta «" + t.Titulo + "» " + b + " fuera de la zona]"; }
                for (int j = i + 1; j < v.Tarjetas.Count; j++)
                    if (((IPieza)v.Tarjetas[j].Pieza).Caja.VisiblePropio && b.IntersectsWith(((IPieza)v.Tarjetas[j].Pieza).Caja.Bounds)) { sinTraslape = false; dice += " [«" + t.Titulo + "» se traslapa con «" + v.Tarjetas[j].Titulo + "»]"; }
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
                    // (los minutos de la noche valen 30 y la fila habla de medias horas: se comprueba en la hoja del 22:30; (U2) lo mismo la noche de viernes y sabado y su madrugada, que van en horas)
                    if (c != null && m.Clave != "noche_desde_min" && m.Clave != RocolaOsNocheHorario.ClaveDesdeMin && m.Clave != RocolaOsNocheHorario.ClaveMadrugada && int.TryParse(c.DeFabrica, out dd)) Si("«" + m.Nombre + "»: su valor de fabrica " + fab + " es el de la clave " + m.Clave + " (" + c.DeFabrica + ")", dd == fab);
                }
            }
            // (las pestanas en una sola fila: ninguna puede pasar de la orilla de la pagina)
            for (int i = 0; ; i++)
            {
                IPieza pe = v.Dlg.PiezaLlamada("UnicaPestana" + i);
                if (pe == null) break;
                Si(que + ": la pestana " + i + " no pasa de la orilla (" + pe.Caja.Bounds + ")", pe.Caja.Bounds.Right <= Form1.UnicaVentana.XPag + Form1.UnicaVentana.AnchoPag);
            }
            Si(que + ": ninguna tarjeta se sale de la zona ni se traslapa" + (dentro && sinTraslape ? "" : dice), dentro && sinTraslape);
            Si(que + ": ninguna pieza se sale de su tarjeta" + (filasDentro ? "" : dice), filasDentro);
            Si(que + ": ningun nombre, descripcion, valor ni boton se corta" + (cortes.Count == 0 ? "" : ": " + string.Join("; ", cortes)), cortes.Count == 0);
            bool cabe = cont.Height <= v.Visor.Height;
            // (4-12-2026) una pagina que pide mas alto que su visor se desplazaria: la ventana no lleva barras, asi que es un MAL (antes solo se escribia la linea)
            Si(que + ": todo cabe sin desplazar (" + cont.Height + " de " + v.Visor.Height + " px)", cabe);
            Console.WriteLine("      " + que + ": " + (cabe ? "cabe sin desplazar (" + cont.Height + " de " + v.Visor.Height + " px)" : "NO cabe: pide " + cont.Height + " px de " + v.Visor.Height + " (se desplaza)"));
        }
    }
}
