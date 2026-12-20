using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Iconos en miniatura para el minimapa y el mapa grande, dibujados por código (sin imágenes):
    /// un círculo de color con un símbolo blanco. Hospital = cruz, policía = escudo, bomberos = llama, etc.
    /// </summary>
    public static class Iconos
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        const int N = 48;

        delegate bool Forma(float x, float y);   // x, y en -1..1 (y hacia arriba)

        public static Texture2D De(string clave)
        {
            if (cache.TryGetValue(clave, out var t)) return t;
            Color fondo; Forma f;
            switch (clave)
            {
                case "hospital": fondo = Color.white; f = Cruz; t = Crear(fondo, f, new Color(.9f, .1f, .12f)); break;
                case "farmacia": t = Crear(new Color(.1f, .65f, .3f), Cruz, Color.white); break;
                case "policia": t = Crear(new Color(.12f, .25f, .7f), Escudo, Color.white); break;
                case "bomberos": t = Crear(new Color(.85f, .18f, .1f), Llama, new Color(1f, .9f, .3f)); break;
                case "escuela": t = Crear(new Color(.95f, .7f, .1f), Birrete, new Color(.15f, .12f, .1f)); break;
                case "casa": t = Crear(new Color(1f, .85f, .2f), Casa, new Color(.25f, .15f, .05f)); break;
                case "agua": t = Crear(new Color(.2f, .55f, 1f), Gota, Color.white); break;
                case "tienda_ropa": t = Crear(new Color(1f, .4f, .8f), Camisa, Color.white); break;
                case "tienda_bicis": t = Crear(new Color(.2f, .8f, .45f), Bici, Color.white); break;
                case "tienda_accesorios": t = Crear(new Color(1f, .6f, .15f), Bolsa, Color.white); break;
                case "mercado": t = Crear(new Color(.25f, .75f, .95f), Carrito, Color.white); break;
                case "restaurante": t = Crear(new Color(.9f, .3f, .25f), Cubiertos, Color.white); break;
                case "skatepark": t = Crear(new Color(.55f, .3f, .85f), Rampa, Color.white); break;
                case "parque": t = Crear(new Color(.25f, .6f, .25f), Arbol, Color.white); break;
                case "estacion": t = Crear(new Color(.35f, .35f, .4f), Tren, Color.white); break;
                case "entrega": t = Crear(new Color(.2f, .85f, .35f), Paquete, Color.white); break;
                case "recoger": t = Crear(new Color(1f, .55f, .1f), Bolsa, Color.white); break;
                case "mision": t = Crear(new Color(1f, .8f, .1f), Estrella, new Color(.35f, .2f, 0f)); break;
                case "desafio": t = Crear(new Color(.7f, .3f, 1f), Bandera, Color.white); break;
                case "checkpoint": t = Crear(new Color(.3f, .65f, 1f), Bandera, Color.white); break;
                case "destino": t = Crear(new Color(.1f, .85f, 1f), Pin, Color.white); break;
                case "peligro": t = Crear(new Color(.95f, .15f, .15f), Exclamacion, Color.white); break;
                default: t = Crear(new Color(.6f, .6f, .6f), (x, y) => false, Color.white); break;
            }
            cache[clave] = t;
            return t;
        }

        /// <summary>Clave de icono para un lugar del mapa (o null si no lleva icono).</summary>
        public static string DeLugar(string tipo)
        {
            switch (tipo)
            {
                case "hospital": case "farmacia": case "policia": case "bomberos": case "escuela": case "casa": case "agua":
                case "tienda_ropa": case "tienda_bicis": case "tienda_accesorios": case "mercado": case "restaurante":
                case "skatepark": case "parque": case "estacion":
                    return tipo;
            }
            return null;
        }

        public static string Nombre(string tipo)
        {
            switch (tipo)
            {
                case "hospital": return "Hospital";
                case "farmacia": return "Farmacia";
                case "policia": return "Policía";
                case "bomberos": return "Bomberos";
                case "escuela": return "Escuela";
                case "casa": return "Tu casa";
                case "agua": return "Estación de agua";
                case "tienda_ropa": return "Tienda de ropa";
                case "tienda_bicis": return "Tienda de bicis";
                case "tienda_accesorios": return "Accesorios";
                case "mercado": return "Mercado";
                case "restaurante": return "Restaurante";
                case "skatepark": return "Skatepark";
                case "parque": return "Parque";
                case "estacion": return "Estación de tren";
            }
            return tipo;
        }

        static Texture2D Crear(Color fondo, Forma forma, Color simbolo)
        {
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[N * N];
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    // 2x2 muestras para bordes suaves
                    float a = 0, s = 0, borde = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float x = ((i + .25f + sx * .5f) / N) * 2f - 1f, y = ((j + .25f + sy * .5f) / N) * 2f - 1f;
                            float r = Mathf.Sqrt(x * x + y * y);
                            if (r <= .96f) a += .25f;
                            if (r > .82f && r <= .96f) borde += .25f;
                            if (r <= .8f && forma(x / .62f, y / .62f)) s += .25f;
                        }
                    Color c = Color.Lerp(fondo, simbolo, s);
                    c = Color.Lerp(c, Color.white, borde * .9f);
                    c.a = a;
                    px[j * N + i] = c;
                }
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }

        // ---------- símbolos (x, y en -1..1)
        static bool Caja(float x, float y, float x0, float y0, float x1, float y1) => x >= x0 && x <= x1 && y >= y0 && y <= y1;
        static bool Circulo(float x, float y, float cx, float cy, float r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
        static bool Anillo(float x, float y, float cx, float cy, float r, float g) { float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); return d <= r && d >= r - g; }
        static bool Tri(float x, float y, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (x - b.x) * (a.y - b.y) - (a.x - b.x) * (y - b.y);
            float d2 = (x - c.x) * (b.y - c.y) - (b.x - c.x) * (y - c.y);
            float d3 = (x - a.x) * (c.y - a.y) - (c.x - a.x) * (y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        static bool Cruz(float x, float y) => Caja(x, y, -.28f, -.9f, .28f, .9f) || Caja(x, y, -.9f, -.28f, .9f, .28f);
        static bool Escudo(float x, float y)
        {
            bool cuerpo = y <= .75f && y >= -.95f && Mathf.Abs(x) <= .8f * (y > -.1f ? 1f : Mathf.Clamp01((y + .95f) / .85f));
            bool estrella = Estrella(x / .5f, (y - .05f) / .5f);
            return cuerpo && !estrella;
        }
        static bool Llama(float x, float y) => Circulo(x, y, 0, -.35f, .55f) || Tri(x, y, new Vector2(-.52f, -.25f), new Vector2(.52f, -.25f), new Vector2(.1f, .95f)) || Tri(x, y, new Vector2(-.55f, -.3f), new Vector2(-.05f, -.2f), new Vector2(-.5f, .45f));
        static bool Birrete(float x, float y) => Tri(x, y, new Vector2(-.95f, .2f), new Vector2(.95f, .2f), new Vector2(0, .7f)) || Tri(x, y, new Vector2(-.95f, .2f), new Vector2(.95f, .2f), new Vector2(0, -.25f)) || Caja(x, y, -.5f, -.55f, .5f, 0f) || Caja(x, y, .72f, -.5f, .82f, .2f);
        static bool Casa(float x, float y) => Tri(x, y, new Vector2(-.95f, .05f), new Vector2(.95f, .05f), new Vector2(0, .9f)) || (Caja(x, y, -.65f, -.85f, .65f, .1f) && !Caja(x, y, -.2f, -.85f, .2f, -.25f));
        static bool Gota(float x, float y) => Circulo(x, y, 0, -.3f, .6f) || Tri(x, y, new Vector2(-.55f, -.1f), new Vector2(.55f, -.1f), new Vector2(0, .95f));
        static bool Camisa(float x, float y) => Caja(x, y, -.5f, -.9f, .5f, .55f) || Tri(x, y, new Vector2(-.5f, .55f), new Vector2(-.95f, .15f), new Vector2(-.5f, .05f)) || Tri(x, y, new Vector2(.5f, .55f), new Vector2(.95f, .15f), new Vector2(.5f, .05f)) || Caja(x, y, -.5f, .4f, .5f, .7f) && !Circulo(x, y, 0, .75f, .25f);
        static bool Bici(float x, float y) => Anillo(x, y, -.55f, -.35f, .4f, .14f) || Anillo(x, y, .55f, -.35f, .4f, .14f) || Linea(x, y, -.55f, -.35f, -.05f, .3f, .08f) || Linea(x, y, -.05f, .3f, .55f, -.35f, .08f) || Linea(x, y, -.55f, -.35f, .1f, -.35f, .08f) || Linea(x, y, .1f, -.35f, .4f, .45f, .08f) || Caja(x, y, .25f, .4f, .65f, .52f);
        static bool Bolsa(float x, float y) => Caja(x, y, -.7f, -.9f, .7f, .35f) || Anillo(x, y, 0, .35f, .45f, .13f) && y > .35f;
        static bool Carrito(float x, float y) => Tri(x, y, new Vector2(-.85f, .55f), new Vector2(.85f, .55f), new Vector2(.6f, -.35f)) && Tri(x, y, new Vector2(-.85f, .55f), new Vector2(.6f, -.35f), new Vector2(-.55f, -.35f)) || Circulo(x, y, -.4f, -.7f, .17f) || Circulo(x, y, .4f, -.7f, .17f) || Linea(x, y, -.95f, .8f, -.8f, .5f, .08f);
        static bool Cubiertos(float x, float y) => Caja(x, y, -.55f, -.95f, -.38f, .2f) || (Caja(x, y, -.8f, .1f, -.13f, .9f) && !(Caja(x, y, -.62f, .35f, -.55f, .9f) || Caja(x, y, -.38f, .35f, -.31f, .9f))) || Caja(x, y, .3f, -.95f, .5f, .9f) || Circulo(x, y, .45f, .45f, .3f) && x > .3f;
        static bool Rampa(float x, float y) => Tri(x, y, new Vector2(-.9f, -.6f), new Vector2(.9f, -.6f), new Vector2(.9f, .6f)) || Caja(x, y, -.95f, -.8f, .95f, -.6f);
        static bool Arbol(float x, float y) => Circulo(x, y, 0, .25f, .6f) || Caja(x, y, -.12f, -.9f, .12f, -.2f);
        static bool Tren(float x, float y) => (Caja(x, y, -.6f, -.55f, .6f, .85f) && !Caja(x, y, -.4f, .25f, .4f, .65f)) || Circulo(x, y, -.35f, -.75f, .15f) || Circulo(x, y, .35f, -.75f, .15f);
        static bool Paquete(float x, float y) => (Caja(x, y, -.75f, -.75f, .75f, .65f) && !Caja(x, y, -.08f, -.75f, .08f, .65f)) || Caja(x, y, -.85f, .45f, .85f, .7f);
        static bool Bandera(float x, float y) => Caja(x, y, -.7f, -.95f, -.55f, .9f) || Tri(x, y, new Vector2(-.55f, .9f), new Vector2(-.55f, .1f), new Vector2(.85f, .5f));
        static bool Pin(float x, float y) => Anillo(x, y, 0, .25f, .6f, .25f) || Tri(x, y, new Vector2(-.5f, -.05f), new Vector2(.5f, -.05f), new Vector2(0, -.95f));
        static bool Exclamacion(float x, float y) => Caja(x, y, -.15f, -.25f, .15f, .9f) || Circulo(x, y, 0, -.7f, .18f);
        static bool Estrella(float x, float y)
        {
            float a = Mathf.Atan2(y, x) + Mathf.PI / 2f;
            float r = Mathf.Sqrt(x * x + y * y);
            float k = Mathf.Repeat(a, Mathf.PI * 2f / 5f) / (Mathf.PI * 2f / 5f);
            float borde = Mathf.Lerp(1f, .42f, Mathf.Abs(k - .5f) * 2f);
            borde = Mathf.Lerp(.42f, 1f, 1f - Mathf.Abs(k - .5f) * 2f) ;
            return r <= Mathf.Lerp(.42f, .95f, Mathf.Pow(1f - Mathf.Abs(k - .5f) * 2f, 1.3f));
        }
        static bool Linea(float x, float y, float x0, float y0, float x1, float y1, float g)
        {
            Vector2 p = new Vector2(x, y), a = new Vector2(x0, y0), b = new Vector2(x1, y1);
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude <= g;
        }
    }
}
