// EL CIELO NUEVO EN EL CUADRO DE LA TARJETA: cuando entra (g2310, al empezar CieloMedioBase), con que huecos y que luna, y como se deja OpenGL
// al acabar. Con cielo_nuevo=0, sin ROCOLA_OS o si la tarjeta no puede, todo devuelve «no» y el cielo es el de antes.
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
                for (uint u = 1; u < 11; u++) { GL.ActiveTexture(GL.TEXTURE0 + u); GL.BindTexture(GL.TEXTURE_2D, 0); if (u == 8 || u == 9) GL.BindTexture(GlMas.TEXTURE_3D, 0); }
                GL.ActiveTexture(GL.TEXTURE0); GL.BindTexture(GL.TEXTURE_2D, 0);
                PonDestino(fondoFbo, fondoAncho, fondoAlto);
                sombreadores.Olvida(); stTss = 0; stBlend = 0; stTex = new IntPtr(-1);
                Cambios++;
            }
            return ok;
        }
    }

    internal sealed partial class GpuStarfield
    {
        internal bool CnPinta(RocolaOsCnMotor.Dado d, int quiere, bool pinta) { return Ok && gpu.CnPinta(d, quiere, pinta); }
    }

    internal sealed partial class GpuPanel
    {
        private Tarjeta.Vtx[] cnEntera;
        private RecorteGuardado cnRecorte;
        private bool cnQuiere;
        private int cnNivel = 1;
        private long cnNubesDesde;   // desde cuando esta a la vista el cielo nuevo con las nubes de antes cargadas (0: no)

        // g120 (antes de abrir el cuadro, desde RocolaOsCieloCuadro): si toca, con que nivel, y las cuentas del cuadro
        private void RocolaOsCnPrepara()
        {
            cnQuiere = false;
            if (!RocolaOsCn.Leido) RocolaOsCn.Lee();   // (al prender: sin esto, hasta el primer latido se veia el cielo anterior)
            RocolaOsCnMide.Empieza(this);
            int nivel = RocolaOsCnMide.Nivel();   // -1: el de antes
            RocolaOsCieloFoto fc = RocolaOsCielo.Foto;
            bool va = RocolaOsCn.Encendido && !RocolaOsCn.Caido && fc != null && fc.Cielo;   // (con «Cielo vivo» apagado tampoco va)
            if ((!RocolaOsCn.Encendido || RocolaOsCn.Caido || nivel < 0) && RocolaOsCnMotor.Tiene && stars != null) { cnQuiere = true; cnNivel = -1; }   // (estilo anterior: se suelta lo del nuevo)
            else if (va && nivel >= 0 && !RocolaOsCnMotor.NoPuede && stars != null)
            {
                cnQuiere = true; cnNivel = nivel;
                try { RocolaOsCn.Calcula(this, RocolaOsCielo.Escena); }
                catch (Exception ex) { cnQuiere = false; RocolaOs.Falla("cielo nuevo", "sus cuentas", ex); RocolaOsCn.Caido = true; }
            }
            RocolaOsCn.Va = cnQuiere && cnNivel >= 0 && !RocolaOsCnMotor.NoPuede;
            // (23-12-2026) lo de las nubes del estilo «Anterior» se suelta cuando el nuevo lleva 5 s a la vista
            if (!RocolaOsCn.Va || !RocolaOsCnMotor.Lista) cnNubesDesde = 0;
            else if (RocolaOsNubesAtlas.Cargado)
            {
                if (cnNubesDesde == 0) cnNubesDesde = Environment.TickCount64;
                else if (Environment.TickCount64 - cnNubesDesde > 5000 && RocolaOsNubesAtlas.Suelta()) RocolaOs.Apunta("cielo", "estilo «Nuevo»: soltadas las nubes del «Anterior» (" + RocolaOsNubesAtlas.SueltaTarjeta / 1024 + " KB de la tarjeta y " + RocolaOsNubesAtlas.SueltaMemoria / 1024 + " KB de memoria)");
            }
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
            d.Modo = sceneMode; d.Dt = (float)RocolaOsCielo.Escena.Dt;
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
