using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PedalExpress
{
    /// <summary>Tipo de superficie que lee el shader PedalExpress/Ciudad (va en uv.x).</summary>
    public enum Tipo { Liso = 0, Fachada = 1, Lampara = 2, Neon = 3, Asfalto = 4, Pasto = 5 }

    /// <summary>
    /// Constructor de mallas con colores por vértice y caras planas. Todo el juego (ciudad, bicis,
    /// autos, personas) se arma con cajas, cuñas, cilindros y esferas para no depender de modelos externos.
    /// </summary>
    public class Malla
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Color32> c = new List<Color32>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> t = new List<int>();
        public int Vertices => v.Count;

        // ------------------------------------------------------------ primitivas básicas

        /// <summary>Triángulo; se voltea si su normal no apunta hacia "fuera".</summary>
        public void TriN(Vector3 a, Vector3 b, Vector3 d, Vector3 fuera, Color col, Tipo tipo = Tipo.Liso, float semilla = 0)
        {
            Vector3 nor = Vector3.Cross(b - a, d - a);
            if (nor.sqrMagnitude < 1e-12f) return;
            nor.Normalize();
            if (Vector3.Dot(nor, fuera) < 0) { var x = b; b = d; d = x; nor = -nor; }
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(d);
            var info = new Vector2((float)tipo, semilla);
            Color32 cc = col;
            for (int k = 0; k < 3; k++) { n.Add(nor); c.Add(cc); uv.Add(info); }
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        /// <summary>Cuadrilátero a-b-c-d (en orden alrededor), orientado hacia "fuera".</summary>
        public void QuadN(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 fuera, Color col, Tipo tipo = Tipo.Liso, float semilla = 0)
        {
            Vector3 nor = Vector3.Cross(b - a, cc - a);
            if (nor.sqrMagnitude < 1e-12f) nor = Vector3.Cross(cc - a, d - a);
            if (nor.sqrMagnitude < 1e-12f) return;
            nor.Normalize();
            if (Vector3.Dot(nor, fuera) < 0) { var x = b; b = d; d = x; nor = -nor; }
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
            var info = new Vector2((float)tipo, semilla);
            Color32 col32 = col;
            for (int k = 0; k < 4; k++) { n.Add(nor); c.Add(col32); uv.Add(info); }
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        /// <summary>Cuadrilátero de un sólido convexo: se orienta alejándose del centro del sólido.</summary>
        void QuadC(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 centro, Color col, Tipo tipo, float semilla)
        {
            Vector3 medio = (a + b + cc + d) * 0.25f;
            QuadN(a, b, cc, d, medio - centro, col, tipo, semilla);
        }

        /// <summary>Hexaedro convexo a partir de 8 esquinas: 0-3 abajo y 4-7 arriba, en el mismo orden.</summary>
        public void Hexaedro(Vector3[] p, Color col, Tipo tipo = Tipo.Liso, float semilla = 0, Color? colTapa = null)
        {
            Vector3 centro = Vector3.zero;
            for (int i = 0; i < 8; i++) centro += p[i];
            centro /= 8f;
            QuadC(p[0], p[1], p[2], p[3], centro, col, tipo == Tipo.Fachada ? Tipo.Liso : tipo, semilla);
            QuadC(p[4], p[5], p[6], p[7], centro, colTapa ?? col, tipo == Tipo.Fachada ? Tipo.Liso : tipo, semilla);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                QuadC(p[i], p[j], p[j + 4], p[i + 4], centro, col, tipo, semilla);
            }
        }

        static readonly Vector3[] Cubo =
        {
            new Vector3(-.5f, -.5f, -.5f), new Vector3(.5f, -.5f, -.5f), new Vector3(.5f, -.5f, .5f), new Vector3(-.5f, -.5f, .5f),
            new Vector3(-.5f, .5f, -.5f), new Vector3(.5f, .5f, -.5f), new Vector3(.5f, .5f, .5f), new Vector3(-.5f, .5f, .5f),
        };

        /// <summary>Caja: cubo unitario centrado transformado por la matriz.</summary>
        public void Caja(Matrix4x4 m, Color col, Tipo tipo = Tipo.Liso, float semilla = 0, Color? colTapa = null)
        {
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++) p[i] = m.MultiplyPoint3x4(Cubo[i]);
            Hexaedro(p, col, tipo, semilla, colTapa);
        }

        public void Caja(Vector3 centro, Vector3 tam, Color col, Tipo tipo = Tipo.Liso, float semilla = 0)
        {
            Caja(Matrix4x4.TRS(centro, Quaternion.identity, tam), col, tipo, semilla);
        }

        /// <summary>Cuña: base de 1x1 (x,z en -0.5..0.5), sube de altura 0 en z=-0.5 a 1 en z=+0.5.</summary>
        public void Cuna(Matrix4x4 m, Color col, Color? colRampa = null)
        {
            Vector3 a = m.MultiplyPoint3x4(new Vector3(-.5f, 0, -.5f));
            Vector3 b = m.MultiplyPoint3x4(new Vector3(.5f, 0, -.5f));
            Vector3 cc = m.MultiplyPoint3x4(new Vector3(.5f, 0, .5f));
            Vector3 d = m.MultiplyPoint3x4(new Vector3(-.5f, 0, .5f));
            Vector3 e = m.MultiplyPoint3x4(new Vector3(.5f, 1, .5f));
            Vector3 f = m.MultiplyPoint3x4(new Vector3(-.5f, 1, .5f));
            Vector3 centro = m.MultiplyPoint3x4(new Vector3(0, .33f, .17f));
            QuadN(a, b, cc, d, (a + cc) * .5f - centro - (e - cc) * 2f, col);       // fondo
            QuadN(d, cc, e, f, (d + e) * .5f - centro, col);                          // espalda
            QuadN(a, b, e, f, (a + e) * .5f - centro, colRampa ?? col);               // rampa
            TriN(a, d, f, (a + d + f) / 3f - centro, col);                            // lado izquierdo
            TriN(b, cc, e, (b + cc + e) / 3f - centro, col);                          // lado derecho
        }

        /// <summary>Cilindro: eje Y, radio 0.5, altura 1, centrado.</summary>
        public void Cilindro(Matrix4x4 m, int lados, Color col, Tipo tipo = Tipo.Liso, Color? colTapa = null)
        {
            Vector3 centro = m.MultiplyPoint3x4(Vector3.zero);
            Vector3 arriba = m.MultiplyPoint3x4(new Vector3(0, .5f, 0));
            Vector3 abajo = m.MultiplyPoint3x4(new Vector3(0, -.5f, 0));
            for (int i = 0; i < lados; i++)
            {
                float a0 = i * Mathf.PI * 2f / lados, a1 = (i + 1) * Mathf.PI * 2f / lados;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * .5f, 0, Mathf.Sin(a0) * .5f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * .5f, 0, Mathf.Sin(a1) * .5f);
                Vector3 b0 = m.MultiplyPoint3x4(p0 + Vector3.down * .5f), b1 = m.MultiplyPoint3x4(p1 + Vector3.down * .5f);
                Vector3 t0 = m.MultiplyPoint3x4(p0 + Vector3.up * .5f), t1 = m.MultiplyPoint3x4(p1 + Vector3.up * .5f);
                Vector3 mitad = (b0 + b1 + t0 + t1) * .25f;
                QuadN(b0, b1, t1, t0, mitad - (centro + Vector3.Project(mitad - centro, arriba - abajo)), col, tipo);
                TriN(arriba, t0, t1, arriba - abajo, colTapa ?? col, tipo);
                TriN(abajo, b1, b0, abajo - arriba, colTapa ?? col, tipo);
            }
        }

        /// <summary>Tubo entre dos puntos (cilindro de radio r).</summary>
        public void Tubo(Vector3 a, Vector3 b, float r, Color col, int lados = 6, Tipo tipo = Tipo.Liso)
        {
            Vector3 d = b - a;
            float largo = d.magnitude;
            if (largo < 1e-4f) return;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, d / largo);
            Cilindro(Matrix4x4.TRS((a + b) * .5f, rot, new Vector3(r * 2, largo, r * 2)), lados, col, tipo);
        }

        /// <summary>Esfera de baja resolución (radio 0.5) transformada.</summary>
        public void Esfera(Matrix4x4 m, Color col, int seg = 8, Tipo tipo = Tipo.Liso)
        {
            Vector3 centro = m.MultiplyPoint3x4(Vector3.zero);
            int anillos = Mathf.Max(3, seg / 2 + 1);
            for (int j = 0; j < anillos; j++)
            {
                float v0 = Mathf.PI * j / anillos, v1 = Mathf.PI * (j + 1) / anillos;
                for (int i = 0; i < seg; i++)
                {
                    float u0 = Mathf.PI * 2 * i / seg, u1 = Mathf.PI * 2 * (i + 1) / seg;
                    Vector3 a = m.MultiplyPoint3x4(P(u0, v0)), b = m.MultiplyPoint3x4(P(u1, v0));
                    Vector3 cc = m.MultiplyPoint3x4(P(u1, v1)), d = m.MultiplyPoint3x4(P(u0, v1));
                    Vector3 medio = (a + b + cc + d) * .25f;
                    if (j == 0) TriN(a, cc, d, medio - centro, col, tipo);
                    else if (j == anillos - 1) TriN(a, b, cc, medio - centro, col, tipo);
                    else QuadN(a, b, cc, d, medio - centro, col, tipo);
                }
            }
        }

        static Vector3 P(float u, float v) => new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u)) * .5f;

        /// <summary>
        /// Cuarto de tubo (quarter pipe): ancho 1 en x (-0.5..0.5), fondo 1 en z (0..1), alto 1.
        /// La curva empieza horizontal en z=0 y termina vertical en z=1, y=1.
        /// </summary>
        public void CuartoTubo(Matrix4x4 m, int seg, Color col, Color colCurva)
        {
            var perfil = new List<Vector2>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.PI * .5f * i / seg;
                perfil.Add(new Vector2(Mathf.Sin(a), 1 - Mathf.Cos(a))); // (z, y)
            }
            Vector3 L(Vector2 p) => m.MultiplyPoint3x4(new Vector3(-.5f, p.y, p.x));
            Vector3 R(Vector2 p) => m.MultiplyPoint3x4(new Vector3(.5f, p.y, p.x));
            Vector3 izq = m.MultiplyVector(Vector3.left), der = m.MultiplyVector(Vector3.right);
            Vector3 esquinaL = L(new Vector2(1, 0)), esquinaR = R(new Vector2(1, 0));
            for (int i = 0; i < seg; i++)
            {
                Vector2 p0 = perfil[i], p1 = perfil[i + 1];
                float am = Mathf.PI * .5f * (i + .5f) / seg;
                Vector3 nor = m.MultiplyVector(new Vector3(0, Mathf.Cos(am), -Mathf.Sin(am)));
                QuadN(L(p0), R(p0), R(p1), L(p1), nor, colCurva);
                TriN(esquinaL, L(p0), L(p1), izq, col);
                TriN(esquinaR, R(p0), R(p1), der, col);
            }
            Vector3 atras = m.MultiplyVector(Vector3.forward);
            QuadN(esquinaL, esquinaR, R(new Vector2(1, 1)), L(new Vector2(1, 1)), atras, col);
            QuadN(L(new Vector2(0, 0)), R(new Vector2(0, 0)), esquinaR, esquinaL, m.MultiplyVector(Vector3.down), col);
        }

        /// <summary>Prisma vertical a partir de un polígono en XZ (edificios de OpenStreetMap o procedurales).</summary>
        public void Extruir(List<Vector2> poli, float y0, float y1, Color col, Color colTecho, Tipo tipoMuro, float semilla)
        {
            if (poli.Count < 3) return;
            bool ccw = Geometria.Area(poli) > 0;
            for (int i = 0; i < poli.Count; i++)
            {
                Vector2 p = poli[i], q = poli[(i + 1) % poli.Count];
                Vector2 dir = (q - p);
                if (dir.sqrMagnitude < 1e-6f) continue;
                Vector2 fuera2 = ccw ? new Vector2(dir.y, -dir.x) : new Vector2(-dir.y, dir.x);
                Vector3 fuera = new Vector3(fuera2.x, 0, fuera2.y);
                QuadN(new Vector3(p.x, y0, p.y), new Vector3(q.x, y0, q.y), new Vector3(q.x, y1, q.y), new Vector3(p.x, y1, p.y), fuera, col, tipoMuro, semilla);
            }
            var tris = Geometria.Triangular(poli);
            for (int i = 0; i + 2 < tris.Count; i += 3)
            {
                Vector2 a = poli[tris[i]], b = poli[tris[i + 1]], d = poli[tris[i + 2]];
                TriN(new Vector3(a.x, y1, a.y), new Vector3(b.x, y1, b.y), new Vector3(d.x, y1, d.y), Vector3.up, colTecho);
            }
        }

        /// <summary>Plano horizontal (para calles, banquetas, pasto).</summary>
        public void Plano(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Color col, Tipo tipo = Tipo.Liso)
        {
            QuadN(a, b, cc, d, Vector3.up, col, tipo);
        }

        public void Agregar(Malla otra)
        {
            int baseI = v.Count;
            v.AddRange(otra.v); n.AddRange(otra.n); c.AddRange(otra.c); uv.AddRange(otra.uv);
            for (int i = 0; i < otra.t.Count; i++) t.Add(otra.t[i] + baseI);
        }

        public Mesh Crear(string nombre)
        {
            var m = new Mesh { name = nombre };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetColors(c);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Crea un objeto con la malla y el material dado.</summary>
        public GameObject Objeto(string nombre, Transform padre, Material mat)
        {
            var go = new GameObject(nombre);
            if (padre != null) go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = Crear(nombre);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }

    /// <summary>Utilidades de geometría 2D (polígonos en el plano XZ).</summary>
    public static class Geometria
    {
        public static float Area(List<Vector2> p)
        {
            float a = 0;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 u = p[i], w = p[(i + 1) % p.Count];
                a += u.x * w.y - w.x * u.y;
            }
            return a * .5f;
        }

        public static Vector2 Centroide(List<Vector2> p)
        {
            Vector2 s = Vector2.zero;
            foreach (var q in p) s += q;
            return p.Count > 0 ? s / p.Count : s;
        }

        static float Cruz(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        static bool Dentro(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cruz(a, b, p), d2 = Cruz(b, c, p), d3 = Cruz(c, a, p);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        /// <summary>Triangulación por recorte de orejas. Devuelve índices del polígono.</summary>
        public static List<int> Triangular(List<Vector2> poli)
        {
            var res = new List<int>();
            int n = poli.Count;
            if (n < 3) return res;
            var idx = new List<int>();
            bool ccw = Area(poli) > 0;
            for (int i = 0; i < n; i++) idx.Add(ccw ? i : n - 1 - i);
            int guardia = n * n + 10;
            while (idx.Count > 3 && guardia-- > 0)
            {
                bool corto = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    Vector2 a = poli[ia], b = poli[ib], c = poli[ic];
                    if (Cruz(a, b, c) <= 1e-6f) continue;
                    bool vacia = true;
                    for (int k = 0; k < idx.Count; k++)
                    {
                        int ik = idx[k];
                        if (ik == ia || ik == ib || ik == ic) continue;
                        if (Dentro(poli[ik], a, b, c)) { vacia = false; break; }
                    }
                    if (!vacia) continue;
                    res.Add(ia); res.Add(ib); res.Add(ic);
                    idx.RemoveAt(i);
                    corto = true;
                    break;
                }
                if (!corto) break; // polígono degenerado: lo que quede se descarta
            }
            if (idx.Count == 3) { res.Add(idx[0]); res.Add(idx[1]); res.Add(idx[2]); }
            return res;
        }

        public static bool PuntoEnPoligono(Vector2 p, List<Vector2> poli)
        {
            bool dentro = false;
            for (int i = 0, j = poli.Count - 1; i < poli.Count; j = i++)
            {
                if (((poli[i].y > p.y) != (poli[j].y > p.y)) &&
                    (p.x < (poli[j].x - poli[i].x) * (p.y - poli[i].y) / (poli[j].y - poli[i].y + 1e-9f) + poli[i].x))
                    dentro = !dentro;
            }
            return dentro;
        }

        /// <summary>Punto más cercano en un segmento; t en 0..1.</summary>
        public static Vector3 CercanoSegmento(Vector3 p, Vector3 a, Vector3 b, out float t)
        {
            Vector3 ab = b - a;
            float l2 = ab.sqrMagnitude;
            t = l2 < 1e-6f ? 0 : Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2);
            return a + ab * t;
        }

        public static float Hash(float x) => Mathf.Repeat(Mathf.Sin(x * 12.9898f) * 43758.5453f, 1f);
    }
}
