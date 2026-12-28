// LA ORDEN DE PRUEBA DE LA GUIA DE LA ATRACCION (la 55, encargo F6B): `rocola-xp --prueba-guia` (N bien y M mal; sale con 0 si no hay mal).
// Lo que mira: (1) CADA PASO DICE LO QUE HACE EL CODIGO: una tabla de lo que hace cada boton en cada sitio (Codigo/Form1.cs ProcessCmdKey, Form1.Biblioteca.cs) contra el texto de cada paso
// (las palabras que debe llevar y las que no puede llevar: p. ej. las flechas rojas NUNCA «de disco en disco») y contra lo que hace el dibujo (cuando la mano aprieta la flecha roja de arriba
// sube la pagina; cuando aprieta una amarilla se mueve el marco y la pagina no cambia; con el rojo redondo apretado y una amarilla cambia la letra...); (2) los tiempos de cada paso (2 palabras
// por segundo mas 1,5 s, de 4,5 a 7 s); (3) los dibujos caben (que ningun dibujo se salga del cuadro, de 48 por cuadro como mucho); (4) la memoria: lo horneado no pasa de 8 MB y cada cuadro
// no pide memoria (0 bytes). La rocola entera (la atraccion, las capturas, la pausa con «lo mas pedido») la mira Pruebas/RocolaOs/fv3/prueba.sh.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsGuiaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RegistraOrden() { RocolaOsOrdenes.Si("--prueba-guia", Corre); }

        private static int bien, mal;
        private static void Si(bool ok, string que) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        // LO QUE HACE CADA BOTON (comprobado en Codigo/Form1.cs ProcessCmdKey y Form1.Biblioteca.cs el 15-12-2026), paso por paso: lo que el texto debe decir y lo que no puede decir
        private sealed class Regla { internal int Paso; internal string[] Debe, NoDebe; internal string Por; }
        private static readonly Regla[] Reglas =
        {
            new Regla { Paso = 0, Debe = new[] { "moneda", "crédito" }, NoDebe = new string[0], Por = "cada moneda es un credito (AddCoin)" },
            new Regla { Paso = 1, Debe = new[] { "discos", "letra" }, NoDebe = new[] { "flecha" }, Por = "la pared se ordena por letra (LetterBar)" },
            new Regla { Paso = 2, Debe = new[] { "amarillas", "de disco en disco", "misma página" }, NoDebe = new[] { "rojas", "siguiente", "letra" }, Por = "IsLeft/IsRight = MoveInPage (con ciclo dentro de la MISMA pagina)" },
            new Regla { Paso = 3, Debe = new[] { "rojas", "Arriba", "siguiente", "Abajo", "anterior" }, NoDebe = new[] { "de disco en disco", "amarillas" }, Por = "IsUp = NextPage, IsDown = PrevPage (cambian de PAGINA, no de disco)" },
            new Regla { Paso = 4, Debe = new[] { "letra", "Rojo redondo", "amarilla" }, NoDebe = new[] { "página", "roja " }, Por = "BackHeld + IsLeft/IsRight = ChangeLetter" },
            new Regla { Paso = 5, Debe = new[] { "Verde", "abre", "disco", "rojas", "canción" }, NoDebe = new[] { "amarilla" }, Por = "IsOK = EnterAlbum; dentro del disco arriba/abajo = de cancion en cancion (MoveSongInput)" },
            new Regla { Paso = 6, Debe = new[] { "Verde", "pide", "crédito", "rojo redondo", "regresa" }, NoDebe = new[] { "flecha" }, Por = "IsOK = EnqueueSelectedSong (cobra 1 credito); IsBack = BackToAlbums" },
            new Regla { Paso = 7, Debe = new[] { "cola", "créditos", "elige todas" }, NoDebe = new string[0], Por = "AddItem forma la cola; varios creditos se eligen de una vez (F20)" },
            new Regla { Paso = 8, Debe = new[] { "buscador", "Rojo", "flecha roja de arriba" }, NoDebe = new[] { "abajo", "amarilla" }, Por = "IsUp + BackHeld = ToggleSearch" },
            new Regla { Paso = 9, Debe = new[] { "flechas", "verde", "rojo borra", "nombre" }, NoDebe = new[] { "amarillas" }, Por = "en el buscador las flechas mueven, IsOK escribe, IsBack = Backspace" },
            new Regla { Paso = 10, Debe = new[] { "ayuda", "Rojo", "flecha de abajo", "estrella" }, NoDebe = new[] { "arriba", "amarilla" }, Por = "IsDown + BackHeld = AbreAsistente (ROJO + ABAJO)" },
        };
        // lo que NUNCA debe decir ningun paso: combinaciones del dueno (ROJO + arriba/abajo 5 s: vetar, saltar, Ctrl+F3) y cosas que no son ciertas
        private static readonly string[] Prohibidas = { "Ctrl", "F3", "5 s", "vetar", "veta", "saltar", "SALTAR", "oculta", "mantenimiento", "gratis" };

        private static RocolaOsGuiaItem[] it = new RocolaOsGuiaItem[48];
        private static int Cuenta(double u, float ge) { return RocolaOsGuia.Arma(u, ge, it); }
        private static bool Esta(int n, int id, out float alfa) { alfa = 0f; bool si = false; for (int i = 0; i < n; i++) if (it[i].Id == id) { si = true; alfa = Math.Max(alfa, it[i].A); } return si; }
        private static float AlfaDe(int n, int id) { float a; Esta(n, id, out a); return a; }
        private static bool X(int n, int id, out float x) { x = 0; for (int i = 0; i < n; i++) if (it[i].Id == id) { x = it[i].X; return true; } return false; }
        private static bool Y(int n, int id, out float y) { y = 0; for (int i = 0; i < n; i++) if (it[i].Id == id) { y = it[i].Y; return true; } return false; }

        private static int Corre(string[] args)
        {
            // ------------------------------------------------ los pasos y sus textos
            Si(RocolaOsGuia.Pasos == 11 && RocolaOsGuia.Titulos.Length == 11 && RocolaOsGuia.Explica.Length == 11, "son 11 pasos, cada uno con su titulo y su explicacion");
            for (int p = 0; p < RocolaOsGuia.Pasos; p++)
            {
                string txt = RocolaOsGuia.Titulos[p] + " " + RocolaOsGuia.Explica[p];
                Regla r = Reglas[p];
                bool todas = true; string falta = "";
                foreach (string d in r.Debe) if (txt.IndexOf(d, StringComparison.Ordinal) < 0) { todas = false; falta += " «" + d + "»"; }
                Si(todas, "paso " + (p + 1) + ": el texto dice lo que hace el codigo (" + r.Por + ")" + (falta.Length > 0 ? "; le falta" + falta : ""));
                bool ninguna = true; string sobra = "";
                foreach (string d in r.NoDebe) if (txt.IndexOf(d, StringComparison.Ordinal) >= 0) { ninguna = false; sobra += " «" + d + "»"; }
                foreach (string d in Prohibidas) if (txt.IndexOf(d, StringComparison.Ordinal) >= 0) { ninguna = false; sobra += " «" + d + "»"; }
                Si(ninguna, "paso " + (p + 1) + ": el texto no dice nada que no haga el boton" + (sobra.Length > 0 ? " (dice" + sobra + ")" : ""));
                int palabras = txt.Split(new[] { ' ', '\u00a0' }, StringSplitOptions.RemoveEmptyEntries).Length;
                double esperado = Math.Min(7.0, Math.Max(4.5, palabras / 2.0 + 1.5)) * 1000.0;
                Si(Math.Abs(RocolaOsGuia.Dur[p] - esperado) < 1 && RocolaOsGuia.Dur[p] >= 4500 && RocolaOsGuia.Dur[p] <= 7000, "paso " + (p + 1) + ": " + palabras + " palabras, " + (RocolaOsGuia.Dur[p] / 1000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s (de 4,5 a 7 s para leerlo despacio)");
            }
            Si(RocolaOsGuia.TotalMs > 60000 && RocolaOsGuia.TotalMs < 80000, "la guia entera dura " + (RocolaOsGuia.TotalMs / 1000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s");
            Si(RocolaOsGuia.PasoDe(0) == 0 && RocolaOsGuia.PasoDe(RocolaOsGuia.TotalMs - 1) == RocolaOsGuia.Pasos - 1 && RocolaOsGuia.PasoDe(RocolaOsGuia.Ini[4] + 10) == 4, "PasoDe da el paso en que va el reloj");
            Si(Math.Abs(RocolaOsGuia.InicioDelPaso(RocolaOsGuia.Ini[6] + 3000) - RocolaOsGuia.Ini[6]) < 1e-6, "al taparla «lo mas pedido» el reloj vuelve al principio del paso en que iba");

            // el paso 1 dice lo que da cada moneda de verdad (Form1.CreditsPerCoin: hoy 4): con 1 «un credito», con 4 «4 creditos: 4 canciones»; y el numero de la animacion es el mismo
            foreach (int c in new[] { 1, 4 })
            {
                string t1 = RocolaOsGuia.Titulos[0] + " " + RocolaOsGuia.Texto1(c);
                bool dice = c == 1 ? RocolaOsGuia.Texto1(c).Contains("un crédito") && !RocolaOsGuia.Texto1(c).Contains("1 ") : RocolaOsGuia.Texto1(c).Contains(c + " créditos") && RocolaOsGuia.Texto1(c).Replace('\u00a0', ' ').Contains(c + " canciones");
                int pal = t1.Split(new[] { ' ', '\u00a0' }, StringSplitOptions.RemoveEmptyEntries).Length;
                Si(dice && pal == (RocolaOsGuia.Titulos[0] + " " + RocolaOsGuia.Explica[0]).Split(new[] { ' ', '\u00a0' }, StringSplitOptions.RemoveEmptyEntries).Length, c + " credito(s) por moneda: el paso 1 dice «" + RocolaOsGuia.Texto1(c) + "» (mismas palabras: mismo tiempo)");
                RocolaOsGuia.Creditos = c;
                SKBitmap[] bc = RocolaOsGuia.Hornea(1f, Rocola.Nativo.Letras.Resuelve("Trebuchet MS"));
                SKBitmap[] b1 = null;
                RocolaOsGuia.Creditos = 1; b1 = RocolaOsGuia.Hornea(1f, Rocola.Nativo.Letras.Resuelve("Trebuchet MS"));
                bool igual = true; int w = bc[RocolaOsGuia.DISP1].Width, h = bc[RocolaOsGuia.DISP1].Height;
                unsafe { uint* q = (uint*)bc[RocolaOsGuia.DISP1].GetPixels().ToPointer(); uint* r = (uint*)b1[RocolaOsGuia.DISP1].GetPixels().ToPointer(); for (int i = 0; i < w * h; i++) if (q[i] != r[i]) { igual = false; break; } }
                Si(igual == (c == 1), c + " credito(s) por moneda: el numero que sube en la animacion " + (c == 1 ? "es 1" : "es " + c + " (distinto del de 1)"));
                foreach (SKBitmap b in bc) if (b != null) b.Dispose();
                foreach (SKBitmap b in b1) if (b != null) b.Dispose();
            }
            RocolaOsGuia.Creditos = 1;

            // ------------------------------------------------ lo que hace el dibujo (la mano aprieta lo que dice el texto)
            // paso 3 (flechas amarillas): con la derecha apretada el marco se mueve de columna y la pagina NO cambia (nunca sale la pagina 2); sin flechas rojas apretadas
            {
                double ini = RocolaOsGuia.Ini[2]; bool marcoSeMueve = false, paginaCambia = false, rojaApretada = false, amarillaApretada = false; float x0, x1 = 0;
                int n0 = Cuenta(ini + 1000, 1f); X(n0, RocolaOsGuia.MARCO, out x0);
                for (double t = 0; t < RocolaOsGuia.Dur[2]; t += 50)
                {
                    int n = Cuenta(ini + t, 1f);
                    if (Esta(n, RocolaOsGuia.CAB_A2, out _)) paginaCambia = true;
                    if (Esta(n, RocolaOsGuia.FL_ON, out _) || Esta(n, RocolaOsGuia.FL_ON + 1, out _)) rojaApretada = true;
                    if (Esta(n, RocolaOsGuia.FL_ON + 2, out _) || Esta(n, RocolaOsGuia.FL_ON + 3, out _)) amarillaApretada = true;
                    if (X(n, RocolaOsGuia.MARCO, out x1) && Math.Abs(x1 - x0) > 20) marcoSeMueve = true;
                }
                Si(amarillaApretada && !rojaApretada, "paso 3: la mano aprieta solo flechas amarillas");
                Si(marcoSeMueve && !paginaCambia, "paso 3: el marco va de disco en disco y la pagina no cambia");
            }
            // paso 4 (flechas rojas): arriba sube a la pagina 2 (la reja nueva), abajo regresa a la 1; el marco no se mueve por la pared
            {
                double ini = RocolaOsGuia.Ini[3]; bool subio = false, volvio = false, arribaApretada = false, abajoApretada = false, amarilla = false; bool despuesDeArriba = false;
                for (double t = 0; t < RocolaOsGuia.Dur[3]; t += 50)
                {
                    int n = Cuenta(ini + t, 1f);
                    if (Esta(n, RocolaOsGuia.FL_ON, out _)) arribaApretada = true;
                    if (Esta(n, RocolaOsGuia.FL_ON + 1, out _)) abajoApretada = true;
                    if (Esta(n, RocolaOsGuia.FL_ON + 2, out _) || Esta(n, RocolaOsGuia.FL_ON + 3, out _)) amarilla = true;
                    float p2 = AlfaDe(n, RocolaOsGuia.CAB_A2), p1 = AlfaDe(n, RocolaOsGuia.CAB_A1);
                    if (p2 > .97f && arribaApretada && !abajoApretada) { subio = true; despuesDeArriba = true; }
                    if (despuesDeArriba && abajoApretada && p1 > .97f && p2 < .03f) volvio = true;
                }
                Si(arribaApretada && abajoApretada && !amarilla, "paso 4: la mano aprieta la flecha roja de arriba y despues la de abajo");
                Si(subio, "paso 4: con la flecha roja de ARRIBA sale la pagina 2 («pagina 2 de 40»: la siguiente)");
                Si(volvio, "paso 4: con la flecha roja de ABAJO vuelve la pagina 1 (la anterior)");
            }
            // paso 5 con el menu del rojo: la tira de letras queda por debajo del letrero de «ENTRAR / PONER» (el recuadro del letrero va de 106 a 132 del boton)
            {
                bool antes = RocolaOsGuia.MenuRojo; RocolaOsGuia.MenuRojo = true;
                float letrero = 0f, tira = 0f; int n = Cuenta(RocolaOsGuia.Ini[4] + 4600, 1f);
                for (int i = 0; i < n; i++) { if (it[i].Id == RocolaOsGuia.VERDE || it[i].Id == RocolaOsGuia.VERDE_ON) letrero = it[i].Y + 64f * it[i].SY; if (it[i].Id == RocolaOsGuia.LETRAS) tira = it[i].Y - 15f * it[i].SY; }   // (X, Y: el centro; el boton mide 136 y la tira 30)
                Si(letrero > 0f && tira >= letrero, "paso 5: la tira de letras no se pega a «ENTRAR / PONER» (tira en " + tira + ", el letrero acaba en " + letrero + ")");
                RocolaOsGuia.MenuRojo = antes;
            }
            // paso 5 (salta de letra): el rojo redondo apretado ANTES de la flecha amarilla de la derecha, y con eso la letra B
            {
                double ini = RocolaOsGuia.Ini[4]; bool rojoAntes = false, ok = false, letraB = false; bool rojoOn = false; float xa = 0, xb = 0;
                for (double t = 0; t < RocolaOsGuia.Dur[4]; t += 50)
                {
                    int n = Cuenta(ini + t, 1f);
                    if (Esta(n, RocolaOsGuia.ROJO_ON, out _)) rojoOn = true;
                    if (Esta(n, RocolaOsGuia.FL_ON + 3, out _)) { ok = true; if (rojoOn) rojoAntes = true; }
                    if (AlfaDe(n, RocolaOsGuia.CAB_B1) > .97f) letraB = true;
                    float x; if (t == 500 && X(n, RocolaOsGuia.LETRA_SEL, out x)) xa = x;
                    if (AlfaDe(n, RocolaOsGuia.CAB_B1) > .97f && X(n, RocolaOsGuia.LETRA_SEL, out x)) xb = x;
                }
                Si(ok && rojoAntes, "paso 5: el boton rojo redondo ya esta apretado cuando se aprieta la flecha amarilla");
                Si(letraB && xb - xa > 20, "paso 5: cambia la letra (A -> B) y la marca del abecedario avanza una letra");
            }
            // paso 6 y 7: el verde abre el disco, las flechas rojas mueven la cancion, el verde la pide y el rojo redondo regresa a la pared
            {
                double ini = RocolaOsGuia.Ini[5]; bool abre = false, abajo = false, verdeAntes = false; float f0 = 0, f1 = 0; bool vOn = false;
                for (double t = 0; t < RocolaOsGuia.Dur[5]; t += 50)
                {
                    int n = Cuenta(ini + t, 1f); float y;
                    if (Esta(n, RocolaOsGuia.VERDE_ON, out _)) vOn = true;
                    if (AlfaDe(n, RocolaOsGuia.LISTA) > .97f && vOn) abre = true;
                    if (Esta(n, RocolaOsGuia.FL_ON + 1, out _) && abre) abajo = true;
                    if (abre) { for (int i = 0; i < n; i++) if (it[i].Id == RocolaOsGuia.FILA) { y = it[i].Y; if (f0 == 0) f0 = y; f1 = y; } }
                }
                verdeAntes = vOn;
                Si(verdeAntes && abre, "paso 6: el verde abre el disco (sale la lista de canciones)");
                Si(abajo && f1 - f0 > 20, "paso 6: la flecha roja de abajo baja la seleccion a la siguiente cancion");
                double ini2 = RocolaOsGuia.Ini[6]; bool pedida = false, regresa = false, rojoRegresa = false; bool listaSigue = true;
                for (double t = 0; t < RocolaOsGuia.Dur[6]; t += 50)
                {
                    int n = Cuenta(ini2 + t, 1f);
                    if (Esta(n, RocolaOsGuia.VERDE_ON, out _)) { /* el verde se aprieta con la lista abierta */ listaSigue = AlfaDe(n, RocolaOsGuia.LISTA) > .9f; }
                    if (AlfaDe(n, RocolaOsGuia.VISTO) > .97f) pedida = true;
                    if (Esta(n, RocolaOsGuia.ROJO_ON, out _)) rojoRegresa = true;
                    if (rojoRegresa && AlfaDe(n, RocolaOsGuia.REJA) > .97f && AlfaDe(n, RocolaOsGuia.LISTA) < .03f) regresa = true;
                }
                Si(pedida && listaSigue, "paso 7: el verde, con el disco abierto, pide la cancion (sale «Pedida», cuesta un credito)");
                Si(rojoRegresa && regresa, "paso 7: el rojo redondo regresa a la pared (se cierra el disco)");
            }
            // paso 9 y 11: rojo mantenido y flecha roja: arriba abre el buscador, abajo abre la ayuda (la estrella); nunca al reves
            {
                bool buscadorConArriba = false, ayudaConAbajo = false, cruzado = false; bool rojoOn = false;
                double ini = RocolaOsGuia.Ini[8];
                for (double t = 0; t < RocolaOsGuia.Dur[8]; t += 50)
                {
                    int n = Cuenta(ini + t, 1f);
                    if (Esta(n, RocolaOsGuia.ROJO_ON, out _)) rojoOn = true;
                    if (Esta(n, RocolaOsGuia.FL_ON, out _) && rojoOn) buscadorConArriba = true;
                    if (Esta(n, RocolaOsGuia.FL_ON + 1, out _)) cruzado = true;
                    if (Esta(n, RocolaOsGuia.ESTRELLA, out _)) cruzado = true;
                }
                rojoOn = false; ini = RocolaOsGuia.Ini[10];
                for (double t = 0; t < RocolaOsGuia.Dur[10]; t += 50)
                {
                    int n = Cuenta(ini + t, 1f);
                    if (Esta(n, RocolaOsGuia.ROJO_ON, out _)) rojoOn = true;
                    if (Esta(n, RocolaOsGuia.FL_ON + 1, out _) && rojoOn) ayudaConAbajo = true;
                    if (Esta(n, RocolaOsGuia.FL_ON, out _) || Esta(n, RocolaOsGuia.BUSCA0, out _)) cruzado = true;
                }
                Si(buscadorConArriba, "paso 9: rojo redondo apretado y flecha roja de ARRIBA abren el buscador");
                Si(ayudaConAbajo, "paso 11: rojo redondo apretado y flecha roja de ABAJO abren la ayuda");
                Si(!cruzado, "ni el buscador sale con la flecha de abajo ni la ayuda con la de arriba");
            }
            // paso 10: se escribe con las flechas y el verde en el teclado de la 54 (las cuatro flechas mueven el cursor desde la Q; el verde pone la letra). (la 57: antes era el ABC de F14)
            {
                double ini = RocolaOsGuia.Ini[9]; bool der = false, aba = false, arr = false, izq = false, verde = false, b1 = false, b2 = false; float xa = 0, ya = 0, xb = 0, yb = 0, xB = 0, yB = 0; bool amarillaOrojaSolas = true;
                for (double t = 0; t < RocolaOsGuia.Dur[9]; t += 50)
                {
                    int n = Cuenta(ini + t, 1f); float x;
                    if (Esta(n, RocolaOsGuia.FL_ON + 3, out _)) der = true;
                    if (Esta(n, RocolaOsGuia.FL_ON + 1, out _)) aba = true;
                    if (Esta(n, RocolaOsGuia.FL_ON + 0, out _)) arr = true;
                    if (Esta(n, RocolaOsGuia.FL_ON + 2, out _)) izq = true;
                    if (Esta(n, RocolaOsGuia.VS_ON, out _)) verde = true;
                    if (AlfaDe(n, RocolaOsGuia.BUSCA1) > .97f) b1 = true;
                    if (AlfaDe(n, RocolaOsGuia.BUSCA2) > .97f) b2 = true;
                    if (t == 500 && X(n, RocolaOsGuia.TECLA_SEL, out x)) { xa = x; Y(n, RocolaOsGuia.TECLA_SEL, out ya); }
                    if (AlfaDe(n, RocolaOsGuia.BUSCA1) > .97f && AlfaDe(n, RocolaOsGuia.BUSCA2) < .03f && X(n, RocolaOsGuia.TECLA_SEL, out x) && xB == 0) { xB = x; Y(n, RocolaOsGuia.TECLA_SEL, out yB); }
                    if (AlfaDe(n, RocolaOsGuia.BUSCA2) > .97f && X(n, RocolaOsGuia.TECLA_SEL, out x)) { xb = x; Y(n, RocolaOsGuia.TECLA_SEL, out yb); }
                    if (Esta(n, RocolaOsGuia.RS_ON, out _)) amarillaOrojaSolas = false;
                }
                Si(der && aba && arr && izq && verde && b1 && b2, "paso 10: con las cuatro flechas y el verde se escribe «B» y despues «Be» (sale la sugerencia)");
                // las teclas del dibujo estan cada 23,2 de ancho y 23 de alto; la fila ZXCVBNM va corrida 1,5 teclas: la B queda 5,5 teclas a la derecha de la Q y la E 2
                Si(Math.Abs(xB - xa - 5.5f * 23.2f) < 4 && Math.Abs(yB - ya - 2 * 23f) < 4, "paso 10: para la «B» el cursor baja dos filas desde la Q y llega a la B del teclado de la 54");
                Si(Math.Abs(xb - xa - 2 * 23.2f) < 4 && Math.Abs(yb - ya) < 4, "paso 10: para la «E» el cursor sube otra vez a la fila de la Q y llega a la E antes de escribir «Be»");
                Si(amarillaOrojaSolas, "paso 10: el rojo no se aprieta (solo se dice que borra)");
            }
            // (la 59, ERRORES-59 punto 30) el paso 10 HECHO EN EL TECLADO DE VERDAD: las flechas y el verde que aprieta la mano, en el orden en que se ven, se le dan a un buscador de la
            // rocola (el de las portadas, el del bar: Form1.RocolaOsTecladoGuia, con la MISMA funcion de las flechas, MoveSel) a cuatro medidas de pantalla. Despues de cada flecha el cursor
            // del dibujo debe estar en la misma tecla que el de verdad, y con los dos verdes se escribe la B y la E. (Hasta la 58, desde la B la guia subia guardando el numero de tecla -a la G-
            // y la rocola sube a la tecla mas cercana -a la H-: la guia escribia «BR».)
            {
                double ini = RocolaOsGuia.Ini[9];
                // lo que aprieta la mano, en orden: cada vez que se enciende una flecha (0 arriba, 1 abajo, 2 izquierda, 3 derecha) o el verde (4), y cuando
                List<int> que = new List<int>(); List<double> cuando = new List<double>(); int antes = -1;
                for (double t = 0; t < RocolaOsGuia.Dur[9]; t += 10)
                {
                    int n = Cuenta(ini + t, 1f), ahora = -1;
                    for (int d = 0; d < 4; d++) if (Esta(n, RocolaOsGuia.FL_ON + d, out _)) ahora = d;
                    if (Esta(n, RocolaOsGuia.VS_ON, out _)) ahora = 4;
                    if (ahora >= 0 && ahora != antes) { que.Add(ahora); cuando.Add(t); }
                    antes = ahora;
                }
                // donde dibuja el cursor la guia despues de cada flecha (el movimiento dura 0,2 s desde 0,05 s despues de encenderse la flecha), en fila y columna del teclado de la 54
                // (las teclas del dibujo cada 23,2 de ancho y 23 de alto, desde la Q; la fila ZXCVBNM corrida 1,5 teclas)
                float xq = 0, yq = 0; { int n = Cuenta(ini + 500, 1f); X(n, RocolaOsGuia.TECLA_SEL, out xq); Y(n, RocolaOsGuia.TECLA_SEL, out yq); }
                int[] filaD = new int[que.Count], colD = new int[que.Count];
                string flechas = "";
                for (int i = 0; i < que.Count; i++)
                {
                    flechas += que[i] == 0 ? "arriba " : que[i] == 1 ? "abajo " : que[i] == 2 ? "izquierda " : que[i] == 3 ? "derecha " : "VERDE ";
                    if (que[i] == 4) continue;
                    int n = Cuenta(ini + cuando[i] + 280, 1f); float x, y;
                    X(n, RocolaOsGuia.TECLA_SEL, out x); Y(n, RocolaOsGuia.TECLA_SEL, out y);
                    filaD[i] = 1 + (int)Math.Round((y - yq) / 23f);
                    colD[i] = (int)Math.Round((x - xq) / 23.2f - (filaD[i] == 3 ? 1.5f : 0f));
                }
                int nFlechas = 0, nVerdes = 0; foreach (int q in que) if (q == 4) nVerdes++; else nFlechas++;
                Si(nVerdes == 2 && nFlechas == RocolaOsGuia.MueveEscribe.Length && RocolaOsGuia.TeclasEscribe.Length == 2 * (nFlechas + 1),
                    "paso 10: la mano aprieta " + nFlechas + " flechas y 2 veces el verde: " + flechas.Trim());
                // las medidas del buscador en la rocola (la pantalla menos 86 de alto: Form1.Biblioteca.cs SearchOverlayRect): 1024x768, 1280x1024 (el bar), 1920x1080 y 800x600
                foreach (int[] wh in new[] { new[] { 1024, 682 }, new[] { 1280, 938 }, new[] { 1920, 994 }, new[] { 800, 514 } })
                {
                    Form1.RocolaOsTecladoGuia tk = new Form1.RocolaOsTecladoGuia(wh[0], wh[1]);
                    string escrito = "", ruta = tk.Letra, distinta = "";
                    for (int i = 0; i < que.Count && tk.Falla == null; i++)
                    {
                        if (que[i] == 4) { escrito += tk.Letra; ruta += "(verde)"; continue; }
                        tk.Flecha(que[i] == 2 ? -1 : que[i] == 3 ? 1 : 0, que[i] == 0 ? -1 : que[i] == 1 ? 1 : 0);
                        ruta += " " + tk.Letra;
                        if ((tk.Fila != filaD[i] || tk.Columna != colD[i]) && distinta.Length == 0)
                            distinta = "; en la flecha " + (i + 1) + " la rocola va a la fila " + tk.Fila + " tecla " + tk.Columna + " y la guia dibuja la fila " + filaD[i] + " tecla " + colD[i];
                    }
                    Si(tk.Falla == null && distinta.Length == 0 && escrito == "BE", "paso 10 en el teclado de verdad (el buscador de " + wh[0] + "x" + wh[1] + "): pasa por " + ruta
                        + " y escribe «" + escrito + "» (debe ser «BE»), con el cursor del dibujo en la misma tecla" + (tk.Falla != null ? " (" + tk.Falla + ")" : distinta));
                }
            }
            // paso 8: la cola (tres creditos se eligen de una vez, la primera suena y las otras esperan su lugar 1 y 2)
            {
                double ini = RocolaOsGuia.Ini[7]; bool suena = false, c2 = false, c3 = false, creditos3 = false, creditos0 = false;
                for (double t = 0; t < RocolaOsGuia.Dur[7]; t += 50)
                {
                    int n = Cuenta(ini + t, 1f);
                    if (AlfaDe(n, RocolaOsGuia.DISP3) > .97f) creditos3 = true;
                    if (AlfaDe(n, RocolaOsGuia.DISP0) > .97f) creditos0 = true;
                    if (AlfaDe(n, RocolaOsGuia.TARJ_SUENA) > .97f) suena = true;
                    if (AlfaDe(n, RocolaOsGuia.COLA2) > .97f) c2 = true;
                    if (AlfaDe(n, RocolaOsGuia.COLA3) > .97f) c3 = true;
                }
                Si(creditos3 && suena && c2 && c3 && creditos0, "paso 8: con 3 creditos suena la primera y las otras dos se forman en la cola, y los creditos se acaban");
            }

            // ------------------------------------------------ que todo cabe en el cuadro y no desborda
            bool cabe = true, ids = true, alfas = true; int maxN = 0; string donde = "";
            for (double u = 0; u < RocolaOsGuia.TotalMs; u += 25)
                for (float ge = 1f; ge >= .5f; ge -= .5f)
                {
                    int n = Cuenta(u, ge); if (n > maxN) maxN = n;
                    for (int i = 0; i < n; i++)
                    {
                        int id = it[i].Id; if (id < 0 || id >= RocolaOsGuia.N) { ids = false; continue; }
                        if (it[i].A < 0f || it[i].A > 1f) alfas = false;
                        float w = RocolaOsGuia.Wd[id] * it[i].SX, h = RocolaOsGuia.Ht[id] * it[i].SY;
                        bool dentro = it[i].X - w / 2 >= -2 && it[i].X + w / 2 <= RocolaOsGuia.PW + 2 && it[i].Y - h / 2 >= -2 - (id >= RocolaOsGuia.MANO_PINZA && id <= RocolaOsGuia.MANO_DEDO ? 120 : 0) && it[i].Y + h / 2 <= RocolaOsGuia.PH + 2 + (id >= RocolaOsGuia.MANO_PINZA && id <= RocolaOsGuia.MANO_DEDO ? 120 : 0);
                        if (!dentro) { cabe = false; donde = "id " + id + " a los " + (int)u + " ms"; }
                    }
                }
            Si(ids && alfas, "todos los dibujos puestos son de la lista y con alfa de 0 a 1");
            Si(cabe, "ningun dibujo se sale del cuadro (las manos pueden entrar de abajo)" + (cabe ? "" : ": " + donde));
            Si(maxN <= 30, "como mucho " + maxN + " dibujos por cuadro (el arreglo tiene 48)");

            // ------------------------------------------------ memoria: lo horneado y lo que pide cada cuadro
            Si(RocolaOsGuia.Bytes(1f) <= 8L * 1024 * 1024, "los dibujos horneados a 1280x1024 ocupan " + (RocolaOsGuia.Bytes(1f) / 1048576.0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " MB (no pasan de 8)");
            Si(RocolaOsGuia.Bytes(.876f) <= 6L * 1024 * 1024, "a 1024x768 (escala 0,876: cabe con 30 px de aire a cada lado) ocupan " + (RocolaOsGuia.Bytes(.876f) / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB (a 1920x1080 la escala tambien es 1,0: lo mismo que a 1280x1024)");
            Si(RocolaOsGuia.Bytes(Form1.RocolaOsFv3GuiaEscalaPara(1024, 768)) <= 6L * 1024 * 1024, "a 1024x768 con la escala de verdad (" + Form1.RocolaOsFv3GuiaEscalaPara(1024, 768).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ") tambien");
            // (la 59, bug pantalla-2) la tarjeta no tapa el aviso del escaparate (el renglon que se turna va al pie de la columna de la derecha del cubo)
            foreach (int[] r in new int[][] { new[] { 1024, 768 }, new[] { 1280, 1024 }, new[] { 1920, 1080 }, new[] { 1280, 720 }, new[] { 800, 600 }, new[] { 1366, 768 } })
            {
                float es = Form1.RocolaOsFv3GuiaEscalaPara(r[0], r[1]), y = Form1.RocolaOsFv3GuiaArriba(r[0], r[1], es);
                float pie = Form1.ColumnaEscaparate(r[0], r[1]).Bottom;
                Si(y >= pie && y + RocolaOsGuia.PH * es <= r[1] - 13.9f && RocolaOsGuia.PW * es <= r[0] - 59.9f, "a " + r[0] + "x" + r[1] + " la tarjeta (escala " + es.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ", de " + y.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " a " + (y + RocolaOsGuia.PH * es).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + ") va debajo del aviso del escaparate (acaba en " + pie.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + ") y cabe en la pantalla");
            }
            Si(Form1.RocolaOsFv3GuiaEscalaPara(1280, 1024) == 1f && Form1.RocolaOsFv3GuiaEscalaPara(1920, 1080) == 1f && Form1.RocolaOsFv3GuiaArriba(1280, 1024, 1f) == Math.Min(1024 * .84f - RocolaOsGuia.PH / 2f, 1024 - 14f - RocolaOsGuia.PH), "a 1280x1024 (el bar) y a 1920x1080 la guia sale igual que antes (escala 1,0 y en el mismo sitio)");
            string fam = Rocola.Nativo.Letras.Resuelve("Trebuchet MS");
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            SKBitmap[] bm = RocolaOsGuia.Hornea(1f, fam);
            long ms = sw.ElapsedMilliseconds;
            bool todos = bm.Length == RocolaOsGuia.N; long bytes = 0; int vacios = 0;
            foreach (SKBitmap b in bm)
            {
                if (b == null) { todos = false; continue; }
                bytes += b.ByteCount;
                // cada dibujo tiene algo pintado (salvo los que son solo luz): se mira que no este todo transparente
                bool algo = false; IntPtr px = b.GetPixels(); int w = b.Width, h = b.Height;
                unsafe { uint* q = (uint*)px.ToPointer(); for (int i = 0; i < w * h && !algo; i += 7) if ((q[i] >> 24) != 0) algo = true; }
                if (!algo) vacios++;
            }
            Si(todos && vacios == 0, "se hornearon los " + RocolaOsGuia.N + " dibujos y ninguno quedo transparente del todo (" + ms + " ms, " + (bytes / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB)");
            foreach (SKBitmap b in bm) if (b != null) b.Dispose();
            // cero memoria por cuadro: se arma 3 000 cuadros y no se pide ni un byte
            Cuenta(1000, 1f); Cuenta(30000, 1f);
            long a0 = GC.GetAllocatedBytesForCurrentThread();
            for (int k = 0; k < 3000; k++) Cuenta((k * 37.3) % RocolaOsGuia.TotalMs, .8f);
            long pedido = GC.GetAllocatedBytesForCurrentThread() - a0;
            Si(pedido == 0, "armar 3 000 cuadros no pide memoria (" + pedido + " bytes)");

            Console.WriteLine(bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
