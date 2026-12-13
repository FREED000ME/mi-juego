using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    public enum Categoria { Bici, Casco, Playera, Pantalon, Tenis, Mochila, Accesorio, Consumible }

    /// <summary>Artículo que se compra en una tienda: bici, ropa, accesorio o consumible.</summary>
    public class Articulo
    {
        public string id, nombre, desc, tienda;
        public Categoria cat;
        public int precio;
        public Color color = Color.white;
        public string forma = "";      // bici: urbana, bmx, montana, fixie, fat, carreras, electrica / casco: casco, gorra, integral
        // estadísticas de bici
        public float vel = 12f, acel = 4.5f, salto = 1f, giro = 1f, trucos = 1f, aterrizaje = 40f, consumo = 1f, agarre = 1f;
        // efectos de accesorios y ropa
        public float capacidad;        // botella (ml)
        public float faro;             // alcance del faro (m)
        public float tiempoExtra;      // mochila térmica (+% tiempo)
        public float amortiguacion;    // menos daño al pedido y más tolerancia
        public float visibilidad;      // ropa reflectante: autos frenan antes
        public float acelExtra = 1f;   // ropa: multiplicador de aceleración
    }

    public static class Catalogo
    {
        public static readonly List<Articulo> Todos = new List<Articulo>();

        static Articulo A(Articulo a) { Todos.Add(a); return a; }

        static Catalogo()
        {
            const string BICIS = "tienda_bicis", ROPA = "tienda_ropa", ACC = "tienda_accesorios", MERC = "mercado";

            // ------------------------------------------------------------ bicis
            A(new Articulo { id = "bici_urbana", nombre = "Urbana Clásica", forma = "urbana", cat = Categoria.Bici, tienda = BICIS, precio = 0,
                vel = 12f, acel = 4.2f, salto = 1f, giro = 1f, trucos = 1f, aterrizaje = 38f, desc = "Tu primera bici. Cumple, sin lujos." });
            A(new Articulo { id = "bici_bmx", nombre = "BMX Callejera", forma = "bmx", cat = Categoria.Bici, tienda = BICIS, precio = 650,
                vel = 11f, acel = 5.6f, salto = 1.35f, giro = 1.25f, trucos = 1.35f, aterrizaje = 45f, desc = "Ligera y ágil: gira y salta más. Menos velocidad punta." });
            A(new Articulo { id = "bici_montana", nombre = "Montaña Todo Terreno", forma = "montana", cat = Categoria.Bici, tienda = BICIS, precio = 950,
                vel = 12.8f, acel = 4.8f, salto = 1.1f, giro = 1f, trucos = 1f, aterrizaje = 55f, amortiguacion = .3f, desc = "Suspensión: aterrizajes duros sin caerte." });
            A(new Articulo { id = "bici_fixie", nombre = "Fixie Neón", forma = "fixie", cat = Categoria.Bici, tienda = BICIS, precio = 1300,
                vel = 15f, acel = 4.6f, salto = .9f, giro = 1.05f, trucos = .9f, aterrizaje = 35f, desc = "Rápida y con estilo. Delicada en los saltos." });
            A(new Articulo { id = "bici_fat", nombre = "Fat Bike Oso", forma = "fat", cat = Categoria.Bici, tienda = BICIS, precio = 1600,
                vel = 12f, acel = 4.4f, salto = 1.05f, giro = .95f, trucos = 1f, aterrizaje = 65f, agarre = 1.35f, amortiguacion = .4f, desc = "Llantas gordas: casi imposible caerse." });
            A(new Articulo { id = "bici_carreras", nombre = "Ruta Carbono 2027", forma = "carreras", cat = Categoria.Bici, tienda = BICIS, precio = 2600,
                vel = 18f, acel = 6f, salto = .85f, giro = .9f, trucos = .85f, aterrizaje = 32f, consumo = .9f, desc = "La más rápida en calle. Nada de piruetas." });
            A(new Articulo { id = "bici_probmx", nombre = "BMX Pro Diamante", forma = "bmx", cat = Categoria.Bici, tienda = BICIS, precio = 3200,
                vel = 13f, acel = 6.2f, salto = 1.6f, giro = 1.35f, trucos = 1.7f, aterrizaje = 55f, desc = "Hecha para combos de diamante." });
            A(new Articulo { id = "bici_electrica", nombre = "E-Bike Asistida", forma = "electrica", cat = Categoria.Bici, tienda = BICIS, precio = 4200,
                vel = 17f, acel = 7f, salto = 1f, giro = 1f, trucos = 1f, aterrizaje = 45f, consumo = .45f, desc = "Motor de asistencia: gastas la mitad de agua." });

            // ------------------------------------------------------------ ropa
            string[] nomCascos = { "Casco básico", "Casco integral BMX", "Gorra al revés", "Casco retro", "Casco aerodinámico" };
            string[] formaCasco = { "casco", "integral", "gorra", "casco", "aero" };
            Color[] colCascos = { new Color(.9f, .9f, .9f), new Color(.1f, .1f, .12f), new Color(.85f, .2f, .2f), new Color(.95f, .75f, .2f), new Color(.2f, .85f, 1f) };
            int[] precioCasco = { 0, 300, 120, 220, 450 };
            for (int i = 0; i < nomCascos.Length; i++)
                A(new Articulo { id = "casco_" + i, nombre = nomCascos[i], forma = formaCasco[i], cat = Categoria.Casco, tienda = ROPA, precio = precioCasco[i], color = colCascos[i], desc = "Protege con estilo." });

            string[] nomPlayera = { "Playera Pedal Express", "Sudadera gris", "Chaqueta reflectante", "Jersey de carreras", "Camisa hawaiana", "Chamarra de mezclilla", "Playera neón" };
            Color[] colPlayera = { new Color(1f, .45f, .1f), new Color(.5f, .5f, .55f), new Color(.85f, 1f, .2f), new Color(.15f, .35f, .9f), new Color(.2f, .75f, .6f), new Color(.25f, .35f, .6f), new Color(1f, .2f, .8f) };
            int[] precioPlayera = { 0, 90, 380, 260, 150, 200, 180 };
            for (int i = 0; i < nomPlayera.Length; i++)
            {
                var a = A(new Articulo { id = "playera_" + i, nombre = nomPlayera[i], cat = Categoria.Playera, tienda = ROPA, precio = precioPlayera[i], color = colPlayera[i], desc = "Ropa para rodar." });
                if (i == 2) { a.visibilidad = 1f; a.desc = "De noche los autos te ven desde lejos y frenan antes."; }
                if (i == 3) { a.acelExtra = 1.05f; a.desc = "Tela ligera: +5 % de aceleración."; }
            }
            string[] nomPant = { "Shorts", "Jeans", "Pants deportivos", "Mallas de ciclismo", "Cargo" };
            Color[] colPant = { new Color(.2f, .25f, .35f), new Color(.2f, .3f, .55f), new Color(.15f, .15f, .15f), new Color(.1f, .1f, .12f), new Color(.45f, .45f, .3f) };
            int[] precioPant = { 0, 110, 90, 200, 130 };
            for (int i = 0; i < nomPant.Length; i++)
                A(new Articulo { id = "pantalon_" + i, nombre = nomPant[i], cat = Categoria.Pantalon, tienda = ROPA, precio = precioPant[i], color = colPant[i], desc = "Cómodos para pedalear." });
            string[] nomTenis = { "Tenis blancos", "Tenis de skate", "Zapatillas de ciclismo", "Botas", "Tenis de colores" };
            Color[] colTenis = { new Color(.95f, .95f, .95f), new Color(.1f, .1f, .1f), new Color(1f, .3f, .2f), new Color(.4f, .28f, .18f), new Color(.3f, 1f, .6f) };
            int[] precioTenis = { 0, 160, 320, 140, 210 };
            for (int i = 0; i < nomTenis.Length; i++)
            {
                var a = A(new Articulo { id = "tenis_" + i, nombre = nomTenis[i], cat = Categoria.Tenis, tienda = ROPA, precio = precioTenis[i], color = colTenis[i], desc = "Buen agarre en los pedales." });
                if (i == 2) { a.acelExtra = 1.06f; a.desc = "Pedaleo eficiente: +6 % de aceleración."; }
            }
            string[] nomMochila = { "Mochila térmica naranja", "Mochila térmica negra", "Mochila térmica turquesa", "Mochila térmica dorada" };
            Color[] colMochila = { new Color(1f, .45f, .1f), new Color(.12f, .12f, .14f), new Color(.1f, .8f, .75f), new Color(1f, .8f, .2f) };
            int[] precioMochila = { 0, 150, 150, 900 };
            for (int i = 0; i < nomMochila.Length; i++)
                A(new Articulo { id = "mochila_" + i, nombre = nomMochila[i], cat = Categoria.Mochila, tienda = ROPA, precio = precioMochila[i], color = colMochila[i], desc = "El color de tu caja de pedidos." });

            // ------------------------------------------------------------ accesorios (pasivos al comprarlos)
            A(new Articulo { id = "botella_500", nombre = "Botella 500 ml", cat = Categoria.Accesorio, tienda = ACC, precio = 0, capacidad = 500, desc = "Botella básica." });
            A(new Articulo { id = "botella_750", nombre = "Botella 750 ml", cat = Categoria.Accesorio, tienda = ACC, precio = 180, capacidad = 750, desc = "+50 % de agua." });
            A(new Articulo { id = "botella_1000", nombre = "Termo 1 litro", cat = Categoria.Accesorio, tienda = ACC, precio = 400, capacidad = 1000, desc = "El doble que la básica." });
            A(new Articulo { id = "botella_1500", nombre = "Dos portabotellas 1.5 L", cat = Categoria.Accesorio, tienda = ACC, precio = 800, capacidad = 1500, desc = "Llegas lejos sin parar." });
            A(new Articulo { id = "botella_2500", nombre = "Hidromochila 2.5 L", cat = Categoria.Accesorio, tienda = ACC, precio = 1700, capacidad = 2500, desc = "Hidratación para todo el turno." });
            A(new Articulo { id = "faro_1", nombre = "Faro LED", cat = Categoria.Accesorio, tienda = ACC, precio = 220, faro = 30, desc = "Ves mejor de noche." });
            A(new Articulo { id = "faro_2", nombre = "Faro potente 2000 lm", cat = Categoria.Accesorio, tienda = ACC, precio = 650, faro = 55, desc = "La noche se vuelve día." });
            A(new Articulo { id = "termica_pro", nombre = "Caja térmica Pro", cat = Categoria.Accesorio, tienda = ACC, precio = 850, tiempoExtra = .15f, desc = "La comida aguanta más: +15 % de tiempo en entregas." });
            A(new Articulo { id = "amortiguador", nombre = "Tija con amortiguador", cat = Categoria.Accesorio, tienda = ACC, precio = 900, amortiguacion = .35f, aterrizaje = 10f, desc = "Menos daño al pedido y +10° de tolerancia al aterrizar." });
            A(new Articulo { id = "llantas", nombre = "Llantas de agarre", cat = Categoria.Accesorio, tienda = ACC, precio = 520, agarre = 1.2f, desc = "Giras más cerrado a alta velocidad." });
            A(new Articulo { id = "timbre", nombre = "Timbre cromado", cat = Categoria.Accesorio, tienda = ACC, precio = 40, desc = "¡Ring ring! Los peatones se apartan antes." });

            // ------------------------------------------------------------ consumibles
            A(new Articulo { id = "isotonica", nombre = "Bebida isotónica", cat = Categoria.Consumible, tienda = MERC, precio = 45, desc = "Rellena tu agua y da 12 s de turbo. Llevas hasta 5." });
            A(new Articulo { id = "agua_botella", nombre = "Botella de agua", cat = Categoria.Consumible, tienda = MERC, precio = 15, desc = "Rellena tu agua al instante. Llevas hasta 5." });
            A(new Articulo { id = "kit_parches", nombre = "Kit de reparación", cat = Categoria.Consumible, tienda = MERC, precio = 60, desc = "Recupera 30 % del estado del pedido. Llevas hasta 5." });
            A(new Articulo { id = "barra", nombre = "Barrita energética", cat = Categoria.Consumible, tienda = MERC, precio = 20, desc = "+35 de energía para pedalear. Llevas hasta 5." });
            const string FARM = "farmacia";
            A(new Articulo { id = "vendaje", nombre = "Vendajes", cat = Categoria.Consumible, tienda = FARM, precio = 35, desc = "Curan raspones: +30 de salud. Llevas hasta 5." });
            A(new Articulo { id = "botiquin", nombre = "Botiquín", cat = Categoria.Consumible, tienda = FARM, precio = 90, desc = "Cura heridas serias: +65 de salud. Llevas hasta 5." });
            A(new Articulo { id = "barra_farm", nombre = "Barrita de proteína", cat = Categoria.Consumible, tienda = FARM, precio = 25, desc = "+35 de energía. Llevas hasta 5." });
        }

        public static Articulo Buscar(string id)
        {
            foreach (var a in Todos) if (a.id == id) return a;
            return null;
        }

        public static List<Articulo> DeTienda(string tienda)
        {
            var r = new List<Articulo>();
            foreach (var a in Todos) if (a.tienda == tienda && !(a.precio == 0 && a.cat != Categoria.Consumible)) r.Add(a);
            return r;
        }

        public static readonly Color[] ColoresBici =
        {
            new Color(.9f, .15f, .15f), new Color(1f, .5f, .1f), new Color(1f, .85f, .15f), new Color(.2f, .8f, .3f),
            new Color(.15f, .6f, 1f), new Color(.55f, .25f, .9f), new Color(1f, .3f, .75f), new Color(.1f, .1f, .12f),
            new Color(.92f, .92f, .92f), new Color(.2f, .9f, .85f),
        };

        public static readonly Color[] TonosPiel =
        {
            new Color(.98f, .82f, .7f), new Color(.88f, .67f, .5f), new Color(.72f, .5f, .35f), new Color(.5f, .34f, .24f), new Color(.35f, .23f, .16f),
        };
    }
}
