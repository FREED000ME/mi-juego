using UnityEngine;

namespace Cromacorre
{
    /// <summary>
    /// Colores como máscara de bits: rojo 1, amarillo 2, azul 4.
    /// Mezclar = sumar bits: rojo + amarillo = naranja (3), amarillo + azul = verde (6),
    /// rojo + azul = morado (5), los tres = marrón (7, "color muerto": no pisa nada).
    /// 0 = cristal (transparente). -1 = neutro (nunca se pisa).
    /// </summary>
    public static class Colores
    {
        public const int Neutro = -1, Cristal = 0, Rojo = 1, Amarillo = 2, Naranja = 3, Azul = 4, Morado = 5, Verde = 6, Marron = 7;

        public static int Mezclar(int actual, int tinta) => actual < 0 ? tinta : (actual | tinta);

        /// <summary>Complementario (símbolo !): rojo↔verde, amarillo↔morado, azul↔naranja.</summary>
        public static int Invertir(int c) => c >= 1 && c <= 6 ? 7 ^ c : c;

        /// <summary>Color del arcoíris para el comodín (esfera multicolor).</summary>
        public static Color Arcoiris(float t) => Color.HSVToRGB(Mathf.Repeat(t, 1f), 0.75f, 1f);

        public static Color Tono(int c)
        {
            switch (c)
            {
                case Cristal: return new Color(0.78f, 0.93f, 1f);
                case Rojo: return new Color(0.89f, 0.22f, 0.25f);
                case Amarillo: return new Color(1f, 0.83f, 0.2f);
                case Naranja: return new Color(1f, 0.55f, 0.16f);
                case Azul: return new Color(0.16f, 0.36f, 0.86f);
                case Morado: return new Color(0.56f, 0.27f, 0.78f);
                case Verde: return new Color(0.22f, 0.72f, 0.38f);
                case Marron: return new Color(0.42f, 0.29f, 0.2f);
                default: return new Color(0.86f, 0.84f, 0.8f); // neutro: piedra clara
            }
        }

        public static string Nombre(int c)
        {
            switch (c)
            {
                case Cristal: return "Cristal";
                case Rojo: return "Rojo";
                case Amarillo: return "Amarillo";
                case Naranja: return "Naranja";
                case Azul: return "Azul";
                case Morado: return "Morado";
                case Verde: return "Verde";
                case Marron: return "Marrón";
                default: return "Neutro";
            }
        }

        /// <summary>Nota musical (Hz) de cada color; al mezclar suena el acorde de sus primarios.</summary>
        public static float Nota(int primario)
        {
            switch (primario)
            {
                case Rojo: return 523.25f;      // Do
                case Amarillo: return 659.25f;  // Mi
                case Azul: return 783.99f;      // Sol
                default: return 1046.5f;        // Do agudo (cristal)
            }
        }
    }
}
