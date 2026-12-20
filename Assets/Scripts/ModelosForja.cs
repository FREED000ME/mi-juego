using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PedalExpress
{
    /// <summary>Un modelo de Meshy guardado con guardar_asset en Assets/Forja3D/Modelos/&lt;nombre&gt;.</summary>
    [System.Serializable]
    public class ModeloForja
    {
        public string nombre;
        public GameObject modelo;
        public Texture2D textura;
        public AnimationClip[] clips;
        public bool animado;
    }

    /// <summary>
    /// Registro de los modelos de Meshy. Los estáticos se combinan en una sola malla normalizada
    /// (base en el origen) y se dibujan por lotes con un tinte distinto por copia: un solo modelo
    /// reescalado y pintado de otro color llena la ciudad sin repetirse.
    /// </summary>
    public static class ModelosForja
    {
        static readonly Dictionary<string, ModeloForja> modelos = new Dictionary<string, ModeloForja>();
        static readonly Dictionary<string, Malla3D> combinadas = new Dictionary<string, Malla3D>();
        static Shader shader;

        public class Malla3D
        {
            public Mesh mesh;
            public Material material;
            public Vector3 tam; // tamaño en metros (x ancho, y alto, z largo) ya normalizado
            public Quaternion? frente;
        }

        public static void Registrar(IEnumerable<ModeloForja> lista, Shader sh)
        {
            modelos.Clear(); combinadas.Clear();
            shader = sh != null ? sh : Shader.Find("PedalExpress/Modelo");
            if (lista == null) return;
            foreach (var m in lista)
                if (m != null && m.modelo != null && !string.IsNullOrEmpty(m.nombre)) modelos[m.nombre] = m;
            if (modelos.Count > 0) Debug.Log("[Forja3D] Modelos de Meshy disponibles: " + string.Join(", ", modelos.Keys));
        }

        public static bool Tiene(string nombre) => nombre != null && modelos.ContainsKey(nombre);
        public static ModeloForja Buscar(string nombre) => nombre != null && modelos.TryGetValue(nombre, out var m) ? m : null;

        public static Material NuevoMaterial(ModeloForja m)
        {
            var mat = new Material(shader != null ? shader : Shader.Find("PedalExpress/Modelo")) { enableInstancing = true };
            if (m != null && m.textura != null) mat.mainTexture = m.textura;
            mat.SetColor("_Tinte", Color.white);
            return mat;
        }

        /// <summary>Malla única del modelo (todas sus piezas), con la base centrada en el origen.</summary>
        public static Malla3D Combinada(string nombre)
        {
            if (combinadas.TryGetValue(nombre, out var c)) return c;
            var m = Buscar(nombre);
            if (m == null) return null;
            var piezas = new List<CombineInstance>();
            // Los FBX de Meshy traen la conversión de ejes (Z arriba -> Y arriba) en la rotación de la raíz:
            // se conserva la rotación y la escala de la raíz y solo se quita su posición.
            var raizT = m.modelo.transform;
            Matrix4x4 raizInv = Matrix4x4.TRS(Vector3.zero, raizT.localRotation, raizT.localScale) * raizT.worldToLocalMatrix;
            foreach (var mf in m.modelo.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null)
                    for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                        piezas.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = raizInv * mf.transform.localToWorldMatrix });
            foreach (var sk in m.modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (sk.sharedMesh != null)
                    for (int s = 0; s < sk.sharedMesh.subMeshCount; s++)
                        piezas.Add(new CombineInstance { mesh = sk.sharedMesh, subMeshIndex = s, transform = raizInv * sk.transform.localToWorldMatrix });
            if (piezas.Count == 0) return null;
            var mesh = new Mesh { name = nombre + "_combinada", indexFormat = IndexFormat.UInt32 };
            try { mesh.CombineMeshes(piezas.ToArray(), true, true); }
            catch (System.Exception e) { Debug.LogError("[Forja3D] No pude combinar " + nombre + ": " + e.Message); return null; }
            // normalizar: base centrada en el origen
            mesh.RecalculateBounds();
            var b = mesh.bounds;
            var v = mesh.vertices;
            Vector3 desp = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            for (int i = 0; i < v.Length; i++) v[i] += desp;
            mesh.vertices = v;
            mesh.RecalculateBounds();
            if (mesh.normals == null || mesh.normals.Length == 0) mesh.RecalculateNormals();
            c = new Malla3D { mesh = mesh, material = NuevoMaterial(m), tam = mesh.bounds.size };
            combinadas[nombre] = c;
            return c;
        }

        /// <summary>Escala para que el modelo mida "largo" en su eje horizontal más largo (o "alto" si se da).</summary>
        public static Vector3 EscalaUniforme(Malla3D c, float medida, bool porAltura)
        {
            float base_ = porAltura ? c.tam.y : Mathf.Max(c.tam.x, c.tam.z);
            float k = medida / Mathf.Max(.001f, base_);
            return Vector3.one * k;
        }

        /// <summary>Para rampas: gira el modelo para que su lado alto quede hacia +Z (como las cuñas del juego).</summary>
        public static Quaternion OrientarRampa(Malla3D c)
        {
            var v = c.mesh.vertices;
            bool enX = c.tam.x > c.tam.z;
            float alto0 = 0, alto1 = 0; int n0 = 0, n1 = 0;
            foreach (var p in v)
            {
                float e = enX ? p.x : p.z;
                if (e > 0) { alto1 += p.y; n1++; } else { alto0 += p.y; n0++; }
            }
            bool positivoAlto = (n1 > 0 ? alto1 / n1 : 0) >= (n0 > 0 ? alto0 / n0 : 0);
            if (enX) return Quaternion.Euler(0, positivoAlto ? -90 : 90, 0);
            return positivoAlto ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
        }

        /// <summary>Rotación extra para que el lado largo del modelo quede sobre Z (autos, bicis, bancas).</summary>
        public static Quaternion LargoEnZ(Malla3D c) => c.tam.x > c.tam.z * 1.1f ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;

        /// <summary>
        /// Vehículos: el frente suele ser el extremo más bajo (cofre) y la parte trasera la más alta
        /// (cajuela de SUV, caja de ambulancia, escalera de bomberos). Devuelve un giro de 180° si el
        /// extremo bajo quedó hacia -Z. Se calcula una vez por modelo.
        /// </summary>
        public static Quaternion FrenteAdelante(Malla3D c, Quaternion giroLargo)
        {
            if (c.frente.HasValue) return c.frente.Value;
            var v = c.mesh.vertices;
            float minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < v.Length; i++) { float z = (giroLargo * v[i]).z; if (z < minZ) minZ = z; if (z > maxZ) maxZ = z; }
            float corte = (maxZ - minZ) * .18f;
            float altoAtras = 0, altoAdelante = 0;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = giroLargo * v[i];
                if (p.z < minZ + corte) altoAtras = Mathf.Max(altoAtras, p.y);
                else if (p.z > maxZ - corte) altoAdelante = Mathf.Max(altoAdelante, p.y);
            }
            c.frente = altoAdelante <= altoAtras ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
            return c.frente.Value;
        }

        /// <summary>
        /// Bicis: el manubrio es lo más ancho en la parte alta; ese extremo debe quedar hacia +Z (adelante).
        /// </summary>
        public static Quaternion FrenteBici(Malla3D c, Quaternion giroLargo)
        {
            if (c.frente.HasValue) return c.frente.Value;
            var v = c.mesh.vertices;
            float maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < v.Length; i++) { var p = giroLargo * v[i]; maxY = Mathf.Max(maxY, p.y); minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z); }
            float minY = float.MaxValue;
            for (int i = 0; i < v.Length; i++) minY = Mathf.Min(minY, (giroLargo * v[i]).y);
            float corteY = minY + (maxY - minY) * .72f, medioZ = (minZ + maxZ) * .5f;
            float aMin = float.MaxValue, aMax = float.MinValue, bMin = float.MaxValue, bMax = float.MinValue;
            for (int i = 0; i < v.Length; i++)
            {
                var p = giroLargo * v[i];
                if (p.y < corteY) continue;
                if (p.z > medioZ) { aMin = Mathf.Min(aMin, p.x); aMax = Mathf.Max(aMax, p.x); }
                else { bMin = Mathf.Min(bMin, p.x); bMax = Mathf.Max(bMax, p.x); }
            }
            float anchoAdelante = aMax > aMin ? aMax - aMin : 0, anchoAtras = bMax > bMin ? bMax - bMin : 0;
            c.frente = anchoAdelante >= anchoAtras ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
            return c.frente.Value;
        }

        /// <summary>Objeto con malla del modelo (para cosas que se mueven: autos, bicis, la bolsa de comida).</summary>
        public static GameObject Objeto(string nombre, Transform padre, float medida, bool porAltura, Color tinte, bool largoEnZ = false, bool esVehiculo = false, bool esBici = false)
        {
            var c = Combinada(nombre);
            if (c == null) return null;
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var hijo = new GameObject("malla");
            hijo.transform.SetParent(go.transform, false);
            var giro = largoEnZ ? LargoEnZ(c) : Quaternion.identity;
            if (esVehiculo) giro = FrenteAdelante(c, giro) * giro;
            else if (esBici) giro = FrenteBici(c, giro) * giro;
            hijo.transform.localRotation = giro;
            hijo.transform.localScale = EscalaUniforme(c, medida, porAltura);
            hijo.AddComponent<MeshFilter>().sharedMesh = c.mesh;
            var r = hijo.AddComponent<MeshRenderer>();
            r.sharedMaterial = c.material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            var bloque = new MaterialPropertyBlock();
            bloque.SetColor("_Tinte", tinte);
            r.SetPropertyBlock(bloque);
            return go;
        }

        /// <summary>Copia animada (personas y animales): instancia el FBX con su esqueleto y le pone el material.</summary>
        /// <summary>Tonos de piel (multiplican la piel del modelo) para variar a la misma persona.</summary>
        public static readonly Color[] Pieles =
        {
            new Color(1.12f, 1.05f, 1.0f), Color.white, new Color(.88f, .78f, .7f),
            new Color(.72f, .58f, .48f), new Color(.55f, .42f, .34f), new Color(.42f, .32f, .26f),
        };

        /// <summary>Cambia ropa (giro de tono y saturación) y piel de un modelo animado ya creado.</summary>
        public static void Variar(GameObject go, float tonoRopa, float satRopa, Color piel)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                if (m == null) continue;
                m.SetFloat("_TonoRopa", Mathf.Repeat(tonoRopa, 1f));
                m.SetFloat("_SatRopa", satRopa);
                m.SetColor("_Piel", piel);
            }
        }

        public static void VariarAlAzar(GameObject go)
        {
            Variar(go, Random.value < .25f ? 0f : Random.value, Random.Range(.6f, 1.35f), Pieles[Random.Range(0, Pieles.Length)]);
        }

        public static GameObject Animado(string nombre, Transform padre, float altura, Color tinte)
        {
            var m = Buscar(nombre);
            if (m == null) return null;
            var go = Object.Instantiate(m.modelo, padre, false);
            go.name = nombre;
            var mat = NuevoMaterial(m);
            mat.SetColor("_Tinte", tinte);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                if (r is SkinnedMeshRenderer sk) sk.updateWhenOffscreen = false;
            }
            // escala por altura
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0 && altura > 0)
            {
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                if (b.size.y > .01f) go.transform.localScale *= altura / b.size.y;
            }
            return go;
        }
    }

    /// <summary>Dibuja por lotes las copias estáticas de los modelos de Meshy cercanas a la cámara.</summary>
    public class Instanciador : MonoBehaviour
    {
        public static Instanciador Inst;
        const float Sector = 120f;

        class Grupo
        {
            public ModelosForja.Malla3D malla;
            public readonly Dictionary<long, List<Matrix4x4>> matrices = new Dictionary<long, List<Matrix4x4>>();
            public readonly Dictionary<long, List<Vector4>> tintes = new Dictionary<long, List<Vector4>>();
        }

        readonly Dictionary<string, Grupo> grupos = new Dictionary<string, Grupo>();
        readonly Matrix4x4[] lote = new Matrix4x4[1023];
        readonly Vector4[] loteT = new Vector4[1023];
        MaterialPropertyBlock bloque;
        public float distancia = 260f;
        public int dibujadas;

        void Awake() { Inst = this; bloque = new MaterialPropertyBlock(); }

        public static bool Disponible(string nombre) => ModelosForja.Tiene(nombre) && ModelosForja.Combinada(nombre) != null;

        static long Clave(Vector3 p) => ((long)Mathf.FloorToInt(p.x / Sector) + 10000) * 100000 + (Mathf.FloorToInt(p.z / Sector) + 10000);

        /// <summary>Agrega una copia. escala = tamaño final en metros por eje (x ancho, y alto, z largo) o null para "medida" uniforme.</summary>
        public void Agregar(string nombre, Vector3 pos, Quaternion rot, Vector3 tamano, Color tinte, bool largoEnZ = false)
        {
            var c = ModelosForja.Combinada(nombre);
            if (c == null) return;
            if (!grupos.TryGetValue(nombre, out var g)) grupos[nombre] = g = new Grupo { malla = c };
            Quaternion extra = largoEnZ ? ModelosForja.LargoEnZ(c) : Quaternion.identity;
            Vector3 t = extra == Quaternion.identity ? c.tam : new Vector3(c.tam.z, c.tam.y, c.tam.x);
            Vector3 esc = new Vector3(tamano.x / Mathf.Max(.01f, t.x), tamano.y / Mathf.Max(.01f, t.y), tamano.z / Mathf.Max(.01f, t.z));
            if (extra != Quaternion.identity) esc = new Vector3(esc.z, esc.y, esc.x);
            var m = Matrix4x4.TRS(pos, rot * extra, esc);
            long k = Clave(pos);
            if (!g.matrices.TryGetValue(k, out var lm)) { g.matrices[k] = lm = new List<Matrix4x4>(); g.tintes[k] = new List<Vector4>(); }
            lm.Add(m);
            g.tintes[k].Add(tinte);
        }

        /// <summary>Tamaño proporcional: escala uniforme para que mida "medida" de alto (o de largo).</summary>
        public void AgregarProporcional(string nombre, Vector3 pos, Quaternion rot, float medida, bool porAltura, Color tinte, bool largoEnZ = false, float estirarY = 1f)
        {
            var c = ModelosForja.Combinada(nombre);
            if (c == null) return;
            float k = porAltura ? medida / Mathf.Max(.01f, c.tam.y) : medida / Mathf.Max(.01f, Mathf.Max(c.tam.x, c.tam.z));
            Vector3 t = c.tam * k;
            if (largoEnZ && c.tam.x > c.tam.z * 1.1f) t = new Vector3(t.z, t.y, t.x);
            t.y *= estirarY;
            Agregar(nombre, pos, rot, t, tinte, largoEnZ);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 p = cam.transform.position;
            int kx0 = Mathf.FloorToInt((p.x - distancia) / Sector), kx1 = Mathf.FloorToInt((p.x + distancia) / Sector);
            int kz0 = Mathf.FloorToInt((p.z - distancia) / Sector), kz1 = Mathf.FloorToInt((p.z + distancia) / Sector);
            dibujadas = 0;
            foreach (var g in grupos.Values)
            {
                for (int kx = kx0; kx <= kx1; kx++)
                    for (int kz = kz0; kz <= kz1; kz++)
                    {
                        long k = ((long)kx + 10000) * 100000 + (kz + 10000);
                        if (!g.matrices.TryGetValue(k, out var lm)) continue;
                        var lt = g.tintes[k];
                        int i = 0;
                        while (i < lm.Count)
                        {
                            int n = Mathf.Min(1023, lm.Count - i);
                            lm.CopyTo(i, lote, 0, n);
                            lt.CopyTo(i, loteT, 0, n);
                            bloque.Clear();
                            bloque.SetVectorArray("_Tinte", loteT);
                            Graphics.DrawMeshInstanced(g.malla.mesh, 0, g.malla.material, lote, n, bloque, ShadowCastingMode.Off, false);
                            if (Mundo.matSombra != null && Sombras.Activas)
                                Graphics.DrawMeshInstanced(g.malla.mesh, 0, Mundo.matSombra, lote, n, null, ShadowCastingMode.Off, false);
                            dibujadas += n;
                            i += n;
                        }
                    }
            }
        }
    }
}
