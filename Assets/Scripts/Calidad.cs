using UnityEngine;

namespace Chatarra
{
    /// <summary>
    /// Dibuja el mundo a la resolución que el teléfono aguante y lo estira a la pantalla; los textos y botones quedan nítidos.
    /// En automático mide los cuadros por segundo en vuelo y sube o baja sola.
    /// </summary>
    public class Calidad
    {
        struct Nivel { public int alto, msaa; public Nivel(int a, int m) { alto = a; msaa = m; } }
        static readonly Nivel[] N = { new Nivel(360, 1), new Nivel(432, 1), new Nivel(540, 1), new Nivel(640, 1), new Nivel(720, 2), new Nivel(900, 2) };
        static readonly int[] Fijo = { -1, 0, 2, 4 }; public static readonly string[] Nombres = { "AUTOMÁTICA", "BAJA", "MEDIA", "ALTA" };
        readonly Camera cam, final; readonly Transform cuadro; readonly Material copia; RenderTexture rt; int nivel = 2, techo = 5, malas, buenas, lentas; float suma; int cuadros; float aspecto; public float fps;

        public Calidad(Transform padre, Camera c)
        {
            cam = c; var g = new GameObject("CamaraFinal"); g.transform.SetParent(padre, false); g.transform.position = new Vector3(0, -500, 0); final = g.AddComponent<Camera>(); final.orthographic = true; final.orthographicSize = 1; final.nearClipPlane = .1f; final.farClipPlane = 3; final.cullingMask = 1 << 5; final.clearFlags = CameraClearFlags.SolidColor; final.backgroundColor = Color.black; final.depth = 10; final.allowMSAA = final.allowHDR = false; cam.cullingMask &= ~(1 << 5);
            copia = Recursos.I.copia; var q = new GameObject("imagen") { layer = 5 }; cuadro = q.transform; cuadro.SetParent(g.transform, false); cuadro.localPosition = new Vector3(0, 0, 1);
            var m = new Mesh { name = "imagen" }; m.vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) }; m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }; m.triangles = new[] { 0, 2, 1, 0, 3, 2 }; q.AddComponent<MeshFilter>().sharedMesh = m; Juego.Pintar(q, copia);
            cam.allowHDR = false; nivel = Mathf.Clamp(PlayerPrefs.GetInt("nivelCalidad", 2), 0, N.Length - 1); Aplicar();
        }
        public Camera Final { get { return final; } }
        public string Texto { get { return rt == null ? "" : rt.height + "p"; } }
        public void Aplicar()
        {
            int modo = Juego.I.op.calidad; if (modo > 0) nivel = Fijo[modo]; Nivel n = N[nivel]; float a = Pantalla.W / Mathf.Max(1, Pantalla.H); if (a < 1) a = 1 / a; int alto = Mathf.Min(n.alto, (int)Pantalla.H), ancho = Mathf.RoundToInt(alto * a) & ~1; aspecto = a;
            if (rt == null || rt.height != alto || rt.width != ancho || rt.antiAliasing != n.msaa)
            {
                var vieja = rt; rt = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = n.msaa, filterMode = FilterMode.Bilinear, name = "juego" }; rt.Create(); cam.targetTexture = rt; copia.mainTexture = rt; if (vieja != null) { vieja.Release(); if (Application.isPlaying) Object.Destroy(vieja); else Object.DestroyImmediate(vieja); }
            }
            cam.ResetAspect(); suma = 0; cuadros = 0;
        }
        public void Cambio() { techo = N.Length - 1; malas = buenas = lentas = 0; Application.targetFrameRate = 60; if (Juego.I.op.calidad == 0) nivel = 2; Aplicar(); }
        public void Tick(float real, bool volando)
        {
            float a = Pantalla.W / Mathf.Max(1, Pantalla.H); if (a > 1 && Mathf.Abs(a - aspecto) > .01f) Aplicar(); cuadro.localScale = new Vector3(final.aspect, 1, 1);
            if (real > .4f) return; suma += real; cuadros++; if (suma < 1) return; fps = cuadros / suma; suma = 0; cuadros = 0; if (!volando || Juego.I.op.calidad != 0) return;
            float meta = Application.targetFrameRate;
            if (fps < meta * .85f) { malas++; buenas = 0; } else { malas = 0; if (fps > meta * .95f) buenas++; else buenas = 0; }
            if (malas >= 2)
            {
                malas = 0; if (nivel > 0) { techo = nivel - 1; nivel = Mathf.Max(0, nivel - (fps < meta * .55f ? 2 : 1)); Guardar(); }
                else if (meta > 30 && ++lentas >= 2) Application.targetFrameRate = 30; // 30 parejos se sienten mejor que 40 a tirones
            }
            else if (buenas >= 8 && nivel < techo && meta > 30) { buenas = 0; nivel++; Guardar(); }
        }
        void Guardar() { PlayerPrefs.SetInt("nivelCalidad", nivel); Aplicar(); }
    }
}
