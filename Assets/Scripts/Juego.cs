using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cromacorre
{
    /// <summary>
    /// Controlador del juego: carga niveles, construye la torre, mueve al corredor con las reglas de Motor,
    /// lee los deslizamientos, maneja la cámara, la muerte, los puntos de control y la meta.
    /// </summary>
    public class Juego : MonoBehaviour
    {
        enum Estado { Portada, Listo, Corriendo, Muerto, Ganado, Fin }

        const float Altura = 0.3f;          // altura del centro del cuerpo sobre la superficie
        const float VidaOrden = 0.45f;      // segundos que una orden espera a poder cumplirse
        const string ClaveProgreso = "cromacorre_nivel";

        Recursos rec;
        Interfaz ui;
        Sonidos son;
        Camera cam;
        TextAsset[] niveles;
        int indice;
        Mapa mapa;
        Transform raizNivel;
        Estado estado;
        float tiempoCorriendo;

        // Corredor
        Transform corredor, cuerpo;
        Material matLiquido;
        TrailRenderer estela;
        Pose pose;
        int color, llaves;
        Movimiento mov;
        bool moviendo;
        float t, velocidad, factorPaso = 1f;
        Vector3 pA, pC, pB;
        Quaternion rA, rB;
        Entrada pendiente;
        float pendienteHasta;

        // Punto de control
        Pose ctrlPose;
        int ctrlColor;

        // Materiales y animaciones
        readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        readonly List<Animado> animados = new List<Animado>();
        readonly List<Mancha> manchas = new List<Mancha>();
        float orbita;

        // Toques
        bool tocando, gestoHecho;
        Vector2 toqueInicio;

        class Animado { public Transform tr; public Vector3 basePos, arriba; public float fase; public bool gira, flota; }

        class Mancha
        {
            public Transform tr;
            public Vector3Int celda, n, dir;
            public Vector3 desde, hasta;
            public float t;
        }

        // ------------------------------------------------------------------ Arranque

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            rec = FindFirstObjectByType<Recursos>();
            if (rec == null) rec = new GameObject("Recursos").AddComponent<Recursos>();
            niveles = rec.niveles;
            if (niveles == null || niveles.Length == 0) niveles = Resources.LoadAll<TextAsset>("Niveles");

            cam = Camera.main;
            if (cam == null) cam = new GameObject("Camara") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.11f, 0.19f);
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;

            if (FindFirstObjectByType<Light>() == null)
            {
                var luz = new GameObject("Sol").AddComponent<Light>();
                luz.type = LightType.Directional;
                luz.intensity = 1.1f;
                luz.color = new Color(1f, 0.97f, 0.9f);
                luz.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
                luz.shadows = LightShadows.None;
            }

            son = cam.gameObject.AddComponent<Sonidos>();
            ui = gameObject.AddComponent<Interfaz>();
            ui.Construir(rec.logo);
            CrearCorredor();
        }

        void Start()
        {
            indice = Mathf.Clamp(PlayerPrefs.GetInt(ClaveProgreso, 0), 0, Mathf.Max(0, niveles.Length - 1));
            if (niveles.Length == 0)
            {
                Debug.LogError("[Forja3D] Cromacorre: no hay niveles.");
                ui.MostrarMensaje("Sin niveles", "Revisa Assets/Cromacorre/Niveles");
                return;
            }
            CargarNivel(indice);
            estado = Estado.Portada;
            ui.Portada(true);
            ui.Juego(false);
        }

        // ------------------------------------------------------------------ Materiales

        Material Mat(string clave, Material baseM, Color c, float patron = 0f, float bordes = 1f, float brillo = 0f)
        {
            if (mats.TryGetValue(clave, out var m)) return m;
            m = new Material(baseM) { enableInstancing = true };
            m.SetColor("_Color", c);
            if (m.HasProperty("_Patron")) m.SetFloat("_Patron", patron);
            if (m.HasProperty("_Bordes")) m.SetFloat("_Bordes", bordes);
            if (m.HasProperty("_Brillo")) m.SetFloat("_Brillo", brillo);
            mats[clave] = m;
            return m;
        }

        Material MatBloque(int c) => Mat("bloque" + c, rec.Solido,
            c == Colores.Cristal ? new Color(0.74f, 0.9f, 0.98f) : Colores.Tono(c), Mathf.Max(0, c));

        // ------------------------------------------------------------------ Construcción del nivel

        void CargarNivel(int i)
        {
            StopAllCoroutines();
            if (raizNivel != null) Destroy(raizNivel.gameObject);
            animados.Clear();
            manchas.Clear();
            indice = i;
            try { mapa = Mapa.Leer(niveles[i].text); }
            catch (System.Exception e)
            {
                Debug.LogError("[Forja3D] Nivel " + niveles[i].name + " inválido: " + e.Message);
                ui.MostrarMensaje("Nivel con errores", e.Message);
                return;
            }
            raizNivel = new GameObject("Nivel " + mapa.datos.titulo).transform;

            foreach (var kv in mapa.bloques) CrearBloque(kv.Key, kv.Value);
            foreach (var kv in mapa.celdas) CrearCelda(kv.Key, kv.Value);
            foreach (var p in mapa.manchas) CrearMancha(p);

            pose = new Pose(mapa.inicio, Vector3Int.up, mapa.direccionInicial);
            color = Colores.Cristal;
            llaves = 0;
            ctrlPose = pose;
            ctrlColor = color;
            velocidad = Mathf.Max(0.8f, mapa.datos.velocidad);
            moviendo = false;
            pendiente = Entrada.Ninguna;
            ColocarCorredor();
            AplicarColor(color, false);
            ui.Nivel(mapa.datos.titulo, mapa.datos.pista);
            ui.Llaves(0, mapa.llavesTotales);
            ui.ColorActual(color);
            SeguirCamara(true);
        }

        GameObject Primitiva(PrimitiveType tipo, string nombre, Transform padre)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(padre, false);
            return go;
        }

        void CrearBloque(Vector3Int p, Bloque b)
        {
            var go = Primitiva(PrimitiveType.Cube, "Bloque", raizNivel);
            go.transform.position = p;
            var r = go.GetComponent<Renderer>();
            switch (b.tipo)
            {
                case TipoBloque.Normal:
                    r.sharedMaterial = MatBloque(b.color);
                    break;
                case TipoBloque.Neutro:
                    r.sharedMaterial = Mat("neutro", rec.Solido, Colores.Tono(Colores.Neutro));
                    break;
                case TipoBloque.Puerta:
                    r.sharedMaterial = Mat("puerta" + b.color, rec.Solido, Colores.Tono(b.color), b.color, 0.4f, 0.3f);
                    go.transform.localScale = Vector3.one * 0.82f;
                    var marco = Primitiva(PrimitiveType.Cube, "Marco", go.transform);
                    marco.transform.localScale = new Vector3(1.22f, 1.22f, 0.3f);
                    marco.GetComponent<Renderer>().sharedMaterial = Mat("marco", rec.Solido, new Color(0.3f, 0.3f, 0.36f));
                    animados.Add(new Animado { tr = go.transform, basePos = p, arriba = Vector3.up, fase = p.x + p.z });
                    break;
                case TipoBloque.Cerrojo:
                    r.sharedMaterial = Mat("cerrojo", rec.Solido, new Color(0.24f, 0.22f, 0.3f), 0f, 1f, 0.05f);
                    var oro = Primitiva(PrimitiveType.Sphere, "Ojo", go.transform);
                    oro.transform.localScale = Vector3.one * 0.42f;
                    oro.GetComponent<Renderer>().sharedMaterial = Mat("oro", rec.Solido, new Color(1f, 0.78f, 0.25f), 0f, 0f, 0.45f);
                    break;
            }
            b.objeto = go;
        }

        /// <summary>Normal de la superficie más cercana a una celda vacía (para orientar objetos).</summary>
        Vector3Int ArribaDe(Vector3Int p)
        {
            Vector3Int[] dirs = { Vector3Int.down, Vector3Int.up, Vector3Int.left, Vector3Int.right, Vector3Int.back, Vector3Int.forward };
            foreach (var d in dirs) if (mapa.HayBloque(p + d)) return d * -1;
            return Vector3Int.up;
        }

        void CrearCelda(Vector3Int p, Celda c)
        {
            Vector3 arriba = ArribaDe(p);
            Vector3 suelo = (Vector3)p - arriba * 0.5f;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, arriba);
            var raiz = new GameObject(c.tipo.ToString()).transform;
            raiz.SetParent(raizNivel, false);
            raiz.SetPositionAndRotation(suelo, rot);
            c.objeto = raiz.gameObject;

            switch (c.tipo)
            {
                case TipoCelda.Meta:
                {
                    var haz = Primitiva(PrimitiveType.Cylinder, "Haz", raiz);
                    haz.transform.localScale = new Vector3(0.75f, 1.4f, 0.75f);
                    haz.transform.localPosition = Vector3.up * 1.4f;
                    var mh = Mat("haz", rec.Brillo, new Color(1f, 1f, 0.85f, 0.28f));
                    mh.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                    haz.GetComponent<Renderer>().sharedMaterial = mh;
                    var aro = Primitiva(PrimitiveType.Cylinder, "Aro", raiz);
                    aro.transform.localScale = new Vector3(0.9f, 0.03f, 0.9f);
                    aro.transform.localPosition = Vector3.up * 0.04f;
                    aro.GetComponent<Renderer>().sharedMaterial = Mat("oro", rec.Solido, new Color(1f, 0.78f, 0.25f), 0f, 0f, 0.45f);
                    animados.Add(new Animado { tr = haz.transform, gira = true, fase = 0 });
                    break;
                }
                case TipoCelda.Tinta:
                {
                    var gota = Primitiva(PrimitiveType.Sphere, "Gota", raiz);
                    gota.transform.localScale = Vector3.one * 0.36f;
                    gota.transform.localPosition = Vector3.up * 0.4f;
                    gota.GetComponent<Renderer>().sharedMaterial = Mat("tinta" + c.color, rec.Solido, Colores.Tono(c.color), c.color, 0f, 0.35f);
                    var charco = Primitiva(PrimitiveType.Cylinder, "Charco", raiz);
                    charco.transform.localScale = new Vector3(0.7f, 0.01f, 0.7f);
                    charco.transform.localPosition = Vector3.up * 0.015f;
                    charco.GetComponent<Renderer>().sharedMaterial = gota.GetComponent<Renderer>().sharedMaterial;
                    animados.Add(new Animado { tr = gota.transform, basePos = gota.transform.localPosition, flota = true, fase = p.x * 1.3f + p.z });
                    break;
                }
                case TipoCelda.Limpiador:
                {
                    var burbuja = Primitiva(PrimitiveType.Sphere, "Burbuja", raiz);
                    burbuja.transform.localScale = Vector3.one * 0.45f;
                    burbuja.transform.localPosition = Vector3.up * 0.42f;
                    burbuja.GetComponent<Renderer>().sharedMaterial = Mat("limpiador", rec.Vidrio, new Color(0.8f, 0.95f, 1f, 0.25f));
                    animados.Add(new Animado { tr = burbuja.transform, basePos = burbuja.transform.localPosition, flota = true, fase = p.z });
                    break;
                }
                case TipoCelda.Llave:
                {
                    var llave = Primitiva(PrimitiveType.Cube, "Llave", raiz);
                    llave.transform.localScale = Vector3.one * 0.24f;
                    llave.transform.localPosition = Vector3.up * 0.42f;
                    llave.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                    llave.GetComponent<Renderer>().sharedMaterial = Mat("oro", rec.Solido, new Color(1f, 0.78f, 0.25f), 0f, 0f, 0.45f);
                    animados.Add(new Animado { tr = llave.transform, basePos = llave.transform.localPosition, flota = true, gira = true, fase = p.x });
                    break;
                }
                case TipoCelda.Control:
                {
                    var disco = Primitiva(PrimitiveType.Cylinder, "Disco", raiz);
                    disco.transform.localScale = new Vector3(0.7f, 0.02f, 0.7f);
                    disco.transform.localPosition = Vector3.up * 0.02f;
                    disco.GetComponent<Renderer>().sharedMaterial = Mat("control", rec.Solido, new Color(0.9f, 0.92f, 1f), 0f, 0f, 0.2f);
                    break;
                }
                case TipoCelda.Picos:
                {
                    var picos = new GameObject("Picos");
                    picos.transform.SetParent(raiz, false);
                    picos.AddComponent<MeshFilter>().sharedMesh = MallaPicos();
                    picos.AddComponent<MeshRenderer>().sharedMaterial = Mat("picos", rec.Solido, new Color(0.35f, 0.33f, 0.4f), 0f, 0f, 0f);
                    break;
                }
            }
        }

        static Mesh mallaPicos;
        static Mesh MallaPicos()
        {
            if (mallaPicos != null) return mallaPicos;
            var v = new List<Vector3>();
            var tri = new List<int>();
            float[] o = { -0.22f, 0.22f };
            foreach (float x in o)
                foreach (float z in o)
                {
                    Vector3 c = new Vector3(x, 0f, z);
                    Vector3 punta = c + Vector3.up * 0.42f;
                    Vector3[] b = { c + new Vector3(-0.13f, 0, -0.13f), c + new Vector3(0.13f, 0, -0.13f), c + new Vector3(0.13f, 0, 0.13f), c + new Vector3(-0.13f, 0, 0.13f) };
                    for (int k = 0; k < 4; k++)
                    {
                        int i0 = v.Count;
                        v.Add(b[k]); v.Add(punta); v.Add(b[(k + 1) % 4]);
                        tri.Add(i0); tri.Add(i0 + 1); tri.Add(i0 + 2);
                    }
                }
            mallaPicos = new Mesh { name = "Picos" };
            mallaPicos.SetVertices(v);
            mallaPicos.SetTriangles(tri, 0);
            mallaPicos.RecalculateNormals();
            mallaPicos.RecalculateBounds();
            return mallaPicos;
        }

        void CrearMancha(Vector3Int p)
        {
            var m = new Mancha { celda = p, n = ArribaDe(p) };
            var go = Primitiva(PrimitiveType.Sphere, "Mancha", raizNivel);
            go.transform.localScale = new Vector3(0.62f, 0.34f, 0.62f);
            go.GetComponent<Renderer>().sharedMaterial = Mat("mancha", rec.Solido, new Color(0.16f, 0.1f, 0.22f), 0f, 0f, 0.05f);
            m.tr = go.transform;
            m.tr.rotation = Quaternion.FromToRotation(Vector3.up, (Vector3)m.n);
            var ojo = Primitiva(PrimitiveType.Sphere, "Ojo", m.tr);
            ojo.transform.localScale = new Vector3(0.28f, 0.5f, 0.28f);
            ojo.transform.localPosition = new Vector3(0f, 0.35f, 0.25f);
            ojo.GetComponent<Renderer>().sharedMaterial = Mat("ojoMancha", rec.Solido, new Color(1f, 0.3f, 0.35f), 0f, 0f, 0.6f);
            Vector3Int[] candidatos = { Vector3Int.right, Vector3Int.forward, Vector3Int.up, Vector3Int.left, Vector3Int.back, Vector3Int.down };
            foreach (var d in candidatos)
            {
                if (d == m.n || d == m.n * -1) continue;
                if (CeldaLibreMancha(p + d, m.n)) { m.dir = d; break; }
            }
            m.desde = m.hasta = PuntoMancha(p, m.n);
            m.tr.position = m.desde;
            m.t = 1f;
            manchas.Add(m);
        }

        bool CeldaLibreMancha(Vector3Int c, Vector3Int n) => !mapa.HayBloque(c) && mapa.HayBloque(c - n);
        static Vector3 PuntoMancha(Vector3Int c, Vector3Int n) => (Vector3)c - (Vector3)n * 0.32f;

        // ------------------------------------------------------------------ Corredor

        void CrearCorredor()
        {
            corredor = new GameObject("Corredor").transform;
            cuerpo = new GameObject("Cuerpo").transform;
            cuerpo.SetParent(corredor, false);

            var vidrio = Primitiva(PrimitiveType.Sphere, "Vidrio", cuerpo);
            vidrio.transform.localScale = new Vector3(0.5f, 0.58f, 0.5f);
            vidrio.GetComponent<Renderer>().sharedMaterial = Mat("cuerpoVidrio", rec.Vidrio, new Color(0.85f, 0.95f, 1f, 0.16f));

            var liquido = Primitiva(PrimitiveType.Sphere, "Liquido", cuerpo);
            liquido.transform.localScale = new Vector3(0.36f, 0.36f, 0.36f);
            liquido.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            matLiquido = new Material(rec.Solido);
            matLiquido.SetFloat("_Bordes", 0f);
            matLiquido.SetFloat("_Brillo", 0.3f);
            matLiquido.SetFloat("_FuerzaPatron", 0.25f);
            liquido.GetComponent<Renderer>().sharedMaterial = matLiquido;

            var matOjo = Mat("ojo", rec.Solido, new Color(0.05f, 0.06f, 0.1f), 0f, 0f, 0f);
            foreach (float x in new[] { -0.08f, 0.08f })
            {
                var ojo = Primitiva(PrimitiveType.Sphere, "Ojo", cuerpo);
                ojo.transform.localScale = new Vector3(0.06f, 0.09f, 0.06f);
                ojo.transform.localPosition = new Vector3(x, 0.09f, 0.22f);
                ojo.GetComponent<Renderer>().sharedMaterial = matOjo;
            }

            estela = corredor.gameObject.AddComponent<TrailRenderer>();
            estela.time = 0.35f;
            estela.minVertexDistance = 0.05f;
            estela.widthMultiplier = 0.2f;
            estela.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            estela.sharedMaterial = Mat("estela", rec.Brillo, Color.white);
            estela.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void ColocarCorredor()
        {
            corredor.SetPositionAndRotation(Motor.Punto(pose, Altura), pose.Rotacion);
            cuerpo.localScale = Vector3.one;
            cuerpo.gameObject.SetActive(true);
            estela.Clear();
            estela.emitting = true;
        }

        void AplicarColor(int nuevo, bool conEfecto)
        {
            bool cambio = nuevo != color;
            color = nuevo;
            Color c = nuevo == Colores.Cristal ? new Color(0.8f, 0.95f, 1f) : Colores.Tono(nuevo);
            matLiquido.SetColor("_Color", c);
            matLiquido.SetFloat("_Patron", Mathf.Max(0, nuevo));
            matLiquido.SetFloat("_Brillo", nuevo == Colores.Cristal ? 0.05f : 0.3f);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(nuevo == Colores.Cristal ? 0.25f : 0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            estela.colorGradient = g;
            ui.ColorActual(nuevo);
            if (conEfecto && cambio)
            {
                son.TocarColor(nuevo);
                StartCoroutine(Estallido(corredor.position, c, 10, 0.45f));
                StartCoroutine(Rebote(0.25f));
            }
        }

        // ------------------------------------------------------------------ Bucle

        void Update()
        {
            LeerEntrada(out bool toque, out Vector2 posToque, out Entrada gesto);
            AnimarObjetos();

            switch (estado)
            {
                case Estado.Portada:
                    OrbitarCamara();
                    if (toque) { estado = Estado.Listo; ui.Portada(false); ui.Juego(true); ui.Llaves(llaves, mapa.llavesTotales); ui.MostrarMensaje(mapa.datos.titulo, "Toca para correr"); SeguirCamara(true); }
                    break;

                case Estado.Listo:
                    SeguirCamara(false);
                    if (toque && !Interfaz.EnReiniciar(posToque)) { estado = Estado.Corriendo; tiempoCorriendo = 0f; ui.MostrarMensaje(null, null); }
                    break;

                case Estado.Corriendo:
                    if (toque && Interfaz.EnReiniciar(posToque)) { Reiniciar(); break; }
                    if (gesto != Entrada.Ninguna) { pendiente = gesto; pendienteHasta = Time.time + VidaOrden; }
                    tiempoCorriendo += Time.deltaTime;
                    if (tiempoCorriendo > 7f) ui.OcultarPista();
                    Avanzar(Time.deltaTime);
                    MoverManchas(Time.deltaTime);
                    if (estado == Estado.Corriendo) ComprobarManchas();
                    SeguirCamara(false);
                    break;

                case Estado.Muerto:
                    MoverManchas(Time.deltaTime);
                    SeguirCamara(false);
                    break;

                case Estado.Ganado:
                    SeguirCamara(false);
                    if (toque)
                    {
                        if (indice + 1 < niveles.Length) { CargarNivel(indice + 1); EntrarListo(); }
                        else { estado = Estado.Fin; ui.MostrarMensaje("¡Torre conquistada!", "Completaste todos los niveles. Toca para volver a empezar."); }
                    }
                    break;

                case Estado.Fin:
                    OrbitarCamara();
                    if (toque) { PlayerPrefs.SetInt(ClaveProgreso, 0); CargarNivel(0); EntrarListo(); }
                    break;
            }
        }

        void EntrarListo()
        {
            estado = Estado.Listo;
            ui.Juego(true);
            ui.Llaves(llaves, mapa.llavesTotales);
            ui.MostrarMensaje(mapa.datos.titulo, "Toca para correr");
        }

        void Reiniciar()
        {
            CargarNivel(indice);
            EntrarListo();
        }

        void Avanzar(float dt)
        {
            if (!moviendo) IniciarPaso();
            t += dt * velocidad / factorPaso;
            float u = Mathf.Clamp01(t);
            float s = u * u * (3f - 2f * u);
            corredor.position = Bezier(pA, pC, pB, u);
            corredor.rotation = mov.tipo == TipoMovimiento.Abajo
                ? rA * Quaternion.AngleAxis(-180f * s, Vector3.forward)
                : Quaternion.Slerp(rA, rB, s);
            if (t >= 1f)
            {
                t -= 1f;
                TerminarPaso();
            }
        }

        static Vector3 Bezier(Vector3 a, Vector3 c, Vector3 b, float u)
        {
            float k = 1f - u;
            return k * k * a + 2f * k * u * c + u * u * b;
        }

        void IniciarPaso()
        {
            Entrada e = Entrada.Ninguna;
            if (pendiente != Entrada.Ninguna)
            {
                if (Time.time <= pendienteHasta) e = pendiente;
                else { pendiente = Entrada.Ninguna; son.Rebote(); }
            }
            mov = Motor.Paso(mapa, pose, color, llaves, e);
            if (e != Entrada.Ninguna && mov.entradaUsada) { pendiente = Entrada.Ninguna; son.Giro(); }
            if (mov.abrir) AbrirBloque(mov.abrirEn);

            factorPaso = mov.tipo == TipoMovimiento.Abajo ? 1.7f : 1f;
            pA = Motor.Punto(mov.desde, Altura);
            rA = mov.desde.Rotacion;
            if (mov.tipo == TipoMovimiento.Choque)
            {
                pB = pA + (Vector3)mov.desde.f * 0.3f;
                rB = rA;
                pC = (pA + pB) * 0.5f;
            }
            else
            {
                pB = Motor.Punto(mov.hasta, Altura);
                rB = mov.hasta.Rotacion;
                pC = Motor.Control(mov, Altura);
            }
            moviendo = true;
        }

        void TerminarPaso()
        {
            moviendo = false;
            var anterior = pose;
            if (mov.Muerte)
            {
                Morir(mov.tipo == TipoMovimiento.Choque ? "¡Choque!" : "Ese no es tu color");
                return;
            }
            pose = mov.hasta;
            if (pose.p != anterior.p) Llegar(pose.p);
        }

        void Llegar(Vector3Int p)
        {
            var c = mapa.CeldaEn(p);
            if (c == null) return;
            switch (c.tipo)
            {
                case TipoCelda.Tinta:
                    AplicarColor(Colores.Mezclar(color, c.color), true);
                    break;
                case TipoCelda.Limpiador:
                    AplicarColor(Colores.Cristal, true);
                    break;
                case TipoCelda.Llave:
                    if (!c.usada)
                    {
                        c.usada = true;
                        llaves++;
                        c.objeto.SetActive(false);
                        son.Llave();
                        ui.Llaves(llaves, mapa.llavesTotales);
                        StartCoroutine(Estallido(corredor.position, new Color(1f, 0.8f, 0.3f), 12, 0.5f));
                    }
                    break;
                case TipoCelda.Control:
                    ctrlPose = pose;
                    ctrlColor = color;
                    if (!c.usada)
                    {
                        c.usada = true;
                        var r = c.objeto.GetComponentInChildren<Renderer>();
                        if (r != null) r.sharedMaterial = Mat("controlActivo", rec.Solido, new Color(0.4f, 1f, 0.6f), 0f, 0f, 0.4f);
                        son.Llave();
                    }
                    break;
                case TipoCelda.Picos:
                    Morir("¡Picos!");
                    break;
                case TipoCelda.Meta:
                    Ganar();
                    break;
            }
        }

        void AbrirBloque(Vector3Int p)
        {
            var b = mapa.BloqueEn(p);
            if (b == null) return;
            mapa.bloques.Remove(p);
            son.Puerta();
            if (b.objeto != null) StartCoroutine(Encoger(b.objeto, 0.3f));
        }

        // ------------------------------------------------------------------ Enemigos

        void MoverManchas(float dt)
        {
            foreach (var m in manchas)
            {
                m.t += dt / 0.55f;
                if (m.t >= 1f)
                {
                    m.t = 0f;
                    if (m.dir == Vector3Int.zero) { m.desde = m.hasta; continue; }
                    if (!CeldaLibreMancha(m.celda + m.dir, m.n)) m.dir = m.dir * -1;
                    if (CeldaLibreMancha(m.celda + m.dir, m.n)) m.celda += m.dir;
                    m.desde = m.hasta;
                    m.hasta = PuntoMancha(m.celda, m.n);
                }
                float u = Mathf.SmoothStep(0f, 1f, m.t);
                m.tr.position = Vector3.Lerp(m.desde, m.hasta, u);
                float latido = 1f + 0.12f * Mathf.Sin(Time.time * 9f);
                m.tr.localScale = new Vector3(0.62f * latido, 0.34f / latido, 0.62f * latido);
            }
        }

        void ComprobarManchas()
        {
            foreach (var m in manchas)
                if (Vector3.Distance(m.tr.position, corredor.position) < 0.45f) { Morir("¡Te atrapó una mancha!"); return; }
        }

        // ------------------------------------------------------------------ Muerte y victoria

        void Morir(string motivo)
        {
            if (estado != Estado.Corriendo) return;
            estado = Estado.Muerto;
            moviendo = false;
            pendiente = Entrada.Ninguna;
            son.Muerte();
            Color c = color == Colores.Cristal ? new Color(0.8f, 0.95f, 1f) : Colores.Tono(color);
            StartCoroutine(Estallido(corredor.position, c, 18, 0.7f));
            cuerpo.gameObject.SetActive(false);
            estela.emitting = false;
            ui.MostrarMensaje(motivo, "");
            StartCoroutine(Reaparecer());
        }

        IEnumerator Reaparecer()
        {
            yield return new WaitForSeconds(1.0f);
            pose = ctrlPose;
            AplicarColor(ctrlColor, false);
            ColocarCorredor();
            SeguirCamara(true);
            t = 0f;
            ui.MostrarMensaje(null, null);
            yield return new WaitForSeconds(0.35f);
            estado = Estado.Corriendo;
        }

        void Ganar()
        {
            estado = Estado.Ganado;
            moviendo = false;
            son.Victoria();
            StartCoroutine(Estallido(corredor.position, new Color(1f, 0.85f, 0.4f), 26, 0.9f));
            PlayerPrefs.SetInt(ClaveProgreso, Mathf.Min(indice + 1, niveles.Length - 1));
            PlayerPrefs.Save();
            ui.MostrarMensaje("¡Nivel completado!", indice + 1 < niveles.Length ? "Toca para seguir" : "Toca para terminar");
        }

        // ------------------------------------------------------------------ Cámara

        void SeguirCamara(bool instantaneo)
        {
            Vector3 arriba = corredor.up, frente = corredor.forward;
            Vector3 objetivo = corredor.position + arriba * 1.75f - frente * 3.1f;
            Quaternion mirar = Quaternion.LookRotation(corredor.position + frente * 1.8f + arriba * 0.2f - objetivo, arriba);
            if (instantaneo)
            {
                cam.transform.SetPositionAndRotation(objetivo, mirar);
                return;
            }
            float kp = 1f - Mathf.Exp(-7f * Time.deltaTime);
            float kr = 1f - Mathf.Exp(-6f * Time.deltaTime);
            cam.transform.position = Vector3.Lerp(cam.transform.position, objetivo, kp);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, mirar, kr);
        }

        void OrbitarCamara()
        {
            if (mapa == null) return;
            Vector3 centro = ((Vector3)mapa.min + (Vector3)mapa.max) * 0.5f;
            float radio = Mathf.Max(6f, ((Vector3)(mapa.max - mapa.min)).magnitude * 0.9f + 3f);
            orbita += Time.deltaTime * 12f;
            float a = orbita * Mathf.Deg2Rad;
            cam.transform.position = centro + new Vector3(Mathf.Cos(a) * radio, radio * 0.75f, Mathf.Sin(a) * radio);
            cam.transform.LookAt(centro);
        }

        // ------------------------------------------------------------------ Entrada

        void LeerEntrada(out bool toque, out Vector2 pos, out Entrada gesto)
        {
            toque = false;
            gesto = Entrada.Ninguna;
            pos = Vector2.zero;
            bool presionado = false;

            var ts = Touchscreen.current;
            if (ts != null && (ts.primaryTouch.press.isPressed || ts.primaryTouch.press.wasReleasedThisFrame))
            {
                presionado = ts.primaryTouch.press.isPressed;
                pos = ts.primaryTouch.position.ReadValue();
            }
            else if (Mouse.current != null)
            {
                presionado = Mouse.current.leftButton.isPressed;
                pos = Mouse.current.position.ReadValue();
            }

            float umbral = Mathf.Max(30f, Screen.width * 0.07f);
            if (presionado && !tocando)
            {
                tocando = true;
                gestoHecho = false;
                toqueInicio = pos;
            }
            else if (presionado && tocando && !gestoHecho)
            {
                Vector2 d = pos - toqueInicio;
                if (d.magnitude > umbral)
                {
                    gestoHecho = true;
                    if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) gesto = d.x > 0 ? Entrada.Derecha : Entrada.Izquierda;
                    else if (d.y < 0) gesto = Entrada.Abajo;
                }
            }
            else if (!presionado && tocando)
            {
                tocando = false;
                if (!gestoHecho) toque = true;
            }

            var k = Keyboard.current;
            if (k != null)
            {
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) gesto = Entrada.Izquierda;
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) gesto = Entrada.Derecha;
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) gesto = Entrada.Abajo;
                if (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) { toque = true; pos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f); }
                if (k.rKey.wasPressedThisFrame && estado == Estado.Corriendo) Reiniciar();
            }
        }

        // ------------------------------------------------------------------ Efectos

        void AnimarObjetos()
        {
            float tt = Time.time;
            foreach (var a in animados)
            {
                if (a.tr == null) continue;
                if (a.flota) a.tr.localPosition = a.basePos + Vector3.up * (0.06f * Mathf.Sin(tt * 2.6f + a.fase));
                if (a.gira) a.tr.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
            }
            if (cuerpo != null && cuerpo.gameObject.activeSelf && estado == Estado.Corriendo)
            {
                float bote = Mathf.Sin(tt * velocidad * Mathf.PI * 2f);
                cuerpo.localScale = new Vector3(1f + 0.05f * bote, 1f - 0.07f * bote, 1f + 0.05f * bote);
            }
        }

        IEnumerator Rebote(float dur)
        {
            float t0 = 0f;
            while (t0 < dur)
            {
                t0 += Time.deltaTime;
                float k = 1f + 0.35f * Mathf.Sin(t0 / dur * Mathf.PI);
                cuerpo.localScale = Vector3.one * k;
                yield return null;
            }
        }

        IEnumerator Encoger(GameObject go, float dur)
        {
            Vector3 s0 = go.transform.localScale;
            float t0 = 0f;
            while (t0 < dur && go != null)
            {
                t0 += Time.deltaTime;
                go.transform.localScale = s0 * (1f - t0 / dur);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        IEnumerator Estallido(Vector3 centro, Color c, int cantidad, float dur)
        {
            var mat = new Material(rec.Brillo);
            mat.SetColor("_Color", c);
            var piezas = new Transform[cantidad];
            var vel = new Vector3[cantidad];
            for (int i = 0; i < cantidad; i++)
            {
                var go = Primitiva(PrimitiveType.Cube, "Chispa", null);
                go.GetComponent<Renderer>().sharedMaterial = mat;
                go.transform.position = centro;
                go.transform.localScale = Vector3.one * 0.09f;
                go.transform.rotation = Random.rotation;
                piezas[i] = go.transform;
                vel[i] = Random.onUnitSphere * Random.Range(1.5f, 3.5f);
            }
            float t0 = 0f;
            while (t0 < dur)
            {
                t0 += Time.deltaTime;
                float k = 1f - t0 / dur;
                for (int i = 0; i < cantidad; i++)
                {
                    if (piezas[i] == null) continue;
                    piezas[i].position += vel[i] * Time.deltaTime;
                    vel[i] *= 1f - 2.5f * Time.deltaTime;
                    piezas[i].localScale = Vector3.one * 0.09f * k;
                }
                yield return null;
            }
            foreach (var p in piezas) if (p != null) Destroy(p.gameObject);
            Destroy(mat);
        }
    }
}
