using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Arranca todo (ciudad, jugador, cámara, tráfico, peatones, tren, día/noche, misiones) y lleva
    /// la economía: dinero, agua, estado del pedido, nivel de búsqueda, compras, medallas y logros.
    /// </summary>
    public class Juego : MonoBehaviour
    {
        public static Juego Instancia { get; private set; }

        public Jugador jugador;
        public Tiempo tiempo;
        public Trafico trafico;
        public Peatones peatones;
        public Tren tren;
        public Actividades actividades;
        public Interfaz interfaz;
        public CiudadDatos datos;
        public Camara camara;
        public Secuencias secuencias;
        public Ruta ruta;
        public Animales animales;
        public Clima clima;
        // destino del GPS elegido por el jugador
        public Vector3? destinoGPS;
        public string destinoNombre = "";
        public bool gpsMision;
        public bool GpsActivo => gpsMision || destinoGPS.HasValue;
        public void ElegirDestino(Vector3 p, string nombre) { destinoGPS = p; destinoNombre = nombre; gpsMision = false; }
        public void GpsALaMision() { gpsMision = true; destinoGPS = null; destinoNombre = "Misión"; }
        public void QuitarGps() { gpsMision = false; destinoGPS = null; }
        public float salud = 100f, energia = 100f;
        float timerAvisoSalud;
        bool desmayado;
        Lugar zonaAgua, zonaHospital;

        // estado
        public float agua = 500f, capacidad = 500f;
        public int Buscado { get; private set; }
        public bool HoraPico;
        public float TiempoExtra { get; private set; }
        float faroAlcance = 16f;
        float visibilidadRopa;
        float timerBuscado, timerGuardar, aguaSonido;
        float distanciaPrevia;
        Lugar zonaTienda;

        public bool PanelAbierto => interfaz != null && interfaz.PanelAbierto;
        public float FactorAgua => agua > 0 ? (agua < capacidad * .12f ? .85f : 1f) : .55f;
        public float FactorSalud => salud < 35f ? .78f : 1f;
        public float FactorEnergia => energia <= 0 ? .5f : (energia < 15f ? .8f : 1f);
        public bool Lesionado => salud < 35f;
        public float Visibilidad => tiempo != null && tiempo.EsDeNoche ? (visibilidadRopa > 0 ? 28f : 12f) : 16f;

        void Awake()
        {
            Instancia = this;
            Application.targetFrameRate = 60;
            QualitySettings.pixelLightCount = 2;
            QualitySettings.shadows = ShadowQuality.Disable;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Progreso.Cargar();
            Controles.ModoBotones = Progreso.D.modoBotones || !Controles.HaySensor;
            Controles.InvertirGiro = Progreso.D.invertirGiro;
            Controles.Sensibilidad = Progreso.D.sensibilidad;
            salud = Progreso.D.salud; energia = Progreso.D.energia;
            Sonidos.Volumen = Progreso.D.volumen;

            var rec = Recursos.Instancia != null ? Recursos.Instancia : FindFirstObjectByType<Recursos>();
            Mundo.matCiudad = rec != null && rec.ciudad != null ? rec.ciudad : new Material(Shader.Find("PedalExpress/Ciudad"));
            Mundo.matBrillo = rec != null && rec.brillo != null ? rec.brillo : new Material(Shader.Find("PedalExpress/Brillo"));
            Mundo.matBrilloNoche = rec != null && rec.brilloNoche != null ? rec.brilloNoche : new Material(Shader.Find("PedalExpress/Brillo"));
            Mundo.matBrilloNoche.SetFloat("_SoloNoche", 1f);
            Mundo.matCielo = rec != null && rec.cielo != null ? rec.cielo : new Material(Shader.Find("PedalExpress/Cielo"));
            RenderSettings.skybox = Mundo.matCielo;
            Mundo.matSombra = rec != null && rec.sombra != null ? rec.sombra : null;
            if (Mundo.matSombra == null) { var sh = Shader.Find("PedalExpress/Sombra"); if (sh != null) Mundo.matSombra = new Material(sh); }
            if (Mundo.matSombra != null) Mundo.matSombra.enableInstancing = true;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

            // ciudad: OpenStreetMap si hay un mapa, si no procedural
            if (rec != null && rec.mapaOSM != null)
            {
                try { datos = CargadorOSM.Cargar(rec.mapaOSM.text, rec.nombreCiudad); }
                catch (System.Exception ex) { Debug.LogError("[Forja3D] Error leyendo el mapa OSM: " + ex.Message); datos = null; }
            }
            if (datos == null) datos = GeneradorCiudad.Generar();
            // modelos de Meshy (si ya se guardaron con guardar_asset) y su dibujante por lotes
            ModelosForja.Registrar(rec != null ? rec.modelos : null, rec != null && rec.modelo != null ? rec.modelo.shader : null);
            gameObject.AddComponent<Instanciador>();
            var raiz = new GameObject("Ciudad").transform;
            Mundo.raiz = raiz;
            ConstructorCiudad.Construir(datos, raiz);

            // tiempo
            tiempo = gameObject.AddComponent<Tiempo>();
            tiempo.hora = Progreso.D.hora;
            tiempo.sol = rec != null && rec.sol != null ? rec.sol : FindFirstObjectByType<Light>();
            tiempo.Aplicar();

            // jugador
            var jgo = new GameObject("Jugador");
            jugador = jgo.AddComponent<Jugador>();
            AplicarEquipo();
            var casa = datos.Primero("casa");
            if (casa != null) { jugador.Reaparecer(casa.pos + casa.frente * 3f, casa.frente); zonaTienda = casa; }
            else ReaparecerEnCalle();

            // cámara
            var cam = Camera.main;
            if (cam == null) { var cg = new GameObject("Camara") { tag = "MainCamera" }; cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>(); }
            cam.farClipPlane = 600f;
            cam.nearClipPlane = .2f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camara = cam.gameObject.AddComponent<Camara>();
            camara.objetivo = jugador;
            cam.transform.position = jugador.transform.position - jugador.AdelantePlano * 6f + Vector3.up * 3f;
            cam.gameObject.AddComponent<Sonidos>();

            // mundo vivo
            trafico = new GameObject("Trafico").AddComponent<Trafico>();
            trafico.Iniciar(datos);
            peatones = new GameObject("Peatones").AddComponent<Peatones>();
            peatones.Iniciar(datos);
            tren = new GameObject("Tren").AddComponent<Tren>();
            tren.Iniciar(datos);
            animales = new GameObject("Animales").AddComponent<Animales>();
            animales.Iniciar(datos);
            clima = gameObject.AddComponent<Clima>();
            clima.tiempo = tiempo;
            ruta = gameObject.AddComponent<Ruta>();
            ruta.Iniciar(datos);
            secuencias = gameObject.AddComponent<Secuencias>();
            secuencias.Iniciar(this);
            AplicarCalidad();

            actividades = new Actividades(this, datos);
            interfaz = gameObject.AddComponent<Interfaz>();
            interfaz.Iniciar(this);
            distanciaPrevia = 0;

            if (!Progreso.D.tutorial)
            {
                Progreso.D.tutorial = true;
                Ofrecer(new Oferta
                {
                    titulo = "Pedal Express", si = "¡A rodar!", no = null,
                    texto = "Eres repartidor en bici en " + datos.nombreCiudad + ". Entrega pedidos, haz trucos, gana medallas y mejora tu equipo.\n\n" +
                            "• Toca los pedales IZQ y DER alternando para avanzar: más ritmo, más velocidad. Los dos a la vez = frenar.\n" +
                            "• Inclina el teléfono como volante para girar (botón CENTRAR para calibrar).\n" +
                            "• Levanta el teléfono de golpe hacia arriba para SALTAR.\n" +
                            "• En el aire desliza el dedo: arriba = mortal atrás, abajo = mortal adelante, lados = giro 360. Pellizca = sin manos, abre dos dedos = Superman, toca con dos dedos = barspin, mantén un dedo = can-can.\n" +
                            "• En el suelo, desliza arriba o abajo = manual. Cae sobre barandales para hacer grind.\n" +
                            "• Cuida tu agua, tu energía y tu salud. Abre la mochila para usar vendajes o barritas.\n\n" +
                            "Ve al marcador amarillo para tu primera misión.",
                });
            }
        }

        public void AplicarCalidad()
        {
            int q = Progreso.D.calidad;
            trafico.maximo = q == 0 ? 10 : (q == 1 ? 18 : 26);
            peatones.maximo = q == 0 ? 12 : (q == 1 ? 24 : 36);
            if (Camera.main != null) Camera.main.farClipPlane = q == 0 ? 380f : (q == 1 ? 600f : 900f);
            QualitySettings.antiAliasing = q == 2 ? 4 : (q == 1 ? 2 : 0);
        }

        // ------------------------------------------------------------------ equipo

        public Atuendo AtuendoActual()
        {
            var D = Progreso.D;
            var casco = Catalogo.Buscar(D.casco);
            return new Atuendo
            {
                casco = casco != null ? casco.color : Color.white,
                formaCasco = casco != null ? casco.forma : "casco",
                playera = (Catalogo.Buscar(D.playera) ?? Catalogo.Buscar("playera_0")).color,
                pantalon = (Catalogo.Buscar(D.pantalon) ?? Catalogo.Buscar("pantalon_0")).color,
                tenis = (Catalogo.Buscar(D.tenis) ?? Catalogo.Buscar("tenis_0")).color,
                mochila = (Catalogo.Buscar(D.mochila) ?? Catalogo.Buscar("mochila_0")).color,
                piel = Catalogo.TonosPiel[Mathf.Clamp(D.piel, 0, Catalogo.TonosPiel.Length - 1)],
            };
        }

        public void AplicarEquipo()
        {
            var D = Progreso.D;
            var b = Catalogo.Buscar(D.bici) ?? Catalogo.Buscar("bici_urbana");
            jugador.Vestir(b, Catalogo.ColoresBici[Mathf.Clamp(D.colorBici, 0, Catalogo.ColoresBici.Length - 1)], AtuendoActual());
            float acelRopa = 1f;
            foreach (var id in new[] { D.playera, D.tenis }) { var a = Catalogo.Buscar(id); if (a != null) acelRopa *= a.acelExtra; }
            var pl = Catalogo.Buscar(D.playera);
            visibilidadRopa = pl != null ? pl.visibilidad : 0;
            jugador.velMax = b.vel; jugador.acel = b.acel * acelRopa; jugador.saltoF = b.salto; jugador.giroF = b.giro;
            jugador.trucosF = b.trucos; jugador.tolerancia = b.aterrizaje; jugador.agarre = b.agarre; jugador.amortiguacion = b.amortiguacion;
            capacidad = 0; faroAlcance = 16f; TiempoExtra = 0;
            foreach (var a in Catalogo.Todos)
            {
                if (a.cat != Categoria.Accesorio || !Progreso.Tiene(a.id)) continue;
                capacidad = Mathf.Max(capacidad, a.capacidad);
                faroAlcance = Mathf.Max(faroAlcance, a.faro);
                TiempoExtra = Mathf.Max(TiempoExtra, a.tiempoExtra);
                if (a.id == "amortiguador") { jugador.amortiguacion = Mathf.Min(.8f, jugador.amortiguacion + a.amortiguacion); jugador.tolerancia += 10f; }
                if (a.id == "llantas") jugador.agarre *= a.agarre;
            }
            if (capacidad <= 0) capacidad = 500f;
            agua = Mathf.Min(Mathf.Max(agua, 0), capacidad);
        }

        public bool Comprar(Articulo a)
        {
            if (a.cat == Categoria.Consumible)
            {
                if (Progreso.Consumibles(a.id) >= Progreso.MaxConsumible) { Notificar("Tu mochila ya va llena de eso", new Color(1f, .6f, .3f)); return false; }
                if (Progreso.D.dinero < a.precio) { Notificar("No te alcanza", new Color(1f, .35f, .3f)); Sonidos.Reproducir("error"); return false; }
                Progreso.D.dinero -= a.precio;
                Progreso.SumarConsumible(a.id, 1);
                Sonidos.Reproducir("compra");
                Progreso.Guardar();
                return true;
            }
            if (Progreso.Tiene(a.id)) return false;
            if (Progreso.D.dinero < a.precio) { Notificar("No te alcanza", new Color(1f, .35f, .3f)); Sonidos.Reproducir("error"); return false; }
            Progreso.D.dinero -= a.precio;
            Progreso.D.comprados.Add(a.id);
            Sonidos.Reproducir("compra");
            if (a.cat == Categoria.Bici) DesbloquearLogro("bici_nueva");
            else if (a.cat == Categoria.Accesorio && a.capacidad > 500) DesbloquearLogro("agua");
            else if (a.cat != Categoria.Accesorio) DesbloquearLogro("atuendo");
            Equipar(a);
            return true;
        }

        public void Equipar(Articulo a)
        {
            if (!Progreso.Tiene(a.id)) return;
            var D = Progreso.D;
            switch (a.cat)
            {
                case Categoria.Bici: D.bici = a.id; break;
                case Categoria.Casco: D.casco = a.id; break;
                case Categoria.Playera: D.playera = a.id; break;
                case Categoria.Pantalon: D.pantalon = a.id; break;
                case Categoria.Tenis: D.tenis = a.id; break;
                case Categoria.Mochila: D.mochila = a.id; break;
            }
            AplicarEquipo();
            Progreso.Guardar();
        }

        public bool Equipado(Articulo a)
        {
            var D = Progreso.D;
            switch (a.cat)
            {
                case Categoria.Bici: return D.bici == a.id;
                case Categoria.Casco: return D.casco == a.id;
                case Categoria.Playera: return D.playera == a.id;
                case Categoria.Pantalon: return D.pantalon == a.id;
                case Categoria.Tenis: return D.tenis == a.id;
                case Categoria.Mochila: return D.mochila == a.id;
                default: return Progreso.Tiene(a.id);
            }
        }

        public void UsarConsumible(string id)
        {
            if (Progreso.Consumibles(id) <= 0) return;
            Progreso.SumarConsumible(id, -1);
            if (id == "isotonica") { agua = capacidad; jugador.turbo = 12f; Notificar("¡Turbo isotónico!", new Color(.3f, .9f, 1f)); }
            else if (id == "agua_botella") { agua = capacidad; Notificar("Agua al máximo", new Color(.3f, .7f, 1f)); }
            else if (id == "kit_parches" && actividades.entrega != null) { actividades.entrega.condicion = Mathf.Min(100, actividades.entrega.condicion + 30); Notificar("Pedido reparado +30 %", new Color(.4f, 1f, .5f)); }
            else if (id == "vendaje") { salud = Mathf.Min(100, salud + 30); Notificar("Te pones vendajes: +30 salud", new Color(1f, .5f, .5f)); }
            else if (id == "botiquin") { salud = Mathf.Min(100, salud + 65); Notificar("Botiquín: +65 salud", new Color(1f, .5f, .5f)); }
            else if (id == "barra" || id == "barra_farm") { secuencias.Comer(false, null); energia = Mathf.Min(100, energia + 35); }
            Sonidos.Reproducir("agua");
            Progreso.Guardar();
        }

        // ------------------------------------------------------------------ ciclo

        void Update()
        {
            float dt = Time.deltaTime;
            bool enEscena = secuencias != null && secuencias.Activa;
            Controles.Habilitado = !PanelAbierto && !enEscena;
            Controles.Actualizar();
            if (enEscena && (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))) secuencias.Saltar();
            if (Controles.Mochila) interfaz.Abrir(Interfaz.Panel.Mochila);
            if (Controles.Pausa) interfaz.Abrir(Interfaz.Panel.Pausa);
            if (Controles.Mapa) interfaz.Abrir(Interfaz.Panel.Mapa);
            if (Controles.Telefono) interfaz.Abrir(Interfaz.Panel.Telefono);
            if (Controles.Timbre)
            {
                Sonidos.Reproducir("timbre", .9f);
                peatones.Timbre(jugador.transform.position, jugador.AdelantePlano);
            }

            // agua
            float esfuerzo = jugador.EnSuelo && Controles.Pedal > 0 ? Mathf.Clamp01(Mathf.Abs(jugador.Velocidad) / Mathf.Max(1, jugador.velMax)) : 0;
            var bici = Catalogo.Buscar(Progreso.D.bici);
            float consumo = (.8f + 2.8f * esfuerzo) * (bici != null ? bici.consumo : 1f);
            agua = Mathf.Max(0, agua - consumo * dt);
            Vector3 jp = jugador.transform.position;
            // energía: se gasta con el ritmo de pedaleo y se recupera un poco al rodar sin pedalear
            energia = Mathf.Clamp(energia - Controles.Cadencia * .11f * dt + (Controles.Cadencia < .5f ? .12f * dt : 0f), 0f, 100f);
            // estaciones de agua: al detenerte junto a una, el repartidor baja a rellenar su botella
            Lugar agua_ = null;
            foreach (var l in datos.lugares)
                if (l.tipo == "agua" && (l.pos - jp).sqrMagnitude < 4f * 4f) { agua_ = l; break; }
            if (agua_ != null && agua_ != zonaAgua && !enEscena && !PanelAbierto && agua < capacidad * .9f && Mathf.Abs(jugador.Velocidad) < 2.5f && jugador.EnSuelo && jugador.estado == Jugador.Estado.Normal)
            {
                zonaAgua = agua_;
                secuencias.Agua(agua_, null);
            }
            else if (agua_ == null) zonaAgua = null;
            aguaSonido -= dt;
            // hospital: curarte si estás herido
            var hosp = datos.Primero("hospital");
            if (hosp != null && !enEscena && !PanelAbierto)
            {
                bool cerca = (hosp.PuntoEntrega - jp).sqrMagnitude < 6f * 6f;
                if (cerca && zonaHospital == null && salud < 90f && Mathf.Abs(jugador.Velocidad) < 3f)
                {
                    zonaHospital = hosp;
                    int costo = CostoHospital();
                    Ofrecer(new Oferta { titulo = "Hospital General", texto = $"Salud: {salud:0}/100.\nTe pueden curar por ${costo}.", si = "Curarme", no = "Ahora no",
                        aceptar = () => { Progreso.D.dinero = Mathf.Max(0, Progreso.D.dinero - costo); secuencias.Hospital(hosp, costo, null); } });
                }
                else if (!cerca) zonaHospital = null;
            }
            // salud
            if (salud <= 0 && !desmayado && !enEscena) Desmayo();
            timerAvisoSalud -= dt;
            if (Lesionado && timerAvisoSalud <= 0) { timerAvisoSalud = 30f; Notificar("Estás lesionado: usa vendajes o ve al hospital", new Color(1f, .45f, .4f)); }

            // tiendas y casa
            if (!PanelAbierto && !enEscena && !(actividades.entrega != null && actividades.entrega.origen != null && !actividades.entrega.recogido))
            {
                Lugar zona = null;
                foreach (var l in datos.lugares)
                {
                    bool tienda = l.tipo == "tienda_ropa" || l.tipo == "tienda_bicis" || l.tipo == "tienda_accesorios" || l.tipo == "mercado" || l.tipo == "farmacia" || l.tipo == "casa";
                    if (!tienda) continue;
                    if ((l.pos - jp).sqrMagnitude < l.radio * l.radio) { zona = l; break; }
                }
                if (zona != null && zona != zonaTienda && Mathf.Abs(jugador.Velocidad) < 5f && jugador.EnSuelo)
                {
                    zonaTienda = zona;
                    interfaz.AbrirTienda(zona);
                }
                else if (zona == null) zonaTienda = null;
            }

            // búsqueda policial
            if (Buscado > 0)
            {
                timerBuscado -= dt;
                if (timerBuscado <= 0) { Buscado--; timerBuscado = 40f; }
            }

            actividades.Actualizar(dt);
            jugador.ConfigurarFaro(tiempo.Noche > .3f, faroAlcance);

            // estadísticas
            float dist = jugador.DistanciaRecorrida;
            Progreso.D.distancia += dist - distanciaPrevia;
            distanciaPrevia = dist;
            if (Progreso.D.distancia > 10000f) DesbloquearLogro("km_10");
            if (Progreso.D.distancia > 50000f) DesbloquearLogro("km_50");
            if (Progreso.D.dinero >= 5000) DesbloquearLogro("rico");

            // GPS: no indica nada hasta que eliges destino en el mapa (un lugar o "la misión")
            Vector3? destino = null;
            if (gpsMision)
            {
                destino = actividades.ObjetivoGPS();
                if (!destino.HasValue) gpsMision = false;
            }
            else if (destinoGPS.HasValue)
            {
                destino = destinoGPS;
                if ((jugador.transform.position - destinoGPS.Value).magnitude < 14f)
                {
                    Notificar("Llegaste: " + destinoNombre, new Color(.4f, .9f, 1f));
                    destinoGPS = null;
                    destino = null;
                }
            }
            ruta.Fijar(destino);
            timerGuardar -= dt;
            if (timerGuardar <= 0) { timerGuardar = 20f; Progreso.D.hora = tiempo.hora; Progreso.D.salud = salud; Progreso.D.energia = energia; Progreso.Guardar(); }
        }

        void OnApplicationPause(bool pausa) { if (pausa) { Progreso.D.hora = tiempo.hora; Progreso.Guardar(); } }

        // ------------------------------------------------------------------ eventos del jugador

        public void Notificar(string texto, Color color) { if (interfaz != null) interfaz.Notificar(texto, color); }

        public void SumarPuntos(int total, string texto, int mult)
        {
            Notificar(texto + "\n+" + total.ToString("N0") + (mult > 1 ? "  (x" + mult + ")" : ""), new Color(1f, .9f, .3f));
            Sonidos.Reproducir("moneda", .5f, 1.2f);
            int dinero = Mathf.RoundToInt(total / 250f);
            if (dinero > 0) Pagar(dinero);
            if (total > Progreso.D.mejorCombo) Progreso.D.mejorCombo = total;
            if (total >= 2000) DesbloquearLogro("combo_2000");
            if (total >= 10000) DesbloquearLogro("combo_10000");
            if (total >= 50000) DesbloquearLogro("combo_50000");
            actividades.PuntosBancados(total, jugador.transform.position);
        }

        public void RegistrarAire(int giros, int mortales, bool pose, float aire)
        {
            if (mortales >= 1) DesbloquearLogro("mortal");
            if (mortales >= 2) DesbloquearLogro("doble_mortal");
            if (giros >= 2) DesbloquearLogro("giro_720");
            if (pose) DesbloquearLogro("superman");
        }

        public void RegistrarGrind(float metros) { if (metros >= 20f) DesbloquearLogro("grind_20"); }

        public void BrechaSuperada(Brecha b, int comboPuntos)
        {
            if (b.id == "brecha_escuela") DesbloquearLogro("brecha_escuela");
            if (b.id == "brecha_hospital") DesbloquearLogro("brecha_hospital");
            actividades.Registrar(actividades.Buscar(b.id), comboPuntos, false);
        }

        public void DanarPaquete(float cuanto, bool directo) { actividades.DanarPaquete(cuanto); }

        public static void Vibrar()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (Progreso.D.vibracion && !Application.isEditor) Handheld.Vibrate();
#endif
        }

        public void Caida(string motivo, float dano)
        {
            salud = Mathf.Max(0, salud - dano);
            Vibrar();
            Notificar(motivo + $"  (-{dano:0} salud)", new Color(1f, .35f, .3f));
            DanarPaquete(20f, true);
            actividades.RevisarComidaCaida(jugador.transform.position, jugador.Adelante * Mathf.Max(3f, jugador.Velocidad));
        }

        int CostoHospital() => Mathf.RoundToInt(20 + (100 - salud) * 1.5f);

        void Desmayo()
        {
            desmayado = true;
            var h = datos.Primero("hospital");
            int costo = Mathf.Min(Progreso.D.dinero, 150);
            Progreso.D.dinero -= costo;
            if (actividades.entrega != null) actividades.FallarEntrega("Te desmayaste y el pedido se perdió.");
            Notificar("Te desmayaste… despiertas en el hospital (-$" + costo + ")", new Color(1f, .4f, .4f));
            if (h != null) { jugador.Reaparecer(h.PuntoEntrega + h.frente * 4f, h.frente); secuencias.Hospital(h, costo, () => desmayado = false); }
            else { salud = 70; desmayado = false; }
        }

        public void ComerPedido()
        {
            if (actividades.entrega == null || !actividades.entrega.recogido) return;
            secuencias.Comer(true, () =>
            {
                energia = Mathf.Min(100, energia + 60); salud = Mathf.Min(100, salud + 10);
                actividades.FallarEntrega("Te comiste el pedido. No te lo van a pagar… pero estaba delicioso.");
            });
        }

        public void ReaparecerEnCalle()
        {
            Vector3 p = jugador.transform.position;
            if (datos.PuntoCercano(p, out Vector3 q, out Arista a, out _))
            {
                Vector3 dir = (datos.PosB(a) - datos.PosA(a)).normalized;
                Vector3 der = Vector3.Cross(Vector3.up, dir);
                jugador.Reaparecer(q + der * (a.ancho * .22f) + Vector3.up * .05f, dir);
            }
        }

        public void IrACasa()
        {
            var c = datos.Primero("casa");
            if (c != null) { jugador.Reaparecer(c.pos + c.frente * 3f, c.frente); zonaTienda = c; }
        }

        public void ChoqueConAuto(Vehiculo v)
        {
            if (v.tipo == "policia") { SubirBuscado(); return; }
            if (!v.emergencia && Random.value < .35f && actividades.autoHuida == null)
            {
                v.Perseguir(jugador);
                EmpezoPersecucion(v);
            }
        }

        public void EmpezoPersecucion(Vehiculo v) { actividades.EmpezoPersecucion(v); }

        public void FinPersecucion(Vehiculo v, bool escapado)
        {
            actividades.FinPersecucion(v, escapado);
            if (escapado && v.tipo == "policia") { Buscado = 0; Notificar("¡Perdiste a la policía!", new Color(.4f, 1f, .5f)); }
            if (!escapado)
            {
                int multa = v.tipo == "policia" ? Mathf.Max(20, Progreso.D.dinero / 10) : Mathf.Max(10, Progreso.D.dinero / 20);
                Progreso.D.dinero = Mathf.Max(0, Progreso.D.dinero - multa);
                Notificar((v.tipo == "policia" ? "Multa: -$" : "Te cobraron el rayón: -$") + multa, new Color(1f, .35f, .3f));
                if (v.tipo == "policia") Buscado = 0;
            }
        }

        public void Atropello()
        {
            Notificar("¡Cuidado con los peatones!", new Color(1f, .4f, .3f));
            salud = Mathf.Max(0, salud - 6f);
            DanarPaquete(5f, true);
            SubirBuscado();
        }

        void SubirBuscado()
        {
            Buscado = Mathf.Min(3, Buscado + 1);
            timerBuscado = 40f;
        }

        public void EmpezoHuidaPerro(Perro p) { actividades.EmpezoHuidaPerro(p); }
        public void FinHuidaPerro(Perro p, bool escapo) { actividades.FinHuidaPerro(p, escapo); }
        public void PorUnPelo() { DesbloquearLogro("por_un_pelo"); Notificar("¡Por un pelo!", new Color(1f, .85f, .3f)); }

        // ------------------------------------------------------------------ dinero, medallas y logros

        public void Pagar(int cantidad)
        {
            Progreso.D.dinero += cantidad;
            if (interfaz != null) interfaz.AnimarDinero(cantidad);
        }

        static readonly int[] ValorMedalla = { 0, 60, 120, 250, 500 };

        public int PremioMedalla(Medalla antes, Medalla ahora) => ahora > antes ? ValorMedalla[(int)ahora] - ValorMedalla[(int)antes] : 0;

        public void DesbloquearLogro(string id)
        {
            if (Progreso.D.logros.Contains(id)) return;
            var l = Logros.Buscar(id);
            if (l == null) return;
            Progreso.D.logros.Add(id);
            if (l.premio > 0) Progreso.D.dinero += l.premio;
            if (interfaz != null) interfaz.MostrarLogro(l);
            Sonidos.Reproducir("logro", .9f);
            Progreso.Guardar();
        }

        // ------------------------------------------------------------------ paneles

        public void Ofrecer(Oferta o) { if (interfaz != null) interfaz.MostrarOferta(o); else pendiente = o; }
        public void MostrarResultado(Resultado r) { if (interfaz != null) interfaz.MostrarResultado(r); }
        Oferta pendiente;
        public Oferta TomarPendiente() { var o = pendiente; pendiente = null; return o; }
    }
}
