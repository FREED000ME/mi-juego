using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Chatarra
{
    /// <summary>Miras, avisos en el vidrio, radio y menús. Todo se mide en dp y se dibuja por código.</summary>
    public class Interfaz
    {
        public readonly Canvas canvas; readonly RectTransform raiz; readonly Font letra; readonly Camera cam;
        static readonly Color Crema = new Color(1, .95f, .84f), Tinta = new Color(.10f, .07f, .05f), Oxido = new Color(.80f, .36f, .14f), Turq = new Color(.25f, .66f, .63f);
        readonly Dictionary<Estado, GameObject> paneles = new Dictionary<Estado, GameObject>(); readonly GameObject hud;

        // mira
        readonly Image mira, miraAro; readonly Sprite[] miras; readonly Text nombreArma, tiempoArma; float pop, nombreT; Color colMira = Color.white;
        // avisos
        readonly Text aviso, radioQuien, radioTexto, titulo, subtitulo, datos, estadoCasco; readonly GameObject radioCaja, jefeCaja; readonly Image jefeBarra, velo, gotas, hollin, rojo, gasPerilla, gasBarra, bEscudo, bEspecial, bFuego, bArma, iconoArma, flecha, cargaImg;
        float avisoT, tituloT, radioT, radioEspera, veloT; string radioFull = ""; int letras;
        readonly Queue<string[]> cola = new Queue<string[]>();
        readonly List<Image> aros = new List<Image>(); int arosUsados; readonly List<Image> grietas = new List<Image>(); int sigGrieta;
        readonly Sprite disco, anillo, barra; Text tituloFin, textoFin, textoBanco; readonly Dictionary<string, Text> ajustes = new Dictionary<string, Text>(); Estado volver;

        public Interfaz(Transform padre, Camera c)
        {
            cam = c; letra = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var g = new GameObject("Interfaz"); g.transform.SetParent(padre, false); canvas = g.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; g.AddComponent<GraphicRaycaster>(); raiz = g.GetComponent<RectTransform>();
            disco = Forma(64, p => p.magnitude < .94f ? 1 : 0, 0); anillo = Forma(128, p => Mathf.Abs(p.magnitude - .88f) < .07f ? 1 : 0, 0); barra = Forma(8, p => 1, 0);
            miras = new Sprite[Armas.D.Length]; for (int i = 0; i < miras.Length; i++) { int k = i; miras[i] = Forma(192, p => Mira(k, p) < 0 ? 1 : 0, .045f, p => Mira(k, p)); }
            var h = new GameObject("HUD", typeof(RectTransform)); h.transform.SetParent(raiz, false); Llenar(h.GetComponent<RectTransform>()); hud = h; var t = h.transform;
            // lo que se mueve en cada cuadro vive en su propio lienzo: así no se rehacen los botones ni los textos
            var hm = new GameObject("Movil", typeof(RectTransform)); hm.transform.SetParent(t, false); Llenar(hm.GetComponent<RectTransform>()); hm.AddComponent<Canvas>(); var mo = hm.transform;

            gotas = Img(t, Gotas(), new Color(1, 1, 1, 0)); Llenar(gotas.rectTransform);
            hollin = Img(t, Hollin(), new Color(1, 1, 1, 0)); Llenar(hollin.rectTransform); rojo = Img(t, Vineta(), new Color(1, .12f, .05f, 0)); Llenar(rojo.rectTransform);
            for (int i = 0; i < 6; i++) { var q = Img(t, Grieta(i), new Color(1, 1, 1, .85f)); q.gameObject.SetActive(false); grietas.Add(q); }
            for (int i = 0; i < 6; i++) { var q = Img(mo, anillo, Color.red); q.gameObject.SetActive(false); aros.Add(q); }
            cargaImg = Img(mo, anillo, new Color(1, .6f, .2f, 0)); miraAro = Img(mo, anillo, new Color(1, 1, 1, 0)); mira = Img(mo, miras[0], Color.white);
            nombreArma = Txt(mo, "", 17, TextAnchor.MiddleCenter, Crema, true); tiempoArma = Txt(mo, "", 13, TextAnchor.MiddleCenter, Crema, true);
            flecha = Img(mo, Forma(64, p => p.x > -.5f && p.x < .6f && Mathf.Abs(p.y) < (.6f - p.x) * .75f ? 1 : 0, 0), new Color(1, .2f, .1f, 0));

            gasBarra = Img(t, barra, new Color(.10f, .07f, .05f, .45f)); gasPerilla = Img(mo, disco, Oxido); hm.transform.SetAsLastSibling();
            bEscudo = Boton(t, "ESCUDO"); bEspecial = Boton(t, "TOS"); bFuego = Boton(t, "FUEGO"); bArma = Boton(t, ""); iconoArma = Img(bArma.transform, miras[0], Color.white); Boton(t, "II").name = "bPausa"; Boton(t, "+").name = "bCentrar";
            aviso = Txt(t, "", 20, TextAnchor.MiddleCenter, Crema, true); titulo = Txt(t, "", 34, TextAnchor.MiddleCenter, Crema, true); subtitulo = Txt(t, "", 15, TextAnchor.MiddleCenter, Crema, true);
            datos = Txt(t, "", 14, TextAnchor.UpperLeft, Crema, true); estadoCasco = Txt(t, "", 14, TextAnchor.UpperRight, Crema, true);
            var caja = Img(t, barra, new Color(.10f, .07f, .05f, .62f)); radioCaja = caja.gameObject; radioQuien = Txt(caja.transform, "", 12, TextAnchor.UpperLeft, new Color(1, .72f, .35f), false); radioTexto = Txt(caja.transform, "", 14, TextAnchor.UpperLeft, Crema, false); radioCaja.SetActive(false);
            var jc = Img(t, barra, new Color(.10f, .07f, .05f, .6f)); jefeCaja = jc.gameObject; jefeBarra = Img(jc.transform, barra, new Color(.95f, .30f, .16f)); jefeCaja.SetActive(false);
            velo = Img(raiz, barra, new Color(0, 0, 0, 0)); Llenar(velo.rectTransform);
            Menus(); Acomodar();
            if (Object.FindFirstObjectByType<EventSystem>() == null) { var es = new GameObject("Eventos"); es.transform.SetParent(padre, false); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>(); }
        }

        // ================================================================ miras: una forma y un color por arma
        static float Seg(Vector2 p, Vector2 a, Vector2 b, float r) { Vector2 ab = b - a; float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude); return (p - a - ab * k).magnitude - r; }
        static Vector2 Pol(float gr, float r) { return new Vector2(Mathf.Cos(gr * Mathf.Deg2Rad), Mathf.Sin(gr * Mathf.Deg2Rad)) * r; }
        /// <summary>Distancia al trazo (negativa adentro). p va de -1 a 1.</summary>
        static float Mira(int arma, Vector2 p)
        {
            float d = 9, an = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, r = p.magnitude; if (an < 0) an += 360;
            switch (arma)
            {
                case 0: // Tubos: cruz torcida hecha a mano, con tuerca al centro
                    d = Mathf.Min(Seg(p, Pol(8, .34f), Pol(3, .86f), .045f), Seg(p, Pol(97, .30f), Pol(90, .80f), .045f)); d = Mathf.Min(d, Seg(p, Pol(183, .34f), Pol(178, .88f), .045f)); d = Mathf.Min(d, Seg(p, Pol(264, .32f), Pol(272, .78f), .045f));
                    for (int i = 0; i < 6; i++) d = Mathf.Min(d, Seg(p, Pol(i * 60 + 10, .15f), Pol(i * 60 + 70, .15f), .03f)); break;
                case 1: // Olla: aro ancho punteado, como una tapa, y tres gotas de metralla
                    d = Mathf.Abs(r - .82f) - .055f; if (Mathf.Repeat(an, 45) > 28) d = Mathf.Max(d, .06f); for (int i = 0; i < 3; i++) d = Mathf.Min(d, (p - Pol(90 + i * 120, .30f)).magnitude - .085f); break;
                case 2: // Navaja: dos puntas de flecha que cortan hacia un punto fino
                    foreach (float s in new[] { -1f, 1f }) { d = Mathf.Min(d, Seg(p, new Vector2(s * .84f, .42f), new Vector2(s * .32f, 0), .05f)); d = Mathf.Min(d, Seg(p, new Vector2(s * .84f, -.42f), new Vector2(s * .32f, 0), .05f)); } d = Mathf.Min(d, r - .06f); break;
                case 3: // Avispas: rombo abierto con aguijón
                    for (int i = 0; i < 4; i++) { Vector2 a = Pol(i * 90, .82f), b = Pol(i * 90 + 90, .82f); d = Mathf.Min(d, Seg(p, a, Vector2.Lerp(a, b, .34f), .05f)); d = Mathf.Min(d, Seg(p, b, Vector2.Lerp(b, a, .34f), .05f)); }
                    d = Mathf.Min(d, Seg(p, new Vector2(0, .16f), new Vector2(0, -.22f), .05f)); d = Mathf.Min(d, Seg(p, new Vector2(-.14f, .04f), new Vector2(.14f, .04f), .04f)); break;
                case 4: // Bobina: hexágono con un rayo adentro
                    for (int i = 0; i < 6; i++) d = Mathf.Min(d, Seg(p, Pol(i * 60 + 30, .84f), Pol(i * 60 + 90, .84f), .04f));
                    d = Mathf.Min(d, Seg(p, new Vector2(.14f, .42f), new Vector2(-.13f, .02f), .05f)); d = Mathf.Min(d, Seg(p, new Vector2(-.13f, .02f), new Vector2(.13f, .02f), .05f)); d = Mathf.Min(d, Seg(p, new Vector2(.13f, .02f), new Vector2(-.14f, -.42f), .05f)); break;
                case 5: // Arpón: cable que baja y termina en gancho
                    d = Seg(p, new Vector2(0, .88f), new Vector2(0, -.10f), .05f); for (int i = 0; i < 9; i++) d = Mathf.Min(d, Seg(p, new Vector2(-.30f, -.10f) + Pol(i * -22.5f, .30f), new Vector2(-.30f, -.10f) + Pol((i + 1) * -22.5f, .30f), .05f));
                    d = Mathf.Min(d, Seg(p, new Vector2(-.60f, -.06f), new Vector2(-.42f, -.20f), .05f)); d = Mathf.Min(d, Seg(p, new Vector2(-.22f, .60f), new Vector2(.22f, .60f), .04f)); break;
                case 8: // Riel de Trueno: un relámpago en zigzag entre dos rieles
                    d = Mathf.Min(Seg(p, new Vector2(-.62f, -.62f), new Vector2(-.62f, .62f), .04f), Seg(p, new Vector2(.62f, -.62f), new Vector2(.62f, .62f), .04f));
                    d = Mathf.Min(d, Seg(p, new Vector2(.14f, .62f), new Vector2(-.14f, .06f), .05f)); d = Mathf.Min(d, Seg(p, new Vector2(-.14f, .06f), new Vector2(.16f, -.02f), .05f)); d = Mathf.Min(d, Seg(p, new Vector2(.16f, -.02f), new Vector2(-.1f, -.62f), .05f)); break;
                case 7: // Misiles Cerrojo: corchetes de blanco con cuatro rombos en las esquinas
                    d = 9; for (int i = 0; i < 4; i++) { Vector2 ee = new Vector2(i % 2 == 0 ? -1 : 1, i < 2 ? 1 : -1); Vector2 cq = ee * .52f;
                        d = Mathf.Min(d, Seg(p, cq, cq - new Vector2(ee.x * .26f, 0), .045f)); d = Mathf.Min(d, Seg(p, cq, cq - new Vector2(0, ee.y * .26f), .045f));
                        Vector2 rr = p - ee * .8f; d = Mathf.Min(d, (Mathf.Abs(rr.x) + Mathf.Abs(rr.y)) * .7f - .07f); }
                    d = Mathf.Min(d, Mathf.Abs(p.magnitude - .16f) - .035f); break;
                case 6: // Escupe Semillas: una semilla abierta con su brote y tres puntos que rebotan
                    { Vector2 q = new Vector2(p.x / .46f, (p.y + .08f) / .66f); d = Mathf.Abs(q.magnitude - 1) * .46f - .045f;
                      d = Mathf.Min(d, Seg(p, new Vector2(0, .58f), new Vector2(0, .86f), .04f)); d = Mathf.Min(d, Seg(p, new Vector2(0, .74f), new Vector2(-.22f, .88f), .045f)); d = Mathf.Min(d, Seg(p, new Vector2(0, .70f), new Vector2(.2f, .80f), .045f));
                      for (int i = 0; i < 3; i++) d = Mathf.Min(d, (p - Pol(200 + i * 70, .82f)).magnitude - .06f); d = Mathf.Min(d, p.magnitude - .07f); }
                    break;
            }
            return d;
        }
        delegate float Campo(Vector2 p);
        static Sprite Forma(int n, Campo lleno, float borde, Campo dist = null)
        {
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float a = 0, negro = 0;
                    for (int s = 0; s < 4; s++)
                    {
                        Vector2 p = new Vector2((x + .25f + .5f * (s % 2)) / n * 2 - 1, (y + .25f + .5f * (s / 2)) / n * 2 - 1);
                        if (dist != null) { float d = dist(p); if (d < 0) a += .25f; else if (d < borde) negro += .25f; } else a += lleno(p) * .25f;
                    }
                    float t = Mathf.Min(1, a + negro * .75f); byte v = (byte)(255 * (t > 0 ? a / t : 1)); px[y * n + x] = new Color32(v, v, v, (byte)(255 * t));
                }
            return Hoja(px, n);
        }
        static Sprite Hoja(Color32[] px, int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t.SetPixels32(px); t.Apply(false, false);
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
        }
        static Sprite Hollin()
        {
            const int n = 128; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n, b = Mathf.PerlinNoise(u * 6, v * 4) * .65f + Mathf.PerlinNoise(u * 19 + 4, v * 15) * .35f, e = Mathf.Max(Mathf.Abs(u - .5f), Mathf.Abs(v - .5f)) * 2;
                    px[y * n + x] = new Color32(24, 18, 14, (byte)(255 * Mathf.Clamp01((b - .32f) * 1.5f * (.35f + e * .9f))));
                }
            return Hoja(px, n);
        }
        static Sprite Gotas()
        {
            const int n = 256; var px = new Color32[n * n]; var r = new System.Random(4); for (int i = 0; i < px.Length; i++) px[i] = new Color32(220, 240, 245, 0);
            for (int g = 0; g < 90; g++)
            {
                float cx = (float)r.NextDouble() * n, cy = (float)r.NextDouble() * n, ra = 2 + (float)r.NextDouble() * (float)r.NextDouble() * 11;
                for (int y = (int)(cy - ra); y <= cy + ra * 1.6f; y++) for (int x = (int)(cx - ra * .5f); x <= cx + ra * .5f; x++)
                    { if (x < 0 || y < 0 || x >= n || y >= n) continue; float u = (x - cx) / (ra * .5f), v = y < cy ? (y - cy) / ra : (y - cy) / (ra * 1.6f), q = u * u + v * v; if (q > 1) continue; float luzG = Mathf.Clamp01(.5f - v * .6f - u * .3f); byte c = (byte)(130 + 125 * luzG); px[y * n + x] = new Color32(c, (byte)Mathf.Min(255, c + 12), (byte)Mathf.Min(255, c + 18), (byte)(255 * (.25f + .6f * q * q))); }
            }
            return Hoja(px, n);
        }
        static Sprite Vineta()
        {
            const int n = 64; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float e = Mathf.Max(Mathf.Abs(x / (float)n - .5f), Mathf.Abs(y / (float)n - .5f)) * 2; px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Pow(e, 4))); }
            return Hoja(px, n);
        }
        static Sprite Grieta(int semilla)
        {
            const int n = 256; var r = new System.Random(semilla * 31 + 7); var px = new Color32[n * n]; for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 250, 240, 0);
            System.Action<Vector2, Vector2, float> linea = (a, b, al) =>
            {
                int pasos = (int)(a - b).magnitude + 1;
                for (int i = 0; i <= pasos; i++) { Vector2 p = Vector2.Lerp(a, b, i / (float)pasos); for (int k = 0; k < 2; k++) { int x = (int)p.x + k, y = (int)p.y; if (x < 0 || y < 0 || x >= n || y >= n) continue; int q = y * n + x; px[q] = k == 0 ? new Color32(255, 250, 240, (byte)Mathf.Max(px[q].a, 255 * al)) : new Color32(30, 22, 18, (byte)Mathf.Max(px[q].a, 130 * al)); } }
            };
            int ramas = 9 + r.Next(5); var puntos = new List<Vector2>[ramas];
            for (int i = 0; i < ramas; i++)
            {
                float an = (i + (float)r.NextDouble() * .7f) * Mathf.PI * 2 / ramas, largo = 60 + r.Next(66); Vector2 a = new Vector2(n / 2, n / 2); puntos[i] = new List<Vector2> { a }; const int seg = 5;
                for (int s = 1; s <= seg; s++) { an += ((float)r.NextDouble() - .5f) * .5f; Vector2 b = a + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * largo / seg; linea(a, b, 1.15f - s * .18f); a = b; puntos[i].Add(b); }
            }
            for (int s = 1; s < 4; s++) for (int i = 0; i < ramas; i++) if (r.NextDouble() < .6) linea(puntos[i][s], puntos[(i + 1) % ramas][s], .5f);
            return Hoja(px, n);
        }

        // ================================================================ piezas
        static void Llenar(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        static Image Img(Transform p, Sprite s, Color c) { var g = new GameObject("img", typeof(RectTransform)); g.transform.SetParent(p, false); var i = g.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false; return i; }
        Text Txt(Transform p, string s, int tam, TextAnchor al, Color c, bool sombra)
        {
            var g = new GameObject("txt", typeof(RectTransform)); g.transform.SetParent(p, false); var t = g.AddComponent<Text>(); t.font = letra; t.fontSize = tam; t.fontStyle = FontStyle.Bold; t.alignment = al; t.color = c; t.text = s; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (sombra) { var o = g.AddComponent<Outline>(); o.effectColor = new Color(.10f, .06f, .04f, .85f); o.effectDistance = new Vector2(1.1f, -1.1f); }
            return t;
        }
        Image Boton(Transform p, string s) { var i = Img(p, disco, new Color(.10f, .07f, .05f, .42f)); var a = Img(i.transform, anillo, new Color(1, .95f, .84f, .75f)); Llenar(a.rectTransform); if (s != "") { var t = Txt(i.transform, s, s.Length > 5 ? 11 : 13, TextAnchor.MiddleCenter, Crema, false); Llenar(t.rectTransform); t.horizontalOverflow = HorizontalWrapMode.Overflow; } return i; }
        /// <summary>Coloca en dp desde la esquina inferior izquierda de la pantalla.</summary>
        static void Pon(Graphic g, float x, float y, float w, float h) { var r = g.rectTransform; r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); }
        static void Pon(Graphic g, Vector3 b) { Pon(g, b.x, b.y, b.z * 2, b.z * 2); }
        float An { get { return Pantalla.W / Pantalla.U; } }
        float Al { get { return Pantalla.H / Pantalla.U; } }
        float ultimoAn;
        void Acomodar()
        {
            canvas.scaleFactor = Pantalla.U; ultimoAn = An; float cx = An / 2;
            Pon(bFuego, Entrada.BFuego); Pon(bEspecial, Entrada.BEspecial); Pon(bArma, Entrada.BArma); Pon(bEscudo, Entrada.BEscudo); Pon(hud.transform.Find("bPausa").GetComponent<Image>(), Entrada.BPausa); Pon(hud.transform.Find("bCentrar").GetComponent<Image>(), Entrada.BCentrar);
            Llenar(iconoArma.rectTransform); iconoArma.rectTransform.offsetMin = Vector2.one * 11; iconoArma.rectTransform.offsetMax = Vector2.one * -11;
            var gr = Entrada.Gas; Pon(gasBarra, gr.center.x, gr.center.y, 12, gr.height); Pon(aviso, cx, Al - 124, 620, 30); Pon(titulo, cx, Al - 136, 700, 46); Pon(subtitulo, cx, Al - 168, 620, 24);
            Pon(datos, Entrada.BCentrar.x + 135, Al - 42, 200, 40); Pon(estadoCasco, Entrada.BPausa.x - 135, Al - 42, 200, 40);
            float ra = Mathf.Min(440, An - 440); Pon(radioCaja.GetComponent<Image>(), cx, Al - 48, ra, 64); Pon(radioQuien, ra / 2, 51, ra - 22, 16); Pon(radioTexto, ra / 2, 22, ra - 22, 38);
            Pon(jefeCaja.GetComponent<Image>(), cx, Al - 96, 320, 12); Pon(nombreArma, 0, 0, 260, 24); Pon(tiempoArma, 0, 0, 60, 18);
        }

        // ================================================================ lo que llaman los demás
        public void Aviso(string s) { aviso.text = s; avisoT = 1.9f; }
        public void Titulo(string a, string b) { titulo.text = a; subtitulo.text = b; tituloT = 4; }
        public void Radio(string quien, string s, bool urgente = false) { if (urgente) { cola.Clear(); Hablar(quien, s); } else if (radioT <= 0 && radioEspera <= 0 && cola.Count == 0) cola.Enqueue(new[] { quien, s }); }
        void Hablar(string q, string s) { radioQuien.text = q; radioFull = s; letras = 0; radioTexto.text = ""; radioT = 2.4f + s.Length * .055f; radioEspera = 12; radioCaja.SetActive(true); }
        public void MiraNueva(int arma) { mira.sprite = iconoArma.sprite = miras[arma]; colMira = Armas.D[arma].color; iconoArma.color = colMira; pop = 1; nombreT = 1.8f; nombreArma.text = Armas.D[arma].nombre; nombreArma.color = colMira; }
        /// <summary>Apagón de la cabina por un rayo: la pantalla casi negra mientras dura.</summary>
        public void Apagon() { velo.color = new Color(.01f, .02f, .05f, .9f); veloT = .1f; }
        public void Destello(Color c) { c.a = .38f; velo.color = c; veloT = .35f; }
        public void Grieta(Zona z, float d)
        {
            if (d < 6) return; float x = z == Zona.AlaI ? .16f : z == Zona.AlaD ? .84f : Random.Range(.28f, .72f), y = z == Zona.Cabina ? Random.Range(.5f, .8f) : Random.Range(.38f, .9f); var g = grietas[sigGrieta]; sigGrieta = (sigGrieta + 1) % grietas.Count;
            g.gameObject.SetActive(true); g.color = new Color(1, 1, 1, .8f); float t = Random.Range(120, 190) + d * 4; Pon(g, x * An, y * Al, t, t); g.rectTransform.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
        }
        public void QuitarGrieta() { int n = 0; for (int k = 1; k <= grietas.Count && n < 2; k++) { var g = grietas[(sigGrieta - k + grietas.Count * 2) % grietas.Count]; if (g.gameObject.activeSelf) { g.gameObject.SetActive(false); n++; } } }
        public void Peligro(Vector3 p, float k)
        {
            if (arosUsados >= aros.Count) return; Vector2 s; if (!EnPantalla(p, out s)) return;
            var a = aros[arosUsados++]; a.gameObject.SetActive(true); a.color = new Color(1, .2f + k * .4f, .1f, 1 - k * .7f); float t = 46 + k * 110; Pon(a, s.x, s.y, t, t);
        }
        bool EnPantalla(Vector3 p, out Vector2 s) { Vector3 v = cam.WorldToViewportPoint(p); s = new Vector2(v.x * An, v.y * Al); return v.z > 0; }
        public void Reiniciar()
        {
            foreach (var g in grietas) g.gameObject.SetActive(false); cola.Clear(); radioT = radioEspera = avisoT = tituloT = 0; radioCaja.SetActive(false); aviso.text = titulo.text = subtitulo.text = ""; MiraNueva(0); nombreT = 0; pop = 0;
        }

        // ================================================================ cada cuadro
        public void Tick(Juego j, float dt)
        {
            if (Mathf.Abs(ultimoAn - An) > 1) Acomodar();
            veloT -= dt; if (veloT <= 0 && velo.color.a > 0) { var c = velo.color; c.a = Mathf.Max(0, c.a - dt * 2.2f); velo.color = c; } Ahorrar(velo);
            if (j.estado != Estado.Volando) return; var n = j.nave; var ar = j.armas;

            // ---- mira: sigue al blanco, se cierra al fijarlo y salta al cambiar de arma
            Vector2 s; if (EnPantalla(ar.apunta, out s))
            {
                pop = Mathf.Max(0, pop - dt * 2.6f); float fija = ar.objetivo != null ? .80f : 1, t = (ar.actual == 1 ? 104 : 78) * fija * (1 + pop * pop * 1.5f); Pon(mira, s.x, s.y, t, t);
                float g = ar.actual == 0 ? Mathf.Sin(j.reloj * 2) * 4 : ar.actual == 3 ? (ar.objetivo != null ? j.reloj * 120 : 0) : ar.actual == 1 ? j.reloj * 18 : 0; mira.rectTransform.localRotation = Quaternion.Euler(0, 0, g + pop * pop * 200);
                Color c = colMira; if (ar.trabada > 0) c.a = .25f + .25f * Mathf.Sin(j.reloj * 18); mira.color = c; // el color es del arma y de nadie más
                Pon(miraAro, s.x, s.y, t * 1.28f, t * 1.28f); miraAro.color = ar.objetivo != null ? new Color(1, 1, 1, .55f) : new Color(1, 1, 1, 0);
                Pon(cargaImg, s.x, s.y, 190 - 110 * ar.carga, 190 - 110 * ar.carga); cargaImg.color = new Color(1, .75f - ar.carga * .4f, .25f, ar.carga);
                nombreT -= dt; nombreArma.rectTransform.anchoredPosition = new Vector2(s.x, s.y - t * .5f - 18); var cn = colMira; cn.a = Mathf.Clamp01(nombreT * 2); nombreArma.color = cn;
                tiempoArma.rectTransform.anchoredPosition = new Vector2(s.x + t * .5f + 22, s.y); int seg = ar.temporal >= 0 && ar.actual == ar.temporal ? Mathf.CeilToInt(ar.temporalT) : -1; if (seg != claveTiempo) { claveTiempo = seg; tiempoArma.text = seg < 0 ? "" : seg + " s"; }
            }
            for (int i = arosUsados; i < aros.Count; i++) if (aros[i].gameObject.activeSelf) aros[i].gameObject.SetActive(false); arosUsados = 0;

            // ---- peligro detrás
            flecha.color = j.enemigos.HayDetras ? new Color(1, .2f, .1f, .5f + .4f * Mathf.Sin(j.reloj * 12)) : new Color(1, 1, 1, 0);
            if (j.enemigos.HayDetras) { bool izq = j.enemigos.ladoDetras < 0; Pon(flecha, izq ? An * .12f : An * .88f, Al * .55f, 54, 54); flecha.rectTransform.localRotation = Quaternion.Euler(0, 0, izq ? 180 : 0); }

            // ---- textos
            avisoT -= dt; aviso.color = new Color(Crema.r, Crema.g, Crema.b, Mathf.Clamp01(avisoT * 2)); tituloT -= dt; titulo.color = subtitulo.color = new Color(Crema.r, Crema.g, Crema.b, Mathf.Clamp01(tituloT)); if (tituloT > .2f) aviso.color = new Color(1, 1, 1, 0);
            radioEspera -= dt;
            if (radioT > 0)
            {
                radioT -= dt; int q = Mathf.Min(radioFull.Length, letras + 1 + (int)(dt * 45)); if (letras < radioFull.Length && q / 4 != letras / 4) Sonidos.Toca("voz", .35f, radioQuien.text == "CAFETERA" ? 1.5f : radioQuien.text == "REMEDIOS" ? .95f : .7f); if (q != letras) { letras = q; radioTexto.text = radioFull.Substring(0, letras); } if (radioT <= 0) radioCaja.SetActive(false);
            }
            else if (cola.Count > 0) { var m = cola.Dequeue(); Hablar(m[0], m[1]); }
            int cl = j.tuercas * 8 + n.pulsos + (j.op.casco ? 4 : 0); if (cl != claveDatos) { claveDatos = cl; datos.text = "TUERCAS " + j.tuercas + (j.op.casco ? "\nPULSOS " + n.pulsos : ""); } int fp = j.calidad != null ? Mathf.RoundToInt(j.calidad.fps) : 0, ck = j.op.casco ? Mathf.CeilToInt(n.casco) * 1000 + fp : -1; if (ck != claveCasco) { claveCasco = ck; estadoCasco.text = ck < 0 ? "" : "CASCO " + Mathf.CeilToInt(n.casco) + (fp > 0 ? "\nFPS " + fp + " · " + j.calidad.Texto : ""); } estadoCasco.color = n.casco < 25 ? new Color(1, .4f, .25f) : Crema;
            jefeCaja.SetActive(j.jefe.activo); if (j.jefe.activo) { var r = jefeBarra.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(Mathf.Clamp01(j.jefe.Vida), 1); r.offsetMin = Vector2.one * 2; r.offsetMax = -Vector2.one * 2; }

            // ---- controles
            var gr = Entrada.Gas; Pon(gasPerilla, gr.center.x, gr.yMin + j.entrada.gas * gr.height, 34, 34); gasPerilla.color = n.ahogo > 0 ? new Color(.35f, .3f, .28f) : Color.Lerp(Turq, new Color(1, .3f, .12f), n.forzado / 4);
            Prender(bFuego, j.entrada.fuego, colMira); Prender(bEscudo, n.escudoArriba, new Color(.4f, .8f, 1)); bEscudo.fillAmount = 1; Prender(bEspecial, j.entrada.especial, new Color(1, .6f, .2f));
            SetAlfa(bEscudo, n.escudo >= .05f); SetAlfa(bEspecial, ar.focos >= 1);
            gotas.color = new Color(1, 1, 1, n.agua * .8f); hollin.color = new Color(1, 1, 1, n.holl * .85f); rojo.color = new Color(1, .12f, .05f, n.respiro > 0 ? .6f : n.casco < 25 ? .22f + .14f * Mathf.Sin(j.reloj * 6) : Mathf.Max(0, n.sacudida - .25f) * .7f);
            Ahorrar(gotas); Ahorrar(hollin); Ahorrar(rojo); Ahorrar(miraAro); Ahorrar(cargaImg); Ahorrar(flecha); Ahorrar(aviso); Ahorrar(titulo); Ahorrar(subtitulo); Ahorrar(nombreArma);
        }
        int claveDatos = -1, claveCasco = -2, claveTiempo = -2;
        /// <summary>Una capa transparente a pantalla completa cuesta igual que una visible: se apaga.</summary>
        static void Ahorrar(Graphic g) { bool v = g.color.a > .012f; if (g.enabled != v) g.enabled = v; }
        static void Prender(Image b, bool si, Color c) { c.a = .55f; b.color = si ? c : new Color(.10f, .07f, .05f, .42f); }
        static void SetAlfa(Image b, bool si) { b.transform.GetChild(0).GetComponent<Image>().color = new Color(1, .95f, .84f, si ? .75f : .22f); }

        // ================================================================ menús
        GameObject Panel(Estado e, float alfa)
        {
            var i = Img(raiz, barra, new Color(.08f, .05f, .035f, alfa)); Llenar(i.rectTransform); i.gameObject.SetActive(false); paneles[e] = i.gameObject; return i.gameObject;
        }
        Text Rot(GameObject p, string s, int tam, float y, float w, Color c) { var t = Txt(p.transform, s, tam, TextAnchor.MiddleCenter, c, true); var r = t.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.anchoredPosition = new Vector2(0, y); r.sizeDelta = new Vector2(w, tam * 1.5f); return t; }
        Text Bot(GameObject p, string s, float x, float y, float w, Color c, UnityEngine.Events.UnityAction f, float h = 46)
        {
            var i = Img(p.transform, barra, c); i.raycastTarget = true; var r = i.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
            var b = i.gameObject.AddComponent<Button>(); b.targetGraphic = i; b.onClick.AddListener(() => { Sonidos.Toca("clic", .8f, .8f); Vibrar.Corto(); f(); }); var t = Txt(i.transform, s, 16, TextAnchor.MiddleCenter, Crema, false); Llenar(t.rectTransform); return t;
        }
        void Menus()
        {
            var j = Juego.I; Color osc = new Color(.20f, .13f, .09f, .92f);
            var p = Panel(Estado.Portada, 0); Rot(p, "CHATARRA CELESTE", 46, 118, 800, Crema); Rot(p, "La avioneta más fea del mundo tose, pero vuela", 16, 78, 700, new Color(1, .80f, .50f));
            Bot(p, "DESPEGAR", -165, -128, 200, Oxido, () => j.Ir(Estado.Mapa), 54); Bot(p, "TALLER", 20, -128, 150, Turq, () => AbrirTaller(Estado.Portada), 54); Bot(p, "AJUSTES", 175, -128, 140, osc, () => Ajustar(Estado.Portada), 54); textoBanco = Rot(p, "", 14, -82, 600, Crema);

            p = Panel(Estado.Listo, .72f); Rot(p, "PONTE CÓMODO", 32, 128, 700, Crema); Rot(p, "Sostén el teléfono como te guste, sentado o acostado. Así queda el centro.", 15, 94, 660, Crema);
            string[] pistas = { "Inclina para mover la avioneta", "Pulgar izquierdo: arriba acelera, abajo frena. Doble toque: turbo", "Pulgar derecho: mantén FUEGO. Desliza: tonel a los lados, rizo arriba, picada abajo", "Junta los dos pulgares: escudo. Sepáralos: pulso que borra las balas", "Cada arma tiene su propia mira, con otra forma y otro color" };
            for (int i = 0; i < pistas.Length; i++) Rot(p, pistas[i], 14, 58 - i * 23, 680, i == 4 ? new Color(.45f, .95f, 1) : new Color(1, .86f, .64f));
            Bot(p, "ESTOY LISTO", 0, -124, 260, Oxido, () => { j.entrada.Centrar(); j.Despegar(); }, 56);

            p = Panel(Estado.Pausa, .72f); Rot(p, "PAUSA", 34, 110, 500, Crema); Bot(p, "SEGUIR VOLANDO", 0, 48, 280, Oxido, () => { j.entrada.Centrar(); j.Ir(Estado.Volando); }, 52); Bot(p, "AJUSTES", 0, -14, 280, osc, () => Ajustar(Estado.Pausa)); Bot(p, "SALIR DE LA MISIÓN", 0, -70, 280, osc, () => j.Ir(Estado.Portada));
            p = Panel(Estado.Fin, .74f); tituloFin = Rot(p, "", 34, 122, 760, Crema); textoFin = Rot(p, "", 16, 22, 680, Crema); textoFin.lineSpacing = 1.15f; Bot(p, "OTRA VEZ", -185, -128, 170, Oxido, () => j.Ir(Estado.Listo), 52); Bot(p, "MUNDOS", 0, -128, 170, osc, () => j.Ir(Estado.Mapa), 52); Bot(p, "TALLER", 185, -128, 170, Turq, () => AbrirTaller(Estado.Mapa), 52); MenuMapa(); MenuTaller();

            p = Panel(Estado.Ajustes, .86f); Rot(p, "AJUSTES", 26, 148, 400, Crema); string[] k = { "modo", "sens", "inv", "suave", "auto", "vibra", "vel", "casco", "calidad" };
            for (int i = 0; i < k.Length; i++) { string q = k[i]; ajustes[q] = Bot(p, "", i == 8 ? 0 : i % 2 == 0 ? -158 : 158, 108 - i / 2 * 46, i == 8 ? 620 : 304, osc, () => { j.op.Cambiar(q); Pintar(); }, 40); ajustes[q].fontSize = 14; }
            Bot(p, "LISTO", 0, -134, 220, Oxido, () => j.Ir(volver)); Pintar();
        }
        // ---------------------------------------------------------------- mapa de mundos
        readonly Text[] textoMundo = new Text[5];
        void MenuMapa()
        {
            var j = Juego.I; var p = Panel(Estado.Mapa, .55f); Rot(p, "¿A DÓNDE VOLAMOS?", 26, 146, 600, Crema); Color[] c = { new Color(.71f, .33f, .11f, .95f), new Color(.07f, .32f, .38f, .95f), new Color(.10f, .34f, .20f, .95f), new Color(.30f, .10f, .36f, .95f), new Color(.12f, .14f, .32f, .95f) };
            for (int i = 0; i < 5; i++) { int k = i; textoMundo[i] = Bot(p, "", (i - 2) * 158, 14, 150, c[i], () => { j.mision = k; j.Ir(Estado.Listo); }, 200); textoMundo[i].fontSize = 12; textoMundo[i].lineSpacing = 1.2f; }
            Bot(p, "VOLVER", 0, -130, 200, new Color(.20f, .13f, .09f, .92f), () => j.Ir(Estado.Portada), 46);
        }
        // ---------------------------------------------------------------- taller
        readonly Text[] textoMejora = new Text[Garaje.MEJORAS]; readonly Image[] cajaMejora = new Image[Garaje.MEJORAS]; readonly Text[] nombreRopa = new Text[2], compraRopa = new Text[2]; readonly Image[] cajaCompra = new Image[2]; Text textoTaller; Estado volverTaller; public int verTraje, verTema; public float mirarPiloto;
        static void Anclar(Text t, float x, float ancho) { var r = t.transform.parent.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(x, .5f); Vector2 s = r.sizeDelta; s.x = ancho; r.sizeDelta = s; }
        void MenuTaller()
        {
            var j = Juego.I; var p = Panel(Estado.Taller, 0); Color osc = new Color(.16f, .10f, .07f, .88f); textoTaller = Rot(p, "", 17, 158, 640, Crema); float an = Mathf.Min(232, An * .29f);
            for (int i = 0; i < Garaje.MEJORAS; i++)
            {
                int k = i; var t = Bot(p, "", an / 2 + 34, 112 - i * 45, an, osc, () => { if (Garaje.Mejorar(k)) { j.Mejorado(k); Pintar2(); } else { Sonidos.Toca("clic", 1, .5f); if (Garaje.mejora[k] < 3) textoTaller.text = "Te faltan " + (Garaje.Costo(k) - Garaje.xp) + " XP. Vuela otra misión."; } }, 41);
                Anclar(t, 0, an); t.fontSize = 12; t.lineSpacing = 1.05f; textoMejora[i] = t; cajaMejora[i] = t.transform.parent.GetComponent<Image>();
            }
            for (int f = 0; f < 2; f++)
            {
                int g = f; float y = f == 0 ? 92 : -22; var tt = Bot(p, f == 0 ? "TRAJE DEL PILOTO" : "TEMA DE LA NAVE", -an / 2 - 34, y + 34, an, new Color(0, 0, 0, 0), () => { }, 22); Anclar(tt, 1, an); tt.fontSize = 12; tt.color = new Color(1, .80f, .50f);
                var a = Bot(p, "<", -an - 34 + 20, y, 40, Turq, () => Probar(g, -1), 42); Anclar(a, 1, 40); var b = Bot(p, ">", -34 - 20, y, 40, Turq, () => Probar(g, 1), 42); Anclar(b, 1, 40);
                nombreRopa[f] = Bot(p, "", -an / 2 - 34, y, an - 88, osc, () => Probar(g, 1), 42); Anclar(nombreRopa[f], 1, an - 88); nombreRopa[f].fontSize = 12;
                compraRopa[f] = Bot(p, "", -an / 2 - 34, y - 44, an, Oxido, () => Comprar(g), 38); Anclar(compraRopa[f], 1, an); compraRopa[f].fontSize = 13; cajaCompra[f] = compraRopa[f].transform.parent.GetComponent<Image>();
            }
            Bot(p, "VOLVER", 0, -148, 170, osc, () => { j.Ir(volverTaller); }, 42);
        }
        public void AbrirTaller(Estado desde) { volverTaller = desde; verTraje = Garaje.traje; verTema = Garaje.tema; mirarPiloto = 0; Juego.I.Ir(Estado.Taller); Pintar2(); }
        void Probar(int fila, int d)
        {
            if (fila == 0) { verTraje = (verTraje + d + Garaje.Trajes.Length) % Garaje.Trajes.Length; mirarPiloto = 6; if (Garaje.Tengo(true, verTraje)) { Garaje.traje = verTraje; Garaje.Guardar(); } }
            else { verTema = (verTema + d + Garaje.Temas.Length) % Garaje.Temas.Length; mirarPiloto = 0; if (Garaje.Tengo(false, verTema)) { Garaje.tema = verTema; Garaje.Guardar(); } }
            Juego.I.Vestir(verTema, verTraje); Pintar2();
        }
        void Comprar(int fila)
        {
            bool tr = fila == 0; int k = tr ? verTraje : verTema; if (Garaje.Tengo(tr, k)) return;
            if (Garaje.Comprar(tr, k)) { Juego.I.Estreno(); Pintar2(); } else { Sonidos.Toca("clic", 1, .5f); textoTaller.text = "Te faltan " + ((tr ? Garaje.PrecioTraje[k] : Garaje.PrecioTema[k]) - Juego.I.banco) + " tuercas."; }
        }
        public void Pintar2()
        {
            textoTaller.text = "XP " + Garaje.xp + "     ·     TUERCAS " + Juego.I.banco + "     ·     NIVEL " + Juego.I.nivel;
            for (int i = 0; i < Garaje.MEJORAS; i++) { int n = Garaje.mejora[i]; textoMejora[i].text = Garaje.Nombre[i] + "  " + n + "/3\n" + (n >= 3 ? "al máximo" : Garaje.Nivel[i][n] + " · " + Garaje.Costo(i) + " XP"); cajaMejora[i].color = n >= 3 ? new Color(.25f, .50f, .46f, .92f) : Garaje.xp >= Garaje.Costo(i) ? new Color(.62f, .28f, .10f, .95f) : new Color(.16f, .10f, .07f, .88f); }
            for (int f = 0; f < 2; f++)
            {
                bool tr = f == 0; int k = tr ? verTraje : verTema; nombreRopa[f].text = tr ? Garaje.Trajes[k] : Garaje.Temas[k]; int pr = tr ? Garaje.PrecioTraje[k] : Garaje.PrecioTema[k]; bool ten = Garaje.Tengo(tr, k);
                compraRopa[f].text = ten ? "PUESTO" : "COMPRAR · " + pr + " tuercas"; cajaCompra[f].color = ten ? new Color(.25f, .50f, .46f, .85f) : Juego.I.banco >= pr ? Oxido : new Color(.30f, .24f, .20f, .9f);
            }
        }
        void Pintar()
        {
            var o = Juego.I.op; ajustes["modo"].text = "Control: " + (o.modo == ModoVuelo.Planeo ? "inclinar, PLANEO" : o.modo == ModoVuelo.Directo ? "inclinar, DIRECTO" : "JOYSTICK táctil"); ajustes["sens"].text = "Sensibilidad: " + Mathf.RoundToInt(o.sensibilidad * 100) + " %";
            ajustes["inv"].text = "Subir y bajar: " + (o.invertir ? "INVERTIDO" : "normal"); ajustes["suave"].text = "Giros de cámara: " + (o.suave ? "SUAVES" : "completos"); ajustes["auto"].text = "Disparo: " + (o.autofuego ? "AUTOMÁTICO" : "manual");
            ajustes["vibra"].text = "Vibración: " + (o.vibrar ? "sí" : "NO"); ajustes["vel"].text = "Velocidad del juego: " + Mathf.RoundToInt(o.ritmo * 100) + " %"; ajustes["calidad"].text = "Calidad de imagen: " + Calidad.Nombres[o.calidad] + (Juego.I.calidad != null ? " (ahora " + Juego.I.calidad.Texto + ")" : "") + (o.calidad == 0 ? ", se ajusta sola para ir fluido" : ""); ajustes["casco"].text = "Números en pantalla: " + (o.casco ? "sí" : "NO");
        }
        void Ajustar(Estado desde) { volver = desde; Juego.I.Ir(Estado.Ajustes); }
        public void Mostrar(Estado e) { foreach (var kv in paneles) kv.Value.SetActive(kv.Key == e); if (e == Estado.Mapa) { textoMundo[0].text = "1\nVALLE DEL ÓXIDO\n\nLa Tosferina\nAtardecer con nubes" + ((Garaje.ganadas & 1) == 1 ? "\n\n¡CUMPLIDA!" : ""); textoMundo[1].text = "2\nMAR DE GRÚAS\n\nGaviota Coja\nDe las galaxias al alba" + ((Garaje.ganadas & 2) == 2 ? "\n\n¡CUMPLIDA!" : ""); textoMundo[2].text = "3\nSELVA BOCANUBE\n\nColibrí de Lata\nNiebla, lluvia y esporas" + ((Garaje.ganadas & 4) == 4 ? "\n\n¡CUMPLIDA!" : ""); textoMundo[3].text = "4\nCIUDAD PLOMO\nY NEÓN\n\nNavaja\nLluvia y anuncios" + ((Garaje.ganadas & 8) == 8 ? "\n\n¡CUMPLIDA!" : ""); textoMundo[4].text = "5\nTECHO DE\nTORMENTAS\n\nPararrayos\nRayos y granizo" + ((Garaje.ganadas & 16) == 16 ? "\n\n¡CUMPLIDA!" : ""); } hud.SetActive(e == Estado.Volando || e == Estado.Pausa); if (e == Estado.Portada) textoBanco.text = "Nivel " + Juego.I.nivel + "   ·   " + Garaje.xp + " XP   ·   " + Juego.I.banco + " tuercas" + (Juego.I.entrada.haySensor ? "" : "   ·   sin sensor: joystick táctil"); }
        public void Final(string a, string b) { tituloFin.text = a; textoFin.text = b; }
    }
}
