// ROCOLA OS (la 55, encargo de claude/55-telefono): LO COMUN DE F35, B29, T1 y T2 EN LA PAGINA Y EN LAS ORDENES DEL TELEFONO.
//   - las ordenes nuevas van todas por «api/t55/...» (en el hilo de la pantalla, como las demas: RocolaOsTelefonoMando.Ejecuta -> RocolaOs.Encarga,
//     con la llave y con el tope de ordenes de cada telefono);
//   - el estado suma lo suyo SOLO con su clave encendida (con las cuatro apagadas el estado sale igual que antes).
using System;
using System.Collections.Generic;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsTelefono55
    {
        // lo que se suma al estado (comun a todos los telefonos): "anuncio":{...}, (con anuncio_bar), "algoPaso":{...}, (con algo_paso)
        internal static void Estado(StringBuilder b)
        {
            if (!RocolaOs.Activo) return;
            if (RocolaOsAnuncioBar.Activa) RocolaOsAnuncioBar.Estado(b);
            if (RocolaOsAlgoPaso.Activa) RocolaOsAlgoPaso.Estado(b);
        }
    }

    public partial class Form1
    {
        // las ordenes «api/t55/...»; nombre: el telefono que la manda (la bitacora lo apunta con su nombre)
        internal string RocolaOsT55Orden(string nombre, string orden, Dictionary<string, string> q, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            string m;
            switch (orden)
            {
                case "api/t55/anuncio":
                    if (!RocolaOsAnuncioBar.Activa) { codigo = 404; mal = "Los anuncios del bar están apagados en esta rocola."; return null; }
                    m = RocolaOsAnuncioBar.Orden(nombre, q);
                    if (m != null) { codigo = 400; mal = m; return null; }
                    break;
                case "api/t55/algo-paso":
                {
                    if (!RocolaOsAlgoPaso.Activa) { codigo = 404; mal = "«Algo pasó» está apagado en esta rocola."; return null; }
                    string hora;
                    m = RocolaOsAlgoPaso.Orden(nombre, q, RocolaOsTelefonoCuerpo(), this, out hora);
                    if (m != null) { codigo = m.StartsWith("Todav", StringComparison.Ordinal) ? 409 : 400; mal = m; return null; }
                    return "\"apuntado\":" + RocolaOsTelefonoServidor.Q(hora) + "," + RocolaOsTelefonoCuerpo();
                }
                case "api/t55/encargado":
                    return RocolaOsT55Encargado(nombre, q, out codigo, out mal);
                default:
                    codigo = 404; mal = "No existe."; return null;
            }
            return RocolaOsTelefonoCuerpo();
        }
    }
}
