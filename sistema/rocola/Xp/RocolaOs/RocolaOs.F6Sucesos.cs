// LAS FECHAS NUEVAS: LO QUE PASA EN LA ROCOLA (echaron una moneda, pidieron una cancion, empieza la siguiente, movieron la eleccion). Se saca COMPARANDO cuatro datos
// una vez por cuadro, en el hilo de la pantalla (que es el de la rocola): ningun gancho en el camino del dinero y nada de memoria.
//   moneda: statsCoins (solo sube en AddCoin: ni el celular, ni las devoluciones, ni CHOMPS21). Un salto grande son las estadisticas recien leidas: solo de base.
//   elige:  ultimoPedido (AddItem: disco, buscador, Spotify, celular y modo fiesta; ni el infinito, ni la casa, ni lo recuperado tras un apagon).
//   cambia: nowPlaying es otro (acabo, saltaron, regreso...). De cancion a silencio no cuenta.
//   mueve:  la pagina o la eleccion de la pared, ya quieta. Al entrar a la pared solo se toma de base.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;

namespace Rocola
{
    public partial class Form1
    {
        private bool f6Visto; private long f6Monedas; private object f6Pedido, f6Suena, f6Pagina; private int f6Elegida = -1; private double f6Desde = -1, f6Ultima;
        internal void RocolaOsF6Mira(double ahora)
        {
            if (f6Desde < 0) f6Desde = ahora;
            // al abrir se recupera lo que sonaba y la cola: no son sucesos. Y si hace mas de un segundo que no se miraba (un video, las fechas apagadas, un dia sin fiesta o una
            // hoja abriendose), lo de en medio ya paso: solo de base (al volver salia el festejo de una moneda o de una cancion de hacia rato)
            bool hueco = ahora - f6Ultima > 1; f6Ultima = ahora;
            if (!f6Visto || hueco || ahora - f6Desde < 3)
            { f6Visto = true; f6Monedas = statsCoins; f6Pedido = ultimoPedido; f6Suena = nowPlaying; F6Pared(); return; }
            long mas = statsCoins - f6Monedas; f6Monedas = statsCoins;
            if (mas > 0 && mas <= 20) RocolaOsF6.Pasa(RocolaOsF6.moneda);
            if (!ReferenceEquals(ultimoPedido, f6Pedido)) { f6Pedido = ultimoPedido; if (ultimoPedido != null) RocolaOsF6.Pasa(RocolaOsF6.elige); }
            if (!ReferenceEquals(nowPlaying, f6Suena)) { f6Suena = nowPlaying; if (nowPlaying != null) RocolaOsF6.Pasa(RocolaOsF6.cambia); }
            if (F6Pared()) RocolaOsF6.Pasa(RocolaOsF6.mueve);
        }
        // true: en la pared, quieta, la eleccion cambio desde el cuadro de antes
        private bool F6Pared()
        {
            RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            if (e.Modo != 1 || !e.Pared || e.Reposo > .01f || albumView == null) { f6Elegida = -1; return false; }
            if (albumView.Sliding) return false;
            bool otra = f6Elegida >= 0 && (f6Elegida != albumView.Selected || !ReferenceEquals(f6Pagina, albumView.Page));
            f6Elegida = albumView.Selected; f6Pagina = albumView.Page;
            return otra;
        }
        // la portada del escaparate esta de frente y quieta (1,1 s despues de cambiar y hasta 0,3 s antes del siguiente giro, como la maqueta)
        internal bool RocolaOsF6Quieta()
        {
            if (!attractOn || attractView == null || !EscaparateActivo()) return false;
            double dentro = attractView.Phase - Math.Floor(attractView.Phase / VitrinaCiclo) * VitrinaCiclo;
            return dentro > 1.1 && dentro < VitrinaQuieto - .3;
        }
    }
}
#endif
