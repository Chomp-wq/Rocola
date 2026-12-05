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
            private void RocolaOsDosRenglones(AjusteLetra ajuste, string t, Rocola.Nativo.Letra f, float ancho, out string l1, out string resto)
            {
                l1 = t; resto = "";
                if (Mide(ajuste, t, f) <= ancho) return;
                int mejor = -1;
                for (int i = 1; i < t.Length; i++)
                {
                    if (t[i] != ' ') continue;
                    if (Mide(ajuste, t.Substring(0, i), f) <= ancho) mejor = i; else break;
                }
                if (mejor <= 0) return;
                l1 = t.Substring(0, mejor); resto = t.Substring(mejor + 1).TrimStart();
            }
            private static bool RocolaOsEsCuenta(string x)
            {
                return x.EndsWith(" canci\u00f3n") || x.EndsWith(" canciones") || x.EndsWith(" video") || x.EndsWith(" videos");
            }
            // g904: el texto de una tarjeta de resultados (rotulo, titulo, artista, duracion y marquitas); true = ya esta dibujado
            private bool RocolaOsCartaTexto(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, bool medio, bool sel, Rectangle cr, int tx, int tw, SearchItem it, string tipo, Color ctipo, string titulo, string sub, int posCola, bool suena, string qn)
            {
                if (rocolaOsLTit == null || !RocolaOsBuscadorLetra.Activa) return false;
                float s = rep.S;
                bool art = it.Kind == 0;
                Rocola.Nativo.Letra fTipo = art ? rocolaOsLArtTipo : rocolaOsLTipo, fTit = art ? rocolaOsLArtNom : rocolaOsLTit;
                int gap = Math.Max(2, Px(4, s)), hTipo = Alto(fTipo), hTit = Alto(fTit), hSub = Alto(rocolaOsLSub), hMarca = Alto(fnMarca) + 2;
                bool hayMarca = posCola > 0 || suena;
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
                string t1, t2;
                RocolaOsDosRenglones(ajuste, titulo, fTit, tw, out t1, out t2);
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
                    float mx = Math.Max(tx + Mide(ajuste, tipo, fTipo) + Px(8, s), tx + tw - (w1 + w2 - Px(6, s)));
                    int ym = y + (hLin - hMarca) / 2;
                    if (suena) mx = Marca(g, suave, ajuste, copia, medio, "\u25ba SONANDO", SonAmbar, mx, ym, hMarca, tx + tw);
                    if (posCola > 0) Marca(g, suave, ajuste, copia, medio, "EN COLA " + posCola, ColaVerde, mx, ym, hMarca, tx + tw);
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
                        LineaResaltada(g, suave, ajuste, copia, medio, t2, fTit, Color.White, tx, y + hTit / 2f, tw, qn);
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
