// ROCOLA OS (la 55, encargo de claude/55-telefono): LA CUARTA PESTANA DE CTRL+F3 -> TELEFONO, «MAS FUNCIONES»: los interruptores de F35, B29, T1 y T2 (no caben sin
// desplazar en la de «Telefonos», como hizo TF con «Pedir musica»). Todos APAGADOS de fabrica; valen al momento.
namespace Rocola
{
    public partial class Form1
    {
        private UnicaTarjeta[] UnicaTel55Tarjetas(UnicaCtx u)
        {
            return new[]
            {
                UnicaTarjeta.Nueva("EN LA PANTALLA DE LA ROCOLA", unicaTelColor, 0,
                    UnicaB.Os("Anuncios del bar", "Desde «Y más» del teléfono del dueño: un aviso con su etiqueta «AVISO DEL BAR» y borde dorado, entre los avisos de la atracción y arriba en el reposo con música, en los días y horas que elijas. Nunca mientras alguien elige.", RocolaOsAnuncioBar.Clave, nuevo: true)),
            };
        }

    }
}
