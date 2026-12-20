using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>HUD, controles en pantalla, minimapa y todos los menús (pausa, tiendas, casa, teléfono, medallas, logros).</summary>
    public class Interfaz : MonoBehaviour
    {
        public enum Panel { Ninguno, Pausa, Mapa, Telefono, Tienda, Casa, Oferta, Resultado, Misiones, Desafios, Logros, Ajustes, Mochila }

        Juego juego;
        Panel panel = Panel.Ninguno;
        public bool PanelAbierto => panel != Panel.Ninguno;

        float esc, W, H;
        GUIStyle sTitulo, sTexto, sTextoC, sBoton, sBotonChico, sGrande, sChico, sCombo, sCaja, sNotif;
        Texture2D tBlanco, tCirculo, tAnillo, tFlecha, tMapa;
        bool estilos;

        class Aviso { public string texto; public Color color; public float t; }
        readonly List<Aviso> avisos = new List<Aviso>();
        Logro logroMostrado; float logroT;
        float dineroAnim; int dineroMostrado;
        Oferta oferta; readonly Queue<Oferta> ofertasPend = new Queue<Oferta>();
        Resultado resultado; readonly Queue<Resultado> resultadosPend = new Queue<Resultado>();
        Lugar tienda;
        int pestanaCasa;
        Vector2 scroll;
        bool confirmarBorrar;
        Bounds lim;

        public void Iniciar(Juego j)
        {
            juego = j;
            lim = j.datos.limites;
            CrearTexturas();
            var p = j.TomarPendiente();
            if (p != null) MostrarOferta(p);
        }

        // ------------------------------------------------------------------ API

        public void Notificar(string texto, Color color)
        {
            avisos.Add(new Aviso { texto = texto, color = color, t = 3.2f });
            if (avisos.Count > 4) avisos.RemoveAt(0);
        }

        public void MostrarLogro(Logro l) { logroMostrado = l; logroT = 4f; }
        public void AnimarDinero(int n) { dineroAnim = 1.5f; }

        public void MostrarOferta(Oferta o)
        {
            if (panel == Panel.Oferta || panel == Panel.Resultado) { ofertasPend.Enqueue(o); return; }
            oferta = o; Abrir(Panel.Oferta);
        }

        public void MostrarResultado(Resultado r)
        {
            if (panel == Panel.Oferta || panel == Panel.Resultado) { resultadosPend.Enqueue(r); return; }
            resultado = r; Abrir(Panel.Resultado);
        }

        public void AbrirTienda(Lugar l) { tienda = l; pestanaCasa = 0; Abrir(l.tipo == "casa" ? Panel.Casa : Panel.Tienda); }

        public void Abrir(Panel p)
        {
            if (p == Panel.Telefono) juego.actividades.GenerarOfertas();
            panel = p;
            scroll = Vector2.zero;
            confirmarBorrar = false;
            Time.timeScale = p == Panel.Ninguno ? 1f : 0f;
            Sonidos.Reproducir("click", .6f);
        }

        void Cerrar()
        {
            panel = Panel.Ninguno;
            Time.timeScale = 1f;
            if (resultadosPend.Count > 0) { resultado = resultadosPend.Dequeue(); Abrir(Panel.Resultado); }
            else if (ofertasPend.Count > 0) { oferta = ofertasPend.Dequeue(); Abrir(Panel.Oferta); }
        }

        // ------------------------------------------------------------------ texturas y estilos

        void CrearTexturas()
        {
            tBlanco = new Texture2D(1, 1); tBlanco.SetPixel(0, 0, Color.white); tBlanco.Apply();
            tCirculo = Circulo(64, false);
            tAnillo = Circulo(64, true);
            tFlecha = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float fx = (x - 31.5f) / 32f, fy = (y - 31.5f) / 32f; // fy hacia arriba
                    bool dentro = fy > -.8f && fy < .9f && Mathf.Abs(fx) < (.9f - fy) * .55f && !(fy < -.2f && Mathf.Abs(fx) < (-.2f - fy) * .8f);
                    tFlecha.SetPixel(x, y, dentro ? Color.white : Color.clear);
                }
            tFlecha.Apply();
            tMapa = DibujarMapa(512);
        }

        Texture2D Circulo(int n, bool anillo)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - n / 2f + .5f, y - n / 2f + .5f).magnitude / (n / 2f);
                    float a = Mathf.Clamp01((1f - d) * n * .5f);
                    if (anillo) a *= Mathf.Clamp01((d - .82f) * n * .5f);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            return t;
        }

        Vector2 MapaUV(Vector3 p)
        {
            float lado = Mathf.Max(lim.size.x, lim.size.z);
            return new Vector2((p.x - (lim.center.x - lado * .5f)) / lado, (p.z - (lim.center.z - lado * .5f)) / lado);
        }

        Texture2D DibujarMapa(int n)
        {
            var px = new Color32[n * n];
            Color32 fondo = new Color32(52, 74, 48, 255), calle = new Color32(210, 210, 205, 255), edif = new Color32(95, 95, 105, 255);
            for (int i = 0; i < px.Length; i++) px[i] = fondo;
            float lado = Mathf.Max(lim.size.x, lim.size.z);
            float mpp = lado / n;
            var d = juego.datos;
            foreach (var e in d.edificios)
            {
                if (e.quitado) continue;
                float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
                foreach (var q in e.planta) { x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); z0 = Mathf.Min(z0, q.y); z1 = Mathf.Max(z1, q.y); }
                Vector2 a = MapaUV(new Vector3(x0, 0, z0)) * n, b = MapaUV(new Vector3(x1, 0, z1)) * n;
                for (int y = Mathf.Max(0, (int)a.y); y <= Mathf.Min(n - 1, (int)b.y); y++)
                    for (int x = Mathf.Max(0, (int)a.x); x <= Mathf.Min(n - 1, (int)b.x); x++)
                    {
                        Vector2 w = new Vector2(lim.center.x - lado * .5f + (x + .5f) * mpp, lim.center.z - lado * .5f + (y + .5f) * mpp);
                        if (e.planta.Count == 4 || Geometria.PuntoEnPoligono(w, e.planta)) px[y * n + x] = edif;
                    }
            }
            foreach (var l in d.lugares)
            {
                if (l.radio < 15f) continue;
                Color32 c = l.tipo == "parque" ? new Color32(70, 130, 60, 255) : new Color32(120, 110, 100, 255);
                Vector2 m = MapaUV(l.pos) * n;
                int r = Mathf.CeilToInt(l.radio * .9f / mpp);
                for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
                    {
                        int X = (int)m.x + x, Y = (int)m.y + y;
                        if (X >= 0 && Y >= 0 && X < n && Y < n) px[Y * n + X] = c;
                    }
            }
            foreach (var e in d.aristas)
                Linea(px, n, MapaUV(d.PosA(e)) * n, MapaUV(d.PosB(e)) * n, Mathf.Max(1f, e.ancho / mpp * .8f), calle);
            for (int i = 1; i < d.via.Count; i++)
                Linea(px, n, MapaUV(d.via[i - 1]) * n, MapaUV(d.via[i]) * n, 1.5f, new Color32(150, 90, 60, 255));
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static void Linea(Color32[] px, int n, Vector2 a, Vector2 b, float grosor, Color32 c)
        {
            float largo = (b - a).magnitude;
            int pasos = Mathf.CeilToInt(largo) + 1;
            int r = Mathf.CeilToInt(grosor * .5f);
            for (int i = 0; i <= pasos; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)pasos);
                for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
                    {
                        if (x * x + y * y > r * r + 1) continue;
                        int X = (int)p.x + x, Y = (int)p.y + y;
                        if (X >= 0 && Y >= 0 && X < n && Y < n) px[Y * n + X] = c;
                    }
            }
        }

        Texture2D Fondo(Color c)
        {
            var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t;
        }

        void Estilos()
        {
            if (estilos) return;
            estilos = true;
            sTexto = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true };
            sTexto.normal.textColor = Color.white;
            sTextoC = new GUIStyle(sTexto) { alignment = TextAnchor.MiddleCenter };
            sTitulo = new GUIStyle(sTexto) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sGrande = new GUIStyle(sTexto) { fontSize = 30, fontStyle = FontStyle.Bold, wordWrap = false };
            sChico = new GUIStyle(sTexto) { fontSize = 17 };
            sCombo = new GUIStyle(sTexto) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sNotif = new GUIStyle(sTexto) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sBoton = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold, wordWrap = true };
            sBoton.normal.background = Fondo(new Color(1f, .5f, .12f, .95f));
            sBoton.hover.background = sBoton.normal.background;
            sBoton.active.background = Fondo(new Color(.85f, .35f, .05f, 1f));
            sBoton.normal.textColor = sBoton.hover.textColor = sBoton.active.textColor = Color.white;
            sBotonChico = new GUIStyle(sBoton) { fontSize = 18 };
            sBotonChico.normal.background = sBotonChico.hover.background = Fondo(new Color(.2f, .22f, .28f, .9f));
            sCaja = new GUIStyle(GUI.skin.box);
            sCaja.normal.background = Fondo(new Color(.07f, .08f, .12f, .93f));
        }

        // ------------------------------------------------------------------ actualización (toques para desplazar listas)

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = avisos.Count - 1; i >= 0; i--) { avisos[i].t -= dt; if (avisos[i].t <= 0) avisos.RemoveAt(i); }
            if (logroT > 0) logroT -= dt;
            if (dineroAnim > 0) dineroAnim -= dt;
            dineroMostrado = (int)Mathf.MoveTowards(dineroMostrado, Progreso.D.dinero, Mathf.Max(1, Mathf.Abs(Progreso.D.dinero - dineroMostrado)) * dt * 4f + 1);
            if (PanelAbierto && Input.touchCount == 1)
            {
                var t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Moved) scroll.y += t.deltaPosition.y / Mathf.Max(.01f, esc);
            }
            if (PanelAbierto && Input.mouseScrollDelta.y != 0) scroll.y -= Input.mouseScrollDelta.y * 40f;
            if (scroll.y < 0) scroll.y = 0;
        }

        // ------------------------------------------------------------------ dibujo

        void OnGUI()
        {
            Estilos();
            esc = Screen.height / 720f;
            W = Screen.width / esc; H = 720f;
            if (juego == null || juego.jugador == null) return;

            bool escena = juego.secuencias != null && juego.secuencias.Activa;
            if (!PanelAbierto && !escena) Controles_();
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(esc, esc, 1));
            if (escena) { Escena(); GUI.matrix = Matrix4x4.identity; return; }
            Hud();
            switch (panel)
            {
                case Panel.Pausa: Pausa(); break;
                case Panel.Mapa: MapaGrande(); break;
                case Panel.Telefono: Telefono(); break;
                case Panel.Tienda: Tienda(); break;
                case Panel.Casa: Casa(); break;
                case Panel.Oferta: Oferta_(); break;
                case Panel.Resultado: Resultado_(); break;
                case Panel.Misiones: Misiones(); break;
                case Panel.Desafios: Desafios(); break;
                case Panel.Logros: Logros_(); break;
                case Panel.Ajustes: Ajustes(); break;
                case Panel.Mochila: Mochila(); break;
            }
            GUI.matrix = Matrix4x4.identity;
        }

        void Caja(Rect r, Color c)
        {
            var antes = GUI.color; GUI.color = c; GUI.DrawTexture(r, tBlanco); GUI.color = antes;
        }

        void Barra(Rect r, float f, Color c)
        {
            Caja(r, new Color(0, 0, 0, .55f));
            Caja(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(f), r.height - 4), c);
        }

        void Texto(Rect r, string s, GUIStyle st, Color c)
        {
            var sombra = new Rect(r.x + 2, r.y + 2, r.width, r.height);
            var antes = st.normal.textColor;
            st.normal.textColor = new Color(0, 0, 0, .7f * c.a); GUI.Label(sombra, s, st);
            st.normal.textColor = c; GUI.Label(r, s, st);
            st.normal.textColor = antes;
        }

        // ------------------------------------------------------------------ HUD

        void Hud()
        {
            var j = juego.jugador;
            var act = juego.actividades;

            // dinero, agua, búsqueda
            Caja(new Rect(10, 10, 300, 124), new Color(0, 0, 0, .35f));
            Texto(new Rect(22, 14, 280, 40), "$ " + dineroMostrado.ToString("N0"), sGrande, dineroAnim > 0 ? new Color(.5f, 1f, .5f) : Color.white);
            float fa = juego.agua / Mathf.Max(1, juego.capacidad);
            Texto(new Rect(22, 54, 280, 24), $"Agua {juego.agua:0} / {juego.capacidad:0} ml", sChico, fa < .15f ? new Color(1f, .5f, .4f) : Color.white);
            Barra(new Rect(22, 78, 276, 14), fa, fa < .15f ? new Color(1f, .35f, .3f) : new Color(.3f, .7f, 1f));
            Barra(new Rect(22, 96, 134, 12), juego.salud / 100f, juego.Lesionado ? new Color(1f, .25f, .25f) : new Color(.35f, 1f, .45f));
            Barra(new Rect(164, 96, 134, 12), juego.energia / 100f, juego.energia < 15 ? new Color(1f, .6f, .2f) : new Color(1f, .85f, .2f));
            Texto(new Rect(22, 106, 140, 22), "Salud", sChico, new Color(1, 1, 1, .8f));
            Texto(new Rect(164, 106, 140, 22), "Energía", sChico, new Color(1, 1, 1, .8f));
            if (juego.Buscado > 0) Texto(new Rect(22, 128, 280, 26), "BUSCADO " + new string('*', juego.Buscado) + new string('-', 3 - juego.Buscado), sChico, new Color(1f, .4f, .35f));
            else if (j.turbo > 0) Texto(new Rect(22, 128, 280, 26), $"TURBO {j.turbo:0} s", sChico, new Color(.4f, 1f, 1f));
            if (juego.Lesionado) Caja(new Rect(0, 0, W, H), new Color(.6f, 0, 0, .12f + Mathf.Sin(Time.time * 3f) * .05f));

            // consumibles rápidos
            float cy = 160;
            if (GUI.Button(new Rect(10, cy, 190, 44), "Mochila", sBotonChico)) Abrir(Panel.Mochila);
            cy += 50;
            foreach (var id in new[] { "isotonica", "agua_botella", "kit_parches" })
            {
                int n = Progreso.Consumibles(id);
                if (n <= 0) continue;
                var a = Catalogo.Buscar(id);
                if (GUI.Button(new Rect(10, cy, 190, 40), a.nombre + " (" + n + ")", sBotonChico)) juego.UsarConsumible(id);
                cy += 46;
            }

            // reloj y botones
            Texto(new Rect(W - 330, 12, 120, 40), juego.tiempo.Reloj, sGrande, juego.tiempo.EsDeNoche ? new Color(.7f, .8f, 1f) : Color.white);
            if (Clima.Lloviendo) Texto(new Rect(W - 330, 48, 160, 24), "Lluvia  +25 %", sChico, new Color(.55f, .75f, 1f));
            if (GUI.Button(new Rect(W - 66, 10, 56, 48), "II", sBotonChico)) Abrir(Panel.Pausa);
            if (GUI.Button(new Rect(W - 196, 10, 124, 48), "Pedidos", sBotonChico)) Abrir(Panel.Telefono);
            Minimapa(new Rect(W - 236, 66, 226, 226));

            // objetivo
            Vector3? objetivo = null;
            string linea1 = null, linea2 = null;
            if (act.entrega != null)
            {
                var e = act.entrega;
                objetivo = e.Objetivo;
                linea1 = e.recogido ? "Entrega: " + e.Destino.nombre + (e.destinos.Count > 1 ? $"  ({e.idx + 1}/{e.destinos.Count})" : "") : "Recoge en: " + e.origen.nombre;
                if (e.recogido) linea2 = act.carrera ? $"Ventaja sobre el tren: {act.VentajaCarrera:0.0} s" : $"Tiempo {Mathf.FloorToInt(e.restante / 60)}:{Mathf.FloorToInt(e.restante % 60):00}   ·   Pedido {e.condicion:0} %";
            }
            else if (act.activo != null)
            {
                var de = act.activo;
                if (de.tipo == TipoDesafio.Puntos) { linea1 = de.nombre; linea2 = $"{Mathf.Max(0, de.duracion - act.tiempoDesafio):0} s   ·   {act.puntosDesafio:N0} pts"; objetivo = de.lugar.pos; }
                else if (de.tipo == TipoDesafio.Contrarreloj) { linea1 = de.nombre + $"  ({act.checkpoint}/{de.ruta.Count})"; linea2 = $"{act.tiempoDesafio:0.0} s   ·   oro {de.umbral[2]:0} s"; objetivo = de.ruta[act.checkpoint]; }
            }
            else if (act.carrera)
            {
                linea1 = "Carrera contra el tren";
                linea2 = $"Ventaja: {act.VentajaCarrera:0.0} s";
                var est = juego.datos.DeTipo("estacion");
                if (est.Count > 1) objetivo = est[1].pos;
            }
            else
            {
                var om = act.OrigenMision();
                if (om != null) { linea1 = "Misión: " + act.SiguienteMision.nombre; linea2 = "Ve al marcador amarillo"; objetivo = om.PuntoEntrega; }
            }
            if (linea1 != null)
            {
                Caja(new Rect(W * .5f - 260, 10, 520, linea2 != null ? 76 : 44), new Color(0, 0, 0, .4f));
                Texto(new Rect(W * .5f - 250, 12, 500, 34), linea1, sTextoC, Color.white);
                if (linea2 != null) Texto(new Rect(W * .5f - 250, 44, 500, 34), linea2, sTextoC, new Color(1f, .85f, .4f));
            }
            if (!juego.GpsActivo)
            {
                float y0 = linea2 != null ? 90 : 58;
                Caja(new Rect(W * .5f - 200, y0, 400, 30), new Color(0, 0, 0, .35f));
                Texto(new Rect(W * .5f - 195, y0 + 1, 390, 28), "GPS apagado · toca el minimapa y elige destino", sChico, new Color(1, 1, 1, .8f));
            }
            else if (objetivo.HasValue || juego.destinoGPS.HasValue)
            {
                // GPS: siguiente indicación y distancia por calle
                float y0 = linea2 != null ? 90 : 58;
                string ind = juego.ruta.indicacion;
                float dist = juego.ruta.distanciaTotal;
                string flecha = juego.ruta.giro > 0 ? "→ " : (juego.ruta.giro < 0 ? "← " : "↑ ");
                Caja(new Rect(W * .5f - 200, y0, 400, 34), new Color(.05f, .35f, .45f, .7f));
                Texto(new Rect(W * .5f - 195, y0 + 2, 390, 32), (string.IsNullOrEmpty(ind) ? "" : flecha + ind + "   ·   ") + (dist < 1000 ? $"{dist:0} m" : $"{dist / 1000f:0.0} km"), sTextoC, Color.white);
            }

            // combo
            if (j.ComboPuntos > 0)
            {
                Texto(new Rect(W * .5f - 400, H * .26f, 800, 40), j.ComboTexto, sTextoC, new Color(1f, 1f, 1f, .95f));
                Texto(new Rect(W * .5f - 300, H * .26f + 36, 600, 44), j.ComboPuntos.ToString("N0") + "  x" + j.ComboMult, sCombo, new Color(1f, .85f, .25f));
            }

            // avisos
            float ay = H * .4f;
            for (int i = avisos.Count - 1; i >= 0; i--)
            {
                var a = avisos[i];
                Color c = a.color; c.a = Mathf.Clamp01(a.t);
                Texto(new Rect(W * .5f - 420, ay, 840, 70), a.texto, sNotif, c);
                ay += 62;
            }
            if (logroT > 0 && logroMostrado != null)
            {
                float a = Mathf.Clamp01(logroT);
                Caja(new Rect(W * .5f - 230, H - 150, 460, 84), new Color(.1f, .1f, .15f, .85f * a));
                Texto(new Rect(W * .5f - 220, H - 146, 440, 30), "LOGRO: " + logroMostrado.nombre, sTextoC, new Color(1f, .85f, .3f, a));
                Texto(new Rect(W * .5f - 220, H - 116, 440, 44), logroMostrado.desc + (logroMostrado.premio > 0 ? "  +$" + logroMostrado.premio : ""), sChico, new Color(1, 1, 1, a));
            }

            // velocidad
            Texto(new Rect(W * .5f - 80, H - 46, 160, 40), $"{Mathf.Abs(j.Velocidad) * 3.6f:0} km/h", sTextoC, new Color(1, 1, 1, .85f));
            // barra de equilibrio del agarre en barras y bardas
            if (j.EnAgarre)
            {
                var rb = new Rect(W * .5f - 230, H * .24f, 460, 34);
                Caja(new Rect(rb.x - 4, rb.y - 4, rb.width + 8, rb.height + 8), new Color(0, 0, 0, .55f));
                Caja(rb, new Color(.75f, .15f, .15f, .85f));
                Caja(new Rect(rb.x + rb.width * .2f, rb.y, rb.width * .6f, rb.height), new Color(.95f, .75f, .15f, .9f));
                Caja(new Rect(rb.x + rb.width * .38f, rb.y, rb.width * .24f, rb.height), new Color(.25f, .85f, .35f, .95f));
                float x = rb.center.x + Mathf.Clamp(j.Equilibrio, -1f, 1f) * rb.width * .5f;
                Caja(new Rect(x - 4, rb.y - 8, 8, rb.height + 16), Color.white);
                Texto(new Rect(rb.x, rb.y - 40, rb.width, 34), "EQUILIBRIO · gira el teléfono al lado contrario", sTextoC, Color.white);
            }
            else if (j.ImpulsoVisual > 0)
                Texto(new Rect(W * .5f - 160, H * .26f, 320, 50), "IMPULSO DE RAMPA", sGrande, new Color(.4f, .9f, 1f, Mathf.Clamp01(j.ImpulsoVisual)));
            if (!string.IsNullOrEmpty(juego.datos.credito)) Texto(new Rect(W * .5f - 250, H - 22, 500, 20), juego.datos.credito, sChico, new Color(1, 1, 1, .5f));
        }

        void Minimapa(Rect r)
        {
            var j = juego.jugador;
            Caja(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(0, 0, 0, .5f));
            float lado = Mathf.Max(lim.size.x, lim.size.z);
            float vista = 260f / lado;
            Vector2 uv = MapaUV(j.transform.position);
            GUI.DrawTextureWithTexCoords(r, tMapa, new Rect(uv.x - vista * .5f, uv.y - vista * .5f, vista, vista));
            // puntos
            void Punto(Vector3 p, Color c, float tam)
            {
                Vector2 u = MapaUV(p) - uv;
                Vector2 s = new Vector2(u.x / vista, -u.y / vista);
                if (Mathf.Abs(s.x) > .5f || Mathf.Abs(s.y) > .5f) { s = s / Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y)) * .48f; tam *= .8f; }
                var antes = GUI.color; GUI.color = c;
                GUI.DrawTexture(new Rect(r.center.x + s.x * r.width - tam * .5f, r.center.y + s.y * r.height - tam * .5f, tam, tam), tCirculo);
                GUI.color = antes;
            }
            void PuntoIcono(Vector3 p, string clave, float tam)
            {
                Vector2 u = MapaUV(p) - uv;
                Vector2 s2 = new Vector2(u.x / vista, -u.y / vista);
                if (Mathf.Abs(s2.x) > .5f || Mathf.Abs(s2.y) > .5f) { s2 = s2 / Mathf.Max(Mathf.Abs(s2.x), Mathf.Abs(s2.y)) * .46f; tam *= .8f; }
                GUI.DrawTexture(new Rect(r.center.x + s2.x * r.width - tam * .5f, r.center.y + s2.y * r.height - tam * .5f, tam, tam), Iconos.De(clave));
            }
            foreach (var l in juego.datos.lugares)
            {
                if ((l.pos - j.transform.position).magnitude > 150f) continue;
                string ic = Iconos.DeLugar(l.tipo);
                if (ic == null) continue;
                bool importante = ic == "hospital" || ic == "policia" || ic == "bomberos" || ic == "casa";
                PuntoIcono(l.pos, ic, importante ? 19 : (ic == "restaurante" || ic == "agua" ? 12 : 15));
            }
            // ruta del GPS
            var pts = juego.ruta != null ? juego.ruta.puntos : null;
            if (pts != null && pts.Count > 1)
            {
                GUI.BeginGroup(r);
                var mg = GUI.matrix;
                for (int i = 1; i < pts.Count; i++)
                {
                    Vector2 a = MapaUV(pts[i - 1]) - uv, b = MapaUV(pts[i]) - uv;
                    Vector2 pa = new Vector2(r.width * .5f + a.x / vista * r.width, r.height * .5f - a.y / vista * r.height);
                    Vector2 pb = new Vector2(r.width * .5f + b.x / vista * r.width, r.height * .5f - b.y / vista * r.height);
                    float largo = (pb - pa).magnitude;
                    if (largo < 1f) continue;
                    float angSeg = Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg;
                    GUI.matrix = mg;
                    GUIUtility.RotateAroundPivot(angSeg, (pa + r.position) * esc);
                    Caja(new Rect(pa.x, pa.y - 3f, largo, 6f), new Color(.2f, .85f, 1f, .95f));
                }
                GUI.matrix = mg;
                GUI.EndGroup();
            }
            var act = juego.actividades;
            if (act.entrega != null) PuntoIcono(act.entrega.Objetivo, act.entrega.recogido ? "entrega" : "recoger", 22);
            else { var om = act.OrigenMision(); if (om != null && !act.Ocupado) PuntoIcono(om.PuntoEntrega, "mision", 22); }
            if (act.activo != null && act.activo.tipo == TipoDesafio.Contrarreloj) PuntoIcono(act.activo.ruta[act.checkpoint], "checkpoint", 18);
            foreach (var de in act.desafios) if (de.conMarcador && (de.inicio - j.transform.position).magnitude < 150f) PuntoIcono(de.inicio, "desafio", 16);
            if (juego.destinoGPS.HasValue) PuntoIcono(juego.destinoGPS.Value, "destino", 20);
            foreach (var a in Trafico.Autos) if (a != null && a.Persiguiendo) PuntoIcono(a.transform.position, "peligro", 14);
            // jugador
            Vector3 f = j.AdelantePlano;
            float ang = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(ang, r.center * esc);
            GUI.DrawTexture(new Rect(r.center.x - 10, r.center.y - 10, 20, 20), tFlecha);
            GUI.matrix = m;
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Abrir(Panel.Mapa);
        }

        // ------------------------------------------------------------------ controles táctiles (en píxeles reales)

        void Controles_()
        {
            var j = juego.jugador;
            var antes = GUI.color;
            bool aire = !j.EnSuelo && j.estado == Jugador.Estado.Normal;
            // pedales: se iluminan alternados para marcar el ritmo
            bool tocaIzq = Controles.UltimoPedal > 0;
            Boton(Controles.PedalIzq, "PEDAL\nIZQ", Controles.PedalIzqPresionado, tocaIzq ? new Color(1f, .55f, .15f) : new Color(.6f, .6f, .65f));
            Boton(Controles.PedalDer, "PEDAL\nDER", Controles.PedalDerPresionado, !tocaIzq ? new Color(1f, .55f, .15f) : new Color(.6f, .6f, .65f));
            // ritmo
            var rp = Controles.PedalIzq;
            GUI.color = new Color(1f, .85f, .2f, .9f);
            GUI.DrawTexture(new Rect(rp.x, rp.y - 18, rp.width * Mathf.Clamp01(Controles.Pedal), 10), tBlanco);
            if (Controles.Freno) { GUI.color = new Color(1f, .3f, .3f); GUI.Label(new Rect(Screen.width * .5f - 100, Screen.height - 120, 200, 40), "FRENO", sEtiquetaBoton ?? GUI.skin.label); }
            if (Controles.ModoBotones)
            {
                float u = Mathf.Min(Screen.width, Screen.height);
                Vector2 c = Controles.PalancaActiva ? Controles.PalancaCentro : new Vector2(u * .5f, Screen.height - u * .55f);
                float rad = u * .11f;
                GUI.color = new Color(1, 1, 1, Controles.PalancaActiva ? .35f : .12f);
                GUI.DrawTexture(new Rect(c.x - rad, c.y - rad, rad * 2, rad * 2), tAnillo);
                Vector2 k = Controles.PalancaActiva ? Controles.PalancaPos : c;
                GUI.color = new Color(1, 1, 1, .4f);
                GUI.DrawTexture(new Rect(k.x - rad * .45f, k.y - rad * .45f, rad * .9f, rad * .9f), tCirculo);
                Boton(Controles.BotonSalto, "SALTO", false, new Color(1f, .5f, .12f));
            }
            else
            {
                // volante: muestra cuánto inclinas el teléfono
                float u = Mathf.Min(Screen.width, Screen.height) * .16f;
                var cv = new Vector2(Screen.width * .5f, Screen.height - u * .9f);
                var m = GUI.matrix;
                GUI.color = new Color(1, 1, 1, .25f);
                GUI.DrawTexture(new Rect(cv.x - u * .5f, cv.y - u * .5f, u, u), tAnillo);
                GUIUtility.RotateAroundPivot(Controles.InclinacionVista, cv);
                GUI.color = new Color(1f, .85f, .3f, .8f);
                GUI.DrawTexture(new Rect(cv.x - u * .06f, cv.y - u * .5f, u * .12f, u * .22f), tBlanco);
                GUI.matrix = m;
            }
            Boton(Controles.BotonTimbre, "RING", false, new Color(.9f, .9f, .9f));
            Boton(Controles.BotonCentrar, "CENTRAR", false, new Color(.4f, .7f, 1f));
            if (aire && !Progreso.D.tutorialControles)
            {
                GUI.color = new Color(1, 1, 1, .85f);
                GUI.Label(new Rect(Screen.width * .25f, Screen.height * .58f, Screen.width * .5f, 80),
                    "Desliza: ↑ mortal atrás · ↓ mortal adelante · ← → giro 360\nPellizca: sin manos · Abre: Superman · 2 dedos: barspin · Mantén: can-can", sEtiquetaBoton ?? GUI.skin.label);
            }
            GUI.color = antes;
        }

        GUIStyle sEtiquetaBoton;
        void Boton(Rect r, string etiqueta, bool presionado, Color col, bool activo = true)
        {
            if (sEtiquetaBoton == null) sEtiquetaBoton = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            sEtiquetaBoton.fontSize = Mathf.RoundToInt(r.width * .19f);
            col.a = activo ? (presionado ? .85f : .5f) : .18f;
            GUI.color = col;
            GUI.DrawTexture(r, tCirculo);
            GUI.color = new Color(1, 1, 1, activo ? .95f : .4f);
            GUI.Label(r, etiqueta, sEtiquetaBoton);
        }

        // ------------------------------------------------------------------ paneles

        Rect Ventana(float w, float h, string titulo)
        {
            Caja(new Rect(0, 0, W, H), new Color(0, 0, 0, .45f));
            var r = new Rect(W * .5f - w * .5f, H * .5f - h * .5f, w, h);
            GUI.Box(r, GUIContent.none, sCaja);
            Texto(new Rect(r.x, r.y + 10, r.width, 46), titulo, sTitulo, Color.white);
            return r;
        }

        bool BotonCerrar(Rect r)
        {
            return GUI.Button(new Rect(r.xMax - 64, r.y + 10, 54, 46), "X", sBotonChico);
        }

        void Pausa()
        {
            var r = Ventana(560, 640, "Pausa");
            float y = r.y + 70;
            void B(string t, System.Action a) { if (GUI.Button(new Rect(r.x + 40, y, r.width - 80, 48), t, sBoton)) a(); y += 54; }
            B("Continuar", Cerrar);
            B("Misiones de la historia", () => Abrir(Panel.Misiones));
            B("Desafíos y medallas", () => Abrir(Panel.Desafios));
            B("Logros", () => Abrir(Panel.Logros));
            B("Mapa", () => Abrir(Panel.Mapa));
            B("Ajustes", () => Abrir(Panel.Ajustes));
            B("Reaparecer en la calle", () => { juego.ReaparecerEnCalle(); Cerrar(); });
            B("Ir a casa", () => { juego.IrACasa(); Cerrar(); });
            if (juego.actividades.entrega != null) B("Cancelar pedido", () => { juego.actividades.CancelarEntrega(); Cerrar(); });
            if (juego.actividades.activo != null || juego.actividades.carrera) B("Cancelar desafío", () => { juego.actividades.CancelarDesafio(); Cerrar(); });
        }

        void MapaGrande()
        {
            float lado = H - 60;
            var r = new Rect(W * .5f - lado * .5f - 120, 30, lado, lado);
            if (r.x < 10) r.x = 10;
            Caja(new Rect(0, 0, W, H), new Color(0, 0, 0, .75f));
            GUI.DrawTexture(r, tMapa);
            // puntos que se pueden elegir como destino
            var elegibles = new List<(Vector3 p, string clave, string nombre)>();
            foreach (var l in juego.datos.lugares)
            {
                string ic = Iconos.DeLugar(l.tipo);
                if (ic == null) continue;
                elegibles.Add((l.pos, ic, string.IsNullOrEmpty(l.nombre) ? Iconos.Nombre(l.tipo) : l.nombre));
            }
            var act = juego.actividades;
            foreach (var de in act.desafios) if (de.conMarcador) elegibles.Add((de.inicio, "desafio", "Desafío: " + de.nombre));
            if (act.entrega != null) elegibles.Add((act.entrega.Objetivo, act.entrega.recogido ? "entrega" : "recoger", act.entrega.recogido ? "Entregar pedido" : "Recoger pedido"));
            else { var om = act.OrigenMision(); if (om != null) elegibles.Add((om.PuntoEntrega, "mision", "Misión: " + act.SiguienteMision.nombre)); }

            Rect Pos(Vector3 p, float tam)
            {
                Vector2 u = MapaUV(p);
                return new Rect(r.x + u.x * r.width - tam * .5f, r.y + (1 - u.y) * r.height - tam * .5f, tam, tam);
            }
            foreach (var e in elegibles)
            {
                bool grande = e.clave == "hospital" || e.clave == "policia" || e.clave == "bomberos" || e.clave == "casa" || e.clave == "mision" || e.clave == "entrega" || e.clave == "recoger";
                float tam = grande ? 30 : (e.clave == "restaurante" || e.clave == "agua" ? 16 : 22);
                GUI.DrawTexture(Pos(e.p, tam), Iconos.De(e.clave));
            }
            if (juego.destinoGPS.HasValue) GUI.DrawTexture(Pos(juego.destinoGPS.Value, 34), Iconos.De("destino"));
            // ruta actual
            var pts = juego.ruta != null ? juego.ruta.puntos : null;
            if (pts != null) foreach (var q in pts) { var antes = GUI.color; GUI.color = new Color(.2f, .85f, 1f); GUI.DrawTexture(Pos(q, 5), tCirculo); GUI.color = antes; }
            // jugador
            var pj = Pos(juego.jugador.transform.position, 26);
            Vector3 f = juego.jugador.AdelantePlano;
            var mg = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, pj.center * esc);
            GUI.DrawTexture(pj, tFlecha);
            GUI.matrix = mg;

            // tocar el mapa: elige el punto más cercano como destino del GPS
            var ev = Event.current;
            if (ev.type == EventType.MouseUp && r.Contains(ev.mousePosition))
            {
                float mejor = 34f; int k = -1;
                for (int n = 0; n < elegibles.Count; n++)
                {
                    float d = (Pos(elegibles[n].p, 1).center - ev.mousePosition).magnitude;
                    if (d < mejor) { mejor = d; k = n; }
                }
                if (k >= 0)
                {
                    if (elegibles[k].clave == "mision" || elegibles[k].clave == "entrega" || elegibles[k].clave == "recoger") juego.GpsALaMision();
                    else juego.ElegirDestino(elegibles[k].p, elegibles[k].nombre);
                    juego.Notificar("GPS: " + elegibles[k].nombre, new Color(.4f, .9f, 1f));
                    ev.Use();
                }
            }

            // panel lateral: destino y leyenda
            float lx = r.xMax + 16, ancho = W - lx - 12;
            if (ancho > 180)
            {
                float y = 30;
                Texto(new Rect(lx, y, ancho, 30), "GPS", sGrande, Color.white); y += 40;
                string actual = juego.gpsMision ? "Siguiendo la misión" : (juego.destinoGPS.HasValue ? "Hacia: " + juego.destinoNombre : "Apagado. Toca un icono del mapa.");
                Texto(new Rect(lx, y, ancho, 50), actual, sChico, new Color(.6f, .95f, 1f)); y += 50;
                if (GUI.Button(new Rect(lx, y, Mathf.Min(260, ancho), 46), "Ir a la misión", sBotonChico)) { juego.GpsALaMision(); }
                y += 52;
                if (GUI.Button(new Rect(lx, y, Mathf.Min(260, ancho), 46), "Apagar GPS", sBotonChico)) { juego.QuitarGps(); }
                y += 60;
                string[] ley = { "hospital", "policia", "bomberos", "farmacia", "casa", "escuela", "tienda_ropa", "tienda_bicis", "tienda_accesorios", "mercado", "restaurante", "agua", "skatepark", "mision", "recoger", "entrega", "desafio" };
                foreach (var c in ley)
                {
                    if (y > H - 80) break;
                    GUI.DrawTexture(new Rect(lx, y, 24, 24), Iconos.De(c));
                    string nom = c == "mision" ? "Misión" : c == "recoger" ? "Recoger pedido" : c == "entrega" ? "Entregar pedido" : c == "desafio" ? "Desafío" : Iconos.Nombre(c);
                    Texto(new Rect(lx + 30, y - 2, ancho - 30, 28), nom, sChico, Color.white);
                    y += 27;
                }
            }
            Texto(new Rect(10, H - 40, 500, 36), juego.datos.nombreCiudad, sTexto, Color.white);
            if (GUI.Button(new Rect(W - 140, H - 66, 120, 50), "Cerrar", sBoton)) Cerrar();
        }

        void Telefono()
        {
            var r = Ventana(720, 600, "Pedal Express · Pedidos");
            if (BotonCerrar(r)) { Cerrar(); return; }
            var act = juego.actividades;
            float y = r.y + 70;
            if (Progreso.D.mision < 1)
            {
                Texto(new Rect(r.x + 30, y, r.width - 60, 120), "Completa la misión «Primer turno» para desbloquear los pedidos libres. Busca el marcador amarillo.", sTexto, Color.white);
                return;
            }
            if (act.entrega != null)
            {
                Texto(new Rect(r.x + 30, y, r.width - 60, 60), "Pedido en curso: " + act.entrega.titulo, sTexto, Color.white);
                if (GUI.Button(new Rect(r.x + 30, y + 70, 260, 48), "Cancelar pedido", sBotonChico)) { act.CancelarEntrega(); Cerrar(); }
                return;
            }
            if (act.activo != null || act.carrera) { Texto(new Rect(r.x + 30, y, r.width - 60, 60), "Termina el desafío antes de aceptar pedidos.", sTexto, Color.white); return; }
            foreach (var e in act.ofertasTelefono)
            {
                Caja(new Rect(r.x + 20, y, r.width - 40, 140), new Color(1, 1, 1, .06f));
                Texto(new Rect(r.x + 34, y + 6, r.width - 240, 70), e.titulo, sTexto, Color.white);
                float dist = Vector3.Distance(e.origen.pos, e.destinos[0].pos);
                Texto(new Rect(r.x + 34, y + 80, r.width - 240, 50), $"{dist:0} m · {e.limite:0} s · ${e.paga}", sChico, new Color(1f, .85f, .4f));
                if (GUI.Button(new Rect(r.xMax - 200, y + 40, 170, 60), "Aceptar", sBoton)) { act.AceptarOferta(e); Cerrar(); return; }
                y += 150;
            }
            if (GUI.Button(new Rect(r.x + 30, r.yMax - 60, 220, 46), "Otros pedidos", sBotonChico)) act.GenerarOfertas();
        }

        void Tienda()
        {
            var r = Ventana(Mathf.Min(W - 40, 980), 660, tienda.nombre);
            if (BotonCerrar(r)) { Cerrar(); return; }
            Texto(new Rect(r.x + 24, r.y + 14, 260, 40), "$ " + Progreso.D.dinero.ToString("N0"), sGrande, new Color(.5f, 1f, .5f));
            var lista = Catalogo.DeTienda(tienda.tipo);
            if (tienda.tipo == "tienda_bicis") lista.Insert(0, Catalogo.Buscar("bici_urbana"));
            var vista = new Rect(r.x + 10, r.y + 64, r.width - 20, r.height - 74);
            float alto = 122;
            scroll.y = Mathf.Min(scroll.y, Mathf.Max(0, lista.Count * alto - vista.height));
            GUI.BeginGroup(vista);
            float y = -scroll.y;
            foreach (var a in lista)
            {
                if (y > -alto && y < vista.height)
                {
                    Caja(new Rect(10, y + 4, vista.width - 20, alto - 8), new Color(1, 1, 1, .05f));
                    var antes = GUI.color; GUI.color = a.cat == Categoria.Bici ? Catalogo.ColoresBici[Progreso.D.colorBici] : a.color;
                    GUI.DrawTexture(new Rect(22, y + 22, 66, 66), tCirculo); GUI.color = antes;
                    Texto(new Rect(104, y + 8, vista.width - 360, 34), a.nombre, sTexto, Color.white);
                    string desc = a.desc;
                    if (a.cat == Categoria.Bici) desc += $"\nVel {a.vel * 3.6f:0} km/h · Salto x{a.salto:0.0#} · Trucos x{a.trucos:0.0#} · Aterrizaje {a.aterrizaje:0}°";
                    Texto(new Rect(104, y + 40, vista.width - 360, 76), desc, sChico, new Color(.85f, .85f, .9f));
                    Rect b = new Rect(vista.width - 240, y + 30, 210, 60);
                    if (a.cat == Categoria.Consumible)
                    {
                        if (GUI.Button(b, $"Comprar ${a.precio}  ({Progreso.Consumibles(a.id)}/3)", sBotonChico)) juego.Comprar(a);
                    }
                    else if (!Progreso.Tiene(a.id)) { if (GUI.Button(b, "Comprar $" + a.precio.ToString("N0"), sBoton)) juego.Comprar(a); }
                    else if (a.cat == Categoria.Accesorio) Texto(b, "Comprado", sTextoC, new Color(.5f, 1f, .5f));
                    else if (juego.Equipado(a)) Texto(b, "Equipado", sTextoC, new Color(.5f, 1f, .5f));
                    else if (GUI.Button(b, "Usar", sBotonChico)) juego.Equipar(a);
                }
                y += alto;
            }
            GUI.EndGroup();
        }

        void Casa()
        {
            var r = Ventana(Mathf.Min(W - 40, 980), 660, "Tu casa");
            if (BotonCerrar(r)) { Cerrar(); return; }
            string[] pest = { "Armario", "Garaje", "Dormir" };
            for (int i = 0; i < 3; i++)
                if (GUI.Button(new Rect(r.x + 24 + i * 170, r.y + 66, 160, 46), pest[i], i == pestanaCasa ? sBoton : sBotonChico)) { pestanaCasa = i; scroll = Vector2.zero; }
            var vista = new Rect(r.x + 10, r.y + 124, r.width - 20, r.height - 134);
            if (pestanaCasa == 2)
            {
                Texto(new Rect(vista.x + 20, vista.y, vista.width - 40, 60), "Hora actual: " + juego.tiempo.Reloj + ". Dormir guarda la partida.", sTexto, Color.white);
                if (GUI.Button(new Rect(vista.x + 20, vista.y + 70, 380, 60), "Dormir hasta las 8:00", sBoton)) { juego.tiempo.hora = 8f; juego.tiempo.Aplicar(); juego.agua = juego.capacidad; Progreso.D.hora = 8f; Progreso.Guardar(); Cerrar(); }
                if (GUI.Button(new Rect(vista.x + 20, vista.y + 140, 380, 60), "Esperar a la noche (21:00)", sBoton)) { juego.tiempo.hora = 21f; juego.tiempo.Aplicar(); Progreso.D.hora = 21f; Progreso.Guardar(); Cerrar(); }
                if (GUI.Button(new Rect(vista.x + 20, vista.y + 210, 380, 60), "Guardar partida", sBotonChico)) { Progreso.D.hora = juego.tiempo.hora; Progreso.Guardar(); juego.Notificar("Partida guardada", Color.white); }
                return;
            }
            var lista = new List<Articulo>();
            foreach (var a in Catalogo.Todos)
            {
                if (!Progreso.Tiene(a.id)) continue;
                if (pestanaCasa == 0 && (a.cat == Categoria.Casco || a.cat == Categoria.Playera || a.cat == Categoria.Pantalon || a.cat == Categoria.Tenis || a.cat == Categoria.Mochila)) lista.Add(a);
                if (pestanaCasa == 1 && a.cat == Categoria.Bici) lista.Add(a);
            }
            GUI.BeginGroup(vista);
            float y = -scroll.y;
            // tono de piel o color de bici
            Texto(new Rect(20, y + 4, 300, 34), pestanaCasa == 0 ? "Tono de piel:" : "Color de la bici:", sTexto, Color.white);
            var colores = pestanaCasa == 0 ? Catalogo.TonosPiel : Catalogo.ColoresBici;
            for (int i = 0; i < colores.Length; i++)
            {
                var cr = new Rect(230 + i * 62, y, 54, 54);
                var antes = GUI.color; GUI.color = colores[i]; GUI.DrawTexture(cr, tCirculo); GUI.color = antes;
                bool sel = pestanaCasa == 0 ? Progreso.D.piel == i : Progreso.D.colorBici == i;
                if (sel) GUI.DrawTexture(new Rect(cr.x - 4, cr.y - 4, cr.width + 8, cr.height + 8), tAnillo);
                if (GUI.Button(cr, GUIContent.none, GUIStyle.none))
                {
                    if (pestanaCasa == 0) Progreso.D.piel = i; else Progreso.D.colorBici = i;
                    juego.AplicarEquipo(); Progreso.Guardar();
                }
            }
            y += 70;
            float alto = 70;
            scroll.y = Mathf.Min(scroll.y, Mathf.Max(0, 70 + lista.Count * alto - vista.height));
            foreach (var a in lista)
            {
                var antes = GUI.color; GUI.color = a.cat == Categoria.Bici ? Catalogo.ColoresBici[Progreso.D.colorBici] : a.color;
                GUI.DrawTexture(new Rect(20, y + 10, 46, 46), tCirculo); GUI.color = antes;
                Texto(new Rect(80, y + 16, vista.width - 360, 34), Categoria_(a.cat) + ": " + a.nombre, sTexto, Color.white);
                Rect b = new Rect(vista.width - 230, y + 8, 200, 52);
                if (juego.Equipado(a)) Texto(b, "Puesto", sTextoC, new Color(.5f, 1f, .5f));
                else if (GUI.Button(b, "Ponerme", sBotonChico)) juego.Equipar(a);
                y += alto;
            }
            GUI.EndGroup();
        }

        static string Categoria_(Categoria c)
        {
            switch (c)
            {
                case Categoria.Casco: return "Cabeza";
                case Categoria.Playera: return "Torso";
                case Categoria.Pantalon: return "Piernas";
                case Categoria.Tenis: return "Pies";
                case Categoria.Mochila: return "Mochila";
                case Categoria.Bici: return "Bici";
                default: return "";
            }
        }

        void Oferta_()
        {
            if (oferta == null) { Cerrar(); return; }
            var r = Ventana(Mathf.Min(W - 40, 820), 560, oferta.titulo);
            Caja(new Rect(r.x, r.y, r.width, 6), oferta.color);
            Texto(new Rect(r.x + 34, r.y + 70, r.width - 68, r.height - 160), oferta.texto, sTexto, Color.white);
            bool hayNo = !string.IsNullOrEmpty(oferta.no);
            float bw = hayNo ? (r.width - 100) * .5f : r.width - 68;
            if (GUI.Button(new Rect(r.x + 34, r.yMax - 80, bw, 60), oferta.si, sBoton))
            {
                var o = oferta; oferta = null; Cerrar(); o.aceptar?.Invoke();
            }
            if (hayNo && GUI.Button(new Rect(r.x + 66 + bw, r.yMax - 80, bw, 60), oferta.no, sBotonChico))
            {
                var o = oferta; oferta = null; Cerrar(); o.rechazar?.Invoke();
            }
        }

        void Resultado_()
        {
            if (resultado == null) { Cerrar(); return; }
            var r = Ventana(640, 540, resultado.titulo);
            float y = r.y + 70;
            if (resultado.medalla != Medalla.Ninguna)
            {
                var antes = GUI.color; GUI.color = Progreso.ColorMedalla(resultado.medalla);
                GUI.DrawTexture(new Rect(r.center.x - 60, y, 120, 120), tCirculo); GUI.color = antes;
                Texto(new Rect(r.x, y + 124, r.width, 40), Progreso.NombreMedalla(resultado.medalla).ToUpper(), sTitulo, Progreso.ColorMedalla(resultado.medalla));
                y += 170;
            }
            foreach (var l in resultado.lineas) { Texto(new Rect(r.x + 30, y, r.width - 60, 34), l, sTextoC, Color.white); y += 34; }
            if (resultado.dinero > 0) Texto(new Rect(r.x, y + 6, r.width, 44), "+$" + resultado.dinero, sTitulo, new Color(.5f, 1f, .5f));
            if (GUI.Button(new Rect(r.x + 60, r.yMax - 76, r.width - 120, 58), "Continuar", sBoton)) { resultado = null; Cerrar(); }
        }

        void Misiones()
        {
            var r = Ventana(Mathf.Min(W - 40, 860), 640, "Historia");
            if (BotonCerrar(r)) { Abrir(Panel.Pausa); return; }
            var h = juego.actividades.historia;
            var vista = new Rect(r.x + 10, r.y + 66, r.width - 20, r.height - 76);
            scroll.y = Mathf.Min(scroll.y, Mathf.Max(0, h.Count * 56 - vista.height));
            GUI.BeginGroup(vista);
            float y = -scroll.y;
            for (int i = 0; i < h.Count; i++)
            {
                var m = Progreso.MedallaDe("mision_" + i);
                string estado = i < Progreso.D.mision ? Progreso.NombreMedalla(m) : (i == Progreso.D.mision ? "SIGUIENTE" : "bloqueada");
                Color c = i < Progreso.D.mision ? Progreso.ColorMedalla(m) : (i == Progreso.D.mision ? new Color(1f, .85f, .3f) : new Color(.5f, .5f, .55f));
                Texto(new Rect(20, y, vista.width - 260, 50), h[i].nombre, sTexto, i <= Progreso.D.mision ? Color.white : new Color(.6f, .6f, .65f));
                Texto(new Rect(vista.width - 240, y, 220, 50), estado, sTexto, c);
                y += 56;
            }
            GUI.EndGroup();
        }

        void Desafios()
        {
            var r = Ventana(Mathf.Min(W - 40, 900), 640, "Desafíos y medallas");
            if (BotonCerrar(r)) { Abrir(Panel.Pausa); return; }
            var lista = juego.actividades.desafios;
            int[] cuenta = new int[5];
            var vista = new Rect(r.x + 10, r.y + 66, r.width - 20, r.height - 76);
            scroll.y = Mathf.Min(scroll.y, Mathf.Max(0, lista.Count * 62 + 60 - vista.height));
            GUI.BeginGroup(vista);
            float y = -scroll.y;
            foreach (var de in lista)
            {
                var m = Progreso.MedallaDe(de.id);
                cuenta[(int)m]++;
                var antes = GUI.color; GUI.color = Progreso.ColorMedalla(m);
                GUI.DrawTexture(new Rect(18, y + 8, 40, 40), tCirculo); GUI.color = antes;
                Texto(new Rect(72, y + 2, vista.width - 360, 34), de.nombre, sTexto, Color.white);
                Texto(new Rect(72, y + 32, vista.width - 360, 26), de.conMarcador ? "Marcador morado en el mapa" : "Se activa solo", sChico, new Color(.7f, .7f, .75f));
                Texto(new Rect(vista.width - 280, y + 10, 260, 40), m == Medalla.Ninguna ? "—" : Progreso.NombreMedalla(m) + " · " + de.Formato(Progreso.MejorDe(de.id, 0)), sTexto, Progreso.ColorMedalla(m));
                y += 62;
            }
            Texto(new Rect(20, y + 10, vista.width - 40, 40), $"Bronce {cuenta[1]} · Plata {cuenta[2]} · Oro {cuenta[3]} · Diamante {cuenta[4]}", sTexto, new Color(1f, .85f, .4f));
            GUI.EndGroup();
        }

        void Logros_()
        {
            var r = Ventana(Mathf.Min(W - 40, 900), 640, $"Logros ({Progreso.D.logros.Count}/{Logros.Todos.Count})");
            if (BotonCerrar(r)) { Abrir(Panel.Pausa); return; }
            var vista = new Rect(r.x + 10, r.y + 66, r.width - 20, r.height - 76);
            scroll.y = Mathf.Min(scroll.y, Mathf.Max(0, Logros.Todos.Count * 62 - vista.height));
            GUI.BeginGroup(vista);
            float y = -scroll.y;
            foreach (var l in Logros.Todos)
            {
                bool ok = Progreso.D.logros.Contains(l.id);
                var antes = GUI.color; GUI.color = ok ? new Color(1f, .82f, .25f) : new Color(.3f, .3f, .33f);
                GUI.DrawTexture(new Rect(18, y + 8, 40, 40), tCirculo); GUI.color = antes;
                Texto(new Rect(72, y + 2, vista.width - 100, 34), l.nombre + (l.premio > 0 ? "  ($" + l.premio + ")" : ""), sTexto, ok ? Color.white : new Color(.65f, .65f, .7f));
                Texto(new Rect(72, y + 32, vista.width - 100, 26), l.desc, sChico, new Color(.75f, .75f, .8f));
                y += 62;
            }
            GUI.EndGroup();
        }

        void Escena()
        {
            var sec = juego.secuencias;
            Caja(new Rect(0, 0, W, 70), new Color(0, 0, 0, .55f));
            Caja(new Rect(0, H - 90, W, 90), new Color(0, 0, 0, .55f));
            if (!string.IsNullOrEmpty(sec.texto)) Texto(new Rect(40, H - 80, W - 80, 50), sec.texto, sTitulo, Color.white);
            Texto(new Rect(W - 300, 20, 280, 30), "Toca para saltar ▶", sChico, new Color(1, 1, 1, .7f));
            if (!string.IsNullOrEmpty(sec.telefono))
            {
                var r = new Rect(W - 330, 90, 260, 430);
                Caja(r, new Color(.05f, .05f, .07f, .95f));
                Caja(new Rect(r.x + 12, r.y + 40, r.width - 24, r.height - 80), new Color(.92f, .95f, .97f, 1f));
                Caja(new Rect(r.x + 12, r.y + 40, r.width - 24, 50), new Color(1f, .45f, .1f));
                Texto(new Rect(r.x + 20, r.y + 48, r.width - 40, 34), "Pedal Express", sTextoC, Color.white);
                var st = new GUIStyle(sTexto) { fontSize = 20 }; st.normal.textColor = new Color(.15f, .15f, .2f);
                GUI.Label(new Rect(r.x + 24, r.y + 100, r.width - 48, r.height - 150), sec.telefono, st);
            }
            if (sec.fundido > 0) Caja(new Rect(0, 0, W, H), new Color(0, 0, 0, sec.fundido));
        }

        void Mochila()
        {
            var r = Ventana(Mathf.Min(W - 40, 860), 620, "Tu mochila");
            if (BotonCerrar(r)) { Cerrar(); return; }
            float y = r.y + 70;
            var e = juego.actividades.entrega;
            Caja(new Rect(r.x + 20, y, r.width - 40, 120), new Color(1, 1, 1, .06f));
            if (e != null && e.recogido)
            {
                Texto(new Rect(r.x + 34, y + 8, r.width - 300, 34), "Pedido: " + e.titulo, sTexto, Color.white);
                Texto(new Rect(r.x + 34, y + 44, r.width - 300, 30), $"Estado {e.condicion:0} % · quedan {e.restante:0} s", sChico, new Color(1f, .85f, .4f));
                if (GUI.Button(new Rect(r.xMax - 260, y + 30, 220, 60), "Comérmelo", sBotonChico))
                {
                    MostrarOferta(new Oferta { titulo = "¿Te comes el pedido?", texto = "Recuperas energía y un poco de salud, pero el pedido se pierde y no te lo pagan.", si = "Sí, tengo hambre", no = "Mejor no",
                        aceptar = () => juego.ComerPedido() });
                    return;
                }
            }
            else Texto(new Rect(r.x + 34, y + 40, r.width - 68, 40), e != null ? "Todavía no recoges el pedido." : "No llevas ningún pedido.", sTexto, new Color(.8f, .8f, .85f));
            y += 136;
            Texto(new Rect(r.x + 34, y, 300, 30), $"Salud {juego.salud:0}/100   ·   Energía {juego.energia:0}/100   ·   Agua {juego.agua:0} ml", sChico, Color.white);
            y += 36;
            foreach (var id in new[] { "vendaje", "botiquin", "barra", "barra_farm", "isotonica", "agua_botella", "kit_parches" })
            {
                int n = Progreso.Consumibles(id);
                var a = Catalogo.Buscar(id);
                if (a == null) continue;
                Texto(new Rect(r.x + 34, y + 8, r.width - 320, 34), $"{a.nombre}  x{n}", sTexto, n > 0 ? Color.white : new Color(.55f, .55f, .6f));
                if (n > 0 && GUI.Button(new Rect(r.xMax - 230, y, 190, 46), "Usar", sBotonChico)) { juego.UsarConsumible(id); if (id == "barra" || id == "barra_farm") Cerrar(); }
                y += 52;
            }
        }

        void Ajustes()
        {
            var r = Ventana(700, 730, "Ajustes");
            if (BotonCerrar(r)) { Abrir(Panel.Pausa); return; }
            float y = r.y + 80;
            if (GUI.Button(new Rect(r.x + 40, y, (r.width - 100) * .5f, 52), "Control: " + (Controles.ModoBotones ? "Botones" : "Giroscopio"), sBotonChico))
            { Controles.ModoBotones = !Controles.ModoBotones || !Controles.HaySensor; Progreso.D.modoBotones = Controles.ModoBotones; Progreso.Guardar(); }
            if (GUI.Button(new Rect(r.x + 60 + (r.width - 100) * .5f, y, (r.width - 100) * .5f, 52), "Invertir giro: " + (Controles.InvertirGiro ? "SÍ" : "NO"), sBotonChico))
            { Controles.InvertirGiro = !Controles.InvertirGiro; Progreso.D.invertirGiro = Controles.InvertirGiro; Progreso.Guardar(); }
            y += 62;
            Texto(new Rect(r.x + 40, y, 200, 40), "Sensibilidad", sTexto, Color.white);
            float sen = GUI.HorizontalSlider(new Rect(r.x + 220, y + 14, r.width - 270, 30), Controles.Sensibilidad, .5f, 2f);
            if (Mathf.Abs(sen - Controles.Sensibilidad) > .001f) { Controles.Sensibilidad = sen; Progreso.D.sensibilidad = sen; }
            y += 50;
            Texto(new Rect(r.x + 40, y, 200, 40), "Volumen", sTexto, Color.white);
            float vol = GUI.HorizontalSlider(new Rect(r.x + 220, y + 14, r.width - 270, 30), Progreso.D.volumen, 0f, 1f);
            if (Mathf.Abs(vol - Progreso.D.volumen) > .001f) { Progreso.D.volumen = vol; Sonidos.Volumen = vol; }
            y += 60;
            Texto(new Rect(r.x + 40, y, 200, 40), "Calidad", sTexto, Color.white);
            string[] q = { "Baja", "Media", "Alta" };
            for (int i = 0; i < 3; i++)
                if (GUI.Button(new Rect(r.x + 220 + i * 140, y, 130, 48), q[i], Progreso.D.calidad == i ? sBoton : sBotonChico)) { Progreso.D.calidad = i; juego.AplicarCalidad(); Progreso.Guardar(); }
            y += 66;
            if (GUI.Button(new Rect(r.x + 40, y, r.width - 80, 52), "Vibración al chocar: " + (Progreso.D.vibracion ? "SÍ" : "NO"), sBotonChico))
            { Progreso.D.vibracion = !Progreso.D.vibracion; Progreso.Guardar(); if (Progreso.D.vibracion) Juego.Vibrar(); }
            y += 70;
            if (!confirmarBorrar) { if (GUI.Button(new Rect(r.x + 40, y, r.width - 80, 52), "Borrar progreso", sBotonChico)) confirmarBorrar = true; }
            else if (GUI.Button(new Rect(r.x + 40, y, r.width - 80, 52), "¿Seguro? Toca otra vez para borrar todo", sBoton))
            { Progreso.Borrar(); juego.AplicarEquipo(); confirmarBorrar = false; juego.Notificar("Progreso borrado", Color.white); }
            y += 76;
            string cred = "Pedal Express — hecho con Forja3D.\nCiudad: " + juego.datos.nombreCiudad + (string.IsNullOrEmpty(juego.datos.credito) ? " (generada por código)" : "\n" + juego.datos.credito);
            Texto(new Rect(r.x + 40, y, r.width - 80, 120), cred, sChico, new Color(.8f, .8f, .85f));
        }
    }
}
