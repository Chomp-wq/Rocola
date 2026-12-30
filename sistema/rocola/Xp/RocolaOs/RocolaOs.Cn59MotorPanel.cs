// EL CIELO NUEVO EN EL CUADRO DE LA TARJETA: cuando entra (g2310, al empezar CieloMedioBase), con que huecos y que luna, y como se deja OpenGL
// al acabar. Con cielo_nuevo=0, sin ROCOLA_OS o si la tarjeta no puede, todo devuelve «no» y el cielo es el de antes.
// CAMBIAR DE ESTILO CON LA ROCOLA ANDANDO es un fundido corto: el estilo de antes se sigue viendo hasta que el otro esta listo, se le toma UNA foto
// (lo ya pintado: cielo, aurora y adornos) y esa foto se va borrando encima del otro. Nunca se pintan los dos cielos a la vez.
#if ROCOLA_GPU
using System;
using Rocola.Pantalla;

namespace Rocola
{
    internal sealed partial class DispositivoTarjeta
    {
        // el motor pinta dentro del cuadro y deja OpenGL como lo espera el dispositivo
        internal bool CnPinta(RocolaOsCnMotor.Dado d, int quiere, bool pinta)
        {
            if (CintaTarjeta.Graba && CintaTarjeta.Fuera) return false;
            if (dev == IntPtr.Zero || lost || !inScene || enMedia || fondoFbo == 0 || sombreadores == null) return false;
            Junta();
            RocolaOsCnMotor.Dueno = this; d.Fondo = fondoFbo; d.W = fondoAncho; d.H = fondoAlto;
            bool ok;
            try { ok = RocolaOsCnMotor.Cuadro(d, quiere, pinta); }
            finally
            {
                GlMas.DisableVertexAttribArray(3);
                GL.Disable(GL.SCISSOR_TEST); GL.Disable(GL.BLEND); GlMas.ColorMask(1, 1, 1, 0);
                GL.BindBuffer(GL.ARRAY_BUFFER, 0);
                for (uint u = 1; u < 12; u++) { GL.ActiveTexture(GL.TEXTURE0 + u); GL.BindTexture(GL.TEXTURE_2D, 0); if (u == 8 || u == 9) GL.BindTexture(GlMas.TEXTURE_3D, 0); }
                GL.ActiveTexture(GL.TEXTURE0); GL.BindTexture(GL.TEXTURE_2D, 0);
                PonDestino(fondoFbo, fondoAncho, fondoAlto);
                sombreadores.Olvida(); stTss = 0; stBlend = 0; stTex = new IntPtr(-1);
                Cambios++;
            }
            return ok;
        }
    }

    internal sealed partial class DispositivoTarjeta
    {
        private uint cnFoto;   // la foto del fondo (sin transparencia: RGB)
        internal bool CnHayFoto { get { return cnFoto != 0; } }
        internal bool CnTomaFoto()
        {
            if (CintaTarjeta.Graba && CintaTarjeta.Fuera) return false;
            if (dev == IntPtr.Zero || lost || !inScene || enMedia || fondoFbo == 0 || destinoFbo != fondoFbo) return false;
            CnSueltaFoto(); Junta();
            while (GlMas.GetError() != 0) { }
            cnFoto = TexturasGl.Nueva(fondoAncho, fondoAlto); if (cnFoto == 0) return false;
            GL.ActiveTexture(GL.TEXTURE0 + 2); GL.BindTexture(GL.TEXTURE_2D, cnFoto);
            GL.CopyTexImage2D(GL.TEXTURE_2D, 0, GL.RGB, 0, 0, fondoAncho, fondoAlto, 0);   // (RGB: el alfa del fondo no vale)
            GL.BindTexture(GL.TEXTURE_2D, 0); GL.ActiveTexture(GL.TEXTURE0);
            if (GlMas.GetError() != 0) { CnSueltaFoto(); return false; }
            return true;
        }
        // la foto encima de lo ya pintado; cuad: la pantalla entera, con su transparencia en el color
        internal void CnPoneFoto(Tarjeta.Vtx[] cuad) { if (cnFoto != 0) { DrawTexQuad((IntPtr)cnFoto, cuad); Junta(); } }
        internal void CnSueltaFoto() { if (cnFoto != 0) { Junta(); TexturasGl.Borra(cnFoto); cnFoto = 0; } }
    }

    internal sealed partial class GpuStarfield
    {
        internal DispositivoTarjeta CnTarjeta { get { return Ok ? gpu : null; } }
        internal bool CnPinta(RocolaOsCnMotor.Dado d, int quiere, bool pinta) { return Ok && gpu.CnPinta(d, quiere, pinta); }
    }

    internal sealed partial class GpuPanel
    {
        private Tarjeta.Vtx[] cnEntera;
        private RecorteGuardado cnRecorte;
        private bool cnQuiere;
        private int cnNivel = 1;
        // el cambio de estilo: 0 nada, 1 se prepara el nuevo (se ve el anterior), 2 este cuadro se le toma la foto, 3 la foto se va borrando
        private int cnCambio, cnVistos;            // cnVistos: cuadros con el estilo anterior (al prender no hay de que venir)
        private bool cnIba;                        // en el cuadro de antes el cielo era el nuevo
        private float cnFunde, cnEspera;           // cnEspera: lo que la foto lleva quieta, mientras las nubes del «Anterior» se cargan
        private const float CnFundeSeg = .7f, CnEsperaMax = 3f;
        internal bool CnTapado { get { return cnCambio == 3; } }   // la foto del estilo que se va tapa el cielo
        private readonly Tarjeta.Vtx[] cnFotoQuad = new Tarjeta.Vtx[6];

        // g120 (antes de abrir el cuadro, desde RocolaOsCieloCuadro): si toca, con que nivel, y las cuentas del cuadro
        private void RocolaOsCnPrepara()
        {
            cnQuiere = false;
            if (!RocolaOsCn.Leido) RocolaOsCn.Lee();   // (al prender: sin esto, hasta el primer latido se veia el cielo anterior)
            RocolaOsCnMide.Empieza(this);
            int nivel = RocolaOsCnMide.Nivel();   // -1: el de antes
            RocolaOsCieloFoto fc = RocolaOsCielo.Foto;
            bool va = RocolaOsCn.Encendido && !RocolaOsCn.Caido && fc != null && fc.Cielo;   // (con «Cielo vivo» apagado tampoco va)
            if (cnCambio == 2)   // (la foto se tomo en el cuadro de antes; si no se pudo, el cambio es de golpe)
            {
                cnFunde = 1f; cnEspera = 0f;
                if (stars != null && stars.CnTarjeta != null && stars.CnTarjeta.CnHayFoto) cnCambio = 3; else { cnCambio = 0; cnVistos = 0; cnIba = false; }
            }
            // (del nuevo al anterior: un cuadro mas con el nuevo, para la foto)
            bool despide = cnIba && cnCambio != 3 && (!RocolaOsCn.Encendido || nivel < 0) && !RocolaOsCn.Caido && fc != null && fc.Cielo && RocolaOsCnMotor.Lista && stars != null;
            if (despide) { cnCambio = 2; va = true; nivel = cnNivel; }
            if (!despide && (!RocolaOsCn.Encendido || RocolaOsCn.Caido || nivel < 0) && RocolaOsCnMotor.Tiene && stars != null) { cnQuiere = true; cnNivel = -1; }   // (estilo anterior: se suelta lo del nuevo)
            else if (va && nivel >= 0 && !RocolaOsCnMotor.NoPuede && stars != null)
            {
                cnQuiere = true; cnNivel = nivel;
                try { RocolaOsCn.Calcula(this, RocolaOsCielo.Escena); }
                catch (Exception ex) { cnQuiere = false; RocolaOs.Falla("cielo nuevo", "sus cuentas", ex); RocolaOsCn.Caido = true; }
            }
            RocolaOsCn.Va = cnQuiere && cnNivel >= 0 && !RocolaOsCnMotor.NoPuede;
            // (del anterior al nuevo, con la rocola andando: se prepara sin verse y, ya listo, la foto del anterior)
            if (!RocolaOsCn.Va) { if (cnCambio == 1) cnCambio = 0; if (cnVistos < 1000) cnVistos++; }
            else if (cnCambio == 1 || !cnIba && (cnCambio == 0 && cnVistos >= 120 || cnCambio == 3 && !RocolaOsCnMotor.Lista))
            {
                RocolaOsCn.Va = false;
                cnCambio = RocolaOsCnMotor.Lista ? 2 : 1;
            }
            else cnVistos = 0;
            cnIba = RocolaOsCn.Va;
            if (stars != null) stars.RocolaOsHuecoNada();
            if (cnIba && cnCambio == 0) RocolaOsVidrioQuieto();   // (la 68) detras de «ahora suena», donde nadie lo ve (RocolaOs.Hueco68.cs)
        }

        // (RocolaOsLuna, con todo el cielo ya pintado y antes de la estrella y de la pared) la foto del estilo que se va
        private void RocolaOsCnFunde()
        {
            if (cnCambio < 2 || stars == null) return;
            DispositivoTarjeta t = stars.CnTarjeta;
            if (t == null) { cnCambio = 0; return; }
            if (cnCambio == 2) { t.CnTomaFoto(); return; }
            // (al volver al «Anterior» sus nubes se cargan otra vez, en un segundo o menos: la foto no empieza a borrarse sin ellas. Antes salian DESPUES del
            // fundido, sobre un cielo ya vacio. Lo que esta sobre el cielo -pared, letras, estrella- sigue andando)
            float dt = (float)RocolaOsCielo.Escena.Dt;
            if (cnFunde >= 1f && !RocolaOsCn.Va && RocolaOsCieloNubes.Volumen && !RocolaOsNubesAtlas.Lista && !RocolaOsNubesAtlas.Fallo && cnEspera < CnEsperaMax) cnEspera += dt;
            else cnFunde -= dt / CnFundeSeg;
            if (cnFunde <= 0f || !t.CnHayFoto) { t.CnSueltaFoto(); cnCambio = 0; return; }
            float a = cnFunde * cnFunde * (3f - 2f * cnFunde);
            SetTexQuadA(cnFotoQuad, 0, 0, Width, Height, 1f, 1f, ((uint)(a * 255f + .5f) << 24) | 0x00FFFFFFu);
            t.CnPoneFoto(cnFotoQuad);
        }

        // g2310 (al empezar CieloMedioBase): true si el cielo ya quedo pintado
        private bool RocolaOsCnPinta(int w, int h)
        {
            if (!cnQuiere) return false;
            RocolaOsCnMotor.Dado d = new RocolaOsCnMotor.Dado();
            if (cnEntera == null) cnEntera = new Tarjeta.Vtx[6];
            if (nHuecos > 0)
            {
                if (cnRecorte == null) cnRecorte = new RecorteGuardado();
                if (cnRecorte.Vale(null, w, h, 0, 0, 0f, 0f, 0u, huecos, nHuecos)) { d.Trozos = cnRecorte.Vertices; d.Vertices = cnRecorte.N; }
                else
                {
                    int n = Trozos(0, 0, 0, w, h, 0f, 0f, 1f, 1f, 0xFFFFFFFFu);
                    cnRecorte.Guarda(trozosHuecos, n, null, w, h, 0, 0, 0f, 0f, 0u, huecos, nHuecos);
                    d.Trozos = trozosHuecos; d.Vertices = n;
                }
            }
            else
            {
                // los dos triangulos de la pantalla entera (solo se usan X e Y)
                Tarjeta.Vtx[] q = cnEntera; float x1 = w - .5f, y1 = h - .5f;
                q[0].X = -.5f; q[0].Y = -.5f; q[1].X = x1; q[1].Y = -.5f; q[2].X = x1; q[2].Y = y1;
                q[3].X = -.5f; q[3].Y = -.5f; q[4].X = x1; q[4].Y = y1; q[5].X = -.5f; q[5].Y = y1;
                d.Trozos = q; d.Vertices = 6;
            }
            d.LunaTex = LunaDelCielo ? (uint)lunaCieloTex : 0u; d.LunaU = lunaCieloU; d.LunaV = lunaCieloV; d.LunaEscala = Form1.RocolaOsLunaEscala();
            RocolaOsCieloFoto f = RocolaOsCielo.Foto;
            d.Oro = f != null && f.Esp != null ? f.Esp.Oro : 0f;
            RocolaOsCieloEscena es = RocolaOsCielo.Escena;
            // (pared, buscador y disco; en el buscador empieza mas arriba, por el renglon de ayuda)
            d.Base = sceneMode >= 1 && sceneMode <= 3 && es.EstadoArriba > h * .5f && es.EstadoArriba < h ? 1f - es.EstadoArriba / h + (sceneMode == 2 ? .045f : 0f) : -1f;
            d.Modo = sceneMode; d.Relevo = RelevoPatron; d.Dt = (float)RocolaOsCielo.Escena.Dt; d.EnVivo = cnCambio == 1;
            if (f != null && !RocolaOsCnMotor.Cubre) { double al, az; RocolaOsAstro.Sol(f.Utc, f.Lat, f.Lon, out al, out az); d.Dia0 = (float)RocolaOsCnAire.Su(-8, 8, al); }
            d.LetrerosK = 0f;
            if (sceneMode == 4)   // la columna de «EN ESTA ROCOLA» (con las mas pedidas en pantalla no)
            {
                Form1 fo = RocolaOs.LaRocola;
                System.Drawing.RectangleF col = Form1.ColumnaEscaparate(w, h);
                d.Letreros = new System.Numerics.Vector4(col.X / w, col.Y / h, col.Right / w, (col.Bottom + h * .03f) / h);
                d.LetrerosK = fo == null ? 1f : 1f - Math.Max(0f, Math.Min(1f, fo.RocolaOsAtrLista()));
            }
            bool ok;
            try { ok = stars.CnPinta(d, cnNivel, RocolaOsCn.Va); }
            catch (Exception ex) { RocolaOs.Falla("cielo nuevo", "pintar", ex); RocolaOsCn.Caido = true; ok = false; }
            if (!ok) return false;
            cieloMedioEsteCuadro = true; capaUnicaEsteCuadro = true; stars.VinetaPuntos = false;
            return true;
        }
    }
}
#endif
