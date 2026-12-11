using System.Collections.Generic;
using UnityEngine;

namespace Cromacorre
{
    /// <summary>
    /// Mallas de bloque además del cubo: redondeado, prisma hexagonal, cilindro y gema.
    /// La lógica del juego sigue en una rejilla de cubos; esto solo cambia cómo se ven las torres.
    /// </summary>
    public static class Formas
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        static Mesh cubo;

        public static Mesh Cubo
        {
            get
            {
                if (cubo != null) return cubo;
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cubo = go.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(go);
                return cubo;
            }
        }

        /// <summary>¿Los bordes de rejilla del shader quedan bien en esta forma?</summary>
        public static bool ConBordes(string forma) => forma == null || forma == "cubo";

        public static Mesh De(string forma)
        {
            switch (forma)
            {
                case "redondo": return Obtener(forma, () => Redondeado(0.14f, 3));
                case "hexagono": return Obtener(forma, () => Prisma(6, 0.56f, 0.5f, 30f));
                case "cilindro": return Obtener(forma, () => Prisma(20, 0.5f, 0.5f, 0f));
                case "gema": return Obtener(forma, Gema);
                default: return Cubo;
            }
        }

        static Mesh Obtener(string clave, System.Func<Mesh> crear)
        {
            if (!cache.TryGetValue(clave, out var m)) { m = crear(); m.name = clave; cache[clave] = m; }
            return m;
        }

        /// <summary>Prisma vertical de 'lados' caras, radio r, media altura h (caras planas para luz por cara).</summary>
        static Mesh Prisma(int lados, float r, float h, float giroGrados)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            float g = giroGrados * Mathf.Deg2Rad;
            Vector3 P(int i, float y) { float a = g + i * Mathf.PI * 2f / lados; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            bool suave = lados > 10;
            for (int i = 0; i < lados; i++)
            {
                Vector3 a0 = P(i, -h), a1 = P(i + 1, -h), b0 = P(i, h), b1 = P(i + 1, h);
                int k = v.Count;
                v.Add(a0); v.Add(b0); v.Add(b1); v.Add(a1);
                if (suave)
                {
                    Vector3 n0 = new Vector3(a0.x, 0, a0.z).normalized, n1 = new Vector3(a1.x, 0, a1.z).normalized;
                    n.Add(n0); n.Add(n0); n.Add(n1); n.Add(n1);
                }
                else
                {
                    Vector3 nf = Vector3.Cross(b0 - a0, a1 - a0).normalized;
                    if (Vector3.Dot(nf, (a0 + a1) * 0.5f) < 0) nf = -nf;
                    for (int j = 0; j < 4; j++) n.Add(nf);
                }
                t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3);
                // tapas
                int c = v.Count;
                v.Add(new Vector3(0, h, 0)); v.Add(b1); v.Add(b0);
                v.Add(new Vector3(0, -h, 0)); v.Add(a0); v.Add(a1);
                for (int j = 0; j < 3; j++) n.Add(Vector3.up);
                for (int j = 0; j < 3; j++) n.Add(Vector3.down);
                t.Add(c); t.Add(c + 1); t.Add(c + 2); t.Add(c + 3); t.Add(c + 4); t.Add(c + 5);
            }
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            Arreglar(m);
            return m;
        }

        /// <summary>Cubo con aristas redondeadas: esfera "inflada" hacia la caja.</summary>
        static Mesh Redondeado(float radio, int div)
        {
            var baseM = Esfera(div + 3);
            var v = baseM.vertices;
            var n = new Vector3[v.Length];
            float c = 0.5f - radio;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 d = v[i].normalized;
                // punto en la superficie de la caja redondeada en la dirección d
                Vector3 s = d / Mathf.Max(Mathf.Abs(d.x), Mathf.Max(Mathf.Abs(d.y), Mathf.Abs(d.z))) * c;
                Vector3 nucleo = new Vector3(Mathf.Clamp(s.x, -c, c), Mathf.Clamp(s.y, -c, c), Mathf.Clamp(s.z, -c, c));
                Vector3 nn = (s - nucleo).sqrMagnitude > 1e-6f ? (s - nucleo).normalized : d;
                v[i] = nucleo + d * radio + (s - nucleo);
                n[i] = Vector3.Lerp(nn, d, 0.35f).normalized;
            }
            baseM.vertices = v;
            baseM.normals = n;
            Arreglar(baseM);
            return baseM;
        }

        /// <summary>Gema: icosaedro facetado de radio 0.62.</summary>
        static Mesh Gema()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] p =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            int[] caras =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            var v = new List<Vector3>(); var t2 = new List<int>();
            for (int i = 0; i < caras.Length; i += 3)
            {
                int k = v.Count;
                v.Add(p[caras[i]].normalized * 0.62f); v.Add(p[caras[i + 1]].normalized * 0.62f); v.Add(p[caras[i + 2]].normalized * 0.62f);
                t2.Add(k); t2.Add(k + 1); t2.Add(k + 2);
            }
            var m = new Mesh();
            m.SetVertices(v); m.SetTriangles(t2, 0);
            Arreglar(m, true);
            return m;
        }

        static Mesh esferaComun;
        /// <summary>Esfera compartida (no la modifiques).</summary>
        public static Mesh EsferaComun => esferaComun != null ? esferaComun : (esferaComun = Esfera(10));

        /// <summary>Esfera UV sencilla nueva (para deformarla).</summary>
        public static Mesh Esfera(int seg)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            int anillos = seg, gajos = seg * 2;
            for (int i = 0; i <= anillos; i++)
            {
                float th = Mathf.PI * i / anillos;
                for (int j = 0; j <= gajos; j++)
                {
                    float ph = Mathf.PI * 2f * j / gajos;
                    v.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)) * 0.5f);
                }
            }
            for (int i = 0; i < anillos; i++)
                for (int j = 0; j < gajos; j++)
                {
                    int a = i * (gajos + 1) + j, b = a + gajos + 1;
                    t.Add(a); t.Add(a + 1); t.Add(b);
                    t.Add(a + 1); t.Add(b + 1); t.Add(b);
                }
            var m = new Mesh();
            m.SetVertices(v); m.SetTriangles(t, 0);
            Arreglar(m, true);
            return m;
        }

        /// <summary>Asegura que los triángulos miren hacia fuera (el origen está dentro de todas las formas).</summary>
        public static void Arreglar(Mesh m, bool recalcularNormales = false)
        {
            var v = m.vertices; var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 nn = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(nn, a + b + c) < 0) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
            }
            m.triangles = t;
            if (recalcularNormales || m.normals == null || m.normals.Length != v.Length) m.RecalculateNormals();
            m.RecalculateBounds();
        }
    }
}
