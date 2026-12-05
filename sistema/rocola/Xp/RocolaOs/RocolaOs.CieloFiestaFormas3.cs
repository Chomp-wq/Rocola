// EL CIELO VIVO DE ROCOLA OS, FIESTAS: LAS FORMAS DE LA MAQUETA APROBADA (4-12-2026, encargo F de la 49; OBRA_49/maquetas/fiestas/fuentes/deco.py).
// La misma malla plana de colores en los vertices de RocolaOs.CieloFiestaFormas.cs (sin texturas, ningun metodo reserva memoria por cuadro). Lo que se
// dibuja aqui es lo que la maqueta de las fiestas ensenaba: la guirnalda de pino de la Navidad (agujas, moños, arbolitos con foquitos, regalos), los
// banderines lisos en triangulo, y lo propio de cada fecha: murcielagos, fantasmas, calabazas, lapidas, telaranas y aranitas de Halloween; lapices,
// libros y manzanas del Maestro; cruces con flores y cohetes de la Santa Cruz; plumas y antifaces del Carnaval; mariposas monarca y ramas de jacaranda
// de la Primavera; hojas, banderitas y estrellas de cinco puntas. Cada forma cuesta unos pocos triangulos (los discos, de 6 a 8 lados).
using System;

namespace Rocola
{
    internal sealed partial class RocolaOsFiestaMalla
    {
        // ---- lo basico de esta tanda
        // un punto girado: (u, v) en el sistema del objeto (u a lo largo de su direccion, v de lado) a la pantalla
        private static void Gira(float cx, float cy, float ca, float sa, float u, float v, out float x, out float y) { x = cx + u * ca + v * -sa; y = cy + u * sa + v * ca; }
        // un poligono CONVEXO o de abanico desde su primer punto (lo que dibuja la maqueta con poly: 'n' puntos en x[], y[])
        internal void Abanico(float[] x, float[] y, int n, uint c)
        {
            if (n < 3) return;
            Hay((n - 2) * 3);
            for (int i = 1; i + 1 < n; i++) { P(x[0], y[0], c); P(x[i], y[i], c); P(x[i + 1], y[i + 1], c); }
        }
        private readonly float[] ax = new float[16], ay = new float[16];

        // ---- el banderin LISO en triangulo (de la cuerda cuelga la punta hacia abajo): el borde mas oscuro y el cuerpo, 2 triangulos
        internal void BanderinTri(float cx, float y0, float w, float h, uint rgb, float alfa, float sway)
        {
            float x0 = cx - w * 0.5f, x1 = cx + w * 0.5f, px = cx + sway * 0.3f;
            Tri(x0, y0, x1, y0, px, y0 + h, Con(Escala(rgb, 0.78f), alfa));
            float g = Math.Max(1f, w * 0.08f);
            Tri(x0 + g, y0 + 1f, x1 - g, y0 + 1f, px, y0 + h - g * 2f, Con(rgb, alfa));
        }
        // una banderita mexicana tricolor en su palito (de la cuerda de la guirnalda de Bandera)
        internal void BanderitaCuerda(float x, float y, float w, float h, uint verde, uint blanco, uint rojo, float alfa)
        {
            Linea(x, y, x, y + h * 1.25f, 1.2f, Con(0xC8BEAA, alfa));
            float t = w / 3f, x0 = x - w * 0.5f;
            Rect(x0, y, t, h, Con(verde, alfa)); Rect(x0 + t, y, t, h, Con(blanco, alfa)); Rect(x0 + 2f * t, y, t, h, Con(rojo, alfa));
            Elipse(x, y + h * 0.5f, Math.Max(0.6f, w * 0.07f), Math.Max(0.6f, w * 0.07f), Con(0x966E28, alfa), 6, 0f);
        }

        // ---- la guirnalda de pino
        // una aguja de pino: un triangulo fino desde (x, y) hacia el angulo 'a' con largo 'l'
        internal void Aguja(float x, float y, float a, float l, float ancho, uint c)
        {
            float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
            Tri(x - sa * ancho, y + ca * ancho, x + sa * ancho, y - ca * ancho, x + ca * l, y + sa * l, c);
        }
        // un moño rojo de Navidad: dos lazos, el nudo y las dos colas
        internal void Mono(float x, float y, float s, uint rgb, float alfa)
        {
            uint c = Con(rgb, alfa), o = Con(Escala(rgb, 0.8f), alfa);
            Tri(x, y, x - s, y - s * 0.55f, x - s * 0.9f, y + s * 0.5f, c);
            Tri(x, y, x + s, y - s * 0.55f, x + s * 0.9f, y + s * 0.5f, c);
            Tri(x, y, x - s * 0.25f, y + s * 1.1f, x - s * 0.55f, y + s * 1.5f, o); Tri(x, y, x + s * 0.25f, y + s * 1.1f, x + s * 0.55f, y + s * 1.5f, o);
            Elipse(x, y, s * 0.3f, s * 0.3f, Con(Escala(rgb, 0.7f), alfa), 6, 0f);
        }
        // una esfera de Navidad PEGADA a la guirnalda o colgada: el cuerpo oscuro, el claro un poco corrido, el brillo y el casquillo dorado
        internal void EsferaChica(float cx, float cy, float r, uint rgb, float alfa)
        {
            Elipse(cx, cy, r, r, Con(Escala(rgb, 0.72f), alfa), 8, 0f);
            Elipse(cx - r * 0.05f, cy - r * 0.05f, r * 0.88f, r * 0.88f, Con(rgb, alfa), 8, 0f);
            float b = r * 0.2f;
            Cuadro4(cx - r * 0.3f, cy - r * 0.5f, cx - r * 0.3f + b, cy - r * 0.32f, cx - r * 0.3f, cy - r * 0.14f, cx - r * 0.3f - b, cy - r * 0.32f, Con(Mezcla(rgb, 0xFFFFFF, 0.7f), 0.78f * alfa));
            Rect(cx - r * 0.22f, cy - r * 1.22f, r * 0.44f, r * 0.4f, Con(0xD6B046, alfa));
        }
        // una estrella de cinco puntas con su borde (la dorada de la guirnalda y de los arbolitos)
        internal void EstrellaOro(float cx, float cy, float r, uint rgb, float alfa)
        {
            Estrella(cx, cy, r, r * 0.45f, 5, 0f, Con(Escala(rgb, 0.8f), alfa));
            Estrella(cx, cy, r * 0.72f, r * 0.32f, 5, 0f, Con(rgb, alfa));
        }
        // un arbolito de Navidad (alto h, base en yb): tronco, tres pisos verdes, la nieve de la punta y la estrellita; los foquitos los pone quien lo llama
        // (PinoLuz da donde van)
        internal void Pino(float x, float yb, float h, float alfa, bool estrella)
        {
            float w = h * 0.62f;
            Rect(x - w * 0.07f, yb - h * 0.12f, w * 0.14f, h * 0.12f, Con(0x6E4628, alfa));
            Tri(x, yb - h * 0.50f, x + w * 0.5f, yb - h * 0.12f, x - w * 0.5f, yb - h * 0.12f, Con(0x126034, alfa));
            Tri(x, yb - h * 0.72f, x + w * 0.39f, yb - h * 0.34f, x - w * 0.39f, yb - h * 0.34f, Con(0x18783E, alfa));
            Tri(x, yb - h * 0.94f, x + w * 0.27f, yb - h * 0.56f, x - w * 0.27f, yb - h * 0.56f, Con(0x228C48, alfa));
            Tri(x, yb - h * 0.94f, x + w * 0.1f, yb - h * 0.8f, x - w * 0.1f, yb - h * 0.8f, Con(0xF0F6FF, 0.9f * alfa));
            if (estrella) Estrella(x, yb - h, h * 0.14f, h * 0.036f, 4, 0f, Con(0xFFD65A, alfa));
        }
        // el foquito k (de 0 a 6) de un arbolito: su sitio y su color (los mismos de la maqueta: rojo, dorado, blanco calido y celeste)
        internal static void PinoLuz(float x, float yb, float h, int k, int semilla, out float lx, out float ly, out uint col)
        {
            float w = h * 0.62f;
            ly = yb - h * (0.2f + 0.1f * k);
            lx = x + (RocolaOsCieloFiestas.Rnd(semilla, 40 + k) - 0.5f) * w * 0.55f * (1f - k / 9f);
            col = PinoCol[k & 3];
        }
        internal static readonly uint[] PinoCol = { 0xFFD678u, 0xFF5A46u, 0xFFF0C8u, 0x6EC8FFu };
        // un regalo (lado s, base en yb) con su cinta
        internal void Regalo(float cx, float yb, float s, uint rgb, float alfa)
        {
            Rect(cx - s * 0.5f, yb - s, s, s, Con(Escala(rgb, 0.8f), alfa));
            Rect(cx - s * 0.46f, yb - s * 0.96f, s * 0.92f, s * 0.92f, Con(rgb, alfa));
            uint cinta = Con(0xFFDC6E, alfa);
            Rect(cx - s * 0.08f, yb - s, s * 0.16f, s, cinta); Rect(cx - s * 0.5f, yb - s * 0.58f, s, s * 0.16f, cinta);
        }

        // las variantes LIGERAS (las guirnaldas llevan veinte de cada una: los discos de 8 lados y sin borde suave, unos 50 triangulos en vez de 200)
        internal void FarolitoL(float cx, float cy, float rx, float ry, uint rgb, float alfa)
        {
            uint c = Con(Escala(rgb, 0.85f), alfa), osc = Con(Escala(rgb, 0.55f), alfa);
            Elipse(cx, cy, rx, ry, c, 8, 0f);
            Elipse(cx, cy - ry * 0.1f, rx * 0.5f, ry * 0.6f, Con(Mezcla(rgb, 0xFFFFFF, 0.55f), 0.8f * alfa), 6, 0f);
            Rect(cx - rx * 0.45f, cy - ry - 1.4f, rx * 0.9f, 1.8f, osc);
            Rect(cx - rx * 0.4f, cy + ry - 0.6f, rx * 0.8f, 1.6f, osc);
        }
        internal void CorazonL(float cx, float cy, float s, uint rgb, float alfa)
        {
            uint c = Con(rgb, alfa); float r = s * 0.27f;
            Elipse(cx - s * 0.23f, cy - s * 0.14f, r, r, c, 8, 0f);
            Elipse(cx + s * 0.23f, cy - s * 0.14f, r, r, c, 8, 0f);
            Tri(cx - s * 0.49f, cy - s * 0.06f, cx + s * 0.49f, cy - s * 0.06f, cx, cy + s * 0.46f, c);
        }

        // ---- HALLOWEEN
        // una calabaza con luz (centro cx, cy; radio r): cuatro gajos, el del centro mas claro, el tallo y, si 'cara', los ojos y la boca de luz
        internal void Calabaza(float cx, float cy, float r, bool cara, float alfa)
        {
            Rect(cx - r * 0.08f, cy - r * 1.15f, r * 0.2f, r * 0.45f, Con(0x466E28, alfa));
            uint o = Con(0xD66410, alfa);
            Elipse(cx - r * 0.55f, cy, r * 0.55f, r * 0.9f, o, 8, 0f); Elipse(cx + r * 0.55f, cy, r * 0.55f, r * 0.9f, o, 8, 0f);
            Elipse(cx, cy, r * 0.5f, r * 0.9f, Con(0xF68216, alfa), 8, 0f);
            if (!cara) return;
            uint y = Con(0xFFE278, alfa);
            Tri(cx - r * 0.5f, cy - r * 0.2f, cx - r * 0.2f, cy - r * 0.2f, cx - r * 0.35f, cy - r * 0.5f, y);
            Tri(cx + r * 0.5f, cy - r * 0.2f, cx + r * 0.2f, cy - r * 0.2f, cx + r * 0.35f, cy - r * 0.5f, y);
            Cuadro4(cx - r * 0.5f, cy + r * 0.18f, cx + r * 0.5f, cy + r * 0.18f, cx + r * 0.3f, cy + r * 0.62f, cx - r * 0.3f, cy + r * 0.62f, y);
            uint d = Con(0xF68216, alfa);   // dos dientes (del color del gajo) sobre la boca
            Tri(cx - r * 0.25f, cy + r * 0.18f, cx - r * 0.1f, cy + r * 0.18f, cx - r * 0.18f, cy + r * 0.38f, d);
            Tri(cx + r * 0.1f, cy + r * 0.18f, cx + r * 0.25f, cy + r * 0.18f, cx + r * 0.18f, cy + r * 0.38f, d);
        }
        // un murcielago (centro cx, cy; envergadura de 3 s); 'aleteo' de 0 a 1 cierra o abre las alas
        internal void Murcielago(float cx, float cy, float s, uint rgb, float alfa, float aleteo)
        {
            uint c = Con(rgb, alfa);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float[] px = { 0f, 0.5f, 1.1f, 1.5f, 1.35f, 0.9f, 0.6f, 0.2f }, py = { -0.1f, -0.55f, -0.25f, -0.45f, 0.1f, 0f, 0.3f, 0.1f };
                for (int i = 0; i < 8; i++) { ax[i] = cx + lado * s * px[i]; ay[i] = cy + s * (py[i] - (1f - aleteo) * 0.35f * px[i]); }   // (con las alas cerradas las puntas suben)
                Abanico(ax, ay, 8, c);
            }
            Elipse(cx, cy, s * 0.28f, s * 0.38f, c, 8, 0f);
            Tri(cx - s * 0.22f, cy - s * 0.3f, cx - s * 0.1f, cy - s * 0.7f, cx, cy - s * 0.3f, c);
            Tri(cx + s * 0.22f, cy - s * 0.3f, cx + s * 0.1f, cy - s * 0.7f, cx, cy - s * 0.3f, c);
            uint ojo = Con(0xBEFF3C, alfa);
            Elipse(cx - s * 0.1f, cy - s * 0.08f, Math.Max(0.5f, s * 0.05f), Math.Max(0.5f, s * 0.05f), ojo, 6, 0f);
            Elipse(cx + s * 0.1f, cy - s * 0.08f, Math.Max(0.5f, s * 0.05f), Math.Max(0.5f, s * 0.05f), ojo, 6, 0f);
        }
        // un fantasmita (centro cx, cy; ancho de 1,2 s): la cabeza redonda, el cuerpo con el borde en picos y la cara
        internal void Fantasma(float cx, float cy, float s, float alfa)
        {
            uint c = Con(0xF0F4FF, alfa), cara = Con(0x281E46, alfa);
            Elipse(cx, cy - s * 0.1f, s * 0.6f, s * 0.6f, c, 10, 0f);
            Rect(cx - s * 0.6f, cy - s * 0.1f, s * 1.2f, s * 0.65f, c);
            for (int i = 0; i < 4; i++) Tri(cx - s * 0.6f + s * 0.3f * i * 1f, cy + s * 0.55f, cx - s * 0.6f + s * 0.3f * (i + 1), cy + s * 0.55f, cx - s * 0.45f + s * 0.3f * i, cy + s, c);
            Rect(cx - s * 0.3f, cy - s * 0.3f, s * 0.12f, s * 0.3f, cara); Rect(cx + s * 0.18f, cy - s * 0.3f, s * 0.12f, s * 0.3f, cara);
            Elipse(cx, cy + s * 0.2f, s * 0.1f, s * 0.14f, cara, 6, 0f);
        }
        private static readonly float[] TelaranaFr = { 0.3f, 0.55f, 0.8f, 1f };   // (revision 51, E2) una sola vez, no un arreglo por llamada
        // una esquina de telarana (en (x, y); esp = 1 hacia la derecha, -1 hacia la izquierda; radio r): siete rayos y cuatro arcos
        internal void Telarana(float x, float y, float r, float esp, float alfa)
        {
            uint c = Con(0xE8ECF4, alfa);
            float g = 1.1f;
            for (int k = 0; k <= 6; k++) { float t = k * 0.2618f; Linea(x, y, x + esp * r * (float)Math.Cos(t), y + r * (float)Math.Sin(t), g, c); }
            float[] fr = TelaranaFr;
            for (int q = 0; q < 4; q++)
            {
                float px = 0, py = 0;
                for (int k = 0; k <= 6; k++)
                {
                    float t = k * 0.2618f, xx = x + esp * r * fr[q] * (float)Math.Cos(t), yy = y + r * fr[q] * (float)Math.Sin(t);
                    if (k > 0) Linea(px, py, xx, yy, g, c);
                    px = xx; py = yy;
                }
            }
        }
        // una aranita colgante (centro cx, cy; s su tamano)
        internal void Arana(float cx, float cy, float s, float alfa)
        {
            uint c = Con(0x1A1224, alfa);
            for (int lado = -1; lado <= 1; lado += 2)
                for (int k = 0; k < 4; k++)
                {
                    float mx = cx + lado * s * (0.6f + 0.1f * k), my = cy - s * 0.5f + k * s * 0.3f, fx = cx + lado * s * (1.2f + 0.1f * k), fy = cy + s * (0.1f + 0.3f * k);
                    Linea(cx, cy, mx, my, 1.3f, c); Linea(mx, my, fx, fy, 1.3f, c);
                }
            Elipse(cx, cy, s * 0.42f, s * 0.5f, Con(0x1E142C, alfa), 8, 0f);
            uint ojo = Con(0xBEFF3C, alfa);
            Elipse(cx - s * 0.12f, cy - s * 0.4f, Math.Max(0.5f, s * 0.1f), Math.Max(0.5f, s * 0.1f), ojo, 6, 0f);
            Elipse(cx + s * 0.12f, cy - s * 0.4f, Math.Max(0.5f, s * 0.1f), Math.Max(0.5f, s * 0.1f), ojo, 6, 0f);
        }
        // una lapida con su cruz (alto h, base en yb)
        internal void Lapida(float cx, float yb, float h, float alfa)
        {
            uint c = Con(0x464658, alfa), cruz = Con(0xC8C8D7, alfa);
            Rect(cx - h * 0.35f, yb - h * 0.7f, h * 0.7f, h * 0.7f, c);
            Elipse(cx, yb - h * 0.7f, h * 0.35f, h * 0.3f, c, 8, 0f);
            Rect(cx - h * 0.05f, yb - h * 0.9f, h * 0.1f, h * 0.45f, cruz); Rect(cx - h * 0.17f, yb - h * 0.78f, h * 0.34f, h * 0.1f, cruz);
        }

        // ---- EL MAESTRO
        // un lapiz (centro cx, cy; largo s; rot en radianes, 0 = vertical con la punta arriba)
        internal void Lapiz(float cx, float cy, float s, uint rgb, float rot, float alfa)
        {
            float ca = (float)Math.Cos(rot), sa = (float)Math.Sin(rot), L = s * 0.5f, w = s * 0.07f;   // (u a lo largo, hacia arriba; v de lado)
            float x0, y0, x1, y1, x2, y2, x3, y3;
            // (Gira trabaja con u hacia la derecha: el lapiz mira hacia arriba, asi que el eje 'u' va en -y)
            Gira(cx, cy, sa, -ca, -L, -w, out x0, out y0); Gira(cx, cy, sa, -ca, L * 0.6f, -w, out x1, out y1);
            Gira(cx, cy, sa, -ca, L * 0.6f, w, out x2, out y2); Gira(cx, cy, sa, -ca, -L, w, out x3, out y3);
            Cuadro4(x0, y0, x1, y1, x2, y2, x3, y3, Con(rgb, alfa));
            float tx, ty; Gira(cx, cy, sa, -ca, L, 0f, out tx, out ty);
            Tri(x1, y1, tx, ty, x2, y2, Con(0xF0D2AA, alfa));
            float p0x, p0y, p1x, p1y; Gira(cx, cy, sa, -ca, L * 0.88f, -w * 0.3f, out p0x, out p0y); Gira(cx, cy, sa, -ca, L * 0.88f, w * 0.3f, out p1x, out p1y);
            Tri(p0x, p0y, tx, ty, p1x, p1y, Con(0x3C3232, alfa));
            float g0x, g0y, g1x, g1y, g2x, g2y, g3x, g3y;
            Gira(cx, cy, sa, -ca, -L, -w, out g0x, out g0y); Gira(cx, cy, sa, -ca, -L * 0.85f, -w, out g1x, out g1y); Gira(cx, cy, sa, -ca, -L * 0.85f, w, out g2x, out g2y); Gira(cx, cy, sa, -ca, -L, w, out g3x, out g3y);
            Cuadro4(g0x, g0y, g1x, g1y, g2x, g2y, g3x, g3y, Con(0xF07896, alfa));
        }
        // un libro (centro cx, cy; ancho w, alto h)
        internal void Libro(float cx, float cy, float w, float h, uint rgb, float alfa)
        {
            Rect(cx - w * 0.5f, cy - h * 0.5f, w, h, Con(Escala(rgb, 0.7f), alfa));
            Rect(cx - w * 0.5f + 2f, cy - h * 0.5f + 2f, w - 4f, h - 4f, Con(rgb, alfa));
            Rect(cx - w * 0.32f, cy - h * 0.22f, w * 0.64f, h * 0.12f, Con(0xFAF0C8, alfa));
        }
        // una manzana roja (centro cx, cy; radio r)
        internal void Manzana(float cx, float cy, float r, float alfa)
        {
            uint c = Con(0xD62830, alfa);
            Elipse(cx - r * 0.3f, cy, r * 0.7f, r * 0.7f, c, 8, 0f); Elipse(cx + r * 0.3f, cy, r * 0.7f, r * 0.7f, c, 8, 0f);
            Tri(cx, cy - r * 0.6f, cx + r * 0.5f, cy - r * 1.1f, cx + r * 0.2f, cy - r * 0.5f, Con(0x3CA046, alfa));
            Rect(cx - 1f, cy - r * 0.9f, 2.2f, r * 0.4f, Con(0x5A3C1E, alfa));
        }

        // ---- LA SANTA CRUZ
        // una cruz de madera adornada con flores (alto h; centro cx, cy)
        internal void CruzFlores(float cx, float cy, float h, float alfa)
        {
            uint m = Con(0x785434, alfa);
            Rect(cx - h * 0.06f, cy - h * 0.5f, h * 0.12f, h, m); Rect(cx - h * 0.3f, cy - h * 0.25f, h * 0.6f, h * 0.12f, m);
            float[] px = { 0f, 0f, 0f, 0f, -0.28f, 0.28f, -0.15f, 0.15f }, py = { -0.48f, -0.2f, 0.1f, 0.4f, -0.19f, -0.19f, -0.19f, -0.19f };
            uint[] col = { 0xFF78A0u, 0xFFC83Cu, 0x78C8FFu, 0xFAFAFAu };
            float r = Math.Max(1.6f, h * 0.1f);
            for (int i = 0; i < 8; i++) Elipse(cx + px[i] * h, cy + py[i] * h, r, r, Con(col[i & 3], alfa), 6, 0f);
        }
        // un cohete de feria (centro cx, cy; largo s; rot en radianes, 0 = hacia arriba)
        internal void Cohete(float cx, float cy, float s, uint rgb, float rot, float alfa)
        {
            float ca = (float)Math.Cos(rot), sa = (float)Math.Sin(rot);
            float a0x, a0y, a1x, a1y, a2x, a2y, a3x, a3y, p0x, p0y, p1x, p1y, p2x, p2y;
            Gira(cx, cy, sa, -ca, -s * 0.5f, -s * 0.1f, out a0x, out a0y); Gira(cx, cy, sa, -ca, s * 0.3f, -s * 0.1f, out a1x, out a1y);
            Gira(cx, cy, sa, -ca, s * 0.3f, s * 0.1f, out a2x, out a2y); Gira(cx, cy, sa, -ca, -s * 0.5f, s * 0.1f, out a3x, out a3y);
            Cuadro4(a0x, a0y, a1x, a1y, a2x, a2y, a3x, a3y, Con(rgb, alfa));
            Gira(cx, cy, sa, -ca, s * 0.3f, -s * 0.1f, out p0x, out p0y); Gira(cx, cy, sa, -ca, s * 0.55f, 0f, out p1x, out p1y); Gira(cx, cy, sa, -ca, s * 0.3f, s * 0.1f, out p2x, out p2y);
            Tri(p0x, p0y, p1x, p1y, p2x, p2y, Con(0xFFE696, alfa));
            float c0x, c0y, c1x, c1y; Gira(cx, cy, sa, -ca, -s * 0.5f, 0f, out c0x, out c0y); Gira(cx, cy, sa, -ca, -s * 0.9f, 0f, out c1x, out c1y);
            Linea(c0x, c0y, c1x, c1y, 1.5f, Con(0xFFC850, 0.8f * alfa));
        }

        // ---- EL CARNAVAL
        // una pluma de colores (centro cx, cy; largo s; rot en radianes)
        internal void Pluma(float cx, float cy, float s, uint rgb, float rot, float alfa)
        {
            float ca = (float)Math.Cos(rot), sa = (float)Math.Sin(rot);
            float[] pu = { -1f, -0.3f, 0.5f, 1f, 0.5f, -0.3f }, pv = { 0f, -0.28f, -0.2f, 0f, 0.2f, 0.28f };
            for (int i = 0; i < 6; i++) Gira(cx, cy, ca, sa, pu[i] * s, pv[i] * s, out ax[i], out ay[i]);
            Abanico(ax, ay, 6, Con(rgb, alfa));
            float x0, y0, x1, y1; Gira(cx, cy, ca, sa, -s, 0f, out x0, out y0); Gira(cx, cy, ca, sa, s * 0.9f, 0f, out x1, out y1);
            Linea(x0, y0, x1, y1, 1.2f, Con(Mezcla(rgb, 0xFFFFFF, 0.5f), alfa));
        }
        // un antifaz con su chispa (centro cx, cy; media anchura s)
        internal void Antifaz(float cx, float cy, float s, uint rgb, float alfa)
        {
            float[] u = { -1f, -0.4f, 0f, 0.4f, 1f, 0.8f, 0.3f, 0f, -0.3f, -0.8f }, v = { -0.2f, -0.45f, -0.3f, -0.45f, -0.2f, 0.3f, 0.2f, 0.3f, 0.2f, 0.3f };
            // (un abanico desde el centro: el contorno es concavo abajo, asi que se arma de triangulos desde (0, 0))
            uint c = Con(rgb, alfa);
            for (int i = 0; i < 10; i++) { int j = (i + 1) % 10; Tri(cx, cy - s * 0.05f, cx + u[i] * s, cy + v[i] * s, cx + u[j] * s, cy + v[j] * s, c); }
            uint o = Con(0x140E1E, alfa);
            Elipse(cx - s * 0.45f, cy - s * 0.02f, s * 0.2f, s * 0.13f, o, 6, 0f); Elipse(cx + s * 0.45f, cy - s * 0.02f, s * 0.2f, s * 0.13f, o, 6, 0f);
            Estrella(cx, cy - s * 0.55f, s * 0.25f, s * 0.065f, 4, 0f, Con(0xFFE678, alfa));
        }

        // ---- LA PRIMAVERA
        // una mariposa monarca (centro cx, cy; s su tamano); 'aleteo' de 0 a 1 abre o cierra las alas
        internal void Mariposa(float cx, float cy, float s, float aleteo, float alfa)
        {
            uint c = Con(0xFF8C1E, alfa), c2 = Con(0xE07A18, alfa), borde = Con(0x2A1C14, alfa);
            float k = 0.25f + 0.75f * aleteo;
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Elipse(cx + lado * s * 0.55f * k, cy - s * 0.3f, s * 0.55f * k, s * 0.42f, c, 8, 0f);
                Elipse(cx + lado * s * 0.4f * k, cy + s * 0.35f, s * 0.38f * k, s * 0.3f, c2, 8, 0f);
                Elipse(cx + lado * s * 0.62f * k, cy - s * 0.32f, Math.Max(0.5f, s * 0.12f), Math.Max(0.5f, s * 0.12f), borde, 6, 0f);
            }
            Elipse(cx, cy, s * 0.1f, s * 0.45f, borde, 6, 0f);
        }
        // una rama de jacaranda: seis florecillas lilas alrededor de una (radio r)
        internal void Jacaranda(float cx, float cy, float r, float alfa)
        {
            for (int k = 0; k < 6; k++) { float t = k * 1.0472f + 0.35f; Elipse(cx + r * 0.5f * (float)Math.Cos(t), cy + r * 0.5f * (float)Math.Sin(t), r * 0.28f, r * 0.28f, Con(0xA06EDC, alfa), 6, 0f); }
            Elipse(cx, cy, r * 0.3f, r * 0.3f, Con(0xBE8CF0, alfa), 6, 0f);
        }
        // una hoja (de la guirnalda de flores): un rombo de largo 2 s con la punta hacia el angulo 'rot'
        internal void Hoja(float x, float y, float s, float rot, uint rgb, float alfa)
        {
            float dx = (float)Math.Cos(rot), dy = (float)Math.Sin(rot);
            Cuadro4(x - dx * s, y - dy * s, x - dy * s * 0.4f, y + dx * s * 0.4f, x + dx * s, y + dy * s, x + dy * s * 0.4f, y - dx * s * 0.4f, Con(rgb, alfa));
        }
    }
}
