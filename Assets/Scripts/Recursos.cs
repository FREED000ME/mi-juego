using UnityEngine;

namespace Cromacorre
{
    /// <summary>Referencias que la escena guarda para que entren en el APK (shaders, logo y niveles).</summary>
    public class Recursos : MonoBehaviour
    {
        public Material solido;
        public Material vidrio;
        public Material brillo;
        public Material cielo;
        public Texture2D logo;
        public TextAsset[] niveles;

        public static Recursos Instancia { get; private set; }
        void Awake() { Instancia = this; }

        public Material Solido => solido != null ? solido : new Material(Shader.Find("Cromacorre/Solido"));
        public Material Vidrio => vidrio != null ? vidrio : new Material(Shader.Find("Cromacorre/Vidrio"));
        public Material Brillo => brillo != null ? brillo : new Material(Shader.Find("Cromacorre/Brillo"));
        public Material Cielo => cielo != null ? cielo : new Material(Shader.Find("Cromacorre/Cielo"));
    }
}
