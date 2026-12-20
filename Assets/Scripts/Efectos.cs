using System.Collections.Generic;
using UnityEngine;

namespace Chatarra
{
    /// <summary>Partículas y trazos en dos mallas dinámicas (luz y humo). Sin objetos que crear ni destruir.</summary>
    public static class Efectos
    {
        class Lote
        {
            public Mesh m; public readonly List<Vector3> v = new List<Vector3>(); readonly List<Color32> c = new List<Color32>();
            readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>();
            public Lote(string nombre, Material mat, Transform padre)
            {
                m = new Mesh { name = nombre, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.MarkDynamic();
                var g = new GameObject(nombre); g.transform.SetParent(padre, false);
                g.AddComponent<MeshFilter>().sharedMesh = m; Juego.Pintar(g, mat);
            }
            public void Limpiar() { v.Clear(); c.Clear(); uv.Clear(); t.Clear(); }
            public void Cuadro(Vector3 p, Vector3 x, Vector3 y, Color col)
            {
                int i = v.Count; Color32 cc = col;
                v.Add(p - x - y); v.Add(p + x - y); v.Add(p + x + y); v.Add(p - x + y);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                for (int k = 0; k < 4; k++) c.Add(cc);
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            public void Subir()
            {
                m.Clear(); if (v.Count == 0) return;
                m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0, false);
                m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            }
        }
        struct Part { public Vector3 p, v; public float t, max, tam, crece, grav; public Color col; public bool humo, mundo; }

        static Lote luz, humo; static Camera cam;
        static readonly Part[] ps = new Part[700]; static int sig;
        static float R(float a, float b) { return Random.Range(a, b); }

        public static void Iniciar(Transform padre, Camera c)
        {
            cam = c; luz = new Lote("Luz", Recursos.I.brillo, padre); humo = new Lote("Humo", Recursos.I.humo, padre); Reiniciar();
        }
        public static void Reiniciar() { for (int i = 0; i < ps.Length; i++) ps[i].t = 0; sig = 0; }
        public static void Comenzar() { luz.Limpiar(); humo.Limpiar(); }

        public static void Punto(Vector3 p, float tam, Color c) { luz.Cuadro(p, cam.transform.right * tam, cam.transform.up * tam, c); }
        /// <summary>Línea luminosa de a hasta b, siempre de cara a la cámara.</summary>
        public static void Trazo(Vector3 a, Vector3 b, float ancho, Color c)
        {
            Vector3 d = b - a, lado = Vector3.Cross(d, cam.transform.position - (a + b) * .5f);
            if (lado.sqrMagnitude < 1e-8f) { Punto(b, ancho, c); return; }
            luz.Cuadro((a + b) * .5f, d * .5f, lado.normalized * ancho, c);
        }
        public static void Aro(Vector3 p, float r, float ancho, Color c, int n = 20)
        {
            Vector3 x = cam.transform.right * r, y = cam.transform.up * r, ant = p + x;
            for (int i = 1; i <= n; i++)
            {
                float a = Mathf.PI * 2 * i / n; Vector3 q = p + x * Mathf.Cos(a) + y * Mathf.Sin(a);
                Trazo(ant, q, ancho, c); ant = q;
            }
        }
        static void Nueva(Vector3 p, Vector3 v, float vida, float tam, float crece, Color c, bool esHumo, float grav = 0, bool mundo = true)
        {
            ps[sig] = new Part { p = p, v = v, t = vida, max = vida, tam = tam, crece = crece, col = c, humo = esHumo, grav = grav, mundo = mundo };
            sig = (sig + 1) % ps.Length;
        }
        public static void Chispas(Vector3 p, int n, Color c, float fuerza = 14)
        {
            for (int i = 0; i < n; i++) Nueva(p, Random.insideUnitSphere * fuerza, R(.2f, .55f), R(.12f, .35f), -.2f, c, false, 12);
        }
        public static void Humo(Vector3 p, Vector3 v, float tam, Color c, float vida = 1.2f, bool mundo = true)
        {
            Nueva(p, v + Random.insideUnitSphere * tam, vida * R(.7f, 1.2f), tam, tam * 1.6f, c, true, -1.5f, mundo);
        }
        public static void Explosion(Vector3 p, float r, Color metal)
        {
            Nueva(p, Vector3.zero, .16f, r * 2.4f, r * 8, new Color(1, .95f, .8f), false, 0, false);
            for (int i = 0; i < 9; i++) Nueva(p + Random.insideUnitSphere * r * .5f, Random.insideUnitSphere * r * 3, R(.3f, .6f), r * R(.5f, 1), r, new Color(1, R(.35f, .65f), .12f), false, 0, false);
            for (int i = 0; i < 7; i++) Nueva(p + Random.insideUnitSphere * r * .6f, Random.insideUnitSphere * r * 2, R(.8f, 1.6f), r * R(.5f, .9f), r * 1.2f, new Color(.16f, .12f, .10f, .75f), true, -2);
            for (int i = 0; i < 14; i++) Nueva(p, Random.insideUnitSphere * r * 9, R(.5f, 1.1f), R(.15f, .4f), 0, i % 3 == 0 ? metal : new Color(1, .7f, .3f), i % 3 == 0, 24);
        }
        /// <summary>Los Cobradores se rompen en recibos.</summary>
        public static void Recibos(Vector3 p, int n)
        {
            for (int i = 0; i < n; i++) Nueva(p, Random.insideUnitSphere * 9, R(1, 2.2f), R(.25f, .45f), 0, new Color(.98f, .95f, .84f, 1), true, 2.5f);
        }
        public static void Polvo(Vector3 p, float r, int n = 5)
        {
            for (int i = 0; i < n; i++) Nueva(p + Random.insideUnitSphere * r * .5f, new Vector3(R(-1, 1), R(.5f, 2), R(-1, 1)) * r, R(.8f, 1.6f), r * R(.6f, 1), r, new Color(.85f, .66f, .42f, .45f), true);
        }
        public static void Espuma(Vector3 p, Vector3 v, float tam) { Nueva(p, v + Random.insideUnitSphere * 2, R(.4f, .8f), tam * R(.5f, 1), tam, new Color(.86f, .95f, .95f, .6f), true, 16); }
        /// <summary>Aspa borrosa de la hélice en movimiento.</summary>
        public static void Aspa(Vector3 p, Vector3 largo, Vector3 ancho, Color c) { humo.Cuadro(p, largo, ancho, c); }
        static float arena;
        public static void Tick(float dt, float velocidad)
        {
            // arena en el viento: da la sensación de velocidad
            arena += dt * Mathf.Lerp(8, 46, velocidad / 100);
            Vector3 o = cam.transform.position;
            while (arena > 1)
            {
                arena -= 1;
                Vector2 q = Random.insideUnitCircle.normalized * R(4, 26);
                Nueva(o + new Vector3(q.x, q.y, 95), Vector3.zero, 2.4f, .05f, 0, new Color(1, .86f, .6f, .5f), false, 0, true);
            }
            for (int i = 0; i < ps.Length; i++)
            {
                if (ps[i].t <= 0) continue;
                var s = ps[i]; s.t -= dt; s.v.y -= s.grav * dt; s.p += s.v * dt; if (s.mundo) s.p.z -= velocidad * dt;
                s.tam = Mathf.Max(.02f, s.tam + s.crece * dt); ps[i] = s;
                if (s.t <= 0 || s.p.z < -6) { ps[i].t = 0; continue; }
                float k = s.t / s.max; Color c = s.col;
                if (s.humo) { c.a *= Mathf.Min(1, k * 1.6f); humo.Cuadro(s.p, cam.transform.right * s.tam, cam.transform.up * s.tam, c); }
                else if (s.v == Vector3.zero && s.mundo) { c.a *= Mathf.Min(1, (s.max - s.t) * 2); Trazo(s.p, s.p + Vector3.forward * velocidad * .035f, s.tam, c); }
                else { c.a *= k; Punto(s.p, s.tam, c); }
            }
        }
        public static void Subir() { luz.Subir(); humo.Subir(); }
    }
}
