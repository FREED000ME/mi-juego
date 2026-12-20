using System.Collections.Generic;
using UnityEngine;

namespace Chatarra
{
    /// <summary>Cielo pintado una sola vez por ambiente en una panorámica, más una malla de estrellas. Antes se calculaba entero en cada cuadro.</summary>
    public static class Boveda
    {
        public static int Horneados; public static GameObject Domo_ { get { return tr.gameObject; } } public static GameObject Estrellas_ { get { return estrellas; } }
        const int W = 1536, H = 768; static readonly Dictionary<Ambiente, RenderTexture> cielos = new Dictionary<Ambiente, RenderTexture>(); static Transform tr; static GameObject estrellas; static Camera cam;

        public static void Iniciar(Transform padre, Camera c)
        {
            cam = c; cielos.Clear(); Shader.SetGlobalTexture("_Grano", Grano()); var g = new GameObject("Boveda"); tr = g.transform; tr.SetParent(padre, false); g.AddComponent<MeshFilter>().sharedMesh = Domo(); Juego.Pintar(g, Recursos.I.cielo);
            estrellas = new GameObject("Estrellas"); estrellas.transform.SetParent(tr, false); estrellas.AddComponent<MeshFilter>().sharedMesh = Puntos(); Juego.Pintar(estrellas, Recursos.I.estrellas);
        }
        static RenderTexture Cielo(Ambiente a)
        {
            RenderTexture t; if (cielos.TryGetValue(a, out t) && t != null && t.IsCreated()) return t; // Android puede tirarla al salir de la app: se repinta
            if (t == null) { t = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, useMipMap = false }; cielos[a] = t; }
            t.Create(); Horneados++; Ambiente.Valores(a, a, 0); var antes = RenderTexture.active; Graphics.Blit(null, t, Recursos.I.horno); RenderTexture.active = antes; return t;
        }
        /// <summary>Pinta por adelantado los cielos de una misión para que no haya tirones en vuelo.</summary>
        public static void Preparar(params Ambiente[] l) { foreach (var a in l) Cielo(a); }
        public static void Mezclar(Ambiente a, Ambiente b, float k) { Shader.SetGlobalTexture("_CieloA", Cielo(a)); Shader.SetGlobalTexture("_CieloB", Cielo(b)); Shader.SetGlobalFloat("_MezclaCielo", k); bool hay = Mathf.Lerp(a.estrellas, b.estrellas, k) > .01f; if (estrellas.activeSelf != hay) estrellas.SetActive(hay); }
        public static void Seguir() { tr.position = cam.transform.position; }

        static Vector3 Dir(float az, float el) { return new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el)); }
        static Mesh Domo()
        {
            const int nx = 64, ny = 26; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const float el0 = -.1396263f;
            for (int j = -1; j <= ny; j++) for (int i = 0; i <= nx; i++) { float q = Mathf.Max(0, j) / (float)ny, el = j < 0 ? -1.55f : Mathf.Lerp(el0, Mathf.PI / 2, q); v.Add(Dir((i / (float)nx - .5f) * Mathf.PI * 2, el) * 100); uv.Add(new Vector2(i / (float)nx, Mathf.Clamp(q, .002f, .998f))); }
            for (int j = 0; j <= ny; j++) for (int i = 0; i < nx; i++) { int a = j * (nx + 1) + i, b = a + nx + 1; t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1); }
            var m = new Mesh { name = "domo" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000); return m;
        }
        static Mesh Puntos()
        {
            var r = new System.Random(12); System.Func<float> R = () => (float)r.NextDouble(); var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>(); Vector3 eje = new Vector3(.80f, .35f, -.25f).normalized;
            for (int n = 0; n < 1300; n++)
            {
                Vector3 d = new Vector3(R() * 2 - 1, R() * 2 - 1, R() * 2 - 1); if (n % 2 == 0) d -= eje * Vector3.Dot(d, eje) * (.75f + .25f * R()); d.Normalize(); if (d.y < 0) d = -d; if (d.sqrMagnitude < .5f) continue;
                float b = Mathf.Pow(R(), 5), tam = .10f + .34f * b; Vector3 x = Vector3.Cross(d, Vector3.up).normalized * tam, y = Vector3.Cross(x, d).normalized * tam; Color k = Color.Lerp(new Color(.70f, .82f, 1), new Color(1, .86f, .66f), R()) * (.45f + .75f * b + .2f * R()); k.a = R(); int i = v.Count;
                v.Add(d * 100 - x - y); v.Add(d * 100 + x - y); v.Add(d * 100 + x + y); v.Add(d * 100 - x + y); uv.Add(new Vector2(-1, -1)); uv.Add(new Vector2(1, -1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(-1, 1)); for (int q = 0; q < 4; q++) c.Add(k); t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            var m = new Mesh { name = "estrellas" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000); return m;
        }
        /// <summary>Ruido repetible de dos octavas en R y su pendiente en G y B, con mipmaps: no parpadea a lo lejos.</summary>
        static Texture2D Grano()
        {
            const int n = 256; var h = new float[n * n]; var r = new System.Random(77); int[] celdas = { 32, 96 }; float[] peso = { .6f, .4f };
            for (int o = 0; o < 2; o++)
            {
                int c = celdas[o]; var g = new float[c * c]; for (int i = 0; i < g.Length; i++) g[i] = (float)r.NextDouble();
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                    {
                        float u = x * c / (float)n, w = y * c / (float)n; int i = (int)u, j = (int)w; float fu = u - i, fw = w - j; fu = fu * fu * (3 - 2 * fu); fw = fw * fw * (3 - 2 * fw); int i1 = (i + 1) % c, j1 = (j + 1) % c;
                        h[y * n + x] += peso[o] * Mathf.Lerp(Mathf.Lerp(g[j * c + i], g[j * c + i1], fu), Mathf.Lerp(g[j1 * c + i], g[j1 * c + i1], fu), fw);
                    }
            }
            var px = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float a = h[y * n + x], dx = h[y * n + (x + 3) % n] - a, dz = h[(y + 3) % n * n + x] - a; px[y * n + x] = new Color32((byte)(255 * Mathf.Clamp01(a)), (byte)(255 * Mathf.Clamp01(.5f + dx)), (byte)(255 * Mathf.Clamp01(.5f + dz)), 255); }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "grano", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; t.SetPixels32(px); t.Apply(true, false); return t;
        }
    }
}
