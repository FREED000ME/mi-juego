using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chatarra
{
    /// <summary>Constructor de mallas de caras planas con color por vértice. Alfa 0 = material que brilla.</summary>
    public class Malla
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Color32> c = new List<Color32>();
        readonly List<int> t = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 d, Vector3 fuera, Color col)
        {
            Vector3 nor = Vector3.Cross(b - a, d - a);
            if (nor.sqrMagnitude < 1e-14f) return;
            nor.Normalize();
            if (Vector3.Dot(nor, fuera) < 0) { var x = b; b = d; d = x; nor = -nor; }
            int i = v.Count; Color32 cc = col;
            v.Add(a); v.Add(b); v.Add(d);
            for (int k = 0; k < 3; k++) { n.Add(nor); c.Add(cc); t.Add(i + k); }
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 fuera, Color col) { Tri(a, b, d, fuera, col); Tri(a, d, e, fuera, col); }

        static readonly Vector3[] Cubo =
        {
            new Vector3(-.5f,-.5f,-.5f), new Vector3(.5f,-.5f,-.5f), new Vector3(.5f,-.5f,.5f), new Vector3(-.5f,-.5f,.5f),
            new Vector3(-.5f,.5f,-.5f), new Vector3(.5f,.5f,-.5f), new Vector3(.5f,.5f,.5f), new Vector3(-.5f,.5f,.5f)
        };
        static readonly int[] Caras = { 0,1,2,3, 4,5,6,7, 0,1,5,4, 1,2,6,5, 2,3,7,6, 3,0,4,7 };

        public void Caja(Matrix4x4 m, Color col)
        {
            Vector3 cen = m.MultiplyPoint3x4(Vector3.zero);
            for (int f = 0; f < 24; f += 4)
            {
                Vector3 a = m.MultiplyPoint3x4(Cubo[Caras[f]]), b = m.MultiplyPoint3x4(Cubo[Caras[f + 1]]);
                Vector3 d = m.MultiplyPoint3x4(Cubo[Caras[f + 2]]), e = m.MultiplyPoint3x4(Cubo[Caras[f + 3]]);
                Quad(a, b, d, e, (a + d) * .5f - cen, col);
            }
        }
        public void Cilindro(Matrix4x4 m, int lados, Color col, float radioArriba = .5f)
        {
            Vector3 cen = m.MultiplyPoint3x4(Vector3.zero), ar = m.MultiplyPoint3x4(Vector3.up * .5f), ab = m.MultiplyPoint3x4(Vector3.down * .5f);
            for (int i = 0; i < lados; i++)
            {
                float a0 = i * Mathf.PI * 2 / lados, a1 = (i + 1) * Mathf.PI * 2 / lados;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 b0 = m.MultiplyPoint3x4(d0 * .5f + Vector3.down * .5f), b1 = m.MultiplyPoint3x4(d1 * .5f + Vector3.down * .5f);
                Vector3 t0 = m.MultiplyPoint3x4(d0 * radioArriba + Vector3.up * .5f), t1 = m.MultiplyPoint3x4(d1 * radioArriba + Vector3.up * .5f);
                Quad(b0, b1, t1, t0, (b0 + b1) * .5f - ab, col);
                Tri(ar, t0, t1, ar - cen, col); Tri(ab, b0, b1, ab - cen, col);
            }
        }
        public void Esfera(Matrix4x4 m, int seg, Color col)
        {
            Vector3 cen = m.MultiplyPoint3x4(Vector3.zero);
            int an = Mathf.Max(3, seg / 2 + 1);
            for (int j = 0; j < an; j++)
                for (int i = 0; i < seg; i++)
                {
                    Vector3 a = m.MultiplyPoint3x4(P(i, j, seg, an)), b = m.MultiplyPoint3x4(P(i + 1, j, seg, an));
                    Vector3 d = m.MultiplyPoint3x4(P(i + 1, j + 1, seg, an)), e = m.MultiplyPoint3x4(P(i, j + 1, seg, an));
                    Quad(a, b, d, e, (a + b + d + e) * .25f - cen, col);
                }
        }
        static Vector3 P(int i, int j, int seg, int an)
        {
            float u = Mathf.PI * 2 * i / seg, w = Mathf.PI * j / an;
            return new Vector3(Mathf.Sin(w) * Mathf.Cos(u), Mathf.Cos(w), Mathf.Sin(w) * Mathf.Sin(u)) * .5f;
        }
        public Mesh Crear(string nombre)
        {
            var m = new Mesh { name = nombre, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>Modelo leído de un texto de Resources/Modelos. Cada «grupo» es una pieza que se puede mover.</summary>
    public class Modelo
    {
        class Pieza { public string nombre; public Vector3 piv; public Mesh malla; }
        static readonly Dictionary<string, List<Pieza>> cache = new Dictionary<string, List<Pieza>>();

        public GameObject go; public Transform tr;
        readonly Dictionary<string, Transform> grupos = new Dictionary<string, Transform>();
        readonly List<MeshRenderer> rs = new List<MeshRenderer>();
        static MaterialPropertyBlock mpb;

        public Transform G(string nombre) { return grupos[nombre]; }

        public static Modelo Crear(string nombre, Transform padre = null, float escala = 1, int paleta = 0)
        {
            var mo = new Modelo { go = new GameObject(nombre) };
            mo.tr = mo.go.transform;
            mo.tr.SetParent(padre, false);
            mo.tr.localScale = Vector3.one * escala;
            foreach (var p in Leer(nombre, paleta))
            {
                var h = new GameObject(p.nombre);
                h.transform.SetParent(mo.tr, false);
                h.transform.localPosition = p.piv;
                h.AddComponent<MeshFilter>().sharedMesh = p.malla;
                mo.rs.Add(Juego.Pintar(h, Recursos.I.mundo));
                mo.grupos[p.nombre] = h.transform;
            }
            return mo;
        }
        public void Destello(float x)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            mpb.SetFloat("_Destello", x);
            foreach (var r in rs) r.SetPropertyBlock(mpb);
        }

        static float F(string s) { return float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }

        static List<Pieza> Leer(string nombre, int paleta)
        {
            string clave = nombre + "|" + paleta;
            List<Pieza> res;
            if (cache.TryGetValue(clave, out res) && res.Count > 0 && res[0].malla != null) return res;
            var ta = Resources.Load<TextAsset>("Modelos/" + nombre);
            if (ta == null) throw new System.Exception("[Forja3D] ERROR: falta el modelo " + nombre);
            res = new List<Pieza>();
            var act = new Pieza { nombre = "base" };
            var m = new Malla(); bool algo = false;
            foreach (var linea in ta.text.Split('\n'))
            {
                var f = linea.Split(new[] { ' ', '\r', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (f.Length == 0 || f[0] == "#") continue;
                if (f[0] == "grupo")
                {
                    if (algo) { act.malla = m.Crear(nombre + "." + act.nombre); res.Add(act); }
                    act = new Pieza { nombre = f[1], piv = new Vector3(F(f[2]), F(f[3]), F(f[4])) };
                    m = new Malla(); algo = false; continue;
                }
                algo = true;
                if (f[0] == "tubo")
                {
                    Vector3 a = new Vector3(F(f[1]), F(f[2]), F(f[3])), b = new Vector3(F(f[4]), F(f[5]), F(f[6]));
                    float r = F(f[7]), l = (b - a).magnitude;
                    if (l < 1e-5f) continue;
                    m.Cilindro(Matrix4x4.TRS((a + b) * .5f, Quaternion.FromToRotation(Vector3.up, (b - a) / l), new Vector3(r * 2, l, r * 2)), 6, Col(Garaje.Tinte(paleta, f[8])));
                    continue;
                }
                var mat = Matrix4x4.TRS(new Vector3(F(f[1]), F(f[2]), F(f[3])), Quaternion.Euler(F(f[7]), F(f[8]), F(f[9])), new Vector3(F(f[4]), F(f[5]), F(f[6])));
                int lados = f.Length > 11 ? int.Parse(f[11]) : 10;
                Color col = Col(Garaje.Tinte(paleta, f[10]));
                switch (f[0])
                {
                    case "caja": m.Caja(mat, col); break;
                    case "cil": m.Cilindro(mat, lados, col); break;
                    case "cono": m.Cilindro(mat, lados, col, 0); break;
                    case "esf": m.Esfera(mat, lados, col); break;
                }
            }
            if (algo) { act.malla = m.Crear(nombre + "." + act.nombre); res.Add(act); }
            cache[clave] = res;
            return res;
        }
        public static Color Col(string s)
        {
            bool brilla = s.EndsWith("!");
            Color c; ColorUtility.TryParseHtmlString(brilla ? s.Substring(0, s.Length - 1) : s, out c);
            c.a = brilla ? 0 : 1; return c;
        }
    }
}
