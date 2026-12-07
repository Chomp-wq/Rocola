// ROCOLA OS (la 55): PROVISIONAL de TA. El archivo de verdad es de TB (las ideas nuevas del telefono: avisos, fila con portada, diario, perfiles, subir canciones, ver la pantalla,
// recorrido de bocinas); al juntar gana el de TB (CONTRATO-TELEFONO.md). Aqui solo estan los sitios que la pagina y el servidor de TA llaman, VACIOS.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Rocola
{
    // lo que la pagina pega tal cual en sus cuatro sitios (/*IDEAS-CSS*/, <!--IDEAS-INICIO-->, <!--IDEAS-MAS-->, /*IDEAS-JS*/)
    internal static class RocolaOsTelefonoPaginaIdeas
    {
        internal const string Css = "";
        internal const string HtmlInicio = "";
        internal const string HtmlMas = "";
        internal const string Js = "";
    }

    internal static class RocolaOsTelefonoIdeas
    {
        // agrega «"ideas":{...},» (con la coma al final) al estado; vacio: no agrega nada
        internal static void Estado(Form1 f, StringBuilder b) { }
        // una orden POST bajo /t/<llave>/: null y codigo 0 si no es suya
        internal static string Orden(Form1 f, string nombre, string orden, Dictionary<string, string> q, out int codigo, out string mal, out Action despues)
        { codigo = 0; mal = null; despues = null; return null; }
        // una ruta que no es una orden corta (la foto de la pantalla, las portadas de la fila, la subida de canciones): true si la atendio
        internal static bool Ruta(Stream ns, string metodo, string resto, Dictionary<string, string> q, string nombre) { return false; }
    }
}
