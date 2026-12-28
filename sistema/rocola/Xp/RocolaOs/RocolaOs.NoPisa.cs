// ROCOLA OS (la 65, K-1): LO QUE NO SE PUDO LEER NO SE PISA.
// Varias listas se leen una vez, se quedan en memoria y despues se escriben enteras. Si esa unica lectura fallaba (el disco ocupado, sin memoria), la lista
// quedaba vacia como si no hubiera nada, y lo siguiente que se guardara borraba lo de antes: los perfiles de la noche, el resumen de cada noche, las monedas por
// hora, el diario de la papelera de la musica... La misma forma que ya se uso con los telefonos, las escondidas y el «Nunca» del infinito:
//   - lo que fallo se vuelve a leer a los 2 s (o en el momento, si se va a guardar);
//   - sin haber leido lo de antes no se escribe encima: lo que se conto mientras se junta con lo leido;
//   - si de verdad no hay manera, el archivo se aparta con otro nombre («.no-se-lee») y se sigue.
// Lo que se puede volver a medir o a pedir (volumenes, letras, portadas) no lo usa. Se llama con el cerrojo de quien lo tiene.
using System;
using System.IO;

namespace Rocola
{
    internal sealed class RocolaOsNoPisa
    {
        internal const int ReleeMs = 2000, ApartaMs = 60000;
        private readonly string funcion;
        private long malaMs, desdeMs;   // (0: la ultima lectura fue buena)
        internal RocolaOsNoPisa(string funcion) { this.funcion = funcion; }
        internal bool Mala { get { return malaMs != 0; } }
        internal void Reinicia() { malaMs = 0; }
        // ¿hay que leer? La primera vez, y otra vez si fallo (a los 2 s; con 'ya', en el momento)
        internal bool Toca(bool leido, bool ya = false) { return !leido || (malaMs != 0 && (ya || Environment.TickCount64 - malaMs >= ReleeMs)); }
        // los renglones (ninguno si no hay archivo o si no se pudo leer: entonces queda Mala)
        internal string[] Lee(string ruta)
        {
            try { string[] l = File.Exists(ruta) ? File.ReadAllLines(ruta) : new string[0]; malaMs = 0; return l; }
            catch (Exception ex)
            {
                long t = Math.Max(1, Environment.TickCount64);
                if (malaMs == 0) { desdeMs = t; RocolaOs.Falla(funcion, "leer " + Path.GetFileName(ruta) + " (se vuelve a intentar; mientras, no se guarda encima)", ex); }
                malaMs = t; return new string[0];
            }
        }
        // antes de escribir con la lectura Mala: true si ya se puede (el que no se deja leer queda aparte). Sin 'ya', solo tras un minuto sin poder leerlo
        internal bool Aparta(string ruta, bool ya = false)
        {
            if (malaMs == 0) return true;
            if (!ya && Environment.TickCount64 - desdeMs < ApartaMs) return false;
            try { if (File.Exists(ruta)) File.Move(ruta, ruta + ".no-se-lee", true); } catch { return false; }
            malaMs = 0; return true;
        }
    }
}
