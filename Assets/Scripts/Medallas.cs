namespace Cromacorre
{
    /// <summary>Medallas (logros y huevos de pascua) de la tabla de medallas.</summary>
    public class Medalla
    {
        public string id, nombre, descripcion;
        public bool secreta;   // la descripción se oculta hasta conseguirla
        public Medalla(string id, string nombre, string descripcion, bool secreta = false)
        { this.id = id; this.nombre = nombre; this.descripcion = descripcion; this.secreta = secreta; }
    }

    public static class Medallas
    {
        public static readonly Medalla[] Todas =
        {
            new Medalla("primer_paso", "Primer paso", "Completa el nivel 1"),
            new Medalla("sin_rasgunos", "Sin rasguños", "Completa un nivel sin caerte ni una vez"),
            new Medalla("cazaestrellas", "Cazaestrellas", "Consigue las 3 estrellas de un nivel"),
            new Medalla("constelacion", "Constelación", "Consigue todas las estrellas del juego"),
            new Medalla("corona", "Corona", "Completa los 15 niveles"),
            new Medalla("explorador", "Explorador", "Encuentra un rincón secreto escondido en un mapa", true),
            new Medalla("cabeza_abajo", "Cabeza abajo", "Corre 15 pasos seguidos de cabeza", true),
            new Medalla("arcoiris", "Arcoíris vivo", "Lleva los 6 colores en una sola partida", true),
            new Medalla("viajero", "Viajero", "Usa portales 10 veces"),
            new Medalla("maraton", "Maratón", "Llega a 500 m en el modo infinito"),
            new Medalla("ultramaraton", "Ultramaratón", "Llega a 2000 m en el modo infinito"),
            new Medalla("ojos_slime", "Ojos de slime", "Completa un nivel en primera persona"),
            new Medalla("otra_realidad", "Otra realidad", "Completa un nivel en realidad virtual o aumentada"),
            new Medalla("a_pelo", "A pelo", "Completa el nivel 15 sin usar ítems"),
            new Medalla("paciencia", "Paciencia", "Quédate sin vidas", true),
            new Medalla("kamikaze", "Kamikaze", "Cáete 50 veces", true),
            new Medalla("curioso", "Curioso", "Toca el logotipo 7 veces", true),
        };

        public static Medalla Buscar(string id)
        {
            foreach (var m in Todas) if (m.id == id) return m;
            return null;
        }
    }
}
