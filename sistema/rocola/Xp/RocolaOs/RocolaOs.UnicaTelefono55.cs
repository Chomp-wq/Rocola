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
                UnicaTarjeta.Nueva("CUANDO ALGO FALLA", unicaTelColor, 1,
                    UnicaB.Os("Botón «Algo pasó»", "Debajo de «Ahora suena»: «Se tragó una moneda», «Se trabó», «Sonó mal» u «Otra cosa». La rocola guarda lo de esos minutos (y con «Sonó mal», los últimos 20 s de sonido) y sale en la bitácora de la USB y del teléfono. Se guardan los últimos 20.", RocolaOsAlgoPaso.Clave, nuevo: true)),
            };
        }

    }
}
