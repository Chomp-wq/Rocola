// LETRAS MAS GRANDES EN LAS TARJETAS DEL BUSCADOR (Rocola OS; peticion del dueno del 5-12-2026, con una foto del bar a 1280x1024: «a la gente les cuesta
// leer»; y «cuando se busca un artista [...] saldra que solo tiene un disco, mejor que ya no salga ese dato y aprovecha para hacer mas grande el nombre
// del artista y el texto Artista en esa casilla»). Funcion «buscador_letra», encendida de fabrica; apagada o sin ROCOLA_OS, las tarjetas de XP tal cual.
// La tarjeta ya tiene alto de sobra (106 px a la escala 1, y el texto ocupaba la mitad): se usa ese alto, sin cambiar el tamano ni el sitio de la tarjeta
// ni de la portada ni el ancho del texto, y sin cortar mas que antes:
//   1. ARTISTA: el rotulo (14 px a la escala 1) y el NOMBRE (23,5 px) en hasta DOS renglones, cortado por palabras («Los Tigres / del Norte»); los puntos
//      suspensivos solo en el segundo si ni asi cabe. Ya no lleva «N discos · M canciones». Con un solo renglon el bloque va centrado en el alto.
//   2. CANCION, ALBUM y lo demas: el TITULO (20,5 px) en hasta dos renglones, cortado por palabras; el renglon de abajo (15 px) solo para el artista; la
//      DURACION (o «N canciones») pasa a la derecha del renglon del rotulo, del tamano del rotulo y del color tenue de abajo. Con la marquita «SONANDO» o
//      «EN COLA» en ese rincon, la marquita se queda alli (a la derecha) y la duracion vuelve al final del renglon del artista, como en XP.
//   3. Subrayado de lo escrito palabra por palabra tambien en el segundo renglon; la tarjeta elegida desliza como cinta lo que aun no cabe en el ultimo
//      renglon (como XP). Las casillas «BUSCANDO EN SPOTIFY» no cambian.
// Todo se calcula al hornear la imagen de las tarjetas (nada por cuadro). Ganchos: g900 (hace las letras) y g904 (dibuja el texto de la tarjeta).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsBuscadorLetra
    {
        internal const string Funcion = "buscador_letra";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "letras mas grandes en las tarjetas de resultados del buscador y artistas sin la cuenta de discos (5-12-2026)",
                DeFabrica = true,
            });
        }
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(Funcion); } }
        // tamanos a la escala 1 (px): rotulo, titulo, renglon de abajo; y del artista: rotulo y nombre
        internal const float Tipo = 12f, Titulo = 20.5f, Sub = 15f, ArtistaTipo = 14f, ArtistaNombre = 23.5f;
    }

    // (6-12-2026, la 53, B11) EL CORTE EN DOS RENGLONES SIN MEDIR DE MAS. Para cortar se mide el texto hasta cada espacio, uno por uno, hasta el primero que no
    // cabe (Substring y medida por espacio: cuadratico en el largo del titulo), y eso se repetia en cada hornada de las tarjetas (dos o tres por tecla, con los mismos
    // titulos). Ahora lo ya cortado se recuerda (por la letra -su objeto: al cambiar la escala son otras y la memoria se vacia-, el modo, el ancho y el texto): cada
    // titulo se mide una vez. El corte en si es la cuenta de siempre. (Se probo buscar el espacio por mitades: los mismos cortes en 156 000 casos, pero solo un 4 %
    // menos de medidas y mas lento, porque mide los textos largos; no se quedo.) La orden --prueba-letra-cortes compara con la de antes y cuenta las medidas.
    internal sealed class RocolaOsCortes
    {
        internal struct Corte { internal string L1, Resto; }
        private readonly Dictionary<(object, int, float, string), Corte> memo = new Dictionary<(object, int, float, string), Corte>();
        internal const int Tope = 512;
        internal static long Medidas;   // (las pruebas) cuantas veces se midio un texto para cortar
        internal bool Busca(object letra, AjusteLetra ajuste, float ancho, string t, out Corte c)
        {
            lock (memo) return memo.TryGetValue((letra, (int)ajuste, ancho, t), out c);
        }
        internal void Limpia() { lock (memo) memo.Clear(); }
        internal void Guarda(object letra, AjusteLetra ajuste, float ancho, string t, string l1, string resto)
        {
            lock (memo)
            {
                if (memo.Count >= Tope) memo.Clear();
                memo[(letra, (int)ajuste, ancho, t)] = new Corte { L1 = l1, Resto = resto };
            }
        }
        // el primero (l1) es lo que cabe en 'ancho' hasta un espacio (el ultimo espacio hasta el que cabe, mirandolos en orden hasta el primero que no cabe); el resto,
        // lo demas sin los espacios de delante. Una sola palabra que no cabe: todo en l1. LA CUENTA DE SIEMPRE (la 52), tal cual: lo que se ahorra es no repetirla
        internal static void DosRenglones(string t, float ancho, Func<string, float> mide, out string l1, out string resto)
        {
            l1 = t; resto = "";
            Medidas++;
            if (mide(t) <= ancho) return;
            int mejor = -1;
            for (int i = 1; i < t.Length; i++)
            {
                if (t[i] != ' ') continue;
                Medidas++;
                if (mide(t.Substring(0, i)) <= ancho) mejor = i; else break;
            }
            if (mejor <= 0) return;
            l1 = t.Substring(0, mejor); resto = t.Substring(mejor + 1).TrimStart();
        }
    }

    public partial class Form1
    {
        private partial class SearchOverlay
        {
            private Rocola.Nativo.Letra rocolaOsLTipo, rocolaOsLTit, rocolaOsLSub, rocolaOsLDur, rocolaOsLArtTipo, rocolaOsLArtNom;

            private static void RocolaOsSuelta(ref Rocola.Nativo.Letra f) { if (f != null) { f.Dispose(); f = null; } }
            // g900: tras hacer las letras de XP, las de las tarjetas grandes (las de XP siguen para lo demas, como las casillas de espera)
            private void RocolaOsLetraGrande(float s)
            {
                RocolaOsSuelta(ref rocolaOsLTipo); RocolaOsSuelta(ref rocolaOsLTit); RocolaOsSuelta(ref rocolaOsLSub);
                RocolaOsSuelta(ref rocolaOsLDur); RocolaOsSuelta(ref rocolaOsLArtTipo); RocolaOsSuelta(ref rocolaOsLArtNom);
                rocolaOsCortes.Limpia();   // (las letras de antes ya no valen: lo cortado con ellas tampoco)
                if (!RocolaOsBuscadorLetra.Activa) return;
                rocolaOsLTipo = Letra(RocolaOsBuscadorLetra.Tipo * s, 10f, true, false);
                rocolaOsLTit = Letra(RocolaOsBuscadorLetra.Titulo * s, 13f, true, false);
                rocolaOsLSub = Letra(RocolaOsBuscadorLetra.Sub * s, 11f, false, false);
                rocolaOsLDur = Letra(RocolaOsBuscadorLetra.Tipo * s, 10f, false, false);
                rocolaOsLArtTipo = Letra(RocolaOsBuscadorLetra.ArtistaTipo * s, 11f, true, false);
                rocolaOsLArtNom = Letra(RocolaOsBuscadorLetra.ArtistaNombre * s, 15f, true, false);
            }
            // el texto en hasta dos renglones, por palabras: el primero (l1) es lo que cabe en 'ancho'; el resto (puede ser largo: se corta al dibujar). Una sola palabra que no cabe
            // se queda en un renglon (con puntos suspensivos).
            // (6-12-2026, la 53, B11) los cortes se recuerdan por letra, modo, ancho y texto (la imagen de las tarjetas se hornea dos o tres veces por tecla con los mismos
            // titulos) y, si no estan, el corte se busca por mitades entre los espacios (RocolaOsCortes.DosRenglones): LOS MISMOS CORTES que antes (--prueba-letra-cortes)
            private void RocolaOsDosRenglones(AjusteLetra ajuste, string t, Rocola.Nativo.Letra f, float ancho, out string l1, out string resto)
            {
                RocolaOsCortes.Corte c;
                if (rocolaOsCortes.Busca(f, ajuste, ancho, t, out c)) { l1 = c.L1; resto = c.Resto; return; }
                RocolaOsDosRenglonesMide(ajuste, t, f, ancho, out l1, out resto);
                rocolaOsCortes.Guarda(f, ajuste, ancho, t, l1, resto);
            }
            private void RocolaOsDosRenglonesMide(AjusteLetra ajuste, string t, Rocola.Nativo.Letra f, float ancho, out string l1, out string resto)
            {
                RocolaOsCortes.DosRenglones(t, ancho, delegate (string x) { return Mide(ajuste, x, f); }, out l1, out resto);
            }
            private readonly RocolaOsCortes rocolaOsCortes = new RocolaOsCortes();
            private static bool RocolaOsEsCuenta(string x)
            {
                return x.EndsWith(" canci\u00f3n") || x.EndsWith(" canciones") || x.EndsWith(" video") || x.EndsWith(" videos");
            }
            // (FV4, F22) que pastilla de la semana cabe junto al rotulo y a las de la cola: «9× ESTA SEMANA», si no «9× SEMANA», si no ninguna.
            // Solo se llama al hornear la tarjeta (la firma, RocolaOsCarta.Semana, dice cuando), no en cada cuadro.
            private string RocolaOsSemanaCabe(AjusteLetra ajuste, float s, string tipo, Rocola.Nativo.Letra fTipo, int tw, int posCola, bool suena, int semana)
            {
                float hueco = 2 * Px(9, s) + Px(6, s);
                float libre = tw - Mide(ajuste, tipo, fTipo) - Px(8, s) + Px(6, s);
                if (suena) libre -= Mide(ajuste, "\u25ba SONANDO", fnMarca) + hueco;
                if (posCola > 0) libre -= Mide(ajuste, "EN COLA " + posCola, fnMarca) + hueco;
                string t = RocolaOsSemanaTexto(semana);
                if (Mide(ajuste, t, fnMarca) + hueco <= libre) return t;
                t = RocolaOsSemanaCorto(semana);
                if (Mide(ajuste, t, fnMarca) + hueco <= libre) return t;
                return null;
            }
            // g904: el texto de una tarjeta de resultados (rotulo, titulo, artista, duracion y marquitas); true = ya esta dibujado
            private bool RocolaOsCartaTexto(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, bool medio, bool sel, Rectangle cr, int tx, int tw, SearchItem it, string tipo, Color ctipo, string titulo, string sub, int posCola, bool suena, string qn)
            {
                if (rocolaOsLTit == null || !RocolaOsBuscadorLetra.Activa) return false;
                float s = rep.S;
                bool art = it.Kind == 0;
                Rocola.Nativo.Letra fTipo = art ? rocolaOsLArtTipo : rocolaOsLTipo, fTit = art ? rocolaOsLArtNom : rocolaOsLTit;
                int gap = Math.Max(2, Px(4, s)), hTipo = Alto(fTipo), hTit = Alto(fTit), hSub = Alto(rocolaOsLSub), hMarca = Alto(fnMarca) + 2;
                int semana = it.Kind == 2 && it.TrackRef != null ? RocolaOsSemanaVeces(it.TrackRef.Path) : 0;   // (FV4, F22) «N× ESTA SEMANA»; apagada, 0
                string semTxt = semana > 0 ? RocolaOsSemanaCabe(ajuste, s, tipo, fTipo, tw, posCola, suena, semana) : null;   // (FV4, F22) la larga, la corta o ninguna: si no cabe, la tarjeta sale como sin ella
                bool hayMarca = posCola > 0 || suena || semTxt != null;
                // la duracion (o «N canciones») sale a la derecha del rotulo; con marquita, vuelve al final del renglon del artista
                string der = "", abajo = art ? "" : sub;
                if (!art && sub.Length > 0)
                {
                    string cand = sub; int k = sub.LastIndexOf(" \u00b7 ", StringComparison.Ordinal);
                    if (k >= 0) cand = sub.Substring(k + 3);
                    bool vale = false;
                    if (it.Kind == 1) vale = RocolaOsEsCuenta(cand);
                    else if (it.Kind == 2) { string dur = (GetDuracion != null) ? (GetDuracion(it) ?? "") : ""; vale = dur.Length > 0 && cand == dur; }
                    if (vale) { der = cand; abajo = k >= 0 ? sub.Substring(0, k) : ""; }
                }
                if (der.Length > 0 && (hayMarca || Mide(ajuste, tipo, fTipo) + Px(10, s) + Mide(ajuste, der, rocolaOsLDur) > tw)) { abajo = sub; der = ""; }
                if (der.Length > 0 && RocolaOsP1024.Chica) { abajo = sub; der = ""; }   // (la 55, EXT4) a 1024x768 la duracion (o «N canciones»), tan chica a la derecha del rotulo, va en el renglon de abajo con el artista: el titulo respira
                string t1, t2;
                RocolaOsDosRenglones(ajuste, titulo, fTit, tw, out t1, out t2);
                // (la 65) dos titulos que se verian iguales al cortarse: el ultimo renglon se corta por en medio (RocolaOs.Filtro65Pinta.cs); si no, tal cual
                string medio2 = RocolaOsF65CorteMedio(ajuste, fTit, tw, titulo, RocolaOsF65Gemela(it, titulo), t1, t2);
                if (medio2 != null && t2.Length == 0 && !(sel && Mide(ajuste, t1, fTit) > tw)) t1 = medio2;
                int hLin = hayMarca ? Math.Max(hTipo, hMarca) : hTipo;
                int total = hLin + gap + hTit * (t2.Length > 0 ? 2 : 1) + (abajo.Length > 0 ? gap + hSub : 0);
                int y = cr.Y + Math.Max(Px(5, s), (cr.Height - total) / 2);
                // el rotulo, la duracion y las marquitas
                Renglon(g, ajuste, copia, medio, tipo, fTipo, ctipo, tx, y + hLin / 2f, tw);
                if (der.Length > 0)
                {
                    float wd = Mide(ajuste, der, rocolaOsLDur);
                    Renglon(g, ajuste, copia, medio, der, rocolaOsLDur, TextoSub, tx + tw - wd - 1f, y + hLin / 2f, wd + 3f);
                }
                if (hayMarca)
                {
                    float w1 = suena ? Mide(ajuste, "\u25ba SONANDO", fnMarca) + 2 * Px(9, s) + Px(6, s) : 0f;
                    float w2 = posCola > 0 ? Mide(ajuste, "EN COLA " + posCola, fnMarca) + 2 * Px(9, s) + Px(6, s) : 0f;
                    float w3 = semTxt != null ? Mide(ajuste, semTxt, fnMarca) + 2 * Px(9, s) + Px(6, s) : 0f;   // (FV4, F22)
                    float mx = Math.Max(tx + Mide(ajuste, tipo, fTipo) + Px(8, s), tx + tw - (w1 + w2 + w3 - Px(6, s)));
                    int ym = y + (hLin - hMarca) / 2;
                    if (suena) mx = Marca(g, suave, ajuste, copia, medio, "\u25ba SONANDO", SonAmbar, mx, ym, hMarca, tx + tw);
                    if (posCola > 0) mx = Marca(g, suave, ajuste, copia, medio, "EN COLA " + posCola, ColaVerde, mx, ym, hMarca, tx + tw);
                    if (semTxt != null) Marca(g, suave, ajuste, copia, medio, semTxt, SemanaColor, mx, ym, hMarca, tx + tw);   // (FV4, F22)
                }
                y += hLin + gap;
                // el titulo: un renglon, o dos (el ultimo, como cinta en la tarjeta elegida si aun asi no cabe)
                if (t2.Length == 0)
                {
                    if (!(sel && Cinta(g, ajuste, t1, fTit, Color.White, tx, y + hTit / 2f, tw)))
                        LineaResaltada(g, suave, ajuste, copia, medio, t1, fTit, Color.White, tx, y + hTit / 2f, tw, qn);
                }
                else
                {
                    LineaResaltada(g, suave, ajuste, copia, medio, t1, fTit, Color.White, tx, y + hTit / 2f, tw, qn);
                    y += hTit;
                    if (!(sel && Cinta(g, ajuste, t2, fTit, Color.White, tx, y + hTit / 2f, tw)))
                        LineaResaltada(g, suave, ajuste, copia, medio, medio2 ?? t2, fTit, Color.White, tx, y + hTit / 2f, tw, qn);
                }
                y += hTit;
                if (abajo.Length > 0)
                {
                    y += gap;
                    if (!(sel && Cinta(g, ajuste, abajo, rocolaOsLSub, TextoSub, tx, y + hSub / 2f, tw)))
                        LineaResaltada(g, suave, ajuste, copia, medio, abajo, rocolaOsLSub, TextoSub, tx, y + hSub / 2f, tw, qn);
                }
                return true;
            }
        }
    }
}
