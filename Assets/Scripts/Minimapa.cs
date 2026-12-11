using System.Collections.Generic;
using UnityEngine;

namespace Cromacorre
{
    /// <summary>
    /// Menú principal: un minimapa 3D con todas las torres en miniatura sobre pedestales,
    /// unidas por un camino. Las bloqueadas se ven grises; la actual brilla y el slime salta encima.
    /// Se desplaza arrastrando y se elige un nivel tocándolo.
    /// </summary>
    public class Minimapa : MonoBehaviour
    {
        public readonly List<Vector3> centros = new List<Vector3>();
        readonly List<Transform> torres = new List<Transform>();
        Transform raiz, aro;
        Slime slime;
        float scroll, scrollObjetivo, scrollMax;
        int actual;
        Recursos rec;
        readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static Vector3 Posicion(int i) => new Vector3(Mathf.Sin(i * 0.85f) * 3.2f, Mathf.Sin(i * 0.5f) * 0.6f, i * 4.6f);

        Material Mat(string clave, Color c, float brillo = 0f, int patron = 0)
        {
            if (mats.TryGetValue(clave, out var m)) return m;
            m = new Material(rec.Solido) { enableInstancing = true };
            m.SetColor("_Color", c);
            m.SetFloat("_Brillo", brillo);
            m.SetFloat("_Patron", patron);
            mats[clave] = m;
            return m;
        }

        public void Construir(Recursos recursos, List<Mapa> mapas, Slime slimeMenu)
        {
            rec = recursos;
            Destruir();
            raiz = new GameObject("Minimapa").transform;
            actual = Mathf.Clamp(Progreso.Desbloqueado, 0, mapas.Count - 1);
            var cubo = Formas.Cubo;
            var hex = Formas.De("hexagono");

            for (int i = 0; i < mapas.Count; i++)
            {
                var mp = mapas[i];
                bool abierto = Progreso.Disponible(i);
                Vector3 c = Posicion(i);
                centros.Add(c);

                // pedestal
                var ped = new GameObject("Pedestal" + i);
                ped.transform.SetParent(raiz, false);
                ped.transform.localPosition = c + Vector3.down * 0.35f;
                ped.transform.localScale = new Vector3(3.4f, 0.5f, 3.4f);
                ped.AddComponent<MeshFilter>().sharedMesh = hex;
                ped.AddComponent<MeshRenderer>().sharedMaterial = Mat(abierto ? "pedestal" : "pedestalOff",
                    abierto ? new Color(0.9f, 0.88f, 0.84f) : new Color(0.35f, 0.36f, 0.42f));

                // torre en miniatura
                var torre = new GameObject("Torre" + i).transform;
                torre.SetParent(raiz, false);
                Vector3 tam = (Vector3)(mp.max - mp.min) + Vector3.one;
                float s = 2.5f / Mathf.Max(tam.x, Mathf.Max(tam.z, tam.y * 0.8f));
                torre.localScale = Vector3.one * s;
                torre.localPosition = c - new Vector3((mp.min.x + tam.x * 0.5f - 0.5f) * s, (mp.min.y - 0.5f) * s - 0.1f, (mp.min.z + tam.z * 0.5f - 0.5f) * s);
                var forma = Formas.De(mp.datos.forma);
                foreach (var kv in mp.bloques)
                {
                    var b = kv.Value;
                    var go = new GameObject("b");
                    go.transform.SetParent(torre, false);
                    go.transform.localPosition = kv.Key;
                    go.AddComponent<MeshFilter>().sharedMesh = b.tipo == TipoBloque.Normal ? forma : cubo;
                    Material mat;
                    if (!abierto) mat = Mat("gris", new Color(0.45f, 0.46f, 0.52f));
                    else if (b.tipo == TipoBloque.Neutro || b.tipo == TipoBloque.Cerrojo) mat = Mat("neutro", Colores.Tono(Colores.Neutro));
                    else if (b.color == Colores.Cristal) mat = Mat("cristal", new Color(0.74f, 0.9f, 0.98f));
                    else mat = Mat("c" + b.color, Colores.Tono(b.color), b.tipo == TipoBloque.Puerta ? 0.3f : 0f, b.color);
                    go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                }
                foreach (var d in mp.dinamicos)
                {
                    var go = new GameObject("d");
                    go.transform.SetParent(torre, false);
                    go.transform.localPosition = d.baseP;
                    go.AddComponent<MeshFilter>().sharedMesh = forma;
                    go.AddComponent<MeshRenderer>().sharedMaterial = abierto ? Mat("c" + d.d.color, Colores.Tono(d.d.color), 0.3f, d.d.color) : Mat("gris", Color.gray);
                }
                // colisionador para tocarla
                var col = torre.gameObject.AddComponent<BoxCollider>();
                col.center = (Vector3)(mp.min + mp.max) * 0.5f;
                col.size = tam + Vector3.one;
                torres.Add(torre);

                // camino hacia la siguiente
                if (i + 1 < mapas.Count)
                {
                    Vector3 sig = Posicion(i + 1);
                    for (int k = 1; k < 6; k++)
                    {
                        var punto = new GameObject("Camino");
                        punto.transform.SetParent(raiz, false);
                        punto.transform.localPosition = Vector3.Lerp(c, sig, k / 6f) + Vector3.down * 0.25f;
                        punto.transform.localScale = new Vector3(0.35f, 0.12f, 0.35f);
                        punto.AddComponent<MeshFilter>().sharedMesh = hex;
                        punto.AddComponent<MeshRenderer>().sharedMaterial = Progreso.Disponible(i + 1)
                            ? Mat("caminoOn", new Color(1f, 0.82f, 0.35f), 0.4f) : Mat("caminoOff", new Color(0.4f, 0.4f, 0.48f));
                    }
                }
            }

            // aro brillante en el nivel actual
            var aroGO = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(aroGO.GetComponent<Collider>());
            aro = aroGO.transform;
            aro.SetParent(raiz, false);
            aro.localScale = new Vector3(4.1f, 0.02f, 4.1f);
            var mAro = new Material(rec.Brillo);
            mAro.SetColor("_Color", new Color(1f, 0.9f, 0.4f, 0.35f));
            mAro.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            aroGO.GetComponent<Renderer>().sharedMaterial = mAro;

            slime = slimeMenu;
            if (slime != null)
            {
                slime.transform.SetParent(raiz, false);
                slime.transform.localScale = Vector3.one * 1.6f;
                slime.corriendo = false;
                slime.Visible(true);
            }
            scrollMax = Posicion(mapas.Count - 1).z;
            scroll = scrollObjetivo = Posicion(actual).z;
        }

        public void Destruir()
        {
            if (slime != null && raiz != null && slime.transform.parent == raiz) slime.transform.SetParent(null, false);
            if (raiz != null) Destroy(raiz.gameObject);
            raiz = null;
            centros.Clear();
            torres.Clear();
        }

        public bool Activo => raiz != null;

        public void Desplazar(float deltaPantalla) { scrollObjetivo = Mathf.Clamp(scrollObjetivo - deltaPantalla * 0.02f, -2f, scrollMax + 2f); }

        public void Enfocar(int i) { scrollObjetivo = Posicion(i).z; }

        public void Actualizar(Camera cam)
        {
            if (raiz == null) return;
            scroll = Mathf.Lerp(scroll, scrollObjetivo, 1f - Mathf.Exp(-6f * Time.deltaTime));
            Vector3 foco = new Vector3(Mathf.Sin(scroll / 4.6f * 0.85f) * 3.2f * 0.5f, 0f, scroll);
            cam.transform.position = foco + new Vector3(0f, 7.5f, -7.5f);
            cam.transform.rotation = Quaternion.Euler(42f, 0f, 0f);
            cam.fieldOfView = 55f;

            Vector3 c = centros[actual];
            float t = Time.time;
            aro.localPosition = c + Vector3.down * 0.08f;
            aro.localScale = new Vector3(4.1f, 0.02f, 4.1f) * (1f + 0.04f * Mathf.Sin(t * 3f));
            if (slime != null)
            {
                float salto = Mathf.Abs(Mathf.Sin(t * 3.2f));
                slime.transform.localPosition = c + new Vector3(1.6f, 0.5f + salto * 0.6f, -1.2f);
                slime.transform.localRotation = Quaternion.Euler(0, 200f + Mathf.Sin(t) * 20f, 0);
            }
        }

        /// <summary>Nivel tocado en la pantalla, o -1.</summary>
        public int Tocado(Camera cam, Vector2 pantalla)
        {
            if (raiz == null) return -1;
            var rayo = cam.ScreenPointToRay(pantalla);
            if (Physics.Raycast(rayo, out var hit, 200f))
                for (int i = 0; i < torres.Count; i++)
                    if (hit.transform == torres[i]) return i;
            // si no, el pedestal más cercano en pantalla
            float mejor = 120f; int r = -1;
            for (int i = 0; i < centros.Count; i++)
            {
                Vector3 sp = cam.WorldToScreenPoint(centros[i]);
                if (sp.z < 0) continue;
                float d = Vector2.Distance(pantalla, sp);
                if (d < mejor) { mejor = d; r = i; }
            }
            return r;
        }
    }
}
