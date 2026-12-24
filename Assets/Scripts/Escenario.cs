using System.Collections.Generic;
using UnityEngine;

namespace Chatarra
{
    /// <summary>Valle del Óxido: tramos de 200 m que se reciclan. 0 patio · 1 cañón de alas · 2 bosque de torres · 3 la trituradora.</summary>
    public class Escenario
    {
        protected class Tramo { public Transform tr; public float z; public readonly Dictionary<string, List<Modelo>> p = new Dictionary<string, List<Modelo>>(); public readonly List<Vector4> obst = new List<Vector4>(); }
        protected const float L = 200; protected const int N = 4; protected readonly List<Tramo> ts = new List<Tramo>(); public int zona; protected System.Random az = new System.Random(3); public readonly GameObject go;
        public virtual bool EsMar { get { return false; } }
        readonly Modelo casa; readonly List<Modelo> gallinas = new List<Modelo>(); float casaZ;

        static float H(float x, float z)
        {
            float w = Mathf.PI * 2 / L, a = Mathf.Abs(x), b = Mathf.Clamp01((a - 26) / 70);
            return Mathf.Sin(z * w * 2 + x * .05f) * .5f + Mathf.Sin(z * w * 5 + x * .11f) * .35f + b * (9 + 8 * Mathf.Sin(z * w + x * .03f) + 5 * Mathf.Sin(z * w * 3 + x * .07f)) + b * b * 14;
        }
        static Mesh Suelo()
        {
            var m = new Malla(); Color a = Modelo.Col("#E0A862"), b = Modelo.Col("#C98B4C"), c = Modelo.Col("#A8653A"); const float P = 10;
            for (float x = -220; x < 220; x += P) for (float z = 0; z < L; z += P)
                {
                    Vector3 p0 = new Vector3(x, H(x, z), z), p1 = new Vector3(x + P, H(x + P, z), z), p2 = new Vector3(x + P, H(x + P, z + P), z + P), p3 = new Vector3(x, H(x, z + P), z + P);
                    float h = Mathf.Abs(Mathf.Sin(x * 12.9f + z * 7.23f)); Color k = Color.Lerp(Color.Lerp(a, b, h), c, Mathf.Clamp01((p0.y - 8) / 26)); k.a = 1; m.Quad(p0, p1, p2, p3, Vector3.up, k);
                }
            return m.Crear("suelo");
        }
        protected Escenario(Transform padre, string nombre) { go = new GameObject(nombre); go.transform.SetParent(padre, false); }
        public Escenario(Transform abuelo) : this(abuelo, "Valle")
        {
            var padre = go.transform;
            var suelo = Suelo();
            for (int i = 0; i < N; i++)
            {
                var t = new Tramo { tr = new GameObject("tramo" + i).transform }; t.tr.SetParent(padre, false); var g = new GameObject("suelo"); g.transform.SetParent(t.tr, false); g.AddComponent<MeshFilter>().sharedMesh = suelo; Juego.Pintar(g, Recursos.I.mundo);
                Pieza(t, "monton1", 2, 1); Pieza(t, "monton2", 2, 1.1f); Pieza(t, "monton3", 3, 1); Pieza(t, "torre", 4, 1); Pieza(t, "avion_muerto", 2, 1); Pieza(t, "arco", 1, 1.45f); ts.Add(t);
            }
            casa = Modelo.Crear("casa", padre, 1.1f); for (int i = 0; i < 6; i++) gallinas.Add(Modelo.Crear("gallina", padre, 1.3f));
        }
        protected static void Pieza(Tramo t, string n, int c, float e) { var l = new List<Modelo>(); for (int i = 0; i < c; i++) l.Add(Modelo.Crear(n, t.tr, e)); t.p[n] = l; }
        protected float R(float a, float b) { return a + (float)az.NextDouble() * (b - a); }
        public virtual void Reiniciar()
        {
            zona = 0; az = new System.Random(11); casaZ = 13; for (int i = 0; i < N; i++) { ts[i].z = (i - 1) * L + 60; Armar(ts[i], i == 1 || i == 0); }
            casa.go.SetActive(true); Mover(0);
        }
        protected virtual void Armar(Tramo t, bool libre)
        {
            t.obst.Clear(); int izq = 0;
            foreach (var kv in t.p) foreach (var m in kv.Value)
                {
                    float s = izq++ % 2 == 0 ? -1 : 1, z = R(10, L - 10); bool ver = true; float x = 0, giro = R(0, 360);
                    switch (kv.Key)
                    {
                        case "monton1": case "monton2": x = s * (zona == 1 ? R(44, 54) : R(62, 105)); break;
                        case "monton3": x = s * (zona == 1 ? R(40, 50) : R(44, 90)); break;
                        case "avion_muerto": x = s * R(42, 64); ver = zona < 3; break;
                        case "torre":
                            ver = zona == 2 && !libre; if (!ver) { x = s * R(60, 100); ver = zona != 1; giro = 0; break; }
                            x = R(-20, 20); z = 25 + (izq % 4) * 48 + R(-8, 8); giro = 0; t.obst.Add(new Vector4(x, z, 1.9f, 33)); break;
                        case "arco": ver = zona == 1 && !libre; x = 0; giro = 0; if (ver) { t.obst.Add(new Vector4(-27.5f, z, 3.6f, 60)); t.obst.Add(new Vector4(27.5f, z, 3.6f, 60)); } break;
                    }
                    m.go.SetActive(ver); m.tr.localPosition = new Vector3(x, kv.Key == "torre" || kv.Key == "arco" ? -1 : H(x, z) - 2, z); m.tr.localRotation = Quaternion.Euler(0, giro, 0);
                }
        }
        protected virtual void Mover(float d)
        {
            foreach (var t in ts) { t.z -= d; t.tr.localPosition = new Vector3(0, 0, t.z); }
            casaZ -= d; casa.tr.position = new Vector3(-15, .2f, casaZ + 14); casa.tr.rotation = Quaternion.Euler(0, -25, 0);
            for (int i = 0; i < gallinas.Count; i++)
            {
                float t = Juego.I != null ? Juego.I.reloj : 0, salto = d > 0 && casaZ < 12 ? Mathf.Abs(Mathf.Sin(t * 9 + i)) * 1.1f : Mathf.Abs(Mathf.Sin(t * 2 + i * 2)) * .08f;
                gallinas[i].tr.position = new Vector3(-7 + i * 3.1f + (i % 2) * 1.5f + (casaZ < 12 ? (i < 3 ? -1 : 1) * (12 - casaZ) * .12f : 0), .3f + salto, casaZ + 4 + (i * 37 % 11)); gallinas[i].tr.rotation = Quaternion.Euler(0, i * 73 + Mathf.Sin(t + i) * 30, 0);
            }
            if (casaZ < -60) { casa.go.SetActive(false); foreach (var g in gallinas) g.go.SetActive(false); } else foreach (var g in gallinas) g.go.SetActive(true);
        }
        protected float paso;
        /// <summary>Hay un peligro que se esquiva subiendo el escudo (los rayos de la tormenta).</summary>
        public virtual bool Alerta { get { return false; } }
        protected virtual void Extra(Nave n, float dt) { }
        public void Tick(Nave n, float dt)
        {
            paso = dt; Mover(n.velocidad * dt); Extra(n, dt);
            foreach (var t in ts)
            {
                if (t.z < -L - 20) { t.z += L * N; t.tr.localPosition = new Vector3(0, 0, t.z); Armar(t, false); }
                if (n.invul > 0) continue;
                foreach (var o in t.obst) if (Mathf.Abs(o.y + t.z) < 1.5f + n.velocidad * dt && Mathf.Abs(o.x - n.pos.x) < o.z && (o.w > 0 ? n.pos.y < o.w : n.pos.y > -o.w)) { n.Trompo(); n.vel.x = Mathf.Sign(n.pos.x - o.x) * 24; break; }
            }
        }
        /// <summary>Distancia al próximo obstáculo en la ruta (para el piloto automático).</summary>
        public Vector2? Estorbo(Nave n) { foreach (var t in ts) foreach (var o in t.obst) { float z = o.y + t.z; if (o.z < 27 && z > 0 && z < 75 && Mathf.Abs(o.x - n.pos.x) < o.z + 3) return new Vector2(o.x, z); } return null; }
        /// <summary>Altura segura para pasar la próxima rama o la cera que cruza todo el camino (para el piloto automático).</summary>
        public float? Paso(Nave n) { foreach (var t in ts) foreach (var o in t.obst) { float z = o.y + t.z; if (o.z >= 27 && z > -2 && z < 70) return o.w > 0 ? o.w + 4 : -o.w - 4; } return null; }
    }
}
