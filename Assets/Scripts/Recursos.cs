using UnityEngine;

namespace Chatarra
{
    /// <summary>Referencias que la escena guarda para que entren en el APK.</summary>
    public class Recursos : MonoBehaviour
    {
        public Material mundo, brillo, humo, cielo, mar, horno, estrellas, copia;
        static Recursos i;
        public static Recursos I { get { if (i == null) i = Object.FindFirstObjectByType<Recursos>(); return i; } }
    }
}
