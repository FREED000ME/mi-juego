using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cromacorre
{
    /// <summary>
    /// Controlador del juego: menú del minimapa, panel previo con ítems, niveles y modo infinito,
    /// reglas de Motor, mecánicas (portales, inversiones, bloques dinámicos, estrellas, secretos),
    /// vidas, intentos, medallas, vistas de cámara y efectos.
    /// </summary>
    public class Juego : MonoBehaviour
    {
        enum Estado { Menu, Previo, Medallas, Listo, Corriendo, Muerto, Ganado, Terminado }

        const float Altura = 0.3f;          // altura del centro del cuerpo sobre la superficie
        const float VidaOrden = 0.45f;      // segundos que una orden espera a poder cumplirse

        Recursos rec;
        Interfaz ui;
        Sonidos son;
        Vistas vistas;
        Minimapa minimapa;
        Camera cam;
        TextAsset[] niveles;
        readonly List<Mapa> mapasMenu = new List<Mapa>();
        int indice;
        bool infinito;
        Mapa mapa;
        Generador gen;
        Transform mundo, raizNivel;
        Estado estado;
        float tiempoMenu;

        // Corredor
        Transform corredor;
        Slime slime, slimeMenu;
        TrailRenderer estela;
        Pose pose;
        int color, llaves, estrellasRun, pasoK;
        bool invertido;
        Movimiento mov;
        bool moviendo;
        float t, velocidad, factorPaso = 1f;
        Vector3 pA, pC, pB;
        Quaternion rA, rB;
        Entrada pendiente;
        float pendienteHasta;

        // Punto de control y punto seguro (escudo)
        Pose ctrlPose, seguroPose;
        int ctrlColor, ctrlK, seguroColor, seguroK;
        bool ctrlInvertido, seguroInvertido;

        // Ítems
        readonly HashSet<Item> equipados = new HashSet<Item>();
        bool escudo, lento, iman, arcoirisDisponible, usoItems;
        float arcoirisHasta;

        // Estadísticas para medallas
        int caidasNivel, pasosCabezaAbajo, coloresVistos, intentoActual;
        int distancia, proximoPremio, pasosDesdeRecorte;

        // Materiales y animaciones
        readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        readonly List<Animado> animados = new List<Animado>();
        readonly List<Mancha> manchas = new List<Mancha>();
        readonly Dictionary<Dinamico, Tween> tweens = new Dictionary<Dinamico, Tween>();
        Material matCielo;

        // Toques
        bool tocando, gestoHecho, toqueEnInterfaz;
        Vector2 toqueInicio, toqueUltimo;

        class Animado { public Transform tr; public Vector3 basePos; public float fase; public bool gira, flota, orbita; }
        class Mancha { public Transform tr; public Vector3Int celda, n, dir; public Vector3 desde, hasta; public float t; }
        class Tween { public Vector3 desde, hasta; public float escDesde, escHasta; public int colorHasta; public bool cambiaColor; }

        // Paletas de cielo: cénit, horizonte, acento
        static readonly Color[][] Cielos =
        {
            new[] { C(0x1b1446), C(0xf2a65a), C(0x6ee7d8) }, new[] { C(0x0d2b45), C(0xee6c4d), C(0xffd166) },
            new[] { C(0x2d0b59), C(0xff4f9a), C(0x7cf3ff) }, new[] { C(0x062c43), C(0x4ad3a6), C(0xf9f871) },
            new[] { C(0x341b48), C(0xffb36b), C(0x9b5de5) }, new[] { C(0x120a2a), C(0x7b2ff7), C(0x00f5d4) },
            new[] { C(0x0b3d2e), C(0xf15bb5), C(0xfee440) }, new[] { C(0x22033f), C(0x00bbf9), C(0xff70a6) },
            new[] { C(0x2a1a00), C(0xff9f1c), C(0x2ec4b6) }, new[] { C(0x101935), C(0xb5179e), C(0x4cc9f0) },
            new[] { C(0x05202b), C(0x80ed99), C(0xff006e) }, new[] { C(0x3a0ca3), C(0xf72585), C(0xffe66d) },
            new[] { C(0x1d3557), C(0xe76f51), C(0xa8dadc) }, new[] { C(0x0f0326), C(0xe5446d), C(0xfdc500) },
            new[] { C(0x240046), C(0xff9e00), C(0x9d4edd) },
        };
        static Color C(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);

        // ------------------------------------------------------------------ Arranque

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            rec = FindFirstObjectByType<Recursos>();
            if (rec == null) rec = new GameObject("Recursos").AddComponent<Recursos>();
            niveles = rec.niveles != null && rec.niveles.Length > 0 ? rec.niveles : Resources.LoadAll<TextAsset>("Niveles");

            cam = Camera.main;
            if (cam == null) cam = new GameObject("Camara") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.09f, 0.11f, 0.19f);
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 250f;

            if (FindFirstObjectByType<Light>() == null)
            {
                var luz = new GameObject("Sol").AddComponent<Light>();
                luz.type = LightType.Directional;
                luz.intensity = 1.1f;
                luz.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            }

            matCielo = new Material(rec.Cielo);
            RenderSettings.skybox = matCielo;

            son = cam.gameObject.AddComponent<Sonidos>();
            vistas = gameObject.AddComponent<Vistas>();
            vistas.Iniciar(cam);
            minimapa = gameObject.AddComponent<Minimapa>();
            ui = gameObject.AddComponent<Interfaz>();
            ui.Construir(rec.logo);
            ConectarInterfaz();
            Progreso.MedallaNueva += id =>
            {
                var m = Medallas.Buscar(id);
                ui.Aviso("¡Medalla! " + (m != null ? m.nombre : id));
                son.Medalla();
            };

            mundo = new GameObject("Mundo").transform;
            CrearCorredor();
            slimeMenu = Slime.Crear(null, rec);
            slimeMenu.PonerColor(new Color(1f, 0.55f, 0.16f), Colores.Naranja, false);

            foreach (var n in niveles)
            {
                try { mapasMenu.Add(Mapa.Leer(n.text)); }
                catch (System.Exception e) { Debug.LogError("[Forja3D] Nivel " + n.name + " inválido: " + e.Message); }
            }
        }

        void Start()
        {
            if (mapasMenu.Count == 0)
            {
                ui.Mensaje("Sin niveles", "Revisa Assets/Cromacorre/Niveles");
                return;
            }
            EntrarMenu();
        }

        void ConectarInterfaz()
        {
            ui.alJugar = () => { if (infinito) EmpezarInfinito(); else EmpezarNivel(indice); };
            ui.alVolver = EntrarMenu;
            ui.alMedallas = () => { estado = Estado.Medallas; ui.ActualizarMedallas(); ui.Mostrar(Interfaz.Pantalla.Medallas); };
            ui.alCerrarMedallas = EntrarMenu;
            ui.alVista = () =>
            {
                var v = (Vista)(((int)Progreso.VistaActual + 1) % 4);
                Progreso.VistaActual = v;
                string extra = v == Vista.RV ? " · pon el teléfono en un visor; inclina la cabeza para girar y mira abajo para pasar por debajo"
                             : v == Vista.RA ? " · usa la cámara: mueve el teléfono para mirar la torre" : "";
                ui.Aviso("Vista: " + Vistas.Nombre(v) + extra, 4f);
            };
            ui.alInfinito = () => AbrirPrevio(-1);
            ui.alItem = item =>
            {
                if (equipados.Contains(item)) equipados.Remove(item);
                else if (Progreso.CantidadItem(item) <= 0) ui.Aviso("No tienes " + Progreso.NombreItem(item));
                else if (equipados.Count >= 2) ui.Aviso("Puedes llevar 2 ítems por partida");
                else equipados.Add(item);
                ui.ActualizarItems(equipados);
            };
            ui.alMenu = EntrarMenu;
            ui.alReiniciar = () => { if (infinito) EmpezarInfinito(); else ReiniciarNivel(); };
            ui.alArcoiris = ActivarArcoiris;
            ui.alLogo = () => { Progreso.ToqueLogo(); slimeMenu.Impulso(0.6f); };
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

        string Forma => mapa != null && !string.IsNullOrEmpty(mapa.datos.forma) ? mapa.datos.forma : "cubo";

        Material MatBloque(int c, bool dinamico = false)
        {
            string f = Forma;
            Color col = c == Colores.Cristal ? new Color(0.74f, 0.9f, 0.98f) : Colores.Tono(c);
            return Mat("bloque" + c + f + dinamico, rec.Solido, col, Mathf.Max(0, c), Formas.ConBordes(f) ? 1f : 0f, dinamico ? 0.22f : 0f);
        }

        void PonerCielo(int i)
        {
            var p = Cielos[((i % Cielos.Length) + Cielos.Length) % Cielos.Length];
            matCielo.SetColor("_ColorA", p[0]);
            matCielo.SetColor("_ColorB", p[1]);
            matCielo.SetColor("_ColorC", p[2]);
            matCielo.SetFloat("_Simetria", 4 + (i % 5) * 2);
            matCielo.SetFloat("_Velocidad", 0.1f + (i % 4) * 0.04f);
        }

        // ------------------------------------------------------------------ Menú

        void EntrarMenu()
        {
            StopAllCoroutines();
            estado = Estado.Menu;
            infinito = false;
            vistas.Apagar();
            vistas.Aplicar(Vista.Tercera, mundo, Vector3.zero);
            BorrarNivel();
            corredor.gameObject.SetActive(false);
            ui.ModoRV(false);
            ui.Mensaje(null, null);
            PonerCielo(Progreso.Desbloqueado);
            minimapa.Construir(rec, mapasMenu, slimeMenu);
            slimeMenu.gameObject.SetActive(true);
            ui.Mostrar(Interfaz.Pantalla.Menu);
            ui.ActualizarMenu(Progreso.EstrellasTotales(mapasMenu.Count), mapasMenu.Count * 3, Progreso.VistaActual);
            equipados.Clear();
        }

        void AbrirPrevio(int i)
        {
            infinito = i < 0;
            if (!infinito) { indice = i; minimapa.Enfocar(i); }
            estado = Estado.Previo;
            ui.Mostrar(Interfaz.Pantalla.Previo);
            ui.ActualizarPrevio(infinito ? null : mapasMenu[i].datos, i, equipados, infinito);
        }

        void SalirDelMenu()
        {
            minimapa.Destruir();
            slimeMenu.gameObject.SetActive(false);
            corredor.gameObject.SetActive(true);
        }

        void ConsumirItems()
        {
            escudo = lento = iman = arcoirisDisponible = false;
            arcoirisHasta = 0f;
            usoItems = equipados.Count > 0;
            foreach (var it in equipados)
            {
                if (!Progreso.UsarItem(it)) continue;
                if (it == Item.Escudo) escudo = true;
                if (it == Item.Lento) lento = true;
                if (it == Item.Iman) iman = true;
                if (it == Item.Arcoiris) arcoirisDisponible = true;
            }
            equipados.Clear();
            slime.arcoiris = false;
        }

        // ------------------------------------------------------------------ Empezar partidas

        void EmpezarNivel(int i)
        {
            if (Progreso.Vidas <= 0) { ui.Aviso("Sin vidas: espera a que se recarguen"); return; }
            SalirDelMenu();
            infinito = false;
            ConsumirItems();
            Progreso.SumarIntento(i);
            caidasNivel = 0;
            CargarNivel(i);
            PrepararVista();
            EntrarListo();
        }

        void ReiniciarNivel()
        {
            if (Progreso.Vidas <= 0) { EntrarMenu(); return; }
            Progreso.SumarIntento(indice);
            CargarNivel(indice);
            PrepararVista();
            EntrarListo();
        }

        void EmpezarInfinito()
        {
            if (Progreso.Vidas <= 0) { ui.Aviso("Sin vidas: espera a que se recarguen"); return; }
            StopAllCoroutines();
            bool desdePrevio = estado == Estado.Previo;
            SalirDelMenu();
            infinito = true;
            if (desdePrevio) ConsumirItems();
            BorrarNivel();
            mapa = new Mapa();
            mapa.datos.titulo = "Infinito";
            mapa.datos.forma = "redondo";
            raizNivel = new GameObject("Infinito").transform;
            raizNivel.SetParent(mundo, false);
            gen = new Generador(mapa, System.Environment.TickCount);
            gen.Extender(45, 0);
            foreach (var kv in mapa.bloques) CrearBloque(kv.Key, kv.Value);
            foreach (var kv in mapa.celdas) CrearCelda(kv.Key, kv.Value);
            PonerCielo(Random.Range(0, Cielos.Length));
            distancia = 0;
            proximoPremio = 200;
            pasosDesdeRecorte = 0;
            caidasNivel = 0;
            IniciarCorredor(2.4f);
            PrepararVista();
            EntrarListo();
        }

        void PrepararVista()
        {
            var v = Progreso.VistaActual;
            Vector3 centro = mapa != null && mapa.max.x >= mapa.min.x ? ((Vector3)mapa.min + (Vector3)mapa.max) * 0.5f : Vector3.zero;
            if (infinito) centro = (Vector3)pose.p + Vector3.forward * 6f;
            vistas.Aplicar(v, mundo, centro);
            estela.widthMultiplier = 0.2f * mundo.localScale.x;
            slime.Visible(v != Vista.Primera && v != Vista.RV);
            vistas.Seguir(corredor, true);
        }

        void EntrarListo()
        {
            estado = Estado.Listo;
            ui.Mostrar(Interfaz.Pantalla.Juego);
            ui.ModoRV(vistas.Modo == Vista.RV);
            string sub = infinito ? "Llega lo más lejos que puedas\n\nToca para correr" : mapa.datos.pista + "\n\nToca para correr";
            ui.Mensaje(infinito ? "Modo infinito" : mapa.datos.titulo, sub);
            ActualizarHud();
        }

        // ------------------------------------------------------------------ Construcción del nivel

        void BorrarNivel()
        {
            if (raizNivel != null) Destroy(raizNivel.gameObject);
            raizNivel = null;
            animados.Clear();
            manchas.Clear();
            tweens.Clear();
            gen = null;
        }

        void CargarNivel(int i)
        {
            StopAllCoroutines();
            BorrarNivel();
            indice = i;
            try { mapa = Mapa.Leer(niveles[i].text); }
            catch (System.Exception e)
            {
                Debug.LogError("[Forja3D] Nivel " + niveles[i].name + " inválido: " + e.Message);
                ui.Mensaje("Nivel con errores", e.Message);
                return;
            }
            raizNivel = new GameObject("Nivel " + mapa.datos.titulo).transform;
            raizNivel.SetParent(mundo, false);
            foreach (var kv in mapa.bloques) CrearBloque(kv.Key, kv.Value);
            foreach (var d in mapa.dinamicos) CrearDinamico(d);
            foreach (var kv in mapa.celdas) CrearCelda(kv.Key, kv.Value);
            foreach (var p in mapa.manchas) CrearMancha(p);
            PonerCielo(mapa.datos.cielo);
            Decorar();
            IniciarCorredor(Mathf.Max(0.8f, mapa.datos.velocidad));
        }

        void IniciarCorredor(float vel)
        {
            pose = new Pose(mapa.inicio, Vector3Int.up, mapa.direccionInicial);
            color = Colores.Cristal;
            llaves = 0;
            estrellasRun = 0;
            invertido = false;
            pasoK = 0;
            coloresVistos = 0;
            pasosCabezaAbajo = 0;
            velocidad = vel * (lento ? 0.8f : 1f);
            moviendo = false;
            t = 0f;
            pendiente = Entrada.Ninguna;
            ctrlPose = seguroPose = pose;
            ctrlColor = seguroColor = color;
            ctrlK = seguroK = 0;
            ctrlInvertido = seguroInvertido = false;
            intentoActual = infinito ? 0 : Progreso.Intentos(indice);
            ColocarCorredor();
            AplicarColor(color, false);
        }

        GameObject Pieza(string nombre, Transform padre, Mesh malla, Material mat)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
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
            Mesh malla = b.tipo == TipoBloque.Normal ? Formas.De(Forma) : Formas.Cubo;
            var go = Pieza("Bloque", raizNivel, malla, null);
            go.transform.localPosition = p;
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
                    var marco = Pieza("Marco", go.transform, Formas.Cubo, Mat("marco", rec.Solido, new Color(0.3f, 0.3f, 0.36f)));
                    marco.transform.localScale = new Vector3(1.22f, 1.22f, 0.3f);
                    break;
                case TipoBloque.Cerrojo:
                    r.sharedMaterial = Mat("cerrojo", rec.Solido, new Color(0.24f, 0.22f, 0.3f), 0f, 1f, 0.05f);
                    var ojo = Pieza("Ojo", go.transform, Formas.De("gema"), Mat("oro", rec.Solido, new Color(1f, 0.78f, 0.25f), 0f, 0f, 0.45f));
                    ojo.transform.localScale = Vector3.one * 0.6f;
                    animados.Add(new Animado { tr = ojo.transform, gira = true });
                    break;
            }
            b.objeto = go;
        }

        void CrearDinamico(Dinamico d)
        {
            var go = Pieza("Dinamico", raizNivel, Formas.De(Forma), MatBloque(d.bloque.color, true));
            d.bloque.objeto = go;
            go.transform.localPosition = d.pos;
            go.transform.localScale = Vector3.one * (d.presente ? 1f : 0.01f);
            var aura = Pieza("Aura", go.transform, Formas.Cubo, Mat("aura", rec.Brillo, new Color(1f, 1f, 1f, 0.12f)));
            aura.transform.localScale = Vector3.one * 1.08f;
        }

        void CrearCelda(Vector3Int p, Celda c)
        {
            Vector3 arriba = (Vector3)mapa.ArribaDe(p);
            Vector3 suelo = (Vector3)p - arriba * 0.5f;
            var raiz = new GameObject(c.tipo.ToString()).transform;
            raiz.SetParent(raizNivel, false);
            raiz.localPosition = suelo;
            raiz.localRotation = Quaternion.FromToRotation(Vector3.up, arriba);
            c.objeto = raiz.gameObject;
            var esfera = Formas.EsferaComun;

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
                    break;
                }
                case TipoCelda.Tinta:
                {
                    var gota = Pieza("Gota", raiz, esfera, Mat("tinta" + c.color, rec.Solido, Colores.Tono(c.color), c.color, 0f, 0.35f));
                    gota.transform.localScale = Vector3.one * 0.36f;
                    gota.transform.localPosition = Vector3.up * 0.4f;
                    var charco = Pieza("Charco", raiz, Formas.De("cilindro"), gota.GetComponent<Renderer>().sharedMaterial);
                    charco.transform.localScale = new Vector3(0.7f, 0.02f, 0.7f);
                    charco.transform.localPosition = Vector3.up * 0.015f;
                    animados.Add(new Animado { tr = gota.transform, basePos = gota.transform.localPosition, flota = true, fase = p.x * 1.3f + p.z });
                    break;
                }
                case TipoCelda.Limpiador:
                {
                    var burbuja = Pieza("Burbuja", raiz, esfera, Mat("limpiador", rec.Vidrio, new Color(0.8f, 0.95f, 1f, 0.25f)));
                    burbuja.transform.localScale = Vector3.one * 0.45f;
                    burbuja.transform.localPosition = Vector3.up * 0.42f;
                    animados.Add(new Animado { tr = burbuja.transform, basePos = burbuja.transform.localPosition, flota = true, fase = p.z });
                    break;
                }
                case TipoCelda.Llave:
                {
                    var llave = Pieza("Llave", raiz, Formas.Cubo, Mat("oro", rec.Solido, new Color(1f, 0.78f, 0.25f), 0f, 0f, 0.45f));
                    llave.transform.localScale = Vector3.one * 0.24f;
                    llave.transform.localPosition = Vector3.up * 0.42f;
                    llave.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                    animados.Add(new Animado { tr = llave.transform, basePos = llave.transform.localPosition, flota = true, gira = true, fase = p.x });
                    break;
                }
                case TipoCelda.Estrella:
                {
                    var est = Pieza("Estrella", raiz, Formas.De("gema"), Mat("estrella", rec.Solido, new Color(1f, 0.85f, 0.3f), 0f, 0f, 0.6f));
                    est.transform.localScale = new Vector3(0.5f, 0.5f, 0.22f);
                    est.transform.localPosition = Vector3.up * 0.45f;
                    var halo = Pieza("Halo", est.transform, esfera, Mat("halo", rec.Brillo, new Color(1f, 0.9f, 0.4f, 0.18f)));
                    halo.transform.localScale = Vector3.one * 1.6f;
                    animados.Add(new Animado { tr = est.transform, basePos = est.transform.localPosition, flota = true, gira = true, fase = p.y });
                    break;
                }
                case TipoCelda.Secreto:
                {
                    var brillo = Pieza("Destello", raiz, esfera, Mat("secreto", rec.Brillo, new Color(1f, 1f, 1f, 0.22f)));
                    brillo.transform.localScale = Vector3.one * 0.12f;
                    brillo.transform.localPosition = Vector3.up * 0.3f;
                    animados.Add(new Animado { tr = brillo.transform, basePos = brillo.transform.localPosition, flota = true, fase = p.x });
                    break;
                }
                case TipoCelda.Portal:
                {
                    bool a = c.simbolo == 'o' || c.simbolo == 'O';
                    Color pc = a ? new Color(0.7f, 0.3f, 1f) : new Color(0.2f, 0.9f, 1f);
                    var aro = Pieza("Aro", raiz, Formas.De("cilindro"), Mat("portalAro" + a, rec.Solido, pc, 0f, 0f, 0.5f));
                    aro.transform.localScale = new Vector3(0.85f, 0.04f, 0.85f);
                    aro.transform.localPosition = Vector3.up * 0.03f;
                    var remolino = Pieza("Remolino", raiz, Formas.De("hexagono"), Mat("portalRem" + a, rec.Brillo, new Color(pc.r, pc.g, pc.b, 0.45f)));
                    remolino.transform.localScale = new Vector3(1.2f, 0.02f, 1.2f);
                    remolino.transform.localPosition = Vector3.up * 0.06f;
                    var columna = Pieza("Columna", raiz, Formas.De("cilindro"), Mat("portalCol" + a, rec.Brillo, new Color(pc.r, pc.g, pc.b, 0.15f)));
                    columna.transform.localScale = new Vector3(0.7f, 1.2f, 0.7f);
                    columna.transform.localPosition = Vector3.up * 0.6f;
                    animados.Add(new Animado { tr = remolino.transform, gira = true });
                    break;
                }
                case TipoCelda.InvColor:
                {
                    var giro = new GameObject("Giro").transform;
                    giro.SetParent(raiz, false);
                    giro.localPosition = Vector3.up * 0.42f;
                    var g1 = Pieza("A", giro, Formas.De("gema"), Mat("invA", rec.Solido, Colores.Tono(Colores.Rojo), 0f, 0f, 0.4f));
                    var g2 = Pieza("B", giro, Formas.De("gema"), Mat("invB", rec.Solido, Colores.Tono(Colores.Verde), 0f, 0f, 0.4f));
                    g1.transform.localScale = g2.transform.localScale = Vector3.one * 0.22f;
                    g1.transform.localPosition = Vector3.right * 0.16f;
                    g2.transform.localPosition = Vector3.left * 0.16f;
                    var sim = Pieza("Signo", raiz, Formas.Cubo, Mat("signo", rec.Solido, Color.white, 0f, 0f, 0.5f));
                    sim.transform.localScale = new Vector3(0.06f, 0.22f, 0.06f);
                    sim.transform.localPosition = Vector3.up * 0.75f;
                    animados.Add(new Animado { tr = giro, orbita = true });
                    break;
                }
                case TipoCelda.InvControl:
                {
                    var giro = new GameObject("Flechas").transform;
                    giro.SetParent(raiz, false);
                    giro.localPosition = Vector3.up * 0.42f;
                    var mt = Mat("invCtrl", rec.Solido, new Color(1f, 0.4f, 0.85f), 0f, 0f, 0.4f);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var barra = Pieza("Barra", giro, Formas.Cubo, mt);
                        barra.transform.localScale = new Vector3(0.42f, 0.07f, 0.07f);
                        barra.transform.localPosition = new Vector3(0, k * 0.08f, 0);
                        var punta = Pieza("Punta", giro, Formas.De("gema"), mt);
                        punta.transform.localScale = Vector3.one * 0.16f;
                        punta.transform.localPosition = new Vector3(k * 0.23f, k * 0.08f, 0);
                    }
                    animados.Add(new Animado { tr = giro, gira = true });
                    break;
                }
                case TipoCelda.Control:
                {
                    var disco = Pieza("Disco", raiz, Formas.De("cilindro"), Mat("control", rec.Solido, new Color(0.9f, 0.92f, 1f), 0f, 0f, 0.2f));
                    disco.transform.localScale = new Vector3(0.7f, 0.04f, 0.7f);
                    disco.transform.localPosition = Vector3.up * 0.02f;
                    break;
                }
                case TipoCelda.Picos:
                    Pieza("Picos", raiz, MallaPicos(), Mat("picos", rec.Solido, new Color(0.35f, 0.33f, 0.4f), 0f, 0f, 0f));
                    break;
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
            var m = new Mancha { celda = p, n = mapa.ArribaDe(p) };
            var go = Pieza("Mancha", raizNivel, Formas.EsferaComun, Mat("mancha", rec.Solido, new Color(0.16f, 0.1f, 0.22f), 0f, 0f, 0.05f));
            m.tr = go.transform;
            m.tr.localRotation = Quaternion.FromToRotation(Vector3.up, (Vector3)m.n);
            var ojo = Pieza("Ojo", m.tr, Formas.EsferaComun, Mat("ojoMancha", rec.Solido, new Color(1f, 0.3f, 0.35f), 0f, 0f, 0.6f));
            ojo.transform.localScale = new Vector3(0.28f, 0.5f, 0.28f);
            ojo.transform.localPosition = new Vector3(0f, 0.35f, 0.25f);
            foreach (var d in Mapa.Ejes)
            {
                if (Mapa.Dot(d, m.n) != 0) continue;
                if (CeldaLibreMancha(p + d, m.n)) { m.dir = d; break; }
            }
            m.desde = m.hasta = PuntoMancha(p, m.n);
            m.tr.localPosition = m.desde;
            m.t = 1f;
            manchas.Add(m);
        }

        bool CeldaLibreMancha(Vector3Int c, Vector3Int n) => !mapa.HayBloque(c) && mapa.HayBloque(c - n);
        static Vector3 PuntoMancha(Vector3Int c, Vector3Int n) => (Vector3)c - (Vector3)n * 0.32f;

        /// <summary>Estructuras flotantes de formas distintas alrededor del nivel (solo decoración).</summary>
        void Decorar()
        {
            if (raizNivel == null) return;
            var rnd = new System.Random(indice * 31 + 7);
            Vector3 centro = ((Vector3)mapa.min + (Vector3)mapa.max) * 0.5f;
            float radio = Mathf.Max(8f, ((Vector3)(mapa.max - mapa.min)).magnitude * 0.6f + 6f);
            string[] formas = { "gema", "hexagono", "cilindro", "redondo" };
            for (int i = 0; i < 10; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float r = radio * (1f + (float)rnd.NextDouble() * 0.6f);
                Vector3 pos = centro + new Vector3(Mathf.Cos(a) * r, (float)rnd.NextDouble() * 12f - 4f, Mathf.Sin(a) * r);
                var c = Colores.Tono(1 + rnd.Next(6));
                var go = Pieza("Deco", raizNivel, Formas.De(formas[rnd.Next(formas.Length)]),
                    Mat("deco" + i % 6, rec.Vidrio, new Color(c.r, c.g, c.b, 0.2f)));
                go.transform.localPosition = pos;
                go.transform.localScale = Vector3.one * (1.5f + (float)rnd.NextDouble() * 3f);
                go.transform.localRotation = Random.rotation;
                animados.Add(new Animado { tr = go.transform, basePos = pos, flota = true, gira = true, fase = i });
            }
        }

        // ------------------------------------------------------------------ Corredor

        void CrearCorredor()
        {
            corredor = new GameObject("Corredor").transform;
            corredor.SetParent(mundo, false);
            slime = Slime.Crear(corredor, rec);
            estela = corredor.gameObject.AddComponent<TrailRenderer>();
            estela.time = 0.35f;
            estela.minVertexDistance = 0.05f;
            estela.widthMultiplier = 0.2f;
            estela.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            estela.sharedMaterial = Mat("estela", rec.Brillo, Color.white);
            estela.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            corredor.gameObject.SetActive(false);
        }

        void ColocarCorredor()
        {
            corredor.localPosition = Motor.Punto(pose, Altura);
            corredor.localRotation = pose.Rotacion;
            slime.gameObject.SetActive(true);
            slime.corriendo = false;
            estela.Clear();
            estela.emitting = true;
        }

        void AplicarColor(int nuevo, bool conEfecto)
        {
            bool cambio = nuevo != color;
            color = nuevo;
            if (nuevo >= 1 && nuevo <= 6) coloresVistos |= 1 << nuevo;
            if (coloresVistos == 0b1111110) Progreso.Otorgar("arcoiris");
            Color c = ColorVisual;
            slime.PonerColor(c, nuevo, nuevo == Colores.Cristal);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(nuevo == Colores.Cristal ? 0.25f : 0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            estela.colorGradient = g;
            if (conEfecto && cambio)
            {
                son.TocarColor(nuevo);
                Salpicadura.Lanzar(this, mundo, rec.Brillo, corredor.position, corredor.up, c, mundo.localScale.x * 0.35f);
                slime.Impulso(0.5f);
            }
        }

        Color ColorVisual => color == Colores.Cristal ? new Color(0.8f, 0.95f, 1f) : Colores.Tono(color);
        bool Comodin => arcoirisHasta > Time.time;

        void ActivarArcoiris()
        {
            if (!arcoirisDisponible || estado != Estado.Corriendo) return;
            arcoirisDisponible = false;
            arcoirisHasta = Time.time + 8f;
            slime.arcoiris = true;
            son.Estrella();
            ui.Aviso("¡Esfera arcoíris! 8 s pisando cualquier color");
        }

        // ------------------------------------------------------------------ Bucle

        void Update()
        {
            LeerEntrada(out bool toque, out Vector2 posToque, out Entrada gesto, out Vector2 arrastre);
            AnimarObjetos();
            if (slime.arcoiris && !Comodin) slime.arcoiris = false;

            switch (estado)
            {
                case Estado.Menu:
                    minimapa.Actualizar(cam);
                    ui.Etiquetas(cam, minimapa.centros, mapasMenu);
                    if (arrastre != Vector2.zero) minimapa.Desplazar(arrastre.y);
                    if (toque)
                    {
                        int i = minimapa.Tocado(cam, posToque);
                        if (i >= 0)
                        {
                            if (Progreso.Disponible(i)) AbrirPrevio(i);
                            else ui.Aviso("Completa el nivel anterior para abrir este");
                        }
                    }
                    tiempoMenu -= Time.deltaTime;
                    if (tiempoMenu <= 0f)
                    {
                        tiempoMenu = 0.5f;
                        ui.ActualizarMenu(Progreso.EstrellasTotales(mapasMenu.Count), mapasMenu.Count * 3, Progreso.VistaActual);
                    }
                    break;

                case Estado.Previo:
                case Estado.Medallas:
                    minimapa.Actualizar(cam);
                    break;

                case Estado.Listo:
                    vistas.Seguir(corredor, false);
                    if (toque) { estado = Estado.Corriendo; ui.Mensaje(null, null); slime.corriendo = true; }
                    break;

                case Estado.Corriendo:
                    if (gesto == Entrada.Ninguna) gesto = vistas.GestoCabeza();
                    if (gesto != Entrada.Ninguna) { pendiente = gesto; pendienteHasta = Time.time + VidaOrden; }
                    Avanzar(Time.deltaTime);
                    MoverManchas(Time.deltaTime);
                    if (estado == Estado.Corriendo) ComprobarManchas();
                    vistas.Seguir(corredor, false);
                    ActualizarHud();
                    break;

                case Estado.Muerto:
                    MoverManchas(Time.deltaTime);
                    vistas.Seguir(corredor, false);
                    if (gesto != Entrada.Ninguna) { pendiente = gesto; pendienteHasta = Time.time + VidaOrden + 1.2f; }
                    break;

                case Estado.Ganado:
                case Estado.Terminado:
                    vistas.Seguir(corredor, false);
                    if (toque) EntrarMenu();
                    break;
            }
        }

        void ActualizarHud()
        {
            if (mapa == null) return;
            ui.ActualizarHud(infinito ? "Infinito" : mapa.datos.titulo, intentoActual, llaves, mapa.llavesTotales, estrellasRun,
                             mapa.estrellasTotales, invertido, distancia, Progreso.RecordInfinito, infinito);
            ui.ColorActual(color, Comodin);
            ui.Arcoiris(arcoirisDisponible, Mathf.Max(0f, arcoirisHasta - Time.time));
        }

        void Avanzar(float dt)
        {
            if (!moviendo) IniciarPaso();
            if (estado != Estado.Corriendo) return;
            t += dt * velocidad / factorPaso;
            float u = Mathf.Clamp01(t);
            float s = u * u * (3f - 2f * u);
            corredor.localPosition = Bezier(pA, pC, pB, u);
            corredor.localRotation = mov.tipo == TipoMovimiento.Abajo
                ? rA * Quaternion.AngleAxis(-180f * s, Vector3.forward)
                : Quaternion.Slerp(rA, rB, s);
            AnimarDinamicos(s);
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
            seguroPose = pose; seguroColor = color; seguroK = pasoK; seguroInvertido = invertido;
            Entrada e = Entrada.Ninguna;
            if (pendiente != Entrada.Ninguna)
            {
                if (Time.time <= pendienteHasta) e = pendiente;
                else { pendiente = Entrada.Ninguna; son.Rebote(); }
            }
            Entrada real = e;
            if (invertido && (e == Entrada.Izquierda || e == Entrada.Derecha)) real = e == Entrada.Izquierda ? Entrada.Derecha : Entrada.Izquierda;
            mov = Motor.Paso(mapa, pose, color, llaves, real, Comodin);
            if (e != Entrada.Ninguna && mov.entradaUsada) { pendiente = Entrada.Ninguna; son.Giro(); slime.Impulso(0.25f); }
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
            PrepararDinamicos(pasoK + 1);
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
            pasoK++;
            mapa.AplicarPaso(pasoK);
            AnimarDinamicos(1f);
            // el mapa se movió: ¿sigue el apoyo? ¿te aplastó algo?
            if (!mapa.HayBloque(pose.p - pose.n)) { Morir("¡Caíste!"); return; }
            if (mapa.HayBloque(pose.p)) { Morir("¡Aplastado!"); return; }

            pasosCabezaAbajo = pose.n == Vector3Int.down ? pasosCabezaAbajo + 1 : 0;
            if (pasosCabezaAbajo >= 15) Progreso.Otorgar("cabeza_abajo");
            if (pose.p != anterior.p) Llegar(pose.p);
            if (estado == Estado.Corriendo && iman) Imantar();
            if (infinito && estado == Estado.Corriendo) AvanzarInfinito();
        }

        void Llegar(Vector3Int p)
        {
            var c = mapa.CeldaEn(p);
            if (c == null) return;
            switch (c.tipo)
            {
                case TipoCelda.Tinta: AplicarColor(Colores.Mezclar(color, c.color), true); break;
                case TipoCelda.Limpiador: AplicarColor(Colores.Cristal, true); break;
                case TipoCelda.InvColor: AplicarColor(Colores.Invertir(color), true); break;
                case TipoCelda.InvControl:
                    invertido = !invertido;
                    son.Portal();
                    slime.Impulso(0.6f);
                    ui.Aviso(invertido ? "¡Controles invertidos!" : "Controles normales", 1.5f);
                    break;
                case TipoCelda.Llave:
                case TipoCelda.Estrella:
                case TipoCelda.Secreto:
                    Recoger(c);
                    break;
                case TipoCelda.Control:
                    ctrlPose = pose; ctrlColor = color; ctrlK = pasoK; ctrlInvertido = invertido;
                    if (!c.usada)
                    {
                        c.usada = true;
                        var r = c.objeto.GetComponentInChildren<Renderer>();
                        if (r != null) r.sharedMaterial = Mat("controlActivo", rec.Solido, new Color(0.4f, 1f, 0.6f), 0f, 0f, 0.4f);
                        son.Llave();
                        ui.Aviso("Punto de control", 1.2f);
                    }
                    break;
                case TipoCelda.Picos: Morir("¡Picos!"); break;
                case TipoCelda.Meta: Ganar(); break;
                case TipoCelda.Portal: Teletransportar(c); break;
            }
        }

        void Recoger(Celda c)
        {
            if (c.usada) return;
            c.usada = true;
            if (c.objeto != null) c.objeto.SetActive(false);
            switch (c.tipo)
            {
                case TipoCelda.Llave:
                    llaves++;
                    son.Llave();
                    Salpicadura.Lanzar(this, mundo, rec.Brillo, corredor.position, corredor.up, new Color(1f, 0.8f, 0.3f), mundo.localScale.x * 0.3f);
                    break;
                case TipoCelda.Estrella:
                    estrellasRun |= 1 << c.indice;
                    son.Estrella();
                    Salpicadura.Lanzar(this, mundo, rec.Brillo, corredor.position, corredor.up, new Color(1f, 0.9f, 0.4f), mundo.localScale.x * 0.4f);
                    ui.Aviso("¡Estrella!", 1.2f);
                    break;
                case TipoCelda.Secreto:
                    son.Medalla();
                    ui.Aviso("¡Encontraste un rincón secreto!");
                    Progreso.Otorgar("explorador");
                    break;
            }
        }

        /// <summary>Ítem imán: recoge estrellas y llaves en las celdas vecinas.</summary>
        void Imantar()
        {
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                    {
                        var c = mapa.CeldaEn(pose.p + new Vector3Int(x, y, z));
                        if (c != null && !c.usada && (c.tipo == TipoCelda.Estrella || c.tipo == TipoCelda.Llave)) Recoger(c);
                    }
        }

        void Teletransportar(Celda c)
        {
            Vector3Int destino;
            if (c.conDestino) destino = c.destino;
            else if (!mapa.portales.TryGetValue(Mapa.Pareja(c.simbolo), out destino)) return;
            var n = mapa.ArribaDe(destino);
            Vector3Int f = pose.f;
            if (Mapa.Dot(f, n) != 0)
            {
                f = pose.n;
                if (Mapa.Dot(f, n) != 0)
                    foreach (var e in Mapa.Ejes) if (Mapa.Dot(e, n) == 0) { f = e; break; }
            }
            var color0 = ColorVisual;
            Salpicadura.Lanzar(this, mundo, rec.Brillo, corredor.position, corredor.up, new Color(0.7f, 0.4f, 1f), mundo.localScale.x * 0.5f);
            pose = new Pose(destino, n, f);
            corredor.localPosition = Motor.Punto(pose, Altura);
            corredor.localRotation = pose.Rotacion;
            estela.Clear();
            Salpicadura.Lanzar(this, mundo, rec.Brillo, corredor.position, corredor.up, color0, mundo.localScale.x * 0.5f);
            son.Portal();
            slime.Impulso(0.8f);
            Progreso.SumarPortal();
        }

        void AbrirBloque(Vector3Int p)
        {
            var b = mapa.BloqueEn(p);
            if (b == null) return;
            mapa.bloques.Remove(p);
            son.Puerta();
            if (b.objeto != null) StartCoroutine(Encoger(b.objeto, 0.3f));
        }

        // ------------------------------------------------------------------ Bloques dinámicos

        void PrepararDinamicos(int kSiguiente)
        {
            foreach (var d in mapa.dinamicos)
            {
                d.En(kSiguiente, out bool esta, out Vector3Int p, out int c);
                if (!tweens.TryGetValue(d, out var tw)) { tw = new Tween(); tweens[d] = tw; }
                tw.desde = d.pos;
                tw.hasta = p;
                tw.escDesde = d.presente ? 1f : 0.01f;
                tw.escHasta = esta ? 1f : 0.01f;
                tw.cambiaColor = c != d.bloque.color;
                tw.colorHasta = c;
            }
        }

        void AnimarDinamicos(float u)
        {
            foreach (var kv in tweens)
            {
                var d = kv.Key; var tw = kv.Value;
                var go = d.bloque.objeto;
                if (go == null) continue;
                go.transform.localPosition = Vector3.Lerp(tw.desde, tw.hasta, u);
                go.transform.localScale = Vector3.one * Mathf.Lerp(tw.escDesde, tw.escHasta, u);
                if (tw.cambiaColor && u >= 0.5f)
                {
                    go.GetComponent<Renderer>().sharedMaterial = MatBloque(tw.colorHasta, true);
                    tw.cambiaColor = false;
                }
            }
        }

        void SincronizarDinamicos()
        {
            foreach (var d in mapa.dinamicos)
            {
                var go = d.bloque.objeto;
                if (go == null) continue;
                go.transform.localPosition = d.pos;
                go.transform.localScale = Vector3.one * (d.presente ? 1f : 0.01f);
                go.GetComponent<Renderer>().sharedMaterial = MatBloque(d.bloque.color, true);
            }
            tweens.Clear();
        }

        // ------------------------------------------------------------------ Modo infinito

        void AvanzarInfinito()
        {
            int d = Mathf.Max(0, pose.p.z - mapa.inicio.z);
            if (d > distancia)
            {
                distancia = d;
                velocidad = Mathf.Min(4.2f, 2.4f + distancia * 0.004f) * (lento ? 0.8f : 1f);
                if (distancia >= 500) Progreso.Otorgar("maraton");
                if (distancia >= 2000) Progreso.Otorgar("ultramaraton");
                if (distancia >= proximoPremio)
                {
                    proximoPremio += 200;
                    var it = (Item)Random.Range(0, 4);
                    Progreso.DarItem(it);
                    ui.Aviso($"¡{distancia} m! Ganaste: {Progreso.NombreItem(it)}");
                    son.Estrella();
                }
            }
            if (gen.ZFrente < pose.p.z + 40)
            {
                gen.Extender(pose.p.z + 45, distancia);
                foreach (var q in gen.nuevosBloques) if (mapa.bloques.TryGetValue(q, out var b) && b.objeto == null) CrearBloque(q, b);
                foreach (var q in gen.nuevasCeldas) if (mapa.celdas.TryGetValue(q, out var c) && c.objeto == null) CrearCelda(q, c);
            }
            if (++pasosDesdeRecorte >= 12)
            {
                pasosDesdeRecorte = 0;
                var bs = new List<Bloque>(); var cs = new List<Celda>();
                gen.Recortar(pose.p.z - 16, bs, cs);
                foreach (var b in bs) if (b.objeto != null) Destroy(b.objeto);
                foreach (var c in cs) if (c.objeto != null) Destroy(c.objeto);
            }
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
                m.tr.localPosition = Vector3.Lerp(m.desde, m.hasta, u);
                float latido = 1f + 0.12f * Mathf.Sin(Time.time * 9f);
                m.tr.localScale = new Vector3(0.62f * latido, 0.34f / latido, 0.62f * latido);
            }
        }

        void ComprobarManchas()
        {
            foreach (var m in manchas)
                if (Vector3.Distance(m.tr.localPosition, corredor.localPosition) < 0.45f) { Morir("¡Te atrapó una mancha!"); return; }
        }

        // ------------------------------------------------------------------ Muerte y victoria

        void Morir(string motivo)
        {
            if (estado != Estado.Corriendo) return;
            estado = Estado.Muerto;
            moviendo = false;
            pendiente = Entrada.Ninguna;
            son.Chapoteo();
            son.Muerte();
            Salpicadura.Lanzar(this, mundo, rec.Brillo, corredor.position, corredor.up, ColorVisual, mundo.localScale.x);
            slime.gameObject.SetActive(false);
            slime.corriendo = false;
            estela.emitting = false;
            caidasNivel++;

            if (escudo)
            {
                escudo = false;
                ui.Mensaje(motivo, "¡El escudo te salvó! No pierdes vida");
                StartCoroutine(Reaparecer(seguroPose, seguroColor, seguroK, seguroInvertido, 1.3f));
                return;
            }
            Progreso.PerderVida();
            if (infinito)
            {
                bool record = Progreso.NuevoRecord(distancia);
                estado = Estado.Terminado;
                ui.Mensaje(record ? "¡Nuevo récord!" : motivo, $"Llegaste a {distancia} m · récord {Progreso.RecordInfinito} m\nToca para volver al mapa");
                return;
            }
            Progreso.SumarIntento(indice);
            intentoActual = Progreso.Intentos(indice);
            if (Progreso.Vidas <= 0)
            {
                estado = Estado.Terminado;
                int s = Progreso.SegundosParaVida;
                ui.Mensaje("Sin vidas", $"La próxima vida llega en {s / 60:00}:{s % 60:00}\nToca para volver al mapa");
                return;
            }
            ui.Mensaje(motivo, $"Intento {intentoActual} · vidas {Progreso.Vidas}");
            StartCoroutine(Reaparecer(ctrlPose, ctrlColor, ctrlK, ctrlInvertido, 1.0f));
        }

        IEnumerator Reaparecer(Pose p, int c, int k, bool inv, float espera)
        {
            yield return new WaitForSeconds(espera);
            pose = p;
            pasoK = k;
            invertido = inv;
            mapa.AplicarPaso(pasoK);
            SincronizarDinamicos();
            AplicarColor(c, false);
            ColocarCorredor();
            vistas.Seguir(corredor, true);
            t = 0f;
            ui.Mensaje(null, null);
            yield return new WaitForSeconds(0.35f);
            slime.corriendo = true;
            estado = Estado.Corriendo;
        }

        void Ganar()
        {
            estado = Estado.Ganado;
            moviendo = false;
            slime.corriendo = false;
            son.Victoria();
            Salpicadura.Lanzar(this, mundo, rec.Brillo, corredor.position, corredor.up, new Color(1f, 0.85f, 0.4f), mundo.localScale.x * 1.2f);
            bool primera = Progreso.Completar(indice, estrellasRun, niveles.Length);
            int n = 0; for (int m = estrellasRun; m != 0; m >>= 1) n += m & 1;
            string extra = "";
            if (primera)
            {
                var it = (Item)Random.Range(0, 4);
                Progreso.DarItem(it);
                extra = $"\nPremio: {Progreso.NombreItem(it)}";
            }
            if (indice == 0) Progreso.Otorgar("primer_paso");
            if (caidasNivel == 0) Progreso.Otorgar("sin_rasgunos");
            if (Progreso.ContarEstrellas(indice) >= 3) Progreso.Otorgar("cazaestrellas");
            if (Progreso.EstrellasTotales(mapasMenu.Count) >= mapasMenu.Count * 3) Progreso.Otorgar("constelacion");
            bool todos = true;
            for (int i = 0; i < mapasMenu.Count; i++) todos &= Progreso.Completado(i);
            if (todos) Progreso.Otorgar("corona");
            if (vistas.Modo == Vista.Primera) Progreso.Otorgar("ojos_slime");
            if (vistas.Modo == Vista.RV || vistas.Modo == Vista.RA) Progreso.Otorgar("otra_realidad");
            if (indice == niveles.Length - 1 && !usoItems) Progreso.Otorgar("a_pelo");
            ui.Mensaje("¡Nivel completado!", $"Estrellas {n}/{mapa.estrellasTotales} · caídas {caidasNivel}{extra}\nToca para volver al mapa");
        }

        // ------------------------------------------------------------------ Entrada

        void LeerEntrada(out bool toque, out Vector2 pos, out Entrada gesto, out Vector2 arrastre)
        {
            toque = false;
            gesto = Entrada.Ninguna;
            arrastre = Vector2.zero;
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
                toqueInicio = toqueUltimo = pos;
                toqueEnInterfaz = Interfaz.SobreInterfaz();
            }
            else if (presionado && tocando)
            {
                if (!toqueEnInterfaz) arrastre = pos - toqueUltimo;
                toqueUltimo = pos;
                Vector2 d = pos - toqueInicio;
                if (!gestoHecho && !toqueEnInterfaz && d.magnitude > umbral)
                {
                    gestoHecho = true;
                    if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) gesto = d.x > 0 ? Entrada.Derecha : Entrada.Izquierda;
                    else if (d.y < 0) gesto = Entrada.Abajo;
                }
            }
            else if (!presionado && tocando)
            {
                tocando = false;
                if (!gestoHecho && !toqueEnInterfaz) toque = true;
            }
            if (estado == Estado.Menu) gesto = Entrada.Ninguna;

            var k = Keyboard.current;
            if (k != null)
            {
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) gesto = Entrada.Izquierda;
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) gesto = Entrada.Derecha;
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) gesto = Entrada.Abajo;
                if (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) { toque = true; pos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f); }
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
                if (a.orbita) a.tr.Rotate(0f, 160f * Time.deltaTime, 0f, Space.Self);
            }
            if (slime != null) slime.velocidad = velocidad;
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
    }
}
