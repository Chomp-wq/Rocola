// LA PRUEBA DE LA TABLA DE AUTORES: rocola-xp --prueba-autores65 (parejas conocidas, falsas, nombres, titulos con adornos, tiempos y memoria)
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsAutores65Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-autores65", Corre); }

        private static int mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "  BIEN " : "  MAL  ") + que); if (!ok) mal++; }

        private static readonly string[] Verdad = {
            "Agustín Lara:María Bonita;Palabras de mujer;Solamente una vez;Piensa en mí;Noche de ronda;Farolito;Veracruz;Granada;Mujer;Aventurera;Pecadora;Amor de mis amores;Arráncame la vida;Humo en los ojos",
            "Consuelo Velázquez:Bésame mucho;Amar y vivir;Cachito;Que seas feliz;Verdad amarga",
            "José Alfredo Jiménez:El Rey;Ella;Paloma querida;Camino de Guanajuato;Amanecí en tus brazos;Si nos dejan;Un mundo raro",
            "Juan Gabriel:Amor eterno;Querida;Hasta que te conocí;No tengo dinero;Abrázame muy fuerte",
            "Álvaro Carrillo:Sabor a mí;Sabrá Dios;Luz de luna", "Roberto Cantoral:El reloj;La barca;El triste",
            "Armando Manzanero:Somos novios;Contigo aprendí;Esta tarde vi llover;Adoro", "María Grever:Júrame;Cuando vuelva a tu lado",
            "Gonzalo Curiel:Vereda tropical;Incertidumbre", "Luis Demetrio:La puerta", "Pedro Flores:Obsesión", "Rafael Hernández:Lamento borincano;Capullito de alelí",
            "César Portillo de la Luz:Contigo en la distancia;Delirio", "Ernesto Lecuona:Siboney;Siempre en mi corazón", "Cuco Sánchez:Anillo de compromiso;Fallaste corazón",
            "Tomás Méndez:Cucurrucucú paloma;Paloma negra", "José Luis Perales:¿Y cómo es él?;Un velero llamado libertad", "Manuel Alejandro:Soy rebelde;Se nos rompió el amor",
            "Marco Antonio Solís:Si no te hubieras ido", "Joan Sebastian:Tatuajes", "Leo Dan:Mary es mi amor", "John Lennon:Imagine", "Paul McCartney:Yesterday;Let It Be" };

        private static readonly string[] Falsas = {
            "Agustín Lara:Bésame mucho;El Rey;Amor eterno;Sabor a mí;Somos novios;El reloj", "José Alfredo Jiménez:María Bonita;Amor eterno;Bésame mucho;Querida",
            "Juan Gabriel:El Rey;Solamente una vez;Sabor a mí", "Consuelo Velázquez:María Bonita;Paloma negra;Júrame", "Armando Manzanero:Bésame mucho;Piensa en mí;El Rey",
            "Álvaro Carrillo:Contigo aprendí;Noche de ronda", "John Lennon:María Bonita;Bésame mucho", "Cuco Sánchez:Amor eterno", "Roberto Carlos:Palabras de mujer" };

        private static readonly string[] Adornos = { "el rey", "rey", "01 maria bonita", "maria bonita en vivo", "maria bonita remasterizado 2011", "maria bonita 2011 remaster",
            "María Bonita (En Vivo)", "Solamente Una Vez - Remasterizado", "05 - Piensa en Mí", "La barca", "barca", "amor eterno feat alguien", "Amor Eterno (feat. Alguien)", "03. Sabor A Mí", "Bésame Mucho [Remastered]" };

        private static int Corre(string[] args)
        {
            long antes = GC.GetTotalMemory(true), pide0 = GC.GetAllocatedBytesForCurrentThread();
            Stopwatch r = Stopwatch.StartNew();
            int n = RocolaOsAutores.Titulos;
            r.Stop();
            long pide = GC.GetAllocatedBytesForCurrentThread() - pide0, queda = GC.GetTotalMemory(true) - antes;
            Console.WriteLine("autores " + RocolaOsAutores.Autores + ", titulos " + n);
            Console.WriteLine("carga " + r.Elapsed.TotalMilliseconds.ToString("0.0") + " ms; queda en memoria " + (queda / 1024) + " KB; pide al cargar " + (pide / 1024) + " KB");
            Si("la tabla tiene al menos 180 autores y 3000 titulos", RocolaOsAutores.Autores >= 180 && n >= 3000);
            Si("queda en menos de 2500 KB", queda < 2500 * 1024);

            int buenas = 0;
            foreach (string l in Verdad) buenas += Parejas(l, true);
            Si("al menos 60 parejas verdaderas probadas (" + buenas + ")", buenas >= 60);
            int falsas = 0;
            foreach (string l in Falsas) falsas += Parejas(l, false);
            Si("al menos 25 falsas probadas (" + falsas + ")", falsas >= 25);

            foreach (string nombre in new[] { "agustin lara", "jose alfredo", "jose alfredo jimenez", "consuelito velazquez", "juan gabriel", "manzanero" })
                Si("es autor: " + nombre, RocolaOsAutores.EsAutor(nombre, out int a) && a >= 0 && RocolaOsAutores.Nombre(a).Length > 0);
            foreach (string nombre in new[] { "mijares", "maria bonita", "agustin", "lara", "rocio durcal", "luis miguel", "banda la kondena", "" })
                Si("no es autor: «" + nombre + "»", !RocolaOsAutores.EsAutor(nombre, out int a) && a == -1);
            Si("autor que no existe: sin nombre y sin titulos", RocolaOsAutores.Nombre(-1) == "" && RocolaOsAutores.Nombre(100000) == "" && !RocolaOsAutores.Escribio(-1, "rey"));
            Si("titulo que no existe: nadie", RocolaOsAutores.De("zzz cancion que no existe").Length == 0 && RocolaOsAutores.De("").Length == 0 && RocolaOsAutores.De(null).Length == 0);
            foreach (string t in Adornos) Si("con adornos: " + t, RocolaOsAutores.De(t).Length > 0);

            string[] limpios = { "maria bonita", "el rey", "01 maria bonita", "maria bonita en vivo remasterizado 2011", "amor eterno feat alguien", "zzz cancion que no existe" };
            RocolaOsAutores.EsAutor("agustin lara", out int lara);
            int si = 0;
            foreach (string t in limpios) if (RocolaOsAutores.Escribio(lara, t)) si++;
            long m0 = GC.GetAllocatedBytesForCurrentThread();
            r.Restart();
            for (int i = 0; i < 20000; i++) foreach (string t in limpios) if (RocolaOsAutores.Escribio(lara, t)) si++;
            r.Stop();
            long mem = GC.GetAllocatedBytesForCurrentThread() - m0;
            Console.WriteLine("buscar un titulo: " + (r.Elapsed.TotalMilliseconds * 1000 / (20000 * limpios.Length)).ToString("0.000") + " us; memoria pedida en 120000: " + mem + " bytes (" + si + ")");
            Si("buscar no pide memoria", mem < 1024);
            Console.WriteLine(mal == 0 ? "TODO BIEN" : "MAL: " + mal);
            return mal == 0 ? 0 : 1;
        }

        private static int Parejas(string linea, bool deben)
        {
            string[] c = linea.Split(':', 2);
            bool hay = RocolaOsAutores.EsAutor(MotorBusqueda.Normaliza(c[0]), out int a);
            int n = 0;
            foreach (string t in c[1].Split(';'))
            {
                Si((deben ? "" : "NO ") + c[0] + " escribio " + t, hay && RocolaOsAutores.Escribio(a, MotorBusqueda.Normaliza(t)) == deben);
                n++;
            }
            return n;
        }
    }
}
