using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cromacorre
{
    public enum Item { Arcoiris = 0, Escudo = 1, Lento = 2, Iman = 3 }

    public enum Vista { Tercera = 0, Primera = 1, RV = 2, RA = 3 }

    [Serializable]
    class DatosProgreso
    {
        public int desbloqueado;               // índice del nivel más alto disponible
        public List<int> estrellas = new List<int>();   // máscara de bits por nivel
        public List<int> intentos = new List<int>();
        public List<bool> completados = new List<bool>();
        public int vidas = Progreso.VidasMax;
        public long ultimaVida;                // DateTime.UtcNow.Ticks de la última recarga
        public List<int> items = new List<int> { 2, 2, 2, 2 };
        public List<string> medallas = new List<string>();
        public int recordInfinito;
        public int vista;
        public int muertes, portales, toquesLogo;
    }

    /// <summary>Progreso guardado en PlayerPrefs: niveles, estrellas, intentos, vidas, ítems, medallas y récord.</summary>
    public static class Progreso
    {
        public const int VidasMax = 5;
        public static readonly TimeSpan Recarga = TimeSpan.FromMinutes(10);
        const string Clave = "cromacorre_progreso_v2";
        static DatosProgreso d;

        public static event Action<string> MedallaNueva;

        static DatosProgreso D
        {
            get
            {
                if (d != null) return d;
                try { d = JsonUtility.FromJson<DatosProgreso>(PlayerPrefs.GetString(Clave, "")); } catch { d = null; }
                if (d == null) d = new DatosProgreso { ultimaVida = DateTime.UtcNow.Ticks };
                while (d.items.Count < 4) d.items.Add(2);
                return d;
            }
        }

        public static void Guardar()
        {
            PlayerPrefs.SetString(Clave, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }

        static void Asegurar(List<int> l, int i) { while (l.Count <= i) l.Add(0); }
        static void Asegurar(List<bool> l, int i) { while (l.Count <= i) l.Add(false); }

        // ---------------------------------------------------------- Niveles
        public static int Desbloqueado => D.desbloqueado;
        public static bool Disponible(int i) => i <= D.desbloqueado;

        public static int Estrellas(int nivel) { Asegurar(D.estrellas, nivel); return D.estrellas[nivel]; }
        public static int ContarEstrellas(int nivel) { int m = Estrellas(nivel), c = 0; while (m != 0) { c += m & 1; m >>= 1; } return c; }
        public static int EstrellasTotales(int niveles) { int t = 0; for (int i = 0; i < niveles; i++) t += ContarEstrellas(i); return t; }

        public static int Intentos(int nivel) { Asegurar(D.intentos, nivel); return D.intentos[nivel]; }
        public static void SumarIntento(int nivel) { Asegurar(D.intentos, nivel); D.intentos[nivel]++; Guardar(); }

        public static bool Completado(int nivel) { Asegurar(D.completados, nivel); return D.completados[nivel]; }

        /// <summary>Devuelve true si es la primera vez que se completa.</summary>
        public static bool Completar(int nivel, int mascaraEstrellas, int totalNiveles)
        {
            Asegurar(D.estrellas, nivel);
            Asegurar(D.completados, nivel);
            D.estrellas[nivel] |= mascaraEstrellas;
            bool primera = !D.completados[nivel];
            D.completados[nivel] = true;
            D.desbloqueado = Mathf.Clamp(Mathf.Max(D.desbloqueado, nivel + 1), 0, totalNiveles - 1);
            Guardar();
            return primera;
        }

        // ---------------------------------------------------------- Vidas
        static void Recargar()
        {
            var ahora = DateTime.UtcNow.Ticks;
            if (D.vidas >= VidasMax) { D.ultimaVida = ahora; return; }
            long paso = Recarga.Ticks;
            long ganadas = (ahora - D.ultimaVida) / paso;
            if (ganadas <= 0) return;
            D.vidas = (int)Math.Min(VidasMax, D.vidas + ganadas);
            D.ultimaVida = D.vidas >= VidasMax ? ahora : D.ultimaVida + ganadas * paso;
            Guardar();
        }

        public static int Vidas { get { Recargar(); return D.vidas; } }

        /// <summary>Segundos para la próxima vida (0 si están llenas).</summary>
        public static int SegundosParaVida
        {
            get
            {
                Recargar();
                if (D.vidas >= VidasMax) return 0;
                long falta = D.ultimaVida + Recarga.Ticks - DateTime.UtcNow.Ticks;
                return Mathf.Max(0, (int)(falta / TimeSpan.TicksPerSecond));
            }
        }

        public static void PerderVida()
        {
            Recargar();
            if (D.vidas >= VidasMax) D.ultimaVida = DateTime.UtcNow.Ticks;
            D.vidas = Mathf.Max(0, D.vidas - 1);
            D.muertes++;
            Guardar();
            if (D.vidas == 0) Otorgar("paciencia");
            if (D.muertes >= 50) Otorgar("kamikaze");
        }

        // ---------------------------------------------------------- Ítems
        public static int CantidadItem(Item i) => D.items[(int)i];
        public static bool UsarItem(Item i) { if (D.items[(int)i] <= 0) return false; D.items[(int)i]--; Guardar(); return true; }
        public static void DarItem(Item i, int n = 1) { D.items[(int)i] += n; Guardar(); }

        public static string NombreItem(Item i)
        {
            switch (i)
            {
                case Item.Arcoiris: return "Esfera arcoíris";
                case Item.Escudo: return "Escudo";
                case Item.Lento: return "Reloj lento";
                default: return "Imán";
            }
        }

        public static string DescripcionItem(Item i)
        {
            switch (i)
            {
                case Item.Arcoiris: return "Toca el botón en la partida: 8 s pisando cualquier color";
                case Item.Escudo: return "La primera caída no cuesta vida";
                case Item.Lento: return "Todo el nivel un 20 % más lento";
                default: return "Atrae estrellas y llaves cercanas";
            }
        }

        // ---------------------------------------------------------- Récord, vista, contadores
        public static int RecordInfinito => D.recordInfinito;
        public static bool NuevoRecord(int metros) { if (metros <= D.recordInfinito) return false; D.recordInfinito = metros; Guardar(); return true; }

        public static Vista VistaActual { get => (Vista)D.vista; set { D.vista = (int)value; Guardar(); } }

        public static void SumarPortal() { D.portales++; if (D.portales >= 10) Otorgar("viajero"); Guardar(); }
        public static void ToqueLogo() { D.toquesLogo++; if (D.toquesLogo >= 7) Otorgar("curioso"); Guardar(); }

        // ---------------------------------------------------------- Medallas
        public static bool TieneMedalla(string id) => D.medallas.Contains(id);

        public static void Otorgar(string id)
        {
            if (D.medallas.Contains(id) || Medallas.Buscar(id) == null) return;
            D.medallas.Add(id);
            Guardar();
            MedallaNueva?.Invoke(id);
        }

        public static int MedallasObtenidas => D.medallas.Count;

        public static void Reiniciar() { d = new DatosProgreso { ultimaVida = DateTime.UtcNow.Ticks }; Guardar(); }
    }
}
