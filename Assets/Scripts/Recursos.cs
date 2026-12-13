using UnityEngine;

namespace PedalExpress
{
    /// <summary>Referencias que la escena guarda para que entren en el APK (materiales, sol y mapa OSM opcional).</summary>
    public class Recursos : MonoBehaviour
    {
        public Material ciudad, brillo, brilloNoche, cielo;
        public Light sol;
        [Tooltip("Mapa exportado de openstreetmap.org (renombrado a .xml). Vacío = ciudad procedural.")]
        public TextAsset mapaOSM;
        public string nombreCiudad = "Ciudad Pedal";

        public static Recursos Instancia { get; private set; }
        void Awake() { Instancia = this; }
    }
}
