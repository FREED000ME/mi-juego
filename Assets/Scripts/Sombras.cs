using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Sombras planas que siguen al sol: se le agrega el material de sombra a los renderers de los objetos
    /// que se mueven (bici, repartidor, peatones, autos). Lo estático (árboles, faroles, edificios de Meshy)
    /// lo dibuja el Instanciador con la misma malla.
    /// </summary>
    public static class Sombras
    {
        public static bool Activas = true;

        public static void Agregar(GameObject go)
        {
            if (go == null || Mundo.matSombra == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                var mats = r.sharedMaterials;
                bool ya = false;
                foreach (var m in mats) if (m == Mundo.matSombra) { ya = true; break; }
                if (ya) continue;
                var lista = new List<Material>(mats) { Mundo.matSombra };
                r.sharedMaterials = lista.ToArray();
            }
        }
    }
}
