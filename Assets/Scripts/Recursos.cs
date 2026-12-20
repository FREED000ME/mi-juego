using UnityEngine;

namespace PedalExpress
{
    /// <summary>Referencias que la escena guarda para que entren en el APK (materiales, sol y mapa OSM opcional).</summary>
    public class Recursos : MonoBehaviour
    {
        public Material ciudad, brillo, brilloNoche, cielo, modelo, sombra;
        public Light sol;
        [Tooltip("Mapa exportado de openstreetmap.org (renombrado a .xml). Vacío = ciudad procedural.")]
        public TextAsset mapaOSM;
        public string nombreCiudad = "Ciudad Pedal";
        [Tooltip("Modelos de Meshy (Assets/Forja3D/Modelos). Los llena Forja3DPreparar.")]
        public System.Collections.Generic.List<ModeloForja> modelos = new System.Collections.Generic.List<ModeloForja>();

        public static Recursos Instancia { get; private set; }
        void Awake() { Instancia = this; }
    }
}
