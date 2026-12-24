using System.Collections.Generic;
using UnityEngine;

namespace Chatarra
{
    /// <summary>Lo que el jugador tiene: mejoras (se pagan con XP), trajes y temas (se pagan con tuercas).</summary>
    public static class Garaje
    {
        public const int MEJORAS = 6;
        public static readonly string[] Nombre = { "PROPULSORES", "ALERONES", "BLINDAJE", "MOTOR", "CABINA", "CAÑONES" };
        public static readonly string[][] Nivel =
        {
            new[] { "hélice nueva", "turbinas auxiliares", "anillo de plasma" }, new[] { "tablas atornilladas", "alerones móviles", "aletas de luz" }, new[] { "tapas de olla", "placas reactivas", "piel de cerámica" },
            new[] { "filtro cromado", "compresor y escapes", "corazón despierto" }, new[] { "vidrio doble", "limpiaparabrisas", "radar" }, new[] { "anillos de bronce", "cañón doble", "bobinas al rojo" }
        };
        public static readonly string[] Efecto = { "más velocidad y turbo", "más giro, menos deriva", "+10 de casco", "Aliento más rápido", "vidrio más limpio", "+10 % de daño" };
        static readonly int[] CostoN = { 80, 200, 420 };
        public static readonly string[] Trajes = { "OVEROL DE REMEDIOS", "BUZO DE PUERTO", "PONCHO DE DOSEL", "ESCAFANDRA REMENDADA" }, Temas = { "PINTURA ORIGINAL", "FERIA", "GALLINERO", "CONSTELACIÓN" };
        public static readonly int[] PrecioTraje = { 0, 300, 450, 700 }, PrecioTema = { 0, 350, 500, 800 };

        public static readonly int[] mejora = new int[MEJORAS]; public static int traje, tema, tengoTraje = 1, tengoTema = 1, xp, ganadas;

        public static void Leer(int nivel, int resto)
        {
            for (int i = 0; i < MEJORAS; i++) mejora[i] = Mathf.Clamp(PlayerPrefs.GetInt("mej" + i, 0), 0, 3);
            traje = PlayerPrefs.GetInt("traje", 0); tema = PlayerPrefs.GetInt("tema", 0); tengoTraje = PlayerPrefs.GetInt("trajes", 1) | 1; tengoTema = PlayerPrefs.GetInt("temas", 1) | 1; ganadas = PlayerPrefs.GetInt("ganadas", 0);
            if (PlayerPrefs.HasKey("xpLibre")) xp = PlayerPrefs.GetInt("xpLibre");
            else { xp = resto; for (int n = 1; n < nivel; n++) xp += Juego.Costo(n); } // quien ya jugó la primera versión conserva toda su experiencia
        }
        public static void Guardar()
        {
            for (int i = 0; i < MEJORAS; i++) PlayerPrefs.SetInt("mej" + i, mejora[i]);
            PlayerPrefs.SetInt("traje", traje); PlayerPrefs.SetInt("tema", tema); PlayerPrefs.SetInt("trajes", tengoTraje); PlayerPrefs.SetInt("temas", tengoTema); PlayerPrefs.SetInt("xpLibre", xp); PlayerPrefs.SetInt("ganadas", ganadas); PlayerPrefs.SetInt("banco", Juego.I.banco); PlayerPrefs.Save();
        }
        public static int Costo(int i) { return mejora[i] >= 3 ? 0 : CostoN[mejora[i]]; }
        public static bool Mejorar(int i) { if (mejora[i] >= 3 || xp < Costo(i)) return false; xp -= Costo(i); mejora[i]++; Guardar(); return true; }
        public static bool Comprar(bool esTraje, int k)
        {
            int p = esTraje ? PrecioTraje[k] : PrecioTema[k]; if (Juego.I.banco < p) return false; Juego.I.banco -= p;
            if (esTraje) { tengoTraje |= 1 << k; traje = k; } else { tengoTema |= 1 << k; tema = k; } Guardar(); return true;
        }
        public static bool Tengo(bool esTraje, int k) { return ((esTraje ? tengoTraje : tengoTema) >> k & 1) == 1; }

        /// <summary>El humo del motor también se viste.</summary>
        public static Color Humo(Color c)
        {
            if (tema == 1) { var h = Color.HSVToRGB(Mathf.Repeat(Juego.I.reloj * .35f, 1), .55f, .95f); h.a = c.a; return h; }
            if (tema == 2) return new Color(.95f, .92f, .85f, c.a);
            if (tema == 3) return Random.value < .4f ? new Color(1, .95f, .7f, c.a) : new Color(.42f, .36f, .85f, c.a);
            return c;
        }

        // ---------------------------------------------------------------- paletas: color original → color del tema
        static readonly string[] De = { "#B5541C", "#8A3D17", "#3FA7A0", "#8C8780", "#7A4E2B", "#5E3A1E", "#D9E6E2", "#94633A" };
        static readonly string[][] A =
        {
            null,
            new[] { "#D8322B", "#F4EFE0", "#F2C230", "#2E9BD6", "#A8312A", "#7A211C", "#F4EFE0", "#F2C230" },   // Feria
            new[] { "#F3EBDD", "#E0A23A", "#D8382B", "#CDBB93", "#A8743E", "#7E5328", "#FFF4E0", "#C98A44" },   // Gallinero
            new[] { "#232C63", "#161C42", "#6E5BD6", "#46508F", "#30366E", "#1E2350", "#5A66B0", "#6E5BD6" },   // Constelación
            new[] { "#E4EAE2", "#12606B", "#FF7A2F", "#AEBFBF", "#8A6A45", "#5F4A32", "#F4F4EC", "#B0834E" },   // Gaviota Coja
            new[] { "#2E8B57", "#0F3D2E", "#E0457B", "#B8C4BC", "#6B8E23", "#3A5A2A", "#CFE3D4", "#8DB600" },   // Colibrí de Lata
            new[] { "#23262F", "#15171C", "#19E3FF", "#3A3E48", "#2A2D35", "#1C1E24", "#C8CCD4", "#30343C" },   // Navaja
            new[] { "#2A3058", "#1B1F3B", "#B8733A", "#C8CCD4", "#7A4A24", "#3A4266", "#F4F7FF", "#3D7BFF" },   // Pararrayos
        };
        static readonly Dictionary<string, string>[] mapas = new Dictionary<string, string>[8];
        public static int Paleta(int nave, int tema) { return tema > 0 ? tema : nave == 4 ? 7 : nave == 3 ? 6 : nave == 2 ? 5 : nave == 1 ? 4 : 0; }
        public static string Tinte(int paleta, string hex)
        {
            if (paleta <= 0) return hex;
            if (mapas[paleta] == null) { mapas[paleta] = new Dictionary<string, string>(); for (int i = 0; i < De.Length; i++) mapas[paleta][De[i]] = A[paleta][i]; }
            string r; return mapas[paleta].TryGetValue(hex, out r) ? r : hex;
        }
    }

    /// <summary>Piezas que se ponen y se quitan sobre una raíz común. Sirve para la avioneta por fuera y para la cabina.</summary>
    public class Armario
    {
        public readonly Transform raiz; readonly Dictionary<string, Modelo> todo = new Dictionary<string, Modelo>(); readonly HashSet<Modelo> puesto = new HashSet<Modelo>();
        public Armario(Transform r) { raiz = r; }
        public void Vaciar() { puesto.Clear(); }
        public Modelo Pon(string nombre, int paleta = 0, Transform padre = null)
        {
            string k = nombre + "|" + paleta; Modelo m; if (!todo.TryGetValue(k, out m)) { m = Modelo.Crear(nombre, padre == null ? raiz : padre, 1, paleta); todo[k] = m; }
            puesto.Add(m); return m;
        }
        public void Listo() { foreach (var m in todo.Values) if (m.go.activeSelf != puesto.Contains(m)) m.go.SetActive(puesto.Contains(m)); }
        public static void Niveles(Modelo m, string[] claves, int[] niv) { for (int i = 0; i < claves.Length; i++) for (int n = 1; n <= 3; n++) m.G(claves[i] + n).gameObject.SetActive(niv[i] >= n); }
    }

    /// <summary>La avioneta vista desde fuera, con todo lo que le hayas puesto.</summary>
    public class Avioneta
    {
        static readonly string[] Claves = { "prop", "aler", "blin", "motor", "cab", "canon" };
        public readonly GameObject go; public Transform tr { get { return go.transform; } } readonly Armario a; Modelo cuerpo, mej, colibri;
        public Avioneta(Transform padre) { go = new GameObject("Avioneta"); go.transform.SetParent(padre, false); go.transform.localScale = Vector3.one * 1.15f; a = new Armario(go.transform); }
        public void Vestir(int nave, int tema, int traje)
        {
            a.Vaciar(); int p = Garaje.Paleta(nave, tema); cuerpo = a.Pon("tosferina", p); mej = a.Pon("mejoras_fuera"); a.Pon("piloto_" + traje); if (nave == 1) a.Pon("gaviota_fuera"); colibri = nave == 2 ? a.Pon("colibri_fuera") : null; if (nave == 3) a.Pon("navaja_fuera"); if (nave == 4) a.Pon("pararrayos_fuera"); if (tema > 0) a.Pon("tema_" + tema + "_fuera"); a.Listo();
            Armario.Niveles(mej, Claves, Garaje.mejora); cuerpo.G("helice").gameObject.SetActive(Garaje.mejora[0] == 0);
        }
        public void Girar(float grados, float t)
        {
            var q = Quaternion.Euler(0, 0, grados); cuerpo.G("helice").localRotation = q; mej.G("prop1").localRotation = q; mej.G("cab3").localRotation = Quaternion.Euler(0, t * 60, 0); mej.G("motor3").localScale = Vector3.one * (1 + .08f * Mathf.Sin(t * 5));
            if (colibri != null) { colibri.G("rotor_i").localRotation = Quaternion.Euler(0, grados * 1.3f, 0); colibri.G("rotor_d").localRotation = Quaternion.Euler(0, -grados * 1.3f, 0); }
        }
    }
}
