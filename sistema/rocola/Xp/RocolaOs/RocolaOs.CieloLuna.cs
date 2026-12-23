// EL CIELO VIVO DE ROCOLA OS, GRUPO «SOL, LUNA Y ESTRELLAS»: DN3 (LA LUNA). PLAN_CIELO_VIVO.md §1 y §8; FASE11_cielo-sol.md. Solo la tarjeta.
//
// LA LUNA DE XP (CieloVivoGpu.cs: HorneaLuna, EnsureLunaCielo, DibujaLunaCielo) ya tiene su fase real (la media, FaseLunar) y su sitio (arriba a la
// derecha, junto a la estrella: SitioLuna) y se pinta tambien de dia. DN3 la toma con TomaLaLuna (g132) en dos casos y no toca nada mas:
//   A (luna_camino=0, la de antes del 30-11-2026; hoy de fabrica va la B; con DN1 encendida, que es la que pone el cielo de dia): de dia (el cielo de DN1, con el peso de la noche
//      bajo 1) la luna sigue en su sitio de XP pero solo se ve si de verdad esta sobre el horizonte, palida (0,55 y su halo al cuadrado) como se
//      ve de dia en el cielo; al anochecer sube a su brillo de XP y, con la noche cerrada (la noche de XP: regla 1) la pinta XP tal cual.
//   B (luna_camino=1): la luna en su CAMINO REAL (la altura y el acimut de la foto, la misma proyeccion que el sol): mas grande cerca del
//      horizonte (hasta x 1,3), el horizonte la corta y asoma al salir y ponerse; siempre detras de todo (capa ConLaLuna: antes de la estrella, las
//      portadas y los textos). Solo se ve sobre el horizonte; de noche con su brillo de XP, de dia palida. En la pared (rejilla de portadas a la
//      vista) solo asoma en la franja de 0,848 a 0,868 del horizonte, como el sol (nunca detras de un titulo). Es la unica de las ideas del
//      grupo que pinta algo distinto en la noche cerrada (la regla 1 lo permite: «la luna B»).
// La textura de la luna es la de XP (la hornea EnsureLunaCielo): cambia cada ~6 h de fase. Con «Ver como se veria» o ROCOLA_CIELO_LUNA=1 (las
// pruebas, con ROCOLA_CIELO_FECHA) la fase sale de la hora del cielo y no del reloj (gancho g302); si no, la de XP, sin tocar.
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal sealed partial class RocolaOsCieloLuna : RocolaOsCieloPintor
    {
        internal override bool DeAntes { get { return true; } }   // (la 59) con el cielo nuevo no va
        internal RocolaOsCieloLuna() { Quien = "DN3 la luna"; Orden = RocolaOsCieloOrden.Luna; }
        private bool toma, esB;
        private double sEste, sAlt, sDia = -1; private bool listo;
        internal override bool TomaLaLuna(GpuPanel p)
        {
            toma = false;
            RocolaOsCieloFoto f = RocolaOsCielo.Foto;
            if (f == null || !f.Cielo) { listo = false; return false; }
            if (f.DN3B) { toma = true; esB = true; return true; }
            listo = false;
            if ((f.DN1 && RocolaOsCielo.NocheCuadro < 1f) || f.LunaNueva) { toma = true; esB = false; return true; }
            return false;   // la noche cerrada: la luna de XP, tal cual (regla 1)
        }
        // (1-12-2026, luna B) ANTES DEL CUADRO (una vez): la posicion suavizada de la luna B (la cuenta que antes hacia Pinta) y si la luna se ve (no es
        // luna nueva); asi las nubes, la luz del clima y la letra preguntan por LunaDeAhora y todos hablan de la misma luna. Se registra con Orden Luna
        // (200), antes que las nubes (400) y la luz del clima (650): sus Prepara ya ven la posicion de este cuadro.
        private bool lunaSeVe = true;
        internal override void Prepara(GpuPanel p)
        {
            RocolaOsCieloFoto f = RocolaOsCielo.Foto; RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            if (f == null || !f.Cielo || !f.DN3B || e.Ancho < 64 || e.Alto < 64) return;
            lunaSeVe = p.RocolaOsLunaIluminada() >= Form1.LunaMinima;
            double kd = 1.0 - Math.Exp(-e.Dt / 0.5);
            if (!listo) { sEste = RocolaOsCieloAstros.Este(f.LunaAlt, f.LunaAz); sAlt = f.LunaAlt; sDia = -1; listo = true; }
            else { sEste += (RocolaOsCieloAstros.Este(f.LunaAlt, f.LunaAz) - sEste) * kd; sAlt += (f.LunaAlt - sAlt) * kd; }
        }
        // la geometria de la luna B en este cuadro (la de siempre): centro, radio, cuanto asoma (en la pared) y el recorte. false: no hay luna que pintar.
        private bool GeometriaB(RocolaOsCieloEscena e, out float x, out float y, out float rr, out float kAsoma, out float yTop, out float yBot)
        {
            x = y = rr = 0f; kAsoma = 1f; yTop = -2e9f; yBot = 0f;
            if (sAlt < -3.0) return false;
            bool pared = RocolaOsCieloAstros.ConPortadas(e);
            float hz = e.Horizonte; yBot = hz;
            float c0, c1, r0; Form1.SitioLuna(e.Ancho, e.Alto, out c0, out c1, out r0);
            float cerca = 1f + 0.3f * (1f - (float)Math.Max(0.0, Math.Sin(Math.Max(0.0, sAlt) * Math.PI / 180.0)));   // mas grande cerca del horizonte
            rr = r0 * cerca * (pared ? RocolaOsCieloAstros.RadioParedK : 1f);
            float grande = RadioEntero(r0, rr);
            if (pared)
            {
                RocolaOsCieloAstros.Proyecta(sEste, 0.0, e.Ancho, hz, out x, out y);
                float s = (float)((Math.Max(-4.0, Math.Min(14.0, sAlt)) + 4.0) / 18.0);
                y = hz + 1.2f * rr - s * 2.6f * rr;
                kAsoma = 1f - RocolaOsCieloAstros.Paso(sAlt, 2.0, 9.0);
                yTop = hz * (RocolaOsCieloDia.Regla3Hasta / RocolaOsCieloDia.HorizonteMaqueta);
                if (kAsoma <= 0.003f) return false;
            }
            else
            {
                RocolaOsCieloAstros.Proyecta(sEste, sAlt, e.Ancho, hz, out x, out y);
                // (la 59) al crecer no se sube mas sobre la guirnalda de arriba (borde de arriba a 118 px de 1024: tapa de ella menos que la luna chica)
                if (grande > rr) { float c = RocolaOsCielo59.Crecido; y += (Math.Max(y - rr, e.Alto * (118f / 1024f)) + grande - y) * c; rr += (grande - rr) * c; }
            }
            return true;
        }
        // (la 59, luna_nueva) 152 px de diametro a 1280x1024 sin textos encima (con lo iluminado y la distancia de hoy); en la pared y con textos, la de antes.
        // Crecido (0 a 1, suavizado en RocolaOsCielo59) pasa de una a otra sin brincos.
        private static float RadioEntero(float r0, float deHoy)
        {
            RocolaOsCieloFoto f = RocolaOsCielo.Foto;
            return f == null || !f.LunaNueva ? deHoy : Math.Max(deHoy, r0 * (76f / (1024f * 0.042f)));
        }
        internal static float RadioNuevo(float r0, float deHoy) { return deHoy + (RadioEntero(r0, deHoy) - deHoy) * RocolaOsCielo59.Crecido; }
        private static RocolaOsCieloLuna uno;
        internal static void AvanzaParaPrueba(RocolaOsCieloFoto f, RocolaOsCieloEscena e)   // (la orden de prueba: un paso del suavizado, como Prepara)
        {
            if (uno == null) return;
            uno.listo = true; double kd = 1.0 - Math.Exp(-e.Dt / 0.5);
            uno.sEste += (RocolaOsCieloAstros.Este(f.LunaAlt, f.LunaAz) - uno.sEste) * kd; uno.sAlt += (f.LunaAlt - uno.sAlt) * kd;
        }
        // (1-12-2026, luna B) ¿ESTA la luna en el camino real (B)? (la foto del cielo vivo dice DN3B)
        internal static bool EsB { get { RocolaOsCieloFoto f = RocolaOsCielo.Foto; return f != null && f.Cielo && f.DN3B; } }
        // (1-12-2026, luna B) DONDE ESTA LA LUNA EN ESTE CUADRO (la que de verdad se pinta): con la B, su sitio en el camino real (la posicion suavizada
        // del pintor) y false si no hay luna a la vista (bajo el horizonte, luna nueva, o en la pared, donde solo asoma junto al horizonte y nada debe
        // pasar delante de ella); sin la B (la A, la noche cerrada de XP o sin cielo vivo) el sitio de XP (SitioLuna) y true, como siempre.
        internal static bool LunaDeAhora(RocolaOsCieloEscena e, out float cx, out float cy, out float r)
        {
            if (RocolaOsCn.Va)   // (la 59) la luna del cielo nuevo, que es la que se ve
            {
                RocolaOsCnCuadro q = RocolaOsCn.Cuadro;
                cx = q.LunaXy[0] * e.Ancho; cy = (1f - q.LunaXy[1]) * e.Alto; r = .052f * Form1.RocolaOsLunaEscala() * e.Alto;
                return q.Fa[2] > .01f && q.LunaTapa > 0 && q.LunaXy[0] > -5f && cy < e.Horizonte && !RocolaOsCieloAstros.ConPortadas(e);
            }
            if (!EsB) { Form1.SitioLuna(e.Ancho, e.Alto, out cx, out cy, out r); r = RadioNuevo(r, r); return true; }
            cx = cy = r = 0f;
            RocolaOsCieloLuna l = uno; RocolaOsCieloFoto f = RocolaOsCielo.Foto;
            if (l == null || e.Ancho < 64 || e.Alto < 64 || RocolaOsCieloAstros.ConPortadas(e) || !l.lunaSeVe) return false;
            if (!l.listo) { l.sEste = RocolaOsCieloAstros.Este(f.LunaAlt, f.LunaAz); l.sAlt = f.LunaAlt; l.sDia = -1; l.listo = true; }
            float k, yt, yb;
            return l.GeometriaB(e, out cx, out cy, out r, out k, out yt, out yb);
        }
        internal override void Pinta(GpuPanel p, int capa)
        {
            if (!toma || capa != RocolaOsCieloCapa.ConLaLuna) return;
            toma = false;
            RocolaOsCieloFoto f = RocolaOsCielo.Foto; RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            if (f == null || e.Ancho < 64 || e.Alto < 64) return;
            float noche = RocolaOsCielo.NocheCuadro;
            if (!listo) { sEste = RocolaOsCieloAstros.Este(f.LunaAlt, f.LunaAz); sAlt = f.LunaAlt; sDia = -1; listo = true; }   // (la B ya se suavizo en Prepara; la A cae aqui cada cuadro)
            // de dia, palida: el peso del dia (1 - noche) la lleva de 1 (noche) a 0,55; con la luna bajo el horizonte, de dia, se apaga
            float visible = RocolaOsCieloAstros.Paso(sAlt, -2.0, 4.0);
            float dia = (1f - noche), alfa = noche + dia * 0.55f * visible;
            if (!esB)
            {
                // A: en su sitio de XP; de dia solo si esta sobre el horizonte
                float cx, cy, r; Form1.SitioLuna(e.Ancho, e.Alto, out cx, out cy, out r);
                r = RadioNuevo(r, r);
                p.RocolaOsLunaPinta(cx, cy, r, alfa, dia > 0f ? alfa * alfa : alfa, false, -2e9f, 2e9f);
                return;
            }
            float x, y, rr, kAsoma, yTop, yBot;
            if (!GeometriaB(e, out x, out y, out rr, out kAsoma, out yTop, out yBot)) return;
            p.RocolaOsLunaPinta(x, y, rr, alfa * kAsoma, alfa * alfa * kAsoma, true, yTop, yBot);
        }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { uno = new RocolaOsCieloLuna(); RocolaOsCielo.PonPintor(RocolaOsCieloCapa.ConLaLuna, uno); }
    }

    internal static partial class RocolaOsCielo
    {
        // g302: la fase de la luna que hornea XP (cada 20 s): la de XP, salvo con «Ver como se veria» o ROCOLA_CIELO_LUNA=1 (las pruebas con
        // ROCOLA_CIELO_FECHA), que sale de la hora del cielo
        private static bool lunaPorFechaLeida, lunaPorFecha;
        // (1-12-2026, luna B) solo para la orden --prueba-cielo-sol: pone la foto y la escena de este cuadro
        internal static void PonParaPrueba(RocolaOsCieloFoto f, RocolaOsCieloEscena e) { System.Threading.Volatile.Write(ref foto, f); escena = e; }
        internal static double FaseLunaPara(double deXp)
        {
            RocolaOsCieloFoto f = Foto;
            if (f == null || !f.Cielo || NucleoCaido) return deXp;
            if (!lunaPorFechaLeida) { lunaPorFechaLeida = true; lunaPorFecha = Environment.GetEnvironmentVariable("ROCOLA_CIELO_LUNA") == "1"; }
            if (f.Esp != null && f.Esp.FaseFija) return 0.5;   // (lunas especiales: sangre de «Tus fechas» o forzada: la luna se ve llena)
            return f.VerComo || lunaPorFecha || RocolaOsCn.Va ? f.LunaFase : deXp;   // (con el cielo nuevo, la misma luna que sus cuentas)
        }
    }

    internal sealed partial class GpuPanel
    {
        private readonly Tarjeta.Vtx[] RocolaOsLunaQuad = new Tarjeta.Vtx[6];
        // g302 (ActualizaCieloVivo): la fase de la luna de XP
        // (1-12-2026, luna B) cuanto de la luna esta iluminada (0 a 1): la luna nueva no se pinta
        internal double RocolaOsLunaIluminada() { return Form1.LunaIluminada(faseLuna); }
        private double RocolaOsFaseLuna(double deXp) { return RocolaOs.Activo ? RocolaOsCielo.FaseLunaPara(deXp) : deXp; }
        // LA LUNA DE XP (su textura, la de EnsureLunaCielo) pintada donde y como diga DN3: centro, radio, alfa del disco y del halo (0 a 1), si el halo
        // lleva recorte (B: mallas) o es el de XP (DrawGlow), y el recorte (yTop, yBot: pixeles; sin recorte con +-2e9). Dentro del cuadro.
        internal void RocolaOsLunaPinta(float cx, float cy, float r, float alfa, float alfaHalo, bool recorta, float yTop, float yBot)
        {
            if (!LunaDelCielo || lunaCieloTex == IntPtr.Zero || stars == null || Width < 64 || Height < 64) return;
            double ilum = Form1.LunaIluminada(faseLuna);
            if (ilum < Form1.LunaMinima) return;
            float vela = Form1.RocolaOsTopVela();   // (la 59, repaso) 1 salvo con la lista de la semana
            float atenua = (0.6f + 0.4f * Math.Max(0f, Math.Min(1f, Dim))) * vela;   // como XP: menos que las estrellas al navegar
            // (4-12-2026, la calma) el halo baja ademas al 35 % mientras alguien elige y el disco, si la calma de Rocola OS ya paso de lo que dio XP, a
            // 0,6 + 0,4 x calma; con calma 1 (nadie elige) las dos cuentas dan lo de antes exacto
            float calmaLuna = RocolaOsCielo.CalmaDe(RocolaOsCielo.Escena.Calma);
            if (calmaLuna < 1f) atenua = Math.Min(atenua, RocolaOsCielo.CuerpoDe(calmaLuna));
            alfaHalo *= calmaLuna;
            uint ha = (uint)Math.Max(0, Math.Min(255, (int)(70.0 * ilum * atenua * alfaHalo)));
            // (lunas especiales) la luna dorada (solo la B, en su camino real): el halo y el disco se tinen de dorado bajo 12 grados; sin lunas especiales, oro = 0 y todo igual
            RocolaOsCieloFoto fo = RocolaOsCielo.Foto; float oro = recorta && fo != null && fo.Esp != null ? fo.Esp.Oro : 0f;
            uint haloRgb = 0xC8D2EBu, discoRgb = 0x00FFFFFFu;
            if (oro > 0f)
            {
                haloRgb = ((uint)(0xC8 + (0xFF - 0xC8) * oro) << 16) | ((uint)(0xD2 + (0xB0 - 0xD2) * oro) << 8) | (uint)(0xEB + (0x5A - 0xEB) * oro);
                discoRgb = (0xFFu << 16) | ((uint)(255f - 51f * oro) << 8) | (uint)(255f - 127f * oro);   // verde x 0,8 y azul x 0,5 a 0 grados
            }
            if (fo != null && fo.LunaNueva && fo.AstroLuz) { }   // (la 59) el halo ya va en el color del cielo
            else if (recorta) RocolaOsCieloAstros.Halo(stars, true, cx, cy, r * 2.6f, haloRgb, (float)(70.0 * ilum * atenua * alfaHalo / 255.0), 2f, yTop, yBot);
            else if (ha > 0) stars.DrawGlow(cx, cy, r * 2.6f, (ha << 24) | (haloRgb & 0x00FFFFFFu));
            uint a = (uint)Math.Max(0, Math.Min(255, (int)(255f * atenua * alfa * RocolaOsCielo59.TapaAstro * RocolaOsCielo59.FueraDeTexto(cx, cy, r))));
            if (a == 0) return;
            float y0 = cy - r, y1 = cy + r, ya = Math.Max(y0, yTop), yb = Math.Min(y1, yBot);
            if (!(yb > ya)) return;
            SetTexQuadA(RocolaOsLunaQuad, cx - r, ya, cx + r, yb, lunaCieloU, lunaCieloV, (a << 24) | discoRgb);
            float va = lunaCieloV * (ya - y0) / (y1 - y0), vb = lunaCieloV * (yb - y0) / (y1 - y0);
            RocolaOsLunaQuad[0].V = RocolaOsLunaQuad[1].V = RocolaOsLunaQuad[3].V = va;
            RocolaOsLunaQuad[2].V = RocolaOsLunaQuad[4].V = RocolaOsLunaQuad[5].V = vb;
            stars.DrawQuad(lunaCieloTex, RocolaOsLunaQuad);
        }
    }
}
