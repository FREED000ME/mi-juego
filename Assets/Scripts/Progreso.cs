using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    public enum Medalla { Ninguna = 0, Bronce = 1, Plata = 2, Oro = 3, Diamante = 4 }

    [System.Serializable]
    public class DatosGuardados
    {
        public int dinero = 80;
        public int mision;
        public string bici = "bici_urbana";
        public int colorBici = 4;
        public string casco = "casco_0", playera = "playera_0", pantalon = "pantalon_0", tenis = "tenis_0", mochila = "mochila_0";
        public int piel = 1;
        public List<string> comprados = new List<string>();
        public List<string> medallaId = new List<string>();
        public List<int> medallaVal = new List<int>();
        public List<float> medallaMejor = new List<float>();
        public List<string> logros = new List<string>();
        public List<string> consumibleId = new List<string>();
        public List<int> consumibleN = new List<int>();
        public float distancia;
        public int entregas, mejorCombo, entregasNoche, huidasPerro, huidasAuto;
        public float hora = 9f;
        public bool autoPedal = true;
        public float volumen = 1f;
        public int calidad = 1;
        public bool tutorial;
        public float salud = 100f, energia = 100f;
        public bool modoBotones, invertirGiro;
        public float sensibilidad = 1f;
        public bool tutorialControles;
        public bool vibracion = true;
        public int lluviaEntregas;
        public int version;
    }

    /// <summary>Guardado en PlayerPrefs (JSON): dinero, compras, atuendo, misiones, medallas y logros.</summary>
    public static class Progreso
    {
        const string Clave = "PedalExpress.v1";
        public static DatosGuardados D = new DatosGuardados();

        public static void Cargar()
        {
            string json = PlayerPrefs.GetString(Clave, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { D = JsonUtility.FromJson<DatosGuardados>(json) ?? new DatosGuardados(); }
                catch { D = new DatosGuardados(); }
            }
            // partidas guardadas por versiones anteriores: los campos nuevos llegan en cero
            if (D.version < 3)
            {
                if (D.salud <= 0) D.salud = 100f;
                if (D.energia <= 0) D.energia = 100f;
                if (D.sensibilidad < .5f) D.sensibilidad = 1f;
                if (D.volumen <= 0 && D.version == 0) D.volumen = 1f;
                D.vibracion = true;
                D.version = 3;
            }
            foreach (var a in Catalogo.Todos)
                if (a.precio == 0 && a.cat != Categoria.Consumible && !D.comprados.Contains(a.id)) D.comprados.Add(a.id);
        }

        public static void Guardar()
        {
            PlayerPrefs.SetString(Clave, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }

        public static void Borrar()
        {
            D = new DatosGuardados();
            Cargar();
            Guardar();
        }

        public static bool Tiene(string id) => D.comprados.Contains(id);

        public static Medalla MedallaDe(string id)
        {
            int i = D.medallaId.IndexOf(id);
            return i < 0 ? Medalla.Ninguna : (Medalla)D.medallaVal[i];
        }

        public static float MejorDe(string id, float defecto)
        {
            int i = D.medallaId.IndexOf(id);
            return i < 0 || i >= D.medallaMejor.Count ? defecto : D.medallaMejor[i];
        }

        /// <summary>Guarda la medalla si es mejor. Devuelve la medalla anterior.</summary>
        public static Medalla PonerMedalla(string id, Medalla m, float marca, bool mayorEsMejor)
        {
            int i = D.medallaId.IndexOf(id);
            if (i < 0)
            {
                D.medallaId.Add(id); D.medallaVal.Add((int)m); D.medallaMejor.Add(marca);
                return Medalla.Ninguna;
            }
            while (D.medallaMejor.Count < D.medallaId.Count) D.medallaMejor.Add(0);
            var antes = (Medalla)D.medallaVal[i];
            if ((int)m > D.medallaVal[i]) D.medallaVal[i] = (int)m;
            float mejor = D.medallaMejor[i];
            if (mayorEsMejor ? marca > mejor : (marca < mejor || mejor <= 0)) D.medallaMejor[i] = marca;
            return antes;
        }

        public const int MaxConsumible = 5;

        public static int Consumibles(string id)
        {
            int i = D.consumibleId.IndexOf(id);
            return i < 0 ? 0 : D.consumibleN[i];
        }

        public static void SumarConsumible(string id, int n)
        {
            int i = D.consumibleId.IndexOf(id);
            if (i < 0) { D.consumibleId.Add(id); D.consumibleN.Add(Mathf.Max(0, n)); }
            else D.consumibleN[i] = Mathf.Clamp(D.consumibleN[i] + n, 0, MaxConsumible);
        }

        public static Color ColorMedalla(Medalla m)
        {
            switch (m)
            {
                case Medalla.Bronce: return new Color(.85f, .52f, .25f);
                case Medalla.Plata: return new Color(.8f, .83f, .88f);
                case Medalla.Oro: return new Color(1f, .82f, .2f);
                case Medalla.Diamante: return new Color(.55f, .95f, 1f);
                default: return new Color(.4f, .4f, .42f);
            }
        }

        public static string NombreMedalla(Medalla m)
        {
            switch (m)
            {
                case Medalla.Bronce: return "Bronce";
                case Medalla.Plata: return "Plata";
                case Medalla.Oro: return "Oro";
                case Medalla.Diamante: return "Diamante";
                default: return "—";
            }
        }
    }

    public class Logro
    {
        public string id, nombre, desc;
        public int premio = 100;
    }

    public static class Logros
    {
        public static readonly List<Logro> Todos = new List<Logro>
        {
            new Logro { id = "primera_entrega", nombre = "Primer pedido", desc = "Entrega tu primer pedido." },
            new Logro { id = "entregas_10", nombre = "Repartidor fiel", desc = "Entrega 10 pedidos.", premio = 250 },
            new Logro { id = "entregas_50", nombre = "Leyenda del reparto", desc = "Entrega 50 pedidos.", premio = 1000 },
            new Logro { id = "combo_2000", nombre = "Calentando", desc = "Haz un combo de 2,000 puntos." },
            new Logro { id = "combo_10000", nombre = "Acróbata", desc = "Haz un combo de 10,000 puntos.", premio = 300 },
            new Logro { id = "combo_50000", nombre = "Leyenda del asfalto", desc = "Haz un combo de 50,000 puntos.", premio = 1000 },
            new Logro { id = "mortal", nombre = "Mortal atrás", desc = "Aterriza un mortal atrás." },
            new Logro { id = "doble_mortal", nombre = "Doble mortal", desc = "Aterriza un doble mortal.", premio = 400 },
            new Logro { id = "giro_720", nombre = "Trompo", desc = "Aterriza un 720.", premio = 200 },
            new Logro { id = "superman", nombre = "Superhéroe", desc = "Aterriza después de un Superman." },
            new Logro { id = "grind_20", nombre = "Barandal", desc = "Haz grind 20 metros seguidos.", premio = 200 },
            new Logro { id = "perro", nombre = "Mejor amigo… de lejos", desc = "Escapa de un perro." },
            new Logro { id = "perro_5", nombre = "Encantador de perros", desc = "Escapa de 5 perros.", premio = 300 },
            new Logro { id = "tren", nombre = "Más rápido que el tren", desc = "Gana la carrera contra el tren.", premio = 300 },
            new Logro { id = "por_un_pelo", nombre = "Por un pelo", desc = "Sal de la vía justo antes de que pase el tren." },
            new Logro { id = "persecucion", nombre = "Fuga perfecta", desc = "Escapa de un auto que te persigue.", premio = 200 },
            new Logro { id = "policia", nombre = "Inalcanzable", desc = "Escapa de una patrulla.", premio = 300 },
            new Logro { id = "noche", nombre = "Búho", desc = "Entrega un pedido de noche." },
            new Logro { id = "bici_nueva", nombre = "Rueda nueva", desc = "Compra una bici." },
            new Logro { id = "atuendo", nombre = "A la moda", desc = "Compra ropa nueva." },
            new Logro { id = "agua", nombre = "Bien hidratado", desc = "Compra una botella más grande." },
            new Logro { id = "brecha_escuela", nombre = "Vuelo escolar", desc = "Salta del techo de la escuela al gimnasio.", premio = 250 },
            new Logro { id = "brecha_hospital", nombre = "Urgencias aéreas", desc = "Salta del estacionamiento al ala del hospital.", premio = 250 },
            new Logro { id = "oro", nombre = "Dorado", desc = "Consigue una medalla de oro.", premio = 200 },
            new Logro { id = "diamante", nombre = "Diamante en bruto", desc = "Consigue una medalla de diamante.", premio = 500 },
            new Logro { id = "km_10", nombre = "10 kilómetros", desc = "Recorre 10 km.", premio = 200 },
            new Logro { id = "km_50", nombre = "Maratonista", desc = "Recorre 50 km.", premio = 800 },
            new Logro { id = "historia", nombre = "Fin del primer turno", desc = "Completa todas las misiones de la historia.", premio = 2000 },
            new Logro { id = "rico", nombre = "Ahorrador", desc = "Junta $5,000.", premio = 0 },
        };

        public static Logro Buscar(string id)
        {
            foreach (var l in Todos) if (l.id == id) return l;
            return null;
        }
    }
}
