using UnityEngine;

namespace Chatarra
{
    /// <summary>Mar de Grúas. 0 laberinto de grúas · 1 mercado flotante · 2 la Gran Ola · 3 bahía de la aduana · 4 dentro del acorazado.</summary>
    public class EscenarioMar : Escenario
    {
        readonly GameObject agua; float avance;
        public override bool EsMar { get { return zona != 4; } }
        static float reloj, av;
        /// <summary>Altura del oleaje en un punto del mundo; igual a la del shader Mar.</summary>
        public static float Altura(float x, float z)
        {
            z += av; return .7f * Mathf.Sin(.050f * x + .0628319f * z + reloj * 1.1f) + .4f * Mathf.Sin(-.09f * x + .1570796f * z + reloj * 1.7f) + .22f * Mathf.Sin(.16f * x + .2827433f * z + reloj * 2.3f);
        }
        static Mesh Plano()
        {
            const int nx = 56, nz = 100; var v = new Vector3[(nx + 1) * (nz + 1)]; var t = new int[nx * nz * 6]; int q = 0;
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float u = i / (float)nx * 2 - 1, w = j / (float)nz; v[j * (nx + 1) + i] = new Vector3(Mathf.Sign(u) * (Mathf.Abs(u) * 70 + Mathf.Pow(Mathf.Abs(u), 4) * 380), 0, -20 + w * 180 + w * w * w * 540); }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int a = j * (nx + 1) + i, b = a + nx + 1; t[q++] = a; t[q++] = b; t[q++] = a + 1; t[q++] = a + 1; t[q++] = b; t[q++] = b + 1; }
            var m = new Mesh { name = "mar" }; m.vertices = v; m.triangles = t; m.bounds = new Bounds(Vector3.zero, Vector3.one * 3000); return m;
        }
        /// <summary>El tubo de una ola gigante: se vuela por dentro, con el labio de espuma cayendo a la derecha.</summary>
        static Mesh Ola()
        {
            var m = new Malla(); const int na = 18, nz = 20; Color hondo = Modelo.Col("#0E4A57"), medio = Modelo.Col("#1F8A8C"), claro = Modelo.Col("#7FE0CF"), espuma = Modelo.Col("#F0FBF6"); Vector3 cen = new Vector3(0, 13, 0);
            System.Func<int, int, float, Vector3> P = (i, j, g) =>
            {
                float k = i / (float)na, z = j / (float)nz, an = Mathf.Lerp(222, 42, k) * Mathf.Deg2Rad, w = z * Mathf.PI * 2, r = 33 + g + Mathf.Sin(w * 2 + k * 5) * 1.6f + Mathf.Sin(w * 5 + k * 11) * .8f - k * k * 4;
                return cen + new Vector3(Mathf.Cos(an) * r, Mathf.Sin(an) * r * .94f, z * L);
            };
            for (int j = 0; j < nz; j++) for (int i = 0; i < na; i++)
                {
                    Vector3 a = P(i, j, 0), b = P(i + 1, j, 0), c = P(i + 1, j + 1, 0), d = P(i, j + 1, 0), e = (a + c) * .5f, dentro = cen + Vector3.forward * e.z - e; float k = i / (float)na, f = Mathf.Abs(Mathf.Sin(i * 3.1f + j * 7.7f));
                    Color col = k < .55f ? Color.Lerp(hondo, medio, k / .55f) : Color.Lerp(medio, claro, (k - .55f) / .45f); col = Color.Lerp(col, medio, f * .22f); if (i >= na - 1) col = espuma; else if (f > .95f) col = Color.Lerp(col, espuma, .3f); col.a = k > .60f ? 0 : 1; if (col.a < .5f) col = new Color(col.r * .80f, col.g * .80f, col.b * .82f, 0); m.Quad(a, b, c, d, dentro, col);
                    Vector3 a2 = P(i, j, 3), b2 = P(i + 1, j, 3), c2 = P(i + 1, j + 1, 3), d2 = P(i, j + 1, 3); col.a = 1; m.Quad(a2, b2, c2, d2, -dentro, Color.Lerp(col, hondo, .4f));
                    if (i == na - 1) m.Quad(b, b2, c2, c, Vector3.down, espuma);
                }
            for (int j = 0; j < 34; j++) { Vector3 p = P(na, j * nz / 34, 1) + new Vector3(Mathf.Sin(j * 5.1f) * 1.5f, -Mathf.Abs(Mathf.Sin(j * 2.3f)) * 9, j * L / 34f % 10); m.Esfera(Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * (2.2f + 1.6f * Mathf.Abs(Mathf.Sin(j * 1.7f)))), 6, espuma); }
            return m.Crear("ola");
        }
        public EscenarioMar(Transform padre) : base(padre, "Mar")
        {
            agua = new GameObject("agua"); agua.transform.SetParent(go.transform, false); agua.AddComponent<MeshFilter>().sharedMesh = Plano(); Juego.Pintar(agua, Recursos.I.mar); var ola = Ola();
            for (int i = 0; i < N; i++)
            {
                var t = new Tramo { tr = new GameObject("tramo" + i).transform }; t.tr.SetParent(go.transform, false); Pieza(t, "grua", 4, 1); Pieza(t, "puesto", 6, 1.15f); Pieza(t, "faro", 1, 1.25f); Pieza(t, "barco_hundido", 2, 1.15f); Pieza(t, "boya", 6, .8f); Pieza(t, "bodega", 5, 1); Pieza(t, "cadena", 3, 1);
                var g = new GameObject("ola"); g.transform.SetParent(t.tr, false); g.AddComponent<MeshFilter>().sharedMesh = ola; Juego.Pintar(g, Recursos.I.mundo); g.SetActive(false); ts.Add(t);
            }
        }
        public override void Reiniciar() { zona = 0; avance = 0; az = new System.Random(23); for (int i = 0; i < N; i++) { ts[i].z = (i - 1) * L + 60; Armar(ts[i], i < 2); } Mover(0); }
        /// <summary>Cambia de lugar al instante (entrar y salir del acorazado).</summary>
        public void Saltar(int z) { zona = z; for (int i = 0; i < N; i++) { ts[i].z = (i - 1) * L + 20; Armar(ts[i], i < 2); } Mover(0); }
        protected override void Armar(Tramo t, bool libre)
        {
            t.obst.Clear(); int n = 0; foreach (Transform h in t.tr) if (h.name == "ola") h.gameObject.SetActive(zona == 2 && !libre);
            foreach (var kv in t.p) for (int i = 0; i < kv.Value.Count; i++)
                {
                    var m = kv.Value[i]; float s = (i + n++) % 2 == 0 ? -1 : 1, x = 0, y = -.5f, z = R(8, L - 8), giro = 0; bool ver = zona != 4;
                    switch (kv.Key)
                    {
                        case "grua": s = i % 2 == 0 ? -1 : 1; z = 22 + i * 50 + R(-8, 8); if (zona == 0 && !libre) { x = s * R(37, 42); giro = s < 0 ? 0 : 180; t.obst.Add(new Vector4(x - s * 31, z, 2, -21)); } else { x = s * R(66, 120); giro = R(0, 360); ver = zona < 2 || zona == 3 && i < 2; } break;
                        case "puesto": x = s * (zona == 1 ? R(32, 46) : R(50, 90)); giro = R(-25, 25) + (s < 0 ? -50 : 50); ver = zona == 1 || zona == 0 && i == 0; z = 12 + i * 32 + R(-5, 5); break;
                        case "faro": x = s * R(58, 76); ver = zona == 3 || zona == 1; break;
                        case "barco_hundido": x = s * R(52, 84); giro = R(0, 360); ver = zona == 0 || zona == 3; break;
                        case "boya": s = i % 2 == 0 ? -1 : 1; x = s * 30; z = 10 + i / 2 * 66; ver = zona != 2 && zona != 4; break;
                        case "bodega": ver = zona == 4; y = 0; z = i * 40; break;
                        case "cadena": ver = zona == 4 && !libre; y = 0; x = R(-18, 18); z = 40 + i * 60 + R(-10, 10); if (ver) t.obst.Add(new Vector4(x, z, 2.7f, 60)); break;
                    }
                    m.go.SetActive(ver); m.tr.localPosition = new Vector3(x, y, z); m.tr.localRotation = Quaternion.Euler(0, giro, 0);
                }
        }
        protected override void Mover(float d)
        {
            avance = Mathf.Repeat(avance + d, 200); reloj = Juego.I != null ? Juego.I.reloj : 0; av = avance; Shader.SetGlobalFloat("_Avance", avance); agua.SetActive(zona != 4);
            foreach (var t in ts)
            {
                t.z -= d; t.tr.localPosition = new Vector3(0, 0, t.z);
                foreach (var b in t.p["boya"]) if (b.go.activeSelf) { Vector3 p = b.tr.position; b.tr.position = new Vector3(p.x, Altura(p.x, p.z), p.z); b.tr.rotation = Quaternion.Euler(Mathf.Sin(reloj * 1.3f + p.x) * 9, 0, Mathf.Sin(reloj * 1.1f + p.z * .03f) * 9); }
                foreach (var b in t.p["puesto"]) if (b.go.activeSelf) { Vector3 p = b.tr.localPosition; b.tr.localPosition = new Vector3(p.x, Mathf.Sin(reloj * 1.2f + p.x) * .4f - .4f, p.z); }
                var f = t.p["faro"][0]; if (f.go.activeSelf && Juego.I != null) { Vector3 o = f.tr.TransformPoint(new Vector3(0, 36, 0)); float a = reloj * .8f + p0(t); Vector3 dir = new Vector3(Mathf.Cos(a), -.06f, Mathf.Sin(a)); Efectos.Trazo(o, o + dir * 190, 7, new Color(1, .93f, .68f, .22f)); Efectos.Punto(o, 8, new Color(1, .9f, .6f, .6f)); }
            }
        }
        static float p0(Tramo t) { return t.tr.GetSiblingIndex(); }
    }
}
