using System.Collections.Generic;
using UnityEngine;

namespace Cromacorre
{
    /// <summary>Íconos de la interfaz dibujados por código con funciones de distancia (sin archivos de imagen).</summary>
    public static class Iconos
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        const int T = 128;

        delegate float Distancia(Vector2 p);   // < 0 dentro

        static Sprite Hacer(string clave, Distancia sdf, int bordeSlice = 0)
        {
            if (cache.TryGetValue(clave, out var s)) return s;
            var tex = new Texture2D(T, T, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    var p = new Vector2((x + 0.5f) / T * 2f - 1f, (y + 0.5f) / T * 2f - 1f);
                    float d = sdf(p);
                    float a = Mathf.Clamp01(0.5f - d * T * 0.5f);
                    px[y * T + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var borde = new Vector4(bordeSlice, bordeSlice, bordeSlice, bordeSlice);
            s = Sprite.Create(tex, new Rect(0, 0, T, T), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, borde);
            cache[clave] = s;
            return s;
        }

        public static Sprite Circulo => Hacer("circulo", p => p.magnitude - 0.92f);

        /// <summary>Rectángulo redondeado de 9 partes para botones y paneles.</summary>
        public static Sprite Panel => Hacer("panel", p =>
        {
            var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - new Vector2(0.55f, 0.55f);
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - 0.4f;
        }, 48);

        public static Sprite Estrella => Hacer("estrella", p =>
        {
            // estrella de 5 puntas por coordenadas polares
            float a = Mathf.Atan2(p.x, p.y);
            float r = p.magnitude;
            float sector = Mathf.PI * 2f / 5f;
            float m = Mathf.Repeat(a + sector * 0.5f, sector) - sector * 0.5f;
            float radio = Mathf.Lerp(0.42f, 0.95f, Mathf.Pow(Mathf.Cos(m * 2.5f), 4f));
            return (r - radio) * 0.8f;
        });

        public static Sprite Corazon => Hacer("corazon", p =>
        {
            p = new Vector2(Mathf.Abs(p.x), p.y + 0.25f);
            p *= 1.15f;
            if (p.x + p.y > 1f)
                return (p - new Vector2(0.25f, 0.75f)).magnitude - Mathf.Sqrt(2f) / 4f;
            float d1 = (p - new Vector2(0f, 1f)).sqrMagnitude;
            float t = Mathf.Max(p.x + p.y, 0f) * 0.5f;
            float d2 = (p - new Vector2(t, t)).sqrMagnitude;
            return Mathf.Sqrt(Mathf.Min(d1, d2)) * Mathf.Sign(p.x - p.y);
        });

        public static Sprite Candado => Hacer("candado", p =>
        {
            var cuerpo = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y + 0.3f)) - new Vector2(0.62f, 0.45f);
            float dc = new Vector2(Mathf.Max(cuerpo.x, 0), Mathf.Max(cuerpo.y, 0)).magnitude + Mathf.Min(Mathf.Max(cuerpo.x, cuerpo.y), 0f) - 0.08f;
            var q = p - new Vector2(0f, 0.25f);
            float arco = Mathf.Abs(q.magnitude - 0.38f) - 0.11f;
            if (q.y < 0) arco = Mathf.Max(arco, -q.y);
            return Mathf.Min(dc, arco);
        });

        public static Sprite Medalla => Hacer("medalla", p =>
        {
            float disco = (p - new Vector2(0, -0.2f)).magnitude - 0.62f;
            var cinta = new Vector2(Mathf.Abs(p.x) - 0.22f, Mathf.Abs(p.y - 0.62f) - 0.32f);
            float dc = Mathf.Max(cinta.x, cinta.y);
            return Mathf.Min(disco, dc);
        });
    }
}
